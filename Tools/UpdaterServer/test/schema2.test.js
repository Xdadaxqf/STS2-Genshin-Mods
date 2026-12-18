'use strict';

const test = require('node:test');
const assert = require('node:assert/strict');
const fsp = require('node:fs/promises');
const path = require('node:path');

const { loadConfig } = require('../config');
const {
  SyncError,
  SyncManager,
  buildHealth,
  collectManifestAssets,
  readState,
  validateSourceManifest,
} = require('../sync');
const { createUpdaterServer } = require('../server');
const {
  defaultFileMods,
  defaultMods,
  makeFileReleaseSpec,
  makeReleaseSpec,
  makeTempDir,
  silentLogger,
  startMockGitHub,
} = require('./helpers');
const { startMockCos } = require('./mock-cos');

function makeConfig(mock, dataDir, overrides = {}) {
  return loadConfig({}, {
    dataDir,
    githubRepo: mock.repo,
    githubApiBase: mock.baseUrl,
    publicBaseUrl: 'https://relay.example',
    syncIntervalMs: 0,
    syncOnStart: false,
    port: 0,
    host: '127.0.0.1',
    ...overrides,
  });
}

function cosOverrides(mockCos, extra = {}) {
  return {
    cosBucket: mockCos.bucket,
    cosRegion: mockCos.region,
    cosSecretId: mockCos.secretId,
    cosSecretKey: mockCos.secretKey,
    cosPrefix: 'assets',
    cosSignExpiresSeconds: 300,
    cosInternalUpload: true,
    cosEndpoint: mockCos.baseUrl,
    cosInternalEndpoint: mockCos.baseUrl,
    ...extra,
  };
}

function cloneJson(value) {
  return JSON.parse(JSON.stringify(value));
}

test('schema_version 2 sync downloads files, rewrites manifest and skips unchanged polls', async () => {
  const mock = await startMockGitHub();
  const dataDir = await makeTempDir('updater-schema2-sync-');
  let app;
  try {
    const tag = 'beta-20261218-01';
    const spec = makeFileReleaseSpec(tag, defaultFileMods());
    mock.addRelease(spec);
    const config = makeConfig(mock, dataDir);
    const manager = new SyncManager(config, { logger: silentLogger });

    const first = await manager.trigger(tag);
    assert.equal(first.ok, true);
    assert.equal(first.skipped, false);
    assert.equal(first.assets.length, 9);

    app = createUpdaterServer(config, { logger: silentLogger, manager });
    const address = await app.start();
    const base = `http://127.0.0.1:${address.port}`;

    const manifestRes = await fetch(`${base}/manifest.json`);
    assert.equal(manifestRes.status, 200);
    assert.equal(manifestRes.headers.get('cache-control'), 'public, max-age=15');
    const served = await manifestRes.json();
    assert.equal(served.schema_version, 2);
    assert.equal(served.channel, 'beta');
    assert.equal(served.release_tag, tag);
    assert.equal(served.mods.length, 2);

    for (let i = 0; i < spec.manifest.mods.length; i += 1) {
      const sourceMod = spec.manifest.mods[i];
      const servedMod = served.mods[i];
      assert.equal(servedMod.id, sourceMod.id);
      assert.equal(servedMod.version, sourceMod.version);
      assert.equal(servedMod.files.length, sourceMod.files.length);
      for (let j = 0; j < sourceMod.files.length; j += 1) {
        const sourceFile = sourceMod.files[j];
        const servedFile = servedMod.files[j];
        assert.equal(servedFile.asset_name, sourceFile.asset_name);
        assert.equal(servedFile.file_name, sourceFile.file_name);
        assert.equal(
          servedFile.url,
          `https://relay.example/assets/${tag}/${sourceFile.asset_name}`,
        );
        assert.equal(servedFile.fallback_url, sourceFile.github_url);
        assert.equal(servedFile.github_url, sourceFile.github_url);
        assert.equal(servedFile.size, sourceFile.size);
        assert.equal(servedFile.sha256, sourceFile.sha256.toLowerCase());
        assert.equal(servedFile.preserve_if_exists, sourceFile.preserve_if_exists);

        const cached = await fsp.readFile(
          path.join(dataDir, 'assets', tag, sourceFile.asset_name),
        );
        assert.deepEqual(cached, spec.buffers[sourceFile.asset_name]);
      }
    }

    const geoModFiles = served.mods[0].files;
    assert.equal(geoModFiles.find((file) => file.file_name === 'effects.json').preserve_if_exists, true);
    assert.equal(geoModFiles.find((file) => file.file_name === '.geo-managed').preserve_if_exists, true);
    assert.equal(geoModFiles.find((file) => file.file_name === 'updater.json').preserve_if_exists, true);
    assert.equal(geoModFiles.find((file) => file.file_name === 'GeoMod.dll').preserve_if_exists, false);

    const state = await readState(dataDir);
    assert.equal(state.ok, true);
    assert.equal(state.tag, tag);
    assert.equal(state.assets.length, 9);
    assert.equal(state.assets.some((item) => item.archive_name), false);

    const healthRes = await fetch(`${base}/health`);
    assert.equal(healthRes.status, 200);
    const health = await healthRes.json();
    assert.equal(health.status, 'ok');
    assert.equal(health.cos_enabled, false);
    assert.equal(health.release_tag, tag);

    const downloadsBefore = mock.totalDownloads();
    const second = await manager.trigger(tag);
    assert.equal(second.ok, true);
    assert.equal(second.skipped, true);
    assert.equal(mock.totalDownloads(), downloadsBefore + 1);
    for (const assetName of Object.keys(spec.assets)) {
      assert.equal(mock.downloadCount(tag, assetName), 1);
    }

    const tamperAsset = 'GeoMod__GeoMod.dll';
    const cachedPath = path.join(dataDir, 'assets', tag, tamperAsset);
    const original = spec.buffers[tamperAsset];
    const tampered = Buffer.alloc(original.length, 0x58);
    assert.notDeepEqual(tampered, original);
    await fsp.writeFile(cachedPath, tampered);
    const repaired = await manager.trigger(tag);
    assert.equal(repaired.ok, true);
    assert.equal(repaired.skipped, false);
    assert.deepEqual(await fsp.readFile(cachedPath), original);
    assert.equal(mock.downloadCount(tag, tamperAsset), 2);
  } finally {
    if (app) await app.close();
    await mock.close();
    await fsp.rm(dataDir, { recursive: true, force: true });
  }
});

