using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Art
{
    /// What lives in The Starry Night. None of it is on that canvas. The crows are from Wheatfield with Crows,
    /// the moths from the great moth he painted in the asylum's garden, the black cat from Daubigny's Garden;
    /// the cards say so. Each is built of the same paint as the land and each minds the person: crows rise
    /// from the wheat when someone comes near, moths gather at whatever is lit, and the cat keeps company.
    /// Everything here is in the place's own frame.
    sealed class StarryLife
    {
        const int Wheeling = 4, Moths = 9, AtLantern = 3;
        const float CrowPace = 7.5f, Shy = 4.5f, Leg = 0.2f;

        sealed class Crow
        {
            public Transform at, left, right;
            public int state;                 // 0 on a perch, 1 in the air, 2 coming down
            public bool wheels;               // one of those that never land
            public Vector3 where, speed, perch, around;
            public float until, flap, spread, high, wide, turn, way, yaw, work = 1f, bank, seed;
        }

        sealed class Moth
        {
            public Transform at, left, right;
            public Vector3 where;
            public float a, b, flap, seed;
        }

        /// What the world tells its creatures each frame.
        public struct Around
        {
            public Vector3 feet, eyes, ahead;       // the person: on the ground, at the head, and the way they face (flat)
            public float walking;                   // meters a second
            public Vector3 lantern, lamp;           // the carried light, and the nearest lit window
            public bool anyLamp;
            public Vector3 leftHand, rightHand;
            public bool leftThere, rightThere;
            public Vector3 gaze;                    // the way the eyes look, or the head when the eyes are not known
            public float dt;
            public bool called;                     // an open hand held low toward the cat
        }

        readonly StarryNight world;
        readonly Transform holder;
        readonly System.Random random = new System.Random(1890);
        readonly List<Crow> crows = new List<Crow>();
        readonly List<Moth> moths = new List<Moth>();
        float clock;

        Transform cat, spine, head, eyes;
        float catSeen, catBlink, catNextBlink = 4f;
        bool catSlow;
        readonly Transform[] tail = new Transform[5], legs = new Transform[4], paws = new Transform[4];
        Vector3 catAt, catToy, catSpot;
        bool catChose;
        ArtTouch.Soft catBack, catCrown;
        float catPet, catLean, catLong;
        float catYaw, catPace, catSit = 1f, catStill = 9f, catGait, catStuck, catGreet, catPlays = -1f;

        float R(float from, float to) => Mathf.Lerp(from, to, (float)random.NextDouble());

        public int CrowsInAir
        {
            get
            {
                var n = 0;
                foreach (var c in crows)
                    if (c.state != 0) n++;
                return n;
            }
        }

        public int CrowCount => crows.Count;
        /// How many times a crow has gone up. Counting those in the air would miss one that rises as another lands.
        public int Rises { get; private set; }
        /// Told when a crow goes up, and where from, so that it can be heard.
        public System.Action<Vector3> Rose;

        public bool Sits(float high, out Vector3 at)
        {
            at = default;
            foreach (var c in crows)
            {
                if (c.state != 0 || c.where.y - world.Ground(c.where.x, c.where.z) > high) continue;
                at = c.where;
                return true;
            }
            return false;
        }

        /// Where one of the crows in the air is. The same number gives the same crow while none lands or rises.
        public bool Aloft(int which, out Vector3 at)
        {
            at = default;
            var many = CrowsInAir;
            if (many == 0) return false;
            which %= many;
            foreach (var c in crows)
            {
                if (c.state == 0 || which-- > 0) continue;
                at = c.where;
                return true;
            }
            return false;
        }

        /// How many are down within so many meters of a spot.
        public int Down(Vector3 at, float within)
        {
            var n = 0;
            foreach (var c in crows)
                if (c.state == 0 && (c.where - at).sqrMagnitude < within * within) n++;
            return n;
        }
        public Vector3 Cat => catAt;
        public float CatSits => catSit;

        public StarryLife(StarryNight world, Transform root)
        {
            this.world = world;
            holder = new GameObject("Life").transform;
            holder.SetParent(root, false);
        }

        /// The creatures, one at each step.
        public IEnumerable<string> Come(IList<Vector3> hidden, Vector3 catStart, float catFaces)
        {
            // In the wheat beside the path, where nobody sees them until they go up.
            foreach (var spot in hidden)
            {
                var c = MakeCrow(crows.Count);
                c.where = c.perch = spot;
                c.yaw = R(0f, 360f);
                yield return "crow";
            }
            for (var i = 0; i < Wheeling; i++)
            {
                var c = MakeCrow(crows.Count);
                c.wheels = true;
                c.state = 1;
                c.spread = 1f;
                c.around = new Vector3(R(10f, 60f), 0f, R(-40f, 40f));
                c.high = R(20f, 36f);
                c.wide = R(26f, 52f);
                c.way = i % 2 == 0 ? 1f : -1f;
                c.turn = R(0f, 6.28f);
                c.where = c.around + new Vector3(Mathf.Cos(c.turn) * c.wide, world.Ground(c.around.x, c.around.z) + c.high, Mathf.Sin(c.turn) * c.wide);
                c.speed = new Vector3(-Mathf.Sin(c.turn), 0f, Mathf.Cos(c.turn)) * (c.way * CrowPace);
                yield return "crow";
            }
            for (var i = 0; i < Moths; i++)
            {
                MakeMoth(i);
                yield return "moth";
            }
            MakeCat();
            catBack = world.Softs.Add("cat-back", spine, new Vector3(0f, 0.01f, 0.02f), new Vector3(0f, 0.02f, 0.27f), 0.06f);
            catCrown = world.Softs.Add("cat-head", head, new Vector3(0f, 0.01f, -0.02f), new Vector3(0f, 0.015f, 0.05f), 0.05f);
            yield return "cat";
            foreach (var one in Shapes()) yield return one;
            catAt = catStart;
            catYaw = catFaces;
            foreach (var c in crows)
            {
                Show(c);
                Wings(c);
            }
            Pose(catAt + Vector3.up, 1f);
        }

        // ---- building ----

        static Transform Part(Transform parent, string name, System.Action<ArtMesh> shape)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var m = new ArtMesh();
            // Soft: nothing alive is a wall, and a walker's way is never barred by a bird.
            m.Zone("soft life");
            shape(m);
            m.Build(go.transform);
            return go.transform;
        }

        /// The same, worked out while other things go on: a skin with its fur takes too long for one frame.
        void Later(Transform parent, string name, System.Action<ArtMesh> shape) => later.Add((System.Threading.Tasks.Task.Run(() =>
        {
            var m = new ArtMesh();
            m.Zone("soft life");
            shape(m);
            m.Prepare();
            return m;
        }), Pivot(parent, name, Vector3.zero)));

        readonly List<(System.Threading.Tasks.Task<ArtMesh> shape, Transform to)> later = new List<(System.Threading.Tasks.Task<ArtMesh>, Transform)>();

        IEnumerable<string> Shapes()
        {
            foreach (var (shape, to) in later)
            {
                while (!shape.IsCompleted) yield return "";
                foreach (var part in shape.GetAwaiter().GetResult().Raise(to)) yield return part.name;
            }
            later.Clear();
        }

        static Transform Pivot(Transform parent, string name, Vector3 at)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = at;
            return t;
        }

        /// A crow faces along z. On his canvas a crow is two black strokes; near to, these have a body to them.
        Crow MakeCrow(int seed)
        {
            var c = new Crow { seed = seed * 1.7f };
            c.at = new GameObject("Crow").transform;
            c.at.SetParent(holder, false);
            Later(c.at, "Body", m =>
            {
                // One sleek shape from the root of the tail to the bill, and its feathers over it, each edge catching a little of the sky.
                string Black(Vector3 p) => "sn-crow";
                new ArtHide()
                    .Ball(V(0f, -0.002f, -0.005f), V(0.057f, 0.054f, 0.105f), 0.04f)
                    .Limb(V(0f, 0f, -0.075f), V(0f, 0.004f, -0.155f), 0.038f, 0.014f, 0.04f)
                    .Limb(V(0f, 0.006f, 0.075f), V(0f, 0.032f, 0.165f), 0.047f, 0.034f, 0.04f)
                    .Ball(V(0f, 0.041f, 0.186f), V(0.034f, 0.033f, 0.036f), 0.02f)
                    .Skin(m, 0.0125f, Black).Fur(m, 520, 0.040f, 0.012f, seed + 1, Black, p => V(p.x * 2f, -0.12f, -1f), null, 0.08f);
                // The bill, heavy, and a little hooked.
                m.Limb("sn-crow", V(0f, 0.042f, 0.212f), V(0f, 0.029f, 0.288f), 0.0150f, 0.0020f, V(0f, 0.006f, 0f), 8);
                m.Limb("sn-crow", V(0f, 0.031f, 0.208f), V(0f, 0.027f, 0.276f), 0.0100f, 0.0016f, Vector3.zero, 7);
                // The tail, a fan of three.
                for (var k = -1; k <= 1; k++)
                    m.Quad("sn-crow", new Vector3(k * 0.016f - 0.016f, 0.008f, -0.12f), new Vector3(k * 0.016f + 0.016f, 0.008f, -0.12f),
                        new Vector3(k * 0.04f + 0.024f, 0.002f - 0.004f * Mathf.Abs(k), -0.31f + 0.02f * Mathf.Abs(k)), new Vector3(k * 0.04f - 0.024f, 0.002f - 0.004f * Mathf.Abs(k), -0.31f + 0.02f * Mathf.Abs(k)), new Vector3(0f, 1f, -0.2f));
                for (var side = -1; side <= 1; side += 2)
                {
                    m.Limb("sn-crow", new Vector3(side * 0.022f, -0.035f, 0.01f), new Vector3(side * 0.022f, -0.112f, 0.03f), 0.007f, 0.004f, Vector3.zero, 5);
                    // Three toes forward and one back.
                    for (var toe = -1; toe <= 2; toe++)
                    {
                        var way = toe == 2 ? new Vector3(0f, 0f, -0.03f) : new Vector3(toe * 0.016f, 0f, 0.036f);
                        m.Limb("sn-crow", new Vector3(side * 0.022f, -0.112f, 0.03f), new Vector3(side * 0.022f, -0.117f, 0.03f) + way, 0.004f, 0.002f, Vector3.zero, 4);
                    }
                    // An eye that catches the light.
                    m.Ball("sn-eye", new Vector3(side * 0.03f, 0.05f, 0.198f), new Vector3(0.004f, 0.005f, 0.005f), 0, 0f, false, 3, 6);
                }
            });
            Transform Wing(float side)
            {
                var pivot = Pivot(c.at, side > 0f ? "Right wing" : "Left wing", new Vector3(side * 0.045f, 0.03f, 0.04f));
                Part(pivot, "Feathers", m => m.Grid("sn-crow", 4, 2,
                    (u, v) =>
                    {
                        // The leading edge sweeps back toward the tip and the wing narrows to it, a little arched.
                        var lead = 0.075f - 0.11f * u * u;
                        var chord = Mathf.Lerp(0.17f, 0.07f, u) * (1f - 0.25f * u * u);
                        return new Vector3(side * 0.44f * u, -0.03f * u * u + 0.012f * Mathf.Sin(v * Mathf.PI), lead - chord * v);
                    },
                    (u, v) => new Vector2(u * 0.44f, v * 0.17f), p => Vector3.up));
                return pivot;
            }
            c.left = Wing(-1f);
            c.right = Wing(1f);
            crows.Add(c);
            return c;
        }

        /// The great peacock moth: a furred body, feathered feelers, and on each side a fore and a hind wing,
        /// brown at the root and pale at the edge, each with one ringed eye. It faces along z.
        void MakeMoth(int i)
        {
            var moth = new Moth { seed = i * 2.3f, a = i * 1.9f, b = i * 0.7f };
            moth.at = new GameObject("Moth").transform;
            moth.at.SetParent(holder, false);
            Part(moth.at, "Body", m =>
            {
                m.Tone = new Vector4(-0.25f, 0f, 0f, i);
                m.Ball("sn-moth", new Vector3(0f, 0f, -0.006f), new Vector3(0.011f, 0.011f, 0.034f), i, 0.12f, false, 5, 7);
                m.Ball("sn-moth", new Vector3(0f, 0.002f, 0.03f), new Vector3(0.008f, 0.008f, 0.009f), i + 1, 0f, false, 4, 6);
                for (var side = -1; side <= 1; side += 2)
                    m.Quad("sn-moth", new Vector3(side * 0.003f, 0.006f, 0.034f), new Vector3(side * 0.008f, 0.006f, 0.036f),
                        new Vector3(side * 0.022f, 0.014f, 0.058f), new Vector3(side * 0.014f, 0.014f, 0.06f), new Vector3(0f, 1f, 0f));
            });
            Transform Wing(float side)
            {
                var pivot = Pivot(moth.at, "Wing", Vector3.zero);
                Part(pivot, "Wing", m =>
                {
                    // Out along the wing (u) and from its front edge to its back (v). Broadest two fifths of the way out.
                    void Leaf(float reach, float front, float sweep, float half, float y)
                    {
                        m.Grid("sn-moth", 5, 3,
                            (u, v) => new Vector3(side * (0.006f + reach * u), y, front + sweep * u + half * Mathf.Sin(Mathf.PI * (0.18f + 0.74f * u)) * (1f - 2f * v)),
                            (u, v) => new Vector2(u * reach, v * half * 2f), p => Vector3.up,
                            (u, v) => new Vector4(-0.35f + 1.0f * u * u, 0f, 0f, i));
                    }
                    void Eye(Vector3 at)
                    {
                        // Seen from above and from below: a pale ring, a dark eye in it.
                        for (var face = -1; face <= 1; face += 2)
                        {
                            void Disc(string look, float radius, float lift) => m.Grid(look, 8, 1,
                                (u, v) => at + new Vector3(Mathf.Cos(u * 6.2832f) * radius * v, face * lift, Mathf.Sin(u * 6.2832f) * radius * v),
                                (u, v) => new Vector2(u * 0.02f, v * 0.01f), p => Vector3.up * face);
                            m.Tone = new Vector4(0.5f, 0f, 0f, i);
                            Disc("sn-moth", 0.0095f, 0.0008f);
                            m.Tone = Vector4.zero;
                            Disc("sn-crow", 0.006f, 0.0014f);
                        }
                    }
                    Leaf(0.08f, 0.016f, 0.014f, 0.027f, 0.001f);
                    Leaf(0.056f, -0.026f, -0.012f, 0.025f, 0f);
                    Eye(new Vector3(side * 0.05f, 0.001f, 0.024f));
                    Eye(new Vector3(side * 0.036f, 0f, -0.033f));
                });
                return pivot;
            }
            moth.left = Wing(-1f);
            moth.right = Wing(1f);
            moths.Add(moth);
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Vector2 W(float wide, float tall) => new Vector2(wide, tall);

        /// The cat faces along z, with its feet on the ground at its own origin. Each part that moves is one
        /// smooth shape, and each joint is buried in its neighbor so no pose opens a gap.
        void MakeCat()
        {
            cat = new GameObject("Cat").transform;
            cat.SetParent(holder, false);
            spine = Pivot(cat, "Spine", new Vector3(0f, 0.24f, -0.16f));
            string Black(Vector3 p) => "sn-cat";
            Later(spine, "Body", m => new ArtHide()
                // From the rump forward: haunches, a waist, a deep chest, shoulders, and the neck rising to the head.
                .Ball(V(0f, -0.006f, 0.005f), V(0.056f, 0.064f, 0.062f), 0.04f)
                .Limb(V(0f, -0.004f, 0.020f), V(0f, -0.004f, 0.200f), 0.056f, 0.053f, 0.04f, 0.94f)
                .Ball(V(0f, -0.010f, 0.245f), V(0.052f, 0.066f, 0.080f), 0.04f)
                .Balls(V(0.036f, -0.012f, 0.290f), V(0.020f, 0.048f, 0.036f), 0.025f)
                .Limb(V(0f, 0.010f, 0.300f), V(0f, 0.075f, 0.385f), 0.050f, 0.037f, 0.04f)
                .Skin(m, 0.0115f, Black).Fur(m, 1300, 0.032f, 0.0070f, 40, Black, p => V(p.x * 2f, -0.30f, -1f), null, 0.10f));
            head = Pivot(spine, "Head", new Vector3(0f, 0.075f, 0.375f));
            Later(head, "Skull", m =>
            {
                new ArtHide()
                    .Ball(V(0f, 0.020f, 0.036f), V(0.047f, 0.042f, 0.048f), 0.02f)
                    .Balls(V(0.025f, 0.003f, 0.058f), V(0.024f, 0.021f, 0.027f), 0.016f)
                    .Limb(V(0f, 0.022f, 0.070f), V(0f, 0.009f, 0.098f), 0.013f, 0.0085f, 0.014f)
                    .Balls(V(0.0085f, -0.002f, 0.092f), V(0.0115f, 0.0095f, 0.0115f), 0.006f)
                    .Ball(V(0f, -0.013f, 0.082f), V(0.0125f, 0.0080f, 0.0125f), 0.008f)
                    .Balls(V(0.022f, 0.041f, 0.076f), V(0.013f, 0.006f, 0.010f), 0.010f)
                    .Skin(m, 0.0068f, Black).Fur(m, 800, 0.0150f, 0.0040f, 41, Black, p => V(p.x * 14f, 0.3f - 3f * Mathf.Max(0f, 0.01f - p.y) * 10f, -1f), null, 0.10f);
                m.Ball("sn-cat", new Vector3(0f, 0.008f, 0.1055f), new Vector3(0.0055f, 0.004f, 0.004f), 8, 0f, false, 3, 6, new Vector2(0.03f, 0.01f));
                for (var side = -1; side <= 1; side += 2)
                {
                    // An ear: a leaf that stands up and out, cupped to the front.
                    new ArtHide()
                        .Limb(V(side * 0.029f, 0.040f, 0.026f), V(side * 0.043f, 0.108f, 0.027f), 0.0215f, 0.0022f, 0.006f, 1.05f)
                        .Cut(V(side * 0.036f, 0.066f, 0.048f), V(0.0135f, 0.030f, 0.0190f), 0.004f)
                        .Cut(V(side * 0.036f, 0.080f, -0.004f), V(0.050f, 0.050f, 0.0200f), 0.006f)
                        .Skin(m, 0.0052f, Black).Fur(m, 90, 0.014f, 0.0034f, 43 + side, Black, p => V(side * 0.3f, 1f, 0f), null, 0.05f);
                    // Whiskers, pale against the dark.
                    m.Tone = new Vector4(0.4f, 0f, 0f, 0f);
                    for (var k = -1; k <= 1; k++)
                    {
                        Vector3 root = V(side * 0.015f, -0.001f + k * 0.004f, 0.099f), end = V(side * 0.078f, 0.004f + k * 0.016f, 0.082f), thick = V(0f, 0.0007f, 0f);
                        m.Quad("sn-blossom", root - thick, root + thick, end + thick * 0.4f, end - thick * 0.4f, root + Vector3.forward);
                    }
                    m.Tone = Vector4.zero;
                }
            });
            // Eyes that give back whatever light there is, the pupils wide and round as they are at night. They
            // hang on their own middle, so a blink closes them to a line.
            eyes = Pivot(head, "Eyes", new Vector3(0f, 0.03f, 0.083f));
            Part(eyes, "Both", m =>
            {
                for (var side = -1; side <= 1; side += 2)
                {
                    m.Ball("sn-eye", new Vector3(side * 0.022f, 0f, 0f), new Vector3(0.0088f, 0.0092f, 0.006f), 0, 0f, false, 5, 10);
                    m.Ball("sn-cat", new Vector3(side * 0.0222f, 0f, 0.0038f), new Vector3(0.006f, 0.0066f, 0.003f), 0, 0f, false, 4, 10, new Vector2(0.03f, 0.01f));
                }
            });
            for (var i = 0; i < 4; i++)
            {
                var side = i % 2 == 0 ? -1f : 1f;
                var hind = i >= 2;
                var n = i;
                legs[i] = !hind ? Pivot(spine, "Foreleg", new Vector3(side * 0.04f, -0.035f, 0.3f)) : Pivot(cat, "Hind leg", new Vector3(side * 0.045f, Leg, -0.13f));
                Later(legs[i], "Limb", m =>
                {
                    // The thigh: a muscle when it stands, the round of the haunch when it sits.
                    var leg = new ArtHide();
                    if (hind) leg.Ball(V(side * 0.004f, -0.028f, 0.004f), V(0.032f, 0.062f, 0.050f), 0.02f);
                    // The shoulder, which also closes the top of the leg where it leaves the chest.
                    else leg.Ball(V(-side * 0.006f, 0.012f, 0f), V(0.024f, 0.046f, 0.034f), 0.02f);
                    var knee = V(0f, -Leg * 0.5f, hind ? -0.014f : 0.004f);
                    leg.Limb(V(0f, 0.012f, 0f), knee, hind ? 0.026f : 0.022f, 0.0170f, 0.02f).Limb(knee, V(0f, -Leg + 0.014f, hind ? -0.004f : 0.004f), 0.0170f, 0.0135f, 0.012f)
                        .Skin(m, 0.0085f, Black).Fur(m, 300, 0.020f, 0.0048f, 50 + n, Black, p => V(p.x, -1f, -0.3f), null, 0.09f);
                    m.Ball("sn-cat", new Vector3(0f, -Leg + 0.014f, 0f), Vector3.one * 0.0145f, 24 + n, 0f, false, 4, 8, new Vector2(0.08f, 0.04f));
                });
                // A paw keeps flat to the ground however the leg above it is turned.
                paws[i] = Pivot(legs[i], "Paw", new Vector3(0f, -Leg + 0.013f, 0f));
                Part(paws[i], "Toes", m => m.Ball("sn-cat", new Vector3(0f, 0f, 0.016f), new Vector3(0.019f, 0.013f, 0.027f), 20 + n, 0f, false, 5, 8, new Vector2(0.1f, 0.05f)));
            }
            var parent = spine;
            for (var i = 0; i < tail.Length; i++)
            {
                tail[i] = Pivot(parent, "Tail", i == 0 ? new Vector3(0f, 0.035f, -0.06f) : new Vector3(0f, 0f, -0.074f));
                float thick = Mathf.Lerp(0.017f, 0.01f, i / (float)tail.Length), thin = Mathf.Lerp(0.017f, 0.01f, (i + 1f) / tail.Length);
                var last = i == tail.Length - 1;
                var n = i;
                Part(tail[i], "Fur", m =>
                {
                    m.Ball("sn-cat", Vector3.zero, Vector3.one * thick, 30 + n, 0f, false, 4, 8, new Vector2(0.1f, 0.05f));
                    m.Limb("sn-cat", Vector3.zero, new Vector3(0f, 0f, -0.078f), thick, thin, Vector3.zero, 8);
                    if (last) m.Ball("sn-cat", new Vector3(0f, 0f, -0.078f), Vector3.one * thin, 40, 0f, false, 4, 8, new Vector2(0.06f, 0.03f));
                });
                parent = tail[i];
            }
        }

        // ---- every frame ----

        public void Tick(Around now)
        {
            var dt = Mathf.Min(now.dt, 0.1f);
            clock += dt;
            foreach (var c in crows)
            {
                Fly(c, now.feet, dt);
                Show(c);
                Wings(c);
            }
            for (var i = 0; i < moths.Count; i++)
            {
                var atLantern = i < AtLantern || !now.anyLamp;
                Flutter(moths[i], atLantern ? now.lantern : now.lamp, now.eyes, dt);
            }
            Company(now, dt);
        }

        /// Something struck the ground here: every crow near enough to hear it goes up.
        public void Startle(Vector3 at, float reach)
        {
            foreach (var c in crows)
                if (c.state == 0 && (c.where - at).sqrMagnitude < reach * reach) Rise(c, at);
        }

        /// Something was thrown: the cat goes after it.
        public void Toy(Vector3 at)
        {
            catToy = at;
            catPlays = clock + 9f;
        }

        public bool Where(string element, Vector3 feet, out Vector3 at)
        {
            at = default;
            if (element == "cat")
            {
                at = catAt + Vector3.up * 0.32f;
                return true;
            }
            if (element == "moths")
            {
                at = moths[0].where;
                return true;
            }
            if (element != "crows") return false;
            // The nearest one that can be seen: one that sits where the wheat does not hide it, else one in the air.
            var best = float.MaxValue;
            foreach (var c in crows)
            {
                var far = (c.where - feet).sqrMagnitude * (c.state == 0 ? 4f : 1f);
                if (far >= best) continue;
                best = far;
                at = c.where;
            }
            return true;
        }

        // ---- crows ----

        void Fly(Crow c, Vector3 feet, float dt)
        {
            if (c.state == 0)
            {
                c.spread = Mathf.MoveTowards(c.spread, 0f, dt * 3f);
                var to = feet - c.where;
                if (new Vector2(to.x, to.z).sqrMagnitude < Shy * Shy && Mathf.Abs(to.y) < 6f)
                {
                    Rise(c, feet);
                    return;
                }
                // It watches whoever is about, and turns now and then as a bird does: all at once.
                var want = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg + 40f * Mathf.Sin(clock * 0.31f + c.seed);
                if (Mathf.Sin(clock * 0.7f + c.seed * 3f) > 0.6f) c.yaw = Mathf.MoveTowardsAngle(c.yaw, want, dt * 220f);
                return;
            }
            if (c.state == 1)
            {
                c.spread = Mathf.MoveTowards(c.spread, 1f, dt * 5f);
                c.turn += c.way * CrowPace / c.wide * dt;
                var target = c.around + new Vector3(Mathf.Cos(c.turn) * c.wide, 0f, Mathf.Sin(c.turn) * c.wide);
                target.y = world.Ground(c.around.x, c.around.z) + c.high + 2.5f * Mathf.Sin(c.turn * 1.7f + c.seed);
                Steer(c, target, CrowPace, 1.7f, dt);
                if (c.wheels || clock < c.until) return;
                c.perch = Perch(c, feet);
                c.state = 2;
                return;
            }
            var gap = c.perch - c.where;
            var far = gap.magnitude;
            if (far < 0.35f)
            {
                c.state = 0;
                c.where = c.perch;
                c.yaw = Mathf.Atan2(c.speed.x, c.speed.z) * Mathf.Rad2Deg;
                c.speed = Vector3.zero;
                c.bank = 0f;
                return;
            }
            // It aims above the perch until it is near, so it comes down onto it and not through what it stands on.
            Steer(c, c.perch + Vector3.up * Mathf.Min(far * 0.35f, 6f), Mathf.Clamp(far * 1.1f, 1.6f, CrowPace), 3.2f, dt);
        }

        void Rise(Crow c, Vector3 from)
        {
            var away = c.where - from;
            away.y = 0f;
            away = away.sqrMagnitude > 0.01f ? away.normalized : Vector3.right;
            c.state = 1;
            Rises++;
            Rose?.Invoke(c.where);
            c.speed = away * 2.5f + Vector3.up * 3.5f;
            c.around = c.where + away * R(18f, 34f) + new Vector3(R(-10f, 10f), 0f, R(-10f, 10f));
            c.high = R(8f, 17f);
            c.wide = R(11f, 22f);
            c.way = random.Next(2) == 0 ? -1f : 1f;
            c.turn = Mathf.Atan2(c.where.z - c.around.z, c.where.x - c.around.x);
            c.until = clock + R(8f, 18f);
            c.work = 1f;
        }

        void Steer(Crow c, Vector3 target, float pace, float agility, float dt)
        {
            if (dt <= 0f) return;
            var before = new Vector3(c.speed.x, 0f, c.speed.z);
            c.speed = Vector3.RotateTowards(c.speed, (target - c.where).normalized * pace, agility * dt, 9f * dt);
            c.where += c.speed * dt;
            var low = world.Ground(c.where.x, c.where.z) + 0.3f;
            if (c.where.y < low)
            {
                c.where.y = low;
                c.speed.y = Mathf.Max(c.speed.y, 0.5f);
            }
            // It leans into a turn.
            var swing = Vector3.SignedAngle(before, new Vector3(c.speed.x, 0f, c.speed.z), Vector3.up) / dt;
            c.bank = Mathf.Lerp(c.bank, Mathf.Clamp(swing * 0.5f, -50f, 50f), 1f - Mathf.Exp(-4f * dt));
            // Wingbeats: deep and quick when it climbs or slows to land, nearly none on a glide.
            var work = c.state == 2 ? 1f : Mathf.Clamp01(0.5f + c.speed.y * 0.35f + 0.5f * Mathf.Sin(clock * 0.45f + c.seed * 2f));
            c.work = Mathf.MoveTowards(c.work, work, dt * 1.5f);
            c.flap += dt * 2f * Mathf.PI * Mathf.Lerp(2.6f, 3.8f, c.work);
        }

        void Show(Crow c)
        {
            if (c.state == 0)
            {
                c.at.localPosition = c.where + Vector3.up * 0.11f;
                c.at.localRotation = Quaternion.Euler(-22f + 5f * Mathf.Sin(clock * 2.1f + c.seed), c.yaw, 0f);
                return;
            }
            c.at.localPosition = c.where;
            if (c.speed.sqrMagnitude > 1e-4f) c.at.localRotation = Quaternion.LookRotation(c.speed.normalized, Vector3.up) * Quaternion.Euler(0f, 0f, -c.bank);
        }

        static void Wings(Crow c)
        {
            var beat = Mathf.Sin(c.flap);
            var lift = Mathf.Lerp(9f + 3f * beat, 8f + 44f * beat, c.work);
            c.right.localRotation = Quaternion.Slerp(Quaternion.Euler(-6f, 76f, -14f), Quaternion.Euler(0f, 0f, lift), c.spread);
            c.left.localRotation = Quaternion.Slerp(Quaternion.Euler(-6f, -76f, 14f), Quaternion.Euler(0f, 0f, -lift), c.spread);
        }

        /// Somewhere to come down: a roof, a wall or a tree not too near the person and not taken, else the field.
        Vector3 Perch(Crow me, Vector3 feet)
        {
            var found = new List<Vector3>();
            foreach (var p in world.Perches)
            {
                var far = (p - feet).magnitude;
                if (far < 12f || far > 75f) continue;
                var taken = false;
                foreach (var c in crows)
                    if (c != me && c.state != 1 && (c.perch - p).sqrMagnitude < 0.5f) taken = true;
                if (!taken) found.Add(p);
            }
            if (found.Count > 0) return found[random.Next(found.Count)];
            var a = R(0f, 6.28f);
            var spot = feet + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * R(14f, 28f);
            spot.y = world.Ground(spot.x, spot.z);
            return spot;
        }

        // ---- moths ----

        void Flutter(Moth m, Vector3 light, Vector3 eyes, float dt)
        {
            // Around the light in a ring that breathes, turning back on itself now and then.
            m.a += dt * (2.4f + 1.8f * Mathf.Sin(clock * 0.9f + m.seed)) * (Mathf.Sin(clock * 0.23f + m.seed * 5f) > -0.3f ? 1f : -1f);
            m.b += dt * 3.1f;
            var wide = 0.32f + 0.2f * Mathf.Sin(clock * 0.6f + m.seed * 2f);
            var want = light + new Vector3(Mathf.Cos(m.a) * wide, 0.05f + 0.16f * Mathf.Sin(m.b + m.seed), Mathf.Sin(m.a) * wide);
            want = Clear(want, eyes);
            var before = m.where;
            // A light that is carried off is followed at a moth's own speed; one that jumps a street away is simply found.
            m.where = (want - m.where).sqrMagnitude > 900f || dt <= 0f ? want : Vector3.MoveTowards(m.where, want, dt * 4f);
            m.where = Clear(m.where, eyes);
            var went = m.where - before;
            m.at.localPosition = m.where;
            if (went.sqrMagnitude > 1e-8f && dt > 0f)
                m.at.localRotation = Quaternion.Slerp(m.at.localRotation, Quaternion.LookRotation(new Vector3(went.x, went.y * 0.3f, went.z).normalized, Vector3.up), 1f - Mathf.Exp(-12f * dt));
            m.flap += dt * 2f * Mathf.PI * 11f;
            var lift = 15f + 60f * Mathf.Abs(Mathf.Sin(m.flap + m.seed));
            m.right.localRotation = Quaternion.Euler(0f, 0f, lift);
            m.left.localRotation = Quaternion.Euler(0f, 0f, -lift);
        }

        /// Never into someone's face: a wing across the eyes in a headset makes anyone flinch.
        static Vector3 Clear(Vector3 at, Vector3 eyes)
        {
            var off = at - eyes;
            var far = off.magnitude;
            return far > 0.85f || far < 1e-3f ? at : eyes + off / far * 0.85f;
        }

        // ---- the cat ----

        void Set(Vector3 at)
        {
            catAt = new Vector3(at.x, world.Ground(at.x, at.z), at.z);
            catPace = 0f;
            catStuck = 0f;
        }

        void Company(Around now, float dt)
        {
            var gap = now.feet - catAt;
            gap.y = 0f;
            var far = gap.magnitude;
            var right = new Vector3(now.ahead.z, 0f, -now.ahead.x);
            // Left far behind, because the person stepped to another spot: it turns up again from behind them.
            if (far > 30f)
            {
                Set(now.feet - now.ahead * 6f + right * 1.5f);
                gap = now.feet - catAt;
                gap.y = 0f;
                far = gap.magnitude;
            }
            var plays = clock < catPlays;
            Vector3 goal;
            var stroked = catBack.Touched || catCrown.Touched;
            catPet = Mathf.MoveTowards(catPet, Mathf.Max(catBack.Pet, catCrown.Pet), dt * 2.5f);
            catLong = catPet > 0.3f ? catLong + dt : Mathf.Max(0f, catLong - dt);
            // Under a hand it stays where it is. Called, it comes to within reach of it.
            if (stroked) goal = catAt;
            else if (plays) goal = catToy;
            else if (now.called && far > 0.75f && now.walking < 0.4f) goal = now.feet - gap / far * 0.62f;
            else if (now.walking > 0.4f)
            {
                // It trots ahead and to one side, in sight: on open ground when there is some.
                goal = now.feet + now.ahead * 2.6f + right * 0.9f;
                foreach (var other in new[] { goal, now.feet + now.ahead * 2.6f - right * 0.9f, now.feet + now.ahead * 2.8f, now.feet + now.ahead * 1.8f })
                {
                    if (!world.Bare(other.x, other.z)) continue;
                    goal = other;
                    break;
                }
                catChose = false;
            }
            else if (far > 2.8f || !world.Bare(catAt.x, catAt.z))
            {
                // It comes near and stays, where it can be seen: never down in the wheat.
                if (!catChose || (catSpot - now.feet).magnitude > 3.2f) catSpot = Spot(now, gap, far);
                catChose = true;
                goal = catSpot;
            }
            else goal = catAt;
            var to = goal - catAt;
            to.y = 0f;
            var d = to.magnitude;
            if (plays && d < 0.45f) catPlays = Mathf.Min(catPlays, clock + 2.5f);
            var want = d < 0.2f ? 0f : Mathf.Clamp(d * 1.5f, 0.5f, plays || d > 6f ? 3.8f : 1.6f);
            catPace = Mathf.MoveTowards(catPace, want, dt * 6f);
            if (catPace > 0.03f && d > 1e-3f && dt > 0f)
            {
                catYaw = Mathf.MoveTowardsAngle(catYaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, dt * 360f);
                var step = Quaternion.Euler(0f, catYaw, 0f) * Vector3.forward * (catPace * dt);
                var went = holder.InverseTransformVector(ArtWalk.Slide(holder.TransformPoint(catAt), holder.TransformVector(step), 0.1f, 0.06f, 0.3f));
                catStuck = went.magnitude < step.magnitude * 0.3f ? catStuck + dt : 0f;
                catAt += went;
                catGait += went.magnitude * (2f * Mathf.PI / 0.42f);
                catStill = 0f;
            }
            else catStill += dt;
            // A wall it cannot get around: it finds its own way and turns up again.
            if (catStuck > 2.5f && far > 6f) Set(now.feet - now.ahead * 5f - right * 1.5f);
            catAt.y = world.Ground(catAt.x, catAt.z);
            catSit = Mathf.MoveTowards(catSit, catStill > 0.7f ? 1f : 0f, dt * 2.8f);
            if (catSit > 0.9f && far > 0.3f)
            {
                var toward = Mathf.Atan2(gap.x, gap.z) * Mathf.Rad2Deg;
                if (Mathf.Abs(Mathf.DeltaAngle(catYaw, toward)) > 65f) catYaw = Mathf.MoveTowardsAngle(catYaw, toward, dt * 140f);
            }

            // A hand held near its head: it pushes up into it.
            var crown = catAt + Vector3.up * Mathf.Lerp(0.3f, 0.36f, catSit);
            var near = false;
            var look = plays ? catToy : now.eyes;
            if (now.leftThere && (now.leftHand - crown).sqrMagnitude < 0.09f)
            {
                near = true;
                GreetsHand = 0;
                look = now.leftHand;
            }
            if (now.rightThere && (now.rightHand - crown).sqrMagnitude < 0.09f)
            {
                near = true;
                GreetsHand = 1;
                look = now.rightHand;
            }
            if (stroked)
            {
                near = true;
                var soft = catCrown.Touched ? catCrown : catBack;
                GreetsHand = soft.Hand;
                // Its face goes up and forward under a palm on its back, and into one on its head.
                look = holder.InverseTransformPoint(soft.At);
                if (soft == catBack) look = catAt + Quaternion.Euler(0f, catYaw, 0f) * new Vector3(0.1f, 0.62f, 0.8f);
            }
            var beside = stroked ? Mathf.Clamp(cat.InverseTransformPoint((catCrown.Touched ? catCrown : catBack).At).x * 14f, -1f, 1f) : 0f;
            catLean = Mathf.Lerp(catLean, beside * catPet, 1f - Mathf.Exp(-dt * 3.5f));
            catGreet = Mathf.MoveTowards(catGreet, near ? 1f : 0f, dt * 3f);
            Blink(now, dt);
            Pose(look, 1f - Mathf.Exp(-6f * dt));
        }

        /// It blinks now and then. Looked at for a while as it sits, it answers with a long slow blink, as a cat
        /// does with someone it trusts.
        void Blink(Around now, float dt)
        {
            var to = catAt + Vector3.up * 0.3f - now.eyes;
            var looked = to.sqrMagnitude < 25f && Vector3.Dot(to.normalized, now.gaze) > 0.985f;
            catSeen = looked && catSit > 0.8f ? catSeen + dt : 0f;
            catNextBlink -= dt;
            if (catBlink <= 0f && (catSeen > 1.8f || catNextBlink < 0f))
            {
                catSlow = catSeen > 1.8f;
                catBlink = catSlow ? 1.7f : 0.16f;
                catNextBlink = R(3f, 8f);
                catSeen = catSlow ? -4f : catSeen;
                if (catSlow) SlowBlinks++;
            }
            catBlink = Mathf.Max(catBlink - dt, 0f);
            var whole = catSlow ? 1.7f : 0.16f;
            var shut = catBlink > 0f ? Mathf.Clamp01(Mathf.Sin(Mathf.PI * catBlink / whole) * 1.5f) : 0f;
            // Stroked, it lets them fall nearly shut and leaves them so.
            shut = Mathf.Max(shut, 0.86f * Smooth01(catPet * 1.3f));
            eyes.localScale = new Vector3(1f, Mathf.Lerp(1f, 0.07f, shut), 1f);
        }

        static float Smooth01(float x) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(x));

        /// How much it is being stroked, 0 to 1.
        public float CatPet => catPet;
        /// How many times the cat has answered a look.
        public int SlowBlinks { get; private set; }
        /// How much it is pushing up into a hand, 0 to 1, and which hand that is.
        public float Greets => catGreet;
        public int GreetsHand { get; private set; }

        /// Open ground a little way from the person, in front of them sooner than behind, and near the cat.
        Vector3 Spot(Around now, Vector3 gap, float far)
        {
            var best = far > 0.01f ? now.feet - gap / far * 2f : now.feet + now.ahead * 2f;
            var least = float.MaxValue;
            for (var k = 0; k < 32; k++)
            {
                var a = k * 0.3927f;
                var way = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var p = now.feet + way * (k < 16 ? 1.7f : 2.5f);
                if (!world.Bare(p.x, p.z)) continue;
                var cost = (p - catAt).magnitude * 0.25f - Vector3.Dot(way, now.ahead);
                if (cost >= least) continue;
                least = cost;
                best = p;
            }
            return best;
        }

        /// Stand, trot or sit, from the numbers above. `turn` is how far the head goes toward what it looks at.
        void Pose(Vector3 look, float turn)
        {
            var s = Mathf.SmoothStep(0f, 1f, catSit);
            cat.localPosition = catAt;
            cat.localRotation = Quaternion.Euler(0f, catYaw, -9f * catLean);
            // Sitting: the haunches go down, the chest comes up, the forelegs stay straight under it.
            var pitch = Mathf.Lerp(2.5f * Mathf.Sin(catGait * 2f), -40f, s) - 6f * catGreet * s;
            // Its back comes up under the palm.
            spine.localPosition = new Vector3(0f, Mathf.Lerp(0.24f, 0.065f, s) + 0.018f * catBack.Pet * (0.6f + 0.4f * Mathf.Sin(clock * 2.3f)), Mathf.Lerp(-0.16f, -0.1f, s));
            spine.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            // Opposite corners move together, as a cat trots.
            var swing = 27f * Mathf.Clamp01(catPace / 0.8f) * (1f - s) * Mathf.Sin(catGait);
            legs[0].localRotation = Quaternion.Euler(-pitch + swing, 0f, 0f);
            legs[1].localRotation = Quaternion.Euler(-pitch - swing, 0f, 0f);
            // Stroked for a while it treads the ground with its forepaws, one and then the other, as it did when it was small.
            var tread = s * Smooth01((catLong - 2.5f) * 0.7f) * catPet;
            for (var i = 0; i < 2; i++) legs[i].localRotation *= Quaternion.Euler(-15f * tread * Mathf.Max(0f, Mathf.Sin(clock * 5.2f + i * Mathf.PI)), 0f, 0f);
            for (var i = 2; i < 4; i++)
            {
                var side = i == 2 ? -1f : 1f;
                legs[i].localPosition = new Vector3(side * 0.045f, Mathf.Lerp(Leg, 0.045f, s), Mathf.Lerp(-0.13f, -0.09f, s));
                legs[i].localRotation = Quaternion.Euler(Mathf.Lerp(side * swing, -84f, s), 0f, 0f);
                paws[i].localRotation = Quaternion.Inverse(legs[i].localRotation);
            }
            // The tail: up like a mast when it walks, laid around its feet when it sits, never quite still.
            for (var i = 0; i < tail.Length; i++)
            {
                var sway = Mathf.Sin(clock * 1.3f - i * 0.6f) * (4f + 6f * (1f - s));
                var lift = Mathf.Lerp(i == 0 ? 64f : 7f, i == 0 ? 38f : 0f, s) + catGreet * (i == 0 ? 22f : -4f);
                tail[i].localRotation = Quaternion.Euler(lift, Mathf.Lerp(0f, 34f, s) * (1f - catGreet) + sway, 0f);
            }
            var local = spine.InverseTransformPoint(holder.TransformPoint(look)) - head.localPosition;
            var yaw = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -75f, 75f);
            var up = Mathf.Clamp(Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg, -35f, 38f);
            head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.Euler(-up, yaw, 0f), turn);
        }
    }
}
