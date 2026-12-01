# UI 预制体（ImmortalSect）

> 依据：`Doc/需求文档/09-UI-交互与引导.md`、`Doc/需求文档/10-游戏流程与主菜单.md`、`Doc/技术文档/美术与UI设计规范.md`。
> 资产位置：`Assets/Prefabs/UI/` · 自动清单：`UI预制体清单.md` · 预览图：`预览/`。

## 1. 如何查看 / 重新生成

- 打开 Unity 菜单：`ImmortalSect/UI/重新生成全部预制体`。
- 生成并刷新预览：`ImmortalSect/UI/生成并渲染预览图`（输出到本目录 `预览/`，同时刷新清单）。
- 生成器源码：`Assets/Editor/UI/`（`UiPrefabBuilder.*.cs`、`UiSprites.cs`、`UiPreviewRenderer.cs`、`UiPrefabValidation.cs`）。
- 批处理（CI/无界面）：
  ```
  Unity.exe -batchmode -quit -projectPath <项目> -executeMethod ImmortalSect.EditorTools.UI.UiPrefabBuilder.BuildAll
  Unity.exe -batchmode -quit -projectPath <项目> -executeMethod ImmortalSect.EditorTools.UI.UiPreviewRenderer.RenderAll
  ```

## 2. 怎么在场景里用

1. 把 `Common/UIRoot.prefab` 拖入场景：它包含 `Canvas`（ScreenSpaceOverlay）、`CanvasScaler`（1920×1080，Match 0.5）、`GraphicRaycaster`、`EventSystem`（Input System UI）。
2. 把 `InGame/HUD.prefab` 拖到 UIRoot 的 Canvas 下；其他面板按需拖入（默认 inactive）。
3. 运行时由 Controller 按 `ImmortalSect.Presentation.UI.UiPrefabs` 中的路径加载/实例化；面板统一实现：
   - `UiPanel.PanelKind`：`Hud`（常驻）/`Info`（信息弹窗）/`List`（列表弹窗）/`Confirm`（确认，禁点空白）/`Guide`（强引导，禁点空白）/`Screen`（全屏界面，Esc 不关）。
   - 右上 `CloseButton` 自动绑定关闭；`Backdrop` 点击按分级关闭；`Esc` 关闭当前非 Hud/Screen 面板。
   - `UiButtonFx` 提供 hover 1.05x / 按下 0.97x；按钮四态使用 Sprite Swap（normal/hover/pressed/disabled）。
4. 列表卡片（`Cards/`）挂了 `LayoutElement`，可直接放进 `VerticalLayoutGroup + ContentSizeFitter` 或滚动列表；卡片的按钮/文本节点都用了语义化命名（`Name`、`Potential`、`Progress` 等），Controller 可按名取用或改为序列化字段。

## 3. 预制体分组

| 分组 | 内容 |
| --- | --- |
| `Common` | `UIRoot`、`ConfirmModal`、`TipsItem`、`TipsContainer`、`MenuDrawer` |
| `InGame` | `HUD`、`DisciplePanel`、`HeroPanel`、`WarehousePanel`、`QuestPanel`、`BuildingPanel`、`RecruitPanel`、`GuidePanel`、`WorkOrderPanel`、`WorldMapPanel` |
| `Cards` | `DiscipleCard`、`QuestItem`、`ResourceSlot`、`WorkOrderItem`、`SaveSlotItem` |
| `MainMenu` | `MainMenu`、`NewGamePanel`、`SaveSelectPanel` |
| `System` | `SettingsPanel`、`PausePanel` |

共 25 个预制体。逐项节点数、按钮数、文档对照见 `UI预制体清单.md`。

## 4. 视觉与资产约定

- 参考分辨率 1920×1080；HUD 用四角悬浮胶囊，中心留给 3D 宗门场景。
- 色彩严格取 `美术与UI设计规范.md` §2：玄墨 `#1E2128`、宣纸 `#F2EBD8`、鎏金 `#D8A34A`、石绿 `#3E8E6E`、朱砂 `#C13D2E`、紫檀 `#7A5C9E`、石青 `#3C7A9E`、赭石 `#B07A4C`。
- 九宫格圆角 Sprite 由 `UiSprites.cs` 程序化生成到 `Assets/Art/UI/Sprites/`（`border` 四边 10~32，`Image Type = Sliced`），主菜单背景为 `menu_bg.png`。
- 字体：预制体序列化 Unity 内置字体；运行期 `UiFontBinder` 替换为系统中文字体（微软雅黑/思源等）。正式接入时改为 TextMeshPro FontAsset，并重新生成预制体。
- 预览图由 `UiPreviewRenderer` 在临时 RenderTexture 中渲染，背景为程序化“夜色远山”，仅用于验收，不进入游戏。

## 5. 当前边界

- 本轮交付 **UI 结构与通用交互**（开关、遮罩、Esc、按钮反馈、Tips 结构）；具体数值绑定（`Refresh()`、Controller、EventBus）尚未接入 `GameState`。
- HUD 内嵌 3 条示例 Tips（`TipsRoot` 下）用于展示堆叠样式；接入运行时 TipsContainer 后可清空该节点，改由通知系统动态插入。
- 面板内的数字/任务/弟子/资源是**示例数据**，用于验证布局；绑定 ECS 后由 Controller 覆盖。
- 动效（淡入淡出、Tips 合并动画、引导脉冲）与背景模糊为 P1；当前用静态遮罩与静态高亮环。
- 存档/设置/新游戏屏为 UI 壳，尚未接 `SaveSystem` / `PlayerPrefs`。
