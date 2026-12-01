using UnityEngine;

namespace ImmortalSect.Framework.UI
{
	/// <summary>
	/// UI 色板：与 `Doc/技术文档/美术与UI设计规范.md` §2 的丹青五色 + 玄墨一一对应。
	/// 预制体在生成时把颜色烘焙进 Sprite/Image；运行期需要动态着色时统一从这里取，避免散落魔数。
	/// </summary>
	public static class UIPalette
	{
		// §2.1 基础色
		public static readonly Color Ink900 = Hex("#1E2128");
		public static readonly Color Ink800 = Hex("#2A3039");
		public static readonly Color Ink700 = Hex("#39424E");
		public static readonly Color Paper = Hex("#F2EBD8");
		public static readonly Color Mist = Hex("#8A94A6");

		// §2.2 语义色（亮阶）
		public static readonly Color Gold = Hex("#D8A34A");
		public static readonly Color GoldBright = Hex("#E8C06A");
		public static readonly Color Malachite = Hex("#3E8E6E");
		public static readonly Color MalachiteBright = Hex("#4FA27E");
		public static readonly Color Cinnabar = Hex("#C13D2E");
		public static readonly Color CinnabarBright = Hex("#D9534F");
		public static readonly Color Violet = Hex("#7A5C9E");
		public static readonly Color VioletBright = Hex("#9A7CC0");
		public static readonly Color Azurite = Hex("#3C7A9E");
		public static readonly Color AzuriteBright = Hex("#5A9ABE");
		public static readonly Color Ochre = Hex("#B07A4C");
		public static readonly Color Orange = Hex("#E08A3C");

		/// <summary>潜力 6 色阶：绿 &lt; 蓝 &lt; 紫 &lt; 金 &lt; 红 &lt; 橙（对应 02 §2.3）。</summary>
		public static Color Potential(int tier)
		{
			switch (tier)
			{
				case 1: return MalachiteBright;
				case 2: return AzuriteBright;
				case 3: return VioletBright;
				case 4: return GoldBright;
				case 5: return CinnabarBright;
				default: return Orange;
			}
		}

		public static Color Alpha(Color color, float alpha)
		{
			color.a = alpha;
			return color;
		}

		/// <summary>解析 #RRGGBB / #RRGGBBAA。</summary>
		public static Color Hex(string hex)
		{
			if (string.IsNullOrEmpty(hex))
				return Color.white;
			hex = hex.TrimStart('#');
			if (hex.Length < 6)
				return Color.white;
			float r = Byte(hex, 0) / 255f;
			float g = Byte(hex, 2) / 255f;
			float b = Byte(hex, 4) / 255f;
			float a = hex.Length >= 8 ? Byte(hex, 6) / 255f : 1f;
			return new Color(r, g, b, a);
		}

		private static int Byte(string hex, int index)
		{
			return int.Parse(hex.Substring(index, 2), System.Globalization.NumberStyles.HexNumber);
		}
	}
}
