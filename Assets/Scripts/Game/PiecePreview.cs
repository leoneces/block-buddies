using BlockBuddies.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BlockBuddies.Game
{
    /// <summary>Shows one piece (for Hold and Next) centered in its rect.</summary>
    public class PiecePreview : MonoBehaviour
    {
        readonly Image[] blocks = new Image[Tetromino.MaxCells];
        FaceAnimator faces;
        PieceType? piece;
        bool dimmed;

        public static PiecePreview Create(Transform parent)
        {
            var rt = UI.UiFactory.Rect("Preview", parent);
            var p = rt.gameObject.AddComponent<PiecePreview>();
            for (int i = 0; i < Tetromino.MaxCells; i++)
            {
                var img = UI.UiFactory.Image("b" + i, rt, null, Color.white);
                img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                img.enabled = false;
                p.blocks[i] = img;
            }
            p.faces = rt.gameObject.AddComponent<FaceAnimator>();
            p.faces.Targets = p.blocks;
            return p;
        }

        public void Cheer(float seconds) => faces.Cheer(seconds);

        public void Set(PieceType? type, bool dim = false)
        {
            if (piece == type && dimmed == dim) return; // unchanged (size changes re-layout by themselves)
            bool newPiece = piece != type;
            piece = type;
            dimmed = dim;
            Layout();
            if (newPiece) faces.SetPiece(type);
        }

        void OnRectTransformDimensionsChange() => Layout();

        void Layout()
        {
            if (blocks[0] == null) return;
            if (!piece.HasValue)
            {
                foreach (var b in blocks) b.enabled = false;
                return;
            }
            var rect = ((RectTransform)transform).rect;
            var cellsDef = Tetromino.GetCells(piece.Value, 0);
            int minX = 9, maxX = -9, minY = 9, maxY = -9;
            foreach (var c in cellsDef)
            {
                minX = Mathf.Min(minX, c.X); maxX = Mathf.Max(maxX, c.X);
                minY = Mathf.Min(minY, c.Y); maxY = Mathf.Max(maxY, c.Y);
            }
            // Same block size for every piece, except tall ones (the 3-high Star) shrink to fit.
            float size = Mathf.Min(rect.width / 4.3f, rect.height / (Mathf.Max(2, maxY - minY + 1) + 0.6f));
            float ox = (minX + maxX + 1) / 2f, oy = (minY + maxY + 1) / 2f;
            for (int i = 0; i < blocks.Length; i++)
            {
                var b = blocks[i];
                if (i >= cellsDef.Length) { b.enabled = false; continue; }
                var c = cellsDef[i];
                b.enabled = true;
                b.color = dimmed ? new Color(0.55f, 0.55f, 0.6f, 0.6f) : Color.white;
                b.rectTransform.sizeDelta = new Vector2(size, size);
                b.rectTransform.anchoredPosition = new Vector2((c.X + 0.5f - ox) * size, -(c.Y + 0.5f - oy) * size);
            }
        }
    }
}
