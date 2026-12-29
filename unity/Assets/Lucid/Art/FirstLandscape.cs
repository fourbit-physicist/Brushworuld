using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Art
{
    /// The first drawing Leonardo dated, of August 5, 1473: a sheet of paper as wide as two hands, and here the land that is
    /// on it. It stands first as he left it, in brown ink on paper, with his own writing in the sky. Rest the eyes on the
    /// falling water and the day comes out of it: color runs down the valley, over the plain and up into the sky.
    ///
    /// x is to the right, z into the drawing, and the brink he looks over is at nothing. Everything is where the sheet has it,
    /// seen from that brink with the far edge of the plain level with the eye. How far away each thing is, is ours: the foot
    /// of the fall 62 m, the castle 228 m. A path leads down to the pool and in behind the water.
    public sealed partial class FirstLandscape : LeonardoPlace
    {
        public const string SceneId = "first-landscape";
        const float Pool = -19.6f, Plain = -80f, Round = 262f, Lip = -6.0f;
        static readonly Vector3 light = new Vector3(-0.58f, 0.66f, -0.48f).normalized;
        /// Where the water comes down.
        public static readonly Vector3 Foot = new Vector3(9f, Pool, 62.6f);
        static readonly Vector3 Castle = new Vector3(-94f, -28.5f, 208f);

        protected override string Paint => "fl-";
        protected override string SkyLook => "ls-sky";
        protected override string FloorLook => "fl-turf";
        protected override string ShadeLook => "ls-shade";
        protected override Vector3 Light => light;
        protected override ArtShade.Piece[] Shaded => new[]
        {
            new ArtShade.Piece { middle = V(4f, -8f, 28f), reach = 46f, deep = 160f },
            new ArtShade.Piece { middle = V(-10f, -30f, 110f), reach = 230f, deep = 700f },
            new ArtShade.Piece { middle = V(6f, 0f, 32f), reach = 52f, deep = 90f },
        };

        public override void Ambient(out Color sky, out Color equator, out Color ground)
        {
            sky = new Color(0.46f, 0.50f, 0.54f);
            equator = new Color(0.44f, 0.42f, 0.36f);
            ground = new Color(0.24f, 0.22f, 0.15f);
        }

        // ---- the shape of the land ----

        // Each is x, z and height, read off the sheet: how far aside and how far down it lies there, times how far away it is taken to be.
        static readonly Plate low = new Plate(Plate.Points(
            "0,0,0 3,0,0 -4,0,.2 0,-8,.6 -10,-5,1.4 10,-5,.8 0,2.4,-.1 1,7,-3.2 -1,13,-8 -2,21,-13 1,29,-16.8 4,37,-19.2 9,44,-20.4 8,52,-21 14,54,-20.6 3,55,-20.3 9,61,-20.2 9,66,-18.6 5,70,-18.5 13,70,-18.5 " +
            "12,6,-1.6 20,12,-2.4 26,22,-5.5 23,34,-12 20,44,-18.6 33,30,-4.6 46,34,-1.8 60,28,0 60,8,3 90,30,3 120,10,9 250,-10,16 " +
            "-6,7,-.7 -12,14,-2.6 -13,30,-10.2 -10,42,-15.5 -8,48,-18.6 -22,10,1.4 -30,50,-9 -40,20,3 -26,34,-6 -36,80,-24 -34,110,-36 -56,150,-37 -74,185,-32 -94,208,-28.5 -110,225,-31 -130,190,-26 -100,130,-21 -80,80,-11 -64,205,-62 -70,240,-72 " +
            "-6,56,-19.9 -9,68,-25 -13,95,-42 -18,125,-60 -26,165,-74 -20,200,-79 20,130,-58 40,180,-74 40,240,-80 0,260,-80 -40,262,-80 " +
            "60,62,-17 110,80,-18 200,110,-20 90,160,-50 180,190,-70 24,78,-21 " +
            "0,-30,5 0,-80,15 0,-160,26 -60,0,7 -160,20,6 -200,100,-14 -200,180,-40 -160,-100,24 160,-90,24 -250,0,8 240,-120,28 -190,-190,30 190,-190,30"));
        static readonly Plate high = new Plate(Plate.Points(
            "50,38,-1.4 60,28,.1 90,30,3.1 120,10,9.1 250,-10,16.2 44,41,-2 36,43,-3 29,47,-3.8 23,53,-4.6 17,59,-5.4 13,63,-5.8 9,64,-6.2 4,64.5,-5.6 -1,63.5,-4.6 -3.5,67,-4.6 -3,76,-4.6 -1,92,-5 3,120,-10 14,165,-24 30,215,-40 " +
            "9,80,-5.2 10,100,-3 19,112,2 29,112,10.5 44,112,16 62,112,20 100,115,25 62,80,8 40,72,1 90,70,11 150,70,20 200,100,26 200,150,20 120,190,8 60,230,-20 26,86,-.6 30,60,-2.5 40,55,-1.5"));

        /// The brow of the cliff, from the right bank around to where it falls away to the plain, and as many points far behind it.
        static readonly Vector2[] brow = { W(50f, 38f), W(44f, 41f), W(36f, 43f), W(29f, 47f), W(23f, 53f), W(17f, 59f), W(13f, 63f), W(9f, 64f), W(4f, 64.5f), W(-1f, 63.5f), W(-3.5f, 67f), W(-3f, 76f), W(-1f, 92f), W(3f, 120f), W(14f, 165f), W(30f, 215f) };
        static readonly Vector2[] behind = { W(256f, -12f), W(256f, 0f), W(256f, 20f), W(254f, 45f), W(248f, 70f), W(240f, 95f), W(230f, 118f), W(218f, 138f), W(205f, 155f), W(190f, 172f), W(172f, 188f), W(155f, 200f), W(135f, 212f), W(112f, 224f), W(88f, 235f), W(62f, 242f) };

        static Vector2 Along(Vector2[] line, float u)
        {
            var f = Mathf.Clamp(u, 0f, 0.99999f) * (line.Length - 1);
            int i = (int)f, last = line.Length - 1;
            Vector2 a = line[Mathf.Max(i - 1, 0)], b = line[i], c = line[i + 1], d = line[Mathf.Min(i + 2, last)];
            var s = f - i;
            return 0.5f * (2f * b + (c - a) * s + (2f * a - 5f * b + 4f * c - d) * s * s + (3f * b - a - 3f * c + d) * s * s * s);
        }

        static bool Atop(float x, float z)
        {
            var in_ = false;
            int n = brow.Length, all = n * 2;
            Vector2 P(int i) => i < n ? brow[i] : behind[all - 1 - i];
            for (int i = 0, j = all - 1; i < all; j = i++)
            {
                Vector2 a = P(i), b = P(j);
                if (a.y > z != b.y > z && x < (b.x - a.x) * (z - a.y) / (b.y - a.y) + a.x) in_ = !in_;
            }
            return in_;
        }

        /// The way down: from the brink along the right bank, back across the slope to the pool, and around it behind the water.
        static readonly Vector3[] way =
        {
            V(2.5f, -0.05f, 1.2f), V(8.5f, -1.5f, 6f), V(14.5f, -4.0f, 12.5f), V(16.5f, -7.4f, 20f), V(12f, -11.2f, 27f), V(5f, -14.6f, 32f), V(-1.5f, -17.4f, 38f), V(-3.2f, -19.0f, 45f), V(-3.0f, -19.25f, 52f), V(-0.5f, -19.2f, 58f), V(3.0f, -18.9f, 63.2f), V(6.5f, -18.6f, 65.6f), V(9f, -18.55f, 67f),
        };

        public static IReadOnlyList<Vector3> Way => way;

        static float OnWay(float x, float z, out float y)
        {
            // Each leg counts for as much as it is near, so that nothing jumps in the bends where two are as near as each other.
            float best = 1e9f, all = 0f;
            y = 0f;
            for (var i = 1; i < way.Length; i++)
            {
                Vector3 a = way[i - 1], d = way[i] - a;
                float t = Mathf.Clamp01(((x - a.x) * d.x + (z - a.z) * d.z) / (d.x * d.x + d.z * d.z)), px = a.x + d.x * t - x, pz = a.z + d.z * t - z, far = px * px + pz * pz;
                best = Mathf.Min(best, far);
                var w = 1f / ((far + 0.06f) * (far + 0.06f));
                y += (a.y + d.y * t) * w;
                all += w;
            }
            y /= all;
            return Mathf.Sqrt(best);
        }

        static float Relief(float x, float z, int seed)
        {
            float sum = 0f, much = 1f, wide = 1f;
            for (var k = 0; k < 5; k++) { sum += (1f - Mathf.Abs(2f * Noise(x * wide, z * wide, seed + k) - 1f)) * much; much *= 0.48f; wide *= 2.05f; }
            return sum / 1.95f;
        }

        static float Hill(float x, float z, float cx, float cz, float wx, float wz) => Mathf.Exp(-(x - cx) * (x - cx) / (wx * wx) - (z - cz) * (z - cz) / (wz * wz));

        /// Beyond the valley: the plain he looked over, the hill with a stronghold on it, and the mountains whose outlines he drew
        /// with two or three lines. Behind one's back the ridge itself.
        static float Beyond(float x, float z)
        {
            var r = Mathf.Max(Mathf.Sqrt(x * x + z * z), 1f);
            float aside = x / Mathf.Max(z, 0.35f * r);
            var y = Mathf.Lerp(Plain, 26f, Smooth(0.10f, -0.30f, z / r)) + 1.2f * (Noise(x * 0.01f, z * 0.01f, 21) - 0.5f);
            if (z < 0f) return y;
            y += 62f * Hill(x, z, -232f, 1480f, 90f, 150f) + 10f * Hill(x, z, -232f, 1480f, 22f, 40f);
            y += 58f * Hill(x, z, -40f, 1300f, 130f, 160f) * (0.8f + 0.4f * Relief(x * 0.006f, z * 0.006f, 31));
            var peaks = 60f * Mathf.Exp(-Mathf.Pow((aside + 0.13f) / 0.075f, 2f)) + 120f * Mathf.Exp(-Mathf.Pow((aside - 0.02f) / 0.10f, 2f)) + 95f * Mathf.Exp(-Mathf.Pow((aside - 0.20f) / 0.12f, 2f)) + 22f * Smooth(-0.15f, -0.30f, aside) + 110f * Smooth(0.3f, 0.6f, aside);
            y += Smooth(1750f, 2250f, z + Mathf.Abs(x) * 0.3f) * (peaks + 80f) * (0.72f + 0.45f * Relief(x * 0.0024f, z * 0.0024f, 9));
            return y;
        }

        /// The ground below the cliff, which also goes on under it.
        static float Under(float x, float z)
        {
            var r = Mathf.Sqrt(x * x + z * z);
            if (r > Round + 60f) return Beyond(x, z);
            var y = low.At(x, z);
            // Small rises and hollows, that die away where one walks.
            var off = OnWay(x, z, out var on);
            var calm = Smooth(1.4f, 6f, off) * Smooth(3f, 9f, r);
            y += calm * (1.5f * (Noise(x * 0.11f, z * 0.11f, 3) - 0.5f) + 0.5f * (Noise(x * 0.42f, z * 0.42f, 4) - 0.5f)) * Smooth(-22f, -17f, y + 1.5f * Smooth(9f, 16f, Mathf.Sqrt((x - 8f) * (x - 8f) + (z - 52f) * (z - 52f))));
            if (off < 4.2f) y = Mathf.Lerp(on, y, Smooth(0.9f, 4.2f, off));
            return r < Round ? y : Mathf.Lerp(y, Beyond(x, z), Smooth(Round, Round + 60f, r));
        }

        static float Over(float x, float z)
        {
            var y = high.At(x, z);
            // The stream has cut itself a bed.
            float bed = 9f + 3.5f * Mathf.Sin((z - 64f) * 0.09f), off = Mathf.Abs(x - bed);
            y += 1.1f * (Noise(x * 0.10f, z * 0.10f, 6) - 0.5f) * Smooth(2f, 8f, off) * Smooth(60f, 72f, z + Mathf.Max(0f, x - 14f));
            return y - 0.75f * Smooth(3.6f, 1.6f, off) * Smooth(140f, 110f, z);
        }

        // Behind the water: how wide and how high the hollow in the rock is.
        const float CaveX = 8.8f, CaveHalf = 4.7f, CaveHigh = 4.6f, CaveDeep = 7.2f, CaveMouth = 64.1f;
        static bool Hollow(float x, float z)
        {
            if (z < CaveMouth - 1.2f || z > CaveMouth + CaveDeep) return false;
            var half = CaveHalf * Mathf.Sqrt(Mathf.Clamp01(1f - Mathf.Pow(Mathf.Max(0f, z - CaveMouth) / CaveDeep, 2.2f)));
            return Mathf.Abs(x - CaveX) < half;
        }

        public override float Ground(float x, float z) => !Hollow(x, z) && Atop(x, z) ? Over(x, z) : Under(x, z);
        protected override bool Walkable(float x, float z) => Open(x, z);

        /// For a test as well: whether someone can stand there.
        public bool Open(float x, float z)
        {
            foreach (var p in inWay) if ((x - p.x) * (x - p.x) + (z - p.y) * (z - p.y) < p.z * p.z) return false;
            var off = OnWay(x, z, out _);
            if (off < 1.0f) return true;
            if (z > CaveMouth - 1.4f && Mathf.Abs(x - CaveX) < 8f && z < CaveMouth + CaveDeep + 2f)
                return Hollow(x, z) && Hollow(x + 0.45f, z) && Hollow(x - 0.45f, z) && Hollow(x, z + 0.45f);
            if (x < -34f || x > 58f || z < -22f || z > 84f) return false;
            var atop = Atop(x, z);
            // Nobody comes nearer to the brow of the cliff than an arm's length, from above or from below.
            foreach (var d in new[] { W(1f, 0f), W(-1f, 0f), W(0f, 1f), W(0f, -1f) })
                if (Atop(x + d.x, z + d.y) != atop && Mathf.Abs(Over(x + d.x, z + d.y) - Under(x + d.x, z + d.y)) > 0.7f) return false;
            float y = Ground(x, z), sx = Ground(x + 0.35f, z) - Ground(x - 0.35f, z), sz = Ground(x, z + 0.35f) - Ground(x, z - 0.35f);
            if (sx * sx + sz * sz > 0.72f * 0.72f * 0.49f * 1.0f) return false;
            // One can wade, to the knee.
            if (!atop && y < Pool - 0.45f) return false;
            return !(atop && Mathf.Abs(x - 9f - 3.5f * Mathf.Sin((z - 64f) * 0.09f)) < 1.2f);
        }

        // ---- before it is drawn ----

        struct Tree { public Vector3 at; public float high; public int kind, seed; }
        readonly List<Tree> trees = new List<Tree>();
        readonly List<Vector3> inWay = new List<Vector3>();
        struct Rock { public Vector3 at, size; public int seed; }
        readonly List<Rock> rocks = new List<Rock>();

        protected override void Lay(ArtScene s)
        {
            trees.Clear();
            inWay.Clear();
            rocks.Clear();
            void Plant(float x, float z, float tall, int kind, int seed)
            {
                trees.Add(new Tree { at = V(x, Ground(x, z), z), high = tall, kind = kind, seed = seed });
                if (x * x + z * z < 95f * 95f) inWay.Add(V(x, z, 0.45f));
            }
            // Those he drew one by one: the tall ones on the left bank, one alone on the right, and those on the brow of the cliff.
            Plant(-6.6f, 12.2f, 3.5f, 1, 1); Plant(-5.6f, 13.6f, 3.9f, 1, 2); Plant(-7.6f, 14.4f, 3.7f, 1, 3); Plant(-8.7f, 13.0f, 3.4f, 1, 4); Plant(-6.7f, 15.8f, 3.6f, 1, 5);
            Plant(17.6f, 8.6f, 3.8f, 1, 6); Plant(22.5f, 14.6f, 4.4f, 0, 7);
            Plant(13.2f, 71.5f, 5.6f, 0, 8); Plant(16.4f, 72f, 5.4f, 0, 9); Plant(2.6f, 69f, 5.0f, 0, 10); Plant(0.2f, 71f, 4.6f, 0, 11); Plant(19.6f, 75f, 6.4f, 0, 12); Plant(4.6f, 74f, 5.2f, 0, 13);
            for (var k = 0; k < ArtLevel.Of(1500); k++)
            {
                float a = Hash(k, 1, 61), b = Hash(k, 2, 61), x, z, thick = Hash(k, 3, 61);
                int kind;
                if (k % 5 < 2) { var u = 0.10f + 0.80f * a; Vector2 p = Vector2.Lerp(Along(brow, u), Along(behind, u), 0.03f + 0.62f * b * b); x = p.x; z = p.y; kind = k % 9 == 0 ? 1 : 0; }
                else if (k % 5 == 2) { x = Mathf.Lerp(-118f, -30f, a); z = Mathf.Lerp(70f, 230f, b); kind = 0; }
                else if (k % 5 == 3) { x = Mathf.Lerp(-40f, 30f, a); z = Mathf.Lerp(66f, 200f, b); kind = 0; }
                else { x = Mathf.Lerp(-150f, 150f, a); z = Mathf.Lerp(-130f, 60f, b); kind = k % 3 == 0 ? 1 : 0; }
                if (Noise(x * 0.045f, z * 0.045f, 62) < 0.42f + 0.10f * thick) continue;
                var r = Mathf.Sqrt(x * x + z * z);
                if (r < 24f && z > -18f || (x - 20f) * (x - 20f) + (z - 60f) * (z - 60f) < 64f || OnWay(x, z, out _) < 4.5f || z > 3f && z < 62f && x > -14f && x < 32f) continue;
                if (z > 40f && Mathf.Abs(x - 9f) < 5.5f && z < 100f || (V(x, 0f, z) - V(Castle.x, 0f, Castle.z)).magnitude < 13f) continue;
                Plant(x, z, Mathf.Lerp(3.6f, 7.0f, Hash(k, 4, 61)), kind, 100 + k);
            }
            // Stones: the sharp ones by the way out of the pool, and those that came down from the cliff.
            void Lie(float x, float z, float wide, float tall, int seed)
            {
                rocks.Add(new Rock { at = V(x, Under(x, z), z), size = V(wide, tall, wide * 0.85f), seed = seed });
                if (wide > 0.35f) inWay.Add(V(x, z, wide * 0.95f + 0.22f));
            }
            Lie(-7.4f, 58.6f, 0.9f, 3.4f, 1); Lie(-6.2f, 60.4f, 0.7f, 2.6f, 2); Lie(-8.8f, 57.0f, 0.8f, 2.2f, 3); Lie(-4.6f, 62.4f, 0.8f, 2.8f, 4); Lie(-9.4f, 60.4f, 0.7f, 3.0f, 5);
            Lie(14.6f, 60.2f, 1.3f, 1.6f, 6); Lie(16.4f, 57.0f, 1.0f, 1.1f, 7); Lie(12.6f, 61.6f, 0.8f, 1.0f, 8); Lie(5.2f, 59.8f, 0.7f, 1.0f, 9); Lie(17.6f, 53.4f, 1.2f, 1.3f, 10); Lie(1.6f, 46.4f, 0.55f, 0.8f, 11); Lie(4.2f, 43.0f, 0.8f, 0.8f, 12);
            for (var k = 0; k < 90; k++)
            {
                float a = Hash(k, 1, 63) * 6.283f, r = Mathf.Lerp(8.5f, 15f, Hash(k, 2, 63)), x = 7f + 1.15f * r * Mathf.Cos(a), z = 51f + r * Mathf.Sin(a);
                if (z > 62f || OnWay(x, z, out _) < 1.5f) continue;
                Lie(x, z, Mathf.Lerp(0.10f, 0.42f, Hash(k, 3, 63) * Hash(k, 4, 63)), Mathf.Lerp(0.08f, 0.34f, Hash(k, 5, 63)), 20 + k);
            }
        }

        protected override void Sky()
        {
            Shader.SetGlobalTexture("_ArtStrokes", Resources.Load<Texture2D>(ArtMaterials.Strokes));
            var writing = ArtMaterials.Get("fl-writing").GetTexture("_BaseMap");
            Shader.SetGlobalTexture("_LeoWriting", writing != null ? writing : Texture2D.blackTexture);
            Shader.SetGlobalVectorArray("_LeoAir", Pigments("#f0ead2", "#c2d2d4", "#5f8ab6", "#faf2e0"));
            Shader.SetGlobalVector("_LeoSide", root.TransformDirection(light));
            Shader.SetGlobalVector("_ArtMoonDir", root.TransformDirection(light));
            Shader.SetGlobalVector("_ArtMoonColor", new Color(1.0f, 0.92f, 0.74f).linear);
            Shader.SetGlobalVector("_ArtAir", new Color(0.27f, 0.31f, 0.34f).linear);
            var mist = ArtMaterials.Hex("#a2bccb").linear;
            Shader.SetGlobalVector("_ArtMist", new Vector4(mist.r, mist.g, mist.b, 0.00125f));
            Shader.SetGlobalVector("_ArtWind", new Vector4(0.6f, 0.3f, 0.30f, 0f));
            var shade = new Color(0.60f, 0.62f, 0.58f).linear;
            Shader.SetGlobalVector("_ArtDusk", new Vector4(shade.r, shade.g, shade.b, 1f));
            Shader.SetGlobalVector("_LeoPaper", ArtMaterials.Hex("#ddd0b4").linear);
            Shader.SetGlobalVectorArray("_LeoLine", Pigments("#8a5434", "#40261a"));
            Shader.SetGlobalVector("_LeoWrote", new Vector4(-0.398f, 0.140f, 0.150f, 0.0445f));
            var foot = root.TransformPoint(Foot);
            Shader.SetGlobalVector("_LeoFoot", new Vector4(foot.x, foot.y, foot.z, 3.4f));
            Drawn(0f);
            Look(root.TransformPoint(Vector3.up * eye));
        }

        /// How far the color has come, in meters from the falling water. At nothing it is all still a drawing.
        void Drawn(float far)
        {
            if (far <= 0f) far = -60f;
            var from = root.TransformPoint(Foot + Vector3.up * 7f);
            Shader.SetGlobalVector("_LeoInk", new Vector4(from.x, from.y, from.z, far));
            Shader.SetGlobalVector("_LeoInkTune", new Vector4(1f, Mathf.Lerp(1.2f, 26f, Smooth(0f, 160f, far)), 0f, 0f));
        }

        static void Look(Vector3 world) => Shader.SetGlobalVector("_LeoEye", world);

        // ---- drawing it ----

        protected override System.Action<ArtMesh>[] Parts(ArtScene s)
        {
            var all = new List<System.Action<ArtMesh>> { Near, Far_, Atop_, Cliff, Cave, Waters, Stones, Fields, Keep, Grass };
            const int Groups = 8;
            for (var g = 0; g < Groups; g++) { var n = g; all.Add(m => Wood(m, n, Groups)); }
            all.Add(m => Easel(m, s, "fl-wood", "picture-first-landscape", 1.15f, 0.79f));
            return all.ToArray();
        }

        static float Spread(float t, float from, float to) => t < 0f ? -from * Mathf.Pow(-t, 2.1f) : to * Mathf.Pow(t, 2.1f);

        /// How a stretch of ground is colored: grass where it lies, bare earth where it is steep and where people walk.
        Vector4 Soil(float x, float z, System.Func<float, float, float> h)
        {
            float a = h(x + 0.4f, z) - h(x - 0.4f, z), b = h(x, z + 0.4f) - h(x, z - 0.4f), slope = Mathf.Sqrt(a * a + b * b) / 0.8f;
            var trodden = Smooth(1.15f, 0.45f, OnWay(x, z, out _) + 0.5f * (Noise(x * 1.3f, z * 1.3f, 8) - 0.5f));
            return new Vector4(0.30f * (Noise(x * 0.16f, z * 0.16f, 9) - 0.5f) + 0.12f * (Noise(x * 1.1f, z * 1.1f, 10) - 0.5f), 0f, 0f, Mathf.Clamp01(Mathf.Max(trodden * 0.9f, Smooth(0.75f, 1.35f, slope) * 0.85f) + 0.25f * (Noise(x * 0.4f, z * 0.4f, 12) - 0.5f)));
        }

        void Near(ArtMesh m)
        {
            m.Zone("land");
            int nx = ArtLevel.Light ? 130 : 250, nz = ArtLevel.Light ? 140 : 280;
            const float All = Round + 66f;
            Vector2 P(float u, float v) => W(4f + Spread(u * 2f - 1f, All, All), 24f + Spread(v * 2f - 1f, All, All));
            m.Grid("fl-turf", nx, nz, (u, v) => { var p = P(u, v); return V(p.x, Under(p.x, p.y), p.y); }, (u, v) => { var p = P(u, v); return new Vector2(p.x, p.y); }, p => Vector3.up, (u, v) => { var p = P(u, v); return Soil(p.x, p.y, Under); });
        }

        void Far_(ArtMesh m)
        {
            m.Zone("far land");
            int around = ArtLevel.Light ? 150 : 320, out_ = ArtLevel.Light ? 40 : 90;
            Vector2 P(float u, float v)
            {
                // More of them ahead than behind.
                float t = u * 2f - 1f, a = Mathf.PI * (0.45f * t + 0.55f * t * t * t), r = Mathf.Lerp(Round + 52f, 2700f, v * v * 0.8f + v * 0.2f);
                return W(r * Mathf.Sin(a), r * Mathf.Cos(a));
            }
            m.Grid("fl-plain", around, out_, (u, v) => { var p = P(u, v); return V(p.x, Beyond(p.x, p.y) - 0.35f, p.y); }, (u, v) => { var p = P(u, v); return new Vector2(p.x, p.y); }, p => Vector3.up, (u, v) =>
            {
                var p = P(u, v);
                // Fields, each one color, and wet land in the middle of the plain.
                float fx = Mathf.Floor((p.x + p.y * 0.3f) / 74f), fz = Mathf.Floor((p.y - p.x * 0.25f) / 52f);
                return new Vector4(0.5f * (Hash((int)fx, (int)fz, 71) - 0.5f) * Smooth(1700f, 1300f, p.y), 0f, 0f, Smooth(-60f, -30f, Beyond(p.x, p.y)) * 0.3f + 0.9f * Smooth(0.60f, 0.75f, Hash((int)fx, (int)fz, 72)));
            });
        }

        void Atop_(ArtMesh m)
        {
            m.Zone("land above");
            int along = ArtLevel.Light ? 110 : 210, in_ = ArtLevel.Light ? 50 : 100;
            Vector2 P(float u, float v) => Vector2.Lerp(Along(brow, u), Along(behind, u), v * v * v * 0.75f + v * v * 0.25f);
            m.Grid("fl-turf", along, in_, (u, v) => { var p = P(u, v); return V(p.x, Over(p.x, p.y), p.y); }, (u, v) => { var p = P(u, v); return new Vector2(p.x, p.y); }, p => Vector3.up, (u, v) => { var p = P(u, v); return Soil(p.x, p.y, Over); });
        }

        static float Arch(float x)
        {
            var t = (x - CaveX) / CaveHalf;
            return Mathf.Abs(t) >= 1f ? -99f : -18.7f + CaveHigh * Mathf.Sqrt(1f - t * t);
        }

        /// How the beds lie at a spot: which bed, and how far up in it. They are thick and thin, dip a little, and wander.
        static float Beds(Vector3 p, out int which)
        {
            var y = p.y * 0.58f + 0.05f * p.x + 1.5f * Noise(p.y * 0.37f + 7f, 3f, 13) + 0.7f * (Noise(p.x * 0.13f, p.z * 0.13f, 14) - 0.5f);
            which = Mathf.FloorToInt(y);
            return y - which;
        }

        /// The rock lies in beds, one on another, as he drew them: some stand out, and the water has worn others back. Whole
        /// parts of the cliff stand forward like towers, with clefts between them.
        static Vector3 Face(float u, float v)
        {
            Vector2 p = Along(brow, u), q = Along(brow, Mathf.Min(u + 0.012f, 1f)) - Along(brow, Mathf.Max(u - 0.012f, 0f));
            var out_ = new Vector2(q.y, -q.x).normalized;
            if (Atop(p.x + out_.x, p.y + out_.y)) out_ = -out_;
            float top = Over(p.x, p.y), foot = Under(p.x, p.y) - 1.2f, arch = Arch(p.x), high_ = top - foot;
            var mouth = p.y > 62.5f && p.y < 66f;
            if (mouth && arch > foot) foot = arch;
            var y = Mathf.Lerp(foot, top, v);
            var at = V(p.x, y, p.y);
            var in_ = Beds(at, out var which);
            float along = u * 96f;
            var ledge = 0.75f * Hash(which, 3, 15) + 0.55f * Noise(along * 0.21f + which * 5f, which * 3f, 16);
            var off = ledge * (0.35f + 0.65f * Smooth(0f, 0.22f, in_) * Smooth(1f, 0.80f, in_));
            off += 2.1f * (Noise(along * 0.16f, y * 0.05f, 22) - 0.35f) + 0.9f * (Noise(along * 0.43f, y * 0.10f, 23) - 0.5f);
            // Clefts, each through a few beds only.
            var cleft = Mathf.Abs(2f * Noise(along * 0.33f + 0.25f * (which / 3), which / 3 * 3.3f, 18) - 1f);
            off -= 0.75f * Smooth(0.13f, 0f, cleft);
            off += 0.42f * (Noise(along * 1.1f, y * 1.1f, 17) - 0.5f) + 0.20f * (Noise(along * 2.6f, y * 2.6f, 24) - 0.5f);
            // Lower down it leans out, on what has fallen from it.
            off += 0.9f * Smooth(0.35f, 0f, v) * (mouth ? 0f : 1f);
            // Where the water runs over it, it is hollowed, and around the way in behind it the rock keeps back.
            var under = p.y > 60f && p.y < 66f ? Mathf.Exp(-Mathf.Pow((p.x - 9f) / 4.4f, 4f)) : 0f;
            off = Mathf.Lerp(off, 0.10f, under * 0.92f);
            if (mouth) off = Mathf.Lerp(0.25f, off, Mathf.Max(Smooth(CaveHalf + 0.4f, CaveHalf + 2.2f, Mathf.Abs(p.x - CaveX)), Smooth(-12.5f, -9.5f, y)));
            off = Mathf.Max(off, -0.35f) * Smooth(1f, 0.95f, v) * Smooth(0f, 3.5f, high_);
            return V(p.x + out_.x * off, y, p.y + out_.y * off);
        }

        void Cliff(ArtMesh m)
        {
            m.Zone("cliff");
            int along = ArtLevel.Light ? 260 : 560, up = ArtLevel.Light ? 44 : 100;
            // Every part of it stands out from the line of the brow, so straight out from that line is outward for all of it.
            const int Marks = 320;
            var mark = new Vector2[Marks + 1];
            var out_ = new Vector2[Marks + 1];
            for (var i = 0; i <= Marks; i++)
            {
                var t = i / (float)Marks;
                mark[i] = Along(brow, t);
                var q = Along(brow, Mathf.Min(t + 0.012f, 1f)) - Along(brow, Mathf.Max(t - 0.012f, 0f));
                out_[i] = new Vector2(q.y, -q.x).normalized;
                if (Atop(mark[i].x + out_[i].x, mark[i].y + out_[i].y)) out_[i] = -out_[i];
            }
            m.Grid("fl-rock", along, up, Face, (u, v) => new Vector2(u * 260f, v * 14f), p =>
            {
                var best = 0; var far = 1e9f;
                for (var i = 0; i <= Marks; i++) { var d = (mark[i] - W(p.x, p.z)).sqrMagnitude; if (d < far) { far = d; best = i; } }
                return V(out_[best].x, 0f, out_[best].y);
            }, (u, v) =>
            {
                var p = Face(u, v);
                var in_ = Beds(p, out var bed);
                float wet = Mathf.Exp(-Mathf.Pow((p.x - 9f) / 5.5f, 2f)) * (p.z > 58f && p.z < 67f ? 1f : 0f);
                return new Vector4(0.20f * (Hash(bed, 9, 15) - 0.5f) - 0.16f * Smooth(0.14f, 0f, in_) - 0.26f * wet + 0.12f * (Noise(p.x * 0.8f, p.y * 0.8f + p.z, 18) - 0.5f), 0f, 0f, Mathf.Clamp01(0.75f * wet + 0.6f * Smooth(0.62f, 0.8f, Noise(p.x * 0.3f, p.y * 0.3f + p.z * 0.3f, 19))));
            });
        }

        static Vector3 Vault(float a, float d, float off)
        {
            // From the left springing over to the right, and from the mouth inward.
            float in_ = Mathf.Sin(d * 1.5708f), small = Mathf.Sqrt(Mathf.Clamp01(1f - Mathf.Pow(in_, 2.2f))), t = Mathf.Lerp(3.1416f, 0f, a);
            var x = CaveX + CaveHalf * small * Mathf.Cos(t);
            float z = CaveMouth + CaveDeep * in_ - 0.30f * Smooth(0.06f, 0f, d), high = CaveHigh * Mathf.Lerp(0.55f, 1f, small) * small;
            var y = -18.7f + high * Mathf.Sin(t);
            var n = Relief(x * 0.45f + y * 0.3f, z * 0.45f - y * 0.4f, 24);
            return V(x, y, z) + V(Mathf.Cos(t), Mathf.Sin(t), 0.4f).normalized * (off + 0.55f * (n - 0.45f) * Smooth(0f, 0.12f, d)) + V(Mathf.Cos(t), Mathf.Sin(t), 0f) * (2.2f * Smooth(0.07f, 0f, d));
        }

        /// The hollow behind the water. Its mouth widens inside the rock, so that nowhere one sees past its edge. Shells lie in its walls: he wrote about such beds, high in the hills, as old sea floor.
        void Cave(ArtMesh m)
        {
            m.Zone("cave");
            m.Own = 0.42f;
            m.Grid("fl-rock", ArtLevel.Light ? 40 : 84, ArtLevel.Light ? 26 : 56, (u, v) => Vault(u, v, 0f), (u, v) => new Vector2(u * 14f, v * 8f), p => V(CaveX, -17.6f, 66f) - p, (u, v) => { var p = Vault(u, v, 0f); return new Vector4(0.02f - 0.14f * v + 0.2f * (Noise(p.x, p.y + p.z, 25) - 0.5f), 0f, 0f, 0.5f * Smooth(0.5f, 0.8f, Noise(p.x * 0.7f, p.y * 0.7f + p.z, 26))); });
            for (var k = 0; k < ArtLevel.Of(170); k++)
            {
                float a = Mathf.Lerp(0.04f, 0.96f, Hash(k, 1, 27)), d = Mathf.Lerp(0.10f, 0.86f, Hash(k, 2, 27)), r = Mathf.Lerp(0.030f, 0.075f, Hash(k, 3, 27));
                Vector3 at = Vault(a, d, -0.012f), side = (Vault(a + 0.004f, d, 0f) - Vault(a - 0.004f, d, 0f)).normalized, deep = (Vault(a, d + 0.004f, 0f) - Vault(a, d - 0.004f, 0f)).normalized;
                var face = Vector3.Cross(side, deep).normalized;
                if (Vector3.Dot(face, V(CaveX, -17.4f, 66f) - at) < 0f) face = -face;
                Shell(m, at, face, Quaternion.AngleAxis(Hash(k, 4, 27) * 360f, face) * side, r, k);
            }
            m.Tone = Vector4.zero;
        }

        /// A scallop: ribs that spread from its hinge.
        static void Shell(ArtMesh m, Vector3 at, Vector3 face, Vector3 up, float r, int seed)
        {
            var side = Vector3.Cross(face, up).normalized;
            var tone = 0.14f * (Hash(seed, 5, 28) - 0.5f);
            m.Grid("fl-shell", 18, 5, (u, v) =>
            {
                float a = Mathf.Lerp(-1.25f, 1.25f, u), rib = 0.055f * Mathf.Cos(u * 18f * 3.14159f), out_ = v * (1f + rib);
                return at + (up * (Mathf.Cos(a) * out_ - 0.55f) + side * (Mathf.Sin(a) * out_)) * r + face * (r * (0.34f * Mathf.Sin(v * 2.6f) + 0.05f * v * Mathf.Cos(u * 18f * 3.14159f)));
            }, (u, v) => new Vector2(v * 0.1f, u * 0.1f), p => face, (u, v) => new Vector4(tone - 0.16f * (0.5f - 0.5f * Mathf.Cos(u * 18f * 3.14159f)), 0f, 0f, 0f));
        }

        void Waters(ArtMesh m)
        {
            m.Zone("soft water");
            m.Grid("fl-water", 120, 120, (u, v) => V(Mathf.Lerp(-9f, 24f, u), Pool, Mathf.Lerp(38f, 71f, v)), (u, v) => new Vector2(u, v), p => Vector3.up, (u, v) => new Vector4(Mathf.Clamp01((Pool - Under(Mathf.Lerp(-9f, 24f, u), Mathf.Lerp(38f, 71f, v))) / 1.6f), 0f, 0f, 0f));
            // The falling water: it leaves the brow in a curve and comes down on the pool, in two sheets, one before the other.
            for (var k = 0; k < 2; k++)
            {
                float half = k == 0 ? 2.5f : 1.9f, off = 0.28f * k;
                m.Grid("fl-water", 26, 50, (u, v) =>
                {
                    float down = v * (Lip - Pool + 0.9f) - 0.5f, x = 9f + (u - 0.5f) * 2f * half * (1f + 0.10f * v);
                    var z = 63.75f - 0.55f * Mathf.Sqrt(Mathf.Max(0f, down)) - off + 0.12f * Mathf.Sin(u * 9f + k);
                    return V(x, Lip - 0.62f - Mathf.Max(down, 0f), down < 0f ? z - down * 1.6f : z);
                }, (u, v) => new Vector2((u - 0.5f) * 2f * half + k * 11f, Mathf.Max(0f, v * (Lip - Pool + 0.9f) - 0.5f)), p => Vector3.back + Vector3.up * 0.1f, (u, v) => new Vector4(k == 0 ? 0.10f : -0.10f, 0f, u, 1f));
            }
            // Down over the edge of the pool to the plain, and the stream above.
            Vector3[] run = { V(-5.0f, 0f, 55.5f), V(-7.5f, 0f, 60f), V(-9.2f, 0f, 68f), V(-11.5f, 0f, 82f), V(-13.5f, 0f, 97f), V(-17f, 0f, 118f), V(-23f, 0f, 150f), V(-25f, 0f, 185f), V(-14f, 0f, 225f), V(6f, 0f, 262f), V(10f, 0f, 330f) };
            void Ribbon(Vector3[] line, System.Func<float, float, float> h, float a, float b, int steps, float lift) => m.Grid("fl-water", 4, steps, (u, v) =>
            {
                var f = Mathf.Min(v * (line.Length - 1), line.Length - 1.001f);
                var i = (int)f;
                Vector3 p = Vector3.Lerp(line[i], line[i + 1], Mathf.SmoothStep(0f, 1f, f - i)), d = (line[i + 1] - line[i]).normalized;
                p += V(d.z, 0f, -d.x) * ((u - 0.5f) * Mathf.Lerp(a, b, v));
                return V(p.x, h(p.x, p.z) + lift, p.z);
            }, (u, v) => new Vector2(u, v), p => Vector3.up, (u, v) => new Vector4(0.5f, 0f, 0f, 0f));
            Ribbon(run, Under, 2.2f, 9f, 160, 0.22f);
            var above = new Vector3[14];
            for (var i = 0; i < above.Length; i++) { var z = Mathf.Lerp(64.1f, 134f, i / 13f); above[i] = V(9f + 3.5f * Mathf.Sin((z - 64f) * 0.09f), 0f, z); }
            Ribbon(above, (x, z) => Over(9f + 3.5f * Mathf.Sin((z - 64f) * 0.09f), z), 5.0f, 2.6f, 60, 0.22f);
            // The slow river of the plain.
            m.Zone("far water");
            var slow = new Vector3[40];
            for (var i = 0; i < slow.Length; i++) { var t = i / 39f; slow[i] = V(Mathf.Lerp(-420f, 260f, t) + 40f * Mathf.Sin(t * 21f), 0f, 520f + 130f * Mathf.Sin(t * 5f) - 60f * t); }
            Ribbon(slow, Beyond, 26f, 20f, 220, 0.4f);
        }

        void Stones(ArtMesh m)
        {
            m.Zone("rocks");
            foreach (var r in rocks)
            {
                m.Tone = new Vector4(0.2f * (Hash(r.seed, 1, 31) - 0.5f), 0f, 0f, 0.3f * Hash(r.seed, 2, 31));
                if (r.size.y > r.size.x * 1.9f)
                {
                    // One of his sharp ones: it leans, is split along its height, and ends in broken points.
                    Vector3 lean = V(0.30f * (Hash(r.seed, 3, 31) - 0.5f), 1f, 0.24f * (Hash(r.seed, 4, 31) - 0.5f)) * r.size.y;
                    for (var k = 0; k < 3; k++)
                    {
                        float a = k * 2.1f + r.seed, w = r.size.x * (k == 0 ? 1f : 0.66f), h = k == 0 ? 1f : 0.55f + 0.2f * Hash(r.seed, k, 32);
                        var at = r.at + V(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (k == 0 ? 0f : r.size.x * 0.7f) + Vector3.down * 0.4f;
                        var n = k;
                        m.Grid("fl-rock", 22, 22, (u, v) =>
                        {
                            float t = u * 6.2832f, y = v * r.size.y * h, split = Mathf.Abs(Mathf.Sin(t * 2.5f + r.seed + n));
                            var wide = w * Mathf.Pow(1f - v, 0.62f) * (0.62f + 0.42f * split) * (1f + 0.35f * (Noise(Mathf.Cos(t) * 1.6f + r.seed + 9f, y * 1.4f + n * 3f, 33) - 0.5f) + 0.16f * Hash((int)(v * 9f), r.seed + n, 34)) + 0.01f;
                            return at + lean * (v * h) + V(Mathf.Cos(t) * wide, 0f, Mathf.Sin(t) * wide * 0.8f);
                        }, (u, v) => new Vector2(u * 2f, v * 3f), p => { var c = at + lean * Mathf.Clamp01((p.y - at.y) / lean.y); return p - c + Vector3.up * 0.15f; }, (u, v) => new Vector4(0.2f * (Hash((int)(v * 9f), r.seed, 35) - 0.5f), 0f, 0f, 0.35f * (1f - v)));
                    }
                }
                else m.Ball("fl-rock", r.at + Vector3.up * (r.size.y * 0.22f), r.size, r.seed, 0.30f, false, r.size.x > 0.5f ? 12 : 6, r.size.x > 0.5f ? 16 : 9);
            }
            m.Tone = Vector4.zero;
        }

        /// The plain has rows of trees along its fields, walled plots by the water and boats on it.
        void Fields(ArtMesh m)
        {
            m.Zone("far fields");
            for (var k = 0; k < ArtLevel.Of(1500); k++)
            {
                float z = Mathf.Lerp(300f, 1500f, Mathf.Pow(Hash(k, 1, 81), 1.6f)), x = (Hash(k, 2, 81) - 0.62f) * 1.25f * z;
                // Along the edges of the fields.
                if (k % 3 != 0) { var f = Mathf.Round((z - x * 0.25f) / 52f) * 52f; z = f + x * 0.25f; }
                else { var f = Mathf.Round((x + z * 0.3f) / 74f) * 74f; x = f - z * 0.3f; }
                var y = Beyond(x, z);
                if (y > Plain + 40f || Noise(x * 0.006f, z * 0.006f, 82) < 0.40f) continue;
                var h = Mathf.Lerp(3.2f, 7.5f, Hash(k, 3, 81));
                m.Tone = new Vector4(0.25f * (Hash(k, 4, 81) - 0.5f), 0f, 0f, 0f);
                m.Ball("fl-crown", V(x, y + h * 0.42f, z), V(h * 0.62f, h * 0.55f, h * 0.62f), k, 0.25f, false, 5, 7);
            }
            m.Tone = Vector4.zero;
            for (var k = 0; k < 16; k++)
            {
                float x = Mathf.Lerp(-150f, 110f, Hash(k, 1, 83)), z = Mathf.Lerp(380f, 760f, Hash(k, 2, 83)), y = Beyond(x, z), w = Mathf.Lerp(5f, 9f, Hash(k, 3, 83));
                m.Box("fl-wall", V(x, y + 2f, z), V(w, 4.6f, w * 0.8f), 12f);
                m.Turned("fl-tile", V(x, y + 4.2f, z), new[] { W(w * 0.8f, 0f), W(w * 0.8f, 0.15f), W(0.05f, 2.4f) }, 4);
            }
            // The stronghold on its hill.
            var top = V(-232f, Beyond(-232f, 1480f), 1480f);
            m.Box("fl-wall", top + V(0f, 6f, 0f), V(46f, 14f, 30f));
            m.Box("fl-wall", top + V(-12f, 16f, 0f), V(9f, 34f, 9f));
            m.Box("fl-wall", top + V(13f, 13f, 0f), V(8f, 28f, 8f));
        }

        void Toothed(ArtMesh m, Vector3 at, float w, float d, float high, float below)
        {
            m.Box("fl-wall", at + V(0f, (high - below) * 0.5f, 0f), V(w, high + below, d));
            m.Box("fl-wall", at + V(0f, high + 0.15f, 0f), V(w + 0.7f, 0.5f, d + 0.7f));
            var n = Mathf.Max(2, Mathf.RoundToInt(w / 1.5f));
            for (var i = 0; i < n; i++)
                foreach (var s in new[] { -1f, 1f })
                {
                    var t = ((i + 0.5f) / n - 0.5f) * (w + 0.7f);
                    m.Box("fl-wall", at + V(t, high + 0.8f, s * (d + 0.4f) * 0.5f), V(0.75f, 0.9f, 0.35f));
                    m.Box("fl-wall", at + V(s * (w + 0.4f) * 0.5f, high + 0.8f, t * d / w), V(0.35f, 0.9f, 0.75f));
                }
            for (var i = 0; i < Mathf.Max(1, (int)(w / 2.6f)); i++)
                for (var f = 0; f < Mathf.Max(1, (int)(high / 4.5f)); f++) m.Box("fl-dark", at + V((i + 0.5f) * 2.6f - w * 0.5f, 2.6f + f * 4.2f, -d * 0.5f - 0.02f), V(0.55f, 1.1f, 0.12f));
        }

        /// The castle on its spur: a keep, a lower tower before it, and walls that go down the hill on both sides.
        void Keep(ArtMesh m)
        {
            m.Zone("far castle");
            Toothed(m, Castle + V(2f, 0f, 4f), 11f, 9f, 11f, 8f);
            Toothed(m, Castle + V(4f, 9f, 6f), 5.4f, 5.4f, 11.5f, 4f);
            Toothed(m, Castle + V(4f, -3f, -7f), 6f, 6f, 9.5f, 8f);
            Toothed(m, Castle + V(-9f, 0f, 7f), 6f, 5f, 8f, 8f);
            foreach (var s in new[] { -1f, 1f })
            {
                var from = Castle + V(3f + s * 4f, 0f, -6f);
                for (var k = 0; k < 13; k++)
                {
                    var p = from + V(3.4f * k * 0.62f + s * k * 0.9f, 0f, -4.2f * k);
                    var y = Under(p.x, p.z);
                    m.Box("fl-wall", V(p.x, y + 0.6f, p.z), V(1.0f, 5.2f, 4.9f), 27f);
                    if (k % 4 == 3) Toothed(m, V(p.x, y, p.z), 3.4f, 3.4f, 5.4f, 3f);
                }
            }
            for (var k = 0; k < 12; k++)
            {
                float x = Castle.x - 34f + 28f * Hash(k, 1, 85), z = Castle.z + 2f + 16f * Hash(k, 2, 85), y = Under(x, z), w = 4f + 2.5f * Hash(k, 3, 85);
                m.Box("fl-wall", V(x, y + 1.6f, z), V(w, 6.4f, w * 0.85f), 20f * Hash(k, 4, 85));
                m.Turned("fl-tile", V(x, y + 4.6f, z), new[] { W(w * 0.80f, 0f), W(w * 0.80f, 0.15f), W(0.05f, 1.8f) }, 4);
            }
        }

        void Grass(ArtMesh m)
        {
            m.Zone("soft grass");
            for (var k = 0; k < ArtLevel.Of(17000); k++)
            {
                float a = Hash(k, 1, 91) * 6.2832f, r = 26f * Mathf.Pow(Hash(k, 2, 91), 0.8f), x, z;
                if (k % 3 == 0)
                {
                    // Along the way down.
                    var f = Hash(k, 5, 91) * (way.Length - 3.01f);
                    var p = Vector3.Lerp(way[(int)f], way[(int)f + 1], f - (int)f);
                    x = p.x + 7f * (Hash(k, 6, 91) - 0.5f); z = p.z + 7f * (Hash(k, 7, 91) - 0.5f);
                }
                else { x = r * Mathf.Cos(a); z = r * Mathf.Sin(a); }
                if (OnWay(x, z, out _) < 0.75f || Noise(x * 0.5f, z * 0.5f, 92) < 0.30f) continue;
                var y = Under(x, z);
                if (y < Pool + 0.1f) continue;
                for (var b = 0; b < 3; b++)
                    Blade(m, b == 0 && k % 4 == 0 ? "fl-straw" : "fl-grass", V(x + 0.05f * b, y - 0.02f, z + 0.04f * (b - 1)), Mathf.Lerp(0.08f, 0.32f, Hash(k, 3 + b, 93) * Hash(k, 6 + b, 93) + 0.1f), 0.009f, Hash(k, b, 94) * 6.28f, 0.25f + 0.5f * Hash(k, b, 95), 0.25f * (Hash(k, b, 96) - 0.5f));
            }
            m.Tone = Vector4.zero;
        }

        /// A trunk that parts into boughs, with its leaves in bunches: round ones as he drew them on the castle's hill, or flat
        /// ones one above another on a tall bare stem.
        void Wood(ArtMesh m, int group, int groups)
        {
            m.Zone("soft trees " + group);
            for (var i = group; i < trees.Count; i += groups)
            {
                var t = trees[i];
                float h = t.high, far = Mathf.Sqrt(t.at.x * t.at.x + (t.at.z - 20f) * (t.at.z - 20f));
                var close = far < (ArtLevel.Light ? 26f : 64f);
                var tone = 0.22f * (Hash(t.seed, 1, 65) - 0.5f);
                m.Tone = new Vector4(tone, 0f, 0f, 0f);
                var top = t.at + V((Hash(t.seed, 2, 65) - 0.5f) * 0.12f * h, h * (t.kind == 1 ? 0.92f : 0.62f), (Hash(t.seed, 3, 65) - 0.5f) * 0.12f * h);
                m.Limb("fl-bark", t.at + Vector3.down * 0.4f, top, 0.030f * h, 0.010f * h, V(0.04f * h * (Hash(t.seed, 4, 65) - 0.5f), 0f, 0.03f * h), close ? 9 : 5);
                var many = t.kind == 1 ? 6 : 7;
                for (var k = 0; k < many; k++)
                {
                    float a = k * 2.4f + t.seed, u = (k + 0.5f) / many, turn = Hash(t.seed, 10 + k, 65);
                    Vector3 at, size;
                    if (t.kind == 1)
                    {
                        // Flat bunches, wider in the middle of the crown.
                        var w = h * Mathf.Lerp(0.16f, 0.27f, Mathf.Sin(u * 3.1f)) * (0.8f + 0.4f * turn);
                        at = Vector3.Lerp(t.at, top, Mathf.Lerp(0.56f, 1.04f, u)) + V(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (0.15f * h * (1f - u * 0.7f));
                        size = V(w, w * 0.34f, w);
                    }
                    else
                    {
                        var w = h * Mathf.Lerp(0.20f, 0.29f, turn);
                        at = t.at + V(Mathf.Cos(a) * h * 0.25f * Mathf.Sin(0.4f + u * 2.6f), h * Mathf.Lerp(0.44f, 0.90f, u), Mathf.Sin(a) * h * 0.25f * Mathf.Sin(0.4f + u * 2.6f));
                        size = V(w, w * 0.82f, w);
                    }
                    if (close) m.Limb("fl-bark", Vector3.Lerp(t.at, top, Mathf.Lerp(0.42f, 0.9f, u)), at, 0.012f * h, 0.004f * h, Vector3.down * 0.02f * h, 5);
                    m.Tone = new Vector4(tone - 0.05f, 0.15f, 0f, 0f);
                    m.Ball("fl-crown", at, size * (close ? 0.80f : 1f), t.seed * 7 + k, 0.24f, false, close ? 9 : 6, close ? 13 : 8);
                    if (!close) continue;
                    // Leaves stand out all over each bunch.
                    var leaves = ArtLevel.Of(far < 34f ? 420 : 110);
                    for (var l = 0; l < leaves; l++)
                    {
                        float y = Hash(l, k, t.seed) * 2f - 1f, b = Hash(l, k + 20, t.seed) * 6.2832f, r = Mathf.Sqrt(1f - y * y);
                        Vector3 out_ = V(r * Mathf.Cos(b), y, r * Mathf.Sin(b)), p = at + Vector3.Scale(out_, size) * Mathf.Lerp(0.74f, 1.10f, Hash(l, k + 40, t.seed));
                        var big = far < 34f ? 0.12f : 0.26f;
Vector3 way_ = (out_ + V(0f, -0.35f, 0f) + Vector3.Cross(out_, Vector3.up) * (Hash(l, k + 80, t.seed) - 0.5f)).normalized, side = Vector3.Cross(way_, out_ + Vector3.up * 0.5f).normalized, face = (out_ + Vector3.up * 0.5f).normalized;
                        m.Grid("fl-leaf", 1, 2, (a_, b_) => p + way_ * (b_ * big) + side * ((a_ - 0.5f) * big * (b_ > 0.4f && b_ < 0.6f ? 0.55f : 0.10f)), (a_, b_) => new Vector2(a_ * 0.1f, b_ * 0.1f), q => face, (a_, b_) => new Vector4(tone + 0.10f * y + 0.22f * (Hash(l, k + 60, t.seed) - 0.5f), 0.4f, 0f, 0f));
                    }
                }
            }
            m.Tone = Vector4.zero;
        }
    }
}
