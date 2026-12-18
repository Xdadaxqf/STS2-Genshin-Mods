'use strict';

const fs = require('node:fs');
const fsp = fs.promises;
const path = require('node:path');
const crypto = require('node:crypto');
const { Readable, Transform } = require('node:stream');
const { pipeline } = require('node:stream/promises');

const { isCosEnabled } = require('./config');
const { createCosClient, guessContentType } = require('./cos');

const SAFE_NAME_RE = /^[A-Za-z0-9][A-Za-z0-9._-]*$/;
const SHA256_RE = /^[0-9a-fA-F]{64}$/;
const USER_AGENT = 'GenshinUpdaterRelay/1.0';

class SyncError extends Error {
  constructor(message) {
    super(message);
    this.name = 'SyncError';
  }
}

function isSafeName(value) {
  return typeof value === 'string' && SAFE_NAME_RE.test(value);
}

function isSafePreserveName(value) {
  if (typeof value !== 'string' || value.length === 0 || value.length > 255) return false;
  if (value === '.' || value === '..') return false;
  if (value.includes('/') || value.includes('\\') || value.includes('\0')) return false;
  return true;
}

function trimTrailingSlash(value) {
  return String(value).replace(/\/+$/, '');
}

async function pathExists(target) {
  try {
    await fsp.access(target);
    return true;
  } catch {
    return false;
  }
}

async function ensureDir(dir) {
  await fsp.mkdir(dir, { recursive: true });
}

async function removePath(target) {
  await fsp.rm(target, { recursive: true, force: true, maxRetries: 3, retryDelay: 50 });
}

async function renameWithRetry(from, to, { attempts = 5, delayMs = 25 } = {}) {
  let lastError;
  for (let i = 0; i < attempts; i += 1) {
    try {
      await fsp.rename(from, to);
      return;
    } catch (err) {
      lastError = err;
      const retryable = err && ['EPERM', 'EACCES', 'EBUSY', 'ENOTEMPTY'].includes(err.code);
      if (!retryable || i === attempts - 1) throw err;
      await new Promise((resolve) => setTimeout(resolve, delayMs * (i + 1)));
    }
  }
  throw lastError;
}

async function writeFileAtomic(filePath, data) {
  const dir = path.dirname(filePath);
  await ensureDir(dir);
  const tmp = path.join(
    dir,
    `.${path.basename(filePath)}.${process.pid}.${crypto.randomBytes(6).toString('hex')}.tmp`,
  );
  try {
    await fsp.writeFile(tmp, data);
    await renameWithRetry(tmp, filePath);
  } catch (err) {
    try {
      await fsp.rm(tmp, { force: true });
    } catch {
      // ignore cleanup failure
    }
    throw err;
  }
}

async function hashFile(filePath) {
  const hash = crypto.createHash('sha256');
  const sink = new Transform({
    transform(chunk, _enc, cb) {
      hash.update(chunk);
      cb();
    },
  });
  await pipeline(fs.createReadStream(filePath), sink);
  return hash.digest('hex');
}

function stateFilePath(dataDir) {
  return path.join(dataDir, 'sync-state.json');
}

async function readState(dataDir) {
  try {
    const raw = await fsp.readFile(stateFilePath(dataDir), 'utf8');
    const parsed = JSON.parse(raw);
    return parsed && typeof parsed === 'object' && !Array.isArray(parsed) ? parsed : null;
  } catch {
    return null;
  }
}

async function writeState(dataDir, state) {
  await writeFileAtomic(
    stateFilePath(dataDir),
    Buffer.from(`${JSON.stringify(state, null, 2)}\n`, 'utf8'),
  );
}

async function readServedManifest(dataDir) {
  try {
    const bytes = await fsp.readFile(path.join(dataDir, 'manifest.json'));
    const manifest = JSON.parse(bytes.toString('utf8'));
    if (!manifest || typeof manifest !== 'object' || Array.isArray(manifest)) return null;
    return {
      manifest,
      bytes,
      sha256: crypto.createHash('sha256').update(bytes).digest('hex'),
    };
  } catch {
    return null;
  }
}

async function fetchJson(url, config) {
  const headers = {
    'User-Agent': USER_AGENT,
    Accept: 'application/vnd.github+json',
    'X-GitHub-Api-Version': '2022-11-28',
  };
  if (config.githubToken) headers.Authorization = `Bearer ${config.githubToken}`;

  let res;
  try {
    res = await fetch(url, {
      headers,
      redirect: 'follow',
      signal: AbortSignal.timeout(config.requestTimeoutMs),
    });
  } catch (err) {
    throw new SyncError(`GitHub API request failed for ${url}: ${err && err.message ? err.message : err}`);
  }
  if (!res.ok) {
    let snippet = '';
    try {
      snippet = (await res.text()).replace(/\s+/g, ' ').trim().slice(0, 200);
    } catch {
      // ignore body read failure
    }
    throw new SyncError(`GitHub API HTTP ${res.status} for ${url}${snippet ? `: ${snippet}` : ''}`);
  }
  try {
    return await res.json();
  } catch (err) {
    throw new SyncError(`GitHub API returned invalid JSON for ${url}: ${err.message}`);
  }
}

