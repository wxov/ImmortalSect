using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ImmortalSect.Presentation.UI;
using ImmortalSect.Framework.UI;

namespace ImmortalSect.EditorTools.UI
{
    internal static partial class UiPrefabBuilder
    {
        // ---------------- 左侧导航抽屉 ----------------

        private static void BuildMenuDrawer(Transform buildRoot)
        {
            var screen = NewScreen("MenuDrawer", UiPanel.PanelKind.List, true, true, out _);
            screen.SetParent(buildRoot, false);

            var drawer = UiGen.Img(screen, "Drawer", UiSprites.Panel, Color.white, true, true);
            UiGen.PutTL(drawer, 0f, 0f, 340f, 1080f);
            var dr = drawer.rectTransform;

            var title = UiGen.Txt(dr, "Title", "仙门", 30, UiPalette.GoldBright, TextAnchor.MiddleLeft, true);
            UiGen.PutTL(title.rectTransform, 28f, 26f, 180f, 40f);
            var sub = UiGen.Txt(dr, "Subtitle", "ImmortalSect · 导航", 12, UiPalette.Mist, TextAnchor.MiddleLeft);
            UiGen.PutTL(sub.rectTransform, 30f, 66f, 220f, 20f);
            var close = UiGen.Btn(dr, "CloseButton", "×", UiGen.BtnStyle.Secondary, 22);
            UiGen.PutTR(close, 16f, 16f, 36f, 36f);

            UiGen.Divider(dr, 24f, 96f, 292f, 1f, 0.28f);

            string[] labels = { "宗门场景", "世界地图", "主角", "弟子", "任务", "仓库", "工作订单", "设置" };
            string[] glyphs = { "山", "界", "主", "弟", "任", "库", "单", "设" };
            Color[] colors = { UiPalette.MalachiteBright, UiPalette.AzuriteBright, UiPalette.VioletBright, UiPalette.GoldBright, UiPalette.GoldBright, UiPalette.MalachiteBright, UiPalette.Ochre, UiPalette.Mist };
            for (int i = 0; i < labels.Length; i++)
                NavItem(dr, 28f, 116f + i * 62f, glyphs[i], labels[i], i == 0, colors[i]);

            var version = UiGen.Txt(dr, "Version", "v0.2.0 · 原型", 12, UiPalette.Mist, TextAnchor.MiddleLeft);
            UiGen.PutBL(version.rectTransform, 28f, 42f, 220f, 18f);
            var hint = UiGen.Txt(dr, "Hint", "点击空白 / Esc 关闭", 11, UiPalette.Alpha(UiPalette.Mist, 0.8f), TextAnchor.MiddleLeft);
            UiGen.PutBL(hint.rectTransform, 28f, 20f, 220f, 18f);

            UiGen.SavePrefab(screen.gameObject, UiPrefabs.MenuDrawer);
        }

