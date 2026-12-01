using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ImmortalSect.Presentation.UI;
using ImmortalSect.Framework.UI;

namespace ImmortalSect.EditorTools.UI
{
    internal static partial class UiPrefabBuilder
    {
        private static void BuildInGame(Transform buildRoot)
        {
            BuildHud(buildRoot);
            BuildMenuDrawer(buildRoot);
            BuildDisciplePanel(buildRoot);
            BuildHeroPanel(buildRoot);
            BuildWarehousePanel(buildRoot);
            BuildQuestPanel(buildRoot);
            BuildBuildingPanel(buildRoot);
            BuildRecruitPanel(buildRoot);
            BuildGuidePanel(buildRoot);
            BuildWorkOrderPanel(buildRoot);
            BuildWorldMapPanel(buildRoot);
            BuildBuildPanel(buildRoot);
        }

        // ---------------- HUD ----------------

        private static void BuildHud(Transform buildRoot)
        {
            var screen = NewScreen("HUD", UiPanel.PanelKind.Hud, false, false, out _);
            screen.SetParent(buildRoot, false);

            // 左上：宗门名 + 资源胶囊
            var sect = UiGen.Img(screen, "TopBar_Sect", UiSprites.Capsule, Color.white, true, true);
            UiGen.PutTL(sect, 24f, 24f, 700f, 64f);
            var sr = sect.rectTransform;
            UiGen.IconCircle(sr, "SectIcon", "仙", UiPalette.GoldBright, 12f, 12f, 40f);
            var sectName = UiGen.Txt(sr, "SectName", "仙门 · 一星", 21, UiPalette.GoldBright, TextAnchor.MiddleLeft, true);
            UiGen.PutML(sectName.rectTransform, 62f, 0f, 148f, 30f);
            UiGen.VDivider(sr, 214f, 14f, 36f, 1f, 0.28f);
            HudResource(sr, 234f, "灵石", "1,280", UiPalette.Gold);
            HudResource(sr, 378f, "灵植", "32", UiPalette.MalachiteBright);
            HudResource(sr, 520f, "声望", "0", UiPalette.Paper);

            // 右上：时间 + 调速
            var time = UiGen.Img(screen, "TopBar_Time", UiSprites.Capsule, Color.white, true, true);
            UiGen.PutTR(time, 24f, 24f, 520f, 64f);
            var tr = time.rectTransform;
            var day = UiGen.Txt(tr, "Day", "第 12 天 · 春季", 17, UiPalette.Paper, TextAnchor.MiddleLeft);
            UiGen.PutTL(day.rectTransform, 20f, 20f, 250f, 24f);
            var speedLabel = UiGen.Txt(tr, "SpeedLabel", "速度", 13, UiPalette.Mist, TextAnchor.MiddleRight);
            UiGen.PutTR(speedLabel.rectTransform, 222f, 22f, 44f, 22f);
            UiGen.TRBtn(tr, "Speed4x", "4x", 18f, 14f, 44f, 36f, UiGen.BtnStyle.Secondary, 15);
            UiGen.TRBtn(tr, "Speed2x", "2x", 68f, 14f, 44f, 36f, UiGen.BtnStyle.Secondary, 15);
            UiGen.TRBtn(tr, "Speed1x", "1x", 118f, 14f, 44f, 36f, UiGen.BtnStyle.Primary, 15);
            UiGen.TRBtn(tr, "PauseButton", "II", 168f, 14f, 44f, 36f, UiGen.BtnStyle.Secondary, 14);

            // 右上：Tips 通知堆叠（运行时由 TipsContainer 接管）
            var tips = UiGen.Rect(screen, "TipsRoot", UiGen.TopRight, UiGen.TopRight, UiGen.TopRight,
                new Vector2(-24f, -100f), new Vector2(460f, 300f));
            var tipsLayout = tips.gameObject.AddComponent<VerticalLayoutGroup>();
            tipsLayout.childAlignment = TextAnchor.UpperRight;
            tipsLayout.spacing = 8f;
            tipsLayout.padding = new RectOffset(0, 0, 0, 0);
            tipsLayout.childForceExpandWidth = true;
            tipsLayout.childForceExpandHeight = false;
            tipsLayout.childControlWidth = true;
            tipsLayout.childControlHeight = true;
            AddHudTip(tips, UiPrefabs.TipsItem, "灵田收获完成：灵植 +1", UiPalette.MalachiteBright, "×3");
            AddHudTip(tips, UiPrefabs.TipsItem, "弟子 #3 突破至练气三层", UiPalette.VioletBright, null);
            AddHudTip(tips, UiPrefabs.TipsItem, "魔潮预警：3 天后抵达", UiPalette.CinnabarBright, null);

            // 左下：主线追踪胶囊
            var quest = UiGen.Img(screen, "QuestTracker", UiSprites.Capsule, Color.white, true, true);
            UiGen.PutBL(quest, 24f, 24f, 560f, 88f);
            var qr = quest.rectTransform;
            UiGen.Tag(qr, "Tag", "主线", UiPalette.Gold, 18f, 16f, 46f, 22f);
            var qTitle = UiGen.Txt(qr, "Title", "收获灵植 30（12/30）", 18, UiPalette.Paper, TextAnchor.MiddleLeft, true);
            UiGen.PutTL(qTitle.rectTransform, 74f, 12f, 380f, 26f);
            var qBar = UiGen.Bar(qr, "Progress", 0.4f, UiPalette.MalachiteBright);
            UiGen.PutTL((RectTransform)qBar.transform.parent, 74f, 48f, 320f, 8f);
            var qPercent = UiGen.Txt(qr, "Percent", "40%", 13, UiPalette.MalachiteBright, TextAnchor.MiddleRight, true);
            UiGen.PutTR(qPercent.rectTransform, 18f, 40f, 60f, 20f);
            var qHint = UiGen.Txt(qr, "Hint", "J 任务 · 点击追踪", 12, UiPalette.Mist, TextAnchor.MiddleRight);
            UiGen.PutTR(qHint.rectTransform, 18f, 14f, 130f, 20f);

            // 右下：快捷入口圆钮
            QuickEntry(screen, "QuickDisciple", "弟", "弟子", 24f, UiPalette.GoldBright);
            QuickEntry(screen, "QuickQuest", "任", "任务", 120f, UiPalette.AzuriteBright);
            QuickEntry(screen, "QuickWarehouse", "库", "仓库", 216f, UiPalette.MalachiteBright);
            QuickEntry(screen, "QuickHero", "主", "主角", 312f, UiPalette.VioletBright);

            // 底中：选中对象上下文操作条（默认隐藏）
            var ctx = UiGen.Img(screen, "ContextBar", UiSprites.Capsule, Color.white, true, true);
            UiGen.PutBC(ctx, 0f, 126f, 760f, 76f);
            var cr = ctx.rectTransform;
            UiGen.IconCircle(cr, "Icon", "田", UiPalette.MalachiteBright, 14f, 18f, 40f);
            var cTitle = UiGen.Txt(cr, "Title", "灵田 Lv.1", 20, UiPalette.Paper, TextAnchor.MiddleLeft, true);
            UiGen.PutML(cTitle.rectTransform, 66f, 14f, 240f, 26f);
            var cStatus = UiGen.Txt(cr, "Status", "生长 68% · 剩余 02:14", 13, UiPalette.Mist, TextAnchor.MiddleLeft);
            UiGen.PutML(cStatus.rectTransform, 66f, -10f, 300f, 20f);
            var cBar = UiGen.Bar(cr, "Progress", 0.68f, UiPalette.MalachiteBright);
            UiGen.PutTL((RectTransform)cBar.transform.parent, 66f, 62f, 280f, 8f);
            UiGen.BtnAt(cr, "UpgradeButton", "升级 200", UiGen.BottomRight, new Vector2(-168f, 18f), new Vector2(140f, 40f), UiGen.BtnStyle.Primary, 15);
            UiGen.BtnAt(cr, "DetailButton", "详情", UiGen.BottomRight, new Vector2(-16f, 18f), new Vector2(104f, 40f), UiGen.BtnStyle.Secondary, 15);
            ctx.gameObject.SetActive(false);

            UiGen.SavePrefab(screen.gameObject, UiPrefabs.Hud);
        }