test('schema_version 2 verifies SHA-256/size and rejects malformed file manifests', async () => {
  const mock = await startMockGitHub();
  const dataDir = await makeTempDir('updater-schema2-fail-');
  try {
    const tag1 = 'beta-20261218-01';
    const good = makeFileReleaseSpec(tag1, defaultFileMods('v1'), {
      publishedAt: '2026-12-18T01:00:00Z',
    });
    mock.addRelease(good);
    const config = makeConfig(mock, dataDir);
    const manager = new SyncManager(config, { logger: silentLogger });
    assert.equal((await manager.trigger(tag1)).ok, true);
    const goodManifest = await fsp.readFile(path.join(dataDir, 'manifest.json'), 'utf8');

    const tag2 = 'beta-20261218-02';
    const badHash = makeFileReleaseSpec(tag2, defaultFileMods('v2'), {
      publishedAt: '2026-12-18T02:00:00Z',
    });
    badHash.manifest.mods[0].files[0].sha256 = '0'.repeat(64);
    mock.addRelease(badHash);
    const failedHash = await manager.trigger(tag2);
    assert.equal(failedHash.ok, false);
    assert.match(failedHash.error, /sha256 mismatch/i);
    assert.equal(await fsp.readFile(path.join(dataDir, 'manifest.json'), 'utf8'), goodManifest);
    assert.equal(await fsp.readdir(path.join(dataDir, 'tmp')).then((list) => list.length), 0);
    assert.equal(
      await fsp.access(path.join(dataDir, 'assets', tag2))
        .then(() => true)
        .catch(() => false),
      false,
    );

    let health = await buildHealth(config, manager);
    assert.equal(health.status, 'degraded');
    assert.equal(health.release_tag, tag1);
    assert.equal(health.last_sync_ok, false);
    assert.match(health.last_sync_error, /sha256 mismatch/i);

    const tag3 = 'beta-20261218-03';
    const badSize = makeFileReleaseSpec(tag3, defaultFileMods('v3'), {
      publishedAt: '2026-12-18T03:00:00Z',
    });
    badSize.manifest.mods[0].files[0].size += 1;
    mock.addRelease(badSize);
    const failedSize = await manager.trigger(tag3);
    assert.equal(failedSize.ok, false);
    assert.match(failedSize.error, /metadata size/i);
    assert.equal(await fsp.readFile(path.join(dataDir, 'manifest.json'), 'utf8'), goodManifest);
    assert.equal(await fsp.readdir(path.join(dataDir, 'tmp')).then((list) => list.length), 0);

    health = await buildHealth(config, manager);
    assert.equal(health.release_tag, tag1);

    const base = makeFileReleaseSpec('beta-20261218-01', defaultFileMods()).manifest;
    validateSourceManifest(base, 'beta-20261218-01');
    const assets = collectManifestAssets(base);
    assert.equal(assets.length, 9);
    assert.equal(assets.every((item) => item.kind === 'file'), true);

    const noFiles = cloneJson(base);
    delete noFiles.mods[0].files;
    assert.throws(() => validateSourceManifest(noFiles, 'beta-20261218-01'), SyncError);

    const emptyFiles = cloneJson(base);
    emptyFiles.mods[0].files = [];
    assert.throws(() => validateSourceManifest(emptyFiles, 'beta-20261218-01'), SyncError);

    const duplicateAsset = cloneJson(base);
    duplicateAsset.mods[1].files[0].asset_name = duplicateAsset.mods[0].files[0].asset_name;
    assert.throws(() => validateSourceManifest(duplicateAsset, 'beta-20261218-01'), /duplicated/);

    const badPreserve = cloneJson(base);
    badPreserve.mods[0].files[0].preserve_if_exists = 'yes';
    assert.throws(() => validateSourceManifest(badPreserve, 'beta-20261218-01'), /preserve_if_exists/);

    const badFileName = cloneJson(base);
    badFileName.mods[0].files[0].file_name = '../evil';
    assert.throws(() => validateSourceManifest(badFileName, 'beta-20261218-01'), /file_name/);

    const badSha = cloneJson(base);
    badSha.mods[0].files[0].sha256 = 'not-a-hash';
    assert.throws(() => validateSourceManifest(badSha, 'beta-20261218-01'), /sha256/);

    const badSizeValue = cloneJson(base);
    badSizeValue.mods[0].files[0].size = -1;
    assert.throws(() => validateSourceManifest(badSizeValue, 'beta-20261218-01'), /size/);
  } finally {
    await mock.close();
    await fsp.rm(dataDir, { recursive: true, force: true });
  }
});

