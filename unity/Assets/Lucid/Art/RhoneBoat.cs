using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Art
{
    /// Out on the river at night, in the smaller of his two boats. One walks aboard over a plank from the bank, past the two
    /// who are out walking, and stands at its open end with the mast behind. It is rowed out to the middle of the river and lies
    /// still there, for as long as one likes to look around; a stick, or a press on the water, takes it somewhere else, and a
    /// press on the bank takes it home. Once it has left the bank the water shows every large star that hangs over it, in strokes.
    /// The plank and the oars are in RhoneOars.cs.
    ///
    /// It has to be easy on whoever wears it. The person is moved and never turned, always at one height, and slower than a
    /// walk. The boat swings around the spot they stand on, so a turn does not carry them sideways, and it goes only as far as
    /// they really went: where the app holds them still, the boat lies still with them.
    public sealed partial class Rhone : IArtCarries
    {
        /// Where one stands in it, along its length, and how high its boards lie over the water.
        const float SpotAlong = -1.45f, Deck = 0.145f;
        const float Drifts = 0.75f, Rows = 1.05f, Docks = 0.45f, Gather = 0.28f, Turns = 9f;
        const float HomeYaw = 4f;
        static readonly Vector3 HomePlace = new Vector3(-0.75f, Water + 0.04f, 21.3f);

        /// The open river she may be taken over: clear of both banks, of the sand and of the other boat.
        static readonly Vector2 Open_ = new Vector2(2f, 51f);
        const float OpenWide = 21f;
        /// Out past the end of the other boat, then clear of it, and to the middle: the gold to the left, the Bear ahead, the dark to the right.
        static readonly Vector2 Mouth = new Vector2(-9f, 21.7f), Past = new Vector2(-9f, 34f), Middle_ = new Vector2(2f, 51f);
        /// How long she waits at the bank with someone aboard, in seconds: the time it takes to find one's feet and put the oars out.
        const float Waits = 4f;

        /// Someone is in the boat. While this is so the place carries them, and nobody else should move them or let the place go.
        public bool Afloat { get; private set; }
        /// The spot they stand on, and how fast it goes over the water, in meters a second.
        public Vector3 Spot => V(spot.x, Water + Deck, spot.y);
        public float Sails => flow.magnitude;
        public bool Moored => !boatOut;

        readonly List<Vector2> course = new List<Vector2>();
        Vector2 spot, flow, stoodAt;
        float boatYaw = HomeYaw, reflects, idles;
        /// `docks`: past the mouth on the way home, where she keeps her heading and backs in.
        bool boatOut, docks, hasBoat, held;

        /// From the way she goes to how she is turned: the end one stands at goes first.
        static float Heading(Vector2 way) => Mathf.Atan2(way.y, -way.x) * Mathf.Rad2Deg;
        static Vector2 Onto(float yaw) { var p = Quaternion.Euler(0f, yaw, 0f) * V(SpotAlong, 0f, 0f); return W(p.x, p.z); }
        static readonly Vector2 HomeSpot = W(HomePlace.x, HomePlace.z) + Onto(HomeYaw);

        void ReadyBoat()
        {
            hasBoat = true;
            MakeOars();
            MakePlank();
            Berth();
        }

        /// Back at her post, tied up.
        void Berth()
        {
            Afloat = boatOut = docks = ashore = false;
            rowed = 0f;
            course.Clear();
            spot = HomeSpot;
            flow = Vector2.zero;
            boatYaw = HomeYaw;
            Lies();
        }

        void Lies()
        {
            if (boats.Count == 0) return;
            var from = Onto(boatYaw);
            boats[0].place = V(spot.x - from.x, HomePlace.y, spot.y - from.y);
            boats[0].yaw = boatYaw;
            foreach (var line in lines)
                if (line.boat == boats[0].at && line.rope.gameObject.activeSelf == boatOut) line.rope.gameObject.SetActive(!boatOut);
        }

        /// The boards under the feet, for whoever stands or drops something there.
        bool OnBoards(float x, float z) => hasBoat && (x - spot.x) * (x - spot.x) + (z - spot.y) * (z - spot.y) < 0.36f;

        static bool Clear_(Vector2 p) => (p - Open_).sqrMagnitude < OpenWide * OpenWide;
        /// She may coast a little past the edge. A stick still works there, or she would lie there for good.
        static bool Rowable(Vector2 p) => (p - Open_).sqrMagnitude < (OpenWide + 2f) * (OpenWide + 2f);
        /// The nearest spot to `to` that lies `within` the open river's edge. It is round, so whoever goes straight from one such spot to another stays in it.
        static Vector2 Kept(Vector2 to, float within) => Open_ + Vector2.ClampMagnitude(to - Open_, OpenWide - within);

        /// Where she would be taken by a press on the water there: into the open river, or home for one near the other boat and the bank.
        public void Take(Vector2 to)
        {
            if (!Afloat) return;
            idles = 0f;
            if ((to - HomeSpot).magnitude < 9f) { Homeward(); return; }
            Leaves();
            // The way out leads around the end of the other boat, whatever was asked for.
            if (!Clear_(spot)) course.Add(Past);
            course.Add(Kept(to, 1f));
        }

        void Homeward()
        {
            if (!boatOut) return;
            course.Clear();
            if (docks) { course.Add(HomeSpot); return; }
            if (Clear_(spot)) course.Add(Past);
            course.Add(Mouth);
            course.Add(HomeSpot);
        }

        /// Off the post. From there the mouth comes first.
        void Leaves()
        {
            course.Clear();
            docks = false;
            if (!boatOut || !Clear_(spot) && spot.y < Past.y - 4f && (spot - Mouth).magnitude > 1.5f) course.Add(Mouth);
            boatOut = true;
        }

        /// To the middle of the river.
        void Out_()
        {
            Leaves();
            course.Add(Past);
            course.Add(Middle_);
        }

        protected override bool Carries(ArtContext ctx)
        {
            if (!hasBoat) return false;
            Vector3 stood = ArtWalk.Feet(ctx), here_ = root.InverseTransformPoint(stood);
            var beside = W(here_.x, here_.z) - spot;
            // Someone who steps about in their own room is still aboard, however far that is. Only a jump takes them off.
            var jump = beside - stoodAt;
            if (Afloat && jump.magnitude > 1.2f)
            {
                // A headset that finds its place anew, or is put on again a few steps away, jumps too. Nobody is left standing in the
                // river for that: they are set back where they stood.
                if (jump.magnitude < 6f && !Open(here_.x, here_.z) && (W(here_.x, here_.z) - HomeSpot).magnitude > 0.6f)
                {
                    var back = root.TransformPoint(V(here_.x - jump.x, Spot.y, here_.z - jump.y));
                    // By the app's blink: it takes no step this long, and says no to asking again while the eyes close.
                    if (ctx.move != null) ctx.move(back, ctx.head.eulerAngles.y);
                    else ctx.rig.position += back - stood;
                    return true;
                }
                // They have gone ashore, behind closed eyes: she is back at her post before those open.
                Berth();
                return false;
            }
            if (!Afloat)
            {
                // Whoever comes over the plank is seen all the way to the spot; whoever comes by its marker is there at once.
                if ((ashore || beside.magnitude > 0.1f) && Crosses(ctx, stood, here_)) return true;
                ashore = OnTheWay = false;
                if (beside.magnitude > 0.6f || Mathf.Abs(here_.y - Spot.y) > 0.3f) return false;
                Afloat = held = true;
                idles = crosses = 0f;
            }
            stoodAt = beside;
            var dt = Mathf.Min(ctx.deltaTime, 0.05f);
            Steer(ctx, dt);
            Sail(dt);
            // The person first, and she as far as they went.
            var by = flow * dt;
            var to = root.TransformPoint(V(here_.x + by.x, Spot.y, here_.z + by.y));
            if ((to - stood).sqrMagnitude > 1e-10f)
            {
                if (ctx.step != null) ctx.step(to);
                else ctx.rig.position += to - stood;
                var went = root.InverseTransformPoint(ArtWalk.Feet(ctx)) - here_;
                spot += W(went.x, went.z);
            }
            Lies();
            return true;
        }

        void Steer(ArtContext ctx, float dt)
        {
            idles += dt;
            rowed -= dt;
            // A press on the river: there, please.
            if (ctx.pointing && ctx.select && !ctx.taken && !touch.Busy)
            {
                Vector3 from = root.InverseTransformPoint(ctx.pointerOrigin), way = root.InverseTransformDirection(ctx.pointerDirection).normalized;
                if (way.y < -0.01f)
                {
                    var at = from + way * ((Water - from.y) / way.y);
                    var on = W(at.x, at.z);
                    if (Wet(at) && (on - spot).magnitude > 2f && (at - from).magnitude < 90f) { Take(on); return; }
                }
            }
            // The stick rows her to where they look, as it walks them on land. In the narrows by the bank she finds her own way.
            // Pulling at the oars does the same, but while she has somewhere to go she goes on there, only faster.
            // The push that brought one aboard is not yet one to leave: the stick has to have been let go.
            held &= ctx.walk.magnitude > 0.15f;
            var pulls = Mathf.Max(ctx.walk.y > 0.15f && !held ? Mathf.Min(1f, ctx.walk.y) : 0f, rowed > 0f ? 1f : 0f);
            var look = root.InverseTransformDirection(ctx.head.forward);
            var flat = W(look.x, look.z);
            if (pulls > 0f && !boatOut)
            {
                idles = 0f;
                // Tied up, a step toward the plank is a step ashore.
                if (rowed <= 0f && Vector2.Dot(flat.normalized, (Rest - HomeSpot).normalized) > 0.64f) { Berth(); ashore = true; return; }
                Out_();
                return;
            }
            if (rowed > 0f && ctx.walk.y <= 0.15f && course.Count > 0) { idles = 0f; return; }
            if (pulls > 0f && Rowable(spot))
            {
                if (flat.sqrMagnitude > 0.01f)
                {
                    idles = 0f;
                    docks = false;
                    course.Clear();
                    course.Add(Kept(spot + flat.normalized * (6f * pulls), 2f));
                }
                return;
            }
            // A moment to find one's feet, and then she goes by herself. Home again, she waits to be asked; and out on the river
            // she lies still for as long as they like.
            if (!boatOut && idles > Waits) Out_();
        }

        void Sail(float dt)
        {
            var want = Vector2.zero;
            var turnTo = boatYaw;
            if (course.Count > 0)
            {
                var to = course[0] - spot;
                var last = course.Count == 1;
                // The stick and a hand on an oar ask for more.
                var may = docks ? Docks : idles < 0.2f ? Rows : Drifts;
                if (docks) turnTo = HomeYaw;
                else if (to.sqrMagnitude > 0.04f) turnTo = Heading(to);
                var askew = Mathf.Abs(Mathf.DeltaAngle(boatYaw, turnTo));
                // Broadside on she hardly moves; and she backs in only once she lies along the other boat.
                may *= docks ? (askew < 3f ? 1f : 0f) : Mathf.Lerp(1f, 0.35f, Mathf.InverseLerp(25f, 100f, askew));
                var stops = last || course[0] == Mouth && course.Count == 2;
                if (stops) may = Mathf.Min(may, Mathf.Sqrt(2f * Gather * to.magnitude));
                want = to.normalized * may;
                if (to.magnitude < (stops ? 0.06f : 4f))
                {
                    course.RemoveAt(0);
                    if (last)
                    {
                        if (docks) { boatOut = docks = false; idles = float.NegativeInfinity; }
                        want = Vector2.zero;
                    }
                    else if (stops) { docks = true; want = Vector2.zero; }
                }
            }
            flow = Vector2.MoveTowards(flow, want, Gather * dt);
            boatYaw = Mathf.MoveTowardsAngle(boatYaw, turnTo, Turns * dt * (docks ? 1f : Mathf.Clamp01(0.25f + flow.magnitude / Drifts)));
        }

        /// The stars come onto the water. What the oars do, and how it sounds, is in `Row`.
        void Lap(float dt)
        {
            // The stars come onto the water as she leaves the bank. Seen from the quay it stays the river he painted.
            var out_ = Afloat ? Smooth(3f, 16f, (spot - HomeSpot).magnitude) : 0f;
            reflects = Afloat ? Mathf.MoveTowards(reflects, out_, dt * 0.25f) : 0f;
        }

        // ---- the stars on the water ----

        const int Mirrored = 32;
        readonly Vector4[] mirror = new Vector4[Mirrored];
        /// The largest of them, the Bear he painted always among them.
        readonly List<int> bright = new List<int>();
        /// For a test: how far the stars have come onto the water, and the way down to one of them.
        public float Reflects => reflects;
        public Vector3 MirrorOf(int i) => mirror[i];

        void Brighten()
        {
            bright.Clear();
            for (var i = 0; i < sown.Count; i++) bright.Add(i);
            bright.Sort((a, b) => (b < 7 ? 9f : sown[b].wide).CompareTo(a < 7 ? 9f : sown[a].wide));
            if (bright.Count > Mirrored) bright.RemoveRange(Mirrored, bright.Count - Mirrored);
        }

        /// The river is a mirror lying down: a star shows in it where the same star, as far below the water as it hangs above, would be seen.
        void Mirror(Vector3 head)
        {
            var ahead = root.TransformDirection(Vector3.forward);
            Shader.SetGlobalVector("_RhoneTune", new Vector4(root.TransformPoint(V(0f, Water, 0f)).y, ahead.x, ahead.z, reflects));
            if (reflects <= 0f) return;
            for (var i = 0; i < Mirrored; i++)
            {
                if (i >= bright.Count) { mirror[i] = Vector4.zero; continue; }
                var s = sown[bright[i]];
                var at = Painter + s.way * s.far;
                at.y = 2f * Water - at.y;
                var way = root.TransformDirection((at - head).normalized);
                mirror[i] = new Vector4(way.x, way.y, way.z, s.wide);
            }
            Shader.SetGlobalVectorArray("_RhoneStar", mirror);
        }

        void LeaveBoat()
        {
            hasBoat = Afloat = boatOut = docks = ashore = false;
            rowed = 0f;
            oars.Clear();
            course.Clear();
            bright.Clear();
            spot = HomeSpot;
            flow = Vector2.zero;
            boatYaw = HomeYaw;
            reflects = 0f;
        }
    }
}
