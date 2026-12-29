using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Art
{
    /// Who else is up at this hour: a hare on the narrow way through the wheat, which stays for anyone who comes slowly, and snails
    /// on the wall. And the old gate, which swings on a hand. All of it is ours.
    public sealed partial class RisingSun
    {
        // ---- the gate ----

        Transform gate;
        ArtTouch.Soft gateBar;
        float gateAt = 38f, gateSpeed, creaked;
        const float GateWide = 1.30f, GateShut = 2f, GateOpen = 96f;
        /// For a test: how far it stands open, in degrees.
        public float GateStands => gateAt;
        public Vector3 GateRail => gate.TransformPoint(V(GateWide * 0.8f, 1.02f, 0f));

        void MakeGate()
        {
            gate = Pivot(living, "Gate", V(GateAt - GateHalf + 0.04f, Land(GateAt, Far) + 0.08f, Far));
            Later("Gate", Vector3.zero, m =>
            {
                foreach (var y in new[] { 0.14f, 0.44f, 0.74f, 1.04f }) m.Box("rs-wood", V(GateWide * 0.5f, y, 0f), V(GateWide, 0.085f, 0.028f));
                foreach (var x in new[] { 0.05f, GateWide - 0.05f }) m.Box("rs-wood", V(x, 0.60f, 0f), V(0.09f, 1.20f, 0.045f));
                m.Limb("rs-wood", V(0.06f, 0.14f, 0.024f), V(GateWide - 0.06f, 1.04f, 0.024f), 0.036f, 0.036f, Vector3.zero, 6);
                foreach (var y in new[] { 0.20f, 1.0f }) m.Limb("rs-iron", V(-0.06f, y, 0f), V(0.24f, y, 0.020f), 0.014f, 0.010f, Vector3.zero, 6);
                m.Limb("rs-iron", V(GateWide - 0.02f, 0.80f, 0.03f), V(GateWide - 0.02f, 0.94f, 0.05f), 0.010f, 0.010f, V(0f, 0f, 0.03f), 6);
            }, gate);
            gate.localRotation = Quaternion.Euler(0f, -gateAt, 0f);
            gateBar = touch.Add("gate", gate, V(0.35f, 1.0f, 0f), V(GateWide, 1.0f, 0f), 0.10f);
        }

        /// It goes with the hand that lies on it, and swings on a little when let go. Someone who walks at it pushes it open.
        void Swing(ArtContext ctx, bool there, float dt)
        {
            var was = gateAt;
            if (gateBar.Touched)
            {
                var hand = root.InverseTransformPoint(gateBar.At) - gate.localPosition;
                var to = Mathf.Clamp(Mathf.Atan2(hand.z, hand.x) * Mathf.Rad2Deg, GateShut, GateOpen);
                gateAt = Mathf.MoveTowards(gateAt, to, dt * 160f);
                gateSpeed = dt > 0f ? Mathf.Clamp((gateAt - was) / dt, -120f, 120f) : 0f;
            }
            else
            {
                if (there && Mathf.Abs(feet.x - GateAt) < 1.1f && Mathf.Abs(feet.z - Far) < 1.5f && gateAt < 88f) gateSpeed = Mathf.Max(gateSpeed, 70f);
                gateAt += gateSpeed * dt;
                gateSpeed *= Mathf.Exp(-dt * 1.4f);
                if (gateAt < GateShut || gateAt > GateOpen) { gateAt = Mathf.Clamp(gateAt, GateShut, GateOpen); gateSpeed *= -0.25f; }
            }
            gate.localRotation = Quaternion.Euler(0f, -gateAt, 0f);
            creaked += Mathf.Abs(gateAt - was);
            if (creaked < 24f || ctx.play == null) return;
            creaked = 0f;
            var c = Clip("hinge-" + chance.Next(2));
            if (c != null) ctx.play(c, gate.position + Vector3.up * 0.6f, 0.34f, Chance(0.86f, 1.0f), 1.0f);
            if (gateBar.Touched && gateBar.Hand >= 0) ctx.feel?.Invoke(gateBar.Hand, 0.22f, 0.08f);
        }

        // ---- the hare ----

        Transform hare, hareHead;
        ArtLids hareLids;
        readonly Transform[] hareEars = new Transform[2], hareHind = new Transform[2];
        ArtTouch.Soft hareSoft;
        float hareCalm, hareYaw = 200f, hareRest, hareWash = 7f, hareFold;
        int hareStop;
        Vector3 hareNow, hareFrom, hareTo, hareGoal, trod;
        float hareHop = 1f;
        bool hareGoing;
        static readonly float[] Stops = { 9f, 15.5f, 23f, 31f, 39f };
        public Vector3 HareAt => hareNow;
        public float HareCalm => hareCalm;
        public bool HareRuns => hareGoing;

        static Vector3 Stop(int i) { var z = Stops[i]; var x = PathAt(z) - 0.1f; return V(x, Land(x, z), z); }

        void MakeHare()
        {
            hareNow = hareFrom = hareTo = hareGoal = Stop(0);
            hare = Pivot(living, "Hare", hareNow);
            hareHead = Pivot(hare, "Head", V(0f, 0.255f, 0.130f));
            string Coat(Vector3 p) => p.y < 0.062f && p.z > -0.12f || p.y < 0.13f && Mathf.Abs(p.x) < 0.028f && p.z > 0.09f ? "rs-harepale" : Mathf.Sin(p.x * 210f + 2f * Mathf.Sin(p.z * 70f)) * Mathf.Sin(p.z * 160f + p.y * 50f) > 0.72f ? "rs-harepale" : "rs-hare";
            Later("Body", Vector3.zero, m =>
            {
                // A hare that sits: a high round back, long haunches, and a chest held up on straight forelegs.
                new ArtHide()
                    .Ball(V(0f, 0.120f, -0.085f), V(0.082f, 0.105f, 0.115f), 0.05f)
                    .Limb(V(0f, 0.150f, -0.050f), V(0f, 0.175f, 0.090f), 0.080f, 0.058f, 0.05f)
                    .Limb(V(0f, 0.170f, 0.080f), V(0f, 0.240f, 0.128f), 0.050f, 0.036f, 0.04f)
                    .Balls(V(0.056f, 0.095f, -0.060f), V(0.034f, 0.075f, 0.085f), 0.03f)
                    .Limbs(V(0.026f, 0.150f, 0.098f), V(0.027f, 0.016f, 0.120f), 0.024f, 0.0125f, 0.02f)
                    .Skin(m, 0.0105f, Coat).Fur(m, 1900, 0.030f, 0.0075f, 60, Coat, p => V(p.x * 1.2f, -0.45f, -1f), null, 0.11f);
                foreach (var side in new[] { -1f, 1f }) m.Ball("rs-hare", V(side * 0.027f, 0.011f, 0.130f), V(0.014f, 0.011f, 0.024f), 3, 0f, false, 5, 8);
                m.Ball("rs-white", V(0f, 0.095f, -0.200f), V(0.026f, 0.030f, 0.022f), 4, 0.2f, false, 6, 9);
                m.Ball("rs-iron", V(0f, 0.112f, -0.200f), V(0.018f, 0.022f, 0.016f), 5, 0.2f, false, 5, 8);
            }, hare);
            for (var i = 0; i < 2; i++)
            {
                var side = i == 0 ? -1f : 1f;
                hareHind[i] = Pivot(hare, "Foot", V(side * 0.062f, 0.030f, -0.075f));
                Later("Foot", Vector3.zero, m => new ArtHide().Limb(V(0f, -0.010f, -0.030f), V(0f, -0.014f, 0.112f), 0.018f, 0.0135f, 0.01f).Skin(m, 0.0080f, p => "rs-harepale").Fur(m, 160, 0.018f, 0.005f, 62 + i, p => "rs-harepale", p => V(0f, 0f, 1f), null, 0.08f), hareHind[i]);
            }
            var skull = new ArtHide()
                .Ball(V(0f, 0.014f, 0.004f), V(0.038f, 0.040f, 0.050f), 0.02f)
                .Limb(V(0f, 0.012f, 0.020f), V(0f, -0.004f, 0.082f), 0.033f, 0.019f, 0.02f)
                .Balls(V(0.014f, -0.006f, 0.066f), V(0.016f, 0.015f, 0.022f), 0.012f);
            var eye = skull.Eyes(V(0f, 0.021f, 0.024f), V(1f, 0.10f, 0.30f), 0.0122f);
            float Eye(Vector3 p) => (V(Mathf.Abs(p.x), p.y, p.z) - eye.center).magnitude;
            string Face(Vector3 p) => Eye(p) < 0.0165f || p.y < -0.012f || Mathf.Abs(p.x) < 0.010f && p.z > 0.075f && p.y < 0.004f ? "rs-harepale" : "rs-hare";
            Later("Head", Vector3.zero, m =>
            {
                skull.Skin(m, 0.0066f, Face).Fur(m, 900, 0.016f, 0.0052f, 64, Face, p => V(p.x * 3f, 0.1f, -1f), null, 0.09f);
                foreach (var side in new[] { -1f, 1f })
                {
                    // A hare's eye: dark amber with a wide pupil, set at the side of its head.
                    m.Eye(side > 0f ? eye : eye.Other, "rs-pupil", "rs-hareeye", "rs-white", "rs-harepale", new Vector2(0.56f, 0.60f), new ArtMesh.Lids { open = new Vector2(0.88f, 0.74f), square = 2f, hair = 0.40f });
                    for (var k = -1; k <= 1; k++)
                    {
                        Vector3 a = V(side * 0.014f, -0.004f + k * 0.004f, 0.086f), b = V(side * 0.072f, 0.002f + k * 0.016f, 0.074f), t = V(0f, 0.0006f, 0f);
                        m.Quad("rs-white", a - t, a + t, b + t * 0.4f, b - t * 0.4f, a + Vector3.forward);
                    }
                }
                m.Ball("rs-harenose", V(0f, 0.002f, 0.1005f), V(0.0065f, 0.0045f, 0.004f), 0, 0f, false, 4, 7);
            }, hareHead);
            hareLids = new ArtLids(hareHead, eye, "rs-harepale", "rs-pupil", Later);
            for (var i = 0; i < 2; i++)
            {
                var side = i == 0 ? -1f : 1f;
                hareEars[i] = Pivot(hareHead, "Ear", V(side * 0.018f, 0.044f, -0.018f));
                // As long as its head, cupped to the front, black at the tip.
                Later("Ear", Vector3.zero, m => new ArtHide().Limb(V(0f, -0.006f, 0f), V(side * 0.016f, 0.128f, -0.006f), 0.018f, 0.0075f, 0.006f, 1.1f).Cut(V(side * 0.008f, 0.062f, 0.022f), V(0.0115f, 0.056f, 0.0195f), 0.004f)
                    .Skin(m, 0.0055f, p => p.y > 0.112f ? "rs-pupil" : "rs-hare").Fur(m, 260, 0.014f, 0.0038f, 66 + i, p => p.y > 0.112f ? "rs-pupil" : p.z > 0.004f ? "rs-harepale" : "rs-hare", p => V(0f, 1f, 0f), null, 0.05f), hareEars[i]);
            }
            hareSoft = touch.Add("hare", hare, V(0f, 0.17f, -0.09f), V(0f, 0.27f, 0.13f), 0.085f);
        }

        /// It lets itself be stroked by anyone who comes slowly, and goes on to its next place when someone hurries at it.
        void Hare(ArtContext ctx, bool there, float dt)
        {
            var went = W(feet.x - trod.x, feet.z - trod.z).magnitude;
            var fast = dt > 0f && went < 1f ? went / dt : 0f;
            trod = feet;
            var far = W(feet.x - hareNow.x, feet.z - hareNow.z).magnitude;
            hareCalm = Mathf.MoveTowards(hareCalm, hareSoft.Pet, dt * 0.8f);
            hareRest += dt;
            if (!hareGoing && hareCalm < 0.05f && hareRest > 2f && there && far < 3.2f && fast > 1.7f)
            {
                hareStop = hareStop == Stops.Length - 1 || hareStop > 0 && feet.z > hareNow.z ? hareStop - 1 : hareStop + 1;
                hareGoal = Stop(hareStop);
                hareGoing = true;
            }
            if (hareGoing)
            {
                hareHop += dt / 0.30f;
                if (hareHop >= 1f)
                {
                    hareNow = hareFrom = hareTo;
                    hareHop = 0f;
                    var left = W(hareGoal.x - hareNow.x, hareGoal.z - hareNow.z);
                    if (left.magnitude < 0.1f) { hareGoing = false; hareHop = 1f; hareRest = 0f; }
                    else
                    {
                        // It keeps to the way through the wheat.
                        float z = hareNow.z + Mathf.Clamp(left.y, -0.85f, 0.85f), x = PathAt(z) - 0.1f;
                        hareTo = V(x, Land(x, z), z);
                    }
                }
            }
            var leap = hareGoing ? Mathf.Sin(hareHop * Mathf.PI) : 0f;
            hareNow = hareGoing ? Vector3.Lerp(hareFrom, hareTo, hareHop) : hareTo;
            var want = hareYaw;
            if (hareGoing) want = Mathf.Atan2(hareTo.x - hareFrom.x, hareTo.z - hareFrom.z) * Mathf.Rad2Deg;
            else if (there && far < 5f && far > 0.4f) want = Mathf.Atan2(feet.x - hareNow.x, feet.z - hareNow.z) * Mathf.Rad2Deg + 38f;
            hareYaw = Mathf.MoveTowardsAngle(hareYaw, want, dt * (hareGoing ? 540f : 50f));
            hare.localPosition = hareNow + Vector3.up * (0.21f * leap);
            hare.localRotation = Quaternion.Euler(hareGoing ? Mathf.Lerp(-20f, 22f, hareHop) : 0f, hareYaw, 0f);
            for (var i = 0; i < 2; i++) hareHind[i].localRotation = Quaternion.Euler(hareGoing ? 70f * leap : 0f, 0f, 0f);
            // Between hops it washes, nose down and quick.
            hareWash -= dt;
            if (hareWash < -2.6f || hareGoing || hareCalm > 0.1f) hareWash = Chance(9f, 20f);
            var washes = hareWash < 0f ? Smooth(0f, 0.4f, -hareWash) * Smooth(2.6f, 2.2f, -hareWash) : 0f;
            var beside = 0f;
            if (there && far < 5f && !hareGoing) beside = Mathf.Clamp(Mathf.DeltaAngle(hareYaw, Mathf.Atan2(feet.x - hareNow.x, feet.z - hareNow.z) * Mathf.Rad2Deg), -60f, 60f) * 0.4f;
            hareHead.localRotation = Quaternion.Euler(30f * washes + 7f * washes * Mathf.Sin(clock * 17f) + 10f * hareCalm + 1.2f * Mathf.Sin(clock * 9f) * (1f - hareCalm), beside * (1f - washes), 5f * hareCalm * Mathf.Sin(clock * 0.9f));
            hareFold = Mathf.MoveTowards(hareFold, Mathf.Max(hareCalm, hareGoing ? 0.8f : 0f), dt * 4f);
            for (var i = 0; i < 2; i++)
            {
                var side = i == 0 ? -1f : 1f;
                var turns = 34f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(clock * 0.7f + i * 2.1f)), 5f);
                hareEars[i].localRotation = Quaternion.Euler(Mathf.Lerp(-12f, -82f, hareFold), side * turns * (1f - hareFold), -side * Mathf.Lerp(10f, 3f, hareFold));
            }
            var shut = Mathf.Max(hareCalm * 1.1f, Mathf.Repeat(clock, 6.1f) < 0.14f ? 1f : 0f);
            hareLids.Follow(shut, dt);
        }

        // ---- the snails ----

        sealed class Snail { public Transform at, soft; public ArtTouch.Soft shell; public float on, seed, side, hides; }
        readonly List<Snail> snails = new List<Snail>();
        public Vector3 SnailAt(int i) => snails[i].at.position;
        public float SnailHides(int i) => snails[i].hides;

        void MakeSnail(int i)
        {
            var s = new Snail { on = GateAt + (i % 2 == 0 ? -1f : 1f) * (1.5f + i * 0.62f), seed = i * 2.7f, side = Mathf.Lerp(0.5f, 0.85f, Hash(i, 1, 51)) };
            s.at = Pivot(living, "Snail", V(s.on, 0f, Far));
            Later("Shell", Vector3.zero, m =>
            {
                m.Ball("rs-snail", V(0f, 0.0185f, -0.003f), V(0.0105f, 0.0165f, 0.0170f), i, 0.04f, false, 9, 14);
                // The coil: a brown line that winds in on either side.
                foreach (var side in new[] { -1f, 1f })
                    for (var k = 0; k < 34; k++)
                    {
                        Vector3 At(int n) { float a = n * 0.40f, r = 0.0150f * (1f - n / 36f), q = r / 0.0168f; return V(side * 0.0107f * Mathf.Sqrt(Mathf.Max(0f, 1f - q * q)), 0.0185f + Mathf.Sin(a) * r, -0.003f + Mathf.Cos(a) * r); }
                        // Each piece goes a little way into the next, for their ends are open.
                        Vector3 a = At(k), b = At(k + 1), more = (b - a).normalized * 0.0004f;
                        m.Limb("rs-hare", a - more, b + more, 0.0010f, 0.0010f, Vector3.zero, 5);
                    }
            }, s.at);
            s.soft = Pivot(s.at, "Body", Vector3.zero);
            Later("Body", Vector3.zero, m =>
            {
                // One soft body, closed all around: a pointed tail, the foot, the neck and a blunt head.
                new ArtHide()
                    .Limb(V(0f, 0.0018f, -0.034f), V(0f, 0.0045f, 0.020f), 0.0014f, 0.0064f, 0.006f)
                    .Limb(V(0f, 0.0045f, 0.018f), V(0f, 0.0092f, 0.035f), 0.0062f, 0.0046f, 0.006f)
                    .Ball(V(0f, 0.0098f, 0.0375f), V(0.0052f, 0.0046f, 0.0056f), 0.005f)
                    .Skin(m, 0.0020f, _ => "rs-snailsoft");
                foreach (var side in new[] { -1f, 1f })
                {
                    // The long feelers grow out of the head and carry the eyes; the short ones feel the way.
                    m.Limb("rs-snailsoft", V(side * 0.0022f, 0.0110f, 0.0375f), V(side * 0.0070f, 0.0262f, 0.0430f), 0.0014f, 0.0009f, Vector3.zero, 7);
                    m.Ball("rs-iron", V(side * 0.0070f, 0.0265f, 0.0431f), Vector3.one * 0.0014f, 0, 0f, false, 7, 10);
                    m.Limb("rs-snailsoft", V(side * 0.0020f, 0.0085f, 0.0410f), V(side * 0.0036f, 0.0072f, 0.0475f), 0.0010f, 0.0006f, Vector3.zero, 6);
                }
            }, s.soft);
            s.shell = touch.Add("snail", s.at, V(0f, 0.016f, -0.008f), V(0f, 0.016f, 0.008f), 0.012f);
            snails.Add(s);
        }

        /// A hand's breadth in a minute, along the wall; into its shell when touched, and out again when all is quiet.
        void Creep(Snail s, float dt)
        {
            s.hides = Mathf.MoveTowards(s.hides, s.shell.Touched ? 1f : 0f, dt * (s.shell.Touched ? 4f : 0.18f));
            var along = s.on + 0.28f * Mathf.Sin(clock * 0.012f + s.seed);
            var heading = Mathf.Cos(clock * 0.012f + s.seed) >= 0f ? 1f : -1f;
            float y = Mathf.Lerp(Land(along, Far), TopAt(along, Far), s.side), out_ = Thick + 0.05f * (1f - s.side) + 0.010f;
            s.at.localPosition = V(along, y, Far - out_);
            // Its foot is on the wall: up for it is out into the field.
            s.at.localRotation = Quaternion.LookRotation(V(heading, 0.25f * Mathf.Sin(s.seed), 0f).normalized, Vector3.back);
            s.soft.localScale = V(1f, Mathf.Lerp(1f, 0.6f, s.hides), Mathf.Max(0.02f, 1f - 0.8f * s.hides));
        }

        void Company(ArtContext ctx, bool there)
        {
            var dt = ctx.deltaTime;
            Swing(ctx, there, dt);
            Hare(ctx, there, dt);
            foreach (var s in snails) Creep(s, dt);
        }
    }
}