test('COS sync uploads all files, signs manifest per request and cleans old COS prefixes', async () => {
  const mock = await startMockGitHub();
  const mockCos = await startMockCos();
  const dataDir = await makeTempDir('updater-schema2-cos-');
  let app;
  try {
    const tags = ['beta-20261218-01', 'beta-20261218-02', 'beta-20261218-03'];
    const specs = tags.map((tag, index) => makeFileReleaseSpec(
      tag,
      defaultFileMods(`v${index + 1}`),
      { publishedAt: `2026-12-18T0${index + 1}:00:00Z` },
    ));
    for (const spec of specs) mock.addRelease(spec);

    const config = makeConfig(mock, dataDir, {
      ...cosOverrides(mockCos),
      retainReleases: 2,
    });
    assert.equal(config.cosEnabled, true);
    const manager = new SyncManager(config, { logger: silentLogger });
    assert.ok(manager.cosClient);

    const first = await manager.trigger(tags[0]);
    assert.equal(first.ok, true, first.error);
    assert.equal(first.skipped, false);
    const baseline1 = JSON.parse(await fsp.readFile(path.join(dataDir, 'manifest.json'), 'utf8'));
    assert.equal(
      baseline1.mods[0].files[0].url,
      `https://relay.example/assets/${tags[0]}/GeoMod__GeoMod.dll`,
    );
    assert.equal(
      baseline1.mods[0].files[0].fallback_url,
      specs[0].manifest.mods[0].files[0].github_url,
    );
    for (const assetName of Object.keys(specs[0].assets)) {
      const key = `assets/${tags[0]}/${assetName}`;
      assert.deepEqual(mockCos.getObject(key), specs[0].buffers[assetName]);
      assert.equal(mockCos.putCount(key), 1);
    }
    assert.equal(mockCos.keys(`assets/${tags[0]}/`).length, 9);

    assert.equal((await manager.trigger(tags[1])).ok, true);
    assert.equal(mockCos.keys(`assets/${tags[1]}/`).length, 9);
    assert.equal(mockCos.keys(`assets/${tags[0]}/`).length, 9);

    const third = await manager.trigger(tags[2]);
    assert.equal(third.ok, true, third.error);
    assert.equal(mockCos.keys(`assets/${tags[0]}/`).length, 0);
    assert.equal(mockCos.keys(`assets/${tags[1]}/`).length, 9);
    assert.equal(mockCos.keys(`assets/${tags[2]}/`).length, 9);

    const localDirs = (await fsp.readdir(path.join(dataDir, 'assets'), { withFileTypes: true }))
      .filter((entry) => entry.isDirectory())
      .map((entry) => entry.name)
      .sort();
    assert.deepEqual(localDirs, tags.slice(1).sort());
    const state = await readState(dataDir);
    assert.deepEqual(state.retained_tags.slice().sort(), tags.slice(1).sort());

    const sampleKey = `assets/${tags[2]}/GeoMod__GeoMod.dll`;
    const putsBeforeSkip = mockCos.putCount(sampleKey);
    const skipped = await manager.trigger(tags[2]);
    assert.equal(skipped.ok, true);
    assert.equal(skipped.skipped, true);
    assert.equal(mockCos.putCount(sampleKey), putsBeforeSkip);

    app = createUpdaterServer(config, { logger: silentLogger, manager });
    const address = await app.start();
    const base = `http://127.0.0.1:${address.port}`;

    const healthRes = await fetch(`${base}/health`);
    assert.equal(healthRes.status, 200);
    const health = await healthRes.json();
    assert.equal(health.cos_enabled, true);
    assert.equal(health.release_tag, tags[2]);

    const manifestRes = await fetch(`${base}/manifest.json`);
    assert.equal(manifestRes.status, 200);
    assert.equal(manifestRes.headers.get('cache-control'), 'no-store');
    assert.equal(manifestRes.headers.get('etag'), null);
    const served = await manifestRes.json();
    assert.equal(served.schema_version, 2);
    assert.equal(served.release_tag, tags[2]);

    const sourceSpec = specs[2];
    const allSignedFiles = [];
    for (let i = 0; i < served.mods.length; i += 1) {
      const servedMod = served.mods[i];
      const sourceMod = sourceSpec.manifest.mods[i];
      for (let j = 0; j < servedMod.files.length; j += 1) {
        const servedFile = servedMod.files[j];
        const sourceFile = sourceMod.files[j];
        const signed = new URL(servedFile.url);
        assert.equal(signed.origin, mockCos.baseUrl);
        assert.equal(signed.pathname, `/assets/${tags[2]}/${servedFile.asset_name}`);
        const qp = signed.searchParams;
        assert.equal(qp.get('q-sign-algorithm'), 'sha1');
        assert.equal(qp.get('q-ak'), mockCos.secretId);
        assert.equal(qp.get('q-sign-time'), qp.get('q-key-time'));
        const [start, end] = qp.get('q-key-time').split(';').map(Number);
        assert.equal(end - start, 300);
        assert.match(qp.get('q-signature'), /^[0-9a-f]{40}$/);
        assert.equal(
          servedFile.fallback_url,
          `https://relay.example/assets/${tags[2]}/${servedFile.asset_name}`,
        );
        assert.equal(servedFile.github_url, sourceFile.github_url);
        allSignedFiles.push(servedFile);
      }
    }
    assert.equal(allSignedFiles.length, 9);

    const sampleServed = allSignedFiles[0];
    const sampleAsset = sampleServed.asset_name;
    const downloadRes = await fetch(sampleServed.url);
    assert.equal(downloadRes.status, 200);
    assert.deepEqual(
      Buffer.from(await downloadRes.arrayBuffer()),
      sourceSpec.buffers[sampleAsset],
    );

    const fallbackPath = new URL(sampleServed.fallback_url).pathname;
    const relayRes = await fetch(`${base}${fallbackPath}`);
    assert.equal(relayRes.status, 200);
    assert.deepEqual(
      Buffer.from(await relayRes.arrayBuffer()),
      sourceSpec.buffers[sampleAsset],
    );

    const headRes = await fetch(`${base}/manifest.json`, { method: 'HEAD' });
    assert.equal(headRes.status, 200);
    assert.equal(headRes.headers.get('cache-control'), 'no-store');
    assert.ok(Number(headRes.headers.get('content-length')) > 0);
    assert.equal((await headRes.arrayBuffer()).byteLength, 0);

    const baseline3 = JSON.parse(await fsp.readFile(path.join(dataDir, 'manifest.json'), 'utf8'));
    assert.equal(
      baseline3.mods[0].files[0].url,
      `https://relay.example/assets/${tags[2]}/GeoMod__GeoMod.dll`,
    );
    assert.equal(
      baseline3.mods[0].files[0].fallback_url,
      sourceSpec.manifest.mods[0].files[0].github_url,
    );
  } finally {
    if (app) await app.close();
    await mockCos.close();
    await mock.close();
    await fsp.rm(dataDir, { recursive: true, force: true });
  }
});

