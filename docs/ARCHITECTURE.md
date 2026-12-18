# 项目总体结构说明

> 本文档说明 `STS2-Genshin-Mods` 仓库的整体架构、三个角色模组 + 自动更新器模块划分、数据驱动生成管线，以及严禁破坏的核心架构红线。

---

## 1. 项目定位与技术栈

本项目包含三个可独立安装的《杀戮尖塔 2》（Slay the Spire 2）非官方角色模组，以及一个配套的联机强制自动更新模组与分发工具链：

| 模组 | 目录 | 定位 / 角色 | 当前版本 | 核心职责 / 玩法 |
|---|---|---|---|---|
| **GeoMod** | `Projects/GeoMod` | 磐契 · 钟离（`Warden`） | `0.10.18` | 岩脊共鸣、玉璋护盾、岩能与天星、枪势、契约、独立第四幕“黄金屋”、全角色营火“试炼之契”与额外幕 |
| **RaidenMod** | `Projects/RaidenMod` | 一心净土 · 雷电影（`Narukami`） | `0.8.7` | 积攒愿力释放无想的一刀、雷眼追击、一心净土寄存与反制；86 张独立插画与“须臾百梦”短幕/三阶段 Boss |
| **HutaoMod** | `Projects/HutaoMod` | 往生堂 · 胡桃（`Walnut`） | `0.9.0` | 血梅香叠层与回合末引爆、彼岸/濒危半血机制、控血治疗、蝶舞与蝶隐 |
| **GenshinUpdater** | `Projects/GenshinUpdater` | 联机自动更新门禁 | `0.2.0` | 启动时全屏模态阻断校验，支持 `schema_version: 2` 文件级 SHA-256 增量下载、腾讯云 COS 预签名高速分发与退出后原子替换（零 `RitsuLib` 依赖） |

- **运行基线**：《杀戮尖塔 2》 `>= 0.115.0`、依赖 `STS2-RitsuLib`（本机实测 `0.6.23`，构建引用 `0.114.0` ABI 兼容层）。
- **技术栈**：C# / `.NET 9.0`（GodotSharp + Harmony + RitsuLib）、Node.js（内容代码生成、PCK 打包、静态与逻辑校验）、PowerShell（图集位图转换、音频切片、构建与部署）。

---

## 2. 顶层目录结构

```text
repo/
├── AGENTS.md                 # 多 AI 协作与活机部署公共说明（偏 GeoMod）
├── README.md                 # 仓库根目录总览（GeoMod / RaidenMod / HutaoMod / GenshinUpdater）
├── build.ps1                 # GeoMod 一键构建/测试构建/部署脚本
├── .gitignore                # 忽略 bin/obj/dist/Output/Tools/素材/*.pck/*.dll/*.zip
├── Design/                   # 数值与联动设计参考
│   ├── Balance.md            # 岩庭数值核对
│   └── 联动测试.md           # 钟离单人结算与 sweep.csv 复核口径
├── Projects/
│   ├── GeoMod/               # 钟离模组源码、数据表、美术底稿与生成脚本
│   ├── RaidenMod/            # 雷电影模组源码、JSON 数据、美术底稿与生成/校验脚本（含 Dream* 须臾百梦）
│   ├── HutaoMod/             # 胡桃模组源码、content.json 数据、Art 美术底稿与生成/校验脚本
│   └── GenshinUpdater/       # 自动更新门禁模组源码（C# / .NET 9 + apply-update.ps1）
├── Tools/
│   ├── UpdaterServer/        # lighthouse 中转同步与腾讯云 COS 预签名服务（Node.js 24 零依赖）
│   └── Release/              # 统一发版打包脚本（publish.ps1，生成 schema v2 文件级清单）
├── Tests/                    # GeoMod 静态校验与回归基线
│   ├── check.cjs             # 目录、稀有度、操作码、术语、事件、PCK 与图集校验
│   ├── report.cjs            # 解析无界面测试日志并生成 sweep.csv / combo.txt
│   ├── sweep.csv             # 174 组单卡（基础+升级）基线扫描结果
│   ├── combo.txt             # 99 项组合与联动断言结果
│   ├── road-results.txt      # 4 场路遇事件 28 项分支与边界测试结果
│   └── smoke-results.txt     # 引擎冒烟测试结果
└── docs/                     # 项目文档体系（入口见 docs/INDEX.md）
```

