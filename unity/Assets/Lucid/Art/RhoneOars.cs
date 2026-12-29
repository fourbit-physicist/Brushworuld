using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Art
{
    /// The way into the boat, and what moves it: a plank from the bank to a rail beside it, and two oars on forked posts,
    /// rowed standing and facing ahead. They go by themselves; a hand may close on one and row, and she goes faster for it.
    public sealed partial class Rhone
    {
        // ---- the plank ----

        /// Where it lies on the bank, and where it ends, beside the boat. From there one steps over her side, onto a thwart and down.
        static readonly Vector2 Foot = new Vector2(-0.95f, 18.0f), Rest = new Vector2(-1.51f, 20.29f);
        const float RailHigh = 0.55f;
        static readonly float PlankLong = (Rest - Foot).magnitude;
        static float WayLong => PlankLong + (HomeSpot - Rest).magnitude;
        static float FootHigh => Beach(Foot.x, Foot.y) + 0.05f;
        /// The way over her side, from the plank's end on: how far, and how high over the water.
        static readonly Vector2[] Down = { W(0f, RailHigh), W(0.38f, RailHigh), W(0.52f, 0.43f), W(0.63f, 0.43f), W(0.82f, Deck) };

        static Vector2 PlankWay(float s) => s < PlankLong ? (Rest - Foot) / PlankLong : (HomeSpot - Rest) / (WayLong - PlankLong);
        static Vector2 PlankAt(float s) => s < PlankLong ? Foot + PlankWay(s) * s : Rest + PlankWay(s) * (s - PlankLong);

        static float PlankHigh(float s)
        {
            // Its end lies in the sand: one is on it before one feels a step.
            if (s < PlankLong) return Mathf.Lerp(FootHigh, Water + RailHigh, s / PlankLong) - 0.05f * (1f - Mathf.Clamp01(s / 0.25f));
            s -= PlankLong;
            for (var i = 1; i < Down.Length; i++)
                if (s < Down[i].x) return Water + Mathf.Lerp(Down[i - 1].y, Down[i].y, (s - Down[i - 1].x) / (Down[i].x - Down[i - 1].x));
            return Water + Deck;
        }

        /// How far along the way aboard, and how far to the side of it.
        static bool OnPlank(Vector2 p, float wide, out float s, out float off)
        {
            s = Vector2.Dot(p - Foot, PlankWay(0f));
            if (s >= PlankLong) s = PlankLong + Mathf.Clamp(Vector2.Dot(p - Rest, PlankWay(WayLong)), 0f, WayLong - PlankLong);
            var way = PlankWay(s);
            var from = p - PlankAt(s);
            off = from.x * way.y - from.y * way.x;
            return s > 0f && from.magnitude < wide;
        }

        /// For a test: on the way aboard, or back.
        public bool OnTheWay { get; private set; }
        public Vector3 PlankFoot => V(Foot.x, FootHigh, Foot.y);
        bool ashore;
        float crosses, trodden;

        /// A stick pushed along the plank takes one along it and nowhere else, so nobody walks off its side. Past her rail one is
        /// helped down to where one stands, unless one turns back.
        bool Crosses(ArtContext ctx, Vector3 stood, Vector3 here_)
        {
            // Someone on the way who steps off it in their own room is over the water, where nothing else would carry them: they stay on it.
            var wide = (ashore || OnTheWay) && !Open(here_.x, here_.z) ? 6f : ashore ? 1.2f : 0.55f;
            var on = OnPlank(W(here_.x, here_.z), wide, out var s, out var off);
            on = on && !boatOut && s > (OnTheWay ? 0.25f : 0.45f) && Mathf.Abs(here_.y - PlankHigh(s)) < (ashore ? 0.6f : 0.35f);
            if (!on)
            {
                OnTheWay = ashore = false;
                crosses = 0f;
                return false;
            }
            if (!OnTheWay) crosses = 0f;
            OnTheWay = true;
            var dt = Mathf.Min(ctx.deltaTime, 0.05f);
            var look = root.InverseTransformDirection(ctx.head.forward);
            var ahead = W(look.x, look.z).normalized;
            var want = ctx.walk.magnitude < 0.15f ? Vector2.zero : Vector2.ClampMagnitude(ctx.walk, 1f);
            var way = PlankWay(s);
            var push = Vector2.Dot(ahead * want.y + W(ahead.y, -ahead.x) * want.x, way);
            if (ashore && push > -0.2f) ashore = false;
            // Slower over her side than along the plank.
            var over = s > PlankLong - 0.1f;
            push *= over ? 0.6f : 1.1f;
            if (s > PlankLong + 0.36f && push > -0.12f) push = 0.6f;
            crosses = Mathf.MoveTowards(crosses, push, 2.2f * dt);
            var to = s + crosses * dt;
            to = Mathf.Clamp(to, 0f, WayLong);
            var at = PlankAt(to);
            way = PlankWay(to);
            off = Mathf.MoveTowards(off, 0f, Mathf.Abs(crosses) * (Mathf.Abs(off) > 0.5f ? 1.2f : 0.6f) * dt);
            at += W(way.y, -way.x) * off;
            // Never farther in a frame than an easy walk, however far to the side they stand.
            at = W(here_.x, here_.z) + Vector2.ClampMagnitude(at - W(here_.x, here_.z), 1.6f * dt);
            trodden += Mathf.Abs(crosses) * dt;
            if (trodden > 0.62f)
            {
                trodden = 0f;
                var c = Clip("tap-" + chance.Next(2));
                if (c != null) ctx.play?.Invoke(c, stood, 0.06f, Chance(0.62f, 0.74f), 1.2f);
            }
            var step = root.TransformPoint(V(at.x, Mathf.MoveTowards(here_.y, PlankHigh(to), 1.3f * dt), at.y));
            if ((step - stood).sqrMagnitude < 1e-10f) return true;
            if (ctx.step != null) ctx.step(step);
            else ctx.rig.position += step - stood;
            return true;
        }

        void MakePlank()
        {
            var high = Water + RailHigh;
            Vector3 from = V(Foot.x, FootHigh, Foot.y), to = V(Rest.x, high, Rest.y);
            var at = Pivot(living, "Plank", from);
            at.localRotation = Quaternion.LookRotation(to - from);
            var long_ = (to - from).magnitude;
            Later("Planks", Vector3.zero, m =>
            {
                for (var side = -1; side <= 1; side += 2) m.Board("rh-hullin", V(side * 0.145f, -0.022f, long_ * 0.5f - 0.06f + side * 0.02f), new Vector3(0.275f, 0.044f, long_ + 0.30f));
                // Cleats across it, for the feet.
                for (var k = 0; k < 5; k++) m.Board("rh-rim", V(0f, 0.008f, 0.35f + k * 0.48f), new Vector3(0.52f, 0.022f, 0.045f));
            }, at);
            Later("Rail", Vector3.zero, m =>
            {
                var aside = W(PlankWay(0f).y, -PlankWay(0f).x) * 0.36f;
                var back = PlankWay(0f) * 0.12f;
                Vector3 P(int side, float y) => V(Rest.x + aside.x * side - back.x, y, Rest.y + aside.y * side - back.y);
                for (var side = -1; side <= 1; side += 2)
                {
                    m.Limb("rh-wood", P(side, Water - 0.9f), P(side, high + 0.10f), 0.052f, 0.046f, Vector3.zero, 9);
                    m.Ball("rh-wood", P(side, high + 0.10f), V(0.047f, 0.02f, 0.047f), side, 0f, false, 5, 9);
                }
                m.Limb("rh-wood", P(-1, high - 0.085f), P(1, high - 0.085f), 0.040f, 0.040f, Vector3.zero, 8);
            }, living);
        }

        // ---- the oars ----

        sealed class Oar { public Transform at; public float side, sweep, dips; public int hand = -1; public bool wet; }
        readonly List<Oar> oars = new List<Oar>();
        readonly float[] shut = new float[2];
        /// How far out from its post the blade is, and how far in the hand.
        const float BladeAt = 1.95f, GripAt = 0.52f;
        const float PostAlong = -1.95f, PostHigh = 0.77f, PostOut = 0.70f;
        /// The oars' own stroke: how far they swing, how deep they lie as they do, how much that changes, and how long one takes.
        const float Swings = 25f, Lies_ = 23.5f, Dips = 7f, Stroke = 3.6f;
        /// `rowed`: for how much longer she feels the last pull of a hand.
        float rowed, laid, beat, going;

        /// For a test: whether they are out, the end of one that a hand closes on, and its blade.
        public float OarsOut => laid;
        public Vector3 Grip(int i) => oars[i].at.TransformPoint(V(0f, 0f, -GripAt + 0.07f));
        public Vector3 BladeOf(int i) => oars[i].at.TransformPoint(V(0f, 0f, BladeAt));
        public float Rowed => rowed;

        void MakeOars()
        {
            oars.Clear();
            for (var i = 0; i < 2; i++)
            {
                var side = i * 2f - 1f;
                Later("Fork", Vector3.zero, m =>
                {
                    m.Limb("rh-mast", V(PostAlong, 0.46f, side * PostOut), V(PostAlong, PostHigh - 0.05f, side * PostOut), 0.036f, 0.026f, Vector3.zero, 8);
                    for (var k = -1; k <= 1; k += 2) m.Limb("rh-mast", V(PostAlong, PostHigh - 0.055f, side * PostOut), V(PostAlong + 0.052f * k, PostHigh + 0.055f, side * PostOut), 0.020f, 0.013f, V(0.018f * k, 0f, 0f), 7);
                }, boats[0].at);
                var o = new Oar { side = side, at = Pivot(boats[0].at, "Oar", Vector3.zero) };
                Later("Oar", Vector3.zero, m =>
                {
                    m.Limb("rh-rim", V(0f, 0f, -GripAt + 0.12f), V(0f, 0f, BladeAt - 0.20f), 0.027f, 0.021f, Vector3.zero, 9);
                    m.Limb("rh-mast", V(0f, 0f, -GripAt - 0.04f), V(0f, 0f, -GripAt + 0.15f), 0.019f, 0.021f, Vector3.zero, 9);
                    m.Ball("rh-mast", V(0f, 0f, -GripAt - 0.04f), Vector3.one * 0.023f, 0, 0f, false, 6, 9);
                    // Its blade stands on edge, so that it takes hold of the water.
                    m.Ball("rh-rim", V(0f, 0f, BladeAt), V(0.013f, 0.075f, 0.34f), 0, 0f, false, 12, 16);
                }, o.at);
                oars.Add(o);
            }
            laid = beat = going = 0f;
            Pose(0f);
        }

        static Vector3 Lean_(float side, float sweep, float deep)
        {
            float a = sweep * Mathf.Deg2Rad, b = deep * Mathf.Deg2Rad;
            return V(-Mathf.Sin(a) * Mathf.Cos(b), -Mathf.Sin(b), side * Mathf.Cos(a) * Mathf.Cos(b));
        }

        void Set(Oar o, float sweep, float deep)
        {
            o.sweep = sweep;
            // In the boat they lie along her, over the thwarts.
            var k = Mathf.SmoothStep(0f, 1f, laid);
            Vector3 kept = V(-0.20f, 0.415f, o.side * 0.50f), post = V(PostAlong, PostHigh, o.side * PostOut);
            o.at.localPosition = Vector3.Lerp(kept, post, k) + Vector3.up * (0.45f * Mathf.Sin(Mathf.PI * k));
            o.at.localRotation = Quaternion.Slerp(Quaternion.LookRotation(Vector3.right), Quaternion.LookRotation(Lean_(o.side, sweep, deep)), k);
        }

        void Pose(float dt)
        {
            var swing = Swings * going * Mathf.Cos(beat);
            // At rest their blades hang clear of the water.
            var deep = Mathf.Lerp(15f, Lies_ + Dips * Mathf.Sin(beat), going);
            foreach (var o in oars) if (o.hand < 0) Set(o, dt > 0f ? Mathf.MoveTowards(o.sweep, swing, 90f * dt) : swing, deep);
        }

        /// The way a hand holds it: from the post to the hand, and out over the water the other way.
        static (float sweep, float deep) Held(Oar o, Vector3 hand)
        {
            var out_ = (V(PostAlong, PostHigh, o.side * PostOut) - hand).normalized;
            return (Mathf.Clamp(Mathf.Atan2(-out_.x, Mathf.Max(out_.z * o.side, 0.05f)) * Mathf.Rad2Deg, -42f, 42f), Mathf.Clamp(Mathf.Asin(-out_.y) * Mathf.Rad2Deg, 4f, 36f));
        }

        void Row(ArtContext ctx, bool there, float dt)
        {
            if (oars.Count == 0 || dt <= 0f) return;
            laid = Mathf.MoveTowards(laid, Afloat ? 1f : 0f, dt / 2.2f);
            var fast = flow.magnitude;
            going = Mathf.MoveTowards(going, laid >= 1f && course.Count > 0 && !docks ? 1f : 0f, dt * 0.7f);
            beat += dt * going * 2f * Mathf.PI / Stroke * Mathf.Lerp(0.75f, 1.2f, fast / Rows);
            // Hands: one closes on the end of an oar, and has it until it opens.
            for (var h = 0; h < 2; h++)
            {
                var hand = h == 0 ? ctx.left : ctx.right;
                var closes = there && hand.tracked && hand.grip > 0.55f;
                var held = oars.Find(o => o.hand == h);
                if (held != null && (!closes || !Afloat || (hand.position - Grip(oars.IndexOf(held))).magnitude > 0.7f)) held.hand = -1;
                else if (held == null && closes && shut[h] <= 0.55f && laid >= 1f && Afloat)
                    for (var i = 0; i < 2; i++)
                    {
                        if (oars[i].hand >= 0 || (hand.position - Grip(i)).magnitude > 0.17f) continue;
                        oars[i].hand = h;
                        ctx.feel?.Invoke(h, 0.35f, 0.04f);
                        break;
                    }
                shut[h] = there && hand.tracked ? hand.grip : 0f;
            }
            Oar one = oars.Find(o => o.hand >= 0), other = oars.Find(o => o.hand < 0);
            if (one == null) Pose(dt);
            else
            {
                var deep = 0f;
                foreach (var o in oars)
                {
                    if (o.hand < 0) continue;
                    var before = o.sweep;
                    var (sweep, low) = Held(o, boats[0].at.InverseTransformPoint((o.hand == 0 ? ctx.left : ctx.right).position));
                    Set(o, sweep, low);
                    deep = low;
                    // A blade drawn through the water moves her, whichever way it is drawn.
                    if (o.wet && Mathf.Abs(sweep - before) * Mathf.Deg2Rad * BladeAt / dt > 0.3f)
                    {
                        rowed = 2f;
                        ctx.feel?.Invoke(o.hand, 0.12f, 0.02f);
                    }
                }
                // With a hand on one of them only, the other does as it does.
                if (other != null) Set(other, one.sweep, deep);
                going = 0f;
            }
            foreach (var o in oars)
            {
                o.dips -= dt;
                var blade = root.InverseTransformPoint(o.at.TransformPoint(V(0f, 0f, BladeAt)));
                var wet = laid >= 1f && blade.y < Water - 0.02f;
                if (wet != o.wet && laid >= 1f && o.dips < 0f)
                {
                    o.dips = 0.5f;
                    Ring(V(blade.x, Water, blade.z), wet ? 0.30f : 0.16f);
                    // The two go in together: heard as one. Water and nothing else: a dull tap at every stroke was heard as steps.
                    if (wet && (o.side > 0f || o.hand >= 0))
                    {
                        var c = Clip("oar-" + chance.Next(3));
                        var at = o.hand >= 0 ? V(blade.x, Water, blade.z) : V(spot.x, Water, spot.y);
                        if (c != null) say?.Invoke(c, root.TransformPoint(at), 0.2f, Chance(0.92f, 1.06f), 1.6f);
                    }
                    if (wet && o.hand >= 0) ctx.feel?.Invoke(o.hand, 0.3f, 0.05f);
                }
                o.wet = wet;
            }
        }
    }
}
