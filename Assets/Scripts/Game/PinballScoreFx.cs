using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Game2048.Game
{
    /// <summary>
    /// 计分视觉冲击：顶部大数字 + 得分弹跳 + 屏幕震动 + 连击提示。
    /// 监听 GameMaster 的 scoreText，分数一变就触发，不改它的代码。
    /// </summary>
    public sealed class PinballScoreFx : MonoBehaviour
    {
        Text _bigScore;
        Text _comboText;
        Text _sourceText;
        int _lastScore = -1;
        int _combo;
        float _comboTimer;
        float _pulse;
        Vector3 _bigBaseScale;
        Camera _cam;
        Vector3 _camHome;
        float _shake;
        public static PinballScoreFx Instance;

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
            _cam = Camera.main;
            if (_cam != null) _camHome = _cam.transform.position;
            StartCoroutine(Bind());
            CreateBigScore();
            CreateComboLabel();
        }

        IEnumerator Bind()
        {
            for (int i = 0; i < 120; i++)
            {
                var texts = Object.FindObjectsByType<Text>(FindObjectsInactive.Include);
                for (int j = 0; j < texts.Length; j++)
                {
                    if (texts[j].text != null && texts[j].text.StartsWith("Score"))
                    {
                        _sourceText = texts[j];
                        break;
                    }
                }
                if (_sourceText != null)
                {
                    // 旧的小字计分藏起来，避免和大分数重复
                    _sourceText.enabled = false;
                    yield break;
                }
                yield return new WaitForSeconds(0.2f);
            }
        }

        void CreateBigScore()
        {
            var canvas = PinballSceneFX.FindRootCanvas();
            if (canvas == null) return;

            float ui = canvas.scaleFactor > 0.01f ? Mathf.Clamp(1f / canvas.scaleFactor, 1f, 3f) : 1f;

            var go = new GameObject("BigScore", typeof(RectTransform));
            go.transform.SetParent(canvas.transform, false);
            go.transform.SetAsLastSibling();

            var rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -95f);
            rect.sizeDelta = new Vector2(600f, 140f);

            _bigScore = go.AddComponent<Text>();
            _bigScore.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _bigScore.fontSize = Mathf.RoundToInt(84f * ui);
            _bigScore.fontStyle = FontStyle.Bold;
            _bigScore.alignment = TextAnchor.MiddleCenter;
            _bigScore.color = new Color(1f, 0.84f, 0.25f);
            _bigScore.text = "0";
            _bigScore.raycastTarget = false;

            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
            outline.effectDistance = new Vector2(3f, -3f);

            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.5f);
            shadow.effectDistance = new Vector2(5f, 5f);

            _bigBaseScale = go.transform.localScale;
        }

        void CreateComboLabel()
        {
            var canvas = PinballSceneFX.FindRootCanvas();
            if (canvas == null) return;

            float ui = canvas.scaleFactor > 0.01f ? Mathf.Clamp(1f / canvas.scaleFactor, 1f, 3f) : 1f;

            var go = new GameObject("ComboLabel", typeof(RectTransform));
            go.transform.SetParent(canvas.transform, false);
            go.transform.SetAsLastSibling();

            var rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(0.5f, 0.72f);
            rect.anchorMax = new Vector2(0.5f, 0.72f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(700f, 110f);
            rect.anchoredPosition = Vector2.zero;

            _comboText = go.AddComponent<Text>();
            _comboText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _comboText.fontSize = Mathf.RoundToInt(56f * ui);
            _comboText.fontStyle = FontStyle.Bold;
            _comboText.alignment = TextAnchor.MiddleCenter;
            _comboText.color = new Color(0.72f, 0.52f, 1f);
            _comboText.text = "";
            _comboText.enabled = false;
            _comboText.raycastTarget = false;

            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
            outline.effectDistance = new Vector2(3f, -3f);
        }

        float _pollTimer;

        void Update()
        {
            TickCombo();
            TickPulse();
            TickShake();

            // 降频 + 零分配解析：原来每帧 Substring/Trim/TryParse，会持续产生 GC
            _pollTimer -= Time.deltaTime;
            if (_pollTimer > 0f) return;

            _pollTimer = 0.08f;
            PollScore();
        }

        void PollScore()
        {
            if (_sourceText == null) return;

            string s = _sourceText.text;
            int idx = s.IndexOf(':');
            if (idx < 0) return;

            // 手工逐字符解析，避免 Substring / Trim / TryParse 每次分配
            int score = 0;
            bool any = false;
            for (int i = idx + 1; i < s.Length; i++)
            {
                char ch = s[i];
                if (ch == ' ') continue;
                if (ch < '0' || ch > '9') break;
                score = score * 10 + (ch - '0');
                any = true;
            }
            if (!any) return;
            if (score == _lastScore) return;

            int delta = score - _lastScore;
            _lastScore = score;
            _pulse = 1f;

            if (_bigScore != null) _bigScore.text = score.ToString();
            PinballGameLoop.SetScore(score);

            _combo++;
            _comboTimer = 3f;
            PinballGameLoop.NotifyHit(delta);
            PinballGameLoop.SetCombo(_combo);

            if (_combo >= 2 && _comboText != null)
            {
                _comboText.text = "COMBO x" + _combo;
                _comboText.enabled = true;
                _comboText.transform.localScale = Vector3.one * 1.35f;
                _comboText.color = new Color(0.78f, 0.6f, 1f);
            }

            // 大分一次性加分越多，震得越狠
            _shake = Mathf.Clamp(0.06f + delta * 0.0015f, 0.06f, 0.3f);
        }

        void TickCombo()
        {
            if (_comboTimer <= 0f) return;

            _comboTimer -= Time.deltaTime;
            if (_comboTimer <= 0f)
            {
                _combo = 0;
                if (_comboText != null) _comboText.enabled = false;
            }
        }

        void TickPulse()
        {
            if (_pulse <= 0f || _bigScore == null) return;

            _pulse = Mathf.Max(0f, _pulse - Time.deltaTime * 3.2f);
            float s = 1f + _pulse * 0.45f;
            _bigScore.transform.localScale = _bigBaseScale * s;
            _bigScore.color = Color.Lerp(
                new Color(1f, 1f, 0.75f),
                new Color(1f, 0.84f, 0.25f),
                1f - _pulse);
        }

        /// <summary>外部（撞击特效）请求震动。</summary>
        public static void AddShake(float amount)
        {
            if (Instance == null) return;
            Instance._shake = Mathf.Max(Instance._shake, amount);
        }

        void TickShake()
        {
            if (_shake <= 0f || _cam == null) return;

            _shake = Mathf.Max(0f, _shake - Time.deltaTime * 1.6f);
            float amp = _shake * 0.5f;
            _cam.transform.position = _camHome + new Vector3(
                Random.Range(-amp, amp),
                Random.Range(-amp, amp),
                0f);

            if (_shake <= 0f) _cam.transform.position = _camHome;
        }
    }
}
