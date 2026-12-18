# UpdaterServer（GenshinUpdater 中转同步服务）

`Tools/UpdaterServer` 是 `docs/UPDATER_DESIGN.md` 第 4 节所述的中转节点实现：

- Node.js 22+，**零第三方 npm 依赖**（仅使用内置模块与内置 `node:test`）。
- 只做 GitHub Release 异步缓存与静态 HTTPS 分发，不在客户端请求链路实时调用 GitHub API。
- 同步全程原子切换：先写入 `data/tmp/<tag>-*` 并逐一校验 `sha256`/`size`，全部通过后才替换 `data/assets/<tag>/` 与 `data/manifest.json`；失败不会污染线上缓存。
- 单飞锁 + 5 分钟定时兜底；同一时刻最多运行一个同步任务，重复触发会合并为一次补跑。
- 自动重写 `manifest.json` 的 `url` 为中转地址（`<PUBLIC_BASE_URL>/assets/<tag>/<file>`），保留 `fallback_url` 指向 GitHub。
- 默认保留最近 3 个 Release 的缓存资产，自动清理更早目录。

## 1. 目录结构

```text
Tools/UpdaterServer/
├── config.js              # 环境变量解析与校验
├── sync.js                # 同步引擎（GitHub 拉取、校验、原子切换、保留清理、单飞锁）
├── server.js              # HTTP 服务（静态分发、Range、Webhook、Admin、Health）
├── package.json           # npm scripts（无 dependencies）
├── test/                  # 内置 node:test 测试（零依赖）
└── data/                  # 运行期数据（自动创建，已 gitignore）
    ├── manifest.json      # 当前线上清单（已重写 url）
    ├── sync-state.json    # 最近同步状态（供 /health 使用）
    ├── assets/<tag>/...   # 已验证的 Release 资产
    └── tmp/               # 同步暂存区（失败自动清理）
```

## 2. 环境变量

| 变量 | 默认值 | 说明 |
|---|---|---|
| `PORT` | `8080` | HTTP 监听端口（由 Caddy 反代） |
| `HOST` | `127.0.0.1` | 监听地址；生产建议仅本机并交给 Caddy 暴露 HTTPS |
| `DATA_DIR` | `./data` | 缓存与状态目录 |
| `GITHUB_REPO` | `Xdadaxqf/STS2-Genshin-Mods` | 唯一事实源仓库（`owner/repo`） |
| `GITHUB_TOKEN` | 空 | 可选；用于 GitHub API 限流/私有仓库 |
| `GITHUB_API_BASE` | `https://api.github.com` | 测试可指向本地 mock |
| `PUBLIC_BASE_URL` | `https://sts2.zcsb.ltd` | 写入清单 `url` 的中转公开地址（无尾斜杠） |
| `GITHUB_WEBHOOK_SECRET` | 空 | GitHub Webhook Secret；未设置时 `/webhook/github` 返回 503 |
| `ADMIN_TOKEN` | 空 | `/admin/sync` 的 Bearer Token；未设置时返回 503 |
| `SYNC_INTERVAL_MS` | `300000` | 定时兜底轮询间隔（5 分钟）；`0` 禁用轮询 |
| `RETAIN_RELEASES` | `3` | 保留最近多少个 Release 的资产（最小 1） |
| `RELEASE_TAG_PREFIX` | 空 | 可选；仅选择此前缀的 Release（如 `beta-`） |
| `SYNC_ON_START` | `true` | 启动后是否立即触发一次同步 |
| `REQUEST_TIMEOUT_MS` | `15000` | GitHub API / 清单下载超时 |
| `DOWNLOAD_TIMEOUT_MS` | `120000` | Mod 压缩包下载超时 |
| `MAX_MANIFEST_BYTES` | `1048576` | 清单最大字节数 |
| `MAX_WEBHOOK_BYTES` | `1048576` | Webhook / Admin 请求体上限 |

## 3. HTTP 端点

| 端点 | 方法 | 行为 |
|---|---|---|
| `/manifest.json` | `GET` / `HEAD` | 返回当前已验证缓存清单，`Cache-Control: public, max-age=15`，支持 `ETag`/304 |
| `/assets/<tag>/<file>` | `GET` / `HEAD` | 静态分发压缩包，支持单段 `Range`（206/416）、`ETag`/`If-Range`，`Cache-Control: public, max-age=31536000, immutable` |
| `/health` | `GET` | 返回 `status`（`ok`/`degraded`/`starting`/`error`）、`release_tag`、上次同步时间与结果、保留的版本等；无可用清单时返回 503 |
| `/webhook/github` | `POST` | 校验 `X-Hub-Signature-256`（HMAC-SHA256，恒定时间比较）；`ping` 返回 200；`release` 事件异步触发同步并返回 202 |
| `/admin/sync` | `POST` | 校验 `Authorization: Bearer <ADMIN_TOKEN>`；可带 JSON `{"tag":"beta-..."}` 或 `?tag=...`，默认等待同步完成返回结果（`?async=1` 时返回 202） |

