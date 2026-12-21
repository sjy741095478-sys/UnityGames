using UnityEngine;

#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

namespace Game2048.Pinball
{
    /// <summary>
    /// 输入兼容层：把 PinballKit 里的旧 Input 调用映射到新 Input System，
    /// 这样项目可以只用新输入系统，不再触发 Input Manager 的弃用提示。
    /// </summary>
    public static class PinballKeys
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER

        static Keyboard Kb
        {
            get { return Keyboard.current; }
        }

        public static bool GetKey(KeyCode code)
        {
            var kb = Kb;
            if (kb == null) return false;
            Key key = ToKey(code);
            return key != Key.None && kb[key].isPressed;
        }

        public static bool GetKeyDown(KeyCode code)
        {
            var kb = Kb;
            if (kb == null) return false;
            Key key = ToKey(code);
            return key != Key.None && kb[key].wasPressedThisFrame;
        }

        public static bool GetKeyUp(KeyCode code)
        {
            var kb = Kb;
            if (kb == null) return false;
            Key key = ToKey(code);
            return key != Key.None && kb[key].wasReleasedThisFrame;
        }

        static Key ToKey(KeyCode code)
        {
            switch (code)
            {
                case KeyCode.Space: return Key.Space;
                case KeyCode.A: return Key.A;
                case KeyCode.D: return Key.D;
                case KeyCode.W: return Key.W;
                case KeyCode.S: return Key.S;
                case KeyCode.Z: return Key.Z;
                case KeyCode.X: return Key.X;
                case KeyCode.C: return Key.C;
                case KeyCode.Q: return Key.Q;
                case KeyCode.E: return Key.E;
                case KeyCode.R: return Key.R;
                case KeyCode.LeftShift: return Key.LeftShift;
                case KeyCode.RightShift: return Key.RightShift;
                case KeyCode.LeftControl: return Key.LeftCtrl;
                case KeyCode.RightControl: return Key.RightCtrl;
                case KeyCode.LeftArrow: return Key.LeftArrow;
                case KeyCode.RightArrow: return Key.RightArrow;
                case KeyCode.UpArrow: return Key.UpArrow;
                case KeyCode.DownArrow: return Key.DownArrow;
                case KeyCode.Return: return Key.Enter;
                case KeyCode.Escape: return Key.Escape;
                default: return Key.None;
            }
        }

#else

        public static bool GetKey(KeyCode code) { return Input.GetKey(code); }
        public static bool GetKeyDown(KeyCode code) { return Input.GetKeyDown(code); }
        public static bool GetKeyUp(KeyCode code) { return Input.GetKeyUp(code); }

#endif
    }
}
