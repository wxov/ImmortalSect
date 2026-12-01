using ImmortalSect.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ImmortalSect.Framework.UI
{
	/// <summary>UI 视图：把 Model 渲染到界面。</summary>
	public interface IUIView
	{
		void Refresh();
	}

	/// <summary>UI 控制器：绑定用户意图与事件，驱动视图刷新。</summary>
	public interface IUIController
	{
		void Bind();
		void Unbind();
	}

	/// <summary>
	/// 面板生命周期：UIManager 打开/关闭面板时，广播给面板实例上的所有实现者。
	/// 顺序：首次打开 OnPanelOpen → OnPanelShow；关闭 OnPanelHide → OnPanelClose。
	/// </summary>
	public interface IUIPanelLifecycle
	{
		void OnPanelOpen();
		void OnPanelClose();
		void OnPanelShow();
		void OnPanelHide();
	}

	/// <summary>控制器基类：持有视图与启动装配引用（GameBoot 暴露 GameState）。</summary>
	public abstract class UIController<TView> : IUIController where TView : IUIView
	{
		protected TView View { get; }
		protected GameBoot Boot { get; }

		protected UIController(TView view, GameBoot boot)
		{
			View = view;
			Boot = boot;
		}

		public abstract void Bind();
		public abstract void Unbind();
	}

	/// <summary>按语义化节点名查找 UI 节点的辅助（预制体节点命名见 UIPrefabBuilder）。</summary>
	public static class UINode
	{
		public static TMP_Text Text(Component root, string name) => Find<TMP_Text>(root, name);
		public static Button Button(Component root, string name) => Find<Button>(root, name);
		public static Image Image(Component root, string name) => Find<Image>(root, name);

		public static T Find<T>(Component root, string name) where T : Component
		{
			if (root == null)
				return null;
			foreach (var t in root.GetComponentsInChildren<T>(true))
				if (t.name == name)
					return t;
			return null;
		}
	}
}