安全细节：
- 路径段严格白名单校验（拒绝 `..`、编码斜杠、反斜杠、空字节），并且最终路径必须位于 `data/assets` 内。
- 清单与 Release 标签进入文件系统前均校验安全字符，避免恶意 Release Tag 造成路径穿越。
- 清单校验包括 `schema_version=1`、`release_tag` 与 Release 一致、`mods` 非空、唯一 `id`/`archive_name`、`size` 非负整数、`sha256` 为 64 位十六进制；同时核对 Release 资产是否存在及元数据大小。
- 下载时校验 `Content-Length`（如提供）、实际字节数与 SHA-256 全部匹配后才切换。

## 4. 本地运行与测试

```bash
cd Tools/UpdaterServer
node server.js                 # 启动服务（默认 127.0.0.1:8080）
node sync.js --tag beta-...    # 单次执行同步并输出 JSON 结果
node sync.js                   # 单次同步最新含 manifest.json 的 Release
npm test                       # 等价于 node --test test/
```

手工触发同步：

```bash
curl -X POST "http://127.0.0.1:8080/admin/sync" \
  -H "Authorization: Bearer $ADMIN_TOKEN" \
  -H "Content-Type: application/json" \
  -d '{"tag":"beta-20261218-01"}'

curl "http://127.0.0.1:8080/health"
```

## 5. Lighthouse 部署（systemd + Caddy）

环境文件 `/etc/genshin-updater.env`（权限建议 `600`）：

```ini
PORT=8080
HOST=127.0.0.1
DATA_DIR=/var/lib/genshin-updater
GITHUB_REPO=Xdadaxqf/STS2-Genshin-Mods
PUBLIC_BASE_URL=https://sts2.zcsb.ltd
GITHUB_WEBHOOK_SECRET=<随机长字符串>
ADMIN_TOKEN=<随机长字符串>
SYNC_INTERVAL_MS=300000
RETAIN_RELEASES=3
```

systemd 单元 `/etc/systemd/system/genshin-updater.service`：

```ini
[Unit]
Description=GenshinUpdater relay sync service
After=network-online.target
Wants=network-online.target

[Service]
Type=simple
WorkingDirectory=/opt/genshin-updater
ExecStart=/usr/bin/node /opt/genshin-updater/server.js
EnvironmentFile=/etc/genshin-updater.env
Restart=always
RestartSec=3
User=genshin-updater
Group=genshin-updater

[Install]
WantedBy=multi-user.target
```

Caddyfile（Caddy 负责 TLS；请确认生产环境启用 HTTPS，客户端默认访问 `https://sts2.zcsb.ltd`）：

```caddyfile
sts2.zcsb.ltd {
  encode zstd gzip
  reverse_proxy 127.0.0.1:8080
}
```

`reverse_proxy` 会透传 `Range` 请求与 `206`/`416` 响应，中转服务自身完成静态文件流式分发。部署步骤示例：

```bash
sudo mkdir -p /opt/genshin-updater /var/lib/genshin-updater
sudo cp Tools/UpdaterServer/{config.js,sync.js,server.js,package.json} /opt/genshin-updater/
sudo systemctl daemon-reload
sudo systemctl enable --now genshin-updater
sudo systemctl status genshin-updater
```

GitHub 仓库 Settings → Webhooks 添加：

- Payload URL: `https://sts2.zcsb.ltd/webhook/github`
- Content type: `application/json`
- Secret: 与 `GITHUB_WEBHOOK_SECRET` 一致
- Events: 至少勾选 `Release`（`published`、`released`、`edited`、`prereleased`、`deleted`、`unpublished` 均可触发同步；草稿事件会被忽略）

## 6. 与发版脚本的配合

`Tools/Release/publish.ps1` 生成 `manifest.json` 与各 Mod 的 ZIP，并通过 `gh release create` 上传到 GitHub Release。中转服务随后通过 Webhook 或 5 分钟轮询拉取该 Release：

1. 下载 `manifest.json`，校验协议字段。
2. 下载所有 `archive_name` 对应的 Release 资产到 `data/tmp/<tag>-*`，逐个校验 `size` 与 `sha256`。
3. 原子切换到 `data/assets/<tag>/`，写入重写后的 `data/manifest.json`（`url` 指向本中转、`fallback_url` 保留 GitHub）。
4. 清理超出保留数量的旧资产目录。

发版脚本可在上传后直接调用中转的 `/admin/sync`（`-SyncUrl` + Admin Token），无需等待 Webhook 或轮询。
