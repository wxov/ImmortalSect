namespace ImmortalSect.Framework.UI
{
	/// <summary>界面打开事件（FirstOpen = 首次实例化打开）。</summary>
	public sealed class UIOpenedEvent
	{
		public string Path;
		public bool FirstOpen;
	}

	/// <summary>界面关闭（隐藏/销毁）事件。</summary>
	public sealed class UIClosedEvent
	{
		public string Path;
	}

	/// <summary>界面语言切换事件（UILocale.SetLanguage 发布）。</summary>
	public sealed class LanguageChangedEvent
	{
		public string Language;
	}

	/// <summary>界面主题切换事件（UITheme.SetTheme 发布）。</summary>
	public sealed class ThemeChangedEvent
	{
		public string ThemeId;
	}
}
