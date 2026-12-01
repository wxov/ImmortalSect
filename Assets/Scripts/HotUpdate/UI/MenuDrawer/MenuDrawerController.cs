using ImmortalSect.Framework.UI;

namespace ImmortalSect.Presentation.UI
{
	// ---------------- 左侧导航抽屉 ----------------

	public sealed class MenuDrawerController : PanelControllerBase
	{
		protected override string PrefabPath => UIPrefabs.MenuDrawer;

		/// <summary>常驻面板：启动预加载（Tab 即时打开）。</summary>
		protected override bool Resident => true;

		protected override void BindButtons()
		{
			Bind("Nav_世界地图", () => UIManager.Instance?.Open<UIPanel>(UIPrefabs.WorldMapPanel));
			Bind("Nav_主角", () => UIManager.Instance?.Open<UIPanel>(UIPrefabs.HeroPanel));
			Bind("Nav_弟子", () => UIManager.Instance?.Open<UIPanel>(UIPrefabs.DisciplePanel));
			Bind("Nav_任务", () => UIManager.Instance?.Open<UIPanel>(UIPrefabs.QuestPanel));
			Bind("Nav_仓库", () => UIManager.Instance?.Open<UIPanel>(UIPrefabs.WarehousePanel));
			Bind("Nav_工作订单", () => UIManager.Instance?.Open<UIPanel>(UIPrefabs.WorkOrderPanel));
			Bind("Nav_设置", () => UIManager.Instance?.Open<UIPanel>(UIPrefabs.SettingsPanel));
		}
	}
}
