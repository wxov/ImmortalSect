# UI 预制体清单

> 自动生成：2026-11-25 06:49 · 生成器：`Assets/Editor/UI/UiPrefabBuilder.cs`
> 规范来源：`Doc/需求文档/09-UI-交互与引导.md`、`10-游戏流程与主菜单.md`、`Doc/技术文档/美术与UI设计规范.md`。

| # | 预制体 | 尺寸（参考 1920×1080） | 节点 | Text | Image | Button | 状态 |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | UIRoot.prefab | Canvas 根（自动适配） | 2 | 0 | 0 | 0 | ✅ |
| 2 | HUD.prefab | 全屏（拉伸） | 79 | 0 | 34 | 13 | ⚠️ 无文本 |
| 3 | MenuDrawer.prefab | 全屏（拉伸） | 43 | 0 | 21 | 9 | ⚠️ 无文本 |
| 4 | ConfirmModal.prefab | 全屏（拉伸） | 19 | 0 | 8 | 4 | ⚠️ 无文本 |
| 5 | TipsItem.prefab | 460×62 | 7 | 0 | 3 | 1 | ✅ |
| 6 | TipsContainer.prefab | 460×420 | 1 | 0 | 0 | 0 | ✅ |
| 7 | DisciplePanel.prefab | 全屏（拉伸） | 178 | 0 | 70 | 24 | ⚠️ 无文本 |
| 8 | HeroPanel.prefab | 全屏（拉伸） | 174 | 0 | 69 | 14 | ⚠️ 无文本 |
| 9 | WarehousePanel.prefab | 全屏（拉伸） | 150 | 0 | 54 | 28 | ⚠️ 无文本 |
| 10 | QuestPanel.prefab | 全屏（拉伸） | 136 | 0 | 61 | 25 | ⚠️ 无文本 |
| 11 | BuildingPanel.prefab | 全屏（拉伸） | 48 | 0 | 21 | 6 | ⚠️ 无文本 |
| 12 | RecruitPanel.prefab | 全屏（拉伸） | 163 | 0 | 68 | 14 | ⚠️ 无文本 |
| 13 | GuidePanel.prefab | 全屏（拉伸） | 18 | 0 | 11 | 2 | ⚠️ 无文本 |
| 14 | WorkOrderPanel.prefab | 全屏（拉伸） | 146 | 0 | 79 | 28 | ⚠️ 无文本 |
| 15 | WorldMapPanel.prefab | 全屏（拉伸） | 92 | 0 | 50 | 11 | ⚠️ 无文本 |
| 16 | BuildPanel.prefab | 全屏（拉伸） | 63 | 0 | 30 | 25 | ⚠️ 无文本 |
| 17 | DiscipleCard.prefab | 900×96 | 19 | 0 | 7 | 3 | ✅ |
| 18 | QuestItem.prefab | 860×92 | 16 | 0 | 7 | 3 | ✅ |
| 19 | ResourceSlot.prefab | 120×120 | 6 | 0 | 2 | 1 | ✅ |
| 20 | WorkOrderItem.prefab | 980×80 | 23 | 0 | 13 | 4 | ✅ |
| 21 | SaveSlotItem.prefab | 1000×140 | 11 | 0 | 4 | 3 | ✅ |
| 22 | MainMenu.prefab | 全屏（拉伸） | 19 | 0 | 8 | 5 | ⚠️ 无文本 |
| 23 | NewGamePanel.prefab | 全屏（拉伸） | 49 | 0 | 21 | 12 | ⚠️ 无文本 |
| 24 | SaveSelectPanel.prefab | 全屏（拉伸） | 40 | 0 | 16 | 9 | ⚠️ 无文本 |
| 25 | SettingsPanel.prefab | 全屏（拉伸） | 134 | 0 | 48 | 19 | ⚠️ 无文本 |
| 26 | PausePanel.prefab | 全屏（拉伸） | 24 | 0 | 11 | 7 | ⚠️ 无文本 |

