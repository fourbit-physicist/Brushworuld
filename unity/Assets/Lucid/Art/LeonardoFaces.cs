using System.Collections.Generic;
using Tasks = System.Threading.Tasks;
using UnityEngine;

namespace Lucid.Art
{
    /// Heads with painted faces for the people of Leonardo's places, made as the ones in ArtFaces are, from pictures of his own time
    /// or by him (art/likeness/faces/leonardo.py makes both files). They blink by themselves, and look where the head looks.
    public static class LeonardoFaces
    {
        const string Shapes = "LucidArtShapes/faces-leonardo", Look = "leo-face";
        /// The young man of the Portrait of a Musician, Leonardo as an old portrait has him, and Leonardo's Saint John.
        public const int Musician = 0, Leonardo = 1, John = 2;
        static readonly int SeedId = Shader.PropertyToID("_FaceSeed"), OwnId = Shader.PropertyToID("_FaceOwn");
        static readonly Dictionary<int, Mesh> heads = new Dictionary<int, Mesh>();
        static byte[] read;

        /// `eyes` is the middle between the eyes, in the frame of what turns with the head.
        public static GameObject Put(Transform head, Vector3 eyes, int who, float seed, float own = 0.35f)
        {
            var go = new GameObject("Painted face");
            go.transform.SetParent(head, false);
            go.transform.localPosition = eyes;
            go.AddComponent<MeshFilter>().sharedMesh = Head(who);
            var draw = go.AddComponent<MeshRenderer>();
            draw.sharedMaterial = ArtMaterials.Get(Look);
            ArtFaces.Wears(draw.sharedMaterial);
            draw.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var block = new MaterialPropertyBlock();
            block.SetFloat(SeedId, seed * 3.7f + who);
            block.SetFloat(OwnId, own);
            draw.SetPropertyBlock(block);
            return go;
        }

        /// The heads a place is about to put on. Working one out would hold the view still, so that is done beside the picture.
        /// `behind`: frames go by meanwhile. Unity only finishes reading a material between two frames, so without them it is not waited for.
        public static IEnumerable<string> Come(bool behind, params int[] who)
        {
            if (behind) foreach (var one in ArtMaterials.Come(new[] { Look })) yield return one;
            if (behind && read == null)
            {
                var asked = Resources.LoadAsync<TextAsset>(Shapes);
                while (!asked.isDone) yield return "";
            }
            Read();
            foreach (var one in who)
            {
                if (heads.TryGetValue(one, out var made) && made != null) continue;
                var bytes = read;
                var light = ArtLevel.Light;
                var shape = Tasks.Task.Run(() => Shape(one, bytes, light));
                while (!shape.IsCompleted) yield return "";
                heads[one] = Raise(one, shape.GetAwaiter().GetResult());
                yield return "a face";
            }
        }

        static void Read()
        {
            if (read != null) return;
            var file = Resources.Load<TextAsset>(Shapes);
            read = file.bytes;
            Resources.UnloadAsset(file);
        }

        static Mesh Head(int who)
        {
            if (heads.TryGetValue(who, out var made) && made != null) return made;
            Read();
            return heads[who] = Raise(who, Shape(who, read, ArtLevel.Light));
        }

        sealed class Drawn { public List<Vector3> points; public List<Vector2> uv; public List<int> faces; public int w, h, neck, around; }
        const int Up = 7;

        /// Touches nothing of Unity's, so that it can run on any thread.
        static Drawn Shape(int who, byte[] read, bool light)
        {
            int wide = System.BitConverter.ToInt32(read, 4), high = System.BitConverter.ToInt32(read, 8);
            int skip = light ? 2 : 1, w = (wide - 1) / skip + 1, h = (high - 1) / skip + 1;
            var points = new List<Vector3>(w * h + 200);
            var uv = new List<Vector2>(w * h + 200);
            var faces = new List<int>(w * h * 6);
            // Four heads across and three down on one sheet, as the shader has it.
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
            // The neck, in the skin from under the chin, up and down that patch so that it is not drawn out.
            int neck = points.Count, around = light ? 13 : 25;
            for (var r = 0; r < Up; r++)
            for (var c = 0; c < around; c++)
            {
                float k = r / (Up - 1f), a = c * 6.2832f / (around - 1), fat = 0.0410f + 0.0065f * k;
                points.Add(new Vector3(-Mathf.Sin(a) * fat, Mathf.Lerp(-0.150f, -0.045f, k), -0.028f + 0.027f * k - Mathf.Cos(a) * fat * 0.98f));
                uv.Add(In(0.5f - 0.22f * Mathf.Sin(a), 0.02f + 0.06f * Mathf.PingPong(r, 2f)));
            }
            Sheet(neck, around, Up);
            return new Drawn { points = points, uv = uv, faces = faces, w = w, h = h, neck = neck, around = around };
        }

        static Mesh Raise(int who, Drawn d)
        {
            int w = d.w, h = d.h, neck = d.neck, around = d.around;
            var mesh = new Mesh { name = "Leonardo's face " + who };
            mesh.SetVertices(d.points);
            mesh.SetUVs(0, d.uv);
            mesh.SetTriangles(d.faces, 0);
            mesh.RecalculateNormals();
            var normals = mesh.normals;
            void One(IEnumerable<int> same)
            {
                var sum = Vector3.zero;
                foreach (var i in same) sum += normals[i];
                sum.Normalize();
                foreach (var i in same) normals[i] = sum;
            }
            for (var r = 0; r < h; r++) One(new[] { r * w, r * w + w - 1 });
            for (var r = 0; r < Up; r++) One(new[] { neck + r * around, neck + r * around + around - 1 });
            foreach (var r in new[] { 0, h - 1 })
            {
                var row = new int[w];
                for (var c = 0; c < w; c++) row[c] = r * w + c;
                One(row);
            }
            mesh.normals = normals;
            mesh.UploadMeshData(true);
            return mesh;
        }

        /// When the place is left.
        public static void Leave()
        {
            foreach (var one in heads.Values) if (one != null) ArtRig.Remove(one);
            heads.Clear();
            read = null;
        }
    }
}
