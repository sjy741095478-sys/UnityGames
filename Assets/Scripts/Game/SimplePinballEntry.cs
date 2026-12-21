using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace Game2048.Game
{
    /// <summary>
    /// 进入弹球场景后的自动收尾：
    /// 1) 挂返回处理；
    /// 2) 把遗留的 StandaloneInputModule 换成 InputSystemUIInputModule
    ///    （纯新输入模式下旧模块每帧抛 InvalidOperationException）。
    ///
    /// 注意用 sceneLoaded 而不是 RuntimeInitializeOnLoadMethod —— 后者只在应用启动时跑一次，
    /// LoadScene 切场景不会再触发。
    /// </summary>
    public static class SimplePinballEntry
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "PinBallGame") return;

            FixEventSystem();

            if (Object.FindAnyObjectByType<SimplePinballReturn>() != null) return;
            var go = new GameObject("PinballReturnHandler");
            go.AddComponent<SimplePinballReturn>();
        }

        static void FixEventSystem()
        {
            var eventSystem = Object.FindAnyObjectByType<EventSystem>();

#if ENABLE_INPUT_SYSTEM
            if (eventSystem == null)
            {
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                return;
            }

            var legacy = eventSystem.GetComponent<StandaloneInputModule>();
            if (legacy != null)
            {
                legacy.enabled = false;
                Object.Destroy(legacy);
            }

            if (eventSystem.GetComponent<InputSystemUIInputModule>() == null)
            {
                eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
            }
#endif
        }
    }
}
