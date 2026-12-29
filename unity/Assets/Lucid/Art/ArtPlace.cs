using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lucid.Art
{
    /// One painting's place, from stepping in to stepping out. It builds the place, shows what can be read,
    /// opens a card when the person points and presses, and moves them between the spots to stand on.
    /// It keeps nothing: no file, no line in a session, no record of where anyone looked.
    public sealed class ArtPlace
    {
        public readonly ArtScene Scene;
        GameObject root;
        IArtWorld world;
        ArtMarkers markers;
        CardPanel panel;
        AmbientMode oldMode;
        Color oldSky, oldEquator, oldGround;
        string open;
        int page;

        public ArtPlace(ArtScene scene) => Scene = scene;

        public string Id => Scene.id;
        public string Title => Scene.title;
        public bool Entered => root != null;
        /// Where the place stands and how far it is turned, for a world that holds several. Set before stepping in.
        public Vector3 Origin;
        public float Turn;
        /// The place itself: its own meters to the world's and back.
        public Transform Root => root != null ? root.transform : null;
        public IArtWorld World => world;
        public CardPanel Panel => panel;
        ArtMarkers.Marker seen;
        float rest;

        /// True when this build knows how to draw the scene. A scene with cards but no builder is not offered.
        public static bool CanBuild(string id) => ArtWorlds.Has(id);

        /// Where one of the scene's things really is, once the place is built.
        public Vector3 Where(string element) => root.transform.TransformPoint(world.Settle(Scene.At(element)));

        /// For an eye that is not the person's, such as a camera sent to look closely: the markers turn to it.
        public void Face(Vector3 eye) => markers.Show(null, eye, open);

        /// The same, for a thing that moves: where it is at this moment.
        public Vector3 Now(string element) => world.Follow(element, out var at) ? root.transform.TransformPoint(at) : Where(element);

        /// The steps still to take while the place is built around the person, and null once it is whole.
        IEnumerator<string> rising;
        bool called;
        float waited;
        Vector3 start;
        /// Longest a step may add to a frame, in milliseconds, before the rest waits for the next one.
        const double Share = 3.0;
        /// True from the moment all of the place is there.
        public bool Whole => Entered && rising == null && !called;
        /// The slowest step so far and how long it took, in milliseconds, for a test to read.
        public string Slowest { get; private set; }
        double slowest;
        /// Told of every step as it is taken, and how long it took in milliseconds, for a test to listen to.
        public System.Action<string, double> Took;

        /// Step in at once and let the place be built around you: first what is far, then the rest behind a blink.
        /// A place that cannot do that is built whole here.
        public void Begin(ArtContext ctx)
        {
            if (Entered) return;
            world = ArtWorlds.Make(Scene.id);
            if (!(world is IArtRises rises))
            {
                world = null;
                Enter(ctx);
                return;
            }
            ArtReady.Learn(world.GetType());
            ArtReady.Hold();
            root = new GameObject("Art place: " + Scene.id);
            root.transform.SetPositionAndRotation(Origin, Quaternion.Euler(0f, Turn, 0f));
            Light();
            rising = rises.Rise(Scene, root.transform);
            rising.MoveNext();
            // The markers and the card are made now, while the eyes are closed, and shown with the land.
            Dress();
            signs.SetActive(false);
            // A step back from where the place begins, so that coming to it is a step ahead.
            var to = Scene.Start();
            start = root.transform.TransformPoint(world.Settle(to.Position));
            var back = to.Position - Quaternion.Euler(0f, to.yaw, 0f) * Vector3.forward;
            ArtRig.Stand(ctx, root.transform.TransformPoint(world.Settle(back)), to.yaw + Turn);
        }

        void Rising(ArtContext ctx)
        {
            world.Tick(ctx);
            if (rising != null)
            {
                var began = Time.realtimeSinceStartupAsDouble;
                double Spent() => (Time.realtimeSinceStartupAsDouble - began) * 1000.0;
                while (Spent() < Share)
                {
                    var before = Spent();
                    var more = rising.MoveNext();
                    var took = Spent() - before;
                    Took?.Invoke(rising.Current, took);
#if UNITY_EDITOR
                    if (took > 12.0) Debug.Log("LUCID art: a slow step, " + rising.Current + " " + took.ToString("0") + " ms");
#endif
                    if (took > slowest)
                    {
                        slowest = took;
                        Slowest = rising.Current + " " + took.ToString("0.0") + " ms";
                    }
                    // Nothing to do but wait for another thread: the frame goes on.
                    if (more && rising.Current != "") continue;
                    if (more) return;
                    rising = null;
                    called = true;
                    waited = 0f;
                    break;
                }
                if (rising != null) return;
            }
            // The land comes while the eyes are closed for the step ahead. If the app does not allow a step now, it is asked
            // again, and after a while the land comes without one.
            var gap = ctx.head.position - start;
            gap.y = 0f;
            if (gap.magnitude > 0.5f && waited < 3f)
            {
                if (waited == 0f || waited > 1.5f && waited - ctx.deltaTime <= 1.5f) ArtRig.Stand(ctx, start, Scene.Start().yaw + Turn);
                waited += Mathf.Max(ctx.deltaTime, 1e-4f);
                gap = ctx.head.position - start;
                gap.y = 0f;
                if (gap.magnitude > 0.5f) return;
            }
            called = false;
            var feet = ctx.head.position;
            feet.y = start.y;
            signs.SetActive(true);
            ((IArtRises)world).Wake(feet);
            Physics.SyncTransforms();
            ArtReady.Free(true);
        }

        public void Enter(ArtContext ctx)
        {
            if (Entered) return;
            root = new GameObject("Art place: " + Scene.id);
            root.transform.SetPositionAndRotation(Origin, Quaternion.Euler(0f, Turn, 0f));
            world = ArtWorlds.Make(Scene.id);
            world.Build(Scene, root.transform);
            Dress();
            Physics.SyncTransforms();
            Light();
            Go(Scene.Start(), ctx);
        }

        GameObject signs;

        void Dress()
        {
            signs = new GameObject("signs");
            signs.transform.SetParent(root.transform, false);
            markers = new ArtMarkers(Scene, signs.transform, settle: world.Settle) { Reach = world.Reach };
            panel = CardPanel.Make(signs.transform);
        }

        void Light()
        {
            oldMode = RenderSettings.ambientMode;
            oldSky = RenderSettings.ambientSkyColor;
            oldEquator = RenderSettings.ambientEquatorColor;
            oldGround = RenderSettings.ambientGroundColor;
            world.Ambient(out var sky, out var equator, out var ground);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = sky;
            RenderSettings.ambientEquatorColor = equator;
            RenderSettings.ambientGroundColor = ground;
        }

        public void Tick(ArtContext ctx)
        {
            if (!Entered || ctx.head == null) return;
            if (!Whole)
            {
                Rising(ctx);
                return;
            }
            Speak(ref ctx);
            ctx.taken = ctx.select && (Offers || open != null || ctx.pointing && markers.Under(ctx.pointerOrigin, ctx.pointerDirection, ctx.head.position) != null);
            world.Tick(ctx);
            markers.Track(world, root.transform);
            var hit = ctx.pointing ? markers.Under(ctx.pointerOrigin, ctx.pointerDirection, ctx.head.position) : null;
            // Nobody who pets a dog wants its name written over it.
            var petting = world is IArtTouched alive && alive.Softs.Busy && !ctx.select && open == null;
            if (signs.activeSelf == petting) signs.SetActive(!petting);
            if (petting)
            {
                rest = 0f;
                Offers = false;
                return;
            }
            // The hand comes first. When it points at nothing, what the eyes have rested on is named instead.
            if (hit == null) hit = Rested(ctx);
            Offers = hit != null || open != null;
            if (ctx.select) Press(hit, ctx);
            markers.Show(hit, ctx.head.position, open);
        }

        /// The thing a hand points at, and where it is; null when it is none of them, or only a spot to stand on.
        public ArtElement Pointed(Vector3 from, Vector3 way, Vector3 head, out Vector3 at)
        {
            var on = markers?.Under(from, way, head);
            at = on != null ? on.Position : Vector3.zero;
            return on?.element;
        }

        /// The thing the eyes have rested on for a moment, if any. Without eye tracking it is what the face is
        /// turned straight at, and that has to last longer, since a head points at things without meaning to.
        ArtMarkers.Marker Rested(ArtContext ctx)
        {
            var from = ctx.gazing ? ctx.gazeOrigin : ctx.head.position;
            var way = ctx.gazing ? ctx.gazeDirection : ctx.head.forward;
            var on = markers.Under(from, way, ctx.head.position);
            if (on != null && on.viewpoint != null) on = null;
            rest = on != null && on == seen ? rest + ctx.deltaTime : 0f;
            seen = on;
            return rest > (ctx.gazing ? 0.8f : 1.6f) ? on : null;
        }

        /// True when a press of the trigger would do something now.
        public bool Offers { get; private set; }

        /// The name the eyes have called up at this moment, for a test to read.
        public string Named => seen != null && rest > 0.8f ? seen.Title : null;

        void Press(ArtMarkers.Marker hit, ArtContext ctx)
        {
            if (hit == null)
            {
                Close();
                return;
            }
            if (hit.viewpoint != null)
            {
                Close();
                Go(hit.viewpoint, ctx);
                return;
            }
            Read(hit.element.id, hit.Position, ctx.head);
        }

        /// Open an element's first card, then its sources, then its next card, then close. Each press is one step.
        public void Read(string element, Vector3 at, Transform head)
        {
            var cards = Scene.CardsFor(element);
            var placeAgain = open != element;
            if (placeAgain)
            {
                open = element;
                page = 0;
            }
            else page++;
            if (page >= cards.Count * 2)
            {
                Close();
                return;
            }
            card = cards[page / 2];
            panel.Show(card, page % 2 == 1, at, head, placeAgain);
        }

        /// The card that is open, the one last spoken for, the voice that reads what he wrote, and how far it has come.
        ArtCard card, spoken;
        AudioSource voice;
        float heard;

        void Speak(ref ArtContext ctx)
        {
            if (card != spoken)
            {
                spoken = card;
                End(voice);
                voice = null;
                heard = 0f;
                var clip = card != null && !string.IsNullOrEmpty(card.heard) && ctx.speak != null ? Resources.Load<AudioClip>(card.heard) : null;
                if (clip != null) voice = ctx.speak(clip);
            }
            // Not `isPlaying`: a voice that waits for a warning is not playing, and has not ended. One that has ended is at its
            // last word, or back at its first.
            if (voice != null)
            {
                if (voice.time < heard || voice.time > voice.clip.length - 0.05f)
                {
                    End(voice);
                    voice = null;
                }
                else heard = voice.time;
            }
            ctx.reading = voice != null;
        }

        static void End(AudioSource s)
        {
            if (s != null) ArtRig.Remove(s.gameObject);
        }

        void Close()
        {
            panel.Hide();
            open = null;
            card = null;
        }

        /// Stand at a viewpoint, facing its way. The app's own mover is used when it gave one.
        public void Go(ArtViewpoint to, ArtContext ctx)
        {
            if (to == null) return;
            ArtRig.Stand(ctx, root.transform.TransformPoint(world.Settle(to.Position)), to.yaw + Turn);
        }

        public void Leave()
        {
            ArtReady.Free(false);
            if (!Entered) return;
            RenderSettings.ambientMode = oldMode;
            RenderSettings.ambientSkyColor = oldSky;
            RenderSettings.ambientEquatorColor = oldEquator;
            RenderSettings.ambientGroundColor = oldGround;
            world.Leave();
            world = null;
            rising = null;
            called = false;
            markers = null;
            panel = null;
            ArtRig.RemoveWhole(root);
            root = null;
            open = null;
            End(voice);
            voice = null;
            card = spoken = null;
            heard = 0f;
        }
    }

    /// The things in a place that can be read, and the spots that can be stood on. Each shows as a faint ring,
    /// so nobody has to hunt for what is there, and the one being pointed at shows brighter with its name.
    public sealed class ArtMarkers
    {
        public sealed class Marker
        {
            public ArtElement element;
            public ArtViewpoint viewpoint;
            public float radius;
            public Transform ring;
            public MeshFilter shape;
            public Renderer draw;
            public string title;
            /// What its place knows it by, for a spot that can move, such as one in a boat.
            public string moves;
            public Vector3 Position => ring.position;
            public string Title => title;
        }

        /// How big a resting dot is and how wide a far thing is to aim at, in degrees seen from the head. A dot,
        /// because a thin ring that small is a pixel wide in the headset and shimmers.
        const float DotDegrees = 0.2f, AimDegrees = 1.6f;
        /// A place as wide as a valley says how far its things may be pointed at.
        public float Reach = 80f;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        readonly List<Marker> all = new List<Marker>();
        readonly MaterialPropertyBlock tint = new MaterialPropertyBlock();
        readonly Mesh ring = Round(0.88f), dot = Round(0f);
        readonly CardPanel.Label label;

        /// `stand` is what goes before the name of a spot on the ground. `settle` puts a point of the scene
        /// file where it really is, for a place whose ground is not flat.
        public ArtMarkers(ArtScene scene, Transform root, string stand = "Stand here: ", System.Func<Vector3, Vector3> settle = null)
        {
            var material = ArtMaterials.Get("marker");
            Vector3 At(Vector3 p) => settle != null ? settle(p) : p;
            foreach (var e in scene.elements)
                all.Add(Make(root, dot, material, e.title, At(e.Anchor), e.radius, e, null));
            foreach (var v in scene.viewpoints)
                all.Add(Make(root, ring, material, stand + v.title, At(v.Position) + Vector3.up * 0.04f, 0.4f, null, v));
            label = CardPanel.Label.Make(root);
        }

        static Marker Make(Transform root, Mesh mesh, Material material, string name, Vector3 at, float radius,
            ArtElement element, ArtViewpoint viewpoint)
        {
            var go = new GameObject("Marker: " + name);
            go.transform.SetParent(root, false);
            go.transform.localPosition = at;
            var shape = go.AddComponent<MeshFilter>();
            shape.sharedMesh = mesh;
            var draw = go.AddComponent<MeshRenderer>();
            draw.sharedMaterial = material;
            draw.shadowCastingMode = ShadowCastingMode.Off;
            draw.receiveShadows = false;
            return new Marker { title = name, moves = element != null ? element.id : "at " + viewpoint.id, element = element, viewpoint = viewpoint, radius = radius, ring = go.transform, shape = shape, draw = draw };
        }

        /// A flat round of radius one, facing along its own z, to be turned toward the head and scaled: a ring
        /// when `inner` is above zero, a filled dot when it is zero.
        static Mesh Round(float inner)
        {
            const int sides = 40;
            var at = new Vector3[sides * 2];
            var tris = new int[sides * 6];
            for (var i = 0; i < sides; i++)
            {
                var a = i * 2f * Mathf.PI / sides;
                var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                at[i * 2] = dir * inner;
                at[i * 2 + 1] = dir;
                int j = (i + 1) % sides, t = i * 6;
                tris[t] = i * 2; tris[t + 1] = i * 2 + 1; tris[t + 2] = j * 2 + 1;
                tris[t + 3] = i * 2; tris[t + 4] = j * 2 + 1; tris[t + 5] = j * 2;
            }
            var mesh = new Mesh { name = inner > 0f ? "Marker ring" : "Marker dot", vertices = at, triangles = tris };
            mesh.RecalculateBounds();
            return mesh;
        }

        /// A thing that moves takes its ring with it.
        public void Track(IArtWorld world, Transform root)
        {
            foreach (var m in all)
                if (world.Follow(m.moves, out var at)) m.ring.position = root.TransformPoint(at);
        }

        /// What the pointer is on, if anything: the marker whose middle the ray passes closest to.
        public Marker Under(Vector3 origin, Vector3 direction, Vector3 head)
        {
            Marker best = null;
            var bestMiss = 1f;
            direction.Normalize();
            foreach (var m in all)
            {
                if (m.viewpoint != null && Flat(m.Position - head).magnitude < 0.7f) continue;
                var to = m.Position - origin;
                var along = Vector3.Dot(to, direction);
                if (along < 0.2f || along > Reach) continue;
                var reach = Mathf.Max(m.radius, Vector3.Distance(m.Position, head) * Mathf.Tan(AimDegrees * Mathf.Deg2Rad));
                var miss = Mathf.Sqrt(Mathf.Max(to.sqrMagnitude - along * along, 0f)) / reach;
                if (miss < bestMiss && !Hidden(m, head))
                {
                    bestMiss = miss;
                    best = m;
                }
            }
            return best;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        /// True when a wall stands between the eyes and the thing: what cannot be seen is not offered. A spot
        /// to stand on is judged a meter above the ground, where a person would be, so a chair leg does not hide it.
        static bool Hidden(Marker m, Vector3 head)
        {
            var to = (m.viewpoint != null ? m.Position + Vector3.up : m.Position) - head;
            var far = to.magnitude;
            var stop = far - Mathf.Min(m.radius + 0.1f, far * 0.5f);
            return stop > 0.1f && Physics.Raycast(head, to / far, stop, ~0, QueryTriggerInteraction.Ignore);
        }

        /// Turn every ring to the head, keep the faint ones the same small size to the eye, and name the one in hand.
        /// `reading` is the thing whose card is open: its name is on the card, so it is not written twice.
        public void Show(Marker pointed, Vector3 head, string reading)
        {
            foreach (var m in all)
            {
                var away = m.Position - head;
                var far = away.magnitude;
                var here = m.viewpoint != null && Flat(away).magnitude < 0.7f;
                m.draw.enabled = !here && far > 0.05f;
                if (!m.draw.enabled) continue;
                var on = m == pointed;
                float size;
                if (m.viewpoint != null)
                {
                    m.ring.rotation = Quaternion.LookRotation(Vector3.up, Vector3.forward);
                    size = on ? 0.42f : 0.34f;
                }
                else
                {
                    m.ring.rotation = Quaternion.LookRotation(away / far);
                    var small = far * Mathf.Tan(DotDegrees * Mathf.Deg2Rad);
                    m.shape.sharedMesh = on ? ring : dot;
                    size = on ? Mathf.Max(m.radius, small * 6f) : small;
                }
                m.ring.localScale = Vector3.one * size;
                tint.SetColor(BaseColor, new Color(1f, 0.93f, 0.78f, on ? 0.95f : 0.5f));
                m.draw.SetPropertyBlock(tint);
            }
            if (pointed == null || (pointed.element != null && pointed.element.id == reading)) label.Hide();
            else label.Show(pointed.Title, pointed.Position, head, pointed.viewpoint != null ? 0.5f : Mathf.Max(pointed.radius, 0.3f));
        }
    }
}
