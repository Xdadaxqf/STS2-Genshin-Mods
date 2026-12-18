'use strict';

const http = require('node:http');
const fs = require('node:fs');
const fsp = fs.promises;
const path = require('node:path');
const crypto = require('node:crypto');

const { loadConfig, isCosEnabled } = require('./config');
const { createCosClient, ensureCosNoProxy } = require('./cos');
const {
  SyncManager,
  buildHealth,
  cleanupStaleTmp,
} = require('./sync');

const MANIFEST_CACHE_CONTROL = 'public, max-age=15';
const ASSET_CACHE_CONTROL = 'public, max-age=31536000, immutable';
const SAFE_SEGMENT_RE = /^[A-Za-z0-9][A-Za-z0-9._-]*$/;

function sendJson(res, status, body, extraHeaders = {}) {
  const payload = Buffer.from(`${JSON.stringify(body)}\n`, 'utf8');
  res.writeHead(status, {
    'Content-Type': 'application/json; charset=utf-8',
    'Content-Length': payload.length,
    'Cache-Control': 'no-store',
    'X-Content-Type-Options': 'nosniff',
    ...extraHeaders,
  });
  res.end(payload);
}

function methodNotAllowed(res, allowed) {
  sendJson(res, 405, { ok: false, error: 'method not allowed' }, { Allow: allowed.join(', ') });
}

function safeEqual(a, b) {
  const ha = crypto.createHash('sha256').update(String(a), 'utf8').digest();
  const hb = crypto.createHash('sha256').update(String(b), 'utf8').digest();
  return crypto.timingSafeEqual(ha, hb);
}

function verifySignature(secret, rawBody, header) {
  if (!secret) return { ok: false, reason: 'webhook secret not configured' };
  if (typeof header !== 'string' || header.trim() === '') {
    return { ok: false, reason: 'missing X-Hub-Signature-256 header' };
  }
  const match = /^sha256=([0-9a-fA-F]{64})$/.exec(header.trim());
  if (!match) return { ok: false, reason: 'invalid signature format' };
  const expected = crypto.createHmac('sha256', secret).update(rawBody).digest();
  const provided = Buffer.from(match[1], 'hex');
  if (provided.length !== expected.length || !crypto.timingSafeEqual(provided, expected)) {
    return { ok: false, reason: 'invalid signature' };
  }
  return { ok: true };
}

function isAuthorizedBearer(header, token) {
  if (!token || typeof header !== 'string') return false;
  const match = /^Bearer\s+(.+)$/i.exec(header.trim());
  if (!match) return false;
  return safeEqual(match[1].trim(), token);
}

