using System.Collections.Concurrent;
using System.Collections.Generic;
using UnityEngine;
using Tasks = System.Threading.Tasks;

namespace Lucid.Art
{
    /// The land in plain form: ground, river, roads, hills and simple shapes where the places will stand. It is here to
    /// judge size, distance and light by, and it is what lies between the finished places.
    public sealed partial class PlainLand
    {
        const float West = -960f, East = 2560f, South = -960f, North = 960f, Cell = 8f;
        readonly PainterLand land;

        public PlainLand(PainterLand land) => this.land = land;

        static float Hash(float a, float b, float c) => Mathf.Repeat(Mathf.Sin(a * 12.9898f + b * 78.233f + c * 37.719f) * 43758.5453f, 1f);
        Vector3 On(float x, float z, float up = 0f) => new Vector3(x, land.Ground(x, z) + up, z);

        volatile bool gone;
        Tasks.Task painting, firming;
        // Painted and not yet shown, and the one being shown now.
        readonly ConcurrentQueue<ArtMesh> done = new ConcurrentQueue<ArtMesh>();
        ArtMesh showing;
        /// Whole, with everything solid that should be.
        public bool Whole { get; private set; }

        /// All at once, for a picture or a test.
        public void Build(Transform root)
        {
            foreach (var _ in Rise(root, false)) { }
        }

        /// While someone already stands on the road under the sky: painted on other threads, and shown part by part.
        /// An empty word means there is nothing to do yet but wait.
        public IEnumerable<string> Rise(Transform root, bool behind)
        {
            var first = new ArtMesh();
            first.Zone("sky");
            first.Ball("sn-sky", Vector3.zero, Vector3.one, 0, 0f, true, 24, 48);
            Water(first);
            Roads(first);
            foreach (var part in first.Raise(root)) if (!behind) yield return part.name;
            if (behind) yield return "road";

            var parts = new List<System.Action<ArtMesh>> { Far, Trees, Town, Marks, Afar, Farms, Pavement, Orchard, Harvest, Bridge, Tombs, Planes, Vines, Sower, Abbey, Finds };
            var some = new Tasks.ParallelOptions { MaxDegreeOfParallelism = behind ? Mathf.Max(2, SystemInfo.processorCount / 2) : -1 };
            var ready = false;
            void Paint()
            {
                Lay();
                for (var i = 0; i < fields.Count; i += 48) { int from = i; parts.Add(m => Fields(m, from, Mathf.Min(from + 48, fields.Count))); }
                Tasks.Parallel.For(0, parts.Count, some, i =>
                {
                    if (gone) return;
                    var m = new ArtMesh();
                    parts[i](m);
                    m.Prepare();
                    done.Enqueue(m);
                    if (gone) Empty();
                });
                ready = true;
            }
            painting = Tasks.Task.Run(Paint);
            if (!behind) painting.GetAwaiter().GetResult();
            var solid = new List<MeshFilter>();
            while (true)
            {
                var last = painting.IsCompleted;
                while (done.TryDequeue(out showing))
                    foreach (var part in showing.Raise(root))
                    {
                        if (ArtMesh.Solid(part)) solid.Add(part);
                        yield return part.name;
                    }
                if (last) break;
                yield return "";
            }
            painting.GetAwaiter().GetResult();
            if (!ready) yield break;
            var ids = solid.ConvertAll(part => part.sharedMesh.GetInstanceID());
            firming = Tasks.Task.Run(() => Tasks.Parallel.ForEach(ids, some, (id, loop) => { if (gone) loop.Stop(); else Physics.BakeMesh(id, false); }));
            while (behind && !firming.IsCompleted) yield return "";
            firming.GetAwaiter().GetResult();
            foreach (var part in solid)
            {
                part.gameObject.AddComponent<MeshCollider>().sharedMesh = part.sharedMesh;
                yield return "solid " + part.name;
            }
            Whole = true;
        }

