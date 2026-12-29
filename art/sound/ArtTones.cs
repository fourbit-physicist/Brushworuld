using System;
using System.Collections.Generic;

namespace Lucid.Art
{
    /// The creatures of the painted night, and the dry hiss of its wheat, worked out from how each one is really made.
    /// Run on a computer by ship.py, never in the app: Render.cs writes them out and ship.py packs them with the wind,
    /// the strings and the piano, which are recordings.
    ///
    /// What keeps a made sound from sounding like a machine is that nothing in it is exact. Every singer has a pitch
    /// and a pace of its own, and nothing sounds twice the same way.
    public static class ArtTones
    {
        public const int Rate = 48000;
        const double Turn = Math.PI * 2;

        // ---- small tools ----

        /// A two-pole filter.
        struct Pass
        {
            double b0, b1, b2, a1, a2, z1, z2;

            public static Pass Low(double hz, double q, int rate)
            {
                var w = Turn * Math.Min(hz, rate * 0.45) / rate;
                double c = Math.Cos(w), al = Math.Sin(w) / (2 * q), a0 = 1 + al;
                return new Pass { b0 = (1 - c) / 2 / a0, b1 = (1 - c) / a0, b2 = (1 - c) / 2 / a0, a1 = -2 * c / a0, a2 = (1 - al) / a0 };
            }

            public static Pass High(double hz, double q, int rate)
            {
                var w = Turn * Math.Min(hz, rate * 0.45) / rate;
                double c = Math.Cos(w), al = Math.Sin(w) / (2 * q), a0 = 1 + al;
                return new Pass { b0 = (1 + c) / 2 / a0, b1 = -(1 + c) / a0, b2 = (1 + c) / 2 / a0, a1 = -2 * c / a0, a2 = (1 - al) / a0 };
            }

            public static Pass Band(double hz, double q, int rate)
            {
                var w = Turn * Math.Min(hz, rate * 0.45) / rate;
                double c = Math.Cos(w), al = Math.Sin(w) / (2 * q), a0 = 1 + al;
                return new Pass { b0 = al / a0, b1 = 0, b2 = -al / a0, a1 = -2 * c / a0, a2 = (1 - al) / a0 };
            }

            public double Go(double x)
            {
                var y = b0 * x + z1;
                z1 = b1 * x - a1 * y + z2;
                z2 = b2 * x - a2 * y;
                return y;
            }
        }

        static double R(Random r, double a, double b) => a + (b - a) * r.NextDouble();
        static double White(Random r) => r.NextDouble() * 2 - 1;
        static double Bell01(Random r) => (r.NextDouble() + r.NextDouble() + r.NextDouble()) / 1.5 - 1;   // mostly near 0, within -1..1
        static double Ease(double t) { t = t < 0 ? 0 : t > 1 ? 1 : t; return t * t * (3 - 2 * t); }

        public static float[] Level(float[] a, float peak)
        {
            var m = 1e-6f;
            foreach (var f in a) m = Math.Max(m, Math.Abs(f));
            for (var i = 0; i < a.Length; i++) a[i] *= peak / m;
            return a;
        }

        /// A slow rise and fall that never sits still and meets its own start: 0 to 1, one value for each 64 samples.
        static float[] Gusts(int n, int rate, int seed, double slowest, double calm)
        {
            var r = new Random(seed);
            var o = new float[n / 64 + 2];
            var seconds = (double)n / rate;
            for (var k = 1; k < 40; k++)
            {
                var hz = k / seconds;
                if (hz < slowest) continue;
                if (hz > 1.4) break;
                var amp = Math.Pow(hz / slowest, -0.85) * R(r, 0.5, 1);
                var ph = R(r, 0, Turn);
                for (var i = 0; i < o.Length; i++) o[i] += (float)(amp * Math.Sin(Turn * k * ((double)(i * 64 % n) / n) + ph));
            }
            float lo = float.MaxValue, hi = float.MinValue;
            foreach (var f in o) { lo = Math.Min(lo, f); hi = Math.Max(hi, f); }
            for (var i = 0; i < o.Length; i++) o[i] = (float)(calm + (1 - calm) * Math.Pow((o[i] - lo) / (hi - lo), 1.5));
            return o;
        }

        static double At(float[] slow, int i) { var k = i / 64; var f = (i % 64) / 64.0; return slow[k] * (1 - f) + slow[k + 1] * f; }

        /// Joins the last stretch of a sound to its beginning.
        static float[] Joined(float[] raw, int n)
        {
            var lap = raw.Length - n;
            var o = new float[n];
            for (var i = 0; i < n; i++)
            {
                o[i] = raw[i];
                if (i >= lap) continue;
                var k = (double)i / lap;
                o[i] = (float)(raw[i] * Math.Sqrt(k) + raw[n + i] * Math.Sqrt(1 - k));
            }
            return o;
        }