function etagMatches(header, etag) {
  if (typeof header !== 'string' || header.trim() === '') return false;
  return header
    .split(',')
    .map((part) => part.trim())
    .some((part) => part === '*' || part.replace(/^W\//, '') === etag);
}

function parseRange(header, size) {
  if (typeof header !== 'string') return null;
  const value = header.trim();
  if (!/^bytes=/i.test(value)) return null;
  const match = /^bytes\s*=\s*(\d*)\s*-\s*(\d*)$/i.exec(value);
  if (!match) return false;
  const startText = match[1];
  const endText = match[2];
  if (startText === '' && endText === '') return false;
  if (startText === '') {
    const suffix = Number(endText);
    if (!Number.isSafeInteger(suffix) || suffix <= 0 || size <= 0) return false;
    const start = Math.max(size - suffix, 0);
    return { start, end: size - 1 };
  }
  const start = Number(startText);
  if (!Number.isSafeInteger(start) || start < 0 || start >= size) return false;
  let end = endText === '' ? size - 1 : Number(endText);
  if (!Number.isSafeInteger(end)) return false;
  if (end < start) return false;
  if (end >= size) end = size - 1;
  return { start, end };
}

function ifRangeMatches(value, etag, lastModified) {
  if (typeof value !== 'string') return false;
  const trimmed = value.trim();
  if (trimmed === etag) return true;
  return trimmed === lastModified;
}

function readRequestBody(req, limit) {
  return new Promise((resolve, reject) => {
    const chunks = [];
    let total = 0;
    let tooLarge = false;
    req.on('data', (chunk) => {
      if (tooLarge) return;
      total += chunk.length;
      if (total > limit) {
        tooLarge = true;
        chunks.length = 0;
        return;
      }
      chunks.push(chunk);
    });
    req.on('end', () => {
      if (tooLarge) {
        const err = new Error('request body too large');
        err.statusCode = 413;
        reject(err);
        return;
      }
      resolve(Buffer.concat(chunks, total));
    });
    req.on('aborted', () => reject(new Error('request aborted')));
    req.on('error', reject);
  });
}

function buildCosSignedManifest(manifest, { config, cosClient }) {
  const clone = JSON.parse(JSON.stringify(manifest));
  const base = String(config.publicBaseUrl || '').replace(/\/+$/, '');
  const tag = typeof clone.release_tag === 'string' && clone.release_tag ? clone.release_tag : '';
  const prefix = String(config.cosPrefix || 'assets').replace(/^\/+|\/+$/g, '');
  const expiresSeconds = config.cosSignExpiresSeconds || 300;
  const mods = Array.isArray(clone.mods) ? clone.mods : [];
  for (const mod of mods) {
    if (!mod || typeof mod !== 'object') continue;
    if (Array.isArray(mod.files)) {
      for (const file of mod.files) {
        if (!file || typeof file !== 'object' || typeof file.asset_name !== 'string') continue;
        if (!file.path && typeof file.file_name === 'string' && file.file_name) {
          file.path = file.file_name;
        }
        const key = prefix ? `${prefix}/${tag}/${file.asset_name}` : `${tag}/${file.asset_name}`;
        file.url = cosClient.signUrl({ method: 'GET', key, expiresSeconds });
        file.fallback_url = `${base}/assets/${tag}/${file.asset_name}`;
      }
    } else if (typeof mod.archive_name === 'string') {
      const key = prefix ? `${prefix}/${tag}/${mod.archive_name}` : `${tag}/${mod.archive_name}`;
      mod.url = cosClient.signUrl({ method: 'GET', key, expiresSeconds });
      mod.fallback_url = `${base}/assets/${tag}/${mod.archive_name}`;
    }
  }
  return clone;
}

async function handleManifest(req, res, config, cosClient = null) {
  if (req.method !== 'GET' && req.method !== 'HEAD') {
    return methodNotAllowed(res, ['GET', 'HEAD']);
  }
  const manifestPath = path.join(config.dataDir, 'manifest.json');
  let bytes;
  try {
    const stat = await fsp.stat(manifestPath);
    if (!stat.isFile()) throw Object.assign(new Error('manifest not found'), { code: 'ENOENT' });
    bytes = await fsp.readFile(manifestPath);
  } catch (err) {
    if (err && err.code === 'ENOENT') {
      return sendJson(res, 404, { ok: false, error: 'manifest not available' });
    }
    throw err;
  }

  if (cosClient) {
    let manifest;
    try {
      manifest = JSON.parse(bytes.toString('utf8'));
    } catch {
      throw new Error('cached manifest.json is not valid JSON');
    }
    if (!manifest || typeof manifest !== 'object' || Array.isArray(manifest)) {
      throw new Error('cached manifest.json must be a JSON object');
    }
    const signed = buildCosSignedManifest(manifest, { config, cosClient });
    const payload = Buffer.from(`${JSON.stringify(signed, null, 2)}\n`, 'utf8');
    const headers = {
      'Content-Type': 'application/json; charset=utf-8',
      'Cache-Control': 'no-store',
      'Content-Length': payload.length,
      'X-Content-Type-Options': 'nosniff',
    };
    res.writeHead(200, headers);
    if (req.method === 'HEAD') res.end();
    else res.end(payload);
    return;
  }

  const etag = `"${crypto.createHash('sha256').update(bytes).digest('hex').slice(0, 32)}"`;
  const headers = {
    'Content-Type': 'application/json; charset=utf-8',
    'Cache-Control': MANIFEST_CACHE_CONTROL,
    ETag: etag,
    'X-Content-Type-Options': 'nosniff',
  };
  if (etagMatches(req.headers['if-none-match'], etag)) {
    res.writeHead(304, headers);
    res.end();
    return;
  }
  headers['Content-Length'] = bytes.length;
  res.writeHead(200, headers);
  if (req.method === 'HEAD') res.end();
  else res.end(bytes);
}

async function handleAsset(req, res, config, url) {
  if (req.method !== 'GET' && req.method !== 'HEAD') {
    return methodNotAllowed(res, ['GET', 'HEAD']);
  }
  const segments = url.pathname.split('/');
  if (segments.length !== 4) {
    return sendJson(res, 404, { ok: false, error: 'asset not found' });
  }
  let tag;
  let file;
  try {
    tag = decodeURIComponent(segments[2]);
    file = decodeURIComponent(segments[3]);
  } catch {
    return sendJson(res, 400, { ok: false, error: 'malformed path' });
  }
  if (!SAFE_SEGMENT_RE.test(tag) || !SAFE_SEGMENT_RE.test(file)) {
    return sendJson(res, 404, { ok: false, error: 'asset not found' });
  }

  const assetsRoot = path.resolve(config.dataDir, 'assets');
  const filePath = path.resolve(assetsRoot, tag, file);
  const relative = path.relative(assetsRoot, filePath);
  if (!relative || relative.startsWith('..') || path.isAbsolute(relative)) {
    return sendJson(res, 404, { ok: false, error: 'asset not found' });
  }

  let stat;
  try {
    stat = await fsp.stat(filePath);
  } catch (err) {
    if (err && (err.code === 'ENOENT' || err.code === 'ENOTDIR')) {
      return sendJson(res, 404, { ok: false, error: 'asset not found' });
    }
    throw err;
  }
  if (!stat.isFile()) {
    return sendJson(res, 404, { ok: false, error: 'asset not found' });
  }

  const size = stat.size;
  const etag = `"${size.toString(16)}-${Math.floor(stat.mtimeMs).toString(16)}"`;
  const lastModified = stat.mtime.toUTCString();
  const headers = {
    'Content-Type': file.toLowerCase().endsWith('.zip')
      ? 'application/zip'
      : 'application/octet-stream',
    'Accept-Ranges': 'bytes',
    'Cache-Control': ASSET_CACHE_CONTROL,
    ETag: etag,
    'Last-Modified': lastModified,
    'X-Content-Type-Options': 'nosniff',
  };

  if (
    !req.headers.range
    && etagMatches(req.headers['if-none-match'], etag)
  ) {
    res.writeHead(304, headers);
    res.end();
    return;
  }

  let rangeHeader = req.headers.range;
  if (rangeHeader && req.headers['if-range']) {
    if (!ifRangeMatches(req.headers['if-range'], etag, lastModified)) {
      rangeHeader = undefined;
    }
  }

  let start = 0;
  let end = size - 1;
  let status = 200;
  if (rangeHeader) {
    const parsed = parseRange(rangeHeader, size);
    if (parsed === false) {
      res.writeHead(416, {
        ...headers,
        'Cache-Control': 'no-store',
        'Content-Type': 'text/plain; charset=utf-8',
        'Content-Range': `bytes */${size}`,
      });
      res.end('Requested Range Not Satisfiable\n');
      return;
    }
    if (parsed) {
      start = parsed.start;
      end = parsed.end;
      status = 206;
      headers['Content-Range'] = `bytes ${start}-${end}/${size}`;
    }
  }

  const length = end >= start ? end - start + 1 : 0;
  headers['Content-Length'] = length;
  res.writeHead(status, headers);
  if (req.method === 'HEAD' || length === 0) {
    res.end();
    return;
  }

  const stream = fs.createReadStream(filePath, { start, end });
  stream.on('error', (err) => {
    if (!res.headersSent) {
      sendJson(res, 500, { ok: false, error: 'failed to read asset' });
    } else {
      res.destroy(err);
    }
  });
  res.on('close', () => {
    if (!stream.destroyed) stream.destroy();
  });
  stream.pipe(res);
}

async function handleWebhook(req, res, config, manager, logger) {
  if (req.method !== 'POST') return methodNotAllowed(res, ['POST']);
  if (!config.webhookSecret) {
    return sendJson(res, 503, { ok: false, error: 'webhook secret not configured' });
  }
  let raw;
  try {
    raw = await readRequestBody(req, config.maxWebhookBytes);
  } catch (err) {
    return sendJson(res, err.statusCode || 400, { ok: false, error: err.message });
  }
  const verified = verifySignature(config.webhookSecret, raw, req.headers['x-hub-signature-256']);
  if (!verified.ok) {
    return sendJson(res, 401, { ok: false, error: verified.reason });
  }
  const event = String(req.headers['x-github-event'] || '').trim();
  if (!event) {
    return sendJson(res, 400, { ok: false, error: 'missing X-GitHub-Event header' });
  }
  if (event === 'ping') {
    return sendJson(res, 200, { ok: true, event: 'ping', pong: true });
  }
  if (event !== 'release') {
    return sendJson(res, 200, { ok: true, ignored: true, event });
  }

  let payload;
  try {
    payload = raw.length > 0 ? JSON.parse(raw.toString('utf8')) : {};
  } catch {
    return sendJson(res, 400, { ok: false, error: 'invalid JSON payload' });
  }
  const action = payload && typeof payload.action === 'string' ? payload.action : '';
  const release = payload && payload.release && typeof payload.release === 'object'
    ? payload.release
    : null;
  if (release && release.draft === true) {
    return sendJson(res, 200, { ok: true, ignored: true, reason: 'draft release' });
  }

  let tag;
  const tagActions = ['published', 'released', 'edited', 'prereleased'];
  if (release && typeof release.tag_name === 'string' && tagActions.includes(action)) {
    tag = release.tag_name;
  }

  Promise.resolve(manager.trigger(tag))
    .then((result) => {
      if (result && result.ok) {
        logger.log(
          `[updater] webhook sync ${result.skipped ? 'check ok' : 'completed'}: ${result.tag || ''}`,
        );
      } else {
        logger.error(`[updater] webhook sync failed: ${result && result.error ? result.error : 'unknown error'}`);
      }
    })
    .catch((err) => {
      logger.error(`[updater] webhook sync crashed: ${err && err.message ? err.message : err}`);
    });

  return sendJson(res, 202, { ok: true, queued: true, action: action || null, tag: tag || null });
}

async function handleAdminSync(req, res, config, manager, logger) {
  if (req.method !== 'POST') return methodNotAllowed(res, ['POST']);
  if (!config.adminToken) {
    return sendJson(res, 503, { ok: false, error: 'admin token not configured' });
  }
  if (!isAuthorizedBearer(req.headers.authorization, config.adminToken)) {
    return sendJson(
      res,
      401,
      { ok: false, error: 'unauthorized' },
      { 'WWW-Authenticate': 'Bearer' },
    );
  }

  let raw;
  try {
    raw = await readRequestBody(req, config.maxWebhookBytes);
  } catch (err) {
    return sendJson(res, err.statusCode || 400, { ok: false, error: err.message });
  }
  let body = {};
  if (raw.length > 0) {
    try {
      body = JSON.parse(raw.toString('utf8'));
    } catch {
      return sendJson(res, 400, { ok: false, error: 'invalid JSON body' });
    }
    if (!body || typeof body !== 'object' || Array.isArray(body)) {
      return sendJson(res, 400, { ok: false, error: 'JSON body must be an object' });
    }
  }

  const url = new URL(req.url || '/', 'http://localhost');
  let tag = url.searchParams.get('tag') || undefined;
  if (body.tag !== undefined) {
    if (typeof body.tag !== 'string') {
      return sendJson(res, 400, { ok: false, error: 'tag must be a string' });
    }
    tag = body.tag.trim() || undefined;
  }
  if (tag !== undefined && !SAFE_SEGMENT_RE.test(tag)) {
    return sendJson(res, 400, { ok: false, error: 'invalid tag' });
  }

  const asyncMode = url.searchParams.get('async') === '1'
    || url.searchParams.get('async') === 'true'
    || body.async === true;
  if (asyncMode) {
    Promise.resolve(manager.trigger(tag))
      .then((result) => {
        if (result && result.ok) {
          logger.log(`[updater] admin sync ${result.skipped ? 'check ok' : 'completed'}: ${result.tag || ''}`);
        } else {
          logger.error(`[updater] admin sync failed: ${result && result.error ? result.error : 'unknown error'}`);
        }
      })
      .catch((err) => {
        logger.error(`[updater] admin sync crashed: ${err && err.message ? err.message : err}`);
      });
    return sendJson(res, 202, { ok: true, queued: true, tag: tag || null });
  }

  const result = await manager.trigger(tag);
  const ok = Boolean(result && result.ok);
  return sendJson(res, ok ? 200 : 502, { ok, result });
}

async function handleHealth(req, res, config, manager) {
  if (req.method !== 'GET') return methodNotAllowed(res, ['GET']);
  const health = await buildHealth(config, manager);
  const status = health.status === 'error' ? 503 : 200;
  return sendJson(res, status, health);
}

function createRequestHandler(config, manager, logger, cosClient = null) {
  const effectiveCos = cosClient !== null && cosClient !== undefined
    ? cosClient
    : ((manager && manager.cosClient) || (isCosEnabled(config) ? createCosClient(config) : null));
  return async (req, res) => {
    try {
      const method = (req.method || 'GET').toUpperCase();
      req.method = method;
      const url = new URL(req.url || '/', 'http://localhost');
      const pathname = url.pathname;

      if (pathname === '/health') return await handleHealth(req, res, config, manager);
      if (pathname === '/manifest.json') return await handleManifest(req, res, config, effectiveCos);
      if (pathname === '/assets' || pathname.startsWith('/assets/')) {
        return await handleAsset(req, res, config, url);
      }
      if (pathname === '/webhook/github') {
        return await handleWebhook(req, res, config, manager, logger);
      }
      if (pathname === '/admin/sync') {
        return await handleAdminSync(req, res, config, manager, logger);
      }
      return sendJson(res, 404, { ok: false, error: 'not found' });
    } catch (err) {
      logger.error(`[updater] request error: ${err && err.stack ? err.stack : err}`);
      if (!res.headersSent) sendJson(res, 500, { ok: false, error: 'internal server error' });
      else res.destroy();
    }
  };
}

function createUpdaterServer(config, options = {}) {
  const logger = options.logger || console;
  let cosClient = options.cosClient;
  if (cosClient === undefined) {
    if (options.manager && options.manager.cosClient !== undefined) {
      cosClient = options.manager.cosClient;
    } else {
      cosClient = isCosEnabled(config) ? createCosClient(config) : null;
    }
  }
  if (cosClient) ensureCosNoProxy();
  const manager = options.manager || new SyncManager(config, { logger, cosClient });
  const handler = createRequestHandler(config, manager, logger, cosClient);
  const server = http.createServer((req, res) => {
    handler(req, res);
  });

  let timer = null;
  let closed = false;

  async function start() {
    if (options.cleanupTmpOnStart !== false) {
      try {
        await cleanupStaleTmp(config.dataDir);
      } catch (err) {
        logger.warn(`[updater] failed to clean stale tmp files: ${err.message}`);
      }
    }
    await new Promise((resolve, reject) => {
      const onError = (err) => {
        server.removeListener('listening', onListening);
        reject(err);
      };
      const onListening = () => {
        server.removeListener('error', onError);
        resolve();
      };
      server.once('error', onError);
      server.once('listening', onListening);
      server.listen(config.port, config.host);
    });

    if (config.syncOnStart) {
      Promise.resolve(manager.trigger())
        .then((result) => {
          if (result && result.ok) {
            logger.log(`[updater] startup sync ${result.skipped ? 'check ok' : 'completed'}: ${result.tag || ''}`);
          } else {
            logger.error(`[updater] startup sync failed: ${result && result.error ? result.error : 'unknown error'}`);
          }
        })
        .catch((err) => {
          logger.error(`[updater] startup sync crashed: ${err && err.message ? err.message : err}`);
        });
    }

    if (config.syncIntervalMs > 0) {
      timer = setInterval(() => {
        Promise.resolve(manager.trigger())
          .then((result) => {
            if (result && result.ok) {
              if (!result.skipped) {
                logger.log(`[updater] scheduled sync completed: ${result.tag || ''}`);
              }
            } else {
              logger.error(`[updater] scheduled sync failed: ${result && result.error ? result.error : 'unknown error'}`);
            }
          })
          .catch((err) => {
            logger.error(`[updater] scheduled sync crashed: ${err && err.message ? err.message : err}`);
          });
      }, config.syncIntervalMs);
    }

    return server.address();
  }

  function close() {
    if (closed) return Promise.resolve();
    closed = true;
    if (timer) {
      clearInterval(timer);
      timer = null;
    }
    return new Promise((resolve) => {
      if (!server.listening) {
        resolve();
        return;
      }
      server.close(() => resolve());
      if (typeof server.closeAllConnections === 'function') {
        server.closeAllConnections();
      } else if (typeof server.closeIdleConnections === 'function') {
        server.closeIdleConnections();
      }
    });
  }

  return { server, manager, config, start, close };
}

if (require.main === module) {
  ensureCosNoProxy();
  let config;
  try {
    config = loadConfig(process.env);
  } catch (err) {
    console.error(`[updater] configuration error: ${err.message}`);
    process.exit(1);
  }
  const app = createUpdaterServer(config);
  app
    .start()
    .then((address) => {
      console.log(
        `[updater] listening on http://${address.address}:${address.port} `
        + `(data=${config.dataDir}, repo=${config.githubRepo}, interval=${config.syncIntervalMs}ms, `
        + `cos=${config.cosEnabled ? `${config.cosBucket}/${config.cosPrefix}` : 'off'})`,
      );
    })
    .catch((err) => {
      console.error(`[updater] failed to start: ${err.message}`);
      process.exit(1);
    });

  let shuttingDown = false;
  const shutdown = async (signal) => {
    if (shuttingDown) return;
    shuttingDown = true;
    console.log(`[updater] received ${signal}, shutting down`);
    try {
      await app.close();
    } catch {
      // ignore close errors
    }
    process.exit(0);
  };
  process.on('SIGINT', () => {
    shutdown('SIGINT');
  });
  process.on('SIGTERM', () => {
    shutdown('SIGTERM');
  });
}

module.exports = {
  ASSET_CACHE_CONTROL,
  MANIFEST_CACHE_CONTROL,
  buildCosSignedManifest,
  createRequestHandler,
  createUpdaterServer,
  etagMatches,
  verifySignature,
  parseRange,
};
