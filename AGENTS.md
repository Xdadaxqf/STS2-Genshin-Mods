# 多 AI 协作公共说明（GeoMod / 钟离 Mod）

> 本文件是所有 AI 助手（Codex、DeepSeek Harness、Claude、Gemini 等）的共同入口。开始修改、构建或部署前请先读完；交接时请更新“当前状态”和“同步状态”。项目全量文档体系（索引、架构、进展、流程、审查与缺陷）见 [docs/INDEX.md](docs/INDEX.md)。最后更新：2026-12-18（Asia/Shanghai）。

## 1. 唯一事实来源与目录

- **活项目根目录（在这里改代码）**：`F:\GPT\STS2-Modding`
- **C# 源码**：`F:\GPT\STS2-Modding\Projects\GeoMod`
- **构建产物（不直接手改）**：`F:\GPT\STS2-Modding\Output\GeoMod`
- **当前发布压缩包**：`F:\GPT\STS2-Modding\Output\GeoMod-0.10.8.zip`（包内顶层目录为 `GeoMod/`；上一已部署校验归档为 `GeoMod-0.10.7.zip`）
- **实际安装目录**：`F:\SteamLibrary\steamapps\common\Slay the Spire 2\mods\GeoMod`
- **游戏本体**：`F:\SteamLibrary\steamapps\common\Slay the Spire 2`
- **RitsuLib 依赖**：`F:\SteamLibrary\steamapps\workshop\content\2868840\3747602295`（本机为 0.6.23；构建引用 0.114.0 ABI 兼容层）
- **五条悟 Mod（兼容对象）**：`F:\SteamLibrary\steamapps\workshop\content\2868840\3804825446`（`wtw.dll`、`wtw.pck`、`wtw.json`）
- **隔离测试环境**：`F:\GPT\STS2-Modding\Output\test095`（内含游戏副本、测试档、`mods\GeoMod`、`mods\Ritsu`，以及为第三方兼容测试复制的 `mods\wtw`、`mods\BaseLib`、`mods\Loadout`、`mods\TheShame`）
- **Codex 会话目录**：`C:\Users\admin\Documents\Codex\2026-12-18\new-chat-3`
  - 交付包放 `outputs\`
  - 工作文件、源码同步快照放 `work\`
- **DSH 默认工作区仓库**：`C:\Users\admin\Documents\deepseek-harness\default-workspace\STS2-Genshin-Mods`
  - 这是较早的公开仓库快照（GeoMod 约 0.9.7），**不是当前活版本**；不要在未确认的情况下把它当最新源码。
  - 公共说明文件在活项目根、Codex 会话根、DSH 仓库根各放一份，内容保持一致；活项目根那份是主版本。

## 2. 当前状态（2026-12-18）

- 当前版本：GeoMod **0.10.8**、RaidenMod **0.7.1**、**GenshinUpdater `0.2.0`**（自动更新门禁 Mod，零 `RitsuLib` 依赖）。各模组的 `.csproj` `<Version>` 与 `<ModId>.json` `version` 必须一致。
- **自动更新体系已上线并实测通过（`beta-20261218-02`，`schema_version: 2`）**：客户端 `Projects/GenshinUpdater` 启动时全屏强制校验所有受管 Mod 文件级 SHA-256（未变动的 `.pck` 自动跳过 0 流量），主站 `https://sts2.zcsb.ltd/manifest.json` 实时签发腾讯云 COS 私有桶 5 分钟预签名链接（实测 73.9~89.2 Mbps），`lighthouse` 自动兜底并回退 GitHub Release；详见 [docs/UPDATER_DESIGN.md](docs/UPDATER_DESIGN.md)。
- **0.10.8** 新增 `EventArt/*.png`（6 张宽幅事件背景：`Bell`、`Dial`、`Kiln`、`Ledger`、`MintVault`、`NorthBank`）、`StoryArt.cs`（`NEventLayout.SetEvent` 全出血适配补丁）及 `EventPreview.cs` 预览入口；`Tests/check.cjs` 已纳入 6 张宽幅事件背景尺寸与唯一性校验。尚待实机验证不同分辨率窗口缩放与 5 选项排版。
- **0.10.7** 黄金屋五名敌人新增待机呼吸、衣摆、受击、蓄力、近战位移、施法及逐段攻击特效。EnemyScore.cs 处理时间，EnemyPoses.cs 处理六张动作图集与脚底锚点，EnemyEffects.cs 绘制特效。公子第一阶段 FLASH 和 SURGE 用 GoldArt/lance.png 的凝固态细长双头枪，RiverSpear.cs 仅在挥动路径添加短水线与飞沫。用户明确要求避免粗大水流覆盖枪体。保留原鲸鱼和转阶段机制。
- 0.10.7 已完成 Tests/check.cjs、五名敌人36个行动取样与回位、test095 含五条悟的 [Mint] PASS、预览渲染1097帧及正式安装包校验。日志关键行保存在 work/changes-0.10.7/Tests/verified.txt。安装前备份 backup-20261218082252286。预览入口用 ENEMY_RENDER=1、GEO_RENDER 和 ENCODE_PATH。未完整手打或实机联机，下一步关注多目标时的特效位置和连击节拍。无界面测试有缺少动画节点与退出资源警告。
- **0.10.6** 移除黄金屋敌人头顶自定义标签。GoldFoe.States 与 Meter.BadgeRow 提供13个状态图标和实时悬停信息，minticons.cjs 生成图标和文本。转阶段独立显示无敌图标，保持不可选中。战斗台词使用原版 NSpeechBubbleVfx，邀请投票继续用选择窗口。
- **0.10.5** GoldWhale 与 TideBody 改用动态脊柱、胸鳍、尾鳍和水面裁切，动画1.78秒，命中点68%。已验证18组运动参数。
- 0.10.6 通过 Tests/check.cjs、test095 的 [Mint] PASS、定海印60→45→虚脱、STATUS_RENDER=1 配合 GEO_RENDER 的 FoePreview 图标与悬停检查、正式安装哈希与 ZIP 解压检查。备份 backup-20261218062348592。无界面测试仍有缺少战斗节点的动画日志和退出资源警告。尚未实机联机，下一步请观察多人战斗气泡位置与转阶段悬停。
- 游戏/依赖基线：游戏 0.115.0，RitsuLib 0.6.23，.NET 9，Windows。
- **本次兼容修复已部署到游戏目录并打包**：
  - 新增独立注册阶段 `GoldenHouseAct`（RitsuLib 注册 ID：`GEO_MOD_ACT_GOLDEN_HOUSE_ACT`，`[RegisterAct]`，`Index => -1`，`IsDefault => false`）。
  - 钟离第四层“黄金屋”不再通过克隆上一阶段生成，避免五条悟 Mod 的 `is ShinjukuAct` 补丁把黄金屋误判成新宿并覆盖地图/事件。
  - 邀请条件 `GoldRoad.CanOfferInvitation` 使用**动态列表长度**：只在当前阶段是 `Acts.Count - 1`（最后一个非黄金屋阶段）、房间为首领房且队中有 `Warden` 时触发。
  - `GoldRoad.Append` 把任何旧的黄金屋实例排除后，将新的 `GoldenHouseAct` 加到 `RunState.Acts` 的末尾。
  - `GoldRoad.Active` / `Title` 按 `DuelGold` 首领或 `GoldenHouseAct` 类型识别，不再硬编码 `CurrentActIndex == 3 && Acts.Count == 4`。
  - **0.10.2 修复 A10 黑屏**：A10 第三幕有双首领，地图界面缓存 `_secondBossPointNode`；五条悟的新宿地图没有第二首领，原版 `NMapScreen.SetMap()` 没清空该字段，留下指向已释放节点的引用。下一幕进入黄金屋时它再次 `QueueFreeSafely` 旧引用，抛 `ObjectDisposedException`，切幕停在淡出黑屏。`GoldRoad.ResetStaleMapNodes` 作为 `NMapScreen.SetMap` 前缀补丁，在清理前把已失效的 `_bossPointNode` / `_secondBossPointNode` / `_startingPointNode` 置空（有效引用不动）。
  - **0.10.3 卡牌调整**：地心生成的升岩、守玉在 `cards.tsv` 中增加 `exhaust ethereal`，若当回合未打出会在回合结束消耗，若打出也进入消耗堆，不会落入弃牌堆被之后抽回；寻星（蓝色罕见技能牌，原输入常写作“寻心”）移除 `exhaust`，升级从抽3张改为抽5张，岩能仍为4/6。
  - **0.10.4 公子第三阶段蓝鲸动画**：`WHALE` 不再走旧 `GoldRig` 挂在公子身后的静态 `ZIndex=-1` 精灵；`GoldFx.Cue` 在真实 `WHALE` 攻击时改走 `GoldWhale.cs` 的 `WhaleStrikeFx.Play`。它在 NCombatRoom 屏幕空间 ZIndex=16 绘制：从屏幕右缘外以朝左的鲸鱼素材跃入，沿抛物线升到高点后俯冲至目标，约在总时长 68% 时结算砸击（与原 Hit/伤害调用顺序一致），随后水花、冲击波、粒子与淡出；震屏/落地声仍调用 `HeartLogic.MintImpact`。
