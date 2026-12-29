using System;
using UnityEngine;
using UnityEngine.UI;

namespace Lucid.Art
{
    /// The map in the hand: the land from above with his pictures on it. It stands over the hand that holds it and faces the
    /// eyes. Point at a picture with the other hand and its name is said large above the map; a small red pin is the person.
    public sealed class LandMap
    {
        [Serializable] sealed class Spot { public string id; public float x, y, w, h; }
        [Serializable] sealed class Sheet { public float west, east, south, north; public Spot[] spots; }

        /// Wide enough to point at the smallest mark at arm's length: a mark is two degrees across.
        const float Wide = 0.84f, Away = 0.85f;
        const float Unit = 0.001f;

        readonly PainterLand land;
        readonly Sheet sheet;
        readonly Transform root, pin, glow, ray;
        readonly float high;
        readonly Text name, line;

        public bool Open { get => root.gameObject.activeSelf; set { root.gameObject.SetActive(value); if (!value) { Over = null; Touched = false; } } }
        /// What is pointed at, a place or a find of the land; null for nothing.
        public PainterLand.Place Over { get; private set; }
        /// The hand points at the map, whether or not at a picture.
        public bool Touched { get; private set; }
        public Transform Root => root;

        public LandMap(PainterLand land, Transform parent)
        {
            this.land = land;
            sheet = JsonUtility.FromJson<Sheet>(Resources.Load<TextAsset>("LucidArtLand/" + land.id + "-map").text);
            var picture = Resources.Load<Texture2D>("LucidArtLand/" + land.id + "-map");
            high = Wide * (sheet.north - sheet.south) / (sheet.east - sheet.west);
            root = new GameObject("Map").transform;
            root.SetParent(parent, false);
            Pane("Paper", root, Wide + 0.024f, high + 0.024f, 0.004f, Flat("map-edge", new Color(0.93f, 0.87f, 0.70f), null));
            Pane("Back", root, Wide + 0.024f, high + 0.024f, 0.005f, Flat("map-back", new Color(0.55f, 0.48f, 0.34f), null)).localRotation = Quaternion.Euler(0f, 180f, 0f);
            Pane("Land", root, Wide, high, 0f, Flat("map-land", Color.white, picture));
            glow = new GameObject("Glow").transform;
            glow.SetParent(root, false);
            var gold = Flat("map-glow", new Color(1f, 0.93f, 0.45f), null);
            for (var i = 0; i < 4; i++) Pane("Edge", glow, 1f, 1f, 0f, gold);
            var red = Flat("map-pin", new Color(0.92f, 0.12f, 0.08f), null);
            pin = Dot("Pin", 0.011f, red);
            ray = Dot("Tip", 0.007f, gold);

            var go = new GameObject("Plate", typeof(RectTransform));
            go.transform.SetParent(root, false);
            go.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            go.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 2f;
            var rect = (RectTransform)go.transform;
            rect.sizeDelta = new Vector2(Wide / Unit, 118f);
            rect.localScale = Vector3.one * Unit;
            rect.localPosition = new Vector3(0f, high * 0.5f + 0.078f, 0f);
            go.AddComponent<Image>().color = new Color(0.05f, 0.06f, 0.10f, 0.95f);
            name = Words(rect, 46, 26f, new Color(0.96f, 0.94f, 0.88f));
            line = Words(rect, 28, -28f, new Color(0.80f, 0.80f, 0.80f));
            Open = false;
        }

        static Text Words(RectTransform on, int size, float up, Color color)
        {
            var go = new GameObject("Words", typeof(RectTransform));
            go.transform.SetParent(on, false);
            var text = go.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.rectTransform.sizeDelta = new Vector2(Wide / Unit - 40f, 50f);
            text.rectTransform.anchoredPosition = new Vector2(0f, up);
            return text;
        }

        static Material Flat(string name, Color color, Texture2D picture) => ArtMaterials.Make(new ArtLook { name = name, color = color, unlit = true }, picture);

