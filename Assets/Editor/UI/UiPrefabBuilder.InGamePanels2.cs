using UnityEngine;
using UnityEngine.UI;
using ImmortalSect.Presentation.UI;
using ImmortalSect.Framework.UI;

namespace ImmortalSect.EditorTools.UI
{
    internal static partial class UiPrefabBuilder
    {
        // ---------------- 任务面板 ----------------

        private static void BuildQuestPanel(Transform buildRoot)
        {
            var window = NewPanel(buildRoot, "QuestPanel", UiPanel.PanelKind.List,
                new Vector2(1300f, 820f), true, out var panel);
            Header(window, "任务", "09 §3.5 · 主线 / 日常 / 周期 / 事件 / 世界", "任", UiPalette.GoldBright);

            TabBar(window, new[] { "全部", "主线", "日常", "周期", "事件", "世界" }, 32f, 96f, 0, 86f, 8f);
            var count = UiGen.Txt(window, "Count", "可接取 3 · 进行中 2", 13, UiPalette.Mist, TextAnchor.MiddleRight);
            UiGen.PutTR(count.rectTransform, 32f, 102f, 200f, 24f);

            var list = Inner(window, "ListPanel", 28f, 144f, 800f, 620f);
            var scroll = UiGen.Scroll(list.transform, "List", out var content);
            UiGen.PutTL(scroll, 12f, 12f, 776f, 596f);
            for (int i = 0; i < 5; i++)
                AddListCard(content, UiPrefabs.QuestItem, 92f, go => StyleQuestItem(go, i));

            var detail = Inner(window, "DetailPanel", 848f, 144f, 424f, 620f);
            var dt = detail.transform;
            var title = UiGen.Txt(dt, "Title", "修复大殿", 24, UiPalette.Paper, TextAnchor.MiddleLeft, true);
            UiGen.PutTL(title.rectTransform, 24f, 20f, 376f, 32f);
            UiGen.Tag(dt, "Type", "主线", UiPalette.Gold, 24f, 58f, 60f, 22f);
            var desc = UiGen.Wrapped(dt, "Desc", "建造大殿，恢复宗门气象。大殿是招收弟子与宗门等级的核心建筑。", 13, UiPalette.Mist);
            UiGen.PutTL(desc.rectTransform, 24f, 94f, 376f, 76f);

            UiGen.Section(dt, "目标", 24f, 184f, 300f);
            QuestObjective(dt, "BuildObjective", 24f, 214f, "建造大殿", "1 / 1", 1f, UiPalette.MalachiteBright);
            QuestObjective(dt, "GatherObjective", 24f, 266f, "收获灵植", "12 / 30", 0.4f, UiPalette.Gold);

            UiGen.Section(dt, "奖励", 24f, 326f, 300f);
            var reward = UiGen.Txt(dt, "Reward", "100 灵石 · +10 声望 · 解锁「灵田」", 14, UiPalette.GoldBright, TextAnchor.MiddleLeft, true);
            UiGen.PutTL(reward.rectTransform, 24f, 352f, 376f, 24f);
            var source = UiGen.Txt(dt, "Source", "来源：主线链 · 前置：无 · 可暂停", 12, UiPalette.Mist, TextAnchor.MiddleLeft);
            UiGen.PutTL(source.rectTransform, 24f, 386f, 376f, 20f);

            UiGen.BtnAt(dt, "TrackButton", "追踪", UiGen.BottomLeft, new Vector2(24f, 24f), new Vector2(120f, 44f), UiGen.BtnStyle.Secondary, 16);
            UiGen.BtnAt(dt, "ClaimButton", "领取奖励", UiGen.BottomLeft, new Vector2(156f, 24f), new Vector2(140f, 44f), UiGen.BtnStyle.Primary, 16);

            var info = UiGen.Txt(window, "FooterInfo", "共 5 个任务 · 主线 1 / 日常 2 / 周期 1 / 事件 1", 13, UiPalette.Mist, TextAnchor.MiddleLeft);
            UiGen.PutBL(info.rectTransform, 32f, 30f, 760f, 20f);
            UiGen.BtnAt(window, "CloseFooter", "关闭", UiGen.BottomRight, new Vector2(-32f, 20f), new Vector2(120f, 44f), UiGen.BtnStyle.Secondary, 16);

            UiGen.SavePrefab(panel.gameObject, UiPrefabs.QuestPanel);
        }

