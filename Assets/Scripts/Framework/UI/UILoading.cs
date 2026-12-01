using ImmortalSect.Framework.Resource;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ImmortalSect.Framework.UI
{
	/// <summary>
	/// Loading 遮罩：引用计数显示/隐藏（支持并发异步加载）。
	/// 优先加载 Loading 预制体（Addressables key "UI/Common/Loading"，缺失回退 Resources）；缺失时自动构建简易遮罩（半透明 + 「加载中…」）。
	/// </summary>
	public sealed class UILoading : MonoBehaviour
	{
		private static UILoading _instance;
		private static int _refCount;

		private static UILoading Instance
		{
			get
			{
				if (_instance == null && UIManager.Instance != null)
				{
					var prefab = ResourceManager.Instance != null
							? ResourceManager.Instance.LoadAsset<GameObject>("UI/Common/Loading")
							: Resources.Load<GameObject>("UI/Common/Loading");
					var go = prefab != null
							? Instantiate(prefab, UIManager.Instance.Canvas.transform, false)
							: BuildFallback();
					_instance = go.GetComponent<UILoading>() ?? go.AddComponent<UILoading>();
				}
				return _instance;
			}
		}

		public static bool IsVisible => _instance != null && _instance.gameObject.activeSelf;

		public static void Show()
		{
			_refCount++;
			var instance = Instance;
			if (instance == null)
				return;
			instance.gameObject.SetActive(true);
			instance.transform.SetAsLastSibling();
		}

		public static void Hide()
		{
			_refCount = Mathf.Max(0, _refCount - 1);
			if (_refCount == 0 && _instance != null)
				_instance.gameObject.SetActive(false);
		}

		/// <summary>构建兜底 Loading 遮罩（无预制体时）。</summary>
		private static GameObject BuildFallback()
		{
			var canvas = UIManager.Instance.Canvas;
			var go = new GameObject("Loading");
			go.transform.SetParent(canvas.transform, false);

			var rt = go.AddComponent<RectTransform>();
			rt.anchorMin = Vector2.zero;
			rt.anchorMax = Vector2.one;
			rt.offsetMin = Vector2.zero;
			rt.offsetMax = Vector2.zero;

			var dim = go.AddComponent<Image>();
			dim.color = new Color(0f, 0f, 0f, 0.55f);
			dim.raycastTarget = true; // 加载期间挡住点击

			var labelGo = new GameObject("Text");
			labelGo.transform.SetParent(go.transform, false);
			var lrt = labelGo.AddComponent<RectTransform>();
			lrt.anchorMin = lrt.anchorMax = new Vector2(0.5f, 0.5f);
			lrt.sizeDelta = new Vector2(500f, 90f);

			var tmp = labelGo.AddComponent<TextMeshProUGUI>();
			tmp.text = "加载中…";
			tmp.alignment = TextAlignmentOptions.Center;
			tmp.fontSize = 36f;
			tmp.color = Color.white;

			UIFonts.ApplyTo(go);
			return go;
		}
	}
}
