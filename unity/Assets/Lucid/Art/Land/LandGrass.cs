using System.Collections.Generic;
using Tasks = System.Threading.Tasks;
using UnityEngine;

namespace Lucid.Art
{
    /// The blade grass and the breeze of the painted places, on the open land. They are the very same ones (`ArtGrass`,
    /// `ArtBreeze`): only which stretch of land they know of is decided here. A map of the whole land would take hundreds of
    /// megabytes, so there is one of the stretch around the person, and the next is made on other threads before they reach its edge.
    public sealed class LandGrass
    {
        const float Half = 72f, Step = 0.3f, Grid = 6f;     // how far a stretch goes each way, and the squares ArtGrass lays blades in
        const float Move = 22f;                              // how far from its middle one is when the next is begun

        sealed class Stretch
        {
            public Vector2 middle;
            public ArtGrass meadow, wheat;
            public Tasks.Task work;
            public IEnumerator<string> rising;
            volatile bool gone;

            /// Its maps are some megabytes: they are asked for here, on another thread, since the one that draws would stand still for them.
            public void Map(PlainLand land, Rect over, Tasks.ParallelOptions some)
            {
                meadow = new ArtGrass(over, Step);
                wheat = new ArtGrass(over, Step);
                var grown = land.Grown(over);
                if (!gone) meadow.Map((x, z) => grown(x, z, false), some);
                if (!gone) wheat.Map((x, z) => grown(x, z, true), some);
            }

            public void Leave() { gone = true; meadow?.Leave(); wheat?.Leave(); rising = null; }
        }

        public const string Look = "sn-meadow";
        readonly PlainLand land;
        readonly Transform root;
        Stretch here, next;

        /// For a test to read: how often a stretch was laid, and the longest that any part of that held up a frame, in milliseconds.
        public int Laid { get; private set; }
        public double Longest { get; private set; }
        public string LongestPart { get; private set; } = "";
        public Vector2 Middle => here?.middle ?? new Vector2(float.MaxValue, 0f);
        public int Blades => here == null ? 0 : here.meadow.Laid.blades + here.wheat.Laid.blades;

        public LandGrass(PlainLand land, Transform under)
        {
            this.land = land;
            root = new GameObject("Grass").transform;
            root.SetParent(under, false);
        }

        static Vector2 Snap(Vector2 at) => new Vector2(Mathf.Round(at.x / Grid) * Grid, Mathf.Round(at.y / Grid) * Grid);

        void Begin(Vector2 middle)
        {
            var over = new Rect(middle.x - Half, middle.y - Half, Half * 2f, Half * 2f);
            var one = next = new Stretch { middle = middle };
            var some = new Tasks.ParallelOptions { MaxDegreeOfParallelism = Mathf.Clamp(SystemInfo.processorCount / 4, 1, 4) };
            one.work = Tasks.Task.Run(() => one.Map(land, over, some));
        }

        /// The land's own colors are those of day, and at night there is less light on them. Blades shade one another besides, so
        /// after dark theirs are mixed lighter, or a meadow would be a black hole in the ground around it.
        static string Mix(string day, string night, float dark) => "#" + ColorUtility.ToHtmlStringRGB(Color.Lerp(ArtMaterials.Hex(day), ArtMaterials.Hex(night), dark));

        /// The ground is painted in broad flat strokes that hold more light than a mat of blades does, after dark above all.
        static Vector4 Meet(string ground, float dark)
        {
            Vector4 c = ArtMaterials.Hex(ground).linear * Mathf.Lerp(1.3f, 1.9f, dark);
            c.w = 1f;
            return c;
        }

        IEnumerator<string> Rise(Stretch one)
        {
            var dark = Mathf.InverseLerp(1f, 0.42f, LandLight.Dim(land.Hour(one.middle)));
            var green = new ArtGrass.Colors { deep = Mix("#4c6628", "#789c44", dark), leaf = Mix("#6c9034", "#a4d054", dark), light = Mix("#b0c652", "#f0fc84", dark), dry = Mix("#d2c25c", "#fcf07c", dark), shine = Mix("#f6f4c0", "#f4fce4", dark), meet = Meet(Mix("#a4b45c", "#a4aa70", dark), dark) };
            var gold = new ArtGrass.Colors { deep = Mix("#7c6426", "#b49438", dark), leaf = Mix("#b49434", "#ecc048", dark), light = Mix("#ecc84c", "#fff080", dark), dry = Mix("#d8a838", "#fcd45c", dark), shine = Mix("#fff0b0", "#fffce0", dark) };
            foreach (var part in one.meadow.Raise(root, Look, green)) yield return part;
            foreach (var part in one.wheat.Raise(root, Look, gold, true)) yield return part;
            // Laid over the old stretch before that goes: where both are, they are the same blades. Each in a frame of its own.
            one.meadow.Tick(ctx, at);
            yield return "new grass";
            one.wheat.Tick(ctx, at);
            yield return "new wheat";
            var old = here;
            here = one;
            Laid++;
            old?.meadow.Leave();
            yield return "old grass gone";
            old?.wheat.Leave();
            yield return "old wheat gone";
        }

        // As of this frame, for what is laid over several.
        ArtContext ctx;
        Vector3 at;

