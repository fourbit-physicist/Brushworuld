using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Art
{
    /// Who is up at this hour. The landlord in white watches his room. Three sleep where they sit, and two have a corner to
    /// themselves. The billiard table is for playing: three balls and no pockets, as they play it in France. A lamp goes down
    /// when a hand touches it, and comes up again. The mouse is ours.
    public sealed partial class NightCafe
    {
        // ---- the billiard table ----

        static readonly Vector3 BilliardAt = new Vector3(1.70f, 0f, 3.50f);
        const float BilliardYaw = -12f, Cloth = 0.80f, HalfWide = 0.62f, HalfLong = 1.24f, PlayWide = 0.4925f, PlayLong = 1.1125f, Round = 0.031f;
        static readonly Quaternion Turned_ = Quaternion.Euler(0f, BilliardYaw, 0f);
        static Vector3 OnCloth(Vector3 at) => Quaternion.Inverse(Turned_) * (at - BilliardAt);

        sealed class Rolling { public Transform at; public Vector2 where, speed; public float wait; }
        readonly List<Rolling> balls = new List<Rolling>();
        static readonly Vector3[] Spots = { new Vector3(1.73f, 0f, 2.72f), new Vector3(1.86f, 0f, 2.84f), new Vector3(1.82f, 0f, 2.66f) };
        ArtLoose.Thing cue;
        const float CueTip = 0.74f, CueHold = -0.48f;
        Vector3 tipWas;
        bool tipKnown;
        int played = -1, met;
        float clicked;

        /// For a test: the balls, the cue, and how often one ball has touched both others.
        public int Caroms { get; private set; }
        public ArtLoose.Thing Cue => cue;
        public Vector3 Ball(int i) => root.TransformPoint(BilliardAt + Turned_ * V(balls[i].where.x, Cloth + Round, balls[i].where.y));
        public float BallSpeed(int i) => balls[i].speed.magnitude;
        public Vector3 Tip => cue.body.transform.TransformPoint(V(0f, 0f, CueTip));
        public static bool OnTable(Vector3 at) { var p = OnCloth(at); return Mathf.Abs(p.x) <= PlayWide - Round + 0.001f && Mathf.Abs(p.z) <= PlayLong - Round + 0.001f; }

        void MakeBalls()
        {
            for (var i = 0; i < 3; i++)
            {
                var n = i;
                var on = OnCloth(Spots[i]);
                var b = new Rolling { where = new Vector2(on.x, on.z), at = Pivot(living, "Ball", BilliardAt + Turned_ * V(on.x, Cloth + Round, on.z)) };
                Made("Ball", Vector3.zero, m =>
                {
                    m.Own = Glowing;
                    m.Ball(n == 2 ? "nc-scarlet" : "nc-ivory", Vector3.zero, Vector3.one * Round, 0, 0f, false, 11, 18, new Vector2(0.3f, 0.15f));
                    // One worn spot, so that the eye can see it roll.
                    m.Ball(n == 2 ? "nc-rose" : "nc-gold", V(0f, 0.0045f, 0f), Vector3.one * (Round - 0.0035f), 0, 0f, false, 7, 10);
                }, b.at);
                balls.Add(b);
            }
        }

        void Strike(int i, Vector2 way, float speed)
        {
            balls[i].speed = way.normalized * Mathf.Min(speed, 4.2f);
            balls[i].wait = 0.3f;
            played = i;
            met = 0;
        }

        void Knock(ArtContext ctx, string name, Vector2 at, float hard)
        {
            if (ctx.play == null || clicked > 0f && hard < 0.6f) return;
            clicked = 0.05f;
            var c = Clip((name == "ball" ? "ball-" : "cushion-") + chance.Next(3));
            if (c != null) ctx.play(c, root.TransformPoint(BilliardAt + Turned_ * V(at.x, Cloth + Round, at.y)), Mathf.Clamp(hard * 0.35f, 0.05f, 0.8f), Chance(0.96f, 1.05f), 0.8f);
        }

        float gripped;

        void Play(ArtContext ctx, bool there)
        {
            var dt = ctx.deltaTime;
            clicked -= dt;
            if (dt <= 0f) { Lie(0f); return; }
            Vector3 Local(Vector3 world) => OnCloth(root.InverseTransformPoint(world));
            if (cue != null && cue.Held)
            {
                Aim(ctx);
                var tip = Local(Tip);
                // Taking it up off the cloth plays no ball.
                gripped += dt;
                if (tipKnown && gripped > 0.6f)
                {
                    var went = (tip - tipWas) / dt;
                    for (var i = 0; i < balls.Count; i++)
                    {
                        var b = balls[i];
                        var middle = V(b.where.x, Cloth + Round, b.where.y);
                        // The tip may cross a ball between two moments.
                        var run = tip - tipWas;
                        var near = tipWas + run * Mathf.Clamp01(Vector3.Dot(middle - tipWas, run) / Mathf.Max(run.sqrMagnitude, 1e-8f));
                        if (b.wait > 0f || (near - middle).magnitude > Round + 0.012f) continue;
                        var push = new Vector2(went.x, went.z);
                        if (push.magnitude < 0.12f || Vector2.Dot(push, b.where - new Vector2(tipWas.x, tipWas.z)) <= 0f) continue;
                        Strike(i, push, push.magnitude * 1.5f);
                        ctx.feel?.Invoke(cue.hand, Mathf.Clamp(push.magnitude * 0.3f, 0.2f, 0.8f), 0.03f);
                        Knock(ctx, "ball", b.where, push.magnitude * 0.7f);
                    }
                }
                tipWas = tip;
                tipKnown = true;
            }
            else { tipKnown = false; gripped = 0f; }
            // A bare hand rolls them too.
            for (var h = 0; h < 2 && there; h++)
            {
                var hand = h == 0 ? ctx.left : ctx.right;
                if (!hand.tracked || cue != null && cue.hand == h) continue;
                var at = Local(hand.position);
                var push = Quaternion.Inverse(Turned_) * root.InverseTransformDirection(hand.velocity);
                for (var i = 0; i < balls.Count; i++)
                {
                    var b = balls[i];
                    if (b.wait > 0f || (at - V(b.where.x, Cloth + Round, b.where.y)).magnitude > Round + 0.06f) continue;
                    var way = new Vector2(push.x, push.z);
                    if (way.magnitude < 0.15f) continue;
                    Strike(i, way, way.magnitude * 1.1f);
                    ctx.feel?.Invoke(h, 0.2f, 0.03f);
                }
            }
            // On glass a finger on a ball sends it away from the person.
            if (ArtLevel.Flat && ctx.pointing && ctx.select)
                for (var i = 0; i < balls.Count; i++)
                {
                    var to = Ball(i) - ctx.pointerOrigin;
                    if (Vector3.Cross(ctx.pointerDirection.normalized, to).magnitude > 0.07f || to.magnitude > 4f) continue;
                    var away = Quaternion.Inverse(Turned_) * root.InverseTransformDirection(to);
                    Strike(i, new Vector2(away.x, away.z), 2.2f);
                    Knock(ctx, "ball", balls[i].where, 1f);
                    break;
                }
            var steps = Mathf.Clamp(Mathf.CeilToInt(dt * 240f), 1, 24);
            for (var k = 0; k < steps; k++) Roll(ctx, dt / steps);
            Lie(dt);
        }

        void Roll(ArtContext ctx, float dt)
        {
            const float Wide = PlayWide - Round, Long = PlayLong - Round;
            foreach (var b in balls)
            {
                b.wait -= dt;
                var fast = b.speed.magnitude;
                b.speed = fast < 0.004f ? Vector2.zero : b.speed * (Mathf.Max(0f, fast - (0.13f + 0.12f * fast) * dt) / fast);
                b.where += b.speed * dt;
                for (var axis = 0; axis < 2; axis++)
                {
                    var most = axis == 0 ? Wide : Long;
                    if (Mathf.Abs(b.where[axis]) <= most) continue;
                    var s = Mathf.Sign(b.where[axis]);
                    b.where[axis] = s * most;
                    if (b.speed[axis] * s <= 0f) continue;
                    Knock(ctx, "cushion", b.where, Mathf.Abs(b.speed[axis]) * 0.6f);
                    b.speed[axis] *= -0.78f;
                    b.speed[1 - axis] *= 0.95f;
                }
            }
            for (var i = 0; i < balls.Count; i++)
                for (var j = i + 1; j < balls.Count; j++)
                {
                    Rolling a = balls[i], b = balls[j];
                    var d = b.where - a.where;
                    var far = d.magnitude;
                    if (far >= 2f * Round) continue;
                    d = far > 1e-5f ? d / far : Vector2.right;
                    a.where -= d * (Round - far * 0.5f);
                    b.where += d * (Round - far * 0.5f);
                    var meet = Vector2.Dot(a.speed - b.speed, d);
                    if (meet <= 0f) continue;
                    a.speed -= d * (meet * 0.97f);
                    b.speed += d * (meet * 0.97f);
                    Knock(ctx, "ball", (a.where + b.where) * 0.5f, meet);
                    if (played != i && played != j) continue;
                    met |= 1 << (played == i ? j : i);
                    if (met != (7 & ~(1 << played))) continue;
                    // It has touched both others: that is a point, and the landlord has seen it.
                    met = 0;
                    played = -1;
                    Caroms++;
                    if (host != null) host.heed = 4.5f;
                }
        }

        /// For a test: the balls back where he painted them, and one sent off.
        public void Rack()
        {
            for (var i = 0; i < balls.Count; i++)
            {
                var on = OnCloth(Spots[i]);
                balls[i].where = new Vector2(on.x, on.z);
                balls[i].speed = Vector2.zero;
                balls[i].wait = 0f;
            }
            played = -1;
        }

        public void Shoot(int i, Vector3 way, float speed)
        {
            var on = Quaternion.Inverse(Turned_) * way;
            Strike(i, new Vector2(on.x, on.z), speed);
        }

        void Lie(float dt)
        {
            foreach (var b in balls)
            {
                b.at.localPosition = BilliardAt + Turned_ * V(b.where.x, Cloth + Round, b.where.y);
                var went = Turned_ * V(b.speed.x, 0f, b.speed.y) * dt;
                if (went.sqrMagnitude > 1e-12f) b.at.localRotation = Quaternion.AngleAxis(went.magnitude / Round * Mathf.Rad2Deg, Vector3.Cross(Vector3.up, went)) * b.at.localRotation;
            }
        }

        /// It points where the hand does. A second hand under the shaft steadies it, as a player's does on the cloth.
        void Aim(ArtContext ctx)
        {
            var hand = cue.hand == 0 ? ctx.left : ctx.right;
            var other = cue.hand == 0 ? ctx.right : ctx.left;
            cue.turn = Quaternion.Slerp(cue.turn, Quaternion.identity, 1f - Mathf.Exp(-ctx.deltaTime * 9f));
            if (cue.coming || !other.tracked) return;
            var along = other.position - hand.position;
            var far = along.magnitude;
            if (far < 0.35f || far > 1.2f || Vector3.Angle(hand.rotation * Vector3.forward, along) > 40f) return;
            var turn = Quaternion.LookRotation(along / far, hand.rotation * Vector3.up);
            cue.body.transform.SetPositionAndRotation(hand.position - turn * cue.handle, turn);
        }

        // ---- the lamps ----

        sealed class Gas { public Transform at, lit, low; public Transform[] rings; public ArtTouch.Soft glass; public float level = 1f, want = 1f, open; public bool held; }
        readonly List<Gas> gas = new List<Gas>();
        /// For a test: how high a lamp burns, 0 to 1, and where its glass is.
        public float Burns(int i) => gas[i].level;
        public Vector3 LampAt(int i) => root.TransformPoint(Lights[i]);

        const float LampReach = 7.5f;
        static readonly float[] Bright = { 1.25f, 0.95f, 0.90f, 0.95f };

        IEnumerable<string> MakeLamps()
        {
            for (var i = 0; i < Lights.Length; i++)
            {
                var n = i;
                var g = new Gas { at = Pivot(living, "Lamp", Lights[i]), rings = new Transform[4] };
                Made("Burner", Vector3.zero, m =>
                {
                    m.Own = Glowing;
                    m.Turned("nc-gold", V(0f, -0.21f, 0f), new[] { W(0.012f, 0f), W(0.05f, 0.03f), W(0.062f, 0.075f), W(0.04f, 0.115f), W(0.026f, 0.14f), W(0.036f, 0.155f) }, 18);
                }, g.at);
                void Glass(ArtMesh m, string shade, string flame, float tall)
                {
                    m.Own = Glowing;
                    if (n > 0)
                    {
                        // A bell of milk glass, and a chimney up through it.
                        m.Turned(shade, V(0f, 0.02f, 0f), new[] { W(0.175f, 0f), W(0.165f, 0.035f), W(0.115f, 0.095f), W(0.055f, 0.15f), W(0.035f, 0.19f), W(0.03f, 0.30f) }, 26);
                        m.Turned(shade, V(0f, 0.018f, 0f), new[] { W(0.17f, 0f), W(0.11f, 0.09f), W(0.03f, 0.15f) }, 26, true);
                        m.Ball(shade, V(0f, 0.365f, 0f), Vector3.one * 0.042f, 0, 0f, false, 7, 12);
                    }
                    m.Loft(flame, new[] { V(0f, -0.06f, 0f), V(0f, -0.06f + 0.35f * tall, 0f), V(0f, -0.06f + 0.7f * tall, 0f), V(0f, -0.06f + tall, 0f) }, new[] { W(0.012f, 0.012f), W(0.034f, 0.034f), W(0.024f, 0.024f), W(0.002f, 0.002f) }, Vector3.up, 12, 4);
                }
                g.lit = Pivot(g.at, "Lit", Vector3.zero);
                Made("Glass", Vector3.zero, m => Glass(m, "nc-shadelit", "nc-flame", 0.13f), g.lit);
                g.low = Pivot(g.at, "Low", Vector3.zero);
                Made("Glass", Vector3.zero, m => Glass(m, "nc-shadedim", "nc-ember", 0.035f), g.low);
                g.low.gameObject.SetActive(false);
                yield return "lamp";
                // Around each he laid ring after ring of short strokes. Each ring hangs at a depth of its own.
                for (var r = 0; r < g.rings.Length; r++)
                {
                    int ring = r, r_ = r;
                    g.rings[r] = Pivot(g.at, "Ring", Vector3.zero);
                    Made("Strokes", Vector3.zero, m =>
                    {
                        for (var c = 0; c < 2; c++)
                        {
                            var wide = 0.25f + 0.050f * (ring * 2 + c);
                            var many = Mathf.RoundToInt(wide * 92f);
                            for (var k = 0; k < many; k++)
                            {
                                float a = (k + 0.7f * Hash(k, ring * 2 + c, 80 + n)) / many * 6.2832f, span = Mathf.Lerp(0.065f, 0.125f, Hash(k, ring, 81 + n)) / wide, half = Mathf.Lerp(0.0075f, 0.0115f, Hash(k, r_, 86)), off = wide + 0.022f * (Hash(k, c, 82 + n) - 0.5f);
                                if (Hash(k, ring + c * 9, 83 + n) < 0.05f + 0.05f * ring) continue;
                                var pick = Hash(k, ring + c * 5, 84 + n);
                                var look = pick < 0.46f ? "nc-ray" : pick < 0.76f ? "nc-raygold" : "nc-raygreen";
                                m.Grid(look, 4, 1, (u, v) => { float q = a + (u - 0.5f) * span, o = off + (v - 0.5f) * 2f * half * Mathf.Sin(Mathf.Lerp(0.5f, 2.64f, u)); return V(Mathf.Cos(q) * o, Mathf.Sin(q) * o, -0.10f + 0.30f * wide * wide); },
                                    (u, v) => new Vector2(u * span * wide + k, v * 0.016f), p => Vector3.back, (u, v) => new Vector4((Hash(k, c, 85) - 0.5f) * 0.4f, 0f, 0f, 0f));
                            }
                        }
                    }, g.rings[r]);
                    yield return "lamplight";
                }
                g.glass = touch.Add("lamp", g.at, V(0f, -0.15f, 0f), V(0f, 0.15f, 0f), n == 0 ? 0.20f : 0.13f);
                lock (lamps) lamps.Add(new Lamp { at = Lights[i] - Vector3.up * 0.04f, color = Color.black, reach = LampReach + i * 0.01f });
                gas.Add(g);
            }
        }

        void Burn(ArtContext ctx, Vector3 head)
        {
            var dt = ctx.deltaTime;
            for (var i = 0; i < gas.Count; i++)
            {
                var g = gas[i];
                if (g.glass.Touched && !g.held)
                {
                    g.want = g.want > 0.5f ? 0.12f : 1f;
                    var c = Clip("tap-" + chance.Next(2));
                    if (c != null) ctx.play?.Invoke(c, g.at.position, 0.35f, Chance(0.95f, 1.05f), 0.6f);
                }
                g.held = g.glass.Touched;
                g.level = Mathf.MoveTowards(g.level, g.want, dt * 1.1f);
                var bright = g.level > 0.45f;
                if (g.lit.gameObject.activeSelf != bright) { g.lit.gameObject.SetActive(bright); g.low.gameObject.SetActive(!bright); }
                var beat = 1f + 0.035f * Mathf.Sin(clock * 7.3f + i * 2f) * Mathf.Sin(clock * 3.1f + i);
                for (var k = 0; k < lamps.Count; k++)
                    if (Mathf.Abs(lamps[k].reach - (LampReach + i * 0.01f)) < 0.002f)
                        lamps[k] = new Lamp { at = lamps[k].at, reach = lamps[k].reach, color = new Color(1f, 0.86f, 0.44f) * (Bright[i] * g.level * beat) };
                // The rings turn to whoever looks, open under a gaze that stays, and draw back from a face that comes close.
                var to = Lights[i] - head;
                var look = Vector3.Angle(to, gaze) * Mathf.Deg2Rad;
                g.open = Mathf.Lerp(g.open, settled * Smooth(0.30f, 0.08f, look), dt > 0f ? 1f - Mathf.Exp(-dt * 1.4f) : 0f);
                var face = to.sqrMagnitude > 0.01f ? Quaternion.LookRotation(to) : Quaternion.identity;
                var room = Smooth(0.22f, 0.75f, to.magnitude) * Smooth(0.10f, 0.9f, g.level);
                for (var r = 0; r < g.rings.Length; r++)
                {
                    var wide = room * (1f + 0.03f * Mathf.Sin(clock * 0.9f - r * 0.9f + i) + g.open * (0.05f + 0.06f * r));
                    g.rings[r].localScale = Vector3.one * Mathf.Max(0.001f, wide);
                    g.rings[r].localRotation = face * Quaternion.Euler(0f, 0f, clock * (r % 2 == 0 ? 2.2f : -1.6f) * (1f + 2f * g.open) + r * 31f);
                    if (g.rings[r].gameObject.activeSelf != wide > 0.02f) g.rings[r].gameObject.SetActive(wide > 0.02f);
                }
            }
        }

        // ---- people ----

        sealed class Sleeper { public Transform at, top; public float seed, stir; public ArtTouch.Soft shoulder; }
        readonly List<Sleeper> sleepers = new List<Sleeper>();
        Sitter host;
        /// For a test: whether the landlord looks at the visitor, and how far a sleeper has been roused.
        public float HostSees => host != null ? host.met : 0f;
        public float Stirred(int i) => sleepers[i].stir;
        public int People => sitters.Count + sleepers.Count + 1;

        void MakeHost()
        {
            const float Yaw = 208f;
            host = new Sitter { seed = 3.7f, yaw = Yaw, place = HostAt, at = Pivot(living, "Landlord", HostAt) };
            host.at.localRotation = Quaternion.Euler(0f, Yaw, 0f);
            Later("Legs", Vector3.zero, m =>
            {
                m.Own = Glowing;
                for (var side = -1; side <= 1; side += 2)
                {
                    m.Limb("nc-linen", V(side * 0.085f, 0.95f, 0f), V(side * 0.10f, 0.08f, 0.01f), 0.095f, 0.066f, V(side * 0.01f, 0f, 0.015f), 12);
                    m.Ball("nc-iron", V(side * 0.10f, 0.045f, 0.06f), V(0.047f, 0.045f, 0.13f), 0, 0f, false, 6, 10);
                }
                m.Loft("nc-linen", new[] { V(0f, 0.70f, 0f), V(0f, 0.86f, 0f), V(0f, 0.97f, 0f), V(0f, 1.03f, 0f) }, new[] { W(0.215f, 0.165f), W(0.195f, 0.15f), W(0.178f, 0.136f), W(0.120f, 0.085f) }, Vector3.up, 16, 3);
            }, host.at);
            host.top = Pivot(host.at, "Top", V(0f, 0.97f, 0f));
            Later("Coat", Vector3.zero, m =>
            {
                m.Own = Glowing;
                Upper(m, "nc-linen", 0, 0, 3.7f);
                // A dark tie on the white shirt.
                m.Loft("nc-iron", new[] { V(0f, 0.566f, 0.078f), V(0f, 0.545f, 0.084f), V(0f, 0.440f, 0.118f), V(0f, 0.345f, 0.133f) }, new[] { W(0.013f, 0.008f), W(0.009f, 0.007f), W(0.018f, 0.007f), W(0.004f, 0.004f) }, Vector3.down, 10, 3);
            }, host.top);
            ArtFaces.Put(host.top, 2, 3.7f, Glowing);
            host.shoulder = touch.Add("landlord", host.top, V(-0.17f, 0.44f, 0f), V(0.17f, 0.44f, 0f), 0.09f);
        }

        /// Folded over a table with the head on the arms. `hat`: pulled down over the head.
        void MakeSleeper(Vector4 chair, int i, string coat, bool hat)
        {
            var s = new Sleeper { seed = 1.7f * i, at = Pivot(living, "Sleeper", V(chair.x, 0f, chair.y)) };
            s.at.localRotation = Quaternion.Euler(0f, chair.z, 0f);
            Later("Lap", Vector3.zero, m =>
            {
                m.Own = Glowing;
                for (var side = -1; side <= 1; side += 2)
                {
                    m.Limb("nc-coat", V(side * 0.085f, 0.52f, -0.08f), V(side * 0.13f, 0.52f, 0.32f), 0.082f, 0.062f, Vector3.zero, 10);
                    m.Ball("nc-coat", V(side * 0.13f, 0.515f, 0.33f), Vector3.one * 0.063f, 0, 0f, false, 6, 10);
                    m.Limb("nc-coat", V(side * 0.13f, 0.51f, 0.34f), V(side * 0.15f, 0.09f, 0.22f), 0.058f, 0.045f, Vector3.zero, 9);
                    m.Ball("nc-iron", V(side * 0.15f, 0.045f, 0.27f), V(0.045f, 0.045f, 0.12f), 0, 0f, false, 5, 9);
                }
            }, s.at);
            s.top = Pivot(s.at, "Top", V(0f, 0.55f, -0.08f));
            Later("Back", Vector3.zero, m =>
            {
                m.Own = Glowing;
                m.Tone = new Vector4((Hash(i, 5, 91) - 0.5f) * 0.2f, 0f, 0f, 0f);
                m.Loft(coat, new[] { V(0f, -0.06f, -0.02f), V(0f, 0.12f, 0.02f), V(0f, 0.27f, 0.11f), V(0f, 0.36f, 0.24f), V(0f, 0.35f, 0.34f), V(0f, 0.32f, 0.39f) }, new[] { W(0.18f, 0.13f), W(0.175f, 0.13f), W(0.20f, 0.135f), W(0.205f, 0.12f), W(0.13f, 0.09f), W(0.06f, 0.05f) }, V(0f, 0.8f, 0.6f), 16, 4);
                for (var side = -1; side <= 1; side += 2)
                {
                    Vector3 shoulder = V(side * 0.18f, 0.35f, 0.24f), elbow = V(side * 0.29f, 0.225f, 0.42f), hand = V(-side * 0.03f, 0.225f, 0.49f + side * 0.025f);
                    m.Ball(coat, shoulder, Vector3.one * 0.075f, 0, 0f, false, 7, 11);
                    m.Limb(coat, shoulder, elbow, 0.068f, 0.052f, Vector3.zero, 10);
                    m.Ball(coat, elbow, Vector3.one * 0.053f, 0, 0f, false, 6, 9);
                    m.Limb(coat, elbow, hand, 0.05f, 0.036f, Vector3.zero, 9);
                    m.Ball("nc-skin", hand + V(-side * 0.03f, 0.005f, 0f), V(0.042f, 0.026f, 0.034f), 0, 0f, false, 6, 9);
                }
                m.Tone = Vector4.zero;
                // One cheek on the arms.
                m.Ball("nc-skin", V(0.012f, 0.335f, 0.47f), V(0.080f, 0.082f, 0.105f), 0, 0f, false, 9, 14, new Vector2(0.4f, 0.2f));
                m.Ball("nc-hair", V(0f, 0.362f, 0.455f), V(0.090f, 0.078f, 0.108f), 0, 0f, false, 8, 13, new Vector2(0.4f, 0.2f));
                m.Ball("nc-skin", V(0.088f, 0.33f, 0.455f), V(0.010f, 0.022f, 0.016f), 0, 0f, false, 4, 7);
                if (hat) m.Loft("nc-straw", new[] { V(0f, 0.345f, 0.49f), V(0f, 0.36f, 0.48f), V(0f, 0.375f, 0.475f), V(0f, 0.43f, 0.455f), V(0f, 0.465f, 0.445f), V(0f, 0.47f, 0.443f) }, new[] { W(0.185f, 0.19f), W(0.175f, 0.18f), W(0.10f, 0.11f), W(0.092f, 0.10f), W(0.06f, 0.068f), W(0.004f, 0.004f) }, V(0f, 1f, -0.2f), 22, 4);
            }, s.top);
            s.shoulder = touch.Add("sleeper", s.top, V(-0.16f, 0.34f, 0.22f), V(0.16f, 0.34f, 0.22f), 0.12f);
            sleepers.Add(s);
        }

        void Slumber(ArtContext ctx, bool there)
        {
            var dt = ctx.deltaTime;
            foreach (var s in sleepers)
            {
                // A hand on the back: a shrug, half a look up, and down again. Nobody here is thrown out.
                s.stir = Mathf.MoveTowards(s.stir, s.shoulder.Touched ? 1f : 0f, dt * (s.shoulder.Touched ? 1.3f : 0.28f));
                var up = Smooth(0f, 1f, s.stir);
                var breath = Mathf.Sin(clock * 6.2832f / Breath + s.seed);
                s.top.localScale = V(1f + 0.008f * breath, 1f + 0.022f * breath, 1f + 0.010f * breath);
                s.top.localRotation = Quaternion.Euler(-9f * up + 0.6f * breath, 6f * up * Mathf.Sin(clock * 1.3f + s.seed), 4f * up * Mathf.Sin(clock * 2.1f));
            }
        }

        const float Breath = 4.6f;

        // ---- the mouse ----

        Transform mouse, mouseHead, mouseTail, mouseEyes;
        ArtTouch.Soft mouseBack;
        static readonly Vector2 Hole = new Vector2(-0.55f, 5.92f);
        Vector2 mouseAt = Hole;
        float mouseYaw = 90f, mouseSpeed, mouseStep, mouseUp, mouseTrust, mouseSniff, mouseScare;
        public Vector3 Mouse => V(mouseAt.x, 0f, mouseAt.y);

        IEnumerable<string> MakeMouse()
        {
            mouse = Pivot(living, "Mouse", V(Hole.x, 0f, Hole.y));
            Later("Body", Vector3.zero, m =>
            {
                m.Own = Glowing;
                string Mousy(Vector3 p) => "nc-mouse";
                new ArtHide().Ball(V(0f, 0.0235f, -0.012f), V(0.0200f, 0.0210f, 0.0290f), 0.012f).Ball(V(0f, 0.0205f, 0.014f), V(0.0150f, 0.0160f, 0.0220f), 0.014f)
                    .Balls(V(0.0125f, 0.0150f, -0.017f), V(0.0090f, 0.0140f, 0.0145f), 0.008f)
                    .Skin(m, 0.0046f, Mousy, p => 0.12f * Smooth(0.014f, 0.004f, p.y)).Fur(m, 620, 0.0095f, 0.0021f, 1, Mousy, p => V(p.x * 6f, -0.3f, -1f), p => 0.12f * Smooth(0.014f, 0.004f, p.y), 0.14f);
                for (var side = -1; side <= 1; side += 2)
                {
                    // Thin bare legs that come out from under the coat, with small toes.
                    var paws = new ArtHide().Limb(V(side * 0.0095f, 0.0130f, 0.0170f), V(side * 0.0115f, 0.0030f, 0.0225f), 0.0030f, 0.0019f, 0.002f).Limb(V(side * 0.0110f, 0.0120f, -0.0200f), V(side * 0.0150f, 0.0028f, -0.0250f), 0.0034f, 0.0022f, 0.002f).Limb(V(side * 0.0150f, 0.0026f, -0.0250f), V(side * 0.0165f, 0.0022f, -0.0110f), 0.0022f, 0.0018f, 0.002f);
                    for (var k = -1; k <= 1; k++) paws.Limb(V(side * 0.0115f, 0.0022f, 0.0225f), V(side * 0.0115f + 0.0022f * k, 0.0013f, 0.0275f), 0.0013f, 0.0008f, 0.001f).Limb(V(side * 0.0165f, 0.0020f, -0.0110f), V(side * 0.0165f + 0.0021f * k, 0.0013f, -0.0060f), 0.0013f, 0.0008f, 0.001f);
                    paws.Skin(m, 0.0013f, _ => "nc-rose");
                }
            }, mouse);
            yield return "mouse";
            mouseHead = Pivot(mouse, "Head", V(0f, 0.027f, 0.032f));
            var skull = new ArtHide().Ball(V(0f, 0f, 0.002f), V(0.0122f, 0.0118f, 0.0145f), 0.006f).Limb(V(0f, -0.001f, 0.008f), V(0f, -0.0028f, 0.0235f), 0.0085f, 0.0034f, 0.006f);
            var eye = skull.Eyes(V(0f, 0.0045f, 0.0105f), V(1f, 0.35f, 0.45f), 0.0030f, 0.42f);
            Later("Head", Vector3.zero, m =>
            {
                m.Own = Glowing;
                skull.Skin(m, 0.0031f, _ => "nc-mouse").Fur(m, 320, 0.0065f, 0.0016f, 3, _ => "nc-mouse", p => V(p.x * 8f, 0f, -1f), null, 0.12f);
                new ArtHide().Ball(V(0f, -0.0016f, 0.0258f), V(0.0019f, 0.0015f, 0.0015f), 0.001f).Skin(m, 0.0008f, _ => "nc-rose");
                for (var side = -1; side <= 1; side += 2)
                {
                    // Round ears, thin and cupped, that open to the front and a little outward.
                    Quaternion turn = Quaternion.Euler(0f, side * 28f, 0f);
                    new ArtHide().Ball(V(side * 0.0110f, 0.0130f, -0.0035f), V(0.0086f, 0.0098f, 0.0026f), 0.003f, turn).Limb(V(side * 0.0070f, 0.0060f, -0.0020f), V(side * 0.0090f, 0.0090f, -0.0030f), 0.0034f, 0.0030f, 0.003f)
                        .Cut(V(side * 0.0122f, 0.0136f, -0.0008f), V(0.0068f, 0.0080f, 0.0022f), 0.001f, turn)
                        .Skin(m, 0.0011f, p => (Quaternion.Inverse(turn) * (p - V(side * 0.0110f, 0.0130f, -0.0035f))).z > 0.0002f && V((p.x - side * 0.0116f) / 0.0072f, (p.y - 0.0134f) / 0.0080f, 0f).sqrMagnitude < 1f ? "nc-rose" : "nc-mouse");
                    for (var k = 0; k < 3; k++)
                    {
                        // Flat, as the cat's are: anything round gets a dark line around it, many times as thick as a whisker.
                        Vector3 root = V(side * 0.004f, -0.002f, 0.020f), end = V(side * 0.024f, -0.004f + 0.005f * k, 0.018f), thick = V(0f, 0.00009f, 0f);
                        m.Quad("nc-whisker", root - thick, root + thick, end + thick * 0.4f, end - thick * 0.4f, root + Vector3.forward);
                    }
                }
            }, mouseHead);
            mouseEyes = Pivot(mouseHead, "Eyes", V(0f, eye.center.y, eye.center.z));
            Made("Eyes", Vector3.zero, m => { for (var side = -1; side <= 1; side += 2) m.Eye((side > 0 ? eye : eye.Other).From(V(0f, eye.center.y, eye.center.z)), "nc-pupil", "nc-pupil", "nc-ivory", "nc-mouse", Vector2.one * 0.5f, new ArtMesh.Lids { open = new Vector2(0.92f, 0.86f), square = 2f, hair = 0.35f }); }, mouseEyes);
            mouseTail = Pivot(mouse, "Tail", V(0f, 0.014f, -0.038f));
            Made("Tail", Vector3.zero, m => { for (var k = 0; k < 7; k++) m.Limb("nc-rose", V(0.004f * Mathf.Sin(k), -0.0012f * k, -0.012f * k), V(0.004f * Mathf.Sin(k + 1f), -0.0012f * (k + 1), -0.012f * (k + 1)), 0.0024f - 0.0002f * k, 0.0022f - 0.0002f * k, Vector3.zero, 5); }, mouseTail);
            mouseBack = touch.Add("mouse", mouse, V(0f, 0.026f, -0.02f), V(0f, 0.028f, 0.03f), 0.022f);
            yield return "mouse";
        }

        /// It keeps to the wall by the stove, and runs from anyone who walks at it. To a hand held low and still it comes.
        void Scurry(ArtContext ctx, bool there)
        {
            var dt = ctx.deltaTime;
            var me = new Vector2(feet.x, feet.z);
            var far = (me - mouseAt).magnitude;
            var held = Vector3.zero;
            var called = there && (ArtTouch.Beckons(ctx, root.TransformPoint(Mouse), 4.5f) || ArtTouch.Offered(ctx, mouse.position, 0.6f, out held));
            var pet = mouseBack.Pet;
            mouseTrust = Mathf.MoveTowards(mouseTrust, called || pet > 0f ? 1f : 0f, dt * (called || pet > 0f ? 0.9f : 0.12f));
            if (there && walk != null && walk.Speed > 0.9f && far < 1.5f) mouseScare = 3f;
            mouseScare -= dt;
            Vector2 goal;
            if (mouseScare > 0f) goal = Hole;
            else if (mouseTrust > 0.15f)
            {
                // To the hand itself where that is over open floor, else to a spot before the feet.
                var out_ = root.InverseTransformPoint((ctx.right.tracked && (!ctx.left.tracked || ctx.right.position.y < ctx.left.position.y) ? ctx.right : ctx.left).position);
                var reach = new Vector2(out_.x, out_.z) - me;
                goal = called && reach.magnitude < 1.1f ? me + reach : me + (mouseAt - me).normalized * 0.5f;
            }
            else
            {
                // Its own rounds, along the wall and under the tables.
                var leg = Mathf.FloorToInt(clock / 7f);
                goal = Rounds[leg % Rounds.Length];
                if (far < 1.1f && there) goal = Hole;
            }
            // Nothing it wants lies nearer a wall than its own nose reaches.
            goal = Within(goal);
            var to = goal - mouseAt;
            var want = pet > 0.02f || mouseBack.Touched || to.magnitude < 0.05f ? 0f : mouseScare > 0f ? 1.9f : Mathf.Clamp(to.magnitude * 1.8f, 0.12f, 0.85f) * (Mathf.PerlinNoise(clock * 0.8f, 4f) > 0.34f || mouseTrust > 0.15f ? 1f : 0f);
            mouseSpeed = Mathf.MoveTowards(mouseSpeed, want, dt * 5f);
            if (mouseSpeed > 0.01f && to.sqrMagnitude > 1e-5f)
            {
                var way = to.normalized;
                var next = mouseAt + way * Mathf.Min(mouseSpeed * dt, to.magnitude);
                // Under tables and chairs it goes where it likes; only the walls and the stove hold it.
                var stove = new Vector2(StoveAt.x, StoveAt.z);
                if ((next - stove).magnitude < 0.36f) next = stove + (next - stove).normalized * 0.36f + new Vector2(-way.y, way.x) * (mouseSpeed * dt);
                next = Within(next);
                // It looks where it really goes, and where it cannot go it stands still instead of running on the spot.
                var went = next - mouseAt;
                mouseAt = next;
                if (went.magnitude > mouseSpeed * dt * 0.3f) mouseYaw = Mathf.LerpAngle(mouseYaw, Mathf.Atan2(went.x, went.y) * Mathf.Rad2Deg, 1f - Mathf.Exp(-dt * 12f));
                else mouseSpeed = 0f;
            }
            var going = Mathf.Clamp01(mouseSpeed / 0.4f);
            mouseStep += mouseSpeed * dt * 90f;
            // Beside the hand it stands up to smell it; under one it goes flat and shuts its eyes.
            var by = held != Vector3.zero ? Smooth(0.35f, 0.12f, (held - mouse.position).magnitude) : 0f;
            mouseUp = Mathf.MoveTowards(mouseUp, pet > 0.05f ? 0f : by * (1f - going), dt * 2.5f);
            mouse.localPosition = V(mouseAt.x, 0.003f * going * Mathf.Abs(Mathf.Sin(mouseStep)) + 0.012f * mouseUp, mouseAt.y);
            mouse.localRotation = Quaternion.Euler(-48f * mouseUp, mouseYaw + 5f * going * Mathf.Sin(mouseStep * 0.5f), 0f);
            mouse.localScale = Vector3.one * 1.25f + V(0.05f, -0.12f, 0.05f) * pet;
            mouseHead.localRotation = Quaternion.Euler(30f * mouseUp + 3f * Mathf.Sin(clock * 19f) * (1f - pet), 14f * Mathf.Sin(clock * 0.9f) * (1f - pet), 0f);
            mouseEyes.localScale = new Vector3(1f, 1f - 0.85f * Smooth(0.3f, 0.8f, pet), 1f);
            mouseTail.localRotation = Quaternion.Euler(4f, 22f * Mathf.Sin(clock * 1.7f + mouseStep * 0.12f), 0f);
            mouseSniff -= dt;
            if (!there || mouseSniff > 0f || by < 0.4f && pet < 0.1f) return;
            mouseSniff = Chance(1.4f, 2.8f);
            var c = Clip("dog-sniff-" + chance.Next(2));
            if (c != null) ctx.play?.Invoke(c, mouse.position, 0.16f, Chance(1.8f, 2.1f), 0.35f);
        }

        /// The floor it may be on: from the middle of it to its nose is 7 cm, and it keeps a little more than that from every wall.
        const float Nose = 0.11f;
        static Vector2 Within(Vector2 p) => new Vector2(Mathf.Clamp(p.x, Left + Nose, Right - Nose), Mathf.Clamp(p.y, Front + Nose, 6.5f));

        static readonly Vector2[] Rounds = { new Vector2(-0.70f, 5.7f), new Vector2(-0.80f, 4.3f), new Vector2(-0.55f, 3.5f), new Vector2(-0.82f, 2.2f), new Vector2(-0.55f, 3.5f), new Vector2(0.55f, 4.9f), Hole };

        // ---- the clock ----

        Transform hourHand, minuteHand, pendulum;
        void MakeClock()
        {
            var face = Pivot(living, "Clock", ClockAt + V(0f, 0f, -0.028f));
            Made("Face", Vector3.zero, m =>
            {
                m.Own = 0.62f;
                for (var k = 0; k < 24; k++)
                {
                    float a = k * 0.2618f, b = (k + 1) * 0.2618f;
                    m.Corner("nc-clock", Vector3.zero, V(Mathf.Cos(a) * 0.2f, Mathf.Sin(a) * 0.217f, 0f), V(Mathf.Cos(b) * 0.2f, Mathf.Sin(b) * 0.217f, 0f), V(0f, 0f, -5f));
                }
                for (var k = 0; k < 12; k++)
                {
                    float a = k * 0.5236f;
                    m.Bar("nc-line", V(Mathf.Sin(a) * 0.150f, Mathf.Cos(a) * 0.163f, -0.004f), V(Mathf.Sin(a) * 0.178f, Mathf.Cos(a) * 0.193f, -0.004f), k % 3 == 0 ? 0.013f : 0.008f);
                }
            }, face);
            Transform Hand(string name, float long_, float wide, float out_)
            {
                var p = Pivot(face, name, V(0f, 0f, -out_));
                Made("Hand", Vector3.zero, m => { m.Own = Glowing; m.Bar("nc-line", V(0f, -0.02f, 0f), V(0f, long_, 0f), wide); m.Ball("nc-line", Vector3.zero, V(0.014f, 0.014f, 0.006f), 0, 0f, false, 5, 9); }, p);
                return p;
            }
            hourHand = Hand("Hour", 0.095f, 0.016f, 0.010f);
            minuteHand = Hand("Minute", 0.150f, 0.010f, 0.018f);
        }

        /// It shows what he painted when one comes in, and goes on from there.
        void Tell()
        {
            var minutes = 14f + Mathf.Floor(clock) / 60f;
            // Seen from in front, so to the right is along x.
            minuteHand.localRotation = Quaternion.Euler(0f, 0f, -minutes * 6f);
            hourHand.localRotation = Quaternion.Euler(0f, 0f, -minutes * 0.5f);
        }

        // ---- the moths ----

        sealed class Moth { public Transform at, left, right; public float seed; public Vector3 where; }
        readonly List<Moth> moths = new List<Moth>();

        void MakeMoth(int i)
        {
            var o = new Moth { seed = i * 2.6f, at = Pivot(living, "Moth", Lights[i % 4]), where = Lights[i % 4] + Vector3.right };
            Transform Wing(float side)
            {
                var p = Pivot(o.at, "Wing", Vector3.zero);
                Made("Wing", Vector3.zero, m => { m.Own = Glowing; m.Sheet("nc-straw", V(0f, 0f, 0.010f), V(side * 0.024f, 0f, 0.016f), V(side * 0.021f, 0f, -0.010f), V(0f, 0f, -0.013f)); }, p);
                return p;
            }
            o.left = Wing(-1f);
            o.right = Wing(1f);
            moths.Add(o);
        }

        // ---- everything, one at each step ----

        public override bool Follow(string element, out Vector3 at)
        {
            at = default;
            if (!here) return false;
            if (element == "mouse") at = Mouse + Vector3.up * 0.05f;
            else if (element == "cue" && cue != null) at = root.InverseTransformPoint(cue.Position);
            else return false;
            return true;
        }

        protected override IEnumerable<string> Live(ArtScene s)
        {
            MakeHost();
            yield return "landlord";
            int woman = 1, man = 1;
            while (!(Hash(woman, 1, 12) < 0.42f && woman % 3 == 1)) woman++;
            while (Hash(man, 1, 12) < 0.42f || man % 2 == 0) man++;
            foreach (var c in Chairs)
            {
                if (c.w <= 0f) continue;
                if (c.w == 2f || c.w == 3f) MakeSitter(new Vector4(c.x, 0f, c.y, c.z), c.w == 2f ? man : woman);
                else MakeSleeper(c, (int)c.w, c.w == 5f ? "nc-jacket" : "nc-blouse", c.w == 5f);
                yield return "guest";
            }
            foreach (var one in MakeLamps()) yield return one;
            foreach (var one in MakeMouse()) yield return one;
            for (var i = 0; i < heavens.Length; i++)
            {
                var k = i;
                var star = heavens[i];
                var at = Pivot(living, "Star", Below + star.way * star.far);
                Made("Star", Vector3.zero, m => ArtHeavens.Flower(m, k, k % 4 == 1 ? "nc-star-gold" : "nc-star", k % 3 == 0 ? "nc-star-pale" : "nc-star-petal"), at);
                stars.Add((at, star.way, star.wide * star.far));
                if (i % 4 == 3) yield return "stars";
            }
            MakeClock();
            MakeBalls();
            for (var i = 0; i < 6; i++) MakeMoth(i);
            yield return "moths";
            loose = new ArtLoose(at =>
            {
                var there = root.InverseTransformPoint(at);
                return root.TransformPoint(new Vector3(there.x, Top(there) ?? Ground(there.x, there.z), there.z)).y;
            });
            var stick = Made("Cue", V(1.955f, Cloth + 0.016f, 3.60f), m =>
            {
                m.Own = Glowing;
                m.Limb("nc-cue", V(0f, 0f, -0.72f), V(0f, 0f, -0.10f), 0.0145f, 0.0105f, Vector3.zero, 10);
                m.Limb("nc-cuepale", V(0f, 0f, -0.10f), V(0f, 0f, 0.71f), 0.0105f, 0.0062f, Vector3.zero, 10);
                m.Limb("nc-ivory", V(0f, 0f, 0.71f), V(0f, 0f, 0.735f), 0.0064f, 0.0062f, Vector3.zero, 9);
                m.Ball("nc-bar", V(0f, 0f, 0.735f), V(0.006f, 0.006f, 0.005f), 0, 0f, false, 5, 9);
            });
            stick.transform.localRotation = Quaternion.Euler(0f, 188f, 0f);
            cue = loose.Add("cue", stick, 0.5f, new Vector3(0.026f, 0.026f, 1.45f), Vector3.zero, false, V(0f, 0f, CueHold));
            // It is taken by its thick end, and not from anywhere along a meter and a half.
            cue.radius = 0.16f;
            cue.body.centerOfMass = V(0f, 0f, CueHold);
            cue.body.isKinematic = true;
            yield return "cue";
            // What can be picked up from the two tables nearest to where he stood.
            var near = Tables[0];
            for (var k = 0; k < 3; k++)
            {
                var n = k;
                var glass = Made("Glass", V(near.x + 0.06f + 0.11f * k, near.high + 0.055f, near.z - 0.10f + 0.12f * (k % 2)), m => { m.Own = Glowing; Tumbler(m, V(0f, -0.055f, 0f), n); });
                loose.Add("glass-" + k, glass, 0.2f, new Vector3(0.08f, 0.105f, 0.08f), Vector3.zero, true);
            }
            var full = Made("Bottle", V(Tables[1].x + 0.02f, Tables[1].high + 0.15f, Tables[1].z + 0.02f), m => { m.Own = Glowing; Bottle(m, V(0f, -0.15f, 0f), 44); });
            loose.Add("bottle", full, 0.7f, new Vector3(0.08f, 0.30f, 0.08f), Vector3.zero);
            loose.Taken = (thing, hand) => feel?.Invoke(hand, 0.4f, 0.05f);
            loose.Knocked = (thing, at, hard) =>
            {
                var c = thing.id == "cue" ? Clip("cushion-" + chance.Next(3)) : Clip("tap-" + chance.Next(2));
                if (c != null) say?.Invoke(c, at, Mathf.Clamp01(hard * 0.18f), thing.id == "bottle" ? 0.7f : 1f, 0.8f);
            };
            yield return "things";
        }

        readonly List<(Transform at, Vector3 way, float size)> stars = new List<(Transform, Vector3, float)>();
        System.Action<int, float, float> feel;
        System.Action<AudioClip, Vector3, float, float, float> say;

        protected override IEnumerable<System.Action> First(ArtContext none, Vector3 head)
        {
            yield return () => { foreach (var s in sitters) Heed(s, 0f); };
            yield return () => Heed(host, 0f, 2.6f);
            yield return () => Slumber(none, false);
            yield return () => Scurry(none, false);
            yield return () => Burn(none, head);
            yield return () => Play(none, false);
        }

        protected override void Moment(ArtContext ctx, bool there, Vector3 head)
        {
            feel = ctx.feel;
            say = ctx.play;
            foreach (var s in sitters) Heed(s, ctx.deltaTime);
            Heed(host, ctx.deltaTime, 2.6f);
            Slumber(ctx, there);
            if (there) Rustle(ctx);
            Scurry(ctx, there);
            Burn(ctx, head);
            Play(ctx, there);
            Tell();
            touch.Taken = cue != null && cue.Held;
            foreach (var o in moths)
            {
                var i = (int)Mathf.Round(o.seed / 2.6f) % 4;
                float a = clock * (1.6f + 0.3f * Mathf.Sin(o.seed)) + o.seed * 3f, r = 0.27f + 0.13f * Mathf.Sin(clock * 1.7f + o.seed * 5f);
                var to = Lights[i] + V(Mathf.Cos(a) * r, 0.14f * Mathf.Sin(clock * 2.3f + o.seed * 2f) - 0.14f, Mathf.Sin(a) * r);
                o.at.localPosition = to;
                if ((to - o.where).sqrMagnitude > 1e-7f) o.at.localRotation = Quaternion.LookRotation(to - o.where);
                o.where = to;
                var beat = 58f * Mathf.Sin(clock * 46f + o.seed);
                o.right.localRotation = Quaternion.Euler(0f, 0f, beat);
                o.left.localRotation = Quaternion.Euler(0f, 0f, -beat);
            }
            for (var i = 0; i < stars.Count; i++)
            {
                var (at, way, size) = stars[i];
                at.localScale = Vector3.one * (size * (1f + 0.06f * Mathf.Sin(clock * (0.5f + 0.13f * (i % 7)) + i)));
                at.localRotation = Quaternion.LookRotation(way) * Quaternion.Euler(0f, 0f, 7f * Mathf.Sin(clock * 0.17f + i));
            }
            Blob(0, HostAt + Vector3.up * 0.2f, 0.22f);
            Blob(1, Mouse + Vector3.up * 0.02f, 0.03f);
            if (there) Hear(ctx);
        }

        protected override void Gone()
        {
            sitters.Clear();
            walkers.Clear();
            sleepers.Clear();
            balls.Clear();
            gas.Clear();
            moths.Clear();
            stars.Clear();
            host = null;
            cue = null;
            feel = null;
            say = null;
            tipKnown = false;
            played = -1;
            mouseAt = Hole;
            mouseTrust = mouseScare = 0f;
        }

        // ---- what is heard ----

        protected override IEnumerable<string> Voices()
        {
            foreach (var one in new[] { "air", "crickets", "snore", "clock", "cafe-music", "tap-0", "tap-1", "ball-0", "ball-1", "ball-2", "cushion-0", "cushion-1", "cushion-2" }) yield return one;
            foreach (var one in new[] { "coat-0", "coat-1", "coat-2", "coat-3", "dog-sniff-0", "dog-sniff-1" }) yield return one;
            for (var i = 0; i < 8; i++) foreach (var one in new[] { "path-", "stone-" }) yield return one + i;
        }

        AudioSource wind, night, snore, tick, far;
        bool listening;

        void Hear(ArtContext ctx)
        {
            if (ctx.loop == null || ctx.play == null) return;
            var dt = ctx.deltaTime;
            if (!listening)
            {
                listening = true;
                wind = Begin(ctx, "air", null, 0f);
                night = Begin(ctx, "crickets", V(2.1f, 1.2f, Street - 5f), 3f);
                snore = Begin(ctx, "snore", V(-0.5f, 0.95f, 4.9f), 0.8f);
                tick = Begin(ctx, "clock", ClockAt, 1.3f);
                far = Begin(ctx, "cafe-music", V(1.4f, 1.4f, HallBack + 0.2f), 1.2f);
                Shod(Clips("stone", 8), Clips("path", 8));
            }
            var under = ctx.reading ? 0.45f : 1f;
            var inside = Indoors(feet.x, feet.z) ? 1f : 0f;
            Lean(wind, Mathf.Lerp(0.16f, 0.03f, inside) * ArtBreeze.Calm * under, 2f, dt);
            Lean(night, Mathf.Lerp(0.40f, 0.10f, inside) * under, 2f, dt);
            // Whoever is touched stops for a moment.
            Lean(snore, sleepers.Count > 0 && sleepers[0].stir > 0.05f ? 0f : 0.42f * under, sleepers.Count > 0 && sleepers[0].stir > 0.05f ? 0.4f : 2.5f, dt);
            Lean(tick, 0.55f * under, 2f, dt);
            Lean(far, 0.16f * under, 3f, dt);
            Step(ctx);
        }

        protected override void Hushed()
        {
            wind = night = snore = tick = far = null;
            listening = false;
        }
    }
}
