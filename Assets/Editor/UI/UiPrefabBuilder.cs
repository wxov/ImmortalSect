using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using ImmortalSect.Presentation.UI;
using ImmortalSect.Framework.UI;

namespace ImmortalSect.EditorTools.UI
{
    /// <summary>
    /// 按 `Doc/需求文档/09-UI-交互与引导.md`、`10-游戏流程与主菜单.md` 与
    /// `Doc/技术文档/美术与UI设计规范.md` 生成整套 UGUI 预制体。
    /// 入口：菜单 ImmortalSect/UI，或批处理 -executeMethod ImmortalSect.EditorTools.UI.UiPrefabBuilder.BuildAllAndRender。
    /// </summary>
    internal static partial class UiPrefabBuilder
    {
        public const string PrefabRoot = UiPrefabs.Root;

        [MenuItem("ImmortalSect/UI/重新生成全部预制体", false, 100)]
        public static void BuildAllMenu()
        {
            BuildAll();
            EditorUtility.DisplayDialog("UI 预制体", "已生成全部 UI 预制体：\n" + PrefabRoot, "好");
        }

        [MenuItem("ImmortalSect/UI/生成并渲染预览图", false, 101)]
        public static void BuildAllAndRenderMenu()
        {
            BuildAllAndRender();
            EditorUtility.DisplayDialog("UI 预制体", "已生成并渲染预览：\n Doc/UI预制体/预览", "好");
        }

        [MenuItem("ImmortalSect/UI/仅渲染预览图", false, 102)]
        public static void RenderMenu()
        {
            UiPreviewRenderer.RenderAll();
        }

        /// <summary>批处理入口：只生成 + 校验报告（不渲染，便于排查无图形设备环境）。</summary>
        public static void BuildAllAndReport()
        {
            BuildAll();
            UiPrefabValidation.WriteReport();
        }

        /// <summary>批处理入口：生成 → 预览 → 校验报告。</summary>
        public static void BuildAllAndRender()
        {
            BuildAll();
            UiPreviewRenderer.RenderAll();
            UiPrefabValidation.WriteReport();
        }

        public static void BuildAll()
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            UiSprites.EnsureAll(false);

            // 不新建场景（批处理下当前场景是未保存的 untitled，无法 Additive）：
            // 在当前场景挂一个 1920×1080 的临时根，构建完立即销毁。
            var buildRoot = new GameObject("__UIPrefabBuild", typeof(RectTransform));
            var buildRect = (RectTransform)buildRoot.transform;
            buildRect.anchorMin = buildRect.anchorMax = buildRect.pivot = UiGen.Center;
            buildRect.anchoredPosition = Vector2.zero;
            buildRect.sizeDelta = new Vector2(1920f, 1080f);
            try
            {
                BuildCards(buildRoot.transform);
                BuildInGame(buildRoot.transform);
                BuildSystem(buildRoot.transform);
                AssetDatabase.SaveAssets();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                throw;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(buildRoot);
            }

            Debug.Log($"[UI] 全部预制体生成完成，用时 {watch.Elapsed.TotalSeconds:0.0}s");
        }

        // ---------------- 共用构建 ----------------

        /// <summary>全屏 UI 根（CanvasGroup + UiPanel + 字体绑定 + 可选遮罩）。</summary>
        private static RectTransform NewScreen(string name, UiPanel.PanelKind kind, bool backdrop, bool startHidden, out UiPanel panel)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5; // UI
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = UiGen.Center;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            go.AddComponent<CanvasGroup>();
            go.AddComponent<UiFontBinder>();
            panel = go.AddComponent<UiPanel>();
            panel.Configure(kind, kind == UiPanel.PanelKind.Info || kind == UiPanel.PanelKind.List, null);

            if (backdrop)
            {
                var dim = kind == UiPanel.PanelKind.Confirm || kind == UiPanel.PanelKind.Guide ? 0.84f : 0.72f;
                var img = UiGen.ImgFull(rt, "Backdrop", null, UiPalette.Alpha(UiPalette.Ink900, dim), false, true);
                img.gameObject.AddComponent<UiBackdrop>();
            }