- **已自动化验证的关键结果**：
  - 无五条悟：原版三层 → 钟离黄金屋，原有黄金屋测试继续通过。
  - 真实五条悟 Mod 加载时：默认阶段列表末尾为 `… > 新宿 > 黄金屋`；五条悟阶段地图仍是 `ShinjukuMap`，黄金屋地图是 6 行 `GoldMap`；`[Mint] PASS`。
  - 保存/读取黄金屋阶段、黄金屋房间生成、邀请不重复触发均有测试覆盖。
  - 0.10.2 额外加入 `TheShame`、`Loadout`、`BaseLib` 测试副本；回归日志包含 `[GeoMod] map: cleared stale second boss node` 与 `[Mint] stale A10 second-boss node cleared`，且总测试 `[Mint] PASS`。
  - 0.10.3 全量协同/卡牌扫描通过：`174 runs 0 mismatches 99 combo passes`，`Tests/combo.txt` 无 FAIL/ERROR；升岩、守玉的 `exhaust`/`ethereal` 与寻星普通抽3/升级抽5均单独断言通过。
  - 0.10.4 已用 `GEO_RENDER` + `GEO_WHALE_RENDER=1`（测试构建，窗口模式）渲染 93 帧并人工检查：右侧以头部先入、空中上浮、俯冲覆盖目标、冲击帧和退场均可见；预览在 `Output\whalePreview\`（`contact.png`、`whale_strike.mp4`、`whale_strike.gif`、`whale000.png`…）。已有 `MINT=1` 黄金屋无界面回归仍为 `[Mint] PASS`。**尚未由真人完整打一次第三阶段鲸鱼攻击看实时帧率和最终位置，需实机确认。**
- **尚未验证 / 不要过度承诺**：
  - 尚未由真人从新宿首领战一路手打到黄金屋通关的完整 UI 流程。
  - 尚未验证联机模式、多个额外层数 Mod 的任意组合、其他第三方 Mod 对 `RunManager.EnterNextAct` / `RewardsCmd.GenerateForRoomEnd` 的额外改写。
  - 无界面测试中 `Invite` 因 `DisplayServer.GetName() == "headless"` 会跳过真实 UI 弹窗；测试分别覆盖了 `CanOfferInvitation`、`Append`、地图、`Vote` 的 UI 点击，而不是整段过场动画。

## 3. 不要破坏的约束

1. **阶段索引必须动态判断**。禁止再引入固定的 `Acts.Count == 3/4` 或 `CurrentActIndex == 2/3` 来判断黄金屋或邀请时机。
2. **黄金屋必须是独立阶段类型 `GoldenHouseAct`**。不要退回 `ActModel.FromSave(s.Act.ToSave())` 克隆上一阶段；否则会被五条悟补丁按类型误伤，并造成存档中两个阶段共用同一模型 ID。
3. 黄金屋必须是 `RunState.Acts` 的**最后一个元素**。若调用 `Append`，它会把旧黄金屋移出再追加到末尾。
4. **不要删除 `ResetStaleMapNodes` 对 `NMapScreen.SetMap` 的前缀补丁**。没有它时，A10 下“双首领幕 → 无第二首领的其他 Mod 幕 → 黄金屋”会在原版地图界面清理旧节点时黑屏。
5. `DuelGold` / `GoldEncounter` 继承 `IModEncounterActValidity.IsValidForAct => false`，不要把它们放进普通/共享遭遇随机池；测试会检查阶段遭遇池未被污染。
6. 不要手改生成物 `Catalog.g.cs`、`Localization\*.json`；修改 `cards.tsv`、`items.tsv`、`encounters.json`、`terms.json` 等源后运行 `generate.cjs`。
7. `#if GEO_TEST` 下的 9 个测试/预览文件（`GeoMod.csproj` 排除列表：`Smoke.cs`、`Synergy.cs`、`GoldTest.cs`、`EventChecks.cs`、`UpgradeTest.cs`、`RigTest.cs`、`EnemyPreview.cs`、`EventPreview.cs`、`FoePreview.cs`）只用于 `GeoTest=True` 测试构建；正式 `GeoTest=False` 不得带入测试入口。
8. 部署前必须确认 `SlayTheSpire2` 进程已关闭。不要删除已安装目录的 `.geo-managed` 标记或覆盖用户本地 `effects.json`；部署只覆盖 `GeoMod.dll`、`GeoMod.json`、`GeoMod.pck`。
9. 不要修改五条悟 Mod 的文件；兼容应由钟离 Mod 侧负责。
10. **【硬约束】新增 Mod 包必须同步修改发版脚本与文档**：`GenshinUpdater` 客户端与 `Tools/UpdaterServer` 中转服务端均为 `manifest.json` 清单驱动，新增 Mod 时**无需修改**客户端或服务端代码；但**必须**同步修改 `Tools/Release/publish.ps1` 的全部 7 处登记点：
    1. `$supportedMods` 白名单（L387）与默认 `$Mods` 列表（L388-392）；
    2. `Get-ModProjectDir`（L90-98）与 `Get-ModFileNames`（L100-108）；
    3. `Get-PreserveFiles`（L110-118，供 schema v1）与 **`Test-PreserveIfExists`（L120-123，供 schema v2 生成 `preserve_if_exists`）**；
    4. `Resolve-ArtifactFiles` 的候选产物目录 switch（L274-296）；
    5. 构建 switch（L489-493），以及按需补充内容校验入口 `Invoke-ContentChecks`（L228-253）与元数据校验 `Read-ModMetadata`（L154-167）；
    6. 若新 Mod 需设为可选（`required: false`），需同步将 `publish.ps1` L549/L566 中当前硬编码的 `required = $true` 改为按 Mod 查表；
    7. 同步更新 `README.md`、`docs/ARCHITECTURE.md`、`docs/WORKFLOW.md`、`docs/HANDOFF.md`。未登记的新 Mod 将无法进入自动更新分发链路。
