# 代码与仓库审查记录

> 本文档记录项目的重要代码审查、架构合规检查、文档与版本一致性审计结果。发现的问题统一沉淀至 [DEFECTS.md](DEFECTS.md) 追踪。

---

## 1. 审查维度与标准

每次提交/合入或阶段性审查默认覆盖以下 5 个维度：

1. **架构红线合规**：是否遵守动态阶段索引、`GoldenHouseAct` 独立注册、`ResetStaleMapNodes`、禁止手改生成物与 `GEO_TEST` 隔离（见 [ARCHITECTURE.md](ARCHITECTURE.md) §5）。
2. **代码健壮性**：Harmony 补丁边界、Godot 节点生命周期（空值/已释放/零尺寸）、事件订阅泄漏、异常隔离。
3. **构建与脚本可移植性**：PowerShell 5.1/7 兼容性、硬编码路径、缺失外部工具或素材时的失败提示。
4. **测试与校验覆盖**：`Tests/check.cjs`、`Projects/RaidenMod/check.cjs`、无界面回归与渲染预览的真实日志覆盖情况。
5. **版本与文档一致性**：`.csproj`、`.json`、`README.md`、`AGENTS.md` 与 `docs/` 是否对齐。

---

## 2. 审查记录明细

### `REV-20261219-01` — Codex 当日工作整理入库与三模组登记校验（DSH 整理）

- **审查日期**：2026-12-19
- **审查执行方**：DeepSeek Harness（整理 + 自动化校验）
- **审查范围**：远端 `origin/main` @ `32c1b90`（含 Qoder 的文档/更新器）与 Codex 活项目工作树的合并；`Projects/GeoMod`、`Projects/RaidenMod`、`Projects/HutaoMod`、`Tools/Release/publish.ps1`、`README.md`、`AGENTS.md`、`docs/*`。
- **合并方式**：以远端树 `1e91f926…` 为基线，叠加 Codex 自 `dd34421` 起的 98 个变更路径（排除个人草稿 `新建 文本文档.txt`），并解决 `AGENTS.md`、`Projects/GeoMod/GeoMod.csproj`、`Projects/RaidenMod/README.md` 三处双方都改过的冲突；远端新增的 `GenshinUpdater`、`Tools/UpdaterServer`、`Tools/Release`、`docs/*` 与 `StoryArt.cs`/`build.ps1` 修复全部保留。
- **验证命令与结果**：
  - 本地重建远端树 SHA 与 GitHub `main` 的 tree SHA `1e91f9263d63a1d322d18fb57b7ed56b0e95c47c` 一致，确认合并基线无缺文件。
  - PowerShell AST：`Tools/Release/publish.ps1`、`Projects/HutaoMod/build.ps1` 均 0 语法错误；`.csproj`/`.json` 版本三模组对齐（`0.10.18` / `0.8.7` / `0.9.0`），`content.json`、`rest_site_ui.json`、`package.json` 可解析。
  - `Projects/HutaoMod/build.ps1` 端到端执行成功：`audit.cjs` 输出 `144 PCK files OK | 87 unique 25:19 cards | 80 reward cards`、`88th card token and 3 status icons OK`，Release 构建 0 警告 0 错误，生成 `dist/HutaoMod` 三件套。
  - `Tests/check.cjs`（GeoMod，补齐被忽略的 `obj/` 与 `.pck` 生成输入后）通过全部卡牌/事件/黄金屋/图标/动作图集断言；`Projects/RaidenMod/check.cjs` 退出码 0；`Projects/HutaoMod/audit.cjs` 退出码 0。
  - `publish.ps1 -Mods HutaoMod -SkipBuild -SkipChecks -StagingRoot <staging> -DryRun` 成功生成 manifest：`HutaoMod v0.9.0`、`required=True`、3 个文件、`preserve_if_exists=False`；SHA-256 与产物一致。
  - 合并后的 `GeoMod.csproj` 以 `GeoTest=False` Release 编译 0 警告 0 错误（测试排除列表为 10 个文件，含 `TrialTest.cs`）；全树敏感信息模式扫描 0 命中，最终树不含个人草稿、`*.pck`、`bin/`、`obj/`、`dist/`。
