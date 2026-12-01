using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ImmortalSect.Framework.UI
{
	/// <summary>
	/// 面板控制器基类（纯 C#，非 MonoBehaviour）：由 <see cref="UIControllerHost"/> 统一驱动
	/// （事件分发 / 帧刷新 / 协程），减少场景中脚本挂载。
	/// 常驻面板（Resident）注册时预加载；非常驻面板首次打开时懒加载并绑定按钮。
	/// </summary>
	public abstract class PanelControllerBase
	{
		protected GameBoot Boot { get; private set; }
		protected Transform Root { get; private set; }
		protected bool Loaded => Root != null;

		private bool _bound;
		private bool _suppressEvents;

		protected abstract string PrefabPath { get; }

		/// <summary>宿主用的内部键（PrefabPath 保持 protected，仅 Framework 内部经此读取作字典键）。</summary>
		internal string Path => PrefabPath;

		/// <summary>常驻面板：注册时预加载；非常驻面板首次打开时懒加载。</summary>
		protected virtual bool Resident => false;

		/// <summary>宿主判断常驻面板的内部入口（Resident 保持 protected，仅 Framework 内部经此读取）。</summary>
		internal bool IsResident => Resident;

		internal bool SuppressEvents => _suppressEvents;

		/// <summary>宿主注入 GameBoot（注册时调用一次；属性保持 protected，避免访问级别放宽报 CS0273）。</summary>
		internal void SetBoot(GameBoot boot)
		{
			if (Boot == null && boot != null)
				Boot = boot;
		}

		internal void EnsureBound()
		{
			if (_bound)
				return;
			_bound = true;
			var panel = UIManager.Instance != null ? UIManager.Instance.GetPanel(PrefabPath) : null;
			if (panel != null)
				Root = panel.transform;
			BindButtons();
		}

		internal void Preload()
		{
			_suppressEvents = true;
			var panel = UIManager.Instance != null ? UIManager.Instance.Open<UIPanel>(PrefabPath) : null;
			if (panel != null)
			{
				Root = panel.transform;
				_bound = true;
				BindButtons();
				panel.Close();
			}
			_suppressEvents = false;
		}

		internal void NotifyOpened(bool firstOpen)
		{
			if (firstOpen)
				OnPanelOpen();
			OnPanelShow();
		}

		internal void NotifyClosed()
		{
			OnPanelHide();
			OnPanelClose();
		}

		internal void RefreshTick()
		{
			if (Boot?.Game == null || Root == null || !Root.gameObject.activeSelf)
				return;
			Refresh();
		}

		// ---------------- 生命周期钩子（子类按需重写） ----------------

		/// <summary>首次打开。</summary>
		protected virtual void OnPanelOpen() { }

		/// <summary>每次打开（激活显示）。</summary>
		protected virtual void OnPanelShow() { }

		/// <summary>每次关闭（隐藏）。</summary>
		protected virtual void OnPanelHide() { }

		/// <summary>关闭（隐藏/销毁）。</summary>
		protected virtual void OnPanelClose() { }

		protected abstract void BindButtons();
		protected virtual void Refresh() { }

		protected Button Btn(string name) => UINode.Button(Root, name);
		protected TMP_Text Txt(string name) => UINode.Text(Root, name);

		protected void Bind(string name, UnityEngine.Events.UnityAction action)
		{
			var b = Btn(name);
			if (b != null)
				b.onClick.AddListener(action);
		}

		protected void SetText(string name, string value)
		{
			var t = Txt(name);
			if (t != null)
				t.text = value;
		}
	}
}
