using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Art
{
    /// Who is out by the river. The two lovers stroll along the bank and stop where he painted them. The boats rock under a
    /// hand. Flat stones lie at the water's edge, and one thrown low and fast skips over the river. The frogs, the heron and
    /// the fish are ours. So is the thread of light that joins the Great Bear for whoever looks at it a while.
    public sealed partial class Rhone
    {
        // ---- the river answers ----

        readonly Vector4[] rings = new Vector4[8];
        int nextRing;

        void Rings()
        {
            for (var i = 0; i < rings.Length; i++) rings[i] = Vector4.zero;
            nextRing = 0;
            Shader.SetGlobalVectorArray("_RhoneRing", rings);
        }

        /// For a test: how many rings have been begun.
        public int Ringed { get; private set; }

        void Ring(Vector3 at, float strong)
        {
            var p = root.TransformPoint(at);
            rings[nextRing] = new Vector4(p.x, p.z, clock, strong);
            nextRing = (nextRing + 1) % rings.Length;
            Ringed++;
            Shader.SetGlobalVectorArray("_RhoneRing", rings);
        }

        void Splash(Vector3 at, float loud, float pitch)
        {
            var c = Clip("dip-" + chance.Next(3));
            if (c != null) say?.Invoke(c, root.TransformPoint(at), loud, pitch * Chance(0.93f, 1.07f), 1.6f);
        }

        static bool Wet(Vector3 at) => Inland(at.x, at.z, out _) < 0f && at.z > Shore(at.x);
        public static bool OverWater(Vector3 at) => Wet(at);
        public const float WaterHeight = Water;

        // ---- two out walking ----

        sealed class Pair { public Transform at, him, her, left, right; public Sitter his, hers; public Vector2 where; public float yaw, speed, step, wait; public int next; }
        Pair pair;
        /// Where he painted them, and on along the bank.
        static readonly Vector2[] Stroll = { W(3.1f, 9.8f), W(4.6f, 7.0f), W(9.4f, 6.2f), W(12.6f, 6.0f), W(8.6f, 9.4f) };
        public Vector3 Couple => V(pair.where.x, Ground(pair.where.x, pair.where.y), pair.where.y);
        public float CoupleSees => pair.his.met;

        static readonly Vector3[] Torso = { V(0f, -0.06f, 0f), V(0f, 0.10f, 0.01f), V(0f, 0.28f, 0f), V(0f, 0.40f, -0.01f), V(0f, 0.475f, -0.012f), V(0f, 0.525f, -0.010f) };
        static readonly Vector2[] Girth = { W(0.172f, 0.132f), W(0.157f, 0.117f), W(0.187f, 0.127f), W(0.214f, 0.117f), W(0.188f, 0.097f), W(0.114f, 0.078f) };

        void MakePair()
        {
            pair = new Pair { where = Stroll[0], next = 1, yaw = 192f, wait = 30f, at = Pivot(living, "Couple", Vector3.zero) };
            pair.him = Pivot(pair.at, "He", V(0.27f, 0f, 0f));
            pair.her = Pivot(pair.at, "She", V(-0.25f, 0f, 0.02f));
            Later("Coat", Vector3.zero, m => m.Loft("rh-coat", new[] { V(0f, 0.72f, 0f), V(0f, 0.88f, 0f), V(0f, 0.97f, 0f), V(0f, 1.03f, 0f) }, new[] { W(0.20f, 0.155f), W(0.18f, 0.14f), W(0.174f, 0.134f), W(0.115f, 0.08f) }, Vector3.up, 16, 3), pair.him);
            Transform Leg(float side)
            {
                var hip = Pivot(pair.him, "Leg", V(side * 0.09f, 0.92f, 0f));
                Later("Leg", Vector3.zero, m =>
                {
                    m.Limb("rh-trousers", V(0f, 0.04f, 0f), V(0f, -0.84f, 0f), 0.095f, 0.066f, V(0f, 0f, 0.02f), 12);
                    m.Ball("rh-iron", V(0f, -0.87f, 0.05f), V(0.048f, 0.045f, 0.13f), 0, 0f, false, 6, 10);
                }, hip);
                return hip;
            }
            pair.left = Leg(-1f);
            pair.right = Leg(1f);
            var top = Pivot(pair.him, "Top", V(0f, 0.97f, 0f));
            Later("Coat", Vector3.zero, m =>
            {
                Upper(m, "rh-coat", 2, 3, 2f);
                Hair(m, "rh-coat", Torso, Girth, 260, 81, 0.13f);
                for (var side = -1; side <= 1; side += 2) m.Limb("rh-dabblue", V(side * 0.075f, 0.50f, 0.075f), V(side * 0.012f, 0.26f, 0.128f), 0.010f, 0.007f, V(0f, 0f, 0.012f), 6);
            }, top);
            ArtFaces.Put(top, 3, 2.1f);
            pair.his = new Sitter { seed = 2.1f, at = pair.him, top = top, shoulder = touch.Add("lover-he", top, V(-0.17f, 0.44f, 0f), V(0.17f, 0.44f, 0f), 0.10f) };
            Later("Skirt", Vector3.zero, m =>
            {
                Skirt(m, "rh-dress", 0.98f);
                for (var k = 0; k < 16; k++)
                {
                    float a = k * 0.3927f, tall = Mathf.Lerp(0.55f, 0.85f, Hash(k, 1, 71));
                    m.Tone = new Vector4((Hash(k, 2, 71) - 0.5f) * 0.5f, 0f, 0f, 0f);
                    m.Limb("rh-dress", V(Mathf.Cos(a) * 0.268f, 0.05f, Mathf.Sin(a) * 0.268f), V(Mathf.Cos(a) * 0.19f, tall, Mathf.Sin(a) * 0.17f), 0.020f, 0.008f, V(Mathf.Cos(a) * 0.02f, 0f, Mathf.Sin(a) * 0.02f), 5);
                }
                m.Tone = Vector4.zero;
            }, pair.her);
            var hers = Pivot(pair.her, "Top", V(0f, 0.97f, 0f));
            Later("Shawl", Vector3.zero, m =>
            {
                Upper(m, "rh-shawl", 0, 4, 5f, false);
                Hair(m, "rh-shawl", Torso, Girth, 260, 82, 0.13f);
                // A dark bonnet, tied; the ends of the shawl cross before her.
                m.Ball("rh-dress", V(0f, 0.768f, -0.026f), V(0.104f, 0.104f, 0.104f), 0, 0f, false, 14, 24, new Vector2(0.5f, 0.3f));
                m.Turned("rh-dress", V(0f, 0.815f, 0f), new[] { W(0.05f, 0.004f), W(0.118f, 0f), W(0.122f, 0.006f), W(0.116f, 0.013f), W(0.094f, 0.028f), W(0.055f, 0.046f), W(0.001f, 0.054f) }, 32);
                for (var side = -1; side <= 1; side += 2) m.Limb("rh-shawl", V(side * 0.12f, 0.49f, 0.06f), V(-side * 0.05f, 0.12f, 0.135f), 0.034f, 0.014f, V(0f, 0f, 0.035f), 8);
            }, hers);
            ArtFaces.Put(hers, 8, 5.3f, 0f, false);
            pair.hers = new Sitter { seed = 5.3f, at = pair.her, top = hers, shoulder = touch.Add("lover-she", hers, V(-0.17f, 0.44f, 0f), V(0.17f, 0.44f, 0f), 0.10f) };
            pair.him.localScale = Vector3.one * 1.0f;
            pair.her.localScale = Vector3.one * 0.93f;
        }

        /// Slowly, and in no hurry to get anywhere. They stop for anyone who comes up to them, and look at each other when alone.
        void Amble(float dt)
        {
            var p = pair;
            var goal = Stroll[p.next];
            var to = goal - p.where;
            var me = W(feet.x, feet.z) - p.where;
            // And they stand and watch a boat go out.
            var met = me.magnitude < 2.6f || p.his.heed > 0f || p.hers.heed > 0f || Afloat && me.magnitude < 24f;
            p.wait -= met ? 0f : dt;
            if (to.magnitude < 0.12f)
            {
                p.next = (p.next + 1) % Stroll.Length;
                p.wait = p.next == 1 ? 40f : 5f;
            }
            p.speed = Mathf.MoveTowards(p.speed, met || p.wait > 0f ? 0f : 0.42f, dt * 0.5f);
            if (to.sqrMagnitude > 1e-4f) p.where += to.normalized * Mathf.Min(p.speed * dt, to.magnitude);
            // Standing still at their spot they face the one who painted them.
            var face = met ? Mathf.Atan2(me.x, me.y) * Mathf.Rad2Deg : p.speed > 0.03f ? Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg : p.next == 1 ? 192f : p.yaw;
            var turn = Mathf.DeltaAngle(p.yaw, face);
            p.yaw += Mathf.Clamp(turn, -45f * dt, 45f * dt);
            p.step += p.speed * dt * 5f + Mathf.Clamp(Mathf.Abs(turn) / 45f, 0f, 1f) * dt * 2.5f;
            var going = Mathf.Clamp01(p.speed / 0.35f + Mathf.Clamp01(Mathf.Abs(turn) / 45f) * 0.35f);
            p.at.localPosition = Couple;
            p.at.localRotation = Quaternion.Euler(0f, p.yaw, 0f);
            p.left.localRotation = Quaternion.Euler(16f * going * Mathf.Sin(p.step), 0f, 0f);
            p.right.localRotation = Quaternion.Euler(-16f * going * Mathf.Sin(p.step), 0f, 0f);
            p.him.localPosition = V(0.27f, 0.012f * going * Mathf.Abs(Mathf.Sin(p.step)), 0f);
            p.her.localPosition = V(-0.25f, 0.010f * going * Mathf.Abs(Mathf.Cos(p.step)), 0.02f);
            p.her.localRotation = Quaternion.Euler(0f, 0f, 1.6f * going * Mathf.Sin(p.step) - 3f);
            p.his.place = p.him.position - root.position;
            p.hers.place = p.her.position - root.position;
            p.his.place = root.InverseTransformPoint(p.him.position);
            p.hers.place = root.InverseTransformPoint(p.her.position);
            Heed(p.his, dt, 2.4f);
            Heed(p.hers, dt, 2.4f);
            if (p.his.met > 0.3f || p.hers.met > 0.3f) return;
            // Alone, they turn to one another now and then.
            var fond = Smooth(0.35f, 0.8f, Mathf.Sin(clock * 0.19f));
            p.his.top.localRotation = Quaternion.Slerp(p.his.top.localRotation, Quaternion.Euler(9f, -48f, 5f), fond);
            p.hers.top.localRotation = Quaternion.Slerp(p.hers.top.localRotation, Quaternion.Euler(-6f, 46f, -7f), fond);
        }

        // ---- the boats ----

        sealed class Boat { public Transform at; public Vector3 place; public float yaw, roll, pitch, rollSpeed, pitchSpeed, half, seed, knocked; public ArtTouch.Soft side, bow; public bool held; }
        readonly List<Boat> boats = new List<Boat>();
        public float Rocked(int i) => Mathf.Abs(boats[i].roll) + Mathf.Abs(boats[i].pitch);
        public Vector3 Gunwale(int i) => boats[i].at.TransformPoint(V(0f, 0.46f, -0.70f));

        /// Broad flat barges for sand, open but for a deck at each end, with bare masts and their stays. They lie along x.
        void MakeBoat(int i, Vector3 place, float yaw, float long_, float wide, float[] masts, float tall)
        {
            var b = new Boat { place = place, yaw = yaw, half = long_ * 0.5f, seed = i * 2.3f, at = Pivot(living, "Boat", place) };
            var half = long_ * 0.5f;
            Later("Hull", Vector3.zero, m =>
            {
                float Round(float u) => Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Abs(u), 3.2f)), 0.6f);
                float Rim(float u) => 0.42f + 0.40f * Mathf.Pow(Mathf.Abs(u), 3f);
                // From the keel, out over the side and up to the rim: outside, and the same again inside.
                for (var skin = 0; skin < 2; skin++)
                {
                    var inside = skin == 1;
                    var less = inside ? 0.05f : 0f;
                    for (var side = -1; side <= 1; side += 2)
                    {
                        var s = side;
                        m.Grid(inside ? "rh-hullin" : "rh-hull", 40, 10, (u, v) =>
                        {
                            float a = u * 2f - 1f, r = Round(a) * (wide * 0.5f - less), out_ = Mathf.Sin(Mathf.Min(v * 1.5f, 1f) * 1.5708f), up = Mathf.Lerp(-0.34f + less + 0.45f * Mathf.Pow(Mathf.Abs(a), 6f), Rim(a), Mathf.Pow(v, 1.7f));
                            return V(a * half * (0.94f + 0.06f * v), up, s * r * out_);
                        }, (u, v) => new Vector2(u * long_, v * 1.1f), p => inside ? V(0f, 0.6f, -p.z * 3f) : V(p.x * 0.05f, -0.1f, p.z * 3f + s * 0.01f),
                            (u, v) => new Vector4((Hash(Mathf.FloorToInt(v * 5f), i + s, 72) - 0.5f) * 0.5f, 0f, 0f, 0f));
                    }
                }
                // The rim, with light along it, and a rubbing strake below.
                for (var side = -1; side <= 1; side += 2)
                    for (var k = 0; k < 30; k++)
                    {
                        Vector3 R(int q, float down, float more) { var a = q / 15f - 1f; return V(a * half, Rim(a) - down, side * (Round(a) * wide * 0.5f + more)); }
                        m.Limb("rh-rim", R(k, 0f, -0.02f), R(k + 1, 0f, -0.02f), 0.038f, 0.038f, Vector3.zero, 7);
                        m.Limb("rh-hull", R(k, 0.17f, 0.005f), R(k + 1, 0.17f, 0.005f), 0.026f, 0.026f, Vector3.zero, 6);
                    }
                for (var end = -1; end <= 1; end += 2)
                {
                    m.Limb("rh-rim", V(end * half, -0.05f, 0f), V(end * (half + 0.05f), 0.98f, 0f), 0.06f, 0.05f, Vector3.zero, 9);
                    // A deck at the end of it.
                    m.Grid("rh-hullin", 6, 6, (u, v) => { var a = end * Mathf.Lerp(0.66f, 0.985f, u); return V(a * half, Rim(a) - 0.10f, (v - 0.5f) * 2f * Round(a) * (wide * 0.5f - 0.05f)); }, (u, v) => new Vector2(u * 1.4f, v * wide), p => Vector3.up);
                    // And the beam it ends on, or its edge is only a change of color.
                    m.Board("rh-rim", V(end * 0.655f * half, Rim(0.655f) - 0.125f, 0f), new Vector3(0.07f, 0.09f, 2f * Round(0.655f) * (wide * 0.5f - 0.05f)));
                }
                foreach (var a in new[] { -0.34f, 0.02f, 0.40f }) m.Board("rh-rim", V(a * half, 0.36f, 0f), new Vector3(0.24f, 0.045f, wide * 0.92f));
                // The boards one stands on, above the water she sits in.
                m.Grid("rh-hullin", 20, 8, (u, v) => { var a = Mathf.Lerp(-0.90f, 0.90f, u); return V(a * half, 0.105f, (v - 0.5f) * 2f * Mathf.Max(0f, Round(a) * wide * 0.5f - 0.03f)); }, (u, v) => new Vector2(u * long_, v * wide), p => Vector3.up, (u, v) => new Vector4((Hash(Mathf.FloorToInt(v * 7f), i, 79) - 0.5f) * 0.6f, 0f, 0f, 0f));
                // Sand left in the bottom of it.
                m.Ball("rh-sand", V(-0.12f * half, 0.09f, 0f), V(half * 0.36f, 0.15f, wide * 0.28f), 4, 0.15f, false, 9, 16);
                foreach (var x in masts)
                {
                    m.Limb("rh-mast", V(x, -0.30f, 0f), V(x + 0.05f, tall, 0f), 0.062f, 0.034f, Vector3.zero, 10);
                    m.Ball("rh-mast", V(x + 0.05f, tall, 0f), Vector3.one * 0.045f, 0, 0f, false, 5, 8);
                    foreach (var side in new[] { -1f, 1f })
                    {
                        m.Limb("rh-iron", V(x + 0.05f, tall - 0.25f, 0f), V(x - 0.55f, 0.42f, side * wide * 0.46f), 0.010f, 0.010f, Vector3.zero, 5);
                        m.Limb("rh-iron", V(x + 0.05f, tall - 0.25f, 0f), V(x + 0.62f, 0.42f, side * wide * 0.46f), 0.010f, 0.010f, Vector3.zero, 5);
                    }
                    // Its sail lies rolled along the bottom of the boat.
                    m.Limb("rh-linen", V(x - 1.0f, 0.27f, 0.30f), V(x + 0.9f, 0.27f, 0.26f), 0.075f, 0.055f, V(0f, 0.03f, 0f), 10);
                }
            }, b.at);
            b.side = touch.Add("boat", b.at, V(-half * 0.8f, 0.46f, -wide * 0.42f), V(half * 0.8f, 0.46f, -wide * 0.42f), 0.16f);
            b.bow = touch.Add("boat", b.at, V(-half, 0.3f, 0f), V(-half, 0.95f, 0f), 0.16f);
            boats.Add(b);
        }

        /// A line from each to a post on the bank; it follows the boat.
        readonly List<(Transform rope, Transform boat, Vector3 on, Vector3 post)> lines = new List<(Transform, Transform, Vector3, Vector3)>();

        void Moor(int i, Vector3 on, Vector3 post)
        {
            var foot = V(post.x, Beach(post.x, post.z), post.z);
            Made("Post", foot, m => { m.Limb("rh-wood", V(0f, -0.3f, 0f), V(0.03f, 0.62f, 0f), 0.055f, 0.048f, Vector3.zero, 9); for (var k = 0; k < 3; k++) m.Turned("rh-rush", V(0.02f, 0.40f + 0.035f * k, 0f), new[] { W(0.052f, 0f), W(0.072f, 0.015f), W(0.052f, 0.032f) }, 12); });
            var rope = Pivot(living, "Rope", foot + V(0.02f, 0.45f, 0f));
            // One meter long and hanging a little: it is stretched to where the boat has gone.
            Made("Rope", Vector3.zero, m => { for (var k = 0; k < 12; k++) { Vector3 R(int q) { var t = q / 12f; return V(0f, -0.16f * 4f * t * (1f - t), t); } m.Limb("rh-rush", R(k), R(k + 1), 0.013f, 0.013f, Vector3.zero, 6); } }, rope);
            lines.Add((rope, boats[i].at, on, foot + V(0.02f, 0.45f, 0f)));
            inWay.Add(new Vector3(post.x, post.z, 0.16f));
        }

        void Rock(ArtContext ctx, bool there)
        {
            var dt = ctx.deltaTime;
            foreach (var b in boats)
            {
                // With someone standing in her she lies steadier: the boards must not leave their feet.
                var calm = Afloat && b == boats[0] ? 0.12f : 1f;
                foreach (var soft in new[] { b.side, b.bow })
                {
                    if (!soft.Touched) continue;
                    // It gives way under the hand, and swings back when it is let go.
                    var on = b.at.InverseTransformPoint(soft.At);
                    b.rollSpeed += dt * 26f * Mathf.Clamp(on.z * 1.2f, -1f, 1f);
                    b.pitchSpeed += dt * 5f * Mathf.Clamp(-on.x / b.half, -1f, 1f);
                }
                var held = b.side.Touched || b.bow.Touched;
                if (held && !b.held)
                {
                    Ring(b.place + Quaternion.Euler(0f, b.yaw, 0f) * V(0f, 0f, -1.0f), 0.8f);
                    var c = Clip("tap-" + chance.Next(2));
                    if (c != null) ctx.play?.Invoke(c, b.at.position, 0.4f, Chance(0.55f, 0.68f), 1.2f);
                }
                b.held = held;
                b.rollSpeed += dt * (-7.5f * b.roll - 0.75f * b.rollSpeed + 3.2f * calm * Mathf.Sin(clock * 1.1f + b.seed));
                b.pitchSpeed += dt * (-6f * b.pitch - 1.0f * b.pitchSpeed + 0.9f * calm * Mathf.Sin(clock * 0.83f + b.seed));
                b.roll = Mathf.Clamp(b.roll + b.rollSpeed * dt, -13f * calm, 13f * calm);
                b.pitch = Mathf.Clamp(b.pitch + b.pitchSpeed * dt, -3.5f, 3.5f);
                b.at.localPosition = b.place + Vector3.up * (0.022f * Mathf.Sin(clock * 0.9f + b.seed));
                b.at.localRotation = Quaternion.Euler(0f, b.yaw, 0f) * Quaternion.Euler(b.roll, 0f, b.pitch);
                // Its sides slap the water while it swings.
                b.knocked -= dt * Mathf.Abs(b.rollSpeed);
                if (b.knocked > 0f || Mathf.Abs(b.rollSpeed) < 4f) continue;
                b.knocked = 26f;
                Splash(b.place, 0.28f, 0.7f);
                Ring(b.place + Quaternion.Euler(0f, b.yaw, 0f) * V(Chance(-1f, 1f), 0f, -1.1f), 0.45f);
            }
            foreach (var (rope, boat, on, post) in lines)
            {
                var to = root.InverseTransformPoint(boat.TransformPoint(on)) - post;
                rope.localRotation = Quaternion.LookRotation(to);
                rope.localScale = new Vector3(1f, Mathf.Lerp(1f, 1.8f, Mathf.InverseLerp(4f, 2f, to.magnitude)), to.magnitude);
            }
        }

        // ---- stones to skip ----

        sealed class Skip { public ArtLoose.Thing thing; public Vector3 home; public float under = -1f; public int hops; public bool flung; }
        readonly List<Skip> stones = new List<Skip>();
        /// For a test: how often the last stone thrown touched the water and came up again, and the stones themselves.
        public int Hops { get; private set; }
        public ArtLoose.Thing Stone(int i) => stones[i].thing;

        void MakeStone(int i)
        {
            float x = new[] { 7.2f, 7.55f, 6.95f, -1.5f, -1.9f, 8.1f, -2.3f, 7.9f }[i], z = Shore(x) - 0.75f - 0.35f * Hash(i, 1, 73);
            var home = V(x, Beach(x, z) + 0.022f, z);
            var go = Made("Stone", home, m =>
            {
                m.Tone = new Vector4((Hash(i, 2, 73) - 0.5f) * 0.4f, 0f, 0f, 0f);
                m.Ball(i % 3 == 1 ? "rh-pebbleblue" : "rh-pebble", Vector3.zero, V(0.052f + 0.012f * Hash(i, 3, 73), 0.013f, 0.044f), i, 0.10f, false, 8, 16, new Vector2(0.3f, 0.2f));
            });
            var t = loose.Add("stone-" + i, go, 0.12f, new Vector3(0.10f, 0.026f, 0.085f), Vector3.zero);
            t.body.isKinematic = true;
            t.body.angularDamping = 0.2f;
            stones.Add(new Skip { thing = t, home = home });
        }

        void Fling(ArtContext ctx, bool there)
        {
            // On glass there is no hand to throw with: a tap on the river throws one there.
            if (ArtLevel.Flat && there && !Afloat && ctx.pointing && ctx.select && touch.Find("boat") != null && !touch.Busy)
            {
                Vector3 from = root.InverseTransformPoint(ctx.pointerOrigin), way = root.InverseTransformDirection(ctx.pointerDirection).normalized;
                if (way.y < -0.01f)
                {
                    var at = from + way * ((Water - from.y) / way.y);
                    var s = stones.Find(o => o.under < 0f && !o.flung && !o.thing.Held);
                    if (s != null && Wet(at) && (at - from).magnitude < 60f && !Physics.Linecast(ctx.pointerOrigin, root.TransformPoint(at), ~0, QueryTriggerInteraction.Ignore)) Throw(s, from + Vector3.down * 0.35f, at);
                }
            }
            foreach (var s in stones)
            {
                var body = s.thing.body;
                if (s.under >= 0f)
                {
                    // The river gives it back: it lies on the bank again after a while.
                    s.under += ctx.deltaTime;
                    if (s.under < 4f) continue;
                    s.under = -1f;
                    s.flung = false;
                    loose.Back(s.thing, root.TransformPoint(s.home));
                    body.gameObject.SetActive(true);
                    continue;
                }
                if (s.thing.Held) { s.flung = true; s.hops = 0; continue; }
                if (!s.flung || body.isKinematic) continue;
                var here_ = root.InverseTransformPoint(s.thing.Position);
                if (here_.y > Water + 0.015f || !Wet(here_)) continue;
                var v = body.linearVelocity;
                var flat = new Vector3(v.x, 0f, v.z);
                var on = V(here_.x, Water, here_.z);
                if (v.y < 0f && flat.magnitude > 3f && -v.y < 0.62f * flat.magnitude)
                {
                    // Low and fast: the water throws it back, a little slower each time.
                    s.hops++;
                    Hops = s.hops;
                    flat *= 0.84f;
                    body.linearVelocity = flat + Vector3.up * Mathf.Clamp(-v.y * 0.72f, 0.55f, 0.16f * flat.magnitude + 0.7f);
                    body.angularVelocity = Vector3.up * 24f;
                    body.position = s.thing.body.transform.position = root.TransformPoint(on + Vector3.up * 0.03f);
                    Ring(on, 1.0f);
                    Splash(on, 0.55f, 1.55f);
                    continue;
                }
                if (v.y > 0f) continue;
                Hops = s.hops;
                Ring(on, 1.3f);
                Splash(on, 0.7f, 0.95f);
                s.under = 0f;
                body.isKinematic = true;
                body.gameObject.SetActive(false);
            }
        }

        void Throw(Skip s, Vector3 from, Vector3 at)
        {
            var body = s.thing.body;
            body.gameObject.SetActive(true);
            body.isKinematic = false;
            body.position = body.transform.position = root.TransformPoint(from);
            Vector3 to = at - from, flat = V(to.x, 0f, to.z);
            var fast = Mathf.Clamp(flat.magnitude * 1.4f, 7f, 16f);
            var t = Mathf.Max(flat.magnitude / fast, 0.05f);
            body.linearVelocity = root.TransformDirection(flat.normalized * fast + Vector3.up * (to.y / t + 4.905f * t));
            s.flung = true;
            s.hops = 0;
        }

        // ---- frogs ----

        sealed class Frog
        {
            public Transform at, throat, left, right;
            public ArtTouch.Soft back;
            public Vector3 home, where, from, to;
            public float yaw, hop = -1f, lasts, high, under, wait, call, puff, trust, held, seed;
            public int hand = -1, then;
            public bool sunk;
        }
        readonly List<Frog> frogs = new List<Frog>();
        public Vector3 FrogAt(int i) => frogs[i].where;
        public bool FrogInHand(int i) => frogs[i].hand >= 0;
        public bool FrogUnder(int i) => frogs[i].sunk;

        void MakeFrog(int i)
        {
            float x = new[] { 7.9f, 9.6f, -4.4f, -7.0f, -9.6f }[i], z = Shore(x) - 0.45f;
            var f = new Frog { seed = i * 1.9f, home = V(x, Beach(x, z), z), yaw = 190f + 40f * i, call = 2f + 2f * i, wait = 3f + i, at = Pivot(living, "Frog", Vector3.zero) };
            f.where = f.home;
            Made("Body", Vector3.zero, m =>
            {
                Vector3[] back = { V(0f, 0.016f, -0.036f), V(0f, 0.023f, -0.020f), V(0f, 0.027f, 0.004f), V(0f, 0.028f, 0.022f), V(0f, 0.0255f, 0.038f), V(0f, 0.0235f, 0.049f) };
                Vector2[] round = { W(0.010f, 0.008f), W(0.024f, 0.015f), W(0.029f, 0.018f), W(0.026f, 0.0155f), W(0.019f, 0.010f), W(0.009f, 0.005f) };
                m.Loft("rh-frog", back, round, Vector3.forward, 18, 5);
                m.Ball("rh-frog", V(0f, 0.0235f, 0.0488f), V(0.0092f, 0.0052f, 0.0045f), 0, 0f, false, 7, 12);
                m.Ball("rh-frog", V(0f, 0.016f, -0.0358f), V(0.0102f, 0.0082f, 0.005f), 0, 0f, false, 7, 12);
                // How high the back is at a spot, for what is drawn on it.
                float Top(float x, float z)
                {
                    var k = 0;
                    while (k < back.Length - 2 && back[k + 1].z < z) k++;
                    var f = Mathf.InverseLerp(back[k].z, back[k + 1].z, z);
                    var size = Vector2.Lerp(round[k], round[k + 1], f);
                    return Mathf.Lerp(back[k].y, back[k + 1].y, f) + size.y * Mathf.Sqrt(Mathf.Max(0f, 1f - x * x / (size.x * size.x)));
                }
                for (var side = -1; side <= 1; side += 2)
                {
                    // Eyes that stand up, gold with a dark bar; a pale line down the back; the short arms.
                    m.Eye(new ArtHide.EyeAt { center = V(side * 0.0140f, 0.0418f, 0.025f), look = V(side, 0.25f, 0.55f).normalized, size = 0.0064f }, "rh-iron", "rh-gold", "rh-linen", "rh-frog", new Vector2(0.60f, 0.26f), new ArtMesh.Lids { open = new Vector2(0.92f, 0.86f), square = 2f, hair = 0f });
                    m.Limb("rh-frog", V(side * 0.022f, 0.026f, 0.020f), V(side * 0.033f, 0.013f, 0.026f), 0.0070f, 0.0052f, Vector3.zero, 7);
                    m.Limb("rh-frog", V(side * 0.033f, 0.013f, 0.026f), V(side * 0.029f, 0.002f, 0.040f), 0.0050f, 0.0036f, Vector3.zero, 6);
                    m.Limb("rh-ray", V(side * 0.013f, Top(0.013f, 0.012f), 0.012f), V(side * 0.012f, Top(0.012f, -0.022f), -0.022f), 0.0018f, 0.0010f, V(0f, 0.0016f, 0f), 5);
                    m.Ball("rh-frog", V(side * 0.033f, 0.013f, 0.026f), Vector3.one * 0.0054f, 0, 0f, false, 5, 8);
                    for (var k = -1; k <= 1; k++) m.Limb("rh-frog", V(side * 0.029f, 0.003f, 0.039f), V(side * 0.029f + 0.006f * k, 0.0008f, 0.051f), 0.0030f, 0.0012f, Vector3.zero, 5);
                    for (var k = 0; k < 7; k++)
                    {
                        float x = 0.004f + 0.017f * Hash(k, i, 74), z = -0.022f + 0.034f * Hash(k, i + 9, 74);
                        m.Ball("rh-leaf", V(side * x, Top(x, z) - 0.0006f, z), V(0.0036f, 0.0016f, 0.0046f), 0, 0f, false, 4, 7);
                    }
                }
                m.Limb("rh-leaf", V(-0.0192f, 0.0245f, 0.0375f), V(0.0192f, 0.0245f, 0.0375f), 0.0007f, 0.0007f, V(0f, -0.0012f, 0.0160f), 4);
            }, f.at);
            f.throat = Pivot(f.at, "Throat", V(0f, 0.0175f, 0.030f));
            Made("Throat", Vector3.zero, m => m.Ball("rh-raypale", Vector3.zero, V(0.013f, 0.010f, 0.012f), 0, 0f, false, 7, 11), f.throat);
            Transform Leg(float side)
            {
                var hip = Pivot(f.at, "Leg", V(side * 0.020f, 0.019f, -0.026f));
                Made("Leg", Vector3.zero, m =>
                {
                    m.Limb("rh-frog", Vector3.zero, V(side * 0.020f, 0.006f, 0.022f), 0.0125f, 0.0080f, Vector3.zero, 8);
                    m.Limb("rh-frog", V(side * 0.020f, 0.006f, 0.022f), V(side * 0.022f, -0.013f, -0.014f), 0.0075f, 0.0050f, Vector3.zero, 7);
                    m.Ball("rh-frog", Vector3.zero, Vector3.one * 0.0126f, 0, 0f, false, 6, 9);
                    m.Ball("rh-frog", V(side * 0.020f, 0.006f, 0.022f), Vector3.one * 0.0082f, 0, 0f, false, 6, 9);
                    m.Ball("rh-frog", V(side * 0.022f, -0.013f, -0.014f), Vector3.one * 0.0052f, 0, 0f, false, 5, 8);
                    for (var k = -1; k <= 1; k++) m.Limb("rh-frog", V(side * 0.022f, -0.015f, -0.014f), V(side * (0.026f + 0.007f * k), -0.0175f, 0.016f), 0.0035f, 0.0016f, Vector3.zero, 5);
                }, hip);
                return hip;
            }
            f.left = Leg(-1f);
            f.right = Leg(1f);
            f.at.localScale = Vector3.one * (1.25f + 0.25f * Hash(i, 3, 74));
            f.back = touch.Add("frog", f.at, V(0f, 0.035f, -0.02f), V(0f, 0.038f, 0.03f), 0.028f);
            frogs.Add(f);
        }

        void Leap(Frog f, Vector3 to, float high, float lasts, int then)
        {
            f.from = f.where;
            f.to = to;
            f.high = high;
            f.lasts = lasts;
            f.hop = 0f;
            f.then = then;
            f.hand = -1;
            var d = to - f.where;
            if (d.x * d.x + d.z * d.z > 1e-5f) f.yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        }

        Vector3 OutTo(Frog f, float far)
        {
            var x = f.where.x + Chance(-0.4f, 0.4f);
            return V(x, Water, Mathf.Max(Shore(x) + 0.35f, f.where.z + far));
        }

        /// It sits and calls. It leaps for the river when someone comes running, and climbs into an open hand held low and still.
        void Hop(Frog f, ArtContext ctx, bool there)
        {
            const int Ground_ = 0, InWater = 1, IntoHand = 2;
            var dt = ctx.deltaTime;
            ArtHand Of(int h) => h == 0 ? ctx.left : ctx.right;
            var ext = 0f;
            if (f.sunk)
            {
                f.under -= dt;
                if (f.under > 0f) return;
                f.sunk = false;
                f.at.gameObject.SetActive(true);
                f.where = V(f.home.x, Water, Shore(f.home.x) + 0.25f);
                Ring(f.where, 0.4f);
                Leap(f, f.home, 0.14f, 0.42f, Ground_);
            }
            if (f.hop >= 0f)
            {
                if (f.then == IntoHand)
                {
                    var h = Of(f.held > 0f ? 1 : 0);
                    if (h.tracked) f.to = Palm(h);
                }
                f.hop += dt / f.lasts;
                var k = Mathf.Clamp01(f.hop);
                f.where = Vector3.Lerp(f.from, f.to, k) + Vector3.up * (4f * f.high * k * (1f - k));
                ext = Mathf.Sin(k * Mathf.PI);
                f.at.localRotation = Quaternion.Euler(-34f * Mathf.Cos(k * Mathf.PI), f.yaw, 0f);
                if (k >= 1f)
                {
                    f.hop = -1f;
                    f.wait = Chance(4f, 9f);
                    if (f.then == InWater)
                    {
                        Ring(f.where, 1f);
                        Splash(f.where, 0.6f, 1.25f);
                        f.sunk = true;
                        f.under = Chance(7f, 13f);
                        f.trust = 0f;
                        f.at.gameObject.SetActive(false);
                        return;
                    }
                    if (f.then == IntoHand)
                    {
                        f.hand = f.held > 0f ? 1 : 0;
                        f.held = 0f;
                        f.call = 2f;
                        ctx.feel?.Invoke(f.hand, 0.35f, 0.06f);
                    }
                }
            }
            else if (f.hand >= 0)
            {
                var h = Of(f.hand);
                f.held += dt;
                f.where = Palm(h);
                f.yaw = Mathf.LerpAngle(f.yaw, h.rotation.eulerAngles.y - root.eulerAngles.y + 160f, 1f - Mathf.Exp(-dt * 2f));
                f.at.localRotation = Quaternion.Euler(-6f, f.yaw, 0f);
                // It has weight, and a heart that beats fast.
                if (Mathf.Repeat(f.held, 0.55f) < dt) ctx.feel?.Invoke(f.hand, 0.10f, 0.02f);
                if (!h.tracked || h.grip > 0.6f || h.velocity.magnitude > 2.2f || f.held > 16f) Leap(f, OutTo(f, 1.2f), 0.40f, 0.62f, InWater);
            }
            else
            {
                var d = feet - f.where;
                d.y = 0f;
                f.wait -= dt;
                var hand = Vector3.zero;
                var offered = there && ArtTouch.Offered(ctx, root.TransformPoint(f.where + Vector3.up * 0.08f), 0.42f, out hand);
                f.trust = Mathf.MoveTowards(f.trust, offered ? 1f : 0f, dt * (offered ? 0.75f : 0.4f));
                f.at.localRotation = Quaternion.Euler(-4f, f.yaw, 0f);
                f.where.y = Ground(f.where.x, f.where.z);
                if (there && walk != null && walk.Speed > 0.9f && d.magnitude < 1.5f) Leap(f, OutTo(f, 0.9f), 0.30f, 0.50f, InWater);
                else if (f.back.Touched && f.back.Hand < 0) { f.call = Mathf.Min(f.call, 0f); if (f.back.Pet > 0.9f) Leap(f, OutTo(f, 0.9f), 0.30f, 0.50f, InWater); }
                else if (f.trust >= 1f && !frogs.Exists(o => o.hand >= 0))
                {
                    f.held = ctx.right.tracked && (ctx.right.position - hand).sqrMagnitude < 1e-6f ? 1f : 0f;
                    Leap(f, root.InverseTransformPoint(hand), 0.10f, 0.34f, IntoHand);
                }
                else if (offered) f.yaw = Mathf.LerpAngle(f.yaw, Mathf.Atan2(root.InverseTransformPoint(hand).x - f.where.x, root.InverseTransformPoint(hand).z - f.where.z) * Mathf.Rad2Deg, 1f - Mathf.Exp(-dt * 4f));
                else if (there && f.wait < 0f && ArtTouch.Beckons(ctx, root.TransformPoint(f.where), 3f) && d.magnitude > 0.7f)
                {
                    // Toward someone who holds a hand out, a hop at a time.
                    var to = f.where + d.normalized * Mathf.Min(0.45f, d.magnitude - 0.55f);
                    Leap(f, V(to.x, Ground(to.x, to.z), to.z), 0.12f, 0.36f, Ground_);
                }
                else if (f.wait < -2f)
                {
                    var to = f.home + V(Chance(-0.5f, 0.5f), 0f, Chance(-0.35f, 0.15f));
                    Leap(f, V(to.x, Ground(to.x, to.z), to.z), 0.10f, 0.34f, Ground_);
                }
            }
            f.at.localPosition = f.where;
            f.left.localRotation = Quaternion.Euler(78f * ext, -20f * ext, 0f);
            f.right.localRotation = Quaternion.Euler(78f * ext, 20f * ext, 0f);
            f.left.localScale = f.right.localScale = new Vector3(1f, 1f, 1f + 0.7f * ext);
            f.call -= dt;
            f.puff = Mathf.MoveTowards(f.puff, 0f, dt * 1.6f);
            if (f.call < 0f && ext == 0f)
            {
                f.call = Chance(12f, 32f);
                f.puff = 1f;
                var c = Clip("frog-" + chance.Next(3));
                if (c != null && there) ctx.play?.Invoke(c, f.at.position, 0.35f, 1.12f - 0.16f * Hash((int)(f.seed * 10f), 1, 75), 1.4f);
            }
            f.throat.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(clock * 9f + f.seed) + 0.9f * Smooth(0f, 0.6f, f.puff) * (0.7f + 0.3f * Mathf.Sin(clock * 24f)));
        }

        Vector3 Palm(ArtHand h) => root.InverseTransformPoint(h.position) + Vector3.up * 0.035f;

        // ---- the heron ----

        Transform heron, heronNeck, heronHead, heronLeft, heronRight, wingLeft, wingRight;
        static readonly Vector2[] Pools = { W(-11.9f, 0.55f), W(15.6f, 0.5f) };
        int pool;
        float heronYaw = 60f, heronStrike = 7f, heronFly = -1f, heronStep, heronWary;
        Vector3 heronAt, heronFrom, heronWas;
        public Vector3 Heron => heronAt;
        public bool HeronFlies => heronFly >= 0f;

        static Vector3 InPool(int i) { float x = Pools[i].x, z = Shore(x) + Pools[i].y; return V(x, Beach(x, z), z); }

        IEnumerable<string> MakeHeron()
        {
            heron = Pivot(living, "Heron", Vector3.zero);
            heronAt = InPool(0);
            string Gray(Vector3 p) => p.y < 0.01f && p.z > 0.02f && Mathf.Abs(p.x) < 0.045f ? "rh-linen" : "rh-heron";
            Later("Body", V(0f, 0.56f, 0f), m =>
            {
                new ArtHide()
                    .Ball(V(0f, 0.020f, -0.030f), V(0.086f, 0.084f, 0.165f), 0.05f)
                    .Ball(V(0f, 0.052f, 0.105f), V(0.066f, 0.072f, 0.085f), 0.06f)
                    .Limb(V(0f, 0.082f, 0.130f), V(0f, 0.128f, 0.205f), 0.046f, 0.031f, 0.04f)
                    .Limb(V(0f, -0.005f, -0.150f), V(0f, -0.040f, -0.290f), 0.046f, 0.014f, 0.05f)
                    .Balls(V(0.035f, -0.045f, -0.020f), V(0.024f, 0.050f, 0.030f), 0.03f)
                    .Skin(m, 0.0155f, Gray).Fur(m, 1100, 0.085f, 0.020f, 76, Gray, p => V(p.x * 2f, -0.25f, -1f), null, 0.08f);
                // The long plumes on its breast.
                for (var k = 0; k < 18; k++) m.Limb("rh-linen", V((k - 8.5f) * 0.005f, 0.085f, 0.200f), V((k - 8.5f) * 0.008f, -0.06f - 0.05f * Hash(k, 1, 76), 0.175f + 0.02f * Hash(k, 2, 76)), 0.0050f, 0.0012f, V(0f, 0f, 0.025f), 5);
            }, heron);
            yield return "heron";
            heronNeck = Pivot(heron, "Neck", V(0f, 0.67f, 0.19f));
            // White, with a broken dark line down the front.
            string Streak(Vector3 p) => p.y > 0.05f && Mathf.Abs(Mathf.Abs(p.x) - 0.007f) < 0.004f && Mathf.Sin(p.y * 190f) > -0.2f && p.z > 0.02f + 0.03f * Mathf.Cos((p.y - 0.10f) * 17f) ? "rh-iron" : "rh-linen";
            Later("Neck", Vector3.zero, m =>
            {
                Vector3[] s = { V(0f, -0.025f, -0.015f), V(0f, 0.045f, 0.040f), V(0f, 0.110f, 0.056f), V(0f, 0.180f, 0.038f), V(0f, 0.250f, 0.008f), V(0f, 0.310f, 0.008f), V(0f, 0.365f, 0.032f) };
                var neck = new ArtHide();
                for (var k = 0; k < 6; k++) neck.Limb(s[k], s[k + 1], 0.033f - 0.0028f * k, 0.0302f - 0.0028f * k, 0.02f);
                neck.Skin(m, 0.0105f, Streak).Fur(m, 620, 0.042f, 0.0075f, 77, Streak, p => V(p.x, -1f, 0f), null, 0.07f);
            }, heronNeck);
            heronHead = Pivot(heronNeck, "Head", V(0f, 0.37f, 0.035f));
            string Capped(Vector3 p) => p.y > 0.0125f && p.z < 0.045f && Mathf.Abs(p.x) > 0.006f ? "rh-iron" : "rh-linen";
            Later("Head", Vector3.zero, m =>
            {
                var skull = new ArtHide().Limb(V(0f, -0.020f, -0.010f), V(0f, 0.002f, 0.004f), 0.0165f, 0.0180f, 0.01f)
                    .Ball(V(0f, 0.004f, 0.014f), V(0.0195f, 0.0205f, 0.036f), 0.015f).Limb(V(0f, 0.002f, 0.030f), V(0f, -0.002f, 0.062f), 0.0165f, 0.0100f, 0.015f);
                var eye = skull.Eyes(V(0f, 0.005f, 0.030f), V(1f, 0.08f, 0.28f), 0.0062f);
                skull.Skin(m, 0.0065f, Capped).Fur(m, 300, 0.024f, 0.0048f, 78, Capped, p => V(p.x, -0.2f, -1f), null, 0.07f);
                m.Limb("rh-gold", V(0f, 0f, 0.050f), V(0f, -0.012f, 0.185f), 0.011f, 0.0015f, Vector3.zero, 8);
                for (var side = -1; side <= 1; side += 2)
                {
                    m.Eye(side > 0 ? eye : eye.Other, "rh-iron", "rh-gold", "rh-linen", "rh-linen", Vector2.one * 0.44f, ArtMesh.Lids.Bird);
                    // The black plume over each eye that hangs behind the head.
                    m.Limb("rh-iron", V(side * 0.015f, 0.018f, 0.030f), V(side * 0.010f, 0.012f, -0.13f), 0.0068f, 0.0016f, V(0f, 0.012f, 0f), 6);
                }
            }, heronHead);
            Transform Leg(float side)
            {
                var hip = Pivot(heron, "Leg", V(side * 0.035f, 0.53f, -0.02f));
                Made("Leg", Vector3.zero, m =>
                {
                    m.Limb("rh-reed", Vector3.zero, V(0f, -0.25f, -0.03f), 0.014f, 0.0085f, Vector3.zero, 7);
                    m.Limb("rh-reed", V(0f, -0.25f, -0.03f), V(0f, -0.52f, 0f), 0.0088f, 0.0068f, Vector3.zero, 7);
                    for (var k = -1; k <= 1; k++) m.Limb("rh-reed", V(0f, -0.52f, 0f), V(k * 0.035f, -0.53f, 0.07f), 0.005f, 0.002f, Vector3.zero, 5);
                }, hip);
                return hip;
            }
            heronLeft = Leg(-1f);
            yield return "heron";
            heronRight = Leg(1f);
            yield return "heron";
            Transform Wing(float side)
            {
                var p = Pivot(heron, "Wing", V(side * 0.07f, 0.66f, 0.06f));
                Made("Wing", Vector3.zero, m =>
                {
                    // Long feathers along an arm, darker toward the tip.
                    m.Limb("rh-heron", Vector3.zero, V(side * 0.46f, 0.02f, 0.05f), 0.030f, 0.014f, Vector3.zero, 7);
                    for (var k = 0; k < 19; k++)
                    {
                        float t = k / 18f, longer = Mathf.Lerp(0.24f, 0.34f, t);
                        var root_ = V(side * (0.02f + 0.50f * t), 0.01f, 0.05f * t);
                        var out_ = Vector3.Slerp(Vector3.back, V(side * 0.95f, 0f, -0.25f).normalized, Mathf.Pow(t, 1.8f));
                        var over = Vector3.Cross(Vector3.up, out_).normalized;
                        m.Tone = new Vector4((Hash(k, 3, 78) - 0.5f) * 0.3f, 0f, 0f, 0f);
                        m.Grid(t > 0.62f ? "rh-iron" : "rh-heron", 2, 3, (u, v) => root_ + out_ * (v * longer) + over * ((u - 0.5f) * 0.062f * Mathf.Sin(Mathf.Lerp(0.8f, 2.8f, v))) + Vector3.up * (0.004f * (k % 2) + 0.012f * Mathf.Sin(u * 3.14f)), (u, v) => new Vector2(v * longer + k, u * 0.06f), q => Vector3.up);
                    }
                    m.Tone = Vector4.zero;
                }, p);
                return p;
            }
            wingLeft = Wing(-1f);
            yield return "heron";
            wingRight = Wing(1f);
            yield return "heron";
        }

        void Wade(ArtContext ctx, bool there)
        {
            var dt = ctx.deltaTime;
            var d = V(feet.x - heronAt.x, 0f, feet.z - heronAt.z);
            float open = 0f, beat = 0f, neckX = 0f, headX = 0f, legs = 0f;
            if (heronFly >= 0f)
            {
                // Out over the river in a wide turn, and down at the other reeds.
                heronFly += dt / 15f;
                var k = Mathf.Clamp01(heronFly);
                Vector3 a = heronFrom, d_ = InPool(pool), b = a + V((d_.x - a.x) * 0.05f, 7f, 38f), c = d_ + V((a.x - d_.x) * 0.05f, 7f, 38f);
                float t = Mathf.SmoothStep(0f, 1f, k) * 0.6f + k * 0.4f, u = 1f - t;
                heronAt = u * u * u * a + 3f * u * u * t * b + 3f * u * t * t * c + t * t * t * d_;
                var way = heronAt - heronWas;
                if (way.sqrMagnitude > 1e-8f)
                {
                    var bank = Mathf.DeltaAngle(heronYaw, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg);
                    heronYaw += bank * (1f - Mathf.Exp(-dt * 3f));
                    heron.localRotation = Quaternion.Euler(0f, heronYaw, Mathf.Clamp(-bank, -25f, 25f));
                }
                open = Smooth(0f, 0.04f, k) * Smooth(1f, 0.965f, k);
                beat = Mathf.Sin(heronFly * 15f * 7.5f);
                neckX = -52f * open;
                headX = 60f * open;
                legs = 82f * open;
                if (ctx.play != null && there && Mathf.Repeat(heronFly * 15f * 7.5f, 6.2832f) < dt * 7.5f && (heronAt - feet).sqrMagnitude < 900f)
                {
                    var w = Clip("coat-" + chance.Next(4));
                    if (w != null) ctx.play(w, heron.position, 0.6f, 0.5f, 2.5f);
                }
                if (k >= 1f)
                {
                    heronFly = -1f;
                    Ring(V(heronAt.x, Water, heronAt.z), 0.7f);
                    heronStrike = 6f;
                }
            }
            else
            {
                heronWary = Smooth(8f, 4.5f, d.magnitude);
                if (there && (d.magnitude < 3.4f || d.magnitude < 5f && walk != null && walk.Speed > 1.1f))
                {
                    heronFrom = heronAt;
                    pool = 1 - pool;
                    heronFly = 0f;
                    Ring(V(heronAt.x, Water, heronAt.z), 1f);
                    Splash(heronAt, 0.5f, 0.9f);
                }
                // One slow step and a long wait; then the neck goes like a spring.
                heronStrike -= dt * (1f - 0.8f * heronWary);
                var s = heronStrike < 0.55f && heronStrike > 0f ? Mathf.Sin((0.55f - heronStrike) / 0.55f * Mathf.PI) : 0f;
                neckX = 14f * Mathf.Sin(clock * 0.23f) + 96f * Mathf.Pow(s, 0.6f) - 10f * heronWary;
                headX = 12f - 6f * s + 6f * Mathf.Sin(clock * 0.31f);
                if (heronStrike > 0.24f && heronStrike - dt <= 0.28f && s > 0.9f)
                {
                    var tip = V(heronAt.x, Water, heronAt.z) + Quaternion.Euler(0f, heronYaw, 0f) * V(0f, 0f, 0.55f);
                    Ring(tip, 0.8f);
                    Splash(tip, 0.25f, 1.3f);
                }
                if (heronStrike <= 0f) heronStrike = Chance(9f, 18f);
                var step = Mathf.PerlinNoise(clock * 0.11f, 8f) > 0.56f && heronWary < 0.2f ? 1f : 0f;
                heronStep += dt * step * 1.6f;
                var home = InPool(pool);
                var goal = home + V(0.9f * Mathf.Sin(heronStep * 0.13f), 0f, 0.12f * Mathf.Sin(heronStep * 0.31f));
                goal.y = Beach(goal.x, goal.z);
                heronAt = Vector3.MoveTowards(heronAt, goal, dt * 0.10f);
                var look = heronWary > 0.3f ? Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg : (pool == 0 ? 60f : -55f) + 30f * Mathf.Sin(clock * 0.07f);
                heronYaw = Mathf.LerpAngle(heronYaw, look, 1f - Mathf.Exp(-dt * 0.8f));
                heron.localRotation = Quaternion.Euler(0f, heronYaw, 0f);
                legs = 0f;
            }
            heronWas = heronAt;
            heron.localPosition = heronAt;
            heronNeck.localRotation = Quaternion.Euler(neckX, 0f, 0f);
            heronHead.localRotation = Quaternion.Euler(headX, 0f, 0f);
            heronLeft.localRotation = Quaternion.Euler(legs + (heronFly < 0f ? 14f * Mathf.Sin(heronStep * 2f) : 0f), 0f, 0f);
            heronRight.localRotation = Quaternion.Euler(legs - (heronFly < 0f ? 14f * Mathf.Sin(heronStep * 2f) : 0f), 0f, 0f);
            foreach (var side in new[] { -1f, 1f })
            {
                var w = side < 0f ? wingLeft : wingRight;
                // Shut, a wing lies back along the body.
                w.localRotation = Quaternion.Slerp(Quaternion.Euler(12f, side * 84f, 0f) * Quaternion.Euler(side * 0f, 0f, side * 62f), Quaternion.Euler(0f, 0f, side * (8f + 34f * beat)), open);
                w.localScale = Vector3.one * Mathf.Lerp(0.72f, 1.25f, open);
            }
        }

        // ---- fish ----

        sealed class Fish { public Transform at, tail; public Vector3 from, to; public float jump = -1f, wait, seed; }
        readonly List<Fish> fish = new List<Fish>();
        float dipped, dipRing, nibble;
        public float Dipped => dipped;
        public Vector3 FishAt(int i) => root.InverseTransformPoint(fish[i].at.position);

        void MakeFish(int i)
        {
            var f = new Fish { seed = i * 2.09f, wait = 9f + 37f * i, at = Pivot(living, "Fish", V(0f, Water - 1f, 30f)) };
            Made("Fish", Vector3.zero, m =>
            {
                Vector3[] line = { V(0f, 0f, -0.10f), V(0f, 0f, -0.06f), V(0f, 0.004f, 0.01f), V(0f, 0.002f, 0.07f), V(0f, 0f, 0.105f) };
                m.Loft("rh-fish", line, new[] { W(0.005f, 0.011f), W(0.013f, 0.024f), W(0.022f, 0.038f), W(0.017f, 0.028f), W(0.004f, 0.006f) }, Vector3.forward, 14, 4);
                m.Sheet("rh-dabblue", V(0f, 0.036f, 0.035f), V(0f, 0.066f, 0.005f), V(0f, 0.050f, -0.030f), V(0f, 0.028f, -0.035f));
                for (var side = -1; side <= 1; side += 2) { m.Ball("rh-gold", V(side * 0.0135f, 0.008f, 0.080f), Vector3.one * 0.0052f, 0, 0f, false, 5, 8); m.Ball("rh-iron", V(side * 0.0170f, 0.008f, 0.081f), Vector3.one * 0.0028f, 0, 0f, false, 4, 6); }
            }, f.at);
            f.tail = Pivot(f.at, "Tail", V(0f, 0f, -0.10f));
            Made("Tail", Vector3.zero, m => { m.Sheet("rh-dabblue", V(0f, 0.004f, 0f), V(0f, 0.044f, -0.055f), V(0f, 0.012f, -0.040f), V(0f, -0.002f, 0f)); m.Sheet("rh-dabblue", V(0f, -0.004f, 0f), V(0f, -0.044f, -0.055f), V(0f, -0.012f, -0.040f), V(0f, 0.002f, 0f)); }, f.tail);
            f.at.gameObject.SetActive(false);
            fish.Add(f);
        }

        /// They leap for flies out on the river. To a hand held low over the water, or in it, they come up and circle.
        void Swim(ArtContext ctx, bool there)
        {
            var dt = ctx.deltaTime;
            var over = Vector3.zero;
            var which = -1;
            for (var h = 0; there && h < 2; h++)
            {
                var hand = h == 0 ? ctx.left : ctx.right;
                var p = hand.tracked ? root.InverseTransformPoint(hand.position) : Vector3.up * 9f;
                if (p.y > Water + 0.38f || p.y < Water - 0.6f || !Wet(p) || hand.grip > 0.55f) continue;
                over = p;
                which = h;
            }
            dipped = Mathf.MoveTowards(dipped, which >= 0 ? 1f : 0f, dt * (which >= 0 ? 0.28f : 0.9f));
            if (which >= 0)
            {
                dipRing -= dt * (over.y < Water + 0.05f ? 2.4f : 1f);
                if (dipRing < 0f)
                {
                    dipRing = 1.6f;
                    Ring(over, over.y < Water + 0.05f ? 0.8f : 0.35f);
                    if (over.y < Water + 0.05f) { Splash(over, 0.3f, 1.15f); ctx.feel?.Invoke(which, 0.22f, 0.10f); }
                }
                nibble -= dt;
                if (dipped > 0.95f && nibble < 0f)
                {
                    nibble = Chance(0.5f, 1.4f);
                    ctx.feel?.Invoke(which, 0.28f, 0.015f);
                }
            }
            for (var i = 0; i < fish.Count; i++)
            {
                var f = fish[i];
                f.tail.localRotation = Quaternion.Euler(0f, 26f * Mathf.Sin(clock * 11f + f.seed), 0f);
                if (which >= 0 && dipped > 0.2f)
                {
                    // Around the hand, nearer as it stays, with their backs out of the water.
                    float r = Mathf.Lerp(1.1f, 0.17f, Smooth(0.2f, 1f, dipped)), a = clock * Mathf.Lerp(0.8f, 1.7f, dipped) + f.seed;
                    var p = V(over.x + Mathf.Cos(a) * r, Water - 0.012f + 0.010f * Mathf.Sin(clock * 2.3f + f.seed), over.z + Mathf.Sin(a) * r);
                    if (!f.at.gameObject.activeSelf) f.at.gameObject.SetActive(true);
                    f.jump = -1f;
                    f.wait = 4f + 3f * i;
                    f.at.localPosition = p;
                    f.at.localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
                    continue;
                }
                if (f.jump >= 0f)
                {
                    f.jump += dt / 0.85f;
                    var k = Mathf.Clamp01(f.jump);
                    f.at.localPosition = Vector3.Lerp(f.from, f.to, k) + Vector3.up * (4f * 0.55f * k * (1f - k) - 0.06f);
                    f.at.localRotation = Quaternion.LookRotation(f.to - f.from + Vector3.up * (2.2f * (1f - 2f * k)));
                    if (k < 1f) continue;
                    Ring(f.to, 1f);
                    var c = Clip("flop-" + chance.Next(3));
                    if (c != null) say?.Invoke(c, root.TransformPoint(f.to), 0.8f, Chance(0.88f, 1.08f), 3f);
                    f.jump = -1f;
                    // Now and then, and never evenly: it is a quiet night.
                    f.wait = Chance(60f, 150f);
                }
                if (f.at.gameObject.activeSelf) f.at.gameObject.SetActive(false);
                f.wait -= dt;
                if (f.wait > 0f) continue;
                // Somewhere the person is likely to see it.
                float turn = Mathf.Atan2(gaze.x, Mathf.Max(gaze.z, 0.2f)) + Chance(-0.45f, 0.45f), far_ = Chance(9f, 22f);
                f.from = V(feet.x + Mathf.Sin(turn) * far_, Water, feet.z + Mathf.Cos(turn) * far_);
                if (f.from.z < Shore(f.from.x) + 3.5f) f.from.z = Shore(f.from.x) + 3.5f;
                f.to = f.from + V(chance.Next(2) == 0 ? -0.9f : 0.9f, 0f, Chance(-0.3f, 0.3f));
                f.wait = 3f;
                if (!Wet(f.from) || !Wet(f.to)) continue;
                f.jump = 0f;
                f.at.gameObject.SetActive(true);
                Ring(f.from, 0.7f);
            }
        }

        // ---- the Great Bear ----

        readonly List<Transform> stars = new List<Transform>();
        readonly List<GameObject>[] threads = { new List<GameObject>(), new List<GameObject>() };
        readonly float[] bear = new float[2];
        /// For a test: how far each Bear has come out under a gaze, his and the true one.
        public float Bear(int i) => bear[i];
        public Vector3 BearAt(int i) => Painter + sown[i * 7 + 3].way * 100f;

        void MakeThread(int which, int k)
        {
            // Handle, then the bowl, and closed again at its near corner.
            var order = new[] { 0, 1, 2, 3, 4, 5, 6, 3 };
            int a = which * 7 + order[k], b = which * 7 + order[k + 1];
            Vector3 u = sown[a].way, w = sown[b].way;
            var go = Made("Thread", Painter, m =>
            {
                var span = Vector3.Angle(u, w) * Mathf.Deg2Rad;
                var many = Mathf.Max(3, Mathf.RoundToInt(span / 0.012f));
                for (var q = 0; q < many; q++)
                {
                    var t = Mathf.Lerp(0.16f, 0.84f, (q + 0.5f) / many);
                    var way = Vector3.Slerp(u, w, t);
                    var run = Vector3.ProjectOnPlane(w - u, way).normalized;
                    var side = Vector3.Cross(way, run);
                    var far_ = Mathf.Lerp(sown[a].far, sown[b].far, t);
                    m.Grid("rh-raypale", 3, 1, (p, v) => way * far_ + run * ((p - 0.5f) * 0.0085f * far_) + side * ((v - 0.5f) * 0.0022f * far_ * Mathf.Sin(Mathf.Lerp(0.5f, 2.64f, p))), (p, v) => new Vector2(p + q, v), n => -way, (p, v) => new Vector4(0f, 0f, 1f, 0f));
                }
            });
            go.SetActive(false);
            threads[which].Add(go);
        }

        void Shine(float dt)
        {
            for (var n = 0; n < 2; n++)
            {
                var near = 0f;
                for (var i = 0; i < 7; i++) near = Mathf.Max(near, Vector3.Dot(gaze, sown[n * 7 + i].way));
                var seen = near > 0.996f && settled > 0.8f;
                bear[n] = Mathf.MoveTowards(bear[n], seen ? 1f : 0f, dt * (seen ? 0.42f : 0.16f));
                for (var k = 0; k < threads[n].Count; k++)
                {
                    var on = bear[n] > (k + 1f) / 8f;
                    if (threads[n][k].activeSelf != on) threads[n][k].SetActive(on);
                }
            }
            for (var i = 0; i < stars.Count; i++)
            {
                var s = sown[i];
                var size = s.wide * s.far * (1f + 0.06f * Mathf.Sin(clock * (0.5f + 0.13f * (i % 7)) + i));
                if (i < 14)
                {
                    var b = bear[i / 7];
                    size *= 1f + (i < 7 ? 0.28f : 0.9f) * b + 0.07f * b * Mathf.Sin(clock * 2.1f + i * 1.7f);
                }
                stars[i].localScale = Vector3.one * size;
                stars[i].localRotation = Quaternion.LookRotation(s.way) * Quaternion.Euler(0f, 0f, 6f * Mathf.Sin(clock * 0.15f + i));
            }
        }

        // ---- everything, one at each step ----

        public override bool Follow(string element, out Vector3 at)
        {
            at = default;
            if (!here) return false;
            if (element == "lovers") at = Couple + Vector3.up * 1.35f;
            else if (element == "heron") at = heronAt + Vector3.up * 0.7f;
            else if (element == "frogs") at = NearestFrog() + Vector3.up * 0.06f;
            else if (element == "at afloat") at = Spot + Vector3.up * 0.04f;
            // The one that stays: a name must not hang beside whoever rides in the other.
            else if (element == "boats" && Afloat) at = boats[1].place + Vector3.up * 0.6f;
            else return false;
            return true;
        }

        Vector3 NearestFrog()
        {
            var best = frogs[0].home;
            var near = float.MaxValue;
            foreach (var f in frogs)
            {
                if (f.sunk || (f.where - feet).sqrMagnitude >= near) continue;
                near = (f.where - feet).sqrMagnitude;
                best = f.where;
            }
            return best;
        }

        protected override IEnumerable<string> Live(ArtScene s)
        {
            MakePair();
            yield return "couple";
            MakeBoat(0, HomePlace, HomeYaw, 5.6f, 1.75f, new[] { -0.10f }, 3.7f);
            MakeBoat(1, V(3.0f, Water + 0.05f, 23.7f), -3f, 8.8f, 2.1f, new[] { -2.85f, 0.10f }, 4.0f);
            Moor(0, V(-2.6f, 0.62f, -0.2f), V(-1.9f, 0f, 15.6f));
            Moor(1, V(4.1f, 0.66f, -0.2f), V(6.4f, 0f, 17.0f));
            Brighten();
            ReadyBoat();
            yield return "boats";
            foreach (var one in MakeHeron()) yield return one;
            for (var i = 0; i < 5; i++) { MakeFrog(i); yield return "frog"; }
            for (var i = 0; i < 3; i++) MakeFish(i);
            yield return "fish";
            for (var i = 0; i < sown.Count; i++)
            {
                int k = i, kind = sown[i].kind;
                var wide = sown[i].wide;
                var at = Pivot(living, "Star", Painter + sown[i].way * sown[i].far);
                Made("Star", Vector3.zero, m => Burst(m, k, kind, wide), at);
                stars.Add(at);
                if (i % 5 == 4) yield return "stars";
            }
            for (var n = 0; n < 2; n++) for (var k = 0; k < 7; k++) MakeThread(n, k);
            yield return "threads";
            loose = new ArtLoose(at =>
            {
                var p = root.InverseTransformPoint(at);
                return root.TransformPoint(V(p.x, Ground(p.x, p.z), p.z)).y;
            });
            for (var i = 0; i < 8; i++) MakeStone(i);
            loose.Taken = (thing, hand) => { thing.body.angularVelocity = Vector3.zero; feel?.Invoke(hand, 0.4f, 0.05f); };
            loose.Knocked = (thing, at, hard) =>
            {
                var p = root.InverseTransformPoint(at);
                if (p.y < Water + 0.08f && Wet(p)) return;
                var c = Clip("tap-" + chance.Next(2));
                if (c != null) say?.Invoke(c, at, Mathf.Clamp01(hard * 0.12f), 1.5f, 0.9f);
            };
            yield return "stones";
        }

        System.Action<int, float, float> feel;
        System.Action<AudioClip, Vector3, float, float, float> say;

        protected override IEnumerable<System.Action> First(ArtContext none, Vector3 head)
        {
            yield return () => See(head);
            yield return () => Amble(0f);
            yield return () => Rock(none, false);
            yield return () => Fling(none, false);
            yield return () => { foreach (var f in frogs) Hop(f, none, false); };
            yield return () => Wade(none, false);
            yield return () => Swim(none, false);
            yield return () => Shine(0f);
        }

        protected override void Moment(ArtContext ctx, bool there, Vector3 head)
        {
            feel = ctx.feel;
            say = ctx.play;
            var dt = ctx.deltaTime;
            See(head);
            if (there) Rustle(ctx);
            Amble(dt);
            Rock(ctx, there);
            Lap(dt);
            Row(ctx, there, dt);
            Fling(ctx, there);
            foreach (var f in frogs) Hop(f, ctx, there);
            Wade(ctx, there);
            Swim(ctx, there);
            Shine(dt);
            touch.Taken = stones.Exists(o => o.thing.Held) || frogs.Exists(o => o.hand >= 0) || oars.Exists(o => o.hand >= 0);
            Blob(0, Couple + Vector3.up * 0.2f, 0.42f);
            Blob(1, heronAt, heronFly >= 0f ? 0f : 0.10f);
            if (there) Hear(ctx);
        }

        protected override void Gone()
        {
            pair = null;
            LeaveBoat();
            boats.Clear();
            lines.Clear();
            stones.Clear();
            frogs.Clear();
            fish.Clear();
            stars.Clear();
            foreach (var t in threads) t.Clear();
            inWay.Clear();
            bear[0] = bear[1] = dipped = 0f;
            heronFly = -1f;
            pool = 0;
            feel = null;
            say = null;
            Shader.SetGlobalVectorArray("_RhoneRing", new Vector4[8]);
        }

        // ---- what is heard ----

        protected override IEnumerable<string> Voices()
        {
            foreach (var one in new[] { "air", "crickets", "lake", "frogs", "cafe-music", "tap-0", "tap-1", "frog-0", "frog-1", "frog-2", "dip-0", "dip-1", "dip-2", "oar-0", "oar-1", "oar-2", "flop-0", "flop-1", "flop-2" }) yield return one;
            foreach (var one in new[] { "coat-0", "coat-1", "coat-2", "coat-3" }) yield return one;
            for (var i = 0; i < 8; i++) foreach (var one in new[] { "path-", "stone-" }) yield return one + i;
        }

        AudioSource wind, night, lap, chorus, town;
        bool listening;

        /// The edge of the river nearest to the person: that is where it is heard.
        Vector3 Brink()
        {
            // Out in the boat it is right there, along her side.
            if (Afloat && boatOut) return V(spot.x + 0.9f, Water, spot.y + 0.5f);
            var best = V(feet.x, Water, Shore(feet.x));
            var near = (best - feet).sqrMagnitude;
            for (var k = -8; k <= 8; k++)
            {
                var x = feet.x + k * 0.8f;
                var p = V(x, Water, Shore(x));
                if ((p - feet).sqrMagnitude >= near || Inland(p.x, p.z + 0.1f, out _) >= 0f) continue;
                near = (p - feet).sqrMagnitude;
                best = p;
            }
            for (var i = 5; i < 12; i++)
            {
                Vector2 a = Bank[i], d = Bank[i + 1] - a, me = W(feet.x, feet.z);
                var on = a + d * Mathf.Clamp01(Vector2.Dot(me - a, d) / d.sqrMagnitude);
                var p = V(on.x, Water, on.y);
                if ((p - feet).sqrMagnitude >= near) continue;
                near = (p - feet).sqrMagnitude;
                best = p;
            }
            return best;
        }

        void Hear(ArtContext ctx)
        {
            if (ctx.loop == null || ctx.play == null) return;
            var dt = ctx.deltaTime;
            if (!listening)
            {
                listening = true;
                wind = Begin(ctx, "air", null, 0f);
                night = Begin(ctx, "crickets", V(6f, 0.4f, -16f), 6f);
                lap = Begin(ctx, "lake", Brink(), 2.4f);
                chorus = Begin(ctx, "frogs", V(17f, Water + 0.1f, 8f), 5f);
                town = Begin(ctx, "cafe-music", V(-36f, 2f, 44f), 6f);
                Shod(Clips("stone", 8), Clips("path", 8));
            }
            if (lap != null) lap.transform.localPosition = Vector3.Lerp(lap.transform.localPosition, Brink(), 1f - Mathf.Exp(-dt * 2.5f));
            var under = ctx.reading ? 0.45f : 1f;
            // Down on the bank the grass is all around; up on the quay it lies below. The crickets fall quiet while it blows.
            var blows = Blowing(ctx, under * (feet.y < -1.5f ? 1f : 0.45f));
            Lean(wind, (0.15f * ArtBreeze.Calm + 0.08f * blows) * under, 2f, dt);
            // The river lies as still as a lake: small waves against the bank, and quiet between them.
            Lean(night, 0.24f * (1f - 0.7f * blows) * under, 2f, dt);
            // Water against a hull belongs to the boat once she is out: on the bank there is only a breath of it, near the edge.
            Lean(lap, (Afloat && boatOut ? 0.8f : 0.16f) * under, 2f, dt);
            Lean(chorus, 0.22f * under, 2.5f, dt);
            Lean(town, 0.30f * under, 3f, dt);
            Step(ctx);
        }

        protected override void Hushed()
        {
            wind = night = lap = chorus = town = null;
            listening = false;
        }
    }
}
