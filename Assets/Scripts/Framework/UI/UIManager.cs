using System;
using System.Collections;
using System.Collections.Generic;
using ImmortalSect.Core.Events;
using ImmortalSect.Framework;
using ImmortalSect.Framework.Input;
using ImmortalSect.Framework.Resource;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace ImmortalSect.Framework.UI
{
	/// <summary>
	/// UI 管理器（窗口栈）：
	/// - 栈管理：打开/关闭/层级排序/互斥；返回键（PC Esc / Android 返回键）关闭栈顶可关闭窗口。
	/// - 生命周期：向面板实例广播 IUIPanelLifecycle（OnOpen→OnShow / OnHide→OnClose），并发布 UIOpened/UIClosed 事件。
	/// - 资源：同步 Open（小预制体）+ OpenAsync（异步加载 + Loading 遮罩）。
	/// - 数据驱动：多语言/主题见 UILocale / UITheme，MVVM 见 UIViewModel / UIView。
	/// </summary>
	public sealed class UIManager : MonoBehaviour
	{
		public static UIManager Instance { get; private set; }

		private sealed class WindowEntry
		{
			public string Path;
			public UIPanel Panel;
			public int Layer;
			public int Order; // 打开次序（同层排序用）
		}

		private Canvas _canvas;
		private readonly Dictionary<string, UIPanel> _panels = new Dictionary<string, UIPanel>(); // 路径 → 实例（含缓存/打开）
		private readonly List<WindowEntry> _stack = new List<WindowEntry>();
		private int _orderCounter;

		private void Awake()
		{
			if (Instance != null && Instance != this)
			{
				Destroy(gameObject);
				return;
			}
			Instance = this;
			DontDestroyOnLoad(gameObject);
			EnsureCanvas();

			// 注入多语言配置（GameBoot 先于本组件 Awake 装配完成）
			var boot = GetComponent<GameBoot>();
			if (boot?.Game != null)
				UILocale.SetConfig(boot.Game.Config.Localization);
		}

		public Canvas Canvas => _canvas;

		private void Update()
		{
			// 返回键：InputManager 统一（PC Esc / 手柄 B / Android 返回键）→ 关闭栈顶可关闭窗口
			if (InputManager.EscPressed)
				CloseTop();
		}

		// ---------------- 打开 ----------------

		/// <summary>同步打开（或激活缓存实例），返回面板上的组件。</summary>
		public T Open<T>(string prefabPath) where T : Component
		{
			var panel = EnsurePanel(prefabPath, out bool firstOpen);
			if (panel == null)
				return null;
			Activate(panel, prefabPath, firstOpen);
			return panel.GetComponentInChildren<T>(true) ?? panel.GetComponent<T>();
		}

		/// <summary>打开已加载的面板实例（UIPanel.Open 的入口）。</summary>
		public void OpenPanel(UIPanel panel)
		{
			if (panel == null || string.IsNullOrEmpty(panel.Path))
				return;
			Activate(panel, panel.Path, false);
		}

		/// <summary>异步打开：Resources.LoadAsync + Loading 遮罩；完成回调返回组件。</summary>
		public void OpenAsync<T>(string prefabPath, Action<T> onLoaded, bool showLoading = true) where T : Component
		{
			StartCoroutine(OpenAsyncRoutine(prefabPath, onLoaded, showLoading));
		}

		private IEnumerator OpenAsyncRoutine<T>(string prefabPath, Action<T> onLoaded, bool showLoading) where T : Component
		{
			// 已有缓存实例：直接激活
			if (_panels.TryGetValue(prefabPath, out var cached) && cached != null)
			{
				Activate(cached, prefabPath, false);
				onLoaded?.Invoke(cached.GetComponentInChildren<T>(true) ?? cached.GetComponent<T>());
				yield break;
			}

			if (showLoading)
				UILoading.Show();
			GameObject asset = null;
			yield return LoadPrefabAsync(ToResourcePath(prefabPath), go => asset = go);
			if (showLoading)
				UILoading.Hide();

			if (asset == null)
			{
				Debug.LogError("[UI] 找不到预制体（Addressables/Resources 均未命中）: " + prefabPath);
				onLoaded?.Invoke(null);
				yield break;
			}

			var instance = Instantiate(asset, _canvas.transform, false);
			var panel = instance.GetComponent<UIPanel>() ?? instance.AddComponent<UIPanel>();
			_panels[prefabPath] = panel;
			Activate(panel, prefabPath, true);
			onLoaded?.Invoke(panel.GetComponentInChildren<T>(true) ?? panel.GetComponent<T>());
		}

		private UIPanel EnsurePanel(string prefabPath, out bool firstOpen)
		{
			firstOpen = false;
			if (_panels.TryGetValue(prefabPath, out var existing) && existing != null)
				return existing;

			var prefab = LoadPrefab(ToResourcePath(prefabPath));
			if (prefab == null)
			{
				Debug.LogError("[UI] 找不到预制体（请确认已标记 Addressable，路径 Assets/Addressables/UI）: " + prefabPath);
				return null;
			}

			var instance = Instantiate(prefab, _canvas.transform, false);
			var panel = instance.GetComponent<UIPanel>() ?? instance.AddComponent<UIPanel>();
			_panels[prefabPath] = panel;
			firstOpen = true;
			return panel;
		}

		/// <summary>预制体同步加载：Addressables 优先（address 与 Resources 路径同 key），回退 Resources。</summary>
		private static GameObject LoadPrefab(string resourcePath)
		{
			if (ResourceManager.Instance != null)
				return ResourceManager.Instance.LoadAsset<GameObject>(resourcePath);
			return Resources.Load<GameObject>(resourcePath);
		}

		private static IEnumerator LoadPrefabAsync(string resourcePath, Action<GameObject> onLoaded)
		{
			if (ResourceManager.Instance != null)
			{
				bool done = false;
				GameObject result = null;
				ResourceManager.Instance.LoadAssetAsync<GameObject>(resourcePath, go =>
				{
					result = go;
					done = true;
				});
				while (!done)
					yield return null;
				onLoaded?.Invoke(result);
				yield break;
			}
			var request = Resources.LoadAsync<GameObject>(resourcePath);
			while (!request.isDone)
				yield return null;
			onLoaded?.Invoke(request.asset as GameObject);
		}

		private void Activate(UIPanel panel, string path, bool firstOpen)
		{
			panel.Path = path;

			var entry = FindEntry(panel);
			if (entry == null)
			{
				entry = new WindowEntry { Path = path, Panel = panel, Layer = panel.Layer, Order = ++_orderCounter };
				_stack.Add(entry);
			}
			else
			{
				entry.Layer = panel.Layer;
				entry.Order = ++_orderCounter; // 重新打开 → 同层中置顶
			}

			// 互斥：打开时关闭其它窗口（HUD 常驻除外）
			if (panel.Exclusive)
			{
				for (int i = _stack.Count - 1; i >= 0; i--)
				{
					var other = _stack[i];
					if (other.Panel == null || other.Panel == panel)
						continue;
					if (other.Panel.Kind == UIPanel.PanelKind.Hud)
						continue;
					Close(other.Path);
				}
			}

			panel.gameObject.SetActive(true);
			ApplyStackOrder();

			Broadcast(entry, firstOpen);
			EventBus.Publish(new UIOpenedEvent { Path = path, FirstOpen = firstOpen });
		}

		// ---------------- 关闭 ----------------

		public void Close(string prefabPath)
		{
			var entry = FindEntryByPath(prefabPath);
			if (entry == null)
				return;
			CloseEntry(entry);
		}

		public void ClosePanel(UIPanel panel)
		{
			if (panel == null)
				return;
			CloseEntry(FindEntry(panel));
		}

		/// <summary>关闭栈顶可关闭窗口（返回键处理用）；无可关闭窗口返回 false。</summary>
		public bool CloseTop()
		{
			for (int i = _stack.Count - 1; i >= 0; i--)
			{
				var panel = _stack[i].Panel;
				if (panel == null)
					continue;
				if (panel.Kind == UIPanel.PanelKind.Hud || panel.Kind == UIPanel.PanelKind.Screen)
					continue; // HUD 常驻；全屏界面由显式按钮退出
				Close(_stack[i].Path);
				return true;
			}
			return false;
		}

		private void CloseEntry(WindowEntry entry)
		{
			if (entry == null)
				return;
			var panel = entry.Panel;
			_stack.Remove(entry);
			if (panel == null)
				return;

			BroadcastClose(entry);
			panel.gameObject.SetActive(false);
			EventBus.Publish(new UIClosedEvent { Path = entry.Path });

			if (panel.CachePolicy == UICachePolicy.DestroyOnClose)
			{
				_panels.Remove(entry.Path);
				Destroy(panel.gameObject);
			}
		}

		public bool IsOpen(string prefabPath) => FindEntryByPath(prefabPath) != null;

		/// <summary>取已缓存的面板实例（不激活、不触发事件；未加载返回 null）。</summary>
		public UIPanel GetPanel(string prefabPath)
				=> _panels.TryGetValue(prefabPath, out var panel) ? panel : null;

		/// <summary>当前打开的窗口路径（栈顺序）。</summary>
		public IReadOnlyList<string> OpenStack
		{
			get
			{
				var list = new List<string>(_stack.Count);
				foreach (var e in _stack)
					list.Add(e.Path);
				return list;
			}
		}

		// ---------------- 层级 / 生命周期 ----------------

		/// <summary>按 Layer（再按打开次序）重排画布 sibling，保证显示顺序。</summary>
		private void ApplyStackOrder()
		{
			_stack.Sort((a, b) =>
			{
				int c = a.Layer.CompareTo(b.Layer);
				return c != 0 ? c : a.Order.CompareTo(b.Order);
			});
			foreach (var e in _stack)
				if (e.Panel != null)
					e.Panel.transform.SetAsLastSibling();
		}

		private static void Broadcast(WindowEntry entry, bool firstOpen)
		{
			foreach (var lc in entry.Panel.GetComponentsInChildren<IUIPanelLifecycle>(true))
			{
				if (firstOpen)
					lc.OnPanelOpen();
				lc.OnPanelShow();
			}
		}

		private static void BroadcastClose(WindowEntry entry)
		{
			foreach (var lc in entry.Panel.GetComponentsInChildren<IUIPanelLifecycle>(true))
			{
				lc.OnPanelHide();
				lc.OnPanelClose();
			}
		}

		private WindowEntry FindEntry(UIPanel panel)
		{
			for (int i = 0; i < _stack.Count; i++)
				if (_stack[i].Panel == panel)
					return _stack[i];
			return null;
		}

		private WindowEntry FindEntryByPath(string path)
		{
			for (int i = 0; i < _stack.Count; i++)
				if (_stack[i].Path == path)
					return _stack[i];
			return null;
		}

		// ---------------- 画布 ----------------

		private void EnsureCanvas()
		{
			_canvas = FindFirstObjectByType<Canvas>();
			if (_canvas == null)
			{
				var rootPrefab = LoadPrefab("UI/Common/UIRoot");
				if (rootPrefab != null)
					_canvas = Instantiate(rootPrefab).GetComponentInChildren<Canvas>();
			}
			if (_canvas == null)
			{
				var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
				go.transform.SetParent(transform, false);
				_canvas = go.GetComponent<Canvas>();
				_canvas.renderMode = RenderMode.ScreenSpaceOverlay;
				var scaler = go.GetComponent<CanvasScaler>();
				scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
				scaler.referenceResolution = new Vector2(1920f, 1080f);
			}

			// 输入兜底：场景/兜底 Canvas 可能缺 GraphicRaycaster 或 EventSystem（UI 会显示但点不动）
			EnsureGraphicRaycaster();
			EnsureEventSystem();
		}

		/// <summary>画布必须有 GraphicRaycaster 才能接收点击。</summary>
		private void EnsureGraphicRaycaster()
		{
			if (_canvas != null && _canvas.GetComponent<GraphicRaycaster>() == null)
				_canvas.gameObject.AddComponent<GraphicRaycaster>();
		}

		/// <summary>
		/// EventSystem 兜底：没有则创建（含 InputSystemUIInputModule + UIInputBootstrap 默认 Actions）；
		/// 已有但缺输入模块则补挂；多个 EventSystem 时只保留一个（禁用其余），避免输入竞争导致 UI 点不动。
		/// </summary>
		private void EnsureEventSystem()
		{
			var systems = FindObjectsByType<EventSystem>(FindObjectsSortMode.None);
			EventSystem primary = null;
			foreach (var s in systems)
				if (s.GetComponent<InputSystemUIInputModule>() != null)
				{
					primary = s;
					break;
				}
			if (primary == null && systems.Length > 0)
				primary = systems[0];

			if (primary == null)
			{
				var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule), typeof(UIInputBootstrap));
				go.transform.SetParent(_canvas != null ? _canvas.transform : transform, false);
				Debug.Log("[UI] 兜底创建 EventSystem（InputSystemUIInputModule + 默认 UI Actions）");
				return;
			}

			if (primary.GetComponent<InputSystemUIInputModule>() == null)
				primary.gameObject.AddComponent<InputSystemUIInputModule>();
			if (primary.GetComponent<UIInputBootstrap>() == null)
				primary.gameObject.AddComponent<UIInputBootstrap>();
			foreach (var s in systems)
				if (s != primary)
				{
					s.enabled = false;
					Debug.LogWarning("[UI] 已禁用重复的 EventSystem：" + s.gameObject.name);
				}
		}

		/// <summary>"Assets/Addressables/UI/InGame/HUD.prefab" → "UI/InGame/HUD"（Addressables address / Resources 回退 key）。</summary>
		private static string ToResourcePath(string assetPath)
		{
			const string root = "Assets/Addressables/";
			var p = assetPath.StartsWith(root) ? assetPath.Substring(root.Length) : assetPath;
			return p.Replace(".prefab", "");
		}
	}
}
