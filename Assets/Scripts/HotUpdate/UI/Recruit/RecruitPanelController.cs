using ImmortalSect.Framework.UI;
using ImmortalSect.Game;
using UnityEngine;

namespace ImmortalSect.Presentation.UI
{
	// ---------------- 招收面板 ----------------

	public sealed class RecruitPanelController : PanelControllerBase
	{
		protected override string PrefabPath => UIPrefabs.RecruitPanel;

		protected override void BindButtons()
		{
			Bind("AcceptAllButton", () => Boot.Game.RecruitWave());
			Bind("DismissAllButton", () => { });
			Bind("CloseFooter", () => UIManager.Instance?.Close(UIPrefabs.RecruitPanel));
		}

		protected override void Refresh()
		{
			var g = Boot.Game;
			SetText("FooterInfo", g.CanRecruit
					? $"可招收 · 已招收 {g.DiscipleCount} 名弟子 · 宗门等级 {g.SectLevel}"
					: "需先建成大殿 + 山门才可招收");
		}
	}
}
