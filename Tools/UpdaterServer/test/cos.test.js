'use strict';

const test = require('node:test');
const assert = require('node:assert/strict');
const crypto = require('node:crypto');
const fsp = require('node:fs/promises');
const path = require('node:path');

const { loadConfig } = require('../config');
const {
  COS_NO_PROXY_DOMAINS,
  cosUrlEncode,
  createCosClient,
  ensureCosNoProxy,
  parseListedKeys,
} = require('../cos');
const { makeTempDir } = require('./helpers');
const { startMockCos, verifyPresignedRequest } = require('./mock-cos');

const BASE_COS = {
  cosBucket: 'sts2-mods-1250000000',
  cosRegion: 'ap-shanghai',
  cosSecretId: 'test-secret-id',
  cosSecretKey: 'test-secret-key',
};

test('COS config auto-disables without bucket and validates required fields', () => {
  const disabled = loadConfig({});
  assert.equal(disabled.cosEnabled, false);
  assert.equal(disabled.cosPrefix, 'assets');
  assert.equal(disabled.cosSignExpiresSeconds, 300);
  assert.equal(disabled.cosInternalUpload, false);

  const enabled = loadConfig({
    COS_BUCKET: 'sts2-mods-1250000000',
    COS_REGION: 'ap-shanghai',
    COS_SECRET_ID: 'id',
    COS_SECRET_KEY: 'key',
    COS_PREFIX: '/custom/assets/',
    COS_SIGN_EXPIRES_SECONDS: '120',
    COS_INTERNAL_UPLOAD: 'true',
  });
  assert.equal(enabled.cosEnabled, true);
  assert.equal(enabled.cosPrefix, 'custom/assets');
  assert.equal(enabled.cosSignExpiresSeconds, 120);
  assert.equal(enabled.cosInternalUpload, true);

  assert.throws(() => loadConfig({ COS_BUCKET: 'sts2-mods-1250000000' }), /COS_REGION/);
  assert.throws(
    () => loadConfig({
      COS_BUCKET: 'sts2-mods-1250000000',
      COS_REGION: 'ap-shanghai',
      COS_SECRET_ID: 'id',
    }),
    /COS_SECRET_KEY/,
  );
  assert.throws(
    () => loadConfig({
      COS_BUCKET: 'sts2-mods-1250000000',
      COS_REGION: 'ap-shanghai',
      COS_SECRET_ID: 'id',
      COS_SECRET_KEY: 'key',
      COS_PREFIX: '../escape',
    }),
    /COS_PREFIX/,
  );
});

test('ensureCosNoProxy appends COS domains only when env proxy is enabled', () => {
  const disabledEnv = { NO_PROXY: 'localhost' };
  assert.equal(ensureCosNoProxy(disabledEnv), false);
  assert.equal(disabledEnv.NO_PROXY, 'localhost');

  const env = { NODE_USE_ENV_PROXY: '1', NO_PROXY: '127.0.0.1, localhost' };
  assert.equal(ensureCosNoProxy(env), true);
  const parts = env.NO_PROXY.split(',');
  for (const domain of COS_NO_PROXY_DOMAINS) {
    assert.ok(parts.includes(domain), `NO_PROXY should include ${domain}`);
  }
  assert.equal(ensureCosNoProxy(env), false);
});

test('cosUrlEncode follows Tencent COS RFC3986 encoding rules', () => {
  assert.equal(
    cosUrlEncode('Thu, 16 May 2019 03:15:06 GMT'),
    'Thu%2C%2016%20May%202019%2003%3A15%3A06%20GMT',
  );
  assert.equal(cosUrlEncode('uin="100000000011"'), 'uin%3D%22100000000011%22');
  assert.equal(cosUrlEncode('example-folder/'), 'example-folder%2F');
  assert.equal(cosUrlEncode("a!b'c(d)e*f"), 'a%21b%27c%28d%29e%2Af');
  assert.equal(cosUrlEncode('AZaz09-_.~'), 'AZaz09-_.~');
});

