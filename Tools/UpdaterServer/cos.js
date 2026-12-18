'use strict';

const fs = require('node:fs');
const fsp = fs.promises;
const crypto = require('node:crypto');

const COS_NO_PROXY_DOMAINS = ['.myqcloud.com', '.tencentcos.cn'];
const DEFAULT_SIGN_EXPIRES_SECONDS = 300;

function isTruthy(value) {
  return /^(1|true|yes|on)$/i.test(String(value || '').trim());
}

function ensureCosNoProxy(env = process.env) {
  if (!isTruthy(env.NODE_USE_ENV_PROXY)) return false;
  let changed = false;
  for (const name of ['NO_PROXY', 'no_proxy']) {
    if (name === 'no_proxy' && env[name] === undefined) continue;
    const parts = String(env[name] || '')
      .split(',')
      .map((entry) => entry.trim())
      .filter(Boolean);
    for (const domain of COS_NO_PROXY_DOMAINS) {
      if (!parts.includes(domain)) {
        parts.push(domain);
        changed = true;
      }
    }
    env[name] = parts.join(',');
  }
  return changed;
}

function cosUrlEncode(value) {
  return encodeURIComponent(String(value)).replace(
    /[!'()*]/g,
    (ch) => `%${ch.charCodeAt(0).toString(16).toUpperCase()}`,
  );
}

function buildCanonicalPairs(pairs) {
  const map = new Map();
  for (const [rawKey, rawValue] of pairs) {
    if (rawValue === undefined || rawValue === null) continue;
    const key = cosUrlEncode(String(rawKey).toLowerCase());
    const value = cosUrlEncode(rawValue);
    map.set(key, value);
  }
  const keys = [...map.keys()].sort();
  return {
    list: keys.join(';'),
    params: keys.map((key) => `${key}=${map.get(key)}`).join('&'),
    pairsEncoded: keys.map((key) => [key, map.get(key)]),
  };
}

function normalizeObjectKey(key) {
  const raw = String(key === undefined || key === null ? '' : key).replace(/^\/+/, '');
  if (raw === '') return '';
  const segments = raw.split('/');
  for (const segment of segments) {
    if (segment === '.' || segment === '..' || segment.includes('\\') || segment.includes('\0')) {
      throw new Error(`invalid COS object key: ${key}`);
    }
  }
  return raw;
}

function stripEtag(value) {
  if (typeof value !== 'string') return null;
  const trimmed = value.trim();
  if (trimmed === '') return null;
  return trimmed.replace(/^"+|"+$/g, '');
}

function decodeXmlText(value) {
  return String(value).replace(/&(#x[0-9a-fA-F]+|#\d+|amp|lt|gt|quot|apos);/g, (match, entity) => {
    switch (entity) {
      case 'amp': return '&';
      case 'lt': return '<';
      case 'gt': return '>';
      case 'quot': return '"';
      case 'apos': return '\'';
      default:
        if (entity.startsWith('#x') || entity.startsWith('#X')) {
          const code = Number.parseInt(entity.slice(2), 16);
          return Number.isFinite(code) ? String.fromCodePoint(code) : match;
        }
        if (entity.startsWith('#')) {
          const code = Number.parseInt(entity.slice(1), 10);
          return Number.isFinite(code) ? String.fromCodePoint(code) : match;
        }
        return match;
    }
  });
}

function extractXmlTag(xml, tag) {
  const match = new RegExp(`<${tag}>([\\s\\S]*?)<\\/${tag}>`, 'i').exec(xml);
  return match ? decodeXmlText(match[1]) : '';
}

function parseListedKeys(xml) {
  const keys = [];
  const contentsRe = /<Contents>([\s\S]*?)<\/Contents>/gi;
  let match;
  while ((match = contentsRe.exec(xml)) !== null) {
    const key = extractXmlTag(match[1], 'Key');
    if (key) keys.push(key);
  }
  return keys;
}

function guessContentType(fileName) {
  const lower = String(fileName || '').toLowerCase();
  if (lower.endsWith('.json')) return 'application/json';
  if (lower.endsWith('.zip')) return 'application/zip';
  if (lower.endsWith('.png')) return 'image/png';
  if (lower.endsWith('.jpg') || lower.endsWith('.jpeg')) return 'image/jpeg';
  if (lower.endsWith('.txt') || lower.endsWith('.md')) return 'text/plain; charset=utf-8';
  return 'application/octet-stream';
}

function createCosClient(config) {
  if (!config || typeof config !== 'object') {
    throw new Error('COS config is required');
  }
  ensureCosNoProxy();

  const bucket = String(config.cosBucket || '').trim();
  const region = String(config.cosRegion || '').trim();
  const secretId = String(config.cosSecretId || '').trim();
  const secretKey = String(config.cosSecretKey || '').trim();
  if (!bucket || !region || !secretId || !secretKey) {
    throw new Error('COS client requires cosBucket, cosRegion, cosSecretId and cosSecretKey');
  }
  const prefix = config.cosPrefix === undefined || config.cosPrefix === null
    ? 'assets'
    : String(config.cosPrefix).trim().replace(/^\/+|\/+$/g, '');
  const signExpiresSeconds = Number.isFinite(Number(config.cosSignExpiresSeconds))
    && Number(config.cosSignExpiresSeconds) > 0
    ? Math.floor(Number(config.cosSignExpiresSeconds))
    : DEFAULT_SIGN_EXPIRES_SECONDS;
  const internalUpload = Boolean(config.cosInternalUpload);
  const requestTimeoutMs = Number(config.requestTimeoutMs) > 0 ? Number(config.requestTimeoutMs) : 15000;
  const uploadTimeoutMs = Number(config.downloadTimeoutMs) > 0 ? Number(config.downloadTimeoutMs) : 120000;

  const publicOrigin = String(
    config.cosEndpoint || `https://${bucket}.cos.${region}.myqcloud.com`,
  ).replace(/\/+$/, '');
  const internalOrigin = internalUpload
    ? String(
      config.cosInternalEndpoint || `https://${bucket}.cos-internal.${region}.tencentcos.cn`,
    ).replace(/\/+$/, '')
    : publicOrigin;

  for (const [label, origin] of [['public', publicOrigin], ['internal', internalOrigin]]) {
    let parsed;
    try {
      parsed = new URL(origin);
    } catch {
      throw new Error(`invalid COS ${label} endpoint: ${origin}`);
    }
    if (parsed.protocol !== 'http:' && parsed.protocol !== 'https:') {
      throw new Error(`COS ${label} endpoint must use http or https`);
    }
  }

  function resolveOrigin({ internal = false, hostOverride = undefined } = {}) {
    const baseOrigin = internal ? internalOrigin : publicOrigin;
    if (!hostOverride) return baseOrigin;
    const override = String(hostOverride).trim();
    if (/^https?:\/\//i.test(override)) {
      return override.replace(/\/+$/, '');
    }
    const parsed = new URL(baseOrigin);
    return `${parsed.protocol}//${override}`;
  }

  function signUrl(options = {}) {
    const {
      method = 'GET',
      key = '',
      expiresSeconds = signExpiresSeconds,
      hostOverride = undefined,
      query = undefined,
      headers = undefined,
      internal = false,
      nowSeconds = undefined,
    } = options;

    const ttl = Number(expiresSeconds);
    if (!Number.isFinite(ttl) || ttl <= 0) {
      throw new Error(`invalid COS signature expiry: ${expiresSeconds}`);
    }
    const now = nowSeconds !== undefined && Number.isFinite(Number(nowSeconds))
      ? Math.floor(Number(nowSeconds))
      : Math.floor(Date.now() / 1000);
    const keyTime = `${now};${now + Math.floor(ttl)}`;

    const origin = resolveOrigin({ internal, hostOverride });
    const host = new URL(origin).host;
    const cleanKey = normalizeObjectKey(key);
    const encodedPath = `/${cleanKey.split('/').map(cosUrlEncode).join('/')}`;
    const signPath = `/${cleanKey}`;

    const signedHeaderPairs = [['host', host]];
    if (headers && typeof headers === 'object') {
      for (const [name, value] of Object.entries(headers)) {
        if (value === undefined || value === null) continue;
        const lower = String(name).toLowerCase();
        if (lower === 'host') continue;
        signedHeaderPairs.push([name, String(value).trim()]);
      }
    }
    const canonicalHeaders = buildCanonicalPairs(signedHeaderPairs);

    const queryPairs = [];
    if (query && typeof query === 'object') {
      for (const [name, value] of Object.entries(query)) {
        if (value === undefined || value === null) continue;
        queryPairs.push([name, String(value)]);
      }
    }
    const canonicalQuery = buildCanonicalPairs(queryPairs);

    const httpMethod = String(method || 'GET').toLowerCase();
    const httpString = `${httpMethod}\n${signPath}\n${canonicalQuery.params}\n${canonicalHeaders.params}\n`;
    const signKey = crypto.createHmac('sha1', secretKey).update(keyTime).digest('hex');
    const httpStringSha1 = crypto.createHash('sha1').update(httpString, 'utf8').digest('hex');
    const stringToSign = `sha1\n${keyTime}\n${httpStringSha1}\n`;
    const signature = crypto.createHmac('sha1', signKey).update(stringToSign).digest('hex');

    const urlParams = [];
    for (const [name, value] of canonicalQuery.pairsEncoded) {
      urlParams.push(`${name}=${value}`);
    }
    urlParams.push(`q-sign-algorithm=sha1`);
    urlParams.push(`q-ak=${cosUrlEncode(secretId)}`);
    urlParams.push(`q-sign-time=${encodeURIComponent(keyTime)}`);
    urlParams.push(`q-key-time=${encodeURIComponent(keyTime)}`);
    urlParams.push(`q-header-list=${cosUrlEncode(canonicalHeaders.list)}`);
    urlParams.push(`q-url-param-list=${cosUrlEncode(canonicalQuery.list)}`);
    urlParams.push(`q-signature=${signature}`);

    return `${origin}${encodedPath}?${urlParams.join('&')}`;
  }

  function buildTimeout(ms) {
    return AbortSignal.timeout(ms);
  }

  async function headObject(key) {
    const url = signUrl({ method: 'HEAD', key, internal: true });
    let res;
    try {
      res = await fetch(url, {
        method: 'HEAD',
        redirect: 'manual',
        signal: buildTimeout(requestTimeoutMs),
      });
    } catch (err) {
      throw new Error(`COS HEAD ${key} failed: ${err && err.message ? err.message : err}`);
    }
    if (res.status === 200) {
      const lengthHeader = res.headers.get('content-length');
      const parsedLength = lengthHeader === null ? NaN : Number(lengthHeader);
      return {
        exists: true,
        contentLength: Number.isFinite(parsedLength) ? parsedLength : null,
        etag: stripEtag(res.headers.get('etag')),
      };
    }
    if (res.status === 404) {
      return { exists: false, contentLength: null, etag: null };
    }
    let snippet = '';
    try {
      snippet = (await res.text()).replace(/\s+/g, ' ').trim().slice(0, 200);
    } catch {
      // ignore body read failure
    }
    throw new Error(`COS HEAD ${key} failed: HTTP ${res.status}${snippet ? ` (${snippet})` : ''}`);
  }

  async function uploadFile(key, filePath, contentType = 'application/octet-stream', options = {}) {
    const force = options && options.force === true;
    let stat;
    try {
      stat = await fsp.stat(filePath);
    } catch (err) {
      throw new Error(`COS upload ${key} failed: cannot stat ${filePath}: ${err && err.message ? err.message : err}`);
    }
    if (!stat.isFile()) {
      throw new Error(`COS upload ${key} failed: ${filePath} is not a file`);
    }

    if (!force) {
      const head = await headObject(key);
      if (head.exists && head.contentLength === stat.size) {
        return { skipped: true, key, size: stat.size, etag: head.etag };
      }
    }

    const url = signUrl({ method: 'PUT', key, internal: true });
    const stream = fs.createReadStream(filePath);
    let res;
    try {
      res = await fetch(url, {
        method: 'PUT',
        headers: {
          'Content-Type': contentType || 'application/octet-stream',
          'Content-Length': String(stat.size),
        },
        body: stream,
        duplex: 'half',
        redirect: 'manual',
        signal: buildTimeout(uploadTimeoutMs),
      });
    } catch (err) {
      stream.destroy();
      throw new Error(`COS upload ${key} failed: ${err && err.message ? err.message : err}`);
    }
    let text = '';
    try {
      text = await res.text();
    } catch {
      // ignore body read failure
    }
    if (res.status !== 200) {
      const snippet = text.replace(/\s+/g, ' ').trim().slice(0, 200);
      throw new Error(`COS upload ${key} failed: HTTP ${res.status}${snippet ? ` (${snippet})` : ''}`);
    }
    return {
      skipped: false,
      key,
      size: stat.size,
      etag: stripEtag(res.headers.get('etag')),
    };
  }

  async function deletePrefix(prefixValue) {
    const cleanPrefix = String(prefixValue === undefined || prefixValue === null ? '' : prefixValue)
      .replace(/^\/+/, '');
    const deletedKeys = [];
    let marker = '';
    for (;;) {
      const query = { prefix: cleanPrefix, 'max-keys': '1000' };
      if (marker) query.marker = marker;
      const listUrl = signUrl({ method: 'GET', key: '', internal: true, query });
      let listRes;
      try {
        listRes = await fetch(listUrl, {
          method: 'GET',
          redirect: 'manual',
          signal: buildTimeout(requestTimeoutMs),
        });
      } catch (err) {
        throw new Error(`COS list ${cleanPrefix} failed: ${err && err.message ? err.message : err}`);
      }
      const xml = await listRes.text().catch(() => '');
      if (listRes.status !== 200) {
        const snippet = xml.replace(/\s+/g, ' ').trim().slice(0, 200);
        throw new Error(`COS list ${cleanPrefix} failed: HTTP ${listRes.status}${snippet ? ` (${snippet})` : ''}`);
      }
      const keys = parseListedKeys(xml);
      if (keys.length === 0) break;
      for (const objectKey of keys) {
        const deleteUrl = signUrl({ method: 'DELETE', key: objectKey, internal: true });
        let deleteRes;
        try {
          deleteRes = await fetch(deleteUrl, {
            method: 'DELETE',
            redirect: 'manual',
            signal: buildTimeout(requestTimeoutMs),
          });
        } catch (err) {
          throw new Error(`COS delete ${objectKey} failed: ${err && err.message ? err.message : err}`);
        }
        const bodyText = await deleteRes.text().catch(() => '');
        if (![200, 204, 404].includes(deleteRes.status)) {
          const snippet = bodyText.replace(/\s+/g, ' ').trim().slice(0, 200);
          throw new Error(
            `COS delete ${objectKey} failed: HTTP ${deleteRes.status}${snippet ? ` (${snippet})` : ''}`,
          );
        }
        deletedKeys.push(objectKey);
      }
      const truncated = /<IsTruncated>\s*true\s*<\/IsTruncated>/i.test(xml);
      if (!truncated) break;
      const nextMarker = extractXmlTag(xml, 'NextMarker');
      marker = nextMarker || keys[keys.length - 1];
      if (!marker) break;
    }
    return { deleted: deletedKeys.length, keys: deletedKeys };
  }

  return {
    bucket,
    region,
    prefix,
    signExpiresSeconds,
    internalUpload,
    publicOrigin,
    internalOrigin,
    guessContentType,
    signUrl,
    headObject,
    uploadFile,
    deletePrefix,
  };
}

module.exports = {
  COS_NO_PROXY_DOMAINS,
  cosUrlEncode,
  createCosClient,
  ensureCosNoProxy,
  guessContentType,
  parseListedKeys,
};
