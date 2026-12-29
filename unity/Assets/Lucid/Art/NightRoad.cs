using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Art
{
    /// Road with Cypress and Star as a road to walk: the great cypress that hides the middle of the sky, tall yellow canes,
    /// two men coming home, a cart behind them, and an old inn with its windows lit.
    ///
    /// x is to the right and z into the picture. Lengths come from the canvas. With men of an ordinary height in front, the
    /// cypress and the cart follow from where each meets the road, and he looks down on all of it: so he stands on a bank,
    /// and a little turned to the left. What lies behind him and beyond the frame is ours.
    public sealed partial class NightRoad : ArlesPlace
    {
        public const string SceneId = "night-road";

        /// How many of the canvas's pixels, 1110 across, make a radian straight ahead; where its middle is, and its horizon.
        const float Lens = 1400f, Middle = 555f, Level = 780f, Eye = 1.62f;
        /// Which way he looked, in degrees from straight along the place.
        const float Looked = -10f;
        /// Where the place ends when it stands in a wider land: past this the land around it goes on.
        const float West = -20f, East = 20f, South = -34f, North = 62f;

        static readonly PaintedHouses.Trim Inn = new PaintedHouses.Trim
        {
            wall = "nr-wall", frame = "nr-frame", shutter = "nr-shutter", door = "nr-door", pane = "nr-pane", window = "nr-window", stone = "nr-stone", roof = "nr-thatch", iron = "nr-iron",
        };

        static readonly Vector3 light = new Vector3(-0.42f, 0.78f, -0.46f).normalized;

        protected override string Paint => "nr-";
        protected override string SkyLook => "nr-sky";
        protected override string FloorLook => "nr-grass";
        protected override string ShadeLook => "nr-shade";
        protected override string HeavenLook => "nr-heaven";
        protected override float HeavenAlong => 0.7f;
        protected override Vector3 Light => light;
        protected override ArtShade.Piece[] Shaded => new[]
        {
            new ArtShade.Piece { middle = new Vector3(0f, 1f, -8f), reach = 16f, deep = 60f },
            new ArtShade.Piece { middle = new Vector3(4f, 1f, 22f), reach = 70f, deep = 160f },
            new ArtShade.Piece { middle = new Vector3(2f, 1f, 6f), reach = 34f, deep = 60f },
        };

        public override void Ambient(out Color sky, out Color equator, out Color ground)
        {
            sky = new Color(0.24f, 0.34f, 0.46f);
            equator = new Color(0.34f, 0.38f, 0.40f);
            ground = new Color(0.28f, 0.27f, 0.20f);
        }

        protected override void Lay(ArtScene s) { }

        // ---- from the canvas to the place ----

        static readonly Vector2 Painter = new Vector2(2f, -20f);
        static Vector3 PainterEyes => V(Painter.x, Land(Painter.x, Painter.y) + Eye, Painter.y);

        /// The way one looks from his place at a point of the canvas.
        static Vector3 Through(float px, float py) => (Quaternion.Euler(0f, Looked, 0f) * V((px - Middle) / Lens, (Level - py) / Lens, 1f)).normalized;

        // ---- the land ----

        /// The road from south to north: how far along, where its middle is, half its width, and how high it lies.
        static readonly Vector4[] Way =
        {
            new Vector4(-34f, 0f, 2.6f, 0f), new Vector4(-27f, -2.5f, 2.7f, 0.05f), new Vector4(-20f, -4f, 2.8f, 0.12f), new Vector4(-10f, 0.6f, 4.2f, 0.32f), new Vector4(-3f, 2f, 3.9f, 0.70f), new Vector4(7f, 4.9f, 3.6f, 1.35f),
            new Vector4(13f, 6f, 3.9f, 1.62f), new Vector4(27f, 10f, 3.7f, 2.16f), new Vector4(38f, 15f, 2.6f, 2.55f), new Vector4(47f, 17.8f, 1.9f, 2.76f), new Vector4(55f, 17f, 1.9f, 2.90f), new Vector4(62f, 14f, 1.9f, 3f),
        };

        /// Middle, half its width, height, and how much it goes to the right for every meter north.
        static Vector4 Road(float z)
        {
            if (z <= Way[0].x) return new Vector4(0f, 2.6f, 0f, 0f);
            var last = Way.Length - 1;
            if (z >= Way[last].x) return new Vector4(14f - 0.22f * (z - 62f), 1.9f, 3f, -0.22f);
            var i = 0;
            while (z > Way[i + 1].x) i++;
            Vector4 a = Way[i], b = Way[i + 1], p = Way[Mathf.Max(i - 1, 0)], q = Way[Mathf.Min(i + 2, last)];
            float w = b.x - a.x, t = (z - a.x) / w, ma = (b.y - p.y) / (b.x - p.x) * w, mb = (q.y - a.y) / (q.x - a.x) * w, t2 = t * t, t3 = t2 * t;
            if (i == 0) ma = 0f;
            var x = (2f * t3 - 3f * t2 + 1f) * a.y + (t3 - 2f * t2 + t) * ma + (3f * t2 - 2f * t3) * b.y + (t3 - t2) * mb;
            var lean = ((6f * t2 - 6f * t) * a.y + (3f * t2 - 4f * t + 1f) * ma + (6f * t - 6f * t2) * b.y + (3f * t2 - 2f * t) * mb) / w;
            var s = Mathf.SmoothStep(0f, 1f, t);
            return new Vector4(x, Mathf.Lerp(a.z, b.z, s), Mathf.Lerp(a.w, b.w, t), lean);
        }

        /// How far outside the road: less than nothing on it. `side` is -1 where the canes are, 1 on the grass.
        static float Off(float x, float z, out float side)
        {
            var r = Road(z);
            side = x < r.x ? -1f : 1f;
            return (Mathf.Abs(x - r.x) - r.y) / Mathf.Sqrt(1f + r.w * r.w);
        }

        static readonly Vector3 InnAt = new Vector3(11.4f, 0f, 48.2f);
        const float InnHalf = 3.9f, InnDeep = 2.5f, InnWall = 2.35f, InnRidge = 5.1f;
        static float InnFloor => 2.86f;

        static float Land(float x, float z)
        {
            var r = Road(z);
            var off = Off(x, z, out var side);
            var y = r.z;
            // The field climbs away from the road, and the grass on the other side a little.
            if (side < 0f) y += 0.16f * Smooth(0f, 0.7f, off) + 2.1f * Smooth(1f, 17f, off) * Smooth(-34f, -12f, z);
            else y += 0.12f * Smooth(0f, 0.6f, off) + 0.7f * Smooth(1f, 16f, off);
            // Wheels have worn it hollow, and it is highest down the middle.
            y += off < 0f ? 0.05f * Smooth(0f, -1.4f, off) * (1f + 0.6f * Mathf.Sin(x * 1.3f + z * 0.21f)) - 0.05f : -0.05f * Smooth(0.4f, 0f, off);
            y += 0.10f * (Noise(x * 0.23f, z * 0.23f, 12) - 0.5f) * Smooth(0f, 2f, off);
            // The bank he stood on.
            var bank = 3.66f * Smooth(-2.3f, 1.2f, x) * Smooth(18f, 7f, x) * Smooth(-31f, -23.5f, z) * Smooth(-10.5f, -17.2f, z);
            y += bank;
            var flat = Smooth(2.6f, 0.4f, Mathf.Max(Mathf.Abs(x - InnAt.x) - InnHalf, Mathf.Abs(z - InnAt.z) - InnDeep));
            return Mathf.Lerp(y, InnFloor, flat);
        }

        public override float Ground(float x, float z) => Land(x, z);

        readonly List<Vector3> inWay = new List<Vector3>();

        protected override bool Walkable(float x, float z) => Open(x, z);

        public bool Open(float x, float z)
        {
            if (x < -17f || x > 18.6f || z < -31.5f || z > 59f) return false;
            if (Mathf.Abs(x - InnAt.x) < InnHalf + 0.45f && Mathf.Abs(z - InnAt.z) < InnDeep + 0.45f) return false;
            foreach (var p in inWay)
                if ((x - p.x) * (x - p.x) + (z - p.y) * (z - p.y) < p.z * p.z) return false;
            // Nobody climbs the steep side of the bank.
            const float e = 0.1f;
            if (W(Land(x + e, z) - Land(x - e, z), Land(x, z + e) - Land(x, z - e)).magnitude > 2f * e * 1.3f) return false;
            return !Rolls(x, z);
        }

        protected override int Underfoot(float x, float z) => Off(x, z, out _) < 0.1f ? 0 : 1;

        static readonly Vector3 CypressAt = new Vector3(-0.2f, 0f, 0.5f);
        static readonly Vector3 Milestone = new Vector3(6.6f, 0f, -7.4f);

        protected override System.Action<ArtMesh>[] Parts(ArtScene s)
        {
            inWay.Clear();
            inWay.Add(new Vector3(CypressAt.x, CypressAt.z, 1.25f));
            foreach (var t in Beside) inWay.Add(new Vector3(t.x, t.y, 0.55f));
            inWay.Add(new Vector3(Milestone.x, Milestone.z, 0.35f));
            var easel = s.At("painting");
            inWay.Add(new Vector3(easel.x, easel.z, 0.6f));
            Shine(V(InnAt.x - 2.2f, InnFloor + 1.4f, InnAt.z - InnDeep - 1.1f), 1.0f, 8f);
            Shine(V(InnAt.x + 1.9f, InnFloor + 1.4f, InnAt.z - InnDeep - 1.1f), 1.0f, 8f);
            Shine(V(InnAt.x + InnHalf + 1.0f, InnFloor + 1.4f, InnAt.z), 0.8f, 7f);
            return new System.Action<ArtMesh>[]
            {
                Lie, RoadStrokes, Verge, m => Canes(m, 0), m => Canes(m, 1), m => Canes(m, 2), Grass, GreatCypress, SmallCypresses, House, Thatch, Stone, Around, Hills,
                m => Easel(m, s, "nr-wood", "picture-night-road", 0.73f, 0.92f),
            };
        }

        void Shine(Vector3 at, float strong, float reach)
        {
            lock (lamps) lamps.Add(new Lamp { at = at, color = new Color(1f, 0.58f, 0.20f) * strong, reach = reach });
        }

        static Vector3 Up(Vector3 p)
        {
            const float e = 0.09f;
            return V(Land(p.x - e, p.z) - Land(p.x + e, p.z), 2f * e, Land(p.x, p.z - e) - Land(p.x, p.z + e)).normalized;
        }

        /// A stretch of land between two lines that both run north.
        static void Strip(ArtMesh m, string look, float from, float to, int along, int across, System.Func<float, float> near, System.Func<float, float> far, float bend = 1f)
        {
            Vector3 At(float u, float v) { float z = Mathf.Lerp(from, to, v), x = Mathf.Lerp(near(z), far(z), Mathf.Pow(u, bend)); return V(x, Land(x, z), z); }
            m.Grid(look, across, along, At, (u, v) => { var p = At(u, v); var r = Road(p.z); return new Vector2(p.z, p.x - r.x); }, Up,
                (u, v) => { var p = At(u, v); return new Vector4((Noise(p.x * 0.5f, p.z * 0.5f, 7) - 0.5f) * 0.36f, 0f, 0f, 0f); });
        }

        static float Edge(float z, float side, float more) { var r = Road(z); return r.x + side * (r.y + more) * Mathf.Sqrt(1f + r.w * r.w); }

        /// The road, the verge and the ground on both sides, as far as the place goes.
        void Lie(ArtMesh m)
        {
            m.Zone("land");
            Strip(m, "nr-road", South, North, 170, 18, z => Edge(z, -1f, 0f), z => Edge(z, 1f, 0f));
            Strip(m, "nr-verge", South, North, 170, 4, z => Edge(z, -1f, 0f), z => Edge(z, -1f, 1.25f));
            Strip(m, "nr-earth", South, North, 170, 26, z => Edge(z, -1f, 1.25f), z => West, 1.3f);
            // Fine enough to follow the bank: whoever walks down it has the ground under their feet.
            Strip(m, "nr-grass", South, North, 300, 64, z => Edge(z, 1f, 0f), z => East);
        }

        /// A flat dab of thick paint on the land.
        static void Dab(ArtMesh m, string look, float x, float z, Vector2 run, float longer, float wide, float tone, float seed, float thick = 0.012f)
        {
            var side = W(-run.y, run.x);
            m.Grid(look, 5, 2, (u, v) =>
            {
                var p = W(x, z) + run * ((u - 0.5f) * longer) + side * ((v - 0.5f) * wide * Mathf.Sin(Mathf.Lerp(0.35f, 2.79f, u)) + 0.03f * longer * Mathf.Sin(u * 3f + seed));
                return V(p.x, Land(p.x, p.y) + 0.005f + thick * Mathf.Sin(v * Mathf.PI) * Mathf.Sin(Mathf.Lerp(0.3f, 2.84f, u)), p.y);
            }, (u, v) => new Vector2(u * longer + seed % 61, v * wide * 2f), p => Vector3.up, (u, v) => new Vector4(tone, 0f, 0f, 0f));
        }

        static bool OnStrip(float x, float z) => z > -13f && z < -2.6f && Mathf.Abs(x - (-0.95f + 0.30f * Mathf.Sin(z * 0.7f))) < 0.62f * Mathf.Sin(Mathf.InverseLerp(-13.6f, -2.4f, z) * Mathf.PI) + 0.12f;

        /// It runs like water: long pale strokes that go where the road goes, gray, lilac and blue, with green and yellow
        /// between, and a tongue of grass down the middle where no wheel goes.
        void RoadStrokes(ArtMesh m)
        {
            m.Zone("soft strokes");
            var random = new System.Random(518);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            for (var k = 0; k < ArtLevel.Of(12500); k++)
            {
                float z = k % 5 < 3 ? R(South, 14f) : R(-4f, North), on = R(-1f, 1f);
                var r = Road(z);
                var x = r.x + on * r.y;
                var ahead = Road(Mathf.Min(z + 1.5f, North));
                var run = W(ahead.x + on * ahead.y - x, 1.5f);
                run = (run.normalized + W(R(-0.16f, 0.16f), 0f)).normalized;
                var pick = R(0f, 1f);
                if (OnStrip(x, z))
                {
                    Dab(m, pick < 0.6f ? "nr-vergedab" : "nr-vergepale", x, z, run, R(0.2f, 0.5f), R(0.04f, 0.08f), R(-0.3f, 0.2f), k, 0.02f);
                    if (k % 2 == 0) Blade(m, "nr-blade", V(x, Land(x, z), z), R(0.10f, 0.26f), R(0.012f, 0.02f), R(0f, 6.28f), R(0.2f, 0.8f), R(-0.2f, 0.2f));
                    continue;
                }
                var look = pick < 0.40f ? "nr-roadpale" : pick < 0.62f ? "nr-roadlilac" : pick < 0.78f ? "nr-roadblue" : pick < 0.91f ? "nr-roadgreen" : "nr-roadgold";
                Dab(m, look, x, z, run, R(0.35f, 1.05f), R(0.045f, 0.10f), R(-0.28f, 0.22f), k);
            }
        }

        /// The green edge under the canes, laid thick, with one dark line where it meets the road.
        void Verge(ArtMesh m)
        {
            m.Zone("soft strokes");
            var random = new System.Random(233);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            for (var z = South; z < North - 0.5f; z += 0.5f)
            {
                Vector3 At(float zz) { var x = Edge(zz, -1f, 0.04f + 0.10f * Mathf.Sin(zz * 1.9f)); return V(x, Land(x, zz) + 0.008f, zz); }
                m.Limb("nr-line", At(z), At(z + 0.52f), 0.022f, 0.022f, Vector3.zero, 5);
            }
            for (var k = 0; k < ArtLevel.Of(5200); k++)
            {
                float z = R(South, North), out_ = R(0.08f, 1.5f), x = Edge(z, -1f, out_);
                var r = Road(z);
                if (x < West) continue;
                if (k % 5 < 2) Dab(m, R(0f, 1f) < 0.65f ? "nr-vergedab" : "nr-vergepale", x, z, (W(r.w, 1f) + W(R(-0.5f, 0.3f), 0f)).normalized, R(0.22f, 0.55f), R(0.05f, 0.09f), R(-0.3f, 0.25f), k, 0.025f);
                else if (!Meadow(x, z)) Blade(m, k % 7 == 0 ? "nr-bladeblue" : "nr-blade", V(x, Land(x, z), z), R(0.14f, 0.40f), R(0.012f, 0.022f), R(0f, 6.28f), R(0.2f, 0.8f), R(-0.25f, 0.2f));
            }
        }

        /// The tall yellow canes of his letter. Each is a stem that bends in the night wind, with long leaves near its top; the
        /// nearest to the road stand thickest.
        void Canes(ArtMesh m, int part)
        {
            m.Zone("soft canes");
            var random = new System.Random(900 + part);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            var ends = new[] { South, -13f, 14f, 48f };
            for (var k = 0; k < ArtLevel.Of(new[] { 6200, 11500, 7800 }[part], 0.6f); k++)
            {
                float z = R(ends[part], ends[part + 1]), out_ = 1.25f + 17f * Mathf.Pow(R(0f, 1f), 1.7f), x = Edge(z, -1f, out_);
                if (x < West + 0.1f) continue;
                if ((x - CypressAt.x) * (x - CypressAt.x) + (z - CypressAt.z) * (z - CypressAt.z) < 3.4f) continue;
                if (Mathf.Abs(x - InnAt.x) < InnHalf + 1.6f && Mathf.Abs(z - InnAt.z) < InnDeep + 2.2f) continue;
                // The yard before the inn, open to the road.
                if (x > 5.2f && z > 37.5f && z < InnAt.z) continue;
                // They come up along the edge, and thin out here and there so that one can go in.
                if (Noise(x * 0.35f, z * 0.35f, 31) > 0.76f) continue;
                var foot = V(x, Land(x, z) - 0.03f, z);
                float high = Mathf.Lerp(0.9f, 1f, Smooth(1.2f, 2.4f, out_)) * R(1.45f, 2.25f), pick = R(0f, 1f), yaw = R(0f, 6.28f), lean = R(0.12f, 0.55f), tone = R(-0.30f, 0.24f);
                var look = pick < 0.50f ? "nr-cane" : pick < 0.60f ? "nr-canepale" : pick < 0.88f ? "nr-caneorange" : pick < 0.95f ? "nr-canegreen" : "nr-caneblue";
                Blade(m, look, foot, high, R(0.030f, 0.050f), yaw, lean, tone);
                for (var j = 0; j < 2; j++)
                {
                    float up = high * R(0.35f, 0.86f), turn = R(0f, 6.28f);
                    Blade(m, j == 0 ? look : "nr-canepale", foot + Vector3.up * (up * (1f - 0.2f * lean)) + V(-Mathf.Sin(yaw), 0f, Mathf.Cos(yaw)) * (lean * high * (up / high) * (up / high)), R(0.35f, 0.75f), R(0.035f, 0.06f), turn, R(0.9f, 1.6f), tone + 0.05f);
                }
            }
        }

        void Grass(ArtMesh m)
        {
            m.Zone("soft strokes");
            var random = new System.Random(77);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            for (var k = 0; k < ArtLevel.Of(9500); k++)
            {
                float z = k % 3 == 0 ? R(-32f, -8f) : R(South, North), x = R(Edge(z, 1f, 0.02f), East);
                if (x > East || Mathf.Abs(x - InnAt.x) < InnHalf + 0.1f && Mathf.Abs(z - InnAt.z) < InnDeep + 0.1f) continue;
                var r = Road(z);
                var down = Up(V(x, 0f, z));
                var pick = R(0f, 1f);
                // On the bank they follow its fall, elsewhere the road.
                var run = down.y < 0.93f ? W(down.x, down.z).normalized : (W(r.w, 1f) + W(R(-0.4f, 0.7f), 0f)).normalized;
                if (Meadow(x, z)) continue;
                if (k % 2 == 0) Dab(m, pick < 0.42f ? "nr-vergedab" : pick < 0.72f ? "nr-vergepale" : pick < 0.88f ? "nr-roadgold" : "nr-roadblue", x, z, run, R(0.25f, 0.7f), R(0.05f, 0.10f), R(-0.3f, 0.2f), k, 0.02f);
                else Blade(m, k % 7 == 0 ? "nr-bladeblue" : "nr-blade", V(x, Land(x, z), z), R(0.10f, 0.34f), R(0.011f, 0.020f), R(0f, 6.28f), R(0.2f, 0.8f), R(-0.25f, 0.2f));
            }
        }

        /// The grass on both edges, blade by blade where one walks: high on the bank, short by the wheels, none under a roof.
        protected override Rect? Field => new Rect(-5.5f, -31f, 18f, 32f);
        protected override ArtGrass.Colors FieldColors => new ArtGrass.Colors { deep = "#122008", leaf = "#3c5a24", light = "#8a9a52", dry = "#a89a58", shine = "#c4d0c8" };

        protected override ArtGrass.Spot Grown(float x, float z)
        {
            var spot = new ArtGrass.Spot { height = Land(x, z) };
            var off = Off(x, z, out var side);
            var edge = side < 0f ? Smooth(0.05f, 0.35f, off) * Smooth(1.7f, 1.2f, off) * 0.8f : Smooth(0f, 0.4f, off);
            spot.tall = Mathf.Lerp(0.14f, 0.38f, Noise(x * 0.4f, z * 0.4f, 24)) * edge * Mathf.Lerp(0.55f, 1f, Smooth(0.30f, 0.60f, Noise(x * 0.6f, z * 0.6f, 25)));
            if (OnStrip(x, z)) spot.tall = 0.17f;
            foreach (var p in inWay) spot.tall *= Smooth(p.z - 0.15f, p.z + 0.45f, W(x - p.x, z - p.y).magnitude);
            // Where he stood it is trodden down.
            spot.tall *= Mathf.Lerp(0.35f, 1f, Smooth(0.5f, 1.4f, (W(x, z) - Painter).magnitude));
            spot.lie = ArtGrass.Combed(x, z, Vector2.zero, 57) * 0.8f;
            return spot;
        }

        static bool Meadow(float x, float z) => x > -5.3f && x < 12.3f && z > -30.8f && z < 0.8f;

        // ---- the cypresses ----

        /// Its outline, from the canvas: how high, as a part of twenty and a half meters, and how wide from the middle.
        static readonly Vector2[] Outline = { W(0.030f, 0.80f), W(0.055f, 1.40f), W(0.107f, 1.85f), W(0.17f, 1.82f), W(0.24f, 2.18f), W(0.32f, 2.24f), W(0.38f, 1.98f), W(0.46f, 1.64f), W(0.55f, 1.38f), W(0.645f, 1.08f), W(0.78f, 0.74f), W(0.90f, 0.40f), W(1f, 0.03f) };
        const float Tall = 20.5f;

        static readonly Cypresses.Leaf[] Leaves =
        {
            new Cypresses.Leaf { look = "nr-cypress", share = 0.66f, big = 0.62f, out_ = 1f, wide = 0.75f }, new Cypresses.Leaf { look = "nr-cypressblue", share = 0.10f, big = 0.55f, out_ = 1.02f, wide = 0.7f },
            new Cypresses.Leaf { look = "nr-cypressochre", share = 0.11f, big = 0.42f, out_ = 1.17f, wide = 0.62f }, new Cypresses.Leaf { look = "nr-cypressgreen", share = 0.13f, big = 0.42f, out_ = 1.18f, wide = 0.62f },
        };

        void GreatCypress(ArtMesh m)
        {
            var foot = V(CypressAt.x, Land(CypressAt.x, CypressAt.z), CypressAt.z);
            Cypresses.Tree(m, foot, Tall, Outline, "nr-cypress", Leaves, 9000, 7);
            // Two trunks, red where the light finds them, and roots that hold the edge of the road.
            m.Zone("land");
            foreach (var side in new[] { -1f, 1f })
            {
                var at = V(foot.x + side * 0.36f, foot.y - 0.2f, foot.z + side * 0.08f);
                m.Limb("nr-trunk", at, V(foot.x + side * 0.15f, foot.y + 3.4f, foot.z), 0.29f, 0.17f, V(side * 0.10f, 0f, 0f), 13);
                for (var k = 0; k < 5; k++)
                {
                    float a = (side < 0f ? 1.9f : -1.2f) + k * 0.62f, out_ = Mathf.Lerp(0.7f, 1.2f, Hash(k, (int)side + 2, 51));
                    var end = V(at.x + Mathf.Cos(a) * out_, 0f, at.z + Mathf.Sin(a) * out_);
                    end.y = Land(end.x, end.z) - 0.05f;
                    m.Limb("nr-trunk", at + Vector3.up * 0.50f, end, 0.13f, 0.03f, Vector3.up * 0.06f, 8);
                }
            }
        }

        /// The dark ones by the inn: where, how tall and how wide.
        static readonly Vector4[] Beside = { new Vector4(6.4f, 49.6f, 11.2f, 0.95f), new Vector4(11.0f, 53.6f, 9.6f, 0.70f), new Vector4(14.6f, 53.2f, 12.8f, 1.10f), new Vector4(4.0f, 52f, 6.2f, 0.45f) };

        void SmallCypresses(ArtMesh m)
        {
            for (var i = 0; i < Beside.Length; i++)
            {
                var t = Beside[i];
                var shape = new[] { W(0.03f, 0.4f * t.w), W(0.14f, 0.9f * t.w), W(0.34f, t.w), W(0.62f, 0.72f * t.w), W(0.85f, 0.34f * t.w), W(1f, 0.02f) };
                Cypresses.Tree(m, V(t.x, Land(t.x, t.y) - 0.1f, t.y), t.z, shape, "nr-cypress", Leaves, (int)(t.z * 48f), 20 + i);
            }
        }

        // ---- the inn ----

        /// Low walls the color of old copper, and every window lit orange, as his letter has them.
        void House(ArtMesh m)
        {
            m.Zone("land");
            var h = new PaintedHouses(m) { Sunk = 0.8f };
            float x0 = InnAt.x - InnHalf, x1 = InnAt.x + InnHalf, z0 = InnAt.z - InnDeep, z1 = InnAt.z + InnDeep, y = InnFloor;
            List<PaintedHouses.Hole> Holes(params float[] at)
            {
                var all = new List<PaintedHouses.Hole>();
                foreach (var x in at) all.Add(new PaintedHouses.Hole { x = x, y = 0.85f, w = 0.80f, h = 0.95f, shutters = true, lit = true });
                return all;
            }
            var front = Holes(0.95f, 2.65f, 6.10f);
            front.Add(new PaintedHouses.Hole { x = 4.35f, y = 0f, w = 0.98f, h = 1.95f, door = true });
            h.Face(Inn, V(x0, y, z0), Vector3.right, Vector3.back, InnHalf * 2f, InnWall, front, 501);
            h.Face(Inn, V(x1, y, z1), Vector3.left, Vector3.forward, InnHalf * 2f, InnWall, Holes(2.2f, 5.2f), 502);
            h.Face(Inn, V(x0, y, z1), Vector3.back, Vector3.left, InnDeep * 2f, InnWall, Holes(2.1f), 503);
            h.Face(Inn, V(x1, y, z0), Vector3.forward, Vector3.right, InnDeep * 2f, InnWall, Holes(0.8f, 3.3f), 504);
            foreach (var side in new[] { -1f, 1f })
            {
                var x = InnAt.x + side * InnHalf;
                m.Corner("nr-wall", V(x, y + InnWall, z0), V(x, y + InnWall, z1), V(x, y + InnRidge - 0.12f, InnAt.z), V(x + side * 5f, y + 3f, InnAt.z));
            }
            foreach (var (x, high) in new[] { (InnAt.x - 0.6f, 1.05f), (InnAt.x + 2.7f, 0.85f) })
            {
                m.Box("nr-chimney", V(x, y + InnRidge + high * 0.5f - 0.35f, InnAt.z + 0.1f), new Vector3(0.62f, high + 0.7f, 0.52f));
                m.Box("nr-stone", V(x, y + InnRidge + high + 0.03f, InnAt.z + 0.1f), new Vector3(0.74f, 0.09f, 0.64f));
            }
            // A bench by the door, for whoever waits for the cart.
            m.Board("nr-wood", V(InnAt.x - 1.35f, y + 0.44f, z0 - 0.42f), new Vector3(1.5f, 0.05f, 0.34f));
            foreach (var side in new[] { -0.6f, 0.6f }) m.Box("nr-wood", V(InnAt.x - 1.35f + side, y + 0.2f, z0 - 0.42f), new Vector3(0.07f, 0.46f, 0.30f));
        }

        /// Straw laid thick, green with moss, that has settled between its two ends.
        void Thatch(ArtMesh m)
        {
            m.Zone("land");
            Vector3 On(float side, float u, float v)
            {
                float x = InnAt.x + Mathf.Lerp(-InnHalf - 0.45f, InnHalf + 0.45f, u), sag = 0.24f * Mathf.Sin(u * Mathf.PI) + 0.07f * Mathf.Sin(u * 11f + side);
                float z = Mathf.Lerp(InnDeep + 0.55f, 0f, v), up = Mathf.Lerp(InnWall - 0.28f, InnRidge, v) + 0.24f * Mathf.Sin(v * Mathf.PI) - sag * v;
                return V(x, InnFloor + up, InnAt.z + side * z);
            }
            foreach (var side in new[] { -1f, 1f })
            {
                m.Grid("nr-thatch", 26, 12, (u, v) => On(side, u, v), (u, v) => new Vector2(v * 3.8f, u * 8.6f), p => V(0f, 0.75f, side), (u, v) => new Vector4((Noise(u * 9f, v * 4f, 9) - 0.5f) * 0.5f, 0f, 0f, 0f));
                m.Grid("nr-thatchdark", 20, 6, (u, v) => On(side, u, v) - V(0f, 0.20f, side * 0.10f * (1f - v)), (u, v) => new Vector2(v * 3.8f, u * 8.6f), p => V(0f, -0.75f, -side));
                for (var k = 0; k < 26; k++) m.Limb("nr-thatchdark", On(side, k / 26f, 0f) - Vector3.up * 0.09f, On(side, (k + 1) / 26f, 0f) - Vector3.up * 0.09f, 0.12f, 0.12f, Vector3.zero, 8);
                foreach (var end in new[] { 0f, 1f })
                    for (var k = 0; k < 10; k++) m.Limb("nr-thatchdark", On(side, end, k / 10f) - Vector3.up * 0.09f, On(side, end, (k + 1) / 10f) - Vector3.up * 0.09f, 0.12f, 0.12f, Vector3.zero, 8);
            }
            m.Zone("soft strokes");
            for (var k = 0; k < ArtLevel.Of(1500); k++)
            {
                float side = k % 2 * 2f - 1f, u = Hash(k, 1, 57), v = Hash(k, 2, 57) * 0.9f, longer = Mathf.Lerp(0.06f, 0.13f, Hash(k, 3, 57)), wide = Mathf.Lerp(0.006f, 0.011f, Hash(k, 4, 57)), pick = Hash(k, 5, 57), slant = (Hash(k, 6, 57) - 0.5f) * 0.05f;
                m.Grid(pick < 0.45f ? "nr-thatchpale" : pick < 0.8f ? "nr-thatch" : "nr-thatchdark", 2, 3,
                    (p, q) => On(side, Mathf.Clamp01(u + (p - 0.5f) * 2f * wide * Mathf.Sin(Mathf.Lerp(0.4f, 2.7f, q)) + slant * q), Mathf.Min(1f, v + longer * (1f - q))) + V(0f, 0.8f, side * 0.6f) * (0.014f + 0.025f * Mathf.Sin(p * Mathf.PI) * Mathf.Sin(q * 2.6f)),
                    (p, q) => new Vector2(q * 0.5f + k, p * 0.1f), p => V(0f, 0.75f, side), (p, q) => new Vector4((Hash(k, 7, 57) - 0.5f) * 0.5f, 0f, 0f, 0f));
            }
        }

        /// A stone that counts the way, where the little owl sits.
        void Stone(ArtMesh m)
        {
            m.Zone("land");
            var y = Land(Milestone.x, Milestone.z);
            m.Loft("nr-stone", new[] { V(Milestone.x, y - 0.2f, Milestone.z), V(Milestone.x, y + 0.48f, Milestone.z), V(Milestone.x, y + 0.57f, Milestone.z), V(Milestone.x, y + 0.63f, Milestone.z), V(Milestone.x, y + 0.66f, Milestone.z) },
                new[] { W(0.23f, 0.15f), W(0.215f, 0.135f), W(0.195f, 0.125f), W(0.135f, 0.095f), W(0.02f, 0.02f) }, Vector3.up, 14, 4);
        }

        // ---- beyond the place, when nothing else is there ----

        void Around(ArtMesh m)
        {
            m.Zone("land around");
            Strip(m, "nr-earth", South, North, 60, 14, z => West, z => -150f, 1.7f);
            Strip(m, "nr-grass", South, North, 60, 14, z => East, z => 150f, 1.7f);
            foreach (var (a, b) in new[] { (-150f, South), (North, 190f) })
            {
                Strip(m, "nr-road", a, b, 40, 6, z => Edge(z, -1f, 0f), z => Edge(z, 1f, 0f));
                Strip(m, "nr-earth", a, b, 40, 20, z => Edge(z, -1f, 0f), z => -150f, 1.7f);
                Strip(m, "nr-grass", a, b, 40, 20, z => Edge(z, 1f, 0f), z => 150f, 1.7f);
            }
            // The field goes on, in larger strokes the farther off it lies, and turns to rows of green on the other side.
            m.Zone("soft around");
            var random = new System.Random(41);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            for (var k = 0; k < ArtLevel.Of(12000); k++)
            {
                float a = R(0f, 6.2832f), far = Mathf.Lerp(20f, 140f, Mathf.Pow(R(0f, 1f), 1.6f)), x = Mathf.Cos(a) * far, z = 14f + Mathf.Sin(a) * far * 1.15f;
                if (x > West && x < East && z > South && z < North || Off(x, z, out var side) < 0.9f) continue;
                float away = V(x - Painter.x, 0f, z - Painter.y).magnitude, big = Mathf.Lerp(1f, 4.5f, Mathf.InverseLerp(20f, 140f, away)), pick = R(0f, 1f);
                if (side < 0f && z > -30f)
                    Blade(m, pick < 0.5f ? "nr-cane" : pick < 0.72f ? "nr-canepale" : pick < 0.93f ? "nr-caneorange" : "nr-canegreen", V(x, Land(x, z) - 0.05f, z), R(1.4f, 2.2f), 0.09f * big, R(0f, 6.28f), R(0.2f, 0.6f), R(-0.3f, 0.2f));
                else
                    Dab(m, pick < 0.4f ? "nr-vergedab" : pick < 0.75f ? "nr-vergepale" : pick < 0.9f ? "nr-roadgold" : "nr-roadblue", x, z, W(0.35f, 1f).normalized, 0.8f * big, 0.12f * big, R(-0.3f, 0.2f), k, 0.03f);
            }
        }

        /// How high the hills stand in a direction: 0 is the ridge behind, 1 the lower one before it.
        static float Ridge(int line, float a) => line == 0
            ? 15f + 26f * Mathf.Pow(Noise(Mathf.Cos(a) * 2.3f + 9f, Mathf.Sin(a) * 2.3f + 9f, 5), 1.4f) + 7f * Noise(Mathf.Cos(a) * 9f + 20f, Mathf.Sin(a) * 9f + 20f, 6)
            : 5.0f + 9f * Noise(Mathf.Cos(a) * 3.1f + 31f, Mathf.Sin(a) * 3.1f + 31f, 8) + 2f * Noise(Mathf.Cos(a) * 14f + 40f, Mathf.Sin(a) * 14f + 40f, 9);

        /// The low blue hills of his letter, in two lines, with a pale plain before them.
        void Hills(ArtMesh m)
        {
            m.Zone("far hills");
            for (var line = 0; line < 2; line++)
            {
                int n = line;
                float far = n == 0 ? 330f : 250f;
                m.Grid(n == 0 ? "nr-hill" : "nr-hillnear", 180, 7, (u, v) =>
                {
                    float a = u * 6.2831853f, r = far + 60f * v * (n == 0 ? 1f : 0.6f);
                    return V(Mathf.Cos(a) * r, Mathf.Lerp(-6f, Ridge(n, a) + 2f, Mathf.Sin(v * Mathf.PI * 0.5f)), Mathf.Sin(a) * r + 10f);
                }, (u, v) => new Vector2(u * 6.2831853f * far * 0.09f, v * 7f), p => V(-p.x, far * 0.5f, 10f - p.z), (u, v) => new Vector4(0.16f * v - 0.1f, 0f, 0f, 0f));
            }
            // Dark lines run along both ridges, as he drew hills, and paler paint between.
            m.Zone("far hills");
            for (var k = 0; k < ArtLevel.Of(4600); k++)
            {
                var back = k % 9 < 5;
                float a = Hash(k, 1, 61) * 6.2831853f, v = 0.12f + 0.86f * Hash(k, 2, 61), long_ = Mathf.Lerp(0.03f, 0.085f, Hash(k, 3, 61)), wide = Mathf.Lerp(0.5f, 1.3f, Hash(k, 4, 61)) * (back ? 1.5f : 1f), pick = Hash(k, 5, 61), fall = (Hash(k, 6, 61) - 0.3f) * 5f;
                float r = back ? 326f + 60f * v : 248f + 36f * v;
                m.Grid(pick < 0.30f ? "nr-hill" : pick < 0.62f ? "nr-hillnear" : pick < 0.82f ? "nr-roadblue" : pick < 0.92f || back ? "nr-roadlilac" : "nr-vergepale", 5, 1, (p, q) =>
                {
                    var at = a + (p - 0.5f) * long_;
                    return V(Mathf.Cos(at) * r, Mathf.Lerp(-6f, Ridge(back ? 0 : 1, at) + 2f, Mathf.Sin(v * Mathf.PI * 0.5f)) + fall * (p - 0.5f) + (q - 0.5f) * wide * Mathf.Sin(Mathf.Lerp(0.4f, 2.74f, p)) * 2f + 0.4f, Mathf.Sin(at) * r + 10f);
                }, (p, q) => new Vector2(p * 4f + k, q), p => V(-p.x, 60f, 10f - p.z), (p, q) => new Vector4((Hash(k, 7, 61) - 0.5f) * 0.5f, 0f, 0f, 0f));
            }
            m.Grid("nr-plain", 90, 3, (u, v) => { float a = u * 6.2831853f, r = Mathf.Lerp(130f, 262f, v); return V(Mathf.Cos(a) * r, Mathf.Lerp(-1f, 2.2f, v), Mathf.Sin(a) * r + 10f); },
                (u, v) => new Vector2(u * 90f, v * 20f), p => Vector3.up);
        }
    }
}
