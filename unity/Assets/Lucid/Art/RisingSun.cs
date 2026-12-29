using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Art
{
    /// The walled field behind the asylum, at sunrise, as he saw it through the bars of his window: green wheat that climbs to the
    /// right, a wall around it, olives and red earth beyond, and the sun in rings over the low end of the hills.
    ///
    /// x is to the right and z into the picture. The camera is solved from the canvas, with a wall of an ordinary height: he looked
    /// from one floor up, and the land rises more than a meter in four toward the right. So a terrace stands under his window here,
    /// with steps down into the field. The terrace, the asylum's wall and what lies behind it are ours.
    public sealed partial class RisingSun : ArlesPlace
    {
        public const string SceneId = "rising-sun";

        /// The canvas, 1500 pixels across: how many of them make a radian straight ahead, its middle, and its horizon.
        const float Lens = 1676f, Middle = 750f, Level = 127f;
        const float Deck = 4.95f, Eye = 1.62f;
        const float WallHigh = 1.67f, Thick = 0.23f, East = 36f, Far = 45.9f, Near = -3.4f, GateAt = 11.5f, GateHalf = 0.72f;
        /// Where the place ends when it stands in a wider land.
        const float West = -50f, EastEnd = 50f, South = -12f, North = 88f;

        static readonly PaintedHouses.Trim Asylum = new PaintedHouses.Trim
        {
            wall = "rs-plaster", frame = "rs-frame", shutter = "rs-shutter", door = "rs-shutter", pane = "rs-pane", window = "rs-pane", stone = "rs-stone", roof = "rs-tile", iron = "rs-iron",
        };

        /// The sun stands to the left, low; its light is lifted a little, so that a shadow is not as long as the field.
        static readonly Vector3 light = (Quaternion.Euler(-17f, -18.7f, 0f) * Vector3.forward).normalized;

        protected override string Paint => "rs-";
        protected override string SkyLook => "rs-sky";
        protected override string FloorLook => "rs-soil";
        protected override string ShadeLook => "rs-shade";
        protected override string HeavenLook => "rs-heaven";
        protected override float HeavenAlong => 0.8f;
        protected override Vector3 Light => light;
        protected override ArtShade.Piece[] Shaded => new[]
        {
            new ArtShade.Piece { middle = new Vector3(2f, 3f, 6f), reach = 16f, deep = 70f },
            new ArtShade.Piece { middle = new Vector3(8f, 3f, 34f), reach = 70f, deep = 190f },
            new ArtShade.Piece { middle = new Vector3(4f, 4f, 12f), reach = 34f, deep = 70f },
        };

        public override void Ambient(out Color sky, out Color equator, out Color ground)
        {
            sky = new Color(0.62f, 0.66f, 0.56f);
            equator = new Color(0.60f, 0.60f, 0.46f);
            ground = new Color(0.36f, 0.40f, 0.24f);
        }

        protected override void Lay(ArtScene s) { }

        // ---- from the canvas to the place ----

        static Vector3 PainterEyes => V(0f, Deck + Eye, 0f);

        static Vector3 Through(float px, float py) => V((px - Middle) / Lens, (Level - py) / Lens, 1f).normalized;

        /// Where a point of the canvas lies on the land.
        static Vector3 Under(float px, float py)
        {
            Vector3 eyes = PainterEyes, way = V((px - Middle) / Lens, (Level - py) / Lens, 1f), at = eyes;
            for (var z = 0.8f; z < 160f; z += 0.1f)
            {
                at = eyes + way * z;
                if (at.y <= Land(at.x, at.z)) break;
            }
            return V(at.x, Land(at.x, at.z), at.z);
        }

        /// The point of the canvas a spot of the land is seen at.
        static Vector2 Seen(float x, float z)
        {
            z = Mathf.Max(z, 0.5f);
            return W(Middle + x / z * Lens, Level - (Land(x, z) - Deck - Eye) / z * Lens);
        }

        // ---- the land ----

        /// How it climbs to the right: steepest at the left wall, and easing at both ends of the place.
        static float Climb(float x)
        {
            if (x < -14f) return -4.094f - 2.454f * (1f - Mathf.Exp((x + 14f) / 8f));
            if (x > 40f) return 9.472f + 1.956f * (1f - Mathf.Exp((40f - x) / 10f));
            return 0.278f * x - 0.00103f * x * x;
        }

        static float Land(float x, float z) =>
            Climb(x) + 0.029f * Mathf.Clamp(z, -40f, 110f) + 0.16f * (Noise(x * 0.17f, z * 0.17f, 12) - 0.5f) * Smooth(1f, 7f, z);

        /// The left wall, which leans away from him as it goes.
        static float LeftAt(float z) => -10.86f - 0.152f * (z - Far);

        const float DeckWest = -2.8f, DeckEast = 3f, DeckNorth = 0.4f, StairSouth = Near, StairNorth = -1.6f;
        static bool OnDeck(float x, float z) => x > DeckWest && x < DeckEast && z > Near && z < DeckNorth;
        static bool OnStair(float x, float z) => x >= DeckEast && x < 8.6f && z > StairSouth && z < StairNorth;

        static float Floor(float x, float z)
        {
            var land = Land(x, z);
            if (OnDeck(x, z)) return Deck;
            return OnStair(x, z) ? Mathf.Max(land, Deck - 0.5f * (x - DeckEast)) : land;
        }

        public override float Ground(float x, float z) => Floor(x, z);

        readonly List<Vector3> inWay = new List<Vector3>();

        static bool Within(float x, float z, float room) => x > LeftAt(z) + room && x < East - room && z > Near + room && z < Far - room;

        protected override bool Walkable(float x, float z) => Open(x, z);

        public bool Open(float x, float z)
        {
            if (OnDeck(x, z)) { if (x < DeckWest + 0.45f || z > DeckNorth - 0.45f || z < Near + 0.4f || x > DeckEast - 0.4f && z > StairNorth - 0.35f) return false; }
            else if (OnStair(x, z)) { if (z > StairNorth - 0.35f && x < 7.6f || z < Near + 0.4f) return false; }
            else
            {
                var gate = Mathf.Abs(x - GateAt) < GateHalf - 0.28f && z > Far - 1f && z < Far + 1f;
                var beyond = z > Far + 0.6f && z < 84f && x > -26f && x < 34f;
                if (!Within(x, z, 0.6f) && !gate && !beyond) return false;
                if (z < DeckNorth + 0.45f && x > DeckWest - 0.45f && x < DeckEast + 0.4f) return false;
                if (z < StairNorth + 0.4f && x < 8.2f) return false;
            }
            foreach (var p in inWay)
                if ((x - p.x) * (x - p.x) + (z - p.y) * (z - p.y) < p.z * p.z) return false;
            return true;
        }

        protected override int Underfoot(float x, float z) => OnDeck(x, z) || OnStair(x, z) ? 0 : 1;

        /// The farmhouse beyond the wall, and its barn.
        static readonly Vector3 FarmAt = new Vector3(17.6f, 0f, 80f);

        protected override System.Action<ArtMesh>[] Parts(ArtScene s)
        {
            inWay.Clear();
            foreach (var t in Olives) inWay.Add(new Vector3(t.x, t.y, 0.5f));
            inWay.Add(new Vector3(FarmAt.x, FarmAt.z, 6.4f));
            var easel = s.At("painting");
            inWay.Add(new Vector3(easel.x, easel.z, 0.45f));
            return new System.Action<ArtMesh>[]
            {
                Lie, FieldStrokes, Beyond, Walls, WallStrokes, Terrace, Building, Flowers, Poppies, m => Orchard(m, 0), m => Orchard(m, 1), Farm, Hedges, Hills, HillStrokes, Around,
                m => Easel(m, s, "rs-wood", "picture-rising-sun", 0.92f, 0.73f),
            };
        }

        static Vector3 Up(Vector3 p)
        {
            const float e = 0.12f;
            return V(Land(p.x - e, p.z) - Land(p.x + e, p.z), 2f * e, Land(p.x, p.z - e) - Land(p.x, p.z + e)).normalized;
        }

        static void Patch(ArtMesh m, string look, int across, int along, System.Func<float, float> from, System.Func<float, float> to, float south, float north)
        {
            Vector3 At(float u, float v) { float z = Mathf.Lerp(south, north, v), x = Mathf.Lerp(from(z), to(z), u); return V(x, Land(x, z), z); }
            m.Grid(look, across, along, At, (u, v) => { var p = At(u, v); return new Vector2(p.x * 0.9f + p.z * 0.4f, p.z * 0.9f - p.x * 0.4f); }, Up,
                (u, v) => { var p = At(u, v); return new Vector4((Noise(p.x * 0.4f, p.z * 0.4f, 7) - 0.5f) * 0.4f, 0f, 0f, 0f); });
        }

        void Lie(ArtMesh m)
        {
            m.Zone("land");
            Patch(m, "rs-soil", 92, 98, LeftAt, z => East, Near, Far);
            Patch(m, "rs-orchard", 48, 70, z => West, LeftAt, South, Far);
            Zoned(m, West, EastEnd, Far, North, 2.5f);
            Patch(m, "rs-orchard", 20, 70, z => East, z => EastEnd, South, Far);
            Patch(m, "rs-orchard", 60, 14, LeftAt, z => East, South, Near);
        }

        /// The color the ground has where he saw a spot of it over the wall: red earth, green rows, gray under the olives.
        static string Toned(float x, float z)
        {
            var at = Seen(x, z);
            // The edge of each is uneven, as a field's is.
            at += W(30f, 14f) * (Noise(x * 0.11f, z * 0.11f, 62) - 0.5f);
            if (z < Far + 3f || at.x > 560f) return "rs-orchard";
            if (at.y > 326f && at.y < 412f && at.x < 430f) return "rs-earth";
            return at.y > 207f && at.y <= 326f ? "rs-rows" : "rs-orchard";
        }

        static void Zoned(ArtMesh m, float west, float east, float south, float north, float cell)
        {
            int across = Mathf.RoundToInt((east - west) / cell), along = Mathf.RoundToInt((north - south) / cell);
            for (var i = 0; i < across; i++)
                for (var k = 0; k < along; k++)
                {
                    float x0 = Mathf.Lerp(west, east, i / (float)across), x1 = Mathf.Lerp(west, east, (i + 1f) / across), z0 = Mathf.Lerp(south, north, k / (float)along), z1 = Mathf.Lerp(south, north, (k + 1f) / along);
                    Patch(m, Toned((x0 + x1) * 0.5f, (z0 + z1) * 0.5f), 2, 2, z => x0, z => x1, z0, z1);
                }
        }

        /// A flat dab of thick paint on the land.
        static void Dab(ArtMesh m, string look, float x, float z, Vector2 run, float longer, float wide, float tone, float seed, float thick = 0.012f)
        {
            var side = W(-run.y, run.x);
            m.Grid(look, 5, 2, (u, v) =>
            {
                var p = W(x, z) + run * ((u - 0.5f) * longer) + side * ((v - 0.5f) * wide * Mathf.Sin(Mathf.Lerp(0.35f, 2.79f, u)) + 0.04f * longer * Mathf.Sin(u * 3f + seed));
                return V(p.x, Land(p.x, p.y) + 0.005f + thick * Mathf.Sin(v * Mathf.PI) * Mathf.Sin(Mathf.Lerp(0.3f, 2.84f, u)), p.y);
            }, (u, v) => new Vector2(u * longer + seed % 61, v * wide * 2f), Up, (u, v) => new Vector4(tone, 0f, 0f, 0f));
        }

        /// Between the blades the ground is painted too, and it carries the yellow bands that cross the field.
        void FieldStrokes(ArtMesh m)
        {
            m.Zone("soft strokes");
            var random = new System.Random(106596);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            for (var k = 0; k < ArtLevel.Of(12000); k++)
            {
                float z = R(Near + 0.5f, Far - 0.4f), x = R(LeftAt(z) + 0.4f, East - 0.4f), gold = Band(x, z), pick = R(0f, 1f);
                if (OnDeck(x, z) || OnStair(x, z) || Mathf.Abs(x - PathAt(z)) < 0.95f) continue;
                var look = pick < 0.55f * gold ? "rs-fieldgold" : pick < 0.72f ? "rs-fieldgreen" : pick < 0.88f ? "rs-fieldpale" : "rs-fielddeep";
                Dab(m, look, x, z, W(1f, 0.75f + R(-0.4f, 0.4f)).normalized, R(0.35f, 0.9f), R(0.05f, 0.11f), R(-0.3f, 0.25f), k, 0.02f);
            }
        }

        /// How golden the wheat is at a spot: it ripens first in long drifts across the middle of the canvas.
        static float Band(float x, float z) => Smooth(0.46f, 0.70f, Noise(x * 0.13f + z * 0.05f, z * 0.17f, 33)) * Smooth(9f, 16f, z);

        /// What lies beyond the wall, each stroke in the color the canvas has at that spot: gray under the olives, a strip of red
        /// earth, and green rows behind it.
        void Beyond(ArtMesh m)
        {
            m.Zone("soft strokes");
            var random = new System.Random(1889);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            for (var k = 0; k < ArtLevel.Of(11000); k++)
            {
                float z = R(South, North), x = R(West, EastEnd), pick = R(0f, 1f);
                if (x > LeftAt(z) - 0.3f && x < East + 0.3f && z > Near - 0.3f && z < Far + 0.3f) continue;
                var at = Seen(x, z);
                bool red = at.y > 322f && at.y < 408f && at.x < 440f && z > Far + 6f, rows = at.y > 205f && at.y <= 322f && at.x < 590f && z > Far + 6f;
                var look = red ? (pick < 0.62f ? "rs-earth" : pick < 0.86f ? "rs-earthpale" : "rs-fielddeep") : rows ? (pick < 0.6f ? "rs-fieldgreen" : pick < 0.85f ? "rs-fielddeep" : "rs-fieldpale") :
                    pick < 0.40f ? "rs-lilac" : pick < 0.66f ? "rs-gray" : pick < 0.90f ? "rs-olivepale" : "rs-fieldgreen";
                Dab(m, look, x, z, W(1f, R(-0.25f, 0.45f)).normalized, R(0.5f, 1.5f), R(0.10f, 0.22f), R(-0.3f, 0.25f), k, 0.02f);
            }
            // What he saw over the wall is laid again stroke by stroke, each as long as it is on the canvas.
            void As(float x0, float x1, float y0, float y1, int many, float lean, params string[] looks)
            {
                for (var k = 0; k < ArtLevel.Of(many); k++)
                {
                    var at = Under(R(x0, x1), R(y0, y1));
                    if (at.z > 150f || at.z < Far + 0.6f && at.x > LeftAt(at.z) - 0.5f) continue;
                    // Seen flat from where he stood, a stroke on the ground is far longer than it looks.
                    float size = at.z / Lens, deep = Mathf.Clamp((PainterEyes.y - at.y) / at.z, 0.05f, 1f);
                    Dab(m, looks[k % looks.Length], at.x, at.z, W(1f, lean / deep).normalized, R(26f, 60f) * size * Mathf.Sqrt(1f + lean * lean / deep / deep), R(7f, 12f) * size / Mathf.Sqrt(deep) * 0.6f, R(-0.35f, 0.3f), k, 0.03f);
                }
            }
            As(-40f, 520f, 205f, 322f, 1500, 0.10f, "rs-fieldgreen", "rs-fielddeep", "rs-fieldgreen", "rs-fieldpale", "rs-fielddeep");
            As(-40f, 400f, 340f, 410f, 900, 0.16f, "rs-earth", "rs-earth", "rs-earthpale", "rs-earth", "rs-earthpale", "rs-lilac");
            As(-40f, 230f, 410f, 800f, 1500, 0.30f, "rs-gray", "rs-lilac", "rs-earthpale", "rs-gray", "rs-olivepale");
        }

        // ---- the wall ----

        /// Its corners, from the asylum around the field and back; the gate is a gap in the far side.
        static IEnumerable<(Vector2 a, Vector2 b)> Runs()
        {
            yield return (W(LeftAt(Near), Near), W(LeftAt(Far), Far));
            yield return (W(LeftAt(Far), Far), W(GateAt - GateHalf, Far));
            yield return (W(GateAt + GateHalf, Far), W(East, Far));
            yield return (W(East, Far), W(East, Near));
            yield return (W(East, Near), W(14f, Near));
        }

        /// The top is not straight: old stone under plaster, mended often.
        static float TopAt(float x, float z) => Land(x, z) + WallHigh + 0.10f * (Noise(x * 0.35f, z * 0.35f, 44) - 0.5f);

        void Walls(ArtMesh m)
        {
            m.Zone("land");
            foreach (var (a, b) in Runs())
            {
                var run = (b - a).normalized;
                var out_ = W(-run.y, run.x);
                var many = Mathf.CeilToInt((b - a).magnitude / 0.45f);
                foreach (var side in new[] { -1f, 1f })
                {
                    var s = side;
                    m.Grid("rs-wall", many, 5, (u, v) =>
                    {
                        var p = Vector2.Lerp(a, b, u) + out_ * (s * (Thick + 0.05f * (1f - v)));
                        return V(p.x, Mathf.Lerp(Land(p.x, p.y) - 0.35f, TopAt(p.x, p.y), v), p.y);
                    }, (u, v) => new Vector2(u * (b - a).magnitude, v * 2f), p => V(out_.x * s, 0f, out_.y * s), (u, v) => new Vector4((Noise(u * 40f, v * 3f, 9) - 0.5f) * 0.5f - 0.10f * (1f - v), 0f, 0f, 0f));
                }
                m.Grid("rs-walltop", many, 3, (u, v) =>
                {
                    var p = Vector2.Lerp(a, b, u) + out_ * Mathf.Lerp(-Thick, Thick, v);
                    return V(p.x, TopAt(p.x, p.y) + 0.07f * Mathf.Sin(v * Mathf.PI), p.y);
                }, (u, v) => new Vector2(u * (b - a).magnitude, v * 0.4f), p => Vector3.up);
                foreach (var end in new[] { a, b })
                    if (Mathf.Abs(end.x - GateAt) > 1f) m.Box("rs-wall", V(end.x, Land(end.x, end.y) + WallHigh * 0.5f - 0.1f, end.y), V(Thick * 2f + 0.06f, WallHigh + 0.34f, Thick * 2f + 0.06f));
            }
            // Two posts and an old gate that stands open to the olives.
            foreach (var side in new[] { -1f, 1f })
            {
                float x = GateAt + side * (GateHalf + 0.12f), y = Land(x, Far);
                m.Box("rs-stone", V(x, y + 0.92f, Far), V(0.40f, 2.1f, 0.54f));
                m.Ball("rs-stone", V(x, y + 2.04f, Far), V(0.17f, 0.15f, 0.17f), 4, 0.1f);
            }
        }

        /// A stroke laid on an upright face.
        static void Lay(ArtMesh m, string look, Vector3 at, Vector3 run, Vector3 out_, float longer, float wide, float tone, float seed)
        {
            var up = Vector3.Cross(out_, run).normalized;
            m.Grid(look, 5, 2, (u, v) => at + run * ((u - 0.5f) * longer) + up * ((v - 0.5f) * wide * Mathf.Sin(Mathf.Lerp(0.35f, 2.79f, u)) + 0.03f * longer * Mathf.Sin(u * 3f + seed)) + out_ * (0.004f + 0.014f * Mathf.Sin(v * Mathf.PI)),
                (u, v) => new Vector2(u * longer + seed % 61, v * wide * 2f), p => out_, (u, v) => new Vector4(tone, 0f, 0f, 0f));
        }

        /// Lilac, gray and violet along it, a dark line on the top edge, and on the left side the light on its top.
        void WallStrokes(ArtMesh m)
        {
            m.Zone("soft strokes");
            var n = 0;
            foreach (var (a, b) in Runs())
            {
                n++;
                var length = (b - a).magnitude;
                var run = (b - a) / length;
                var out_ = W(-run.y, run.x);
                for (var k = 0; k < ArtLevel.Of((int)(length * 46f)); k++)
                {
                    float on = Mathf.Lerp(0.5f, length - 0.5f, Hash(k, n, 71)), up = Hash(k, n, 72), side = k % 4 == 0 ? 1f : -1f, pick = Hash(k, n, 73);
                    // Most of them on the side that looks into the field.
                    if (n == 1 || n == 4) side = -side;
                    var p = a + run * on + out_ * (side * (Thick + 0.05f * (1f - up)));
                    float slope = (Land(p.x + run.x, p.y + run.y) - Land(p.x - run.x, p.y - run.y)) * 0.5f;
                    Lay(m, pick < 0.42f ? "rs-lilac" : pick < 0.66f ? "rs-violet" : pick < 0.88f ? "rs-gray" : "rs-olivepale", V(p.x, Mathf.Lerp(Land(p.x, p.y), TopAt(p.x, p.y) - 0.05f, up), p.y),
                        V(run.x, slope + 0.16f * (Hash(k, n, 74) - 0.5f), run.y).normalized, V(out_.x * side, 0f, out_.y * side), Mathf.Lerp(0.25f, 0.75f, Hash(k, n, 75)), Mathf.Lerp(0.05f, 0.11f, Hash(k, n, 76)), (Hash(k, n, 77) - 0.5f) * 0.5f, k);
                }
                for (var on = 0f; on < length - 0.3f; on += 0.6f)
                {
                    foreach (var side in new[] { -1f, 1f })
                    {
                        Vector3 At(float t) { var p = a + run * Mathf.Min(t, length) + out_ * (side * Thick); return V(p.x, TopAt(p.x, p.y) + 0.015f, p.y); }
                        m.Limb("rs-line", At(on), At(on + 0.62f), 0.024f, 0.024f, Vector3.zero, 5);
                    }
                    if (n != 1) continue;
                    Vector3 Mid(float t) { var p = a + run * Mathf.Min(t, length); return V(p.x, TopAt(p.x, p.y) + 0.05f, p.y); }
                    m.Limb("rs-lit", Mid(on), Mid(on + 0.7f), 0.13f, 0.12f, Vector3.zero, 7);
                }
            }
        }

        // ---- under his window ----

        void Terrace(ArtMesh m)
        {
            m.Zone("land");
            float bottom = Land(DeckWest, 0f) - 0.8f, x = (DeckWest + DeckEast) * 0.5f, z = (Near + DeckNorth) * 0.5f;
            m.Box("rs-stone", V(x, (Deck - 0.02f + bottom) * 0.5f, z), V(DeckEast - DeckWest, Deck - 0.02f - bottom, DeckNorth - Near));
            m.Board("rs-flag", V(x, Deck - 0.03f, z), V(DeckEast - DeckWest + 0.10f, 0.06f, DeckNorth - Near + 0.10f));
            // The low wall one leans on.
            m.Box("rs-plaster", V(x, Deck + 0.42f, DeckNorth - 0.10f), V(DeckEast - DeckWest, 0.84f, 0.20f));
            m.Box("rs-plaster", V(DeckWest + 0.10f, Deck + 0.42f, z), V(0.20f, 0.84f, DeckNorth - Near));
            m.Box("rs-plaster", V(DeckEast - 0.10f, Deck + 0.42f, (StairNorth + DeckNorth) * 0.5f), V(0.20f, 0.84f, DeckNorth - StairNorth));
            m.Board("rs-stone", V(x, Deck + 0.87f, DeckNorth - 0.10f), V(DeckEast - DeckWest + 0.10f, 0.07f, 0.32f));
            m.Board("rs-stone", V(DeckWest + 0.10f, Deck + 0.87f, z), V(0.32f, 0.07f, DeckNorth - Near));
            m.Board("rs-stone", V(DeckEast - 0.10f, Deck + 0.87f, (StairNorth + DeckNorth) * 0.5f), V(0.32f, 0.07f, DeckNorth - StairNorth));
            // Steps along the asylum's wall, down to where the land comes up to meet them.
            for (var k = 0; k < 16; k++)
            {
                float from = DeckEast + k * 0.35f, top = Deck - 0.5f * (from + 0.175f - DeckEast), foot = Land(from, -2.5f) - 0.4f;
                if (top < Land(from + 0.2f, -2.5f)) break;
                m.Box("rs-stone", V(from + 0.175f, (top + foot) * 0.5f, (StairSouth + StairNorth) * 0.5f), V(0.36f, top - foot, StairNorth - StairSouth));
            }
        }

        void Building(ArtMesh m)
        {
            m.Zone("land");
            const float x0 = -26f, x1 = 14f, Wall = 4.3f;
            var h = new PaintedHouses(m) { Sunk = 13.5f };
            var holes = new List<PaintedHouses.Hole>();
            // `x` runs from the right end of the front to its left: his window stands over the middle of the terrace.
            for (var k = 0; k < 11; k++)
            {
                var at = x1 - (k * 3.5f + 3.5f);
                holes.Add(new PaintedHouses.Hole { x = x1 - at - 0.55f, y = 1.0f, w = 1.10f, h = 1.75f, shutters = Mathf.Abs(at) > 1f });
            }
            h.Face(Asylum, V(x1, Deck, Near), Vector3.left, Vector3.forward, x1 - x0, Wall, holes, 531);
            h.Face(Asylum, V(x1, Deck, Near - 8f), Vector3.forward, Vector3.right, 8f, Wall, new List<PaintedHouses.Hole>(), 532);
            h.Face(Asylum, V(x0, Deck, Near), Vector3.back, Vector3.left, 8f, Wall, new List<PaintedHouses.Hole>(), 533);
            h.Face(Asylum, V(x0, Deck, Near - 8f), Vector3.right, Vector3.back, x1 - x0, Wall, new List<PaintedHouses.Hole>(), 534);
            foreach (var side in new[] { 0f, 1f })
            {
                var s = side;
                m.Grid("rs-tile", 60, 6, (u, v) => V(Mathf.Lerp(x0 - 0.4f, x1 + 0.4f, u), Deck + Wall + Mathf.Lerp(-0.12f, 2.1f, v), Near + 0.45f - (s < 0.5f ? Mathf.Lerp(0f, 4.45f, v) : 8.9f - Mathf.Lerp(0f, 4.45f, v))),
                    (u, v) => new Vector2(v * 4f, u * 40f), p => V(0f, 0.8f, s < 0.5f ? 0.5f : -0.5f), (u, v) => new Vector4((Noise(u * 50f, v * 4f, 9) - 0.5f) * 0.5f, 0f, 0f, 0f));
            }
            // The bars of his window, as his letter has them.
            for (var k = 0; k < 6; k++) m.Limb("rs-iron", V(-0.45f + 0.18f * k, Deck + 1.0f, Near + 0.06f), V(-0.45f + 0.18f * k, Deck + 2.75f, Near + 0.06f), 0.012f, 0.012f, Vector3.zero, 7);
            foreach (var y in new[] { 1.45f, 2.25f }) m.Limb("rs-iron", V(-0.58f, Deck + y, Near + 0.06f), V(0.58f, Deck + y, Near + 0.06f), 0.012f, 0.012f, Vector3.zero, 7);
        }

        // ---- the wheat ----

        protected override Rect? Field => new Rect(-12f, -1f, 48f, 47f);
        protected override ArtGrass.Colors FieldColors => new ArtGrass.Colors { deep = "#3e7246", leaf = "#4c9a52", light = "#a6cc6a", dry = "#dcd670", shine = "#ecf2c4" };

        protected override ArtGrass.Spot Grown(float x, float z)
        {
            var spot = new ArtGrass.Spot { height = Land(x, z) };
            if (!Within(x, z, 0.28f)) return spot;
            var edge = Smooth(0.28f, 0.9f, Mathf.Min(Mathf.Min(x - LeftAt(z), East - x), Mathf.Min(Far - z, z + 0.4f)));
            if (z < 1.4f) edge *= x > DeckWest - 0.3f && x < DeckEast + 0.3f ? Smooth(DeckNorth + 0.1f, DeckNorth + 0.7f, z) : x < 9f && x > 0f ? Smooth(StairNorth, StairNorth + 0.6f, z) : 1f;
            spot.tall = Mathf.Lerp(0.34f, 0.66f, Noise(x * 0.22f, z * 0.22f, 24)) * edge;
            // One narrow way through it, from the foot of the steps to the gate, where others have gone before.
            spot.tall *= Mathf.Lerp(0.30f, 1f, Smooth(0.25f, 0.75f, Mathf.Abs(x - PathAt(z))));
            // All of it leans to the right and uphill, as his strokes do.
            spot.lie = ArtGrass.Combed(x, z, Vector2.zero, 57) * 0.55f + W(0.62f, 0.20f);
            return spot;
        }

        static float PathAt(float z) => Mathf.Lerp(9.4f, GateAt, Mathf.InverseLerp(-1f, Far, z)) + 1.5f * Mathf.Sin(z * 0.13f) * Smooth(0f, 6f, z) * Smooth(Far, Far - 6f, z);

        // ---- the flowers, each where the canvas has it ----

        static readonly Vector2[] White = { W(160f, 850f), W(180f, 1010f), W(250f, 925f), W(620f, 1035f), W(740f, 935f), W(1405f, 860f), W(1445f, 1005f), W(1310f, 1110f), W(370f, 630f) };
        static readonly Vector2[] Red =
        {
            W(125f, 1110f), W(90f, 1115f), W(155f, 1135f), W(130f, 1155f), W(290f, 925f), W(350f, 1090f), W(325f, 1130f), W(402f, 1128f), W(445f, 1010f), W(452f, 1060f), W(490f, 1052f), W(437f, 1162f), W(690f, 1108f), W(662f, 1145f), W(718f, 1160f),
            W(765f, 1045f), W(780f, 1000f), W(800f, 985f), W(825f, 1005f), W(1040f, 830f), W(1095f, 812f), W(1120f, 868f), W(1068f, 795f), W(992f, 1108f), W(1075f, 1088f), W(1062f, 1132f), W(978f, 1158f), W(915f, 770f), W(570f, 885f), W(600f, 872f), W(562f, 915f),
            W(1235f, 660f), W(1255f, 690f), W(1285f, 675f), W(1305f, 655f), W(1350f, 668f), W(1318f, 630f), W(1265f, 715f), W(890f, 920f), W(700f, 780f), W(645f, 835f), W(820f, 485f), W(1165f, 470f), W(1222f, 420f),
        };
        static readonly Vector2[] Lilac = { W(845f, 1048f), W(900f, 1000f), W(918f, 1045f), W(822f, 1095f), W(878f, 1092f), W(1215f, 990f), W(1235f, 978f), W(1262f, 990f), W(1352f, 1040f), W(1210f, 1100f), W(1375f, 680f), W(1240f, 712f) };

        void Flowers(ArtMesh m)
        {
            m.Zone("soft flowers");
            var n = 0;
            void Umbel(Vector3 foot, float high, float big)
            {
                var head = foot + V(0.05f, high, 0.02f);
                m.Limb("rs-stem", foot, head, 0.007f, 0.005f, V(0.02f, 0f, 0f), 5);
                for (var k = 0; k < 15; k++)
                {
                    float a = k * 2.4f, r = big * Mathf.Sqrt((k + 0.4f) / 15f);
                    var at = head + V(Mathf.Cos(a) * r, 0.05f - 0.35f * r, Mathf.Sin(a) * r);
                    m.Limb("rs-stem", head - Vector3.up * 0.04f, at, 0.003f, 0.002f, Vector3.zero, 4);
                    m.Ball("rs-white", at + Vector3.up * 0.008f, V(0.027f, 0.012f, 0.021f), k + n, 0.2f, false, 5, 7);
                }
                n++;
            }
            void Iris(Vector3 foot, float high)
            {
                m.Limb("rs-stem", foot, foot + V(0.02f, high, 0f), 0.008f, 0.006f, V(0.02f, 0f, 0f), 5);
                var head = foot + V(0.02f, high, 0f);
                for (var k = 0; k < 3; k++)
                {
                    float a = k * 2.094f + n;
                    Vector3 o = V(Mathf.Cos(a), 0f, Mathf.Sin(a)), s = V(-o.z, 0f, o.x), b = V(Mathf.Cos(a + 1.05f), 0f, Mathf.Sin(a + 1.05f)), t = V(-b.z, 0f, b.x);
                    m.Grid("rs-iris", 4, 4, (u, v) => head + b * (0.030f * Mathf.Sin(v * 2.6f)) + t * ((u - 0.5f) * 0.05f * Mathf.Sin(Mathf.Lerp(0.4f, 2.8f, v))) + Vector3.up * (0.095f * v), (u, v) => new Vector2(v * 0.2f, u * 0.1f + k), p => b);
                    m.Grid("rs-irisdeep", 4, 4, (u, v) => head + o * (0.075f * v) + s * ((u - 0.5f) * 0.056f * Mathf.Sin(Mathf.Lerp(0.3f, 2.7f, v))) + Vector3.up * (0.02f * Mathf.Sin(v * 3.1f) - 0.075f * v * v), (u, v) => new Vector2(v * 0.2f, u * 0.1f + k), p => Vector3.up);
                }
                foreach (var side in new[] { -1f, 1f, 0.3f }) Blade(m, "rs-blade", foot + V(side * 0.03f, 0f, 0.02f), high * 0.85f, 0.016f, side * 1.7f, 0.3f, 0f);
                n++;
            }
            foreach (var c in White)
            {
                var at = Under(c.x, c.y);
                for (var k = 0; k < 4; k++)
                {
                    float x = at.x + (Hash(k, n, 81) - 0.5f) * 0.55f, z = at.z + (Hash(k, n, 82) - 0.5f) * 0.55f;
                    Umbel(V(x, Land(x, z), z), 0.66f + 0.22f * Hash(k, n, 83), 0.095f + 0.03f * Hash(k, n, 84));
                }
            }
            foreach (var c in Lilac) Iris(Under(c.x, c.y), 0.60f + 0.14f * Hash(n, 3, 85));
            for (var k = 0; k < ArtLevel.Of(70); k++)
            {
                float z = Mathf.Lerp(2f, 40f, Mathf.Pow(Hash(k, 1, 86), 1.5f)), x = Mathf.Lerp(LeftAt(z) + 0.9f, East - 2f, Hash(k, 2, 86));
                if (Mathf.Abs(x - PathAt(z)) < 0.7f) continue;
                if (k % 3 == 0) Iris(V(x, Land(x, z), z), 0.62f);
                else Umbel(V(x, Land(x, z), z), 0.70f, 0.08f);
            }
        }

        /// The dark tufts that stand up out of the wheat on the canvas, each a fan of long blades.
        static readonly Vector2[] Dark = { W(655f, 600f), W(850f, 700f), W(700f, 760f), W(470f, 880f), W(1230f, 940f), W(935f, 860f), W(1420f, 1120f), W(560f, 1140f), W(1300f, 760f), W(420f, 1130f), W(900f, 1090f) };

        void Poppies(ArtMesh m)
        {
            m.Zone("soft flowers");
            for (var d = 0; d < Dark.Length; d++)
            {
                var at = Under(Dark[d].x, Dark[d].y);
                for (var k = 0; k < 26; k++)
                {
                    float a = Hash(k, d, 101) * 6.2832f, r = 0.16f * Hash(k, d, 102), x = at.x + Mathf.Cos(a) * r, z = at.z + Mathf.Sin(a) * r;
                    Blade(m, "rs-tuft", V(x, Land(x, z), z), Mathf.Lerp(0.6f, 1.0f, Hash(k, d, 103)), 0.013f, a - 1.5708f, Mathf.Lerp(0.25f, 0.75f, Hash(k, d, 104)), 0f);
                }
            }
            void Poppy(Vector3 foot, float high, int n)
            {
                var head = foot + V(0.05f * (Hash(n, 1, 87) - 0.3f), high, 0.05f * (Hash(n, 2, 87) - 0.5f));
                m.Limb("rs-stem", foot, head, 0.005f, 0.004f, V(0.03f, 0f, 0f), 5);
                for (var k = 0; k < 4; k++)
                {
                    float a = k * 1.571f + n, wide = 0.066f + 0.014f * Hash(n, k, 88);
                    Vector3 o = V(Mathf.Cos(a), 0f, Mathf.Sin(a)), s = V(-o.z, 0f, o.x);
                    m.Grid(k % 2 == 0 ? "rs-poppy" : "rs-poppypale", 4, 3, (u, v) => head + o * (wide * v) + s * ((u - 0.5f) * 1.7f * wide * Mathf.Sin(Mathf.Lerp(0.5f, 2.3f, v))) + Vector3.up * (0.045f * v * v + 0.004f * (k % 2)), (u, v) => new Vector2(v * 0.15f, u * 0.15f + k), p => Vector3.up,
                        (u, v) => new Vector4((Hash(n, k, 89) - 0.5f) * 0.4f, 0f, 0f, 0f));
                }
                m.Ball("rs-iron", head + Vector3.up * 0.010f, V(0.010f, 0.012f, 0.010f), n, 0f, false, 5, 7);
            }
            var i = 0;
            foreach (var c in Red)
            {
                var at = Under(c.x, c.y);
                for (var k = 0; k < 2; k++, i++)
                {
                    float x = at.x + (Hash(i, 1, 90) - 0.5f) * 0.35f * k, z = at.z + (Hash(i, 2, 90) - 0.5f) * 0.35f * k;
                    Poppy(V(x, Land(x, z), z), 0.56f + 0.20f * Hash(i, 3, 90), i);
                }
            }
            for (var k = 0; k < ArtLevel.Of(260); k++, i++)
            {
                float z = Mathf.Lerp(1.2f, 42f, Mathf.Pow(Hash(k, 1, 91), 1.6f)), x = Mathf.Lerp(LeftAt(z) + 0.8f, East - 1.5f, Hash(k, 2, 91));
                if (Noise(x * 0.3f, z * 0.3f, 92) < 0.52f || Mathf.Abs(x - PathAt(z)) < 0.5f) continue;
                Poppy(V(x, Land(x, z), z), 0.52f + 0.2f * Hash(k, 3, 91), i);
            }
        }
    }
}
