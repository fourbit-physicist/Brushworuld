using System.IO;
using Lucid.Art;
using UnityEditor;
using UnityEngine;

namespace LucidArtEditor
{
    /// Run when a material in `ArtMaterials.All` changes, then commit what it writes with its `.meta` files
    /// and give each new file a row in `art/ledger.json`. It writes only inside the art folder.
    public static class ArtSetup
    {
        const string Dir = "Assets/Lucid/Art/Generated/Resources/LucidArtGen";
        /// Photographs of the paintings, each with its row in a ledger. They are read, never written.
        const string Pictures = "Assets/Lucid/Art/Pictures";

        public static void Run()
        {
            Directory.CreateDirectory(Dir + "/Materials");
            AssetDatabase.Refresh();
            var sky = Sky();
            Strokes("paint-strokes", 1889, 18, 400, 250f, 470f, 19f, 34f, 0.11f, 0.16f, 0f);
            // Munch's: three times as long, half as wide, wavering, with the board bare between them.
            Strokes("crayon-strokes", 1893, 26, 230, 700f, 1500f, 9f, 27f, 0.012f, 0.012f, 7f);
            foreach (var look in ArtMaterials.All)
            {
                var made = ArtMaterials.Make(look, look.texture == "sky-night" ? sky : look.texture != null ? Picture(look.texture) : null);
                var path = $"{Dir}/Materials/{look.name}.mat";
                var old = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (old == null) AssetDatabase.CreateAsset(made, path);
                else
                {
                    // Keep the file and the id inside its `.meta`: anything that points at the material still finds it.
                    EditorUtility.CopySerialized(made, old);
                    EditorUtility.SetDirty(old);
                }
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("LUCID art setup done: " + ArtMaterials.All.Length + " materials");
        }

        /// A painting's photograph, sharp enough to lean in to and calm from across a room.
        static Texture2D Picture(string name)
        {
            var path = Pictures + "/" + name + ".jpg";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 8;
            // Lisa's land goes all the way round and needs the width.
            importer.maxTextureSize = name == "lisa-land" ? 8192 : 4096;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// The night sky's color from the ground up to overhead, with a grain of noise in it. Eight bits hold
        /// too few dark blues for a smooth sky, and the steps between them show as bands in a headset.
        static Texture2D Sky()
        {
            const int width = 256, height = 512;
            var horizon = new Color(0.105f, 0.135f, 0.270f);
            var overhead = new Color(0.020f, 0.035f, 0.110f);
            var below = new Color(0.030f, 0.035f, 0.070f);
            var random = new System.Random(1888);
            var pixels = new Color[width * height];
            for (var y = 0; y < height; y++)
            {
                var up = (y / (height - 1f) - 0.5f) * 2f;
                var color = up < 0f ? Color.Lerp(horizon, below, Mathf.Clamp01(-up * 6f)) : Color.Lerp(horizon, overhead, Mathf.Pow(up, 0.55f));
                for (var x = 0; x < width; x++)
                {
                    float Grain() => ((float)random.NextDouble() + (float)random.NextDouble() - 1f) / 255f;
                    pixels[y * width + x] = new Color(color.r + Grain(), color.g + Grain(), color.b + Grain(), 1f);
                }
            }
            var made = new Texture2D(width, height, TextureFormat.RGB24, false);
            made.SetPixels(pixels);
            made.Apply();
            var path = Dir + "/sky-night.png";
            File.WriteAllBytes(path, made.EncodeToPNG());
            Object.DestroyImmediate(made);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.mipmapEnabled = false;
            importer.sRGBTexture = true;
            importer.wrapModeU = TextureWrapMode.Repeat;
            importer.wrapModeV = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// One sheet of brushstrokes that repeats in both directions, all lying along its width: about four
        /// hundred, laid one over another in rough rows as he laid them, with bare canvas between. Each comes
        /// down round and full of paint and leaves with its hairs apart; the paint stands in ridges along its
        /// sides and in the streaks the hairs leave. Red and green hold how the surface slopes along and across
        /// the stroke, blue how thick the paint is, alpha a number that is the same all over one stroke.
        static void Strokes(string name, int seed, int rows, int count, float shortest, float longest, float thinnest, float widest, float tilts, float bends, float wavers)
        {
            const int width = 2048, height = 1024;
            var thick = new float[width * height];
            var which = new float[width * height];
            var random = new System.Random(seed);
            float R() => (float)random.NextDouble();
            int Wrap(int v, int by) => ((v % by) + by) % by;

            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                var weave = 0.5f + 0.3f * Mathf.Sin(x * Mathf.PI / 3f) * Mathf.Cos(y * Mathf.PI / 3f) + 0.2f * Mathf.Sin((x * 0.37f + y * 0.91f));
                thick[y * width + x] = 0.02f + 0.05f * weave;
                which[y * width + x] = 0.5f;
            }

            var hairs = new float[40];
            for (var s = 0; s < count; s++)
            {
                float length = Mathf.Lerp(shortest, longest, R()), half = Mathf.Lerp(thinnest, widest, R());
                float cx = R() * width, cy = (s % rows + 0.5f + (R() - 0.5f) * 1.1f) * height / rows;
                float tilt = (R() - 0.5f) * tilts, bend = (R() - 0.5f) * bends * length;
                float load = Mathf.Lerp(0.5f, 1f, R()), number = R();
                for (var i = 0; i < hairs.Length; i++) hairs[i] = R();
                float cos = Mathf.Cos(tilt), sin = Mathf.Sin(tilt);
                var reachX = Mathf.CeilToInt(length * 0.5f + half + 4f);
                var reachY = Mathf.CeilToInt(half + Mathf.Abs(bend) + length * 0.5f * Mathf.Abs(sin) + 4f + wavers);
                for (var oy = -reachY; oy <= reachY; oy++)
                for (var ox = -reachX; ox <= reachX; ox++)
                {
                    float a = ox * cos + oy * sin, b = -ox * sin + oy * cos;
                    var t = a / length + 0.5f;                      // 0 where the brush came down, 1 where it left
                    if (t < 0f || t > 1f) continue;
                    b -= bend * (4f * (t - 0.5f) * (t - 0.5f) - 0.33f);
                    if (wavers > 0f) b -= wavers * Mathf.Sin(t * 9f + number * 40f);
                    var start = 1f - t / 0.1f;
                    var wide = half * (t < 0.1f ? Mathf.Sqrt(1f - start * start) : Mathf.Lerp(1f, 0.72f, Mathf.InverseLerp(0.55f, 1f, t)));
                    if (wide < 0.5f) continue;
                    var c = b / wide;                               // -1 to 1 across the stroke
                    if (c < -1f || c > 1f) continue;
                    var hairAt = (c * 0.5f + 0.5f) * (hairs.Length - 1);
                    var h0 = (int)hairAt;
                    var hair = Mathf.Lerp(hairs[h0], hairs[Mathf.Min(h0 + 1, hairs.Length - 1)], hairAt - h0);
                    var leaves = 0.80f + 0.20f * hair;              // each hair lifts off at its own point
                    if (t > leaves) continue;
                    var ridge = (Mathf.Abs(c) - 0.84f) / 0.11f;
                    var body = Mathf.Pow(1f - c * c, 0.22f) * (1f + 0.55f * Mathf.Exp(-ridge * ridge));
                    var along = 1.1f - 0.45f * t + 0.5f * Mathf.Exp(-(t / 0.06f) * (t / 0.06f));
                    var fade = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(leaves, leaves - 0.16f, t));
                    var paint = load * body * along * (0.62f + 0.38f * hair) * (0.35f + 0.65f * fade);
                    var cover = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1f, 0.88f, Mathf.Abs(c)))
                        * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.02f, t))
                        * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(leaves, leaves - 0.03f, t));
                    var at = Wrap(Mathf.RoundToInt(cy) + oy, height) * width + Wrap(Mathf.RoundToInt(cx) + ox, width);
                    thick[at] = Mathf.Lerp(thick[at], Mathf.Clamp01(0.17f + 0.83f * Mathf.Clamp01(paint * 0.62f) + thick[at] * 0.12f), cover);
                    if (cover > 0.5f) which[at] = number;
                }
            }

            byte Pack(float v) => (byte)Mathf.RoundToInt(Mathf.Clamp01(v * 0.5f + 0.5f) * 255f);
            var pixels = new Color32[width * height];
            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                var along = (thick[y * width + Wrap(x + 1, width)] - thick[y * width + Wrap(x - 1, width)]) * 5f;
                var across = (thick[Wrap(y + 1, height) * width + x] - thick[Wrap(y - 1, height) * width + x]) * 5f;
                pixels[y * width + x] = new Color32(Pack(along), Pack(across),
                    (byte)Mathf.RoundToInt(Mathf.Clamp01(thick[y * width + x]) * 255f), (byte)Mathf.RoundToInt(which[y * width + x] * 255f));
            }
            var made = new Texture2D(width, height, TextureFormat.RGBA32, false, true);
            made.SetPixels32(pixels);
            made.Apply();
            var path = Dir + "/" + name + ".png";
            File.WriteAllBytes(path, made.EncodeToPNG());
            Object.DestroyImmediate(made);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = false;                 // numbers, not colors
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = false;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 8;
            importer.maxTextureSize = 2048;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
    }
}
