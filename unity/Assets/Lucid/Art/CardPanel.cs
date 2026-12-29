using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace Lucid.Art
{
    /// A card in the air beside the thing it is about. It is set down once, about an arm and a half away, and
    /// stays where it was put: it never follows the head. Its smallest letters are 1.5 degrees tall from where
    /// it was opened, which is why a card holds sixty words at most. The first face is the fact and how it is
    /// known. The second is where it comes from. Nothing here opens a link: the player calls out to nothing.
    /// On a pane of glass (`ArtLevel.Flat`) it is held up before the person instead, and goes where they look.
    [DefaultExecutionOrder(1000)]
    public sealed class CardPanel : MonoBehaviour
    {
        /// One canvas unit is a millimeter.
        const float Unit = 0.001f, Width = 860f;

        /// Where a card may be set down, tried in this order: meters from the head, and degrees to the right
        /// of the thing it is about. The type sizes are worked out for the farthest; nearer only reads larger.
        static readonly float[] Aways = { 1.6f, 1.25f, 1.0f }, Turns = { 24f, -24f, 42f, -42f };
        const int SmallType = 42, BodyType = 48, TitleType = 66;

        static readonly Color Paper = new Color(0.05f, 0.06f, 0.10f, 0.95f);
        static readonly Color Ink = new Color(0.94f, 0.93f, 0.90f);
        static readonly Color Soft = new Color(0.70f, 0.71f, 0.76f);

        /// On glass: meters from the eye, past the app's own buttons and nearer than anything a person can walk up to, and
        /// the most of the view it may take, across and up.
        const float Pane = 0.3f, Across = 0.86f, Up = 0.7f;

        Text mark, title, body, foot;
        Transform held;
        Camera eye;
        RectTransform rect;

        public static CardPanel Make(Transform parent)
        {
            var go = new GameObject("Card", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var panel = go.AddComponent<CardPanel>();
            panel.Build();
            go.SetActive(false);
            return panel;
        }

        void Build()
        {
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            gameObject.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            gameObject.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 2f;
            rect = (RectTransform)transform;
            rect.sizeDelta = new Vector2(Width, 400f);
            rect.localScale = Vector3.one * Unit;
            gameObject.AddComponent<Image>().color = Paper;
            var column = gameObject.AddComponent<VerticalLayoutGroup>();
            column.padding = new RectOffset(48, 48, 40, 44);
            column.spacing = 20f;
            column.childControlWidth = column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;
            gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            mark = Line(font, "Mark", SmallType, Soft);
            title = Line(font, "Title", TitleType, Ink);
            body = Line(font, "Body", BodyType, Ink);
            foot = Line(font, "Foot", SmallType, Soft);
        }

        Text Line(Font font, string name, int size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.lineSpacing = 1.12f;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        /// `sources` picks the second face. `place` sets the card down again, for a new thing.
        public void Show(ArtCard card, bool sources, Vector3 about, Transform head, bool place)
        {
            gameObject.SetActive(true);
            title.text = card.title;
            if (sources)
            {
                mark.text = "Where this comes from";
                mark.color = Soft;
                body.text = Sources(card);
                body.fontSize = SmallType;
                foot.text = Press + " again to go on.";
            }
            else
            {
                mark.text = Mark(card);
                mark.color = MarkColor(card.kind);
                body.text = card.body;
                body.fontSize = BodyType;
                foot.text = (string.IsNullOrEmpty(card.heard) ? "" : "Read aloud in our own English. The voice is made, not his.\n")
                    + (card.reviewed ? "" : "A draft, not yet checked by a person.\n") + Press + " again for the sources.";
            }
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
            if (ArtLevel.Flat && head != null)
            {
                if (held != head) eye = head.GetComponentInChildren<Camera>();
                held = head;
                Follow();
            }
            else if (place && head != null) Place(about, head);
        }

        static string Press => ArtLevel.Flat ? "Tap" : "Press";

        /// Last of all in a frame, so that the card goes with the view and never a step behind it.
        void LateUpdate() => Follow();

        /// Straight ahead and as large as fits, whichever way up the glass is held.
        public void Follow()
        {
            if (!ArtLevel.Flat || held == null || eye == null) return;
            // Glass held sideways is short, so its card is wider and less tall, and the letters come out larger.
            var wide = Width * Mathf.Clamp(eye.aspect / 1.2f, 1f, 1.7f);
            if (Mathf.Abs(rect.sizeDelta.x - wide) > 1f)
            {
                rect.sizeDelta = new Vector2(wide, rect.sizeDelta.y);
                LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
            }
            var tall = 2f * Pane * Mathf.Tan(eye.fieldOfView * 0.5f * Mathf.Deg2Rad);
            var size = Mathf.Min(tall * eye.aspect * Across / wide, tall * Up / Mathf.Max(1f, rect.rect.height));
            var from = eye.transform;
            transform.SetPositionAndRotation(from.position + from.forward * Pane, from.rotation);
            transform.localScale = Vector3.one * size;
        }

        public void Hide() => gameObject.SetActive(false);

        /// Set the card beside the thing, in the first place where it cuts through nothing and nothing stands
        /// between it and the eyes. A card drawn over a wall it is behind would pull the two eyes apart.
        void Place(Vector3 about, Transform head)
        {
            var to = about - head.position;
            to.y = 0f;
            if (to.sqrMagnitude < 0.01f) to = new Vector3(head.forward.x, 0f, head.forward.z);
            to.Normalize();
            var half = new Vector3(Width * Unit * 0.5f, rect.rect.height * Unit * 0.5f, 0.03f);
            var settled = false;
            foreach (var away in Aways)
            {
                foreach (var turn in Turns)
                {
                    var way = Quaternion.Euler(0f, turn, 0f) * to;
                    var at = head.position + way * away;
                    at.y = head.position.y - 0.06f;
                    var facing = Quaternion.LookRotation(way);
                    // The first place stands when none is clear: a card half hidden is better than none.
                    if (settled && !Clear(head.position, at, facing, half)) continue;
                    transform.SetPositionAndRotation(at, facing);
                    if (settled || Clear(head.position, at, facing, half)) return;
                    settled = true;
                }
            }
        }

        static bool Clear(Vector3 eye, Vector3 at, Quaternion facing, Vector3 half)
        {
            if (Physics.CheckBox(at, half, facing, ~0, QueryTriggerInteraction.Ignore)) return false;
            for (var x = -1; x <= 1; x++)
                for (var y = -1; y <= 1; y++)
                    if (Physics.Linecast(eye, at + facing * new Vector3(half.x * x, half.y * y, 0f), ~0, QueryTriggerInteraction.Ignore))
                        return false;
            return true;
        }

        static string Mark(ArtCard card)
        {
            return card.kind == "documented" ? "Documented" : card.kind == "reconstructed" ? "Reconstructed" : "Invented";
        }

        static Color MarkColor(string kind) =>
            kind == "documented" ? new Color(0.62f, 0.84f, 0.66f) :
            kind == "reconstructed" ? new Color(0.95f, 0.76f, 0.42f) : new Color(0.78f, 0.66f, 0.95f);

        static string Sources(ArtCard card)
        {
            var text = new StringBuilder();
            foreach (var s in card.sources)
            {
                if (text.Length > 0) text.Append("\n\n");
                text.Append(s.publisher).Append('\n').Append(s.title).Append('\n');
                text.Append(s.confidence == "read" ? "Read on the page" :
                    s.confidence == "search" ? "Seen in search results only" : "Not verified");
                text.Append(", ").Append(s.retrieved);
            }
            return text.ToString();
        }

        /// The name of the thing being pointed at, above its ring, at the same size to the eye at any distance.
        public sealed class Label
        {
            const float Degrees = 1.7f;
            /// No name is farther than this: one hung on a star would go behind the first tree. From here on both eyes see it
            /// as good as straight ahead, so it still seems to be where the thing is.
            const float Farthest = 12f;
            GameObject go;
            RectTransform plate;
            Text text;

            public static Label Make(Transform parent)
            {
                var label = new Label { go = new GameObject("Marker name", typeof(RectTransform)) };
                label.go.transform.SetParent(parent, false);
                label.go.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace;
                label.go.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 2f;
                ((RectTransform)label.go.transform).sizeDelta = new Vector2(1400f, 80f);
                // On something dark of its own, since behind it may be a star.
                label.plate = Under(label.go.transform, "Plate");
                label.plate.gameObject.AddComponent<Image>().color = new Color(0.01f, 0.015f, 0.05f, 0.62f);
                label.text = Under(label.go.transform, "Words").gameObject.AddComponent<Text>();
                label.text.rectTransform.sizeDelta = new Vector2(1400f, 80f);
                label.text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                label.text.fontSize = BodyType;
                label.text.alignment = TextAnchor.MiddleCenter;
                label.text.color = Ink;
                label.text.horizontalOverflow = HorizontalWrapMode.Overflow;
                label.text.verticalOverflow = VerticalWrapMode.Overflow;
                label.text.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0.03f, 0.85f);
                label.go.SetActive(false);
                return label;
            }

            static RectTransform Under(Transform parent, string name)
            {
                var made = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
                made.SetParent(parent, false);
                return made;
            }

            public void Show(string words, Vector3 at, Vector3 head, float clear)
            {
                go.SetActive(true);
                text.text = words;
                plate.sizeDelta = new Vector2(text.preferredWidth + 0.9f * BodyType, 1.55f * BodyType);
                var away = at - head;
                var far = Mathf.Max(away.magnitude, 0.2f);
                if (far > Farthest)
                {
                    away *= Farthest / far;
                    clear *= Farthest / far;
                    at = head + away;
                    far = Farthest;
                }
                var letter = far * Mathf.Tan(Degrees * Mathf.Deg2Rad);
                go.transform.localScale = Vector3.one * (letter / BodyType);
                go.transform.SetPositionAndRotation(at + Vector3.up * (clear + letter * 1.3f), Quaternion.LookRotation(away / far));
            }

            public void Hide() => go.SetActive(false);
        }
    }
}
