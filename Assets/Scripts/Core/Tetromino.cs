using System.Collections.Generic;

namespace BlockBuddies.Core
{
    /// <summary>
    /// The seven classic four-block pieces, plus the Block Buddies extras:
    /// Mini (3 in a row), Corner (3-block L), Cup (5-block U) and Star (5-block plus).
    /// </summary>
    public enum PieceType { I = 0, O = 1, T = 2, S = 3, Z = 4, J = 5, L = 6, Mini = 7, Corner = 8, Cup = 9, Star = 10 }

    public struct Cell
    {
        public int X, Y;
        public Cell(int x, int y) { X = x; Y = y; }
        public override string ToString() => $"({X},{Y})";
    }

    /// <summary>
    /// Piece shapes and the rotation system with wall kicks (standard kicks for the classic
    /// pieces, a simple left/right/up kick for the extras).
    /// Shape cells are given in a square box with y pointing DOWN (row 0 = top),
    /// which matches the way the shapes are usually drawn. Rotation is a pure
    /// rotation inside the box. Kick offsets use y pointing UP (board space).
    /// </summary>
    public static class Tetromino
    {
        public const int PieceCount = 11;

        static readonly int[] BoxSizes = { 4, 2, 3, 3, 3, 3, 3, 3, 2, 3, 3 };

        // State 0 (spawn) cells, y-down inside the box.
        static readonly Cell[][] SpawnCells =
        {
            new[] { new Cell(0, 1), new Cell(1, 1), new Cell(2, 1), new Cell(3, 1) }, // I
            new[] { new Cell(0, 0), new Cell(1, 0), new Cell(0, 1), new Cell(1, 1) }, // O
            new[] { new Cell(1, 0), new Cell(0, 1), new Cell(1, 1), new Cell(2, 1) }, // T
            new[] { new Cell(1, 0), new Cell(2, 0), new Cell(0, 1), new Cell(1, 1) }, // S
            new[] { new Cell(0, 0), new Cell(1, 0), new Cell(1, 1), new Cell(2, 1) }, // Z
            new[] { new Cell(0, 0), new Cell(0, 1), new Cell(1, 1), new Cell(2, 1) }, // J
            new[] { new Cell(2, 0), new Cell(0, 1), new Cell(1, 1), new Cell(2, 1) }, // L
            new[] { new Cell(0, 1), new Cell(1, 1), new Cell(2, 1) },                 // Mini
            new[] { new Cell(0, 0), new Cell(0, 1), new Cell(1, 1) },                 // Corner
            new[] { new Cell(0, 0), new Cell(2, 0), new Cell(0, 1), new Cell(1, 1), new Cell(2, 1) }, // Cup
            new[] { new Cell(1, 0), new Cell(0, 1), new Cell(1, 1), new Cell(2, 1), new Cell(1, 2) }, // Star
        };

        // [type][rotation] -> cells (y-down in box)
        static readonly Cell[][][] Shapes = BuildShapes();

        static Cell[][][] BuildShapes()
        {
            var all = new Cell[PieceCount][][];
            for (int t = 0; t < PieceCount; t++)
            {
                int n = BoxSizes[t];
                all[t] = new Cell[4][];
                all[t][0] = SpawnCells[t];
                for (int r = 1; r < 4; r++)
                {
                    var prev = all[t][r - 1];
                    var next = new Cell[prev.Length];
                    for (int i = 0; i < prev.Length; i++)
                        next[i] = new Cell(n - 1 - prev[i].Y, prev[i].X); // clockwise, y-down
                    all[t][r] = next;
                }
            }
            return all;
        }

        public static int BoxSize(PieceType t) => BoxSizes[(int)t];

        /// <summary>Cells for a piece in a rotation state, y-down inside its box.</summary>
        public static Cell[] GetCells(PieceType t, int rotation) => Shapes[(int)t][((rotation % 4) + 4) % 4];

        // Kick tables (x right, y up). Key = from * 4 + to.
        static readonly Dictionary<int, Cell[]> KicksJLSTZ = new Dictionary<int, Cell[]>
        {
            { K(0, 1), C((0,0),(-1,0),(-1, 1),(0,-2),(-1,-2)) },
            { K(1, 0), C((0,0),( 1,0),( 1,-1),(0, 2),( 1, 2)) },
            { K(1, 2), C((0,0),( 1,0),( 1,-1),(0, 2),( 1, 2)) },
            { K(2, 1), C((0,0),(-1,0),(-1, 1),(0,-2),(-1,-2)) },
            { K(2, 3), C((0,0),( 1,0),( 1, 1),(0,-2),( 1,-2)) },
            { K(3, 2), C((0,0),(-1,0),(-1,-1),(0, 2),(-1, 2)) },
            { K(3, 0), C((0,0),(-1,0),(-1,-1),(0, 2),(-1, 2)) },
            { K(0, 3), C((0,0),( 1,0),( 1, 1),(0,-2),( 1,-2)) },
        };

        static readonly Dictionary<int, Cell[]> KicksI = new Dictionary<int, Cell[]>
        {
            { K(0, 1), C((0,0),(-2,0),( 1,0),(-2,-1),( 1, 2)) },
            { K(1, 0), C((0,0),( 2,0),(-1,0),( 2, 1),(-1,-2)) },
            { K(1, 2), C((0,0),(-1,0),( 2,0),(-1, 2),( 2,-1)) },
            { K(2, 1), C((0,0),( 1,0),(-2,0),( 1,-2),(-2, 1)) },
            { K(2, 3), C((0,0),( 2,0),(-1,0),( 2, 1),(-1,-2)) },
            { K(3, 2), C((0,0),(-2,0),( 1,0),(-2,-1),( 1, 2)) },
            { K(3, 0), C((0,0),( 1,0),(-2,0),( 1,-2),(-2, 1)) },
            { K(0, 3), C((0,0),(-1,0),( 2,0),(-1, 2),( 2,-1)) },
        };

        static readonly Cell[] NoKick = { new Cell(0, 0) };

        // The extras: stay put, else one step left, one right, or one up.
        static readonly Cell[] SimpleKicks = C((0, 0), (-1, 0), (1, 0), (0, 1));

        /// <summary>Number of blocks in a piece (3, 4 or 5).</summary>
        public static int CellCount(PieceType t) => SpawnCells[(int)t].Length;

        /// <summary>The largest piece's block count (for preview pools).</summary>
        public const int MaxCells = 5;

        static int K(int from, int to) => from * 4 + to;

        static Cell[] C(params (int x, int y)[] v)
        {
            var r = new Cell[v.Length];
            for (int i = 0; i < v.Length; i++) r[i] = new Cell(v[i].x, v[i].y);
            return r;
        }

        /// <summary>Kick offsets to try, in order, when rotating from one state to another.</summary>
        public static Cell[] GetKicks(PieceType t, int from, int to)
        {
            if (t == PieceType.O || t == PieceType.Star) return NoKick; // look the same in every rotation
            if (t >= PieceType.Mini) return SimpleKicks;
            var table = t == PieceType.I ? KicksI : KicksJLSTZ;
            return table.TryGetValue(K(from, to), out var kicks) ? kicks : NoKick;
        }
    }
}