function releaseTimestamp(release) {
  const parsed = Date.parse(release.published_at || release.created_at || '');
  return Number.isNaN(parsed) ? 0 : parsed;
}

async function selectRelease(config, requestedTag) {
  const apiBase = `${trimTrailingSlash(config.githubApiBase)}/repos/${config.githubRepo}`;
  if (requestedTag !== undefined && requestedTag !== null && String(requestedTag).trim() !== '') {
    const tag = String(requestedTag).trim();
    if (!isSafeName(tag)) throw new SyncError(`unsupported release tag: ${tag}`);
    const release = await fetchJson(`${apiBase}/releases/tags/${encodeURIComponent(tag)}`, config);
    if (!release || typeof release !== 'object' || Array.isArray(release)) {
      throw new SyncError(`invalid release payload for tag ${tag}`);
    }
    if (release.draft) throw new SyncError(`release ${tag} is a draft`);
    return release;
  }

  const releases = await fetchJson(`${apiBase}/releases?per_page=30`, config);
  if (!Array.isArray(releases)) throw new SyncError('GitHub releases payload is not an array');
  const candidates = releases.filter((release) => {
    if (!release || release.draft || typeof release.tag_name !== 'string') return false;
    if (!isSafeName(release.tag_name)) return false;
    if (config.releaseTagPrefix && !release.tag_name.startsWith(config.releaseTagPrefix)) return false;
    return Array.isArray(release.assets) && release.assets.some((asset) => asset && asset.name === 'manifest.json');
  });
  candidates.sort((a, b) => releaseTimestamp(b) - releaseTimestamp(a));
  if (candidates.length === 0) {
    throw new SyncError('no published release with a manifest.json asset found');
  }
  return candidates[0];
}

function findAsset(release, name) {
  if (!release || !Array.isArray(release.assets)) return null;
  return release.assets.find((asset) => asset && asset.name === name) || null;
}

function chooseAssetUrl(asset, config) {
  if (!asset) return '';
  if (config.githubToken && typeof asset.url === 'string' && asset.url) return asset.url;
  if (typeof asset.browser_download_url === 'string' && asset.browser_download_url) {
    return asset.browser_download_url;
  }
  if (typeof asset.url === 'string' && asset.url) return asset.url;
  return '';
}

function assetRequestHeaders(config, url) {
  const headers = { 'User-Agent': USER_AGENT };
  const apiPrefix = trimTrailingSlash(config.githubApiBase);
  if (url.startsWith('https://api.github.com/') || url.startsWith(`${apiPrefix}/`)) {
    headers.Accept = 'application/octet-stream';
    if (config.githubToken) headers.Authorization = `Bearer ${config.githubToken}`;
  }
  return headers;
}

async function responseSnippet(res) {
  try {
    return (await res.text()).replace(/\s+/g, ' ').trim().slice(0, 200);
  } catch {
    return '';
  }
}

async function downloadBuffer(url, config, { maxBytes, timeoutMs, label }) {
  let res;
  try {
    res = await fetch(url, {
      headers: assetRequestHeaders(config, url),
      redirect: 'follow',
      signal: AbortSignal.timeout(timeoutMs || config.requestTimeoutMs),
    });
  } catch (err) {
    throw new SyncError(`download ${label} failed: ${err && err.message ? err.message : err}`);
  }
  if (!res.ok) {
    const snippet = await responseSnippet(res);
    throw new SyncError(`download ${label} failed: HTTP ${res.status}${snippet ? ` (${snippet})` : ''}`);
  }
  if (!res.body) throw new SyncError(`download ${label} failed: empty response body`);
  const contentLength = Number(res.headers.get('content-length'));
  if (Number.isFinite(contentLength) && contentLength > maxBytes) {
    try {
      await res.body.cancel();
    } catch {
      // ignore
    }
    throw new SyncError(`download ${label} failed: response exceeds ${maxBytes} bytes`);
  }
  const chunks = [];
  let total = 0;
  try {
    for await (const chunk of res.body) {
      const buf = Buffer.from(chunk);
      total += buf.length;
      if (total > maxBytes) {
        throw new SyncError(`download ${label} failed: response exceeds ${maxBytes} bytes`);
      }
      chunks.push(buf);
    }
  } catch (err) {
    if (err instanceof SyncError) throw err;
    throw new SyncError(`download ${label} failed: ${err && err.message ? err.message : err}`);
  }
  return Buffer.concat(chunks, total);
}

