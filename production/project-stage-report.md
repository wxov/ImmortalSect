# 项目阶段分析 — ImmortalSect

> 生成方式：`project-stage-detect` 工作流（只读扫描 + 与创意总监对齐）。
> 扫描范围：`Assets/`、`Data/`、`ProjectSettings/`、`Packages/`、项目根。
> **未验证项**：编译、构建、运行时表现、存档兼容、热更链路——见文末「附录 B」。原因见附录 C。

---

## 一、结论

**当前阶段：阶段 5「实现」（Implementation）中段。**

**应进入的下一步：不是继续无记录地铺功能，也不是阶段 6/7，而是「补票 + 立基线」后正式接上阶段 4 的冲刺编排。**

一句话判断：这是一个**工程与管线超前、设计与质量流程缺席**的项目。代码已经是生产期体量，但阶段 1／2／4／6 的产物为零，所以每加一个系统的成本正在复利上涨。

已由创意总监拍板：**采用方案 A「补票 + 立基线，再冲刺」**（见第五节）。

---

## 二、判断依据

### 2.1 已过门的设置类产物（阶段 0）

| 项 | 证据 | 判断 |
|---|---|---|
| 引擎与版本 | `ProjectSettings/ProjectVersion.txt` → `6000.0.82f1` | 已锁定 |
| 数据驱动 | `Data/Excel/` 13 张源表 → `Data/Config/*.json` + `*.bin` → `Assets/Gen/Config/` 13 个生成表 | 已落地，符合「数值不进代码」 |
| 本地化 | `Data/Excel/9901_Localization_多语言表.xlsx`、`GameBoot._language`（zhCN／zhTW／enUS）、`Framework/UI/UILocale.cs` | 已落地（3 语言） |
| 发行管线 | Addressables（`Editor/AddressablesBuild.cs`）+ HybridCLR 热更（`Editor/HotUpdate/HybridCLRBuild.cs`） | 已搭建，热更程序集版本 `1.2.0` |
| 工程约定文档 | `AGENTS.md`、`docs/`、`production/stage.txt` | **缺失** |

### 2.2 规模与架构已越过原型阈值

阶段检测的启发式阈值是「10+ 源文件 = 生产」，实际远超：

- **运行时脚本 116 个**（`Assets/Scripts/`）、**编辑器工具 19 个**（`Assets/Editor/` + `Assets/Scripts/Editor/`）、**生成配表 13 个**（`Assets/Gen/Config/`）
- 架构分层：LeoECS Lite + 自建 `Core/Ecs`、`Core/Hfsm`、`Core/Events`（EventBus）、`Core/Service`（ServiceLocator）、`Core/Config`（Schema/Repository/Binary）
- 纯逻辑门面 `Game/GameState.cs`：表现层只经它与 EventBus 交互（可单测的设计意图明确）
- **9 个 ECS 系统**挂载：弟子 `DiscipleSystem`、建筑 `BuildingSystem`、工单 `WorkOrderSystem`、境界 `RealmSystem`、生产 `ProductionSystem`、灵兽 `BeastSystem`、任务 `QuestSystem`、事件 `EventSystem`、引导 `GuideSystem`
- 独立解算：`Game/Combat/CombatResolver.cs`（战斗）、`MagicTideResolver.cs`（天劫／灵气潮）
- 六边形世界：`Game/World/WorldMap.cs` + `Game/Systems/HexMapSystem.cs`（半径 24，相机裁剪 + 对象池流式生成）

### 2.3 UI 与游戏流程已是一条完整竖切片

**19 个 UI 控制器**（`Assets/Scripts/HotUpdate/UI/`）+ `Framework/UI` 的 MVC／面板／列表／主题／多语言组件，组成：

主菜单 → 新游戏设置（难度／灵根／资质／种子）→ 读档（`SaveSlots`）→ HUD → 弟子／建筑／招募／工单／建造／任务／世界地图／仓库／主角／引导／设置／暂停 → 确认弹窗／提示层。

存档、语言切换、配置热更后重建 `GameState`（`Framework/GameBoot.cs`）均已实现。

### 2.4 反向证据：为什么不是原型期，也不是打磨期

**不是原型期**：热更程序集 `1.2.0`、Addressables 打包、存档槽兼容、三语言资源映射、纯 C# 控制器 + 编辑器预生成 prefab——这是「准备长期维护」的姿态，不是一次性验证代码。

**不是打磨期**：
- 美术仍是占位：`Presentation/Scene/SectAssets.cs:9` 自述「免费 CC0 占位美术加载器」；`DownloadedAssets/` 内是 KayKit 免费包
- 仅 1 个场景：`Assets/Scenes/SampleScene.unity`
- 纵深未完成：`Game/GameConfig.cs:4` 自述「M0 占位配置」；`Game/Systems/BuildingSystem.cs:9` 写「升级在 M2」
- 质量保障为零：无 `Assets/Tests`、无自建 `.asmdef`（仅第三方包有）、无任何测试