        static Transform Pane(string name, Transform under, float wide, float high, float deep, Material look)
        {
            var go = new GameObject(name);
            go.transform.SetParent(under, false);
            go.transform.localPosition = new Vector3(0f, 0f, deep);
            var m = new Mesh { name = name };
            float x = wide * 0.5f, y = high * 0.5f;
            m.vertices = new[] { new Vector3(-x, -y), new Vector3(-x, y), new Vector3(x, y), new Vector3(x, -y) };
            m.uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            m.RecalculateNormals();
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = look;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        Transform Dot(string name, float size, Material look)
        {
            var dot = Pane(name, root, size, size, -0.004f, look);
            dot.localRotation = Quaternion.Euler(0f, 0f, 45f);
            return dot;
        }

        Vector3 On(float x, float z) => new Vector3((Mathf.InverseLerp(sheet.west, sheet.east, x) - 0.5f) * Wide, (Mathf.InverseLerp(sheet.south, sheet.north, z) - 0.5f) * high, -0.004f);

        /// Over the hand that holds it, or before the chest when no hand is seen.
        public void Hold(Transform head, bool seen, Vector3 hand)
        {
            var flat = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
            if (flat.sqrMagnitude < 0.5f) flat = Vector3.ProjectOnPlane(head.up, Vector3.up).normalized;
            var at = seen ? hand + Vector3.up * (high * 0.5f + 0.10f) + Vector3.Cross(Vector3.up, flat) * (Wide * 0.30f) : head.position + flat * Away - Vector3.up * 0.12f;
            // Never so near that it fills the view.
            var off = at - head.position;
            if (off.magnitude < Away) at = head.position + (off.sqrMagnitude > 1e-4f ? off.normalized : flat) * Away;
            root.SetPositionAndRotation(at, Quaternion.LookRotation(at - head.position, Vector3.up));
        }

        /// `ask` is what a press does, said under the name: to go there at once, or to be driven.
        public void Tick(Vector2 person, bool pointing, Vector3 from, Vector3 way, Func<PainterLand.Place, string> ask, string idle)
        {
            pin.localPosition = On(person.x, person.y);
            Over = null;
            var plane = new Plane(-root.forward, root.position);
            var hit = Vector3.zero;
            var far = 0f;
            var on = pointing && plane.Raycast(new Ray(from, way), out far) && far < 3f;
            if (on)
            {
                hit = root.InverseTransformPoint(from + way * far);
                on = Mathf.Abs(hit.x) < Wide * 0.5f && Mathf.Abs(hit.y) < high * 0.5f;
            }
            Touched = on;
            ray.gameObject.SetActive(on);
            glow.gameObject.SetActive(false);
            if (on)
            {
                ray.localPosition = new Vector3(hit.x, hit.y, -0.005f);
                float u = hit.x / Wide + 0.5f, v = 0.5f - hit.y / high, least = float.MaxValue;
                Spot best = null;
                foreach (var s in sheet.spots)
                {
                    if (u < s.x || u > s.x + s.w || v < s.y || v > s.y + s.h || s.w * s.h >= least) continue;
                    least = s.w * s.h;
                    best = s;
                }
                if (best != null)
                {
                    Over = Array.Find(land.places, p => p.id == best.id) ?? Array.Find(land.finds, p => p.id == best.id);
                    Frame(best);
                }
            }
            name.text = Over != null ? Over.title : land.title;
            line.text = Over != null ? ask(Over) : idle;
        }

        void Frame(Spot s)
        {
            const float Thick = 0.004f;
            glow.gameObject.SetActive(true);
            float x = (s.x + s.w * 0.5f - 0.5f) * Wide, y = (0.5f - s.y - s.h * 0.5f) * high, w = s.w * Wide * 0.5f, h = s.h * high * 0.5f;
            for (var i = 0; i < 4; i++)
            {
                var edge = glow.GetChild(i);
                var side = i % 2 * 2 - 1;
                edge.localPosition = i < 2 ? new Vector3(x, y + side * h, -0.003f) : new Vector3(x + side * w, y, -0.003f);
                edge.localScale = i < 2 ? new Vector3(w * 2f + Thick, Thick, 1f) : new Vector3(Thick, h * 2f + Thick, 1f);
            }
        }
    }
}
