using System.Collections.Generic;
using System.IO;
using Game2048.Game;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game2048.EditorTools
{
    /// <summary>
    /// 首次打开工程时自动完成两件事：
    /// 1. 把 PlayerSettings 配成竖屏手机游戏（方向、包名、产品名、最低 API）；
    /// 2. 生成 Assets/Scenes/Main.unity 并加入 Build Settings。
    ///
    /// 之后随时可以从菜单「2048」里重新执行。
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        const string SceneFolder = "Assets/Scenes";
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string ConfigKey = "SJY2048.MobileConfigured.v1";

        static ProjectSetup()
        {
            EditorApplication.delayCall += AutoRun;
        }

        static void AutoRun()
        {
            // 贴图风格换过一轮，先保证资源是最新的（只做一次，位置必须在提前返回之前）
            ForceReimportArtOnce();
            ReimportIconsOnce();
            ApplyAppIconOnce();
            SetupUrpOnce();
            UpgradePinballMaterialsOnce();

            bool configured = EditorPrefs.GetBool(ConfigKey, false);
            bool sceneExists = File.Exists(ScenePath);

            if (configured && sceneExists) return;

            // 首次打开时资源可能先于脚本导入，这里兜底把贴图与音频重新导入一次
            ReimportArtIfNeeded();
            ReimportAudioIfNeeded();

            if (!configured)
            {
                ApplyMobileSettings();
                EditorPrefs.SetBool(ConfigKey, true);
            }

            EnsureScene();
        }

        /// <summary>
        /// 贴图换过一轮风格后，强制重导一次，避免 Unity 沿用旧的导入缓存导致界面还是老样子。
        /// 用 EditorPrefs 标记，只做一次。
        /// </summary>
        static void ForceReimportArtOnce()
        {
            const string key = "SJY2048.ArtReimport.v3";
            if (EditorPrefs.GetBool(key, false)) return;
            EditorPrefs.SetBool(key, true);

            const string artFolder = "Assets/Resources/Art";
            if (!Directory.Exists(artFolder)) return;

            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { artFolder });
            for (int i = 0; i < guids.Length; i++)
            {
                AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guids[i]),
                    ImportAssetOptions.ForceUpdate);
            }

            Debug.Log("[2048] 已强制重新导入 " + guids.Length + " 张贴图。");
        }

        /// <summary>
        /// 图标贴图早先按默认压缩导入过，这里强制按新规则（无压缩）重导一次，
        /// 否则打包时会一直提示 "Compressed texture AppIcon is used as icon"。
        /// </summary>
        static void ReimportIconsOnce()
        {
            const string key = "SJY2048.IconReimport.v1";
            if (EditorPrefs.GetBool(key, false)) return;
            EditorPrefs.SetBool(key, true);

            string[] icons = { "Assets/AppIcon.png", "Assets/icon_bg.png", "Assets/icon_fg.png" };
            for (int i = 0; i < icons.Length; i++)
            {
                if (!File.Exists(icons[i])) continue;
                AssetDatabase.ImportAsset(icons[i], ImportAssetOptions.ForceUpdate);
            }

            Debug.Log("[2048] 已按无压缩规则重新导入图标贴图。");
        }

        /// <summary>导入弹球素材后把 Standard 材质转成 URP（只做一次）。</summary>
        static void UpgradePinballMaterialsOnce()
        {
            const string key = "SJY2048.PinballMaterials.v2";
            if (EditorPrefs.GetBool(key, false)) return;
            if (!Directory.Exists("Assets/PinballKit")) return;

            EditorPrefs.SetBool(key, true);
            PinballMaterialUpgrade.Upgrade();
        }

        /// <summary>首次自动把项目切到 URP 管线（只做一次）。</summary>
        static void SetupUrpOnce()
        {
            const string key = "SJY2048.UrpConfigured.v1";
            if (EditorPrefs.GetBool(key, false)) return;

            if (UrpSetup.IsConfigured)
            {
                EditorPrefs.SetBool(key, true);
                return;
            }

            try
            {
                UrpSetup.Setup();
                EditorPrefs.SetBool(key, true);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[2048] 自动启用 URP 失败，请手动执行菜单 2048 → 启用 URP 渲染管线：" + e.Message);
            }
        }

        /// <summary>把 Assets/AppIcon.png 配成 Android 应用图标（只做一次）。</summary>
        static void ApplyAppIconOnce()
        {
            const string key = "SJY2048.AppIcon.v3";
            if (EditorPrefs.GetBool(key, false)) return;

            var appIcon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/AppIcon.png");
            var bgLayer = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/icon_bg.png");
            var fgLayer = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/icon_fg.png");

            try
            {
                if (appIcon != null)
                {
                    PlayerSettings.SetIcons(NamedBuildTarget.Android, new[] { appIcon }, IconKind.Application);
                }

                // Android 8+ 的自适应图标：不同 Unity 版本枚举名不一样，
                // 这里按名字反射匹配（AdaptiveForeground / AdaptiveBackground 之类），找不到就跳过
                if (bgLayer != null && fgLayer != null)
                {
                    foreach (IconKind kind in System.Enum.GetValues(typeof(IconKind)))
                    {
                        string name = kind.ToString();
                        if (name.IndexOf("Adaptive", System.StringComparison.OrdinalIgnoreCase) < 0) continue;

                        bool isForeground = name.IndexOf("Fore", System.StringComparison.OrdinalIgnoreCase) >= 0;
                        bool isBackground = name.IndexOf("Back", System.StringComparison.OrdinalIgnoreCase) >= 0;

                        if (isForeground && !isBackground)
                        {
                            PlayerSettings.SetIcons(NamedBuildTarget.Android, new[] { fgLayer }, kind);
                        }
                        else if (isBackground && !isForeground)
                        {
                            PlayerSettings.SetIcons(NamedBuildTarget.Android, new[] { bgLayer }, kind);
                        }
                    }
                }

                EditorPrefs.SetBool(key, true);
                Debug.Log("[2048] 已设置应用图标（普通图标 + 自适应前景/背景层）。");
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[2048] 自动设置图标失败，请在 Player Settings > Icon 手动拖入 Assets 下的 AppIcon / icon_bg / icon_fg：" + e.Message);
            }
        }

        static void ReimportArtIfNeeded()
        {
            const string artFolder = "Assets/Resources/Art";
            if (!Directory.Exists(artFolder)) return;

            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { artFolder });
            var pending = new List<string>();

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer != null && importer.textureType != TextureImporterType.Sprite)
                {
                    pending.Add(path);
                }
            }

            if (pending.Count == 0) return;

            for (int i = 0; i < pending.Count; i++)
            {
                AssetDatabase.ImportAsset(pending[i], ImportAssetOptions.ForceUpdate);
            }

            Debug.Log("[2048] 已重新导入 " + pending.Count + " 张美术贴图为 Sprite。");
        }

        static void ReimportAudioIfNeeded()
        {
            const string audioFolder = "Assets/Resources/Audio";
            if (!Directory.Exists(audioFolder)) return;

            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { audioFolder });
            var pending = new List<string>();

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer == null) continue;

                var settings = importer.defaultSampleSettings;
                if (settings.compressionFormat != AudioCompressionFormat.Vorbis)
                {
                    pending.Add(path);
                }
            }

            if (pending.Count == 0) return;

            for (int i = 0; i < pending.Count; i++)
            {
                AssetDatabase.ImportAsset(pending[i], ImportAssetOptions.ForceUpdate);
            }

            Debug.Log("[2048] 已重新导入 " + pending.Count + " 个音频文件。");
        }

        [MenuItem("2048/应用手机打包设置并生成场景", false, 1)]
        public static void RunManual()
        {
            ApplyMobileSettings();
            EnsureScene();
            Debug.Log("[2048] 竖屏方向、包名 com.sjy.game2048 与场景已配置完成。");
        }

        [MenuItem("2048/刷新界面预览", false, 2)]
        public static void RefreshUiPreview()
        {
            var boot = Object.FindAnyObjectByType<GameBootstrap>();
            if (boot == null)
            {
                Debug.LogWarning("[2048] 场景里没有 Game Bootstrap，先执行「应用手机打包设置并生成场景」。");
                return;
            }

            boot.RebuildPreview();
            Debug.Log("[2048] 界面预览已重建。");
        }

        [MenuItem("2048/打开游戏场景", false, 3)]
        public static void OpenGameScene()
        {
            if (!File.Exists(ScenePath))
            {
                EnsureScene();
            }
            if (File.Exists(ScenePath))
            {
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }
        }

        static void ApplyMobileSettings()
        {
            PlayerSettings.companyName = "俊神";
            PlayerSettings.productName = "俊雨";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;

            try
            {
#if UNITY_2021_2_OR_NEWER
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.sjy.game2048");
#else
                PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.sjy.game2048");
#endif
            }
            catch (System.Exception)
            {
                // 未安装 Android 模块时这里可能抛异常：忽略即可，不影响出包
            }

            try
            {
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "com.junyu.game2048");
                PlayerSettings.iOS.targetOSVersionString = "12.0";
                PlayerSettings.iOS.appleEnableAutomaticSigning = false;
            }
            catch (System.Exception)
            {
                // 未安装 iOS 模块时忽略
            }

            // 最低 / 目标 API 交给 Unity 默认值（Unity 6 默认 API 26 + 最新 target），
            // 避免写死枚举值在新版本里被移除。
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// 生成入口场景。
        /// 注意：不能用 NewSceneMode.Additive —— 当编辑器停在一个未保存的 Untitled 场景时，
        /// Unity 会直接抛 "Cannot create a new scene additively with an untitled scene unsaved"。
        /// 所以这里改成：当前场景未保存就原地放对象再另存；已保存则新建一个。
        /// </summary>
        static void EnsureScene()
        {
            if (!Directory.Exists(SceneFolder))
            {
                Directory.CreateDirectory(SceneFolder);
                AssetDatabase.Refresh();
            }

            if (!File.Exists(ScenePath))
            {
                var active = SceneManager.GetActiveScene();

                if (string.IsNullOrEmpty(active.path))
                {
                    // 编辑器刚打开时就是这个未保存的空场景，直接拿来用最省事
                    CreateBootstrapObject();
                    EditorSceneManager.SaveScene(active, ScenePath);
                }
                else
                {
                    if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

                    var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                    CreateBootstrapObject();
                    EditorSceneManager.SaveScene(scene, ScenePath);
                }

                AssetDatabase.Refresh();
                Debug.Log("[2048] 已生成场景 " + ScenePath);
            }

            RegisterInBuildSettings();
        }

        static void CreateBootstrapObject()
        {
            // 用场景根对象遍历，避免 FindObjectOfType / FindAnyObjectByType 的版本差异
            var scene = SceneManager.GetActiveScene();
            var roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].GetComponent<GameBootstrap>() != null) return;
            }

            var go = new GameObject("Game Bootstrap");
            go.AddComponent<GameBootstrap>();
        }

        static void RegisterInBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            int index = scenes.FindIndex(s => s.path == ScenePath);

            if (index >= 0)
            {
                if (!scenes[index].enabled)
                {
                    scenes[index] = new EditorBuildSettingsScene(ScenePath, true);
                    EditorBuildSettings.scenes = scenes.ToArray();
                }
                return;
            }

            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
