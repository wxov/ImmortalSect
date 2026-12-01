using ImmortalSect.Framework.Resource;
using ImmortalSect.Framework.UI;
using ImmortalSect.Game.Save;
using UnityEngine;
using UnityEngine.UI;

namespace ImmortalSect.Presentation.UI
{
	/// <summary>
	/// 选择存档：每次打开重建 3 个槽位卡片（标题/时间/概要 + 读取/删除），
	/// 读取 = 重建 GameState 并应用槽位存档（GameBoot.LoadGameFromSlot）。
	/// </summary>
	public sealed class SaveSelectPanelController : PanelControllerBase
	{
		protected override string PrefabPath => UIPrefabs.SaveSelectPanel;

		private const string CardPrefab = "UI/Cards/SaveSlotItem";

		protected override void BindButtons()
		{
			Bind("NewGameButton", () => UIManager.Instance?.Open<UIPanel>(UIPrefabs.NewGamePanel));
			Bind("LoadButton", () => LoadSlot(1));
		}

		protected override void OnPanelShow() => RefreshSlots();

		/// <summary>关闭（标题栏 X 等）时回主菜单；读档成功后新世界 Speed=1 不回。</summary>
		protected override void OnPanelClose()
		{
			if (Boot?.Game != null && Boot.Game.Time.Speed == 0)
				UIManager.Instance?.Open<UIPanel>(UIPrefabs.MainMenu);
		}

		private void RefreshSlots()
		{
			var window = UINode.Find<RectTransform>(Root, "Window");
			if (window == null || Boot == null)
				return;

			// 清掉旧卡片（预置的与动态的都以 SaveSlotItem 开头）
			for (int i = window.childCount - 1; i >= 0; i--)
			{
				var child = window.GetChild(i);
				if (child.name.StartsWith("SaveSlotItem"))
					UnityEngine.Object.Destroy(child.gameObject);
			}

			var prefab = ResourceManager.Instance != null
					? ResourceManager.Instance.LoadAsset<GameObject>(CardPrefab)
					: Resources.Load<GameObject>(CardPrefab);
			if (prefab == null)
			{
				Debug.LogWarning("[UI] 找不到存档卡片预制体：" + CardPrefab);
				return;
			}

			for (int slot = 1; slot <= SaveSlots.MaxSlots; slot++)
			{
				var info = SaveSlots.Read(Boot.SaveDirectory, slot);
				var card = (RectTransform)UnityEngine.Object.Instantiate(prefab, window).transform;
				// 与生成器 PlaceCard 一致：TopLeft 锚点 + (50, 116 + i*150)
				card.anchorMin = card.anchorMax = card.pivot = new Vector2(0f, 1f);
				card.anchoredPosition = new Vector2(50f, -(116f + (slot - 1) * 150f));
				card.sizeDelta = new Vector2(1000f, 140f);
				FillCard(card, info, slot);
			}
		}

		private void FillCard(RectTransform card, SaveSlotInfo info, int slot)
		{
			var title = UINode.Text(card, "Title");
			if (title != null)
				title.text = info.Exists ? info.Title : SaveSlotInfo.EmptyTitle;
			var date = UINode.Text(card, "Date");
			if (date != null)
				date.text = info.Exists ? info.Date : "—";
			var meta = UINode.Text(card, "Meta");
			if (meta != null)
				meta.text = info.Exists ? info.Meta : "开始一段新的仙门传奇";

			var load = UINode.Button(card, "LoadButton");
			if (load != null)
			{
				load.interactable = info.Exists;
				load.onClick.AddListener(() => LoadSlot(slot));
			}
			var del = UINode.Button(card, "DeleteButton");
			if (del != null)
			{
				del.interactable = info.Exists;
				del.onClick.AddListener(() => DeleteSlot(slot));
			}
		}

		private void LoadSlot(int slot)
		{
			if (Boot == null || !Boot.LoadGameFromSlot(slot))
				return;
			UIFlow.ShowGameHud();
			UIManager.Instance?.Close(UIPrefabs.SaveSelectPanel);
			UIManager.Instance?.Close(UIPrefabs.MainMenu);
		}

		private void DeleteSlot(int slot)
		{
			var path = SaveSlots.Path(Boot.SaveDirectory, slot);
			if (System.IO.File.Exists(path))
				System.IO.File.Delete(path);
			RefreshSlots();
		}
	}
}
