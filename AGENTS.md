# 多 AI 协作公共说明（GeoMod / RaidenMod / HutaoMod）

> 本文件是所有 AI 助手（Codex、DeepSeek Harness、Claude、Gemini 等）的共同入口。开始修改、构建或部署前请先读完；交接时请更新“当前状态”和“同步状态”。项目全量文档体系（索引、架构、进展、流程、审查与缺陷）见 [docs/INDEX.md](docs/INDEX.md)。最后更新：2026-12-19（Asia/Shanghai，Codex 当日工作整理入库）。

## 1. 唯一事实来源与目录

- **活项目根目录（在这里改代码）**：`F:\GPT\STS2-Modding`
- **C# 源码**：`F:\GPT\STS2-Modding\Projects\GeoMod`、`Projects\RaidenMod`、`Projects\HutaoMod`
- **构建产物（不直接手改）**：`F:\GPT\STS2-Modding\Output\GeoMod`、`Output\RaidenMod`；HutaoMod 构建产物在其 `dist\HutaoMod` 或 `bin\Release\net9.0`
- **本轮本地验证包（未上传 Release）**：
  - `F:\GPT\STS2-Modding\Output\GeoMod-0.10.18.zip`
  - `F:\GPT\STS2-Modding\Output\RaidenMod-0.8.7.zip`
  - `C:\Users\admin\Documents\Codex\2026-12-18\new-chat-15\outputs\HutaoMod-0.9.0.zip`（源码包 `HutaoMod-0.9.0-Source.zip` 同目录）
