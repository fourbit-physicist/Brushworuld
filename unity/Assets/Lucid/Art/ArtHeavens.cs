using UnityEngine;

namespace Lucid.Art
{
    /// A sky with depth. The dome behind it is a picture and lies as far off as an eye can see, so by itself it is flat: both
    /// eyes get the same view and nothing shifts as one walks. This hangs strokes and stars of real paint in the air between the
    /// roofs and the dome, tens of meters up, where two eyes can still tell near from far.
    ///
    /// Each keeps the place in the view that it has from one spot, the painter's, and grows with its distance. From there the
    /// sky is the canvas; one step to the side and it opens.
    public static class ArtHeavens
    {
        /// A star: toward it from the painter's eye, how wide it opens (radians), and how far off it hangs.
        public struct Star
        {
            public Vector3 way;
            public float wide, far;
        }

        /// Strokes of sky. `far` says how deep the sky is there (0 or less: nothing), `light` which look, `lie` the way they run.
        public static void Strokes(ArtMesh m, Vector3 eye, int many, int seed, string[] looks, Star[] stars, System.Func<Vector3, float> far,
            System.Func<Vector3, float> light, System.Func<Vector3, Vector3> lie, float longest, float widest)
        {
            for (var k = 0; k < ArtLevel.Of(many); k++)
            {
                // Evenly over the sky above the roofs.
                float up = Mathf.Lerp(0.10f, 0.995f, H(k, seed, 1)), a = H(k, seed, 2) * 6.2832f, r = Mathf.Sqrt(1f - up * up);
                var way = new Vector3(Mathf.Cos(a) * r, up, Mathf.Sin(a) * r);
                var deep = far(way);
                if (deep <= 0f) continue;
                deep *= Mathf.Lerp(0.88f, 1.12f, H(k, seed, 3));
                float bright = light(way) + (H(k, seed, 4) - 0.5f) * 0.24f;
                var run = lie(way);
                var shut = false;
                var small = 1f;
                foreach (var s in stars)
                {
                    var off = Mathf.Acos(Mathf.Clamp(Vector3.Dot(way, s.way), -1f, 1f)) / s.wide;
                    if (off > 3.4f) continue;
                    // Around a star the strokes stand behind it, pale, and lie in a ring.
                    if (off < 1.25f) { shut = true; break; }
                    deep = Mathf.Max(deep, s.far * 1.08f);
                    bright += 0.62f * Mathf.InverseLerp(3.4f, 1.2f, off);
                    if (off < 2.6f)
                    {
                        run = Vector3.Cross(way, s.way);
                        small = Mathf.Min(1f, s.wide * 0.95f / longest);
                    }
                }
                if (shut) continue;
                run = Vector3.ProjectOnPlane(run, way).normalized;
                var side = Vector3.Cross(run, way);
                float longer = longest * Mathf.Lerp(0.6f, 1.15f, H(k, seed, 5)) * deep * small, wide = widest * Mathf.Lerp(0.7f, 1.2f, H(k, seed, 6)) * deep * Mathf.Lerp(small, 1f, 0.35f), bow = (H(k, seed, 7) - 0.5f) * 0.18f * longer;
                var at = eye + way * deep;
                // A stroke of thick paint is not flat: its middle comes toward one, and it leans in the air.
                var lean = way * ((H(k, seed, 8) - 0.5f) * 0.5f * longer);
                var look = looks[Mathf.Clamp((int)(Mathf.Clamp01(bright) * looks.Length), 0, looks.Length - 1)];
                m.Grid(look, 2, 4, (u, v) =>
                {
                    var thin = v < 0.1f || v > 0.9f ? 0.42f : v < 0.35f ? 0.92f : 1f;
                    return at + run * ((v - 0.5f) * longer) + lean * (v - 0.5f) * 2f + side * ((u - 0.5f) * wide * thin + bow * Mathf.Sin(v * Mathf.PI)) - way * (wide * 0.42f * Mathf.Sin(u * Mathf.PI) * thin);
                }, (u, v) => new Vector2(v * longer + at.x, u * wide + at.z), p => -way, (u, v) => new Vector4(0f, 1f, 1f, 0f));
            }
        }

        /// A star as a flower of thick dabs, facing along -z, one unit wide from its heart to the tips of its petals. The
        /// petals stand forward at different depths, so its sides show as one walks under it.
        public static void Flower(ArtMesh m, int k, string heart, string petal)
        {
            m.Ball(heart, new Vector3(0f, 0f, -0.16f), new Vector3(0.40f, 0.40f, 0.24f), k, 0.22f, false, 8, 14, new Vector2(1.4f, 0.8f));
            var n = 6 + k % 3;
            for (var ring = 0; ring < 2; ring++)
                for (var j = 0; j < n; j++)
                {
                    float a = (j + ring * 0.5f + 0.3f * H(j, k, 11 + ring)) / n * 6.2832f, reach = ring == 0 ? 0.62f : 0.80f, tall = Mathf.Lerp(0.34f, 0.52f, H(j, k, 13 + ring));
                    var out_ = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                    var along = new Vector3(-out_.y, out_.x, 0f);
                    var mid = out_ * reach + Vector3.forward * ((ring == 0 ? -0.10f : 0.16f) + 0.16f * (H(j, k, 15 + ring) - 0.5f));
                    m.Grid(petal, 4, 5, (u, v) =>
                    {
                        float x = u - 0.5f, y = v - 0.5f, round = Mathf.Sqrt(Mathf.Max(0f, 1f - 4f * y * y * 0.92f));
                        return mid + along * (y * tall * 1.5f) + out_ * (x * tall * round) - Vector3.forward * (0.15f * Mathf.Cos(x * Mathf.PI) * round);
                    }, (u, v) => new Vector2(v * tall * 1.5f + j, u * tall), p => Vector3.back, (u, v) => new Vector4(0f, 0f, 1f, 0f));
                }
        }

        static float H(int a, int b, int c)
        {
            unchecked
            {
                var h = (uint)a * 374761393u + (uint)b * 668265263u + (uint)c * 2147483647u;
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                h *= 2246822519u;
                return ((h ^ (h >> 13)) & 0xFFFFFFu) / 16777216f;
            }
        }
    }
}
