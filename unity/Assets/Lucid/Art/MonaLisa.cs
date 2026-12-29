using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Art
{
    /// The Mona Lisa, from the side of the easel. An open loggia high over a valley: Lisa del Giocondo in her chair before the
    /// low wall, and behind her the land that is in the painting, which one can go down into. She sits as she is painted, seen
    /// from where one arrives, and everything behind her lies where the panel has it when the eyes are as high as hers.
    ///
    /// x is to the right and z into the painting. The loggia's floor is at nothing and the floor of the valley 24 m below it.
    /// Nobody knows the place, and most who study it think that he made it up; how far away each thing is, is ours.
    public sealed partial class MonaLisa : LeonardoPlace
    {
        public const string SceneId = "mona-lisa";
        const float Lake = -24f, High = -3f, Round = 430f, Left = -4.3f, Right = 4.3f, Back = -3.2f, Wall_ = 3.42f, Sill = 1.07f, Ceiling = 3.35f, Studio = -8.4f;
        /// As far as one comes beside her. He painted no other side of her than the one before him.
        public const float Beside = 1.78f;
        static readonly Vector3 light = new Vector3(-0.62f, 0.60f, -0.50f).normalized;
        /// The bridge: the middle of its roadway.
        public static readonly Vector3 Bridge = new Vector3(28f, -20.9f, 262f);

        protected override string Paint => "ml-";
        protected override string SkyLook => "ls-sky";
        protected override string FloorLook => "ml-floor";
        protected override string ShadeLook => "ls-shade";
        protected override Vector3 Light => light;
        protected override float Lit => 0.62f;
        protected override ArtShade.Piece[] Shaded => new[]
        {
            new ArtShade.Piece { middle = V(0f, 1f, 1f), reach = 15f, deep = 60f },
            new ArtShade.Piece { middle = V(0f, -16f, 150f), reach = 260f, deep = 800f },
            new ArtShade.Piece { middle = V(0f, 0f, 2f), reach = 16f, deep = 30f },
        };

        public override void Ambient(out Color sky, out Color equator, out Color ground)
        {
            sky = new Color(0.46f, 0.50f, 0.52f);
            equator = new Color(0.44f, 0.42f, 0.36f);
            ground = new Color(0.26f, 0.21f, 0.15f);
        }

        // ---- the shape of the land ----

        // Each is x, z and height, read off the panel.
        static readonly Plate near = new Plate(Plate.Points(
            "0,0,-.05 -5.4,0,-.05 -5.4,-3,.0 6,0,-.3 0,-10,.2 -7,-10,.4 7,-10,.3 0,4.6,-.6 0,7,-2.0 5,7,-1.8 0,15,-4.9 10,16,-4.0 0,30,-7.6 -9,7,-1.0 -14,20,-3.4 -20,40,-5.4 -13,40,-6.6 0,50,-9.4 14,40,-6.4 " +
            "-10,66,-8.6 -13,80,-9.8 -13,92,-10.8 -13,105,-11.7 -13,118,-12.4 -4,92,-11.6 -4,120,-14.4 -19,112,-9.8 -28,112,-6.2 -30,80,-5.4 12,70,-5.9 9,58,-7.4 20,72,-4.6 34,70,-3.4 22,112,-15.4 12,100,-13.8 40,110,-13 " +
            "-24,150,-16.6 -14,150,-18.6 -8,172,-20 -34,170,-15.6 -52,170,-10 0,140,-17 10,170,-20 -22,192,-20.0 -10,206,-21.7 30,200,-22.6 28,230,-24.0 28,262,-25.2 28,300,-24.6 14,250,-22.5 42,262,-22.4 -12,225,-22.6 -30,250,-22.8 62,262,-20 " +
            "-20,296,-23.2 -60,296,-22.8 -100,290,-19 -20,330,-25.0 -60,340,-26.4 -120,420,-29 -30,370,-26 6,360,-21.4 40,340,-23.4 70,380,-21 110,330,-13 110,262,-15 -110,240,-13 -150,150,-4 -90,120,-6 -60,60,-3.4 60,60,-3.6 90,120,-9 150,150,-5 " +
            "0,420,-23 60,430,-18 -60,430,-28.5 -200,360,-27 0,-20,1 0,-60,6 0,-140,16 -60,0,1 60,0,1.4 -150,0,6 150,0,6 200,-150,20 -200,-150,20 260,100,3 -260,100,-2 250,250,-6 -300,260,-16 0,-300,30 300,-300,30 -300,-300,30"));

        /// The way from the loggia: down behind the left wall, in the bends one sees over her shoulder, past the rocks to the lake,
        /// along its shore and over the bridge.
        static readonly Vector3[] way =
        {
            V(-4.9f, 0f, 0.4f), V(-6.4f, -0.25f, 3.4f), V(-8.6f, -1.2f, 8f), V(-12.6f, -3.0f, 18f), V(-13.6f, -5.2f, 32f), V(-10.4f, -7.0f, 47f), V(-8.2f, -8.4f, 62f), V(-9.4f, -9.6f, 77f), V(-15.0f, -10.4f, 88f), V(-14.6f, -11.3f, 99f),
            V(-9.2f, -12.0f, 109f), V(-10.4f, -13.4f, 122f), V(-17.6f, -15.4f, 138f), V(-23.4f, -17.6f, 158f), V(-22.4f, -19.7f, 184f), V(-17.6f, -21.2f, 208f), V(-13.0f, -22.2f, 234f), V(-3.0f, -22.5f, 252f), V(8.0f, -22.0f, 260f),
            V(16.4f, -21.1f, 262f), V(28f, -20.9f, 262f), V(39.6f, -21.1f, 262f), V(50f, -20.8f, 266f), V(64f, -19.6f, 280f)
        };
        public static IReadOnlyList<Vector3> Way => way;

        static float OnWay(float x, float z, out float y)
        {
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

        static float Within(float x, float z, float cx, float cz, float rx, float rz) => Mathf.Sqrt((x - cx) * (x - cx) / (rx * rx) + (z - cz) * (z - cz) / (rz * rz));

        /// Far out: the lake to the left, wild hills to the right with another, higher lake behind them, and rising land behind one's back.
        static float Beyond(float x, float z)
        {
            var r = Mathf.Max(Mathf.Sqrt(x * x + z * z), 1f);
            var ahead = Smooth(-0.30f, 0.15f, z / r);
            var y = Mathf.Lerp(26f + 40f * Relief(x * 0.0021f, z * 0.0021f, 41) * Smooth(400f, 1200f, r), -21f, ahead);
            var hills = Relief(x * 0.0058f, z * 0.0058f, 43);
            y += ahead * 23f * hills * hills * Smooth(420f, 620f, r) * Smooth(-60f, 60f, x + 0.05f * z);
            y += ahead * 26f * hills * hills * Smooth(830f, 1000f, r);
            // The bed of the lake, and that of the higher one.
            y = Mathf.Lerp(-30f, y, Smooth(0.86f, 1.10f, Within(x, z, -215f, 560f, 236f, 262f) + 0.16f * (Noise(x * 0.013f, z * 0.013f, 44) - 0.5f)));
            var up = Within(x, z, 260f, 1700f, 380f, 830f) + 0.10f * (Noise(x * 0.006f, z * 0.006f, 45) - 0.5f);
            y = Mathf.Lerp(High - 6f, Mathf.Lerp(High + 1.5f, y, Smooth(1.12f, 1.35f, up)), Smooth(0.93f, 1.04f, up));
            return y;
        }

        static float Under(float x, float z)
        {
            var r = Mathf.Sqrt(x * x + z * z);
            if (r > Round + 60f) return Beyond(x, z);
            var y = near.At(x, z);
            var off = OnWay(x, z, out var on);
            var calm = Smooth(1.6f, 8f, off) * Smooth(8f, 20f, r);
            y += calm * (1.9f * (Noise(x * 0.07f, z * 0.07f, 3) - 0.5f) + 0.5f * (Noise(x * 0.36f, z * 0.36f, 4) - 0.5f)) * Smooth(Lake - 1f, Lake + 3f, y);
            // The river cuts its bed, with a bank on either side.
            if (x > 8f && x < 140f && z > 150f && z < 490f)
            {
                var d = OnRiver(x, z, out var v);
                var stands = Bed(v);
                y = Mathf.Lerp(Mathf.Max(y, stands + 0.5f), y, Smooth(13f, 26f, d));
                y = Mathf.Lerp(stands - 1.5f, y, Smooth(5.0f, 10.5f, d + 1.6f * (Noise(x * 0.12f, z * 0.12f, 5) - 0.5f)));
            }
            // It stays as it is under the bridge, though the way goes over it.
            var span = Mathf.Abs(x - Bridge.x) < 9.6f && Mathf.Abs(z - Bridge.z) < 9f;
            if (off < 4.6f && !span) y = Mathf.Lerp(on, y, Smooth(1.0f, 4.6f, off));
            return r < Round ? y : Mathf.Lerp(y, Beyond(x, z), Smooth(Round, Round + 60f, r));
        }

        static bool House(float x, float z) => x > Left - 0.25f && x < Right + 0.25f && z > Studio - 0.2f && z < Wall_ + 0.4f;
        static bool OnBridge(float x, float z) => Mathf.Abs(z - Bridge.z) < 1.9f && Mathf.Abs(x - Bridge.x) < 11.8f;
        static float Deck(float x) => Bridge.y + 0.02f - 0.30f * Mathf.Pow(Mathf.Abs(x - Bridge.x) / 11.8f, 2f);

        public override float Ground(float x, float z) => House(x, z) ? 0f : OnBridge(x, z) ? Deck(x) : Under(x, z);
        protected override bool Walkable(float x, float z) => Open(x, z);
        /// Her dog goes closer around her platform than a visitor may.
        bool DogCan(float x, float z) => Open(x, z, 0f);

        /// For a test as well: whether someone can stand there.
        public bool Open(float x, float z, float spare = 0.15f)
        {
            foreach (var p in inWay) if ((x - p.x) * (x - p.x) + (z - p.y) * (z - p.y) < p.z * p.z) return false;
            if (x > Left - 0.45f && x < Right + 0.45f && z > Studio - 0.45f && z < Wall_ + 0.6f)
            {
                // Her platform and its step are square, and higher than a foot can pass.
                if (x > -1.19f - spare && x < 1.07f + spare && z > 1.25f - spare && z < Wall_) return false;
                // Inside: the loggia, the workroom behind it through its door, and the opening at the head of the way.
                if (z > Back + 0.35f && z < Beside && x > Left + 0.35f && x < Right - 0.35f) return true;
                if (z > Studio + 0.35f && z < Back - 0.35f && x > Left + 0.35f && x < Right - 0.35f) return true;
                if (Mathf.Abs(x) < 0.38f && z > Back - 0.6f && z < Back + 0.6f) return true;
                return x < Left + 0.6f && Mathf.Abs(z - 0.4f) < 0.62f;
            }
            if (OnBridge(x, z)) return Mathf.Abs(z - Bridge.z) < 1.25f;
            var off = OnWay(x, z, out _);
            if (off < 1.0f) return true;
            if (x < -70f || x > 90f || z < -24f || z > 330f) return false;
            float y = Under(x, z), sx = Under(x + 0.35f, z) - Under(x - 0.35f, z), sz = Under(x, z + 0.35f) - Under(x, z - 0.35f);
            return sx * sx + sz * sz < 0.72f * 0.72f * 0.49f && y > Lake - 0.35f;
        }

        // ---- before it is drawn ----

        struct Tree { public Vector3 at; public float high; public int kind, seed; }
        readonly List<Tree> trees = new List<Tree>();
        readonly List<Vector3> inWay = new List<Vector3>();
        struct Rock { public Vector3 at; public float wide, high; public int seed, kind; }
        readonly List<Rock> crags = new List<Rock>();

        /// Where something stands that has its foot at so many meters into the painting and its place on the panel: pixels of the
        /// thousand it is wide here, and of the height the eye is at.
        static Vector3 Seen(float px, float py, float z) => V((px - 500f) / 3193f * z, 1.62f - (py - 395f) / 3193f * z, z);

        protected override void Lay(ArtScene s)
        {
            trees.Clear();
            inWay.Clear();
            crags.Clear();
            void Crag(float px, float top, float z, float wide, int kind, int seed)
            {
                Vector3 p = Seen(px, top, z);
                var y = Ground(p.x, p.z);
                crags.Add(new Rock { at = V(p.x, y, p.z), wide = wide, high = Mathf.Max(1f, p.y - y), seed = seed, kind = kind });
                if (z < 330f) inWay.Add(V(p.x, p.z, wide * 1.15f));
            }
            // The brown rocks between the road and the lake.
            foreach (var (px, top, z, w) in new[] { (118f, 622f, 168f, 2.0f), (150f, 598f, 172f, 2.4f), (178f, 592f, 176f, 2.2f), (205f, 600f, 172f, 2.3f), (236f, 604f, 178f, 2.4f), (262f, 612f, 174f, 2.0f), (290f, 604f, 180f, 2.3f), (318f, 612f, 176f, 2.3f), (346f, 624f, 182f, 2.4f), (222f, 640f, 162f, 2.2f), (160f, 640f, 160f, 1.9f) })
                Crag(px, top, z, w, 0, (int)px);
            // Dark ones that stand in the lake at the left.
            foreach (var (px, top, z, w) in new[] { (12f, 400f, 480f, 9f), (40f, 398f, 500f, 8f), (62f, 470f, 470f, 6f), (90f, 512f, 450f, 5f), (-20f, 420f, 470f, 10f) }) Crag(px, top, z, w, 1, (int)px + 40);
            // The dark hills on the right that the river comes out from between.
            foreach (var (px, top, z, w) in new[] { (724f, 470f, 760f, 34f), (780f, 452f, 820f, 38f), (850f, 440f, 860f, 36f), (905f, 416f, 700f, 26f), (940f, 424f, 640f, 24f), (985f, 412f, 620f, 26f), (930f, 590f, 330f, 9f), (962f, 566f, 336f, 10f), (992f, 572f, 330f, 9f) }) Crag(px, top, z, w, 1, (int)px + 7);
            for (var k = 0; k < ArtLevel.Of(1150); k++)
            {
                float a = Hash(k, 1, 48), b = Hash(k, 2, 48), x = Mathf.Lerp(-190f, 190f, a), z = Mathf.Lerp(-150f, 360f, b);
                if (Noise(x * 0.026f, z * 0.026f, 49) < 0.50f + 0.10f * Hash(k, 3, 48)) continue;
                if (Under(x, z) < Lake + 0.8f || OnWay(x, z, out _) < 4f || Mathf.Abs(x) < 11f && z > -13f && z < 60f || Mathf.Abs(x - 28f) < 12f && z > 190f && z < 330f) continue;
                // Nothing may stand before what the panel shows.
                if (z > 0f && x / Mathf.Max(z, 1f) > -0.17f && x / Mathf.Max(z, 1f) < 0.17f && z < 190f) continue;
                // Nor half before what his paint covers, nor with its top over it.
                float tall = Mathf.Lerp(4.5f, 9f, Hash(k, 4, 48)), off = Mathf.Sqrt(x * x + z * z);
                if (z > -10f && off > 34f && (off < 96f || Under(x, z) + tall > 0.6f)) continue;
                Plant(x, z, tall, k % 6 == 0 ? 1 : 0, 100 + k);
            }
            void Plant(float x, float z, float tall, int kind, int seed)
            {
                trees.Add(new Tree { at = V(x, Under(x, z), z), high = tall, kind = kind, seed = seed });
                if (x * x + z * z < 340f * 340f) inWay.Add(V(x, z, 0.55f));
            }
            // By the head of the way, two cypresses; and the dark clump over the river on the panel.
            Plant(-10.6f, 1.6f, 9.5f, 1, 1); Plant(-12.0f, -3.0f, 8.4f, 1, 2); Plant(-9.4f, -8.0f, 9.0f, 1, 3);
            foreach (var (px, z) in new[] { (742f, 296f), (762f, 300f), (786f, 304f), (806f, 300f), (826f, 306f) }) { var p = Seen(px, 600f, z); Plant(p.x, p.z, 5.2f, 0, (int)px); }
        }

        protected override void Sky()
        {
            Shader.SetGlobalTexture("_ArtStrokes", Resources.Load<Texture2D>(ArtMaterials.Strokes));
            Shader.SetGlobalVectorArray("_LeoAir", Pigments("#e0e4bc", "#9cbcac", "#55838c", "#eee8c4"));
            // Under a roof the light comes from the open side, high on the left, and it is soft: he wanted it so for faces.
            Shader.SetGlobalVector("_LeoSide", root.TransformDirection(V(-0.70f, 0.56f, -0.45f).normalized));
            Shader.SetGlobalVector("_ArtMoonDir", root.TransformDirection(light));
            Shader.SetGlobalVector("_ArtMoonColor", new Color(1.0f, 0.92f, 0.74f).linear);
            Shader.SetGlobalVector("_ArtAir", new Color(0.25f, 0.30f, 0.32f).linear);
            var mist = ArtMaterials.Hex("#8fb2a4").linear;
            Shader.SetGlobalVector("_ArtMist", new Vector4(mist.r, mist.g, mist.b, 0.0030f));
            Shader.SetGlobalVector("_ArtWind", new Vector4(0.5f, 0.3f, 0.26f, 0f));
            var shade = new Color(0.64f, 0.60f, 0.50f).linear;
            Shader.SetGlobalVector("_ArtDusk", new Vector4(shade.r, shade.g, shade.b, 1f));
            Shader.SetGlobalVector("_LeoInkTune", Vector4.zero);
            // From here on the land wears the paint of the panel, laid out from where he stood.
            var from = root.TransformPoint(easel);
            Vector3 right = root.right, into = root.forward;
            Shader.SetGlobalTexture("_LeoLand", ArtMaterials.Get("ml-distance").GetTexture("_BaseMap"));
            Shader.SetGlobalVector("_LeoAcross", new Vector4(right.x, right.z, into.x, into.z));
            Shader.SetGlobalVector("_LeoEasel", new Vector4(from.x, from.y, from.z, 1f));
            Shader.SetGlobalVector("_LeoFoot", new Vector4(0f, -900f, -9000f, 1f));
            // The whole place under the varnish the panel has now, so that she and it are of one paint.
            Shader.SetGlobalVector("_LeoAge", new Vector4(0.44f, 0.415f, 0.225f, 0.94f));
            Smile_(1f);
        }

        static void Smile_(float k) => Shader.SetGlobalFloat("_LeoSmile", k);

        // ---- drawing it ----

        protected override System.Action<ArtMesh>[] Parts(ArtScene s)
        {
            var all = new List<System.Action<ArtMesh>> { Near, Far_, Peaks, Waters, Span, Floor, Walls, Columns, Roof, Workroom, Pupil, Seat, Stones, Grass, m => Easel(m, s, "ml-wood", "picture-mona-lisa", 0.53f, 0.77f) };
            const int Groups = 6;
            for (var g = 0; g < Groups; g++) { var n = g; all.Add(m => Crags(m, n, Groups)); all.Add(m => Wood(m, n, Groups)); }
            return all.ToArray();
        }

        static float Spread(float t, float all) => (t < 0f ? -1f : 1f) * all * Mathf.Pow(Mathf.Abs(t), 1.9f);

        /// Red-brown earth by the road, as it is on the panel, that goes over into dull green.
        static Vector4 Soil(float x, float z)
        {
            float a = Under(x + 0.6f, z) - Under(x - 0.6f, z), b = Under(x, z + 0.6f) - Under(x, z - 0.6f), slope = Mathf.Sqrt(a * a + b * b) / 1.2f;
            float road = Smooth(1.7f, 0.8f, OnWay(x, z, out _) + 0.6f * (Noise(x * 1.1f, z * 1.1f, 8) - 0.5f));
            float red = Smooth(150f, 95f, z + 0.35f * Mathf.Abs(x)) * Smooth(10f, 45f, z) * Smooth(0.30f, 0.62f, Noise(x * 0.035f, z * 0.035f, 11) + 0.25f);
            red *= 0.78f;
            return new Vector4(0.26f * (Noise(x * 0.11f, z * 0.11f, 9) - 0.5f) + 0.12f * (Noise(x * 0.9f, z * 0.9f, 10) - 0.5f) + 0.16f * road, 0f, 0f, Mathf.Clamp01(Mathf.Max(Mathf.Max(red, 0.75f * road), 0.8f * Smooth(0.6f, 1.1f, slope)) + 0.2f * (Noise(x * 0.4f, z * 0.4f, 12) - 0.5f)));
        }

        void Near(ArtMesh m)
        {
            m.Zone("land");
            int n = ArtLevel.Light ? 170 : 330;
            const float All = Round + 66f;
            Vector2 P(float u, float v) => W(-6f + Spread(u * 2f - 1f, All), 60f + Spread(v * 2f - 1f, All));
            float H(Vector2 p) => House(p.x, p.y) ? -0.5f : Under(p.x, p.y);
            m.Grid("ml-turf", n, n, (u, v) => { var p = P(u, v); return V(p.x, H(p), p.y); }, (u, v) => P(u, v), p => Vector3.up, (u, v) => { var p = P(u, v); return Soil(p.x, p.y); });
            // Around the house the ground is drawn finer, since one stands on it.
            m.Grid("ml-turf", 90, 110, (u, v) => { float x = Mathf.Lerp(-24f, 14f, u), z = Mathf.Lerp(-16f, 30f, v); return V(x, H(W(x, z)) + 0.015f, z); }, (u, v) => W(Mathf.Lerp(-24f, 14f, u), Mathf.Lerp(-16f, 30f, v)), p => Vector3.up, (u, v) => Soil(Mathf.Lerp(-24f, 14f, u), Mathf.Lerp(-16f, 30f, v)));
        }

        void Far_(ArtMesh m)
        {
            m.Zone("far land");
            int around = ArtLevel.Light ? 180 : 360, out_ = ArtLevel.Light ? 40 : 90;
            Vector2 P(float u, float v)
            {
                float t = u * 2f - 1f, a = Mathf.PI * (0.42f * t + 0.58f * t * t * t), r = Mathf.Lerp(Round + 40f, 3300f, v * v * 0.8f + v * 0.2f);
                return W(r * Mathf.Sin(a), r * Mathf.Cos(a));
            }
            m.Grid("ml-hill", around, out_, (u, v) => { var p = P(u, v); return V(p.x, Beyond(p.x, p.y) - 0.4f, p.y); }, (u, v) => P(u, v), p => Vector3.up, (u, v) =>
            {
                var p = P(u, v);
                return new Vector4(0.24f * (Relief(p.x * 0.011f, p.y * 0.011f, 51) - 0.6f), 0f, 0f, Smooth(0.45f, 0.75f, Noise(p.x * 0.012f, p.y * 0.012f, 52)));
            });
        }

        /// Where the painter's eye was.
        static readonly Vector3 easel = new Vector3(0f, 1.62f, 0f);

        /// The mountains at the end of it all: a ring so far off that both eyes see it alike, with his own soft peaks on it.
        void Peaks(ArtMesh m)
        {
            m.Zone("soft peaks");
            const float Away = 2900f;
            m.Grid("ml-distance", 220, 6, (u, v) =>
            {
                var a = (u * 2f - 1f) * Mathf.PI;
                return V(easel.x + Away * Mathf.Sin(a), easel.y + (395f - Mathf.Lerp(436f, 180f, v)) / 3193f * Away, easel.z + Away * Mathf.Cos(a));
            }, (u, v) => new Vector2(u, v), p => easel - p, (u, v) => Vector4.zero);
        }

        /// The river: out of the hills on the right, under the bridge, and away toward the lower edge of the panel.
        static readonly Vector3[] river = { V(62f, 0f, 470f), V(44f, 0f, 420f), V(56f, 0f, 380f), V(38f, 0f, 340f), V(26f, 0f, 300f), V(28f, 0f, 262f), V(29f, 0f, 230f), V(36f, 0f, 200f), V(54f, 0f, 178f), V(82f, 0f, 168f), V(120f, 0f, 166f) };

        static readonly Vector3[] flow = Flow();
        static Vector3[] Flow()
        {
            var all = new Vector3[61];
            for (var i = 0; i <= 60; i++) all[i] = ArtMesh.Through(river, i / 60f * (river.Length - 1));
            return all;
        }

        /// How far the middle of the river is from there, and how far along it that is, 0 to 1.
        static float OnRiver(float x, float z, out float v)
        {
            float best = 1e9f;
            v = 0f;
            for (var i = 1; i <= 60; i++)
            {
                Vector3 a = flow[i - 1], d = flow[i] - a;
                float t = Mathf.Clamp01(((x - a.x) * d.x + (z - a.z) * d.z) / (d.x * d.x + d.z * d.z)), px = a.x + d.x * t - x, pz = a.z + d.z * t - z, far = px * px + pz * pz;
                if (far < best) { best = far; v = (i - 1 + t) / 60f; }
            }
            return Mathf.Sqrt(best);
        }

        void Waters(ArtMesh m)
        {
            m.Zone("soft water");
            m.Grid("ml-water", 150, 90, (u, v) => V(Mathf.Lerp(-150f, 22f, u), Lake, Mathf.Lerp(286f, 420f, v)), (u, v) => new Vector2(u, v), p => Vector3.up, (u, v) => new Vector4(Mathf.Clamp01((Lake - Under(Mathf.Lerp(-150f, 22f, u), Mathf.Lerp(286f, 420f, v))) / 2.2f), 0f, 0f, 0f));
            m.Zone("far water");
            m.Grid("ml-water", 110, 90, (u, v) => V(Mathf.Lerp(-480f, 60f, u), Lake - 0.03f, Mathf.Lerp(290f, 860f, v)), (u, v) => new Vector2(u, v), p => Vector3.up, (u, v) => new Vector4(Mathf.Clamp01((Lake - Under(Mathf.Lerp(-480f, 60f, u), Mathf.Lerp(290f, 860f, v))) / 2.2f), 0f, 0f, 0f));
            m.Grid("ml-water", 90, 90, (u, v) => V(Mathf.Lerp(-140f, 680f, u), High, Mathf.Lerp(840f, 2580f, v)), (u, v) => new Vector2(u, v), p => Vector3.up, (u, v) => new Vector4(Mathf.Clamp01((High - Beyond(Mathf.Lerp(-140f, 680f, u), Mathf.Lerp(840f, 2580f, v))) / 3f), 0f, 0f, 0f));
            m.Zone("soft river");
            const int Steps = 150;
            m.Grid("ml-water", 18, Steps, (u, v) =>
            {
                Vector3 p = ArtMesh.Through(river, v * (river.Length - 1)), q = ArtMesh.Through(river, Mathf.Min(v * (river.Length - 1) + 0.05f, river.Length - 1)), o = ArtMesh.Through(river, Mathf.Max(v * (river.Length - 1) - 0.05f, 0f));
                var d = (q - o).normalized;
                const float wide = 24f;
                p += V(d.z, 0f, -d.x) * ((u - 0.5f) * wide);
                return V(p.x, Bed(v), p.z);
            }, (u, v) => new Vector2(u, v), p => Vector3.up, (u, v) =>
            {
                // Its edge lies where the bank comes up out of it.
                Vector3 p = ArtMesh.Through(river, v * (river.Length - 1)), q = ArtMesh.Through(river, Mathf.Min(v * (river.Length - 1) + 0.05f, river.Length - 1)), o = ArtMesh.Through(river, Mathf.Max(v * (river.Length - 1) - 0.05f, 0f));
                var d = (q - o).normalized;
                p += V(d.z, 0f, -d.x) * ((u - 0.5f) * 24f);
                return new Vector4(Mathf.Clamp01((Bed(v) - Under(p.x, p.z)) / 2.2f), 0f, 0f, 0f);
            });
        }

        /// How high the river stands: it only ever goes down.
        static float Bed(float v) => Mathf.Lerp(-21.6f, -24.6f, Smooth(0f, 0.75f, v));

        /// The bridge: four low arches of brown stone, and a roadway one can walk over.
        void Span(ArtMesh m)
        {
            m.Zone("bridge");
            const int Arches = 4;
            const float Half = 11.8f, Wide = 1.62f, Foot = -26.4f;
            float Under_(float x)
            {
                // The underside: high in the middle of each arch and down to the river at each pier.
                float t = (x + Half * 0.86f) / (Half * 1.72f) * Arches, f = t - Mathf.Floor(t);
                if (t <= 0f || t >= Arches) return Foot;
                var q = (f - 0.5f) / 0.41f;
                return Mathf.Abs(q) >= 1f ? Foot : -24.4f + 2.65f * Mathf.Sqrt(1f - q * q);
            }
            foreach (var s in new[] { -1f, 1f })
            {
                m.Grid("ml-stone", 220, 10, (u, v) =>
                {
                    float x = Mathf.Lerp(-Half, Half, u), low = Under_(x), top = Deck(Bridge.x + x) + 0.62f;
                    return V(Bridge.x + x, Mathf.Lerp(low, top, v), Bridge.z + s * (Wide + 0.10f + 0.035f * (Noise(x * 2f + 40f, v * 9f + s, 61) - 0.5f)));
                }, (u, v) => new Vector2(u * Half * 2f, v * 5f), p => V(0f, 0f, s), (u, v) => new Vector4(0.30f * (Hash((int)(u * 46f), (int)(v * 9f), 62) - 0.5f) - 0.14f * (1f - v), 0f, 0f, 0f));
                m.Box("ml-stone", V(Bridge.x, Bridge.y + 0.50f, Bridge.z + s * (Wide - 0.02f)), V(Half * 1.86f, 0.42f, 0.26f));
            }
            m.Grid("ml-stone", 220, 4, (u, v) => { var x = Mathf.Lerp(-Half, Half, u); return V(Bridge.x + x, Under_(x), Bridge.z + (v - 0.5f) * 2f * (Wide + 0.1f)); }, (u, v) => new Vector2(u * Half * 2f, v * 3f), p => Vector3.down, (u, v) => new Vector4(-0.20f, 0f, 0f, 0f));
            m.Grid("ml-path", 80, 8, (u, v) => { var x = Mathf.Lerp(-Half - 0.6f, Half + 0.6f, u); return V(Bridge.x + x, Deck(Bridge.x + x), Bridge.z + (v - 0.5f) * 2f * Wide); }, (u, v) => new Vector2(u * Half * 2f, v * 3f), p => Vector3.up, (u, v) => new Vector4(0.2f * (Noise(u * 40f, v * 6f, 63) - 0.5f), 0f, 0f, 0f));
        }

        // ---- the house ----

        void Tiles(ArtMesh m, string look, float x0, float x1, float z0, float z1, float y, float size, int seed)
        {
            int nx = Mathf.Max(1, Mathf.RoundToInt((x1 - x0) / size)), nz = Mathf.Max(1, Mathf.RoundToInt((z1 - z0) / size));
            float dx = (x1 - x0) / nx, dz = (z1 - z0) / nz;
            for (var i = 0; i < nx; i++)
                for (var j = 0; j < nz; j++)
                {
                    m.Tone = new Vector4((Hash(i, j, seed) - 0.5f) * 0.20f, 0f, 0f, 0f);
                    float a = x0 + i * dx + 0.004f, b = x0 + (i + 1) * dx - 0.004f, c = z0 + j * dz + 0.004f, d = z0 + (j + 1) * dz - 0.004f;
                    m.Quad(look, V(a, y, c), V(a, y, d), V(b, y, d), V(b, y, c), V(a, y + 9f, c));
                }
            m.Tone = Vector4.zero;
        }

        void Floor(ArtMesh m)
        {
            m.Zone("land");
            m.Own = 0.55f;
            m.Quad("ml-joint", V(Left - 0.2f, -0.005f, Studio), V(Left - 0.2f, -0.005f, Wall_), V(Right + 0.2f, -0.005f, Wall_), V(Right + 0.2f, -0.005f, Studio), V(0f, 9f, 0f));
            Tiles(m, "ml-floor", Left, Right, Back, Wall_, 0f, 0.26f, 3);
            Tiles(m, "ml-floor", Left, Right, Studio, Back, 0f, 0.26f, 4);
            // The step from the loggia down to the way.
            m.Box("ml-stone", V(Left - 0.36f, -0.10f, 0.4f), V(0.50f, 0.18f, 1.7f));
            // What her chair stands on: painters raised a sitter so that her eyes came level with theirs.
            m.Box("ml-wood", V(0.10f, 0.335f, 2.05f), V(1.90f, 0.05f, 1.55f));
            for (var k = 0; k < 9; k++) m.Box("ml-wood", V(-0.74f + 0.21f * k, 0.362f, 2.05f), V(0.200f, 0.012f, 1.54f));
            m.Box("ml-wood", V(0.10f, 0.155f, 1.30f), V(1.86f, 0.31f, 0.05f));
            m.Box("ml-wood", V(-0.82f, 0.155f, 2.05f), V(0.05f, 0.31f, 1.50f));
            m.Box("ml-wood", V(1.02f, 0.155f, 2.05f), V(0.05f, 0.31f, 1.50f));
            m.Box("ml-wood", V(-1.02f, 0.09f, 1.85f), V(0.34f, 0.18f, 0.80f));
            // A bench on either side of her, from the platform to the wall: so nobody comes round behind a sitter.
            foreach (var (a, b) in new[] { (Left + 0.02f, -0.88f), (1.08f, Right - 0.02f) })
            {
                var mid = (a + b) * 0.5f;
                m.Box("ml-wood", V(mid, 0.475f, 2.26f), V(b - a, 0.05f, 0.40f));
                m.Box("ml-wood", V(mid, 0.38f, 2.12f), V(b - a - 0.16f, 0.11f, 0.03f));
                foreach (var x in new[] { a + 0.12f, mid, b - 0.12f }) m.Box("ml-wood", V(x, 0.225f, 2.26f), V(0.07f, 0.45f, 0.34f));
            }
            // What lies on them: cloth he had her sit beside, and pots of herbs from the garden.
            m.Box("ml-rose", V(-2.05f, 0.515f, 2.26f), V(0.46f, 0.03f, 0.30f));
            m.Box("ml-sleeve", V(-2.02f, 0.545f, 2.25f), V(0.40f, 0.03f, 0.27f));
            foreach (var x in new[] { -3.35f, 2.55f, 3.55f }) m.Turned("ml-clay", V(x, 0.50f, 2.28f), new[] { W(0.01f, 0f), W(0.085f, 0f), W(0.115f, 0.13f), W(0.125f, 0.15f), W(0.108f, 0.155f), W(0.100f, 0.13f), W(0.01f, 0.125f) }, 22);
            foreach (var x in new[] { -3.35f, 2.55f, 3.55f }) for (var k = 0; k < ArtLevel.Of(90); k++) Blade(m, "ml-grass", V(x, 0.62f, 2.28f) + V(0.07f * (Hash(k, 1, 98) - 0.5f), 0f, 0.07f * (Hash(k, 2, 98) - 0.5f)), Mathf.Lerp(0.09f, 0.24f, Hash(k, 3, 98)), 0.008f, Hash(k, 4, 98) * 6.28f, 0.35f + 0.5f * Hash(k, 5, 98), 0.16f * (Hash(k, 6, 98) - 0.5f));
        }

        /// A wall with holes in it, each from x0 to x1 and y0 to y1 with a round head if `round`. It runs along x at z, or along z at x.
        void Wall(ArtMesh m, string look, bool alongX, float at, float from, float to, float low, float high, float thick, (float a, float b, float y0, float y1, bool round)[] holes)
        {
            Vector3 O(float a, float y, float off) => alongX ? V(a, y, at + off) : V(at + off, y, a);
            bool Hole(float a, float y)
            {
                foreach (var h in holes)
                {
                    if (a <= h.a || a >= h.b || y <= h.y0) continue;
                    var r = (h.b - h.a) * 0.5f;
                    var top = h.round ? h.y1 + Mathf.Sqrt(Mathf.Max(0f, r * r - (a - h.a - r) * (a - h.a - r))) : h.y1;
                    if (y < top) return true;
                }
                return false;
            }
            var marks = new SortedSet<float> { from, to };
            for (var a = from; a < to; a += 0.30f) marks.Add(a);
            foreach (var h in holes) for (var k = 0; k <= 20; k++) marks.Add(Mathf.Lerp(h.a, h.b, k / 20f));
            var line = new List<float>(marks);
            foreach (var s in new[] { -0.5f, 0.5f })
                for (var i = 1; i < line.Count; i++)
                {
                    float a = line[i - 1], b = line[i], mid = (a + b) * 0.5f;
                    if (b - a < 1e-4f) continue;
                    // From the floor up: solid, then a hole, then solid again.
                    float Top(float x, float y0, float y1, bool round, float ha, float hb) { var r = (hb - ha) * 0.5f; return round ? y1 + Mathf.Sqrt(Mathf.Max(0f, r * r - (x - ha - r) * (x - ha - r))) : y1; }
                    var open = false;
                    foreach (var h in holes)
                    {
                        if (mid <= h.a || mid >= h.b) continue;
                        open = true;
                        if (h.y0 > low + 0.001f) m.Quad(look, O(a, low, s * thick), O(a, h.y0, s * thick), O(b, h.y0, s * thick), O(b, low, s * thick), O(mid, low, s * 9f));
                        float ta = Top(a, h.y0, h.y1, h.round, h.a, h.b), tb = Top(b, h.y0, h.y1, h.round, h.a, h.b);
                        if (high > Mathf.Max(ta, tb) + 0.001f) m.Quad(look, O(a, ta, s * thick), O(a, high, s * thick), O(b, high, s * thick), O(b, tb, s * thick), O(mid, high, s * 9f));
                        if (s > 0f)
                        {
                            m.Quad(look, O(a, ta, -0.5f * thick), O(a, ta, 0.5f * thick), O(b, tb, 0.5f * thick), O(b, tb, -0.5f * thick), O(mid, low - 9f, 0f));
                            if (h.y0 > low + 0.001f) m.Quad(look, O(a, h.y0, -0.5f * thick), O(a, h.y0, 0.5f * thick), O(b, h.y0, 0.5f * thick), O(b, h.y0, -0.5f * thick), O(mid, high + 9f, 0f));
                        }
                    }
                    if (!open) m.Quad(look, O(a, low, s * thick), O(a, high, s * thick), O(b, high, s * thick), O(b, low, s * thick), O(mid, low, s * 9f));
                }
            foreach (var h in holes)
                foreach (var e in new[] { h.a, h.b })
                    m.Quad(look, O(e, h.y0, -0.5f * thick), O(e, h.y1, -0.5f * thick), O(e, h.y1, 0.5f * thick), O(e, h.y0, 0.5f * thick), O((h.a + h.b) * 0.5f, h.y0, 0f));
        }

        void Walls(ArtMesh m)
        {
            m.Zone("house");
            m.Own = 0.55f;
            Wall(m, "ml-wall", true, Back, Left, Right, 0f, Ceiling, 0.24f, new[] { (-0.62f, 0.62f, 0f, 1.95f, true) });
            Wall(m, "ml-wall", true, Studio, Left, Right, 0f, Ceiling, 0.30f, new[] { (-2.9f, -1.8f, 1.0f, 2.0f, true), (1.8f, 2.9f, 1.0f, 2.0f, true) });
            Wall(m, "ml-wall", false, Right, Studio, Wall_ + 0.1f, 0f, Ceiling, 0.30f, new[] { (-1.6f, 1.2f, 1.05f, 1.75f, true) });
            Wall(m, "ml-wall", false, Left, Studio, Wall_ + 0.1f, 0f, Ceiling, 0.30f, new[] { (-0.32f, 1.12f, 0f, 2.05f, true), (-6.6f, -5.2f, 1.0f, 1.9f, true) });
            // The doorway's stone frame.
            foreach (var s in new[] { -1f, 1f }) m.Box("ml-stone", V(s * 0.70f, 0.98f, Back + 0.13f), V(0.14f, 1.96f, 0.05f));
            for (var k = 0; k < 14; k++) { float a = (k + 0.5f) / 14f * 3.14159f; m.Box("ml-stone", V(0.70f * Mathf.Cos(a), 1.95f + 0.70f * Mathf.Sin(a), Back + 0.13f), V(0.13f, 0.13f, 0.05f)); }
        }

        /// The low wall behind her and its small columns, and the arches they carry. On the panel only their bases are left, at both edges.
        void Columns(ArtMesh m)
        {
            m.Zone("house");
            m.Own = 0.40f;
            m.Box("ml-parapet", V(0f, Sill * 0.5f - 0.03f, Wall_ + 0.17f), V(Right - Left, Sill - 0.06f, 0.30f));
            m.Box("ml-parapet", V(0f, Sill - 0.035f, Wall_ + 0.15f), V(Right - Left, 0.07f, 0.44f));
            var step = 1.24f;
            for (var k = -3; k < 3; k++)
            {
                var x = (k + 0.5f) * step;
                m.Turned("ml-column", V(x, Sill, Wall_ + 0.15f), new[] { W(0.112f, 0f), W(0.112f, 0.030f), W(0.118f, 0.042f), W(0.118f, 0.060f), W(0.098f, 0.070f), W(0.090f, 0.080f), W(0.102f, 0.092f), W(0.102f, 0.106f), W(0.078f, 0.116f), W(0.072f, 0.135f), W(0.066f, 1.16f), W(0.074f, 1.17f), W(0.074f, 1.185f), W(0.068f, 1.19f) }, 24);
                m.Turned("ml-column", V(x, Sill + 1.19f, Wall_ + 0.15f), new[] { W(0.068f, 0f), W(0.074f, 0.03f), W(0.088f, 0.08f), W(0.112f, 0.12f), W(0.112f, 0.13f) }, 24);
                m.Box("ml-column", V(x, Sill + 1.345f, Wall_ + 0.15f), V(0.25f, 0.05f, 0.25f));
            }
            var holes = new List<(float, float, float, float, bool)>();
            for (var k = -3; k <= 3; k++) holes.Add((Mathf.Max(Left + 0.01f, k * step - 0.535f), Mathf.Min(Right - 0.01f, k * step + 0.535f), Sill + 1.36f, Sill + 1.40f, true));
            Wall(m, "ml-wall", true, Wall_ + 0.15f, Left, Right, Sill + 1.37f, Ceiling, 0.22f, holes.ToArray());
        }

        void Roof(ArtMesh m)
        {
            m.Zone("house");
            m.Own = 0.34f;
            // Boards on beams, painted once, a little faded.
            m.Quad("ml-board", V(Left - 0.2f, Ceiling, Studio), V(Left - 0.2f, Ceiling, Wall_ + 0.3f), V(Right + 0.2f, Ceiling, Wall_ + 0.3f), V(Right + 0.2f, Ceiling, Studio), V(0f, -9f, 0f));
            for (var k = 0; k < 13; k++) { var z = Studio + 0.5f + k * 0.96f; m.Box("ml-beam", V(0f, Ceiling - 0.09f, z), V(Right - Left, 0.18f, 0.15f)); }
            m.Own = 0f;
            foreach (var s in new[] { -1f, 1f })
            {
                m.Grid("ml-tile", 80, 24, (u, v) =>
                {
                    float x = Mathf.Lerp(Left - 0.65f, Right + 0.65f, u), t = v, z = Mathf.Lerp(-2.4f, s > 0f ? Wall_ + 0.85f : Studio - 0.55f, t);
                    return V(x, 5.35f - 1.95f * t + 0.045f * Mathf.Abs(Mathf.Sin(u * 80f * 0.5f * 3.14159f)), z);
                }, (u, v) => new Vector2(v * 6f, u * 10f), p => Vector3.up + V(0f, 0f, s * 0.3f), (u, v) => new Vector4(0.22f * (Hash((int)(u * 40f), (int)(v * 14f), 71) - 0.5f), 0f, 0f, 0f));
                // Its underside, where it stands out over the wall.
                m.Quad("ml-beam", V(Left - 0.65f, 3.36f, s > 0f ? Wall_ + 0.86f : Studio - 0.56f), V(Left - 0.65f, 3.52f, s > 0f ? Wall_ + 0.2f : Studio), V(Right + 0.65f, 3.52f, s > 0f ? Wall_ + 0.2f : Studio), V(Right + 0.65f, 3.36f, s > 0f ? Wall_ + 0.86f : Studio - 0.56f), V(0f, -9f, 0f));
            }
            foreach (var x in new[] { Left - 0.14f, Right + 0.14f })
                m.Grid("ml-wall", 24, 1, (u, v) => { var z = Mathf.Lerp(Studio, Wall_ + 0.25f, u); var t = z > -2.4f ? (z + 2.4f) / (Wall_ + 3.25f) : (-2.4f - z) / (-2.4f - Studio + 0.55f); return V(x, Mathf.Lerp(Ceiling - 0.02f, 5.32f - 1.95f * t, v), z); }, (u, v) => new Vector2(u * 12f, v * 2f), p => V(x < 0f ? -1f : 1f, 0f, 0f));
        }

        /// The room behind: a long table with what he worked with, and shelves.
        void Workroom(ArtMesh m)
        {
            m.Zone("house");
            m.Own = 0.50f;
            m.Box("ml-wood", V(-2.2f, 0.80f, Studio + 0.75f), V(2.9f, 0.06f, 0.85f));
            foreach (var x in new[] { -3.5f, -0.9f }) foreach (var z in new[] { 0.42f, 1.08f }) m.Box("ml-wood", V(x, 0.39f, Studio + z), V(0.08f, 0.78f, 0.08f));
            string[] looks = { "ml-red", "ml-sleeve", "ml-dress", "ml-blue", "ml-linen", "ml-path" };
            for (var k = 0; k < 9; k++)
            {
                var at = V(-3.35f + 0.28f * k, 0.83f, Studio + 0.55f + 0.30f * Hash(k, 1, 73));
                m.Turned("ml-clay", at, new[] { W(0.040f, 0f), W(0.058f, 0.02f), W(0.066f, 0.045f), W(0.060f, 0.046f), W(0.052f, 0.030f) }, 18);
                m.Ball(looks[k % 6], at + Vector3.up * 0.030f, V(0.052f, 0.016f, 0.052f), k, 0.2f, false, 6, 12);
            }
            for (var k = 0; k < 3; k++) m.Box("ml-wood", V(Right - 0.32f, 1.0f + 0.5f * k, Studio + 1.9f), V(0.34f, 0.035f, 2.4f));
            for (var k = 0; k < 40; k++)
            {
                int row = k % 3; var z = Studio + 0.85f + 2.1f * Hash(k, 2, 74);
                if (Hash(k, 3, 74) < 0.5f) m.Turned("ml-clay", V(Right - 0.32f, 1.02f + 0.5f * row, z), new[] { W(0.035f, 0f), W(0.055f, 0.05f), W(0.050f, 0.11f), W(0.026f, 0.15f), W(0.032f, 0.17f) }, 14);
                else m.Box(looks[k % 6], V(Right - 0.30f, 1.02f + 0.5f * row + 0.10f, z), V(0.22f, 0.20f, 0.04f), 4f);
            }
        }

        public static readonly Vector3 Twin = new Vector3(1.55f, 1.25f, -6.55f);

        /// A pupil painted the same picture beside him. Here that panel is only begun: a white ground, and her outline in thin lines.
        void Pupil(ArtMesh m)
        {
            m.Zone("house");
            m.Own = 0.55f;
            var toward = V(-0.55f, 0f, 1f).normalized;
            var across = V(-toward.z, 0f, toward.x);
            Vector3 foot = V(Twin.x, 0f, Twin.z), up = Vector3.up;
            const float W_ = 0.57f, H_ = 0.763f;
            m.Bar("ml-wood", foot - across * 0.30f - toward * 0.1f, Twin - across * 0.19f + up * 0.70f, 0.045f);
            m.Bar("ml-wood", foot + across * 0.30f - toward * 0.1f, Twin + across * 0.19f + up * 0.70f, 0.045f);
            m.Bar("ml-wood", foot - toward * 0.75f, Twin + up * 0.70f - toward * 0.05f, 0.045f);
            m.Bar("ml-wood", Twin - across * 0.34f - up * 0.41f, Twin + across * 0.34f - up * 0.41f, 0.05f);
            Vector3 On(float x, float y, float off) => Twin + across * ((x - 0.5f) * W_) + up * ((0.5f - y) * H_) + toward * off;
            m.Quad("ml-linen", On(0f, 1f, 0.030f), On(0f, 0f, 0.030f), On(1f, 0f, 0.030f), On(1f, 1f, 0.030f), Twin + toward);
            m.Quad("ml-wood", On(0f, 1f, 0f), On(0f, 0f, 0f), On(1f, 0f, 0f), On(1f, 1f, 0f), Twin - toward);
            foreach (var line in Outline)
                for (var k = 1; k < line.Length; k++)
                    for (var n = 0; n < 4; n++)
                    {
                        // Drawn as a smooth curve through its points.
                        Vector2 P(float t) { Vector2 a = line[Mathf.Max(k - 2, 0)], b = line[k - 1], c = line[k], d = line[Mathf.Min(k + 1, line.Length - 1)]; return 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t); }
                        Vector2 p = P(n / 4f), q = P((n + 1) / 4f);
                        m.Limb("ml-shoe", On(p.x, p.y, 0.031f), On(q.x, q.y, 0.031f), 0.0011f, 0.0011f, Vector3.zero, 4);
                    }
        }

        /// Read off the panel: across and down, each from 0 to 1.
        static readonly Vector2[][] Outline =
        {
            new[] { W(0.40f, 0.17f), W(0.385f, 0.22f), W(0.40f, 0.28f), W(0.44f, 0.325f), W(0.485f, 0.335f), W(0.53f, 0.305f), W(0.555f, 0.25f), W(0.555f, 0.18f), W(0.52f, 0.125f), W(0.46f, 0.115f), W(0.41f, 0.145f), W(0.40f, 0.17f) },
            new[] { W(0.33f, 0.42f), W(0.335f, 0.30f), W(0.345f, 0.18f), W(0.40f, 0.09f), W(0.48f, 0.07f), W(0.56f, 0.095f), W(0.605f, 0.17f), W(0.62f, 0.28f), W(0.645f, 0.38f) },
            new[] { W(0.425f, 0.33f), W(0.42f, 0.40f), W(0.37f, 0.44f) }, new[] { W(0.545f, 0.30f), W(0.56f, 0.38f), W(0.62f, 0.42f) },
            new[] { W(0.37f, 0.44f), W(0.43f, 0.49f), W(0.52f, 0.48f), W(0.60f, 0.42f) },
            new[] { W(0.33f, 0.42f), W(0.24f, 0.50f), W(0.17f, 0.62f), W(0.12f, 0.76f), W(0.13f, 0.88f), W(0.16f, 0.98f) },
            new[] { W(0.645f, 0.38f), W(0.75f, 0.44f), W(0.83f, 0.54f), W(0.88f, 0.68f), W(0.87f, 0.82f), W(0.80f, 0.92f) },
            new[] { W(0.29f, 0.84f), W(0.38f, 0.80f), W(0.47f, 0.785f), W(0.56f, 0.80f), W(0.62f, 0.83f), W(0.58f, 0.86f), W(0.48f, 0.845f), W(0.40f, 0.86f) },
            new[] { W(0.62f, 0.83f), W(0.74f, 0.80f), W(0.84f, 0.75f) }, new[] { W(0.14f, 0.80f), W(0.24f, 0.86f), W(0.38f, 0.89f), W(0.50f, 0.88f) },
            new[] { W(0.435f, 0.205f), W(0.455f, 0.198f), W(0.475f, 0.207f) }, new[] { W(0.51f, 0.205f), W(0.53f, 0.198f), W(0.545f, 0.206f) },
            new[] { W(0.49f, 0.20f), W(0.495f, 0.245f), W(0.48f, 0.257f), W(0.50f, 0.260f) }, new[] { W(0.455f, 0.285f), W(0.485f, 0.291f), W(0.52f, 0.280f) },
            new[] { W(0f, 0.565f), W(0.10f, 0.56f), W(0.17f, 0.565f) }, new[] { W(0.86f, 0.56f), W(1f, 0.555f) },
            new[] { W(0f, 0.30f), W(0.09f, 0.26f), W(0.17f, 0.31f), W(0.26f, 0.28f), W(0.33f, 0.32f) }, new[] { W(0.64f, 0.27f), W(0.74f, 0.22f), W(0.84f, 0.25f), W(0.93f, 0.20f), W(1f, 0.24f) }
        };

        /// The low round-backed chair, a little well of turned posts: the painting shows one of its arms.
        void Seat(ArtMesh m)
        {
            m.Zone("house");
            m.Own = 0.55f;
            var c = V(Sitter.x + 0.03f, 0.368f, Sitter.z + 0.02f);
            m.Turned("ml-chair", c + Vector3.up * 0.44f, new[] { W(0.01f, 0f), W(0.300f, 0f), W(0.305f, 0.02f), W(0.300f, 0.045f), W(0.01f, 0.05f) }, 32);
            // It opens to the left, where she looked in from.
            Vector3 On(float a, float r, float y) => c + V(r * Mathf.Cos(a), y, r * Mathf.Sin(a));
            const float From = -2.15f, To = 2.15f;
            for (var k = 0; k < 15; k++)
            {
                var a = Mathf.Lerp(From, To, k / 14f);
                m.Turned("ml-chair", On(a, 0.300f, 0.48f), new[] { W(0.012f, 0f), W(0.016f, 0.03f), W(0.011f, 0.06f), W(0.017f, 0.12f), W(0.011f, 0.17f), W(0.014f, 0.21f) }, 10);
            }
            m.Grid("ml-chair", 60, 12, (u, v) =>
            {
                float a = Mathf.Lerp(From - 0.08f, To + 0.08f, u), b = v * 6.28318f;
                return On(a, 0.300f + 0.040f * Mathf.Cos(b), 0.700f + 0.018f * Mathf.Sin(b));
            }, (u, v) => new Vector2(u * 1.4f, v * 0.2f), p => { var d = p - c; var a = Mathf.Atan2(d.z, d.x); return p - On(a, 0.300f, 0.700f); });
            foreach (var a in new[] { -2.1f, -0.75f, 0.75f, 2.1f }) m.Turned("ml-chair", On(a, 0.26f, 0f), new[] { W(0.020f, 0f), W(0.028f, 0.03f), W(0.018f, 0.10f), W(0.028f, 0.22f), W(0.018f, 0.34f), W(0.026f, 0.44f) }, 14);
        }

        // ---- rocks and trees ----

        /// His mountains: tall, worn through, standing apart like teeth.
        void Crags(ArtMesh m, int group, int groups)
        {
            for (var i = group; i < crags.Count; i += groups)
            {
                var r = crags[i];
                var far = r.at.magnitude > 330f;
                m.Zone(far ? "far crags" : "rocks");
                var look = r.kind == 0 ? "ml-rock" : "ml-crag";
                int around = far ? 26 : 44, up = far ? 22 : 44;
                var parts = r.kind == 0 ? 5 : 3;
                for (var k = 0; k < parts; k++)
                {
                    float a0 = k * 2.1f + r.seed, w = r.wide * (k == 0 ? 1f : Mathf.Lerp(0.45f, 0.85f, Hash(r.seed, k, 37))), h = r.high * (k == 0 ? 1f : Mathf.Lerp(0.42f, 0.88f, Hash(r.seed, k, 32)));
                    var at = r.at + V(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * (k == 0 ? 0f : r.wide * 0.95f) + Vector3.down * (r.high * 0.06f);
                    var lean = V(0.16f * (Hash(r.seed, 3 + k, 31) - 0.5f), 1f, 0.16f * (Hash(r.seed, 6 + k, 31) - 0.5f)) * h * 1.06f;
                    int n = k, teeth = 2 + (int)(3f * Hash(r.seed, k, 38));
                    float Wide(float t, float v)
                    {
                        // Water has worn it: fluted along its height, in ledges, broad to near its top and rounded there.
                        float cut_ = Mathf.Abs(Mathf.Sin(t * (teeth + 0.5f) + r.seed * 1.7f + 1.4f * Noise(v * 3f + n, r.seed, 39))), step_ = v * 6f + 0.8f * Mathf.Sin(t * 2f + r.seed), ledge = step_ - Mathf.Floor(step_);
                        var shape = 0.66f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(v, 3f))) + 0.44f * Mathf.Pow(1f - v, 1.8f);
                        float rough = Noise(Mathf.Cos(t) * 2.2f + r.seed + 9f, Mathf.Sin(t) * 2.2f + v * 4f + n * 3f, 33) - 0.5f, fine = Noise(Mathf.Cos(t) * 7f + r.seed + 9f, Mathf.Sin(t) * 7f + v * 13f + n * 3f, 40) - 0.5f;
                        return w * shape * (0.62f + 0.42f * Mathf.Pow(cut_, 0.7f)) * (1f + 0.75f * rough + 0.24f * fine - 0.10f * ledge);
                    }
                    m.Grid(look, around, up, (u, v) =>
                    {
                        // Its top is uneven: some of its ribs reach higher than others.
                        float t = u * 6.28318f, y = v * (1f - 0.34f * Mathf.Lerp(Noise(Mathf.Cos(t) * 1.8f + r.seed, Mathf.Sin(t) * 1.8f + n, 36), 0.4f, Smooth(0.7f, 1f, v)) * Smooth(0f, 0.9f, v)), d = Wide(t, v);
                        return at + lean * y + V(Mathf.Cos(t) * d, 0f, Mathf.Sin(t) * d * 0.85f);
                    }, (u, v) => new Vector2(u * w * 3f, v * h), p => { var c = at + lean * Mathf.Clamp01((p.y - at.y) / lean.y); return p - c + Vector3.up * (0.02f * h); },
                    (u, v) => new Vector4(0.20f * (Hash((int)(v * 6f + 0.8f * Mathf.Sin(u * 12.566f + r.seed)), r.seed, 35) - 0.5f) - 0.26f * Mathf.Pow(1f - Mathf.Abs(Mathf.Sin(u * 6.28318f * (teeth + 0.5f) + r.seed * 1.7f + 1.4f * Noise(v * 3f + n, r.seed, 39))), 2f) + 0.10f * v, 0f, 0f, 0.6f * Mathf.Pow(1f - v, 2f)));
                }
            }
        }

        void Wood(ArtMesh m, int group, int groups)
        {
            m.Zone("soft trees " + group);
            for (var i = group; i < trees.Count; i += groups)
            {
                var t = trees[i];
                float h = t.high, away = t.at.magnitude;
                var close = away < (ArtLevel.Light ? 24f : 48f) || OnWay(t.at.x, t.at.z, out _) < 14f;
                // Farther off a crown needs fewer leaves, and larger ones, to be a crown and not a ball.
                var mid = !close && !ArtLevel.Light && (away < 130f || OnWay(t.at.x, t.at.z, out _) < 60f);
                var tone = 0.20f * (Hash(t.seed, 1, 65) - 0.5f);
                m.Tone = new Vector4(tone, 0f, 0f, 0f);
                m.Limb("ml-bark", t.at + Vector3.down * 0.4f, t.at + Vector3.up * (h * 0.6f), 0.024f * h, 0.010f * h, V(0.03f * h * (Hash(t.seed, 4, 65) - 0.5f), 0f, 0f), close ? 9 : 5);
                void Leaves(Vector3 at, Vector3 size, int k, int many, Vector3 grow, float scale = 1f)
                {
                    for (var l = 0; l < many; l++)
                    {
                        float y = Hash(l, k, t.seed) * 2f - 1f, b = Hash(l, k + 20, t.seed) * 6.2832f, r = Mathf.Sqrt(1f - y * y);
                        Vector3 out_ = V(r * Mathf.Cos(b), y, r * Mathf.Sin(b)), p = at + Vector3.Scale(out_, size) * Mathf.Lerp(0.80f, 1.10f, Hash(l, k + 40, t.seed));
                        Vector3 go_ = (out_ + grow + Vector3.Cross(out_, Vector3.up) * (Hash(l, k + 80, t.seed) - 0.5f)).normalized, face = (out_ + Vector3.up * 0.5f).normalized, side = Vector3.Cross(go_, face).normalized;
                        var big = (0.14f + 0.05f * Hash(l, k + 60, t.seed)) * scale;
                        m.Grid("ml-leaf", 1, 2, (a_, b_) => p + go_ * (b_ * big) + side * ((a_ - 0.5f) * big * (b_ > 0.4f && b_ < 0.6f ? 0.5f : 0.10f)), (a_, b_) => new Vector2(a_ * 0.1f, b_ * 0.1f), q => face, (a_, b_) => new Vector4(tone + 0.10f * y + 0.22f * (Hash(l, k + 90, t.seed) - 0.5f), 0.4f, 0f, 0f));
                    }
                }
                if (t.kind == 1)
                {
                    // A cypress: one dark flame.
                    m.Tone = new Vector4(tone - 0.08f, 0.10f, 0f, 0f);
                    m.Loft("ml-crown", new[] { t.at + V(0f, 0.08f * h, 0f), t.at + V(0f, 0.25f * h, 0f), t.at + V(0f, 0.55f * h, 0f), t.at + V(0f, 0.85f * h, 0f), t.at + V(0f, h, 0f) }, new[] { W(0.03f * h, 0.03f * h), W(0.105f * h, 0.105f * h), W(0.10f * h, 0.10f * h), W(0.05f * h, 0.05f * h), W(0.004f * h, 0.004f * h) }, Vector3.up, close ? 18 : 9, close ? 5 : 2);
                    if (close) for (var k = 0; k < 7; k++) Leaves(t.at + V(0f, h * (0.14f + 0.115f * k), 0f), V(0.108f * h * Mathf.Sin(0.7f + k * 0.36f), h * 0.075f, 0.108f * h * Mathf.Sin(0.7f + k * 0.36f)), k, ArtLevel.Of(520), Vector3.up * 1.6f);
                    continue;
                }
                for (var k = 0; k < 8; k++)
                {
                    float a = k * 2.4f + t.seed, u = (k + 0.5f) / 8f, w = h * Mathf.Lerp(0.19f, 0.28f, Hash(t.seed, 10 + k, 65));
                    Vector3 at = t.at + V(Mathf.Cos(a) * h * 0.24f * Mathf.Sin(0.4f + u * 2.6f), h * Mathf.Lerp(0.42f, 0.88f, u), Mathf.Sin(a) * h * 0.24f * Mathf.Sin(0.4f + u * 2.6f)), size = V(w, w * 0.80f, w);
                    m.Tone = new Vector4(tone - 0.04f, 0.15f, 0f, 0f);
                    m.Ball("ml-crown", at, size * (close ? 0.84f : mid ? 0.92f : 1f), t.seed * 7 + k, 0.24f, false, close || mid ? 10 : 6, close || mid ? 14 : 8);
                    if (mid) Leaves(at, size, k, 75, V(0f, -0.35f, 0f), 2.6f);
                    if (close) Leaves(at, size, k, ArtLevel.Of(330), V(0f, -0.35f, 0f));
                }
            }
            m.Tone = Vector4.zero;
        }

        void Stones(ArtMesh m)
        {
            m.Zone("soft stones");
            for (var k = 0; k < ArtLevel.Of(420); k++)
            {
                var f = Hash(k, 1, 81) * (way.Length - 1.01f);
                var p = Vector3.Lerp(way[(int)f], way[(int)f + 1], f - (int)f) + V((Hash(k, 2, 81) - 0.5f) * 9f, 0f, (Hash(k, 3, 81) - 0.5f) * 9f);
                if (House(p.x, p.z) || OnBridge(p.x, p.z)) continue;
                var r = Mathf.Lerp(0.03f, 0.26f, Mathf.Pow(Hash(k, 4, 81), 3f));
                if (OnWay(p.x, p.z, out _) < 0.9f + r) continue;
                m.Tone = new Vector4(0.24f * (Hash(k, 5, 81) - 0.5f), 0f, 0f, 0f);
                m.Ball("ml-rock", V(p.x, Under(p.x, p.z) + r * 0.2f, p.z), V(r * 1.3f, r * 0.8f, r), k, 0.28f, false, 7, 10);
            }
            m.Tone = Vector4.zero;
        }

        void Grass(ArtMesh m)
        {
            m.Zone("soft grass");
            for (var k = 0; k < ArtLevel.Of(15000); k++)
            {
                var f = Mathf.Pow(Hash(k, 5, 91), 1.7f) * (way.Length - 1.01f);
                var p = Vector3.Lerp(way[(int)f], way[(int)f + 1], f - (int)f);
                float x = p.x + 11f * (Hash(k, 6, 91) - 0.5f), z = p.z + 11f * (Hash(k, 7, 91) - 0.5f);
                if (House(x, z) || OnBridge(x, z) || OnWay(x, z, out _) < 0.85f || Noise(x * 0.4f, z * 0.4f, 92) < 0.30f) continue;
                var y = Under(x, z);
                if (y < Lake + 0.1f) continue;
                for (var b = 0; b < 3; b++)
                    Blade(m, k % 5 == 0 ? "ml-straw" : "ml-grass", V(x + 0.05f * b, y - 0.02f, z + 0.04f * (b - 1)), Mathf.Lerp(0.10f, 0.34f, Hash(k, 3 + b, 93)), 0.010f, Hash(k, b, 94) * 6.28f, 0.25f + 0.5f * Hash(k, b, 95), 0.16f * (Hash(k, b, 96) - 0.5f));
            }
            m.Tone = Vector4.zero;
        }
    }
}
