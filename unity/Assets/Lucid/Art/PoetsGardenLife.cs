using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Art
{
    /// The yellow evening over the garden, and who is in it: doves on the lawn, a hedgehog by the round bush, and butterflies that
    /// come to a hand held still. All of them are ours.
    public sealed partial class PoetsGarden
    {
        // ---- the sky ----

        static readonly string[] Skies = { "#6c8434", "#82963e", "#96a446", "#a8ac48", "#bab454", "#cac468" };

        protected override void Sky()
        {
            Shader.SetGlobalTexture("_ArtStrokes", Resources.Load<Texture2D>(ArtMaterials.Strokes));
            Shader.SetGlobalVectorArray("_HouseBlue", Pigments(Skies));
            Shader.SetGlobalVector("_ArtMoonDir", root.TransformDirection(light));
            Shader.SetGlobalVector("_ArtMoonColor", new Color(1.0f, 0.97f, 0.76f).linear);
            Shader.SetGlobalVector("_ArtAir", new Color(0.42f, 0.44f, 0.30f).linear);
            var mist = ArtMaterials.Hex("#8c9450").linear;
            Shader.SetGlobalVector("_ArtMist", new Vector4(mist.r, mist.g, mist.b, 0.0010f));
            ArtBreeze.Blow(root, 0.7f, 0.5f, 0.30f);
            var shade = new Color(0.62f, 0.80f, 0.74f).linear;
            Shader.SetGlobalVector("_ArtDusk", new Vector4(shade.r, shade.g, shade.b, 1f));
        }

        /// Short thick blocks of paint, level, now and then one upright: green above, and yellow where it meets the trees.
        protected override void Heaven(ArtHung m)
        {
            var tones = Pigments(Skies);
            Vector3 Tone(float t) { t = Mathf.Clamp(t, 0f, 0.9999f) * 5f; var i = (int)t; return Vector4.Lerp(tones[i], tones[i + 1], t - i); }
            var many = ArtLevel.Light ? 7000 : 24000;
            for (var k = 0; k < many && !m.gone; k++)
            {
                float up, a;
                if (k % 3 == 0) { up = Mathf.Sin(Mathf.Lerp(0f, 0.62f, Hash(k, 12, 91))); a = Mathf.PI * 0.5f + Mathf.Lerp(-0.7f, 0.7f, Hash(k, 13, 91)); }
                else { up = Mathf.Lerp(-0.01f, 0.998f, (k + 0.5f) / many); a = k * 2.3999632f + Hash(k, 3, 91) * 0.8f; }
                var r = Mathf.Sqrt(Mathf.Max(0f, 1f - up * up));
                var way = V(Mathf.Cos(a) * r, up, Mathf.Sin(a) * r);
                var level = Vector3.Cross(way, Vector3.ProjectOnPlane(Vector3.Lerp(Vector3.up, Vector3.forward, Smooth(0.90f, 0.99f, up)), way).normalized);
                var stands = Hash(k, 5, 91) < 0.16f;
                var run = Vector3.ProjectOnPlane(Quaternion.AngleAxis((stands ? 84f : 0f) + (Hash(k, 4, 91) - 0.5f) * 22f, way) * level, way).normalized;
                var c = Tone(0.86f - 0.66f * Smooth(0.08f, 0.42f, up) + (Hash(k, 1, 91) - 0.5f) * 0.46f);
                float longer = Mathf.Lerp(0.016f, 0.044f, Hash(k, 7, 91)) * (stands ? 0.6f : 1f), wide = Mathf.Lerp(0.0036f, 0.0066f, Hash(k, 8, 91));
                m.Put(way, V(Mathf.Lerp(230f, 420f, Hash(k, 6, 91)), Hash(k, 9, 91), (Hash(k, 10, 91) - 0.5f) * 0.08f), new Vector4(run.x, run.y, run.z, Hash(k, 11, 91) * 0.999f), wide, longer, new Vector4(c.x, c.y, c.z, 1f));
            }
        }

        // ---- the doves ----

        sealed class Dove
        {
            public Transform at, neck, left, right, fold;
            public ArtTouch.Soft back;
            public Vector3 now, goal, from;
            public float yaw, seed, wait, peck, calm, flight = 1f, long_ = 1f;
            public bool flies;
        }
        readonly List<Dove> doves = new List<Dove>();
        public int Doves => doves.Count;
        public Vector3 DoveAt(int i) => doves[i].now;
        public float DoveCalm(int i) => doves[i].calm;
        public bool DoveFlies(int i) => doves[i].flies;
        Vector3 trod;
        float hurry;

        void MakeDove(int i)
        {
            float x = 0.5f + (i % 2 == 0 ? -0.5f : 0.6f) * (1f + i * 0.3f), z = 4.6f + i * 0.9f;
            var d = new Dove { seed = i * 3.1f, now = V(x, Land(x, z), z), yaw = 70f * i, wait = 1f + i };
            d.goal = d.from = d.now;
            d.at = Pivot(living, "Dove", d.now);
            // A turtledove: gray rose below, rust scales on the back, and a dark tail with a white hem.
            string Down(Vector3 p) => p.y < 0.062f ? "pg-doverose" : p.z < -0.085f ? "pg-dovedark" : Mathf.Sin(p.x * 300f) * Mathf.Sin(p.z * 260f) > 0.35f ? "pg-dovedark" : "pg-doverust";
            Later("Body", Vector3.zero, m =>
            {
                new ArtHide()
                    .Ball(V(0f, 0.072f, 0f), V(0.040f, 0.040f, 0.072f), 0.02f)
                    .Limb(V(0f, 0.078f, 0.040f), V(0f, 0.108f, 0.066f), 0.030f, 0.021f, 0.02f)
                    .Limb(V(0f, 0.076f, -0.050f), V(0f, 0.064f, -0.165f), 0.026f, 0.014f, 0.02f, 0.45f)
                    .Skin(m, 0.0062f, Down).Fur(m, 900, 0.022f, 0.0075f, 70 + i, Down, p => V(p.x * 0.4f, -0.12f, -1f), null, 0.05f);
                foreach (var side in new[] { -1f, 1f })
                {
                    m.Limb("pg-dovefoot", V(side * 0.014f, 0.040f, 0.004f), V(side * 0.015f, 0.004f, 0.010f), 0.0030f, 0.0024f, Vector3.zero, 5);
                    for (var k = -1; k <= 1; k++) m.Limb("pg-dovefoot", V(side * 0.015f, 0.004f, 0.010f), V(side * 0.015f + k * 0.009f, 0.002f, 0.030f), 0.0020f, 0.0014f, Vector3.zero, 4);
                }
            }, d.at);
            d.neck = Pivot(d.at, "Neck", V(0f, 0.108f, 0.066f));
            Later("Head", Vector3.zero, m =>
            {
                new ArtHide().Ball(V(0f, 0.022f, 0.008f), V(0.0165f, 0.0165f, 0.0195f), 0.01f).Limb(V(0f, -0.006f, -0.002f), V(0f, 0.018f, 0.004f), 0.020f, 0.0155f, 0.012f)
                    .Skin(m, 0.0042f, p => "pg-doverose").Fur(m, 260, 0.011f, 0.0045f, 80 + i, p => Mathf.Abs(p.x) > 0.013f && p.y < 0.010f && Mathf.Sin(p.y * 900f) > 0f ? "pg-dovedark" : p.y > 0.022f ? "pg-dovegray" : "pg-doverose", p => V(0f, -0.4f, -1f), null, 0.05f);
                m.Limb("pg-dovedark", V(0f, 0.019f, 0.025f), V(0f, 0.015f, 0.043f), 0.0030f, 0.0010f, Vector3.zero, 5);
                foreach (var side in new[] { -1f, 1f }) { m.Ball("pg-orange", V(side * 0.0150f, 0.025f, 0.013f), V(0.0024f, 0.0036f, 0.0036f), 0, 0f, false, 5, 8); m.Ball("pg-iron", V(side * 0.0164f, 0.025f, 0.013f), V(0.0016f, 0.0021f, 0.0021f), 0, 0f, false, 4, 7); }
            }, d.neck);
            Transform Wing(float side)
            {
                var p = Pivot(d.at, "Wing", V(side * 0.030f, 0.092f, 0.030f));
                Later("Wing", Vector3.zero, m =>
                {
                    for (var k = 0; k < 9; k++)
                    {
                        float t = k / 8f, a = Mathf.Lerp(-1.25f, 0.10f, t);
                        Vector3 way = V(side * Mathf.Cos(a), 0f, Mathf.Sin(a)), from = V(side * 0.055f * t, 0.002f * k, -0.010f * (1f - t)), s = V(-way.z, 0f, way.x);
                        var longer = Mathf.Lerp(0.09f, 0.17f, t);
                        m.Grid(k % 3 == 0 ? "pg-dovedark" : "pg-doverust", 4, 2, (u, v) => from + way * (longer * u) + s * ((v - 0.5f) * 0.032f * Mathf.Sin(Mathf.Lerp(0.7f, 2.8f, u))), (u, v) => new Vector2(u * 0.2f + k, v * 0.05f), q => Vector3.up);
                    }
                }, p);
                return p;
            }
            d.left = Wing(-1f);
            d.right = Wing(1f);
            // On the ground the wings lie closed along the body, one feather over the next.
            d.fold = Pivot(d.at, "Closed", Vector3.zero);
            Later("Closed", Vector3.zero, m =>
            {
                foreach (var side in new[] { -1f, 1f })
                    for (var k = 0; k < 9; k++)
                    {
                        float t = k / 8f, longer = Mathf.Lerp(0.050f, 0.115f, t), high = Mathf.Lerp(0.100f, 0.066f, t);
                        Vector3 from = V(side * Mathf.Lerp(0.031f, 0.040f, Mathf.Sin(t * 2.6f)), high, 0.040f - 0.030f * t), to = V(side * Mathf.Lerp(0.012f, 0.022f, t), high * 0.86f + 0.006f, from.z - longer);
                        var up = V(side * 0.35f, 1f, 0f).normalized;
                        m.Grid(k % 2 == 0 ? "pg-doverust" : "pg-dovedark", 5, 2, (u, v) => Vector3.Lerp(from, to, u) + up * ((v - 0.5f) * 0.020f * Mathf.Sin(Mathf.Lerp(0.7f, 2.9f, u))) + V(side * (0.003f + 0.006f * Mathf.Sin(u * 2.6f)), 0f, 0f), (u, v) => new Vector2(u * 0.15f + k, v * 0.05f), q => V(side, 0.5f, 0f));
                    }
            }, d.fold);
            d.back = touch.Add("dove", d.at, V(0f, 0.080f, -0.06f), V(0f, 0.090f, 0.05f), 0.045f);
            doves.Add(d);
        }

        /// Somewhere else on the lawn, open, and not where a person stands.
        Vector3 Elsewhere(Vector3 from, float near, float far)
        {
            for (var i = 0; i < 20; i++)
            {
                float a = Chance(0f, 6.2832f), r = Chance(near, far), x = Mathf.Clamp(from.x + Mathf.Cos(a) * r, -5.5f, 5.5f), z = Mathf.Clamp(from.z + Mathf.Sin(a) * r, 0.5f, 13f);
                if (Open(x, z) && W(x - feet.x, z - feet.z).magnitude > 2.4f) return V(x, Land(x, z), z);
            }
            return from;
        }

        void Peck(Dove d, bool there, float dt)
        {
            var far = W(feet.x - d.now.x, feet.z - d.now.z).magnitude;
            d.calm = Mathf.MoveTowards(d.calm, d.back.Pet, dt * 0.8f);
            if (!d.flies && there && d.calm < 0.05f && far < 2.6f && hurry > 1.7f)
            {
                d.flies = true;
                d.flight = 0f;
                d.from = d.now;
                d.goal = Elsewhere(d.now, 4f, 8f);
                d.long_ = 1.4f + (d.goal - d.from).magnitude * 0.16f;
            }
            float beat = 0f, nod = 0f;
            if (d.flies)
            {
                d.flight = Mathf.Min(1f, d.flight + dt / d.long_);
                var t = Mathf.SmoothStep(0f, 1f, d.flight);
                d.now = Vector3.Lerp(d.from, d.goal, t) + Vector3.up * (1.7f * Mathf.Sin(t * Mathf.PI));
                d.yaw = Mathf.MoveTowardsAngle(d.yaw, Mathf.Atan2(d.goal.x - d.from.x, d.goal.z - d.from.z) * Mathf.Rad2Deg, dt * 500f);
                beat = 1f;
                if (d.flight >= 1f) { d.flies = false; d.now = d.goal; d.wait = Chance(1f, 4f); }
            }
            else
            {
                var left = W(d.goal.x - d.now.x, d.goal.z - d.now.z);
                if (d.calm > 0.02f) { d.goal = d.now; d.wait = 2f; }
                else if (left.magnitude > 0.03f)
                {
                    // It walks with its head going ahead and waiting, as doves do.
                    var step = left.normalized * Mathf.Min(left.magnitude, 0.24f * dt);
                    d.now = V(d.now.x + step.x, Land(d.now.x + step.x, d.now.z + step.y), d.now.z + step.y);
                    d.yaw = Mathf.MoveTowardsAngle(d.yaw, Mathf.Atan2(left.x, left.y) * Mathf.Rad2Deg, dt * 200f);
                    nod = 0.5f + 0.5f * Mathf.Sin(clock * 15f + d.seed);
                }
                else
                {
                    d.wait -= dt;
                    if (d.wait < 0f)
                    {
                        d.wait = Chance(2.5f, 7f);
                        d.goal = there && far > 1f && far < 4f && hurry < 0.3f ? Vector3.Lerp(d.now, V(feet.x, 0f, feet.z), 0.35f) : Elsewhere(d.now, 0.5f, 1.8f);
                        if (!Open(d.goal.x, d.goal.z)) d.goal = d.now;
                    }
                }
            }
            var pecks = !d.flies && d.calm < 0.05f ? Smooth(0.5f, 0.8f, Mathf.Sin(clock * 0.9f + d.seed)) * Mathf.Abs(Mathf.Sin(clock * 6f + d.seed)) * (nod > 0f ? 0f : 1f) : 0f;
            d.at.localPosition = d.now;
            d.at.localRotation = Quaternion.Euler(d.flies ? -14f * Mathf.Cos(d.flight * Mathf.PI) : 22f * pecks, d.yaw, 0f);
            d.neck.localPosition = V(0f, 0.108f - 0.010f * d.calm, 0.066f + 0.012f * nod);
            d.neck.localRotation = Quaternion.Euler(62f * pecks + 8f * d.calm, 16f * Mathf.Sin(clock * 0.8f + d.seed) * (1f - pecks), 0f);
            var flap = 62f * Mathf.Sin(clock * 38f + d.seed) * beat;
            d.left.localRotation = Quaternion.Euler(0f, 0f, -flap - 8f);
            d.right.localRotation = Quaternion.Euler(0f, 0f, flap + 8f);
            if (d.fold.gameObject.activeSelf == d.flies) d.fold.gameObject.SetActive(!d.flies);
            if (d.left.gameObject.activeSelf != d.flies) { d.left.gameObject.SetActive(d.flies); d.right.gameObject.SetActive(d.flies); }
        }

        // ---- the hedgehog ----

        Transform hog, hogBody, hogHead;
        ArtTouch.Soft hogSoft;
        float hogBall, hogYaw = 100f, hogWait = 3f;
        Vector3 hogNow, hogGoal;
        public Vector3 HogAt => hogNow;
        public float HogBall => hogBall;

        void MakeHog()
        {
            hogNow = hogGoal = V(Round.x + 1.45f, Land(Round.x + 1.45f, Round.z - 0.5f), Round.z - 0.5f);
            hog = Pivot(living, "Hedgehog", hogNow);
            hogBody = Pivot(hog, "Body", V(0f, 0.062f, 0f));
            string Coat(Vector3 p) => p.y < -0.030f ? "pg-hogface" : Hash((int)(p.x * 900f), (int)(p.z * 900f), 91) < 0.4f ? "pg-hogpale" : "pg-hog";
            Later("Body", Vector3.zero, m =>
            {
                new ArtHide().Ball(V(0f, 0f, -0.010f), V(0.062f, 0.054f, 0.086f), 0.02f).Ball(V(0f, -0.010f, 0.050f), V(0.046f, 0.040f, 0.044f), 0.03f)
                    .Skin(m, 0.0080f, Coat).Fur(m, 900, 0.020f, 0.0040f, 90, p => p.y < -0.012f ? "pg-hogface" : null, p => V(0f, -0.4f, -1f), null, 0.10f);
                // Every spine for itself, dark at the root and pale at the point, no two quite the same way.
                for (var k = 0; k < 760; k++)
                {
                    float up = Mathf.Lerp(-0.22f, 1f, (k + 0.5f) / 760f), a = k * 2.399963f, r = Mathf.Sqrt(1f - up * up);
                    Vector3 n = V(Mathf.Cos(a) * r, up, Mathf.Sin(a) * r), p = V(n.x * 0.060f, n.y * 0.052f, n.z * 0.090f - 0.006f);
                    if (p.z > 0.066f && p.y < 0.030f) continue;
                    var way = (n + V(0f, 0.15f, -0.55f) + V(Hash(k, 1, 95) - 0.5f, Hash(k, 2, 95) - 0.5f, Hash(k, 3, 95) - 0.5f) * 0.7f).normalized;
                    var middle = p + way * 0.013f;
                    m.Limb("pg-hog", p, middle, 0.0013f, 0.0011f, Vector3.zero, 4);
                    m.Limb("pg-hogpale", middle, p + way * Mathf.Lerp(0.021f, 0.029f, Hash(k, 4, 95)), 0.0011f, 0.0002f, Vector3.zero, 4);
                }
            }, hogBody);
            hogHead = Pivot(hog, "Head", V(0f, 0.046f, 0.086f));
            Later("Head", Vector3.zero, m =>
            {
                var skull = new ArtHide().Ball(V(0f, 0.004f, 0.004f), V(0.029f, 0.027f, 0.028f), 0.012f).Limb(V(0f, 0f, 0.014f), V(0f, -0.007f, 0.050f), 0.019f, 0.0065f, 0.012f).Balls(V(0.020f, 0.024f, -0.002f), V(0.0085f, 0.0095f, 0.005f), 0.005f);
                var eye = skull.Eyes(V(0f, 0.007f, 0.020f), V(1f, 0.35f, 0.55f), 0.0044f, 0.42f);
                skull.Skin(m, 0.0052f, p => "pg-hogface").Fur(m, 420, 0.011f, 0.0036f, 92, p => p.z > 0.034f ? "pg-hog" : "pg-hogface", p => V(p.x, 0.2f, -1f), null, 0.10f);
                m.Ball("pg-iron", V(0f, -0.006f, 0.0565f), V(0.0062f, 0.0056f, 0.0050f), 0, 0f, false, 6, 9);
                foreach (var side in new[] { -1f, 1f }) m.Eye(side > 0f ? eye : eye.Other, "pg-pupil", "pg-pupil", "pg-hogpale", "pg-hogface", Vector2.one * 0.5f, new ArtMesh.Lids { open = new Vector2(0.90f, 0.82f), square = 2f, hair = 0.40f });
            }, hogHead);
            Later("Feet", Vector3.zero, m => { foreach (var side in new[] { -1f, 1f }) foreach (var z in new[] { -0.045f, 0.045f }) m.Ball("pg-hogface", V(side * 0.030f, 0.009f, z), V(0.011f, 0.009f, 0.017f), 0, 0f, false, 5, 8); }, hog);
            hogSoft = touch.Add("hedgehog", hog, V(0f, 0.075f, -0.05f), V(0f, 0.070f, 0.05f), 0.055f);
        }

        /// It goes about by the bush. A touch, or someone in a hurry, and it is a ball; after a while the nose comes out again.
        void Hog(bool there, float dt)
        {
            var far = W(feet.x - hogNow.x, feet.z - hogNow.z).magnitude;
            var afraid = hogSoft.Touched && hogSoft.Pet < 0.5f || there && far < 1.6f && hurry > 1.7f;
            hogBall = Mathf.MoveTowards(hogBall, afraid ? 1f : 0f, dt * (afraid ? 5f : hogSoft.Pet > 0.5f ? 0.5f : 0.22f));
            var left = W(hogGoal.x - hogNow.x, hogGoal.z - hogNow.z);
            var walks = hogBall < 0.05f && left.magnitude > 0.04f;
            if (walks)
            {
                var step = left.normalized * Mathf.Min(left.magnitude, 0.13f * dt);
                hogNow = V(hogNow.x + step.x, Land(hogNow.x + step.x, hogNow.z + step.y), hogNow.z + step.y);
                hogYaw = Mathf.MoveTowardsAngle(hogYaw, Mathf.Atan2(left.x, left.y) * Mathf.Rad2Deg, dt * 90f);
            }
            else if (hogBall < 0.05f && (hogWait -= dt) < 0f)
            {
                hogWait = Chance(2f, 6f);
                float a = Chance(-2.6f, 0.9f), x = Round.x + Mathf.Cos(a) * Chance(1.2f, 2.2f), z = Round.z + Mathf.Sin(a) * Chance(1.2f, 2.2f);
                if (Open(x, z)) hogGoal = V(x, 0f, z);
            }
            hog.localPosition = hogNow;
            hog.localRotation = Quaternion.Euler(0f, hogYaw, walks ? 2.4f * Mathf.Sin(clock * 13f) : 0f);
            hogBody.localScale = V(Mathf.Lerp(1f, 1.10f, hogBall), Mathf.Lerp(1f, 1.16f, hogBall) + 0.012f * Mathf.Sin(clock * 3f), Mathf.Lerp(1f, 0.80f, hogBall));
            hogHead.localPosition = V(0f, Mathf.Lerp(0.046f, 0.040f, hogBall), Mathf.Lerp(0.086f, 0.016f, hogBall));
            hogHead.localRotation = Quaternion.Euler(Mathf.Lerp(8f + 6f * Mathf.Sin(clock * 7f), 70f, hogBall), 14f * Mathf.Sin(clock * 1.3f) * (1f - hogBall), 0f);
        }

        // ---- the butterflies ----

        sealed class Moth { public Transform at, left, right; public Vector3 home, now, speed; public float seed; public int hand = -1; }
        readonly List<Moth> flies = new List<Moth>();
        /// For a test: how many sit on a hand.
        public int Landed { get; private set; }

        void MakeButterfly(int i)
        {
            var c = i % 2 == 0 ? Yellow[(i * 5 + 13) % Yellow.Length] : Blue[(i * 5 + 11) % Blue.Length];
            var b = new Moth { seed = i * 2.3f, home = Under(c.x, c.y) + Vector3.up * 0.42f };
            b.now = b.home;
            b.at = Pivot(living, "Butterfly", b.home);
            Later("Body", Vector3.zero, m => m.Limb("pg-iron", V(0f, 0f, -0.010f), V(0f, 0.001f, 0.010f), 0.0014f, 0.0018f, Vector3.zero, 6), b.at);
            Transform Wing(float side)
            {
                var p = Pivot(b.at, "Wing", Vector3.zero);
                var look = i % 3 == 0 ? "pg-paleblue" : i % 3 == 1 ? "pg-yellow" : "pg-rustflower";
                Later("Wing", Vector3.zero, m =>
                {
                    m.Grid(look, 5, 4, (u, v) => V(side * 0.027f * u, 0f, Mathf.Lerp(-0.002f, 0.004f, u) + (v - 0.18f) * 0.026f * Mathf.Sin(Mathf.Lerp(0.5f, 2.6f, u))), (u, v) => new Vector2(u * 0.1f + i, v * 0.1f), q => Vector3.up);
                    m.Grid(look, 5, 4, (u, v) => V(side * 0.020f * u, -0.0004f, -0.003f - v * 0.022f * Mathf.Sin(Mathf.Lerp(0.5f, 2.7f, u))), (u, v) => new Vector2(u * 0.1f + i, v * 0.1f + 0.5f), q => Vector3.up);
                }, p);
                return p;
            }
            b.left = Wing(-1f);
            b.right = Wing(1f);
            flies.Add(b);
        }

        void Flutter(ArtContext ctx, bool there)
        {
            var dt = ctx.deltaTime;
            Landed = 0;
            foreach (var b in flies)
            {
                var goal = b.home + V(1.3f * Mathf.Sin(clock * 0.31f + b.seed), 0.22f * Mathf.Sin(clock * 0.9f + b.seed * 2f) + 0.10f * Mathf.Sin(clock * 5f + b.seed), 1.3f * Mathf.Cos(clock * 0.23f + b.seed * 1.7f));
                var sits = false;
                if (there && b.seed < 9f && ArtTouch.Offered(ctx, b.at.position, 1.6f, out var hand))
                {
                    var on = root.InverseTransformPoint(hand) + V(0.02f * Mathf.Sin(b.seed), 0.045f, 0.02f * Mathf.Cos(b.seed));
                    goal = on;
                    sits = (b.now - on).magnitude < 0.05f;
                }
                b.speed = Vector3.Lerp(b.speed, Vector3.ClampMagnitude((goal - b.now) * 2.4f, 1.1f), 1f - Mathf.Exp(-dt * 4f));
                b.now += b.speed * dt;
                if (sits) { Landed++; b.now = Vector3.Lerp(b.now, goal, 1f - Mathf.Exp(-dt * 10f)); }
                b.at.localPosition = b.now;
                if (!sits && W(b.speed.x, b.speed.z).sqrMagnitude > 1e-4f) b.at.localRotation = Quaternion.Slerp(b.at.localRotation, Quaternion.LookRotation(V(b.speed.x, 0f, b.speed.z)), 1f - Mathf.Exp(-dt * 5f));
                var open = sits ? 34f + 30f * Mathf.Sin(clock * 1.6f + b.seed) : 58f * Mathf.Sin(clock * 24f + b.seed);
                b.left.localRotation = Quaternion.Euler(0f, 0f, -open);
                b.right.localRotation = Quaternion.Euler(0f, 0f, open);
            }
        }

        // ---- everything that moves ----

        protected override IEnumerable<string> Live(ArtScene s)
        {
            for (var i = 0; i < 4; i++) { MakeDove(i); yield return "dove"; }
            MakeHog();
            yield return "hedgehog";
            for (var i = 0; i < 7; i++)
            {
                MakeButterfly(i);
                yield return "butterflies";
            }
        }

        protected override void Moment(ArtContext ctx, bool there, Vector3 head)
        {
            var dt = ctx.deltaTime;
            var went = W(feet.x - trod.x, feet.z - trod.z).magnitude;
            // A step to another marker is not a run.
            hurry = Mathf.Lerp(hurry, dt > 0f && went < 1f ? went / dt : 0f, 1f - Mathf.Exp(-dt * 8f));
            trod = feet;
            if (there) Rustle(ctx);
            foreach (var d in doves) Peck(d, there, dt);
            if (hog != null) Hog(there, dt);
            Flutter(ctx, there);
            if (there) Hear(ctx);
        }

        public override bool Follow(string element, out Vector3 at)
        {
            at = default;
            switch (element)
            {
                case "doves": if (doves.Count > 0) at = doves[0].now + Vector3.up * 0.1f; return doves.Count > 0;
                case "hedgehog": at = hogNow + Vector3.up * 0.08f; return hog != null;
                case "butterflies": if (flies.Count > 0) at = flies[0].now; return flies.Count > 0;
                default: return false;
            }
        }

        protected override void Gone()
        {
            doves.Clear();
            flies.Clear();
            inWay.Clear();
            hog = null;
        }

        // ---- what is heard ----

        protected override IEnumerable<string> Voices()
        {
            foreach (var one in new[] { "air", "trees", "bell-0" }) yield return one;
            for (var i = 0; i < 8; i++) foreach (var one in new[] { "path-", "grass-" }) yield return one + i;
            for (var i = 0; i < 4; i++) yield return "coat-" + i;
        }

        AudioSource wind, wood, curtain;
        AudioClip[] rustles = new AudioClip[0];
        bool listening, inside;
        float nextBell = 24f;

        void Hear(ArtContext ctx)
        {
            if (ctx.loop == null || ctx.play == null) return;
            var dt = ctx.deltaTime;
            if (!listening)
            {
                listening = true;
                wind = Begin(ctx, "air", null, 0f);
                wood = Begin(ctx, "trees", V(-1f, 6f, 26f), 9f);
                curtain = Begin(ctx, "trees", Weeping + Vector3.up * 1.9f, 1.2f);
                rustles = Clips("grass", 8);
                Shod(Clips("path", 8), rustles);
            }
            var under = ctx.reading ? 0.45f : 1f;
            var blows = Blowing(ctx, under);
            Lean(wind, (0.14f * ArtBreeze.Calm + 0.07f * blows) * under, 2f, dt);
            Lean(wood, (0.46f * ArtBreeze.Calm + 0.32f * blows) * under, 2f, dt);
            Lean(curtain, (0.30f * ArtBreeze.Calm + 0.28f * blows) * under, 2f, dt);
            // Going in and out through the hanging leaves is heard, and felt.
            var now = W(feet.x - Weeping.x, feet.z - Weeping.z).magnitude < WeepingWide;
            if (now != inside)
            {
                inside = now;
                if (rustles.Length > 0) ctx.play(rustles[chance.Next(rustles.Length)], root.TransformPoint(V(feet.x, 1.4f, feet.z)), 0.5f, Chance(1.1f, 1.25f), 1f);
                ctx.feel?.Invoke(0, 0.14f, 0.10f);
                ctx.feel?.Invoke(1, 0.14f, 0.10f);
            }
            nextBell -= dt;
            if (nextBell <= 0f)
            {
                nextBell = Chance(70f, 130f);
                var c = Clip("bell-0");
                if (c != null) ctx.play(c, root.TransformPoint(V(-37f, 12f, 90f)), 0.30f * under, 0.92f, 30f);
            }
            Step(ctx);
        }

        protected override void Hushed()
        {
            wind = wood = curtain = null;
            listening = false;
        }
    }
}