        /// Gives back what was painted and will not be shown. Whoever comes last does it, the painter or the one who leaves.
        void Empty()
        {
            while (done.TryDequeue(out var m)) m.Drop();
        }

        /// Call before its shapes are taken away: no other thread may still be reading one.
        public void Leave()
        {
            gone = true;
            showing?.Drop();
            showing = null;
            Empty();
            try { firming?.Wait(); }
            catch (System.AggregateException) { }
        }

        bool InTown(float x, float z) => x > -620f && x < -140f && z > -560f && z < -30f || x > -61f && x < 21f && z > 14f && z < 113f;

        /// Past the fields, coarser: the plain going on, and the hills.
        void Far(ArtMesh m)
        {
            m.Zone("far land");
            const float Big = 160f;
            for (var x = West - 8f * Big; x < East + 8f * Big; x += Big)
            for (var z = South - 7f * Big; z < North + 8f * Big; z += Big)
            {
                if (x + Big > West + 1f && x < East - 1f && z + Big > South + 1f && z < North - 1f && x >= West - 1f && x + Big <= East + 1f && z >= South - 1f && z + Big <= North + 1f) continue;
                float x0 = x, z0 = z;
                m.Grid(land.Ground(x + 80f, z + 80f) > 25f ? "yh-hills" : "yh-lawn", 8, 8, (u, v) =>
                {
                    float px = x0 + u * Big, pz = z0 + v * Big;
                    // Under the fields where the two lie over each other, so that only one of them is seen.
                    var under = px > West && px < East && pz > South && pz < North ? 1.5f : 0f;
                    return new Vector3(px, land.Bed(px, pz) - under, pz);
                }, (u, v) => new Vector2(z0 + v * Big, x0 + u * Big), _ => Vector3.up);
            }
            Rim(m, West - 8f * Big, East + 8f * Big, South - 7f * Big, North + 8f * Big);
        }

        /// Blue hills all around, where the land would otherwise be seen to end. Nobody can walk there.
        void Rim(ArtMesh m, float west, float east, float south, float north)
        {
            const float Deep = 1100f;
            Vector2[] corner = { new Vector2(west, south), new Vector2(east, south), new Vector2(east, north), new Vector2(west, north) };
            var middle = new Vector2((west + east) * 0.5f, (south + north) * 0.5f);
            for (var side = 0; side < 4; side++)
            {
                Vector2 a = corner[side], b = corner[(side + 1) % 4];
                var out_ = side == 0 ? Vector2.down : side == 1 ? Vector2.right : side == 2 ? Vector2.up : Vector2.left;
                var long_ = (b - a).magnitude;
                m.Zone("far rim " + side);
                m.Grid("yh-hills", Mathf.CeilToInt(long_ / 90f), 12, (u, v) =>
                {
                    var on = Vector2.Lerp(a, b, u);
                    // At a corner both sides go out along the same line, so there is no gap between them.
                    var turn = Mathf.Pow(Mathf.Abs(u * 2f - 1f), 8f);
                    var way = Vector2.Lerp(out_, (on - middle).normalized, turn).normalized;
                    var p = on + way * (Deep * v);
                    var ridge = 0.55f + 0.75f * Mathf.PerlinNoise(p.x * 0.0011f + 40f, p.y * 0.0011f + 40f) + 0.25f * Mathf.PerlinNoise(p.x * 0.006f + 9f, p.y * 0.006f + 9f);
                    return new Vector3(p.x, Mathf.Lerp(land.Bed(on.x, on.y), 0f, v) - 1f + 95f * ridge * Mathf.Sin(Mathf.PI * Mathf.Min(1f, v * 1.15f) * 0.5f), p.y);
                }, (u, v) => new Vector2(v * Deep, u * long_), _ => Vector3.up);
            }
        }

