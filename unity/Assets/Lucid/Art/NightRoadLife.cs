using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Art
{
    /// Who is out on the road tonight. Two men walk home with their backs to the inn; the yellow cart comes down behind them,
    /// stops for whoever stands before it, and turns where the road is wide. The horse can be petted, and so can the little
    /// owl on the milestone. The fireflies are ours: they come to an open hand. Whoever rests their eyes on the thin moon
    /// sees the rest of it, faintly, as one does on a clear evening.
    public sealed partial class NightRoad
    {
        // ---- the sky ----

        static readonly string[] Skies = { "#0c2359", "#17387a", "#2c5088", "#4c6b8d", "#6c8296", "#93a5b0" };
        /// The great star, the small one, the crescent, and the whirl of cloud on the right.
        static readonly Vector3 Star = Through(283f, 265f), Small = Through(62f, 457f), Moon = Through(766f, 97f), Whirl = Through(905f, 415f);

        protected override void Sky()
        {
            Shader.SetGlobalTexture("_ArtStrokes", Resources.Load<Texture2D>(ArtMaterials.Strokes));
            Shader.SetGlobalVectorArray("_RhoneSky", Pigments(Skies));
            var ahead = root.TransformDirection(Vector3.forward);
            Shader.SetGlobalVector("_RhoneTune", new Vector4(0f, ahead.x, ahead.z, 0f));
            Shader.SetGlobalVector("_ArtMoonDir", root.TransformDirection(light));
            Shader.SetGlobalVector("_ArtMoonColor", new Color(0.74f, 0.76f, 0.72f).linear);
            Shader.SetGlobalVector("_ArtAir", new Color(0.36f, 0.42f, 0.46f).linear);
            var mist = ArtMaterials.Hex("#4c6688").linear;
            Shader.SetGlobalVector("_ArtMist", new Vector4(mist.r, mist.g, mist.b, 0.0011f));
            ArtBreeze.Blow(root, 0.8f, 0.2f, 0.42f);
            Shader.SetGlobalVector("_ArtDusk", new Vector4(0f, 0f, 0f, 0f));
        }

        /// How far off a stroke may hang there: nothing of the land may stand behind one, the cypress least of all.
        static float Clear(float up) => 1f / Mathf.Lerp(1f / 1500f, 1f / 78f, Smooth(0.05f, 0.50f, up));

        /// Every stroke goes round something: the star, the small star, the moon, the whirl. Between two of them they part, as they do
        /// on the canvas, and far from all four they lie level and wave.
        protected override void Heaven(ArtHung m)
        {
            var blue = Pigments(Skies);
            Vector3 Blue(float t)
            {
                t = Mathf.Clamp(t, 0f, 0.9999f) * 5f;
                var i = (int)t;
                return Vector4.Lerp(blue[i], blue[i + 1], t - i);
            }
            Vector3 C(string hex) => ArtMaterials.Hex(hex).linear.Vector();
            Vector3 white = C("#b4c4c4"), cream = C("#e4dc9c"), gold = C("#dcc850"), leaf = C("#5a9a58"), sage = C("#8aa884"), amber = C("#d89038"), cloud = C("#a9b4b4");
            var middles = new[] { Star, Small, Moon, Whirl };
            // How wide each one's rings hold, in radians.
            var hold = new[] { 0.42f, 0.075f, 0.15f, 0.20f };
            var many = ArtLevel.Light ? 9000 : 32000;
            for (var k = 0; k < many && !m.gone; k++)
            {
                // Every third belongs to the part of the sky he painted.
                float up, a;
                if (k % 3 == 0) { up = Mathf.Sin(Mathf.Lerp(0.01f, 0.62f, Hash(k, 12, 91))); a = Mathf.PI * 0.5f - (Looked * Mathf.Deg2Rad + Mathf.Lerp(-0.48f, 0.48f, Hash(k, 13, 91))); }
                else { up = Mathf.Lerp(0.03f, 0.998f, (k + 0.5f) / many); a = k * 2.3999632f + Hash(k, 3, 91) * 0.8f; }
                var r = Mathf.Sqrt(1f - up * up);
                var way = new Vector3(Mathf.Cos(a) * r, up, Mathf.Sin(a) * r);
                float one = Hash(k, 1, 91) - 0.5f, two = Hash(k, 2, 91), nearest = 9f, off = 0f;
                var which = -1;
                var tall = Vector3.ProjectOnPlane(Vector3.Lerp(Vector3.up, Vector3.forward, Smooth(0.90f, 0.99f, up)), way).normalized;
                var level = Vector3.Cross(way, tall);
                var run = (level + tall * (0.42f * Mathf.Sin(4f * Mathf.Atan2(way.x, way.z) + 6f * up))).normalized * 0.05f;
                var skip = false;
                var glow = 0f;
                for (var i = 0; i < 4; i++)
                {
                    var o = Mathf.Acos(Mathf.Clamp(Vector3.Dot(way, middles[i]), -1f, 1f));
                    var part = o / hold[i];
                    if (part < nearest) { nearest = part; which = i; off = o; }
                    run += Vector3.Cross(way, middles[i]).normalized * (i == 2 ? 4f : 1f) / (0.02f + part * part * part);
                    // The crescent itself is laid apart.
                    if (i == 2 && o > 0.036f && o < 0.062f && Vector3.Dot(way - Moon, Aside) > -0.012f) skip = true;
                    if (i == 0 && o < 0.012f || i == 1 && o < 0.006f) skip = true;
                }
                if (skip) continue;
                run = Vector3.ProjectOnPlane(run.normalized + Vector3.Cross(way, run.normalized) * ((Hash(k, 4, 91) - 0.5f) * 0.22f), way).normalized;
                float rise = Mathf.Asin(up), low = Mathf.Exp(-Mathf.Pow((rise - 0.07f) / 0.10f, 2f));
                // Deep at the top, gray and pale toward the hills.
                var bright = 0.30f + 0.30f * Mathf.Exp(-rise / 0.26f) + 0.12f * low - 0.10f * Smooth(0.5f, 1.3f, rise) + one * 0.52f;
                if (which == 3 && nearest < 1.7f) bright += 0.20f * Smooth(1.7f, 0.4f, nearest);
                var c = Blue(bright);
                var degrees = off * Mathf.Rad2Deg;
                if (which == 0)
                {
                    if (degrees < 1.5f) c = two < 0.6f ? cream : gold;
                    else if (degrees < 3.0f) c = two < 0.42f ? gold : two < 0.72f ? leaf : two < 0.88f ? sage : cream;
                    else if (degrees < 5.7f) c = two < 0.28f ? leaf : two < 0.44f ? sage : two < 0.52f ? white : two < 0.60f ? gold : c;
                    else if (degrees < 8.2f) c = two < 0.22f ? white : two < 0.34f ? sage : two < 0.40f ? leaf : c;
                    else if (degrees < 13f && two < 0.10f) c = two < 0.05f ? leaf : white;
                }
                else if (which == 1 && degrees < 2.4f) c = degrees < 0.7f ? (two < 0.6f ? cream : gold) : two < 0.40f ? leaf : two < 0.60f ? sage : two < 0.68f ? white : c;
                else if (which == 2)
                {
                    if (degrees < 2.2f) c = Blue(0.10f + 0.5f * two * two);
                    // Its glow keeps close to it, and thins out before the next swirl takes the strokes along.
                    else if (degrees < 6.0f && Vector3.Dot(way - Moon, Aside) > 0f)
                    {
                        glow = Mathf.Lerp(0.66f, 0.06f, Smooth(3.4f, 6.0f, degrees));
                        c = two < glow * 0.72f ? gold : two < glow ? amber : c;
                    }
                }
                else if (which == 3 && two < 0.16f) c = cloud;
                // Gray lies between the blue all over his sky.
                else if (nearest > 1.4f && two > 0.74f) c = Vector3.Lerp(c, cloud, 0.20f + 0.35f * Hash(k, 14, 91));
                if (low > 0.45f && two > 0.80f) c = two > 0.95f ? sage : cloud;
                var ringed = nearest < 1.5f;
                float turnsAt = Mathf.Max(off, 0.02f), longest = ringed ? Mathf.Clamp(off * 0.8f, 0.010f, 0.030f) : 0.034f;
                float longer = Mathf.Lerp(0.55f, 1f, Hash(k, 7, 91)) * longest, wide = Mathf.Lerp(0.0021f, 0.0041f, Hash(k, 8, 91)) * (off < 0.05f ? 0.72f : 1f);
                if (glow > 0f) { longer *= 0.62f; wide *= 0.66f; }
                var deep = Mathf.Max(Clear(up), Mathf.Lerp(80f, 190f, Hash(k, 6, 91)));
                m.Put(way, new Vector3(deep, Hash(k, 9, 91), ringed ? -longer * 0.5f / turnsAt : (Hash(k, 10, 91) - 0.5f) * 0.12f), new Vector4(run.x, run.y, run.z, Hash(k, 11, 91) * 0.999f), wide, longer, new Vector4(c.x, c.y, c.z, 1f));
            }
        }

        /// For a test: that enough of it hangs, none of it nearer than the cypress is tall.
        public bool HeavenHolds(out string why)
        {
            var m = new ArtHung();
            Heaven(m);
            var nearest = float.MaxValue;
            for (var i = 0; i < m.from.Count; i += 15) nearest = Mathf.Min(nearest, m.bend[i].x);
            var many = m.Many;
            m.Free();
            why = many + " strokes, the nearest " + nearest.ToString("0") + " m off";
            return many > 6000 && nearest > 70f;
        }

        /// The way the crescent's lit side points: right, and a little up.
        static readonly Vector3 Aside = Vector3.ProjectOnPlane(Quaternion.Euler(0f, Looked, 0f) * new Vector3(0.96f, 0.22f, 0f), Moon).normalized;
        const float MoonFar = 230f, MoonWide = 0.0555f;
        Transform hung_, earthlight, heart, little;
        float moonSeen, starSeen;
        /// For a test: how much of the dark moon shows, and how far the star has opened.
        public float Earthlit => moonSeen;
        public float StarOpen => starSeen;

        void MakeSky()
        {
            hung_ = Pivot(living, "Moon and stars", Vector3.zero);
            Vector3 up = Vector3.Cross(Moon, Aside).normalized;
            if (up.y < 0f) up = -up;
            // Two bands of thick paint, orange within and yellow outside, each of separate strokes that follow the curve.
            Made("Crescent", Moon * MoonFar, m =>
            {
                // Whole behind them, so that no sky shows between two strokes.
                m.Grid("nr-crescent", 40, 3, (u, v) =>
                {
                    float t = Mathf.Lerp(-1.75f, 1.75f, u), r = (MoonWide - 0.004f + (v - 0.5f) * 0.0125f * Mathf.Pow(Mathf.Max(0f, Mathf.Cos(t * 0.87f)), 0.7f)) * MoonFar;
                    return Aside * (Mathf.Cos(t) * r) + up * (Mathf.Sin(t) * r) + Moon * 0.6f;
                }, (u, v) => new Vector2(u * 9f, v * 0.6f), p => -Moon);
                for (var band = 0; band < 5; band++)
                    for (var k = 0; k < 40; k++)
                    {
                        int b = band;
                        float from = Mathf.Lerp(-1.92f, 1.92f, k / 40f) + 0.03f * Hash(k, b, 92), long_ = 0.15f + 0.06f * Hash(k, b, 93), mid = from + long_ * 0.5f, thick = Mathf.Pow(Mathf.Max(0f, Mathf.Cos(mid * 0.80f)), 0.8f);
                        if (thick < 0.05f) continue;
                        float at = (b - 2f) * 0.0044f * thick, wide = 0.0030f * Mathf.Lerp(0.5f, 1.1f, thick);
                        m.Grid(b < 2 ? "nr-crescent" : b == 2 ? (k % 2 == 0 ? "nr-crescent" : "nr-crescentpale") : "nr-crescentpale", 4, 2, (u, v) =>
                        {
                            float t = from + long_ * u, r = (MoonWide - 0.003f + at + (v - 0.5f) * 2f * wide * Mathf.Sin(Mathf.Lerp(0.5f, 2.64f, u))) * MoonFar;
                            return Aside * (Mathf.Cos(t) * r) + up * (Mathf.Sin(t) * r) - Moon * (0.4f * Mathf.Sin(v * Mathf.PI) + 0.25f * b);
                        }, (u, v) => new Vector2(u * 0.7f + k, v * 0.3f), p => -Moon, (u, v) => new Vector4((Hash(k, b, 94) - 0.5f) * 0.5f, 0f, 0f, 0f));
                    }
            }, hung_);
            earthlight = Pivot(hung_, "Earthlight", Moon * (MoonFar + 2f));
            Made("Earthlight", Vector3.zero, m =>
            {
                for (var k = 0; k < 110; k++)
                {
                    float r = Mathf.Sqrt((k + 0.5f) / 110f) * 0.90f * MoonWide * MoonFar, a = k * 2.39996f, wide = 0.07f * MoonWide * MoonFar, long_ = 0.34f / Mathf.Max(0.35f, r / (MoonWide * MoonFar));
                    m.Grid("nr-earthlight", 4, 1, (u, v) => { float t = a + (u - 0.5f) * long_, q = r + (v - 0.5f) * 2f * wide * Mathf.Sin(Mathf.Lerp(0.5f, 2.64f, u)); return Aside * (Mathf.Cos(t) * q) + up * (Mathf.Sin(t) * q); },
                        (u, v) => new Vector2(u * 0.5f + k, v * 0.2f), p => -Moon, (u, v) => new Vector4((Hash(k, 1, 95) - 0.5f) * 0.5f, 0f, 0f, 0f));
                }
            }, earthlight);
            Transform Heart(string name, Vector3 way, float wide)
            {
                var at = Pivot(hung_, name, way * MoonFar);
                Made(name, Vector3.zero, m => m.Ball("nr-star", Vector3.zero, Vector3.one * (wide * MoonFar), 4, 0.22f, false, 8, 12), at);
                return at;
            }
            heart = Heart("Great star", Star, 0.0125f);
            little = Heart("Small star", Small, 0.0062f);
        }

        void Shine(float dt, Vector3 head)
        {
            var from = Vector3.up * eye;
            hung_.localPosition = from + (head - from) * HeavenAlong;
            float On(Vector3 way) => Vector3.Dot(gaze, way) > 0.9945f && settled > 0.6f ? 1f : 0f;
            moonSeen = Mathf.MoveTowards(moonSeen, On(Moon), dt * 0.4f);
            starSeen = Mathf.MoveTowards(starSeen, On(Star), dt * 0.5f);
            earthlight.localScale = Vector3.one * Mathf.Max(0.001f, Mathf.SmoothStep(0f, 1f, moonSeen));
            heart.localScale = Vector3.one * (1f + 0.65f * Mathf.SmoothStep(0f, 1f, starSeen) + 0.05f * Mathf.Sin(clock * 1.7f));
            little.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(clock * 2.3f));
        }

        // ---- the cart ----

        /// Around and around: down the right side of the road from where he painted it, about, and up the other side.
        static readonly Vector2[] Round =
        {
            W(5.6f, 7f), W(4.9f, 3f), W(4.2f, -1f), W(3.0f, -4.4f), W(1.1f, -5.2f), W(0.1f, -3.2f), W(0.6f, 0.6f), W(1.7f, 4.4f), W(2.9f, 9f), W(4.0f, 14f), W(6.0f, 20f), W(8.2f, 26f), W(10.4f, 31f), W(12.0f, 34.4f), W(13.9f, 34.9f),
            W(14.4f, 32.4f), W(12.6f, 27.4f), W(10.4f, 22f), W(8.6f, 17f), W(7.2f, 12f),
        };
        const float Hitch = 2.62f, Painted = 6f;
        readonly List<Vector2> path = new List<Vector2>();
        readonly List<float> along = new List<float>();
        Transform cart, wheelLeft, wheelRight;
        readonly Transform[] legs = new Transform[8];
        Mount horse;
        float rolled, pace, rest, gait, lastBeat;
        AudioClip[] shoes;
        public float Rolled => rolled;
        public float CartPace => pace;
        public Vector3 HorseHead => horse.head.position;
        public Vector3 HorseAt => horse.at.localPosition;
        public Vector3 CartAt => cart.localPosition;

        void LayPath()
        {
            path.Clear();
            along.Clear();
            var n = Round.Length;
            var gone_ = 0f;
            for (var i = 0; i < n; i++)
                for (var k = 0; k < 24; k++)
                {
                    float t = k / 24f, t2 = t * t, t3 = t2 * t;
                    Vector2 a = Round[(i + n - 1) % n], b = Round[i], c = Round[(i + 1) % n], d = Round[(i + 2) % n];
                    var p = 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t2 + (3f * b - a - 3f * c + d) * t3);
                    if (path.Count > 0) gone_ += (p - path[path.Count - 1]).magnitude;
                    path.Add(p);
                    along.Add(gone_);
                }
            along.Add(gone_ + (path[0] - path[path.Count - 1]).magnitude);
            path.Add(path[0]);
        }

        Vector2 On(float s)
        {
            s = Mathf.Repeat(s, along[along.Count - 1]);
            int a = 0, b = along.Count - 1;
            while (b - a > 1) { var c = (a + b) / 2; if (along[c] <= s) a = c; else b = c; }
            return Vector2.Lerp(path[a], path[b], Mathf.InverseLerp(along[a], along[b], s));
        }

        /// Where the cart and the horse are, nobody walks.
        bool Rolls(float x, float z)
        {
            if (cart == null || horse == null) return false;
            Vector3 a = cart.localPosition, b = horse.at.localPosition;
            Vector2 p = W(x - a.x, z - a.z), d = W(b.x - a.x, b.z - a.z), way = d.normalized;
            float on = Vector2.Dot(p, way), off = Mathf.Abs(p.x * way.y - p.y * way.x);
            return on > -1.15f && on < 1.0f && off < 1.05f || on >= 1.0f && on < d.magnitude + 0.85f && off < 0.46f;
        }

        /// In a few steps: the cart, each of the two who ride, and the horse.
        IEnumerable<string> MakeCart()
        {
            LayPath();
            cart = Pivot(living, "Cart", Vector3.zero);
            const float High = 0.80f, Bed = 1.02f;
            Later("Cart body", Vector3.zero, m =>
            {
                m.Bar("nr-wood", V(-0.80f, High, 0f), V(0.80f, High, 0f), 0.08f);
                m.Board("nr-cart", V(0f, Bed, 0f), new Vector3(1.24f, 0.07f, 2.0f));
                foreach (var side in new[] { -1f, 1f })
                {
                    for (var k = 0; k < 3; k++) m.Board("nr-cart", V(side * 0.62f, Bed + 0.12f + 0.155f * k, 0f), new Vector3(0.045f, 0.145f, 2.0f));
                    foreach (var z in new[] { -0.92f, 0f, 0.92f }) m.Board("nr-cartdeep", V(side * 0.66f, Bed + 0.24f, z), new Vector3(0.05f, 0.58f, 0.07f));
                    // The shafts, out to the collar.
                    m.Limb("nr-cartdeep", V(side * 0.42f, High + 0.06f, 0.95f), V(side * 0.35f, 1.10f, Hitch + 0.42f), 0.040f, 0.028f, V(0f, 0.03f, 0f), 8);
                    m.Limb("nr-line", V(side * 0.16f, Bed + 1.02f, 0.62f), V(side * 0.12f, 1.62f, Hitch + 0.55f), 0.008f, 0.008f, V(0f, -0.10f, 0f), 5);
                }
                m.Board("nr-cart", V(0f, Bed + 0.24f, -0.98f), new Vector3(1.24f, 0.44f, 0.05f));
                // The hood: yellow cloth over hoops.
                Vector3 Hood(float u, float v) { float a = Mathf.Lerp(-0.12f, 3.2616f, u); return V(0.70f * Mathf.Cos(a), Bed + 0.72f + 0.98f * Mathf.Sin(a), Mathf.Lerp(-1.02f, 0.62f, v)); }
                m.Grid("nr-hood", 20, 10, (u, v) => { var p = Hood(u, v); p.y -= 0.05f * Mathf.Sin(v * 9.42f) * Mathf.Sin(u * 3.14f); return p; }, (u, v) => new Vector2(u * 2.6f, v * 1.64f), p => V(p.x, p.y - Bed - 0.72f, 0f));
                m.Grid("nr-hoodin", 20, 6, (u, v) => { var p = Hood(u, v); return V(p.x * 0.965f, p.y - 0.035f, p.z); }, (u, v) => new Vector2(u * 2.6f, v * 1.64f), p => V(-p.x, Bed + 0.72f - p.y, 0f));
                m.Grid("nr-hoodin", 14, 6, (u, v) => { var p = Hood(u, 0f); return V(p.x, Mathf.Lerp(Bed + 0.4f, p.y, v), p.z); }, (u, v) => new Vector2(u * 1.4f, v * 1.4f), p => Vector3.back);
                foreach (var z in new[] { 0f, 0.5f, 1f }) for (var k = 0; k < 16; k++) m.Limb("nr-cartdeep", Hood(k / 16f, z), Hood((k + 1) / 16f, z), 0.022f, 0.022f, Vector3.zero, 6);
                m.Board("nr-cartdeep", V(0f, Bed + 0.46f, 0.02f), new Vector3(1.10f, 0.06f, 0.36f));
                m.Limb("nr-iron", V(0.70f, Bed + 0.75f, 0.68f), V(0.70f, Bed + 0.95f, 0.70f), 0.010f, 0.010f, Vector3.zero, 5);
                m.Turned("nr-iron", V(0.70f, Bed + 0.56f, 0.70f), new[] { W(0.055f, 0f), W(0.055f, 0.02f), W(0.045f, 0.02f), W(0.045f, 0.16f), W(0.06f, 0.17f), W(0.001f, 0.22f) }, 8);
                m.Ball("nr-window", V(0.70f, Bed + 0.65f, 0.70f), V(0.050f, 0.062f, 0.050f), 0, 0f, false, 7, 10);
            }, cart);
            Transform Wheel(float side)
            {
                var hub = Pivot(cart, "Wheel", V(side * 0.80f, High, 0f));
                Later("Wheel", Vector3.zero, m =>
                {
                    for (var k = 0; k < 32; k++)
                    {
                        Vector3 O(int q, float r) => V(0f, Mathf.Cos(q * 0.19635f), Mathf.Sin(q * 0.19635f)) * r;
                        m.Bar("nr-cart", O(k, 0.72f), O(k + 1, 0.72f), 0.085f);
                        m.Bar("nr-iron", O(k, 0.775f), O(k + 1, 0.775f), 0.034f);
                        if (k % 4 == 0) m.Bar("nr-cart", Vector3.zero, O(k, 0.70f), 0.052f);
                    }
                    m.Limb("nr-cartdeep", V(-0.12f, 0f, 0f), V(0.12f, 0f, 0f), 0.12f, 0.10f, Vector3.zero, 12);
                }, hub);
                return hub;
            }
            wheelLeft = Wheel(-1f);
            wheelRight = Wheel(1f);
            yield return "cart";
            // The driver and whoever rides beside: they sit on the board under the hood.
            foreach (var (n, x) in new[] { (30, -0.27f), (33, 0.27f) })
            {
                MakeSitter(new Vector4(0f, 0f, 0f, 0f), n);
                var s = sitters[sitters.Count - 1];
                s.at.SetParent(cart, false);
                s.at.localPosition = V(x, Bed + 0.035f, 0.02f);
                s.at.localScale = Vector3.one * 0.94f;
                yield return "rider";
            }
            var (body, neck, tail) = MakeHorse(living, Vector3.zero, true, legs);
            horse = Tame(body, neck, tail);
            rolled = 0f;
            rest = 26f;
            Place(0f);
        }

        void Place(float dt)
        {
            Vector2 a = On(rolled), b = On(rolled + Hitch);
            float ha = Land(a.x, a.y), hb = Land(b.x, b.y);
            var to = V(b.x - a.x, hb - ha, b.y - a.y);
            cart.localPosition = V(a.x, ha, a.y);
            cart.localRotation = Quaternion.LookRotation(to);
            // The horse goes where the road goes, as far as its shafts let it.
            var next = On(rolled + Hitch + 0.5f) - On(rolled + Hitch - 0.5f);
            var yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            yaw += Mathf.Clamp(Mathf.DeltaAngle(yaw, Mathf.Atan2(next.x, next.y) * Mathf.Rad2Deg), -14f, 14f);
            horse.at.localPosition = V(b.x, hb + 0.018f * Mathf.Clamp01(pace) * Mathf.Abs(Mathf.Sin(gait * 6.2832f)), b.y);
            horse.at.localRotation = Quaternion.Euler(-Mathf.Atan2(to.y, W(to.x, to.z).magnitude) * Mathf.Rad2Deg, yaw, 0f);
            // Four legs, each a quarter of a stride after the last, and a knee that folds as the leg comes forward.
            var goes = Mathf.Clamp01(pace / 0.7f);
            for (var k = 0; k < 4; k++)
            {
                var t = Mathf.Repeat(gait + new[] { 0.25f, 0.75f, 0f, 0.5f }[k], 1f);
                float swing = t < 0.62f ? Mathf.Lerp(20f, -20f, t / 0.62f) : Mathf.Lerp(-20f, 20f, Mathf.SmoothStep(0f, 1f, (t - 0.62f) / 0.38f)), fold = t < 0.62f ? 0f : Mathf.Sin((t - 0.62f) / 0.38f * Mathf.PI);
                legs[k].localRotation = Quaternion.Euler(-swing * goes, 0f, 0f);
                legs[k + 4].localRotation = Quaternion.Euler((k < 2 ? 46f : -28f) * fold * goes, 0f, 0f);
            }
            var turn = pace * dt / 0.78f * Mathf.Rad2Deg;
            wheelLeft.localRotation *= Quaternion.Euler(turn, 0f, 0f);
            wheelRight.localRotation *= Quaternion.Euler(turn, 0f, 0f);
        }

        void Drive(ArtContext ctx, bool there)
        {
            var dt = ctx.deltaTime;
            var length = along[along.Count - 1];
            // It stops for whoever is on the road ahead, and stays for whoever has a hand on the horse.
            bool Ahead(float x, float z)
            {
                for (var s = Hitch + 0.6f; s < Hitch + 4.2f; s += 0.4f) if ((On(rolled + s) - W(x, z)).sqrMagnitude < 1.2f) return true;
                return false;
            }
            var held = there && (Ahead(feet.x, feet.z) || horse.neck.Pet > 0.05f || horse.face.Pet > 0.05f || horse.side.Pet > 0.05f || W(feet.x - horse.at.localPosition.x, feet.z - horse.at.localPosition.z).magnitude < 1.9f);
            foreach (var w in walkers) held |= Ahead(w.where.x, w.where.y);
            foreach (var s in sitters) held |= s.heed > 0.2f;
            // Where he painted it, it waits a while each time round.
            var before = Mathf.Repeat(rolled, length);
            if (rest > 0f) rest -= held ? 0f : dt;
            var left = length - before;
            var want = held || rest > 0f ? 0f : 0.95f * Mathf.Clamp(left / 1.6f, 0.12f, 1f);
            pace = Mathf.MoveTowards(pace, want, dt * (held ? 1.1f : 0.5f));
            rolled += pace * dt;
            if (Mathf.Repeat(rolled, length) < before && pace > 0f) { rest = 32f; rolled = 0f; pace = 0f; }
            gait += pace * dt / 1.55f;
            Place(dt);
            Stand(horse, ctx, there);
            foreach (var s in sitters) { s.place = root.InverseTransformPoint(s.at.position); s.place.y = 0f; }
            if (ctx.play == null || !there || pace < 0.15f) return;
            var beat = Mathf.Floor(gait * 4f);
            if (beat == lastBeat) return;
            lastBeat = beat;
            if (shoes == null) shoes = Clips("stone", 8);
            var hoof = shoes[chance.Next(shoes.Length)];
            if (hoof != null) ctx.play(hoof, root.TransformPoint(horse.at.localPosition), 0.42f, Chance(0.72f, 0.84f), 2.4f);
        }

        // ---- the little owl ----

        Transform owl, owlHead, owlLids;
        ArtTouch.Soft owlSoft;
        float owlTurn, owlCalm, owlBob, owlCall = 9f;
        public Vector3 OwlAt => owl.position;
        public float OwlCalm => owlCalm;

        void MakeOwl()
        {
            owl = Pivot(living, "Owl", V(Milestone.x, Land(Milestone.x, Milestone.z) + 0.655f, Milestone.z));
            owl.localRotation = Quaternion.Euler(0f, -112f, 0f);
            Later("Owl body", Vector3.zero, m =>
            {
                // Brown above with pale drops on the wings, pale below with brown streaks.
                string Down(Vector3 p) => p.z > 0.012f && Mathf.Abs(p.x) < 0.050f ? (Mathf.Sin(p.x * 260f + 3f * Mathf.Sin(p.y * 60f)) > 0.35f ? "nr-owl" : "nr-owlpale")
                    : Mathf.Sin(p.y * 210f) * Mathf.Sin(p.z * 190f + p.x * 60f) > 0.62f ? "nr-owlpale" : "nr-owl";
                new ArtHide()
                    .Ball(V(0f, 0.108f, -0.004f), V(0.062f, 0.078f, 0.058f), 0.03f)
                    .Ball(V(0f, 0.076f, 0.010f), V(0.060f, 0.060f, 0.058f), 0.03f)
                    .Limb(V(0f, 0.055f, -0.040f), V(0f, 0.004f, -0.074f), 0.030f, 0.016f, 0.02f, 0.6f)
                    .Balls(V(0.056f, 0.100f, -0.010f), V(0.016f, 0.062f, 0.042f), 0.012f)
                    .Balls(V(0.024f, 0.022f, 0.022f), V(0.017f, 0.026f, 0.018f), 0.015f)
                    .Skin(m, 0.0075f, Down).Fur(m, 1500, 0.026f, 0.010f, 90, Down, p => V(p.x * 0.5f, -1f, p.z > 0f ? 0.05f : -0.35f), null, 0.10f);
                foreach (var side in new[] { -1f, 1f })
                {
                    for (var k = 0; k < 3; k++) m.Limb("nr-owlpale", V(side * 0.024f, 0.010f, 0.026f), V(side * 0.024f + (k - 1) * 0.011f, 0.001f, 0.052f), 0.0055f, 0.003f, Vector3.up * 0.003f, 5);
                }
            }, owl);
            owlHead = Pivot(owl, "Head", V(0f, 0.180f, 0.004f));
            var skull = new ArtHide()
                .Ball(V(0f, 0.020f, 0f), V(0.067f, 0.050f, 0.056f), 0.02f)
                .Ball(V(0f, 0.000f, 0f), V(0.052f, 0.034f, 0.048f), 0.02f)
                .Balls(V(0.026f, 0.021f, 0.036f), V(0.025f, 0.025f, 0.014f), 0.012f)
                .Limbs(V(0.007f, 0.036f, 0.047f), V(0.044f, 0.043f, 0.036f), 0.0060f, 0.0045f, 0.008f);
            var eye = skull.Eyes(V(0.026f, 0.021f, 0.010f), V(0.20f, 0f, 1f), 0.0138f, 0.32f);
            Later("Owl head", Vector3.zero, m =>
            {
                // Round, with a pale face around each eye and pale brows that lift a little at the outer end.
                float Eye(Vector3 p) => V(Mathf.Abs(p.x) - 0.026f, p.y - 0.021f, (p.z - 0.046f) * 0.6f).magnitude;
                string Plain(Vector3 p) => p.z > 0.012f && (Eye(p) < 0.026f || Mathf.Abs(p.y - 0.047f - 0.12f * Mathf.Abs(p.x)) < 0.0055f && Mathf.Abs(p.x) < 0.050f || p.y < 0.004f) ? "nr-owlpale"
                    : Mathf.Sin(p.x * 230f) * Mathf.Sin(p.z * 210f + p.y * 90f) > 0.70f ? "nr-owlpale" : "nr-owl";
                skull.Skin(m, 0.0065f, Plain).Fur(m, 1500, 0.017f, 0.0065f, 92, p => Eye(p) < 0.0165f && p.z > 0.02f ? null : Plain(p), p => p.z > 0.02f && Mathf.Abs(p.x) < 0.009f ? V(p.x * 6f, p.y > 0.020f ? 1f : -1f, 0f) : p.z > 0.02f ? V(p.x - Mathf.Sign(p.x) * 0.026f, p.y - 0.021f, -0.004f) : V(p.x * 0.4f, -0.5f, -1f), null, 0.10f);
                foreach (var side in new[] { -1f, 1f })
                {
                    m.Eye(side > 0f ? eye : eye.Other, "nr-pupil", "nr-owleye", "nr-owlpale", "nr-owlpale", Vector2.one * 0.52f, new ArtMesh.Lids { open = new Vector2(0.90f, 0.84f), square = 2f, hair = 0.80f, calm = 0.26f });
                }
                // The beak: out of the feathers between the eyes, over, and down to a hooked tip.
                m.Loft("nr-owlbeak", new[] { V(0f, 0.0215f, 0.0440f), V(0f, 0.0180f, 0.0545f), V(0f, 0.0110f, 0.0605f), V(0f, 0.0035f, 0.0610f), V(0f, -0.0025f, 0.0575f) }, new[] { W(0.0058f, 0.0050f), W(0.0056f, 0.0052f), W(0.0045f, 0.0045f), W(0.0027f, 0.0029f), W(0.0004f, 0.0005f) }, V(0f, -1f, 0.35f), 12, 4);
            }, owlHead);
            owlLids = Pivot(owlHead, "Lids", V(0f, eye.center.y + eye.size * 0.95f, eye.center.z));
            Made("Lids", Vector3.zero, m => { foreach (var side in new[] { -1f, 1f }) m.Ball("nr-owl", V(side * eye.center.x, -eye.size * 0.95f, 0f), Vector3.one * (eye.size * 1.09f), 0, 0f, false, 6, 10); }, owlLids);
            owlSoft = touch.Add("owl", owl, V(0f, 0.06f, 0f), V(0f, 0.20f, 0f), 0.068f);
        }

        void Watch(ArtContext ctx, bool there)
        {
            var dt = ctx.deltaTime;
            var from = owl.InverseTransformPoint(root.TransformPoint(feet + Vector3.up * eye));
            var far = W(from.x, from.z).magnitude;
            owlCalm = Mathf.MoveTowards(owlCalm, owlSoft.Pet, dt * 0.7f);
            var want = there && far < 6f ? Mathf.Clamp(Mathf.Atan2(from.x, from.z) * Mathf.Rad2Deg, -165f, 165f) : 70f * Mathf.Sign(Mathf.Sin(clock * 0.13f)) * Smooth(0.2f, 0.6f, Mathf.Abs(Mathf.Sin(clock * 0.13f)));
            owlTurn = Mathf.MoveTowards(owlTurn, want, dt * 170f);
            // It bobs at whoever comes near, to judge how far off they are.
            owlBob = Mathf.MoveTowards(owlBob, there && far < 3f && owlCalm < 0.1f ? 1f : 0f, dt);
            var bob = owlBob * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(clock * 1.1f)), 6f) * Mathf.Sin(clock * 7f);
            owlHead.localPosition = V(0f, 0.180f + 0.018f * bob, 0.004f);
            owlHead.localRotation = Quaternion.Euler(there && far < 3f ? -14f : 0f, owlTurn, 12f * bob + 9f * owlCalm * Mathf.Sin(clock * 0.8f));
            var shut = Mathf.Max(owlCalm * 1.1f, Mathf.Repeat(clock, 4.3f) < 0.16f ? 1f : 0f);
            owlLids.localScale = V(1f, Mathf.Max(0.02f, Mathf.Lerp(owlLids.localScale.y, Mathf.Clamp01(shut), dt > 0f ? 1f - Mathf.Exp(-dt * 14f) : 1f)), 1f);
            // Open, they are gone: pressed flat they were a line over each eye, like a drawn brow.
            if (owlLids.childCount > 0) owlLids.GetChild(0).gameObject.SetActive(owlLids.localScale.y > 0.06f);
            owlCall -= dt;
            if (owlCall > 0f || ctx.play == null) return;
            owlCall = Chance(16f, 38f);
            var c = Clip("owl-" + chance.Next(4));
            if (c != null) ctx.play(c, owl.position, 0.5f, Chance(1.18f, 1.30f), 3f);
        }

        // ---- fireflies ----

        sealed class Spark { public Transform at; public Vector3 home, now, speed; public float seed; public int hand = -1; }
        readonly List<Spark> sparks = new List<Spark>();
        /// For a test: how many sit on a hand.
        public int Landed { get; private set; }
        public Vector3 SparkAt(int i) => sparks[i].at.position;

        void MakeSpark(int i)
        {
            float z = Mathf.Lerp(-28f, 34f, Hash(i, 1, 96)), x = i % 3 == 2 ? Edge(z, 1f, Mathf.Lerp(0.4f, 4f, Hash(i, 2, 96))) : Edge(z, -1f, Mathf.Lerp(-0.6f, 3.2f, Hash(i, 2, 96)));
            var s = new Spark { seed = Hash(i, 3, 96) * 40f, home = V(x, Land(x, z) + Mathf.Lerp(0.6f, 2.3f, Hash(i, 4, 96)), z) };
            s.now = s.home;
            s.at = Pivot(living, "Firefly", s.home);
            Made("Firefly", Vector3.zero, m => { m.Ball("nr-firefly", Vector3.zero, V(0.011f, 0.011f, 0.017f), i, 0f, false, 6, 9); m.Ball("nr-iron", V(0f, 0.003f, 0.020f), V(0.007f, 0.006f, 0.012f), 0, 0f, false, 4, 7); }, s.at);
            sparks.Add(s);
        }

        void Glow(ArtContext ctx, bool there)
        {
            var dt = ctx.deltaTime;
            Landed = 0;
            var hands = new[] { 0, 0 };
            for (var i = 0; i < sparks.Count; i++)
            {
                var s = sparks[i];
                var t = clock * 0.35f + s.seed;
                var goal = s.home + V(1.4f * Mathf.Sin(t) + 0.5f * Mathf.Sin(t * 2.7f), 0.45f * Mathf.Sin(t * 1.3f + s.seed), 1.4f * Mathf.Cos(t * 0.83f) + 0.4f * Mathf.Sin(t * 3.1f));
                var to = -1;
                if (there && ArtTouch.Offered(ctx, s.at.position, 1.7f, out var hand))
                {
                    to = (hand - ctx.left.position).sqrMagnitude < (hand - ctx.right.position).sqrMagnitude ? 0 : 1;
                    // A handful at most, spread over the palm.
                    if (hands[to] >= 5) to = -1;
                    else
                    {
                        var n = hands[to]++;
                        goal = root.InverseTransformPoint(hand + V(Mathf.Cos(n * 1.256f) * 0.035f, 0.045f, Mathf.Sin(n * 1.256f) * 0.035f));
                    }
                }
                if (to >= 0)
                {
                    s.now = Vector3.MoveTowards(s.now, goal, dt * 0.75f);
                    if ((s.now - goal).sqrMagnitude < 0.0009f)
                    {
                        Landed++;
                        if (s.hand < 0) ctx.feel?.Invoke(to, 0.12f, 0.03f);
                        s.hand = to;
                    }
                }
                else
                {
                    s.hand = -1;
                    s.now = Vector3.Lerp(s.now, goal, 1f - Mathf.Exp(-dt * 0.9f));
                }
                var way = goal - s.at.localPosition;
                s.at.localPosition = s.now;
                if (to < 0 && way.sqrMagnitude > 1e-4f) s.at.localRotation = Quaternion.LookRotation(way);
                // Each has a rhythm of its own; on a hand they all glow longer.
                var beat = Mathf.Repeat(clock * 0.62f + s.seed, 1f);
                s.at.localScale = Vector3.one * Mathf.Lerp(0.30f, 1.25f, Smooth(0f, 0.10f, beat) * Smooth(to >= 0 ? 0.95f : 0.55f, 0.20f, beat));
            }
        }

        // ---- everything that moves ----

        /// They come from the inn, tools on their shoulders, and go on past the bank.
        static readonly Vector2[] Home = { W(2.35f, -8.4f), W(0.6f, -11.6f), W(-2.1f, -15.8f), W(-3.2f, -20.5f), W(-2.2f, -26f), W(0.2f, -30.5f) };

        protected override IEnumerable<string> Live(ArtScene s)
        {
            MakeSky();
            yield return "moon";
            var beside = System.Array.ConvertAll(Home, p => p + W(-0.64f, 0.10f));
            MakeWalker(0, false, false, beside, 0.72f);
            Shoulder(walkers[0], 0);
            yield return "walker";
            MakeWalker(3, false, false, Home, 0.72f);
            Shoulder(walkers[1], 1);
            foreach (var w in walkers)
            {
                w.pause = 24f;
                w.me.shoulder = touch.Add("walker", w.me.top, V(-0.17f, 0.44f, 0f), V(0.17f, 0.44f, 0f), 0.09f);
            }
            yield return "walker";
            foreach (var one in MakeCart()) yield return one;
            yield return "cart";
            MakeOwl();
            yield return "owl";
            for (var i = 0; i < (ArtLevel.Light ? 16 : 34); i++)
            {
                MakeSpark(i);
                yield return "fireflies";
            }
        }

        /// What each carries home: a spade over one shoulder, a stick in the other's hand.
        void Shoulder(Walker w, int which)
        {
            var top = w.me.top;
            Made("Tool", Vector3.zero, m =>
            {
                if (which == 0)
                {
                    m.Limb("nr-wood", V(0.235f, 0.02f, 0.13f), V(0.150f, 0.86f, -0.46f), 0.016f, 0.015f, Vector3.zero, 7);
                    m.Loft("nr-iron", new[] { V(0.153f, 0.83f, -0.44f), V(0.147f, 0.92f, -0.50f), V(0.140f, 1.06f, -0.60f) }, new[] { W(0.03f, 0.012f), W(0.085f, 0.012f), W(0.070f, 0.008f) }, Vector3.right, 9, 3);
                }
                else m.Limb("nr-wood", V(0.235f, -0.10f, 0.06f), V(0.27f, -0.93f, 0.17f), 0.013f, 0.011f, Vector3.zero, 7);
            }, top);
        }

        protected override IEnumerable<System.Action> First(ArtContext none, Vector3 head)
        {
            yield return () => Shine(0f, head);
            yield return () => Drive(none, false);
            yield return () => { foreach (var s in sitters) Heed(s, 0f, 2.6f); };
            yield return () => { foreach (var w in walkers) Go(w, 0f); };
            yield return () => Watch(none, false);
            yield return () => Glow(none, false);
        }

        protected override void Moment(ArtContext ctx, bool there, Vector3 head)
        {
            var dt = ctx.deltaTime;
            Shine(dt, head);
            if (there) Rustle(ctx);
            Drive(ctx, there);
            foreach (var s in sitters) Heed(s, dt, 2.6f);
            foreach (var w in walkers)
            {
                Go(w, dt);
                w.me.place = V(w.where.x, 0f, w.where.y);
                Heed(w.me, dt, 2.8f);
            }
            Watch(ctx, there);
            Glow(ctx, there);
            Vector3 mid = (cart.localPosition + horse.at.localPosition) * 0.5f, two = (V(walkers[0].where.x, 0f, walkers[0].where.y) + V(walkers[1].where.x, 0f, walkers[1].where.y)) * 0.5f;
            Blob(0, mid + Vector3.up * 0.3f, 1.05f);
            Blob(1, V(two.x, Land(two.x, two.z) + 0.2f, two.z), 0.46f);
            if (there) Hear(ctx);
        }

        public Vector3 WalkerAt(int i) => V(walkers[i].where.x, Land(walkers[i].where.x, walkers[i].where.y), walkers[i].where.y);
        public float WalkerSees(int i) => walkers[i].me.met;

        public override bool Follow(string element, out Vector3 at)
        {
            at = default;
            if (walkers.Count < 2 || horse == null || owl == null) return false;
            switch (element)
            {
                case "walkers": at = (WalkerAt(0) + WalkerAt(1)) * 0.5f + Vector3.up * 1.3f; return true;
                case "cart": at = cart.localPosition + Vector3.up * 1.9f; return true;
                case "horse": at = horse.at.localPosition + Vector3.up * 1.5f; return true;
                case "fireflies": at = sparks.Count > 0 ? sparks[0].at.localPosition : default; return sparks.Count > 0;
                case "moon": at = hung_.localPosition + Moon * MoonFar; return true;
                case "owl": at = owl.localPosition + Vector3.up * 0.15f; return true;
                case "star": at = hung_.localPosition + Star * MoonFar; return true;
                case "small-star": at = hung_.localPosition + Small * MoonFar; return true;
                default: return false;
            }
        }

        protected override void Gone()
        {
            sitters.Clear();
            walkers.Clear();
            sparks.Clear();
            inWay.Clear();
            horse = null;
            cart = owl = owlHead = owlLids = hung_ = earthlight = heart = little = wheelLeft = wheelRight = null;
            moonSeen = starSeen = pace = rolled = gait = owlCalm = owlBob = owlTurn = 0f;
        }

        // ---- what is heard ----

        protected override IEnumerable<string> Voices()
        {
            foreach (var one in new[] { "air", "crickets", "trees", "wheat", "owl-0", "owl-1", "owl-2", "owl-3", "horse-0", "horse-1", "horse-2", "coat-0", "coat-1", "coat-2", "coat-3" }) yield return one;
            for (var i = 0; i < 8; i++) foreach (var one in new[] { "path-", "grass-", "stone-" }) yield return one + i;
        }

        AudioSource wind, night, tree, canes;
        bool listening;

        void Hear(ArtContext ctx)
        {
            if (ctx.loop == null || ctx.play == null) return;
            var dt = ctx.deltaTime;
            if (!listening)
            {
                listening = true;
                wind = Begin(ctx, "air", null, 0f);
                night = Begin(ctx, "crickets", V(12f, 1.2f, -4f), 6f);
                tree = Begin(ctx, "trees", V(CypressAt.x, 9f, CypressAt.z), 5f);
                canes = Begin(ctx, "wheat", V(-8f, 2f, -6f), 3f);
                Shod(Clips("path", 8), Clips("grass", 8));
            }
            // The canes are heard from wherever they stand nearest.
            if (canes != null)
            {
                var z = Mathf.Clamp(feet.z, -30f, 44f);
                var x = Mathf.Min(feet.x, Edge(z, -1f, 2.2f));
                canes.transform.localPosition = Vector3.Lerp(canes.transform.localPosition, V(x, Land(x, z) + 1.2f, z), 1f - Mathf.Exp(-dt * 2f));
            }
            var under = ctx.reading ? 0.45f : 1f;
            var blows = Blowing(ctx, under);
            Lean(wind, (0.16f * ArtBreeze.Calm + 0.08f * blows) * under, 2f, dt);
            Lean(night, 0.28f * (1f - 0.25f * blows) * under, 2f, dt);
            Lean(tree, (0.42f * ArtBreeze.Calm + 0.35f * blows) * under, 2f, dt);
            Lean(canes, (0.46f * ArtBreeze.Calm + 0.30f * blows) * under, 2f, dt);
            Step(ctx);
        }

        protected override void Hushed()
        {
            wind = night = tree = canes = null;
            listening = false;
        }
    }
}
