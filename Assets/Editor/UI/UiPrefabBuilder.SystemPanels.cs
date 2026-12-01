using UnityEngine;
using UnityEngine.UI;
using ImmortalSect.Presentation.UI;
using ImmortalSect.Framework.UI;

namespace ImmortalSect.EditorTools.UI
{
    internal static partial class UiPrefabBuilder
    {
        // ---------------- 暂停菜单 ----------------

        private static void BuildPausePanel(Transform buildRoot)
        {
            var window = NewPanel(buildRoot, "PausePanel", UiPanel.PanelKind.List,
                new Vector2(560f, 680f), true, out var panel);
            Header(window, "暂停", "Esc 继续 · 游戏时间已暂停", "Ⅱ", UiPalette.GoldBright);

            string[] labels = { "继续", "保存", "读档", "设置", "返回主菜单", "退出游戏" };
            for (int i = 0; i < labels.Length; i++)
            {
                var style = i == 0 ? UiGen.BtnStyle.Primary : i == 5 ? UiGen.BtnStyle.Danger : UiGen.BtnStyle.Secondary;
                UiGen.TLBtn(window, "Button_" + labels[i], labels[i], 60f, 112f + i * 68f, 440f, 56f, style, 18);
            }

            var version = UiGen.Txt(window, "Version", "v0.2.0 · 原型 · 存档位于 persistentDataPath", 11, UiPalette.Alpha(UiPalette.Mist, 0.8f), TextAnchor.MiddleCenter);
            UiGen.PutBC(version.rectTransform, 0f, 24f, 480f, 18f);

            UiGen.SavePrefab(panel.gameObject, UiPrefabs.PausePanel);
        }

        // ---------------- 设置面板 ----------------

        private static void BuildSettingsPanel(Transform buildRoot)
        {
            var window = NewPanel(buildRoot, "SettingsPanel", UiPanel.PanelKind.Info,
                new Vector2(1300f, 820f), true, out var panel);
            Header(window, "设置", "修改即时生效 · 游戏性 / 音频 / 画面 / 语言 / 操作", "设", UiPalette.Mist);

            TabBar(window, new[] { "音频", "画面", "语言", "操作", "游戏性" }, 28f, 96f, 0, 100f, 8f);

            var content = Inner(window, "Content", 28f, 144f, 1244f, 560f);
            var audioPage = SettingsPage(content, "PageAudio", 0);
            SettingsAudioPage(audioPage);
            var videoPage = SettingsPage(content, "PageVideo", 1);
            SettingsVideoPage(videoPage);
            var languagePage = SettingsPage(content, "PageLanguage", 2);
            SettingsLanguagePage(languagePage);
            var controlsPage = SettingsPage(content, "PageControls", 3);
            SettingsControlsPage(controlsPage);
            var gameplayPage = SettingsPage(content, "PageGameplay", 4);
            SettingsGameplayPage(gameplayPage);

            UiGen.BtnAt(window, "ResetButton", "恢复默认", UiGen.BottomLeft, new Vector2(32f, 24f), new Vector2(160f, 44f), UiGen.BtnStyle.Secondary, 16);
            UiGen.BtnAt(window, "ApplyButton", "应用", UiGen.BottomRight, new Vector2(-32f, 24f), new Vector2(140f, 44f), UiGen.BtnStyle.Primary, 16);
            var hint = UiGen.Txt(window, "FooterHint", "设置会持久化到配置文件；恢复默认将弹出确认弹窗", 12, UiPalette.Mist, TextAnchor.MiddleRight);
            UiGen.PutBR(hint.rectTransform, 190f, 36f, 560f, 20f);

            UiGen.SavePrefab(panel.gameObject, UiPrefabs.SettingsPanel);
        }

        private static RectTransform SettingsPage(Image content, string name, int index)
        {
            var page = UiGen.TL(content.transform, name, 0f, 0f, 1244f, 560f);
            page.gameObject.SetActive(index == 0);
            return page;
        }

