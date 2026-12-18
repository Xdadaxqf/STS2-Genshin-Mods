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
