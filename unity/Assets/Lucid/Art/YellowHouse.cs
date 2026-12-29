using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Art
{
    /// The Yellow House as a place to live in for a while: the square and the street of the canvas, the train on its bridge,
    /// and the house itself, open from the street door to the bedroom he painted a few weeks later.
    ///
    /// x is east, y up, z north; the picture looks north and a little west. Lengths come from the canvas: every head on it
    /// lies on one line, which is the height of his eyes, and the side of the house runs to a point at its right edge, so the
    /// view is 60 degrees wide and turned 24 degrees from the street. The bedroom is laid out from the other canvas the same way.
    public sealed partial class YellowHouse : ArlesPlace
    {
        public const string SceneId = "yellow-house";

        // The house, the stair house beside it and the grocer's: one front, one depth.
        const float Front = 21.5f, Back = 31.6f, East = -8.1f, Mid = -13.8f, Link = -16.6f, West = -22.6f, High = 6.5f;
        const float Deck = 0.1f, Upper = 3.15f, Under = 2.92f, Top = 5.95f;
        const float StairWest = -15.33f, StairEast = -14.4f, StairTop = 26.2f, StairFoot = 30.4f;
        const float Hotel = -10.3f, HotelNear = 42f, HotelFar = 63f, Bridge = 80f, BridgeBack = 88f, Second = 112f;
        // The bedroom's corners. His room was not square, and neither is this one.
        static readonly Vector2 A = new Vector2(-10.35f, 22.30f), B = new Vector2(-13.54f, 21.85f), C = new Vector2(-13.90f, 27.0f), D = new Vector2(-10.12f, 27.0f);

        static readonly PaintedHouses.Trim Yellow = new PaintedHouses.Trim
        {
            wall = "yh-wall", frame = "yh-frame", shutter = "yh-shutter", door = "yh-door", pane = "yh-pane", window = "yh-window", stone = "yh-stone", roof = "yh-roof", iron = "yh-iron",
        };
        static PaintedHouses.Trim Gray()
        {
            var t = Yellow.Walled("yh-ochre");
            t.shutter = "yh-gray";
            t.door = "yh-ochredoor";
            return t;
        }
        static readonly PaintedHouses.Trim Ochre = Gray(), Cream = Gray().Walled("yh-cream"), Pale = Gray().Walled("yh-pale"), Pink = Yellow.Walled("yh-pink"), Terra = Gray().Walled("yh-terra"), Masonry = Yellow.Walled("yh-bridge");
        static readonly PaintedHouses.Trim White = Inside("yh-white", "yh-green"), Violet = Inside("yh-violet", "yh-lilac"), Plain = Inside("yh-white", "yh-ochredoor");

        static PaintedHouses.Trim Inside(string wall, string wood) => new PaintedHouses.Trim
        {
            wall = wall, frame = wood, shutter = wood, door = wood, pane = "yh-day", window = "yh-day", stone = wall, roof = "yh-roof", iron = "yh-iron",
        };

        static readonly Vector3 light = new Vector3(-0.45f, 0.66f, -0.60f).normalized;
        bool up;

        protected override string Paint => "yh-";
        protected override string SkyLook => "yh-sky";
        protected override string FloorLook => "yh-ground";
        protected override string ShadeLook => "yh-shade";
        protected override Vector3 Light => light;
        protected override ArtShade.Piece[] Shaded => new[]
        {
            new ArtShade.Piece { middle = new Vector3(-9f, 3f, 18f), reach = 27f, deep = 110f },
            new ArtShade.Piece { middle = new Vector3(-14f, 6f, 34f), reach = 84f, deep = 260f },
            new ArtShade.Piece { middle = new Vector3(-14f, 6f, 34f), reach = 84f, deep = 60f },
        };

        public override void Ambient(out Color sky, out Color equator, out Color ground)
        {
            sky = new Color(0.42f, 0.56f, 0.72f);
            equator = new Color(0.62f, 0.60f, 0.46f);
            ground = new Color(0.52f, 0.46f, 0.28f);
        }

        protected override void Lay(ArtScene s) { }

        static readonly string[] Blues = { "#0a3358", "#104870", "#17588a", "#2368a0", "#4080ae", "#7aa4b8" };

        protected override void Sky()
        {
            Shader.SetGlobalTexture("_ArtStrokes", Resources.Load<Texture2D>(ArtMaterials.Strokes));
            Shader.SetGlobalVectorArray("_HouseBlue", Pigments(Blues));
            Shader.SetGlobalVector("_ArtMoonDir", root.TransformDirection(light));
            Shader.SetGlobalVector("_ArtMoonColor", new Color(1.0f, 0.95f, 0.76f).linear);
            Shader.SetGlobalVector("_ArtAir", new Color(0.36f, 0.42f, 0.44f).linear);
            var mist = ArtMaterials.Hex("#7c9a9c").linear;
            Shader.SetGlobalVector("_ArtMist", new Vector4(mist.r, mist.g, mist.b, 0.0011f));
            ArtBreeze.Blow(root, 0.8f, -0.5f, 0.35f);
            // The shaded side of a house in that sun is a pale green on the canvas, and not a gray.
            var shade = new Color(0.80f, 0.87f, 0.76f).linear;
            Shader.SetGlobalVector("_ArtDusk", new Vector4(shade.r, shade.g, shade.b, 1f));
        }

        // ---- where one can be ----

        static bool In(float x, float z, float x0, float x1, float z0, float z1) => x > x0 && x < x1 && z > z0 && z < z1;
        static bool Indoors(float x, float z) => In(x, z, Link, East, Front, Back);
        static bool OnStairs(float x, float z) => In(x, z, StairWest, StairEast, StairTop, StairFoot);
        static float Stair(float z) => Mathf.Lerp(Upper, Deck, (z - StairTop) / (StairFoot - StairTop));

        /// The front edge of the pavement, which comes forward to a point at the corner of the street.
        static float Curb(float x) => x < -15.1f ? 19.7f : x < -8f ? Mathf.Lerp(19.7f, 15.2f, (x + 15.1f) / 7.1f) : Mathf.Lerp(15.2f, 13.4f, (x + 8f) / 3f);
        static bool OnPavement(float x, float z) => z <= Front + 0.05f ? In(x, z, -24f, -5f, Curb(x), 99f) : In(x, z, -10.4f, -5f, Front, HotelFar);

        // The gas company was digging. Two banks of sand with a gap to cross by, and beside them the trench.
        static readonly Vector2[] Sand1 = { new Vector2(-4.6f, 2.2f), new Vector2(-6.3f, 6.7f), new Vector2(-5.7f, 9.4f) }, Sand2 = { new Vector2(-2.1f, 11.4f), new Vector2(-2.4f, 20f), new Vector2(-2.8f, 42f) };
        static readonly Vector2[] Ditch1 = { new Vector2(-2.7f, 2.2f), new Vector2(-4.2f, 6.6f), new Vector2(-3.8f, 9.4f) }, Ditch2 = { new Vector2(-0.2f, 12f), new Vector2(-0.5f, 20f), new Vector2(-0.9f, 42f) };

        static float Off(Vector2[] line, float x, float z)
        {
            var at = new Vector2(x, z);
            var near = float.MaxValue;
            for (var i = 0; i + 1 < line.Length; i++)
            {
                var d = line[i + 1] - line[i];
                near = Mathf.Min(near, (line[i] + d * Mathf.Clamp01(Vector2.Dot(at - line[i], d) / d.sqrMagnitude) - at).magnitude);
            }
            return near;
        }

        static float Land(float x, float z)
        {
            if (x < -9f || x > 3f || z < 0f || z > 45f) return 0f;
            float Bank(Vector2[] line, float high, float wide)
            {
                var k = 1f - Off(line, x, z) / (wide * (0.85f + 0.3f * Noise(x * 0.5f, z * 0.5f, 7)));
                return k <= 0f ? 0f : high * (0.75f + 0.5f * Noise(x * 0.35f, z * 0.35f, 9)) * k * k * (3f - 2f * k);
            }
            var dug = Mathf.Min(Off(Ditch1, x, z), Off(Ditch2, x, z));
            return Bank(Sand1, 0.95f, 1.7f) + Bank(Sand2, 1.0f, 1.8f) - 0.42f * Smooth(0.62f, 0.25f, dug);
        }

        static float Level(float x, float z, bool above)
        {
            if (OnStairs(x, z)) return Stair(z);
            if (Indoors(x, z)) return above ? Upper : Deck;
            return OnPavement(x, z) ? Deck : Land(x, z);
        }

        public override float Ground(float x, float z) => Level(x, z, up);
        public override Vector3 Settle(Vector3 at) => at.y > 60f ? at : new Vector3(at.x, at.y + (Indoors(at.x, at.z) ? Deck : Level(at.x, at.z, false)), at.z);
        protected override void Before(Vector3 at) => up = Indoors(at.x, at.z) && at.y > 1.62f;

        protected override bool Walkable(float x, float z) => Open(x, z, up);

        /// For a test as well: whether someone on that floor can stand there.
        public bool Open(float x, float z, bool above)
        {
            const float Side = 0.35f;
            if (Indoors(x, z) || In(x, z, Link, East, Front - 0.4f, Front + 0.1f))
            {
                if (OnStairs(x, z)) return x > StairWest + 0.27f && x < StairEast - 0.27f && (above || z > 28.2f);
                if (above)
                    return In(x, z, Link + 0.45f, StairEast - 0.3f, Front + 0.5f, StairTop + 0.05f)              // the landing
                        || In(x, z, -14.95f, -13.3f, 24.38f, 24.78f)                                          // the lilac door to it
                        || In(x, z, -10.6f, -9.85f, 23.72f, 24.13f)                                            // and the one to the guest room
                        || In(x, z, -9.92f, East - 0.55f, 22.35f, 26.65f)
                        || z > 22.7f && z < 26.7f && x < Mathf.Lerp(A.x, D.x, (z - A.y) / (D.y - A.y)) - 0.3f && x > Mathf.Lerp(B.x, C.x, (z - B.y) / (C.y - B.y)) + 0.3f
                            && !In(x, z, -14f, -12.15f, 21f, 24.36f) && !In(x, z, -11.75f, -10f, 21f, 23.35f);
                return In(x, z, -10.1f, -9.5f, Front - 0.5f, 22.4f) || In(x, z, -14.88f, -14.28f, Front - 0.5f, 22.3f)   // the two street doors
                    || In(x, z, Mid + 0.55f, East - 0.55f, 22.28f, 26.45f)                                         // the studio
                    || In(x, z, -12.4f, -11.9f, 26.3f, 27.3f) || In(x, z, Mid + 0.55f, East - 0.55f, 27.15f, 31.05f)  // the kitchen
                    || In(x, z, -14.6f, -13.2f, 23.25f, 23.65f) || In(x, z, Link + 0.45f, -14.3f, 22.0f, 25.95f)      // the hall
                    || In(x, z, Link + 0.45f, StairWest - 0.25f, 25.9f, 31.1f) || In(x, z, Link + 0.45f, StairEast - 0.27f, StairFoot - 0.02f, 31.1f);
            }
            if (above) return false;
            var ok = In(x, z, -61f, 21f, -42.5f, 78f - 1.4f) && !In(x, z, -62f, -8f + Side, 74.8f, 79f)
                || In(x, z, 1f + Side, 8f - Side, 75f, 113f) || In(x, z, -5.6f, 14f, BridgeBack + 0.6f, Second - 0.6f);
            if (!ok) return false;
            foreach (var b in Built)
                if (In(x, z, b.x - Side, b.y + Side, b.z - Side, b.w + Side)) return false;
            foreach (var p in inWay)
                if ((x - p.x) * (x - p.x) + (z - p.y) * (z - p.y) < p.z * p.z) return false;
            // The yard behind the paling is not ours to walk in, nor what lies behind the houses.
            return !(x < -5f && z > 28f && x < Hotel && z < 80f) && !(x < West && z > 27.6f);
        }

        /// x from and to, z from and to.
        static readonly Vector4[] Built =
        {
            new Vector4(West, East, Front, Back), new Vector4(-23.4f, Hotel, HotelNear - 1.4f, HotelFar), new Vector4(-20f, -9.6f, HotelFar, 75f), new Vector4(-62f, -30f, 34f, 44f),
            new Vector4(-13.6f, 1.6f, -50f, -40.5f),
        };

        /// Things to walk around: x, z and how near one may come to the middle.
        readonly List<Vector3> inWay = new List<Vector3>();

        protected override int Underfoot(float x, float z) => Indoors(x, z) || OnPavement(x, z) ? 1 : 0;

        // ---- the place ----

        // The tree of the canvas first, then the avenue's planes, the garden's, and the ones that show over the roofs.
        static readonly Vector4[] Trees =
        {
            new Vector4(-31.5f, 26.4f, 12.5f, 3.4f), new Vector4(-20.5f, 36.5f, 11.5f, 2.4f), new Vector4(-16.0f, 36.0f, 11.2f, 2.3f), new Vector4(-25.5f, 35.5f, 10.5f, 2.4f),
            new Vector4(16.5f, 4f, 9f, 2.8f), new Vector4(16.5f, 18f, 9.6f, 3f), new Vector4(16.5f, 32f, 9f, 2.8f), new Vector4(16.5f, 46f, 9.8f, 3f), new Vector4(16.5f, 60f, 9f, 2.8f), new Vector4(16.5f, -11f, 9.4f, 3f),
            new Vector4(-17f, -3f, 7.5f, 2.6f), new Vector4(-27f, 3f, 8.5f, 3f), new Vector4(-22f, -15f, 9f, 3.2f), new Vector4(-34f, -9f, 8f, 2.8f), new Vector4(-13f, -19f, 7f, 2.4f), new Vector4(-43f, 0f, 9f, 3f), new Vector4(-31f, -26f, 9f, 3.1f),
            new Vector4(3.5f, 98f, 0f, 0f), new Vector4(13.6f, 72f, 8f, 2.4f),
        };

        protected override System.Action<ArtMesh>[] Parts(ArtScene s)
        {
            inWay.Clear();
            foreach (var t in Trees) if (t.z > 0f) inWay.Add(new Vector3(t.x, t.y, 0.55f));
            foreach (var t in Tables) inWay.Add(new Vector3(t.x, t.y, 0.5f));
            inWay.Add(new Vector3(-8.9f, 5.2f, 0.45f));
            inWay.Add(new Vector3(Postman.x, Postman.z, 0.5f));
            // The horse and the cart behind it, as a row of circles.
            var back = Quaternion.Euler(0f, HorseTurn, 0f) * Vector3.back;
            for (var k = 0; k < 6; k++) inWay.Add(new Vector3(HorseAt.x + back.x * (k * 0.8f - 0.5f), HorseAt.z + back.z * (k * 0.8f - 0.5f), k < 2 ? 0.5f : k == 2 ? 0.55f : 1.0f));
            var easel = s.At("painting");
            inWay.Add(new Vector3(easel.x, easel.z, 0.62f));
            foreach (var x in new[] { -21.2f, -17.2f }) inWay.Add(new Vector3(x, 20.6f, 0.4f));
            var parts = new List<System.Action<ArtMesh>>
            {
                Earth, Dabs, Pavement, Twins, House, Rooms, Bedroom, Guest, Street, Rail, Garden, Town, Beyond, m => Easel(m, s, "yh-wood", "picture-yellow-house", 0.94f, 0.76f),
            };
            for (var i = 0; i < Trees.Length; i++)
            {
                var n = i;
                if (Trees[i].z > 0f) parts.Add(m => Tree(m, new Vector3(Trees[n].x, 0f, Trees[n].y), Trees[n].z, Trees[n].w, 500 + n * 37, n == 0 ? 520 : n < 4 ? 260 : 170));
            }
            return parts.ToArray();
        }

        static PaintedHouses Houses(ArtMesh m) => new PaintedHouses(m);

        void Shine(Vector3 at, float strong, float reach)
        {
            lock (lamps) lamps.Add(new Lamp { at = at, color = new Color(1f, 0.90f, 0.62f) * strong, reach = reach });
        }

        /// All the ground is yellow too, he wrote.
        void Earth(ArtMesh m)
        {
            m.Zone("land");
            Vector4 Shade(float x, float z) => new Vector4((Noise(x * 0.22f, z * 0.22f, 3) - 0.5f) * 0.34f + 0.10f * Land(x, z), 0f, 0f, Mathf.Clamp01(Noise(x * 0.09f, z * 0.09f, 5) * 1.5f - 0.35f));
            m.Grid("yh-ground", 84, 150, (u, v) => new Vector3(Mathf.Lerp(-66f, 34f, u), -0.03f, Mathf.Lerp(-46f, 150f, v)), (u, v) => new Vector2(u * 100f, v * 196f), p => Vector3.up, (u, v) => Shade(Mathf.Lerp(-66f, 34f, u), Mathf.Lerp(-46f, 150f, v)));
            for (var part = 0; part < 4; part++)
            {
                float z0 = part * 11.25f, z1 = z0 + 11.25f;
                m.Grid("yh-ground", 60, 56, (u, v) => { float x = Mathf.Lerp(-9f, 3f, u), z = Mathf.Lerp(z0, z1, v); return new Vector3(x, Land(x, z), z); }, (u, v) => new Vector2(u * 12f, v * 11.25f + z0), p => Vector3.up,
                    (u, v) => Shade(Mathf.Lerp(-9f, 3f, u), Mathf.Lerp(z0, z1, v)));
            }
            // The banks again in their own browner paint, laid close over the ground where the sand is.
            var random = new System.Random(543);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            for (var k = 0; k < ArtLevel.Of(5200); k++)
            {
                float x = R(-8.6f, 0.4f), z = R(0.6f, 44f), high = Land(x, z);
                if (high < 0.10f) continue;
                var here_ = new Vector3(x, high + 0.012f, z);
                Vector3 east = (new Vector3(0.1f, Land(x + 0.1f, z) - high, 0f)).normalized, north = (new Vector3(0f, Land(x, z + 0.1f) - high, 0.1f)).normalized;
                var turn = R(0f, 6.28f);
                Vector3 along = (east * Mathf.Cos(turn) + north * Mathf.Sin(turn)).normalized, out_ = Vector3.Cross(north, east).normalized, side = Vector3.Cross(out_, along);
                float longer = R(0.09f, 0.24f), wide = longer * R(0.22f, 0.36f), tone = R(-0.22f, 0.2f);
                m.Grid("yh-sand", 2, 1, (u, v) => here_ + along * ((u - 0.5f) * longer) + side * ((v - 0.5f) * wide) + out_ * (u > 0.4f && u < 0.6f ? 0.012f : -0.004f), (u, v) => new Vector2(u * longer + x, v * wide + z), p => out_, (u, v) => new Vector4(tone, 0f, 0f, 0f));
            }
        }

        /// The short strokes of ochre and pale green that lie all over his ground, each a little ridge of paint.
        void Dabs(ArtMesh m)
        {
            m.Zone("soft dabs");
            var random = new System.Random(1888);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            for (var k = 0; k < ArtLevel.Of(15000); k++)
            {
                float far = Mathf.Pow(R(0f, 1f), 0.7f) * 46f, a = R(0f, 6.2832f), x = -3f + far * Mathf.Cos(a), z = 9f + far * Mathf.Sin(a);
                if (Indoors(x, z) || OnPavement(x, z) || !Open(x, z, false) || Garden(x, z) || Mathf.Abs(Land(x, z)) > 0.05f) continue;
                var grow = 1f + far * 0.035f;
                m.Sett(R(0f, 1f) < 0.55f ? "yh-dab" : "yh-dab-pale", new Vector3(x, -0.002f, z), new Vector2(R(0.09f, 0.21f), R(0.018f, 0.036f)) * grow, 0.009f * grow, R(-0.35f, 0.25f), 0f, R(-0.2f, 0.2f), true);
            }
        }

        void Pavement(ArtMesh m)
        {
            m.Zone("land");
            m.Grid("yh-pavement", 76, 10, (u, v) => { var x = Mathf.Lerp(-24f, -5f, u); return new Vector3(x, Deck, Mathf.Lerp(Curb(x), Front, v)); }, (u, v) => new Vector2(u * 19f, v * 6f), p => Vector3.up, (u, v) => new Vector4(0.10f * (Noise(u * 30f, v * 6f, 4) - 0.5f), 0f, 0f, 0f));
            m.Grid("yh-pavement", 8, 60, (u, v) => new Vector3(Mathf.Lerp(v < 0.24f ? East : -10.4f, -5f, u), Deck, Mathf.Lerp(Front, HotelFar, v)), (u, v) => new Vector2(u * 5.4f, v * 41f), p => Vector3.up, (u, v) => new Vector4(0.16f * (Noise(u * 6f, v * 40f, 4) - 0.5f), 0f, 0f, 0f));
            void Stones(Vector2 a, Vector2 b)
            {
                float far = (b - a).magnitude, turn = Mathf.Atan2(b.x - a.x, b.y - a.y) * Mathf.Rad2Deg;
                var n = Mathf.CeilToInt(far / 0.9f);
                for (var k = 0; k < n; k++)
                {
                    var p = Vector2.Lerp(a, b, (k + 0.5f) / n);
                    m.Tone = new Vector4((Hash(k, (int)(a.x * 9f), 3) - 0.5f) * 0.3f, 0f, 0f, 0f);
                    m.Board("yh-curb", new Vector3(p.x, 0.045f, p.y), new Vector3(0.2f, 0.13f, far / n - 0.015f), turn);
                }
                m.Tone = Vector4.zero;
            }
            Stones(new Vector2(-24f, 19.7f), new Vector2(-15.1f, 19.7f));
            Stones(new Vector2(-15.1f, 19.7f), new Vector2(-8f, 15.2f));
            Stones(new Vector2(-8f, 15.2f), new Vector2(-5f, 13.4f));
            Stones(new Vector2(-5f, 13.4f), new Vector2(-5f, HotelFar));
        }

        static List<PaintedHouses.Hole> None => new List<PaintedHouses.Hole>();

        /// The grocer's with its pink awning, and the narrow house with the ochre door between the two gables.
        void Twins(ArtMesh m)
        {
            var h = Houses(m);
            h.Block(Ochre, West, Link, Front, Back, High, PaintedHouses.Sides.South | PaintedHouses.Sides.West, 21, (side, w) => side != PaintedHouses.Sides.South ? PaintedHouses.Rows(w, High, 21, false, 0f) : new List<PaintedHouses.Hole>
            {
                new PaintedHouses.Hole { x = 1.0f, y = 4.1f, w = 1.1f, h = 1.6f }, new PaintedHouses.Hole { x = 3.8f, y = 4.1f, w = 1.1f, h = 1.6f },
                new PaintedHouses.Hole { x = 0.9f, y = 1.05f, w = 1.7f, h = 1.35f }, new PaintedHouses.Hole { x = 3.3f, y = Deck, w = 1.2f, h = 2.4f, door = true },
            });
            m.Zone("land");
            // His shutters there are gray-violet and shut.
            foreach (var x in new[] { West + 1.55f, West + 4.35f })
                for (var side = -1; side <= 1; side += 2) Leaf(m, "yh-gray", new Vector3(x + side * 0.28f, 4.9f, Front - 0.03f), 0.54f, 1.66f, 0f);
            m.Board("yh-linen", new Vector3(-19.7f, 3.72f, Front - 0.08f), new Vector3(4.6f, 0.52f, 0.1f));
            m.Board("yh-door", new Vector3(-22.15f, 0.62f, Front - 0.06f), new Vector3(0.7f, 1.05f, 0.1f));
            m.Board("yh-ochredoor", new Vector3(-20.8f, 0.58f, Front - 0.08f), new Vector3(1.9f, 0.96f, 0.14f));
            Gable(m, West, Link, "yh-ochre-line");
            h.Block(Ochre, Link, Mid, Front, Back, 6.2f, PaintedHouses.Sides.South | PaintedHouses.Sides.North, 22, (side, w) => side != PaintedHouses.Sides.South ? None : new List<PaintedHouses.Hole>
            {
                new PaintedHouses.Hole { x = 1.42f, y = Deck, w = 1.2f, h = 2.35f, door = true, through = true }, new PaintedHouses.Hole { x = 0.85f, y = 3.95f, w = 1.1f, h = 1.75f },
            }, null, 0f, PaintedHouses.Sides.East);
            m.Zone("land");
            foreach (var side in new[] { -1, 1 }) Leaf(m, "yh-gray", new Vector3(Link + 1.4f + side * 0.33f, 4.82f, Front - 0.04f), 0.46f, 1.8f, side * 10f);
            m.Board("yh-linen", new Vector3(Link + 2.02f, 2.62f, Front - 0.05f), new Vector3(0.8f, 0.2f, 0.06f));
            // The awning, pink, with a white scalloped edge.
            m.Zone("soft awning");
            Vector3 On(float u, float v) => new Vector3(Mathf.Lerp(-21.9f, -17.2f, u), Mathf.Lerp(3.38f, 2.42f, v) - 0.08f * Mathf.Sin(v * Mathf.PI), Mathf.Lerp(Front - 0.06f, Front - 1.55f, v));
            m.Grid("yh-awning", 26, 8, On, (u, v) => new Vector2(v * 1.8f, u * 4.7f), p => new Vector3(0f, 1f, -0.6f), (u, v) => new Vector4(0.06f * Mathf.Sin(u * 40f), 0.08f * v, 0f, 0f));
            m.Grid("yh-linen", 90, 2, (u, v) => On(u, 1f) + new Vector3(0f, -v * (0.10f + 0.09f * Mathf.Abs(Mathf.Sin(u * Mathf.PI * 15f))), -0.004f), (u, v) => new Vector2(u * 4.7f, v * 0.3f), p => Vector3.back, (u, v) => new Vector4(0f, 0.1f + 0.1f * v, 0f, 0f));
            m.Zone("land");
            foreach (var u in new[] { 0.02f, 0.98f }) m.Bar("yh-iron", On(u, 1f), new Vector3(On(u, 0f).x, 2.5f, Front), 0.03f);
            // What the grocer sets out: crates of apples, lemons and green things.
            for (var k = 0; k < 3; k++)
            {
                var at = new Vector3(-21.5f + k * 0.95f, 0.62f, Front - 0.42f);
                m.Board("yh-wood", at, new Vector3(0.8f, 0.22f, 0.5f));
                m.Board("yh-wood", at - Vector3.up * 0.33f, new Vector3(0.7f, 0.44f, 0.36f));
                for (var n = 0; n < 28; n++) m.Ball(new[] { "yh-red", "yh-lemon", "yh-leaf-dark" }[k], at + new Vector3((n % 7 - 3) * 0.105f, 0.13f + 0.03f * Hash(n, k, 2), (n / 7 - 1.5f) * 0.11f), Vector3.one * 0.054f, n, 0.1f, false, 6, 9, new Vector2(0.3f, 0.15f));
            }
        }

        /// A leaf of a shutter with its slats, middle and size given, turned about its own middle.
        static void Leaf(ArtMesh m, string look, Vector3 at, float wide, float tall, float yaw)
        {
            var turn = Quaternion.Euler(0f, yaw, 0f);
            m.Board(look, at, new Vector3(wide, tall, 0.035f), yaw);
            foreach (var out_ in new[] { -1f, 1f })
                for (var k = 0; k < 11; k++) m.Board(look, at + turn * new Vector3(0f, (k - 5) * tall / 11.8f, out_ * 0.024f), new Vector3(wide * 0.84f, tall / 26f, 0.022f), yaw);
        }

        /// The moldings of a gable: two that lean together, one across, and a post at each side.
        static void Gable(ArtMesh m, float x0, float x1, string look)
        {
            float mid = (x0 + x1) * 0.5f, ridge = High + (x1 - x0) * 0.19f;
            foreach (var x in new[] { x0, x1 })
            {
                var in_ = x == x0 ? 1f : -1f;
                m.Bar(look, new Vector3(x - in_ * 0.12f, High - 0.02f, Front - 0.10f), new Vector3(mid, ridge + 0.02f, Front - 0.10f), 0.2f);
                m.Bar(look, new Vector3(x + in_ * 0.62f, High + 0.05f, Front - 0.05f), new Vector3(mid, ridge - 0.17f, Front - 0.05f), 0.09f);
                m.Board(look, new Vector3(x + in_ * 0.17f, High * 0.5f, Front - 0.03f), new Vector3(0.34f, High, 0.1f));
            }
            m.Board(look, new Vector3(mid, 3.42f, Front - 0.05f), new Vector3(x1 - x0, 0.15f, 0.14f));
        }

        void House(ArtMesh m)
        {
            var h = Houses(m);
            h.Block(Yellow, Mid, East, Front, Back, High, PaintedHouses.Sides.South | PaintedHouses.Sides.East | PaintedHouses.Sides.North, 23, (side, w) =>
                side == PaintedHouses.Sides.South ? new List<PaintedHouses.Hole>
                {
                    new PaintedHouses.Hole { x = 1.15f, y = 0.95f, w = 1.2f, h = 2.05f, arch = true }, new PaintedHouses.Hole { x = 3.4f, y = Deck, w = 1.2f, h = 2.95f, arch = true, door = true, through = true },
                    new PaintedHouses.Hole { x = BedWest - Mid, y = Sill, w = BedEast - BedWest, h = Lintel - Sill, through = true }, new PaintedHouses.Hole { x = GuestWest - Mid, y = Sill, w = GuestEast - GuestWest, h = Lintel - Sill, through = true },
                }
                : side == PaintedHouses.Sides.East ? new List<PaintedHouses.Hole>
                {
                    new PaintedHouses.Hole { x = 1.5f, y = 1.15f, w = 0.95f, h = 1.55f, deep = 0.12f }, new PaintedHouses.Hole { x = 3.6f, y = 1.15f, w = 0.95f, h = 1.55f, deep = 0.12f }, new PaintedHouses.Hole { x = 7.0f, y = 1.15f, w = 0.95f, h = 1.55f, deep = 0.12f },
                    new PaintedHouses.Hole { x = 1.5f, y = 4.2f, w = 0.95f, h = 1.5f, deep = 0.12f }, new PaintedHouses.Hole { x = 3.9f, y = 4.2f, w = 0.95f, h = 1.5f, deep = 0.12f }, new PaintedHouses.Hole { x = 7.0f, y = 4.2f, w = 0.95f, h = 1.5f, deep = 0.12f },
                } : None, null, 0f, PaintedHouses.Sides.West);
            m.Zone("land");
            Gable(m, Mid, East, "yh-line");
            m.Board("yh-pale", new Vector3(East + 0.05f, 3.42f, (Front + Back) * 0.5f), new Vector3(0.14f, 0.15f, Back - Front));
            // Beside the open windows of the corner room, its green shutters, folded back against the wall.
            Leaf(m, "yh-shutter", new Vector3(GuestWest - 0.29f, (Sill + Lintel) * 0.5f, Front - 0.05f), 0.52f, Lintel - Sill + 0.06f, 0f);
            Leaf(m, "yh-shutter", new Vector3(GuestEast + 0.29f, (Sill + Lintel) * 0.5f, Front - 0.05f), 0.52f, Lintel - Sill + 0.06f, 0f);
            // The street door stands open, its green leaf against the studio wall.
            m.Tone = Vector4.zero;
            m.Own = 0.45f;
            m.Board("yh-green", new Vector3(-9.02f, 1.45f, Front + 0.98f), new Vector3(0.06f, 2.6f, 1.0f), 4f);
            for (var k = 0; k < 6; k++) m.Board("yh-day", new Vector3(-9.06f + (k % 2) * 0.03f, 1.45f + (k / 2) * 0.45f, Front + 0.76f + (k % 2) * 0.44f), new Vector3(0.07f, 0.36f, 0.34f), 4f);
            m.Own = 0f;
        }

        // The two windows upstairs, from the street: his, and the guest's.
        const float BedWest = -11.95f, BedEast = -10.85f, GuestWest = -9.75f, GuestEast = -8.75f, Sill = 4.35f, Lintel = 5.72f;

        // ---- the rooms ----

        /// The walls of a room that has four corners: the east end of the front first, then its west end, then around.
        static void Walls(PaintedHouses h, ArtMesh m, PaintedHouses.Trim t, float from, float to, Vector2[] corner, params List<PaintedHouses.Hole>[] holes)
        {
            m.Zone("land");
            // Not down through the ceiling of the room below.
            h.Sunk = 0.1f;
            for (var i = 0; i < 4; i++)
            {
                Vector2 a = corner[i], b = corner[(i + 1) % 4];
                var along = new Vector3(b.x - a.x, 0f, b.y - a.y);
                var wide = along.magnitude;
                along /= wide;
                h.Face(t, new Vector3(a.x, from, a.y), along, Vector3.Cross(Vector3.up, along), wide, to - from, Set(holes[i]), i + 3);
            }
        }

        /// Panes in a room's wall lie just behind its plaster, in front of the ones the street sees.
        static List<PaintedHouses.Hole> Set(List<PaintedHouses.Hole> holes)
        {
            if (holes == null) return None;
            for (var k = 0; k < holes.Count; k++) { var h = holes[k]; h.deep = h.through ? 0f : 0.07f; if (h.door) { h.y -= 0.02f; h.h += 0.02f; } holes[k] = h; }
            return holes;
        }

        static Vector2[] Four(float x0, float x1, float z0, float z1) => new[] { new Vector2(x1, z0), new Vector2(x0, z0), new Vector2(x0, z1), new Vector2(x1, z1) };

        static void Boards(ArtMesh m, string look, float x0, float x1, float z0, float z1, float y, float wide, float longest, int seed)
        {
            m.Zone("land");
            var tone = m.Tone;
            m.Quad("yh-joint", new Vector3(x0, y - 0.012f, z0), new Vector3(x0, y - 0.012f, z1), new Vector3(x1, y - 0.012f, z1), new Vector3(x1, y - 0.012f, z0), new Vector3(x0, y + 9f, z0));
            var n = 0;
            for (var x = x0; x < x1 - 0.02f; x += wide)
                for (var z = z0 - Hash(n, seed, 1) * longest; z < z1;)
                {
                    n++;
                    float next = z + longest * Mathf.Lerp(0.8f, 1.2f, Hash(n, seed, 2)), a = Mathf.Max(z, z0), b = Mathf.Min(next, z1), w = Mathf.Min(wide, x1 - x);
                    z = next;
                    if (b - a < 0.04f) continue;
                    m.Tone = tone + new Vector4((Hash(n, seed, 3) - 0.5f) * 0.36f, 0f, 0f, 0f);
                    m.Board(look, new Vector3(x + w * 0.5f, y - 0.03f, (a + b) * 0.5f), new Vector3(w - 0.012f, 0.06f, b - a - 0.012f));
                }
            m.Tone = tone;
        }

        static void Ceiling(ArtMesh m, string look, float x0, float x1, float z0, float z1, float y) =>
            m.Quad(look, new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1, y, z0), new Vector3((x0 + x1) * 0.5f, y - 9f, (z0 + z1) * 0.5f));

        /// What lies between a window's outer frame and its inner one: its two sides, sill and top.
        static void Reveal(ArtMesh m, string look, float x0, float x1, float y0, float y1, float z0, float z1)
        {
            var heart = new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f);
            Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
            foreach (var x in new[] { x0, x1 }) m.Quad(look, P(x, y0, z0), P(x, y1, z0), P(x, y1, z1), P(x, y0, z1), heart);
            foreach (var y in new[] { y0, y1 }) m.Quad(look, P(x0, y, z0), P(x0, y, z1), P(x1, y, z1), P(x1, y, z0), heart);
        }

        /// The studio with his work on every wall, the kitchen behind it, the hall and the stairs.
        void Rooms(ArtMesh m)
        {
            m.Own = 0.62f;
            var h = Houses(m);
            const float F = Front + 0.48f;
            Walls(h, m, White, Deck, Under, Four(Mid + 0.25f, East - 0.25f, F, 26.7f),
                new List<PaintedHouses.Hole>
                {
                    new PaintedHouses.Hole { x = East - 0.25f + 9.2f, y = 0f, w = 1.2f, h = 2.72f, door = true, through = true }, new PaintedHouses.Hole { x = East - 0.25f + 11.45f, y = 0.85f, w = 1.2f, h = 1.9f },
                },
                new List<PaintedHouses.Hole> { new PaintedHouses.Hole { x = 23f - F, y = 0f, w = 0.9f, h = 2.1f, door = true, through = true } },
                new List<PaintedHouses.Hole> { new PaintedHouses.Hole { x = -12.6f - Mid - 0.25f, y = 0f, w = 0.9f, h = 2.1f, door = true, through = true } },
                new List<PaintedHouses.Hole> { new PaintedHouses.Hole { x = 26.7f - 26.05f, y = 1.05f, w = 0.95f, h = 1.55f }, new PaintedHouses.Hole { x = 26.7f - 23.95f, y = 1.05f, w = 0.95f, h = 1.55f } });
            Reveal(m, "yh-white", -10.4f, -9.2f, Deck, 2.82f, Front + 0.24f, F - 0.24f);
            Boards(m, "yh-tile", Mid + 0.25f, East - 0.25f, F - 0.26f, 26.95f, Deck, 0.24f, 0.24f, 1);
            Ceiling(m, "yh-white", Mid, East, F - 0.3f, Back, Under);
            for (var z = 22.7f; z < 31f; z += 0.85f) m.Board("yh-wood", new Vector3((Mid + East) * 0.5f, Under - 0.08f, z), new Vector3(East - Mid - 0.5f, 0.16f, 0.13f));
            Walls(h, m, White, Deck, Under, Four(Mid + 0.25f, East - 0.25f, 26.94f, Back - 0.25f),
                new List<PaintedHouses.Hole> { new PaintedHouses.Hole { x = East - 0.25f + 11.7f, y = 0f, w = 0.9f, h = 2.1f, door = true, through = true } }, null, null,
                new List<PaintedHouses.Hole> { new PaintedHouses.Hole { x = Back - 0.25f - 29.45f, y = 1.05f, w = 0.95f, h = 1.55f } });
            Boards(m, "yh-tile", Mid + 0.25f, East - 0.25f, 26.94f, Back - 0.25f, Deck, 0.24f, 0.24f, 2);
            Shine(new Vector3(-11.5f, 2.0f, 23.2f), 0.55f, 4.6f);
            Shine(new Vector3(-9.0f, 2.0f, 29.2f), 0.5f, 4.2f);

            // The hall: from the ochre door along the wall and around to the foot of the stairs.
            Walls(h, m, Plain, Deck, Top, Four(Link + 0.2f, Mid - 0.2f + 0.02f, Front + 0.26f, Back - 0.25f),
                new List<PaintedHouses.Hole> { new PaintedHouses.Hole { x = Mid - 0.18f + 14.0f, y = 0f, w = 1.2f, h = 2.32f, door = true, through = true }, new PaintedHouses.Hole { x = Mid - 0.18f + 14.65f, y = 3.85f, w = 1.1f, h = 1.75f } }, null, null,
                new List<PaintedHouses.Hole> { new PaintedHouses.Hole { x = Back - 0.25f - 23.9f, y = 0f, w = 0.9f, h = 2.1f, door = true, through = true }, new PaintedHouses.Hole { x = Back - 0.25f - 25.0f, y = Upper - Deck, w = 0.85f, h = 2.05f, door = true, through = true } });
            Boards(m, "yh-tile", Link + 0.2f, Mid + 0.26f, Front + 0.05f, Back - 0.25f, Deck, 0.24f, 0.24f, 3);
            Ceiling(m, "yh-white", Link, Mid, Front, Back, Top);
            m.Zone("land");
            m.Board("yh-white", new Vector3((Link + Mid) * 0.5f, (Upper + Under) * 0.5f - 0.03f, (Front + 0.2f + StairTop) * 0.5f), new Vector3(Mid - Link - 0.3f, 0.17f, StairTop - Front - 0.2f));
            Boards(m, "yh-plank", Link + 0.2f, Mid - 0.18f, Front + 0.26f, StairTop, Upper, 0.16f, 2.2f, 4);
            const int Steps = 14;
            for (var k = 0; k < Steps; k++)
            {
                float z = Mathf.Lerp(StairFoot, StairTop, (k + 0.5f) / Steps), y = Mathf.Lerp(Deck, Upper, (k + 1f) / Steps), deep = (StairFoot - StairTop) / Steps;
                m.Tone = new Vector4((Hash(k, 5, 5) - 0.5f) * 0.2f, 0f, 0f, 0f);
                m.Board("yh-tile", new Vector3((StairWest + Mid - 0.18f) * 0.5f, y - 0.02f, z), new Vector3(Mid - 0.18f - StairWest, 0.04f, deep + 0.03f));
                m.Board("yh-white", new Vector3((StairWest + Mid - 0.18f) * 0.5f, (y - 0.04f + Deck) * 0.5f, z), new Vector3(Mid - 0.18f - StairWest, y - 0.04f - Deck, deep));
                m.Bar("yh-ochredoor", new Vector3(StairWest + 0.03f, y, z), new Vector3(StairWest + 0.03f, y + 0.9f, z), 0.03f);
            }
            m.Tone = Vector4.zero;
            m.Bar("yh-ochredoor", new Vector3(StairWest + 0.03f, Deck + 1.0f, StairFoot), new Vector3(StairWest + 0.03f, Upper + 0.98f, StairTop), 0.06f);
            m.Bar("yh-ochredoor", new Vector3(StairWest + 0.03f, Upper + 0.98f, StairTop), new Vector3(Link + 0.2f, Upper + 0.98f, StairTop), 0.06f);
            for (var k = 0; k < 8; k++) m.Bar("yh-ochredoor", new Vector3(Mathf.Lerp(StairWest, Link + 0.22f, k / 8f), Upper, StairTop), new Vector3(Mathf.Lerp(StairWest, Link + 0.22f, k / 8f), Upper + 0.98f, StairTop), 0.03f);
            Shine(new Vector3(-15.6f, 4.9f, 23.4f), 0.5f, 4.2f);
            Shine(new Vector3(-15.8f, 1.9f, 23.2f), 0.45f, 3.6f);
            Studio(m);
            Kitchen(m);
            m.Own = 0f;
        }

        /// A canvas on a wall with a plain lath around it: its middle, the way it faces, its size and how far its top leans out.
        static void Hang(ArtMesh m, string picture, string frame, Vector3 at, Vector3 out_, float w, float h, float lean = 0f)
        {
            var right = Vector3.Cross(out_, Vector3.up).normalized;
            var rise = (Vector3.up + out_ * lean).normalized;
            Vector3 Q(float x, float y, float o) => at + right * (x * w * 0.5f) + rise * (y * h * 0.5f) + out_ * o;
            if (picture != null) m.Picture(picture, Q(-1f, -1f, 0.03f), Q(-1f, 1f, 0.03f), Q(1f, 1f, 0.03f), Q(1f, -1f, 0.03f), at + out_ * 5f);
            foreach (var s in new[] { -1f, 1f })
            {
                m.Bar(frame, Q(s * 1.03f, -1.06f, 0.02f), Q(s * 1.03f, 1.06f, 0.02f), 0.05f);
                m.Bar(frame, Q(-1.03f, s * 1.03f, 0.02f), Q(1.03f, s * 1.03f, 0.02f), 0.05f);
            }
        }

        void Studio(ArtMesh m)
        {
            float west = Mid + 0.26f, east = East - 0.26f;
            Hang(m, "yh-orchard", "yh-linen", new Vector3(west, 1.62f, 25.35f), Vector3.right, 0.92f, 0.72f);
            Hang(m, "yh-farm", "yh-rush", new Vector3(-10.4f, 1.72f, 26.69f), Vector3.back, 0.74f, 0.56f);
            Hang(m, "yh-lemons", "yh-red", new Vector3(-9.3f, 1.62f, 26.69f), Vector3.back, 0.66f, 0.55f);
            Hang(m, "yh-peach", "yh-linen", new Vector3(-13.15f, 1.72f, 26.69f), Vector3.back, 0.53f, 0.72f);
            Hang(m, "picture-cafe-terrace", "yh-linen", new Vector3(east, 1.68f, 24.6f), Vector3.left, 0.58f, 0.72f);
            // The canvas he was at last, on its easel, facing the light.
            var foot = new Vector3(-11.7f, Deck, 25.3f);
            var toward = new Vector3(0.45f, 0f, -1f).normalized;
            var across = Vector3.Cross(toward, Vector3.up).normalized;
            var middle = foot + Vector3.up * 1.25f;
            foreach (var s in new[] { -1f, 1f }) m.Bar("yh-wood", foot + across * (s * 0.42f), middle + across * (s * 0.14f) + Vector3.up * 0.75f - toward * 0.1f, 0.045f);
            m.Bar("yh-wood", foot - toward * 0.65f, middle + Vector3.up * 0.7f - toward * 0.08f, 0.045f);
            m.Bar("yh-wood", middle - across * 0.5f - Vector3.up * 0.39f, middle + across * 0.5f - Vector3.up * 0.39f, 0.05f);
            Hang(m, "yh-bedroom", "yh-linen", middle, toward, 0.905f, 0.72f);
            m.Quad("yh-linen", middle - across * 0.45f - Vector3.up * 0.36f, middle - across * 0.45f + Vector3.up * 0.36f, middle + across * 0.45f + Vector3.up * 0.36f, middle + across * 0.45f - Vector3.up * 0.36f, middle - toward);
            // Canvases that dry with their faces to the wall.
            for (var k = 0; k < 5; k++) m.Board("yh-linen", new Vector3(east - 0.12f - k * 0.05f, 0.52f, 26.0f - 0.02f * k), new Vector3(0.025f, 0.8f, 0.95f - 0.06f * k), 3f * k);
            // The white wood table, with what he worked with.
            Table(m, StudioTable, 1.35f, 0.75f, 0.76f, "yh-pine", 0f);
            var top = StudioTable + Vector3.up * 0.765f;
            for (var k = 0; k < 13; k++)
            {
                var look = new[] { "yh-lemon", "yh-blue", "yh-green", "yh-red", "yh-linen" }[k % 5];
                var at = top + new Vector3(-0.5f + 0.055f * k, 0.014f, 0.14f * Mathf.Sin(k * 2.3f));
                m.Limb(look, at, at + new Vector3(0.05f, 0f, 0.10f), 0.013f, 0.011f, Vector3.zero, 7);
                m.Limb("yh-iron", at, at - new Vector3(0.010f, 0f, 0.02f), 0.007f, 0.006f, Vector3.zero, 6);
            }
            m.Turned("yh-jug", top + new Vector3(0.45f, 0f, 0.12f), new[] { W(0.06f, 0f), W(0.085f, 0.06f), W(0.06f, 0.15f), W(0.07f, 0.19f), W(0.055f, 0.185f) }, 16);
            for (var k = 0; k < 9; k++)
            {
                var way = new Vector3(Mathf.Cos(k * 0.7f) * 0.05f, 0.30f, Mathf.Sin(k * 0.7f) * 0.05f);
                var from = top + new Vector3(0.45f, 0.04f, 0.12f);
                m.Bar("yh-pine", from, from + way, 0.008f);
                m.Ball(k % 3 == 0 ? "yh-blue" : k % 3 == 1 ? "yh-lemon" : "yh-red", from + way * 1.07f, new Vector3(0.008f, 0.022f, 0.008f), 0, 0f, false, 4, 7);
            }
            Chair(m, new Vector3(-9.0f, Deck, 25.65f), 250f);
            Chair(m, new Vector3(-12.9f, Deck, 24.55f), 80f);
            ReadyCanvas(m);
        }

        static readonly Vector3 StudioTable = new Vector3(-9.35f, Deck, 23.9f), KitchenTable = new Vector3(-10.6f, Deck, 29.3f);

        /// Four straight legs and a top, each a board with its strokes along it.
        static void Table(ArtMesh m, Vector3 foot, float w, float d, float tall, string look, float yaw)
        {
            var turn = Quaternion.Euler(0f, yaw, 0f);
            m.Board(look, foot + Vector3.up * (tall - 0.02f), new Vector3(w, 0.04f, d), yaw);
            for (var k = 0; k < 4; k++)
            {
                float sx = k % 2 * 2 - 1, sz = k / 2 * 2 - 1;
                m.Board(look, foot + turn * new Vector3(sx * (w * 0.5f - 0.06f), (tall - 0.04f) * 0.5f, sz * (d * 0.5f - 0.06f)), new Vector3(0.065f, tall - 0.04f, 0.065f), yaw);
            }
            foreach (var s in new[] { -1f, 1f })
            {
                m.Board(look, foot + turn * new Vector3(0f, tall - 0.11f, s * (d * 0.5f - 0.06f)), new Vector3(w - 0.14f, 0.12f, 0.03f), yaw);
                m.Board(look, foot + turn * new Vector3(s * (w * 0.5f - 0.06f), tall - 0.11f, 0f), new Vector3(0.03f, 0.12f, d - 0.14f), yaw);
            }
        }

        void Kitchen(ArtMesh m)
        {
            Table(m, KitchenTable, 1.2f, 0.75f, 0.76f, "yh-pine", 8f);
            Chair(m, KitchenTable + new Vector3(0f, 0f, 0.75f), 180f);
            Chair(m, KitchenTable + new Vector3(-0.95f, 0f, 0f), 95f);
            // The range, with a coffee pot and its pipe.
            var at = new Vector3(-13.05f, Deck, 30.4f);
            m.Board("yh-iron", at + Vector3.up * 0.42f, new Vector3(0.75f, 0.72f, 0.95f));
            m.Board("yh-iron", at + Vector3.up * 0.80f, new Vector3(0.85f, 0.05f, 1.05f));
            m.Board("yh-red", at + new Vector3(0.385f, 0.34f, -0.18f), new Vector3(0.02f, 0.14f, 0.3f));
            m.Post("yh-iron", at + new Vector3(-0.15f, 0.8f, 0.3f), 0.07f, Under - Deck - 0.8f, 12);
            m.Turned("yh-bluepot", at + new Vector3(0.08f, 0.825f, -0.2f), new[] { W(0.10f, 0f), W(0.075f, 0.17f), W(0.08f, 0.18f), W(0.03f, 0.23f), W(0.012f, 0.25f), W(0.001f, 0.26f) }, 14);
            m.Limb("yh-bluepot", at + new Vector3(0.16f, 0.90f, -0.2f), at + new Vector3(0.24f, 1.02f, -0.2f), 0.022f, 0.011f, Vector3.down * 0.015f, 8);
            for (var row = 0; row < 2; row++)
            {
                m.Board("yh-pine", new Vector3(-10.4f, 1.45f + row * 0.42f, Back - 0.4f), new Vector3(2.4f, 0.035f, 0.26f));
                for (var k = 0; k < 9; k++) m.Turned(new[] { "yh-jug", "yh-bluepot", "yh-linen", "yh-green" }[(k + row * 2) % 4], new Vector3(-11.4f + k * 0.25f, 1.468f + row * 0.42f, Back - 0.4f), new[] { W(0.05f, 0f), W(0.075f, 0.05f + 0.02f * (k % 3)), W(0.045f, 0.14f + 0.02f * (k % 3)), W(0.055f, 0.17f + 0.02f * (k % 3)), W(0.04f, 0.165f) }, 12);
            }
            m.Turned("yh-linen", KitchenTable + new Vector3(0.1f, 0.765f, -0.05f), new[] { W(0.05f, 0f), W(0.13f, 0.02f), W(0.14f, 0.025f), W(0.05f, 0.008f), W(0.001f, 0.008f) }, 20);
        }

        /// The room of the other canvas, piece by piece where he painted it. No shadows: he left them out on purpose.
        void Bedroom(ArtMesh m)
        {
            m.Own = 0.86f;
            var h = Houses(m);
            float Wide(Vector2 a, Vector2 b) => (b - a).magnitude;
            var front = Wide(A, B);
            float On(float x) => (A.x - x) / (A.x - B.x) * front;
            Walls(h, m, Violet, Upper, Top, new[] { A, B, C, D },
                new List<PaintedHouses.Hole> { new PaintedHouses.Hole { x = On(BedEast), y = Sill - Upper, w = On(BedWest) - On(BedEast), h = Lintel - Sill, through = true } },
                new List<PaintedHouses.Hole> { new PaintedHouses.Hole { x = 24.15f - B.y, y = 0f, w = 0.85f, h = 2.05f, door = true, through = true } }, null,
                new List<PaintedHouses.Hole> { new PaintedHouses.Hole { x = D.y - 24.35f, y = 0f, w = 0.85f, h = 2.05f, door = true, through = true } });
            // His blue lines where the walls meet.
            foreach (var c in new[] { A, B, C, D }) m.Bar("yh-blueline", new Vector3(c.x, Upper, c.y), new Vector3(c.x, Top, c.y), 0.03f);
            for (var i = 0; i < 4; i++)
            {
                Vector2 a = new[] { A, B, C, D }[i], b = new[] { B, C, D, A }[i];
                m.Bar("yh-blueline", new Vector3(a.x, Top - 0.02f, a.y), new Vector3(b.x, Top - 0.02f, b.y), 0.03f);
            }
            Reveal(m, "yh-violet", BedWest, BedEast, Sill, Lintel, Front + 0.24f, 22.02f);
            foreach (var z in new[] { 24.15f, 25.0f }) m.Quad("yh-violet", new Vector3(-13.6f, Upper, z), new Vector3(-13.6f, Upper + 2.05f, z), new Vector3(-14.2f, Upper + 2.05f, z), new Vector3(-14.2f, Upper, z), new Vector3(-13.9f, Upper + 1f, 24.57f));
            m.Quad("yh-violet", new Vector3(-13.6f, Upper + 2.05f, 24.15f), new Vector3(-13.6f, Upper + 2.05f, 25f), new Vector3(-14.2f, Upper + 2.05f, 25f), new Vector3(-14.2f, Upper + 2.05f, 24.15f), new Vector3(-13.9f, Upper, 24.57f));
            Boards(m, "yh-redfloor", C.x - 0.2f, D.x + 0.25f, 21.78f, 27.0f, Upper, 0.27f, 0.62f, 7);
            Ceiling(m, "yh-white", C.x, D.x + 0.1f, 21.7f, 27.1f, Top - 0.01f);
            Bed(m, new Vector3(-13.02f, Upper, 23.08f), 1.17f, 1.95f, "yh-butter", "yh-scarlet", 1.36f);
            // The toilet table, orange, with the blue basin and jug, bottles and a brush.
            var at = new Vector3(-11.08f, Upper, 22.84f);
            Table(m, at, 0.78f, 0.56f, 0.86f, "yh-orange", 0f);
            m.Board("yh-rush", at + new Vector3(0f, 0.71f, 0.285f), new Vector3(0.36f, 0.12f, 0.02f));
            var top = at + Vector3.up * 0.86f;
            m.Turned("yh-basin", top + new Vector3(0.02f, 0f, -0.05f), new[] { W(0.06f, 0f), W(0.08f, 0.02f), W(0.165f, 0.085f), W(0.17f, 0.09f), W(0.15f, 0.08f), W(0.07f, 0.025f), W(0.001f, 0.022f) }, 22);
            m.Turned("yh-basin", top + new Vector3(0.02f, 0.03f, -0.05f), new[] { W(0.05f, 0f), W(0.075f, 0.07f), W(0.045f, 0.16f), W(0.06f, 0.20f), W(0.045f, 0.195f) }, 16);
            m.Limb("yh-basin", top + new Vector3(0.09f, 0.10f, -0.05f), top + new Vector3(0.07f, 0.20f, -0.05f), 0.011f, 0.011f, new Vector3(0.05f, 0f, 0f), 7);
            m.Turned("yh-glass", top + new Vector3(0.29f, 0f, 0.02f), new[] { W(0.045f, 0f), W(0.05f, 0.12f), W(0.02f, 0.17f), W(0.022f, 0.26f), W(0.001f, 0.262f) }, 12);
            for (var k = 0; k < 3; k++) m.Turned("yh-glass", top + new Vector3(-0.19f - 0.06f * k, 0f, -0.16f), new[] { W(0.018f, 0f), W(0.018f, 0.07f), W(0.008f, 0.09f), W(0.009f, 0.13f), W(0.001f, 0.131f) }, 9);
            m.Board("yh-orange", top + new Vector3(-0.22f, 0.02f, 0.10f), new Vector3(0.22f, 0.035f, 0.08f), 8f);
            m.Ball("yh-lemon", top + new Vector3(0.18f, 0.02f, 0.17f), new Vector3(0.05f, 0.02f, 0.032f), 0, 0f, false, 6, 10);
            // The mirror and the towel to the left of the window, the landscape to the right, the pegs over the bed.
            var out_ = new Vector3(-(A.y - B.y), 0f, A.x - B.x).normalized;
            Vector3 Wall(float x, float y, float o = 0f) => new Vector3(x, Upper + y, Mathf.Lerp(B.y, A.y, (x - B.x) / (A.x - B.x))) + out_ * o;
            m.Quad("yh-glass", Wall(-10.42f, 1.62f, 0.035f), Wall(-10.42f, 2.14f, 0.05f), Wall(-10.72f, 2.14f, 0.05f), Wall(-10.72f, 1.62f, 0.035f), Wall(-10.6f, 1.9f, 3f));
            Hang(m, null, "yh-iron", Wall(-10.57f, 1.88f, 0.02f), out_, 0.31f, 0.53f);
            foreach (var s in new[] { -1f, 1f }) m.Bar("yh-blueline", Wall(-10.57f, 2.44f, 0.01f), Wall(-10.57f + s * 0.13f, 2.16f, 0.02f), 0.007f);
            Hang(m, "yh-tree", "yh-butter", Wall(-12.68f, 2.02f, 0.02f), out_, 0.66f, 0.44f, 0.12f);
            foreach (var s in new[] { -1f, 1f }) m.Bar("yh-iron", Wall(-12.68f, 2.60f, 0.01f), Wall(-12.68f + s * 0.25f, 2.26f, 0.05f), 0.008f);
            m.Bar("yh-orange", Wall(-12.1f, 1.50f, 0.02f), Wall(-13.25f, 1.50f, 0.02f), 0.06f);
            for (var k = 0; k < 4; k++)
            {
                var peg = Wall(-12.28f - 0.28f * k, 1.50f, 0.05f);
                m.Ball("yh-orange", peg + out_ * 0.02f, Vector3.one * 0.028f, 0, 0f, false, 6, 9);
                if (k < 3) m.Loft(k == 2 ? "yh-coat" : "yh-smock", new[] { peg + new Vector3(0f, -0.02f, 0f), peg + new Vector3(0f, -0.2f, 0f), peg + new Vector3(0f, -0.55f - 0.12f * (k == 0 ? 1f : 0f), 0f), peg + new Vector3(0f, -0.72f - 0.2f * (k == 0 ? 1f : 0f), 0f) }, new[] { W(0.02f, 0.02f), W(0.09f, 0.045f), W(0.12f, 0.055f), W(0.11f, 0.05f) }, Vector3.down, 12, 3);
            }
            m.Loft("yh-linen", new[] { new Vector3(-10.40f, Upper + 2.28f, 22.98f), new Vector3(-10.39f, Upper + 1.9f, 22.98f), new Vector3(-10.38f, Upper + 1.3f, 23.0f), new Vector3(-10.38f, Upper + 0.92f, 23.0f) }, new[] { W(0.015f, 0.012f), W(0.035f, 0.07f), W(0.045f, 0.13f), W(0.04f, 0.15f) }, Vector3.down, 14, 4);
            for (var k = 0; k < 3; k++) m.Board("yh-red", new Vector3(-10.43f, Upper + 1.0f + 0.05f * k, 23.0f), new Vector3(0.012f, 0.012f, 0.26f));
            // The Poet and the Lover, and two prints under them, each hung so that it leans.
            var right = new Vector3(C.y - B.y, 0f, -(C.x - B.x)).normalized;
            Vector3 By(float z, float y, float o = 0f) => new Vector3(Mathf.Lerp(B.x, C.x, (z - B.y) / (C.y - B.y)), Upper + y, z) + right * o;
            Hang(m, "yh-boch", "yh-orange", By(22.45f, 2.16f, 0.05f), right, 0.33f, 0.46f, 0.26f);
            Hang(m, "yh-milliet", "yh-orange", By(23.2f, 2.20f, 0.05f), right, 0.36f, 0.46f, 0.28f);
            foreach (var z in new[] { 22.5f, 23.3f })
            {
                var w = z < 23f ? 0.24f : 0.46f;
                Hang(m, null, "yh-pine", By(z, 1.60f, 0.01f), right, w, 0.36f, 0.05f);
                Vector3 q = By(z, 1.60f, 0.02f), side = Vector3.Cross(right, Vector3.up).normalized;
                m.Quad("yh-print", q - side * w * 0.5f - Vector3.up * 0.18f, q - side * w * 0.5f + Vector3.up * 0.18f, q + side * w * 0.5f + Vector3.up * 0.18f, q + side * w * 0.5f - Vector3.up * 0.18f, q + right * 3f);
                for (var k = 0; k < 7; k++) m.Bar("yh-green", q + side * ((k - 3) * w * 0.10f) + right * 0.006f + Vector3.up * (0.05f - 0.05f * Hash(k, 3, 3)), q + side * ((k - 3) * w * 0.10f + 0.01f) + right * 0.006f - Vector3.up * 0.07f, 0.008f);
            }
            Straw(m, new Vector3(-11.92f, Upper, 22.72f), 88f);
            Straw(m, new Vector3(-10.68f, Upper, 24.95f), 268f);
            Shine(new Vector3(-11.6f, Upper + 1.9f, 23.6f), 0.35f, 4f);
            m.Own = 0f;
        }

        /// The bed of heavy boards: high ends that rise in the middle, a side board, two pillows, sheet and cover. The head is south.
        static void Bed(ArtMesh m, Vector3 at, float wide, float long_, string wood, string cover, float tall)
        {
            float half = wide * 0.5f, reach = long_ * 0.5f;
            foreach (var end in new[] { -1f, 1f })
            {
                var z = at.z + end * reach;
                foreach (var s in new[] { -1f, 1f })
                {
                    m.Board(wood, new Vector3(at.x + s * half, at.y + tall * 0.5f, z), new Vector3(0.12f, tall, 0.10f));
                    m.Board(wood, new Vector3(at.x + s * half, at.y + tall + 0.02f, z), new Vector3(0.14f, 0.05f, 0.12f));
                }
                for (var k = 0; k < 8; k++)
                {
                    m.Tone = new Vector4((Hash(k, 8, (int)end + 4) - 0.5f) * 0.18f, 0f, 0f, 0f);
                    m.Board(wood, new Vector3(at.x + (k - 3.5f) * (wide - 0.12f) / 8f, at.y + 0.72f, z), new Vector3((wide - 0.12f) / 8f - 0.012f, 0.86f, 0.045f));
                }
                m.Tone = Vector4.zero;
                m.Board(wood, new Vector3(at.x, at.y + 0.30f, z), new Vector3(wide, 0.16f, 0.07f));
                for (var k = 0; k < 10; k++)
                {
                    Vector3 Q(int q) => new Vector3(at.x + (q / 10f - 0.5f) * wide, at.y + tall - 0.16f + 0.13f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(q / 10f * Mathf.PI)), 1.6f), z);
                    m.Bar(wood, Q(k), Q(k + 1), 0.11f);
                }
            }
            foreach (var s in new[] { -1f, 1f }) m.Board(wood, new Vector3(at.x + s * half, at.y + 0.38f, at.z), new Vector3(0.05f, 0.26f, long_));
            // Sheet and mattress, then the cover, which humps up in the middle and hangs down over the side.
            m.Grid("yh-sheet", 10, 12, (u, v) => new Vector3(at.x + (u - 0.5f) * (wide - 0.06f), at.y + 0.62f + 0.05f * Mathf.Sin(u * Mathf.PI) + 0.015f * Mathf.Sin(v * 23f + u * 9f), at.z + (v - 0.5f) * (long_ - 0.1f)), (u, v) => new Vector2(v * 2f, u * 1.2f), p => Vector3.up);
            m.Grid(cover, 24, 16, (u, v) =>
            {
                float x = (u - 0.5f) * 1.26f, off = Mathf.Max(0f, Mathf.Abs(x) - 0.47f);
                return new Vector3(at.x + Mathf.Sign(x) * Mathf.Min(Mathf.Abs(x), 0.47f + 0.13f * Smooth(0f, 0.06f, off)) * wide / 1.0f, at.y + 0.66f + 0.13f * Mathf.Sin(u * Mathf.PI) * Mathf.Sin(Mathf.Clamp01(v * 1.05f) * Mathf.PI) + 0.012f * Mathf.Sin(v * 17f + u * 13f) - off * 2.2f, at.z + Mathf.Lerp(-0.22f, reach - 0.08f, v));
            }, (u, v) => new Vector2(v * 1.3f, u * 1.6f), p => Vector3.up + new Vector3((p.x - at.x) * 1.5f, 0f, 0f));
            foreach (var s in new[] { -0.26f, 0.26f })
                m.Ball("yh-pillow", new Vector3(at.x + s * wide, at.y + 0.79f, at.z - reach + 0.33f), new Vector3(0.27f * wide, 0.12f, 0.22f), 4, 0.12f, false, 9, 16, new Vector2(1.4f, 0.6f));
        }

        /// One of the twelve chairs he bought: straight yellow posts, rungs, a seat of rush. It faces along its own z.
        static void Straw(ArtMesh m, Vector3 at, float yaw)
        {
            var turn = Quaternion.Euler(0f, yaw, 0f);
            Vector3 L(float x, float y, float z) => at + turn * new Vector3(x, y, z);
            for (var s = -1; s <= 1; s += 2)
            {
                m.Limb("yh-butter", L(s * 0.19f, 0f, -0.18f), L(s * 0.185f, 0.98f, -0.25f), 0.027f, 0.025f, Vector3.zero, 8);
                m.Ball("yh-butter", L(s * 0.185f, 0.985f, -0.25f), Vector3.one * 0.028f, 0, 0f, false, 5, 8);
                m.Limb("yh-butter", L(s * 0.21f, 0f, 0.21f), L(s * 0.20f, 0.49f, 0.20f), 0.026f, 0.026f, Vector3.zero, 8);
                m.Ball("yh-butter", L(s * 0.20f, 0.49f, 0.20f), Vector3.one * 0.028f, 0, 0f, false, 5, 8);
                foreach (var y in new[] { 0.17f, 0.31f }) m.Bar("yh-butter", L(s * 0.20f, y, 0.2f), L(s * 0.19f, y, -0.19f), 0.024f);
            }
            foreach (var y in new[] { 0.14f, 0.27f }) { m.Bar("yh-butter", L(-0.2f, y, 0.205f), L(0.2f, y, 0.205f), 0.024f); m.Bar("yh-butter", L(-0.19f, y, -0.19f), L(0.19f, y, -0.19f), 0.022f); }
            foreach (var y in new[] { 0.62f, 0.76f, 0.91f }) m.Board("yh-butter", L(0f, y, -0.222f - (y - 0.6f) * 0.08f), new Vector3(0.36f, y > 0.9f ? 0.10f : 0.055f, 0.02f), yaw);
            // Rush, woven from the four sides to a cross.
            m.Grid("yh-rush", 6, 6, (u, v) => L((u - 0.5f) * 0.44f, 0.475f + 0.022f * Mathf.Sin(u * Mathf.PI) * Mathf.Sin(v * Mathf.PI) - 0.02f * (Mathf.Abs(u - 0.5f) > 0.45f || Mathf.Abs(v - 0.5f) > 0.45f ? 1f : 0f), (v - 0.5f) * 0.42f), (u, v) => new Vector2(u * 0.44f + at.x, v * 0.42f), p => Vector3.up);
            m.Board("yh-rush", L(0f, 0.448f, 0f), new Vector3(0.42f, 0.03f, 0.40f), yaw);
        }

        /// The corner room, made ready for a guest: the walnut bed with its blue cover, and sunflowers.
        void Guest(ArtMesh m)
        {
            m.Own = 0.74f;
            var h = Houses(m);
            float x0 = -10.0f, x1 = East - 0.25f, F = Front + 0.48f;
            Walls(h, m, Inside("yh-white", "yh-lilac"), Upper, Top, new[] { new Vector2(x1, F), new Vector2(x0 - 0.2f, F), new Vector2(x0 + 0.03f, 27f), new Vector2(x1, 27f) },
                new List<PaintedHouses.Hole> { new PaintedHouses.Hole { x = x1 - GuestEast, y = Sill - Upper, w = GuestEast - GuestWest, h = Lintel - Sill, through = true } },
                new List<PaintedHouses.Hole> { new PaintedHouses.Hole { x = 23.5f - F, y = 0f, w = 0.85f, h = 2.05f, door = true, through = true } }, null,
                new List<PaintedHouses.Hole> { new PaintedHouses.Hole { x = 27f - 26.35f, y = Sill - Upper - 0.15f, w = 0.95f, h = 1.5f } });
            Boards(m, "yh-tile", x0 - 0.3f, x1, F - 0.3f, 27f, Upper, 0.24f, 0.24f, 9);
            Ceiling(m, "yh-white", x0 - 0.3f, x1, F - 0.3f, 27.1f, Top - 0.01f);
            Bed(m, new Vector3(x1 - 0.52f, Upper, 25.9f), 0.86f, 1.9f, "yh-walnut", "yh-bluecover", 1.1f);
            // A chest of drawers and a jug, in the same walnut.
            var at = new Vector3(x1 - 0.26f, Upper, 22.95f);
            m.Board("yh-walnut", at + Vector3.up * 0.42f, new Vector3(0.44f, 0.84f, 0.8f));
            m.Board("yh-walnut", at + Vector3.up * 0.86f, new Vector3(0.5f, 0.04f, 0.88f));
            for (var k = 0; k < 3; k++)
            {
                m.Board("yh-walnut", at + new Vector3(-0.225f, 0.18f + 0.26f * k, 0f), new Vector3(0.02f, 0.22f, 0.72f));
                foreach (var s in new[] { -0.2f, 0.2f }) m.Ball("yh-lemon", at + new Vector3(-0.245f, 0.18f + 0.26f * k, s), Vector3.one * 0.016f, 0, 0f, false, 5, 8);
            }
            m.Turned("yh-jug", at + new Vector3(0f, 0.88f, 0.2f), new[] { W(0.07f, 0f), W(0.10f, 0.09f), W(0.06f, 0.2f), W(0.075f, 0.24f), W(0.055f, 0.235f) }, 16);
            Sunflowers(m, new Vector3(x1 - 0.02f, Upper + 1.72f, 24.2f), Vector3.left, 0.72f, 0.92f, 14, "yh-canvas-yellow", 1);
            Sunflowers(m, new Vector3(-9.1f, Upper + 1.75f, 26.98f), Vector3.back, 0.72f, 0.92f, 12, "yh-canvas-blue", 2);
            Shine(new Vector3(-9.2f, Upper + 1.9f, 23.4f), 0.4f, 3.8f);
            m.Own = 0f;
        }

        /// Sunflowers in a pot, laid on so thick that they stand off the canvas. Ours, after the ones he hung here.
        static void Sunflowers(ArtMesh m, Vector3 at, Vector3 out_, float w, float h, int many, string back, int seed)
        {
            Hang(m, null, "yh-orange", at, out_, w, h);
            var right = Vector3.Cross(out_, Vector3.up).normalized;
            Vector3 Q(float x, float y, float o) => at + right * (x * w) + Vector3.up * (y * h) + out_ * o;
            m.Quad(back, Q(-0.5f, -0.28f, 0.02f), Q(-0.5f, 0.5f, 0.02f), Q(0.5f, 0.5f, 0.02f), Q(0.5f, -0.28f, 0.02f), at + out_ * 5f);
            m.Quad("yh-butter", Q(-0.5f, -0.5f, 0.02f), Q(-0.5f, -0.28f, 0.02f), Q(0.5f, -0.28f, 0.02f), Q(0.5f, -0.5f, 0.02f), at + out_ * 5f);
            m.Bar("yh-blueline", Q(-0.5f, -0.28f, 0.022f), Q(0.5f, -0.28f, 0.022f), 0.008f);
            // The pot, half of it in relief.
            m.Grid("yh-butter", 12, 6, (u, v) => { var a = (u - 0.5f) * Mathf.PI; var r = 0.13f + 0.05f * Mathf.Sin(v * 2.4f); return Q(r * Mathf.Sin(a), -0.42f + v * 0.27f, 0.02f + 0.05f * Mathf.Cos(a)); }, (u, v) => new Vector2(v * 0.3f, u * 0.4f), p => out_);
            void Stroke(string look, Vector3 from, Vector3 way, float longer, float wide, float lift, float tone)
            {
                var side = Vector3.Cross(out_, way).normalized;
                m.Grid(look, 1, 2, (u, v) => from + way * (v * longer) + side * ((u - 0.5f) * wide * (v > 0.9f ? 0.2f : v > 0.4f ? 1.2f : 0.7f)) + out_ * (lift * Mathf.Sin(v * 2.6f)), (u, v) => new Vector2(v * longer + from.y, u * wide + from.x), p => out_, (u, v) => new Vector4(tone, 0f, 0f, 0f));
            }
            for (var k = 0; k < many; k++)
            {
                // A heap of heads over the pot, the outer ones hanging.
                float a = k * 2.39996f + seed, r = 0.36f * Mathf.Sqrt((k + 0.4f) / many);
                Vector3 heart = Q(r * Mathf.Cos(a) * 0.95f, 0.13f + r * Mathf.Sin(a) * 0.85f, 0.035f + 0.012f * (many - k) / many);
                Stroke("yh-leaf", Q(0f, -0.16f, 0.024f), (heart - Q(0f, -0.16f, 0.024f)).normalized, (heart - Q(0f, -0.16f, 0.024f)).magnitude, 0.012f, 0.01f, -0.1f);
                var big = Mathf.Lerp(0.05f, 0.078f, Hash(k, seed, 7));
                var full = Hash(k, seed, 8) < 0.35f;
                for (var n = 0; n < 26; n++)
                {
                    var b = n * 0.2417f * (full ? 1.9f : 1f) + Hash(n, k, seed) * 0.2f;
                    var way = right * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b) + out_ * (full ? 0.5f : 0.22f);
                    Stroke(Hash(n, k, 9) < 0.7f ? "yh-petal" : "yh-lemon", heart + (right * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b)) * big * (full ? 0.15f : 0.42f), way.normalized, big * Mathf.Lerp(0.6f, 1.05f, Hash(n, k, 10)), big * 0.22f, 0.010f, (Hash(n, k, 11) - 0.5f) * 0.4f);
                }
                if (!full) m.Ball("yh-seed", heart + out_ * 0.008f, new Vector3(Mathf.Abs(right.x) > 0.5f ? big * 0.5f : 0.012f, big * 0.5f, Mathf.Abs(right.x) > 0.5f ? 0.012f : big * 0.5f), k, 0.2f, false, 6, 12, new Vector2(0.4f, 0.2f));
            }
        }

        // ---- the street, the railway, the garden, the town ----

        /// Tables under the hotel's awning: x and z.
        static readonly Vector2[] Tables = { new Vector2(-8.7f, 45.6f), new Vector2(-8.9f, 49.4f), new Vector2(-8.8f, 53.2f) };

        void Street(ArtMesh m)
        {
            var h = Houses(m);
            h.Block(Cream, -23.4f, Hotel, HotelNear, HotelFar, 13.6f, PaintedHouses.Sides.South | PaintedHouses.Sides.East, 31, (side, w) =>
            {
                var holes = None;
                var south = side == PaintedHouses.Sides.South;
                for (var f = 1; f < 4; f++)
                    for (var i = 0; i < (south ? 4 : 6); i++)
                        holes.Add(new PaintedHouses.Hole { x = south ? 1.1f + i * 3.2f : 1.4f + i * 3.4f, y = 0.9f + f * 3.2f, w = 1.0f, h = f == 3 ? 1.25f : 1.8f, shutters = !south && (i + f) % 3 != 0, balcony = !south && f == 1 && i == 1 });
                if (!south) for (var i = 0; i < 6; i++) holes.Add(new PaintedHouses.Hole { x = 1.2f + i * 3.4f, y = i % 2 == 0 ? Deck : 0.8f, w = 1.3f, h = i % 2 == 0 ? 2.6f : 1.9f, door = i % 2 == 0 });
                return holes;
            });
            h.Block(Terra, -15f, Hotel - 0.1f, HotelNear - 1.4f, HotelNear, 3.7f, PaintedHouses.Sides.South | PaintedHouses.Sides.East | PaintedHouses.Sides.West, 32, (side, w) => side == PaintedHouses.Sides.South ? new List<PaintedHouses.Hole> { new PaintedHouses.Hole { x = 2.4f, y = Deck, w = 1.3f, h = 2.8f, arch = true, door = true } } : None);
            m.Zone("land");
            foreach (var y in new[] { 3.7f, 7.0f, 10.2f })
            {
                m.Board("yh-stone", new Vector3((-23.4f + Hotel) * 0.5f, y, HotelNear - 0.05f), new Vector3(Hotel + 23.4f, 0.16f, 0.14f));
                m.Board("yh-stone", new Vector3(Hotel + 0.05f, y, (HotelNear + HotelFar) * 0.5f), new Vector3(0.14f, 0.16f, HotelFar - HotelNear));
            }
            foreach (var at in new[] { new Vector3(-22.6f, 14.4f, 43.4f), new Vector3(-11.4f, 14.4f, 44.6f) }) m.Box("yh-cream", at, new Vector3(1.1f, 3.6f, 0.8f));
            // Its long pink awning over the café tables.
            m.Zone("soft awning");
            Vector3 On(float u, float v) => new Vector3(Mathf.Lerp(Hotel + 0.05f, Hotel + 2.7f, v), Mathf.Lerp(3.45f, 2.75f, v) - 0.07f * Mathf.Sin(v * Mathf.PI), Mathf.Lerp(43.2f, 57f, u));
            m.Grid("yh-awning", 40, 6, On, (u, v) => new Vector2(v * 2.8f, u * 13.8f), p => new Vector3(0.4f, 1f, 0f), (u, v) => new Vector4(0f, 0.08f * v, 0f, 0f));
            m.Grid("yh-linen", 160, 2, (u, v) => On(u, 1f) + new Vector3(0.004f, -v * (0.12f + 0.08f * Mathf.Abs(Mathf.Sin(u * Mathf.PI * 30f))), 0f), (u, v) => new Vector2(u * 13.8f, v * 0.3f), p => Vector3.right, (u, v) => new Vector4(0f, 0.1f, 0f, 0f));
            m.Zone("land");
            foreach (var t in Tables)
            {
                var foot = new Vector3(t.x, Deck, t.y);
                m.Turned("yh-marble", foot + Vector3.up * 0.70f, new[] { W(0.05f, -0.005f), W(0.36f, 0f), W(0.36f, 0.032f), W(0.001f, 0.033f) }, 22);
                m.Post("yh-iron", foot, 0.03f, 0.7f, 8);
                m.Turned("yh-iron", foot, new[] { W(0.24f, 0f), W(0.2f, 0.03f), W(0.03f, 0.05f) }, 14);
                for (var k = 0; k < 3; k++) Glass(m, foot + new Vector3(0.18f * Mathf.Cos(k * 2.2f), 0.733f, 0.18f * Mathf.Sin(k * 2.2f)), k);
            }
            foreach (var c in Seats) Chair(m, new Vector3(c.x, c.y, c.z), c.w);
            h.Block(Pale, -20f, -9.6f, HotelFar, 69.6f, 9.4f, PaintedHouses.Sides.East | PaintedHouses.Sides.South, 33);
            h.Block(Ochre, -18f, -9.8f, 69.6f, 75f, 6.6f, PaintedHouses.Sides.East | PaintedHouses.Sides.North, 34);
            // The gas lamp at the garden's corner, near enough to touch.
            var lamp = new Vector3(-8.9f, 0f, 5.2f);
            m.Turned("yh-lamp", lamp, new[] { W(0.26f, 0f), W(0.24f, 0.16f), W(0.17f, 0.22f), W(0.15f, 0.62f), W(0.19f, 0.68f), W(0.10f, 0.78f), W(0.085f, 1.05f), W(0.11f, 1.1f), W(0.055f, 1.18f), W(0.045f, 2.62f), W(0.08f, 2.66f), W(0.03f, 2.72f) }, 14);
            m.Turned("yh-day", lamp + Vector3.up * 2.76f, new[] { W(0.09f, 0f), W(0.17f, 0.36f), W(0.02f, 0.38f) }, 4);
            m.Turned("yh-lamp", lamp + Vector3.up * 3.13f, new[] { W(0.22f, 0f), W(0.08f, 0.14f), W(0.03f, 0.25f), W(0.001f, 0.3f) }, 4);
            // Shovels, a barrow and a stack of gas pipe by the trench.
            foreach (var z in new[] { 5.2f, 5.6f })
            {
                m.Bar("yh-wood", new Vector3(-5.9f, Land(-5.9f, z) - 0.05f, z), new Vector3(-5.5f, Land(-5.9f, z) + 1.0f, z + 0.12f), 0.035f);
                m.Bar("yh-wood", new Vector3(-5.6f, Land(-5.9f, z) + 1.0f, z + 0.10f), new Vector3(-5.4f, Land(-5.9f, z) + 1.0f, z + 0.14f), 0.03f);
            }
            for (var k = 0; k < 6; k++) m.Limb("yh-iron", new Vector3(1.3f + (k % 3) * 0.17f + (k / 3) * 0.08f, 0.08f + (k / 3) * 0.14f, 15.5f), new Vector3(1.3f + (k % 3) * 0.17f + (k / 3) * 0.08f, 0.08f + (k / 3) * 0.14f, 19.5f), 0.08f, 0.08f, Vector3.zero, 12);
        }

        /// Seats at those tables: x, height, z and the way each faces. The first four are taken, as on the canvas.
        static readonly Vector4[] Seats =
        {
            new Vector4(-8.7f, Deck, 44.95f, 0f), new Vector4(-8.05f, Deck, 45.8f, 262f), new Vector4(-9.3f, Deck, 45.9f, 115f), new Vector4(-8.9f, Deck, 50.05f, 180f), new Vector4(-8.25f, Deck, 49.2f, 285f), new Vector4(-8.8f, Deck, 53.85f, 180f), new Vector4(-9.4f, Deck, 53.0f, 75f),
        };

        const float Rails = 7.62f;

        /// Two bridges, one behind the other, and the bank between the town and the fields that the trains run on.
        void Rail(ArtMesh m)
        {
            var h = Houses(m);
            foreach (var z in new[] { Bridge, Second })
            {
                float back = z + BridgeBack - Bridge;
                m.Zone("land");
                var arch = new List<PaintedHouses.Hole> { new PaintedHouses.Hole { x = 9f, y = -0.05f, w = 7f, h = 5.9f, arch = true, through = true } };
                h.Face(Masonry, new Vector3(-8f, 0f, z), Vector3.right, Vector3.back, 26f, Rails, arch, 41);
                h.Face(Masonry, new Vector3(18f, 0f, back), Vector3.left, Vector3.forward, 26f, Rails, new List<PaintedHouses.Hole> { new PaintedHouses.Hole { x = 10f, y = -0.05f, w = 7f, h = 5.9f, arch = true, through = true } }, 42);
                m.Grid("yh-bridge", 24, 8, (u, v) =>
                {
                    // Up one side, around the vault and down the other.
                    float along = u * (2f * 2.35f + Mathf.PI * 3.5f), y = along < 2.35f ? along : along > 2.35f + Mathf.PI * 3.5f ? 2f * 2.35f + Mathf.PI * 3.5f - along : 2.35f + 3.5f * Mathf.Sin((along - 2.35f) / 3.5f);
                    var x = along < 2.35f ? 1f : along > 2.35f + Mathf.PI * 3.5f ? 8f : 4.5f - 3.5f * Mathf.Cos((along - 2.35f) / 3.5f);
                    return new Vector3(x, y, Mathf.Lerp(z + 0.2f, back - 0.2f, v));
                }, (u, v) => new Vector2(v * 8f, u * 16f), p => new Vector3(4.5f - p.x, 2f - p.y, 0f), (u, v) => new Vector4(-0.08f, 0f, 0f, 0f));
                foreach (var side in new[] { z - 0.1f, back + 0.1f })
                {
                    m.Board("yh-stone", new Vector3(5f, Rails - 0.02f, side), new Vector3(26.2f, 0.3f, 0.5f));
                    m.Board("yh-bridge", new Vector3(5f, Rails + 0.32f, side), new Vector3(26f, 0.45f, 0.25f));
                }
                foreach (var way in new[] { -1f, 1f })
                {
                    float x0 = way < 0f ? -8f : 18f, x1 = way < 0f ? -110f : 110f;
                    m.Zone("land");
                    float[] at = { z - 3.4f, z, back, back + 3.4f }, high = { 0f, Rails, Rails, 0f };
                    for (var k = 0; k < 3; k++)
                    {
                        var n = k;
                        m.Grid(k == 1 ? "yh-sand" : "yh-grass", 60, 5, (u, v) => new Vector3(Mathf.Lerp(x0, x1, u), Mathf.Lerp(high[n], high[n + 1], v) + (n == 1 || v < 0.1f || v > 0.9f ? 0f : 0.3f * Noise(u * 40f, v * 3f, 6)), Mathf.Lerp(at[n], at[n + 1], v)), (u, v) => new Vector2(v * 9f, u * 102f), p => n == 0 ? new Vector3(0f, 1f, -2f) : n == 1 ? Vector3.up : new Vector3(0f, 1f, 2f), (u, v) => new Vector4((Noise(u * 60f, v * 5f, 8) - 0.5f) * 0.5f, 0f, 0f, 0f));
                    }
                }
            }
            // Where the line leaves the picture it goes in under a shed at each end.
            foreach (var x in new[] { -112f, 98f }) h.Block(Masonry, x, x + 14f, 75f, 93f, 14.5f, PaintedHouses.Sides.South | PaintedHouses.Sides.East | PaintedHouses.Sides.West, 44 + (int)x);
            m.Zone("land");
            m.Quad("yh-sand", new Vector3(-8f, Rails, Bridge), new Vector3(-8f, Rails, BridgeBack), new Vector3(18f, Rails, BridgeBack), new Vector3(18f, Rails, Bridge), new Vector3(0f, 99f, 84f));
            foreach (var z in new[] { 83.3f, 84.7f }) m.Bar("yh-iron", new Vector3(-110f, Rails + 0.08f, z), new Vector3(110f, Rails + 0.08f, z), 0.09f);
        }

        static bool Garden(float x, float z) => x < -8.6f && x > -52f && z < 6.6f && z > -34f && !((x > -12.6f && z > 2.6f) && new Vector2(x + 12.6f, z - 2.6f).magnitude > 4f);

        static readonly Vector3[] Oleanders = new[] { new Vector3(-12.2f, 0f, -4.5f), new Vector3(-15.5f, 0f, 3.6f), new Vector3(-21f, 0f, 4.4f), new Vector3(-12.4f, 0f, -12f), new Vector3(-24f, 0f, -6f), new Vector3(-37f, 0f, 3.8f) };
        static readonly Vector3[] Benches = new[] { new Vector3(-13.6f, 0f, -8.2f), new Vector3(-20.4f, 0f, -0.4f) };

        // The garden's grass, uncut and in full sun.
        protected override Rect? Field => new Rect(-52f, -34f, 44f, 41f);
        protected override ArtGrass.Colors FieldColors => new ArtGrass.Colors { deep = "#3c5222", leaf = "#5c7f2c", light = "#a9c04e", dry = "#d2c25c", shine = "#f6f4c0" };

        protected override ArtGrass.Spot Grown(float x, float z)
        {
            var spot = new ArtGrass.Spot { height = 0.03f };
            // How far it is to the nearest edge of the lawn, near enough.
            var edge = 0f;
            if (Garden(x, z) && !Path(x, z))
            {
                edge = 1f;
                for (var k = 0; k < 8; k++)
                {
                    float a = k * 0.7854f, c = Mathf.Cos(a), s = Mathf.Sin(a);
                    if (!Garden(x + c * 0.2f, z + s * 0.2f) || Path(x + c * 0.2f, z + s * 0.2f)) edge -= 0.2f;
                    if (!Garden(x + c * 0.5f, z + s * 0.5f) || Path(x + c * 0.5f, z + s * 0.5f)) edge -= 0.08f;
                }
            }
            if (edge <= 0f) return spot;
            foreach (var o in Oleanders) edge = Mathf.Min(edge, Smooth(0.45f, 0.95f, new Vector2(x - o.x, z - o.z).magnitude));
            foreach (var t in Trees) edge = Mathf.Min(edge, Smooth(0.22f, 0.6f, new Vector2(x - t.x, z - t.y).magnitude));
            foreach (var b in Benches) if (Mathf.Abs(x - b.x) < 1.1f && Mathf.Abs(z - b.z - 0.15f) < 0.6f) edge = Mathf.Min(edge, 0.35f);
            spot.tall = Mathf.Lerp(0.16f, 0.36f, Noise(x * 0.25f, z * 0.25f, 63)) * edge;
            spot.lie = ArtGrass.Combed(x, z, Vector2.zero, 64) * 0.85f;
            return spot;
        }

        /// The public garden he looked out on: grass, oleanders, gravel walks, a bench, and a curb that rounds its corner.
        void Garden(ArtMesh m)
        {
            m.Zone("land");
            m.Grid("yh-lawn", 60, 56, (u, v) => { float x = Mathf.Lerp(-52f, -8.6f, u), z = Mathf.Lerp(-34f, 6.6f, v); return new Vector3(x, Garden(x, z) && !Path(x, z) ? 0.03f : -0.08f, z); }, (u, v) => new Vector2(u * 43f, v * 40f), p => Vector3.up, (u, v) => new Vector4((Noise(u * 20f, v * 20f, 2) - 0.5f) * 0.4f, 0f, 0f, 0f));
            for (var k = 0; k < 9; k++)
            {
                float a = k / 9f * Mathf.PI * 0.5f, b = (k + 1) / 9f * Mathf.PI * 0.5f;
                Vector3 P(float t) => new Vector3(-12.6f + 4.05f * Mathf.Cos(t), 0.04f, 2.6f + 4.05f * Mathf.Sin(t));
                m.Bar("yh-curb", P(a), P(b), 0.17f);
            }
            for (var k = 0; k < 40; k++)
            {
                m.Tone = new Vector4((Hash(k, 2, 2) - 0.5f) * 0.24f, 0f, 0f, 0f);
                m.Board("yh-curb", new Vector3(-8.55f, 0.04f, 2.1f - k * 0.9f), new Vector3(0.17f, 0.17f, 0.88f));
                m.Board("yh-curb", new Vector3(-13.1f - k * 0.97f, 0.04f, 6.65f), new Vector3(0.95f, 0.17f, 0.17f));
            }
            m.Tone = Vector4.zero;
            m.Zone("soft grass");
            var n = 0;
            // Oleanders: rose and white on dark leaves.
            foreach (var o in Oleanders)
            {
                n++;
                m.Ball("yh-leaf-dark", o + Vector3.up * 0.95f, new Vector3(0.95f, 1.0f, 0.95f), n, 0.4f, false, 8, 12, new Vector2(5f, 2f));
                for (var k = 0; k < ArtLevel.Of(420); k++)
                {
                    float u = Hash(k, n, 71) * 1.7f - 0.7f, a = Hash(k, n, 72) * 6.2832f, r = Mathf.Sqrt(Mathf.Max(0f, 1f - u * u));
                    var way = new Vector3(Mathf.Cos(a) * r, u, Mathf.Sin(a) * r);
                    var at = o + Vector3.up * 0.95f + way * Mathf.Lerp(0.85f, 1.12f, Hash(k, n, 73));
                    if (k % 7 == 0) m.Ball(n % 3 == 0 ? "yh-linen" : "yh-rose", at + way * 0.06f, Vector3.one * Mathf.Lerp(0.03f, 0.055f, Hash(k, n, 74)), k, 0.4f, false, 4, 7);
                    else Stroke(m, "yh-leaf", at, (way + Vector3.up * 0.5f).normalized, way, 0.2f, 0.035f, (Hash(k, n, 75) - 0.5f) * 0.5f);
                }
            }
            m.Zone("land");
            foreach (var b in Benches)
            {
                for (var k = 0; k < 4; k++) m.Board("yh-shutter", b + new Vector3(0f, 0.45f, (k - 1.5f) * 0.11f), new Vector3(1.8f, 0.035f, 0.09f));
                for (var k = 0; k < 3; k++) m.Board("yh-shutter", b + new Vector3(0f, 0.58f + k * 0.13f, -0.24f - k * 0.02f), new Vector3(1.8f, 0.09f, 0.03f));
                foreach (var s in new[] { -0.75f, 0.75f }) { m.Bar("yh-iron", b + new Vector3(s, 0f, 0.18f), b + new Vector3(s, 0.45f, 0.18f), 0.04f); m.Bar("yh-iron", b + new Vector3(s, 0f, -0.18f), b + new Vector3(s, 0.95f, -0.29f), 0.04f); }
            }
        }

        static bool Path(float x, float z) => Mathf.Abs(z + 6.3f + 1.6f * Mathf.Sin(x * 0.16f)) < 1.15f || Mathf.Abs(x + 18.4f + 1.4f * Mathf.Sin(z * 0.2f)) < 1.1f;

        /// One stroke of leaf that stands off whatever it grows on.
        static void Stroke(ArtMesh m, string look, Vector3 at, Vector3 way, Vector3 face, float longer, float wide, float tone)
        {
            var side = Vector3.Cross(way, face + Vector3.right * 0.01f).normalized;
            m.Grid(look, 1, 2, (p, q) => at + way * (q * longer) + side * ((p - 0.5f) * wide * (q > 0.9f ? 0.3f : q > 0.4f ? 1.4f : 0.7f)), (p, q) => new Vector2(q * longer + at.x, p * wide * 3f + at.z), p => face + Vector3.up * 0.2f, (p, q) => new Vector4(tone, 0.2f + 0.3f * q, 0f, 0f));
        }

        void Tree(ArtMesh m, Vector3 foot, float high, float wide, int seed, int leaves)
        {
            float Of(int k) => Hash(seed, k, 21);
            m.Zone("land");
            var fork = foot + Vector3.up * (high * 0.36f) + new Vector3(Of(1) - 0.5f, 0f, Of(2) - 0.5f) * 0.8f;
            m.Limb("yh-bark", foot - Vector3.up * 0.1f, fork, 0.045f * high * 0.55f, 0.03f * high * 0.55f, new Vector3(Of(1) - 0.5f, 0f, Of(2) - 0.5f) * 0.9f, 12);
            m.Zone("soft trees");
            var n = 0;
            for (var b = 0; b < 15; b++)
            {
                float a = (b * 0.618f + Of(b + 3) * 0.12f) * 6.2832f, k = b / 14f, out_ = wide * Mathf.Lerp(0.95f, 0.25f, k * k);
                var tip = fork + new Vector3(Mathf.Cos(a) * out_, Mathf.Lerp(0.10f, 0.52f, k) * high, Mathf.Sin(a) * out_);
                m.Limb("yh-bark", fork - Vector3.up * 0.2f, tip, 0.14f, 0.03f, new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.35f, 7);
                m.Perches.Add(tip);
                var big = wide * Mathf.Lerp(0.40f, 0.58f, Of(b + 25));
                for (var q = 0; q < ArtLevel.Of(leaves); q++)
                {
                    n++;
                    float u = Of(n + 100) * 2f - 1f, t = Of(n + 7000) * 6.2832f, r = Mathf.Sqrt(1f - u * u);
                    var way = new Vector3(Mathf.Cos(t) * r, u, Mathf.Sin(t) * r);
                    var leaf = tip + way * (big * Mathf.Sqrt(Of(n + 14000)));
                    // He laid them every way at once, ochre over green.
                    var hang = (way + Vector3.up * 0.4f + Vector3.Cross(way, Vector3.up) * (Of(n + 35000) * 2f - 1f)).normalized;
                    Stroke(m, Of(n + 42000) < 0.34f ? "yh-leaf-ochre" : Of(n + 42000) < 0.72f ? "yh-leaf" : "yh-leaf-dark", leaf, hang, way, Mathf.Lerp(0.26f, 0.5f, Of(n + 21000)) * (leaves < 200 ? 1.35f : 1f), leaves < 200 ? 0.13f : 0.085f, (Of(n + 28000) - 0.45f) * 0.5f);
                }
            }
        }

        /// The rest of the square: the pink restaurant behind its paling, the all-night café next to it, and houses around.
        void Town(ArtMesh m)
        {
            var h = Houses(m);
            h.Block(Pink, -48f, -30f, 34f, 44f, 8.8f, PaintedHouses.Sides.South | PaintedHouses.Sides.East, 51);
            h.Block(Terra, -62f, -48f, 34f, 44f, 8.2f, PaintedHouses.Sides.South, 52, (side, w) =>
            {
                var holes = PaintedHouses.Rows(w, 8.2f, 52, false, 0f, 3f);
                holes.Add(new PaintedHouses.Hole { x = 6.2f, y = Deck, w = 1.6f, h = 2.7f, door = true });
                foreach (var x in new[] { 1.6f, 9.4f }) holes.Add(new PaintedHouses.Hole { x = x, y = 0.8f, w = 2.8f, h = 1.9f });
                return holes;
            });
            m.Zone("land");
            m.Board("yh-linen", new Vector3(-55f, 3.35f, 33.85f), new Vector3(8f, 0.6f, 0.12f));
            // A paling on a low wall, from the grocer's yard to the edge of the square.
            Vector3 a = new Vector3(-22.7f, 0f, 27.4f), b = new Vector3(-46f, 0f, 29.4f);
            m.Bar("yh-curb", a + Vector3.up * 0.25f, b + Vector3.up * 0.25f, 0.5f);
            for (var k = 0; k <= 90; k++)
            {
                var p = Vector3.Lerp(a, b, k / 90f);
                m.Bar("yh-gray", p + Vector3.up * 0.4f, p + Vector3.up * (k % 10 == 0 ? 2.0f : 1.75f), k % 10 == 0 ? 0.09f : 0.035f);
            }
            foreach (var y in new[] { 0.7f, 1.6f }) m.Bar("yh-gray", a + Vector3.up * y, b + Vector3.up * y, 0.05f);
            for (var k = 0; k < 6; k++)
            {
                h.Block(new[] { Cream, Pink, Ochre }[k % 3], -72f, -62f, -44f + k * 13f, -31f + k * 13f, 7f + 3f * Hash(k, 1, 6), PaintedHouses.Sides.East, 60 + k);
                // The row stands open between two of them, where the road leaves the square.
                h.Block(new[] { Pale, Ochre, Cream }[k % 3], 23f, 32f, -44f + k * 20f, k == 1 ? -10f : -24f + k * 20f, 5.6f + 3f * Hash(k, 2, 6), PaintedHouses.Sides.West | (k == 1 ? PaintedHouses.Sides.North : k == 2 ? PaintedHouses.Sides.South : 0), 70 + k);
            }
            WayOut(m, new Vector3(33.6f, 0f, -7f), 90f, 471, "yh-ground", "yh-lawn", "yh-wheat", "yh-dab", "yh-leaf", "yh-leaf", "yh-leaf-dark", "yh-bark");
            // The wall of the old town and its gate with two round towers.
            h.Face(Masonry, new Vector3(-13f, 0f, -44f), Vector3.left, Vector3.forward, 60f, 7.5f, None, 80);
            h.Face(Masonry, new Vector3(34f, 0f, -44f), Vector3.left, Vector3.forward, 33f, 7.5f, None, 81);
            h.Face(Masonry, new Vector3(1f, 0f, -44.6f), Vector3.left, Vector3.forward, 14f, 9f, new List<PaintedHouses.Hole> { new PaintedHouses.Hole { x = 5f, y = 0f, w = 4f, h = 5.4f, arch = true, door = true } }, 82);
            m.Zone("land");
            foreach (var x in new[] { -11.5f, -0.5f })
            {
                m.Turned("yh-bridge", new Vector3(x, 0f, -44.5f), new[] { W(3.0f, -0.2f), W(2.7f, 1.2f), W(2.6f, 9.6f), W(2.9f, 9.7f), W(2.9f, 11.0f), W(2.4f, 11.0f), W(2.4f, 10.2f) }, 26);
                for (var k = 0; k < 11; k++) m.Box("yh-bridge", new Vector3(x + 2.65f * Mathf.Cos(k * 0.5712f), 11.35f, -44.5f + 2.65f * Mathf.Sin(k * 0.5712f)), new Vector3(0.75f, 0.75f, 0.5f), 90f - k * 32.73f);
            }
        }

        /// Between the two bridges, where his friend the postman lived, and the country past them.
        void Beyond(ArtMesh m)
        {
            var h = Houses(m);
            h.Block(Cream, -15f, -6f, 91.6f, 101f, 5.4f, PaintedHouses.Sides.East | PaintedHouses.Sides.South | PaintedHouses.Sides.North, 91, (side, w) => side == PaintedHouses.Sides.East ? new List<PaintedHouses.Hole>
            {
                new PaintedHouses.Hole { x = 4.6f, y = 0.02f, w = 1.1f, h = 2.3f, door = true }, new PaintedHouses.Hole { x = 1.4f, y = 1.0f, w = 1.1f, h = 1.4f, shutters = true }, new PaintedHouses.Hole { x = 7.0f, y = 1.0f, w = 1.1f, h = 1.4f, shutters = true }, new PaintedHouses.Hole { x = 4.6f, y = 3.4f, w = 1.0f, h = 1.2f, shutters = true },
            } : PaintedHouses.Rows(w, 5.4f, 92, false, 0f));
            h.Block(Pale, 14.6f, 24f, 92f, 108f, 5.8f, PaintedHouses.Sides.West, 93);
            m.Zone("soft plants");
            for (var k = 0; k < 17; k++)
            {
                // A row of sunflowers along the wall. They have turned to the light.
                var foot = new Vector3(-5.3f - 0.35f * Hash(k, 1, 90), 0f, k < 5 ? 92.2f + k * 0.62f : 99.2f + (k - 5) * 0.7f);
                float tall = Mathf.Lerp(1.5f, 2.4f, Hash(k, 2, 90));
                var head = foot + new Vector3(0.12f, tall, -0.1f);
                m.Limb("yh-leaf", foot, head, 0.022f, 0.014f, new Vector3(-0.06f, 0f, 0.05f), 7);
                for (var q = 0; q < 7; q++) Stroke(m, "yh-leaf", foot + Vector3.up * (tall * (0.25f + 0.09f * q)), new Vector3(Mathf.Cos(q * 2.4f), 0.15f, Mathf.Sin(q * 2.4f)).normalized, Vector3.up, 0.32f, 0.17f, (Hash(q, k, 91) - 0.5f) * 0.4f);
                Vector3 face = new Vector3(0.55f, 0.25f, -0.8f).normalized, side = Vector3.Cross(face, Vector3.up).normalized, rise = Vector3.Cross(side, face);
                for (var q = 0; q < 24; q++)
                {
                    float b = q * 0.2618f;
                    var way = side * Mathf.Cos(b) + rise * Mathf.Sin(b);
                    Stroke(m, q % 3 == 0 ? "yh-petal" : "yh-lemon", head + way * 0.075f + face * 0.02f, (way + face * 0.25f).normalized, face, 0.13f, 0.045f, (Hash(q, k, 92) - 0.5f) * 0.4f);
                }
                for (var q = 0; q < 26; q++)
                {
                    float b = q * 2.4f, r = 0.085f * Mathf.Sqrt(q / 26f);
                    m.Ball("yh-seed", head + (side * Mathf.Cos(b) + rise * Mathf.Sin(b)) * r + face * (0.035f - r * 0.15f), Vector3.one * 0.016f, 0, 0f, false, 4, 6);
                }
            }
            m.Zone("far country");
            for (var k = 0; k < 3; k++)
            {
                var n = k;
                m.Grid(k == 0 ? "yh-wheat" : k == 1 ? "yh-lawn" : "yh-hills", 60, 4, (u, v) => { float a = u * 6.2832f, r = 190f + n * 130f + v * 60f; return new Vector3(Mathf.Sin(a) * r, -1f + v * (n == 2 ? 46f : 5f + n * 7f) * (0.35f + Noise(u * 60f, n * 3f, 12)), 30f + Mathf.Cos(a) * r); }, (u, v) => new Vector2(u * 1200f, v * 60f), p => new Vector3(-p.x, 90f, 30f - p.z));
            }
        }

        protected override IEnumerable<string> Solid()
        {
            foreach (var p in inWay)
            {
                var go = new GameObject("post");
                go.transform.SetParent(land, false);
                go.transform.localPosition = new Vector3(p.x, 1f, p.y);
                var post = go.AddComponent<CapsuleCollider>();
                post.radius = Mathf.Min(0.26f, p.z * 0.6f);
                post.height = 2f;
            }
            yield return "posts";
        }

        protected override void Gone() => Vanish();
    }
}
