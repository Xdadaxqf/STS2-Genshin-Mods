# 快速交接与工作状态同步看板

> **给下一位接手者 / 新 AI 会话**：读完本页（约 3 分钟）即可掌握当前仓库真实状态、版本基线、环境边界与下一步优先级。需要深入了解请从 [INDEX.md](INDEX.md) 跳转。

---

## 1. 当前状态快照（2026-12-18）

| 字段 | 当前值 |
|---|---|
| **本地工作区** | `f:\S2mod\repo` |
| **远端仓库** | `https://github.com/Xdadaxqf/STS2-Genshin-Mods.git`（`origin`） |
| **当前分支与基线** | `main` 跟踪并已同步至 `origin/main`（包含文档体系 + `DEF-001`~`DEF-004` 修复加固） |
| **GeoMod（钟离）版本** | `0.10.8`（`GeoMod.csproj`、`GeoMod.json`、`README.md`、`AGENTS.md` 已全部对齐） |
| **RaidenMod（雷电影）版本** | `0.7.1`（`RaidenMod.csproj`、`RaidenMod.json`、`Projects/RaidenMod/README.md`、`README.md` 已全部对齐） |
| **GenshinUpdater（更新器）版本** | `0.2.0`（`schema_version: 2` 文件级增量 + 腾讯云 COS 私有桶 5 分钟动态预签名，已实测通过） |
| **当前线上 Beta Release** | `beta-20261218-02`（`https://sts2.zcsb.ltd/health` `cos_enabled: true`，COS 实测 73.9~89.2 Mbps） |
| **本机工具状态** | ✅ `git 2.52.0.windows.1`、`node v24.21.0`、`.NET 9.0.321`、PS 5.1、Steam 游戏（`E:\Steam\steamapps\common\Slay the Spire 2`）与 `RitsuDir` 均已就绪 ｜ ❌ 缺 `pwsh`、`ffmpeg`、`gh` |
| **工作区状态** | 干净，与 `origin/main` 同步 |

---

## 2. 交接必读 5 分钟清单

1. **确认真相来源**：`f:\S2mod\repo` 已同步至 GitHub 最新 `origin/main`（见 [INDEX.md](INDEX.md) 顶部基线）；若你同时在活机 `F:\GPT\STS2-Modding` 工作，开始改动前务必先比对两端文件时间戳与提交记录，避免相互覆盖。
2. **先看红线再动手**：改动 GeoMod 黄金屋、地图、卡牌、构建脚本或**新增 Mod 包**前，必读 [ARCHITECTURE.md](ARCHITECTURE.md) §5（含新增 Mod 必须同步登记 `Tools/Release/publish.ps1` 的全部点位）。
3. **版本对齐基准**：`DEF-001` 漂移已关闭，后续改动任何模组版本时仍须以 `.csproj` / `.json`（以及 `GenshinUpdater/Main.cs`）与本看板保持四处对齐。
4. **明确本机能力边界**：当前机器已具备 `.NET 9.0.321` + Steam 游戏/RitsuLib 编译、Node 校验与中转单测能力；仅缺 `pwsh`、`ffmpeg`、`gh` CLI 与 GeoMod 原始语音源。

---

## 3. 当前活跃待办（按优先级）

