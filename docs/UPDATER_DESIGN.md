# 自动更新系统架构设计（GenshinUpdater + Lighthouse 中转 + 腾讯云 COS）

> 本文档定义 `STS2-Genshin-Mods` 已上线实测的强制自动更新体系（当前协议版本 **`schema_version: 2`**，向下兼容 `schema_version: 1`），面向内部 Beta 联机测试与后续正式分发，确保所有联机玩家的 Mod 文件哈希严格一致。

---

## 1. 设计目标与核心特性

1. **联机版本强一致（强制门禁）**：启动游戏后立即挂起全屏模态遮罩阻断操作；逐文件比对全部受管 Mod 的本地 SHA-256，存在缺失或不一致时自动下载校验并重启替换，未通过前不允许开始游戏。
2. **文件级增量更新（`schema_version: 2`）**：将 `.dll`、`.json`、`.pck` 拆分为独立资产发布。日常仅修改代码时，客户端自动跳过未变动的 100+ MB `.pck` 文件（0 流量）；同时天然支持版本升级与紧急回滚。
3. **腾讯云 COS 私有桶 + 5 分钟动态预签名**：
   - COS 存储桶设为**私有读写**，防止公开直链被恶意刷流量；
   - `lighthouse` 节点经代理从 GitHub Release 拉取并校验后，通过广州同地域内网免费上传至 COS 私有桶；
   - 玩家请求 `GET /manifest.json` 时，`lighthouse` 实时签发 **5 分钟有效期的 COS 预签名链接**（实测外网下载 73.9~89.2 Mbps），并附带 `lighthouse` 中转与 GitHub Release 两级自动回退。
4. **零外部 Mod 依赖**：`GenshinUpdater` 不依赖 `STS2-RitsuLib`、`0Harmony.dll` 或 `SmartFormat.dll`，仅引用 `sts2.dll` 与 `GodotSharp.dll`（`has_pck: false`、`affects_gameplay: false`）。
5. **Windows 文件锁安全与保留文件红线**：运行中流式下载校验至暂存区 → 启动内嵌外部脚本 `apply-update.ps1` → 退出游戏释放句柄 → 备份待替换文件 → 原子覆盖并严格跳过已存在的受保护配置文件（v2 通过 `preserve_if_exists: true` 保护 `effects.json`、`updater.json`；`.geo-managed` 在 v2 非分发文件自然不受触碰、在 v1 通过 `preserve_files` 保护）→ 失败完整回滚 → 自动通过 Steam（`steam://rungameid/2868840`）或原可执行文件重启游戏。
6. **无头测试与应急逃生**：检测到 `DisplayServer == "headless"`、`GEO_SMOKE=1` 或 `STS2_UPDATER_BYPASS=1` 时自动跳过门禁。

---

## 2. 总体拓扑

```mermaid
flowchart LR
    subgraph Publish["发布侧（开发者环境）"]
         A["编译验收全部 Mod<br/>GeoMod / RaidenMod / HutaoMod / GenshinUpdater / 新增 Mod"] --> B["Tools/Release/publish.ps1<br/>生成单文件资产 + SHA-256 + manifest.json (v2)"]
        B --> C["GitHub Release<br/>(唯一事实源，最后上传 manifest.json)"]
    end

    subgraph Relay["国内中转与加速层（lighthouse + 腾讯云 COS）"]
        C -->|"本地代理自动拉取<br/>Webhook + 5分钟定时兜底"| D["Node.js 24 Sync Service<br/>(Tools/UpdaterServer, 零第三方依赖)"]
        D -->|"同地域内网直传 + 自动清理旧前缀"| E["腾讯云 COS 私有读写桶<br/>(ap-guangzhou)"]
        D --> F["Caddy HTTPS<br/>https://sts2.zcsb.ltd"]
    end

    subgraph Client["玩家客户端（GenshinUpdater 0.2.0）"]
        G["启动游戏 → CanvasLayer(128)<br/>全屏模态强阻断遮罩"] -->|"1. 拉取动态签名 manifest.json"| F
        G -->|"2. 主源：5 分钟 COS 预签名高速下载"| E
        G -.->|"3. 回退：lighthouse 静态 / GitHub"| F
        G --> H["逐文件比对 SHA-256<br/>跳过未变更 .pck，仅下变化文件"]
        H --> I["拉起 apply-update.ps1 → 退出游戏<br/>→ 备份/原子替换/失败回滚 → 自动重启"]
    end
```

