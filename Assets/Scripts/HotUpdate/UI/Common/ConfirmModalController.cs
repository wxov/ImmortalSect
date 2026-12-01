using System;
using ImmortalSect.Framework.UI;
using TMPro;
using UnityEngine;

namespace ImmortalSect.Presentation.UI
{
	/// <summary>
	/// 确认弹窗（Modal，防误触）：静态 Show 请求式调用；内容（标题/正文/按钮文案/回调）在打开前暂存，
	/// OnPanelShow 时应用到节点。典型用途：返回主菜单确认（保存并返回 / 直接返回 / 取消）。
	/// </summary>
	public sealed class ConfirmModalController : PanelControllerBase
	{
		protected override string PrefabPath => UIPrefabs.ConfirmModal;

		/// <summary>全局实例（GameMain 注册时注入，静态 Show 入口使用）。</summary>
		public static ConfirmModalController Instance { get; set; }

		private static Action _onPrimary;
		private static Action _onSecondary;
		private static Action _onCancel;
		private static string _pendingTitle = "";
		private static string _pendingMessage = "";
		private static string _pendingHint = "";
		private static string _primaryLabel = "确认";
		private static string _secondaryLabel = "取消";

		/// <summary>打开确认弹窗（主/次/取消三个按钮，分别回调后自动关闭）。</summary>
		public static void Show(string title, string message, string hint,
				string primaryLabel, string secondaryLabel,
				Action onPrimary = null, Action onSecondary = null, Action onCancel = null)
		{
			_pendingTitle = title;
			_pendingMessage = message;
			_pendingHint = hint;
			_primaryLabel = primaryLabel;
			_secondaryLabel = secondaryLabel;
			_onPrimary = onPrimary;
			_onSecondary = onSecondary;
			_onCancel = onCancel;

			UIManager.Instance?.Open<UIPanel>(UIPrefabs.ConfirmModal);
		}

		protected override void BindButtons()
		{
			Bind("PrimaryButton", () =>
			{
				var a = _onPrimary;
				Close();
				a?.Invoke();
			});
			Bind("SecondaryButton", () =>
			{
				var a = _onSecondary;
				Close();
				a?.Invoke();
			});
			Bind("CancelButton", () =>
			{
				var a = _onCancel;
				Close();
				a?.Invoke();
			});
		}

		protected override void OnPanelShow() => ApplyPending();

		private void Close() => UIManager.Instance?.Close(UIPrefabs.ConfirmModal);

		private void ApplyPending()
		{
			SetText("Title", _pendingTitle);
			SetText("Message", _pendingMessage);
			SetText("Hint", _pendingHint);
			SetButtonLabel("PrimaryButton", _primaryLabel);
			SetButtonLabel("SecondaryButton", _secondaryLabel);
		}

		private void SetButtonLabel(string name, string label)
		{
			var btn = Btn(name);
			var text = btn != null ? btn.GetComponentInChildren<TMP_Text>() : null;
			if (text != null)
				text.text = label;
		}
	}
}
