using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace ImmortalSect.Framework.UI
{
	/// <summary>
	/// UIRoot 的输入兜底：InputSystemUIInputModule 未配置 Actions 时自动挂默认 UI Actions，
	/// 避免新场景里 UI 能显示但点不动。
	/// </summary>
	[RequireComponent(typeof(InputSystemUIInputModule))]
	public sealed class UIInputBootstrap : MonoBehaviour
	{
		private void Awake()
		{
			var module = GetComponent<InputSystemUIInputModule>();
			if (module != null && module.actionsAsset == null)
				module.AssignDefaultActions();
		}
	}
}