async function downloadToFile(url, destPath, config, { expectedSize, expectedSha256, timeoutMs, label }) {
  let res;
  try {
    res = await fetch(url, {
      headers: assetRequestHeaders(config, url),
      redirect: 'follow',
      signal: AbortSignal.timeout(timeoutMs || config.downloadTimeoutMs),
    });
  } catch (err) {
    throw new SyncError(`download ${label} failed: ${err && err.message ? err.message : err}`);
  }
  if (!res.ok) {
    const snippet = await responseSnippet(res);
    throw new SyncError(`download ${label} failed: HTTP ${res.status}${snippet ? ` (${snippet})` : ''}`);
  }
  if (!res.body) throw new SyncError(`download ${label} failed: empty response body`);

  const encoding = res.headers.get('content-encoding');
  const contentLength = Number(res.headers.get('content-length'));
  if (
    Number.isFinite(contentLength)
    && encoding == null
    && contentLength !== expectedSize
  ) {
    try {
      await res.body.cancel();
    } catch {
      // ignore
    }
    throw new SyncError(
      `${label}: content-length ${contentLength} does not match manifest size ${expectedSize}`,
    );
  }

  const hash = crypto.createHash('sha256');
  let bytes = 0;
  const meter = new Transform({
    transform(chunk, _enc, cb) {
      bytes += chunk.length;
      if (bytes > expectedSize) {
        cb(new SyncError(`${label}: downloaded size exceeds manifest size ${expectedSize}`));
        return;
      }
      hash.update(chunk);
      cb(null, chunk);
    },
  });

  try {
    await pipeline(Readable.fromWeb(res.body), meter, fs.createWriteStream(destPath));
  } catch (err) {
    if (err instanceof SyncError) throw err;
    throw new SyncError(`download ${label} failed: ${err && err.message ? err.message : err}`);
  }

  const digest = hash.digest('hex');
  if (bytes !== expectedSize) {
    throw new SyncError(`${label}: size mismatch (expected ${expectedSize}, got ${bytes})`);
  }
  if (digest !== expectedSha256) {
    throw new SyncError(`${label}: sha256 mismatch (expected ${expectedSha256}, got ${digest})`);
  }
  return { size: bytes, sha256: digest };
}

function validateSourceManifest(manifest, tag) {
  if (!manifest || typeof manifest !== 'object' || Array.isArray(manifest)) {
    throw new SyncError('manifest.json must be a JSON object');
  }
  if (manifest.schema_version !== 1 && manifest.schema_version !== 2) {
    throw new SyncError(`unsupported manifest schema_version: ${manifest.schema_version}`);
  }
  if (typeof manifest.channel !== 'string' || manifest.channel.trim() === '') {
    throw new SyncError('manifest.channel must be a non-empty string');
  }
  if (manifest.release_tag !== tag) {
    throw new SyncError(
      `manifest.release_tag (${manifest.release_tag}) does not match release tag (${tag})`,
    );
  }
  if (typeof manifest.published_at !== 'string' || Number.isNaN(Date.parse(manifest.published_at))) {
    throw new SyncError('manifest.published_at must be an ISO-8601 timestamp');
  }
  if (typeof manifest.min_game_version !== 'string' || manifest.min_game_version.trim() === '') {
    throw new SyncError('manifest.min_game_version must be a non-empty string');
  }
  if (!Array.isArray(manifest.mods) || manifest.mods.length === 0) {
    throw new SyncError('manifest.mods must be a non-empty array');
  }

  const ids = new Set();
  const assetNames = new Set(['manifest.json']);
  manifest.mods.forEach((mod, index) => {
    const where = `mods[${index}]`;
    if (!mod || typeof mod !== 'object' || Array.isArray(mod)) {
      throw new SyncError(`${where} must be an object`);
    }
    if (!isSafeName(mod.id)) throw new SyncError(`${where}.id is invalid`);
    if (ids.has(mod.id)) throw new SyncError(`${where}.id is duplicated: ${mod.id}`);
    ids.add(mod.id);

    if (typeof mod.name !== 'string' || mod.name.trim() === '') {
      throw new SyncError(`${where}.name must be a non-empty string`);
    }
    if (!isSafeName(mod.version)) throw new SyncError(`${where}.version is invalid`);
    if (typeof mod.required !== 'boolean') throw new SyncError(`${where}.required must be a boolean`);
    if (mod.url !== undefined && typeof mod.url !== 'string') {
      throw new SyncError(`${where}.url must be a string`);
    }
    if (mod.fallback_url !== undefined && typeof mod.fallback_url !== 'string') {
      throw new SyncError(`${where}.fallback_url must be a string`);
    }
    if (mod.preserve_files !== undefined) {
      if (!Array.isArray(mod.preserve_files)) {
        throw new SyncError(`${where}.preserve_files must be an array`);
      }
      for (const preserve of mod.preserve_files) {
        if (!isSafePreserveName(preserve)) {
          throw new SyncError(`${where}.preserve_files contains an invalid name`);
        }
      }
    }

    const hasFiles = Array.isArray(mod.files);
    if (manifest.schema_version === 2 && !hasFiles) {
      throw new SyncError(`${where}.files must be a non-empty array for schema_version 2`);
    }

    if (hasFiles) {
      if (mod.files.length === 0) {
        throw new SyncError(`${where}.files must be a non-empty array`);
      }
      mod.files.forEach((file, fileIndex) => {
        const fw = `${where}.files[${fileIndex}]`;
        if (!file || typeof file !== 'object' || Array.isArray(file)) {
          throw new SyncError(`${fw} must be an object`);
        }
        if (!isSafeName(file.asset_name) || file.asset_name === 'manifest.json') {
          throw new SyncError(`${fw}.asset_name is invalid`);
        }
        if (assetNames.has(file.asset_name)) {
          throw new SyncError(`${fw}.asset_name is duplicated: ${file.asset_name}`);
        }
        assetNames.add(file.asset_name);
        if (file.file_name !== undefined && !isSafePreserveName(file.file_name)) {
          throw new SyncError(`${fw}.file_name is invalid`);
        }
        if (file.url !== undefined && typeof file.url !== 'string') {
          throw new SyncError(`${fw}.url must be a string`);
        }
        if (file.fallback_url !== undefined && typeof file.fallback_url !== 'string') {
          throw new SyncError(`${fw}.fallback_url must be a string`);
        }
        if (file.github_url !== undefined && typeof file.github_url !== 'string') {
          throw new SyncError(`${fw}.github_url must be a string`);
        }
        if (!Number.isSafeInteger(file.size) || file.size < 0) {
          throw new SyncError(`${fw}.size must be a non-negative integer`);
        }
        if (typeof file.sha256 !== 'string' || !SHA256_RE.test(file.sha256)) {
          throw new SyncError(`${fw}.sha256 must be a 64-character hex string`);
        }
        if (file.preserve_if_exists !== undefined && typeof file.preserve_if_exists !== 'boolean') {
          throw new SyncError(`${fw}.preserve_if_exists must be a boolean`);
        }
      });
    } else {
      if (!isSafeName(mod.archive_name) || mod.archive_name === 'manifest.json') {
        throw new SyncError(`${where}.archive_name is invalid`);
      }
      if (assetNames.has(mod.archive_name)) {
        throw new SyncError(`${where}.archive_name is duplicated: ${mod.archive_name}`);
      }
      assetNames.add(mod.archive_name);

      if (!Number.isSafeInteger(mod.size) || mod.size < 0) {
        throw new SyncError(`${where}.size must be a non-negative integer`);
      }
      if (typeof mod.sha256 !== 'string' || !SHA256_RE.test(mod.sha256)) {
        throw new SyncError(`${where}.sha256 must be a 64-character hex string`);
      }
    }
  });
  return manifest;
}

