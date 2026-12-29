using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Lucid.Art
{
    /// The room the paintings hang in, and the way through a frame into its place and back out again.
    /// Point at a painting and press: the room goes dark, and the light that comes back is the place's own.
    /// In a place, the ring at the foot of the painting on its stand is the way back to the room.
    /// Only a painting this build can draw is hung. The room keeps nothing about a visit.
    public sealed class ArtHall
    {
        /// The room, in meters. It is invented and stands for no real gallery: the paintings hang on its north
        /// wall, `Hang` high at their middle and `Apart` from each other.
        const float Wide = 9f, Deep = 7f, High = 3.6f, Hang = 1.55f, Apart = 2.4f;

        /// Seconds for the light to go and to come back. A cut between two places would be a jolt in a headset.
        const float Darken = 0.35f, Lighten = 0.6f;

        /// One canvas unit is a millimeter, as on a card. Wall text is read from about two meters.
        const float Unit = 0.001f;
        const int NameType = 60, LineType = 46;

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly Color Ink = new Color(0.16f, 0.14f, 0.12f);

        readonly List<ArtIndexEntry> hung = new List<ArtIndexEntry>();
        readonly MaterialPropertyBlock tint = new MaterialPropertyBlock();
        GameObject root, room, back;
        Renderer shade;
        ArtMarkers frames, wayBack;
        ArtPlace place;
        Vector3 backAt;
        string pending, last;
        float dark;
        AmbientMode oldMode;
        Color oldSky, oldEquator, oldGround;

        public bool Entered => root != null;

        /// The place the person is in, or null while they are in the room.
        public ArtPlace Place => place;

        /// How many paintings hang, and where the middle of each is.
        public int Count => hung.Count;
        public Vector3 Hung(int i) => new Vector3((i - (hung.Count - 1) * 0.5f) * Apart, Hang, Deep * 0.5f - 0.05f);

        /// The ring that leads back to the room, while in a place.
        public bool WayBack(out Vector3 at)
        {
            at = backAt;
            return place != null;
        }

        public void Enter(ArtContext ctx)
        {
            if (Entered) return;
            foreach (var entry in ArtLibrary.Index().scenes)
                if (ArtPlace.CanBuild(entry.id)) hung.Add(entry);

            root = new GameObject("Art hall");
            room = new GameObject("Room");
            room.transform.SetParent(root.transform, false);
            Build(room.transform);
            frames = new ArtMarkers(Doors(), room.transform);
            Shade();

            oldMode = RenderSettings.ambientMode;
            oldSky = RenderSettings.ambientSkyColor;
            oldEquator = RenderSettings.ambientEquatorColor;
            oldGround = RenderSettings.ambientGroundColor;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.21f, 0.20f, 0.19f);
            RenderSettings.ambientEquatorColor = new Color(0.15f, 0.14f, 0.13f);
            RenderSettings.ambientGroundColor = new Color(0.08f, 0.07f, 0.06f);

            Physics.SyncTransforms();
            ArtRig.Stand(ctx, new Vector3(0f, 0f, -0.4f), 0f);
        }

        public void Tick(ArtContext ctx)
        {
            if (!Entered || ctx.head == null) return;
            Step(ctx);
            Follow(ctx.head);
        }

        void Step(ArtContext ctx)
        {
            if (pending != null)
            {
                // Nothing can be picked while the light is going: one press, one journey.
                dark = Mathf.MoveTowards(dark, 1f, ctx.deltaTime / Darken);
                if (dark >= 1f) Swap(ctx);
                return;
            }
            dark = Mathf.MoveTowards(dark, 0f, ctx.deltaTime / Lighten);
            if (place != null)
            {
                var home = ctx.pointing ? wayBack.Under(ctx.pointerOrigin, ctx.pointerDirection, ctx.head.position) : null;
                wayBack.Show(home, ctx.head.position, null);
                if (home != null)
                {
                    if (ctx.select) pending = "";
                    // The way back is in hand, so the place is told nothing is being pointed at.
                    ctx.pointing = false;
                    ctx.select = false;
                }
                place.Tick(ctx);
                return;
            }
            var hit = ctx.pointing ? frames.Under(ctx.pointerOrigin, ctx.pointerDirection, ctx.head.position) : null;
            frames.Show(hit, ctx.head.position, null);
            if (ctx.select && hit != null && hit.element != null) pending = hit.element.id;
        }

        /// Go into a painting's place at once, with no fade: for the side door and for stills.
        public void StepInto(string id, ArtContext ctx)
        {
            if (!Entered) return;
            pending = id;
            Swap(ctx);
            dark = 0f;
            Follow(ctx.head);
        }

        /// The change itself, made at the darkest point: out of wherever the person is and into `pending`.
        void Swap(ArtContext ctx)
        {
            var to = pending;
            pending = null;
            if (place != null)
            {
                place.Leave();
                place = null;
                ArtRig.Remove(back);
                back = null;
                wayBack = null;
            }
            var scene = string.IsNullOrEmpty(to) ? null : ArtLibrary.Scene(to);
            if (scene == null || !ArtPlace.CanBuild(scene.id))
            {
                // Back in the room, a step in front of the painting just left, as if stepping out of its frame.
                room.SetActive(true);
                Physics.SyncTransforms();
                var at = Mathf.Max(hung.FindIndex(e => e.id == last), 0);
                var frame = hung.Count > 0 ? Hung(at) : new Vector3(0f, Hang, Deep * 0.5f);
                ArtRig.Stand(ctx, new Vector3(frame.x, 0f, frame.z - 1.9f), 0f);
                return;
            }
            room.SetActive(false);
            last = scene.id;
            place = new ArtPlace(scene);
            place.Enter(ctx);
            back = new GameObject("Way back");
            back.transform.SetParent(root.transform, false);
            wayBack = new ArtMarkers(Back(scene), back.transform, "");
        }

        public void Leave()
        {
            if (!Entered) return;
            place?.Leave();
            place = null;
            RenderSettings.ambientMode = oldMode;
            RenderSettings.ambientSkyColor = oldSky;
            RenderSettings.ambientEquatorColor = oldEquator;
            RenderSettings.ambientGroundColor = oldGround;
            ArtRig.Remove(root);
            root = null;
            hung.Clear();
            pending = null;
            dark = 0f;
        }

        /// The paintings as things to point at: one for each that hangs, named for where it leads.
        ArtScene Doors()
        {
            var doors = new ArtScene { id = "hall", elements = new ArtElement[hung.Count] };
            for (var i = 0; i < hung.Count; i++)
            {
                var at = Hung(i);
                doors.elements[i] = new ArtElement
                {
                    id = hung[i].id, title = "Step into " + hung[i].title, anchor = new[] { at.x, at.y, at.z - 0.06f },
                    radius = Mathf.Max(Tall(hung[i]), Across(hung[i])) * 0.5f,
                };
            }
            return doors;
        }

        /// The way back: a ring on the ground in front of the painting on its stand, on the side the person
        /// arrived from. A scene with no such painting gets the ring a step behind where they arrived.
        ArtScene Back(ArtScene scene)
        {
            var start = scene.Start() != null ? scene.Start().Position : Vector3.zero;
            var at = start + Vector3.forward * 1.2f;
            foreach (var e in scene.elements)
            {
                if (e.id != "painting") continue;
                var stand = new Vector3(e.Anchor.x, 0f, e.Anchor.z);
                var toward = new Vector3(start.x - stand.x, 0f, start.z - stand.z);
                at = stand + (toward.sqrMagnitude > 0.01f ? toward.normalized : Vector3.back) * 0.75f;
            }
            backAt = at;
            return new ArtScene
            {
                id = "way-back",
                viewpoints = new[] { new ArtViewpoint { id = "hall", title = "Back to the gallery", position = new[] { at.x, at.y, at.z } } },
            };
        }

        static float Across(ArtIndexEntry e) => e.canvas_w > 0.05f ? e.canvas_w : 0.65f;
        static float Tall(ArtIndexEntry e) => e.canvas_h > 0.05f ? e.canvas_h : 0.8f;

        void Build(Transform parent)
        {
            float x = Wide * 0.5f, z = Deep * 0.5f;
            var middle = new Vector3(0f, High * 0.5f, 0f);
            var m = new ArtMesh();
            m.Zone("room");
            m.Quad("wood-floor", new Vector3(-x, 0f, -z), new Vector3(-x, 0f, z), new Vector3(x, 0f, z), new Vector3(x, 0f, -z), middle);
            m.Quad("plaster-pale", new Vector3(-x, High, -z), new Vector3(-x, High, z), new Vector3(x, High, z), new Vector3(x, High, -z), middle);
            m.Quad("plaster-pale", new Vector3(-x, 0f, z), new Vector3(x, 0f, z), new Vector3(x, High, z), new Vector3(-x, High, z), middle);
            m.Quad("plaster-pale", new Vector3(-x, 0f, -z), new Vector3(x, 0f, -z), new Vector3(x, High, -z), new Vector3(-x, High, -z), middle);
            m.Quad("plaster-pale", new Vector3(-x, 0f, -z), new Vector3(-x, 0f, z), new Vector3(-x, High, z), new Vector3(-x, High, -z), middle);
            m.Quad("plaster-pale", new Vector3(x, 0f, -z), new Vector3(x, 0f, z), new Vector3(x, High, z), new Vector3(x, High, -z), middle);
            m.Box("wood-dark", new Vector3(0f, 0.06f, z - 0.01f), new Vector3(Wide, 0.12f, 0.02f));
            m.Box("wood-dark", new Vector3(0f, 0.06f, -z + 0.01f), new Vector3(Wide, 0.12f, 0.02f));
            m.Box("wood-dark", new Vector3(x - 0.01f, 0.06f, 0f), new Vector3(0.02f, 0.12f, Deep));
            m.Box("wood-dark", new Vector3(-x + 0.01f, 0.06f, 0f), new Vector3(0.02f, 0.12f, Deep));

            m.Zone("frames");
            for (var i = 0; i < hung.Count; i++)
            {
                var at = Hung(i);
                float w = Across(hung[i]), h = Tall(hung[i]);
                m.Box("gilt", at, new Vector3(w + 0.16f, h + 0.16f, 0.05f));
                m.Box("canvas", at, new Vector3(w, h, 0.06f));
                // The picture itself, where there is one: a painting whose photograph is not here yet hangs blank.
                var picture = "picture-" + hung[i].id;
                if (ArtMaterials.Find(picture) != null)
                {
                    Vector3 front = at - Vector3.forward * 0.031f, right = Vector3.right * (w * 0.5f), up = Vector3.up * (h * 0.5f);
                    m.Picture(picture, front - right - up, front - right + up, front + right + up, front + right - up, front - Vector3.forward);
                }
                Lamp(parent, "Picture light " + hung[i].id, at + new Vector3(0f, 1.1f, -1.3f), 5f, 5f);
                var year = string.IsNullOrEmpty(hung[i].when) ? "" : hung[i].when.Substring(0, Mathf.Min(4, hung[i].when.Length));
                Words(parent, hung[i].title, hung[i].artist + "\n" + hung[i].place + (year == "" ? "" : ", " + year),
                    new Vector3(at.x + w * 0.5f + 0.22f, at.y, z - 0.012f));
            }
            m.Build(parent);
            Lamp(parent, "Room light west", new Vector3(-2.4f, High - 0.4f, -0.6f), 3.2f, 9f);
            Lamp(parent, "Room light east", new Vector3(2.4f, High - 0.4f, -0.6f), 3.2f, 9f);
        }

        static void Lamp(Transform parent, string name, Vector3 at, float strength, float reach)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.93f, 0.82f);
            light.intensity = strength;
            light.range = reach;
            light.shadows = LightShadows.None;
        }

        /// The label beside a painting: its name, then who painted it and where and when. `at` is the middle
        /// of its left edge, on the north wall.
        static void Words(Transform parent, string name, string lines, Vector3 at)
        {
            var go = new GameObject("Label: " + name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            go.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 2f;
            var rect = (RectTransform)go.transform;
            rect.sizeDelta = new Vector2(1050f, 400f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.localScale = Vector3.one * Unit;
            rect.SetPositionAndRotation(parent.TransformPoint(at), parent.rotation);
            var column = go.AddComponent<VerticalLayoutGroup>();
            column.spacing = 14f;
            column.childAlignment = TextAnchor.MiddleLeft;
            column.childControlWidth = column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            foreach (var (words, size) in new[] { (name, NameType), (lines, LineType) })
            {
                var line = new GameObject("Line", typeof(RectTransform));
                line.transform.SetParent(go.transform, false);
                var text = line.AddComponent<Text>();
                text.font = font;
                text.fontSize = size;
                text.color = Ink;
                text.lineSpacing = 1.1f;
                text.horizontalOverflow = HorizontalWrapMode.Wrap;
                text.verticalOverflow = VerticalWrapMode.Overflow;
                text.text = words;
            }
        }

        /// The dark the person passes through: a small black shell around the head, clear when it is not in use.
        void Shade()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Shade";
            go.transform.SetParent(root.transform, false);
            ArtRig.Remove(go.GetComponent<Collider>());
            shade = go.GetComponent<Renderer>();
            shade.sharedMaterial = ArtMaterials.Get("marker");
            shade.shadowCastingMode = ShadowCastingMode.Off;
            shade.receiveShadows = false;
            shade.enabled = false;
        }

        void Follow(Transform head)
        {
            if (shade == null || head == null) return;
            shade.enabled = dark > 0.002f;
            if (!shade.enabled) return;
            // Wide enough to sit past the near edge of what the eye's camera draws, whatever that is set to.
            var eye = head.GetComponent<Camera>();
            var across = Mathf.Max(0.5f, (eye != null ? eye.nearClipPlane : 0.1f) * 6f);
            shade.transform.SetPositionAndRotation(head.position, Quaternion.identity);
            shade.transform.localScale = Vector3.one * across;
            tint.SetColor(BaseColor, new Color(0f, 0f, 0f, Mathf.SmoothStep(0f, 1f, dark)));
            shade.SetPropertyBlock(tint);
        }
    }

    /// Moving the person, and clearing up after a place, done one way everywhere.
    public static class ArtRig
    {
        /// Put the person's head over `target`, facing `yaw`. The app's own mover is used when it gave one.
        public static void Stand(ArtContext ctx, Vector3 target, float yaw)
        {
            if (ctx.move != null)
            {
                ctx.move(target, yaw);
                return;
            }
            if (ctx.rig == null) return;
            var headYaw = ctx.head != null ? ctx.head.eulerAngles.y - ctx.rig.eulerAngles.y : 0f;
            ctx.rig.rotation = Quaternion.Euler(0f, yaw - headYaw, 0f);
            var offset = ctx.head != null ? ctx.head.position - ctx.rig.position : Vector3.zero;
            offset.y = 0f;
            ctx.rig.position = target - offset;
        }

        static readonly HashSet<Mesh> shared = new HashSet<Mesh>();

        /// A shape that more than one place wears: a place that goes leaves it for the others. Who made it counts them, and lets it go
        /// with `Unshare` after the last.
        public static Mesh Share(Mesh shape)
        {
            shared.Add(shape);
            return shape;
        }

        public static void Unshare(Mesh shape)
        {
            shared.Remove(shape);
            Remove(shape);
        }

        /// A place and every shape made for it alone. A shape made in code is nobody's file, so letting go of the thing that wore
        /// it would leave it in memory, and a painting is millions of faces a visit.
        public static void RemoveWhole(GameObject place)
        {
            if (place == null) return;
            var shapes = new HashSet<Mesh>();
            foreach (var part in place.GetComponentsInChildren<MeshFilter>(true)) shapes.Add(part.sharedMesh);
            foreach (var part in place.GetComponentsInChildren<MeshCollider>(true)) shapes.Add(part.sharedMesh);
            Remove(place);
            foreach (var shape in shapes) if (!shared.Contains(shape)) Remove(shape);
        }

        public static void Remove(Object gone)
        {
            if (gone == null) return;
            if (Application.isPlaying) Object.Destroy(gone);
            else Object.DestroyImmediate(gone);
        }
    }
}
