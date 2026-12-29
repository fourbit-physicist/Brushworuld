using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Art
{
    /// What stands beyond the wall: the olives, the farm, the hills, and the land that goes on when no other place is there.
    public sealed partial class RisingSun
    {
        // ---- the olives ----

        /// Where each stands, and how tall: those on the left from the canvas, those behind the far wall as thick as he has them.
        static readonly Vector3[] Olives = Grove();

        static Vector3[] Grove()
        {
            var all = new List<Vector3>();
            foreach (var c in new[] { W(45f, 520f), W(112f, 455f), W(78f, 600f), W(182f, 548f), W(236f, 482f), W(165f, 620f), W(28f, 690f), W(210f, 420f), W(20f, 440f) })
            {
                var at = Under(c.x, c.y);
                all.Add(V(at.x, at.z, 3.0f + 0.7f * Hash((int)c.x, (int)c.y, 7)));
            }
            for (var row = 0; row < 4; row++)
                for (var k = 0; k < 9; k++)
                {
                    float x = -11f + k * 4.0f + 1.6f * (Hash(k, row, 8) - 0.5f) + row * 1.8f, z = 50.5f + row * 5.6f + 2.4f * (Hash(k, row, 9) - 0.5f);
                    // The way from the gate stays open.
                    if (Mathf.Abs(x - GateAt) < 1.7f || x < -4f - row * 2f || (W(x, z) - W(FarmAt.x, FarmAt.z)).magnitude < 8.5f) continue;
                    // Before the white house he has low bushes only.
                    var px = Seen(x, z).x;
                    var low = px > 960f && px < 1290f;
                    if (low && z > 56f) continue;
                    all.Add(V(x, z, low ? 1.9f : 3.6f + 1.0f * Hash(k, row, 10)));
                }
            for (var k = 0; k < 14; k++) all.Add(V(-46f + 32f * Hash(k, 1, 11), Mathf.Lerp(-8f, 40f, Hash(k, 2, 11)), 3f + Hash(k, 3, 11)));
            return all.FindAll(t => t.x < LeftAt(t.y) - 2f || t.y > Far + 3f).ToArray();
        }

        /// A gray twisted trunk, and a crown of curls: his olives are all short curved strokes, turquoise in the light and blue below.
        void Orchard(ArtMesh m, int part)
        {
            for (var i = part; i < Olives.Length; i += 2)
            {
                var t = Olives[i];
                float high = t.z, x = t.x, z = t.y, y = Land(x, z), wide = high * 0.44f, turn = i * 1.7f;
                m.Zone("land");
                var fork = V(x + 0.12f * Mathf.Sin(turn), y + high * 0.36f, z + 0.12f * Mathf.Cos(turn));
                m.Limb("rs-trunk", V(x, y - 0.25f, z), fork, 0.21f, 0.13f, V(0.10f * Mathf.Cos(turn), 0f, 0.10f * Mathf.Sin(turn)), 9);
                for (var k = 0; k < 3; k++)
                {
                    float a = turn + k * 2.1f;
                    m.Limb("rs-trunk", fork, V(x + Mathf.Cos(a) * wide * 0.6f, y + high * 0.68f, z + Mathf.Sin(a) * wide * 0.6f), 0.10f, 0.035f, V(0f, 0.12f, 0f), 7);
                }
                m.Zone("soft leaves");
                var lobes = new List<(Vector3 at, Vector3 size)>();
                for (var k = 0; k < 9; k++)
                {
                    float a = turn + k * 0.785f, out_ = k == 8 ? 0f : wide * Mathf.Lerp(0.50f, 0.72f, Hash(i, k, 20));
                    lobes.Add((V(x + Mathf.Cos(a) * out_, y + high * (k == 8 ? 0.78f : 0.56f + 0.20f * Hash(i, k, 12)), z + Mathf.Sin(a) * out_), V(wide * 0.44f, high * 0.17f, wide * 0.44f)));
                }
                var crown = new List<Foliage.Lobe>();
                foreach (var (at, size) in lobes) crown.Add(new Foliage.Lobe(at, size));
                // Short strokes that curl, light where the sky is on them and blue beneath.
                var far = z > 58f ? 1.5f : 1f;
                Foliage.Crown(m, crown, "rs-olivedeep", new[] { new Foliage.Touch("rs-olive", 0.44f), new Foliage.Touch("rs-olivepale", 0.28f), new Foliage.Touch("rs-oliveblue", 0.18f), new Foliage.Touch("rs-fieldpale", 0.10f) }, z > 58f ? 1300 : 3000, W(0.13f, 0.30f) * far, 0.055f * far,
                    o => Vector3.Cross(o, Vector3.up) * (o.x + o.z > 0f ? 1f : -1f) + Vector3.up * 0.35f, 0.32f, 1.1f, i + 300);
            }
        }

        // ---- the farm ----

        /// White, long and low, with a roof of gray violet; its barn is red, and three more roofs lie far off to the left.
        void Farm(ArtMesh m)
        {
            m.Zone("land");
            void House(float x, float z, float half, float deep, float wall, float ridge, string side, string roof, string zone, float? floor = null)
            {
                m.Zone(zone);
                var y = floor ?? Land(x, z) - 0.3f;
                m.Box(side, V(x, y + wall * 0.5f - 1f, z), V(half * 2f, wall + 2f, deep * 2f));
                foreach (var s in new[] { -1f, 1f })
                {
                    float o = half * 1.03f, e = deep + 0.35f;
                    m.Corner(side, V(x + s * half, y + wall, z - deep), V(x + s * half, y + wall, z + deep), V(x + s * half, y + ridge - 0.1f, z), V(x + s * 9f * half, y + wall, z));
                    m.Quad(roof, V(x - o, y + wall - 0.22f, z + s * e), V(x + o, y + wall - 0.22f, z + s * e), V(x + o, y + ridge, z), V(x - o, y + ridge, z), V(x, y + ridge * 4f, z + s * e * 6f));
                }
            }
            House(FarmAt.x, FarmAt.z, 5.4f, 2.8f, 2.3f, 4.5f, "rs-white", "rs-roof", "land");
            House(FarmAt.x - 7.6f, FarmAt.z - 0.8f, 1.9f, 1.9f, 1.5f, 2.9f, "rs-violet", "rs-earth", "land");
            var ground = Land(FarmAt.x, FarmAt.z) - 0.3f;
            foreach (var (x, w, h, up) in new[] { (-3.2f, 0.7f, 0.8f, 1.3f), (0.4f, 0.7f, 0.8f, 1.3f), (3.4f, 0.9f, 1.8f, 0.95f) })
            {
                m.Box("rs-shutter", V(FarmAt.x + x, ground + up, FarmAt.z - 2.82f), V(w, h, 0.06f));
                m.Box("rs-line", V(FarmAt.x + x, ground + up + h * 0.5f + 0.05f, FarmAt.z - 2.84f), V(w + 0.2f, 0.07f, 0.08f));
            }
            m.Box("rs-white", V(FarmAt.x + 3.2f, ground + 4.6f, FarmAt.z), V(0.7f, 1.3f, 0.7f));
            foreach (var (px, py, half) in new[] { (405f, 178f, 4.2f), (458f, 170f, 3.4f), (520f, 160f, 4.8f) })
            {
                var z = 170f;
                House((px - Middle) / Lens * z, z, half * 0.8f, 2.6f, 1.8f, 3.9f, "rs-gray", "rs-earth", "far roofs", Deck + Eye - (py - Level) / Lens * z - 1.6f);
            }
        }

        /// Hedges and small trees between the far fields, where he has them: round, blue green, two of them yellow.
        void Hedges(ArtMesh m)
        {
            var n = 0;
            void Bush(float px, float py, float across, string body, string light)
            {
                var at = Under(px, py);
                if (at.z > 158f) at = V((px - Middle) / Lens * 150f, Land((px - Middle) / Lens * 150f, 110f), 150f);
                float r = across * 0.5f / Lens * at.z;
                m.Zone("far hedges");
                m.Ball(body, at + Vector3.up * (r * 0.62f), V(r, r * 0.78f, r), n, 0.25f, false, 7, 11);
                for (var k = 0; k < ArtLevel.Of(46); k++)
                {
                    float up = Mathf.Lerp(-0.2f, 1f, Hash(k, n, 111)), a = Hash(k, n, 112) * 6.2832f, q = Mathf.Sqrt(Mathf.Max(0f, 1f - up * up)), curl = r * Mathf.Lerp(0.16f, 0.32f, Hash(k, n, 113)), from = Hash(k, n, 114) * 6.2832f;
                    Vector3 o = V(Mathf.Cos(a) * q, up, Mathf.Sin(a) * q), p = at + Vector3.up * (r * 0.62f) + V(o.x * r, o.y * r * 0.78f, o.z * r) * 1.04f, side = Vector3.Cross(o, Mathf.Abs(o.y) > 0.95f ? Vector3.right : Vector3.up).normalized, rise = Vector3.Cross(side, o);
                    m.Grid(k % 4 == 0 ? "rs-oliveblue" : k % 4 == 1 ? "rs-olive" : light, 5, 1, (u, v) => { float b = from + 2.4f * u, w = curl * (1f + (v - 0.5f) * 0.5f * Mathf.Sin(Mathf.Lerp(0.4f, 2.74f, u))); return p + side * (Mathf.Cos(b) * w) + rise * (Mathf.Sin(b) * w) + o * (0.05f * r); },
                        (u, v) => new Vector2(u * r + k, v * 0.3f), s => o, (u, v) => new Vector4((Hash(k, n, 115) - 0.5f) * 0.4f, 0f, 0f, 0f));
                }
                n++;
            }
            for (var k = 0; k < 26; k++) Bush(-30f + k * 17f + 8f * Hash(k, 1, 116), 332f - 0.045f * k * 17f + 6f * Hash(k, 2, 116), Mathf.Lerp(20f, 34f, Hash(k, 3, 116)), "rs-olivedeep", "rs-olivepale");
            for (var k = 0; k < 16; k++) Bush(130f + k * 24f + 8f * Hash(k, 1, 117), 214f - 0.02f * k * 24f + 6f * Hash(k, 2, 117), Mathf.Lerp(26f, 44f, Hash(k, 3, 117)), "rs-olivedeep", "rs-olivepale");
            foreach (var x in new[] { 30f, 72f, 112f }) Bush(x, 236f, 32f, "rs-fieldpale", "rs-fieldgold");
            foreach (var x in new[] { 262f, 296f, 330f }) Bush(x, 200f, 44f, "rs-oliveblue", "rs-oliveblue");
        }

        // ---- the hills ----

        /// How high each ridge stands, in degrees above his eye, by the way it lies: on the canvas from -24 to 24, ours beyond.
        static readonly Vector2[] Back = { W(-180f, 2.0f), W(-120f, 1.4f), W(-60f, 0.2f), W(-24f, -0.9f), W(-12f, 0.2f), W(-7.1f, 1.0f), W(-2f, 2.6f), W(3.4f, 4.3f), W(10f, 5.3f), W(17f, 6.6f), W(26f, 7.4f), W(48f, 6.2f), W(80f, 4.4f), W(130f, 2.8f), W(180f, 2.0f) };
        static readonly Vector2[] Front = { W(-180f, 0.4f), W(-90f, -0.4f), W(-40f, -1.1f), W(-24f, -1.25f), W(-19f, -1.2f), W(-15.5f, 0.1f), W(-12.5f, 1.35f), W(-11f, 1.6f), W(-9.4f, 1.35f), W(-6f, 0.7f), W(-2f, 0.0f), W(6f, -0.6f), W(40f, -0.4f), W(120f, 0.2f), W(180f, 0.4f) };

        static float Ridge(Vector2[] line, float a)
        {
            var i = 0;
            while (i < line.Length - 2 && a > line[i + 1].x) i++;
            var t = Mathf.Clamp01((a - line[i].x) / (line[i + 1].x - line[i].x));
            return Mathf.Lerp(line[i].y, line[i + 1].y, t * t * (3f - 2f * t)) + 0.16f * (Noise(a * 0.55f + 200f, 3f, 5) - 0.5f);
        }

        const float FarBack = 560f, FarFront = 390f;

        /// A spot on a hillside: which way in degrees, how far up it from 0 to 1.
        static Vector3 Hill(bool back, float a, float v)
        {
            float far = back ? FarBack : FarFront, r = far + (back ? 90f : 60f) * v, top = Mathf.Tan(Ridge(back ? Back : Front, a) * Mathf.Deg2Rad) * (far + (back ? 90f : 60f)) + Deck + Eye;
            return V(Mathf.Sin(a * Mathf.Deg2Rad) * r, Mathf.Lerp(-24f, top, Mathf.Sin(v * Mathf.PI * 0.5f)), Mathf.Cos(a * Mathf.Deg2Rad) * r);
        }

        void Hills(ArtMesh m)
        {
            m.Zone("far hills");
            foreach (var back in new[] { true, false })
            {
                var b = back;
                m.Grid(b ? "rs-hill" : "rs-hillnear", 300, 8, (u, v) => Hill(b, Mathf.Lerp(-180f, 180f, u), v), (u, v) => new Vector2(u * 200f, v * 7f), p => V(-p.x, 300f, -p.z), (u, v) => new Vector4(0.2f * v - 0.1f, 0f, 0f, 0f));
            }
            // One small cypress on the top of the hill under the sun.
            var foot = Hill(false, -11.1f, 0.98f);
            Cypresses.Tree(m, foot - Vector3.up, 17f, new[] { W(0.05f, 0.8f), W(0.3f, 1.7f), W(0.6f, 1.2f), W(0.85f, 0.6f), W(1f, 0.05f) }, "rs-oliveblue", new[] { new Cypresses.Leaf { look = "rs-oliveblue", share = 1f, big = 1.6f, out_ = 1f, wide = 0.8f } }, 160, 5);
        }

        /// Slanting strokes down both ridges, as he hatched them, and a dark line on each edge.
        void HillStrokes(ArtMesh m)
        {
            m.Zone("far hills");
            for (var k = 0; k < ArtLevel.Of(6400); k++)
            {
                var back = k % 9 < 5;
                // Every second one within what he painted.
                float a = k % 2 == 0 ? Mathf.Lerp(-28f, 30f, Hash(k, 1, 61)) : Mathf.Lerp(-180f, 180f, Hash(k, 1, 61)), v = 0.10f + 0.86f * Hash(k, 2, 61), longer = Mathf.Lerp(0.5f, 1.3f, Hash(k, 3, 61)), fall = Mathf.Lerp(0.06f, 0.20f, Hash(k, 4, 61)), pick = Hash(k, 5, 61);
                float wide = Mathf.Lerp(0.6f, 1.3f, Hash(k, 6, 61)) * (back ? 1.5f : 1f);
                var b = back;
                m.Grid(pick < 0.34f ? "rs-hill" : pick < 0.62f ? "rs-hillnear" : pick < 0.82f ? "rs-violet" : pick < 0.93f ? "rs-hillgreen" : "rs-lilac", 5, 1, (p, q) =>
                    Hill(b, a + (p - 0.5f) * longer, Mathf.Clamp01(v - (p - 0.5f) * fall)) + V(0f, 0.5f + (q - 0.5f) * 2f * wide * Mathf.Sin(Mathf.Lerp(0.4f, 2.74f, p)), 0f) - Hill(b, a, 0.5f).normalized * 1.2f,
                    (p, q) => new Vector2(p * 4f + k, q), p => V(-p.x, 60f, -p.z), (p, q) => new Vector4((Hash(k, 7, 61) - 0.5f) * 0.5f, 0f, 0f, 0f));
            }
            foreach (var back in new[] { true, false })
                for (var a = -40f; a < 44f; a += 0.8f)
                    m.Limb("rs-hilldeep", Hill(back, a, 1f), Hill(back, a + 0.85f, 1f), back ? 1.0f : 0.8f, back ? 1.0f : 0.8f, Vector3.zero, 5);
        }

        // ---- beyond the place, when nothing else is there ----

        void Around(ArtMesh m)
        {
            m.Zone("land around");
            Patch(m, "rs-orchard", 22, 50, z => -190f, z => West, South, North);
            Patch(m, "rs-orchard", 22, 50, z => EastEnd, z => 190f, South, North);
            Zoned(m, -190f, 190f, North, 236f, 8f);
            Patch(m, "rs-orchard", 60, 8, z => -190f, z => 190f, 236f, 300f);
            Patch(m, "rs-orchard", 80, 22, z => -190f, z => 190f, -190f, South);
            m.Zone("soft around");
            var random = new System.Random(41);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            for (var k = 0; k < ArtLevel.Of(9000); k++)
            {
                float a = R(0f, 6.2832f), far = Mathf.Lerp(46f, 170f, Mathf.Pow(R(0f, 1f), 1.5f)), x = Mathf.Cos(a) * far, z = 38f + Mathf.Sin(a) * far, pick = R(0f, 1f);
                if (x > West && x < EastEnd && z > South && z < North) continue;
                var big = Mathf.Lerp(1f, 4f, Mathf.InverseLerp(40f, 170f, V(x, 0f, z).magnitude));
                var at = Seen(x, z);
                var rows = z > 20f && at.y > 205f && at.y <= 322f && at.x < 590f;
                Dab(m, rows ? pick < 0.65f ? "rs-fieldgreen" : "rs-fielddeep" : pick < 0.35f ? "rs-lilac" : pick < 0.62f ? "rs-gray" : pick < 0.85f ? "rs-olivepale" : "rs-fieldgreen", x, z, W(1f, 0.25f).normalized, 1.1f * big, 0.18f * big, R(-0.3f, 0.2f), k, 0.03f);
            }
        }
    }
}
