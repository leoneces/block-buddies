using System.Collections.Generic;

namespace BlockBuddies.Core
{
    /// <summary>
    /// The playfield. x = 0..Width-1 (left to right), y = 0..Height-1 (bottom to top).
    /// Rows at y >= VisibleHeight are hidden spawn rows.
    /// Each cell stores 0 for empty, or <see cref="Encode"/>(type, pieceId): the low 4 bits are
    /// (int)PieceType + 1 and the rest is the number of the piece it came from, so the view can
    /// draw each piece as one joined-up buddy. Piece id 0 means "not part of any piece".
    /// </summary>
    public class Board
    {
        public const int Width = 11; // one wider than the classic 10 (Block Buddies' own look)
        public const int VisibleHeight = 20;
        public const int Height = 24;

        readonly int[,] cells = new int[Width, Height];

        public int this[int x, int y]
        {
            get => cells[x, y];
            set => cells[x, y] = value;
        }

        const int TypeBits = 4, TypeMask = (1 << TypeBits) - 1;

        public static int Encode(PieceType type, int pieceId) => ((int)type + 1) | (pieceId << TypeBits);

        /// <summary>Piece type of a non-empty cell value.</summary>
        public static PieceType TypeOf(int value) => (PieceType)((value & TypeMask) - 1);

        /// <summary>Piece number of a non-empty cell value (0 = none).</summary>
        public static int PieceIdOf(int value) => value >> TypeBits;

        /// <summary>True when two cells are filled and belong to the same piece.</summary>
        public static bool SamePiece(int a, int b) => a != 0 && b != 0 && PieceIdOf(a) != 0 && PieceIdOf(a) == PieceIdOf(b);

        // Neighbor bits for joined-up drawing.
        public const int Up = 1, Right = 2, Down = 4, Left = 8;

        /// <summary>
        /// Which of (x, y)'s neighbors belong to the same piece, as Up/Right/Down/Left bits.
        /// </summary>
        public int JoinMask(int x, int y)
        {
            int v = cells[x, y];
            if (v == 0) return 0;
            int m = 0;
            if (y + 1 < Height && SamePiece(v, cells[x, y + 1])) m |= Up;
            if (x + 1 < Width && SamePiece(v, cells[x + 1, y])) m |= Right;
            if (y > 0 && SamePiece(v, cells[x, y - 1])) m |= Down;
            if (x > 0 && SamePiece(v, cells[x - 1, y])) m |= Left;
            return m;
        }

        /// <summary>Up/Right/Down/Left bits for cell i of a group of cells (all one piece).</summary>
        public static int JoinMask(IList<Cell> group, int i)
        {
            var c = group[i];
            int m = 0;
            for (int j = 0; j < group.Count; j++)
            {
                var o = group[j];
                if (o.X == c.X && o.Y == c.Y + 1) m |= Up;
                else if (o.X == c.X + 1 && o.Y == c.Y) m |= Right;
                else if (o.X == c.X && o.Y == c.Y - 1) m |= Down;
                else if (o.X == c.X - 1 && o.Y == c.Y) m |= Left;
            }
            return m;
        }

        /// <summary>
        /// The cell of a group that wears the buddy's face: the one nearest the group's middle
        /// (ties: the higher one, then the left one). Works with y up (board) cells.
        /// </summary>
        public static int FaceIndex(IList<Cell> group)
        {
            if (group.Count == 0) return -1;
            float sx = 0, sy = 0;
            foreach (var c in group) { sx += c.X; sy += c.Y; }
            sx /= group.Count; sy /= group.Count;
            int best = 0;
            float bestD = float.MaxValue;
            for (int i = 0; i < group.Count; i++)
            {
                var c = group[i];
                float d = (c.X - sx) * (c.X - sx) + (c.Y - sy) * (c.Y - sy);
                var b = group[best];
                if (d < bestD - 1e-4f || (d < bestD + 1e-4f && (c.Y > b.Y || (c.Y == b.Y && c.X < b.X))))
                {
                    best = i;
                    bestD = d;
                }
            }
            return best;
        }

        public static bool InBounds(int x, int y) => x >= 0 && x < Width && y >= 0 && y < Height;

        public bool IsFree(int x, int y) => InBounds(x, y) && cells[x, y] == 0;

        /// <summary>Board cells covered by a piece whose box top-left is at (px, py).</summary>
        public static void GetPieceCells(PieceType type, int rotation, int px, int py, List<Cell> result)
        {
            result.Clear();
            foreach (var c in Tetromino.GetCells(type, rotation))
                result.Add(new Cell(px + c.X, py - c.Y));
        }

        public bool Fits(PieceType type, int rotation, int px, int py)
        {
            foreach (var c in Tetromino.GetCells(type, rotation))
                if (!IsFree(px + c.X, py - c.Y)) return false;
            return true;
        }

        /// <summary>Writes the piece into the board. Returns true if every cell is above the visible area.</summary>
        public bool Place(PieceType type, int rotation, int px, int py, int pieceId = 0)
        {
            int value = Encode(type, pieceId);
            bool allHidden = true;
            foreach (var c in Tetromino.GetCells(type, rotation))
            {
                int x = px + c.X, y = py - c.Y;
                if (InBounds(x, y)) cells[x, y] = value;
                if (y < VisibleHeight) allHidden = false;
            }
            return allHidden;
        }

        public bool IsRowFull(int y)
        {
            for (int x = 0; x < Width; x++)
                if (cells[x, y] == 0) return false;
            return true;
        }

        public void FindFullRows(List<int> rows)
        {
            rows.Clear();
            for (int y = 0; y < Height; y++)
                if (IsRowFull(y)) rows.Add(y);
        }

        /// <summary>Removes the given rows (any order) and moves everything above them down.</summary>
        public void RemoveRows(List<int> rows)
        {
            if (rows.Count == 0) return;
            var remove = new bool[Height];
            foreach (var r in rows) remove[r] = true;
            int write = 0;
            for (int read = 0; read < Height; read++)
            {
                if (remove[read]) continue;
                if (write != read)
                    for (int x = 0; x < Width; x++) cells[x, write] = cells[x, read];
                write++;
            }
            for (; write < Height; write++)
                for (int x = 0; x < Width; x++) cells[x, write] = 0;
        }

        public void Clear()
        {
            for (int x = 0; x < Width; x++)
                for (int y = 0; y < Height; y++) cells[x, y] = 0;
        }
    }
}
