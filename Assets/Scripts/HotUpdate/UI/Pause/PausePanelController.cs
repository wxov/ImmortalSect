using ImmortalSect.Framework.UI;
using UnityEngine;

namespace ImmortalSect.Presentation.UI
{
	// ---------------- 暂停菜单 ----------------

	public sealed class PausePanelController : PanelControllerBase
	{
		protected override string PrefabPath => UIPrefabs.PausePanel;

		protected override void BindButtons()
		{
			Bind("Button_继续", () => { if (Boot.Game != null) Boot.Game.Time.Speed = 1; UIManager.Instance?.Close(UIPrefabs.PausePanel); });
			Bind("Button_保存", () => Boot.SaveToSlot(1));
			Bind("Button_读档", () => Boot.LoadGameFromSlot(1));
			Bind("Button_设置", () => UIManager.Instance?.Open<UIPanel>(UIPrefabs.SettingsPanel));
			Bind("Button_返回主菜单", AskBackToMenu);
			Bind("Button_退出游戏", () => Application.Quit());
		}

		/// <summary>返回主菜单：确认弹窗（防误触）——保存并返回 / 直接返回 / 取消。</summary>
		private void AskBackToMenu()
		{
			ConfirmModalController.Show(
					"返回主菜单",
					"返回主菜单将丢失未保存的进度，是否先保存？",
					"确认类弹窗：必须显式选择，点击空白不关闭",
					"保存并返回", "直接返回",
					onPrimary: () =>
					{
						Boot.SaveToSlot(1);
						OpenMainMenu();
					},
					onSecondary: OpenMainMenu);
		}

		private void OpenMainMenu()
		{
			UIManager.Instance?.Close(UIPrefabs.PausePanel);
			UIManager.Instance?.Open<UIPanel>(UIPrefabs.MainMenu);
		}
	}
}