### 2.5 结构性缺口

- `design/`、`docs/`、`production/`、`tests/` 四个目录均不存在；除第三方 LICENSE 外，全项目 **0 个 `.md` 文档**
- 项目根、上级、上上级均**未发现 `.git`**（`D:\Projects\Unity\ImmortalSect\.git`、`D:\Projects\Unity\.git`、`D:\Projects\.git` 都不存在）；根目录只有 `.merkle-snapshot.json`（某工具的 3 文件缓存快照，与版控无关）
- 单体程序集：`.cs` 全在 `Assembly-CSharp`，无模块边界，也无测试程序集

---

## 三、阶段完整性对照

| 阶段 | 应有产物 | 实际 | 状态 |
|---|---|---|---|
| 0 设置与配置 | 引擎锁定、包、数据管线、工程约定 | 引擎/包/数据管线齐；约定文档缺 | 基本通过 |
| 1 构思与概念 | `game-concept.md`、`game-pillars.md` | 无（概念只活在代码与命名里） | **0%** |
| 2 预制作与设计 | `systems-index.md`、GDD、数值设计 | 无 | **0%** |
| 3 原型与验证 | 原型 + 原型报告 | 竖切片事实存在，无报告 | 事实通过、记录缺失 |
| 4 制作冲刺 | 里程碑、sprint、范围控制 | 无（仅注释里的 M0／M2） | **0%** |
| 5 实现 | 系统与表现层 | 19 UI 控制器／9 系统／13 配表／116 脚本 | 广度 ~60%，纵深未定 |
| 6 测试与 QA | 测试代码、手测卷宗、缺陷库 | 无 | **0%** |
| 7 打磨 | 性能预算、资产预算、美术完成度 | 占位美术 | 未进入 |
| 8 本地化与无障碍 | 字符串表、注入流程 | 3 语言管线在，但仅为管线本身 | 部分前置 |
| 9 发布与上线 | 商店、认证、构建矩阵 | 构建脚本在，未验证 | 未进入 |
| 10 上线后运营 | 热更／补丁流程 | 热更链路在，未验证 | 未进入 |

---

## 四、已确认事实与待确认项

### 4.1 创意总监已确认（本次会话）

1. **设计文档从来没有维护过** → GDD／系统索引需要完全反推，不能「找回来」
2. **版本控制使用 git** → 但扫描未发现 `.git`（项目根／上一级／上两级），需按 D2 澄清
3. **CC0 占位美术是临时的，等待替换** → 美术替换是计划内工作流，不是最终风格

### 4.2 待确认项（阻塞或影响排期）

| 编号 | 问题 | 影响 |
|---|---|---|
| D1 | 美术风格与量级：低多边形（KayKit 风延续）／立绘＋图标 2D／三渲二？谁来产（外包／AI／采购）？ | 决定 `9501_ArtAsset_美术资产表` 的填法与阶段 7 预算 |
| D2 | git 仓库根在哪？若确实没有：现在初始化（含 `.gitignore` 排除 `Library/`、`Temp/`、`obj/`） | 无版控 = 无法安全重构，也无法出发布基线 |
| D3 | 可玩基线由谁跑：你在 Unity 里跑，还是我拿到 shell 权限后跑（见附录 C） | 决定第一阶段时序 |
| D4 | 项目是否为单人开发／是否会有外部贡献者 | 决定文档粒度（给新人看 vs 给未来的自己看） |

---

## 五、选定路线：方案 A「补票 + 立基线，再冲刺」

### 步骤 1 — 立基线（预计 0.5–1 天）

| 项 | 内容 |
|---|---|
| 做什么 | git 初始化（或定位既有仓库）+ `.gitignore` + 首次提交；在 Unity 里跑通「新档 → 建造 → 招募 → 生产 → 任务 → 读档」全链路；记录基线报告 |
| 产出 | `production/baseline/playable-baseline.md`（可玩范围、已知缺陷清单、复现步骤） |
| 验收标准 | ① 完整流程跑通一次，Console 无未处理异常；② 基线报告含 ≥12 条手测项，逐条注明 通过/失败/未测；③ `git log` 至少 1 次提交且 `Library/` 未被跟踪 |
| 风险 | 若编译不过或流程断，先转「修基线」而不是继续补文档 |

### 步骤 2 — 补票（预计 1–2 天）

| 项 | 内容 |
|---|---|
| 做什么 | `map-systems` 反推系统索引；`reverse-document` 出核心 GDD；补 `game-concept.md` 与支柱 |
| 产出 | `design/gdd/systems-index.md`、`design/gdd/game-concept.md`、`design/gdd/game-pillars.md`、核心 3–5 份系统 GDD（建议优先级：宗门经营闭环／弟子与职业／六边形世界与建造／战斗与天劫／任务与引导） |
| 验收标准 | ① 索引里每个系统带 归属层／实现状态（已实现/部分/未实现/占位）／依赖／验收标准；② 每份 GDD 覆盖 概述／规则／数据表映射（指向 `Data/Excel` 表号）／边界情况／验收标准；③ 索引与代码一致：抽查 9 个 ECS 系统全部在索引中，且状态与实际代码相符 |
| 风险 | 反推容易写成「代码复述」；要求每份 GDD 至少指出 1 处「代码当前行为与设计意图不一致」的地方，否则视为未认真审 |

