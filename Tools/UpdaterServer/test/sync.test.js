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
  buildServedManifest,
  readState,
  validateSourceManifest,
} = require('../sync');
const {
  defaultMods,
  makeReleaseSpec,
  makeTempDir,
  silentLogger,
  sleep,
  startMockGitHub,
} = require('./helpers');

function makeConfig(mock, dataDir, overrides = {}) {
  return loadConfig({}, {
    dataDir,
    githubRepo: mock.repo,
    githubApiBase: mock.baseUrl,
    publicBaseUrl: 'https://relay.example',
    syncIntervalMs: 0,
    syncOnStart: false,
    ...overrides,
  });
}

test('sync downloads, verifies, rewrites manifest and skips unchanged polls', async () => {
  const mock = await startMockGitHub();
  const dataDir = await makeTempDir('updater-sync-full-');
  try {
    const spec = makeReleaseSpec('beta-20261218-01', defaultMods());
    mock.addRelease(spec);
    const config = makeConfig(mock, dataDir);
    const manager = new SyncManager(config, { logger: silentLogger });

    const first = await manager.trigger('beta-20261218-01');
    assert.equal(first.ok, true);
    assert.equal(first.skipped, false);
    assert.equal(first.tag, 'beta-20261218-01');

    const servedRaw = await fsp.readFile(path.join(dataDir, 'manifest.json'), 'utf8');
    const served = JSON.parse(servedRaw);
    assert.equal(served.schema_version, 1);
    assert.equal(served.channel, 'beta');
    assert.equal(served.release_tag, 'beta-20261218-01');
    assert.equal(served.mods.length, 2);
    for (let i = 0; i < spec.manifest.mods.length; i += 1) {
      const sourceMod = spec.manifest.mods[i];
      const servedMod = served.mods[i];
      assert.equal(servedMod.id, sourceMod.id);
      assert.equal(servedMod.version, sourceMod.version);
      assert.equal(
        servedMod.url,
        `https://relay.example/assets/beta-20261218-01/${sourceMod.archive_name}`,
      );
      assert.equal(servedMod.fallback_url, sourceMod.fallback_url);
      assert.equal(servedMod.sha256, sourceMod.sha256);
      assert.deepEqual(servedMod.preserve_files, sourceMod.preserve_files);

      const cached = await fsp.readFile(
        path.join(dataDir, 'assets', 'beta-20261218-01', sourceMod.archive_name),
      );
      assert.deepEqual(cached, spec.buffers[sourceMod.archive_name]);
    }

    const state = await readState(dataDir);
    assert.equal(state.ok, true);
    assert.equal(state.tag, 'beta-20261218-01');
    assert.equal(state.assets.length, 2);

    const health = await buildHealth(config, manager);
    assert.equal(health.status, 'ok');
    assert.equal(health.release_tag, 'beta-20261218-01');
    assert.equal(health.last_sync_ok, true);
    assert.equal(typeof health.last_sync_at, 'string');
    assert.equal(health.mods[0].id, 'GeoMod');

    const downloadsBefore = mock.totalDownloads();
    const second = await manager.trigger();
    assert.equal(second.ok, true);
    assert.equal(second.skipped, true);
    assert.equal(second.tag, 'beta-20261218-01');
    // Only manifest.json is re-fetched for the fingerprint check; archives are not re-downloaded.
    assert.equal(mock.downloadCount('beta-20261218-01', 'GeoMod-0.10.8.zip'), 1);
    assert.equal(mock.downloadCount('beta-20261218-01', 'RaidenMod-0.7.1.zip'), 1);
    assert.equal(mock.totalDownloads(), downloadsBefore + 1);
  } finally {
    await mock.close();
    await fsp.rm(dataDir, { recursive: true, force: true });
  }
});

