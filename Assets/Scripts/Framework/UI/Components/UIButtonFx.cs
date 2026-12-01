using UnityEngine;
using UnityEngine.EventSystems;

namespace ImmortalSect.Framework.UI
{
	/// <summary>
	/// 按钮反馈：Hover 放大 1.05、按下缩小 0.97（对应 `10-游戏流程与主菜单.md` §10.1），
	/// 配合 Button 的 Sprite Swap 完成 hover/pressed/disabled 四态。
	/// </summary>
	[DisallowMultipleComponent]
	public sealed class UIButtonFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
	{
		[SerializeField] private float _hoverScale = 1.05f;
		[SerializeField] private float _pressScale = 0.97f;

		private Vector3 _baseScale = Vector3.one;
		private float _target = 1f;
		private bool _hover;
		private bool _pressed;

		private void Awake()
		{
			_baseScale = transform.localScale;
		}

		private void OnDisable()
		{
			_hover = false;
			_pressed = false;
			_target = 1f;
			transform.localScale = _baseScale;
		}

		private void Update()
		{
			float target = _pressed ? _pressScale : _hover ? _hoverScale : 1f;
			_target = Mathf.Lerp(_target, target, UnityEngine.Time.unscaledDeltaTime * 18f);
			transform.localScale = _baseScale * _target;
		}

		public void OnPointerEnter(PointerEventData eventData) => _hover = true;
		public void OnPointerExit(PointerEventData eventData) => _hover = false;
		public void OnPointerDown(PointerEventData eventData) => _pressed = true;
		public void OnPointerUp(PointerEventData eventData) => _pressed = false;
	}
}
