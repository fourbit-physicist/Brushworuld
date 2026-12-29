using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Art
{
    /// The Starry Night as a place to walk in. It is not the valley near Saint-Rémy: it is the picture, built so
    /// that a person can stand inside it and go where the canvas only points. The frame is the scene file's:
    /// x east, y up, z north, and the person starts at the origin facing east, as the picture does.
    ///
    /// The sky is laid out from the canvas itself. Each star, the moon, the great swirl and its smaller curl sit
    /// where they sit on the canvas (read off a 1600 by 1267 copy of it), and each is a whirl in one flow that
    /// the sky's brushstrokes follow. Past the canvas's edge the sky goes on in the same manner; that part, the
    /// far side of the hills and the paths are ours, and the cards say so.
    public sealed partial class StarryNight : IArtWorld, IArtRises, IArtTouched
    {
        public const string SceneId = "starry-night";

        // The frame the sky's flow is laid out in: its middle is 30 degrees up in the east, the wind runs from
        // north to south across it, and the flow's pole is behind the person, 60 degrees up in the west.
        static readonly Vector3 SkyX = new Vector3(0.8660254f, 0.5f, 0f), SkyY = new Vector3(0f, 0f, -1f), SkyZ = new Vector3(-0.5f, 0.8660254f, 0f);
        /// One repeat of the stroke sheet along the flow, as an angle: a sixteenth of a turn.
        const float Period = 2f * Mathf.PI / 16f;
        const int Whirls = 32, Lamps = 8;

        // On the canvas: across and down in the 1600-wide picture, turns of the whirl (each is one repeat of the
        // stroke sheet, so the strokes join), pull toward its middle, the glow's width in degrees, how yellow,
        // how bright, the width of its heart in degrees.
        static readonly float[][] Painted =
        {
            new[] { 172f, 48f, 2f, 0f, 4.4f, 1.00f, 0.55f, 0.90f },
            new[] { 372f, 42f, -1f, 0f, 2.5f, 1.00f, 0.50f, 0.60f },
            new[] { 548f, 48f, 1f, 0f, 3.1f, 0.80f, 0.50f, 0.60f },
            new[] { 660f, 80f, -1f, 0f, 2.6f, 0.90f, 0.50f, 0.55f },
            new[] { 378f, 218f, 1f, 0f, 3.6f, 1.00f, 0.55f, 0.80f },
            new[] { 978f, 105f, 2f, 0f, 4.7f, 0.80f, 0.50f, 0.80f },
            new[] { 1130f, 290f, -1f, 0f, 4.0f, 0.30f, 0.55f, 0.60f },
            new[] { 520f, 410f, 1f, 0f, 2.5f, 0.30f, 0.50f, 0.50f },
            new[] { 75f, 573f, -1f, 0f, 2.2f, 0.20f, 0.45f, 0.45f },
            new[] { 212f, 605f, 1f, 0f, 2.8f, 0.60f, 0.50f, 0.50f },
            new[] { 568f, 665f, 2f, 0f, 6.5f, 0.35f, 0.60f, 0.90f },      // the morning star
            new[] { 1440f, 215f, 3f, 0f, 9.4f, 0.62f, 0.50f, 0f },        // the moon
            // A width below nothing lightens the strokes around a whirl without making a star of it.
            new[] { 790f, 440f, -6f, -2f, -15f, 0f, 0.26f, 0f },          // the great swirl
            new[] { 1080f, 600f, 2f, 0f, -8f, 0f, 0.22f, 0f },            // its smaller curl
        };
        const int MoonRow = 11;

        // Past the canvas's edge, ours: degrees south of east, degrees up, then as above from the turns on.
        static readonly float[][] Beyond =
        {
            new[] { -75f, 22f, 2f, 0f, 3.0f, 0.80f, 0.50f, 0.60f },
            new[] { -100f, 40f, -2f, 0f, 4.5f, 0.40f, 0.55f, 0.80f },
            new[] { -135f, 18f, 1f, 0f, 2.6f, 1.00f, 0.50f, 0.50f },
            new[] { -152f, 14f, -1f, 0f, 3.2f, 0.60f, 0.50f, 0.60f },
            new[] { 172f, 22f, 2f, 0f, 4.2f, 0.90f, 0.55f, 0.80f },
            new[] { 128f, 14f, -1f, 0f, 3.0f, 0.30f, 0.50f, 0.55f },
            new[] { 105f, 30f, 1f, 0f, 3.4f, 1.00f, 0.50f, 0.60f },
            new[] { 75f, 18f, -1f, 0f, 2.6f, 0.50f, 0.50f, 0.50f },
            new[] { 80f, 55f, -2f, 0f, 4.4f, 0.80f, 0.55f, 0.80f },
            new[] { -40f, 68f, 1f, 0f, 3.0f, 0.70f, 0.50f, 0.55f },
            new[] { 20f, 75f, -1f, 0f, 3.2f, 0.40f, 0.50f, 0.55f },
            new[] { -112f, 56f, 1f, 0f, 2.8f, 0.90f, 0.50f, 0.50f },
            new[] { 148f, 32f, -5f, 2f, -13f, 0f, 0.24f, 0f },            // a second swirl, behind the person, that opens outward
            // Where the whole wind winds in, high in the west: the largest star of all. It turns nothing itself.
            new[] { 180f, 60f, 0f, 0f, 8.5f, 0.85f, 0.55f, 1.1f },
        };

        /// How much the whole wind climbs as it goes: an eighth, which is four rows of the stroke sheet in one
        /// trip around the sky, so the rows meet. Past `Open` (in the flow's own measure) no whirl may sit, and
        /// there the sky may use strokes up to four times larger.
        const float Climb = 0.125f, Open = 1.3f;

        static readonly string[] Cool = { "#111a45", "#172c6c", "#1f3f8c", "#2f5cab", "#5f8bcb", "#9db9dc", "#cfdde0", "#ecebcd" };
        static readonly string[] Warm = { "#22398c", "#3a67a8", "#5f9bb0", "#9cc7b0", "#d9e0a2", "#ece68e", "#e9c84a", "#dc9a1e" };

        static readonly int TimeId = Shader.PropertyToID("_ArtTime"), WalkerId = Shader.PropertyToID("_ArtWalker"), GazeId = Shader.PropertyToID("_ArtGaze");
        static readonly int LampPosId = Shader.PropertyToID("_ArtLampPos"), LampColorId = Shader.PropertyToID("_ArtLampColor"), BlobId = Shader.PropertyToID("_ArtBlob");

        struct Lamp
        {
            public Vector3 at;
            public Color color;
            public float reach;
        }

        readonly List<Lamp> lamps = new List<Lamp>();
        readonly Vector4[] lampAt = new Vector4[Lamps], lampColor = new Vector4[Lamps];
        ArtScene scene;
        Transform root;
        float perDegree, eyeRow, eye, drop, cypressBearing, clock, sorted = -1f;
        Vector3 sortedFrom;
        Vector3 church;
        Vector3 moon;
        Vector3 feet;
        // The way from the hill to the church, a ring around the cypress, and a loop around the hilltop.
        Vector2[] path;
        Vector2[][] ways;
        ArtShade shade;
        ArtGrass meadow, wheat;
        readonly ArtBreeze breeze = new ArtBreeze();
        /// How hard it blows where the person stands, and the breeze itself, for a test.
        public ArtBreeze Breeze => breeze;
        readonly Vector4[] blobs = new Vector4[3];

        // What moves: the walking, the things that lie loose, and what lives here.
        readonly List<Vector3> perches = new List<Vector3>(), treeTops = new List<Vector3>();
        ArtWalk walk;
        ArtLoose loose;
        readonly ArtTouch touch = new ArtTouch();
        public ArtTouch Softs => touch;

        /// What a coat sounds like under a palm.
        void Rustle(ArtContext ctx)
        {
            if (touch.Brushed != null || ctx.play == null) return;
            var play = ctx.play;
            var n = 0;
            touch.Brushed = (s, fast) =>
            {
                var c = Clip("coat-" + (n = (n + 1 + (int)(clock * 7f) % 3) % 4));
                if (c != null) play(c, s.At, Mathf.Lerp(0.14f, 0.36f, Mathf.Clamp01(fast)), 1f + 0.1f * Mathf.Sin(clock * 5f), 0.5f);
            };
        }
        ArtLoose.Thing lantern, toy;
        System.Action<int, float, float> feel;
        StarryLife life;

        /// Where a crow may come down: roof ridges, the wall, the tops of trees.
        internal IList<Vector3> Perches => perches;
        public ArtLoose Loose => loose;
        public ArtWalk Walk => walk;
        public int CrowsInAir => life != null ? life.CrowsInAir : 0;
        public int CrowCount => life != null ? life.CrowCount : 0;
        public Vector3 Cat => life != null ? life.Cat : Vector3.zero;
        public float CatSits => life != null ? life.CatSits : 0f;
        public int CrowRises => life != null ? life.Rises : 0;
        public int CrowsDown(Vector3 at, float within) => life != null ? life.Down(at, within) : 0;
        /// A crow that sits no higher than this above the ground, if there is one.
        public bool CrowSits(float high, out Vector3 at)
        {
            at = default;
            return life != null && life.Sits(high, out at);
        }
        public int SlowBlinks => life != null ? life.SlowBlinks : 0;

        // Where the eyes rest, eased so that a glance does not make the sky flicker.
        Vector3 gaze = Vector3.right;
        float settled, purr;
        readonly float[] rustle = new float[2];

        public float Reach => scene != null ? scene.Layout("reach") : 1600f;

        public void Ambient(out Color sky, out Color equator, out Color ground)
        {
            sky = new Color(0.16f, 0.22f, 0.42f);
            equator = new Color(0.12f, 0.16f, 0.30f);
            ground = new Color(0.05f, 0.07f, 0.12f);
        }

        public Vector3 Settle(Vector3 at) => at.y > 60f ? at : new Vector3(at.x, at.y + Ground(at.x, at.z), at.z);

        public bool Follow(string element, out Vector3 at)
        {
            at = default;
            if (life == null) return false;
            if (element != "lantern" || lantern == null) return life.Where(element, feet, out at);
            at = root.InverseTransformPoint(lantern.Position) + Vector3.up * 0.2f;
            return true;
        }

        /// Where walking is allowed: the hill and the land around it, and the whole of the village. Past that
        /// the land goes on to the hills, to be looked at.
        bool Walkable(float x, float z) => x * x + z * z < 150f * 150f || InVillage(x, z) > 0.25f;

        /// Everything but the sky, so that it can wait out of sight until it is whole: the land, and what lives or lies on it.
        Transform land, living;
        GameObject floor;
        bool here;
        static readonly int WakeId = Shader.PropertyToID("_ArtWake");
        /// How long the color takes to reach the last hill, in seconds, and how far that is.
        const float WakeTime = 7f, WakeFar = 1500f;
        float waking = -1f;
        /// What other threads are still doing, and the word to them that the person has left.
        System.Threading.Tasks.Task painting, firming;
        volatile bool gone;
        /// The parts of the land, from when they are made until they are joined. Their memory is given back by hand.
        ArtMesh[] made;

        static void Drop(ArtMesh[] all)
        {
            if (all == null) return;
            foreach (var m in all) m?.Drop();
        }

        /// All at once, for a picture or a test.
        public void Build(ArtScene s, Transform parent)
        {
            var steps = Raise(s, parent, false);
            while (steps.MoveNext()) { }
        }

        /// While someone is already standing under the sky.
        public IEnumerator<string> Rise(ArtScene s, Transform parent) => Raise(s, parent, true);

        public void Wake(Vector3 from)
        {
            if (floor != null) ArtRig.Remove(floor);
            floor = null;
            foreach (var part in land.GetComponentsInChildren<MeshRenderer>()) part.enabled = true;
            living.gameObject.SetActive(true);
            waking = 0f;
            Shader.SetGlobalVector(WakeId, new Vector4(from.x, from.y, from.z, 1000f));
        }

        void Waking(float dt)
        {
            if (waking < 0f) return;
            waking += dt;
            // Slowly over the near ground, where each stroke can be seen to take its color, then fast to the hills.
            var k = Mathf.Clamp01(waking / WakeTime);
            var at = Shader.GetGlobalVector(WakeId);
            at.w = k < 1f ? 1f / (0.5f + WakeFar * Mathf.Pow(k, 3.4f)) : 0f;
            Shader.SetGlobalVector(WakeId, at);
            if (k >= 1f) waking = -1f;
        }

        IEnumerator<string> Raise(ArtScene s, Transform parent, bool behind)
        {
            scene = s;
            root = parent;
            perDegree = 1600f / s.Layout("view_degrees");
            eyeRow = s.Layout("eye_row");
            eye = s.Layout("eye_height");
            drop = s.Layout("village_drop");
            cypressBearing = s.Layout("cypress_bearing");
            church = Bearing(s.Layout("church_distance"), s.Layout("church_bearing"));
            path = new[] { new Vector2(0f, 0f), new Vector2(26f, -3f), new Vector2(60f, -10f), new Vector2(church.x - 24f, church.z - 4f), new Vector2(church.x - 12f, church.z - 8f) };

            Ways();

            ArtLevel.Use();
            Shader.SetGlobalVector(WakeId, Vector4.zero);
            land = new GameObject("land").transform;
            land.SetParent(root, false);
            living = new GameObject("living").transform;
            living.SetParent(root, false);
            living.gameObject.SetActive(!behind);
            var over = new ArtMesh();
            over.Zone("sky");
            over.Ball("sn-sky", Vector3.zero, Vector3.one, 0, 0f, true, 24, 48);
            over.Build(root);
            Sky();
            if (behind)
            {
                // No lamp is lit yet, and none is left over from an earlier visit.
                for (var i = 0; i < Lamps; i++)
                {
                    lampAt[i] = new Vector4(0f, -9999f, 0f, 0.01f);
                    lampColor[i] = Vector4.zero;
                }
                Shader.SetGlobalVectorArray(LampPosId, lampAt);
                Shader.SetGlobalVectorArray(LampColorId, lampColor);
                // Something underfoot until the land is there: nobody should have to stand on nothing.
                var under = s.Start().Position;
                floor = Made("floor", new Vector3(under.x, Ground(under.x, under.z) - 0.06f, under.z), m => m.Ball("sn-hill", Vector3.zero, new Vector3(2.6f, 0.06f, 2.6f), 3, 0f, false, 6, 40), root);
                // Its one seam goes behind the person.
                floor.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                ArtShade.Meet(ArtMaterials.Get("sn-shade"));
                yield return "sky";
            }
            hung = new ArtHung();
            hung.Begin(Hang);
            // The parts of the land know nothing of one another, so they are made side by side. Two things have to wait:
            // rocks keep clear of trunks, and grass grows along the feet of walls, so both need those to stand already.
            made = new ArtMesh[7];
            var all = made;
            void Make(int i, System.Action<ArtMesh> what)
            {
                if (gone) return;
                var m = all[i] = new ArtMesh();
                what(m);
                m.Prepare();
            }
            var grass = meadow = new ArtGrass(new Rect(-58f, -104f, 188f, 188f));
            var grain = wheat = new ArtGrass(new Rect(-39f, -39f, 78f, 78f), 0.2f);
            // While someone is there, half the machine is left to what they see: painting on every core makes the view stutter.
            var some = new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = behind ? Mathf.Max(2, SystemInfo.processorCount / 2) : -1 };
            void Paint()
            {
                System.Threading.Tasks.Parallel.Invoke(some,
                    () => Make(0, Land),
                    () => Make(1, m => Hills(m, s)),
                    () => Make(2, m => { Cypresses(m, s); Olives(m); }),
                    () => Make(3, m => { Village(m, s); Asylum(m, s); }),
                    () => Make(4, Cobbles),
                    () => Make(6, m => { Wall(m); Irises(m, s); Almond(m, s); Easel(m, s); }));
                // They keep clear of the trunks too, and of the stones, which lie clear of the trunks.
                Boulders();
                System.Threading.Tasks.Parallel.Invoke(some, () => Make(5, m => { Rocks(m); Grass(m); Poppies(m, s); }), () => grain.Map(Wheat, some), () => grass.Map(Meadow, some));
            }
            if (behind)
            {
                painting = System.Threading.Tasks.Task.Run(Paint);
                while (!painting.IsCompleted) yield return "";
                painting.GetAwaiter().GetResult();
            }
            else Paint();
            if (behind)
            {
                var looks = new List<string>();
                foreach (var m in all) looks.AddRange(m.Looks());
                foreach (var one in ArtMaterials.Come(looks)) yield return one;
            }
            var solid = new List<MeshFilter>();
            foreach (var m in all)
            {
                perches.AddRange(m.Perches);
                foreach (var part in m.Raise(land))
                {
                    // Unseen until all of it is there. It is not switched off whole, because then every solid shape would come
                    // to the physics in the one frame it is switched on.
                    if (behind) part.GetComponent<MeshRenderer>().enabled = false;
                    if (ArtMesh.Solid(part)) solid.Add(part);
                    yield return part.name;
                }
            }
            // Working out what is solid takes longest of all, and needs nobody to wait for it.
            var ids = solid.ConvertAll(part => part.sharedMesh.GetInstanceID());
            firming = System.Threading.Tasks.Task.Run(() => System.Threading.Tasks.Parallel.ForEach(ids, some, (id, all) =>
            {
                if (gone) all.Stop();
                else Physics.BakeMesh(id, false);
            }));
            if (behind) while (!firming.IsCompleted) yield return "";
            firming.GetAwaiter().GetResult();
            foreach (var part in solid)
            {
                part.gameObject.AddComponent<MeshCollider>().sharedMesh = part.sharedMesh;
                yield return "solid " + part.name;
            }
            Solid();
            yield return "trunks";
            // Everything that stays where it is casts its shadow once, now. The first sheet lies over the hill and
            // the cypress, the second over all there is to walk to.
            shade = new ArtShade();
            foreach (var _ in shade.Bake(land, root.TransformDirection(moon),
                new ArtShade.Piece { middle = root.TransformPoint(new Vector3(12f, -2f, 2f)), reach = 40f, deep = 240f },
                new ArtShade.Piece { middle = root.TransformPoint(new Vector3(62f, -8f, -16f)), reach = 150f, deep = 520f },
                new ArtShade.Piece { middle = root.TransformPoint(new Vector3(62f, 10f, -16f)), reach = 140f, deep = 90f },
                ArtMaterials.Get("sn-shade"), ArtLevel.Light ? 2048 : 4096, name => name.StartsWith("sky") || name.StartsWith("far")))
                yield return "";

            foreach (var one in hung.Raise(living, "sn-heaven")) yield return one;
            foreach (var one in meadow.Raise(living, "sn-meadow", new ArtGrass.Colors { deep = "#030c0d", leaf = "#1f5a38", light = "#74a548", dry = "#b9ad48", shine = "#bfe0cc" })) yield return one;
            foreach (var one in wheat.Raise(living, "sn-meadow", new ArtGrass.Colors { deep = "#0c140e", leaf = "#66702c", light = "#f4d868", dry = "#d6b044", shine = "#fff2c4" }, true)) yield return one;
            Things(s);
            yield return "things";
            walk = new ArtWalk(root, Ground, Walkable);
            // Crows: some in the wheat beside the path, where nobody sees them until they go up, and three in the olive trees.
            var hidden = new List<Vector3>();
            foreach (var spot in Crows)
                hidden.Add(new Vector3(spot.x, Ground(spot.x, spot.y), spot.y));
            for (var i = 0; i < 3 && i < treeTops.Count; i++) hidden.Add(treeTops[i]);
            var cat = s.At("cat");
            life = new StarryLife(this, living);
            foreach (var one in life.Come(hidden, new Vector3(cat.x, Ground(cat.x, cat.z), cat.z), 250f)) yield return one;
            // What the first moment needs for the first time, a little at a time.
            var none = new ArtContext();
            var from = new Vector3(0f, eye, 0f);
            breeze.Tick(clock, root.TransformPoint(from));
            yield return "first moment";
            meadow?.Tick(none, from);
            yield return "first moment";
            wheat?.Tick(none, from);
            yield return "first moment";
            loose?.Tick(none);
            yield return "first moment";
            Heavens(from, 0f);
            yield return "first moment";
            here = true;
            Tick(new ArtContext());
            yield return "first moment";
        }

        public void Leave()
        {
            Hush();
            Shader.SetGlobalVector(WakeId, Vector4.zero);
            waking = -1f;
            here = false;
            Unhang();
            touch.Clear();
            touch.Brushed = null;
            shade?.Leave();
            shade = null;
            meadow?.Leave();
            wheat?.Leave();
            meadow = wheat = null;
            breeze.Leave();
            // The shapes are about to go, so nothing may still be reading one. That is one shape's time at most.
            gone = true;
            try { firming?.Wait(); }
            catch (System.AggregateException) { }
            // Left before it was whole: the threads stop by themselves, and what they read stays as it is until they do.
            var left = made;
            made = null;
            if (painting != null && !painting.IsCompleted)
            {
                painting.ContinueWith(_ => Drop(left));
                return;
            }
            Drop(left);
            loose?.Leave();
            loose = null;
            lantern = toy = null;
            walk = null;
            life = null;
            perches.Clear();
            treeTops.Clear();
            trunks.Clear();
            edges.Clear();
            lamps.Clear();
            sorted = -1f;
            scene = null;
            root = null;
        }

        // ---- every frame ----

        public void Tick(ArtContext ctx)
        {
            clock += ctx.deltaTime;
            Shader.SetGlobalFloat(TimeId, clock);
            Waking(ctx.deltaTime);
            var there = ctx.rig != null && ctx.head != null;
            if (!here)
            {
                // The land is still being painted, on other threads: until it is whole there is the sky, and nothing else is touched.
                Gaze(ctx, there);
                if (there) HearSky(ctx);
                return;
            }
            if (there && walk != null) walk.Tick(ctx);
            var head = there ? root.InverseTransformPoint(ctx.head.position) : new Vector3(0f, eye, 0f);
            breeze.Tick(clock, root.TransformPoint(head));
            meadow?.Tick(ctx, head);
            wheat?.Tick(ctx, head);
            Heavens(head, ctx.deltaTime);
            feet = new Vector3(head.x, Ground(head.x, head.z), head.z);
            var soles = root.TransformPoint(feet);
            Shader.SetGlobalVector(WalkerId, new Vector4(soles.x, soles.y, soles.z, 0.75f));

            if (sorted < 0f || clock - sorted > 0.3f || (head - sortedFrom).sqrMagnitude > 4f)
            {
                sorted = clock;
                sortedFrom = head;
                lamps.Sort((a, b) => (a.at - sortedFrom).sqrMagnitude.CompareTo((b.at - sortedFrom).sqrMagnitude));
            }

            if (there)
            {
                Rustle(ctx);
                touch.Move(ctx);
            }
            var light = feet + Vector3.up;
            if (loose != null)
            {
                feel = ctx.feel;
                loose.Tick(ctx);
                if (lantern != null) light = root.InverseTransformPoint(lantern.Position) + Vector3.up * 0.12f;
                // Whatever was thrown last is the cat's to chase, until it lies still.
                if (toy != null)
                {
                    if (toy.Held) toy = null;
                    else
                    {
                        life.Toy(root.InverseTransformPoint(toy.Position));
                        if (!toy.thrown) toy = null;
                    }
                }
            }
            Gaze(ctx, there);
            if (life != null)
            {
                var ahead = there ? root.InverseTransformDirection(ctx.head.forward) : Vector3.right;
                ahead.y = 0f;
                ahead = ahead.sqrMagnitude > 0.01f ? ahead.normalized : Vector3.right;
                life.Tick(new StarryLife.Around
                {
                    feet = feet, eyes = head, ahead = ahead, walking = walk != null ? walk.Speed : 0f,
                    lantern = light, lamp = lamps.Count > 0 ? lamps[0].at : light, anyLamp = lamps.Count > 0,
                    leftHand = root.InverseTransformPoint(ctx.left.position), leftThere = ctx.left.tracked,
                    rightHand = root.InverseTransformPoint(ctx.right.position), rightThere = ctx.right.tracked,
                    gaze = gaze, dt = ctx.deltaTime, called = there && ArtTouch.Beckons(ctx, root.TransformPoint(life.Cat), 6f),
                });
                Feel(ctx);
            }
            if (there) Hear(ctx, head);

            // The lantern, wherever it has been carried, and then the lamps nearest the person light the strokes around them.
            var first = 0;
            if (lantern != null)
            {
                var at = root.TransformPoint(light);
                // Never quite still, as a flame is not.
                var flame = 1f + 0.05f * Mathf.Sin(clock * 9.1f) + 0.04f * Mathf.Sin(clock * 14.7f + 1f);
                lampAt[0] = new Vector4(at.x, at.y, at.z, 9f);
                lampColor[0] = (Vector4)new Color(1.0f, 0.74f, 0.32f).linear * (2.1f * flame);
                first = 1;
            }
            for (var i = first; i < Lamps; i++)
            {
                var on = i - first < lamps.Count;
                var at = on ? root.TransformPoint(lamps[i - first].at) : new Vector3(0f, -9999f, 0f);
                lampAt[i] = new Vector4(at.x, at.y, at.z, on ? lamps[i - first].reach : 0.01f);
                lampColor[i] = on ? (Vector4)lamps[i - first].color.linear : Vector4.zero;
            }
            // The cat, the lantern and the person each darken the ground under them.
            void Blob(int i, Vector3 at, float big)
            {
                var w = root.TransformPoint(at);
                blobs[i] = new Vector4(w.x, w.y, w.z, big);
            }
            Blob(0, Cat + Vector3.up * 0.16f, life != null ? 0.17f : 0f);
            Blob(1, light, lantern != null ? 0.11f : 0f);
            Blob(2, feet + Vector3.up * 0.3f, there ? 0.24f : 0f);
            Shader.SetGlobalVectorArray(BlobId, blobs);
            Shader.SetGlobalVectorArray(LampPosId, lampAt);
            Shader.SetGlobalVectorArray(LampColorId, lampColor);
        }

        /// Follow where the eyes rest: the headset's own word when it gives one, else straight ahead of the face.
        /// It lives in this frame only. Nothing about where someone looks is kept or written anywhere.
        void Gaze(ArtContext ctx, bool there)
        {
            if (!there) return;
            var way = root.InverseTransformDirection(ctx.gazing ? ctx.gazeDirection : ctx.head.forward).normalized;
            if (way.sqrMagnitude < 0.5f) return;
            var dt = ctx.deltaTime;
            settled = Vector3.Dot(way, gaze) > 0.985f ? Mathf.MoveTowards(settled, 1f, dt * 0.9f) : Mathf.MoveTowards(settled, 0.25f, dt * 1.6f);
            gaze = dt > 0f ? Vector3.Slerp(gaze, way, 1f - Mathf.Exp(-dt * 7f)).normalized : way;
            var out_ = root.TransformDirection(gaze);
            Shader.SetGlobalVector(GazeId, new Vector4(out_.x, out_.y, out_.z, settled));
        }

        /// What the hands feel: the cat's purr, and the wheat as a hand is drawn through it.
        void Feel(ArtContext ctx)
        {
            if (ctx.feel == null || ctx.deltaTime <= 0f) return;
            purr -= ctx.deltaTime;
            if (life.Greets > 0.5f && purr <= 0f)
            {
                // A purr is a flutter of about 25 beats a second that swells as the cat breathes in and out.
                purr = 0.04f;
                ctx.feel(life.GreetsHand, (0.10f + 0.07f * Mathf.Sin(clock * 4.2f)) * life.Greets, 0.02f);
            }
            for (var h = 0; h < 2; h++)
            {
                var hand = h == 0 ? ctx.left : ctx.right;
                rustle[h] -= ctx.deltaTime;
                if (!hand.tracked || rustle[h] > 0f) continue;
                var at = root.InverseTransformPoint(hand.position);
                var pace = hand.velocity.magnitude;
                if (pace < 0.25f || at.y - Ground(at.x, at.z) > 0.85f || Bare(at.x, at.z)) continue;
                rustle[h] = Mathf.Lerp(0.09f, 0.03f, Mathf.Clamp01(pace / 2f));
                ctx.feel(h, Mathf.Lerp(0.04f, 0.14f, Mathf.Clamp01(pace / 2f)), 0.01f);
            }
        }

        // ---- the sky ----

        Vector3 FromCanvas(float x, float y)
        {
            float a = (x - 800f) / perDegree * Mathf.Deg2Rad, up = (eyeRow - y) / perDegree * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(up) * Mathf.Cos(a), Mathf.Sin(up), -Mathf.Cos(up) * Mathf.Sin(a));
        }

        static Vector3 Toward(float southOfEast, float up)
        {
            float a = southOfEast * Mathf.Deg2Rad, e = up * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(e) * Mathf.Cos(a), Mathf.Sin(e), -Mathf.Cos(e) * Mathf.Sin(a));
        }

        void Sky()
        {
            var whirl = new Vector4[Whirls];
            var star = new Vector4[Whirls];
            var look = new Vector4[Whirls];
            int count = 0, turns = 0, pulls = 0;
            void Add(Vector3 toward, float[] row)
            {
                if (count >= Whirls) return;
                var q = new Vector3(Vector3.Dot(toward, SkyX), Vector3.Dot(toward, SkyY), Vector3.Dot(toward, SkyZ));
                var up = Mathf.Clamp(q.z, -0.9995f, 0.9995f);
                var high = 0.5f * Mathf.Log((1f + up) / (1f - up));
                if ((row[2] != 0f || row[3] != 0f) && high > Open - 0.05f)
                    Debug.LogError("LUCID art: a whirl of the sky sits too near where the wind winds in: " + row[0] + ", " + row[1]);
                // A whirl's turn and pull are whole repeats of the stroke sheet, written here as the shader wants them.
                whirl[count] = new Vector4(Mathf.Atan2(q.y, q.x), high, row[2] / 16f, row[3] / 32f);
                star[count] = new Vector4(toward.x, toward.y, toward.z, row[4] * Mathf.Deg2Rad);
                look[count] = new Vector4(row[5], row[6], row[7] * Mathf.Deg2Rad, 0.13f + 0.071f * count);
                turns += Mathf.RoundToInt(row[2]);
                pulls += Mathf.RoundToInt(row[3]);
                count++;
            }
            foreach (var row in Painted) Add(FromCanvas(row[0], row[1]), row);
            foreach (var row in Beyond) Add(Toward(row[0], row[1]), row);
            // Anything else would leave one seam down the western sky, so it is a mistake worth seeing.
            if (turns % 8 != 0 || pulls % 8 != 0) Debug.LogError("LUCID art: the sky's whirls must sum to nothing, in turns (" + turns + ") and in pulls (" + pulls + ")");

            moon = FromCanvas(Painted[MoonRow][0], Painted[MoonRow][1]);
            Shader.SetGlobalTexture("_ArtStrokes", Resources.Load<Texture2D>(ArtMaterials.Strokes));
            Shader.SetGlobalVector("_ArtSkyX", SkyX);
            Shader.SetGlobalVector("_ArtSkyY", SkyY);
            Shader.SetGlobalVector("_ArtSkyZ", SkyZ);
            Shader.SetGlobalVectorArray("_ArtWhirl", whirl);
            Shader.SetGlobalVectorArray("_ArtStar", star);
            Shader.SetGlobalVectorArray("_ArtStarLook", look);
            whirls = whirl;
            stars = star;
            looks = look;
            whirlCount = count;
            Shader.SetGlobalFloat("_ArtWhirlCount", count);
            Shader.SetGlobalVectorArray("_ArtSkyCool", Pigments(Cool));
            Shader.SetGlobalVectorArray("_ArtSkyWarm", Pigments(Warm));
            Shader.SetGlobalVector("_ArtMoon", new Vector4(moon.x, moon.y, moon.z, 3.7f * Mathf.Deg2Rad));
            Shader.SetGlobalVector("_ArtSkyBand", new Vector4(8f * Mathf.Deg2Rad, 12f * Mathf.Deg2Rad, 6f * Mathf.Deg2Rad, 0.38f));
            Shader.SetGlobalVector("_ArtSkyTune", new Vector4(Period, 0.012f, 0.5f, 0.7f));
            Shader.SetGlobalVector("_ArtSkyTilt", new Vector4(Climb, Open, 0f, 0f));
            Shader.SetGlobalVector("_ArtCanvas", ArtMaterials.Hex("#9c8f6a").linear);

            Shader.SetGlobalVector("_ArtMoonDir", root.TransformDirection(moon));
            Shader.SetGlobalVector("_ArtWest", root.TransformDirection(new Vector3(-0.72f, 0.52f, 0.46f)));
            Shader.SetGlobalVector("_ArtMoonColor", new Color(0.86f, 0.90f, 1.00f).linear);
            Shader.SetGlobalVector("_ArtAir", new Color(0.20f, 0.25f, 0.40f).linear);
            var mist = ArtMaterials.Hex("#2f4d96").linear;
            Shader.SetGlobalVector("_ArtMist", new Vector4(mist.r, mist.g, mist.b, 0.00065f));
            ArtBreeze.Blow(root, 0.72f, -0.69f, 0.55f);
        }

        static Vector4[] Pigments(string[] hex)
        {
            var made = new Vector4[hex.Length];
            for (var i = 0; i < hex.Length; i++) made[i] = ArtMaterials.Hex(hex[i]).linear;
            return made;
        }

        // ---- the ground ----

        static float Smooth(float from, float to, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, x));

        static float Hash(int a, int b, int seed)
        {
            unchecked
            {
                var n = (uint)(a * 374761393 + b * 668265263 + seed * 1442695041);
                n = (n ^ (n >> 13)) * 1274126177u;
                return ((n ^ (n >> 16)) & 0xffffff) / 16777215f;
            }
        }

        static float Noise(float x, float z, int seed)
        {
            int xi = Mathf.FloorToInt(x), zi = Mathf.FloorToInt(z);
            float fx = x - xi, fz = z - zi;
            fx = fx * fx * (3f - 2f * fx);
            fz = fz * fz * (3f - 2f * fz);
            return Mathf.Lerp(Mathf.Lerp(Hash(xi, zi, seed), Hash(xi + 1, zi, seed), fx),
                Mathf.Lerp(Hash(xi, zi + 1, seed), Hash(xi + 1, zi + 1, seed), fx), fz);
        }

        /// A point on the ground a distance away, so many degrees south of east.
        static Vector3 Bearing(float far, float southOfEast)
        {
            var a = southOfEast * Mathf.Deg2Rad;
            return new Vector3(far * Mathf.Cos(a), 0f, -far * Mathf.Sin(a));
        }

        /// 1 in the village, 0 well outside it.
        float InVillage(float x, float z)
        {
            float dx = (x - church.x) / 62f, dz = (z - church.z + 18f) / 80f;
            return 1f - Smooth(0.75f, 1.15f, Mathf.Sqrt(dx * dx + dz * dz));
        }

        /// How high the ground is. The person starts on a hill; the village lies in the valley below it to the
        /// east, and the land rises again toward the hills.
        public float Ground(float x, float z)
        {
            if (scene == null) return 0f;
            var r = Mathf.Sqrt(x * x + z * z);
            // The hilltop reaches out toward the cypress, so the tree stands on high ground. Everywhere else the
            // hill falls away at once, steeply and then more gently, so the valley lies open below.
            var beside = Mathf.DeltaAngle(Mathf.Atan2(-z, x) * Mathf.Rad2Deg, cypressBearing) / 14f;
            var out_ = Mathf.Max(0f, r / (1f + 3.4f * Mathf.Exp(-0.5f * beside * beside)) - 3.5f);
            var fall = 1f - Mathf.Exp(-out_ * out_ / (out_ + 7f) / 42f);
            var village = InVillage(x, z);
            var roll = (Noise(x * 0.011f, z * 0.011f, 3) - 0.5f) * 9f * Smooth(60f, 160f, r)
                + (Noise(x * 0.045f, z * 0.045f, 5) - 0.5f) * 1.6f * Smooth(10f, 50f, r);
            var hill = -drop * fall + 14f * Mathf.Pow(Smooth(190f, 640f, r), 1.6f) + roll;
            // Feet have worn the paths into the hill: a hollow a hand deep, with a bank thrown up on each side.
            if (village < 1f && r < 130f)
            {
                var off = FromPath(x, z);
                if (off < 3.2f)
                    hill += (0.17f * Smooth(0.75f, 1.55f, off) * (1f - Smooth(1.9f, 3.1f, off)) * (0.5f + Noise(x * 0.5f, z * 0.5f, 6)) - 0.13f * (1f - Smooth(0.45f, 1.15f, off))) * Smooth(0.6f, 2.6f, r);
            }
            // Hummocks, so the wheat does not stand on a tablecloth.
            hill += (Noise(x * 0.23f, z * 0.23f, 12) - 0.5f) * 0.34f * Smooth(3f, 9f, r) * (1f - Smooth(120f, 200f, r));
            return Mathf.Lerp(hill, -drop + (Noise(x * 0.06f, z * 0.06f, 8) - 0.5f) * 0.3f, village);
        }

        /// How far a point is from the nearest path.
        float FromPath(float x, float z)
        {
            var best = float.MaxValue;
            var p = new Vector2(x, z);
            foreach (var way in ways)
                for (var i = 0; i + 1 < way.Length; i++)
                {
                    var along = way[i + 1] - way[i];
                    var t = Mathf.Clamp01(Vector2.Dot(p - way[i], along) / along.sqrMagnitude);
                    best = Mathf.Min(best, (p - (way[i] + along * t)).sqrMagnitude);
                }
            return Mathf.Sqrt(best);
        }

        /// The point so many meters along the path from the hill, and the direction across the path there.
        Vector2 OnPath(float along, out Vector2 across)
        {
            for (var i = 0; i + 1 < path.Length; i++)
            {
                var leg = path[i + 1] - path[i];
                var far = leg.magnitude;
                if (along > far && i + 2 < path.Length)
                {
                    along -= far;
                    continue;
                }
                across = new Vector2(-leg.y, leg.x) / far;
                return path[i] + leg / far * Mathf.Min(along, far);
            }
            across = Vector2.up;
            return path[path.Length - 1];
        }

        float GroundTone(float x, float z)
        {
            var r = Mathf.Sqrt(x * x + z * z);
            var village = InVillage(x, z);
            var tone = 0.02f + 0.16f * (1f - Smooth(30f, 58f, r));                                   // the wheat on the hill
            var field = Hash(Mathf.FloorToInt((x * 0.8f + z * 0.6f) / 46f), Mathf.FloorToInt((z * 0.8f - x * 0.6f) / 60f), 9);
            tone += (field - 0.5f) * 0.30f * Smooth(50f, 90f, r) * (1f - village);                 // the patchwork of fields
            tone -= 0.12f * Smooth(220f, 520f, r);
            tone += 0.26f * (1f - Smooth(0.5f, 1.7f, FromPath(x, z)));
            if (village > 0.5f)
            {
                // Trodden earth in the lanes and around the church, dark between the stones.
                var lane = float.MaxValue;
                for (var i = 0; i < Lanes; i++) lane = Mathf.Min(lane, Mathf.Abs(x - Lane(i, z)));
                float dx = (x - church.x) / 11.5f, dz = (z - church.z + 6f) / 19.5f;
                tone -= 0.34f * Mathf.Max(1f - Smooth(1.7f, 2.9f, lane), 1f - Smooth(0.9f, 1.08f, Mathf.Sqrt(dx * dx + dz * dz)));
            }
            // Hardly any light comes down between the blades.
            if (village < 0.3f && r < 125f) tone -= 0.55f * Smooth(0.55f, 0.95f, FromPath(x, z)) * (1f - Smooth(90f, 125f, r)) * Smooth(0.3f, 0.1f, village);
            return tone - 0.10f * village;
        }

        void Land(ArtMesh m)
        {
            m.Zone("land");
            // Rings around the start: a hand apart underfoot, wider with distance, but never more than a stride
            // apart where there is a village to walk through.
            var rings = new List<float> { 0f, 0.4f };
            while (rings[rings.Count - 1] < 850f)
            {
                var r = rings[rings.Count - 1];
                rings.Add(r + (r < 200f ? Mathf.Clamp(r * 0.032f, 0.12f, 1.6f) : r * 0.06f));
            }
            var last = rings.Count - 1;
            Vector2 Spot(float u, float v)
            {
                var r = rings[Mathf.RoundToInt(v * last)];
                return new Vector2(r * Mathf.Cos(u * 2f * Mathf.PI), r * Mathf.Sin(u * 2f * Mathf.PI));
            }
            m.Grid("sn-ground", 512, last,
                (u, v) => { var p = Spot(u, v); return new Vector3(p.x, Ground(p.x, p.y), p.y); },
                (u, v) => { var p = Spot(u, v); return new Vector2(p.y + 6f * Mathf.Sin(p.x * 0.03f), p.x + 6f * Mathf.Sin(p.y * 0.027f)); },
                p => Vector3.up,
                (u, v) => { var p = Spot(u, v); return new Vector4(GroundTone(p.x, p.y), 0f, 0f, 0f); });
        }

        // ---- the hills ----

        // Degrees south of east, then how many degrees above eye level the crest stands there. Between -50 and 50
        // the numbers are read off the canvas; the rest is ours.
        static readonly float[] NearCrest = { -180f, 3f, -120f, 2.5f, -75f, 0.5f, -50f, -0.5f, -30f, 0.8f, -15f, 2.2f, -5f, 3.6f, 5f, 5.4f, 15f, 6.9f, 25f, 5.2f, 35f, 7.4f, 45f, 9.5f, 60f, 10.5f, 90f, 9f, 130f, 6f, 180f, 3f };
        static readonly float[] FarCrest = { -180f, 6f, -100f, 4f, -50f, 1.5f, -20f, 2.5f, 0f, 4.5f, 20f, 7.2f, 30f, 9.6f, 40f, 13f, 46f, 15.2f, 55f, 14.2f, 75f, 12f, 110f, 13f, 150f, 9f, 180f, 6f };
        static readonly float[] LastCrest = { -180f, 7f, -90f, 5f, -30f, 3.5f, 10f, 5f, 50f, 9f, 100f, 11f, 150f, 9f, 180f, 7f };

        static float Crest(float[] table, float bearing)
        {
            for (var i = 0; i + 3 < table.Length; i += 2)
                if (bearing <= table[i + 2])
                {
                    var t = Mathf.InverseLerp(table[i], table[i + 2], bearing);
                    return Mathf.Lerp(table[i + 1], table[i + 3], t * t * (3f - 2f * t));
                }
            return table[table.Length - 1];
        }

        void Hills(ArtMesh m, ArtScene s)
        {
            m.Zone("far hills");
            Ridge(m, s.Layout("hills_near"), 150f, NearCrest, 1.3f, 0.04f);
            Ridge(m, s.Layout("hills_far"), 240f, FarCrest, 2.9f, -0.05f);
            Ridge(m, s.Layout("hills_far") * 1.5f, 300f, LastCrest, 4.1f, -0.14f);
        }

        void Ridge(ArtMesh m, float far, float thick, float[] crest, float seed, float tone)
        {
            const float foot = -40f;
            Vector3 At(float u, float v)
            {
                var bearing = u * 360f - 180f;
                var rise = Crest(crest, bearing) + 0.45f * Mathf.Sin(u * 2f * Mathf.PI * 7f + seed) + 0.3f * Mathf.Sin(u * 2f * Mathf.PI * 13f + seed * 2f);
                var top = eye + far * Mathf.Tan(rise * Mathf.Deg2Rad);
                float away, y;
                if (v <= 0.625f)
                {
                    var t = v / 0.625f;
                    away = far - thick * (1f - t);
                    y = Mathf.Lerp(foot, top, Mathf.Sin(t * Mathf.PI * 0.5f));
                }
                else
                {
                    var t = (v - 0.625f) / 0.375f;
                    away = far + thick * 0.45f * t;
                    y = Mathf.Lerp(top, foot, t * t);
                }
                // Spurs and gullies run down them, so the moon has sides to light and sides to leave dark.
                var turn = u * 2f * Mathf.PI;
                var fold = Mathf.Sin(turn * 23f + seed * 3f + v * 1.4f) + 0.7f * Mathf.Sin(turn * 41f - seed + v * 2.3f) + 0.45f * Mathf.Sin(turn * 71f + seed * 5f - v * 1.7f);
                away += fold * thick * 0.13f * Mathf.Sin(Mathf.Clamp01(v / 0.625f) * Mathf.PI);
                var a = bearing * Mathf.Deg2Rad;
                return new Vector3(away * Mathf.Cos(a), y, -away * Mathf.Sin(a));
            }
            m.Grid("sn-hill", 480, 16, At,
                (u, v) =>
                {
                    // His hills are hatched on the slant.
                    float along = u * 2f * Mathf.PI * far, across = v * thick * 1.5f;
                    return new Vector2(along * 0.82f + across * 0.57f, across * 0.82f - along * 0.57f);
                },
                p => Vector3.up,
                (u, v) => new Vector4(tone + 0.22f * (v <= 0.625f ? v / 0.625f : 1f) - 0.1f, v <= 0.625f ? v / 0.625f : 1f - (v - 0.625f) / 0.375f, 0f, 0f));
        }

        // ---- the wheat and the flowers ----

        void Blade(ArtMesh m, string look, Vector3 foot, float height, float width, float yaw, float lean, float tone)
        {
            Vector3 side = new Vector3(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw)), ahead = new Vector3(-side.z, 0f, side.x);
            m.Grid(look, 1, 2,
                (u, v) => foot + Vector3.up * (v * height * (1f - 0.35f * lean * v)) + ahead * (lean * v * v * height)
                    + side * ((u - 0.5f) * width * (v > 0.4f && v < 0.9f ? 1.5f : v >= 0.9f ? 0.35f : 1f)),
                (u, v) => new Vector2(v * height + foot.x, u * width * 4f + foot.z),
                p => ahead + Vector3.up * 0.2f,
                (u, v) => new Vector4(tone + v * 0.3f, v, 0f, 0f));
        }

        /// True where no wheat was sown: the path, under the cypress, the iris bed, around the easel. `in_` asks
        /// for that much room from the wheat's edge.
        bool NoWheat(float x, float z, float in_)
        {
            var cypress = Bearing(scene.Layout("cypress_distance"), scene.Layout("cypress_bearing"));
            Vector3 bed = scene.At("irises"), easel = scene.At("painting");
            // Long grass lies between the path and the wheat, in a band as broad as it happens to be; only around the crows it stays wheat.
            var band = 1.0f + 2.6f * Smooth(0.25f, 0.75f, Noise(x * 0.13f, z * 0.13f, 44));
            foreach (var c in Crows) if ((new Vector2(x, z) - c).sqrMagnitude < 2f) band = 1.0f;
            return FromPath(x, z) < band - in_ || new Vector2(x - cypress.x, z - cypress.z).magnitude < 5.5f - in_
                || new Vector2(x - bed.x, z - bed.z).magnitude < 1.5f - in_ || new Vector2(x - easel.x, z - easel.z).magnitude < 1.2f - in_;
        }

        static readonly Vector2[] Crows = { new Vector2(9.3f, 1.5f), new Vector2(13.6f, -4.6f), new Vector2(20.3f, 0.1f), new Vector2(25.6f, -6f), new Vector2(33.6f, -1.7f), new Vector2(40.4f, -9f) };

        /// The long grass of the hill: beside the paths, around the cypress and over the open slopes, combed by the wind into waves.
        ArtGrass.Spot Meadow(float x, float z)
        {
            var spot = new ArtGrass.Spot { height = Ground(x, z) };
            float r = Mathf.Sqrt(x * x + z * z), off = FromPath(x, z), village = InVillage(x, z);
            if (village > 0.3f || off < 0.45f) return spot;
            Vector3 bed = scene.At("irises"), easel = scene.At("painting");
            if (OnBoulder(x, z, -0.12f)) return spot;
            // Among the irises it is kept short, so they stand in green and not on bare earth.
            var among = Mathf.Max(Mathf.Abs(x - bed.x), Mathf.Abs(z - bed.z));
            var clear = new Vector2(x - easel.x, z - easel.z).magnitude - 0.55f;
            foreach (var t in trunks) clear = Mathf.Min(clear, new Vector2(x - t.x, z - t.z).magnitude - t.w);
            if (clear < 0f) return spot;
            // Where wheat stands there is only a little between its stalks.
            var sown = r < 36f && r > 1f && !NoWheat(x, z, 0f);
            const float e = 0.5f;
            var downhill = new Vector2(Ground(x - e, z) - Ground(x + e, z), Ground(x, z - e) - Ground(x, z + e)) / (2f * e);
            spot.tall = (sown ? 0.22f : Mathf.Lerp(0.34f, 0.60f, Noise(x * 0.21f, z * 0.21f, 45))) * Smooth(0.45f, 0.95f, off) * Smooth(0f, 0.5f, clear) * Smooth(0.3f, 0.1f, village) * Mathf.Lerp(0.36f, 1f, Smooth(1.0f, 1.5f, among));
            spot.lie = ArtGrass.Combed(x, z, downhill, 46) * (sown ? 0.5f : 1f);
            // Under the tall wheat half of it is enough: the stalks hide the rest.
            spot.less = sown ? 0.5f * Smooth(0.7f, 0.95f, Grazed(x, z)) : 0f;
            return spot;
        }

        /// Open ground, where a small animal can be seen: not in the wheat and not among the irises.
        internal bool Bare(float x, float z)
        {
            var r = Mathf.Sqrt(x * x + z * z);
            var bed = scene.At("irises");
            if (new Vector2(x - bed.x, z - bed.z).magnitude < 1.7f) return false;
            return r < 1.0f || r > 36f || NoWheat(x, z, 0.25f);
        }

        /// Toward the valley the field is grazed short, so the village is seen over it.
        static float Grazed(float x, float z)
        {
            var south = Mathf.Atan2(-z, x) * Mathf.Rad2Deg;
            return Mathf.Lerp(0.46f, 1f, Mathf.Max(Smooth(2f, -8f, south), Smooth(52f, 62f, south)));
        }

        ArtGrass.Spot Wheat(float x, float z)
        {
            var spot = new ArtGrass.Spot { height = Ground(x, z) };
            float r = Mathf.Sqrt(x * x + z * z);
            if (r < 1f || r > 36f || NoWheat(x, z, 0f) || OnBoulder(x, z, 0.05f)) return spot;
            spot.tall = Mathf.Lerp(0.78f, 0.98f, Noise(x * 0.3f, z * 0.3f, 47)) * Grazed(x, z) * Smooth(36f, 34f, r);
            spot.lie = ArtGrass.Combed(x, z, Vector2.zero, 48) * 0.42f;
            return spot;
        }

        /// One petal: it leaves the flower's middle toward `yaw`, climbs by `rise` and falls by `droop`. `sway`
        /// is how much of the wind it takes: all of it on a stem, so flower and stem never come apart.
        void Petal(ArtMesh m, string look, Vector3 from, float yaw, float length, float width, float rise, float droop, float tone, float sway = 1f, int steps = 3)
        {
            Vector3 out_ = new Vector3(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw)), side = new Vector3(-out_.z, 0f, out_.x);
            m.Grid(look, 2, steps,
                (u, v) => from + out_ * (v * length) + Vector3.up * (length * (rise * v - droop * v * v))
                    // Hollowed a little across, as a petal is.
                    + side * ((u - 0.5f) * width * Mathf.Sin(Mathf.PI * (0.12f + 0.8f * v))) + Vector3.up * (Mathf.Abs(u - 0.5f) * width * 0.35f * v),
                (u, v) => new Vector2(v * length + from.x, u * width + from.z),
                p => Vector3.up + out_ * 0.3f,
                (u, v) => new Vector4(tone + 0.25f * v, sway, 0f, 0f));
        }

        /// Where a blade made by `Blade` ends, for the flower that sits on it.
        static Vector3 Tip(Vector3 foot, float height, float yaw, float lean) =>
            foot + Vector3.up * (height * (1f - 0.35f * lean)) + new Vector3(-Mathf.Sin(yaw), 0f, Mathf.Cos(yaw)) * (lean * height);

        /// Irises, as in the asylum's walled garden, which he painted soon after he arrived: sword leaves, and
        /// on each stem three petals that arch out and hang and three that stand.
        void Irises(ArtMesh m, ArtScene s)
        {
            var random = new System.Random(5);
            float R(float from, float to) => Mathf.Lerp(from, to, (float)random.NextDouble());
            var bed = s.At("irises");
            m.Zone("soft irises");
            for (var i = 0; i < 24; i++)
            {
                float x = bed.x + R(-1.05f, 1.05f), z = bed.z + R(-1.05f, 1.05f);
                var foot = new Vector3(x, Ground(x, z) - 0.02f, z);
                for (var b = 0; b < 6; b++)
                    Blade(m, "sn-leaf", foot + new Vector3(R(-0.07f, 0.07f), 0f, R(-0.07f, 0.07f)), R(0.42f, 0.7f), 0.05f, R(0f, 3.14f), R(0.05f, 0.4f), R(-0.2f, 0.2f));
                float tall = R(0.6f, 0.84f), yaw = R(0f, 3.14f), lean = R(0.02f, 0.1f), turn = R(0f, 2.1f), tone = R(-0.2f, 0.25f);
                Blade(m, "sn-leaf", foot, tall, 0.018f, yaw, lean, -0.1f);
                var top = Tip(foot, tall, yaw, lean);
                for (var k = 0; k < 3; k++)
                {
                    Petal(m, "sn-iris", top, turn + k * 2.094f, 0.085f, 0.06f, 0.55f, 1.05f, tone);
                    Petal(m, "sn-iris", top, turn + k * 2.094f + 1.047f, 0.07f, 0.045f, 1.7f, 0.55f, tone + 0.2f);
                }
            }
        }

        /// Red poppies in the wheat, as in Poppies and Butterflies: a drift of them where the card is, and
        /// others in ones and twos along the path. Four broad petals in a cup around a dark heart, and two
        /// smaller ones within.
        void Poppies(ArtMesh m, ArtScene s)
        {
            var random = new System.Random(48);
            float R(float from, float to) => Mathf.Lerp(from, to, (float)random.NextDouble());
            var drift = s.At("poppies");
            m.Zone("soft poppies");
            for (var i = 0; i < 170; i++)
            {
                Vector2 at;
                if (i < 46) at = new Vector2(drift.x + R(-1.4f, 1.4f), drift.z + R(-1.1f, 1.1f));
                else
                {
                    var spot = OnPath(R(3f, 33f), out var across);
                    at = spot + across * (R(1.3f, 4.2f) * (random.Next(2) == 0 ? -1f : 1f));
                }
                // As tall as the wheat they stand in, which is grazed short toward the valley.
                var south = Mathf.Atan2(-at.y, at.x) * Mathf.Rad2Deg;
                float tall = south > -4f && south < 58f ? R(0.4f, 0.58f) : R(0.84f, 1.1f), yaw = R(0f, 6.2832f), lean = R(0.06f, 0.3f);
                if (OnBoulder(at.x, at.y, 0.06f)) continue;
                var foot = new Vector3(at.x, Ground(at.x, at.y) - 0.02f, at.y);
                Blade(m, "sn-leaf", foot, tall, 0.014f, yaw, lean, R(-0.3f, 0f));
                var top = Tip(foot, tall, yaw, lean);
                float wide = R(0.04f, 0.058f), turn = R(0f, 1.57f), tone = R(-0.25f, 0.2f), open = R(0.55f, 1.15f);
                for (var k = 0; k < 4; k++) Petal(m, "sn-poppy", top, turn + k * 1.571f, wide, wide * 1.35f, open, 0.35f, tone);
                for (var k = 0; k < 2; k++) Petal(m, "sn-poppy", top, turn + 0.785f + k * 3.1416f, wide * 0.7f, wide, open + 0.6f, 0.2f, tone - 0.25f);
                // The dark heart is of the petals' own paint, so it takes the wind exactly as they do.
                m.Tone = new Vector4(-1f, 1f, 0f, i);
                m.Ball("sn-poppy", top + Vector3.up * 0.006f, new Vector3(0.008f, 0.007f, 0.008f), i, 0f, false, 3, 6);
            }
            m.Tone = Vector4.zero;
        }

        /// An almond tree in flower by the asylum's wall, as in the Almond Blossom he painted for his newborn
        /// nephew: dark limbs that fork and fork again, and all along the outer ones short spurs crowded with
        /// five-petaled blossom, white touched with pink, and buds not yet open.
        void Almond(ArtMesh m, ArtScene s)
        {
            var random = new System.Random(1902);
            float R(float from, float to) => Mathf.Lerp(from, to, (float)random.NextDouble());
            var at = s.At("almond-tree");
            var foot = new Vector3(at.x, Ground(at.x, at.z), at.z);
            var seed = 4000;
            m.Tone = Vector4.zero;
            void Blossom(Vector3 p)
            {
                m.Zone("soft trees");
                float size = R(0.026f, 0.04f), turn = R(0f, 1.25f), tone = R(-0.3f, 0.25f), cup = R(0.2f, 0.85f);
                for (var k = 0; k < 5; k++) Petal(m, "sn-blossom", p, turn + k * 1.2566f, size, size * 1.1f, cup, 0.25f, tone, 0.3f, 2);
                // The heart of it, pink.
                m.Tone = new Vector4(0.2f, 0.15f, 0f, seed++);
                Vector3 one = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn)) * 0.006f, two = new Vector3(-one.z, 0f, one.x);
                m.Quad("sn-poppy", p - one - two + Vector3.up * 0.004f, p - one + two + Vector3.up * 0.004f, p + one + two + Vector3.up * 0.004f, p + one - two + Vector3.up * 0.004f, p + Vector3.up);
                m.Tone = Vector4.zero;
            }
            void Bud(Vector3 p)
            {
                m.Zone("soft trees");
                m.Tone = new Vector4(R(-0.1f, 0.3f), 0.3f, 0f, seed);
                m.Ball("sn-blossom", p, new Vector3(0.008f, 0.013f, 0.008f), seed++, 0.2f, false, 4, 6);
                m.Tone = Vector4.zero;
            }
            // A short twig off a branch with two or three flowers crowded at its end.
            void Spur(Vector3 from, Vector3 way)
            {
                var to = from + way * R(0.05f, 0.14f);
                m.Zone("soft trees");
                m.Limb("sn-trunk", from, to, 0.006f, 0.003f, Vector3.zero, 4);
                var flowers = 2 + random.Next(3);
                for (var i = 0; i < flowers; i++)
                {
                    var p = to + new Vector3(R(-0.035f, 0.035f), R(-0.01f, 0.04f), R(-0.035f, 0.035f));
                    if (i == flowers - 1 && random.Next(3) == 0) Bud(p);
                    else Blossom(p);
                }
            }
            void Branch(Vector3 from, Vector3 way, float length, float thick, int forks)
            {
                var to = from + way * length;
                var thin = thick * (forks == 0 ? 0.22f : 0.68f);
                var bow = Vector3.Cross(way, new Vector3(R(-1f, 1f), R(-0.3f, 0.3f), R(-1f, 1f))) * (length * 0.09f);
                // Solid as far as the first forks, so the tree stops a walker and a thrown stone; the twigs do not.
                m.Zone(forks >= 2 ? "land" : "soft trees");
                m.Limb("sn-trunk", from, to, thick, thin, bow, forks >= 2 ? 8 : 5);
                Vector3 On(float v) => Vector3.Lerp(from, to, v) + bow * Mathf.Sin(Mathf.PI * v);
                var spurs = forks == 0 ? 10 : forks == 1 ? 7 : forks == 2 ? 4 : 0;
                for (var i = 0; i < spurs; i++)
                {
                    var v = forks == 0 ? (i + R(0.2f, 1f)) / spurs : R(0.15f, 1f);
                    var off = (new Vector3(R(-1f, 1f), R(-0.1f, 1f), R(-1f, 1f)).normalized + way * 0.4f).normalized;
                    Spur(On(v) + off * (Mathf.Lerp(thick, thin, v) * 0.8f), off);
                }
                if (forks == 0)
                {
                    Blossom(to + way * 0.015f);
                    return;
                }
                var shoots = forks == 3 ? 2 : 2 + random.Next(2);
                for (var i = 0; i < shoots; i++)
                {
                    var bent = (way + new Vector3(R(-0.8f, 0.8f), R(-0.15f, 0.55f), R(-0.8f, 0.8f))).normalized;
                    Branch(to, bent, length * R(0.62f, 0.8f), thin, forks - 1);
                }
            }
            // The trunk leans, as his orchard trees do, and parts low.
            var crown = foot + new Vector3(0.18f, 1.45f, -0.1f);
            m.Zone("land");
            m.Limb("sn-trunk", foot - Vector3.up * 0.3f, crown, 0.2f, 0.15f, new Vector3(-0.07f, 0f, 0.05f), 10);
            for (var limb = 0; limb < 4; limb++)
            {
                var a = limb * 1.571f + R(-0.4f, 0.4f);
                Branch(crown - Vector3.up * 0.06f, new Vector3(Mathf.Cos(a) * 0.75f, 0.66f, Mathf.Sin(a) * 0.75f).normalized, R(1.2f, 1.6f), 0.11f, 3);
            }
            m.Perches.Add(foot + Vector3.up * 4.4f);
            // Petals that have fallen, on the ground under it.
            m.Zone("soft trees");
            for (var i = 0; i < 260; i++)
            {
                float r = 3.4f * Mathf.Sqrt(R(0f, 1f)), a = R(0f, 6.2832f), w = R(0.012f, 0.02f);
                var p = foot + new Vector3(r * Mathf.Cos(a), 0f, r * Mathf.Sin(a));
                p.y = Ground(p.x, p.z) + 0.012f;
                Vector3 one = new Vector3(Mathf.Cos(a * 7f), 0f, Mathf.Sin(a * 7f)) * w, two = new Vector3(-one.z, 0f, one.x) * 0.7f;
                m.Tone = new Vector4(R(-0.2f, 0.3f), 0f, 0f, 0f);
                m.Quad("sn-blossom", p - one - two, p - one + two, p + one + two, p + one - two, p + Vector3.up);
            }
            m.Tone = Vector4.zero;
        }

        // ---- what lies loose ----

        GameObject Made(string name, Vector3 at, System.Action<ArtMesh> shape, Transform under = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(under != null ? under : living, false);
            go.transform.localPosition = at;
            var m = new ArtMesh();
            // Soft: its solid shape is the box it is given below, not its every face.
            m.Zone("soft things");
            shape(m);
            m.Build(go.transform);
            return go;
        }

        /// A lantern to carry and stones to throw. The lantern is the one light the person can move: the
        /// strokes around it turn to his yellows, and the moths come to it.
        void Things(ArtScene s)
        {
            var random = new System.Random(77);
            float R(float from, float to) => Mathf.Lerp(from, to, (float)random.NextDouble());
            loose = new ArtLoose(at =>
            {
                var here = root.InverseTransformPoint(at);
                return root.TransformPoint(new Vector3(here.x, Ground(here.x, here.z), here.z)).y;
            });
            var spot = s.At("lantern");
            var made = Made("Lantern", new Vector3(spot.x, Ground(spot.x, spot.z) + 0.004f, spot.z), m =>
            {
                m.Box("sn-iron", new Vector3(0f, 0.015f, 0f), new Vector3(0.13f, 0.03f, 0.13f));
                m.Box("sn-lantern", new Vector3(0f, 0.12f, 0f), new Vector3(0.1f, 0.18f, 0.1f));
                for (var x = -1; x <= 1; x += 2)
                for (var z = -1; z <= 1; z += 2)
                    m.Bar("sn-iron", new Vector3(x * 0.056f, 0.03f, z * 0.056f), new Vector3(x * 0.056f, 0.215f, z * 0.056f), 0.014f);
                var tip = new Vector3(0f, 0.275f, 0f);
                Vector3[] rim = { new Vector3(-0.07f, 0.21f, -0.07f), new Vector3(0.07f, 0.21f, -0.07f), new Vector3(0.07f, 0.21f, 0.07f), new Vector3(-0.07f, 0.21f, 0.07f) };
                for (var i = 0; i < 4; i++)
                    m.Corner("sn-iron", rim[i], rim[(i + 1) % 4], tip, (rim[i] + rim[(i + 1) % 4]) * 2f + Vector3.up);
                m.Quad("sn-iron", rim[0], rim[1], rim[2], rim[3], new Vector3(0f, -1f, 0f));
                // The ring it is carried by.
                var middle = new Vector3(0f, 0.305f, 0f);
                for (var k = 0; k < 14; k++)
                {
                    float a = k * 0.4488f, b = a + 0.4488f;
                    m.Bar("sn-iron", middle + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.034f, middle + new Vector3(Mathf.Cos(b), Mathf.Sin(b), 0f) * 0.034f, 0.007f);
                }
            });
            lantern = loose.Add("lantern", made, 0.9f, new Vector3(0.14f, 0.29f, 0.14f), new Vector3(0f, 0.145f, 0f), true, new Vector3(0f, 0.33f, 0f));

            var stones = new[] { new Vector2(-0.55f, 0.85f), new Vector2(0.35f, -0.95f), new Vector2(-0.9f, -0.4f), new Vector2(6.2f, 0.1f), new Vector2(12.4f, -1.9f), new Vector2(18.6f, -1.5f), new Vector2(11f, 4.5f) };
            for (var i = 0; i < stones.Length; i++)
            {
                float r = R(0.045f, 0.065f), tone = R(-0.1f, 0.2f);
                var n = i;
                var stone = Made("Stone", new Vector3(stones[i].x, Ground(stones[i].x, stones[i].y) + r * 0.62f, stones[i].y), m =>
                {
                    m.Tone = new Vector4(tone, 0f, 0f, 0f);
                    m.Ball("sn-pebble", Vector3.zero, new Vector3(r, r * 0.62f, r * 0.85f), 40 + n, 0.3f, false, 7, 11, new Vector2(r * 6f, r * 2f));
                });
                loose.Add("stone-" + i, stone, 0.35f, new Vector3(r * 1.6f, r * 1.0f, r * 1.4f), Vector3.zero);
            }
            // A thrown thing that strikes the ground sends up every crow that hears it, and the cat goes after it.
            loose.Knocked = (thing, at, hard) => life?.Startle(root.InverseTransformPoint(at), 3f + hard * 1.2f);
            loose.Dropped = (thing, hand) => { if (thing.thrown) toy = thing; };
            loose.Taken = (thing, hand) => feel?.Invoke(hand, 0.45f, 0.05f);
        }

        /// An easel with the picture on it, beside where the person starts: the way back to the gallery is at its foot.
        void Easel(ArtMesh m, ArtScene s)
        {
            var at = s.At("painting");
            var foot = new Vector3(at.x, Ground(at.x, at.z), at.z);
            var toward = new Vector3(-foot.x, 0f, -foot.z).normalized;
            var across = new Vector3(-toward.z, 0f, toward.x);
            m.Zone("land");
            m.Tone = Vector4.zero;
            float w = 0.92f, h = 0.74f;
            var middle = foot + Vector3.up * at.y;
            m.Bar("sn-trunk", foot - across * 0.45f - toward * 0.1f, middle - across * 0.3f + Vector3.up * 0.7f, 0.045f);
            m.Bar("sn-trunk", foot + across * 0.45f - toward * 0.1f, middle + across * 0.3f + Vector3.up * 0.7f, 0.045f);
            m.Bar("sn-trunk", foot - toward * 0.75f, middle + Vector3.up * 0.7f - toward * 0.05f, 0.045f);
            m.Bar("sn-trunk", middle - across * 0.55f - Vector3.up * (h * 0.5f + 0.03f), middle + across * 0.55f - Vector3.up * (h * 0.5f + 0.03f), 0.05f);
            Vector3 a = middle - across * (w * 0.5f) - Vector3.up * (h * 0.5f), b = middle - across * (w * 0.5f) + Vector3.up * (h * 0.5f);
            Vector3 c = middle + across * (w * 0.5f) + Vector3.up * (h * 0.5f), d = middle + across * (w * 0.5f) - Vector3.up * (h * 0.5f);
            m.Picture("picture-starry-night", a + toward * 0.03f, b + toward * 0.03f, c + toward * 0.03f, d + toward * 0.03f, middle + toward);
            m.Quad("sn-trunk", a, b, c, d, middle - toward);
        }
    }
}
