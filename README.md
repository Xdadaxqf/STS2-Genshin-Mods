# 杀戮尖塔 2 · 钟离 / 雷电影 / 胡桃（STS2-Genshin-Mods）

> **文档入口**：项目总体结构、实际进展、开发集成流程、审查/缺陷记录与快速交接看板请先阅读 [docs/INDEX.md](docs/INDEX.md)。  
> **多 AI 与本地活机部署说明**：参见 [AGENTS.md](AGENTS.md)。

本仓库包含三个《杀戮尖塔 2》（v0.115.0+）非官方角色模组（均依赖 `STS2-RitsuLib`，实测 `0.6.23`，构建引用 `0.114.0` ABI 兼容层），以及一个零第三方依赖的联机强制自动更新模组（`GenshinUpdater`）。

| 模组 | 目录 | 当前源码版本 | 核心职责 / 玩法 |
|---|---|---|---|
| **磐契 · 钟离（GeoMod）** | [Projects/GeoMod](Projects/GeoMod) | `0.10.18` | 岩脊共鸣、玉璋护盾、岩能与天星、枪势、契约、独立第四幕“黄金屋”、全角色营火“试炼之契”与额外幕 |
| **一心净土 · 雷电影（RaidenMod）** | [Projects/RaidenMod](Projects/RaidenMod) | `0.8.7` | 积攒愿力释放无想的一刀、雷眼追击、一心净土寄存、反制、独立插画，以及“须臾百梦”短幕与三阶段机械手 Boss |
| **往生堂 · 胡桃（HutaoMod）** | [Projects/HutaoMod](Projects/HutaoMod) | `0.9.0` | 血梅香叠层与回合末引爆、彼岸/濒危半血机制、控血治疗、蝶舞与蝶隐 |
| **原神模组自动更新器（GenshinUpdater）** | [Projects/GenshinUpdater](Projects/GenshinUpdater) | `0.2.0` | 联机版本强一致门禁：启动时全屏校验文件级 SHA-256，经腾讯云 COS 预签名高速增量同步（零 `RitsuLib` 依赖） |

