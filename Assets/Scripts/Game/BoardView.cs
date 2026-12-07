using System.Collections.Generic;
using BlockBuddies.Core;
using BlockBuddies.UI;
using UnityEngine;
using UnityEngine.UI;

namespace BlockBuddies.Game
{
    /// <summary>Draws the playfield as a grid of UI images: locked blocks, falling piece, ghost, and line clears.</summary>
    public class BoardView : MonoBehaviour
    {
        public RectTransform Frame { get; private set; }
        RectTransform well;
        RectTransform cellRoot;
        readonly Image[,] cells = new Image[Board.Width, Board.VisibleHeight];
        readonly int[,] shown = new int[Board.Width, Board.VisibleHeight];
        readonly int[,] desired = new int[Board.Width, Board.VisibleHeight];
        readonly List<Cell> scratch = new List<Cell>();
        readonly bool[] rowAnimating = new bool[Board.VisibleHeight];
        float cellSize = 40;
        Vector2 shakeOffset;
        float shakeAmount;
        Vector2 basePosition;

        // Faces: every block smiles; random blocks blink or glance around, the falling piece looks
        // where it moves, and everybody grins on line clears and at game over. Never sad.
        readonly Face[,] cellFace = new Face[Board.Width, Board.VisibleHeight];
        readonly float[,] cellFaceUntil = new float[Board.Width, Board.VisibleHeight];
        float nextIdleFace, happyUntil;
        bool celebrating;
        Face activeFace = Face.Smile;
        float activeFaceUntil, activeNextBlink;
        int lastX, lastY;
        const int FaceStep = 1000; // cell code = base value + face * FaceStep

        const int Empty = 0;
        const int GhostBase = 100;
        const int ActiveBase = 200;
        public const float Pad = 12f;

        public static BoardView Create(Transform parent)
        {
            var frame = UiFactory.Absolute(UiFactory.Rect("Board", parent));
            var view = frame.gameObject.AddComponent<BoardView>();
            view.Build(frame);
            return view;
        }

        void Build(RectTransform frame)
        {
            Frame = frame;
            // Separate canvas so per-frame cell changes don't rebuild the whole UI.
            var c = frame.gameObject.AddComponent<Canvas>();
            c.overrideSorting = false;

            var glow = UiFactory.Panel("Glow", frame, new Color(1, 1, 1, 0.95f));
            UiFactory.Stretch(glow.rectTransform);

            var wellImg = UiFactory.Panel("Well", frame, Palette.Well, 0.6f);
            well = UiFactory.Stretch(wellImg.rectTransform, Pad * 0.6f);

            cellRoot = UiFactory.Rect("Cells", frame);
            UiFactory.Stretch(cellRoot, Pad);

            var empty = SpriteFactory.EmptyCell();
            for (int y = 0; y < Board.VisibleHeight; y++)
            for (int x = 0; x < Board.Width; x++)
            {
                var img = UiFactory.Image($"c{x}_{y}", cellRoot, empty, new Color(1, 1, 1, 0.06f));
                var rt = img.rectTransform;
                rt.anchorMin = rt.anchorMax = Vector2.zero;
                rt.pivot = new Vector2(0.5f, 0.5f);
                cells[x, y] = img;
                shown[x, y] = Empty;
            }
            SetCellSize(cellSize);
        }

        public float CellSize => cellSize;
        public Vector2 FrameSize => new Vector2(cellSize * Board.Width + Pad * 2, cellSize * Board.VisibleHeight + Pad * 2);

        public void SetCellSize(float size)
        {
            cellSize = size;
            Frame.sizeDelta = FrameSize;
            for (int y = 0; y < Board.VisibleHeight; y++)
            for (int x = 0; x < Board.Width; x++)
            {
                var rt = cells[x, y].rectTransform;
                rt.anchoredPosition = new Vector2((x + 0.5f) * size, (y + 0.5f) * size);
                rt.sizeDelta = new Vector2(size, size);
            }
        }

        public void SetPosition(Vector2 center)
        {
            basePosition = center;
            Frame.anchoredPosition = basePosition + shakeOffset;
        }

        public void Shake(float amount) => shakeAmount = Mathf.Max(shakeAmount, amount);

        void Update()
        {
            if (shakeAmount > 0.1f)
            {
                shakeOffset = Random.insideUnitCircle * shakeAmount;
                shakeAmount = Mathf.MoveTowards(shakeAmount, 0, Time.unscaledDeltaTime * 60f);
            }
            else
            {
                shakeAmount = 0;
                shakeOffset = Vector2.zero;
            }
            var pos = basePosition + shakeOffset;
            if (Frame.anchoredPosition != pos) Frame.anchoredPosition = pos;
        }

        /// <summary>Screen-space-ish canvas position (in board parent space) of a cell center.</summary>
        public Vector2 CellCenter(int x, int y)
        {
            var size = FrameSize;
            return basePosition - size / 2 + new Vector2(Pad + (x + 0.5f) * cellSize, Pad + (y + 0.5f) * cellSize);
        }

        /// <summary>Everybody grins for a moment (line clears, new best).</summary>
        public void Cheer(float seconds) => happyUntil = Mathf.Max(happyUntil, Time.unscaledTime + seconds);

        /// <summary>Game over: the blocks grin until the next game starts ("good game!").</summary>
        public void SetCelebrating(bool on) => celebrating = on;

