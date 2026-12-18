# 自动更新系统架构设计（GenshinUpdater + Lighthouse 中转）

> 本文档定义 `STS2-Genshin-Mods` 的强制自动更新体系，面向内部 Beta 联机测试与后续正式分发，确保所有联机玩家的 Mod 版本严格一致。

---

## 1. 设计目标与约束

1. **联机版本强一致（强制门禁）**：启动游戏后自动检查最新清单；若存在新版本或缺少必需 Mod，自动全屏遮罩阻断进入游戏，自动下载、校验并重启应用更新，未完成更新前不允许开始游戏。
2. **零外部 Mod 依赖**：更新 Mod（`GenshinUpdater`）不依赖 `STS2-RitsuLib`，仅依赖 `sts2.dll` 与 `GodotSharp.dll`，且 `affects_gameplay: false`、`has_pck: false`，确保业务 Mod 异常时更新器仍可独立恢复。
3. **读写彻底解耦**：
   - 发布侧由开发者显式打包并发布到 GitHub Release（不随未验收的 `commit` 自动发版）。
   - 中转服务器（`lighthouse` / `zcsb.ltd`）只做 **GitHub Release 异步缓存 + 静态 HTTPS 分发**，不在客户端请求链路中实时编译或阻塞调用 GitHub API。
4. **Windows 文件锁安全**：采用**两阶段原子替换**（运行中下载校验至暂存区 → 启动独立外部替换脚本 → 退出游戏释放 DLL/PCK 句柄 → 备份旧版 → 白名单替换 → 失败回滚 → 自动重启游戏）。
5. **严格遵守项目架构红线**：更新 `GeoMod` 等 Mod 时绝不覆盖用户本地配置（如 `effects.json`、`.geo-managed`、`updater.json`）。
6. **无头测试与应急逃生**：检测到 `DisplayServer == "headless"`、`GEO_SMOKE=1` 或 `STS2_UPDATER_BYPASS=1` 时自动跳过门禁，不影响自动化回归与本地调试。

---

## 2. 总体拓扑

```mermaid
flowchart LR
    subgraph Publish["发布侧（开发者活机）"]
        A["构建验收通过<br/>GeoMod / RaidenMod / GenshinUpdater"] --> B["Tools/Release/publish.ps1<br/>打包 ZIP + SHA-256 + manifest.json"]
        B --> C["GitHub Release<br/>(唯一事实源)"]
    end

    subgraph Relay["国内中转节点（lighthouse / sts2.zcsb.ltd）"]
        C -->|"Webhook (HMAC-SHA256)<br/>+ 5分钟定时兜底"| D["Node.js 22 Sync Service<br/>原子拉取 & SHA-256 校验"]
        D --> E["本地静态缓存目录<br/>manifest.json + assets/"]
        E --> F["Caddy HTTPS<br/>(Range 断点续传)"]
    end

    subgraph Client["玩家客户端（GenshinUpdater Mod）"]
        G["启动游戏 → CanvasLayer(128)<br/>全屏模态强阻断遮罩"] -->|"1. 优先拉取主节点"| F
        G -.->|"2. 主节点故障自动兜底"| C
        G --> H["校验版本 → 下载至 _updater_staging<br/>→ 校验 SHA-256"]
        H --> I["拉起 apply-update.ps1 → 退出游戏<br/>→ 备份/替换/回滚 → 重启 Steam/游戏"]
    end
```

---

## 3. `manifest.json` 协议规范

发版时生成并上传至 GitHub Release 资产，中转服务器缓存后会将其中的 `url` 自动重写为中转镜像地址（并保留原始 `fallback_url`）。

```json
{
  "schema_version": 1,
  "channel": "beta",
  "release_tag": "beta-20261218-01",
  "published_at": "2026-12-18T10:30:00Z",
  "min_game_version": "0.115.0",
  "mods": [
    {
      "id": "GenshinUpdater",
      "name": "原神模组自动更新器",
      "version": "0.1.0",
      "required": true,
      "archive_name": "GenshinUpdater-0.1.0.zip",
      "url": "https://sts2.zcsb.ltd/assets/beta-20261218-01/GenshinUpdater-0.1.0.zip",
      "fallback_url": "https://github.com/Xdadaxqf/STS2-Genshin-Mods/releases/download/beta-20261218-01/GenshinUpdater-0.1.0.zip",
      "size": 51200,
      "sha256": "0123456789abcdef...",
      "preserve_files": ["updater.json"]
    },
    {
      "id": "GeoMod",
      "name": "磐契 · 钟离",
      "version": "0.10.8",
      "required": true,
      "archive_name": "GeoMod-0.10.8.zip",
      "url": "https://sts2.zcsb.ltd/assets/beta-20261218-01/GeoMod-0.10.8.zip",
      "fallback_url": "https://github.com/Xdadaxqf/STS2-Genshin-Mods/releases/download/beta-20261218-01/GeoMod-0.10.8.zip",
      "size": 18432000,
      "sha256": "abcdef0123456789...",
      "preserve_files": ["effects.json", ".geo-managed"]
    },
    {
      "id": "RaidenMod",
      "name": "一心净土 · 雷电影",
      "version": "0.7.1",
      "required": true,
      "archive_name": "RaidenMod-0.7.1.zip",
      "url": "https://sts2.zcsb.ltd/assets/beta-20261218-01/RaidenMod-0.7.1.zip",
      "fallback_url": "https://github.com/Xdadaxqf/STS2-Genshin-Mods/releases/download/beta-20261218-01/RaidenMod-0.7.1.zip",
      "size": 15360000,
      "sha256": "fedcba9876543210...",
      "preserve_files": []
    }
  ]
}
```

