using System.IO;
using UnityEditor;
using UnityEngine;
using ImmortalSect.Presentation.UI;
using ImmortalSect.Framework.UI;

namespace ImmortalSect.EditorTools.UI
{
    /// <summary>
    /// 生成 UI 用的九宫格 Sprite（扁平纯色 + 1~2px 描边 + 圆角），
    /// 遵循 `美术与UI设计规范.md` §5 胶囊样式与 §9 UGUI 接入（Sliced / 1px border）。
    /// 所有贴图程序化生成，不依赖外部美术资源。
    /// </summary>
    internal static class UiSprites
    {
        public const string Dir = "Assets/Art/UI/Sprites";

        public static Sprite Capsule;
        public static Sprite Panel;
        public static Sprite PanelInner;
        public static Sprite PanelPaper;
        public static Sprite ButtonNormal;
        public static Sprite ButtonHover;
        public static Sprite ButtonPressed;
        public static Sprite ButtonDisabled;
        public static Sprite ButtonGold;
        public static Sprite ButtonDanger;
        public static Sprite Slot;
        public static Sprite ProgressBg;
        public static Sprite ProgressFill;
        public static Sprite Circle;
        public static Sprite Ring;
        public static Sprite Badge;
        public static Sprite Dot;
        public static Sprite Triangle;
        public static Sprite MenuBackground;

        /// <summary>确保目录与全部 Sprite 存在；force=true 时重画贴图。</summary>
        public static void EnsureAll(bool force = false)
        {
            Directory.CreateDirectory(Absolute(Dir));

            Capsule = Rounded("capsule_dark", 96, 96, 30f, 2f,
                UiPalette.Alpha(UiPalette.Ink900, 0.88f), UiPalette.Alpha(UiPalette.Gold, 0.85f), 32, force);

            Panel = Rounded("panel_dark", 96, 96, 16f, 2f,
                UiPalette.Alpha(UiPalette.Ink800, 0.98f), UiPalette.Alpha(UiPalette.Gold, 0.8f), 18, force);

            PanelInner = Rounded("panel_inner", 96, 96, 12f, 1.5f,
                UiPalette.Alpha(UiPalette.Ink900, 0.6f), UiPalette.Ink700, 14, force);

            PanelPaper = Rounded("panel_paper", 96, 96, 16f, 2f,
                UiPalette.Paper, UiPalette.Ochre, 18, force);

            ButtonNormal = Rounded("btn_normal", 64, 64, 10f, 1.5f,
                UiPalette.Alpha(UiPalette.Ink700, 0.94f), UiPalette.Alpha(UiPalette.Gold, 0.75f), 12, force);

            ButtonHover = Rounded("btn_hover", 64, 64, 10f, 1.5f,
                UiPalette.Hex("#4A5666"), UiPalette.GoldBright, 12, force);

            ButtonPressed = Rounded("btn_pressed", 64, 64, 10f, 1.5f,
                UiPalette.Ink800, UiPalette.Ochre, 12, force);

            ButtonDisabled = Rounded("btn_disabled", 64, 64, 10f, 1.5f,
                UiPalette.Alpha(UiPalette.Ink800, 0.62f), UiPalette.Alpha(UiPalette.Mist, 0.35f), 12, force);

            ButtonGold = Rounded("btn_gold", 64, 64, 10f, 1.5f,
                UiPalette.Gold, UiPalette.GoldBright, 12, force);

            ButtonDanger = Rounded("btn_danger", 64, 64, 10f, 1.5f,
                UiPalette.Alpha(UiPalette.Cinnabar, 0.94f), UiPalette.CinnabarBright, 12, force);

            Slot = Rounded("slot", 64, 64, 10f, 1.5f,
                UiPalette.Alpha(UiPalette.Ink900, 0.78f), UiPalette.Ink700, 12, force);

            ProgressBg = Rounded("progress_bg", 64, 32, 8f, 1f,
                UiPalette.Alpha(UiPalette.Ink900, 0.92f), UiPalette.Ink700, 10, force);

            ProgressFill = Rounded("progress_fill", 64, 32, 8f, 0f,
                Color.white, Color.clear, 10, force);

            Circle = Rounded("circle_dark", 96, 96, 48f, 2f,
                UiPalette.Alpha(UiPalette.Ink700, 0.96f), UiPalette.Alpha(UiPalette.Gold, 0.9f), 0, force);

            Ring = Rounded("ring_gold", 128, 128, 60f, 3f,
                Color.clear, UiPalette.Alpha(UiPalette.GoldBright, 0.95f), 0, force);

            Badge = Rounded("badge", 48, 48, 10f, 0f, Color.white, Color.clear, 12, force);

            Dot = Rounded("dot", 32, 32, 16f, 0f, Color.white, Color.clear, 0, force);

            Triangle = MakeTriangle("arrow_gold", 48, UiPalette.GoldBright, force);

            MenuBackground = MakeMenuBackground("menu_bg", 1280, 720, force);
        }