- **实际安装目录**：`F:\SteamLibrary\steamapps\common\Slay the Spire 2\mods\GeoMod`、`mods\RaidenMod`、`mods\HutaoMod`（2026-12-18 晚已核对安装版本分别为 0.10.18 / 0.8.7 / 0.9.0）
- **游戏本体**：`F:\SteamLibrary\steamapps\common\Slay the Spire 2`
- **RitsuLib 依赖**：`F:\SteamLibrary\steamapps\workshop\content\2868840\3747602295`（本机为 0.6.23；构建引用 0.114.0 ABI 兼容层）
- **五条悟 Mod（兼容对象）**：`F:\SteamLibrary\steamapps\workshop\content\2868840\3804825446`（`wtw.dll`、`wtw.pck`、`wtw.json`）
- **隔离测试环境**：`F:\GPT\STS2-Modding\Output\test095`（内含游戏副本、测试档、`mods\GeoMod`、`mods\Ritsu`，以及为第三方兼容测试复制的 `mods\wtw`、`mods\BaseLib`、`mods\Loadout`、`mods\TheShame`）
- **Codex 会话目录**：`C:\Users\admin\Documents\Codex\2026-12-18\`
  - `new-chat-3`：GeoMod / RaidenMod 主交接、`outputs\` 交付包与 `work\changes-*` 源码快照
  - `new-chat-4`、`new-chat-8`、`new-chat-10`、`new-chat-11`、`new-chat-12`、`new-chat-14`：GeoMod / RaidenMod 当日分阶段工作与验证
  - `new-chat-15`：HutaoMod 0.9.0 的完整源码（`work\HutaoMod`）与交付包（`outputs\`）；`new-chat-13`、`new-chat-6`、`new-chat-9` 为胡桃更早迭代
- **DSH 默认工作区仓库**：`C:\Users\admin\Documents\deepseek-harness\default-workspace\STS2-Genshin-Mods`
  - 本机较早的公开仓库快照，**不是活版本**；以 `origin/main` 与 `F:\GPT\STS2-Modding` 为准。

## 2. 当前状态（2026-12-19）

### 2.1 版本基线

| 模组 | 源码 / 本地包 | 实际安装 | 说明 |
|---|---|---|---|
| **GeoMod（钟离）** | `0.10.18` | `0.10.18` | `.csproj` 与 `GeoMod.json` 一致；正式构建 `GeoTest=False` |
| **RaidenMod（雷电影）** | `0.8.7` | `0.8.7` | `.csproj` 与 `RaidenMod.json` 一致 |
| **HutaoMod（胡桃）** | `0.9.0` | `0.9.0` | 本轮首次整理入库；`.csproj` 与 `HutaoMod.json` 一致 |
| **GenshinUpdater** | `0.2.0` | 本机未安装 | 线上自动更新通道仍为 `beta-20261218-02`（`schema_version: 2`），**未包含本轮新版本与新模组** |

- 游戏 / 依赖基线：游戏 `0.115.0`，RitsuLib `0.6.23`，.NET 9，Windows。
- 本轮只同步源码与文档到 `origin/main`，**未发布新 Release、未更新自动更新清单**；后续发版按 `docs/WORKFLOW.md` 与 `Tools/Release/publish.ps1` 执行。

### 2.2 本轮 Codex 工作摘要

**GeoMod `0.10.9` → `0.10.18`**
- `0.10.9`：单人、多人均取消“赴约”投票；`GoldRoad.ExtendRun` 在原生 `EnterNextAct` 前自动追加黄金屋；`Ancient` 改按模型 ID 排序独立确定，保留末幕判定、独立阶段与地图缓存清理。钟离六张事件全景入包，两模组十个事件增加独立队友选项；`Sun` 千岩日冕、`Moon` 契月轮保留 ID，按幕次授予并在 `AfterActEntered` 补发；双角色海报等比居中留边；雷电影九格勾玉。
- `0.10.12`：公子地图双色图、关节待机、黄金屋加强；小怪 `110/135/175`、精英 `430`、公子 `330/400/650`；魔王武装首轮直接蓄力，敌方第 `1/5/9/13` 次行动释放鲸鱼，按存活人数固定本轮打断门槛。双方 `Shop.cs` 补 `NFakeMerchant.AfterRoomIsLoaded`，按逆序还原座次。
- `0.10.13`：岩庭之主改金卡 `6/5` 费；古老牙齿按牌组顺序匹配岩雨、地脉涌动或恶曜开眼、薙刀术、御守。
- `0.10.14`–`0.10.17`：新增营火“试炼之契”。`0.10.17` 起取消钟离在队要求，所有角色营火均可选择；每次消耗选择者行动，全队三阶封顶，新局由队伍第一位持有、旧档保留原持有人。派蒙头像、计数遗物；逐阶累积生命 `+35%`、力量 `2`、基础覆甲 `5`、全队虚弱 `1` 易伤 `2`。非空战斗结算追加普通稀有度选牌 `1/3/3` 组，二阶起随机遗物 1 件，三阶另加药水 1 瓶与普通 `30` / 精英 `60` / 首领 `100` 金币（`0.10.16` 起翻倍）；原版无奖励战斗不追加。
- `0.10.18`：全角色额外幕。标准模式末幕首领后按已启用模组追加，无需钟离在队；须臾百梦先于黄金屋，两幕均按全列表去重。

**RaidenMod `0.7.2` → `0.8.7`**
- `0.7.2`：`CalculatedDamageVar.WithMultiplier` 改为静态回调（`Combat.cs` 的 `TriggerMultiplier` / `ChargeMultiplier`），修复生成「无想的一刀」等卡时抛 `Multiplier calc must be static!` 导致出牌卡死；`check.cjs` 加防回归断言。
- `0.7.7`：86 张牌均有独立插画，补充净土寄存状态与固定光环；`Shop.cs` 增加 `NFakeMerchant.AfterRoomIsLoaded` 按逆序还原座次。
- `0.8.0`：调整首次拔刀及流鸣、雷铠、万雷归寂、纸鹤寄愿、归鹤、蝶梦、枪回、虎啸，新增状态 88–91。
- `0.8.1`–`0.8.7`：新增“须臾百梦”短幕预览，`DreamRoad.cs` 按动态末幕判定并全局去重、先于黄金屋；当前含先古、篝火、三形态 Boss，蓄力以本体伤害打断；已移除神樱视频与战后等待。`DreamHands.cs` 分离三处机械臂并实现横扫、横竖连斩、竖劈、翻腕、局部停顿与收势；`DreamConductor.cs` 驱动肩肘腕、腰部重心、指尖与余臂；`DreamStorm.cs` 接入 D 全身突进、E 蓄力、F 雷眼落雷与打断散力；`0.8.7` 接入全角色额外幕。未实现七节点大纲、专属遗物和剧情牌。

**HutaoMod `0.9.0`（首次整理入库）**
- 往生堂 · 胡桃：88 种卡牌（初始 5、衍生 2、古老牙齿升华 1、奖励普通 36 / 罕见 27 / 稀有 17）、起始牌组 10 张、11 件遗物、5 个事件、132 张纹理。
- `0.8.0`：彼岸 / 濒危半血阈值与控血治疗、濒危攻击加伤。
- `0.8.1`：蝶隐——每战首次半血或每累计主动付血 6 点获得次数（上限 2），回合开始/出牌后补入衍生牌，敌方每段攻击伤害在格挡前减半。
- `0.9.0`：血梅香每次叠 2 层、上限 8 层，每层 3 点火焰伤害（半血 4 点），己方回合末引爆，每次引爆后层数减半向下取整。
- 源码从 Codex `new-chat-15\work\HutaoMod` 整理入 `Projects\HutaoMod`，已加入 `build.ps1`、`README.md`，并在 `Tools/Release/publish.ps1` 完成 GeoMod / RaidenMod / HutaoMod / GenshinUpdater 的登记。

### 2.3 验证与未验证

- **已记录通过**：GeoMod、RaidenMod 的 Release 构建 0 警告 0 错误与 `check.cjs`；GeoMod 隔离 `test095` 的黄金屋、五条悟兼容、试炼存读档/奖励、全角色额外幕顺序等多项 `[Mint] PASS`（见 `new-chat-3`、`new-chat-11`、`new-chat-14` 等日志）；RaidenMod 的机械手/风暴隔离回放、阶段回归与额外幕日志（`new-chat-10`、`new-chat-12`、`new-chat-14`）；HutaoMod `audit.cjs`（132 张纹理）、`verification.txt`（31 项事件、174 项出牌、多人/双层强化等 PASS）与 Release 构建。详见 [docs/PROGRESS.md](docs/PROGRESS.md)。
- **仍未真人验证**：GeoMod 完整手打流程、新版本实机表现与真人联机；RaidenMod 须臾百梦真实切幕、实机命中位置、结算与真人联机；HutaoMod 完整手打通关、手动出牌界面、多人联机与选牌同步。
- 无界面测试日志中的缺少画面节点、`Invalid Task ID`、退出资源泄漏警告是已知噪音；不得仅凭构建成功宣称功能完成。

## 3. 不要破坏的约束

1. **阶段索引必须动态判断**。禁止再引入固定的 `Acts.Count == 3/4` 或 `CurrentActIndex == 2/3` 来判断黄金屋、须臾百梦或邀请时机。
2. **黄金屋必须是独立阶段类型 `GoldenHouseAct`**。不要退回 `ActModel.FromSave(s.Act.ToSave())` 克隆上一阶段；否则会被五条悟补丁按类型误伤，并造成存档中两个阶段共用同一模型 ID。
3. 黄金屋、须臾百梦追加后必须是 `RunState.Acts` 的末尾；`Append` 会先排除旧实例再追加到末尾，并按全列表去重。
4. **不要删除 `ResetStaleMapNodes` 对 `NMapScreen.SetMap` 的前缀补丁**。没有它时，A10 下“双首领幕 → 无第二首领的其他 Mod 幕 → 黄金屋”会在原版地图界面清理旧节点时黑屏。
5. `DuelGold` / `GoldEncounter` 继承 `IModEncounterActValidity.IsValidForAct => false`，不要把它们放进普通/共享遭遇随机池；测试会检查阶段遭遇池未被污染。
6. 不要手改生成物 `Catalog.g.cs`、`Localization\*.json`；修改 `cards.tsv`、`items.tsv`、`encounters.json`、`terms.json` 等源后运行 `generate.cjs`。RaidenMod 不要手改 `Catalog.cs`；HutaoMod 不要手改 `Catalog.cs` 或重排 `content.json` 的已发布 ID。
7. `#if GEO_TEST` 的测试/预览文件（`GeoMod.csproj` 排除列表：`Smoke.cs`、`Synergy.cs`、`GoldTest.cs`、`EventChecks.cs`、`UpgradeTest.cs`、`RigTest.cs`、`EnemyPreview.cs`、`EventPreview.cs`、`FoePreview.cs`、`TrialTest.cs`）只用于 `GeoTest=True` 测试构建；正式 `GeoTest=False` 不得带入测试入口。RaidenMod 测试构建用 `DREAM_TEST`；HutaoMod 仅隔离测试构建定义 `HU_TEST`，测试后必须重新正式构建 Release。
8. 部署前必须确认 `SlayTheSpire2` 进程已关闭。不要删除已安装目录的 `.geo-managed` 标记或覆盖用户本地 `effects.json`；GeoMod 部署只覆盖 `GeoMod.dll`、`GeoMod.json`、`GeoMod.pck`。
9. 不要修改五条悟 Mod 的文件；兼容应由本仓库模组侧负责。
10. **【硬约束】新增 Mod 包必须同步登记发版脚本与文档**：`GenshinUpdater` 客户端与 `Tools/UpdaterServer` 服务端为 `manifest.json` 清单驱动，新增 Mod 无需改客户端/服务端代码；但必须同步 `Tools/Release/publish.ps1` 的登记点：`$supportedMods` 与默认 `$Mods`、`Get-ModProjectDir`、`Get-ModFileNames`、`Get-PreserveFiles` 与 `Test-PreserveIfExists`、`Resolve-ArtifactFiles` 候选目录、构建 switch、`Invoke-ContentChecks` 与 `Read-ModMetadata`；若需可选 Mod 还要把 `required = $true` 改为按 Mod 查表。并同步 `README.md`、`docs/ARCHITECTURE.md`、`docs/WORKFLOW.md`、`docs/HANDOFF.md`。当前已登记 `GeoMod`、`RaidenMod`、`HutaoMod`、`GenshinUpdater`（均为 `required: true`）。
11. **【硬约束】发版与安全边界**：严禁将腾讯云 COS 密钥、GitHub Token、Webhook/Admin Token 或代理订阅链接写入仓库代码、文档或提交记录；发版必须保护分发配置文件（`effects.json`、`updater.json` 及新 Mod 同类配置），不得覆盖用户本地配置或 `.geo-managed`。

