using ImmortalSect.Framework;
using ImmortalSect.Framework.UI;
using ImmortalSect.Presentation.Scene;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ImmortalSect.Presentation.UI
{
	// ---------------- 建造菜单 ----------------

	/// <summary>建造菜单：工具选择 + 18 座建筑选择，驱动 SectInput（B 键开关）。纯 C# 控制器（UIControllerHost 驱动）。</summary>
	public sealed class BuildPanelController : PanelControllerBase
	{
		protected override string PrefabPath => UIPrefabs.BuildPanel;

		private SectInput _input;

		/// <summary>每帧逻辑（B 键开关面板），由 UIControllerHost 的 ticker 驱动。</summary>
		public void Tick(float dt)
		{
			if (_input == null && Boot != null)
				_input = Boot.GetComponent<SectInput>();
			if (Keyboard.current != null && Keyboard.current.bKey.wasPressedThisFrame)
				Toggle();
		}

		protected override void BindButtons()
		{
			Bind("ToolSelect", () => Input()?.SetTool(SectInput.Tool.Select));
			Bind("ToolClear", () => Input()?.SetTool(SectInput.Tool.Clear));
			Bind("ToolDig", () => Input()?.SetTool(SectInput.Tool.Dig));
			Bind("ToolReclaim", () => Input()?.SetTool(SectInput.Tool.Reclaim));
			Bind("ToolBuild", () => Input()?.SetTool(SectInput.Tool.Build));
			Bind("CloseFooter", () => UIManager.Instance?.Close(UIPrefabs.BuildPanel));

			for (int i = 0; i < BuildCatalog.Count; i++)
			{
				int index = i;
				var b = Btn("Build_" + i);
				if (b != null)
					b.onClick.AddListener(() => Input()?.SetBuildIndex(index));
			}
		}

		protected override void Refresh()
		{
			var input = Input();
			if (input == null || Boot?.Game == null)
				return;

			var g = Boot.Game;

			Highlight("ToolSelect", input.CurrentTool == SectInput.Tool.Select);
			Highlight("ToolClear", input.CurrentTool == SectInput.Tool.Clear);
			Highlight("ToolDig", input.CurrentTool == SectInput.Tool.Dig);
			Highlight("ToolReclaim", input.CurrentTool == SectInput.Tool.Reclaim);
			Highlight("ToolBuild", input.CurrentTool == SectInput.Tool.Build);

			for (int i = 0; i < BuildCatalog.Count; i++)
				Highlight("Build_" + i, input.BuildIndex == i);

			SetText("Status", $"灵石 {g.LingShi} · 声望 {g.Reputation} · 弟子 {g.DiscipleCount} · 待处理订单 {g.PendingOrders}");
			string tool = input.CurrentTool == SectInput.Tool.Build
					? "建造 · " + BuildCatalog.Name(input.BuildIndex)
					: input.CurrentTool.ToString();
			SetText("ToolInfo", "当前：" + tool);
		}

		private SectInput Input()
		{
			if (_input == null && Boot != null)
				_input = Boot.GetComponent<SectInput>();
			return _input;
		}

		private void Highlight(string name, bool active)
		{
			var b = Btn(name);
			if (b == null)
				return;
			var img = b.GetComponent<Image>();
			if (img != null)
				img.color = active ? new Color(1f, 0.85f, 0.4f) : Color.white;
		}

		private void Toggle()
		{
			if (Root == null || !Root.gameObject.activeSelf)
				UIManager.Instance?.Open<UIPanel>(PrefabPath);
			else
				UIManager.Instance?.Close(PrefabPath);
		}
	}
}
