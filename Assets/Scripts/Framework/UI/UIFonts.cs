using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ImmortalSect.Framework.UI
{
	/// <summary>
	/// 中文 UI 字体解析。原型阶段按 `美术与UI设计规范.md` §3 使用系统字体（思源/雅黑等），
	/// 正式接入时替换为 TMP FontAsset 只需改这里 + 重新生成预制体。
	/// </summary>
	public static class UIFonts
	{
		private static Font _ui;
		private static bool _resolved;
		private static TMP_FontAsset _tmp;
		private static bool _tmpResolved;

		/// <summary>TMP 兜底字体（预制体里已直接引用霞鹜文楷 TMP FontAsset，这里仅兜底）。</summary>
		public static TMP_FontAsset Tmp
		{
			get
			{
				if (_tmpResolved)
					return _tmp;
				_tmpResolved = true;
				_tmp = TMP_Settings.defaultFontAsset;
				return _tmp;
			}
		}

		/// <summary>系统可用的中文字体；找不到时退回 Unity 内置 LegacyRuntime。</summary>
		public static Font UI
		{
			get
			{
				if (_resolved)
					return _ui;
				_resolved = true;
				_ui = CreateUIFont();
				return _ui;
			}
		}

		private static readonly string[] Candidates =
		{
						"Microsoft YaHei UI", "Microsoft YaHei", "PingFang SC", "Hiragino Sans GB",
						"Source Han Sans SC", "Noto Sans CJK SC", "Noto Sans SC", "SimHei", "SimSun",
						"Arial Unicode MS",
				};

		private static Font CreateUIFont()
		{
			try
			{
				var installed = new HashSet<string>(Font.GetOSInstalledFontNames());
				foreach (var name in Candidates)
				{
					if (!installed.Contains(name))
						continue;
					var font = Font.CreateDynamicFontFromOSFont(name, 18);
					if (font != null)
						return font;
				}
			}
			catch (System.Exception e)
			{
				Debug.LogWarning("[UIFonts] 系统字体解析失败，回退内置字体：" + e.Message);
			}

			return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
		}

		/// <summary>把根节点下所有文本换成 UI 字体：TMP 兜底 + 旧版 UGUI Text 兼容。</summary>
		public static void ApplyTo(GameObject root)
		{
			if (root == null)
				return;

			// TMP：预制体里已直接引用霞鹜文楷，这里只补 null
			var tmp = Tmp;
			if (tmp != null)
				foreach (var t in root.GetComponentsInChildren<TMP_Text>(true))
					if (t.font == null)
						t.font = tmp;

			// 旧版 UGUI Text（兼容，正式版不再使用）
			var font = UI;
			if (font != null)
				foreach (var text in root.GetComponentsInChildren<Text>(true))
					text.font = font;
		}
	}
}