function collectManifestAssets(manifest) {
  const items = [];
  for (const mod of manifest.mods) {
    if (Array.isArray(mod.files)) {
      for (const file of mod.files) {
        items.push({
          id: mod.id,
          kind: 'file',
          asset_name: file.asset_name,
          file_name: file.file_name,
          size: file.size,
          sha256: String(file.sha256).toLowerCase(),
        });
      }
    } else {
      items.push({
        id: mod.id,
        kind: 'archive',
        archive_name: mod.archive_name,
        asset_name: mod.archive_name,
        size: mod.size,
        sha256: String(mod.sha256).toLowerCase(),
      });
    }
  }
  return items;
}

function buildServedManifest(sourceManifest, { tag, publicBaseUrl, release }) {
  const base = trimTrailingSlash(publicBaseUrl);
  const mods = sourceManifest.mods.map((mod) => {
    if (Array.isArray(mod.files)) {
      const files = mod.files.map((file) => {
        const asset = findAsset(release, file.asset_name);
        let githubUrl = typeof file.github_url === 'string' ? file.github_url.trim() : '';
        if (!githubUrl && typeof file.fallback_url === 'string') githubUrl = file.fallback_url.trim();
        if (!githubUrl && asset) githubUrl = chooseAssetUrl(asset, { githubToken: '' });
        if (!githubUrl) {
          throw new SyncError(
            `mod ${mod.id} file ${file.asset_name}: missing github_url and asset download URL`,
          );
        }
        const servedFile = {
          asset_name: file.asset_name,
          url: `${base}/assets/${tag}/${file.asset_name}`,
          fallback_url: githubUrl,
          github_url: githubUrl,
          size: file.size,
          sha256: file.sha256.toLowerCase(),
          preserve_if_exists: file.preserve_if_exists === true,
        };
        if (file.file_name !== undefined) servedFile.file_name = file.file_name;
        return servedFile;
      });
      const servedMod = {
        id: mod.id,
        name: mod.name,
        version: mod.version,
        required: mod.required,
        files,
      };
      if (Array.isArray(mod.preserve_files)) servedMod.preserve_files = mod.preserve_files.slice();
      return servedMod;
    }

    const asset = findAsset(release, mod.archive_name);
    let fallback = typeof mod.fallback_url === 'string' ? mod.fallback_url.trim() : '';
    if (!fallback && asset) fallback = chooseAssetUrl(asset, { githubToken: '' });
    if (!fallback) {
      throw new SyncError(`mod ${mod.id}: missing fallback_url and asset download URL`);
    }
    return {
      id: mod.id,
      name: mod.name,
      version: mod.version,
      required: mod.required,
      archive_name: mod.archive_name,
      url: `${base}/assets/${tag}/${mod.archive_name}`,
      fallback_url: fallback,
      size: mod.size,
      sha256: mod.sha256.toLowerCase(),
      preserve_files: Array.isArray(mod.preserve_files) ? mod.preserve_files.slice() : [],
    };
  });
  return {
    schema_version: sourceManifest.schema_version,
    channel: sourceManifest.channel,
    release_tag: tag,
    published_at: sourceManifest.published_at,
    min_game_version: sourceManifest.min_game_version,
    mods,
  };
}

