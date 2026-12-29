using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Art
{
    /// What grows on the hill, and the paths around it. He drew a cypress as a flame; here it is a dark heart with
    /// hundreds of flames of its own standing off it, so that it is a different tree from every side and light
    /// goes in between them. Olives and bushes are made the same way, from curls instead of flames.
    public sealed partial class StarryNight
    {
        /// Where a person cannot go though no wall is there: the middle of a tree. x, y, z of the foot, w how wide.
        readonly List<Vector4> trunks = new List<Vector4>();
        Vector3 clump;

        void Ways()
        {
            // The tongues of the great cypress stand in a row; its middle is where the ring around it is centered.
            clump = Bearing(scene.Layout("cypress_distance") - 0.7f, scene.Layout("cypress_bearing") + 8f);
            var ring = new Vector2[25];
            for (var i = 0; i < ring.Length; i++)
            {
                var a = i * 2f * Mathf.PI / 24f - Mathf.PI * 0.5f;
                var wander = 1f + 0.05f * Mathf.Sin(a * 3f + 1f);
                ring[i] = new Vector2(clump.x + 7.3f * wander * Mathf.Cos(a), clump.z + 9.3f * wander * Mathf.Sin(a));
            }
            var top = ring[13];
            ways = new[]
            {
                path, ring,
                // From the far side of the ring around the back of the hilltop and home again.
                new[] { top, new Vector2(5f, 18.5f), new Vector2(-4f, 17f), new Vector2(-11f, 11f), new Vector2(-14f, 3f), new Vector2(-12.5f, -5f), new Vector2(-7f, -8f), new Vector2(-3f, -4.4f), new Vector2(0f, 0f) },
                // And west to the gap in the wall and the asylum.
                new[] { new Vector2(-14f, 3f), new Vector2(-26f, 1.5f), new Vector2(-38f, -1.5f), new Vector2(-48f, 0.8f), new Vector2(-58f, -4f) },
            };
        }

        /// The ring around the cypress, for whoever leads a person along it.
        public Vector2[] AroundThePeak => ways[1];

        // ---- the cypress ----

        void Cypresses(ArtMesh m, ArtScene s)
        {
            var height = s.Layout("cypress_height");
            // Each flame is set from the canvas: so many degrees south of east, and how high its tip stands
            // there. The tall one, a lower one on its left, its swell on the right, then the low ones that fall
            // away toward the village and leave the morning star clear above them.
            var far = s.Layout("cypress_distance");
            var at = s.Layout("cypress_bearing");
            Tongue(m, Bearing(far, at), height, 2.1f, 11);
            Tongue(m, Bearing(far + 0.6f, at - 5.5f), height * 0.55f, 1.8f, 12);
            Tongue(m, Bearing(far, at - 9f), height * 0.32f, 1.5f, 13);
            Tongue(m, Bearing(far, at + 5f), height * 0.36f, 1.7f, 14);
            Tongue(m, Bearing(far - 0.5f, at + 10f), height * 0.22f, 1.6f, 15);
            Tongue(m, Bearing(far - 1f, at + 16.5f), height * 0.14f, 1.4f, 16);
            Tongue(m, Bearing(far - 1.5f, at + 22.5f), height * 0.075f, 1.0f, 17);
            Tongue(m, Bearing(far + 2.5f, at - 1f), height * 0.68f, 2.0f, 18);
            Roots(m, Bearing(far, at), 2.1f, 11);
            // Others, ours, so the land has them where the eye turns.
            Tongue(m, Bearing(36f, -64f), 16f, 1.9f, 21);
            Tongue(m, Bearing(52f, 118f), 18f, 2.1f, 22);
            Tongue(m, Bearing(44f, -150f), 14f, 1.8f, 23);
            Tongue(m, church + new Vector3(-13f, 0f, 27f), 13f, 1.6f, 24);
            Tongue(m, church + new Vector3(42f, 0f, -52f), 15f, 1.8f, 25);
            Tongue(m, church + new Vector3(-13f, 0f, -66f), 12f, 1.5f, 26);
        }

        /// One tongue of a cypress: a tapering heart that wanders as it rises, and the flames around it.
        void Tongue(ArtMesh m, Vector3 foot, float height, float radius, int seed)
        {
            foot.y = Ground(foot.x, foot.z) - 0.4f;
            trunks.Add(new Vector4(foot.x, foot.y, foot.z, radius * 0.95f));
            float twist = 2.2f + Hash(seed, 1, 0) * 1.4f, wave = Hash(seed, 2, 0) * 6f, lean = (Hash(seed, 3, 0) - 0.5f) * 0.08f;
            const float turn = 2f * Mathf.PI;
            // The line it grows along wanders like a flame's, more the higher it goes.
            Vector3 Axis(float t) => foot + Vector3.up * (t * height)
                + new Vector3(Mathf.Sin(t * 6.5f + wave), 0f, Mathf.Cos(t * 5.3f + wave * 1.7f)) * (radius * 0.42f * t)
                + new Vector3(Mathf.Cos(wave), 0f, Mathf.Sin(wave)) * (lean * t * t * height);
            // Narrow at the foot, widest a fifth of the way up, then drawn out into a long thin tip.
            float Body(float v) => v < 0.2f ? Mathf.Lerp(0.62f, 1f, Mathf.Sin(v / 0.2f * Mathf.PI * 0.5f)) : Mathf.Pow(Mathf.Clamp01(1f - (v - 0.2f) / 0.8f), 1.2f);
            int around = height > 9f ? 20 : 14, rows = height > 9f ? 36 : 18;
            m.Zone("soft trees");
            m.Grid("sn-cypress", around, rows,
                (u, v) =>
                {
                    var a = u * turn + twist * v;
                    var lick = 1f + (0.16f * Mathf.Sin(turn * (3f * u + 2.3f * v) + wave) + 0.10f * Mathf.Sin(turn * (5f * u - 3.7f * v) + wave * 2f)) * Mathf.Clamp01(v * 6f);
                    return Axis(v) + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (radius * 0.74f * Body(v) * lick);
                },
                (u, v) => new Vector2(v * height, u * turn * radius + 0.5f * Mathf.Sin(v * 11f + wave) + twist * v * radius),
                p =>
                {
                    var away = p - Axis(Mathf.Clamp01((p.y - foot.y) / height));
                    return away.sqrMagnitude > 1e-5f ? away + Vector3.up * 0.25f * away.magnitude : Vector3.up;
                },
                // The heart is the dark between the flames.
                (u, v) => new Vector4(-0.26f + 0.2f * v, v, 0f, seed));

            var scale = Mathf.Lerp(0.6f, 1f, Mathf.InverseLerp(2f, 18f, height));
            var many = Mathf.RoundToInt(height * 17f * Mathf.Lerp(0.8f, 1.25f, radius / 2.1f)) + 16;
            many = ArtLevel.Of(many, 0.6f);
            for (var i = 0; i < many; i++)
            {
                float a = Hash(seed, i, 41), b = Hash(seed, i, 42), c = Hash(seed, i, 43);
                var t = Mathf.Pow((i + 0.3f) / many, 1.12f) * 0.93f + 0.015f;
                var round = i * 2.39996f + a * 0.7f;
                var out_ = new Vector3(Mathf.Cos(round), 0f, Mathf.Sin(round));
                var length = Mathf.Lerp(2.0f, 1.2f, t) * scale * Mathf.Lerp(0.6f, 1.35f, b);
                var from = Axis(t) + out_ * (radius * Body(t) * Mathf.Lerp(0.62f, 0.86f, c));
                Flame(m, "sn-cypress", from, out_ + Vector3.up * 0.9f, Vector3.up, length, Mathf.Lerp(0.185f, 0.165f, t) * scale * Mathf.Lerp(0.7f, 1.25f, c),
                    t, Mathf.Min(1f, t + length / height), (a - 0.5f) * 0.42f, seed * 311 + i, ArtLevel.Light ? 4 : 6, ArtLevel.Light ? 5 : 7);
            }
        }

        /// One flame, curl or tuft: it leaves `from` along `way`, bends over toward `to`, swells and runs out to a
        /// point. `low` and `high` are how much its root and its tip sway.
        void Flame(ArtMesh m, string look, Vector3 from, Vector3 way, Vector3 to, float length, float wide, float low, float high, float tone, int seed, int sides = 7, int rows = 8)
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

        void Roots(ArtMesh m, Vector3 foot, float radius, int seed)
        {
            m.Zone("soft roots");
            for (var i = 0; i < 9; i++)
            {
                var a = i * 0.698f + Hash(seed, i, 51) * 0.4f;
                var way = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 from = foot + way * (radius * 0.35f), to = foot + way * (radius * Mathf.Lerp(1.4f, 2.1f, Hash(seed, i, 52)));
                from.y = Ground(from.x, from.z) + 0.35f;
                to.y = Ground(to.x, to.z) - 0.06f;
                m.Tone = new Vector4((Hash(seed, i, 53) - 0.5f) * 0.2f, 0f, 0f, 0f);
                m.Limb("sn-trunk", from, to, 0.2f, 0.05f, Vector3.up * 0.1f + Vector3.Cross(way, Vector3.up) * ((Hash(seed, i, 54) - 0.5f) * 0.7f));
            }
            m.Tone = Vector4.zero;
        }

        // ---- olives and bushes ----

        /// A rounded mass, lumpy as he drew them: a far olive tree, the heart of a near one, or a boulder. `full`
        /// makes a whole ball; otherwise it is a mound that sits on the ground.
        void Mound(ArtMesh m, string look, Vector3 foot, Vector3 radii, int seed, float tone, bool full = false, int around = 12, float lump = 0.3f, float weight = 1f)
        {
            var turn = Hash(seed, 3, 0) * 6.28f;
            var rows = full ? around * 2 / 3 : around / 2;
            m.Grid(look, around, rows,
                (u, v) =>
                {
                    var a = u * 2f * Mathf.PI + turn;
                    var lift = full ? (v - 0.5f) * Mathf.PI : v * Mathf.PI * 0.5f;
                    var way = new Vector3(Mathf.Cos(a) * Mathf.Cos(lift), Mathf.Sin(lift), Mathf.Sin(a) * Mathf.Cos(lift));
                    var swell = 1f + lump * (Noise(way.x * 1.6f + way.y * 0.9f + seed * 3.7f, way.z * 1.6f - way.y * 1.1f, seed) - 0.5f) * 2f;
                    return foot + Vector3.Scale(way, radii) * swell - Vector3.up * (full ? 0f : 0.3f * (1f - v));
                },
                (u, v) => new Vector2(u * 2f * Mathf.PI * radii.x * 0.8f + v * radii.x * 1.3f + seed, v * radii.x * 1.4f),
                p => p - (foot + Vector3.up * (full ? 0f : radii.y * 0.2f)),
                (u, v) => new Vector4(tone + (v - 0.5f) * 0.24f, weight * (full ? 0.5f + 0.5f * v : v), 0f, seed));
        }

        /// A mass of leaves made of curls that turn the same way around it, over a dark heart.
        void Curls(ArtMesh m, string look, Vector3 middle, Vector3 radii, int many, int seed, float tone, float up, float low)
        {
            Mound(m, look, middle, radii * 0.72f, seed, tone - 0.28f, true, 10, 0.2f, low);
            var around = Hash(seed, 9, 0) > 0.5f ? 1f : -1f;
            many = ArtLevel.Of(many, 0.55f);
            for (var i = 0; i < many; i++)
            {
                float a = Hash(seed, i, 61), b = Hash(seed, i, 62);
                // Even over the ball, by the golden angle, leaving out its very bottom.
                var high = Mathf.Lerp(-0.72f, 0.98f, (i + 0.5f) / many);
                var flat = Mathf.Sqrt(1f - high * high);
                var turn = i * 2.39996f + a * 0.5f;
                var way = new Vector3(Mathf.Cos(turn) * flat, high, Mathf.Sin(turn) * flat);
                var over = Vector3.Cross(Vector3.up, way) * around + Vector3.up * up;
                var size = (radii.x + radii.z) * 0.5f;
                Flame(m, look, middle + Vector3.Scale(way, radii) * Mathf.Lerp(0.56f, 0.8f, a), way, over.normalized, size * Mathf.Lerp(0.42f, 0.72f, b), size * Mathf.Lerp(0.085f, 0.14f, a), low, Mathf.Min(1f, low + 0.35f), tone + (b - 0.5f) * 0.36f, seed * 101 + i, 5, 4);
            }
        }

        /// An olive tree to walk under: a trunk of three limbs wound around each other, and a crown of three masses.
        void Olive(ArtMesh m, Vector2 spot, float scale, int seed)
        {
            var foot = new Vector3(spot.x, Ground(spot.x, spot.y), spot.y);
            trunks.Add(new Vector4(foot.x, foot.y, foot.z, 0.34f * scale));
            var top = foot;
            for (var i = 0; i < 3; i++)
            {
                float a = i * 2.094f + Hash(seed, i, 71) * 1.2f, b = Hash(seed, i, 72);
                var way = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var middle = foot + way * (0.95f * scale) + Vector3.up * (Mathf.Lerp(2.5f, 3.1f, b) * scale);
                m.Zone("soft trunks");
                m.Tone = new Vector4((b - 0.5f) * 0.3f, 0f, 0f, 0f);
                var fork = foot + way * (0.10f * scale) + Vector3.up * (1.15f * scale);
                m.Limb("sn-trunk", foot - way * (0.16f * scale) - Vector3.up * 0.25f, fork, 0.24f * scale, 0.16f * scale, Vector3.Cross(way, Vector3.up) * (0.14f * scale), 9);
                m.Limb("sn-trunk", fork - Vector3.up * 0.04f, middle, 0.17f * scale, 0.07f * scale, Vector3.Cross(way, Vector3.up) * (-0.2f * scale), 8);
                m.Zone("soft trees");
                var size = new Vector3(Mathf.Lerp(1.15f, 1.5f, b), Mathf.Lerp(0.85f, 1.1f, Hash(seed, i, 73)), Mathf.Lerp(1.5f, 1.15f, b)) * scale;
                Curls(m, "sn-olive", middle, size, 110, seed * 7 + i, (Hash(seed, i, 74) - 0.5f) * 0.16f, 0.35f, 0.5f);
                if (middle.y + size.y > top.y) top = middle + Vector3.up * size.y;
            }
            m.Tone = Vector4.zero;
            treeTops.Add(top);
            m.Perches.Add(top);
        }

        void Olives(ArtMesh m)
        {
            var random = new System.Random(7);
            float R(float from, float to) => Mathf.Lerp(from, to, (float)random.NextDouble());
            var seed = 100;
            m.Zone("far olives");
            // Rows of them on the slopes between the village and the hills, as on the canvas, and thinner to the north.
            for (var row = 0; row < 9; row++)
                for (var b = -100f; b < 104f; b += (b < -18f ? 2.6f : 1f) * Mathf.Lerp(3.3f, 1.7f, row / 8f) * R(0.8f, 1.25f))
                {
                    var p = Bearing(165f + row * 34f + R(-8f, 8f), b);
                    if (InVillage(p.x, p.z) > 0.2f) continue;
                    p.y = Ground(p.x, p.z);
                    var wide = R(3.2f, 6f);
                    Mound(m, "sn-olive", p, new Vector3(wide, R(2.6f, 4.6f), wide), seed++, R(-0.36f, -0.04f), false, 14, 0.34f);
                }
            // The dark bushes low on the left of the canvas, at the cypress's foot.
            m.Zone("soft bushes");
            for (var i = 0; i < 22; i++)
            {
                var p = Bearing(R(9f, 23f), R(-74f, -30f));
                float wide = R(0.8f, 1.6f), tall = R(0.7f, 1.4f);
                if (FromPath(p.x, p.z) < wide + 0.9f || new Vector2(p.x - clump.x, p.z - clump.z).magnitude < 5f) continue;
                p.y = Ground(p.x, p.z) + tall * 0.35f;
                Curls(m, "sn-bush", p, new Vector3(wide, tall, wide), 80, seed++, R(-0.1f, 0.14f), 0.9f, 0.2f);
            }
            var n = 0;
            foreach (var spot in new[] { new Vector2(10f, -14f), new Vector2(19f, -22f), new Vector2(4f, -26f), new Vector2(28f, -12f), new Vector2(-8f, -18f), new Vector2(33f, -28f), new Vector2(16f, -36f), new Vector2(-19f, -14f), new Vector2(-22f, 12f), new Vector2(41f, -20f) })
                Olive(m, spot, 0.9f + 0.35f * Hash(n, 1, 77), 500 + n++);
        }

        // ---- rocks, the wall, the grass ----

        /// Where the great stones lie: x, how high, z, and how big. Nothing grows through one.
        readonly List<(Vector4 at, int i)> boulders = new List<(Vector4, int)>();

        void Boulders()
        {
            boulders.Clear();
            for (var i = 0; i < 90 && boulders.Count < 26; i++)
            {
                float a = Hash(i, 1, 81) * 6.2832f, far = Mathf.Lerp(4f, 13f, Hash(i, 2, 81)), size = Mathf.Lerp(0.3f, 1.05f, Mathf.Pow(Hash(i, 3, 81), 1.7f));
                var p = new Vector3(clump.x + far * 0.85f * Mathf.Cos(a), 0f, clump.z + far * 1.1f * Mathf.Sin(a));
                var clear = FromPath(p.x, p.z) > size + 0.8f;
                foreach (var t in trunks) clear &= new Vector2(p.x - t.x, p.z - t.z).magnitude > t.w + size + 0.9f;
                if (!clear) continue;
                boulders.Add((new Vector4(p.x, Ground(p.x, p.z) + size * 0.12f, p.z, size), i));
            }
        }

        bool OnBoulder(float x, float z, float room)
        {
            foreach (var (b, _) in boulders) if ((x - b.x) * (x - b.x) + (z - b.z) * (z - b.z) < (b.w + room) * (b.w + room)) return true;
            return false;
        }

        /// The pale rock of the hills breaks through around the cypress and beside the paths.
        void Rocks(ArtMesh m)
        {
            m.Zone("land");
            foreach (var (b, i) in boulders)
            {
                Vector3 p = b;
                var size = b.w;
                Mound(m, "sn-rock", p, new Vector3(size, size * Mathf.Lerp(0.5f, 0.95f, Hash(i, 4, 81)), size * 0.8f), 700 + i, (Hash(i, 5, 81) - 0.5f) * 0.2f, true, 12, 0.42f, 0f);
            }
            // Small ones along the edges of every path. They are lower than a knee, so they stop nobody.
            m.Zone("soft stones");
            for (var w = 0; w < ways.Length; w++)
                for (var i = 0; i + 1 < ways[w].Length; i++)
                {
                    var leg = ways[w][i + 1] - ways[w][i];
                    var steps = Mathf.CeilToInt(leg.magnitude / 0.85f);
                    for (var k = 0; k < steps; k++)
                    {
                        var h = w * 1000 + i * 40 + k;
                        if (Hash(h, 1, 82) < 0.35f) continue;
                        var q = ways[w][i] + leg * ((k + Hash(h, 2, 82)) / steps) + new Vector2(-leg.y, leg.x).normalized * ((Hash(h, 3, 82) > 0.5f ? 1f : -1f) * Mathf.Lerp(0.85f, 1.35f, Hash(h, 4, 82)));
                        var size = Mathf.Lerp(0.06f, 0.2f, Mathf.Pow(Hash(h, 5, 82), 2f));
                        if (InVillage(q.x, q.y) > 0.6f || FromPath(q.x, q.y) < 0.7f) continue;
                        Mound(m, "sn-rock", new Vector3(q.x, Ground(q.x, q.y) + size * 0.2f, q.y), new Vector3(size, size * 0.65f, size * 0.85f), 900 + h, (Hash(h, 6, 82) - 0.5f) * 0.3f, true, 7, 0.4f, 0f);
                    }
                }
        }

        /// A wall of stones laid dry, following the ground: solid, and never two alike.
        void DryWall(ArtMesh m, Vector2 from, Vector2 to, float high, float thick, int seed)
        {
            var along = to - from;
            var length = along.magnitude;
            if (length < 0.4f) return;
            along /= length;
            var yaw = Mathf.Atan2(-along.y, along.x) * Mathf.Rad2Deg;
            var courses = Mathf.Max(2, Mathf.RoundToInt(high / 0.27f));
            m.Zone("land");
            for (var c = 0; c <= courses; c++)
            {
                var cap = c == courses;
                var at = c % 2 == 0 ? 0f : -0.22f;
                for (var i = 0; at < length; i++)
                {
                    var h = seed * 57 + c * 211 + i;
                    float a = Hash(h, 1, 91), b = Hash(h, 2, 91), size = Mathf.Lerp(0.34f, 0.72f, a);
                    float start = Mathf.Max(at, 0f), end = Mathf.Min(at + size, length);
                    at += size;
                    if (end - start < 0.12f) continue;
                    var p = from + along * ((start + end) * 0.5f);
                    m.Tone = new Vector4((b - 0.5f) * 0.42f, 0f, 0f, 0f);
                    var tall = cap ? 0.13f : 0.265f + 0.03f * a;
                    m.Box("sn-stone", new Vector3(p.x, Ground(p.x, p.y) + c * 0.27f - 0.06f + (cap ? -0.05f : 0f), p.y), new Vector3(end - start - 0.025f, tall, thick * (cap ? 1.16f : Mathf.Lerp(0.88f, 1.06f, b))), yaw + (a - 0.5f) * 5f);
                }
            }
            m.Tone = Vector4.zero;
        }

        /// The wall of the field he saw from his window, here around the back of the hill, with a gap to pass through.
        void Wall(ArtMesh m)
        {
            var n = 0;
            for (var b = 100f; b < 262f; b += 4.05f)
            {
                if (Mathf.Abs(b - 181f) < 4.5f) continue;
                Vector3 p = Bearing(48f, b - 2.03f), q = Bearing(48f, b + 2.03f), middle = Bearing(48f, b);
                DryWall(m, new Vector2(p.x, p.z), new Vector2(q.x, q.z), 1.15f, 0.55f, 40 + n);
                if (n++ % 3 == 0) m.Perches.Add(new Vector3(middle.x, Ground(middle.x, middle.z) + 1.13f, middle.z));
            }
        }

        /// Grass in tufts, each blade a stroke: thick beside the paths, thinner on the slopes, along the foot of the
        /// walls in the village.
        void Grass(ArtMesh m)
        {
            var random = new System.Random(77);
            float R(float from, float to) => Mathf.Lerp(from, to, (float)random.NextDouble());
            m.Zone("soft grass");
            void Tuft(float x, float z, float tall, int blades)
            {
                var y = Ground(x, z) - 0.03f;
                var tone = R(-0.35f, 0.15f);
                for (var i = 0; i < blades; i++)
                    Blade(m, "sn-grass", new Vector3(x + R(-0.09f, 0.09f), y, z + R(-0.09f, 0.09f)), tall * R(0.6f, 1.1f), R(0.025f, 0.045f), R(0f, 6.2832f), R(0.1f, 0.7f), tone + R(-0.12f, 0.12f));
            }
            for (var i = 0; i < ArtLevel.Of(9000); i++)
            {
                float r = R(2f, 125f), a = R(0f, 6.2832f);
                r = Mathf.Lerp(r, r * r / 125f, 0.5f);
                float x = r * Mathf.Cos(a), z = r * Mathf.Sin(a), off = FromPath(x, z), village = InVillage(x, z);
                // On the hill and its slopes the long grass of ArtGrass grows.
                if (off < 0.85f || village > 0.3f || x > -56f && z > -102f && z < 82f) continue;
                Tuft(x, z, off < 3f ? R(0.16f, 0.34f) : R(0.22f, 0.5f), off < 3f ? 6 : 4);
            }
            foreach (var foot in edges)
            {
                var along = new Vector2(foot.z - foot.x, foot.w - foot.y);
                var steps = Mathf.CeilToInt(along.magnitude / 0.45f);
                for (var i = 0; i < steps; i++)
                {
                    if (R(0f, 1f) < 0.45f) continue;
                    var t = (i + R(0f, 1f)) / steps;
                    Tuft(foot.x + along.x * t, foot.y + along.y * t, R(0.12f, 0.36f), 5);
                }
            }
        }

        /// The middles of the trees, solid to walk into. Nothing draws them.
        void Solid()
        {
            var go = new GameObject("solid trunks");
            go.transform.SetParent(land, false);
            foreach (var t in trunks)
            {
                var c = go.AddComponent<CapsuleCollider>();
                c.radius = t.w;
                c.height = 6f;
                c.center = new Vector3(t.x, t.y + 2f, t.z);
            }
        }
    }
}
