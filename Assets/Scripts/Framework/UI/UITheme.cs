using System.Collections.Generic;
using ImmortalSect.Core.Events;
using UnityEngine;

namespace ImmortalSect.Framework.UI
{
	/// <summary>
	/// 主题换肤：主题 id → 语义色槽映射。
	/// 着色组件见 Components/UIThemedGraphic.cs，切换主题时自动刷新，无需改动面板逻辑。
	/// </summary>
	public static class UITheme
	{
		public enum Slot
		{
			Background,  // 全局背景
			Panel,       // 面板底
			PanelInner,  // 面板内嵌区
			Primary,     // 主色（金）
			Accent,      // 强调
			Text,        // 主文本
			TextMuted,   // 次要文本
			Danger,      // 危险/红
			Success,     // 成功/绿
		}

		public const string ThemeDanQing = "danqing";   // 默认：丹青
		public const string ThemeInkNight = "inkNight"; // 玄墨夜

		private static readonly Dictionary<string, Dictionary<Slot, Color>> _themes =
				new Dictionary<string, Dictionary<Slot, Color>>
				{
					[ThemeDanQing] = new Dictionary<Slot, Color>
					{
						[Slot.Background] = UIPalette.Ink900,
						[Slot.Panel] = UIPalette.Ink800,
						[Slot.PanelInner] = UIPalette.Ink700,
						[Slot.Primary] = UIPalette.Gold,
						[Slot.Accent] = UIPalette.GoldBright,
						[Slot.Text] = UIPalette.Paper,
						[Slot.TextMuted] = UIPalette.Mist,
						[Slot.Danger] = UIPalette.CinnabarBright,
						[Slot.Success] = UIPalette.MalachiteBright,
					},
					[ThemeInkNight] = new Dictionary<Slot, Color>
					{
						[Slot.Background] = UIPalette.Hex("#0E1218"),
						[Slot.Panel] = UIPalette.Hex("#171D26"),
						[Slot.PanelInner] = UIPalette.Hex("#222B3A"),
						[Slot.Primary] = UIPalette.AzuriteBright,
						[Slot.Accent] = UIPalette.VioletBright,
						[Slot.Text] = UIPalette.Hex("#E8ECF2"),
						[Slot.TextMuted] = UIPalette.Hex("#8A94A6"),
						[Slot.Danger] = UIPalette.CinnabarBright,
						[Slot.Success] = UIPalette.MalachiteBright,
					},
				};

		public static string Current { get; private set; } = ThemeDanQing;

		public static IReadOnlyList<string> Themes
		{
			get
			{
				var keys = new List<string>(_themes.Keys);
				return keys;
			}
		}

		/// <summary>当前主题下某语义槽的颜色。</summary>
		public static Color GetColor(Slot slot)
		{
			if (_themes.TryGetValue(Current, out var palette) && palette.TryGetValue(slot, out var color))
				return color;
			return Color.white;
		}

		/// <summary>切换主题并发布 ThemeChangedEvent（UIThemedGraphic 自动刷新）。</summary>
		public static void SetTheme(string themeId)
		{
			if (!_themes.ContainsKey(themeId) || Current == themeId)
				return;
			Current = themeId;
			EventBus.Publish(new ThemeChangedEvent { ThemeId = themeId });
		}
	}
}