- **结论**：通过（源码合并、脚本登记与静态/构建校验）；未重跑耗时的无界面引擎全量回归与真人实机，沿用 Codex 当日日志并继续登记在 [DEF-006](DEFECTS.md#def-006) / [PROGRESS.md](PROGRESS.md) §4.2。本轮未发 Release、未更新自动更新清单。

### `REV-20261218-02` — 自动更新体系与发版约束高标准文档交叉审查（Qoder Cn CLI `DeepSeek-Flash`）

- **审查日期**：2026-12-18
- **审查执行方**：Qoder Cn CLI（`DeepSeek-Flash` 只读交叉审计）+ Antigravity 逐条修正复核
- **审查范围**：`AGENTS.md`、`README.md`、`docs/INDEX.md`、`docs/ARCHITECTURE.md`、`docs/WORKFLOW.md`、`docs/UPDATER_DESIGN.md`、`docs/HANDOFF.md`，交叉核对全部 3 个 Mod `.csproj`/`.json`、`Tools/Release/publish.ps1` 与 `Tools/UpdaterServer/*`。
- **首轮结论与闭环**：首轮发现 **0 项 P0、6 项 P1、9 项 P2**（版本号、相对链接、20 项服务端单测、零密钥泄露红线均一次通过），**全部 P1 与主要 P2 发现项已于同日逐条修复关闭**：
  - **P1-1（已修）**：补全新增 Mod 在 `Tools/Release/publish.ps1` 中的全部登记点（`$supportedMods`、默认 `$Mods`、`Get-ModProjectDir`、`Get-ModFileNames`、`Get-PreserveFiles`、**`Test-PreserveIfExists`**、`Resolve-ArtifactFiles`、构建 switch 及 `required` 硬编码说明）。
  - **P1-2（已修）**：调整 `publish.ps1` L707 `$uploadList` 使 `assets/*` 先传、`manifest.json` 最后上传；文档同步补齐 `gh` CLI 依赖、`-Channel beta` 自动 `--prerelease` 与 `-SyncUrl`/`-AdminToken` 用法。
  - **P1-3（已修）**：清除 `docs/HANDOFF.md` 旧 `dd34421` / `DEF-001` / 缺 `.NET 9` 残留，并同步关闭 `docs/DEFECTS.md` 中的 `DEF-004` 与 `DEF-005`。
  - **P1-4（已修）**：修正 `README.md` 安装指引，改 `/releases/latest` 为 `/releases`，明确 `schema_version: 2` 平铺文件 `<ModId>__<FileName>` 手动还原方式与 `-SchemaVersion 1` ZIP 区别。
  - **P1-5（已修）**：发版与构建命令显式标注 `-GameDir`/`-RitsuDir`，并注明 `Projects/RaidenMod/build.ps1` 的默认 `F:\` 路径前提。
  - **P1-6（已修）**：更新 `AGENTS.md` §7 同步状态至 `GeoMod 0.10.8` / `RaidenMod 0.7.1` / `GenshinUpdater 0.2.0` / `beta-20261218-02`。
  - **P2-1 ~ P2-8（已修）**：修正 `git` 实测版本、Node 版本口径、脱敏 `HANDOFF.md` 真实 COS 桶名、移除 `UPDATER_DESIGN.md` v2 示例多余 `preserve_files`、补齐 9 个测试隔离文件与 `StoryArt.cs`、统一“多模组”表述并补齐 `README.md` 命令目录上下文。

---

### `REV-20261218-01` — 全仓同步后基线审计（`origin/main` @ `dd34421`）

- **审查日期**：2026-12-18
- **审查范围**：全仓目录结构、Git 历史（`characters-01` → `dd34421`）、`build.ps1`、`Projects/GeoMod`（`0.10.8`）、`Projects/RaidenMod`（`0.7.1`）、`Tests/`、`AGENTS.md`、`README.md`、`Design/`。
- **总体结论**：**有条件通过（主干架构与测试体系成熟，但存在版本/文档漂移与少量脚本/补丁边界隐患，且当前工作机缺少编译/实机环境）**。

#### 亮点确认
- **数据驱动与自动化校验扎实**：GeoMod 的 `cards.tsv` → `generate.cjs` → `Tests/check.cjs` + `Tests/report.cjs`（174 单卡 + 99 联动 + 28 事件分支）与 RaidenMod 的 `data.json`/`expansion.json` → `check.cjs`（纹理尺寸/透明通道/调整表契约/战斗分支模拟）形成了高可信的防回归护栏。
- **第三方 Mod 兼容设计清晰**：`GoldenHouseAct` 独立注册 + 动态 `Acts` 索引 + `ResetStaleMapNodes` 补丁从根源上隔离了与五条悟 Mod 的冲突。
- **测试入口隔离有效**：`GeoMod` 全部预览与无界面测试文件均由 `Compile Remove` 或 `#if GEO_TEST` 保护，未污染正式发布逻辑。

#### 发现项汇总

| 编号 | 级别 | 涉及位置 | 发现摘要 | 关联缺陷 |
|---|---|---|---|---|
| 1 | P1 | `AGENTS.md`, `README.md`, `Projects/RaidenMod/README.md` | 文档版本号与主干代码漂移（GeoMod `0.10.8` vs `0.10.7`/`0.9.1`，RaidenMod `0.7.1` vs `0.7.0`），且根 `README.md` 丢失 RaidenMod 说明 | [DEF-001](DEFECTS.md#def-001) |
| 2 | P1 | `build.ps1` L3-L4, `Projects/GeoMod/extract.ps1` L3-L4 | 根 `build.ps1` 丢失 `Tools/dotnet` 存在性判断；`extract.ps1` 强依赖未入库的中文路径语音源 | [DEF-002](DEFECTS.md#def-002) |
| 3 | P2 | `Projects/GeoMod/StoryArt.cs` L17-L24, `Projects/RaidenMod/StoryArt.cs` L17-L24 | `Fit()` 未防御 `art.Size.X <= 0 || art.Size.Y <= 0` 除零风险；多次 `SetEvent` 时 `Resized += Fit` 可能重复订阅 | [DEF-003](DEFECTS.md#def-003) |
| 4 | P2 | `Projects/GeoMod/GeoMod.csproj` L11 | 测试文件隔离策略混用（`Compile Remove` 仅列 2 个文件，其余依赖 `#if GEO_TEST`），新增测试文件易遗漏 | [DEF-004](DEFECTS.md#def-004) |
| 5 | P2 | 本地工作区 `f:\S2mod\repo` | 与 `AGENTS.md` 活机路径分离，且缺少 `.NET 9 SDK`、`pwsh`、`ffmpeg`、游戏/RitsuLib 程序集 | [DEF-005](DEFECTS.md#def-005) |
| 6 | P3 | 双模组实机验收面 | 多人联机、火堆、完整手打通关与最新 `0.10.8`/`0.7.1` 视觉仍待实机确认 | [DEF-006](DEFECTS.md#def-006) |

---

## 3. 后续审查记录模板

```markdown
### `REV-YYYYMMDD-NN` — <审查主题>（`<commit>`）

- **审查日期**：YYYY-MM-DD
- **审查人 / AI**：
- **审查范围**：
- **验证命令与结果**：
- **结论**：通过 / 有条件通过 / 驳回
- **发现项**：（列出并关联 `DEF-xxx`）
```
