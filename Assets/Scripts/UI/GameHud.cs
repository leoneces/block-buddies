using System.Collections.Generic;
using BlockBuddies.Core;
using BlockBuddies.Game;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BlockBuddies.UI
{
    /// <summary>Something tappable that isn't a round control button (the Hold box).</summary>
    public class TapTarget : MonoBehaviour, IPointerDownHandler
    {
        int presses;
        public void OnPointerDown(PointerEventData e) => presses++;
        public bool ConsumePress()
        {
            if (presses <= 0) return false;
            presses--;
            return true;
        }
        void OnDisable() => presses = 0;
    }

    /// <summary>
    /// Everything on screen during play: board, Hold, Next, score panel and the touch buttons.
    /// Lays itself out for landscape (tablet) or portrait (phone) whenever the screen size changes.
    /// </summary>
    public class GameHud : MonoBehaviour
    {
        public BoardView Board { get; private set; }
        public ControlButton Left, Right, Down, RotateCW, RotateCCW, HardDrop, Pause;
        public TapTarget HoldTap { get; private set; }

        RectTransform root;
        RectTransform holdPanel, nextPanel, statsPanel;
        Text holdLabel, holdHint, nextLabel;
        PiecePreview holdPreview;
        readonly List<PiecePreview> nextPreviews = new List<PiecePreview>();

        Text scoreLabel, scoreValue, bestLabel, bestValue, levelLabel, levelValue, linesLabel, linesValue;
        RectTransform newBestBadge;
        Text newBestText;
        bool newBest;
        const float Rows = Core.Board.VisibleHeight;
        Vector2 lastSize;

        /// <summary>How many upcoming pieces the Next box shows (owner asked for just one).</summary>
        const int NextShown = 1;

        public static GameHud Create(RectTransform parent)
        {
            var rt = UiFactory.Stretch(UiFactory.Rect("GameHud", parent));
            var hud = rt.gameObject.AddComponent<GameHud>();
            hud.Build(rt);
            return hud;
        }

        void Build(RectTransform rt)
        {
            root = rt;
            Board = BoardView.Create(rt);

            // Hold
            var hold = UiFactory.Panel("Hold", rt, Palette.Panel);
            hold.raycastTarget = true;
            holdPanel = UiFactory.Absolute(hold.rectTransform);
            HoldTap = hold.gameObject.AddComponent<TapTarget>();
            holdLabel = UiFactory.Text("Label", holdPanel, "HOLD", 40, Palette.Purple);
            holdHint = UiFactory.Text("Hint", holdPanel, "tap!", 28, Palette.Gray);
            holdPreview = PiecePreview.Create(holdPanel);

            // Next
            var next = UiFactory.Panel("Next", rt, Palette.Panel);
            nextPanel = UiFactory.Absolute(next.rectTransform);
            nextLabel = UiFactory.Text("Label", nextPanel, "NEXT", 40, Palette.Pink);
            for (int i = 0; i < NextShown; i++) nextPreviews.Add(PiecePreview.Create(nextPanel));

            // Stats
            var stats = UiFactory.Panel("Stats", rt, Palette.Panel);
            statsPanel = UiFactory.Absolute(stats.rectTransform);
            scoreLabel = UiFactory.Text("ScoreL", statsPanel, "SCORE", 34, Palette.Blue);
            scoreValue = UiFactory.Text("Score", statsPanel, "0", 64, Palette.Ink);
            bestLabel = UiFactory.Text("BestL", statsPanel, "BEST", 30, Palette.Orange);
            bestValue = UiFactory.Text("Best", statsPanel, "0", 40, Palette.Ink);
            bestValue.supportRichText = true;
            bestLabel.gameObject.SetActive(false); // "BEST" is part of the one-line value text
            levelLabel = UiFactory.Text("LevelL", statsPanel, "LEVEL", 30, Palette.Green);
            levelValue = UiFactory.Text("Level", statsPanel, "1", 48, Palette.Ink);
            linesLabel = UiFactory.Text("LinesL", statsPanel, "LINES", 30, Palette.Purple);
            linesValue = UiFactory.Text("Lines", statsPanel, "0", 48, Palette.Ink);
            foreach (var t in new[] { scoreValue, bestValue, levelValue, linesValue })
                t.horizontalOverflow = HorizontalWrapMode.Overflow;

            var badge = UiFactory.Panel("NewBest", statsPanel, Palette.Gold, 0.6f);
            newBestBadge = badge.rectTransform;
            newBestText = UiFactory.Text("Text", newBestBadge, "NEW BEST!", 30, Color.white, TextAnchor.MiddleCenter, true);
            UiFactory.Stretch(newBestText.rectTransform);
            newBestText.horizontalOverflow = HorizontalWrapMode.Overflow;
            newBestBadge.gameObject.SetActive(false);

            // Touch controls
            Left = ControlButton.Create(rt, "Left", SpriteFactory.IconLeft(), Palette.Blue);
            Right = ControlButton.Create(rt, "Right", SpriteFactory.IconRight(), Palette.Blue);
            Down = ControlButton.Create(rt, "SoftDrop", SpriteFactory.IconDown(), Palette.Green, "FAST");
            RotateCCW = ControlButton.Create(rt, "RotateCCW", SpriteFactory.IconRotateCCW(), Palette.Orange);
            RotateCW = ControlButton.Create(rt, "RotateCW", SpriteFactory.IconRotateCW(), Palette.Pink);
            HardDrop = ControlButton.Create(rt, "HardDrop", SpriteFactory.IconHardDrop(), Palette.Purple, "DROP", square: true);
            Pause = ControlButton.Create(rt, "Pause", SpriteFactory.IconPause(), new Color32(0x8E, 0x7C, 0xC3, 0xFF));
        }

        public IEnumerable<ControlButton> AllButtons => new[] { Left, Right, Down, RotateCW, RotateCCW, HardDrop, Pause };

        void LateUpdate()
        {
            var size = root.rect.size;
            if (size != lastSize && size.x > 0 && size.y > 0)
            {
                lastSize = size;
                if (size.x >= size.y) LayoutLandscape(size);
                else LayoutPortrait(size);
            }

            if (newBest)
            {
                float pulse = 1f + 0.08f * Mathf.Sin(Time.unscaledTime * 8f);
                newBestBadge.localScale = new Vector3(pulse, pulse, 1);
                scoreValue.color = Color.Lerp(Palette.Gold, Palette.Orange, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f));
            }
        }

        public void ForceLayout() => lastSize = Vector2.zero;

        // ---------- layouts ----------

        void LayoutLandscape(Vector2 s)
        {
            float W = s.x, H = s.y;
            const float m = 24;
            float cell = Mathf.Floor(Mathf.Min((H - 2 * m - 2 * BoardView.Pad) / Rows, W * 0.42f / Core.Board.Width));
            Board.SetCellSize(cell);
            Board.SetPosition(new Vector2(W / 2, H / 2));
            var bs = Board.FrameSize;

            float sideW = (W - bs.x) / 2 - 2 * m;
            float btn = Mathf.Clamp(Mathf.Min(sideW / 3.25f, H * 0.2f), 90f, 215f);
            float leftCx = m + sideW / 2;
            float rightCx = W - m - sideW / 2;
            float y0 = m + btn / 2 + CaptionSpace(btn);
            float clusterTop = y0 + btn * 0.62f + btn / 2;

            PlaceCluster(Left, Down, Right, leftCx, y0, btn, 1f);
            PlaceCluster(RotateCCW, HardDrop, RotateCW, rightCx, y0, btn, 1.08f);

            // Left column: Hold on top, stats below.
            float panelW = Mathf.Min(sideW, 420);
            float holdH = Mathf.Min(260, (H - clusterTop - 2 * m) * 0.42f);
            UiFactory.Place(holdPanel, leftCx, H - m - holdH / 2, panelW, holdH);
            LayoutHoldBox(panelW, holdH);

            float statsTop = H - m - holdH - 20;
            float statsBottom = clusterTop + 24;
            float statsH = Mathf.Max(200, statsTop - statsBottom);
            UiFactory.Place(statsPanel, leftCx, statsBottom + statsH / 2, panelW, statsH);
            LayoutStatsTall(panelW, statsH);

            // Right column: Pause in the corner, Next below.
            float pauseSize = Mathf.Clamp(btn * 0.62f, 80, 120);
            UiFactory.Place(Pause.Rect, W - m - pauseSize / 2, H - m - pauseSize / 2, pauseSize, pauseSize);

            float nextTop = H - m - pauseSize - 16;
            float nextH = Mathf.Min(holdH, nextTop - (clusterTop + 24)); // one piece: same size as Hold
            float nextW = Mathf.Min(sideW, 420);
            UiFactory.Place(nextPanel, rightCx, nextTop - nextH / 2, nextW, nextH);
            LayoutNextVertical(nextW, nextH);
        }

        void LayoutPortrait(Vector2 s)
        {
            float W = s.x, H = s.y;
            const float m = 20;
            float btn = Mathf.Clamp(Mathf.Min((W - 2 * m) / 6.7f, H * 0.085f), 90f, 190f);
            float y0 = m + btn / 2 + CaptionSpace(btn);
            float controlsTop = y0 + btn * 0.62f + btn / 2 + 8;

            float clusterHalf = btn * 1.6f;
            PlaceCluster(Left, Down, Right, m + clusterHalf, y0, btn, 1f);
            PlaceCluster(RotateCCW, HardDrop, RotateCW, W - m - clusterHalf, y0, btn, 1.06f);

            float hudH = Mathf.Clamp(H * 0.12f, 170f, 260f);
            float hudCy = H - m - hudH / 2;

            float pauseSize = Mathf.Clamp(hudH * 0.5f, 70f, 110f);
            float x = m;
            UiFactory.Place(Pause.Rect, x + pauseSize / 2, hudCy + hudH / 2 - pauseSize / 2, pauseSize, pauseSize);
            x += pauseSize + 12;

            float holdW = hudH * 0.95f;
            UiFactory.Place(holdPanel, x + holdW / 2, hudCy, holdW, hudH);
            LayoutHoldBox(holdW, hudH);
            x += holdW + 12;

            float nextW = holdW; // one piece: same size as Hold
            float nextX = W - m - nextW;
            UiFactory.Place(nextPanel, nextX + nextW / 2, hudCy, nextW, hudH);
            LayoutNextHorizontal(nextW, hudH);

            float statsW = nextX - 12 - x;
            UiFactory.Place(statsPanel, x + statsW / 2, hudCy, statsW, hudH);
            LayoutStatsCompact(statsW, hudH);

            float boardTop = H - m - hudH - 16;
            float boardBottom = controlsTop + 8;
            float availH = boardTop - boardBottom;
            float cell = Mathf.Floor(Mathf.Min((W - 2 * m - 2 * BoardView.Pad) / Core.Board.Width,
                (availH - 2 * BoardView.Pad) / Rows));
            Board.SetCellSize(cell);
            Board.SetPosition(new Vector2(W / 2, boardBottom + availH / 2));
        }

        /// <summary>Room under the lowest buttons for their FAST / DROP captions.</summary>
        static float CaptionSpace(float btn) => btn * 0.36f + 4;

        static void PlaceCluster(ControlButton leftB, ControlButton midB, ControlButton rightB, float cx, float y0, float btn, float rightScale)
        {
            float dx = btn * 1.08f;
            float upper = y0 + btn * 0.62f;
            UiFactory.Place(leftB.Rect, cx - dx, upper, btn, btn);
            UiFactory.Place(midB.Rect, cx, y0, btn, btn);
            float rb = btn * rightScale;
            UiFactory.Place(rightB.Rect, cx + dx + (rb - btn) * 0.3f, upper, rb, rb);
        }

        void LayoutHoldBox(float w, float h)
        {
            int font = Mathf.RoundToInt(Mathf.Clamp(h * 0.16f, 26, 42));
            SetChild(holdLabel.rectTransform, 0, h / 2 - h * 0.14f, w, h * 0.22f);
            holdLabel.fontSize = font;
            SetChild(holdHint.rectTransform, 0, -h / 2 + h * 0.11f, w, h * 0.18f);
            holdHint.fontSize = Mathf.RoundToInt(font * 0.7f);
            SetChild((RectTransform)holdPreview.transform, 0, -h * 0.02f, w * 0.8f, h * 0.48f);
        }

        void LayoutNextVertical(float w, float h)
        {
            float labelH = Mathf.Min(70, h * 0.14f);
            SetChild(nextLabel.rectTransform, 0, h / 2 - labelH / 2 - 10, w, labelH);
            nextLabel.fontSize = Mathf.RoundToInt(Mathf.Clamp(labelH * 0.6f, 26, 42));
            float slotH = (h - labelH - 30) / nextPreviews.Count;
            for (int i = 0; i < nextPreviews.Count; i++)
            {
                float cy = h / 2 - labelH - 10 - slotH * (i + 0.5f);
                float scale = i == 0 ? 1f : 0.8f;
                SetChild((RectTransform)nextPreviews[i].transform, 0, cy, Mathf.Min(w * 0.8f, slotH * 1.7f) * scale, slotH * 0.8f * scale);
            }
        }

        void LayoutNextHorizontal(float w, float h)
        {
            float labelH = h * 0.24f;
            SetChild(nextLabel.rectTransform, 0, h / 2 - labelH / 2 - 6, w, labelH);
            nextLabel.fontSize = Mathf.RoundToInt(Mathf.Clamp(labelH * 0.6f, 24, 40));
            float slotW = (w - 20) / nextPreviews.Count;
            float areaH = h - labelH - 16;
            for (int i = 0; i < nextPreviews.Count; i++)
            {
                float cx = -w / 2 + 10 + slotW * (i + 0.5f);
                float scale = i == 0 ? 1f : 0.8f;
                SetChild((RectTransform)nextPreviews[i].transform, cx, -labelH / 2 + 2, slotW * 0.92f * scale, areaH * 0.8f * scale);
            }
        }

        void LayoutStatsTall(float w, float h)
        {
            // Stacked: Score, a one-line "BEST 12,345", Level, Lines.
            float row = h / 3.9f;
            float top = h / 2 - row * 0.2f;
            int big = Mathf.RoundToInt(Mathf.Clamp(row * 0.48f, 32, 72));
            int small = Mathf.RoundToInt(Mathf.Clamp(row * 0.26f, 22, 36));

            float y = top;
            Group(scoreLabel, scoreValue, ref y, w, row * 1.2f, small, big);
            bestValue.fontSize = small;
            SetChild(bestValue.rectTransform, 0, y - row * 0.2f, w, row * 0.4f);
            y -= row * 0.5f;
            Group(levelLabel, levelValue, ref y, w, row, small, Mathf.RoundToInt(big * 0.85f));
            Group(linesLabel, linesValue, ref y, w, row, small, Mathf.RoundToInt(big * 0.85f));

            float badgeW = Mathf.Min(w * 0.8f, 260);
            SetChild(newBestBadge, 0, h / 2 - 4, badgeW, small * 1.7f);
            newBestText.fontSize = small;
        }

        void Group(Text label, Text value, ref float y, float w, float rowH, int smallFont, int bigFont)
        {
            label.fontSize = smallFont;
            value.fontSize = bigFont;
            SetChild(label.rectTransform, 0, y - rowH * 0.22f, w, rowH * 0.36f);
            SetChild(value.rectTransform, 0, y - rowH * 0.62f, w, rowH * 0.6f);
            y -= rowH;
        }

        void LayoutStatsCompact(float w, float h)
        {
            int small = Mathf.RoundToInt(Mathf.Clamp(h * 0.12f, 20, 32));
            int big = Mathf.RoundToInt(Mathf.Clamp(h * 0.26f, 34, 64));
            SetChild(scoreLabel.rectTransform, 0, h * 0.37f, w, h * 0.18f);
            scoreLabel.fontSize = small;
            SetChild(scoreValue.rectTransform, 0, h * 0.15f, w, h * 0.28f);
            scoreValue.fontSize = big;
            SetChild(bestValue.rectTransform, 0, -h * 0.04f, w, h * 0.14f);
            bestValue.fontSize = Mathf.RoundToInt(small * 0.9f);

            float colW = w / 2f;
            float labelY = -h * 0.2f, valueY = -h * 0.36f;
            PlaceStat(levelLabel, levelValue, -colW / 2, labelY, valueY, colW, h, small);
            PlaceStat(linesLabel, linesValue, colW / 2, labelY, valueY, colW, h, small);

            // Over the "SCORE" label, inside the panel: this panel touches the top of the screen in portrait,
            // so a badge on its top edge (as in the landscape layout) was cut off.
            SetChild(newBestBadge, 0, h * 0.37f, Mathf.Min(w * 0.9f, 240), small * 1.6f);
            newBestText.fontSize = small;
        }

        static void PlaceStat(Text label, Text value, float x, float labelY, float valueY, float colW, float h, int small)
        {
            label.fontSize = Mathf.RoundToInt(small * 0.85f);
            value.fontSize = Mathf.RoundToInt(small * 1.25f);
            SetChild(label.rectTransform, x, labelY, colW, h * 0.16f);
            SetChild(value.rectTransform, x, valueY, colW, h * 0.2f);
        }

        static void SetChild(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }

        // ---------- updates ----------

        static readonly string BestPrefix = "<color=#" + ColorUtility.ToHtmlStringRGB(Palette.Orange) + ">BEST</color>  ";

        public void Refresh(GameRules rules, int best)
        {
            Board.Render(rules);
            scoreValue.text = rules.Score.ToString("N0");
            bestValue.text = BestPrefix + Mathf.Max(best, rules.Score).ToString("N0");
            levelValue.text = rules.Level.ToString();
            linesValue.text = rules.Lines.ToString();
            holdPreview.Set(rules.HeldPiece, !rules.CanHold);
            for (int i = 0; i < nextPreviews.Count; i++)
                nextPreviews[i].Set(rules.IsGameOver ? (PieceType?)null : rules.PeekNext(i));
        }

        /// <summary>All the blocks (board, Hold, Next) grin for a while.</summary>
        public void Cheer(float seconds)
        {
            Board.Cheer(seconds);
            holdPreview.Cheer(seconds);
            foreach (var p in nextPreviews) p.Cheer(seconds);
        }

        public void SetNewBest(bool on)
        {
            newBest = on;
            newBestBadge.gameObject.SetActive(on);
            if (!on)
            {
                scoreValue.color = Palette.Ink;
                newBestBadge.localScale = Vector3.one;
            }
        }

        /// <summary>Position of the score text inside the given layer (for popups).</summary>
        public Vector2 ScorePosition => statsPanel.anchoredPosition;
        public Vector2 BoardPosition => Board.Frame.anchoredPosition;

        public void SetControlsVisible(bool on)
        {
            foreach (var b in AllButtons)
            {
                b.ResetState();
                b.gameObject.SetActive(on);
            }
        }
    }
}
