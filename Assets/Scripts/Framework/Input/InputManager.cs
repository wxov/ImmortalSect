using UnityEngine;
using UnityEngine.InputSystem;

namespace ImmortalSect.Framework.Input
{
    /// <summary>
    /// 输入管理器（Framework/Input，Input System 封装）：统一暴露常用输入（返回键/移动/指针/缩放/切页），
    /// 避免各处直接散落 Keyboard.current/Mouse.current。新玩法输入一律经这里取。
    /// 静态属性不依赖实例（实例未注册也有效），仅用于后续扩展（连击/长按/输入模式切换）。
    /// </summary>
    public sealed class InputManager : MonoBehaviour
    {
        public static InputManager Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        /// <summary>返回键：PC Esc 或手柄 B/东键（Android 返回键由 InputSystem 统一映射）。</summary>
        public static bool EscPressed
        {
            get
            {
                var kb = Keyboard.current;
                if (kb != null && kb.escapeKey.wasPressedThisFrame)
                    return true;
                var gp = Gamepad.current;
                if (gp != null && gp.buttonEast.wasPressedThisFrame)
                    return true;
                return false;
            }
        }

        /// <summary>移动输入（WASD/方向键/左摇杆），归一化到 -1..1。</summary>
        public static Vector2 Move
        {
            get
            {
                var v = Vector2.zero;
                var kb = Keyboard.current;
                if (kb != null)
                {
                    if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v.y += 1f;
                    if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v.y -= 1f;
                    if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) v.x += 1f;
                    if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) v.x -= 1f;
                }
                var gp = Gamepad.current;
                if (gp != null && gp.leftStick.magnitude > 0.15f)
                    v = gp.leftStick.ReadValue();
                return v.magnitude > 1f ? v.normalized : v;
            }
        }

        /// <summary>指针位移（鼠标，像素/帧）。</summary>
        public static Vector2 PointerDelta
        {
            get
            {
                var mouse = Mouse.current;
                return mouse != null ? mouse.delta.ReadValue() : Vector2.zero;
            }
        }

        /// <summary>滚轮缩放增量（&gt;0 放大）。</summary>
        public static float ZoomDelta
        {
            get
            {
                var mouse = Mouse.current;
                return mouse != null ? mouse.scroll.ReadValue().y : 0f;
            }
        }

        /// <summary>下一项（Tab 或手柄右肩键）。</summary>
        public static bool NextPressed
        {
            get
            {
                var kb = Keyboard.current;
                if (kb != null && kb.tabKey.wasPressedThisFrame)
                    return true;
                var gp = Gamepad.current;
                if (gp != null && gp.rightShoulder.wasPressedThisFrame)
                    return true;
                return false;
            }
        }

        /// <summary>上一项（左 Shift 按住时 Tab，或手柄左肩键）。</summary>
        public static bool PrevPressed
        {
            get
            {
                var kb = Keyboard.current;
                if (kb != null && kb.tabKey.wasPressedThisFrame && kb.shiftKey.isPressed)
                    return true;
                var gp = Gamepad.current;
                if (gp != null && gp.leftShoulder.wasPressedThisFrame)
                    return true;
                return false;
            }
        }
    }
}