11. **【硬约束】发版与安全边界**：严禁将腾讯云 COS 密钥、GitHub Token、Webhook/Admin Token 或代理订阅链接写入仓库代码、文档或提交记录；所有发版必须通过 `Test-PreserveIfExists`（v2）保护分发配置文件（`effects.json`、`updater.json` 及新 Mod 同类配置），本地标记文件（如 `.geo-managed`）在 v2 不列入分发清单、在 v1 通过 `Get-PreserveFiles` 保护，绝不覆盖。

## 4. 本机已验证的命令（Windows PowerShell 5.1 可用）

> `build.ps1` 在本机 PowerShell 5.1 直接运行时，可能因脚本/中文路径的 UTF-8 解码问题在 `extract.ps1` 报错；如用 PowerShell 7 可尝试 `./build.ps1`。仅改 C# 时无需重跑音频提取/图集，直接执行下列步骤即可。若改了生成源，务必先跑 Node 生成和校验。

```powershell
$root = 'F:\GPT\STS2-Modding'
$dotnet = "$root\Tools\dotnet\dotnet.exe"
$env:DOTNET_ROOT = "$root\Tools\dotnet"
$env:Path = "$env:DOTNET_ROOT;$env:Path"
$node = 'C:\Users\admin\.dsh\dsh-runtimes\dsh-primary-runtime\dependencies\node\bin\node.exe'

# 1) 仅当改了 cards.tsv / items.tsv / encounters.json / *.cjs 等生成源
Set-Location "$root\Projects\GeoMod"
& $node generate.cjs
if ($LASTEXITCODE) { exit 1 }
& $node ../../Tests/check.cjs
if ($LASTEXITCODE) { exit 1 }

# 2) 测试构建（含 GoldTest）
& $dotnet build -c Release '-p:GeoTest=True' -v:q
if ($LASTEXITCODE) { exit 1 }

# 3) 正式构建与暂存（不含测试代码）
& $dotnet build -c Release '-p:GeoTest=False' -v:q
if ($LASTEXITCODE) { exit 1 }
$bin = "$root\Projects\GeoMod\bin\Release\net9.0"
$out = "$root\Output\GeoMod"
Copy-Item "$bin\GeoMod.dll" "$out\GeoMod.dll" -Force
Copy-Item "$root\Projects\GeoMod\GeoMod.json","$root\Projects\GeoMod\GeoMod.pck","$root\Projects\GeoMod\effects.json" $out -Force
```

