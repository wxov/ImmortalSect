using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ImmortalSect.Presentation.UI;
using ImmortalSect.Framework.UI;

namespace ImmortalSect.EditorTools.UI
{
    internal static partial class UiPrefabBuilder
    {
        // ---------------- 工作订单 ----------------

        private static void BuildWorkOrderPanel(Transform buildRoot)
        {
            var window = NewPanel(buildRoot, "WorkOrderPanel", UiPanel.PanelKind.List,
                new Vector2(1100f, 760f), true, out var panel);
            Header(window, "工作订单", "09 §3.8 · 弟子按优先级自动执行", "单", UiPalette.Ochre);

            TabBar(window, new[] { "全部", "清理", "建造", "开垦", "采集", "炼制" }, 28f, 96f, 0, 82f, 8f);
            var sort = UiGen.Txt(window, "Sort", "按优先级排序", 13, UiPalette.Mist, TextAnchor.MiddleRight);
            UiGen.PutTR(sort.rectTransform, 28f, 102f, 140f, 24f);

            var list = Inner(window, "ListPanel", 28f, 144f, 1044f, 540f);
            var scroll = UiGen.Scroll(list.transform, "List", out var content);
            UiGen.PutTL(scroll, 12f, 12f, 1020f, 516f);
            for (int i = 0; i < 5; i++)
                AddListCard(content, UiPrefabs.WorkOrderItem, 80f, go => StyleWorkOrder(go, i));

            var info = UiGen.Txt(window, "FooterInfo", "待处理 4 · 已完成 12 · 取消订单不返还材料", 13, UiPalette.Mist, TextAnchor.MiddleLeft);
            UiGen.PutBL(info.rectTransform, 28f, 30f, 700f, 20f);
            UiGen.BtnAt(window, "CloseFooter", "关闭", UiGen.BottomRight, new Vector2(-28f, 20f), new Vector2(120f, 44f), UiGen.BtnStyle.Secondary, 16);

            UiGen.SavePrefab(panel.gameObject, UiPrefabs.WorkOrderPanel);
        }

        private static void StyleWorkOrder(GameObject go, int index)
        {
            string[] types = { "建造", "清理", "开垦", "采集", "炼制" };
            string[] targets = { "空地 (12, 8)", "废墟 (4, 9)", "荒地 (7, 3)", "灵矿 (15, 6)", "丹房" };
            string[] assignees = { "云无咎", "林清音", "赵铁柱", "苏婉", "韩立" };
            int[] priorities = { 4, 3, 2, 5, 3 };
            float[] progress = { 0.68f, 0.32f, 0.9f, 0.12f, 0.55f };
            Color[] colors = { UiPalette.Gold, UiPalette.Mist, UiPalette.Ochre, UiPalette.AzuriteBright, UiPalette.CinnabarBright };
            int i = index % types.Length;

            SetText(go.transform, "Target", targets[i]);
            SetText(go.transform, "Assignee", assignees[i]);
            SetText(go.transform, "Percent", Mathf.RoundToInt(progress[i] * 100f) + "%");
            SetText(go.transform, "Type/Label", types[i]);

            var type = go.transform.Find("Type");
            if (type != null)
            {
                var img = type.GetComponent<Image>();
                var text = type.Find("Label")?.GetComponent<TMP_Text>();
                if (img != null) img.color = UiPalette.Alpha(colors[i], 0.22f);
                if (text != null) text.color = colors[i];
            }

            for (int p = 0; p < 5; p++)
            {
                var pip = go.transform.Find("Pip" + (p + 1))?.GetComponent<Image>();
                if (pip != null)
                    pip.color = p < priorities[i] ? UiPalette.Gold : UiPalette.Ink700;
            }

            var bar = go.transform.Find("Progress/Fill")?.GetComponent<Image>();
            if (bar != null) bar.fillAmount = progress[i];
        }

        // ---------------- 世界地图 ----------------

