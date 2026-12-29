using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Art
{
    /// A place with something in it that notices a hand.
    public interface IArtTouched
    {
        ArtTouch Softs { get; }
    }

    /// Animals and people that notice a hand. Each soft thing is a round limb between two points that move with it. A palm
    /// laid on it and drawn along it is a stroke: the thing is told how much it is being stroked and where, and the hand feels
    /// the coat go by as small ticks, more of them the faster it moves. On a pane of glass a tap strokes it a while instead.
    public sealed class ArtTouch
    {
        public sealed class Soft
        {
            public string id;
            public Transform on;
            public Vector3 from, to;
            public float radius;
            /// How much it is being petted, 0 to 1. It rises in half a second and ebbs over two.
            public float Pet { get; internal set; }
            /// A hand lies on it now, which one (-1: a finger on glass), and where that is in the world.
            public bool Touched { get; internal set; }
            public int Hand { get; internal set; }
            public Vector3 At { get; internal set; }
            /// How far hands have been drawn along it since the place was made, in meters.
            public float Stroked { get; internal set; }

            internal readonly Vector3[] was = new Vector3[2];
            internal readonly bool[] held = new bool[2];
            internal float ticked, swished, glass;

            /// The nearest point of its middle line.
            public Vector3 Core(Vector3 world)
            {
                Vector3 a = on.TransformPoint(from), b = on.TransformPoint(to), d = b - a;
                return a + d * Mathf.Clamp01(Vector3.Dot(world - a, d) / Mathf.Max(d.sqrMagnitude, 1e-6f));
            }
        }

        /// A palm is this thick, and nobody can see to the millimeter where a controller ends.
        const float Palm = 0.075f;
        const float Tick = 0.028f, Swish = 0.16f, GlassReach = 3.5f, GlassLasts = 2.6f;

        readonly List<Soft> all = new List<Soft>();
        /// A hand has been drawn far enough along something to be heard: the thing, and how fast, in meters a second.
        public System.Action<Soft, float> Brushed;

        public Soft Add(string id, Transform on, Vector3 from, Vector3 to, float radius)
        {
            var s = new Soft { id = id, on = on, from = from, to = to, radius = radius };
            all.Add(s);
            return s;
        }

        /// A hand lies on something, or did a moment ago: no time for rings and names.
        public bool Busy => Taken || all.Exists(s => s.Touched || s.Pet > 0.15f);
        /// Set by a place while a hand is at work there with something it holds.
        public bool Taken;

        public Soft Find(string id) => all.Find(s => s.id == id);
        /// The one of that name nearest to a point: there may be five hens.
        public Soft Near(string id, Vector3 to)
        {
            Soft best = null;
            foreach (var s in all)
                if (s.id == id && (best == null || (s.Core(to) - to).sqrMagnitude < (best.Core(to) - to).sqrMagnitude)) best = s;
            return best;
        }

        public void Clear()
        {
            all.Clear();
            Taken = false;
        }

        /// The nearest hand to a point, if one is within reach of it.
        public static bool Offered(ArtContext ctx, Vector3 world, float within, out Vector3 hand)
        {
            hand = default;
            // Said outright, not found by comparing the distance with itself: a number kept and one just reckoned can differ in their last digit.
            var found = false;
            var best = within * within;
            foreach (var h in new[] { ctx.left, ctx.right })
            {
                if (!h.tracked || h.grip > 0.55f || (h.position - world).sqrMagnitude > best) continue;
                best = (h.position - world).sqrMagnitude;
                hand = h.position;
                found = true;
            }
            return found;
        }

        /// An open hand held low and out toward something farther off, the way one calls a dog. A hand that hangs at one's
        /// side is not out, and does not call.
        public static bool Beckons(ArtContext ctx, Vector3 world, float within)
        {
            var to = world - ctx.head.position;
            to.y = 0f;
            if (to.sqrMagnitude > within * within) return false;
            foreach (var h in new[] { ctx.left, ctx.right })
            {
                if (!h.tracked || h.grip > 0.55f || h.position.y - world.y > 0.95f) continue;
                var reach = h.position - ctx.head.position;
                reach.y = 0f;
                if (Vector3.Dot(reach, to.normalized) > 0.28f) return true;
            }
            return false;
        }

        public void Move(ArtContext ctx)
        {
            var dt = ctx.deltaTime;
            Soft tapped = null;
            if (ArtLevel.Flat && ctx.pointing && ctx.select) tapped = Under(ctx.pointerOrigin, ctx.pointerDirection.normalized);
            foreach (var s in all)
            {
                s.Touched = false;
                var speed = 0f;
                for (var h = 0; h < 2; h++)
                {
                    var hand = h == 0 ? ctx.left : ctx.right;
                    // A closed hand holds something: it does not pet.
                    var on = hand.tracked && hand.grip < 0.55f && (hand.position - s.Core(hand.position)).magnitude < s.radius + Palm;
                    if (!on)
                    {
                        s.held[h] = false;
                        continue;
                    }
                    // Measured on the animal itself, so that neither its own moving nor the person's walking is a stroke.
                    var here = s.on.InverseTransformPoint(hand.position);
                    var went = s.held[h] ? (here - s.was[h]).magnitude : 0f;
                    s.was[h] = here;
                    if (!s.held[h]) ctx.feel?.Invoke(h, 0.16f, 0.03f);
                    s.held[h] = true;
                    s.Touched = true;
                    s.Hand = h;
                    s.At = hand.position;
                    var fast = dt > 0f ? went / dt : 0f;
                    speed = Mathf.Max(speed, fast);
                    Drawn(s, went, fast);
                    if (s.ticked < Tick) continue;
                    s.ticked = 0f;
                    ctx.feel?.Invoke(h, Mathf.Lerp(0.06f, 0.20f, Mathf.Clamp01(fast)), 0.012f);
                }
                if (s == tapped) s.glass = GlassLasts;
                if (s.glass > 0f)
                {
                    s.glass -= dt;
                    var k = 0.5f - 0.5f * Mathf.Cos(s.glass * 4f);
                    var at = s.on.TransformPoint(Vector3.Lerp(s.from, s.to, k)) + Vector3.up * s.radius;
                    s.Touched = true;
                    s.Hand = -1;
                    s.At = at;
                    speed = 0.4f;
                    Drawn(s, 0.4f * dt, 0.4f);
                }
                // A hand that only lies there is nice; one that strokes is better.
                var want = s.Touched ? Mathf.Lerp(0.45f, 1f, Mathf.Clamp01(speed / 0.15f)) : 0f;
                s.Pet = Mathf.MoveTowards(s.Pet, want, dt * (want > s.Pet ? 2f : 0.5f));
            }
        }

        void Drawn(Soft s, float went, float fast)
        {
            s.Stroked += went;
            s.ticked += went;
            s.swished += went;
            if (s.swished < Swish) return;
            s.swished = 0f;
            Brushed?.Invoke(s, fast);
        }

        Soft Under(Vector3 from, Vector3 way)
        {
            Soft best = null;
            var nearest = GlassReach;
            foreach (var s in all)
                for (var k = 0; k <= 6; k++)
                {
                    var p = s.on.TransformPoint(Vector3.Lerp(s.from, s.to, k / 6f));
                    var far = Vector3.Dot(p - from, way);
                    if (far <= 0f || far >= nearest || (from + way * far - p).magnitude > s.radius + 0.06f) continue;
                    nearest = far;
                    best = s;
                }
            return best;
        }
    }
}