### 跑全套无界面黄金屋测试

```powershell
# 先确认上一轮无遗留进程
Get-Process SlayTheSpire2 -ErrorAction Ignore | Stop-Process

$root = 'F:\GPT\STS2-Modding'
$td = (Resolve-Path "$root\Output\test095").Path
# 把测试构建的 DLL 放进隔离环境（测试环境已有 Ritsu、GeoMod、wtw）
Copy-Item "$root\Projects\GeoMod\bin\Release\net9.0\GeoMod.dll" "$td\mods\GeoMod\GeoMod.dll" -Force
Set-Location $td
$env:APPDATA = "$td\profile"
$env:GEO_SMOKE = '1'
$env:MINT = '1'
$env:GEO_EVENTS = '1'
$log = "$td\mint$((Get-Date).Ticks).log"
$x = Start-Process -FilePath "$td\SlayTheSpire2.exe" -WindowStyle Hidden -WorkingDirectory $td `
  -ArgumentList '--headless','--force-steam=off','--log-file',$log -PassThru
if (!($x.WaitForExit(70000))) { $x.Kill(); throw '测试超时' }
Select-String -Path $log -Pattern '\[Mint\]|GeoTest.*failed|Exception|\[ERROR\]' | ForEach-Object Line |
  Where-Object { $_ -notmatch 'RID allocations|leaked|resources still|creature node' } | Select-Object -Last 40
