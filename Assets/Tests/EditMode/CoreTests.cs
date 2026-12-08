using System.Collections.Generic;
using System.IO;
using BlockBuddies.Core;
using BlockBuddies.Data;
using NUnit.Framework;

namespace BlockBuddies.Tests
{
    public class TetrominoTests
    {
        [Test]
        public void EveryPieceKeepsItsBlockCountInEveryRotation()
        {
            int[] expected = { 4, 4, 4, 4, 4, 4, 4, 3, 3, 5, 5 };
            Assert.AreEqual(Tetromino.PieceCount, expected.Length);
            for (int t = 0; t < Tetromino.PieceCount; t++)
            {
                Assert.AreEqual(expected[t], Tetromino.CellCount((PieceType)t));
                Assert.LessOrEqual(expected[t], Tetromino.MaxCells);
                for (int r = 0; r < 4; r++)
                    Assert.AreEqual(expected[t], Tetromino.GetCells((PieceType)t, r).Length);
            }
        }

        [Test]
        public void StarLooksTheSameInEveryRotation()
        {
            for (int r = 1; r < 4; r++)
                CollectionAssert.AreEquivalent(Tetromino.GetCells(PieceType.Star, 0), Tetromino.GetCells(PieceType.Star, r));
        }

        [Test]
        public void MiniStandsUpInTheMiddleColumn()
        {
            foreach (var c in Tetromino.GetCells(PieceType.Mini, 1)) Assert.AreEqual(1, c.X);
        }

        [Test]
        public void ExtrasUseSimpleKicks()
        {
            foreach (var t in new[] { PieceType.Mini, PieceType.Corner, PieceType.Cup })
                Assert.AreEqual(4, Tetromino.GetKicks(t, 0, 1).Length);
            Assert.AreEqual(1, Tetromino.GetKicks(PieceType.Star, 0, 1).Length);
        }

        [Test]
        public void MiniRotatesAwayFromTheLeftWall()
        {
            var b = new Board();
            // Mini standing up in the left column: box x = -1, cells at x = 0.
            Assert.IsTrue(b.Fits(PieceType.Mini, 1, -1, 5));
            Assert.IsFalse(b.Fits(PieceType.Mini, 2, -1, 5)); // lying down needs a kick...
            bool kicked = false;
            foreach (var k in Tetromino.GetKicks(PieceType.Mini, 1, 2))
                if (b.Fits(PieceType.Mini, 2, -1 + k.X, 5 + k.Y)) { kicked = true; break; }
            Assert.IsTrue(kicked); // ...and gets one
        }

        [Test]
        public void FourClockwiseRotationsReturnToStart()
        {
            for (int t = 0; t < Tetromino.PieceCount; t++)
                CollectionAssert.AreEquivalent(Tetromino.GetCells((PieceType)t, 0), Tetromino.GetCells((PieceType)t, 4));
        }

        [Test]
        public void IPieceRightStateIsColumnTwo()
        {
            foreach (var c in Tetromino.GetCells(PieceType.I, 1)) Assert.AreEqual(2, c.X);
        }

        [Test]
        public void OPieceDoesNotMoveWhenRotated()
        {
            CollectionAssert.AreEquivalent(Tetromino.GetCells(PieceType.O, 0), Tetromino.GetCells(PieceType.O, 1));
        }

        [Test]
        public void KickTablesExistForAllAdjacentRotations()
        {
            for (int from = 0; from < 4; from++)
            {
                Assert.AreEqual(5, Tetromino.GetKicks(PieceType.T, from, (from + 1) % 4).Length);
                Assert.AreEqual(5, Tetromino.GetKicks(PieceType.I, from, (from + 3) % 4).Length);
            }
        }
    }

    public class BoardTests
    {
        static void FillRow(Board b, int y, int gapX = -1)
        {
            for (int x = 0; x < Board.Width; x++) if (x != gapX) b[x, y] = 1;
        }

