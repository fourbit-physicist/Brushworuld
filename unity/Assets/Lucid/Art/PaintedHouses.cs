using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Art
{
    /// Houses of the south of France for any painted town: thick walls with the openings set deep in them, shutters, and
    /// roofs of round tiles. A `Trim` says in whose pigments. The Starry Night's village came first and has its own.
    public sealed class PaintedHouses
    {
        public sealed class Trim
        {
            public string wall, frame, shutter, door, pane, window, stone, roof, iron;
            public Trim Walled(string with)
            {
                var t = (Trim)MemberwiseClone();
                t.wall = with;
                return t;
            }
        }

        /// An opening in a wall, in meters from the lower left corner of the wall's face as seen from outside.
        public struct Hole
        {
            public float x, y, w, h;
            /// `through`: nothing closes it, so that one can walk in.
            public bool door, arch, shutters, lit, balcony, through;
            /// How far in its panes lie, when that is not as deep as in a house's outer wall.
            public float deep;
        }

        public const float Deep = 0.24f;
        /// How far a wall goes on below its foot.
        public float Sunk = 0.3f;
        readonly ArtMesh m;
        readonly System.Action<Vector3> lamp;

        /// `lamp` is told where a lit window throws its light.
        public PaintedHouses(ArtMesh m, System.Action<Vector3> lamp = null)
        {
            this.m = m;
            this.lamp = lamp;
        }

        static float Hash(int a, int b, int c)
        {
            unchecked
            {
                var n = (uint)(a * 374761393 + b * 668265263 + c * 1442695041);
                n = (n ^ (n >> 13)) * 1274126177u;
                return ((n ^ (n >> 16)) & 0xffffff) / 16777215f;
            }
        }

        static float Yaw(Vector3 along) => Mathf.Atan2(-along.z, along.x) * Mathf.Rad2Deg;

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

        /// One face of a wall. Below `painted` meters it wears `low` instead of its own plaster.
        public void Face(Trim t, Vector3 corner, Vector3 along, Vector3 out_, float width, float height, List<Hole> holes, int seed, string low = null, float painted = 0f)
        {
            Vector3 P(float x, float y, float inn = 0f) => corner + along * x + Vector3.up * y - out_ * inn;
            var yaw = Yaw(along);
            var tone = new Vector4((Hash(seed, 1, 1) - 0.5f) * 0.16f, 0f, 0f, 0f);
            var xs = new List<float> { 0f, width };
            var ys = new List<float> { -Sunk, height };
            if (low != null) ys.Add(painted);
            foreach (var h in holes)
            {
                xs.Add(h.x); xs.Add(h.x + h.w);
                ys.Add(h.y); ys.Add(h.y + h.h);
            }
            Cut(xs, 2.4f);
            Cut(ys, 2.4f);
            string Of(float y) => low != null && y < painted ? low : t.wall;
            m.Tone = tone;
            for (var i = 0; i + 1 < xs.Count; i++)
            for (var j = 0; j + 1 < ys.Count; j++)
            {
                float cx = (xs[i] + xs[i + 1]) * 0.5f, cy = (ys[j] + ys[j + 1]) * 0.5f;
                var open = false;
                foreach (var h in holes) open |= cx > h.x && cx < h.x + h.w && cy > h.y && cy < h.y + h.h;
                if (!open) m.Quad(Of(cy), P(xs[i], ys[j]), P(xs[i], ys[j + 1]), P(xs[i + 1], ys[j + 1]), P(xs[i + 1], ys[j]), P(cx, cy) + out_);
            }
            var n = 0;
            foreach (var h in holes)
            {
                n++;
                var Deep = h.deep > 0f ? h.deep : PaintedHouses.Deep;
                float x0 = h.x, x1 = h.x + h.w, y0 = h.y, y1 = h.y + h.h, mid = h.x + h.w * 0.5f, rise = h.arch ? h.w * 0.5f : 0f;
                var heart = P(mid, h.y + h.h * 0.5f, Deep * 0.5f);
                var look = Of(heart.y - corner.y);
                m.Tone = tone + new Vector4(-0.05f, 0f, 0f, 0f);
                m.Quad(look, P(x0, y0), P(x0, y1 - rise), P(x0, y1 - rise, Deep), P(x0, y0, Deep), heart);
                m.Quad(look, P(x1, y0), P(x1, y1 - rise), P(x1, y1 - rise, Deep), P(x1, y0, Deep), heart);
                m.Quad(t.stone, P(x0, y0), P(x1, y0), P(x1, y0, Deep), P(x0, y0, Deep), heart);
                if (!h.arch) m.Quad(look, P(x0, y1), P(x1, y1), P(x1, y1, Deep), P(x0, y1, Deep), heart);
                else
                    for (var k = 0; k < 10; k++)
                    {
                        Vector2 A(int q) => new Vector2(mid - rise * Mathf.Cos(Mathf.PI * q / 10), y1 - rise + rise * Mathf.Sin(Mathf.PI * q / 10));
                        Vector2 a = A(k), b = A(k + 1);
                        m.Tone = tone;
                        m.Corner(look, P(k < 5 ? x0 : x1, y1), P(a.x, a.y), P(b.x, b.y), P(mid, y1) + out_ * 9f);
                        m.Quad(look, P(a.x, a.y), P(b.x, b.y), P(b.x, b.y, Deep), P(a.x, a.y, Deep), heart);
                    }
                m.Tone = new Vector4((Hash(seed, n, 5) - 0.5f) * 0.3f, 0f, 0f, 0f);
                void Block(string of, float x, float y, float inn, float w, float tall, float d) => m.Box(of, P(x, y, inn), new Vector3(w, tall, d), yaw);
                if (!h.through)
                {
                    m.Quad(h.lit ? t.window : h.door ? t.door : t.pane, P(x0, y0, Deep), P(x0, y1, Deep), P(x1, y1, Deep), P(x1, y0, Deep), heart);
                    if (h.door && !h.lit)
                    {
                        for (var k = 1; k < 4; k++) Block(t.door, x0 + h.w * k / 4f, y0 + h.h * 0.5f, Deep - 0.02f, 0.04f, h.h, 0.05f);
                        Block(t.door, mid, y0 + h.h * 0.36f, Deep - 0.035f, h.w, 0.11f, 0.06f);
                        Block(t.iron, x0 + h.w * 0.84f, y0 + h.h * 0.46f, Deep - 0.08f, 0.05f, 0.14f, 0.06f);
                    }
                    else
                    {
                        Block(t.frame, mid, y0 + h.h * 0.5f, Deep - 0.04f, 0.06f, h.h, 0.06f);
                        for (var k = 1; k < 3; k++) Block(t.frame, mid, y0 + h.h * k / 3f, Deep - 0.04f, h.w, 0.045f, 0.05f);
                    }
                }
                foreach (var x in new[] { x0 + 0.035f, x1 - 0.035f }) Block(t.frame, x, y0 + (h.h - rise) * 0.5f, Deep - 0.05f, 0.07f, h.h - rise, 0.09f);
                if (!h.arch)
                {
                    Block(t.frame, mid, y1 - 0.035f, Deep - 0.05f, h.w, 0.07f, 0.09f);
                    Block(t.stone, mid, y1 + 0.10f, 0.04f, h.w + 0.34f, 0.2f, 0.18f);
                }
                if (!h.door) Block(t.stone, mid, y0 - 0.05f, -0.03f, h.w + 0.26f, 0.12f, 0.26f);
                if (h.shutters)
                    for (var side = -1; side <= 1; side += 2)
                    {
                        var swing = Mathf.Lerp(5f, 50f, Mathf.Pow(Hash(seed, n * 2 + side, 6), 2f)) * Mathf.Deg2Rad;
                        var way = along * (side * Mathf.Cos(swing)) + out_ * Mathf.Sin(swing);
                        var face = Vector3.Cross(way, Vector3.up).normalized;
                        if (Vector3.Dot(face, out_) < 0f) face = -face;
                        var wide = h.w * 0.5f;
                        var hinge = P(side < 0 ? x0 - 0.03f : x1 + 0.03f, y0 + h.h * 0.5f, -0.05f);
                        m.Tone = new Vector4((Hash(seed, n, 7) - 0.5f) * 0.3f, 0f, 0f, 0f);
                        m.Box(t.shutter, hinge + way * (wide * 0.5f), new Vector3(wide, h.h + 0.06f, 0.04f), Yaw(way));
                        // Slats, as he drew them: a ladder of short strokes.
                        for (var k = 0; k < 9; k++)
                            m.Box(t.shutter, hinge + way * (wide * 0.5f) + face * 0.03f + Vector3.up * ((k - 4) * h.h / 9.6f), new Vector3(wide * 0.84f, h.h / 21f, 0.03f), Yaw(way));
                    }
                if (h.balcony) Balcony(t, P(mid, y0 - 0.06f), along, out_, h.w + 1.1f);
                if (h.lit) lamp?.Invoke(P(mid, y0 + h.h * 0.4f, -0.8f));
            }
            m.Tone = Vector4.zero;
        }

        public void Balcony(Trim t, Vector3 middle, Vector3 along, Vector3 out_, float wide, float reach = 0.75f)
        {
            var yaw = Yaw(along);
            m.Box(t.stone, middle + out_ * (reach * 0.5f), new Vector3(wide, 0.14f, reach), yaw);
            Vector3 At(float x, float o, float y) => middle + along * x + out_ * o + Vector3.up * y;
            void Rail(Vector3 a, Vector3 b)
            {
                m.Bar(t.iron, a + Vector3.up * 0.95f, b + Vector3.up * 0.95f, 0.05f);
                m.Bar(t.iron, a + Vector3.up * 0.16f, b + Vector3.up * 0.16f, 0.03f);
                var many = Mathf.Max(2, Mathf.RoundToInt((b - a).magnitude / 0.13f));
                for (var k = 0; k <= many; k++)
                {
                    var foot = Vector3.Lerp(a, b, k / (float)many);
                    m.Bar(t.iron, foot + Vector3.up * 0.07f, foot + Vector3.up * 0.95f, k % 6 == 0 ? 0.035f : 0.02f);
                }
            }
            float h = wide * 0.5f - 0.04f, r = reach - 0.04f;
            Rail(At(-h, r, 0f), At(h, r, 0f));
            Rail(At(-h, 0f, 0f), At(-h, r, 0f));
            Rail(At(h, 0f, 0f), At(h, r, 0f));
            for (var side = -1; side <= 1; side += 2) m.Bar(t.stone, At(side * h * 0.8f, 0f, -0.45f), At(side * h * 0.8f, reach * 0.8f, -0.08f), 0.1f);
        }

        /// Rows of windows over a street door or a shop, as a town house has them.
        public static List<Hole> Rows(float width, float height, int seed, bool door, float lit = 0.22f, float from = 0f)
        {
            var holes = new List<Hole>();
            int across = Mathf.Max(1, Mathf.RoundToInt(width / 2.6f)), entry = (int)(Hash(seed, 3, 3) * across);
            for (var f = 0; 1.1f + f * 3.05f + 1.7f < height - 0.5f; f++)
            for (var i = 0; i < across; i++)
            {
                var mid = (i + 0.5f) / across * width;
                if (f == 0 && door && i == entry)
                {
                    holes.Add(new Hole { x = mid - 0.6f, y = 0.02f, w = 1.2f, h = 2.4f, door = true, arch = Hash(seed, 4, 4) > 0.5f });
                    continue;
                }
                var y = f == 0 ? 1.05f : 0.95f + f * 3.05f;
                if (y < from || Hash(seed, i + f * 9, 5) < 0.12f) continue;
                holes.Add(new Hole { x = mid - 0.47f, y = y, w = 0.94f, h = f == 0 ? 1.45f : 1.65f, lit = Hash(seed, i + f * 9, 6) < lit, shutters = Hash(seed, i + f * 9, 7) > 0.2f, balcony = f == 1 && Hash(seed, i, 8) > 0.82f });
            }
            return holes;
        }

        /// A slope of round tiles from its eave (`e0` to `e1`) up to its ridge.
        public void Slope(Trim t, Vector3 e0, Vector3 e1, Vector3 r0, Vector3 r1, Vector3 outside, int seed)
        {
            Vector3 On(float u, float v) => Vector3.Lerp(Vector3.Lerp(e0, e1, u), Vector3.Lerp(r0, r1, u), v);
            float wide = (e1 - e0).magnitude, slope = ((r0 + r1) * 0.5f - (e0 + e1) * 0.5f).magnitude;
            var up = Vector3.Cross(e1 - e0, r0 - e0).normalized;
            if (Vector3.Dot(up, outside) < 0f) up = -up;
            int courses = Mathf.Max(2, Mathf.RoundToInt(slope / 0.62f)), tiles = Mathf.Max(3, Mathf.RoundToInt(wide / 0.42f));
            m.Grid(t.door, 2, 1, (u, v) => On(u, v) - up * 0.09f, (u, v) => new Vector2(u * wide, v * slope), p => -outside);
            for (var c = 0; c < courses; c++)
            {
                float v0 = c / (float)courses, v1 = Mathf.Min(1f, (c + 1.1f) / courses);
                var course = c;
                m.Grid(t.roof, tiles * 2, 1,
                    (u, v) => On(u, Mathf.Lerp(v0, v1, v)) + up * (Mathf.Lerp(0.10f, 0.02f, v) + (Mathf.RoundToInt(u * tiles * 2) % 2 == 1 ? 0.09f : 0f) * (1f - 0.35f * v)),
                    (u, v) => new Vector2(Mathf.Lerp(v0, v1, v) * slope + e0.x + course * 0.37f, u * wide + e0.z), p => outside,
                    (u, v) => new Vector4(0.42f * (Hash(seed, Mathf.RoundToInt(u * tiles * 2) / 2, course + 40) - 0.5f), 0f, 0f, 0f));
            }
        }

        /// Which walls of a block anyone can see. The others are left out: they stand against a neighbor.
        [System.Flags] public enum Sides { None = 0, East = 1, West = 2, North = 4, South = 8 }

        /// A house that fills `x0..x1`, `z0..z1`. Its roof rises from the long walls to a ridge between them.
        public void Block(Trim t, float x0, float x1, float z0, float z1, float high, Sides seen, int seed, System.Func<Sides, float, List<Hole>> holes = null, string low = null, float painted = 0f, Sides none = Sides.None)
        {
            m.Zone("land");
            void Wall(Sides side, Vector3 corner, Vector3 along, Vector3 out_, float width)
            {
                // `none`: not even a blank wall, since rooms on both sides have their own.
                if ((none & side) != 0) return;
                if ((seen & side) == 0)
                {
                    m.Tone = Vector4.zero;
                    m.Quad(t.wall, corner, corner + Vector3.up * high, corner + Vector3.up * high + along * width, corner + along * width, corner + along * (width * 0.5f) + out_ * 9f);
                    return;
                }
                Face(t, corner, along, out_, width, high, holes?.Invoke(side, width) ?? Rows(width, high, seed * 7 + (int)side, true), seed * 5 + (int)side, low, painted);
                // A band of stone under the eaves.
                m.Box(t.stone, corner + along * (width * 0.5f) + Vector3.up * (high - 0.16f) + out_ * 0.05f, new Vector3(width + 0.2f, 0.26f, 0.24f), Yaw(along));
            }
            // Along runs to the right of someone who stands outside and faces the wall.
            Wall(Sides.West, new Vector3(x0, 0f, z1), Vector3.back, Vector3.left, z1 - z0);
            Wall(Sides.East, new Vector3(x1, 0f, z0), Vector3.forward, Vector3.right, z1 - z0);
            Wall(Sides.North, new Vector3(x1, 0f, z1), Vector3.left, Vector3.forward, x1 - x0);
            Wall(Sides.South, new Vector3(x0, 0f, z0), Vector3.right, Vector3.back, x1 - x0);
            const float Over = 0.45f;
            var ridge = high + Mathf.Min(x1 - x0, z1 - z0) * 0.19f;
            if (z1 - z0 >= x1 - x0)
            {
                var mid = (x0 + x1) * 0.5f;
                Vector3 r0 = new Vector3(mid, ridge, z0 - 0.1f), r1 = new Vector3(mid, ridge, z1 + 0.1f);
                Slope(t, new Vector3(x0 - Over, high - 0.05f, z0 - 0.1f), new Vector3(x0 - Over, high - 0.05f, z1 + 0.1f), r0, r1, new Vector3(-0.4f, 1f, 0f), seed);
                Slope(t, new Vector3(x1 + Over, high - 0.05f, z0 - 0.1f), new Vector3(x1 + Over, high - 0.05f, z1 + 0.1f), r0, r1, new Vector3(0.4f, 1f, 0f), seed + 1);
                foreach (var z in new[] { z0, z1 }) m.Corner(t.wall, new Vector3(x0, high, z), new Vector3(x1, high, z), new Vector3(mid, ridge, z), new Vector3(mid, high, z + (z == z0 ? -9f : 9f)));
            }
            else
            {
                var mid = (z0 + z1) * 0.5f;
                Vector3 r0 = new Vector3(x0 - 0.1f, ridge, mid), r1 = new Vector3(x1 + 0.1f, ridge, mid);
                Slope(t, new Vector3(x0 - 0.1f, high - 0.05f, z0 - Over), new Vector3(x1 + 0.1f, high - 0.05f, z0 - Over), r0, r1, new Vector3(0f, 1f, -0.4f), seed);
                Slope(t, new Vector3(x0 - 0.1f, high - 0.05f, z1 + Over), new Vector3(x1 + 0.1f, high - 0.05f, z1 + Over), r0, r1, new Vector3(0f, 1f, 0.4f), seed + 1);
                foreach (var x in new[] { x0, x1 }) m.Corner(t.wall, new Vector3(x, high, z0), new Vector3(x, high, z1), new Vector3(x, ridge, mid), new Vector3(x + (x == x0 ? -9f : 9f), high, mid));
            }
            m.Tone = Vector4.zero;
            // Chimneys, one or two, never in the same place twice.
            for (var k = 0; k < 2; k++)
            {
                if (Hash(seed, k, 31) < 0.35f) continue;
                var at = new Vector3(Mathf.Lerp(x0 + 1f, x1 - 1f, Hash(seed, k, 32)), high + 0.9f, Mathf.Lerp(z0 + 1f, z1 - 1f, Hash(seed, k, 33)));
                m.Box(t.wall, at + Vector3.up * 0.5f, new Vector3(0.6f, 2.8f, 0.8f));
                m.Box(t.stone, at + Vector3.up * 1.95f, new Vector3(0.75f, 0.12f, 0.95f));
                for (var pot = -1; pot <= 1; pot += 2) m.Post(t.roof, at + new Vector3(0f, 2f, pot * 0.2f), 0.10f, 0.42f, 8, 0.08f);
            }
        }
    }
}
