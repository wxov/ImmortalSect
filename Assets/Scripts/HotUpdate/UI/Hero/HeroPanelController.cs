using ImmortalSect.Framework.UI;
using ImmortalSect.Game;
using UnityEngine;

namespace ImmortalSect.Presentation.UI
{
	// ---------------- 主角面板 ----------------

	public sealed class HeroPanelController : PanelControllerBase
	{
		protected override string PrefabPath => UIPrefabs.HeroPanel;

		protected override void BindButtons()
		{
			Bind("CultivateButton", () => { });
			Bind("SeclusionButton", () => { });
			Bind("BreakthroughButton", () => { }); // 突破由 RealmSystem 自动处理
		}

		protected override void Refresh()
		{
			var g = Boot.Game;
			SetText("Name", "掌门 · " + (g.HeroCount > 0 ? "已入世" : "未创建"));
			SetText("Realm", "境界 · 战力 " + g.SectCombatPower);
			SetText("Value_Power", g.SectCombatPower.ToString());
			SetText("Value_Lifespan", "360 / 360 年");
			SetText("Value_Speed", "+20 / 日");
		}
	}
}