        [Test]
        public void FullRowsAreFoundAndRemoved()
        {
            var b = new Board();
            FillRow(b, 0);
            FillRow(b, 1, gapX: 3);
            FillRow(b, 2);
            b[5, 3] = 4;

            var rows = new List<int>();
            b.FindFullRows(rows);
            CollectionAssert.AreEqual(new[] { 0, 2 }, rows);

            b.RemoveRows(rows);
            Assert.AreEqual(0, b[3, 0]);             // old row 1 dropped to row 0, gap kept
            Assert.AreEqual(1, b[0, 0]);
            Assert.AreEqual(4, b[5, 1]);             // block from row 3 moved down two rows
            Assert.AreEqual(0, b[5, 3]);
        }

        [Test]
        public void FourLinesClearAtOnce()
        {
            var b = new Board();
            for (int y = 0; y < 4; y++) FillRow(b, y);
            var rows = new List<int>();
            b.FindFullRows(rows);
            Assert.AreEqual(4, rows.Count);
            b.RemoveRows(rows);
            for (int y = 0; y < Board.Height; y++)
            for (int x = 0; x < Board.Width; x++)
                Assert.AreEqual(0, b[x, y]);
        }

        [Test]
        public void WallsAndFloorBlockPieces()
        {
            var b = new Board();
            Assert.IsTrue(b.Fits(PieceType.O, 0, 0, 1));
            Assert.IsFalse(b.Fits(PieceType.O, 0, -1, 1));
            Assert.IsFalse(b.Fits(PieceType.O, 0, Board.Width - 1, 1)); // right cell would be past the wall
            Assert.IsFalse(b.Fits(PieceType.O, 0, 0, 0)); // bottom cell would be at y = -1
        }
    }

    public class ScoringTests
    {
        [Test]
        public void LineScoresMultiplyByLevel()
        {
            Assert.AreEqual(100, Scoring.ForLines(1, 1));
            Assert.AreEqual(300, Scoring.ForLines(2, 1));
            Assert.AreEqual(500, Scoring.ForLines(3, 1));
            Assert.AreEqual(800, Scoring.ForLines(4, 1));
            Assert.AreEqual(2400, Scoring.ForLines(4, 3));
        }

        [Test]
        public void LevelGoesUpEveryTenLines()
        {
            Assert.AreEqual(1, Scoring.LevelForLines(0));
            Assert.AreEqual(1, Scoring.LevelForLines(9));
            Assert.AreEqual(2, Scoring.LevelForLines(10));
            Assert.AreEqual(4, Scoring.LevelForLines(35));
        }

        [Test]
        public void GravityGetsFaster()
        {
            Assert.AreEqual(1f, Scoring.SecondsPerRow(1), 0.0001f);
            for (int l = 2; l <= 15; l++)
                Assert.Less(Scoring.SecondsPerRow(l), Scoring.SecondsPerRow(l - 1));
        }
    }

    public class BuddyTests
    {
        static List<Cell> BoardCells(PieceType t, int r = 0)
        {
            var list = new List<Cell>();
            foreach (var c in Tetromino.GetCells(t, r)) list.Add(new Cell(c.X, -c.Y)); // y up
            return list;
        }

        [Test]
        public void CellValuesKeepTypeAndPieceNumber()
        {
            for (int t = 0; t < Tetromino.PieceCount; t++)
            {
                int v = Board.Encode((PieceType)t, 12345);
                Assert.AreEqual((PieceType)t, Board.TypeOf(v));
                Assert.AreEqual(12345, Board.PieceIdOf(v));
            }
            Assert.AreEqual(PieceType.I, Board.TypeOf(1)); // plain "type + 1" values still read right
            Assert.AreEqual(0, Board.PieceIdOf(1));
        }