        private static void QuestObjective(Transform parent, string name, float x, float y, string label, string value, float fill, Color color)
        {
            var bg = UiGen.Img(parent, name, UiSprites.PanelInner, Color.white, true, false);
            UiGen.PutTL(bg, x, y, 376f, 44f);
            var l = UiGen.Txt(bg.transform, "Label", label, 14, UiPalette.Paper, TextAnchor.MiddleLeft);
            UiGen.PutTL(l.rectTransform, 12f, 8f, 220f, 20f);
            var v = UiGen.Txt(bg.transform, "Value", value, 13, color, TextAnchor.MiddleRight, true);
            UiGen.PutTR(v.rectTransform, 12f, 8f, 100f, 20f);
            var bar = UiGen.Bar(bg.transform, "Bar", fill, color);
            UiGen.PutTL((RectTransform)bar.transform.parent, 12f, 30f, 352f, 6f);
        }

        // ---------------- 建筑面板 ----------------

        private static void BuildBuildingPanel(Transform buildRoot)
        {
            var window = NewPanel(buildRoot, "BuildingPanel", UiPanel.PanelKind.Info,
                new Vector2(620f, 760f), true, out var panel);
            var headerClose = Header(window, "灵田", "生产类 · 绑定「种植」职业", "田", UiPalette.MalachiteBright);

            var level = UiGen.Img(window, "LevelTag", UiSprites.Badge, UiPalette.Alpha(UiPalette.Gold, 0.2f), true, false);
            UiGen.PutTR(level, 76f, 30f, 58f, 24f);
            var levelText = UiGen.Txt(level.transform, "Label", "Lv.1", 14, UiPalette.GoldBright, TextAnchor.MiddleCenter, true);
            UiGen.FillRect(levelText.rectTransform);

            var status = Inner(window, "StatusPanel", 24f, 110f, 572f, 210f);
            var st = status.transform;
            UiGen.Tag(st, "State", "正常", UiPalette.MalachiteBright, 16f, 14f, 56f, 22f);
            var output = UiGen.Txt(st, "Output", "产能：灵植 +1 / 天", 15, UiPalette.Paper, TextAnchor.MiddleLeft, true);
            UiGen.PutTL(output.rectTransform, 84f, 12f, 300f, 24f);
            var capacity = UiGen.Txt(st, "Capacity", "分派容量：1 / 2", 13, UiPalette.Mist, TextAnchor.MiddleRight);
            UiGen.PutTR(capacity.rectTransform, 16f, 16f, 180f, 20f);

            var growth = UiGen.Txt(st, "Growth", "生长进度 68%", 14, UiPalette.Paper, TextAnchor.MiddleLeft);
            UiGen.PutTL(growth.rectTransform, 16f, 52f, 220f, 22f);
            var countdown = UiGen.Txt(st, "Countdown", "剩余 02:14", 13, UiPalette.MalachiteBright, TextAnchor.MiddleRight, true);
            UiGen.PutTR(countdown.rectTransform, 16f, 52f, 120f, 22f);
            var bar = UiGen.Bar(st, "GrowthBar", 0.68f, UiPalette.MalachiteBright);
            UiGen.PutTL((RectTransform)bar.transform.parent, 16f, 78f, 540f, 10f);

            var slots = UiGen.Txt(st, "Slots", "已分派 1 / 2 · 岗位未满", 13, UiPalette.Mist, TextAnchor.MiddleLeft);
            UiGen.PutTL(slots.rectTransform, 16f, 104f, 300f, 20f);
            var statusHint = UiGen.Txt(st, "StatusHint", "状态优先级：损坏 > 建造中 > 未解锁 > 缺原料 > 正常", 12, UiPalette.Alpha(UiPalette.Mist, 0.85f), TextAnchor.MiddleLeft);
            UiGen.PutTL(statusHint.rectTransform, 16f, 132f, 540f, 20f);

            var assign = Inner(window, "AssignPanel", 24f, 334f, 572f, 220f);
            var asg = assign.transform;
            UiGen.Section(asg, "分派弟子 1 / 2", 16f, 12f, 300f);
            var slot1 = UiGen.Img(asg, "Slot1", UiSprites.Slot, Color.white, true, true);
            UiGen.PutTL(slot1, 16f, 48f, 72f, 72f);
            UiGen.IconCircle(slot1.transform, "Avatar", "云", UiPalette.GoldBright, 6f, 6f, 60f);
            var slot2 = UiGen.Img(asg, "Slot2", UiSprites.Slot, Color.white, true, true);
            UiGen.PutTL(slot2, 96f, 48f, 72f, 72f);
            var plus = UiGen.Txt(slot2.transform, "Plus", "+", 28, UiPalette.Mist, TextAnchor.MiddleCenter);
            UiGen.FillRect(plus.rectTransform);

            var rec = UiGen.Txt(asg, "Recommend", "推荐：云无咎 · 炼丹 92%", 14, UiPalette.MalachiteBright, TextAnchor.MiddleLeft, true);
            UiGen.PutTL(rec.rectTransform, 190f, 54f, 280f, 22f);
            var rec2 = UiGen.Txt(asg, "Recommend2", "已分派 1 / 2 · 可再分派 1 人", 13, UiPalette.Mist, TextAnchor.MiddleLeft);
            UiGen.PutTL(rec2.rectTransform, 190f, 82f, 280f, 20f);
            var note = UiGen.Txt(asg, "Note", "达到上限后分派区置灰并提示「岗位已满」；升级可解锁更多岗位。", 12, UiPalette.Mist, TextAnchor.MiddleLeft);
            UiGen.PutTL(note.rectTransform, 16f, 122f, 540f, 20f);

            UiGen.BtnAt(asg, "ChangeButton", "更换", UiGen.BottomRight, new Vector2(-128f, 24f), new Vector2(100f, 40f), UiGen.BtnStyle.Secondary, 15);
            UiGen.BtnAt(asg, "AssignButton", "分派", UiGen.BottomRight, new Vector2(-16f, 24f), new Vector2(100f, 40f), UiGen.BtnStyle.Primary, 15);

            var actions = Inner(window, "ActionPanel", 24f, 568f, 572f, 160f);
            var act = actions.transform;
            UiGen.BtnAt(act, "UpgradeButton", "升级 200 灵石", UiGen.TopLeft, new Vector2(16f, -16f), new Vector2(220f, 48f), UiGen.BtnStyle.Primary, 16);
            UiGen.BtnAt(act, "DemolishButton", "拆除", UiGen.TopLeft, new Vector2(248f, -16f), new Vector2(110f, 48f), UiGen.BtnStyle.Danger, 16);
            UiGen.BtnAt(act, "DetailButton", "详情", UiGen.TopLeft, new Vector2(370f, -16f), new Vector2(130f, 48f), UiGen.BtnStyle.Secondary, 16);
            var upgradeNote = UiGen.Txt(act, "UpgradeNote", "升级后：容量 2 → 3，产量 +1", 13, UiPalette.MalachiteBright, TextAnchor.MiddleLeft);
            UiGen.PutTL(upgradeNote.rectTransform, 16f, 78f, 500f, 20f);
            var costNote = UiGen.Txt(act, "CostNote", "资源不足时升级按钮置灰并提示「资源不足」（当前灵石 1,280）", 12, UiPalette.Mist, TextAnchor.MiddleLeft);
            UiGen.PutTL(costNote.rectTransform, 16f, 104f, 530f, 20f);

            UiGen.SavePrefab(panel.gameObject, UiPrefabs.BuildingPanel);
        }