```

- 预期结尾有 `[Mint] PASS`；含五条悟时应能看到类似：
  `[Mint] real default acts 暗港 > 巢穴 > 荣耀 > 新宿 > 黄金屋 | other map ShinjukuMap | gold map 6`
  （前三个名称会随种子/解锁变化，关键是 `新宿 > 黄金屋` 和两个地图名称）。
- `Output\test095\mods\wtw` 是兼容测试用的五条悟副本；`mods\BaseLib`、`mods\Loadout`、`mods\TheShame` 用于复现真实 A10 第三方地图界面环境。要测“纯原版三层”，可临时重命名 `wtw` 等额外 Mod 目录再跑同一测试；测完恢复。
- `GEO_MAP_REPRO=1` 会改跑 `GoldTest.MapRepro` 的连续切幕脚本；它用于检查阶段地图类型（真实界面节点需在带窗口运行并另行验证）。
- 测试日志中 `Attempted to play animation ... creature node doesn't exist` 是原有无界面测试噪音，只要最终 `PASS` 且 `GeoTest failed` 不出现即可；不要把资源泄漏退出日志误判为功能失败。

### 部署与打包

```powershell
# 部署前关闭游戏
if (Get-Process SlayTheSpire2 -ErrorAction Ignore) { throw '先关闭游戏' }
$root = 'F:\GPT\STS2-Modding'
$dest = 'F:\SteamLibrary\steamapps\common\Slay the Spire 2\mods\GeoMod'
$backup = "$root\Output\backup-$(Get-Date -Format yyyyMMddHHmmssfff)"
Copy-Item -LiteralPath $dest -Destination $backup -Recurse
Copy-Item "$root\Output\GeoMod\GeoMod.dll","$root\Output\GeoMod\GeoMod.json","$root\Output\GeoMod\GeoMod.pck" $dest -Force
```

