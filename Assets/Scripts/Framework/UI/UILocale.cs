using ImmortalSect.Core.Events;
using ImmortalSect.Game;
using ImmortalSect.Game.Config;

namespace ImmortalSect.Framework.UI
{
	/// <summary>
	/// UI 多语言门面：绑定游戏配置的 LocalizationConfig（UIManager 启动时注入），
	/// 提供 key 查询与运行时语言切换（UI 侧立即生效；游戏数据文本需重新进入游戏）。
	/// 文本绑定组件见 Components/UILocaleText.cs。
	/// </summary>
	public static class UILocale
	{
		public static LocalizationConfig Config { get; private set; }

		public static string Language => Config != null ? Config.Language : GameConfig.DefaultLanguage;

		public static void SetConfig(LocalizationConfig config) => Config = config;

		/// <summary>按 key 取当前语言文本；未命中回退 key 本身。</summary>
		public static string Text(string key)
		{
			if (string.IsNullOrEmpty(key))
				return key;
			if (Config == null)
				return key;
			return Config.Get(key) ?? key;
		}

		/// <summary>运行时切换语言并发布 LanguageChangedEvent（UILocaleText 自动刷新）。</summary>
		public static void SetLanguage(string language)
		{
			if (Config == null)
				return;
			Config.SetLanguage(language);
			EventBus.Publish(new LanguageChangedEvent { Language = Config.Language });
		}
	}
}
