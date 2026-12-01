using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;
using ImmortalSect.Presentation.UI;
using ImmortalSect.Framework.UI;

namespace ImmortalSect.EditorTools.UI
{
    /// <summary>UGUI 预制体搭建工具箱：统一锚点/九宫格/文本/按钮/进度条/滚动列表的生成方式。</summary>
    internal static class UiGen
    {
        public static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        public static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        public static readonly Vector2 TopCenter = new Vector2(0.5f, 1f);
        public static readonly Vector2 TopRight = new Vector2(1f, 1f);
        public static readonly Vector2 MidLeft = new Vector2(0f, 0.5f);
        public static readonly Vector2 MidRight = new Vector2(1f, 0.5f);
        public static readonly Vector2 BottomLeft = new Vector2(0f, 0f);
        public static readonly Vector2 BottomCenter = new Vector2(0.5f, 0f);
        public static readonly Vector2 BottomRight = new Vector2(1f, 0f);

        private static Font _font;

        /// <summary>旧版内置字体（兼容保留）；正式文本统一用 TMP（见 TmpFont）。</summary>
        public static Font Font
        {
            get
            {
                if (_font == null)
                    _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return _font;
            }
        }

        private static TMP_FontAsset _tmpFont;
        private static bool _tmpResolved;

        /// <summary>UI 默认 TMP 字体：霞鹜文楷；找不到则回退 TMP 默认字体。每次重新解析，避免静态缓存拿到旧值。</summary>
        public static TMP_FontAsset TmpFont
        {
            get
            {
                var f = ResolveTmpFont();
                return f != null ? f : TMP_Settings.defaultFontAsset;
            }
        }

        private static TMP_FontAsset ResolveTmpFont()
        {
            // 1) 直接按路径加载
            var direct = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Art/UI/Fonts/LXGWWenKai-Regular SDF.asset");
            if (direct != null)
                return direct;

            // 2) 按类型在字体目录里查找（应对路径/命名差异）
            foreach (var guid in AssetDatabase.FindAssets("t:TMP_FontAsset", new[] { "Assets/Art/UI/Fonts" }))
            {
                var p = AssetDatabase.GUIDToAssetPath(guid);
                var found = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(p);
                if (found != null)
                    return found;
            }

            Debug.LogWarning("[UiGen] 未找到霞鹜文楷 TMP 字体，回退到 TMP 默认字体（LiberationSans）");
            return null;
        }

        private static TextAlignmentOptions ToTmp(TextAnchor align)
        {
            switch (align)
            {
                case TextAnchor.UpperLeft: return TextAlignmentOptions.TopLeft;
                case TextAnchor.UpperCenter: return TextAlignmentOptions.Top;
                case TextAnchor.UpperRight: return TextAlignmentOptions.TopRight;
                case TextAnchor.MiddleLeft: return TextAlignmentOptions.Left;
                case TextAnchor.MiddleCenter: return TextAlignmentOptions.Center;
                case TextAnchor.MiddleRight: return TextAlignmentOptions.Right;
                case TextAnchor.LowerLeft: return TextAlignmentOptions.BottomLeft;
                case TextAnchor.LowerCenter: return TextAlignmentOptions.Bottom;
                case TextAnchor.LowerRight: return TextAlignmentOptions.BottomRight;
                default: return TextAlignmentOptions.Center;
            }
        }

        // ---------------- 节点 / 布局 ----------------