        [Test]
        public void CellsOfOnePieceJoinButNeighborsDoNot()
        {
            var b = new Board();
            b.Place(PieceType.O, 0, 0, 1, 1);  // cells (0..1, 0..1)
            b.Place(PieceType.O, 0, 2, 1, 2);  // touching O, a different piece
            Assert.AreEqual(Board.Up | Board.Right, b.JoinMask(0, 0));
            Assert.AreEqual(Board.Down | Board.Left, b.JoinMask(1, 1));
            Assert.AreEqual(Board.Up | Board.Left, b.JoinMask(1, 0) & (Board.Up | Board.Left));
            Assert.AreEqual(0, b.JoinMask(1, 0) & Board.Right, "a different piece is not joined");
            b[5, 0] = 1; b[6, 0] = 1; // old-style values (no piece number) never join
            Assert.AreEqual(0, b.JoinMask(5, 0));
        }

        [Test]
        public void GroupJoinMaskMatchesBoardJoinMask()
        {
            for (int t = 0; t < Tetromino.PieceCount; t++)
            for (int r = 0; r < 4; r++)
            {
                var b = new Board();
                b.Place((PieceType)t, r, 3, 10, 7);
                var cells = new List<Cell>();
                Board.GetPieceCells((PieceType)t, r, 3, 10, cells);
                for (int i = 0; i < cells.Count; i++)
                    Assert.AreEqual(b.JoinMask(cells[i].X, cells[i].Y), Board.JoinMask(cells, i), $"{(PieceType)t} r{r} cell {i}");
            }
        }

        [Test]
        public void FaceSitsInTheMiddleOfEachBuddy()
        {
            var star = BoardCells(PieceType.Star);
            var f = star[Board.FaceIndex(star)];
            Assert.AreEqual(1, f.X); Assert.AreEqual(-1, f.Y); // the center of the plus

            var cup = BoardCells(PieceType.Cup);
            f = cup[Board.FaceIndex(cup)];
            Assert.AreEqual(1, f.X); Assert.AreEqual(-1, f.Y); // bottom middle of the U

            var mini = BoardCells(PieceType.Mini);
            Assert.AreEqual(1, mini[Board.FaceIndex(mini)].X);
        }

        [Test]
        public void FaceChoiceDoesNotDependOnCellOrder()
        {
            for (int t = 0; t < Tetromino.PieceCount; t++)
            {
                var a = BoardCells((PieceType)t);
                var b = new List<Cell>(a);
                b.Reverse();
                var fa = a[Board.FaceIndex(a)];
                var fb = b[Board.FaceIndex(b)];
                Assert.AreEqual(fa.X, fb.X, ((PieceType)t).ToString());
                Assert.AreEqual(fa.Y, fb.Y, ((PieceType)t).ToString());
            }
        }

        [Test]
        public void EachLockedPieceGetsItsOwnNumber()
        {
            var g = new GameRules(5) { LineClearDelay = 0 };
            g.Start();
            g.HardDrop();
            g.HardDrop();
            var ids = new HashSet<int>();
            for (int y = 0; y < Board.Height; y++)
            for (int x = 0; x < Board.Width; x++)
                if (g.Board[x, y] != 0) ids.Add(Board.PieceIdOf(g.Board[x, y]));
            Assert.AreEqual(2, ids.Count);
            Assert.IsFalse(ids.Contains(0));
        }
    }

    public class BagTests
    {
        [Test]
        public void EachBagHasEveryPieceOnce()
        {
            var bag = new BagRandomizer(42);
            for (int round = 0; round < 20; round++)
            {
                var seen = new HashSet<PieceType>();
                for (int i = 0; i < Tetromino.PieceCount; i++) Assert.IsTrue(seen.Add(bag.Next()));
            }
        }

        [Test]
        public void PeekMatchesNext()
        {
            var bag = new BagRandomizer(7);
            var p0 = bag.Peek(0);
            var p5 = bag.Peek(5);
            var p9 = bag.Peek(9);
            Assert.AreEqual(p0, bag.Next());
            for (int i = 1; i < 5; i++) bag.Next();
            Assert.AreEqual(p5, bag.Next());
            for (int i = 6; i < 9; i++) bag.Next();
            Assert.AreEqual(p9, bag.Next());
        }
    }

