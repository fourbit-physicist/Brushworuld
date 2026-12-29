using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Art
{
    /// Who is at the café. People sit and drink and turn to one another, the waiter goes his round and waits for whoever is
    /// in his way, a few walk home, a cab stands in the street, and a dog that belongs to nobody comes along. A candle from
    /// one of the tables can be carried into the dark: he wrote that one alone gives the richest yellows.
    public sealed partial class CafeTerrace
    {
        sealed class Moth { public Transform at, left, right; public float seed; public Vector3 where; }

        readonly List<Moth> moths = new List<Moth>();
        Transform dog, dogHead, dogTail, dogEyes;
        Mount horse;
        ArtTouch.Soft dogBack, dogCrown;
        readonly Transform[] rings = new Transform[4];
        readonly float[] ringAge = { 9f, 9f, 9f, 9f };
        int ringNext;
        float ringWait;
        readonly Transform[] paws = new Transform[4];
        Vector2 dogAt = new Vector2(-1.6f, -5.2f);
        float dogSpeed, dogStep, dogYaw = 200f, dogDown = 1f, dogMind, dogPet, dogLong, dogSit, dogWag, dogLean, dogBlink, dogBreath;
        ArtLoose.Thing candle;
        int candleLamp = -1;
        Vector3 candleHome;
        System.Action<int, float, float> feel;
        Vector3 lookingFrom;

        /// For a test: where the dog and the waiter are, and the candle.
        public Vector3 Dog => new Vector3(dogAt.x, Ground(dogAt.x, dogAt.y), dogAt.y);
        public Vector3 Waiter => walkers.Count > 0 ? new Vector3(walkers[0].where.x, Deck, walkers[0].where.y) : Vector3.zero;
        public ArtLoose.Thing Candle => candle;
        public float DogSits => dogSit;
        public int Rings { get { var n = 0; foreach (var r in rings) if (r != null && r.gameObject.activeSelf) n++; return n; } }
        public IEnumerable<Vector2[]> Ways { get { foreach (var w in walkers) yield return w.way; } }
        public int People => sitters.Count + walkers.Count;

        public override bool Follow(string element, out Vector3 at)
        {
            at = default;
            if (!here) return false;
            if (element == "waiter") at = Waiter + Vector3.up * 1.4f;
            else if (element == "dog") at = Dog + Vector3.up * 0.4f;
            else if (element == "candle" && candle != null) at = root.InverseTransformPoint(candle.Position);
            else return false;
            return true;
        }

        // ---- the dog, the horse, the moths ----

        IEnumerable<string> MakeDog()
        {
            dog = Pivot(living, "Dog", Vector3.zero);
            // A farm dog, brown, with a white bib, a white muzzle and white feet. Its hair runs back from the nose and down the legs.
            Vector3 Back(Vector3 p) => V(p.x * 1.5f, -0.35f - Mathf.Max(0f, 0.36f - p.y) * 4f, -1f);
            float Under(Vector3 p) => -0.16f * Smooth(0.40f, 0.27f, p.y) + 0.10f * Smooth(0.44f, 0.50f, p.y);
            string Bib(Vector3 p) => p.z > 0.185f + 0.02f * Mathf.Sin(p.y * 70f) + Mathf.Abs(p.x) * 0.7f && p.y < 0.455f + 0.01f * Mathf.Sin(p.x * 160f) ? "ca-linen" : "ca-dog";
            Later("Body", Vector3.zero, m => new ArtHide()
                .Ball(V(0f, 0.372f, 0.10f), V(0.086f, 0.112f, 0.155f), 0.05f)
                .Limb(V(0f, 0.400f, 0.05f), V(0f, 0.408f, -0.18f), 0.072f, 0.068f, 0.06f, 0.92f)
                .Ball(V(0f, 0.392f, -0.200f), V(0.074f, 0.082f, 0.090f), 0.05f)
                .Balls(V(0.050f, 0.335f, -0.185f), V(0.034f, 0.082f, 0.066f), 0.045f)
                .Balls(V(0.056f, 0.352f, 0.165f), V(0.032f, 0.084f, 0.054f), 0.04f)
                .Ball(V(0f, 0.345f, 0.225f), V(0.050f, 0.066f, 0.045f), 0.05f)
                .Limb(V(0f, 0.415f, 0.185f), V(0f, 0.540f, 0.285f), 0.074f, 0.050f, 0.05f, 0.86f)
                .Skin(m, 0.014f, Bib, Under).Fur(m, 2400, 0.050f, 0.012f, 1, Bib, Back, Under), dog);
            yield return "dog";
            dogHead = Pivot(dog, "Head", V(0f, 0.52f, 0.29f));
            string Mask(Vector3 p) => p.y < -0.004f + 0.24f * (p.z - 0.05f) - Mathf.Abs(p.x) * 0.3f && p.z > 0.035f || Mathf.Abs(p.x) < 0.0065f + 0.05f * Mathf.Max(0f, p.z - 0.06f) && p.y > 0f && p.z > 0.028f ? "ca-linen" : "ca-dog";
            Vector3 Brow(Vector3 p) => V(p.x * 9f, 0.25f - p.z * 4f, -1f);
            float Shaded(Vector3 p) => -0.14f * Smooth(0.0f, -0.03f, p.y) - 0.10f * Smooth(0.018f, 0.006f, V(Mathf.Abs(p.x) - 0.030f, p.y - 0.040f, 0f).magnitude);
            var skull = new ArtHide()
                .Limb(V(0f, -0.045f, -0.035f), V(0f, 0.012f, -0.004f), 0.050f, 0.050f, 0.03f, 0.92f)
                .Ball(V(0f, 0.030f, 0.010f), V(0.054f, 0.049f, 0.060f), 0.03f)
                .Balls(V(0.028f, 0.002f, 0.026f), V(0.028f, 0.033f, 0.036f), 0.022f)
                .Limb(V(0f, 0.006f, 0.050f), V(0f, -0.002f, 0.134f), 0.030f, 0.0205f, 0.028f)
                .Limb(V(0f, -0.024f, 0.030f), V(0f, -0.022f, 0.120f), 0.019f, 0.012f, 0.012f)
                .Balls(V(0.011f, -0.010f, 0.122f), V(0.012f, 0.013f, 0.020f), 0.010f)
                .Balls(V(0.024f, 0.051f, 0.050f), V(0.013f, 0.008f, 0.015f), 0.014f)
                .Cut(V(0f, -0.0215f, 0.125f), V(0.030f, 0.0016f, 0.040f), 0.004f);
            // Its eyes look ahead and a little aside, under the brow.
            var eye = skull.Eyes(V(0.0215f, 0.0370f, 0.026f), V(0.46f, 0.10f, 0.88f), 0.0108f);
            Later("Head", Vector3.zero, m =>
            {
                skull.Skin(m, 0.0075f, Mask, Shaded).Fur(m, 1500, 0.022f, 0.0062f, 2, Mask, Brow, Shaded, 0.10f);
                // The nose: wet leather, with two nostrils.
                new ArtHide().Ball(V(0f, 0.010f, 0.150f), V(0.0155f, 0.0115f, 0.0110f), 0.004f).Balls(V(0.008f, 0.004f, 0.148f), V(0.008f, 0.008f, 0.009f), 0.004f)
                    .Cut(V(0.0072f, 0.008f, 0.160f), V(0.0032f, 0.0032f, 0.0050f), 0.002f).Cut(V(-0.0072f, 0.008f, 0.160f), V(0.0032f, 0.0032f, 0.0050f), 0.002f)
                    .Skin(m, 0.0034f, _ => "ca-iron");
                foreach (var side in new[] { -1f, 1f })
                    // Ears that stand a little and fall over at the tip.
                    new ArtHide().Ball(V(side * 0.043f, 0.074f, -0.004f), V(0.0095f, 0.032f, 0.021f), 0.01f, Quaternion.Euler(0f, 0f, -side * 20f))
                        .Ball(V(side * 0.053f, 0.093f, 0.014f), V(0.0085f, 0.012f, 0.022f), 0.016f, Quaternion.Euler(28f, side * 14f, -side * 20f))
                        .Skin(m, 0.0065f, _ => "ca-hair").Fur(m, 220, 0.020f, 0.006f, 5 + (int)side, _ => "ca-hair", p => p.y > 0.088f ? V(side, -0.5f, 1f) : V(side * 0.5f, 1f, 0f), null, 0.08f);
            }, dogHead);
            yield return "dog";
            dogEyes = Pivot(dogHead, "Eyes", V(0f, eye.center.y, eye.center.z));
            Made("Eyes", Vector3.zero, m =>
            {
                // So dark a brown that the pupil hardly shows in it, between lids of its own fur.
                foreach (var side in new[] { -1f, 1f })
                    m.Eye((side > 0f ? eye : eye.Other).From(V(0f, eye.center.y, eye.center.z)), "ca-pupil", "ca-dogeye", "ca-linen", "ca-dog", Vector2.one * 0.46f);
            }, dogEyes);
            dogTail = Pivot(dog, "Tail", V(0f, 0.42f, -0.275f));
            Later("Tail", Vector3.zero, m => new ArtHide()
                .Limb(V(0f, -0.004f, 0.020f), V(0f, 0.020f, -0.050f), 0.024f, 0.022f, 0.02f)
                .Limb(V(0f, 0.020f, -0.050f), V(0f, 0.062f, -0.105f), 0.022f, 0.020f, 0.02f)
                .Limb(V(0f, 0.062f, -0.105f), V(0f, 0.120f, -0.135f), 0.020f, 0.009f, 0.02f)
                .Skin(m, 0.010f, p => p.y > 0.098f ? "ca-linen" : "ca-dog").Fur(m, 420, 0.052f, 0.010f, 6, p => p.y > 0.098f ? "ca-linen" : "ca-dog", p => V(p.x * 6f, 0.7f - 0.3f * (p.z + 0.1f), -1f), null, 0.30f), dogTail);
            for (var k = 0; k < 4; k++)
            {
                yield return "dog";
                var front = k < 2;
                var n = k;
                paws[k] = Pivot(dog, "Leg", V((k % 2 * 2 - 1) * 0.065f, 0.33f, front ? 0.17f : -0.18f));
                string Sock(Vector3 p) => p.y < -0.235f + 0.012f * Mathf.Sin(p.x * 240f + p.z * 150f) ? "ca-linen" : "ca-dog";
                Later("Leg", Vector3.zero, m =>
                {
                    var leg = new ArtHide();
                    if (front) leg.Limb(V(0f, 0.030f, 0f), V(0f, -0.120f, -0.012f), 0.036f, 0.0235f, 0.02f).Limb(V(0f, -0.120f, -0.012f), V(0f, -0.250f, 0.002f), 0.0225f, 0.0165f, 0.02f).Limb(V(0f, -0.250f, 0.002f), V(0f, -0.305f, 0.012f), 0.0170f, 0.0170f, 0.015f);
                    else leg.Limb(V(0f, 0.030f, -0.004f), V(0f, -0.095f, 0.030f), 0.050f, 0.034f, 0.03f, 0.8f).Limb(V(0f, -0.095f, 0.030f), V(0f, -0.205f, -0.046f), 0.031f, 0.0170f, 0.02f, 0.9f).Limb(V(0f, -0.205f, -0.046f), V(0f, -0.300f, -0.020f), 0.0175f, 0.0160f, 0.012f);
                    var z = front ? 0.022f : -0.006f;
                    leg.Ball(V(0f, -0.312f, z), V(0.0225f, 0.0165f, 0.032f), 0.014f);
                    for (var toe = 0; toe < 4; toe++) leg.Ball(V((toe - 1.5f) * 0.0112f, -0.3165f, z + (toe == 0 || toe == 3 ? 0.022f : 0.030f)), V(0.0070f, 0.0115f, 0.0135f), 0.0045f);
                    leg.Skin(m, 0.0085f, Sock).Fur(m, front ? 620 : 780, 0.028f, 0.0075f, 30 + n, Sock, p => V(p.x, -1f, -0.45f), null, 0.10f);
                }, paws[k]);
            }
        }

        /// It lies by the terrace until someone comes near, gets up, goes along a step behind, and sits down when they stand.
        void Company(ArtContext ctx, bool there)
        {
            var dt = ctx.deltaTime;
            var held = Vector3.zero;
            // An open hand held out near it, low: it comes right up to it.
            var offered = there && ArtTouch.Offered(ctx, dogHead.position, dogMind > 0f ? 1.15f : 0.5f, out held) && held.y - root.TransformPoint(Dog).y < 1.05f;
            var pet = Mathf.Max(dogBack.Pet, dogCrown.Pet);
            dogPet = Mathf.MoveTowards(dogPet, pet, dt * 2.5f);
            if (pet > 0f) dogMind = 25f;
            dogLong = pet > 0.2f ? dogLong + dt : Mathf.Max(0f, dogLong - dt * 0.5f);
            var stop = offered || pet > 0f ? 0.62f : 1.35f;
            var me = new Vector2(feet.x, feet.z);
            var to = me - dogAt;
            var far = to.magnitude;
            if (far < 2.6f || dogMind > 0f && far < 14f) dogMind = far < 2.6f ? 25f : dogMind - dt;
            if (there && ArtTouch.Beckons(ctx, root.TransformPoint(Dog), 6f)) dogMind = 25f;
            var want = 0f;
            Vector2 way = Vector2.zero;
            if (dogMind > 0f && far > stop && !dogBack.Touched && !dogCrown.Touched)
            {
                way = to / far;
                want = Mathf.Clamp((far - stop + 0.25f) * 0.9f, 0.4f, 2.1f);
                // Around whatever stands in the way: the first side that is open.
                for (var k = 0; k < 9; k++)
                {
                    var a = (k + 1) / 2 * 0.42f * (k % 2 == 0 ? 1f : -1f);
                    var tried = new Vector2(way.x * Mathf.Cos(a) - way.y * Mathf.Sin(a), way.x * Mathf.Sin(a) + way.y * Mathf.Cos(a));
                    var next = dogAt + tried * 0.32f;
                    if (!Walkable(next.x, next.y)) { if (k == 8) want = 0f; continue; }
                    way = tried;
                    break;
                }
            }
            dogSpeed = Mathf.MoveTowards(dogSpeed, dogDown < 0.4f ? want : 0f, dt * 3f);
            if (dogSpeed > 0.02f && way != Vector2.zero)
            {
                var next = dogAt + way * (dogSpeed * dt);
                if (Walkable(next.x, next.y)) dogAt = next;
                dogYaw = Mathf.LerpAngle(dogYaw, Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg, 1f - Mathf.Exp(-dt * 6f));
            }
            dogDown = Mathf.MoveTowards(dogDown, dogMind > 0f || want > 0f ? 0f : 1f, dt * 0.9f);
            dogStep += dogSpeed * dt * 9f;
            var going = Mathf.Clamp01(dogSpeed / 0.7f);
            var low = Smooth(0f, 1f, dogDown);
            // Petted a while, it sits down to have more of it, and leans its weight on the hand.
            dogSit = Mathf.MoveTowards(dogSit, dogLong > 3.5f && dogSpeed < 0.02f && dogDown < 0.1f ? 1f : 0f, dt * 1.6f);
            var sit = Smooth(0f, 1f, dogSit);
            var by = dogCrown.Touched ? dogCrown.At : dogBack.Touched ? dogBack.At : held;
            var side = by != Vector3.zero ? Mathf.Clamp(dog.InverseTransformPoint(by).x * 9f, -1f, 1f) : 0f;
            dogLean = Mathf.Lerp(dogLean, side * dogPet, 1f - Mathf.Exp(-dt * 3.5f));
            var gladly = Mathf.Max(dogPet, offered ? 0.4f : 0f);
            dogWag += dt * (far < 3f || gladly > 0f ? Mathf.Lerp(9f, 17f, gladly) : 1.4f);
            var wiggle = 4f * gladly * Mathf.Sin(dogWag) * (1f - 0.5f * sit);
            dog.localPosition = V(dogAt.x, Ground(dogAt.x, dogAt.y) - 0.07f * sit - 0.22f * low + 0.012f * going * Mathf.Abs(Mathf.Sin(dogStep)) + 0.004f * low * Mathf.Sin(clock * 1.9f), dogAt.y);
            dog.localRotation = Quaternion.Euler(-26f * sit, dogYaw + wiggle, -7f * dogLean);
            dog.localPosition += dog.localRotation * V(0.03f * dogLean, 0f, 0f);
            for (var k = 0; k < 4; k++)
                paws[k].localRotation = Quaternion.Euler(Mathf.Lerp((k == 0 || k == 3 ? 28f : -28f) * going * Mathf.Sin(dogStep) + (k < 2 ? 26f : -52f) * sit, k < 2 ? -84f : -78f, low), 0f, k < 2 ? 0f : (k == 2 ? -14f : 14f) * sit);
            // It looks at whoever is near, and the tail says what it thinks of them.
            var look = Mathf.Clamp(Mathf.DeltaAngle(dogYaw, Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg), -65f, 65f) * (far < 4f ? 1f : 0f);
            var face = Quaternion.Euler(Mathf.Lerp(far < 4f ? -14f : 4f, 22f, low), look * (1f - low * 0.6f), 6f * Mathf.Sin(clock * 0.6f) * (far < 2f ? 1f : 0f));
            if (by != Vector3.zero && (offered || dogPet > 0.05f))
            {
                // Up into the hand: the nose goes to one that is held out, the crown to one that lies on it.
                var there_ = dog.InverseTransformPoint(by) - dogHead.localPosition;
                var turn = Mathf.Clamp(Mathf.Atan2(there_.x, Mathf.Max(there_.z, 0.12f)) * Mathf.Rad2Deg, -50f, 50f);
                var nose = Quaternion.Euler(-Mathf.Clamp(Mathf.Atan2(there_.y, 0.3f) * Mathf.Rad2Deg, -20f, 42f), turn, 0f);
                var push = Quaternion.Euler(-16f + 3f * Mathf.Sin(clock * 2.1f) + 22f * sit, turn * 0.45f, -13f * dogLean + 5f * Mathf.Sin(clock * 1.3f));
                face = Quaternion.Slerp(nose, push, dogPet * 1.4f);
            }
            dogHead.localRotation = Quaternion.Slerp(dogHead.localRotation, face, dt > 0f ? 1f - Mathf.Exp(-dt * 4f) : 1f);
            // Its eyes close for as long as it is good.
            dogBlink = Mathf.MoveTowards(dogBlink, dogCrown.Pet > 0.5f || Mathf.Repeat(clock, 4.3f) < 0.12f ? 1f : 0f, dt * (dogPet > 0.3f ? 3f : 14f));
            dogEyes.localScale = new Vector3(1f, Mathf.Lerp(1f, 0.12f, dogBlink), 1f);
            dogBreath -= dt;
            if (there && ctx.play != null && dogBreath <= 0f && gladly > 0.15f)
            {
                var pants = dogPet > 0.3f;
                var c = Clip((pants ? "dog-pant-" : "dog-sniff-") + chance.Next(2));
                dogBreath = pants ? Chance(2.2f, 3.4f) : Chance(1.6f, 3f);
                if (c != null) ctx.play(c, dogHead.position, pants ? 0.34f : 0.42f, Chance(0.95f, 1.06f), 0.6f);
            }
            dogTail.localRotation = Quaternion.Euler(18f * low - 20f * sit, (far < 3f || gladly > 0f ? Mathf.Lerp(30f, 46f, gladly) : 5f) * Mathf.Sin(dogWag) * (1f - 0.6f * low), 0f);
        }

        void MakeCab()
        {
            // It stands in the street beyond the terrace, the horse toward the square.
            var cab = Pivot(living, "Cab", V(-2.3f, 0f, -28.6f));
            Later("Cab body", Vector3.zero, m =>
            {
                m.Box("ca-coat", V(0f, 1.05f, -0.2f), new Vector3(1.2f, 0.7f, 1.5f));
                m.Box("ca-red", V(0f, 1.42f, -0.2f), new Vector3(1.26f, 0.05f, 1.56f));
                m.Loft("ca-coat", new[] { V(0f, 1.4f, -0.95f), V(0f, 2.05f, -0.85f), V(0f, 2.25f, -0.35f), V(0f, 2.18f, 0.1f) }, new[] { W(0.62f, 0.06f), W(0.62f, 0.07f), W(0.62f, 0.07f), W(0.60f, 0.05f) }, V(0f, 0.6f, 1f), 14, 4);
                m.Box("ca-coat", V(0f, 1.35f, 0.85f), new Vector3(0.9f, 0.12f, 0.5f));
                foreach (var z in new[] { -0.75f, 0.85f })
                    for (var side = -1; side <= 1; side += 2)
                    {
                        var r = z < 0f ? 0.55f : 0.42f;
                        var hub = V(side * 0.72f, r, z);
                        for (var k = 0; k < 14; k++)
                        {
                            Vector3 O(int q) => hub + V(0f, Mathf.Cos(q * 0.4488f), Mathf.Sin(q * 0.4488f)) * r;
                            m.Bar("ca-iron", O(k), O(k + 1), 0.05f);
                            if (k % 2 == 0) m.Bar("ca-red", hub, O(k), 0.03f);
                        }
                        m.Ball("ca-iron", hub, V(0.07f, 0.07f, 0.07f), 0, 0f, false, 5, 8);
                    }
                for (var side = -1; side <= 1; side += 2)
                {
                    m.Limb("ca-door", V(side * 0.42f, 0.85f, 0.95f), V(side * 0.36f, 1.0f, 3.2f), 0.035f, 0.025f, Vector3.zero, 7);
                    m.Turned("ca-flame", V(side * 0.66f, 1.45f, 0.62f), new[] { W(0.05f, 0f), W(0.07f, 0.16f), W(0.02f, 0.18f) }, 6);
                }
            }, cab);
            Shine(V(-2.3f, 1.6f, -27.7f), 0.8f, 5f);
            var (body, neck, tail) = MakeHorse(cab, V(0f, 0f, 2.35f));
            horse = Tame(body, neck, tail);
        }

        void MakeMoth(int i)
        {
            var o = new Moth { seed = i * 2.6f, at = Pivot(living, "Moth", lantern), where = lantern + V(-0.5f, 0f, 0f) };
            Transform Wing(float side)
            {
                var p = Pivot(o.at, "Wing", Vector3.zero);
                Made("Wing", Vector3.zero, m => m.Sheet("ca-straw", V(0f, 0f, 0.012f), V(side * 0.030f, 0f, 0.020f), V(side * 0.026f, 0f, -0.012f), V(0f, 0f, -0.016f)), p);
                return p;
            }
            o.left = Wing(-1f);
            o.right = Wing(1f);
            moths.Add(o);
        }

        // ---- everything, one at each step ----

        protected override IEnumerable<string> Live(ArtScene s)
        {
            var i = 0;
            var chairs = Chairs(out var taken);
            foreach (var chair in chairs)
            {
                if (i >= taken) break;
                MakeSitter(chair, i++);
                yield return "guest";
            }
            MakeWalker(0, true, false, Round, 0.85f);
            yield return "waiter";
            MakeWalker(1, false, false, new[] { new Vector2(-3.1f, -14.2f), new Vector2(-9.8f, -8f), new Vector2(-19f, -9f), new Vector2(-22.4f, -30f), new Vector2(-22.4f, -58f) }, 0.75f);
            yield return "passer-by";
            MakeWalker(2, false, true, new[] { new Vector2(-2.6f, -13.7f), new Vector2(-9.3f, -7.5f), new Vector2(-19f, -8.2f), new Vector2(-21.8f, -20.5f), new Vector2(-21.7f, -30f), new Vector2(-21.7f, -58f) }, 0.75f);
            yield return "passer-by";
            MakeWalker(3, false, false, new[] { new Vector2(-1.5f, -16.8f), new Vector2(-4.0f, -25f), new Vector2(-4.0f, -57.5f), new Vector2(-6.5f, -66f) }, 0.95f);
            yield return "passer-by";
            MakeWalker(4, false, true, new[] { new Vector2(-1.0f, -20.5f), new Vector2(0.1f, -25.5f), new Vector2(0.1f, -31f), new Vector2(-0.6f, -36f), new Vector2(-1f, -64f) }, 0.7f);
            yield return "passer-by";
            foreach (var part in MakeDog()) yield return part;
            dogBack = touch.Add("dog-back", dog, V(0f, 0.38f, -0.2f), V(0f, 0.42f, 0.2f), 0.10f);
            dogCrown = touch.Add("dog-head", dogHead, V(0f, 0.02f, -0.02f), V(0f, 0f, 0.10f), 0.075f);
            yield return "dog";
            MakeCab();
            yield return "cab";
            for (var k = 0; k < 7; k++) MakeMoth(k);
            yield return "moths";
            foreach (var part in Hang()) yield return part;
            // Water moves away from a hand in rings.
            var pool = Pivot(living, "Basin", Basin);
            for (var k = 0; k < rings.Length; k++)
            {
                rings[k] = Pivot(pool, "Ring", Vector3.zero);
                Made("Ring", Vector3.zero, m => m.Grid("ca-water", 4, 40, (u, v) => V(Mathf.Cos(v * 6.2832f) * (0.90f + 0.10f * u), 0.020f * Mathf.Sin(u * Mathf.PI), Mathf.Sin(v * 6.2832f) * (0.90f + 0.10f * u)), (u, v) => new Vector2(v * 2f, u * 0.2f), p => Vector3.up), rings[k]);
                rings[k].gameObject.SetActive(false);
            }
            yield return "water";
            loose = new ArtLoose(at =>
            {
                var there = root.InverseTransformPoint(at);
                return root.TransformPoint(new Vector3(there.x, OnTable(there) ?? Ground(there.x, there.z), there.z)).y;
            });
            candleHome = V(Tables[0].x - 0.13f, 0.733f + Floor(Tables[0]), Tables[0].y - 0.02f);
            var lit = Made("Candle", candleHome + Vector3.up * 0.075f, m =>
            {
                m.Turned("ca-iron", V(0f, -0.075f, 0f), new[] { W(0.055f, 0f), W(0.062f, 0.012f), W(0.018f, 0.014f), W(0.018f, 0.035f) }, 14);
                m.Turned("ca-linen", V(0f, -0.045f, 0f), new[] { W(0.013f, 0f), W(0.012f, 0.12f), W(0.001f, 0.123f) }, 10);
                m.Loft("ca-flame", new[] { V(0f, 0.080f, 0f), V(0f, 0.094f, 0f), V(0f, 0.112f, 0f), V(0f, 0.132f, 0f) }, new[] { W(0.002f, 0.002f), W(0.009f, 0.009f), W(0.006f, 0.006f), W(0.001f, 0.001f) }, Vector3.up, 9, 3);
            });
            candle = loose.Add("candle", lit, 0.3f, new Vector3(0.11f, 0.15f, 0.11f), Vector3.zero, true, V(0f, -0.02f, 0f));
            for (var k = 0; k < 4; k++)
            {
                var t = Tables[k == 0 ? 0 : k];
                var n = k;
                var glass = Made("Glass", V(t.x + 0.02f, 0.733f + Floor(t) + 0.06f, t.y - 0.15f), m => Glass(m, V(0f, -0.06f, 0f), n));
                loose.Add("glass-" + k, glass, 0.2f, new Vector3(0.09f, 0.13f, 0.09f), Vector3.zero, true);
            }
            loose.Taken = (thing, hand) => feel?.Invoke(hand, 0.4f, 0.05f);
            yield return "candle";
            lock (lamps) lamps.Add(new Lamp { at = candleHome + Vector3.up * 0.15f, color = new Color(1f, 0.66f, 0.24f), reach = CandleReach });
        }

        const float CandleReach = 4.5f;

        /// The top of a table under a point, or nothing: what is let go above one stays on it.
        static float? OnTable(Vector3 at)
        {
            foreach (var t in Tables)
                if ((t - new Vector2(at.x, at.z)).sqrMagnitude < 0.10f && at.y > Floor(t) + 0.55f) return Floor(t) + 0.735f;
            return null;
        }

        static readonly Vector3 Basin = new Vector3(-3f, 0.56f, -68f);

        /// A hand in the fountain: rings go out from it, and it is felt as a cool flutter.
        void Water(ArtContext ctx, bool there)
        {
            var dt = ctx.deltaTime;
            ringWait -= dt;
            for (var h = 0; h < 2 && there && ringWait <= 0f; h++)
            {
                var hand = h == 0 ? ctx.left : ctx.right;
                if (!hand.tracked) continue;
                var at = root.InverseTransformPoint(hand.position) - Basin;
                if (at.y > 0.03f || at.y < -0.4f || at.x * at.x + at.z * at.z > 1.25f * 1.25f) continue;
                ringWait = 0.38f;
                rings[ringNext].localPosition = V(at.x, 0.006f, at.z);
                ringAge[ringNext] = 0f;
                ringNext = (ringNext + 1) % rings.Length;
                ctx.feel?.Invoke(h, 0.14f, 0.16f);
                var c = Clip("dip-" + chance.Next(3));
                if (c != null) ctx.play?.Invoke(c, hand.position, 0.5f, Chance(0.9f, 1.1f), 0.8f);
            }
            for (var k = 0; k < rings.Length; k++)
            {
                ringAge[k] += dt;
                // Never past the stone: a ring ends where it reaches it.
                var room = 1.24f - new Vector2(rings[k].localPosition.x, rings[k].localPosition.z).magnitude;
                var wide = 0.05f + 0.42f * ringAge[k];
                var on = ringAge[k] < 1.7f && wide < room;
                if (rings[k].gameObject.activeSelf != on) rings[k].gameObject.SetActive(on);
                if (on) rings[k].localScale = new Vector3(wide, Mathf.Lerp(1f, 0.1f, ringAge[k] / 1.7f), wide);
            }
        }

        // ---- the stars that hang ----

        sealed class Hung { public Transform at; public Vector3 way; public float size, seed, open; }
        readonly List<Hung> hung = new List<Hung>();

        /// Each star of any size, by itself, so that it can open when it is looked at.
        IEnumerable<string> Hang()
        {
            for (var i = 0; i < heavens.Length; i++)
            {
                var k = i;
                var star = heavens[i];
                var at = Pivot(living, "Star", painter + star.way * star.far);
                at.localRotation = Quaternion.LookRotation(star.way);
                Made("Star", Vector3.zero, m => ArtHeavens.Flower(m, k, k % 4 == 1 ? "ca-star-gold" : "ca-star", k % 3 == 0 ? "ca-star-pale" : "ca-star-petal"), at);
                hung.Add(new Hung { at = at, way = star.way, size = star.wide * star.far, seed = k });
                yield return "star";
            }
        }

        void Kindle(bool there)
        {
            var from = there ? root.InverseTransformPoint(lookingFrom) : painter;
            foreach (var s in hung)
            {
                var off = Vector3.Angle((s.at.localPosition - from).normalized, gaze) * Mathf.Deg2Rad;
                s.open = Mathf.Lerp(s.open, there ? settled * Smooth(0.20f, 0.05f, off) : 0f, 0.06f);
                s.at.localScale = Vector3.one * (s.size * (1f + 0.05f * Mathf.Sin(clock * (0.5f + 0.13f * (s.seed % 7f)) + s.seed)) * (1f + 0.35f * s.open));
                s.at.localRotation = Quaternion.LookRotation(s.way) * Quaternion.Euler(0f, 0f, 7f * Mathf.Sin(clock * 0.17f + s.seed));
            }
        }

        void Vanish()
        {
            sitters.Clear();
            walkers.Clear();
            moths.Clear();
            candle = null;
            feel = null;
            dogMind = dogSpeed = 0f;
            dogDown = 1f;
            dogPet = dogLong = dogSit = dogLean = 0f;
            hung.Clear();
        }

        protected override IEnumerable<System.Action> First(ArtContext none, Vector3 head)
        {
            yield return () => { foreach (var s in sitters) Heed(s, 0f); };
            yield return () => { foreach (var w in walkers) Go(w, 0f); };
            yield return () => Company(none, false);
            yield return () => Stand(horse, none, false);
            yield return () => Water(none, false);
        }

        protected override void Moment(ArtContext ctx, bool there, Vector3 head)
        {
            feel = ctx.feel;
            lookingFrom = there ? ctx.head.position : default;
            var dt = ctx.deltaTime;
            foreach (var s in sitters) Heed(s, dt);
            foreach (var w in walkers) Go(w, dt);
            if (there) Rustle(ctx);
            Company(ctx, there);
            Stand(horse, ctx, there);
            Water(ctx, there);
            Kindle(there);
            foreach (var o in moths)
            {
                float a = clock * (1.6f + 0.3f * Mathf.Sin(o.seed)) + o.seed * 3f, r = 0.36f + 0.20f * Mathf.Sin(clock * 1.7f + o.seed * 5f);
                var to = lantern + V(Mathf.Cos(a) * r, 0.20f * Mathf.Sin(clock * 2.3f + o.seed * 2f) - 0.1f, Mathf.Sin(a) * r);
                o.at.localPosition = to;
                if ((to - o.where).sqrMagnitude > 1e-7f) o.at.localRotation = Quaternion.LookRotation(to - o.where);
                o.where = to;
                var beat = 58f * Mathf.Sin(clock * 46f + o.seed);
                o.right.localRotation = Quaternion.Euler(0f, 0f, beat);
                o.left.localRotation = Quaternion.Euler(0f, 0f, -beat);
            }
            if (candle != null)
            {
                // Its light goes where it goes. The lamps are sorted as the person walks, so it is found by its reach.
                var flicker = 1f + 0.10f * Mathf.Sin(clock * 13f) + 0.07f * Mathf.Sin(clock * 21f + 1f);
                for (candleLamp = 0; candleLamp < lamps.Count && lamps[candleLamp].reach != CandleReach; candleLamp++) { }
                if (candleLamp < lamps.Count)
                    lamps[candleLamp] = new Lamp { at = root.InverseTransformPoint(candle.Position) + Vector3.up * 0.16f, color = new Color(1f, 0.66f, 0.24f) * ((candle.Held ? 1.7f : 0.8f) * flicker), reach = CandleReach };
            }
            Blob(0, Dog + Vector3.up * 0.15f, 0.2f);
            Blob(1, Waiter + Vector3.up * 0.25f, 0.24f);
            if (there) Hear(ctx);
        }

        // ---- what is heard ----

        protected override IEnumerable<string> Voices()
        {
            foreach (var one in new[] { "air", "trees", "cafe-music", "cafe-talk", "bell-0", "bell-1", "cafe-water" }) yield return one;
            foreach (var one in new[] { "coat-0", "coat-1", "coat-2", "coat-3", "dog-pant-0", "dog-pant-1", "dog-sniff-0", "dog-sniff-1", "horse-0", "horse-1", "horse-2", "dip-0", "dip-1", "dip-2" }) yield return one;
            for (var i = 0; i < 8; i++)
                foreach (var one in new[] { "path-", "stone-" }) yield return one + i;
        }

        AudioSource wind, leaves, music, talk, water;
        float nextBell = 35f;
        bool listening;

        void Hear(ArtContext ctx)
        {
            if (ctx.loop == null || ctx.play == null) return;
            var dt = ctx.deltaTime;
            if (!listening)
            {
                listening = true;
                wind = Begin(ctx, "air", null, 0f);
                leaves = Begin(ctx, "trees", V(Trees[0].x, 6f, Trees[0].y), 3f);
                music = Begin(ctx, "cafe-music", V(6.6f, 1.6f, -6.2f), 2.5f);
                talk = Begin(ctx, "cafe-talk", V(1.0f, 1.3f, -12.8f), 2.2f);
                water = Begin(ctx, "cafe-water", V(-3f, 0.8f, -68f), 1.6f);
                Shod(Clips("stone", 8), Clips("path", 8));
            }
            var under = ctx.reading ? 0.45f : 1f;
            var inside = InRoom(feet.x, feet.z) ? 1f : 0f;
            Lean(wind, 0.13f * ArtBreeze.Calm * under * (1f - 0.7f * inside), 2f, dt);
            Lean(leaves, 0.35f * ArtBreeze.Calm * under * (1f - 0.8f * inside), 2f, dt);
            Lean(music, Mathf.Lerp(0.42f, 0.62f, inside) * under, 2f, dt);
            Lean(talk, 0.55f * under * (1f - 0.4f * inside), 2f, dt);
            Lean(water, 0.7f * under, 2f, dt);
            nextBell -= dt;
            if (nextBell <= 0f)
            {
                nextBell = Chance(80f, 150f);
                var c = Clip("bell-" + chance.Next(2));
                if (c != null) ctx.play(c, root.TransformPoint(V(-4.6f, 19f, End - 4f)), 0.5f * under, 1f, 16f);
            }
            Step(ctx);
        }

        protected override void Hushed()
        {
            wind = leaves = music = talk = water = null;
            listening = false;
        }
    }
}
