using System;
using System.Collections;
using System.Collections.Generic;
using ImmortalSect.Core.Events;
using UnityEngine;

namespace ImmortalSect.Framework.UI
{
	/// <summary>
	/// UI 控制器宿主（唯一 MonoBehaviour 入口，挂常驻根）：
	/// 面板控制器全部是纯 C# 类（<see cref="PanelControllerBase"/>），由本宿主统一
	/// 注册、事件分发（UIOpened/UIClosed）、每帧刷新与协程——场景中不再逐个挂载控制器脚本。
	/// </summary>
	public sealed class UIControllerHost : MonoBehaviour
	{
		private readonly Dictionary<string, PanelControllerBase> _controllers = new Dictionary<string, PanelControllerBase>();
		private readonly List<Action<float>> _tickers = new List<Action<float>>();
		private readonly HashSet<string> _openedOnce = new HashSet<string>();

		public static UIControllerHost Instance { get; private set; }

		private void Awake()
		{
			if (Instance != null && Instance != this)
			{
				Destroy(gameObject);
				return;
			}
			Instance = this;
			DontDestroyOnLoad(gameObject);

			EventBus.Subscribe<UIOpenedEvent>(OnUIOpened);
			EventBus.Subscribe<UIClosedEvent>(OnUIClosed);
		}

		private void OnDestroy()
		{
			EventBus.Unsubscribe<UIOpenedEvent>(OnUIOpened);
			EventBus.Unsubscribe<UIClosedEvent>(OnUIClosed);
		}

		/// <summary>注册面板控制器（注入 GameBoot；常驻面板立即预加载）。</summary>
		public void Register(PanelControllerBase controller)
		{
			if (controller == null)
				return;
			controller.SetBoot(GetComponent<GameBoot>());
			_controllers[controller.PrefabPath] = controller;
			if (controller.Resident)
				controller.Preload();
		}

		/// <summary>注册每帧回调（HUD 轮询 / 全局快捷键等）。</summary>
		public void RegisterTicker(Action<float> ticker)
		{
			if (ticker != null)
				_tickers.Add(ticker);
		}

		/// <summary>以宿主为对象跑协程（纯 C# 控制器需要协程时经这里）。</summary>
		public Coroutine RunCoroutine(IEnumerator routine) => StartCoroutine(routine);

		private void OnUIOpened(UIOpenedEvent e)
		{
			if (!_controllers.TryGetValue(e.Path, out var controller) || controller.SuppressEvents)
				return;
			bool first = _openedOnce.Add(e.Path);
			controller.EnsureBound();
			controller.NotifyOpened(first);
		}

		private void OnUIClosed(UIClosedEvent e)
		{
			if (!_controllers.TryGetValue(e.Path, out var controller) || controller.SuppressEvents)
				return;
			controller.NotifyClosed();
		}

		private void Update()
		{
			float dt = Time.deltaTime;
			foreach (var ticker in _tickers)
				ticker(dt);
			foreach (var controller in _controllers.Values)
				controller.RefreshTick();
		}
	}
}