        public static RectTransform Rect(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static T Place<T>(T component, Vector2 anchor, Vector2 pos, Vector2 size) where T : Component
        {
            Place((RectTransform)component.transform, anchor, pos, size);
            return component;
        }

        // 语义化定位：x/y 均为「距锚点的像素距离」，y 向下为正（Top 系）或向上为正（Bottom 系），避免正负号手误。
        public static T PutTL<T>(T c, float x, float y, float w, float h) where T : Component
            => Place(c, TopLeft, new Vector2(x, -y), new Vector2(w, h));

        public static T PutTR<T>(T c, float x, float y, float w, float h) where T : Component
            => Place(c, TopRight, new Vector2(-x, -y), new Vector2(w, h));

        public static T PutBL<T>(T c, float x, float y, float w, float h) where T : Component
            => Place(c, BottomLeft, new Vector2(x, y), new Vector2(w, h));

        public static T PutBR<T>(T c, float x, float y, float w, float h) where T : Component
            => Place(c, BottomRight, new Vector2(-x, y), new Vector2(w, h));

        public static T PutC<T>(T c, float x, float y, float w, float h) where T : Component
            => Place(c, Center, new Vector2(x, y), new Vector2(w, h));

        public static T PutML<T>(T c, float x, float y, float w, float h) where T : Component
            => Place(c, MidLeft, new Vector2(x, y), new Vector2(w, h));

        public static T PutMR<T>(T c, float xFromRight, float y, float w, float h) where T : Component
            => Place(c, MidRight, new Vector2(-xFromRight, y), new Vector2(w, h));

        public static T PutTC<T>(T c, float x, float y, float w, float h) where T : Component
            => Place(c, TopCenter, new Vector2(x, -y), new Vector2(w, h));

        public static T PutBC<T>(T c, float x, float y, float w, float h) where T : Component
            => Place(c, BottomCenter, new Vector2(x, y), new Vector2(w, h));

        public static RectTransform TL(Transform parent, string name, float x, float y, float w, float h)
            => Rect(parent, name, TopLeft, TopLeft, TopLeft, new Vector2(x, -y), new Vector2(w, h));

        public static RectTransform TR(Transform parent, string name, float x, float y, float w, float h)
            => Rect(parent, name, TopRight, TopRight, TopRight, new Vector2(-x, -y), new Vector2(w, h));

        public static RectTransform BL(Transform parent, string name, float x, float y, float w, float h)
            => Rect(parent, name, BottomLeft, BottomLeft, BottomLeft, new Vector2(x, y), new Vector2(w, h));

        public static RectTransform BR(Transform parent, string name, float x, float y, float w, float h)
            => Rect(parent, name, BottomRight, BottomRight, BottomRight, new Vector2(-x, y), new Vector2(w, h));

        public static RectTransform C(Transform parent, string name, float x, float y, float w, float h)
            => Rect(parent, name, Center, Center, Center, new Vector2(x, y), new Vector2(w, h));

        public static RectTransform TC(Transform parent, string name, float x, float y, float w, float h)
            => Rect(parent, name, TopCenter, TopCenter, TopCenter, new Vector2(x, -y), new Vector2(w, h));

        public static RectTransform BC(Transform parent, string name, float x, float y, float w, float h)
            => Rect(parent, name, BottomCenter, BottomCenter, BottomCenter, new Vector2(x, y), new Vector2(w, h));

        public static RectTransform ML(Transform parent, string name, float x, float y, float w, float h)
            => Rect(parent, name, MidLeft, MidLeft, MidLeft, new Vector2(x, y), new Vector2(w, h));

        public static RectTransform MR(Transform parent, string name, float x, float y, float w, float h)
            => Rect(parent, name, MidRight, MidRight, MidRight, new Vector2(-x, y), new Vector2(w, h));

        /// <summary>相对父级四边留白的拉伸。</summary>
        public static RectTransform Fill(Transform parent, string name, float left = 0f, float top = 0f, float right = 0f, float bottom = 0f)
        {
            var rt = Rect(parent, name, Vector2.zero, Vector2.one, Center, Vector2.zero, Vector2.zero);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        public static void FillRect(RectTransform rt, float left = 0f, float top = 0f, float right = 0f, float bottom = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = Center;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        /// <summary>顶部横条：左右留边、固定高度。</summary>
        public static RectTransform HStretch(Transform parent, string name, float left, float right, float top, float height)
            => Rect(parent, name, new Vector2(0f, 1f), new Vector2(1f, 1f), TopCenter, new Vector2(0f, -top), new Vector2(-(left + right), height));

        // ---------------- 图形 / 文本 ----------------

        public static Image Img(Transform parent, string name, Sprite sprite, Color color, bool sliced = true, bool raycast = false)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = raycast;
            if (sprite != null && sliced)
            {
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 1f;
            }
            else
            {
                img.type = Image.Type.Simple;
            }
            return img;
        }

        public static Image ImgFull(Transform parent, string name, Sprite sprite, Color color, bool sliced = true, bool raycast = false)
        {
            var img = Img(parent, name, sprite, color, sliced, raycast);
            FillRect(img.rectTransform);
            return img;
        }

        public static TextMeshProUGUI Txt(Transform parent, string name, string text, int fontSize, Color color,
            TextAnchor align = TextAnchor.MiddleLeft, bool bold = false)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            t.font = TmpFont;
            t.text = text;
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = ToTmp(align);
            t.richText = true;
            t.raycastTarget = false;
            t.enableWordWrapping = false;
            t.overflowMode = TextOverflowModes.Overflow;
            if (bold)
                t.fontStyle = FontStyles.Bold;
            return t;
        }

        public static TextMeshProUGUI Wrapped(Transform parent, string name, string text, int fontSize, Color color, TextAnchor align = TextAnchor.UpperLeft, bool bold = false)
        {
            var t = Txt(parent, name, text, fontSize, color, align, bold);
            t.enableWordWrapping = true;
            t.overflowMode = TextOverflowModes.Overflow;
            return t;
        }

        // ---------------- 按钮 ----------------

        public enum BtnStyle
        {
            Secondary,
            Primary,
            Danger,
        }

        public static Button Btn(Transform parent, string name, string label, BtnStyle style = BtnStyle.Secondary, int fontSize = 18)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = style == BtnStyle.Primary ? UiSprites.ButtonGold
                : style == BtnStyle.Danger ? UiSprites.ButtonDanger
                : UiSprites.ButtonNormal;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1f;
            img.raycastTarget = true;

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.SpriteSwap;
            var state = btn.spriteState;
            state.highlightedSprite = UiSprites.ButtonHover;
            state.pressedSprite = UiSprites.ButtonPressed;
            state.selectedSprite = UiSprites.ButtonHover;
            state.disabledSprite = UiSprites.ButtonDisabled;
            btn.spriteState = state;

            go.AddComponent<UiButtonFx>();

            var labelColor = style == BtnStyle.Primary ? UiPalette.Ink900 : UiPalette.Paper;
            var t = Txt(go.transform, "Label", label, fontSize, labelColor, TextAnchor.MiddleCenter, true);
            FillRect(t.rectTransform, 10f, 2f, 10f, 2f);
            return btn;
        }

