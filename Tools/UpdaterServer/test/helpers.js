'use strict';

const http = require('node:http');
const crypto = require('node:crypto');
const fsp = require('node:fs/promises');
const os = require('node:os');
const path = require('node:path');

const silentLogger = { log() {}, warn() {}, error() {} };

function sha256(buffer) {
  return crypto.createHash('sha256').update(buffer).digest('hex');
}

function jsonResponse(res, status, payload) {
  const body = Buffer.from(JSON.stringify(payload), 'utf8');
  res.writeHead(status, {
    'Content-Type': 'application/json',
    'Content-Length': body.length,
  });
  res.end(body);
}

async function startMockGitHub(repo = 'owner/repo') {
  const [owner, name] = repo.split('/');
  const releases = new Map();
  const failures = new Set();
  const delays = new Map();
  const downloadCounts = new Map();
  let activeDownloads = 0;
  let maxConcurrentDownloads = 0;
  let baseUrl = '';

  function serializeRelease(release) {
    return {
      id: release.id,
      tag_name: release.tag,
      name: release.tag,
      draft: Boolean(release.draft),
      prerelease: Boolean(release.prerelease),
      published_at: release.published_at,
      created_at: release.published_at,
      assets: [...release.buffers.entries()].map(([assetName, buffer], index) => ({
        id: release.assetIds.get(assetName) ?? (release.id * 100 + index + 1),
        name: assetName,
        size: buffer.length,
        state: 'uploaded',
        updated_at: release.assetUpdatedAt.get(assetName) || release.published_at,
        browser_download_url: `${baseUrl}/dl/${encodeURIComponent(release.tag)}/${encodeURIComponent(assetName)}`,
        url: `${baseUrl}/dl/${encodeURIComponent(release.tag)}/${encodeURIComponent(assetName)}`,
      })),
    };
  }

  const server = http.createServer((req, res) => {
    const url = new URL(req.url, 'http://localhost');
    const listPath = `/repos/${owner}/${name}/releases`;
    if (req.method === 'GET' && url.pathname === listPath) {
      const list = [...releases.values()]
        .sort((a, b) => Date.parse(b.published_at) - Date.parse(a.published_at))
        .map(serializeRelease);
      return jsonResponse(res, 200, list);
    }
    const tagMatch = new RegExp(`^/repos/${owner}/${name}/releases/tags/(.+)$`).exec(url.pathname);
    if (req.method === 'GET' && tagMatch) {
      const tag = decodeURIComponent(tagMatch[1]);
      const release = releases.get(tag);
      if (!release) return jsonResponse(res, 404, { message: 'Not Found' });
      return jsonResponse(res, 200, serializeRelease(release));
    }
    const dlMatch = /^\/dl\/([^/]+)\/([^/]+)$/.exec(url.pathname);
    if (req.method === 'GET' && dlMatch) {
      const tag = decodeURIComponent(dlMatch[1]);
      const assetName = decodeURIComponent(dlMatch[2]);
      const key = `${tag}/${assetName}`;
      downloadCounts.set(key, (downloadCounts.get(key) || 0) + 1);
      if (failures.has(key)) {
        res.writeHead(404, { 'Content-Type': 'text/plain' });
        res.end('not found');
        return;
      }
      const release = releases.get(tag);
      const buffer = release && release.buffers.get(assetName);
      if (!buffer) {
        res.writeHead(404, { 'Content-Type': 'text/plain' });
        res.end('not found');
        return;
      }
      activeDownloads += 1;
      maxConcurrentDownloads = Math.max(maxConcurrentDownloads, activeDownloads);
      const send = () => {
        activeDownloads -= 1;
        res.writeHead(200, {
          'Content-Type': 'application/octet-stream',
          'Content-Length': buffer.length,
        });
        res.end(buffer);
      };
      const delay = delays.get(key);
      if (delay) setTimeout(send, delay);
      else send();
      return;
    }
    return jsonResponse(res, 404, { message: 'Not Found' });
  });

  await new Promise((resolve) => server.listen(0, '127.0.0.1', resolve));
  baseUrl = `http://127.0.0.1:${server.address().port}`;

  function addRelease({
    tag,
    manifest,
    assets,
    draft = false,
    prerelease = true,
    publishedAt,
    assetIds = {},
    assetUpdatedAt = {},
  }) {
    const buffers = new Map();
    buffers.set('manifest.json', Buffer.from(JSON.stringify(manifest), 'utf8'));
    for (const [assetName, content] of Object.entries(assets)) {
      buffers.set(assetName, Buffer.isBuffer(content) ? content : Buffer.from(content, 'utf8'));
    }
    const release = {
      id: releases.size + 1,
      tag,
      draft,
      prerelease,
      published_at: publishedAt || new Date(Date.now() + (releases.size + 1) * 1000).toISOString(),
      buffers,
      assetIds: new Map(Object.entries(assetIds)),
      assetUpdatedAt: new Map(Object.entries(assetUpdatedAt)),
    };
    releases.set(tag, release);
    return release;
  }

  return {
    baseUrl,
    repo,
    addRelease,
    failAsset(tag, assetName) {
      failures.add(`${tag}/${assetName}`);
    },
    clearFailure(tag, assetName) {
      failures.delete(`${tag}/${assetName}`);
    },
    delayAsset(tag, assetName, delayMs) {
      delays.set(`${tag}/${assetName}`, delayMs);
    },
    downloadCount(tag, assetName) {
      return downloadCounts.get(`${tag}/${assetName}`) || 0;
    },
    totalDownloads() {
      let total = 0;
      for (const count of downloadCounts.values()) total += count;
      return total;
    },
    maxConcurrentDownloads() {
      return maxConcurrentDownloads;
    },
    close() {
      return new Promise((resolve) => {
        if (typeof server.closeAllConnections === 'function') server.closeAllConnections();
        server.close(() => resolve());
      });
    },
  };
}