test('signUrl produces verifiable COS presigned URLs for public and internal hosts', () => {
  const client = createCosClient({ ...BASE_COS, cosInternalUpload: true });
  const nowSeconds = 1700000000;

  const publicUrl = client.signUrl({
    method: 'GET',
    key: '/assets/beta-20261218-01/GeoMod__GeoMod.dll',
    expiresSeconds: 180,
    nowSeconds,
  });
  const parsedPublic = new URL(publicUrl);
  assert.equal(parsedPublic.origin, `https://${BASE_COS.cosBucket}.cos.${BASE_COS.cosRegion}.myqcloud.com`);
  assert.equal(parsedPublic.pathname, '/assets/beta-20261218-01/GeoMod__GeoMod.dll');
  const qp = parsedPublic.searchParams;
  assert.equal(qp.get('q-sign-algorithm'), 'sha1');
  assert.equal(qp.get('q-ak'), BASE_COS.cosSecretId);
  assert.equal(qp.get('q-key-time'), `${nowSeconds};${nowSeconds + 180}`);
  assert.equal(qp.get('q-sign-time'), `${nowSeconds};${nowSeconds + 180}`);
  assert.equal(qp.get('q-header-list'), 'host');
  assert.equal(qp.get('q-url-param-list'), '');
  assert.match(qp.get('q-signature'), /^[0-9a-f]{40}$/);
  const pv = verifyPresignedRequest(
    { method: 'GET', headers: { host: parsedPublic.host } },
    parsedPublic,
    { secretId: BASE_COS.cosSecretId, secretKey: BASE_COS.cosSecretKey, nowSeconds },
  );
  assert.equal(pv.ok, true, pv.reason);

  const wrongKey = verifyPresignedRequest(
    { method: 'GET', headers: { host: parsedPublic.host } },
    parsedPublic,
    { secretId: BASE_COS.cosSecretId, secretKey: 'wrong-key', nowSeconds },
  );
  assert.equal(wrongKey.ok, false);

  const internalUrl = client.signUrl({
    method: 'PUT',
    key: 'assets/beta-20261218-01/GeoMod__GeoMod.dll',
    expiresSeconds: 120,
    internal: true,
    nowSeconds,
    query: { prefix: 'assets/beta 01/', 'max-keys': '10' },
    headers: { 'Content-Type': 'text/plain' },
  });
  const parsedInternal = new URL(internalUrl);
  assert.equal(
    parsedInternal.origin,
    `https://${BASE_COS.cosBucket}.cos-internal.${BASE_COS.cosRegion}.tencentcos.cn`,
  );
  assert.equal(parsedInternal.searchParams.get('prefix'), 'assets/beta 01/');
  assert.equal(parsedInternal.searchParams.get('max-keys'), '10');
  assert.equal(parsedInternal.searchParams.get('q-url-param-list'), 'max-keys;prefix');
  const iv = verifyPresignedRequest(
    {
      method: 'PUT',
      headers: { host: parsedInternal.host, 'content-type': 'text/plain' },
    },
    parsedInternal,
    { secretId: BASE_COS.cosSecretId, secretKey: BASE_COS.cosSecretKey, nowSeconds },
  );
  assert.equal(iv.ok, true, iv.reason);

  const override = client.signUrl({
    method: 'GET',
    key: 'assets/t/a.bin',
    hostOverride: 'cdn.example.com',
    nowSeconds,
  });
  assert.equal(new URL(override).origin, 'https://cdn.example.com');

  assert.throws(() => client.signUrl({ key: 'assets/../escape' }), /invalid COS object key/);
  assert.throws(() => client.signUrl({ key: 'a', expiresSeconds: 0 }), /invalid COS signature expiry/);
  assert.throws(() => createCosClient({ cosBucket: 'b', cosRegion: 'r' }), /requires/);
});

test('parseListedKeys decodes XML entities and extracts contents keys', () => {
  const xml = '<?xml version="1.0"?><ListBucketResult>'
    + '<Contents><Key>assets/t/a&amp;b.bin</Key><Size>3</Size></Contents>'
    + '<Contents><Key>assets/t/%CE%A9.bin</Key><Size>4</Size></Contents>'
    + '</ListBucketResult>';
  assert.deepEqual(parseListedKeys(xml), ['assets/t/a&b.bin', 'assets/t/%CE%A9.bin']);
});

