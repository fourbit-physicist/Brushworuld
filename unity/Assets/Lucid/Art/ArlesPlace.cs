using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Art
{
    /// What Van Gogh's places in Arles have in common: the people he put in them with a few touches of paint, how they sit
    /// and walk and keep out of one's way, the rush chairs, the horses. Each place paints them in its own light, so every
    /// look here is asked for by its last name and the place gives the first.
    public abstract class ArlesPlace : PaintedPlace
    {
        /// The first part of this place's looks, such as "ca-".
        protected abstract string Paint { get; }
        protected string P(string look) => Paint + look;

        protected sealed class Sitter { public Transform at, top; public float yaw, seed, heed, met; public Vector3 place; public ArtTouch.Soft shoulder; }

        protected sealed class Walker
        {
            public Transform at, left, right;
            public Vector2[] way;
            public Vector2 where;
            public float pace, speed, step, held, yaw, pause, seed;
            public int next, turn = 1;
            public bool waiter;
            /// Its upper half, for a place that lets it look around.
            public Sitter me;
        }

        protected readonly List<Sitter> sitters = new List<Sitter>();
        protected readonly List<Walker> walkers = new List<Walker>();

        protected static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        protected static Vector2 W(float wide, float tall) => new Vector2(wide, tall);

        // ---- people ----

        /// Head and shoulders, from the hips up, facing along z. `hat`: 0 none, 1 a round hat, 2 a straw one, 3 a cap of lace
        /// over a knot of hair, as the women of Arles wore it, 4 a lieutenant's red kepi, 5 a Zouave's red cap. The head itself is put on after it, by `Face`.
        protected void Upper(ArtMesh m, string coat, int hat, int arms, float seed, bool shirt = true)
        {
            m.Tone = new Vector4((Hash((int)(seed * 31f), 5, 5) - 0.5f) * 0.24f, 0f, 0f, 0f);
            m.Loft(coat, new[] { V(0f, -0.06f, 0f), V(0f, 0.10f, 0.01f), V(0f, 0.28f, 0f), V(0f, 0.40f, -0.01f), V(0f, 0.488f, -0.012f), V(0f, 0.532f, -0.010f), V(0f, 0.564f, -0.004f), V(0f, 0.588f, 0.002f), V(0f, 0.582f, 0.004f) },
                new[] { W(0.17f, 0.13f), W(0.155f, 0.115f), W(0.185f, 0.125f), W(0.200f, 0.115f), W(0.180f, 0.098f), W(0.140f, 0.080f), W(0.078f, 0.068f), W(0.066f, 0.064f), W(0.050f, 0.050f) }, Vector3.up, 28, 4);
            // The neck and the head are `ArtFaces.Put`: a face that he painted.
            // How a man wore a coat there: a shirt's white collar in two points, lapels that open over it, and buttons.
            if (hat != 3 && shirt)
            {
                m.Turned(P("linen"), V(0f, 0.574f, 0.000f), new[] { W(0.064f, 0f), W(0.061f, 0.022f), W(0.055f, 0.030f), W(0.052f, 0.020f) }, 20);
                m.Loft(P("linen"), new[] { V(0f, 0.586f, 0.050f), V(0f, 0.522f, 0.082f), V(0f, 0.410f, 0.112f), V(0f, 0.330f, 0.122f) }, new[] { W(0.030f, 0.012f), W(0.040f, 0.012f), W(0.026f, 0.010f), W(0.004f, 0.004f) }, Vector3.down, 12, 3);
                for (var side = -1; side <= 1; side += 2)
                {
                    m.Limb(P("linen"), V(side * 0.010f, 0.592f, 0.064f), V(side * 0.040f, 0.558f, 0.080f), 0.013f, 0.007f, V(0f, 0f, 0.004f), 8);
                    m.Loft(coat, new[] { V(side * 0.054f, 0.597f, 0.038f), V(side * 0.058f, 0.590f, 0.046f), V(side * 0.068f, 0.528f, 0.086f), V(side * 0.050f, 0.430f, 0.115f), V(side * 0.010f, 0.320f, 0.130f) }, new[] { W(0.002f, 0.002f), W(0.018f, 0.010f), W(0.034f, 0.010f), W(0.030f, 0.009f), W(0.007f, 0.006f) }, Vector3.down, 10, 3);
                }
                for (var k = 0; k < 4; k++) m.Ball(P("iron"), V(0.012f, 0.285f - 0.075f * k, 0.126f - 0.003f * k), V(0.010f, 0.010f, 0.006f), 0, 0f, false, 5, 9);
            }
            if (hat == 1 || hat == 2) m.Turned(hat == 1 ? P("coat") : P("straw"), V(0f, 0.775f, -0.005f), new[] { W(0.03f, -0.006f), W(hat == 1 ? 0.125f : 0.158f, -0.004f), W(hat == 1 ? 0.133f : 0.167f, 0.003f), W(hat == 1 ? 0.130f : 0.163f, 0.011f), W(0.098f, 0.012f), W(0.090f, 0.026f), W(0.086f, 0.070f), W(0.078f, 0.096f), W(0.058f, 0.112f), W(0.030f, 0.119f), W(0.001f, 0.120f) }, 32);
            // A band around it.
            if (hat == 1 || hat == 2) m.Turned(P("iron"), V(0f, 0.789f, -0.005f), new[] { W(0.0935f, 0f), W(0.0905f, 0.026f) }, 32);
            if (hat == 4)
            {
                // Red above, dark blue below, a gold cord around it and up its sides, and a short peak: it leans to the front, as his does.
                m.Turned(P("iron"), V(0f, 0.782f, -0.004f), new[] { W(0.092f, -0.004f), W(0.0945f, 0.004f), W(0.0935f, 0.036f) }, 32);
                m.Loft(P("red"), new[] { V(0f, 0.814f, -0.004f), V(0f, 0.840f, 0.000f), V(0f, 0.868f, 0.006f), V(0f, 0.880f, 0.010f), V(0f, 0.874f, 0.010f) }, new[] { W(0.0935f, 0.0935f), W(0.090f, 0.090f), W(0.084f, 0.084f), W(0.070f, 0.070f), W(0.004f, 0.004f) }, V(0f, 1f, 0.12f), 32, 4);
                foreach (var up in new[] { 0.800f, 0.817f }) for (var k = 0; k < 24; k++) m.Limb(P("lamplit"), V(Mathf.Sin(k * 0.2618f) * 0.0948f, up, Mathf.Cos(k * 0.2618f) * 0.0948f - 0.004f), V(Mathf.Sin((k + 1) * 0.2618f) * 0.0948f, up, Mathf.Cos((k + 1) * 0.2618f) * 0.0948f - 0.004f), 0.0020f, 0.0020f, Vector3.zero, 5);
                for (var k = 0; k < 4; k++) m.Limb(P("lamplit"), V(Mathf.Sin(k * 1.5708f) * 0.094f, 0.817f, Mathf.Cos(k * 1.5708f) * 0.094f - 0.004f), V(Mathf.Sin(k * 1.5708f) * 0.083f, 0.872f, Mathf.Cos(k * 1.5708f) * 0.083f + 0.006f), 0.0018f, 0.0018f, V(Mathf.Sin(k * 1.5708f), 0f, Mathf.Cos(k * 1.5708f)) * 0.003f, 5);
                m.Loft(P("iron"), new[] { V(0f, 0.786f, 0.068f), V(0f, 0.777f, 0.112f), V(0f, 0.764f, 0.132f) }, new[] { W(0.078f, 0.004f), W(0.066f, 0.004f), W(0.024f, 0.003f) }, V(0f, -0.25f, 1f), 14, 3);
            }
            if (hat == 5)
            {
                // Soft red felt, pushed to the back of the head so that the hair shows over the brow, with a dark blue tassel.
                m.Loft(P("red"), new[] { V(0f, 0.788f, -0.026f), V(0f, 0.806f, -0.030f), V(0f, 0.852f, -0.040f), V(0f, 0.892f, -0.056f), V(0f, 0.908f, -0.068f), V(0f, 0.902f, -0.070f) }, new[] { W(0.090f, 0.088f), W(0.093f, 0.091f), W(0.088f, 0.086f), W(0.068f, 0.066f), W(0.034f, 0.034f), W(0.003f, 0.003f) }, V(0f, 1f, -0.42f), 32, 4);
                m.Limb(P("iron"), V(0f, 0.908f, -0.070f), V(0.074f, 0.846f, -0.128f), 0.0030f, 0.0030f, V(0.02f, 0.03f, -0.02f), 6);
                for (var k = 0; k < 14; k++) m.Limb(P("iron"), V(0.074f, 0.846f, -0.128f), V(0.076f + 0.012f * Mathf.Sin(k * 1.7f), 0.770f - 0.010f * Hash(k, 3, 91), -0.134f + 0.012f * Mathf.Cos(k * 1.7f)), 0.0040f, 0.0024f, Vector3.zero, 5);
            }
            if (hat == 3)
            {
                m.Turned(P("linen"), V(0f, 0.861f, -0.040f), new[] { W(0.043f, -0.004f), W(0.045f, 0.006f), W(0.038f, 0.020f), W(0.022f, 0.027f), W(0.001f, 0.029f) }, 18);
                m.Loft(P("linen"), new[] { V(0f, 0.591f, 0.004f), V(0f, 0.551f, 0.030f), V(0f, 0.475f, 0.074f), V(0f, 0.385f, 0.100f), V(0f, 0.290f, 0.118f) }, new[] { W(0.060f, 0.060f), W(0.084f, 0.054f), W(0.096f, 0.034f), W(0.060f, 0.022f), W(0.010f, 0.010f) }, Vector3.down, 24, 4);
                // Its folds, from both shoulders to where the ends are tucked in.
                for (var side = -1; side <= 1; side += 2)
                    for (var k = 0; k < 4; k++) m.Limb(P("linen"), V(side * (0.040f + 0.016f * k), 0.564f - 0.012f * k, 0.052f - 0.004f * k), V(side * 0.004f, 0.300f + 0.012f * k, 0.128f), 0.007f, 0.004f, V(side * 0.022f, 0f, 0.020f), 7);
            }
            for (var side = -1; side <= 1; side += 2)
            {
                // Arms: 0 at the sides, 1 on a table, 2 one hand carrying a tray at the shoulder, 3 the left one bent for someone to
                // take, 4 the right one through it.
                Vector3 shoulder = V(side * 0.166f, 0.440f, -0.008f), elbow, hand;
                if (arms == 1) { elbow = V(side * 0.24f, 0.20f, 0.10f); hand = V(side * 0.12f, 0.20f, 0.33f); }
                else if (arms == 2 && side < 0) { elbow = V(-0.26f, 0.20f, 0.10f); hand = V(-0.27f, 0.42f, 0.21f); }
                else if (arms == 3 && side < 0) { elbow = V(-0.235f, 0.19f, 0.00f); hand = V(-0.075f, 0.215f, 0.150f); }
                else if (arms == 4 && side > 0) { elbow = V(0.235f, 0.19f, 0.02f); hand = V(0.330f, 0.235f, 0.110f); }
                else { elbow = V(side * 0.24f, 0.18f, -0.02f); hand = V(side * 0.23f, -0.06f, 0.05f); }
                // One sleeve from the neck to the wrist, so that no joint shows: it leaves the coat on top of the shoulder and turns down.
                Vector3 upper = Vector3.Lerp(shoulder, elbow, 0.45f) + V(side * 0.010f, 0f, 0f), lower = Vector3.Lerp(elbow, hand, 0.45f), cuff = hand - (hand - elbow).normalized * 0.004f;
                m.Tube(coat, new[] { V(side * 0.085f, 0.492f, -0.010f), V(side * 0.138f, 0.474f, -0.009f), shoulder + V(side * 0.010f, -0.012f, 0f), upper, elbow, lower, cuff, cuff - (hand - elbow).normalized * 0.006f },
                    new[] { W(0.030f, 0.046f), W(0.050f, 0.057f), W(0.062f, 0.063f), W(0.056f, 0.057f), W(0.050f, 0.051f), W(0.044f, 0.045f), W(0.039f, 0.039f), W(0.026f, 0.026f) }, Vector3.forward, 16, 4);
                // A hand: its back, four fingers that lie together a little bent, and a thumb. Every end is closed, or one sees into it.
                Vector3 on = (hand - elbow).normalized, palm = hand.y < 0f ? V(-side, 0f, 0f) : arms == 2 ? Vector3.up : Vector3.down;
                palm = (palm - on * Vector3.Dot(palm, on)).normalized;
                var over = Vector3.Cross(on, palm).normalized;
                var thumb = Vector3.Dot(over, hand.y < 0f ? Vector3.forward : V(-side, 0f, 0f)) >= 0f ? over : -over;
                void Finger(Vector3 from, Vector3 to, float thick, float thin, Vector3 bow)
                {
                    m.Limb(P("skin"), from, to, thick, thin, bow, 8);
                    m.Ball(P("skin"), to, Vector3.one * (thin * 1.04f), 0, 0f, false, 5, 8);
                }
                for (var k = 0; k < 4; k++)
                {
                    var aside = thumb * (0.0210f - 0.0138f * k);
                    // The back of the hand is as many ridges as it has fingers, each running on into its own.
                    var knuckle = hand + on * (0.066f - 0.004f * k) + aside;
                    m.Limb(P("skin"), hand - on * 0.010f + aside * 0.72f, knuckle, 0.0150f, 0.0128f, Vector3.zero, 8);
                    m.Ball(P("skin"), knuckle, Vector3.one * 0.0128f, 0, 0f, false, 5, 8);
                    var long_ = k == 0 ? 0.060f : k == 1 ? 0.067f : k == 2 ? 0.062f : 0.048f;
                    var bent = knuckle + on * (long_ * 0.52f) + palm * (long_ * 0.14f);
                    m.Limb(P("skin"), knuckle, bent, 0.0108f, 0.0098f, Vector3.zero, 8);
                    Finger(bent, bent + on * (long_ * 0.36f) + palm * (long_ * 0.30f), 0.0098f, 0.0080f, Vector3.zero);
                }
                m.Ball(P("skin"), hand + on * 0.026f + thumb * 0.021f + palm * 0.008f, Vector3.one * 0.0165f, 0, 0f, false, 6, 10);
                Finger(hand + on * 0.026f + thumb * 0.024f + palm * 0.010f, hand + on * 0.074f + thumb * 0.036f + palm * 0.024f, 0.0125f, 0.0090f, thumb * 0.004f);
            }
            if (arms == 2)
            {
                m.Turned(P("marble"), V(-0.27f, 0.475f, 0.21f), new[] { W(0.01f, 0f), W(0.17f, 0f), W(0.18f, 0.02f), W(0.165f, 0.008f), W(0.001f, 0.008f) }, 18);
                for (var k = 0; k < 3; k++) Glass(m, V(-0.27f + 0.08f * Mathf.Cos(k * 2.1f), 0.485f, 0.21f + 0.08f * Mathf.Sin(k * 2.1f)), k);
            }
            m.Tone = Vector4.zero;
        }

        /// One of his sitters' heads, on the shoulders that `Upper` made.
        protected override IEnumerable<string> Fetch(bool behind) => ArtFaces.Near(behind);
        protected void Face(Transform top, bool woman, int i) => ArtFaces.Put(top, ArtFaces.For(woman, i), i * 1.31f, Lit);

        /// Long skirt or apron to the ground; it hides the feet, so whoever wears one glides a little.
        protected void Skirt(ArtMesh m, string look, float high) => m.Loft(look,
            new[] { V(0f, 0.03f, -0.01f), V(0f, 0.25f, -0.01f), V(0f, high * 0.75f, 0f), V(0f, high, 0f) }, new[] { W(0.27f, 0.27f), W(0.24f, 0.24f), W(0.18f, 0.16f), W(0.145f, 0.115f) }, Vector3.up, 18, 3);

        protected void MakeSitter(Vector4 chair, int i)
        {
            var woman = Hash(i, 1, 12) < 0.42f;
            var coat = woman ? new[] { P("dress"), P("shawl"), P("violet") }[i % 3] : new[] { P("coat"), P("coat"), P("jacket") }[i % 3];
            var s = new Sitter { seed = i * 1.31f, yaw = chair.w, place = V(chair.x, chair.y, chair.z), at = Pivot(living, "Guest", V(chair.x, chair.y, chair.z)) };
            s.at.localRotation = Quaternion.Euler(0f, chair.w, 0f);
            Later("Lap", Vector3.zero, m =>
            {
                if (woman)
                    m.Loft(coat, new[] { V(0f, 0.50f, -0.12f), V(0f, 0.53f, 0.10f), V(0f, 0.49f, 0.30f), V(0f, 0.30f, 0.38f), V(0f, 0.03f, 0.40f) }, new[] { W(0.17f, 0.10f), W(0.19f, 0.10f), W(0.19f, 0.10f), W(0.21f, 0.11f), W(0.24f, 0.13f) }, V(0f, -0.4f, 1f), 16, 4);
                else
                    for (var side = -1; side <= 1; side += 2)
                    {
                        m.Limb(P("coat"), V(side * 0.085f, 0.52f, -0.08f), V(side * 0.12f, 0.52f, 0.34f), 0.082f, 0.062f, Vector3.zero, 10);
                        m.Ball(P("coat"), V(side * 0.12f, 0.515f, 0.35f), Vector3.one * 0.063f, 0, 0f, false, 6, 10);
                        m.Limb(P("coat"), V(side * 0.12f, 0.51f, 0.36f), V(side * 0.13f, 0.09f, 0.33f), 0.058f, 0.045f, Vector3.zero, 9);
                        m.Ball(P("iron"), V(side * 0.13f, 0.045f, 0.38f), V(0.045f, 0.045f, 0.12f), 0, 0f, false, 5, 9);
                    }
            }, s.at);
            s.top = Pivot(s.at, "Top", V(0f, 0.55f, -0.08f));
            Later("Coat", Vector3.zero, m => Upper(m, coat, ArtFaces.Hat(woman, i), 1, i), s.top);
            Face(s.top, woman, i);
            s.shoulder = touch.Add("guest", s.top, V(-0.17f, 0.44f, 0f), V(0.17f, 0.44f, 0f), 0.09f);
            sitters.Add(s);
        }

        /// They lean to one another, lift their heads and settle; each to a time of their own. A hand on a shoulder, and they turn
        /// around and nod. Someone who `greets` does so when anyone comes that near.
        protected void Heed(Sitter s, float dt, float greets = 0f)
        {
            var talk = Mathf.PerlinNoise(clock * 0.16f, s.seed * 7f) * 2f - 1f;
            var nod = Mathf.PerlinNoise(clock * 0.45f, s.seed * 13f) * 2f - 1f;
            var lean = Quaternion.Euler(4f + 7f * nod, 26f * talk, 3f * Mathf.Sin(clock * 0.4f + s.seed));
            if (s.shoulder != null)
            {
                var near = greets > 0f && (feet - s.place).sqrMagnitude < greets * greets;
                if (s.shoulder.Touched || near && s.heed <= 0f && s.met < 0.01f) s.heed = 4.5f;
                s.heed -= dt;
                // Whoever greets keeps looking at the one who came, and nods once.
                if (near) s.heed = Mathf.Max(s.heed, 0.1f);
                var from = s.at.InverseTransformPoint(root.TransformPoint(feet));
                var turn = Quaternion.Euler(4f + 9f * Mathf.Max(0f, Mathf.Sin((4.5f - s.heed) * 5f)) * Smooth(2.2f, 3.6f, s.heed), Mathf.Clamp(Mathf.Atan2(from.x, from.z) * Mathf.Rad2Deg, -75f, 75f), 0f);
                s.met = Mathf.MoveTowards(s.met, s.heed > 0f ? 1f : 0f, dt * 1.8f);
                lean = Quaternion.Slerp(lean, turn, Smooth(0f, 1f, s.met));
            }
            s.top.localRotation = lean;
        }

        protected void MakeWalker(int i, bool waiter, bool woman, Vector2[] way, float pace)
        {
            var w = new Walker { waiter = waiter, way = way, where = way[0], pace = pace, seed = i * 2.17f, at = Pivot(living, waiter ? "Waiter" : "Passer-by", Vector3.zero) };
            var tall = woman ? 0.95f : 1.02f;
            var coat = waiter ? P("linen") : woman ? P("shawl") : i % 2 == 0 ? P("coat") : P("jacket");
            Later("Body", Vector3.zero, m =>
            {
                if (woman) Skirt(m, P("dress"), 0.98f);
                if (waiter) m.Loft(P("linen"), new[] { V(0f, 0.22f, 0.055f), V(0f, 0.6f, 0.045f), V(0f, 0.98f, 0.01f) }, new[] { W(0.17f, 0.09f), W(0.165f, 0.10f), W(0.16f, 0.12f) }, Vector3.up, 14, 3);
                if (!woman && !waiter) m.Loft(coat, new[] { V(0f, 0.66f, 0f), V(0f, 0.86f, 0f), V(0f, 0.97f, 0f), V(0f, 1.03f, 0f) }, new[] { W(0.19f, 0.15f), W(0.178f, 0.138f), W(0.173f, 0.133f), W(0.115f, 0.08f) }, Vector3.up, 14, 3);
            }, w.at);
            var top = Pivot(w.at, "Top", V(0f, 0.97f, 0f));
            Later("Coat", Vector3.zero, m => Upper(m, coat, waiter ? 0 : ArtFaces.Hat(woman, i), waiter ? 2 : 0, i), top);
            Face(top, woman, i + 2);
            w.me = new Sitter { at = w.at, top = top, seed = i * 1.31f };
            Transform Leg(float side)
            {
                var hip = Pivot(w.at, "Leg", V(side * 0.085f, 0.92f, 0f));
                Later("Leg", Vector3.zero, m =>
                {
                    m.Limb(P("coat"), V(0f, 0.04f, 0f), V(0f, -0.84f, 0f), 0.082f, 0.048f, V(0f, 0f, 0.02f), 10);
                    m.Ball(P("iron"), V(0f, -0.87f, 0.05f), V(0.045f, 0.045f, 0.125f), 0, 0f, false, 5, 9);
                }, hip);
                return hip;
            }
            if (!woman) { w.left = Leg(-1f); w.right = Leg(1f); }
            w.at.localScale = Vector3.one * tall;
            var d = way[1] - way[0];
            w.yaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
            w.next = 1;
            walkers.Add(w);
        }

        /// Along their way and back again, or around it. Nobody walks into the person: they slow, stand and wait.
        protected void Go(Walker w, float dt)
        {
            var goal = w.way[w.next];
            var to = goal - w.where;
            var far = to.magnitude;
            var me = new Vector2(feet.x, feet.z) - w.where;
            var ahead = far > 0.01f ? Vector2.Dot(me, to / far) : 0f;
            var blocked = me.magnitude < 0.75f || ahead > 0f && me.magnitude < 1.5f && Mathf.Abs(me.x * to.y - me.y * to.x) / Mathf.Max(far, 0.01f) < 0.65f;
            foreach (var other in walkers)
                if (other != w && Vector2.Dot(other.where - w.where, to) > 0f && (other.where - w.where).sqrMagnitude < 0.7f) blocked |= other.seed < w.seed;
            if (w.pause > 0f) w.pause -= dt;
            // Someone who stays in the way is left in peace: after a while they turn and go back.
            w.held = blocked ? w.held + dt : 0f;
            if (w.held > 5f)
            {
                w.held = 0f;
                w.turn = -w.turn;
                w.next = Mathf.Clamp(w.next + w.turn, 0, w.way.Length - 1);
                return;
            }
            var want = blocked || w.pause > 0f ? 0f : w.pace * Mathf.Clamp(far * 1.4f, 0.25f, 1f);
            w.speed = Mathf.MoveTowards(w.speed, want, dt * (blocked ? 4f : 1.4f));
            if (far < 0.10f)
            {
                if (w.next + w.turn < 0 || w.next + w.turn >= w.way.Length) w.turn = -w.turn;
                w.next += w.turn;
                w.pause = w.waiter ? 2.2f + 2f * Hash(w.next, (int)clock, 3) : w.next == 1 || w.next == w.way.Length - 2 ? 1.2f : 0f;
            }
            else w.where += to / far * Mathf.Min(w.speed * dt, far);
            if (far > 0.12f && w.speed > 0.05f) w.yaw = Mathf.LerpAngle(w.yaw, Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg, 1f - Mathf.Exp(-dt * 4f));
            else if (blocked && me.magnitude < 2f) w.yaw = Mathf.LerpAngle(w.yaw, Mathf.Atan2(me.x, me.y) * Mathf.Rad2Deg, 1f - Mathf.Exp(-dt * 1.5f));
            w.step += w.speed * dt * 4.4f;
            var going = Mathf.Clamp01(w.speed / 0.8f);
            w.at.localPosition = V(w.where.x, Ground(w.where.x, w.where.y) + 0.02f * going * Mathf.Abs(Mathf.Sin(w.step)), w.where.y);
            w.at.localRotation = Quaternion.Euler(1.5f * going, w.yaw, 1.4f * going * Mathf.Sin(w.step));
            if (w.left == null) return;
            w.left.localRotation = Quaternion.Euler(24f * going * Mathf.Sin(w.step), 0f, 0f);
            w.right.localRotation = Quaternion.Euler(-24f * going * Mathf.Sin(w.step), 0f, 0f);
        }

        /// A round part of an animal with its coat on: a dark body, and over it short strokes that lie toward the tail.
        /// No stroke touches what is `bare`: an eye, say.
        protected void Coat(ArtMesh m, string look, Vector3 at, Vector3 size, int strokes, int seed, System.Func<Vector3, bool> bare = null)
        {
            var tone = m.Tone;
            m.Tone = new Vector4(-0.10f, 0f, 0f, 0f);
            m.Ball(look, at, size * 0.98f, 0, 0f, false, 9, 14, new Vector2(size.z * 5f, size.y * 3f));
            m.Tone = tone;
            for (var k = 0; k < ArtLevel.Of(strokes); k++)
            {
                float u = Hash(k, seed, 51) * 2f - 1f, a = Hash(k, seed, 52) * 6.2832f, r = Mathf.Sqrt(1f - u * u);
                var way = V(Mathf.Cos(a) * r, u, Mathf.Sin(a) * r);
                var skin = Vector3.Scale(way, size);
                var up = V(way.x / size.x, way.y / size.y, way.z / size.z).normalized;
                var lie = Vector3.ProjectOnPlane(V((Hash(k, seed, 53) - 0.5f) * 0.6f, -0.45f, -1f), up);
                if (lie.sqrMagnitude < 0.05f) lie = Vector3.ProjectOnPlane(Vector3.down, up);
                lie.Normalize();
                var side = Vector3.Cross(up, lie);
                float longer = Mathf.Lerp(0.022f, 0.042f, Hash(k, seed, 54)), wide = longer * 0.30f, shade = (Hash(k, seed, 55) - 0.45f) * 0.5f;
                if (bare != null && (bare(at + skin) || bare(at + skin + lie * (longer * 0.5f)) || bare(at + skin + lie * longer))) continue;
                m.Grid(look, 1, 2, (p, q) => at + skin * (1f - 0.35f * q * longer / size.magnitude) + lie * (q * longer) + up * (0.0015f + 0.007f * Mathf.Sin(q * 2.2f)) + side * ((p - 0.5f) * wide * (q > 0.9f ? 0.25f : 1f)),
                    (p, q) => new Vector2(q * longer + skin.z, p * wide + skin.y), p => up, (p, q) => new Vector4(shade, 0f, 0f, 0f));
            }
        }

        /// What one sees down a street that leaves a square: the road going on between fields, poplars, and a rise that
        /// closes the view. Nobody walks there, so it is far country: no walls to feel and no shadows. `from` is where the
        /// last house ends, `turn` the way the road goes. The looks: road, two fields, light and dark strokes, leaf, dark leaf, bark.
        protected static void WayOut(ArtMesh m, Vector3 from, float turn, int seed, params string[] looks)
        {
            m.Zone("far way out");
            m.Tone = Vector4.zero;
            Vector3 ahead = Quaternion.Euler(0f, turn, 0f) * Vector3.forward, right = Quaternion.Euler(0f, turn, 0f) * Vector3.right;
            const float End = 170f;
            float Bend(float f) => 9f * Smooth(12f, 90f, f) * Mathf.Sin(f * 0.021f);
            float High(float s, float f) => -0.05f + (0.5f * Noise(s * 0.05f + 9f, f * 0.05f, seed) - 0.1f) * Smooth(6f, 40f, f) * Smooth(1.8f, 7f, Mathf.Abs(s - Bend(f))) + 8f * Smooth(95f, End, f);
            Vector3 At(float s, float f, float over = 0f) => from + right * s + ahead * f + Vector3.up * (High(s, f) + over);
            // Fields one behind the other, each as wide as can be seen through the gap.
            var fields = new[] { 0f, 20f, 44f, 78f, 116f, End };
            for (var k = 0; k + 1 < fields.Length; k++)
            {
                float f0 = fields[k], f1 = fields[k + 1], shade = (Hash(k, seed, 7) - 0.5f) * 0.3f;
                float S(float u, float v) => (u * 2f - 1f) * (7f + 0.62f * Mathf.Lerp(f0, f1, v));
                m.Grid(looks[1 + k % 2], 44, 12, (u, v) => At(S(u, v), Mathf.Lerp(f0, f1, v)), (u, v) => new Vector2(S(u, v), Mathf.Lerp(f0, f1, v)), p => Vector3.up,
                    (u, v) => new Vector4(shade + 0.3f * (Noise(u * 14f, v * 6f + k * 9f, seed + 1) - 0.5f), 0f, 0f, 0f));
            }
            m.Grid(looks[0], 6, 90, (u, v) => { var f = v * 128f; return At(Bend(f) + (u - 0.5f) * 3.4f, f, 0.035f + 0.03f * Mathf.Sin(u * Mathf.PI)); }, (u, v) => new Vector2(u * 3.4f, v * 128f), p => Vector3.up);
            var random = new System.Random(seed);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            void Lay(string look, Vector3 at, Vector3 way, Vector3 face, float longer, float wide, float tone)
            {
                var side = Vector3.Cross(way, face + Vector3.right * 0.01f).normalized;
                m.Grid(look, 1, 2, (p, q) => at + way * (q * longer) + side * ((p - 0.5f) * wide * (q > 0.9f ? 0.3f : q > 0.4f ? 1.4f : 0.7f)), (p, q) => new Vector2(q * longer + seed % 61, p * wide * 3f), p => face + Vector3.up * 0.2f, (p, q) => new Vector4(tone, 0.2f + 0.3f * q, 0f, 0f));
            }
            // What grows there, in strokes that get bigger with the distance.
            for (var k = 0; k < ArtLevel.Of(5200); k++)
            {
                float f = 1f + 109f * Mathf.Pow(R(0f, 1f), 1.5f), s = R(-1f, 1f) * (6f + 0.6f * f), off = Mathf.Abs(s - Bend(f));
                if (off < 1.9f) continue;
                var grow = (0.55f + f * 0.024f) * (off < 3f ? 1.25f : 1f);
                Lay(looks[R(0f, 1f) < 0.6f ? 3 : 4], At(s, f, -0.03f), (Vector3.up + right * R(-0.5f, 0.7f) + ahead * R(-0.3f, 0.3f)).normalized, -ahead, R(0.32f, 0.6f) * grow, R(0.05f, 0.09f) * grow, R(-0.2f, 0.25f));
            }
            // Poplars along the road, thin and leaning a little, no two alike.
            for (var k = 0; k < 6; k++)
            {
                float f = 17f + k * 13f + R(-3f, 3f), s = Bend(f) + (k % 2 == 0 ? -1f : 1f) * R(3.6f, 5.6f), high = R(8f, 12f), wide = R(0.9f, 1.35f);
                Vector3 foot = At(s, f, -0.1f), top = foot + Vector3.up * high + right * R(-0.5f, 0.5f);
                m.Limb(looks[7], foot, Vector3.Lerp(foot, top, 0.9f), 0.19f, 0.04f, right * R(-0.2f, 0.2f), 7);
                for (var q = 0; q < ArtLevel.Of(430); q++)
                {
                    float up = R(0.13f, 1f), a = R(0f, 6.2832f), round = wide * Mathf.Sin(Mathf.PI * Mathf.Pow(up, 0.75f) * 0.94f + 0.12f) * Mathf.Sqrt(R(0.1f, 1f));
                    var out_ = right * Mathf.Cos(a) + ahead * Mathf.Sin(a);
                    Lay(looks[R(0f, 1f) < 0.5f ? 5 : 6], Vector3.Lerp(foot, top, up) + out_ * round, (Vector3.up + out_ * R(0.1f, 0.55f)).normalized, out_, R(0.5f, 1.0f), R(0.13f, 0.2f), R(-0.22f, 0.22f));
                }
            }
        }

        protected void Glass(ArtMesh m, Vector3 at, int seed)
        {
            m.Turned(P("marble"), at, new[] { W(0.04f, 0f), W(0.062f, 0.008f), W(0.001f, 0.010f) }, 14);
            m.Turned(seed % 2 == 0 ? P("absinthe") : P("wine"), at + Vector3.up * 0.01f, new[] { W(0.022f, 0f), W(0.008f, 0.02f), W(0.009f, 0.05f), W(0.032f, 0.07f), W(0.036f, 0.125f), W(0.001f, 0.12f) }, 12);
        }

        /// Rush seat, bent back, four thin legs. It faces along its own z.
        protected void Chair(ArtMesh m, Vector3 at, float yaw)
        {
            var turn = Quaternion.Euler(0f, yaw, 0f);
            Vector3 L(float x, float y, float z) => at + turn * new Vector3(x, y, z);
            m.Tone = new Vector4((Hash((int)(at.x * 31f), (int)(at.z * 17f), 4) - 0.5f) * 0.2f, 0f, 0f, 0f);
            m.Board(P("rush"), L(0f, 0.445f, 0f), new Vector3(0.40f, 0.045f, 0.38f), yaw);
            for (var sx = -1; sx <= 1; sx += 2)
            {
                m.Limb(P("iron"), L(sx * 0.18f, 0.44f, 0.17f), L(sx * 0.19f, 0f, 0.19f), 0.016f, 0.014f, Vector3.zero, 6);
                m.Limb(P("iron"), L(sx * 0.17f, 0.88f, -0.24f), L(sx * 0.18f, 0f, -0.20f), 0.016f, 0.015f, turn * new Vector3(0f, 0f, 0.05f), 6);
                m.Bar(P("iron"), L(sx * 0.185f, 0.2f, 0.18f), L(sx * 0.18f, 0.2f, -0.18f), 0.018f);
            }
            m.Limb(P("iron"), L(-0.175f, 0.87f, -0.24f), L(0.175f, 0.87f, -0.24f), 0.017f, 0.017f, Vector3.up * 0.05f + turn * new Vector3(0f, 0f, -0.05f), 7);
            m.Limb(P("iron"), L(-0.175f, 0.66f, -0.215f), L(0.175f, 0.66f, -0.215f), 0.014f, 0.014f, turn * new Vector3(0f, 0f, -0.05f), 7);
            m.Tone = Vector4.zero;
        }

        /// Short strokes of coat over a limb of any length: its middle line, and how wide and deep it is at each point.
        protected void Hair(ArtMesh m, string look, Vector3[] line, Vector2[] size, int strokes, int seed, float longest = 0.075f)
        {
            // As many to every hand's breadth, however long the stretch between two points is.
            var long_ = 0f;
            var sizes = System.Array.ConvertAll(size, one => (Vector3)one);
            for (var j = 1; j < line.Length; j++) long_ += (line[j] - line[j - 1]).magnitude;
            for (var k = 0; k < ArtLevel.Of(strokes); k++)
            {
                float left = Hash(k, seed, 61) * long_ * 0.9999f, a = Hash(k, seed, 62) * 6.2832f, f = 0f;
                var i = 0;
                for (; i < line.Length - 1; i++) { var one = (line[i + 1] - line[i]).magnitude; if (left <= one || i == line.Length - 2) { f = Mathf.Clamp01(left / one); break; } left -= one; }
                // Laid on the curve the body under it is drawn along, and along its slope there, or the coat would lie beneath the skin.
                Vector3 across = Vector3.right, over = Vector3.Cross((line[i + 1] - line[i]).normalized, across).normalized;
                Vector3 On(float to) { Vector2 r = ArtMesh.Through(sizes, to); return ArtMesh.Through(line, to) + across * (Mathf.Cos(a) * r.x) + over * (Mathf.Sin(a) * r.y); }
                Vector2 s = ArtMesh.Through(sizes, i + f);
                var at = On(i + f);
                var run = (On(Mathf.Min(i + f + 0.08f, line.Length - 1)) - On(Mathf.Max(i + f - 0.08f, 0f))).normalized;
                var up = Vector3.ProjectOnPlane(across * (Mathf.Cos(a) / Mathf.Max(s.x, 0.01f)) + over * (Mathf.Sin(a) / Mathf.Max(s.y, 0.01f)), run).normalized;
                var lie = Vector3.ProjectOnPlane(-run + Vector3.down * 0.35f + across * ((Hash(k, seed, 63) - 0.5f) * 0.5f), up).normalized;
                var side = Vector3.Cross(up, lie);
                float longer = longest * Mathf.Lerp(0.55f, 1f, Hash(k, seed, 64)), wide = longer * 0.24f, shade = (Hash(k, seed, 65) - 0.45f) * 0.42f;
                m.Grid(look, 1, 2, (p, q) => at + lie * (q * longer) + up * (0.003f + 0.009f * Mathf.Sin(q * 2.2f)) + side * ((p - 0.5f) * wide * (q > 0.9f ? 0.25f : 1f)),
                    (p, q) => new Vector2(q * longer + at.z, p * wide + at.y), p => up, (p, q) => new Vector4(shade, 0f, 0f, 0f));
            }
        }

        /// A cab horse in harness, facing along z: the body, and the neck and tail that move. It is made to be stood beside.
        /// With room for eight `legs` it can walk: four from the shoulder and the hip, front left first, and then four from the knee and the hock.
        protected (Transform, Transform, Transform) MakeHorse(Transform under, Vector3 at, bool harness = true, Transform[] legs = null)
        {
            var horse = Pivot(under, "Horse", at);
            // Darker down the legs and along the back, paler under the belly, and faintly dappled over the quarters.
            float Dapple(Vector3 p) => -0.20f * Smooth(0.75f, 0.30f, p.y) + 0.10f * Smooth(1.05f, 0.88f, p.y) * Smooth(0.75f, 0.88f, p.y) - 0.08f * Smooth(1.36f, 1.46f, p.y) + 0.07f * Mathf.Sin(p.z * 34f + 2f * Mathf.Sin(p.y * 21f)) * Mathf.Sin(p.y * 38f) * Smooth(0.9f, 1.1f, p.y);
            // The hair runs back from the chest, down the shoulder and the quarters, and straight down the legs.
            Vector3 Grows(Vector3 p) => V(p.x * 0.6f, -0.45f - 5f * Mathf.Max(0f, 0.95f - p.y), -1f);
            string Coated(Vector3 p) => P("horse");
            // Below the knee and the hock there is only bone and sinew, and the hoof under a slope of its own. `o` is what it hangs from.
            void Low(ArtMesh m, float side, bool front, Vector3 o)
            {
                float x = side * 0.15f;
                Vector3 U(float a, float b, float c) => V(a - o.x, b - o.y, c - o.z);
                float Shade(Vector3 p) => Dapple(p + o);
                if (front)
                    new ArtHide()
                        .Limb(U(x, 0.700f, 0.466f), U(x, 0.600f, 0.474f), 0.062f, 0.048f, 0.02f, 0.9f)
                        .Ball(U(x, 0.590f, 0.482f), V(0.046f, 0.062f, 0.048f), 0.025f)
                        .Limb(U(x, 0.550f, 0.474f), U(x, 0.220f, 0.464f), 0.037f, 0.031f, 0.02f, 0.85f)
                        .Limb(U(x, 0.540f, 0.448f), U(x, 0.210f, 0.436f), 0.016f, 0.016f, 0.012f)
                        .Ball(U(x, 0.190f, 0.462f), V(0.041f, 0.044f, 0.046f), 0.02f)
                        .Limb(U(x, 0.175f, 0.468f), U(x, 0.095f, 0.505f), 0.034f, 0.041f, 0.02f)
                        .Skin(m, 0.017f, Coated, Shade).Fur(m, 700, 0.055f, 0.012f, 10 + (int)side, Coated, p => p.y + o.y < 0.24f ? V(0f, -1f, -0.7f) : Vector3.down, Shade, 0.09f);
                else
                    new ArtHide()
                        .Limb(U(x, 0.640f, -0.595f), U(x, 0.550f, -0.655f), 0.064f, 0.050f, 0.02f, 0.85f)
                        .Ball(U(x, 0.535f, -0.665f), V(0.043f, 0.060f, 0.054f), 0.025f)
                        .Ball(U(x, 0.575f, -0.705f), V(0.022f, 0.034f, 0.022f), 0.02f)
                        .Limb(U(x, 0.500f, -0.665f), U(x, 0.200f, -0.632f), 0.039f, 0.032f, 0.02f, 0.85f)
                        .Limb(U(x, 0.500f, -0.692f), U(x, 0.200f, -0.660f), 0.016f, 0.016f, 0.012f)
                        .Ball(U(x, 0.180f, -0.632f), V(0.041f, 0.044f, 0.046f), 0.02f)
                        .Limb(U(x, 0.165f, -0.626f), U(x, 0.095f, -0.592f), 0.034f, 0.041f, 0.02f)
                        .Skin(m, 0.017f, Coated, Shade).Fur(m, 700, 0.055f, 0.012f, 14 + (int)side, Coated, p => p.y + o.y < 0.24f ? V(0f, -1f, -0.7f) : Vector3.down, Shade, 0.09f);
                var z = front ? 0.522f : -0.575f;
                m.Loft(P("iron"), new[] { U(x, 0f, z + 0.012f), U(x, 0.012f, z + 0.012f), U(x, 0.060f, z + 0.002f), U(x, 0.105f, z - 0.012f), U(x, 0.112f, z - 0.014f) }, new[] { W(0.060f, 0.070f), W(0.061f, 0.071f), W(0.053f, 0.059f), W(0.045f, 0.047f), W(0.030f, 0.032f) }, Vector3.up, 18, 3);
            }
            // What joins them to the body, for a horse that walks.
            void High(ArtMesh m, float side, bool front, Vector3 o)
            {
                Vector3 U(float a, float b, float c) => V(side * a - o.x, b - o.y, c - o.z);
                var hide = new ArtHide();
                if (front) hide.Ball(U(0.150f, 1.02f, 0.445f), V(0.088f, 0.140f, 0.120f), 0.06f).Limb(U(0.150f, 0.980f, 0.440f), U(0.150f, 0.640f, 0.470f), 0.102f, 0.058f, 0.07f, 0.85f).Ball(U(0.150f, 0.610f, 0.476f), V(0.050f, 0.060f, 0.050f), 0.03f);
                else hide.Limb(U(0.130f, 1.08f, -0.570f), U(0.145f, 0.800f, -0.490f), 0.160f, 0.105f, 0.08f, 0.78f).Limb(U(0.145f, 0.800f, -0.490f), U(0.150f, 0.550f, -0.650f), 0.098f, 0.052f, 0.05f, 0.82f);
                hide.Skin(m, 0.022f, Coated, p => Dapple(p + o)).Fur(m, 1100, 0.075f, 0.016f, 40 + (int)side + (front ? 0 : 4), Coated, p => Grows(p + o), p => Dapple(p + o), 0.08f);
            }
            Later("Horse coat", Vector3.zero, m =>
            {
                var hide = new ArtHide()
                    .Ball(V(0f, 1.13f, 0.14f), V(0.255f, 0.305f, 0.50f), 0.10f)
                    .Limb(V(0f, 1.215f, 0.15f), V(0f, 1.235f, -0.50f), 0.225f, 0.220f, 0.12f)
                    .Ball(V(0f, 1.215f, -0.56f), V(0.235f, 0.250f, 0.265f), 0.10f)
                    .Balls(V(0.105f, 1.12f, -0.655f), V(0.125f, 0.200f, 0.150f), 0.09f);
                if (legs == null) hide
                    .Limbs(V(0.130f, 1.08f, -0.570f), V(0.145f, 0.800f, -0.490f), 0.160f, 0.105f, 0.08f, 0.78f)
                    .Limbs(V(0.145f, 0.800f, -0.490f), V(0.150f, 0.550f, -0.650f), 0.098f, 0.052f, 0.05f, 0.82f);
                hide
                    .Ball(V(0f, 1.42f, 0.42f), V(0.070f, 0.085f, 0.200f), 0.12f)
                    .Balls(V(0.150f, 1.13f, 0.450f), V(0.095f, 0.250f, 0.165f), 0.07f)
                    .Balls(V(0.085f, 1.06f, 0.610f), V(0.110f, 0.150f, 0.120f), 0.07f);
                if (legs == null) hide
                    .Limbs(V(0.150f, 0.980f, 0.440f), V(0.150f, 0.640f, 0.470f), 0.102f, 0.058f, 0.07f, 0.85f);
                hide
                    .Limb(V(0f, 1.20f, 0.46f), V(0f, 1.40f, 0.70f), 0.200f, 0.165f, 0.12f, 0.70f)
                    .Skin(m, 0.030f, Coated, Dapple).Fur(m, 7000, 0.095f, 0.020f, 1, Coated, Grows, Dapple, 0.07f);
                if (legs == null) foreach (var side in new[] { -1f, 1f }) foreach (var front in new[] { true, false }) Low(m, side, front, Vector3.zero);
                if (!harness) return;
                // The collar, and a strap back to the shafts on each side.
                Vector3 Collar(float a) => V(0.27f * Mathf.Sin(a), 1.20f + 0.34f * Mathf.Cos(a), 0.52f + 0.05f * Mathf.Cos(a));
                for (var k = 0; k < 20; k++) m.Limb(P("door"), Collar(k * 0.31416f), Collar((k + 1) * 0.31416f), 0.036f, 0.036f, Vector3.zero, 7);
                for (var side = -1; side <= 1; side += 2) m.Bar(P("door"), V(side * 0.28f, 1.12f, 0.50f), V(side * 0.34f, 1.05f, -0.75f), 0.035f);
            }, horse);
            for (var k = 0; legs != null && k < 4; k++)
            {
                float side = k % 2 == 0 ? -1f : 1f;
                var front = k < 2;
                Vector3 hip = front ? V(side * 0.150f, 0.98f, 0.44f) : V(side * 0.130f, 1.06f, -0.56f), knee = front ? V(side * 0.150f, 0.61f, 0.474f) : V(side * 0.150f, 0.545f, -0.660f);
                legs[k] = Pivot(horse, "Leg", hip);
                Later("Leg", Vector3.zero, m => High(m, side, front, hip), legs[k]);
                legs[k + 4] = Pivot(legs[k], "Below", knee - hip);
                Later("Below", Vector3.zero, m => Low(m, side, front, knee), legs[k + 4]);
            }
            var horseHead = Pivot(horse, "Neck", V(0f, 1.28f, 0.62f));
            Later("Neck coat", Vector3.zero, m =>
            {
                new ArtHide()
                    .Limb(V(0f, -0.120f, -0.060f), V(0f, 0.080f, 0.075f), 0.205f, 0.170f, 0.05f, 0.66f)
                    .Limb(V(0f, 0.080f, 0.075f), V(0f, 0.320f, 0.215f), 0.170f, 0.118f, 0.05f, 0.62f)
                    .Limb(V(0f, 0.320f, 0.215f), V(0f, 0.560f, 0.330f), 0.118f, 0.082f, 0.05f, 0.70f)
                    .Limb(V(0f, 0.180f, -0.030f), V(0f, 0.600f, 0.265f), 0.052f, 0.040f, 0.05f, 0.70f)
                    .Skin(m, 0.022f, Coated).Fur(m, 2400, 0.070f, 0.016f, 20, Coated, p => V(p.x, -1f, -0.45f), null, 0.07f);
                // The mane falls to the side away from the pavement, lock over lock.
                for (var k = 0; k < 130; k++)
                {
                    var v = k / 129f;
                    var crest = Vector3.Lerp(V(0f, 0.12f, -0.09f), V(0f, 0.63f, 0.25f), v) + V((Hash(k, 1, 66) - 0.5f) * 0.02f, 0f, 0f);
                    var wide = Mathf.Lerp(0.145f, 0.08f, v);
                    float falls = Mathf.Lerp(0.16f, 0.25f, Hash(k, 2, 66));
                    m.Tone = new Vector4((Hash(k, 3, 66) - 0.5f) * 0.4f, 0f, 0f, 0f);
                    m.Limb(P("hair"), crest, crest + V(-wide - 0.012f - 0.02f * Hash(k, 5, 66), -falls, 0.02f + 0.05f * Hash(k, 4, 66)), 0.0095f, 0.0022f, V(-0.055f, 0.055f, 0f), 5);
                }
                m.Tone = Vector4.zero;
            }, horseHead);
            // The head lies along its own z from the poll to the lips, with the front of the face up.
            var skull = Pivot(horseHead, "Skull", V(0f, 0.60f, 0.32f));
            skull.localRotation = Quaternion.LookRotation(V(0f, -0.70f, 0.714f), V(0f, 0.714f, 0.70f));
            Later("Head coat", Vector3.zero, m =>
            {
                // A white mark down its face, and a soft gray muzzle.
                string Face(Vector3 p) => p.z > 0.408f + 0.012f * Mathf.Sin(p.x * 130f + p.y * 90f) ? P("muzzle") : p.y > 0.022f && Mathf.Abs(p.x) < 0.021f - 0.03f * Mathf.Max(0f, p.z - 0.25f) + 0.004f * Mathf.Sin(p.z * 95f) && p.z > 0.075f ? P("linen") : P("horse");
                float Hollows(Vector3 p) => -0.16f * Smooth(-0.05f, -0.11f, p.y) - 0.14f * Smooth(0.034f, 0.014f, V(Mathf.Abs(p.x) - 0.070f, p.y - 0.004f, p.z - 0.138f).magnitude);
                new ArtHide()
                    .Ball(V(0f, -0.014f, 0.050f), V(0.070f, 0.076f, 0.105f), 0.04f)
                    .Balls(V(0.033f, -0.070f, 0.125f), V(0.038f, 0.090f, 0.098f), 0.035f)
                    .Balls(V(0.050f, 0.020f, 0.130f), V(0.023f, 0.021f, 0.048f), 0.03f)
                    .Limb(V(0f, -0.006f, 0.120f), V(0f, -0.012f, 0.430f), 0.061f, 0.044f, 0.04f, 0.88f)
                    .Limb(V(0f, -0.078f, 0.180f), V(0f, -0.066f, 0.430f), 0.040f, 0.027f, 0.04f, 0.9f)
                    .Limbs(V(0.050f, -0.018f, 0.170f), V(0.041f, -0.030f, 0.310f), 0.012f, 0.007f, 0.02f)
                    .Ball(V(0f, -0.030f, 0.458f), V(0.047f, 0.050f, 0.056f), 0.04f)
                    .Balls(V(0.027f, 0.000f, 0.476f), V(0.021f, 0.024f, 0.030f), 0.018f)
                    .Ball(V(0f, -0.050f, 0.498f), V(0.036f, 0.026f, 0.028f), 0.02f)
                    .Ball(V(0f, -0.090f, 0.460f), V(0.028f, 0.021f, 0.036f), 0.02f)
                    .Balls(V(0.062f, 0.021f, 0.137f), V(0.014f, 0.008f, 0.026f), 0.010f)
                    .Cut(V(0.040f, 0.003f, 0.500f), V(0.008f, 0.013f, 0.013f), 0.007f).Cut(V(-0.040f, 0.003f, 0.500f), V(0.008f, 0.013f, 0.013f), 0.007f)
                    .Cut(V(0f, -0.0745f, 0.490f), V(0.070f, 0.0030f, 0.050f), 0.006f)
                    .Skin(m, 0.0125f, Face, Hollows).Fur(m, 2600, 0.032f, 0.0085f, 30, Face, p => V(p.x * 2f, -0.3f, -1f), Hollows, 0.08f);
                for (var k = 0; k < 14; k++)
                {
                    var x = (k - 6.5f) * 0.006f;
                    m.Limb(P("hair"), V(x, 0.060f, 0.0f), V(x * 1.9f, 0.066f, 0.115f + 0.05f * Hash(k, 6, 66)), 0.009f, 0.003f, V(0f, 0.022f, 0f), 5);
                }
                // The bridle: over the brow, around the nose, and a strap down each cheek.
                void Around(float z, Vector2 r, float low)
                {
                    for (var k = 0; k < 18; k++)
                    {
                        Vector3 O(int q) => V(r.x * Mathf.Sin(q * 0.34907f), low + r.y * Mathf.Cos(q * 0.34907f), z - 0.02f * Mathf.Cos(q * 0.34907f));
                        m.Limb(P("door"), O(k), O(k + 1), 0.0075f, 0.0075f, Vector3.zero, 5);
                    }
                }
                Around(0.052f, W(0.086f, 0.092f), -0.014f);
                Around(0.350f, W(0.060f, 0.086f), -0.030f);
                for (var side = -1; side <= 1; side += 2)
                {
                    m.Limb(P("door"), V(side * 0.086f, -0.02f, 0.052f), V(side * 0.061f, -0.034f, 0.350f), 0.0075f, 0.0075f, V(side * 0.010f, -0.02f, 0f), 5);
                    m.Ball(P("lamplit"), V(side * 0.063f, -0.034f, 0.350f), Vector3.one * 0.013f, 0, 0f, false, 5, 8);
                }
            }, skull);
            var eyes = Pivot(skull, "Eyes", V(0f, 0.004f, 0.138f));
            Made("Eyes", Vector3.zero, m =>
            {
                // A horse's pupil lies on its side.
                foreach (var side in new[] { -1f, 1f })
                    m.Eye(new ArtHide.EyeAt { center = V(side * 0.0655f, 0f, 0f), look = V(side, 0.05f, 0.35f).normalized, size = 0.0215f }, P("iron"), P("hair"), P("linen"), P("horse"), new Vector2(0.80f, 0.46f));
            }, eyes);
            foreach (var side in new[] { -1f, 1f })
            {
                var ear = Pivot(horseHead, side < 0f ? "Ear left" : "Ear right", V(side * 0.05f, 0.61f, 0.33f));
                Made("Ear", Vector3.zero, m => m.Loft(P("horse"), new[] { V(0f, 0f, 0f), V(side * 0.006f, 0.05f, 0f), V(side * 0.012f, 0.10f, 0.002f), V(side * 0.016f, 0.145f, 0.006f) }, new[] { W(0.022f, 0.018f), W(0.030f, 0.020f), W(0.021f, 0.014f), W(0.002f, 0.002f) }, Vector3.forward, 9, 3), ear);
            }
            var horseTail = Pivot(horse, "Tail", V(0f, 1.24f, -0.78f));
            Later("Tail", Vector3.zero, m =>
            {
                // It leaves the dock in one lock and opens as it falls.
                for (var k = 0; k < 44; k++)
                {
                    float a = Hash(k, 1, 67) * 6.2832f, r = Mathf.Sqrt(Hash(k, 2, 67)), long_ = 0.62f + 0.20f * Hash(k, 3, 67);
                    m.Tone = new Vector4((Hash(k, 4, 67) - 0.5f) * 0.4f, 0f, 0f, 0f);
                    m.Limb(P("hair"), V(0.020f * r * Mathf.Sin(a), 0.010f + 0.020f * r * Mathf.Cos(a), 0.03f), V(0.075f * r * Mathf.Sin(a), -long_, -0.09f + 0.060f * r * Mathf.Cos(a)), 0.013f, 0.0028f, V(0.02f * Mathf.Sin(a * 2f), 0.06f, -0.10f), 6);
                }
                m.Tone = Vector4.zero;
            }, horseTail);
            return (horse, horseHead, horseTail);
        }

        /// How a horse takes someone: it watches them come, turns to an open hand and lowers its head into it, and while it is
        /// stroked its ears go soft and it blows. Petted on the side, its skin shivers there.
        protected sealed class Mount
        {
            public Transform at, head, tail, left, right, eyes;
            public ArtTouch.Soft neck, face, side;
            public float calm, yaw, low, next, shiver;
        }

        protected Mount Tame(Transform at, Transform head, Transform tail) => new Mount
        {
            at = at, head = head, tail = tail, left = head.Find("Ear left"), right = head.Find("Ear right"), eyes = head.Find("Skull/Eyes"),
            neck = touch.Add("horse-neck", head, V(0f, 0.10f, 0.08f), V(0f, 0.44f, 0.28f), 0.16f),
            face = touch.Add("horse-face", head.Find("Skull"), V(0f, -0.012f, 0.10f), V(0f, -0.022f, 0.46f), 0.062f),
            side = touch.Add("horse-side", at, V(0f, 1.15f, -0.55f), V(0f, 1.18f, 0.5f), 0.29f),
        };

        protected void Stand(Mount h, ArtContext ctx, bool there)
        {
            var dt = ctx.deltaTime;
            var pet = Mathf.Max(h.neck.Pet, h.face.Pet);
            h.calm = Mathf.MoveTowards(h.calm, Mathf.Max(pet, h.side.Pet * 0.8f), dt * 0.8f);
            // Toward whoever stands near its head, and more toward a hand held out to it.
            float to = 0f, down = 0f;
            if (there)
            {
                var from = h.at.InverseTransformPoint(root.TransformPoint(feet));
                from.z -= 0.75f;
                from.y = 0f;
                var near = Smooth(3.4f, 1.6f, from.magnitude);
                to = Mathf.Clamp(Mathf.Atan2(from.x, Mathf.Max(from.z, 0.25f)) * Mathf.Rad2Deg, -34f, 34f) * near;
                down = 7f * near;
                if (ArtTouch.Offered(ctx, h.head.TransformPoint(V(0f, 0.30f, 0.66f)), 0.75f, out var hand) || pet > 0.05f)
                {
                    down = 15f;
                    if (hand != default) to = Mathf.Clamp(Mathf.Atan2(h.at.InverseTransformPoint(hand).x, 1.1f) * Mathf.Rad2Deg, -34f, 34f);
                }
            }
            // It does not turn its neck away from under a hand that lies on it.
            var ease = 1f - Mathf.Exp(-dt * Mathf.Lerp(1.6f, 0.5f, pet));
            h.yaw = Mathf.Lerp(h.yaw, to, ease);
            h.low = Mathf.Lerp(h.low, down, ease);
            var still = 1f - 0.85f * h.calm;
            var nod = 12f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(clock * 0.21f)), 12f) * Mathf.Sin(clock * 6f);
            h.head.localRotation = Quaternion.Euler(8f + h.low + (7f * Mathf.Sin(clock * 0.33f) + nod) * still + 2.5f * h.calm * Mathf.Sin(clock * 1.1f), h.yaw + 9f * Mathf.Sin(clock * 0.17f) * still, 4f * h.calm * Mathf.Sin(clock * 0.7f));
            var shut = Mathf.Max(0.78f * h.calm, Mathf.Repeat(clock, 5.7f) < 0.14f ? 1f : 0f);
            h.eyes.localScale = new Vector3(1f, Mathf.Lerp(h.eyes.localScale.y, 1f - 0.88f * shut, dt > 0f ? 1f - Mathf.Exp(-dt * 12f) : 1f), 1f);
            // Ears: up and turning when it listens, out to the sides when it is content.
            foreach (var side in new[] { -1f, 1f })
            {
                var turn = 22f * Mathf.Sin(clock * 0.8f + side) * Mathf.Pow(Mathf.Abs(Mathf.Sin(clock * 0.31f + side * 0.7f)), 4f);
                (side < 0f ? h.left : h.right).localRotation = Quaternion.Euler(-12f * h.calm + turn * still, side * 20f * h.calm, -side * (6f + 38f * h.calm));
            }
            h.shiver = Mathf.MoveTowards(h.shiver, h.side.Touched && h.side.Pet < 0.6f ? 1f : 0f, dt * 2f);
            h.at.localScale = Vector3.one * (1f + 0.004f * Mathf.Sin(clock * 1.4f)) + V(0.008f * h.shiver * Mathf.Sin(clock * 31f), 0f, 0f);
            h.tail.localRotation = Quaternion.Euler(0f, 0f, 14f * Mathf.Sin(clock * 0.9f) * Mathf.Pow(Mathf.Abs(Mathf.Sin(clock * 0.23f)), 6f) * Mathf.Sin(clock * 5f));
            h.next -= dt * (h.calm > 0.3f ? 1f : 0.12f);
            if (h.next > 0f || ctx.play == null || !there) return;
            h.next = Chance(3.5f, 7f);
            var blow = Clip("horse-" + chance.Next(3));
            if (blow != null) ctx.play(blow, h.head.TransformPoint(V(0f, 0.25f, 0.72f)), 0.6f, Chance(0.93f, 1.05f), 0.9f);
            if (h.face.Touched && h.face.Hand >= 0) ctx.feel?.Invoke(h.face.Hand, 0.22f, 0.5f);
        }

        /// The rustle of a coat under a hand.
        protected void Rustle(ArtContext ctx)
        {
            touch.Brushed = (s, fast) =>
            {
                var c = Clip("coat-" + chance.Next(4));
                if (c != null) ctx.play?.Invoke(c, s.At, Mathf.Lerp(0.16f, 0.42f, Mathf.Clamp01(fast)), Chance(0.9f, 1.12f), 0.5f);
            };
        }
    }
}
