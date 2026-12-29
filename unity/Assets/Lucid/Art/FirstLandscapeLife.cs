using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Art
{
    /// What happens on the ridge: the color that comes out of the water and goes back into it, his writing that turns around,
    /// Leonardo at twenty-one with the sheet on his knees, a horse, a kite that comes down to a hand held high, dragonflies,
    /// swifts, stones for the pool, and water that parts around an arm.
    public sealed partial class FirstLandscape
    {
        // ---- the color comes ----

        const float Whole = 3600f;
        float colored, waited, turned = 1f, read;
        bool coming, looked, readOn;
        public float Colored => colored;
        public float Turned => turned;
        /// For a picture or a test: all ink, all color, or somewhere between, in meters from the water.
        public void Show(float far) { colored = far; coming = far > 0f; looked = true; waited = 0f; Drawn(far); }

        void Color_(ArtContext ctx, bool there, Vector3 head)
        {
            var dt = ctx.deltaTime;
            if (there)
            {
                var on = Vector3.Dot(gaze, (Foot + Vector3.up * 8f - head).normalized) > 0.990f && settled > 0.7f;
                // One long look changes it once. To change it again the eyes must first have been elsewhere.
                if (!on && waited <= 0f) looked = false;
                waited = looked ? on ? 1f : 0f : Mathf.Max(0f, waited + (on ? dt : -dt * 0.7f));
                var still = coming ? colored >= Whole : colored <= 0f;
                // It comes easily; to send it back takes longer, so that nobody loses the day by watching the water.
                if (!looked && still && waited > (coming ? 7f : 2.6f)) { coming = !coming; looked = true; if (strings != null && coming) { strings.time = 0f; strings.Play(); } }
                // Whoever goes down to the water brings the color by going there.
                if (!coming && colored <= 0f && !looked && (feet - Foot).magnitude < 14f) coming = true;

                // The writing turns to be read, and back again when one has looked away.
                var at = new Vector3(Mathf.Sin(-0.398f) * Mathf.Cos(0.14f), Mathf.Sin(0.14f), Mathf.Cos(-0.398f) * Mathf.Cos(0.14f));
                var there_ = Vector3.Dot(gaze, at) > 0.988f && settled > 0.7f;
                read = Mathf.Clamp(read + (there_ ? dt : -dt), -1.5f, 3f);
                if (read >= 1.0f) readOn = true;
                if (read <= -1.4f) readOn = false;
            }
            if (coming && colored < Whole) colored = Mathf.Min(Whole, colored + dt * (2.5f + colored * 0.42f));
            if (!coming && colored > 0f) colored = Mathf.Max(0f, colored - dt * (4f + colored * 0.55f));
            Drawn(colored);
            turned = Mathf.MoveTowards(turned, readOn ? -1f : 1f, dt * 0.9f);
            Shader.SetGlobalVector("_LeoTurned", new Vector4(Mathf.Sin(turned * 1.5708f), 1f, 0f, 0f));
        }

        // ---- the water answers ----

        readonly Vector4[] rings = new Vector4[8];
        readonly Vector4[] parts = new Vector4[2];
        readonly bool[] wet = new bool[2];
        int nextRing;
        float drip;
        /// For a test: how many rings have been begun, and whether a hand is in the fall.
        public int Ringed { get; private set; }
        public float Parted => Mathf.Max(parts[0].w, parts[1].w);

        void Ring(Vector3 at, float strong)
        {
            var p = root.TransformPoint(at);
            rings[nextRing] = new Vector4(p.x, p.z, clock, strong);
            nextRing = (nextRing + 1) % rings.Length;
            Ringed++;
            Shader.SetGlobalVectorArray("_LeoRing", rings);
        }

        void Splash(Vector3 at, float loud, float pitch)
        {
            var c = Clip("dip-" + chance.Next(3));
            if (c != null) say?.Invoke(c, root.TransformPoint(at), loud, pitch * Chance(0.93f, 1.07f), 1.6f);
        }

        public static bool OverPool(Vector3 at) => at.z > 40f && at.z < 63.6f && at.x > -4f && at.x < 20f && Under(at.x, at.z) < Pool - 0.05f;
        public static float PoolHeight => Pool;

        void Wade(ArtContext ctx, bool there)
        {
            if (!there) return;
            drip -= ctx.deltaTime;
            for (var i = 0; i < 2; i++)
            {
                var h = i == 0 ? ctx.left : ctx.right;
                var p = root.InverseTransformPoint(h.position);
                // Into the pool: a ring where it goes in, and more while it is drawn through.
                var in_ = h.tracked && p.y < Pool + 0.03f && p.y > Pool - 0.7f && OverPool(p);
                if (in_ && (!wet[i] || drip <= 0f && h.velocity.magnitude > 0.35f))
                {
                    Ring(p, wet[i] ? 0.45f : 0.9f);
                    if (!wet[i]) { Splash(p, 0.45f, 1.2f); ctx.feel?.Invoke(i, 0.3f, 0.06f); }
                    drip = 0.28f;
                }
                wet[i] = in_;
                // Into the falling water: it parts, and one feels it drum.
                var fall = h.tracked && Mathf.Abs(p.x - Foot.x) < 2.9f && p.y > Pool && p.y < Lip && p.z > 60.6f && p.z < 64.2f;
                var w = root.TransformPoint(p);
                parts[i] = new Vector4(w.x, w.y, 0.13f, Mathf.MoveTowards(parts[i].w, fall ? 1f : 0f, ctx.deltaTime * 5f));
                if (fall) ctx.feel?.Invoke(i, 0.25f + 0.25f * Mathf.PerlinNoise(clock * 9f, i), 0.05f);
            }
            // Whoever walks through it is a wider stone in the stream.
            if (feet.z > 60.8f && feet.z < 64.2f && Mathf.Abs(feet.x - Foot.x) < 3.4f) parts[1] = new Vector4(ctx.head.position.x, ctx.head.position.y + 0.25f, 0.42f, 1f);
            Shader.SetGlobalVectorArray("_LeoPart", parts);
        }

        // ---- stones ----

        static readonly Vector3 Heap = new Vector3(-2.0f, 0f, 49.6f);
        readonly List<(ArtLoose.Thing thing, Vector3 home)> pebbles = new List<(ArtLoose.Thing, Vector3)>();
        readonly HashSet<ArtLoose.Thing> sunk = new HashSet<ArtLoose.Thing>();
        readonly Dictionary<ArtLoose.Thing, float> since = new Dictionary<ArtLoose.Thing, float>();

        void MakePebble(int i)
        {
            // Half of them lie by the pool, and the rest on the brink.
            var by = i < 6 ? Heap : V(1.35f, 0f, 0.55f);
            float a = i * 2.4f, r = 0.10f + 0.045f * (i % 6), size = 0.030f + 0.016f * Hash(i, 1, 51);
            float x = by.x + r * Mathf.Cos(a), z = by.z + r * Mathf.Sin(a);
            var home = V(x, Ground(x, z) + size, z);
            var go = Made("Stone", home, m => { m.Tone = new Vector4(0.24f * (Hash(i, 2, 51) - 0.4f), 0f, 0f, 0f); m.Ball("fl-rock", Vector3.zero, V(size * 1.25f, size * 0.8f, size), i + 3, 0.22f, false, 9, 13); });
            pebbles.Add((loose.Add("stone", go, 0.25f, V(size * 2.1f, size * 1.4f, size * 1.7f), Vector3.zero), home));
        }
        public ArtLoose.Thing Pebble(int i) => pebbles[i].thing;

        void Pebbles(float dt)
        {
            foreach (var (thing, home) in pebbles)
            {
                var p = root.InverseTransformPoint(thing.Position);
                if (!thing.Held && !sunk.Contains(thing) && p.y < Pool + 0.02f && OverPool(p))
                {
                    var hard = thing.body.linearVelocity.magnitude;
                    sunk.Add(thing);
                    since[thing] = 0f;
                    Ring(p, Mathf.Clamp(hard * 0.16f, 0.5f, 1.3f));
                    Splash(p, Mathf.Clamp(0.3f + hard * 0.08f, 0.3f, 1f), 0.85f);
                    thing.body.linearDamping = 6f;
                }
                if (thing.Held) { since.Remove(thing); if (sunk.Remove(thing)) thing.body.linearDamping = 0.05f; continue; }
                if ((p - home).magnitude < 0.5f) continue;
                since.TryGetValue(thing, out var t);
                since[thing] = t += dt;
                if (t < 14f) continue;
                since.Remove(thing);
                sunk.Remove(thing);
                thing.body.linearDamping = 0.05f;
                loose.Back(thing, root.TransformPoint(home));
            }
        }

        // ---- Leonardo, twenty-one ----

        public static readonly Vector3 Seat = new Vector3(-1.75f, 0f, 0.30f);
        static readonly Vector3 Skull = new Vector3(0f, 0.045f, 0.012f);
        Transform youth, youthHead, youthArm, youthFore;
        ArtTouch.Soft youthShoulder;
        float youthMet, youthSeen, youthYaw;
        Vector3 headAt;
        public Transform YouthHead => youthHead;
        public Vector3 YouthShoulder => youth.TransformPoint(V(0.20f, 1.00f, -0.02f));
        public float YouthMet => youthMet;
        // The board on his knees, in his own frame: its middle, and how it leans toward him.
        static readonly Vector3 Lap = new Vector3(0f, 0.665f, 0.41f);
        static readonly Quaternion Lean_ = Quaternion.Euler(-24f, 0f, 0f);

        void MakeYouth()
        {
            var y = Ground(Seat.x, Seat.z);
            youth = Pivot(living, "Leonardo", V(Seat.x, y, Seat.z));
            youth.localRotation = Quaternion.Euler(0f, 9f, 0f);
            Later("Body", Vector3.zero, m =>
            {
                // The stone he sits on.
                m.Ball("fl-rock", V(0f, 0.16f, -0.10f), V(0.36f, 0.30f, 0.31f), 5, 0.22f, false, 14, 20);
                // A pleated doublet, belted, that spreads over the stone.
                Robe(m, "fl-doublet", new[] { V(0f, 0.40f, 0.03f), V(0f, 0.50f, 0.00f), V(0f, 0.60f, -0.02f), V(0f, 0.80f, -0.02f), V(0f, 0.97f, -0.03f), V(0f, 1.07f, -0.02f), V(0f, 1.115f, -0.01f) },
                    new[] { W(0.235f, 0.245f), W(0.200f, 0.185f), W(0.152f, 0.122f), W(0.182f, 0.132f), W(0.200f, 0.128f), W(0.140f, 0.094f), W(0.070f, 0.066f) }, 0.07f, 16, 2.1f);
                Robe(m, "fl-door", new[] { V(0f, 0.585f, -0.02f), V(0f, 0.620f, -0.02f) }, new[] { W(0.160f, 0.130f), W(0.160f, 0.130f) }, 0f, 8, 0f);
                m.Loft("fl-linen", new[] { V(0f, 1.095f, -0.008f), V(0f, 1.135f, 0f) }, new[] { W(0.074f, 0.068f), W(0.062f, 0.058f) }, Vector3.up, 16, 2);
                m.Limb("fl-skin", V(0f, 1.08f, -0.012f), V(0f, 1.140f, -0.004f), 0.049f, 0.044f, Vector3.zero, 24);
                foreach (var s in new[] { -1f, 1f })
                {
                    Vector3 hip = V(s * 0.095f, 0.45f, 0.04f), knee = V(s * 0.135f, 0.535f, 0.46f), heel = V(s * 0.150f, 0.09f, 0.55f);
                    m.Limb("fl-hose", hip, knee, 0.088f, 0.062f, Vector3.zero, 14);
                    m.Ball("fl-hose", knee, Vector3.one * 0.063f, 0, 0f, false, 9, 14);
                    m.Limb("fl-hose", knee, heel, 0.060f, 0.038f, V(0f, 0f, -0.022f), 14);
                    m.Loft("fl-door", new[] { heel + V(0f, -0.035f, -0.055f), heel + V(0f, -0.030f, 0.02f), heel + V(s * 0.008f, -0.048f, 0.13f), heel + V(s * 0.012f, -0.060f, 0.20f) }, new[] { W(0.030f, 0.036f), W(0.043f, 0.050f), W(0.044f, 0.030f), W(0.018f, 0.014f) }, Vector3.forward, 12, 3);
                    m.Turned("fl-door", heel + V(0f, -0.01f, 0f), new[] { W(0.047f, 0f), W(0.049f, 0.045f), W(0.043f, 0.05f) }, 14);
                }
                // His right hand steadies the board.
                Arm(m, "fl-doublet", "fl-skin", V(0.180f, 1.005f, -0.02f), V(0.265f, 0.765f, 0.10f), V(0.215f, 0.700f, 0.315f), V(0.3f, 1f, 0f), 0.35f, 1);
                Vector3 On(float a, float b, float up = 0f) => Lap + Lean_ * V(a, up, b);
                // The board, the paper as wide as it is, and an inkhorn beside him.
                m.Quad("fl-wood", On(-0.20f, -0.145f), On(-0.20f, 0.145f), On(0.20f, 0.145f), On(0.20f, -0.145f), Lap + Vector3.up);
                m.Quad("fl-wood", On(-0.20f, -0.145f, -0.012f), On(-0.20f, 0.145f, -0.012f), On(0.20f, 0.145f, -0.012f), On(0.20f, -0.145f, -0.012f), Lap + Vector3.down);
                foreach (var s in new[] { -1f, 1f })
                {
                    m.Bar("fl-wood", On(s * 0.20f, -0.145f, -0.006f), On(s * 0.20f, 0.145f, -0.006f), 0.013f);
                    m.Bar("fl-wood", On(-0.20f, s * 0.145f, -0.006f), On(0.20f, s * 0.145f, -0.006f), 0.013f);
                }
                m.Picture("picture-first-landscape", On(-0.1425f, -0.097f, 0.004f), On(-0.1425f, 0.097f, 0.004f), On(0.1425f, 0.097f, 0.004f), On(0.1425f, -0.097f, 0.004f), Lap + Vector3.up);
                m.Turned("fl-door", V(-0.42f, 0.0f, 0.22f), new[] { W(0.030f, 0f), W(0.034f, 0.03f), W(0.030f, 0.06f), W(0.018f, 0.070f), W(0.020f, 0.080f), W(0.014f, 0.080f), W(0.013f, 0.068f) }, 16);
            }, youth);
            // The arm he draws with: the left.
            youthArm = Pivot(youth, "Arm", V(-0.180f, 1.005f, -0.02f));
            Later("Sleeve", Vector3.zero, m =>
            {
                m.Ball("fl-doublet", Vector3.zero, Vector3.one * 0.066f, 0, 0f, false, 8, 12);
                m.Limb("fl-doublet", Vector3.zero, V(0f, -0.265f, 0f), 0.062f, 0.053f, Vector3.zero, 14);
                m.Ball("fl-doublet", V(0f, -0.265f, 0f), Vector3.one * 0.053f, 0, 0f, false, 8, 12);
            }, youthArm);
            youthFore = Pivot(youth, "Forearm", Vector3.zero);
            Later("Hand", Vector3.zero, m =>
            {
                m.Limb("fl-doublet", Vector3.zero, V(0f, 0f, 0.205f), 0.052f, 0.040f, V(0f, -0.010f, 0f), 14);
                m.Limb("fl-skin", V(0f, 0f, 0.17f), V(0f, 0f, 0.235f), 0.026f, 0.022f, Vector3.zero, 9);
                Hand(m, "fl-skin", V(0f, 0f, 0.235f), Vector3.forward, V(-0.5f, 1f, 0f), 0.85f, -1);
                // A goose quill: the bare shaft, and the feather's vane.
                Vector3 nib = V(0.030f, -0.062f, 0.352f), end = V(-0.030f, 0.150f, 0.235f);
                m.Limb("fl-linen", nib, end, 0.0014f, 0.0024f, V(0f, 0.006f, 0f), 6);
                m.Grid("fl-linen", 2, 10, (u, v) => Vector3.Lerp(nib, end, Mathf.Lerp(0.42f, 1.06f, v)) + V(0.6f, 0.3f, 0.6f).normalized * ((u - 0.35f) * 0.034f * Mathf.Sin(Mathf.Lerp(0.25f, 2.9f, v))), (u, v) => new Vector2(v, u), p => V(-0.6f, 0.2f, 0.7f));
            }, youthFore);
            youthHead = Pivot(youth, "Head", V(0f, 1.240f, 0.012f));
            Later("Face", Vector3.zero, m =>
            {
                Locks(m, "fl-hair", Skull, 0.125f, 330, 0.0044f, 0.0074f, 0.036f, 5, true);
                // A soft red cap, as young men of Florence wore them.
                m.Grid("fl-hose", 72, 24, (u, v) =>
                {
                    float a = u * 6.28318f, b = Mathf.Lerp(-0.42f, 1.5708f, v), r = 1f + 0.018f * Mathf.Sin(a * 5f + 1f) * Mathf.Cos(b) + 0.03f * Mathf.Sin(a + 0.6f);
                    return Skull + V(0f, 0.083f, -0.021f) + Quaternion.Euler(-9f, 0f, 4f) * V(Mathf.Sin(a) * 0.1000f * r * Mathf.Cos(b), 0.050f * Mathf.Sin(b), Mathf.Cos(a) * 0.1120f * r * Mathf.Cos(b));
                }, (u, v) => new Vector2(u * 0.6f, v * 0.15f), p => p - (Skull + V(0f, 0.075f, -0.021f)));
                m.Tone = Vector4.zero;
            }, youthHead);
            LeonardoFaces.Put(youthHead, V(0f, 0.043f, 0.012f), LeonardoFaces.Musician, 0.7f);
            Solid_(youth, 0.1f, 1.45f, 0.24f);
            youthShoulder = touch.Add("leonardo", youth, V(-0.17f, 1.02f, -0.02f), V(0.17f, 1.02f, -0.02f), 0.09f);
        }

        /// He looks up at the land and down at the sheet, and his pen goes from the upper left to the lower right and back.
        void Draw(bool there, float dt)
        {
            var me = youth.InverseTransformPoint(root.TransformPoint(feet + Vector3.up * 1.6f));
            var near = there && new Vector2(me.x, me.z).magnitude < 1.5f;
            if (youthShoulder.Touched) youthSeen = 5f;
            else if (near && youthMet < 0.02f && youthSeen <= -14f) youthSeen = 4f;
            youthSeen -= dt;
            youthMet = Mathf.MoveTowards(youthMet, youthSeen > 0f ? 1f : 0f, dt * 1.2f);
            float k = Smooth(0f, 1f, youthMet), t = Mathf.Repeat(clock, 9f), up = Smooth(5.6f, 6.3f, t) * Smooth(8.8f, 8.1f, t);
            var turn = Mathf.Clamp(Mathf.Atan2(me.x, me.z) * Mathf.Rad2Deg, -74f, 74f);
            youthYaw = Mathf.Lerp(youthYaw, Mathf.Lerp(up * 12f * Mathf.Sin(clock * 0.13f), turn, k), dt > 0f ? 1f - Mathf.Exp(-dt * 3.5f) : 1f);
            var nod = 8f * Smooth(3.4f, 3.0f, youthSeen) * Smooth(2.2f, 2.8f, youthSeen);
            youthHead.localRotation = Quaternion.Euler(Mathf.Lerp(Mathf.Lerp(34f, 5f, up), -14f + nod, k), youthYaw, 2f * Mathf.Sin(clock * 0.3f));
            youth.localScale = V(1f, 1f + 0.003f * Mathf.Sin(clock * 1.5f), 1f);
            // Where the nib is: strokes side by side over one part of the sheet, then another.
            float busy = (1f - up) * (1f - k), stroke = Mathf.Sin(clock * 11f) * busy;
            var part = Mathf.Floor(clock / 9f);
            Vector2 patch = W(Mathf.Lerp(-0.085f, 0.095f, Hash((int)part, 1, 54)), Mathf.Lerp(-0.05f, 0.05f, Hash((int)part, 2, 54)));
            var nib = Lap + Lean_ * V(patch.x + 0.030f * (Mathf.Min(t, 6f) / 6f - 0.5f) + 0.010f * stroke, 0.006f + 0.028f * Mathf.Max(up, k), patch.y - 0.010f * stroke);
            Vector3 shoulder = youthArm.localPosition;
            // The hand comes from the left and from below; the elbow finds its own place between the two.
            var ahead = V(0.42f, -0.10f, 0.90f).normalized;
            var turnTo = Quaternion.LookRotation(ahead, Vector3.up);
            var elbow = nib - turnTo * V(0.030f, -0.062f, 0.352f);
            var reach = elbow - shoulder;
            youthArm.localRotation = Quaternion.FromToRotation(Vector3.down, reach.normalized);
            youthArm.localScale = V(1f, reach.magnitude / 0.265f, 1f);
            youthFore.localPosition = elbow;
            youthFore.localRotation = turnTo;
        }

        // ---- the horse ----

        public static readonly Vector3 HorseAt = new Vector3(5.6f, 0f, -3.6f);
        Mount horse;
        public Mount_ Horse => new Mount_ { calm = horse.calm, neck = horse.neck, face = horse.face, side = horse.side };
        public struct Mount_ { public float calm; public ArtTouch.Soft neck, face, side; }

        // ---- the kite ----

        Transform kite, kiteTail, kiteHead;
        readonly Transform[] kiteWing = new Transform[2], kiteTip = new Transform[2], kiteLeg = new Transform[1];
        ArtTouch.Soft kiteBack;
        Vector3 kiteWhere, kiteSpeed;
        float kiteOut, kiteOn, kitePerch, kiteBank, kiteYaw;
        int kiteHand = -1;
        bool kiteAsked;
        public Vector3 KiteAt => kite.position;
        public Transform KiteHead => kiteHead;
        public bool KitePerched => kiteHand >= 0 && kiteOn > 0.95f;
        public float KitePet => kiteBack.Pet;

        /// A red kite: long wings bent at the wrist, with a pale window near the tip, and a forked tail that steers.
        void MakeKite()
        {
            kite = Pivot(living, "Kite", V(0f, 24f, 34f));
            kiteWhere = kite.localPosition;
            void Feather(ArtMesh m, string look, Vector3 foot, Vector3 way, Vector3 face, float length, float wide, float dark, float tip)
            {
                var side = Vector3.Cross(way, face).normalized;
                m.Grid(look, 4, 8, (u, v) => foot + way * (v * length) + side * ((u - 0.5f) * wide * Mathf.Sin(Mathf.Lerp(0.55f, 2.85f, Mathf.Pow(v, 1.3f)))) + face * (0.010f * Mathf.Sin(v * 2.6f) - 0.05f * wide * Mathf.Abs(u - 0.5f)), (u, v) => new Vector2(v * length, u * wide), p => face,
                    (u, v) => new Vector4(dark - 0.22f * Mathf.Exp(-Mathf.Pow((u - 0.5f) / 0.06f, 2f)) + 0.08f * Mathf.Sin(v * 40f + u * 6f), 0f, 0f, Mathf.Clamp01(tip * Smooth(0.45f, 0.75f, v))));
            }
            Later("Body", Vector3.zero, m =>
            {
                Vector3[] line = { V(0f, 0.004f, -0.17f), V(0f, 0f, -0.08f), V(0f, -0.004f, 0.03f), V(0f, 0.004f, 0.12f), V(0f, 0.016f, 0.17f) };
                Vector2[] round = { W(0.022f, 0.016f), W(0.050f, 0.044f), W(0.062f, 0.056f), W(0.046f, 0.044f), W(0.030f, 0.030f) };
                m.Loft("fl-kite", line, round, Vector3.forward, 18, 5);
                for (var k = 0; k < ArtLevel.Of(520); k++)
                {
                    float f = Hash(k, 1, 55), a = Hash(k, 2, 55) * 6.2832f, z = Mathf.Lerp(0.17f, -0.15f, f), r = 0.018f + 0.045f * Mathf.Sin(Mathf.Clamp01(0.12f + f * 0.9f) * 3.0f);
                    Vector3 out_ = V(Mathf.Sin(a), Mathf.Cos(a), 0f);
                    Feather(m, "fl-kite", V(0f, 0.004f, z) + out_ * r, (V(0f, 0f, -1f) + out_ * 0.10f).normalized, out_, 0.052f, 0.022f, 0.25f * (Hash(k, 3, 55) - 0.45f), 0.35f * Hash(k, 4, 55));
                }
            }, kite);
            for (var i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f;
                kiteWing[i] = Pivot(kite, "Wing", V(s * 0.040f, 0.022f, 0.065f));
                kiteTip[i] = Pivot(kiteWing[i], "Hand", V(s * 0.36f, 0f, 0.055f));
                Later("Feathers", Vector3.zero, m =>
                {
                    m.Limb("fl-kite", Vector3.zero, V(s * 0.36f, 0f, 0.055f), 0.024f, 0.017f, V(0f, 0.006f, 0.03f), 9);
                    for (var k = 0; k < 13; k++) { var t = k / 12f; Feather(m, "fl-kite", V(s * 0.36f * t, -0.004f, 0.055f * t), V(s * 0.10f * t, 0f, -1f).normalized, Vector3.up, 0.215f, 0.052f, -0.12f, 0.55f); }
                    for (var row = 0; row < 3; row++) for (var k = 0; k < 16; k++) { var t = k / 15f; Feather(m, "fl-kite", V(s * 0.36f * t, 0.010f + 0.004f * row, 0.055f * t + 0.012f), V(s * 0.08f, 0f, -1f).normalized, (Vector3.up + V(0f, 0f, 0.15f)).normalized, 0.125f - 0.034f * row, 0.034f, 0.10f + 0.05f * row, 0.15f); }
                }, kiteWing[i]);
                Later("Feathers", Vector3.zero, m =>
                {
                    m.Limb("fl-kite", Vector3.zero, V(s * 0.20f, 0f, -0.020f), 0.017f, 0.009f, V(0f, 0.004f, 0.01f), 8);
                    for (var k = 0; k < 11; k++)
                    {
                        float t = k / 10f, a = Mathf.Lerp(6f, 74f, t) * Mathf.Deg2Rad;
                        // The pale window lies at the roots of the outer ones.
                        Vector3 foot = V(s * 0.20f * Mathf.Pow(t, 0.7f), -0.003f * k * 0.2f, -0.020f * t), way_ = V(s * Mathf.Sin(a), 0f, -Mathf.Cos(a));
                        var length = Mathf.Lerp(0.21f, 0.40f, Mathf.Sin(t * 2.2f) / 0.95f);
                        Feather(m, k > 3 ? "fl-pale" : "fl-kite", foot, way_, Vector3.up, length, 0.050f, 0f, 1f);
                    }
                    for (var row = 0; row < 2; row++) for (var k = 0; k < 9; k++) { var t = k / 8f; var a = Mathf.Lerp(4f, 66f, t) * Mathf.Deg2Rad; Feather(m, "fl-kite", V(s * 0.19f * t, 0.008f + 0.004f * row, -0.018f * t + 0.006f), V(s * Mathf.Sin(a), 0f, -Mathf.Cos(a)), Vector3.up, 0.115f - 0.035f * row, 0.032f, -0.05f, 0.4f); }
                }, kiteTip[i]);
            }
            kiteTail = Pivot(kite, "Tail", V(0f, 0.004f, -0.155f));
            Later("Tail feathers", Vector3.zero, m =>
            {
                for (var k = 0; k < 12; k++)
                {
                    // Longest at the sides: the fork.
                    float t = k / 11f * 2f - 1f, a = t * 21f * Mathf.Deg2Rad;
                    Feather(m, "fl-kite", V(0.022f * t, 0.002f * Mathf.Abs(t), 0f), V(Mathf.Sin(a), 0f, -Mathf.Cos(a)), Vector3.up, 0.225f + 0.115f * t * t, 0.038f, 0.14f, 0.25f);
                }
            }, kiteTail);
            kiteHead = Pivot(kite, "Head", V(0f, 0.026f, 0.185f));
            Later("Face", Vector3.zero, m =>
            {
                m.Ball("fl-pale", V(0f, 0.006f, 0.012f), V(0.025f, 0.025f, 0.032f), 0, 0f, false, 12, 18);
                for (var k = 0; k < 150; k++)
                {
                    float a = Hash(k, 1, 57) * 6.2832f, f = Hash(k, 2, 57);
                    Vector3 out_ = V(Mathf.Sin(a), Mathf.Cos(a), 0.7f - 1.5f * f).normalized;
                    // None over the eyes.
                    var foot = V(0f, 0.006f, 0.010f) + Vector3.Scale(out_, V(0.025f, 0.025f, 0.030f));
                    if (V(Mathf.Abs(foot.x) - 0.0205f, foot.y - 0.012f, (foot.z - 0.030f) * 0.6f).magnitude < 0.0095f) continue;
                    Feather(m, "fl-pale", foot, (V(0f, 0f, -1f) + out_ * 0.2f).normalized, out_, 0.024f, 0.007f, 0.2f * (Hash(k, 3, 57) - 0.6f), 0.7f * Hash(k, 4, 57));
                }
                // The hooked bill, yellow at its root.
                m.Limb("fl-straw", V(0f, 0.004f, 0.038f), V(0f, 0.003f, 0.052f), 0.0095f, 0.0072f, Vector3.zero, 9);
                m.Limb("fl-ink", V(0f, 0.004f, 0.050f), V(0f, -0.009f, 0.066f), 0.0072f, 0.0010f, V(0f, 0.004f, 0.004f), 9);
                foreach (var s in new[] { -1f, 1f })
                {
                    m.Eye(new ArtHide.EyeAt { center = V(s * 0.0185f, 0.012f, 0.0255f), look = V(s, 0.06f, 0.50f).normalized, size = 0.0075f }, "fl-ink", "fl-straw", "fl-pale", "fl-kite", Vector2.one * 0.50f, ArtMesh.Lids.Bird);
                    m.Limb("fl-kite", V(s * 0.012f, 0.0195f, 0.036f), V(s * 0.0245f, 0.0185f, 0.014f), 0.0028f, 0.0022f, Vector3.zero, 6);
                }
            }, kiteHead);
            kiteLeg[0] = Pivot(kite, "Legs", V(0f, -0.035f, -0.03f));
            Later("Feet", Vector3.zero, m =>
            {
                foreach (var s in new[] { -1f, 1f })
                {
                    m.Limb("fl-kite", V(s * 0.022f, 0.012f, 0f), V(s * 0.026f, -0.032f, 0.004f), 0.018f, 0.007f, Vector3.zero, 9);
                    m.Limb("fl-straw", V(s * 0.026f, -0.030f, 0.004f), V(s * 0.026f, -0.066f, 0.004f), 0.0052f, 0.0046f, Vector3.zero, 7);
                    foreach (var a in new[] { -0.45f, 0f, 0.45f, 3.14f }) m.Limb("fl-straw", V(s * 0.026f, -0.066f, 0.004f), V(s * 0.026f + 0.024f * Mathf.Sin(a), -0.075f, 0.004f + 0.024f * Mathf.Cos(a)), 0.0042f, 0.0016f, V(0f, 0.004f, 0f), 6);
                }
            }, kiteLeg[0]);
            kiteBack = touch.Add("kite", kite, V(0f, 0.03f, -0.06f), V(0f, 0.04f, 0.17f), 0.065f);
        }

        void Fly(ArtContext ctx, bool there, Vector3 head)
        {
            var dt = ctx.deltaTime;
            // A hand held well above the eyes, still and open, calls it.
            var call = -1;
            if (there)
                for (var i = 0; i < 2; i++)
                {
                    var h = i == 0 ? ctx.left : ctx.right;
                    if (h.tracked && h.position.y > ctx.head.position.y + (kiteHand == i ? -0.45f : 0.10f) && h.velocity.magnitude < (kiteHand == i ? 2.2f : 0.5f)) call = i;
                }
            kiteOut = call >= 0 && (kiteHand == call || kiteHand < 0) ? kiteOut + dt : 0f;
            // Whoever chose this place has a hand up already, and did not mean the kite: it comes once both have been down.
            if (there && ctx.left.position.y < ctx.head.position.y - 0.05f && ctx.right.position.y < ctx.head.position.y - 0.05f) kiteAsked = true;
            if (!kiteAsked) kiteOut = 0f;
            if (kiteHand < 0 && kiteOut > 1.0f) { kiteHand = call; kitePerch = 0f; }
            if (kiteHand >= 0 && kiteOut <= 0f)
            {
                // It leaves with a push, upward and ahead.
                if (kiteOn > 0.5f) { kiteSpeed = root.InverseTransformDirection(kite.forward) * 4f + Vector3.up * 3f; Whir(0.6f); }
                kiteHand = -1;
            }
            if (kiteHand >= 0)
            {
                var h = kiteHand == 0 ? ctx.left : ctx.right;
                var to = root.InverseTransformPoint(h.position) + V(0f, 0.125f, 0f);
                var off = to - kiteWhere;
                var far = off.magnitude;
                kitePerch += dt;
                if (kiteOn < 1f)
                {
                    // Down in a long curve, fast at first, and slowing with spread wings before it takes hold.
                    var want = off.normalized * Mathf.Clamp(far * 1.1f, 0.7f, 11f) + Vector3.Cross(Vector3.up, off).normalized * Mathf.Min(far * 0.35f, 4f) + Vector3.up * Smooth(0.6f, 3f, far) * 0.6f;
                    kiteSpeed = Vector3.Lerp(kiteSpeed, want, 1f - Mathf.Exp(-dt * 2.6f));
                    kiteWhere += kiteSpeed * dt;
                    if ((to - kiteWhere).magnitude < 0.12f) { kiteOn = 1f; ctx.feel?.Invoke(kiteHand, 0.7f, 0.12f); Whir(0.5f); }
                }
                else kiteWhere = Vector3.Lerp(kiteWhere, to, 1f - Mathf.Exp(-dt * 24f));
            }
            else
            {
                kiteOn = Mathf.MoveTowards(kiteOn, 0f, dt * 2f);
                // Wide circles over the valley, that drift and rise and sink.
                float a = clock * 0.24f, r = 15f + 5f * Mathf.Sin(clock * 0.07f);
                var want = V(1f + r * Mathf.Cos(a), 14f + 4f * Mathf.Sin(clock * 0.11f), 27f + r * Mathf.Sin(a));
                kiteSpeed = Vector3.Lerp(kiteSpeed, Vector3.ClampMagnitude((want - kiteWhere) * 0.9f, 9f) + V(-r * 0.24f * Mathf.Sin(a), 0f, r * 0.24f * Mathf.Cos(a)), 1f - Mathf.Exp(-dt * 1.4f));
                kiteWhere += kiteSpeed * dt;
                kiteWhere.y = Mathf.Max(kiteWhere.y, Ground(kiteWhere.x, kiteWhere.z) + 2.5f);
            }
            var on = Smooth(0f, 1f, kiteOn);
            var flat = V(kiteSpeed.x, 0f, kiteSpeed.z);
            var yaw = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
            if (kiteOn >= 1f) { var f = head - kiteWhere; yaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg + 38f; }
            var swing = Mathf.DeltaAngle(kiteYaw, yaw);
            kiteYaw += swing * (dt > 0f ? 1f - Mathf.Exp(-dt * (kiteOn >= 1f ? 3f : 4f)) : 1f);
            kiteBank = Mathf.Lerp(kiteBank, Mathf.Clamp(-swing * 1.6f - 14f * (kiteHand < 0 ? 1f : 0f), -48f, 48f) * (1f - on), 1f - Mathf.Exp(-dt * 2f));
            var brake = kiteHand >= 0 && kiteOn < 1f ? Smooth(3f, 0.4f, (kiteWhere - root.InverseTransformPoint((kiteHand == 0 ? ctx.left : ctx.right).position)).magnitude) : 0f;
            var climb = Mathf.Clamp(-kiteSpeed.y * 5f, -30f, 40f) * (1f - on);
            kite.localPosition = kiteWhere;
            kite.localRotation = Quaternion.Euler(Mathf.Lerp(climb - 38f * brake, -48f, on), kiteYaw, kiteBank);
            // A few slow beats now and then, quick ones as it lands; folded when it sits.
            var beat = Mathf.Max(brake, Smooth(0.55f, 0.9f, Mathf.Sin(clock * 0.37f)) * (kiteHand < 0 ? 0.6f : 0.2f));
            var flap = Mathf.Sin(clock * Mathf.Lerp(7f, 17f, brake)) * beat;
            for (var i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f, up = 7f + 30f * flap;
                kiteWing[i].localRotation = Quaternion.Slerp(Quaternion.Euler(0f, s * 5f, s * up), Quaternion.Euler(0f, s * 80f, s * -14f), on);
                kiteTip[i].localRotation = Quaternion.Slerp(Quaternion.Euler(0f, s * 12f, s * (-4f + 14f * flap)), Quaternion.Euler(0f, s * 12f, 0f), on);
                // Folded, they lie along the back, the far half under the near one.
                kiteWing[i].localScale = Vector3.one * Mathf.Lerp(1f, 0.62f, on);
            }
            // It steers with its tail: this is what he watched for.
            kiteTail.localRotation = Quaternion.Euler(-4f + 26f * brake, -kiteBank * 0.25f, -kiteBank * 0.7f + 12f * Mathf.Sin(clock * 1.3f) * (1f - on));
            kiteTail.localScale = V(Mathf.Lerp(1f + 0.5f * brake, 0.45f, on), 1f, 1f);
            var look = on > 0.5f ? Mathf.Clamp(-38f + 26f * Mathf.Sin(clock * 0.9f) * (1f - kiteBack.Pet), -80f, 80f) : 16f * Mathf.Sin(clock * 0.8f);
            kiteHead.localRotation = Quaternion.Euler(Mathf.Lerp(14f - climb, 46f + 8f * kiteBack.Pet, on), look * (1f - 0.5f * on), 0f);
            kiteLeg[0].localRotation = Quaternion.Euler(Mathf.Lerp(Mathf.Lerp(-80f, 0f, brake), 48f, on), 0f, 0f);
            flapped -= dt;
            if (brake > 0.4f && flapped <= 0f) { flapped = 0.2f; Whir(0.35f); }
        }

        float flapped;

        /// Cloth shaken quickly is what a wing sounds like.
        void Whir(float loud)
        {
            var c = Clip("coat-" + chance.Next(4));
            if (c != null) say?.Invoke(c, kite.position, loud, Chance(1.0f, 1.25f), 1.2f);
        }

        // ---- dragonflies, and swifts at the cliff ----

        sealed class Fly_ { public Transform at; public Transform[] wings; public Vector3 where, to; public float wait, seed; public int hand = -1; }
        readonly List<Fly_> flies = new List<Fly_>();
        public Vector3 DragonflyAt(int i) => flies[i].at.position;
        public bool DragonflyRests(int i) => flies[i].hand >= 0;

        void MakeDragonfly(int i)
        {
            var f = new Fly_ { seed = i * 3.1f, at = Pivot(living, "Dragonfly", Vector3.zero), wings = new Transform[4] };
            f.where = f.to = V(1f + 3f * i, Pool + 0.5f, 47f);
            Made("Body", Vector3.zero, m =>
            {
                m.Ball("fl-doublet", V(0f, 0f, 0.008f), V(0.0055f, 0.006f, 0.010f), 0, 0f, false, 7, 10);
                m.Ball("fl-iris", V(-0.0035f, 0.001f, 0.021f), Vector3.one * 0.0042f, 0, 0f, false, 6, 8);
                m.Ball("fl-iris", V(0.0035f, 0.001f, 0.021f), Vector3.one * 0.0042f, 0, 0f, false, 6, 8);
                for (var k = 0; k < 8; k++) { m.Tone = new Vector4(k % 2 == 0 ? 0.2f : -0.1f, 0f, 0f, 0f); m.Limb("fl-doublet", V(0f, 0f, -0.0055f * k), V(0f, 0.0004f * k, -0.0055f * (k + 1)), 0.0024f, 0.0021f, Vector3.zero, 6); }
                m.Tone = Vector4.zero;
            }, f.at);
            for (var w = 0; w < 4; w++)
            {
                var s = w % 2 == 0 ? -1f : 1f;
                f.wings[w] = Pivot(f.at, "Wing", V(s * 0.003f, 0.005f, w < 2 ? 0.010f : 0.003f));
                Made("Wing", Vector3.zero, m => m.Grid("fl-linen", 3, 8, (u, v) => V(s * 0.044f * v, 0f, (u - 0.5f) * 0.0115f * Mathf.Sin(Mathf.Lerp(0.5f, 2.9f, v)) - 0.004f * v), (u, v) => new Vector2(u * 0.01f, v * 0.04f), p => Vector3.up, (u, v) => new Vector4(Mathf.Sin(v * 60f) * 0.1f, 0f, 0f, 0f)), f.wings[w]);
            }
            flies.Add(f);
        }

        void Hover(Fly_ f, ArtContext ctx, bool there)
        {
            var dt = ctx.deltaTime;
            f.wait -= dt;
            // It takes an open hand held still over the bank for a reed.
            f.hand = -1;
            if (there && ArtTouch.Offered(ctx, f.at.position, 6f, out var hand) && (flies.Find(o => o.hand >= 0) ?? f) == f && feet.y < Pool + 3f)
            {
                f.hand = (hand - ctx.left.position).sqrMagnitude < (hand - ctx.right.position).sqrMagnitude ? 0 : 1;
                if ((f.hand == 0 ? ctx.left : ctx.right).velocity.magnitude > 0.7f) f.hand = -1;
                else { f.to = root.InverseTransformPoint(hand) + V(0f, 0.045f, 0f); f.wait = 1f; }
            }
            if (f.hand < 0 && f.wait <= 0f)
            {
                f.wait = Chance(0.8f, 3.2f);
                float a = Chance(0f, 6.28f), r = Chance(3f, 9f);
                f.to = V(6f + r * 1.1f * Mathf.Cos(a), Pool + Chance(0.25f, 1.3f), 49f + r * 0.7f * Mathf.Sin(a));
                f.to.y = Mathf.Max(f.to.y, Under(f.to.x, f.to.z) + 0.3f);
            }
            var was = f.where;
            f.where = Vector3.MoveTowards(f.where, Vector3.Lerp(f.where, f.to, 1f - Mathf.Exp(-dt * 5f)), dt * 6f);
            var rests = f.hand >= 0 && (f.where - f.to).magnitude < 0.02f;
            f.at.localPosition = f.where + (rests ? Vector3.zero : V(0f, 0.012f * Mathf.Sin(clock * 5f + f.seed), 0f));
            var d = f.where - was;
            d.y = 0f;
            if (d.magnitude > 0.004f) f.at.localRotation = Quaternion.Slerp(f.at.localRotation, Quaternion.LookRotation(d), 1f - Mathf.Exp(-dt * 9f));
            for (var w = 0; w < 4; w++) f.wings[w].localRotation = Quaternion.Euler(0f, 0f, (w % 2 == 0 ? -1f : 1f) * (rests ? 6f + 5f * Mathf.Sin(clock * 1.2f + f.seed) : 34f * Mathf.Sin(clock * 150f + w)));
        }

        sealed class Dart { public Transform at; public float seed; }
        readonly List<Dart> darts = new List<Dart>();

        void MakeSwift(int i)
        {
            var d = new Dart { seed = i * 1.9f, at = Pivot(living, "Swift", Vector3.zero) };
            Made("Swift", Vector3.zero, m =>
            {
                m.Loft("fl-ink", new[] { V(0f, 0f, -0.09f), V(0f, 0f, -0.02f), V(0f, 0f, 0.05f), V(0f, 0f, 0.085f) }, new[] { W(0.006f, 0.004f), W(0.020f, 0.018f), W(0.018f, 0.017f), W(0.003f, 0.003f) }, Vector3.forward, 8, 2);
                foreach (var s in new[] { -1f, 1f }) m.Grid("fl-ink", 3, 8, (u, v) => V(s * 0.19f * v, 0.02f * v, 0.04f - 0.13f * v * v - (u - 0.5f) * 0.042f * (1f - v)), (u, v) => new Vector2(u, v), p => Vector3.up);
            }, d.at);
            darts.Add(d);
        }

        void Darting(Dart d)
        {
            Vector3 At(float t) => V(6f + 15f * Mathf.Sin(t * 0.9f + d.seed) + 5f * Mathf.Sin(t * 2.3f + d.seed), -5f + 4f * Mathf.Sin(t * 0.7f + d.seed * 2f), 54f + 9f * Mathf.Cos(t * 0.9f + d.seed) * Mathf.Sin(t * 0.31f + d.seed) - 4f);
            var t = clock * 1.05f;
            var p = At(t);
            d.at.localPosition = p;
            var way_ = At(t + 0.05f) - p;
            if (way_.sqrMagnitude > 1e-6f) d.at.localRotation = Quaternion.LookRotation(way_, Vector3.up + V(way_.z, 0f, -way_.x).normalized * 0.5f * Mathf.Sin(t));
        }

        // ---- every moment ----

        System.Action<AudioClip, Vector3, float, float, float> say;

        protected override IEnumerable<string> Live(ArtScene s)
        {
            loose = new ArtLoose(at => { var p = root.InverseTransformPoint(at); return root.TransformPoint(V(p.x, Ground(p.x, p.z), p.z)).y; });
            foreach (var one in LeonardoFaces.Come(Behind, LeonardoFaces.Musician)) yield return one;
            MakeYouth();
            inWay.Add(V(Seat.x, Seat.z + 0.15f, 0.58f));
            yield return "Leonardo";
            var (body, neck, tail) = MakeHorse(living, V(HorseAt.x, Ground(HorseAt.x, HorseAt.z), HorseAt.z), false);
            body.localRotation = Quaternion.Euler(0f, 292f, 0f);
            horse = Tame(body, neck, tail);
            for (var k = -1; k <= 1; k++) { var p = HorseAt + Quaternion.Euler(0f, 292f, 0f) * V(0f, 0f, 0.62f * k); inWay.Add(V(p.x, p.z, 0.48f)); }
            yield return "horse";
            MakeKite();
            yield return "kite";
            for (var i = 0; i < 4; i++) { MakeDragonfly(i); yield return "small wings"; }
            for (var i = 0; i < 7; i++) { MakeSwift(i); yield return "small wings"; }
            for (var i = 0; i < 12; i++) { MakePebble(i); yield return "stones"; }
            loose.Taken = (thing, hand) => { thing.body.angularVelocity = Vector3.zero; feel?.Invoke(hand, 0.35f, 0.05f); };
            loose.Knocked = (thing, at, hard) =>
            {
                var clip = Clip("tap-" + chance.Next(2));
                if (clip != null) say?.Invoke(clip, at, Mathf.Clamp01(hard * 0.10f), 1.1f, 0.9f);
            };
        }

        System.Action<int, float, float> feel;

        protected override void Moment(ArtContext ctx, bool there, Vector3 head)
        {
            feel = ctx.feel;
            say = ctx.play;
            var dt = ctx.deltaTime;
            if (there) { Look(ctx.head.position); Rustle(ctx); }
            Color_(ctx, there, head);
            headAt = head;
            Draw(there, dt);
            Stand(horse, ctx, there);
            Fly(ctx, there, head);
            foreach (var f in flies) Hover(f, ctx, there);
            foreach (var d in darts) Darting(d);
            Wade(ctx, there);
            Pebbles(dt);
            touch.Taken = false;
            foreach (var t in loose.All) touch.Taken |= t.Held;
            Blob(0, youth.localPosition + Vector3.up * 0.25f, 0.40f);
            Blob(1, horse.at.localPosition + Vector3.up * 0.3f, 0.75f);
            if (there) Hear(ctx);
        }

        public override bool Follow(string element, out Vector3 at)
        {
            at = default;
            if (!here) return false;
            if (element == "kite") at = kiteWhere;
            else if (element == "leonardo") at = root.InverseTransformPoint(youthHead.TransformPoint(V(0f, 0.05f, 0f)));
            else return false;
            return true;
        }

        protected override void Gone()
        {
            LeonardoFaces.Leave();
            Shader.SetGlobalVector("_LeoInkTune", Vector4.zero);
            System.Array.Clear(rings, 0, rings.Length);
            System.Array.Clear(parts, 0, parts.Length);
            System.Array.Clear(wet, 0, wet.Length);
            Shader.SetGlobalVectorArray("_LeoRing", rings);
            Shader.SetGlobalVectorArray("_LeoPart", parts);
            colored = waited = read = 0f;
            coming = looked = readOn = false;
            turned = 1f;
            Ringed = nextRing = 0;
            youthMet = youthSeen = youthYaw = 0f;
            kiteHand = -1;
            kiteAsked = false;
            kiteOn = kiteOut = kiteBank = kiteYaw = flapped = 0f;
            kiteSpeed = Vector3.zero;
            flies.Clear();
            darts.Clear();
            pebbles.Clear();
            sunk.Clear();
            since.Clear();
            horse = null;
            feel = null;
            say = null;
        }

        // ---- what is heard ----

        protected override IEnumerable<string> Voices()
        {
            foreach (var one in new[] { "air", "trees", "waterfall", "river", "wheat", "strings", "tap-0", "tap-1", "dip-0", "dip-1", "dip-2", "swift-0", "swift-1", "swift-2", "horse-0", "horse-1", "horse-2" }) yield return one;
            foreach (var one in new[] { "coat-0", "coat-1", "coat-2", "coat-3" }) yield return one;
            for (var i = 0; i < 8; i++) foreach (var one in new[] { "grass-", "path-", "stone-" }) yield return one + i;
        }

        AudioSource wind, leaves, fall, brook, grass, strings;
        bool listening;
        float cry = 6f;

        protected override int Underfoot(float x, float z) => Hollow(x, z) ? 2 : OnWay(x, z, out _) < 0.8f ? 1 : 0;

        void Hear(ArtContext ctx)
        {
            if (ctx.loop == null || ctx.play == null) return;
            var dt = ctx.deltaTime;
            if (!listening)
            {
                listening = true;
                wind = Begin(ctx, "air", null, 1f);
                leaves = Begin(ctx, "trees", V(16f, Ground(16f, 74f) + 3f, 74f), 9f);
                grass = Begin(ctx, "wheat", null, 1f);
                fall = Begin(ctx, "waterfall", Foot + Vector3.up * 1.5f, 8f);
                brook = Begin(ctx, "river", V(-6f, Pool, 57f), 3f);
                strings = Begin(ctx, "strings", null, 1f);
                Shod(Clips("grass", 8), Clips("path", 8), Clips("stone", 8));
            }
            var under = ctx.reading ? 0.4f : 1f;
            // While it is ink the land is nearly silent: only the wind over paper. Sound comes with the color.
            float near = Smooth(4f, 60f, colored), all = Smooth(60f, 700f, colored);
            Lean(wind, (0.10f + 0.10f * all) * ArtBreeze.Calm * under, 3f, dt);
            Lean(leaves, 0.45f * all * ArtBreeze.Calm * under, 3f, dt);
            Lean(grass, 0.16f * all * ArtBreeze.Calm * under * Smooth(18f, 5f, Mathf.Abs(feet.y)), 3f, dt);
            Lean(fall, (0.05f + 0.90f * near) * under, 2.5f, dt);
            Lean(brook, 0.50f * near * under, 2.5f, dt);
            Lean(strings, (coming && colored < Whole ? 0.40f : coming ? 0.10f : 0f) * under, 4f, dt);
            cry -= dt;
            if (cry <= 0f)
            {
                cry = Chance(5f, 12f);
                var c = Clip("swift-" + chance.Next(3));
                if (c != null && all > 0.5f) ctx.play(c, darts[chance.Next(darts.Count)].at.position, 0.4f, Chance(0.95f, 1.08f), 9f);
            }
            Step(ctx);
        }

        protected override void Hushed()
        {
            wind = leaves = fall = brook = grass = strings = null;
            listening = false;
        }
    }
}
