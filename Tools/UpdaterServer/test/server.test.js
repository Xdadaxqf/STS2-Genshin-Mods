'use strict';

const test = require('node:test');
const assert = require('node:assert/strict');
const crypto = require('node:crypto');
const fsp = require('node:fs/promises');
const path = require('node:path');

const { loadConfig } = require('../config');
const { SyncManager } = require('../sync');
const { createUpdaterServer } = require('../server');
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
    port: 0,
    host: '127.0.0.1',
    webhookSecret: 'webhook-secret',
    adminToken: 'admin-secret',
    ...overrides,
  });
}

function signBody(secret, body) {
  return `sha256=${crypto.createHmac('sha256', secret).update(body).digest('hex')}`;
}

async function waitFor(fn, timeoutMs = 3000) {
  const deadline = Date.now() + timeoutMs;
  let lastError;
  while (Date.now() < deadline) {
    try {
      const value = await fn();
      if (value) return value;
    } catch (err) {
      lastError = err;
    }
    await sleep(25);
  }
  throw lastError || new Error('waitFor timed out');
}

test('server serves manifest, assets with Range/HEAD, and health', async () => {
  const mock = await startMockGitHub();
  const dataDir = await makeTempDir('updater-server-static-');
  const config = makeConfig(mock, dataDir);
  let app;
  try {
    const spec = makeReleaseSpec('beta-20261218-01', defaultMods());
    mock.addRelease(spec);
    const seeder = new SyncManager(config, { logger: silentLogger });
    assert.equal((await seeder.trigger('beta-20261218-01')).ok, true);

    app = createUpdaterServer(config, { logger: silentLogger });
    const address = await app.start();
    const base = `http://127.0.0.1:${address.port}`;

    const manifestRes = await fetch(`${base}/manifest.json`);
    assert.equal(manifestRes.status, 200);
    assert.equal(manifestRes.headers.get('cache-control'), 'public, max-age=15');
    const manifest = await manifestRes.json();
    assert.equal(manifest.release_tag, 'beta-20261218-01');
    const etag = manifestRes.headers.get('etag');
    assert.ok(etag);
    const manifestBuf = await fsp.readFile(path.join(dataDir, 'manifest.json'));
    const notModified = await fetch(`${base}/manifest.json`, {
      headers: { 'If-None-Match': etag },
    });
    assert.equal(notModified.status, 304);
    assert.equal((await notModified.arrayBuffer()).byteLength, 0);

    const archiveName = spec.manifest.mods[0].archive_name;
    const assetPath = `/assets/beta-20261218-01/${archiveName}`;
    const expected = spec.buffers[archiveName];

    const fullRes = await fetch(`${base}${assetPath}`);
    assert.equal(fullRes.status, 200);
    assert.equal(fullRes.headers.get('cache-control'), 'public, max-age=31536000, immutable');
    assert.equal(fullRes.headers.get('accept-ranges'), 'bytes');
    assert.equal(fullRes.headers.get('content-length'), String(expected.length));
    assert.deepEqual(Buffer.from(await fullRes.arrayBuffer()), expected);

    const headRes = await fetch(`${base}${assetPath}`, { method: 'HEAD' });
    assert.equal(headRes.status, 200);
    assert.equal(headRes.headers.get('content-length'), String(expected.length));
    assert.equal((await headRes.arrayBuffer()).byteLength, 0);

    const partialRes = await fetch(`${base}${assetPath}`, {
      headers: { Range: 'bytes=0-9' },
    });
    assert.equal(partialRes.status, 206);
    assert.equal(
      partialRes.headers.get('content-range'),
      `bytes 0-9/${expected.length}`,
    );
    assert.equal(partialRes.headers.get('content-length'), '10');
    assert.deepEqual(Buffer.from(await partialRes.arrayBuffer()), expected.subarray(0, 10));

    const openEndedRes = await fetch(`${base}${assetPath}`, {
      headers: { Range: `bytes=${expected.length - 5}-` },
    });
    assert.equal(openEndedRes.status, 206);
    assert.deepEqual(
      Buffer.from(await openEndedRes.arrayBuffer()),
      expected.subarray(expected.length - 5),
    );

    const suffixRes = await fetch(`${base}${assetPath}`, {
      headers: { Range: 'bytes=-4' },
    });
    assert.equal(suffixRes.status, 206);
    assert.equal(suffixRes.headers.get('content-range'), `bytes ${expected.length - 4}-${expected.length - 1}/${expected.length}`);
    assert.deepEqual(Buffer.from(await suffixRes.arrayBuffer()), expected.subarray(expected.length - 4));

    const invalidRange = await fetch(`${base}${assetPath}`, {
      headers: { Range: `bytes=${expected.length + 10}-` },
    });
    assert.equal(invalidRange.status, 416);
    assert.equal(invalidRange.headers.get('content-range'), `bytes */${expected.length}`);

    const badRangeRes = await fetch(`${base}${assetPath}`, {
      headers: { Range: 'bytes=abc' },
    });
    assert.equal(badRangeRes.status, 416);

    const missingRes = await fetch(`${base}/assets/beta-20261218-01/missing.zip`);
    assert.equal(missingRes.status, 404);

    const traversalRes = await fetch(
      `${base}/assets/beta-20261218-01/%2e%2e%2fmanifest.json`,
    );
    assert.equal(traversalRes.status, 404);

    const extraSegments = await fetch(
      `${base}/assets/beta-20261218-01/${archiveName}/extra`,
    );
    assert.equal(extraSegments.status, 404);

    const notFound = await fetch(`${base}/nope`);
    assert.equal(notFound.status, 404);

    const postManifest = await fetch(`${base}/manifest.json`, { method: 'POST' });
    assert.equal(postManifest.status, 405);

    const healthRes = await fetch(`${base}/health`);
    assert.equal(healthRes.status, 200);
    const health = await healthRes.json();
    assert.equal(health.status, 'ok');
    assert.equal(health.release_tag, 'beta-20261218-01');
    assert.equal(health.last_sync_ok, true);
    assert.equal(health.syncing, false);
    assert.equal(health.mods.length, 2);
    assert.equal(health.mods[0].id, 'GeoMod');
  } finally {
    if (app) await app.close();
    await mock.close();
    await fsp.rm(dataDir, { recursive: true, force: true });
  }
});

