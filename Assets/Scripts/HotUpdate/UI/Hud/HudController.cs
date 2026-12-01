using ImmortalSect.Framework;
using ImmortalSect.Framework.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ImmortalSect.Presentation.UI
{
	/// <summary>HUD 控制器（纯 C#）：装配 ViewModel + 视图，加载 HUD.prefab，绑定调速与快捷入口；帧逻辑经 UIControllerHost ticker。</summary>
	public sealed class HudController
	{
		private readonly GameBoot _boot;
		private readonly HudViewModel _viewModel = new HudViewModel();

		public HudController(GameBoot boot)
		{
			_boot = boot;
		}

		/// <summary>启动装配：打开 HUD、绑定视图与按钮（GameMain 调用）。</summary>
		public void Init()
		{
			var panel = UIManager.Instance != null ? UIManager.Instance.Open<UIPanel>(UIPrefabs.Hud) : null;
			if (panel == null)
				return;
			var view = panel.GetComponentInChildren<HudView>(true) ?? panel.gameObject.AddComponent<HudView>();
			view.Bind(_viewModel);
			BindButtons(panel.transform);
		}

		/// <summary>每帧：同步 ViewModel + Tab 抽屉开关（UIControllerHost ticker 驱动）。</summary>
		public void Tick(float dt)
		{
			// 数据驱动：轮询游戏状态 → ViewModel → 视图（仅变化项触发刷新）
			if (_boot?.Game != null)
				_viewModel.SyncFrom(_boot.Game);

			// Tab 打开/关闭左侧导航抽屉（仅在游戏内：HUD 可见时）
			if (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame
					&& UIManager.Instance?.IsOpen(UIPrefabs.Hud) == true)
				UIManager.Instance?.Open<UIPanel>(UIPrefabs.MenuDrawer);
		}

		private void BindButtons(Transform root)
		{
			BindSpeed(root, "Speed1x", 1);
			BindSpeed(root, "Speed2x", 2);
			BindSpeed(root, "Speed4x", 4);
			BindSpeed(root, "PauseButton", 0);
			BindQuick(root, "QuickDisciple", UIPrefabs.DisciplePanel);
			BindQuick(root, "QuickQuest", UIPrefabs.QuestPanel);
			BindQuick(root, "QuickWarehouse", UIPrefabs.WarehousePanel);
			BindQuick(root, "QuickHero", UIPrefabs.HeroPanel);
		}

		private void BindSpeed(Transform root, string node, int speed)
		{
			var btn = UINode.Find<Button>(root, node);
			if (btn != null)
				btn.onClick.AddListener(() =>
				{
					if (_boot?.Game != null)
						_boot.Game.Time.Speed = speed;
					if (speed == 0)
						UIManager.Instance?.Open<UIPanel>(UIPrefabs.PausePanel); // 暂停按钮同时打开暂停菜单
				});
		}

		private void BindQuick(Transform root, string node, string prefab)
		{
			var btn = UINode.Find<Button>(root, node);
			if (btn != null)
				btn.onClick.AddListener(() => UIManager.Instance?.Open<UIPanel>(prefab));
		}
	}
}