function computeFingerprint(config, tag, manifestBytes, sourceManifest, release) {
  const hash = crypto.createHash('sha256');
  const cosPart = isCosEnabled(config)
    ? `${config.cosBucket}/${config.cosPrefix || 'assets'}/${config.cosInternalUpload ? 'internal' : 'public'}`
    : '';
  hash.update(
    `v${sourceManifest.schema_version}\0${trimTrailingSlash(config.publicBaseUrl)}\0${tag}\0${cosPart}\0`,
  );
  hash.update(manifestBytes);
  hash.update('\0');
  for (const item of collectManifestAssets(sourceManifest)) {
    const asset = findAsset(release, item.asset_name);
    hash.update(
      `${item.id}\0${item.asset_name}\0${item.sha256}\0${item.size}\0${
        asset && asset.id !== undefined ? asset.id : ''
      }\0${asset && asset.updated_at ? asset.updated_at : ''}\0`,
    );
  }
  return hash.digest('hex');
}

async function canSkipSync(config, fingerprint, tag, sourceManifest, previousState) {
  if (!previousState || previousState.ok !== true) return false;
  if (previousState.fingerprint !== fingerprint || previousState.tag !== tag) return false;

  const served = await readServedManifest(config.dataDir);
  if (!served) return false;
  if (served.manifest.release_tag !== tag) return false;
  if (served.manifest.schema_version !== sourceManifest.schema_version) return false;
  if (!Array.isArray(served.manifest.mods)) return false;
  if (served.manifest.mods.length !== sourceManifest.mods.length) return false;

  for (let i = 0; i < sourceManifest.mods.length; i += 1) {
    const expected = sourceManifest.mods[i];
    const actual = served.manifest.mods[i];
    if (!actual || actual.id !== expected.id) return false;
    if (actual.version !== expected.version) return false;
    const expectedFiles = Array.isArray(expected.files) ? expected.files : null;
    const actualFiles = Array.isArray(actual.files) ? actual.files : null;
    if (Boolean(expectedFiles) !== Boolean(actualFiles)) return false;
    if (expectedFiles) {
      if (expectedFiles.length !== actualFiles.length) return false;
      for (let j = 0; j < expectedFiles.length; j += 1) {
        const ef = expectedFiles[j];
        const af = actualFiles[j];
        if (!af || af.asset_name !== ef.asset_name) return false;
        if (af.sha256 !== String(ef.sha256).toLowerCase()) return false;
      }
    } else {
      if (actual.archive_name !== expected.archive_name) return false;
      if (actual.sha256 !== String(expected.sha256).toLowerCase()) return false;
    }
  }

  for (const item of collectManifestAssets(sourceManifest)) {
    const assetPath = path.join(config.dataDir, 'assets', tag, item.asset_name);
    let stat;
    try {
      stat = await fsp.stat(assetPath);
    } catch {
      return false;
    }
    if (!stat.isFile() || stat.size !== item.size) return false;
    try {
      if ((await hashFile(assetPath)) !== item.sha256) return false;
    } catch {
      return false;
    }
  }
  return true;
}

function buildCosKeyPrefix(config, tag) {
  const prefix = String(config.cosPrefix || 'assets').replace(/^\/+|\/+$/g, '');
  return prefix ? `${prefix}/${tag}/` : `${tag}/`;
}

function buildCosObjectKey(config, tag, assetName) {
  return `${buildCosKeyPrefix(config, tag)}${assetName}`;
}