        private static void BuildWorldMapPanel(Transform buildRoot)
        {
            var window = NewPanel(buildRoot, "WorldMapPanel", UiPanel.PanelKind.Info,
                new Vector2(1600f, 900f), true, out var panel);
            Header(window, "世界地图", "09 §3.2 / 07 · 节点式地图 · 迷雾探索 · 魔潮预警", "界", UiPalette.AzuriteBright);

            var map = Inner(window, "MapPanel", 28f, 100f, 1150f, 720f);
            var mr = map.rectTransform;

            // 网格参考线
            for (int i = 1; i < 12; i++)
            {
                var v = UiGen.Img(mr, "GridV" + i, null, UiPalette.Alpha(UiPalette.Gold, 0.05f), false, false);
                UiGen.Place(v, UiGen.TopLeft, new Vector2(i * 95f, 0f), new Vector2(1f, 720f));
            }
            for (int i = 1; i < 7; i++)
            {
                var h = UiGen.Img(mr, "GridH" + i, null, UiPalette.Alpha(UiPalette.Gold, 0.05f), false, false);
                UiGen.Place(h, UiGen.TopLeft, new Vector2(0f, -i * 100f), new Vector2(1150f, 1f));
            }

            Vector2 sect = new Vector2(575f, 360f);
            Vector2 city = new Vector2(350f, 470f);
            Vector2 market = new Vector2(760f, 500f);
            Vector2 secret = new Vector2(880f, 340f);
            Vector2 blessed = new Vector2(420f, 200f);
            Vector2 demon = new Vector2(980f, 140f);
            Vector2 peril = new Vector2(650f, 110f);

            MapLink(mr, sect, city, UiPalette.Gold);
            MapLink(mr, sect, market, UiPalette.Gold);
            MapLink(mr, city, blessed, UiPalette.MalachiteBright);
            MapLink(mr, market, secret, UiPalette.VioletBright);
            MapLink(mr, secret, demon, UiPalette.CinnabarBright);
            MapLink(mr, blessed, peril, UiPalette.Ochre);
            MapLink(mr, peril, demon, UiPalette.CinnabarBright);

            MapNode(mr, "NodeSect", "宗", "宗门驻地", sect, UiPalette.GoldBright, true);
            MapNode(mr, "NodeCity", "城", "凡人国度", city, UiPalette.AzuriteBright, true);
            MapNode(mr, "NodeMarket", "坊", "坊市", market, UiPalette.MalachiteBright, true);
            MapNode(mr, "NodeSecret", "秘", "青云山秘境", secret, UiPalette.VioletBright, true);
            MapNode(mr, "NodeBlessed", "福", "灵泉福地", blessed, UiPalette.MalachiteBright, true);
            MapNode(mr, "NodePeril", "险", "黑风险地", peril, UiPalette.Ochre, false);
            MapNode(mr, "NodeDemon", "魔", "黑风魔域", demon, UiPalette.CinnabarBright, false);

            var fog = UiGen.Img(mr, "Fog", UiSprites.Badge, UiPalette.Alpha(UiPalette.Ink900, 0.82f), true, true);
            var fogRect = fog.rectTransform;
            fogRect.anchorMin = fogRect.anchorMax = Vector2.zero;
            fogRect.pivot = new Vector2(0.5f, 0.5f);
            fogRect.anchoredPosition = new Vector2(980f, 140f);
            fogRect.sizeDelta = new Vector2(180f, 120f);

            var detail = Inner(window, "NodeDetail", 1194f, 100f, 378f, 720f);
            var dt = detail.transform;
            var icon = UiGen.Img(dt, "Icon", UiSprites.Circle, Color.white, false, false);
            UiGen.PutTC(icon, 0f, 28f, 96f, 96f);
            var glyph = UiGen.Txt(icon.transform, "Glyph", "秘", 38, UiPalette.VioletBright, TextAnchor.MiddleCenter, true);
            UiGen.FillRect(glyph.rectTransform);

            var name = UiGen.Txt(dt, "Name", "青云山秘境", 24, UiPalette.Paper, TextAnchor.MiddleCenter, true);
            UiGen.PutTC(name.rectTransform, 0f, 138f, 330f, 32f);
            UiGen.Tag(dt, "Type", "秘境 · 玄阶", UiPalette.VioletBright, 134f, 178f, 110f, 22f);

            var desc = UiGen.Wrapped(dt, "Desc", "青云山深处的上古洞府，灵力充沛。探索可获得玄阶功法与珍稀材料，但有魔族游荡。", 13, UiPalette.Mist);
            UiGen.PutTL(desc.rectTransform, 24f, 216f, 330f, 100f);

            UiGen.Section(dt, "进入条件", 24f, 330f, 300f);
            DetailRow(dt, "Realm", 24f, 360f, "境界", "筑基 · 三层", UiPalette.GoldBright);
            DetailRow(dt, "Reputation", 24f, 392f, "声望", "100 / 320", UiPalette.MalachiteBright);
            DetailRow(dt, "Team", 24f, 424f, "队伍", "3 / 5", UiPalette.AzuriteBright);

            UiGen.Section(dt, "预计奖励", 24f, 466f, 300f);
            var reward = UiGen.Wrapped(dt, "Reward", "玄阶功法 ×1 · 灵石 500 · 珍稀材料 ×2", 14, UiPalette.GoldBright);
            UiGen.PutTL(reward.rectTransform, 24f, 492f, 330f, 48f);
            var warning = UiGen.Txt(dt, "Warning", "魔潮预警：3 天后抵达，建议先提升战力", 12, UiPalette.CinnabarBright, TextAnchor.MiddleLeft);
            UiGen.PutTL(warning.rectTransform, 24f, 550f, 330f, 20f);

            UiGen.BtnAt(dt, "MarchButton", "出征", UiGen.BottomLeft, new Vector2(24f, 24f), new Vector2(140f, 48f), UiGen.BtnStyle.Primary, 17);
            UiGen.BtnAt(dt, "ExploreButton", "探索", UiGen.BottomLeft, new Vector2(176f, 24f), new Vector2(120f, 48f), UiGen.BtnStyle.Secondary, 17);

            var legend = UiGen.Txt(window, "Legend", "秘境阶位", 12, UiPalette.Mist, TextAnchor.MiddleLeft);
            UiGen.PutBL(legend.rectTransform, 30f, 26f, 90f, 20f);
            UiGen.Tag(window, "TierHuang", "黄", UiPalette.Ochre, 110f, 854f, 40f, 20f);
            UiGen.Tag(window, "TierXuan", "玄", UiPalette.AzuriteBright, 156f, 854f, 40f, 20f);
            UiGen.Tag(window, "TierDi", "地", UiPalette.VioletBright, 202f, 854f, 40f, 20f);
            UiGen.Tag(window, "TierTian", "天", UiPalette.GoldBright, 248f, 854f, 40f, 20f);
            UiGen.BtnAt(window, "CloseFooter", "关闭", UiGen.BottomRight, new Vector2(-28f, 20f), new Vector2(120f, 44f), UiGen.BtnStyle.Secondary, 16);

            UiGen.SavePrefab(panel.gameObject, UiPrefabs.WorldMapPanel);
        }

