using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Art
{
    /// The village, to be walked through. On the canvas it is a few dozen strokes seen from a hill; the streets,
    /// doors and yards between them are ours, built the way the south of France builds: thick walls with the
    /// windows set deep in them, wooden shutters, roofs of round tiles, lanes of stone.
    public sealed partial class StarryNight
    {
        /// An opening in a wall: where it is on the wall's face, in meters from the lower left corner.
        struct Hole
        {
            public float x, y, w, h;
            public bool door, arch, shutters, lit, bare;
        }

        static readonly string[] Plasters = { "sn-wall", "sn-wall-warm", "sn-wall", "sn-wall-green" };

        /// Lines on the ground where a wall stands: x, z of each end. Grass grows along them.
        readonly List<Vector4> edges = new List<Vector4>();
        const int Lanes = 3;

        static Vector3 Wobble(Vector3 p, float by) => new Vector3(
            Noise(p.x * 0.31f + p.y * 0.17f, p.z * 0.31f, 21) - 0.5f,
            (Noise(p.x * 0.27f, p.z * 0.27f + p.y * 0.13f, 22) - 0.5f) * 0.5f,
            Noise(p.z * 0.31f + p.y * 0.19f, p.x * 0.31f, 23) - 0.5f) * (2f * by);

        /// The middle of a lane at a place along it. They run north and south and none of them is straight.
        float Lane(int lane, float z)
        {
            var x = church.x + (lane - 1) * 27.5f;
            return x + 5f * Mathf.Sin(z * 0.05f + x);
        }

        /// The middle lane from the church's square to the far end of the village, for whoever leads a person along it.
        public Vector2 InLane(int lane, float fromChurch) => new Vector2(Lane(lane, church.z + fromChurch), church.z + fromChurch);

        void Village(ArtMesh m, ArtScene s)
        {
            var random = new System.Random(1889);
            float R(float from, float to) => Mathf.Lerp(from, to, (float)random.NextDouble());
            m.Warp = p => p + Wobble(p, 0.17f);
            var seed = 0;
            for (var lane = 0; lane < Lanes; lane++)
                for (var side = -1; side <= 1; side += 2)
                {
                    float last = float.NaN, front = 0f;
                    for (var z = church.z - 96f; z <= church.z + 52f; z += 12.6f)
                    {
                        float w = R(7.2f, 10.6f), d = R(5.6f, 7.4f), wall = R(3.1f, 5.9f), roof = R(1.9f, 3.1f), zz = z + R(-1f, 1f), back = R(0f, 0.8f);
                        int lit = random.Next(32), look = random.Next(Plasters.Length);
                        var skip = random.NextDouble() < 0.12;
                        var tilt = R(-5f, 5f);
                        var x = Lane(lane, zz) + side * (2.7f + d * 0.5f + back);
                        seed++;
                        if (skip || InVillage(x, zz) < 0.5f || Mathf.Abs(x - church.x) < 12.5f + d * 0.5f && zz > church.z - 31f && zz < church.z + 14f || FromPath(x, zz) < 3.2f + w * 0.5f)
                        {
                            last = float.NaN;
                            continue;
                        }
                        // The local z of a house points to +x when it is turned 90 degrees, so the lane is in front.
                        House(m, new Vector3(x, 0f, zz), 90f + tilt, w, d, wall, roof, R(-0.10f, 0.16f), lit, -side, Plasters[look], seed);
                        // A garden wall from the last house to this one, with a gap for a gate.
                        float edge = Lane(lane, zz) + side * 2.95f, start = zz - w * 0.5f - 0.1f;
                        if (!float.IsNaN(last) && start - last > 0.9f)
                        {
                            float gap = start - last > 2.6f ? 0.6f : 0f, half = (last + start) * 0.5f;
                            DryWall(m, new Vector2(front, last), new Vector2(Mathf.Lerp(front, edge, 0.5f), half - gap), 1.25f, 0.42f, seed * 3);
                            DryWall(m, new Vector2(Mathf.Lerp(front, edge, 0.5f), half + gap), new Vector2(edge, start), 1.25f, 0.42f, seed * 3 + 1);
                        }
                        last = zz + w * 0.5f + 0.1f;
                        front = edge;
                        // Behind it a yard, with a tree in most.
                        var yard = x + side * (d * 0.5f + 3.4f);
                        if (random.NextDouble() < 0.5 && FromPath(yard, zz) > 3f && new Vector2(yard - church.x, zz - church.z + 9f).magnitude > 17f)
                        {
                            if (random.NextDouble() < 0.3) Tongue(m, new Vector3(yard, 0f, zz), R(6.5f, 10f), 0.95f, 60 + seed);
                            else Olive(m, new Vector2(yard, zz + R(-2f, 2f)), R(0.95f, 1.25f), 800 + seed);
                        }
                    }
                }
            Church(m, s);
            Square(m);
            m.Warp = null;
            m.Tone = Vector4.zero;
        }

        // ---- a wall, its openings and what is in them ----

        static float Yaw(Vector3 along) => Mathf.Atan2(-along.z, along.x) * Mathf.Rad2Deg;

        /// One face of a wall as seen from outside, `corner` at its lower left on the ground, with openings that go
        /// `deep` into it: each has its four sides, what closes it, a frame, a sill and shutters.
        void Face(ArtMesh m, string look, Vector3 corner, Vector3 along, Vector3 out_, float width, float height, List<Hole> holes, float deep, float tone, int seed, float below = 1.3f, bool plinth = true)
        {
            Vector3 P(float x, float y, float inn = 0f) => corner + along * x + Vector3.up * y - out_ * inn;
            var yaw = Yaw(along);
            var plain = new Vector4(tone, 0f, 0f, 0f);
            // The face is cut where an opening begins and ends, and often enough between for a wall to bend.
            var xs = new List<float> { 0f, width };
            var ys = new List<float> { -below, height };
            foreach (var h in holes)
            {
                xs.Add(h.x); xs.Add(h.x + h.w);
                ys.Add(h.y); ys.Add(h.y + h.h);
            }
            Cut(xs, 1.5f);
            Cut(ys, 1.5f);
            m.Tone = plain;
            for (var i = 0; i + 1 < xs.Count; i++)
            for (var j = 0; j + 1 < ys.Count; j++)
            {
                float cx = (xs[i] + xs[i + 1]) * 0.5f, cy = (ys[j] + ys[j + 1]) * 0.5f;
                var open = false;
                foreach (var h in holes) open |= cx > h.x && cx < h.x + h.w && cy > h.y && cy < h.y + h.h;
                if (!open) m.Quad(look, P(xs[i], ys[j]), P(xs[i], ys[j + 1]), P(xs[i + 1], ys[j + 1]), P(xs[i + 1], ys[j]), P(cx, cy) + out_);
            }

            var n = 0;
            foreach (var h in holes)
            {
                n++;
                float x0 = h.x, x1 = h.x + h.w, y0 = h.y, y1 = h.y + h.h, mid = h.x + h.w * 0.5f;
                var heart = P(mid, h.y + h.h * 0.5f, deep * 0.5f);
                m.Tone = plain + new Vector4(-0.05f, 0f, 0f, 0f);
                var rise = h.arch ? h.w * 0.5f : 0f;
                m.Quad(look, P(x0, y0), P(x0, y1 - rise), P(x0, y1 - rise, deep), P(x0, y0, deep), heart);
                m.Quad(look, P(x1, y0), P(x1, y1 - rise), P(x1, y1 - rise, deep), P(x1, y0, deep), heart);
                m.Quad(look, P(x0, y0), P(x1, y0), P(x1, y0, deep), P(x0, y0, deep), heart);
                if (!h.arch) m.Quad(look, P(x0, y1), P(x1, y1), P(x1, y1, deep), P(x0, y1, deep), heart);
                else
                {
                    // The two corners above a round arch are wall, and the arch has a side of its own.
                    const int parts = 10;
                    for (var k = 0; k < parts; k++)
                    {
                        Vector2 A(int q) => new Vector2(mid - rise * Mathf.Cos(Mathf.PI * q / parts), y1 - rise + rise * Mathf.Sin(Mathf.PI * q / parts));
                        Vector2 a = A(k), b = A(k + 1);
                        m.Tone = plain;
                        m.Corner(look, P(k < parts / 2 ? x0 : x1, y1), P(a.x, a.y), P(b.x, b.y), P(mid, y1) + out_ * 9f);
                        m.Quad(look, P(a.x, a.y), P(b.x, b.y), P(b.x, b.y, deep), P(a.x, a.y, deep), heart);
                    }
                }
                m.Tone = h.door ? new Vector4((Hash(seed, n, 5) - 0.5f) * 0.3f, 0f, 0f, 0f) : Vector4.zero;
                m.Quad(h.door ? "sn-door" : h.lit ? "sn-window" : "sn-pane", P(x0, y0, deep), P(x0, y1, deep), P(x1, y1, deep), P(x1, y0, deep), heart);
                void Block(string of, float x, float y, float inn, float w, float t, float d) => m.Box(of, P(x, y, inn), new Vector3(w, t, d), yaw);
                if (h.door)
                {
                    // Boards, a rail across them, a lintel of one stone and a step worn low.
                    for (var k = 1; k < 5; k++) Block("sn-door", x0 + h.w * k / 5f, y0 + h.h * 0.5f, deep - 0.02f, 0.035f, h.h, 0.05f);
                    Block("sn-door", mid, y0 + h.h * 0.3f, deep - 0.035f, h.w, 0.11f, 0.06f);
                    Block("sn-door", mid, y0 + h.h * 0.74f, deep - 0.035f, h.w, 0.11f, 0.06f);
                    Block("sn-iron", x0 + h.w * 0.84f, y0 + h.h * 0.5f, deep - 0.08f, 0.05f, 0.14f, 0.06f);
                    if (!h.arch) Block("sn-stone", mid, y1 + 0.13f, 0.06f, h.w + 0.44f, 0.27f, 0.24f);
                    Block("sn-stone", mid, 0.02f, -0.26f, h.w + 0.5f, 0.2f, 0.62f);
                }
                else if (!h.bare)
                {
                    Block("sn-frame", mid, y0 + h.h * 0.5f, deep - 0.04f, 0.055f, h.h, 0.06f);
                    Block("sn-frame", mid, y0 + h.h * 0.58f, deep - 0.04f, h.w, 0.05f, 0.05f);
                    foreach (var x in new[] { x0 + 0.03f, x1 - 0.03f }) Block("sn-frame", x, y0 + h.h * 0.5f, deep - 0.04f, 0.06f, h.h, 0.07f);
                    Block("sn-stone", mid, y0 - 0.05f, -0.03f, h.w + 0.26f, 0.12f, 0.26f);
                    if (!h.arch) Block("sn-stone", mid, y1 + 0.09f, 0.05f, h.w + 0.3f, 0.19f, 0.16f);
                }
                if (h.shutters)
                    for (var side = -1; side <= 1; side += 2)
                    {
                        // Hung at the edge of the opening and swung back, none of them quite flat to the wall.
                        var swing = Mathf.Lerp(8f, 48f, Mathf.Pow(Hash(seed, n * 2 + side, 6), 2f)) * Mathf.Deg2Rad;
                        var way = along * (side * Mathf.Cos(swing)) + out_ * Mathf.Sin(swing);
                        var face = Vector3.Cross(way, Vector3.up).normalized;
                        if (Vector3.Dot(face, out_) < 0f) face = -face;
                        var wide = h.w * 0.5f;
                        var hinge = P(side < 0 ? x0 - 0.03f : x1 + 0.03f, y0 + h.h * 0.5f, -0.045f);
                        m.Tone = new Vector4((Hash(seed, n, 7) - 0.5f) * 0.3f, 0f, 0f, 0f);
                        m.Box("sn-shutter", hinge + way * (wide * 0.5f), new Vector3(wide, h.h + 0.06f, 0.045f), Yaw(way));
                        foreach (var at in new[] { -0.36f, 0f, 0.36f })
                            m.Box("sn-shutter", hinge + way * (wide * 0.5f) + face * 0.035f + Vector3.up * (at * h.h), new Vector3(wide * 0.94f, 0.09f, 0.03f), Yaw(way));
                    }
                if (h.lit) lamps.Add(new Lamp { at = P(mid, y0 + h.h * 0.4f, -0.8f), color = new Color(1.0f, 0.72f, 0.30f), reach = 8.5f });
            }

            // The foot of the wall is a course of rough stone that stands out from it, broken only by a door.
            if (!plinth) return;
            var from = 0f;
            void Foot(float a, float b)
            {
                for (var x = a; x < b - 0.05f;)
                {
                    var size = Mathf.Min(Mathf.Lerp(0.5f, 1.0f, Hash(seed, Mathf.RoundToInt(x * 10f), 8)), b - x);
                    var high = Mathf.Lerp(0.34f, 0.6f, Hash(seed, Mathf.RoundToInt(x * 10f), 9));
                    m.Tone = new Vector4((Hash(seed, Mathf.RoundToInt(x * 10f), 10) - 0.5f) * 0.36f, 0f, 0f, 0f);
                    m.Box("sn-stone", P(x + size * 0.5f, high * 0.5f - 0.3f, -0.02f), new Vector3(size - 0.02f, high + 0.6f, 0.16f), yaw);
                    x += size;
                }
            }
            foreach (var h in holes)
                if (h.door)
                {
                    Foot(from, h.x - 0.02f);
                    from = h.x + h.w + 0.02f;
                }
            Foot(from, width);
            edges.Add(new Vector4((P(0f, 0f) + out_ * 0.22f).x, (P(0f, 0f) + out_ * 0.22f).z, (P(width, 0f) + out_ * 0.22f).x, (P(width, 0f) + out_ * 0.22f).z));
        }

        /// Sorted, with no two the same and none further apart than `most`.
        static void Cut(List<float> at, float most)
        {
            at.Sort();
            for (var i = at.Count - 1; i > 0; i--)
                if (at[i] - at[i - 1] < 1e-3f) at.RemoveAt(i);
            for (var i = at.Count - 1; i > 0; i--)
            {
                float gap = at[i] - at[i - 1], start = at[i - 1];
                var parts = Mathf.CeilToInt(gap / most);
                for (var k = parts - 1; k > 0; k--) at.Insert(i, start + gap * k / parts);
            }
        }

        // ---- a roof ----

        /// One slope of a roof, from its eave (`e0` to `e1`) up to its ridge (`r0` to `r1`): courses of round tiles,
        /// each lying on the one below, over boards that are seen from under the eave.
        void Slope(ArtMesh m, string look, Vector3 e0, Vector3 e1, Vector3 r0, Vector3 r1, Vector3 outside, float tone, int seed, float tile = 0.32f)
        {
            Vector3 On(float u, float v) => Vector3.Lerp(Vector3.Lerp(e0, e1, u), Vector3.Lerp(r0, r1, u), v);
            float wide = (e1 - e0).magnitude, slope = ((r0 + r1) * 0.5f - (e0 + e1) * 0.5f).magnitude;
            var up = Vector3.Cross(e1 - e0, r0 - e0).normalized;
            if (Vector3.Dot(up, outside) < 0f) up = -up;
            int courses = Mathf.Max(2, Mathf.RoundToInt(slope / 0.44f)), tiles = Mathf.Max(3, Mathf.RoundToInt(wide / tile));
            m.Tone = new Vector4(tone - 0.2f, 0f, 0f, 0f);
            m.Grid(look, Mathf.Max(2, Mathf.CeilToInt(wide / 1.5f)), 2, On, (u, v) => new Vector2(v * slope, u * wide), p => outside);
            m.Grid("sn-door", Mathf.Max(2, Mathf.CeilToInt(wide / 1.5f)), 2, (u, v) => On(u, v) - up * 0.09f, (u, v) => new Vector2(u * wide, v * slope), p => -outside);
            for (var c = 0; c < courses; c++)
            {
                float v0 = c / (float)courses - (c == 0 ? 0.03f : 0f), v1 = Mathf.Min(1f, (c + 1.12f) / courses);
                var course = c;
                m.Grid(look, tiles * 2, 1,
                    (u, v) => On(u, Mathf.Lerp(v0, v1, v)) + up * (Mathf.Lerp(0.10f, 0.02f, v) + (Mathf.RoundToInt(u * tiles * 2) % 2 == 1 ? 0.075f : 0f) * (1f - 0.35f * v)
                        + 0.03f * (Hash(seed, Mathf.RoundToInt(u * tiles), course) - 0.5f)),
                    (u, v) => new Vector2(Mathf.Lerp(v0, v1, v) * slope + e0.x + course * 0.37f, u * wide + e0.z), p => outside,
                    (u, v) => new Vector4(tone + 0.42f * (Hash(seed, Mathf.RoundToInt(u * tiles * 2) / 2, course + 40) - 0.5f) - 0.06f * v, 0f, 0f, 0f));
            }
            // The board along the eave and the ends of the rafters under it.
            m.Tone = new Vector4(-0.05f, 0f, 0f, 0f);
            var way = (e1 - e0) / wide;
            var down = ((e0 + e1) * 0.5f - (r0 + r1) * 0.5f).normalized;
            for (var x = 0.35f; x < wide; x += 0.72f)
                m.Bar("sn-door", e0 + way * x - down * 0.7f - up * 0.15f, e0 + way * x - up * 0.15f + down * 0.03f, 0.11f);
        }

        // ---- a house ----

        void House(ArtMesh m, Vector3 at, float yaw, float w, float d, float wall, float roof, float tone, int lit, int front, string look, int seed, bool wing = true)
        {
            at.y = Ground(at.x, at.z);
            var turn = Quaternion.Euler(0f, yaw, 0f);
            Vector3 X = turn * Vector3.right, Z = turn * Vector3.forward;
            Vector3 L(float x, float y, float z) => at + X * x + Vector3.up * y + Z * z;
            m.Zone("land");
            const float over = 0.46f;
            float hw = w * 0.5f, hd = d * 0.5f, eave = wall - 0.1f;
            float Line(float z) => Mathf.Lerp(wall + roof, eave, Mathf.Abs(z) / (hd + over));
            var top = Line(hd) - 0.03f;
            int floors = wall > 4.7f ? 2 : 1, slots = Mathf.Max(2, Mathf.RoundToInt(w / 2.7f));

            for (var side = -1; side <= 1; side += 2)
            {
                var holes = new List<Hole>();
                for (var f = 0; f < floors; f++)
                for (var i = 0; i < slots; i++)
                {
                    var mid = (i + 0.5f) / slots * w;
                    if (side == front && f == 0 && i == slots / 2)
                    {
                        holes.Add(new Hole { x = mid - 0.52f, y = 0.1f, w = 1.04f, h = 2.08f, door = true, arch = Hash(seed, 1, 3) > 0.6f });
                        continue;
                    }
                    // Not every place for a window has one, least of all at the back.
                    if (Hash(seed, i + f * 5, side + 4) < (side == front ? 0.08f : 0.42f)) continue;
                    var on = (lit >> ((i + f * 2 + (side > 0 ? 2 : 0)) % 4) & 1) != 0 || Hash(seed, i + f * 5, side + 8) > 0.72f;
                    var h = new Hole { x = mid - 0.42f, y = 1.0f + f * 2.55f, w = 0.84f, h = f == 0 ? 1.2f : 1.05f, lit = on, shutters = Hash(seed, i + f * 5, side + 6) > 0.25f };
                    if (h.y + h.h < top - 0.3f) holes.Add(h);
                }
                Face(m, look, L(-hw, 0f, side * hd), X, Z * side, w, top, holes, 0.24f, tone, seed * 2 + (side > 0 ? 1 : 0));
            }
            for (var side = -1; side <= 1; side += 2)
            {
                var holes = new List<Hole>();
                if (Hash(seed, side + 2, 11) > 0.35f)
                    holes.Add(new Hole { x = hd - 0.36f, y = wall > 4.7f ? 3.5f : 1.15f, w = 0.72f, h = 0.95f, lit = (lit & 4) != 0 && side > 0, shutters = Hash(seed, side + 2, 12) > 0.5f });
                Face(m, look, L(side * hw, 0f, -hd), Z, X * side, d, top, holes, 0.24f, tone, seed * 2 + 71 + side);
                // The gable above it, up to the roof, with a small dark opening to the loft.
                m.Tone = new Vector4(tone, 0f, 0f, 0f);
                var s = side;
                m.Grid(look, 10, 3, (u, v) => { var z = (u - 0.5f) * d; return L(s * hw, Mathf.Lerp(top - 0.01f, Mathf.Max(Line(z) - 0.03f, top), v), z); },
                    (u, v) => new Vector2((u - 0.5f) * d + at.z, wall + v * roof), p => X * s);
                if (roof > 2.2f)
                {
                    m.Tone = Vector4.zero;
                    m.Box("sn-pane", L(s * (hw + 0.005f), wall + roof * 0.42f, 0f), new Vector3(0.06f, 0.55f, 0.42f), yaw);
                    m.Box("sn-stone", L(s * (hw + 0.03f), wall + roof * 0.42f - 0.33f, 0f), new Vector3(0.16f, 0.09f, 0.62f), yaw);
                    m.Box("sn-stone", L(s * (hw + 0.03f), wall + roof * 0.42f + 0.33f, 0f), new Vector3(0.13f, 0.12f, 0.6f), yaw);
                }
            }
            // Corners of cut stone, long and short by turns.
            for (var sx = -1; sx <= 1; sx += 2)
            for (var sz = -1; sz <= 1; sz += 2)
                for (var c = 0; c * 0.38f + 0.75f < top; c++)
                {
                    float a = c % 2 == 0 ? 0.52f : 0.3f, b = c % 2 == 0 ? 0.3f : 0.52f;
                    m.Tone = new Vector4((Hash(seed + c, sx + 3 * sz, 14) - 0.5f) * 0.3f + 0.06f, 0f, 0f, 0f);
                    m.Box("sn-stone", L(sx * (hw + 0.045f - a * 0.5f), 0.68f + c * 0.38f, sz * (hd + 0.045f - b * 0.5f)), new Vector3(a, 0.35f, b), yaw);
                }

            Vector3 r0 = L(-hw - over, wall + roof, 0f), r1 = L(hw + over, wall + roof, 0f);
            var shade = tone * 0.4f + (Hash(seed, 2, 4) - 0.5f) * 0.36f;
            for (var side = -1; side <= 1; side += 2)
            {
                Vector3 e0 = L(-hw - over, eave, side * (hd + over)), e1 = L(hw + over, eave, side * (hd + over));
                Slope(m, "sn-roof", e0, e1, r0, r1, Vector3.up + Z * (side * 0.6f), shade, seed * 3 + side);
                // Boards up the edges of the gables.
                m.Tone = new Vector4(-0.02f, 0f, 0f, 0f);
                m.Bar("sn-door", e0 - Vector3.up * 0.04f, r0 - Vector3.up * 0.04f, 0.17f);
                m.Bar("sn-door", e1 - Vector3.up * 0.04f, r1 - Vector3.up * 0.04f, 0.17f);
            }
            // Round tiles along the ridge.
            for (var x = 0f; x < w + over * 2f - 0.1f; x += 0.45f)
            {
                m.Tone = new Vector4(shade + (Hash(seed, Mathf.RoundToInt(x * 10f), 15) - 0.5f) * 0.4f, 0f, 0f, 0f);
                m.Limb("sn-roof", r0 + X * x + Vector3.up * 0.06f, r0 + X * Mathf.Min(x + 0.5f, w + over * 2f) + Vector3.up * 0.045f, 0.17f, 0.14f, Vector3.zero, 8);
            }
            m.Perches.Add((r0 + r1) * 0.5f + Vector3.up * 0.2f);

            // A chimney through the roof: a stack, a cap that stands out, two pots.
            var stack = L(w * 0.27f * (Hash(seed, 3, 4) > 0.5f ? 1f : -1f), 0f, d * 0.12f);
            float foot = Line(d * 0.12f) - 0.5f, tall = 1.55f + Hash(seed, 4, 4) * 0.6f;
            m.Tone = new Vector4(tone - 0.02f, 0f, 0f, 0f);
            m.Box(look, stack + Vector3.up * (foot + tall * 0.5f), new Vector3(0.62f, tall, 0.5f), yaw);
            m.Tone = new Vector4(0.05f, 0f, 0f, 0f);
            m.Box("sn-stone", stack + Vector3.up * (foot + tall + 0.05f), new Vector3(0.82f, 0.13f, 0.7f), yaw);
            for (var i = -1; i <= 1; i += 2)
                m.Turned("sn-roof", stack + X * (0.16f * i) + Vector3.up * (foot + tall + 0.1f), new[] { new Vector2(0.11f, 0f), new Vector2(0.085f, 0.32f), new Vector2(0.11f, 0.36f), new Vector2(0.06f, 0.36f), new Vector2(0.06f, 0.2f) }, 9);

            if (!wing) return;
            // Many have a lower part built on later, at one end or the other.
            if (Hash(seed, 5, 4) > 0.45f)
            {
                var end = Hash(seed, 6, 4) > 0.5f ? 1f : -1f;
                float ww = Mathf.Lerp(2.2f, 3.2f, Hash(seed, 7, 4)), high = Mathf.Min(wall - 0.7f, 2.75f), dd = d * 0.72f;
                var c = L(end * (hw + ww * 0.5f - 0.05f), 0f, -front * (d - dd) * 0.5f);
                Vector3 K(float x, float y, float z) => c + X * x + Vector3.up * y + Z * z;
                var holes = new List<Hole> { new Hole { x = ww * 0.5f - 0.5f, y = 0.1f, w = 1f, h = 1.9f, door = true } };
                var none = new List<Hole>();
                Face(m, look, K(-ww * 0.5f, 0f, front * dd * 0.5f), X, Z * front, ww, high, holes, 0.2f, tone - 0.04f, seed + 300);
                Face(m, look, K(-ww * 0.5f, 0f, -front * dd * 0.5f), X, Z * -front, ww, high, none, 0.2f, tone - 0.04f, seed + 301);
                Face(m, look, K(end * ww * 0.5f, 0f, -dd * 0.5f), Z, X * end, dd, high, none, 0.2f, tone - 0.04f, seed + 302);
                // One slope, down from the house's wall.
                Vector3 b0 = K(end * (ww * 0.5f + 0.3f), high - 0.08f, -dd * 0.5f - 0.3f), b1 = K(end * (ww * 0.5f + 0.3f), high - 0.08f, dd * 0.5f + 0.3f);
                Vector3 h0 = K(-end * ww * 0.5f, high + 0.85f, -dd * 0.5f - 0.3f), h1 = K(-end * ww * 0.5f, high + 0.85f, dd * 0.5f + 0.3f);
                Slope(m, "sn-roof", b0, b1, h0, h1, Vector3.up + X * (end * 0.4f), shade + 0.05f, seed + 303);
                m.Tone = new Vector4(tone - 0.04f, 0f, 0f, 0f);
                for (var z = -1; z <= 1; z += 2)
                    m.Corner(look, K(end * ww * 0.5f, high - 0.02f, z * dd * 0.5f), K(-end * ww * 0.5f, high - 0.02f, z * dd * 0.5f), K(-end * ww * 0.5f, high + 0.8f, z * dd * 0.5f), K(0f, high, z * dd * 4f));
            }

            // What people leave by the door.
            var by = Hash(seed, 8, 4);
            var spot = L(w * 0.5f - 0.75f, 0f, front * (hd + 0.45f));
            spot.y = Ground(spot.x, spot.z);
            if (by < 0.3f) Barrel(m, spot, seed);
            else if (by < 0.6f)
            {
                // Split wood, stacked against the wall.
                for (var row = 0; row < 5; row++)
                for (var k = 0; k < 9 - row % 2; k++)
                {
                    m.Tone = new Vector4((Hash(seed, row * 11 + k, 16) - 0.5f) * 0.6f + 0.1f, 0f, 0f, 0f);
                    var p = spot - X * (k * 0.17f + (row % 2) * 0.085f) + Vector3.up * (0.07f + row * 0.15f);
                    m.Bar("sn-door", p - Z * (front * 0.24f), p + Z * (front * (0.2f + 0.05f * Hash(seed, row * 11 + k, 17))), 0.14f);
                }
            }
            else if (by < 0.85f)
            {
                m.Tone = new Vector4(0.1f, 0f, 0f, 0f);
                m.Box("sn-stone", spot - X * 0.5f + Vector3.up * 0.42f, new Vector3(1.5f, 0.12f, 0.42f), yaw);
                m.Box("sn-stone", spot - X * 1.05f + Vector3.up * 0.18f, new Vector3(0.24f, 0.4f, 0.36f), yaw);
                m.Box("sn-stone", spot + X * 0.05f + Vector3.up * 0.18f, new Vector3(0.24f, 0.4f, 0.36f), yaw);
            }
            // A pot with something growing in it on the other side.
            if (Hash(seed, 9, 4) > 0.4f)
            {
                var pot = L(-w * 0.5f + 0.6f, 0f, front * (hd + 0.42f));
                pot.y = Ground(pot.x, pot.z);
                m.Tone = new Vector4(0.1f, 0f, 0f, 0f);
                m.Turned("sn-pot", pot, new[] { new Vector2(0.15f, 0f), new Vector2(0.25f, 0.34f), new Vector2(0.29f, 0.36f), new Vector2(0.29f, 0.42f), new Vector2(0.22f, 0.42f), new Vector2(0f, 0.38f) }, 11);
                m.Zone("soft grass");
                for (var k = 0; k < 12; k++)
                {
                    var a = k * 2.4f;
                    var way = new Vector3(Mathf.Cos(a), 1.3f, Mathf.Sin(a));
                    Flame(m, "sn-bush", pot + Vector3.up * 0.36f + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.08f, way, Vector3.up, 0.42f + 0.2f * Hash(seed, k, 18), 0.06f, 0f, 0.3f, 0.12f, seed * 17 + k, 5, 5);
                }
                m.Zone("land");
            }
            m.Tone = Vector4.zero;
        }

        void Barrel(ArtMesh m, Vector3 foot, int seed)
        {
            m.Tone = new Vector4((Hash(seed, 1, 19) - 0.5f) * 0.2f + 0.08f, 0f, 0f, 0f);
            m.Turned("sn-door", foot, new[] { new Vector2(0.24f, 0f), new Vector2(0.30f, 0.25f), new Vector2(0.32f, 0.45f), new Vector2(0.30f, 0.65f), new Vector2(0.25f, 0.9f), new Vector2(0.22f, 0.9f), new Vector2(0.22f, 0.86f), new Vector2(0f, 0.86f) }, 14);
            m.Tone = Vector4.zero;
            foreach (var y in new[] { 0.16f, 0.68f })
                m.Turned("sn-iron", foot, new[] { new Vector2(0.298f, y), new Vector2(0.312f, y), new Vector2(0.318f, y + 0.05f), new Vector2(0.298f, y + 0.05f) }, 14);
        }

        // ---- the church ----

        void Church(ArtMesh m, ArtScene s)
        {
            var foot = new Vector3(church.x, Ground(church.x, church.z), church.z);
            m.Zone("land");
            const string look = "sn-church";
            const float tone = 0.1f;
            // The nave runs south from the tower: tall round-headed windows between buttresses.
            float half = 4.25f, north = -1.9f, south = -18.9f, wall = 7f, ridge = 12.6f, over = 0.5f;
            var long_ = north - south;
            for (var side = -1; side <= 1; side += 2)
            {
                var holes = new List<Hole>();
                for (var i = 0; i < 4; i++) holes.Add(new Hole { x = (i + 0.5f) / 4f * long_ - 0.6f, y = 2.4f, w = 1.2f, h = 3.5f, arch = true, bare = true });
                Face(m, look, foot + new Vector3(side * half, 0f, south), Vector3.forward, Vector3.right * side, long_, wall, holes, 0.55f, tone, 900 + side);
                for (var i = 0; i <= 4; i++)
                {
                    var z = south + i / 4f * long_ + (i == 0 ? 0.35f : i == 4 ? -0.35f : 0f);
                    m.Tone = new Vector4(0.14f, 0f, 0f, 0f);
                    m.Box(look, foot + new Vector3(side * (half + 0.5f), 1.4f, z), new Vector3(1.1f, 4.2f, 0.75f));
                    m.Box("sn-stone", foot + new Vector3(side * (half + 0.52f), 3.58f, z), new Vector3(1.2f, 0.16f, 0.87f));
                    m.Box(look, foot + new Vector3(side * (half + 0.3f), 4.6f, z), new Vector3(0.7f, 2.2f, 0.62f));
                    m.Box("sn-stone", foot + new Vector3(side * (half + 0.3f), 5.76f, z), new Vector3(0.82f, 0.16f, 0.74f));
                }
                // The bars that hold the glass.
                foreach (var h in holes)
                    for (var k = 0; k < 6; k++)
                        m.Box("sn-iron", foot + new Vector3(side * (half - 0.5f), h.y + 0.35f + k * 0.55f, south + h.x + 0.6f), new Vector3(0.04f, 0.04f, 1.2f));
                m.Tone = new Vector4(0.12f, 0f, 0f, 0f);
                m.Box("sn-stone", foot + new Vector3(side * (half + 0.1f), wall - 0.18f, (north + south) * 0.5f), new Vector3(0.34f, 0.3f, long_ + 0.2f));
                Slope(m, "sn-roof", foot + new Vector3(side * (half + over), wall - 0.15f, south - over), foot + new Vector3(side * (half + over), wall - 0.15f, north + 0.1f),
                    foot + new Vector3(0f, ridge, south - over), foot + new Vector3(0f, ridge, north + 0.1f), new Vector3(side * 0.9f, 1f, 0f), 0.02f, 950 + side, 0.36f);
            }
            for (var end = -1; end <= 1; end += 2)
            {
                var z = end < 0 ? south : north;
                var none = new List<Hole>();
                Face(m, look, foot + new Vector3(-half, 0f, z), Vector3.right, Vector3.forward * end, half * 2f, wall + 0.3f, none, 0.3f, tone, 960 + end);
                m.Tone = new Vector4(tone, 0f, 0f, 0f);
                m.Grid(look, 12, 4, (u, v) => { var x = (u - 0.5f) * half * 2f; return foot + new Vector3(x, Mathf.Lerp(wall + 0.29f, Mathf.Max(wall + 0.3f, Mathf.Lerp(ridge, wall - 0.15f, Mathf.Abs(x) / (half + over)) - 0.04f), v), z); },
                    (u, v) => new Vector2((u - 0.5f) * half * 2f, wall + v * 5f), p => Vector3.forward * end);
            }
            // The round end of it, lower, with a roof like half a cone.
            var apse = foot + new Vector3(0f, 0f, south);
            m.Tone = new Vector4(tone, 0f, 0f, 0f);
            m.Turned(look, apse, new[] { new Vector2(3.3f, -1f), new Vector2(3.3f, 1.6f), new Vector2(3.3f, 3.6f), new Vector2(3.3f, 5.3f) }, 28);
            m.Turned("sn-stone", apse, new[] { new Vector2(3.3f, 5.1f), new Vector2(3.55f, 5.2f), new Vector2(3.55f, 5.42f), new Vector2(3.2f, 5.42f) }, 28);
            m.Turned("sn-stone", apse, new[] { new Vector2(3.42f, -1f), new Vector2(3.42f, 0.5f), new Vector2(3.28f, 0.6f) }, 28);
            m.Tone = new Vector4(-0.04f, 0f, 0f, 0f);
            for (var c = 0; c < 9; c++)
                m.Turned("sn-roof", apse, new[] { new Vector2(3.75f * (1f - c / 9f), 5.42f + 2.9f * c / 9f), new Vector2(3.75f * (1f - c / 9f) + 0.02f, 5.52f + 2.9f * c / 9f), new Vector2(3.75f * (1f - (c + 1.1f) / 9f), 5.44f + 2.9f * (c + 1.1f) / 9f) }, 28);
            for (var i = 0; i < 5; i++)
            {
                var a = (-150f + i * 30f) * Mathf.Deg2Rad;
                var out_ = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                m.Tone = Vector4.zero;
                m.Box("sn-pane", apse + out_ * 3.28f + Vector3.up * 3.1f, new Vector3(0.7f, 1.7f, 0.12f), Yaw(Vector3.Cross(Vector3.up, out_)));
                m.Box("sn-stone", apse + out_ * 3.34f + Vector3.up * 2.18f, new Vector3(1f, 0.14f, 0.3f), Yaw(Vector3.Cross(Vector3.up, out_)));
                m.Box("sn-stone", apse + out_ * 3.34f + Vector3.up * 4.02f, new Vector3(0.96f, 0.16f, 0.24f), Yaw(Vector3.Cross(Vector3.up, out_)));
            }

            // The tower where the canvas has it: a door to the west, bands of stone, a belfry open on four sides.
            float side_ = 2.15f, tall = 13f, spire = s.Layout("steeple_height") - tall;
            foreach (var out_ in new[] { Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
            {
                var along = Vector3.Cross(Vector3.up, out_);
                var holes = new List<Hole> { new Hole { x = side_ - 0.62f, y = 9.4f, w = 1.24f, h = 2.7f, arch = true, bare = true } };
                if (out_ == Vector3.left) holes.Add(new Hole { x = side_ - 0.8f, y = 0.1f, w = 1.6f, h = 3.1f, arch = true, door = true });
                if (out_ == Vector3.left || out_ == Vector3.forward) holes.Add(new Hole { x = side_ - 0.3f, y = 5.7f, w = 0.6f, h = 1.5f, arch = true, bare = true });
                var corner = foot + out_ * side_ - along * side_;
                Face(m, look, corner, along, out_, side_ * 2f, tall, holes, 0.6f, 0.14f, 970);
                for (var k = 0; k < 6; k++)
                {
                    m.Tone = new Vector4(0.1f, 0f, 0f, 0f);
                    var y = 9.62f + k * 0.38f;
                    m.Bar("sn-door", corner + along * (side_ - 0.6f) + Vector3.up * y - out_ * 0.25f, corner + along * (side_ + 0.6f) + Vector3.up * y - out_ * 0.25f, 0.12f);
                }
            }
            m.Tone = new Vector4(0.2f, 0f, 0f, 0f);
            foreach (var y in new[] { 4.75f, 8.8f }) m.Box("sn-stone", foot + Vector3.up * y, new Vector3(side_ * 2f + 0.3f, 0.24f, side_ * 2f + 0.3f));
            m.Box("sn-stone", foot + Vector3.up * (tall - 0.12f), new Vector3(side_ * 2f + 0.36f, 0.22f, side_ * 2f + 0.36f));
            m.Box("sn-stone", foot + Vector3.up * (tall + 0.1f), new Vector3(side_ * 2f + 0.62f, 0.26f, side_ * 2f + 0.62f));
            for (var sx = -1; sx <= 1; sx += 2)
            for (var sz = -1; sz <= 1; sz += 2)
            {
                var corner = foot + new Vector3(sx * side_, 0f, sz * side_);
                for (var c = 0; c * 0.5f + 0.7f < tall - 0.3f; c++)
                {
                    float a = c % 2 == 0 ? 0.72f : 0.42f, b = c % 2 == 0 ? 0.42f : 0.72f;
                    m.Tone = new Vector4((Hash(c, sx + 3 * sz, 24) - 0.5f) * 0.26f + 0.12f, 0f, 0f, 0f);
                    m.Box("sn-stone", corner + new Vector3(sx * (0.06f - a * 0.5f), 0.72f + c * 0.5f, sz * (0.06f - b * 0.5f)), new Vector3(a, 0.47f, b));
                }
                // A small pinnacle on each corner of the tower.
                m.Tone = new Vector4(0.16f, 0f, 0f, 0f);
                m.Turned("sn-stone", corner + new Vector3(-sx * 0.12f, tall + 0.2f, -sz * 0.12f), new[] { new Vector2(0.24f, 0f), new Vector2(0.24f, 0.7f), new Vector2(0.3f, 0.75f), new Vector2(0.3f, 0.85f), new Vector2(0f, 1.9f) }, 8);
            }
            // The needle of a spire he gave it, with thin bands to its tip.
            float Wide(float t) => side_ * 0.84f * (1f - t) + 0.05f;
            for (var i = 0; i < 4; i++)
            {
                var out_ = Quaternion.Euler(0f, i * 90f, 0f) * Vector3.forward;
                var along = Vector3.Cross(Vector3.up, out_);
                m.Tone = new Vector4(0.12f, 0f, 0f, 0f);
                m.Grid(look, 2, 14, (u, v) => foot + Vector3.up * (tall + 0.2f + v * spire) + (out_ + along * (u * 2f - 1f)) * Wide(v),
                    (u, v) => new Vector2(v * spire, (u * 2f - 1f) * Wide(v) + i * 1.7f), p => out_ + Vector3.up * 0.1f);
            }
            foreach (var t in new[] { 0.24f, 0.5f, 0.74f })
                m.Box("sn-stone", foot + Vector3.up * (tall + 0.2f + t * spire), new Vector3(Wide(t) * 2f + 0.16f, 0.16f, Wide(t) * 2f + 0.16f));
            m.Tone = Vector4.zero;
            var tip = foot + Vector3.up * (tall + spire + 0.1f);
            m.Bar("sn-iron", tip, tip + Vector3.up * 1.25f, 0.07f);
            m.Bar("sn-iron", tip + new Vector3(0f, 0.85f, -0.35f), tip + new Vector3(0f, 0.85f, 0.35f), 0.07f);
            m.Perches.Add(foot + new Vector3(0f, ridge + 0.05f, -9f));
        }

        // ---- the square and the lanes ----

        void Square(ArtMesh m)
        {
            // A well by the church, with its little roof.
            var at = new Vector3(church.x - 8.5f, 0f, church.z + 9.5f);
            at.y = Ground(at.x, at.z);
            m.Zone("land");
            m.Tone = new Vector4(0.06f, 0f, 0f, 0f);
            m.Turned("sn-stone", at, new[] { new Vector2(1.05f, -0.5f), new Vector2(1.0f, 0.4f), new Vector2(0.97f, 0.8f), new Vector2(1.1f, 0.83f), new Vector2(1.1f, 0.98f), new Vector2(0.72f, 0.98f) }, 18);
            m.Turned("sn-stone", at, new[] { new Vector2(0.72f, -0.5f), new Vector2(0.72f, 0.98f) }, 18, true);
            m.Tone = new Vector4(-0.1f, 0f, 0f, 0f);
            m.Turned("sn-pane", at, new[] { new Vector2(0.73f, 0.12f), new Vector2(0f, 0.12f) }, 18);
            m.Tone = Vector4.zero;
            for (var side = -1; side <= 1; side += 2) m.Bar("sn-door", at + new Vector3(side * 0.88f, 0.9f, 0f), at + new Vector3(side * 0.88f, 2.35f, 0f), 0.15f);
            m.Bar("sn-door", at + new Vector3(-1f, 1.95f, 0f), at + new Vector3(1f, 1.95f, 0f), 0.16f);
            m.Bar("sn-iron", at + new Vector3(0f, 1.9f, 0f), at + new Vector3(0f, 1.28f, 0f), 0.025f);
            m.Turned("sn-door", at + Vector3.up * 1.0f, new[] { new Vector2(0.12f, 0f), new Vector2(0.16f, 0.28f), new Vector2(0.13f, 0.28f), new Vector2(0.11f, 0.06f), new Vector2(0f, 0.06f) }, 10);
            for (var side = -1; side <= 1; side += 2)
                Slope(m, "sn-roof", at + new Vector3(-1.3f, 2.3f, side * 0.95f), at + new Vector3(1.3f, 2.3f, side * 0.95f), at + new Vector3(-1.3f, 3.0f, 0f), at + new Vector3(1.3f, 3.0f, 0f), new Vector3(0f, 1f, side * 0.7f), 0.05f, 990 + side, 0.26f);
            Olive(m, new Vector2(church.x - 9.5f, church.z + 1.5f), 1.25f, 880);
            Olive(m, new Vector2(church.x + 9.5f, church.z - 5f), 1.3f, 881);
            m.Zone("land");
            foreach (var spot in new[] { new Vector2(church.x - 7.2f, church.z + 1.5f), new Vector2(church.x + 7.2f, church.z - 5f) })
            {
                var y = Ground(spot.x, spot.y);
                m.Tone = new Vector4(0.12f, 0f, 0f, 0f);
                m.Box("sn-stone", new Vector3(spot.x, y + 0.42f, spot.y), new Vector3(0.45f, 0.12f, 1.7f));
                foreach (var z in new[] { -0.6f, 0.6f }) m.Box("sn-stone", new Vector3(spot.x, y + 0.18f, spot.y + z), new Vector3(0.38f, 0.4f, 0.24f));
            }
            m.Tone = Vector4.zero;
        }

        /// Stones underfoot in the lanes and around the church, each a low dome that takes the light by itself.
        /// How wide one stone and its gap are, and how far from the middle of a lane the stones go.
        const float Across = 0.246f, Paved = Across * 7.5f;

        void Cobbles(ArtMesh m)
        {
            m.Zone("soft cobbles");
            const float Along = 0.232f;
            // Laid by hand in rows: no two the same size, none quite square to its neighbor, and hardly a finger between.
            void Stone(float x, float z, float turn, int h, bool plain)
            {
                float a = Hash(h, 1, 25), b = Hash(h, 2, 25), c = Hash(h, 3, 25), d = Hash(h, 4, 25);
                x += (b - 0.5f) * 0.022f;
                z += (c - 0.5f) * 0.022f;
                m.Sett("sn-cobble", new Vector3(x, Ground(x, z) - 0.006f, z), new Vector2(Across * Mathf.Lerp(0.455f, 0.505f, a), Along * Mathf.Lerp(0.45f, 0.505f, d)),
                    Mathf.Lerp(0.034f, 0.056f, c), turn + (b - 0.5f) * 0.16f, a * 0.9f - 0.45f + (d > 0.7f ? 1.57f : 0f), (a - 0.5f) * 0.50f, plain);
            }
            var n = 0;
            for (var lane = 0; lane < Lanes; lane++)
            {
                var row = 0;
                for (var z = church.z - 92f; z < church.z + 50f; z += Along, row++)
                {
                    var x = Lane(lane, z);
                    if (InVillage(x, z) < 0.55f) continue;
                    // The rows lie square to the way the lane goes.
                    var lean = (Lane(lane, z + 0.5f) - x) / 0.5f;
                    var turn = -Mathf.Atan(lean);
                    for (var k = -7; k <= 7; k++)
                    {
                        n++;
                        var over = (k + (row & 1) * 0.5f) * Across;
                        float at = x + over, back = z - over * lean;
                        if (Mathf.Abs(k) == 7 && Hash(n, 5, 25) < 0.5f || InChurch(at, back, 1.2f)) continue;
                        if (!ArtLevel.Light || Mathf.Abs(k) < 5) Stone(at, back, turn, n, ArtLevel.Light || Mathf.Abs(k) > 4);
                    }
                }
            }
            for (var i = 0; i < 90; i++)
            for (var j = 0; j < 164; j++)
            {
                n++;
                float x = church.x - 11f + (i + (j & 1) * 0.5f) * Across, z = church.z - 25f + j * Along, dx = (x - church.x) / 11f, dz = (z - church.z + 6f) / 19f;
                if (dx * dx + dz * dz > 1f - 0.12f * Hash(n, 5, 25) || InChurch(x, z, 0.06f) || Mathf.Abs(x - Lane(1, z)) < Across * 7.4f) continue;
                Stone(x, z, 0f, n, ArtLevel.Light);
            }
        }

        bool InChurch(float x, float z, float room) =>
            Mathf.Abs(x - church.x) < (z > church.z - 1.7f ? 2.2f : 4.3f) + room && z < church.z + 2.2f + room && z > church.z - 22.2f - room;

        // ---- the asylum ----

        /// The asylum he looked out from, behind the person: a long plain building with one lit window.
        void Asylum(ArtMesh m, ArtScene s)
        {
            var window = s.At("his-window");
            float length = 64f, depth = 12f, wall = 9.6f, roof = 3.4f;
            var at = new Vector3(window.x - depth * 0.5f - 0.05f, 0f, window.z + 5.6f + 6f);
            at.y = Ground(window.x, window.z);
            m.Zone("land");
            m.Warp = p => p + Wobble(p, 0.12f);
            float hx = depth * 0.5f, hz = length * 0.5f;
            List<Hole> Rows(float wide, int many, bool east)
            {
                var holes = new List<Hole>();
                for (var f = 0; f < 2; f++)
                for (var i = 0; i < many; i++)
                {
                    var mid = (i + 0.5f) / many * wide;
                    // His is on the upper floor, and it alone is lit.
                    var his = east && f == 1 && Mathf.Abs(at.z - hz + mid - window.z) < wide / many * 0.5f;
                    var door = east && f == 0 && i == many / 2;
                    if (door) holes.Add(new Hole { x = mid - 0.8f, y = 0.1f, w = 1.6f, h = 3f, door = true, arch = true });
                    else holes.Add(new Hole { x = mid - 0.58f, y = 1.45f + f * 4.2f, w = 1.16f, h = 1.95f, lit = his, bare = true });
                }
                return holes;
            }
            for (var side = -1; side <= 1; side += 2)
            {
                var holes = Rows(length, 11, side > 0);
                var corner = at + new Vector3(side * hx, 0f, -hz);
                Face(m, "sn-church", corner, Vector3.forward, Vector3.right * side, length, wall, holes, 0.42f, 0.08f, 1200 + side, 3f);
                foreach (var h in holes)
                {
                    if (h.door) continue;
                    // The bars he looked through, and the stone each window sits on.
                    for (var bar = 0; bar < 4; bar++) m.Box("sn-iron", corner + new Vector3(-side * 0.16f, h.y + h.h * 0.5f, h.x + (bar + 0.5f) / 4f * h.w), new Vector3(0.035f, h.h, 0.035f));
                    m.Box("sn-iron", corner + new Vector3(-side * 0.16f, h.y + h.h * 0.5f, h.x + h.w * 0.5f), new Vector3(0.035f, 0.035f, h.w));
                    m.Tone = new Vector4(0.1f, 0f, 0f, 0f);
                    m.Box("sn-stone", corner + new Vector3(side * 0.06f, h.y - 0.07f, h.x + h.w * 0.5f), new Vector3(0.34f, 0.14f, h.w + 0.3f));
                    m.Tone = Vector4.zero;
                }
                m.Tone = new Vector4(0.12f, 0f, 0f, 0f);
                m.Box("sn-stone", corner + new Vector3(side * 0.05f, 4.75f, hz), new Vector3(0.22f, 0.2f, length + 0.2f));
                m.Box("sn-stone", corner + new Vector3(side * 0.12f, wall - 0.16f, hz), new Vector3(0.4f, 0.3f, length + 0.4f));
                Slope(m, "sn-roof", at + new Vector3(side * (hx + 0.55f), wall - 0.12f, -hz - 0.55f), at + new Vector3(side * (hx + 0.55f), wall - 0.12f, hz + 0.55f),
                    at + new Vector3(0f, wall + roof, -hz + 4.5f), at + new Vector3(0f, wall + roof, hz - 4.5f), new Vector3(side * 0.6f, 1f, 0f), 0.08f, 1210 + side, 0.36f);
            }
            for (var end = -1; end <= 1; end += 2)
            {
                Face(m, "sn-church", at + new Vector3(-hx, 0f, end * hz), Vector3.right, Vector3.forward * end, depth, wall, Rows(depth, 3, false), 0.42f, 0.08f, 1220 + end, 3f);
                var peak = at + new Vector3(0f, wall + roof, end * (hz - 4.5f));
                Slope(m, "sn-roof", at + new Vector3(-hx - 0.55f, wall - 0.12f, end * (hz + 0.55f)), at + new Vector3(hx + 0.55f, wall - 0.12f, end * (hz + 0.55f)),
                    peak - Vector3.right * 0.05f, peak + Vector3.right * 0.05f, new Vector3(0f, 1f, end * 0.6f), 0.08f, 1230 + end, 0.36f);
            }
            for (var i = -2; i <= 2; i++)
            {
                m.Tone = new Vector4(0.06f, 0f, 0f, 0f);
                m.Box("sn-church", at + new Vector3(1.2f, wall + roof - 0.1f, i * 11.5f), new Vector3(0.8f, 2.6f, 1.3f));
                m.Box("sn-stone", at + new Vector3(1.2f, wall + roof + 1.25f, i * 11.5f), new Vector3(1f, 0.16f, 1.5f));
            }
            m.Warp = null;
            m.Tone = Vector4.zero;
        }
    }
}
