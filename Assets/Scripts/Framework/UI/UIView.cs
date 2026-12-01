using System.ComponentModel;
using UnityEngine;

namespace ImmortalSect.Framework.UI
{
	/// <summary>
	/// MVVM 视图基类：绑定 ViewModel 后属性变化自动 Refresh；随面板生命周期解绑。
	/// 用法：子类实现 OnBind（解析节点引用）与 Refresh（从 Vm 写 UI），不放业务逻辑。
	/// </summary>
	public abstract class UIView<TViewModel> : MonoBehaviour, IUIView, IUIPanelLifecycle
			where TViewModel : UIViewModel
	{
		protected TViewModel Vm { get; private set; }

		/// <summary>绑定 ViewModel（重复绑定先解绑旧的）。</summary>
		public void Bind(TViewModel viewModel)
		{
			if (Vm != null)
				Unbind();
			Vm = viewModel;
			if (Vm == null)
				return;
			Vm.PropertyChanged += OnPropertyChanged;
			OnBind();
			Refresh();
		}

		public void Unbind()
		{
			if (Vm != null)
			{
				Vm.PropertyChanged -= OnPropertyChanged;
				Vm = null;
			}
			OnUnbind();
		}

		/// <summary>解析 UI 节点引用。</summary>
		protected abstract void OnBind();

		/// <summary>解绑清理（可空实现）。</summary>
		protected virtual void OnUnbind() { }

		/// <summary>从 Vm 渲染到 UI。</summary>
		public abstract void Refresh();

		protected virtual void OnPropertyChanged(object sender, PropertyChangedEventArgs e)
				=> Refresh();

		// ---- 面板生命周期（UIManager 广播；子类按需重写） ----

		public virtual void OnPanelOpen() { }
		public virtual void OnPanelClose() { }
		public virtual void OnPanelShow() { }
		public virtual void OnPanelHide() { }
	}
}
