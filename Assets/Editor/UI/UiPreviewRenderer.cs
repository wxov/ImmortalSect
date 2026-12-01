using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using ImmortalSect.Presentation.UI;
using ImmortalSect.Framework.UI;

namespace ImmortalSect.EditorTools.UI
{
    /// <summary>
    /// 把每个 UI 预制体实例化到临时场景，用 ScreenSpaceCamera + RenderTexture 渲染成 PNG，
    /// 便于在 Unity 外快速验收布局/配色。预览图输出到 Doc/UI预制体/预览/。
    /// </summary>
    internal static class UiPreviewRenderer
    {
        public const string Dir = "Doc/UI预制体/预览";
        private const int FullWidth = 1920;
        private const int FullHeight = 1080;

        public static void RenderAll()
        {
            Debug.Log("[UI] 开始渲染预览，输出目录 " + Dir);
            Directory.CreateDirectory(Absolute(Dir));
            foreach (var stale in Directory.GetFiles(Absolute(Dir), "*.png"))
                File.Delete(stale);
            Texture2D background = null;
            int rendered = 0;
            try
            {
                background = BuildBackground(FullWidth, FullHeight);
                foreach (var path in UiPrefabs.All)
                {
                    if (path == UiPrefabs.TipsContainer || path == UiPrefabs.UIRoot)
                        continue;
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (prefab == null)
                    {
                        Debug.LogWarning("[UI] 预览跳过（预制体不存在）：" + path);
                        continue;
                    }
                    RenderOne(prefab, path, background, rendered);
                    rendered++;
                }
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
            finally
            {
                if (background != null)
                    UnityEngine.Object.DestroyImmediate(background);
            }
            UiPrefabValidation.WriteReport();
            Debug.Log($"[UI] 预览渲染完成：{rendered} 张 → {Dir}");
        }

        private static void RenderOne(GameObject prefab, string path, Texture2D background, int index)
        {
            var size = PreviewSize(path, prefab);
            int w = size.x;
            int h = size.y;
            Debug.Log($"[UI] 渲染 {path} ({w}×{h})");

            var rig = new GameObject("PreviewRig");
            var camGo = new GameObject("PreviewCamera", typeof(Camera));
            camGo.transform.SetParent(rig.transform, false);
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = UiPalette.Ink900;
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.nearClipPlane = 0.01f;
            cam.farClipPlane = 100f;
            cam.cullingMask = 1 << 5;
            cam.allowHDR = false;

            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            rt.antiAliasing = 4;
            cam.targetTexture = rt;

            var canvasGo = new GameObject("PreviewCanvas", typeof(Canvas), typeof(GraphicRaycaster));
            canvasGo.layer = 5;
            canvasGo.transform.SetParent(rig.transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 10f;
            canvas.sortingOrder = 0;

            var bgGo = new GameObject("Background", typeof(RectTransform), typeof(RawImage));
            bgGo.layer = 5;
            bgGo.transform.SetParent(canvasGo.transform, false);
            var bgImage = bgGo.GetComponent<RawImage>();
            bgImage.texture = background;
            bgImage.raycastTarget = false;
            var bgRect = (RectTransform)bgGo.transform;
            UiGen.FillRect(bgRect);
            float cover = Mathf.Max(w / (float)FullWidth, h / (float)FullHeight);
            float uvW = w / (FullWidth * cover);
            float uvH = h / (FullHeight * cover);
            bgImage.uvRect = new Rect((1f - uvW) * 0.5f, (1f - uvH) * 0.5f, uvW, uvH);

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, canvasGo.transform);
            SetLayer(instance, 5);
            instance.SetActive(true);
            UiFonts.ApplyTo(instance);

            Canvas.ForceUpdateCanvases();
            var instanceRect = (RectTransform)instance.transform;
            if (instanceRect.rect.width > 0f)
                LayoutRebuilder.ForceRebuildLayoutImmediate(instanceRect);
            Canvas.ForceUpdateCanvases();

            var label = MakeLabel(canvasGo.transform, path, w, h);
            Canvas.ForceUpdateCanvases();

            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0f, 0f, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = null;

            string file = Path.Combine(Dir, $"{index:00}-{Path.GetFileNameWithoutExtension(path)}.png");
            File.WriteAllBytes(Absolute(file), tex.EncodeToPNG());

            UnityEngine.Object.DestroyImmediate(tex);
            UnityEngine.Object.DestroyImmediate(instance);
            UnityEngine.Object.DestroyImmediate(rig);
            UnityEngine.Object.DestroyImmediate(rt);
            Debug.Log("[UI] 预览 " + file);
        }

        private static Text MakeLabel(Transform canvas, string path, int width, int height)
        {
            var go = new GameObject("Caption", typeof(RectTransform));
            go.layer = 5;
            go.transform.SetParent(canvas, false);
            var text = go.AddComponent<Text>();
            text.font = UiFonts.Ui;
            text.text = $"{Path.GetFileNameWithoutExtension(path)}  ·  {DocRef(path)}";
            text.fontSize = 16;
            text.color = UiPalette.Alpha(UiPalette.Paper, 0.8f);
            text.alignment = TextAnchor.MiddleLeft;
            text.raycastTarget = false;
            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
            shadow.effectDistance = new Vector2(1f, -1f);

            text.alignment = TextAnchor.MiddleCenter;
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -12f);
            rect.sizeDelta = new Vector2(Mathf.Min(width - 36f, 900f), 24f);
            return text;
        }

