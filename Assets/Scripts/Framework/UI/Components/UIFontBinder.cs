using UnityEngine;

namespace ImmortalSect.Framework.UI
{
	/// <summary>
	/// 挂在每个 UI 预制体根上：实例化/唤醒时统一换成中文系统字体。
	/// 预制体里序列化的是内置字体，避免把 Windows 字体文件打包进工程。
	/// </summary>
	[DisallowMultipleComponent]
	[DefaultExecutionOrder(-1000)]
	public sealed class UIFontBinder : MonoBehaviour
	{
		private void Awake()
		{
			UIFonts.ApplyTo(gameObject);
		}

		private void OnEnable()
		{
			UIFonts.ApplyTo(gameObject);
		}
	}
}
