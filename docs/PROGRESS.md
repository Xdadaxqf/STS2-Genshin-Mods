# 项目实际进展记录

> 本文档基于 Git 提交历史、当前源码清单、自动化测试基线与 `AGENTS.md` 记录，客观汇总双模组的实际完成度、已验证范围与未验收缺口。
>
> **最后核对时间**：2026-12-18  
> **当前主干 Commit**：`dd34421`（`origin/main`）

---

## 1. 当前版本与同步基线

| 维度 | 实际情况 | 备注 |
|---|---|---|
| **远端仓库** | `https://github.com/Xdadaxqf/STS2-Genshin-Mods.git` | `main` 位于 `dd34421`；旧发布标签 `characters-01` 位于 `a9d064a` |
| **本地仓库** | `f:\S2mod\repo` | 2026-12-18 已初始化 Git 并同步至 `origin/main`（`dd34421`），此前为 `characters-01` 压缩包解压副本 |
| **GeoMod（钟离）** | 代码与清单 `0.10.8` | 含独立第四幕“黄金屋”、敌人动作/特效、状态栏、宽幅事件插画 |
| **RaidenMod（雷电影）** | 代码与清单 `0.7.1` | 含 86 张牌、12 件遗物、4 个事件、宽幅事件插画、多人手势贴图 |
| **游戏/依赖基线** | 游戏 `0.115.0` / `STS2-RitsuLib` `0.6.23`（ABI `0.114.0`） | 目标框架 `.NET 9.0` |

---

## 2. Git 历史里程碑

| Commit | 分支/标签 | 关键内容 |
|---|---|---|
| `17880ac` | 早期主线 | 构建 GeoMod 单人测试版与基础引擎冒烟测试 |
| `dbf8214` | 早期主线 | 血条下方状态计数器与原生图文悬停词条 |
| `84f2480` | 早期主线 | 170 组卡牌扫描与 51 项联动断言；天星回充上限与满手地心补发 |
| `db6d888` | 早期主线 | 新增 4 场钟离专属共享事件及奖励/读档回归测试 |
| `0069828` | `characters-01` 线 | 发布雷电影 `0.5.0` 与钟离 `0.9.7` 源码、素材与安装说明 |
| `a9d064a` | `tag: characters-01` | 更新雷电影至 `0.6.6`（首领遗物、先古升级、卡牌文本与数值调整） |
| `d73f998` | 当前快照线 | 汇总 GeoMod 至 `0.10.8` 与 RaidenMod 至 `0.7.1` 的大规模更新 |
| `dd34421` | `main` / `origin/main` | 合并 GitHub 既有历史与当前双模组快照（含 `AGENTS.md`、`Design/`、`Tests/` 基线） |

---

## 3. 分模组演进与完成情况

### 3.1 GeoMod（磐契 · 钟离）— 当前 `0.10.8`

- **核心卡牌与机制（0.5.x ~ 0.9.x）**：
  - 完整 93 张牌（86 常规 + 1 先古 `Link10` + 6 特殊）、19 件遗物（含 `ImperialHeart`）+ 石化图标、8 瓶药水、20 个能力状态徽章、4 场岩庭路遇事件。
  - 93 张卡均具备独立卡图裁切（`portraits.cjs`）与独立特效序列（`CardScore.cs`）。
- **0.10.0 ~ 0.10.2（黄金屋独立化与第三方兼容）**：
  - 新增独立注册阶段 `GoldenHouseAct`（`GEO_MOD_ACT_GOLDEN_HOUSE_ACT`）与动态阶段索引判定，解决与五条悟 Mod（`ShinjukuAct`）并存冲突。
  - 新增 `GoldRoad.ResetStaleMapNodes` 前缀补丁，修复 A10 双首领幕经单首领 Mod 幕切入黄金屋时的 `ObjectDisposedException` 黑屏问题。
- **0.10.3（卡牌机制调整）**：
  - 升岩、守玉增加 `exhaust ethereal`；寻星移除 `exhaust`，升级抽牌由 3 提升至 5。
- **0.10.4 ~ 0.10.5（公子第三阶段蓝鲸重做）**：
  - `GoldWhale.cs` + `TideBody.cs` 实现屏幕空间（`ZIndex=16`）动态脊柱、胸鳍、尾鳍与水面裁切跃击动画（1.78 秒，68% 命中点）。
- **0.10.6（黄金屋敌人状态栏与对话）**：
  - 移除敌人头顶自定义标签，改为 `GoldFoe.States` + `Meter.BadgeRow` 的 13 个原生状态图标与实时悬停说明（`minticons.cjs`）；战斗台词接入 `NSpeechBubbleVfx`。
