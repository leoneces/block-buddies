using System;
using System.Collections.Generic;

namespace BlockBuddies.Core
{
    /// <summary>
    /// One game: falling piece, gravity, lock delay, hold, next queue, line clears, scoring, game over.
    /// Has no Unity dependencies, so it can be unit tested.
    /// </summary>
    public class GameRules
    {
        public const int NextPreviewCount = 3;
        public const int SpawnTopRow = Board.VisibleHeight - 1;

        public Board Board { get; } = new Board();

        public bool HasPiece { get; private set; }
        public PieceType Current { get; private set; }
        public int Rotation { get; private set; }
        public int X { get; private set; }
        public int Y { get; private set; }

        public PieceType? HeldPiece { get; private set; }
        public bool CanHold { get; private set; }

        public int Score { get; private set; }
        public int Lines { get; private set; }
        public int Level { get; private set; }
        public int StartLevel { get; }
        public bool IsGameOver { get; private set; }

        /// <summary>Set by input while the soft drop control is held.</summary>
        public bool SoftDrop { get; set; }

        /// <summary>
        /// How many times faster than gravity the piece falls while soft drop is held.
        /// The standard is 20x. The owner found that too fast twice: first 20 / 1.5, now 7x
        /// (about half the previous speed): roughly 7 rows a second at level 1.
        /// </summary>
        public float SoftDropSpeed = 7f;
        public float MinSoftDropSecondsPerRow = 0.07f;

        public float LockDelay = 0.5f;
        public int MaxLockResets = 15;
        /// <summary>How long full rows stay on screen for the clear animation (owner: "take a little longer").</summary>
        public float LineClearDelay = 0.65f;

        public IReadOnlyList<int> ClearingRows => clearingRows;
        public bool IsClearing => clearingRows.Count > 0;
        /// <summary>0 → 1 while the line clear animation runs.</summary>
        public float ClearProgress => LineClearDelay <= 0 ? 1 : 1 - Math.Max(0, clearTimer) / LineClearDelay;

        /// <summary>Raised after lines are found full: (number of lines, points gained).</summary>
        public event Action<int, int> LinesCleared;
        public event Action Locked;
        public event Action<int> LevelChanged;
        public event Action GameOver;
        public event Action Spawned;
        public event Action<int> HardDropped;
        public event Action Held;

        readonly BagRandomizer bag;
        readonly List<int> clearingRows = new List<int>();
        float clearTimer;
        float gravityTimer;
        float lockTimer;
        int lockResets;
        int lowestY;

        public GameRules(int seed, int startLevel = 1)
        {
            bag = new BagRandomizer(seed);
            StartLevel = Math.Max(1, startLevel);
            Level = StartLevel;
        }

        public void Start()
        {
            if (!HasPiece && !IsGameOver) Spawn(bag.Next());
        }

        public PieceType PeekNext(int index) => bag.Peek(index);

        public bool IsGrounded => HasPiece && !Board.Fits(Current, Rotation, X, Y - 1);

        public int GhostY
        {
            get
            {
                if (!HasPiece) return Y;
                int y = Y;
                while (Board.Fits(Current, Rotation, X, y - 1)) y--;
                return y;
            }
        }

        public void Tick(float dt)
        {
            if (IsGameOver) return;

            if (IsClearing)
            {
                clearTimer -= dt;
                if (clearTimer <= 0) FinishClear();
                return;
            }

            if (!HasPiece) return;

            float interval = Scoring.SecondsPerRow(Level);
            if (SoftDrop) interval = Math.Min(interval, Math.Max(interval / SoftDropSpeed, MinSoftDropSecondsPerRow));

            gravityTimer += dt;
            while (gravityTimer >= interval)
            {
                gravityTimer -= interval;
                if (Board.Fits(Current, Rotation, X, Y - 1))
                {
                    Y--;
                    if (SoftDrop) Score += Scoring.SoftDropPerCell;
                    OnFellToRow();
                }
                else
                {
                    gravityTimer = 0;
                    break;
                }
            }

            if (IsGrounded)
            {
                lockTimer += dt;
                if (lockTimer >= LockDelay) LockPiece();
            }
        }

        void OnFellToRow()
        {
            lockTimer = 0;
            if (Y < lowestY)
            {
                lowestY = Y;
                lockResets = 0;
            }
        }

