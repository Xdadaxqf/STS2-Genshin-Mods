# 开发与集成流程指南

> 本文档规范 `GeoMod`、`RaidenMod`、`HutaoMod` 的环境配置、生成/校验、测试构建、无界面回归、正式打包部署及 Git 集成流程。

---

## 1. 环境要求与当前机器边界

### 1.1 标准开发环境要求

| 组件 | 要求 | 用途 |
|---|---|---|
| OS | Windows 10/11 | 游戏本体、GodotSharp 与 `System.Drawing` 位图脚本依赖 |
| .NET SDK | **.NET 9 SDK** | 编译 `GeoMod.csproj`、`RaidenMod.csproj`、`HutaoMod.csproj` 与 `GenshinUpdater.csproj`（`<TargetFramework>net9.0</TargetFramework>`） |
| Node.js | 内容生成脚本最低 18+；`Tools/UpdaterServer` 要求 **Node >= 22**（`lighthouse` 实测 Node 24） | 运行 `generate.cjs`、`pack.cjs`、`check.cjs`、`report.cjs`、`guide.cjs` 及中转同步服务 |
| PowerShell | 推荐 PowerShell 7（`pwsh`）；5.1 可分步执行 | 运行 `build.ps1`、`atlas.ps1`、`import.ps1`、`publish.ps1` |
| GitHub CLI（可选） | `gh`（仅 `publish.ps1` 非 `-DryRun` 一键上传时必需） | `gh release create` 自动创建 Release 并上传资产 |
| 游戏与依赖 | 《杀戮尖塔 2》 `0.115.0` + `STS2-RitsuLib` `0.6.23` | 提供 `sts2.dll`、`GodotSharp.dll`、`0Harmony.dll`、`SmartFormat.dll` 与 `RitsuLib.References.props` |
| FFmpeg + 语音源（仅 GeoMod 全量重打包） | `ffmpeg` + `素材/语音/*全语音*.mp3`（未入库） | `Projects/GeoMod/extract.ps1` 切片语音 |

### 1.2 当前工作区（`f:\S2mod\repo`）环境现状（2026-12-18 实测）

- 已就绪：`git 2.52.0.windows.1`、`node v24.21.0`、`.NET SDK 9.0.321`、Windows PowerShell 5.1、本地 Steam 游戏目录（`E:\Steam\steamapps\common\Slay the Spire 2`）与 `RitsuDir`（`E:\Steam\steamapps\workshop\content\2868840\3747602295`）。
- **当前缺失**：`pwsh`、`ffmpeg`、`gh` CLI（以及 GeoMod 未入库的原始语音源）。
- **结论**：本机已具备全部四个 Mod（`GeoMod`、`RaidenMod`、`HutaoMod`、`GenshinUpdater`）通过显式 `-p:GameDir=... -p:RitsuDir=...` 参数的 `.NET 9` 编译、Node 静态校验、中转服务端 20 项单测与本地 Steam 实机测试能力；仅 GeoMod 全量重切语音仍需 `ffmpeg` + 语音源，`publish.ps1` 非 `-DryRun` 一键上传需补装 `gh` CLI（无 `gh` 时使用 `-DryRun` 生成产物再通过 GitHub API 或网页上传）。
- **活机（2026-12-18/19 Codex 整理）**：游戏与 RitsuLib 位于 `F:\SteamLibrary\...`，.NET 9 位于 `F:\GPT\STS2-Modding\Tools\dotnet`，Node 使用 DSH 运行时路径；`git` 不在全局 PATH。Codex 已验证三模组 Release 构建、`Tests/check.cjs`、`RaidenMod/check.cjs`、`HutaoMod/audit.cjs` 与隔离引擎日志（详见 `docs/PROGRESS.md`）。

---

## 2. GeoMod 开发集成流程

### 2.1 修改不同内容时的最小执行路径