> **源码与线上发布说明（2026-12-19 整理）**：本仓库 `main` 已合入 Codex 当日工作，源码版本为 GeoMod `0.10.18`、RaidenMod `0.8.7`、HutaoMod `0.9.0`、GenshinUpdater `0.2.0`。线上 Release / 自动更新通道仍是较早的 `beta-20261218-02`，**本次只同步源码，未发版**；可安装包及自动更新清单请以 [Releases](https://github.com/Xdadaxqf/STS2-Genshin-Mods/releases) 的实际内容为准。GitHub 自动生成的 Source code 仅用于开发。

---

## 安装与运行

1. **推荐（自动更新联机模式）**：退出游戏并备份存档，确认游戏版本 `>= 0.115.0` 且已安装 `STS2-RitsuLib`。从最新 Release 下载 `GenshinUpdater__*` 文件（去掉 `GenshinUpdater__` 前缀，或直接放入获取到的 `GenshinUpdater/` 文件夹）至游戏目录 `mods/GenshinUpdater/`（包含 `GenshinUpdater.dll`、`GenshinUpdater.json`、`updater.json`），启动游戏即可自动高速拉取并同步清单中的必需模组至一致版本。**HutaoMod 0.9.0 与本次源码更新尚未进入线上清单。**
2. **手动安装模式**：
   - **`schema_version: 2`（当前默认发版格式）**：从 [Releases](https://github.com/Xdadaxqf/STS2-Genshin-Mods/releases) 下载对应 Mod 的平铺资产（如 `GeoMod__GeoMod.dll`、`GeoMod__GeoMod.json`、`GeoMod__GeoMod.pck`、`GeoMod__effects.json`），去掉 `<ModId>__` 前缀后放入 `mods/<ModId>/`（升级钟离时保留已有本地 `effects.json`）。
   - **传统 ZIP 格式**：仅当发版时显式使用 `publish.ps1 -SchemaVersion 1` 或历史版本（如 `characters-01`）时提供 `<ModId>-<Version>.zip`，解压放入 `mods/` 即可。Codex 当日本地验证包位于 `F:\GPT\STS2-Modding\Output\GeoMod-0.10.18.zip`、`RaidenMod-0.8.7.zip` 与 `C:\Users\admin\Documents\Codex\2026-12-18\new-chat-15\outputs\HutaoMod-0.9.0.zip`（未上传 Release）。
3. 确认路径形如 `mods/GeoMod/GeoMod.json`、`mods/RaidenMod/RaidenMod.json` 或 `mods/HutaoMod/HutaoMod.json`，同级包含对应的 `.dll` 与 `.pck`。启动游戏并在模组列表启用后新开存档测试；请勿在游玩对应角色的存档中途停用模组。
4. 联机请保持所有玩家的模组与版本一致（建议全体联机成员统一安装 `GenshinUpdater`）。

---

## 角色简介

### 磐契 · 钟离（GeoMod `0.10.18`）
- 初始 120 生命、4 能量、150 金币、基础抽牌 7 张，每回合生成一张地心（升岩 / 守玉，带消耗与虚无）；岩能上限 20，满 20 生成天星（全体伤害、石化、共鸣）。
- 包含 93 张牌（86 常规 + 1 先古 + 6 特殊）、19 件遗物（含帝君之心）、8 瓶药水、4 场岩庭路遇事件，以及独立注册的第四幕“黄金屋”（`GoldenHouseAct`，兼容五条悟 `ShinjukuAct` 与 A10 双首领切幕）。
- 0.10.9 起黄金屋不再要求赴约投票，改为在原生切幕前自动追加；0.10.14–0.10.17 新增全角色营火“试炼之契”及逐阶奖励；0.10.18 与 RaidenMod 0.8.7 联动，标准模式末幕首领后按已启用模组追加额外幕（须臾百梦先于黄金屋，均按全列表去重）。详细版本演进见 [docs/PROGRESS.md](docs/PROGRESS.md)。
- `effects.json` 可调整 `Effects`、`ImpactShake`、`RareCutins`、`Performance`、`Speed`、`Brightness`、`Volume`、`Voices`、`VoiceVolume`、`VoiceCooldown`（修改后重启生效）。

### 一心净土 · 雷电影（RaidenMod `0.8.7`）
- 初始 74 生命、4 能量、99 金币；每实际支付 1 点出牌能量积攒 1 点愿力，满 3 点获得无想的一刀，满 9 点触发满轮全体拔刀。
- 包含 86 张牌（4 基础、80 奖励、1 衍生、1 先古）、12 件遗物（含 3 件首领专属遗物）、4 场共享事件、86 张独立插画、`Skeleton2D` 骨骼立绘、宽幅事件插画与多人手势贴图。
- 0.7.2 修复动态伤害回调导致出牌卡死；0.8.0 调整单流派卡牌并新增状态 88–91；0.8.1–0.8.7 加入“须臾百梦”短幕、三形态 Boss、机械手与全身动作，并接入全角色额外幕。详情参见 [Projects/RaidenMod/README.md](Projects/RaidenMod/README.md)。

### 往生堂 · 胡桃（HutaoMod `0.9.0`）
- 88 种卡牌（初始 5、衍生 2、古老牙齿升华 1、奖励普通 36 / 罕见 27 / 稀有 17）、起始牌组 10 张、11 件遗物、5 个事件。
- 血梅香每次施加叠 2 层、上限 8 层，每层 3 点火焰伤害（半血 4 点），己方回合末引爆，每次引爆后层数减半向下取整。
- 半血进入彼岸、濒危触发每回合首次攻击加伤与控血治疗；0.8.1 加入“蝶隐”减伤衍生牌。详情、构建与未验证范围见 [Projects/HutaoMod/README.md](Projects/HutaoMod/README.md)。

---

## 开发与校验

需要 Windows、Node.js 18+、.NET 9 SDK 与本地《杀戮尖塔 2》+ `STS2-RitsuLib` 程序集（完整步骤与排错见 [docs/WORKFLOW.md](docs/WORKFLOW.md) 与 [docs/ONBOARDING.md](docs/ONBOARDING.md)）：

- **GeoMod**：在仓库根目录运行 `./build.ps1`（若本地无语音源或仅修改代码/数据表，可传 `-SkipAudio`）；修改 `cards.tsv` / `items.tsv` / `encounters.json` / `terms.json` 后需在 `Projects/GeoMod` 目录运行 `node generate.cjs` 与 `node ../../Tests/check.cjs`（或通过根 `./build.ps1` 自动执行）。切勿手改生成物 `Catalog.g.cs` 与 `Localization/*.json`。
- **RaidenMod**：在 `Projects/RaidenMod` 目录运行 `./build.ps1`（或 `./import.ps1` + `dotnet build`），再运行 `node check.cjs` 校验纹理、描述、调整表契约与战斗逻辑；可选运行 `node guide.cjs` 生成离线图鉴。
- **HutaoMod**：在 `Projects/HutaoMod` 目录运行 `./build.ps1`（依次执行 `assets.ps1`、`node audit.cjs`、Release 编译并复制到 `dist/HutaoMod`）；`run.ps1` / `render.ps1` 只用于独立测试副本。
- **GenshinUpdater 与统一发版**：在仓库根目录使用 `Tools/Release/publish.ps1` 生成 `schema_version: 2` 文件级增量发布包与 `manifest.json`（已登记 GeoMod、RaidenMod、HutaoMod、GenshinUpdater）；完整发版与中转架构见 [docs/UPDATER_DESIGN.md](docs/UPDATER_DESIGN.md) 与 [docs/WORKFLOW.md](docs/WORKFLOW.md)。

---

## 未验收范围

GeoMod 的完整手打流程（含新宿→黄金屋 UI）、第三阶段蓝鲸实机帧率、多目标敌人特效节拍、试炼之契与全角色额外幕的真人联机；RaidenMod 的须臾百梦真实切幕、实机命中位置、结算与真人联机；HutaoMod 的完整手打通关、手动出牌界面、多人联机与选牌同步——均仍待实机验收。详细记录见 [docs/PROGRESS.md](docs/PROGRESS.md)。

本项目为玩家非官方创作，与《原神》和《杀戮尖塔 2》官方无关联。相关角色、名称及素材归各自权利人所有。
