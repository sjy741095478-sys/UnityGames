using System.Collections;
using System.Collections.Generic;
using Game2048.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Game2048.View
{
    /// <summary>
    /// 棋盘表现层：负责背景板、16 个空格、以及所有方块的摆放与动画调度。
    /// 坐标原点在棋盘左上角，(0,0) 是左上格。
    /// </summary>
    public sealed class BoardView : MonoBehaviour
    {
        RectTransform _rect;
        RectTransform _tilesRoot;
        readonly Dictionary<int, TileView> _views = new Dictionary<int, TileView>();
        readonly List<int> _scratch = new List<int>();

        float _boardSize;
        float _cellSize;
        float _cellGap;
        float _padding;
        Vector2 _anchoredHome;
        Coroutine _shakeRoutine;

        public float CellSize
        {
            get { return _cellSize; }
        }

        public void Build(float boardSize, float offsetX, float offsetY)
        {
            _boardSize = boardSize;

            _rect = (RectTransform)transform;
            _rect.anchorMin = new Vector2(0.5f, 1f);
            _rect.anchorMax = new Vector2(0.5f, 1f);
            _rect.pivot = new Vector2(0.5f, 1f);
            _rect.sizeDelta = new Vector2(boardSize, boardSize);
            _rect.anchoredPosition = new Vector2(offsetX, -offsetY);
            _anchoredHome = _rect.anchoredPosition;

            _padding = boardSize * 0.027f;
            _cellGap = boardSize * 0.035f;
            _cellSize = (boardSize - 2f * _padding - 3f * _cellGap) / 4f;

            // 棋盘底板贴图 + 底部柔和投影
            var shadow = UiFactory.Create("BoardShadow", _rect);
            shadow.anchorMin = new Vector2(0.5f, 0.5f);
            shadow.anchorMax = new Vector2(0.5f, 0.5f);
            shadow.pivot = new Vector2(0.5f, 0.5f);
            shadow.sizeDelta = new Vector2(boardSize * 1.13f, boardSize * 1.13f);
            shadow.anchoredPosition = new Vector2(0f, -boardSize * 0.035f);
            UiFactory.AddImage(shadow, ArtLibrary.ShadowRound, new Color(1f, 1f, 1f, 0.95f), false);
            shadow.SetAsFirstSibling();

            var background = UiFactory.Fill("Background", _rect);
            UiFactory.AddImage(background, ArtLibrary.Board, Color.white, false);

            // 16 个空格
            var cellsRoot = UiFactory.Fill("Cells", _rect);
            for (int row = 0; row < GameBoard.Size; row++)
            {
                for (int col = 0; col < GameBoard.Size; col++)
                {
                    var cell = UiFactory.Create("Cell_" + row + "_" + col, cellsRoot);
                    cell.anchorMin = new Vector2(0f, 1f);
                    cell.anchorMax = new Vector2(0f, 1f);
                    cell.pivot = new Vector2(0.5f, 0.5f);
                    cell.sizeDelta = new Vector2(_cellSize, _cellSize);
                    cell.anchoredPosition = CellCenter(row, col);
                    UiFactory.AddImage(cell, ArtLibrary.Cell, Color.white, false);
                }
            }

            _tilesRoot = UiFactory.Fill("Tiles", _rect);
        }

        public Vector2 CellCenter(int row, int col)
        {
            float x = _padding + col * (_cellSize + _cellGap) + _cellSize * 0.5f;
            float y = -(_padding + row * (_cellSize + _cellGap) + _cellSize * 0.5f);
            return new Vector2(x, y);
        }

        /// <summary>按棋盘当前状态整体重建（新开一局、读档、撤销时使用）。</summary>
        public void SyncAll(GameBoard board)
        {
            foreach (var pair in _views)
            {
                if (pair.Value != null) Destroy(pair.Value.gameObject);
            }
            _views.Clear();

            foreach (var tile in board.AllTiles())
            {
                var view = TileView.Create(_tilesRoot, tile.Id, tile.Value, _cellSize);
                view.SetPosition(CellCenter(tile.Row, tile.Col));
                _views[tile.Id] = view;
            }
        }

        /// <summary>启动一次移动的全部位移动画。</summary>
        public void PlayMotions(MoveResult result, float duration)
        {
            for (int i = 0; i < result.Motions.Count; i++)
            {
                var motion = result.Motions[i];
                TileView view;
                if (!_views.TryGetValue(motion.Tile.Id, out view) || view == null) continue;

                Vector2 target = CellCenter(motion.To.x, motion.To.y);
                if (motion.Moved)
                {
                    view.MoveTo(target, duration);
                }
                else
                {
                    view.SetPosition(target);
                }
            }
        }

        /// <summary>位移结束后收尾：刷新数值、播放合并弹跳、清理被吞方块、加入新方块。</summary>
        public void CommitMove(GameBoard board, MoveResult result)
        {
            // 1. 刷新存活方块的值
            for (int i = 0; i < result.Motions.Count; i++)
            {
                var motion = result.Motions[i];
                if (motion.Consumed) continue;

                TileView view;
                if (!_views.TryGetValue(motion.Tile.Id, out view) || view == null) continue;

                if (view.Value != motion.Tile.Value)
                {
                    int gained = motion.Tile.Value;
                    Vector2 center = CellCenter(motion.To.x, motion.To.y);

                    view.ApplyValue(motion.Tile.Value);
                    view.PlayMergeBounce();
                    view.PlayFlash();
                    ShowRing(center);
                    ShowFloat(center, gained);
                }
            }

            // 2. 移除被吞掉的方块
            _scratch.Clear();
            for (int i = 0; i < result.Motions.Count; i++)
            {
                var motion = result.Motions[i];
                if (!motion.Consumed) continue;

                TileView view;
                if (_views.TryGetValue(motion.Tile.Id, out view))
                {
                    if (view != null) Destroy(view.gameObject);
                    _scratch.Add(motion.Tile.Id);
                }
            }
            for (int i = 0; i < _scratch.Count; i++) _views.Remove(_scratch[i]);

            // 3. 新方块登场
            if (result.Spawned != null)
            {
                var view = TileView.Create(_tilesRoot, result.Spawned.Id, result.Spawned.Value, _cellSize);
                view.SetPosition(CellCenter(result.Spawned.Row, result.Spawned.Col));
                view.PlayAppear();
                _views[result.Spawned.Id] = view;
            }

            // 4. 强制校准：任何原因（掉帧跳变、动画被打断）导致的视图与逻辑不同步，
            //    在这里全部拉回逻辑位置，保证不会有方块停在半路。
            SyncViews(board);
        }

        /// <summary>把所有方块视图强制对齐逻辑棋盘：位置、数值、多余清理、缺失补建。</summary>
        void SyncViews(GameBoard board)
        {
            // 收集逻辑层仍存在的 id
            var alive = new HashSet<int>();
            foreach (var tile in board.AllTiles())
            {
                alive.Add(tile.Id);

                TileView view;
                if (!_views.TryGetValue(tile.Id, out view) || view == null)
                {
                    view = TileView.Create(_tilesRoot, tile.Id, tile.Value, _cellSize);
                    _views[tile.Id] = view;
                }

                var target = CellCenter(tile.Row, tile.Col);
                if (view.Value != tile.Value) view.ApplyValue(tile.Value);
                view.SetPosition(target);
            }

            // 清掉逻辑层已经不存在的视图
            _scratch.Clear();
            foreach (var pair in _views)
            {
                if (!alive.Contains(pair.Key)) _scratch.Add(pair.Key);
            }
            for (int i = 0; i < _scratch.Count; i++)
            {
                TileView view;
                if (_views.TryGetValue(_scratch[i], out view) && view != null)
                {
                    Destroy(view.gameObject);
                }
                _views.Remove(_scratch[i]);
            }
        }

        /// <summary>无法移动时抖一下棋盘，给出「推不动」的反馈。</summary>
        public void PlayRejected(Direction direction)
        {
            if (_shakeRoutine != null) StopCoroutine(_shakeRoutine);
            _shakeRoutine = StartCoroutine(ShakeRoutine(direction));
        }

        /// <summary>开局时方块按位置错峰弹出。</summary>
        public void AnimateIn()
        {
            if (_views.Count == 0) return;

            var list = new List<TileView>(_views.Values);
            list.Sort((a, b) =>
            {
                var ra = (RectTransform)a.transform;
                var rb = (RectTransform)b.transform;
                float ay = ra.anchoredPosition.y;
                float by = rb.anchoredPosition.y;
                if (Mathf.Abs(ay - by) > 1f) return by.CompareTo(ay);
                return ra.anchoredPosition.x.CompareTo(rb.anchoredPosition.x);
            });

            for (int i = 0; i < list.Count; i++)
            {
                list[i].PlayAppearDelayed(i * 0.028f, 0.2f);
            }
        }

        /// <summary>合并时从方块中心扩散一圈柔光。</summary>
        void ShowRing(Vector2 anchoredPosition)
        {
            var rect = UiFactory.Create("Ring", _tilesRoot);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(_cellSize, _cellSize);
            rect.anchoredPosition = anchoredPosition;

            var image = UiFactory.AddImage(rect, ArtLibrary.GlowWhite, new Color(1f, 1f, 1f, 0.8f), false);
            image.raycastTarget = false;

            StartCoroutine(RingRoutine(rect, image));
        }

        IEnumerator RingRoutine(RectTransform rect, Image image)
        {
            float duration = 0.38f;
            float elapsed = 0f;
            float from = _cellSize * 0.9f;
            float to = _cellSize * 2.2f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float k = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - k, 3f);

                float size = Mathf.Lerp(from, to, eased);
                rect.sizeDelta = new Vector2(size, size);
                image.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.8f, 0f, k));
                yield return null;
            }

            if (rect != null) Destroy(rect.gameObject);
        }

        /// <summary>合并时在方块上方飘一个 +N 的得分提示。</summary>
        void ShowFloat(Vector2 anchoredPosition, int amount)
        {
            var rect = UiFactory.Create("Float", _tilesRoot);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(_cellSize, _cellSize * 0.6f);
            rect.anchoredPosition = anchoredPosition;

            var text = UiFactory.AddText(rect, "+" + amount,
                Mathf.RoundToInt(_cellSize * 0.3f), new Color(1f, 0.97f, 0.88f),
                TextAnchor.MiddleCenter, FontStyle.Bold);

            var outline = rect.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.35f, 0.2f, 0.02f, 0.85f);
            outline.effectDistance = new Vector2(2.5f, -2.5f);
            outline.useGraphicAlpha = true;

            StartCoroutine(FloatRoutine(rect, text));
        }

        IEnumerator FloatRoutine(RectTransform rect, Text text)
        {
            Vector2 start = rect.anchoredPosition;
            float rise = _cellSize * 0.55f;
            float duration = 0.85f;
            float elapsed = 0f;
            Color baseColor = text.color;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - t, 2.2f);

                rect.anchoredPosition = start + new Vector2(0f, rise * eased);

                float alpha = t < 0.55f ? 1f : 1f - (t - 0.55f) / 0.45f;
                text.color = new Color(baseColor.r, baseColor.g, baseColor.b, Mathf.Clamp01(alpha));
                yield return null;
            }

            if (rect != null) Destroy(rect.gameObject);
        }

        IEnumerator ShakeRoutine(Direction direction)
        {
            Vector2 axis;
            switch (direction)
            {
                case Direction.Up: axis = new Vector2(0f, 1f); break;
                case Direction.Down: axis = new Vector2(0f, -1f); break;
                case Direction.Left: axis = new Vector2(-1f, 0f); break;
                default: axis = new Vector2(1f, 0f); break;
            }

            float magnitude = _boardSize * 0.012f;
            float duration = 0.14f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float wave = Mathf.Sin(t * Mathf.PI * 2f) * (1f - t);
                _rect.anchoredPosition = _anchoredHome + axis * (magnitude * wave);
                yield return null;
            }

            _rect.anchoredPosition = _anchoredHome;
            _shakeRoutine = null;
        }
    }
}
