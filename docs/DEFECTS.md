# 缺陷与风险记录

> 本文档统一登记项目中发现的代码缺陷、脚本/构建问题、文档漂移与实机验收风险。
>
> **分级标准**：`P0` 阻断运行/崩溃或数据损坏 · `P1` 影响构建/发布或导致严重误导 · `P2` 边界隐患/可维护性缺陷 · `P3` 待验证风险或体验优化。  
> **状态流转**：`Open` → `In Progress` → `Fixed (Pending Verify)` → `Closed` / `Won't Fix`。

---

## 1. 开放缺陷总表

| ID | 级别 | 范围 | 标题 | 状态 | 发现日期 |
|---|---|---|---|---|---|
| [DEF-001](#def-001) | P1 | 文档 / 发布 | 双模组版本号与根目录文档存在多处漂移 | Open | 2026-12-18 |
| [DEF-002](#def-002) | P1 | GeoMod 构建 | `build.ps1` 无条件覆写 `DOTNET_ROOT` 且 `extract.ps1` 强依赖外部语音源 | Open | 2026-12-18 |
| [DEF-003](#def-003) | P2 | GeoMod & RaidenMod UI | `StoryArt.cs` 缺少 `art.Size` 零值保护且 `Resized` 事件可能重复绑定 | Open | 2026-12-18 |
| [DEF-004](#def-004) | P2 | GeoMod 工程配置 | 测试文件在 `GeoMod.csproj` 与 `#if GEO_TEST` 间的隔离方式不统一 | Open | 2026-12-18 |
| [DEF-005](#def-005) | P2 | 开发环境 | 当前工作机 `f:\S2mod\repo` 缺少 `.NET 9 SDK` 与游戏依赖，无法本地完整编译回归 | Open | 2026-12-18 |
| [DEF-006](#def-006) | P3 | 双模组质量保障 | 联机、完整手打流程与 `0.10.8`/`0.7.1` 新视觉尚未完成真人实机验收 | Open | 2026-12-18 |

---

## 2. 缺陷详情

### DEF-001
- **级别 / 状态**：`P1` / `Open`
- **位置**：
  - `README.md`（全篇）
  - `AGENTS.md`（L10, L25, L169, L171）
  - `Projects/GeoMod/GeoMod.csproj`（L4）与 `Projects/GeoMod/GeoMod.json`（L6）
  - `Projects/RaidenMod/README.md`（L1, L10）与 `Projects/RaidenMod/RaidenMod.csproj`（L4）
- **现象**：
  1. `GeoMod` 代码已升至 `0.10.8`，但 `AGENTS.md` 仍写 `0.10.7`，根目录 `README.md` 停留在 `0.9.1`/`0.9.6` 且丢失了原本在 `characters-01` 中的双模组（钟离 + 雷电影）总览。
  2. `RaidenMod` 代码已升至 `0.7.1`，但 `Projects/RaidenMod/README.md` 标题仍为 `0.7.0`，未记录 `0.7.1` 新增的宽幅事件背景与多人手势。
- **影响**：外部协作者或新 AI 容易误判当前版本与仓库职责。
- **建议修复**：确认活机（`F:\GPT\STS2-Modding`）与 GitHub 主干的同步策略后，统一更新根 `README.md`、`AGENTS.md` 与 `Projects/RaidenMod/README.md`。

### DEF-002
- **级别 / 状态**：`P1` / `Open`
- **位置**：`build.ps1`（L3-L4, L8）、`Projects/GeoMod/extract.ps1`（L1-L4）
- **现象**：
  1. `build.ps1` 在合并 `dd34421` 后丢失了 `if(Test-Path "$PSScriptRoot/Tools/dotnet/dotnet.exe")` 判断，无条件执行 `$env:DOTNET_ROOT="$PSScriptRoot\Tools\dotnet"`，在无本地 `Tools/dotnet` 的开发机上可能干扰全局 `dotnet` 解析。
  2. `build.ps1` 无条件调用 `./extract.ps1`，而 `extract.ps1` 强依赖未入库的 `素材/语音/*全语音*.mp3` 与 `ffmpeg`，导致新克隆仓库的开发者直接运行 `./build.ps1` 必失败。
- **建议修复**：恢复 `Tools/dotnet` 存在性判断；在 `build.ps1` 增加 `-SkipAudio` 或检测 `obj/*.mp3` 已存在时跳过语音切片的选项，并给出清晰提示。

### DEF-003
- **级别 / 状态**：`P2` / `Open`
- **位置**：`Projects/GeoMod/StoryArt.cs`（L13-L24）、`Projects/RaidenMod/StoryArt.cs`（L13-L24）
- **现象**：
  1. `Fit()` 仅校验了 `view.X <= 0 || view.Y <= 0`，未校验 `art.Size.X <= 0 || art.Size.Y <= 0`；若贴图节点尚未完成布局（尺寸为 0），计算 `scale` 会产生 `Infinity`/`NaN`。
  2. `Postfix` 每次执行都会 `__instance.Resized += Fit`，若同一 `NEventLayout` 实例被复用并多次触发 `SetEvent`，会累积多余的回调委托。
- **建议修复**：增加 `if (size.X <= 0 || size.Y <= 0) return;` 保护，并使用 `Callable` / 状态标记或解绑旧回调防止重复订阅。

### DEF-004
- **级别 / 状态**：`P2` / `Open`
- **位置**：`Projects/GeoMod/GeoMod.csproj`（L11）
- **现象**：`GeoMod.csproj` 仅对 `Smoke.cs;Synergy.cs` 使用了 `Compile Remove`，而 `GoldTest.cs`、`RigTest.cs`、`EventChecks.cs`、`UpgradeTest.cs`、`EnemyPreview.cs`、`EventPreview.cs`、`FoePreview.cs` 依赖文件内 `#if GEO_TEST` 包裹。
- **影响**：目前全部测试文件均有保护，无正式包泄漏，但两种机制混用容易让后续新增测试文件遗漏 `#if GEO_TEST`。
- **建议修复**：在 `GeoMod.csproj` 中将所有测试/预览文件统一纳入 `Condition="'$(GeoTest)'!='True'"` 的 `Compile Remove`，或统一目录（如 `Tests/` 子目录）并保持 `#if GEO_TEST` 双重保险。

### DEF-005
- **级别 / 状态**：`P2` / `Open`
- **位置**：当前工作区 `f:\S2mod\repo` 与本机运行环境
- **现象**：本机缺少 `.NET 9 SDK`（仅 `8.0.425`）、`pwsh`、`ffmpeg` 及《杀戮尖塔 2》/ `STS2-RitsuLib` 目录，且与 `AGENTS.md` 所指活机路径 `F:\GPT\STS2-Modding` 不同。
- **影响**：本机无法直接执行 `dotnet build`、完整 `GeoMod` PCK 重打包及无界面实机回归。
- **缓解措施**：明确记录在 [HANDOFF.md](HANDOFF.md) 与 [WORKFLOW.md](WORKFLOW.md)；需编译或跑回归时在活机执行，或在本机补装 `.NET 9 SDK` 并配置 `-p:GameDir=... -p:RitsuDir=...`。

### DEF-006
- **级别 / 状态**：`P3` / `Open`
- **位置**：双模组实机验收面（详见 [PROGRESS.md](PROGRESS.md) §4.2）
- **现象**：多项高交互场景（多人联机与火堆、新宿→黄金屋完整手打、三阶段蓝鲸实时帧率、多目标敌人特效节拍、0.10.8/0.7.1 宽幅事件与手势、RaidenMod 完整对局与读档）尚未由真人实机验收。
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