test('failed verification or missing asset keeps existing cache untouched', async () => {
  const mock = await startMockGitHub();
  const dataDir = await makeTempDir('updater-sync-fail-');
  try {
    const good = makeReleaseSpec('beta-20261218-01', defaultMods(), {
      publishedAt: '2026-12-18T01:00:00Z',
    });
    mock.addRelease(good);
    const config = makeConfig(mock, dataDir);
    const manager = new SyncManager(config, { logger: silentLogger });

    assert.equal((await manager.trigger('beta-20261218-01')).ok, true);
    const goodManifest = await fsp.readFile(path.join(dataDir, 'manifest.json'), 'utf8');

    const badHash = makeReleaseSpec('beta-20261218-02', defaultMods(), {
      publishedAt: '2026-12-18T02:00:00Z',
    });
    badHash.manifest.mods[0].sha256 = '0'.repeat(64);
    mock.addRelease(badHash);
    const failedHash = await manager.trigger('beta-20261218-02');
    assert.equal(failedHash.ok, false);
    assert.match(failedHash.error, /sha256 mismatch/i);

    assert.equal(await fsp.readFile(path.join(dataDir, 'manifest.json'), 'utf8'), goodManifest);
    assert.equal(await fsp.readdir(path.join(dataDir, 'tmp')).then((list) => list.length), 0);
    assert.ok(await fsp.stat(path.join(dataDir, 'assets', 'beta-20261218-01', 'GeoMod-0.10.8.zip')));
    assert.equal(
      await fsp.access(path.join(dataDir, 'assets', 'beta-20261218-02'))
        .then(() => true)
        .catch(() => false),
      false,
    );

    let health = await buildHealth(config, manager);
    assert.equal(health.status, 'degraded');
    assert.equal(health.release_tag, 'beta-20261218-01');
    assert.equal(health.last_sync_ok, false);
    assert.match(health.last_sync_error, /sha256 mismatch/i);

    const missing = makeReleaseSpec('beta-20261218-03', defaultMods(), {
      publishedAt: '2026-12-18T03:00:00Z',
    });
    mock.addRelease(missing);
    mock.failAsset('beta-20261218-03', 'RaidenMod-0.7.1.zip');
    const failedMissing = await manager.trigger('beta-20261218-03');
    assert.equal(failedMissing.ok, false);
    assert.match(failedMissing.error, /HTTP 404/i);
    assert.equal(await fsp.readFile(path.join(dataDir, 'manifest.json'), 'utf8'), goodManifest);
    assert.equal(await fsp.readdir(path.join(dataDir, 'tmp')).then((list) => list.length), 0);

    health = await buildHealth(config, manager);
    assert.equal(health.release_tag, 'beta-20261218-01');

    mock.clearFailure('beta-20261218-03', 'RaidenMod-0.7.1.zip');
    const recovered = await manager.trigger('beta-20261218-03');
    assert.equal(recovered.ok, true);
    const served = JSON.parse(await fsp.readFile(path.join(dataDir, 'manifest.json'), 'utf8'));
    assert.equal(served.release_tag, 'beta-20261218-03');
  } finally {
    await mock.close();
    await fsp.rm(dataDir, { recursive: true, force: true });
  }
});

test('retention keeps only the newest configured releases', async () => {
  const mock = await startMockGitHub();
  const dataDir = await makeTempDir('updater-sync-retain-');
  try {
    const config = makeConfig(mock, dataDir, { retainReleases: 3 });
    const manager = new SyncManager(config, { logger: silentLogger });
    const tags = ['beta-20261218-01', 'beta-20261218-02', 'beta-20261218-03', 'beta-20261218-04'];
    for (let i = 0; i < tags.length; i += 1) {
      const tag = tags[i];
      mock.addRelease(makeReleaseSpec(tag, defaultMods(), {
        publishedAt: `2026-12-18T0${i + 1}:00:00Z`,
      }));
      const result = await manager.trigger(tag);
      assert.equal(result.ok, true, result.error);
    }
    const dirs = (await fsp.readdir(path.join(dataDir, 'assets'), { withFileTypes: true }))
      .filter((entry) => entry.isDirectory())
      .map((entry) => entry.name)
      .sort();
    assert.deepEqual(dirs, tags.slice(1));
    const state = await readState(dataDir);
    assert.deepEqual(state.retained_tags, ['beta-20261218-04', 'beta-20261218-03', 'beta-20261218-02']);
  } finally {
    await mock.close();
    await fsp.rm(dataDir, { recursive: true, force: true });
  }
});

