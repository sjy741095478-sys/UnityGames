namespace Game2048.Core
{
    /// <summary>
    /// 一个数字方块。纯数据对象，不持有任何渲染引用，
    /// 视图层通过 <see cref="Id"/> 与它一一对应。
    /// </summary>
    public sealed class Tile
    {
        /// <summary>全局唯一标识，视图层用它来追踪同一个方块。</summary>
        public int Id { get; }

        public int Value { get; internal set; }

        /// <summary>行号，0 表示棋盘最上面一行。</summary>
        public int Row { get; internal set; }

        /// <summary>列号，0 表示最左一列。</summary>
        public int Col { get; internal set; }

        public Tile(int id, int value, int row, int col)
        {
            Id = id;
            Value = value;
            Row = row;
            Col = col;
        }

        public override string ToString()
        {
            return "Tile#" + Id + "(" + Value + ")@" + Row + "," + Col;
        }
    }
}
