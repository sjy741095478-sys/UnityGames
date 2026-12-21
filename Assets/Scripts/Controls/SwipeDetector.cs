using System;
using Game2048.Core;
using UnityEngine;

namespace Game2048.Controls
{
    /// <summary>
    /// 滑动识别。手指移动超过阈值就立刻判定方向（不用等抬手），
    /// 手感明显好于「松手才算」的做法；键盘则作为编辑器里的补充。
    /// </summary>
    public sealed class SwipeDetector : MonoBehaviour
    {
        /// <summary>触发一次滑动。</summary>
        public event Action<Direction> Swiped;

        /// <summary>撤销快捷键。</summary>
        public event Action UndoRequested;

        /// <summary>重开快捷键。</summary>
        public event Action RestartRequested;

        /// <summary>暂停快捷键（Esc）。</summary>
        public event Action PauseRequested;

        /// <summary>滑动阈值，按屏幕短边的比例计算，保证不同分辨率手感一致。</summary>
        public float SwipeRatio = 0.045f;

        /// <summary>阈值下限（像素），防止小屏上过于灵敏。</summary>
        public float MinSwipePixels = 24f;

        /// <summary>触发后必须抬手才能再次触发，避免一次长划连续走多步。</summary>
        bool _armed;
        bool _tracking;
        Vector2 _start;
        float _threshold;

        /// <summary>打开时忽略滑动（例如弹窗出现时）。</summary>
        public bool InputLocked { get; set; }

        void Update()
        {
            if (!Application.isPlaying) return;

            _threshold = Mathf.Max(MinSwipePixels, Mathf.Min(Screen.width, Screen.height) * SwipeRatio);

            if (InputBridge.UndoPressed && UndoRequested != null) UndoRequested();
            if (InputBridge.RestartPressed && RestartRequested != null) RestartRequested();
            if (InputBridge.EscapePressed && PauseRequested != null) PauseRequested();

            for (int i = 0; i < 4; i++)
            {
                var direction = (Direction)i;
                if (InputBridge.DirectionPressed(direction))
                {
                    Emit(direction);
                }
            }

            if (InputLocked)
            {
                _tracking = false;
                return;
            }

            Vector2 position;
            if (InputBridge.TryPointerDown(out position))
            {
                _start = position;
                _tracking = true;
                _armed = true;
                return;
            }

            if (!_tracking) return;

            if (InputBridge.TryPointerUp(out position))
            {
                // 抬手时若还没触发过，再补一次判定，短划也能生效
                if (_armed)
                {
                    TryEmitFromDelta(position - _start);
                }
                _tracking = false;
                return;
            }

            if (InputBridge.PointerHeld && _armed)
            {
                TryEmitFromDelta(InputBridge.PointerPosition - _start);
            }
        }

        void TryEmitFromDelta(Vector2 delta)
        {
            if (delta.magnitude < _threshold) return;

            Direction direction;
            if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
            {
                direction = delta.x > 0f ? Direction.Right : Direction.Left;
            }
            else
            {
                direction = delta.y > 0f ? Direction.Up : Direction.Down;
            }

            _armed = false;
            // 以当前位置为新起点，长划时抬手不会再重复触发
            _start = _start + delta;
            Emit(direction);
        }

        void Emit(Direction direction)
        {
            if (InputLocked) return;
            if (Swiped != null) Swiped(direction);
        }
    }
}
