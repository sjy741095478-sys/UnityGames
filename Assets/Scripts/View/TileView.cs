using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Game2048.View
{
    /// <summary>
    /// 单个方块的视觉表现：底色、数字、移动插值、生成与合并的缩放动画。
    /// 一个 TileView 全程跟随一个 <see cref="Game2048.Core.Tile"/> 的 Id。
    /// </summary>
    public sealed class TileView : MonoBehaviour
    {
        public int TileId { get; private set; }
        public int Value { get; private set; }

        RectTransform _rect;
        Image _background;
        Image _flash;
        Text _label;
        Coroutine _moveRoutine;
        Coroutine _scaleRoutine;
        float _cellSize;

        public static TileView Create(Transform parent, int tileId, int value, float cellSize)
        {
            var rect = UiFactory.Create("Tile_" + value, parent);
            var view = rect.gameObject.AddComponent<TileView>();
            view.Build(tileId, value, cellSize);
            return view;
        }

        void Build(int tileId, int value, float cellSize)
        {
            TileId = tileId;
            _cellSize = cellSize;

            _rect = (RectTransform)transform;
            _rect.anchorMin = new Vector2(0f, 1f);
            _rect.anchorMax = new Vector2(0f, 1f);
            _rect.pivot = new Vector2(0.5f, 0.5f);
            _rect.sizeDelta = new Vector2(cellSize, cellSize);

            // 柔边投影（形状跟随方块圆角）
            var shadowRect = UiFactory.Fill("Shadow", _rect);
            shadowRect.offsetMin = new Vector2(-cellSize * 0.055f, -cellSize * 0.125f);
            shadowRect.offsetMax = new Vector2(cellSize * 0.055f, -cellSize * 0.000f);
            var shadowImage = UiFactory.AddImage(shadowRect, ArtLibrary.ShadowRound,
                new Color(1f, 1f, 1f, 1f), false);
            shadowImage.raycastTarget = false;

            // 方块主体（子节点，保证阴影在其下层）
            var bodyRect = UiFactory.Fill("Body", _rect);
            _background = UiFactory.AddImage(bodyRect, ArtLibrary.Tile(value), Color.white, false);
            _background.raycastTarget = false;

            var flashRect = UiFactory.Fill("Flash", _rect);
            _flash = UiFactory.AddImage(flashRect, ArtLibrary.GlowWhite, new Color(1f, 1f, 1f, 0f), false);
            _flash.raycastTarget = false;

            var labelRect = UiFactory.Fill("Label", _rect);
            // 参考图的数字是窄体衬线，横向轻压让 3~4 位数也能占满方块
            labelRect.localScale = new Vector3(0.84f, 1f, 1f);
            _label = UiFactory.AddText(labelRect, value.ToString(), FontSizeFor(value, cellSize),
                Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            _label.font = ArtLibrary.TileFont;

            // 数字立体感：往下压一层深色阴影，避免出现白边
            var digitShadow = labelRect.gameObject.AddComponent<Shadow>();
            digitShadow.effectColor = new Color(0.08f, 0.04f, 0.02f, 0.45f);
            digitShadow.effectDistance = new Vector2(0f, -cellSize * 0.030f);

            ApplyValue(value);
        }

        /// <summary>移动到位，不带动画。</summary>
        public void SetPosition(Vector2 anchoredPosition)
        {
            if (_moveRoutine != null)
            {
                StopCoroutine(_moveRoutine);
                _moveRoutine = null;
            }
            _rect.anchoredPosition = anchoredPosition;
        }

        public void MoveTo(Vector2 anchoredPosition, float duration, Action onArrived = null)
        {
            if (_moveRoutine != null) StopCoroutine(_moveRoutine);
            _moveRoutine = StartCoroutine(MoveRoutine(anchoredPosition, duration, onArrived));
        }

        IEnumerator MoveRoutine(Vector2 target, float duration, Action onArrived)
        {
            Vector2 start = _rect.anchoredPosition;

            if (duration <= 0.0001f || (target - start).sqrMagnitude < 0.01f)
            {
                _rect.anchoredPosition = target;
                _moveRoutine = null;
                if (onArrived != null) onArrived();
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                // 带一点点过冲的回弹，滑到位时会轻轻弹一下
                float eased = EaseOutBack(t);
                _rect.anchoredPosition = Vector2.LerpUnclamped(start, target, eased);
                yield return null;
            }

            _rect.anchoredPosition = target;
            _moveRoutine = null;
            if (onArrived != null) onArrived();
        }

        /// <summary>更新数值与配色（合并后调用）。</summary>
        public void ApplyValue(int value)
        {
            Value = value;
            if (_background != null)
            {
                _background.sprite = ArtLibrary.Tile(value);
                _background.color = Color.white;
            }
            if (_label != null)
            {
                _label.text = value.ToString();
                _label.fontSize = FontSizeFor(value, _cellSize);
                _label.color = UiTheme.TileTextColor(value);
            }
        }

        /// <summary>新方块登场：从 0 弹到 1。</summary>
        public void PlayAppear(float duration = 0.16f)
        {
            StartScale(0f, 1.12f, 1f, duration);
        }

        /// <summary>延迟一段时间再登场，用于开局时方块错峰弹出。</summary>
        public void PlayAppearDelayed(float delay, float duration = 0.18f)
        {
            if (_scaleRoutine != null) StopCoroutine(_scaleRoutine);
            _scaleRoutine = StartCoroutine(DelayedAppear(delay, duration));
        }

        System.Collections.IEnumerator DelayedAppear(float delay, float duration)
        {
            _rect.localScale = Vector3.zero;
            if (delay > 0f) yield return new WaitForSeconds(delay);
            yield return ScaleRoutine(0f, 1.12f, 1f, duration);
        }

        /// <summary>合并瞬间的白光闪一下。</summary>
        public void PlayFlash()
        {
            if (_flash == null) return;
            StartCoroutine(FlashRoutine());
        }

        System.Collections.IEnumerator FlashRoutine()
        {
            float duration = 0.22f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float a = Mathf.Lerp(0.75f, 0f, t * t);
                _flash.color = new Color(1f, 1f, 1f, a);
                yield return null;
            }

            _flash.color = new Color(1f, 1f, 1f, 0f);
        }

        static float EaseOutBack(float t)
        {
            const float c1 = 0.45f;   // 过冲幅度，数值越大弹得越明显
            float c3 = c1 + 1f;
            float p = t - 1f;
            return 1f + c3 * p * p * p + c1 * p * p;
        }

        /// <summary>合并成功：轻微放大再回弹。</summary>
        public void PlayMergeBounce(float duration = 0.16f)
        {
            StartScale(1f, 1.16f, 1f, duration);
        }

        /// <summary>无法移动时的轻微顶撞反馈。</summary>
        public void PlayNudge(Vector2 direction, float offset = 10f, float duration = 0.14f)
        {
            if (_moveRoutine != null) StopCoroutine(_moveRoutine);
            _moveRoutine = StartCoroutine(NudgeRoutine(direction.normalized * offset, duration));
        }

        IEnumerator NudgeRoutine(Vector2 offset, float duration)
        {
            Vector2 origin = _rect.anchoredPosition;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float wave = Mathf.Sin(t * Mathf.PI) * (1f - t);
                _rect.anchoredPosition = origin + offset * wave;
                yield return null;
            }

            _rect.anchoredPosition = origin;
            _moveRoutine = null;
        }

        void StartScale(float from, float peak, float to, float duration)
        {
            if (_scaleRoutine != null) StopCoroutine(_scaleRoutine);
            _scaleRoutine = StartCoroutine(ScaleRoutine(from, peak, to, duration));
        }

        IEnumerator ScaleRoutine(float from, float peak, float to, float duration)
        {
            _rect.localScale = Vector3.one * from;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                float scale;
                if (t < 0.6f)
                {
                    scale = Mathf.Lerp(from, peak, t / 0.6f);
                }
                else
                {
                    scale = Mathf.Lerp(peak, to, (t - 0.6f) / 0.4f);
                }

                _rect.localScale = new Vector3(scale, scale, 1f);
                yield return null;
            }

            _rect.localScale = new Vector3(to, to, 1f);
            _scaleRoutine = null;
        }

        static bool HasBakedNumber(int value)
        {
            return value == 2 || value == 4 || value == 16 || value == 128;
        }

        static int FontSizeFor(int value, float cellSize)
        {
            int digits = value.ToString().Length;
            float ratio;
            switch (digits)
            {
                case 1:
                case 2: ratio = 0.52f; break;
                case 3: ratio = 0.43f; break;
                case 4: ratio = 0.36f; break;
                case 5: ratio = 0.30f; break;
                default: ratio = 0.25f; break;
            }
            return Mathf.RoundToInt(cellSize * ratio);
        }
    }
}
