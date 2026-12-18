# 开发与集成流程指南

> 本文档规范 `GeoMod` 与 `RaidenMod` 的环境配置、生成/校验、测试构建、无界面回归、正式打包部署及 Git 集成流程。

---

## 1. 环境要求与当前机器边界

### 1.1 标准开发环境要求

| 组件 | 要求 | 用途 |
|---|---|---|
| OS | Windows 10/11 | 游戏本体、GodotSharp 与 `System.Drawing` 位图脚本依赖 |
| .NET SDK | **.NET 9 SDK** | 编译 `GeoMod.csproj` 与 `RaidenMod.csproj`（`<TargetFramework>net9.0</TargetFramework>`） |
| Node.js | Node.js 18+（推荐 22/24） | 运行 `generate.cjs`、`pack.cjs`、`check.cjs`、`report.cjs`、`guide.cjs` |
| PowerShell | 推荐 PowerShell 7（`pwsh`）；5.1 可分步执行 | 运行 `build.ps1`、`atlas.ps1`、`import.ps1` |
| 游戏与依赖 | 《杀戮尖塔 2》 `0.115.0` + `STS2-RitsuLib` `0.6.23` | 提供 `sts2.dll`、`GodotSharp.dll`、`0Harmony.dll`、`SmartFormat.dll` 与 `RitsuLib.References.props` |
| FFmpeg + 语音源（仅 GeoMod 全量重打包） | `ffmpeg` + `素材/语音/*全语音*.mp3`（未入库） | `Projects/GeoMod/extract.ps1` 切片语音 |

### 1.2 当前工作区（`f:\S2mod\repo`）环境现状（2026-12-18 实测）

- 已就绪：`git 2.56.1`、`node v24.21.0`、Windows PowerShell 5.1。
- **当前缺失**：`.NET 9 SDK`（本机仅装 `8.0.425`）、`pwsh`、`ffmpeg`、`F:\SteamLibrary\steamapps\common\Slay the Spire 2` 与 `RitsuDir`。
- **结论**：在本机可直接进行代码/文档/数据表编辑、Git 同步与部分 Node 脚本审查；完整 C# 编译、PCK 打包与无界面游戏回归需补齐 `.NET 9 SDK` + 游戏/RitsuLib 目录，或在已配置的活机环境（参见 `AGENTS.md`）执行。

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

> 注意：仓库根 `build.ps1` 在 PowerShell 5.1 下可能因中文路径编码在 `extract.ps1` 报错，且会覆盖 `DOTNET_ROOT`（见 `DEF-002`）。在 PowerShell 5.1 下建议分步执行，或通过 `-p:GameDir=... -p:RitsuDir=...` 显式传参。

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

## 3. RaidenMod 开发集成流程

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

- 也可以直接运行 `Projects/RaidenMod/build.ps1`（会自动调用 `import.ps1`、编译并将 `RaidenMod.json`/`RaidenMod.pck`/`RaidenMod.dll` 复制到 `dist/RaidenMod`）。
- 若修改了遗物矢量路径 `draw.cjs`，先执行 `./paint.ps1` 更新 `Art/04.png`，再执行 `import.ps1`。

---

## 4. 版本发布与 Git 集成清单

每次准备提交或发版前，按以下清单逐项核对：

1. **版本号四处对齐**：
   - GeoMod：`Projects/GeoMod/GeoMod.csproj` `<Version>` == `Projects/GeoMod/GeoMod.json` `version` == `docs/PROGRESS.md` == `docs/HANDOFF.md`（并同步 `AGENTS.md` / `README.md`）。
   - RaidenMod：`Projects/RaidenMod/RaidenMod.csproj` `<Version>` == `Projects/RaidenMod/RaidenMod.json` `version` == `Projects/RaidenMod/README.md` == `docs/PROGRESS.md` == `docs/HANDOFF.md`。
2. **禁止提交构建产物与私密/外部素材**：确认 `git status` 中不含 `*.dll`、`*.pck`、`*.zip`、`bin/`、`obj/`、`Output/`、`dist/`、`素材/`。
3. **测试证据留档**：记录实际跑过的命令与结果摘要到 `docs/PROGRESS.md` 或 `docs/REVIEWS.md`；未运行或无法运行的检查必须如实标注。
4. **交接同步**：提交推送前更新 `docs/HANDOFF.md` 与 `docs/DEFECTS.md`。
