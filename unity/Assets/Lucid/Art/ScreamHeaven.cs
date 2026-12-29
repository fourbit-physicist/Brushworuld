using UnityEngine;

namespace Lucid.Art
{
    /// The red sky with depth. His bands hang over the fjord as curtains, the reds nearest and the buff ones far behind them,
    /// and close over the head. From the place where he stood each lies where it lies on the board; along the rail they part.
    public sealed partial class Scream
    {
        /// The sine of how high the land stands across the water, and up the hillside behind the road.
        const float LowWest = 0.165f, LowEast = 0.53f;

        protected override string HeavenLook => "mu-heaven";
        protected override float HeavenAlong => 0.72f;

        static float Even(float mu) => (0.55f + 0.45f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.05f, 0.25f, mu))) * (1f + 0.5f * mu);
        static float Calm(float az, float mu) => 0.060f * Mathf.Sin(3f * az + 0.6f + 2.6f * mu) + 0.036f * Mathf.Sin(5f * az - 2f + 5.5f * mu) + 0.016f * Mathf.Sin(11f * az + 9f * mu);

        /// How high the land stands toward there, as the shader has it.
        static float LandLow(Vector3 way)
        {
            var side = Vector2.Dot(new Vector2(way.x, way.z).normalized, -Out);
            return Mathf.Lerp(LowWest, LowEast, Smooth(-0.20f, 0.45f, side));
        }

        protected override void Heaven(ArtHung m)
        {
            var bands = Pigments(Bands);
            Vector3 Band(float k)
            {
                k = Mathf.Clamp(k, 0f, 26.999f);
                var i = (int)k;
                return Vector4.Lerp(bands[i], bands[i + 1], Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.30f, 0.70f, k - i)));
            }
            var many = ArtLevel.Light ? 3600 : 10500;
            for (var k = 0; k < many && !m.gone; k++)
            {
                // Evenly over the sky, but not where all of them run together overhead.
                float up = Mathf.Lerp(0.02f, 0.985f, (k + 0.5f) / many), a = k * 2.3999632f + Hash(k, 3, 193) * 0.8f, r = Mathf.Sqrt(1f - up * up);
                var way = new Vector3(Mathf.Cos(a) * r, up, Mathf.Sin(a) * r);
                if (up < LandLow(way) - 0.12f) continue;
                float az = Mathf.Atan2(way.z, -way.x), mu = 0.5f * Mathf.Log((1f + up) / (1f - up)), across = mu + Calm(az, mu) * Even(mu);
                float one = Hash(k, 1, 193) - 0.5f, two = Hash(k, 2, 193) - 0.5f, own = Hash(k, 4, 193);
                // The same choice of paint as on the dome, for one stroke whole.
                var at = Mathf.Max(0f, across < 0.60f ? across * (14f / 0.60f) : 14f + (across - 0.60f) * 6.2f);
                var c = Band(at + one * 1.5f);
                var red = 1f - Mathf.InverseLerp(0.10f, 0.55f, c.y / Mathf.Max(c.x, 0.01f));
                if (two < -0.488f && across < 1.2f) c = new Vector3(0.075f, 0.33f, 0.27f);
                else if (two > 0.488f && across < 1.2f) c = new Vector3(0.42f, 0.44f, 0.47f);
                var behind = Smooth(0.9f, 2.7f, Mathf.Abs(az)) * Smooth(1.6f, 0.2f, mu);
                c = Vector3.Lerp(c, Vector3.Scale(c, new Vector3(0.50f, 0.46f, 0.66f)) + new Vector3(0.012f, 0.010f, 0.030f), behind * 0.8f);
                c *= 1f + 0.22f * Mathf.Exp(-mu * 5f) * Smooth(1.6f, 0.2f, Mathf.Abs(az));
                c *= 1f + 0.16f * one;
                var deep = Mathf.Lerp(165f, 66f, red) * Mathf.Lerp(0.90f, 1.16f, Hash(k, 5, 193));
                // Around the head a stroke spans more of the circle, for the circle is smaller there.
                float half = Mathf.Min(0.26f, Mathf.Lerp(0.055f, 0.125f, Hash(k, 6, 193)) / r), slide = Mathf.Min(0.4f, 0.14f / r);
                m.Put(new Vector3(az, across, half), new Vector3(deep, own, slide), new Vector4(0f, 0f, 0f, Hash(k, 7, 193) * 0.999f),
                    Mathf.Lerp(0.0046f, 0.0100f, Hash(k, 8, 193)), 0f, new Vector4(c.x, c.y, c.z, 0f));
            }
        }

        /// For a test: that enough of it hangs, none near the eye, and that the land nowhere stands higher than the sky allows for.
        public bool HeavenHolds(out string why)
        {
            var m = new ArtHung();
            Heaven(m);
            float nearest = float.MaxValue, widest = 0f, over = 0f, worst = 0f;
            for (var i = 0; i < m.from.Count; i += 15)
            {
                nearest = Mathf.Min(nearest, m.bend[i].x);
                widest = Mathf.Max(widest, m.from[i].z);
            }
            for (var bearing = -180f; bearing < 180f; bearing += 2f)
            {
                var flat = Bearing(1f, bearing);
                var high = Mathf.Sin(Mathf.Max(Rise(Crest, bearing), Rise(Low, bearing)) * Mathf.Deg2Rad);
                for (var far = 45f; far < 900f; far *= 1.12f)
                    high = Mathf.Max(high, (Ground(flat.x * far, flat.z * far) - eye) / Mathf.Sqrt(far * far + Mathf.Pow(Ground(flat.x * far, flat.z * far) - eye, 2f)));
                if (high - LandLow(flat) <= over && bearing > -180f) continue;
                over = high - LandLow(flat);
                worst = bearing;
            }
            var many = m.Many;
            m.Free();
            why = many + " strokes, the nearest " + nearest.ToString("0") + " m off, the longest " + (widest * 2f * Mathf.Rad2Deg).ToString("0") + " degrees around; the land stands " + over.ToString("0.000") + " over its line, at " + worst.ToString("0");
            return many > 3000 && nearest > 50f && over <= 0f;
        }
    }
}
