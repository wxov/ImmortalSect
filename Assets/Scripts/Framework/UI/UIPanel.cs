using UnityEngine;
using UnityEngine.UI;

namespace ImmortalSect.Framework.UI
{
	/// <summary>页面缓存策略。</summary>
	public enum UICachePolicy
	{
		Keep = 0,           // 关闭时保留实例（复用，默认）
		DestroyOnClose = 1, // 关闭时销毁实例（下次打开重新加载）
	}

	/// <summary>
	/// UI 面板根行为：窗口栈成员。
	/// 分级规则：信息/列表可点空白关闭；确认/强引导禁用点空白（防误触）；HUD 常驻不可关；全屏界面由显式按钮退出。
	/// 打开/关闭统一走 UIManager（窗口栈 + 层级 + 生命周期 + 返回键），本类不再自行监听 Esc。
	/// </summary>
	[DisallowMultipleComponent]
	[RequireComponent(typeof(CanvasGroup))]
	public sealed class UIPanel : MonoBehaviour
	{
		public enum PanelKind
		{
			Hud = 0,
			Info = 1,
			List = 2,
			Confirm = 3,
			Guide = 4,

			/// <summary>全屏界面（主菜单/暂停等）：进界面栈，但返回键与遮罩不关闭，由显式按钮退出。</summary>
			Screen = 5,
		}

		[SerializeField] private PanelKind _kind = PanelKind.Info;

		[Tooltip("点击遮罩空白处是否关闭；确认/强引导应关闭。")]
		[SerializeField] private bool _closeOnBackdrop = true;

		[Tooltip("右上角关闭按钮；留空时自动查找子节点 CloseButton。")]
		[SerializeField] private GameObject _closeButton;

		[Tooltip("互斥：打开时关闭其它窗口（HUD 除外）。")]
		[SerializeField] private bool _exclusive;

		[SerializeField] private UICachePolicy _cachePolicy = UICachePolicy.Keep;

		[Tooltip("自定义层级；留空（int.MinValue）时按 Kind 取默认层级。")]
		[SerializeField] private int _customLayer = int.MinValue;

		private CanvasGroup _group;
		private bool _bound;

		/// <summary>预制体路径（UIManager 打开时记录）。</summary>
		internal string Path { get; set; }

		public PanelKind Kind => _kind;
		public bool CloseOnBackdrop => _closeOnBackdrop;
		public bool Exclusive => _exclusive;
		public UICachePolicy CachePolicy => _cachePolicy;
		public bool IsOpen => gameObject.activeSelf;

		/// <summary>显示层级：数值越大越靠上；未自定义时按 Kind 取默认。</summary>
		public int Layer => _customLayer != int.MinValue ? _customLayer : DefaultLayer(_kind);

		public static int DefaultLayer(PanelKind kind)
		{
			switch (kind)
			{
				case PanelKind.Hud: return -100;    // 常驻底
				case PanelKind.Screen: return 0;    // 全屏界面（主菜单/暂停）
				case PanelKind.Confirm: return 100; // 确认弹窗
				case PanelKind.Guide: return 150;   // 强引导
				default: return 50;                 // 信息/列表（弹窗层，高于全屏界面）
			}
		}

		/// <summary>生成器/运行时配置面板分级。</summary>
		public void Configure(PanelKind kind, bool closeOnBackdrop, GameObject closeButton = null)
		{
			_kind = kind;
			_closeOnBackdrop = closeOnBackdrop;
			if (closeButton != null)
				_closeButton = closeButton;
		}

		/// <summary>完整配置：分级 + 遮罩 + 互斥 + 缓存策略 + 自定义层级。</summary>
		public void Configure(PanelKind kind, bool closeOnBackdrop, bool exclusive, UICachePolicy cachePolicy, int customLayer, GameObject closeButton = null)
		{
			Configure(kind, closeOnBackdrop, closeButton);
			_exclusive = exclusive;
			_cachePolicy = cachePolicy;
			_customLayer = customLayer;
		}

		private void Awake()
		{
			_group = GetComponent<CanvasGroup>();
			_bound = false;
			BindCloseButton();
		}

		private void OnEnable()
		{
			if (_group == null)
				_group = GetComponent<CanvasGroup>();
			if (_group != null)
			{
				_group.interactable = true;
				_group.blocksRaycasts = true;
			}
			BindCloseButton();
		}

		private void BindCloseButton()
		{
			if (_bound)
				return;
			var go = _closeButton != null ? _closeButton : FindChild(gameObject, "CloseButton");
			if (go == null)
				return;
			var button = go.GetComponent<Button>();
			if (button == null)
				return;
			button.onClick.RemoveListener(Close);
			button.onClick.AddListener(Close);
			_bound = true;
		}

		/// <summary>打开面板（保留实例、复用）。</summary>
		public void Open()
		{
			if (UIManager.Instance != null)
				UIManager.Instance.OpenPanel(this);
			else
				gameObject.SetActive(true);
		}

		/// <summary>关闭面板。关闭按钮 / 遮罩点击 / 返回键的统一出口（统一走窗口栈）。</summary>
		public void Close()
		{
			if (_kind == PanelKind.Hud)
				return;
			if (UIManager.Instance != null)
				UIManager.Instance.ClosePanel(this);
			else
				gameObject.SetActive(false);
		}

		/// <summary>遮罩点击：仅信息/列表类允许。</summary>
		public void CloseByBackdrop()
		{
			if (!_closeOnBackdrop)
				return;
			if (_kind == PanelKind.Confirm || _kind == PanelKind.Guide || _kind == PanelKind.Screen)
				return;
			Close();
		}

		public void Toggle()
		{
			if (IsOpen)
				Close();
			else
				Open();
		}

		private static GameObject FindChild(GameObject root, string name)
		{
			foreach (var t in root.GetComponentsInChildren<Transform>(true))
				if (t.name == name)
					return t.gameObject;
			return null;
		}
	}
}
