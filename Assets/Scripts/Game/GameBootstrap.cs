using System.Collections;
using Game2048.Controls;
using Game2048.Core;
using Game2048.View;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game2048.Game
{
    /// <summary>
    /// 程序入口。负责搭建相机、Canvas、风景背景、安全区与全部界面元素，
    /// 并把规则层和表现层连起来。
    ///
    /// 场景里挂了这个组件会正常启动；如果场景是空的，
    /// RuntimeInitializeOnLoadMethod 也会自动把游戏拉起来，不会出现白屏。
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class GameBootstrap : MonoBehaviour
    {
        static GameBootstrap _instance;

        GameObject _editorCamera;

        Canvas _canvas;
        RectTransform _canvasRect;
        RectTransform _content;
        RectTransform _homePage;
        HomeView _home;
        RectTransform _appNav;
        Coroutine _pageTransition;
        LayoutPlan _plan;
        float _lastCanvasHeight = -1f;

#if UNITY_EDITOR
        /// <summary>编辑器预览工具用：强制按某个画布尺寸排版（不参与打包）。</summary>
        public static Vector2? LayoutSizeOverride;
#endif

        GameBoard _board;
        BackgroundView _background;
        BackgroundView _homeBackground;
        BoardView _boardView;
        HudView _hud;
        OverlayView _overlay;
        SettingsPanel _settings;
        AudioManager _audio;
        SwipeDetector _swipe;
        GameController _controller;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBoot()
        {
            if (FindExisting() != null) return;
            var go = new GameObject("Game Bootstrap");
            go.AddComponent<GameBootstrap>();
        }

        static GameBootstrap FindExisting()
        {
            return FindFirst<GameBootstrap>();
        }

        /// <summary>Unity 2023 起 FindObjectOfType 已过时，这里统一走新 API。</summary>
        static T FindFirst<T>() where T : Object
        {
#if UNITY_2023_1_OR_NEWER
            return Object.FindAnyObjectByType<T>();
#else
            return Object.FindObjectOfType<T>();
#endif
        }

        void Awake()
        {
            if (_instance != null && _instance != this)
            {
                if (Application.isPlaying) Destroy(gameObject);
                else DestroyImmediate(gameObject);
                return;
            }
            _instance = this;

            ClearStalePreview();

            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            TryLockPortrait();

            SetupCamera();
            SetupCanvas();
            BuildUi();
            HookUpGame();

            // 编辑器里预览时，把生成的层级全部标记为不保存，
            // 免得它们被写进场景文件、下次打开变成一堆重复对象。
            if (!Application.isPlaying)
            {
                MarkEditorPreview();
            }
            else
            {
                HookPinballEntry();
                ShowHomePage();
            }
        }

        void OnDestroy()
        {
            if (_instance == this) _instance = null;
            if (Application.isPlaying) return;
            if (_editorCamera != null) DestroyImmediate(_editorCamera);
        }

        void MarkEditorPreview()
        {
            if (_canvas != null) MarkDontSave(_canvas.gameObject);
            if (_editorCamera != null) MarkDontSave(_editorCamera);
        }

        static void MarkDontSave(GameObject go)
        {
            if (go == null) return;
            go.hideFlags = HideFlags.DontSave;
            var t = go.transform;
            for (int i = 0; i < t.childCount; i++)
            {
                MarkDontSave(t.GetChild(i).gameObject);
            }
        }

        static void TryLockPortrait()
        {
            if (Application.isEditor) return;
            Screen.orientation = ScreenOrientation.Portrait;
        }

        // ------------------------------------------------------------------ 环境

        void SetupCamera()
        {
            var camera = Camera.main;
            if (camera == null)
            {
                var go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                camera = go.AddComponent<Camera>();
                if (!Application.isPlaying) _editorCamera = go;
            }

            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.12f, 0.11f, 0.09f, 1f);
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.transform.position = new Vector3(0f, 0f, -10f);

            if (FindFirst<AudioListener>() == null)
            {
                camera.gameObject.AddComponent<AudioListener>();
            }
        }

        void SetupCanvas()
        {
            var canvasGo = new GameObject("UI Canvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);

            _canvas = canvasGo.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.pixelPerfect = false;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0f;
            scaler.referencePixelsPerUnit = 100f;

            _canvasRect = canvasGo.GetComponent<RectTransform>();

            if (canvasGo.GetComponent<GraphicRaycaster>() == null)
            {
                canvasGo.AddComponent<GraphicRaycaster>();
            }

            SetupEventSystem();
        }

        void SetupEventSystem()
        {
            if (FindFirst<EventSystem>() != null) return;

            var go = new GameObject("EventSystem", typeof(EventSystem));
            go.transform.SetParent(transform, false);
            if (!Application.isPlaying) go.hideFlags = HideFlags.DontSave;

#if ENABLE_INPUT_SYSTEM
            // 直接写类型而不是反射：反射拿不到程序集时会静默退回旧的 StandaloneInputModule，
            // 在纯新输入模式下它不工作，导致 EventSystem 没有 inputModule、所有按钮失效。
            go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }

        // ------------------------------------------------------------------ 界面

        void BuildUi()
        {
            Canvas.ForceUpdateCanvases();

            float width = _canvasRect.rect.width;
            float height = _canvasRect.rect.height;

#if UNITY_EDITOR
            if (LayoutSizeOverride.HasValue)
            {
                width = LayoutSizeOverride.Value.x;
                height = LayoutSizeOverride.Value.y;
            }
            else
#endif
            if (width <= 1f || height <= 1f)
            {
                // CanvasScaler 尚未算出缩放时，按屏幕比例推一个等价尺寸
                width = 1080f;
                float aspect = Screen.height / (float)Mathf.Max(1, Screen.width);
                height = Mathf.Max(1080f, 1080f * aspect);
            }
            _lastCanvasHeight = height;

            // 框架首页背景：固定一张，不参与游戏内的风景轮换
            var homeBgGo = new GameObject("HomeBackground", typeof(RectTransform));
            homeBgGo.transform.SetParent(_canvasRect, false);
            _homeBackground = homeBgGo.AddComponent<BackgroundView>();
            _homeBackground.Build(_canvasRect, ArtLibrary.HomeBackground);

            // 游戏内背景：6 张风景按进度切换
            var backgroundGo = new GameObject("GameBackground", typeof(RectTransform));
            backgroundGo.transform.SetParent(_canvasRect, false);
            _background = backgroundGo.AddComponent<BackgroundView>();
            _background.Build(_canvasRect);

            // 安全区容器
            var safe = UiFactory.Fill("SafeArea", _canvasRect);
            safe.gameObject.AddComponent<SafeAreaFitter>();

            _plan = LayoutPlan.Compute(width, height);

            // 合集首页
            _homePage = UiFactory.Create("HomePage", safe);
            _homePage.anchorMin = new Vector2(0.5f, 0.5f);
            _homePage.anchorMax = new Vector2(0.5f, 0.5f);
            _homePage.pivot = new Vector2(0.5f, 0.5f);
            _homePage.sizeDelta = new Vector2(_plan.ContentWidth, height);
            _homePage.anchoredPosition = Vector2.zero;

            _homePage.gameObject.AddComponent<CanvasGroup>();

            _home = _homePage.gameObject.AddComponent<HomeView>();
            _home.Build(_homePage, _plan);

            // 游戏页
            _content = UiFactory.Create("GamePage", safe);
            _content.anchorMin = new Vector2(0.5f, 0.5f);
            _content.anchorMax = new Vector2(0.5f, 0.5f);
            _content.pivot = new Vector2(0.5f, 0.5f);
            _content.sizeDelta = new Vector2(_plan.ContentWidth, _plan.ContentHeight);
            _content.anchoredPosition = Vector2.zero;
            _content.gameObject.AddComponent<CanvasGroup>();

            _hud = _content.gameObject.AddComponent<HudView>();
            _hud.Build(_content, _plan);

            var boardGo = new GameObject("Board", typeof(RectTransform));
            boardGo.transform.SetParent(_content, false);
            _boardView = boardGo.AddComponent<BoardView>();
            _boardView.Build(_plan.Board, 0f, _plan.BoardY);

            // App 级导航（返回）：浮在页面之上、弹窗之下，属于整个框架而不是某个游戏页
            float navSize = _plan.TopBarHeight * 0.70f;
            float sideMargin = width * 0.032f;

            _appNav = UiFactory.Create("AppNav", safe);
            _appNav.anchorMin = new Vector2(0f, 1f);
            _appNav.anchorMax = new Vector2(0f, 1f);
            _appNav.pivot = new Vector2(0f, 0.5f);
            // 和顶栏同心：左侧稍微留白
            _appNav.anchoredPosition = new Vector2(sideMargin, -(_plan.TopBarY + _plan.TopBarHeight * 0.5f));
            _appNav.sizeDelta = new Vector2(navSize, navSize);

            var navImage = UiFactory.AddImage(_appNav, ArtLibrary.BtnBack, Color.white, false);
            navImage.raycastTarget = true;
            var navButton = _appNav.gameObject.AddComponent<Button>();
            navButton.targetGraphic = navImage;
            navButton.onClick.AddListener(OnNavBack);
            UiFactory.HookClickSound(navButton);

            // 弹窗层
            var overlayGo = new GameObject("Overlay", typeof(RectTransform));
            _overlay = overlayGo.AddComponent<OverlayView>();
            _overlay.Build(_canvasRect, _plan);

            // 设置面板层
            var settingsGo = new GameObject("Settings", typeof(RectTransform));
            _settings = settingsGo.AddComponent<SettingsPanel>();
            _settings.Build(_canvasRect, _plan);

            // 声音与输入只在运行时创建，避免往场景对象上挂组件
            if (Application.isPlaying)
            {
                PurgeComponent<AudioManager>();
                PurgeComponent<SwipeDetector>();
                _audio = gameObject.AddComponent<AudioManager>();
                _swipe = gameObject.AddComponent<SwipeDetector>();
            }
        }

        void Start()
        {
            // 从弹球场景切回来时，黑洞可能把 timeScale 留在 0.5
            Time.timeScale = 1f;

            if (!Application.isPlaying) return;

            var raycaster = _canvas != null ? _canvas.GetComponent<GraphicRaycaster>() : null;
            var eventSystem = FindFirst<EventSystem>();
            int buttons = GetComponentsInChildren<Button>(true).Length;

            Debug.Log(string.Format(
                "[2048] 界面自检 Canvas={0} Raycaster={1} EventSystem={2} InputModule={3} 按钮数={4} 画布尺寸={5}",
                _canvas != null,
                raycaster != null && raycaster.enabled,
                eventSystem != null,
                eventSystem != null && eventSystem.GetComponent<UnityEngine.EventSystems.BaseInputModule>() != null,
                buttons,
                _canvasRect != null ? _canvasRect.rect.size.ToString() : "null"));
        }

        void HookUpGame()
        {
            if (!Application.isPlaying)
            {
                BuildEditorPreview();
                return;
            }

            _board = new GameBoard();

            // 场景里可能残留旧版本留下的空组件，先清掉再建，避免出现两个实例
            PurgeComponent<GameController>();

            _controller = gameObject.AddComponent<GameController>();
            _controller.Initialize(_board, _boardView, _hud, _overlay, _settings, _background, _audio, _swipe);
            _controller.BackToHome += ShowHomePage;

            if (_home != null) _home.Play2048Clicked += ShowGamePage;
        }

        void HookPinballEntry()
        {
            if (_home != null) _home.PlayPinballClicked += EnterSimplePinball;
        }

        /// <summary>进入 SimplePinball 的独立场景（MIT 许可的那套完整弹球）。</summary>
        void EnterSimplePinball()
        {
            if (_controller != null) _controller.ExitToHome();
            UnityEngine.SceneManagement.SceneManager.LoadScene("PinBallGame");
        }

        void OnNavBack()
        {
            if (_controller != null) _controller.GoBack();
            else ShowHomePage();
        }

#if UNITY_EDITOR
        /// <summary>
        /// 编辑器预览工具用：直接切到游戏页并摆一个演示局面，
        /// 方便把界面渲染成图片检查视觉（不参与打包）。
        /// </summary>
        public void PreparePreviewForCapture()
        {
            if (_canvas == null) RebuildPreview();

            if (_homePage != null) _homePage.gameObject.SetActive(false);
            if (_content != null)
            {
                _content.gameObject.SetActive(true);
                _content.anchoredPosition = Vector2.zero;
                var group = _content.GetComponent<CanvasGroup>();
                if (group != null) group.alpha = 1f;
            }
            if (_homeBackground != null) _homeBackground.gameObject.SetActive(false);
            if (_background != null) _background.gameObject.SetActive(true);
            if (_appNav != null) _appNav.gameObject.SetActive(true);

            var demo = new GameBoard();
            demo.LoadValues(new[]
            {
                4, 2, 16, 2,
                0, 0, 4, 128,
                0, 0, 0, 4,
                0, 0, 2, 0
            }, 792);

            if (_boardView != null) _boardView.SyncAll(demo);
            if (_hud != null)
            {
                _hud.SetScore(792, 792, false);
                _hud.SetTime(91f);
            }
        }
#endif

        /// <summary>编辑器里强制重建整套界面（改完代码/贴图后不用等域重载）。</summary>
        public void RebuildPreview()
        {
            if (Application.isPlaying) return;

            ClearStalePreview();
            SetupCamera();
            SetupCanvas();
            BuildUi();
            MarkEditorPreview();
            ShowHomePage();
        }

        public void ShowHomePage()
        {
            ShowPage(false, false);
        }

        public void ShowGamePage()
        {
            ShowPage(true, true);
        }

        void ShowPage(bool toGame, bool animate)
        {
            var from = toGame ? _homePage : _content;
            var to = toGame ? _content : _homePage;
            if (from == null || to == null) return;

            // 关键：目标页必须先激活，否则页内组件启动协程会报
            // "Coroutine couldn't be started because the game object ... is inactive"
            to.gameObject.SetActive(true);

            if (_homeBackground != null) _homeBackground.gameObject.SetActive(!toGame);
            if (_background != null) _background.gameObject.SetActive(toGame);
            if (_appNav != null) _appNav.gameObject.SetActive(toGame);

            if (!toGame && _home != null) _home.UpdateBest(SaveSystem.BestScore);

            if (_pageTransition != null)
            {
                StopCoroutine(_pageTransition);
                _pageTransition = null;
            }

            // 控制器逻辑放在页面激活之后，入场动画才能正常播放
            if (_controller != null)
            {
                if (toGame) _controller.EnterGame();
                else _controller.ExitToHome();
            }

            if (!animate)
            {
                from.gameObject.SetActive(false);
                SetGroupAlpha(from, 0f);
                to.gameObject.SetActive(true);
                SetGroupAlpha(to, 1f);
                to.anchoredPosition = Vector2.zero;
                from.anchoredPosition = Vector2.zero;
                return;
            }

            _pageTransition = StartCoroutine(PageTransition(from, to));
        }

        static void SetGroupAlpha(RectTransform target, float alpha)
        {
            var group = target.GetComponent<CanvasGroup>();
            if (group != null) group.alpha = alpha;
        }

        IEnumerator PageTransition(RectTransform from, RectTransform to)
        {
            var fromGroup = from.GetComponent<CanvasGroup>();
            var toGroup = to.GetComponent<CanvasGroup>();
            if (fromGroup == null || toGroup == null)
            {
                from.gameObject.SetActive(false);
                to.gameObject.SetActive(true);
                yield break;
            }

            to.gameObject.SetActive(true);
            toGroup.alpha = 0f;

            Vector2 fromHome = Vector2.zero;
            Vector2 toHome = Vector2.zero;
            Vector2 toStart = toHome + new Vector2(0f, -64f);

            to.anchoredPosition = toStart;

            float duration = 0.34f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(elapsed / duration);
                float e = 1f - Mathf.Pow(1f - k, 3f);

                fromGroup.alpha = 1f - e;
                from.anchoredPosition = fromHome + new Vector2(0f, 44f * e);

                toGroup.alpha = e;
                to.anchoredPosition = Vector2.Lerp(toStart, toHome, e);
                yield return null;
            }

            fromGroup.alpha = 0f;
            from.anchoredPosition = fromHome;
            from.gameObject.SetActive(false);

            toGroup.alpha = 1f;
            to.anchoredPosition = toHome;
            _pageTransition = null;
        }

        void PurgeComponent<T>() where T : Component
        {
            var items = GetComponents<T>();
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i] != null) Destroy(items[i]);
            }
        }

        /// <summary>
        /// 编辑器里不跑游戏逻辑，只摆一个演示局面，
        /// 这样打开工程切到 Game 视图就能看到完整的 2048 界面。
        /// </summary>
        void BuildEditorPreview()
        {
            // 编辑器里默认停在首页，能看到合集的整体样子
            ShowHomePage();
        }

        /// <summary>脚本重新加载时把上一次预览留下的对象清掉，避免越堆越多。</summary>
        void ClearStalePreview()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i).gameObject;
                if (child.name != "UI Canvas" && child.name != "EventSystem") continue;

                // 必须立即销毁：延迟销毁会让后面的 FindAnyObjectByType 找到“待销毁”的旧对象，
                // 从而跳过创建新的 EventSystem，导致所有按钮失效（棋盘滑动是轮询输入，不受影响）。
                DestroyImmediate(child);
            }
        }

        // ------------------------------------------------------------------ 自适应

        void LateUpdate()
        {
            if (_canvasRect == null || _content == null) return;

            float height = _canvasRect.rect.height;
            if (Mathf.Abs(height - _lastCanvasHeight) < 0.5f) return;

            _lastCanvasHeight = height;

            // 窗口或屏幕比例变化时整体缩放内容，保证不溢出
            float scale = Mathf.Min(1f, height / Mathf.Max(1f, _plan.ContentHeight));
            _content.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
