using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Art
{
    /// The plain as he painted it from Montmajour: strips of every width, each with its own crop, grass between them, dark
    /// hedges against the wind, fences of reed, and a white farm here and there. The high grass is not here yet.
    public sealed partial class PlainLand
    {
        enum Crop { Wheat, Stubble, Green, Rows, Earth, Lilac }

        sealed class Field { public Vector2 a, b, c, d; public Crop crop; public int seed; }     // corners, going around

        readonly List<Field> fields = new List<Field>();

        /// Things far apart are never drawn as one, so what is behind the person costs nothing.
        static string Part(string kind, float x, float z)
        {
            var key = (kind, Mathf.FloorToInt(x / 320f), Mathf.FloorToInt(z / 320f));
            return Names.TryGetValue(key, out var name) ? name : Names[key] = kind + " " + key.Item2 + "," + key.Item3;
        }

        // Asked for once a leaf, so each name is made only once.
        static readonly System.Collections.Concurrent.ConcurrentDictionary<(string, int, int), string> Names = new System.Collections.Concurrent.ConcurrentDictionary<(string, int, int), string>();

        /// A little sheet given by its four corners. There are some hundred thousand of them and of the leaves. Were the
        /// functions that shape one made anew each time, memory would be swept again and again, and a sweep stops every
        /// thread, the one that draws among them. So each thread keeps one, and only the numbers in it change.
        sealed class Patch
        {
            [System.ThreadStatic] static Patch own;
            public static Patch Own => own ??= new Patch();
            public Vector3 a, b, c, d, out_;
            public Vector2 uv0, uvU, uvV;
            public Vector4 tone;
            readonly System.Func<float, float, Vector3> at;
            readonly System.Func<float, float, Vector2> strokes;
            readonly System.Func<Vector3, Vector3> toward;
            readonly System.Func<float, float, Vector4> shade;
            Patch()
            {
                at = (u, v) => u == 0f ? (v == 0f ? a : d) : v == 0f ? b : c;
                strokes = (u, v) => uv0 + uvU * u + uvV * v;
                toward = _ => out_;
                shade = (u, v) => tone;
            }
            public void Lay(ArtMesh m, string look) => m.Grid(look, 1, 1, at, strokes, toward, shade);
        }

        void Split(Vector2 a, Vector2 b, Vector2 c, Vector2 d, int seed)
        {
            // Sides a-b and d-c run along, a-d and b-c across.
            float along = ((b - a).magnitude + (c - d).magnitude) * 0.5f, across = ((d - a).magnitude + (c - b).magnitude) * 0.5f;
            float most = Mathf.Max(along, across), least = Mathf.Min(along, across), pick = Hash(seed, 1f, 3f);
            if (most < 95f + 70f * pick && least < 45f + 45f * Hash(seed, 2f, 3f)) { Sow(a, b, c, d, seed); return; }
            // Long strips now and then: the shorter side is divided too, while there is width enough.
            var longer = along >= across;
            if (least > 60f && most < 170f && Hash(seed, 3f, 3f) < 0.45f) longer = !longer;
            float t = 0.38f + 0.24f * Hash(seed, 4f, 3f), u = Mathf.Clamp(t + 0.16f * (Hash(seed, 5f, 3f) - 0.5f), 0.3f, 0.7f);
            int one = seed * 2 % 1000003 + 1, two = one + 1;
            if (longer) { Vector2 p = Vector2.Lerp(a, b, t), q = Vector2.Lerp(d, c, u); Split(a, p, q, d, one); Split(p, b, c, q, two); }
            else { Vector2 p = Vector2.Lerp(a, d, t), q = Vector2.Lerp(b, c, u); Split(a, b, q, p, one); Split(p, q, c, d, two); }
        }

        void Sow(Vector2 a, Vector2 b, Vector2 c, Vector2 d, int seed)
        {
            // Along is the longer way, and the plow goes that way.
            if ((b - a).magnitude < (d - a).magnitude) { var was = a; a = d; d = c; c = b; b = was; }
            float k = Hash(seed, 6f, 3f);
            fields.Add(new Field { a = a, b = b, c = c, d = d, seed = seed, crop = k < 0.36f ? Crop.Wheat : k < 0.52f ? Crop.Stubble : k < 0.72f ? Crop.Green : k < 0.86f ? Crop.Rows : k < 0.965f ? Crop.Earth : Crop.Lilac });
        }

        static Vector2 In(Field f, float u, float v) => Vector2.Lerp(Vector2.Lerp(f.a, f.b, u), Vector2.Lerp(f.d, f.c, u), v);

        void Lay()
        {
            fields.Clear();
            void Whole(float x0, float x1, float z0, float z1, int seed) => Split(new Vector2(x0, z0), new Vector2(x1, z0), new Vector2(x1, z1), new Vector2(x0, z1), seed);
            Whole(West, -620f, South, North, 11);
            Whole(-620f, -140f, South, -560f, 12);
            Whole(-620f, -140f, -30f, North, 13);
            Whole(-140f, East, South, North, 14);
        }

        void Pavement(ArtMesh m)
        {
            m.Zone("land");
            Sheet(m, "yh-pavement", new Field { a = new Vector2(-620f, -560f), b = new Vector2(-140f, -560f), c = new Vector2(-140f, -30f), d = new Vector2(-620f, -30f) }, 0f);
            Sheet(m, "yh-pavement", new Field { a = new Vector2(-61f, 14f), b = new Vector2(21f, 14f), c = new Vector2(21f, 113f), d = new Vector2(-61f, 113f) }, 0.05f);
        }

        void Fields(ArtMesh m, int from, int to)
        {
            var starry = land.Of("starry-night");
            for (var n = from; n < to; n++)
            {
                var f = fields[n];
                var mid = In(f, 0.5f, 0.5f);
                var hill = (mid - new Vector2(starry.x, starry.z)).magnitude < 230f || land.Ground(mid.x, mid.y) > 26f;
                if (hill) f.crop = Crop.Green;
                var road = land.FromRoad(mid.x, mid.y);
                m.Zone(Part("land", mid.x, mid.y));
                var tone = (Hash(f.seed, 7f, 3f) - 0.5f) * 0.5f;
                m.Tone = new Vector4(tone, 0f, 0f, 0f);
                Sheet(m, f.crop == Crop.Wheat ? "yh-wheat" : f.crop == Crop.Stubble ? "yh-ochre" : f.crop == Crop.Green ? "yh-lawn" : f.crop == Crop.Rows ? "yh-ground" : f.crop == Crop.Earth ? "yh-sand" : "yh-lilac", f, 0f);
                m.Tone = Vector4.zero;
                if (hill) continue;
                Edges(m, f, road);
                if (road > 150f) continue;
                if (f.crop == Crop.Wheat) Standing(m, f);
                if (f.crop == Crop.Rows || f.crop == Crop.Earth || f.crop == Crop.Lilac) Rows(m, f, road);
                if (f.crop == Crop.Stubble && Hash(f.seed, 8f, 3f) < 0.6f) Sheaves(m, f);
            }
            m.Tone = Vector4.zero;
        }

        /// One more cell all around goes out and down under the neighbors: two fields bend differently over a hill, and the
        /// sky would be seen between them.
        void Sheet(ArtMesh m, string look, Field f, float up)
        {
            float far = Mathf.Max((f.b - f.a).magnitude, (f.c - f.d).magnitude), wide = Mathf.Max((f.d - f.a).magnitude, (f.c - f.b).magnitude);
            int across = Mathf.CeilToInt(far / Cell) + 2, deep = Mathf.CeilToInt(wide / Cell) + 2;
            float Whole(float t, int n, float size, out bool out_)
            {
                var k = Mathf.RoundToInt(t * n);
                out_ = k == 0 || k == n;
                return k == 0 ? -1.2f / size : k == n ? 1f + 1.2f / size : (k - 1f) / (n - 2f);
            }
            Vector2 Past(float u, float v)
            {
                Vector2 low = Vector2.LerpUnclamped(f.a, f.b, u), high = Vector2.LerpUnclamped(f.d, f.c, u);
                return Vector2.LerpUnclamped(low, high, v);
            }
            m.Grid(look, across, deep, (u, v) =>
            {
                var p = Past(Whole(u, across, far, out var a), Whole(v, deep, wide, out var b));
                return new Vector3(p.x, land.Bed(p.x, p.y) + up - Under(p.x, p.y) - (a || b ? 0.9f : 0f), p.y);
            }, (u, v) => new Vector2(Whole(u, across, far, out _) * far + f.seed % 97, Whole(v, deep, wide, out _) * wide), _ => Vector3.up);
        }

        /// The finds that have a ground of their own: the field goes down under it, so that only one of the two is seen.
        static readonly string[] Grounded = { "pink-orchard", "harvest", "poppies", "siesta", "moonrise", "alyscamps", "plane-trees", "red-vineyard", "sower" };

        float Under(float x, float z)
        {
            foreach (var p in land.finds)
                if (System.Array.IndexOf(Grounded, p.id) >= 0 && PainterLand.Off(p, x, z) <= 0f && new Vector2(x - p.x, z - p.z).magnitude < p.radius * 0.8f) return 0.4f;
            return 0f;
        }

        /// How much may stand at a spot: nothing on a road, in a place or on the water, and all of it a few meters off.
        float Free(float x, float z, bool finds = true)
        {
            var k = Mathf.InverseLerp(4f, 6.5f, land.FromRoad(x, z));
            if (k <= 0f || land.Wet(x, z)) return 0f;
            foreach (var p in land.places) k = Mathf.Min(k, Mathf.InverseLerp(1f, 6f, PainterLand.Off(p, x, z)));
            if (finds) foreach (var p in land.finds) k = Mathf.Min(k, Mathf.InverseLerp(0f, 3f, PainterLand.Off(p, x, z)));
            return InTown(x, z) ? 0f : k;
        }

        /// Wheat as high as a hip: a mass that ends in a wall of stalks, along a road as along its own edge. One can wade into it.
        void Standing(ArtMesh m, Field f, bool finds = true)
        {
            float far = (f.b - f.a).magnitude, wide = Mathf.Max((f.d - f.a).magnitude, (f.c - f.b).magnitude), high = 0.8f + 0.2f * Hash(f.seed, 9f, 3f);
            int across = Mathf.Max(2, Mathf.CeilToInt(far / 3.5f)), up = Mathf.Max(2, Mathf.CeilToInt(wide / 3.5f));
            var mid = In(f, 0.5f, 0.5f);
            m.Zone(Part("soft wheat", mid.x, mid.y));
            var at = new Vector2[across + 1, up + 1];
            var free = new bool[across + 1, up + 1];
            bool Open(Vector2 p) => Free(p.x, p.y, finds) > 0.4f;
            for (var i = 0; i <= across; i++)
            for (var j = 0; j <= up; j++)
            {
                at[i, j] = In(f, Mathf.Lerp(1.1f / far, 1f - 1.1f / far, (float)i / across), Mathf.Lerp(1.1f / wide, 1f - 1.1f / wide, (float)j / up));
                free[i, j] = Open(at[i, j]);
            }
            bool Is(int i, int j) => i >= 0 && j >= 0 && i < across && j < up && (free[i, j] ? 1 : 0) + (free[i + 1, j] ? 1 : 0) + (free[i, j + 1] ? 1 : 0) + (free[i + 1, j + 1] ? 1 : 0) >= 2;
            // A corner that lies on the road is drawn back to the road's edge, toward its neighbors that do not.
            var to = (Vector2[,])at.Clone();
            for (var i = 0; i <= across; i++)
            for (var j = 0; j <= up; j++)
            {
                if (free[i, j]) continue;
                var sum = Vector2.zero;
                var n = 0;
                for (var a = -1; a <= 1; a++) for (var b = -1; b <= 1; b++)
                    if (i + a >= 0 && i + a <= across && j + b >= 0 && j + b <= up && free[i + a, j + b]) { sum += at[i + a, j + b]; n++; }
                if (n == 0) continue;
                Vector2 bad = at[i, j], good = sum / n;
                for (var k = 0; k < 6; k++) { var half = (bad + good) * 0.5f; if (Open(half)) good = half; else bad = half; }
                to[i, j] = good;
            }
            Vector3 Top(int i, int j)
            {
                var p = to[i, j];
                return new Vector3(p.x, land.Bed(p.x, p.y) + high * (0.84f + 0.32f * Mathf.PerlinNoise(p.x * 0.31f + 5f, p.y * 0.31f)), p.y);
            }
            void Wall(int i, int j, int i2, int j2, Vector2 out_)
            {
                Vector3 a = Top(i, j), b = Top(i2, j2);
                float long_ = (b - a).magnitude, tone = -0.12f;
                // Stalks: strokes that run up, each its own height and leaning its own way.
                var steps = Mathf.Max(3, Mathf.RoundToInt(long_ / 0.42f));
                var push = new Vector3(out_.x, 0f, out_.y);
                m.Grid("yh-wheat", steps, 1, (u, v) =>
                {
                    var p = Vector3.Lerp(a, b, u);
                    var h = Hash(Mathf.Round(p.x * 7f), Mathf.Round(p.z * 7f), 4f);
                    return v == 0f ? new Vector3(p.x, land.Bed(p.x, p.z) - 0.05f, p.z) + push * (0.10f + 0.12f * h) : p + push * (0.28f * h) + Vector3.up * (0.30f * h - 0.08f);
                }, (u, v) => new Vector2(v * 1.1f + a.z, u * long_ + a.x), _ => push + Vector3.up * 0.3f, (u, v) => new Vector4(tone + 0.3f * v - 0.25f, 0f, 0f, 0f));
                // Loose stalks before the wall and over its top, where someone passes near enough to see them.
                var mid_ = (a + b) * 0.5f;
                if (land.FromRoad(mid_.x, mid_.z) > 26f && finds) return;
                var side = (b - a).normalized;
                for (var d = 0f; d < long_; d += 0.13f)
                {
                    float h = Hash(d + a.x, a.z, 11f), k = Hash(d, a.x + a.z, 12f);
                    Vector3 p = Vector3.Lerp(a, b, d / long_), foot = new Vector3(p.x, land.Bed(p.x, p.z), p.z) + push * (0.15f + 0.3f * h);
                    Vector3 tip = p + push * (0.25f + 0.45f * k) + side * (0.3f * (h - 0.5f)) + Vector3.up * (0.05f + 0.3f * k), knee = Vector3.Lerp(foot, tip, 0.6f) - push * 0.08f;
                    m.Tone = new Vector4(0.7f * (h - 0.4f), 0f, 0f, 0f);
                    var thin = side * 0.022f;
                    m.Quad("yh-straw", foot - thin, foot + thin, knee + thin, knee - thin, foot + push * 9f);
                    m.Quad("yh-straw", knee - thin * 1.3f, knee + thin * 1.3f, tip + thin * 0.4f, tip - thin * 0.4f, knee + push * 9f + Vector3.up * 3f);
                }
                m.Tone = Vector4.zero;
            }
            Vector2 along = (f.b - f.a).normalized, over = (f.d - f.a).normalized;
            for (var i = 0; i < across; i++)
            for (var j = 0; j < up; j++)
            {
                if (!Is(i, j)) continue;
                Vector3 a = Top(i, j), b = Top(i + 1, j), c = Top(i + 1, j + 1), d = Top(i, j + 1);
                float tone = 0.35f * (Mathf.PerlinNoise(i * 0.31f + 9f, j * 0.31f) - 0.5f);
                var top = Patch.Own;
                (top.a, top.b, top.c, top.d, top.out_) = (a, b, c, d, Vector3.up);
                (top.uv0, top.uvU, top.uvV) = (new Vector2(j * 4.2f, i * 3.5f), new Vector2(0f, 3.5f), new Vector2(4.2f, 0f));
                top.tone = new Vector4(tone, 0f, 0f, 0f);
                top.Lay(m, "yh-wheat");
                if (!Is(i - 1, j)) Wall(i, j, i, j + 1, -along);
                if (!Is(i + 1, j)) Wall(i + 1, j, i + 1, j + 1, along);
                if (!Is(i, j - 1)) Wall(i, j, i + 1, j, -over);
                if (!Is(i, j + 1)) Wall(i, j + 1, i + 1, j + 1, over);
            }
        }

        /// Plowed earth, vines and vegetables: ridges that run away from the road.
        void Rows(ArtMesh m, Field f, float road)
        {
            float far = (f.b - f.a).magnitude, wide = Mathf.Max((f.d - f.a).magnitude, (f.c - f.b).magnitude), apart = f.crop == Crop.Earth ? 1.5f : 2.1f;
            float high = f.crop == Crop.Earth ? 0.2f : f.crop == Crop.Lilac ? 0.5f : 0.62f;
            var look = f.crop == Crop.Earth ? "yh-sand" : f.crop == Crop.Lilac ? "yh-lilac" : Hash(f.seed, 10f, 3f) < 0.3f ? "yh-leaf-ochre" : "yh-leaf";
            var mid = In(f, 0.5f, 0.5f);
            m.Zone(Part("soft rows", mid.x, mid.y));
            var many = Mathf.FloorToInt((wide - 3f) / apart);
            for (var r = 0; r < many; r++)
            {
                float v = (1.5f + (r + 0.5f) * apart) / wide, half = apart * 0.32f;
                var side = (f.d - f.a).normalized;
                var row = r;
                m.Grid(look, Mathf.CeilToInt(far / (road < 45f ? 2f : 6f)), 2, (u, w) =>
                {
                    var p = In(f, Mathf.Clamp(u, 0.02f, 0.98f), v) + side * ((w - 0.5f) * 2f * half);
                    var bump = 0.55f + 0.75f * Hash(Mathf.Round(u * far), row, f.seed % 71);
                    var k = Free(p.x, p.y);
                    return new Vector3(p.x, land.Bed(p.x, p.y) + (k <= 0f ? -0.3f : high * k * bump * Mathf.Sin(w * Mathf.PI)) - 0.02f, p.y);
                }, (u, w) => new Vector2(u * far, w * apart + row), _ => Vector3.up);
            }
        }

        void Sheaves(ArtMesh m, Field f)
        {
            for (var i = 0; i < 14; i++)
            {
                var p = In(f, 0.1f + 0.8f * ((i % 7) + 0.4f * Hash(i, 1f, f.seed % 53)) / 7f, i < 7 ? 0.32f : 0.68f);
                if (Free(p.x, p.y) < 1f) continue;
                Sheaf(m, p.x, p.y, 1.1f + 0.4f * Hash(i, 2f, f.seed % 53));
            }
        }

        /// Three bundles leaning on one another.
        void Sheaf(ArtMesh m, float x, float z, float high)
        {
            m.Zone(Part("soft sheaves", x, z));
            for (var k = 0; k < 3; k++)
            {
                float a = k * 2.094f + x;
                Vector3 foot = On(x + Mathf.Cos(a) * high * 0.34f, z + Mathf.Sin(a) * high * 0.34f), top = On(x, z, high);
                m.Limb("yh-straw", foot, Vector3.Lerp(foot, top, 0.62f), high * 0.21f, high * 0.10f, Vector3.zero, 7);
                m.Limb("yh-straw", Vector3.Lerp(foot, top, 0.6f), top + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * high * 0.1f, high * 0.09f, high * 0.24f, Vector3.zero, 7);
            }
        }

        /// What divides one field from the next. Only two sides of each are drawn, since the others are its neighbors'.
        void Edges(ArtMesh m, Field f, float road)
        {
            for (var s = 0; s < 2; s++)
            {
                Vector2 a = s == 0 ? f.a : f.d, b = s == 0 ? f.b : f.a;
                var mid = (a + b) * 0.5f;
                Balk(m, a, b);
                float pick = Hash(f.seed, 20f + s, 3f), near = land.FromRoad(mid.x, mid.y);
                if (pick < 0.17f) Hedge(m, a, b, 1.6f + 2.2f * Hash(f.seed, 22f, 3f), f.seed + s);
                else if (pick < 0.23f) Break(m, a, b, f.seed + s);
                else if (pick < 0.42f && near < 90f) Fence(m, a, b, f.seed + s);
            }
        }

        void Balk(ArtMesh m, Vector2 a, Vector2 b)
        {
            var far = (b - a).magnitude;
            Vector2 way = (b - a) / far, side = new Vector2(-way.y, way.x);
            m.Zone(Part("land", (a.x + b.x) * 0.5f, (a.y + b.y) * 0.5f));
            m.Grid("yh-grass", Mathf.CeilToInt(far / 4f), 2, (u, v) =>
            {
                var p = a + way * (u * far) + side * ((v - 0.5f) * (1.5f + Mathf.PerlinNoise(u * far * 0.2f, a.x)));
                // Down under a road it comes to: the road's sides lie lower than its own middle.
                var road = 0.4f * Mathf.InverseLerp(7f, 3.6f, land.FromRoad(p.x, p.y));
                return new Vector3(p.x, land.Bed(p.x, p.y) + (v == 0.5f ? 0.16f : -0.06f) - road - 1.5f * Under(p.x, p.y), p.y);
            }, (u, v) => new Vector2(v * 2f, u * far), _ => Vector3.up);
        }

        /// A hedge: a long dark body with leaves standing off it.
        void Hedge(ArtMesh m, Vector2 a, Vector2 b, float high, int seed)
        {
            var far = (b - a).magnitude;
            Vector2 way = (b - a) / far, side = new Vector2(-way.y, way.x);
            m.Zone(Part("soft hedges", (a.x + b.x) * 0.5f, (a.y + b.y) * 0.5f));
            Vector3 At(float d, float w, float over)
            {
                var c = a + way * d;
                var k = Free(c.x, c.y) * Mathf.Clamp01(Mathf.Min(d, far - d) / 2f);
                float ang = w * Mathf.PI, big = (0.72f + 0.6f * Mathf.PerlinNoise(d * 0.21f + seed % 100, w * 1.7f)) * over;
                var p = c + side * (Mathf.Cos(ang) * high * 0.42f * big * k);
                return new Vector3(p.x, land.Bed(p.x, p.y) + (k <= 0.02f ? -0.4f : high * big * k * Mathf.Sin(ang) - 0.05f), p.y);
            }
            m.Grid("yh-leaf-dark", Mathf.CeilToInt(far / 1.8f), 6, (u, w) => At(u * far, w, 1f), (u, w) => new Vector2(w * high * 2f, u * far), p => { var on = new Vector2(p.x, p.z) - a; var off = on - way * Vector2.Dot(on, way); return new Vector3(off.x, 0.4f, off.y); });
            var many = Mathf.RoundToInt(far * (land.FromRoad((a.x + b.x) * 0.5f, (a.y + b.y) * 0.5f) < 120f ? 5f : 1f));
            for (var i = 0; i < many; i++)
            {
                float d = far * Hash(i, 1f, seed % 211), w = 0.06f + 0.88f * Hash(i, 2f, seed % 211);
                var c = a + way * d;
                if (Free(c.x, c.y) < 0.9f) continue;
                var at = At(d, w, 1.05f);
                Leaf(m, i % 4 == 0 ? "yh-leaf" : "yh-leaf-dark", at, (new Vector3(side.x, 0f, side.y) * Mathf.Cos(w * Mathf.PI) + Vector3.up * Mathf.Sin(w * Mathf.PI)).normalized, 0.55f, 0.15f, seed + i);
            }
        }

        /// Cypresses in a row, planted against the mistral.
        void Break(ArtMesh m, Vector2 a, Vector2 b, int seed)
        {
            var far = (b - a).magnitude;
            for (var d = 3f; d < far - 3f; d += 3.4f + 1.2f * Hash(d, 1f, seed % 87))
            {
                var p = Vector2.Lerp(a, b, d / far);
                if (Free(p.x, p.y) >= 1f) Cypress(m, p.x, p.y, 7f + 5f * Hash(d, 2f, seed % 87), seed + (int)d);
            }
        }

        /// Reeds set side by side and tied, leaning a little, as in his harvest.
        void Fence(ArtMesh m, Vector2 a, Vector2 b, int seed)
        {
            var far = Mathf.Min((b - a).magnitude, 90f);
            Vector2 way = (b - a).normalized;
            float turn = -Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg;
            m.Zone(Part("soft fences", (a.x + b.x) * 0.5f, (a.y + b.y) * 0.5f));
            for (var d = 0f; d < far; d += 0.17f)
            {
                var p = a + way * d;
                if (Free(p.x, p.y) < 0.7f) continue;
                float high = 1.05f + 0.35f * Hash(d, 1f, seed % 87) + 0.15f * Mathf.Sin(d * 0.4f), lean = 0.16f * (Hash(d, 2f, seed % 87) - 0.4f);
                Vector3 foot = On(p.x, p.y, -0.1f), top = foot + new Vector3(way.x * lean, high, way.y * lean), half = new Vector3(way.x, 0f, way.y) * 0.05f;
                m.Tone = new Vector4(0.7f * (Hash(d, 3f, seed % 87) - 0.5f), 0f, 0f, 0f);
                m.Sheet(Hash(d, 4f, seed % 87) < 0.2f ? "yh-lilac" : "yh-pine", foot - half, top - half * 0.7f, top + half * 0.7f, foot + half);
            }
            m.Tone = Vector4.zero;
            for (var d = 0f; d < far - 4f; d += 4f)
            {
                Vector2 p = a + way * d, q = p + way * 4f;
                if (Free(p.x, p.y) >= 0.7f && Free(q.x, q.y) >= 0.7f) m.Bar("yh-wood", On(p.x, p.y, 0.8f), On(q.x, q.y, 0.8f), 0.05f);
            }
        }

        /// White farms with red roofs, standing in from the road, each with its cypresses and its stack.
        void Farms(ArtMesh m)
        {
            var made = new List<Vector2>();
            foreach (var f in fields)
            {
                var at = In(f, 0.22f, 0.3f);
                var road = land.FromRoad(at.x, at.y);
                if (road < 24f || road > 170f || Hash(f.seed, 30f, 3f) > 0.3f || land.Ground(at.x, at.y) > 26f) continue;
                if (Free(at.x, at.y) < 1f || Free(at.x + 16f, at.y) < 1f || Free(at.x - 14f, at.y) < 1f || Free(at.x, at.y + 12f) < 1f || Free(at.x, at.y - 12f) < 1f || made.Exists(o => (o - at).sqrMagnitude < 190f * 190f)) continue;
                made.Add(at);
                var yaw = 20f * (Hash(f.seed, 31f, 3f) - 0.5f) + (f.seed % 2 == 0 ? 0f : 90f);
                var turn = Quaternion.Euler(0f, yaw, 0f);
                Vector2 By(float x, float z) { var p = turn * new Vector3(x, 0f, z); return at + new Vector2(p.x, p.z); }
                m.Zone(Part("farms", at.x, at.y));
                House(m, at.x, at.y, 13f, 7.5f, 5.8f, yaw, f.seed % 977, "yh-white");
                var barn = By(11.5f, 0.6f);
                House(m, barn.x, barn.y, 10f, 6f, 3.2f, yaw, f.seed % 971, "yh-butter");
                var back = By(-9f, 7f);
                House(m, back.x, back.y, 6f, 5f, 2.8f, yaw + 90f, f.seed % 967, "yh-white");
                for (var i = 0; i < 4; i++) { var p = By(-11f + i * 2.6f, -9f); Cypress(m, p.x, p.y, 9f + 4f * Hash(i, 32f, f.seed % 53), f.seed + i); }
                var shade = By(6f, -8f);
                Tree(m, "yh-leaf", shade.x, shade.y, 9f, 3.6f, f.seed);
                var stack = By(18f, 8f);
                Stack(m, stack.x, stack.y, 4.6f);
            }
            Debug.Log("LUCID land: " + fields.Count + " fields and " + made.Count + " farms");
        }

        /// A stack of straw, round and heavy, thatched at the top, with a ladder against it.
        void Stack(ArtMesh m, float x, float z, float high)
        {
            m.Zone(Part("stacks", x, z));
            var foot = On(x, z, -0.25f);
            Vector3 P(float a, float v)
            {
                var r = high * (v < 0.55f ? 0.60f + 0.10f * Mathf.Sin(v / 0.55f * 2.4f) : Mathf.Lerp(0.70f, 0.03f, Mathf.Pow((v - 0.55f) / 0.45f, 1.25f))) * (1f + 0.05f * Mathf.PerlinNoise(a * 1.4f + x, v * 5f));
                return foot + new Vector3(Mathf.Cos(a) * r, v * high * 1.12f, Mathf.Sin(a) * r);
            }
            m.Grid("yh-wheat", 20, 5, (u, v) => P(u * 6.2832f, v * 0.55f), (u, v) => new Vector2(u * high * 3.8f, v * high), p => new Vector3(p.x - foot.x, 0f, p.z - foot.z));
            m.Grid("yh-ochre", 20, 5, (u, v) => P(u * 6.2832f, 0.55f + v * 0.45f) + Vector3.up * 0.02f, (u, v) => new Vector2(v * high * 1.2f, u * high * 3.8f), p => new Vector3(p.x - foot.x, 1.5f, p.z - foot.z));
            m.Zone(Part("soft straw", x, z));
            for (var i = 0; i < 110; i++)
            {
                float a = 6.2832f * Hash(i, 1f, x), v = 0.05f + 0.85f * Hash(i, 2f, x);
                Vector3 at = P(a, v), out_ = new Vector3(Mathf.Cos(a), 0.2f, Mathf.Sin(a)), down = (P(a, v - 0.05f) - at).normalized, side = Vector3.Cross(out_, down).normalized * 0.05f;
                at += out_ * 0.04f;
                m.Sheet("yh-straw", at - side, at + down * 0.5f - side + out_ * 0.1f, at + down * 0.5f + side + out_ * 0.1f, at + side);
            }
            // The ladder.
            float at_ = x * 0.7f;
            Vector3 lean = P(at_, 0.62f), base_ = foot + new Vector3(Mathf.Cos(at_), 0f, Mathf.Sin(at_)) * high * 1.02f + Vector3.up * 0.25f, over = new Vector3(-Mathf.Sin(at_), 0f, Mathf.Cos(at_)) * 0.22f;
            foreach (var s in new[] { -1f, 1f }) m.Bar("yh-wood", base_ + over * s, lean + over * s + (lean - base_) * 0.1f, 0.06f);
            for (var k = 1; k < 11; k++) m.Bar("yh-wood", Vector3.Lerp(base_, lean, k / 11f) - over, Vector3.Lerp(base_, lean, k / 11f) + over, 0.04f);
        }
    }
}
