using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Art
{
    /// The streets of the town: houses stand along both sides and look at whoever goes by, as in his streets of Arles.
    /// What is behind them, seen only over the roofs or down an alley, stays simple.
    public sealed partial class PlainLand
    {
        /// A house's ground: its middle, half its size, and which way it faces.
        struct Plot
        {
            public Vector2 at, half, along, front;
            public Vector2 P(float x, float z) => at + along * x + front * z;
            public bool Has(Vector2 p, float room)
            {
                p -= at;
                return Mathf.Abs(Vector2.Dot(p, along)) < half.x + room && Mathf.Abs(Vector2.Dot(p, front)) < half.y + room;
            }
        }

        const float Setback = 5.6f, Deep = 9f;

        bool Free(Plot p, List<Plot> built, float room)
        {
            for (var i = -2; i <= 2; i++)
            for (var j = -1; j <= 1; j++)
            {
                var at = p.P(i * 0.5f * p.half.x, j * p.half.y);
                if (!InTown(at.x, at.y) || Close(at.x, at.y, 1.6f) || land.Wet(at.x, at.y)) return false;
                foreach (var b in built) if (b.Has(at, room)) return false;
            }
            foreach (var b in built)
                for (var i = -1; i <= 1; i++)
                for (var j = -1; j <= 1; j++) if (p.Has(b.P(i * b.half.x, j * b.half.y), room)) return false;
            return true;
        }

        void Streets(ArtMesh m, List<Plot> built)
        {
            var k = 2000;
            foreach (var r in land.roads)
                for (var i = 0; i + 3 < r.points.Length; i += 2)
                {
                    Vector2 a = new Vector2(r.points[i], r.points[i + 1]), b = new Vector2(r.points[i + 2], r.points[i + 3]), way = (b - a).normalized;
                    var far = (b - a).magnitude;
                    for (var side = -1; side <= 1; side += 2)
                    {
                        var out_ = new Vector2(way.y, -way.x) * side;
                        for (var d = 0f; d < far;)
                        {
                            k++;
                            var wide = 8.5f + 4.5f * Hash(k, 1f, 21f);
                            var p = new Plot { at = a + way * (d + wide * 0.5f) + out_ * (Setback + Deep * 0.5f), half = new Vector2(wide * 0.5f, Deep * 0.5f), along = way, front = -out_ };
                            if (!Free(p, built, -0.15f)) { d += 2f; continue; }
                            built.Add(p);
                            Front(m, p, k);
                            // Wall to wall for the most part, with an alley now and then.
                            d += wide + (Hash(k, 2f, 21f) < 0.2f ? 3.2f : 0f);
                        }
                        // Gaslights where it is evening, and small plane trees where it is still day.
                        for (var d = 10f + 7f * side; d < far - 4f; d += 27f)
                        {
                            var at = a + way * d + out_ * 4.5f;
                            if (!InTown(at.x, at.y) || Close(at.x, at.y, 1.2f)) continue;
                            if (land.Hour(at.x, at.y) > 19f) Lamp(m, On(at.x, at.y), 3.4f);
                            else Tree(m, "yh-leaf", at.x, at.y, 5.6f, 1.6f, k + (int)d);
                        }
                    }
                }
        }

        static readonly string[] Shutters = { "yh-shutter", "yh-green", "yh-frame", "yh-blueline", "yh-gray" }, Doors = { "yh-door", "yh-ochredoor", "yh-wood", "yh-shutter" };

        void Front(ArtMesh m, Plot p, int seed)
        {
            float wide = p.half.x * 2f, high = 6.1f + 3.1f * Mathf.Floor(Hash(seed, 3f, 21f) * 1.6f) + 0.7f * Hash(seed, 4f, 21f);
            var yaw = Mathf.Atan2(p.front.x, p.front.y) * Mathf.Rad2Deg;
            var turn = Quaternion.Euler(0f, yaw, 0f);
            var at = On(p.at.x, p.at.y);
            var evening = land.Hour(p.at.x, p.at.y) > 19f;
            string wall = Walls[Mathf.FloorToInt(Hash(seed, 5f, 21f) * 5.99f)], leaf = Shutters[Mathf.FloorToInt(Hash(seed, 6f, 21f) * 4.99f)];
            Vector3 P(float x, float y, float z) => at + turn * new Vector3(x, y, z);
            void Block(string look, float x, float y, float z, float w, float h, float d) => m.Box(look, P(x, y, z), new Vector3(w, h, d), yaw);
            var face = p.half.y;
            void Flat_(string look, float x, float y, float off, float w, float h) =>
                m.Quad(look, P(x - w * 0.5f, y - h * 0.5f, face + off), P(x - w * 0.5f, y + h * 0.5f, face + off), P(x + w * 0.5f, y + h * 0.5f, face + off), P(x + w * 0.5f, y - h * 0.5f, face + off), P(x, y, face + 50f));

            m.Zone(Part("town", p.at.x, p.at.y));
            Block(wall, 0f, high * 0.5f - 0.5f, 0f, wide, high + 1f, Deep);
            m.Zone(Part("soft town", p.at.x, p.at.y));
            // The ridge runs along the street, so the eaves are over the door.
            var ridge = high + 1.9f;
            float hx = p.half.x + 0.12f, hz = face + 0.45f;
            m.Quad("yh-tile", P(-hx, high, hz), P(-hx, ridge, 0f), P(hx, ridge, 0f), P(hx, high, hz), P(0f, 99f, 50f));
            m.Quad("yh-tile", P(-hx, high, -hz), P(-hx, ridge, 0f), P(hx, ridge, 0f), P(hx, high, -hz), P(0f, 99f, -50f));
            // The two gables under it. A neighbor hides one, where there is one.
            for (var s = -1; s <= 1; s += 2) m.Quad(wall, P(s * p.half.x, high - 0.1f, -face), P(s * p.half.x, ridge - 0.08f, 0f), P(s * p.half.x, high - 0.1f, face), P(s * p.half.x, high - 0.1f, face), P(s * 50f, high, 0f));
            Block("yh-stone", 0f, high - 0.12f, face + 0.12f, wide, 0.24f, 0.3f);
            Block("yh-stone", 0f, 0.2f, face + 0.03f, wide, 0.7f, 0.1f);
            var pot = (Hash(seed, 7f, 21f) - 0.5f) * wide * 0.7f;
            Block(wall, pot, ridge + 0.3f, -0.8f, 0.8f, 1.9f, 0.6f);
            Block("yh-tile", pot, ridge + 1.4f, -0.8f, 0.3f, 0.4f, 0.3f);

            var many = Mathf.Max(2, Mathf.RoundToInt(wide / 2.9f));
            var gap = wide / many;
            int floors = Mathf.Max(2, Mathf.RoundToInt(high / 3.2f)), door = Mathf.FloorToInt(Hash(seed, 8f, 21f) * (many - 0.01f));
            var shop = Hash(seed, 9f, 21f) < 0.3f;
            for (var f = 0; f < floors; f++)
            for (var w = 0; w < many; w++)
            {
                float x = -wide * 0.5f + gap * (w + 0.5f), tall = f == 0 ? 1.5f : 1.45f, y = f * 3.05f + 1.85f;
                if (y + tall * 0.5f > high - 0.35f) continue;
                if (f == 0 && w == door)
                {
                    Flat_("yh-stone", x, 1.2f, 0.10f, 1.45f, 2.55f);
                    Flat_(Doors[Mathf.FloorToInt(Hash(seed, 10f, 21f) * 3.99f)], x, 1.12f, 0.13f, 1.05f, 2.3f);
                    Block("yh-stone", x, 0.02f, face + 0.32f, 1.5f, 0.2f, 0.6f);
                    continue;
                }
                var lit = evening && Hash(seed + w * 3f, f, 23f) < (f == 0 && shop ? 0.85f : 0.36f);
                if (f == 0 && shop)
                {
                    Flat_("yh-wood", x, 1.45f, 0.05f, gap * 0.86f, 2.1f);
                    if (lit) Lit(m, P(x, 1.5f, face), turn * Vector3.forward, gap * 0.72f, 1.7f);
                    else Flat_("yh-pane", x, 1.5f, 0.08f, gap * 0.72f, 1.7f);
                    m.Sheet(seed % 2 == 0 ? "yh-awning" : "yh-butter", P(x - gap * 0.47f, 2.95f, face + 0.06f), P(x + gap * 0.47f, 2.95f, face + 0.06f), P(x + gap * 0.47f, 2.45f, face + 1.25f), P(x - gap * 0.47f, 2.45f, face + 1.25f));
                    continue;
                }
                Flat_("yh-white", x, y, 0.04f, 1.12f, tall + 0.24f);
                if (lit) Lit(m, P(x, y, face), turn * Vector3.forward, 0.86f, tall);
                else Flat_("yh-pane", x, y, 0.07f, 0.86f, tall);
                Flat_("yh-white", x, y, 0.105f, 0.07f, tall);
                Flat_("yh-white", x, y + tall * 0.18f, 0.105f, 0.86f, 0.06f);
                Block("yh-stone", x, y - tall * 0.5f - 0.12f, face + 0.1f, 1.3f, 0.12f, 0.26f);
                // Open against the wall, or closed for the night.
                var shut = !lit && Hash(seed + w, f, 24f) < (evening ? 0.4f : 0.12f);
                for (var s = -1; s <= 1; s += 2) Flat_(leaf, x + s * (shut ? 0.23f : 0.72f), y, 0.12f, 0.44f, tall + 0.08f);
            }
            // The back has its windows too, but nobody walks there.
            for (var w = 0; w < many; w++)
            for (var f = 0; f < floors; f++)
            {
                float x = -wide * 0.5f + gap * (w + 0.5f), y = f * 3.05f + 1.85f;
                if (y > high - 1f) continue;
                m.Quad("yh-pane", P(x - 0.42f, y - 0.7f, -face - 0.04f), P(x - 0.42f, y + 0.7f, -face - 0.04f), P(x + 0.42f, y + 0.7f, -face - 0.04f), P(x + 0.42f, y - 0.7f, -face - 0.04f), P(x, y, -50f));
            }
        }
    }
}
