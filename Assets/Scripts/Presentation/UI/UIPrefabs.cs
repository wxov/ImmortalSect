namespace ImmortalSect.Presentation.UI
{
	/// <summary>
	/// UI 预制体路径（相对项目根）。负责打开界面的 Controller 用这里的常量加载，
	/// 避免字符串散落；生成器 `Assets/Editor/UI/UIPrefabBuilder.cs` 使用同一套路径。
	/// </summary>
	public static class UIPrefabs
	{
		public const string Root = "Assets/Addressables/UI";

		// 常驻 / 通用
		public const string UIRoot = Root + "/Common/UIRoot.prefab";
		public const string Hud = Root + "/InGame/HUD.prefab";
		public const string MenuDrawer = Root + "/Common/MenuDrawer.prefab";
		public const string ConfirmModal = Root + "/Common/ConfirmModal.prefab";
		public const string TipsContainer = Root + "/Common/TipsContainer.prefab";
		public const string TipsItem = Root + "/Common/TipsItem.prefab";
		public const string Loading = Root + "/Common/Loading.prefab";

		// 游戏内面板
		public const string DisciplePanel = Root + "/InGame/DisciplePanel.prefab";
		public const string HeroPanel = Root + "/InGame/HeroPanel.prefab";
		public const string WarehousePanel = Root + "/InGame/WarehousePanel.prefab";
		public const string QuestPanel = Root + "/InGame/QuestPanel.prefab";
		public const string BuildingPanel = Root + "/InGame/BuildingPanel.prefab";
		public const string RecruitPanel = Root + "/InGame/RecruitPanel.prefab";
		public const string GuidePanel = Root + "/InGame/GuidePanel.prefab";
		public const string WorkOrderPanel = Root + "/InGame/WorkOrderPanel.prefab";
		public const string WorldMapPanel = Root + "/InGame/WorldMapPanel.prefab";
		public const string BuildPanel = Root + "/InGame/BuildPanel.prefab";

		// 列表卡片（嵌套进面板）
		public const string DiscipleCard = Root + "/Cards/DiscipleCard.prefab";
		public const string QuestItem = Root + "/Cards/QuestItem.prefab";
		public const string ResourceSlot = Root + "/Cards/ResourceSlot.prefab";
		public const string WorkOrderItem = Root + "/Cards/WorkOrderItem.prefab";
		public const string SaveSlotItem = Root + "/Cards/SaveSlotItem.prefab";

		// 启动流程 / 系统
		public const string MainMenu = Root + "/MainMenu/MainMenu.prefab";
		public const string NewGamePanel = Root + "/MainMenu/NewGamePanel.prefab";
		public const string SaveSelectPanel = Root + "/MainMenu/SaveSelectPanel.prefab";
		public const string SettingsPanel = Root + "/System/SettingsPanel.prefab";
		public const string PausePanel = Root + "/System/PausePanel.prefab";

		/// <summary>生成/校验/预览清单（顺序即截图顺序）。</summary>
		public static readonly string[] All =
		{
						UIRoot, Hud, MenuDrawer, ConfirmModal, TipsItem, TipsContainer,
						DisciplePanel, HeroPanel, WarehousePanel, QuestPanel, BuildingPanel,
						RecruitPanel, GuidePanel, WorkOrderPanel, WorldMapPanel, BuildPanel,
						DiscipleCard, QuestItem, ResourceSlot, WorkOrderItem, SaveSlotItem,
						MainMenu, NewGamePanel, SaveSelectPanel, SettingsPanel, PausePanel,
				};
	}
}
