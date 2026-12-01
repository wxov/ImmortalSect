using ImmortalSect.Framework.UI;
using ImmortalSect.Game;
using UnityEngine;

namespace ImmortalSect.Presentation.UI
{
	// ---------------- 世界地图面板（节点探索） ----------------

	public sealed class WorldMapPanelController : PanelControllerBase
	{
		private string _selected = "city";

		protected override string PrefabPath => UIPrefabs.WorldMapPanel;

		protected override void BindButtons()
		{
			Bind("NodeSect", () => Select("sect"));
			Bind("NodeCity", () => Select("city"));
			Bind("NodeMarket", () => Select("market"));
			Bind("NodeSecret", () => Select("secret_01"));
			Bind("NodeBlessed", () => Select("blessed_01"));
			Bind("NodeDemon", () => Select("magic_frontier"));
			Bind("ExploreButton", () => { Boot.Game.ExploreNode(_selected); });
			Bind("MarchButton", () => { Boot.Game.ExploreNode(_selected); });
			Bind("CloseFooter", () => UIManager.Instance?.Close(UIPrefabs.WorldMapPanel));
		}

		protected override void Refresh()
		{
			var g = Boot.Game;
			int explored = 0;
			foreach (var kv in g.Config.WorldNodes)
				if (g.Map.IsExplored(kv.Key)) explored++;
			SetText("Name", g.Config.WorldNodes.TryGetValue(_selected, out var n)
					? g.Config.Localization.GetEnum("worldMapType", n.Type, n.Type)
					: _selected);
			SetText("Desc", $"已探索 {explored}/{g.Config.WorldNodes.Count} 节点 · 点击节点选中后点「探索」");
		}

		private void Select(string key) => _selected = key;
	}
}