---

## 3. GeoMod（钟离）内部架构

### 3.1 核心 C# 模块划分

| 模块类别 | 关键文件 | 职责说明 |
|---|---|---|
| **模组入口与角色** | `Main.cs`, `Models.cs`, `Catalog.g.cs`(生成) | `[ModInitializer]` 注册程序集、安装 Harmony 补丁（`StoryArt`、`Shop`、`CampSeat`）及 `GoldRoad.Install()`；定义角色 `Warden` 与卡池/遗物池/药水池 |
| **战斗与核心机制** | `Heart.cs`, `Actions.cs`, `Petrified.cs`, `Ascension.cs` | 初始遗物 `HeartLogic` 驱动玉璋、岩脊、岩能、枪势、契约、地心与天星；`Actions.cs` 解释执行 `cards.tsv` 中的操作码 |
| **黄金屋第四幕** | `GoldRoad.cs`, `GoldFoe.cs`, `GoldFx.cs`, `GoldRig.cs`, `GoldWhale.cs`, `TideBody.cs`, `RiverSpear.cs`, `DuelPose.cs`, `DuelJoints.cs` | 独立注册 `GoldenHouseAct`、`GoldMap`、动态末幕追加与全列表去重；5 名敌人（含公子多阶段）、关节待机、动态脊柱蓝鲸跃击与双头水枪 |
| **营火试炼之契** | `TrialSeal.cs`, `CampSeat.cs` | 全角色可选试炼、三阶累积加成、额外选牌/遗物/药水/金币奖励与全队上限 |
| **敌人动作与特效** | `EnemyScore.cs`, `EnemyPoses.cs`, `EnemyEffects.cs` | 敌人动作时间轴、6 张 RGBA 动作图集锚点与逐段特效绘制 |
| **角色表现与 UI** | `SovereignRig.cs`, `Forms.cs`, `Meter.cs`, `AbilityBadge.cs`, `Terms.cs`, `CardArt.cs`, `CardScore.cs`, `GeoStage.cs`, `GeoStar.cs`, `GeoKnot.cs`, `JadeAura.cs`, `PalmSeal.cs`, `Impact.cs`, `Effects.cs`, `Exit.cs` | 帝君/形态立绘切换、血条下方原生状态栏与悬停词条、93 张卡的独立特效队列、天星落点/震屏/音效与 `effects.json` 配置 |
| **场景与事件补丁** | `RoadEvent.cs`, `StoryArt.cs`, `Shop.cs`, `CampSeat.cs` | 4 场岩庭路遇事件、全出血宽幅事件插画适配、商店与火堆座位补丁 |
| **测试与预览入口** | `Smoke.cs`, `Synergy.cs`, `GoldTest.cs`, `EventChecks.cs`, `UpgradeTest.cs`, `RigTest.cs`, `EnemyPreview.cs`, `EventPreview.cs`, `FoePreview.cs`, `TrialTest.cs` | 仅在 `GeoTest=True`（`GEO_TEST` 宏）下启用：无界面冒烟、全卡扫描、黄金屋/试炼回归及窗口化渲染预览 |

### 3.2 GeoMod 数据驱动生成管线

```mermaid
flowchart LR
    A["cards.tsv / items.tsv / encounters.json / terms.json / voices.json"] --> D["generate.cjs"]
    B["Zhongli.png / Portraits/*.png / EventArt/*.png / Relics.png / ..."] --> C["atlas.ps1 (导出 obj/*.bgra)"]
    C --> D
    E["本地语音源 (未入库)"] --> F["extract.ps1 (ffmpeg -> obj/*.mp3)"]
    F --> D
    D --> G["Catalog.g.cs"]
    D --> H["Localization/*.json"]
    D --> I["pack.cjs -> GeoMod.pck"]
    G --> J["dotnet build -> GeoMod.dll"]
    H --> I
    I --> K["Tests/check.cjs 校验"]
```

- **人工编辑源文件**：`cards.tsv`、`items.tsv`、`encounters.json`、`terms.json`、`voices.json`、`effects.json`、`*.cjs`、`*.cs`、美术 PNG。
- **自动生成产物（禁止手改）**：`Catalog.g.cs`、`Localization/*.json`、`GeoMod.pck`、`obj/*`。

---

## 4. RaidenMod（雷电影）内部架构