### ZIP 包目录约定
每个 Mod 压缩包根目录直接包含该 Mod 的运行文件（或单层 `<ModId>/` 目录，替换脚本自动兼容两种解压结构）：
- `GeoMod`：`GeoMod.dll`、`GeoMod.json`、`GeoMod.pck`、`effects.json`（仅首次安装复制，已有则保留）
- `RaidenMod`：`RaidenMod.dll`、`RaidenMod.json`、`RaidenMod.pck`
- `GenshinUpdater`：`GenshinUpdater.dll`、`GenshinUpdater.json`、`updater.json`（仅首次安装复制，已有则保留）

---

## 4. 中转同步服务设计（`Tools/UpdaterServer`）

运行在 `lighthouse`（Ubuntu + Node.js 22 + Caddy），零第三方 npm 依赖：

| 端点 | 方法 | 作用 |
|---|---|---|
| `/manifest.json` | `GET` | 返回当前已验证缓存的 `manifest.json`（`Cache-Control: public, max-age=15`） |
| `/assets/<tag>/<file>` | `GET` / `HEAD` | 静态下载 Mod 压缩包（支持 `Range` 断点续传，`Cache-Control: public, max-age=31536000, immutable`） |
| `/health` | `GET` | 健康检查，返回 `status`、当前 `release_tag`、上次同步时间与结果 |
| `/webhook/github` | `POST` | 接收 GitHub `release` 事件，校验 `X-Hub-Signature-256` 后异步触发同步 |
| `/admin/sync` | `POST` | 带 `Authorization: Bearer <ADMIN_TOKEN>` 的手动即时同步入口 |

### 高可用与原子性保障
1. **原子切换**：同步新 Release 时先下载到 `data/tmp/<tag>/` 并逐一校验 `sha256`；全部通过后才原子 `rename` 到 `data/assets/<tag>/` 并替换 `data/manifest.json`。任何网络中断或校验失败都不会污染现有线上缓存。
2. **定时兜底 + 防并发锁**：除 Webhook 即时触发外，内置定时轮询（默认 5 分钟）防丢消息；同一时刻最多运行一个同步任务（单飞锁）。
3. **版本保留与清理**：默认保留最近 3 个 Release 的缓存资产，自动清理更早的历史包以节省磁盘。

---

## 5. 客户端强制更新状态机（`Projects/GenshinUpdater`）

```mermaid
stateDiagram-v2
    [*] --> CheckBypass: ModInitializer 启动
    CheckBypass --> Unlocked: headless / GEO_SMOKE=1 / STS2_UPDATER_BYPASS=1
    CheckBypass --> BlockingOverlay: 正常启动，挂起全屏模态遮罩
    BlockingOverlay --> FetchingManifest: 请求主站 manifest.json (失败回退 GitHub)
    FetchingManifest --> ErrorState: 全部端点失败
    ErrorState --> FetchingManifest: 用户点击「重试」
    ErrorState --> [*]: 用户点击「退出游戏」
    FetchingManifest --> Comparing: 解析清单并扫描本地 mods/<id>/<id>.json
    Comparing --> Unlocked: 所有受管 Mod 版本均一致
    Comparing --> Downloading: 发现过期或缺失的 Mod
    Downloading --> ErrorState: 下载失败或 SHA-256 不匹配
    Downloading --> LaunchingApplier: 全部下载校验完成，写入 apply-plan.json
    LaunchingApplier --> QuitForApply: 启动外部 apply-update.ps1 并自动退出游戏
    QuitForApply --> [*]: 外部脚本替换完成后自动重启游戏
```

### 关键细节
- **全屏强阻断**：挂载在 `SceneTree.Root` 的 `CanvasLayer`（`Layer = 128`），根节点 `Control` 使用 `MouseFilterEnum.Stop` 覆盖全屏，并在 `_UnhandledInput` / `_Input` 中消费掉快捷键，防止玩家绕过遮罩操作主菜单。
- **自更新顺序**：若本次既包含 `GenshinUpdater` 自身更新又包含 `GeoMod`/`RaidenMod` 更新，全部一并下载至暂存区，由同一个外部 `apply-update.ps1` 在游戏退出后一次性原子替换。
- **自动重启**：替换脚本默认通过 `steam://rungameid/2868840` 拉起游戏（确保 Steam 联机鉴权正常），若检测到非 Steam 启动环境则回退为原进程可执行路径。
- **自动回滚**：外部替换脚本先备份旧目录到 `mods/_updater_backup/<timestamp>/<modId>`；若覆盖过程任何文件写入失败，自动从备份还原并在日志中记录错误。
