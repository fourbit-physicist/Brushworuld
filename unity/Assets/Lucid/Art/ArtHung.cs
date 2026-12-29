using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Tasks = System.Threading.Tasks;

namespace Lucid.Art
{
    /// Strokes of sky that hang in the air and that a shader moves. They are laid beside the picture, on another thread, and
    /// handed over in pieces small enough for a frame. What a stroke's numbers mean is between the place and its shader; what
    /// is the same for all is that they hang from a point that goes along with part of a walk.
    public sealed class ArtHung
    {
        static readonly int HeavenId = Shader.PropertyToID("_ArtHeaven");
        const int Corners = 15, Faces = 48;
        static readonly float[] Down = { 0f, 0.14f, 0.5f, 0.86f, 1f };

        /// How many strokes go to one shape: as much as a frame can take.
        const int Piece = 1800;

        // Outside the memory the app sweeps, as a place's corners are (`ArtPile`): a sky is tens of megabytes of them.
        public readonly ArtPile<Vector3> from = new ArtPile<Vector3>(), bend = new ArtPile<Vector3>();
        public readonly ArtPile<Vector4> to = new ArtPile<Vector4>(), on = new ArtPile<Vector4>(), paint = new ArtPile<Vector4>();
        readonly ArtPile<int> faces = new ArtPile<int>();
        readonly List<Mesh> meshes = new List<Mesh>();
        Tasks.Task laying;

        public int Many => from.Count / Corners;
        /// The word to the other thread that nobody waits for this any more.
        public volatile bool gone;
        /// How far the sky has come out, 0 to 1.
        public float Open { get; private set; }

        /// One stroke, three across and five along: `on` is across -1 to 1, along 0 to 1, and two numbers of the place's own.
        public void Put(Vector3 a, Vector3 b, Vector4 c, float half, float length, Vector4 color)
        {
            var first = from.Count;
            for (var v = 0; v < 5; v++)
                for (var u = -1; u <= 1; u++)
                {
                    from.Add(a);
                    bend.Add(b);
                    to.Add(c);
                    on.Add(new Vector4(u, Down[v], half, length));
                    paint.Add(color);
                }
            // Every stroke is put together alike, so the first shape's faces serve for all.
            if (first >= Piece * Corners) return;
            for (var v = 0; v < 4; v++)
                for (var u = 0; u < 2; u++)
                {
                    var i = first + v * 3 + u;
                    faces.Add(i); faces.Add(i + 3); faces.Add(i + 1);
                    faces.Add(i + 1); faces.Add(i + 3); faces.Add(i + 4);
                }
        }

        /// Begins to lay them. `lay` may touch nothing of Unity's.
        public void Begin(System.Action<ArtHung> lay) => laying = Tasks.Task.Run(() => lay(this));

        /// The strokes, once they are ready. Until then the dome is the whole sky.
        public IEnumerable<string> Raise(Transform under, string look)
        {
            while (!laying.IsCompleted) yield return "";
            laying.GetAwaiter().GetResult();
            for (int first = 0, all = Many; first < all; first += Piece)
            {
                int many = Mathf.Min(Piece, all - first), at = first * Corners, corners = many * Corners;
                var mesh = new Mesh { name = "heavens", indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.DontSave };
                meshes.Add(mesh);
                mesh.SetVertices(from.All, at, corners);
                mesh.SetNormals(bend.All, at, corners);
                mesh.SetTangents(to.All, at, corners);
                mesh.SetUVs(0, on.All, at, corners);
                mesh.SetUVs(1, paint.All, at, corners);
                mesh.SetIndices(faces.All, 0, many * Faces, MeshTopology.Triangles, 0, false);
                // It goes where the shader puts it, which is everywhere above.
                mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 4000f);
                mesh.UploadMeshData(true);
                var go = new GameObject("heavens");
                go.transform.SetParent(under, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var seen = go.AddComponent<MeshRenderer>();
                seen.sharedMaterial = ArtMaterials.Get(look);
                seen.shadowCastingMode = ShadowCastingMode.Off;
                seen.receiveShadows = false;
                yield return "heavens";
            }
            // For a picture it is there at once; for someone standing under it, it comes out when the land does.
            Open = under.gameObject.activeSelf ? 1f : 0f;
            Free();
        }

        /// Gives back the strokes, once their shapes are made. Whoever lays some without `Raise` calls this.
        public void Free()
        {
            from.Free(); bend.Free(); to.Free(); on.Free(); paint.Free(); faces.Free();
        }

        /// Where it hangs from, in the world, and one more moment of coming out.
        public void Move(Vector3 from_, bool out_, float dt)
        {
            if (meshes.Count == 0 || !out_) return;
            Open = Mathf.MoveTowards(Open, 1f, dt / 2.4f);
            Shader.SetGlobalVector(HeavenId, new Vector4(from_.x, from_.y, from_.z, Mathf.SmoothStep(0f, 1f, Open)));
        }

        public void Leave()
        {
            gone = true;
            Shader.SetGlobalVector(HeavenId, Vector4.zero);
            foreach (var mesh in meshes) ArtRig.Remove(mesh);
            meshes.Clear();
            // Left while they are still being laid: they are given back once that thread has stopped.
            if (laying != null && !laying.IsCompleted) laying.ContinueWith(_ => Free());
            else Free();
            Open = 0f;
        }
    }
}
