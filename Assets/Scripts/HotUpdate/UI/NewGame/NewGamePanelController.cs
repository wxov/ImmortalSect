using System;
using ImmortalSect.Framework;
using ImmortalSect.Framework.UI;
using ImmortalSect.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ImmortalSect.Presentation.UI
{
	/// <summary>
	/// 新游戏设置：灵根五行（按钮组）/ 资质（随机）/ 身份与难度（按钮式下拉）/ 地图种子（随机+显示）
	/// → 开始：按开局参数重建 GameState（种子生成地图、难度决定初始灵石与事件频率、灵根资质决定主角属性）。
	/// </summary>
	public sealed class NewGamePanelController : PanelControllerBase
	{
		protected override string PrefabPath => UIPrefabs.NewGamePanel;

		private static readonly string[] IdentityOptions =
				{ NewGameOptions.IdentityLoose, NewGameOptions.IdentityClan, NewGameOptions.IdentityDescendant };

		private string _element = NewGameOptions.ElementWater;
		private string _quality = NewGameOptions.QualityHeaven;
		private int _seed = GameConfig.GridSeed;
		private int _identityIndex;
		private int _difficultyIndex;

		protected override void BindButtons()
		{
			Bind("Element_金", () => SelectElement(NewGameOptions.ElementMetal));
			Bind("Element_木", () => SelectElement(NewGameOptions.ElementWood));
			Bind("Element_水", () => SelectElement(NewGameOptions.ElementWater));
			Bind("Element_火", () => SelectElement(NewGameOptions.ElementFire));
			Bind("Element_土", () => SelectElement(NewGameOptions.ElementEarth));
			Bind("RandomQuality", RollQuality);
			Bind("RandomSeed", RollSeed);
			Bind("StartButton", StartNewGame);
			Bind("BackButton", () => UIManager.Instance?.Close(UIPrefabs.NewGamePanel));

			BindDropdown("Identity", () => _identityIndex, i => _identityIndex = i,
					IdentityOptions.Length, i => NewGameOptions.IdentityLabel(IdentityOptions[i]));
			BindDropdown("Difficulty", () => _difficultyIndex, i => _difficultyIndex = i,
					NewGameOptions.Difficulties.Length, i => NewGameOptions.DifficultyLabel(NewGameOptions.Difficulties[i]));
		}

		protected override void OnPanelOpen()
		{
			_seed = GameConfig.GridSeed;
			SetText("Value", _seed.ToString());
			UpdateElementVisual();
			UpdateQualityText();
			RefreshDropdown("Identity", _identityIndex, IdentityOptions.Length, i => NewGameOptions.IdentityLabel(IdentityOptions[i]));
			RefreshDropdown("Difficulty", _difficultyIndex, NewGameOptions.Difficulties.Length, i => NewGameOptions.DifficultyLabel(NewGameOptions.Difficulties[i]));
		}

		/// <summary>关闭（返回/标题栏 X/互斥）时回主菜单：仅当世界仍暂停（未开始新游戏）才回，开新档后新世界 Speed=1 不回。</summary>
		protected override void OnPanelClose()
		{
			if (Boot?.Game != null && Boot.Game.Time.Speed == 0)
				UIManager.Instance?.Open<UIPanel>(UIPrefabs.MainMenu);
		}

		// ---------------- 交互 ----------------

		private void SelectElement(string element)
		{
			_element = element;
			UpdateElementVisual();
			UpdateQualityText();
		}

		private void UpdateElementVisual()
		{
			foreach (var key in NewGameOptions.Elements)
			{
				var btn = Btn("Element_" + NewGameOptions.ElementLabel(key));
				var img = btn != null ? btn.GetComponent<Image>() : null;
				if (img != null)
					img.color = key == _element ? UIPalette.GoldBright : UIPalette.Ink700;
			}
		}

		private void RollQuality()
		{
			var rng = new System.Random();
			_quality = NewGameOptions.Qualities[rng.Next(NewGameOptions.Qualities.Length)];
			UpdateQualityText();
		}

		private void UpdateQualityText()
				=> SetText("Quality", NewGameOptions.QualityLabel(_quality) + "（" + NewGameOptions.ElementLabel(_element) + "）");

		private void RollSeed()
		{
			_seed = NewGameOptions.RandomSeed();
			SetText("Value", _seed.ToString());
		}

		private void StartNewGame()
		{
			if (Boot == null)
			{
				Debug.LogWarning("[UI] GameBoot 未就绪");
				return;
			}
			var options = new NewGameOptions
			{
				Seed = _seed,
				Element = _element,
				Quality = _quality,
				Identity = IdentityOptions[Mathf.Clamp(_identityIndex, 0, IdentityOptions.Length - 1)],
				Difficulty = NewGameOptions.Difficulties[Mathf.Clamp(_difficultyIndex, 0, NewGameOptions.Difficulties.Length - 1)],
			};
			Boot.StartNewGame(options);
			UIFlow.ShowGameHud();
			UIManager.Instance?.Close(UIPrefabs.NewGamePanel);
			UIManager.Instance?.Close(UIPrefabs.MainMenu);
		}

		// ---------------- 按钮式下拉（生成器的 Dropdown 是 Button + Label 子节点） ----------------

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
