'use strict';

const http = require('node:http');
const crypto = require('node:crypto');

function cosEncodeRef(value) {
  return encodeURIComponent(String(value)).replace(
    /[!'()*]/g,
    (ch) => `%${ch.charCodeAt(0).toString(16).toUpperCase()}`,
  );
}

function hmacSha1Hex(key, data) {
  return crypto.createHmac('sha1', key).update(data).digest('hex');
}

function sha1Hex(data) {
  return crypto.createHash('sha1').update(data).digest('hex');
}

function md5Hex(buffer) {
  return crypto.createHash('md5').update(buffer).digest('hex');
}

function xmlEscape(value) {
  return String(value)
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&apos;');
}

function verifyPresignedRequest(req, url, { secretId, secretKey, nowSeconds }) {
  const qp = url.searchParams;
  if (qp.get('q-sign-algorithm') !== 'sha1') {
    return { ok: false, reason: 'bad algorithm' };
  }
  if (qp.get('q-ak') !== secretId) {
    return { ok: false, reason: 'bad access key' };
  }
  const keyTime = qp.get('q-key-time');
  const signTime = qp.get('q-sign-time');
  if (!keyTime || keyTime !== signTime) {
    return { ok: false, reason: 'bad sign time' };
  }
  const match = /^(\d+);(\d+)$/.exec(keyTime);
  if (!match) return { ok: false, reason: 'bad key time format' };
  const start = Number(match[1]);
  const end = Number(match[2]);
  const now = nowSeconds !== undefined ? nowSeconds : Math.floor(Date.now() / 1000);
  if (now < start - 5) return { ok: false, reason: 'signature not yet valid' };
  if (now > end) return { ok: false, reason: 'signature expired' };

  const headerList = qp.get('q-header-list') || '';
  const headerNames = headerList ? headerList.split(';').filter(Boolean) : [];
  const headerEntries = headerNames.map((rawName) => {
    const lower = rawName.toLowerCase();
    const value = req.headers[lower] !== undefined ? String(req.headers[lower]).trim() : '';
    return [cosEncodeRef(lower), cosEncodeRef(value)];
  });
  headerEntries.sort((a, b) => (a[0] < b[0] ? -1 : a[0] > b[0] ? 1 : 0));
  const httpHeaders = headerEntries.map(([k, v]) => `${k}=${v}`).join('&');

  const paramList = qp.get('q-url-param-list') || '';
  const paramNames = paramList ? paramList.split(';').filter(Boolean) : [];
  const paramEntries = paramNames.map((rawName) => {
    const lower = rawName.toLowerCase();
    const value = qp.get(rawName) !== null ? qp.get(rawName) : (qp.get(lower) ?? '');
    return [cosEncodeRef(lower), cosEncodeRef(value)];
  });
  paramEntries.sort((a, b) => (a[0] < b[0] ? -1 : a[0] > b[0] ? 1 : 0));
  const httpParameters = paramEntries.map(([k, v]) => `${k}=${v}`).join('&');

  const decodedPath = decodeURIComponent(url.pathname);
  const httpString = `${req.method.toLowerCase()}\n${decodedPath}\n${httpParameters}\n${httpHeaders}\n`;
  const signKey = hmacSha1Hex(secretKey, keyTime);
  const stringToSign = `sha1\n${keyTime}\n${sha1Hex(httpString)}\n`;
  const expected = hmacSha1Hex(signKey, stringToSign);
  const provided = qp.get('q-signature');
  if (typeof provided !== 'string' || provided.length !== expected.length) {
    return { ok: false, reason: 'bad signature format' };
  }
  const providedBuf = Buffer.from(provided, 'utf8');
  const expectedBuf = Buffer.from(expected, 'utf8');
  if (!crypto.timingSafeEqual(providedBuf, expectedBuf)) {
    return { ok: false, reason: 'signature mismatch' };
  }
  return { ok: true };
}

async function startMockCos(options = {}) {
  const bucket = options.bucket || 'test-bucket-1250000000';
  const region = options.region || 'ap-shanghai';
  const secretId = options.secretId || 'test-secret-id';
  const secretKey = options.secretKey || 'test-secret-key';
  const objects = new Map();
  const requests = [];
  const putCounts = new Map();
  const failingPutKeys = new Set();
  let failAllPuts = false;
  let nowSeconds = options.nowSeconds;
  const listPageSize = Number(options.listPageSize) > 0 ? Math.floor(Number(options.listPageSize)) : 0;

  function sendXml(req, res, status, xml) {
    const body = Buffer.from(xml, 'utf8');
    res.writeHead(status, {
      'Content-Type': 'application/xml',
      'Content-Length': body.length,
    });
    if (req.method === 'HEAD') res.end();
    else res.end(body);
  }

  function sendError(req, res, status, code, message) {
    sendXml(
      req,
      res,
      status,
      `<?xml version="1.0" encoding="UTF-8"?><Error><Code>${xmlEscape(code)}</Code>`
      + `<Message>${xmlEscape(message)}</Message></Error>`,
    );
  }

  function readBody(req) {
    return new Promise((resolve, reject) => {
      const chunks = [];
      let total = 0;
      req.on('data', (chunk) => {
        total += chunk.length;
        chunks.push(chunk);
      });
      req.on('end', () => resolve(Buffer.concat(chunks, total)));
      req.on('error', reject);
    });
  }

  const server = http.createServer(async (req, res) => {
    try {
      const url = new URL(req.url || '/', 'http://localhost');
      const key = decodeURIComponent(url.pathname.replace(/^\/+/, ''));
      const verified = verifyPresignedRequest(req, url, { secretId, secretKey, nowSeconds });
      if (!verified.ok) {
        requests.push({ method: req.method, key, status: 403, reason: verified.reason });
        return sendError(req, res, 403, 'AccessDenied', verified.reason);
      }

      if (req.method === 'HEAD' && key !== '') {
        const object = objects.get(key);
        if (!object) {
          requests.push({ method: req.method, key, status: 404 });
          res.writeHead(404, { 'Content-Length': '0' });
          res.end();
          return;
        }
        const etag = `"${md5Hex(object)}"`;
        requests.push({ method: req.method, key, status: 200 });
        res.writeHead(200, {
          'Content-Length': String(object.length),
          ETag: etag,
        });
        res.end();
        return;
      }

      if (req.method === 'GET' && key === '') {
        const prefix = url.searchParams.get('prefix') || '';
        const marker = url.searchParams.get('marker') || '';
        const requestedMaxKeys = Number(url.searchParams.get('max-keys') || '1000');
        const maxKeys = Number.isFinite(requestedMaxKeys) && requestedMaxKeys > 0
          ? requestedMaxKeys
          : 1000;
        const pageLimit = listPageSize > 0 ? Math.min(maxKeys, listPageSize) : maxKeys;
        const matched = [...objects.keys()]
          .filter((name) => name.startsWith(prefix))
          .filter((name) => (marker ? name > marker : true))
          .sort();
        const page = matched.slice(0, pageLimit);
        const truncated = matched.length > page.length;
        const parts = [
          '<?xml version="1.0" encoding="UTF-8"?>',
          '<ListBucketResult>',
          `<Name>${xmlEscape(bucket)}</Name>`,
          `<Prefix>${xmlEscape(prefix)}</Prefix>`,
          `<Marker>${xmlEscape(marker)}</Marker>`,
          `<MaxKeys>${maxKeys}</MaxKeys>`,
          `<IsTruncated>${truncated ? 'true' : 'false'}</IsTruncated>`,
        ];
        if (truncated && page.length > 0) {
          parts.push(`<NextMarker>${xmlEscape(page[page.length - 1])}</NextMarker>`);
        }
        for (const name of page) {
          const object = objects.get(name);
          parts.push(
            `<Contents><Key>${xmlEscape(name)}</Key><Size>${object.length}</Size>`
            + `<ETag>"${md5Hex(object)}"</ETag></Contents>`,
          );
        }
        parts.push('</ListBucketResult>');
        requests.push({ method: req.method, key, status: 200, list: true, prefix });
        return sendXml(req, res, 200, parts.join(''));
      }

      if (req.method === 'GET') {
        const object = objects.get(key);
        if (!object) {
          requests.push({ method: req.method, key, status: 404 });
          return sendError(req, res, 404, 'NoSuchKey', 'object not found');
        }
        requests.push({ method: req.method, key, status: 200 });
        res.writeHead(200, {
          'Content-Type': 'application/octet-stream',
          'Content-Length': object.length,
          ETag: `"${md5Hex(object)}"`,
        });
        res.end(object);
        return;
      }

      if (req.method === 'PUT' && key !== '') {
        const body = await readBody(req);
        if (failAllPuts || failingPutKeys.has(key)) {
          requests.push({ method: req.method, key, status: 500 });
          return sendError(req, res, 500, 'InternalError', 'simulated upload failure');
        }
        objects.set(key, body);
        putCounts.set(key, (putCounts.get(key) || 0) + 1);
        requests.push({ method: req.method, key, status: 200 });
        res.writeHead(200, {
          'Content-Length': '0',
          ETag: `"${md5Hex(body)}"`,
        });
        res.end();
        return;
      }

      if (req.method === 'DELETE' && key !== '') {
        objects.delete(key);
        requests.push({ method: req.method, key, status: 204 });
        res.writeHead(204, { 'Content-Length': '0' });
        res.end();
        return;
      }

      requests.push({ method: req.method, key, status: 405 });
      return sendError(req, res, 405, 'MethodNotAllowed', 'unsupported method');
    } catch (err) {
      requests.push({ method: req.method, status: 500, error: err.message });
      if (!res.headersSent) sendError(req, res, 500, 'InternalError', err.message);
      else res.destroy();
    }
  });

  await new Promise((resolve) => server.listen(0, '127.0.0.1', resolve));
  const baseUrl = `http://127.0.0.1:${server.address().port}`;

  return {
    baseUrl,
    bucket,
    region,
    secretId,
    secretKey,
    objects,
    requests,
    setNowSeconds(value) {
      nowSeconds = value;
    },
    putObject(key, content) {
      const buffer = Buffer.isBuffer(content) ? content : Buffer.from(content);
      objects.set(key, buffer);
      return buffer;
    },
    getObject(key) {
      return objects.get(key);
    },
    hasObject(key) {
      return objects.has(key);
    },
    keys(prefix = '') {
      return [...objects.keys()].filter((key) => key.startsWith(prefix)).sort();
    },
    putCount(key) {
      return putCounts.get(key) || 0;
    },
    failPut(key, enabled = true) {
      if (enabled) failingPutKeys.add(key);
      else failingPutKeys.delete(key);
    },
    setFailAllPuts(value) {
      failAllPuts = Boolean(value);
    },
    requestsFor(method, key) {
      return requests.filter((entry) => entry.method === method && entry.key === key);
    },
    close() {
      return new Promise((resolve) => {
        if (typeof server.closeAllConnections === 'function') server.closeAllConnections();
        server.close(() => resolve());
      });
    },
  };
}

module.exports = {
  cosEncodeRef,
  hmacSha1Hex,
  sha1Hex,
  startMockCos,
  verifyPresignedRequest,
};