        private static void SettingsAudioPage(RectTransform page)
        {
            UiGen.Section(page, "音频", 24f, 20f, 300f);
            SliderRow(page, "Music", 24f, 64f, "音乐音量", 0.6f, "60%");
            SliderRow(page, "Sfx", 24f, 124f, "音效音量", 0.8f, "80%");
            SliderRow(page, "Ambient", 24f, 184f, "环境音量", 0.45f, "45%");

            var mute = UiGen.MakeToggle(page, "Mute", false);
            UiGen.PutTL(mute, 24f, 244f, 28f, 28f);
            var muteLabel = UiGen.Txt(page, "MuteLabel", "静音", 15, UiPalette.Paper, TextAnchor.MiddleLeft);
            UiGen.PutTL(muteLabel.rectTransform, 64f, 246f, 200f, 24f);
            var muteHint = UiGen.Txt(page, "MuteHint", "静音后仍保留关键广播提示音", 12, UiPalette.Mist, TextAnchor.MiddleLeft);
            UiGen.PutTL(muteHint.rectTransform, 64f, 272f, 420f, 18f);

            var note = UiGen.Wrapped(page, "Note", "音频总线：BGM / SFX / UI 三组，正式版由 AudioManager 混音器接管。", 13, UiPalette.Mist);
            UiGen.PutTL(note.rectTransform, 24f, 330f, 700f, 60f);
        }

        private static void SliderRow(RectTransform page, string name, float x, float y, string label, float value, string text)
        {
            var l = UiGen.Txt(page, "Label_" + name, label, 15, UiPalette.Paper, TextAnchor.MiddleLeft);
            UiGen.PutTL(l.rectTransform, x, y, 150f, 24f);
            var slider = UiGen.MakeSlider(page, name, value);
            UiGen.PutTL(slider, x + 176f, y, 560f, 24f);
            var v = UiGen.Txt(page, "Value_" + name, text, 14, UiPalette.Gold, TextAnchor.MiddleRight, true);
            UiGen.PutTR(v.rectTransform, 24f, y, 80f, 24f);
        }

        private static void SettingsVideoPage(RectTransform page)
        {
            UiGen.Section(page, "画面", 24f, 20f, 300f);
            var label = UiGen.Txt(page, "QualityLabel", "画质", 15, UiPalette.Paper, TextAnchor.MiddleLeft);
            UiGen.PutTL(label.rectTransform, 24f, 64f, 150f, 24f);
            TabBar(page, new[] { "低", "中", "高", "极高" }, 200f, 58f, 2, 90f, 8f);

            var res = UiGen.Txt(page, "ResLabel", "分辨率", 15, UiPalette.Paper, TextAnchor.MiddleLeft);
            UiGen.PutTL(res.rectTransform, 24f, 118f, 150f, 24f);
            Dropdown(page, "Resolution", 200f, 112f, 260f, "1920 × 1080");

            var full = UiGen.MakeToggle(page, "Fullscreen", true);
            UiGen.PutTL(full, 24f, 178f, 28f, 28f);
            var fullLabel = UiGen.Txt(page, "FullscreenLabel", "全屏", 15, UiPalette.Paper, TextAnchor.MiddleLeft);
            UiGen.PutTL(fullLabel.rectTransform, 64f, 180f, 200f, 24f);
            var vsync = UiGen.MakeToggle(page, "VSync", true);
            UiGen.PutTL(vsync, 24f, 228f, 28f, 28f);
            var vsyncLabel = UiGen.Txt(page, "VSyncLabel", "垂直同步", 15, UiPalette.Paper, TextAnchor.MiddleLeft);
            UiGen.PutTL(vsyncLabel.rectTransform, 64f, 230f, 200f, 24f);

            var note = UiGen.Wrapped(page, "Note", "原型阶段使用 URP 默认管线；正式版接入画质分级与分辨率切换。", 13, UiPalette.Mist);
            UiGen.PutTL(note.rectTransform, 24f, 296f, 700f, 60f);
        }

        private static void SettingsLanguagePage(RectTransform page)
        {
            UiGen.Section(page, "语言", 24f, 20f, 300f);
            var label = UiGen.Txt(page, "LanguageLabel", "界面语言", 15, UiPalette.Paper, TextAnchor.MiddleLeft);
            UiGen.PutTL(label.rectTransform, 24f, 64f, 150f, 24f);
            Dropdown(page, "Language", 200f, 58f, 260f, "简体中文");

            var font = UiGen.Txt(page, "FontLabel", "字体大小", 15, UiPalette.Paper, TextAnchor.MiddleLeft);
            UiGen.PutTL(font.rectTransform, 24f, 118f, 150f, 24f);
            TabBar(page, new[] { "小", "中", "大" }, 200f, 112f, 1, 90f, 8f);

            var note = UiGen.Wrapped(page, "Note", "当前为系统字体方案；正式接入时替换为 TMP FontAsset（中文子集 + 回退字体）。", 13, UiPalette.Mist);
            UiGen.PutTL(note.rectTransform, 24f, 186f, 760f, 60f);
        }

