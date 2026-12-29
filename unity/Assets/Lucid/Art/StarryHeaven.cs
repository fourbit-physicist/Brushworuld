using UnityEngine;

namespace Lucid.Art
{
    /// The Starry Night's sky with depth. The dome is a picture as far off as an eye can see: both eyes get the same of it, and
    /// it goes along with whoever walks. Here his strokes hang in the air at their own distances, the great swirl a funnel of
    /// them, every star a cone of rings around a heart that stands nearest, and the moon a round thing. Each stroke carries a
    /// piece of the wind it lies in and slides along it (the shader moves it, no script does), so the sky streams as it did.
    ///
    /// From the painter's window everything stands where it does on the canvas. A step aside opens it.
    public sealed partial class StarryNight
    {
        /// How much of a walk the sky goes along with. At nothing the swirl would be left behind on the way to the village; at
        /// one nothing would shift. What two eyes see does not depend on it.
        const float Along = 0.6f;

        Vector4[] whirls, stars, looks;
        readonly Vector4[] starsLeft = new Vector4[Whirls];
        int whirlCount;
        ArtHung hung;

        /// A stroke that lies in a piece of the wind. `phase` from 0 to 1 is where in its way it begins; below nothing it stays.
        static void Add(ArtHung m, Vector3 a, Vector3 middle, Vector3 b, float half, float length, float phase, Vector3 color, float warm)
        {
            // The end of one that hangs near may dip below the line of the hills: that one is left out.
            if (Low(a) || Low(b)) return;
            // The curve goes through the middle point, so its handle lies twice as far out.
            m.Put(a, middle * 2f - (a + b) * 0.5f, new Vector4(b.x, b.y, b.z, phase), half, length, new Vector4(color.x, color.y, color.z, warm));
        }

        // ---- the wind, as the shader has it ----

        static Vector2 Flat(Vector3 d)
        {
            var up = Mathf.Clamp(Vector3.Dot(d, SkyZ), -0.9995f, 0.9995f);
            return new Vector2(Mathf.Atan2(Vector3.Dot(d, SkyY), Vector3.Dot(d, SkyX)), 0.5f * Mathf.Log((1f + up) / (1f - up)));
        }

        static Vector3 Round(Vector2 p)
        {
            float level = 2f / (Mathf.Exp(p.y) + Mathf.Exp(-p.y)), up = (Mathf.Exp(2f * p.y) - 1f) / (Mathf.Exp(2f * p.y) + 1f);
            return SkyX * (Mathf.Cos(p.x) * level) + SkyY * (Mathf.Sin(p.x) * level) + SkyZ * up;
        }

        /// Which way the wind goes at a point of the flat sky and how fast, and which of its streams this is.
        void Wind(Vector2 p, out Vector2 along, out float speed, out Vector2 flow)
        {
            flow = new Vector2(p.x + Climb * p.y, p.y - Climb * p.x);
            var run = new Vector2(1f, -Climb);
            for (var k = 0; k < whirlCount; k++)
            {
                var w = whirls[k];
                float a = (p.x - w.x) * 0.5f, b = (p.y - w.y) * 0.5f, e = Mathf.Exp(-2f * Mathf.Abs(b)), side = b >= 0f ? 1f : -1f;
                float s2 = Mathf.Sin(2f * a), c2 = Mathf.Cos(2f * a), re = 1f - e * c2, im = -e * s2, size2 = re * re + im * im + 1e-9f;
                float far = Mathf.Abs(b) + 0.5f * Mathf.Log(size2), turn = side * (Mathf.Atan2(im, re) - a) - (side > 0f ? 0f : Mathf.PI);
                flow += new Vector2(w.z * turn + w.w * far, w.w * turn - w.z * far);
                var cot = new Vector2(2f * e * s2, -side * (1f - e * e)) / size2;
                run += 0.5f * new Vector2(w.w * cot.x + w.z * cot.y, w.w * cot.y - w.z * cot.x);
            }
            speed = Mathf.Max(run.magnitude, 1e-4f);
            along = new Vector2(run.x, -run.y) / speed;
        }

        static float Apart(Vector3 a, Vector3 b) => Mathf.Acos(Mathf.Clamp(Vector3.Dot(a, b), -1f, 1f));

        /// Degrees above the hills there. The last of them is one and a half kilometers off, and what is low hangs behind it.
        static float Over(Vector3 d)
        {
            var bearing = Mathf.Atan2(-d.z, d.x) * Mathf.Rad2Deg;
            return Mathf.Asin(Mathf.Clamp(d.y, -1f, 1f)) * Mathf.Rad2Deg - Mathf.Max(Crest(NearCrest, bearing), Mathf.Max(Crest(FarCrest, bearing), Crest(LastCrest, bearing)));
        }

