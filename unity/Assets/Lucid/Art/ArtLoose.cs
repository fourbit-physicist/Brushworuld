using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Art
{
    /// Things that lie loose in a place and can be picked up, carried and thrown. They have weight: let go,
    /// a thing falls, tumbles and comes to rest, and a thrown one flies as the hand threw it. A thing out of
    /// arm's reach comes to the hand that points at it and closes, so nobody has to bend to the floor.
    public sealed class ArtLoose
    {
        public sealed class Thing
        {
            public string id;
            public Rigidbody body;
            public float radius;
            /// Carried the right way up, as a lantern hangs from its ring. Otherwise it keeps the turn it was taken with.
            public bool upright;
            /// Where on the thing the hand holds it, in the thing's own frame.
            public Vector3 handle;
            /// 0 the left hand, 1 the right, -1 nobody's.
            public int hand = -1;
            /// True from the moment it is thrown until it lies still again.
            public bool thrown;
            internal Vector3 was;
            internal Quaternion turn = Quaternion.identity;
            internal bool coming;
            public bool Held => hand >= 0;
            public Vector3 Position => body.transform.position;
        }

        /// How near a hand must be to take a thing, how far away a thing may be called from, and how truly
        /// the hand must point at it (the cosine of ten degrees).
        const float Near = 0.14f, Far = 3.5f, Aim = 0.985f;

        readonly List<Thing> things = new List<Thing>();
        readonly bool[] shut = new bool[2];
        readonly Thing[] inHand = new Thing[2];
        readonly Func<Vector3, float> floor;

        /// A thrown thing struck something: which, where, and how hard (the change in its speed, meters a second).
        public Action<Thing, Vector3, float> Knocked;
        /// A hand took a thing, or let it go: which thing and which hand.
        public Action<Thing, int> Taken, Dropped;
        public IReadOnlyList<Thing> All => things;

        /// `floor` gives the height of the ground under a point of the world, so nothing is ever lost below it.
        public ArtLoose(Func<Vector3, float> floor) => this.floor = floor;

        /// Make a built object loose. Its solid shape is a box of `size` around `center`, in its own frame:
        /// a box comes to rest on a slope where a ball would roll to the bottom of the valley.
        public Thing Add(string id, GameObject made, float mass, Vector3 size, Vector3 center, bool upright = false, Vector3 handle = default)
        {
            var box = made.AddComponent<BoxCollider>();
            box.size = size;
            box.center = center;
            var body = made.AddComponent<Rigidbody>();
            body.mass = mass;
            body.angularDamping = 1.2f;
            body.linearDamping = 0.05f;
            // A stone is small and the ground is one thin sheet: without this a hard throw passes through it.
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            var thing = new Thing { id = id, body = body, radius = size.magnitude * 0.5f, upright = upright, handle = handle };
            things.Add(thing);
            return thing;
        }

        public Thing Find(string id) => things.Find(t => t.id == id);

        public void Tick(ArtContext ctx)
        {
            Hand(0, ctx.left, ctx.deltaTime);
            Hand(1, ctx.right, ctx.deltaTime);
            foreach (var t in things)
            {
                if (t.Held) continue;
                var speed = t.body.linearVelocity;
                if (t.thrown)
                {
                    // Falling changes a thing's speed a little each moment; striking something changes it at once.
                    var jolt = (speed - t.was).magnitude;
                    if (jolt > 1.5f + 15f * ctx.deltaTime) Knocked?.Invoke(t, t.Position, jolt);
                    if (speed.sqrMagnitude < 0.02f) t.thrown = false;
                }
                t.was = speed;
                var at = t.Position;
                var low = floor(at);
                if (at.y > low - 1f) continue;
                t.body.transform.position = new Vector3(at.x, low + t.radius + 0.05f, at.z);
                t.body.linearVelocity = Vector3.zero;
                t.body.angularVelocity = Vector3.zero;
                t.thrown = false;
            }
        }

        void Hand(int h, ArtHand hand, float dt)
        {
            var closed = hand.tracked && hand.grip > (shut[h] ? 0.35f : 0.55f);
            if (closed && !shut[h]) Take(h, hand);
            else if (!closed && shut[h] && inHand[h] != null) Release(h, hand);
            shut[h] = closed;
            var t = inHand[h];
            if (t == null) return;
            var turn = t.upright ? Quaternion.Euler(0f, hand.rotation.eulerAngles.y, 0f) : hand.rotation * t.turn;
            var to = hand.position - turn * t.handle;
            if (t.coming)
            {
                // It flies to the hand rather than appearing in it, so the eye can follow where it went.
                var from = t.Position;
                to = Vector3.MoveTowards(from, to, 12f * Mathf.Max(dt, 0.001f));
                t.coming = (to - (hand.position - turn * t.handle)).sqrMagnitude > 1e-5f;
            }
            t.body.transform.SetPositionAndRotation(to, turn);
        }

        void Take(int h, ArtHand hand)
        {
            Thing best = null;
            var nearest = float.MaxValue;
            var called = false;
            foreach (var t in things)
            {
                if (t.Held) continue;
                var gap = Vector3.Distance(t.body.worldCenterOfMass, hand.position) - t.radius;
                if (gap >= Near || gap >= nearest) continue;
                best = t;
                nearest = gap;
            }
            if (best == null)
            {
                var aim = hand.rotation * Vector3.forward;
                foreach (var t in things)
                {
                    if (t.Held) continue;
                    var to = t.body.worldCenterOfMass - hand.position;
                    var far = to.magnitude;
                    if (far > Far || far < 1e-3f || far >= nearest || Vector3.Dot(to / far, aim) < Aim) continue;
                    // Not through a wall.
                    if (Physics.Linecast(hand.position, t.body.worldCenterOfMass, out var hit, ~0, QueryTriggerInteraction.Ignore) && hit.rigidbody != t.body) continue;
                    best = t;
                    nearest = far;
                    called = true;
                }
            }
            if (best == null) return;
            best.hand = h;
            inHand[h] = best;
            best.body.isKinematic = true;
            best.thrown = false;
            best.turn = Quaternion.Inverse(hand.rotation) * best.body.transform.rotation;
            best.coming = called;
            Taken?.Invoke(best, h);
        }

        void Release(int h, ArtHand hand)
        {
            var t = inHand[h];
            inHand[h] = null;
            t.hand = -1;
            t.coming = false;
            t.body.isKinematic = false;
            var speed = Vector3.ClampMagnitude(hand.velocity, 14f);
            t.body.linearVelocity = speed;
            // A thrown thing tumbles the way it was thrown; a lantern set down does not spin.
            t.body.angularVelocity = t.upright ? Vector3.zero : new Vector3(speed.z, 0f, -speed.x) * 2f;
            t.thrown = speed.magnitude > 1.2f;
            t.was = speed;
            Dropped?.Invoke(t, h);
        }

        /// Out of whatever hand has it and back to a place, where it lies until it is taken again.
        public void Back(Thing t, Vector3 to)
        {
            if (t.hand >= 0) inHand[t.hand] = null;
            t.hand = -1;
            t.coming = t.thrown = false;
            t.body.isKinematic = true;
            t.body.transform.SetPositionAndRotation(to, Quaternion.identity);
        }

        /// Put everything down, as when the place is left with something still in hand.
        public void Leave()
        {
            for (var h = 0; h < 2; h++) inHand[h] = null;
            things.Clear();
        }
    }
}