        private static Vector2Int PreviewSize(string path, GameObject prefab)
        {
            if (path.Contains("/Cards/") || path == UiPrefabs.TipsItem)
            {
                var rt = prefab.GetComponent<RectTransform>();
                int w = Mathf.CeilToInt(rt.sizeDelta.x + 140f);
                int h = Mathf.CeilToInt(rt.sizeDelta.y + 140f);
                return new Vector2Int(Mathf.Max(w, 480), Mathf.Max(h, 260));
            }
            return new Vector2Int(FullWidth, FullHeight);
        }

        private static string DocRef(string path)
        {
            string name = Path.GetFileNameWithoutExtension(path);
            switch (name)
            {
                case "HUD": return "09 §2.1 常驻信息 / 美术规范 §5 HUD 悬浮式";
                case "MenuDrawer": return "09 §2 左侧主导航 / 美术规范 §5";
                case "ConfirmModal": return "09 §6.2 弹窗分级 / 10 §10.7 确认文案";
                case "TipsItem":
                case "TipsContainer": return "09 §6.3 Tips 广播通知";
                case "DisciplePanel": return "09 §3.4 弟子面板";
                case "HeroPanel": return "09 §3.3 主角面板 / 05 主角成长";
                case "WarehousePanel": return "09 §3.6 仓库面板";
                case "QuestPanel": return "09 §3.5 任务面板 / 04 任务系统";
                case "BuildingPanel": return "09 §3.7 建筑面板";
                case "RecruitPanel": return "09 §4.1 招收弟子 / 美术规范 §6.5";
                case "GuidePanel": return "09 §5 新手引导";
                case "WorkOrderPanel": return "09 §3.8 工作订单面板";
                case "WorldMapPanel": return "09 §3.2 世界地图 / 07 世界地图";
                case "DiscipleCard": return "09 §3.4 弟子卡片信息";
                case "QuestItem": return "09 §3.5 任务列表项";
                case "ResourceSlot": return "09 §3.6 仓库资源格";
                case "WorkOrderItem": return "09 §3.8 订单条目";
                case "SaveSlotItem": return "10 §10.4 存档选择";
                case "MainMenu": return "10 §10.2 主菜单主屏";
                case "NewGamePanel": return "10 §10.3 新游戏设置";
                case "SaveSelectPanel": return "10 §10.4 存档选择屏";
                case "SettingsPanel": return "10 §10.5 设置屏";
                case "PausePanel": return "10 §10.6 暂停菜单";
                default: return "UI 规范";
            }
        }

        // ---------------- 程序化背景（验收预览用，不进游戏） ----------------

        private static Texture2D BuildBackground(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            var pixels = new Color[w * h];
            Color top = UiPalette.Hex("#0E131A");
            Color horizon = UiPalette.Hex("#2A3442");
            Color bottom = UiPalette.Hex("#0B0E13");
            Color moon = UiPalette.Hex("#E8C06A");

            var layers = new[]
            {
                new MountainLayer(0.42f, 46f, 0.0042f, 1.2f, UiPalette.Hex("#1B2430")),
                new MountainLayer(0.32f, 74f, 0.0031f, 3.4f, UiPalette.Hex("#151C26")),
                new MountainLayer(0.21f, 104f, 0.0023f, 5.1f, UiPalette.Hex("#0F151D")),
            };

            for (int y = 0; y < h; y++)
            {
                float t = y / (float)(h - 1);
                Color rowSky = t < 0.55f
                    ? Color.Lerp(bottom, horizon, t / 0.55f)
                    : Color.Lerp(horizon, top, (t - 0.55f) / 0.45f);

                for (int x = 0; x < w; x++)
                {
                    Color sky = rowSky;
                    float dx = x - w * 0.76f;
                    float dy = y - h * 0.78f;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float glow = Mathf.Clamp01(1f - dist / 300f);
                    sky = Color.Lerp(sky, moon, glow * glow * 0.16f);
                    float disc = Mathf.Clamp01((54f - dist) / 3f);
                    if (disc > 0f)
                        sky = Color.Lerp(sky, UiPalette.Paper, disc * 0.8f);

                    for (int i = 0; i < layers.Length; i++)
                    {
                        var layer = layers[i];
                        float ridge = layer.Base * h
                                      + Mathf.Sin(x * layer.Freq + layer.Phase) * layer.Amplitude
                                      + Mathf.Sin(x * layer.Freq * 2.7f + layer.Phase * 1.7f) * layer.Amplitude * 0.38f;
                        if (y < ridge)
                        {
                            float depth = Mathf.Clamp01((ridge - y) / 120f);
                            sky = Color.Lerp(sky, layer.Color, 0.55f + depth * 0.45f);
                            break;
                        }
                    }

                    // 边缘暗角
                    float nx = Mathf.Abs(x / (float)w - 0.5f) * 2f;
                    float ny = Mathf.Abs(y / (float)h - 0.5f) * 2f;
                    float vignette = Mathf.Clamp01(1f - (nx * nx + ny * ny) * 0.22f);
                    sky *= 0.82f + 0.18f * vignette;

                    pixels[y * w + x] = sky;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private sealed class MountainLayer
        {
            public readonly float Base;
            public readonly float Amplitude;
            public readonly float Freq;
            public readonly float Phase;
            public readonly Color Color;

            public MountainLayer(float baseHeight, float amplitude, float freq, float phase, Color color)
            {
                Base = baseHeight;
                Amplitude = amplitude;
                Freq = freq;
                Phase = phase;
                Color = color;
            }
        }

        private static void SetLayer(GameObject root, int layer)
        {
            root.layer = layer;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = layer;
        }

        private static string Absolute(string assetPath)
        {
            return Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
        }
    }
}
