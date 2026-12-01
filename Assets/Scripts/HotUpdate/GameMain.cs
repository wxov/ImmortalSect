using ImmortalSect.Framework;
using ImmortalSect.Framework.HotUpdate;
using ImmortalSect.Framework.UI;
using ImmortalSect.Presentation.UI;
using UnityEngine;

namespace ImmortalSect.HotUpdate
{
	/// <summary>
	/// 热更程序集入口（HybridCLR）：实现 AOT 契约 <see cref="IHotUpdateEntry"/>。
	/// 本程序集承载「适合热更」的逻辑：UI 控制器整层（新面板/UI 修复不发版）+ 后续活动/玩法补丁。
	/// UI 控制器全部为纯 C# 类，统一注册到 UIControllerHost（场景仅一个宿主组件，不逐个挂载脚本）。
	/// 编辑器工具 HybridCLRBuild 把本程序集编译为 DLL 部署到 StreamingAssets，
	/// 运行时由 HybridCLRLauncher 加载，HotUpdateHost 驱动装配与帧更新。
	/// </summary>
	public sealed class GameMain : IHotUpdateEntry
	{
		public string Version => "1.2.0";

		public void OnGameReady(GameBoot boot)
		{
			// 热更侧初始化挂接点（后续活动/玩法补丁在此接入）
			Debug.Log("[HotUpdate] 游戏就绪 · 热更版本 " + Version);
		}

		/// <summary>注册 UI 控制器（纯 C# 类 → UIControllerHost 统一驱动）。</summary>
		public void RegisterControllers(GameObject root)
		{
			var boot = root.GetComponent<GameBoot>();
			var host = root.GetComponent<UIControllerHost>();
			if (boot == null || host == null)
			{
				Debug.LogWarning("[HotUpdate] 缺少 GameBoot / UIControllerHost，跳过 UI 装配");
				return;
			}

			// 游戏常驻（纯 C# + ticker）
			var hud = new HudController(boot);
			hud.Init();
			host.RegisterTicker(hud.Tick);

			var tips = new TipsController(host);
			tips.Init();

			// 确认弹窗（静态 Show 入口）
			var confirm = new ConfirmModalController();
			ConfirmModalController.Instance = confirm;
			host.Register(confirm);

			// 常驻面板（预加载）
			host.Register(new MenuDrawerController());

			// 游戏内面板（懒加载）
			host.Register(new DisciplePanelController());
			host.Register(new BuildingPanelController());
			host.Register(new RecruitPanelController());
			host.Register(new WorkOrderPanelController());
			var buildPanel = new BuildPanelController();
			host.Register(buildPanel);
			host.Register(new QuestPanelController());
			host.Register(new WorldMapPanelController());
			host.Register(new HeroPanelController());
			host.Register(new WarehousePanelController());
			host.Register(new GuidePanelController());

			// 启动流程 / 系统
			host.Register(new MainMenuController());
			host.Register(new PausePanelController());
			host.Register(new SettingsPanelController());
			host.Register(new NewGamePanelController());
			host.Register(new SaveSelectPanelController());

			// B 键开关建造菜单（ticker）
			host.RegisterTicker(buildPanel.Tick);

			// 启动进入主菜单（UIFlow 隐藏游戏常驻 UI）
			UIManager.Instance?.Open<UIPanel>(UIPrefabs.MainMenu);
		}

		public void Tick(float deltaTime)
		{
			// 热更侧每帧逻辑（暂无）
		}
	}
}