        // ---------------- 招收名册 ----------------

        private static void BuildRecruitPanel(Transform buildRoot)
        {
            var window = NewPanel(buildRoot, "RecruitPanel", UiPanel.PanelKind.List,
                new Vector2(1500f, 780f), true, out var panel);
            Header(window, "招收名册", "09 §4.1 · 本次 5 名 · 大殿 Lv.1", "招", UiPalette.GoldBright);

            string[] names = { "云无咎", "林清音", "赵铁柱", "苏婉", "韩立" };
            string[] potential = { "紫 · 上品", "蓝 · 中品", "绿 · 下品", "金 · 极品", "红 · 天骄" };
            Color[] colors = { UiPalette.VioletBright, UiPalette.AzuriteBright, UiPalette.MalachiteBright, UiPalette.GoldBright, UiPalette.CinnabarBright };
            string[] recommend = { "炼丹 92%", "种植 86%", "采集 61%", "炼器 90%", "法术 95%" };
            string[] realms = { "练气 · 三层", "练气 · 一层", "凡人 · 无", "练气 · 五层", "筑基 · 一层" };
            string[] roots = { "水 · 天灵根", "木 · 双灵根", "土 · 杂灵根", "金 · 天灵根", "火 · 变异" };
            for (int i = 0; i < 5; i++)
            {
                var card = UiGen.Img(window, "RecruitCard" + (i + 1), UiSprites.PanelInner, Color.white, true, true);
                UiGen.PutTL(card, 30f + i * 282f, 116f, 260f, 540f);
                var ct = card.transform;

                var ring = UiGen.Img(ct, "Ring", UiSprites.Ring, Color.white, false, false);
                UiGen.PutTC(ring, 0f, 16f, 160f, 160f);
                var portrait = UiGen.IconCircle(ct, "Portrait", names[i].Substring(0, 1), colors[i], 0f, 0f, 140f);
                UiGen.PutTC(portrait, 0f, 26f, 140f, 140f);

                var name = UiGen.Txt(ct, "Name", names[i], 22, UiPalette.Paper, TextAnchor.MiddleCenter, true);
                UiGen.PutTC(name.rectTransform, 0f, 190f, 240f, 30f);
                UiGen.Tag(ct, "Potential", potential[i], colors[i], 85f, 224f, 90f, 22f);
                var realm = UiGen.Txt(ct, "Realm", realms[i], 14, UiPalette.Gold, TextAnchor.MiddleCenter);
                UiGen.PutTC(realm.rectTransform, 0f, 252f, 220f, 22f);
                var root = UiGen.Txt(ct, "Root", roots[i], 13, UiPalette.AzuriteBright, TextAnchor.MiddleCenter);
                UiGen.PutTC(root.rectTransform, 0f, 278f, 220f, 20f);

                UiGen.StatRow(ct, "A1", 20f, 308f, 220f, "灵力", (88 - i * 3).ToString(), (88 - i * 3) / 100f, UiPalette.GoldBright);
                UiGen.StatRow(ct, "A2", 20f, 348f, 220f, "灵根", (84 - i * 2).ToString(), (84 - i * 2) / 100f, UiPalette.MalachiteBright);
                UiGen.StatRow(ct, "A3", 20f, 388f, 220f, "悟性", (76 + i).ToString(), (76 + i) / 100f, UiPalette.Gold);

                var rec = UiGen.Txt(ct, "Recommend", "推荐 " + recommend[i], 14, UiPalette.MalachiteBright, TextAnchor.MiddleCenter, true);
                UiGen.PutTC(rec.rectTransform, 0f, 436f, 240f, 22f);

                UiGen.BtnAt(ct, "AcceptButton", "接收", UiGen.BottomLeft, new Vector2(20f, 20f), new Vector2(100f, 40f), UiGen.BtnStyle.Primary, 15);
                UiGen.BtnAt(ct, "DismissButton", "遣散", UiGen.BottomLeft, new Vector2(140f, 20f), new Vector2(100f, 40f), UiGen.BtnStyle.Secondary, 15);
            }

            var info = UiGen.Txt(window, "FooterInfo", "已接收 0 / 5 · 接收后进入外门，引导分派职业", 13, UiPalette.Mist, TextAnchor.MiddleLeft);
            UiGen.PutBL(info.rectTransform, 30f, 28f, 700f, 20f);
            UiGen.BtnAt(window, "AcceptAllButton", "全部接收", UiGen.BottomRight, new Vector2(-22f, 20f), new Vector2(160f, 44f), UiGen.BtnStyle.Primary, 16);
            UiGen.BtnAt(window, "DismissAllButton", "全部遣散", UiGen.BottomRight, new Vector2(-194f, 20f), new Vector2(140f, 44f), UiGen.BtnStyle.Secondary, 16);
            UiGen.BtnAt(window, "CloseFooter", "关闭", UiGen.BottomRight, new Vector2(-346f, 20f), new Vector2(110f, 44f), UiGen.BtnStyle.Secondary, 16);

            UiGen.SavePrefab(panel.gameObject, UiPrefabs.RecruitPanel);
        }

