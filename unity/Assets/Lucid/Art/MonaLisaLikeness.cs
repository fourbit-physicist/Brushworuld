using System.Collections.Generic;
using Tasks = System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lucid.Art
{
    /// Lisa's shape: a seated woman of true proportions, dressed, with her hair and veil, in one closed skin. She was brought
    /// inside the outline he painted and given the face his light and shadow say, so from the easel she is the painting and from
    /// anywhere else she is a person. Her hands and forearms lie before her as two skins of their own (art/likeness/lisa).
    public sealed partial class MonaLisa
    {
        const string LisaShape = "LucidArtShapes/lisa", LisaLook_ = "ml-lisa";
        /// Where her head turns: in the neck, under the ears.
        static readonly Vector3 LisaNeck = new Vector3(0.012f, 1.530f, 1.985f), LisaSpine = new Vector3(0.020f, 1.0f, 1.975f);
        static readonly int NeckId = Shader.PropertyToID("_LisaNeck"), TurnId = Shader.PropertyToID("_LisaTurn"), LookId = Shader.PropertyToID("_LisaLook"), SpineId = Shader.PropertyToID("_LisaSpine");

        /// The outer edge of her veil on the panel, from her brow down to the shoulder.
        static readonly Vector2[] Veil_ = { new Vector2(362f, 236f), new Vector2(345f, 250f), new Vector2(330f, 263f), new Vector2(318f, 285f), new Vector2(313f, 310f), new Vector2(312f, 335f), new Vector2(317f, 352f), new Vector2(308f, 369f), new Vector2(301f, 392f), new Vector2(300f, 420f), new Vector2(303f, 450f), new Vector2(304f, 480f), new Vector2(308f, 510f), new Vector2(316f, 540f), new Vector2(326f, 566f) };

        /// Her head, body and two arms, each a closed skin.
        IEnumerable<string> Likeness(Transform under)
        {
            var file = Resources.Load<TextAsset>(LisaShape);
            var bytes = file.bytes;
            Resources.UnloadAsset(file);
            // Reading them takes a moment, so that is done beside the picture.
            var read = Tasks.Task.Run(() => Forms(bytes));
            while (!read.IsCompleted) yield return "";
            if (Behind) foreach (var one in ArtMaterials.Come(new[] { LisaLook_, LisaLook_ + "-edge" })) yield return one;
            foreach (var form in read.GetAwaiter().GetResult())
            {
                var mesh = new Mesh { name = "likeness", indexFormat = IndexFormat.UInt32 };
                mesh.vertices = form.points;
                mesh.uv = form.uv;
                mesh.uv2 = form.panel;
                mesh.SetUVs(2, form.kind);
                if (form.normals != null)
                {
                    mesh.normals = form.normals;
                    mesh.SetUVs(3, form.made);
                }
                mesh.triangles = form.faces;
                // Her head turns in the shader, a little past where it is drawn here, so every piece has the bounds of the whole.
                mesh.bounds = form.within;
                var go = new GameObject(form.name);
                go.transform.SetParent(under, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var draw = go.AddComponent<MeshRenderer>();
                draw.sharedMaterial = ArtMaterials.Get(form.soft ? LisaLook_ + "-edge" : LisaLook_);
                draw.shadowCastingMode = ShadowCastingMode.Off;
                yield return form.name;
            }
        }

        struct Form
        {
            public string name;
            public bool soft;
            public Vector3[] points;
            public Vector2[] uv, panel;
            public Vector4[] kind, made;
            public Vector3[] normals;
            public int[] faces;
            public Bounds within;
        }

        /// So many triangles go to the graphics card at once: all of her together held the view still.
        const int Piece = 30000;

        /// A shape in pieces that lie edge to edge. The points along a cut are in both, with the same normals, so it does not show.
        static IEnumerable<Form> Pieces(Form f)
        {
            Vector3 low = f.points[0], high = low;
            foreach (var p in f.points) { low = Vector3.Min(low, p); high = Vector3.Max(high, p); }
            f.within = new Bounds((low + high) * 0.5f, high - low + Vector3.one * 0.1f);
            if (f.faces.Length <= Piece * 3) { yield return f; yield break; }
            var place = new int[f.points.Length];
            for (var from = 0; from < f.faces.Length; from += Piece * 3)
            {
                System.Array.Fill(place, -1);
                var kept = new List<int>();
                var faces = new int[Mathf.Min(Piece * 3, f.faces.Length - from)];
                for (var i = 0; i < faces.Length; i++)
                {
                    var p = f.faces[from + i];
                    if (place[p] < 0) { place[p] = kept.Count; kept.Add(p); }
                    faces[i] = place[p];
                }
                T[] Of<T>(T[] all) => all == null ? null : kept.ConvertAll(p => all[p]).ToArray();
                yield return new Form { name = f.name, soft = f.soft, within = f.within, faces = faces, points = Of(f.points), uv = Of(f.uv), panel = Of(f.panel), kind = Of(f.kind), made = Of(f.made), normals = Of(f.normals) };
            }
        }

        static List<Form> Forms(byte[] bytes)
        {
            var all = new List<Form>();
            var at = 0;
            int Whole() { var v = System.BitConverter.ToInt32(bytes, at); at += 4; return v; }
            float Part() { var v = System.BitConverter.ToSingle(bytes, at); at += 4; return v; }
            for (int left = Whole(), form = 0; form < left; form++)
            {
                int wide = Whole(), high = Whole();
                var box = new Vector4(Part(), Part(), Part(), Part());
                var on = new Vector4(Part(), Part(), Part(), Part());
                foreach (var whole in Skin(bytes, ref at, wide, -high, box, on, form)) all.AddRange(Pieces(whole));
            }
            return all;
        }

        /// One part of her closed skin, with the soft edge beside its outline. Each point: where it is on the panel and how far
        /// away, which way it faces, how little of his paint is on it, and whether it is hair or skin there and not cloth.
        static List<Form> Skin(byte[] bytes, ref int at, int count, int faces, Vector4 box, Vector4 on, int part)
        {
            var all = new List<Form>();
            var head = part == 0;
            var from = at;
            Vector2 scale = new Vector2(on.z / (box.z - box.x), -on.w / (box.w - box.y));
            Vector2 Drawn(float px, float py) => new Vector2(on.x + (Mathf.Clamp(px, box.x + 1f, box.z - 1f) - box.x) * scale.x, 1f - on.y + (Mathf.Clamp(py, box.y + 1f, box.w - 5f) - box.y) * scale.y);
            Vector3 Read(int i)
            {
                float Part(int k) => System.BitConverter.ToUInt16(bytes, from + i * 6 + k * 2);
                return new Vector3(Part(0) / 16f - 1024f, Part(1) / 16f, 1f + Part(2) / 40000f);
            }
            var rows = System.BitConverter.ToInt32(bytes, from);
            from += 4;
            Vector3[] line = new Vector3[rows * 2];
            Vector2[] beside = new Vector2[rows * 2], drawn = new Vector2[rows * 2];
            var goes = new Vector4[rows * 2];
            for (var i = 0; i < rows * 2; i++)
            {
                var p = Read(i);
                line[i] = Seen(p.x, p.y, p.z);
                beside[i] = p;
                drawn[i] = Drawn(p.x, p.y);
                goes[i] = new Vector4(Goes(p.x, p.y), 0f, 0f, 0f);
            }
            if (rows > 0) all.Add(Edge(line, beside, drawn, goes, 2, rows, head ? 5.5f : 4f));
            if (head) all.Add(Gauze(Drawn(650f, 300f)));
            from += rows * 12;
            var f = new Form { name = head ? "head" : part == 1 ? "body" : "arm", points = new Vector3[count], uv = new Vector2[count], panel = new Vector2[count], kind = new Vector4[count], made = new Vector4[count], normals = new Vector3[count], faces = new int[faces * 3] };
            for (var i = 0; i < count; i++)
            {
                var p = Read(i);
                f.points[i] = Seen(p.x, p.y, p.z);
                f.panel[i] = p;
                f.uv[i] = Drawn(p.x, p.y);
                f.kind[i] = new Vector4(Goes(p.x, p.y), 0f, scale.x, scale.y);
                var k = from + count * 6 + i * 6;
                f.normals[i] = new Vector3(bytes[k] - 128f, bytes[k + 1] - 128f, bytes[k + 2] - 128f).normalized;
                f.made[i] = new Vector4(bytes[k + 3] / 255f, bytes[k + 4] / 255f, bytes[k + 5] / 255f, 1f);
            }
            from += count * 12;
            System.Buffer.BlockCopy(bytes, from, f.faces, 0, faces * 12);
            at = from + faces * 12;
            all.Add(f);
            return all;
        }

        /// How much of her head's turn a place takes: all of it down to the chin, then less and less along her neck and the
        /// hair that hangs beside it, and none at the shoulders. Head and body ask the same, so nothing tears between them.
        static float Goes(float px, float py) => (1f - Smooth(540f, 790f, py)) * Mathf.Lerp(1f, 1f - Smooth(120f, 235f, Mathf.Abs(px - 480f)), Smooth(560f, 660f, py));

        /// A strip along her outline, solid where it meets her and gone at its outer side.
        static Form Edge(Vector3[] points, Vector2[] panel, Vector2[] uv, Vector4[] kind, int w, int h, float wide)
        {
            // Down one side, over the top and down the other is one line: up the left column, along the first row, down the right.
            var line = new List<int>();
            for (var r = h - 1; r > 0; r--) line.Add(r * w);
            for (var c = 0; c < w; c++) line.Add(c);
            for (var r = 1; r < h; r++) line.Add(r * w + w - 1);
            const int Out = 4;
            int n = line.Count;
            var f = Sheet(n, Out);
            for (var i = 0; i < n; i++)
            {
                Vector2 a = panel[line[Mathf.Max(i - 3, 0)]], b = panel[line[Mathf.Min(i + 3, n - 1)]], along = (b - a).normalized, out_ = new Vector2(along.y, -along.x), at = panel[line[i]];
                var z = points[line[i]].z;
                for (var k = 0; k < Out; k++)
                {
                    float t = k / (Out - 1f);
                    var p = at + out_ * (wide * t - 0.6f);
                    f.points[i * Out + k] = Seen(p.x, p.y, z + 0.0004f);
                    f.panel[i * Out + k] = p;
                    f.uv[i * Out + k] = uv[line[i]];
                    f.kind[i * Out + k] = new Vector4(kind[line[i]].x, 0.92f * (1f - Smooth(0f, 1f, t)), 0f, 0f);
                }
            }
            f.name = "edge";
            return f;
        }

        /// The veil beside her cheek, so thin that the land shows through it: a little darker along its hem, which goes soft too.
        static Form Gauze(Vector2 dark)
        {
            const int Down = 90, Over = 9;
            var f = Sheet(Down, Over);
            for (var i = 0; i < Down; i++)
            for (var k = 0; k < Over; k++)
            {
                float t = i / (Down - 1f) * (Veil_.Length - 1), v = k / (Over - 1f), ends = Smooth(0f, 0.08f, i / (Down - 1f)) * (1f - Smooth(0.86f, 1f, i / (Down - 1f)));
                var j = Mathf.Min((int)t, Veil_.Length - 2);
                var s = t - j;
                Vector2 a = Veil_[Mathf.Max(j - 1, 0)], b = Veil_[j], c = Veil_[j + 1], d = Veil_[Mathf.Min(j + 2, Veil_.Length - 1)];
                var p = 0.5f * (2f * b + (c - a) * s + (2f * a - 5f * b + 4f * c - d) * s * s + (3f * b - a - 3f * c + d) * s * s * s);
                var over = v < 0.375f ? v / 0.375f * 4.5f - 1.5f : Mathf.Lerp(3f, 34f, (v - 0.375f) / 0.625f);
                f.points[i * Over + k] = Seen(p.x + over, p.y, 1.985f + 0.0004f * over);
                f.panel[i * Over + k] = p;
                f.uv[i * Over + k] = dark;
                var hem = Mathf.Exp(-over * over / 2.4f);
                f.kind[i * Over + k] = new Vector4(Goes(p.x, p.y), ends * (0.34f * Smooth(-1.5f, 1.5f, over) + 0.22f * hem) * (k == 0 ? 0f : 1f), 0f, 0f);
            }
            f.name = "veil";
            return f;
        }

        static Form Sheet(int along, int over)
        {
            var f = new Form { soft = true, points = new Vector3[along * over], panel = new Vector2[along * over], uv = new Vector2[along * over], kind = new Vector4[along * over], faces = new int[(along - 1) * (over - 1) * 6] };
            var n = 0;
            for (var i = 0; i < along - 1; i++)
            for (var k = 0; k < over - 1; k++)
            {
                int a = i * over + k, b = a + 1, c = a + over, d = c + 1;
                f.faces[n++] = a; f.faces[n++] = c; f.faces[n++] = b; f.faces[n++] = b; f.faces[n++] = c; f.faces[n++] = d;
            }
            return f;
        }
    }
}