### 4.1 核心 C# 模块划分

| 模块类别 | 关键文件 | 职责说明 |
|---|---|---|
| **模组入口与角色** | `Main.cs`, `Catalog.cs`(生成) | `[ModInitializer]` 注册程序集并安装 `StoryArt`、`Shop`、`CampSeat` Harmony 补丁；定义角色 `Narukami`、四人手势贴图与卡池/遗物池 |
| **核心战斗与状态** | `Combat.cs`, `Status.cs`, `Terms.cs` | 86 张牌（4 基础、80 奖励、1 衍生、1 先古）、12 件遗物、愿力/雷眼/寄存/反制与状态栏同步逻辑 |
| **事件与场景补丁** | `Events.cs`, `StoryArt.cs`, `Shop.cs`, `CampSeat.cs` | 4 场专属共享事件、宽幅事件背景适配、商店与火堆补丁 |
| **立绘与视觉动效** | `EiRig.cs`, `Motion.cs`, `Visual.cs` | Godot `Skeleton2D` 骨骼与加权网格（长辫/发丝/左右袖）、受击与动作表现 |
| **须臾百梦短幕** | `DreamRoad.cs`, `DreamRig.cs`, `DreamShogun.cs`, `DreamHands.cs`, `DreamConductor.cs`, `DreamStorm.cs`, `MagatsuRig.cs`, `DreamTest.cs`, `DreamHandsTest.cs` | 动态末幕判定、先于黄金屋追加与全列表去重；先古、篝火、三形态 Boss；机械手横扫/连斩/竖劈、本体指挥与突进/蓄力/落雷；`DREAM_TEST` 隔离回放 |

### 4.2 RaidenMod 生成与校验管线

```mermaid
flowchart LR
    A["Art/00..08.png / EventArt/*.png / Hands.png / Ei.png / ..."] --> B["import.ps1 (+ trophies.ps1)"]
    B --> C["obj/*.raw & obj/Illustrations/*.png"]
    D["data.json / expansion.json / icons.cjs / bloom.cjs / frame.cjs / hands.cjs"] --> E["generate.cjs"]
    C --> E
    E --> F["Catalog.cs"]
    E --> G["pack.cjs -> RaidenMod.pck"]
    F --> H["dotnet build -> RaidenMod.dll"]
    G --> I["node check.cjs (纹理/文本/战斗分支校验)"]
    G --> J["node guide.cjs (可选：生成离线图鉴)"]
```

- **矢量遗物重绘**：修改 `draw.cjs` 后运行 `./paint.ps1` 重新生成 `Art/04.png`。
- **数据契约**：`Projects/RaidenMod/check.cjs` 会强校验 `data.json`/`expansion.json` 与 `升级调整.md`、`白卡调整.md`、`调整一览.md` 的一致性，改卡面文本/数值时需同步维护。
- **资源生成**：`halo.cjs` 生成 `Halo/charge0..9.png`；`dream.cjs` 生成须臾百梦资源；`Magatsu*.png`、`Dream/Phase*.png`、`Art/09.png`、`Art/10.png` 等为新增源图/底稿。

---

## 4.3 HutaoMod（胡桃）内部架构

| 模块类别 | 关键文件 | 职责说明 |
|---|---|---|
| **模组入口与角色** | `Main.cs`, `Catalog.cs`(生成) | `[ModInitializer]` 注册角色 `Walnut`、卡池/遗物/事件/营火选项与补丁 |
| **卡牌与战斗结算** | `Cards.cs`, `Resolve.cs`, `content.json` | 88 种卡牌的数据、操作码与出牌时机；`Catalog.cs` 由 `catalog.cjs` 生成 |
| **半血 / 蝶隐 / 血梅香** | `Life.cs`, `Veil.cs`, `Keepsakes.cs`, `Terms.cs`, `Visual.cs` | 彼岸/濒危阈值与控血治疗、蝶隐次数与减伤、遗物与状态提示 |
| **表现与事件** | `Rig.cs`, `Motion.cs`, `PlumFx.cs`, `Frames.cs`, `Visits.cs`, `Shop.cs`, `CampSeat.cs` | 骨骼立绘与攻击/施法动作、血梅香花朵与火蝶、事件/商店/营火补丁 |
| **生成与校验** | `assets.ps1`, `make.cjs`, `pack.cjs`, `catalog.cjs`, `audit.cjs`, `build.ps1`, `compare.cjs`, `balance.cjs`, `report.cjs` | PNG→`obj/tex/*.raw`→`HutaoMod.pck`；`audit.cjs` 校验 PCK 与 132 张纹理；平衡模拟与衰减对照 |
| **隔离测试** | `HU_TEST` 宏下的 `*Checks.cs`、`Probe.cs`、`Edges.cs`、`Matrix.cs`、`run.ps1`、`render.ps1` | 仅独立测试副本使用；测试后必须重新正式构建 Release。`verification.txt`、`results.txt`、`Hutao-review.html` 保存结果 |

