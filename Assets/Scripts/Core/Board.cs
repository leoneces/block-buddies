using System.Collections.Generic;

namespace BlockBuddies.Core
{
    /// <summary>
    /// The playfield. x = 0..Width-1 (left to right), y = 0..Height-1 (bottom to top).
    /// Rows at y >= VisibleHeight are hidden spawn rows.
    /// Each cell stores 0 for empty, or (int)PieceType + 1.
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
        public bool Place(PieceType type, int rotation, int px, int py)
        {
            bool allHidden = true;
            foreach (var c in Tetromino.GetCells(type, rotation))
            {
                int x = px + c.X, y = py - c.Y;
                if (InBounds(x, y)) cells[x, y] = (int)type + 1;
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