function makeReleaseSpec(tag, mods, options = {}) {
  const channel = options.channel || 'beta';
  const assets = {};
  const manifestMods = mods.map((mod) => {
    const content = mod.content || Buffer.from(`zip-payload:${mod.id}:${mod.version}:${tag}`, 'utf8');
    const archiveName = mod.archiveName || `${mod.id}-${mod.version}.zip`;
    assets[archiveName] = content;
    return {
      id: mod.id,
      name: mod.name || mod.id,
      version: mod.version,
      required: mod.required !== undefined ? mod.required : true,
      archive_name: archiveName,
      url: `https://github.com/owner/repo/releases/download/${tag}/${archiveName}`,
      fallback_url: `https://github.com/owner/repo/releases/download/${tag}/${archiveName}`,
      size: content.length,
      sha256: sha256(content),
      preserve_files: mod.preserve_files || [],
    };
  });
  const manifest = {
    schema_version: 1,
    channel,
    release_tag: tag,
    published_at: options.publishedAt || new Date().toISOString(),
    min_game_version: options.minGameVersion || '0.115.0',
    mods: manifestMods,
  };
  return { tag, manifest, assets, buffers: assets };
}

function defaultMods() {
  return [
    { id: 'GeoMod', name: '磐契 · 钟离', version: '0.10.8', preserve_files: ['effects.json', '.geo-managed'] },
    { id: 'RaidenMod', name: '一心净土 · 雷电影', version: '0.7.1', preserve_files: [] },
  ];
}

async function makeTempDir(prefix) {
  return fsp.mkdtemp(path.join(os.tmpdir(), prefix));
}

function sleep(ms) {
  return new Promise((resolve) => setTimeout(resolve, ms));
}

module.exports = {
  defaultMods,
  makeReleaseSpec,
  makeTempDir,
  sha256,
  silentLogger,
  sleep,
  startMockGitHub,
};
