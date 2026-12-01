using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using ImmortalSect.Presentation.UI;
using ImmortalSect.Framework.UI;

namespace ImmortalSect.EditorTools.UI
{
    /// <summary>校验生成的预制体结构，并输出可读清单（Doc/UI预制体/UI预制体清单.md）。</summary>
    internal static class UiPrefabValidation
    {
        public const string ReportPath = "Doc/UI预制体/UI预制体清单.md";

        public static void WriteReport()
        {
            var sb = new StringBuilder();
            sb.AppendLine("# UI 预制体清单");
            sb.AppendLine();
            sb.AppendLine($"> 自动生成：{DateTime.Now:yyyy-MM-dd HH:mm} · 生成器：`Assets/Editor/UI/UiPrefabBuilder.cs`");
            sb.AppendLine("> 规范来源：`Doc/需求文档/09-UI-交互与引导.md`、`10-游戏流程与主菜单.md`、`Doc/技术文档/美术与UI设计规范.md`。");
            sb.AppendLine();
            sb.AppendLine("| # | 预制体 | 尺寸（参考 1920×1080） | 节点 | Text | Image | Button | 状态 |");
            sb.AppendLine("| --- | --- | --- | --- | --- | --- | --- | --- |");

            int ok = 0, missing = 0, problems = 0;
            int index = 0;
            foreach (var path in UiPrefabs.All)
            {
                index++;
                string name = Path.GetFileName(path);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                {
                    missing++;
                    sb.AppendLine($"| {index} | {name} | - | - | - | - | - | ❌ 缺失 |");
                    continue;
                }

                var rect = prefab.GetComponent<RectTransform>();
                bool fullScreen = rect != null
                                  && rect.anchorMin == Vector2.zero
                                  && rect.anchorMax == Vector2.one;
                string size = rect == null ? "-" : fullScreen ? "全屏（拉伸）" : $"{rect.sizeDelta.x:0}×{rect.sizeDelta.y:0}";
                if (prefab.GetComponent<Canvas>() != null)
                    size = "Canvas 根（自动适配）";
                var transforms = prefab.GetComponentsInChildren<Transform>(true);
                int texts = prefab.GetComponentsInChildren<Text>(true).Length;
                int images = prefab.GetComponentsInChildren<Image>(true).Length;
                int buttons = prefab.GetComponentsInChildren<Button>(true).Length;
                bool missingScripts = prefab.GetComponentsInChildren<Component>(true).Any(c => c == null);
                var panel = prefab.GetComponent<UiPanel>();
                bool hasCanvasGroup = prefab.GetComponent<CanvasGroup>() != null;
                bool isCard = path.Contains("/Cards/") || path == UiPrefabs.TipsItem || path == UiPrefabs.TipsContainer;
                bool isInfrastructure = path == UiPrefabs.UIRoot;
                string closeMissing = panel != null
                                      && panel.Kind != UiPanel.PanelKind.Hud
                                      && panel.Kind != UiPanel.PanelKind.Screen
                                      && FindDeep(prefab.transform, "CloseButton") == null
                    ? "缺关闭按钮"
                    : null;

                var issues = new List<string>();
                if (missingScripts) issues.Add("有丢失脚本");
                if (closeMissing != null) issues.Add(closeMissing);
                if (!isCard && !isInfrastructure && !hasCanvasGroup) issues.Add("缺 CanvasGroup");
                if (!isCard && !isInfrastructure && texts == 0) issues.Add("无文本");

                if (issues.Count == 0)
                {
                    ok++;
                    sb.AppendLine($"| {index} | {name} | {size} | {transforms.Length} | {texts} | {images} | {buttons} | ✅ |");
                }
                else
                {
                    problems++;
                    sb.AppendLine($"| {index} | {name} | {size} | {transforms.Length} | {texts} | {images} | {buttons} | ⚠️ {string.Join("、", issues)} |");
                }
            }

            sb.AppendLine();
            sb.AppendLine($"**统计**：共 {index} 个，通过 {ok}，告警 {problems}，缺失 {missing}。");
            sb.AppendLine();
            sb.AppendLine("## 使用说明");
            sb.AppendLine();
            sb.AppendLine("- 预制体全部位于 `Assets/Addressables/UI/`：`Common` UI 根/通用弹窗/Tips、`Cards` 列表卡片、`InGame` 游戏内、`MainMenu` 启动流程、`System` 系统面板。");
            sb.AppendLine("- 可直接把 `Common/UIRoot.prefab` 拖入场景（含 Canvas 1920×1080、GraphicRaycaster、EventSystem），再把 HUD/面板拖到其 Canvas 下；或由 Controller 按 `UiPrefabs` 常量实例化。");
            sb.AppendLine("- 每个面板/界面根都挂 `UiPanel`（分级 + 关闭按钮/Esc/点空白规则）+ `CanvasGroup` + `UiFontBinder`；列表卡片挂 `LayoutElement` 以便布局组/滚动列表复用。");
            sb.AppendLine("- 颜色/字号/描边来自 `美术与UI设计规范.md` §2/§3；九宫格圆角 Sprite 由生成器写入 `Assets/Art/UI/Sprites/`。");
            sb.AppendLine("- 预制体序列化的是 Unity 内置字体；`UiFontBinder` 在运行期替换为系统中文字体（原型阶段），正式接入时替换为 TMP FontAsset。");
            sb.AppendLine("- 业务绑定：Controller 按 `UiPrefabs` 常量加载预制体，View 实现 `Refresh()`；本轮只落 UI 结构与通用交互（关闭/遮罩/Esc/按钮反馈），具体数值绑定在接入 ECS 时补充。");
            sb.AppendLine();
            sb.AppendLine("## 文档对照");
            sb.AppendLine();
            sb.AppendLine("| 预制体 | 文档依据 |");
            sb.AppendLine("| --- | --- |");
            foreach (var pair in DocMap)
                sb.AppendLine($"| `{pair.Key}` | {pair.Value} |");

            sb.AppendLine();
            sb.AppendLine("## 预览");
            sb.AppendLine();
            sb.AppendLine("- `总览-游戏内.png`：HUD、导航抽屉、弟子/主角/仓库/任务/建筑/招收/引导/订单/地图/确认弹窗。");
            sb.AppendLine("- `总览-启动与系统.png`：主菜单、新游戏、选择存档、设置、暂停、Tips 与列表卡片。");
            sb.AppendLine("- `预览/`：每个预制体一张 1920×1080 预览（TipsContainer/UIRoot 无独立视觉，不渲染）。");
            sb.AppendLine("- 预览由 `UiPreviewRenderer` 在临时 RenderTexture 中渲染，背景为程序化夜色远山，仅用于验收。");

            string absolute = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ReportPath));
            Directory.CreateDirectory(Path.GetDirectoryName(absolute));
            File.WriteAllText(absolute, sb.ToString(), new UTF8Encoding(true));
            Debug.Log("[UI] 已写清单：" + ReportPath);
        }

        private static readonly Dictionary<string, string> DocMap = new Dictionary<string, string>
        {
            { "UIRoot", "UI 根：Canvas + CanvasScaler 1920×1080 + GraphicRaycaster + EventSystem" },
            { "HUD", "09 §2.1 常驻信息；美术规范 §5 HUD 悬浮式" },
            { "MenuDrawer", "09 §2 左侧主导航" },
            { "ConfirmModal", "09 §6.2 弹窗分级；10 §10.7 确认弹窗文案" },
            { "TipsItem / TipsContainer", "09 §6.3 Tips 广播通知（Info/Warning/Error/Broadcast）" },
            { "DisciplePanel / DiscipleCard", "09 §3.4 弟子面板与卡片信息" },
            { "HeroPanel", "09 §3.3 主角面板；05 主角成长系统" },
            { "WarehousePanel / ResourceSlot", "09 §3.6 仓库面板" },
            { "QuestPanel / QuestItem", "09 §3.5 任务面板；04 任务系统" },
            { "BuildingPanel", "09 §3.7 建筑面板（通用框架 + 差异化内容）" },
            { "RecruitPanel", "09 §4.1 招收弟子；美术规范 §6.5 招收名册" },
            { "GuidePanel", "09 §5 新手引导（10 步、高亮、可跳过）" },
            { "WorkOrderPanel / WorkOrderItem", "09 §3.8 工作订单面板" },
            { "WorldMapPanel", "09 §3.2 世界地图；07 世界地图与势力" },
            { "SaveSlotItem", "10 §10.4 存档选择屏" },
            { "MainMenu", "10 §10.2 主菜单主屏" },
            { "NewGamePanel", "10 §10.3 新游戏设置屏" },
            { "SaveSelectPanel", "10 §10.4 存档选择屏" },
            { "SettingsPanel", "10 §10.5 设置屏" },
            { "PausePanel", "10 §10.6 暂停菜单" },
        };

        private static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name)
                return root;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name)
                    return t;
            return null;
        }
    }
}
