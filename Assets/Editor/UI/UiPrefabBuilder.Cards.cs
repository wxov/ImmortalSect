using UnityEngine;
using UnityEngine.UI;
using ImmortalSect.Presentation.UI;
using ImmortalSect.Framework.UI;

namespace ImmortalSect.EditorTools.UI
{
    internal static partial class UiPrefabBuilder
    {
        // ---------------- 列表卡片 ----------------

        private static void BuildDiscipleCard(Transform buildRoot)
        {
            var rt = CardRoot("DiscipleCard", buildRoot, 900f, 96f, out _);

            var potentialBar = UiGen.Img(rt, "PotentialBar", null, UiPalette.VioletBright, false, false);
            UiGen.PutTL(potentialBar, 0f, 0f, 4f, 96f);

            UiGen.IconCircle(rt, "Avatar", "云", UiPalette.GoldBright, 14f, 18f, 60f);

            var name = UiGen.Txt(rt, "Name", "云无咎", 18, UiPalette.Paper, TextAnchor.MiddleLeft, true);
            UiGen.PutTL(name.rectTransform, 88f, 8f, 200f, 28f);
            UiGen.Tag(rt, "Potential", "紫 · 上品", UiPalette.VioletBright, 88f, 38f, 90f, 22f);

            var realm = UiGen.Txt(rt, "Realm", "练气 · 三层", 14, UiPalette.Paper, TextAnchor.MiddleLeft);
            UiGen.PutTL(realm.rectTransform, 200f, 12f, 110f, 22f);
            var root = UiGen.Txt(rt, "Root", "水 · 天灵根", 14, UiPalette.AzuriteBright, TextAnchor.MiddleLeft);
            UiGen.PutTL(root.rectTransform, 200f, 40f, 130f, 22f);

            var recommend = UiGen.Txt(rt, "Recommend", "炼丹 92%", 15, UiPalette.MalachiteBright, TextAnchor.MiddleLeft, true);
            UiGen.PutTL(recommend.rectTransform, 340f, 12f, 130f, 22f);
            var recommend2 = UiGen.Txt(rt, "Recommend2", "种植 71%", 13, UiPalette.Mist, TextAnchor.MiddleLeft);
            UiGen.PutTL(recommend2.rectTransform, 340f, 40f, 130f, 20f);

            UiGen.Tag(rt, "Status", "工作中", UiPalette.AzuriteBright, 490f, 14f, 64f, 22f);
            var lifespan = UiGen.Txt(rt, "Lifespan", "寿元 286/360", 13, UiPalette.Mist, TextAnchor.MiddleLeft);
            UiGen.PutTL(lifespan.rectTransform, 490f, 42f, 120f, 20f);

            UiGen.BtnAt(rt, "AssignButton", "分派", UiGen.BottomRight, new Vector2(-16f, 31f), new Vector2(84f, 34f), UiGen.BtnStyle.Secondary, 14);
            UiGen.BtnAt(rt, "DetailButton", "详情", UiGen.BottomRight, new Vector2(-108f, 31f), new Vector2(76f, 34f), UiGen.BtnStyle.Secondary, 14);

            var layout = rt.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = 96f;
            layout.flexibleWidth = 1f;
            UiGen.SavePrefab(rt.gameObject, UiPrefabs.DiscipleCard);
        }

