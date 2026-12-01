using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace ImmortalSect.Framework.UI
{
	/// <summary>
	/// MVVM ViewModel 基类：属性变化通知。
	/// 属性用 Set(ref field, value) 写入——仅在值变化时触发 PropertyChanged，
	/// 视图（UIView&lt;T&gt;）订阅后自动刷新，避免视图轮询/逻辑散落在 UI 组件里。
	/// </summary>
	public abstract class UIViewModel : INotifyPropertyChanged
	{
		public event PropertyChangedEventHandler PropertyChanged;

		/// <summary>写入属性并通知变化；值未变不通知。返回是否发生变化。</summary>
		protected bool Set<T>(ref T field, T value, [CallerMemberName] string propertyName = null)
		{
			if (EqualityComparer<T>.Default.Equals(field, value))
				return false;
			field = value;
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
			return true;
		}

		/// <summary>手动触发某属性变化（集合内容变化等场景）。</summary>
		protected void Raise(string propertyName)
				=> PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
	}
}
