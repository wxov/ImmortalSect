using ImmortalSect.Framework;
using ImmortalSect.Game;
using ImmortalSect.Game.Components;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace ImmortalSect.Presentation.Scene
{
	/// <summary>
	/// 宗门场景点选交互（六边形）：左键点选六边形地块 + 数字键切工具（清理/挖掘/开垦/建造）。
	/// 工具键：1=清理 2=挖掘 3=开垦 4=建造 0=选择；建造模式 [ ] 切建筑；9=招测试弟子
	/// </summary>
	public sealed class SectInput : MonoBehaviour
	{
		public enum Tool { Select, Clear, Dig, Reclaim, Build }

		private GameBoot _boot;
		private Camera _cam;
		private SectView _sectView;
		private Tool _tool = Tool.Select;
		private int _buildIndex;
		private HexPos _hover;
		private HexPos _selected;
		private HexPos _lastHighlight;
		private bool _hoverValid;
		private bool _selectedValid;
		private bool _lastHighlightValid;
		private Vector2 _pressPos;
		private bool _pointerDown;
		private const float DragThreshold = 10f;

		// ---- 供 UI（BuildPanelController）调用的公开接口 ----
		public Tool CurrentTool => _tool;
		public int BuildIndex => _buildIndex;
		public void SetTool(Tool tool) => _tool = tool;
		public void SetBuildIndex(int i) => _buildIndex = Mathf.Clamp(i, 0, BuildCatalog.Count - 1);
		public void CycleBuild(int delta) => _buildIndex = (_buildIndex + delta + BuildCatalog.Count) % BuildCatalog.Count;

		private void Start()
		{
			_boot = GetComponent<GameBoot>();
			_cam = Camera.main;
			_sectView = GetComponent<SectView>();
		}

		private void Update()
		{
			if (_boot?.Game == null || _cam == null)
				return;

			HandleToolKeys();
			UpdateHover();
			HandlePointer();
			UpdateHighlights();
		}

		// ---------------- 输入 ----------------

		private void HandleToolKeys()
		{
			var kb = Keyboard.current;
			if (kb == null)
				return;
			if (kb.digit1Key.wasPressedThisFrame) _tool = Tool.Clear;
			if (kb.digit2Key.wasPressedThisFrame) _tool = Tool.Dig;
			if (kb.digit3Key.wasPressedThisFrame) _tool = Tool.Reclaim;
			if (kb.digit4Key.wasPressedThisFrame) _tool = Tool.Build;
			if (kb.digit0Key.wasPressedThisFrame) _tool = Tool.Select;
			if (kb.leftBracketKey.wasPressedThisFrame)
				CycleBuild(-1);
			if (kb.rightBracketKey.wasPressedThisFrame)
				CycleBuild(1);
			if (kb.digit9Key.wasPressedThisFrame)
				_boot.Game.RecruitWave(3);
		}

		private void UpdateHover()
		{
			// 指针在 UI 上时不拾取地块（面板打开时点击不再穿透到世界）
			_hoverValid = !IsPointerOverUI() && TryPick(out _hover);
		}

		/// <summary>指针是否悬停在 UI 上。</summary>
		private static bool IsPointerOverUI()
				=> EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

		private void HandlePointer()
		{
			var mouse = Mouse.current;
			if (mouse == null)
				return;

			Vector2 mp = mouse.position.ReadValue();
			if (mouse.leftButton.wasPressedThisFrame && !IsPointerOverUI())
			{
				_pointerDown = true;
				_pressPos = mp;
			}
			if (mouse.leftButton.wasReleasedThisFrame)
			{
				_pointerDown = false;
				if ((mp - _pressPos).magnitude <= DragThreshold && _hoverValid)
				{
					_selected = _hover;
					_selectedValid = true;
					ApplyTool(_selected);
				}
			}
		}

		// ---------------- 拾取 / 应用 ----------------

		private bool TryPick(out HexPos pos)
		{
			pos = default;
			var mouse = Mouse.current;
			if (mouse == null)
				return false;

			var ray = _cam.ScreenPointToRay(mouse.position.ReadValue());
			if (Physics.Raycast(ray, out var hit, 1000f))
			{
				pos = HexGeometry.FromWorld(hit.point);
				return _boot.Game.HexMap.Contains(pos);
			}
			return false;
		}

		private void ApplyTool(HexPos pos)
		{
			var g = _boot.Game;
			switch (_tool)
			{
				case Tool.Clear:
					g.ClearHex(pos);
					break;
				case Tool.Dig:
					g.DigHex(pos);
					break;
				case Tool.Reclaim:
					g.ReclaimHex(pos);
					break;
				case Tool.Build:
					g.BuildHexAt(BuildCatalog.Key(_buildIndex), pos);
					break;
			}
		}

		private bool IsValid(HexPos pos)
		{
			var g = _boot.Game;
			var t = g.GetHexTile(pos);
			var terrain = (HexTerrain)t.Terrain;
			switch (_tool)
			{
				case Tool.Clear: return terrain == HexTerrain.Ruin || terrain == HexTerrain.WildPlant || terrain == HexTerrain.Forest;
				case Tool.Dig: return terrain == HexTerrain.Rock || terrain == HexTerrain.Vein;
				case Tool.Reclaim: return terrain == HexTerrain.Land && !t.Reclaimed;
				case Tool.Build: return g.CanBuildHex(BuildCatalog.Key(_buildIndex), pos);
				default: return false;
			}
		}

		// ---------------- 地块高亮 ----------------

		private void UpdateHighlights()
		{
			if (_sectView == null)
				return;

			HexPos target = default;
			Color color = Color.white;
			bool has = false;

			if (_selectedValid)
			{
				target = _selected;
				color = new Color(1f, 0.85f, 0.4f); // 选中 金
				has = true;
			}
			else if (_hoverValid)
			{
				target = _hover;
				color = IsValid(_hover) ? new Color(0.5f, 1f, 0.5f) : new Color(1f, 0.45f, 0.45f); // 悬停 绿/红
				has = true;
			}

			if (_lastHighlightValid && (!has || target != _lastHighlight))
				_sectView.HighlightHex(_lastHighlight, Color.white, false);

			if (has)
				_sectView.HighlightHex(target, color, true);

			_lastHighlight = target;
			_lastHighlightValid = has;
		}
	}
}

