using UnityEngine;
using UnityEngine.UI;

namespace Gallery
{
    /// What is written on the screen's glass when there is no headset: a dot to aim with, and which key does what.
    public sealed class Screen
    {
        const string Keys = "W A S D to walk. Mouse to look. Click to choose. Hold E to reach out, and the right button to take hold. Esc to go back.";

        readonly GameObject root;

        public Screen(Transform parent)
        {
            root = new GameObject("Screen", typeof(RectTransform));
            root.transform.SetParent(parent, false);
            root.AddComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var fit = root.AddComponent<CanvasScaler>();
            fit.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            fit.referenceResolution = new Vector2(1920f, 1080f);
            Place(Line(root.transform, "\u00B7", 60, new Color(1f, 1f, 1f, 0.7f), TextAnchor.MiddleCenter), new Vector2(0f, 0f), new Vector2(1f, 1f));
            Place(Line(root.transform, Keys, 26, new Color(1f, 1f, 1f, 0.75f), TextAnchor.LowerCenter), new Vector2(0f, 0.03f), new Vector2(1f, 0.12f));
        }

        public void Show(bool on) => root.SetActive(on);

        static void Place(Text text, Vector2 low, Vector2 high)
        {
            var rect = text.rectTransform;
            rect.anchorMin = low;
            rect.anchorMax = high;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        public static Text Line(Transform parent, string words, int size, Color color, TextAnchor anchor)
        {
            var go = new GameObject("Line", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.color = color;
            text.alignment = anchor;
            text.lineSpacing = 1.1f;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.text = words;
            return text;
        }
    }
}
