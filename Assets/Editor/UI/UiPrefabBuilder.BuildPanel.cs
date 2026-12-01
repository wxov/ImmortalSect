using UnityEngine;
using ImmortalSect.Presentation.Scene;
using ImmortalSect.Presentation.UI;
using ImmortalSect.Framework.UI;

namespace ImmortalSect.EditorTools.UI
{
    internal static partial class UiPrefabBuilder
    {
        // ---------------- 建造菜单 ----------------

        private static void BuildBuildPanel(Transform buildRoot)
        {
            var window = NewPanel(buildRoot, "BuildPanel", UiPanel.PanelKind.Info,
                new Vector2(620f, 760f), true, out var panel);
            Header(window, "宗门建造", "开荒 · 建造 · 选工具（B 键开关）", "建", UiPalette.Ochre);

            // 工具按钮行（统一 Secondary，选中态由控制器上色高亮）
            UiGen.TLBtn(window, "ToolSelect", "选择", 28f, 88f, 104f, 44f, UiGen.BtnStyle.Secondary, 15);
            UiGen.TLBtn(window, "ToolClear", "清理", 140f, 88f, 104f, 44f, UiGen.BtnStyle.Secondary, 15);
            UiGen.TLBtn(window, "ToolDig", "挖掘", 252f, 88f, 104f, 44f, UiGen.BtnStyle.Secondary, 15);
            UiGen.TLBtn(window, "ToolReclaim", "开垦", 364f, 88f, 104f, 44f, UiGen.BtnStyle.Secondary, 15);
            UiGen.TLBtn(window, "ToolBuild", "建造", 476f, 88f, 116f, 44f, UiGen.BtnStyle.Secondary, 15);

            // 建筑网格（3 列 × 6 行）
            UiGen.Section(window, "选择建筑", 28f, 156f, 300f);
            for (int i = 0; i < BuildCatalog.Count; i++)
            {
                int col = i % 3;
                int row = i / 3;
                float x = 28f + col * 188f;
                float y = 200f + row * 46f;
                UiGen.TLBtn(window, "Build_" + i, BuildCatalog.Name(i), x, y, 176f, 40f, UiGen.BtnStyle.Secondary, 14);
            }

            // 状态 / 当前信息
            var status = UiGen.Txt(window, "Status", "灵石 · 声望 · 弟子 · 订单", 13, UiPalette.Mist, TextAnchor.MiddleLeft);
            UiGen.PutTL(status.rectTransform, 28f, 496f, 560f, 20f);
            var cur = UiGen.Txt(window, "ToolInfo", "当前：选择", 14, UiPalette.GoldBright, TextAnchor.MiddleLeft, true);
            UiGen.PutTL(cur.rectTransform, 28f, 522f, 560f, 22f);

            UiGen.BtnAt(window, "CloseFooter", "关闭", UiGen.BottomRight, new Vector2(-28f, 20f), new Vector2(120f, 44f), UiGen.BtnStyle.Secondary, 16);

            UiGen.SavePrefab(panel.gameObject, UiPrefabs.BuildPanel);
        }
    }
}