test('single-flight coalesces concurrent triggers and never downloads archives twice', async () => {
  const mock = await startMockGitHub();
  const dataDir = await makeTempDir('updater-sync-lock-');
  try {
    const spec = makeReleaseSpec('beta-20261218-01', defaultMods());
    mock.addRelease(spec);
    mock.delayAsset('beta-20261218-01', 'GeoMod-0.10.8.zip', 80);
    const config = makeConfig(mock, dataDir);
    const manager = new SyncManager(config, { logger: silentLogger });

    const first = manager.trigger('beta-20261218-01');
    assert.equal(manager.isRunning(), true);
    await sleep(10);
    const second = manager.trigger('beta-20261218-01');
    const third = manager.trigger();
    const [r1, r2, r3] = await Promise.all([first, second, third]);
    assert.equal(r1.ok, true);
    assert.equal(r1.skipped, false);
    assert.equal(r2.ok, true);
    assert.equal(r3.ok, true);
    assert.equal(r2.skipped, true);
    assert.equal(r3.skipped, true);
    assert.equal(manager.isRunning(), false);
    assert.equal(mock.downloadCount('beta-20261218-01', 'GeoMod-0.10.8.zip'), 1);
    assert.equal(mock.maxConcurrentDownloads(), 1);
  } finally {
    await mock.close();
    await fsp.rm(dataDir, { recursive: true, force: true });
  }
});

test('manifest validation and rewrite reject malformed protocol data', () => {
  const spec = makeReleaseSpec('beta-20261218-01', defaultMods());
  validateSourceManifest(spec.manifest, 'beta-20261218-01');

  assert.throws(() => validateSourceManifest({ ...spec.manifest, schema_version: 2 }, 'beta-20261218-01'), SyncError);
  assert.throws(() => validateSourceManifest({ ...spec.manifest, release_tag: 'other' }, 'beta-20261218-01'), SyncError);
  assert.throws(() => validateSourceManifest({ ...spec.manifest, mods: [] }, 'beta-20261218-01'), SyncError);

  const badName = JSON.parse(JSON.stringify(spec.manifest));
  badName.mods[0].archive_name = '../escape.zip';
  assert.throws(() => validateSourceManifest(badName, 'beta-20261218-01'), SyncError);

  const duplicate = JSON.parse(JSON.stringify(spec.manifest));
  duplicate.mods[1].archive_name = duplicate.mods[0].archive_name;
  assert.throws(() => validateSourceManifest(duplicate, 'beta-20261218-01'), SyncError);

  const badHash = JSON.parse(JSON.stringify(spec.manifest));
  badHash.mods[0].sha256 = 'xyz';
  assert.throws(() => validateSourceManifest(badHash, 'beta-20261218-01'), SyncError);

  const badPreserve = JSON.parse(JSON.stringify(spec.manifest));
  badPreserve.mods[0].preserve_files = ['../evil'];
  assert.throws(() => validateSourceManifest(badPreserve, 'beta-20261218-01'), SyncError);

  const release = {
    assets: spec.manifest.mods.map((mod) => ({
      name: mod.archive_name,
      browser_download_url: `https://example/${mod.archive_name}`,
    })),
  };
  const served = buildServedManifest(spec.manifest, {
    tag: 'beta-20261218-01',
    publicBaseUrl: 'https://sts2.zcsb.ltd/',
    release,
  });
  assert.equal(served.mods[0].url, 'https://sts2.zcsb.ltd/assets/beta-20261218-01/GeoMod-0.10.8.zip');
  assert.equal(served.mods[0].fallback_url, spec.manifest.mods[0].fallback_url);
  assert.equal(served.mods[1].preserve_files.length, 0);
});