    public class GameRulesTests
    {
        static GameRules NewGame()
        {
            var g = new GameRules(123) { LineClearDelay = 0 };
            g.Start();
            return g;
        }

        [Test]
        public void BoardIsElevenWide()
        {
            Assert.AreEqual(11, Board.Width);
            Assert.AreEqual(20, Board.VisibleHeight);
        }

        [Test]
        public void PieceSpawnsAtTopOfVisibleArea()
        {
            var g = NewGame();
            Assert.IsTrue(g.HasPiece);
            int top = int.MinValue;
            foreach (var c in Tetromino.GetCells(g.Current, 0)) top = System.Math.Max(top, g.Y - c.Y);
            Assert.AreEqual(Board.VisibleHeight - 1, top);
        }

        [Test]
        public void EveryPieceSpawnsCenteredAtTheTop()
        {
            for (int t = 0; t < Tetromino.PieceCount; t++)
            {
                var type = (PieceType)t;
                GameRules g = null;
                for (int seed = 0; seed < 1000 && (g == null || g.Current != type); seed++)
                {
                    g = new GameRules(seed) { LineClearDelay = 0 };
                    g.Start();
                }
                Assert.AreEqual(type, g.Current, "no seed starts with " + type);

                int top = int.MinValue, minX = int.MaxValue, maxX = int.MinValue;
                foreach (var c in Tetromino.GetCells(type, 0))
                {
                    top = System.Math.Max(top, g.Y - c.Y);
                    minX = System.Math.Min(minX, g.X + c.X);
                    maxX = System.Math.Max(maxX, g.X + c.X);
                }
                Assert.AreEqual(Board.VisibleHeight - 1, top, type + " top row");
                int left = minX, right = Board.Width - 1 - maxX;
                Assert.LessOrEqual(System.Math.Abs(left - right), 1, type + " should be centered");
            }
        }

        [Test]
        public void HardDropLandsOnFloorAndScoresTwoPerRow()
        {
            var g = NewGame();
            int ghost = g.GhostY;
            int expectedRows = g.Y - ghost;
            int rows = g.HardDrop();
            Assert.AreEqual(expectedRows, rows);
            Assert.AreEqual(rows * 2, g.Score);
            Assert.IsTrue(g.HasPiece, "next piece should spawn");
        }

        [Test]
        public void PieceLocksAfterLockDelayOnTheFloor()
        {
            var g = NewGame();
            var first = g.Current;
            for (int i = 0; i < 200 && g.Current == first && g.Y > 0; i++) g.Tick(1f); // fall to floor
            // Now grounded: the lock delay must pass before a new piece appears.
            int placed = 0;
            for (int y = 0; y < Board.Height; y++)
            for (int x = 0; x < Board.Width; x++)
                if (g.Board[x, y] != 0) placed++;
            Assert.AreEqual(Tetromino.CellCount(first), placed);
        }

        [Test]
        public void HoldSwapsOncePerPiece()
        {
            var g = NewGame();
            var first = g.Current;
            Assert.IsTrue(g.Hold());
            Assert.AreEqual(first, g.HeldPiece);
            Assert.IsFalse(g.Hold(), "can't hold twice in a row");
            g.HardDrop();
            Assert.IsTrue(g.Hold());
            Assert.AreEqual(first, g.Current, "held piece comes back");
        }

        [Test]
        public void MovesStopAtWalls()
        {
            var g = NewGame();
            int moves = 0;
            while (g.MoveLeft()) moves++;
            Assert.Less(moves, 6);
            Assert.IsFalse(g.MoveLeft());
            while (g.MoveRight()) { }
            Assert.IsFalse(g.MoveRight());
        }

