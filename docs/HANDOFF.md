# 快速交接与工作状态同步看板

> **给下一位接手者 / 新 AI 会话**：读完本页（约 3 分钟）即可掌握当前仓库真实状态、版本基线、环境边界与下一步优先级。需要深入了解请从 [INDEX.md](INDEX.md) 跳转。

---

## 1. 当前状态快照（2026-12-18）

| 字段 | 当前值 |
|---|---|
| **本地工作区** | `f:\S2mod\repo` |
| **远端仓库** | `https://github.com/Xdadaxqf/STS2-Genshin-Mods.git`（`origin`） |
| **当前分支与基线** | `main` 领先 `origin/main`（`dd34421`）2 个本地提交（文档体系 + 关键问题加固），待配置 GitHub 推送凭据后 `git push` |
| **GeoMod（钟离）版本** | `0.10.8`（`GeoMod.csproj`、`GeoMod.json`、`README.md`、`AGENTS.md` 已全部对齐） |
| **RaidenMod（雷电影）版本** | `0.7.1`（`RaidenMod.csproj`、`RaidenMod.json`、`Projects/RaidenMod/README.md`、`README.md` 已全部对齐） |
| **本机工具状态** | ✅ `git 2.56.1`、`node v24.21.0`、PS 5.1 ｜ ❌ 缺 `.NET 9 SDK`（仅 8.0.425）、`pwsh`、`ffmpeg`、游戏/RitsuLib 目录、GitHub 推送凭据 |
| **工作区状态** | 所有改动已规范提交至本地 `main` |

---

## 2. 交接必读 5 分钟清单

1. **确认真相来源**：`f:\S2mod\repo` 已同步至 GitHub 最新 `origin/main`（`dd34421`）；若你同时在活机 `F:\GPT\STS2-Modding` 工作，开始改动前务必先比对两端文件时间戳与提交记录，避免相互覆盖。
2. **先看红线再动手**：改动 GeoMod 黄金屋、地图、卡牌或构建脚本前，必读 [ARCHITECTURE.md](ARCHITECTURE.md) §5（动态阶段索引、`GoldenHouseAct`、`ResetStaleMapNodes`、禁止手改生成物）。
3. **不要误信旧文档版本号**：根 `README.md` 与 `AGENTS.md` 存在版本漂移（详见 [DEFECTS.md](DEFECTS.md#def-001)），一切以 `.csproj` / `.json` 与本看板为准。
4. **明确本机能力边界**：在 `f:\S2mod\repo` 当前机器上不能直接跑 `dotnet build`（缺 `.NET 9 SDK` 与游戏 DLL）；不要在未跑构建与 `check.cjs` / 无界面回归的情况下宣称代码修复“已验证”。

---

## 3. 当前活跃待办（按优先级）

| 优先级 | 任务 | 关联文档/缺陷 | 建议执行环境 |
|---|---|---|---|
| **P1** | 配置 GitHub 推送凭据（或切换 `origin` 为自己的仓库）并执行 `git push -u origin main` | 本看板 | 本机即可 |
| **P1** | 在含 `.NET 9 SDK` 与游戏依赖的活机上验证 `DEF-002`/`DEF-003`/`DEF-004` 修复（`GeoTest=True/False` 编译、`build.ps1 -SkipAudio` 与事件缩放） | [DEF-002](DEFECTS.md#def-002) ~ [DEF-004](DEFECTS.md#def-004) | 活机编译测试 |
| **P3** | 安排实机验收走查（新宿→黄金屋完整手打、三阶段蓝鲸、0.10.8/0.7.1 宽幅事件与手势、联机火堆） | [DEF-006](DEFECTS.md#def-006) / [PROGRESS.md](PROGRESS.md) | 活机实机 |

---

## 4. 交接前自检表

每次结束会话或切换负责人前，确认完成以下 4 项：

- [ ] `git status -sb` 清晰，无临时日志、`*.pck`、`*.dll`、`obj/` 等构建产物混入待提交区。
- [ ] 本次改动涉及的版本号、测试结果与未验证项已同步至 [PROGRESS.md](PROGRESS.md)。
- [ ] 新发现的问题或已关闭的缺陷已更新至 [DEFECTS.md](DEFECTS.md)。
- [ ] 在下方“交接日志”追加一条带日期、Commit、改动摘要与下一步的记录。

---

## 5. 交接日志（Handover Log）

### 2026-12-18（续）— 关键问题修复与加固（`DEF-001` ~ `DEF-004`）
- **完成项**：
  - `docs/` 文档体系已提交（`1ea2597`）；因本机缺少 `Xdadaxqf/STS2-Genshin-Mods` 推送凭据，推送留待用户认证后执行。
  - 修复并关闭 `DEF-001`：根 `README.md`、`AGENTS.md`、`Projects/RaidenMod/README.md` 全部对齐至 `GeoMod 0.10.8` / `RaidenMod 0.7.1`。
  - 修复 `DEF-002`：`build.ps1` 恢复 `Tools/dotnet` 存在性检查并新增 `-SkipAudio` 与 `-RitsuDir` 参数。
  - 修复 `DEF-003`：双模组 `StoryArt.cs` 补齐 `size <= 0` 防护与 `ConditionalWeakTable` 防重复订阅。
  - 修复 `DEF-004`：`GeoMod.csproj` 统一将全部 9 个测试/预览文件纳入 `GeoTest != True` 排除列表。
- **下一步**：执行 `git push -u origin main`，并在活机（`.NET 9` + 游戏目录）完成编译与实机验证后关闭 `DEF-002` ~ `DEF-004`。

### 2026-12-18 — 仓库同步、全仓审计与文档体系初始化
- **基线**：`origin/main` @ `dd34421`（从原 `characters-01` 解压目录初始化 Git 并同步至远端最新）。
- **完成项**：
  - 验证本地解压目录相对 `characters-01`（`a9d064a`）无实质本地改动，安全同步至 `origin/main`（`dd34421`）。
  - 通读 `Projects/GeoMod`、`Projects/RaidenMod`、`Tests/`、`Design/`、`AGENTS.md`、`README.md` 与 `build.ps1`。
  - 建立 `docs/` 完整文档体系（`INDEX.md`、`ARCHITECTURE.md`、`PROGRESS.md`、`WORKFLOW.md`、`REVIEWS.md`、`DEFECTS.md`、`HANDOFF.md`、`ONBOARDING.md`），并完成首轮基线审查（`REV-20261218-01`），登记 `DEF-001` ~ `DEF-006`。
- **遗留与下一步**：
  - 原有 `README.md` 与 `AGENTS.md` 暂保持原样未覆盖，避免与活机冲突；确认后可按 `DEF-001` 统一同步。
  - 若需在本机编译与跑测试，请先安装 `.NET 9 SDK` 并配置 `GameDir`/`RitsuDir`。
