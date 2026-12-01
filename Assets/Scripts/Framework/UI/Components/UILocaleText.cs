using ImmortalSect.Core.Events;
using TMPro;
using UnityEngine;

namespace ImmortalSect.Framework.UI
{
	/// <summary>
	/// 本地化文本组件：挂在 TMP_Text 节点上，按 key 解析文本；
	/// 语言切换时自动刷新。无业务逻辑，仅做「key → 文本」绑定。
	/// </summary>
	[DisallowMultipleComponent]
	[RequireComponent(typeof(TMP_Text))]
	public sealed class UILocaleText : MonoBehaviour
	{
		[Tooltip("多语言 key（9901 表 global_ui_* 或表内 key）；留空则保持原文本。")]
		[SerializeField] private string _key;

		[Tooltip("key 未命中时的兜底文本（默认取节点原文本）。")]
		[SerializeField] private string _fallback;

		private TMP_Text _text;

		private void Awake()
		{
			_text = GetComponent<TMP_Text>();
			if (_text != null && string.IsNullOrEmpty(_fallback))
				_fallback = _text.text;
		}

		private void OnEnable()
		{
			EventBus.Subscribe<LanguageChangedEvent>(OnLanguageChanged);
			Apply();
		}

		private void OnDisable() => EventBus.Unsubscribe<LanguageChangedEvent>(OnLanguageChanged);

		private void OnLanguageChanged(LanguageChangedEvent evt) => Apply();

		/// <summary>按当前语言刷新文本。</summary>
		public void Apply()
		{
			if (_text == null)
				_text = GetComponent<TMP_Text>();
			if (_text == null)
				return;
			string resolved = UILocale.Text(_key);
			_text.text = string.IsNullOrEmpty(resolved) ? _fallback : resolved;
		}
	}
}