- **人工维护源**：`content.json`、`Resolve.cs`、`Cards.cs`、`Life.cs`、`Veil.cs`、`Rig.cs`、`Motion.cs`、`PlumFx.cs`、`events.txt`、`relics.txt`、`Art/**`、`*.cjs`、`*.ps1`。
- **自动生成产物（禁止手改）**：`Catalog.cs`、`HutaoMod.pck`、`obj/**`、`bin/**`。

---

## 5. 严禁破坏的架构红线

1. **禁止硬编码阶段索引**：GeoMod 黄金屋及邀请逻辑必须动态基于 `RunState.Acts` 列表长度与类型判定，禁止写死 `Acts.Count == 3/4` 或 `CurrentActIndex == 2/3`。
2. **黄金屋必须使用独立 `GoldenHouseAct`**：禁止通过克隆上一阶段生成黄金屋，否则会与五条悟 Mod（`ShinjukuAct`）等第三方扩层 Mod 冲突。
3. **保留 `GoldRoad.ResetStaleMapNodes` 前缀补丁**：防止 A10 双首领幕后经由单首领 Mod 幕切入黄金屋时，`NMapScreen.SetMap` 释放已销毁节点导致黑屏。
4. **黄金屋遭遇不得污染随机池**：`DuelGold` / `GoldEncounter` 必须保持 `IsValidForAct => false`。
5. **严格隔离测试代码**：正式构建（`GeoTest=False`）不得带入 `GeoMod.csproj` 排除的 10 个测试/预览文件（`Smoke.cs`、`Synergy.cs`、`GoldTest.cs`、`EventChecks.cs`、`UpgradeTest.cs`、`RigTest.cs`、`EnemyPreview.cs`、`EventPreview.cs`、`FoePreview.cs`、`TrialTest.cs`）及 `#if GEO_TEST` 入口。RaidenMod 的 `DREAM_TEST` 与 HutaoMod 的 `HU_TEST` 也只能用于隔离测试构建，测试后重新正式编译 Release。
6. **禁止手改生成物**：不要直接编辑 `Catalog.g.cs`、`Projects/GeoMod/Localization/*.json`、`Projects/RaidenMod/Catalog.cs`、`Projects/HutaoMod/Catalog.cs`、`HutaoMod.pck`；HutaoMod 不要重排 `content.json` 的已发布 ID。
7. **部署安全边界**：部署前必须确认 `SlayTheSpire2` 已关闭；不得删除 `.geo-managed` 标记，也不得覆盖用户已有的本地 `effects.json`。
8. **兼容原则**：与其他 Mod（如五条悟 Mod）的兼容均在本仓库内解决，不修改第三方 Mod 文件。
9. **新增 Mod 必须同步登记发版脚本**：`GenshinUpdater` 客户端与 `Tools/UpdaterServer` 服务端均为清单驱动，无需为新 Mod 改代码；但**必须**在 `Tools/Release/publish.ps1` 中同步登记 `$supportedMods`、默认 `$Mods`、`Get-ModProjectDir`、`Get-ModFileNames`、`Get-PreserveFiles`、`Test-PreserveIfExists`（v2 保留标记）、`Resolve-ArtifactFiles`、构建 switch、`Invoke-ContentChecks`/`Read-ModMetadata`（及按需调整 `required`），并同步更新文档体系。当前 `GeoMod`、`RaidenMod`、`HutaoMod`、`GenshinUpdater` 均已登记。
10. **更新器零依赖与密钥安全边界**：`GenshinUpdater` 保持零 `STS2-RitsuLib` / `0Harmony` 依赖；严禁将腾讯云 COS 密钥、GitHub Token、Webhook/Admin Token 或代理订阅链接写入仓库或日志。
