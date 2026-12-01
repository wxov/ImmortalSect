using ImmortalSect.Framework.UI;
using ImmortalSect.Game;
using UnityEngine;

namespace ImmortalSect.Presentation.UI
{
	// ---------------- 新手引导面板 ----------------

	public sealed class GuidePanelController : PanelControllerBase
	{
		protected override string PrefabPath => UIPrefabs.GuidePanel;

		protected override void BindButtons()
		{
			Bind("NextButton", () => { }); // 引导由事件自动推进
																		 // CloseButton 由 UIPanel 自动绑定「跳过引导」
		}

		protected override void Refresh()
		{
			var g = Boot.Game;
			SetText("Step", g.GuideStep + " / 6");
			SetText("Title", "引导步骤 " + g.GuideStep);
		}
	}
}
