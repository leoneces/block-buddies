using System;
using BlockBuddies.Audio;
using BlockBuddies.Game;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BlockBuddies.UI
{
    public static class Palette
    {
        public static readonly Color Ink = new Color32(0x3A, 0x26, 0x6B, 0xFF);
        public static readonly Color Panel = new Color(1, 1, 1, 0.9f);
        public static readonly Color Well = new Color32(0x2A, 0x20, 0x55, 0xF2);
        public static readonly Color Gold = new Color32(0xFF, 0xC8, 0x2E, 0xFF);
        public static readonly Color Green = new Color32(0x4C, 0xD9, 0x64, 0xFF);
        public static readonly Color Blue = new Color32(0x4A, 0x9B, 0xFF, 0xFF);
        public static readonly Color Orange = new Color32(0xFF, 0x9F, 0x3B, 0xFF);
        public static readonly Color Pink = new Color32(0xFF, 0x6F, 0xB5, 0xFF);
        public static readonly Color Purple = new Color32(0x9B, 0x6B, 0xFF, 0xFF);
        public static readonly Color Gray = new Color32(0xB0, 0xA8, 0xC8, 0xFF);
        public static readonly Color Red = new Color32(0xFF, 0x5C, 0x6C, 0xFF);
    }

    /// <summary>Small helpers to build uGUI objects in code.</summary>
    public static class UiFactory
    {
        static Font font;
        public static Font Font => font != null ? font : (font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        public static RectTransform Stretch(RectTransform rt, float inset = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
            return rt;
        }

        /// <summary>Anchors at the bottom-left corner of the parent with a centered pivot (for absolute layout).</summary>
        public static RectTransform Absolute(RectTransform rt)
        {
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.5f);
            return rt;
        }

        public static void Place(RectTransform rt, float cx, float cy, float w, float h)
        {
            rt.anchoredPosition = new Vector2(cx, cy);
            rt.sizeDelta = new Vector2(w, h);
        }

        public static Image Image(string name, Transform parent, Sprite sprite, Color color, bool sliced = false)
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            if (sliced) img.type = UnityEngine.UI.Image.Type.Sliced;
            return img;
        }

        public static Image Panel(string name, Transform parent, Color color, float cornerScale = 1f)
        {
            var img = Image(name, parent, SpriteFactory.RoundedRect(), color, true);
            img.pixelsPerUnitMultiplier = 1f / Mathf.Max(0.05f, cornerScale);
            return img;
        }

        public static Text Text(string name, Transform parent, string text, int size, Color color,
            TextAnchor anchor = TextAnchor.MiddleCenter, bool outline = false)
        {
            var rt = Rect(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = FontStyle.Bold;
            t.color = color;
            t.alignment = anchor;
            t.raycastTarget = false;
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.resizeTextForBestFit = false;
            if (outline) AddOutline(t.gameObject, new Color(0.16f, 0.08f, 0.32f, 0.9f), 3);
            return t;
        }

        public static void AddOutline(GameObject go, Color color, float distance)
        {
            var o = go.AddComponent<Outline>();
            o.effectColor = color;
            o.effectDistance = new Vector2(distance, -distance);
            var s = go.AddComponent<Shadow>();
            s.effectColor = new Color(0, 0, 0, 0.25f);
            s.effectDistance = new Vector2(0, -distance * 2);
        }

        /// <summary>Big rounded menu button with a label.</summary>
        public static Button MenuButton(Transform parent, string label, Color color, Action onClick, int fontSize = 54,
            float height = 130)
        {
            var rt = Rect(label + "Button", parent);
            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;

            var shadow = Panel("Shadow", rt, Color.Lerp(color, Color.black, 0.35f));
            Stretch(shadow.rectTransform);
            shadow.rectTransform.offsetMin = new Vector2(0, -10);
            shadow.rectTransform.offsetMax = new Vector2(0, -10);

            var face = Panel("Face", rt, color);
            Stretch(face.rectTransform);
            face.raycastTarget = true;

            var shine = Panel("Shine", face.rectTransform, new Color(1, 1, 1, 0.22f), 0.6f);
            shine.rectTransform.anchorMin = new Vector2(0, 0.5f);
            shine.rectTransform.anchorMax = new Vector2(1, 1);
            shine.rectTransform.offsetMin = new Vector2(14, 0);
            shine.rectTransform.offsetMax = new Vector2(-14, -8);

            var txt = Text("Label", face.rectTransform, label, fontSize, Color.white, TextAnchor.MiddleCenter, true);
            Stretch(txt.rectTransform);

            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() =>
            {
                AudioManager.Instance?.Play(Sfx.Click);
                onClick?.Invoke();
            });
            rt.gameObject.AddComponent<PressBounce>().Target = face.rectTransform;
            return button;
        }

        public static void SetButtonLabel(Button b, string label)
        {
            var t = b.GetComponentInChildren<Text>();
            if (t != null) t.text = label;
        }

        public static void SetButtonColor(Button b, Color color)
        {
            var face = b.transform.Find("Face")?.GetComponent<Image>();
            var shadow = b.transform.Find("Shadow")?.GetComponent<Image>();
            if (face != null) face.color = color;
            if (shadow != null) shadow.color = Color.Lerp(color, Color.black, 0.35f);
        }

        public static RectTransform Spacer(Transform parent, float height)
        {
            var rt = Rect("Spacer", parent);
            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;
            return rt;
        }

        public static Text LayoutText(Transform parent, string text, int size, Color color, float height, bool outline = false)
        {
            var t = Text("Text", parent, text, size, color, TextAnchor.MiddleCenter, outline);
            var le = t.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;
            return t;
        }

        /// <summary>"Block Buddies" in rainbow letters.</summary>
        public static string Rainbow(string s)
        {
            var sb = new System.Text.StringBuilder();
            int i = 0;
            foreach (char ch in s)
            {
                if (ch == ' ') { sb.Append(' '); continue; }
                var c = SpriteFactory.PieceColors[i++ % SpriteFactory.PieceColors.Length];
                sb.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(c)).Append('>').Append(ch).Append("</color>");
            }
            return sb.ToString();
        }
    }

    /// <summary>Squishes a button down a little when pressed.</summary>
    public class PressBounce : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public RectTransform Target;
        float target = 1f;

        public void OnPointerDown(PointerEventData e) => target = 0.92f;
        public void OnPointerUp(PointerEventData e) => target = 1f;
        public void OnPointerExit(PointerEventData e) => target = 1f;

        void OnDisable()
        {
            target = 1f;
            if (Target != null) Target.localScale = Vector3.one;
        }

        void Update()
        {
            if (Target == null || Target.localScale.x == target) return; // battery: idle buttons cost nothing
            float s = Mathf.MoveTowards(Target.localScale.x, target, Time.unscaledDeltaTime * 3f);
            Target.localScale = new Vector3(s, s, 1);
        }
    }

    /// <summary>Keeps its RectTransform inside the device's safe area (camera cut-outs, rounded corners).</summary>
    public class SafeAreaFitter : MonoBehaviour
    {
        Rect last;
        Vector2Int lastScreen;

        void Update()
        {
            var sa = Screen.safeArea;
            var scr = new Vector2Int(Screen.width, Screen.height);
            if (sa == last && scr == lastScreen) return;
            last = sa;
            lastScreen = scr;
            if (scr.x <= 0 || scr.y <= 0) return;
            var rt = (RectTransform)transform;
            rt.anchorMin = new Vector2(sa.xMin / scr.x, sa.yMin / scr.y);
            rt.anchorMax = new Vector2(sa.xMax / scr.x, sa.yMax / scr.y);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }

    /// <summary>
    /// Makes a RectTransform cover the whole screen even when its parent is the safe area,
    /// so things like the menu dimmer also reach behind camera holes and rounded corners.
    /// </summary>
    public class FillScreen : MonoBehaviour
    {
        readonly Vector3[] corners = new Vector3[4];

        void LateUpdate()
        {
            var rt = (RectTransform)transform;
            var parent = rt.parent as RectTransform;
            var canvas = GetComponentInParent<Canvas>();
            if (parent == null || canvas == null) return;
            ((RectTransform)canvas.rootCanvas.transform).GetWorldCorners(corners);
            Vector2 min = parent.InverseTransformPoint(corners[0]);
            Vector2 max = parent.InverseTransformPoint(corners[2]);
            // Anchor on the parent's pivot, which is (0,0) in the parent's local space.
            rt.anchorMin = rt.anchorMax = parent.pivot;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = (min + max) / 2f;
            rt.sizeDelta = max - min;
        }
    }

    /// <summary>Scales a card down if it does not fit in its parent (e.g. landscape phones).</summary>
    public class FitInParent : MonoBehaviour
    {
        public float Margin = 30;
        /// <summary>Space kept free at the bottom of the parent (e.g. for a footer line).</summary>
        public float ReserveBottom;

        void LateUpdate()
        {
            var rt = (RectTransform)transform;
            var parent = rt.parent as RectTransform;
            if (parent == null) return;
            var size = rt.rect.size;
            var avail = parent.rect.size - new Vector2(Margin * 2, Margin * 2 + ReserveBottom);
            if (size.x <= 0 || size.y <= 0) return;
            float s = Mathf.Min(1f, avail.x / size.x, avail.y / size.y);
            rt.localScale = new Vector3(s, s, 1);
            rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, ReserveBottom / 2f);
        }
    }
}
