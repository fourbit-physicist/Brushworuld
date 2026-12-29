using UnityEngine;

namespace Lucid.Art
{
    /// The one sky over the whole land, in the brushwork of The Starry Night: strokes that lie along a wind, a few slow whirls
    /// in it, and stars with rings of paint. What changes from place to place is the hour: the blues, how far the stars are
    /// out, and whether it is a sun or a moon that stands there. The whirls stay where they are, so no stroke jumps.
    static class LandSky
    {
        static readonly Vector3 AxisX = new Vector3(0.8660254f, 0.5f, 0f), AxisY = new Vector3(0f, 0f, -1f), AxisZ = new Vector3(-0.5f, 0.8660254f, 0f);
        const float Period = 2f * Mathf.PI / 16f, Climb = 0.125f, Open = 1.3f;
        const int Most = 32;

        // South of east and up in degrees; how it turns the wind and draws it in, in whole repeats of the stroke sheet; then the
        // star in it: how wide its glow in degrees, how yellow, how bright, how wide its heart. The turns add up to a multiple of
        // eight, and so do the pulls: otherwise the strokes would not meet behind.
        static readonly float[][] Fixed =
        {
            new[] {   6f, 27f,  3f,  2f,  9f, 0.55f, 0.42f, 0.9f }, new[] {  48f, 38f, -3f, 0f,  7f, 0.30f, 0.36f, 0.7f },
            new[] {  92f, 24f,  2f, -2f,  8f, 0.70f, 0.42f, 0.9f }, new[] { 137f, 36f, -2f, 0f,  6f, 0.25f, 0.34f, 0.6f },
            new[] { 176f, 20f,  2f,  2f,  8f, 0.55f, 0.40f, 0.8f }, new[] { 222f, 33f, -2f, -2f, 7f, 0.40f, 0.38f, 0.7f },
            new[] { 268f, 22f,  2f,  0f,  9f, 0.65f, 0.42f, 0.9f }, new[] { 316f, 35f, -2f, 0f,  7f, 0.30f, 0.36f, 0.7f },
            new[] {  28f, 14f, 0f, 0f, 4.5f, 0.40f, 0.34f, 0.5f }, new[] {  70f, 55f, 0f, 0f, 5f, 0.20f, 0.32f, 0.5f },
            new[] { 115f, 12f, 0f, 0f, 4f, 0.45f, 0.32f, 0.4f }, new[] { 200f, 52f, 0f, 0f, 5f, 0.25f, 0.32f, 0.5f },
            new[] { 245f, 11f, 0f, 0f, 4f, 0.40f, 0.32f, 0.4f }, new[] { 290f, 56f, 0f, 0f, 5f, 0.25f, 0.32f, 0.5f },
            new[] { 340f, 13f, 0f, 0f, 4.5f, 0.50f, 0.34f, 0.5f }, new[] { 156f, 60f, 0f, 0f, 4.5f, 0.20f, 0.30f, 0.4f },
        };
        static readonly string[] Gold = { "#5f9bb0", "#9cc7b0", "#d9e0a2", "#ece68e", "#efd05a", "#f6dc78" };
        static readonly Vector4[] whirl = new Vector4[Most], star = new Vector4[Most], look = new Vector4[Most], cool = new Vector4[8], warm = new Vector4[8];

        static float Smooth(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));

