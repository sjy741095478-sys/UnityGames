using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Game2048.View
{
    /// <summary>
    /// 风景背景层：两张图交替淡入淡出实现轮换，
    /// 停留期间做极缓慢的推近（Ken Burns），让静态照片有呼吸感。
    /// 顶层叠一层暗色遮罩，保证前景 UI 在任何照片上都清晰可读。
    /// </summary>
    public sealed class BackgroundView : MonoBehaviour
    {
        const float FadeDuration = 1.15f;
        const float ZoomFrom = 0.94f;
        const float ZoomTo = 1.02f;

        Image _layerA;
        Image _layerB;
        RectTransform _rectA;
        RectTransform _rectB;
        CanvasGroup _groupB;

        Sprite[] _sprites;
        int _index = -1;
        Coroutine _fadeRoutine;
        Coroutine _zoomRoutine;
        bool _built;

        /// <summary>开启后背景跟着进度走；关闭则停在当前这张，手动切换依然可用。</summary>
        public bool FollowProgress = true;

        public bool Paused { get; set; }

        public int Count
        {
            get { return _sprites == null ? 0 : _sprites.Length; }
        }

        public void Build(RectTransform parent, Sprite fixedSprite = null)
        {
            // 传 fixedSprite 就是固定单图（框架首页），否则用风景图轮换（游戏内）
            _sprites = fixedSprite != null ? new[] { fixedSprite } : ArtLibrary.Backgrounds;

            var root = (RectTransform)transform;
            root.SetParent(parent, false);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.pivot = new Vector2(0.5f, 0.5f);
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;

            _layerA = CreateLayer(root, "LayerA", out _rectA);
            _layerB = CreateLayer(root, "LayerB", out _rectB);

            _groupB = _layerB.gameObject.AddComponent<CanvasGroup>();
            _groupB.alpha = 0f;
            _groupB.blocksRaycasts = false;
            _groupB.interactable = false;

            // 整体压暗
            var scrim = UiFactory.Fill("Scrim", root);
            UiFactory.AddImage(scrim, null, new Color(0.04f, 0.035f, 0.03f, 0.03f));

            // 底部再压一层，让按钮区更沉
            var bottom = UiFactory.Create("Bottom", root);
            bottom.anchorMin = new Vector2(0f, 0f);
            bottom.anchorMax = new Vector2(1f, 0.48f);
            bottom.offsetMin = Vector2.zero;
            bottom.offsetMax = Vector2.zero;
            var bottomImage = UiFactory.AddImage(bottom, null, new Color(0.03f, 0.03f, 0.03f, 0.04f));
            bottomImage.raycastTarget = false;

            _built = true;

            if (_sprites.Length > 0)
            {
                ShowNext(true);
            }
        }

        Image CreateLayer(RectTransform parent, string name, out RectTransform rect)
        {
            rect = UiFactory.Create(name, parent);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;

            var image = UiFactory.AddImage(rect, null, Color.white, false);
            image.preserveAspect = false;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>
        /// 按场上最大方块切换背景：开局第一张，出 8 换第二张、16 第三张、32 第四张……
        /// 一直到 2048 第十张。撤销回退时也会切回去。
        /// </summary>
        public void OnProgress(int maxTile)
        {
            if (!_built || !FollowProgress) return;
            if (_sprites == null || _sprites.Length == 0) return;

            int index = Mathf.Min(LevelToIndex(maxTile), _sprites.Length - 1);
            if (index == _index) return;

            // 切到游戏页之前对象还是未激活状态，直接 StartCoroutine 会报错；
            // 先记下目标层，等 OnEnable 时再淡入。
            _index = index;
            _pendingIndex = index;

            if (!isActiveAndEnabled)
            {
                return;
            }

            ApplyProgressFade(index);
        }

        int _pendingIndex = -1;

        void ApplyProgressFade(int index)
        {
            if (_fadeRoutine != null) StopCoroutine(_fadeRoutine);
            _fadeRoutine = StartCoroutine(FadeRoutine(index));
        }

        void OnEnable()
        {
            if (_pendingIndex >= 0)
            {
                ApplyProgressFade(_pendingIndex);
                _pendingIndex = -1;
            }
        }

        static int LevelToIndex(int maxTile)
        {
            if (maxTile >= 2048) return 9;
            if (maxTile >= 1024) return 8;
            if (maxTile >= 512) return 7;
            if (maxTile >= 256) return 6;
            if (maxTile >= 128) return 5;
            if (maxTile >= 64) return 4;
            if (maxTile >= 32) return 3;
            if (maxTile >= 16) return 2;
            if (maxTile >= 8) return 1;
            return 0;
        }

        public void SetFollowProgress(bool value)
        {
            FollowProgress = value;
        }

        public void ShowNext(bool instant)
        {
            if (_sprites == null || _sprites.Length == 0) return;

            int next = (_index + 1) % _sprites.Length;
            _index = next;

            if (instant)
            {
                _layerA.sprite = _sprites[next];
                Fit(_rectA, _sprites[next]);
                _groupB.alpha = 0f;
                RestartZoom();
                return;
            }

            if (_fadeRoutine != null) StopCoroutine(_fadeRoutine);
            _fadeRoutine = StartCoroutine(FadeRoutine(next));
        }

        IEnumerator FadeRoutine(int index)
        {
            var sprite = _sprites[index];

            _layerB.sprite = sprite;
            Fit(_rectB, sprite);
            _groupB.alpha = 0f;

            float elapsed = 0f;
            while (elapsed < FadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                _groupB.alpha = Mathf.Clamp01(elapsed / FadeDuration);
                yield return null;
            }

            // 淡入结束后把底图换掉，再隐藏上层，视觉上完全无缝
            _layerA.sprite = sprite;
            Fit(_rectA, sprite);
            _groupB.alpha = 0f;
            RestartZoom();

            _fadeRoutine = null;
        }

        void RestartZoom()
        {
            if (!_built) return;
            if (_zoomRoutine != null) StopCoroutine(_zoomRoutine);
            _zoomRoutine = StartCoroutine(ZoomRoutine());
        }

        IEnumerator ZoomRoutine()
        {
            float duration = 14f;
            float elapsed = 0f;
            _rectA.localScale = Vector3.one * ZoomFrom;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float k = Mathf.Clamp01(elapsed / duration);
                float s = Mathf.Lerp(ZoomFrom, ZoomTo, k);
                _rectA.localScale = new Vector3(s, s, 1f);
                yield return null;
            }

            _rectA.localScale = Vector3.one * ZoomTo;
            _zoomRoutine = null;
        }

        /// <summary>
        /// 按等比覆盖（cover）方式铺满容器：图片比例与屏幕不一致时，
        /// 放大到刚好盖住，多出来的部分被屏幕裁掉，不会拉变形。
        /// </summary>
        void Fit(RectTransform rect, Sprite sprite)
        {
            if (rect == null || sprite == null) return;

            var parent = rect.parent as RectTransform;
            float cw = parent != null ? parent.rect.width : Screen.width;
            float ch = parent != null ? parent.rect.height : Screen.height;
            if (cw <= 1f || ch <= 1f)
            {
                cw = 1080f;
                ch = 1920f;
            }

            float spriteRatio = sprite.rect.width / Mathf.Max(1f, sprite.rect.height);
            float containerRatio = cw / ch;

            float w, h;
            if (containerRatio > spriteRatio)
            {
                w = cw;
                h = cw / spriteRatio;
            }
            else
            {
                h = ch;
                w = ch * spriteRatio;
            }

            // 放大 12% 作为 Ken Burns 的余量，缩放时不会露出边缘
            rect.sizeDelta = new Vector2(w * 1.12f, h * 1.12f);
        }
    }
}
