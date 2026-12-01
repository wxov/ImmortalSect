using System;
using System.Collections.Generic;
using ImmortalSect.Framework.Resource;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ImmortalSect.Framework.UI
{
	/// <summary>滚动列表重建助手：清空旧卡片并按数据量实例化，回调填充（供各面板 Refresh 使用）。</summary>
	public static class UIList
	{
		/// <summary>清空并重建列表；返回新建卡片根。</summary>
		public static List<GameObject> Rebuild(Component panelRoot, string cardResource, int count, float cardHeight, Action<GameObject, int> fill)
		{
			var result = new List<GameObject>();
			var content = UINode.Find<RectTransform>(panelRoot, "Content");
			if (content == null)
				return result;

			for (int i = content.childCount - 1; i >= 0; i--)
				UnityEngine.Object.Destroy(content.GetChild(i).gameObject);

			for (int i = 0; i < count; i++)
			{
				var prefab = ResourceManager.Instance != null
						? ResourceManager.Instance.LoadAsset<GameObject>(cardResource)
						: Resources.Load<GameObject>(cardResource);
				if (prefab == null)
					break;
				var go = UnityEngine.Object.Instantiate(prefab, content, false);
				var le = go.GetComponent<LayoutElement>();
				if (le == null)
					le = go.AddComponent<LayoutElement>();
				le.preferredHeight = cardHeight;
				le.flexibleWidth = 1f;
				result.Add(go);
				fill?.Invoke(go, i);
			}
			return result;
		}

		public static void SetText(GameObject card, string nodeName, string value)
		{
			var t = UINode.Find<TMP_Text>(card.transform, nodeName);
			if (t != null)
				t.text = value;
		}
	}
}
