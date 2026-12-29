using System.Collections.Generic;
using UnityEngine;
using Tasks = System.Threading.Tasks;

namespace Lucid.Art
{
    /// Heads with the faces Van Gogh painted. Each is one of his sitters: the shape follows where he put the eyes, the nose and
    /// the mouth, and the skin and hair are his own paint, laid around it (art/likeness/faces makes both files). They blink.
    ///
    /// The sitters are lent to the nameless people of his places, who had a few touches for a face; no card says that a guest at a
    /// table is one of them.
    public static class ArtFaces
    {
        const string Shapes = "LucidArtShapes/faces", Look = "vg-face";
        /// How many of them are men, who come first, and how many are lent to strangers.
        public const int Men = 5, Lent = 10, All = 11;
        /// The postman Joseph Roulin, who is himself: he lived by the Yellow House, and a card tells of him.
        public const int Postman = 10;
        static readonly int SeedId = Shader.PropertyToID("_FaceSeed"), OwnId = Shader.PropertyToID("_FaceOwn");
        static readonly Mesh[] heads = new Mesh[All];
        static byte[] read;
        /// Heads that are being worked out on other threads, and what they will be shown by.
        static readonly List<(Mesh mesh, Tasks.Task<Numbers> work)> coming = new List<(Mesh, Tasks.Task<Numbers>)>();
        static int places;
        /// The look of the last face put on, for `Meet`.
        static Material worn;
        static Mesh first;

        sealed class Numbers { public Vector3[] points, normals; public Vector2[] uv; public int[] faces, gathered; }

        /// A place that has people begins; `Leave` is its other half. The heads are shared, and go with the last place that uses them.
        public static void Come() => places++;

        /// Their paint and their shapes, read from disk on another thread before the first of them is made. It answers "" while it waits.
        /// `behind`: frames go by meanwhile. Without them nothing would ever be read, so then it is left for `Put`.
        public static IEnumerable<string> Near(bool behind)
        {
            if (behind) foreach (var one in ArtMaterials.Come(new[] { Look })) yield return one;
            if (!behind || read != null) yield break;
            var asked = Resources.LoadAsync<TextAsset>(Shapes);
            while (!asked.isDone) yield return "";
            if (read != null || !(asked.asset is TextAsset file)) yield break;
            read = file.bytes;
            Resources.UnloadAsset(file);
            yield return "faces";
        }

        public static void Wears(Material look) => worn = look;

        /// The first painted face ever drawn makes the graphics card stop to make its program, for more than a quarter of a second. A
        /// place comes out of the blink with only what is ahead drawn, so that fell on whoever first turned toward someone. One triangle
        /// of no size, wherever the eye looks, has it done in the picture behind the blink. It goes with the place.
        public static void Meet(Transform living)
        {
            var look = worn;
            worn = null;
            if (look == null) return;
            if (first == null)
            {
                // The same kinds of numbers for each point as a head has, since the program is made for those.
                first = new Mesh { name = "first face" };
                first.SetVertices(new Vector3[3]);
                first.SetNormals(new Vector3[3]);
                first.SetUVs(0, new Vector2[3]);
                first.SetTriangles(new[] { 0, 1, 2 }, 0, false);
            }
            var go = new GameObject("First face");
            go.transform.SetParent(living, false);
            go.AddComponent<MeshFilter>().sharedMesh = first;
            var draw = go.AddComponent<MeshRenderer>();
            draw.sharedMaterial = look;
            draw.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            draw.localBounds = new Bounds(Vector3.zero, Vector3.one * 20000f);
            var block = new MaterialPropertyBlock();
            block.SetFloat(SeedId, 0f);
            block.SetFloat(OwnId, 0f);
            draw.SetPropertyBlock(block);
        }

        /// What `Put` asked for, one head to a step, so that no frame waits for them.
        public static IEnumerable<string> Ready()
        {
            while (coming.Count > 0)
            {
                var (mesh, work) = coming[0];
                while (!work.IsCompleted) yield return "";
                if (coming.Count == 0 || coming[0].mesh != mesh) continue;
                coming.RemoveAt(0);
                Fill(mesh, work.GetAwaiter().GetResult());
                yield return mesh.name;
            }
        }

