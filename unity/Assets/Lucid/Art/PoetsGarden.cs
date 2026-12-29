using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Art
{
    /// The public garden before his house in Arles, on a warm yellow evening: a lawn with flowers in it, a round bush, a weeping
    /// tree one can stand under, oleanders in flower, and trees all around.
    ///
    /// x is to the right and z into the picture. The view is measured on the canvas from eyes at an ordinary height: a spot of the
    /// lawn that lies so far below the horizon is so many meters away. The path, the bench and all behind him are ours.
    public sealed partial class PoetsGarden : ArlesPlace
    {
        public const string SceneId = "poets-garden";

        const float Lens = 1600f, Middle = 750f, Level = 560f, Eye = 1.62f;
        const float West = -34f, East = 34f, South = -22f, North = 46f;

        /// Low and warm, from the left: the bushes on the canvas throw their shade to the right.
        static readonly Vector3 light = new Vector3(-0.80f, 0.66f, -0.16f).normalized;

        protected override string Paint => "pg-";
        protected override string SkyLook => "pg-sky";
        protected override string FloorLook => "pg-earth";
        protected override string ShadeLook => "pg-shade";
        protected override string HeavenLook => "pg-heaven";
        protected override float HeavenAlong => 0.35f;
        protected override Vector3 Light => light;
        protected override ArtShade.Piece[] Shaded => new[]
        {
            new ArtShade.Piece { middle = new Vector3(0f, 2f, 7f), reach = 11f, deep = 50f },
            new ArtShade.Piece { middle = new Vector3(0f, 4f, 16f), reach = 46f, deep = 130f },
            new ArtShade.Piece { middle = new Vector3(0f, 3f, 20f), reach = 24f, deep = 70f },
        };

        public override void Ambient(out Color sky, out Color equator, out Color ground)
        {
            sky = new Color(0.58f, 0.60f, 0.36f);
            equator = new Color(0.50f, 0.50f, 0.30f);
            ground = new Color(0.22f, 0.28f, 0.14f);
        }

        protected override void Lay(ArtScene s) { }

        static float Land(float x, float z) => 0.10f * (Noise(x * 0.13f, z * 0.13f, 21) - 0.5f) + 0.03f * (Noise(x * 0.5f, z * 0.5f, 22) - 0.5f);
        public override float Ground(float x, float z) => Land(x, z);

        /// Where a point of the canvas lies on the lawn.
        static Vector3 Under(float px, float py)
        {
            var z = Eye * Lens / Mathf.Max(py - Level, 20f);
            var x = (px - Middle) / Lens * z;
            return V(x, Land(x, z), z);
        }

        /// The point of the canvas at a distance: how far to the side, and how high.
        static Vector3 At(float px, float py, float z) => V((px - Middle) / Lens * z, Eye + (Level - py) / Lens * z, z);

        // ---- where things stand ----

        static readonly Vector3 Round = Under(180f, 850f), Weeping = Under(1200f, 845f), Young = Under(435f, 730f);
        const float WeepingWide = 1.42f, WeepingHigh = 2.62f;
        /// The path behind him, which bends around the lawn, and the bench on it.
        static float PathAt(float x) => -3.4f - 0.010f * x * x;
        static readonly Vector3 Bench = new Vector3(3.3f, 0f, -4.9f);

        readonly List<Vector3> inWay = new List<Vector3>();

        protected override bool Walkable(float x, float z) => Open(x, z);

        public bool Open(float x, float z)
        {
            // The trees stand around the lawn, and the garden goes no farther than they do.
            if (x < -11.5f || x > 11.5f || z < -9.5f || z > 21.5f) return false;
            foreach (var p in inWay)
                if ((x - p.x) * (x - p.x) + (z - p.y) * (z - p.y) < p.z * p.z) return false;
            return true;
        }

        static bool OnPath(float x, float z) => Mathf.Abs(z - PathAt(x)) < 1.0f + 0.12f * Mathf.Sin(x * 1.7f);
        protected override int Underfoot(float x, float z) => OnPath(x, z) ? 0 : 1;

        protected override System.Action<ArtMesh>[] Parts(ArtScene s)
        {
            inWay.Clear();
            inWay.Add(new Vector3(Round.x, Round.z, 1.05f));
            inWay.Add(new Vector3(Weeping.x, Weeping.z, 0.32f));
            inWay.Add(new Vector3(Young.x, Young.z, 0.32f));
            for (var k = -2; k <= 2; k++) inWay.Add(new Vector3(Bench.x + k * 0.35f, Bench.z, 0.42f));
            var easel = s.At("painting");
            inWay.Add(new Vector3(easel.x, easel.z, 0.45f));
            foreach (var t in Trees) if (t.trunk > 0f) inWay.Add(new Vector3(t.at.x, t.at.z, t.trunk + 0.25f));
            return new System.Action<ArtMesh>[]
            {
                Lie, LawnStrokes, PathStrokes, Flowers, RoundBush, WeepingTree, Oleanders, m => Wood(m, 0), m => Wood(m, 1), m => Wood(m, 2), Edge, Far_, Seat, Around,
                m => Easel(m, s, "pg-wood", "picture-poets-garden", 0.921f, 0.73f),
            };
        }

        // ---- the ground ----

        static void Patch(ArtMesh m, string look, int across, int along, float x0, float x1, float z0, float z1)
        {
            Vector3 P(float u, float v) { float x = Mathf.Lerp(x0, x1, u), z = Mathf.Lerp(z0, z1, v); return V(x, Land(x, z), z); }
            m.Grid(look, across, along, P, (u, v) => { var p = P(u, v); return new Vector2(p.x * 0.9f + p.z * 0.4f, p.z * 0.9f - p.x * 0.4f); }, p => Vector3.up,
                (u, v) => { var p = P(u, v); return new Vector4((Noise(p.x * 0.4f, p.z * 0.4f, 7) - 0.5f) * 0.4f, 0f, 0f, 0f); });
        }

        void Lie(ArtMesh m)
        {
            m.Zone("land");
            Patch(m, "pg-lawn", 90, 90, West, East, South, North);
        }

        static void Dab(ArtMesh m, string look, float x, float z, Vector2 run, float longer, float wide, float tone, float seed, float thick = 0.012f) => Foliage.Dab(m, look, Land, x, z, run, longer, wide, tone, seed, thick);

        void LawnStrokes(ArtMesh m)
        {
            m.Zone("soft strokes");
            var random = new System.Random(468);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            for (var k = 0; k < ArtLevel.Of(9000); k++)
            {
                float x = R(-15f, 15f), z = R(-14f, 26f), pick = R(0f, 1f);
                if (OnPath(x, z)) continue;
                // Upright on the canvas, so away from him on the ground; brown and blue green come in near his feet.
                var near = Smooth(8f, 4f, z);
                Dab(m, pick < 0.30f * near ? "pg-lawnbrown" : pick < 0.45f * near ? "pg-lawnblue" : pick < 0.74f ? "pg-lawndab" : "pg-lawnlight", x, z, W(R(-0.25f, 0.25f), 1f).normalized, R(0.25f, 0.6f), R(0.04f, 0.08f), R(-0.3f, 0.25f), k);
            }
        }

        void PathStrokes(ArtMesh m)
        {
            m.Zone("soft strokes");
            var random = new System.Random(1888);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            for (var k = 0; k < ArtLevel.Of(5200); k++)
            {
                float x = R(-20f, 20f), z = PathAt(x) + R(-1.12f, 1.12f), pick = R(0f, 1f), slope = -0.020f * x;
                if (!OnPath(x, z)) continue;
                Dab(m, pick < 0.46f ? "pg-gravel" : pick < 0.78f ? "pg-gravelpale" : pick < 0.92f ? "pg-gravelpink" : "pg-lawnlight", x, z, W(1f, slope + R(-0.2f, 0.2f)).normalized, R(0.25f, 0.7f), R(0.06f, 0.13f), R(-0.3f, 0.25f), k, 0.010f);
            }
        }

        protected override Rect? Field => new Rect(-14f, -12f, 28f, 37f);
        protected override ArtGrass.Colors FieldColors => new ArtGrass.Colors { deep = "#1a4420", leaf = "#2c6c28", light = "#5a9640", dry = "#8a8c34", shine = "#a4c878" };

        protected override ArtGrass.Spot Grown(float x, float z)
        {
            var spot = new ArtGrass.Spot { height = Land(x, z) };
            if (OnPath(x, z)) return spot;
            // Longest at his feet, where the canvas has its longest strokes, and mown a little toward the trees.
            spot.tall = Mathf.Lerp(0.070f, 0.125f, Noise(x * 0.35f, z * 0.35f, 24)) + 0.05f * Smooth(7f, 3.5f, z) * Smooth(-3f, -1f, z);
            // Near his feet it is thin in places, and the brown and the blue green under it show.
            spot.tall *= 1f - 0.40f * Smooth(0.50f, 0.62f, Noise(x * 0.9f, z * 0.9f, 25)) * Smooth(6.6f, 5f, z) * Smooth(0.4f, 1.4f, z);
            spot.tall *= Smooth(1.0f, 1.35f, Mathf.Abs(z - PathAt(x))) * Mathf.Lerp(0.45f, 1f, Smooth(0.4f, 1.1f, W(x - Weeping.x, z - Weeping.z).magnitude));
            spot.lie = ArtGrass.Combed(x, z, Vector2.zero, 58) * 0.25f;
            return spot;
        }

        // ---- the flowers in the lawn, each where the canvas has it ----

        static readonly Vector2[] Blue = { W(205f, 885f), W(250f, 895f), W(315f, 938f), W(545f, 745f), W(560f, 760f), W(590f, 822f), W(505f, 795f), W(530f, 848f), W(560f, 850f), W(630f, 722f), W(740f, 872f), W(715f, 875f), W(805f, 935f), W(800f, 970f), W(870f, 910f), W(935f, 748f), W(1005f, 820f), W(1045f, 822f), W(1195f, 935f), W(1228f, 905f), W(1270f, 1010f), W(1350f, 945f), W(1385f, 905f), W(1420f, 985f), W(1450f, 910f), W(195f, 825f), W(228f, 818f), W(255f, 822f), W(790f, 755f), W(988f, 712f) };
        static readonly Vector2[] Yellow = { W(395f, 745f), W(420f, 765f), W(492f, 760f), W(490f, 895f), W(520f, 905f), W(685f, 885f), W(690f, 910f), W(735f, 920f), W(620f, 865f), W(775f, 775f), W(840f, 800f), W(905f, 740f), W(965f, 755f), W(1000f, 880f), W(1005f, 905f), W(1030f, 912f), W(1048f, 905f), W(960f, 932f), W(1005f, 940f), W(1060f, 938f), W(1095f, 918f), W(690f, 740f), W(860f, 715f), W(760f, 735f), W(905f, 870f), W(530f, 790f) };
        static readonly Vector2[] Rust = { W(495f, 1052f), W(550f, 1045f), W(405f, 1062f), W(258f, 1095f), W(482f, 1108f), W(482f, 1158f), W(518f, 1140f), W(720f, 1090f), W(742f, 1130f), W(590f, 1015f), W(640f, 1075f), W(1080f, 1025f), W(1105f, 1080f), W(1180f, 1062f), W(400f, 1165f) };

        void Flowers(ArtMesh m)
        {
            m.Zone("soft flowers");
            var n = 0;
            void One(Vector3 foot, string look, float high, float big)
            {
                n++;
                var head = foot + V(0.03f * (Hash(n, 1, 71) - 0.5f), high, 0.03f * (Hash(n, 2, 71) - 0.5f));
                m.Limb("pg-stem", foot, head, 0.0035f, 0.0028f, V(0.012f, 0f, 0f), 5);
                for (var k = 0; k < 5; k++)
                {
                    float a = k * 1.2566f + n;
                    Vector3 o = V(Mathf.Cos(a), 0f, Mathf.Sin(a)), s = V(-o.z, 0f, o.x);
                    m.Grid(look, 3, 2, (u, v) => head + o * (big * v) + s * ((u - 0.5f) * 1.2f * big * Mathf.Sin(Mathf.Lerp(0.4f, 2.6f, v))) + Vector3.up * (0.35f * big * v * v), (u, v) => new Vector2(v * 0.1f, u * 0.1f + k), p => Vector3.up, (u, v) => new Vector4((Hash(n, k, 72) - 0.5f) * 0.4f, 0f, 0f, 0f));
                }
                m.Ball("pg-flowerheart", head + Vector3.up * 0.005f, V(0.22f, 0.16f, 0.22f) * big, n, 0f, false, 4, 7);
            }
            void Row(Vector2[] all, string look)
            {
                foreach (var c in all)
                {
                    var at = Under(c.x, c.y);
                    // Far off on the canvas one dab is a little tuft of them.
                    var many = at.z > 7f ? 3 : 2;
                    for (var k = 0; k < many; k++)
                    {
                        float x = at.x + (Hash(k, n, 73) - 0.5f) * 0.26f, z = at.z + (Hash(k, n, 74) - 0.5f) * 0.26f;
                        One(V(x, Land(x, z), z), look, Mathf.Lerp(0.16f, 0.24f, Hash(k, n, 75)) + 0.05f * Smooth(7f, 4f, at.z), Mathf.Lerp(0.030f, 0.044f, Hash(k, n, 76)));
                    }
                }
            }
            Row(Blue, "pg-paleblue");
            Row(Yellow, "pg-yellow");
            Row(Rust, "pg-rustflower");
            for (var k = 0; k < ArtLevel.Of(170); k++)
            {
                float x = Mathf.Lerp(-11f, 11f, Hash(k, 1, 77)), z = Mathf.Lerp(-9f, 22f, Hash(k, 2, 77));
                if (OnPath(x, z) || z > 2.5f && z < 14f && Mathf.Abs(x) < z * 0.47f || Mathf.Abs(z - PathAt(x)) < 1.3f) continue;
                One(V(x, Land(x, z), z), k % 3 == 0 ? "pg-yellow" : k % 3 == 1 ? "pg-paleblue" : "pg-rustflower", 0.2f, 0.027f);
            }
            // The single long blades that catch the light near his feet.
            foreach (var c in new[] { W(285f, 1045f), W(380f, 1000f), W(550f, 1135f), W(380f, 1085f), W(870f, 1045f), W(830f, 1015f), W(1110f, 1050f), W(1145f, 1015f), W(1258f, 885f), W(1435f, 855f), W(960f, 755f), W(690f, 1125f), W(1235f, 1105f), W(1465f, 1085f), W(845f, 1150f) })
            {
                var at = Under(c.x, c.y);
                for (var k = 0; k < 2; k++) Blade(m, "pg-longblade", at + V(0.04f * k, 0f, 0.02f), 0.36f + 0.10f * Hash((int)c.x, k, 78), 0.012f, 1.2f + k * 2.2f + c.x, 0.35f, 0f);
            }
        }

        // ---- the round bush and the weeping tree ----

        void RoundBush(ArtMesh m)
        {
            m.Zone("soft bush");
            var foot = Round;
            var touches = new[] { new Foliage.Touch("pg-bushdark", 0.30f), new Foliage.Touch("pg-bush", 0.42f), new Foliage.Touch("pg-bushrust", 0.16f), new Foliage.Touch("pg-bushlight", 0.12f) };
            Foliage.Crown(m, new List<Foliage.Lobe> { new Foliage.Lobe(foot + Vector3.up * 0.82f, V(0.84f, 0.86f, 0.84f)) }, "pg-heart", touches, 4200, W(0.07f, 0.17f), 0.026f, o => o * 0.3f + Vector3.up * 0.7f, 0.55f, 0.15f, 11);
            // A smaller one behind it, half out of the picture.
            Foliage.Crown(m, new List<Foliage.Lobe> { new Foliage.Lobe(V(-7.3f, 0.95f, 14.6f), V(1.5f, 1.05f, 1.3f)) }, "pg-heart", touches, 2600, W(0.12f, 0.26f), 0.045f, o => Vector3.up + o * 0.3f, 0.5f, 0.15f, 12);
        }

        /// How high its roof of twigs is, so far from the trunk.
        static float Roof(float r) => WeepingHigh - 0.62f * Mathf.Pow(r / WeepingWide, 2.2f);

        /// A rust red trunk, twigs that arch out of it, and a curtain of leaves to the grass. One can go in under it.
        void WeepingTree(ArtMesh m)
        {
            var foot = Weeping;
            m.Zone("land");
            m.Limb("pg-trunkred", foot + Vector3.down * 0.2f, foot + V(0.02f, 1.45f, 0f), 0.105f, 0.075f, V(-0.03f, 0f, 0.02f), 10);
            m.Zone("soft curtain");
            m.Limb("pg-trunkred", foot + V(0.02f, 1.40f, 0f), foot + V(-0.03f, 2.35f, 0.04f), 0.075f, 0.045f, V(0.04f, 0f, 0f), 9);
            const int Arms = 26;
            for (var k = 0; k < Arms; k++)
            {
                float a = k * 2.399963f, r = WeepingWide * Mathf.Lerp(0.55f, 1f, Hash(k, 1, 31));
                var from = foot + V(-0.02f, Mathf.Lerp(1.75f, 2.32f, Hash(k, 2, 31)), 0.03f);
                var last = from;
                for (var j = 1; j <= 5; j++)
                {
                    var t = j / 5f;
                    var to = foot + V(Mathf.Cos(a) * r * t, Mathf.Lerp(from.y - foot.y, Roof(r * t), Mathf.Sqrt(t)) - 0.03f, Mathf.Sin(a) * r * t);
                    m.Limb("pg-twig", last, to, Mathf.Lerp(0.026f, 0.007f, (j - 1) / 5f), Mathf.Lerp(0.026f, 0.007f, t), Vector3.zero, 5);
                    last = to;
                }
            }
            var many = ArtLevel.Of(430);
            for (var k = 0; k < many; k++)
            {
                float a = k * 2.399963f + 0.4f, share = Mathf.Sqrt((k + 0.5f) / many), r = WeepingWide * Mathf.Lerp(0.25f, 1.02f, share), top = Roof(Mathf.Min(r, WeepingWide));
                // Inside it stays high enough to stand; the outer ones reach almost to the grass, and it is open on the side of the light.
                var low = share < 0.72f ? top - Mathf.Lerp(0.25f, 0.55f, Hash(k, 1, 32)) : Mathf.Lerp(0.28f, 1.05f, Hash(k, 2, 32) * Hash(k, 3, 32) + 0.25f * (0.5f + 0.5f * Mathf.Sin(a * 3f)));
                Vector3 o = V(Mathf.Cos(a), 0f, Mathf.Sin(a)), s = V(-o.z, 0f, o.x);
                Vector3 Hang(float y) => foot + o * (r + 0.10f * Mathf.Sin((top - y) * 1.6f)) + s * (0.05f * Mathf.Sin(y * 4f + k)) + Vector3.up * y;
                m.Limb("pg-twig", Hang(top), Hang(low), 0.004f, 0.0022f, Vector3.zero, 4);
                var n = Mathf.CeilToInt((top - low) / 0.055f) + 3;
                for (var j = 0; j < n; j++)
                {
                    float y = Mathf.Lerp(top + 0.02f, low, j / (float)n), pick = Hash(j, k, 33), around = Hash(j, k, 34) * 6.2832f, longer = Mathf.Lerp(0.07f, 0.13f, Hash(j, k, 35));
                    Vector3 at = Hang(y), way = (V(Mathf.Cos(around), 0f, Mathf.Sin(around)) * 0.55f + Vector3.down).normalized, face = Vector3.Cross(way, V(-Mathf.Sin(around), 0f, Mathf.Cos(around))), side = Vector3.Cross(face, way).normalized;
                    var high = Smooth(1.3f, 2.4f, y);
                    m.Grid(pick < 0.34f ? "pg-weepdark" : pick < 0.68f ? "pg-weep" : pick < 0.68f + 0.26f * high ? "pg-weepgold" : "pg-weepblue", 3, 1, (u, v) => at + way * (u * longer) + side * ((v - 0.5f) * 0.034f * Mathf.Sin(Mathf.Lerp(0.4f, 2.9f, u))),
                        (u, v) => new Vector2(u * 0.3f + j, v * 0.1f), p => o + Vector3.up * 0.5f, (u, v) => new Vector4((Hash(j, k, 36) - 0.5f) * 0.4f, 0f, 0f, 0f));
                }
            }
        }

        // ---- the trees around ----

        struct Tree_
        {
            public Vector3 at, middle, size;
            public float trunk;
            public int kind, many;
        }

        /// Kinds: 0 dark and standing out like a brush, 1 rust, 2 ochre that hangs, 3 the tall yellow green one, 4 orange, 5 green.
        static readonly Tree_[] Trees = Plant();

        static Tree_ T(float px, float top, float bottom, float across, float z, int kind, int many, float trunk = 0.14f)
        {
            Vector3 a = At(px, top, z), b = At(px, bottom, z);
            float high = (a.y - b.y) * 0.5f, wide = across * 0.5f / Lens * z;
            return new Tree_ { at = V(a.x, Land(a.x, z), z), middle = V(a.x, (a.y + b.y) * 0.5f, z), size = V(wide, high, wide), trunk = trunk, kind = kind, many = many };
        }

        static Tree_[] Plant()
        {
            var all = new List<Tree_>
            {
                T(360f, 330f, 672f, 330f, 15.2f, 0, 4600), T(505f, 320f, 640f, 220f, 19.5f, 0, 3000), T(300f, 285f, 610f, 250f, 22.5f, 1, 3200),
                T(500f, 180f, 600f, 270f, 27f, 2, 3600), T(350f, 208f, 560f, 170f, 30f, 5, 2000), T(645f, 285f, 640f, 260f, 25.5f, 1, 3400),
                T(715f, 35f, 470f, 290f, 31f, 3, 5200, 0.25f), T(700f, 300f, 640f, 330f, 30f, 2, 3000, 0f), T(862f, 185f, 520f, 160f, 32f, 4, 1800, 0f), T(885f, 310f, 640f, 290f, 28.5f, 2, 3600),
                T(1240f, 195f, 600f, 290f, 20f, 4, 4600, 0.18f), T(1455f, 245f, 640f, 230f, 24f, 4, 3400), T(1120f, 380f, 650f, 200f, 27f, 2, 2000, 0f), T(30f, 470f, 640f, 190f, 19.5f, 2, 1600, 0f), T(180f, 445f, 600f, 130f, 23.5f, 4, 1400, 0f),
            };
            // The rest of the ring, beyond the frame and behind him, is ours: the same kinds, no two alike.
            for (var k = 0; k < 30; k++)
            {
                float a = Mathf.Lerp(-0.18f, 1.18f, k / 29f) * Mathf.PI, far = 17.5f + 5f * Hash(k, 1, 41);
                float x = -Mathf.Cos(a) * far, z = 5f - Mathf.Sin(a) * far * 1.02f, high = Mathf.Lerp(3.6f, 7.8f, Hash(k, 2, 41)), wide = Mathf.Lerp(1.6f, 2.9f, Hash(k, 3, 41));
                if (z > 12f && Mathf.Abs(x) < 13f) continue;
                all.Add(new Tree_ { at = V(x, Land(x, z), z), middle = V(x, high * (k % 3 == 0 ? 0.60f : 0.50f), z), size = V(wide * (k % 3 == 0 ? 1f : 1.2f), high * (k % 3 == 0 ? 0.42f : 0.52f), wide), trunk = 0.16f, kind = (k * 5 + 1) % 6, many = 4200 });
            }
            return all.ToArray();
        }

        void Wood(ArtMesh m, int part)
        {
            for (var i = part; i < Trees.Length; i += 3)
            {
                var t = Trees[i];
                m.Zone("land");
                if (t.trunk > 0f) m.Limb(t.kind == 0 ? "pg-trunkgreen" : "pg-trunk", t.at + Vector3.down * 0.2f, V(t.middle.x, t.middle.y, t.middle.z), t.trunk, t.trunk * 0.55f, V(0.10f * Mathf.Sin(i * 2f), 0f, 0.06f), 9);
                m.Zone("soft trees");
                var far = t.at.z > 26f || t.at.z < 0f;
                var size = far ? 1.35f : 1f;
                System.Func<Vector3, Vector3> stands = o => o * 0.6f + Vector3.up * 0.8f, hangs = o => Vector3.down + o * 0.35f;
                Foliage.Touch[] with;
                switch (t.kind)
                {
                    case 0: with = new[] { new Foliage.Touch("pg-dark", 0.46f), new Foliage.Touch("pg-darker", 0.24f), new Foliage.Touch("pg-darkochre", 0.20f), new Foliage.Touch("pg-weepblue", 0.10f) }; break;
                    case 1: with = new[] { new Foliage.Touch("pg-rust", 0.42f), new Foliage.Touch("pg-rustdark", 0.26f), new Foliage.Touch("pg-ochre", 0.20f), new Foliage.Touch("pg-dark", 0.12f) }; break;
                    case 2: with = new[] { new Foliage.Touch("pg-ochre", 0.46f), new Foliage.Touch("pg-ochrepale", 0.20f), new Foliage.Touch("pg-orange", 0.18f), new Foliage.Touch("pg-weep", 0.16f) }; break;
                    case 3: with = new[] { new Foliage.Touch("pg-ochre", 0.34f), new Foliage.Touch("pg-tall", 0.34f), new Foliage.Touch("pg-dark", 0.18f), new Foliage.Touch("pg-ochrepale", 0.14f) }; break;
                    case 4: with = new[] { new Foliage.Touch("pg-orange", 0.44f), new Foliage.Touch("pg-ochre", 0.24f), new Foliage.Touch("pg-rust", 0.16f), new Foliage.Touch("pg-dark", 0.16f) }; break;
                    default: with = new[] { new Foliage.Touch("pg-tall", 0.46f), new Foliage.Touch("pg-weep", 0.34f), new Foliage.Touch("pg-ochrepale", 0.20f) }; break;
                }
                Foliage.Crown(m, Foliage.Heap(t.middle, t.size, 13, i), t.kind == 0 || t.kind == 5 ? "pg-heart" : t.kind == 3 ? "pg-tallheart" : "pg-warmheart", with, t.many * 4 / 3, W(0.16f, 0.38f) * size, 0.070f * size, t.kind == 0 || t.kind == 5 ? stands : hangs, 0.42f, 0.18f, 100 + i);
            }
        }

        void Oleanders(ArtMesh m)
        {
            m.Zone("soft bush");
            var n = 0;
            foreach (var (px, top, bottom, across) in new[] { (715f, 410f, 700f, 180f), (845f, 455f, 700f, 210f), (975f, 480f, 700f, 170f), (620f, 520f, 690f, 140f) })
            {
                n++;
                const float z = 24.2f;
                Vector3 a = At(px, top, z), b = At(px, bottom, z), middle = (a + b) * 0.5f, size = V(across * 0.5f / Lens * z, (a.y - b.y) * 0.5f, 1.2f);
                var heap = Foliage.Heap(middle, size, 7, n + 50);
                Foliage.Crown(m, heap, "pg-heart", new[] { new Foliage.Touch("pg-dark", 0.38f), new Foliage.Touch("pg-oleander", 0.40f), new Foliage.Touch("pg-weepblue", 0.22f) }, 2200, W(0.16f, 0.34f), 0.05f, o => o * 0.7f + Vector3.up, 0.6f, 0.1f, n + 60);
                for (var k = 0; k < ArtLevel.Of(150); k++)
                {
                    var l = heap[k % heap.Count];
                    float up = Mathf.Lerp(-0.1f, 0.95f, Hash(k, n, 61)), turn = Hash(k, n, 62) * 6.2832f, r = Mathf.Sqrt(1f - up * up);
                    var at = l.at + Vector3.Scale(V(Mathf.Cos(turn) * r, up, Mathf.Sin(turn) * r), l.size) * 1.10f;
                    if (at.y < 1.0f || Noise(at.x * 1.6f, at.y * 1.6f, 63) < 0.45f) continue;
                    for (var j = 0; j < 4; j++) m.Ball(Hash(k, j, 64) < 0.45f ? "pg-pink" : "pg-blossom", at + V(Hash(k, j, 65) - 0.5f, Hash(k, j, 66) - 0.5f, Hash(k, j, 67) - 0.5f) * 0.20f, V(0.060f, 0.045f, 0.052f), k + j, 0.3f, false, 4, 7);
                }
            }
        }

        /// The low dark green behind it all, a conifer on the left, and a row of cypresses.
        void Edge(ArtMesh m)
        {
            m.Zone("soft trees");
            var dark = new[] { new Foliage.Touch("pg-dark", 0.40f), new Foliage.Touch("pg-darker", 0.32f), new Foliage.Touch("pg-weepblue", 0.14f), new Foliage.Touch("pg-darkochre", 0.14f) };
            for (var k = 0; k < 44; k++)
            {
                float a = k / 44f * 6.2832f, far = 24f + 2f * Hash(k, 1, 51), x = Mathf.Cos(a) * far, z = 6f + Mathf.Sin(a) * far, high = Mathf.Lerp(1.5f, 2.6f, Hash(k, 2, 51));
                Foliage.Crown(m, Foliage.Heap(V(x, high * 0.5f, z), V(2.3f, high * 0.62f, 1.6f), 5, k + 70), "pg-heart", dark, 620, W(0.22f, 0.46f), 0.08f, o => Vector3.up + o * 0.3f, 0.45f, 0.15f, k + 80);
            }
            var needles = new[] { new Cypresses.Leaf { look = "pg-darker", share = 0.6f, big = 1f, out_ = 1.4f, wide = 1f }, new Cypresses.Leaf { look = "pg-conifer", share = 0.4f, big = 1f, out_ = 1.5f, wide = 1f } };
            var c = At(65f, 540f, 24.5f);
            Cypresses.Tree(m, V(c.x, 0f, c.z), At(65f, 240f, 24.5f).y, new[] { W(0.04f, 1.25f), W(0.25f, 1.15f), W(0.5f, 0.85f), W(0.8f, 0.36f), W(1f, 0.03f) }, "pg-heart", needles, 620, 7);
            var flames = new[] { new Cypresses.Leaf { look = "pg-weep", share = 0.5f, big = 1f, out_ = 1f, wide = 1f }, new Cypresses.Leaf { look = "pg-dark", share = 0.5f, big = 1f, out_ = 1f, wide = 1f } };
            for (var k = 0; k < 6; k++)
            {
                float px = 1008f + k * 20f, z = 32.5f + 0.8f * Hash(k, 3, 51);
                var at = At(px, 480f, z);
                Cypresses.Tree(m, V(at.x, 0f, z), At(px, 352f + 40f * Hash(k, 4, 51) + 5f * k, z).y, new[] { W(0.02f, 0.30f), W(0.3f, 0.44f), W(0.7f, 0.30f), W(1f, 0.02f) }, "pg-heart", flames, 220, 20 + k);
            }
            // The pale post on the lawn's far edge.
            var p = Under(638f, 642f);
            m.Zone("land");
            m.Limb("pg-post", V(p.x, 0f, 26f), V(p.x + 0.12f, 1.35f, 26f), 0.10f, 0.08f, Vector3.zero, 7);
        }

        /// A blue pointed roof over the trees, far off.
        void Far_(ArtMesh m)
        {
            m.Zone("far tower");
            const float z = 90f;
            Vector3 left = At(138f, 412f, z), right = At(203f, 412f, z), top = At(168f, 372f, z);
            float half = (right.x - left.x) * 0.5f, x = (left.x + right.x) * 0.5f;
            m.Box("pg-tower", V(x, left.y * 0.5f, z), V(half * 2f, left.y, half * 2f));
            var tip = V(top.x, top.y, z);
            Vector3 A(float i, float k) => V(x + i * half * 1.06f, left.y, z + k * half * 1.06f);
            m.Corner("pg-tower", A(-1f, -1f), A(1f, -1f), tip, V(x, left.y, z - 40f));
            m.Corner("pg-tower", A(1f, -1f), A(1f, 1f), tip, V(x + 40f, left.y, z));
            m.Corner("pg-tower", A(1f, 1f), A(-1f, 1f), tip, V(x, left.y, z + 40f));
            m.Corner("pg-tower", A(-1f, 1f), A(-1f, -1f), tip, V(x - 40f, left.y, z));
        }

        /// The bench, turned to the lawn.
        void Seat(ArtMesh m)
        {
            m.Zone("land");
            for (var k = 0; k < 4; k++) m.Box("pg-bench", Bench + V(0f, 0.44f, 0.18f - 0.115f * k), V(1.7f, 0.032f, 0.095f));
            for (var k = 0; k < 3; k++) m.Box("pg-bench", Bench + V(0f, 0.60f + 0.125f * k, -0.27f - 0.03f * k), V(1.7f, 0.095f, 0.028f));
            foreach (var side in new[] { -1f, 1f })
            {
                m.Limb("pg-iron", Bench + V(side * 0.72f, 0f, 0.20f), Bench + V(side * 0.72f, 0.43f, 0.16f), 0.018f, 0.018f, V(0f, 0f, 0.03f), 7);
                m.Limb("pg-iron", Bench + V(side * 0.72f, 0f, -0.26f), Bench + V(side * 0.72f, 0.43f, -0.20f), 0.018f, 0.018f, V(0f, 0f, -0.03f), 7);
                m.Limb("pg-iron", Bench + V(side * 0.72f, 0.42f, -0.22f), Bench + V(side * 0.72f, 0.92f, -0.35f), 0.016f, 0.014f, Vector3.zero, 7);
            }
        }

        void Around(ArtMesh m)
        {
            m.Zone("land around");
            Patch(m, "pg-lawn", 12, 20, -150f, West, South, North);
            Patch(m, "pg-lawn", 12, 20, East, 150f, South, North);
            Patch(m, "pg-lawn", 30, 12, -150f, 150f, North, 170f);
            Patch(m, "pg-lawn", 30, 12, -150f, 150f, -150f, South);
        }
    }
}