1. **仅改 C# 源码（未改数据表/美术/本地化）**：
   - 无需重跑 `atlas.ps1` / `extract.ps1` / `generate.cjs`（前提是已有最新 `GeoMod.pck`）。
   - 直接执行测试构建或正式构建。
2. **修改数据表/脚本（`cards.tsv`、`items.tsv`、`encounters.json`、`terms.json`、`*.cjs`）**：
   - 必须先运行 `node generate.cjs` 重新生成 `Catalog.g.cs`、`Localization/*.json` 与 `GeoMod.pck`。
   - 运行 `node ../../Tests/check.cjs` 通过全部静态与 PCK 校验。
3. **修改美术 PNG 或语音配置（`voices.json`）**：
   - 美术变更：先运行 `./atlas.ps1`，再跑 `node generate.cjs`。
   - 语音变更：先运行 `./extract.ps1`，再跑 `node generate.cjs`。

### 2.2 标准命令（PowerShell 5.1 兼容分步版）

> 注意：根 `build.ps1` 已修复为仅在本地 `Tools/dotnet/dotnet.exe` 存在时才设置 `DOTNET_ROOT`（见 `DEF-002`）。在 PowerShell 5.1 下若运行根 `build.ps1`，建议传 `-SkipAudio -GameDir ... -RitsuDir ...` 避开中文路径语音切片；若分步执行 `dotnet build`，请通过 `-p:GameDir=... -p:RitsuDir=...` 显式传参。

```powershell
# 在仓库根目录执行（按需替换 GameDir 与 RitsuDir）
$GameDir  = 'F:\SteamLibrary\steamapps\common\Slay the Spire 2'
$RitsuDir = 'F:\SteamLibrary\steamapps\workshop\content\2868840\3747602295'

# 1. 生成与静态校验（修改数据表/脚本/美术后必跑）
Push-Location Projects\GeoMod
node generate.cjs
if ($LASTEXITCODE) { throw 'generate failed' }
node ..\..\Tests\check.cjs
if ($LASTEXITCODE) { throw 'check failed' }

# 2. 测试构建（启用 GEO_TEST 宏，含 Smoke/Synergy/GoldTest/Preview）
dotnet build -c Release -p:GeoTest=True "-p:GameDir=$GameDir" "-p:RitsuDir=$RitsuDir" -v:q
if ($LASTEXITCODE) { throw 'test build failed' }

# 3. 正式构建（不含测试入口）
dotnet build -c Release -p:GeoTest=False "-p:GameDir=$GameDir" "-p:RitsuDir=$RitsuDir" -v:q
if ($LASTEXITCODE) { throw 'release build failed' }
Pop-Location
```

### 2.3 无界面回归与预览测试（活机/测试环境）

| 测试目标 | 环境变量 | 验收标准 |
|---|---|---|
| **基础冒烟 + 174 组单卡 + 99 项联动** | `GEO_SMOKE=1`（加 `GEO_QUICK=1` 仅跑联动） | 运行 `node Tests/report.cjs <log>`：174 runs、0 mismatches、combo 无 FAIL/ERROR |
| **黄金屋全套与第三方兼容** | `GEO_SMOKE=1`, `MINT=1`, `GEO_EVENTS=1` | 日志末尾出现 `[Mint] PASS`，无 `GeoTest failed`；过滤 `creature node doesn't exist` 与退出泄漏噪音 |
| **连续切幕地图类型复现** | `GEO_SMOKE=1`, `GEO_MAP_REPRO=1` | 校验 `ShinjukuMap` 与 `GoldMap` 切换无异常 |
| **视觉预览渲染（窗口模式）** | `GEO_RENDER=<输出目录>` + `GEO_WHALE_RENDER=1` / `STATUS_RENDER=1` / `ENEMY_RENDER=1` | 核对输出帧序列与关键动作/锚点/悬停文本 |

### 2.4 GeoMod 部署与打包规范

