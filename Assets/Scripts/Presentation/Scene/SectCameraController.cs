using ImmortalSect.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace ImmortalSect.Presentation.Scene
{
	/// <summary>
	/// 宗门场景摄像机（固定 45° 俯视角）：
	/// 左键拖拽 = 平移，滚轮 = 缩放（0.5x~2x 由距离钳制），Space = 复位，边界钳制。
	/// </summary>
	public sealed class SectCameraController : MonoBehaviour
	{
		[Header("速度")]
		public float panSpeed = 24f;
		public float zoomSpeed = 9f;

		[Header("距离")]
		public float minDistance = 8f;
		public float maxDistance = 42f;

		private const float FixedPitch = 65f;   // 固定 45° 俯视角（不随输入旋转）

		private float _distance = 22f;
		private Vector3 _target = Vector3.zero;

		private Vector2 _boundsMin = new Vector2(-10f, -10f);
		private Vector2 _boundsMax = new Vector2(58f, 58f);

		private Camera _cam;
		private Vector2 _lastMouse;
		private bool _dragging;

		/// <summary>指针是否悬停在 UI 上（面板打开时拖拽/点选以 UI 为准，不影响世界）。</summary>
		private static bool IsPointerOverUI()
				=> EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

		private void Start()
		{
			_cam = Camera.main;
			var boot = GetComponent<GameBoot>();
			if (boot?.Game != null)
			{
				float extent = HexGeometry.Width * (boot.Game.HexMap.Radius + 2);
				_target = Vector3.zero; // 六边形地图中心在原点
				_boundsMin = new Vector2(-extent, -extent);
				_boundsMax = new Vector2(extent, extent);
			}
			Apply();
		}

		private void Update()
		{
			HandleInput();
			ClampTarget();
			Apply();
		}

		private void HandleInput()
		{
			var mouse = Mouse.current;
			var kb = Keyboard.current;
			if (mouse == null)
				return;

			// 平移（左键拖拽）：在 UI 上按下不启动拖拽；在世界区域按下即可拖（面板打开时拖世界区域依然可用）
			Vector3 pan = Vector3.zero;
			if (mouse.leftButton.wasPressedThisFrame && !IsPointerOverUI())
			{
				_dragging = true;
				_lastMouse = mouse.position.ReadValue();
			}
			if (mouse.leftButton.wasReleasedThisFrame)
				_dragging = false;
			if (_dragging && mouse.leftButton.isPressed)
			{
				Vector2 delta = mouse.position.ReadValue() - _lastMouse;
				_lastMouse = mouse.position.ReadValue();
				pan += PanFromScreenDelta(delta);
			}

			// 缩放（滚轮）
			float scroll = mouse.scroll.ReadValue().y;
			if (Mathf.Abs(scroll) > 0.0001f)
				_distance = Mathf.Clamp(_distance - scroll * zoomSpeed, minDistance, maxDistance);

			if (pan != Vector3.zero)
				_target += pan;

			// 复位（Space）
			if (kb != null && kb.spaceKey.wasPressedThisFrame)
				ResetView();
		}

		private Vector3 PanFromScreenDelta(Vector2 delta)
		{
			return (-Vector3.right * delta.x - Vector3.forward * delta.y) * panSpeed * Time.deltaTime;
		}

		private void ResetView()
		{
			_target = Vector3.zero; // 六边形地图中心
		}

		private void ClampTarget()
		{
			_target.x = Mathf.Clamp(_target.x, _boundsMin.x, _boundsMax.x);
			_target.z = Mathf.Clamp(_target.z, _boundsMin.y, _boundsMax.y);
		}

		private void Apply()
		{
			if (_cam == null)
				return;
			Quaternion rot = Quaternion.Euler(FixedPitch, 0f, 0f); // 固定 45° 俯视，朝向固定
			Vector3 offset = rot * new Vector3(0f, 0f, -_distance); // 局部向后偏移
			_cam.transform.position = _target + offset;
			_cam.transform.rotation = rot;
		}
	}
}