test('COS upload failure keeps previous manifest and cache untouched', async () => {
  const mock = await startMockGitHub();
  const mockCos = await startMockCos();
  const dataDir = await makeTempDir('updater-schema2-cos-fail-');
  try {
    const tag1 = 'beta-20261218-01';
    const tag2 = 'beta-20261218-02';
    const spec1 = makeFileReleaseSpec(tag1, defaultFileMods('v1'), {
      publishedAt: '2026-12-18T01:00:00Z',
    });
    const spec2 = makeFileReleaseSpec(tag2, defaultFileMods('v2'), {
      publishedAt: '2026-12-18T02:00:00Z',
    });
    mock.addRelease(spec1);
    mock.addRelease(spec2);

    const config = makeConfig(mock, dataDir, cosOverrides(mockCos));
    const manager = new SyncManager(config, { logger: silentLogger });
    assert.equal((await manager.trigger(tag1)).ok, true);
    const manifestBefore = await fsp.readFile(path.join(dataDir, 'manifest.json'), 'utf8');

    const failingAsset = 'RaidenMod__RaidenMod.dll';
    const failingKey = `assets/${tag2}/${failingAsset}`;
    mockCos.failPut(failingKey, true);
    const failed = await manager.trigger(tag2);
    assert.equal(failed.ok, false);
    assert.match(failed.error, /COS upload failed/i);
    assert.equal(mockCos.hasObject(failingKey), false);
    assert.equal(await fsp.readFile(path.join(dataDir, 'manifest.json'), 'utf8'), manifestBefore);
    assert.equal(
      await fsp.access(path.join(dataDir, 'assets', tag2))
        .then(() => true)
        .catch(() => false),
      false,
    );
    assert.equal(await fsp.readdir(path.join(dataDir, 'tmp')).then((list) => list.length), 0);

    const health = await buildHealth(config, manager);
    assert.equal(health.status, 'degraded');
    assert.equal(health.cos_enabled, true);
    assert.equal(health.release_tag, tag1);
    assert.match(health.last_sync_error, /COS upload failed/i);

    mockCos.failPut(failingKey, false);
    const recovered = await manager.trigger(tag2);
    assert.equal(recovered.ok, true, recovered.error);
    assert.deepEqual(mockCos.getObject(failingKey), spec2.buffers[failingAsset]);
  } finally {
    await mockCos.close();
    await mock.close();
    await fsp.rm(dataDir, { recursive: true, force: true });
  }
});