        void UpdateFaces(GameRules rules, float now)
        {
            // Idle life on the stack: a few random blocks blink or look around.
            if (now >= nextIdleFace)
            {
                nextIdleFace = now + Random.Range(0.12f, 0.35f);
                int x = Random.Range(0, Board.Width), y = Random.Range(0, Board.VisibleHeight);
                if (rules.Board[x, y] != 0 && now >= cellFaceUntil[x, y])
                {
                    float roll = Random.value;
                    if (roll < 0.65f) { cellFace[x, y] = Face.Blink; cellFaceUntil[x, y] = now + 0.14f; }
                    else
                    {
                        cellFace[x, y] = roll < 0.82f ? Face.LookLeft : Face.LookRight;
                        cellFaceUntil[x, y] = now + Random.Range(0.6f, 1.2f);
                    }
                }
            }

            // The falling piece looks where it is going, and blinks now and then.
            if (!rules.HasPiece) return;
            if (rules.Y > lastY) lastX = rules.X; // a new piece spawned higher up: no "look"
            if (rules.X != lastX)
            {
                activeFace = rules.X < lastX ? Face.LookLeft : Face.LookRight;
                activeFaceUntil = now + 0.45f;
            }
            else if (now >= activeNextBlink && now >= activeFaceUntil)
            {
                activeFace = Face.Blink;
                activeFaceUntil = now + 0.14f;
                activeNextBlink = now + Random.Range(1.5f, 4f);
            }
            lastX = rules.X;
            lastY = rules.Y;
        }

        public void Render(GameRules rules)
        {
            var b = rules.Board;
            float now = Time.unscaledTime;
            UpdateFaces(rules, now);
            bool happy = celebrating || now < happyUntil;
            for (int y = 0; y < Board.VisibleHeight; y++)
            for (int x = 0; x < Board.Width; x++)
            {
                int v = b[x, y];
                if (v != Empty)
                {
                    var f = happy ? Face.Happy : now < cellFaceUntil[x, y] ? cellFace[x, y] : Face.Smile;
                    v += (int)f * FaceStep;
                }
                desired[x, y] = v;
            }

            if (rules.HasPiece && !rules.IsGameOver)
            {
                int ghostY = rules.GhostY;
                Board.GetPieceCells(rules.Current, rules.Rotation, rules.X, ghostY, scratch);
                foreach (var c in scratch)
                    if (c.Y < Board.VisibleHeight && desired[c.X, c.Y] == 0)
                        desired[c.X, c.Y] = GhostBase + (int)rules.Current;

                var af = happy ? Face.Happy : now < activeFaceUntil ? activeFace : Face.Smile;
                Board.GetPieceCells(rules.Current, rules.Rotation, rules.X, rules.Y, scratch);
                foreach (var c in scratch)
                    if (c.Y >= 0 && c.Y < Board.VisibleHeight)
                        desired[c.X, c.Y] = ActiveBase + (int)rules.Current + (int)af * FaceStep;
            }

            for (int y = 0; y < Board.VisibleHeight; y++)
            for (int x = 0; x < Board.Width; x++)
            {
                if (desired[x, y] == shown[x, y]) continue;
                shown[x, y] = desired[x, y];
                Apply(cells[x, y], desired[x, y]);
            }

            AnimateClearingRows(rules);
        }

        static void Apply(Image img, int code)
        {
            var face = (Face)(code / FaceStep);
            int v = code % FaceStep;
            if (v == Empty)
            {
                img.sprite = SpriteFactory.EmptyCell();
                img.color = new Color(1, 1, 1, 0.06f);
            }
            else if (v >= ActiveBase)
            {
                img.sprite = SpriteFactory.Block((PieceType)(v - ActiveBase), face);
                img.color = Color.white;
            }
            else if (v >= GhostBase)
            {
                img.sprite = SpriteFactory.GhostBlock();
                var c = SpriteFactory.PieceColor((PieceType)(v - GhostBase));
                c.a = 0.55f;
                img.color = c;
            }
            else
            {
                img.sprite = SpriteFactory.Block((PieceType)(v - 1), face);
                img.color = Color.white;
            }
        }

        void AnimateClearingRows(GameRules rules)
        {
            for (int y = 0; y < Board.VisibleHeight; y++)
            {
                bool clearing = false;
                var rows = rules.ClearingRows;
                for (int i = 0; i < rows.Count; i++) // index loop: no per-frame allocations
                    if (rows[i] == y) { clearing = true; break; }

                if (clearing)
                {
                    float p = rules.ClearProgress;
                    bool blink = ((int)(p * 6)) % 2 == 0; // 3 gentle flashes over the (longer) clear
                    for (int x = 0; x < Board.Width; x++)
                    {
                        // Cells pop outward from the middle of the row.
                        float delay = Mathf.Abs(x - 4.5f) / 4.5f * 0.35f;
                        float local = Mathf.Clamp01((p - delay) / (1 - 0.35f));
                        float s = local < 0.4f ? 1 + local * 0.5f : Mathf.Lerp(1.2f, 0, (local - 0.4f) / 0.6f);
                        var img = cells[x, y];
                        img.rectTransform.localScale = new Vector3(s, s, 1);
                        img.color = blink ? Color.white : new Color(1f, 1f, 0.55f, 1f);
                    }
                    rowAnimating[y] = true;
                }
                else if (rowAnimating[y])
                {
                    rowAnimating[y] = false;
                    for (int x = 0; x < Board.Width; x++)
                    {
                        cells[x, y].rectTransform.localScale = Vector3.one;
                        shown[x, y] = -1; // force refresh
                    }
                }
            }
        }

        public void ForceRefresh()
        {
            for (int y = 0; y < Board.VisibleHeight; y++)
            for (int x = 0; x < Board.Width; x++)
                shown[x, y] = -1;
        }
    }
}