1. 确认 `SlayTheSpire2` 进程已退出。
2. 备份既有 `mods\GeoMod` 目录到 `Output\backup-<时间戳>`。
3. 仅覆盖 `GeoMod.dll`、`GeoMod.json`、`GeoMod.pck`；**保留** `.geo-managed` 与用户本地 `effects.json`（首次安装才复制默认 `effects.json`）。
4. 发布 ZIP 结构固定为顶层 `GeoMod/` 目录，包含：`GeoMod.dll`、`GeoMod.json`、`GeoMod.pck`、`effects.json`。
5. 核对 `Output\GeoMod` 与游戏安装目录三个核心文件的 SHA-256 一致。

---

## 3. RaidenMod 与 HutaoMod 开发集成流程

### 3.1 标准构建与校验

```powershell
$GameDir  = 'F:\SteamLibrary\steamapps\common\Slay the Spire 2'
$RitsuDir = 'F:\SteamLibrary\steamapps\workshop\content\2868840\3747602295'

Push-Location Projects\RaidenMod
# 1. 导入美术、切片图集并调用 generate.cjs 生成 Catalog.cs 与 RaidenMod.pck
./import.ps1
if ($LASTEXITCODE) { throw 'import/pack failed' }

# 2. 编译 Release DLL
dotnet build -c Release "-p:GameDir=$GameDir" "-p:RitsuDir=$RitsuDir" -v:q
if ($LASTEXITCODE) { throw 'build failed' }

# 3. 静态纹理、本地化、调整表契约与战斗分支逻辑校验
node check.cjs
if ($LASTEXITCODE) { throw 'check failed' }

# 4. 可选：生成离线图鉴（输出至 obj/）
node guide.cjs
Pop-Location
```

- 在游戏路径为默认 `F:\SteamLibrary\...` 的活机上，也可直接运行 `Projects/RaidenMod/build.ps1`（会自动调用 `import.ps1`、编译并将核心文件复制到 `dist/RaidenMod`）。**注意**：该脚本暂不透传 `GameDir`/`RitsuDir`（`RaidenMod.csproj` 默认 `F:\...`），在 `E:\Steam\...` 等非默认路径机器请使用上方 §3.1 显式传参命令编译。
- 若修改了遗物矢量路径 `draw.cjs`，先执行 `./paint.ps1` 更新 `Art/04.png`，再执行 `import.ps1`。

---

### 3.2 HutaoMod 开发集成流程

```powershell
Push-Location Projects\HutaoMod
# 需要 PATH 中有 node；assets.ps1 会导出 obj/tex/*.raw 并运行 make.cjs 生成 HutaoMod.pck
./assets.ps1
if ($LASTEXITCODE) { throw 'PCK build failed' }
node audit.cjs
if ($LASTEXITCODE) { throw 'PCK audit failed' }
dotnet build -c Release "-p:GameDir=$GameDir" "-p:RitsuDir=$RitsuDir" -v:q
if ($LASTEXITCODE) { throw 'build failed' }
Pop-Location
```

- 也可直接运行 `Projects\HutaoMod\build.ps1`：依次执行 `assets.ps1`、`node audit.cjs`、Release 编译，并将 `HutaoMod.dll`、`HutaoMod.json`、`HutaoMod.pck` 复制到 `dist\HutaoMod`（`publish.ps1` 的候选目录优先读取此处）。
- 人工维护源：`content.json`（卡名/基础与升级文案/费用/稀有度/顺序）、`Resolve.cs`、`Cards.cs`、`Life.cs`、`Veil.cs`、`Rig.cs`、`Motion.cs`、`PlumFx.cs`、`events.txt`、`relics.txt`、`Art/**`、`*.cjs`、`*.ps1`；生成物 `Catalog.cs`、`HutaoMod.pck`、`obj/**` 不要手改。不要改变已发布 ID 或重排源表。
- 仅隔离测试构建定义 `HU_TEST`；`run.ps1`/`render.ps1` 只用于独立测试副本，测试后必须重新正式构建 Release。`verification.txt`、`results.txt`、`Hutao-review.html` 为验证与平衡对照记录。

---