test('COS enabled rewrites schema_version 1 archive URLs with relay fallback', async () => {
  const mock = await startMockGitHub();
  const mockCos = await startMockCos();
  const dataDir = await makeTempDir('updater-v1-cos-');
  let app;
  try {
    const tag = 'beta-20261218-01';
    const spec = makeReleaseSpec(tag, defaultMods());
    mock.addRelease(spec);
    const config = makeConfig(mock, dataDir, cosOverrides(mockCos));
    const manager = new SyncManager(config, { logger: silentLogger });
    assert.equal((await manager.trigger(tag)).ok, true);

    for (const sourceMod of spec.manifest.mods) {
      const key = `assets/${tag}/${sourceMod.archive_name}`;
      assert.deepEqual(mockCos.getObject(key), spec.buffers[sourceMod.archive_name]);
    }

    app = createUpdaterServer(config, { logger: silentLogger, manager });
    const address = await app.start();
    const base = `http://127.0.0.1:${address.port}`;

    const manifestRes = await fetch(`${base}/manifest.json`);
    assert.equal(manifestRes.status, 200);
    assert.equal(manifestRes.headers.get('cache-control'), 'no-store');
    const served = await manifestRes.json();
    assert.equal(served.schema_version, 1);
    assert.equal(served.release_tag, tag);
    for (let i = 0; i < served.mods.length; i += 1) {
      const servedMod = served.mods[i];
      const sourceMod = spec.manifest.mods[i];
      const signed = new URL(servedMod.url);
      assert.equal(signed.origin, mockCos.baseUrl);
      assert.equal(signed.pathname, `/assets/${tag}/${sourceMod.archive_name}`);
      assert.equal(signed.searchParams.get('q-sign-algorithm'), 'sha1');
      assert.equal(signed.searchParams.get('q-ak'), mockCos.secretId);
      assert.equal(
        servedMod.fallback_url,
        `https://relay.example/assets/${tag}/${sourceMod.archive_name}`,
      );
      const downloadRes = await fetch(servedMod.url);
      assert.equal(downloadRes.status, 200);
      assert.deepEqual(
        Buffer.from(await downloadRes.arrayBuffer()),
        spec.buffers[sourceMod.archive_name],
      );
    }

    const health = await (await fetch(`${base}/health`)).json();
    assert.equal(health.cos_enabled, true);
  } finally {
    if (app) await app.close();
    await mockCos.close();
    await mock.close();
    await fsp.rm(dataDir, { recursive: true, force: true });
  }
});