        void Water(ArtMesh m)
        {
            m.Zone("soft water");
            var y = land.river.level;
            m.Grid("yh-blue", 60, 60, (u, v) => new Vector3(Mathf.Lerp(-1500f, 640f, u), y, Mathf.Lerp(-900f, 1900f, v)), (u, v) => new Vector2(v * 2800f, u * 2140f), _ => Vector3.up);
        }

        void Roads(ArtMesh m)
        {
            m.Zone("land");
            void Strip(float[] p, float wide)
            {
                for (var i = 0; i + 3 < p.Length; i += 2)
                {
                    Vector2 a = new Vector2(p[i], p[i + 1]), b = new Vector2(p[i + 2], p[i + 3]), way = (b - a).normalized, side = new Vector2(way.y, -way.x) * wide * 0.5f;
                    var far = (b - a).magnitude;
                    // A little past each end, so that two stretches close over a bend.
                    a -= way * (wide * 0.35f);
                    b += way * (wide * 0.35f);
                    m.Grid("yh-dab-pale", Mathf.Max(2, Mathf.CeilToInt(far / 3f)), 4, (u, v) =>
                    {
                        var at = Vector2.Lerp(a, b, u) + side * (v * 2f - 1f);
                        return On(at.x, at.y, 0.18f - 0.10f * Mathf.Abs(v * 2f - 1f));
                    }, (u, v) => new Vector2(u * far, v * wide), _ => Vector3.up);
                }
            }
            foreach (var r in land.roads) Strip(r.points, 5f);
            var p = land.Of("night-road");
            Vector2 s0 = PainterLand.Out(p, 0f, -34f), s1 = PainterLand.Out(p, 2f, 10f), s2 = PainterLand.Out(p, 14f, 62f);
            Strip(new[] { s0.x, s0.y, s1.x, s1.y, s2.x, s2.y }, 5f);
        }

        void Trees(ArtMesh m)
        {
            var k = 0;
            // Planes along the roads, as on every road out of Arles, and a cypress here and there.
            foreach (var r in land.roads)
                for (var i = 0; i + 3 < r.points.Length; i += 2)
                {
                    Vector2 a = new Vector2(r.points[i], r.points[i + 1]), b = new Vector2(r.points[i + 2], r.points[i + 3]), way = (b - a).normalized, side = new Vector2(way.y, -way.x);
                    for (var d = 9f; d < (b - a).magnitude - 6f; d += 17f)
                    {
                        k++;
                        var at = a + way * d + side * ((k % 2 == 0 ? 5.6f : -5.6f) + Hash(k, 1f, 2f));
                        if (Close(at.x, at.y, 1f) || InTown(at.x, at.y)) continue;
                        if (k % 5 == 0) Cypress(m, at.x, at.y, 11f + 5f * Hash(k, 2f, 2f), k);
                        else Tree(m, "yh-leaf", at.x, at.y, 7f + 3f * Hash(k, 3f, 2f), 2.6f, k);
                    }
                }
            void Within(string id, int many, string look, float high, float wide)
            {
                var p = land.Of(id);
                for (var i = 0; i < many; i++)
                {
                    float u = Hash(i, 4f, many), v = Hash(i, 5f, many);
                    var at = PainterLand.Out(p, Mathf.Lerp(p.bounds[0] + 3f, p.bounds[1] - 3f, u), Mathf.Lerp(p.bounds[2] + 3f, p.bounds[3] - 3f, v));
                    if (land.FromRoad(at.x, at.y) > 5f) Tree(m, look, at.x, at.y, high * (0.8f + 0.4f * Hash(i, 6f, many)), wide, 300 + i);
                }
            }
            Within("olive-trees", 26, "yh-leaf", 5f, 2.4f);
            Within("poets-garden", 14, "yh-leaf-ochre", 8f, 3.2f);
            var road = PainterLand.Out(land.Of("night-road"), -4.5f, 14f);
            Cypress(m, road.x, road.y, 19f, 901);
            Cypress(m, road.x + 1.6f, road.y + 1f, 16f, 902);
            var hill = land.Of("starry-night");
            Cypress(m, hill.x + 13.9f, hill.z + 8f, 22f, 903);
            Cypress(m, hill.x + 15.6f, hill.z + 9f, 15f, 904);
        }

