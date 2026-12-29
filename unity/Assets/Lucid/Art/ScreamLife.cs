using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Art
{
    /// Who is on the road and what happens there. The figure at the rail goes, stroke by stroke, as someone comes to stand
    /// where it stood. The two friends walk on and never turn around. Now and then, and whenever someone covers both ears
    /// as the figure does, the scream comes over the water.
    public sealed partial class Scream
    {
        static readonly int FadeId = Shader.PropertyToID("_Fade");
        const float Lasts = 15f, Peak = 7.4f;

        sealed class Gull
        {
            public Transform at, left, right;
            public Vector3 where, speed, around, perch;
            public float high, wide, turn, way, flap, spread, until, bank, seed;
            public int state;                 // 0 on the rail, 1 in the air, 2 coming down
        }

        sealed class Boat { public Transform at; public Vector3 where; public float yaw, seed; }

        readonly List<Gull> gulls = new List<Gull>();
        readonly List<Boat> boats = new List<Boat>();
        readonly Transform[] friends = new Transform[2];
        readonly Vector3[] friendAt = new Vector3[2];
        Transform figure;
        Renderer[] figureParts;
        MaterialPropertyBlock block;
        Vector3 figureAt;
        float faded = -1f, ahead, friendPace, stride2;
        System.Action<int, float, float> feel;

        // The scream: how long it has gone on (below 0: it is quiet), and when it may come next.
        float creak, cry = -1f, cryNext = 50f, covered, stood, buzz, cryLevel;
        int cries;
        ArtTouch.Soft rail;
        float hum;
        /// How strongly the rail hums in the hand that lies on it.
        public float Hum => hum;
        static readonly Vector3 From = new Vector3(-1250f, 0f, -180f);

        /// How strong the scream is where the person stands, 0 to 1, and how many there have been.
        public float CryLevel => cryLevel;
        public int Cries => cries;
        public float FigureGone => Mathf.Max(0f, faded);
        public Vector3 Friend => friendAt[0];
        public float EarsCovered => covered;
        /// Brings the scream on, for a picture or a test.
        public void Call() { if (cry < 0f) { cry = 0f; cries++; } }

        public override bool Follow(string element, out Vector3 at)
        {
            at = default;
            if (!here) return false;
            if (element == "friends") at = friendAt[0] + Vector3.up * 1.3f;
            else if (element == "gulls" && gulls.Count > 0) at = gulls[0].where + Vector3.up * 0.1f;
            else return false;
            return true;
        }

        protected override IEnumerable<string> Live(ArtScene s)
        {
            block = new MaterialPropertyBlock();
            figureAt = On(figureS, figureD);
            foreach (var _ in MakeFigure()) yield return "figure";
            for (var i = 0; i < 2; i++) MakeFriend(i);
            yield return "friends";
            for (var i = 0; i < 11; i++)
            {
                MakeGull(i);
                yield return "gull";
            }
            MakeBoat(Bearing(s.Layout("boats_far"), -15.5f, water), 40f, 0);
            MakeBoat(Bearing(s.Layout("boats_far") * 1.04f, -9.5f, water), 65f, 1);
            var beside = Spot(jettyS, Shore(jettyS) + jettyLong * 0.55f) + Way(jettyS, out var o) * 2.3f;
            MakeBoat(new Vector3(beside.x, water, beside.y), Mathf.Atan2(o.x, o.y) * Mathf.Rad2Deg, 2);
            yield return "boats";
            loose = new ArtLoose(at =>
            {
                var there = root.InverseTransformPoint(at);
                return root.TransformPoint(new Vector3(there.x, Ground(there.x, there.z), there.z)).y;
            });
            var random = new System.Random(12);
            float R(float from, float to) => Mathf.Lerp(from, to, (float)random.NextDouble());
            for (var i = 0; i < 9; i++)
            {
                float r = R(0.04f, 0.065f), along = i < 5 ? R(-4f, 5f) : R(-30f, 30f), side = i % 2 == 0 ? R(-2.7f, -2.1f) : R(2.1f, 2.5f);
                var n = i;
                var stone = Made("Stone", On(along, side, r * 0.62f), m => m.Ball("mu-stone", Vector3.zero, new Vector3(r, r * 0.62f, r * 0.85f), 40 + n, 0.3f, false, 7, 11, new Vector2(r * 6f, r * 2f)));
                loose.Add("stone-" + i, stone, 0.35f, new Vector3(r * 1.6f, r, r * 1.4f), Vector3.zero);
            }
            loose.Taken = (thing, hand) => feel?.Invoke(hand, 0.4f, 0.05f);
            loose.Knocked = (thing, at, hard) => Scare(root.InverseTransformPoint(at), 5f + hard);
            // The rail beside him, as far as it runs straight.
            rail = touch.Add("rail", living, On(GateTo + 0.1f, RailAt, 1.10f), On(Straight, RailAt, 1.10f), 0.06f);
            yield return "stones";
        }

        void Vanish()
        {
            gulls.Clear();
            boats.Clear();
            figure = null;
            figureParts = null;
            friends[0] = friends[1] = null;
            feel = null;
            cry = -1f;
            cryLevel = 0f;
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Vector2 W(float wide, float tall) => new Vector2(wide, tall);

        // ---- the figure ----

        /// It stands as it does on the canvas: a dark robe that bends like the land, a face like a pear, hands flat
        /// against it. It faces along z, which is toward whoever comes up the road.
        IEnumerable<string> MakeFigure()
        {
            var start = scene.Start().Position;
            var toward = start - figureAt;
            figure = Pivot(living, "Figure", figureAt);
            figure.localRotation = Quaternion.Euler(0f, Mathf.Atan2(toward.x, toward.z) * Mathf.Rad2Deg, 0f);
            Made("Robe", Vector3.zero, m =>
            {
                // From the ground up, leaning one way at the hips and the other at the shoulders.
                m.Loft("mu-figure",
                    new[] { V(-0.10f, -0.02f, 0f), V(-0.09f, 0.12f, 0f), V(-0.05f, 0.42f, 0.01f), V(0.03f, 0.72f, 0.02f), V(0.05f, 0.96f, 0.01f), V(0.02f, 1.18f, 0f), V(0f, 1.32f, 0f), V(0f, 1.385f, 0.01f) },
                    new[] { W(0.20f, 0.17f), W(0.195f, 0.165f), W(0.17f, 0.14f), W(0.15f, 0.12f), W(0.165f, 0.12f), W(0.19f, 0.115f), W(0.12f, 0.09f), W(0.05f, 0.05f) },
                    Vector3.up, 20, 4);
                for (var side = -1; side <= 1; side += 2)
                {
                    // Sleeves: down from the shoulder to an elbow held out, and up again to the cheek.
                    m.Loft("mu-figure",
                        new[] { V(side * 0.13f, 1.25f, 0f), V(side * 0.22f, 1.14f, 0.03f), V(side * 0.255f, 1.02f, 0.07f), V(side * 0.235f, 0.99f, 0.10f) },
                        new[] { W(0.075f, 0.075f), W(0.075f, 0.07f), W(0.07f, 0.065f), W(0.02f, 0.02f) }, V(side * 0.4f, -1f, 0.2f), 10, 4);
                    m.Loft("mu-figure",
                        new[] { V(side * 0.262f, 0.97f, 0.075f), V(side * 0.248f, 1.06f, 0.10f), V(side * 0.190f, 1.18f, 0.112f), V(side * 0.132f, 1.275f, 0.104f), V(side * 0.126f, 1.285f, 0.103f) },
                        new[] { W(0.035f, 0.035f), W(0.064f, 0.060f), W(0.056f, 0.052f), W(0.044f, 0.042f), W(0.020f, 0.020f) }, V(side * -0.3f, 1f, 0.1f), 10, 4);
                }
            }, figure);
            yield return "robe";
            Made("Head", Vector3.zero, m =>
            {
                for (var side = -1; side <= 1; side += 2)
                {
                    // Hands: long and flat, from the collar up the cheek, the fingers closed over the temple.
                    m.Tone = new Vector4(0.10f, 0f, 0f, 0f);
                    m.Loft("mu-palm",
                        new[] { V(side * 0.125f, 1.25f, 0.100f), V(side * 0.116f, 1.33f, 0.098f), V(side * 0.118f, 1.41f, 0.088f), V(side * 0.134f, 1.49f, 0.070f), V(side * 0.151f, 1.56f, 0.052f), V(side * 0.156f, 1.60f, 0.044f) },
                        new[] { W(0.026f, 0.026f), W(0.024f, 0.030f), W(0.022f, 0.043f), W(0.019f, 0.052f), W(0.016f, 0.053f), W(0.013f, 0.050f) }, V(side * 0.1f, 1f, -0.15f), 12, 4);
                    for (var f = 0; f < 4; f++)
                    {
                        var z = 0.084f - f * 0.026f;
                        m.Limb("mu-palm", V(side * 0.154f, 1.575f, z), V(side * (0.143f - 0.004f * f), 1.672f + (f == 1 || f == 2 ? 0.020f : f == 3 ? -0.012f : 0f), z - 0.024f), 0.0145f, 0.0105f, V(side * 0.010f, 0f, 0f), 8);
                    }
                    m.Tone = Vector4.zero;
                }
                // Neck, and the head: a great round skull that narrows to a long jaw, as large as he painted it.
                m.Limb("mu-skin", V(0f, 1.27f, 0.01f), V(0f, 1.42f, 0.025f), 0.052f, 0.050f, Vector3.zero, 12);
                m.Loft("mu-skin",
                    new[] { V(0f, 1.334f, 0.050f), V(0f, 1.350f, 0.050f), V(0f, 1.390f, 0.045f), V(0f, 1.440f, 0.038f), V(0f, 1.500f, 0.026f), V(0f, 1.560f, 0.010f), V(0f, 1.620f, 0f), V(0f, 1.675f, 0f), V(0f, 1.712f, 0f), V(0f, 1.731f, 0f), V(0f, 1.736f, 0f) },
                    new[] { W(0.010f, 0.010f), W(0.044f, 0.040f), W(0.066f, 0.064f), W(0.080f, 0.082f), W(0.098f, 0.102f), W(0.121f, 0.121f), W(0.133f, 0.130f), W(0.121f, 0.120f), W(0.088f, 0.088f), W(0.045f, 0.045f), W(0.004f, 0.004f) },
                    Vector3.up, 28, 5);
                void Hollow(string look, Vector3 at, Vector3 size) => m.Ball(look, at, size, 0, 0f, false, 7, 16, new Vector2(0.12f, 0.05f));
                for (var side = -1; side <= 1; side += 2)
                {
                    // A dark ring, a pale ball standing in it, and a point.
                    Hollow("mu-lip", V(side * 0.058f, 1.592f, 0.111f), V(0.031f, 0.028f, 0.010f));
                    Hollow("mu-hollow", V(side * 0.058f, 1.592f, 0.115f), V(0.024f, 0.022f, 0.009f));
                    m.Tone = new Vector4(0.16f, 0f, 0f, 0f);
                    Hollow("mu-palm", V(side * 0.058f, 1.592f, 0.117f), V(0.0205f, 0.0185f, 0.012f));
                    m.Tone = Vector4.zero;
                    Hollow("mu-hollow", V(side * 0.057f, 1.591f, 0.1275f), V(0.0050f, 0.0060f, 0.004f));
                    Hollow("mu-hollow", V(side * 0.0175f, 1.533f, 0.1275f), V(0.0052f, 0.0085f, 0.005f));
                }
                // The mouth, open, with a rim to it.
                Hollow("mu-lip", V(0f, 1.455f, 0.1165f), V(0.0290f, 0.0500f, 0.013f));
                Hollow("mu-hollow", V(0f, 1.455f, 0.1215f), V(0.0200f, 0.0400f, 0.011f));
            }, figure);
            yield return "head";
            figureParts = figure.GetComponentsInChildren<Renderer>();
        }

        void Fade(float to)
        {
            if (Mathf.Abs(to - faded) < 0.002f) return;
            faded = to;
            block.SetFloat(FadeId, to);
            foreach (var r in figureParts)
            {
                r.enabled = to < 0.995f;
                r.SetPropertyBlock(block);
            }
        }

        // ---- the friends ----

        /// Two dark coats and two hats, seen from behind. They face along z.
        void MakeFriend(int i)
        {
            friends[i] = Pivot(living, "Friend", Vector3.zero);
            var tall = i == 0 ? 1f : 0.96f;
            Later("Coat", Vector3.zero, m =>
            {
                m.Loft("mu-coat",
                    new[] { V(0f, 0.06f, 0f), V(0f, 0.30f, 0f), V(0f, 0.72f, 0f), V(0f, 1.02f, 0f), V(0f, 1.28f, -0.01f), V(0f, 1.42f, -0.01f), V(0f, 1.50f, 0f) },
                    new[] { W(0.17f, 0.14f), W(0.185f, 0.15f), W(0.175f, 0.135f), W(0.18f, 0.13f), W(0.215f, 0.13f), W(0.15f, 0.10f), W(0.055f, 0.055f) }, Vector3.up, 16, 3);
                for (var side = -1; side <= 1; side += 2)
                {
                    m.Limb("mu-coat", V(side * 0.19f, 1.36f, 0f), V(side * 0.235f, 0.80f, 0.03f), 0.065f, 0.045f, V(side * 0.03f, 0f, -0.03f), 9);
                    m.Ball("mu-skin", V(side * 0.236f, 0.755f, 0.035f), V(0.03f, 0.05f, 0.035f), 3, 0f, false, 5, 8, new Vector2(0.2f, 0.1f));
                    m.Box("mu-coat", V(side * 0.075f, 0.035f, 0.04f), new Vector3(0.09f, 0.07f, 0.25f));
                }
                m.Ball("mu-skin", V(0f, 1.60f, 0.01f), V(0.078f, 0.105f, 0.09f), 5, 0f, false, 9, 14, new Vector2(0.5f, 0.2f));
                // One wears a tall hat, the other a low one.
                var brim = 1.665f;
                m.Turned("mu-coat", V(0f, brim, 0f), i == 0
                    ? new[] { W(0.02f, -0.012f), W(0.158f, 0f), W(0.158f, 0.012f), W(0.094f, 0.016f), W(0.100f, 0.185f), W(0.001f, 0.19f) }
                    : new[] { W(0.02f, -0.012f), W(0.165f, 0f), W(0.165f, 0.012f), W(0.098f, 0.016f), W(0.092f, 0.10f), W(0.001f, 0.125f) }, 18);
            }, friends[i]);
            friends[i].localScale = Vector3.one * tall;
        }

        /// They walk on. Come after them and they go farther along; hang back and they stand and look at the water, and in
        /// the end stroll back to where he painted them.
        void Company(float dt)
        {
            Off(feet.x, feet.z, out var s, out var d);
            var home = scene.Layout("friends_along");
            var gap = home + ahead - s;
            var onRoad = Mathf.Abs(d) < 14f;
            var want = 0f;
            if (onRoad && gap < 7.6f && gap > -6f) want = ahead < 120f ? Mathf.Clamp(1.25f + (6.6f - gap) * 0.45f, 1.25f, 2.9f) : 0f;
            else if (ahead > 0.05f && (!onRoad || gap > 17f || gap < -20f)) want = -0.9f;
            friendPace = Mathf.MoveTowards(friendPace, want, dt * 1.6f);
            ahead = Mathf.Clamp(ahead + friendPace * dt, 0f, 121f);
            if (ahead <= 0f && friendPace < 0f) friendPace = 0f;
            stride2 += Mathf.Abs(friendPace) * dt;
            for (var i = 0; i < 2; i++)
            {
                float along = home + ahead + i * 1.45f, side = 1.9f - 0.42f * i;
                var way = Way(along, out var o);
                // Walking they face along the road; standing they are half turned to the fjord.
                var face = Mathf.Abs(friendPace) > 0.05f ? way * Mathf.Sign(friendPace) : (way + o * (i == 0 ? 0.35f : 0.1f)).normalized;
                var yaw = Mathf.Atan2(face.x, face.y) * Mathf.Rad2Deg;
                friendAt[i] = On(along, side);
                var step = stride2 * 4.1f + i * 1.9f;
                var walking = Mathf.Clamp01(Mathf.Abs(friendPace) / 0.9f);
                friends[i].localPosition = friendAt[i] + Vector3.up * (0.022f * walking * Mathf.Abs(Mathf.Sin(step)));
                var to = Quaternion.Euler(1.5f * walking, yaw, 1.8f * walking * Mathf.Sin(step) + 0.5f * Mathf.Sin(clock * 0.5f + i));
                friends[i].localRotation = dt > 0f ? Quaternion.Slerp(friends[i].localRotation, to, 1f - Mathf.Exp(-dt * 3f)) : to;
            }
        }

        // ---- gulls and boats ----

        void MakeGull(int i)
        {
            var g = new Gull { seed = i * 1.7f };
            g.at = Pivot(living, "Gull", Vector3.zero);
            Later("Body", Vector3.zero, m =>
            {
                string White(Vector3 p) => "mu-gull";
                // Gray over the back, white below.
                float Gray(Vector3 p) => -0.30f * Smooth(0.012f, 0.040f, p.y) * Smooth(0.13f, 0.09f, p.z);
                new ArtHide()
                    .Ball(V(0f, -0.004f, -0.010f), V(0.058f, 0.054f, 0.120f), 0.04f)
                    .Limb(V(0f, 0.000f, -0.090f), V(0f, 0.006f, -0.205f), 0.038f, 0.012f, 0.04f)
                    .Limb(V(0f, 0.006f, 0.085f), V(0f, 0.028f, 0.180f), 0.045f, 0.032f, 0.04f)
                    .Ball(V(0f, 0.033f, 0.203f), V(0.030f, 0.030f, 0.036f), 0.02f)
                    .Skin(m, 0.0125f, White, Gray).Fur(m, 420, 0.045f, 0.012f, 51, White, p => V(p.x * 2f, -0.1f, -1f), Gray, 0.05f);
                m.Limb("mu-lit", V(0f, 0.028f, 0.228f), V(0f, 0.018f, 0.285f), 0.010f, 0.003f, Vector3.zero, 5);
                for (var side = -1; side <= 1; side += 2)
                {
                    m.Ball("mu-hollow", V(side * 0.026f, 0.04f, 0.208f), V(0.004f, 0.005f, 0.005f), 0, 0f, false, 3, 6);
                    m.Limb("mu-lit", V(side * 0.02f, -0.04f, 0f), V(side * 0.02f, -0.11f, 0.015f), 0.006f, 0.004f, Vector3.zero, 5);
                }
                m.Quad("mu-gull", V(-0.03f, 0.006f, -0.15f), V(0.03f, 0.006f, -0.15f), V(0.055f, 0.002f, -0.30f), V(-0.055f, 0.002f, -0.30f), V(0f, 1f, 0f));
            }, g.at);
            Transform Wing(float side)
            {
                var pivot = Pivot(g.at, "Wing", V(side * 0.045f, 0.025f, 0.04f));
                Made("Feathers", Vector3.zero, m => m.Grid("mu-gull", 6, 2,
                    (u, v) =>
                    {
                        // Long and narrow, bent at the wrist: up to it, and down past it.
                        var lead = 0.05f + 0.05f * Mathf.Sin(u * 3.1416f) - 0.13f * u * u;
                        return V(side * 0.66f * u, 0.07f * Mathf.Sin(Mathf.Min(1f, u * 1.6f) * 1.5708f) - 0.10f * u * u, lead - Mathf.Lerp(0.15f, 0.035f, u) * v);
                    },
                    (u, v) => new Vector2(u * 0.66f, v * 0.15f), p => Vector3.up,
                    // Dark at the tips.
                    (u, v) => new Vector4(u > 0.85f ? -0.8f : 0.05f, 0f, 0f, 0f)), pivot);
                return pivot;
            }
            g.left = Wing(-1f);
            g.right = Wing(1f);
            float along = i == 0 ? -4.4f : i == 1 ? 21f : 34f;
            g.perch = On(along, RailAt) + Vector3.up * 1.285f;
            if (i < 3)
            {
                g.where = g.perch;
                g.until = float.MaxValue;
            }
            else
            {
                g.state = 1;
                g.spread = 1f;
            }
            g.around = i < 7 ? V(-Chance(60f, 130f), 0f, Chance(-50f, 70f)) : V(-Chance(150f, 260f), 0f, Chance(-120f, 90f));
            g.high = Chance(6f, 26f) + (i < 7 ? 0f : -12f);
            g.wide = Chance(16f, 40f);
            g.way = i % 2 == 0 ? 1f : -1f;
            g.turn = Chance(0f, 6.28f);
            if (i >= 3)
            {
                g.where = Circle(g);
                g.speed = V(-Mathf.Sin(g.turn), 0f, Mathf.Cos(g.turn)) * (g.way * 8f);
            }
            gulls.Add(g);
        }

        static Vector3 Circle(Gull g) => g.around + V(Mathf.Cos(g.turn) * g.wide, g.high, Mathf.Sin(g.turn) * g.wide);

        void Scare(Vector3 at, float within)
        {
            foreach (var g in gulls)
                if (g.state == 0 && (g.where - at).sqrMagnitude < within * within) Up(g);
        }

        void Up(Gull g)
        {
            g.state = 1;
            g.until = clock + Chance(40f, 90f);
            g.speed = V(-1.5f, 2.6f, Chance(-1f, 1f));
            g.turn = Mathf.Atan2(g.where.z - g.around.z, g.where.x - g.around.x);
            calls = Mathf.Min(calls, clock);
        }

        void Fly(Gull g, Vector3 eyes, float dt)
        {
            if (g.state == 0)
            {
                g.where = g.perch;
                g.spread = Mathf.MoveTowards(g.spread, 0f, dt * 3f);
                if ((eyes - g.perch).sqrMagnitude < 3.2f * 3.2f || cryLevel > 0.35f) Up(g);
                g.at.localPosition = g.where;
                Way(0f, out var o);
                var look = Quaternion.Euler(0f, Mathf.Atan2(o.x, o.y) * Mathf.Rad2Deg + 25f * Mathf.Sin(clock * 0.23f + g.seed), 0f);
                g.at.localRotation = Quaternion.Slerp(g.at.localRotation, look, dt > 0f ? 1f - Mathf.Exp(-dt * 4f) : 1f);
            }
            else
            {
                Vector3 goal;
                if (g.state == 2)
                {
                    goal = g.perch + Vector3.up * Mathf.Clamp((g.where - g.perch).magnitude * 0.18f, 0f, 5f);
                    if ((eyes - g.perch).sqrMagnitude < 25f || cryLevel > 0.2f) { g.state = 1; g.until = clock + 30f; }
                    else if ((g.where - g.perch).sqrMagnitude < 0.05f) { g.state = 0; g.until = float.MaxValue; g.speed = Vector3.zero; return; }
                }
                else
                {
                    g.turn += dt * g.way * 7.5f / g.wide;
                    goal = Circle(g) + Vector3.up * (2.5f * Mathf.Sin(clock * 0.31f + g.seed));
                    if (g.seed < 5f && clock > g.until && (eyes - g.perch).sqrMagnitude > 90f) g.state = 2;
                }
                var to = goal - g.where;
                var far = to.magnitude;
                var pace = g.state == 2 ? Mathf.Clamp(far * 0.9f, 1.2f, 8f) : Mathf.Clamp(far * 1.2f, 6f, 10f);
                var before = g.speed;
                g.speed = Vector3.Lerp(g.speed, far > 0.01f ? to / far * pace : g.speed, 1f - Mathf.Exp(-dt * (g.state == 2 ? 3f : 1.1f)));
                g.where += g.speed * dt;
                // Never into someone's face.
                var off = g.where - eyes;
                if (off.sqrMagnitude < 1.44f) g.where = eyes + off.normalized * 1.2f;
                var flat = V(g.speed.x, 0f, g.speed.z);
                var bank = dt > 0f && flat.sqrMagnitude > 0.1f ? Mathf.Clamp(-Vector3.Cross(V(before.x, 0f, before.z), flat).y / dt * 0.16f, -38f, 38f) : 0f;
                g.bank = Mathf.Lerp(g.bank, bank, dt * 2.5f);
                g.spread = Mathf.MoveTowards(g.spread, 1f, dt * 3f);
                g.at.localPosition = g.where;
                if (flat.sqrMagnitude > 0.05f) g.at.localRotation = Quaternion.LookRotation(V(g.speed.x, g.speed.y * 0.5f, g.speed.z).normalized) * Quaternion.Euler(0f, 0f, g.bank);
            }
            // Mostly it glides; it works its wings when it climbs, and now and then for a few beats.
            var work = g.state == 0 ? 0f : Mathf.Clamp01(Mathf.Max(g.speed.y * 0.5f, Mathf.Sin(clock * 0.7f + g.seed * 3f) * 3f - 1.8f));
            g.flap += dt * 6.2832f * 2.7f;
            var lift = Mathf.Lerp(-3f, 26f * Mathf.Sin(g.flap + g.seed), work);
            // Folded, the wings lie back along the body.
            g.right.localRotation = Quaternion.Euler(0f, Mathf.Lerp(72f, 0f, g.spread), lift * g.spread);
            g.left.localRotation = Quaternion.Euler(0f, Mathf.Lerp(-72f, 0f, g.spread), -lift * g.spread);
        }

        void MakeBoat(Vector3 where, float yaw, int kind)
        {
            var b = new Boat { where = where, yaw = yaw, seed = kind * 2.1f, at = Pivot(living, "Boat", where) };
            var size = kind == 2 ? 1f : 2.3f;
            Made("Hull", Vector3.zero, m =>
            {
                float Half(float u) => 0.62f * size * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * (0.06f + 0.90f * u))), 0.6f);
                float Rim(float u) => (0.42f + 0.30f * Mathf.Pow(2f * u - 1f, 2f)) * size;
                float Z(float u) => (u - 0.5f) * 4.2f * size;
                for (var inside = 0; inside < 2; inside++)
                {
                    var k = inside == 0 ? 1f : 0.90f;
                    m.Grid(inside == 0 ? "mu-hull" : "mu-plank", 16, 10,
                        (u, v) =>
                        {
                            var a = (v - 0.5f) * Mathf.PI;
                            return V(Mathf.Sin(a) * Half(u) * k, Mathf.Lerp(-0.18f * size * k, Rim(u), Mathf.Pow(Mathf.Abs(Mathf.Sin(a)), 2.4f)), Z(u) * (inside == 0 ? 1f : 0.97f));
                        },
                        (u, v) => new Vector2(u * 4.2f * size, v * 2f * size), p => inside == 0 ? V(p.x, -0.3f, 0f) : V(-p.x, 0.5f, 0f));
                }
                for (var k = 0; k < 3; k++) m.Box("mu-plank", V(0f, 0.30f * size, (k - 1) * 1.05f * size), new Vector3(1.05f * size * (k == 1 ? 1f : 0.86f), 0.04f, 0.24f * size));
                if (kind == 2)
                {
                    for (var side = -1; side <= 1; side += 2) m.Limb("mu-plank", V(side * 0.2f, 0.36f, -1.2f), V(side * 0.28f, 0.40f, 1.3f), 0.022f, 0.018f, Vector3.zero, 6);
                    return;
                }
                // A mast, a yard and a furled sail: on the canvas it is one upright and one stroke across.
                m.Limb("mu-hull", V(0f, 0f, 0.4f), V(0f, 8.6f, 0.2f), 0.11f, 0.05f, Vector3.zero, 7);
                m.Limb("mu-hull", V(0f, 6.4f, -2.1f), V(0f, 6.8f, 2.5f), 0.07f, 0.05f, Vector3.zero, 6);
                m.Limb("mu-gull", V(0f, 6.15f, -1.9f), V(0f, 6.55f, 2.2f), 0.18f, 0.16f, V(0f, -0.2f, 0f), 8);
            }, b.at);
            boats.Add(b);
        }

        // ---- the scream ----

        static readonly int CryId = Shader.PropertyToID("_ArtCry"), CryTuneId = Shader.PropertyToID("_ArtCryTune"), SkyCryId = Shader.PropertyToID("_MunchCry");

        void Cry(float strong, float reach, float sky)
        {
            Shader.SetGlobalVector(CryId, new Vector4(root != null ? root.TransformPoint(From).x : 0f, 0f, root != null ? root.TransformPoint(From).z : 0f, reach));
            Shader.SetGlobalVector(CryTuneId, new Vector4(0.050f * strong, 260f, 330f, 0.75f * strong));
            Shader.SetGlobalVector(SkyCryId, new Vector4(sky, clock, sky * 0.7f, 0f));
        }

        void Scream_(ArtContext ctx, bool there, Vector3 head)
        {
            var dt = ctx.deltaTime;
            // Both hands beside the head, one on each side: the figure's own gesture.
            var hands = false;
            if (there && ctx.left.tracked && ctx.right.tracked)
            {
                Vector3 l = ctx.head.InverseTransformPoint(ctx.left.position), r = ctx.head.InverseTransformPoint(ctx.right.position);
                bool Beside(Vector3 p, float side) => p.x * side > 0.04f && p.x * side < 0.27f && Mathf.Abs(p.y) < 0.22f && p.z > -0.18f && p.z < 0.20f;
                hands = Beside(l, -1f) && Beside(r, 1f);
            }
            covered = Mathf.MoveTowards(covered, hands ? 1f : 0f, dt * (hands ? 2.2f : 3f));
            var toPlace = new Vector2(feet.x - figureAt.x, feet.z - figureAt.z).magnitude;
            Fade(Smooth(1.75f, 0.85f, toPlace));
            stood = toPlace < 0.95f ? stood + dt : 0f;
            if (cry < 0f)
            {
                cryNext -= dt;
                // In its place it comes soon; elsewhere it comes when it comes.
                if (cryNext <= 0f || covered > 0.95f && cryNext < 170f || stood > 5f && cryNext < 150f) Call();
            }
            if (cry >= 0f)
            {
                cry += dt;
                if (cry >= Lasts)
                {
                    cry = -1f;
                    cryNext = 190f;
                }
            }
            var t = cry;
            // The sky begins, the land follows, and it is over the person at its height.
            var swell = t < 0f ? 0f : Smooth(0f, 3.2f, t) * (1f - Smooth(10f, Lasts, t));
            var here_ = (feet - From).magnitude;
            var reach = here_ + (t - Peak) * 165f;
            cryLevel = t < 0f ? 0f : swell * Mathf.Exp(-Mathf.Pow((reach - here_) / 420f, 2f));
            Cry(swell, reach, swell * (0.55f + 0.45f * cryLevel));
            if (figure != null)
                figure.localRotation = Quaternion.Euler(0f, figure.localEulerAngles.y, 0f) * Quaternion.Euler(0f, 0f, 2.2f * Mathf.Sin(clock * 0.8f) * (0.3f + cryLevel));
            // The wood carries it. A hand on the rail feels it coming seconds before it is heard, and longest after it is gone.
            hum = rail != null && rail.Touched ? Mathf.Clamp01(0.03f + 0.75f * swell * (0.35f + 0.65f * cryLevel)) : 0f;
            if (ctx.feel != null && dt > 0f && hum > 0.06f && rail.Hand >= 0)
            {
                creak -= dt;
                if (creak <= 0f)
                {
                    creak = Mathf.Lerp(0.11f, 0.04f, hum);
                    ctx.feel(rail.Hand, hum * (0.42f + 0.2f * Mathf.PerlinNoise(clock * 6f, 2.5f)), 0.035f);
                }
            }
            if (ctx.feel == null || dt <= 0f || cryLevel < 0.05f) return;
            buzz -= dt;
            if (buzz > 0f) return;
            // A shiver that quickens as it comes and tears a little at its height. Ears covered, the hands still feel it.
            buzz = Mathf.Lerp(0.075f, 0.033f, cryLevel);
            var strength = cryLevel * (0.34f + 0.16f * Mathf.PerlinNoise(clock * 9f, 0.5f));
            ctx.feel(0, strength, 0.03f);
            ctx.feel(1, strength, 0.03f);
        }

        protected override IEnumerable<System.Action> First(ArtContext none, Vector3 head)
        {
            yield return () => Scream_(none, false, head);
            yield return () => Company(0f);
            yield return () => { foreach (var g in gulls) Fly(g, head, 0f); };
        }

        protected override void Moment(ArtContext ctx, bool there, Vector3 head)
        {
            feel = ctx.feel;
            var dt = ctx.deltaTime;
            Scream_(ctx, there, head);
            Company(dt);
            foreach (var g in gulls) Fly(g, head, dt);
            foreach (var b in boats)
            {
                var rough = 1f + 3f * cryLevel;
                b.at.localPosition = b.where + Vector3.up * (0.07f * rough * Mathf.Sin(clock * 0.9f + b.seed));
                b.at.localRotation = Quaternion.Euler(1.2f * rough * Mathf.Sin(clock * 0.7f + b.seed), b.yaw + 3f * Mathf.Sin(clock * 0.11f + b.seed), 1.9f * rough * Mathf.Sin(clock * 0.83f + b.seed * 2f));
            }
            Blob(0, figureAt + Vector3.up * 0.2f, 0.26f * (1f - Mathf.Clamp01(faded)));
            Blob(1, friendAt[0] + Vector3.up * 0.25f, 0.26f);
            if (there) Hear(ctx, head);
        }

        // ---- what is heard ----

        protected override IEnumerable<string> Voices()
        {
            foreach (var one in new[] { "air", "trees", "dusk", "scream" }) yield return one;
            for (var i = 0; i < 8; i++)
                foreach (var one in new[] { "grass-", "path-", "stone-" }) yield return one + i;
        }

        AudioSource wind, trees, scream, strings;
        AudioLowPassFilter hush;
        float calls = 14f;
        bool listening;
        int heardCry;

        void Hear(ArtContext ctx, Vector3 head)
        {
            if (ctx.loop == null || ctx.play == null) return;
            var dt = ctx.deltaTime;
            if (!listening)
            {
                listening = true;
                wind = Begin(ctx, "air", null, 0f);
                trees = Begin(ctx, "trees", On(4f, -26f, 7f), 9f);
                strings = Begin(ctx, "dusk", null, 0f);
                scream = Begin(ctx, "scream", null, 0f);
                if (scream != null)
                {
                    scream.Stop();
                    scream.loop = false;
                    hush = scream.gameObject.AddComponent<AudioLowPassFilter>();
                }
                Shod(Clips("grass", 8), Clips("path", 8), Clips("stone", 8));
                heardCry = cries;
            }
            var under = ctx.reading ? 0.5f : 1f;
            // Hands over the ears shut out the world, and most of the scream, though never all of it.
            var open = 1f - 0.78f * covered;
            // As it comes, everything else goes still.
            var still = 1f - 0.85f * Mathf.Clamp01(cryLevel * 2f);
            Lean(wind, 0.26f * ArtBreeze.Calm * under * open * still, 2f, dt);
            Lean(trees, 0.6f * ArtBreeze.Calm * under * open * still, 2f, dt);
            Lean(strings, 0.10f * under * open * still, 4f, dt);
            if (scream != null)
            {
                if (heardCry != cries)
                {
                    heardCry = cries;
                    scream.volume = 0f;
                    scream.time = 0f;
                    scream.Play();
                }
                Lean(scream, 0.62f * under * Mathf.Lerp(1f, 0.55f, covered), 0.6f, dt);
                if (hush != null) hush.cutoffFrequency = Mathf.Lerp(18000f, 420f, Mathf.Sqrt(covered));
            }
            Step(ctx);
        }

        protected override void Hushed()
        {
            wind = trees = scream = strings = null;
            hush = null;
            listening = false;
        }
    }
}