async function cleanupOldReleases(config, currentTag, previousTags = [], logger = null, cosClient = null) {
  const assetsRoot = path.join(config.dataDir, 'assets');
  let entries;
  try {
    entries = await fsp.readdir(assetsRoot, { withFileTypes: true });
  } catch (err) {
    if (err && err.code === 'ENOENT') return [currentTag];
    throw err;
  }

  const dirs = [];
  for (const entry of entries) {
    if (!entry.isDirectory()) continue;
    const full = path.join(assetsRoot, entry.name);
    let mtimeMs = 0;
    try {
      mtimeMs = (await fsp.stat(full)).mtimeMs;
    } catch {
      // ignore stat failure
    }
    dirs.push({ name: entry.name, full, mtimeMs });
  }

  const order = new Map();
  previousTags.forEach((tag, index) => {
    if (typeof tag === 'string' && !order.has(tag)) order.set(tag, index);
  });

  const ranked = dirs.slice().sort((a, b) => {
    if (a.name === currentTag && b.name !== currentTag) return -1;
    if (b.name === currentTag && a.name !== currentTag) return 1;
    const ai = order.has(a.name) ? order.get(a.name) : Number.MAX_SAFE_INTEGER;
    const bi = order.has(b.name) ? order.get(b.name) : Number.MAX_SAFE_INTEGER;
    if (ai !== bi) return ai - bi;
    if (b.mtimeMs !== a.mtimeMs) return b.mtimeMs - a.mtimeMs;
    return b.name.localeCompare(a.name);
  });

  const keepCount = Math.max(1, config.retainReleases);
  const retained = ranked.slice(0, keepCount).map((dir) => dir.name);
  if (!retained.includes(currentTag)) retained.unshift(currentTag);
  const retainedSet = new Set(retained);

  const removedTags = [];
  for (const dir of ranked) {
    if (retainedSet.has(dir.name)) continue;
    removedTags.push(dir.name);
    try {
      await removePath(dir.full);
    } catch (err) {
      if (logger && typeof logger.warn === 'function') {
        logger.warn(`[updater] failed to remove old cache ${dir.name}: ${err.message}`);
      }
    }
  }

  if (cosClient) {
    for (const removedTag of removedTags) {
      const prefix = buildCosKeyPrefix(config, removedTag);
      try {
        const deleted = await cosClient.deletePrefix(prefix);
        if (logger && typeof logger.log === 'function') {
          const count = deleted && typeof deleted.deleted === 'number' ? deleted.deleted : 0;
          logger.log(`[updater] cleaned COS prefix ${prefix} (${count} objects)`);
        }
      } catch (err) {
        if (logger && typeof logger.warn === 'function') {
          logger.warn(`[updater] failed to clean COS prefix for ${removedTag}: ${err.message}`);
        }
      }
    }
  }
  return retained;
}

async function cleanupStaleTmp(dataDir) {
  const tmpRoot = path.join(dataDir, 'tmp');
  let entries;
  try {
    entries = await fsp.readdir(tmpRoot);
  } catch (err) {
    if (err && err.code === 'ENOENT') return;
    throw err;
  }
  for (const name of entries) {
    try {
      await removePath(path.join(tmpRoot, name));
    } catch {
      // best effort
    }
  }
}

class SyncManager {
  constructor(config, { logger, cosClient } = {}) {
    this.config = config;
    this.logger = logger || console;
    this.cosClient = cosClient !== undefined
      ? cosClient
      : (isCosEnabled(config) ? createCosClient(config) : null);
    this.running = null;
    this.pending = null;
    this.pendingTag = undefined;
    this.lastResult = null;
  }

  isRunning() {
    return this.running !== null;
  }

  trigger(tag) {
    const normalizedTag = typeof tag === 'string' && tag.trim() !== '' ? tag.trim() : undefined;
    if (this.running) {
      if (!this.pending) {
        this.pending = this.running
          .catch(() => undefined)
          .then(() => {
            const nextTag = this.pendingTag;
            this.pending = null;
            this.pendingTag = undefined;
            return this.trigger(nextTag);
          });
      }
      if (normalizedTag !== undefined) this.pendingTag = normalizedTag;
      return this.pending;
    }

    const run = this._runOnce(normalizedTag).finally(() => {
      if (this.running === run) this.running = null;
    });
    this.running = run;
    return run;
  }

