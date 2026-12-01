using ImmortalSect.Framework;
using ImmortalSect.Framework.HotUpdate;
using ImmortalSect.Framework.UI;
using ImmortalSect.Game.Save;
using UnityEngine;

namespace ImmortalSect.Presentation.UI
{
	// ---------------- 主菜单 ----------------

	public sealed class MainMenuController : PanelControllerBase
	{
		protected override string PrefabPath => UIPrefabs.MainMenu;

		protected override void BindButtons()
		{
			Bind("Button_继续游戏", ContinueGame);
			Bind("Button_开始游戏", () => UIManager.Instance?.Open<UIPanel>(UIPrefabs.NewGamePanel));
			Bind("Button_选择存档", () => UIManager.Instance?.Open<UIPanel>(UIPrefabs.SaveSelectPanel));
			Bind("Button_设置", () => UIManager.Instance?.Open<UIPanel>(UIPrefabs.SettingsPanel));
			Bind("Button_退出游戏", () => Application.Quit());
		}

		protected override void OnPanelShow()
		{
			// 进入主菜单流：隐藏游戏常驻 UI、关闭游戏内面板、暂停世界
			UIFlow.ShowMainMenuOnly();
			if (Boot?.Game != null)
				Boot.Game.Time.Speed = 0;

			// 有槽位 1 存档时启用「继续游戏」
			var btn = Btn("Button_继续游戏");
			if (btn != null)
				btn.interactable = GameBoot.Instance != null && SaveSlots.HasSave(GameBoot.Instance.SaveDirectory, 1);

			// 版本号（含热更版本，验证热更生效用）
			string hot = HotUpdateHost.Entry?.Version;
			SetText("Version", "v0.3.0 · 原型" + (string.IsNullOrEmpty(hot) ? "" : " · 热更 " + hot));
		}

		private void ContinueGame()
		{
			if (GameBoot.Instance?.LoadGameFromSlot(1) == true)
			{
				UIFlow.ShowGameHud();
				UIManager.Instance?.Close(UIPrefabs.MainMenu);
			}
		}
	}
}