- 发布 ZIP 结构固定为 `GeoMod/effects.json`、`GeoMod/GeoMod.dll`、`GeoMod/GeoMod.json`、`GeoMod/GeoMod.pck`；新版压缩包名随版本号更新。
- 正式部署后核对 `Output\GeoMod` 与安装目录三个文件的 SHA-256 一致。

### 自动更新 Mod（`GenshinUpdater`）与标准发版步骤

1. **发版前置核对**：
   - 各改动 Mod 的 `.csproj` `<Version>` 与 `<ModId>.json` `version` 完全对齐（若改动 `GenshinUpdater`，还需同步 `Projects/GenshinUpdater/Main.cs` 的 `Version` 常量）。
   - `GeoMod` 必须以 `GeoTest=False` 正式模式编译，严禁带入 `#if GEO_TEST` 测试代码；且已通过对应静态/回归校验。
   - 若本次包含**新增 Mod 包**，必须先按 §3 第 10 条完成 `Tools/Release/publish.ps1` 的全部登记点。
2. **生成 `schema_version: 2` 文件级增量发布产物**：
   - 注意：`publish.ps1` 默认 `-GameDir` / `-RitsuDir` 指向 `E:\Steam\...`，活机（`F:\SteamLibrary\...`）运行时须显式传参；另 `Projects/RaidenMod/build.ps1` 暂不透传 `GameDir`/`RitsuDir`（默认 `F:\...`），在非 `F:\` 机器建议先按 `docs/WORKFLOW.md` §3.1 显式编译，再通过 `-SkipBuild -StagingRoot <暂存目录>` 打包。
   ```powershell
   # 示例：先 DryRun 本地核对（按当前机器替换 GameDir / RitsuDir，或使用 -SkipBuild -StagingRoot）
   ./Tools/Release/publish.ps1 -Channel beta -Tag beta-YYYYMMDD-NN `
     -GameDir 'F:\SteamLibrary\steamapps\common\Slay the Spire 2' `
     -RitsuDir 'F:\SteamLibrary\steamapps\workshop\content\2868840\3747602295' -DryRun
   ```
   核对 `Output\release\<Tag>\manifest.json` 中每个 Mod 的版本号、文件列表、`preserve_if_exists` 与 SHA-256 无误。
3. **发布 GitHub Release（资产先传、`manifest.json` 最后上传）**：
   - **方式 A（已安装并登录 `gh` CLI）**：去掉 `-DryRun` 直接运行 `publish.ps1`；脚本在 `-Channel beta` 下会自动附加 `--prerelease`，并按“先传全部 `assets/*`、最后传 `manifest.json`”顺序执行 `gh release create`；还可追加 `-SyncUrl https://sts2.zcsb.ltd -AdminToken <token>` 上传后立即触发中转同步。
   - **方式 B（未安装 `gh` CLI 时）**：用 `-DryRun` 生成本地产物后，通过 GitHub Releases API 或网页端创建对应 Tag 的 Release（Beta 通道勾选 Pre-release），先上传 `Output\release\<Tag>\assets\*`，**最后上传 `manifest.json`**。
4. **同步与端到端验收**：
   - `lighthouse` 节点（`sts2-updater.service`）默认每 5 分钟通过代理自动拉取最新 Release（或通过 `POST /admin/sync` / 重启服务即时同步），并经广州同地域内网上传至腾讯云 COS 私有桶。
   - 访问 `https://sts2.zcsb.ltd/health` 确认 `release_tag` 已切至新 Tag 且 `cos_enabled: true`、`last_sync_ok: true`；
   - 访问 `https://sts2.zcsb.ltd/manifest.json` 确认返回 `schema_version: 2`、`Cache-Control: no-store` 且每个文件条目均带 `path` / `file_name`、COS 预签名 `url` 与 `fallback_url`；
   - 本地无头回归或断网调试时，可临时设置环境变量 `STS2_UPDATER_BYPASS=1` 跳过客户端强制门禁（`headless` 与 `GEO_SMOKE=1` 已自动跳过）。

## 5. 多 AI 交接与同步规则

1. **只在 `F:\GPT\STS2-Modding` 的活源码上修改**。Codex、DSH、Claude 等目录里的副本都是交付/快照，不是主编辑目录；若必须先改副本，修改者负责合回并说明。
2. 修改前先看本文件顶部“最后更新”和关键文件时间戳，避免两个 AI 同时覆盖同一文件。涉及多文件时先做备份；本项目当前没有可依赖的 `git` 全局命令，不要假设能 `git reset`。
3. 每次交付至少同步：
   - 新发布 ZIP 到 `C:\Users\admin\Documents\Codex\2026-12-18\new-chat-3\outputs\`；
   - 变更源码到 `...\new-chat-3\work\changes-<版本>\`（保留相对路径）；
   - 更新后的 `AGENTS.md` 到三个公共位置；
   - 更新后的实际安装目录（若本次需要部署）。
4. 交接时在本文件“当前状态”写清：版本、改了什么、跑了什么测试、哪些没验证、下一步建议。不要只写“已修复”。
5. 不要仅凭“构建成功”宣称完成；至少跑 `Tests/check.cjs` 和与改动相关的无界面测试。涉及阶段顺序/存档/第三方 Mod 兼容时，必须看真实日志并保留关键行。

## 6. 相关源码索引

- `Projects\GeoMod\GoldRoad.cs`：黄金屋 `GoldenHouseAct`、`GoldMap`、邀请、追加、地图/房间/标题补丁。
- `Projects\GeoMod\GoldFoe.cs`、`GoldFx.cs`、`GoldRig.cs`：黄金屋敌人、首领、常规特效与立绘。
- `Projects\GeoMod\GoldWhale.cs`：第三阶段 `WHALE` 的屏幕空间跃击动画 `WhaleStrikeFx`（生产入口 `Play`，预览入口 `#if GEO_TEST Preview`）。
- `Projects\GeoMod\GoldTest.cs`：`#if GEO_TEST` 下的黄金屋全套无界面测试与阶段顺序回归测试。
- `Projects\GeoMod\Main.cs`：模组入口；初始化 RitsuLib 注册、`StoryArt` / 商店 / 火堆补丁、`GoldRoad.Install()`。
- `Projects\GeoMod\Localization\acts.json`：黄金屋标题本地化键 `GEO_GOLD.title`。
- `Tests\check.cjs`：内容生成与包索引校验。
- `Output\test095`：测试环境（不随发布 ZIP 分发）。

## 7. 同步状态（本次维护时填写）

### 当前基线（2026-12-18 — GeoMod `0.10.8` / RaidenMod `0.7.1` / GenshinUpdater `0.2.0`）
- [x] `GeoMod`（`GeoTest=False/True`）、`RaidenMod`、`GenshinUpdater` 均已在 `.NET 9.0.321` + 真实游戏 DLL 环境下编译通过（0 警告 0 错误）
- [x] 自动更新体系（`beta-20261218-02`、`schema_version: 2` 文件级增量 + 腾讯云 COS 私有桶 5 分钟动态预签名）已部署至 `lighthouse` 并通过端到端实测
- [x] 文档体系（`AGENTS.md`、`README.md`、`docs/*`）已对齐最新基线与新增 Mod 发版约束

### 历史记录（GeoMod `0.10.7` 活机归档）
- [x] `0.10.7` 源码已写入活项目 `F:\GPT\STS2-Modding\Projects\GeoMod`，通过 test095 黄金屋回归、五名敌人 36 个行动检查与 1097 帧预览
- [x] `GeoMod-0.10.7.zip` 与 `work\changes-0.10.7\` 已归档至 Codex 交付目录

