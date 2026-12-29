using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Art
{
    /// Who is there: Lisa, whose smile is there as long as one does not look straight at it.
    public sealed partial class MonaLisa
    {
        // ---- Lisa ----

        /// Where she sits, and what she sits on is 0.36 m up.
        public static readonly Vector3 Sitter = new Vector3(0.015f, 0.36f, 1.95f);
        const float Turned_ = 222f;
        Transform lisa, lisaSelf, lisaTurn, lisaHead;
        ArtTouch.Soft lisaShoulder, lisaHair;
        float smile = 1f, lisaYaw, lisaNod, lisaSeen, lisaMet, lisaRound;
        Vector2 lisaGaze;
        public Transform LisaHead => lisaHead;
        public Vector3 LisaMouth => lisaHead.TransformPoint(Seen(449f, 464f, 1.866f) - LisaNeck);
        public Vector3 LisaShoulder => lisaTurn.TransformPoint(Seen(800f, 760f, 1.90f) - LisaSpine);
        public float Smile => smile;
        IEnumerable<string> MakeLisa()
        {
            lisa = Pivot(living, "Lisa", Sitter);
            var turn = Quaternion.Euler(0f, Turned_, 0f);
            lisa.localRotation = turn;
            // All of her, down to her hem on the boards, in the painter's own frame.
            lisaSelf = Pivot(living, "Likeness", Vector3.zero);
            lisaTurn = Pivot(lisaSelf, "Shoulders", LisaSpine);
            lisaHead = Pivot(lisaTurn, "Head", LisaNeck - LisaSpine);
            foreach (var one in Likeness(lisaSelf)) yield return one;
            lisaHair = touch.Add("hair", lisaHead, Seen(560f, 190f, 1.98f) - LisaNeck, Seen(650f, 440f, 1.99f) - LisaNeck, 0.075f);
            Solid_(lisa, 0.05f, 1.35f, 0.22f);
            lisaShoulder = touch.Add("lisa", lisaTurn, Seen(230f, 800f, 1.95f) - LisaSpine, Seen(850f, 800f, 1.95f) - LisaSpine, 0.085f);
        }

        static Vector4 V4(float deep) => new Vector4(deep, 0f, 0f, 0f);

        /// A round thing along any line, smooth through its points, closed at its end.
        static void Tube(ArtMesh m, string look, Vector3[] line, Vector2[] size)
        {
            var sizes = System.Array.ConvertAll(size, r => (Vector3)r);
            int last = line.Length - 1, steps = last * 4;
            var c = new Vector3[steps + 2];
            for (var j = 0; j <= steps; j++) c[j] = ArtMesh.Through(line, (float)j / steps * last);
            c[steps + 1] = c[steps] + (c[steps] - c[steps - 1]).normalized * size[last].x;
            Vector3 x = Vector3.Cross(c[1] - c[0], Mathf.Abs((c[1] - c[0]).normalized.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            var xs = new Vector3[steps + 2]; var ys = new Vector3[steps + 2];
            for (var j = 0; j <= steps + 1; j++) { var d = (c[Mathf.Min(j + 1, steps + 1)] - c[Mathf.Max(j - 1, 0)]).normalized; xs[j] = x = Vector3.ProjectOnPlane(x, d).normalized; ys[j] = Vector3.Cross(d, x); }
            m.Grid(look, 16, steps + 1, (u, v) =>
            {
                var j = Mathf.RoundToInt(v * (steps + 1));
                Vector2 r = j > steps ? Vector2.zero : (Vector2)ArtMesh.Through(sizes, (float)j / steps * last);
                float a = u * 6.28318f;
                return c[j] + xs[j] * (Mathf.Cos(a) * r.x) + ys[j] * (Mathf.Sin(a) * r.y);
            }, (u, v) => new Vector2(u * 0.05f, v * 0.1f), p =>
            {
                var best = 0;
                for (var j = 1; j <= steps; j++) if ((c[j] - p).sqrMagnitude < (c[best] - p).sqrMagnitude) best = j;
                var o = p - c[best];
                return o.sqrMagnitude > 1e-12f ? o : c[steps + 1] - c[steps];
            });
        }

        /// Gives her face its other expression, worked out beside the picture once the face itself is there.
        /// Seen from the corner of the eye the soft shadows at her mouth curve upward; looked at straight they do not. So here
        /// the smile goes while one looks at her mouth, and comes back when one looks at her eyes or away.
        void Sit(bool there, float dt, Vector3 head)
        {
            var mouth = root.InverseTransformPoint(LisaMouth);
            var off = Vector3.Angle(gaze, mouth - head);
            var near_ = (mouth - head).magnitude;
            // Her eyes are 7 cm above her mouth: from the easel, about two degrees.
            var on = there && near_ < 7f && off < Mathf.Clamp(2.2f / Mathf.Max(near_, 0.4f), 0.9f, 3.2f);
            smile = Mathf.MoveTowards(smile, on ? 0f : 1f, dt * (on ? 0.8f : 0.45f));
            Smile_(Smooth(0f, 1f, smile));
            if (lisaShoulder.Touched || lisaHair.Touched) lisaSeen = 4f;
            lisaSeen -= dt;
            lisaMet = Mathf.MoveTowards(lisaMet, lisaSeen > 0f ? 1f : 0f, dt * 1.1f);
            var easel = V(0f, 1.62f, 0f) - Seen(452f, 345f, 1.88f);
            var fromEasel = Mathf.Atan2(easel.x, -easel.z) * Mathf.Rad2Deg;
            // Her eyes go with whoever is there, and her head a little. Seen from the easel both are as he painted them.
            var me = (here ? head : V(0f, eye, 0f)) - Seen(452f, 345f, 1.88f);
            float ahead = Mathf.Max(-me.z, 0.25f), wantYaw = Mathf.Clamp(-Mathf.Atan2(me.x, ahead) * Mathf.Rad2Deg + fromEasel, -84f, 68f), wantNod = Mathf.Clamp(Mathf.Atan2(me.y, new Vector2(me.x, ahead).magnitude) * Mathf.Rad2Deg, -18f, 18f);
            // Nobody turns to one who stands behind her: she looks again to where the painter is, and from there one sees her hair.
            var round_ = Mathf.Abs(Mathf.Atan2(me.x, -me.z)) * Mathf.Rad2Deg;
            var still = Smooth(94f, 116f, round_);
            wantYaw *= 1f - still;
            wantNod *= 1f - still;
            // A sitter turns to whoever walks round her, and only so is she seen as he saw her: shoulders a little, then her
            // head, and her eyes go the rest of the way.
            // He painted her head a third of the way round to her right already, so to the other side she has that much more to
            // go before one sees what he saw, and her neck has the room for it.
            var other = Smooth(8f, 60f, -wantYaw);
            var shoulders = Mathf.Clamp(wantYaw * Mathf.Lerp(0.24f, 0.28f, other), -23f, 15f);
            var follow = Mathf.Lerp(0.52f, 0.66f, other);
            var ease = dt > 0f ? 1f - Mathf.Exp(-dt * 1.6f) : 1f;
            lisaYaw = Mathf.Lerp(lisaYaw, wantYaw * follow, ease);
            lisaNod = Mathf.Lerp(lisaNod, wantNod * Mathf.Lerp(0.16f, 0.34f, Smooth(0f, 1f, lisaMet)), ease);
            lisaRound = Mathf.Lerp(lisaRound, shoulders, dt > 0f ? 1f - Mathf.Exp(-dt * 1.1f) : 1f);
            lisaTurn.localRotation = Quaternion.Euler(0f, lisaRound, 0f);
            lisaHead.localRotation = Quaternion.Euler(lisaNod + 0.3f * Mathf.Sin(clock * 0.37f), lisaYaw + 0.5f * Mathf.Sin(clock * 0.23f), 0.4f * Mathf.Sin(clock * 0.19f));
            // An eye is 12 mm from its middle to its iris, and the panel's units are 0.6 mm there.
            var look = new Vector2(-Mathf.Sin((wantYaw - lisaYaw - lisaRound) * Mathf.Deg2Rad) * 19f, -Mathf.Sin((wantNod - lisaNod) * Mathf.Deg2Rad) * 14f);
            look = new Vector2(Mathf.Clamp(look.x, -6f, 6f), Mathf.Clamp(look.y, -2.2f, 2.2f));
            lisaGaze = Vector2.Lerp(lisaGaze, look, dt > 0f ? 1f - Mathf.Exp(-dt * 9f) : 1f);
            // The lids are down for a tenth of a second and take as long again to come and go.
            var wink = Mathf.Repeat(clock + 2f, 5.3f);
            Shader.SetGlobalVector(LookId, new Vector4(lisaGaze.x, lisaGaze.y, Smooth(0f, 0.08f, wink) * (1f - Smooth(0.15f, 0.30f, wink)), Mathf.Sin(clock * 1.35f)));
            Shader.SetGlobalVector(SpineId, new Vector4(LisaSpine.x, 0f, LisaSpine.z, lisaRound * Mathf.Deg2Rad));
            Shader.SetGlobalVector(NeckId, LisaNeck);
            var turned = lisaHead.localRotation;
            Shader.SetGlobalVector(TurnId, new Vector4(turned.x, turned.y, turned.z, turned.w));
        }

        // ---- every moment ----

        protected override IEnumerable<string> Live(ArtScene s)
        {
            loose = new ArtLoose(at => { var p = root.InverseTransformPoint(at); return root.TransformPoint(V(p.x, Ground(p.x, p.z), p.z)).y; });
            foreach (var one in MakeLisa()) yield return one;
            inWay.Add(V(0.10f, 2.02f, 0.98f));
            yield return "Lisa";
            foreach (var one in LeonardoFaces.Come(Behind, LeonardoFaces.Leonardo, LeonardoFaces.Musician)) yield return one;
            MakeMaster(s);
            inWay.Add(V(Master.x, Master.z, 0.42f));
            inWay.Add(V(s.At("painting").x, s.At("painting").z, 0.40f));
            inWay.Add(V(Twin.x, Twin.z, 0.45f));
            yield return "Leonardo";
            MakePlayer();
            inWay.Add(V(Player.x, Player.z, 0.40f));
            yield return "the player";
            MakeDog();
            yield return "the dog";
            MakeDucks();
            yield return "the ducks";
        }

        protected override void Moment(ArtContext ctx, bool there, Vector3 head)
        {
            var dt = ctx.deltaTime;
            if (there) Rustle(ctx);
            Sit(there, dt, head);
            Paint_(there, dt, head);
            Play(ctx, there, dt, head);
            Attend(ctx, there);
            Swim(ctx, there);
            Hear(ctx);
        }

        public override bool Follow(string element, out Vector3 at)
        {
            at = default;
            if (!here) return false;
            if (element == "lisa") at = Seen(460f, 1275f, 1.62f);   // her hands, so that no ring lies on her face
            else if (element == "leonardo") at = Master + Vector3.up * 1.70f;
            else if (element == "music") at = Player + Vector3.up * 0.85f;
            else if (element == "dog") at = Dog + Vector3.up * 0.25f;
            else if (element == "ducks") at = DuckAt(0) + Vector3.up * 0.2f;
            else return false;
            return true;
        }

        protected override void Gone()
        {
            Smile_(0f);
            LeonardoFaces.Leave();
            Shader.SetGlobalVector("_LeoAge", Vector4.zero);
            Shader.SetGlobalVector("_LeoEasel", Vector4.zero);
            smile = 1f;
            lisaGaze = Vector2.zero;
            lisaRound = lisaYaw = lisaNod = lisaSeen = lisaMet = 0f;
            masterMet = masterSeen = masterYaw = masterNod = 0f;
            playerSeen = playerMet = playerYaw = quiet = strummed = 0f;
            Plucked = nextString = nextRing = 0;
            over[0] = over[1] = -9;
            System.Array.Clear(rung, 0, rung.Length);
            System.Array.Clear(rings, 0, rings.Length);
            Shader.SetGlobalVectorArray("_LeoRing", rings);
            dogAt = Bed_;
            dogYaw = 118f;
            dogDown = 1f;
            dogSpeed = dogMind = dogPet = dogLong = dogRoll = 0f;
            ducks.Clear();
        }
    }
}