        bool CanAct => HasPiece && !IsGameOver && !IsClearing;

        public bool MoveLeft() => TryShift(-1);
        public bool MoveRight() => TryShift(1);

        bool TryShift(int dx)
        {
            if (!CanAct || !Board.Fits(Current, Rotation, X + dx, Y)) return false;
            X += dx;
            AfterManipulation();
            return true;
        }

        public bool RotateClockwise() => TryRotate(1);
        public bool RotateCounterClockwise() => TryRotate(-1);

        bool TryRotate(int dir)
        {
            if (!CanAct) return false;
            int to = (Rotation + dir + 4) % 4;
            foreach (var k in Tetromino.GetKicks(Current, Rotation, to))
            {
                if (Board.Fits(Current, to, X + k.X, Y + k.Y))
                {
                    Rotation = to;
                    X += k.X;
                    Y += k.Y;
                    if (Y < lowestY) { lowestY = Y; lockResets = 0; }
                    AfterManipulation();
                    return true;
                }
            }
            return false;
        }

        void AfterManipulation()
        {
            if (lockTimer > 0 || IsGrounded)
            {
                if (lockResets < MaxLockResets)
                {
                    lockResets++;
                    lockTimer = 0;
                }
                else if (IsGrounded)
                {
                    LockPiece();
                }
            }
        }

        /// <summary>Drops the piece straight down and locks it. Returns rows dropped.</summary>
        public int HardDrop()
        {
            if (!CanAct) return 0;
            int target = GhostY;
            int distance = Y - target;
            Y = target;
            Score += distance * Scoring.HardDropPerCell;
            HardDropped?.Invoke(distance);
            LockPiece();
            return distance;
        }

        public bool Hold()
        {
            if (!CanAct || !CanHold) return false;
            var current = Current;
            if (HeldPiece.HasValue)
            {
                var swap = HeldPiece.Value;
                HeldPiece = current;
                Spawn(swap);
            }
            else
            {
                HeldPiece = current;
                Spawn(bag.Next());
            }
            CanHold = false;
            Held?.Invoke();
            return true;
        }

        int pieceCounter;

        void LockPiece()
        {
            if (!HasPiece) return;
            pieceCounter = pieceCounter % 1000000 + 1; // numbers each locked piece (joined-up drawing)
            bool allHidden = Board.Place(Current, Rotation, X, Y, pieceCounter);
            HasPiece = false;
            Locked?.Invoke();

            Board.FindFullRows(clearingRows);
            if (clearingRows.Count == 0)
            {
                if (allHidden) { EndGame(); return; }
                Spawn(bag.Next());
                return;
            }

            int n = clearingRows.Count;
            int gained = Scoring.ForLines(n, Level);
            Score += gained;
            Lines += n;
            int newLevel = Scoring.LevelForLines(Lines, StartLevel);
            LinesCleared?.Invoke(n, gained);
            if (newLevel != Level)
            {
                Level = newLevel;
                LevelChanged?.Invoke(Level);
            }

            if (LineClearDelay <= 0) FinishClear();
            else clearTimer = LineClearDelay;
        }

        void FinishClear()
        {
            Board.RemoveRows(clearingRows);
            clearingRows.Clear();
            Spawn(bag.Next());
        }

        void Spawn(PieceType type)
        {
            int minRow = int.MaxValue;
            foreach (var c in Tetromino.GetCells(type, 0)) minRow = Math.Min(minRow, c.Y);

            Current = type;
            Rotation = 0;
            X = (Board.Width - Tetromino.BoxSize(type)) / 2; // centered on the 11-wide board
            Y = SpawnTopRow + minRow;

            if (!Board.Fits(type, 0, X, Y))
            {
                if (Board.Fits(type, 0, X, Y + 1)) Y++;
                else
                {
                    HasPiece = false;
                    EndGame();
                    return;
                }
            }

            HasPiece = true;
            CanHold = true;
            gravityTimer = 0;
            lockTimer = 0;
            lockResets = 0;
            lowestY = Y;
            Spawned?.Invoke();
        }

        void EndGame()
        {
            if (IsGameOver) return;
            IsGameOver = true;
            GameOver?.Invoke();
        }
    }
}