        private static void MapLink(RectTransform map, Vector2 from, Vector2 to, Color color)
        {
            Vector2 delta = to - from;
            float length = delta.magnitude;
            var img = UiGen.Img(map, "Link", null, UiPalette.Alpha(color, 0.35f), false, false);
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = from;
            rt.sizeDelta = new Vector2(length, 2f);
            rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        }

        private static void MapNode(RectTransform map, string name, string glyph, string label, Vector2 pos, Color color, bool explored)
        {
            var img = UiGen.Img(map, name, UiSprites.Circle, Color.white, false, true);
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(88f, 88f);
            var button = img.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.highlightedColor = new Color(1f, 1f, 1f, 0.82f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            button.colors = colors;
            img.gameObject.AddComponent<UiButtonFx>();

            var glyphText = UiGen.Txt(img.transform, "Glyph", glyph, 32, explored ? color : UiPalette.Alpha(color, 0.5f), TextAnchor.MiddleCenter, true);
            UiGen.FillRect(glyphText.rectTransform);
            var nameText = UiGen.Txt(img.transform, "Label", label, 12, explored ? UiPalette.Paper : UiPalette.Mist, TextAnchor.MiddleCenter);
            UiGen.Place(nameText.rectTransform, UiGen.BottomCenter, new Vector2(0f, -18f), new Vector2(160f, 20f));
        }

        private static void DetailRow(Transform parent, string name, float x, float y, string label, string value, Color color)
        {
            var l = UiGen.Txt(parent, "Label_" + name, label, 13, UiPalette.Mist, TextAnchor.MiddleLeft);
            UiGen.PutTL(l.rectTransform, x, y, 100f, 22f);
            var v = UiGen.Txt(parent, "Value_" + name, value, 14, color, TextAnchor.MiddleRight, true);
            UiGen.PutTR(v.rectTransform, x, y, 200f, 22f);
        }
    }
}
