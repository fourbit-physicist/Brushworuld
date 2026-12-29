using UnityEngine;

namespace Lucid.Art
{
    /// Cypresses as Van Gogh painted them: a dark heart, and flames of leaf that leave it and turn up. No outline of his is smooth:
    /// tongues of it lick out on every side.
    public static class Cypresses
    {
        static float Hash(int a, int b, int seed)
        {
            unchecked
            {
                var n = (uint)(a * 374761393 + b * 668265263 + seed * 1442695041);
                n = (n ^ (n >> 13)) * 1274126177u;
                return ((n ^ (n >> 16)) & 0xffffff) / 16777215f;
            }
        }

        /// How a tree's flames are painted: a look for most of them, and others that lie over those, each with its share.
        public struct Leaf { public string look; public float share, big, out_, wide; }

        /// A whole tree. `shape` is its outline from the foot up: how high, as a part of the whole, and how wide there.
        public static void Tree(ArtMesh m, Vector3 foot, float height, Vector2[] shape, string heart, Leaf[] leaves, int many, int seed)
        {
            const float turn = 2f * Mathf.PI;
            float wave = Hash(seed, 2, 0) * 6f, widest = 0f;
            foreach (var s in shape) widest = Mathf.Max(widest, s.y);
            float Body(float t)
            {
                for (var i = 1; i < shape.Length; i++)
                    if (t <= shape[i].x) return Mathf.Lerp(shape[i - 1].y, shape[i].y, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(shape[i - 1].x, shape[i].x, t)));
                return shape[shape.Length - 1].y;
            }
            Vector3 Axis(float t) => foot + Vector3.up * (t * height) + new Vector3(Mathf.Sin(t * 6.1f + wave), 0f, Mathf.Cos(t * 5.3f + wave * 1.7f)) * (widest * 0.13f * t);
            // Great licks climb around it: where one stands out the tree is broad, and between two it draws in, so its edge is never a smooth line.
            float Lick(float around, float t) => 0.5f + 0.5f * Mathf.Sin(3f * around + 9f * t + wave) * Mathf.Sin(2f * around - 31f * t + wave * 2f);
            m.Zone("soft trees");
            m.Grid(heart, 22, 34,
                (u, v) =>
                {
                    float a = u * turn + 1.8f * v, t = Mathf.Lerp(shape[0].x, 1f, v);
                    var lick = 1f + 0.14f * Mathf.Sin(turn * (3f * u + 2.3f * v) + wave) + 0.09f * Mathf.Sin(turn * (5f * u - 3.7f * v) + wave * 2f);
                    return Axis(t) + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (0.74f * Body(t) * lick * Mathf.Lerp(0.80f, 1.12f, Lick(a, t)));
                },
                (u, v) => new Vector2(v * height, u * turn * widest + 0.5f * Mathf.Sin(v * 11f + wave)),
                p => { var away = p - Axis(Mathf.Clamp01((p.y - foot.y) / height)); return away.sqrMagnitude > 1e-5f ? away + Vector3.up * 0.2f * away.magnitude : Vector3.up; },
                (u, v) => new Vector4(-0.22f + 0.14f * v, v, 0f, seed));
            var scale = Mathf.Lerp(0.5f, 1f, Mathf.InverseLerp(4f, 18f, height));
            many = ArtLevel.Of(many, 0.6f);
            // As many to every hand's breadth of its side, whether it is wide there or narrow.
            var sums = new float[65];
            for (var i = 1; i < 65; i++) sums[i] = sums[i - 1] + Body(Mathf.Lerp(shape[0].x, 0.985f, (i - 0.5f) / 64f)) + 0.12f * widest;
            for (int i = 0, at = 1; i < many; i++)
            {
                var want = (i + 0.5f) / many * sums[64];
                while (at < 64 && sums[at] < want) at++;
                var t = Mathf.Lerp(shape[0].x, 0.985f, (at - 1 + Mathf.InverseLerp(sums[at - 1], sums[at], want)) / 64f);
                float a = Hash(seed, i, 41), b = Hash(seed, i, 42), c = Hash(seed, i, 43), pick = Hash(seed, i, 44), round = i * 2.39996f + a * 0.7f;
                var leaf = leaves[0];
                foreach (var one in leaves) { leaf = one; if (pick < one.share) break; pick -= one.share; }
                var way = new Vector3(Mathf.Cos(round), 0f, Mathf.Sin(round));
                float length = Mathf.Lerp(1.7f, 1.05f, t) * scale * Mathf.Lerp(0.6f, 1.35f, b) * leaf.big, wide = 0.165f * scale * Mathf.Lerp(0.7f, 1.25f, c) * leaf.big * leaf.wide;
                // They gather in tongues: some stand well out of the tree, and between two of them one sees into the dark.
                var tongue = Lick(round % turn, t);
                var from = Axis(t) + way * (Body(t) * Mathf.Lerp(0.60f, 0.88f, c) * Mathf.Lerp(0.72f, 1.28f, tongue) * leaf.out_);
                length *= Mathf.Lerp(0.75f, 1.6f, tongue * tongue);
                Flame(m, leaf.look, from, way + Vector3.up * Mathf.Lerp(0.55f, 1.5f, b), Vector3.up, length, wide, t, Mathf.Min(1f, t + length / height), (a - 0.5f) * 0.42f, seed * 311 + i, ArtLevel.Light ? 4 : 6, ArtLevel.Light ? 5 : 6);
            }
        }

