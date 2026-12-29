using System;
using System.IO;
using System.Threading.Tasks;

namespace Lucid.Art
{
    /// Writes each made sound to its own file, and says what can be told of it without hearing it. Run by ship.py with
    /// the C# that comes with Unity: csc Render.cs ArtTones.cs, then mono Render.exe <folder>.
    static class Render
    {
        const int Rate = ArtTones.Rate;
        static string folder;

        static void Write(string name, float[] d, int channels, int rate)
        {
            using (var w = new BinaryWriter(File.Create(Path.Combine(folder, name + ".wav"))))
            {
                w.Write(new[] { 'R', 'I', 'F', 'F' }); w.Write(36 + d.Length * 2); w.Write("WAVEfmt ".ToCharArray()); w.Write(16);
                w.Write((short)1); w.Write((short)channels); w.Write(rate); w.Write(rate * channels * 2); w.Write((short)(channels * 2)); w.Write((short)16);
                w.Write("data".ToCharArray()); w.Write(d.Length * 2);
                foreach (var f in d) w.Write((short)Math.Round(Math.Max(-1, Math.Min(1, f)) * 32767));
            }
            // What can be told without hearing it: level, steadiness, how the end meets the start.
            double sum = 0, peak = 0, dc = 0;
            foreach (var f in d) { sum += f * f; dc += f; peak = Math.Max(peak, Math.Abs(f)); }
            var step = 0.0; for (var i = channels; i < d.Length; i++) step = Math.Max(step, Math.Abs(d[i] - d[i - channels]));
            var seam = Math.Abs(d[0] - d[d.Length - channels]);
            Console.WriteLine("{0,-14} {1,6:0.00} s  peak {2:0.00}  rms {3:0.000}  dc {4:0.0000}  largest step {5:0.000}  seam {6:0.000}  bad {7}", name, d.Length / (double)channels / rate, peak, Math.Sqrt(sum / d.Length), dc / d.Length, step, seam, Array.Exists(d, x => float.IsNaN(x) || float.IsInfinity(x)));
        }

        static void Main(string[] args)
        {
            folder = args[0];
            Directory.CreateDirectory(folder);
            float[] wheat = null, crickets = null;
            var owls = new float[4][];
            Parallel.Invoke(
                () => wheat = ArtTones.Wheat(31, 5), () => crickets = ArtTones.Crickets(37, 22, 3),
                () => { for (var i = 0; i < 4; i++) owls[i] = ArtTones.Owl(10 + i); });
            Write("wheat", wheat, 2, Rate);
            Write("crickets", crickets, 2, Rate);
            for (var i = 0; i < 4; i++) Write("owl-" + i, owls[i], 1, Rate);
        }
    }
}