---

## 3. `manifest.json` 协议规范（`schema_version: 2`）

发版脚本按 `<ModId>__<FileName>` 生成扁平资产名并写入 `manifest.json`；`lighthouse` 启用 COS 后每次响应 `GET /manifest.json` 动态签发预签名 `url` 并补充兼容字段 `path` / `file_name` 与 `fallback_url`：

```json
{
  "schema_version": 2,
  "channel": "beta",
  "release_tag": "beta-20261218-02",
  "published_at": "2026-12-18T05:32:36Z",
  "min_game_version": "0.115.0",
  "mods": [
    {
      "id": "GeoMod",
      "name": "磐契 · 钟离",
      "version": "0.10.8",
      "required": true,
      "files": [
        {
          "path": "GeoMod.dll",
          "file_name": "GeoMod.dll",
          "asset_name": "GeoMod__GeoMod.dll",
          "url": "https://<bucket>.cos.<region>.myqcloud.com/assets/beta-20261218-02/GeoMod__GeoMod.dll?q-sign-algorithm=sha1&...",
          "fallback_url": "https://sts2.zcsb.ltd/assets/beta-20261218-02/GeoMod__GeoMod.dll",
          "github_url": "https://github.com/Xdadaxqf/STS2-Genshin-Mods/releases/download/beta-20261218-02/GeoMod__GeoMod.dll",
          "size": 19488256,
          "sha256": "...",
          "preserve_if_exists": false
        },
        {
          "path": "effects.json",
          "file_name": "effects.json",
          "asset_name": "GeoMod__effects.json",
          "url": "...",
          "fallback_url": "...",
          "github_url": "...",
          "size": 176,
          "sha256": "...",
          "preserve_if_exists": true
        }
      ]
    }
  ]
}
```

- **向下兼容**：客户端 `GenshinUpdater 0.2.0` 与中转服务均同时兼容 `schema_version: 1`（整包 ZIP）与 `schema_version: 2`（`files[]` 文件级增量）。
- **字段兼容**：客户端同时识别 `path` 与 `file_name`；服务端在动态签发清单时自动补齐 `path`。

---

## 4. 中转与 COS 同步服务（`Tools/UpdaterServer/`）

运行在 `lighthouse`（Ubuntu + Node.js v24 + Caddy + `systemd`），零第三方 npm 依赖，由 4 个核心模块组成：
- `config.js`：环境变量加载与严格校验（未配置 `COS_BUCKET` 时自动降级为纯本地静态中转模式）。
- `cos.js`：零依赖腾讯云 COS v5（`q-sign-algorithm=sha1`）签名、`HEAD`/`PUT`/`DELETE` 对象管理与同地域内网上传支持；当启用 `NODE_USE_ENV_PROXY` 时自动为 COS 域名追加 `NO_PROXY` 绕过代理。
- `sync.js`：单飞并发锁、GitHub Release 拉取、逐文件 `size` + `SHA-256` 校验、COS 全量上传成功才原子切换 `manifest.json`、保留最近 3 个版本并同步清理旧本地目录与旧 COS 前缀。
- `server.js`：提供 `/health`（含 `cos_enabled`）、`/manifest.json`（COS 模式返回 `Cache-Control: no-store` 动态预签名）、`/assets/<tag>/<file>`（Range 206 断点续传与路径穿越防护）、`/webhook/github`（HMAC-SHA256 验签）与 `/admin/sync`（Bearer 鉴权）。

---

## 5. 新增 Mod 扩展机制

- **客户端与服务端 0 改动**：只要新 Mod 出现在 `manifest.json` 的 `mods[]` 中：
  - `required: true` → 玩家本地缺失时自动建目录完整安装，已有时自动文件级增量同步；
  - `required: false` → 未安装玩家跳过，已安装玩家自动保持最新。
- **唯一需改动位置**：发版脚本 [Tools/Release/publish.ps1](../Tools/Release/publish.ps1)（须同步登记 `$supportedMods`、默认 `$Mods`、`Get-ModProjectDir`、`Get-ModFileNames`、`Get-PreserveFiles`、`Test-PreserveIfExists`、`Resolve-ArtifactFiles`、构建 switch，以及如需 `required: false` 时调整硬编码 `required = $true`），详见 [WORKFLOW.md](WORKFLOW.md) §4.3。
