'use strict';

const path = require('node:path');

const DEFAULTS = Object.freeze({
  port: 8080,
  host: '127.0.0.1',
  dataDir: path.join(__dirname, 'data'),
  githubRepo: 'Xdadaxqf/STS2-Genshin-Mods',
  githubToken: '',
  githubApiBase: 'https://api.github.com',
  publicBaseUrl: 'https://sts2.zcsb.ltd',
  webhookSecret: '',
  adminToken: '',
  syncIntervalMs: 300000,
  retainReleases: 3,
  releaseTagPrefix: '',
  syncOnStart: true,
  requestTimeoutMs: 15000,
  downloadTimeoutMs: 120000,
  maxManifestBytes: 1024 * 1024,
  maxWebhookBytes: 1024 * 1024,
});

function trimTrailingSlash(value) {
  return String(value).replace(/\/+$/, '');
}

function parseInteger(value, name, min, max) {
  const raw = String(value).trim();
  if (!/^\d+$/.test(raw)) {
    throw new Error(`${name} must be a non-negative integer`);
  }
  const parsed = Number(raw);
  if (!Number.isSafeInteger(parsed) || parsed < min || parsed > max) {
    throw new Error(`${name} must be between ${min} and ${max}`);
  }
  return parsed;
}

function parseBoolean(value, name) {
  const raw = String(value).trim().toLowerCase();
  if (['1', 'true', 'yes', 'on'].includes(raw)) return true;
  if (['0', 'false', 'no', 'off'].includes(raw)) return false;
  throw new Error(`${name} must be a boolean (1/0/true/false/yes/no/on/off)`);
}

function validateRepo(value) {
  const repo = String(value).trim();
  if (!/^[A-Za-z0-9_.-]+\/[A-Za-z0-9_.-]+$/.test(repo)) {
    throw new Error('GITHUB_REPO must be in owner/repo form');
  }
  return repo;
}

function validateHttpUrl(value, name) {
  let parsed;
  try {
    parsed = new URL(String(value).trim());
  } catch {
    throw new Error(`${name} must be a valid http(s) URL`);
  }
  if (parsed.protocol !== 'http:' && parsed.protocol !== 'https:') {
    throw new Error(`${name} must use http or https`);
  }
  return trimTrailingSlash(parsed.toString());
}

function loadConfig(env = process.env, overrides = {}) {
  const get = (key, fallback) => {
    const value = env[key];
    return value === undefined || value === '' ? fallback : value;
  };

  const config = {
    port: parseInteger(get('PORT', DEFAULTS.port), 'PORT', 0, 65535),
    host: String(get('HOST', DEFAULTS.host)).trim() || DEFAULTS.host,
    dataDir: path.resolve(String(get('DATA_DIR', DEFAULTS.dataDir))),
    githubRepo: validateRepo(get('GITHUB_REPO', DEFAULTS.githubRepo)),
    githubToken: String(get('GITHUB_TOKEN', DEFAULTS.githubToken)),
    githubApiBase: trimTrailingSlash(validateHttpUrl(get('GITHUB_API_BASE', DEFAULTS.githubApiBase), 'GITHUB_API_BASE')),
    publicBaseUrl: trimTrailingSlash(validateHttpUrl(get('PUBLIC_BASE_URL', DEFAULTS.publicBaseUrl), 'PUBLIC_BASE_URL')),
    webhookSecret: String(get('GITHUB_WEBHOOK_SECRET', DEFAULTS.webhookSecret)),
    adminToken: String(get('ADMIN_TOKEN', DEFAULTS.adminToken)),
    syncIntervalMs: parseInteger(get('SYNC_INTERVAL_MS', DEFAULTS.syncIntervalMs), 'SYNC_INTERVAL_MS', 0, 2147483647),
    retainReleases: parseInteger(get('RETAIN_RELEASES', DEFAULTS.retainReleases), 'RETAIN_RELEASES', 1, 1000),
    releaseTagPrefix: String(get('RELEASE_TAG_PREFIX', DEFAULTS.releaseTagPrefix)),
    syncOnStart: parseBoolean(get('SYNC_ON_START', DEFAULTS.syncOnStart), 'SYNC_ON_START'),
    requestTimeoutMs: parseInteger(get('REQUEST_TIMEOUT_MS', DEFAULTS.requestTimeoutMs), 'REQUEST_TIMEOUT_MS', 1, 2147483647),
    downloadTimeoutMs: parseInteger(get('DOWNLOAD_TIMEOUT_MS', DEFAULTS.downloadTimeoutMs), 'DOWNLOAD_TIMEOUT_MS', 1, 2147483647),
    maxManifestBytes: parseInteger(get('MAX_MANIFEST_BYTES', DEFAULTS.maxManifestBytes), 'MAX_MANIFEST_BYTES', 1, 2147483647),
    maxWebhookBytes: parseInteger(get('MAX_WEBHOOK_BYTES', DEFAULTS.maxWebhookBytes), 'MAX_WEBHOOK_BYTES', 1, 2147483647),
  };

  for (const [key, value] of Object.entries(overrides)) {
    if (value === undefined) continue;
    config[key] = value;
  }

  config.dataDir = path.resolve(String(config.dataDir));
  config.githubRepo = validateRepo(config.githubRepo);
  config.publicBaseUrl = trimTrailingSlash(validateHttpUrl(config.publicBaseUrl, 'PUBLIC_BASE_URL'));
  config.githubApiBase = trimTrailingSlash(validateHttpUrl(config.githubApiBase, 'GITHUB_API_BASE'));

  return config;
}

module.exports = { DEFAULTS, loadConfig };
