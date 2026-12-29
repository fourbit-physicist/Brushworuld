using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Art
{
    /// What Leonardo's places have in common: people modeled in soft light, down to the eyelids and the fingers, and cloth
    /// that falls in folds. Nothing here is made of brushstrokes. Each place names its looks with a first part of its own.
    public abstract class LeonardoPlace : ArlesPlace
    {
        /// Whether the place is being made while the picture goes on, and not all in one frame: nothing alive in it is switched on until it is whole.
        protected bool Behind => !living.gameObject.activeSelf;

        /// A smooth sheet laid through points that are given: the thin plate a surveyor would bend over his stakes.
        protected sealed class Plate
        {
            readonly Vector3[] at;
            readonly double[] w;

            public Plate(Vector3[] points)
            {
                at = points;
                int n = at.Length, all = n + 3;
                var a = new double[all, all + 1];
                for (var i = 0; i < n; i++)
                {
                    for (var j = 0; j < n; j++) a[i, j] = Bend(at[i].x - at[j].x, at[i].z - at[j].z);
                    a[i, i] += 2.0;
                    a[i, n] = a[n, i] = 1;
                    a[i, n + 1] = a[n + 1, i] = at[i].x * 0.01;
                    a[i, n + 2] = a[n + 2, i] = at[i].z * 0.01;
                    a[i, all] = at[i].y;
                }
                for (var c = 0; c < all; c++)
                {
                    var best = c;
                    for (var r = c + 1; r < all; r++) if (System.Math.Abs(a[r, c]) > System.Math.Abs(a[best, c])) best = r;
                    if (best != c) for (var k = c; k <= all; k++) (a[c, k], a[best, k]) = (a[best, k], a[c, k]);
                    for (var r = 0; r < all; r++)
                    {
                        if (r == c) continue;
                        var f = a[r, c] / a[c, c];
                        if (f != 0) for (var k = c; k <= all; k++) a[r, k] -= f * a[c, k];
                    }
                }
                w = new double[all];
                for (var i = 0; i < all; i++) w[i] = a[i, all] / a[i, i];
            }

            static double Bend(double x, double z)
            {
                var r = x * x + z * z;
                return r < 1e-9 ? 0 : r * System.Math.Log(r) * 0.5;
            }

            public float At(float x, float z)
            {
                var n = at.Length;
                var y = w[n] + w[n + 1] * x * 0.01 + w[n + 2] * z * 0.01;
                for (var i = 0; i < n; i++) y += w[i] * Bend(x - at[i].x, z - at[i].z);
                return (float)y;
            }

            public static Vector3[] Points(string all)
            {
                var found = new List<Vector3>();
                foreach (var one in all.Split(' '))
                {
                    var n = one.Split(',');
                    found.Add(new Vector3(float.Parse(n[0], System.Globalization.CultureInfo.InvariantCulture), float.Parse(n[2], System.Globalization.CultureInfo.InvariantCulture), float.Parse(n[1], System.Globalization.CultureInfo.InvariantCulture)));
                }
                return found.ToArray();
            }
        }

        /// Not Van Gogh's faces: his own are in LeonardoFaces.
        protected override IEnumerable<string> Fetch(bool behind) { yield break; }

        static float Bump(float x, float y, float cx, float cy, float wx, float wy)
        {
            float a = (x - cx) / wx, b = (y - cy) / wy;
            return Mathf.Exp(-a * a - b * b);
        }

        /// A head that looks along z, its middle between the ears at `at`. `age` 0 to 1 hollows the cheeks and draws the brow.
        /// The look turns to its other color at the lips and, a little, on the cheeks.
        protected void Head(ArtMesh m, string skin, Vector3 at, float age, float seed, bool shut = false)
        {
            int across = ArtLevel.Light ? 36 : 64, up = ArtLevel.Light ? 28 : 48;
            var wide = 0.074f + 0.004f * Hash((int)(seed * 17f), 1, 91);
            var nose = 0.024f + 0.007f * Hash((int)(seed * 17f), 2, 91);
            Vector3 Face(float az, float el)
            {
                float ce = Mathf.Cos(el), side = Mathf.Abs(az);
                var d = new Vector3(Mathf.Sin(az) * ce, Mathf.Sin(el), Mathf.Cos(az) * ce);
                var front = Mathf.Max(0f, Mathf.Cos(az));
                var jaw = 1f - 0.24f * Smooth(-0.15f, -1.05f, el) * Smooth(0f, 1.2f, side);
                var p = new Vector3(d.x * wide * jaw, d.y * (el < 0f ? 0.118f : 0.112f), d.z * (d.z > 0f ? 0.094f : 0.100f));
                var o = 0f;
                // The nose: a ridge from between the eyes that ends in a tip and two wings.
                var down = Mathf.InverseLerp(0.12f, -0.27f, el);
                o += nose * Mathf.Exp(-Mathf.Pow(az / Mathf.Lerp(0.085f, 0.15f, down), 2f)) * Smooth(0f, 1f, down) * Smooth(-0.42f, -0.29f, el);
                o += 0.006f * Bump(side, el, 0.13f, -0.29f, 0.07f, 0.06f);
                o += 0.0055f * Bump(side, el, 0.34f, 0.20f, 0.26f, 0.075f) - 0.0105f * Bump(side, el, 0.36f, 0.035f, 0.17f, 0.105f);
                o += 0.005f * Bump(side, el, 0.62f, -0.17f, 0.24f, 0.15f) - 0.007f * age * Bump(side, el, 0.62f, -0.48f, 0.22f, 0.17f);
                o += 0.0065f * Bump(az, el, 0f, -0.485f, 0.20f, 0.040f) + 0.0075f * Bump(az, el, 0f, -0.585f, 0.17f, 0.042f) - 0.0045f * Bump(az, el, 0f, -0.535f, 0.25f, 0.018f);
                o -= 0.0035f * Bump(az, el, 0f, -0.69f, 0.22f, 0.05f);
                o += 0.0095f * Bump(az, el, 0f, -0.88f, 0.26f, 0.15f);
                o -= 0.0022f * age * front * Mathf.Sin(el * 46f) * Bump(az, el, 0f, 0.50f, 0.55f, 0.18f);
                return at + p + d * o;
            }
            m.Grid(skin, across, up, (u, v) => Face((u - 0.5f) * 6.28318f, (v - 0.5f) * 3.1f), (u, v) => new Vector2(u * 0.5f, v * 0.3f), p => p - at,
                (u, v) =>
                {
                    float az = (u - 0.5f) * 6.28318f, el = (v - 0.5f) * 3.1f, side = Mathf.Abs(az);
                    var lips = Mathf.Max(Bump(az, el, 0f, -0.485f, 0.21f, 0.045f), Bump(az, el, 0f, -0.585f, 0.18f, 0.048f));
                    var deep = 0.16f * Bump(az, el, 0f, -0.535f, 0.24f, 0.02f) + 0.10f * Bump(side, el, 0.36f, 0.05f, 0.17f, 0.09f) + 0.10f * Bump(side, el, 0.08f, -0.36f, 0.05f, 0.03f);
                    return new Vector4(-deep, 0f, 0f, Mathf.Clamp01(0.75f * lips + 0.16f * Bump(side, el, 0.62f, -0.22f, 0.24f, 0.17f)));
                });
            for (var s = -1; s <= 1; s += 2)
            {
                var eye_ = at + new Vector3(s * 0.0285f, 0.0045f, 0.0765f);
                if (!shut)
                {
                    m.Ball(P("eyewhite"), eye_, Vector3.one * 0.0122f, 0, 0f, false, 8, 14);
                    m.Ball(P("iris"), eye_ + V(-s * 0.0006f, -0.0004f, 0.0072f), V(0.0064f, 0.0064f, 0.0052f), 0, 0f, false, 6, 14);
                    m.Ball(P("ink"), eye_ + V(-s * 0.0006f, -0.0004f, 0.0108f), V(0.0028f, 0.0028f, 0.0020f), 0, 0f, false, 5, 10);
                    m.Ball(P("eyewhite"), eye_ + V(-0.0022f, 0.0022f, 0.0122f), Vector3.one * 0.0011f, 0, 0f, false, 4, 6);
                }
                // The lids, heavy as he drew them: a shell over the ball, open lower down.
                void Lid(float from, float to) => m.Grid(skin, 14, 5, (u, v) =>
                {
                    float az = Mathf.Lerp(-1.45f, 1.45f, u), el = Mathf.Lerp(from, to, v) * Mathf.Cos(az * 0.85f), r = 0.0136f;
                    return eye_ + new Vector3(Mathf.Sin(az), Mathf.Sin(el) * 1f, Mathf.Cos(az) * Mathf.Cos(el)) * r;
                }, (u, v) => new Vector2(u * 0.03f, v * 0.02f), p => p - eye_, (u, v) => new Vector4(v < 0.1f ? -0.22f : 0.02f, 0f, 0f, 0.10f));
                Lid(shut ? -0.35f : 0.13f, 1.35f);
                Lid(-0.36f, -1.3f);
                // The ear: a rim around a hollow.
                var ear = at + new Vector3(s * (wide + 0.001f), -0.006f, -0.010f);
                m.Ball(skin, ear, V(0.008f, 0.029f, 0.017f), 0, 0f, false, 8, 12);
                m.Limb(skin, ear + V(s * 0.006f, -0.022f, 0.004f), ear + V(s * 0.008f, 0.022f, 0.004f), 0.004f, 0.005f, V(s * 0.003f, 0.004f, -0.018f), 6);
            }
        }

        /// What makes one face differ from another. Lengths are in meters on a head of ordinary size.
        /// Makes a person solid, so that a card opens beside them and not behind them.
        protected static void Solid_(Transform on, float low, float high, float wide)
        {
            var c = on.gameObject.AddComponent<CapsuleCollider>();
            c.radius = wide;
            c.height = high - low;
            c.center = V(0f, (low + high) * 0.5f, 0f);
        }

        protected struct Looks
        {
            public float wide, nose, noseWide, jaw, lips, mouth, smile, open, brow, chin, lashes;
            /// 0 to 1: how young and round it is, with no edge anywhere. Such a face is drawn finer too, and hair hides its ears.
            public float soft;
            /// Drawn with no opening for the eyes: what the lids of a blink are cut from.
            public bool shut;
            public static Looks Plain => new Looks { wide = 0.074f, nose = 0.019f, noseWide = 0.0095f, jaw = 0.22f, lips = 1f, mouth = 0.0235f, smile = 0.1f, open = 1f, brow = 1f, chin = 1f, lashes = 0.3f };
        }

        const float EyeX = 0.0305f, EyeY = 0.003f, EyeZ = 0.0705f, EyeR = 0.0125f;

        /// A head to stand close to: the lids lie on the eyes, the lips have an edge, and nothing is pasted on. It looks along z,
        /// and its middle is `at`, as with Head. The eyes themselves come from Eye, and the lids that close from Shut.
        protected void Portrait(ArtMesh m, string skin, Vector3 at, Looks k)
        {
            var (face, tone, _) = Visage(at, k);
            var (across, up) = Fine_(k);
            m.Grid(skin, across, up, face, (u, v) => new Vector2(u * 0.5f, v * 0.3f), p => { var o = p - at; return o.z > 0.03f ? Vector3.forward + o * 4f : o; }, tone);
            for (var s = -1; s <= 1 && k.soft < 0.5f; s += 2)
            {
                var ear = at + new Vector3(s * (k.wide + 0.001f), -0.006f, -0.010f);
                m.Ball(skin, ear, V(0.008f, 0.029f, 0.017f), 0, 0f, false, 10, 16);
                m.Limb(skin, ear + V(s * 0.006f, -0.022f, 0.004f), ear + V(s * 0.008f, 0.022f, 0.004f), 0.004f, 0.005f, V(s * 0.003f, 0.004f, -0.018f), 8);
            }
        }

        static (int across, int up) Fine_(Looks k) => ArtLevel.Light ? (110, 90) : k.soft > 0.5f ? (300, 290) : (264, 210);

        /// What a face would have to change by to look like `to`, for each corner of a part of it that Portrait drew: how much
        /// deeper, lighter and redder it is there, and how its surface turns. Two such faces differ in nothing else.
        /// `uv` are the corners' places as Portrait gave them. It touches nothing of Unity's.
        protected static (Vector4[] deep, Vector3[] turn) Change(Vector3 at, Looks from, Looks to, Vector2[] uv)
        {
            var (a, ta, _) = Visage(at, from);
            var (b, tb, _) = Visage(at, to);
            var deep = new Vector4[uv.Length];
            var turn = new Vector3[uv.Length];
            Vector3 Out(System.Func<float, float, Vector3> f, float u, float v)
            {
                // One cell to each side, as Grid does it.
                float eu = 1f / Fine_(from).across, ev = 1f / Fine_(from).up;
                var n = Vector3.Cross(f(u, Mathf.Min(1f, v + ev)) - f(u, Mathf.Max(0f, v - ev)), f(Mathf.Min(1f, u + eu), v) - f(Mathf.Max(0f, u - eu), v));
                return n.sqrMagnitude > 1e-20f ? n / Mathf.Sqrt(n.sqrMagnitude) : Vector3.forward;
            }
            System.Threading.Tasks.Parallel.For(0, uv.Length, i =>
            {
                float u = uv[i].x / 0.5f, v = uv[i].y / 0.3f;
                var off = b(u, v) - a(u, v);
                if (off.sqrMagnitude < 1e-12f) return;
                var t = tb(u, v) - ta(u, v);
                deep[i] = new Vector4(off.z, t.x, t.w, 0f);
                var n = Out(a, u, v);
                turn[i] = (Out(b, u, v) - n) * (n.z < 0f ? -1f : 1f);
            });
            return (deep, turn);
        }

        /// How far the lids stand apart above and below the middle of the eye, `a` of the way (-1 to 1) from its inner to its outer corner.
        static (float over, float under) Slit(float a, Looks k)
        {
            var arch = Mathf.Sqrt(Mathf.Clamp01(1f - a * a));
            return (0.0056f * k.open * Mathf.Pow(arch, 1.15f), -0.0040f * Mathf.Lerp(0.8f, 1f, k.open) * Mathf.Pow(arch, 1.3f));
        }

        /// The surface of such a face, and its color: what Portrait draws. The last is the surface by its angles.
        static (System.Func<float, float, Vector3>, System.Func<float, float, Vector4>, System.Func<float, float, Vector3>) Visage(Vector3 at, Looks k)
        {
            // Most of the points go to the face, and of those most to the eyes; the rest to the skull under the hair.
            float Along_(float[] at_, float[] to_, float x) { var i = 1; while (i < at_.Length - 1 && x > at_[i]) i++; return Mathf.Lerp(to_[i - 1], to_[i], Mathf.InverseLerp(at_[i - 1], at_[i], x)); }
            float[] ua = { 0f, 0.13f, 0.53f, 0.83f, 1f }, ub = { 0f, 0.15f, 0.56f, 1.05f, 3.14159f }, va = { 0f, 0.05f, 0.47f, 0.80f, 0.92f, 1f }, vb = { -1.55f, -1.15f, -0.17f, 0.22f, 0.95f, 1.55f };
            float Az(float u) { var x = u * 2f - 1f; return Mathf.Sign(x) * Along_(ua, ub, Mathf.Abs(x)); }
            float El(float v) => Along_(va, vb, v);
            float Middle(float x) => -0.0655f + 0.0012f * Mathf.Exp(-Mathf.Pow(x / 0.004f, 2f)) * -1f + 0.0075f * k.smile * Mathf.Pow(Mathf.Min(Mathf.Abs(x) / k.mouth, 1.2f), 2.4f);
            float Lip(float x, float y, out bool upper)
            {
                float t = Mathf.Clamp01(1f - Mathf.Pow(Mathf.Abs(x) / k.mouth, 2f)), mid = Middle(x);
                upper = y > mid;
                // The upper lip dips in its middle, the lower is one full curve.
                var edge = upper ? 0.0072f * k.lips * Mathf.Pow(t, 0.75f) * (1f - 0.22f * Mathf.Exp(-Mathf.Pow(x / 0.0035f, 2f))) : 0.0092f * k.lips * Mathf.Pow(t, 0.62f);
                return edge < 0.0002f ? -1f : 1f - Mathf.Abs(y - mid) / edge;
            }
            float Lids(float x, float y, out float past)
            {
                // Above 0 between the lids; `past` is how far beyond the edge, in meters.
                float a = (Mathf.Abs(x) - EyeX) / 0.0148f, b = y - EyeY - 0.0010f * a;
                var (over, under) = Slit(a, k);
                past = Mathf.Max(b - over, under - b, (Mathf.Abs(a) - 1f) * 0.0148f);
                return -past;
            }
            Vector3 Face(float az, float el)
            {
                float ce = Mathf.Cos(el);
                var d = new Vector3(Mathf.Sin(az) * ce, Mathf.Sin(el), Mathf.Cos(az) * ce);
                var jaw = 1f - k.jaw * Smooth(-0.25f, -1.05f, el) * Smooth(0.1f, 1.1f, Mathf.Abs(az));
                // The face is flatter in front than an egg, and squarer at the temples.
                var p = new Vector3(d.x * k.wide * jaw * (1f + 0.035f * Mathf.Sin(2f * Mathf.Abs(az)) * ce), d.y * (el < 0f ? 0.116f : 0.114f), d.z * (d.z > 0f ? 0.092f : 0.100f));
                if (d.z <= 0f) return at + p;
                float x = p.x, y = p.y, side = Mathf.Abs(x), front = Smooth(0f, 0.45f, d.z), z = 0f;
                z += 0.0042f * k.brow * Bump(side, y, 0.028f, 0.0235f, 0.020f, 0.0075f) - 0.0065f * (1f - 0.20f * k.soft) * Bump(side, y, 0.0300f, 0.0050f, 0.0170f, 0.0120f) - 0.0040f * Bump(side, y, 0.0140f, 0.0060f, 0.0060f, 0.0100f);
                z += 0.0040f * Bump(side, y, 0.0430f, -0.0230f, 0.0190f, 0.0170f) + 0.0030f * k.smile * Bump(side, y, 0.0340f, -0.0360f, 0.0130f, 0.0110f);
                float down = Mathf.InverseLerp(0.0180f, -0.0360f, y), bridge = Mathf.Lerp(0.0050f, k.nose, Mathf.Pow(down, 1.15f)) * Smooth(0.0260f, 0.0120f, y) * Smooth(-0.0485f - 0.0025f * k.soft, -0.0405f + 0.0020f * k.soft, y);
                z += bridge * Mathf.Exp(-Mathf.Pow(x / Mathf.Lerp(0.0066f + 0.0022f * k.soft, k.noseWide + 0.0008f * k.soft, down), 2f));
                z += 0.0028f * Bump(x, y, 0f, -0.0365f, 0.0075f, 0.0065f) + 0.0078f * (1f - 0.35f * k.soft) * Bump(side, y, k.noseWide * 1.28f, -0.0395f, 0.0046f, 0.0058f) - 0.0030f * Bump(side, y, 0.0060f, -0.0465f, 0.0034f, 0.0022f);
                z -= 0.0016f * Bump(side, y, k.noseWide * 1.95f, -0.0430f, 0.0035f, 0.0080f) + 0.0010f * Bump(x, y, 0f, -0.0530f, 0.0028f, 0.0050f);
                // The mouth stands out on the curve of the teeth.
                z += 0.0060f * Bump(x, y, 0f, -0.0660f, 0.0240f, 0.0170f);
                var lip = Lip(x, y, out var upper);
                if (lip > 0f && k.soft > 0f) z += (upper ? 0.0019f : 0.0026f) * k.lips * Mathf.Sin(Mathf.Min(1f, lip) * 2.1f) * Smooth(1f, 0.45f, side / k.mouth);
                else if (lip > 0f) z += (upper ? 0.0030f : 0.0040f) * k.lips * Mathf.Sqrt(1f - Mathf.Pow(1f - Mathf.Min(1f, lip * (upper ? 1.25f : 1.1f)), 2f) * 0.999f) * Smooth(1f, 0.72f, side / k.mouth);
                if (side < k.mouth * 1.12f) z -= Mathf.Lerp(0.0034f, 0.0016f, k.soft) * Mathf.Exp(-Mathf.Pow((y - Middle(x)) / Mathf.Lerp(0.0011f, 0.0017f, k.soft), 2f)) * Smooth(1.12f, 0.90f - 0.35f * k.soft, side / k.mouth);
                z -= (0.0022f - 0.0006f * k.soft) * Bump(side, y, k.mouth * (1.10f + 0.06f * k.soft), -0.0650f + 0.0075f * k.smile, 0.0040f + 0.0025f * k.soft, 0.0050f + 0.0025f * k.soft);
                z -= 0.0032f * Bump(x, y, 0f, -0.0820f, 0.0170f, 0.0050f) - 0.0062f * k.chin * Bump(x, y, 0f, -0.1000f, 0.0170f, 0.0110f);
                p.z += z * front;
                // Around the eye the skin lies on the ball, a little thicker than nothing, and between the lids it goes in behind it.
                float ex = side - EyeX, ey = y - EyeY, off = ex * ex + ey * ey, R = EyeR + 0.0017f;
                if (k.soft > 0f && off < 0.0009f)
                {
                    // The lid and the hollow it lies in go over into each other as wet clay does.
                    float r = Mathf.Sqrt(off), ball = r < R * 0.97f ? EyeZ + Mathf.Sqrt(R * R - off) : EyeZ + 0.243f * R - (r - 0.97f * R) * 3f;
                    ball -= 0.0010f * Smooth(-0.002f, -0.010f, ey);
                    const float Soft_ = 0.0065f;
                    float h = Mathf.Clamp01(0.5f + 0.5f * (ball - p.z) / Soft_), lid = Mathf.Lerp(p.z, ball, h) + Soft_ * h * (1f - h);
                    Lids(x, y, out var past);
                    float corner = Mathf.Clamp01(1f - Mathf.Pow(Mathf.Abs(ex) / 0.0165f, 4f));
                    lid -= (ey > 0f ? 0.0012f : 0.0002f) * Mathf.Exp(-Mathf.Pow((past - 0.0046f) / 0.0017f, 2f)) * corner;
                    p.z = k.shut ? lid : Mathf.Lerp(lid, EyeZ + Mathf.Sqrt(Mathf.Max(0f, EyeR * EyeR - off)) - 0.0040f, Smooth(0.0002f, -0.0007f, past));
                }
                else if (off < 0.00055f)
                {
                    var ball = EyeZ + Mathf.Sqrt(Mathf.Max(0.0000012f, R * R - off));
                    float reach = Mathf.Sqrt(off) / R, on = Smooth(1.25f, 0.62f, reach);
                    var lid = Mathf.Lerp(p.z, ball, on);
                    Lids(x, y, out var past);
                    // The fold above the upper lid.
                    float corner = Mathf.Clamp01(1f - Mathf.Pow(Mathf.Abs(ex) / 0.0150f, 4f));
                    lid -= (ey > 0f ? 0.0015f : 0.0004f) * Mathf.Exp(-Mathf.Pow((past - 0.0048f) / 0.0014f, 2f)) * corner * on;
                    p.z = k.shut ? lid : Mathf.Lerp(lid, EyeZ + Mathf.Sqrt(Mathf.Max(0f, EyeR * EyeR - off)) - 0.0040f, Smooth(0.0002f, -0.0007f, past));
                }
                return at + p;
            }
            return ((u, v) => Face(Az(u), El(v)), (u, v) =>
            {
                var p = Face(Az(u), El(v)) - at;
                if (p.z < 0f) return Vector4.zero;
                float x = p.x, y = p.y, side = Mathf.Abs(x);
                var red = Smooth(-0.02f, 0.16f, Lip(x, y, out var upper)) * 0.80f;
                var dark = 0f;
                if (side < k.mouth * 1.1f) dark += 0.26f * Mathf.Exp(-Mathf.Pow((y - Middle(x)) / 0.0012f, 2f)) * Smooth(1.1f, 0.85f, side / k.mouth);
                dark += 0.26f * Bump(side, y, 0.0062f, -0.0462f, 0.0030f, 0.0016f) + 0.05f * Bump(x, y, 0f, -0.0820f, 0.0150f, 0.0040f);
                // A young face has its shadows beside the nose and above the lid, and no line there.
                dark += k.soft * (0.11f * Bump(side, y, 0.0150f, 0.0075f, 0.0065f, 0.0120f) + 0.07f * Bump(side, y, 0.0310f, 0.0125f, 0.0160f, 0.0050f) + 0.05f * Bump(side, y, 0.0310f, -0.0065f, 0.0130f, 0.0040f));
                Lids(x, y, out var past);
                // The edge of the lower lid faces up and would catch the light like a white thread.
                if (y < EyeY + 0.001f && side < 0.05f && side > 0.012f) dark += 0.34f * k.soft * Smooth(0.0007f, 0.0001f, past) * Smooth(-0.0030f, -0.0010f, past);
                if ((side - EyeX) * (side - EyeX) + (y - EyeY) * (y - EyeY) < 0.0005f)
                    dark += Mathf.Exp(-Mathf.Pow((past - 0.0002f) / 0.0008f, 2f)) * (y > EyeY ? k.lashes : k.lashes * 0.35f) + 0.08f * Mathf.Exp(-Mathf.Pow((past - 0.0048f) / 0.0014f, 2f)) * (y > EyeY ? 1f : 0.15f) * Mathf.Clamp01(1f - Mathf.Pow((side - EyeX) / 0.0150f, 4f));
                red = Mathf.Max(red, 0.20f * Bump(side, y, 0.0430f, -0.0300f, 0.0170f, 0.0150f), 0.16f * Bump(x, y, 0f, -0.0380f, 0.0120f, 0.0080f));
                return new Vector4(-dark - (upper ? 0.04f : 0f) * red, 0f, 0f, Mathf.Clamp01(red));
            }, Face);
        }

        /// One eye, on its own middle, so that it can turn: s is -1 for his right and 1 for his left.
        protected Transform Eye(Transform head, Vector3 at, float s, float iris = 0.0060f)
        {
            var eye = Pivot(head, "Eye", at + V(s * EyeX, EyeY, EyeZ));
            Made("Ball", Vector3.zero, m =>
            {
                Vector3 On(float a, float b, float r) => new Vector3(Mathf.Sin(b) * Mathf.Cos(a), Mathf.Sin(b) * Mathf.Sin(a), Mathf.Cos(b)) * r;
                // Under the upper lid the white lies in shadow.
                m.Grid(P("eyewhite"), 28, 14, (u, v) => On(u * 6.28318f, v * 1.75f, EyeR), (u, v) => new Vector2(u * 0.02f, v * 0.02f), p => p, (u, v) => { var p = On(u * 6.28318f, v * 1.75f, EyeR); return new Vector4(-0.12f - 0.30f * Smooth(0.0005f, 0.0055f, p.y) - 0.12f * Smooth(0.005f, 0.012f, Mathf.Abs(p.x)), 0f, 0f, 0f); });
                var edge = Mathf.Asin(iris / EyeR);
                m.Grid(P("iris"), 48, 8, (u, v) => On(u * 6.28318f, Mathf.Lerp(0f, edge, v), EyeR + 0.00025f), (u, v) => new Vector2(u * 0.01f, v * 0.01f), p => p, (u, v) => new Vector4(0.10f - 0.34f * Smooth(0.78f, 1f, v) + 0.12f * Mathf.Sin(u * 6.28318f * 17f) * Smooth(0.35f, 0.6f, v) - 0.22f * Smooth(0f, 1f, Mathf.Sin(u * 6.28318f)), 0f, 0f, 0f));
                m.Grid(P("ink"), 20, 3, (u, v) => On(u * 6.28318f, v * edge * 0.42f, EyeR + 0.00045f), (u, v) => new Vector2(u * 0.01f, v * 0.01f), p => p);
                m.Ball(P("eyewhite"), On(2.2f, edge * 0.50f, EyeR + 0.0003f), Vector3.one * 0.0008f, 0, 0f, false, 6, 8);
            }, eye);
            return eye;
        }

        /// One lock of hair, the thing a painter paints: rounded, bright along its crest, dark at its sides, its hairs drawn along it.
        /// `core` is the middle of the head it stands away from.
        static void Lock(ArtMesh m, string look, Vector3[] way, float wide, float shade, int seed, Vector3 core, float point = 0.10f)
        {
            int last = way.Length - 1, steps = Mathf.CeilToInt(last * (ArtLevel.Light ? 1f : 1.3f)), across = ArtLevel.Light ? 4 : 6;
            Vector3 On(float t)
            {
                var f = Mathf.Clamp(t, 0f, 0.9999f) * last;
                int i = (int)f;
                Vector3 a = way[Mathf.Max(i - 1, 0)], b = way[i], c = way[i + 1], d = way[Mathf.Min(i + 2, last)];
                float s = f - i;
                return 0.5f * (2f * b + (c - a) * s + (2f * a - 5f * b + 4f * c - d) * s * s + (3f * b - a - 3f * c + d) * s * s * s);
            }
            Vector3 Away(Vector3 q) => V(q.x - core.x, (q.y - core.y) * (q.y > core.y ? 1f : 0.10f), q.z - core.z).normalized;
            var middle = new Vector3[steps + 1];
            for (var j = 0; j <= steps; j++) middle[j] = On((float)j / steps);
            m.Grid(look, across, steps, (u, v) =>
            {
                var j = Mathf.RoundToInt(v * steps);
                var along = (middle[Mathf.Min(j + 1, steps)] - middle[Mathf.Max(j - 1, 0)]).normalized;
                var away = Vector3.ProjectOnPlane(Away(middle[j]), along).normalized;
                float x = 2f * u - 1f, w = wide * Mathf.Lerp(0.55f, 1f, Smooth(0f, 0.25f, v)) * Mathf.Lerp(1f, point, v * v * v);
                return middle[j] + Vector3.Cross(along, away) * (x * w) + away * ((0.75f - 0.95f * x * x) * w * 0.42f);
            }, (u, v) => new Vector2(v * 0.2f, u * 0.02f), Away, (u, v) =>
            {
                float x = 2f * u - 1f, hair = Hash(Mathf.RoundToInt(u * across), 1, seed) - 0.5f;
                var j = Mathf.RoundToInt(v * steps);
                // Where a lock turns toward the front of its wave it catches the light, and where it goes under it does not.
                float turn = Vector3.Dot((middle[j] - Vector3.Lerp(middle[0], middle[steps], v)).normalized, Away(middle[j]));
                return new Vector4(shade + 0.15f * (1f - x * x) - 0.24f * x * x * x * x + 0.17f * hair + 0.09f * turn - 0.10f * v * v, 0f, 0f, 0f);
            });
        }

        /// Hair parted in the middle and combed over the ears, then falling in locks: `coil` is how far they wind and `pitch` how
        /// long one turn is, so that a short one gives the Musician's curls and a long one the waves of an old man's hair.
        /// Behind the locks lies the dark there is inside hair, so that nothing of the neck shows between them.
        protected void Locks(ArtMesh m, string look, Vector3 at, float length, int many, float wide, float coil, float pitch, int seed, bool fringe = false)
        {
            var all = ArtLevel.Of(many);
            Vector3 shape = V(0.0845f, 0.121f, 0.102f), from = at + V(0f, 0f, -0.006f);
            m.Grid(look, 24, 8, (u, v) =>
            {
                float a = Mathf.Lerp(-1.40f, 1.40f, u) * Mathf.Lerp(1f, 0.62f, v), r = Mathf.Lerp(0.90f, 0.98f, v);
                return from + V(Mathf.Sin(a) * shape.x * r, Mathf.Lerp(0.035f, -0.045f - length * 0.50f, v), -Mathf.Cos(a) * shape.z * Mathf.Lerp(0.98f, 0.80f, v));
            }, (u, v) => new Vector2(v * 0.2f, u * 0.3f), p => V(p.x - at.x, 0f, p.z - at.z), (u, v) => new Vector4(-0.42f, 0f, 0f, 0f));
            // What hangs side by side winds the same way and nearly in step, or it would look woven; curls keep less to it.
            var loose = pitch < 0.05f ? 2.6f : 1.1f;
            void Fall(Vector3[] way, int i0, float long_, Vector3 out_, int k)
            {
                int n = way.Length - 1 - i0;
                var root_ = way[i0];
                float turns = long_ / pitch * 6.28318f, start = Mathf.Atan2(root_.x - at.x, root_.z - at.z) * 5f + (Hash(k, 21, seed) - 0.5f) * loose, hand = root_.x > at.x ? 1f : -1f;
                var side = Vector3.Cross(Vector3.up, out_);
                Vector3 Wound(float f) => (out_ * Mathf.Cos(start + turns * f) + side * hand * Mathf.Sin(start + turns * f)) * coil * Mathf.Lerp(0.15f, 1f, Smooth(0f, 0.35f, f)) * Mathf.Lerp(1f, 0.75f, f);
                for (var i = 1; i <= n; i++)
                {
                    float f = i / (float)n;
                    way[i0 + i] = root_ + out_ * (0.013f * Mathf.Sin(f * 2.4f)) + Vector3.down * (long_ * f) + Wound(f) - Wound(0f);
                }
            }
            int Turns(float long_) => Mathf.Clamp(Mathf.CeilToInt(long_ / pitch * 7f), 5, 40);
            const int Arc = 6;
            for (var k = 0; k < all; k++)
            {
                float s = k % 2 == 0 ? -1f : 1f, t = (k + 0.5f) / all, el = Mathf.Lerp(0.72f, 2.75f, t), deep = Hash(k, 1, seed), long_ = length * Mathf.Lerp(0.72f, 1.06f, Hash(k, 2, seed)), last = Mathf.Lerp(1.36f, 1.30f, t);
                Vector3 start = V(0f, Mathf.Sin(el), Mathf.Cos(el)), side = V(s, 0f, 0f);
                var way = new Vector3[Arc + 1 + Turns(long_)];
                for (var i = 0; i <= Arc; i++)
                {
                    var a = Mathf.Lerp(0.02f, last, (float)i / Arc);
                    way[i] = from + Vector3.Scale(start * Mathf.Cos(a) + side * Mathf.Sin(a), shape + Vector3.one * (0.011f * deep * Smooth(0.35f, 1.1f, a) - 0.004f * Smooth(0.7f, 0.2f, a)));
                }
                Fall(way, Arc, long_, V(way[Arc].x - at.x, 0f, (way[Arc].z - at.z) * 0.8f).normalized, k);
                Lock(m, look, way, wide * Mathf.Lerp(0.70f, 1.25f, Hash(k, 4, seed)), (Hash(k, 5, seed) - 0.5f) * 0.14f - 0.16f * (1f - deep), k + seed * 1000, at);
            }
            // Deeper in, against the neck, more of them in the dark of the others.
            for (int k = 0, inner = all / 4; k < inner; k++)
            {
                float s = k % 2 == 0 ? -1f : 1f, a = s * Mathf.Lerp(0.75f, 1.62f, (k + 0.5f) / inner), long_ = length * Mathf.Lerp(0.62f, 0.95f, Hash(k, 15, seed));
                var out_ = V(Mathf.Sin(a), 0f, -Mathf.Cos(a));
                var way = new Vector3[2 + Turns(long_)];
                way[0] = from + V(out_.x * shape.x * 0.90f, 0.020f, out_.z * shape.z * 0.90f);
                way[1] = from + V(out_.x * shape.x * 0.88f, -0.015f, out_.z * shape.z * 0.88f);
                Fall(way, 1, long_, out_, k + 9000);
                Lock(m, look, way, wide * 1.2f, -0.27f + 0.08f * Hash(k, 16, seed), k + seed * 1000 + 300, at);
            }
            // Behind, from the crown over the nape.
            for (int k = 0, nape = all * 2 / 3; k < nape; k++)
            {
                float around = Mathf.Lerp(-1.05f, 1.05f, (k + 0.5f) / nape), deep = Hash(k, 6, seed), long_ = length * Mathf.Lerp(0.72f, 1.02f, Hash(k, 7, seed));
                var way = new Vector3[Arc + 1 + Turns(long_)];
                for (var i = 0; i <= Arc; i++)
                {
                    float el = Mathf.Lerp(1.30f, -0.05f, i / (float)Arc), flat = Mathf.Cos(el);
                    way[i] = from + Vector3.Scale(V(Mathf.Sin(around) * flat, Mathf.Sin(el), -Mathf.Cos(around) * flat), shape + Vector3.one * (0.002f + 0.010f * deep));
                }
                Fall(way, Arc, long_, V(Mathf.Sin(around), 0f, -Mathf.Cos(around)), k + 5000);
                Lock(m, look, way, wide * Mathf.Lerp(0.70f, 1.25f, Hash(k, 9, seed)), (Hash(k, 10, seed) - 0.5f) * 0.14f - 0.16f * (1f - deep), k + seed * 1000 + 500, at);
            }
            // Curls that come out from under the cap over the forehead.
            for (int k = 0, few = fringe ? ArtLevel.Of(34) : 0; k < few; k++)
            {
                float a = Mathf.Lerp(-1.05f, 1.05f, (k + 0.5f) / few), lean = (Hash(k, 11, seed) - 0.5f) * 0.5f, long_ = Mathf.Lerp(0.22f, 0.36f, Hash(k, 12, seed)) * (1f + 0.5f * Mathf.Abs(a));
                var way = new Vector3[9];
                for (var i = 0; i < 9; i++)
                {
                    float f = i / 8f, el = Mathf.Lerp(0.98f, 0.98f - long_, f), b = a + lean * f * 0.4f + 0.050f * f * Mathf.Sin(f * 8f + k * 2.1f), flat = Mathf.Cos(el);
                    way[i] = from + Vector3.Scale(V(Mathf.Sin(b) * flat, Mathf.Sin(el), Mathf.Cos(b) * flat), shape + Vector3.one * (0.004f + 0.004f * Hash(k, 13, seed) + 0.005f * Mathf.Sin(f * 3.1f)));
                }
                Lock(m, look, way, wide * 0.8f, (Hash(k, 14, seed) - 0.5f) * 0.16f, k + seed * 1000 + 900, at, 0.25f);
            }
            m.Tone = Vector4.zero;
        }

        /// A long beard in locks that wave together, from ear to ear and under the lip. `eyes` is the middle of the head.
        protected void Beard(ArtMesh m, string look, Vector3 at, float length, int many, int seed)
        {
            m.Tone = new Vector4(-0.36f, 0f, 0f, 0f);
            m.Loft(look, new[] { at + V(0f, -0.090f, 0.052f), at + V(0f, -0.125f, 0.064f), at + V(0f, -0.105f - length * 0.45f, 0.094f), at + V(0f, -0.100f - length * 0.80f, 0.122f) }, new[] { W(0.044f, 0.030f), W(0.046f, 0.028f), W(0.036f, 0.018f), W(0.010f, 0.005f) }, Vector3.down, 18, 5);
            m.Tone = Vector4.zero;
            for (int k = 0, all = ArtLevel.Of(many); k < all; k++)
            {
                // Those that grow lowest lie underneath and come first.
                float low = 1f - (k + 0.5f) / all, a = Mathf.Lerp(-1.42f, 1.42f, Hash(k, 1, seed)), side = Mathf.Abs(a) / 1.42f, long_ = length * Mathf.Lerp(1f, 0.52f, side) * Mathf.Lerp(0.62f, 1.05f, Hash(k, 3, seed)) * Mathf.Lerp(0.85f, 1f, low);
                var p = at + V(Mathf.Sin(a) * (0.0675f - 0.012f * low), Mathf.Lerp(-0.082f, -0.122f, low) + (0.080f - 0.060f * low) * Mathf.Pow(side, 1.6f), 0.012f + 0.0865f * Mathf.Cos(a) - 0.012f * low);
                float turn = a * 5f + 1.3f * Hash(k, 4, seed);
                var way = new Vector3[12];
                for (var i = 0; i < 12; i++)
                {
                    float f = i / 11f, coil = 0.015f * Smooth(0f, 0.4f, f) * (1f - 0.35f * f), wind = turn + f * long_ / 0.075f * 6.28318f;
                    way[i] = p + V(-0.034f * Mathf.Sin(a) * f + coil * Mathf.Sin(wind), -long_ * f, (0.010f + 0.052f * Mathf.Cos(a)) * f + 0.012f * Mathf.Sin(f * 2.2f) * Mathf.Cos(a) + coil * 0.55f * Mathf.Cos(wind));
                }
                Lock(m, look, way, Mathf.Lerp(0.0036f, 0.0066f, Hash(k, 5, seed)), (Hash(k, 6, seed) - 0.5f) * 0.14f - 0.14f * low, k + seed * 1000, at + V(0f, 0f, -0.02f), 0.08f);
            }
            // The moustache: from under the nose, around the corners of the mouth, into the beard.
            for (int k = 0, all = ArtLevel.Of(many / 4); k < all; k++)
            {
                float s = k % 2 == 0 ? -1f : 1f, h = Hash(k, 7, seed), o = Hash(k, 8, seed) - 0.5f, w = 0.0030f * Hash(k, 9, seed);
                var way = new[]
                {
                    at + V(s * Mathf.Lerp(0.002f, 0.014f, h), -0.0515f - 0.0040f * Mathf.Abs(o), 0.0925f - 0.0050f * h),
                    at + V(s * Mathf.Lerp(0.014f, 0.022f, h), -0.0555f + 0.0045f * o, 0.0895f - 0.0050f * h + w),
                    at + V(s * (0.0290f + 0.0050f * o), -0.0670f, 0.0785f + w),
                    at + V(s * (0.0330f + 0.0080f * o), -0.0870f, 0.0790f + w),
                    at + V(s * (0.0300f + 0.0120f * o), -0.1150f - 0.02f * h, 0.0870f + w),
                };
                Lock(m, look, way, Mathf.Lerp(0.0013f, 0.0024f, Hash(k, 10, seed)), (Hash(k, 11, seed) - 0.5f) * 0.14f - 0.04f, k + seed * 1000 + 700, at, 0.2f);
            }
        }

        /// Cloth around a body: rings from the hem up, each a middle and a half width and depth, with folds that deepen toward
        /// the hem. `open` leaves a slit in front, as a cloak has, in parts of the way around.
        protected void Robe(ArtMesh m, string look, Vector3[] middles, Vector2[] radii, float fold, int folds, float seed, float open = 0f, float dark = 0f)
        {
            int last = middles.Length - 1, up = last * 5, across = Mathf.Max(24, folds * (ArtLevel.Light ? 4 : 7));
            Vector3 At(float u, float v)
            {
                var f = Mathf.Min(v * last, last - 0.0001f);
                int i = (int)f;
                float t = f - i, t2 = t * t * (3f - 2f * t);
                var c = Vector3.Lerp(middles[i], middles[i + 1], t);
                var r = Vector2.Lerp(radii[i], radii[i + 1], t2);
                var a = Mathf.Lerp(open * 3.1416f, 6.28318f - open * 3.1416f, u);
                var deep = fold * Mathf.Pow(1f - v, 0.7f);
                var w = 1f + deep * (Mathf.Sin(a * folds + seed + 0.8f * Mathf.Sin(v * 5f + a * 2f)) * 0.7f + 0.4f * Mathf.Sin(a * (folds * 0.53f) + seed * 2.3f + v * 2f));
                return c + new Vector3(Mathf.Sin(a) * r.x * w, 0f, Mathf.Cos(a) * r.y * w);
            }
            m.Grid(look, across, up, At, (u, v) => new Vector2(v * 1.4f, u * 1.6f), p =>
            {
                var near = middles[0];
                foreach (var c in middles) if (Mathf.Abs(c.y - p.y) < Mathf.Abs(near.y - p.y)) near = c;
                return p - near + Vector3.up * 0.0001f;
            }, (u, v) =>
            {
                var a = Mathf.Lerp(open * 3.1416f, 6.28318f - open * 3.1416f, u);
                return new Vector4(-dark + 0.10f * Mathf.Pow(1f - v, 0.7f) * Mathf.Sin(a * folds + seed + 0.8f * Mathf.Sin(v * 5f + a * 2f)), 0f, 0f, 0f);
            });
        }

        /// A hand at the end of an arm: `way` is where the fingers point and `back` the way its back faces. `curl` 0 is flat.
        protected void Hand(ArtMesh m, string skin, Vector3 wrist, Vector3 way, Vector3 back, float curl, int side)
        {
            way.Normalize();
            back = Vector3.ProjectOnPlane(back, way).normalized;
            var across = Vector3.Cross(back, way) * side;
            var turn = Quaternion.LookRotation(way, back);
            m.Loft(skin, new[] { wrist - way * 0.01f, wrist + way * 0.03f, wrist + way * 0.065f, wrist + way * 0.092f }, new[] { W(0.024f, 0.018f), W(0.034f, 0.016f), W(0.041f, 0.014f), W(0.038f, 0.010f) }, way, 12, 3);
            for (var f = 0; f < 4; f++)
            {
                var root_ = wrist + way * (0.088f - 0.006f * Mathf.Abs(f - 1.2f)) + across * ((f - 1.5f) * 0.0195f);
                float length = (f == 1 ? 0.082f : f == 3 ? 0.062f : 0.075f), bend = curl * (55f + 8f * f);
                Vector3 a = root_, d = way;
                for (var k = 0; k < 3; k++)
                {
                    d = Quaternion.AngleAxis(bend * (k == 0 ? 0.6f : 1f), Vector3.Cross(back, way)) * d;
                    var b = a + d * length * (k == 0 ? 0.46f : 0.29f);
                    m.Limb(skin, a, b, 0.0095f - 0.0012f * k, 0.0085f - 0.0012f * k, Vector3.zero, 7);
                    m.Ball(skin, b, Vector3.one * (0.0086f - 0.0012f * k), 0, 0f, false, 5, 7);
                    a = b;
                }
            }
            var thumb = wrist + way * 0.03f - across * 0.030f;
            var out_ = (way * 0.8f - across * 0.75f - back * 0.25f * (1f + curl)).normalized;
            m.Limb(skin, thumb, thumb + out_ * 0.040f, 0.013f, 0.010f, Vector3.zero, 7);
            m.Ball(skin, thumb + out_ * 0.040f, Vector3.one * 0.0100f, 0, 0f, false, 5, 7);
            m.Limb(skin, thumb + out_ * 0.040f, thumb + out_ * 0.040f + (out_ + way * 0.5f).normalized * 0.030f, 0.0098f, 0.0075f, Vector3.zero, 7);
            m.Ball(skin, thumb + out_ * 0.040f + (out_ + way * 0.5f).normalized * 0.030f, Vector3.one * 0.0076f, 0, 0f, false, 5, 7);
        }

        /// A sleeve from the shoulder over the elbow to the wrist, wider at its mouth, and the hand that comes out of it.
        protected void Arm(ArtMesh m, string cloth, string skin, Vector3 shoulder, Vector3 elbow, Vector3 wrist, Vector3 back, float curl, int side, float loose_ = 1f)
        {
            m.Ball(cloth, shoulder, Vector3.one * 0.068f, 0, 0f, false, 8, 12);
            m.Limb(cloth, shoulder, elbow, 0.064f, 0.056f * loose_, Vector3.zero, 14);
            m.Ball(cloth, elbow, Vector3.one * 0.056f * loose_, 0, 0f, false, 8, 12);
            m.Limb(cloth, elbow, Vector3.Lerp(elbow, wrist, 0.93f), 0.055f * loose_, 0.046f * loose_, Vector3.down * 0.012f * loose_, 14);
            m.Limb(skin, Vector3.Lerp(elbow, wrist, 0.80f), wrist, 0.027f, 0.023f, Vector3.zero, 9);
            Hand(m, skin, wrist, wrist - elbow, back, curl, side);
        }

        /// One leaf, a little folded along its middle.
        protected static void Leaf(ArtMesh m, string look, Vector3 foot, Vector3 way, Vector3 face, float length, float wide, float sway = 0f)
        {
            var side = Vector3.Cross(way, face).normalized;
            m.Grid(look, 2, 4, (u, v) => foot + way * (v * length) + side * ((u - 0.5f) * wide * Mathf.Sin(Mathf.Lerp(0.25f, 3.0f, v))) + face * (0.012f * Mathf.Sin(v * 3.1f) - 0.012f * Mathf.Abs(u - 0.5f)), (u, v) => new Vector2(v * length, u * wide), p => face, (u, v) => new Vector4(0f, sway, 0f, 0f));
        }
    }
}