## 4. 本机已验证的命令（Windows PowerShell 5.1 可用）

> `build.ps1` 在 PowerShell 5.1 直接运行时可能因脚本/中文路径的 UTF-8 解码问题在 `extract.ps1` 报错；如用 PowerShell 7 可尝试 `./build.ps1`。仅改 C# 时无需重跑音频提取/图集。若改了生成源，务必先跑 Node 生成和校验。

```powershell
$root = 'F:\GPT\STS2-Modding'
$dotnet = "$root\Tools\dotnet\dotnet.exe"
$env:DOTNET_ROOT = "$root\Tools\dotnet"
$env:Path = "$env:DOTNET_ROOT;$env:Path"
$node = 'C:\Users\admin\.dsh\dsh-runtimes\dsh-primary-runtime\dependencies\node\bin\node.exe'

# GeoMod：改生成源后生成并校验，再正式构建
Set-Location "$root\Projects\GeoMod"
& $node generate.cjs
if ($LASTEXITCODE) { exit 1 }
& $node ../../Tests/check.cjs
if ($LASTEXITCODE) { exit 1 }
& $dotnet build -c Release '-p:GeoTest=False' -v:q
if ($LASTEXITCODE) { exit 1 }
$bin = "$root\Projects\GeoMod\bin\Release\net9.0"
$out = "$root\Output\GeoMod"
Copy-Item "$bin\GeoMod.dll" "$out\GeoMod.dll" -Force
Copy-Item "$root\Projects\GeoMod\GeoMod.json","$root\Projects\GeoMod\GeoMod.pck","$root\Projects\GeoMod\effects.json" $out -Force

# RaidenMod：导入资源、构建并校验
Set-Location "$root\Projects\RaidenMod"
./import.ps1
if ($LASTEXITCODE) { exit 1 }
& $dotnet build -c Release -v:q
if ($LASTEXITCODE) { exit 1 }
& $node check.cjs
if ($LASTEXITCODE) { exit 1 }

# HutaoMod：assets.ps1 会调用 PATH 中的 node；先把 node 目录加入 PATH
Set-Location "$root\Projects\HutaoMod"
$env:Path = "$(Split-Path $node);$env:Path"
./assets.ps1
if ($LASTEXITCODE) { exit 1 }
& $node audit.cjs
if ($LASTEXITCODE) { exit 1 }
& $dotnet build -c Release -v:q
if ($LASTEXITCODE) { exit 1 }
```

