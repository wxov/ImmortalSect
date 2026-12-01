using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ImmortalSect.Framework.UI
{
	/// <summary>弹窗遮罩：点击空白区域关闭所属 UIPanel（确认/强引导由 UIPanel 拦截）。</summary>
	[RequireComponent(typeof(Image))]
	public sealed class UIBackdrop : MonoBehaviour, IPointerClickHandler
	{
		public void OnPointerClick(PointerEventData eventData)
		{
			if (eventData.button != PointerEventData.InputButton.Left)
				return;
			var panel = GetComponentInParent<UIPanel>();
			panel?.CloseByBackdrop();
		}
	}
}