        public static Button BtnAt(Transform parent, string name, string label, Vector2 anchor, Vector2 pos, Vector2 size,
            BtnStyle style = BtnStyle.Secondary, int fontSize = 18)
        {
            var btn = Btn(parent, name, label, style, fontSize);
            Place(btn, anchor, pos, size);
            return btn;
        }

        public static Button TLBtn(Transform parent, string name, string label, float x, float y, float w, float h,
            BtnStyle style = BtnStyle.Secondary, int fontSize = 18)
            => BtnAt(parent, name, label, TopLeft, new Vector2(x, -y), new Vector2(w, h), style, fontSize);

        public static Button TRBtn(Transform parent, string name, string label, float x, float y, float w, float h,
            BtnStyle style = BtnStyle.Secondary, int fontSize = 18)
            => BtnAt(parent, name, label, TopRight, new Vector2(-x, -y), new Vector2(w, h), style, fontSize);

        public static Button BRBtn(Transform parent, string name, string label, float x, float y, float w, float h,
            BtnStyle style = BtnStyle.Secondary, int fontSize = 18)
            => BtnAt(parent, name, label, BottomRight, new Vector2(-x, y), new Vector2(w, h), style, fontSize);

        public static Button BCBtn(Transform parent, string name, string label, float x, float y, float w, float h,
            BtnStyle style = BtnStyle.Secondary, int fontSize = 18)
            => BtnAt(parent, name, label, BottomCenter, new Vector2(x, y), new Vector2(w, h), style, fontSize);