        static bool Low(Vector3 at) => at.sqrMagnitude < 1500f * 1500f && Over(at.normalized) < 0.5f;

        /// How far off the sky hangs. Low over the land it is behind the hills, overhead it comes down, and around a whirl it
        /// draws in toward the eye: the swirl is the nearest of all, and one looks into it.
        float Deep(Vector3 d)
        {
            var deep = 1f / Mathf.Lerp(1f / 2200f, 1f / 120f, Smooth(1.5f, 24f, Over(d)));
            for (var k = 0; k < whirlCount; k++)
            {
                if (stars[k].w == 0f) continue;
                float wide = Mathf.Abs(stars[k].w), near = stars[k].w < 0f ? 58f : HeartFar(k) * 1.25f;
                var rel = Apart(d, new Vector3(stars[k].x, stars[k].y, stars[k].z)) / wide;
                deep = Mathf.Lerp(deep, Mathf.Min(deep, near * (1f + 0.55f * rel)), Mathf.Exp(-rel * rel * 0.55f));
            }
            // Whatever draws it in, it stays behind the hills where it is low.
            return Mathf.Max(deep, 1f / Mathf.Lerp(1f / 2200f, 1f / 45f, Smooth(1f, 13f, Over(d))));
        }

        /// Every star has its own distance; those low over the hills are farther.
        float HeartFar(int k) => 1f / Mathf.Lerp(1f / 2200f, 1f / Mathf.Lerp(62f, 150f, Hash(k, 5, 91)), Smooth(3.5f, 13f, Over(stars[k])));

