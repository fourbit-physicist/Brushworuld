using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Art
{
    /// One painter's places on one land: where each stands, how high the ground is, where the river and the roads run, and
    /// what hour it is at any spot. The numbers come from `art/journeys`, through `art/land.py`; its sums are the same as these.
    [Serializable]
    public sealed class PainterLand
    {
        [Serializable] public sealed class Place
        {
            public string id, title, inside;
            public float hour, x, z, yaw, radius;
            public bool built;
            public float[] bounds;
            /// The edges one walks out by, four numbers each: its middle, which way it faces, and half its width. None where that is simply the side the road is on.
            public float[] doors;
        }
        [Serializable] public sealed class Hill { public string of; public float top, drop, until; }
        [Serializable] public sealed class Mound { public float x, z, high, wide; }
        [Serializable] public sealed class Canal { public float wide; public float[] points; }
        [Serializable] public sealed class River { public string of; public float level; public float[] bank; }
        [Serializable] public sealed class Hills { public float high, wide; public float[] crest; }
        [Serializable] public sealed class Road { public string id; public float[] points; }
        [Serializable] public sealed class Stop { public string id; public float x, z; }

        public string id, title;
        public Place[] places;
        /// Spots from his other pictures, met on the way: smaller than a place, and always there.
        public Place[] finds;
        public Mound[] mounds;
        public Canal canal;
        public float[] climb, probes;
        public Hill hill;
        public River river;
        public Hills hills;
        public Road[] roads;
        public Stop[] stops;
        public float speed;

        public static PainterLand Load(string id)
        {
            var text = Resources.Load<TextAsset>("LucidArtLand/" + id);
            return text != null ? JsonUtility.FromJson<PainterLand>(text.text) : null;
        }

        /// Asked for every point of the ground, so it may leave nothing behind for the memory to be swept of.
        public Place Of(string place)
        {
            foreach (var p in places) if (p.id == place) return p;
            return null;
        }

        public static Vector2 Out(Place p, float x, float z)
        {
            float a = p.yaw * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            return new Vector2(p.x + x * c + z * s, p.z - x * s + z * c);
        }

        public static Vector2 Own(Place p, float x, float z)
        {
            float a = p.yaw * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            x -= p.x;
            z -= p.z;
            return new Vector2(x * c - z * s, x * s + z * c);
        }

        /// How far a spot lies outside a place, in meters; 0 inside.
        public static float Off(Place p, float x, float z)
        {
            var at = Own(p, x, z);
            if (p.radius > 0f) return Mathf.Max(0f, at.magnitude - p.radius);
            float dx = Mathf.Max(p.bounds[0] - at.x, at.x - p.bounds[1], 0f), dz = Mathf.Max(p.bounds[2] - at.y, at.y - p.bounds[3], 0f);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        static float Smooth(float a, float b, float v)
        {
            var t = Mathf.Clamp01((v - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        /// How far a spot is from a line of points laid out x, z, x, z.
        public static float FromLine(float[] line, float x, float z, bool closed = false)
        {
            var near = float.MaxValue;
            int n = line.Length / 2;
            for (var i = 0; i < (closed ? n : n - 1); i++)
            {
                var k = (i + 1) % n;
                float ax = line[i * 2], az = line[i * 2 + 1], dx = line[k * 2] - ax, dz = line[k * 2 + 1] - az;
                var t = Mathf.Clamp01(((x - ax) * dx + (z - az) * dz) / (dx * dx + dz * dz));
                float ox = x - ax - t * dx, oz = z - az - t * dz;
                near = Mathf.Min(near, ox * ox + oz * oz);
            }
            return Mathf.Sqrt(near);
        }

        /// The nearest spot on any road, and the two ends of the stretch it lies on.
        public Vector2 OnRoad(Vector2 at, out Vector2 a, out Vector2 b)
        {
            var best = float.MaxValue;
            Vector2 on = at, from = at, to = at;
            foreach (var r in roads)
                for (var i = 0; i + 3 < r.points.Length; i += 2)
                {
                    Vector2 p = new Vector2(r.points[i], r.points[i + 1]), q = new Vector2(r.points[i + 2], r.points[i + 3]), way = q - p;
                    var near = p + way * Mathf.Clamp01(Vector2.Dot(at - p, way) / way.sqrMagnitude);
                    if ((near - at).sqrMagnitude >= best) continue;
                    best = (near - at).sqrMagnitude;
                    on = near;
                    from = p;
                    to = q;
                }
            a = from;
            b = to;
            return on;
        }

        public float FromRoad(float x, float z)
        {
            var near = float.MaxValue;
            foreach (var r in roads) near = Mathf.Min(near, FromLine(r.points, x, z));
            return near;
        }

        /// The land's own height, before any place lays its details on it and without the river's bed.
        public float Ground(float x, float z)
        {
            var last = climb.Length - 2;
            var y = x <= climb[0] ? climb[1] : climb[last + 1];
            for (var i = 0; i < last; i += 2)
                if (x >= climb[i] && x <= climb[i + 2]) y = Mathf.Lerp(climb[i + 1], climb[i + 3], (x - climb[i]) / (climb[i + 2] - climb[i]));
            foreach (var m in mounds) y += m.high * (1f - Smooth(0f, m.wide, new Vector2(x - m.x, z - m.z).magnitude));
            var h = Of(hill.of);
            float r = Mathf.Sqrt((x - h.x) * (x - h.x) + (z - h.z) * (z - h.z)), off = Mathf.Max(0f, r - 3.5f);
            var own = hill.top - hill.drop * (1f - Mathf.Exp(-off * off / (off + 7f) / 42f));
            return Mathf.Lerp(own, y, Smooth(120f, hill.until, r)) + hills.high * (1f - Smooth(0f, hills.wide, FromLine(hills.crest, x, z)))
                * (0.70f + 0.18f * Mathf.Sin(x * 0.0061f + z * 0.0083f) + 0.12f * Mathf.Sin(x * 0.017f - z * 0.0132f));
        }

        public bool Wet(float x, float z)
        {
            if (FromLine(canal.points, x, z) < canal.wide * 0.5f) return true;
            var at = Own(Of(river.of), x, z);
            var b = river.bank;
            var inside = false;
            for (int i = 0, n = b.Length / 2; i < n; i++)
            {
                var k = (i + 1) % n;
                float ax = b[i * 2], az = b[i * 2 + 1], bx = b[k * 2], bz = b[k * 2 + 1];
                if (az > at.y != bz > at.y && at.x < ax + (at.y - az) / (bz - az) * (bx - ax)) inside = !inside;
            }
            return inside;
        }

        /// The same with the river's bed cut into it, a short bank deep.
        public float Bed(float x, float z)
        {
            var y = Ground(x, z);
            if (!Wet(x, z)) return y;
            var in_ = canal.wide * 0.5f - FromLine(canal.points, x, z);
            if (in_ > 0f) return Mathf.Lerp(y, river.level - 1.5f, Smooth(0f, 3f, in_));
            var at = Own(Of(river.of), x, z);
            return Mathf.Lerp(y, river.level - 2.5f, Smooth(0f, 7f, FromLine(river.bank, at.x, at.y, true)));
        }

        /// The time of day at a spot: each place's own inside it, and in between more of whichever is nearer.
        public float Hour(float x, float z)
        {
            float sum = 0f, all = 0f;
            foreach (var some in new[] { places, finds })
                foreach (var p in some)
                {
                    if (!string.IsNullOrEmpty(p.inside)) continue;
                    var off = Off(p, x, z);
                    if (off <= 0f) return p.hour;
                    sum += p.hour / (off * off);
                    all += 1f / (off * off);
                }
            return sum / all;
        }
    }

    /// The light over the whole land at one hour. The land sets it, never a place, so that it can go from one to the next.
    public sealed class LandLight
    {
        readonly float hour;
        readonly Vector3 way;
        readonly Color sun, air, dusk, mist;
        readonly float dusky, thick;
        readonly Color[] sky;
        float night => hour < 19f || hour > 28.6f ? 1f : hour < 22f ? 0.42f : hour < 27f ? 0.24f : 0.42f;

        LandLight(float hour, Vector3 way, Color sun, Color air, Color dusk, float dusky, string mist, float thick, params string[] sky)
        {
            this.hour = hour;
            this.way = way.normalized;
            this.sun = sun.linear;
            this.air = air.linear;
            this.dusk = dusk.linear;
            this.dusky = dusky;
            this.mist = ArtMaterials.Hex(mist).linear;
            this.thick = thick;
            this.sky = Array.ConvertAll(sky, s => ArtMaterials.Hex(s).linear);
        }

        static Color C(float r, float g, float b) => new Color(r, g, b);

        // Where a painting stands at that hour, its place's own light: the house, the café, the river and the hill.
        static readonly LandLight[] Hours =
        {
            new LandLight(17f, new Vector3(-0.60f, 0.45f, -0.66f), C(1f, 0.95f, 0.76f), C(0.36f, 0.42f, 0.44f), C(0.80f, 0.87f, 0.76f), 1f, "#7c9a9c", 0.0011f, "#0a3358", "#104870", "#17588a", "#2368a0", "#4080ae", "#7aa4b8"),
            new LandLight(18.5f, new Vector3(-0.96f, 0.17f, -0.22f), C(1f, 0.74f, 0.44f), C(0.34f, 0.34f, 0.34f), C(0.62f, 0.66f, 0.70f), 1f, "#a89468", 0.0013f, "#3c5c74", "#5c7c7c", "#8c9c70", "#bcb064", "#dcc05c", "#f0d884"),
            new LandLight(21f, new Vector3(-0.35f, 0.70f, 0.55f), C(0.72f, 0.84f, 1f), C(0.24f, 0.32f, 0.50f), C(0.52f, 0.62f, 0.88f), 1f, "#16305c", 0.0018f, "#0b1a44", "#10306c", "#0f4690", "#1c5aa6", "#3f7cb8", "#86aecb"),
            new LandLight(25.5f, new Vector3(0.10f, 0.80f, 0.50f), C(0.52f, 0.62f, 0.72f), C(0.24f, 0.32f, 0.42f), C(0.52f, 0.62f, 0.88f), 1f, "#16304e", 0.0016f, "#0a1a38", "#102a50", "#183c68", "#245480", "#3c7094", "#6890a4"),
            new LandLight(28f, new Vector3(0.80f, 0.50f, -0.20f), C(0.86f, 0.90f, 1f), C(0.20f, 0.25f, 0.40f), C(0.52f, 0.62f, 0.88f), 1f, "#34589c", 0.0008f, "#12225c", "#1e3c8c", "#3060b0", "#5488c4", "#8cb0d0", "#c8d8c8"),
            new LandLight(29f, new Vector3(0.96f, 0.16f, -0.10f), C(1f, 0.86f, 0.56f), C(0.34f, 0.38f, 0.40f), C(0.66f, 0.74f, 0.80f), 1f, "#b4b484", 0.0011f, "#6c98ac", "#8cacac", "#b0bc98", "#d0c87c", "#ecd870", "#f8eca4"),
            new LandLight(33f, new Vector3(0.60f, 0.62f, -0.50f), C(1f, 0.97f, 0.86f), C(0.38f, 0.44f, 0.48f), C(0.74f, 0.84f, 0.88f), 1f, "#94b0b8", 0.0008f, "#4478a8", "#5c90b8", "#7ca8c4", "#9cc0cc", "#c0d4d0", "#e4ecdc"),
        };

        static Texture2D strokes;
        static readonly Vector4[] blues = new Vector4[6], dark = new Vector4[8], nowhere = new Vector4[8];

        /// What a place would set and the plain land has none of: lamps, a baked shade, a wake in the water.
        public static void Quiet()
        {
            for (var i = 0; i < 8; i++) nowhere[i] = new Vector4(0f, -9999f, 0f, 0.01f);
            Shader.SetGlobalVectorArray("_ArtLampPos", nowhere);
            Shader.SetGlobalVectorArray("_ArtLampColor", dark);
            Shader.SetGlobalVector("_ArtShadeOver", Vector4.zero);
            Shader.SetGlobalVector("_ArtCryTune", Vector4.zero);
            Shader.SetGlobalVector("_ArtGround", Vector4.zero);
            Shader.SetGlobalVector("_ArtWake", Vector4.zero);
        }

        /// How much of a place's light the land's own daytime colors take at that hour.
        public static float Dim(float hour)
        {
            var i = 0;
            while (i < Hours.Length - 2 && hour > Hours[i + 1].hour) i++;
            return Mathf.Lerp(Hours[i].night, Hours[i + 1].night, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((hour - Hours[i].hour) / (Hours[i + 1].hour - Hours[i].hour))));
        }

        public static void Set(float hour)
        {
            var i = 0;
            while (i < Hours.Length - 2 && hour > Hours[i + 1].hour) i++;
            LandLight a = Hours[i], b = Hours[i + 1];
            var t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((hour - a.hour) / (b.hour - a.hour)));
            if (strokes == null) strokes = Resources.Load<Texture2D>(ArtMaterials.Strokes);
            Shader.SetGlobalTexture("_ArtStrokes", strokes);
            var way = Vector3.Slerp(a.way, b.way, t);
            Shader.SetGlobalVector("_ArtMoonDir", way);
            // The land is painted in the colors of day, so at night it needs less light than a place painted in the colors of night.
            var dim = Mathf.Lerp(a.night, b.night, t);
            Shader.SetGlobalVector("_ArtMoonColor", Color.Lerp(a.sun, b.sun, t) * dim);
            Shader.SetGlobalVector("_ArtAir", Color.Lerp(a.air, b.air, t) * dim);
            var mist = Color.Lerp(a.mist, b.mist, t);
            Shader.SetGlobalVector("_ArtMist", new Vector4(mist.r, mist.g, mist.b, Mathf.Lerp(a.thick, b.thick, t)));
            var dusk = Color.Lerp(a.dusk, b.dusk, t) * dim;
            Shader.SetGlobalVector("_ArtDusk", new Vector4(dusk.r, dusk.g, dusk.b, Mathf.Lerp(a.dusky, b.dusky, t)));
            Shader.SetGlobalVector("_ArtWind", new Vector4(0.8f, -0.3f, 0.3f, 0f));
            for (var k = 0; k < 6; k++) blues[k] = Color.Lerp(a.sky[k], b.sky[k], t);
            LandSky.Set(hour, way, blues);
        }
    }
}