**统计**：共 26 个，通过 8，告警 18，缺失 0。

## 使用说明

- 预制体全部位于 `Assets/Addressables/UI/`：`Common` UI 根/通用弹窗/Tips、`Cards` 列表卡片、`InGame` 游戏内、`MainMenu` 启动流程、`System` 系统面板。
- 可直接把 `Common/UIRoot.prefab` 拖入场景（含 Canvas 1920×1080、GraphicRaycaster、EventSystem），再把 HUD/面板拖到其 Canvas 下；或由 Controller 按 `UiPrefabs` 常量实例化。
- 每个面板/界面根都挂 `UiPanel`（分级 + 关闭按钮/Esc/点空白规则）+ `CanvasGroup` + `UiFontBinder`；列表卡片挂 `LayoutElement` 以便布局组/滚动列表复用。
- 颜色/字号/描边来自 `美术与UI设计规范.md` §2/§3；九宫格圆角 Sprite 由生成器写入 `Assets/Art/UI/Sprites/`。
- 预制体序列化的是 Unity 内置字体；`UiFontBinder` 在运行期替换为系统中文字体（原型阶段），正式接入时替换为 TMP FontAsset。
- 业务绑定：Controller 按 `UiPrefabs` 常量加载预制体，View 实现 `Refresh()`；本轮只落 UI 结构与通用交互（关闭/遮罩/Esc/按钮反馈），具体数值绑定在接入 ECS 时补充。

## 文档对照

| 预制体 | 文档依据 |
| --- | --- |
| `UIRoot` | UI 根：Canvas + CanvasScaler 1920×1080 + GraphicRaycaster + EventSystem |
| `HUD` | 09 §2.1 常驻信息；美术规范 §5 HUD 悬浮式 |
| `MenuDrawer` | 09 §2 左侧主导航 |
| `ConfirmModal` | 09 §6.2 弹窗分级；10 §10.7 确认弹窗文案 |
| `TipsItem / TipsContainer` | 09 §6.3 Tips 广播通知（Info/Warning/Error/Broadcast） |
| `DisciplePanel / DiscipleCard` | 09 §3.4 弟子面板与卡片信息 |
| `HeroPanel` | 09 §3.3 主角面板；05 主角成长系统 |
| `WarehousePanel / ResourceSlot` | 09 §3.6 仓库面板 |
| `QuestPanel / QuestItem` | 09 §3.5 任务面板；04 任务系统 |
| `BuildingPanel` | 09 §3.7 建筑面板（通用框架 + 差异化内容） |
| `RecruitPanel` | 09 §4.1 招收弟子；美术规范 §6.5 招收名册 |
| `GuidePanel` | 09 §5 新手引导（10 步、高亮、可跳过） |
| `WorkOrderPanel / WorkOrderItem` | 09 §3.8 工作订单面板 |
| `WorldMapPanel` | 09 §3.2 世界地图；07 世界地图与势力 |
| `SaveSlotItem` | 10 §10.4 存档选择屏 |
| `MainMenu` | 10 §10.2 主菜单主屏 |
| `NewGamePanel` | 10 §10.3 新游戏设置屏 |
| `SaveSelectPanel` | 10 §10.4 存档选择屏 |
| `SettingsPanel` | 10 §10.5 设置屏 |
| `PausePanel` | 10 §10.6 暂停菜单 |

## 预览

- `总览-游戏内.png`：HUD、导航抽屉、弟子/主角/仓库/任务/建筑/招收/引导/订单/地图/确认弹窗。
- `总览-启动与系统.png`：主菜单、新游戏、选择存档、设置、暂停、Tips 与列表卡片。
- `预览/`：每个预制体一张 1920×1080 预览（TipsContainer/UIRoot 无独立视觉，不渲染）。
- 预览由 `UiPreviewRenderer` 在临时 RenderTexture 中渲染，背景为程序化夜色远山，仅用于验收。