| 优先级 | 任务 | 关联文档/缺陷 | 建议执行环境 |
|---|---|---|---|
| **P1** | 完成 `DEF-002`/`DEF-003` 的实机收尾验证（`build.ps1 -SkipAudio` 全流程与 `StoryArt.cs` 多分辨率事件窗口缩放；`GeoTest=True/False` 及双模组 `.NET 9` 编译已通过） | [DEF-002](DEFECTS.md#def-002) ~ [DEF-004](DEFECTS.md#def-004) | 本机或活机实机 |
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

### 2026-12-18（续 3）— 升级腾讯云 COS 私有桶 + 文件级增量更新（`beta-20261218-02`）与文档体系同步
- **完成项**：
  - 在广州地域（与 `lighthouse` 同地域）创建腾讯云 COS 私有读写桶 `sts2-mods-<APPID>` 与单桶最小权限 CAM 子账号，密钥仅保存在 `lighthouse:/etc/sts2-updater/env`（权限 `600`），启用广州内网免费上传（`COS_INTERNAL_UPLOAD=true`）。
  - 通过 Qoder Cn CLI（`DeepSeek-Flash`）完成客户端 `GenshinUpdater 0.2.0` 与服务端 `Tools/UpdaterServer`（`cos.js`、`sync.js`、`server.js`）、`Tools/Release/publish.ps1` 的 `schema_version: 2` 文件级增量与 COS 5 分钟动态预签名升级；20/20 项服务端单测与 `.NET 9` 编译 0 警告全过。
  - 发布并同步 `beta-20261218-02`，实测 COS 下载速度达 `73.9 ~ 89.2 Mbps`（较 5M 轻量机提速约 20 倍），并修复了联调中发现的 `path` / `file_name` 字段兼容问题（`1d81626`），端到端实测通过。
  - 同步更新 `AGENTS.md`、`README.md`、`docs/UPDATER_DESIGN.md`、`docs/ARCHITECTURE.md`、`docs/WORKFLOW.md`、`docs/HANDOFF.md`、`docs/INDEX.md`、`docs/DEFECTS.md` 与 `docs/REVIEWS.md`，通过 Qoder Cn CLI（`DeepSeek-Flash`）高标准交叉审查（`REV-20261218-02`）并逐条关闭全部 P1/P2 发现项。

### 2026-12-18（续 2）— 自动更新体系落地与 `lighthouse` 中转上线
- **完成项**：
  - 本机补齐 `.NET SDK 9.0.321`，定位 Steam 游戏目录（`E:\Steam\steamapps\common\Slay the Spire 2`）与 `RitsuLib`（`E:\Steam\steamapps\workshop\content\2868840\3747602295`）。
  - 编写设计文档 `docs/UPDATER_DESIGN.md`，并通过 Qoder Cn CLI（`DeepSeek-Flash`）并行实现：
    - 客户端强制更新门禁 Mod `Projects/GenshinUpdater/`（修复 `Godot.HttpClient`/`Godot.FileAccess` 命名冲突后，真机 `.NET 9` 编译 0 警告 0 错误）；
    - `lighthouse` 零依赖 Node.js 22 中转同步服务 `Tools/UpdaterServer/`（9 项自动化单测全过）；
    - 一键发版脚本 `Tools/Release/publish.ps1`（PS 5.1 AST 0 语法错误）。
  - 顺带完成 `GeoMod`（`GeoTest=False/True`）与 `RaidenMod` 的真机 `.NET 9` 编译验证（全部 0 警告 0 错误）。
  - 已将 `Tools/UpdaterServer/` 部署至 `lighthouse:/opt/sts2-updater`，`sts2-updater.service` 运行中（`active`），Caddy 已添加 `sts2.zcsb.ltd` 反代并校验重载。
- **下一步**：添加 `sts2.zcsb.ltd` DNS A 记录；提交推送新代码；打首个 Beta Release 并在本机 Steam 游戏完成端到端自动更新实测。

### 2026-12-18（续）— 关键问题修复与加固（`DEF-001` ~ `DEF-004`）
- **完成项**：
  - `docs/` 文档体系（`1ea2597`）与关键问题加固（`7e395b8`）均已推送至 `origin/main`。
  - 修复并关闭 `DEF-001`：根 `README.md`、`AGENTS.md`、`Projects/RaidenMod/README.md` 全部对齐至 `GeoMod 0.10.8` / `RaidenMod 0.7.1`。
  - 修复 `DEF-002`：`build.ps1` 恢复 `Tools/dotnet` 存在性检查并新增 `-SkipAudio` 与 `-RitsuDir` 参数。
  - 修复 `DEF-003`：双模组 `StoryArt.cs` 补齐 `size <= 0` 防护与 `ConditionalWeakTable` 防重复订阅。
  - 修复 `DEF-004`：`GeoMod.csproj` 统一将全部 9 个测试/预览文件纳入 `GeoTest != True` 排除列表。
- **下一步**：在活机（`.NET 9` + 游戏目录）完成编译与实机验证后关闭 `DEF-002` ~ `DEF-004`。

### 2026-12-18 — 仓库同步、全仓审计与文档体系初始化
- **基线**：`origin/main` @ `dd34421`（从原 `characters-01` 解压目录初始化 Git 并同步至远端最新）。
- **完成项**：
  - 验证本地解压目录相对 `characters-01`（`a9d064a`）无实质本地改动，安全同步至 `origin/main`（`dd34421`）。
  - 通读 `Projects/GeoMod`、`Projects/RaidenMod`、`Tests/`、`Design/`、`AGENTS.md`、`README.md` 与 `build.ps1`。
  - 建立 `docs/` 完整文档体系（`INDEX.md`、`ARCHITECTURE.md`、`PROGRESS.md`、`WORKFLOW.md`、`REVIEWS.md`、`DEFECTS.md`、`HANDOFF.md`、`ONBOARDING.md`），并完成首轮基线审查（`REV-20261218-01`），登记 `DEF-001` ~ `DEF-006`。
- **遗留与下一步**：
  - 原有 `README.md` 与 `AGENTS.md` 暂保持原样未覆盖，避免与活机冲突；确认后可按 `DEF-001` 统一同步。
  - 若需在本机编译与跑测试，请先安装 `.NET 9 SDK` 并配置 `GameDir`/`RitsuDir`。
