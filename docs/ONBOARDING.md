# 快速接手开发指南（Onboarding & 速查）

> 本文档面向刚接手开发的开发者或 AI 助手：告诉你“改什么文件 → 跑什么命令 → 看什么结果”，以及项目里最容易踩的坑。

---

## 1. 10 分钟上手路线

1. 运行 `git status -sb` 与 `git log -n 5 --oneline`，确认你位于最新 `main` 且工作区干净。
2. 读完 [HANDOFF.md](HANDOFF.md)（当前版本、环境边界、活跃待办）。
3. 根据你要改的模组，先看对应入口文件：
   - **GeoMod**：`Projects/GeoMod/Main.cs` → `Heart.cs` → `Actions.cs` → `GoldRoad.cs`。
   - **RaidenMod**：`Projects/RaidenMod/Main.cs` → `Combat.cs` → `Status.cs` → `Events.cs`。
   - **HutaoMod**：`Projects/HutaoMod/Main.cs` → `Cards.cs` → `Resolve.cs` → `Life.cs` → `Veil.cs`。
4. 按下表定位具体改动点与校验命令。

---

## 2. 按改动类型速查表

### 2.1 GeoMod（钟离）

| 你要改什么 | 修改哪些源文件 | 必须执行的命令 | 验收依据 |
|---|---|---|---|
| **卡牌费用/数值/关键词/遗物/药水** | `cards.tsv` / `items.tsv`（勿改 `Catalog.g.cs`） | `node generate.cjs` → `node ../../Tests/check.cjs` → 测试构建 + `GEO_SMOKE=1` | `check.cjs` 全 PASS；`Tests/report.cjs` 174 runs 0 mismatches |
| **卡牌操作码或战斗结算逻辑** | `Actions.cs`、`Heart.cs`、`Petrified.cs`、`Ascension.cs` | 测试构建 → 跑 `GEO_SMOKE=1`（或 `GEO_QUICK=1`） | `Tests/combo.txt` 无 FAIL/ERROR |
| **术语悬停说明** | `terms.json`（勿改 `Localization/*.json`） | `node generate.cjs` → `node ../../Tests/check.cjs` | `check.cjs` 术语未标金检查通过 |
| **路遇事件与宽幅背景** | `encounters.json`、`RoadEvent.cs`、`EventArt/*.png`、`StoryArt.cs` | 改图先 `./atlas.ps1`，再 `node generate.cjs` → `check.cjs` → `GEO_EVENTS=1` | `check.cjs` 6 张宽幅图 + 4 路遇事件 PASS |
| **黄金屋第四幕 / 第三方兼容** | `GoldRoad.cs`、`GoldFoe.cs`、`GoldTest.cs`、`gold.cjs` | 改文本/图标先 `generate.cjs` + `check.cjs`；测试构建跑 `GEO_SMOKE=1 MINT=1` | 日志末尾 `[Mint] PASS`，含五条悟时 `新宿 > 黄金屋` |
| **敌人动作 / 蓝鲸 / 视觉特效** | `EnemyScore.cs`、`EnemyPoses.cs`、`EnemyEffects.cs`、`GoldWhale.cs`、`TideBody.cs`、`RiverSpear.cs` | 测试构建 + 窗口模式 `GEO_RENDER` 预览（`ENEMY_RENDER=1` / `GEO_WHALE_RENDER=1` / `STATUS_RENDER=1`） | 人工抽检输出帧序列与命中点 |

### 2.2 RaidenMod（雷电影）

| 你要改什么 | 修改哪些源文件 | 必须执行的命令 | 验收依据 |
|---|---|---|---|
| **卡牌数值、描述或文本** | `data.json` / `expansion.json`，**并同步** `调整一览.md` / `白卡调整.md` / `升级调整.md` | `./import.ps1`（或 `node generate.cjs`）→ `dotnet build` → `node check.cjs` | `check.cjs` 80 张卡描述与三份调整表断言全通过 |
| **战斗逻辑与拔刀/雷眼/寄存/反制** | `Combat.cs`、`Status.cs` | `dotnet build` → `node check.cjs` | `check.cjs` 拔刀阈值、溢出、连斩与 21 组组合全通过 |
| **美术图集、事件图、手势或遗物矢量** | `Art/*.png`、`EventArt/*.png`、`Hands.png`、`draw.cjs`（先跑 `./paint.ps1`） | `./import.ps1` → `node check.cjs` | 86 全幅卡图、4 事件背景、4 透明手势全通过 |
| **离线图鉴更新** | 上述任意内容变更后 | `./build.ps1` → `node guide.cjs` | `obj/` 下生成完整离线图鉴与分类 PNG |