        /// One flame, curl or tuft: it leaves `from` along `way`, bends over toward `to`, swells and runs out to a
        /// point. `low` and `high` are how much its root and its tip sway.
        public static void Flame(ArtMesh m, string look, Vector3 from, Vector3 way, Vector3 to, float length, float wide, float low, float high, float tone, int seed, int sides = 7, int rows = 8)
        {
            way.Normalize();
            var side = Vector3.Cross(way, to);
            side = side.sqrMagnitude > 1e-4f ? side.normalized : Vector3.Cross(way, Mathf.Abs(way.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            float flick = (Hash(seed, 5, 1) - 0.5f) * 2f, beat = Hash(seed, 6, 1) * 6.2832f;
            Vector3 Axis(float t) => from + way * (length * 0.72f * (t - 0.42f * t * t)) + to * (length * (0.22f * t + 0.5f * t * t)) + side * (wide * 0.9f * flick * t * Mathf.Sin(t * 5.2f + beat));
            var tip = Axis(1f) - from;
            m.Grid(look, sides, rows,
                (u, v) =>
                {
                    var a = u * 6.2831853f;
                    var ahead = (Axis(v + 0.04f) - Axis(v - 0.04f)).normalized;
                    var flat = Vector3.Cross(ahead, side).normalized;
                    var across = Vector3.Cross(flat, ahead);
                    var r = wide * (v < 0.3f ? Mathf.Lerp(0.5f, 1f, Mathf.Sin(v / 0.3f * Mathf.PI * 0.5f)) : Mathf.Pow(1f - (v - 0.3f) / 0.7f, 0.85f)) * (1f + 0.15f * Mathf.Sin(3f * a + beat + v * 4f));
                    return Axis(v) + (across * Mathf.Cos(a) + flat * (Mathf.Sin(a) * 0.62f)) * r;
                },
                (u, v) => new Vector2(v * length + from.x + from.y, u * 6.2831853f * wide + from.z),
                p => p - Axis(Mathf.Clamp01(Vector3.Dot(p - from, tip) / tip.sqrMagnitude)) + tip * 1e-3f,
                (u, v) => new Vector4(tone - 0.24f * (1f - v) * (1f - v) + 0.16f * v, Mathf.Lerp(low, high, v), 0f, seed));
        }
    }
}
