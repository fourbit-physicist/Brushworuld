using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Art
{
    /// Starry Night Over the Rhône as a river to stand beside: the bend of the quay with its gaslights, their gold on the
    /// water, two boats behind a heap of sand, a couple out walking, and the Great Bear where he wanted it.
    ///
    /// x is to the right and z into the picture. Lengths come from the canvas. The couple's heads lie well below the far
    /// water's edge, so he stood higher than they do: with people of an ordinary height he is up on the quay, a little over
    /// three meters above the bank, and ten meters from them. The boats, the sand and the edge of the water follow from
    /// that, and so does the far quay, up to its bend. What lies behind him and beyond the frame is ours.
    public sealed partial class Rhone : ArlesPlace
    {
        public const string SceneId = "rhone";

        /// How many of the canvas's pixels, 1900 across, make a radian straight ahead; where its middle is, and its horizon.
        const float Lens = 1581f, Middle = 950f, Level = 655f, Eye = 1.62f;
        const float Water = -3.6f, Edge = 1.6f;
        /// Which way he looked, in degrees from the north: toward the southwest.
        const float Looked = 225f;

        static readonly PaintedHouses.Trim Town = new PaintedHouses.Trim
        {
            wall = "rh-town", frame = "rh-frame", shutter = "rh-shutter", door = "rh-shutter", pane = "rh-pane", window = "rh-lit", stone = "rh-frame", roof = "rh-roof", iron = "rh-iron",
        };
        static readonly PaintedHouses.Trim TownBlue = Town.Walled("rh-townblue"), TownViolet = Town.Walled("rh-townviolet");

        static readonly Vector3 light = new Vector3(-0.30f, 0.80f, -0.42f).normalized;

        protected override string Paint => "rh-";
        protected override string SkyLook => "rh-sky";
        protected override string FloorLook => "rh-quay";
        protected override string ShadeLook => "rh-shade";
        protected override Vector3 Light => light;
        protected override ArtShade.Piece[] Shaded => new[]
        {
            new ArtShade.Piece { middle = new Vector3(2f, -2f, 11f), reach = 15f, deep = 50f },
            new ArtShade.Piece { middle = new Vector3(0f, 0f, 20f), reach = 74f, deep = 170f },
            new ArtShade.Piece { middle = new Vector3(1f, -1f, 6f), reach = 34f, deep = 40f },
        };

        public override void Ambient(out Color sky, out Color equator, out Color ground)
        {
            sky = new Color(0.16f, 0.26f, 0.38f);
            equator = new Color(0.20f, 0.26f, 0.32f);
            ground = new Color(0.18f, 0.20f, 0.18f);
        }

        protected override void Lay(ArtScene s) { }

        static readonly string[] Skies = { "#0b1630", "#112448", "#18386a", "#265286", "#3f74a2", "#74a6b4" };
        static readonly string[] Blues = { "#091228", "#10224c", "#183876", "#2c569a", "#6488b0" };
        static readonly string[] Golds = { "#4c5a20", "#9a8420", "#e2b02a", "#fbe07a" };

        // ---- from the canvas to the place ----

        static Vector3 Toward(float right, float up)
        {
            float a = right * Mathf.Deg2Rad, b = up * Mathf.Deg2Rad;
            return V(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Sin(b), Mathf.Cos(a) * Mathf.Cos(b));
        }

        static Vector3 Through(float px, float py) => V((px - Middle) / Lens, (Level - py) / Lens, 1f).normalized;

        static readonly Vector3 Painter = new Vector3(0f, Eye, 0f);

        /// The edge of the quay, at the water, from the right around the bend to the far shore. Water lies to the right of
        /// whoever walks it this way, which is on his side of it all along.
        static readonly Vector2[] Bank =
        {
            W(220f, -200f), W(150f, -60f), W(80f, -10f), W(32f, Edge), W(-10f, Edge), W(-15.5f, 4.6f), W(-19f, 12f), W(-21.5f, 30f), W(-26.5f, 57f), W(-30f, 85f), W(-31f, 115f),
            W(-28f, 150f), W(-19f, 210f), W(-4f, 268f), W(27f, 285f), W(62f, 262f), W(142f, 236f), W(230f, 170f), W(300f, 60f), W(330f, -150f),
        };

        /// Where a line of sight at that place of the canvas comes over the quay.
        static Vector2 OnQuay(float px, float back)
        {
            var way = W((px - Middle) / Lens, 1f);
            for (var i = 5; i < Bank.Length - 1; i++)
            {
                Vector2 d = Bank[i + 1] - Bank[i], land = W(-d.y, d.x).normalized, a = Bank[i] + land * back;
                var cross = way.x * d.y - way.y * d.x;
                if (Mathf.Abs(cross) < 1e-5f) continue;
                float far = (a.x * d.y - a.y * d.x) / cross, on = (a.x * way.y - a.y * way.x) / cross;
                if (far > 1f && on >= -0.02f && on <= 1.02f) return way * far;
            }
            return way * 280f;
        }

        /// Each light of the canvas: where it stands across it, how far down its ladder of gold comes, and how large it burns.
        static readonly Vector3[] Gas =
        {
            new Vector3(330f, 1200f, 1.0f), new Vector3(525f, 1060f, 1.0f), new Vector3(722f, 1080f, 0.9f), new Vector3(868f, 1020f, 0.9f), new Vector3(1055f, 1030f, 0.7f), new Vector3(1092f, 1020f, 0.6f), new Vector3(1207f, 1000f, 0.6f),
            new Vector3(1258f, 1010f, 0.6f), new Vector3(1304f, 1000f, 0.6f), new Vector3(1376f, 0f, 0.5f), new Vector3(1530f, 800f, 0.5f), new Vector3(1684f, 1060f, 0.8f), new Vector3(1776f, 1110f, 0.9f), new Vector3(1862f, 1080f, 0.9f),
            // Beyond the frame on the right.
            new Vector3(2120f, 1060f, 0.8f), new Vector3(2420f, 1040f, 0.8f), new Vector3(2900f, 1080f, 0.8f), new Vector3(3700f, 1060f, 0.8f),
        };

        const float Post = 3.3f;
        /// The lamp he worked by, two along the walk to the left, and one behind.
        static readonly Vector3[] NearGas = { new Vector3(-1.9f, Post, -1.1f), new Vector3(-23.6f, Post, 23f), new Vector3(-28.2f, Post, 48f), new Vector3(13f, Post, -8f) };
        readonly List<Vector4> ladders = new List<Vector4>();
        readonly List<(Vector3 at, float big)> far = new List<(Vector3, float)>();

        protected override void Sky()
        {
            Shader.SetGlobalTexture("_ArtStrokes", Resources.Load<Texture2D>(ArtMaterials.Strokes));
            Shader.SetGlobalVectorArray("_RhoneSky", Pigments(Skies));
            Shader.SetGlobalVectorArray("_RhoneBlue", Pigments(Blues));
            Shader.SetGlobalVectorArray("_RhoneGold", Pigments(Golds));
            Shader.SetGlobalVector("_ArtMoonDir", root.TransformDirection(light));
            Shader.SetGlobalVector("_ArtMoonColor", new Color(0.52f, 0.62f, 0.72f).linear);
            Shader.SetGlobalVector("_ArtAir", new Color(0.24f, 0.32f, 0.42f).linear);
            var mist = ArtMaterials.Hex("#16304e").linear;
            Shader.SetGlobalVector("_ArtMist", new Vector4(mist.r, mist.g, mist.b, 0.0016f));
            ArtBreeze.Blow(root, 0.7f, 0.3f, 0.25f);
            Shader.SetGlobalVector("_ArtDusk", new Vector4(0f, 0f, 0f, 0f));
            var ahead = root.TransformDirection(Vector3.forward);
            Shader.SetGlobalVector("_RhoneFrom", new Vector4(root.position.x, root.position.z, 0f, 0f));
            Shader.SetGlobalVector("_RhoneTune", new Vector4(root.TransformPoint(V(0f, Water, 0f)).y, ahead.x, ahead.z, 0f));
            Light_();
            Rings();
            See(Painter);
        }

        /// Where every ladder of gold hangs from.
        void Light_()
        {
            ladders.Clear();
            far.Clear();
            foreach (var g in Gas)
            {
                var at = OnQuay(g.x, 2.2f);
                far.Add((V(at.x, Post, at.y), g.z));
                if (g.y > 0f) ladders.Add(new Vector4(at.x, Post, at.y, Lens * (Eye - Water) / (g.y - Level)));
            }
            foreach (var g in NearGas) if (g.z > 10f) ladders.Add(new Vector4(g.x, g.y, g.z, 9f));
            var all = new Vector4[24];
            for (var i = 0; i < ladders.Count; i++)
            {
                var p = root.TransformPoint(ladders[i]);
                all[i] = new Vector4(p.x, p.y, p.z, ladders[i].w);
            }
            Shader.SetGlobalVectorArray("_RhoneLamp", all);
        }

        void See(Vector3 head)
        {
            var p = root.TransformPoint(head);
            Shader.SetGlobalVector("_RhoneEye", new Vector4(p.x, p.y, p.z, 0f));
            Mirror(head);
        }

        // ---- the bank ----

        static readonly Vector2[] Shoreline =
        {
            W(-15.5f, 4.6f), W(-13f, 8.2f), W(-10.4f, 11.2f), W(-7.7f, 12.8f), W(-4.7f, 13.7f), W(-2.6f, 15.7f), W(-1.2f, 18.2f), W(0.8f, 19.7f), W(4.6f, 20.2f), W(6.2f, 18.6f), W(7.2f, 16.6f), W(8.4f, 14.2f), W(11.5f, 11.2f), W(16f, 7.6f), W(22f, 4f), W(28f, Edge),
        };

        /// How far out the bank reaches at `x`: past it lies the river.
        static float Shore(float x)
        {
            if (x <= Shoreline[0].x || x >= Shoreline[Shoreline.Length - 1].x) return Edge;
            var i = 0;
            while (x > Shoreline[i + 1].x) i++;
            Vector2 p = Shoreline[Mathf.Max(i - 1, 0)], a = Shoreline[i], b = Shoreline[i + 1], q = Shoreline[Mathf.Min(i + 2, Shoreline.Length - 1)];
            var t = (x - a.x) / (b.x - a.x);
            // Around the corners without leaving the points.
            float ma = (b.y - p.y) / Mathf.Max(b.x - p.x, 0.1f) * (b.x - a.x), mb = (q.y - a.y) / Mathf.Max(q.x - a.x, 0.1f) * (b.x - a.x), t2 = t * t, t3 = t2 * t;
            return (2f * t3 - 3f * t2 + 1f) * a.y + (t3 - 2f * t2 + t) * ma + (3f * t2 - 2f * t3) * b.y + (t3 - t2) * mb;
        }

        static float Heap(float x, float z, float cx, float cz, float wide, float high, float seed)
        {
            float dx = (x - cx) / wide, dz = (z - cz) / (wide * 0.72f), r = Mathf.Sqrt(dx * dx + dz * dz) * (1f + 0.10f * Mathf.Sin(3f * Mathf.Atan2(dz, dx) + seed));
            // Loose sand lies at one slope all the way up, and is a little rounded at the top and the foot.
            return high * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(1.05f - r));
        }

        static float Sand(float x, float z) => Heap(x, z, 0.9f, 16.7f, 2.1f, 0.62f, 1f) + Heap(x, z, 3.5f, 17.9f, 2.5f, 0.92f, 4f);

        static float Beach(float x, float z)
        {
            var out_ = Shore(x) - z;
            var y = out_ > 0f ? Water + 0.42f * Smooth(0f, 7f, out_) + 0.10f * Mathf.Min(out_, 1f) - 0.02f : Water - 0.02f + 0.22f * Mathf.Max(out_, -9f);
            return y + Sand(x, z) + 0.05f * (Noise(x * 0.7f, z * 0.7f, 11) - 0.5f) * Mathf.Clamp01(out_);
        }

        const float StairTop = -1.2f, StairFoot = -7.2f, StairIn = 1.72f, StairOut = 2.95f, Landing = 0.4f;

        static float Stair(float x) => Mathf.Lerp(0f, Beach(StairFoot, 2.3f), Mathf.InverseLerp(StairTop, StairFoot, x));

        static bool In(float x, float z, float x0, float x1, float z0, float z1) => x > x0 && x < x1 && z > z0 && z < z1;

        /// How far from the water's edge onto the land, and how far along the quay: less than nothing over the water.
        static float Inland(float x, float z, out int part)
        {
            var best = float.MaxValue;
            var side = -1f;
            part = 0;
            for (var i = 0; i < Bank.Length - 1; i++)
            {
                Vector2 a = Bank[i], d = Bank[i + 1] - a, p = W(x, z) - a;
                var on = p - d * Mathf.Clamp01(Vector2.Dot(p, d) / d.sqrMagnitude);
                if (on.sqrMagnitude >= best) continue;
                best = on.sqrMagnitude;
                side = -d.y * p.x + d.x * p.y > 0f ? 1f : -1f;
                part = i;
            }
            return side * Mathf.Sqrt(best);
        }

        public override float Ground(float x, float z)
        {
            if (OnBoards(x, z)) return Water + Deck;
            if (hasBoat && OnPlank(W(x, z), 0.32f, out var along, out _) && (along < PlankLong || !boatOut)) return PlankHigh(along);
            if (In(x, z, StairFoot, Landing, Edge, StairOut)) return x > StairTop ? 0f : Stair(x);
            return Inland(x, z, out _) >= 0f ? 0f : Beach(x, z);
        }

        protected override bool Walkable(float x, float z) => Open(x, z);

        public bool Open(float x, float z)
        {
            var land = Inland(x, z, out var part);
            var stair = In(x, z, StairFoot - 0.6f, Landing - 0.3f, StairIn + 0.2f, StairOut - 0.25f);
            var ok = land > 0.42f && land < 11f && part >= 3 && part <= 9 && z > -11f && z < 52f && x < 26f
                || In(x, z, StairTop + 0.25f, Landing - 0.3f, 0.9f, StairOut - 0.25f) || stair;
            if (!ok && land < 0f && x > -14f && x < 24f && z > Edge + 0.35f && z < Shore(x) + 0.35f)
                ok = !In(x, z, StairFoot - 0.1f, Landing + 0.35f, Edge, StairOut + 0.3f);
            if (!ok) return false;
            foreach (var p in inWay)
                if ((x - p.x) * (x - p.x) + (z - p.y) * (z - p.y) < p.z * p.z) return false;
            return true;
        }

        readonly List<Vector3> inWay = new List<Vector3>();

        protected override int Underfoot(float x, float z) => Inland(x, z, out _) >= 0f || In(x, z, StairFoot, Landing, Edge, StairOut) ? 0 : 1;

        // ---- what stands there ----

        static readonly Vector2[] Trees = { W(-32f, 21f), W(-36f, 38f), W(-38f, 70f), W(-42f, 86f), W(-9f, -13f), W(3f, -14.5f), W(9f, -25f), W(-21f, -9f), W(-33f, -15f) };

        protected override System.Action<ArtMesh>[] Parts(ArtScene s)
        {
            inWay.Clear();
            Sow();
            foreach (var g in NearGas) inWay.Add(new Vector3(g.x, g.z, 0.4f));
            foreach (var t in Trees) inWay.Add(new Vector3(t.x, t.y, 0.6f));
            inWay.Add(new Vector3(-0.1f, 13.4f, 0.75f));
            inWay.Add(new Vector3(5.75f, 17.5f, 0.35f));
            var easel = s.At("painting");
            inWay.Add(new Vector3(easel.x, easel.z, 0.6f));
            foreach (var g in NearGas) Shine(g, g.z < 0f ? 1.05f : 0.95f, 10f);
            var parts = new List<System.Action<ArtMesh>> { Quay, Stairs, Bank_, Strokes, River, Left, Right, Behind, Bridge, Gaslights, Barrow, Heavens, m => Easel(m, s, "rh-wood", "picture-rhone", 0.92f, 0.725f) };
            for (var i = 0; i < Trees.Length; i++)
            {
                var n = i;
                parts.Add(m => Tree(m, Trees[n], n));
            }
            return parts.ToArray();
        }

        void Shine(Vector3 at, float strong, float reach)
        {
            lock (lamps) lamps.Add(new Lamp { at = at, color = new Color(1f, 0.74f, 0.28f) * strong, reach = reach });
        }

        /// The quay, all along: its wall down into the water, a lip of worn stone, the road on it, and the ground beyond.
        void Quay(ArtMesh m)
        {
            m.Zone("land");
            for (var i = 0; i < Bank.Length - 1; i++)
            {
                Vector2 a = Bank[i], b = Bank[i + 1], na = Land(i), nb = Land(i + 1);
                float long_ = (b - a).magnitude, start = i * 37.3f;
                var many = Mathf.Clamp(Mathf.CeilToInt(long_ / 2.5f), 1, 26);
                Vector3 At(float u, float back, float y) { var p = Vector2.Lerp(a, b, u) + Vector2.Lerp(na, nb, u) * back; return V(p.x, y, p.y); }
                var out_ = -V(na.x + nb.x, 0f, na.y + nb.y).normalized;
                m.Grid("rh-stone", many, 5, (u, v) => At(u, 0.16f * v, Mathf.Lerp(-4.6f, -0.02f, v)), (u, v) => new Vector2(start + u * long_, v * 4.6f), p => out_, (u, v) => new Vector4((Noise(u * long_ * 0.5f + start, v * 5f, 3) - 0.5f) * 0.5f - 0.10f * (1f - v), 0f, 0f, 0f));
                m.Grid("rh-lip", many, 2, (u, v) => At(u, 0.10f + 0.42f * v, 0.05f), (u, v) => new Vector2(start + u * long_, v * 0.42f), p => Vector3.up, (u, v) => new Vector4((Noise(u * long_ * 0.8f + start, 2f, 4) - 0.5f) * 0.4f, 0f, 0f, 0f));
                m.Grid("rh-lip", many, 1, (u, v) => At(u, 0.10f, -0.14f + 0.19f * v), (u, v) => new Vector2(start + u * long_, v * 0.19f), p => out_);
                m.Grid("rh-quay", many, 8, (u, v) => At(u, 0.5f + 12.5f * v, 0f), (u, v) => new Vector2(start + u * long_, v * 12.5f), p => Vector3.up, (u, v) => new Vector4((Noise(u * long_ * 0.3f + start, v * 6f, 5) - 0.5f) * 0.4f, 0f, 0f, 0f));
                m.Grid("rh-ground", Mathf.Max(1, many / 2), 5, (u, v) => At(u, 13f + 75f * v, -0.02f), (u, v) => new Vector2(start + u * long_, v * 75f), p => Vector3.up, (u, v) => new Vector4((Noise(u * long_ * 0.1f + start, v * 9f, 6) - 0.5f) * 0.4f, 0f, 0f, 0f));
            }
            // Setts and worn places where one walks.
            var random = new System.Random(691);
            float R(float x, float y) => Mathf.Lerp(x, y, (float)random.NextDouble());
            for (var k = 0; k < ArtLevel.Of(3000); k++)
            {
                float x = R(-34f, 24f), z = R(-11f, 60f);
                var land = Inland(x, z, out var part);
                if (land < 0.7f || land > 11f) continue;
                var d = Bank[part + 1] - Bank[part];
                m.Sett(R(0f, 1f) < 0.45f ? "rh-dabblue" : R(0f, 1f) < 0.5f ? "rh-dabmauve" : "rh-dabolive", V(x, -0.002f, z), new Vector2(R(0.10f, 0.26f), R(0.018f, 0.036f)), 0.008f, -Mathf.Atan2(d.y, d.x) + R(-0.25f, 0.25f), 0f, R(-0.2f, 0.2f), true);
            }
            // Iron rings and a few bollards for the boats.
            foreach (var x in new[] { 5f, 11f, 18f, 25f })
            {
                m.Turned("rh-iron", V(x, 0f, Edge - 0.75f), new[] { W(0.14f, 0f), W(0.10f, 0.05f), W(0.085f, 0.34f), W(0.13f, 0.40f), W(0.12f, 0.47f), W(0.001f, 0.50f) }, 14);
                inWayLater(V(x, 0.3f, Edge - 0.75f));
            }
        }

        void inWayLater(Vector3 at) { lock (inWay) inWay.Add(at); }

        static Vector2 Land(int i)
        {
            Vector2 a = i > 0 ? (Bank[i] - Bank[i - 1]).normalized : Vector2.zero, b = i < Bank.Length - 1 ? (Bank[i + 1] - Bank[i]).normalized : Vector2.zero;
            var d = (a + b).normalized;
            return W(-d.y, d.x) / Mathf.Max(0.7f, Vector2.Dot(d, b.sqrMagnitude > 0f ? b : a));
        }

        /// A flight down along the wall. From where he stood it is out of the picture.
        void Stairs(ArtMesh m)
        {
            m.Zone("land");
            const int Many = 18;
            float mid = (Edge + StairOut) * 0.5f, deep = StairOut - Edge;
            m.Board("rh-stone", V((StairTop + Landing) * 0.5f, -2.37f, mid), new Vector3(Landing - StairTop - 0.04f, 4.5f, deep - 0.04f));
            m.Board("rh-lip", V((StairTop + Landing) * 0.5f, -0.06f, mid), new Vector3(Landing - StairTop, 0.12f, deep));
            for (var k = 0; k < Many; k++)
            {
                float x = Mathf.Lerp(StairTop, StairFoot, (k + 0.5f) / Many), y = Stair(x);
                m.Tone = new Vector4((Hash(k, 1, 8) - 0.5f) * 0.3f, 0f, 0f, 0f);
                m.Board("rh-stone", V(x, y - 2.06f, mid), new Vector3((StairTop - StairFoot) / Many + 0.01f, 4f, deep - 0.04f));
                m.Board("rh-lip", V(x - 0.01f, y - 0.03f, mid), new Vector3((StairTop - StairFoot) / Many + 0.03f, 0.06f, deep));
            }
            m.Tone = Vector4.zero;
        }

        void Bank_(ArtMesh m)
        {
            m.Zone("land");
            m.Grid("rh-shore", 92, 58, (u, v) => { float x = Mathf.Lerp(-19f, 29f, u), z = Mathf.Lerp(Edge - 0.1f, 27f, v); return V(x, Beach(x, z), z); },
                (u, v) => new Vector2(u * 48f * 0.86f - v * 25f * 0.5f, v * 25f * 0.86f + u * 48f * 0.5f),
                p => { const float e = 0.08f; return V(Beach(p.x - e, p.z) - Beach(p.x + e, p.z), 2f * e, Beach(p.x, p.z - e) - Beach(p.x, p.z + e)).normalized; },
                (u, v) => { float x = Mathf.Lerp(-19f, 29f, u), z = Mathf.Lerp(Edge - 0.1f, 27f, v), wet = Shore(x) - z; return new Vector4((Noise(x * 0.5f, z * 0.5f, 7) - 0.5f) * 0.4f + 0.35f * Mathf.Clamp01(Sand(x, z) * 2f) - 0.30f * Smooth(0.9f, 0f, wet), 0f, 0f, 0f); });
        }

        /// The long slanting strokes he laid the bank with, blue among the olive; pale ones that run down the heaps; and blades
        /// of coarse grass between.
        void Strokes(ArtMesh m)
        {
            m.Zone("soft strokes");
            var random = new System.Random(543);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            Vector3 On(float x, float z) => V(x, Beach(x, z), z);
            for (var k = 0; k < ArtLevel.Of(8200); k++)
            {
                float x = R(-14f, 25f), z = R(Edge + 0.4f, 21f);
                // The last of them all lie on the heaps.
                if (k % 8 == 0) { x = R(-1.4f, 6.2f); z = R(14.6f, 20f); }
                if (z > Shore(x) - 0.12f || In(x, z, StairFoot - 0.1f, Landing + 0.1f, Edge, StairOut + 0.1f)) continue;
                var heap = Sand(x, z);
                Vector2 run;
                if (heap > 0.06f)
                {
                    const float e = 0.1f;
                    run = -W(Sand(x + e, z) - Sand(x - e, z), Sand(x, z + e) - Sand(x, z - e));
                    run = run.sqrMagnitude > 1e-6f ? run.normalized : W(1f, 0f);
                }
                // On the canvas they come down from the upper left, and at the left they lie almost level.
                else run = W(1f, -Mathf.Lerp(0.45f, 1.9f, Mathf.InverseLerp(-9f, 7f, x)) + R(-0.3f, 0.3f)).normalized;
                float longer = R(0.35f, 1.0f) * (heap > 0.06f ? 0.8f : 1f), wide = R(0.040f, 0.085f), tone = R(-0.3f, 0.2f) + Mathf.Clamp01(heap) * 0.25f;
                var pick = R(0f, 1f);
                var look = heap > 0.10f ? (pick < 0.8f ? "rh-sand" : "rh-dabolive") : pick < 0.36f ? "rh-dabblue" : pick < 0.54f ? "rh-dabmauve" : "rh-dabolive";
                var side = W(-run.y, run.x);
                m.Grid(look, 6, 2, (u, v) =>
                {
                    var p = W(x, z) + run * ((u - 0.5f) * longer) + side * ((v - 0.5f) * wide * Mathf.Sin(Mathf.Lerp(0.35f, 2.79f, u)) + 0.02f * Mathf.Sin(u * 3f));
                    return On(p.x, p.y) + Vector3.up * (0.004f + 0.011f * Mathf.Sin(v * Mathf.PI) * Mathf.Sin(Mathf.Lerp(0.3f, 2.84f, u)));
                }, (u, v) => new Vector2(u * longer + k % 61, v * wide * 2f), p => Vector3.up, (u, v) => new Vector4(tone, 0f, 0f, 0f));
            }
            // Tall reeds at both ends of the bank, where the heron fishes.
            for (var k = 0; k < ArtLevel.Of(900); k++)
            {
                var left = k % 2 == 0;
                float x = left ? R(-14.6f, -11.6f) : R(13.4f, 21f), z = Shore(x) + R(-0.9f, 0.7f);
                Blade(m, k % 5 == 0 ? "rh-reedblue" : "rh-reed", V(x, Mathf.Min(Beach(x, z), Water), z), R(0.8f, 1.9f), R(0.016f, 0.03f), R(0f, 6.28f), R(0.1f, 0.4f), R(-0.2f, 0.25f));
            }
        }

        // Tufts on the wet bank, with the painted earth between them. Dark and blue: there is only gaslight and stars.
        protected override Rect? Field => new Rect(-13f, Edge, 38f, 17f);
        protected override ArtGrass.Colors FieldColors => new ArtGrass.Colors { deep = "#050b12", leaf = "#24452f", light = "#6f8f45", dry = "#8d8a4a", shine = "#a9c6d6" };

        protected override ArtGrass.Spot Grown(float x, float z)
        {
            var spot = new ArtGrass.Spot { height = Beach(x, z) };
            if (x < -12f || x > 24f || z < Edge + 0.2f || Sand(x, z) > 0.03f || In(x, z, StairFoot - 0.4f, Landing + 0.3f, Edge, StairOut + 0.5f)) return spot;
            // Not where the stones and the frogs are, nor on the hard mud by the water where people walk.
            var dry = Smooth(1.5f, 2.6f, Shore(x) - z);
            var tuft = Smooth(0.42f, 0.62f, Noise(x * 0.55f, z * 0.55f, 21));
            spot.tall = Mathf.Lerp(0.16f, 0.36f, Noise(x * 0.3f, z * 0.3f, 22)) * tuft * dry;
            foreach (var p in new[] { new Vector3(-0.1f, 13.4f, 0.9f), new Vector3(5.75f, 17.5f, 0.6f) }) spot.tall *= Smooth(p.z, p.z + 0.5f, new Vector2(x - p.x, z - p.y).magnitude);
            spot.lie = ArtGrass.Combed(x, z, Vector2.zero, 49) * 0.8f;
            return spot;
        }

        /// The river, finer near him and coarser toward the bend. It is not solid: a stone goes through it.
        void River(ArtMesh m)
        {
            m.Zone("soft water");
            m.Grid("rh-water", 60, 80, (u, v) =>
            {
                float a = Mathf.Lerp(-118f, 122f, u) * Mathf.Deg2Rad, r = 2f * Mathf.Pow(220f, v);
                return V(Mathf.Sin(a) * r + 1f, Water, Mathf.Cos(a) * r + 3f);
            }, (u, v) => new Vector2(u, v), p => Vector3.up);
        }

        /// Houses, trees and two church towers along the quay to the left, dark against the sky, with the gaslight on their feet.
        void Left(ArtMesh m)
        {
            var h = new PaintedHouses(m);
            const PaintedHouses.Sides Seen = PaintedHouses.Sides.East | PaintedHouses.Sides.South;
            var z = 34f;
            for (var k = 0; z < 262f; k++)
            {
                float long_ = 10f + 7f * Hash(k, 1, 41), at = 0f;
                for (var i = 5; i < 14; i++) if (z + long_ * 0.5f >= Bank[i].y && z + long_ * 0.5f <= Bank[i + 1].y) at = Mathf.Lerp(Bank[i].x, Bank[i + 1].x, Mathf.InverseLerp(Bank[i].y, Bank[i + 1].y, z + long_ * 0.5f));
                var back = at - 15f - 3f * Hash(k, 2, 41) - (z < 74f ? 7f : 0f);
                h.Block(k % 3 == 0 ? Town : k % 3 == 1 ? TownBlue : TownViolet, back - 10f, back, z, z + long_, 4.2f + 1.5f * Hash(k, 3, 41), Seen, 410 + k);
                z += long_ + (k % 4 == 3 ? 4f : 0f);
            }
            void Tower(float px, float py, float at, float wide, float spire, int seed)
            {
                var way = W((px - Middle) / Lens, 1f) * at;
                var high = Eye + (Level - py) / Lens * at;
                m.Zone("land");
                m.Box("rh-townviolet", V(way.x, (high - spire) * 0.5f, way.y), new Vector3(wide, high - spire, wide));
                m.Box("rh-frame", V(way.x, high - spire + 0.15f, way.y), new Vector3(wide + 0.8f, 0.5f, wide + 0.8f));
                for (var side = -1; side <= 1; side += 2)
                {
                    m.Box("rh-pane", V(way.x + side * wide * 0.2f, high - spire - 2.4f, way.y - wide * 0.5f - 0.02f), new Vector3(wide * 0.18f, 2.6f, 0.1f));
                    m.Box("rh-pane", V(way.x + wide * 0.5f + 0.02f, high - spire - 2.4f, way.y + side * wide * 0.2f), new Vector3(0.1f, 2.6f, wide * 0.18f));
                }
                var top = V(way.x, high, way.y);
                for (var q = 0; q < 4; q++)
                {
                    Vector3 C(int n) => V(way.x + (n % 4 == 0 || n % 4 == 3 ? -0.55f : 0.55f) * wide, high - spire + 0.4f, way.y + (n % 4 < 2 ? -0.55f : 0.55f) * wide);
                    m.Corner("rh-roof", C(q), C(q + 1), top, (C(q) + C(q + 1)) * 0.5f * 2f - V(way.x, 0f, way.y) + Vector3.up * 3f);
                }
            }
            Tower(222f, 478f, 118f, 5.6f, 4.2f, 1);
            Tower(330f, 548f, 175f, 5.0f, 1.2f, 2);
            Tower(1168f, 596f, 330f, 4.6f, 5.5f, 3);
        }

        /// The low far shore, and the suburb across the river.
        void Right(ArtMesh m)
        {
            var h = new PaintedHouses(m);
            var k = 0;
            for (var px = 1010f; px < 5200f; px += 52f + 46f * Hash(k, 1, 43) + (px - 1010f) * 0.05f)
            {
                k++;
                var at = OnQuay(px, 17f + 6f * Hash(k, 2, 43));
                float wide = 8f + 6f * Hash(k, 3, 43);
                h.Block(k % 3 == 0 ? Town : k % 3 == 1 ? TownBlue : TownViolet, at.x - wide * 0.5f, at.x + wide * 0.5f, at.y, at.y + 9f, 3.4f + 2.6f * Hash(k, 4, 43), at.y < 120f ? PaintedHouses.Sides.West | PaintedHouses.Sides.South : PaintedHouses.Sides.South, 430 + k);
            }
        }

        /// What lay behind him: the public garden he had crossed, and the houses past it.
        void Behind(ArtMesh m)
        {
            var h = new PaintedHouses(m);
            for (var k = 0; k < 9; k++)
            {
                float x = -52f + k * 12.4f, z = -46f - 5f * Hash(k, 1, 45);
                h.Block(k == 5 ? Town.Walled("rh-yellow") : k % 3 == 0 ? TownViolet : k % 3 == 1 ? Town : TownBlue, x, x + 11.2f, z - 9f, z, 5.6f + 2.6f * Hash(k, 2, 45), PaintedHouses.Sides.North | (k < 4 ? PaintedHouses.Sides.East : PaintedHouses.Sides.West), 450 + k);
            }
            // Bushes of the garden, low and round.
            m.Zone("soft leaves");
            for (var b = 0; b < 26; b++)
            {
                var at = V(Mathf.Lerp(-34f, 40f, Hash(b, 1, 46)), 0f, Mathf.Lerp(-38f, -15f, Hash(b, 2, 46)));
                Leaves(m, at + Vector3.up * 0.6f, V(1.5f, 0.95f, 1.4f) * Mathf.Lerp(0.7f, 1.2f, Hash(b, 3, 46)), 90, 460 + b);
            }
        }

        static void Leaves(ArtMesh m, Vector3 middle, Vector3 size, int many, int seed)
        {
            for (var k = 0; k < ArtLevel.Of(many); k++)
            {
                float up = Hash(k, seed, 41) * 2f - 1f, a = Hash(k, seed, 42) * 6.2832f, r = Mathf.Sqrt(1f - up * up), out_ = Mathf.Lerp(0.6f, 1.05f, Hash(k, seed, 43));
                var way = V(Mathf.Cos(a) * r, up, Mathf.Sin(a) * r);
                var p = middle + Vector3.Scale(way, size) * out_;
                var side = Vector3.Cross(way, Vector3.up).normalized;
                if (side.sqrMagnitude < 0.1f) side = Vector3.right;
                var run = (Vector3.Cross(side, way) + side * (Hash(k, seed, 44) - 0.5f) * 1.6f).normalized;
                var over = Vector3.Cross(way, run).normalized;
                float longer = Mathf.Lerp(0.22f, 0.46f, Hash(k, seed, 45)), tone = (Hash(k, seed, 46) - 0.5f) * 0.6f;
                m.Grid(k % 3 == 0 ? "rh-leafblue" : "rh-leaf", 3, 1, (u, v) => p + run * ((u - 0.5f) * longer) + over * ((v - 0.5f) * 0.10f * Mathf.Sin(Mathf.Lerp(0.4f, 2.7f, u))) + way * (0.05f * Mathf.Sin(u * Mathf.PI)), (u, v) => new Vector2(u * longer + k, v * 0.1f), q => way, (u, v) => new Vector4(tone, 0.5f, 0f, 0f));
            }
        }

        void Tree(ArtMesh m, Vector2 at, int seed)
        {
            m.Zone("land");
            var foot = V(at.x, 0f, at.y);
            float tall = 7f + 2.4f * Hash(seed, 1, 40);
            m.Limb("rh-bark", foot, foot + Vector3.up * tall * 0.55f, 0.22f, 0.13f, V(0.1f, 0f, 0.05f), 10);
            for (var k = 0; k < 6; k++) m.Limb("rh-bark", foot + Vector3.up * tall * 0.42f, foot + V(Mathf.Cos(k * 1.05f) * 1.4f, tall * 0.72f, Mathf.Sin(k * 1.05f) * 1.4f), 0.08f, 0.03f, V(0f, -0.15f, 0f), 7);
            m.Zone("soft leaves");
            Leaves(m, foot + Vector3.up * tall * 0.78f, V(2.5f, 2.1f, 2.5f), 460, seed + 60);
        }

        /// The iron bridge to Trinquetaille, on its stone piers where the river bends: a thin line on the canvas.
        void Bridge(ArtMesh m)
        {
            m.Zone("land");
            Vector3 a = V(-14f, 1.4f, 246f), b = V(98f, 1.4f, 250f), d = (b - a).normalized;
            float long_ = (b - a).magnitude;
            m.Bar("rh-iron", a, b, 0.7f);
            foreach (var side in new[] { -2.4f, 2.4f }) m.Bar("rh-iron", a + V(0f, 1.9f, side), b + V(0f, 1.9f, side), 0.22f);
            for (var k = 0; k <= 34; k++)
            {
                var p = a + d * (long_ * k / 34f);
                foreach (var side in new[] { -2.4f, 2.4f })
                {
                    m.Bar("rh-iron", p + V(0f, 0f, side), p + V(0f, 1.9f, side), 0.14f);
                    if (k < 34) m.Bar("rh-iron", p + V(0f, k % 2 == 0 ? 0f : 1.9f, side), p + d * (long_ / 34f) + V(0f, k % 2 == 0 ? 1.9f : 0f, side), 0.10f);
                }
            }
            for (var k = 1; k < 4; k++) m.Box("rh-stone", a + d * (long_ * k / 4f) + V(0f, -3.4f, 0f), new Vector3(2.4f, 6.2f, 7f));
        }

        // ---- gaslight ----

        void Lantern(ArtMesh m, Vector3 at)
        {
            var foot = V(at.x, 0f, at.z);
            m.Turned("rh-iron", foot, new[] { W(0.17f, 0f), W(0.14f, 0.12f), W(0.065f, 0.5f), W(0.042f, 0.9f), W(0.034f, at.y - 0.35f), W(0.08f, at.y - 0.27f) }, 12);
            m.Bar("rh-iron", V(at.x - 0.28f, at.y - 0.55f, at.z), V(at.x + 0.28f, at.y - 0.55f, at.z), 0.026f);
            for (var k = 0; k < 4; k++)
            {
                float a = k * 1.5708f + 0.785f;
                m.Limb("rh-iron", at + V(Mathf.Cos(a) * 0.115f, -0.25f, Mathf.Sin(a) * 0.115f), at + V(Mathf.Cos(a) * 0.20f, 0.20f, Mathf.Sin(a) * 0.20f), 0.012f, 0.012f, Vector3.zero, 5);
            }
            m.Loft("rh-flame", new[] { at + V(0f, -0.20f, 0f), at + V(0f, -0.10f, 0f), at + V(0f, 0.02f, 0f), at + V(0f, 0.13f, 0f) }, new[] { W(0.02f, 0.02f), W(0.065f, 0.065f), W(0.05f, 0.05f), W(0.004f, 0.004f) }, Vector3.up, 12, 4);
            m.Turned("rh-iron", at + Vector3.up * 0.20f, new[] { W(0.23f, 0f), W(0.08f, 0.15f), W(0.05f, 0.17f), W(0.04f, 0.24f), W(0.001f, 0.27f) }, 8);
        }

        void Gaslights(ArtMesh m)
        {
            m.Zone("land");
            foreach (var g in NearGas) Lantern(m, g);
            var n = 0;
            foreach (var (at, big) in far)
            {
                n++;
                m.Zone("land");
                m.Limb("rh-iron", V(at.x, 0f, at.z), at, 0.07f, 0.05f, Vector3.zero, 6);
                m.Zone("soft light");
                // Far off a light is a knot of thick level dabs, yellow at its heart and orange around it, and behind it
                // upright strokes of green where it falls on leaves and walls. They are as large as he made them.
                var away = V(at.x, 0f, at.z).magnitude;
                Vector3 to = -V(at.x, 0f, at.z).normalized, side = Vector3.Cross(Vector3.up, to);
                var pixel = away / Lens;
                for (var k = 0; k < 17; k++)
                {
                    float r = Mathf.Sqrt((k + 0.3f) / 17f), a = k * 2.4f, wide = Mathf.Lerp(11f, 17f, Hash(k, n, 48)) * pixel * big, tall = 3.2f * pixel * (0.6f + 0.4f * big);
                    var p = at + side * (Mathf.Cos(a) * r * 17f * pixel * big) + Vector3.up * (Mathf.Sin(a) * r * 15f * pixel * big) + to * ((1f - r) * 1.1f + 0.5f * Hash(k, n, 49));
                    m.Grid(r < 0.42f ? "rh-flame" : Hash(k, n, 50) < 0.55f ? "rh-gold" : "rh-orange", 6, 2, (u, v) => p + side * ((u - 0.5f) * wide) + Vector3.up * ((v - 0.5f) * tall * 2f * Mathf.Sin(Mathf.Lerp(0.4f, 2.74f, u))) + to * (0.35f * tall * Mathf.Sin(v * Mathf.PI)), (u, v) => new Vector2(u * wide + k, v * tall), q => to, (u, v) => new Vector4(0f, 0f, 0f, 0f));
                }
                if (big < 0.75f) continue;
                for (var k = 0; k < 30; k++)
                {
                    float aside = (Hash(k, n, 51) - 0.5f) * 130f * pixel * big, tall = Mathf.Lerp(16f, 40f, Hash(k, n, 52)) * pixel, wide = Mathf.Lerp(4f, 7f, Hash(k, n, 53)) * pixel;
                    var p = V(at.x, 0f, at.z) - to * (1.5f + 2f * Hash(k, n, 54)) + side * aside + Vector3.up * (tall * 0.5f + 12f * pixel * Hash(k, n, 55));
                    m.Grid(k % 4 == 0 ? "rh-glow" : "rh-glowgreen", 2, 3, (u, v) => p + side * ((u - 0.5f) * wide * Mathf.Sin(Mathf.Lerp(0.4f, 2.74f, v))) + Vector3.up * ((v - 0.5f) * tall), (u, v) => new Vector2(v * tall + k, u * wide), q => to, (u, v) => new Vector4((Hash(k, n, 56) - 0.5f) * 0.4f - Mathf.Abs(aside) / (90f * pixel) * 0.3f, 0f, 0f, 0f));
                }
            }
        }

        /// The sand came by boat, and a man took it ashore with a barrow: he drew one at it that August. This one rests.
        void Barrow(ArtMesh m)
        {
            m.Zone("land");
            var turn = Quaternion.Euler(0f, 205f, 0f);
            var at = V(-0.1f, Beach(-0.1f, 13.4f), 13.4f);
            Vector3 L(float x, float y, float z) => at + turn * V(x, y, z);
            foreach (var side in new[] { -1f, 1f })
            {
                m.Limb("rh-wood", L(side * 0.18f, 0.22f, 0.62f), L(side * 0.32f, 0.50f, -0.86f), 0.028f, 0.022f, Vector3.zero, 7);
                m.Limb("rh-wood", L(side * 0.27f, 0.38f, -0.28f), L(side * 0.29f, 0f, -0.36f), 0.024f, 0.02f, Vector3.zero, 6);
                m.Quad("rh-wood", L(side * 0.22f, 0.33f, 0.36f), L(side * 0.36f, 0.62f, 0.44f), L(side * 0.38f, 0.66f, -0.40f), L(side * 0.25f, 0.40f, -0.32f), L(side * 3f, 0.6f, 0f));
                m.Quad("rh-wood", L(side * 0.20f, 0.33f, 0.36f), L(side * 0.34f, 0.62f, 0.44f), L(side * 0.36f, 0.66f, -0.40f), L(side * 0.23f, 0.40f, -0.32f), L(0f, 1.2f, 0f));
            }
            m.Quad("rh-wood", L(-0.22f, 0.33f, 0.36f), L(-0.36f, 0.64f, 0.50f), L(0.36f, 0.64f, 0.50f), L(0.22f, 0.33f, 0.36f), L(0f, 0.5f, 3f));
            m.Ball("rh-sand", L(0f, 0.44f, 0.02f), V(0.27f, 0.19f, 0.36f), 3, 0.12f, false, 8, 14);
            for (var k = 0; k < 14; k++)
            {
                Vector3 R(int q) => L(0f, 0.23f + 0.23f * Mathf.Sin(q * 0.4488f), 0.70f + 0.23f * Mathf.Cos(q * 0.4488f));
                m.Limb("rh-iron", R(k), R(k + 1), 0.018f, 0.018f, Vector3.zero, 6);
                if (k % 2 == 0) m.Limb("rh-wood", L(0f, 0.23f, 0.70f), R(k), 0.014f, 0.012f, Vector3.zero, 5);
            }
            // His shovel stands in the heap.
            var s = V(5.75f, Beach(5.75f, 17.5f), 17.5f);
            m.Limb("rh-wood", s, s + V(0.16f, 1.12f, -0.10f), 0.017f, 0.015f, V(0f, 0f, 0.03f), 7);
            m.Limb("rh-wood", s + V(0.10f, 1.13f, -0.13f), s + V(0.22f, 1.12f, -0.07f), 0.016f, 0.016f, Vector3.zero, 6);
            m.Loft("rh-iron", new[] { s + V(-0.02f, -0.14f, 0.01f), s + V(0f, 0.04f, 0f), s + V(0.02f, 0.15f, -0.012f) }, new[] { W(0.03f, 0.008f), W(0.11f, 0.012f), W(0.09f, 0.016f) }, Vector3.up, 10, 3);
        }

        // ---- the sky ----

        /// Every star of the canvas: where on it, and how large. The white ones, almost without green, are marked with a minus.
        static readonly float[] Stars =
        {
            490f, 243f, 42f, 727f, 175f, 45f, 908f, 200f, 38f, 1047f, 243f, 52f, 1183f, 330f, 40f, 1307f, 300f, 45f, 1290f, 180f, 35f,
            97f, 270f, 35f, 242f, 75f, 18f, 707f, 33f, 32f, 1025f, 15f, 35f, 1300f, 22f, 35f, 1635f, 435f, 38f, 1735f, 290f, 32f, 1860f, 328f, 38f, 1743f, 157f, 14f, 748f, 378f, 18f, 825f, 383f, 12f, 778f, 498f, 20f, 635f, 347f, 15f,
            378f, 367f, 7f, 628f, 430f, 7f, 1262f, 497f, 16f, 1433f, 500f, 10f, 1790f, 515f, 9f, 1486f, 193f, 12f, 1168f, 55f, 6f, 1220f, 78f, 6f, 1168f, 140f, 6f, 1640f, 87f, 8f, 1636f, 110f, 6f, 1680f, 137f, 6f, 1620f, 143f, 6f, 497f, 433f, 5f,
            518f, 65f, -16f, 343f, 170f, -20f, 1608f, 230f, -28f, 1788f, 58f, -18f,
        };

        /// The seven as they truly stood over Arles at ten in the evening on 28 September 1888, worked out from their places in
        /// the catalog: degrees from the north, and degrees up. Handle first.
        static readonly Vector2[] Truly = { W(331f, 12f), W(337f, 15f), W(341f, 14f), W(347f, 13f), W(349f, 9f), W(357f, 11f), W(357f, 16f) };

        struct Lit { public Vector3 way; public float wide, far; public int kind; }
        /// The first seven are the Great Bear he painted, the next seven the real one.
        readonly List<Lit> sown = new List<Lit>();
        ArtHeavens.Star[] heavens = new ArtHeavens.Star[0];

        /// So far off, or as much farther as it takes to hang over every roof.
        static float Clear(Vector3 way, float far) => Mathf.Max(far, 17f / Mathf.Max(way.y, 0.02f));

        void Sow()
        {
            sown.Clear();
            void Put(Vector3 way, float wide, int kind)
            {
                var far = Mathf.Lerp(190f, 62f, Mathf.InverseLerp(0.2f, 1.7f, wide)) * Mathf.Lerp(0.8f, 1.25f, Hash(sown.Count, 4, 88));
                sown.Add(new Lit { way = way, wide = wide * Mathf.Deg2Rad, far = Mathf.Min(Clear(way, far), 330f), kind = kind });
            }
            float Degrees(float pixels) => Mathf.Abs(pixels) / Lens * Mathf.Rad2Deg;
            for (var i = 0; i < 21; i += 3) Put(Through(Stars[i], Stars[i + 1]), Degrees(Stars[i + 2]), 0);
            foreach (var t in Truly) Put(Toward(t.x - Looked, t.y), 0.62f, 2);
            for (var i = 21; i < Stars.Length; i += 3) Put(Through(Stars[i], Stars[i + 1]), Degrees(Stars[i + 2]), Stars[i + 2] < 0f ? 1 : 0);
            // Over the rest of the sky they are ours, as thickly sown as his.
            for (var k = 0; sown.Count < 118 && k < 900; k++)
            {
                float right = Hash(k, 1, 88) * 360f - 180f, up = Mathf.Asin(Mathf.Lerp(0.10f, 0.985f, Hash(k, 2, 88))) * Mathf.Rad2Deg;
                if (Mathf.Abs(right) < 33f && up < 24f) continue;
                var d = Toward(right, up);
                if (sown.Exists(o => Vector3.Dot(o.way, d) > 0.9935f)) continue;
                Put(d, Mathf.Lerp(0.25f, 1.7f, Mathf.Pow(Hash(k, 3, 88), 1.7f)), Hash(k, 5, 88) < 0.12f ? 1 : 0);
            }
            var near = new List<ArtHeavens.Star>();
            foreach (var s in sown) if (s.wide > 0.6f * Mathf.Deg2Rad) near.Add(new ArtHeavens.Star { way = s.way, wide = s.wide, far = s.far });
            heavens = near.ToArray();
        }

        /// A star as he struck it: a white heart of thick paint, and thin rays of green pulled outward from it, no two alike.
        /// It faces along -z and its rays end one unit from its heart.
        static void Burst(ArtMesh m, int k, int kind, float wide)
        {
            var small = wide < 0.6f * Mathf.Deg2Rad;
            // The sky around it has taken its green: short blunt dabs, all turned toward the heart, a little farther off.
            if (!small && kind == 0)
                for (var j = 0; j < 46; j++)
                {
                    float a = (j + 0.6f * Hash(j, k, 21)) / 46f * 6.2832f * 2f, at = j % 2 == 0 ? 0.62f : 0.98f, half = 0.24f * Mathf.Lerp(0.7f, 1.1f, Hash(j, k, 22));
                    Vector3 o = V(Mathf.Cos(a), Mathf.Sin(a), 0f), s = V(-o.y, o.x, 0f);
                    m.Grid(j % 3 == 0 ? "rh-haloblue" : "rh-halo", 2, 3, (u, v) => o * (at + (v - 0.5f) * 2f * half) + s * ((u - 0.5f) * 0.17f * Mathf.Sin(Mathf.Lerp(0.6f, 2.54f, v))) + Vector3.forward * (0.42f + 0.05f * (j % 3)), (u, v) => new Vector2(v + j, u * 0.3f), p => Vector3.back, (u, v) => new Vector4(0f, 0f, 1f, 0f));
                }
            m.Ball("rh-star", V(0f, 0f, -0.10f), Vector3.one * (small ? 0.42f : 0.17f), k, 0.25f, false, 6, 10, new Vector2(1.4f, 0.8f));
            var rays = small ? 7 : 30;
            for (var ring = 0; ring < (small ? 1 : 2); ring++)
                for (var j = 0; j < rays; j++)
                {
                    float a = (j + 0.5f * ring + 0.5f * Hash(j, k, 11 + ring)) / rays * 6.2832f, from = ring == 0 ? 0.13f : 0.30f, to = ring == 0 ? Mathf.Lerp(0.55f, 0.82f, Hash(j, k, 12)) : Mathf.Lerp(0.78f, 1.08f, Hash(j, k, 13));
                    Vector3 out_ = V(Mathf.Cos(a), Mathf.Sin(a), 0f), side = V(-out_.y, out_.x, 0f);
                    float wide_ = Mathf.Lerp(0.036f, 0.066f, Hash(j, k, 14 + ring)) * (small ? 1.8f : 1f), depth = (ring == 0 ? -0.07f : 0.16f) + 0.12f * (Hash(j, k, 16) - 0.5f);
                    var look = kind > 0 ? "rh-raywhite" : ring == 0 ? (Hash(j, k, 17) < 0.6f ? "rh-raypale" : "rh-ray") : Hash(j, k, 18) < 0.7f ? "rh-ray" : "rh-raydeep";
                    m.Grid(look, 1, 4, (u, v) => out_ * Mathf.Lerp(from, to, v) + side * ((u - 0.5f) * 2f * wide_ * Mathf.Sin(Mathf.Lerp(0.5f, 2.9f, v)) + 0.03f * (Hash(j, k, 19) - 0.5f) * v) + Vector3.forward * (depth - 0.05f * Mathf.Sin(v * Mathf.PI)), (u, v) => new Vector2(v + j, u * 0.2f), p => Vector3.back, (u, v) => new Vector4(0f, 0f, 1f, 0f));
                }
        }

        static readonly string[] Air = { "rh-air-deep", "rh-air-dark", "rh-air-mid", "rh-air-light", "rh-air-pale" };

        void Heavens(ArtMesh m)
        {
            m.Zone("far heavens");
            float Fold(Vector3 way, int seed) => Noise(way.x * 2.6f + way.y * 1.3f + 7f, way.z * 2.6f - way.y * 0.9f + 7f, seed);
            for (var layer = 0; layer < 3; layer++)
            {
                var n = layer;
                ArtHeavens.Strokes(m, Painter, 9000, 1040 + n, Air, heavens,
                    way =>
                    {
                        var fold = Fold(way, 61 + n);
                        if (fold < 0.46f) return 0f;
                        var deep = Clear(way, Mathf.Lerp(new[] { 70f, 110f, 160f }[n], new[] { 30f, 64f, 110f }[n], Mathf.InverseLerp(0.46f, 0.85f, fold)));
                        return deep > 240f ? 0f : deep;
                    },
                    way =>
                    {
                        // As light as the dome is there.
                        float rise = Mathf.Asin(way.y), side = Mathf.Atan2(way.x, way.z), a = (side - 0.06f) / 0.42f, b = (rise - 0.17f) / 0.15f;
                        return 0.23f + 0.27f * Mathf.Exp(-a * a - b * b) - 0.14f * Smooth(0.5f, 1.4f, rise) - 0.06f * Smooth(0.7f, 2.4f, Mathf.Abs(side)) + 0.8f * (Fold(way, 61 + n) - 0.62f) - 0.04f * n;
                    },
                    way => Noise(way.x * 7f + 20f, way.y * 9f + way.z * 5f + 20f, 66) < 0.30f ? Vector3.up : V(way.z, 0.12f * Mathf.Sin(way.x * 9f), -way.x), 0.052f, 0.0085f);
            }
        }
    }
}