### 步骤 3 — 立闸并开冲（预计 0.5 天）

| 项 | 内容 |
|---|---|
| 做什么 | `gate-check` 出阶段复核并写 `production/stage.txt`；`sprint-plan` 出第一个冲刺；试点 Unity Test Framework（从无 Unity 依赖的纯逻辑起：`HexMapSystem`、`GridSystem`、`CombatResolver`） |
| 产出 | `production/sprints/sprint-01.md`、`tests/` 测试程序集骨架 + 首批用例 |
| 验收标准 | ① 冲刺任务 100% 带验收标准；② ≥1 个测试程序集可被 Test Runner 发现，≥3 个用例全绿；③ `production/stage.txt` 内容为 `production` |
| 之后 | 进入阶段 5 正常迭代：每个功能 = 设计条目 → 实现 → 验收 → 测试 |

### 为什么不做方案 B／C

- **方案 B（先立可玩基线、文档后置）**：文档继续漂移，往后只能靠读代码维护，我已读到「注释自述 M0 占位」与「热更 v1.2.0」并存的矛盾——这种信息只能靠反推澄清，越晚越贵。
- **方案 C（按原型处理）**：严重低估已有资产（116 脚本 + 19 UI 控制器 + 热更 1.2.0 + 13 配表管线），会误导成重写。

---

## 六、差距清单（按处理顺序）

| 编号 | 差距 | 处理阶段 | 负责层 |
|---|---|---|---|
| G0 | 无版本控制（与「用 git」的口述冲突） | 步骤 1 | 技术总监 |
| G1 | 无系统索引与 GDD，设计从未成文 | 步骤 2 | 游戏设计师／叙事 |
| G2 | 无验收基线、无测试 | 步骤 1 + 3 | QA 主管 |
| G3 | 无里程碑与冲刺文档（M0／M2 只存在于注释） | 步骤 3 | 制作人 |
| G4 | 美术占位待替换，风格与来源未定 | 步骤 2 决策 → 阶段 7 执行 | 美术总监 |
| G5 | 缺工程约定文档（`AGENTS.md`／工作流／阶段文件） | 步骤 3 | 制作人 |
| G6 | 单体程序集，无模块与测试边界 | 步骤 3 起逐步 | 主程序 |

---

## 附录 A：扫描覆盖

- 读取：`ProjectSettings/ProjectVersion.txt`、`Framework/GameBoot.cs`、`Game/GameState.cs`、`HotUpdate/GameMain.cs`、`Data/Config/Building.json` 等
- 枚举：`Assets/Scripts/**/*.cs`（116）、`Assets/Gen/Config/*.cs`（13）、`Assets/Editor` 与 `Assets/Scripts/Editor`（19）、`Data/**`（13 xlsx + 26 json/bin）、`Assets/Scenes/*.unity`（1）、`**/*.asmdef`（仅第三方包）
- 检索：`TODO|FIXME|HACK|未实现|占位|临时方案|待补` → 8 处命中，均为「占位美术」「M0 占位配置」「建造占位」等阶段标记，无未标注的技术债注释

## 附录 B：未验证项

| 项 | 状态 | 影响 |
|---|---|---|
| 编译是否通过 | 未验证 | 基线可信度 |
| 构建（Windows／Android）是否成功 | 未验证 | 阶段 9 前置 |
| 完整流程是否可玩通 | 未验证 | 步骤 1 的核心验收 |
| 存档兼容与热更链路 | 未验证 | 版本迭代风险 |
| 性能（世界地图流式生成、ECS 规模） | 未验证 | 阶段 7 预算 |

## 附录 C：本次检测的权限限制

shell 命令无法执行，因此 git 历史、代码行数统计、编译与构建验证均未进行。错误原文：

```
sandbox-local: windows-acl workspace grant failed: Win32Error: SetNamedSecurityInfoW failed (Win32 5):
grantWrite(D:\Projects\Unity\ImmortalSect)
```

缺的是该目录的写权限授予（命令一次都未执行，非命令失败）。两条可选路径：跑一次权限诊断修复脚本（修改该目录的 Windows 文件权限，需批准），或将本会话切到「完全权限」临时继续。修好后可补齐附录 B 中的全部验证项。

---

## 维护说明

- 阶段文件：`production/stage.txt`（由 `gate-check` 写入；存在时优先于自动检测）
- 重新检测：`project-stage-detect`
- 本报告下次更新时机：步骤 1 完成后（基线可信度提升）与每道阶段门之后
