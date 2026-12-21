using UnityEngine;
using Game2048.Core;

#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

namespace Game2048.Controls
{
    /// <summary>
    /// 输入抽象层。手机上以触摸为主，编辑器里用鼠标和键盘调试。
    /// 同时兼容 Unity 的旧输入管理器与新 Input System 包，
    /// 这样工程在任何 Active Input Handling 设置下都不会报错。
    /// </summary>
    public static class InputBridge
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER

        static Keyboard Kb
        {
            get { return Keyboard.current; }
        }

        static Mouse Ms
        {
            get { return Mouse.current; }
        }

        static Touchscreen Ts
        {
            get { return Touchscreen.current; }
        }

        public static bool LeftHeld { get { return (Kb != null && Kb.leftArrowKey.isPressed) || (Kb != null && Kb.aKey.isPressed); } }
        public static bool RightHeld { get { return (Kb != null && Kb.rightArrowKey.isPressed) || (Kb != null && Kb.dKey.isPressed); } }
        public static bool UpHeld { get { return (Kb != null && Kb.upArrowKey.isPressed) || (Kb != null && Kb.wKey.isPressed); } }
        public static bool DownHeld { get { return (Kb != null && Kb.downArrowKey.isPressed) || (Kb != null && Kb.sKey.isPressed); } }

        public static bool DirectionPressed(Direction direction)
        {
            switch (direction)
            {
                case Direction.Left: return Kb != null && (Kb.leftArrowKey.wasPressedThisFrame || Kb.aKey.wasPressedThisFrame);
                case Direction.Right: return Kb != null && (Kb.rightArrowKey.wasPressedThisFrame || Kb.dKey.wasPressedThisFrame);
                case Direction.Up: return Kb != null && (Kb.upArrowKey.wasPressedThisFrame || Kb.wKey.wasPressedThisFrame);
                default: return Kb != null && (Kb.downArrowKey.wasPressedThisFrame || Kb.sKey.wasPressedThisFrame);
            }
        }

        public static bool UndoPressed
        {
            get { return Kb != null && Kb.zKey.wasPressedThisFrame; }
        }

        public static bool RestartPressed
        {
            get { return Kb != null && Kb.rKey.wasPressedThisFrame; }
        }

        public static bool EscapePressed
        {
            get { return Kb != null && Kb.escapeKey.wasPressedThisFrame; }
        }

        public static bool TryPointerDown(out Vector2 screenPosition)
        {
            screenPosition = Vector2.zero;

            if (Ts != null && Ts.primaryTouch.press.wasPressedThisFrame)
            {
                screenPosition = Ts.primaryTouch.position.ReadValue();
                return true;
            }

            if (Ms != null && Ms.leftButton.wasPressedThisFrame)
            {
                screenPosition = Ms.position.ReadValue();
                return true;
            }

            return false;
        }

        public static bool TryPointerUp(out Vector2 screenPosition)
        {
            screenPosition = Vector2.zero;

            if (Ts != null && Ts.primaryTouch.press.wasReleasedThisFrame)
            {
                screenPosition = Ts.primaryTouch.position.ReadValue();
                return true;
            }

            if (Ms != null && Ms.leftButton.wasReleasedThisFrame)
            {
                screenPosition = Ms.position.ReadValue();
                return true;
            }

            return false;
        }

        public static bool PointerHeld
        {
            get
            {
                if (Ts != null && Ts.primaryTouch.press.isPressed) return true;
                if (Ms != null && Ms.leftButton.isPressed) return true;
                return false;
            }
        }

        public static Vector2 PointerPosition
        {
            get
            {
                if (Ts != null && Ts.primaryTouch.press.isPressed) return Ts.primaryTouch.position.ReadValue();
                if (Ms != null) return Ms.position.ReadValue();
                return Vector2.zero;
            }
        }

#else

        public static bool LeftHeld
        {
            get { return UnityEngine.Input.GetKey(KeyCode.LeftArrow) || UnityEngine.Input.GetKey(KeyCode.A); }
        }

        public static bool RightHeld
        {
            get { return UnityEngine.Input.GetKey(KeyCode.RightArrow) || UnityEngine.Input.GetKey(KeyCode.D); }
        }

        public static bool UpHeld
        {
            get { return UnityEngine.Input.GetKey(KeyCode.UpArrow) || UnityEngine.Input.GetKey(KeyCode.W); }
        }

        public static bool DownHeld
        {
            get { return UnityEngine.Input.GetKey(KeyCode.DownArrow) || UnityEngine.Input.GetKey(KeyCode.S); }
        }

        public static bool DirectionPressed(Direction direction)
        {
            switch (direction)
            {
                case Direction.Left:
                    return UnityEngine.Input.GetKeyDown(KeyCode.LeftArrow) || UnityEngine.Input.GetKeyDown(KeyCode.A);
                case Direction.Right:
                    return UnityEngine.Input.GetKeyDown(KeyCode.RightArrow) || UnityEngine.Input.GetKeyDown(KeyCode.D);
                case Direction.Up:
                    return UnityEngine.Input.GetKeyDown(KeyCode.UpArrow) || UnityEngine.Input.GetKeyDown(KeyCode.W);
                default:
                    return UnityEngine.Input.GetKeyDown(KeyCode.DownArrow) || UnityEngine.Input.GetKeyDown(KeyCode.S);
            }
        }

        public static bool UndoPressed
        {
            get { return UnityEngine.Input.GetKeyDown(KeyCode.Z); }
        }

        public static bool RestartPressed
        {
            get { return UnityEngine.Input.GetKeyDown(KeyCode.R); }
        }

        public static bool EscapePressed
        {
            get { return UnityEngine.Input.GetKeyDown(KeyCode.Escape); }
        }

        public static bool TryPointerDown(out Vector2 screenPosition)
        {
            screenPosition = Vector2.zero;

            if (UnityEngine.Input.touchCount > 0)
            {
                var touch = UnityEngine.Input.GetTouch(0);
                if (touch.phase == TouchPhase.Began)
                {
                    screenPosition = touch.position;
                    return true;
                }
                return false;
            }

            if (UnityEngine.Input.GetMouseButtonDown(0))
            {
                screenPosition = UnityEngine.Input.mousePosition;
                return true;
            }

            return false;
        }

        public static bool TryPointerUp(out Vector2 screenPosition)
        {
            screenPosition = Vector2.zero;

            if (UnityEngine.Input.touchCount > 0)
            {
                var touch = UnityEngine.Input.GetTouch(0);
                if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                {
                    screenPosition = touch.position;
                    return true;
                }
                return false;
            }

            if (UnityEngine.Input.GetMouseButtonUp(0))
            {
                screenPosition = UnityEngine.Input.mousePosition;
                return true;
            }

            return false;
        }

        public static bool PointerHeld
        {
            get
            {
                if (UnityEngine.Input.touchCount > 0) return true;
                return UnityEngine.Input.GetMouseButton(0);
            }
        }

        public static Vector2 PointerPosition
        {
            get
            {
                if (UnityEngine.Input.touchCount > 0) return UnityEngine.Input.GetTouch(0).position;
                return UnityEngine.Input.mousePosition;
            }
        }

#endif
    }
}
