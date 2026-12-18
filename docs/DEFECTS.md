# 缺陷与风险记录

> 本文档统一登记项目中发现的代码缺陷、脚本/构建问题、文档漂移与实机验收风险。
>
> **分级标准**：`P0` 阻断运行/崩溃或数据损坏 · `P1` 影响构建/发布或导致严重误导 · `P2` 边界隐患/可维护性缺陷 · `P3` 待验证风险或体验优化。  
> **状态流转**：`Open` → `In Progress` → `Fixed (Pending Verify)` → `Closed` / `Won't Fix`。

---

## 1. 开放缺陷总表

| ID | 级别 | 范围 | 标题 | 状态 | 发现日期 |
|---|---|---|---|---|---|
| [DEF-001](#def-001) | P1 | 文档 / 发布 | 双模组版本号与根目录文档存在多处漂移 | Closed | 2026-12-18 |
| [DEF-002](#def-002) | P1 | GeoMod 构建 | `build.ps1` 无条件覆写 `DOTNET_ROOT` 且 `extract.ps1` 强依赖外部语音源 | Fixed (Pending Verify) | 2026-12-18 |
| [DEF-003](#def-003) | P2 | GeoMod & RaidenMod UI | `StoryArt.cs` 缺少 `art.Size` 零值保护且 `Resized` 事件可能重复绑定 | Fixed (Pending Verify) | 2026-12-18 |
| [DEF-004](#def-004) | P2 | GeoMod 工程配置 | 测试文件在 `GeoMod.csproj` 与 `#if GEO_TEST` 间的隔离方式不统一 | Closed | 2026-12-18 |
| [DEF-005](#def-005) | P2 | 开发环境 | 当前工作机 `f:\S2mod\repo` 已补齐 `.NET 9 SDK` 与 Steam 游戏/RitsuLib，仅缺 `pwsh`/`ffmpeg`/`gh` | Closed | 2026-12-18 |
| [DEF-006](#def-006) | P3 | 三模组质量保障 | 联机、完整手打流程与最新内容（GeoMod `0.10.18` / RaidenMod `0.8.7` / HutaoMod `0.9.0`）尚未完成真人实机验收；本轮源码未发版 | Open | 2026-12-18（2026-12-19 更新） |

---

## 2. 缺陷详情

### DEF-001
- **级别 / 状态**：`P1` / `Closed`（2026-12-18）
- **位置**：
  - `README.md`（全篇）
  - `AGENTS.md`（L10, L25, L169, L171）
  - `Projects/GeoMod/GeoMod.csproj`（L4）与 `Projects/GeoMod/GeoMod.json`（L6）
  - `Projects/RaidenMod/README.md`（L1, L10）与 `Projects/RaidenMod/RaidenMod.csproj`（L4）
- **现象**：
  1. `GeoMod` 代码已升至 `0.10.8`，但 `AGENTS.md` 仍写 `0.10.7`，根目录 `README.md` 停留在 `0.9.1`/`0.9.6` 且丢失了原本在 `characters-01` 中的双模组（钟离 + 雷电影）总览。
  2. `RaidenMod` 代码已升至 `0.7.1`，但 `Projects/RaidenMod/README.md` 标题仍为 `0.7.0`，未记录 `0.7.1` 新增的宽幅事件背景与多人手势。
- **验证与关闭记录**：已将根 `README.md` 恢复为双模组总览并对齐至 `GeoMod 0.10.8` / `RaidenMod 0.7.1`，同步 `AGENTS.md` 至 `0.10.8` 并挂接 `docs/INDEX.md`，更新 `Projects/RaidenMod/README.md` 至 `0.7.1`。

### DEF-002
- **级别 / 状态**：`P1` / `Fixed (Pending Verify)`（2026-12-18）
- **位置**：`build.ps1`（L1-L29）、`Projects/GeoMod/extract.ps1`（L1-L4）
- **现象**：
  1. `build.ps1` 在合并 `dd34421` 后丢失了 `if(Test-Path "$PSScriptRoot/Tools/dotnet/dotnet.exe")` 判断，无条件执行 `$env:DOTNET_ROOT="$PSScriptRoot\Tools\dotnet"`，在无本地 `Tools/dotnet` 的开发机上可能干扰全局 `dotnet` 解析。
  2. `build.ps1` 无条件调用 `./extract.ps1`，而 `extract.ps1` 强依赖未入库的 `素材/语音/*全语音*.mp3` 与 `ffmpeg`，导致新克隆仓库的开发者直接运行 `./build.ps1` 必失败。
- **修复与待验**：已恢复 `Tools/dotnet` 存在性判断，并为 `build.ps1` 新增 `-SkipAudio` 与 `-RitsuDir` 参数。本机已通过 PowerShell 语法解析校验；待在含 `.NET 9 SDK` 与游戏目录的活机上完整实测 `./build.ps1 -SkipAudio`。

### DEF-003
- **级别 / 状态**：`P2` / `Fixed (Pending Verify)`（2026-12-18）
- **位置**：`Projects/GeoMod/StoryArt.cs`（L10-L32）、`Projects/RaidenMod/StoryArt.cs`（L10-L32）
- **现象**：
  1. `Fit()` 仅校验了 `view.X <= 0 || view.Y <= 0`，未校验 `art.Size.X <= 0 || art.Size.Y <= 0`；若贴图节点尚未完成布局（尺寸为 0），计算 `scale` 会产生 `Infinity`/`NaN`。
  2. `Postfix` 每次执行都会 `__instance.Resized += Fit`，若同一 `NEventLayout` 实例被复用并多次触发 `SetEvent`，会累积多余的回调委托。
- **修复与待验**：两处 `StoryArt.cs` 均已补齐 `size.X <= 0 || size.Y <= 0` 防护，并引入 `ConditionalWeakTable<NEventLayout, Action>` 在重新绑定前解绑旧回调。待在 `.NET 9` + 游戏环境编译并实机验证事件窗口缩放。

### DEF-004
- **级别 / 状态**：`P2` / `Closed`（2026-12-18）
- **位置**：`Projects/GeoMod/GeoMod.csproj`（L11）
- **现象**：`GeoMod.csproj` 仅对 `Smoke.cs;Synergy.cs` 使用了 `Compile Remove`，而 `GoldTest.cs`、`RigTest.cs`、`EventChecks.cs`、`UpgradeTest.cs`、`EnemyPreview.cs`、`EventPreview.cs`、`FoePreview.cs` 依赖文件内 `#if GEO_TEST` 包裹。
- **验证与关闭记录**：已将上述全部 9 个纯测试/预览文件统一纳入 `Condition="'$(GeoTest)'!='True'"` 的 `Compile Remove`，并已在 `.NET SDK 9.0.321` + 真实游戏 DLL 下分别验证 `GeoTest=True` 与 `GeoTest=False` 编译（均 0 警告 0 错误）。2026-12-19 合入 Codex 工作时保留该列表，并追加新测试文件 `TrialTest.cs`（共 10 个）。

### DEF-005
- **级别 / 状态**：`P2` / `Closed`（2026-12-18）
- **位置**：当前工作区 `f:\S2mod\repo` 与本机运行环境
- **现象**：初期工作机缺少 `.NET 9 SDK` 且未定位本地 Steam 游戏/RitsuLib 目录。
- **验证与关闭记录**：已安装 `.NET SDK 9.0.321` 并定位本机 `E:\Steam\steamapps\common\Slay the Spire 2` 与 `RitsuDir`，全部三个 Mod 编译与中转 20 项单测均在本机实测通过；剩余非阻断工具缺口（`pwsh`/`ffmpeg`/`gh`）已如实记录在 [WORKFLOW.md](WORKFLOW.md) §1.2 与 [HANDOFF.md](HANDOFF.md)。

### DEF-006
- **级别 / 状态**：`P3` / `Open`
- **位置**：三模组实机验收面（详见 [PROGRESS.md](PROGRESS.md) §4.2）
- **现象**：多项高交互场景尚未由真人实机验收：GeoMod 的黄金屋自动追加/全角色额外幕/营火试炼与逐阶奖励、蓝鲸实时帧率与多目标特效；RaidenMod 的须臾百梦真实切幕、机械手/风暴实机命中与多人时序；HutaoMod 的完整手打、手动出牌、联机选牌与 0.9.0 长期强度。线上 Release 与自动更新清单也尚未包含本轮新版本/HutaoMod。
- **建议**：安排一轮实机验收清单走查，逐项勾选 [PROGRESS.md](PROGRESS.md) §4.2 并记录实机截图/日志。

---

## 3. 缺陷登记模板

```markdown
### DEF-NNN
- **级别 / 状态**：`P1/P2/P3` / `Open`
- **位置**：`<文件路径与行号>`
- **现象**：
- **复现步骤 / 证据**：
- **建议修复**：
- **验证与关闭记录**：
```
