using UnityEngine;

namespace Lucid.Art
{
    /// "Pure cobalt": a day sky with depth. Short strokes hang over the square, upright in one patch and level in the next as
    /// on the canvas, and behind the painter's back they close in rings around the sun.
    public sealed partial class YellowHouse
    {
        protected override string HeavenLook => "yh-heaven";
        protected override float HeavenAlong => 0.7f;

        /// How far off a stroke may hang there: nothing of the town may stand behind one.
        static float Clear(float up) => 1f / Mathf.Lerp(1f / 2400f, 1f / 72f, Smooth(0.07f, 0.52f, up));

        protected override void Heaven(ArtHung m)
        {
            var blue = Pigments(Blues);
            Vector3 Blue(float t)
            {
                t = Mathf.Clamp(t, 0f, 0.9999f) * 5f;
                var i = (int)t;
                return Vector4.Lerp(blue[i], blue[i + 1], Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.2f, 0.8f, t - i)));
            }
            Vector3 pale = ArtMaterials.Hex("#c8d89c").linear.Vector(), gold = ArtMaterials.Hex("#f4d050").linear.Vector(), white = ArtMaterials.Hex("#fcf4a8").linear.Vector();
            var many = ArtLevel.Light ? 5000 : 15000;
            for (var k = 0; k < many && !m.gone; k++)
            {
                float up = Mathf.Lerp(0.05f, 0.998f, (k + 0.5f) / many), a = k * 2.3999632f + Hash(k, 3, 88) * 0.8f, r = Mathf.Sqrt(1f - up * up);
                var way = new Vector3(Mathf.Cos(a) * r, up, Mathf.Sin(a) * r);
                float one = Hash(k, 1, 88) - 0.5f, two = Hash(k, 2, 88), off = Mathf.Acos(Mathf.Clamp(Vector3.Dot(way, light), -1f, 1f));
                if (off < 0.105f) continue;
                var patch = Mathf.Sin(9f * way.x + 4f * Mathf.Sin(5f * way.z)) + Mathf.Sin(8f * way.z - 5f * way.y) + Mathf.Sin(11f * way.y + 6f * way.x) + one;
                // Up is toward the zenith, and at the zenith north will do.
                var tall = Vector3.ProjectOnPlane(Vector3.Lerp(Vector3.up, Vector3.forward, Smooth(0.90f, 0.99f, up)), way).normalized;
                var ring = Vector3.Cross(way, light).normalized;
                var ringed = off < 0.52f + 0.10f * one;
                var run = ringed ? ring : patch > 0.75f ? Vector3.Cross(way, tall) : tall;
                run = Vector3.ProjectOnPlane(run + Vector3.Cross(way, run) * ((Hash(k, 4, 88) - 0.5f) * 0.26f), way).normalized;
                var rise = Mathf.Asin(up);
                var bright = 0.31f + 0.20f * Mathf.Exp(-rise * rise / 0.04f) - 0.14f * Smooth(0.35f, 1.2f, rise) + one * 0.40f + 0.30f * Mathf.Exp(-off * off / 0.25f);
                var c = Blue(bright);
                if (off < 0.42f)
                {
                    var warm = Mathf.InverseLerp(0.42f, 0.10f, off + (two - 0.5f) * 0.16f);
                    if (warm > 0.30f + 0.4f * Hash(k, 5, 88)) c = Vector3.Lerp(pale, warm > 0.8f ? white : gold, Mathf.InverseLerp(0.3f, 0.85f, warm));
                }
                else if (two > 0.965f) c = Vector3.Scale(c, new Vector3(0.8f, 1.5f, 0.9f));
                var deep = Mathf.Max(Clear(up), Mathf.Lerp(74f, 170f, Hash(k, 6, 88)));
                float longer = Mathf.Lerp(0.015f, 0.036f, Hash(k, 7, 88)) * (ringed ? Mathf.Clamp(off * 2.6f, 0.4f, 1f) : 1f), wide = Mathf.Lerp(0.0038f, 0.0074f, Hash(k, 8, 88));
                m.Put(way, new Vector3(deep, Hash(k, 9, 88), ringed ? -longer * 0.5f / Mathf.Max(off, 0.1f) : (Hash(k, 10, 88) - 0.5f) * 0.12f), new Vector4(run.x, run.y, run.z, Hash(k, 11, 88) * 0.999f), wide, longer, new Vector4(c.x, c.y, c.z, 0f));
            }
        }

        /// For a test: that enough of it hangs, none of it nearer than the town's roofs.
        public bool HeavenHolds(out string why)
        {
            var m = new ArtHung();
            Heaven(m);
            float nearest = float.MaxValue, low = float.MaxValue;
            for (var i = 0; i < m.from.Count; i += 15)
            {
                nearest = Mathf.Min(nearest, m.bend[i].x);
                if (m.from[i].y < 0.2f) low = Mathf.Min(low, m.bend[i].x);
            }
            var many = m.Many;
            m.Free();
            why = many + " strokes, the nearest " + nearest.ToString("0") + " m off, the lowest ones " + low.ToString("0") + " m at least";
            return many > 3000 && nearest > 70f && low > 180f;
        }
    }

    static class Colors
    {
        public static Vector3 Vector(this Color c) => new Vector3(c.r, c.g, c.b);
    }
}
