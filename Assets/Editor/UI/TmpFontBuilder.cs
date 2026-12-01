using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using TMPro;

namespace ImmortalSect.EditorTools.UI
{
    /// <summary>
    /// 用「动态字形（Dynamic）」模式从霞鹜文楷 ttf 重新生成 TMP FontAsset，
    /// 解决 Font Asset Creator 里没有 Dynamic 选项、静态字符集缺中文的问题。
    /// </summary>
    public static class TmpFontBuilder
    {
        [MenuItem("ImmortalSect/UI/重新生成霞鹜文楷 TMP 字体(Dynamic)")]
        public static void BuildWenKaiFont()
        {
            BuildOne("LXGWWenKai-Regular");
            BuildOne("LXGWWenKai-Medium");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog(
                "完成",
                "已用 Dynamic 模式重新生成霞鹜文楷 Regular/Medium TMP 字体。\n\n请接着执行：\nImmortalSect/UI/重新生成全部预制体",
                "好");
        }

        private static void BuildOne(string baseName)
        {
            string ttfPath = "Assets/Art/UI/Fonts/" + baseName + ".ttf";
            string assetPath = "Assets/Art/UI/Fonts/" + baseName + " SDF.asset";

            var font = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (font == null)
            {
                Debug.LogWarning("[TmpFontBuilder] 找不到字体：" + ttfPath);
                return;
            }

            // 删除旧资产（连同子资产）。重建后请重新生成预制体以刷新 GUID 引用。
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath) != null)
                AssetDatabase.DeleteAsset(assetPath);

            // 完整重载：SDFAA 抗锯齿 + Dynamic 动态字形（中文按需渲染，不缺字）
            var fontAsset = TMP_FontAsset.CreateFontAsset(
                font,
                90,                      // samplingPointSize
                9,                       // atlasPadding
                GlyphRenderMode.SDFAA,   // renderMode
                1024, 1024,              // atlas 尺寸
                AtlasPopulationMode.Dynamic,
                true);                   // enableMultiAtlasSupport

            if (fontAsset == null)
            {
                Debug.LogError("[TmpFontBuilder] 创建失败：" + baseName);
                return;
            }

            // 预渲染基础字符集，让图集纹理有效（Dynamic 模式下中文仍按需添加）
            const string starter = "0123456789abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ .,!?+-=:/%#@&*（）【】《》、；：。，！？一二三四五六七八九十天地玄黄";
            fontAsset.TryAddCharacters(starter, out _);

            AssetDatabase.CreateAsset(fontAsset, assetPath);
            if (fontAsset.material != null)
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            if (fontAsset.atlasTextures != null)
                foreach (var tex in fontAsset.atlasTextures)
                    if (tex != null)
                        AssetDatabase.AddObjectToAsset(tex, fontAsset);

            Debug.Log("[TmpFontBuilder] 已生成 " + assetPath);
        }
    }
}