        static void Fill(Mesh mesh, Numbers n)
        {
            mesh.SetVertices(n.points);
            mesh.SetNormals(n.normals);
            mesh.SetUVs(0, n.uv);
            if (n.gathered.Length > 0) mesh.subMeshCount = 2;
            mesh.SetTriangles(n.faces, 0);
            if (n.gathered.Length > 0) mesh.SetTriangles(n.gathered, 1);
            mesh.UploadMeshData(true);
        }

        /// Which of them a person wears. Neighbors in a list never have the same one.
        public static int For(bool woman, int i) => woman ? Men + Mod(i, Lent - Men) : Mod(i, Men);
        /// What he wears on his head, for `ArlesPlace.Upper`: the first of them a soldier's cap and the Zouave his own, everyone else a hat of the town.
        public static int Hat(bool woman, int i) => woman ? 3 : For(false, i) == 0 ? 4 : For(false, i) == 4 ? 5 : 1 + i % 2;
        static int Mod(int a, int b) => (a % b + b) % b;

        /// Puts a head on a neck. `top` is what turns with the shoulders; the head sits where `ArlesPlace.Upper` leaves room for it.
        public static GameObject Put(Transform top, int who, float seed, float own = 0f, bool knot = true)
        {
            var go = new GameObject("Face");
            go.transform.SetParent(top, false);
            go.transform.localPosition = new Vector3(0f, 0.722f, 0.006f);
            go.transform.localScale = Vector3.one * 1.05f;
            go.AddComponent<MeshFilter>().sharedMesh = Head(who);
            var draw = go.AddComponent<MeshRenderer>();
            var look = ArtMaterials.Get(Look);
            // The knot of hair is a part of its own, so that a bonnet can do without it.
            Wears(look);
            if (knot && who >= Men && who < Lent) draw.sharedMaterials = new[] { look, look };
            else draw.sharedMaterial = look;
            draw.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var block = new MaterialPropertyBlock();
            block.SetFloat(SeedId, seed * 3.7f + who);
            block.SetFloat(OwnId, own);
            draw.SetPropertyBlock(block);
            return go;
        }

        static Mesh Head(int who)
        {
            if (heads[who] != null) return heads[who];
            if (read == null)
            {
                var file = Resources.Load<TextAsset>(Shapes);
                read = file.bytes;
                Resources.UnloadAsset(file);
            }
            var mesh = heads[who] = ArtRig.Share(new Mesh { name = "face " + who });
            byte[] from = read;
            var light = ArtLevel.Light;
            coming.Add((mesh, Tasks.Task.Run(() => Work(from, who, light))));
            return mesh;
        }

