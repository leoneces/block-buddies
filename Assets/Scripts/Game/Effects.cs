using System.Collections.Generic;
using BlockBuddies.UI;
using UnityEngine;
using UnityEngine.UI;

namespace BlockBuddies.Game
{
    /// <summary>Confetti, pop-up words, screen flash. All built from UI images on a top layer.</summary>
    public class Effects : MonoBehaviour
    {
        class Particle
        {
            public Image Img;
            public Vector2 Pos, Vel;
            public float Rot, Spin, Life, MaxLife;
        }

        class Popup
        {
            public Text Text;
            public Vector2 Start;
            public float Age, Duration, Size;
        }

        RectTransform layer;
        RectTransform screenArea; // full-screen rect (FillScreen), for edge-to-edge effects
        readonly Vector3[] corners = new Vector3[4];
        Image flash;
        float flashAlpha;
        readonly List<Particle> particles = new List<Particle>();
        readonly Stack<Image> pool = new Stack<Image>();
        readonly List<Popup> popups = new List<Popup>();

        static readonly Color[] ConfettiColors =
        {
            Palette.Gold, Palette.Pink, Palette.Blue, Palette.Green, Palette.Orange, Palette.Purple,
            new Color32(0x3F, 0xD4, 0xFF, 0xFF),
        };

        public static Effects Create(RectTransform parent)
        {
            var layer = UiFactory.Stretch(UiFactory.Rect("Effects", parent));
            var fx = layer.gameObject.AddComponent<Effects>();
            fx.layer = layer;
            fx.flash = UiFactory.Image("Flash", layer, null, new Color(1, 1, 1, 0));
            UiFactory.Stretch(fx.flash.rectTransform);
            fx.flash.gameObject.AddComponent<FillScreen>(); // flash reaches behind the camera hole too
            fx.flash.enabled = false;

            // The layer itself stays in the safe area so popups line up with the board;
            // this invisible rect tells us where the real screen edges are.
            fx.screenArea = UiFactory.Rect("ScreenArea", layer);
            fx.screenArea.gameObject.AddComponent<FillScreen>();
            return fx;
        }

        Vector2 Size => layer.rect.size;

        /// <summary>The whole screen in this layer's coordinates (origin = layer's bottom-left).</summary>
        Rect ScreenRect
        {
            get
            {
                screenArea.GetWorldCorners(corners);
                Vector2 min = layer.InverseTransformPoint(corners[0]);
                Vector2 max = layer.InverseTransformPoint(corners[2]);
                var origin = layer.rect.min;
                return Rect.MinMaxRect(min.x - origin.x, min.y - origin.y, max.x - origin.x, max.y - origin.y);
            }
        }

        public void Flash(float strength = 0.6f)
        {
            flashAlpha = Mathf.Max(flashAlpha, strength);
            flash.enabled = true;
        }

        /// <summary>Burst of confetti. origin is in layer coordinates (0,0 = bottom-left), or null for a full-screen shower.</summary>
        public void Confetti(int count, Vector2? origin = null)
        {
            var screen = ScreenRect;
            for (int i = 0; i < count; i++)
            {
                var img = pool.Count > 0 ? pool.Pop() : NewPiece();
                img.gameObject.SetActive(true);
                img.color = ConfettiColors[Random.Range(0, ConfettiColors.Length)];
                img.sprite = Random.value < 0.35f ? SpriteFactory.IconStar()
                    : Random.value < 0.5f ? SpriteFactory.Circle() : null;
                float s = Random.Range(18f, 34f);
                img.rectTransform.sizeDelta = img.sprite == null ? new Vector2(s, s * 0.55f) : new Vector2(s * 1.3f, s * 1.3f);

                var p = new Particle { Img = img, MaxLife = Random.Range(1.8f, 3f) };
                if (origin.HasValue)
                {
                    p.Pos = origin.Value;
                    float a = Random.Range(20f, 160f) * Mathf.Deg2Rad;
                    float speed = Random.Range(500f, 1300f);
                    p.Vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * speed;
                }
                else
                {
                    p.Pos = new Vector2(Random.Range(screen.xMin, screen.xMax), screen.yMax + Random.Range(10f, 300f));
                    p.Vel = new Vector2(Random.Range(-150f, 150f), Random.Range(-500f, -150f));
                    p.MaxLife = Random.Range(2.5f, 4f);
                }
                p.Rot = Random.Range(0, 360f);
                p.Spin = Random.Range(-540f, 540f);
                particles.Add(p);
            }
        }

        Image NewPiece()
        {
            var img = UiFactory.Image("Confetti", layer, null, Color.white);
            img.rectTransform.anchorMin = img.rectTransform.anchorMax = Vector2.zero;
            return img;
        }

        /// <summary>A big bouncy word that floats up and fades.</summary>
        public void Pop(string text, Color color, Vector2 position, int size = 90, float duration = 1.3f)
        {
            var t = UiFactory.Text("Popup", layer, text, size, color, TextAnchor.MiddleCenter, true);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            var rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.sizeDelta = new Vector2(1200, size * 1.6f);
            rt.anchoredPosition = position;
            rt.localScale = Vector3.zero;
            popups.Add(new Popup { Text = t, Start = position, Duration = duration, Size = size });
        }

        public void PopCenter(string text, Color color, int size = 100, float duration = 1.4f) =>
            Pop(text, color, Size / 2 + new Vector2(0, Size.y * 0.1f), size, duration);