        /// `at` is where the person is, and `way` where they are being carried, so that a stretch reaches farther ahead of them.
        public void Tick(ArtContext ctx, Vector3 at, Vector3 way)
        {
            (this.ctx, this.at) = (ctx, at);
            var began = Time.realtimeSinceStartupAsDouble;
            var part = "blades";
            var spot = new Vector2(at.x, at.z);
            if (next == null && (here == null || (spot - here.middle).magnitude > Move)) Begin(Snap(spot + new Vector2(way.x, way.z) * 14f));
            else if (next != null && next.work.IsCompleted)
            {
                if (next.work.IsFaulted) { Debug.LogException(next.work.Exception); next.Leave(); next = null; return; }
                // Someone who has jumped across the land is not shown the stretch they came from.
                if (next != here && (spot - next.middle).magnitude > Half * 0.6f) { next.Leave(); next = null; return; }
                next.rising ??= Rise(next);
                // One part a frame.
                if (next.rising.MoveNext()) part = next.rising.Current;
                else next = null;
            }
            if (here != null)
            {
                here.meadow.Tick(ctx, at);
                here.wheat.Tick(ctx, at);
            }
            var took = (Time.realtimeSinceStartupAsDouble - began) * 1000.0;
            if (took > Longest) { Longest = took; LongestPart = part; }
        }

        public void Leave()
        {
            foreach (var one in new[] { here, next })
            {
                if (one == null) continue;
                one.Leave();
                // What it reads must not go away under it.
                try { one.work?.Wait(); } catch (System.AggregateException e) { Debug.LogException(e); }
            }
            here = next = null;
        }
    }

    public sealed partial class PlainLand
    {
        public float Hour(Vector2 at) => land.Hour(at.x, at.y);

        /// What grows at each spot of a stretch: wheat in the wheat fields, long grass on the hill, in the meadows, between the
        /// fields and along the roads, and none in a place, on a road or in the town. It may be asked on any thread.
        public System.Func<float, float, bool, ArtGrass.Spot> Grown(Rect over)
        {
            var near = new List<(Field f, Rect box)>();
            foreach (var f in fields)
            {
                float x0 = Mathf.Min(Mathf.Min(f.a.x, f.b.x), Mathf.Min(f.c.x, f.d.x)), x1 = Mathf.Max(Mathf.Max(f.a.x, f.b.x), Mathf.Max(f.c.x, f.d.x));
                float z0 = Mathf.Min(Mathf.Min(f.a.y, f.b.y), Mathf.Min(f.c.y, f.d.y)), z1 = Mathf.Max(Mathf.Max(f.a.y, f.b.y), Mathf.Max(f.c.y, f.d.y));
                var box = Rect.MinMaxRect(x0, z0, x1, z1);
                if (box.Overlaps(over)) near.Add((f, box));
            }
            // How far inside a field a spot is; less than nothing outside it. Corners go around either way.
            static float Inside(Field f, Vector2 p)
            {
                float least = float.MaxValue, turn = Mathf.Sign((f.b.x - f.a.x) * (f.d.y - f.a.y) - (f.b.y - f.a.y) * (f.d.x - f.a.x));
                void Side(Vector2 a, Vector2 b) { var way = (b - a).normalized; least = Mathf.Min(least, turn * (way.x * (p.y - a.y) - way.y * (p.x - a.x))); }
                Side(f.a, f.b); Side(f.b, f.c); Side(f.c, f.d); Side(f.d, f.a);
                return least;
            }
            return (x, z, wheat) =>
            {
                var spot = new ArtGrass.Spot { height = land.Bed(x, z) };
                var road = land.FromRoad(x, z);
                if (road < 2.7f || land.Wet(x, z) || InTown(x, z)) return spot;
                var free = 1f;
                // An open painting has no edge to its ground: its grass begins where the land's goes on.
                foreach (var p in land.places) if (p.radius <= 0f) free = Mathf.Min(free, Mathf.InverseLerp(0.5f, 2f, PainterLand.Off(p, x, z)));
                foreach (var p in land.finds) free = Mathf.Min(free, Mathf.InverseLerp(0f, 1.5f, PainterLand.Off(p, x, z)));
                if (free <= 0f) return spot;
                var at = new Vector2(x, z);
                Field of = null;
                var deep = 0f;
                foreach (var (f, box) in near)
                {
                    if (!box.Contains(at)) continue;
                    var d = Inside(f, at);
                    if (d <= deep) continue;
                    deep = d;
                    of = f;
                }
                var edge = Mathf.InverseLerp(2.7f, 4f, road) * free;
                if (wheat)
                {
                    if (of == null || of.crop != Crop.Wheat || deep < 0.5f || road < 4.6f) return spot;
                    spot.tall = (0.98f + 0.2f * Hash(of.seed, 9f, 3f) + 0.14f * (Mathf.PerlinNoise(x * 0.31f + 5f, z * 0.31f) - 0.5f)) * edge;
                    spot.lie = ArtGrass.Combed(x, z, Vector2.zero, 48) * 0.42f;
                    return spot;
                }
                // Long where nobody cuts it, short in the fields that were mown, and in tufts among the crops.
                var tuft = Mathf.PerlinNoise(x * 0.42f + 31f, z * 0.42f + 7f);
                var balk = deep < 1f || road < 5.5f;
                if (balk) spot.tall = 0.20f + 0.26f * tuft;
                else if (of != null && of.crop == Crop.Green) spot.tall = 0.18f + 0.30f * Mathf.PerlinNoise(x * 0.06f + 3f, z * 0.06f) + 0.10f * tuft;
                else return spot;
                spot.tall *= edge;
                const float e = 0.6f;
                var down = new Vector2(land.Ground(x - e, z) - land.Ground(x + e, z), land.Ground(x, z - e) - land.Ground(x, z + e)) / (2f * e);
                spot.lie = ArtGrass.Combed(x, z, down, 46);
                return spot;
            };
        }
    }
}