        private static void SettingsControlsPage(RectTransform page)
        {
            UiGen.Section(page, "操作", 24f, 20f, 300f);
            string[] actions = { "移动视角", "暂停 / 继续", "加速", "关闭界面", "快捷面板" };
            string[] keys = { "鼠标左键拖拽", "空格", "1 / 2 / 4", "Esc", "Tab" };
            for (int i = 0; i < actions.Length; i++)
            {
                float y = 64f + i * 46f;
                var row = UiGen.Img(page, "KeyRow" + i, UiSprites.PanelInner, Color.white, true, false);
                UiGen.PutTL(row, 24f, y, 760f, 38f);
                var a = UiGen.Txt(row.transform, "Action", actions[i], 14, UiPalette.Paper, TextAnchor.MiddleLeft);
                UiGen.PutML(a.rectTransform, 16f, 0f, 260f, 22f);
                var k = UiGen.Txt(row.transform, "Key", keys[i], 14, UiPalette.GoldBright, TextAnchor.MiddleRight, true);
                UiGen.PutMR(k.rectTransform, 16f, 0f, 420f, 22f);
            }
        }

        private static void SettingsGameplayPage(RectTransform page)
        {
            UiGen.Section(page, "游戏性", 24f, 20f, 300f);

            var auto = UiGen.Txt(page, "AutoSaveLabel", "自动存档间隔", 15, UiPalette.Paper, TextAnchor.MiddleLeft);
            UiGen.PutTL(auto.rectTransform, 24f, 64f, 170f, 24f);
            Dropdown(page, "AutoSave", 200f, 58f, 260f, "每 5 天");

            var tips = UiGen.MakeToggle(page, "TipsToggle", true);
            UiGen.PutTL(tips, 24f, 118f, 28f, 28f);
            var tipsLabel = UiGen.Txt(page, "TipsLabel", "Tips 广播通知", 15, UiPalette.Paper, TextAnchor.MiddleLeft);
            UiGen.PutTL(tipsLabel.rectTransform, 64f, 120f, 300f, 24f);
            var tipsHint = UiGen.Txt(page, "TipsHint", "关闭后仅保留弹窗与顶栏常驻信息", 12, UiPalette.Mist, TextAnchor.MiddleLeft);
            UiGen.PutTL(tipsHint.rectTransform, 64f, 146f, 420f, 18f);

            var blur = UiGen.MakeToggle(page, "BlurToggle", true);
            UiGen.PutTL(blur, 24f, 196f, 28f, 28f);
            var blurLabel = UiGen.Txt(page, "BlurLabel", "弹窗背景模糊", 15, UiPalette.Paper, TextAnchor.MiddleLeft);
            UiGen.PutTL(blurLabel.rectTransform, 64f, 198f, 300f, 24f);
            var blurHint = UiGen.Txt(page, "BlurHint", "列表 / 确认 / 强引导类默认开启", 12, UiPalette.Mist, TextAnchor.MiddleLeft);
            UiGen.PutTL(blurHint.rectTransform, 64f, 224f, 420f, 18f);

            UiGen.BtnAt(page, "RestartGuide", "重新播放新手引导", UiGen.TopLeft, new Vector2(24f, -286f), new Vector2(220f, 44f), UiGen.BtnStyle.Secondary, 15);
        }

        private static void Dropdown(Transform parent, string name, float x, float y, float width, string value)
        {
            var bg = UiGen.Img(parent, name, UiSprites.Slot, Color.white, true, true);
            UiGen.PutTL(bg, x, y, width, 44f);
            var label = UiGen.Txt(bg.transform, "Label", value + "   ▼", 14, UiPalette.Paper, TextAnchor.MiddleLeft);
            UiGen.FillRect(label.rectTransform, 14f, 0f, 10f, 0f);
            var button = bg.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            button.transition = Selectable.Transition.ColorTint;
            bg.gameObject.AddComponent<UiButtonFx>();
        }

        // ---------------- 主菜单 ----------------

