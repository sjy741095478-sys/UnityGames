using System.Collections.Generic;
using UnityEngine;

namespace Game2048.Core
{
    public enum Direction
    {
        Up,
        Down,
        Left,
        Right
    }

    /// <summary>一次移动中，某个方块从哪走到哪。</summary>
    public struct TileMotion
    {
        public Tile Tile;
        public Vector2Int From;
        public Vector2Int To;

        /// <summary>true 表示它被别的方块吞掉了，滑到目标格后应当消失。</summary>
        public bool Consumed;

        public bool Moved
        {
            get { return From.x != To.x || From.y != To.y; }
        }
    }

    public sealed class MoveResult
    {
        public bool Changed;
        public bool MergedAny;
        public bool ReachedWinValue;
        public int ScoreGained;
        public Tile Spawned;
        public readonly List<TileMotion> Motions = new List<TileMotion>();
    }

    /// <summary>
    /// 2048 的全部规则实现在这里，与 Unity 的渲染、输入完全解耦。
    /// </summary>
    public sealed class GameBoard
    {
        public const int Size = 4;
        public const int WinValue = 2048;

        readonly Tile[,] _cells = new Tile[Size, Size];
        int _nextId = 1;

        public int Score { get; private set; }

        public Tile Get(int row, int col)
        {
            return _cells[row, col];
        }

        public IEnumerable<Tile> AllTiles()
        {
            for (int r = 0; r < Size; r++)
            {
                for (int c = 0; c < Size; c++)
                {
                    if (_cells[r, c] != null)
                    {
                        yield return _cells[r, c];
                    }
                }
            }
        }

        /// <summary>当前盘面上最大的方块数值，用于驱动背景等进度表现。</summary>
        public int MaxTile
        {
            get
            {
                int max = 0;
                for (int r = 0; r < Size; r++)
                {
                    for (int c = 0; c < Size; c++)
                    {
                        var t = _cells[r, c];
                        if (t != null && t.Value > max) max = t.Value;
                    }
                }
                return max;
            }
        }

        public int EmptyCount
        {
            get
            {
                int n = 0;
                for (int r = 0; r < Size; r++)
                {
                    for (int c = 0; c < Size; c++)
                    {
                        if (_cells[r, c] == null) n++;
                    }
                }
                return n;
            }
        }

        public void Reset()
        {
            for (int r = 0; r < Size; r++)
            {
                for (int c = 0; c < Size; c++)
                {
                    _cells[r, c] = null;
                }
            }
            Score = 0;
            _nextId = 1;
        }

        /// <summary>在随机空格生成一个方块（90% 出 2，10% 出 4）。</summary>
        public Tile SpawnRandom()
        {
            var empty = new List<int>(Size * Size);
            for (int r = 0; r < Size; r++)
            {
                for (int c = 0; c < Size; c++)
                {
                    if (_cells[r, c] == null) empty.Add(r * Size + c);
                }
            }

            if (empty.Count == 0) return null;

            int pick = empty[Random.Range(0, empty.Count)];
            int row = pick / Size;
            int col = pick % Size;
            int value = Random.value < 0.9f ? 2 : 4;

            var tile = new Tile(_nextId++, value, row, col);
            _cells[row, col] = tile;
            return tile;
        }