test('webhook verifies HMAC signature and asynchronously triggers sync', async () => {
  const mock = await startMockGitHub();
  const dataDir = await makeTempDir('updater-server-webhook-');
  const config = makeConfig(mock, dataDir);
  let app;
  try {
    const spec1 = makeReleaseSpec('beta-20261218-01', defaultMods(), {
      publishedAt: '2026-12-18T01:00:00Z',
    });
    mock.addRelease(spec1);
    const seeder = new SyncManager(config, { logger: silentLogger });
    assert.equal((await seeder.trigger('beta-20261218-01')).ok, true);

    app = createUpdaterServer(config, { logger: silentLogger });
    const address = await app.start();
    const base = `http://127.0.0.1:${address.port}`;

    const body = JSON.stringify({ action: 'published', release: { tag_name: 'beta-20261218-01', draft: false } });
    const unsigned = await fetch(`${base}/webhook/github`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json', 'X-GitHub-Event': 'release' },
      body,
    });
    assert.equal(unsigned.status, 401);

    const badSig = await fetch(`${base}/webhook/github`, {
      method: 'POST',
      headers: {
        'Content-Type': 'application/json',
        'X-GitHub-Event': 'release',
        'X-Hub-Signature-256': `sha256=${'0'.repeat(64)}`,
      },
      body,
    });
    assert.equal(badSig.status, 401);

    const ping = await fetch(`${base}/webhook/github`, {
      method: 'POST',
      headers: {
        'Content-Type': 'application/json',
        'X-GitHub-Event': 'ping',
        'X-Hub-Signature-256': signBody(config.webhookSecret, '{}'),
      },
      body: '{}',
    });
    assert.equal(ping.status, 200);
    assert.equal((await ping.json()).pong, true);

    const spec2 = makeReleaseSpec('beta-20261218-02', defaultMods(), {
      publishedAt: '2026-12-18T02:00:00Z',
    });
    mock.addRelease(spec2);
    const releaseBody = JSON.stringify({
      action: 'published',
      release: { tag_name: 'beta-20261218-02', draft: false },
    });
    const queued = await fetch(`${base}/webhook/github`, {
      method: 'POST',
      headers: {
        'Content-Type': 'application/json',
        'X-GitHub-Event': 'release',
        'X-Hub-Signature-256': signBody(config.webhookSecret, releaseBody),
      },
      body: releaseBody,
    });
    assert.equal(queued.status, 202);
    const queuedJson = await queued.json();
    assert.equal(queuedJson.queued, true);
    assert.equal(queuedJson.tag, 'beta-20261218-02');

    const servedManifest = await waitFor(async () => {
      const res = await fetch(`${base}/manifest.json`);
      if (res.status !== 200) return null;
      const manifest = await res.json();
      return manifest.release_tag === 'beta-20261218-02' ? manifest : null;
    });
    assert.equal(servedManifest.release_tag, 'beta-20261218-02');

    const draftBody = JSON.stringify({
      action: 'created',
      release: { tag_name: 'beta-20261218-03', draft: true },
    });
    const draft = await fetch(`${base}/webhook/github`, {
      method: 'POST',
      headers: {
        'Content-Type': 'application/json',
        'X-GitHub-Event': 'release',
        'X-Hub-Signature-256': signBody(config.webhookSecret, draftBody),
      },
      body: draftBody,
    });
    assert.equal(draft.status, 200);
    assert.equal((await draft.json()).ignored, true);

    const otherEvent = await fetch(`${base}/webhook/github`, {
      method: 'POST',
      headers: {
        'Content-Type': 'application/json',
        'X-GitHub-Event': 'push',
        'X-Hub-Signature-256': signBody(config.webhookSecret, '{}'),
      },
      body: '{}',
    });
    assert.equal(otherEvent.status, 200);
    assert.equal((await otherEvent.json()).ignored, true);
  } finally {
    if (app) await app.close();
    await mock.close();
    await fsp.rm(dataDir, { recursive: true, force: true });
  }
});

