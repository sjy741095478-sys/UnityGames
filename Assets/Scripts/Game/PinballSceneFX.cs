using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Game2048.View;

namespace Game2048.Game
{
    /// <summary>
    /// 给 PinballKit 的弹球场景注入后处理与补光，只为让画面别那么平。
    /// 挂 sceneLoaded 而不是 RuntimeInitializeOnLoadMethod —— 后者只在启动时跑一次。
    /// </summary>
    public static class PinballSceneFX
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

            BootLog.Clear();

            Guard(ForceCameraPostProcessing, "postfx");
            Guard(SetupCamera, "camera");
            Guard(CenterOnPlayfield, "center");
            Guard(ApplyPlayfieldTexture, "playfield");
            Guard(AddVolume, "volume");
            Guard(EnsureLighting, "lighting");
            Guard(BoostEmissive, "emissive");
            Guard(ApplyPartTextures, "parts");
            Guard(FixTextMeshProFonts, "tmp");
            Guard(EnsureSceneManager, "sceneManager");
            Guard(StartViewportGuard, "guard");

            if (Object.FindAnyObjectByType<PinballBallKeeperInstaller>() == null)
            {
                new GameObject("BallKeeperInstaller").AddComponent<PinballBallKeeperInstaller>();
            }

            if (Object.FindAnyObjectByType<PinballLaunchHint>() == null)
            {
                new GameObject("LaunchHint").AddComponent<PinballLaunchHint>();
            }

            if (Object.FindAnyObjectByType<PinballScoreFx>() == null)
            {
                new GameObject("ScoreFx").AddComponent<PinballScoreFx>();
            }

            if (Object.FindAnyObjectByType<PinballSfx>() == null)
            {
                new GameObject("PinballSfx").AddComponent<PinballSfx>();
            }

            if (Object.FindAnyObjectByType<ParticlePool>() == null)
            {
                new GameObject("ParticlePool").AddComponent<ParticlePool>();
            }

            if (Object.FindAnyObjectByType<PinballTargets>() == null)
            {
                new GameObject("FieldTargets").AddComponent<PinballTargets>();
            }

