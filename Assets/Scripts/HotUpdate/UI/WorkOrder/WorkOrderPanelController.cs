using ImmortalSect.Framework.UI;
using ImmortalSect.Game;
using UnityEngine;

namespace ImmortalSect.Presentation.UI
{
	// ---------------- 工作订单面板 ----------------

	public sealed class WorkOrderPanelController : PanelControllerBase
	{
		private int _lastDone = -1;

		protected override string PrefabPath => UIPrefabs.WorkOrderPanel;

		protected override void BindButtons()
		{
			Bind("CloseFooter", () => UIManager.Instance?.Close(UIPrefabs.WorkOrderPanel));
		}

		protected override void Refresh()
		{
			var g = Boot.Game;
			if (g.CompletedOrders != _lastDone)
			{
				_lastDone = g.CompletedOrders;
				var targets = g.CompletedOrderTargets;
				UIList.Rebuild(Root, "UI/Cards/WorkOrderItem", targets.Count, 80f, (card, i) =>
				{
					UIList.SetText(card, "Target", targets[i]);
					UIList.SetText(card, "Assignee", "已完成");
					UIList.SetText(card, "Percent", "100%");
					UIList.SetText(card, "Type/Label", "完成");
				});
			}
			SetText("FooterInfo", $"待处理 {g.PendingOrders} · 已完成 {g.CompletedOrders} · 通过「下达订单」按钮派单");
		}
	}
}