        /// <summary>给按钮左侧加一个小图标字。</summary>
        public static void IconOn(Button btn, string glyph, Color color, float size = 20f)
        {
            var t = Txt(btn.transform, "Icon", glyph, Mathf.RoundToInt(size), color, TextAnchor.MiddleLeft, true);
            Place(t.rectTransform, MidLeft, new Vector2(12f, 0f), new Vector2(size + 6f, size + 6f));
        }

        // ---------------- 进度条 / 标签 / 图标 ----------------

        public static Image Bar(Transform parent, string name, float fill, Color color)
        {
            var bg = Img(parent, name, UiSprites.ProgressBg, Color.white, true, false);
            var f = Img(bg.transform, "Fill", UiSprites.ProgressFill, color, false, false);
            f.type = Image.Type.Filled;
            f.fillMethod = Image.FillMethod.Horizontal;
            f.fillOrigin = 0;
            f.fillAmount = Mathf.Clamp01(fill);
            FillRect(f.rectTransform, 2f, 2f, 2f, 2f);
            return f;
        }

        public static Image BarAt(Transform parent, string name, float x, float y, float w, float h, float fill, Color color)
        {
            var f = Bar(parent, name, fill, color);
            Place((RectTransform)f.transform.parent, TopLeft, new Vector2(x, -y), new Vector2(w, h));
            return f;
        }

        public static Image IconCircle(Transform parent, string name, string glyph, Color glyphColor, float x, float y, float size)
        {
            var img = Img(parent, name, UiSprites.Circle, Color.white, false, false);
            Place(img, TopLeft, new Vector2(x, -y), new Vector2(size, size));
            var t = Txt(img.transform, "Glyph", glyph, Mathf.RoundToInt(size * 0.46f), glyphColor, TextAnchor.MiddleCenter, true);
            FillRect(t.rectTransform);
            return img;
        }

        public static TextMeshProUGUI Tag(Transform parent, string name, string text, Color color, float x, float y, float w, float h)
        {
            var img = Img(parent, name, UiSprites.Badge, UiPalette.Alpha(color, 0.22f), true, false);
            Place(img, TopLeft, new Vector2(x, -y), new Vector2(w, h));
            var t = Txt(img.transform, "Label", text, 14, color, TextAnchor.MiddleCenter, true);
            FillRect(t.rectTransform);
            return t;
        }

        public static Image Divider(Transform parent, float x, float y, float w, float height = 1f, float alpha = 0.35f)
        {
            var img = Img(parent, "Divider", null, UiPalette.Alpha(UiPalette.Gold, alpha), false, false);
            Place(img, TopLeft, new Vector2(x, -y), new Vector2(w, height));
            return img;
        }

        public static Image VDivider(Transform parent, float x, float y, float h, float width = 1f, float alpha = 0.3f)
        {
            var img = Img(parent, "VDivider", null, UiPalette.Alpha(UiPalette.Gold, alpha), false, false);
            Place(img, TopLeft, new Vector2(x, -y), new Vector2(width, h));
            return img;
        }

        /// <summary>小标题：金色竖条 + 文本。</summary>
        public static TextMeshProUGUI Section(Transform parent, string text, float x, float y, float width = 300f)
        {
            var bar = Img(parent, "SectionBar", null, UiPalette.Gold, false, false);
            Place(bar, TopLeft, new Vector2(x, -y - 2f), new Vector2(3f, 18f));
            var t = Txt(parent, "SectionTitle", text, 18, UiPalette.GoldBright, TextAnchor.MiddleLeft, true);
            Place(t.rectTransform, TopLeft, new Vector2(x + 10f, -y), new Vector2(width, 22f));
            return t;
        }

        /// <summary>属性行：左标签、右数值、底部进度条。</summary>
        public static void StatRow(Transform parent, string name, float x, float y, float width,
            string label, string value, float fill, Color color)
        {
            var row = TL(parent, name, x, y, width, 38f);
            var l = Txt(row, "Label", label, 15, UiPalette.Mist, TextAnchor.MiddleLeft);
            Place(l.rectTransform, TopLeft, Vector2.zero, new Vector2(width * 0.5f, 22f));
            var v = Txt(row, "Value", value, 15, UiPalette.Paper, TextAnchor.MiddleRight, true);
            Place(v.rectTransform, TopRight, new Vector2(0f, -4f), new Vector2(width * 0.5f, 22f));
            var bar = Bar(row, "Bar", fill, color);
            Place((RectTransform)bar.transform.parent, TopLeft, new Vector2(0f, -26f), new Vector2(width, 6f));
        }