### 跑全套无界面黄金屋测试

```powershell
Get-Process SlayTheSpire2 -ErrorAction Ignore | Stop-Process
$root = 'F:\GPT\STS2-Modding'
$td = (Resolve-Path "$root\Output\test095").Path
Copy-Item "$root\Projects\GeoMod\bin\Release\net9.0\GeoMod.dll" "$td\mods\GeoMod\GeoMod.dll" -Force
Set-Location $td
$env:APPDATA = "$td\profile"
$env:GEO_SMOKE = '1'; $env:MINT = '1'; $env:GEO_EVENTS = '1'
$log = "$td\mint$((Get-Date).Ticks).log"
$x = Start-Process -FilePath "$td\SlayTheSpire2.exe" -WindowStyle Hidden -WorkingDirectory $td `
  -ArgumentList '--headless','--force-steam=off','--log-file',$log -PassThru
if (!($x.WaitForExit(70000))) { $x.Kill(); throw '测试超时' }
Select-String -Path $log -Pattern '\[Mint\]|GeoTest.*failed|Exception|\[ERROR\]' | ForEach-Object Line |
  Where-Object { $_ -notmatch 'RID allocations|leaked|resources still|creature node' } | Select-Object -Last 40
```

- 预期结尾有 `[Mint] PASS`；其他开关见 `docs/WORKFLOW.md` §2.3（`GEO_TRIAL_TEST=1`、`GEO_MAP_REPRO=1`、`GEO_RENDER`、`STATUS_RENDER`、`ENEMY_RENDER`、`GEO_WHALE_RENDER`、`CHECK_ANCIENTS=1` 等）。
- `Output\test095\mods\wtw` 是兼容测试用的五条悟副本；`mods\BaseLib`、`mods\Loadout`、`mods\TheShame` 用于复现真实 A10 第三方地图界面环境。测完恢复。
- 测试日志中缺少画面节点、退出资源泄漏等属于已知无界面噪音；判定以最终 `PASS` 且无 `GeoTest failed` / 未预期异常为准。

### 部署与打包

```powershell
if (Get-Process SlayTheSpire2 -ErrorAction Ignore) { throw '先关闭游戏' }
$root = 'F:\GPT\STS2-Modding'
$dest = 'F:\SteamLibrary\steamapps\common\Slay the Spire 2\mods\GeoMod'
$backup = "$root\Output\backup-$(Get-Date -Format yyyyMMddHHmmssfff)"
Copy-Item -LiteralPath $dest -Destination $backup -Recurse
Copy-Item "$root\Output\GeoMod\GeoMod.dll","$root\Output\GeoMod\GeoMod.json","$root\Output\GeoMod\GeoMod.pck" $dest -Force
```

- GeoMod ZIP 顶层为 `GeoMod/`，含 `effects.json`、`GeoMod.dll`、`GeoMod.json`、`GeoMod.pck`；RaidenMod 与 HutaoMod ZIP 顶层分别为 `RaidenMod/`、`HutaoMod/`，各含同名 `.dll`、`.json`、`.pck`。部署后核对 `Output`（或 `dist`）与安装目录核心文件 SHA-256 一致。

### 自动更新 Mod（`GenshinUpdater`）与标准发版步骤

1. 各 Mod 的 `.csproj` `<Version>` 与 `<ModId>.json` `version` 对齐；`GeoMod` 必须 `GeoTest=False` 且通过 `Tests/check.cjs`；`RaidenMod` 通过 `check.cjs`；`HutaoMod` 通过 `audit.cjs`；新增 Mod 先完成 §3 第 10 条。
2. 用 `Tools/Release/publish.ps1` 生成 `schema_version: 2` 文件级增量产物。默认 `-GameDir`/`-RitsuDir` 指向 `E:\Steam\...`，活机须显式传 `F:\SteamLibrary\...`；也可先按 `docs/WORKFLOW.md` 编译后用 `-SkipBuild -StagingRoot <目录>`。先 `-DryRun` 核对 `manifest.json` 的版本、文件列表、`preserve_if_exists` 与 SHA-256。
3. 发 GitHub Release 时先传全部 `assets/*`、最后传 `manifest.json`（`gh` CLI 或 API/网页端）。`-SyncUrl https://sts2.zcsb.ltd` 可触发中转同步；`lighthouse` 也会定时拉取并上传 COS。检查 `/health` 的 `release_tag`、`cos_enabled: true`、`last_sync_ok: true` 及 `/manifest.json`。
4. 本轮未执行发版；线上仍为 `beta-20261218-02`。详见 `docs/UPDATER_DESIGN.md`、`docs/WORKFLOW.md`。

## 5. 多 AI 交接与同步规则

1. **只在 `F:\GPT\STS2-Modding` 的活源码上修改**（HutaoMod 首次入库前的原始工作在 `new-chat-15\work\HutaoMod`，现已整理到仓库 `Projects\HutaoMod`）。Codex、DSH、Claude 等目录里的副本都是交付/快照，不是主编辑目录；若必须先改副本，修改者负责合回并说明。
2. 修改前先看本文件顶部“最后更新”和关键文件时间戳，避免多个 AI 同时覆盖同一文件。涉及多文件时先备份。本机 `git` 不在全局 PATH（当前整理时使用工作区临时 MinGit）；不要假设可以随意 `git reset`。
3. 每次交付至少同步：
   - 新发布 ZIP 到 `C:\Users\admin\Documents\Codex\2026-12-18\new-chat-3\outputs\`（胡桃见 `new-chat-15\outputs\`）；
   - 变更源码到对应会话的 `work\changes-<版本>\`（保留相对路径）；
   - 更新后的 `AGENTS.md` 到活项目根、Codex 交接根、DSH 仓库根；
   - 更新后的实际安装目录（若本次需要部署）。
4. 交接时在“当前状态”写清：版本、改了什么、跑了什么测试、哪些没验证、下一步建议。不要只写“已修复”。
5. 不要仅凭“构建成功”宣称完成；至少跑 `Tests/check.cjs` / `Projects/RaidenMod/check.cjs` / `Projects/HutaoMod/audit.cjs` 和与改动相关的隔离测试。涉及阶段顺序、存档或第三方 Mod 兼容时，必须看真实日志并保留关键行。

## 6. 相关源码索引

- `Projects\GeoMod\GoldRoad.cs`：黄金屋 `GoldenHouseAct`、`GoldMap`、额外幕追加、动态末幕与去重。
- `Projects\GeoMod\GoldFoe.cs`、`GoldFx.cs`、`GoldRig.cs`、`GoldWhale.cs`、`DuelPose.cs`、`DuelJoints.cs`：黄金屋敌人、关节待机、特效与蓝鲸跃击。
- `Projects\GeoMod\TrialSeal.cs`、`TrialTest.cs`、`CampSeat.cs`：营火“试炼之契”及其隔离测试。
- `Projects\GeoMod\GoldTest.cs`、`RigTest.cs`、`Smoke.cs`、`Synergy.cs`：`#if GEO_TEST` 下的无界面回归/预览。
- `Projects\GeoMod\Main.cs`：模组入口；RitsuLib 注册、`StoryArt` / 商店 / 火堆补丁、`GoldRoad.Install()`。
- `Projects\GeoMod\Localization\acts.json`：黄金屋标题本地化键 `GEO_GOLD.title`。
- `Tests\check.cjs`：GeoMod 内容生成与包索引校验；`Output\test095`：隔离测试环境（不随发布 ZIP 分发）。
- `Projects\RaidenMod\Combat.cs`、`Status.cs`、`Events.cs`、`Shop.cs`、`EiRig.cs`、`MagatsuRig.cs`：核心战斗、状态、事件与立绘。
- `Projects\RaidenMod\DreamRoad.cs`、`DreamTest.cs`、`DreamRig.cs`、`DreamShogun.cs`、`DreamHands.cs`、`DreamHandsTest.cs`、`DreamConductor.cs`、`DreamStorm.cs`：须臾百梦短幕、三阶段 Boss、机械手与测试；`halo.cjs`、`dream.cjs` 生成对应资源。
- `Projects\HutaoMod\Main.cs`、`Cards.cs`、`Resolve.cs`、`Life.cs`、`Veil.cs`、`Keepsakes.cs`、`Visits.cs`、`Rig.cs`、`Motion.cs`、`PlumFx.cs`：胡桃核心逻辑、半血/蝶隐与表现。
- `Projects\HutaoMod\content.json`、`catalog.cjs`、`Catalog.cs`、`make.cjs`、`pack.cjs`、`audit.cjs`、`assets.ps1`、`build.ps1`：内容源、生成与校验管线；`verification.txt` 为隔离验证摘要。
- `Tools\Release\publish.ps1`：统一发版脚本；`docs\INDEX.md`：文档总入口。

## 7. 同步状态（本次维护时填写）

### 当前基线（2026-12-19 — Codex 当日工作整理入库）
- [x] `GeoMod 0.10.18`、`RaidenMod 0.8.7` 的 Codex 活源码已合入 `origin/main`；`GenshinUpdater 0.2.0`、文档体系与发版约束保留。
- [x] `HutaoMod 0.9.0` 源码首次加入 `Projects\HutaoMod`，并完成 `Tools/Release/publish.ps1` 登记与 `build.ps1` 补充。
- [x] `AGENTS.md`、`README.md`、`Projects/RaidenMod/README.md`、`Projects/HutaoMod/README.md` 与 `docs/*` 已按当前源码版本与验证范围更新。
- [x] 本轮未发布新 Release、未更新自动更新清单（线上仍为 `beta-20261218-02`）。
- [ ] 下一步：实机验收清单见 `docs/PROGRESS.md` §4.2；确认后再按 `docs/WORKFLOW.md` 发版（HutaoMod 是否设为 `required: true` 发版前请确认）。
