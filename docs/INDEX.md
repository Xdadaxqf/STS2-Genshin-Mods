# 项目文档总索引（STS2-Genshin-Mods）

> 本文件是整个项目文档体系的**唯一阅读入口**。无论你是新接手的开发者、协助排查问题的协作者，还是新的 AI 会话，请先从这里按场景进入对应文档。
>
> **基线同步时间**：2026-12-19（Codex 当日工作整理入库）  
> **仓库基线**：`origin/main`（GeoMod `0.10.18` / RaidenMod `0.8.7` / HutaoMod `0.9.0` / GenshinUpdater `0.2.0`；线上 Release 仍为 `beta-20261218-02`，本次未发版）

---

## 1. 按场景快速导航

| 你当前要做什么 | 推荐阅读顺序 |
|---|---|
| **第一次接手项目 / 新开 AI 会话** | 1. [HANDOFF.md](HANDOFF.md)（当前状态与待办） → 2. [ARCHITECTURE.md](ARCHITECTURE.md)（总体结构与红线） → 3. [ONBOARDING.md](ONBOARDING.md)（改动速查） |
| **准备修改代码、构建、测试或发版** | 1. [WORKFLOW.md](WORKFLOW.md)（完整开发集成流程） → 2. [ONBOARDING.md](ONBOARDING.md)（按改动类型查命令） → 3. [../AGENTS.md](../AGENTS.md)（多 AI 与本地活机部署约定） |
| **了解项目做到了哪一步、哪些还没验** | 1. [PROGRESS.md](PROGRESS.md)（实际进展与未验收清单） → 2. [HANDOFF.md](HANDOFF.md)（活跃优先级） |
| **做代码审查、修 Bug 或排错** | 1. [DEFECTS.md](DEFECTS.md)（已知缺陷与风险） → 2. [REVIEWS.md](REVIEWS.md)（审查记录与检查项） |

---

## 2. 文档体系全量地图

### 2.1 `docs/` 核心文档体系（本目录）

| 文档 | 核心职责 | 更新时机 |
|---|---|---|
| [INDEX.md](INDEX.md) | 文档入口、阅读路径与维护规范 | 新增或重命名文档时 |
| [HANDOFF.md](HANDOFF.md) | **快速交接与工作状态看板**：当前版本、分支状态、环境边界、下一步行动、交接日志 | 每次会话结束、阶段交付或交接前 |
| [ARCHITECTURE.md](ARCHITECTURE.md) | **项目总体结构说明**：多模组（三个角色模组 + 自动更新器）目录树、模块职责、代码/资源生成管线、不可破坏的架构红线 | 目录重构、新增子系统或新增约束时 |
| [PROGRESS.md](PROGRESS.md) | **实际进展记录**：Git 里程碑、GeoMod / RaidenMod / HutaoMod 分版本演进、已验证项与未验收项 | 每次版本迭代、合入主干或完成验收时 |
| [WORKFLOW.md](WORKFLOW.md) | **开发集成流程**：环境依赖、生成/校验/测试/正式构建、部署打包与 Git 同步规范 | 构建脚本、测试入口或发布流程变更时 |
| [ONBOARDING.md](ONBOARDING.md) | **快速接手开发指南**：按改动类型查源文件与命令、常见踩坑与排查速查 | 新增常见排错经验或修改工作流时 |
| [REVIEWS.md](REVIEWS.md) | **审查记录**：审查维度、历史审查结论、问题追踪与审查模板 | 每次代码审查、版本合入或专项审计时 |
| [DEFECTS.md](DEFECTS.md) | **缺陷与风险记录**：分级标准、当前开放缺陷/漂移/环境缺口清单与关闭记录 | 发现新 Bug、文档漂移或修复关闭时 |
| [UPDATER_DESIGN.md](UPDATER_DESIGN.md) | **自动更新系统架构设计**：`GenshinUpdater` 强制门禁 Mod、`lighthouse` 中转缓存服务与发版协议 | 更新协议、服务端或发版流程变更时 |

### 2.2 仓库原有专项文档（引用与说明）

| 文件 | 内容说明 | 当前状态备注 |
|---|---|---|
| [../AGENTS.md](../AGENTS.md) | 活机 `F:\GPT\STS2-Modding` 下的多 AI 协作说明、实机命令与三模组约束 | 已对齐至 GeoMod `0.10.18` / RaidenMod `0.8.7` / HutaoMod `0.9.0` 并链接本索引 |
| [../README.md](../README.md) | 仓库根目录总览（GeoMod / RaidenMod / HutaoMod / GenshinUpdater 入口、安装与开发概览） | 已对齐至 GeoMod `0.10.18` / RaidenMod `0.8.7` / HutaoMod `0.9.0` / GenshinUpdater `0.2.0` |
| [../Projects/RaidenMod/README.md](../Projects/RaidenMod/README.md) | 雷电影模组安装、机制与版本变更说明 | 已对齐至 `0.8.7`（含须臾百梦与 0.7.1 事件插画/手势记录） |
| [../Projects/HutaoMod/README.md](../Projects/HutaoMod/README.md) | 胡桃模组安装、半血/蝶隐/血梅香机制与构建说明 | 已对齐至 `0.9.0`；`Hutao-review.html`、`verification.txt`、`DEVNOTES-0.8.1.txt` 为设计与验证资料 |
| [../Design/Balance.md](../Design/Balance.md) | 岩庭（钟离）数值核对与竞品模组抽样参考 | 参考基线文档 |
| [../Design/联动测试.md](../Design/联动测试.md) | 钟离单人结算、组合数值判断与 `sweep.csv` 复核口径 | 历史测试口径说明 |
| [../Projects/RaidenMod/升级调整.md](../Projects/RaidenMod/升级调整.md) | 雷电影 0.6.3 资源升级调整表（受 `check.cjs` 校验） | 数据契约文档，改动需同步校验 |
| [../Projects/RaidenMod/白卡调整.md](../Projects/RaidenMod/白卡调整.md) | 雷电影 0.6.2 白卡调整表（受 `check.cjs` 校验） | 数据契约文档，改动需同步校验 |
| [../Projects/RaidenMod/调整一览.md](../Projects/RaidenMod/调整一览.md) | 雷电影 0.6.1 蓝/金卡调整总表（受 `check.cjs` 校验） | 数据契约文档，改动需同步校验 |

---

## 3. 文档维护约定

1. **事实优先于记忆**：任何版本号、测试结论与路径必须以仓库当前源码和真实日志为准；未实机验证的功能必须明确标注在 [PROGRESS.md](PROGRESS.md) 的“未验收”清单中。
2. **联动更新原则**：
   - 改动版本号 → 同步检查 `.csproj`、`.json`、`PROGRESS.md`、`HANDOFF.md`。
   - 新增或修复缺陷 → 更新 [DEFECTS.md](DEFECTS.md) 状态并记录验证证据。
   - 完成一轮开发或切换协作者 → 更新 [HANDOFF.md](HANDOFF.md) 的“当前状态快照”与“交接日志”。
3. **禁止直接修改生成物**：`Catalog.g.cs`、`Projects/GeoMod/Localization/*.json`、`Projects/RaidenMod/Catalog.cs` 均由脚本生成，文档中修改指引一律指向源文件。
