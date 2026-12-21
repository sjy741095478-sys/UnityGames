using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Game2048.Game
{
    /// <summary>
    /// 台面随机目标：开局在台面上随机放 3 个发光目标，球撞到就算完成。
    /// 全部撞完给奖励分。位置生成在台面自己的本地坐标系里，自动跟随台面倾斜。
    /// </summary>
    public sealed class PinballTargets : MonoBehaviour
    {
        public static PinballTargets Instance;

        public int Hit { get; private set; }
        public int Total { get { return _targets.Count; } }

        sealed class Target
        {
            public GameObject Go;
            public Light Glow;
            public bool Done;
            public float Spin;
        }

        readonly List<Target> _targets = new List<Target>();
        Rigidbody _ball;
        float _scanTimer;
        int _rounds;
        bool _cleared;

        static readonly Color[] Palette =
        {
            new Color(0.25f, 1f, 0.85f),
            new Color(1f, 0.72f, 0.2f),
            new Color(0.85f, 0.45f, 1f),
        };

        void Awake()
        {
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            StartCoroutine(Spawn());
        }

        IEnumerator Spawn()
        {
            // 等台面对象就绪
            yield return new WaitForSeconds(0.7f);

            Transform mesa = FindMesa();
            if (mesa == null)
            {
                yield break;
            }

            var used = new List<Vector3>(3);

            for (int i = 0; i < 3; i++)
            {
                Vector3 local = Vector3.zero;
                bool ok = false;

                for (int attempt = 0; attempt < 30 && !ok; attempt++)
                {
                    local = new Vector3(
                        Random.Range(-2.8f, 2.8f),
                        Random.Range(0.35f, 0.55f),
                        Random.Range(-5.5f, 2.5f));

                    ok = true;
                    for (int j = 0; j < used.Count; j++)
                    {
                        if ((used[j] - local).sqrMagnitude < 9f) { ok = false; break; }
                    }
                }

                used.Add(local);

                var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.name = "FieldTarget_" + i;
                go.transform.SetParent(mesa, false);
                go.transform.localPosition = local;
                go.transform.localScale = Vector3.one * 0.85f;

                var collider = go.GetComponent<Collider>();
                if (collider != null) Destroy(collider);

                var color = Palette[i % Palette.Length];
                go.GetComponent<Renderer>().material = MakeGlowMaterial(color);
                ApplyGemTexture(go);

                var glowGo = new GameObject("Glow");
                glowGo.transform.SetParent(go.transform, false);
                var glow = glowGo.AddComponent<Light>();
                glow.type = LightType.Point;
                glow.color = color;
                glow.intensity = 2.2f;
                glow.range = 4f;
                glow.shadows = LightShadows.None;

                _targets.Add(new Target { Go = go, Glow = glow, Spin = Random.Range(20f, 60f) });
            }
        }

        static Transform FindMesa()
        {
            var mesa = GameObject.Find("Mesa Pinball");
            if (mesa != null) return mesa.transform;

            var all = Object.FindObjectsByType<MeshRenderer>();
            for (int i = 0; i < all.Length; i++)
            {
                var n = all[i].gameObject.name.ToLowerInvariant();
                if (n.Contains("mesa") || n.Contains("playfield") || n.Contains("board"))
                    return all[i].transform;
            }
            return null;
        }

        static Sprite _gemSprite;
        static bool _gemLoaded;

        /// <summary>给目标贴能量宝石图（球面 UV，会自然包裹成一颗发光晶体）。</summary>
        static void ApplyGemTexture(GameObject go)
        {
            if (!_gemLoaded)
            {
                _gemLoaded = true;
                _gemSprite = Resources.Load<Sprite>("Art/gem");
            }

            if (_gemSprite == null) return;

            var mat = go.GetComponent<Renderer>().material;
            if (mat == null) return;

            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", _gemSprite.texture);
            if (mat.HasProperty("_EmissionMap")) mat.SetTexture("_EmissionMap", _gemSprite.texture);
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", Color.white * 0.9f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
        }

        static Material MakeGlowMaterial(Color color)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");

            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", color * 2.6f);
            return mat;
        }

        void Update()
        {
            AnimateTargets();
            CheckHits();
        }

        void AnimateTargets()
        {
            for (int i = 0; i < _targets.Count; i++)
            {
                var t = _targets[i];
                if (t.Go == null || t.Done) continue;

                t.Go.transform.Rotate(Vector3.up, t.Spin * Time.deltaTime, Space.Self);

                float pulse = 1f + Mathf.Sin(Time.time * 3f + i) * 0.12f;
                t.Go.transform.localScale = Vector3.one * 0.85f * pulse;
            }
        }

        void CheckHits()
        {
            if (_ball == null)
            {
                _scanTimer -= Time.deltaTime;
                if (_scanTimer > 0f) return;

                _scanTimer = 0.5f;
                _rounds++;
                TryBindBall();
                if (_ball == null && _rounds > 40) enabled = false;
                return;
            }

            for (int i = 0; i < _targets.Count; i++)
            {
                var t = _targets[i];
                if (t.Done || t.Go == null) continue;

                float d = (_ball.transform.position - t.Go.transform.position).sqrMagnitude;
                if (d > 1.6f * 1.6f) continue;

                t.Done = true;
                Hit++;
                StartCoroutine(PopTarget(t));
            }
        }

        void TryBindBall()
        {
            var bodies = Object.FindObjectsByType<Rigidbody>();
            for (int i = 0; i < bodies.Length; i++)
            {
                var rb = bodies[i];
                if (rb == null || rb.isKinematic) continue;
                if (rb.GetComponent<SphereCollider>() == null) continue;
                _ball = rb;
                return;
            }
        }

        IEnumerator PopTarget(Target t)
        {
            PinballGameLoop.BumpTargetCombo();
            int multiplier = PinballGameLoop.TargetMultiplier;
            GameMaster.AddScorePublic(500 * multiplier);

            PinballSfx.TargetHit(multiplier);

            // 第二个目标（金色）撞中额外加 1000 分
            if (_targets.Count > 1 && t == _targets[1])
            {
                GameMaster.AddScorePublic(1000);
                PinballSfx.GoldHit();
                if (PinballGameLoop.Instance != null) PinballGameLoop.Instance.ShowFlash("金色目标 +1000");
            }

            if (t.Glow != null) t.Glow.intensity = 6f;
            SpawnBurst(t.Go.transform.position, t.Go.GetComponent<Renderer>());

            float e = 0f;
            const float dur = 0.28f;
            Vector3 start = t.Go.transform.localScale;

            while (e < dur && t.Go != null)
            {
                e += Time.deltaTime;
                float k = Mathf.Clamp01(e / dur);
                t.Go.transform.localScale = start * (1f + k * 0.6f);
                if (t.Go != null) t.Go.transform.Rotate(Vector3.up, 720f * Time.deltaTime, Space.Self);
                yield return null;
            }

            if (t.Go != null) Destroy(t.Go);

            if (PinballGameLoop.Instance != null) PinballGameLoop.Instance.OnFieldTargetHit(Hit, _targets.Count);
        }

        static void SpawnBurst(Vector3 position, Renderer source)
        {
            Color tint = source != null && source.sharedMaterial != null && source.sharedMaterial.HasProperty("_BaseColor")
                ? source.sharedMaterial.GetColor("_BaseColor")
                : new Color(0.4f, 1f, 0.9f);

            ParticlePool.Burst(position, Vector3.up, tint, 26, 4f, 9f, 0.08f, 0.2f);
        }

        /// <summary>全部命中后清场提示（由 GameLoop 调用）。</summary>
        public void MarkCleared()
        {
            if (_cleared) return;
            _cleared = true;
        }
    }
}
