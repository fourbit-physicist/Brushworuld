using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Art
{
    /// Café Terrace at Night as a place to stand in: the lit terrace, the square around it, the dark street the picture
    /// looks down, and a lane that leads back around. Van Gogh called it a night without black, so the lamplight is yellow
    /// paint, the dark is blue and violet, and nothing here is gray.
    ///
    /// x is east, y up, z north; the picture looks south, down -z. Sizes come from the canvas: with eyes at the height of
    /// the diners' heads and a view 55 degrees wide, the walkers are a person tall and the door at the back is a door.
    public sealed partial class CafeTerrace : ArlesPlace
    {
        public const string SceneId = "cafe-terrace";

        // The café's front, the terrace's edge and ends, the street's two sides, and the square's four.
        const float Front = 2.9f, Edge = -0.5f, Near = -4.9f, Far = -16.5f, StreetEast = 0.8f, StreetWest = -4.8f;
        const float SquareWest = -24.5f, SquareNorth = 10f, SquareSouth = -23f, LaneEast = -20.5f, Alley = -58f, AlleyFar = -62f, End = -76f;
        const float GapWest = -15f, GapEast = -9f, GapEnd = SquareNorth + 9f;
        const float Deck = 0.10f, DoorAt = -9.2f, RoomBack = 9.4f, RoomNear = -4.4f, RoomFar = -12.6f;

        static readonly PaintedHouses.Trim Town = new PaintedHouses.Trim
        {
            wall = "ca-wall", frame = "ca-frame", shutter = "ca-shutter", door = "ca-door", pane = "ca-pane", window = "ca-window", stone = "ca-stone", roof = "ca-roof", iron = "ca-iron",
        };
        static readonly PaintedHouses.Trim Dark = Town.Walled("ca-dark"), Violet = Town.Walled("ca-violet"), Pale = Town.Walled("ca-pale");

        Vector3 lantern;
        static readonly Vector3 light = new Vector3(0.42f, 0.80f, 0.43f).normalized;

        protected override string Paint => "ca-";
        protected override string SkyLook => "ca-sky";
        protected override string FloorLook => "ca-cobble";
        protected override string ShadeLook => "ca-shade";
        protected override Vector3 Light => light;
        protected override ArtShade.Piece[] Shaded => new[]
        {
            new ArtShade.Piece { middle = new Vector3(-3f, 3f, -8f), reach = 22f, deep = 90f },
            new ArtShade.Piece { middle = new Vector3(-8f, 6f, -32f), reach = 56f, deep = 160f },
            new ArtShade.Piece { middle = new Vector3(-8f, 6f, -32f), reach = 56f, deep = 60f },
        };

        public override void Ambient(out Color sky, out Color equator, out Color ground)
        {
            sky = new Color(0.14f, 0.24f, 0.46f);
            equator = new Color(0.16f, 0.20f, 0.32f);
            ground = new Color(0.10f, 0.10f, 0.14f);
        }

        protected override void Lay(ArtScene s)
        {
            lantern = s.At("lantern");
            painter = s.Start().Position + Vector3.up * eye;
            Sow();
        }

        /// His eye, which the sky is laid out from, and the stars that hang in the air between the roofs and the dome.
        Vector3 painter;
        ArtHeavens.Star[] heavens = new ArtHeavens.Star[0];
        readonly List<Vector3> faint = new List<Vector3>();

        // ---- the sky ----

        // Read off the canvas as degrees to the right of the street's end and degrees above eye level, then how wide.
        static readonly float[] Stars =
        {
            -9.9f, 34.0f, 1.25f, 10.0f, 33.0f, 1.35f, 2.8f, 34.0f, 0.55f, -2.5f, 31.0f, 0.75f, -6.2f, 32.7f, 0.5f, -9.1f, 32.6f, 0.5f, 7.9f, 28.8f, 0.8f,
            1.0f, 28.0f, 0.55f, 4.8f, 24.3f, 1.2f, 9.5f, 25.6f, 0.5f, -0.4f, 21.2f, 0.75f, 7.9f, 22.0f, 0.55f, 2.4f, 19.5f, 0.6f, 2.8f, 16.1f, 0.5f,
            14.3f, 30.0f, 0.5f, 7.4f, 32.0f, 0.3f, 5.8f, 31.0f, 0.3f, 1.5f, 30.0f, 0.28f, 2.9f, 29.4f, 0.28f, 0f, 34.3f, 0.28f, 5.2f, 27.0f, 0.25f, -3.8f, 34.2f, 0.25f,
        };
        static readonly string[] Blues = { "#0b1a44", "#10306c", "#0f4690", "#1c5aa6", "#3f7cb8", "#86aecb" };

        /// So many degrees right of the street's end, so many up, as a direction.
        static Vector3 Toward(float right, float up)
        {
            float a = right * Mathf.Deg2Rad, b = up * Mathf.Deg2Rad;
            return new Vector3(-Mathf.Sin(a) * Mathf.Cos(b), Mathf.Sin(b), -Mathf.Cos(a) * Mathf.Cos(b));
        }

        protected override void Sky()
        {
            Shader.SetGlobalTexture("_ArtStrokes", Resources.Load<Texture2D>(ArtMaterials.Strokes));
            // Only the smallest stay on the dome, too far off for anyone to tell how far.
            var stars = new Vector4[64];
            for (var i = 0; i < faint.Count && i < stars.Length; i++)
            {
                var d = Toward(faint[i].x, faint[i].y);
                stars[i] = new Vector4(d.x, d.y, d.z, faint[i].z * Mathf.Deg2Rad);
            }
            Shader.SetGlobalVectorArray("_CafeStar", stars);
            Shader.SetGlobalVectorArray("_CafeBlue", Pigments(Blues));
            Shader.SetGlobalVector("_ArtMoonDir", root.TransformDirection(light));
            Shader.SetGlobalVector("_ArtMoonColor", new Color(0.72f, 0.84f, 1.00f).linear);
            Shader.SetGlobalVector("_ArtAir", new Color(0.24f, 0.32f, 0.50f).linear);
            var mist = ArtMaterials.Hex("#142a5c").linear;
            Shader.SetGlobalVector("_ArtMist", new Vector4(mist.r, mist.g, mist.b, 0.0022f));
            ArtBreeze.Blow(root, 0.6f, -0.8f, 0.25f);
        }

        /// Which stars there are, and how deep in the sky each hangs.
        void Sow()
        {
            faint.Clear();
            var near = new List<ArtHeavens.Star>();
            var ways = new List<Vector3>();
            void Put(float right, float up, float wide)
            {
                var way = Toward(right, up);
                ways.Add(way);
                if (wide < 0.45f)
                {
                    faint.Add(new Vector3(right, up, wide));
                    return;
                }
                // The larger, the nearer, as eyes expect; but always clear of the roofs, and never in the tower.
                var far = Mathf.Lerp(105f, 34f, Mathf.InverseLerp(0.45f, 1.35f, wide)) * Mathf.Lerp(0.8f, 1.25f, Hash(ways.Count, 4, 88));
                near.Add(new ArtHeavens.Star { way = way, wide = wide * Mathf.Deg2Rad, far = Clear(way, far) });
            }
            for (var i = 0; i < Stars.Length; i += 3) Put(Stars[i], Stars[i + 1], Stars[i + 2]);
            // Over the rest of the sky they are ours, as thinly sown as his.
            for (var k = 0; ways.Count < 120 && k < 900; k++)
            {
                float right = Hash(k, 1, 88) * 360f - 180f, up = Mathf.Asin(Mathf.Lerp(0.22f, 0.985f, Hash(k, 2, 88))) * Mathf.Rad2Deg;
                if (Mathf.Abs(right) < 21f && up < 40f) continue;
                var close = false;
                var d = Toward(right, up);
                foreach (var other in ways) close |= Vector3.Dot(other, d) > 0.994f;
                if (!close) Put(right, up, Mathf.Lerp(0.3f, 1.35f, Mathf.Pow(Hash(k, 3, 88), 1.9f)));
            }
            heavens = near.ToArray();
        }

        const float Roofs = 20f;

        /// So far off, or as much farther as it takes to be over every roof and past the tower.
        float Clear(Vector3 way, float far)
        {
            far = Mathf.Max(far, (Roofs - painter.y) / Mathf.Max(way.y, 0.02f));
            var at = painter + way * far;
            var tower = new Vector2(at.x + 4.6f, at.z - End + 4f);
            return at.y < 34f && tower.magnitude < 9f ? far * 1.35f : far;
        }

        static readonly string[] Air = { "ca-air-deep", "ca-air-dark", "ca-air-mid", "ca-air-light", "ca-air-pale" };

        /// The blue itself, in drifts: folds of strokes that hang low over the square in one place and open far back in the next.
        void Heavens(ArtMesh m)
        {
            m.Zone("far heavens");
            float Fold(Vector3 way, int seed) => Noise(way.x * 2.6f + way.y * 1.3f + 7f, way.z * 2.6f - way.y * 0.9f + 7f, seed);
            for (var layer = 0; layer < 3; layer++)
            {
                var n = layer;
                ArtHeavens.Strokes(m, painter, 7600, 880 + n, Air, heavens,
                    way =>
                    {
                        var fold = Fold(way, 21 + n);
                        if (fold < 0.47f) return 0f;
                        var far = Clear(way, Mathf.Lerp(new[] { 62f, 100f, 150f }[n], new[] { 24f, 58f, 105f }[n], Mathf.InverseLerp(0.47f, 0.85f, fold)));
                        return far > 230f ? 0f : far;
                    },
                    way =>
                    {
                        // As light as the dome is there, the nearer folds a little lighter at their crests.
                        float rise = Mathf.Asin(way.y), side = Mathf.Abs(Mathf.Atan2(way.x, -way.z)), high = (rise - 0.42f) / 0.40f;
                        return 0.40f + 0.18f * Mathf.Exp(-high * high) - 0.20f * Smooth(0.7f, 1.5f, rise) - 0.12f * Smooth(0.8f, 2.6f, side) + 1.15f * (Fold(way, 21 + n) - 0.62f) - 0.05f * n;
                    },
                    way => Vector3.up + 0.55f * new Vector3(Mathf.Sin(way.z * 4f + n), 0f, Mathf.Cos(way.x * 4f + n)), 0.040f, 0.0105f);
            }
        }

        // ---- where one can be ----

        static bool In(float x, float z, float x0, float x1, float z0, float z1) => x > x0 && x < x1 && z > z0 && z < z1;
        static bool OnTerrace(float x, float z) => In(x, z, Edge, Front, Far, Near);
        static bool InDoor(float x, float z) => In(x, z, Front - 0.05f, Front + 0.45f, DoorAt - 0.6f, DoorAt + 0.6f);
        static bool InRoom(float x, float z) => In(x, z, Front + 0.3f, RoomBack, RoomFar, RoomNear);

        public override float Ground(float x, float z)
        {
            if (OnTerrace(x, z) || InDoor(x, z) || InRoom(x, z)) return Deck;
            return 0f;
        }

        protected override bool Walkable(float x, float z)
        {
            const float B = 0.35f;
            var ok = In(x, z, SquareWest + B, 1.6f - B, SquareSouth + B, SquareNorth - B)                     // the square
                || In(x, z, -0.6f, Front - 0.3f, Far + B, Near + 0.8f)                                         // the terrace
                || In(x, z, StreetWest + B, StreetEast - B, Alley - 1f, Far + 1f)                             // the street
                || In(x, z, SquareWest + B, StreetEast - B, AlleyFar + B, Alley - B)                          // the alley behind
                || In(x, z, SquareWest + B, LaneEast - B, AlleyFar + B, SquareSouth + 1f)                     // the lane back
                || In(x, z, -12f + B, 6f - B, End + 1.6f, AlleyFar + 1f)                                      // the church's square
                || In(x, z, Front - 0.35f, Front + 0.7f, DoorAt - 0.36f, DoorAt + 0.36f)                      // through the door
                || In(x, z, Front + 0.55f, 7.6f, RoomFar + 0.3f, RoomNear - 0.3f);                            // the café
            if (!ok) return false;
            foreach (var p in inWay)
                if ((x - p.x) * (x - p.x) + (z - p.y) * (z - p.y) < p.z * p.z) return false;
            return true;
        }

        /// For a test: whether someone can stand there.
        public bool Open(float x, float z) => Walkable(x, z);

        /// Things to walk around: x, z and how near one may come to the middle.
        static readonly List<Vector3> inWay = new List<Vector3>();

        protected override int Underfoot(float x, float z) => OnTerrace(x, z) || InRoom(x, z) || InDoor(x, z) ? 1 : 0;

        // ---- the place ----

        protected override System.Action<ArtMesh>[] Parts(ArtScene s)
        {
            inWay.Clear();
            foreach (var t in Tables) inWay.Add(new Vector3(t.x, t.y, 0.44f));
            foreach (var c in Chairs()) inWay.Add(new Vector3(c.x, c.z, 0.27f));
            foreach (var t in Trees) inWay.Add(new Vector3(t.x, t.y, 0.55f));
            // Near enough to the fountain to put a hand in, and to the horse to lay one on it.
            inWay.Add(new Vector3(-3f, -68f, 1.8f));
            inWay.Add(new Vector3(-2.3f, -28.7f, 1.2f));
            inWay.Add(new Vector3(-2.3f, -27.0f, 0.78f));
            inWay.Add(new Vector3(-2.3f, -26.2f, 0.74f));
            inWay.Add(new Vector3(-2.3f, -25.5f, 0.5f));
            var easel = s.At("painting");
            inWay.Add(new Vector3(easel.x, easel.z, 0.6f));
            return new System.Action<ArtMesh>[]
            {
                Paving, Cafe, Room, Terrace, Awning, East, West, Beyond, North, Plane, Church, Heavens, m => Easel(m, s, "ca-door", "picture-cafe-terrace", 0.653f, 0.807f),
            };
        }

        void Shine(Vector3 at, float strong = 0.8f, float reach = 7f)
        {
            lock (lamps) lamps.Add(new Lamp { at = at, color = new Color(1f, 0.74f, 0.28f) * strong, reach = reach });
        }

        PaintedHouses Houses(ArtMesh m) => new PaintedHouses(m, at => Shine(at, 0.55f, 6f));

        void Paving(ArtMesh m)
        {
            m.Zone("land");
            // One dark bed under everything, then the stones one by one where someone can see them.
            m.Tone = new Vector4(-0.30f, 0f, 0f, 0f);
            m.Grid("ca-joint", 60, 90, (u, v) => new Vector3(Mathf.Lerp(-26f, 8f, u), -0.012f, Mathf.Lerp(-78f, 12f, v)), (u, v) => new Vector2(u * 34f, v * 90f), p => Vector3.up);
            var random = new System.Random(1888);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            for (var z = -76f; z < 10.5f;)
            {
                var near = z > -26f;
                var close = z > -15f;
                var deep = close ? 0.115f : near ? 0.17f : 0.30f;
                var along = 0;
                for (var x = -24.8f + R(0f, 0.2f); x < 6f; along++)
                {
                    var wide = deep * R(1.05f, 1.75f);
                    float mx = x + wide * 0.5f, mz = z + deep * 0.5f + 0.05f * Mathf.Sin(mx * 1.3f + z * 0.4f);
                    x += wide;
                    bool street = In(mx, mz, StreetWest - 0.1f, StreetEast + 0.1f, Alley - 1f, SquareSouth + 1f), lane = In(mx, mz, SquareWest - 0.1f, LaneEast + 0.1f, AlleyFar, SquareSouth + 1f);
                    bool square = In(mx, mz, SquareWest - 0.1f, 1.7f, SquareSouth, SquareNorth + 0.2f) || In(mx, mz, 1.6f, Front, Near, -3.9f), back = In(mx, mz, SquareWest, StreetEast, AlleyFar, Alley) || In(mx, mz, -12f, 6f, End, AlleyFar + 0.2f);
                    if (!(street || lane || square || back) || OnTerrace(mx, mz)) continue;
                    // Pinkish violet near the lamp, as he said, and blue where its light gives out.
                    var off = new Vector2(mx - 1.4f, mz + 8.5f).magnitude;
                    var warm = Mathf.Clamp01(0.95f - off / 15f);
                    var look = R(0f, 1f) < warm ? (R(0f, 1f) < 0.24f ? "ca-rose" : "ca-lit") : "ca-cobble";
                    m.Sett(look, new Vector3(mx, 0f, mz), new Vector2(wide * 0.52f, deep * 0.52f), R(0.010f, 0.020f), R(-0.05f, 0.05f), R(-0.2f, 0.2f), R(-0.18f, 0.18f) - 0.04f, !close || off > 11f);
                }
                z += deep;
            }
            m.Tone = Vector4.zero;
            // The pale lines he drew across the square: long curbs worn into the stones.
            void Curb(Vector2 a, Vector2 b)
            {
                var far = (b - a).magnitude;
                var turn = Mathf.Atan2(b.x - a.x, b.y - a.y) * Mathf.Rad2Deg;
                for (var d = 0f; d < far;)
                {
                    var long_ = R(0.30f, 0.55f);
                    var p = Vector2.Lerp(a, b, (d + long_ * 0.5f) / far);
                    m.Tone = new Vector4(R(-0.14f, 0.10f), 0f, 0f, 0f);
                    m.Board("ca-stone", new Vector3(p.x + R(-0.012f, 0.012f), 0.004f, p.y), new Vector3(0.15f, 0.045f, long_ - 0.02f), turn + R(-2f, 2f));
                    d += long_;
                }
                m.Tone = Vector4.zero;
            }
            Curb(new Vector2(1.15f, -0.4f), new Vector2(0.55f, Near));
            Curb(new Vector2(0.1f, -0.4f), new Vector2(0.02f, Near));
            Curb(new Vector2(-2.0f, -2.4f), new Vector2(-1.2f, Near));
            Curb(new Vector2(-1.2f, Near), new Vector2(-0.9f, Far));
        }

        /// The café and the house whose blue doorway stands at the picture's left edge.
        void Cafe(ArtMesh m)
        {
            var h = Houses(m);
            var front = new List<PaintedHouses.Hole>
            {
                // From the terrace's near end: a window, the open door, another, and a shut one.
                new PaintedHouses.Hole { x = 1.5f, y = 0.55f, w = 1.7f, h = 2.3f, lit = true },
                new PaintedHouses.Hole { x = -3.9f - DoorAt - 0.6f, y = Deck, w = 1.2f, h = 2.5f, door = true, through = true },
                new PaintedHouses.Hole { x = 6.75f, y = 0.55f, w = 1.7f, h = 2.3f, lit = true },
                new PaintedHouses.Hole { x = 0.7f, y = 6.0f, w = 1.05f, h = 1.9f, shutters = true },
                new PaintedHouses.Hole { x = 3.6f, y = 6.0f, w = 1.05f, h = 1.9f, shutters = true },
                new PaintedHouses.Hole { x = 6.7f, y = 5.6f, w = 1.05f, h = 2.3f, shutters = true, balcony = true },
                new PaintedHouses.Hole { x = 0.7f, y = 9.0f, w = 1.0f, h = 1.3f, shutters = true },
                new PaintedHouses.Hole { x = 3.6f, y = 9.0f, w = 1.0f, h = 1.3f, lit = true, shutters = true },
                new PaintedHouses.Hole { x = 6.7f, y = 9.0f, w = 1.0f, h = 1.3f, shutters = true },
            };
            h.Block(Town, Front, 10f, -13f, -3.9f, 11.2f, PaintedHouses.Sides.West, 11, (side, w) => front, "ca-lamplit", 5.4f);
            // The near house: a shop's door with its painted posts and a heavy cornice, red around the glass.
            var shop = new List<PaintedHouses.Hole>
            {
                new PaintedHouses.Hole { x = 7.8f, y = 0.05f, w = 1.5f, h = 2.45f, lit = true, arch = false },
                new PaintedHouses.Hole { x = 2.0f, y = 0.7f, w = 2.6f, h = 1.8f, lit = true },
                new PaintedHouses.Hole { x = 7.0f, y = 5.4f, w = 1.0f, h = 1.8f, shutters = true },
                new PaintedHouses.Hole { x = 3.6f, y = 5.4f, w = 1.0f, h = 1.8f, shutters = true },
            };
            h.Block(Town, 1.6f, 10f, -3.9f, 6f, 9.6f, PaintedHouses.Sides.West | PaintedHouses.Sides.South, 12, (side, w) => side == PaintedHouses.Sides.West ? shop : new List<PaintedHouses.Hole>());
            m.Zone("land");
            foreach (var z in new[] { -3.62f, -1.48f, -0.2f, 1.1f, 4.3f })
            {
                m.Tone = new Vector4((Hash((int)(z * 9f), 1, 2) - 0.5f) * 0.2f, 0f, 0f, 0f);
                m.Board("ca-blue", new Vector3(1.55f, 1.35f, z), new Vector3(0.16f, 2.7f, 0.46f));
                m.Board("ca-blue", new Vector3(1.50f, 0.14f, z), new Vector3(0.24f, 0.28f, 0.54f));
                m.Board("ca-blue", new Vector3(1.50f, 2.62f, z), new Vector3(0.24f, 0.10f, 0.54f));
            }
            for (var k = 0; k < 4; k++) m.Board("ca-blue", new Vector3(1.50f - k * 0.05f, 2.76f + k * 0.09f, 0.35f), new Vector3(0.24f + k * 0.10f, 0.08f, 8.7f));
            foreach (var z in new[] { -3.28f, -1.82f }) m.Board("ca-red", new Vector3(1.69f, 1.25f, z), new Vector3(0.07f, 2.4f, 0.06f));
            foreach (var y in new[] { 0.95f, 1.75f, 2.46f }) m.Board("ca-red", new Vector3(1.69f, y, -2.55f), new Vector3(0.07f, 0.055f, 1.5f));
            m.Tone = Vector4.zero;
            Shine(new Vector3(0.9f, 1.4f, -2.5f), 0.32f, 3f);
        }

        /// Inside: boards, a counter with its bottles and mirror, a stove, lamps, and a few tables.
        void Room(ArtMesh m)
        {
            m.Zone("land");
            const float High = 3.6f, F = Front + 0.24f;
            for (var x = F; x < RoomBack; x += 0.2f)
            {
                m.Tone = new Vector4((Hash((int)(x * 50f), 2, 2) - 0.5f) * 0.24f, 0f, 0f, 0f);
                m.Board("ca-floor", new Vector3(x + 0.1f, Deck - 0.03f, (RoomNear + RoomFar) * 0.5f), new Vector3(0.19f, 0.06f, RoomNear - RoomFar));
            }
            m.Tone = Vector4.zero;
            Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
            var heart = P(6f, 1.8f, -8.5f);
            void Wall(string low, string high, Vector3 a, Vector3 b)
            {
                m.Quad(low, a, a + Vector3.up * 1.1f, b + Vector3.up * 1.1f, b, heart);
                m.Quad(high, a + Vector3.up * 1.1f, a + Vector3.up * High, b + Vector3.up * High, b + Vector3.up * 1.1f, heart);
            }
            Wall("ca-door", "ca-lamplit", P(F, 0f, RoomFar), P(RoomBack, 0f, RoomFar));
            Wall("ca-door", "ca-lamplit", P(RoomBack, 0f, RoomFar), P(RoomBack, 0f, RoomNear));
            Wall("ca-door", "ca-lamplit", P(F, 0f, RoomNear), P(RoomBack, 0f, RoomNear));
            // The front wall from inside, with the doorway left open.
            Wall("ca-door", "ca-lamplit", P(F + 0.01f, 0f, RoomFar), P(F + 0.01f, 0f, DoorAt - 0.6f));
            Wall("ca-door", "ca-lamplit", P(F + 0.01f, 0f, DoorAt + 0.6f), P(F + 0.01f, 0f, RoomNear));
            m.Quad("ca-lamplit", P(F + 0.01f, Deck + 2.5f, DoorAt - 0.6f), P(F + 0.01f, High, DoorAt - 0.6f), P(F + 0.01f, High, DoorAt + 0.6f), P(F + 0.01f, Deck + 2.5f, DoorAt + 0.6f), heart);
            m.Quad("ca-pale", P(F, High, RoomFar), P(F, High, RoomNear), P(RoomBack, High, RoomNear), P(RoomBack, High, RoomFar), heart);
            for (var z = RoomFar + 0.8f; z < RoomNear; z += 1.3f) m.Board("ca-door", P((F + RoomBack) * 0.5f, High - 0.1f, z), new Vector3(RoomBack - F, 0.2f, 0.16f));
            // The counter, and behind it shelves of bottles around a mirror.
            m.Board("ca-door", P(8.05f, 0.62f, -8.4f), new Vector3(0.6f, 1.04f, 4.4f));
            m.Board("ca-marble", P(8.03f, 1.17f, -8.4f), new Vector3(0.74f, 0.06f, 4.6f));
            m.Board("ca-frame", P(RoomBack - 0.05f, 2.2f, -8.4f), new Vector3(0.08f, 1.5f, 1.9f));
            m.Quad("ca-glass", P(RoomBack - 0.1f, 1.55f, -9.2f), P(RoomBack - 0.1f, 2.85f, -9.2f), P(RoomBack - 0.1f, 2.85f, -7.6f), P(RoomBack - 0.1f, 1.55f, -7.6f), heart);
            for (var side = -1; side <= 1; side += 2)
                for (var row = 0; row < 3; row++)
                {
                    var y = 1.4f + row * 0.5f;
                    m.Board("ca-door", P(RoomBack - 0.16f, y, -8.4f + side * 1.85f), new Vector3(0.3f, 0.04f, 1.6f));
                    for (var k = 0; k < 9; k++)
                    {
                        var look = new[] { "ca-bottle", "ca-red", "ca-window", "ca-bottle" }[(int)(Hash(k, row, side + 60) * 3.99f)];
                        m.Turned(look, P(RoomBack - 0.16f, y + 0.02f, -8.4f + side * 1.85f + (k - 4) * 0.165f), new[] { W(0.042f, 0f), W(0.042f, 0.17f), W(0.014f, 0.24f), W(0.014f, 0.31f), W(0.001f, 0.312f) }, 8);
                    }
                }
            // The stove and its pipe.
            m.Turned("ca-iron", P(5.4f, Deck, -11.6f), new[] { W(0.26f, 0f), W(0.24f, 0.1f), W(0.30f, 0.2f), W(0.28f, 0.8f), W(0.32f, 0.86f), W(0.05f, 0.94f) }, 14);
            m.Post("ca-iron", P(5.4f, 0.9f, -11.6f), 0.06f, High - 0.9f, 10);
            foreach (var at in new[] { P(5.2f, 2.55f, -7.2f), P(5.2f, 2.55f, -10.3f), P(8.0f, 2.5f, -8.4f) })
            {
                m.Bar("ca-iron", at + Vector3.up * 0.25f, new Vector3(at.x, High, at.z), 0.03f);
                m.Turned("ca-flame", at - Vector3.up * 0.06f, new[] { W(0.02f, 0f), W(0.13f, 0.08f), W(0.10f, 0.20f), W(0.03f, 0.27f) }, 14);
                m.Turned("ca-shutter", at + Vector3.up * 0.14f, new[] { W(0.30f, 0f), W(0.06f, 0.14f) }, 16);
                Shine(at, 1.2f, 6f);
            }
        }

        /// The tables, each as he set it on the canvas. The last four are inside.
        static readonly Vector2[] Tables =
        {
            new Vector2(0.55f, -5.35f), new Vector2(1.9f, -5.6f), new Vector2(1.75f, -8.0f), new Vector2(0.6f, -8.9f), new Vector2(-0.62f, -7.0f), new Vector2(1.9f, -10.9f),
            new Vector2(0.7f, -11.7f), new Vector2(-0.1f, -13.3f), new Vector2(1.9f, -13.6f), new Vector2(0.8f, -15.1f), new Vector2(4.6f, -6.0f), new Vector2(6.3f, -6.3f), new Vector2(6.4f, -10.9f), new Vector2(4.4f, -11.9f),
        };

        static float Floor(Vector2 at) => OnTerrace(at.x, at.y) || InRoom(at.x, at.y) ? Deck : 0f;

        void Terrace(ArtMesh m)
        {
            m.Zone("land");
            for (var x = Edge; x < Front - 0.01f; x += 0.17f)
                for (var k = 0; k < 4; k++)
                {
                    float a = Mathf.Lerp(Far, Near, k / 4f), b = Mathf.Lerp(Far, Near, (k + 1) / 4f);
                    m.Tone = new Vector4((Hash((int)((x + 3f) * 60f), k, 3) - 0.5f) * 0.26f, 0f, 0f, 0f);
                    m.Board("ca-deck", new Vector3(x + 0.085f, Deck - 0.04f, (a + b) * 0.5f), new Vector3(0.162f, 0.08f, b - a - 0.01f));
                }
            m.Tone = new Vector4(-0.1f, 0f, 0f, 0f);
            m.Board("ca-door", new Vector3((Edge + Front) * 0.5f, Deck - 0.05f, Near + 0.03f), new Vector3(Front - Edge, 0.10f, 0.08f));
            m.Board("ca-door", new Vector3(Edge - 0.03f, Deck - 0.05f, (Near + Far) * 0.5f), new Vector3(0.08f, 0.10f, Near - Far));
            m.Tone = Vector4.zero;
            for (var i = 0; i < Tables.Length; i++) Table(m, new Vector3(Tables[i].x, Floor(Tables[i]), Tables[i].y), i);
            foreach (var c in Chairs()) Chair(m, c, c.w);
        }

        /// A marble top on three bent iron legs.
        void Table(ArtMesh m, Vector3 foot, int seed)
        {
            m.Tone = new Vector4((Hash(seed, 1, 9) - 0.5f) * 0.14f, 0f, 0f, 0f);
            m.Turned("ca-marble", foot + Vector3.up * 0.70f, new[] { W(0.05f, -0.005f), W(0.325f, 0f), W(0.335f, 0.015f), W(0.325f, 0.032f), W(0.001f, 0.033f) }, 26);
            m.Turned("ca-iron", foot + Vector3.up * 0.655f, new[] { W(0.31f, 0f), W(0.325f, 0.02f), W(0.325f, 0.045f) }, 22);
            for (var k = 0; k < 3; k++)
            {
                var a = (k / 3f + Hash(seed, 2, 9)) * 6.2832f;
                var way = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                m.Limb("ca-iron", foot + way * 0.29f + Vector3.up * 0.67f, foot + way * 0.07f + Vector3.up * 0.30f, 0.014f, 0.013f, way * 0.05f, 6);
                m.Limb("ca-iron", foot + way * 0.07f + Vector3.up * 0.30f, foot + way * 0.30f, 0.013f, 0.014f, way * -0.06f, 6);
            }
            // What was drunk there: a saucer, a glass, a bottle on some.
            if (seed % 3 != 1) Glass(m, foot + new Vector3(0.12f, 0.733f, 0.07f), seed);
            if (seed % 3 == 0) m.Turned("ca-bottle", foot + new Vector3(-0.10f, 0.733f, 0.04f), new[] { W(0.04f, 0f), W(0.04f, 0.17f), W(0.013f, 0.24f), W(0.013f, 0.30f), W(0.001f, 0.302f) }, 10);
            m.Tone = Vector4.zero;
        }

        /// The waiter's way from the door, down the terrace and back. No chair is left standing in it.
        static readonly Vector2[] Round = { new Vector2(2.35f, -9.2f), new Vector2(1.15f, -9.9f), new Vector2(1.25f, -12.6f), new Vector2(0.1f, -14.3f), new Vector2(1.25f, -12.6f), new Vector2(1.2f, -7.0f), new Vector2(0.0f, -6.1f) };

        static float OffRound(Vector2 at)
        {
            var near = float.MaxValue;
            for (var i = 0; i + 1 < Round.Length; i++)
            {
                var d = Round[i + 1] - Round[i];
                near = Mathf.Min(near, (Round[i] + d * Mathf.Clamp01(Vector2.Dot(at - Round[i], d) / d.sqrMagnitude) - at).magnitude);
            }
            return near;
        }

        /// Where each chair stands (x, height, z) and the way it faces, in degrees. Those with someone in them come first.
        static List<Vector4> Chairs() => Chairs(out _);

        static List<Vector4> Chairs(out int taken)
        {
            var made = new List<Vector4>();
            taken = 0;
            for (var pass = 0; pass < 2; pass++)
                for (var i = 0; i < Tables.Length; i++)
                    for (var k = 0; k < 3; k++)
                    {
                        if (Sat(i, k) != (pass == 0)) continue;
                        var a = k * 125f + Hash(i, 7, 7) * 90f;
                        var out_ = new Vector3(Mathf.Sin(a * Mathf.Deg2Rad), 0f, Mathf.Cos(a * Mathf.Deg2Rad));
                        float x = Tables[i].x + out_.x * 0.64f, z = Tables[i].y + out_.z * 0.64f;
                        if (x > Front - 0.3f && x < Front + 0.6f || z < Far + 0.3f || OffRound(new Vector2(x, z)) < 0.29f) continue;
                        made.Add(new Vector4(x, Floor(new Vector2(x, z)), z, a + 180f + (pass == 0 ? 0f : (Hash(i, k, 8) - 0.5f) * 70f)));
                        if (pass == 0) taken++;
                    }
            return made;
        }

        /// The near tables are empty, as they are on the canvas; from the fifth on, people sit.
        static bool Sat(int table, int seat) => table > 4 && (table < 10 ? seat < 2 : seat == 0 && table != 10);

        /// The great yellow awning, high at the wall and low over the street, with its scalloped edge; and the lantern.
        void Awning(ArtMesh m)
        {
            m.Zone("soft awning");
            Vector3 On(float u, float v)
            {
                // u from the near end to the far one, v from the wall out.
                var z = Mathf.Lerp(-5.6f, -15.8f, u);
                var y = Mathf.Lerp(Mathf.Lerp(5.1f, 4.2f, u), Mathf.Lerp(3.45f, 2.95f, u), v);
                var sag = 0.16f * Mathf.Sin(v * Mathf.PI) + 0.05f * Mathf.Abs(Mathf.Sin(u * Mathf.PI * 6f)) * v;
                return new Vector3(Mathf.Lerp(Front - 0.02f, Edge + 0.25f, v), y - sag, z);
            }
            foreach (var up in new[] { -1f, 1f })
                m.Grid(up < 0f ? "ca-awning" : "ca-awning-top", 48, 14, (u, v) => On(u, v) + Vector3.up * (up * 0.012f), (u, v) => new Vector2(v * 3.6f, u * 10.2f), p => Vector3.up * up,
                    (u, v) => new Vector4(0.10f * (1f - v) - 0.05f * Mathf.Abs(Mathf.Sin(u * Mathf.PI * 6f)), 0.10f * v, 0f, 0f));
            // The scallops hang from the outer edge and from both ends.
            foreach (var side in new[] { -1f, 1f })
            {
                m.Grid("ca-awning", 160, 2, (u, v) => On(u, 1f) + new Vector3(side * -0.008f, -v * (0.16f + 0.10f * Mathf.Abs(Mathf.Sin(u * Mathf.PI * 34f))), 0f), (u, v) => new Vector2(u * 10.2f, v * 0.3f), p => Vector3.right * side, (u, v) => new Vector4(0.08f, 0.12f + 0.2f * v, 0f, 0f));
                foreach (var end in new[] { 0f, 1f })
                    m.Grid("ca-awning", 60, 2, (u, v) => On(end, u) + new Vector3(0f, -v * (0.14f + 0.09f * Mathf.Abs(Mathf.Sin(u * Mathf.PI * 11f))), side * 0.008f), (u, v) => new Vector2(u * 3.6f, v * 0.3f), p => Vector3.forward * side, (u, v) => new Vector4(0f, 0.12f * u, 0f, 0f));
            }
            m.Zone("land");
            foreach (var u in new[] { 0f, 0.34f, 0.67f, 1f })
            {
                Vector3 a = On(u, 0f), b = On(u, 1f);
                m.Bar("ca-iron", new Vector3(a.x, 2.75f, a.z), b - Vector3.up * 0.03f, 0.035f);
                m.Bar("ca-iron", a + Vector3.up * 0.9f, b + Vector3.up * 0.05f, 0.022f);
            }
            m.Bar("ca-iron", On(0f, 1f), On(1f, 1f) + Vector3.up * 0.02f, 0.045f);
            // Two scrolled brackets on the wall, and at the end of the second, deep under the awning, the lantern he called
            // huge: yellow glass in yellow light.
            foreach (var z in new[] { -7.3f, lantern.z })
            {
                var by = lantern.y - 0.46f;
                m.Bar("ca-rush", new Vector3(Front, by, z), new Vector3(lantern.x - 0.12f, by, z), 0.05f);
                m.Bar("ca-rush", new Vector3(Front - 0.03f, by - 0.5f, z), new Vector3(Front - 0.03f, by + 0.12f, z), 0.045f);
                for (var k = 0; k < 22; k++)
                {
                    Vector3 S(int q) { float a = q * 0.42f, r = 0.20f - q * 0.0080f; return new Vector3(Front - 0.34f + r * Mathf.Cos(a), by - 0.24f + r * Mathf.Sin(a), z); }
                    m.Bar("ca-rush", S(k), S(k + 1), 0.026f);
                }
            }
            m.Turned("ca-flame", lantern - Vector3.up * 0.36f, new[] { W(0.13f, 0f), W(0.23f, 0.46f), W(0.02f, 0.48f) }, 6);
            m.Turned("ca-rush", lantern + Vector3.up * 0.11f, new[] { W(0.27f, 0f), W(0.10f, 0.19f), W(0.12f, 0.21f), W(0.03f, 0.33f), W(0.001f, 0.34f) }, 6);
            m.Turned("ca-rush", lantern - Vector3.up * 0.42f, new[] { W(0.04f, 0f), W(0.15f, 0.06f), W(0.001f, 0.062f) }, 6);
            for (var k = 0; k < 6; k++)
            {
                var a = k * Mathf.PI / 3f;
                var way = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                m.Bar("ca-rush", lantern + way * 0.137f - Vector3.up * 0.36f, lantern + way * 0.237f + Vector3.up * 0.11f, 0.022f);
            }
            lock (lamps)
            {
                lamps.Add(new Lamp { at = lantern + new Vector3(-0.35f, -0.15f, 0f), color = new Color(1f, 0.80f, 0.34f) * 1.75f, reach = 13f });
                lamps.Add(new Lamp { at = new Vector3(1.3f, 2.8f, -7.4f), color = new Color(1f, 0.78f, 0.32f) * 1.55f, reach = 11f });
            }
        }

        static List<PaintedHouses.Hole> None => new List<PaintedHouses.Hole>();

        /// The street's left side: the blue house that closes the terrace, then darker ones.
        void East(ArtMesh m)
        {
            var h = Houses(m);
            h.Block(Pale, 4.5f, 10f, Far, -13f, 8f, PaintedHouses.Sides.None, 21);
            h.Block(Town, StreetEast, 10f, -26f, Far, 10.2f, PaintedHouses.Sides.North | PaintedHouses.Sides.West, 22, (side, w) => side != PaintedHouses.Sides.North ? PaintedHouses.Rows(w, 10.2f, 22, true, 0.1f) : new List<PaintedHouses.Hole>
            {
                new PaintedHouses.Hole { x = 7.2f, y = Deck, w = 1.1f, h = 2.15f, lit = true, door = true },
                new PaintedHouses.Hole { x = 7.35f, y = 6.4f, w = 1.0f, h = 1.7f },
            }, "ca-lamplit", 3.0f);
            h.Block(Dark, StreetEast, 9f, -41f, -26f, 12.2f, PaintedHouses.Sides.West, 23);
            h.Block(Violet, StreetEast, 9f, Alley - 4f, -41f, 13.4f, PaintedHouses.Sides.West | PaintedHouses.Sides.South, 24);
        }

        /// The street's right side, from the corner shop on, and the lane behind it.
        void West(ArtMesh m)
        {
            var h = Houses(m);
            const PaintedHouses.Sides All = PaintedHouses.Sides.East | PaintedHouses.Sides.West;
            h.Block(Pale, LaneEast, StreetWest - 0.5f, -36f, SquareSouth, 14.6f, All | PaintedHouses.Sides.North, 31, (side, w) =>
            {
                var holes = PaintedHouses.Rows(w, 14.6f, 31 + (int)side, false, 0.12f, side == PaintedHouses.Sides.West ? 0f : 4.6f);
                if (side == PaintedHouses.Sides.North)
                {
                    // The shop on the corner, still lit.
                    for (var k = 0; k < 5; k++) holes.Add(new PaintedHouses.Hole { x = 0.5f + k * 1.15f, y = k == 2 ? 0.05f : 0.75f, w = 0.95f, h = k == 2 ? 2.75f : 2.05f, lit = k != 1, door = k == 2 });
                    holes.Add(new PaintedHouses.Hole { x = 10.6f, y = 0.05f, w = 1.7f, h = 3.2f, door = true, arch = true });
                }
                if (side == PaintedHouses.Sides.East) holes.Add(new PaintedHouses.Hole { x = 1.2f, y = 0.75f, w = 1.4f, h = 2.0f, lit = true });
                return holes;
            });
            m.Zone("land");
            m.Tone = Vector4.zero;
            m.Board("ca-stone", new Vector3(-8.2f, 3.35f, SquareSouth + 0.22f), new Vector3(6.6f, 0.34f, 0.5f));
            m.Board("ca-blue", new Vector3(-8.2f, 3.02f, SquareSouth + 0.12f), new Vector3(6.4f, 0.3f, 0.2f));
            m.Board("ca-door", new Vector3(-8.2f, 0.36f, SquareSouth + 0.08f), new Vector3(6.4f, 0.66f, 0.14f));
            Shine(new Vector3(-8f, 1.8f, SquareSouth + 1.2f), 0.9f, 7f);
            h.Block(Dark, LaneEast, StreetWest, -49f, -36f, 12.6f, All, 32);
            h.Block(Violet, LaneEast, StreetWest, Alley, -49f, 14.2f, All | PaintedHouses.Sides.South, 33);
            // The far side of the lane and of the square.
            var z = Alley - 6f;
            for (var k = 0; k < 7; k++)
            {
                var deep = 9f + 3.5f * Hash(k, 1, 44);
                var next = k == 6 ? SquareNorth + 1f : Mathf.Min(z + deep, SquareNorth - 5f);
                h.Block(k % 3 == 0 ? Violet : k % 3 == 1 ? Town : Pale, SquareWest - 8f, SquareWest, z, next, 8.8f + 4f * Hash(k, 2, 44), PaintedHouses.Sides.East, 40 + k);
                z = next;
            }
        }

        /// The end of the street: the little square with the fountain, and houses around it.
        void Beyond(ArtMesh m)
        {
            var h = Houses(m);
            h.Block(Town, -33f, -12f, End - 6f, AlleyFar, 9.6f, PaintedHouses.Sides.North | PaintedHouses.Sides.East, 51);
            h.Block(Pale, 6f, 15f, End - 6f, AlleyFar + 1f, 10.8f, PaintedHouses.Sides.West, 52);
            m.Zone("land");
            var at = new Vector3(-3f, 0f, -68f);
            m.Turned("ca-stone", at, new[] { W(1.55f, 0f), W(1.60f, 0.10f), W(1.42f, 0.16f), W(1.45f, 0.58f), W(1.55f, 0.62f), W(1.55f, 0.70f), W(1.28f, 0.70f), W(1.24f, 0.45f) }, 24);
            m.Grid("ca-glass", 12, 24, (u, v) => at + new Vector3(Mathf.Cos(v * 6.2832f) * u * 1.27f, 0.56f, Mathf.Sin(v * 6.2832f) * u * 1.27f), (u, v) => new Vector2(Mathf.Cos(v * 6.2832f) * u * 1.2f, Mathf.Sin(v * 6.2832f) * u * 0.7f), p => Vector3.up);
            m.Turned("ca-stone", at, new[] { W(0.30f, 0.4f), W(0.26f, 1.2f), W(0.38f, 1.3f), W(0.30f, 1.42f), W(0.16f, 1.9f), W(0.24f, 2.0f), W(0.001f, 2.25f) }, 14);
            for (var k = 0; k < 4; k++)
            {
                var a = k * Mathf.PI * 0.5f;
                var way = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                m.Limb("ca-iron", at + way * 0.24f + Vector3.up * 1.12f, at + way * 0.48f + Vector3.up * 1.08f, 0.025f, 0.02f, Vector3.up * 0.03f, 6);
                m.Limb("ca-water", at + way * 0.48f + Vector3.up * 1.07f, at + way * 0.86f + Vector3.up * 0.55f, 0.016f, 0.022f, way * 0.09f + Vector3.up * 0.07f, 6);
            }
            foreach (var where in new[] { new Vector3(-4.35f, 3.3f, -46f), new Vector3(-20.0f, 3.3f, -40f), new Vector3(-11.6f, 3.3f, -66f), new Vector3(-24f, 3.3f, -8f) }) StreetLamp(m, where, where.x < -23f || where.x > -12f && where.x < -11f ? 1f : where.x < -19f ? -1f : 1f);
        }

        /// A gas lamp on a bracket. It is held out from a wall that lies behind it.
        void StreetLamp(ArtMesh m, Vector3 at, float out_)
        {
            m.Bar("ca-iron", at - new Vector3(out_ * 0.6f, 0.38f, 0f), at - Vector3.up * 0.38f, 0.045f);
            m.Bar("ca-iron", at - new Vector3(out_ * 0.6f, 0.8f, 0f), at - Vector3.up * 0.40f, 0.03f);
            m.Turned("ca-flame", at - Vector3.up * 0.34f, new[] { W(0.09f, 0f), W(0.16f, 0.36f), W(0.02f, 0.38f) }, 4);
            m.Turned("ca-iron", at + Vector3.up * 0.03f, new[] { W(0.20f, 0f), W(0.07f, 0.14f), W(0.02f, 0.24f) }, 4);
            Shine(at, 1.3f, 9f);
        }

        void North(ArtMesh m)
        {
            var h = Houses(m);
            // The row stands open between two of them, where the road leaves the square.
            h.Block(Violet, -33f, GapWest, SquareNorth, GapEnd, 11.4f, PaintedHouses.Sides.South | PaintedHouses.Sides.East, 61);
            h.Block(Town, GapEast, -1f, SquareNorth, GapEnd, 12.6f, PaintedHouses.Sides.South | PaintedHouses.Sides.West, 62);
            h.Block(Pale, -1f, 10f, SquareNorth, GapEnd, 10.4f, PaintedHouses.Sides.South, 63);
            h.Block(Dark, 1.6f, 10f, 6f, SquareNorth, 9.0f, PaintedHouses.Sides.West, 64);
            StreetLamp(m, new Vector3(-7.6f, 3.3f, SquareNorth - 0.6f), 0.01f);
            // Its stones, laid from their own dice so that those of the square stay where they were.
            m.Zone("land");
            m.Tone = new Vector4(-0.30f, 0f, 0f, 0f);
            m.Grid("ca-joint", 10, 14, (u, v) => new Vector3(Mathf.Lerp(GapWest - 0.1f, GapEast + 0.1f, u), -0.014f, Mathf.Lerp(SquareNorth, GapEnd + 0.6f, v)), (u, v) => new Vector2(u * 6f, v * 10f), p => Vector3.up);
            var random = new System.Random(1853);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            for (var z = SquareNorth + 0.6f; z < GapEnd + 0.4f; z += 0.17f)
                for (var x = GapWest + R(0f, 0.15f); x < GapEast - 0.1f;)
                {
                    var wide = 0.17f * R(1.05f, 1.75f);
                    m.Sett("ca-cobble", new Vector3(x + wide * 0.5f, 0f, z), new Vector2(wide * 0.52f, 0.088f), R(0.010f, 0.020f), R(-0.05f, 0.05f), R(-0.2f, 0.2f), R(-0.22f, 0.14f), true);
                    x += wide;
                }
            m.Tone = Vector4.zero;
            WayOut(m, new Vector3((GapWest + GapEast) * 0.5f, 0f, GapEnd + 0.3f), 0f, 472, "rh-shore", "rh-ground", "rh-shore", "rh-dabolive", "rh-reedblue", "rh-leaf", "rh-leafblue", "ca-bark");
        }

        /// The tree at the picture's right edge, and three more of ours across the square.
        static readonly Vector2[] Trees = { new Vector2(-6.4f, -12.6f), new Vector2(-14.5f, -14.5f), new Vector2(-15f, -3.5f), new Vector2(-8.5f, 3.5f) };

        void Plane(ArtMesh m)
        {
            for (var i = 0; i < Trees.Length; i++)
            {
                var seed = 300 + i * 40;
                float Of(int k) => Hash(seed, k, 21);
                var foot = new Vector3(Trees[i].x, 0f, Trees[i].y);
                m.Zone("land");
                m.Limb("ca-bark", foot - Vector3.up * 0.1f, foot + Vector3.up * 4.3f, 0.27f, 0.19f, new Vector3(Of(1) - 0.5f, 0f, Of(2) - 0.5f) * 0.4f, 14);
                m.Turned("ca-stone", foot, new[] { W(0.75f, 0f), W(0.72f, 0.05f), W(0.4f, 0.05f) }, 16);
                m.Zone("soft trees");
                var top = foot + Vector3.up * 4.2f;
                var clumps = new List<Vector4>();
                for (var b = 0; b < 11; b++)
                {
                    var a = (b * 1.618f + Of(b + 3) * 0.2f) * 6.2832f;
                    var tip = top + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Mathf.Lerp(1.5f, 2.5f, Of(b + 9)) + Vector3.up * (0.1f + 0.36f * b);
                    m.Limb("ca-bark", top - Vector3.up * 0.3f, tip, 0.11f, 0.03f, Vector3.up * 0.3f, 7);
                    clumps.Add(new Vector4(tip.x, tip.y, tip.z, Mathf.Lerp(1.15f, 1.6f, Of(b + 25))));
                    m.Perches.Add(tip);
                }
                clumps.Add(new Vector4(top.x, top.y + 2.6f, top.z, 1.7f));
                // Leaves as he laid them: long green strokes that hang and overlap, dark within and lit at the ends.
                var n = 0;
                foreach (var c in clumps)
                {
                    var at = new Vector3(c.x, c.y, c.z);
                    for (var k = 0; k < ArtLevel.Of(430); k++)
                    {
                        n++;
                        float u = Of(n + 100) * 2f - 1f, a = Of(n + 7000) * 6.2832f, r = Mathf.Sqrt(1f - u * u);
                        var way = new Vector3(Mathf.Cos(a) * r, u, Mathf.Sin(a) * r);
                        var leaf = at + way * (c.w * Mathf.Lerp(0.15f, 1.0f, Mathf.Sqrt(Of(n + 14000))));
                        var hang = (way * 1.0f + Vector3.down * 0.35f + Vector3.Cross(way, Vector3.up) * (Of(n + 35000) - 0.5f)).normalized;
                        var side = Vector3.Cross(hang, way + Vector3.right * 0.01f).normalized;
                        float longer = Mathf.Lerp(0.20f, 0.36f, Of(n + 21000)), wide = longer * 0.24f, tone = (Of(n + 28000) - 0.40f) * 0.5f - 0.35f * (1f - (leaf - at).magnitude / c.w);
                        m.Grid("ca-leaf", 1, 2, (p, q) => leaf + hang * (q * longer) + side * ((p - 0.5f) * wide * (q > 0.9f ? 0.3f : q > 0.4f ? 1.5f : 0.8f)),
                            (p, q) => new Vector2(q * longer + leaf.x, p * wide * 3f + leaf.z), p => way + Vector3.up * 0.2f, (p, q) => new Vector4(tone, 0.25f + 0.35f * q, 0f, 0f));
                    }
                }
                m.Tone = Vector4.zero;
            }
        }

        /// The tower he put over the roofs at the end of the street.
        void Church(ArtMesh m)
        {
            var h = Houses(m);
            h.Block(Dark, -12f, 6f, End - 24f, End, 11f, PaintedHouses.Sides.North, 71, (side, w) => new List<PaintedHouses.Hole>
            {
                new PaintedHouses.Hole { x = 8.0f, y = 0.05f, w = 2.0f, h = 3.8f, door = true, arch = true },
                new PaintedHouses.Hole { x = 8.3f, y = 6.2f, w = 1.4f, h = 2.6f, arch = true, lit = true },
            });
            var at = new Vector3(-4.6f, 0f, End - 4f);
            m.Zone("land");
            m.Box("ca-dark", at + Vector3.up * 11f, new Vector3(4.4f, 22f, 4.4f));
            foreach (var y in new[] { 13.5f, 17.2f, 21.8f }) m.Box("ca-stone", at + Vector3.up * y, new Vector3(4.8f, 0.3f, 4.8f));
            for (var side = 0; side < 4; side++)
            {
                var turn = Quaternion.Euler(0f, side * 90f, 0f);
                foreach (var x in new[] { -0.8f, 0.8f })
                {
                    m.Box("ca-pane", at + turn * new Vector3(x, 0f, 2.19f) + Vector3.up * 19.3f, new Vector3(0.8f, 2.4f, 0.08f), side * 90f);
                    m.Box("ca-stone", at + turn * new Vector3(x, 0f, 2.24f) + Vector3.up * 18f, new Vector3(1.0f, 0.16f, 0.2f), side * 90f);
                }
            }
            m.Turned("ca-roof", at + Vector3.up * 21.9f, new[] { W(3.2f, 0f), W(1.5f, 1.8f), W(0.9f, 3.0f), W(0.001f, 6.2f) }, 8);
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

        protected override void Gone()
        {
            Vanish();
        }
    }
}