        public void ClearAll()
        {
            foreach (var p in particles) { p.Img.gameObject.SetActive(false); pool.Push(p.Img); }
            particles.Clear();
            foreach (var p in popups) Destroy(p.Text.gameObject);
            popups.Clear();
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (flash.enabled)
            {
                flashAlpha = Mathf.MoveTowards(flashAlpha, 0, dt * 2.5f);
                flash.color = new Color(1, 1, 1, flashAlpha);
                if (flashAlpha <= 0) flash.enabled = false;
            }

            float bottomLimit = particles.Count > 0 ? ScreenRect.yMin - 100 : 0;
            for (int i = particles.Count - 1; i >= 0; i--)
            {
                var p = particles[i];
                p.Life += dt;
                p.Vel += new Vector2(0, -1400f) * dt;
                p.Vel *= 1f - 1.6f * dt; // air drag makes it flutter
                p.Pos += p.Vel * dt;
                p.Rot += p.Spin * dt;
                var rt = p.Img.rectTransform;
                rt.anchoredPosition = p.Pos;
                rt.localRotation = Quaternion.Euler(0, 0, p.Rot);
                float wobble = Mathf.Abs(Mathf.Sin(p.Life * 8 + p.Spin));
                rt.localScale = new Vector3(1, 0.4f + 0.6f * wobble, 1);
                float fade = Mathf.Clamp01((p.MaxLife - p.Life) / 0.5f);
                var c = p.Img.color; c.a = fade; p.Img.color = c;
                if (p.Life >= p.MaxLife || p.Pos.y < bottomLimit)
                {
                    p.Img.gameObject.SetActive(false);
                    pool.Push(p.Img);
                    particles.RemoveAt(i);
                }
            }

            for (int i = popups.Count - 1; i >= 0; i--)
            {
                var p = popups[i];
                p.Age += dt;
                float u = p.Age / p.Duration;
                float scale = u < 0.15f ? Mathf.Lerp(0, 1.25f, u / 0.15f)
                    : u < 0.25f ? Mathf.Lerp(1.25f, 1f, (u - 0.15f) / 0.1f) : 1f;
                var rt = p.Text.rectTransform;
                rt.localScale = new Vector3(scale, scale, 1);
                rt.anchoredPosition = p.Start + new Vector2(0, Mathf.Max(0, u - 0.4f) * p.Size * 1.5f);
                var c = p.Text.color;
                c.a = u < 0.7f ? 1 : Mathf.Clamp01((1 - u) / 0.3f);
                p.Text.color = c;
                if (u >= 1)
                {
                    Destroy(p.Text.gameObject);
                    popups.RemoveAt(i);
                }
            }
        }
    }

    /// <summary>Soft gradient sky with slowly rising bubbles and floating blocks.</summary>
    public class Background : MonoBehaviour
    {
        class Floater { public RectTransform Rt; public float Speed, Sway, Phase, Spin; }

        readonly List<Floater> floaters = new List<Floater>();
        RectTransform root;

        public static Background Create(RectTransform parent)
        {
            var rt = UiFactory.Stretch(UiFactory.Rect("Background", parent));
            var bg = rt.gameObject.AddComponent<Background>();
            bg.root = rt;
            var grad = UiFactory.Image("Gradient", rt,
                SpriteFactory.VerticalGradient(new Color32(0x6C, 0x8C, 0xFF, 0xFF), new Color32(0xFF, 0x9A, 0xD5, 0xFF)),
                Color.white);
            UiFactory.Stretch(grad.rectTransform);

            for (int i = 0; i < 16; i++)
            {
                bool block = i % 3 == 0;
                var img = UiFactory.Image("Floater", rt,
                    block ? SpriteFactory.PlainBlock(SpriteFactory.PieceColors[i % SpriteFactory.PieceColors.Length]) : SpriteFactory.Circle(),
                    block ? new Color(1, 1, 1, 0.22f) : new Color(1, 1, 1, 0.13f));
                var frt = img.rectTransform;
                frt.anchorMin = frt.anchorMax = Vector2.zero;
                float s = block ? Random.Range(50f, 90f) : Random.Range(40f, 160f);
                frt.sizeDelta = new Vector2(s, s);
                frt.anchoredPosition = new Vector2(Random.Range(0f, 2400f), Random.Range(0f, 2400f));
                bg.floaters.Add(new Floater
                {
                    Rt = frt,
                    Speed = Random.Range(20f, 60f),
                    Sway = Random.Range(10f, 40f),
                    Phase = Random.Range(0f, 6.28f),
                    Spin = block ? Random.Range(-20f, 20f) : 0,
                });
            }
            return bg;
        }

        void Update()
        {
            var size = root.rect.size;
            float dt = Time.unscaledDeltaTime;
            float t = Time.unscaledTime;
            foreach (var f in floaters)
            {
                var p = f.Rt.anchoredPosition;
                p.y += f.Speed * dt;
                p.x += Mathf.Sin(t * 0.6f + f.Phase) * f.Sway * dt;
                if (p.y > size.y + 100)
                {
                    p.y = -100;
                    p.x = Random.Range(0f, size.x);
                }
                if (p.x > size.x + 100) p.x = -50;
                f.Rt.anchoredPosition = p;
                if (f.Spin != 0) f.Rt.localRotation = Quaternion.Euler(0, 0, t * f.Spin + f.Phase * 50);
            }
        }
    }
}
