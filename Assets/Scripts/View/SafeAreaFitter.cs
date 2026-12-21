using UnityEngine;

namespace Game2048.View
{
    /// <summary>
    /// 把 RectTransform 限制在屏幕安全区内，避开刘海、挖孔与底部手势条。
    /// 竖屏游戏必须做这一步，否则顶部 logo 会被刘海吃掉。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        RectTransform _rect;
        Rect _lastSafeArea;
        int _lastWidth;
        int _lastHeight;

        void Awake()
        {
            _rect = (RectTransform)transform;
            Apply();
        }

        void Update()
        {
            if (Screen.width == _lastWidth && Screen.height == _lastHeight
                && Screen.safeArea == _lastSafeArea)
            {
                return;
            }
            Apply();
        }

        void Apply()
        {
            if (_rect == null) return;

            _lastWidth = Screen.width;
            _lastHeight = Screen.height;
            _lastSafeArea = Screen.safeArea;

            float w = Mathf.Max(1, Screen.width);
            float h = Mathf.Max(1, Screen.height);

            var safe = Screen.safeArea;
            if (safe.width <= 1f || safe.height <= 1f)
            {
                // 某些平台/编辑器下会返回无效值，退化成整屏，避免整个 UI 塌成 0 尺寸
                safe = new Rect(0f, 0f, Screen.width, Screen.height);
            }
            Vector2 min = safe.position;
            Vector2 max = safe.position + safe.size;

            min.x /= w;
            min.y /= h;
            max.x /= w;
            max.y /= h;

            _rect.anchorMin = min;
            _rect.anchorMax = max;
            _rect.offsetMin = Vector2.zero;
            _rect.offsetMax = Vector2.zero;
        }

        /// <summary>安全区内缩的像素高度，用于把内容整体上移一点避开底部手势区。</summary>
        public float SafeBottomInset
        {
            get
            {
                float w = Mathf.Max(1f, Screen.width);
                float h = Mathf.Max(1f, Screen.height);
                return Mathf.Max(0f, Screen.safeArea.yMin) / h;
            }
        }
    }
}
