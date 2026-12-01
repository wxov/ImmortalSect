using ImmortalSect.Framework.UI;
using ImmortalSect.Game;
using UnityEngine;

namespace ImmortalSect.Presentation.UI
{
	// ---------------- 弟子面板 ----------------

	public sealed class DisciplePanelController : PanelControllerBase
	{
		private int _lastCount = -1;

		protected override string PrefabPath => UIPrefabs.DisciplePanel;

		protected override void BindButtons()
		{
			Bind("AssignButton", AutoAssign);
			Bind("TrainButton", () => { });
			Bind("DismissButton", () => { });
			Bind("CloseFooter", () => UIManager.Instance?.Close(UIPrefabs.DisciplePanel));
		}

		protected override void Refresh()
		{
			var g = Boot.Game;
			int count = g.DiscipleCount;
			if (count != _lastCount)
			{
				_lastCount = count;
				UIList.Rebuild(Root, "UI/Cards/DiscipleCard", count, 96f, FillCard);
			}
			SetText("FooterInfo", $"共 {count} 名弟子 · 宗门战力 {g.SectCombatPower}");
		}

		private void FillCard(GameObject card, int index)
		{
			var g = Boot.Game;
			int e = g.GetDisciple(index);
			UIList.SetText(card, "Name", "弟子 #" + e);
			UIList.SetText(card, "Realm", "练气 · 一层");
			UIList.SetText(card, "Lifespan", "寿元 360/360");
			UIList.SetText(card, "Avatar/Glyph", "弟");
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
