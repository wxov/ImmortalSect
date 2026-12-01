using UnityEditor;
using UnityEngine;

namespace ImmortalSect.EditorTools.Art
{
    /// <summary>
    /// 【已弃用】美术资产配置表改用 Python 流程生成，遵循《配置说明.md》：
    ///   运行：python Data/Excel/make_art_table.py
    ///   输出：Data/Excel/9501_ArtAsset_美术资产表.xlsx
    /// </summary>
    public static class ArtCatalogBuilder
    {
        [MenuItem("ImmortalSect/美术资源/生成资产配置表")]
        public static void Build()
        {
            EditorUtility.DisplayDialog(
                "已改用 Python 流程",
                "请在命令行运行：\n\npython Data/Excel/make_art_table.py\n\n输出：Data/Excel/9501_ArtAsset_美术资产表.xlsx",
                "好");
        }
    }
}