test('admin sync requires bearer token and synchronizes the requested tag', async () => {
  const mock = await startMockGitHub();
  const dataDir = await makeTempDir('updater-server-admin-');
  const config = makeConfig(mock, dataDir);
  let app;
  try {
    mock.addRelease(makeReleaseSpec('beta-20261218-01', defaultMods(), {
      publishedAt: '2026-12-18T01:00:00Z',
    }));
    mock.addRelease(makeReleaseSpec('beta-20261218-02', defaultMods(), {
      publishedAt: '2026-12-18T02:00:00Z',
    }));
    app = createUpdaterServer(config, { logger: silentLogger });
    const address = await app.start();
    const base = `http://127.0.0.1:${address.port}`;

    const noAuth = await fetch(`${base}/admin/sync`, { method: 'POST' });
    assert.equal(noAuth.status, 401);

    const wrongAuth = await fetch(`${base}/admin/sync`, {
      method: 'POST',
      headers: { Authorization: 'Bearer wrong-token' },
    });
    assert.equal(wrongAuth.status, 401);

    const okRes = await fetch(`${base}/admin/sync`, {
      method: 'POST',
      headers: {
        Authorization: `Bearer ${config.adminToken}`,
        'Content-Type': 'application/json',
      },
      body: JSON.stringify({ tag: 'beta-20261218-01' }),
    });
    assert.equal(okRes.status, 200);
    const okJson = await okRes.json();
    assert.equal(okJson.ok, true);
    assert.equal(okJson.result.ok, true);
    assert.equal(okJson.result.tag, 'beta-20261218-01');

    const badTag = await fetch(`${base}/admin/sync?tag=../evil`, {
      method: 'POST',
      headers: { Authorization: `Bearer ${config.adminToken}` },
    });
    assert.equal(badTag.status, 400);

    const asyncRes = await fetch(`${base}/admin/sync?async=1&tag=beta-20261218-02`, {
      method: 'POST',
      headers: { Authorization: `Bearer ${config.adminToken}` },
    });
    assert.equal(asyncRes.status, 202);
    assert.equal((await asyncRes.json()).tag, 'beta-20261218-02');

    const served = await waitFor(async () => {
      const res = await fetch(`${base}/manifest.json`);
      if (res.status !== 200) return null;
      const manifest = await res.json();
      return manifest.release_tag === 'beta-20261218-02' ? manifest : null;
    });
    assert.equal(served.release_tag, 'beta-20261218-02');

    const syncFail = await fetch(`${base}/admin/sync`, {
      method: 'POST',
      headers: {
        Authorization: `Bearer ${config.adminToken}`,
        'Content-Type': 'application/json',
      },
      body: JSON.stringify({ tag: 'beta-does-not-exist' }),
    });
    assert.equal(syncFail.status, 502);
    const failJson = await syncFail.json();
    assert.equal(failJson.ok, false);
    assert.equal(failJson.result.ok, false);
    // Cached manifest from the previous successful sync is still served.
    const manifestRes = await fetch(`${base}/manifest.json`);
    assert.equal(manifestRes.status, 200);
    assert.equal((await manifestRes.json()).release_tag, 'beta-20261218-02');
  } finally {
    if (app) await app.close();
    await mock.close();
    await fsp.rm(dataDir, { recursive: true, force: true });
  }
});

test('unconfigured secrets return 503 and missing manifest returns 503 health', async () => {
  const mock = await startMockGitHub();
  const dataDir = await makeTempDir('updater-server-unconfigured-');
  const config = makeConfig(mock, dataDir, { webhookSecret: '', adminToken: '' });
  let app;
  try {
    app = createUpdaterServer(config, { logger: silentLogger });
    const address = await app.start();
    const base = `http://127.0.0.1:${address.port}`;

    const webhook = await fetch(`${base}/webhook/github`, {
      method: 'POST',
      headers: { 'X-GitHub-Event': 'ping' },
      body: '{}',
    });
    assert.equal(webhook.status, 503);

    const admin = await fetch(`${base}/admin/sync`, { method: 'POST' });
    assert.equal(admin.status, 503);

    const manifest = await fetch(`${base}/manifest.json`);
    assert.equal(manifest.status, 404);

    const health = await fetch(`${base}/health`);
    assert.equal(health.status, 503);
    const healthJson = await health.json();
    assert.equal(healthJson.status, 'error');
    assert.equal(healthJson.release_tag, null);
  } finally {
    if (app) await app.close();
    await mock.close();
    await fsp.rm(dataDir, { recursive: true, force: true });
  }
});