        private static void BuildMainMenu(Transform buildRoot)
        {
            var screen = NewScreen("MainMenu", UiPanel.PanelKind.Screen, false, false, out var panel);
            screen.SetParent(buildRoot, false);

            var bg = UiGen.ImgFull(screen, "Background", UiSprites.MenuBackground, Color.white, false, false);
            bg.type = Image.Type.Simple;
            var dim = UiGen.ImgFull(screen, "Dim", null, UiPalette.Alpha(UiPalette.Ink900, 0.18f), false, false);

            var title = UiGen.Txt(screen, "Title", "ImmortalSect", 54, UiPalette.GoldBright, TextAnchor.MiddleCenter, true);
            UiGen.PutC(title.rectTransform, 0f, 280f, 900f, 70f);
            var cn = UiGen.Txt(screen, "CnTitle", "《仙门》", 40, UiPalette.Paper, TextAnchor.MiddleCenter, true);
            UiGen.PutC(cn.rectTransform, 0f, 218f, 600f, 50f);
            var sub = UiGen.Txt(screen, "Subtitle", "Q版国风仙侠 · 宗门模拟 · Prototype", 14, UiPalette.Mist, TextAnchor.MiddleCenter);
            UiGen.PutC(sub.rectTransform, 0f, 176f, 600f, 24f);
            var line = UiGen.Img(screen, "Divider", null, UiPalette.Alpha(UiPalette.Gold, 0.4f), false, false);
            UiGen.PutC(line, 0f, 150f, 300f, 1f);

            string[] labels = { "继续游戏", "开始游戏", "选择存档", "设置", "退出游戏" };
            for (int i = 0; i < labels.Length; i++)
            {
                var style = i == 1 ? UiGen.BtnStyle.Primary : i == 4 ? UiGen.BtnStyle.Secondary : UiGen.BtnStyle.Secondary;
                var btn = UiGen.BtnAt(screen, "Button_" + labels[i], labels[i], UiGen.Center,
                    new Vector2(0f, 92f - i * 74f), new Vector2(420f, 62f), style, 20);
                if (i == 0)
                    btn.interactable = false;
            }

            var version = UiGen.Txt(screen, "Version", "v0.2.0 · 原型", 12, UiPalette.Mist, TextAnchor.MiddleRight);
            UiGen.PutTR(version.rectTransform, 32f, 24f, 220f, 20f);
            var copyright = UiGen.Txt(screen, "Copyright", "© 2026 ImmortalSect · 仅供原型演示", 12, UiPalette.Mist, TextAnchor.MiddleLeft);
            UiGen.PutBL(copyright.rectTransform, 32f, 24f, 420f, 20f);

            UiGen.SavePrefab(panel.gameObject, UiPrefabs.MainMenu);
        }

        // ---------------- 新游戏设置 ----------------

        private static void BuildNewGamePanel(Transform buildRoot)
        {
            var window = NewPanel(buildRoot, "NewGamePanel", UiPanel.PanelKind.List,
                new Vector2(1100f, 720f), true, out var panel);
            Header(window, "新游戏设置", "10 §10.3 · 主角创建 / 难度 / 地图种子", "启", UiPalette.GoldBright);

            UiGen.Section(window, "主角创建", 48f, 108f, 300f);

            var rootLabel = UiGen.Txt(window, "RootLabel", "灵根", 15, UiPalette.Paper, TextAnchor.MiddleLeft);
            UiGen.PutTL(rootLabel.rectTransform, 48f, 152f, 70f, 24f);
            string[] elements = { "金", "木", "水", "火", "土" };
            for (int i = 0; i < elements.Length; i++)
            {
                var style = i == 2 ? UiGen.BtnStyle.Primary : UiGen.BtnStyle.Secondary;
                UiGen.TLBtn(window, "Element_" + elements[i], elements[i], 130f + i * 86f, 146f, 78f, 42f, style, 16);
            }

            var qualityLabel = UiGen.Txt(window, "QualityLabel", "资质", 15, UiPalette.Paper, TextAnchor.MiddleLeft);
            UiGen.PutTL(qualityLabel.rectTransform, 48f, 212f, 70f, 24f);
            UiGen.TLBtn(window, "RandomQuality", "随机", 130f, 206f, 100f, 40f, UiGen.BtnStyle.Secondary, 15);
            var quality = UiGen.Txt(window, "Quality", "天灵根（水）", 16, UiPalette.GoldBright, TextAnchor.MiddleLeft, true);
            UiGen.PutTL(quality.rectTransform, 250f, 214f, 300f, 24f);

            var identityLabel = UiGen.Txt(window, "IdentityLabel", "身份", 15, UiPalette.Paper, TextAnchor.MiddleLeft);
            UiGen.PutTL(identityLabel.rectTransform, 48f, 272f, 70f, 24f);
            Dropdown(window, "Identity", 130f, 266f, 240f, "散修");
            var difficultyLabel = UiGen.Txt(window, "DifficultyLabel", "难度", 15, UiPalette.Paper, TextAnchor.MiddleLeft);
            UiGen.PutTL(difficultyLabel.rectTransform, 600f, 272f, 70f, 24f);
            Dropdown(window, "Difficulty", 680f, 266f, 180f, "普通");

            var seedLabel = UiGen.Txt(window, "SeedLabel", "地图种子", 15, UiPalette.Paper, TextAnchor.MiddleLeft);
            UiGen.PutTL(seedLabel.rectTransform, 48f, 332f, 70f, 24f);
            var seed = UiGen.Img(window, "SeedField", UiSprites.Slot, Color.white, true, true);
            UiGen.PutTL(seed, 130f, 326f, 240f, 44f);
            var seedText = UiGen.Txt(seed.transform, "Value", "20261116", 15, UiPalette.Paper, TextAnchor.MiddleLeft);
            UiGen.FillRect(seedText.rectTransform, 14f, 0f, 10f, 0f);
            UiGen.TLBtn(window, "RandomSeed", "🎲 随机", 390f, 326f, 110f, 44f, UiGen.BtnStyle.Secondary, 15);

            UiGen.Divider(window, 48f, 400f, 1004f, 1f, 0.25f);
            var summary = Inner(window, "Summary", 48f, 420f, 1004f, 150f);
            UiGen.Section(summary.transform, "开局预览", 20f, 16f, 300f);
            var line1 = UiGen.Txt(summary.transform, "Line1", "境界 练气一层 · 初始灵石 200 · 宗门驻地 青云山", 15, UiPalette.Paper, TextAnchor.MiddleLeft);
            UiGen.PutTL(line1.rectTransform, 20f, 50f, 960f, 24f);
            var line2 = UiGen.Wrapped(summary.transform, "Line2", "灵根决定功法契合与职业匹配；难度影响事件频率与突破成功率；地图种子决定世界节点与秘境分布。", 13, UiPalette.Mist);
            UiGen.PutTL(line2.rectTransform, 20f, 84f, 960f, 44f);

            UiGen.BtnAt(window, "StartButton", "开始", UiGen.BottomRight, new Vector2(-48f, 32f), new Vector2(160f, 48f), UiGen.BtnStyle.Primary, 18);
            UiGen.BtnAt(window, "BackButton", "返回", UiGen.BottomRight, new Vector2(-220f, 32f), new Vector2(140f, 48f), UiGen.BtnStyle.Secondary, 17);

            UiGen.SavePrefab(panel.gameObject, UiPrefabs.NewGamePanel);
        }

