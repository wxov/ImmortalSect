using ImmortalSect.Framework.UI;
using ImmortalSect.Game;
using UnityEngine;

namespace ImmortalSect.Presentation.UI
{
	// ---------------- 建筑面板 ----------------

	public sealed class BuildingPanelController : PanelControllerBase
	{
		protected override string PrefabPath => UIPrefabs.BuildingPanel;

		protected override void BindButtons()
		{
			Bind("UpgradeButton", () => { if (Boot.Game.HasBuildingBuilt(GameConfig.BuildingLingTian)) Boot.Game.Upgrade(GameConfig.BuildingLingTian); });
			Bind("AssignButton", AutoAssign);
			Bind("DetailButton", () => { });
			Bind("CloseFooter", () => UIManager.Instance?.Close(UIPrefabs.BuildingPanel));
		}

		protected override void Refresh()
		{
			var g = Boot.Game;
			int lv = g.GetBuildingLevel(GameConfig.BuildingLingTian);
			SetText("Label", "Lv." + lv);                       // LevelTag/Label
			SetText("State", lv >= 1 ? "正常" : "未建造");       // StatusPanel/State
			SetText("Output", lv >= 1 ? "产能：灵植 +1/天" : "未建造（点「建造灵田」）");
			SetText("Capacity", "分派容量：" + lv + " / " + (lv + 1));
		}

		private void AutoAssign()
		{
			var g = Boot.Game;
			if (!g.HasBuildingBuilt(GameConfig.BuildingLingTian))
				g.Build(GameConfig.BuildingLingTian);
			for (int i = 0; i < g.DiscipleCount; i++)
			{
				int d = g.GetDisciple(i);
				g.AssignProfession(d, GameConfig.ProfessionPlant);
				g.StartProduction(d, GameConfig.RecipeLingZhi);
			}
		}
	}
}