- **0.10.7（黄金屋五名敌人动作与攻击特效）**：
  - 新增 `EnemyScore.cs`、`EnemyPoses.cs`、`EnemyEffects.cs`、`RiverSpear.cs` 与 6 张 `1536×1024` RGBA 动作图集，实现待机呼吸、受击、蓄力、近战位移、施法与逐段攻击特效（公子一阶段采用细长凝固态双头水枪）。
- **0.10.8（宽幅事件插画适配）**：
  - 新增 `EventArt/*.png`（6 张宽幅事件背景：`Bell`、`Dial`、`Kiln`、`Ledger`、`MintVault`、`NorthBank`）、`StoryArt.cs`（`NEventLayout.SetEvent` 全出血适配补丁）及 `EventPreview.cs` 预览入口。

### 3.2 RaidenMod（一心净土 · 雷电影）— 当前 `0.7.1`

- **0.3.0 ~ 0.6.6（完整卡池、骨骼立绘与流派扩展）**：
  - 86 张牌（4 基础、80 奖励、1 衍生、1 先古 `DivineNaginata`）、12 件遗物（含 3 件首领专属遗物与 1 件先古升级 `EternalMusou`）、4 场共享事件。
  - Godot `Skeleton2D` 加权网格立绘（`EiRig.cs`），离线图鉴生成器（`guide.cjs`），矢量遗物重绘脚本（`draw.cjs` / `paint.ps1`）。
- **0.7.0（文本与体验同步）**：
  - 清理重复消耗关键词文本，同步状态提示与多张能力叠加显示。
- **0.7.1（宽幅事件插画与多人手势）**：
  - 新增 4 张宽幅事件背景（`EventArt/Statue.png`, `Puppet.png`, `Sweet.png`, `Spring.png`）及 `StoryArt.cs` 全出血适配补丁。
  - 新增 `Hands.png`、`hands.cjs` 与 `Narukami` 四种手势贴图（`ArmPoint`/`ArmRock`/`ArmPaper`/`ArmScissors`），并纳入 `check.cjs` 自动校验。

---

## 4. 已验证项 vs 未验收清单

### 4.1 已有自动化/基线验证（来自仓库 `Tests/` 与活机 `AGENTS.md`）

- [x] GeoMod 静态与包校验：`Tests/check.cjs`（93 卡、稀有度分布、操作码覆盖、6 张宽幅事件背景、93 卡图/特效队列、19 遗物+石化图标、黄金屋遭遇/怪物/事件/13 图标/6 动作图集）。
- [x] GeoMod 隔离单卡与联动回归：`Tests/sweep.csv`（174 组 0 偏差）、`Tests/combo.txt`（99 项 PASS）、`Tests/road-results.txt`（28 项 PASS）、`Tests/smoke-results.txt`（18 项日志记录）。
- [x] GeoMod 黄金屋与五条悟兼容回归（活机 `test095`）：`[Mint] PASS`，含 A10 双首领节点清理、`新宿 > 黄金屋` 阶段顺序、读档与不重复邀请。
- [x] GeoMod 视觉渲染预览（活机窗口模式）：0.10.4 蓝鲸 93 帧、0.10.6 状态悬停、0.10.7 敌人动作 1097 帧。
- [x] RaidenMod 静态与分支逻辑校验：`Projects/RaidenMod/check.cjs`（86 全幅卡图、状态文本、拔刀阈值/溢出/连斩、80 张牌描述与三份调整表一致性、4 事件背景、4 手势贴图与锚点）。

### 4.2 尚未实机验收项（严禁对外宣称已完成）

- [ ] **GeoMod 完整手打流程**：真人从新宿首领战一路手打至黄金屋通关的完整 UI/交互验收。
- [ ] **GeoMod 视觉实机确认**：第三阶段蓝鲸实机帧率与落点；多目标战斗下敌人动作特效位置与连击节拍；多人战斗气泡与转阶段悬停。
- [ ] **GeoMod 0.10.8 实机确认**：`StoryArt.cs` 6 张宽幅事件背景在不同分辨率窗口缩放下的裁剪与 5 选项排版。
- [ ] **RaidenMod 完整实机确认**：选角、读档、事件奖励、满手补牌、净土复制、74~85 号牌独立插画补全（当前复用旧卡图）、0.7.1 宽幅事件与手势实机显示。
- [ ] **联机与多 Mod 共存**：多人联机火堆显示与同步；多个额外层数 Mod 任意组合；第三方回溯 Mod 对战斗临时状态的恢复。
