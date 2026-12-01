using System.Collections;
using ImmortalSect.Core.Events;
using ImmortalSect.Framework;
using ImmortalSect.Framework.Resource;
using ImmortalSect.Framework.UI;
using ImmortalSect.Game.Events;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ImmortalSect.Presentation.UI
{
	/// <summary>Tips 广播通知（纯 C#）：订阅游戏事件，在右上角堆叠提示条（自动淡出）；协程经 UIControllerHost。</summary>
	public sealed class TipsController
	{
		private readonly UIControllerHost _host;
		private Transform _container;
		private GameObject _tipPrefab;

		public TipsController(UIControllerHost host)
		{
			_host = host;
		}

		/// <summary>启动装配：打开常驻提示容器 + 加载条目预制体 + 订阅事件（GameMain 调用）。</summary>
		public void Init()
		{
			var panel = UIManager.Instance != null ? UIManager.Instance.Open<UIPanel>(UIPrefabs.TipsContainer) : null;
			if (panel != null)
				panel.Configure(UIPanel.PanelKind.Hud, false); // 常驻提示容器：不进返回键关闭、层级垫底
			_container = panel != null ? panel.transform : null;
			_tipPrefab = ResourceManager.Instance != null
					? ResourceManager.Instance.LoadAsset<GameObject>("UI/Common/TipsItem")
					: Resources.Load<GameObject>("UI/Common/TipsItem");

			EventBus.Subscribe<ProductionCompletedEvent>(OnProduction);
			EventBus.Subscribe<BreakthroughEvent>(OnBreakthrough);
			EventBus.Subscribe<BuildingBuiltEvent>(OnBuilding);
			EventBus.Subscribe<DiscipleRecruitedEvent>(OnRecruit);
			EventBus.Subscribe<QuestCompletedEvent>(OnQuest);
		}

		private void OnProduction(ProductionCompletedEvent evt)
				=> ShowTip("生产完成：" + evt.ResourceKey + " +" + evt.Amount, new Color(0.3f, 0.8f, 0.3f));

		private void OnBreakthrough(BreakthroughEvent evt)
				=> ShowTip("弟子 #" + evt.DiscipleId + " 突破至境界" + evt.RealmId + "-" + evt.Layer, new Color(0.6f, 0.3f, 1f));

		private void OnBuilding(BuildingBuiltEvent evt)
				=> ShowTip("建造完成：" + evt.BuildingKey, new Color(1f, 0.8f, 0.2f));

		private void OnRecruit(DiscipleRecruitedEvent evt)
				=> ShowTip("招收弟子 #" + evt.DiscipleId, new Color(0.3f, 0.5f, 1f));

		private void OnQuest(QuestCompletedEvent evt)
				=> ShowTip("任务完成：+ " + evt.RewardLingShi + " 灵石", new Color(1f, 0.8f, 0.2f));

		private void ShowTip(string message, Color color)
		{
			if (_container == null || _tipPrefab == null)
				return;
			var tip = Object.Instantiate(_tipPrefab, _container, false);
			var msg = UINode.Find<TMP_Text>(tip.transform, "Message");
			if (msg != null)
				msg.text = message;
			var dot = UINode.Find<Image>(tip.transform, "Dot");
			if (dot != null)
				dot.color = color;
			_host.RunCoroutine(AutoRemove(tip, 3f));
		}

		private IEnumerator AutoRemove(GameObject tip, float delay)
		{
			yield return new WaitForSeconds(delay);
			if (tip != null)
				Object.Destroy(tip);
		}
	}
}