            go.SetActive(!startHidden);
            return rt;
        }

        /// <summary>居中弹窗：返回 Window 内容根。</summary>
        private static RectTransform NewPanel(Transform buildRoot, string name, UiPanel.PanelKind kind,
            Vector2 size, bool startHidden, out UiPanel panel)
        {
            var screen = NewScreen(name, kind, true, startHidden, out panel);
            screen.SetParent(buildRoot, false);
            var window = UiGen.Img(screen, "Window", UiSprites.Panel, Color.white, true, true);
            UiGen.Place(window, UiGen.Center, Vector2.zero, size);
            return (RectTransform)window.transform;
        }

        /// <summary>统一标题栏：图标 + 标题 + 副标题 + 关闭按钮 + 金色分隔线。返回关闭按钮。</summary>
        private static Button Header(Transform window, string title, string subtitle, string glyph, Color accent, bool close = true, float top = 18f)
        {
            var header = UiGen.HStretch(window, "Header", 28f, 28f, top, 56f);
            UiGen.IconCircle(header, "Icon", glyph, accent, 0f, 8f, 40f);

            var titleText = UiGen.Txt(header, "Title", title, 28, UiPalette.Paper, TextAnchor.MiddleLeft, true);
            UiGen.PutML(titleText.rectTransform, 54f, 14f, 760f, 30f);

            var subText = UiGen.Txt(header, "Subtitle", subtitle, 13, UiPalette.Mist, TextAnchor.MiddleLeft);
            UiGen.PutML(subText.rectTransform, 54f, -14f, 760f, 18f);

            var line = UiGen.Img(header, "HeaderLine", null, UiPalette.Alpha(UiPalette.Gold, 0.3f), false, false);
            line.rectTransform.anchorMin = new Vector2(0f, 1f);
            line.rectTransform.anchorMax = new Vector2(1f, 1f);
            line.rectTransform.pivot = new Vector2(0.5f, 1f);
            line.rectTransform.anchoredPosition = new Vector2(0f, -54f);
            line.rectTransform.sizeDelta = new Vector2(0f, 1f);

            if (!close)
                return null;

            var closeBtn = UiGen.Btn(header, "CloseButton", "×", UiGen.BtnStyle.Secondary, 24);
            UiGen.Place(closeBtn, UiGen.MidRight, Vector2.zero, new Vector2(40f, 40f));
            return closeBtn;
        }

        // ---------------- 通用提示（垂直堆叠容器） ----------------

        private static void BuildCards(Transform buildRoot)
        {
            BuildUIRoot(buildRoot);
            BuildTipsItem(buildRoot);
            BuildTipsContainer(buildRoot);
            BuildDiscipleCard(buildRoot);
            BuildQuestItem(buildRoot);
            BuildResourceSlot(buildRoot);
            BuildWorkOrderItem(buildRoot);
            BuildSaveSlotItem(buildRoot);
        }

        /// <summary>可直接拖入场景的 UI 根：Canvas + CanvasScaler + GraphicRaycaster + EventSystem。</summary>
        private static void BuildUIRoot(Transform buildRoot)
        {
            var go = new GameObject("UIRoot", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.layer = 5;
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 0;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            go.AddComponent<UiFontBinder>();

            var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule), typeof(UiInputBootstrap));
            eventSystem.transform.SetParent(go.transform, false);

            UiGen.SavePrefab(go, UiPrefabs.UIRoot);
        }

        private static void BuildTipsItem(Transform buildRoot)
        {
            var go = new GameObject("TipsItem", typeof(RectTransform));
            go.layer = 5;
            var rt = (RectTransform)go.transform;
            rt.SetParent(buildRoot, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = UiGen.Center;
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(460f, 62f);
            go.AddComponent<UiFontBinder>();

            var bg = UiGen.ImgFull(go.transform, "Bg", UiSprites.PanelInner, Color.white, true, true);
            var accent = UiGen.Img(go.transform, "Accent", null, UiPalette.AzuriteBright, false, false);
            UiGen.Place(accent, UiGen.MidLeft, Vector2.zero, new Vector2(3f, 44f));
            var dot = UiGen.Img(go.transform, "Dot", UiSprites.Dot, UiPalette.AzuriteBright, false, false);
            UiGen.Place(dot, UiGen.MidLeft, new Vector2(18f, 0f), new Vector2(8f, 8f));

            var msg = UiGen.Wrapped(go.transform, "Message", "灵田收获完成：灵植 +1", 15, UiPalette.Paper);
            UiGen.PutTL(msg.rectTransform, 34f, 12f, 320f, 40f);

            var count = UiGen.Txt(go.transform, "Count", "×3", 13, UiPalette.Gold, TextAnchor.MiddleRight, true);
            UiGen.PutMR(count.rectTransform, 34f, 4f, 50f, 20f);

            var time = UiGen.Txt(go.transform, "Time", "刚刚", 11, UiPalette.Mist, TextAnchor.MiddleRight);
            UiGen.PutMR(time.rectTransform, 34f, -14f, 50f, 18f);

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.transition = Selectable.Transition.None;
            go.AddComponent<UiButtonFx>();
            var layout = go.AddComponent<LayoutElement>();
            layout.preferredHeight = 62f;
            layout.flexibleWidth = 1f;

            UiGen.SavePrefab(go, UiPrefabs.TipsItem);
        }

        private static void BuildTipsContainer(Transform buildRoot)
        {
            var go = new GameObject("TipsContainer", typeof(RectTransform));
            go.layer = 5;
            var rt = (RectTransform)go.transform;
            rt.SetParent(buildRoot, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = UiGen.TopRight;
            rt.anchoredPosition = new Vector2(-24f, -100f);
            rt.sizeDelta = new Vector2(460f, 420f);
            go.AddComponent<UiFontBinder>();

            var layout = go.AddComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperRight;
            layout.spacing = 8f;
            layout.padding = new RectOffset(0, 0, 0, 0);
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.childControlWidth = true;
            layout.childControlHeight = true;

            var fitter = go.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            UiGen.SavePrefab(go, UiPrefabs.TipsContainer);
        }

        // ---------------- 确认弹窗 ----------------

        private static void BuildConfirmModal(Transform buildRoot)
        {
            var window = NewPanel(buildRoot, "ConfirmModal", UiPanel.PanelKind.Confirm,
                new Vector2(760f, 400f), true, out var panel);
            Header(window, "返回主菜单", "确认弹窗 · 重大决策 / 防误触", "!", UiPalette.CinnabarBright);

            var msg = UiGen.Wrapped(window, "Message",
                "返回主菜单将丢失未保存的进度，是否先保存？", 20, UiPalette.Paper);
            UiGen.PutTL(msg.rectTransform, 48f, 122f, 664f, 92f);

            var hint = UiGen.Txt(window, "Hint",
                "确认类弹窗：禁用点击空白关闭，必须显式选择", 13, UiPalette.Mist, TextAnchor.MiddleLeft);
            UiGen.PutTL(hint.rectTransform, 48f, 226f, 664f, 22f);

            var cancel = UiGen.BtnAt(window, "CancelButton", "取消", UiGen.BottomRight,
                new Vector2(-412f, 32f), new Vector2(120f, 48f), UiGen.BtnStyle.Secondary, 18);
            var direct = UiGen.BtnAt(window, "SecondaryButton", "直接返回", UiGen.BottomRight,
                new Vector2(-236f, 32f), new Vector2(160f, 48f), UiGen.BtnStyle.Secondary, 18);
            var save = UiGen.BtnAt(window, "PrimaryButton", "保存并返回", UiGen.BottomRight,
                new Vector2(-40f, 32f), new Vector2(180f, 48f), UiGen.BtnStyle.Primary, 18);

            UiGen.SavePrefab(panel.gameObject, UiPrefabs.ConfirmModal);
        }
    }
}