        // ---------------- 滚动列表 ----------------

        public static ScrollRect Scroll(Transform parent, string name, out RectTransform content)
        {
            var root = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            hit.raycastTarget = true;

            var viewport = Fill(root, "Viewport", 0f, 0f, 0f, 0f);
            viewport.gameObject.AddComponent<RectMask2D>();

            content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(viewport, false);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;

            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.spacing = 8f;
            layout.padding = new RectOffset(0, 0, 0, 8);
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.childControlWidth = true;
            layout.childControlHeight = true;

            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = root.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 36f;
            return scroll;
        }

        public static Slider MakeSlider(Transform parent, string name, float value)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var slider = go.AddComponent<Slider>();

            var bg = Img(go.transform, "Background", UiSprites.ProgressBg, Color.white, true, true);
            FillRect(bg.rectTransform, 0f, 7f, 0f, 7f);

            var fillArea = Rect(go.transform, "Fill Area", new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), Center, Vector2.zero, new Vector2(-24f, 10f));
            var fill = Img(fillArea, "Fill", UiSprites.ProgressFill, UiPalette.Gold, false, false);
            FillRect(fill.rectTransform);

            var handleArea = Rect(go.transform, "Handle Slide Area", Vector2.zero, Vector2.one, Center, Vector2.zero, Vector2.zero);
            FillRect(handleArea, 12f, 0f, 12f, 0f);
            var handle = Img(handleArea, "Handle", UiSprites.Circle, Color.white, false, true);
            Place(handle, Center, Vector2.zero, new Vector2(24f, 24f));

            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = Mathf.Clamp01(value);
            return slider;
        }

        public static Toggle MakeToggle(Transform parent, string name, bool isOn)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var bg = Img(go.transform, "Background", UiSprites.Slot, Color.white, true, true);
            FillRect(bg.rectTransform);
            var check = Txt(go.transform, "Checkmark", "✓", 18, UiPalette.MalachiteBright, TextAnchor.MiddleCenter, true);
            FillRect(check.rectTransform, 0f, 0f, 0f, 0f);

            var toggle = go.AddComponent<Toggle>();
            toggle.targetGraphic = bg;
            toggle.graphic = check;
            toggle.isOn = isOn;
            go.AddComponent<UiButtonFx>();
            return toggle;
        }

        public static void AddToScroll(RectTransform content, GameObject item, float height)
        {
            var rt = (RectTransform)item.transform;
            rt.SetParent(content, false);
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(0f, height);
            var layout = item.GetComponent<LayoutElement>();
            if (layout == null)
                layout = item.AddComponent<LayoutElement>();
            layout.preferredHeight = height;
            layout.flexibleWidth = 1f;
        }

        // ---------------- 资源 / 预制体 ----------------

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            string leaf = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent))
                EnsureFolder(parent);
            if (!string.IsNullOrEmpty(leaf))
                AssetDatabase.CreateFolder(parent, leaf);
        }

        public static GameObject SavePrefab(GameObject root, string path)
        {
            EnsureFolder(Path.GetDirectoryName(path)?.Replace('\\', '/'));
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            if (prefab == null)
                Debug.LogError("[UI] 预制体保存失败：" + path);
            else
                Debug.Log("[UI] 已生成 " + path);
            UnityEngine.Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            return prefab;
        }

        public static GameObject InstantiateCard(Transform parent, string path, float width, float height)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null)
            {
                Debug.LogError("[UI] 找不到卡片预制体：" + path);
                return null;
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(width, height);
            return go;
        }

        public static void SetActiveAll(GameObject root, bool active)
        {
            if (root != null)
                root.SetActive(active);
        }
    }
}