        private static void NavItem(Transform parent, float x, float y, string glyph, string label, bool active, Color color)
        {
            var bg = UiGen.Img(parent, "Nav_" + label, UiSprites.Badge,
                active ? UiPalette.Alpha(UiPalette.Gold, 0.16f) : UiPalette.Alpha(UiPalette.Paper, 0f), true, true);
            UiGen.PutTL(bg, x, y, 284f, 52f);
            var button = bg.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.highlightedColor = new Color(1f, 1f, 1f, 0.85f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            button.colors = colors;
            bg.gameObject.AddComponent<UiButtonFx>();

            if (active)
            {
                var bar = UiGen.Img(bg.transform, "ActiveBar", null, UiPalette.Gold, false, false);
                UiGen.PutTL(bar, 0f, 10f, 3f, 32f);
            }

            UiGen.IconCircle(bg.transform, "Icon", glyph, color, 12f, 10f, 32f);
            var text = UiGen.Txt(bg.transform, "Label", label, 17, active ? UiPalette.GoldBright : UiPalette.Paper,
                TextAnchor.MiddleLeft, active);
            UiGen.PutML(text.rectTransform, 56f, 0f, 200f, 26f);
        }

        // ---------------- 弟子面板 ----------------

        private static void BuildDisciplePanel(Transform buildRoot)
        {
            var window = NewPanel(buildRoot, "DisciplePanel", UiPanel.PanelKind.List,
                new Vector2(1500f, 860f), true, out var panel);
            Header(window, "弟子名册", "09 §3.4 · 按匹配度排序，辅助分派决策", "弟", UiPalette.GoldBright);

            var sortLabel = UiGen.Txt(window, "SortLabel", "排序", 13, UiPalette.Mist, TextAnchor.MiddleLeft);
            UiGen.PutTL(sortLabel.rectTransform, 32f, 102f, 40f, 24f);
            TabBar(window, new[] { "潜力", "匹配度", "境界", "寿元" }, 78f, 98f, 1, 82f, 8f);
            var filter = UiGen.Txt(window, "Filter", "筛选：全部职业", 13, UiPalette.Mist, TextAnchor.MiddleRight);
            UiGen.PutTR(filter.rectTransform, 32f, 102f, 160f, 24f);

            var list = Inner(window, "ListPanel", 28f, 148f, 930f, 640f);
            var scroll = UiGen.Scroll(list.transform, "List", out var content);
            UiGen.PutTL(scroll, 12f, 12f, 906f, 616f);
            for (int i = 0; i < 5; i++)
                AddListCard(content, UiPrefabs.DiscipleCard, 96f, go => StyleDiscipleCard(go, i));

            var detail = Inner(window, "DetailPanel", 976f, 148f, 496f, 640f);
            var dt = detail.transform;

            UiGen.Img(dt, "PortraitRing", UiSprites.Ring, Color.white, false, false);
            var ring = dt.Find("PortraitRing").GetComponent<Image>();
            UiGen.PutTC(ring, 0f, 16f, 170f, 170f);
            UiGen.IconCircle(dt, "Portrait", "云", UiPalette.GoldBright, 0f, 0f, 150f);
            var portrait = dt.Find("Portrait").GetComponent<Image>();
            UiGen.Place(portrait, UiGen.TopCenter, new Vector2(0f, -26f), new Vector2(150f, 150f));
            UiGen.PutTC(portrait, 0f, 26f, 150f, 150f);

            var name = UiGen.Txt(dt, "Name", "云无咎", 26, UiPalette.Paper, TextAnchor.MiddleCenter, true);
            UiGen.PutTC(name.rectTransform, 0f, 200f, 300f, 34f);
            var realm = UiGen.Txt(dt, "Realm", "练气 · 三层", 17, UiPalette.Gold, TextAnchor.MiddleCenter);
            UiGen.PutTC(realm.rectTransform, 0f, 236f, 240f, 24f);
            UiGen.Tag(dt, "Potential", "紫 · 上品", UiPalette.VioletBright, 203f, 264f, 90f, 22f);

            UiGen.Section(dt, "七维属性", 20f, 292f, 260f);
            StatRow2(dt, "Attr1", 20f, 324f, 210f, "灵力", "92", 0.92f, UiPalette.GoldBright);
            StatRow2(dt, "Attr2", 20f, 364f, 210f, "灵根", "88", 0.88f, UiPalette.MalachiteBright);
            StatRow2(dt, "Attr3", 20f, 404f, 210f, "魂力", "76", 0.76f, UiPalette.VioletBright);
            StatRow2(dt, "Attr4", 20f, 444f, 210f, "根骨", "84", 0.84f, UiPalette.AzuriteBright);
            StatRow2(dt, "Attr5", 256f, 324f, 210f, "悟性", "80", 0.80f, UiPalette.Gold);
            StatRow2(dt, "Attr6", 256f, 364f, 210f, "体魄", "72", 0.72f, UiPalette.CinnabarBright);
            StatRow2(dt, "Attr7", 256f, 404f, 210f, "机缘", "65", 0.65f, UiPalette.Violet);

            UiGen.Section(dt, "推荐职业", 20f, 490f, 260f);
            var rec = UiGen.Wrapped(dt, "Recommend", "炼丹 92% · 种植 71% · 阵法 64%", 14, UiPalette.MalachiteBright);
            UiGen.PutTL(rec.rectTransform, 20f, 516f, 450f, 40f);
            var status = UiGen.Txt(dt, "Status", "状态：工作中 · 寿元 286/360", 13, UiPalette.Mist, TextAnchor.MiddleLeft);
            UiGen.PutTL(status.rectTransform, 20f, 558f, 450f, 20f);

            UiGen.BtnAt(dt, "AssignButton", "分派职业", UiGen.BottomLeft, new Vector2(20f, 20f), new Vector2(150f, 44f), UiGen.BtnStyle.Primary, 16);
            UiGen.BtnAt(dt, "TrainButton", "培养", UiGen.BottomLeft, new Vector2(180f, 20f), new Vector2(100f, 44f), UiGen.BtnStyle.Secondary, 16);
            UiGen.BtnAt(dt, "DismissButton", "遣散", UiGen.BottomLeft, new Vector2(290f, 20f), new Vector2(110f, 44f), UiGen.BtnStyle.Danger, 16);

            var info = UiGen.Txt(window, "FooterInfo", "共 12 名弟子 · 已分派 8 / 12 · 内门 4 人", 13, UiPalette.Mist, TextAnchor.MiddleLeft);
            UiGen.PutBL(info.rectTransform, 32f, 30f, 600f, 20f);
            UiGen.BtnAt(window, "CloseFooter", "关闭", UiGen.BottomRight, new Vector2(-32f, 20f), new Vector2(120f, 44f), UiGen.BtnStyle.Secondary, 16);

            UiGen.SavePrefab(panel.gameObject, UiPrefabs.DisciplePanel);
        }

        private static void StyleDiscipleCard(GameObject go, int index)
        {
            string[] names = { "云无咎", "林清音", "赵铁柱", "苏婉", "韩立" };
            string[] potential = { "紫 · 上品", "蓝 · 中品", "绿 · 下品", "金 · 极品", "红 · 天骄" };
            Color[] colors = { UiPalette.VioletBright, UiPalette.AzuriteBright, UiPalette.MalachiteBright, UiPalette.GoldBright, UiPalette.CinnabarBright };
            string[] realms = { "练气 · 三层", "练气 · 一层", "凡人 · 无", "练气 · 五层", "筑基 · 一层" };
            string[] roots = { "水 · 天灵根", "木 · 双灵根", "土 · 杂灵根", "金 · 天灵根", "火 · 变异" };
            string[] recommend = { "炼丹 92%", "种植 86%", "采集 61%", "炼器 90%", "法术 95%" };
            string[] recommend2 = { "种植 71%", "御兽 64%", "种植 58%", "阵法 69%", "剑修 82%" };
            string[] status = { "工作中", "待命", "休息", "修炼", "工作中" };
            string[] life = { "寿元 286/360", "寿元 302/360", "寿元 254/300", "寿元 330/420", "寿元 410/480" };
            int i = index % names.Length;

            SetText(go.transform, "Name", names[i]);
            SetText(go.transform, "Realm", realms[i]);
            SetText(go.transform, "Root", roots[i]);
            SetText(go.transform, "Recommend", recommend[i]);
            SetText(go.transform, "Recommend2", recommend2[i]);
            SetText(go.transform, "Lifespan", life[i]);
            SetText(go.transform, "Avatar/Glyph", names[i].Substring(0, 1));

            var bar = go.transform.Find("PotentialBar")?.GetComponent<Image>();
            if (bar != null)
                bar.color = colors[i];

            var potTag = go.transform.Find("Potential");
            if (potTag != null)
            {
                var img = potTag.GetComponent<Image>();
                var text = potTag.Find("Label")?.GetComponent<TMP_Text>();
                if (img != null) img.color = UiPalette.Alpha(colors[i], 0.22f);
                if (text != null)
                {
                    text.text = potential[i];
                    text.color = colors[i];
                }
            }

            var statusTag = go.transform.Find("Status");
            if (statusTag != null)
            {
                var img = statusTag.GetComponent<Image>();
                var text = statusTag.Find("Label")?.GetComponent<TMP_Text>();
                Color c = status[i] == "工作中" ? UiPalette.AzuriteBright
                    : status[i] == "修炼" ? UiPalette.VioletBright
                    : status[i] == "休息" ? UiPalette.Mist
                    : UiPalette.MalachiteBright;
                if (img != null) img.color = UiPalette.Alpha(c, 0.22f);
                if (text != null)
                {
                    text.text = status[i];
                    text.color = c;
                }
            }
        }

        // ---------------- 主角面板 ----------------

        private static void BuildHeroPanel(Transform buildRoot)
        {
            var window = NewPanel(buildRoot, "HeroPanel", UiPanel.PanelKind.Info,
                new Vector2(1200f, 820f), true, out var panel);
            Header(window, "主角 · 掌门", "09 §3.3 · 修炼 / 突破 / 功法 / 装备", "主", UiPalette.GoldBright);

            var left = Inner(window, "Profile", 28f, 110f, 340f, 640f);
            var lt = left.transform;
            UiGen.Img(lt, "RealmRing", UiSprites.Ring, Color.white, false, false);
            var ring = lt.Find("RealmRing").GetComponent<Image>();
            UiGen.PutTC(ring, 0f, 20f, 210f, 210f);
            var portrait = UiGen.IconCircle(lt, "Portrait", "云", UiPalette.GoldBright, 0f, 0f, 184f);
            UiGen.PutTC(portrait, 0f, 33f, 184f, 184f);

            var name = UiGen.Txt(lt, "Name", "云无咎", 26, UiPalette.Paper, TextAnchor.MiddleCenter, true);
            UiGen.PutTC(name.rectTransform, 0f, 242f, 300f, 34f);
            var realm = UiGen.Txt(lt, "Realm", "筑基 · 三层", 18, UiPalette.Gold, TextAnchor.MiddleCenter);
            UiGen.PutTC(realm.rectTransform, 0f, 278f, 240f, 24f);
            var identity = UiGen.Txt(lt, "Identity", "散修 · 水天灵根", 13, UiPalette.AzuriteBright, TextAnchor.MiddleCenter);
            UiGen.PutTC(identity.rectTransform, 0f, 306f, 260f, 22f);

            UiGen.Section(lt, "修为", 24f, 342f, 260f);
            var cultivation = UiGen.Bar(lt, "Cultivation", 0.62f, UiPalette.Gold);
            UiGen.PutTL((RectTransform)cultivation.transform.parent, 24f, 370f, 292f, 10f);
            var cultivationText = UiGen.Txt(lt, "CultivationText", "筑基三层 · 62%（瓶颈）", 13, UiPalette.Mist, TextAnchor.MiddleLeft);
            UiGen.PutTL(cultivationText.rectTransform, 24f, 384f, 292f, 20f);

            HeroStat(lt, "Lifespan", "寿元", "286 / 360 年", 412f, UiPalette.MalachiteBright);
            HeroStat(lt, "Speed", "修炼速度", "+20 / 日", 444f, UiPalette.AzuriteBright);
            HeroStat(lt, "Power", "宗门战力", "1,260", 476f, UiPalette.GoldBright);

            UiGen.BtnAt(lt, "CultivateButton", "修炼", UiGen.BottomLeft, new Vector2(24f, 24f), new Vector2(140f, 46f), UiGen.BtnStyle.Secondary, 16);
            UiGen.BtnAt(lt, "SeclusionButton", "闭关", UiGen.BottomLeft, new Vector2(176f, 24f), new Vector2(140f, 46f), UiGen.BtnStyle.Secondary, 16);

            var right = UiGen.Img(window, "TabArea", UiSprites.PanelInner, Color.white, true, true);
            UiGen.PutTL(right, 388f, 110f, 784f, 640f);
            var rt = right.rectTransform;

            TabBar(rt, new[] { "属性", "功法", "装备", "丹药" }, 16f, 14f, 0, 100f, 8f);

            var attrPage = HeroPage(rt, "PageAttributes", 0);
            HeroAttributePage(attrPage);
            var skillPage = HeroPage(rt, "PageSkills", 1);
            HeroSkillPage(skillPage);
            var equipPage = HeroPage(rt, "PageEquipment", 2);
            HeroEquipPage(equipPage);
            var pillPage = HeroPage(rt, "PagePills", 3);
            HeroPillPage(pillPage);

            UiGen.SavePrefab(panel.gameObject, UiPrefabs.HeroPanel);
        }

        private static RectTransform HeroPage(RectTransform parent, string name, int index)
        {
            var page = UiGen.TL(parent, name, 0f, 52f, 784f, 588f);
            page.gameObject.SetActive(index == 0);
            return page;
        }

        private static void HeroAttributePage(RectTransform page)
        {
            string[] labels = { "灵力", "灵根", "魂力", "根骨", "悟性", "体魄", "机缘" };
            string[] values = { "92", "88", "76", "84", "80", "72", "65" };
            Color[] colors = { UiPalette.GoldBright, UiPalette.MalachiteBright, UiPalette.VioletBright, UiPalette.AzuriteBright, UiPalette.Gold, UiPalette.CinnabarBright, UiPalette.Violet };
            for (int i = 0; i < labels.Length; i++)
            {
                float x = i < 4 ? 24f : 404f;
                float y = 20f + (i % 4) * 44f;
                StatRow2(page, "Attr" + i, x, y, 356f, labels[i], values[i], int.Parse(values[i]) / 100f, colors[i]);
            }

            UiGen.Section(page, "修炼与突破", 24f, 214f, 300f);
            var bar = UiGen.Bar(page, "CultivationBar", 0.62f, UiPalette.Gold);
            UiGen.PutTL((RectTransform)bar.transform.parent, 24f, 244f, 736f, 10f);
            var barText = UiGen.Txt(page, "CultivationText", "筑基三层 · 修为 62% · 距瓶颈 38%", 13, UiPalette.Mist, TextAnchor.MiddleLeft);
            UiGen.PutTL(barText.rectTransform, 24f, 260f, 736f, 20f);

            var rate = UiGen.Txt(page, "SuccessRate", "突破成功率 78%（丹药 +10% · 根骨 +6%）", 15, UiPalette.MalachiteBright, TextAnchor.MiddleLeft, true);
            UiGen.PutTL(rate.rectTransform, 24f, 298f, 600f, 24f);
            var note = UiGen.Wrapped(page, "Note", "突破将消耗 500 灵石与「凝气丹」×1；失败不跌落境界，但会损失修为。", 13, UiPalette.Mist);
            UiGen.PutTL(note.rectTransform, 24f, 330f, 700f, 50f);

            UiGen.BtnAt(page, "BreakthroughButton", "突破", UiGen.BottomRight, new Vector2(-24f, 24f), new Vector2(180f, 48f), UiGen.BtnStyle.Primary, 18);
            var hint = UiGen.Txt(page, "Hint", "大境界突破将触发渡劫（雷劫）", 12, UiPalette.CinnabarBright, TextAnchor.MiddleRight);
            UiGen.PutTL(hint.rectTransform, 24f, 372f, 500f, 20f);
        }

        private static void HeroSkillPage(RectTransform page)
        {
            string[] names = { "《寒冰诀》", "《御剑术》", "《丹道真解》" };
            string[] desc = { "主修功法 · 水灵根契合 98%", "秘技 · 剑修向，需筑基", "辅修 · 提升炼丹成功率" };
            string[] tags = { "已装备", "可学习", "可学习" };
            for (int i = 0; i < 3; i++)
            {
                float y = 20f + i * 104f;
                var bg = UiGen.Img(page, "Skill" + i, UiSprites.PanelInner, Color.white, true, false);
                UiGen.PutTL(bg, 24f, y, 736f, 88f);
                var title = UiGen.Txt(bg.transform, "Title", names[i], 18, UiPalette.Paper, TextAnchor.MiddleLeft, true);
                UiGen.PutTL(title.rectTransform, 16f, 12f, 400f, 26f);
                var d = UiGen.Txt(bg.transform, "Desc", desc[i], 13, UiPalette.Mist, TextAnchor.MiddleLeft);
                UiGen.PutTL(d.rectTransform, 16f, 42f, 480f, 22f);
                UiGen.Tag(bg.transform, "Tag", tags[i], i == 0 ? UiPalette.MalachiteBright : UiPalette.AzuriteBright, 16f, 62f, 70f, 20f);
                UiGen.BtnAt(bg.transform, "Action", i == 0 ? "已装备" : "学习", UiGen.MidRight, new Vector2(-16f, 0f), new Vector2(100f, 38f), i == 0 ? UiGen.BtnStyle.Secondary : UiGen.BtnStyle.Primary, 15);
            }
        }

        private static void HeroEquipPage(RectTransform page)
        {
            string[] slots = { "武器", "护甲", "法宝", "饰物" };
            string[] items = { "寒霜剑 · 玄阶", "云纹道袍", "定海珠", "清心玉佩" };
            Color[] colors = { UiPalette.GoldBright, UiPalette.AzuriteBright, UiPalette.VioletBright, UiPalette.MalachiteBright };
            for (int i = 0; i < 4; i++)
            {
                var slot = UiGen.Img(page, "Slot" + i, UiSprites.Slot, Color.white, true, true);
                UiGen.PutTL(slot, 24f + i * 132f, 20f, 110f, 110f);
                UiGen.IconCircle(slot.transform, "Icon", "宝", colors[i], 27f, 18f, 56f);
                var label = UiGen.Txt(slot.transform, "Label", slots[i], 12, UiPalette.Mist, TextAnchor.MiddleCenter);
                UiGen.PutBL(label.rectTransform, 0f, 8f, 110f, 18f);
                var name = UiGen.Txt(page, "Item" + i, items[i], 14, UiPalette.Paper, TextAnchor.MiddleLeft);
                UiGen.PutTL(name.rectTransform, 24f + i * 132f, 140f, 120f, 22f);
            }

            UiGen.Section(page, "装备加成", 24f, 198f, 300f);
            StatRow2(page, "EquipAtk", 24f, 230f, 340f, "攻击", "+120", 0.6f, UiPalette.CinnabarBright);
            StatRow2(page, "EquipDef", 24f, 270f, 340f, "防御", "+80", 0.45f, UiPalette.AzuriteBright);
            StatRow2(page, "EquipHp", 24f, 310f, 340f, "气血", "+600", 0.72f, UiPalette.MalachiteBright);
            var note = UiGen.Wrapped(page, "Note", "法宝可提升探索能力：定海珠 +1 次秘境探索次数。", 13, UiPalette.Mist);
            UiGen.PutTL(note.rectTransform, 24f, 360f, 720f, 40f);
        }

        private static void HeroPillPage(RectTransform page)
        {
            string[] names = { "凝气丹", "破障丹", "养神丹" };
            string[] effects = { "突破成功率 +10%", "修为 +200（下一境界）", "寿元 +20 年" };
            string[] owned = { "×3", "×0", "×1" };
            for (int i = 0; i < 3; i++)
            {
                var row = UiGen.Img(page, "Pill" + i, UiSprites.PanelInner, Color.white, true, false);
                UiGen.PutTL(row, 24f, 20f + i * 84f, 736f, 70f);
                UiGen.IconCircle(row.transform, "Icon", "丹", UiPalette.CinnabarBright, 14f, 17f, 36f);
                var name = UiGen.Txt(row.transform, "Name", names[i], 17, UiPalette.Paper, TextAnchor.MiddleLeft, true);
                UiGen.PutTL(name.rectTransform, 62f, 12f, 200f, 24f);
                var eff = UiGen.Txt(row.transform, "Effect", effects[i], 13, UiPalette.MalachiteBright, TextAnchor.MiddleLeft);
                UiGen.PutTL(eff.rectTransform, 62f, 38f, 420f, 20f);
                var count = UiGen.Txt(row.transform, "Count", owned[i], 14, UiPalette.Gold, TextAnchor.MiddleRight, true);
                UiGen.PutTR(count.rectTransform, 160f, 24f, 60f, 22f);
                UiGen.BtnAt(row.transform, "Use", "服用", UiGen.MidRight, new Vector2(-16f, 0f), new Vector2(90f, 36f), i == 1 ? UiGen.BtnStyle.Secondary : UiGen.BtnStyle.Primary, 14);
            }
        }

        private static void HeroStat(Transform parent, string name, string label, string value, float y, Color color)
        {
            var l = UiGen.Txt(parent, "Label_" + name, label, 13, UiPalette.Mist, TextAnchor.MiddleLeft);
            UiGen.PutTL(l.rectTransform, 24f, y, 120f, 22f);
            var v = UiGen.Txt(parent, "Value_" + name, value, 14, color, TextAnchor.MiddleRight, true);
            UiGen.PutTR(v.rectTransform, 24f, y, 160f, 22f);
        }

        // ---------------- 仓库面板 ----------------

        private static void BuildWarehousePanel(Transform buildRoot)
        {
            var window = NewPanel(buildRoot, "WarehousePanel", UiPanel.PanelKind.Info,
                new Vector2(1300f, 800f), true, out var panel);
            Header(window, "仓库", "09 §3.6 · 资源分类 / 库存 / 交易", "库", UiPalette.MalachiteBright);

            TabBar(window, new[] { "全部", "灵石", "灵植", "丹药", "法宝", "材料" }, 32f, 96f, 0, 86f, 8f);
            var capacity = UiGen.Txt(window, "Capacity", "占用 128 / 300", 13, UiPalette.Mist, TextAnchor.MiddleRight);
            UiGen.PutTR(capacity.rectTransform, 32f, 102f, 180f, 24f);

            var gridPanel = Inner(window, "GridPanel", 28f, 144f, 900f, 600f);
            var gridRect = UiGen.TL(gridPanel.transform, "Grid", 20f, 20f, 860f, 560f);
            var grid = gridRect.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(128f, 128f);
            grid.spacing = new Vector2(12f, 12f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 6;
            grid.childAlignment = TextAnchor.UpperLeft;
            for (int i = 0; i < 18; i++)
            {
                var slot = UiGen.InstantiateCard(gridRect, UiPrefabs.ResourceSlot, 128f, 128f);
                if (slot != null)
                    StyleResourceSlot(slot, i);
            }

            var detail = Inner(window, "DetailPanel", 948f, 144f, 324f, 600f);
            var dt = detail.transform;
            var icon = UiGen.Img(dt, "Icon", UiSprites.Badge, UiPalette.Alpha(UiPalette.Gold, 0.2f), true, false);
            UiGen.PutTC(icon, 0f, 24f, 96f, 96f);
            var glyph = UiGen.Txt(icon.transform, "Glyph", "灵", 40, UiPalette.GoldBright, TextAnchor.MiddleCenter, true);
            UiGen.FillRect(glyph.rectTransform);

            var name = UiGen.Txt(dt, "Name", "灵石", 24, UiPalette.Paper, TextAnchor.MiddleCenter, true);
            UiGen.PutTC(name.rectTransform, 0f, 132f, 240f, 32f);
            UiGen.Tag(dt, "Type", "资源 · 货币", UiPalette.Gold, 107f, 170f, 110f, 22f);

            var desc = UiGen.Wrapped(dt, "Desc", "通用货币。用于建筑建造与升级、弟子招收、坊市交易与突破消耗。", 13, UiPalette.Mist);
            UiGen.PutTL(desc.rectTransform, 24f, 210f, 276f, 110f);
            var count = UiGen.Txt(dt, "Count", "库存 1,280", 16, UiPalette.Gold, TextAnchor.MiddleLeft, true);
            UiGen.PutTL(count.rectTransform, 24f, 330f, 276f, 24f);
            var source = UiGen.Txt(dt, "Source", "主要来源：灵田产出 / 任务奖励 / 坊市", 12, UiPalette.Mist, TextAnchor.MiddleLeft);
            UiGen.PutTL(source.rectTransform, 24f, 360f, 276f, 18f);

            UiGen.BtnAt(dt, "UseButton", "使用", UiGen.BottomLeft, new Vector2(24f, 24f), new Vector2(120f, 44f), UiGen.BtnStyle.Primary, 16);
            UiGen.BtnAt(dt, "TradeButton", "交易", UiGen.BottomLeft, new Vector2(156f, 24f), new Vector2(120f, 44f), UiGen.BtnStyle.Secondary, 16);

            var info = UiGen.Txt(window, "FooterInfo", "共 18 格 · 容量 128 / 300 · 灵石 1,280 / 灵植 32", 13, UiPalette.Mist, TextAnchor.MiddleLeft);
            UiGen.PutBL(info.rectTransform, 32f, 30f, 760f, 20f);
            UiGen.BtnAt(window, "CloseFooter", "关闭", UiGen.BottomRight, new Vector2(-32f, 20f), new Vector2(120f, 44f), UiGen.BtnStyle.Secondary, 16);

            UiGen.SavePrefab(panel.gameObject, UiPrefabs.WarehousePanel);
        }

        private static void StyleResourceSlot(GameObject go, int index)
        {
            string[] names = { "灵石", "灵植", "丹药", "法宝", "材料", "符箓", "灵兽", "阵法", "灵泉", "矿石", "木材", "兽皮" };
            string[] counts = { "1,280", "32", "12", "6", "48", "9", "3", "4", "18", "120", "80", "24" };
            Color[] colors = { UiPalette.Gold, UiPalette.MalachiteBright, UiPalette.CinnabarBright, UiPalette.VioletBright, UiPalette.Ochre, UiPalette.CinnabarBright, UiPalette.AzuriteBright, UiPalette.AzuriteBright, UiPalette.MalachiteBright, UiPalette.Mist, UiPalette.Ochre, UiPalette.Ochre };
            string[] glyphs = { "灵", "植", "丹", "宝", "材", "符", "兽", "阵", "泉", "矿", "木", "皮" };
            int i = index % names.Length;

            SetText(go.transform, "Name", names[i]);
            SetText(go.transform, "Count", counts[i]);
            SetText(go.transform, "Icon/Glyph", glyphs[i]);
            var glyph = go.transform.Find("Icon/Glyph")?.GetComponent<TMP_Text>();
            if (glyph != null) glyph.color = colors[i];
            var count = go.transform.Find("Count")?.GetComponent<TMP_Text>();
            if (count != null) count.color = i == 0 ? UiPalette.Gold : UiPalette.Paper;
        }

        // ---------------- 共用小工具 ----------------

        private static Image Inner(Transform window, string name, float x, float y, float w, float h)
        {
            var img = UiGen.Img(window, name, UiSprites.PanelInner, Color.white, true, true);
            UiGen.PutTL(img, x, y, w, h);
            return img;
        }

        private static void TabBar(Transform parent, string[] labels, float x, float y, int active, float width, float gap)
        {
            for (int i = 0; i < labels.Length; i++)
            {
                var style = i == active ? UiGen.BtnStyle.Primary : UiGen.BtnStyle.Secondary;
                UiGen.TLBtn(parent, "Tab_" + labels[i], labels[i], x + i * (width + gap), y, width, 34f, style, 15);
            }
        }

        private static void StatRow2(Transform parent, string name, float x, float y, float width,
            string label, string value, float fill, Color color)
        {
            UiGen.StatRow(parent, name, x, y, width, label, value, fill, color);
        }

        private static void AddListCard(RectTransform content, string prefabPath, float height, System.Action<GameObject> style)
        {
            var go = UiGen.InstantiateCard(content, prefabPath, 0f, height);
            if (go == null)
                return;
            UiGen.AddToScroll(content, go, height);
            style?.Invoke(go);
        }

        private static void SetText(Transform root, string path, string value)
        {
            var t = root.Find(path)?.GetComponent<TMP_Text>();
            if (t != null)
                t.text = value;
        }

        private static void StyleQuestItem(GameObject go, int index)
        {
            string[] types = { "主线", "日常", "事件", "世界", "周期" };
            Color[] typeColors = { UiPalette.Gold, UiPalette.AzuriteBright, UiPalette.VioletBright, UiPalette.CinnabarBright, UiPalette.MalachiteBright };
            string[] titles = { "修复大殿", "收获灵植 30", "丹方残页", "探索青云山", "招收 3 名弟子" };
            string[] descs = { "建造大殿，恢复宗门气象", "在灵田收获 30 份灵植", "限 3 天内炼制指定丹药", "抵达青云山秘境并探索", "本季招收 3 名新弟子" };
            string[] progress = { "1/1", "12/30", "0/1", "0/1", "2/3" };
            float[] fills = { 1f, 0.4f, 0f, 0f, 0.66f };
            string[] states = { "可领取", "进行中", "限时 3 天", "未解锁", "进行中" };
            string[] rewards = { "奖励 100 灵石", "奖励 30 灵石", "奖励 玄阶丹方", "奖励 500 灵石", "奖励 50 灵石" };
            int i = index % titles.Length;

            SetText(go.transform, "Title", titles[i]);
            SetText(go.transform, "Desc", descs[i]);
            SetText(go.transform, "ProgressText", progress[i]);
            SetText(go.transform, "State", states[i]);
            SetText(go.transform, "Reward/Label", rewards[i]);

            var typeTag = go.transform.Find("Type");
            if (typeTag != null)
            {
                var img = typeTag.GetComponent<Image>();
                var text = typeTag.Find("Label")?.GetComponent<TMP_Text>();
                if (img != null) img.color = UiPalette.Alpha(typeColors[i], 0.22f);
                if (text != null)
                {
                    text.text = types[i];
                    text.color = typeColors[i];
                }
            }

            var bar = go.transform.Find("Progress/Fill")?.GetComponent<Image>();
            if (bar != null) bar.fillAmount = fills[i];
        }
    }
}
