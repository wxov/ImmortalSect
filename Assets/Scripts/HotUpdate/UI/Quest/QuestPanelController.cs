using ImmortalSect.Framework.UI;
using ImmortalSect.Game;
using UnityEngine;

namespace ImmortalSect.Presentation.UI
{
	// ---------------- 任务面板 ----------------

	public sealed class QuestPanelController : PanelControllerBase
	{
		private int _lastCount = -1;

		protected override string PrefabPath => UIPrefabs.QuestPanel;

		protected override void BindButtons()
		{
			Bind("TrackButton", () => { });
			Bind("ClaimButton", () => { }); // 任务自动完成发奖，无需手动领取
			Bind("CloseFooter", () => UIManager.Instance?.Close(UIPrefabs.QuestPanel));
		}

		protected override void Refresh()
		{
			var g = Boot.Game;
			int count = g.Config.Quests.Count;
			if (count != _lastCount)
			{
				_lastCount = count;
				UIList.Rebuild(Root, "UI/Cards/QuestItem", count, 92f, FillCard);
			}
			SetText("Count", $"任务 {count} 项 · 引导步骤 {g.GuideStep}");
		}

		private void FillCard(GameObject card, int index)
		{
			var q = Boot.Game.Config.Quests[index];
			UIList.SetText(card, "Title", q.Desc);
			UIList.SetText(card, "Desc", q.Desc);
			UIList.SetText(card, "ProgressText", "0/" + q.TargetCount);
			UIList.SetText(card, "State", "进行中");
			UIList.SetText(card, "Reward/Label", "奖励 " + q.RewardLingShi + " 灵石");
			UIList.SetText(card, "Type/Label", Boot.Game.Config.Localization.GetEnum("taskType", q.Type, q.Type));
		}
	}
}