  async _runOnce(requestedTag) {
    const started = Date.now();
    const config = this.config;
    let tmpRoot = null;

    try {
      await ensureDir(path.join(config.dataDir, 'assets'));
      await ensureDir(path.join(config.dataDir, 'tmp'));

      const release = await selectRelease(config, requestedTag);
      const tag = release.tag_name;
      if (!isSafeName(tag)) throw new SyncError(`unsupported release tag: ${tag}`);

      const manifestAsset = findAsset(release, 'manifest.json');
      if (!manifestAsset) throw new SyncError(`release ${tag} has no manifest.json asset`);
      const manifestUrl = chooseAssetUrl(manifestAsset, config);
      if (!manifestUrl) throw new SyncError(`release ${tag} manifest.json has no download URL`);

      const manifestBytes = await downloadBuffer(manifestUrl, config, {
        maxBytes: config.maxManifestBytes,
        timeoutMs: config.requestTimeoutMs,
        label: 'manifest.json',
      });
      let sourceManifest;
      try {
        sourceManifest = JSON.parse(manifestBytes.toString('utf8'));
      } catch (err) {
        throw new SyncError(`manifest.json is not valid JSON: ${err.message}`);
      }
      validateSourceManifest(sourceManifest, tag);

      const manifestAssets = collectManifestAssets(sourceManifest);
      for (const item of manifestAssets) {
        const asset = findAsset(release, item.asset_name);
        if (!asset) {
          throw new SyncError(`release ${tag} is missing asset ${item.asset_name}`);
        }
        if (typeof asset.size === 'number' && asset.size !== item.size) {
          throw new SyncError(
            `asset ${item.asset_name}: release metadata size ${asset.size} != manifest size ${item.size}`,
          );
        }
      }

      const servedManifest = buildServedManifest(sourceManifest, {
        tag,
        publicBaseUrl: config.publicBaseUrl,
        release,
      });
      const servedBytes = Buffer.from(`${JSON.stringify(servedManifest, null, 2)}\n`, 'utf8');
      const fingerprint = computeFingerprint(config, tag, manifestBytes, sourceManifest, release);
      const previousState = await readState(config.dataDir);

      if (await canSkipSync(config, fingerprint, tag, sourceManifest, previousState)) {
        const duration = Date.now() - started;
        const now = new Date().toISOString();
        const nextState = {
          ...previousState,
          release_tag: tag,
          checked_at: now,
          last_attempt_at: now,
          error: null,
        };
        await writeState(config.dataDir, nextState);
        const result = {
          ok: true,
          skipped: true,
          tag,
          release_tag: tag,
          duration_ms: duration,
        };
        this.lastResult = result;
        this._log('info', `sync check ok: ${tag} unchanged (${duration}ms)`);
        return result;
      }

      tmpRoot = await fsp.mkdtemp(path.join(config.dataDir, 'tmp', `${tag}-`));
      const stagedAssetsDir = path.join(tmpRoot, 'assets');
      await ensureDir(stagedAssetsDir);

      const assetSummaries = [];
      const stagedFiles = [];
      for (const item of manifestAssets) {
        const asset = findAsset(release, item.asset_name);
        const url = chooseAssetUrl(asset, config);
        if (!url) throw new SyncError(`asset ${item.asset_name} has no download URL`);
        this._log('info', `downloading ${item.asset_name} (${item.size} bytes) for ${tag}`);
        const destPath = path.join(stagedAssetsDir, item.asset_name);
        const info = await downloadToFile(url, destPath, config, {
          expectedSize: item.size,
          expectedSha256: item.sha256,
          timeoutMs: config.downloadTimeoutMs,
          label: item.asset_name,
        });
        stagedFiles.push({
          ...item,
          asset_name: item.asset_name,
          filePath: destPath,
          size: info.size,
          sha256: info.sha256,
        });
        const summary = {
          id: item.id,
          asset_name: item.asset_name,
          size: info.size,
          sha256: info.sha256,
        };
        if (item.kind === 'archive') summary.archive_name = item.archive_name;
        assetSummaries.push(summary);
      }

      if (this.cosClient) {
        for (const staged of stagedFiles) {
          const key = buildCosObjectKey(config, tag, staged.asset_name);
          let upload;
          try {
            upload = await this.cosClient.uploadFile(
              key,
              staged.filePath,
              guessContentType(staged.asset_name),
            );
          } catch (err) {
            throw new SyncError(
              `COS upload failed for ${staged.asset_name}: ${err && err.message ? err.message : err}`,
            );
          }
          this._log(
            'info',
            `COS ${upload && upload.skipped ? 'skipped' : 'uploaded'} ${key} (${staged.size} bytes)`,
          );
        }
      }

      const assetsRoot = path.join(config.dataDir, 'assets');
      await ensureDir(assetsRoot);
      const targetDir = path.join(assetsRoot, tag);
      const backupDir = path.join(tmpRoot, '_previous');
      const hadPrevious = await pathExists(targetDir);
      if (hadPrevious) await renameWithRetry(targetDir, backupDir);
      try {
        await renameWithRetry(stagedAssetsDir, targetDir);
      } catch (err) {
        if (hadPrevious) {
          try {
            await renameWithRetry(backupDir, targetDir);
          } catch {
            // best effort rollback
          }
        }
        throw new SyncError(`failed to activate assets for ${tag}: ${err.message}`);
      }
      try {
        await writeFileAtomic(path.join(config.dataDir, 'manifest.json'), servedBytes);
      } catch (err) {
        try {
          await removePath(targetDir);
          if (hadPrevious) await renameWithRetry(backupDir, targetDir);
        } catch {
          // best effort rollback
        }
        throw new SyncError(`failed to replace manifest.json: ${err.message}`);
      }

      const now = new Date().toISOString();
      const previousTags = Array.isArray(previousState && previousState.retained_tags)
        ? previousState.retained_tags
        : [];
      let retainedTags;
      try {
        retainedTags = await cleanupOldReleases(config, tag, previousTags, this.logger, this.cosClient);
      } catch (err) {
        this._log('warn', `retention cleanup failed: ${err.message}`);
        retainedTags = [tag];
      }

      const duration = Date.now() - started;
      const servedHash = crypto.createHash('sha256').update(servedBytes).digest('hex');
      const nextState = {
        ok: true,
        tag,
        release_tag: tag,
        at: now,
        checked_at: now,
        last_attempt_at: now,
        duration_ms: duration,
        skipped: false,
        fingerprint,
        public_base_url: trimTrailingSlash(config.publicBaseUrl),
        manifest_sha256: servedHash,
        assets: assetSummaries,
        retained_tags: retainedTags,
        error: null,
      };
      await writeState(config.dataDir, nextState);

      const result = {
        ok: true,
        skipped: false,
        tag,
        release_tag: tag,
        manifest_sha256: servedHash,
        assets: assetSummaries,
        retained_tags: retainedTags,
        duration_ms: duration,
      };
      this.lastResult = result;
      this._log(
        'info',
        `sync ok: ${tag} (${sourceManifest.mods.map((m) => `${m.id}@${m.version}`).join(', ')}) in ${duration}ms`,
      );
      return result;
    } catch (err) {
      const message = err && err.message ? err.message : String(err);
      const duration = Date.now() - started;
      const now = new Date().toISOString();
      let previousState = null;
      try {
        previousState = await readState(config.dataDir);
      } catch {
        // ignore
      }
      const lastSuccessAt = previousState && previousState.ok === true
        ? previousState.at
        : (previousState && previousState.last_success_at) || null;
      const lastSuccessTag = previousState && previousState.ok === true
        ? previousState.tag
        : (previousState && previousState.last_success_tag) || null;
      const failureState = {
        ok: false,
        tag: requestedTag || null,
        at: now,
        checked_at: now,
        last_attempt_at: now,
        duration_ms: duration,
        skipped: false,
        error: message,
        last_success_at: lastSuccessAt,
        last_success_tag: lastSuccessTag,
        retained_tags: Array.isArray(previousState && previousState.retained_tags)
          ? previousState.retained_tags
          : [],
      };
      try {
        await writeState(config.dataDir, failureState);
      } catch {
        // ignore state write failure on error path
      }
      const result = {
        ok: false,
        skipped: false,
        tag: requestedTag || null,
        error: message,
        duration_ms: duration,
      };
      this.lastResult = result;
      this._log('error', `sync failed: ${message}`);
      return result;
    } finally {
      if (tmpRoot) {
        try {
          await removePath(tmpRoot);
        } catch {
          // ignore tmp cleanup failure
        }
      }
    }
  }