            CreateBackButton();
        }

        /// <summary>
        /// 把 PinballKit 自带的旧 HUD（SCORE / NEXT 那块底板）整个收起来。
        /// 文字虽然隐藏了，但它们的背景 Image 还留在左上角，和新的霓虹风格不搭。
        /// 只保留我们自己创建的那几个界面对象。
        /// </summary>
        public static void HideLegacyHud()
        {
            var canvas = FindRootCanvas();
            if (canvas == null) return;

            var keep = new System.Collections.Generic.HashSet<string>
            {
                "PinballBackButton", "GoalPanel", "ResultPanel", "FlashLabel",
                "BigScore", "ComboLabel", "LaunchHintText"
            };

            var children = canvas.transform;
            for (int i = children.childCount - 1; i >= 0; i--)
            {
                var child = children.GetChild(i);
                if (child == null) continue;
                if (keep.Contains(child.name)) continue;

                child.gameObject.SetActive(false);
            }
        }

        /// <summary>取排序最高的根 Canvas；场景里有嵌套 Canvas 时不能用 FindAnyObjectByType。</summary>
        public static Canvas FindRootCanvas()
        {
            var all = Object.FindObjectsByType<Canvas>();
            Canvas best = null;

            for (int i = 0; i < all.Length; i++)
            {
                var c = all[i];
                if (c == null) continue;

                if (c.transform.parent != null &&
                    c.transform.parent.GetComponentInParent<Canvas>() != null) continue;

                if (best == null || c.sortingOrder > best.sortingOrder) best = c;
            }

            if (best == null && all.Length > 0) best = all[0];
            return best;
        }

        /// <summary>左上角返回按钮：点一下回合集首页。</summary>
        static void CreateBackButton()
        {
            var canvas = FindRootCanvas();
            if (canvas == null) return;

            float ui = canvas.scaleFactor > 0.01f ? Mathf.Clamp(1f / canvas.scaleFactor, 1f, 3f) : 1f;

            var go = new GameObject("PinballBackButton", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(canvas.transform, false);
            go.transform.SetAsLastSibling();

            var rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(90f * ui, -80f * ui);
            rect.sizeDelta = new Vector2(130f * ui, 130f * ui);

            var image = go.GetComponent<Image>();
            var icon = Game2048.View.ArtLibrary.BtnBack;
            if (icon != null)
            {
                image.sprite = icon;
                image.color = Color.white;
            }
            else
            {
                // 贴图导入类型被重置时 sprite 为 null，Image 会显示成白块，退化成蓝底圆角
                image.color = new Color(0.16f, 0.52f, 1f, 0.95f);
            }

            var btn = go.GetComponent<Button>();
            btn.onClick.AddListener(() => { Time.timeScale = 1f; SceneManager.LoadScene("Main"); });

            var labelGo = new GameObject("Arrow", typeof(RectTransform), typeof(Text));
            labelGo.transform.SetParent(go.transform, false);
            var labelRect = (RectTransform)labelGo.transform;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            var label = labelGo.GetComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 60;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = Color.white;
            label.text = "←";
            label.raycastTarget = false;
        }

        /// <summary>
        /// 给缓冲器贴发光环、给墙贴金属板纹，让台面部件不再是一坨纯色。
        /// </summary>
        static void ApplyPartTextures()
        {
            var ring = Resources.Load<Sprite>("Art/ring");
            var wall = Resources.Load<Sprite>("Art/wall");

            var renderers = Object.FindObjectsByType<MeshRenderer>();
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r == null) continue;

                string n = r.gameObject.name.ToLowerInvariant();
                var mat = r.material;
                if (mat == null) continue;

                // 台面本身跳过（"Mesa Pinball" 里的 pin 会误判成缓冲器）
                if (n.Contains("mesa") || n.Contains("playfield") || n.Contains("board")) continue;

                bool isBumper = n.Contains("bumper") || n.Contains("buffer") || n.Contains("gati");
                bool isWall = n.Contains("wall") || n.Contains("parede") || n.Contains("border");

                if (isBumper && ring != null && mat.HasProperty("_BaseMap"))
                {
                    mat.SetTexture("_BaseMap", ring.texture);
                    if (mat.HasProperty("_EmissionMap")) mat.SetTexture("_EmissionMap", ring.texture);
                    mat.EnableKeyword("_EMISSION");
                    if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", new Color(0.3f, 0.9f, 1f));
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
                }
                else if (isWall && wall != null && mat.HasProperty("_BaseMap"))
                {
                    mat.SetTexture("_BaseMap", wall.texture);
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.55f, 0.6f, 0.75f));
                    mat.SetTextureScale("_BaseMap", new Vector2(2f, 2f));
                }
            }
        }

        /// <summary>
        /// 只给球一点点自发光，其余部件保持原色——
        /// 之前给墙/柱/挡板按材质名上色，葡萄牙语材质名匹配不上，反而把台面染得五颜六色。
        /// </summary>
        static void BoostEmissive()
        {
            var renderers = Object.FindObjectsByType<MeshRenderer>();
            for (int i = 0; i < renderers.Length; i++)
            {
                var mats = renderers[i].sharedMaterials;
                if (mats == null) continue;

                for (int j = 0; j < mats.Length; j++)
                {
                    var mat = mats[j];
                    if (mat == null || mat.shader == null) continue;
                    if (!mat.shader.name.Contains("Universal")) continue;

                    string n = mat.name.ToLowerInvariant();
                    if (!n.Contains("ball") && !n.Contains("bola")) continue;

                    mat.EnableKeyword("_EMISSION");
                    if (mat.HasProperty("_EmissionColor"))
                        mat.SetColor("_EmissionColor", new Color(1f, 0.98f, 0.92f) * 0.45f);
                }
            }
        }

        /// <summary>场景里没有 MySceneManager，GameMaster 结束时调用它会空引用，这里补一个。</summary>
        static void EnsureSceneManager()
        {
            if (Object.FindAnyObjectByType<MySceneManager>() != null) return;

            var go = new GameObject("RuntimeSceneManager");
            go.AddComponent<MySceneManager>();
        }

        /// <summary>旧项目的 TMP 字体资源已经删了，这里把缺字体的文本指回默认字体，避免满屏乱码。</summary>
        static void FixTextMeshProFonts()
        {
            var fallback = TMPro.TMP_Settings.defaultFontAsset;
            if (fallback == null) return;

            var texts = Object.FindObjectsByType<TMPro.TMP_Text>(FindObjectsInactive.Include);
            for (int i = 0; i < texts.Length; i++)
            {
                var text = texts[i];
                if (text == null || text.font != null) continue;
                text.font = fallback;
            }
        }

        /// <summary>给台面贴图案：把纯色底板换成带发光轨道的贴图，观感差别最大的一步。</summary>
        /// <summary>启动自检记录：屏幕上会显示每一步是否跑成功，方便一次定位问题。</summary>
        public static readonly System.Collections.Generic.List<string> BootLog =
            new System.Collections.Generic.List<string>();

        static void Guard(System.Action action, string label)
        {
            try
            {
                action();
                BootLog.Add(label + ": ok");
            }
            catch (System.Exception e)
            {
                BootLog.Add(label + ": FAIL " + e.Message);
                Debug.LogWarning("[Pinball] 步骤 " + label + " 失败：" + e.Message);
            }
        }

        static void StartViewportGuard()
        {
            if (Object.FindAnyObjectByType<PinballViewportGuard>() != null) return;
            new GameObject("ViewportGuard").AddComponent<PinballViewportGuard>();
        }

        /// <summary>
        /// 把台面中心投影到屏幕正中心：
        /// 反复读 WorldToViewportPoint 的偏差并反向平移相机，几次迭代就能精确居中。
        /// </summary>
        static void CenterOnPlayfield()
        {
            var cam = Camera.main;
            if (cam == null || cam.orthographic) return;

            var mesa = GameObject.Find("Mesa Pinball");
            if (mesa == null) return;

            var renderers = mesa.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                bounds.Encapsulate(renderers[i].bounds);
            }

            Vector3 center = bounds.center;

            for (int iteration = 0; iteration < 6; iteration++)
            {
                Vector3 vp = cam.WorldToViewportPoint(center);
                float dx = vp.x - 0.5f;
                float dy = vp.y - 0.5f;

                if (Mathf.Abs(dx) < 0.004f && Mathf.Abs(dy) < 0.004f) break;

                float dist = Vector3.Distance(cam.transform.position, center);
                float halfH = dist * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
                float halfW = halfH * cam.aspect;

                cam.transform.position += cam.transform.right * (dx * 2f * halfW);
                cam.transform.position += cam.transform.up * (dy * 2f * halfH);
            }

            // 台面左侧会露出清屏色，把相机整体右推一点，让画面左移补上
            {
                float dist = Vector3.Distance(cam.transform.position, center);
                float halfW = dist * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * cam.aspect;
                cam.transform.position += cam.transform.right * (halfW * 0.09f);
            }
        }

        static void ApplyPlayfieldTexture()
        {
            var sprite = Resources.Load<Sprite>("Art/playfield");
            Texture2D tex = sprite != null ? sprite.texture : Resources.Load<Texture2D>("Art/playfield");
            if (tex == null) return;

            var mesa = GameObject.Find("Mesa Pinball");
            if (mesa == null) return;

            // 只给"底板"贴图：子物体里的挡板、柱子、目标是独立部件，
            // 一起贴会让它们和台面糊成一片，等于消失。
            var targets = new System.Collections.Generic.List<MeshRenderer>();

            var self = mesa.GetComponent<MeshRenderer>();
            if (self != null) targets.Add(self);

            if (targets.Count == 0)
            {
                var children = mesa.GetComponentsInChildren<MeshRenderer>();
                for (int i = 0; i < children.Length; i++)
                {
                    var n = children[i].gameObject.name.ToLowerInvariant();
                    if (n.Contains("base") || n.Contains("piso") || n.Contains("floor") ||
                        n.Contains("mesa") || n.Contains("playfield"))
                    {
                        targets.Add(children[i]);
                    }
                }
            }

            for (int i = 0; i < targets.Count; i++)
            {
                var mat = targets[i].material;
                if (mat == null || !mat.HasProperty("_BaseMap")) continue;

                mat.SetTexture("_BaseMap", tex);

                // 图案整体偏右：横向左移 + 纵向只取上方 94%（顺带裁掉右下角水印）
                const float textureShiftX = -0.03f;
                const float textureScaleY = 0.94f;
                mat.SetTextureScale("_BaseMap", new Vector2(1f, textureScaleY));
                mat.SetTextureOffset("_BaseMap", new Vector2(textureShiftX, 1f - textureScaleY));
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.68f, 0.68f, 0.76f));

                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", new Color(0.14f, 0.2f, 0.26f));
                if (mat.HasProperty("_EmissionMap")) mat.SetTexture("_EmissionMap", tex);
            }
        }

        /// <summary>改透视相机：正交视角没有纵深，弹球机需要一点透视才像"机器"。</summary>
        static void SetupCamera()
        {
            var cam = Camera.main;
            if (cam == null) return;

            cam.rect = new Rect(0f, 0f, 1f, 1f);

            // 台面是竖长条，左右会露出清屏色；统一成深蓝紫，和台面同一色系
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.035f, 0.04f, 0.085f);

            if (cam.orthographic)
            {
                cam.orthographic = false;
                cam.fieldOfView = 42f;
                // 往后拉一点，保证台面完整入画
                cam.transform.position -= cam.transform.forward * 1.5f;
            }
        }

        /// <summary>
        /// 统一色相：原台面同时有紫、蓝、绿、粉、橙，色相杂乱显得廉价。
        /// 往蓝紫压、降饱和、稍压暗，保留明暗层次但视觉统一。
        /// </summary>
        static void UnifyPalette()
        {
            var renderers = Object.FindObjectsByType<MeshRenderer>();
            var touched = new System.Collections.Generic.HashSet<Material>();

            for (int i = 0; i < renderers.Length; i++)
            {
                var mats = renderers[i].sharedMaterials;
                if (mats == null) continue;

                for (int j = 0; j < mats.Length; j++)
                {
                    var mat = mats[j];
                    if (mat == null || mat.shader == null) continue;
                    if (!mat.shader.name.Contains("Universal")) continue;

                    string n = mat.name.ToLowerInvariant();
                    if (n.Contains("ball") || n.Contains("bola")) continue;
                    if (!touched.Add(mat)) continue;

                    if (!mat.HasProperty("_BaseColor")) continue;

                    Color c = mat.GetColor("_BaseColor");
                    if (c.a < 0.05f) continue;

                    float h, sat, v;
                    Color.RGBToHSV(c, out h, out sat, out v);

                    h = Mathf.Lerp(h, 0.68f, 0.72f);
                    sat = Mathf.Clamp(sat * 0.52f, 0.12f, 0.55f);
                    v = Mathf.Clamp(v * 0.88f, 0.12f, 0.72f);

                    mat.SetColor("_BaseColor", Color.HSVToRGB(h, sat, v));
                }
            }
        }

        /// <summary>URP 相机默认不启用后处理，不打开的话 Volume 完全不生效。</summary>
        static void ForceCameraPostProcessing()
        {
            var cameras = Object.FindObjectsByType<Camera>();
            for (int i = 0; i < cameras.Length; i++)
            {
                var cam = cameras[i];
                if (cam == null) continue;

                var data = cam.GetComponent<UniversalAdditionalCameraData>();
                if (data == null) data = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();

                data.renderPostProcessing = true;
                data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                data.antialiasingQuality = AntialiasingQuality.High;
            }
        }

        static void AddVolume()
        {
            var existing = Object.FindObjectsByType<Volume>();
            for (int i = 0; i < existing.Length; i++)
            {
                if (existing[i] != null && existing[i].gameObject.name == "PinballPostFX") return;
            }

            var go = new GameObject("PinballPostFX");

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();

            var tonemapping = profile.Add<Tonemapping>(true);
            tonemapping.mode.overrideState = true;
            tonemapping.mode.value = TonemappingMode.ACES;

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 0.75f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 1.25f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.76f;

            var color = profile.Add<ColorAdjustments>(true);
            color.contrast.overrideState = true;
            color.contrast.value = 16f;
            color.saturation.overrideState = true;
            color.saturation.value = 12f;
            color.postExposure.overrideState = true;
            color.postExposure.value = 0.2f;

            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.overrideState = true;
            vignette.intensity.value = 0.35f;
            vignette.smoothness.overrideState = true;
            vignette.smoothness.value = 0.45f;

            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 20f;
            volume.profile = profile;
        }

        static void EnsureLighting()
        {
            if (GameObject.Find("PinballKeyLight") != null) return;

            var lights = Object.FindObjectsByType<Light>();
            if (lights != null && lights.Length >= 6) return;

            var keyGo = new GameObject("PinballKeyLight");
            var key = keyGo.AddComponent<Light>();
            key.type = LightType.Directional;
            key.intensity = 2.1f;
            key.color = new Color(0.82f, 0.88f, 1f);
            key.shadows = LightShadows.Soft;
            keyGo.transform.rotation = Quaternion.Euler(55f, -30f, 0f);

            var rimGo = new GameObject("PinballRimLight");
            var rim = rimGo.AddComponent<Light>();
            rim.type = LightType.Directional;
            rim.intensity = 0.9f;
            rim.color = new Color(1f, 0.4f, 0.72f);
            rim.shadows = LightShadows.None;
            rimGo.transform.rotation = Quaternion.Euler(15f, 150f, 0f);
        }
    }
}
