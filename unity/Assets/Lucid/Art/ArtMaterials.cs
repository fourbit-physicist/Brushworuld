using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Art
{
    /// One surface the art mode draws with. The editor step `LucidArtEditor.ArtSetup.Run` writes each as a
    /// material file, and the player loads that file. A material made in the player from a shader's name
    /// would lose its glow or its texture in a build, because a build keeps only the shader variants that
    /// some saved material uses.
    public sealed class ArtLook
    {
        public string name;
        public Color color = Color.gray;
        public float smooth = 0.15f, metal;
        public Color glow = Color.black;
        public bool unlit, clear;
        public string texture;
        /// Set for a surface painted in brushstrokes; the plain fields above are then unused.
        public ArtPaint paint;
        /// Set for a look that is one whole shader of its own, such as a painted sky.
        public string shader;
    }

    /// A surface made of brushstrokes. Light picks which of the four pigments a stroke is, darkest to lightest.
    public sealed class ArtPaint
    {
        public Color c0, c1, c2, c3;
        public Color accent = new Color(0.94f, 0.76f, 0.30f);       // the pigment a stroke takes in lamplight
        public Color line = new Color(0.035f, 0.05f, 0.11f);          // the dark line around the thing
        public Color glow = new Color(0f, 0f, 0f, 0f);                // its own light; alpha 1 makes all of it shine
        public float sheet = 1.6f;       // meters of surface one repeat of the strokes covers, seen from 3 m
        public float spread = 0.5f;      // how far apart neighboring strokes' pigments are
        public float gleam = 0.35f, relief = 1f;
        public float sway, lineWidth = 1f, flicker, swell;
        public float dark = 0.16f, moon = 0.5f, sky = 0.18f, size = 1f;
        public bool bothSides;
        /// What its strokes turn to, one by one, where the shape asks for it (the last number of `Tone`, 0 to 1).
        public Color other;
        public Color odd, even;                                       // crayon lines of another color; alpha is how many strokes in one
        public float drift;                                           // how fast its strokes travel, in meters a second
        public bool fades;                                            // can go away stroke by stroke
        public bool soft;                                             // Leonardo's: no strokes and no line, only light and shadow
    }

    public static class ArtMaterials
    {
        public const string Folder = "LucidArtGen/Materials/";
        public const string LitShader = "Universal Render Pipeline/Lit";
        public const string UnlitShader = "Universal Render Pipeline/Unlit";
        public const string PaintShader = "Lucid/Art/Paint";
        public const string PaintSkyShader = "Lucid/Art/PaintSky";
        public const string SkyStrokesShader = "Lucid/Art/SkyStrokes";
        /// Draws what stands in the moon's light, once, on arrival (ArtShade.cs).
        public const string ShadeShader = "Lucid/Art/Shade";
        public const string ScreamSkyShader = "Lucid/Art/ScreamSky";
        public const string MunchStrokesShader = "Lucid/Art/MunchStrokes";
        public const string CafeSkyShader = "Lucid/Art/CafeSky";
        public const string RhoneSkyShader = "Lucid/Art/RhoneSky";
        public const string RhoneWaterShader = "Lucid/Art/RhoneWater";
        /// For Leonardo: light that goes over into shadow without an edge, his sky, and a wall painting that opens.
        public const string SfumatoShader = "Lucid/Art/Sfumato";
        public const string LeonardoSkyShader = "Lucid/Art/LeonardoSky";
        public const string LeonardoWaterShader = "Lucid/Art/LeonardoWater";
        /// Lisa in the paint of her own panel.
        public const string LeonardoFaceShader = "Lucid/Art/LeonardoFace", LikenessShader = "Lucid/Art/Likeness", LikenessEdgeShader = "Lucid/Art/LikenessEdge", LeonardoDistanceShader = "Lucid/Art/LeonardoDistance";
        public const string HouseSkyShader = "Lucid/Art/HouseSky";
        public const string HouseStrokesShader = "Lucid/Art/HouseStrokes";
        public const string GrassShader = "Lucid/Art/Grass";
        public const string PortraitShader = "Lucid/Art/Portrait";
        /// Long thin strokes with the bare board between them, for Munch.
        public const string Crayon = "LucidArtGen/crayon-strokes";
        /// The sheet of brushstrokes every painted surface reads. The place's director hands it to the shaders.
        public const string Strokes = "LucidArtGen/paint-strokes";

        static Color C(float r, float g, float b, float a = 1f) => new Color(r, g, b, a);

        /// A color as read off the canvas, such as "#253583".
        public static Color Hex(string hex, float a = 1f)
        {
            var n = System.Convert.ToInt32(hex.TrimStart('#'), 16);
            return new Color(((n >> 16) & 255) / 255f, ((n >> 8) & 255) / 255f, (n & 255) / 255f, a);
        }

        static ArtPaint Paint(string c0, string c1, string c2, string c3) =>
            new ArtPaint { c0 = Hex(c0), c1 = Hex(c1), c2 = Hex(c2), c3 = Hex(c3) };

        /// Plain colors until scanned materials are approved and in. A night scene: nothing here is black.
        public static readonly ArtLook[] All =
        {
            new ArtLook { name = "paving", color = C(0.40f, 0.38f, 0.37f), smooth = 0.28f },
            new ArtLook { name = "plaster-cafe", color = C(0.80f, 0.69f, 0.40f), smooth = 0.10f },
            new ArtLook { name = "plaster-pale", color = C(0.66f, 0.62f, 0.55f), smooth = 0.08f },
            new ArtLook { name = "plaster-dark", color = C(0.34f, 0.35f, 0.43f), smooth = 0.08f },
            new ArtLook { name = "stone", color = C(0.50f, 0.48f, 0.44f), smooth = 0.12f },
            new ArtLook { name = "wood-floor", color = C(0.55f, 0.38f, 0.20f), smooth = 0.22f },
            new ArtLook { name = "wood-dark", color = C(0.22f, 0.16f, 0.11f), smooth = 0.25f },
            new ArtLook { name = "shutter-green", color = C(0.17f, 0.30f, 0.24f), smooth = 0.2f },
            new ArtLook { name = "shutter-blue", color = C(0.18f, 0.27f, 0.44f), smooth = 0.2f },
            new ArtLook { name = "awning", color = C(0.80f, 0.71f, 0.50f), smooth = 0.05f },
            new ArtLook { name = "iron", color = C(0.09f, 0.09f, 0.10f), smooth = 0.45f, metal = 0.8f },
            new ArtLook { name = "marble", color = C(0.86f, 0.85f, 0.81f), smooth = 0.55f },
            new ArtLook { name = "roof-tile", color = C(0.48f, 0.30f, 0.22f), smooth = 0.1f },
            new ArtLook { name = "bark", color = C(0.25f, 0.20f, 0.16f), smooth = 0.05f },
            new ArtLook { name = "foliage", color = C(0.11f, 0.24f, 0.11f), smooth = 0.1f },
            new ArtLook { name = "canvas", color = C(0.84f, 0.81f, 0.73f), smooth = 0.05f },
            new ArtLook { name = "gilt", color = C(0.66f, 0.50f, 0.20f), smooth = 0.6f, metal = 0.9f },
            new ArtLook { name = "window-dark", color = C(0.05f, 0.06f, 0.10f), smooth = 0.85f },
            new ArtLook { name = "glass-lit", color = C(1.00f, 0.86f, 0.52f), glow = C(1.00f, 0.74f, 0.30f) * 7f },
            new ArtLook { name = "window-lit", color = C(0.45f, 0.36f, 0.22f), glow = C(0.95f, 0.60f, 0.24f) * 1.05f },
            new ArtLook { name = "window-dim", color = C(0.40f, 0.32f, 0.20f), glow = C(0.95f, 0.58f, 0.24f) * 0.42f },
            new ArtLook { name = "sky", unlit = true, color = Color.white, texture = "sky-night" },
            // The paintings themselves, as they hang. A look is named for its scene, and a scene without one hangs blank.
            new ArtLook { name = "picture-starry-night", unlit = true, color = C(0.96f, 0.96f, 0.96f), texture = "starry-night" },
            new ArtLook { name = "marker", unlit = true, clear = true, color = C(1.00f, 0.93f, 0.78f, 0.9f) },

            // The Starry Night: every pigment below was read off the canvas, or sits between two that were.
            new ArtLook { name = "sn-sky", shader = PaintSkyShader },
            new ArtLook { name = "sn-heaven", shader = SkyStrokesShader },
            new ArtLook { name = "sn-ground", paint = With(Paint("#0c1530", "#1b3a4c", "#3b6a50", "#8fa45c"), p => { p.sheet = 1.5f; p.spread = 0.8f; p.lineWidth = 0f; p.gleam = 0.22f; p.dark = -0.14f; }) },
            new ArtLook { name = "sn-path", paint = With(Paint("#1a2236", "#4b4c4a", "#8d876c", "#c9bf92"), p => { p.sheet = 1.3f; p.spread = 0.5f; p.lineWidth = 0f; p.gleam = 0.2f; }) },
            new ArtLook { name = "sn-hill", paint = With(Paint("#0b1130", "#1a2c78", "#2f52ab", "#7e9ada"), p => { p.sheet = 1.5f; p.spread = 1.05f; p.size = 1.7f; p.dark = 0.04f; p.swell = 2.2f; p.gleam = 0.1f; p.lineWidth = 1.5f; p.line = Hex("#070b1c"); }) },
            new ArtLook { name = "sn-olive", paint = With(Paint("#0e1a3c", "#1d4d5e", "#3f7f6c", "#aad3c6"), p => { p.sheet = 1.0f; p.spread = 0.6f; p.sway = 0.12f; p.lineWidth = 0.7f; p.line = Hex("#08102a"); }) },
            new ArtLook { name = "sn-trunk", paint = With(Paint("#0b0d14", "#231c18", "#3f3024", "#6a5a44"), p => { p.accent = Hex("#8a6636"); p.sheet = 0.9f; p.spread = 0.6f; }) },
            new ArtLook { name = "sn-cypress", paint = With(Paint("#050a0c", "#10241c", "#27503a", "#7a7440"), p => { p.sheet = 0.9f; p.spread = 0.55f; p.sway = 0.9f; p.flicker = 0.28f; p.lineWidth = 0f; p.dark = 0.27f; p.moon = 0.46f; p.gleam = 0.1f; }) },
            new ArtLook { name = "sn-wall", paint = With(Paint("#111830", "#34405f", "#687b9c", "#b4c2d2"), p => { p.sheet = 1.2f; p.spread = 0.42f; p.lineWidth = 1.3f; }) },
            // Plaster the color of ochre and of old copper, so no two neighbors are the same blue.
            new ArtLook { name = "sn-wall-warm", paint = With(Paint("#191a2c", "#4a4656", "#968a78", "#dccfa6"), p => { p.sheet = 1.2f; p.spread = 0.42f; p.lineWidth = 1f; }) },
            new ArtLook { name = "sn-wall-green", paint = With(Paint("#111c30", "#2f4a5c", "#5f8a90", "#b2d0c4"), p => { p.sheet = 1.2f; p.spread = 0.42f; p.lineWidth = 1f; }) },
            new ArtLook { name = "sn-frame", paint = With(Paint("#141a2c", "#3a4660", "#7f8fa6", "#d3dbe0"), p => { p.accent = Hex("#c99a4a"); p.sheet = 0.5f; p.spread = 0.5f; p.lineWidth = 0f; p.dark = 0.22f; }) },
            new ArtLook { name = "sn-shutter", paint = With(Paint("#081a26", "#12404e", "#23747a", "#6fb4a6"), p => { p.accent = Hex("#8f9c4a"); p.sheet = 0.7f; p.spread = 0.6f; p.lineWidth = 0.6f; p.dark = 0.2f; }) },
            new ArtLook { name = "sn-pot", paint = With(Paint("#1c1018", "#54281f", "#96492c", "#cf8a58"), p => { p.sheet = 0.5f; p.spread = 0.6f; p.lineWidth = 0f; }) },
            new ArtLook { name = "sn-cobble", paint = With(Paint("#0f1428", "#28324f", "#4b5977", "#8b99ae"), p => { p.sheet = 0.5f; p.spread = 0.5f; p.lineWidth = 0f; p.gleam = 0.5f; }) },
            new ArtLook { name = "sn-rock", paint = With(Paint("#10162a", "#2c3954", "#586983", "#a3b0be"), p => { p.sheet = 0.9f; p.spread = 0.6f; p.lineWidth = 0.7f; }) },
            new ArtLook { name = "sn-grass", paint = With(Paint("#0d2020", "#1f4a40", "#4a7f4c", "#a5b860"), p => { p.accent = Hex("#b9b048"); p.sheet = 0.9f; p.spread = 0.8f; p.sway = 0.2f; p.lineWidth = 0f; p.bothSides = true; p.dark = 0.16f; p.relief = 0.3f; }) },
            new ArtLook { name = "sn-shade", shader = ShadeShader },
            new ArtLook { name = "sn-meadow", shader = GrassShader },
            new ArtLook { name = "vg-face", shader = PortraitShader, texture = "faces-van-gogh" },
            new ArtLook { name = "leo-face", shader = LeonardoFaceShader, texture = "faces-leonardo" },
            new ArtLook { name = "sn-church", paint = With(Paint("#161d38", "#46557a", "#8296b4", "#cfdbe6"), p => { p.sheet = 1.2f; p.spread = 0.4f; p.lineWidth = 1.3f; }) },
            new ArtLook { name = "sn-roof", paint = With(Paint("#0f1532", "#263a7c", "#6f3b2a", "#8898b6"), p => { p.sheet = 1.1f; p.spread = 1.25f; p.lineWidth = 1.3f; p.moon = 0.28f; p.dark = 0.3f; }) },
            new ArtLook { name = "sn-door", paint = With(Paint("#07090f", "#1d1614", "#44291d", "#74492f"), p => { p.sheet = 0.7f; p.spread = 0.7f; p.lineWidth = 0.8f; }) },
            new ArtLook { name = "sn-pane", paint = With(Paint("#070a16", "#0e1530", "#1b2a5a", "#31489a"), p => { p.sheet = 0.8f; p.spread = 0.5f; p.gleam = 0.45f; p.lineWidth = 0.8f; }) },
            new ArtLook { name = "sn-window", paint = With(Paint("#b9690f", "#f0a01f", "#ffd040", "#fff0a2"), p => { p.sheet = 0.8f; p.spread = 0.9f; p.glow = C(1.25f, 1.1f, 0.85f, 1f); p.lineWidth = 0.8f; }) },
            new ArtLook { name = "sn-stone", paint = With(Paint("#191e2e", "#3c4559", "#6e7787", "#a5acb4"), p => { p.sheet = 1.0f; p.spread = 0.7f; p.lineWidth = 1f; }) },
            // A stone small enough to throw: the wall's stone, a shade darker, with only a hair of a line around it.
            new ArtLook { name = "sn-pebble", paint = With(Paint("#141826", "#2f3748", "#596273", "#8d96a2"), p => { p.sheet = 0.5f; p.spread = 0.7f; p.lineWidth = 0.25f; p.accent = Hex("#b79a5c"); }) },
            new ArtLook { name = "sn-wheat", paint = With(Paint("#16261c", "#3f5527", "#8f8a36", "#d6bd58"), p => { p.sheet = 0.9f; p.spread = 0.9f; p.sway = 0.34f; p.lineWidth = 0f; p.bothSides = true; p.dark = 0.12f; p.relief = 0.3f; }) },
            new ArtLook { name = "sn-bush", paint = With(Paint("#05090d", "#0d211e", "#1c4036", "#3f6f58"), p => { p.sheet = 0.9f; p.spread = 0.55f; p.sway = 0.05f; p.lineWidth = 0f; p.dark = 0.12f; p.line = Hex("#03060a"); }) },
            new ArtLook { name = "sn-leaf", paint = With(Paint("#0f2418", "#1f4a36", "#3f7d4c", "#8fba6c"), p => { p.accent = Hex("#b3ad48"); p.sheet = 0.9f; p.spread = 0.8f; p.sway = 0.2f; p.lineWidth = 0f; p.bothSides = true; p.dark = 0.3f; p.relief = 0.3f; }) },
            new ArtLook { name = "sn-iris", paint = With(Paint("#1a1450", "#3a2f98", "#6257c9", "#b3a8ec"), p => { p.accent = Hex("#b59ad2"); p.sheet = 0.6f; p.spread = 0.9f; p.sway = 0.2f; p.lineWidth = 0.5f; p.bothSides = true; p.dark = 0.35f; }) },
            new ArtLook { name = "sn-crow", paint = With(Paint("#020307", "#05070d", "#0b0f1c", "#1a2038"), p => { p.accent = Hex("#2a2520"); p.sheet = 0.5f; p.spread = 0.5f; p.lineWidth = 0f; p.bothSides = true; p.gleam = 0.6f; }) },
            new ArtLook { name = "sn-moth", paint = With(Paint("#3b2a1c", "#7a5c3a", "#b99a6a", "#e9dcb8"), p => { p.sheet = 0.12f; p.spread = 1.1f; p.lineWidth = 0f; p.bothSides = true; p.dark = 0.45f; }) },
            new ArtLook { name = "sn-cat", paint = With(Paint("#030407", "#07090f", "#11141f", "#262b3d"), p => { p.accent = Hex("#33271b"); p.sheet = 0.35f; p.spread = 0.6f; p.lineWidth = 0f; p.gleam = 0.5f; }) },
            new ArtLook { name = "sn-eye", paint = With(Paint("#8a7a10", "#c9b520", "#e8dc50", "#f6f0a0"), p => { p.sheet = 0.1f; p.glow = C(0.9f, 0.9f, 0.6f, 1f); p.lineWidth = 0f; }) },
            new ArtLook { name = "sn-lantern", paint = With(Paint("#b9690f", "#f0a01f", "#ffd040", "#fff0a2"), p => { p.sheet = 0.3f; p.spread = 0.9f; p.glow = C(1.4f, 1.2f, 0.9f, 1f); p.lineWidth = 0.6f; }) },
            new ArtLook { name = "sn-iron", paint = With(Paint("#05060a", "#0d1018", "#1c2230", "#39435a"), p => { p.accent = Hex("#7a5524"); p.sheet = 0.4f; p.spread = 0.5f; p.gleam = 0.8f; p.lineWidth = 0f; }) },
            // A flower's sway is its stem's (sn-leaf), so the two never come apart in the wind.
            new ArtLook { name = "sn-poppy", paint = With(Paint("#2a0a10", "#6e1418", "#b3261e", "#e2543a"), p => { p.accent = Hex("#f0683a"); p.sheet = 0.25f; p.spread = 0.9f; p.sway = 0.2f; p.lineWidth = 0f; p.bothSides = true; p.dark = 0.3f; p.relief = 0.4f; }) },
            new ArtLook { name = "sn-blossom", paint = With(Paint("#5d6fa6", "#aebbdc", "#e6eaf2", "#fff4ee"), p => { p.accent = Hex("#ffe6bd"); p.sheet = 0.3f; p.spread = 0.9f; p.sway = 0.1f; p.lineWidth = 0f; p.bothSides = true; p.dark = 0.42f; p.gleam = 0.5f; p.relief = 0.4f; }) },
            // The Scream: thin paint and crayon on bare board, in long strokes. A crayon line runs through most of it.
            new ArtLook { name = "picture-the-scream", unlit = true, color = C(0.96f, 0.96f, 0.96f), texture = "the-scream" },
            new ArtLook { name = "mu-sky", shader = ScreamSkyShader },
            new ArtLook { name = "mu-heaven", shader = MunchStrokesShader },
            new ArtLook { name = "mu-shade", shader = ShadeShader },
            new ArtLook { name = "mu-slope", paint = With(Paint("#3c4238", "#6b6a4c", "#a09262", "#c9b380"), p => { p.sheet = 2.6f; p.spread = 0.62f; p.lineWidth = 0f; p.gleam = 0.05f; p.relief = 0.5f; p.dark = 0.12f; p.other = Hex("#39415c", 1f); p.odd = Hex("#3f8f78", 0.07f); p.even = Hex("#8088b8", 0.07f);  }) },
            new ArtLook { name = "mu-road", paint = With(Paint("#453a37", "#7c6757", "#b0977a", "#d0b48c"), p => { p.sheet = 2.8f; p.spread = 0.55f; p.lineWidth = 0f; p.gleam = 0.05f; p.relief = 0.5f; p.dark = 0.18f; p.odd = Hex("#c8623a", 0.06f); p.even = Hex("#8088b8", 0.07f);  }) },
            new ArtLook { name = "mu-water", paint = With(Paint("#4f6270", "#a6946a", "#d2ab58", "#dcc490"), p => { p.sheet = 3.2f; p.spread = 0.70f; p.lineWidth = 0f; p.gleam = 0.18f; p.relief = 0.4f; p.dark = 0.34f; p.moon = 0.3f; p.drift = 0.10f; p.swell = 0.25f; p.other = Hex("#4a6480", 1f); p.odd = Hex("#e0a43c", 0.10f); p.even = Hex("#a8bcc0", 0.09f);  }) },
            new ArtLook { name = "mu-hill", paint = With(Paint("#20273a", "#323b52", "#4a5468", "#6f7280"), p => { p.sheet = 3.0f; p.spread = 0.85f; p.lineWidth = 0f; p.gleam = 0.04f; p.relief = 0.5f; p.size = 1.5f; p.dark = 0.10f; p.odd = Hex("#6d7bb0", 0.09f); p.even = Hex("#8a6a4c", 0.07f);  }) },
            new ArtLook { name = "mu-rail", paint = With(Paint("#241a1a", "#44302a", "#6b4a38", "#94694a"), p => { p.sheet = 1.4f; p.spread = 0.6f; p.lineWidth = 0.7f; p.line = Hex("#1a1518"); p.gleam = 0.1f; p.relief = 0.6f; p.odd = Hex("#4a5478", 0.10f); p.even = Hex("#b05a34", 0.07f);  }) },
            new ArtLook { name = "mu-lit", paint = With(Paint("#a8702c", "#d09a3c", "#e2b650", "#ecd08a"), p => { p.sheet = 1.2f; p.spread = 0.6f; p.lineWidth = 0f; p.dark = 0.34f; p.relief = 0.5f; p.odd = Hex("#c8623a", 0.06f);  }) },
            new ArtLook { name = "mu-ember", paint = With(Paint("#8c3a28", "#c0502f", "#d8734a", "#e2a070"), p => { p.sheet = 1.2f; p.spread = 0.6f; p.lineWidth = 0f; p.dark = 0.30f; p.relief = 0.5f;  }) },
            new ArtLook { name = "mu-grass", paint = With(Paint("#3a4232", "#6c7048", "#a39a5c", "#cdb878"), p => { p.sheet = 1.2f; p.spread = 0.8f; p.sway = 0.16f; p.lineWidth = 0f; p.bothSides = true; p.dark = 0.22f; p.relief = 0.3f; p.odd = Hex("#4a9a72", 0.16f);  }) },
            new ArtLook { name = "mu-reed", paint = With(Paint("#232a3c", "#3a4660", "#5c6a8c", "#8c94b4"), p => { p.sheet = 1.2f; p.spread = 0.8f; p.sway = 0.16f; p.lineWidth = 0f; p.bothSides = true; p.dark = 0.22f; p.relief = 0.3f; p.odd = Hex("#3f8f78", 0.07f);  }) },
            new ArtLook { name = "mu-trunk", paint = With(Paint("#33201c", "#5e3627", "#94543a", "#bd7c52"), p => { p.sheet = 1.4f; p.spread = 0.6f; p.lineWidth = 0.6f; p.line = Hex("#1c1620"); p.relief = 0.6f; p.dark = 0.2f; p.even = Hex("#8088b8", 0.07f);  }) },
            new ArtLook { name = "mu-pine", paint = With(Paint("#161d2a", "#27343a", "#3f5044", "#66704e"), p => { p.sheet = 1.7f; p.spread = 0.62f; p.sway = 0.10f; p.lineWidth = 0.8f; p.line = Hex("#121624"); p.relief = 0.5f; p.dark = 0.16f; p.odd = Hex("#3f8f78", 0.06f); p.even = Hex("#55608c", 0.09f);  }) },
            new ArtLook { name = "mu-linden", paint = With(Paint("#1c2a28", "#2f4a3a", "#4e6c46", "#7d8a50"), p => { p.sheet = 2.0f; p.spread = 0.6f; p.sway = 0.06f; p.lineWidth = 1f; p.line = Hex("#141a22"); p.relief = 0.5f; p.dark = 0.18f; p.odd = Hex("#3f8f78", 0.07f);  }) },
            new ArtLook { name = "mu-plank", paint = With(Paint("#40332c", "#6e5a48", "#9c8264", "#c4a680"), p => { p.sheet = 1.2f; p.spread = 0.6f; p.lineWidth = 0.3f; p.line = Hex("#241c1c"); p.relief = 0.6f; p.dark = 0.2f; p.odd = Hex("#c8623a", 0.06f);  }) },
            new ArtLook { name = "mu-hull", paint = With(Paint("#1b1c26", "#33323c", "#564a48", "#80705e"), p => { p.sheet = 1.4f; p.spread = 0.6f; p.lineWidth = 0.8f; p.line = Hex("#14151f"); p.dark = 0.14f; p.even = Hex("#8088b8", 0.07f);  }) },
            new ArtLook { name = "mu-town", paint = With(Paint("#3a4460", "#5c6880", "#8b929c", "#b4ab98"), p => { p.sheet = 2.0f; p.spread = 0.6f; p.lineWidth = 0f; p.dark = 0.12f;  }) },
            new ArtLook { name = "mu-roof", paint = With(Paint("#262a3c", "#453a44", "#6c4c46", "#946a54"), p => { p.sheet = 1.8f; p.spread = 0.7f; p.lineWidth = 0.5f; p.line = Hex("#181a28"); p.dark = 0.16f;  }) },
            new ArtLook { name = "mu-white", paint = With(Paint("#7b7f8a", "#a8a293", "#cfc2a2", "#e6d8b2"), p => { p.sheet = 1.8f; p.spread = 0.5f; p.lineWidth = 0.8f; p.line = Hex("#2c2e3c"); p.dark = 0.26f; p.even = Hex("#8088b8", 0.07f);  }) },
            new ArtLook { name = "mu-pane", paint = With(Paint("#141826", "#232a40", "#3a4664", "#64708c"), p => { p.sheet = 0.8f; p.spread = 0.5f; p.lineWidth = 0f; p.gleam = 0.3f;  }) },
            new ArtLook { name = "mu-window", paint = With(Paint("#b9690f", "#e89a24", "#f6c044", "#fbe28a"), p => { p.sheet = 0.8f; p.spread = 0.8f; p.glow = C(1.1f, 1.0f, 0.85f, 1f); p.lineWidth = 0f;  }) },
            new ArtLook { name = "mu-figure", paint = With(Paint("#24222a", "#4a3f40", "#75604f", "#a0866a"), p => { p.sheet = 1.1f; p.spread = 0.72f; p.lineWidth = 1.5f; p.line = Hex("#1d2a4c"); p.relief = 0.5f; p.dark = 0.20f; p.fades = true; p.odd = Hex("#4c6494", 0.10f); p.even = Hex("#a87c58", 0.08f);  }) },
            new ArtLook { name = "mu-skin", paint = With(Paint("#7a5836", "#b38a50", "#d2ab6c", "#e8cc96"), p => { p.sheet = 0.9f; p.spread = 0.24f; p.lineWidth = 0.6f; p.line = Hex("#33343c"); p.relief = 0.18f; p.dark = 0.26f; p.fades = true; p.odd = Hex("#cf9a3e", 0.10f);  }) },
            new ArtLook { name = "mu-palm", paint = With(Paint("#7c7048", "#b0a068", "#d0c08a", "#e8dcb0"), p => { p.sheet = 0.9f; p.spread = 0.24f; p.lineWidth = 0.6f; p.line = Hex("#2c4478"); p.relief = 0.18f; p.dark = 0.26f; p.fades = true; p.odd = Hex("#cf9a3e", 0.10f);  }) },
            new ArtLook { name = "mu-hollow", paint = With(Paint("#1c1a1e", "#2e2a2a", "#443c36", "#5e5446"), p => { p.sheet = 0.3f; p.spread = 0.3f; p.lineWidth = 0f; p.dark = 0.05f; p.fades = true;  }) },
            new ArtLook { name = "mu-lip", paint = With(Paint("#6e4a38", "#94624a", "#b0805c", "#c89c74"), p => { p.sheet = 0.3f; p.spread = 0.4f; p.lineWidth = 0f; p.dark = 0.2f; p.fades = true;  }) },
            new ArtLook { name = "mu-coat", paint = With(Paint("#14151e", "#25252f", "#3d3a42", "#5e5450"), p => { p.sheet = 1.2f; p.spread = 0.66f; p.lineWidth = 1f; p.line = Hex("#161c30"); p.dark = 0.10f; p.odd = Hex("#44557f", 0.10f);  }) },
            new ArtLook { name = "mu-gull", paint = With(Paint("#7a8290", "#b2b2ac", "#d8d0bc", "#f0e8d2"), p => { p.sheet = 0.5f; p.spread = 0.5f; p.lineWidth = 0.4f; p.line = Hex("#2c3040"); p.bothSides = true; p.dark = 0.34f;  }) },
            new ArtLook { name = "mu-foam", paint = With(Paint("#8a98a4", "#b8beb8", "#dcd4bc", "#f0e6ca"), p => { p.sheet = 2.4f; p.spread = 0.5f; p.lineWidth = 0f; p.dark = 0.40f; p.relief = 0.5f; p.swell = 0.25f; p.bothSides = true; }) },
            new ArtLook { name = "mu-stone", paint = With(Paint("#34343e", "#5a5654", "#857a6c", "#aea088"), p => { p.sheet = 0.5f; p.spread = 0.7f; p.lineWidth = 0.3f;  }) },
            // Café Terrace at Night: the lamplight is yellow paint, the dark is blue and violet, and there is no black.
            new ArtLook { name = "picture-cafe-terrace", unlit = true, color = C(0.96f, 0.96f, 0.96f), texture = "cafe-terrace" },
            new ArtLook { name = "ca-sky", shader = CafeSkyShader },
            new ArtLook { name = "ca-shade", shader = ShadeShader },
            new ArtLook { name = "ca-air-deep", paint = With(Paint("#0b1a44", "#0d2252", "#10306c", "#0f3a7c"), p => { p.sheet = 0.7f; p.spread = 0.5f; p.lineWidth = 0f; p.glow = C(1f, 1f, 1f, 1f); p.flicker = 0.35f; p.swell = 0.9f; p.bothSides = true; }) },
            new ArtLook { name = "ca-air-dark", paint = With(Paint("#0d2456", "#10306c", "#0f4690", "#1c5aa6"), p => { p.sheet = 0.7f; p.spread = 0.5f; p.lineWidth = 0f; p.glow = C(1f, 1f, 1f, 1f); p.flicker = 0.35f; p.swell = 0.9f; p.bothSides = true; }) },
            new ArtLook { name = "ca-air-mid", paint = With(Paint("#10306c", "#0f4690", "#1c5aa6", "#3f7cb8"), p => { p.sheet = 0.7f; p.spread = 0.5f; p.lineWidth = 0f; p.glow = C(1f, 1f, 1f, 1f); p.flicker = 0.35f; p.swell = 0.9f; p.bothSides = true; }) },
            new ArtLook { name = "ca-air-light", paint = With(Paint("#0f4690", "#1c5aa6", "#3f7cb8", "#6496c4"), p => { p.sheet = 0.7f; p.spread = 0.5f; p.lineWidth = 0f; p.glow = C(1f, 1f, 1f, 1f); p.flicker = 0.35f; p.swell = 0.9f; p.bothSides = true; }) },
            new ArtLook { name = "ca-air-pale", paint = With(Paint("#1c5aa6", "#3f7cb8", "#86aecb", "#a8c8cc"), p => { p.sheet = 0.7f; p.spread = 0.5f; p.lineWidth = 0f; p.glow = C(1f, 1f, 1f, 1f); p.flicker = 0.35f; p.swell = 0.9f; p.bothSides = true; }) },
            new ArtLook { name = "ca-star", paint = With(Paint("#e8d8a0", "#f8ecc4", "#fffae0", "#ffffff"), p => { p.sheet = 0.5f; p.spread = 0.6f; p.lineWidth = 0f; p.glow = C(1.05f, 1.02f, 0.95f, 1f); p.bothSides = true; }) },
            new ArtLook { name = "ca-star-gold", paint = With(Paint("#c88420", "#eca838", "#f8c854", "#fce89c"), p => { p.sheet = 0.5f; p.spread = 0.6f; p.lineWidth = 0f; p.glow = C(1.05f, 1.02f, 0.95f, 1f); p.bothSides = true; }) },
            new ArtLook { name = "ca-star-petal", paint = With(Paint("#c8a850", "#e8cc6c", "#f4ecc0", "#fcf8e0"), p => { p.sheet = 0.5f; p.spread = 0.6f; p.lineWidth = 0f; p.glow = C(1.05f, 1.02f, 0.95f, 1f); p.bothSides = true; }) },
            new ArtLook { name = "ca-star-pale", paint = With(Paint("#7ca09c", "#a8c0a8", "#d0d8b0", "#ece8c0"), p => { p.sheet = 0.5f; p.spread = 0.6f; p.lineWidth = 0f; p.glow = C(1.05f, 1.02f, 0.95f, 1f); p.bothSides = true; }) },
            new ArtLook { name = "ca-wall", paint = With(Paint("#24405c", "#41688a", "#56809c", "#8fb0bc"), p => { p.sheet = 1.5f; p.spread = 0.45f; p.lineWidth = 0.9f; }) },
            new ArtLook { name = "ca-pale", paint = With(Paint("#22404c", "#3a5c68", "#5c8088", "#93b0a8"), p => { p.sheet = 1.5f; p.spread = 0.45f; p.lineWidth = 0.9f; }) },
            new ArtLook { name = "ca-dark", paint = With(Paint("#0e1428", "#18203c", "#26325c", "#3c4c80"), p => { p.sheet = 1.7f; p.spread = 0.5f; p.lineWidth = 0.7f; }) },
            new ArtLook { name = "ca-violet", paint = With(Paint("#141430", "#262650", "#3a3c74", "#5c60a0"), p => { p.sheet = 1.7f; p.spread = 0.5f; p.lineWidth = 0.7f; }) },
            new ArtLook { name = "ca-lamplit", paint = With(Paint("#6a701c", "#988c20", "#c6a828", "#e4d058"), p => { p.sheet = 1.5f; p.spread = 0.55f; p.lineWidth = 0.6f; p.dark = 0.34f; }) },
            new ArtLook { name = "ca-awning", paint = With(Paint("#8a6a14", "#b98d1c", "#dcae2a", "#f4d858"), p => { p.sheet = 1.8f; p.spread = 0.6f; p.lineWidth = 0.6f; p.dark = 0.44f; p.sway = 0.06f; p.bothSides = true; }) },
            new ArtLook { name = "ca-awning-top", paint = With(Paint("#2c4450", "#54685c", "#86803c", "#b09a3c"), p => { p.sheet = 1.8f; p.spread = 0.6f; p.lineWidth = 0.6f; p.dark = 0.26f; p.sway = 0.06f; p.bothSides = true; }) },
            new ArtLook { name = "ca-deck", paint = With(Paint("#6c2c10", "#a04818", "#c86420", "#dc8838"), p => { p.sheet = 1.3f; p.spread = 0.5f; p.lineWidth = 0f; p.dark = 0.34f; }) },
            new ArtLook { name = "ca-floor", paint = With(Paint("#5a3416", "#8a5420", "#b4762c", "#d4a04c"), p => { p.sheet = 1.3f; p.spread = 0.5f; p.lineWidth = 0f; p.dark = 0.32f; }) },
            new ArtLook { name = "ca-joint", paint = With(Paint("#080c1c", "#101628", "#1a2034", "#2a2c3c"), p => { p.sheet = 1f; p.spread = 0.5f; p.lineWidth = 0f; p.dark = 0.1f; }) },
            new ArtLook { name = "ca-cobble", paint = With(Paint("#16264c", "#2e487c", "#4c6a98", "#8098b0"), p => { p.sheet = 0.5f; p.spread = 0.6f; p.lineWidth = 0f; p.dark = 0.24f; p.gleam = 0.12f; }) },
            new ArtLook { name = "ca-lit", paint = With(Paint("#54462c", "#88703c", "#b0925a", "#d2b884"), p => { p.sheet = 0.5f; p.spread = 0.6f; p.lineWidth = 0f; p.dark = 0.30f; p.gleam = 0.12f; }) },
            new ArtLook { name = "ca-rose", paint = With(Paint("#4c4060", "#786490", "#a088ac", "#c8b0c0"), p => { p.sheet = 0.5f; p.spread = 0.6f; p.lineWidth = 0f; p.dark = 0.30f; p.gleam = 0.12f; }) },
            new ArtLook { name = "ca-stone", paint = With(Paint("#38445c", "#64708a", "#949c9c", "#c8c4a8"), p => { p.sheet = 1f; p.spread = 0.5f; p.lineWidth = 0.5f; p.dark = 0.24f; }) },
            new ArtLook { name = "ca-blue", paint = With(Paint("#142448", "#24447c", "#3c6ca4", "#74a0c4"), p => { p.sheet = 1.3f; p.spread = 0.5f; p.lineWidth = 1f; p.dark = 0.24f; }) },
            new ArtLook { name = "ca-red", paint = With(Paint("#5c1c14", "#982c1c", "#c8482c", "#e48054"), p => { p.sheet = 0.8f; p.spread = 0.5f; p.lineWidth = 0.3f; p.dark = 0.34f; }) },
            new ArtLook { name = "ca-frame", paint = With(Paint("#1c3044", "#34546c", "#5c808c", "#94aca4"), p => { p.sheet = 0.6f; p.spread = 0.5f; p.lineWidth = 0f; p.dark = 0.26f; }) },
            new ArtLook { name = "ca-shutter", paint = With(Paint("#0a2428", "#17403f", "#2c6660", "#5c9484"), p => { p.sheet = 0.7f; p.spread = 0.6f; p.lineWidth = 0.6f; p.dark = 0.26f; }) },
            new ArtLook { name = "ca-door", paint = With(Paint("#241c20", "#463024", "#704a2c", "#9c7044"), p => { p.sheet = 0.8f; p.spread = 0.6f; p.lineWidth = 0.5f; p.dark = 0.26f; }) },
            new ArtLook { name = "ca-pane", paint = With(Paint("#080e20", "#121c3c", "#20305c", "#3c5488"), p => { p.sheet = 0.8f; p.spread = 0.5f; p.lineWidth = 0.5f; p.gleam = 0.5f; }) },
            new ArtLook { name = "ca-window", paint = With(Paint("#b06c10", "#e09820", "#f8c038", "#fce890"), p => { p.sheet = 0.8f; p.spread = 0.8f; p.lineWidth = 0.6f; p.glow = C(1.2f, 1.05f, 0.8f, 1f); }) },
            new ArtLook { name = "ca-flame", paint = With(Paint("#e8a020", "#f8c838", "#fce878", "#fffcd8"), p => { p.sheet = 0.3f; p.spread = 0.7f; p.lineWidth = 0.4f; p.glow = C(1.5f, 1.3f, 0.95f, 1f); }) },
            new ArtLook { name = "ca-roof", paint = With(Paint("#201c34", "#40304c", "#6c4448", "#98685c"), p => { p.sheet = 1.1f; p.spread = 1f; p.lineWidth = 0.7f; p.dark = 0.22f; }) },
            new ArtLook { name = "ca-iron", paint = With(Paint("#080c18", "#141c30", "#24304c", "#44587c"), p => { p.sheet = 0.4f; p.spread = 0.5f; p.lineWidth = 0f; p.gleam = 0.7f; p.dark = 0.12f; }) },
            new ArtLook { name = "ca-marble", paint = With(Paint("#6c8078", "#a0b49c", "#cadcc0", "#f0f4dc"), p => { p.sheet = 0.5f; p.spread = 0.35f; p.lineWidth = 0.5f; p.dark = 0.40f; p.gleam = 0.4f; }) },
            new ArtLook { name = "ca-rush", paint = With(Paint("#7c5418", "#ac7c24", "#d8a83c", "#f0d070"), p => { p.sheet = 0.4f; p.spread = 0.6f; p.lineWidth = 0.4f; p.dark = 0.34f; }) },
            new ArtLook { name = "ca-bark", paint = With(Paint("#141a28", "#28303c", "#44484c", "#6c6c60"), p => { p.sheet = 1f; p.spread = 0.6f; p.lineWidth = 0.6f; p.dark = 0.2f; }) },
            new ArtLook { name = "ca-leaf", paint = With(Paint("#0c2020", "#1c4030", "#347040", "#70a458"), p => { p.sheet = 0.9f; p.spread = 0.8f; p.lineWidth = 0f; p.dark = 0.24f; p.sway = 0.12f; p.bothSides = true; p.relief = 0.3f; }) },
            new ArtLook { name = "ca-skin", paint = With(Paint("#6c4830", "#a87c4c", "#dcb478", "#f4dcA8"), p => { p.sheet = 0.4f; p.spread = 0.16f; p.lineWidth = 0.4f; p.dark = 0.36f; p.relief = 0.3f; }) },
            new ArtLook { name = "ca-hair", paint = With(Paint("#0c0c14", "#1c1820", "#342828", "#584438"), p => { p.sheet = 0.3f; p.spread = 0.5f; p.lineWidth = 0f; p.dark = 0.16f; p.bothSides = true; }) },
            new ArtLook { name = "ca-coat", paint = With(Paint("#0c1024", "#1a2240", "#2e3a60", "#506088"), p => { p.sheet = 1f; p.spread = 0.6f; p.lineWidth = 0.7f; p.dark = 0.20f; }) },
            new ArtLook { name = "ca-jacket", paint = With(Paint("#24241c", "#44442c", "#6c6840", "#988c58"), p => { p.sheet = 1f; p.spread = 0.6f; p.lineWidth = 0.7f; p.dark = 0.24f; }) },
            new ArtLook { name = "ca-dress", paint = With(Paint("#4c1c1c", "#803028", "#b0503c", "#d48060"), p => { p.sheet = 1f; p.spread = 0.6f; p.lineWidth = 0.7f; p.dark = 0.24f; }) },
            new ArtLook { name = "ca-shawl", paint = With(Paint("#203c30", "#3c6448", "#6c8c54", "#a8b46c"), p => { p.sheet = 1f; p.spread = 0.6f; p.lineWidth = 0.7f; p.dark = 0.26f; }) },
            new ArtLook { name = "ca-dogeye", paint = With(Paint("#1a0d06", "#30190b", "#4a2a12", "#684020"), p => { p.sheet = 0.3f; p.spread = 0.4f; p.lineWidth = 0f; p.gleam = 0.8f; p.dark = 0.16f; }) },
            new ArtLook { name = "ca-pupil", paint = With(Paint("#060505", "#0d0b0a", "#161311", "#28231f"), p => { p.sheet = 0.3f; p.spread = 0.3f; p.lineWidth = 0f; p.gleam = 0.5f; }) },
            new ArtLook { name = "ca-linen", paint = With(Paint("#7c94a4", "#b4c4bc", "#e0e4cc", "#fcf8e0"), p => { p.sheet = 0.9f; p.spread = 0.4f; p.lineWidth = 0.6f; p.dark = 0.40f; }) },
            new ArtLook { name = "ca-straw", paint = With(Paint("#806020", "#b08c30", "#d8b850", "#f4e08c"), p => { p.sheet = 0.4f; p.spread = 0.6f; p.lineWidth = 0.3f; p.dark = 0.36f; p.bothSides = true; }) },
            new ArtLook { name = "ca-dog", paint = With(Paint("#4c2c18", "#805028", "#b47c40", "#dcac6c"), p => { p.sheet = 0.45f; p.spread = 0.6f; p.lineWidth = 0.4f; p.dark = 0.28f; }) },
            new ArtLook { name = "ca-horse", paint = With(Paint("#2c2834", "#54484c", "#847064", "#b49c84"), p => { p.sheet = 0.9f; p.spread = 0.6f; p.lineWidth = 0.6f; p.dark = 0.24f; }) },
            new ArtLook { name = "ca-muzzle", paint = With(Paint("#443c48", "#74646c", "#a48c8c", "#ccb4a8"), p => { p.sheet = 0.45f; p.spread = 0.5f; p.lineWidth = 0.4f; p.dark = 0.28f; }) },
            new ArtLook { name = "ca-glass", paint = With(Paint("#1c3050", "#38587c", "#6c90a0", "#b0ccc0"), p => { p.sheet = 0.9f; p.spread = 0.4f; p.lineWidth = 0f; p.dark = 0.3f; p.gleam = 0.9f; }) },
            new ArtLook { name = "ca-water", paint = With(Paint("#4c7ca0", "#84b0c0", "#bcd8d0", "#f0f8e4"), p => { p.sheet = 0.4f; p.spread = 0.6f; p.lineWidth = 0f; p.dark = 0.44f; p.gleam = 0.9f; p.drift = 0.5f; }) },
            new ArtLook { name = "ca-bottle", paint = With(Paint("#0c2418", "#1c4828", "#387440", "#78a868"), p => { p.sheet = 0.3f; p.spread = 0.5f; p.lineWidth = 0.3f; p.gleam = 0.9f; p.dark = 0.24f; }) },
            new ArtLook { name = "ca-absinthe", paint = With(Paint("#4c7430", "#7ca844", "#b4d468", "#e4f4a8"), p => { p.sheet = 0.2f; p.spread = 0.5f; p.lineWidth = 0f; p.gleam = 0.9f; p.dark = 0.40f; }) },
            new ArtLook { name = "ca-wine", paint = With(Paint("#30081c", "#601428", "#942438", "#cc5460"), p => { p.sheet = 0.2f; p.spread = 0.5f; p.lineWidth = 0f; p.gleam = 0.9f; p.dark = 0.26f; }) },
            // The Yellow House: full southern sun, so even a shadow is a color. Indoors he left the shadows out.
            new ArtLook { name = "picture-yellow-house", unlit = true, color = C(0.96f, 0.96f, 0.96f), texture = "yellow-house" },
            new ArtLook { name = "yh-bedroom", unlit = true, color = C(0.96f, 0.96f, 0.96f), texture = "bedroom" },
            new ArtLook { name = "yh-orchard", unlit = true, color = C(0.96f, 0.96f, 0.96f), texture = "house-orchard" },
            new ArtLook { name = "yh-farm", unlit = true, color = C(0.96f, 0.96f, 0.96f), texture = "house-farm" },
            new ArtLook { name = "yh-lemons", unlit = true, color = C(0.96f, 0.96f, 0.96f), texture = "house-lemons" },
            new ArtLook { name = "yh-peach", unlit = true, color = C(0.96f, 0.96f, 0.96f), texture = "house-peach" },
            new ArtLook { name = "yh-boch", unlit = true, color = C(0.96f, 0.96f, 0.96f), texture = "house-boch" },
            new ArtLook { name = "yh-milliet", unlit = true, color = C(0.96f, 0.96f, 0.96f), texture = "house-milliet" },
            new ArtLook { name = "yh-tree", unlit = true, color = C(0.96f, 0.96f, 0.96f), texture = "house-tree" },
            new ArtLook { name = "yh-sky", shader = HouseSkyShader },
            new ArtLook { name = "yh-heaven", shader = HouseStrokesShader },
            new ArtLook { name = "yh-shade", shader = ShadeShader },
            new ArtLook { name = "yh-wall", paint = Sun("#98864a", "#ccb665", "#e8d284", "#f6e8ae", 1.6f, 0.42f, 0.8f) },
            new ArtLook { name = "yh-line", paint = Sun("#8a6a24", "#b8923a", "#d8b454", "#ecd084", 0.8f, 0.5f, 0.6f) },
            new ArtLook { name = "yh-ochre", paint = Sun("#94702c", "#bf9640", "#d8b058", "#e8cc80", 1.6f, 0.45f, 0.8f) },
            new ArtLook { name = "yh-ochre-line", paint = Sun("#7c5418", "#a87820", "#c49434", "#dcb458", 0.8f, 0.5f, 0.6f) },
            new ArtLook { name = "yh-cream", paint = Sun("#8c8858", "#b8b47c", "#d8cc90", "#ece4b4", 1.6f, 0.45f, 0.8f) },
            new ArtLook { name = "yh-pale", paint = Sun("#84966c", "#a8bc88", "#c4d4a0", "#dce8c0", 1.6f, 0.45f, 0.8f) },
            new ArtLook { name = "yh-pink", paint = Sun("#8c5848", "#c08470", "#dca890", "#f0c8b0", 1.6f, 0.45f, 0.8f) },
            new ArtLook { name = "yh-terra", paint = Sun("#7c4a30", "#a86c48", "#c89068", "#e0b48c", 1.6f, 0.45f, 0.8f) },
            new ArtLook { name = "yh-bridge", paint = Sun("#6c6844", "#98905c", "#bcb074", "#d8cc94", 1.8f, 0.5f, 0.7f) },
            new ArtLook { name = "yh-frame", paint = Sun("#6c5828", "#9c8440", "#c4ac60", "#dccc8c", 0.6f, 0.5f, 0.3f) },
            new ArtLook { name = "yh-shutter", paint = Sun("#0c3824", "#186040", "#2c8850", "#58b070", 0.6f, 0.6f, 0.7f) },
            new ArtLook { name = "yh-door", paint = Sun("#0c3420", "#145834", "#207848", "#449c60", 0.8f, 0.6f, 0.6f) },
            new ArtLook { name = "yh-gray", paint = Sun("#54587c", "#7c809c", "#a4a4b4", "#c8c8c8", 0.7f, 0.5f, 0.6f) },
            new ArtLook { name = "yh-ochredoor", paint = Sun("#7c3c0c", "#b0601c", "#d08428", "#e4a848", 0.8f, 0.6f, 0.6f) },
            new ArtLook { name = "yh-pane", paint = Sun("#0c1c40", "#18305c", "#284c78", "#5080a0", 0.8f, 0.6f, 0.5f, p => { p.gleam = 0.8f; }) },
            new ArtLook { name = "yh-window", paint = Sun("#0c1c40", "#18305c", "#284c78", "#5080a0", 0.8f, 0.6f, 0.5f, p => { p.gleam = 0.8f; }) },
            new ArtLook { name = "yh-stone", paint = Sun("#847c54", "#aca478", "#ccc498", "#e4e0c0", 1f, 0.5f, 0.6f) },
            new ArtLook { name = "yh-roof", paint = Sun("#7c3414", "#b05420", "#d87830", "#eca054", 1.1f, 0.9f, 0.6f) },
            new ArtLook { name = "yh-iron", paint = Sun("#141c30", "#243048", "#3c4c64", "#6c7c8c", 0.4f, 0.5f, 0f, p => { p.gleam = 0.6f; }) },
            new ArtLook { name = "yh-lamp", paint = Sun("#1c2c2c", "#344840", "#546c58", "#88a080", 0.6f, 0.6f, 0.5f, p => { p.gleam = 0.5f; }) },
            new ArtLook { name = "yh-ground", paint = Sun("#8c7a44", "#b8a45c", "#d4c078", "#e8d89c", 1.5f, 0.42f, 0f, p => { p.gleam = 0.06f; p.other = Hex("#a8b484", 0.6f); }) },
            new ArtLook { name = "yh-dab", paint = Sun("#a87824", "#d4a034", "#ecc050", "#fce088", 0.5f, 0.6f, 0f, p => { p.gleam = 0.10f; }) },
            new ArtLook { name = "yh-dab-pale", paint = Sun("#98a070", "#bcc08c", "#d8d8a8", "#ecead0", 0.5f, 0.6f, 0f, p => { p.gleam = 0.10f; }) },
            new ArtLook { name = "yh-sand", paint = Sun("#886c40", "#b0905c", "#ccb07c", "#e4d0a0", 0.9f, 0.6f, 0f, p => { p.gleam = 0.05f; }) },
            new ArtLook { name = "yh-pavement", paint = Sun("#a07c40", "#cca458", "#e4c074", "#f4dc9c", 1.2f, 0.45f, 0f, p => { p.gleam = 0.06f; }) },
            new ArtLook { name = "yh-curb", paint = Sun("#6c7c80", "#98a498", "#bcc4a8", "#dce0c4", 0.8f, 0.5f, 0.5f) },
            new ArtLook { name = "yh-awning", paint = Sun("#a06058", "#d08c84", "#ecb0a4", "#fcd4c4", 1.3f, 0.5f, 0.6f, p => { p.sway = 0.05f; p.bothSides = true; }) },
            new ArtLook { name = "yh-wood", paint = Sun("#4c2c14", "#7c5024", "#a87838", "#cca05c", 0.7f, 0.6f, 0.5f) },
            new ArtLook { name = "yh-red", paint = Sun("#6c1c10", "#a83018", "#d85030", "#f08858", 0.6f, 0.5f, 0.4f) },
            new ArtLook { name = "yh-lemon", paint = Sun("#a07c10", "#d8b020", "#f4d440", "#fcf08c", 0.5f, 0.5f, 0.4f) },
            new ArtLook { name = "yh-blue", paint = Sun("#142c68", "#24509c", "#4080c0", "#84b4dc", 0.8f, 0.5f, 0.5f) },
            new ArtLook { name = "yh-bark", paint = Sun("#2c3040", "#4c4c50", "#706858", "#988c70", 1f, 0.6f, 0.7f) },
            new ArtLook { name = "yh-leaf", paint = Sun("#143c28", "#2c6838", "#4c8c3c", "#88b050", 0.8f, 0.8f, 0f, p => { p.sway = 0.12f; p.bothSides = true; p.relief = 0.3f; }) },
            new ArtLook { name = "yh-leaf-dark", paint = Sun("#0c2828", "#184430", "#2c603c", "#4c8448", 0.8f, 0.8f, 0f, p => { p.sway = 0.12f; p.bothSides = true; p.relief = 0.3f; }) },
            new ArtLook { name = "yh-leaf-ochre", paint = Sun("#7c5814", "#ac8020", "#d0a434", "#e8c860", 0.8f, 0.8f, 0f, p => { p.sway = 0.12f; p.bothSides = true; p.relief = 0.3f; }) },
            new ArtLook { name = "yh-grass", paint = Sun("#3c5824", "#648434", "#94ac48", "#c4cc70", 0.8f, 0.8f, 0f, p => { p.sway = 0.12f; p.bothSides = true; p.relief = 0.3f; }) },
            new ArtLook { name = "yh-lawn", paint = Sun("#4c6830", "#789044", "#a4b45c", "#ccd080", 1.4f, 0.7f, 0f, p => { p.gleam = 0.06f; }) },
            new ArtLook { name = "yh-rose", paint = Sun("#a03c50", "#d46c78", "#f0a0a0", "#fcd0c8", 0.4f, 0.6f, 0f, p => { p.bothSides = true; }) },
            new ArtLook { name = "yh-petal", paint = Sun("#a86008", "#dc9014", "#f8b828", "#fcdc68", 0.4f, 0.6f, 0.2f, p => { p.bothSides = true; }) },
            new ArtLook { name = "yh-seed", paint = Sun("#28180c", "#4c2c10", "#784c18", "#a87830", 0.3f, 0.7f, 0f) },
            new ArtLook { name = "yh-wheat", paint = Sun("#a08030", "#ccac44", "#e8cc64", "#f8e898", 3f, 0.6f, 0f) },
            new ArtLook { name = "yh-hills", paint = Sun("#44689c", "#6488b0", "#88a8bc", "#b0c4c0", 9f, 0.5f, 0f) },
            new ArtLook { name = "yh-marble", paint = Sun("#8c9c90", "#b8c4ac", "#dce0c4", "#f8f8e4", 0.5f, 0.35f, 0.5f, p => { p.gleam = 0.4f; }) },
            new ArtLook { name = "yh-steam", paint = Sun("#7c98a8", "#a4bcc0", "#ccdcd4", "#f0f4e8", 0.9f, 0.7f, 0f, p => { p.bothSides = true; }) },
            new ArtLook { name = "yh-train", paint = Sun("#0c1838", "#182850", "#2c4068", "#506888", 1f, 0.6f, 0.6f, p => { p.gleam = 0.5f; }) },
            new ArtLook { name = "yh-sulfur", paint = Sun("#dcb430", "#f0d450", "#fcec88", "#fffcd0", 0.6f, 0.5f, 0f, p => { p.glow = C(1.15f, 1.12f, 0.95f, 1f); p.bothSides = true; }) },
            new ArtLook { name = "yh-white", paint = Sun("#94a4a4", "#c0ccc0", "#e4e8d4", "#fcfcec", 1.4f, 0.4f, 0.5f) },
            new ArtLook { name = "yh-violet", paint = Sun("#7888b8", "#98acd0", "#b4c8dc", "#d0dce4", 1.5f, 0.4f, 0.5f) },
            new ArtLook { name = "yh-lilac", paint = Sun("#6074b0", "#8098c8", "#a0b4d8", "#c4d0e4", 1.0f, 0.5f, 0.6f) },
            new ArtLook { name = "yh-green", paint = Sun("#0c3420", "#18583a", "#287c50", "#58a070", 0.7f, 0.6f, 0.6f) },
            new ArtLook { name = "yh-day", paint = Sun("#c4b438", "#dcd460", "#f0ec90", "#fcfcd0", 0.8f, 0.5f, 0f, p => { p.glow = C(1.05f, 1.05f, 0.95f, 1f); }) },
            new ArtLook { name = "yh-limepane", paint = Sun("#849420", "#a8b830", "#c4cc48", "#e4e080", 0.7f, 0.6f, 0.4f) },
            new ArtLook { name = "yh-tile", paint = Sun("#6c2c1c", "#a04c30", "#c46c48", "#dc9470", 0.7f, 0.6f, 0f) },
            new ArtLook { name = "yh-redfloor", paint = Sun("#74442c", "#a06848", "#b88460", "#d0a47c", 0.9f, 0.65f, 0f, p => { p.odd = Hex("#5c9444", 0.05f); }) },
            new ArtLook { name = "yh-joint", paint = Sun("#443020", "#6c4c34", "#8c6444", "#a87c58", 1f, 0.5f, 0f) },
            new ArtLook { name = "yh-plank", paint = Sun("#7c5028", "#a87440", "#c89858", "#e0b87c", 0.9f, 0.6f, 0.3f) },
            new ArtLook { name = "yh-pine", paint = Sun("#987844", "#c4a468", "#e0c890", "#f4e4bc", 0.8f, 0.55f, 0.5f) },
            new ArtLook { name = "yh-walnut", paint = Sun("#3c2010", "#683818", "#905428", "#b47c48", 0.8f, 0.6f, 0.6f) },
            new ArtLook { name = "yh-butter", paint = Sun("#9c6c08", "#cc9c14", "#ecc030", "#fcdc68", 0.9f, 0.5f, 0.9f) },
            new ArtLook { name = "yh-rush", paint = Sun("#7c7c20", "#a8a434", "#ccc858", "#e8e490", 0.4f, 0.6f, 0.5f) },
            new ArtLook { name = "yh-orange", paint = Sun("#7c3008", "#b85014", "#e07428", "#f4a050", 0.8f, 0.5f, 0.8f) },
            new ArtLook { name = "yh-scarlet", paint = Sun("#6c1008", "#a01c0c", "#cc3018", "#e85c38", 0.8f, 0.45f, 0.5f) },
            new ArtLook { name = "yh-bluecover", paint = Sun("#142c68", "#244c94", "#3c70b4", "#78a4d0", 0.8f, 0.5f, 0.5f) },
            new ArtLook { name = "yh-sheet", paint = Sun("#b0a848", "#d0cc70", "#e8e498", "#fcf8cc", 0.8f, 0.45f, 0.4f) },
            new ArtLook { name = "yh-pillow", paint = Sun("#a8a440", "#ccc860", "#e4e088", "#f8f4bc", 0.6f, 0.45f, 0.7f) },
            new ArtLook { name = "yh-linen", paint = Sun("#9ca898", "#c8d0b4", "#ece8cc", "#fcfce8", 0.8f, 0.4f, 0.5f, p => { p.bothSides = true; }) },
            new ArtLook { name = "yh-basin", paint = Sun("#284c98", "#4870b8", "#789cd4", "#b0c8e8", 0.4f, 0.5f, 0.6f, p => { p.gleam = 0.7f; }) },
            new ArtLook { name = "yh-glass", paint = Sun("#5c8c94", "#90b8b4", "#c0dcd0", "#f0fcf0", 0.5f, 0.4f, 0.5f, p => { p.gleam = 0.9f; }) },
            new ArtLook { name = "yh-blueline", paint = Sun("#203878", "#3454a0", "#5078c0", "#80a0d4", 0.4f, 0.5f, 0f) },
            new ArtLook { name = "yh-jug", paint = Sun("#4c5c28", "#7c8c3c", "#b0b058", "#dcd48c", 0.4f, 0.5f, 0.6f, p => { p.gleam = 0.6f; }) },
            new ArtLook { name = "yh-bluepot", paint = Sun("#142c74", "#2450a4", "#4478c8", "#88b0e0", 0.4f, 0.5f, 0.6f, p => { p.gleam = 0.8f; }) },
            new ArtLook { name = "yh-print", paint = Sun("#c8c888", "#dcdca0", "#ece8b8", "#fcf8d8", 0.6f, 0.35f, 0f) },
            new ArtLook { name = "yh-smock", paint = Sun("#2c5c84", "#4880a8", "#70a4c4", "#a4c8d8", 0.6f, 0.55f, 0.5f) },
            new ArtLook { name = "yh-canvas-yellow", paint = Sun("#c0a030", "#dcc04c", "#f0d870", "#fcec9c", 0.5f, 0.45f, 0f) },
            new ArtLook { name = "yh-canvas-blue", paint = Sun("#3c94a0", "#60b4b4", "#8cd0c4", "#b8e4d4", 0.5f, 0.45f, 0f) },
            new ArtLook { name = "yh-skin", paint = Sun("#8c5830", "#c08c54", "#e8bc80", "#fce0b0", 0.4f, 0.16f, 0.4f, p => { p.relief = 0.3f; }) },
            new ArtLook { name = "yh-hair", paint = Sun("#181420", "#342428", "#54382c", "#805c40", 0.3f, 0.5f, 0f, p => { p.bothSides = true; }) },
            new ArtLook { name = "yh-coat", paint = Sun("#1c2848", "#304470", "#4c6494", "#8098b8", 0.9f, 0.6f, 0.6f) },
            new ArtLook { name = "yh-jacket", paint = Sun("#544820", "#84703c", "#ac9454", "#d0bc80", 0.9f, 0.6f, 0.6f) },
            new ArtLook { name = "yh-dress", paint = Sun("#947010", "#c49c20", "#e4c040", "#f4dc7c", 0.9f, 0.6f, 0.6f) },
            new ArtLook { name = "yh-shawl", paint = Sun("#3c5078", "#6078a0", "#90a4c0", "#c4d0d8", 0.9f, 0.6f, 0.6f) },
            new ArtLook { name = "yh-straw", paint = Sun("#98702c", "#cca040", "#ecc85c", "#fce898", 0.4f, 0.6f, 0.3f, p => { p.bothSides = true; }) },
            new ArtLook { name = "yh-uniform", paint = Sun("#0c1c50", "#183080", "#2c4ca4", "#5478c4", 0.9f, 0.5f, 0.8f) },
            new ArtLook { name = "yh-gold", paint = Sun("#a87414", "#dca428", "#f8cc48", "#fcec98", 0.3f, 0.4f, 0.3f, p => { p.gleam = 0.9f; }) },
            new ArtLook { name = "yh-beard", paint = Sun("#6c4c20", "#9c7434", "#c49c54", "#e0c488", 0.3f, 0.6f, 0f, p => { p.bothSides = true; }) },
            new ArtLook { name = "yh-horse", paint = Sun("#584838", "#8c7458", "#b89c78", "#dcc8a4", 0.9f, 0.6f, 0f) },
            new ArtLook { name = "yh-muzzle", paint = Sun("#54484c", "#887878", "#b09c94", "#d4c4b4", 0.45f, 0.5f, 0.4f) },
            new ArtLook { name = "yh-lamplit", paint = Sun("#a87414", "#dca428", "#f8cc48", "#fcec98", 0.3f, 0.4f, 0.3f, p => { p.gleam = 0.9f; }) },
            new ArtLook { name = "yh-cart", paint = Sun("#183870", "#2c5ca0", "#4c88c0", "#8cb8d8", 0.9f, 0.6f, 0.7f) },
            new ArtLook { name = "yh-absinthe", paint = Sun("#5c8430", "#8cb448", "#bcd868", "#e8f4a8", 0.2f, 0.5f, 0f, p => { p.gleam = 0.9f; }) },
            new ArtLook { name = "yh-wine", paint = Sun("#48081c", "#842030", "#b83844", "#e07870", 0.2f, 0.5f, 0f, p => { p.gleam = 0.9f; }) },
            new ArtLook { name = "yh-hen", paint = Sun("#a86830", "#d09850", "#ecc480", "#fce8b8", 0.35f, 0.6f, 0f) },
            new ArtLook { name = "yh-hen-dark", paint = Sun("#4c1c10", "#7c3418", "#a85428", "#d08448", 0.35f, 0.6f, 0f) },
            new ArtLook { name = "yh-comb", paint = Sun("#8c1410", "#c02418", "#e84830", "#fc8468", 0.2f, 0.5f, 0.2f, p => { p.bothSides = true; }) },
            new ArtLook { name = "yh-swift", paint = Sun("#0c1430", "#1c2848", "#2c4060", "#506880", 0.4f, 0.5f, 0f, p => { p.bothSides = true; }) },
            // Starry Night Over the Rhone. The photograph of the canvas is dark; these are lifted toward what he wrote of it.
            new ArtLook { name = "picture-rhone", unlit = true, color = C(0.96f, 0.96f, 0.96f), texture = "rhone" },
            new ArtLook { name = "rh-sky", shader = RhoneSkyShader },
            new ArtLook { name = "rh-water", shader = RhoneWaterShader },
            new ArtLook { name = "rh-shade", shader = ShadeShader },
            new ArtLook { name = "rh-air-deep", paint = With(Paint("#0c1a34", "#102040", "#14305a", "#1a3e64"), p => { p.sheet = 0.7f; p.spread = 0.5f; p.lineWidth = 0f; p.glow = C(1f, 1f, 1f, 1f); p.flicker = 0.05f; p.bothSides = true; }) },
            new ArtLook { name = "rh-air-dark", paint = With(Paint("#102244", "#163458", "#1e466e", "#28587e"), p => { p.sheet = 0.7f; p.spread = 0.5f; p.lineWidth = 0f; p.glow = C(1f, 1f, 1f, 1f); p.flicker = 0.05f; p.bothSides = true; }) },
            new ArtLook { name = "rh-air-mid", paint = With(Paint("#163458", "#20507a", "#2e6488", "#437ba0"), p => { p.sheet = 0.7f; p.spread = 0.5f; p.lineWidth = 0f; p.glow = C(1f, 1f, 1f, 1f); p.flicker = 0.05f; p.bothSides = true; }) },
            new ArtLook { name = "rh-air-light", paint = With(Paint("#1e4a72", "#2e6488", "#4a82a0", "#6a9eb0"), p => { p.sheet = 0.7f; p.spread = 0.5f; p.lineWidth = 0f; p.glow = C(1f, 1f, 1f, 1f); p.flicker = 0.05f; p.bothSides = true; }) },
            new ArtLook { name = "rh-air-pale", paint = With(Paint("#2e6488", "#4a86a4", "#74aab4", "#9cc4b8"), p => { p.sheet = 0.7f; p.spread = 0.5f; p.lineWidth = 0f; p.glow = C(1f, 1f, 1f, 1f); p.flicker = 0.05f; p.bothSides = true; }) },
            new ArtLook { name = "rh-star", paint = With(Paint("#e8dca0", "#f8f0c4", "#fffbe4", "#ffffff"), p => { p.sheet = 0.5f; p.spread = 0.6f; p.lineWidth = 0f; p.glow = C(1.1f, 1.06f, 0.96f, 1f); p.bothSides = true; p.flicker = 0.08f; }) },
            new ArtLook { name = "rh-raypale", paint = With(Paint("#a8b860", "#c8d480", "#e2e8a8", "#f6f4d0"), p => { p.sheet = 0.5f; p.spread = 0.6f; p.lineWidth = 0f; p.glow = C(1f, 1f, 1f, 1f); p.bothSides = true; p.flicker = 0.08f; }) },
            new ArtLook { name = "rh-ray", paint = With(Paint("#5c7c34", "#80a044", "#a4bc58", "#c8d47c"), p => { p.sheet = 0.5f; p.spread = 0.6f; p.lineWidth = 0f; p.glow = C(1f, 1f, 1f, 1f); p.bothSides = true; p.flicker = 0.08f; }) },
            new ArtLook { name = "rh-raydeep", paint = With(Paint("#2c5440", "#3c6c48", "#54864c", "#789c54"), p => { p.sheet = 0.5f; p.spread = 0.6f; p.lineWidth = 0f; p.glow = C(1f, 1f, 1f, 1f); p.bothSides = true; p.flicker = 0.08f; }) },
            new ArtLook { name = "rh-halo", paint = With(Paint("#1c4450", "#285a58", "#3a7060", "#548468"), p => { p.sheet = 0.5f; p.spread = 0.6f; p.lineWidth = 0f; p.glow = C(1f, 1f, 1f, 1f); p.bothSides = true; }) },
            new ArtLook { name = "rh-haloblue", paint = With(Paint("#183c60", "#245070", "#326880", "#48808c"), p => { p.sheet = 0.5f; p.spread = 0.6f; p.lineWidth = 0f; p.glow = C(1f, 1f, 1f, 1f); p.bothSides = true; }) },
            new ArtLook { name = "rh-raywhite", paint = With(Paint("#7c94b4", "#a4b8cc", "#ccd8dc", "#f0f4f0"), p => { p.sheet = 0.5f; p.spread = 0.6f; p.lineWidth = 0f; p.glow = C(1f, 1f, 1f, 1f); p.bothSides = true; p.flicker = 0.08f; }) },
            new ArtLook { name = "rh-quay", paint = With(Paint("#1c2638", "#2c3a4c", "#404e58", "#5c685c"), p => { p.sheet = 1.3f; p.spread = 0.55f; p.lineWidth = 0f; p.dark = 0.22f; }) },
            new ArtLook { name = "rh-lip", paint = With(Paint("#2a3444", "#46525c", "#687468", "#8c9478"), p => { p.sheet = 0.9f; p.spread = 0.55f; p.lineWidth = 0.5f; p.dark = 0.22f; }) },
            new ArtLook { name = "rh-stone", paint = With(Paint("#121a28", "#1e2a3c", "#2e3c4c", "#46545c"), p => { p.sheet = 1.4f; p.spread = 0.55f; p.lineWidth = 0.6f; p.dark = 0.22f; }) },
            new ArtLook { name = "rh-ground", paint = With(Paint("#14202a", "#1e2e30", "#2c4038", "#445844"), p => { p.sheet = 2.0f; p.spread = 0.55f; p.lineWidth = 0f; p.dark = 0.22f; }) },
            new ArtLook { name = "rh-shore", paint = With(Paint("#1c2434", "#2c3440", "#424638", "#5c6040"), p => { p.sheet = 1.1f; p.spread = 0.55f; p.lineWidth = 0f; p.dark = 0.22f; }) },
            new ArtLook { name = "rh-dabblue", paint = With(Paint("#1c2c5c", "#2c447c", "#40609c", "#6484b4"), p => { p.sheet = 0.6f; p.spread = 0.55f; p.lineWidth = 0f; p.dark = 0.22f; }) },
            new ArtLook { name = "rh-dabmauve", paint = With(Paint("#2e2848", "#483c64", "#665680", "#8c7a9c"), p => { p.sheet = 0.6f; p.spread = 0.55f; p.lineWidth = 0f; p.dark = 0.22f; }) },
            new ArtLook { name = "rh-dabolive", paint = With(Paint("#2e3818", "#4c5824", "#707c34", "#98a050"), p => { p.sheet = 0.6f; p.spread = 0.55f; p.lineWidth = 0f; p.dark = 0.22f; }) },
            new ArtLook { name = "rh-sand", paint = With(Paint("#4c4c28", "#747040", "#a09860", "#ccc490"), p => { p.sheet = 0.6f; p.spread = 0.55f; p.lineWidth = 0f; p.dark = 0.28f; }) },
            new ArtLook { name = "rh-reed", paint = With(Paint("#20341c", "#38542a", "#587a38", "#84a050"), p => { p.sheet = 0.7f; p.spread = 0.55f; p.lineWidth = 0f; p.dark = 0.22f; p.sway = 0.10f; p.bothSides = true; }) },
            new ArtLook { name = "rh-reedblue", paint = With(Paint("#182c40", "#284860", "#40687c", "#688c94"), p => { p.sheet = 0.7f; p.spread = 0.55f; p.lineWidth = 0f; p.dark = 0.22f; p.sway = 0.10f; p.bothSides = true; }) },
            new ArtLook { name = "rh-leaf", paint = With(Paint("#12241c", "#20402a", "#365c34", "#5c8044"), p => { p.sheet = 0.8f; p.spread = 0.55f; p.lineWidth = 0f; p.dark = 0.2f; p.sway = 0.08f; p.bothSides = true; }) },
            new ArtLook { name = "rh-leafblue", paint = With(Paint("#101e34", "#1c3450", "#2e4c68", "#4c6c80"), p => { p.sheet = 0.8f; p.spread = 0.55f; p.lineWidth = 0f; p.dark = 0.2f; p.sway = 0.08f; p.bothSides = true; }) },
            new ArtLook { name = "rh-town", paint = With(Paint("#141c30", "#1e2a40", "#2c3a50", "#445464"), p => { p.sheet = 1.6f; p.spread = 0.55f; p.lineWidth = 0.6f; p.dark = 0.22f; }) },
            new ArtLook { name = "rh-townblue", paint = With(Paint("#101a34", "#182848", "#24385c", "#3a4e6c"), p => { p.sheet = 1.6f; p.spread = 0.55f; p.lineWidth = 0.6f; p.dark = 0.22f; }) },
            new ArtLook { name = "rh-townviolet", paint = With(Paint("#18182e", "#262644", "#363858", "#4c5068"), p => { p.sheet = 1.6f; p.spread = 0.55f; p.lineWidth = 0.6f; p.dark = 0.22f; }) },
            new ArtLook { name = "rh-yellow", paint = With(Paint("#5c5420", "#847628", "#ac9a34", "#d0c050"), p => { p.sheet = 1.5f; p.spread = 0.55f; p.lineWidth = 0.6f; p.dark = 0.22f; }) },
            new ArtLook { name = "rh-frame", paint = With(Paint("#1a2838", "#2a3e4c", "#40585c", "#64786c"), p => { p.sheet = 0.8f; p.spread = 0.55f; p.lineWidth = 0f; p.dark = 0.22f; }) },
            new ArtLook { name = "rh-shutter", paint = With(Paint("#10242c", "#1c3c40", "#2e5854", "#4c7c6c"), p => { p.sheet = 0.7f; p.spread = 0.55f; p.lineWidth = 0.5f; p.dark = 0.22f; }) },
            new ArtLook { name = "rh-pane", paint = With(Paint("#0a1024", "#101c38", "#1a2c50", "#304870"), p => { p.sheet = 0.8f; p.spread = 0.55f; p.lineWidth = 0.4f; p.dark = 0.14f; p.gleam = 0.5f; }) },
            new ArtLook { name = "rh-roof", paint = With(Paint("#181a2c", "#2a2a40", "#403c4c", "#5c545c"), p => { p.sheet = 1.1f; p.spread = 0.55f; p.lineWidth = 0.6f; p.dark = 0.22f; }) },
            new ArtLook { name = "rh-lit", paint = With(Paint("#a86410", "#d89020", "#f4b838", "#fce090"), p => { p.sheet = 0.8f; p.spread = 0.8f; p.lineWidth = 0.5f; p.glow = C(1.1f, 0.95f, 0.7f, 1f); p.flicker = 0.05f; }) },
            new ArtLook { name = "rh-flame", paint = With(Paint("#e8a020", "#f8c838", "#fce878", "#fffcd8"), p => { p.sheet = 0.3f; p.spread = 0.7f; p.lineWidth = 0f; p.glow = C(1.4f, 1.25f, 0.9f, 1f); p.flicker = 0.12f; p.bothSides = true; }) },
            new ArtLook { name = "rh-gold", paint = With(Paint("#c08818", "#e0ac28", "#f4cc48", "#fce890"), p => { p.sheet = 0.4f; p.spread = 0.7f; p.lineWidth = 0f; p.glow = C(1.1f, 1.02f, 0.85f, 1f); p.flicker = 0.08f; p.bothSides = true; }) },
            new ArtLook { name = "rh-orange", paint = With(Paint("#a85410", "#cc7418", "#e49428", "#f4b850"), p => { p.sheet = 0.4f; p.spread = 0.7f; p.lineWidth = 0f; p.glow = C(1f, 1f, 1f, 1f); p.flicker = 0.08f; p.bothSides = true; }) },
            new ArtLook { name = "rh-glow", paint = With(Paint("#6c5c18", "#947c20", "#b89c30", "#d8c054"), p => { p.sheet = 0.6f; p.spread = 0.6f; p.lineWidth = 0f; p.glow = C(0.85f, 0.85f, 0.85f, 1f); p.bothSides = true; }) },
            new ArtLook { name = "rh-glowgreen", paint = With(Paint("#28402c", "#40582c", "#5c7430", "#84943c"), p => { p.sheet = 0.6f; p.spread = 0.6f; p.lineWidth = 0f; p.glow = C(0.85f, 0.85f, 0.85f, 1f); p.bothSides = true; }) },
            new ArtLook { name = "rh-iron", paint = With(Paint("#0a101c", "#141e2e", "#223040", "#3c4c5c"), p => { p.sheet = 0.5f; p.spread = 0.55f; p.lineWidth = 0f; p.dark = 0.14f; p.gleam = 0.5f; }) },
            new ArtLook { name = "rh-wood", paint = With(Paint("#241c18", "#40322a", "#64503c", "#8c7454"), p => { p.sheet = 0.6f; p.spread = 0.55f; p.lineWidth = 0.4f; p.dark = 0.26f; }) },
            new ArtLook { name = "rh-bark", paint = With(Paint("#141c28", "#242e38", "#3c4444", "#5c6054"), p => { p.sheet = 1.0f; p.spread = 0.55f; p.lineWidth = 0.6f; p.dark = 0.22f; }) },
            new ArtLook { name = "rh-hull", paint = With(Paint("#0e1420", "#1a2432", "#2c3a46", "#4c5c5c"), p => { p.sheet = 0.9f; p.spread = 0.55f; p.lineWidth = 0.6f; p.dark = 0.22f; }) },
            new ArtLook { name = "rh-hullin", paint = With(Paint("#1c2028", "#30363a", "#4c5048", "#707058"), p => { p.sheet = 0.8f; p.spread = 0.55f; p.lineWidth = 0.4f; p.dark = 0.26f; }) },
            new ArtLook { name = "rh-rim", paint = With(Paint("#1c2830", "#34443c", "#56643e", "#8a9058"), p => { p.sheet = 0.6f; p.spread = 0.55f; p.lineWidth = 0.3f; p.dark = 0.3f; }) },
            new ArtLook { name = "rh-mast", paint = With(Paint("#0e141e", "#1c2430", "#30383c", "#50564c"), p => { p.sheet = 0.6f; p.spread = 0.55f; p.lineWidth = 0.4f; p.dark = 0.22f; }) },
            new ArtLook { name = "rh-linen", paint = With(Paint("#4c5c70", "#7c8c94", "#a8b0a4", "#d0d0b8"), p => { p.sheet = 0.7f; p.spread = 0.55f; p.lineWidth = 0.4f; p.dark = 0.34f; }) },
            new ArtLook { name = "rh-rush", paint = With(Paint("#50401c", "#7c6428", "#a88c3c", "#d0b860"), p => { p.sheet = 0.3f; p.spread = 0.55f; p.lineWidth = 0.3f; p.dark = 0.28f; }) },
            new ArtLook { name = "rh-skin", paint = With(Paint("#5c4830", "#947848", "#c8a868", "#e8d49c"), p => { p.sheet = 0.4f; p.spread = 0.16f; p.lineWidth = 0.3f; p.dark = 0.38f; }) },
            new ArtLook { name = "rh-hair", paint = With(Paint("#0c0c14", "#1c1a22", "#34302c", "#544c3c"), p => { p.sheet = 0.3f; p.spread = 0.55f; p.lineWidth = 0f; p.dark = 0.2f; }) },
            new ArtLook { name = "rh-red", paint = With(Paint("#54201c", "#843428", "#b05440", "#cc8060"), p => { p.sheet = 0.3f; p.spread = 0.55f; p.lineWidth = 0f; p.dark = 0.3f; }) },
            new ArtLook { name = "rh-straw", paint = With(Paint("#806420", "#b09030", "#d8bc4c", "#f4e488"), p => { p.sheet = 0.4f; p.spread = 0.55f; p.lineWidth = 0.3f; p.dark = 0.38f; p.bothSides = true; }) },
            new ArtLook { name = "rh-coat", paint = With(Paint("#0e1530", "#182448", "#283a62", "#486084"), p => { p.sheet = 0.8f; p.spread = 0.55f; p.lineWidth = 0.6f; p.dark = 0.26f; }) },
            new ArtLook { name = "rh-trousers", paint = With(Paint("#0c1226", "#161f3a", "#24304e", "#3e4e6c"), p => { p.sheet = 0.8f; p.spread = 0.55f; p.lineWidth = 0.6f; p.dark = 0.24f; }) },
            new ArtLook { name = "rh-shawl", paint = With(Paint("#30381a", "#525a28", "#7c8038", "#a8a858"), p => { p.sheet = 0.6f; p.spread = 0.55f; p.lineWidth = 0.5f; p.dark = 0.32f; }) },
            new ArtLook { name = "rh-dress", paint = With(Paint("#1c1420", "#342030", "#502c38", "#744848"), p => { p.sheet = 0.8f; p.spread = 0.55f; p.lineWidth = 0.6f; p.dark = 0.24f; }) },
            new ArtLook { name = "rh-frog", paint = With(Paint("#1c3818", "#345c20", "#588830", "#8cb848"), p => { p.sheet = 0.12f; p.spread = 0.55f; p.lineWidth = 0.3f; p.dark = 0.32f; p.gleam = 0.6f; }) },
            new ArtLook { name = "rh-heron", paint = With(Paint("#38485c", "#5c7084", "#8898a4", "#b8c4c4"), p => { p.sheet = 0.4f; p.spread = 0.55f; p.lineWidth = 0.3f; p.dark = 0.3f; }) },
            new ArtLook { name = "rh-fish", paint = With(Paint("#3c5468", "#6c8894", "#a0b8b4", "#dce8d4"), p => { p.sheet = 0.2f; p.spread = 0.55f; p.lineWidth = 0.3f; p.dark = 0.34f; p.gleam = 0.9f; p.bothSides = true; }) },
            new ArtLook { name = "rh-pebble", paint = With(Paint("#30363c", "#505654", "#787c6c", "#a4a488"), p => { p.sheet = 0.2f; p.spread = 0.55f; p.lineWidth = 0.4f; p.dark = 0.3f; }) },
            new ArtLook { name = "rh-pebbleblue", paint = With(Paint("#26344c", "#3e506c", "#5c7490", "#8ca0ac"), p => { p.sheet = 0.2f; p.spread = 0.55f; p.lineWidth = 0.4f; p.dark = 0.3f; }) },
            // Road with Cypress and Star, read from the canvas and lifted a little, for it is evening and nothing there is black.
            // ---- the olive grove ----
            new ArtLook { name = "picture-olive-trees", unlit = true, color = C(0.96f, 0.96f, 0.96f), texture = "olive-trees" },
            new ArtLook { name = "ot-sky", shader = HouseSkyShader },
            new ArtLook { name = "ot-heaven", shader = HouseStrokesShader },
            new ArtLook { name = "ot-shade", shader = ShadeShader },
            new ArtLook { name = "ot-ground", paint = Sun("#94785a", "#b09470", "#c8b088", "#dccaa4", 1.2f, 0.55f, 0f) },
            new ArtLook { name = "ot-earth", paint = Sun("#8c7050", "#a88c68", "#c0a880", "#d4c09c", 1.2f, 0.55f, 0f) },
            new ArtLook { name = "ot-rust", paint = Sun("#a04828", "#bc6038", "#d07c50", "#e09c78", 2.2f, 0.24f, 0f) },
            new ArtLook { name = "ot-mint", paint = Sun("#7c9c6c", "#9cb884", "#b8d09c", "#d0e0b8", 2.2f, 0.24f, 0f) },
            new ArtLook { name = "ot-lemon", paint = Sun("#b0ac40", "#ccc858", "#e0dc78", "#f0eca4", 2.2f, 0.24f, 0f) },
            new ArtLook { name = "ot-blue", paint = Sun("#6484b0", "#80a0c4", "#a0b8d0", "#c0d0dc", 2.2f, 0.24f, 0f) },
            new ArtLook { name = "ot-white", paint = Sun("#c4c8bc", "#d8dccc", "#e8eadc", "#f6f6ec", 2.2f, 0.24f, 0f) },
            new ArtLook { name = "ot-green", paint = Sun("#1c5438", "#347048", "#508c5c", "#78a87c", 2.2f, 0.24f, 0f, p => { p.bothSides = true; }) },
            new ArtLook { name = "ot-sand", paint = Sun("#a88864", "#c0a07c", "#d4b898", "#e4d0b4", 2.2f, 0.24f, 0f) },
            new ArtLook { name = "ot-meadow", paint = Sun("#1c6424", "#2c7c2c", "#48943c", "#6cac50", 0.6f, 0.5f, 0f) },
            new ArtLook { name = "ot-meadowlight", paint = Sun("#5c8c1c", "#7ca42c", "#9cbc44", "#bcd070", 0.6f, 0.5f, 0f) },
            new ArtLook { name = "ot-stone", paint = Sun("#7c8080", "#9ca09c", "#b8b8ac", "#d0d0c4", 0.5f, 0.5f, 0.4f) },
            new ArtLook { name = "ot-stoneblue", paint = Sun("#5c6c84", "#7888a0", "#98a8b8", "#b8c4cc", 0.5f, 0.5f, 0.4f) },
            new ArtLook { name = "ot-ink", paint = Sun("#080c18", "#101828", "#1c2840", "#303c54", 0.4f, 0.5f, 0f, p => { p.bothSides = true; }) },
            new ArtLook { name = "ot-poppy", paint = Sun("#a42c14", "#c8401c", "#dc582c", "#ec7c50", 0.3f, 0.4f, 0f, p => { p.bothSides = true; }) },
            new ArtLook { name = "ot-leaf", paint = Sun("#6c7814", "#8c981c", "#a8b030", "#c4c858", 0.3f, 0.5f, 0f, p => { p.bothSides = true; }) },
            new ArtLook { name = "ot-dry", paint = Sun("#988444", "#b8a45c", "#d0c07c", "#e4d8a0", 0.4f, 0.5f, 0f, p => { p.sway = 0.10f; p.bothSides = true; }) },
            new ArtLook { name = "ot-tuft", paint = Sun("#4c7038", "#688c48", "#88a860", "#a8c080", 0.4f, 0.5f, 0f, p => { p.sway = 0.10f; p.bothSides = true; }) },
            new ArtLook { name = "ot-bark", paint = Sun("#6c5028", "#8c6c38", "#ac8c4c", "#ccac6c", 0.5f, 0.5f, 0.4f) },
            new ArtLook { name = "ot-barklight", paint = Sun("#947848", "#b0945c", "#c8b07c", "#dcc8a0", 0.5f, 0.5f, 0f) },
            new ArtLook { name = "ot-barkred", paint = Sun("#4c241c", "#683828", "#84503c", "#a07058", 0.5f, 0.5f, 0f) },
            new ArtLook { name = "ot-heart", paint = Sun("#2c4840", "#3e5c50", "#54746a", "#708c80", 0.9f, 0.55f, 0f) },
            new ArtLook { name = "ot-heartblue", paint = Sun("#142444", "#243860", "#385078", "#506890", 0.9f, 0.55f, 0f) },
            new ArtLook { name = "ot-heartpale", paint = Sun("#688898", "#80a0ac", "#9cb4bc", "#b8c8cc", 0.9f, 0.55f, 0f) },
            new ArtLook { name = "ot-pale", paint = Sun("#90acb8", "#acc4cc", "#c4d4d4", "#dce4dc", 0.5f, 0.5f, 0f, p => { p.bothSides = true; }) },
            new ArtLook { name = "ot-skyblue", paint = Sun("#5880b8", "#7898c8", "#98b4d4", "#b8ccdc", 0.5f, 0.5f, 0f, p => { p.bothSides = true; }) },
            new ArtLook { name = "ot-gray", paint = Sun("#587870", "#749488", "#94aca0", "#b4c4b4", 0.5f, 0.5f, 0f, p => { p.bothSides = true; }) },
            new ArtLook { name = "ot-lime", paint = Sun("#7c9038", "#98a84c", "#b4c068", "#ccd48c", 0.5f, 0.5f, 0f, p => { p.bothSides = true; }) },
            new ArtLook { name = "ot-navy", paint = Sun("#0c1c4c", "#183068", "#284884", "#4868a0", 0.5f, 0.5f, 0f, p => { p.bothSides = true; }) },
            new ArtLook { name = "ot-cobalt", paint = Sun("#1c409c", "#2c58b4", "#4874c4", "#7094d4", 0.5f, 0.5f, 0f, p => { p.bothSides = true; }) },
            new ArtLook { name = "ot-hillfar", paint = Sun("#7088b0", "#889cc0", "#a0b0cc", "#bcc8d8", 6f, 0.55f, 0f) },
            new ArtLook { name = "ot-hill", paint = Sun("#48648c", "#6078a0", "#7c90b0", "#9caabf", 5f, 0.55f, 0f) },
            new ArtLook { name = "ot-wood", paint = Sun("#342a18", "#544628", "#766440", "#988460", 0.5f, 0.5f, 0.4f) },
            new ArtLook { name = "ot-cicada", paint = Sun("#504838", "#706650", "#908468", "#b0a484", 0.2f, 0.5f, 0f) },
            new ArtLook { name = "ot-cicadapale", paint = Sun("#706850", "#908868", "#b0a888", "#ccc4a8", 0.2f, 0.5f, 0f) },
            new ArtLook { name = "ot-wing", paint = Sun("#8c9c98", "#a8b4ac", "#c4ccc0", "#dce0d4", 0.2f, 0.4f, 0f, p => { p.gleam = 0.6f; p.bothSides = true; }) },
            new ArtLook { name = "ot-beetle", paint = Sun("#0c4c24", "#147434", "#2c9c48", "#70cc70", 0.2f, 0.4f, 0f, p => { p.gleam = 0.9f; }) },
            new ArtLook { name = "ot-goat", paint = Sun("#b8b0a0", "#d0cabc", "#e4e0d2", "#f4f0e6", 0.4f, 0.4f, 0f) },
            new ArtLook { name = "ot-goatrust", paint = Sun("#6c3c20", "#8c5430", "#ac7048", "#c89068", 0.4f, 0.5f, 0f) },
            new ArtLook { name = "ot-goatdark", paint = Sun("#4c3428", "#685040", "#847058", "#a08c74", 0.4f, 0.5f, 0f) },
            new ArtLook { name = "ot-goatpink", paint = Sun("#a88078", "#c09890", "#d4b0a8", "#e4c8c0", 0.3f, 0.4f, 0f) },
            new ArtLook { name = "ot-goateye", paint = Sun("#6c4812", "#926820", "#b48a38", "#ccaa5c", 0.2f, 0.4f, 0f, p => { p.gleam = 0.7f; }) },
            new ArtLook { name = "ot-pupil", paint = Sun("#060505", "#0d0b0a", "#161311", "#28231f", 0.3f, 0.3f, 0f, p => { p.gleam = 0.35f; }) },
            new ArtLook { name = "ot-horn", paint = Sun("#5c5448", "#7c7464", "#9c9480", "#bcb4a0", 0.3f, 0.5f, 0f) },
            new ArtLook { name = "ot-rope", paint = Sun("#8c7850", "#a89468", "#c4b084", "#dccca8", 0.3f, 0.5f, 0f) },
            // ---- the poet's garden ----
            new ArtLook { name = "picture-poets-garden", unlit = true, color = C(0.96f, 0.96f, 0.96f), texture = "poets-garden" },
            new ArtLook { name = "pg-sky", shader = HouseSkyShader },
            new ArtLook { name = "pg-heaven", shader = HouseStrokesShader },
            new ArtLook { name = "pg-shade", shader = ShadeShader },
            new ArtLook { name = "pg-lawn", paint = Sun("#2c4c18", "#44681f", "#5a7c2a", "#789440", 1.2f, 0.55f, 0f) },
            new ArtLook { name = "pg-lawndab", paint = Sun("#365c1c", "#4e7828", "#68903a", "#8ca854", 0.6f, 0.5f, 0f) },
            new ArtLook { name = "pg-lawnlight", paint = Sun("#5c7c2c", "#7c9838", "#9cb050", "#bcc878", 0.6f, 0.5f, 0f) },
            new ArtLook { name = "pg-lawnbrown", paint = Sun("#4c4418", "#6a5c20", "#887830", "#a89848", 0.6f, 0.5f, 0f) },
            new ArtLook { name = "pg-lawnblue", paint = Sun("#103c30", "#1c5444", "#306c58", "#508870", 0.6f, 0.5f, 0f) },
            new ArtLook { name = "pg-earth", paint = Sun("#3c3c1c", "#5c5828", "#7c7438", "#9c9450", 1.2f, 0.55f, 0f) },
            new ArtLook { name = "pg-gravel", paint = Sun("#7c7044", "#a0905c", "#beae78", "#d8cc98", 0.8f, 0.5f, 0f) },
            new ArtLook { name = "pg-gravelpale", paint = Sun("#a09468", "#bcb082", "#d4ca9e", "#e8e0bc", 0.8f, 0.5f, 0f) },
            new ArtLook { name = "pg-gravelpink", paint = Sun("#8c6c50", "#ac886a", "#c8a688", "#dcc4a8", 0.8f, 0.5f, 0f) },
            new ArtLook { name = "pg-stem", paint = Sun("#345c24", "#4c7c30", "#6c9c44", "#90b860", 0.4f, 0.5f, 0f, p => { p.sway = 0.10f; }) },
            new ArtLook { name = "pg-longblade", paint = Sun("#68781c", "#8c982c", "#b0b444", "#ccd06c", 0.5f, 0.5f, 0f, p => { p.sway = 0.12f; p.bothSides = true; }) },
            new ArtLook { name = "pg-paleblue", paint = Sun("#7c98ac", "#a0b8c4", "#c0d2d4", "#e0eae4", 0.3f, 0.4f, 0f, p => { p.bothSides = true; }) },
            new ArtLook { name = "pg-yellow", paint = Sun("#a8a02c", "#ccc040", "#e4d860", "#f4ec94", 0.3f, 0.4f, 0f, p => { p.bothSides = true; }) },
            new ArtLook { name = "pg-rustflower", paint = Sun("#98481c", "#bc6428", "#d8843c", "#eca864", 0.3f, 0.4f, 0f, p => { p.bothSides = true; }) },
            new ArtLook { name = "pg-flowerheart", paint = Sun("#8c6c14", "#b48c20", "#d4ac34", "#ecc858", 0.2f, 0.4f, 0f) },
            new ArtLook { name = "pg-heart", paint = Sun("#0e180c", "#182616", "#243620", "#364a2c", 0.9f, 0.55f, 0f) },
            new ArtLook { name = "pg-warmheart", paint = Sun("#241c0c", "#3c3012", "#584818", "#746024", 0.9f, 0.55f, 0f) },
            new ArtLook { name = "pg-tallheart", paint = Sun("#283010", "#424818", "#5c6022", "#787a34", 0.9f, 0.55f, 0f) },
            new ArtLook { name = "pg-bushdark", paint = Sun("#182410", "#28381a", "#3c4c24", "#546432", 0.5f, 0.5f, 0f, p => { p.bothSides = true; }) },
            new ArtLook { name = "pg-bush", paint = Sun("#34421a", "#4e5c26", "#687634", "#889250", 0.5f, 0.5f, 0f, p => { p.bothSides = true; }) },
            new ArtLook { name = "pg-bushrust", paint = Sun("#4c3818", "#6c5020", "#8c6a2c", "#a88844", 0.5f, 0.5f, 0f, p => { p.bothSides = true; }) },
            new ArtLook { name = "pg-bushlight", paint = Sun("#5c6c28", "#7c8c38", "#9ca650", "#b8c070", 0.5f, 0.5f, 0f, p => { p.bothSides = true; }) },
            new ArtLook { name = "pg-trunkred", paint = Sun("#3c1c10", "#64301a", "#8c4826", "#b06c40", 0.5f, 0.5f, 0.4f) },
            new ArtLook { name = "pg-twig", paint = Sun("#1c2012", "#30341c", "#484c2a", "#64683c", 0.4f, 0.5f, 0f) },
            new ArtLook { name = "pg-trunk", paint = Sun("#1c1a14", "#34301e", "#50482c", "#706440", 0.5f, 0.5f, 0.4f) },
            new ArtLook { name = "pg-trunkgreen", paint = Sun("#445838", "#607850", "#80986c", "#a4b890", 0.5f, 0.5f, 0.4f) },
            new ArtLook { name = "pg-weepdark", paint = Sun("#0e1c12", "#1a2c1c", "#283e28", "#3c5438", 0.4f, 0.5f, 0f, p => { p.sway = 0.10f; p.bothSides = true; }) },
            new ArtLook { name = "pg-weep", paint = Sun("#283c1c", "#3e5428", "#586c36", "#76884c", 0.4f, 0.5f, 0f, p => { p.sway = 0.10f; p.bothSides = true; }) },
            new ArtLook { name = "pg-weepgold", paint = Sun("#50501c", "#707028", "#908e38", "#b0ac54", 0.4f, 0.5f, 0f, p => { p.sway = 0.10f; p.bothSides = true; }) },
            new ArtLook { name = "pg-weepblue", paint = Sun("#12342c", "#204a3e", "#346454", "#548070", 0.4f, 0.5f, 0f, p => { p.sway = 0.10f; p.bothSides = true; }) },
            new ArtLook { name = "pg-dark", paint = Sun("#122010", "#20341a", "#324a26", "#4c6438", 0.5f, 0.5f, 0f, p => { p.bothSides = true; }) },
            new ArtLook { name = "pg-darker", paint = Sun("#0a1610", "#14241a", "#203626", "#344c36", 0.5f, 0.5f, 0f, p => { p.bothSides = true; }) },
            new ArtLook { name = "pg-darkochre", paint = Sun("#3a3814", "#54501c", "#706a28", "#908840", 0.5f, 0.5f, 0f, p => { p.bothSides = true; }) },
            new ArtLook { name = "pg-rust", paint = Sun("#54280e", "#7c4018", "#a05c24", "#c08040", 0.5f, 0.5f, 0f, p => { p.bothSides = true; }) },
            new ArtLook { name = "pg-rustdark", paint = Sun("#381a10", "#582a18", "#784022", "#985c34", 0.5f, 0.5f, 0f, p => { p.bothSides = true; }) },
            new ArtLook { name = "pg-ochre", paint = Sun("#5c4c10", "#806c1c", "#a48c2c", "#c4ac48", 0.5f, 0.5f, 0f, p => { p.bothSides = true; }) },
            new ArtLook { name = "pg-ochrepale", paint = Sun("#807824", "#a09834", "#bcb44c", "#d4cc70", 0.5f, 0.5f, 0f, p => { p.bothSides = true; }) },
            new ArtLook { name = "pg-orange", paint = Sun("#7c4410", "#a4621a", "#c88428", "#e0a448", 0.5f, 0.5f, 0f, p => { p.bothSides = true; }) },
            new ArtLook { name = "pg-tall", paint = Sun("#3c4c14", "#586a20", "#768830", "#98a44c", 0.5f, 0.5f, 0f, p => { p.bothSides = true; }) },
            new ArtLook { name = "pg-oleander", paint = Sun("#1c3c24", "#305838", "#4c7450", "#749470", 0.5f, 0.5f, 0f, p => { p.bothSides = true; }) },
            new ArtLook { name = "pg-pink", paint = Sun("#b07468", "#cc9484", "#e0b4a0", "#f0d0bc", 0.3f, 0.4f, 0f) },
            new ArtLook { name = "pg-blossom", paint = Sun("#b8b08c", "#d4ccaa", "#e8e2c8", "#f8f4e4", 0.3f, 0.4f, 0f) },
            new ArtLook { name = "pg-conifer", paint = Sun("#283c30", "#3c5444", "#58705c", "#7c9074", 0.5f, 0.5f, 0f, p => { p.bothSides = true; }) },
            new ArtLook { name = "pg-post", paint = Sun("#7c94a0", "#9cb0b4", "#bccac8", "#d8e0d8", 0.4f, 0.4f, 0.3f) },
            new ArtLook { name = "pg-tower", paint = Sun("#486c7c", "#608898", "#80a4ac", "#a4bcbc", 3f, 0.5f, 0.4f) },
            new ArtLook { name = "pg-bench", paint = Sun("#2c4428", "#446038", "#5e7c4a", "#80985e", 0.5f, 0.5f, 0.5f) },
            new ArtLook { name = "pg-iron", paint = Sun("#0c1418", "#182428", "#28383c", "#445454", 0.3f, 0.5f, 0f, p => { p.gleam = 0.5f; }) },
            new ArtLook { name = "pg-pupil", paint = Sun("#060505", "#0d0b0a", "#161311", "#28231f", 0.3f, 0.3f, 0f, p => { p.gleam = 0.35f; }) },
            new ArtLook { name = "pg-wood", paint = Sun("#342a18", "#544628", "#766440", "#988460", 0.5f, 0.5f, 0.4f) },
            new ArtLook { name = "pg-doverose", paint = Sun("#8c6c64", "#ac8c80", "#c8aa9c", "#e0c8b8", 0.3f, 0.4f, 0f) },
            new ArtLook { name = "pg-doverust", paint = Sun("#6c4824", "#906838", "#b48c54", "#d0b07c", 0.3f, 0.5f, 0f, p => { p.bothSides = true; }) },
            new ArtLook { name = "pg-dovedark", paint = Sun("#242830", "#383e48", "#545c64", "#788084", 0.3f, 0.5f, 0f, p => { p.bothSides = true; }) },
            new ArtLook { name = "pg-dovegray", paint = Sun("#687478", "#88949a", "#a4b0b0", "#c0c8c4", 0.3f, 0.4f, 0f) },
            new ArtLook { name = "pg-dovefoot", paint = Sun("#8c4034", "#ac5c4a", "#c47c68", "#d89c88", 0.2f, 0.4f, 0f) },
            new ArtLook { name = "pg-hog", paint = Sun("#2c2214", "#48381e", "#66522e", "#8a7448", 0.3f, 0.5f, 0f) },
            new ArtLook { name = "pg-hogpale", paint = Sun("#847050", "#a8946c", "#c8b48c", "#e0d0ac", 0.3f, 0.4f, 0f) },
            new ArtLook { name = "pg-hogface", paint = Sun("#7c6444", "#a08860", "#c0a87e", "#d8c4a0", 0.3f, 0.4f, 0f) },
            // ---- the walled field at sunrise ----
            new ArtLook { name = "picture-rising-sun", unlit = true, color = C(0.96f, 0.96f, 0.96f), texture = "rising-sun" },
            new ArtLook { name = "rs-sky", shader = HouseSkyShader },
            new ArtLook { name = "rs-heaven", shader = HouseStrokesShader },
            new ArtLook { name = "rs-shade", shader = ShadeShader },
            new ArtLook { name = "rs-plaster", paint = Sun("#94907c", "#b8b49c", "#d4d0b8", "#ece8d4", 1.6f, 0.42f, 0.7f) },
            new ArtLook { name = "rs-frame", paint = Sun("#6c7868", "#94a08c", "#b8c4ac", "#d4dcc4", 0.6f, 0.5f, 0.4f) },
            new ArtLook { name = "rs-shutter", paint = Sun("#3c5c58", "#5a807a", "#80a49a", "#a8c4b4", 0.6f, 0.5f, 0.5f) },
            new ArtLook { name = "rs-pane", paint = Sun("#1c2c44", "#34506c", "#5c7c90", "#94b0b0", 0.8f, 0.6f, 0.4f, p => { p.gleam = 0.7f; }) },
            new ArtLook { name = "rs-stone", paint = Sun("#6c6c74", "#92909a", "#b2b0b4", "#d0ccc4", 0.8f, 0.5f, 0.5f) },
            new ArtLook { name = "rs-flag", paint = Sun("#7c7868", "#a49c88", "#c0b8a0", "#d8d0b8", 0.8f, 0.5f, 0.5f) },
            new ArtLook { name = "rs-tile", paint = Sun("#7c4c30", "#a86c44", "#c48c5c", "#d8ac7c", 0.7f, 0.6f, 0.4f) },
            new ArtLook { name = "rs-iron", paint = Sun("#141c30", "#243048", "#3c4c64", "#6c7c8c", 0.4f, 0.5f, 0f, p => { p.gleam = 0.5f; }) },
            new ArtLook { name = "rs-wood", paint = Sun("#3c3024", "#66523a", "#8c7450", "#b09870", 0.6f, 0.5f, 0.4f) },
            new ArtLook { name = "rs-line", paint = Sun("#22345c", "#2c4470", "#3c5684", "#5a7298", 0.5f, 0.4f, 0f) },
            new ArtLook { name = "rs-soil", paint = Sun("#3c5420", "#5c7430", "#80923c", "#a4ac54", 1.2f, 0.55f, 0f) },
            new ArtLook { name = "rs-orchard", paint = Sun("#5c6c54", "#7c8c6c", "#9ca88c", "#bcc4a8", 1.4f, 0.55f, 0f) },
            new ArtLook { name = "rs-rows", paint = Sun("#2c5c30", "#4a7a3c", "#6a964c", "#94b066", 1.4f, 0.55f, 0f) },
            new ArtLook { name = "rs-fieldgold", paint = Sun("#a89030", "#c8ac40", "#dcc45c", "#ecdc84", 0.6f, 0.5f, 0f) },
            new ArtLook { name = "rs-fieldgreen", paint = Sun("#3c702c", "#589038", "#7cac44", "#a4c460", 0.6f, 0.5f, 0f) },
            new ArtLook { name = "rs-fieldpale", paint = Sun("#90ac4c", "#b0c468", "#ccd888", "#e4e8b0", 0.6f, 0.5f, 0f) },
            new ArtLook { name = "rs-fielddeep", paint = Sun("#204c28", "#306834", "#48803c", "#6c9c4c", 0.6f, 0.5f, 0f) },
            new ArtLook { name = "rs-earth", paint = Sun("#8c4c34", "#ac6a4a", "#c08860", "#cca47c", 0.7f, 0.5f, 0f) },
            new ArtLook { name = "rs-earthpale", paint = Sun("#a48460", "#bc9c74", "#ccb48c", "#dcccac", 0.7f, 0.5f, 0f) },
            new ArtLook { name = "rs-lilac", paint = Sun("#6c7890", "#8692a6", "#a0abb8", "#bcc4c8", 0.7f, 0.5f, 0f) },
            new ArtLook { name = "rs-violet", paint = Sun("#52608a", "#6a789e", "#8790b0", "#a4acc0", 0.7f, 0.5f, 0f) },
            new ArtLook { name = "rs-gray", paint = Sun("#6c7c80", "#8a9a9c", "#a6b4b0", "#c4ccc0", 0.7f, 0.5f, 0f) },
            new ArtLook { name = "rs-wall", paint = Sun("#4e5e6c", "#66788a", "#82949e", "#a0aeac", 1.2f, 0.55f, 0.4f) },
            new ArtLook { name = "rs-walltop", paint = Sun("#a4a890", "#c0c0a4", "#d8d4b4", "#ece8cc", 0.8f, 0.5f, 0.3f) },
            new ArtLook { name = "rs-lit", paint = Sun("#b8b48c", "#d4cca0", "#e8e0b8", "#f8f4d8", 0.7f, 0.4f, 0f) },
            new ArtLook { name = "rs-stem", paint = Sun("#3c6430", "#58843c", "#7ca44c", "#a0c068", 0.4f, 0.5f, 0f, p => { p.sway = 0.10f; }) },
            new ArtLook { name = "rs-blade", paint = Sun("#2c5c38", "#447c48", "#689c5c", "#90b87c", 0.6f, 0.5f, 0f, p => { p.sway = 0.12f; p.bothSides = true; }) },
            new ArtLook { name = "rs-tuft", paint = Sun("#163c30", "#24543c", "#38704a", "#5c9060", 0.6f, 0.5f, 0f, p => { p.sway = 0.12f; p.bothSides = true; }) },
            new ArtLook { name = "rs-white", paint = Sun("#b4bcac", "#d4d8c4", "#ecece0", "#fcfcf4", 0.4f, 0.4f, 0f, p => { p.sway = 0.10f; p.bothSides = true; }) },
            new ArtLook { name = "rs-iris", paint = Sun("#7c78b4", "#9c98cc", "#bcb8dc", "#dcd8ec", 0.4f, 0.5f, 0f, p => { p.sway = 0.10f; p.bothSides = true; }) },
            new ArtLook { name = "rs-irisdeep", paint = Sun("#54509c", "#7068b4", "#908acc", "#b4b0dc", 0.4f, 0.5f, 0f, p => { p.sway = 0.10f; p.bothSides = true; }) },
            new ArtLook { name = "rs-poppy", paint = Sun("#a4300c", "#cc4818", "#e06428", "#f08848", 0.4f, 0.5f, 0f, p => { p.sway = 0.10f; p.bothSides = true; }) },
            new ArtLook { name = "rs-poppypale", paint = Sun("#b84014", "#d85c24", "#ec7c3c", "#f49c60", 0.4f, 0.5f, 0f, p => { p.sway = 0.10f; p.bothSides = true; }) },
            new ArtLook { name = "rs-trunk", paint = Sun("#3c4458", "#58607c", "#7c8494", "#a4a8ac", 0.6f, 0.55f, 0.5f) },
            new ArtLook { name = "rs-olivedeep", paint = Sun("#3e6054", "#54786c", "#6e9084", "#88a89a", 0.9f, 0.55f, 0f) },
            new ArtLook { name = "rs-olive", paint = Sun("#5c8c7c", "#7ca898", "#9cbeac", "#b8d4c0", 0.5f, 0.5f, 0f, p => { p.bothSides = true; }) },
            new ArtLook { name = "rs-olivepale", paint = Sun("#84a894", "#a4c0ac", "#c0d4bc", "#dae6cc", 0.5f, 0.5f, 0f, p => { p.bothSides = true; }) },
            new ArtLook { name = "rs-oliveblue", paint = Sun("#2c5058", "#446c74", "#64888c", "#84a4a4", 0.5f, 0.5f, 0f, p => { p.bothSides = true; }) },
            new ArtLook { name = "rs-roof", paint = Sun("#686c94", "#888cac", "#a8a8bc", "#c4c0c8", 0.8f, 0.5f, 0.4f) },
            new ArtLook { name = "rs-hill", paint = Sun("#5c7098", "#768aa8", "#90a2b4", "#aab8be", 9f, 0.55f, 0f) },
            new ArtLook { name = "rs-hillnear", paint = Sun("#54688c", "#6c809c", "#8698a8", "#a2b0b0", 9f, 0.55f, 0f) },
            new ArtLook { name = "rs-hilldeep", paint = Sun("#2c4478", "#3c5688", "#54709c", "#7088ac", 6f, 0.5f, 0f) },
            new ArtLook { name = "rs-hillgreen", paint = Sun("#6c9084", "#8cac98", "#a8c0a8", "#c4d0b8", 9f, 0.55f, 0f) },
            new ArtLook { name = "rs-swift", paint = Sun("#1c2440", "#2c3858", "#445070", "#606c84", 0.4f, 0.5f, 0f, p => { p.bothSides = true; }) },
            new ArtLook { name = "rs-hare", paint = Sun("#5c4428", "#80623c", "#a48454", "#c4a878", 0.4f, 0.5f, 0f) },
            new ArtLook { name = "rs-harepale", paint = Sun("#a89474", "#c8b694", "#e0d4b4", "#f0e8d0", 0.4f, 0.45f, 0f) },
            new ArtLook { name = "rs-hareeye", paint = Sun("#3c1e08", "#62380f", "#8c5a1c", "#ac7a34", 0.2f, 0.4f, 0f, p => { p.gleam = 0.35f; }) },
            new ArtLook { name = "rs-harenose", paint = Sun("#4c2c28", "#6e443e", "#8e6058", "#ac8278", 0.2f, 0.3f, 0f, p => { p.gleam = 0.2f; }) },
            new ArtLook { name = "rs-pupil", paint = Sun("#060505", "#0d0b0a", "#161311", "#28231f", 0.3f, 0.3f, 0f, p => { p.gleam = 0.35f; }) },
            new ArtLook { name = "rs-snail", paint = Sun("#8c6c3c", "#b0905c", "#d0b484", "#e8d4ac", 0.2f, 0.5f, 0f, p => { p.gleam = 0.5f; }) },
            new ArtLook { name = "rs-snailsoft", paint = Sun("#746c58", "#94886c", "#b4a888", "#ccc4a4", 0.2f, 0.5f, 0f, p => { p.gleam = 0.4f; }) },
            new ArtLook { name = "rs-bee", paint = Sun("#7c4c10", "#b0781c", "#d09c30", "#e4bc58", 0.2f, 0.4f, 0f) },
            new ArtLook { name = "rs-sun", unlit = true, color = C(0.97f, 0.97f, 0.76f) },
            new ArtLook { name = "rs-sunring", paint = Sun("#b0a030", "#c4b444", "#d6c85c", "#e6dc80", 6f, 0.5f, 0f, p => { p.glow = C(0.95f, 0.95f, 0.95f, 1f); p.bothSides = true; }) },
            new ArtLook { name = "rs-sunpale", paint = Sun("#e4d868", "#eee488", "#f6f0a8", "#fcf8cc", 6f, 0.5f, 0f, p => { p.glow = C(0.95f, 0.95f, 0.95f, 1f); p.bothSides = true; }) },
            new ArtLook { name = "picture-night-road", unlit = true, color = C(0.96f, 0.96f, 0.96f), texture = "night-road" },
            new ArtLook { name = "nr-sky", shader = RhoneSkyShader },
            new ArtLook { name = "nr-heaven", shader = HouseStrokesShader },
            new ArtLook { name = "nr-shade", shader = ShadeShader },
            new ArtLook { name = "nr-grass", paint = With(Paint("#1b290c", "#3c4b22", "#546034", "#7d8754"), p => { p.sheet = 1.4f; p.spread = 0.55f; p.lineWidth = 0.0f; p.dark = 0.22f; }) },
            new ArtLook { name = "nr-road", paint = With(Paint("#4e4e3f", "#6d7062", "#868b7b", "#b6b19d"), p => { p.sheet = 1.6f; p.spread = 0.55f; p.lineWidth = 0.0f; p.dark = 0.26f; }) },
            new ArtLook { name = "nr-verge", paint = With(Paint("#192d0f", "#354f25", "#4d6338", "#7c8a62"), p => { p.sheet = 1.0f; p.spread = 0.55f; p.lineWidth = 0.0f; p.dark = 0.22f; }) },
            new ArtLook { name = "nr-earth", paint = With(Paint("#3a2a10", "#5e4820", "#7c6230", "#a08848"), p => { p.sheet = 1.4f; p.spread = 0.55f; p.lineWidth = 0.0f; p.dark = 0.24f; }) },
            new ArtLook { name = "nr-line", paint = With(Paint("#141c10", "#222c1a", "#343e28", "#4c5438"), p => { p.sheet = 0.5f; p.spread = 0.55f; p.lineWidth = 0.0f; p.dark = 0.22f; }) },
            new ArtLook { name = "nr-roadpale", paint = With(Paint("#7b7f71", "#959889", "#aeae9e", "#ccc8b4"), p => { p.sheet = 0.7f; p.spread = 0.55f; p.lineWidth = 0.0f; p.dark = 0.28f; }) },
            new ArtLook { name = "nr-roadlilac", paint = With(Paint("#5c566a", "#7a7488", "#9890a2", "#b8b0b8"), p => { p.sheet = 0.7f; p.spread = 0.55f; p.lineWidth = 0.0f; p.dark = 0.28f; }) },
            new ArtLook { name = "nr-roadblue", paint = With(Paint("#44566c", "#5e748a", "#7e94a4", "#a4b4ba"), p => { p.sheet = 0.7f; p.spread = 0.55f; p.lineWidth = 0.0f; p.dark = 0.28f; }) },
            new ArtLook { name = "nr-roadgreen", paint = With(Paint("#4c5c3c", "#687a52", "#8a9a6c", "#b0ba8c"), p => { p.sheet = 0.7f; p.spread = 0.55f; p.lineWidth = 0.0f; p.dark = 0.28f; }) },
            new ArtLook { name = "nr-roadgold", paint = With(Paint("#6a5839", "#8c7c4c", "#b09f6c", "#cfc08c"), p => { p.sheet = 0.7f; p.spread = 0.55f; p.lineWidth = 0.0f; p.dark = 0.28f; }) },
            new ArtLook { name = "nr-vergedab", paint = With(Paint("#24401a", "#3e5c2a", "#5a7838", "#86985a"), p => { p.sheet = 0.6f; p.spread = 0.55f; p.lineWidth = 0.0f; p.dark = 0.22f; }) },
            new ArtLook { name = "nr-vergepale", paint = With(Paint("#546034", "#728048", "#94a062", "#bcc088"), p => { p.sheet = 0.6f; p.spread = 0.55f; p.lineWidth = 0.0f; p.dark = 0.26f; }) },
            new ArtLook { name = "nr-blade", paint = With(Paint("#24401a", "#40602c", "#64823c", "#94a860"), p => { p.sheet = 0.6f; p.spread = 0.55f; p.lineWidth = 0.0f; p.dark = 0.22f; p.sway = 0.12f; p.bothSides = true; }) },
            new ArtLook { name = "nr-bladeblue", paint = With(Paint("#1c3c40", "#30585c", "#4e7c7c", "#7ca09c"), p => { p.sheet = 0.6f; p.spread = 0.55f; p.lineWidth = 0.0f; p.dark = 0.22f; p.sway = 0.12f; p.bothSides = true; }) },
            new ArtLook { name = "nr-cane", paint = With(Paint("#80500e", "#b07214", "#d09024", "#eab444"), p => { p.sheet = 0.8f; p.spread = 0.55f; p.lineWidth = 0.0f; p.dark = 0.28f; p.sway = 0.12f; p.bothSides = true; }) },
            new ArtLook { name = "nr-canepale", paint = With(Paint("#98701c", "#c69028", "#deac40", "#f2ce70"), p => { p.sheet = 0.8f; p.spread = 0.55f; p.lineWidth = 0.0f; p.dark = 0.3f; p.sway = 0.12f; p.bothSides = true; }) },
            new ArtLook { name = "nr-caneorange", paint = With(Paint("#784010", "#aa6418", "#d08624", "#eaaa48"), p => { p.sheet = 0.8f; p.spread = 0.55f; p.lineWidth = 0.0f; p.dark = 0.28f; p.sway = 0.12f; p.bothSides = true; }) },
            new ArtLook { name = "nr-canegreen", paint = With(Paint("#3c4418", "#5c6626", "#828a38", "#aeb45c"), p => { p.sheet = 0.8f; p.spread = 0.55f; p.lineWidth = 0.0f; p.dark = 0.26f; p.sway = 0.12f; p.bothSides = true; }) },
            new ArtLook { name = "nr-caneblue", paint = With(Paint("#30505c", "#4c7078", "#70949a", "#a0b8b4"), p => { p.sheet = 0.8f; p.spread = 0.55f; p.lineWidth = 0.0f; p.dark = 0.26f; p.sway = 0.12f; p.bothSides = true; }) },
            new ArtLook { name = "nr-cypress", paint = With(Paint("#070b0e", "#121b18", "#212e22", "#404e32"), p => { p.sheet = 0.7f; p.spread = 0.55f; p.lineWidth = 0.0f; p.dark = 0.22f; p.sway = 0.06f; p.bothSides = true; }) },
            new ArtLook { name = "nr-cypressblue", paint = With(Paint("#0a1222", "#152338", "#24384c", "#3e566a"), p => { p.sheet = 0.7f; p.spread = 0.55f; p.lineWidth = 0.0f; p.dark = 0.22f; p.sway = 0.06f; p.bothSides = true; }) },
            new ArtLook { name = "nr-cypressochre", paint = With(Paint("#3a2a10", "#5e4a1e", "#887038", "#b49c58"), p => { p.sheet = 0.6f; p.spread = 0.55f; p.lineWidth = 0.0f; p.dark = 0.22f; p.sway = 0.06f; p.bothSides = true; }) },
            new ArtLook { name = "nr-cypressgreen", paint = With(Paint("#22341a", "#40562a", "#66803e", "#9cae6c"), p => { p.sheet = 0.6f; p.spread = 0.55f; p.lineWidth = 0.0f; p.dark = 0.22f; p.sway = 0.06f; p.bothSides = true; }) },
            new ArtLook { name = "nr-trunk", paint = With(Paint("#20100e", "#40241c", "#684630", "#90704c"), p => { p.sheet = 0.9f; p.spread = 0.55f; p.lineWidth = 0.5f; p.dark = 0.22f; }) },
            new ArtLook { name = "nr-wall", paint = With(Paint("#303229", "#494e41", "#797660", "#a8a284"), p => { p.sheet = 1.5f; p.spread = 0.55f; p.lineWidth = 0.6f; p.dark = 0.22f; }) },
            new ArtLook { name = "nr-frame", paint = With(Paint("#2a2c22", "#44483a", "#666a54", "#8c8c70"), p => { p.sheet = 0.8f; p.spread = 0.55f; p.lineWidth = 0.0f; p.dark = 0.22f; }) },
            new ArtLook { name = "nr-shutter", paint = With(Paint("#16301c", "#28482a", "#40643a", "#648654"), p => { p.sheet = 0.7f; p.spread = 0.55f; p.lineWidth = 0.5f; p.dark = 0.22f; }) },
            new ArtLook { name = "nr-door", paint = With(Paint("#2c1c10", "#4c341c", "#704e2a", "#98744a"), p => { p.sheet = 0.8f; p.spread = 0.55f; p.lineWidth = 0.5f; p.dark = 0.22f; }) },
            new ArtLook { name = "nr-pane", paint = With(Paint("#141c28", "#222e3c", "#384854", "#586c74"), p => { p.sheet = 0.8f; p.spread = 0.55f; p.lineWidth = 0.4f; p.dark = 0.14f; p.gleam = 0.5f; }) },
            new ArtLook { name = "nr-stone", paint = With(Paint("#3c4048", "#5a6064", "#808680", "#aaac9c"), p => { p.sheet = 0.6f; p.spread = 0.55f; p.lineWidth = 0.4f; p.dark = 0.26f; }) },
            new ArtLook { name = "nr-thatch", paint = With(Paint("#2c3c20", "#506434", "#728a4c", "#a0b070"), p => { p.sheet = 0.7f; p.spread = 0.55f; p.lineWidth = 0.0f; p.dark = 0.22f; }) },
            new ArtLook { name = "nr-thatchpale", paint = With(Paint("#566a34", "#7c924c", "#a0b46c", "#c8d498"), p => { p.sheet = 0.6f; p.spread = 0.55f; p.lineWidth = 0.0f; p.dark = 0.26f; }) },
            new ArtLook { name = "nr-thatchdark", paint = With(Paint("#161a10", "#28301c", "#3e4a2c", "#5c6840"), p => { p.sheet = 0.7f; p.spread = 0.55f; p.lineWidth = 0.0f; p.dark = 0.22f; }) },
            new ArtLook { name = "nr-iron", paint = With(Paint("#0c1014", "#181e24", "#282e34", "#444a4c"), p => { p.sheet = 0.5f; p.spread = 0.55f; p.lineWidth = 0.0f; p.dark = 0.16f; p.gleam = 0.5f; }) },
            new ArtLook { name = "nr-chimney", paint = With(Paint("#3c2418", "#603c28", "#885c40", "#b0845c"), p => { p.sheet = 0.7f; p.spread = 0.55f; p.lineWidth = 0.5f; p.dark = 0.22f; }) },
            new ArtLook { name = "nr-wood", paint = With(Paint("#2a2118", "#534930", "#776944", "#a2946a"), p => { p.sheet = 0.6f; p.spread = 0.55f; p.lineWidth = 0.4f; p.dark = 0.26f; }) },
            new ArtLook { name = "nr-hill", paint = With(Paint("#0e1c44", "#1c3060", "#304c7c", "#506c94"), p => { p.sheet = 9.0f; p.spread = 0.55f; p.lineWidth = 0.0f; p.dark = 0.3f; }) },
            new ArtLook { name = "nr-hillnear", paint = With(Paint("#102440", "#20405c", "#385c74", "#5c7c88"), p => { p.sheet = 7.0f; p.spread = 0.55f; p.lineWidth = 0.0f; p.dark = 0.3f; }) },
            new ArtLook { name = "nr-plain", paint = With(Paint("#4c5430", "#6c7440", "#909458", "#b4b078"), p => { p.sheet = 5.0f; p.spread = 0.55f; p.lineWidth = 0.0f; p.dark = 0.3f; }) },
            new ArtLook { name = "nr-window", paint = With(Paint("#a85c10", "#dc8c1c", "#f8b834", "#fee494"), p => { p.sheet = 0.7f; p.spread = 0.8f; p.lineWidth = 0f; p.glow = C(1.15f, 0.98f, 0.70f, 1f); p.flicker = 0.05f; p.bothSides = true; }) },
            new ArtLook { name = "nr-star", paint = With(Paint("#c8b460", "#e8d888", "#fbf4c4", "#ffffff"), p => { p.sheet = 0.5f; p.spread = 0.6f; p.lineWidth = 0f; p.glow = C(1.1f, 1.06f, 0.94f, 1f); p.flicker = 0.07f; p.bothSides = true; }) },
            new ArtLook { name = "nr-crescent", paint = With(Paint("#a85820", "#d88430", "#f0ac4c", "#fcd890"), p => { p.sheet = 0.5f; p.spread = 0.6f; p.lineWidth = 0f; p.glow = C(1.05f, 1.0f, 0.9f, 1f); p.flicker = 0.04f; p.bothSides = true; }) },
            new ArtLook { name = "nr-crescentpale", paint = With(Paint("#a0846f", "#c3b077", "#e4d49c", "#f8f0cc"), p => { p.sheet = 0.5f; p.spread = 0.6f; p.lineWidth = 0f; p.glow = C(1f, 1f, 1f, 1f); p.flicker = 0.04f; p.bothSides = true; }) },
            new ArtLook { name = "nr-earthlight", paint = With(Paint("#30486c", "#44587c", "#5c6e8c", "#7c8c9c"), p => { p.sheet = 0.6f; p.spread = 0.6f; p.lineWidth = 0f; p.glow = C(0.9f, 0.9f, 0.9f, 1f); p.flicker = 0.0f; p.bothSides = true; }) },
            new ArtLook { name = "nr-firefly", paint = With(Paint("#b0c040", "#d8e060", "#f4f8a0", "#ffffe0"), p => { p.sheet = 0.2f; p.spread = 0.6f; p.lineWidth = 0f; p.glow = C(1.5f, 1.45f, 0.9f, 1f); p.flicker = 0.1f; p.bothSides = true; }) },
            new ArtLook { name = "nr-cart", paint = With(Paint("#6a4c14", "#a07c24", "#d0aa3c", "#f0d470"), p => { p.sheet = 0.7f; p.spread = 0.55f; p.lineWidth = 0.6f; p.dark = 0.3f; }) },
            new ArtLook { name = "nr-cartdeep", paint = With(Paint("#2a2118", "#534930", "#776944", "#afa587"), p => { p.sheet = 0.6f; p.spread = 0.55f; p.lineWidth = 0.5f; p.dark = 0.26f; }) },
            new ArtLook { name = "nr-hood", paint = With(Paint("#433820", "#72633a", "#9c8a45", "#c0ac50"), p => { p.sheet = 0.8f; p.spread = 0.55f; p.lineWidth = 0.5f; p.dark = 0.28f; p.bothSides = true; }) },
            new ArtLook { name = "nr-hoodin", paint = With(Paint("#201a10", "#382e1a", "#544628", "#74643c"), p => { p.sheet = 0.8f; p.spread = 0.55f; p.lineWidth = 0.0f; p.dark = 0.2f; p.bothSides = true; }) },
            new ArtLook { name = "nr-owl", paint = With(Paint("#3c2c1c", "#64503a", "#927c5c", "#c0ac88"), p => { p.sheet = 0.2f; p.spread = 0.55f; p.lineWidth = 0.0f; p.dark = 0.3f; }) },
            new ArtLook { name = "nr-owlpale", paint = With(Paint("#8c7c60", "#b4a484", "#d8ccac", "#f4ecd4"), p => { p.sheet = 0.2f; p.spread = 0.55f; p.lineWidth = 0.0f; p.dark = 0.34f; }) },
            new ArtLook { name = "nr-owleye", paint = With(Paint("#3c2a06", "#64480a", "#8e6a14", "#b48e2c"), p => { p.sheet = 0.1f; p.spread = 0.55f; p.lineWidth = 0.0f; p.dark = 0.6f; p.gleam = 0.9f; }) },
            new ArtLook { name = "nr-pupil", paint = With(Paint("#060505", "#0d0b0a", "#161311", "#28231f"), p => { p.sheet = 0.3f; p.spread = 0.3f; p.lineWidth = 0f; p.gleam = 0.4f; }) },
            new ArtLook { name = "nr-owlbeak", paint = With(Paint("#4a4634", "#746e50", "#a09a72", "#c8c49c"), p => { p.sheet = 0.1f; p.spread = 0.55f; p.lineWidth = 0.0f; p.dark = 0.3f; }) },
            new ArtLook { name = "nr-skin", paint = With(Paint("#5c4430", "#946c48", "#c89c70", "#ecd0a4"), p => { p.sheet = 0.4f; p.spread = 0.16f; p.lineWidth = 0.3f; p.dark = 0.38f; }) },
            new ArtLook { name = "nr-hair", paint = With(Paint("#2a2826", "#4a4642", "#77726a", "#a8a298"), p => { p.sheet = 0.3f; p.spread = 0.55f; p.lineWidth = 0.0f; p.dark = 0.22f; }) },
            new ArtLook { name = "nr-red", paint = With(Paint("#54201c", "#843428", "#b05440", "#cc8060"), p => { p.sheet = 0.3f; p.spread = 0.55f; p.lineWidth = 0.0f; p.dark = 0.3f; }) },
            new ArtLook { name = "nr-coat", paint = With(Paint("#141a2a", "#242e44", "#3e4c64", "#708294"), p => { p.sheet = 0.8f; p.spread = 0.55f; p.lineWidth = 0.6f; p.dark = 0.28f; }) },
            new ArtLook { name = "nr-jacket", paint = With(Paint("#22262c", "#3a4048", "#5a6268", "#8c9294"), p => { p.sheet = 0.8f; p.spread = 0.55f; p.lineWidth = 0.6f; p.dark = 0.28f; }) },
            new ArtLook { name = "nr-straw", paint = With(Paint("#806420", "#b09030", "#d8bc4c", "#f4e488"), p => { p.sheet = 0.4f; p.spread = 0.55f; p.lineWidth = 0.3f; p.dark = 0.38f; p.bothSides = true; }) },
            new ArtLook { name = "nr-linen", paint = With(Paint("#5c6878", "#8c989c", "#b8bcac", "#dcd8c0"), p => { p.sheet = 0.7f; p.spread = 0.55f; p.lineWidth = 0.4f; p.dark = 0.34f; }) },
            new ArtLook { name = "nr-shawl", paint = With(Paint("#30381a", "#525a28", "#7c8038", "#a8a858"), p => { p.sheet = 0.6f; p.spread = 0.55f; p.lineWidth = 0.5f; p.dark = 0.32f; }) },
            new ArtLook { name = "nr-dress", paint = With(Paint("#1c1420", "#342030", "#502c38", "#744848"), p => { p.sheet = 0.8f; p.spread = 0.55f; p.lineWidth = 0.6f; p.dark = 0.24f; }) },
            new ArtLook { name = "nr-horse", paint = With(Paint("#686864", "#92928a", "#bab8ac", "#e0dcce"), p => { p.sheet = 0.5f; p.spread = 0.55f; p.lineWidth = 0.0f; p.dark = 0.28f; p.bothSides = true; }) },
            new ArtLook { name = "nr-muzzle", paint = With(Paint("#4a4644", "#6e6864", "#948c86", "#bcb4aa"), p => { p.sheet = 0.3f; p.spread = 0.55f; p.lineWidth = 0.0f; p.dark = 0.3f; p.bothSides = true; }) },
            new ArtLook { name = "nr-rush", paint = With(Paint("#50401c", "#7c6428", "#a88c3c", "#d0b860"), p => { p.sheet = 0.3f; p.spread = 0.55f; p.lineWidth = 0.3f; p.dark = 0.28f; }) },
            new ArtLook { name = "nr-wine", paint = With(Paint("#2c0c14", "#54182a", "#842c40", "#b05464"), p => { p.sheet = 0.2f; p.spread = 0.55f; p.lineWidth = 0.0f; p.dark = 0.3f; p.gleam = 0.8f; }) },
            new ArtLook { name = "nr-absinthe", paint = With(Paint("#4c6c34", "#78984c", "#a8c070", "#d4e4a4"), p => { p.sheet = 0.2f; p.spread = 0.55f; p.lineWidth = 0.0f; p.dark = 0.4f; p.gleam = 0.8f; }) },
            new ArtLook { name = "nr-marble", paint = With(Paint("#5c6468", "#8c9494", "#b8bcb0", "#e0decc"), p => { p.sheet = 0.6f; p.spread = 0.55f; p.lineWidth = 0.3f; p.dark = 0.34f; }) },
            new ArtLook { name = "nr-lamplit", paint = With(Paint("#a86410", "#d89020", "#f4b838", "#fce090"), p => { p.sheet = 0.5f; p.spread = 0.8f; p.lineWidth = 0f; p.glow = C(1.1f, 0.95f, 0.7f, 1f); p.flicker = 0.05f; p.bothSides = true; }) },
            // The first landscape: an August day under dust and haze, in the greens and browns of his early panels.
            new ArtLook { name = "picture-first-landscape", unlit = true, color = C(0.96f, 0.96f, 0.96f), texture = "first-landscape" },
            new ArtLook { name = "fl-writing", unlit = true, color = C(1f, 1f, 1f), texture = "first-landscape-writing" },
            new ArtLook { name = "fl-water", shader = LeonardoWaterShader },
            new ArtLook { name = "fl-turf", paint = Soft("#22260f #4a4c20 #7e7a38 #b8aa62", 2.2f, 0.16f, p => { p.other = Hex("#9a7a52", 1f); p.size = 2f; }) },
            new ArtLook { name = "fl-plain", paint = Soft("#2a3416 #55622c #8a8c48 #c0b474", 60f, 0.10f, p => { p.other = Hex("#b89a58", 1f); p.size = 40f; }) },
            new ArtLook { name = "fl-rock", paint = Soft("#2a2218 #62543e #9c8a68 #d6c49a", 1.4f, 0.16f, p => { p.other = Hex("#4c5230", 1f); }) },
            new ArtLook { name = "fl-shell", paint = Soft("#5a4632 #9c866a #d2c0a0 #f4e8d0", 0.1f, 0.05f, p => { p.bothSides = true; }) },
            new ArtLook { name = "fl-bark", paint = Soft("#1c140c #3e2e1e #6e563a #a48a62", 0.5f, 0.22f) },
            new ArtLook { name = "fl-crown", paint = Soft("#162008 #33441c #5e7034 #969c58", 1.2f, 0.26f, p => { p.size = 2f; }) },
            new ArtLook { name = "fl-leaf", paint = Soft("#1c2a0c #42561f #7a8a40 #bcb86a", 0.2f, 0.10f, p => { p.bothSides = true; p.sway = 0.05f; }) },
            new ArtLook { name = "fl-grass", paint = Soft("#26300e #566426 #8e9040 #c6bc6c", 0.2f, 0.10f, p => { p.bothSides = true; p.sway = 0.06f; }) },
            new ArtLook { name = "fl-straw", paint = Soft("#4a3a1a #8c7238 #c4a65c #ecd898", 0.2f, 0.10f, p => { p.bothSides = true; p.sway = 0.06f; }) },
            new ArtLook { name = "fl-wall", paint = Soft("#4a3e30 #8a7860 #c0ae8c #ecdcb8", 3f, 0.10f, p => { p.size = 6f; }) },
            new ArtLook { name = "fl-tile", paint = Soft("#3c1a10 #74381f #a85e3a #d29468", 2f, 0.14f, p => { p.size = 6f; }) },
            new ArtLook { name = "fl-dark", paint = Soft("#0c0a08 #14100c #1e1812 #2a221a", 1f, 0.02f) },
            new ArtLook { name = "fl-horse", paint = Soft("#2e2014 #6e4c30 #a87c52 #d8b484", 0.4f, 0.10f, p => { p.bothSides = true; }) },
            new ArtLook { name = "fl-hair", paint = Soft("#26130a #6b3a1a #ab6a30 #e6b068", 0.1f, 0.24f, p => { p.bothSides = true; }) },
            new ArtLook { name = "fl-door", paint = Soft("#1e120a #472a16 #7c4c2a #b27e4c", 0.4f, 0.10f, p => { p.bothSides = true; }) },
            new ArtLook { name = "fl-iron", paint = Soft("#14120e #34302a #5c564c #948c7c", 0.4f, 0.10f, p => { p.gleam = 0.3f; }) },
            new ArtLook { name = "fl-muzzle", paint = Soft("#2a1c18 #5a4038 #8c6c5e #bc9c8a", 0.3f, 0.06f) },
            new ArtLook { name = "fl-window", paint = Soft("#080604 #120c08 #201610 #3a2a1e", 0.3f, 0.02f, p => { p.gleam = 0.9f; }) },
            new ArtLook { name = "fl-lamplit", paint = Soft("#6e6252 #a89a84 #dccfb8 #fffaf0", 0.3f, 0.02f) },
            new ArtLook { name = "fl-linen", paint = Soft("#6e6452 #aca08a #ddd2bc #fbf4e4", 0.4f, 0.05f, p => { p.bothSides = true; }) },
            new ArtLook { name = "fl-skin", paint = Soft("#7a5038 #bc8c68 #e8c09c #fde8ce", 0.4f, 0.012f, p => { p.other = Hex("#b0503e", 1f); p.gleam = 0.10f; p.dark = 0.24f; }) },
            new ArtLook { name = "fl-eyewhite", paint = Soft("#6c6256 #b4a89a #e4dccf #fffaf2", 0.3f, 0.01f, p => { p.gleam = 0.7f; }) },
            new ArtLook { name = "fl-iris", paint = Soft("#141c1c #2c4042 #4e686a #86a09c", 0.1f, 0.10f, p => { p.gleam = 0.7f; }) },
            new ArtLook { name = "fl-ink", paint = Soft("#0a0806 #14100c #221a14 #3a2e24", 0.3f, 0.02f, p => { p.gleam = 0.4f; }) },
            new ArtLook { name = "fl-doublet", paint = Soft("#101c22 #22424a #447078 #8cb0b0", 0.5f, 0.05f, p => { p.bothSides = true; }) },
            new ArtLook { name = "fl-hose", paint = Soft("#2a100c #5e241a #96402c #cc7a56", 0.5f, 0.05f, p => { p.bothSides = true; }) },
            new ArtLook { name = "fl-kite", paint = Soft("#24120a #5c2e16 #a05a2c #d89a5c", 0.3f, 0.20f, p => { p.other = Hex("#1c1410", 1f); p.bothSides = true; }) },
            new ArtLook { name = "fl-pale", paint = Soft("#54483a #94846e #ccbca2 #f2e8d4", 0.3f, 0.14f, p => { p.other = Hex("#1c1410", 1f); p.bothSides = true; }) },
            new ArtLook { name = "fl-wood", paint = Soft("#2a1c10 #5a3f26 #8e6a44 #c49e70", 0.4f, 0.20f) },
            // The Mona Lisa: cleaner than the panel is today. Where varnish has browned it, the colors lean on the copy in Madrid.
            new ArtLook { name = "picture-mona-lisa", unlit = true, color = C(0.96f, 0.96f, 0.96f), texture = "mona-lisa" },
            new ArtLook { name = "ml-lisa", shader = LikenessShader, texture = "lisa-paint" },
            new ArtLook { name = "ml-lisa-edge", shader = LikenessEdgeShader, texture = "lisa-paint" },
            new ArtLook { name = "ml-distance", shader = LeonardoDistanceShader, texture = "lisa-land" },
            new ArtLook { name = "ml-water", shader = LeonardoWaterShader },
            new ArtLook { name = "ml-skin", paint = Soft("#3e2412 #966a3c #dcb476 #f8e4b0", 0.4f, 0.01f, p => { p.other = Hex("#a8553a", 0.80f); p.gleam = 0.05f; p.dark = 0.22f; p.flicker = 0.35f; }) },
            new ArtLook { name = "ml-face", paint = Soft("#3e2412 #966a3c #dcb476 #f8e4b0", 0.4f, 0.01f, p => { p.other = Hex("#a8553a", 0.80f); p.gleam = 0.05f; p.dark = 0.22f; p.flicker = 0.35f; p.swell = 1f; }) },
            new ArtLook { name = "ml-nail", paint = Soft("#8a5a44 #c89478 #eec4a4 #fff0dc", 0.4f, 0.01f, p => { p.gleam = 0.3f; }) },
            new ArtLook { name = "ml-eyewhite", paint = Soft("#4c4032 #94826a #ccbc9e #eee4cc", 0.3f, 0.01f, p => { p.gleam = 0.7f; }) },
            new ArtLook { name = "ml-iris", paint = Soft("#1a0e06 #3c2412 #6a4424 #9a6c3c", 0.1f, 0.1f, p => { p.gleam = 0.7f; }) },
            new ArtLook { name = "ml-ink", paint = Soft("#0a0806 #14100c #221a14 #3a2e24", 0.3f, 0.02f, p => { p.gleam = 0.4f; }) },
            new ArtLook { name = "ml-hair", paint = Soft("#140804 #30150a #5a2c14 #90582c", 0.1f, 0.06f, p => { p.bothSides = true; }) },
            new ArtLook { name = "ml-veil", paint = Soft("#1c130c #30241a #4e3e2c #7a6a50", 0.1f, 0.05f, p => { p.bothSides = true; }) },
            new ArtLook { name = "ml-dress", paint = Soft("#0a0c08 #1c1e16 #3a3826 #746c48", 0.5f, 0.03f, p => { p.bothSides = true; }) },
            new ArtLook { name = "ml-gold", paint = Soft("#4a3412 #8c6a28 #c8a24c #f4dc94", 0.1f, 0.1f, p => { p.gleam = 0.4f; }) },
            new ArtLook { name = "ml-sleeve", paint = Soft("#241406 #6a4012 #b07a2a #f0cc7c", 0.4f, 0.04f, p => { p.gleam = 0.30f; p.bothSides = true; }) },
            new ArtLook { name = "ml-shawl", paint = Soft("#12160e #2e3624 #5e6442 #a8a478", 0.3f, 0.05f, p => { p.bothSides = true; }) },
            new ArtLook { name = "ml-linen", paint = Soft("#6e6452 #aca08a #ddd2bc #fbf4e4", 0.4f, 0.05f, p => { p.bothSides = true; }) },
            new ArtLook { name = "ml-red", paint = Soft("#3a0e0a #74241a #ae4632 #dc8462", 0.5f, 0.05f, p => { p.bothSides = true; }) },
            new ArtLook { name = "ml-blue", paint = Soft("#141c34 #2c4066 #54749c #98b4cc", 0.4f, 0.08f, p => { p.bothSides = true; }) },
            new ArtLook { name = "ml-clay", paint = Soft("#3e2014 #764028 #aa6c48 #d8a482", 0.4f, 0.12f) },
            new ArtLook { name = "ml-chair", paint = Soft("#1e1008 #48290f #7c4c22 #b48048", 0.3f, 0.12f, p => { p.gleam = 0.22f; }) },
            new ArtLook { name = "ml-wood", paint = Soft("#2a1c10 #5a3f26 #8e6a44 #c49e70", 0.5f, 0.16f) },
            new ArtLook { name = "ml-beam", paint = Soft("#241810 #4c3420 #7c5a38 #a88458", 0.7f, 0.12f) },
            new ArtLook { name = "ml-board", paint = Soft("#382818 #6c5030 #9c7c50 #c8aa78", 0.8f, 0.1f) },
            new ArtLook { name = "ml-floor", paint = Soft("#4c281a #86482e #b87252 #deaa82", 1.2f, 0.05f, p => { p.gleam = 0.14f; }) },
            new ArtLook { name = "ml-joint", paint = Soft("#241c16 #3c3026 #58493a #7c6a56", 0.8f, 0.1f) },
            new ArtLook { name = "ml-wall", paint = Soft("#5c4e38 #9a8866 #d2c09a #f4e8cc", 1.8f, 0.022f) },
            new ArtLook { name = "ml-stone", paint = Soft("#3c362a #6e644e #a4977a #d6caaa", 0.9f, 0.08f) },
            new ArtLook { name = "ml-parapet", paint = Soft("#33241a #5e4732 #8c6e4e #bca078", 0.9f, 0.06f) },
            new ArtLook { name = "ml-column", paint = Soft("#3a2c22 #6c5644 #a28a70 #d8c4a6", 0.6f, 0.05f) },
            new ArtLook { name = "ml-tile", paint = Soft("#3c1a10 #74381f #a85e3a #d29468", 2f, 0.14f, p => { p.size = 4f; }) },
            new ArtLook { name = "ml-turf", paint = Soft("#1e2210 #444820 #74703a #aca262", 2.2f, 0.15f, p => { p.other = Hex("#86502c", 1f); p.size = 2f; }) },
            new ArtLook { name = "ml-path", paint = Soft("#4c2412 #8e4a28 #bc7848 #e2b07c", 1.4f, 0.12f) },
            new ArtLook { name = "ml-hill", paint = Soft("#1a2a26 #38504a #64807a #9cb0a0", 50f, 0.1f, p => { p.other = Hex("#8a8050", 1f); p.size = 40f; }) },
            new ArtLook { name = "ml-rock", paint = Soft("#2a1c10 #59442a #8e7448 #c4ac78", 1.4f, 0.16f, p => { p.other = Hex("#5c5a30", 1f); }) },
            new ArtLook { name = "ml-crag", paint = Soft("#162422 #34504a #5e7c70 #98aa8c", 8f, 0.12f, p => { p.other = Hex("#4e5a38", 1f); p.size = 10f; }) },
            new ArtLook { name = "ml-peak", paint = Soft("#28424a #4c6e76 #7c9ca0 #b4c8bc", 50f, 0.1f, p => { p.other = Hex("#6c8478", 1f); p.size = 40f; }) },
            new ArtLook { name = "ml-bark", paint = Soft("#1c140c #3e2e1e #6e563a #a48a62", 0.5f, 0.22f) },
            new ArtLook { name = "ml-crown", paint = Soft("#101a0c #26361a #48582c #7c8650", 1.2f, 0.24f, p => { p.size = 2f; }) },
            new ArtLook { name = "ml-leaf", paint = Soft("#142008 #30441a #5c6e32 #a0a45c", 0.2f, 0.1f, p => { p.sway = 0.05f; p.bothSides = true; }) },
            new ArtLook { name = "ml-grass", paint = Soft("#22280c #4c5822 #80823a #bab066", 0.2f, 0.1f, p => { p.sway = 0.06f; p.bothSides = true; }) },
            new ArtLook { name = "ml-straw", paint = Soft("#4a3a1a #8c7238 #c4a65c #ecd898", 0.2f, 0.1f, p => { p.sway = 0.06f; p.bothSides = true; }) },
            new ArtLook { name = "ml-rose", paint = Soft("#3a1210 #7a3830 #b86c5c #e8b09c", 0.4f, 0.04f, p => { p.bothSides = true; }) },
            new ArtLook { name = "ml-hose", paint = Soft("#1a1c14 #3a3e2a #646a48 #989c74", 0.4f, 0.05f) },
            new ArtLook { name = "ml-shoe", paint = Soft("#140c08 #36200f #60401f #94693a", 0.3f, 0.1f, p => { p.gleam = 0.2f; }) },
            new ArtLook { name = "ml-cap", paint = Soft("#1c0a0c #4a1a1e #7e3236 #b8686a", 0.4f, 0.05f, p => { p.bothSides = true; }) },
            new ArtLook { name = "ml-gray", paint = Soft("#2c1c10 #6c4c2c #a47e50 #d8b888", 0.1f, 0.24f, p => { p.bothSides = true; }) },
            new ArtLook { name = "ml-fair", paint = Soft("#2c160a #74431d #b67838 #ecbc74", 0.1f, 0.24f, p => { p.bothSides = true; }) },
            new ArtLook { name = "ml-rib", paint = Soft("#2c1408 #6c3a16 #aa6a30 #e0a864", 0.4f, 0.1f, p => { p.gleam = 0.35f; }) },
            new ArtLook { name = "ml-spruce", paint = Soft("#6a4a22 #a87c40 #dcb470 #f8dea4", 0.4f, 0.06f, p => { p.bothSides = true; }) },
            new ArtLook { name = "ml-gut", paint = Soft("#7a6440 #b89c68 #e4cc98 #fff0c8", 0.1f, 0.02f) },
            new ArtLook { name = "ml-dog", paint = Soft("#6c5c48 #b0a08a #e2d6c2 #fffaf0", 0.1f, 0.2f, p => { p.bothSides = true; }) },
            new ArtLook { name = "ml-dogeye", paint = Soft("#160c06 #2a180c #432814 #604020", 0.1f, 0.08f, p => { p.gleam = 0.8f; }) },
            new ArtLook { name = "ml-drake", paint = Soft("#4a4a46 #84847c #b8b8ae #e6e6dc", 0.2f, 0.12f) },
            new ArtLook { name = "ml-brown", paint = Soft("#2c1c10 #604226 #967044 #c8a472", 0.2f, 0.24f) },
            new ArtLook { name = "ml-chest", paint = Soft("#241008 #50281a #7e4a30 #b07c58", 0.2f, 0.08f) },
            new ArtLook { name = "ml-green", paint = Soft("#04140e #0e3a26 #226a44 #6cb486", 0.2f, 0.06f, p => { p.gleam = 0.5f; }) },
            new ArtLook { name = "ml-duckdark", paint = Soft("#1c120a #3e2a18 #64482c #94704a", 0.12f, 0.14f, p => { p.bothSides = true; }) },
            new ArtLook { name = "ml-duckbuff", paint = Soft("#4c3a24 #846a48 #b69a70 #dcc8a0", 0.12f, 0.12f, p => { p.bothSides = true; }) },
            new ArtLook { name = "ml-duckgray", paint = Soft("#4a4840 #7c7a6e #aca898 #d4d0be", 0.12f, 0.10f, p => { p.bothSides = true; }) },
            new ArtLook { name = "ml-duckgreen", paint = Soft("#04140e #0c3222 #1c5a3a #4c946a", 0.12f, 0.08f, p => { p.gleam = 0.4f; p.bothSides = true; }) },
            new ArtLook { name = "ml-duckbill", paint = Soft("#4c4416 #847a30 #b0a650 #d2ca82", 0.12f, 0.05f, p => { p.gleam = 0.25f; }) },
            new ArtLook { name = "ls-sky", shader = LeonardoSkyShader },
            new ArtLook { name = "ls-shade", shader = ShadeShader },
            new ArtLook { name = "picture-night-cafe", unlit = true, color = C(0.96f, 0.96f, 0.96f), texture = "night-cafe" },
            new ArtLook { name = "nc-sky", shader = CafeSkyShader },
            new ArtLook { name = "nc-shade", shader = ShadeShader },
            new ArtLook { name = "nc-blood", paint = Gaslit("#5a1812", "#701f16", "#80271c", "#943626", 1.5f, 0.4f, 0f) },
            new ArtLook { name = "nc-wainscot", paint = Gaslit("#6e4a12", "#8c6018", "#a47422", "#c09238", 0.9f, 0.6f, 0.3f) },
            new ArtLook { name = "nc-plank", paint = Gaslit("#7c6420", "#a08630", "#bc9e42", "#d8c068", 0.7f, 0.75f, 0f) },
            new ArtLook { name = "nc-shadow", paint = Gaslit("#4e4418", "#66561c", "#7a6822", "#8e7a30", 0.7f, 0.6f, 0f) },
            new ArtLook { name = "nc-joint", paint = Gaslit("#2c2810", "#443a16", "#5a4c1c", "#6c5c24", 1f, 0.5f, 0f) },
            new ArtLook { name = "nc-ceiling", paint = Gaslit("#1e5a42", "#2c7456", "#3a8a66", "#56a47e", 1.5f, 0.5f, 0f) },
            new ArtLook { name = "nc-deepgreen", paint = Gaslit("#10241e", "#1a3a30", "#245244", "#346a56", 0.9f, 0.6f, 0f) },
            new ArtLook { name = "nc-olive", paint = Gaslit("#4a4016", "#6a5a20", "#8a762c", "#a8923e", 0.6f, 0.5f, 0.3f) },
            new ArtLook { name = "nc-line", paint = Gaslit("#100e10", "#1a1818", "#28241e", "#3a3426", 0.4f, 0.5f, 0f) },
            new ArtLook { name = "nc-pane", paint = Gaslit("#080e20", "#121c3c", "#20305c", "#3c5488", 0.8f, 0.5f, 0.3f) },
            new ArtLook { name = "nc-butter", paint = Gaslit("#a8842c", "#c8a43c", "#dcbc50", "#f0d878", 1.1f, 0.55f, 0f) },
            new ArtLook { name = "nc-curtain", paint = Gaslit("#5c5018", "#7c6a22", "#988230", "#b49c44", 0.7f, 0.7f, 0.4f, p => { p.bothSides = true; }) },
            new ArtLook { name = "nc-green", paint = Gaslit("#1e4a30", "#2c6a42", "#44885a", "#6ca874", 0.7f, 0.6f, 0.4f) },
            new ArtLook { name = "nc-leaf", paint = Gaslit("#2c5428", "#48783a", "#6c9a4c", "#98bc68", 0.4f, 0.6f, 0f, p => { p.bothSides = true; }) },
            new ArtLook { name = "nc-bar", paint = Gaslit("#5c8a58", "#7ca86c", "#94bc7c", "#b4d498", 0.9f, 0.45f, 0.5f) },
            new ArtLook { name = "nc-barpale", paint = Gaslit("#7ca484", "#a0c49c", "#c0dab0", "#dcecc8", 0.6f, 0.45f, 0.4f) },
            new ArtLook { name = "nc-bottle", paint = Gaslit("#141c14", "#263420", "#40502c", "#70783c", 0.3f, 0.5f, 0.3f, p => { p.gleam = 0.8f; }) },
            new ArtLook { name = "nc-bottledark", paint = Gaslit("#14121c", "#221e28", "#3c3028", "#6c5430", 0.3f, 0.5f, 0.3f, p => { p.gleam = 0.8f; }) },
            new ArtLook { name = "nc-vase", paint = Gaslit("#6c8c24", "#90ac38", "#b4c84c", "#d8e47c", 0.3f, 0.5f, 0.4f) },
            new ArtLook { name = "nc-rose", paint = Gaslit("#c07870", "#dc9c90", "#f0bcb0", "#fcdcd0", 0.2f, 0.5f, 0f, p => { p.bothSides = true; }) },
            new ArtLook { name = "nc-rosepale", paint = Gaslit("#d4a494", "#ecc8b8", "#f8e0d0", "#fff0e4", 0.2f, 0.5f, 0f, p => { p.bothSides = true; }) },
            new ArtLook { name = "nc-marble", paint = Gaslit("#5c8c80", "#84b0a0", "#a4ccb8", "#c8e4d0", 0.5f, 0.5f, 0.6f, p => { p.gleam = 0.3f; }) },
            new ArtLook { name = "nc-scarlet", paint = Gaslit("#7c1418", "#a81e20", "#cc3430", "#e8685c", 0.4f, 0.5f, 0.4f) },
            new ArtLook { name = "nc-glass", paint = Gaslit("#6c9484", "#98b8a4", "#c0d8c0", "#ecf4dc", 0.3f, 0.4f, 0.3f, p => { p.gleam = 0.9f; p.bothSides = true; }) },
            new ArtLook { name = "nc-wine", paint = Gaslit("#30081c", "#601428", "#942438", "#cc5460", 0.2f, 0.5f, 0f, p => { p.gleam = 0.8f; }) },
            new ArtLook { name = "nc-absinthe", paint = Gaslit("#4c7430", "#7ca844", "#b4d468", "#e4f4a8", 0.2f, 0.5f, 0f, p => { p.gleam = 0.8f; }) },
            new ArtLook { name = "nc-chair", paint = Gaslit("#5c3814", "#8a5618", "#b07420", "#cc9438", 0.5f, 0.65f, 0.5f) },
            new ArtLook { name = "nc-rush", paint = Gaslit("#a06014", "#c47c1c", "#dc9c30", "#f0bc54", 0.3f, 0.6f, 0.3f) },
            new ArtLook { name = "nc-stove", paint = Gaslit("#141c1c", "#243030", "#384844", "#546860", 0.8f, 0.5f, 0.6f) },
            new ArtLook { name = "nc-iron", paint = Gaslit("#0c1014", "#181e24", "#28323a", "#485860", 0.4f, 0.5f, 0f, p => { p.gleam = 0.4f; }) },
            new ArtLook { name = "nc-gold", paint = Gaslit("#8c5c10", "#b88018", "#dca830", "#f4d060", 0.3f, 0.6f, 0f) },
            new ArtLook { name = "nc-cloth", paint = Gaslit("#33501a", "#446426", "#587834", "#728e48", 0.9f, 0.5f, 0f) },
            new ArtLook { name = "nc-cushion", paint = Gaslit("#1e5c38", "#2c784c", "#449468", "#70b48c", 0.4f, 0.5f, 0f) },
            new ArtLook { name = "nc-rail", paint = Gaslit("#1c2414", "#2e3a1c", "#465024", "#647034", 0.5f, 0.5f, 0.3f) },
            new ArtLook { name = "nc-billiard", paint = Gaslit("#4c4010", "#685816", "#847020", "#a08a34", 0.8f, 0.65f, 0.4f) },
            new ArtLook { name = "nc-leg", paint = Gaslit("#10141c", "#1c2224", "#343428", "#5c5430", 0.4f, 0.6f, 0.3f) },
            new ArtLook { name = "nc-mirror", paint = Gaslit("#120c10", "#241818", "#3c2420", "#5c3828", 0.5f, 0.6f, 0f) },
            new ArtLook { name = "nc-frame", paint = Gaslit("#6c6428", "#8c8438", "#aca44c", "#ccc474", 0.4f, 0.5f, 0.3f) },
            new ArtLook { name = "nc-pale", paint = Gaslit("#7c9458", "#98ac68", "#b0c07c", "#ccd89c", 0.7f, 0.4f, 0f) },
            new ArtLook { name = "nc-clockcase", paint = Gaslit("#0c0a10", "#181418", "#2c2220", "#4c3824", 0.3f, 0.6f, 0f) },
            new ArtLook { name = "nc-clock", paint = Gaslit("#84a060", "#a4bc78", "#c0d090", "#dce8b4", 0.3f, 0.4f, 0f) },
            new ArtLook { name = "nc-hood", paint = Gaslit("#101418", "#1c2628", "#303c38", "#50604c", 0.4f, 0.5f, 0.4f) },
            new ArtLook { name = "nc-crust", paint = Gaslit("#6c3c14", "#9c6020", "#c88c38", "#ecc070", 0.3f, 0.6f, 0.3f) },
            new ArtLook { name = "nc-copper", paint = Gaslit("#6c2c14", "#a04c20", "#cc7838", "#f0b070", 0.3f, 0.5f, 0.3f, p => { p.gleam = 0.8f; p.bothSides = true; }) },
            new ArtLook { name = "nc-ivory", paint = Gaslit("#a8a878", "#d0cc9c", "#ece8c4", "#fcfae8", 0.2f, 0.4f, 0.3f, p => { p.gleam = 0.8f; }) },
            new ArtLook { name = "nc-whisker", paint = Gaslit("#a8a878", "#d0cc9c", "#ece8c4", "#fcfae8", 0.2f, 0.4f, 0f, p => { p.lineWidth = 0f; p.bothSides = true; }) },
            new ArtLook { name = "nc-cue", paint = Gaslit("#3c2010", "#683818", "#945428", "#bc7c40", 0.2f, 0.5f, 0.2f) },
            new ArtLook { name = "nc-cuepale", paint = Gaslit("#a87c34", "#ccA04c", "#e4c070", "#f8dc98", 0.2f, 0.5f, 0.2f) },
            new ArtLook { name = "nc-greenhair", paint = Gaslit("#1e3c34", "#2c5c4c", "#448468", "#70ac88", 0.2f, 0.6f, 0f) },
            new ArtLook { name = "nc-skin", paint = Gaslit("#7c5024", "#b07c34", "#d8a850", "#f0cc7c", 0.3f, 0.16f, 0.3f) },
            new ArtLook { name = "nc-hair", paint = Gaslit("#14121a", "#221c20", "#382a24", "#584430", 0.3f, 0.5f, 0f, p => { p.bothSides = true; }) },
            new ArtLook { name = "nc-linen", paint = Gaslit("#90a45c", "#c4c880", "#e4e09c", "#f8f4c4", 0.8f, 0.5f, 0.6f) },
            new ArtLook { name = "nc-coat", paint = Gaslit("#10142c", "#1c2448", "#2e3c68", "#4c6090", 0.7f, 0.6f, 0.5f) },
            new ArtLook { name = "nc-blouse", paint = Gaslit("#14204c", "#28387c", "#4c64a4", "#94a4c4", 0.6f, 0.8f, 0.5f) },
            new ArtLook { name = "nc-jacket", paint = Gaslit("#24281c", "#3c4028", "#585834", "#7c7848", 0.7f, 0.6f, 0.5f) },
            new ArtLook { name = "nc-dress", paint = Gaslit("#183c28", "#285c38", "#40804c", "#6ca468", 0.7f, 0.6f, 0.5f) },
            new ArtLook { name = "nc-shawl", paint = Gaslit("#6c3414", "#9c5420", "#c47834", "#e0a058", 0.6f, 0.6f, 0.5f) },
            new ArtLook { name = "nc-violet", paint = Gaslit("#2c2444", "#443864", "#645488", "#8c7cac", 0.7f, 0.6f, 0.5f) },
            new ArtLook { name = "nc-red", paint = Gaslit("#701c14", "#a0301c", "#c84c30", "#e47c58", 0.3f, 0.5f, 0f) },
            new ArtLook { name = "nc-straw", paint = Gaslit("#94742c", "#c0a040", "#dcc860", "#f4e898", 0.3f, 0.6f, 0.3f, p => { p.bothSides = true; }) },
            new ArtLook { name = "nc-mouse", paint = Gaslit("#4c3c30", "#705c48", "#948068", "#bca88c", 0.12f, 0.6f, 0f) },
            new ArtLook { name = "nc-pupil", paint = Gaslit("#060505", "#0d0b0a", "#161311", "#28231f", 0.3f, 0.3f, 0f, p => { p.gleam = 0.5f; }) },
            new ArtLook { name = "nc-dusk", paint = Gaslit("#182038", "#283458", "#40507c", "#6474a0", 1.5f, 0.45f, 0.8f) },
            new ArtLook { name = "nc-duskblue", paint = Gaslit("#10203c", "#1c3860", "#305484", "#5480a8", 1.5f, 0.45f, 0.8f) },
            new ArtLook { name = "nc-duskstone", paint = Gaslit("#283048", "#44506c", "#68748c", "#94a0ac", 1f, 0.5f, 0.5f) },
            new ArtLook { name = "nc-house", paint = Gaslit("#544c2c", "#74683c", "#948650", "#b4a670", 1.5f, 0.45f, 0.8f) },
            new ArtLook { name = "nc-roof", paint = Gaslit("#201c34", "#40304c", "#6c4448", "#98685c", 1.1f, 1.0f, 0.7f) },
            new ArtLook { name = "nc-ground", paint = Gaslit("#1c2440", "#303c5c", "#505c78", "#7c8490", 1.0f, 0.55f, 0f) },
            new ArtLook { name = "nc-dab", paint = Gaslit("#2c3450", "#485070", "#6c7488", "#989c98", 0.4f, 0.6f, 0f) },
            new ArtLook { name = "nc-dabblue", paint = Gaslit("#142048", "#243868", "#3c5890", "#6484b4", 0.4f, 0.6f, 0f) },
            new ArtLook { name = "nc-bark", paint = Gaslit("#141a28", "#28303c", "#44484c", "#6c6c60", 1f, 0.6f, 0.6f) },
            new ArtLook { name = "nc-tree", paint = Gaslit("#0c2020", "#1c4030", "#347040", "#70a458", 0.9f, 0.8f, 0f, p => { p.sway = 0.12f; p.relief = 0.3f; p.bothSides = true; }) },
            new ArtLook { name = "nc-treeblue", paint = Gaslit("#0c1c30", "#183850", "#2c5c70", "#588c90", 0.9f, 0.8f, 0f, p => { p.sway = 0.12f; p.relief = 0.3f; p.bothSides = true; }) },
            new ArtLook { name = "nc-air-deep", paint = With(Paint("#0b1a44", "#0d2252", "#10306c", "#0f3a7c"), p => { p.sheet = 0.7f; p.spread = 0.5f; p.lineWidth = 0f; p.glow = C(1f, 1f, 1f, 1f); p.flicker = 0.35f; p.swell = 0.9f; p.bothSides = true; }) },
            new ArtLook { name = "nc-air-dark", paint = With(Paint("#0d2456", "#10306c", "#0f4690", "#1c5aa6"), p => { p.sheet = 0.7f; p.spread = 0.5f; p.lineWidth = 0f; p.glow = C(1f, 1f, 1f, 1f); p.flicker = 0.35f; p.swell = 0.9f; p.bothSides = true; }) },
            new ArtLook { name = "nc-air-mid", paint = With(Paint("#10306c", "#0f4690", "#1c5aa6", "#3f7cb8"), p => { p.sheet = 0.7f; p.spread = 0.5f; p.lineWidth = 0f; p.glow = C(1f, 1f, 1f, 1f); p.flicker = 0.35f; p.swell = 0.9f; p.bothSides = true; }) },
            new ArtLook { name = "nc-air-light", paint = With(Paint("#0f4690", "#1c5aa6", "#3f7cb8", "#6496c4"), p => { p.sheet = 0.7f; p.spread = 0.5f; p.lineWidth = 0f; p.glow = C(1f, 1f, 1f, 1f); p.flicker = 0.35f; p.swell = 0.9f; p.bothSides = true; }) },
            new ArtLook { name = "nc-air-pale", paint = With(Paint("#1c5aa6", "#3f7cb8", "#86aecb", "#a8c8cc"), p => { p.sheet = 0.7f; p.spread = 0.5f; p.lineWidth = 0f; p.glow = C(1f, 1f, 1f, 1f); p.flicker = 0.35f; p.swell = 0.9f; p.bothSides = true; }) },
            new ArtLook { name = "nc-star", paint = With(Paint("#e8d8a0", "#f8ecc4", "#fffae0", "#ffffff"), p => { p.sheet = 0.5f; p.spread = 0.6f; p.lineWidth = 0f; p.glow = C(1.05f, 1.02f, 0.95f, 1f); p.bothSides = true; }) },
            new ArtLook { name = "nc-star-gold", paint = With(Paint("#c88420", "#eca838", "#f8c854", "#fce89c"), p => { p.sheet = 0.5f; p.spread = 0.6f; p.lineWidth = 0f; p.glow = C(1.05f, 1.02f, 0.95f, 1f); p.bothSides = true; }) },
            new ArtLook { name = "nc-star-petal", paint = With(Paint("#c8a850", "#e8cc6c", "#f4ecc0", "#fcf8e0"), p => { p.sheet = 0.5f; p.spread = 0.6f; p.lineWidth = 0f; p.glow = C(1.05f, 1.02f, 0.95f, 1f); p.bothSides = true; }) },
            new ArtLook { name = "nc-star-pale", paint = With(Paint("#7ca09c", "#a8c0a8", "#d0d8b0", "#ece8c0"), p => { p.sheet = 0.5f; p.spread = 0.6f; p.lineWidth = 0f; p.glow = C(1.05f, 1.02f, 0.95f, 1f); p.bothSides = true; }) },
            new ArtLook { name = "nc-streak", paint = Gaslit("#94501c", "#b06824", "#c88434", "#dca050", 0.5f, 0.6f, 0f) },
            new ArtLook { name = "nc-streakgreen", paint = Gaslit("#5c6c24", "#748434", "#909c48", "#acb868", 0.5f, 0.6f, 0f) },
            new ArtLook { name = "nc-streakpale", paint = Gaslit("#b89c40", "#d0b858", "#e4d078", "#f4e8a0", 0.5f, 0.6f, 0f) },
            new ArtLook { name = "nc-shadedim", paint = Gaslit("#4c4a24", "#6c6830", "#8c8640", "#aca45c", 0.3f, 0.5f, 0.3f, p => { p.bothSides = true; }) },
            new ArtLook { name = "nc-hoodin", paint = Gaslit("#6c5418", "#a08428", "#ccac40", "#ecd470", 0.3f, 0.5f, 0f, p => { p.bothSides = true; }) },
            new ArtLook { name = "nc-lit", paint = With(Paint("#b06c10", "#e09820", "#f8c038", "#fce890"), p => { p.sheet = 0.3f; p.spread = 0.7f; p.lineWidth = 0f; p.glow = C(1.2f, 1.05f, 0.8f, 1f); p.bothSides = true; }) },
            new ArtLook { name = "nc-flame", paint = With(Paint("#f0b838", "#f8d858", "#fcf0a0", "#fffce0"), p => { p.sheet = 0.3f; p.spread = 0.7f; p.lineWidth = 0f; p.glow = C(1.5f, 1.35f, 1.0f, 1f); p.bothSides = true; }) },
            new ArtLook { name = "nc-ember", paint = With(Paint("#8c3c10", "#c06018", "#e89030", "#f8c060"), p => { p.sheet = 0.3f; p.spread = 0.7f; p.lineWidth = 0f; p.glow = C(1.0f, 0.9f, 0.7f, 1f); p.bothSides = true; }) },
            new ArtLook { name = "nc-shadelit", paint = With(Paint("#b8a438", "#dccc58", "#f0e484", "#fcf8c0"), p => { p.sheet = 0.3f; p.spread = 0.7f; p.lineWidth = 0f; p.glow = C(1.05f, 1.0f, 0.85f, 1f); p.bothSides = true; }) },
            new ArtLook { name = "nc-ray", paint = With(Paint("#9c4c14", "#c06c1c", "#d88c28", "#eca840"), p => { p.sheet = 0.3f; p.spread = 0.7f; p.lineWidth = 0f; p.glow = C(1f, 1f, 1f, 1f); p.bothSides = true; }) },
            new ArtLook { name = "nc-raygold", paint = With(Paint("#a88420", "#c8a430", "#e0c448", "#f4e078"), p => { p.sheet = 0.3f; p.spread = 0.7f; p.lineWidth = 0f; p.glow = C(1f, 1f, 1f, 1f); p.bothSides = true; }) },
            new ArtLook { name = "nc-raygreen", paint = With(Paint("#3c6c34", "#5c8c40", "#80a84c", "#a8c468"), p => { p.sheet = 0.3f; p.spread = 0.7f; p.lineWidth = 0f; p.glow = C(1f, 1f, 1f, 1f); p.bothSides = true; }) },
        };

        /// A surface in a room by gaslight: it keeps its own color where the lamps leave it alone (`ArtMesh.Own`), and its lines are
        /// brown and not blue.
        static ArtPaint Gaslit(string c0, string c1, string c2, string c3, float sheet, float spread, float line, System.Action<ArtPaint> change = null) => With(Paint(c0, c1, c2, c3), p =>
        {
            p.sheet = sheet;
            p.spread = spread;
            p.lineWidth = line;
            p.dark = 0.24f;
            p.gleam = 0.12f;
            p.line = Hex("#14100e");
            p.glow = C(1f, 1f, 1f, 0.99f);
            change?.Invoke(p);
        });

        /// A surface in full sun, which also has the light of a room when its place asks for that (`ArtMesh.Own`).
        static ArtPaint Sun(string c0, string c1, string c2, string c3, float sheet, float spread, float line, System.Action<ArtPaint> change = null) => With(Paint(c0, c1, c2, c3), p =>
        {
            p.sheet = sheet;
            p.spread = spread;
            p.lineWidth = line;
            p.dark = 0.26f;
            p.gleam = 0.14f;
            p.line = Hex("#1c3050");
            p.glow = C(1f, 1f, 1f, 0.99f);
            change?.Invoke(p);
        });

        /// A surface as Leonardo painted one. It has a room's soft light when its place asks for that (`ArtMesh.Own`).
        static ArtPaint Soft(string pigments, float grain, float much, System.Action<ArtPaint> change = null)
        {
            var c = pigments.Split(' ');
            return With(Paint(c[0], c[1], c[2], c[3]), p =>
            {
                p.soft = true;
                p.sheet = grain;
                p.spread = much;
                p.lineWidth = 0f;
                p.dark = 0.20f;
                p.moon = 0.44f;
                p.gleam = 0.06f;
                p.glow = C(1f, 1f, 1f, 0.99f);
                change?.Invoke(p);
            });
        }

        static ArtPaint With(ArtPaint paint, System.Action<ArtPaint> change)
        {
            change(paint);
            return paint;
        }

        static readonly Dictionary<string, Material> loaded = new Dictionary<string, Material>();

        public static ArtLook Find(string name)
        {
            foreach (var look in All)
                if (look.name == name) return look;
            return null;
        }

        public static Material Get(string name)
        {
            if (loaded.TryGetValue(name, out var found) && found != null) return found;
            var made = Resources.Load<Material>(Folder + name);
            if (made == null)
            {
                // Only before the editor step has run. In a build this is a mistake worth seeing.
                Debug.LogWarning("Lucid art: no material file for " + name + ", so it is made from the shader's name");
                made = Make(Find(name) ?? new ArtLook { name = name, color = Color.magenta }, null);
            }
            loaded[name] = made;
            return made;
        }

        /// The same materials, read from disk on another thread with the pictures they wear. It answers "" while there is waiting to do.
        public static IEnumerable<string> Come(IEnumerable<string> names)
        {
            var asked = new Dictionary<string, ResourceRequest>();
            foreach (var name in names)
                if (!asked.ContainsKey(name) && !(loaded.TryGetValue(name, out var had) && had != null)) asked[name] = Resources.LoadAsync<Material>(Folder + name);
            foreach (var one in asked)
            {
                while (!one.Value.isDone) yield return "";
                // One that is not there is left for `Get`, which says so.
                if (one.Value.asset is Material made) loaded[one.Key] = made;
            }
        }

        /// Both the editor step and the fallback above use this, so the two can never drift apart.
        public static Material Make(ArtLook look, Texture2D texture)
        {
            if (look.shader != null)
            {
                var whole = new Material(Shader.Find(look.shader)) { name = look.name };
                if (texture != null) whole.SetTexture("_BaseMap", texture);
                return whole;
            }
            if (look.paint != null) return Painted(look);
            var m = new Material(Shader.Find(look.unlit ? UnlitShader : LitShader)) { name = look.name };
            m.SetColor("_BaseColor", look.color);
            if (texture != null) m.SetTexture("_BaseMap", texture);
            if (!look.unlit)
            {
                m.SetFloat("_Smoothness", look.smooth);
                m.SetFloat("_Metallic", look.metal);
                if (look.glow.maxColorComponent > 0f)
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", look.glow);
                    m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
                }
            }
            if (look.clear)
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.SetFloat("_Cull", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.SetOverrideTag("RenderType", "Transparent");
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }
            return m;
        }

        static Material Painted(ArtLook look)
        {
            var p = look.paint;
            var m = new Material(Shader.Find(p.soft ? SfumatoShader : PaintShader)) { name = look.name };
            m.SetColor("_C0", p.c0);
            m.SetColor("_C1", p.c1);
            m.SetColor("_C2", p.c2);
            m.SetColor("_C3", p.c3);
            m.SetColor("_Accent", p.accent);
            m.SetColor("_Glow", p.glow);
            m.SetColor("_Line", p.line);
            m.SetVector("_Stroke", new Vector4(p.sheet, p.spread, p.gleam, p.relief));
            m.SetVector("_Shape", new Vector4(p.sway, p.lineWidth, p.flicker, p.swell));
            m.SetVector("_Tone", new Vector4(p.dark, p.moon, p.sky, p.size));
            m.SetFloat("_Cull", p.bothSides ? 0f : 2f);
            m.SetColor("_Odd", p.odd);
            m.SetColor("_Even", p.even);
            m.SetColor("_Other", p.other);
            m.SetFloat("_Drift", p.drift);
            if (p.fades) m.EnableKeyword("ART_FADE");
            // A look with no line around it need not be drawn a second time to find that out.
            m.SetShaderPassEnabled("SRPDefaultUnlit", p.lineWidth > 0f);
            return m;
        }
    }
}