        static Numbers Work(byte[] read, int who, bool light)
        {
            int wide = System.BitConverter.ToInt32(read, 4), high = System.BitConverter.ToInt32(read, 8);
            int skip = light ? 2 : 1, w = (wide - 1) / skip + 1, h = (high - 1) / skip + 1;
            var points = new List<Vector3>(w * h + 200);
            var uv = new List<Vector2>(w * h + 200);
            var faces = new List<int>(w * h * 6);
            Vector2 In(float u, float v) => new Vector2((who % 4 + Mathf.Lerp(0.004f, 0.996f, u)) / 4f, 1f - (who / 4 + 1) / 3f + Mathf.Lerp(0.004f, 0.996f, v) / 3f);
            void Sheet(int from, int across, int up)
            {
                for (var r = 0; r + 1 < up; r++)
                for (var c = 0; c + 1 < across; c++)
                {
                    int a = from + r * across + c, b = a + 1, d = a + across, e = d + 1;
                    faces.AddRange(new[] { a, b, d, b, e, d });
                }
            }
            for (var r = 0; r < h; r++)
            for (var c = 0; c < w; c++)
            {
                var at = 12 + (who * wide * high + r * skip * wide + c * skip) * 6;
                float Part(int k) => System.BitConverter.ToInt16(read, at + k * 2) * (0.2f / 32767f);
                points.Add(new Vector3(Part(0), Part(1), Part(2)));
                uv.Add(In(c * skip / (wide - 1f), r * skip / (high - 1f)));
            }
            Sheet(0, w, h);
            // The neck, in the skin from under the chin.
            int neck = points.Count, Around = light ? 13 : 25;
            // Its paint goes up and down that patch of skin three times, or it would be drawn out into streaks.
            const int Up = 7;
            for (var r = 0; r < Up; r++)
            for (var c = 0; c < Around; c++)
            {
                float k = r / (Up - 1f), a = c * 6.2832f / (Around - 1), fat = 0.0455f + 0.012f * (1f - k) * (1f - k) + 0.002f * k * k;
                points.Add(new Vector3(-Mathf.Sin(a) * fat, Mathf.Lerp(-0.195f, -0.045f, k), -0.012f + 0.014f * k - Mathf.Cos(a) * fat * 0.98f));
                uv.Add(In(0.5f - 0.22f * Mathf.Sin(a), 0.02f + 0.06f * Mathf.PingPong(r, 2f)));
            }
            Sheet(neck, Around, Up);
            // A woman's hair is gathered in a knot, of the same strokes as the rest of it.
            int knot = points.Count, Rings = light ? 7 : 11;
            var tied = who >= Men && who < Lent;
            for (var r = 0; r < Rings && tied; r++)
            for (var c = 0; c < Around; c++)
            {
                float k = r / (Rings - 1f) * 3.1416f, a = c * 6.2832f / (Around - 1), swell = 1f + 0.05f * Mathf.Sin(a * 3f + k * 4f);
                points.Add(new Vector3(-Mathf.Sin(a) * Mathf.Sin(k) * 0.043f, -Mathf.Cos(k) * 0.036f, -Mathf.Cos(a) * Mathf.Sin(k) * 0.043f) * swell + new Vector3(0f, 0.112f, -0.046f));
                uv.Add(In(0.20f + 0.13f * Mathf.Sin(a), Mathf.Lerp(0.70f, 0.94f, r / (Rings - 1f))));
            }
            var hair = faces.Count;
            if (tied) Sheet(knot, Around, Rings);
            var gathered = faces.GetRange(hair, faces.Count - hair);
            faces.RemoveRange(hair, gathered.Count);
            if (who == Postman) Beard(points, uv, faces, In, light);
            var normals = new Vector3[points.Count];
            void Lean(List<int> all)
            {
                for (var i = 0; i < all.Count; i += 3)
                {
                    var out_ = Vector3.Cross(points[all[i + 1]] - points[all[i]], points[all[i + 2]] - points[all[i]]);
                    normals[all[i]] += out_;
                    normals[all[i + 1]] += out_;
                    normals[all[i + 2]] += out_;
                }
            }
            Lean(faces);
            Lean(gathered);
            // Unity's own `normalized` gives nothing for anything as short as these.
            for (var i = 0; i < normals.Length; i++) { var long_ = normals[i].magnitude; normals[i] = long_ > 1e-12f ? normals[i] / long_ : Vector3.up; }
            // Where the skin meets itself behind the head, and at the crown and under the chin, both sides share one normal.
            void One(IEnumerable<int> same)
            {
                var sum = Vector3.zero;
                foreach (var i in same) sum += normals[i];
                sum.Normalize();
                foreach (var i in same) normals[i] = sum;
            }
            for (var r = 0; r < h; r++) One(new[] { r * w, r * w + w - 1 });
            for (var r = 0; r < Rings && tied; r++) One(new[] { knot + r * Around, knot + r * Around + Around - 1 });
            for (var r = 0; r < Up; r++) One(new[] { neck + r * Around, neck + r * Around + Around - 1 });
            foreach (var r in new[] { 0, h - 1 })
            {
                var row = new int[w];
                for (var c = 0; c < w; c++) row[c] = r * w + c;
                One(row);
            }
            return new Numbers { points = points.ToArray(), normals = normals, uv = uv.ToArray(), faces = faces.ToArray(), gathered = gathered.ToArray() };
        }