        private static void HudResource(Transform parent, float x, string label, string value, Color color)
        {
            var dot = UiGen.Img(parent, "Dot_" + label, UiSprites.Dot, color, false, false);
            UiGen.PutML(dot, x, 0f, 8f, 8f);
            var l = UiGen.Txt(parent, "Name_" + label, label, 13, UiPalette.Mist, TextAnchor.MiddleLeft);
            UiGen.PutML(l.rectTransform, x + 14f, 0f, 44f, 22f);
            var v = UiGen.Txt(parent, "Value_" + label, value, 18, color, TextAnchor.MiddleLeft, true);
            UiGen.PutML(v.rectTransform, x + 60f, 0f, 86f, 26f);
        }

        private static void QuickEntry(Transform parent, string name, string glyph, string label, float rightOffset, Color color)
        {
            var img = UiGen.Img(parent, name, UiSprites.Circle, Color.white, false, true);
            UiGen.Place(img, UiGen.BottomRight, new Vector2(-rightOffset, 30f), new Vector2(84f, 84f));
            var button = img.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.highlightedColor = new Color(1f, 1f, 1f, 0.82f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            button.colors = colors;
            img.gameObject.AddComponent<UiButtonFx>();

            var glyphText = UiGen.Txt(img.transform, "Glyph", glyph, 28, color, TextAnchor.MiddleCenter, true);
            UiGen.FillRect(glyphText.rectTransform, 0f, 4f, 0f, 0f);
            var labelText = UiGen.Txt(img.transform, "Name", label, 13, UiPalette.Paper, TextAnchor.MiddleCenter);
            UiGen.Place(labelText.rectTransform, UiGen.BottomCenter, new Vector2(0f, -22f), new Vector2(84f, 18f));
        }

        private static void AddHudTip(Transform tipsRoot, string prefabPath, string message, Color dotColor, string count)
        {
            var tip = UiGen.InstantiateCard(tipsRoot, prefabPath, 460f, 62f);
            if (tip == null)
                return;
            var layout = tip.GetComponent<LayoutElement>() ?? tip.AddComponent<LayoutElement>();
            layout.preferredHeight = 62f;
            layout.flexibleWidth = 1f;

            var msgText = tip.transform.Find("Message")?.GetComponent<TMP_Text>();
            if (msgText != null)
                msgText.text = message;

            var dot = tip.transform.Find("Dot")?.GetComponent<Image>();
            if (dot != null)
                dot.color = dotColor;

            var countText = tip.transform.Find("Count")?.GetComponent<TMP_Text>();
            if (countText != null)
            {
                if (string.IsNullOrEmpty(count))
                    countText.gameObject.SetActive(false);
                else
                    countText.text = count;
            }
        }
    }
}