        /// <summary>
        /// 向指定方向滑动一次。棋盘未被改变时 <see cref="MoveResult.Changed"/> 为 false，
        /// 且不会生成新方块。
        /// </summary>
        public MoveResult Move(Direction direction)
        {
            var result = new MoveResult();
            var next = new Tile[Size, Size];
            var merges = new List<Tile[]>(); // [0] 存活方, [1] 被吞方

            for (int line = 0; line < Size; line++)
            {
                var sequence = new List<Tile>(Size);
                for (int pos = 0; pos < Size; pos++)
                {
                    int r, c;
                    ToCell(direction, line, pos, out r, out c);
                    var tile = _cells[r, c];
                    if (tile != null) sequence.Add(tile);
                }

                if (sequence.Count == 0) continue;

                // 靠近移动方向的一侧先落位
                var placed = new List<Tile>(Size);
                var mergedFlag = new List<bool>(Size);

                for (int i = 0; i < sequence.Count; i++)
                {
                    var tile = sequence[i];

                    if (placed.Count > 0)
                    {
                        int last = placed.Count - 1;
                        var head = placed[last];
                        if (!mergedFlag[last] && head.Value == tile.Value)
                        {
                            mergedFlag[last] = true;
                            merges.Add(new[] { head, tile });

                            int tr, tc;
                            ToCell(direction, line, last, out tr, out tc);
                            result.Motions.Add(new TileMotion
                            {
                                Tile = tile,
                                From = new Vector2Int(tile.Row, tile.Col),
                                To = new Vector2Int(tr, tc),
                                Consumed = true
                            });
                            continue;
                        }
                    }

                    placed.Add(tile);
                    mergedFlag.Add(false);

                    int rr, cc;
                    ToCell(direction, line, placed.Count - 1, out rr, out cc);
                    result.Motions.Add(new TileMotion
                    {
                        Tile = tile,
                        From = new Vector2Int(tile.Row, tile.Col),
                        To = new Vector2Int(rr, cc),
                        Consumed = false
                    });
                }

                for (int i = 0; i < placed.Count; i++)
                {
                    int r, c;
                    ToCell(direction, line, i, out r, out c);
                    next[r, c] = placed[i];
                }
            }

            // 先判断是否真的发生了变化，没变化就不提交，避免污染棋盘
            if (merges.Count > 0)
            {
                result.Changed = true;
            }
            else
            {
                for (int i = 0; i < result.Motions.Count; i++)
                {
                    if (result.Motions[i].Moved)
                    {
                        result.Changed = true;
                        break;
                    }
                }
            }

            if (!result.Changed) return result;

            // 提交合并
            for (int i = 0; i < merges.Count; i++)
            {
                var survivor = merges[i][0];
                survivor.Value *= 2;
                result.ScoreGained += survivor.Value;
                result.MergedAny = true;
                if (survivor.Value >= WinValue) result.ReachedWinValue = true;
            }

            Score += result.ScoreGained;

            // 提交网格与坐标
            for (int r = 0; r < Size; r++)
            {
                for (int c = 0; c < Size; c++)
                {
                    _cells[r, c] = next[r, c];
                }
            }

            for (int r = 0; r < Size; r++)
            {
                for (int c = 0; c < Size; c++)
                {
                    var t = _cells[r, c];
                    if (t == null) continue;
                    t.Row = r;
                    t.Col = c;
                }
            }

            result.Spawned = SpawnRandom();
            return result;
        }

        /// <summary>还有空格，或者存在相邻同值方块时，游戏可以继续。</summary>
        public bool CanMove()
        {
            for (int r = 0; r < Size; r++)
            {
                for (int c = 0; c < Size; c++)
                {
                    var t = _cells[r, c];
                    if (t == null) return true;

                    if (r + 1 < Size && _cells[r + 1, c] != null && _cells[r + 1, c].Value == t.Value) return true;
                    if (c + 1 < Size && _cells[r, c + 1] != null && _cells[r, c + 1].Value == t.Value) return true;
                }
            }
            return false;
        }

        public int[] SnapshotValues()
        {
            var values = new int[Size * Size];
            for (int r = 0; r < Size; r++)
            {
                for (int c = 0; c < Size; c++)
                {
                    values[r * Size + c] = _cells[r, c] == null ? 0 : _cells[r, c].Value;
                }
            }
            return values;
        }

        public void LoadValues(int[] values, int score)
        {
            for (int r = 0; r < Size; r++)
            {
                for (int c = 0; c < Size; c++)
                {
                    _cells[r, c] = null;
                }
            }

            if (values != null)
            {
                int count = Mathf.Min(values.Length, Size * Size);
                for (int i = 0; i < count; i++)
                {
                    if (values[i] <= 0) continue;
                    int r = i / Size;
                    int c = i % Size;
                    _cells[r, c] = new Tile(_nextId++, values[i], r, c);
                }
            }

            Score = score;
        }

        /// <summary>把「第几条线 + 沿线第几个位置」换算成行列坐标。pos 0 永远贴近移动方向。</summary>
        static void ToCell(Direction direction, int line, int pos, out int row, out int col)
        {
            switch (direction)
            {
                case Direction.Up:
                    row = pos;
                    col = line;
                    break;
                case Direction.Down:
                    row = Size - 1 - pos;
                    col = line;
                    break;
                case Direction.Left:
                    row = line;
                    col = pos;
                    break;
                default: // Right
                    row = line;
                    col = Size - 1 - pos;
                    break;
            }
        }
    }
}
