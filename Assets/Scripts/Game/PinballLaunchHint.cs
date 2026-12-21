using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Game2048.Game
{
    /// <summary>
    /// 球在深色台面上不显眼，给它挂一盏点光；
    /// 同时在场景 Canvas 里生成一句操作提示（OnGUI 会被 Canvas 遮住，所以走 UI Text），
    /// 球一射出去提示自动消失。
    /// </summary>
    public sealed class PinballLaunchHint : MonoBehaviour
    {
        Light _ballLight;
        Rigidbody _ballBody;
        Text _hint;
        bool _launched;

        float _scanTimer = 0.3f;
        int _rounds;

        void Start()
        {
            StartCoroutine(CreateHint());
        }

        void Update()
        {
            if (_ballBody == null)
            {
                _scanTimer -= Time.deltaTime;
                if (_scanTimer <= 0f)
                {
                    _scanTimer = 0.5f;
                    _rounds++;
                    TryBindBall();
                    if (_rounds > 30) Destroy(this);
                }
                return;
            }

            if (_launched) return;

            if (_ballBody.linearVelocity.sqrMagnitude > 2f)
            {
                _launched = true;
                if (_ballLight != null) _ballLight.intensity = 0.8f;
                if (_hint != null) _hint.enabled = false;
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

                _ballBody = rb;

                var lightGo = new GameObject("BallGlow");
                lightGo.transform.SetParent(rb.transform, false);
                _ballLight = lightGo.AddComponent<Light>();
                _ballLight.type = LightType.Point;
                _ballLight.color = new Color(1f, 0.96f, 0.88f);
                _ballLight.intensity = 3.2f;
                _ballLight.range = 7f;
                _ballLight.shadows = LightShadows.None;
                break;
            }
        }

        IEnumerator CreateHint()
        {
            // 等场景里的 Canvas 完成初始化
            yield return null;
            yield return null;

            var canvas = PinballSceneFX.FindRootCanvas();
            if (canvas == null) yield break;

            float ui = canvas.scaleFactor > 0.01f ? Mathf.Clamp(1f / canvas.scaleFactor, 1f, 3f) : 1f;

            var go = new GameObject("LaunchHintText", typeof(RectTransform));
            go.transform.SetParent(canvas.transform, false);
            go.transform.SetAsLastSibling();

            var rect = (RectTransform)go.transform;
            // 屏幕正中间大字
            rect.anchorMin = new Vector2(0f, 0.40f);
            rect.anchorMax = new Vector2(1f, 0.60f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(0f, 0f);
            rect.anchoredPosition = Vector2.zero;

            _hint = go.AddComponent<Text>();
            _hint.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _hint.fontSize = Mathf.RoundToInt(68f * ui);
            _hint.fontStyle = FontStyle.Bold;
            _hint.alignment = TextAnchor.MiddleCenter;
            _hint.color = new Color(0.72f, 0.94f, 1f, 0.96f);
            _hint.text = "按住屏幕蓄力\n松手发球";
            _hint.raycastTarget = false;

            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            outline.effectDistance = new Vector2(2f, -2f);
            outline.useGraphicAlpha = true;
        }
    }
}