  _log(level, message) {
    const logger = this.logger;
    if (!logger) return;
    const line = `[updater] ${message}`;
    if (level === 'error' && typeof logger.error === 'function') logger.error(line);
    else if (level === 'warn' && typeof logger.warn === 'function') logger.warn(line);
    else if (typeof logger.log === 'function') logger.log(line);
    else if (typeof logger.info === 'function') logger.info(line);
  }
}

async function buildHealth(config, manager) {
  const [served, state] = await Promise.all([
    readServedManifest(config.dataDir),
    readState(config.dataDir),
  ]);
  const syncing = manager ? manager.isRunning() : false;
  let status = 'error';
  if (served) {
    status = state && state.ok === false ? 'degraded' : 'ok';
  } else if (syncing) {
    status = 'starting';
  }
  const mods = served && Array.isArray(served.manifest.mods)
    ? served.manifest.mods.map((mod) => ({
      id: mod && mod.id,
      version: mod && mod.version,
      required: mod && mod.required,
    }))
    : [];
  return {
    status,
    cos_enabled: isCosEnabled(config),
    release_tag: served && typeof served.manifest.release_tag === 'string'
      ? served.manifest.release_tag
      : null,
    manifest_available: Boolean(served),
    manifest_sha256: served ? served.sha256 : null,
    mods,
    last_sync_at: state && typeof state.at === 'string' ? state.at : null,
    last_sync_ok: state && typeof state.ok === 'boolean' ? state.ok : null,
    last_sync_tag: state && typeof state.tag === 'string' ? state.tag : null,
    last_sync_error: state && typeof state.error === 'string' ? state.error : null,
    last_sync_duration_ms: state && typeof state.duration_ms === 'number'
      ? state.duration_ms
      : null,
    last_checked_at: state && typeof state.checked_at === 'string' ? state.checked_at : null,
    syncing,
    uptime_seconds: Math.floor(process.uptime()),
  };
}

if (require.main === module) {
  const { loadConfig } = require('./config');
  const args = process.argv.slice(2);
  let tag;
  let quiet = false;
  for (let i = 0; i < args.length; i += 1) {
    const arg = args[i];
    if (arg === '--tag') {
      tag = args[i + 1];
      i += 1;
    } else if (arg.startsWith('--tag=')) {
      tag = arg.slice('--tag='.length);
    } else if (arg === '--quiet') {
      quiet = true;
    } else {
      console.error('Usage: node sync.js [--tag <release-tag>] [--quiet]');
      process.exit(2);
    }
  }
  const config = loadConfig(process.env);
  const logger = quiet ? { log() {}, warn() {}, error() {} } : console;
  const manager = new SyncManager(config, { logger });
  manager
    .trigger(tag)
    .then((result) => {
      process.stdout.write(`${JSON.stringify(result, null, 2)}\n`);
      process.exit(result && result.ok ? 0 : 1);
    })
    .catch((err) => {
      console.error(err);
      process.exit(1);
    });
}

module.exports = {
  SyncError,
  SyncManager,
  assetRequestHeaders,
  buildCosKeyPrefix,
  buildCosObjectKey,
  buildHealth,
  buildServedManifest,
  canSkipSync,
  cleanupOldReleases,
  cleanupStaleTmp,
  collectManifestAssets,
  computeFingerprint,
  downloadBuffer,
  downloadToFile,
  findAsset,
  hashFile,
  isSafeName,
  isSafePreserveName,
  readServedManifest,
  readState,
  selectRelease,
  validateSourceManifest,
  writeState,
};
