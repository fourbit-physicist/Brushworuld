using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Art
{
    /// Who keeps Lisa company. Leonardo with his brush; a young man with a lute, since it was told that there were always people
    /// to play or sing for her; a small dog that lies by her chair; and ducks on the river below. All of them notice a hand.
    public sealed partial class MonaLisa
    {
        static readonly Vector3 Skull = new Vector3(0f, 0.045f, 0.012f), Eyes_ = new Vector3(0f, 0.043f, 0.012f);

        // ---- Leonardo, fifty-one ----

        public static readonly Vector3 Master = new Vector3(1.04f, 0f, -0.02f);
        const float MasterYaw = 4f;
        static readonly Vector3 Shoulder_ = new Vector3(-0.185f, 1.40f, -0.01f), Tip = new Vector3(0.018f, -0.505f, 0.085f);
        Transform master, masterHead, masterArm, masterFore;
        ArtTouch.Soft masterShoulder;
        float masterMet, masterSeen, masterYaw, masterNod;
        Vector3 panel;
        public float MasterMet => masterMet;
        public Transform MasterHead => masterHead;
        public Vector3 MasterShoulder => master.TransformPoint(V(-0.17f, 1.45f, 0f));
        public Vector3 BrushTip => masterFore.TransformPoint(Tip);

        void MakeMaster(ArtScene s)
        {
            panel = s.At("painting");
            master = Pivot(living, "Leonardo", Master);
            master.localRotation = Quaternion.Euler(0f, MasterYaw, 0f);
            Later("Body", Vector3.zero, m =>
            {
                // A rose cloak to the knee, when others wore theirs long.
                Robe(m, "ml-rose", new[] { V(0f, 0.52f, 0f), V(0f, 0.78f, 0f), V(0f, 1.02f, 0f), V(0f, 1.24f, -0.005f), V(0f, 1.42f, -0.01f), V(0f, 1.52f, -0.005f) }, new[] { W(0.30f, 0.25f), W(0.26f, 0.21f), W(0.196f, 0.150f), W(0.235f, 0.150f), W(0.205f, 0.120f), W(0.080f, 0.072f) }, 0.07f, 13, 1.4f);
                Robe(m, "ml-rose", new[] { V(0f, 1.27f, 0f), V(0f, 1.37f, -0.005f), V(0f, 1.455f, -0.008f), V(0f, 1.50f, -0.005f), V(0f, 1.535f, 0f) }, new[] { W(0.288f, 0.178f), W(0.274f, 0.160f), W(0.215f, 0.128f), W(0.120f, 0.092f), W(0.074f, 0.069f) }, 0.05f, 11, 2.6f);
                m.Loft("ml-linen", new[] { V(0f, 1.485f, 0f), V(0f, 1.545f, 0.004f) }, new[] { W(0.076f, 0.070f), W(0.062f, 0.060f) }, Vector3.up, 20, 3);
                Robe(m, "ml-ink", new[] { V(0f, 1.00f, 0f), V(0f, 1.04f, 0f) }, new[] { W(0.222f, 0.172f), W(0.222f, 0.172f) }, 0f, 8, 0f);
                foreach (var k in new[] { -1f, 1f })
                {
                    m.Limb("ml-hose", V(k * 0.085f, 0.60f, 0f), V(k * 0.095f, 0.09f, -0.01f), 0.062f, 0.040f, V(0f, 0f, -0.015f), 14);
                    m.Ball("ml-shoe", V(k * 0.095f, 0.045f, 0.045f), V(0.048f, 0.046f, 0.125f), 0, 0f, false, 10, 16);
                }
                // In his right hand the small board with his colors.
                Arm(m, "ml-rose", "ml-skin", V(0.185f, 1.40f, -0.01f), V(0.245f, 1.13f, 0.06f), V(0.130f, 1.090f, 0.265f), V(0.2f, 1f, 0f), 0.5f, 1);
                Vector3 c = V(0.075f, 1.128f, 0.372f);
                m.Loft("ml-wood", new[] { c - V(0f, 0.006f, 0f), c + V(0f, 0.004f, 0f) }, new[] { W(0.13f, 0.095f), W(0.13f, 0.095f) }, Vector3.up, 28, 1);
                m.Grid("ml-wood", 28, 2, (u, v) => c + V(Mathf.Sin(u * 6.28318f) * 0.13f * v, 0.005f, Mathf.Cos(u * 6.28318f) * 0.095f * v), (u, v) => new Vector2(u * 0.3f, v * 0.1f), p => Vector3.up);
                string[] dabs = { "ml-linen", "ml-sleeve", "ml-red", "ml-path", "ml-dress", "ml-blue", "ml-ink" };
                for (var k = 0; k < 7; k++) m.Ball(dabs[k], c + V(-0.088f + 0.029f * k, 0.008f, 0.050f + 0.016f * Mathf.Sin(k * 0.52f)), V(0.011f, 0.005f, 0.010f), k, 0.2f, false, 7, 10);
                m.Limb("ml-skin", V(0f, 1.46f, -0.005f), V(0f, 1.540f, 0f), 0.056f, 0.044f, Vector3.zero, 20);
            }, master);
            // The arm he paints with is the left one.
            masterArm = Pivot(master, "Arm", Shoulder_);
            Later("Sleeve", Vector3.zero, m =>
            {
                m.Ball("ml-rose", Vector3.zero, Vector3.one * 0.068f, 0, 0f, false, 10, 16);
                m.Limb("ml-rose", Vector3.zero, V(0f, -0.285f, 0f), 0.064f, 0.057f, Vector3.zero, 18);
                m.Ball("ml-rose", V(0f, -0.285f, 0f), Vector3.one * 0.057f, 0, 0f, false, 10, 16);
            }, masterArm);
            masterFore = Pivot(master, "Forearm", Vector3.zero);
            Later("Hand", Vector3.zero, m =>
            {
                m.Limb("ml-rose", Vector3.zero, V(0f, -0.215f, 0f), 0.056f, 0.042f, Vector3.zero, 18);
                Hand(m, "ml-skin", V(0f, -0.245f, 0f), V(0f, -1f, 0.12f), V(-0.8f, 0.1f, -0.3f), 0.85f, -1);
                m.Limb("ml-skin", V(0f, -0.19f, 0f), V(0f, -0.25f, 0f), 0.027f, 0.023f, Vector3.zero, 12);
                Vector3 end = V(0.004f, -0.235f, 0.080f), neck_ = Vector3.Lerp(Tip, end, 0.10f);
                m.Limb("ml-wood", end, neck_, 0.0030f, 0.0042f, Vector3.zero, 8);
                m.Limb("ml-ink", neck_, Tip, 0.0048f, 0.0008f, Vector3.zero, 8);
            }, masterFore);
            masterHead = Pivot(master, "Head", V(0f, 1.622f, 0.014f));
            Later("Face", Vector3.zero, m =>
            {
                // Long hair in waves, and the beard he wore down to the middle of his chest, when hardly anyone had one.
                Locks(m, "ml-gray", Skull, 0.225f, 260, 0.0064f, 0.0095f, 0.095f, 21);
                Beard(m, "ml-gray", Skull, 0.205f, 210, 22);
                m.Tone = Vector4.zero;
                m.Turned("ml-cap", V(0f, 0.118f, -0.004f), new[] { W(0.086f, -0.012f), W(0.094f, -0.007f), W(0.098f, 0.004f), W(0.099f, 0.016f), W(0.098f, 0.022f), W(0.103f, 0.027f), W(0.105f, 0.036f), W(0.100f, 0.048f), W(0.086f, 0.058f), W(0.055f, 0.066f), W(0.025f, 0.069f), W(0.001f, 0.070f) }, 36);
            }, masterHead);
            LeonardoFaces.Put(masterHead, Eyes_, LeonardoFaces.Leonardo, 0.3f);
            Solid_(master, 0.1f, 1.8f, 0.24f);
            masterShoulder = touch.Add("leonardo", master, V(-0.17f, 1.42f, 0f), V(0.17f, 1.42f, 0f), 0.09f);
        }

        /// He looks at her for a long time, then at the panel, and lays one small stroke beside another. He turns to whoever comes near.
        void Paint_(bool there, float dt, Vector3 head)
        {
            var from = Master - feet;
            from.y = 0f;
            if (masterShoulder.Touched) masterSeen = 5f;
            else if (there && from.magnitude < 1.0f && masterMet < 0.02f && masterSeen <= -25f) masterSeen = 4f;
            masterSeen -= dt;
            masterMet = Mathf.MoveTowards(masterMet, masterSeen > 0f ? 1f : 0f, dt * 1.2f);
            float k = Smooth(0f, 1f, masterMet), t = Mathf.Repeat(clock, 17f), work = Smooth(8.0f, 9.0f, t) * Smooth(16.8f, 15.8f, t) * (1f - k);
            Vector3 Eyes(Vector3 at) => master.InverseTransformPoint(root.TransformPoint(at)) - masterHead.localPosition - V(0f, 0.05f, 0f);
            Vector3 her = Eyes(root.InverseTransformPoint(LisaMouth) + Vector3.up * 0.05f), it = Eyes(panel), you = Eyes(here ? head : V(0f, eye, 0f)), to = Vector3.Lerp(Vector3.Lerp(her, it, work), you, k);
            masterYaw = Mathf.Lerp(masterYaw, Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -82f, 82f), dt > 0f ? 1f - Mathf.Exp(-dt * 3f) : 1f);
            masterNod = Mathf.Lerp(masterNod, Mathf.Clamp(-Mathf.Atan2(to.y, W(to.x, to.z).magnitude) * Mathf.Rad2Deg, -24f, 34f), dt > 0f ? 1f - Mathf.Exp(-dt * 3f) : 1f);
            var bow = 8f * Smooth(3.4f, 3.0f, masterSeen) * Smooth(2.2f, 2.8f, masterSeen);
            masterHead.localRotation = Quaternion.Euler(masterNod + bow * k, masterYaw, 2f * Mathf.Sin(clock * 0.19f));
            master.localScale = V(1f, 1f + 0.002f * Mathf.Sin(clock * 1.4f), 1f);
            // Where the brush is: small strokes over one part of the face, or held before him while he looks.
            var turned = Mathf.Floor(clock / 17f);
            Vector3 off = root.InverseTransformPoint(master.position) - panel;
            off.y = 0f;
            off.Normalize();
            var along = Vector3.Cross(Vector3.up, off);
            var spot = panel + Vector3.up * (0.12f + 0.10f * (Hash((int)turned, 1, 72) - 0.5f) + 0.010f * Mathf.Sin(clock * 5.5f)) + along * (0.10f * (Hash((int)turned, 2, 72) - 0.5f) + 0.012f * Mathf.Sin(clock * 2.1f)) + off * (0.012f + 0.006f * (1f + Mathf.Sin(clock * 5.5f)));
            var rest = V(-0.10f, 1.30f, 0.46f + 0.01f * Mathf.Sin(clock * 0.8f));
            var aim = Vector3.Lerp(rest, master.InverseTransformPoint(root.TransformPoint(spot)), work);
            // Shoulder and brush are given; the elbow finds its place below and outside the line between them.
            const float Upper = 0.285f;
            float lower = Tip.magnitude, d = Mathf.Clamp((aim - Shoulder_).magnitude, 0.24f, Upper + lower - 0.004f);
            var line = (aim - Shoulder_).normalized;
            float a = (Upper * Upper + d * d - lower * lower) / (2f * d), h = Mathf.Sqrt(Mathf.Max(0f, Upper * Upper - a * a));
            var elbow = Shoulder_ + line * a + Vector3.ProjectOnPlane(V(-0.55f, -1f, -0.2f), line).normalized * h;
            masterArm.localRotation = Quaternion.FromToRotation(Vector3.down, (elbow - Shoulder_).normalized);
            masterFore.localPosition = elbow;
            masterFore.localRotation = Quaternion.FromToRotation(Tip.normalized, (Shoulder_ + line * d - elbow).normalized);
        }

        // ---- the lute ----

        public static readonly Vector3 Player = new Vector3(2.75f, 0f, 1.25f);
        const int Courses = 6;
        const float Nut = 0.50f, Saddle = -0.135f;
        Transform player, playerHead, lute, pluckHand, fretHand;
        readonly Transform[] course = new Transform[Courses];
        readonly float[] rung = new float[Courses];
        readonly int[] over = { -9, -9 };
        ArtTouch.Soft playerShoulder, luteSoft;
        AudioSource music;
        float playerSeen, playerMet, playerYaw, quiet, strummed;
        int nextString;
        public int Plucked { get; private set; }
        public Transform Lute => lute;
        /// For a test: a string's middle, in the world.
        public Vector3 String(int i) => lute.TransformPoint(V(Course(i), 0.0f, 0.006f));
        public float MusicWanted => quiet > 0f ? 0f : 1f;

        /// How far from the middle a string lies. The thinnest is the lowest as he holds it.
        static float Course(int i) => (i - 2.5f) * 0.0098f;

        void MakePlayer()
        {
            player = Pivot(living, "Player", Player);
            player.localRotation = Quaternion.Euler(0f, 262f, 0f);
            Later("Body", Vector3.zero, m =>
            {
                m.Box("ml-wood", V(0f, 0.43f, -0.05f), V(0.44f, 0.05f, 0.36f));
                foreach (var a in new[] { -1f, 1f }) foreach (var b in new[] { -0.17f, 0.07f }) m.Limb("ml-wood", V(a * 0.18f, 0.42f, b), V(a * 0.21f, 0f, b * 1.25f - 0.01f), 0.020f, 0.016f, Vector3.zero, 9);
                Robe(m, "ml-blue", new[] { V(0f, 0.42f, 0.03f), V(0f, 0.52f, 0.00f), V(0f, 0.62f, -0.02f), V(0f, 0.82f, -0.02f), V(0f, 0.99f, -0.03f), V(0f, 1.09f, -0.02f), V(0f, 1.135f, -0.01f) },
                    new[] { W(0.235f, 0.235f), W(0.198f, 0.180f), W(0.152f, 0.122f), W(0.182f, 0.132f), W(0.200f, 0.128f), W(0.140f, 0.094f), W(0.070f, 0.066f) }, 0.07f, 16, 3.3f);
                Robe(m, "ml-shoe", new[] { V(0f, 0.605f, -0.02f), V(0f, 0.638f, -0.02f) }, new[] { W(0.160f, 0.130f), W(0.160f, 0.130f) }, 0f, 8, 0f);
                m.Loft("ml-linen", new[] { V(0f, 1.115f, -0.008f), V(0f, 1.155f, 0f) }, new[] { W(0.074f, 0.068f), W(0.062f, 0.058f) }, Vector3.up, 20, 2);
                m.Limb("ml-skin", V(0f, 1.08f, -0.012f), V(0f, 1.150f, -0.004f), 0.052f, 0.044f, Vector3.zero, 20);
                foreach (var s in new[] { -1f, 1f })
                {
                    Vector3 hip = V(s * 0.095f, 0.50f, 0.04f), knee = V(s * 0.150f, 0.530f, 0.45f), heel = V(s * 0.165f, 0.09f, 0.50f);
                    m.Limb("ml-red", hip, knee, 0.088f, 0.062f, Vector3.zero, 16);
                    m.Ball("ml-red", knee, Vector3.one * 0.063f, 0, 0f, false, 10, 16);
                    m.Limb("ml-red", knee, heel, 0.060f, 0.038f, V(0f, 0f, -0.022f), 16);
                    m.Loft("ml-shoe", new[] { heel + V(0f, -0.035f, -0.055f), heel + V(0f, -0.030f, 0.02f), heel + V(s * 0.008f, -0.048f, 0.13f), heel + V(s * 0.012f, -0.060f, 0.20f) }, new[] { W(0.030f, 0.036f), W(0.043f, 0.050f), W(0.044f, 0.030f), W(0.018f, 0.014f) }, Vector3.forward, 16, 4);
                    m.Ball("ml-shoe", heel + V(s * 0.012f, -0.060f, 0.198f), V(0.018f, 0.014f, 0.014f), 0, 0f, false, 8, 14);
                }
            }, player);
            // Its middle on his right thigh, its neck up to his left. In its own frame the strings run along y and it faces z.
            lute = Pivot(player, "Lute", V(0.085f, 0.795f, 0.235f));
            lute.localRotation = Quaternion.LookRotation(V(0.06f, 0.22f, 1f).normalized, V(-0.90f, 0.42f, 0.02f));
            Later("Wood", Vector3.zero, m =>
            {
                // A pear cut in half, its back built of thin ribs.
                float Wide(float v) { var y = Mathf.Lerp(-0.215f, 0.255f, v); return y < -0.05f ? 0.158f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((y + 0.05f) / 0.165f, 2f))) : Mathf.Lerp(0.158f, 0.026f, Mathf.Pow((y + 0.05f) / 0.305f, 1.65f)); }
                m.Grid("ml-rib", 52, 44, (u, v) => { float a = u * 3.14159f, w = Wide(v); return V(Mathf.Cos(a) * w, Mathf.Lerp(-0.215f, 0.255f, v), -Mathf.Sin(a) * w * 0.92f); }, (u, v) => new Vector2(v * 0.5f, u * 0.4f), p => V(p.x, 0.3f * (p.y + 0.05f), p.z - 0.01f), (u, v) => new Vector4(((int)(u * 13f) % 2 == 0 ? 0.08f : -0.08f) - 0.25f * Smooth(0.42f, 0.5f, Mathf.Abs(u * 13f - Mathf.Floor(u * 13f) - 0.5f)), 0f, 0f, 0f));
                m.Grid("ml-spruce", 24, 44, (u, v) => V((u * 2f - 1f) * Wide(v), Mathf.Lerp(-0.215f, 0.255f, v), 0f), (u, v) => new Vector2(v * 0.8f, u * 0.3f), p => Vector3.forward, (u, v) => new Vector4(-0.22f * Smooth(0.93f, 1f, Mathf.Abs(u * 2f - 1f)) + 0.04f * Mathf.Sin(u * 90f), 0f, 0f, 0f));
                // The rose: a knot cut into the board, as he drew them himself.
                m.Grid("ml-ink", 40, 3, (u, v) => V(Mathf.Sin(u * 6.28318f) * 0.045f * v, 0.045f + Mathf.Cos(u * 6.28318f) * 0.045f * v, 0.0006f), (u, v) => new Vector2(u, v), p => Vector3.forward);
                for (var k = 0; k < 144; k++)
                {
                    Vector3 Knot(float t, float up) { var r = 0.026f + 0.016f * Mathf.Cos(t * 8f / 3f); return V(Mathf.Sin(t) * r, 0.045f + Mathf.Cos(t) * r, 0.0016f + up); }
                    float a = k / 144f * 18.8496f, b = (k + 1) / 144f * 18.8496f;
                    m.Limb("ml-spruce", Knot(a, 0.0006f * Mathf.Sin(a * 4f)), Knot(b, 0.0006f * Mathf.Sin(b * 4f)), 0.0016f, 0.0016f, Vector3.zero, 5);
                }
                m.Box("ml-shoe", V(0f, Saddle, 0.006f), V(0.105f, 0.016f, 0.012f));
                m.Loft("ml-shoe", new[] { V(0f, 0.225f, -0.010f), V(0f, 0.38f, -0.009f), V(0f, Nut + 0.004f, -0.008f) }, new[] { W(0.034f, 0.014f), W(0.032f, 0.013f), W(0.030f, 0.012f) }, Vector3.up, 16, 4);
                for (var k = 0; k < 8; k++) { var y = Nut - 0.036f * k - 0.030f; m.Box("ml-linen", V(0f, y, 0.0035f), V(0.064f, 0.0012f, 0.0012f)); }
                m.Box("ml-linen", V(0f, Nut, 0.005f), V(0.060f, 0.005f, 0.006f));
                // The pegbox, bent back almost square.
                Vector3 bend = V(0f, Nut + 0.012f, -0.008f), end = V(0f, Nut + 0.050f, -0.190f);
                m.Limb("ml-shoe", bend, end, 0.028f, 0.017f, Vector3.zero, 6);
                for (var k = 0; k < 11; k++) { var p = Vector3.Lerp(bend, end, 0.10f + 0.08f * k); var s = k % 2 == 0 ? -1f : 1f; m.Limb("ml-shoe", p, p + V(s * 0.052f, 0f, 0f), 0.0036f, 0.0032f, Vector3.zero, 7); m.Ball("ml-shoe", p + V(s * 0.056f, 0f, 0f), V(0.009f, 0.0035f, 0.007f), 0, 0f, false, 6, 9); }
            }, lute);
            for (var i = 0; i < Courses; i++)
            {
                var n = i;
                course[i] = Pivot(lute, "Course", Vector3.zero);
                Later("Gut", Vector3.zero, m =>
                {
                    foreach (var s in n == 0 ? new[] { 0f } : new[] { -0.0013f, 0.0013f })
                        m.Limb("ml-gut", V(Course(n) * 1.25f + s, Saddle, 0.0115f), V(Course(n) * 0.85f + s, Nut, 0.0080f), 0.00035f + 0.00009f * n, 0.00035f + 0.00009f * n, Vector3.zero, 5);
                }, course[i]);
            }
            // His hands: one over the strings by the rose, one around the neck.
            pluckHand = Pivot(player, "Right", V(0.262f, 0.900f, 0.140f));
            fretHand = Pivot(player, "Left", Vector3.zero);
            Later("Right arm", Vector3.zero, m =>
            {
                Vector3 to = player_(lute, V(0.010f, 0.035f, 0.050f)) - V(0.262f, 0.900f, 0.140f);
                Arm(m, "ml-blue", "ml-skin", V(-0.094f, 0.105f, -0.16f), Vector3.zero, to * 0.74f, V(0.2f, 0.5f, 1f), 0.75f, 1);
            }, pluckHand);
            Later("Left arm", Vector3.zero, m =>
            {
                // It comes up from below the neck, and the fingers bend over onto the strings.
                var neck = player_(lute, V(0f, Nut - 0.10f, 0.030f));
                Arm(m, "ml-blue", "ml-skin", V(-0.168f, 1.005f, -0.02f), V(-0.330f, 0.775f, 0.150f), neck + V(0.005f, -0.088f, 0.020f), V(-0.25f, 0.1f, 1f), 0.72f, -1);
            }, fretHand);
            playerHead = Pivot(player, "Head", V(0f, 1.250f, 0.014f));
            Later("Face", Vector3.zero, m =>
            {
                Locks(m, "ml-fair", Skull, 0.120f, 320, 0.0044f, 0.0074f, 0.036f, 33, true);
                m.Turned("ml-cap", Skull + V(0f, 0.078f, -0.016f), new[] { W(0.080f, -0.016f), W(0.092f, -0.010f), W(0.097f, 0.002f), W(0.096f, 0.012f), W(0.088f, 0.030f), W(0.064f, 0.044f), W(0.030f, 0.051f), W(0.001f, 0.053f) }, 36);
            }, playerHead);
            LeonardoFaces.Put(playerHead, Eyes_, LeonardoFaces.Musician, 0.7f);
            Solid_(player, 0.1f, 1.45f, 0.24f);
            playerShoulder = touch.Add("player", player, V(-0.17f, 1.04f, -0.02f), V(0.17f, 1.04f, -0.02f), 0.09f);
            luteSoft = touch.Add("lute", lute, V(0f, -0.08f, 0.01f), V(0f, 0.16f, 0.01f), 0.03f);
        }

        /// From a pivot's frame into that of what holds it, without asking Unity, which only answers on its own thread.
        static Vector3 player_(Transform _, Vector3 p) => LuteAt + LuteTurn * p;
        static readonly Vector3 LuteAt = new Vector3(0.085f, 0.795f, 0.235f);
        static readonly Quaternion LuteTurn = Quaternion.LookRotation(new Vector3(0.06f, 0.22f, 1f).normalized, new Vector3(-0.90f, 0.42f, 0.02f));

        AudioClip[] courses;
        void Pluck(ArtContext ctx, int i, float loud, int hand)
        {
            rung[i] = 1f;
            quiet = 4.5f;
            playerSeen = 4.5f;
            Plucked++;
            var c = (courses ??= Clips("lute", 6))[i];
            if (c != null && ctx.play != null) ctx.play(c, lute.position, loud, 1f, 0.8f);
            if (hand >= 0) ctx.feel?.Invoke(hand, 0.22f + 0.05f * i, 0.035f);
        }

        /// He plays. A finger drawn over his strings makes them sound, and he stops to let it.
        void Play(ArtContext ctx, bool there, float dt, Vector3 head)
        {
            for (var h = 0; h < 2 && there; h++)
            {
                var hand = h == 0 ? ctx.left : ctx.right;
                if (!hand.tracked) { over[h] = -9; continue; }
                var p = lute.InverseTransformPoint(hand.position);
                var on = p.y > Saddle - 0.03f && p.y < Nut && Mathf.Abs(p.z - 0.02f) < 0.085f && Mathf.Abs(p.x) < 0.075f;
                var now = on ? Mathf.Clamp(Mathf.RoundToInt(p.x / 0.0098f + 2.5f), -1, Courses) : -9;
                if (on && over[h] > -9 && now != over[h])
                {
                    // Every string between where the finger was and where it is.
                    var step = now > over[h] ? 1 : -1;
                    for (var i = over[h] + step; i != now + step; i += step) if (i >= 0 && i < Courses) Pluck(ctx, i, Mathf.Clamp(0.35f + hand.velocity.magnitude * 0.5f, 0.35f, 0.95f), h);
                }
                over[h] = now;
            }
            // On a pane of glass a tap on it goes over all of them, one after another.
            strummed -= dt;
            if (luteSoft.Touched && luteSoft.Hand < 0 && strummed <= 0f) { Pluck(ctx, nextString, 0.7f, -1); nextString = (nextString + 1) % Courses; strummed = nextString == 0 ? 0.9f : 0.11f; }
            for (var i = 0; i < Courses; i++)
            {
                rung[i] = Mathf.Max(0f, rung[i] - dt * 0.9f);
                course[i].localPosition = V(0f, 0f, 0.0016f * rung[i] * Mathf.Sin(clock * (150f + 23f * i)));
            }
            quiet -= dt;
            if (playerShoulder.Touched) playerSeen = 4f;
            playerSeen -= dt;
            playerMet = Mathf.MoveTowards(playerMet, playerSeen > 0f ? 1f : 0f, dt * 1.4f);
            float k = Smooth(0f, 1f, playerMet), plays = quiet > 0f ? 0f : 1f;
            Vector3 At(Vector3 place) => player.InverseTransformPoint(root.TransformPoint(place)) - playerHead.localPosition;
            // His eyes are on his left hand, now and then on her.
            var glance = Smooth(0.55f, 0.8f, Mathf.Sin(clock * 0.41f));
            var to = Vector3.Lerp(Vector3.Lerp(player_(lute, V(0f, Nut - 0.1f, 0f)) - playerHead.localPosition, At(root.InverseTransformPoint(LisaMouth)), glance), At(here ? head : V(0f, eye, 0f)), k);
            playerYaw = Mathf.Lerp(playerYaw, Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -70f, 70f), dt > 0f ? 1f - Mathf.Exp(-dt * 3f) : 1f);
            var nod = Mathf.Clamp(-Mathf.Atan2(to.y, W(to.x, to.z).magnitude) * Mathf.Rad2Deg, -26f, 26f);
            playerHead.localRotation = Quaternion.Slerp(playerHead.localRotation, Quaternion.Euler(nod + 2f * plays * Mathf.Sin(clock * 3.49f), playerYaw * 0.9f, 4f * Mathf.Sin(clock * 0.87f) * plays), dt > 0f ? 1f - Mathf.Exp(-dt * 4f) : 1f);
            pluckHand.localRotation = Quaternion.Euler(1.6f * plays * Mathf.Sin(clock * 13.96f) - 5f * (1f - plays), 0f, 1.2f * plays * Mathf.Sin(clock * 6.98f));
            fretHand.localPosition = V(0.012f, -0.006f, 0f) * (plays * Mathf.Sin(Mathf.Floor(clock * 0.87f) * 2.4f));
            player.localScale = V(1f, 1f + 0.003f * Mathf.Sin(clock * 1.6f), 1f);
        }

        // ---- the dog ----

        static readonly Vector2 Bed_ = new Vector2(-1.45f, 1.72f);
        Transform dog, dogHead, dogTail, dogEyes;
        readonly Transform[] paws = new Transform[4];
        ArtTouch.Soft dogBack, dogCrown;
        Vector2 dogAt = Bed_;
        float dogYaw = 118f, dogSpeed, dogStep, dogDown = 1f, dogMind, dogPet, dogLong, dogRoll, dogWag, dogBreath;
        public Vector3 Dog => new Vector3(dogAt.x, 0f, dogAt.y);
        public ArtTouch.Soft DogBack => dogBack;
        public Transform DogHead => dogHead;
        public float DogRolled => dogRoll;

        /// Small and white, all curls, of the kind that sits on laps in paintings of the time.
        void MakeDog()
        {
            dog = Pivot(living, "Dog", V(dogAt.x, 0f, dogAt.y));
            // Curls: no two lie quite the same way.
            Vector3 Curl(Vector3 p, Vector3 way) => way + 0.7f * V(Mathf.Sin(p.y * 170f + p.z * 60f), Mathf.Sin(p.z * 150f + p.x * 90f), Mathf.Sin(p.x * 160f + p.y * 80f));
            Later("Curls", Vector3.zero, m =>
            {
                new ArtHide()
                    .Ball(V(0f, 0.205f, 0.075f), V(0.066f, 0.074f, 0.081f), 0.03f)
                    .Ball(V(0f, 0.205f, -0.010f), V(0.060f, 0.064f, 0.096f), 0.03f)
                    .Ball(V(0f, 0.208f, -0.100f), V(0.064f, 0.070f, 0.064f), 0.03f)
                    .Ball(V(0f, 0.258f, 0.130f), V(0.043f, 0.058f, 0.047f), 0.03f)
                    .Skin(m, 0.0110f, _ => "ml-dog").Fur(m, 2600, 0.032f, 0.0072f, 1, _ => "ml-dog", p => Curl(p, V(p.x * 3f, -0.8f, -0.7f)), null, 0.16f);
                m.Loft("ml-red", new[] { V(0f, 0.272f, 0.150f), V(0f, 0.284f, 0.156f) }, new[] { W(0.050f, 0.047f), W(0.049f, 0.046f) }, V(0f, 1f, 0.4f), 20, 2);
                m.Ball("ml-gold", V(0f, 0.258f, 0.206f), Vector3.one * 0.009f, 0, 0f, false, 7, 10);
            }, dog);
            dogHead = Pivot(dog, "Head", V(0f, 0.305f, 0.158f));
            var skull = new ArtHide()
                .Ball(V(0f, 0.022f, 0.008f), V(0.050f, 0.046f, 0.050f), 0.02f)
                .Limb(V(0f, -0.020f, -0.020f), V(0f, 0.010f, 0f), 0.040f, 0.042f, 0.02f)
                .Balls(V(0.022f, 0.004f, 0.028f), V(0.024f, 0.024f, 0.026f), 0.016f)
                .Limb(V(0f, 0.010f, 0.040f), V(0f, 0.004f, 0.076f), 0.0235f, 0.0170f, 0.016f)
                .Ball(V(0f, -0.011f, 0.056f), V(0.0150f, 0.0100f, 0.0190f), 0.010f);
            var eye = skull.Eyes(V(0.0185f, 0.0300f, 0.020f), V(0.40f, 0.14f, 1f), 0.0100f);
            Later("Head", Vector3.zero, m =>
            {
                // Short on the muzzle and parted from the eyes, a tuft on the crown.
                skull.Skin(m, 0.0068f, _ => "ml-dog").Fur(m, 1500, 0.0200f, 0.0048f, 6, _ => "ml-dog", p => p.z > 0.050f ? V(p.x * 40f, -0.5f, -1f) : Curl(p, V(p.x * 14f, p.y > 0.05f ? 0.6f : -0.3f, -1f)), null, 0.13f);
                foreach (var s in new[] { -1f, 1f })
                    // Long ears the color of sand, that hang and swing out a little.
                    new ArtHide().Limb(V(s * 0.043f, 0.034f, -0.004f), V(s * 0.058f, -0.010f, 0.000f), 0.0120f, 0.0170f, 0.01f, 0.7f).Limb(V(s * 0.058f, -0.010f, 0.000f), V(s * 0.060f, -0.042f, 0.004f), 0.0170f, 0.0120f, 0.01f, 0.7f)
                        .Skin(m, 0.0065f, _ => "ml-fair").Fur(m, 420, 0.026f, 0.0052f, 9 + (int)s, _ => "ml-fair", p => Curl(p, V(s * 0.4f, -2.2f, 0f)), null, 0.12f);
                new ArtHide().Ball(V(0f, 0.0120f, 0.0925f), V(0.0095f, 0.0072f, 0.0068f), 0.003f).Balls(V(0.0050f, 0.0085f, 0.0915f), V(0.0050f, 0.0050f, 0.0055f), 0.003f)
                    .Cut(V(0.0046f, 0.0110f, 0.0990f), V(0.0020f, 0.0020f, 0.0030f), 0.0015f).Cut(V(-0.0046f, 0.0110f, 0.0990f), V(0.0020f, 0.0020f, 0.0030f), 0.0015f).Skin(m, 0.0023f, _ => "ml-ink");
            }, dogHead);
            dogEyes = Pivot(dogHead, "Eyes", V(0f, eye.center.y, eye.center.z));
            Later("Eyes", Vector3.zero, m =>
            {
                foreach (var s in new[] { -1f, 1f })
                    m.Eye((s > 0f ? eye : eye.Other).From(V(0f, eye.center.y, eye.center.z)), "ml-ink", "ml-dogeye", "ml-eyewhite", "ml-dog", Vector2.one * 0.46f, new ArtMesh.Lids { open = new Vector2(0.90f, 0.80f), square = 2f, hair = 0.60f });
            }, dogEyes);
            dogTail = Pivot(dog, "Tail", V(0f, 0.245f, -0.150f));
            Later("Tail", Vector3.zero, m =>
            {
                var plume = new ArtHide();
                for (var k = 0; k < 6; k++) { var a = 0.4f + k * 0.42f; plume.Ball(V(0f, 0.052f * Mathf.Sin(a), 0.030f - 0.055f * Mathf.Cos(a) * 0.6f - 0.012f), Vector3.one * (0.019f - 0.0004f * k), 0.01f); }
                plume.Skin(m, 0.0085f, _ => "ml-dog").Fur(m, 520, 0.034f, 0.0062f, 20, _ => "ml-dog", p => Curl(p, V(0f, 1f, -1f)), null, 0.25f);
            }, dogTail);
            for (var k = 0; k < 4; k++)
            {
                var front = k < 2;
                paws[k] = Pivot(dog, "Leg", V((k % 2 * 2 - 1) * 0.040f, 0.170f, front ? 0.095f : -0.110f));
                var n = k;
                Later("Leg", Vector3.zero, m =>
                    new ArtHide().Ball(V(0f, -0.045f, 0f), V(0.023f, 0.060f, 0.027f), 0.02f).Ball(V(0f, -0.115f, 0.002f), V(0.018f, 0.044f, 0.020f), 0.015f).Ball(V(0f, -0.155f, 0.008f), V(0.018f, 0.015f, 0.025f), 0.01f)
                        .Skin(m, 0.0080f, _ => "ml-dog").Fur(m, 420, 0.026f, 0.0060f, 30 + n, _ => "ml-dog", p => Curl(p, V(p.x, -1.2f, -0.2f)), null, 0.14f), paws[k]);
            }
            dogBack = touch.Add("dog", dog, V(0f, 0.21f, -0.10f), V(0f, 0.23f, 0.10f), 0.085f);
            dogCrown = touch.Add("dog", dogHead, V(0f, 0.03f, -0.01f), V(0f, 0.02f, 0.03f), 0.062f);
        }

        /// It lies by her chair. Someone who crouches or holds out a hand is worth getting up for, and petted a while it rolls over.
        void Attend(ArtContext ctx, bool there)
        {
            var dt = ctx.deltaTime;
            var held = Vector3.zero;
            var offered = there && ArtTouch.Offered(ctx, dogHead.position, 0.9f, out held) && root.InverseTransformPoint(held).y < 0.85f;
            var pet = Mathf.Max(dogBack.Pet, dogCrown.Pet);
            dogPet = Mathf.MoveTowards(dogPet, pet, dt * 2.5f);
            dogLong = pet > 0.2f ? Mathf.Min(6f, dogLong + dt) : Mathf.Max(0f, dogLong - dt * 0.6f);
            var inside = House(feet.x, feet.z);
            if (inside && (pet > 0f || offered || there && ArtTouch.Beckons(ctx, root.TransformPoint(Dog), 6f))) dogMind = 14f;
            dogMind = inside ? dogMind - dt : 0f;
            // To whoever called, else back to its place.
            var goal = dogMind > 0f ? W(feet.x, feet.z) : Bed_;
            var to = goal - dogAt;
            float far = to.magnitude, stop = dogMind > 0f ? 0.55f : 0.05f, want = 0f;
            var way_ = Vector2.zero;
            if (far > stop && dogRoll < 0.05f && pet <= 0f)
            {
                way_ = to / far;
                want = Mathf.Clamp((far - stop + 0.1f) * 1.4f, 0.25f, 1.5f);
                // Both the very next step and one a little farther on must be free, or it would stand at a corner for good.
                var soon = Mathf.Max(0.004f, (dogSpeed + dt * 4f) * dt);
                for (var k = 0; k < 11; k++)
                {
                    var a = (k + 1) / 2 * 0.40f * (k % 2 == 0 ? 1f : -1f);
                    var tried = W(way_.x * Mathf.Cos(a) - way_.y * Mathf.Sin(a), way_.x * Mathf.Sin(a) + way_.y * Mathf.Cos(a));
                    var next = dogAt + tried * 0.22f;
                    if (!DogCan(next.x, next.y) || !DogCan(dogAt.x + tried.x * soon, dogAt.y + tried.y * soon)) { if (k == 10) want = 0f; continue; }
                    way_ = tried;
                    break;
                }
            }
            dogDown = Mathf.MoveTowards(dogDown, dogMind > 0f || want > 0f ? 0f : 1f, dt * 1.4f);
            dogSpeed = Mathf.MoveTowards(dogSpeed, dogDown < 0.4f ? want : 0f, dt * 4f);
            if (dogSpeed > 0.02f && way_ != Vector2.zero)
            {
                var next = dogAt + way_ * (dogSpeed * dt);
                if (DogCan(next.x, next.y)) dogAt = next;
                dogYaw = Mathf.LerpAngle(dogYaw, Mathf.Atan2(way_.x, way_.y) * Mathf.Rad2Deg, 1f - Mathf.Exp(-dt * 8f));
            }
            dogStep += dogSpeed * dt * 19f;
            dogRoll = Mathf.MoveTowards(dogRoll, dogLong > 3f && dogSpeed < 0.02f ? 1f : dogLong < 0.8f ? 0f : dogRoll, dt * 1.7f);
            float low = Smooth(0f, 1f, Mathf.Max(dogDown, dogRoll)), roll = Smooth(0f, 1f, dogRoll), going = Mathf.Clamp01(dogSpeed / 0.5f), gladly = Mathf.Max(dogPet, offered ? 0.5f : dogMind > 0f ? 0.3f : 0f);
            dogWag += dt * Mathf.Lerp(1.5f, 21f, Mathf.Clamp01(gladly * 1.6f));
            dog.localPosition = V(dogAt.x, -0.118f * low * (1f - roll) - 0.045f * roll + 0.012f * going * Mathf.Abs(Mathf.Sin(dogStep)) + 0.003f * Mathf.Sin(clock * 2.6f) * low, dogAt.y);
            // On its back it turns about its own middle, not about the floor.
            var over_ = Quaternion.Euler(0f, dogYaw + 3f * gladly * Mathf.Sin(dogWag) * (1f - roll), 0f) * Quaternion.Euler(0f, 0f, (152f + 7f * Mathf.Sin(clock * 3.1f)) * roll);
            dog.localPosition += V(0f, 0.20f, 0f) - over_ * V(0f, 0.20f, 0f) - V(0f, 0.075f * roll, 0f);
            dog.localRotation = over_;
            for (var k = 0; k < 4; k++)
                paws[k].localRotation = Quaternion.Euler(Mathf.Lerp((k == 0 || k == 3 ? 34f : -34f) * going * Mathf.Sin(dogStep), (k < 2 ? -84f : -78f) * (1f - roll) + (k < 2 ? -62f + 16f * Mathf.Sin(clock * 4f + k) : 30f + 12f * Mathf.Sin(clock * 3.3f + k)) * roll, low), 0f, 0f);
            var by = dogCrown.Touched ? dogCrown.At : dogBack.Touched ? dogBack.At : held;
            var it = dog.InverseTransformPoint(by != Vector3.zero ? by : root.TransformPoint(feet + Vector3.up * 1.4f)) - dogHead.localPosition;
            var minds = by != Vector3.zero || dogMind > 0f || inside && (feet - Dog).magnitude < 2.2f;
            var face = minds ? Quaternion.Euler(Mathf.Clamp(-Mathf.Atan2(it.y, W(it.x, it.z).magnitude) * Mathf.Rad2Deg, -42f, 20f), Mathf.Clamp(Mathf.Atan2(it.x, Mathf.Max(it.z, 0.05f)) * Mathf.Rad2Deg, -62f, 62f), 9f * Mathf.Sin(clock * 0.7f)) : Quaternion.Euler(24f * low, 0f, 0f);
            face = Quaternion.Slerp(face, Quaternion.Euler(-26f, 0f, 12f * Mathf.Sin(clock * 1.3f)), roll);
            dogHead.localRotation = Quaternion.Slerp(dogHead.localRotation, face, dt > 0f ? 1f - Mathf.Exp(-dt * 5f) : 1f);
            var shut = dogCrown.Pet > 0.5f || !minds && Mathf.Repeat(clock, 11f) < 6f || Mathf.Repeat(clock, 3.9f) < 0.12f;
            dogEyes.localScale = new Vector3(1f, Mathf.MoveTowards(dogEyes.localScale.y, shut ? 0.05f : 1f, dt * 6f), 1f);
            dogTail.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(4f, 34f, gladly) * Mathf.Sin(dogWag));
            dogBreath -= dt;
            if (there && ctx.play != null && dogBreath <= 0f && gladly > 0.35f)
            {
                var pants = dogPet > 0.3f;
                var c = Clip((pants ? "dog-pant-" : "dog-sniff-") + chance.Next(2));
                dogBreath = pants ? Chance(2.4f, 3.8f) : Chance(1.8f, 3f);
                // It is a small dog.
                if (c != null) ctx.play(c, dogHead.position, 0.26f, Chance(1.30f, 1.42f), 0.5f);
            }
        }

        // ---- the ducks ----

        sealed class Duck { public Transform at, head; public Vector2 where, go; public float yaw, seed, dip, wake; public ArtTouch.Soft back; }
        readonly List<Duck> ducks = new List<Duck>();
        readonly Vector4[] rings = new Vector4[8];
        int nextRing;
        public Vector3 DuckAt(int i) => ducks[i].at.localPosition;
        /// Where one can stand to reach them: the bank below the bridge.
        public static readonly Vector3 Bank = new Vector3(19.4f, 0f, 241f);

        void MakeDucks()
        {
            for (var i = 0; i < 6; i++)
            {
                var d = new Duck { seed = i * 1.9f, where = W(28f + 2.4f * Mathf.Sin(i * 2.1f), 236f + 2.6f * i), yaw = i * 60f };
                d.go = d.where;
                d.at = Pivot(living, "Duck", V(d.where.x, Lake, d.where.y));
                var drake = i % 2 == 0;
                // A mallard: the drake gray with a brown breast and a green head, the duck in streaks of brown.
                string Coat(Vector3 p)
                {
                    var wing = Mathf.Abs(p.x) > 0.045f && p.y > 0.052f;
                    if (wing && p.z < -0.038f && p.z > -0.070f && p.y < 0.088f) return p.z > -0.044f || p.z < -0.064f ? "ml-linen" : "ml-blue";
                    if (!drake) return Mathf.Sin(p.z * 210f + 4f * Mathf.Sin(p.y * 90f)) * Mathf.Sin(p.x * 150f + p.z * 40f) > 0.05f ? "ml-duckdark" : "ml-duckbuff";
                    return p.z > 0.062f ? "ml-chest" : p.z < -0.165f ? (p.y > 0.066f ? "ml-ink" : "ml-linen") : wing || p.y > 0.098f ? "ml-duckdark" : "ml-duckgray";
                }
                var n = i;
                Later("Body", Vector3.zero, m => new ArtHide()
                    .Ball(V(0f, 0.052f, -0.020f), V(0.084f, 0.064f, 0.142f), 0.03f)
                    .Ball(V(0f, 0.064f, 0.088f), V(0.060f, 0.056f, 0.060f), 0.04f)
                    .Limb(V(0f, 0.072f, -0.120f), V(0f, 0.092f, -0.215f), 0.040f, 0.012f, 0.03f)
                    .Balls(V(0.064f, 0.080f, -0.020f), V(0.024f, 0.036f, 0.092f), 0.012f)
                    .Limbs(V(0.056f, 0.090f, -0.080f), V(0.020f, 0.102f, -0.178f), 0.017f, 0.005f, 0.008f)
                    .Skin(m, 0.0105f, Coat).Fur(m, 1300, 0.030f, 0.0100f, 130 + n, Coat, p => V(p.x * 0.6f, 0.15f, -1f), null, 0.05f), d.at);
                d.head = Pivot(d.at, "Head", V(0f, 0.090f, 0.115f));
                string Hood(Vector3 p) => drake ? (p.y < 0.021f && p.y > 0.013f ? "ml-linen" : p.y <= 0.013f ? "ml-chest" : "ml-duckgreen")
                    : p.y > 0.128f || Mathf.Abs(p.y - 0.117f - 0.10f * (p.z - 0.03f)) < 0.0045f && p.y > 0.09f ? "ml-duckdark" : Mathf.Sin(p.y * 260f + p.z * 90f) > 0.45f ? "ml-duckdark" : "ml-duckbuff";
                var skull = new ArtHide()
                    .Limb(V(0f, -0.030f, -0.008f), V(0f, 0.045f, 0.002f), 0.038f, 0.0235f, 0.02f)
                    .Limb(V(0f, 0.045f, 0.002f), V(0f, 0.100f, 0.010f), 0.0235f, 0.0235f, 0.02f)
                    .Ball(V(0f, 0.116f, 0.018f), V(0.0275f, 0.0270f, 0.0370f), 0.016f)
                    .Balls(V(0.013f, 0.107f, 0.026f), V(0.0165f, 0.0155f, 0.0220f), 0.012f);
                var eye = skull.Eyes(V(0f, 0.121f, 0.028f), V(1f, 0.12f, 0.30f), 0.0050f);
                Later("Head", Vector3.zero, m =>
                {
                    skull.Skin(m, 0.0065f, Hood).Fur(m, 760, 0.0120f, 0.0044f, 140 + n, Hood, p => p.y > 0.09f ? V(p.x * 6f, -0.15f, -1f) : V(0f, -1f, -0.2f), null, 0.04f);
                    // A flat bill, broader at its end, with a line where it opens, two nostrils and a dark nail.
                    string bill = drake ? "ml-duckbill" : "ml-sleeve";
                    m.Loft(bill, new[] { V(0f, 0.1130f, 0.0460f), V(0f, 0.1085f, 0.0640f), V(0f, 0.1050f, 0.0840f), V(0f, 0.1040f, 0.0980f), V(0f, 0.1035f, 0.1050f) }, new[] { W(0.0120f, 0.0105f), W(0.0110f, 0.0062f), W(0.0125f, 0.0036f), W(0.0118f, 0.0030f), W(0.0040f, 0.0012f) }, Vector3.forward, 16, 4);
                    m.Loft(bill, new[] { V(0f, 0.1010f, 0.0460f), V(0f, 0.1000f, 0.0700f), V(0f, 0.0995f, 0.0920f), V(0f, 0.1000f, 0.1010f) }, new[] { W(0.0100f, 0.0050f), W(0.0095f, 0.0026f), W(0.0098f, 0.0020f), W(0.0030f, 0.0010f) }, Vector3.forward, 14, 3);
                    m.Ball("ml-ink", V(0f, 0.1050f, 0.1025f), V(0.0032f, 0.0016f, 0.0030f), 0, 0f, false, 5, 8);
                    foreach (var s in new[] { -1f, 1f })
                    {
                        m.Ball("ml-ink", V(s * 0.0058f, 0.1130f, 0.0655f), V(0.0009f, 0.0010f, 0.0026f), 0, 0f, false, 5, 8);
                        m.Eye(s > 0f ? eye : eye.Other, "ml-ink", "ml-dogeye", "ml-eyewhite", drake ? "ml-duckgreen" : "ml-duckbuff", Vector2.one * 0.56f, new ArtMesh.Lids { open = new Vector2(0.90f, 0.84f), square = 2f, hair = 0.35f });
                    }
                }, d.head);
                d.back = touch.Add("duck", d.at, V(0f, 0.08f, -0.10f), V(0f, 0.08f, 0.07f), 0.08f);
                ducks.Add(d);
            }
        }

        static bool Wet(Vector2 p, out float stands)
        {
            var d = OnRiver(p.x, p.y, out var v);
            stands = Bed(v);
            return d < 10f && Under(p.x, p.y) < stands - 0.16f;
        }

        void Ring(Vector2 at, float strong)
        {
            rings[nextRing] = new Vector4(at.x, at.y, clock, strong);
            nextRing = (nextRing + 1) % rings.Length;
            Shader.SetGlobalVectorArray("_LeoRing", rings);
        }

        void Swim(ArtContext ctx, bool there)
        {
            var dt = ctx.deltaTime;
            if ((feet - Bridge).sqrMagnitude > 90f * 90f) return;
            // A hand held out low over the bank brings them; someone in a hurry sends them off.
            Vector2? call = null;
            if (there)
                foreach (var h in new[] { ctx.left, ctx.right })
                {
                    var p = root.InverseTransformPoint(h.position);
                    if (h.tracked && h.grip < 0.55f && h.velocity.magnitude < 0.9f && p.y < feet.y + 0.95f && W(p.x - feet.x, p.z - feet.z).magnitude > 0.28f) call = W(p.x, p.z);
                }
            for (var i = 0; i < ducks.Count; i++)
            {
                var d = ducks[i];
                var to = d.go - d.where;
                if (call.HasValue && (call.Value - d.where).sqrMagnitude < 225f) to = call.Value + W(0.34f * Mathf.Sin(d.seed * 3f), 0.34f * Mathf.Cos(d.seed * 3f)) - d.where;
                else if (to.magnitude < 0.5f || Mathf.Repeat(clock + d.seed * 5f, 19f) < dt) d.go = W(28.5f + 4.2f * (Hash((int)clock, i, 88) * 2f - 1f), Mathf.Lerp(230f, 250f, Hash((int)clock, i, 89)));
                var near_ = W(feet.x, feet.z) - d.where;
                var pace = Mathf.Clamp(to.magnitude * 0.5f, 0f, call.HasValue ? 0.75f : 0.28f);
                if (!call.HasValue && there && near_.magnitude < 1.6f) { to = -near_; pace = 0.8f; }
                foreach (var o in ducks) if (o != d && (o.where - d.where).sqrMagnitude < 0.20f) to += (d.where - o.where) * 3f;
                if (d.back.Touched) pace = 0f;
                d.dip = d.dip > 0f ? d.dip - dt : !call.HasValue && Mathf.Repeat(clock + d.seed * 7f, 23f) < dt ? 2.6f : d.dip;
                if (d.dip > 0f) pace = 0f;
                if (to.sqrMagnitude > 1e-4f && pace > 0.02f) d.yaw = Mathf.LerpAngle(d.yaw, Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg, 1f - Mathf.Exp(-dt * 2.2f));
                var next = d.where + W(Mathf.Sin(d.yaw * Mathf.Deg2Rad), Mathf.Cos(d.yaw * Mathf.Deg2Rad)) * (pace * dt);
                if (Wet(next, out var stands)) d.where = next; else { d.go = W(28.5f, 240f + 2f * (i - 3)); Wet(d.where, out stands); }
                d.wake -= dt * (0.25f + pace);
                if (d.wake <= 0f && pace > 0.1f) { d.wake = 0.8f; Ring(d.where, 0.45f); }
                var under = Smooth(2.6f, 2.2f, d.dip) * Smooth(0f, 0.4f, d.dip);
                d.at.localPosition = V(d.where.x, stands - 0.012f + 0.006f * Mathf.Sin(clock * 1.7f + d.seed) - 0.05f * under, d.where.y);
                d.at.localRotation = Quaternion.Euler(74f * under, d.yaw, 2f * Mathf.Sin(clock * 1.1f + d.seed));
                var look = d.at.InverseTransformPoint(root.TransformPoint(feet + Vector3.up));
                var turn = near_.magnitude < 6f ? Mathf.Clamp(Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg, -70f, 70f) : 25f * Mathf.Sin(clock * 0.5f + d.seed);
                d.head.localRotation = Quaternion.Slerp(d.head.localRotation, Quaternion.Euler(8f * Mathf.Sin(clock * 2.4f + d.seed) * (pace > 0.05f ? 1f : 0.2f) + 14f * d.back.Pet, turn, 0f), dt > 0f ? 1f - Mathf.Exp(-dt * 3f) : 1f);
                if (d.dip > 2.2f && d.dip - dt <= 2.2f)
                {
                    Ring(d.where, 1f);
                    var c = Clip("dip-" + chance.Next(3));
                    if (there && c != null && ctx.play != null) ctx.play(c, d.at.position, 0.35f, Chance(1f, 1.2f), 1.5f);
                }
            }
        }

        // ---- what is heard ----

        protected override IEnumerable<string> Voices()
        {
            foreach (var one in new[] { "air", "trees", "river", "lute", "dip-0", "dip-1", "dip-2", "swift-0", "swift-1", "swift-2", "dog-pant-0", "dog-pant-1", "dog-sniff-0", "dog-sniff-1" }) yield return one;
            for (var i = 0; i < 4; i++) yield return "coat-" + i;
            for (var i = 0; i < Courses; i++) yield return "lute-" + i;
            for (var i = 0; i < 8; i++) foreach (var one in new[] { "grass-", "path-", "stone-" }) yield return one + i;
        }

        AudioSource wind, leaves, brook;
        bool listening;
        float cry = 6f;

        protected override int Underfoot(float x, float z) => House(x, z) || OnBridge(x, z) ? 2 : OnWay(x, z, out _) < 0.8f ? 1 : 0;

        void Hear(ArtContext ctx)
        {
            if (ctx.loop == null || ctx.play == null) return;
            var dt = ctx.deltaTime;
            if (!listening)
            {
                listening = true;
                wind = Begin(ctx, "air", null, 1f);
                leaves = Begin(ctx, "trees", V(-11f, 4f, -2f), 6f);
                brook = Begin(ctx, "river", V(28f, Lake, 255f), 5f);
                music = Begin(ctx, "lute", Player + V(-0.1f, 0.8f, 0f), 1.6f);
                Shod(Clips("grass", 8), Clips("path", 8), Clips("stone", 8));
            }
            var under = ctx.reading ? 0.35f : 1f;
            var out_ = House(feet.x, feet.z) ? 0.45f : 1f;
            Lean(wind, 0.17f * out_ * ArtBreeze.Calm * under, 3f, dt);
            Lean(leaves, 0.35f * out_ * ArtBreeze.Calm * under, 3f, dt);
            Lean(brook, 0.60f * under, 2.5f, dt);
            Lean(music, 0.62f * MusicWanted * under, 1.6f, dt);
            cry -= dt;
            if (cry <= 0f)
            {
                cry = Chance(7f, 16f);
                var c = Clip("swift-" + chance.Next(3));
                if (c != null) ctx.play(c, root.TransformPoint(feet + V(Chance(-30f, 30f), 16f, 26f)), 0.30f * out_, Chance(0.95f, 1.08f), 9f);
            }
            Step(ctx);
        }

        protected override void Hushed()
        {
            wind = leaves = brook = music = null;
            listening = false;
        }
    }
}