        private static void BuildQuestItem(Transform buildRoot)
        {
            var rt = CardRoot("QuestItem", buildRoot, 860f, 92f, out _);

            UiGen.Tag(rt, "Type", "主线", UiPalette.Gold, 16f, 14f, 52f, 22f);
            var title = UiGen.Txt(rt, "Title", "修复大殿", 18, UiPalette.Paper, TextAnchor.MiddleLeft, true);
            UiGen.PutTL(title.rectTransform, 80f, 10f, 340f, 26f);
            var desc = UiGen.Txt(rt, "Desc", "建造大殿，恢复宗门气象", 13, UiPalette.Mist, TextAnchor.MiddleLeft);
            UiGen.PutTL(desc.rectTransform, 80f, 38f, 400f, 22f);

            var bar = UiGen.Bar(rt, "Progress", 0.4f, UiPalette.MalachiteBright);
            UiGen.PutTL((RectTransform)bar.transform.parent, 80f, 62f, 280f, 8f);
            var progress = UiGen.Txt(rt, "ProgressText", "12/30", 13, UiPalette.Paper, TextAnchor.MiddleLeft, true);
            UiGen.PutTL(progress.rectTransform, 368f, 55f, 60f, 20f);

            UiGen.Tag(rt, "Reward", "奖励 100 灵石", UiPalette.Gold, 470f, 14f, 160f, 22f);
            var state = UiGen.Txt(rt, "State", "进行中", 13, UiPalette.AzuriteBright, TextAnchor.MiddleLeft);
            UiGen.PutTL(state.rectTransform, 470f, 44f, 100f, 20f);

            UiGen.BtnAt(rt, "TrackButton", "追踪", UiGen.BottomRight, new Vector2(-16f, 29f), new Vector2(80f, 34f), UiGen.BtnStyle.Secondary, 14);
            UiGen.BtnAt(rt, "ClaimButton", "领取", UiGen.BottomRight, new Vector2(-104f, 29f), new Vector2(80f, 34f), UiGen.BtnStyle.Primary, 14);

            var layout = rt.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = 92f;
            layout.flexibleWidth = 1f;
            UiGen.SavePrefab(rt.gameObject, UiPrefabs.QuestItem);
        }

        private static void BuildResourceSlot(Transform buildRoot)
        {
            var rt = CardRoot("ResourceSlot", buildRoot, 120f, 120f, out _);
            UiGen.IconCircle(rt, "Icon", "灵", UiPalette.Gold, 32f, 14f, 56f);
            var name = UiGen.Txt(rt, "Name", "灵石", 12, UiPalette.Mist, TextAnchor.MiddleCenter);
            UiGen.PutTL(name.rectTransform, 10f, 76f, 100f, 16f);
            var count = UiGen.Txt(rt, "Count", "1,280", 15, UiPalette.Gold, TextAnchor.MiddleCenter, true);
            UiGen.PutTL(count.rectTransform, 10f, 92f, 100f, 20f);
            UiGen.SavePrefab(rt.gameObject, UiPrefabs.ResourceSlot);
        }

        private static void BuildWorkOrderItem(Transform buildRoot)
        {
            var rt = CardRoot("WorkOrderItem", buildRoot, 980f, 80f, out _);

            UiGen.Tag(rt, "Type", "建造", UiPalette.Gold, 16f, 12f, 50f, 20f);
            var target = UiGen.Txt(rt, "Target", "空地 (12, 8)", 16, UiPalette.Paper, TextAnchor.MiddleLeft, true);
            UiGen.PutTL(target.rectTransform, 78f, 8f, 180f, 24f);
            var priority = UiGen.Txt(rt, "PriorityLabel", "优先级", 12, UiPalette.Mist, TextAnchor.MiddleLeft);
            UiGen.PutTL(priority.rectTransform, 78f, 38f, 50f, 18f);

            for (int i = 0; i < 5; i++)
            {
                var pip = UiGen.Img(rt, "Pip" + (i + 1), UiSprites.Dot, i < 3 ? UiPalette.Gold : UiPalette.Ink700, false, false);
                UiGen.PutTL(pip, 132f + i * 16f, 42f, 10f, 10f);
            }

            UiGen.BtnAt(rt, "UpButton", "▲", UiGen.TopLeft, new Vector2(220f, -40f), new Vector2(22f, 18f), UiGen.BtnStyle.Secondary, 10);
            UiGen.BtnAt(rt, "DownButton", "▼", UiGen.TopLeft, new Vector2(246f, -40f), new Vector2(22f, 18f), UiGen.BtnStyle.Secondary, 10);

            UiGen.IconCircle(rt, "Avatar", "云", UiPalette.GoldBright, 300f, 24f, 32f);
            var assignee = UiGen.Txt(rt, "Assignee", "云无咎", 14, UiPalette.Paper, TextAnchor.MiddleLeft);
            UiGen.PutTL(assignee.rectTransform, 340f, 30f, 90f, 20f);

            var bar = UiGen.Bar(rt, "Progress", 0.68f, UiPalette.MalachiteBright);
            UiGen.PutTL((RectTransform)bar.transform.parent, 450f, 36f, 220f, 8f);
            var percent = UiGen.Txt(rt, "Percent", "68%", 13, UiPalette.MalachiteBright, TextAnchor.MiddleLeft, true);
            UiGen.PutTL(percent.rectTransform, 678f, 29f, 50f, 18f);

            UiGen.BtnAt(rt, "CancelButton", "取消", UiGen.BottomRight, new Vector2(-16f, 24f), new Vector2(76f, 32f), UiGen.BtnStyle.Danger, 14);

            var layout = rt.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = 80f;
            layout.flexibleWidth = 1f;
            UiGen.SavePrefab(rt.gameObject, UiPrefabs.WorkOrderItem);
        }