        /// True on a road, or in or beside a place.
        bool Close(float x, float z, float by)
        {
            if (land.FromRoad(x, z) < by + 3f) return true;
            foreach (var p in land.places) if (PainterLand.Off(p, x, z) < by) return true;
            foreach (var p in land.finds) if (PainterLand.Off(p, x, z) < by - 1f) return true;
            return false;
        }

        static readonly string[] Walls = { "yh-white", "yh-pale", "yh-violet", "yh-terra", "yh-butter", "yh-pink" };

        void House(ArtMesh m, float x, float z, float wide, float deep, float high, float yaw, int seed, string wall = null)
        {
            var turn = Quaternion.Euler(0f, yaw, 0f);
            var at = On(x, z);
            wall = wall ?? Walls[Mathf.FloorToInt(Hash(seed, 1f, 9f) * 5.99f)];
            m.Box(wall, at + Vector3.up * (high * 0.5f - 0.5f), new Vector3(wide, high + 1f, deep), yaw);
            Vector3 P(float px, float py, float pz) => at + turn * new Vector3(px * (wide * 0.5f + 0.3f), py, pz * (deep * 0.5f + 0.3f));
            var up = high + deep * 0.22f;
            m.Quad("yh-roof", P(-1f, high, -1f), P(-1f, up, 0f), P(1f, up, 0f), P(1f, high, -1f), at + Vector3.up * 99f - turn * Vector3.forward * 50f);
            m.Quad("yh-roof", P(-1f, high, 1f), P(-1f, up, 0f), P(1f, up, 0f), P(1f, high, 1f), at + Vector3.up * 99f + turn * Vector3.forward * 50f);
            for (var side = -1; side <= 1; side += 2)
            {
                Vector3 G(float py, float pz) => at + turn * new Vector3(side * wide * 0.5f, py, pz);
                m.Quad(wall, G(high, -deep * 0.5f), G(up - 0.06f, 0f), G(high, deep * 0.5f), G(high, deep * 0.5f), at + turn * new Vector3(side * 99f, high, 0f));
            }
            var floors = Mathf.Max(1, Mathf.RoundToInt(high / 3.1f));
            for (var side = -1; side <= 1; side += 2)
            for (var f = 0; f < floors; f++)
            for (var w = -wide * 0.5f + 1.6f; w < wide * 0.5f - 1f; w += 2.7f)
                m.Box(Hash(seed + w, f, side) > 0.55f ? "yh-lemon" : "yh-pane", at + turn * new Vector3(w, 1.6f + f * 3f, side * (deep * 0.5f + 0.02f)), new Vector3(0.95f, 1.4f, 0.08f), yaw);
        }

        void Town(ArtMesh m)
        {
            var built = new List<Plot>();
            Streets(m, built);
            m.Zone("town");
            var k = 0;
            for (var x = -610f; x < -120f; x += 24f)
            for (var z = -550f; z < -50f; z += 21f)
            {
                k++;
                float hx = x + 5f * Hash(k, 1f, 1f), hz = z + 3f * Hash(k, 2f, 1f), wide = 13f + 6f * Hash(k, 3f, 1f);
                var clear = true;
                for (var i = -1; i <= 1; i++)
                for (var j = -1; j <= 1; j++) clear &= !Close(hx + i * wide * 0.5f, hz + j * 5f, 1.5f) && !land.Wet(hx + i * (wide * 0.5f + 9f), hz + j * 14f);
                clear &= Free(new Plot { at = new Vector2(hx, hz), half = new Vector2(wide * 0.5f, 4.5f), along = Vector2.right, front = Vector2.up }, built, 1.2f);
                if (clear) House(m, hx, hz, wide, 9f, 6f + 4f * Hash(k, 4f, 1f), 0f, k);
            }
        }