test('mock COS checks head, upload, size skip, force overwrite, errors, download and prefix cleanup', async () => {
  const mockCos = await startMockCos({ listPageSize: 2 });
  const tempDir = await makeTempDir('updater-cos-');
  try {
    const client = createCosClient({
      ...BASE_COS,
      cosPrefix: 'assets',
      cosInternalUpload: true,
      cosEndpoint: mockCos.baseUrl,
      cosInternalEndpoint: mockCos.baseUrl,
    });

    const key = 'assets/beta-20261218-01/GeoMod__GeoMod.dll';
    const filePath = path.join(tempDir, 'GeoMod__GeoMod.dll');
    const content = Buffer.from('dll-payload-for-cos-test');
    await fsp.writeFile(filePath, content);

    const missing = await client.headObject(key);
    assert.deepEqual(missing, { exists: false, contentLength: null, etag: null });

    const uploaded = await client.uploadFile(key, filePath, 'application/octet-stream');
    assert.equal(uploaded.skipped, false);
    assert.equal(uploaded.size, content.length);
    assert.equal(uploaded.etag, crypto.createHash('md5').update(content).digest('hex'));
    assert.deepEqual(mockCos.getObject(key), content);
    assert.equal(mockCos.putCount(key), 1);

    const head = await client.headObject(key);
    assert.equal(head.exists, true);
    assert.equal(head.contentLength, content.length);
    assert.equal(head.etag, uploaded.etag);

    const skipped = await client.uploadFile(key, filePath, 'application/octet-stream');
    assert.equal(skipped.skipped, true);
    assert.equal(skipped.etag, uploaded.etag);
    assert.equal(mockCos.putCount(key), 1);

    const forced = await client.uploadFile(key, filePath, 'application/octet-stream', { force: true });
    assert.equal(forced.skipped, false);
    assert.equal(mockCos.putCount(key), 2);

    mockCos.failPut(key, true);
    await assert.rejects(
      client.uploadFile(key, filePath, 'application/octet-stream', { force: true }),
      /HTTP 500/,
    );
    mockCos.failPut(key, false);

    const presigned = client.signUrl({ method: 'GET', key, expiresSeconds: 60 });
    const downloadRes = await fetch(presigned);
    assert.equal(downloadRes.status, 200);
    assert.deepEqual(Buffer.from(await downloadRes.arrayBuffer()), content);

    const badClient = createCosClient({
      ...BASE_COS,
      cosSecretKey: 'wrong-secret',
      cosEndpoint: mockCos.baseUrl,
      cosInternalEndpoint: mockCos.baseUrl,
    });
    const badRes = await fetch(badClient.signUrl({ method: 'GET', key }));
    assert.equal(badRes.status, 403);
    await badRes.text();

    const expired = client.signUrl({
      method: 'GET',
      key,
      expiresSeconds: 10,
      nowSeconds: Math.floor(Date.now() / 1000) - 120,
    });
    const expiredRes = await fetch(expired);
    assert.equal(expiredRes.status, 403);
    await expiredRes.text();

    for (let i = 1; i <= 5; i += 1) {
      mockCos.putObject(`assets/beta-old/f${i}.bin`, `file-${i}`);
    }
    mockCos.putObject('assets/beta-old2/keep.bin', 'keep');
    mockCos.putObject('assets/beta-new/keep.bin', 'keep');

    const cleanup = await client.deletePrefix('assets/beta-old/');
    assert.equal(cleanup.deleted, 5);
    assert.deepEqual(
      cleanup.keys.slice().sort(),
      [1, 2, 3, 4, 5].map((i) => `assets/beta-old/f${i}.bin`),
    );
    assert.deepEqual(mockCos.keys('assets/beta-old/'), []);
    assert.deepEqual(mockCos.keys('assets/beta-old2/'), ['assets/beta-old2/keep.bin']);
    assert.deepEqual(mockCos.keys('assets/beta-new/'), ['assets/beta-new/keep.bin']);

    const emptyCleanup = await client.deletePrefix('assets/does-not-exist/');
    assert.equal(emptyCleanup.deleted, 0);
  } finally {
    await mockCos.close();
    await fsp.rm(tempDir, { recursive: true, force: true });
  }
});
