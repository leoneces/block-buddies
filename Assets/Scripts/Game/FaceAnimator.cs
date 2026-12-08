using BlockBuddies.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BlockBuddies.Game
{
    /// <summary>
    /// Makes a small group of block Images (one piece: Hold, Next, or a title mascot) come alive:
    /// they blink now and then, glance left or right, and grin when told to. Never sad.
    /// Cheap: only swaps sprites when the expression changes.
    /// </summary>
    public class FaceAnimator : MonoBehaviour
    {
        public Image[] Targets;
        /// <summary>Optional Board.Up/Right/Down/Left join bits per target (one joined-up body).</summary>
        public int[] Joins;
        /// <summary>The target that wears the face; the others are plain body cells.</summary>
        public int FaceTarget;
        PieceType? type;
        Face face = Face.Smile;
        Face shown = Face.None;
        float until, nextChange, happyUntil;

        void OnEnable() => nextChange = Time.unscaledTime + Random.Range(0.5f, 3f);

        public void SetPiece(PieceType? t)
        {
            type = t;
            shown = Face.None; // force a sprite refresh
            Apply();
        }

        /// <summary>Big grin for a while (line clears, new best...).</summary>
        public void Cheer(float seconds)
        {
            happyUntil = Time.unscaledTime + seconds;
            Apply();
        }

        void Update()
        {
            if (!type.HasValue) return;
            float now = Time.unscaledTime;
            if (now >= until && face != Face.Smile) face = Face.Smile;
            if (now >= nextChange)
            {
                float roll = Random.value;
                if (roll < 0.6f) { face = Face.Blink; until = now + 0.14f; }
                else { face = roll < 0.8f ? Face.LookLeft : Face.LookRight; until = now + Random.Range(0.6f, 1.2f); }
                nextChange = now + Random.Range(1.8f, 4.5f);
            }
            Apply();
        }

        void Apply()
        {
            if (!type.HasValue || Targets == null) return;
            var f = Time.unscaledTime < happyUntil ? Face.Happy : face;
            if (f == shown) return;
            shown = f;
            for (int i = 0; i < Targets.Length; i++)
            {
                var img = Targets[i];
                if (img == null) continue;
                int join = Joins != null && i < Joins.Length ? Joins[i] : 0;
                img.sprite = SpriteFactory.Block(type.Value, i == FaceTarget ? f : Face.None, join);
            }
        }
    }
}