        [Test]
        public void ClearingLinesScoresAndCountsLines()
        {
            var g = NewGame();
            // Fill the bottom row except where the next piece's lowest cells will land: simpler to fill
            // everything but column 0..3 and drop a horizontal I there.
            while (g.Current != PieceType.I)
            {
                g.Hold();
                if (g.Current != PieceType.I) g.HardDrop();
                if (g.IsGameOver) Assert.Inconclusive("unlucky sequence");
                g.Board.Clear();
            }
            g.Board.Clear();
            for (int x = 4; x < Board.Width; x++) g.Board[x, 0] = 1;
            while (g.MoveLeft()) { }
            int before = g.Score;
            int clears = 0;
            g.LinesCleared += (n, p) => clears = n;
            g.HardDrop();
            Assert.AreEqual(1, clears);
            Assert.AreEqual(1, g.Lines);
            Assert.GreaterOrEqual(g.Score - before, 100);
        }

        [Test]
        public void StackingToTheTopEndsTheGame()
        {
            var g = NewGame();
            bool over = false;
            g.GameOver += () => over = true;
            for (int i = 0; i < 100 && !g.IsGameOver; i++) g.HardDrop();
            Assert.IsTrue(over);
            Assert.IsTrue(g.IsGameOver);
        }

        [Test]
        public void TWallKickFromLeftWall()
        {
            var g = NewGame();
            while (g.Current != PieceType.T)
            {
                g.HardDrop();
                g.Board.Clear();
            }
            Assert.IsTrue(g.RotateClockwise());   // T pointing right: its box hangs past the left wall
            while (g.MoveLeft()) { }
            Assert.AreEqual(-1, g.X);
            Assert.IsTrue(g.RotateClockwise(), "should kick away from the wall");
            Assert.AreEqual(2, g.Rotation);
            Assert.AreEqual(0, g.X, "kicked one column right");
        }
    }

    public class HighScoreStoreTests
    {
        string path;

        [SetUp]
        public void SetUp() => path = Path.Combine(Path.GetTempPath(), "bb_scores_test_" + System.Guid.NewGuid() + ".json");

        [TearDown]
        public void TearDown() { if (File.Exists(path)) File.Delete(path); }

        static ScoreEntry E(int s) => new ScoreEntry { score = s, lines = 1, level = 1, date = "2026-01-01" };

        [Test]
        public void KeepsTopTenSortedAndReturnsRank()
        {
            var store = new HighScoreStore(path);
            Assert.AreEqual(0, store.Submit(E(500)));
            Assert.AreEqual(0, store.Submit(E(900)));
            Assert.AreEqual(2, store.Submit(E(100)));
            for (int i = 0; i < 10; i++) store.Submit(E(200 + i));
            Assert.AreEqual(10, store.Entries.Count);
            Assert.AreEqual(900, store.Best);
            for (int i = 1; i < store.Entries.Count; i++)
                Assert.GreaterOrEqual(store.Entries[i - 1].score, store.Entries[i].score);
            Assert.AreEqual(-1, store.Submit(E(1)), "too low for the list");
            Assert.AreEqual(-1, store.Submit(E(0)), "zero never counts");
        }

        [Test]
        public void TiesGoBelowExistingScores()
        {
            var store = new HighScoreStore(path);
            store.Submit(E(500));
            Assert.AreEqual(1, store.Submit(E(500)));
        }

        [Test]
        public void ScoresSurviveReload()
        {
            var store = new HighScoreStore(path);
            store.Submit(E(1234));
            store.Submit(E(42));
            var again = new HighScoreStore(path);
            Assert.AreEqual(2, again.Entries.Count);
            Assert.AreEqual(1234, again.Best);
        }

        [Test]
        public void ResetClearsEverything()
        {
            var store = new HighScoreStore(path);
            store.Submit(E(1234));
            store.ResetAll();
            Assert.AreEqual(0, new HighScoreStore(path).Entries.Count);
        }
    }
}