        /// The big shape of each place that is built, where it will stand.
        void Marks(ArtMesh m)
        {
            m.Zone("marks");
            // The Yellow House, the shop beside it, the hotel behind and the railway bridge.
            House(m, -12.4f, 26.5f, 8.4f, 10f, 6.5f, 0f, 501, "yh-butter");
            House(m, -19.6f, 26.5f, 6f, 10f, 6.2f, 0f, 502, "yh-pink");
            House(m, -16f, 52f, 11f, 20f, 9f, 0f, 503, "yh-white");
            m.Box("yh-bridge", new Vector3(-28f, 2.6f, 84f), new Vector3(56f, 6.2f, 8f));
            m.Box("yh-bridge", new Vector3(20f, 2.6f, 84f), new Vector3(22f, 6.2f, 8f));
            m.Box("yh-bridge", new Vector3(4.5f, 5.2f, 84f), new Vector3(10f, 1f, 8f));
            var c = land.Of("cafe-terrace");
            House(m, c.x + 9f, c.z - 10f, 12f, 13f, 9f, 0f, 510, "yh-butter");
            m.Box("yh-lemon", new Vector3(c.x + 1f, 3.4f, c.z - 10f), new Vector3(4f, 0.2f, 11f));
            for (var i = 0; i < 4; i++)
            {
                House(m, c.x + 7f, c.z - 28f - i * 13f, 11f, 11f, 9f + i % 2, 0f, 520 + i);
                House(m, c.x - 10f, c.z - 28f - i * 13f, 10f, 11f, 8f + i % 3, 0f, 530 + i);
            }
            // The village in the valley, its steeple, and the asylum.
            var s = land.Of("starry-night");
            for (var i = 0; i < 34; i++)
            {
                float a = Hash(i, 1f, 7f) * 6.283f, r = 14f + 42f * Hash(i, 2f, 7f);
                House(m, s.x + 119f + r * Mathf.Cos(a), s.z - 26f + r * 1.2f * Mathf.Sin(a), 8f, 6f, 3.6f, 90f * (i % 2) + 12f, 600 + i);
            }
            var church = On(s.x + 119f, s.z - 14f);
            m.Box("yh-violet", church + Vector3.up * 6f, new Vector3(5f, 14f, 5f));
            m.Post("yh-gray", church + Vector3.up * 13f, 2.4f, 19f, 8, 0.05f);
            House(m, s.x - 76f, s.z + 6f, 40f, 9f, 7f, 90f, 640, "yh-white");
            var f = land.Of("rising-sun");
            var front = PainterLand.Out(f, -6f, -7.4f);
            House(m, front.x, front.y, 40f, 8f, 7f, 90f, 641, "yh-white");
            // The wall around the field: up both sides, and across its far end but for the gate.
            void Wall(Vector2 a, Vector2 b)
            {
                Vector2 way = b - a, face = (PainterLand.Out(f, way.y, -way.x) - new Vector2(f.x, f.z)).normalized;
                m.Grid("yh-stone", 30, 1, (u, v) => { var own = a + way * u; var at = PainterLand.Out(f, own.x, own.y); return On(at.x, at.y, v * 1.7f - 0.1f); }, (u, v) => new Vector2(u * way.magnitude, v * 1.7f), _ => new Vector3(face.x, 0f, face.y));
            }
            Wall(new Vector2(-26f, 0f), new Vector2(-26f, 45.9f));
            Wall(new Vector2(-26f, 45.9f), new Vector2(10f, 45.9f));
            Wall(new Vector2(13f, 45.9f), new Vector2(36f, 45.9f));
            Wall(new Vector2(36f, 45.9f), new Vector2(36f, 0f));
        }
    }
}