        static float[] Two(float[] left, float[] right)
        {
            var o = new float[left.Length * 2];
            for (var i = 0; i < left.Length; i++) { o[i * 2] = left[i]; o[i * 2 + 1] = right[i]; }
            return o;
        }

        // ---- the spaces sound is heard in ----

        /// A room: eight paths that feed one another, so the tail is smooth. Gives two ears.
        public static float[] Room(float[] dry, int rate, double last, double wet, double dull, double tail, double size = 1)
        {
            int[] paths = { 1031, 1327, 1523, 1871, 2053, 2311, 2539, 2803 };
            var n = dry.Length + (int)(tail * rate);
            var lines = new double[8][];
            var gain = new double[8];
            var low = new double[8];
            var at = new int[8];
            for (var k = 0; k < 8; k++)
            {
                lines[k] = new double[Math.Max(8, (int)(paths[k] * size * rate / 48000.0))];
                gain[k] = Math.Pow(10, -3.0 * lines[k].Length / rate / last);
            }
            var o = new float[n * 2];
            var y = new double[8];
            for (var i = 0; i < n; i++)
            {
                var x = i < dry.Length ? dry[i] : 0;
                double sum = 0;
                for (var k = 0; k < 8; k++)
                {
                    low[k] += (lines[k][at[k]] - low[k]) * dull;
                    y[k] = low[k] * gain[k];
                    sum += y[k];
                }
                sum *= 0.25;
                for (var k = 0; k < 8; k++)
                {
                    lines[k][at[k]] = x + y[k] - sum;
                    if (++at[k] == lines[k].Length) at[k] = 0;
                }
                o[i * 2] = (float)(x * (1 - wet) + wet * 0.5 * (y[0] - y[2] + y[4] - y[6]));
                o[i * 2 + 1] = (float)(x * (1 - wet) + wet * 0.5 * (y[1] - y[3] + y[5] - y[7]));
            }
            return o;
        }

        /// Open country with hills around it: a few late, dull answers and no room.
        static float[] Valley(float[] dry, int rate, double wet, int seed, double tail)
        {
            var r = new Random(seed);
            var o = new float[dry.Length + (int)(tail * rate)];
            for (var i = 0; i < dry.Length; i++) o[i] = dry[i];
            for (var k = 0; k < 26; k++)
            {
                var late = 0.09 + Math.Pow(r.NextDouble(), 1.4) * (tail - 0.15);
                var amp = wet * Math.Exp(-late * 2.4) * R(r, 0.35, 1) * (r.Next(2) == 0 ? -1 : 1);
                var dull = 1 - Math.Exp(-Turn * (2600 * Math.Exp(-late * 1.3) + 250) / rate);
                double a = 0, b = 0;
                var from = (int)(late * rate);
                for (var i = 0; i < dry.Length && i + from < o.Length; i++)
                {
                    a += (dry[i] - a) * dull;
                    b += (a - b) * dull;
                    o[i + from] += (float)(b * amp);
                }
            }
            // The very end is let down gently.
            var end = Math.Min(o.Length, rate / 3);
            for (var i = 0; i < end; i++) o[o.Length - 1 - i] *= (float)i / end;
            return o;
        }

        // ---- wind in things ----

        /// Ripe wheat in a night wind: a dry hiss that comes and goes, and thousands of ears ticking on one another.
        public static float[] Wheat(float seconds, int seed)
        {
            var n = (int)(seconds * Rate);
            var lap = Rate * 2;
            var gust = Gusts(n, Rate, seed, 0.04, 0.10);
            var ears = new float[2][];
            for (var ch = 0; ch < 2; ch++)
            {
                var r = new Random(seed * 31 + ch);
                Pass one = Pass.Band(1900, 0.5, Rate), two = Pass.Band(4600, 0.6, Rate), three = Pass.Low(7800, 0.6, Rate);
                var raw = new float[n + lap];
                double drift = 0;
                for (var i = 0; i < raw.Length; i++)
                {
                    var g = At(gust, (i + ch * 5000) % n);
                    drift += (White(r) - drift) * 0.0008;
                    var x = White(r);
                    raw[i] = (float)(three.Go(one.Go(x) * 0.55 + two.Go(x) * (0.35 + 0.65 * g)) * Math.Pow(g, 1.5) * (0.8 + drift * 6));
                }
                var o = Joined(raw, n);
                // The ticking. More of it, and closer together, when the wind leans on the field.
                double t = 0;
                while (t < seconds)
                {
                    var g = At(gust, ((int)(t * Rate) + ch * 5000) % n);
                    t += -Math.Log(1 - r.NextDouble()) / (25 + 620 * g * g);
                    var hz = R(r, 2100, 7600);
                    var die = R(r, 0.0006, 0.0032);
                    var amp = 0.22 * Math.Pow(r.NextDouble(), 3) * (0.3 + g);
                    var from = (int)(t * Rate);
                    var len = (int)(die * 6 * Rate);
                    var ph = R(r, 0, Turn);
                    for (var i = 0; i < len; i++) o[(from + i) % n] += (float)(amp * Math.Exp(-i / (die * Rate)) * Math.Sin(Turn * hz * i / Rate + ph));
                }
                ears[ch] = o;
            }
            return Level(Two(ears[0], ears[1]), 0.6f);
        }

