using ImmortalSect.Framework.UI;
using ImmortalSect.Game;
using UnityEngine;

namespace ImmortalSect.Presentation.UI
{
	// ---------------- 仓库面板 ----------------

	public sealed class WarehousePanelController : PanelControllerBase
	{
		private static readonly string[] Res =
		{
						GameConfig.ResourceLingShi,
						GameConfig.ResourceLingZhi,
						"caoYao",
						"danYao",
						GameConfig.ResourceLingShou,
				};
		private string _lastSig;

		protected override string PrefabPath => UIPrefabs.WarehousePanel;

		protected override void BindButtons()
		{
			Bind("UseButton", () => { });
			Bind("TradeButton", () => { });
		}

		protected override void Refresh()
		{
			var g = Boot.Game;
			string sig = g.LingShi + "," + g.LingZhi + "," + g.GetResource("caoYao") + "," + g.GetResource("danYao") + "," + g.GetResource(GameConfig.ResourceLingShou);
			if (sig != _lastSig)
			{
				_lastSig = sig;
				UIList.Rebuild(Root, "UI/Cards/ResourceSlot", Res.Length, 120f, FillCard);
			}
			SetText("Capacity", "灵石 " + g.LingShi + " · 灵植 " + g.LingZhi + " · 声望 " + g.Reputation);
			SetText("Count", "库存 灵石 " + g.LingShi);
		}

		private string ResourceName(string key)
				=> Boot.Game.Config.Resources.TryGetValue(key, out var info) ? info.Name : key;

		private void FillCard(GameObject card, int index)
		{
			string key = Res[index];
			string name = ResourceName(key);
			UIList.SetText(card, "Name", name);
			UIList.SetText(card, "Count", Boot.Game.GetResource(key).ToString());
			UIList.SetText(card, "Icon/Glyph", name.Length > 0 ? name.Substring(0, 1) : "");
		}
	}
}
