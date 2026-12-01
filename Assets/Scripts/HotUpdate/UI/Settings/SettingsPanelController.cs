using System;
using ImmortalSect.Framework.Audio;
using ImmortalSect.Framework.UI;
using ImmortalSect.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ImmortalSect.Presentation.UI
{
	/// <summary>
	/// 设置面板：音频（音乐/音效/环境 + 静音，实时生效并持久化）、画面（分辨率/全屏/垂直同步）、
	/// 语言（重建 GameState 应用）、恢复默认。生成器的「下拉」是 Button + Label 子节点，按按钮循环切换。
	/// </summary>
	public sealed class SettingsPanelController : PanelControllerBase
	{
		protected override string PrefabPath => UIPrefabs.SettingsPanel;

		private static readonly int[][] Resolutions =
		{
						new[] { 1280, 720 }, new[] { 1920, 1080 }, new[] { 2560, 1440 },
				};
		private static readonly string[] ResolutionLabels = { "1280 × 720", "1920 × 1080", "2560 × 1440" };
		private static readonly string[] LanguageKeys =
				{ GameConfig.LanguageZhCn, GameConfig.LanguageZhTw, GameConfig.LanguageEnUs };
		private static readonly string[] LanguageLabels = { "简体中文", "繁體中文", "English" };

		private int _resolutionIndex = 1;
		private int _languageIndex;

		protected override void BindButtons()
		{
			Bind("ResetButton", ResetDefaults);
			Bind("ApplyButton", Apply);

			BindSlider("Music", 0.8f, v => AudioManager.Instance?.SetBgmVolume(v));
			BindSlider("Sfx", 1f, v => AudioManager.Instance?.SetSfxVolume(v));
			BindSlider("Ambient", 0.45f, v => PlayerPrefs.SetFloat("audio_ambient", v));

			var mute = UINode.Find<Toggle>(Root, "Mute");
			if (mute != null)
				mute.onValueChanged.AddListener(on =>
				{
					if (on)
					{
						AudioManager.Instance?.SetBgmVolume(0f);
						AudioManager.Instance?.SetSfxVolume(0f);
					}
					else
					{
						RestoreAudioFromSliders();
					}
				});

			BindDropdown("Resolution", () => _resolutionIndex, i => _resolutionIndex = i,
					ResolutionLabels.Length, i => ResolutionLabels[i]);
			BindDropdown("Language", () => _languageIndex, i => _languageIndex = i,
					LanguageLabels.Length, i => LanguageLabels[i]);
		}

		protected override void OnPanelOpen()
		{
			// 初始化当前值
			_resolutionIndex = 1;
			for (int i = 0; i < Resolutions.Length; i++)
				if (Mathf.Abs(Screen.width - Resolutions[i][0]) < 10 && Mathf.Abs(Screen.height - Resolutions[i][1]) < 10)
					_resolutionIndex = i;
			_languageIndex = 0;
			for (int i = 0; i < LanguageKeys.Length; i++)
				if (LanguageKeys[i] == UILocale.Language)
					_languageIndex = i;

			RefreshDropdown("Resolution", _resolutionIndex, ResolutionLabels.Length, i => ResolutionLabels[i]);
			RefreshDropdown("Language", _languageIndex, LanguageLabels.Length, i => LanguageLabels[i]);

			SetSlider("Music", PlayerPrefs.GetFloat("audio_bgm", 0.8f));
			SetSlider("Sfx", PlayerPrefs.GetFloat("audio_sfx", 1f));
			SetSlider("Ambient", PlayerPrefs.GetFloat("audio_ambient", 0.45f));

			var full = UINode.Find<Toggle>(Root, "Fullscreen");
			if (full != null)
				full.isOn = Screen.fullScreen;
		}

		protected override void OnPanelClose()
		{
			// 菜单流程（世界暂停）中关闭 → 回主菜单；游戏内直接打开设置则返回游戏
			if (Boot?.Game != null && Boot.Game.Time.Speed == 0)
				UIManager.Instance?.Open<UIPanel>(UIPrefabs.MainMenu);
		}

		// ---------------- 应用 ----------------

		private void Apply()
		{
			// 画面：分辨率 + 全屏 + 垂直同步
			var res = Resolutions[Mathf.Clamp(_resolutionIndex, 0, Resolutions.Length - 1)];
			bool fullscreen = Screen.fullScreen;
			var full = UINode.Find<Toggle>(Root, "Fullscreen");
			if (full != null)
				fullscreen = full.isOn;
			Screen.SetResolution(res[0], res[1], fullscreen);

			var vsync = UINode.Find<Toggle>(Root, "VSync");
			if (vsync != null)
				QualitySettings.vSyncCount = vsync.isOn ? 1 : 0;

			// 语言：重建 GameState（配置文本加载期映射）+ UI 文本立即刷新
			string code = LanguageKeys[Mathf.Clamp(_languageIndex, 0, LanguageKeys.Length - 1)];
			if (Boot != null)
			{
				bool paused = Boot.Game.Time.Speed == 0; // 菜单流程中
				Boot.SetLanguage(code);
				UILocale.SetConfig(Boot.Game.Config.Localization);
				UILocale.SetLanguage(code);
				if (paused)
					Boot.Game.Time.Speed = 0; // 语言重建后保持世界暂停（新 GameState 默认 Speed=1）
			}

			PlayerPrefs.Save();
			UIManager.Instance?.Close(UIPrefabs.SettingsPanel);
		}

		private void ResetDefaults()
		{
			_resolutionIndex = 1;
			_languageIndex = 0;

			SetSlider("Music", 0.8f);
			SetSlider("Sfx", 1f);
			SetSlider("Ambient", 0.45f);

			var mute = UINode.Find<Toggle>(Root, "Mute");
			if (mute != null)
				mute.isOn = false;
			var full = UINode.Find<Toggle>(Root, "Fullscreen");
			if (full != null)
				full.isOn = true;
			var vsync = UINode.Find<Toggle>(Root, "VSync");
			if (vsync != null)
				vsync.isOn = true;

			RefreshDropdown("Resolution", _resolutionIndex, ResolutionLabels.Length, i => ResolutionLabels[i]);
			RefreshDropdown("Language", _languageIndex, LanguageLabels.Length, i => LanguageLabels[i]);
		}

		private void RestoreAudioFromSliders()
		{
			var music = UINode.Find<Slider>(Root, "Music");
			var sfx = UINode.Find<Slider>(Root, "Sfx");
			if (music != null)
				AudioManager.Instance?.SetBgmVolume(music.value);
			if (sfx != null)
				AudioManager.Instance?.SetSfxVolume(sfx.value);
		}

		// ---------------- 组件助手 ----------------

		private void BindSlider(string name, float defaultValue, Action<float> onChanged)
		{
			var slider = UINode.Find<Slider>(Root, name);
			if (slider == null)
				return;
			slider.value = defaultValue;
			slider.onValueChanged.AddListener(v =>
			{
				onChanged?.Invoke(v);
				SetText("Value_" + name, Mathf.RoundToInt(v * 100f) + "%");
			});
			SetText("Value_" + name, Mathf.RoundToInt(defaultValue * 100f) + "%");
		}

		private void SetSlider(string name, float value)
		{
			var slider = UINode.Find<Slider>(Root, name);
			if (slider != null)
				slider.value = value;
			SetText("Value_" + name, Mathf.RoundToInt(value * 100f) + "%");
		}

		private void BindDropdown(string name, Func<int> get, Action<int> set, int optionCount, Func<int, string> label)
		{
			var btn = Btn(name);
			if (btn == null)
				return;
			var text = btn.GetComponentInChildren<TMP_Text>();
			btn.onClick.AddListener(() =>
			{
				int next = (get() + 1) % optionCount;
				set(next);
				if (text != null)
					text.text = label(next) + "   ▼";
			});
			if (text != null)
				text.text = label(get()) + "   ▼";
		}

		private void RefreshDropdown(string name, int index, int optionCount, Func<int, string> label)
		{
			var btn = Btn(name);
			if (btn == null)
				return;
			var text = btn.GetComponentInChildren<TMP_Text>();
			if (text != null)
				text.text = label(Mathf.Clamp(index, 0, optionCount - 1)) + "   ▼";
		}
	}
}
