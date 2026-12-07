using BlockBuddies.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BlockBuddies.Game
{
    /// <summary>
    /// A big round touch button for gameplay. Reports "pressed this frame" and "held",
    /// so the controller can do auto-repeat. Works with several fingers at once.
    /// </summary>
    public class ControlButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        int pointersDown;
        int pressCount;
        Image face;
        RectTransform faceRect;
        Color color;

        public bool IsHeld => pointersDown > 0;
        public RectTransform Rect => (RectTransform)transform;

        /// <summary>Returns true once for each new press.</summary>
        public bool ConsumePress()
        {
            if (pressCount <= 0) return false;
            pressCount--;
            return true;
        }

        /// <summary>
        /// caption: optional short word shown under the button (e.g. "FAST", "DROP").
        /// square: rounded-square instead of round, to make a button stand out from its neighbours.
        /// </summary>
        public static ControlButton Create(Transform parent, string name, Sprite icon, Color color,
            string caption = null, bool square = false)
        {
            var rt = UiFactory.Absolute(UiFactory.Rect(name, parent));
            var shadowColor = Color.Lerp(color, Color.black, 0.4f);
            var shadow = square
                ? UiFactory.Panel("Shadow", rt, shadowColor)
                : UiFactory.Image("Shadow", rt, SpriteFactory.Circle(), shadowColor);
            UiFactory.Stretch(shadow.rectTransform);
            shadow.rectTransform.anchoredPosition = new Vector2(0, -8);

            Image face;
            if (square)
            {
                face = UiFactory.Panel("Face", rt, color);
                var shine = UiFactory.Panel("Shine", face.rectTransform, new Color(1, 1, 1, 0.25f), 0.6f);
                shine.rectTransform.anchorMin = new Vector2(0.08f, 0.55f);
                shine.rectTransform.anchorMax = new Vector2(0.92f, 0.94f);
                shine.rectTransform.offsetMin = shine.rectTransform.offsetMax = Vector2.zero;
            }
            else
            {
                face = UiFactory.Image("Face", rt, SpriteFactory.GlossyCircle(), color);
            }
            UiFactory.Stretch(face.rectTransform);
            face.raycastTarget = true;

            if (!string.IsNullOrEmpty(caption))
            {
                // Sits just below the button and scales with it (best-fit font size).
                var label = UiFactory.Text("Caption", rt, caption, 40, Color.white, TextAnchor.MiddleCenter, true);
                var lrt = label.rectTransform;
                lrt.anchorMin = new Vector2(-0.3f, -0.36f);
                lrt.anchorMax = new Vector2(1.3f, -0.08f);
                lrt.offsetMin = lrt.offsetMax = Vector2.zero;
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 14;
                label.resizeTextMaxSize = 44;
            }

            var iconImg = UiFactory.Image("Icon", face.rectTransform, icon, Color.white);
            UiFactory.Stretch(iconImg.rectTransform);
            iconImg.rectTransform.anchorMin = new Vector2(0.18f, 0.18f);
            iconImg.rectTransform.anchorMax = new Vector2(0.82f, 0.82f);
            var outline = iconImg.gameObject.AddComponent<Shadow>();
            outline.effectColor = new Color(0, 0, 0, 0.25f);
            outline.effectDistance = new Vector2(0, -4);

            var cb = rt.gameObject.AddComponent<ControlButton>();
            cb.face = face;
            cb.faceRect = face.rectTransform;
            cb.color = color;
            return cb;
        }

        public void OnPointerDown(PointerEventData e)
        {
            pointersDown++;
            pressCount++;
        }

        public void OnPointerUp(PointerEventData e)
        {
            pointersDown = Mathf.Max(0, pointersDown - 1);
        }

        public void ResetState()
        {
            pointersDown = 0;
            pressCount = 0;
        }

        void OnDisable() => ResetState();

        void Update()
        {
            float target = IsHeld ? 0.9f : 1f;
            float current = faceRect.localScale.x;
            if (current != target) // battery: don't dirty the UI when nothing changes
            {
                float s = Mathf.MoveTowards(current, target, Time.unscaledDeltaTime * 4f);
                faceRect.localScale = new Vector3(s, s, 1);
            }
            face.color = IsHeld ? Color.Lerp(color, Color.white, 0.25f) : color; // no-op when unchanged
        }
    }
}