        // ---------------- 存档选择 ----------------

        private static void BuildSaveSelectPanel(Transform buildRoot)
        {
            var window = NewPanel(buildRoot, "SaveSelectPanel", UiPanel.PanelKind.List,
                new Vector2(1100f, 760f), true, out var panel);
            Header(window, "选择存档", "10 §10.4 · 读取 / 删除 · 最多 3 个槽位", "档", UiPalette.AzuriteBright);

            for (int i = 0; i < 2; i++)
            {
                var card = UiGen.InstantiateCard(window, UiPrefabs.SaveSlotItem, 1000f, 140f);
                if (card != null)
                {
                    PlaceCard(card, 50f, 116f + i * 150f, 1000f, 140f);
                    if (i == 1)
                    {
                        SetText(card.transform, "Title", "破阵门 · 1 星 · 练气 · 第 3 年");
                        SetText(card.transform, "Date", "2026-11-06 18:00");
                        SetText(card.transform, "Meta", "主线 1/10 · 弟子 4 · 声望 60");
                    }
                }
            }

            var empty = Inner(window, "EmptySlot", 50f, 416f, 1000f, 140f);
            var emptyLabel = UiGen.Txt(empty.transform, "Label", "空槽位", 20, UiPalette.Mist, TextAnchor.MiddleLeft);
            UiGen.PutML(emptyLabel.rectTransform, 24f, 0f, 300f, 30f);
            var newGame = UiGen.BtnAt(empty.transform, "NewGameButton", "开始新游戏", UiGen.MidRight, new Vector2(-24f, 0f), new Vector2(180f, 44f), UiGen.BtnStyle.Primary, 16);

            var hint = UiGen.Txt(window, "Hint", "↑↓ 选择 · Enter 读取 · Delete 删除", 12, UiPalette.Mist, TextAnchor.MiddleLeft);
            UiGen.PutBL(hint.rectTransform, 50f, 30f, 500f, 20f);
            UiGen.BtnAt(window, "CloseFooter", "关闭", UiGen.BottomRight, new Vector2(-50f, 24f), new Vector2(120f, 44f), UiGen.BtnStyle.Secondary, 16);

            UiGen.SavePrefab(panel.gameObject, UiPrefabs.SaveSelectPanel);
        }

        private static void PlaceCard(GameObject card, float x, float y, float w, float h)
        {
            var rt = (RectTransform)card.transform;
            rt.SetParent(card.transform.parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = UiGen.TopLeft;
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
        }
    }
}
