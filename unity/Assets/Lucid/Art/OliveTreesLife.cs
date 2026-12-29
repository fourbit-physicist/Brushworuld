using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Art
{
    /// Noon over the grove, and who is in it. He wrote that he had tried to give the hour when the green beetles and the cicadas
    /// fly in the heat: so cicadas sing on the trunks, and green beetles go about and rest on a hand. The young goat is ours.
    public sealed partial class OliveTrees
    {
        // ---- the sky ----

        static readonly string[] Skies = { "#5c84c0", "#7ea0cc", "#a0bad8", "#c4d2dc", "#dee2de", "#f0f0e6" };

        protected override void Sky()
        {
            Shader.SetGlobalTexture("_ArtStrokes", Resources.Load<Texture2D>(ArtMaterials.Strokes));
            Shader.SetGlobalVectorArray("_HouseBlue", Pigments(Skies));
            Shader.SetGlobalVector("_ArtMoonDir", root.TransformDirection(light));
            Shader.SetGlobalVector("_ArtMoonColor", new Color(1.0f, 0.97f, 0.86f).linear);
            Shader.SetGlobalVector("_ArtAir", new Color(0.48f, 0.52f, 0.56f).linear);
            var mist = ArtMaterials.Hex("#a8b8cc").linear;
            Shader.SetGlobalVector("_ArtMist", new Vector4(mist.r, mist.g, mist.b, 0.0011f));
            ArtBreeze.Blow(root, 0.75f, 0.35f, 0.24f);
            var shade = new Color(0.80f, 0.86f, 1.0f).linear;
            Shader.SetGlobalVector("_ArtDusk", new Vector4(shade.r, shade.g, shade.b, 1f));
        }

        /// White laid thick, and blue that curls through it like the leaves do.
        protected override void Heaven(ArtHung m)
        {
            var tones = Pigments(Skies);
            Vector3 Tone(float t) { t = Mathf.Clamp(t, 0f, 0.9999f) * 5f; var i = (int)t; return Vector4.Lerp(tones[i], tones[i + 1], t - i); }
            var many = ArtLevel.Light ? 7000 : 22000;
            for (var k = 0; k < many && !m.gone; k++)
            {
                float up = Mathf.Lerp(-0.01f, 0.998f, Mathf.Pow((k + 0.5f) / many, 1.25f)), a = k * 2.3999632f + Hash(k, 3, 91) * 0.8f, r = Mathf.Sqrt(Mathf.Max(0f, 1f - up * up));
                var way = V(Mathf.Cos(a) * r, up, Mathf.Sin(a) * r);
                // Broad banks of white with blue between, and each stroke bent around the bank it lies in.
                float f = Noise(way.x * 4.2f + 9f, way.z * 4.2f + way.y * 3f + 9f, 92), fx = Noise(way.x * 4.2f + 9.3f, way.z * 4.2f + way.y * 3f + 9f, 92) - f, fz = Noise(way.x * 4.2f + 9f, way.z * 4.2f + way.y * 3f + 9.3f, 92) - f;
                var run = Vector3.ProjectOnPlane(V(-fz, 0f, fx) * 9f + Vector3.Cross(Vector3.up, way) * 0.5f, way);
                run = run.sqrMagnitude > 1e-5f ? run.normalized : Vector3.Cross(way, Vector3.right).normalized;
                var c = Tone(Mathf.Clamp01(1.9f * f - 0.42f + 0.18f * (1f - up)) + (Hash(k, 1, 91) - 0.5f) * 0.34f);
                m.Put(way, V(Mathf.Lerp(250f, 480f, Hash(k, 6, 91)), Hash(k, 9, 91), (Hash(k, 10, 91) - 0.3f) * 0.34f), new Vector4(run.x, run.y, run.z, Hash(k, 11, 91) * 0.999f), Mathf.Lerp(0.0036f, 0.0070f, Hash(k, 8, 91)), Mathf.Lerp(0.022f, 0.058f, Hash(k, 7, 91)), new Vector4(c.x, c.y, c.z, 1f));
            }
        }

        // ---- the cicadas ----

        sealed class Singer
        {
            public Transform at;
            public ArtTouch.Soft back;
            public Vector3 now, from, to;
            public Quaternion lies, goes;
            public float flight = 1f, hush, seed;
            public int tree;
        }
        readonly List<Singer> singers = new List<Singer>();
        public int Singers => singers.Count;
        public Vector3 SingerAt(int i) => singers[i].now;
        /// For a test: whether it has stopped singing, and whether it is in the air.
        public bool SingerHushed(int i) => singers[i].hush > 0.5f;
        public bool SingerFlies(int i) => singers[i].flight < 1f;

        /// A place on the bark at the height of the eyes, on the side toward the middle of the grove.
        static Vector3 OnBark(int tree, int k, out Quaternion lies)
        {
            var t = Trees[tree];
            var high = Mathf.Lerp(0.45f, 0.75f, Hash(tree, k, 101));
            Vector3 p, up;
            if (t.trunk != null)
            {
                var i = Mathf.Min(2, t.trunk.Length - 2);
                p = Vector3.Lerp(t.trunk[i - 1], t.trunk[i], high);
                up = (t.trunk[i] - t.trunk[i - 1]).normalized;
            }
            else
            {
                p = t.foot + Vector3.up * (high + 0.2f);
                up = Vector3.up;
            }
            var out_ = Vector3.ProjectOnPlane(V(-p.x * 0.3f, 0f, -p.z), up).normalized;
            lies = Quaternion.LookRotation(up, out_);
            return p + out_ * (t.thick * 1.0f + 0.004f);
        }

        void MakeSinger(int i)
        {
            var s = new Singer { tree = new[] { 0, 1, 4, 2, 5 }[i], seed = i * 2.7f };
            s.now = s.from = s.to = OnBark(s.tree, i, out s.lies);
            s.goes = s.lies;
            s.at = Pivot(living, "Cicada", s.now);
            Later("Cicada", Vector3.zero, m =>
            {
                // As long as a thumb joint: a blunt head, a gray body, and clear wings folded like a roof.
                m.Ball("ot-cicada", V(0f, 0.004f, 0.002f), V(0.0068f, 0.0060f, 0.0150f), i, 0.12f, false, 8, 12);
                // The head is joined to the wings by broad shoulders, and has a ridged brow: alone it would look like a bowl.
                m.Ball("ot-cicada", V(0f, 0.0066f, 0.0095f), V(0.0090f, 0.0074f, 0.0062f), i, 0.04f, false, 9, 14);
                m.Ball("ot-cicadapale", V(0f, 0.0060f, 0.0160f), V(0.0080f, 0.0050f, 0.0044f), i, 0.04f, false, 9, 14);
                m.Ball("ot-cicada", V(0f, 0.0062f, 0.0196f), V(0.0030f, 0.0032f, 0.0022f), 0, 0f, false, 7, 10);
                foreach (var side in new[] { -1f, 1f })
                {
                    m.Ball("ot-rust", V(side * 0.0082f, 0.0060f, 0.0165f), V(0.0022f, 0.0022f, 0.0022f), 0, 0f, false, 5, 8);
                    m.Grid("ot-wing", 8, 3, (u, v) => V(side * (0.0004f + (0.0075f + 0.0040f * Mathf.Sin(u * 2.6f)) * v), 0.0125f - 0.0100f * v * v - 0.002f * u, 0.011f - 0.043f * u), (u, v) => new Vector2(u * 0.2f, v * 0.06f), p => V(side, 1f, 0f));
                    for (var k = 0; k < 4; k++) m.Limb("ot-ink", V(side * (0.0012f + 0.0018f * k), 0.0128f - 0.0010f * k, k == 0 ? 0.0085f : 0.010f), V(side * (0.0010f + 0.0026f * k), 0.0110f - 0.0018f * k, -0.028f + 0.003f * k), 0.0004f, 0.0003f, Vector3.zero, 4);
                    for (var k = 0; k < 3; k++) m.Limb("ot-ink", V(side * 0.004f, 0.002f, 0.010f - k * 0.006f), V(side * 0.013f, -0.004f, 0.013f - k * 0.009f), 0.0007f, 0.0005f, V(0f, 0.003f, 0f), 4);
                }
            }, s.at);
            s.back = touch.Add("cicada", s.at, V(0f, 0.006f, -0.02f), V(0f, 0.006f, 0.014f), 0.022f);
            singers.Add(s);
        }

        /// It sings until someone is an arm away, then keeps still and quiet; touched, it goes to another tree.
        void Sing(ArtContext ctx, Singer s, bool there, float dt)
        {
            var near = there && (ArtWalk.Feet(ctx) - s.now).magnitude < 4f && W(feet.x - s.now.x, feet.z - s.now.z).magnitude < 1.5f;
            s.hush = Mathf.MoveTowards(s.hush, near ? 1f : 0f, dt * (near ? 3f : 0.22f));
            if (s.flight >= 1f && s.back.Touched)
            {
                s.from = s.now;
                s.lies = s.goes;
                for (var i = 1; i < 9; i++)
                {
                    var t = (s.tree + i * 3) % 7;
                    if (t == s.tree || W(Trees[t].foot.x - feet.x, Trees[t].foot.z - feet.z).magnitude < 2.5f) continue;
                    s.tree = t;
                    break;
                }
                s.to = OnBark(s.tree, chance.Next(50), out s.goes);
                s.flight = 0f;
                if (s.back.Hand >= 0) ctx.feel?.Invoke(s.back.Hand, 0.32f, 0.10f);
                if (rustles.Length > 0) ctx.play?.Invoke(rustles[chance.Next(rustles.Length)], root.TransformPoint(s.now), 0.22f, 1.7f, 0.4f);
            }
            if (s.flight < 1f)
            {
                s.flight = Mathf.Min(1f, s.flight + dt / (0.7f + (s.to - s.from).magnitude * 0.18f));
                var u = Mathf.SmoothStep(0f, 1f, s.flight);
                s.now = Vector3.Lerp(s.from, s.to, u) + V(0.12f * Mathf.Sin(u * 21f), 0.7f * Mathf.Sin(u * Mathf.PI), 0f);
                s.at.localRotation = Quaternion.Slerp(s.lies, s.goes, u) * Quaternion.Euler(-40f * Mathf.Sin(u * Mathf.PI), 0f, 14f * Mathf.Sin(clock * 90f));
            }
            else
            {
                s.now = s.to;
                // The whole body trembles as it sings.
                s.at.localRotation = s.goes * Quaternion.Euler(1.6f * (1f - s.hush) * Mathf.Sin(clock * 47f + s.seed), 0f, 0f);
            }
            s.at.localPosition = s.now;
        }

        // ---- the green beetles ----

        sealed class Beetle { public Transform at, left, right; public Vector3 home, now, speed; public float seed; }
        readonly List<Beetle> beetles = new List<Beetle>();
        /// For a test: how many sit on a hand.
        public int Landed { get; private set; }

        void MakeBeetle(int i)
        {
            var t = Trees[i % 6].foot;
            var x = Mathf.Lerp(t.x, 0.3f, 0.45f);
            var b = new Beetle { seed = i * 1.9f, home = V(x, Land(x, t.z - 0.6f) + 1.15f + 0.1f * i, t.z - 0.6f) };
            b.now = b.home;
            b.at = Pivot(living, "Beetle", b.home);
            Later("Body", Vector3.zero, m =>
            {
                m.Ball("ot-beetle", V(0f, 0.004f, -0.002f), V(0.0068f, 0.0050f, 0.0098f), i, 0.05f, false, 8, 12);
                m.Ball("ot-beetle", V(0f, 0.004f, 0.0085f), V(0.0048f, 0.0036f, 0.0036f), i + 9, 0.05f, false, 6, 10);
                m.Limb("ot-ink", V(0f, 0.0092f, 0.005f), V(0f, 0.0084f, -0.010f), 0.0003f, 0.0003f, Vector3.zero, 4);
                foreach (var side in new[] { -1f, 1f }) for (var k = 0; k < 3; k++) m.Limb("ot-ink", V(side * 0.004f, 0.002f, 0.005f - k * 0.005f), V(side * 0.0115f, -0.002f, 0.008f - k * 0.008f), 0.0006f, 0.0004f, V(0f, 0.002f, 0f), 4);
            }, b.at);
            Transform Wing(float side)
            {
                var p = Pivot(b.at, "Wing", V(side * 0.003f, 0.008f, 0.003f));
                Later("Wing", Vector3.zero, m => m.Grid("ot-wing", 6, 3, (u, v) => V(side * 0.019f * u, 0f, 0.002f - v * 0.008f * Mathf.Sin(Mathf.Lerp(0.5f, 2.9f, u))), (u, v) => new Vector2(u * 0.1f, v * 0.05f), q => Vector3.up), p);
                return p;
            }
            b.left = Wing(-1f);
            b.right = Wing(1f);
            beetles.Add(b);
        }

        void Buzz(ArtContext ctx, bool there)
        {
            var dt = ctx.deltaTime;
            Landed = 0;
            foreach (var b in beetles)
            {
                var goal = b.home + V(1.5f * Mathf.Sin(clock * 0.43f + b.seed), 0.35f * Mathf.Sin(clock * 0.8f + b.seed * 2f), 1.2f * Mathf.Cos(clock * 0.37f + b.seed * 1.7f));
                var sits = false;
                if (there && ArtTouch.Offered(ctx, b.at.position, 1.7f, out var hand))
                {
                    var on = root.InverseTransformPoint(hand) + V(0.022f * Mathf.Sin(b.seed), 0.040f, 0.022f * Mathf.Cos(b.seed));
                    goal = on;
                    sits = (b.now - on).magnitude < 0.05f;
                }
                b.speed = Vector3.Lerp(b.speed, Vector3.ClampMagnitude((goal - b.now) * 2.6f, 1.6f), 1f - Mathf.Exp(-dt * 4f));
                b.now += b.speed * dt;
                if (sits) { Landed++; b.now = Vector3.Lerp(b.now, goal, 1f - Mathf.Exp(-dt * 10f)); }
                b.at.localPosition = b.now;
                if (!sits && W(b.speed.x, b.speed.z).sqrMagnitude > 1e-4f) b.at.localRotation = Quaternion.Slerp(b.at.localRotation, Quaternion.LookRotation(V(b.speed.x, 0f, b.speed.z)) * Quaternion.Euler(-24f, 0f, 0f), 1f - Mathf.Exp(-dt * 6f));
                else if (sits) b.at.localRotation = Quaternion.Slerp(b.at.localRotation, Quaternion.Euler(0f, 40f * Mathf.Sin(clock * 0.4f + b.seed), 0f), 1f - Mathf.Exp(-dt * 4f));
                var beat = sits ? 0f : 50f * Mathf.Sin(clock * 130f + b.seed);
                b.left.localScale = b.right.localScale = sits ? V(0.25f, 1f, 1f) : Vector3.one;
                b.left.localRotation = Quaternion.Euler(0f, 0f, -beat - 14f);
                b.right.localRotation = Quaternion.Euler(0f, 0f, beat + 14f);
            }
        }

        // ---- the young goat ----

        Transform kid, kidNeck, kidJaw, kidTail;
        readonly Transform[] kidEars = new Transform[2];
        ArtLids kidLids;
        ArtTouch.Soft kidBack, kidHead;
        float kidCalm, kidYaw = 330f, kidLean, kidHop, kidHopWait = 11f;
        public float KidCalm => kidCalm;
        public Vector3 KidBack => kid.TransformPoint(V(0f, 0.52f, -0.02f));

        void MakeKid()
        {
            kid = Pivot(living, "Goat", V(Stand.x, Land(Stand.x, Stand.z), Stand.z));
            // White with a rust saddle, as goats of the south often are.
            string Coat(Vector3 p) => p.y < 0.13f ? "ot-goatdark" : Noise(p.x * 7f + 4f, p.z * 6f + 4f, 111) + 0.6f * (p.y - 0.42f) > 0.60f ? "ot-goatrust" : "ot-goat";
            Later("Body", Vector3.zero, m =>
            {
                new ArtHide()
                    .Limb(V(0f, 0.420f, -0.190f), V(0f, 0.425f, 0.150f), 0.104f, 0.094f, 0.05f)
                    .Ball(V(0f, 0.385f, -0.020f), V(0.108f, 0.098f, 0.170f), 0.05f)
                    .Limb(V(0f, 0.445f, 0.130f), V(0f, 0.560f, 0.235f), 0.074f, 0.052f, 0.05f)
                    .Limbs(V(0.056f, 0.370f, -0.185f), V(0.062f, 0.215f, -0.225f), 0.058f, 0.027f, 0.04f)
                    .Limbs(V(0.062f, 0.220f, -0.225f), V(0.062f, 0.030f, -0.200f), 0.024f, 0.0155f, 0.02f)
                    .Limbs(V(0.054f, 0.360f, 0.140f), V(0.056f, 0.200f, 0.150f), 0.043f, 0.023f, 0.04f)
                    .Limbs(V(0.056f, 0.205f, 0.150f), V(0.056f, 0.030f, 0.155f), 0.022f, 0.0150f, 0.02f)
                    .Skin(m, 0.0150f, Coat).Fur(m, 3600, 0.042f, 0.0085f, 112, Coat, p => V(p.x * 1.2f, -0.75f, -0.6f), null, 0.10f);
                foreach (var side in new[] { -1f, 1f }) foreach (var z in new[] { -0.196f, 0.160f }) foreach (var toe in new[] { -1f, 1f }) m.Ball("ot-ink", V(side * 0.058f + toe * 0.0085f, 0.016f, z + 0.006f), V(0.0095f, 0.017f, 0.017f), 0, 0f, false, 6, 9);
                // A cord around its neck, which runs to a peg.
                for (var k = 0; k < 12; k++) { float a = k * 0.5236f, b = a + 0.5236f; m.Limb("ot-rope", V(0.074f * Mathf.Cos(a), 0.510f + 0.030f * Mathf.Sin(a), 0.190f + 0.063f * Mathf.Sin(a)), V(0.074f * Mathf.Cos(b), 0.510f + 0.030f * Mathf.Sin(b), 0.190f + 0.063f * Mathf.Sin(b)), 0.006f, 0.006f, Vector3.zero, 6); }
            }, kid);
            Later("Cord", Vector3.zero, m =>
            {
                Vector3 last = V(0.05f, 0.48f, 0.18f), peg = V(-0.75f, 0.02f, 0.35f);
                for (var k = 1; k <= 10; k++) { var u = k / 10f; var p = Vector3.Lerp(V(0.05f, 0.48f, 0.18f), peg, u) + Vector3.down * (0.26f * Mathf.Sin(u * Mathf.PI) * (1f - 0.4f * u)); p.y = Mathf.Max(p.y, 0.012f); m.Limb("ot-rope", last, p, 0.0055f, 0.0055f, Vector3.zero, 6); last = p; }
                m.Limb("ot-wood", peg + Vector3.down * 0.10f, peg + Vector3.up * 0.13f, 0.018f, 0.022f, Vector3.zero, 7);
            }, kid);
            kidNeck = Pivot(kid, "Head", V(0f, 0.575f, 0.245f));
            string Face(Vector3 p) => Mathf.Abs(p.x) < 0.017f && p.z > 0.02f && p.y > -0.01f ? "ot-goat" : p.z > 0.108f ? "ot-goatpink" : p.y > -0.02f ? "ot-goatrust" : "ot-goat";
            var skull = new ArtHide()
                .Ball(V(0f, 0.015f, 0.010f), V(0.049f, 0.050f, 0.060f), 0.03f)
                .Limb(V(0f, 0.012f, 0.030f), V(0f, -0.022f, 0.108f), 0.042f, 0.026f, 0.03f)
                .Limb(V(0f, -0.020f, -0.030f), V(0f, 0.004f, 0f), 0.050f, 0.046f, 0.03f);
            var eye = skull.Eyes(V(0f, 0.022f, 0.036f), V(1f, 0.10f, 0.26f), 0.0132f);
            Later("Head", Vector3.zero, m =>
            {
                // On the nose the hair is as short as felt.
                skull.Skin(m, 0.0070f, Face).Fur(m, 1300, 0.018f, 0.0058f, 114, p => p.z > 0.098f ? null : Face(p), p => V(p.x * 2f, -0.1f, -1f), null, 0.08f)
                    .Fur(m, 700, 0.0070f, 0.0030f, 119, p => p.z > 0.092f ? Face(p) : null, p => V(p.x * 6f, 0.2f, -1f), null, 0.05f);
                foreach (var side in new[] { -1f, 1f })
                {
                    // A goat's eye: amber, with a pupil that lies flat.
                    m.Eye(side > 0f ? eye : eye.Other, "ot-pupil", "ot-goateye", "ot-goat", "ot-goatrust", new Vector2(0.60f, 0.20f), new ArtMesh.Lids { open = new Vector2(0.90f, 0.66f), square = 5f, hair = 0.55f });
                    m.Limb("ot-horn", V(side * 0.022f, 0.056f, 0.004f), V(side * 0.030f, 0.108f, -0.022f), 0.0105f, 0.0035f, V(0f, 0.004f, 0.008f), 7);
                    // Nostrils like two commas, that lean in toward the lip.
                    new ArtHide().Limb(V(side * 0.0125f, -0.0125f, 0.1300f), V(side * 0.0065f, -0.0195f, 0.1330f), 0.0026f, 0.0013f, 0.001f).Skin(m, 0.0011f, _ => "ot-pupil");
                }
            }, kidNeck);
            kidLids = new ArtLids(kidNeck, eye, "ot-goatrust", "ot-pupil", Later);
            kidJaw = Pivot(kidNeck, "Jaw", V(0f, -0.030f, 0.030f));
            Later("Jaw", Vector3.zero, m => new ArtHide().Limb(V(0f, -0.004f, 0f), V(0f, -0.016f, 0.074f), 0.024f, 0.017f, 0.02f).Skin(m, 0.0070f, p => "ot-goat").Fur(m, 220, 0.020f, 0.0045f, 115, p => "ot-goat", p => V(0f, -0.6f, -1f), null, 0.10f), kidJaw);
            for (var i = 0; i < 2; i++)
            {
                var side = i == 0 ? -1f : 1f;
                kidEars[i] = Pivot(kidNeck, "Ear", V(side * 0.044f, 0.040f, -0.010f));
                Later("Ear", Vector3.zero, m => new ArtHide().Limb(V(0f, 0f, 0f), V(side * 0.088f, -0.020f, 0.004f), 0.015f, 0.009f, 0.01f, 0.5f).Ball(V(side * 0.045f, -0.008f, 0.002f), V(0.040f, 0.0085f, 0.021f), 0.008f)
                    .Skin(m, 0.0062f, p => "ot-goatrust").Fur(m, 260, 0.014f, 0.0042f, 116 + i, p => "ot-goatrust", p => V(side, 0f, 0f), null, 0.05f), kidEars[i]);
            }
            kidTail = Pivot(kid, "Tail", V(0f, 0.480f, -0.285f));
            Later("Tail", Vector3.zero, m => new ArtHide().Limb(V(0f, 0f, 0.02f), V(0f, 0.050f, -0.050f), 0.022f, 0.012f, 0.01f).Skin(m, 0.0070f, p => "ot-goatrust").Fur(m, 240, 0.030f, 0.0055f, 118, p => p.y > 0.03f ? "ot-goat" : "ot-goatrust", p => V(0f, 0.7f, -1f), null, 0.12f), kidTail);
            kidBack = touch.Add("goat", kid, V(0f, 0.47f, -0.20f), V(0f, 0.48f, 0.15f), 0.115f);
            kidHead = touch.Add("goat", kidNeck, V(0f, 0.03f, -0.02f), V(0f, 0.01f, 0.09f), 0.065f);
        }

        /// It nibbles, looks up when someone comes, leans into a hand and closes its eyes, and now and then it hops for no reason.
        void Kid(bool there, float dt)
        {
            Vector3 to = feet - kid.localPosition;
            var far = W(to.x, to.z).magnitude;
            kidCalm = Mathf.MoveTowards(kidCalm, Mathf.Max(kidBack.Pet, kidHead.Pet), dt * 0.8f);
            var heeds = there && far < 4.5f ? Smooth(4.5f, 3f, far) : 0f;
            if (heeds > 0.5f && far > 0.6f) kidYaw = Mathf.MoveTowardsAngle(kidYaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg - 28f, dt * 45f * (1f - kidCalm));
            kidLean = Mathf.Lerp(kidLean, kidCalm, 1f - Mathf.Exp(-dt * 3f));
            kidHopWait -= dt;
            if (kidHopWait < 0f && kidCalm < 0.05f) { kidHop = 1f; kidHopWait = Chance(12f, 28f); }
            kidHop = Mathf.MoveTowards(kidHop, 0f, dt * 1.7f);
            var leap = Mathf.Abs(Mathf.Sin(kidHop * Mathf.PI * 2f)) * (kidHop > 0f ? 1f : 0f);
            kid.localPosition = V(Stand.x, Land(Stand.x, Stand.z) + 0.10f * leap, Stand.z);
            kid.localRotation = Quaternion.Euler(-7f * leap * Mathf.Cos(kidHop * 9f), kidYaw, 4f * kidLean);
            var grazes = (1f - heeds) * Smooth(-0.2f, 0.4f, Mathf.Sin(clock * 0.23f));
            var turn = Mathf.Clamp(Mathf.DeltaAngle(kidYaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg), -55f, 55f) * heeds * (1f - 0.7f * kidCalm);
            kidNeck.localRotation = Quaternion.Euler(Mathf.Lerp(18f, 52f, grazes) - 16f * heeds + 14f * kidLean + 2f * Mathf.Sin(clock * 1.1f), turn + 5f * Mathf.Sin(clock * 0.7f), 9f * kidLean);
            kidJaw.localRotation = Quaternion.Euler(5f * Mathf.Abs(Mathf.Sin(clock * 5.2f)) * (1f - kidLean), 4f * Mathf.Sin(clock * 5.2f), 0f);
            var blink = Mathf.Max(kidLean, Smooth(0.985f, 0.998f, Mathf.Sin(clock * 0.9f)));
            // Open, they are gone: pressed flat they lay over each eye like a frown.
            kidLids.Set(blink);
            for (var i = 0; i < 2; i++) kidEars[i].localRotation = Quaternion.Euler(0f, 0f, (i == 0 ? -1f : 1f) * (-22f * kidLean + 10f * heeds + 14f * Smooth(0.93f, 1f, Mathf.Sin(clock * 1.7f + i * 2f))));
            kidTail.localRotation = Quaternion.Euler(0f, 26f * Mathf.Sin(clock * 15f) * Mathf.Max(kidCalm, 0.6f * Smooth(0.7f, 0.9f, Mathf.Sin(clock * 0.6f))), 0f);
        }

        // ---- everything that moves ----

        protected override IEnumerable<string> Live(ArtScene s)
        {
            for (var i = 0; i < 5; i++) MakeSinger(i);
            yield return "cicadas";
            for (var i = 0; i < 6; i++) MakeBeetle(i);
            yield return "beetles";
            MakeKid();
            yield return "goat";
        }

        protected override void Moment(ArtContext ctx, bool there, Vector3 head)
        {
            var dt = ctx.deltaTime;
            foreach (var s in singers) Sing(ctx, s, there, dt);
            Buzz(ctx, there);
            if (kid != null) Kid(there, dt);
            if (there) Hear(ctx);
        }

        public override bool Follow(string element, out Vector3 at)
        {
            at = default;
            switch (element)
            {
                case "cicadas": if (singers.Count > 0) at = singers[0].now; return singers.Count > 0;
                case "beetles": if (beetles.Count > 0) at = beetles[0].now; return beetles.Count > 0;
                case "goat": if (kid != null) at = kid.localPosition + Vector3.up * 0.65f; return kid != null;
                default: return false;
            }
        }

        protected override void Gone()
        {
            singers.Clear();
            beetles.Clear();
            inWay.Clear();
            kid = null;
        }

        // ---- what is heard ----

        protected override IEnumerable<string> Voices()
        {
            foreach (var one in new[] { "air", "trees", "cicadas", "cicada" }) yield return one;
            for (var i = 0; i < 8; i++) foreach (var one in new[] { "path-", "grass-" }) yield return one + i;
            for (var i = 0; i < 4; i++) yield return "coat-" + i;
        }

        AudioSource wind, leaves, grove, close;
        AudioClip[] rustles = new AudioClip[0];
        bool listening;

        void Hear(ArtContext ctx)
        {
            if (ctx.loop == null || ctx.play == null) return;
            var dt = ctx.deltaTime;
            if (!listening)
            {
                listening = true;
                wind = Begin(ctx, "air", null, 0f);
                leaves = Begin(ctx, "trees", V(0f, 3f, 11f), 6f);
                grove = Begin(ctx, "cicadas", null, 0f);
                close = Begin(ctx, "cicada", singers.Count > 0 ? singers[0].now : V(-1.7f, 1f, 6f), 0.7f);
                rustles = Clips("grass", 8);
                Shod(Clips("path", 8), rustles);
            }
            var under = ctx.reading ? 0.4f : 1f;
            var blows = Blowing(ctx, under);
            Lean(wind, (0.10f * ArtBreeze.Calm + 0.06f * blows) * under, 2f, dt);
            Lean(leaves, (0.40f * ArtBreeze.Calm + 0.30f * blows) * under, 2f, dt);
            Lean(grove, 0.30f * under, 2f, dt);
            // The nearest one that sings is the one that is heard by itself.
            Singer near = null;
            foreach (var s in singers) if (near == null || (s.now - feet).sqrMagnitude < (near.now - feet).sqrMagnitude) near = s;
            if (near != null && close != null)
            {
                close.transform.position = root.TransformPoint(near.now);
                Lean(close, near.flight < 1f ? 0f : 0.42f * (1f - near.hush) * under, near.hush > 0.3f ? 0.15f : 0.8f, dt);
            }
            Step(ctx);
        }

        protected override void Hushed()
        {
            wind = leaves = grove = close = null;
            listening = false;
        }
    }
}