        /// The postman's great beard, lock over lock: it leaves his mouth free, forks under the chin, and every lock ends in a curl, as
        /// in the portrait. Its paint is that beard's own.
        static void Beard(List<Vector3> points, List<Vector2> uv, List<int> faces, System.Func<float, float, Vector2> on, bool light)
        {
            var chance = new System.Random(1888);
            float Any(float from, float to) => Mathf.Lerp(from, to, (float)chance.NextDouble());
            int Sides = light ? 5 : 8, Along = light ? 9 : 18, Many = light ? 60 : 120;
            void Lock(System.Func<float, Vector3> path, float thick, float thin)
            {
                int from = points.Count;
                Vector2 patch = new Vector2(Any(0.07f, 0.19f), Any(0.66f, 0.84f));
                var side = Vector3.Cross(path(0.02f) - path(0f), Vector3.forward).normalized;
                for (var r = 0; r < Along; r++)
                {
                    float k = r / (Along - 1f), fat = Mathf.Lerp(thick, thin, k) * (r == 0 || r == Along - 1 ? 0.05f : Mathf.Lerp(0.75f, 1f, Mathf.Sin(Mathf.Min(k * 3f, 1f) * 1.57f)));
                    var way = (path(Mathf.Min(k + 0.02f, 1f)) - path(Mathf.Max(k - 0.02f, 0f))).normalized;
                    side = (side - way * Vector3.Dot(side, way)).normalized;
                    var up = Vector3.Cross(way, side);
                    for (var c = 0; c <= Sides; c++)
                    {
                        var a = c * 6.2832f / Sides;
                        points.Add(path(k) + (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * fat);
                        uv.Add(on(patch.x + 0.05f * Mathf.Cos(a), patch.y + 0.09f * k));
                    }
                }
                for (var r = 0; r + 1 < Along; r++)
                for (var c = 0; c < Sides; c++)
                {
                    int a = from + r * (Sides + 1) + c, b = a + 1, d = a + Sides + 1, e = d + 1;
                    faces.AddRange(new[] { a, b, d, b, e, d });
                }
            }
            // First the body of it, in two halves, and then the locks from the back of the jaw to the front.
            foreach (var side in new[] { -1f, 1f })
            {
                // Dense under the curls, so that nothing of his coat shows through them.
                Lock(k => new Vector3(side * (0.022f + 0.022f * k), -0.076f - 0.135f * k, 0.046f + 0.014f * Mathf.Sin(k * 3f)), 0.044f, 0.030f);
                Lock(k => new Vector3(side * (0.044f + 0.040f * k), -0.052f - 0.125f * k, 0.030f + 0.018f * Mathf.Sin(k * 3f)), 0.036f, 0.028f);
                for (var i = 0; i < Many; i++)
                {
                    float a = 1f - i / (Many - 1f), down = Any(0f, 1f), long_ = Any(0.050f, 0.115f), curl = Any(0.010f, 0.019f), turns = Any(3.2f, 5.6f), wave = Any(0f, 6f), over = Any(0.004f, 0.018f);
                    var begin = new Vector3(side * (0.006f + 0.058f * a), -0.081f + 0.053f * a * a - 0.050f * down * (1f - 0.6f * a), 0.088f - 0.066f * a * a + over * (0.4f + down));
                    var out_ = side * (0.016f + 0.036f * a + 0.014f * down);
                    Lock(k =>
                    {
                        // Down in a slow wave, then around and up in a curl that turns outward.
                        float fall = Mathf.Min(k / 0.5f, 1f), round = Mathf.Max(k - 0.5f, 0f) / 0.5f * turns, r = curl * (1f - 0.45f * round / turns);
                        var end = begin + new Vector3(out_ * fall + side * 0.004f * Mathf.Sin(fall * 5f + wave), -long_ * fall, 0.012f * Mathf.Sin(fall * 2.4f));
                        return round <= 0f ? end : end + new Vector3(side * (curl - r * Mathf.Cos(round)), -r * Mathf.Sin(round), 0.0035f * round);
                    }, 0.0088f, 0.0042f);
                }
            }
        }

        /// When a place is left. After the last one the heads are let go, and made again for the next.
        public static void Leave()
        {
            places = Mathf.Max(0, places - 1);
            if (places > 0) return;
            coming.Clear();
            for (var i = 0; i < All; i++)
            {
                if (heads[i] != null) ArtRig.Unshare(heads[i]);
                heads[i] = null;
            }
            read = null;
        }
    }
}