        // ---- who is awake ----

        /// Field crickets: each a small scraper with a pitch, a pace and a mood of its own, some near and most far.
        public static float[] Crickets(float seconds, int singers, int seed)
        {
            var n = (int)(seconds * Rate);
            float[] left = new float[n], right = new float[n];
            var r = new Random(seed);
            for (var s = 0; s < singers; s++)
            {
                var far = Math.Pow((s + 0.6) / singers, 0.6);                // 0 near, 1 far
                double hz = R(r, 4150, 4950), pace = R(r, 0.27, 0.42), loud = 0.5 * Math.Pow(1 - far * 0.93, 1.7) + 0.012, side = R(r, -1, 1);
                double gl = Math.Sqrt(0.5 - 0.42 * side), gr = Math.Sqrt(0.5 + 0.42 * side);
                var late = (int)(side * 0.0005 * Rate);
                double first = R(r, 0, 3), t = first, mood = 1;
                var pulses = r.Next(3, 5);
                while (t < first + seconds - 0.25)
                {
                    // It sings for a while, then listens.
                    if (r.NextDouble() < 0.035) { t += R(r, 1.2, 6); mood = R(r, 0.7, 1); continue; }
                    var count = pulses + (r.NextDouble() < 0.12 ? (r.Next(2) == 0 ? -1 : 1) : 0);
                    var at = t;
                    for (var p = 0; p < count; p++)
                    {
                        // One closing of the wings: the pitch sags as they slow, and the start is softer than the middle.
                        var len = R(r, 0.0155, 0.0200);
                        var amp = loud * mood * (0.45 + 0.55 * Math.Min(1, (p + 1.0) / (count - 0.5))) * R(r, 0.88, 1.06);
                        var note = hz * R(r, 0.996, 1.004);
                        double ph = R(r, 0, Turn), wob = R(r, 0.10, 0.22);
                        int from = (int)(at * Rate), m = (int)(len * Rate);
                        for (var i = 0; i < m; i++)
                        {
                            var u = (double)i / m;
                            ph += Turn * note * (1.012 - 0.030 * u) / Rate;
                            var e = Math.Pow(Math.Sin(Math.PI * Math.Pow(u, 0.72)), 1.3) * (1 - wob * Math.Sin(Turn * u * 3.5));
                            var v = amp * e * (Math.Sin(ph) + 0.05 * (1 - far) * Math.Sin(ph * 2 + 0.6));
                            left[(from + i + n) % n] += (float)(v * gl);
                            right[(from + i + late + n) % n] += (float)(v * gr);
                        }
                        at += len + R(r, 0.0165, 0.0205);
                    }
                    t += pace * (1 + 0.11 * Bell01(r));
                }
            }
            return Level(Two(left, right), 0.6f);
        }

        /// A scops owl: one soft round whistle that leans down at the end. It is close to a pure tone in life too.
        public static float[] Owl(int seed)
        {
            var r = new Random(seed);
            var n = (int)(0.30 * Rate);
            var a = new float[n + 200];
            double ph = 0, hz = 1235 * R(r, 0.993, 1.007), wander = 0;
            var breath = Pass.Band(hz * 1.05, 2.2, Rate);
            for (var i = 0; i < n; i++)
            {
                var u = (double)i / n;
                wander += (White(r) - wander) * 0.002;
                var f = hz * (0.955 + 0.050 * Ease(u / 0.16) - 0.042 * Ease((u - 0.45) / 0.55)) * (1 + wander * 0.05);
                ph += Turn * f / Rate;
                var e = Ease(u / 0.17) * Ease((1 - u) / 0.42);
                a[i] = (float)(e * (Math.Sin(ph) + 0.035 * Math.Sin(ph * 2 + 1) + 0.012 * Math.Sin(ph * 3) + breath.Go(White(r)) * 0.10));
            }
            return Level(Valley(a, Rate, 0.30, seed + 5, 1.6), 0.6f);
        }
    }
}
