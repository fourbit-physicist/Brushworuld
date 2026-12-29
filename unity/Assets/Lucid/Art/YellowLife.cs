using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Art
{
    /// Who is about on the square: the people he put on the canvas, his friend the postman at his door beyond the bridge, the
    /// gas company's horse with its cart of sand, the grocer's hens, swifts over the roofs, and the train. Upstairs the windows
    /// open to a hand, and in the studio a canvas stands ready with a brush beside it.
    public sealed partial class YellowHouse
    {
        sealed class Hen
        {
            public Transform at, head, left, right;
            public ArtTouch.Soft back;
            public Vector2 where, goal;
            public float yaw, speed, step, wait, peck, seed, calm, fright, say;
        }

        sealed class Swift { public Transform at, left, right; public float seed, wide, high, pace; public Vector3 where; }
        sealed class Puff { public Transform at; public float age = 99f, seed; public Vector3 drift; }

        /// A window with two leaves inside and, where it has them, two shutters outside.
        sealed class Casement { public Transform left, right, outLeft, outRight; public Vector3 middle; public float open, want, ajar; public ArtTouch.Soft bar; }

        readonly List<Hen> hens = new List<Hen>();
        readonly List<Swift> swifts = new List<Swift>();
        readonly List<Puff> puffs = new List<Puff>();
        readonly List<Casement> casements = new List<Casement>();
        readonly List<Transform> cars = new List<Transform>();
        Mount horse;
        Transform rods;
        float trainAt = 60f, trainRests = 0f, puffed;
        const float TrainPace = 7.5f, TrainEnd = 105f, CarLong = 6.4f;
        static readonly Vector2 HenYard = new Vector2(-21.5f, 15.6f);
        static readonly Vector3 HorseAt = new Vector3(8.4f, 0f, 12.6f);
        const float HorseTurn = 262f;
        static readonly Vector3 Postman = new Vector3(-4.7f, 0f, 96.2f);
        ArtLoose.Thing brush;
        readonly List<ArtLoose.Thing> fruit = new List<ArtLoose.Thing>();
        readonly List<Vector3> fruitHome = new List<Vector3>();
        int eaten;
        System.Action<int, float, float> feel;

        // ---- for tests ----

        public IEnumerable<Vector2[]> Ways { get { foreach (var w in walkers) yield return w.way; } }
        public Vector3 NearestHen(Vector3 to) { var best = Vector3.zero; var far = float.MaxValue; foreach (var h in hens) { var at = V(h.where.x, 0f, h.where.y); if ((at - to).sqrMagnitude >= far) continue; far = (at - to).sqrMagnitude; best = at; } return best; }
        public float TrainAt => trainAt;
        public bool TrainRuns => trainRests <= 0f;
        public float WindowOpen(int i) => casements[i].open;
        public ArtLoose.Thing Brush => brush;
        public ArtLoose.Thing Fruit => fruit[0];
        public int Eaten => eaten;
        public float PostmanSees { get { foreach (var s in sitters) if (s.place == Postman) return s.met; return 0f; } }
        public int Dabbed => dabbed;
        public Vector3 Muzzle => horse.head.Find("Skull").TransformPoint(V(0f, -0.06f, 0.52f));
        public Vector3 CanvasAt(float x, float y, float off) => root.TransformPoint(CanvasMiddle + canvasRight * (x * CanvasHalf.x) + canvasUp * (y * CanvasHalf.y) + canvasOut * off);
        public Vector3 PaletteAt(int k) => root.TransformPoint(Blobbed(k));
        public static readonly Vector3 BrushTip = new Vector3(0f, 0f, 0.13f);

        public override bool Follow(string element, out Vector3 at)
        {
            at = default;
            if (!here) return false;
            if (element == "train" && trainRests <= 0f) at = V(Mathf.Clamp(trainAt, -TrainEnd, TrainEnd), Rails + 2.4f, 84f);
            else if (element == "hens" && hens.Count > 0) at = V(hens[0].where.x, 0.35f, hens[0].where.y);
            else return false;
            return true;
        }

        // ---- people ----

        void MakePostman()
        {
            var s = new Sitter { seed = 5.3f, yaw = 90f, place = Postman, at = Pivot(living, "Postman", Postman) };
            s.at.localRotation = Quaternion.Euler(0f, 90f, 0f);
            Later("Legs", Vector3.zero, m =>
            {
                for (var side = -1; side <= 1; side += 2)
                {
                    m.Limb("yh-uniform", V(side * 0.09f, 0.98f, 0f), V(side * 0.12f, 0.08f, 0f), 0.095f, 0.062f, V(0f, 0f, 0.015f), 11);
                    m.Ball("yh-iron", V(side * 0.125f, 0.05f, 0.06f), V(0.05f, 0.05f, 0.14f), 0, 0f, false, 6, 10);
                }
                m.Loft("yh-uniform", new[] { V(0f, 0.72f, 0f), V(0f, 0.90f, 0.01f), V(0f, 1.04f, 0.01f), V(0f, 1.11f, 0.01f) }, new[] { W(0.225f, 0.185f), W(0.205f, 0.17f), W(0.19f, 0.155f), W(0.13f, 0.095f) }, Vector3.up, 18, 3);
            }, s.at);
            s.top = Pivot(s.at, "Top", V(0f, 1.04f, 0f));
            Later("Coat", Vector3.zero, m =>
            {
                Upper(m, "yh-uniform", 0, 0, 7f, false);
                // Two rows of brass buttons, a collar and cuffs with gold on them.
                for (var k = 0; k < 5; k++)
                    for (var side = -1; side <= 1; side += 2) m.Ball("yh-gold", V(side * 0.062f, 0.06f + 0.085f * k, 0.122f + 0.004f * Mathf.Sin(k * 1.2f)), Vector3.one * 0.0125f, 0, 0f, false, 5, 8);
                m.Turned("yh-uniform", V(0f, 0.535f, 0f), new[] { W(0.075f, 0f), W(0.072f, 0.055f), W(0.060f, 0.058f) }, 14);
                m.Turned("yh-gold", V(0f, 0.578f, 0f), new[] { W(0.0745f, 0f), W(0.0745f, 0.010f) }, 14);
                foreach (var side in new[] { -1f, 1f })
                    for (var k = 0; k < 3; k++) m.Bar("yh-gold", V(side * 0.20f, -0.015f + 0.022f * k, 0.075f), V(side * 0.262f, -0.015f + 0.022f * k, 0.055f), 0.008f);
                // The cap, with its band, its peak and the word on it.
                m.Turned("yh-uniform", V(0f, 0.782f, 0f), new[] { W(0.093f, 0f), W(0.096f, 0.055f), W(0.112f, 0.085f), W(0.08f, 0.108f), W(0.001f, 0.112f) }, 18);
                foreach (var up in new[] { 0.786f, 0.822f }) m.Turned("yh-gold", V(0f, up, 0f), new[] { W(0.0955f, 0f), W(0.0985f, 0.002f), W(0.0965f, 0.005f) }, 28);
                // POSTES, a few strokes a letter, around the front of it.
                var word = new[] { "00 04 04 24 24 22 22 02", "00 04 04 24 24 20 20 00", "00 20 20 22 22 02 02 04 04 24", "04 24 14 10", "20 00 00 04 04 24 02 12", "00 20 20 22 22 02 02 04 04 24" };
                for (var k = 0; k < word.Length; k++)
                {
                    var at = word[k].Split(' ');
                    Vector3 On(string p)
                    {
                        float turn = -((k - 2.5f) * 0.0215f + (p[0] - '0' - 1) * 0.0068f) / 0.099f;
                        return V(Mathf.Sin(turn) * 0.0995f, 0.7955f + (p[1] - '0') * 0.0052f, Mathf.Cos(turn) * 0.0995f);
                    }
                    for (var p = 0; p + 1 < at.Length; p += 2) m.Limb("yh-gold", On(at[p]), On(at[p + 1]), 0.0019f, 0.0019f, Vector3.zero, 5);
                }
                m.Loft("yh-iron", new[] { V(0f, 0.784f, 0.075f), V(0f, 0.776f, 0.125f), V(0f, 0.764f, 0.150f) }, new[] { W(0.085f, 0.006f), W(0.075f, 0.006f), W(0.03f, 0.004f) }, V(0f, -0.2f, 1f), 12, 3);
            }, s.top);
            ArtFaces.Put(s.top, ArtFaces.Postman, 5.3f);
            s.shoulder = touch.Add("postman", s.top, V(-0.24f, 0.05f, 0.03f), V(0.24f, 0.40f, 0.03f), 0.12f);
            sitters.Add(s);
        }

        // ---- the horse and its cart ----

        void MakeCart()
        {
            var cart = Pivot(living, "Cart", HorseAt);
            cart.localRotation = Quaternion.Euler(0f, HorseTurn, 0f);
            var (body, neck, tail) = MakeHorse(cart, Vector3.zero);
            Later("Cart body", Vector3.zero, m =>
            {
                const float Z = -2.75f;
                // A high two-wheeled tip cart, painted blue, and heaped with sand from the trench.
                foreach (var side in new[] { -1f, 1f })
                {
                    for (var k = 0; k < 4; k++) m.Board("yh-cart", V(side * 0.62f, 0.98f + 0.165f * k, Z), new Vector3(0.045f, 0.155f, 1.9f));
                    foreach (var z in new[] { -0.8f, 0f, 0.8f }) m.Board("yh-cart", V(side * 0.66f, 1.22f, Z + z), new Vector3(0.05f, 0.72f, 0.07f));
                    var hub = V(side * 0.82f, 0.74f, Z);
                    for (var k = 0; k < 28; k++)
                    {
                        Vector3 O(int q, float r) => hub + V(0f, Mathf.Cos(q * 0.2244f), Mathf.Sin(q * 0.2244f)) * r;
                        m.Bar("yh-red", O(k, 0.69f), O(k + 1, 0.69f), 0.085f);
                        m.Bar("yh-iron", O(k, 0.735f), O(k + 1, 0.735f), 0.035f);
                        if (k % 2 == 0) m.Bar("yh-red", hub, O(k, 0.68f), 0.045f);
                    }
                    m.Limb("yh-red", hub - V(0.09f, 0f, 0f), hub + V(0.09f, 0f, 0f), 0.10f, 0.09f, Vector3.zero, 12);
                    m.Limb("yh-cart", V(side * 0.50f, 0.95f, Z + 1.0f), V(side * 0.38f, 1.06f, 0.62f), 0.045f, 0.032f, Vector3.zero, 9);
                }
                for (var k = 0; k < 4; k++) foreach (var z in new[] { -0.95f, 0.95f }) m.Board("yh-cart", V(0f, 0.98f + 0.165f * k, Z + z), new Vector3(1.24f, 0.155f, 0.045f));
                m.Board("yh-wood", V(0f, 0.90f, Z), new Vector3(1.3f, 0.06f, 2.0f));
                m.Bar("yh-iron", V(-0.85f, 0.74f, Z), V(0.85f, 0.74f, Z), 0.07f);
                m.Grid("yh-sand", 18, 24, (u, v) => { float x = (u - 0.5f) * 1.2f, z = (v - 0.5f) * 1.86f; return V(x, 1.46f + 0.42f * Mathf.Cos(x * 2.4f) * Mathf.Cos(z * 1.6f) + 0.05f * Noise(x * 7f, z * 7f, 4), Z + z); }, (u, v) => new Vector2(u * 1.2f, v * 1.9f), p => Vector3.up);
                m.Limb("yh-wood", V(0.2f, 1.7f, Z - 0.2f), V(0.5f, 2.55f, Z - 0.75f), 0.02f, 0.018f, Vector3.zero, 7);
                // A straw hat for the horse, as the carters gave theirs against the sun, would hide its ears: it has a bag of oats instead.
                m.Ball("yh-rush", V(0f, 0.86f, Z + 1.12f), V(0.16f, 0.2f, 0.12f), 3, 0.2f, false, 7, 12);
            }, cart);
            horse = Tame(body, neck, tail);
        }

        /// It takes an apple out of the hand, and another one lies in the grocer's crate.
        void Feed(ArtContext ctx)
        {
            var lips = Muzzle;
            for (var i = 0; i < fruit.Count; i++)
            {
                if ((fruit[i].Position - lips).sqrMagnitude > 0.17f * 0.17f) continue;
                var hand = fruit[i].hand;
                loose.Back(fruit[i], root.TransformPoint(fruitHome[i]));
                eaten++;
                horse.next = Mathf.Min(horse.next, 2.2f);
                if (hand >= 0) ctx.feel?.Invoke(hand, 0.35f, 0.25f);
                var c = Clip("crunch-" + chance.Next(2));
                if (c != null) ctx.play?.Invoke(c, lips, 0.7f, Chance(0.95f, 1.05f), 0.9f);
            }
        }

        // ---- hens ----

        void MakeHen(int i)
        {
            var look = i % 3 == 1 ? "yh-hen-dark" : i % 3 == 2 ? "yh-linen" : "yh-hen";
            var h = new Hen { seed = i * 1.7f, where = HenYard + new Vector2(Mathf.Cos(i * 2.3f), Mathf.Sin(i * 2.3f)) * (0.7f + 0.35f * i), at = Pivot(living, "Hen", Vector3.zero) };
            h.goal = h.where;
            h.yaw = i * 97f;
            string All(Vector3 p) => look;
            // Feathers lie over one another like tiles, small on the breast and long on the wing.
            float Ruffled(Vector3 p) => 0.10f * Mathf.Sin(p.z * 260f + p.y * 90f) * Mathf.Sin(p.y * 210f) - 0.14f * Smooth(0.21f, 0.16f, p.y);
            Later("Body", Vector3.zero, m =>
            {
                new ArtHide()
                    .Ball(V(0f, 0.226f, 0.045f), V(0.072f, 0.078f, 0.080f), 0.04f)
                    .Ball(V(0f, 0.240f, -0.025f), V(0.078f, 0.074f, 0.108f), 0.05f)
                    .Limb(V(0f, 0.262f, -0.085f), V(0f, 0.318f, -0.150f), 0.050f, 0.022f, 0.05f)
                    .Limb(V(0f, 0.262f, 0.070f), V(0f, 0.335f, 0.104f), 0.054f, 0.036f, 0.04f)
                    .Balls(V(0.036f, 0.165f, 0.002f), V(0.028f, 0.046f, 0.031f), 0.025f)
                    .Skin(m, 0.0125f, All, Ruffled).Fur(m, 1100, 0.036f, 0.017f, 60 + i, All, p => V(p.x * 2f, -0.30f, -1f), Ruffled, 0.13f);
                foreach (var side in new[] { -1f, 1f })
                    new ArtHide().Ball(V(side * 0.074f, 0.248f, -0.030f), V(0.013f, 0.046f, 0.094f), 0.01f, Quaternion.Euler(-8f, 0f, 0f))
                        .Skin(m, 0.011f, All, Ruffled).Fur(m, 260, 0.070f, 0.016f, 80 + i * 3 + (int)side, All, p => V(0f, -0.10f - 1.4f * (p.y - 0.25f), -1f), Ruffled, 0.08f);
                // Tail feathers that stand up, fan, and bend over at the end.
                for (var k = 0; k < 13; k++)
                {
                    float a = (k - 6) / 6f, longer = 1f - 0.12f * Mathf.Abs(a);
                    Vector3 from = V(a * 0.016f, 0.292f, -0.115f), over = V(a * 0.060f, 0.300f + 0.150f * longer, -0.170f), end = V(a * 0.105f, 0.300f + 0.110f * longer, -0.275f);
                    Vector3 Curve(float t) => from * ((1f - t) * (1f - t)) + over * (2f * t * (1f - t)) + end * (t * t);
                    var wide = V(0.45f, -a * 0.5f, 0.75f).normalized;
                    m.Tone = new Vector4((k % 3 - 1) * 0.12f, 0f, 0f, 0f);
                    foreach (var face in new[] { -1f, 1f })
                        m.Grid(i % 3 == 0 ? "yh-hen-dark" : look, 2, 7, (u, v) => Curve(v) + wide * ((u - 0.5f) * 0.030f * Mathf.Sqrt(Mathf.Sin(Mathf.Lerp(0.35f, 3.0f, v)))) + V(a, 0.4f, 0.6f).normalized * (0.0006f * face), (u, v) => new Vector2(v * 0.2f + k, u * 0.03f), p => V(a, 0.4f, 0.6f) * face);
                }
                m.Tone = Vector4.zero;
            }, h.at);
            h.head = Pivot(h.at, "Head", V(0f, 0.32f, 0.10f));
            Later("Head", Vector3.zero, m =>
            {
                new ArtHide()
                    .Limb(V(0f, -0.060f, -0.022f), V(0f, 0.040f, 0.008f), 0.042f, 0.026f, 0.02f)
                    .Limb(V(0f, 0.040f, 0.008f), V(0f, 0.080f, 0.022f), 0.026f, 0.019f, 0.02f)
                    .Ball(V(0f, 0.092f, 0.031f), V(0.0200f, 0.0205f, 0.0265f), 0.015f)
                    .Skin(m, 0.0075f, All).Fur(m, 520, 0.026f, 0.0065f, 90 + i, p => V(0f, p.y - 0.093f, p.z - 0.041f).sqrMagnitude < 0.00009f && Mathf.Abs(p.x) > 0.010f ? null : look, p => V(p.x, -1f, -0.35f), null, 0.09f);
                // Bare red skin around the eye.
                var bare = new ArtHide().Balls(V(0.0145f, 0.0925f, 0.0415f), V(0.0062f, 0.0100f, 0.0095f), 0.002f);
                var eye = bare.Eyes(V(0.0145f, 0.0950f, 0.0405f), V(1f, 0.10f, 0.22f), 0.0052f);
                bare.Skin(m, 0.0030f, _ => "yh-comb");
                // A hooked bill in two halves.
                m.Limb("yh-lemon", V(0f, 0.090f, 0.052f), V(0f, 0.080f, 0.084f), 0.0085f, 0.0012f, V(0f, 0.004f, 0f), 8);
                m.Limb("yh-lemon", V(0f, 0.081f, 0.050f), V(0f, 0.077f, 0.076f), 0.0060f, 0.0010f, Vector3.zero, 7);
                var comb = new ArtHide().Limb(V(0f, 0.110f, 0.058f), V(0f, 0.114f, 0.008f), 0.006f, 0.005f, 0.004f, 0.7f);
                for (var k = 0; k < 5; k++) comb.Limb(V(0f, 0.112f, 0.054f - 0.0115f * k), V(0f, 0.129f + 0.004f * Mathf.Sin(k * 0.9f), 0.051f - 0.0135f * k), 0.0052f, 0.0022f, 0.004f, 0.7f);
                comb.Skin(m, 0.0034f, _ => "yh-comb");
                new ArtHide().Balls(V(0.0075f, 0.060f, 0.055f), V(0.0042f, 0.0150f, 0.0075f), 0.004f).Skin(m, 0.0034f, _ => "yh-comb");
                for (var side = -1; side <= 1; side += 2)
                {
                    m.Eye(side > 0 ? eye : eye.Other, "yh-iron", "yh-gold", "yh-white", "yh-comb", Vector2.one * 0.46f, ArtMesh.Lids.Bird);
                }
            }, h.head);
            Transform Leg(float side)
            {
                var hip = Pivot(h.at, "Leg", V(side * 0.036f, 0.17f, 0.0f));
                Made("Leg", Vector3.zero, m =>
                {
                    m.Limb("yh-lemon", V(0f, 0f, 0f), V(0f, -0.16f, 0.005f), 0.009f, 0.007f, Vector3.zero, 6);
                    for (var k = -1; k <= 1; k++) m.Limb("yh-lemon", V(0f, -0.160f, 0f), V(k * 0.022f, -0.166f, 0.050f), 0.006f, 0.003f, Vector3.zero, 5);
                }, hip);
                return hip;
            }
            h.left = Leg(-1f);
            h.right = Leg(1f);
            h.back = touch.Add("hen", h.at, V(0f, 0.25f, -0.08f), V(0f, 0.28f, 0.07f), 0.085f);
            hens.Add(h);
        }

        /// They scratch and peck about their yard, run from anyone who comes fast, and come to a hand held low.
        void Peck(ArtContext ctx, Hen h, bool there)
        {
            var dt = ctx.deltaTime;
            var me = new Vector2(feet.x, feet.z);
            var from = h.where - me;
            var near = from.magnitude;
            var world = root.TransformPoint(V(h.where.x, 0.2f, h.where.y));
            var called = there && ArtTouch.Beckons(ctx, world, 4.5f);
            h.calm = Mathf.MoveTowards(h.calm, h.back.Pet, dt * 1.5f);
            var hurried = there && walk != null && walk.Speed > 0.9f && near < 1.5f;
            if (hurried && !called && h.calm < 0.1f) h.fright = 1.1f;
            h.fright -= dt;
            var pace = 0.42f;
            if (h.fright > 0f) { h.goal = h.where + from.normalized * 1.4f; pace = 1.9f; h.wait = 0f; }
            else if (h.back.Touched) h.wait = 1.2f;
            else if (called)
            {
                // Each to a side of the person, so that they do not stand in one another.
                var turn = Quaternion.Euler(0f, h.seed * 40f - 60f, 0f) * (near > 0.1f ? V(from.x, 0f, from.y).normalized : Vector3.forward);
                h.goal = me + new Vector2(turn.x, turn.z) * 0.55f;
                pace = 0.95f;
                h.wait = (h.goal - h.where).sqrMagnitude < 0.02f ? 0.3f : 0f;
            }
            else if (h.wait > 0f) h.wait -= dt;
            else if ((h.goal - h.where).sqrMagnitude < 0.01f)
            {
                h.wait = Chance(1.5f, 6f);
                var a = Chance(0f, 6.28f);
                h.goal = HenYard + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Chance(0.4f, 3.2f);
            }
            var to = h.goal - h.where;
            var want = h.wait > 0f || to.sqrMagnitude < 0.004f ? 0f : pace;
            foreach (var o in hens)
                if (o != h && (o.where - h.where).sqrMagnitude < 0.09f && Vector2.Dot(o.where - h.where, to) > 0f && o.seed < h.seed) want = 0f;
            h.speed = Mathf.MoveTowards(h.speed, want, dt * 5f);
            if (h.speed > 0.02f && to.sqrMagnitude > 1e-4f)
            {
                var next = h.where + to.normalized * Mathf.Min(h.speed * dt, to.magnitude);
                if (Open(next.x, next.y, false)) h.where = next;
                else { h.goal = h.where; h.wait = 0.5f; }
                h.yaw = Mathf.LerpAngle(h.yaw, Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg, 1f - Mathf.Exp(-dt * 8f));
            }
            h.step += h.speed * dt * 22f;
            var going = Mathf.Clamp01(h.speed / 0.3f);
            // At rest it pecks: three or four quick ones, then a look around.
            var beat = Mathf.Repeat(clock * 0.31f + h.seed, 1f);
            var down = going < 0.1f && h.calm < 0.2f && !called ? Smooth(0.45f, 0.52f, beat) * Smooth(1f, 0.93f, beat) * (0.72f + 0.28f * Mathf.Sin(clock * 15f + h.seed)) : 0f;
            h.peck = Mathf.Lerp(h.peck, down, 1f - Mathf.Exp(-dt * 16f));
            var crouch = 0.055f * Smooth(0.1f, 0.9f, h.calm);
            h.at.localPosition = V(h.where.x, Level(h.where.x, h.where.y, false) - crouch + 0.006f * going * Mathf.Abs(Mathf.Sin(h.step)), h.where.y);
            h.at.localRotation = Quaternion.Euler(24f * h.peck, h.yaw, 3f * going * Mathf.Sin(h.step));
            // A walking hen holds its head still in the air and then throws it forward.
            var nod = going * 0.028f * (Mathf.Repeat(h.step / Mathf.PI, 1f) - 0.5f);
            h.head.localPosition = V(0f, 0.32f - 0.10f * h.peck - 0.03f * h.calm, 0.10f + 0.06f * h.peck + nod);
            var glance = 38f * Mathf.Sign(Mathf.Sin(clock * 0.9f + h.seed * 4f)) * Smooth(0.2f, 0.4f, Mathf.Abs(Mathf.Sin(clock * 0.9f + h.seed * 4f)));
            h.head.localRotation = Quaternion.Slerp(h.head.localRotation, Quaternion.Euler(75f * h.peck + 14f * h.calm, glance * (1f - h.peck) * (1f - going) * (1f - h.calm), 0f), dt > 0f ? 1f - Mathf.Exp(-dt * 18f) : 1f);
            h.left.localRotation = Quaternion.Euler(-24f * h.peck + 32f * going * Mathf.Sin(h.step) - 60f * h.calm, 0f, 0f);
            h.right.localRotation = Quaternion.Euler(-24f * h.peck - 32f * going * Mathf.Sin(h.step) - 60f * h.calm, 0f, 0f);
            h.say -= dt * (h.fright > 0f ? 6f : h.calm > 0.2f ? 1.6f : 1f);
            if (h.say > 0f || !there || near > 14f) return;
            h.say = Chance(3f, 11f);
            var c = Clip("hen-" + chance.Next(4));
            if (c != null) ctx.play?.Invoke(c, h.head.position, h.fright > 0f ? 0.6f : 0.35f, Chance(0.9f, 1.12f) * (h.fright > 0f ? 1.15f : 1f), 0.9f);
        }

        // ---- the sky's own ----

        void MakeSwift(int i)
        {
            var s = new Swift { seed = i * 0.83f, wide = 11f + 4f * Hash(i, 1, 40), high = 10.5f + 7f * Hash(i, 2, 40), pace = 0.42f + 0.16f * Hash(i, 3, 40), at = Pivot(living, "Swift", V(0f, 14f, 20f)) };
            Made("Body", Vector3.zero, m => { m.Loft("yh-swift", new[] { V(0f, 0f, -0.10f), V(0f, 0.004f, -0.03f), V(0f, 0.006f, 0.04f), V(0f, 0f, 0.085f) }, new[] { W(0.010f, 0.005f), W(0.022f, 0.018f), W(0.021f, 0.019f), W(0.004f, 0.004f) }, Vector3.forward, 9, 3); }, s.at);
            Transform Wing(float side)
            {
                var p = Pivot(s.at, "Wing", V(side * 0.012f, 0.008f, 0.02f));
                // A sickle: out, and swept far back.
                Made("Wing", Vector3.zero, m => m.Grid("yh-swift", 5, 2, (u, v) => V(side * 0.20f * u, 0.01f * Mathf.Sin(u * 3f), 0.02f + 0.03f * Mathf.Sin(u * 2.2f) - 0.13f * u * u - v * 0.055f * (1f - u * 0.92f)), (u, v) => new Vector2(u * 0.3f, v * 0.1f), q => Vector3.up), p);
                return p;
            }
            s.left = Wing(-1f);
            s.right = Wing(1f);
            swifts.Add(s);
        }

        void Fly(Swift s)
        {
            float t = clock * s.pace + s.seed * 2.4f;
            var to = V(-11f + (s.wide + 5f * Mathf.Sin(t * 0.37f)) * Mathf.Cos(t) * 1.4f, s.high + 2.6f * Mathf.Sin(t * 1.7f + s.seed), 24f + s.wide * Mathf.Sin(t) * 1.7f + 4f * Mathf.Sin(t * 0.61f));
            var went = to - s.where;
            s.at.localPosition = to;
            if (went.sqrMagnitude > 1e-6f) s.at.localRotation = Quaternion.LookRotation(went) * Quaternion.Euler(0f, 0f, 38f);
            s.where = to;
            var beat = 34f * Mathf.Sin(clock * 34f + s.seed) * Smooth(0.1f, 0.5f, Mathf.Sin(clock * 1.3f + s.seed * 3f));
            s.left.localRotation = Quaternion.Euler(0f, 0f, -beat);
            s.right.localRotation = Quaternion.Euler(0f, 0f, beat);
        }

        // ---- the train ----

        /// The engine, and behind it dark carriages: on the canvas they are a few strokes of blue.
        IEnumerable<string> MakeTrain()
        {
            for (var i = 0; i < 8; i++)
            {
                var car = Pivot(living, i == 0 ? "Engine" : "Carriage", V(999f, Rails, 84f));
                var n = i;
                Made("Shape", Vector3.zero, m =>
                {
                    // It runs along x, to the west. Its wheels first.
                    var wheels = n == 0 ? new[] { -2.2f, -1.2f, 0.25f, 1.55f } : new[] { -2.1f, 2.1f };
                    foreach (var x in wheels)
                    {
                        var r = n == 0 && x > 0f ? 0.72f : 0.45f;
                        foreach (var z in new[] { -0.72f, 0.72f })
                            for (var k = 0; k < 16; k++)
                            {
                                Vector3 O(int q) => V(x + r * Mathf.Cos(q * 0.3927f), 0.1f + r + r * Mathf.Sin(q * 0.3927f), z);
                                m.Bar("yh-iron", O(k), O(k + 1), 0.09f);
                                if (k % 2 == 0) m.Bar(n == 0 ? "yh-red" : "yh-iron", V(x, 0.1f + r, z), O(k), 0.05f);
                            }
                    }
                    if (n > 0)
                    {
                        m.Board("yh-train", V(0f, 1.75f, 0f), new Vector3(5.9f, 1.7f, 2.3f));
                        m.Loft("yh-train", new[] { V(-3.0f, 2.62f, 0f), V(0f, 2.66f, 0f), V(3.0f, 2.62f, 0f) }, new[] { W(1.25f, 0.24f), W(1.25f, 0.26f), W(1.25f, 0.24f) }, Vector3.right, 16, 3);
                        for (var k = 0; k < 6; k++) foreach (var z in new[] { -1.16f, 1.16f }) m.Board(k % 2 == 0 ? "yh-lemon" : "yh-pane", V(-2.3f + 0.92f * k, 1.98f, z), new Vector3(0.52f, 0.62f, 0.05f));
                        m.Bar("yh-iron", V(-3.3f, 0.75f, 0f), V(3.3f, 0.75f, 0f), 0.14f);
                        return;
                    }
                    m.Limb("yh-train", V(-3.0f, 1.95f, 0f), V(1.6f, 1.95f, 0f), 0.72f, 0.72f, Vector3.zero, 20);
                    m.Ball("yh-iron", V(-3.0f, 1.95f, 0f), V(0.12f, 0.72f, 0.72f), 0, 0f, false, 9, 18);
                    m.Turned("yh-iron", V(-2.45f, 2.55f, 0f), new[] { W(0.17f, 0f), W(0.15f, 0.8f), W(0.27f, 1.02f), W(0.24f, 1.12f), W(0.12f, 1.10f) }, 14);
                    m.Turned("yh-gold", V(-0.7f, 2.60f, 0f), new[] { W(0.32f, 0f), W(0.31f, 0.36f), W(0.2f, 0.55f), W(0.001f, 0.6f) }, 16);
                    m.Board("yh-train", V(2.35f, 2.05f, 0f), new Vector3(1.5f, 2.0f, 2.2f));
                    m.Board("yh-iron", V(2.3f, 3.1f, 0f), new Vector3(1.9f, 0.1f, 2.5f));
                    m.Board("yh-iron", V(-0.2f, 1.02f, 0f), new Vector3(6.4f, 0.24f, 1.9f));
                    foreach (var z in new[] { -0.9f, 0.9f }) m.Turned("yh-gold", V(-3.12f, 1.05f, z), new[] { W(0.05f, 0f), W(0.13f, 0.06f), W(0.13f, 0.24f), W(0.05f, 0.3f) }, 10);
                }, car);
                if (i == 0)
                {
                    rods = Pivot(car, "Rods", Vector3.zero);
                    Made("Rod", Vector3.zero, m => { foreach (var z in new[] { -0.82f, 0.82f }) m.Bar("yh-gray", V(0.05f, 0f, z), V(1.55f, 0f, z), 0.1f); }, rods);
                }
                cars.Add(car);
                car.gameObject.SetActive(false);
                yield return "train";
            }
            for (var i = 0; i < 16; i++)
            {
                var p = new Puff { seed = i, at = Pivot(living, "Steam", Vector3.zero) };
                var n = i;
                // He painted the steam as curls: rings of pale strokes, one in the other.
                Made("Curl", Vector3.zero, m =>
                {
                    for (var c = 0; c < 5; c++)
                    {
                        var heart = V((Hash(n, c, 1) - 0.5f) * 1.0f, (Hash(n, c, 2) - 0.5f) * 0.8f, (Hash(n, c, 3) - 0.5f) * 0.9f);
                        for (var r = 1; r <= 3; r++)
                        {
                            float big = 0.17f * r * Mathf.Lerp(0.8f, 1.25f, Hash(n, c, 4)), start = Hash(n + r, c, 5) * 6.28f, sweep = Mathf.Lerp(2.6f, 4.8f, Hash(n + r, c, 6)), tone = (Hash(n + r, c, 7) - 0.5f) * 0.4f;
                            var turn = Quaternion.Euler((Hash(n, c, 8) - 0.5f) * 70f, (Hash(n, c, 9) - 0.5f) * 90f, 0f);
                            m.Grid("yh-steam", 2, 9, (u, v) => heart + turn * (V(Mathf.Cos(start + sweep * v), Mathf.Sin(start + sweep * v), 0f) * (big + (u - 0.5f) * 0.11f * Mathf.Sin(0.3f + v * 2.6f)) + V(0f, 0f, 0.05f * Mathf.Sin(u * Mathf.PI))), (u, v) => new Vector2(v * sweep * big, u * 0.12f), q => turn * Vector3.back, (u, v) => new Vector4(tone, 0f, 0f, 0f));
                        }
                    }
                }, p.at);
                p.at.gameObject.SetActive(false);
                puffs.Add(p);
                yield return "steam";
            }
        }

        void Run(ArtContext ctx, bool there)
        {
            var dt = ctx.deltaTime;
            if (trainRests > 0f)
            {
                trainRests -= dt;
                if (trainRests <= 0f)
                {
                    trainAt = TrainEnd + 2f;
                    var c = Clip("whistle-" + chance.Next(2));
                    if (there && c != null) ctx.play?.Invoke(c, root.TransformPoint(V(70f, 10f, 84f)), 0.75f, Chance(0.97f, 1.03f), 26f);
                }
            }
            else
            {
                trainAt -= TrainPace * dt;
                if (trainAt < -TrainEnd - 8f * CarLong) trainRests = Chance(38f, 80f);
            }
            for (var i = 0; i < cars.Count; i++)
            {
                var x = trainAt + i * CarLong;
                var on = trainRests <= 0f && Mathf.Abs(x) < TrainEnd;
                if (cars[i].gameObject.activeSelf != on) cars[i].gameObject.SetActive(on);
                if (on) cars[i].localPosition = V(x, Rails + 0.12f + 0.012f * Mathf.Sin(clock * 9f + i * 2f), 84f);
            }
            var a = trainAt / 0.72f;
            rods.localPosition = V(0.28f * Mathf.Cos(a), 0.82f + 0.28f * Mathf.Sin(a), 0f);
            puffed -= dt;
            if (cars[0].gameObject.activeSelf && puffed <= 0f)
            {
                puffed = 0.55f;
                Puff oldest = puffs[0];
                foreach (var p in puffs) if (p.age > oldest.age) oldest = p;
                oldest.age = 0f;
                oldest.at.localPosition = V(trainAt - 2.45f, Rails + 3.9f, 84f);
                oldest.drift = V(1.1f + 0.5f * Hash((int)clock, 1, 9), 1.5f, -0.35f);
            }
            foreach (var p in puffs)
            {
                p.age += dt;
                var on = p.age < 8.5f;
                if (p.at.gameObject.activeSelf != on) p.at.gameObject.SetActive(on);
                if (!on) continue;
                p.at.localPosition += p.drift * (dt * Mathf.Exp(-p.age * 0.28f));
                p.at.localScale = Vector3.one * (Mathf.Lerp(0.8f, 3.1f, 1f - Mathf.Exp(-p.age * 0.7f)) * Smooth(8.5f, 6f, p.age));
                p.at.localRotation = Quaternion.Euler(0f, 0f, p.seed * 53f - p.age * 16f);
            }
        }

        // ---- windows ----

        /// One leaf, hung at its edge: `way` is which side it reaches to.
        Transform Hung(string name, Vector3 hinge, float way, float wide, float tall, bool shutter)
        {
            var at = Pivot(living, name, hinge);
            Made("Leaf", Vector3.zero, m =>
            {
                m.Own = shutter ? 0f : 0.7f;
                if (shutter)
                {
                    Leaf(m, "yh-shutter", V(way * wide * 0.5f, 0f, 0f), wide - 0.01f, tall, 0f);
                    return;
                }
                foreach (var x in new[] { 0.028f, wide - 0.028f }) m.Board("yh-green", V(way * x, 0f, 0f), new Vector3(0.056f, tall, 0.045f));
                foreach (var y in new[] { -0.5f, -0.1667f, 0.1667f, 0.5f }) m.Board("yh-green", V(way * wide * 0.5f, y * (tall - 0.06f), 0f), new Vector3(wide, 0.055f, 0.04f));
                for (var k = 0; k < 3; k++)
                {
                    float y0 = (k / 3f - 0.5f) * (tall - 0.06f), y1 = y0 + (tall - 0.06f) / 3f;
                    m.Tone = new Vector4((k - 1) * 0.12f, 0f, 0f, 0f);
                    m.Sheet("yh-limepane", V(way * 0.05f, y0, 0f), V(way * 0.05f, y1, 0f), V(way * (wide - 0.05f), y1, 0f), V(way * (wide - 0.05f), y0, 0f));
                }
                m.Tone = Vector4.zero;
                m.Ball("yh-gold", V(way * (wide - 0.03f), 0f, 0.035f), Vector3.one * 0.016f, 0, 0f, false, 5, 8);
            }, at);
            return at;
        }

        void MakeCasement(float west, float east, float inner, bool shutters)
        {
            float y = (Sill + Lintel) * 0.5f, tall = Lintel - Sill - 0.02f, wide = (east - west) * 0.5f - 0.002f;
            var c = new Casement { middle = V((west + east) * 0.5f, y, inner), ajar = shutters ? 0f : 0.55f };
            c.left = Hung("Casement", V(west, y, inner), 1f, wide, tall, false);
            c.right = Hung("Casement", V(east, y, inner), -1f, wide, tall, false);
            if (shutters)
            {
                c.outLeft = Hung("Shutter", V(west, y, Front - 0.03f), 1f, wide, tall, true);
                c.outRight = Hung("Shutter", V(east, y, Front - 0.03f), -1f, wide, tall, true);
            }
            c.open = c.want = c.ajar;
            c.bar = touch.Add(shutters ? "casement-his" : "casement-guest", land, V(c.middle.x, Sill + 0.1f, inner + 0.03f), V(c.middle.x, Lintel - 0.1f, inner + 0.03f), 0.22f);
            casements.Add(c);
        }

        void Swing(ArtContext ctx, Casement c, bool there)
        {
            var near = there && up && new Vector2(feet.x - c.middle.x, feet.z - c.middle.z).magnitude < 1.15f;
            if ((near || c.bar.Touched) && c.want < 1f)
            {
                c.want = 1f;
                var creak = Clip("hinge-" + chance.Next(2));
                if (creak != null) ctx.play?.Invoke(creak, root.TransformPoint(c.middle), 0.45f, Chance(0.94f, 1.06f), 0.9f);
                if (c.bar.Touched && c.bar.Hand >= 0) ctx.feel?.Invoke(c.bar.Hand, 0.3f, 0.18f);
            }
            if (there && !Indoors(feet.x, feet.z)) c.want = c.ajar;
            c.open = Mathf.MoveTowards(c.open, c.want, ctx.deltaTime * 0.75f);
            var k = Smooth(0f, 1f, c.open);
            c.left.localRotation = Quaternion.Euler(0f, -104f * k, 0f);
            c.right.localRotation = Quaternion.Euler(0f, 104f * k, 0f);
            if (c.outLeft == null) return;
            // From the street they are never quite shut.
            var out_ = Mathf.Lerp(up && there ? 5f : 16f, 172f, Smooth(0.15f, 1f, c.open));
            c.outLeft.localRotation = Quaternion.Slerp(c.outLeft.localRotation, Quaternion.Euler(0f, out_, 0f), ctx.deltaTime > 0f ? 1f - Mathf.Exp(-ctx.deltaTime * 6f) : 1f);
            c.outRight.localRotation = Quaternion.Slerp(c.outRight.localRotation, Quaternion.Euler(0f, -out_, 0f), ctx.deltaTime > 0f ? 1f - Mathf.Exp(-ctx.deltaTime * 6f) : 1f);
        }

        // ---- a canvas to paint on ----

        static readonly Vector3 CanvasMiddle = new Vector3(-12.72f, 1.33f, 22.98f);
        static readonly Vector2 CanvasHalf = new Vector2(0.40f, 0.31f);
        static readonly Vector3 canvasOut = new Vector3(0.42f, 0.10f, 1f).normalized, canvasRight = Vector3.Cross(new Vector3(0.42f, 0.10f, 1f), Vector3.up).normalized, canvasUp = Vector3.Cross(Vector3.Cross(new Vector3(0.42f, 0.10f, 1f), Vector3.up), new Vector3(0.42f, 0.10f, 1f)).normalized;
        static readonly string[] Palette = { "yh-lemon", "yh-blue", "yh-shutter", "yh-orange", "yh-linen", "yh-violet" };
        static readonly Vector3 Stool = new Vector3(-11.98f, Deck, 23.05f);
        const int DabsKept = 260;
        readonly Transform[] dabs = new Transform[DabsKept];
        readonly MeshRenderer[] dabLook = new MeshRenderer[DabsKept];
        int dabbed, dipped, dabsMade;
        Vector3 dabFrom;
        bool dabbing;
        MeshRenderer tip;
        Mesh dabShape;
        ArtTouch.Soft canvasSoft;

        static Vector3 Blobbed(int k) => Stool + new Vector3(0.10f * Mathf.Cos(k * 1.0472f), 0.575f, 0.10f * Mathf.Sin(k * 1.0472f));

        void ReadyCanvas(ArtMesh m)
        {
            Vector3 Q(float x, float y, float o) => CanvasMiddle + canvasRight * x + canvasUp * y + canvasOut * o;
            var foot = new Vector3(CanvasMiddle.x, Deck, CanvasMiddle.z);
            // The posts pass behind the canvas, which stands on the ledge in front of them.
            foreach (var s in new[] { -1f, 1f }) m.Bar("yh-wood", foot + canvasRight * (s * 0.40f) + canvasOut * 0.05f, Q(s * 0.13f, 0.72f, -0.06f), 0.045f);
            m.Bar("yh-wood", foot - new Vector3(canvasOut.x, 0f, canvasOut.z) * 0.42f, Q(0f, 0.68f, -0.11f), 0.045f);
            m.Bar("yh-wood", Q(-0.46f, -CanvasHalf.y - 0.03f, 0.01f), Q(0.46f, -CanvasHalf.y - 0.03f, 0.01f), 0.05f);
            float w = CanvasHalf.x, h = CanvasHalf.y;
            m.Quad("yh-linen", Q(-w, -h, 0f), Q(-w, h, 0f), Q(w, h, 0f), Q(w, -h, 0f), Q(0f, 0f, 1f));
            m.Quad("yh-linen", Q(-w, -h, -0.02f), Q(-w, h, -0.02f), Q(w, h, -0.02f), Q(w, -h, -0.02f), Q(0f, 0f, -1f));
            foreach (var s in new[] { -1f, 1f })
            {
                m.Quad("yh-linen", Q(s * w, -h, 0f), Q(s * w, h, 0f), Q(s * w, h, -0.02f), Q(s * w, -h, -0.02f), Q(s * 2f, 0f, 0f));
                m.Quad("yh-linen", Q(-w, s * h, 0f), Q(w, s * h, 0f), Q(w, s * h, -0.02f), Q(-w, s * h, -0.02f), Q(0f, s * 2f, 0f));
            }
            // A stool with the palette on it, six heaps of paint.
            m.Turned("yh-pine", Stool + Vector3.up * 0.52f, new[] { W(0.01f, 0f), W(0.19f, 0f), W(0.19f, 0.035f), W(0.001f, 0.036f) }, 20);
            for (var k = 0; k < 3; k++) m.Limb("yh-pine", Stool + new Vector3(0.11f * Mathf.Cos(k * 2.094f), 0.53f, 0.11f * Mathf.Sin(k * 2.094f)), Stool + new Vector3(0.17f * Mathf.Cos(k * 2.094f), 0f, 0.17f * Mathf.Sin(k * 2.094f)), 0.020f, 0.016f, Vector3.zero, 8);
            m.Turned("yh-walnut", Stool + Vector3.up * 0.557f, new[] { W(0.155f, 0f), W(0.155f, 0.008f), W(0.001f, 0.009f) }, 22);
            for (var k = 0; k < Palette.Length; k++) m.Ball(Palette[k], Blobbed(k), new Vector3(0.027f, 0.013f, 0.024f), k, 0.35f, false, 6, 11, new Vector2(0.2f, 0.1f));
        }

        void MakeBrush()
        {
            var lit = Made("Brush", Stool + new Vector3(0f, 0.585f, 0f), m =>
            {
                m.Own = 0.7f;
                m.Limb("yh-pine", V(0f, 0f, -0.15f), V(0f, 0f, 0.075f), 0.0045f, 0.0065f, Vector3.zero, 8);
                m.Limb("yh-gray", V(0f, 0f, 0.07f), V(0f, 0f, 0.10f), 0.0075f, 0.0075f, Vector3.zero, 9);
            });
            tip = Made("Tip", Vector3.zero, m => { m.Own = 0.85f; m.Loft("yh-lemon", new[] { V(0f, 0f, 0.098f), V(0f, 0f, 0.112f), V(0f, 0f, 0.130f) }, new[] { W(0.0075f, 0.006f), W(0.010f, 0.005f), W(0.006f, 0.002f) }, Vector3.forward, 9, 3); }, lit.transform).GetComponentInChildren<MeshRenderer>();
            lit.transform.localRotation = Quaternion.Euler(0f, 60f, 0f);
            brush = loose.Add("brush", lit, 0.05f, new Vector3(0.03f, 0.03f, 0.29f), V(0f, 0f, -0.01f));
            brush.body.isKinematic = true;
            // One stroke of thick paint, a hand's breadth above the weave at its middle, its bristle lines along it.
            var one = Made("Dab", Vector3.down * 50f, m => { m.Own = 0.85f; m.Grid("yh-lemon", 4, 8, (u, v) =>
            {
                float across = u * 2f - 1f, wide = 0.0125f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(2f * v - 1f, 4f)));
                return V((v - 0.5f) * 0.058f, across * wide, 0.0012f + 0.0055f * (1f - across * across) * Mathf.Sin(0.25f + v * 2.5f));
            }, (u, v) => new Vector2(v * 0.2f, u * 0.08f), p => Vector3.forward); });
            dabShape = one.GetComponentInChildren<MeshFilter>().sharedMesh;
            for (var k = 0; k < DabsKept; k++)
            {
                var go = new GameObject("Dab");
                go.transform.SetParent(living, false);
                go.AddComponent<MeshFilter>().sharedMesh = dabShape;
                dabLook[k] = go.AddComponent<MeshRenderer>();
                dabLook[k].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                dabs[k] = go.transform;
                go.SetActive(false);
            }
            if (ArtLevel.Flat) canvasSoft = touch.Add("canvas", land, CanvasMiddle - canvasRight * CanvasHalf.x * 0.85f, CanvasMiddle + canvasRight * CanvasHalf.x * 0.85f, 0.2f);
        }

        void Dab(Vector2 at, Vector2 way, int color)
        {
            var k = dabsMade++ % DabsKept;
            dabbed++;
            dabLook[k].sharedMaterial = ArtMaterials.Get(Palette[color]);
            // Each lies a hair above the one before it, as paint does.
            dabs[k].localPosition = CanvasMiddle + canvasRight * at.x + canvasUp * at.y + canvasOut * (0.0005f + 0.00002f * (dabsMade % DabsKept));
            dabs[k].localRotation = Quaternion.LookRotation(canvasOut, canvasUp) * Quaternion.Euler(0f, 0f, Mathf.Atan2(way.y, -way.x) * Mathf.Rad2Deg);
            dabs[k].localScale = new Vector3(1f, Chance(0.85f, 1.25f), 1f);
            dabs[k].gameObject.SetActive(true);
        }

        /// The brush takes the paint it is dipped in, and leaves a stroke for every two centimeters it is drawn along.
        void Painting(ArtContext ctx)
        {
            touch.Taken = brush != null && brush.Held && (root.InverseTransformPoint(brush.Position) - CanvasMiddle).sqrMagnitude < 0.8f || fruit.Exists(f => f.Held && (f.Position - Muzzle).sqrMagnitude < 1f);
            if (canvasSoft != null && canvasSoft.Touched && canvasSoft.Hand < 0)
            {
                // A finger on glass paints a line of its own, in the next color each time.
                var p = root.InverseTransformPoint(canvasSoft.At) - CanvasMiddle;
                var on = new Vector2(Vector3.Dot(p, canvasRight), 0.2f * Mathf.Sin(clock * 2.1f));
                if ((new Vector3(on.x, on.y, 0f) - dabFrom).magnitude > 0.03f) { Dab(on, new Vector2(on.x - dabFrom.x, on.y - dabFrom.y).normalized, dipped); dabFrom = new Vector3(on.x, on.y, 0f); }
                dabbing = true;
                return;
            }
            if (canvasSoft != null && dabbing) dipped = (dipped + 1) % Palette.Length;
            if (canvasSoft != null) dabbing = false;
            if (brush == null || !brush.Held) { if (canvasSoft == null) dabbing = false; return; }
            var world = brush.body.transform.TransformPoint(BrushTip);
            var at = root.InverseTransformPoint(world);
            for (var k = 0; k < Palette.Length; k++)
                if ((at - Blobbed(k)).sqrMagnitude < 0.036f * 0.036f && dipped != k)
                {
                    dipped = k;
                    tip.sharedMaterial = ArtMaterials.Get(Palette[k]);
                    ctx.feel?.Invoke(brush.hand, 0.2f, 0.06f);
                }
            var to = at - CanvasMiddle;
            var flat_ = new Vector2(Vector3.Dot(to, canvasRight), Vector3.Dot(to, canvasUp));
            var off = Vector3.Dot(to, canvasOut);
            if (off > 0.022f || off < -0.12f || Mathf.Abs(flat_.x) > CanvasHalf.x - 0.01f || Mathf.Abs(flat_.y) > CanvasHalf.y - 0.01f) { dabbing = false; return; }
            var here_ = new Vector3(flat_.x, flat_.y, 0f);
            if (!dabbing) { dabbing = true; dabFrom = here_ - Vector3.right * 0.03f; }
            var went = here_ - dabFrom;
            if (went.magnitude < 0.021f) return;
            // A quick hand leaves no gaps.
            var many = Mathf.Min(8, Mathf.CeilToInt(went.magnitude / 0.03f));
            for (var k = 1; k <= many; k++) Dab(Vector2.Lerp(dabFrom, here_, k / (float)many), new Vector2(went.x, went.y).normalized, dipped);
            dabFrom = here_;
            ctx.feel?.Invoke(brush.hand, 0.10f, 0.02f);
            var c = Clip("coat-" + chance.Next(4));
            if (c != null && dabbed % 4 == 0) ctx.play?.Invoke(c, world, 0.14f, Chance(1.1f, 1.3f), 0.4f);
        }

        // ---- everything, one at each step ----

        protected override IEnumerable<string> Live(ArtScene s)
        {
            for (var i = 0; i < 4; i++)
            {
                MakeSitter(Seats[i], i + 1);
                yield return "guest";
            }
            MakeWalker(0, false, false, new[] { new Vector2(-13.3f, 19.3f), new Vector2(-15.4f, 19.95f), new Vector2(-23.2f, 19.95f), new Vector2(-29f, 21f), new Vector2(-29f, 12f) }, 0.8f);
            yield return "passer-by";
            MakeWalker(2, false, true, new[] { new Vector2(-18.9f, 18.9f), new Vector2(-19.3f, 11.2f), new Vector2(-27f, 9.6f), new Vector2(-45f, 10.4f) }, 0.6f);
            yield return "passer-by";
            MakeWalker(3, false, true, new[] { new Vector2(3.1f, 31f), new Vector2(3.6f, 66f), new Vector2(3.7f, 92f) }, 0.62f);
            yield return "passer-by";
            MakeWalker(4, false, true, new[] { new Vector2(4.1f, 30.6f), new Vector2(4.6f, 66f), new Vector2(4.6f, 92f) }, 0.62f);
            yield return "passer-by";
            MakeWalker(5, false, false, new[] { new Vector2(5.0f, 30.2f), new Vector2(5.5f, 66f), new Vector2(5.4f, 92f) }, 0.64f);
            // A child: the same body, two thirds as tall.
            walkers[walkers.Count - 1].at.localScale = Vector3.one * 0.66f;
            yield return "child";
            MakeWalker(6, false, false, new[] { new Vector2(8.8f, 58f), new Vector2(9.4f, 28f), new Vector2(14.2f, 18f), new Vector2(14.2f, 6f), new Vector2(11f, -22f) }, 0.9f);
            yield return "passer-by";
            MakePostman();
            yield return "postman";
            MakeCart();
            yield return "cart";
            for (var i = 0; i < 5; i++)
            {
                MakeHen(i);
                yield return "hen";
            }
            for (var i = 0; i < 9; i++)
            {
                MakeSwift(i);
                yield return "swifts";
            }
            foreach (var part in MakeTrain()) yield return part;
            MakeCasement(BedWest, BedEast, 22.06f, true);
            yield return "window";
            MakeCasement(GuestWest, GuestEast, 22.02f, false);
            yield return "window";
            loose = new ArtLoose(at =>
            {
                var p = root.InverseTransformPoint(at);
                return root.TransformPoint(new Vector3(p.x, Level(p.x, p.z, p.y > 2.5f), p.z)).y;
            });
            MakeBrush();
            yield return "brush";
            for (var k = 0; k < 6; k++)
            {
                var look = k < 4 ? "yh-red" : "yh-lemon";
                var n = k;
                var home = V(-21.72f + (k < 4 ? 0.13f * k : 0.82f + 0.13f * (k - 4)), 0.835f, Front - 0.52f);
                var one = Made("Fruit", home, m =>
                {
                    m.Ball(look, Vector3.zero, n < 4 ? V(0.042f, 0.038f, 0.042f) : V(0.034f, 0.034f, 0.046f), n, 0.06f, false, 8, 13, new Vector2(0.3f, 0.15f));
                    m.Limb("yh-bark", V(0f, 0.032f, 0f), V(0.006f, 0.054f, 0f), 0.003f, 0.002f, Vector3.zero, 5);
                });
                var thing = loose.Add(n < 4 ? "apple-" + n : "lemon-" + n, one, 0.15f, Vector3.one * 0.075f, Vector3.zero);
                thing.body.isKinematic = true;
                if (k >= 4) continue;
                fruit.Add(thing);
                fruitHome.Add(home);
            }
            yield return "fruit";
            // His straw hat, on the last peg over the bed.
            var hat = Made("Hat", V(-13.10f, Upper + 1.52f, 22.03f), m => { m.Own = 0.7f; m.Turned("yh-straw", V(0f, -0.04f, 0f), new[] { W(0.095f, -0.004f), W(0.185f, -0.012f), W(0.186f, 0f), W(0.098f, 0.008f), W(0.092f, 0.095f), W(0.055f, 0.115f), W(0.001f, 0.117f) }, 22); });
            hat.transform.localRotation = Quaternion.Euler(78f, 0f, 0f);
            loose.Add("hat", hat, 0.12f, new Vector3(0.36f, 0.13f, 0.36f), V(0f, 0.01f, 0f)).body.isKinematic = true;
            loose.Taken = (thing, hand) => feel?.Invoke(hand, 0.35f, 0.05f);
            yield return "hat";
        }

        void Vanish()
        {
            sitters.Clear();
            walkers.Clear();
            hens.Clear();
            swifts.Clear();
            puffs.Clear();
            cars.Clear();
            casements.Clear();
            fruit.Clear();
            fruitHome.Clear();
            brush = null;
            tip = null;
            canvasSoft = null;
            horse = null;
            feel = null;
            dabsMade = dabbed = dipped = 0;
            dabbing = false;
            for (var i = 0; i < DabsKept; i++) { dabs[i] = null; dabLook[i] = null; }
            up = false;
        }

        protected override IEnumerable<System.Action> First(ArtContext none, Vector3 head)
        {
            yield return () => { foreach (var s in sitters) Heed(s, 0f, s.place == Postman ? 3.2f : 0f); };
            yield return () => { foreach (var w in walkers) Go(w, 0f); };
            yield return () => Stand(horse, none, false);
            yield return () => { foreach (var h in hens) Peck(none, h, false); };
            yield return () => { foreach (var s in swifts) Fly(s); };
            yield return () => Run(none, false);
            yield return () => { foreach (var c in casements) Swing(none, c, false); };
            yield return () => Painting(none);
        }

        protected override void Moment(ArtContext ctx, bool there, Vector3 head)
        {
            feel = ctx.feel;
            var dt = ctx.deltaTime;
            foreach (var s in sitters) Heed(s, dt, s.place == Postman ? 3.2f : 0f);
            foreach (var w in walkers) Go(w, dt);
            if (there) Rustle(ctx);
            Stand(horse, ctx, there);
            if (there) Feed(ctx);
            foreach (var h in hens) Peck(ctx, h, there);
            foreach (var s in swifts) Fly(s);
            Run(ctx, there);
            foreach (var c in casements) Swing(ctx, c, there);
            Painting(ctx);
            var hen = NearestHen(feet);
            Blob(0, hen + Vector3.up * 0.10f, 0.11f);
            var near = walkers[0];
            foreach (var w in walkers) if ((w.where - new Vector2(feet.x, feet.z)).sqrMagnitude < (near.where - new Vector2(feet.x, feet.z)).sqrMagnitude) near = w;
            Blob(1, V(near.where.x, Level(near.where.x, near.where.y, false) + 0.25f, near.where.y), 0.24f);
            if (there) Hear(ctx);
        }

        // ---- what is heard ----

        protected override IEnumerable<string> Voices()
        {
            foreach (var one in new[] { "air", "trees", "cafe-talk", "train", "whistle-0", "whistle-1", "hinge-0", "hinge-1", "crunch-0", "crunch-1", "swift-0", "swift-1", "swift-2", "bell-0", "bell-1" }) yield return one;
            foreach (var one in new[] { "coat-0", "coat-1", "coat-2", "coat-3", "hen-0", "hen-1", "hen-2", "hen-3", "horse-0", "horse-1", "horse-2" }) yield return one;
            for (var i = 0; i < 8; i++)
                foreach (var one in new[] { "path-", "stone-" }) yield return one + i;
        }

        AudioSource wind, leaves, talk, train;
        float nextBell = 50f, nextCry = 4f;
        bool listening;

        void Hear(ArtContext ctx)
        {
            if (ctx.loop == null || ctx.play == null) return;
            var dt = ctx.deltaTime;
            if (!listening)
            {
                listening = true;
                wind = Begin(ctx, "air", null, 0f);
                leaves = Begin(ctx, "trees", V(-20f, 6f, 3f), 4f);
                talk = Begin(ctx, "cafe-talk", V(-8.8f, 1.2f, 47f), 2.2f);
                train = Begin(ctx, "train", V(0f, Rails + 1.5f, 84f), 13f);
                Shod(Clips("path", 8), Clips("stone", 8));
            }
            var under = ctx.reading ? 0.45f : 1f;
            var inside = Indoors(feet.x, feet.z) ? 1f : 0f;
            // The garden is where it goes through grass; out on the square it is fainter.
            var green = Mathf.Lerp(0.25f, 1f, Mathf.InverseLerp(6f, -9f, feet.x)) * Mathf.InverseLerp(26f, 6f, feet.z);
            var blows = Blowing(ctx, under * green * (1f - inside));
            Lean(wind, (0.14f * ArtBreeze.Calm + 0.08f * blows) * under * (1f - 0.75f * inside), 2f, dt);
            Lean(leaves, (0.40f * ArtBreeze.Calm + 0.35f * blows) * under * (1f - 0.75f * inside), 2f, dt);
            Lean(talk, 0.50f * under * (1f - 0.6f * inside), 2f, dt);
            var runs = trainRests <= 0f && trainAt < TrainEnd && trainAt > -TrainEnd - 6f * CarLong;
            if (train != null)
            {
                train.transform.parent.localPosition = V(Mathf.Clamp(trainAt + 5f, -TrainEnd, TrainEnd), Rails + 1.5f, 84f);
                Lean(train, (runs ? 0.85f : 0f) * under * (1f - 0.55f * inside), 2.5f, dt);
            }
            nextCry -= dt;
            if (nextCry <= 0f && swifts.Count > 0)
            {
                nextCry = Chance(3f, 12f);
                var c = Clip("swift-" + chance.Next(3));
                if (c != null) ctx.play(c, swifts[chance.Next(swifts.Count)].at.position, 0.30f * under * (1f - 0.6f * inside), Chance(0.92f, 1.08f), 5f);
            }
            nextBell -= dt;
            if (nextBell <= 0f)
            {
                nextBell = Chance(100f, 200f);
                var c = Clip("bell-" + chance.Next(2));
                if (c != null) ctx.play(c, root.TransformPoint(V(-30f, 22f, -110f)), 0.45f * under, 1f, 18f);
            }
            Step(ctx);
        }

        protected override void Hushed()
        {
            wind = leaves = talk = train = null;
            listening = false;
        }
    }
}