        private static void BuildSaveSlotItem(Transform buildRoot)
        {
            var rt = CardRoot("SaveSlotItem", buildRoot, 1000f, 140f, out _);

            var thumb = UiGen.Img(rt, "Thumbnail", UiSprites.Slot, Color.white, true, false);
            UiGen.PutTL(thumb, 16f, 20f, 140f, 100f);
            var thumbGlyph = UiGen.Txt(thumb.transform, "Glyph", "宗", 36, UiPalette.GoldBright, TextAnchor.MiddleCenter, true);
            UiGen.FillRect(thumbGlyph.rectTransform);

            var title = UiGen.Txt(rt, "Title", "青云宗 · 3 星 · 筑基 · 第 12 年", 18, UiPalette.Paper, TextAnchor.MiddleLeft, true);
            UiGen.PutTL(title.rectTransform, 176f, 18f, 620f, 26f);
            var date = UiGen.Txt(rt, "Date", "2026-11-07 20:00", 13, UiPalette.Mist, TextAnchor.MiddleLeft);
            UiGen.PutTL(date.rectTransform, 176f, 52f, 300f, 20f);
            var meta = UiGen.Txt(rt, "Meta", "主线 3/10 · 弟子 12 · 声望 320", 13, UiPalette.AzuriteBright, TextAnchor.MiddleLeft);
            UiGen.PutTL(meta.rectTransform, 176f, 80f, 500f, 20f);

            UiGen.BtnAt(rt, "LoadButton", "读取", UiGen.BottomRight, new Vector2(-128f, 51f), new Vector2(100f, 38f), UiGen.BtnStyle.Primary, 15);
            UiGen.BtnAt(rt, "DeleteButton", "删除", UiGen.BottomRight, new Vector2(-36f, 51f), new Vector2(80f, 38f), UiGen.BtnStyle.Secondary, 15);

            var layout = rt.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = 140f;
            layout.flexibleWidth = 1f;
            UiGen.SavePrefab(rt.gameObject, UiPrefabs.SaveSlotItem);
        }

        private static RectTransform CardRoot(string name, Transform buildRoot, float width, float height, out Image bg)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            var rt = (RectTransform)go.transform;
            rt.SetParent(buildRoot, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = UiGen.Center;
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(width, height);
            go.AddComponent<UiFontBinder>();

            bg = UiGen.ImgFull(go.transform, "Bg", UiSprites.PanelInner, Color.white, true, true);
            var button = go.AddComponent<Button>();
            button.targetGraphic = bg;
            button.transition = Selectable.Transition.None;
            go.AddComponent<UiButtonFx>();
            return rt;
        }
    }
}
