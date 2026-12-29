using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Art
{
    /// What moves in the walled field: the pale rings of the sky around the sun, swifts, bees at the white flowers, and the wind in
    /// the wheat.
    public sealed partial class RisingSun
    {
        // ---- the sky ----

        static readonly string[] Skies = { "#a6c49c", "#bed29a", "#d0da9c", "#dee0a4", "#e8e8b4", "#f4f2d0" };

        protected override void Sky()
        {
            Shader.SetGlobalTexture("_ArtStrokes", Resources.Load<Texture2D>(ArtMaterials.Strokes));
            Shader.SetGlobalVectorArray("_HouseBlue", Pigments(Skies));
            Shader.SetGlobalVector("_ArtMoonDir", root.TransformDirection(light));
            Shader.SetGlobalVector("_ArtMoonColor", new Color(1.0f, 0.96f, 0.80f).linear);
            Shader.SetGlobalVector("_ArtAir", new Color(0.50f, 0.56f, 0.52f).linear);
            var mist = ArtMaterials.Hex("#b4bca4").linear;
            Shader.SetGlobalVector("_ArtMist", new Vector4(mist.r, mist.g, mist.b, 0.0008f));
            ArtBreeze.Blow(root, 0.9f, 0.3f, 0.36f);
            // Shade here is lilac: the whole wall is.
            var shade = new Color(0.80f, 0.86f, 0.92f).linear;
            Shader.SetGlobalVector("_ArtDusk", new Vector4(shade.r, shade.g, shade.b, 1f));
        }

        /// The middle of the sun, and how wide its ring is, in radians.
        static readonly Vector3 Sun_ = Through(183f, 57f);
        const float Ring = 0.0355f;

        /// How far off a stroke may hang there, so that nothing of the hills stands behind one.
        static float Clear(float up) => Mathf.Lerp(900f, 160f, Smooth(0.05f, 0.45f, up));

        /// Rings around the sun, wide and pale; away from it the strokes lie level, and the yellow turns green toward the top.
        protected override void Heaven(ArtHung m)
        {
            var tones = Pigments(Skies);
            Vector3 Tone(float t) { t = Mathf.Clamp(t, 0f, 0.9999f) * 5f; var i = (int)t; return Vector4.Lerp(tones[i], tones[i + 1], t - i); }
            Vector3 C(string hex) { var c = ArtMaterials.Hex(hex).linear; return V(c.r, c.g, c.b); }
            Vector3 ochre = C("#c2b044"), lemon = C("#e6dc6c"), white = C("#fbf9e2"), leaf = C("#c0d08c");
            var many = ArtLevel.Light ? 7000 : 24000;
            for (var k = 0; k < many && !m.gone; k++)
            {
                float up, a;
                if (k % 3 == 0) { up = Mathf.Sin(Mathf.Lerp(-0.02f, 0.40f, Hash(k, 12, 91))); a = Mathf.PI * 0.5f - Mathf.Lerp(-0.62f, 0.5f, Hash(k, 13, 91)); }
                else { up = Mathf.Lerp(-0.01f, 0.998f, (k + 0.5f) / many); a = k * 2.3999632f + Hash(k, 3, 91) * 0.8f; }
                var r = Mathf.Sqrt(Mathf.Max(0f, 1f - up * up));
                var way = V(Mathf.Cos(a) * r, up, Mathf.Sin(a) * r);
                float off = Mathf.Acos(Mathf.Clamp(Vector3.Dot(way, Sun_), -1f, 1f)), two = Hash(k, 2, 91), one = Hash(k, 1, 91) - 0.5f;
                // The disc and its ring are laid apart.
                if (off < Ring * 1.12f) continue;
                var level = Vector3.Cross(way, Vector3.ProjectOnPlane(Vector3.Lerp(Vector3.up, Vector3.forward, Smooth(0.90f, 0.99f, up)), way).normalized);
                var near = off / 0.115f;
                var about = Vector3.Cross(way, Sun_).normalized;
                // Both the same way round, or the two would cancel and leave strokes that point at the sun.
                if (Vector3.Dot(about, level) < 0f) about = -about;
                var run = level * 0.35f + about / (0.05f + near * near * near);
                if (Vector3.Dot(run, level) < 0f && near > 1.6f) run = -run;
                run = Vector3.ProjectOnPlane(run.normalized + Vector3.Cross(way, run.normalized) * ((Hash(k, 4, 91) - 0.5f) * 0.30f), way).normalized;
                var c = Tone(0.74f - 0.60f * Smooth(0.05f, 0.80f, up) + 0.34f * Mathf.Exp(-off / 0.12f) + one * 0.44f);
                if (off < Ring * 2.4f) c = two < 0.07f ? ochre : two < 0.36f ? lemon : two < 0.62f ? white : c;
                else if (two < 0.10f) c = white;
                else if (two < 0.18f) c = leaf;
                float longest = near < 1.5f ? Mathf.Clamp(off * 0.6f, 0.012f, 0.036f) : 0.040f, longer = Mathf.Lerp(0.5f, 1f, Hash(k, 7, 91)) * longest, wide = Mathf.Lerp(0.0024f, 0.0048f, Hash(k, 8, 91)) * (off < 0.12f ? 0.75f : 1f);
                var deep = Mathf.Min(Clear(up), Mathf.Lerp(620f, 900f, Hash(k, 6, 91)));
                if (up < 0.14f) deep = Mathf.Lerp(760f, 900f, Hash(k, 6, 91));
                m.Put(way, V(deep, Hash(k, 9, 91), near < 1.5f ? -longer * 0.5f / Mathf.Max(off, 0.02f) : (Hash(k, 10, 91) - 0.5f) * 0.12f), new Vector4(run.x, run.y, run.z, Hash(k, 11, 91) * 0.999f), wide, longer, new Vector4(c.x, c.y, c.z, 1f));
            }
        }

        Transform sun;
        const float SunFar = 740f;

        /// Pale as the sky it stands in, with a ring of darker yellow drawn round it twice.
        void MakeSun()
        {
            sun = Pivot(living, "Sun", PainterEyes + Sun_ * SunFar);
            sun.localRotation = Quaternion.LookRotation(-Sun_);
            Made("Disc", Vector3.zero, m => m.Grid("rs-sun", 40, 6, (u, v) => V(Mathf.Cos(u * 6.28319f) * v, Mathf.Sin(u * 6.28319f) * v, 0f) * (Ring * SunFar), (u, v) => new Vector2(u * 8f, v * 2f), p => Vector3.forward), sun);
            Made("Ring", Vector3.zero, m =>
            {
                for (var band = 0; band < 4; band++)
                    for (var k = 0; k < 30; k++)
                    {
                        int b = band, n = k;
                        float from = k / 30f * 6.28319f + b * 0.7f, longer = 0.20f + 0.14f * Hash(k, b, 95), at = new[] { 0.92f, 1.0f, 1.07f, 1.22f }[b], wide = b == 3 ? 0.018f : 0.027f;
                        if (b == 3 && Hash(k, b, 96) < 0.35f) continue;
                        m.Grid(b == 1 || Hash(k, b, 97) < 0.4f ? "rs-sunring" : "rs-sunpale", 6, 2, (u, v) =>
                        {
                            float t = from + longer * u, r = (at + (v - 0.5f) * 2f * wide * Mathf.Sin(Mathf.Lerp(0.5f, 2.64f, u))) * Ring * SunFar;
                            return V(Mathf.Cos(t) * r, Mathf.Sin(t) * r, 1.5f + b * 0.8f + 1.2f * Mathf.Sin(v * Mathf.PI));
                        }, (u, v) => new Vector2(u * 1.4f + n, v * 0.4f), p => Vector3.forward, (u, v) => new Vector4((Hash(n, b, 98) - 0.5f) * 0.5f, 0f, 0f, 0f));
                    }
            }, sun);
        }

        // ---- swifts ----

        sealed class Swift { public Transform at, left, right; public float seed, wide, high, pace; public Vector3 where; }
        readonly List<Swift> swifts = new List<Swift>();

        void MakeSwift(int i)
        {
            var s = new Swift { seed = i * 0.83f, wide = 13f + 6f * Hash(i, 1, 40), high = 13f + 7f * Hash(i, 2, 40), pace = 0.36f + 0.14f * Hash(i, 3, 40), at = Pivot(living, "Swift", V(4f, 16f, 20f)) };
            Later("Body", Vector3.zero, m => m.Loft("rs-swift", new[] { V(0f, 0f, -0.10f), V(0f, 0.004f, -0.03f), V(0f, 0.006f, 0.04f), V(0f, 0f, 0.085f) }, new[] { W(0.010f, 0.005f), W(0.022f, 0.018f), W(0.021f, 0.019f), W(0.004f, 0.004f) }, Vector3.forward, 10, 3), s.at);
            Transform Wing(float side)
            {
                var p = Pivot(s.at, "Wing", V(side * 0.012f, 0.008f, 0.02f));
                Later("Wing", Vector3.zero, m => m.Grid("rs-swift", 5, 2, (u, v) => V(side * 0.20f * u, 0.01f * Mathf.Sin(u * 3f), 0.02f + 0.03f * Mathf.Sin(u * 2.2f) - 0.13f * u * u - v * 0.055f * (1f - u * 0.92f)), (u, v) => new Vector2(u * 0.3f, v * 0.1f), q => Vector3.up), p);
                return p;
            }
            s.left = Wing(-1f);
            s.right = Wing(1f);
            swifts.Add(s);
        }

        void Fly(Swift s)
        {
            float t = clock * s.pace + s.seed * 2.4f;
            var to = V(6f + (s.wide + 5f * Mathf.Sin(t * 0.37f)) * Mathf.Cos(t) * 1.3f, s.high + 2.6f * Mathf.Sin(t * 1.7f + s.seed), 24f + s.wide * Mathf.Sin(t) * 1.4f + 4f * Mathf.Sin(t * 0.61f));
            var went = to - s.where;
            s.at.localPosition = to;
            if (went.sqrMagnitude > 1e-6f) s.at.localRotation = Quaternion.LookRotation(went) * Quaternion.Euler(0f, 0f, 38f);
            s.where = to;
            var beat = 34f * Mathf.Sin(clock * 34f + s.seed) * Smooth(0.1f, 0.5f, Mathf.Sin(clock * 1.3f + s.seed * 3f));
            s.left.localRotation = Quaternion.Euler(0f, 0f, -beat);
            s.right.localRotation = Quaternion.Euler(0f, 0f, beat);
        }

        // ---- bees ----

        sealed class Bee { public Transform at; public Vector3 home, now; public float seed; }
        readonly List<Bee> bees = new List<Bee>();

        void MakeBee(int i)
        {
            var c = White[i % White.Length];
            var home = Under(c.x, c.y) + V(0f, 0.86f, 0f);
            var b = new Bee { seed = i * 1.9f, home = home, now = home, at = Pivot(living, "Bee", home) };
            Later("Bee", Vector3.zero, m =>
            {
                m.Ball("rs-bee", V(0f, 0f, -0.005f), V(0.0055f, 0.0055f, 0.009f), i, 0f, false, 6, 9);
                m.Ball("rs-line", V(0f, 0f, 0.006f), V(0.005f, 0.005f, 0.005f), i, 0f, false, 5, 7);
                foreach (var side in new[] { -1f, 1f }) m.Sheet("rs-white", V(0f, 0.005f, 0.004f), V(side * 0.011f, 0.009f, 0.004f), V(side * 0.012f, 0.009f, -0.006f), V(0f, 0.005f, -0.004f));
            }, b.at);
            bees.Add(b);
        }

        /// From flower head to flower head, with a rest on each.
        void Hum(Bee b, float dt)
        {
            float t = clock * 0.45f + b.seed, rest = Smooth(0.35f, 0.8f, Mathf.Sin(t * 1.3f));
            var goal = b.home + V(0.34f * Mathf.Sin(t) + 0.12f * Mathf.Sin(t * 3.7f), 0.10f * Mathf.Sin(t * 2.1f) + 0.05f, 0.34f * Mathf.Cos(t * 0.83f)) + V(Mathf.Sin(clock * 19f + b.seed), Mathf.Sin(clock * 23f), Mathf.Cos(clock * 17f)) * (0.008f * (1f - rest));
            var way = goal - b.now;
            b.now = Vector3.Lerp(b.now, goal, 1f - Mathf.Exp(-dt * Mathf.Lerp(3.5f, 0.2f, rest)));
            b.at.localPosition = b.now;
            if (way.sqrMagnitude > 1e-5f) b.at.localRotation = Quaternion.Slerp(b.at.localRotation, Quaternion.LookRotation(V(way.x, way.y * 0.4f, way.z)), 1f - Mathf.Exp(-dt * 6f));
        }

        // ---- everything that moves ----

        protected override IEnumerable<string> Live(ArtScene s)
        {
            MakeSun();
            yield return "sun";
            for (var i = 0; i < 9; i++)
            {
                MakeSwift(i);
                if (i % 3 == 2) yield return "swifts";
            }
            for (var i = 0; i < 12; i++) MakeBee(i);
            yield return "bees";
            MakeGate();
            yield return "gate";
            MakeHare();
            yield return "hare";
            for (var i = 0; i < 6; i++) MakeSnail(i);
            yield return "snails";
        }

        protected override void Moment(ArtContext ctx, bool there, Vector3 head)
        {
            var dt = ctx.deltaTime;
            if (there) Rustle(ctx);
            foreach (var s in swifts) Fly(s);
            foreach (var b in bees) Hum(b, dt);
            Company(ctx, there);
            if (there) Hear(ctx);
        }

        public override bool Follow(string element, out Vector3 at)
        {
            at = default;
            if (sun == null || hare == null) return false;
            switch (element)
            {
                case "sun": at = sun.localPosition; return true;
                case "swifts": at = swifts.Count > 0 ? swifts[0].at.localPosition : default; return swifts.Count > 0;
                case "hare": at = hareNow + Vector3.up * 0.2f; return true;
                case "snails": at = snails.Count > 0 ? snails[0].at.localPosition : default; return snails.Count > 0;
                case "bees": at = bees.Count > 0 ? bees[0].at.localPosition : default; return bees.Count > 0;
                default: return false;
            }
        }

        protected override void Gone()
        {
            swifts.Clear();
            bees.Clear();
            snails.Clear();
            gate = hare = null;
            inWay.Clear();
            sun = null;
        }

        // ---- what is heard ----

        protected override IEnumerable<string> Voices()
        {
            foreach (var one in new[] { "air", "trees", "wheat", "swift-0", "swift-1", "swift-2", "hinge-0", "hinge-1" }) yield return one;
            for (var i = 0; i < 4; i++) yield return "coat-" + i;
            for (var i = 0; i < 8; i++) foreach (var one in new[] { "path-", "grass-", "stone-" }) yield return one + i;
        }

        AudioSource wind, grove, field_;
        bool listening;
        float nextCry = 5f;

        void Hear(ArtContext ctx)
        {
            if (ctx.loop == null || ctx.play == null) return;
            var dt = ctx.deltaTime;
            if (!listening)
            {
                listening = true;
                wind = Begin(ctx, "air", null, 0f);
                grove = Begin(ctx, "trees", V(4f, 5f, 54f), 8f);
                field_ = Begin(ctx, "wheat", V(4f, 1.5f, 8f), 3f);
                Shod(Clips("stone", 8), Clips("grass", 8));
            }
            // The wheat is heard from where it stands nearest.
            if (field_ != null)
            {
                float z = Mathf.Clamp(feet.z, 1.6f, Far - 1f), x = Mathf.Clamp(feet.x, LeftAt(z) + 1f, East - 1f);
                field_.transform.localPosition = Vector3.Lerp(field_.transform.localPosition, V(x, Land(x, z) + 0.6f, z), 1f - Mathf.Exp(-dt * 2f));
            }
            var under = ctx.reading ? 0.45f : 1f;
            var blows = Blowing(ctx, under);
            Lean(wind, (0.16f * ArtBreeze.Calm + 0.08f * blows) * under, 2f, dt);
            Lean(grove, (0.40f * ArtBreeze.Calm + 0.30f * blows) * under, 2f, dt);
            Lean(field_, (0.42f * ArtBreeze.Calm + 0.30f * blows) * under, 2f, dt);
            nextCry -= dt;
            if (nextCry <= 0f && swifts.Count > 0)
            {
                nextCry = Chance(7f, 16f);
                var c = Clip("swift-" + chance.Next(3));
                if (c != null) ctx.play(c, swifts[chance.Next(swifts.Count)].at.position, 0.26f * under, Chance(0.92f, 1.08f), 5f);
            }
            Step(ctx);
        }

        protected override void Hushed()
        {
            wind = grove = field_ = null;
            listening = false;
        }
    }
}
