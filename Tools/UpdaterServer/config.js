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
  cosBucket: '',
  cosRegion: '',
  cosSecretId: '',
  cosSecretKey: '',
  cosPrefix: 'assets',
  cosSignExpiresSeconds: 300,
  cosInternalUpload: false,
  cosEndpoint: '',
  cosInternalEndpoint: '',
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
  if (typeof value === 'boolean') return value;
  const raw = String(value).trim().toLowerCase();
  if (['1', 'true', 'yes', 'on'].includes(raw)) return true;
  if (['0', 'false', 'no', 'off'].includes(raw)) return false;
  throw new Error(`${name} must be a boolean (1/0/true/false/yes/no/on/off)`);
}

function normalizeCosPrefix(value) {
  const raw = String(value === undefined || value === null ? '' : value)
    .trim()
    .replace(/^\/+|\/+$/g, '');
  if (raw === '') return DEFAULTS.cosPrefix;
  const segments = raw.split('/');
  for (const segment of segments) {
    if (
      segment === ''
      || segment === '.'
      || segment === '..'
      || !/^[A-Za-z0-9._-]+$/.test(segment)
    ) {
      throw new Error(`COS_PREFIX is invalid: ${value}`);
    }
  }
  return segments.join('/');
}

function validateCosName(value, name) {
  const trimmed = String(value === undefined || value === null ? '' : value).trim();
  if (trimmed === '') return '';
  if (!/^[A-Za-z0-9][A-Za-z0-9-]*$/.test(trimmed)) {
    throw new Error(`${name} is invalid`);
  }
  return trimmed;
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

function isCosEnabled(config) {
  return Boolean(
    config
    && config.cosBucket
    && config.cosRegion
    && config.cosSecretId
    && config.cosSecretKey,
  );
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
    cosBucket: validateCosName(get('COS_BUCKET', DEFAULTS.cosBucket), 'COS_BUCKET'),
    cosRegion: validateCosName(get('COS_REGION', DEFAULTS.cosRegion), 'COS_REGION'),
    cosSecretId: String(get('COS_SECRET_ID', DEFAULTS.cosSecretId)).trim(),
    cosSecretKey: String(get('COS_SECRET_KEY', DEFAULTS.cosSecretKey)).trim(),
    cosPrefix: normalizeCosPrefix(get('COS_PREFIX', DEFAULTS.cosPrefix)),
    cosSignExpiresSeconds: parseInteger(
      get('COS_SIGN_EXPIRES_SECONDS', DEFAULTS.cosSignExpiresSeconds),
      'COS_SIGN_EXPIRES_SECONDS',
      1,
      604800,
    ),
    cosInternalUpload: parseBoolean(
      get('COS_INTERNAL_UPLOAD', DEFAULTS.cosInternalUpload),
      'COS_INTERNAL_UPLOAD',
    ),
    cosEndpoint: String(get('COS_ENDPOINT', DEFAULTS.cosEndpoint)),
    cosInternalEndpoint: String(get('COS_INTERNAL_ENDPOINT', DEFAULTS.cosInternalEndpoint)),
  };

  for (const [key, value] of Object.entries(overrides)) {
    if (value === undefined) continue;
    config[key] = value;
  }

  config.dataDir = path.resolve(String(config.dataDir));
  config.githubRepo = validateRepo(config.githubRepo);
  config.publicBaseUrl = trimTrailingSlash(validateHttpUrl(config.publicBaseUrl, 'PUBLIC_BASE_URL'));
  config.githubApiBase = trimTrailingSlash(validateHttpUrl(config.githubApiBase, 'GITHUB_API_BASE'));

  config.cosBucket = validateCosName(config.cosBucket, 'COS_BUCKET');
  config.cosRegion = validateCosName(config.cosRegion, 'COS_REGION');
  config.cosSecretId = String(config.cosSecretId === undefined || config.cosSecretId === null ? '' : config.cosSecretId).trim();
  config.cosSecretKey = String(config.cosSecretKey === undefined || config.cosSecretKey === null ? '' : config.cosSecretKey).trim();
  config.cosPrefix = normalizeCosPrefix(config.cosPrefix);
  if (typeof config.cosSignExpiresSeconds !== 'number' || !Number.isSafeInteger(config.cosSignExpiresSeconds)
    || config.cosSignExpiresSeconds < 1 || config.cosSignExpiresSeconds > 604800) {
    config.cosSignExpiresSeconds = parseInteger(
      config.cosSignExpiresSeconds,
      'COS_SIGN_EXPIRES_SECONDS',
      1,
      604800,
    );
  }
  if (typeof config.cosInternalUpload !== 'boolean') {
    config.cosInternalUpload = parseBoolean(config.cosInternalUpload, 'COS_INTERNAL_UPLOAD');
  }
  config.cosEndpoint = config.cosEndpoint
    ? trimTrailingSlash(validateHttpUrl(config.cosEndpoint, 'COS_ENDPOINT'))
    : '';
  config.cosInternalEndpoint = config.cosInternalEndpoint
    ? trimTrailingSlash(validateHttpUrl(config.cosInternalEndpoint, 'COS_INTERNAL_ENDPOINT'))
    : '';

  if (config.cosBucket) {
    const missing = [];
    if (!config.cosRegion) missing.push('COS_REGION');
    if (!config.cosSecretId) missing.push('COS_SECRET_ID');
    if (!config.cosSecretKey) missing.push('COS_SECRET_KEY');
    if (missing.length > 0) {
      throw new Error(`COS_BUCKET is set but ${missing.join(', ')} ${missing.length > 1 ? 'are' : 'is'} missing`);
    }
  }
  config.cosEnabled = isCosEnabled(config);

  return config;
}

module.exports = { DEFAULTS, isCosEnabled, loadConfig };
