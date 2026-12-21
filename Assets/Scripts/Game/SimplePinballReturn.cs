using UnityEngine;
using UnityEngine.SceneManagement;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Game2048.Game
{
    /// <summary>
    /// 弹球场景的返回处理：按返回键（手机上即系统返回）回到合集首页。
    /// 文件名必须与类名一致，否则 AddComponent 会失败。
    /// </summary>
    public sealed class SimplePinballReturn : MonoBehaviour
    {
        void Update()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                SceneManager.LoadScene("Main");
            }
#endif
        }
    }
}