        static Vector3 Mix(Vector4[] table, float t)
        {
            t = Mathf.Clamp01(t) * 7f;
            var i = Mathf.Min((int)t, 6);
            return Vector4.Lerp(table[i], table[i + 1], Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.2f, 0.8f, t - i)));
        }

        /// The same choice of paint as on the dome, for one stroke whole.
        Vector3 Paint(Vector3 d, Vector2 flow, int one, Vector4[] cool, Vector4[] warm, out float gold)
        {
            float light = 0.33f, warmth = 0f, across = flow.y / (Period * 0.5f), along = flow.x / Period;
            for (var k = 0; k < whirlCount; k++)
            {
                if (stars[k].w == 0f) continue;
                float away = Apart(d, stars[k]), wide = Mathf.Abs(stars[k].w);
                light += looks[k].y * Mathf.Exp(-Mathf.Pow(away / (wide * 0.62f), 2f));
                warmth = Mathf.Max(warmth, looks[k].x * Mathf.Exp(-Mathf.Pow(away / (wide * 0.78f), 2f)));
            }
            light += 0.15f * Mathf.Sin(2f * Mathf.PI * across + 1f) + 0.10f * Mathf.Sin(2f * Mathf.PI * (2f * across + along) + 2f);
            var rise = Mathf.Asin(Mathf.Clamp(d.y, -1f, 1f));
            light -= 0.12f * Mathf.Clamp01((rise - 0.5f) / 0.6f);
            var south = Mathf.Atan2(-d.z, d.x);
            var bandAt = 8f * Mathf.Deg2Rad + 12f * Mathf.Deg2Rad * Smooth(0.08f, 0.75f, south);
            light += 0.38f * Mathf.Exp(-Mathf.Pow((rise - bandAt) / (6f * Mathf.Deg2Rad), 2f)) * Smooth(-2.4f, -0.9f, south) * Smooth(2.6f, 1.3f, south);
            float odd = Hash(one, 1, 92) - 0.5f, other = Hash(one, 2, 92) - 0.5f;
            light += odd * 0.56f;
            var c = Mix(cool, light);
            c = Vector3.Lerp(c, Mix(warm, 0.16f + warmth * 0.58f + odd * 0.34f), Mathf.Clamp01(warmth * 1.5f) * (other > -0.22f ? 1f : 0.72f));
            if (other > 0.38f) c = Vector3.Lerp(c, new Vector3(c.y * 0.86f, c.x * 1.04f, c.z * 0.9f), 0.55f * Mathf.Clamp01(light * 1.6f - 0.3f));
            if (other < -0.40f) c = Vector3.Lerp(c, Vector3.Scale(c, new Vector3(1.08f, 0.86f, 1.10f)), 0.5f);
            gold = warmth;
            return c;
        }

        void Hang(ArtHung m)
        {
            Vector4[] cool = Pigments(Cool), warm = Pigments(Warm);
            var many = ArtLevel.Light ? 4200 : 12500;
            for (var k = 0; k < many && !m.gone; k++)
            {
                float up = Mathf.Lerp(-0.03f, 0.998f, (k + 0.5f) / many), a = k * 2.3999632f + Hash(k, 3, 93) * 0.8f, r = Mathf.Sqrt(1f - up * up);
                var d = new Vector3(Mathf.Cos(a) * r, up, Mathf.Sin(a) * r);
                // Close around a star its own rings are, and nothing before the moon.
                var shut = false;
                for (var j = 0; j < whirlCount && !shut; j++) shut = stars[j].w > 0f && Apart(d, stars[j]) < stars[j].w * (j == MoonRow ? 0.92f : 0.80f);
                if (shut) continue;
                var middle = Flat(d);
                Wind(middle, out var along, out var speed, out var flow);
                // Both ways along the wind, until it has gone far enough or turned too far for one curve.
                Vector3 Go(float way)
                {
                    var p = middle;
                    var turned = 0f;
                    var before = along;
                    for (var i = 0; i < 10 && turned < 0.95f; i++)
                    {
                        Wind(p, out var dir, out var fast, out _);
                        Wind(p + dir * (way * 0.008f / Mathf.Max(fast, 0.62f)), out var half, out fast, out _);
                        p += half * (way * 0.016f / Mathf.Max(fast, 0.62f));
                        turned += Mathf.Abs(Vector2.SignedAngle(before, half)) * Mathf.Deg2Rad;
                        before = half;
                    }
                    return Round(p);
                }
                Vector3 from = Go(1f), to = Go(-1f);
                if (from.y < -0.06f || to.y < -0.06f) continue;
                var layer = Mathf.Lerp(0.86f, 1.42f, Hash(k, 4, 93));
                float deep = Deep(d) * layer, level = Mathf.Sqrt(1f - Mathf.Pow(Vector3.Dot(d, SkyZ), 2f));
                var thin = Mathf.Lerp(0.42f, 1f, Mathf.Clamp01(1.3f * level / speed));
                // One stroke may come nearer as it goes, but only so much: a curve that spans half the sky's depth is a spear.
                float Off(Vector3 way) => Mathf.Clamp(Deep(way) * layer, deep * 0.86f, deep * 1.16f);
                Add(m, from * Off(from), d * deep, to * Off(to), deep * 0.0066f * thin * Mathf.Lerp(0.75f, 1.3f, Hash(k, 6, 93)),
                    Mathf.Lerp(0.30f, 0.46f, Hash(k, 7, 93)), Hash(k, 8, 93) * 0.999f, Paint(d, flow, k, cool, warm, out var gold), gold);
            }
            for (var k = 0; k < whirlCount && !m.gone; k++) if (stars[k].w > 0f) Kindled(m, k, cool, warm);
        }

        /// A star, or the moon: rings of short strokes that go around it, nearer the closer they are to its heart, and the heart.
        void Kindled(ArtHung m, int k, Vector4[] cool, Vector4[] warm)
        {
            Vector3 at = stars[k];
            Vector3 east = Vector3.Cross(Vector3.up, at).normalized, north = Vector3.Cross(at, east);
            float wide = stars[k].w, far = HeartFar(k), heart = k == MoonRow ? 3.7f * Mathf.Deg2Rad : looks[k].z;
            Vector3 On(float around, float away, float deep) => (at * Mathf.Cos(away) + (east * Mathf.Cos(around) + north * Mathf.Sin(around)) * Mathf.Sin(away)) * deep;
            var gap = Mathf.Max(0.0085f, wide * 0.085f);
            var ring = 0;
            for (var away = heart + gap * 0.55f; away < wide * 1.02f; away += gap, ring++)
            {
                var out_ = Mathf.InverseLerp(heart, wide, away);
                var dashes = Mathf.Max(6, Mathf.RoundToInt(2f * Mathf.PI * away / Mathf.Max(0.030f, wide * 0.30f)));
                if (ArtLevel.Light) dashes = Mathf.Max(5, dashes * 2 / 3);
                for (var j = 0; j < dashes; j++)
                {
                    var id = 7000 + k * 900 + ring * 70 + j;
                    float mid = (j + 0.35f * Hash(id, 1, 94)) / dashes * 2f * Mathf.PI, half = Mathf.PI / dashes * 1.75f, off = away + (Hash(id, 2, 94) - 0.5f) * gap * 0.5f;
                    var deep = far * (1f + 0.42f * Mathf.Pow(out_, 0.8f)) * Mathf.Lerp(0.97f, 1.05f, Hash(id, 3, 94));
                    var way = On(mid, off, 1f);
                    Add(m, On(mid - half, off, deep), On(mid, off, deep), On(mid + half, off, deep), deep * gap * 0.46f, 0.56f, Hash(id, 4, 94) * 0.999f,
                        Paint(way, Vector2.zero, id, cool, warm, out var gold), gold);
                }
            }
            if (heart <= 0f) return;
            // The heart is laid in with short thick strokes that stay, over a rounded shape that stands out toward one.
            var many = k == MoonRow ? 420 : 46;
            for (var j = 0; j < many; j++)
            {
                var id = 90000 + k * 900 + j;
                float t = Mathf.Sqrt((j + 0.5f) / many), away = heart * t * 0.96f, a = j * 2.3999632f, size = k == MoonRow ? 0.20f : 0.62f;
                var deep = far * (1f - 0.9f * heart * Mathf.Sqrt(1.02f - t * t)) - 0.002f * far * Hash(id, 5, 94);
                Vector3 c;
                var odd = Hash(id, 6, 94) - 0.5f;
                if (k == MoonRow)
                {
                    // Across to his right, then up, as the disc on the dome has it.
                    var p = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * t;
                    var crescent = Smooth(0.72f, 0.82f, (p - new Vector2(0.42f, 0.34f)).magnitude);
                    c = Vector3.Lerp(Vector4.Lerp(warm[5], warm[6], 0.3f + 0.3f * odd), Vector4.Lerp(warm[7], warm[6], Mathf.Clamp01(0.5f + odd * 1.6f)), crescent) * (1f + odd * 0.12f);
                }
                else c = Vector3.Lerp((Vector3)cool[7] * 1.08f, Vector4.Lerp(warm[6], warm[7], Mathf.Clamp01(0.5f + odd)), Mathf.Clamp01(looks[k].x * 1.3f));
                var half = Mathf.Min(1.1f, size * 0.55f / Mathf.Max(t, 0.12f));
                Add(m, On(a - half, away, deep), On(a, away, deep), On(a + half, away, deep), far * heart * size * 0.34f, 1f, -1f, c, k == MoonRow ? 0.8f : 1f);
            }
        }

        /// The stars leave the dome as they come down into the air.
        void Heavens(Vector3 head, float dt)
        {
            var origin = new Vector3(0f, eye, 0f);
            hung.Move(root.TransformPoint(origin + (head - origin) * Along), living.gameObject.activeSelf, dt);
            var left = 1f - Smooth(0.45f, 1f, hung.Open);
            if (left == domeLeft) return;
            domeLeft = left;
            for (var k = 0; k < Whirls; k++) starsLeft[k] = stars[k].w > 0f ? new Vector4(stars[k].x, stars[k].y, stars[k].z, left <= 0f ? 0f : stars[k].w * left) : stars[k];
            Shader.SetGlobalVectorArray("_ArtStar", starsLeft);
            Shader.SetGlobalVector("_ArtMoon", new Vector4(moon.x, moon.y, moon.z, 3.7f * Mathf.Deg2Rad * left));
        }

        float domeLeft = 1f;

        /// For a test: that no stroke comes near the eye or reaches across the sky, as one with its ends too far apart in depth
        /// would, and that none hangs lower than the hills are far.
        public bool HeavensHold(out string why)
        {
            var m = new ArtHung();
            Hang(m);
            float nearest = float.MaxValue, longest = 0f;
            var before = 0;
            for (var i = 0; i < m.from.Count; i += 15)
            {
                Vector3 a = m.from[i], b = m.bend[i], c = m.to[i], old = a;
                var over = 0f;
                for (var k = 0; k <= 10; k++)
                {
                    var t = k / 10f;
                    var p = Vector3.Lerp(Vector3.Lerp(a, b, t), Vector3.Lerp(b, c, t), t);
                    nearest = Mathf.Min(nearest, p.magnitude);
                    over += Apart(p.normalized, old.normalized);
                    old = p;
                }
                longest = Mathf.Max(longest, over * Mathf.Rad2Deg * m.on[i].w);
                if (Over(a.normalized) < 0.5f && a.magnitude < 1500f) before++;
            }
            var many = m.Many;
            m.Free();
            why = many + " strokes, the nearest " + nearest.ToString("0") + " m off, the longest " + longest.ToString("0.0") + " degrees, " + before + " before the hills";
            return nearest > 35f && longest < 14f && before == 0;
        }

        void Unhang()
        {
            hung?.Leave();
            hung = null;
            domeLeft = 1f;
        }
    }
}