### 2.3 HutaoMod（胡桃）

| 你要改什么 | 修改哪些源文件 | 必须执行的命令 | 验收依据 |
|---|---|---|---|
| **卡牌文案/费用/稀有度/顺序** | `content.json`（勿改 `Catalog.cs`，勿重排已发布 ID） | `./assets.ps1`（内部 `node make.cjs`）→ `node audit.cjs` → `dotnet build -c Release` | `audit.cjs` PCK 文件/本地化/纹理断言通过 |
| **卡牌结算、血梅香、半血/蝶隐** | `Resolve.cs`、`Cards.cs`、`Life.cs`、`Veil.cs`、`Keepsakes.cs` | `./build.ps1`；隔离副本用 `HU_TEST` 构建并跑 `verification.txt` 对应检查 | `verification.txt` 各项 `[HT] PASS`；测试后重新 Release 构建 |
| **美术、状态图标、事件/遗物** | `Art/**`、`badges.ps1`、`VeilArt.ps1`、`VeilIcons.ps1`、`events.txt`、`relics.txt` | `./assets.ps1` → `node audit.cjs` | 132 张纹理、87 张 25:19 卡图 + 蝶隐、3 状态图标 PASS |
| **数值对照/报告** | `balance.cjs`、`compare.cjs`、`report.cjs`、`results.txt` | `node balance.cjs` / `node compare.cjs` | 生成 `baseline.json`/`balance.json` 与对照结果（近似模型，不代表实机结论） |

---

## 3. 常见踩坑与排查速查

1. **直接跑 `Tests/check.cjs` 或 `Projects/RaidenMod/check.cjs` 报找不到 `.pck`**：
   - `.gitignore` 忽略了 `*.pck`，刚同步仓库时本地没有 `.pck`。需先运行对应模组的生成/打包脚本生成 `.pck` 后再跑校验。
2. **PowerShell 5.1 下直接运行根 `build.ps1` 报错**：
   - `extract.ps1` 含中文路径 `素材/语音`，在 PowerShell 5.1 默认编码下易解析异常，且仓库不含原始语音源。仅改代码/数据表时请按 [WORKFLOW.md](WORKFLOW.md) §2.2 分步执行，或使用 PowerShell 7。
3. **无界面测试日志出现大量 `creature node doesn't exist` 或退出时 `RID allocations / leaked`**：
   - 这是无界面（`--headless`）木桩环境的已知噪音，不代表功能失败。判定标准看最终是否输出 `[Mint] PASS` / `[Combo] finished` 且无 `GeoTest failed` / `Exception`。
4. **A10 切入黄金屋黑屏**：
   - 确认 `GoldRoad.ResetStaleMapNodes` 对 `NMapScreen.SetMap` 的前缀补丁未被删改（该补丁负责清理上一幕残留的已销毁 `_secondBossPointNode`）。
5. **改完 RaidenMod 卡牌描述后 `check.cjs` 失败**：
   - `check.cjs` 会将 `data.json`/`expansion.json` 与 `调整一览.md`、`白卡调整.md`、`升级调整.md` 交叉比对；同时注意 9 张消耗牌的正文末尾不要重复写“消耗。”（由游戏自动渲染关键词）。
6. **部署 GeoMod 时覆盖了玩家自定义音效/特效设置**：
   - 严禁直接整目录覆盖安装目录，务必保留已有 `effects.json` 与 `.geo-managed` 标记，只覆盖 `GeoMod.dll`、`GeoMod.json`、`GeoMod.pck`。
7. **HutaoMod 构建找不到 `node` 或生成了 `HU_TEST` 测试 DLL**：
   - `assets.ps1` 直接调用 PATH 中的 `node`，先把 Node 目录加入 PATH。`run.ps1`/`render.ps1` 只用于独立测试副本，测试后必须重新执行正式 `dotnet build -c Release`，否则正式游戏可能加载测试入口。`HutaoMod.pck`、`obj/**`、`Catalog.cs` 均为生成物，不要手改。
