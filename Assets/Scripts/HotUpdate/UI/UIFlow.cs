using ImmortalSect.Framework.UI;

namespace ImmortalSect.Presentation.UI
{
	/// <summary>
	/// UI 场景流：主菜单流程与游戏流程的常驻 UI 切换。
	/// 主菜单流：隐藏游戏常驻 UI（HUD/飘字容器/导航抽屉）并关闭所有游戏内面板；
	/// 进入游戏：显示 HUD + 飘字容器（导航抽屉按 Tab 打开）。
	/// </summary>
	public static class UIFlow
	{
		/// <summary>进入主菜单流：隐藏游戏常驻 UI，关闭全部游戏内面板（主菜单自身除外）。</summary>
		public static void ShowMainMenuOnly()
		{
			var ui = UIManager.Instance;
			if (ui == null)
				return;

			ui.Close(UIPrefabs.Hud);
			ui.Close(UIPrefabs.TipsContainer);
			ui.Close(UIPrefabs.MenuDrawer);
			foreach (var path in UIPrefabs.All)
			{
				if (path == UIPrefabs.MainMenu)
					continue; // 主菜单自身保留
				ui.Close(path); // 卡片等子预制体不在栈中，关闭为空操作
			}
		}

		/// <summary>进入游戏：显示游戏常驻 UI（HUD + 飘字容器）。</summary>
		public static void ShowGameHud()
		{
			var ui = UIManager.Instance;
			if (ui == null)
				return;
			ui.Open<UIPanel>(UIPrefabs.Hud);
			ui.Open<UIPanel>(UIPrefabs.TipsContainer);
		}
	}
}