        /// `way` is where the light comes from, `blues` six of the sky's colors from the deepest to the palest.
        public static void Set(float hour, Vector3 way, Vector4[] blues)
        {
            float dark = Smooth(19.4f, 21.2f, hour) * (1f - Smooth(28f, 28.7f, hour));
            float day = 1f - Smooth(18.7f, 19.8f, hour) * (1f - Smooth(28.4f, 28.9f, hour));
            for (var k = 0; k < Fixed.Length; k++)
            {
                var row = Fixed[k];
                float a = row[0] * Mathf.Deg2Rad, e = row[1] * Mathf.Deg2Rad;
                var toward = new Vector3(Mathf.Cos(e) * Mathf.Cos(a), Mathf.Sin(e), -Mathf.Cos(e) * Mathf.Sin(a));
                var up = Mathf.Clamp(Vector3.Dot(toward, AxisZ), -0.9995f, 0.9995f);
                var high = 0.5f * Mathf.Log((1f + up) / (1f - up));
                if (row[2] != 0f && high > Open - 0.05f) Debug.LogError("LUCID land: whirl " + k + " sits too near where the wind winds in");
                whirl[k] = new Vector4(Mathf.Atan2(Vector3.Dot(toward, AxisY), Vector3.Dot(toward, AxisX)), high, row[2] / 16f, row[3] / 32f);
                // The brightest come out first.
                var out_ = Smooth(0f, 1f, dark * 1.6f - 0.6f * (k / (float)Fixed.Length));
                star[k] = new Vector4(toward.x, toward.y, toward.z, row[4] * Mathf.Deg2Rad * out_);
                look[k] = new Vector4(row[5] * out_, row[6] * out_, row[7] * Mathf.Deg2Rad * out_, 0.13f + 0.071f * k);
            }
            var last = Fixed.Length;
            Light(last, way, day, 26f, 0.62f, 4.6f);
            Light(last + 1, way, dark, 15f, 0.55f, 2.7f);

            for (var k = 0; k < 8; k++)
            {
                float t = k * 5f / 7f;
                var i = Mathf.Min((int)t, 4);
                cool[k] = Vector4.Lerp(blues[i], blues[i + 1], t - i);
            }
            warm[0] = cool[3];
            warm[1] = cool[5];
            for (var k = 0; k < 6; k++) warm[k + 2] = ArtMaterials.Hex(Gold[k]).linear;

            Shader.SetGlobalVector("_ArtSkyX", AxisX);
            Shader.SetGlobalVector("_ArtSkyY", AxisY);
            Shader.SetGlobalVector("_ArtSkyZ", AxisZ);
            Shader.SetGlobalVectorArray("_ArtWhirl", whirl);
            Shader.SetGlobalVectorArray("_ArtStar", star);
            Shader.SetGlobalVectorArray("_ArtStarLook", look);
            Shader.SetGlobalFloat("_ArtWhirlCount", last + 2);
            Shader.SetGlobalVectorArray("_ArtSkyCool", cool);
            Shader.SetGlobalVectorArray("_ArtSkyWarm", warm);
            Shader.SetGlobalVector("_ArtMoon", new Vector4(0f, -1f, 0f, 0f));      // his crescent is The Starry Night's own
            Shader.SetGlobalVector("_ArtSkyBand", new Vector4(6f * Mathf.Deg2Rad, 6f * Mathf.Deg2Rad, 7f * Mathf.Deg2Rad, 0.22f));
            Shader.SetGlobalVector("_ArtSkyTune", new Vector4(Period, 0.012f, 0.4f, 0.8f));
            Shader.SetGlobalVector("_ArtSkyTilt", new Vector4(Climb, Open, 0f, 0f));
            Shader.SetGlobalVector("_ArtCanvas", Vector4.Lerp(ArtMaterials.Hex("#9c8f6a").linear, cool[2], 0.5f));
            Shader.SetGlobalVector("_ArtGaze", new Vector4(0f, 0f, 1f, 0f));
        }

        /// The sun or the moon: it comes up out of the land and goes down into it as it fades.
        static void Light(int k, Vector3 way, float there, float wide, float bright, float heart)
        {
            var at = new Vector3(way.x, way.y - 0.35f * (1f - there), way.z).normalized;
            whirl[k] = Vector4.zero;
            star[k] = new Vector4(at.x, at.y, at.z, wide * Mathf.Deg2Rad * there);
            look[k] = new Vector4(there, bright * there, heart * Mathf.Deg2Rad * there, 0.5f + 0.1f * k);
        }
    }
}
