using System.IO;
using Game2048.Game;
using Game2048.View;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Game2048.EditorTools
{
    /// <summary>
    /// 把界面离屏渲染成 PNG，便于在没有编辑器界面时检查视觉。
    /// 只在编辑器里用，不参与打包。
    /// </summary>
    public static class PreviewCapture
    {
        enum Mode
        {
            Game,
            Home,
            Paused,
            Settings
        }

        const int Width = 1080;
        const int Height = 2160;

        [MenuItem("2048/渲染界面预览图（游戏页）")]
        public static void CaptureMenu()
        {
            CaptureInternal(Path.GetFullPath("_review/unity_preview.png"), Mode.Game, Width, Height);
        }

        [MenuItem("2048/渲染界面预览图（首页）")]
        public static void CaptureHomeMenu()
        {
            CaptureInternal(Path.GetFullPath("_review/unity_home.png"), Mode.Home, Width, Height);
        }

        /// <summary>批处理入口：Unity.exe -executeMethod Game2048.EditorTools.PreviewCapture.CaptureBatch</summary>
        public static void CaptureBatch()
        {
            CaptureInternal(Path.GetFullPath("_review/unity_preview.png"), Mode.Game, Width, Height);
        }

        public static void CaptureHomeBatch()
        {
            CaptureInternal(Path.GetFullPath("_review/unity_home.png"), Mode.Home, Width, Height);
        }

        public static void CaptureAllBatch()
        {
            string stamp = System.DateTime.Now.ToString("MMdd_HHmmss");
            string dir = Path.GetFullPath("_review/captures");
            CaptureInternal(Path.Combine(dir, "game_" + stamp + ".png"), Mode.Game, Width, Height);
            CaptureInternal(Path.Combine(dir, "home_" + stamp + ".png"), Mode.Home, Width, Height);
            CaptureInternal(Path.Combine(dir, "paused_" + stamp + ".png"), Mode.Paused, Width, Height);
            CaptureInternal(Path.Combine(dir, "settings_" + stamp + ".png"), Mode.Settings, Width, Height);
            CaptureInternal(Path.Combine(dir, "phone_" + stamp + ".png"), Mode.Game, Width, 2400);
        }

        public static void Capture(string path)
        {
            CaptureInternal(path, Mode.Game, Width, Height);
        }

        static T FindPreview<T>() where T : Object
        {
            var all = Resources.FindObjectsOfTypeAll<T>();
            for (int i = 0; i < all.Length; i++)
            {
                var behaviour = all[i] as Component;
                if (behaviour != null && behaviour.gameObject.scene.IsValid()) return all[i];
            }
            return all.Length > 0 ? all[0] : null;
        }

        static void CaptureInternal(string path, Mode mode, int width, int height)
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.name != "Main")
            {
                EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
            }

            var boot = Object.FindAnyObjectByType<GameBootstrap>();
            if (boot == null)
            {
                var go = new GameObject("Game Bootstrap");
                boot = go.AddComponent<GameBootstrap>();
            }

            GameBootstrap.LayoutSizeOverride = new Vector2(width, height);
            boot.RebuildPreview();

            if (mode != Mode.Home) boot.PreparePreviewForCapture();

            if (mode == Mode.Paused)
            {
                var overlay = FindPreview<OverlayView>();
                Debug.Log("[Preview] overlay found=" + (overlay != null));
                if (overlay != null)
                {
                    overlay.PreviewShowPaused(792);
                    var cg = overlay.GetComponent<CanvasGroup>();
                    Debug.Log("[Preview] overlay children=" + overlay.transform.childCount
                        + " active=" + overlay.gameObject.activeInHierarchy
                        + " alpha=" + (cg != null ? cg.alpha : -1f));
                }
            }
            else if (mode == Mode.Settings)
            {
                var settings = FindPreview<SettingsPanel>();
                Debug.Log("[Preview] settings found=" + (settings != null));
                if (settings != null)
                {
                    settings.PreviewShow();
                    var cg = settings.GetComponent<CanvasGroup>();
                    Debug.Log("[Preview] settings children=" + settings.transform.childCount
                        + " active=" + settings.gameObject.activeInHierarchy
                        + " alpha=" + (cg != null ? cg.alpha : -1f));
                }
            }

            // 批处理模式下 Screen 只有 640x480，安全区会把整页压扁；预览时强制全屏。
            var safeGo = GameObject.Find("SafeArea");
            if (safeGo != null)
            {
                var safeRect = (RectTransform)safeGo.transform;
                safeRect.anchorMin = Vector2.zero;
                safeRect.anchorMax = Vector2.one;
                safeRect.offsetMin = Vector2.zero;
                safeRect.offsetMax = Vector2.zero;
                var fitter = safeGo.GetComponent<SafeAreaFitter>();
                if (fitter != null) fitter.enabled = false;
            }
            Canvas.ForceUpdateCanvases();

            var canvas = boot.GetComponentInChildren<Canvas>(true);
            if (canvas == null)
            {
                Debug.LogError("[Preview] Canvas not found");
                return;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(path));

            var camGo = new GameObject("PreviewCaptureCamera");
            camGo.hideFlags = HideFlags.DontSave;
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.orthographic = true;
            cam.orthographicSize = 10f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 200f;
            cam.transform.position = new Vector3(0f, 0f, -100f);
            cam.cullingMask = ~0;
            camGo.AddComponent<UniversalAdditionalCameraData>();

            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            rt.antiAliasing = 4;
            rt.Create();
            cam.targetTexture = rt;
            cam.aspect = width / (float)height;
            cam.rect = new Rect(0f, 0f, 1f, 1f);

            var previousCameras = Object.FindObjectsByType<Camera>();
            for (int i = 0; i < previousCameras.Length; i++)
            {
                if (previousCameras[i] != cam) previousCameras[i].enabled = false;
            }

            var scaler = canvas.GetComponent<CanvasScaler>();
            var previousMode = canvas.renderMode;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 10f;
            canvas.pixelPerfect = false;

            // 预览时不要用 Game 视图（640x480）的缩放，强制 1:1 铺满
            if (scaler != null) scaler.enabled = false;
            Canvas.ForceUpdateCanvases();
            canvas.scaleFactor = 1f;
            Canvas.ForceUpdateCanvases();

            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            RenderTexture.active = null;

            Debug.Log("[Preview] saved " + path + " canvas=" + canvas.GetComponent<RectTransform>().rect.size);

            Object.DestroyImmediate(tex);
            canvas.renderMode = previousMode;
            canvas.worldCamera = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(camGo);
            rt.Release();
            Object.DestroyImmediate(rt);

            for (int i = 0; i < previousCameras.Length; i++)
            {
                if (previousCameras[i] != null) previousCameras[i].enabled = true;
            }
        }
    }
}
