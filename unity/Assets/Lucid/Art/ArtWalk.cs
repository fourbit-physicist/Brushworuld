using System;
using UnityEngine;

namespace Lucid.Art
{
    /// Walking through a place with a stick, at a walking pace: over the place's own ground, stopped by what is
    /// solid and sliding along it. It also keeps the feet on the ground when the person walks across their own
    /// room, so a step downhill is a step down. Turning is the app's; this only ever moves the feet.
    public sealed class ArtWalk
    {
        /// Meters a second with the stick pushed all the way: an easy walk. Nobody has yet walked in Lucid with a headset
        /// on, and smooth movement is what most often makes people ill, so it starts slow.
        public float Pace = 1.5f;
        /// A person, for what they can pass: this wide, and whatever is lower than a knee is stepped over.
        public const float Wide = 0.25f, Knee = 0.45f, Tall = 1.7f;
        const float Skin = 0.03f, Dead = 0.15f;

        static readonly RaycastHit[] hits = new RaycastHit[12];
        readonly Transform root;
        readonly Func<float, float, float> ground;
        readonly Func<float, float, bool> open;
        Vector3 pace;

        /// How fast the person is walking now, in meters a second, and how far they have walked in all.
        public float Speed => pace.magnitude;
        public float Walked { get; private set; }

        /// `ground` gives the height of the land and `open` says whether a spot may be walked to, both in the
        /// place's own frame.
        public ArtWalk(Transform root, Func<float, float, float> ground, Func<float, float, bool> open)
        {
            this.root = root;
            this.ground = ground;
            this.open = open;
        }

        /// The point on the ground under the person's head, in the world.
        public static Vector3 Feet(ArtContext ctx) => new Vector3(ctx.head.position.x, ctx.rig.position.y, ctx.head.position.z);

        public void Tick(ArtContext ctx)
        {
            if (ctx.rig == null || ctx.head == null) return;
            var dt = Mathf.Min(ctx.deltaTime, 0.05f);
            // The stick is read against where the person looks, flat on the ground.
            var ahead = ctx.head.forward;
            ahead.y = 0f;
            if (ahead.sqrMagnitude < 0.01f) ahead = ctx.head.up * (ctx.head.forward.y > 0f ? -1f : 1f);
            ahead.y = 0f;
            ahead.Normalize();
            var side = new Vector3(ahead.z, 0f, -ahead.x);
            var stick = Vector2.ClampMagnitude(ctx.walk, 1f);
            if (stick.magnitude < Dead) stick = Vector2.zero;
            // A third of a second to reach a walk and to stop: slow enough not to lurch, quick enough to obey.
            pace = Vector3.MoveTowards(pace, (ahead * stick.y + side * stick.x) * Pace, dt * Pace * 3.3f);

            var feet = Feet(ctx);
            var to = feet;
            if (pace.sqrMagnitude > 1e-6f && dt > 0f)
            {
                var step = Slide(feet, pace * dt, Wide, Knee, Tall);
                var there = root.InverseTransformPoint(feet + step);
                if (!open(there.x, there.z))
                {
                    // The land goes on; the walking stops. Along the edge is still allowed.
                    var here = root.InverseTransformPoint(feet);
                    var outward = new Vector3(here.x, 0f, here.z).normalized;
                    var along = root.InverseTransformVector(step);
                    along -= outward * Mathf.Max(0f, Vector3.Dot(along, outward));
                    there = here + along;
                    step = open(there.x, there.z) ? root.TransformVector(along) : Vector3.zero;
                }
                to = feet + step;
                Walked += new Vector2(step.x, step.z).magnitude;
                if (step.sqrMagnitude < 1e-10f) pace = Vector3.zero;
            }
            var local = root.InverseTransformPoint(to);
            local.y = ground(local.x, local.z);
            to = root.TransformPoint(local);
            if ((to - feet).sqrMagnitude < 1e-10f) return;
            if (ctx.step != null) ctx.step(to);
            else ctx.rig.position += to - feet;
        }

        /// As much of a step as nothing solid stands in the way of. Against a wall the step turns along it.
        /// Loose things never stop anyone: only what does not move does.
        public static Vector3 Slide(Vector3 feet, Vector3 move, float wide, float knee, float tall)
        {
            move.y = 0f;
            if (!Stopped(feet, move, wide, knee, tall, out var free, out var wall)) return move;
            var rest = move - free;
            rest -= wall * Vector3.Dot(rest, wall);
            var turned = free + rest;
            return Stopped(feet, turned, wide, knee, tall, out var short_, out _) ? short_ : turned;
        }

        static bool Stopped(Vector3 feet, Vector3 move, float wide, float knee, float tall, out Vector3 free, out Vector3 wall)
        {
            free = move;
            wall = Vector3.zero;
            var far = move.magnitude;
            if (far < 1e-6f) return false;
            var way = move / far;
            Vector3 low = feet + Vector3.up * (knee + wide), high = feet + Vector3.up * Mathf.Max(tall - wide, knee + wide);
            var count = Physics.CapsuleCastNonAlloc(low, high, wide, way, hits, far + Skin, ~0, QueryTriggerInteraction.Ignore);
            var nearest = float.MaxValue;
            for (var i = 0; i < count; i++)
            {
                var hit = hits[i];
                // Already inside something (distance 0, no point): walking out of it is always allowed.
                if (hit.rigidbody != null || (hit.distance <= 0f && hit.point == Vector3.zero)) continue;
                var flat = new Vector3(hit.normal.x, 0f, hit.normal.z);
                // A slope a person can climb is ground, not a wall.
                if (hit.distance >= nearest || hit.normal.y > 0.6f || flat.sqrMagnitude < 1e-4f) continue;
                nearest = hit.distance;
                wall = flat.normalized;
            }
            if (nearest == float.MaxValue) return false;
            free = way * Mathf.Max(nearest - Skin, 0f);
            return true;
        }
    }
}
