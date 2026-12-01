using ImmortalSect.Core.Events;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ImmortalSect.Framework.UI
{
	/// <summary>
	/// 主题着色组件：挂在 Image / TMP_Text 上，按语义槽取当前主题色；切换主题自动刷新。
	/// 无业务逻辑，仅做「语义槽 → 颜色」绑定。
	/// </summary>
	[DisallowMultipleComponent]
	public sealed class UIThemedGraphic : MonoBehaviour
	{
		[SerializeField] private UITheme.Slot _slot = UITheme.Slot.Panel;

		private void OnEnable()
		{
			EventBus.Subscribe<ThemeChangedEvent>(OnThemeChanged);
			Apply();
		}

		private void OnDisable() => EventBus.Unsubscribe<ThemeChangedEvent>(OnThemeChanged);

		private void OnThemeChanged(ThemeChangedEvent evt) => Apply();

		/// <summary>按当前主题刷新颜色。</summary>
		public void Apply()
		{
			var color = UITheme.GetColor(_slot);
			var image = GetComponent<Image>();
			if (image != null)
				image.color = color;
			var text = GetComponent<TMP_Text>();
			if (text != null)
				text.color = color;
		}
	}
}