## 4. 自动更新 Mod（`GenshinUpdater`）与全仓统一发版流程

完整架构见 [UPDATER_DESIGN.md](UPDATER_DESIGN.md)。

### 4.1 构建与自测 `GenshinUpdater` 与中转服务

```powershell
# 1. 编译 GenshinUpdater（零 RitsuLib 依赖）
dotnet build Projects\GenshinUpdater\GenshinUpdater.csproj -c Release `
  "-p:GameDir=E:\Steam\steamapps\common\Slay the Spire 2" -v:minimal

# 2. 运行中转服务与 COS 预签名自动化单测（20 项）
Push-Location Tools\UpdaterServer
node --test test/cos.test.js test/schema2.test.js test/sync.test.js test/server.test.js
Pop-Location
```

HutaoMod 的构建与内容校验：`Projects\HutaoMod\build.ps1` 与 `node audit.cjs`（见 §3.2）。

### 4.2 标准发版步骤（`schema_version: 2` 文件级增量 + 腾讯云 COS）

1. **版本号对齐**：
   - `GeoMod`：`Projects/GeoMod/GeoMod.csproj` == `Projects/GeoMod/GeoMod.json`
   - `RaidenMod`：`Projects/RaidenMod/RaidenMod.csproj` == `Projects/RaidenMod/RaidenMod.json` == `Projects/RaidenMod/README.md`
   - `HutaoMod`：`Projects/HutaoMod/HutaoMod.csproj` == `Projects/HutaoMod/HutaoMod.json` == `Projects/HutaoMod/README.md`
   - `GenshinUpdater`：`Projects/GenshinUpdater/GenshinUpdater.csproj` == `Projects/GenshinUpdater/GenshinUpdater.json` == `Projects/GenshinUpdater/Main.cs`（`Version` 常量）
   - 同步更新 `README.md`、`AGENTS.md`、`docs/ARCHITECTURE.md`、`docs/PROGRESS.md`、`docs/HANDOFF.md`。
2. **正式构建与生成发布产物**：
   - 确保 `GeoMod` 以 `GeoTest=False` 编译（严禁带入测试入口）；
   - 注意：`publish.ps1` 默认 `-GameDir`/`-RitsuDir` 指向 `E:\Steam\...`（活机需显式传入 `F:\SteamLibrary\...`），且 `Invoke-RaidenBuild`、`Invoke-HutaoBuild` 调用的项目 `build.ps1` 暂不透传自定义路径；在非 `F:\` 机器推荐先按 §2/§3/§3.2/§4.1 显式编译，再通过 `-SkipBuild -StagingRoot <暂存目录>` 打包。
   - 运行发版脚本生成 `schema_version: 2` 文件级产物与 `manifest.json`（先用 `-DryRun` 本地核对）：
     ```powershell
     # 按当前机器路径显式传参（或在预编译后使用 -SkipBuild -StagingRoot <目录>）
     ./Tools/Release/publish.ps1 -Channel beta -Tag beta-YYYYMMDD-NN `
       -GameDir 'E:\Steam\steamapps\common\Slay the Spire 2' `
       -RitsuDir 'E:\Steam\steamapps\workshop\content\2868840\3747602295' -DryRun
     ```
   - 核对 `Output\release\<Tag>\manifest.json` 中各 Mod 版本、文件列表、SHA-256 及分发配置文件的 `preserve_if_exists: true`（保护 `effects.json`、`updater.json`；`.geo-managed` 在 v2 不列入分发文件列表，天然不受触碰）。
3. **上传 GitHub Release（先传资产、最后传 `manifest.json`）**：
   - **方式 A（已安装并登录 `gh` CLI）**：去掉 `-DryRun` 直接运行 `publish.ps1`；`-Channel beta` 会自动附加 `--prerelease`，脚本先上传 `assets/*`、最后上传 `manifest.json`，并可附加 `-SyncUrl https://sts2.zcsb.ltd -AdminToken <token>` 上传后立即触发中转同步。
   - **方式 B（本机未安装 `gh` 时）**：用 `-DryRun` 生成产物后，通过 GitHub Releases API 或网页端创建对应 Tag 的 Release（Beta 通道勾选 Pre-release），先上传 `Output\release\<Tag>\assets\*`，**最后上传 `manifest.json`**。
4. **验证中转与 COS 上线**：
   - 等待 `lighthouse` 5 分钟定时同步（或调用 `POST /admin/sync` / 重启 `sts2-updater.service` 即时同步），其会经代理拉取 GitHub Release 并通过广州同地域内网上传至腾讯云 COS 私有桶；
   - 验证 `https://sts2.zcsb.ltd/health` 返回 `release_tag` 为新 Tag、`cos_enabled: true`、`last_sync_ok: true`；
   - 验证 `https://sts2.zcsb.ltd/manifest.json` 返回 `200`、`schema_version: 2`、`Cache-Control: no-store`，且每个文件均带 `path` / `file_name`、COS 预签名 `url` 与 `fallback_url`。

### 4.3 【强制要求】后续新增 Mod 包的发版登记规范

`GenshinUpdater` 客户端与 `Tools/UpdaterServer` 服务端均为 `manifest.json` 驱动，**新增 Mod 无需修改客户端或服务端代码**；但任何新增 Mod 包在合入仓库前，**必须完成以下 3 项登记**（当前 `GeoMod`、`RaidenMod`、`HutaoMod`、`GenshinUpdater` 已登记）：

1. **修改 [Tools/Release/publish.ps1](../Tools/Release/publish.ps1) 的全部硬编码登记点**：
   - `$supportedMods` 白名单与默认 `$Mods` 列表；
   - `Get-ModProjectDir`（登记源码目录如 `Projects/<NewModId>`）与 `Get-ModFileNames`（登记运行文件清单）；
   - `Get-PreserveFiles`（供 schema v1）与 **`Test-PreserveIfExists`（供 schema v2 生成 `preserve_if_exists`，不可遗漏）**；
   - `Resolve-ArtifactFiles` 的候选产物目录 switch；
   - 构建 switch（如 `Invoke-HutaoBuild`），以及按需扩展 `Invoke-ContentChecks` 与 `Read-ModMetadata`；
   - `required` 字段目前硬编码为 `$true`（联机强一致必需）；若新 Mod 需作为可选 Mod（`required: false`），必须同步把 schema v1/v2 两处改为按 Mod 查表。
2. **运行 DryRun 校验**：执行 `./Tools/Release/publish.ps1 -Tag dryrun-check -SkipBuild -SkipChecks -StagingRoot <暂存目录> -DryRun`，确认生成的 `manifest.json` 包含新 Mod 的全部文件、`sha256` 与正确的 `preserve_if_exists` 标记。HutaoMod 已按此登记，发版前须确认其 `required` 取值。
3. **同步文档**：更新 `README.md`、`docs/ARCHITECTURE.md`、`docs/WORKFLOW.md`、`docs/HANDOFF.md` 与 `AGENTS.md`。

---

## 5. Git 提交与安全自检清单

每次准备提交或发版前，按以下清单逐项核对：

1. **版本号对齐**：确认所有改动 Mod 的 `.csproj`、`.json`、入口常量与文档版本完全一致。
2. **禁止提交构建产物与敏感信息**：确认 `git status` 中不含 `*.dll`、`*.pck`、`*.zip`、`bin/`、`obj/`、`Output/`、`dist/`、`素材/`、`Tools/UpdaterServer/data/`，且**严禁包含任何 COS 密钥、GitHub Token、Webhook/Admin Token 或代理订阅链接**。
3. **测试证据留档**：记录实际跑过的命令与结果摘要到 `docs/PROGRESS.md` 或 `docs/REVIEWS.md`；未运行或无法运行的检查必须如实标注。
4. **交接同步**：提交推送前更新 `docs/HANDOFF.md` 与 `docs/DEFECTS.md`。