        /// <summary>主菜单背景：夜色 + 明月 + 三层远山剪影（程序化，无外部资源）。</summary>
        private static Sprite MakeMenuBackground(string name, int w, int h, bool force)
        {
            string path = Dir + "/" + name + ".png";
            string absolute = Absolute(path);
            if (force || !File.Exists(absolute))
            {
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                var pixels = new Color[w * h];
                Color top = UiPalette.Hex("#0B1018");
                Color horizon = UiPalette.Hex("#27313F");
                Color moon = UiPalette.Hex("#E8C06A");
                Color[] layers = { UiPalette.Hex("#1A2330"), UiPalette.Hex("#131A24"), UiPalette.Hex("#0D131B") };
                for (int y = 0; y < h; y++)
                {
                    float t = y / (float)(h - 1);
                    Color rowSky = t < 0.58f
                        ? Color.Lerp(UiPalette.Hex("#080C12"), horizon, t / 0.58f)
                        : Color.Lerp(horizon, top, (t - 0.58f) / 0.42f);
                    for (int x = 0; x < w; x++)
                    {
                        Color sky = rowSky;
                        float dx = x - w * 0.74f;
                        float dy = y - h * 0.76f;
                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                        float glow = Mathf.Clamp01(1f - dist / 230f);
                        sky = Color.Lerp(sky, moon, glow * glow * 0.18f);
                        float disc = Mathf.Clamp01((40f - dist) / 2f);
                        if (disc > 0f)
                            sky = Color.Lerp(sky, UiPalette.Paper, disc * 0.85f);

                        for (int i = 0; i < layers.Length; i++)
                        {
                            float baseY = (0.40f - i * 0.09f) * h;
                            float ridge = baseY
                                          + Mathf.Sin(x * (0.006f - i * 0.0012f) + i * 1.7f) * (42f + i * 26f)
                                          + Mathf.Sin(x * (0.016f - i * 0.002f) + i * 3.1f) * (16f + i * 10f);
                            if (y < ridge)
                            {
                                sky = Color.Lerp(sky, layers[i], 0.72f);
                                break;
                            }
                        }

                        float nx = Mathf.Abs(x / (float)w - 0.5f) * 2f;
                        float ny = Mathf.Abs(y / (float)h - 0.5f) * 2f;
                        sky *= 0.84f + 0.16f * Mathf.Clamp01(1f - (nx * nx + ny * ny) * 0.2f);
                        pixels[y * w + x] = sky;
                    }
                }
                tex.SetPixels(pixels);
                tex.Apply();
                File.WriteAllBytes(absolute, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }

            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
                return null;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.spriteBorder = Vector4.zero;
            importer.alphaIsTransparency = false;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 2048;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Sprite Rounded(string name, int w, int h, float radius, float borderWidth,
            Color fill, Color border, int slice, bool force)
        {
            string path = Dir + "/" + name + ".png";
            string absolute = Absolute(path);
            if (force || !File.Exists(absolute))
            {
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                var pixels = new Color32[w * h];
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        float px = x + 0.5f - w * 0.5f;
                        float py = y + 0.5f - h * 0.5f;
                        float d = RoundedBox(px, py, w, h, radius);
                        float coverage = Mathf.Clamp01(0.5f - d);
                        if (coverage <= 0f)
                        {
                            pixels[y * w + x] = new Color32(0, 0, 0, 0);
                            continue;
                        }

                        float borderAlpha = borderWidth <= 0f ? 0f : Mathf.Clamp01(d + borderWidth + 0.5f);
                        var c = Composite(fill, border, coverage, borderAlpha);
                        pixels[y * w + x] = c;
                    }
                }
                tex.SetPixels32(pixels);
                tex.Apply();
                File.WriteAllBytes(absolute, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }

            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
                return null;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.spriteBorder = slice > 0 ? new Vector4(slice, slice, slice, slice) : Vector4.zero;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 256;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Sprite MakeTriangle(string name, int size, Color color, bool force)
        {
            string path = Dir + "/" + name + ".png";
            string absolute = Absolute(path);
            if (force || !File.Exists(absolute))
            {
                const int samples = 4;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                var pixels = new Color32[size * size];
                Vector2 a = new Vector2(0.14f, 0.16f) * size;
                Vector2 b = new Vector2(0.14f, 0.84f) * size;
                Vector2 c = new Vector2(0.88f, 0.5f) * size;

                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        int inside = 0;
                        for (int sy = 0; sy < samples; sy++)
                        {
                            for (int sx = 0; sx < samples; sx++)
                            {
                                var p = new Vector2(x + (sx + 0.5f) / samples, y + (sy + 0.5f) / samples);
                                if (PointInTriangle(p, a, b, c))
                                    inside++;
                            }
                        }

                        if (inside == 0)
                        {
                            pixels[y * size + x] = new Color32(0, 0, 0, 0);
                            continue;
                        }

                        var cc = color;
                        cc.a *= inside / (float)(samples * samples);
                        pixels[y * size + x] = cc;
                    }
                }

                tex.SetPixels32(pixels);
                tex.Apply();
                File.WriteAllBytes(absolute, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }

            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
                return null;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.spriteBorder = Vector4.zero;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Color32 Composite(Color fill, Color border, float coverage, float borderAlpha)
        {
            float fa = fill.a * coverage;
            float ba = border.a * coverage * borderAlpha;
            float outA = ba + fa * (1f - ba);
            if (outA <= 0.0001f)
                return new Color32(0, 0, 0, 0);
            var rgb = (new Vector3(border.r, border.g, border.b) * ba
                       + new Vector3(fill.r, fill.g, fill.b) * fa * (1f - ba)) / outA;
            return new Color32(
                (byte)Mathf.Clamp(Mathf.RoundToInt(rgb.x * 255f), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(rgb.y * 255f), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(rgb.z * 255f), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(outA * 255f), 0, 255));
        }

        private static float RoundedBox(float px, float py, float w, float h, float r)
        {
            r = Mathf.Min(r, Mathf.Min(w, h) * 0.5f);
            float qx = Mathf.Abs(px) - (w * 0.5f - r);
            float qy = Mathf.Abs(py) - (h * 0.5f - r);
            float ax = Mathf.Max(qx, 0f);
            float ay = Mathf.Max(qy, 0f);
            return Mathf.Sqrt(ax * ax + ay * ay) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }

        private static bool PointInTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = Sign(p, a, b);
            float d2 = Sign(p, b, c);
            float d3 = Sign(p, c, a);
            bool negative = d1 < 0f || d2 < 0f || d3 < 0f;
            bool positive = d1 > 0f || d2 > 0f || d3 > 0f;
            return !(negative && positive);
        }

        private static float Sign(Vector2 p1, Vector2 p2, Vector2 p3)
        {
            return (p1.x - p3.x) * (p2.y - p3.y) - (p2.x - p3.x) * (p1.y - p3.y);
        }

        private static string Absolute(string assetPath)
        {
            return Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
        }
    }
}