        // ---------------- 新手引导 ----------------

        private static void BuildGuidePanel(Transform buildRoot)
        {
            var screen = NewScreen("GuidePanel", UiPanel.PanelKind.Guide, false, true, out var panel);
            screen.SetParent(buildRoot, false);

            // 四周压暗，中间留出 640×520 的高亮洞
            GuideDim(screen, "DimTop", UiGen.TopLeft, new Vector2(0f, 0f), new Vector2(1920f, 340f));
            GuideDim(screen, "DimBottom", UiGen.BottomLeft, new Vector2(0f, 0f), new Vector2(1920f, 220f));
            GuideDim(screen, "DimLeft", UiGen.TopLeft, new Vector2(0f, -340f), new Vector2(640f, 520f));
            GuideDim(screen, "DimRight", UiGen.TopRight, new Vector2(0f, -340f), new Vector2(640f, 520f));

            var ring = UiGen.Img(screen, "Spotlight", UiSprites.Ring, Color.white, false, false);
            UiGen.PutC(ring, 0f, -60f, 640f, 640f);
            var pulse = UiGen.Img(screen, "SpotlightGlow", UiSprites.Ring, UiPalette.Alpha(UiPalette.GoldBright, 0.25f), false, false);
            UiGen.PutC(pulse, 0f, -60f, 600f, 600f);

            var arrow = UiGen.Img(screen, "Arrow", UiSprites.Triangle, Color.white, false, false);
            UiGen.PutC(arrow, 352f, -60f, 56f, 56f);
            arrow.rectTransform.localScale = new Vector3(-1f, 1f, 1f);

            var card = UiGen.Img(screen, "GuideCard", UiSprites.Panel, Color.white, true, true);
            UiGen.PutBC(card, 0f, 40f, 900f, 180f);
            var ct = card.transform;

            UiGen.Tag(ct, "Step", "1 / 10", UiPalette.Gold, 24f, 20f, 62f, 22f);
            var title = UiGen.Txt(ct, "Title", "建造大殿", 24, UiPalette.Paper, TextAnchor.MiddleLeft, true);
            UiGen.PutTL(title.rectTransform, 100f, 16f, 400f, 32f);
            var desc = UiGen.Txt(ct, "Desc", "点击左下角「建大殿」，开始重建宗门", 15, UiPalette.Mist, TextAnchor.MiddleLeft);
            UiGen.PutTL(desc.rectTransform, 100f, 54f, 600f, 24f);
            var hint = UiGen.Txt(ct, "Hint", "高亮目标：建大殿按钮 · 引导可跳过，随时可在设置中重开", 12, UiPalette.Alpha(UiPalette.Mist, 0.85f), TextAnchor.MiddleLeft);
            UiGen.PutTL(hint.rectTransform, 24f, 120f, 600f, 20f);

            // 关闭按钮 = 跳过引导（满足强引导必须有显式关闭入口）
            UiGen.BtnAt(ct, "CloseButton", "跳过引导", UiGen.BottomRight, new Vector2(-170f, 20f), new Vector2(140f, 42f), UiGen.BtnStyle.Secondary, 15);
            UiGen.BtnAt(ct, "NextButton", "下一步", UiGen.BottomRight, new Vector2(-24f, 20f), new Vector2(130f, 42f), UiGen.BtnStyle.Primary, 15);

            UiGen.SavePrefab(panel.gameObject, UiPrefabs.GuidePanel);
        }

        private static void GuideDim(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var img = UiGen.Img(parent, name, null, UiPalette.Alpha(UiPalette.Ink900, 0.8f), false, true);
            UiGen.Place(img, anchor, pos, size);
        }
    }
}
