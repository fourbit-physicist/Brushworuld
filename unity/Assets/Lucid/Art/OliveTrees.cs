using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Art
{
    /// An olive grove at noon: ground laid in short dabs of rust, mint, lemon and blue, trunks that twist as they rise, and leaves
    /// in curls with the sky between them.
    ///
    /// x is to the right and z into the picture. The view is measured on the canvas from eyes at an ordinary height, over ground
    /// that rises to the left and falls away to the right. The grove behind him, the wall and what lives in it are ours.
    public sealed partial class OliveTrees : ArlesPlace
    {
        public const string SceneId = "olive-trees";

        const float Lens = 1440f, Middle = 750f, Level = 330f, Eye = 1.62f;
        const float West = -30f, East = 32f, South = -26f, North = 44f;

        /// High, from the left and a little behind him: on the canvas the trunks are bright on their left.
        static readonly Vector3 light = new Vector3(-0.42f, 0.86f, -0.28f).normalized;

        protected override string Paint => "ot-";
        protected override string SkyLook => "ot-sky";
        protected override string FloorLook => "ot-earth";
        protected override string ShadeLook => "ot-shade";
        protected override string HeavenLook => "ot-heaven";
        protected override float HeavenAlong => 0.45f;
        protected override Vector3 Light => light;
        protected override ArtShade.Piece[] Shaded => new[]
        {
            new ArtShade.Piece { middle = new Vector3(0f, 1f, 6f), reach = 10f, deep = 50f },
            new ArtShade.Piece { middle = new Vector3(0f, 2f, 8f), reach = 40f, deep = 120f },
            new ArtShade.Piece { middle = new Vector3(0f, 2f, 10f), reach = 21f, deep = 70f },
        };

        public override void Ambient(out Color sky, out Color equator, out Color ground)
        {
            sky = new Color(0.58f, 0.64f, 0.74f);
            equator = new Color(0.52f, 0.55f, 0.56f);
            ground = new Color(0.40f, 0.36f, 0.28f);
        }

        protected override void Lay(ArtScene s) { }

        static float Land(float x, float z)
        {
            var up = -0.6f * x + 0.55f * (z - 7f);
            var high = 1.30f * Smooth(1.5f, 9.5f, up) + 0.05f * Mathf.Clamp(up - 9.5f, 0f, 24f) - 0.075f * Mathf.Clamp(-up, 0f, 16f);
            return high + 0.12f * (Noise(x * 0.35f, z * 0.35f, 31) - 0.5f);
        }
        public override float Ground(float x, float z) => Land(x, z);

        /// Where a point of the canvas lies on the ground: along the line of sight to the first place that meets it.
        static Vector3 Under(float px, float py)
        {
            float a = (px - Middle) / Lens, b = (Level - py) / Lens, stood = Land(0f, 0f) + Eye;
            for (var z = 1.5f; z < 60f; z += 0.05f)
                if (stood + b * z <= Land(a * z, z)) return V(a * z, Land(a * z, z), z);
            return V(a * 60f, Land(a * 60f, 60f), 60f);
        }

        /// The point of the canvas at a distance.
        static Vector3 At(float px, float py, float z) => V((px - Middle) / Lens * z, Land(0f, 0f) + Eye + (Level - py) / Lens * z, z);
        /// Where a spot of the ground is on the canvas.
        static Vector2 Seen(float x, float z) => W(Middle + x / z * Lens, Level - (Land(x, z) - Land(0f, 0f) - Eye) / z * Lens);

        // ---- the trees ----

        struct Olive
        {
            public Vector3 foot;
            public float low, high, wide, thick;
            /// 0 pale and blue, 1 the dark blue ones in the middle, 2 gray green.
            public int kind;
            public Vector3[] trunk, second;
            public int seed;
        }

        static readonly Olive[] Trees = Plant();

        /// A line on the canvas, at one distance, as a line in the place.
        static Vector3[] Line(float z, params float[] at)
        {
            var all = Limb(z, at);
            all[0].y = Land(all[0].x, all[0].z) - 0.12f;
            return all;
        }

        static Vector3[] Limb(float z, params float[] at)
        {
            var all = new Vector3[at.Length / 2];
            for (var i = 0; i < all.Length; i++) all[i] = At(at[i * 2], at[i * 2 + 1], z) + V(0f, 0f, 0.12f * Mathf.Sin(i * 1.9f));
            return all;
        }

        static Olive[] Plant()
        {
            var all = new List<Olive>();
            void One(Vector3 foot, float low, float high, float wide, float thick, int kind, Vector3[] trunk = null, Vector3[] second = null)
            {
                foot.y = Land(foot.x, foot.z);
                all.Add(new Olive { foot = foot, low = low, high = high, wide = wide, thick = thick, kind = kind, trunk = trunk, second = second, seed = all.Count * 17 + 3 });
            }
            // The two in front on the left, which lean apart and twist.
            Vector3 a = Under(335f, 715f), b = Under(372f, 752f);
            One(a, 2.30f, 4.6f, 1.6f, 0.088f, 0, Line(a.z, 335f, 715f, 262f, 640f, 312f, 545f, 250f, 480f, 205f, 445f, 170f, 400f, 130f, 330f, 115f, 230f), Limb(a.z, 250f, 480f, 296f, 425f, 205f, 415f, 255f, 330f, 285f, 250f));
            One(b, 2.45f, 4.7f, 1.45f, 0.084f, 0, Line(b.z, 372f, 752f, 385f, 640f, 440f, 565f, 468f, 480f, 420f, 440f, 470f, 385f, 460f, 290f, 405f, 230f, 435f, 150f), Limb(b.z, 470f, 385f, 560f, 415f, 590f, 350f, 520f, 280f));
            // The dark pair in the middle, and the one on the right with his poppy at its foot.
            Vector3 c = Under(805f, 545f), d = Under(845f, 548f), e = Under(1425f, 838f), f = Under(1290f, 530f);
            One(c, 1.45f, 3.3f, 1.8f, 0.105f, 1, Line(c.z, 805f, 545f, 790f, 480f, 750f, 430f, 770f, 380f, 690f, 320f, 640f, 250f));
            One(d, 1.50f, 3.5f, 1.9f, 0.105f, 1, Line(d.z, 845f, 548f, 890f, 480f, 945f, 430f, 940f, 370f, 900f, 290f, 910f, 210f));
            One(e, 1.95f, 4.4f, 1.9f, 0.095f, 2, Line(e.z, 1425f, 838f, 1430f, 720f, 1450f, 600f, 1435f, 500f, 1450f, 400f, 1452f, 300f, 1400f, 200f), Limb(e.z, 1450f, 400f, 1520f, 330f, 1560f, 240f));
            One(f, 1.35f, 3.9f, 2.2f, 0.125f, 2, Line(f.z, 1290f, 530f, 1300f, 440f, 1310f, 390f, 1262f, 340f, 1270f, 280f, 1200f, 255f));
            // Behind them, more of the grove, until the hill closes it.
            var g = Under(100f, 385f);
            One(g, 1.75f, 3.7f, 1.7f, 0.10f, 0, Line(g.z, 100f, 385f, 92f, 330f, 60f, 270f, 55f, 180f), Limb(g.z, 92f, 330f, 150f, 290f, 175f, 215f));
            One(V(-1.0f, 0f, 19f), 1.05f, 3.6f, 2.0f, 0.12f, 2);
            One(V(3.2f, 0f, 17.5f), 1.05f, 3.8f, 2.2f, 0.12f, 1);
            One(V(6.6f, 0f, 16.5f), 1.05f, 3.8f, 2.2f, 0.12f, 2);
            var random = new System.Random(1803);
            float R(float p, float q) => Mathf.Lerp(p, q, (float)random.NextDouble());
            // Rows of them all around, as they are planted: five steps apart, and none where he stands or looks.
            for (var row = -4; row < 7; row++)
                for (var k = -5; k <= 5; k++)
                {
                    float x = k * 5.2f + (row % 2 == 0 ? 0f : 2.4f) + R(-0.7f, 0.7f), z = row * 5.4f - 1.5f + R(-0.7f, 0.7f);
                    if (x < West + 3f || x > East - 3f || z < South + 3f || z > North - 4f) continue;
                    if (z > -2f && z < 22f && Mathf.Abs(x) < 3.4f + z * 0.56f) continue;
                    if (W(x, z).magnitude < 3.4f || W(x - Stand.x, z - Stand.z).magnitude < 3f) continue;
                    One(V(x, 0f, z), R(1.65f, 1.9f), R(3.5f, 4.4f), R(1.6f, 2.2f), R(0.09f, 0.13f), random.Next(3));
                }
            return all.ToArray();
        }

        // ---- the way about ----

        /// Where the goat is tied, in the shade behind him.
        static readonly Vector3 Stand = new Vector3(5.6f, 0f, -4.2f);
        const float WallAt = -15.5f;

        readonly List<Vector3> inWay = new List<Vector3>();

        protected override bool Walkable(float x, float z) => Open(x, z);

        public bool Open(float x, float z)
        {
            if (x < -15f || x > 17f || z < WallAt + 0.9f || z > 24f) return false;
            foreach (var p in inWay)
                if ((x - p.x) * (x - p.x) + (z - p.y) * (z - p.y) < p.z * p.z) return false;
            return true;
        }

        protected override int Underfoot(float x, float z) => Meadow(x, z) || Noise(x * 0.5f, z * 0.5f, 33) > 0.62f ? 1 : 0;

        protected override System.Action<ArtMesh>[] Parts(ArtScene s)
        {
            inWay.Clear();
            foreach (var t in Trees) inWay.Add(V(t.foot.x, t.foot.z, t.thick + 0.27f));
            var easel = s.At("painting");
            inWay.Add(V(easel.x, easel.z, 0.45f));
            inWay.Add(V(Stand.x, Stand.z, 0.55f));
            var parts = new List<System.Action<ArtMesh>>
            {
                Lie, m => Dabs(m, 0), m => Dabs(m, 1), m => Dabs(m, 2), Stones, Poppies, Tufts, OldWall, Hills, Around,
                m => Easel(m, s, "ot-wood", "picture-olive-trees", 0.654f, 0.512f),
            };
            const int Share = 6;
            for (var i = 0; i < Share; i++) { var mine = i; parts.Add(m => { for (var k = mine; k < Trees.Length; k += Share) Grow(m, Trees[k]); }); }
            return parts.ToArray();
        }

        // ---- the ground ----

        static void Patch(ArtMesh m, string look, int across, int along, float x0, float x1, float z0, float z1)
        {
            Vector3 P(float u, float v) { float x = Mathf.Lerp(x0, x1, u), z = Mathf.Lerp(z0, z1, v); return V(x, Land(x, z) - 0.025f, z); }
            m.Grid(look, across, along, P, (u, v) => { var p = P(u, v); return new Vector2(p.x * 0.9f + p.z * 0.3f, p.z * 0.9f - p.x * 0.3f); },
                p => V(Land(p.x - 0.2f, p.z) - Land(p.x + 0.2f, p.z), 0.4f, Land(p.x, p.z - 0.2f) - Land(p.x, p.z + 0.2f)).normalized,
                (u, v) => { var p = P(u, v); return new Vector4((Noise(p.x * 0.5f, p.z * 0.5f, 7) - 0.5f) * 0.5f, 0f, 0f, 0f); });
        }

        void Lie(ArtMesh m)
        {
            m.Zone("land");
            Patch(m, "ot-ground", 110, 120, West, East, South, North);
        }

        /// The green wedge of field behind the trunks on the left.
        static bool Meadow(float x, float z)
        {
            if (z < 7f) return false;
            var c = Seen(x, z);
            return c.x > 255f && c.x < 695f && c.y > 290f + (c.x - 255f) * 0.32f && c.y < 388f + (c.x - 255f) * 0.24f || c.x < 175f && c.y < 372f && c.y > 300f && z > 12f;
        }

        protected override Rect? Field => new Rect(-9f, 7f, 10f, 14f);
        protected override ArtGrass.Colors FieldColors => new ArtGrass.Colors { deep = "#14501c", leaf = "#1f7a2a", light = "#5ca040", dry = "#a4b444", shine = "#b4dc88" };
        protected override ArtGrass.Spot Grown(float x, float z)
        {
            var spot = new ArtGrass.Spot { height = Land(x, z) };
            if (!Meadow(x, z)) return spot;
            spot.tall = Mathf.Lerp(0.14f, 0.24f, Noise(x * 0.5f, z * 0.5f, 24));
            spot.lie = ArtGrass.Combed(x, z, Vector2.zero, 58) * 0.6f;
            return spot;
        }

        /// Where the canvas has much of one paint: a middle, how far it reaches to the sides and up and down, and which.
        static readonly (float x, float y, float wide, float tall, int kind)[] Pools =
        {
            (120f, 510f, 170f, 60f, 3), (560f, 600f, 280f, 90f, 0), (180f, 760f, 200f, 60f, 0), (1020f, 730f, 170f, 110f, 0), (1090f, 850f, 120f, 40f, 0), (330f, 890f, 160f, 60f, 2), (560f, 790f, 130f, 60f, 2), (800f, 730f, 170f, 60f, 1),
            (960f, 620f, 190f, 60f, 3), (450f, 930f, 270f, 60f, 3), (120f, 960f, 160f, 80f, 3), (1350f, 1010f, 200f, 90f, 3), (1240f, 640f, 150f, 50f, 1), (620f, 500f, 90f, 50f, 1), (1130f, 1080f, 180f, 60f, 1), (720f, 830f, 130f, 50f, 4), (1180f, 880f, 90f, 40f, 4),
            (200f, 1050f, 200f, 60f, 5), (640f, 1090f, 200f, 50f, 5), (850f, 960f, 180f, 60f, 0), (430f, 1070f, 180f, 50f, 0), (1420f, 900f, 90f, 60f, 5),
        };
        static readonly string[] Paints = { "ot-rust", "ot-mint", "ot-lemon", "ot-blue", "ot-white", "ot-green", "ot-sand" };

        static string Laid(float x, float z, float pick, float other)
        {
            // Under the light trees lies a blue shade, as he has it.
            var plain = pick < 0.17f ? 0 : pick < 0.48f ? 1 : pick < 0.62f ? 2 : pick < 0.73f ? 3 : pick < 0.84f ? 4 : pick < 0.90f ? 5 : 6;
            if (z > 2f)
            {
                var c = Seen(x, z);
                foreach (var p in Pools)
                {
                    float a = (c.x - p.x) / p.wide, b = (c.y - p.y) / p.tall;
                    if (a * a + b * b < 1f && other < 0.50f) return Paints[p.kind];
                }
            }
            else
            {
                var n = Noise(x * 0.28f, z * 0.28f, 34);
                if (other < 0.5f) return Paints[n < 0.34f ? 0 : n < 0.5f ? 1 : n < 0.62f ? 3 : 2];
            }
            return Paints[plain];
        }

        void Dabs(ArtMesh m, int part)
        {
            m.Zone("soft strokes");
            var random = new System.Random(700 + part);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            for (var k = 0; k < ArtLevel.Of(11000); k++)
            {
                // Closest together where he looks.
                var close = k % 2 == 0;
                float z = close ? R(1.0f, 15f) : R(South + 6f, 30f), x = close ? R(-0.62f, 0.62f) * (z + 1.5f) : R(-19f, 21f);
                if (Meadow(x, z))
                {
                    Foliage.Dab(m, R(0f, 1f) < 0.7f ? "ot-meadow" : "ot-meadowlight", Land, x, z, W(1f, R(-0.2f, 0.2f)).normalized, R(0.3f, 0.7f), R(0.08f, 0.15f), R(-0.2f, 0.2f), k, 0.014f);
                    continue;
                }
                // Along the slope, falling to the right, and rounder where the ground turns.
                var run = W(1f, -0.10f - 0.10f * Mathf.Sin(z * 0.5f + x * 0.3f) + R(-0.14f, 0.14f)).normalized;
                Foliage.Dab(m, Laid(x, z, R(0f, 1f), R(0f, 1f)), Land, x, z, run, R(0.16f, 0.40f) * (close ? 1f : 1.7f), R(0.045f, 0.085f) * (close ? 1f : 1.8f), R(-0.22f, 0.32f), k, R(0.010f, 0.022f));
            }
        }

        /// White stones along the edge of the field.
        void Stones(ArtMesh m)
        {
            m.Zone("land");
            foreach (var (px, py) in new[] { (305f, 380f), (322f, 384f), (340f, 384f), (358f, 390f), (376f, 398f), (392f, 408f), (470f, 438f), (488f, 442f), (506f, 446f), (524f, 454f), (542f, 456f) })
            {
                var p = Under(px, py);
                m.Ball("ot-white", p + Vector3.up * 0.06f, V(0.085f, 0.065f, 0.07f), (int)px, 0.35f, false, 7, 10);
            }
            for (var k = 0; k < 46; k++)
            {
                float x = Mathf.Lerp(-14f, 16f, Hash(k, 1, 81)), z = Mathf.Lerp(-14f, 23f, Hash(k, 2, 81));
                if (z > 1f && Mathf.Abs(x) < z * 0.55f) continue;
                m.Ball(k % 3 == 0 ? "ot-white" : "ot-stone", V(x, Land(x, z) + 0.02f, z), V(0.07f, 0.045f, 0.06f) * Mathf.Lerp(0.6f, 1.8f, Hash(k, 3, 81)), k, 0.35f, false, 6, 9);
            }
        }

        void Poppies(ArtMesh m)
        {
            m.Zone("soft flowers");
            void One(Vector3 foot, float high, float big, int n)
            {
                var head = foot + V(0.02f * Mathf.Sin(n), high, 0f);
                m.Limb("ot-ink", foot, head, 0.0045f, 0.0038f, V(0.012f, 0f, 0f), 5);
                for (var k = 0; k < 4; k++)
                {
                    float a = k * 1.5708f + n;
                    Vector3 o = V(Mathf.Cos(a), 0f, Mathf.Sin(a)), s = V(-o.z, 0f, o.x);
                    m.Grid("ot-poppy", 4, 4, (u, v) => head + o * (big * v * 0.9f) + s * ((u - 0.5f) * 1.7f * big * Mathf.Sin(Mathf.Lerp(0.3f, 2.3f, v))) + Vector3.up * (big * 0.75f * v * v), (u, v) => new Vector2(v * 0.1f, u * 0.1f + k), p => V(0f, 1f, 0f) - o * 0.4f, (u, v) => new Vector4((Hash(n, k, 72) - 0.5f) * 0.4f, 0f, 0f, 0f));
                }
                m.Ball("ot-ink", head + Vector3.up * big * 0.12f, Vector3.one * big * 0.24f, n, 0f, false, 5, 8);
                // Two thick leaves in yellow green, open like a book, as on the canvas.
                foreach (var side in new[] { -1f, 1f })
                    m.Grid("ot-leaf", 6, 3, (u, v) => foot + V(side * 0.17f * u, 0.015f + 0.16f * u * (1.5f - u), (v - 0.5f) * 0.075f * Mathf.Sin(Mathf.Lerp(0.4f, 2.9f, u))), (u, v) => new Vector2(u * 0.3f, v * 0.1f + n), p => Vector3.up, (u, v) => new Vector4(0.1f * side, 0f, 0f, 0f));
            }
            var n = 0;
            foreach (var (px, py, high, big) in new[] { (1182f, 750f, 0.24f, 0.052f), (1245f, 745f, 0.17f, 0.050f), (1358f, 935f, 0.30f, 0.058f), (695f, 545f, 0.34f, 0.075f), (715f, 548f, 0.38f, 0.075f), (712f, 598f, 0.22f, 0.07f), (765f, 606f, 0.20f, 0.07f), (985f, 610f, 0.16f, 0.07f), (1025f, 612f, 0.18f, 0.07f), (1172f, 540f, 0.30f, 0.08f), (1188f, 520f, 0.34f, 0.08f) })
                One(Under(px, py), high, big * 1.2f, n++);
            for (var k = 0; k < ArtLevel.Of(70); k++)
            {
                float x = Mathf.Lerp(-14f, 16f, Hash(k, 1, 82)), z = Mathf.Lerp(-14f, 23f, Hash(k, 2, 82));
                if (z > 1f && Mathf.Abs(x) < z * 0.55f || Noise(x * 0.3f, z * 0.3f, 83) < 0.5f) continue;
                One(V(x, Land(x, z), z), Mathf.Lerp(0.18f, 0.32f, Hash(k, 3, 82)), 0.05f, n++);
            }
        }

        /// Thin dry grass between the dabs, which moves.
        void Tufts(ArtMesh m)
        {
            m.Zone("soft tufts");
            for (var k = 0; k < ArtLevel.Of(900); k++)
            {
                float z = k % 2 == 0 ? Mathf.Lerp(1.6f, 14f, Hash(k, 1, 84)) : Mathf.Lerp(-14f, 24f, Hash(k, 1, 84)), x = k % 2 == 0 ? Mathf.Lerp(-0.6f, 0.6f, Hash(k, 2, 84)) * (z + 1f) : Mathf.Lerp(-15f, 17f, Hash(k, 2, 84));
                if (Noise(x * 0.7f, z * 0.7f, 85) < 0.52f && !Meadow(x, z)) continue;
                for (var j = 0; j < 5; j++) Blade(m, j % 3 == 0 ? "ot-dry" : "ot-tuft", V(x + 0.05f * Mathf.Sin(j * 2f), Land(x, z) - 0.01f, z + 0.05f * Mathf.Cos(j * 2f)), Mathf.Lerp(0.10f, 0.22f, Hash(k, j, 86)), 0.008f, j * 1.256f + k, 0.45f, (Hash(k, j, 87) - 0.5f) * 0.4f);
            }
        }

        // ---- a tree ----

        void Grow(ArtMesh m, Olive t)
        {
            var near = W(t.foot.x, t.foot.z).magnitude < 14f;
            m.Zone("land");
            var way = t.trunk;
            if (way == null)
            {
                // It turns as it rises, now to one side and now to the other.
                way = new Vector3[8];
                for (var i = 0; i < 8; i++)
                {
                    float u = i / 7f, a = t.seed + i * 1.9f, off = 0.20f * Mathf.Sin(u * 3.1f + 0.2f);
                    way[i] = t.foot + V(Mathf.Cos(a) * off + 0.25f * u * Mathf.Sin(t.seed), -0.12f + u * (t.low + 0.35f * (t.high - t.low)), Mathf.Sin(a) * off);
                }
            }
            Bark(m, way, t.thick, near);
            var tips = new List<Vector3> { way[way.Length - 1] };
            if (t.second != null) { Bark(m, t.second, t.thick * 0.62f, near); tips.Add(t.second[t.second.Length - 1]); }
            var from = way[way.Length - 3];
            for (var k = 0; k < 4; k++)
            {
                float a = t.seed + k * 1.7f;
                var to = from + V(Mathf.Cos(a) * t.wide * 0.55f, 0.30f * (t.high - t.low) + 0.15f * Mathf.Sin(a * 2f), Mathf.Sin(a) * t.wide * 0.55f);
                var bend = (from + to) * 0.5f + V(0.18f * Mathf.Sin(a * 3f), -0.10f, 0.18f * Mathf.Cos(a * 3f));
                Bark(m, new[] { from, bend, to }, t.thick * 0.45f, false);
                tips.Add(to);
            }
            // The crown: many small round masses with the sky between them, and leaves in curls around each.
            m.Zone("soft crowns");
            var middle = V(0f, 0f, 0f);
            foreach (var p in tips) middle += p / tips.Count;
            var half = (t.high - t.low) * 0.5f;
            middle.y = t.foot.y + t.low + half;
            var lobes = new List<Foliage.Lobe>();
            foreach (var p in tips) lobes.Add(new Foliage.Lobe(V(p.x, Mathf.Clamp(p.y, t.foot.y + t.low + 0.25f, t.foot.y + t.high - 0.2f), p.z), V(0.36f, 0.28f, 0.36f)));
            for (var k = 0; k < 20; k++)
            {
                float a = k * 2.399963f + t.seed, up = Mathf.Lerp(-0.85f, 0.95f, (k + 0.5f) / 20f), r = Mathf.Sqrt(1.05f - up * up) * Mathf.Lerp(0.55f, 1f, Hash(k, t.seed, 42));
                var big = Mathf.Lerp(0.24f, 0.42f, Hash(k, t.seed, 41)) * (t.kind == 1 ? 1.2f : 1f);
                lobes.Add(new Foliage.Lobe(middle + V(Mathf.Cos(a) * r * t.wide * 0.82f, up * (half - 0.2f), Mathf.Sin(a) * r * t.wide * 0.82f), V(big, big * 0.80f, big)));
            }
            var with = t.kind == 0
                ? new[] { new Foliage.Touch("ot-pale", 0.34f), new Foliage.Touch("ot-skyblue", 0.24f), new Foliage.Touch("ot-gray", 0.24f), new Foliage.Touch("ot-lime", 0.10f), new Foliage.Touch("ot-navy", 0.08f) }
                : t.kind == 1
                    ? new[] { new Foliage.Touch("ot-navy", 0.30f), new Foliage.Touch("ot-cobalt", 0.28f), new Foliage.Touch("ot-green", 0.18f), new Foliage.Touch("ot-gray", 0.14f), new Foliage.Touch("ot-ink", 0.10f) }
                    : new[] { new Foliage.Touch("ot-gray", 0.40f), new Foliage.Touch("ot-pale", 0.20f), new Foliage.Touch("ot-green", 0.16f), new Foliage.Touch("ot-lime", 0.12f), new Foliage.Touch("ot-ink", 0.12f) };
            // Round and round each mass, all one way, so that a crown turns like his skies.
            var turn = t.seed % 2 == 0 ? 1f : -1f;
            Foliage.Crown(m, lobes, t.kind == 1 ? "ot-heartblue" : t.kind == 0 ? "ot-heartpale" : "ot-heart", with, near ? 8200 : 2300, near ? W(0.09f, 0.24f) : W(0.18f, 0.42f), near ? 0.036f : 0.075f,
                o => Vector3.Cross(o, Vector3.forward) * turn + Vector3.up * 0.12f, 0.16f, 0.45f, t.seed, t.kind == 1 ? 0.80f : 0.62f);
        }

        /// A trunk along a line, with a rounder line drawn through it, ochre with black grooves down its sides.
        static void Bark(ArtMesh m, Vector3[] way, float thick, bool lined)
        {
            var steps = (way.Length - 1) * (lined ? 5 : 3);
            Vector3 On(float t)
            {
                var i = Mathf.Min((int)t, way.Length - 2);
                var u = t - i;
                Vector3 a = way[Mathf.Max(i - 1, 0)], b = way[i], c = way[i + 1], d = way[Mathf.Min(i + 2, way.Length - 1)];
                return 0.5f * (2f * b + (c - a) * u + (2f * a - 5f * b + 4f * c - d) * u * u + (3f * b - 3f * c + d - a) * u * u * u);
            }
            float Thick(float t) { var u = t / (way.Length - 1); return thick * Mathf.Lerp(1.05f, 0.36f, u) * (1f + 0.45f * Mathf.Exp(-u * 14f)) * (1f + 0.10f * Mathf.Sin(t * 5f)); }
            for (var i = 0; i < steps; i++)
            {
                float a = i * (way.Length - 1f) / steps, b = (i + 1f) * (way.Length - 1f) / steps;
                Vector3 p = On(a), q = On(b);
                m.Limb("ot-bark", p, q, Thick(a), Thick(b), Vector3.zero, 9);
                m.Ball("ot-bark", q, Vector3.one * Thick(b) * 0.97f, 0, 0f, false, 6, 9);
                if (!lined) continue;
                var along = (q - p).normalized;
                var side = Vector3.Cross(along, Vector3.forward).normalized;
                var front = Vector3.Cross(side, along);
                for (var k = 0; k < 4; k++)
                {
                    float g = k * 1.5708f + 0.5f + a * 0.55f, h = k * 1.5708f + 0.5f + b * 0.55f;
                    Vector3 o = side * Mathf.Cos(g) + front * Mathf.Sin(g), w = side * Mathf.Cos(h) + front * Mathf.Sin(h);
                    m.Limb(k % 2 == 0 ? "ot-ink" : k == 1 ? "ot-barklight" : "ot-barkred", p + o * Thick(a) * 1.07f - along * 0.012f, q + w * Thick(b) * 1.07f + along * 0.012f, thick * 0.18f, thick * 0.18f, Vector3.zero, 5);
                }
            }
        }

        // ---- beyond the grove ----

        /// A low wall of loose stones behind him, where the grove ends.
        void OldWall(ArtMesh m)
        {
            m.Zone("land");
            for (var row = 0; row < 4; row++)
                for (var k = 0; k < 74; k++)
                {
                    float x = -18f + k * 0.52f + (row % 2) * 0.26f, big = Mathf.Lerp(0.8f, 1.15f, Hash(k, row, 61));
                    if (row == 3 && Hash(k, 5, 61) < 0.3f) continue;
                    m.Ball(Hash(k, row, 62) < 0.3f ? "ot-white" : Hash(k, row, 62) < 0.6f ? "ot-stone" : "ot-stoneblue", V(x, Land(x, WallAt) + 0.10f + row * 0.20f, WallAt + 0.06f * (Hash(k, row, 63) - 0.5f)), V(0.29f, 0.125f, 0.21f) * big, k * 7 + row, 0.22f, false, 6, 9);
                }
        }

        /// The small blue mountains of the south, low over the crowns.
        void Hills(ArtMesh m)
        {
            m.Zone("far hills");
            void Ridge(string look, float far, float high, int seed)
            {
                Vector3 P(float u, float v)
                {
                    float a = u * 6.2832f, top = high * (0.35f + 0.65f * Noise(Mathf.Cos(a) * 3f + 5f, Mathf.Sin(a) * 3f + 5f, seed)) + high * 0.22f * Noise(Mathf.Cos(a) * 11f + 20f, Mathf.Sin(a) * 11f + 20f, seed + 1);
                    return V(Mathf.Cos(a) * far * (1f + 0.12f * v), Mathf.Lerp(-6f, top, v), Mathf.Sin(a) * far * (1f + 0.12f * v));
                }
                m.Grid(look, 220, 6, P, (u, v) => new Vector2(u * 90f, v * 5f), p => V(-p.x, 60f, -p.z).normalized, (u, v) => new Vector4((Noise(u * 160f, v * 3f, seed + 2) - 0.5f) * 0.7f, 0f, 0f, 0f));
            }
            m.Zone("soft trees");
            for (var k = 0; k < 74; k++)
            {
                float a = k * 0.0849f, far = 41f + 15f * Hash(k, 1, 71), x = Mathf.Cos(a) * far, z = 9f + Mathf.Sin(a) * far, y = Land(x, z);
                m.Limb("ot-bark", V(x, y - 0.2f, z), V(x + 0.3f, y + 1.7f, z), 0.16f, 0.10f, V(0.2f, 0f, 0f), 6);
                Foliage.Crown(m, Foliage.Heap(V(x, y + 2.5f, z), V(2.7f, 1.3f, 2.4f), 6, k), "ot-heart", new[] { new Foliage.Touch("ot-gray", 0.5f), new Foliage.Touch("ot-pale", 0.3f), new Foliage.Touch("ot-navy", 0.2f) }, 420, W(0.35f, 0.75f), 0.14f, o => Vector3.Cross(o, Vector3.forward) + Vector3.up * 0.2f, 0.2f, 0.5f, k + 400);
            }
            // Low olives grown wild close the far side, so that gray green shows between the trunks as it does on his canvas.
            for (var k = 0; k < 24; k++)
            {
                float x = -24f + k * 2.1f + Hash(k, 2, 72), z = 27f + 4f * Hash(k, 3, 72), big = Mathf.Lerp(0.8f, 1.25f, Hash(k, 4, 72));
                Foliage.Crown(m, Foliage.Heap(V(x, Land(x, z) + 0.9f * big, z), V(1.9f, 1.25f, 1.4f) * big, 6, k + 90), "ot-heart", new[] { new Foliage.Touch("ot-gray", 0.5f), new Foliage.Touch("ot-pale", 0.24f), new Foliage.Touch("ot-green", 0.14f), new Foliage.Touch("ot-navy", 0.12f) }, 700, W(0.25f, 0.55f), 0.10f, o => Vector3.Cross(o, Vector3.forward) + Vector3.up * 0.2f, 0.2f, 0.5f, k + 500);
            }
            m.Zone("far hills");
            Ridge("ot-hillfar", 520f, 74f, 51);
            Ridge("ot-hill", 330f, 34f, 54);
        }

        void Around(ArtMesh m)
        {
            m.Zone("land around");
            Patch(m, "ot-ground", 14, 20, -340f, West, South, North);
            Patch(m, "ot-ground", 14, 20, East, 340f, South, North);
            Patch(m, "ot-ground", 40, 14, -340f, 340f, North, 340f);
            Patch(m, "ot-ground", 40, 14, -340f, 340f, -340f, South);
        }
    }
}
