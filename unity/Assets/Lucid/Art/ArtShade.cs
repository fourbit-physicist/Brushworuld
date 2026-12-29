using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lucid.Art
{
    /// What stands in the light's way, and what stands around a spot. In a painted night the moon does not move
    /// and neither does the land, so both are drawn once, on arrival, and every surface reads them after that:
    /// three sheets in one texture. The first two look along the moon's light, one close over where the person
    /// starts and one over everything they can walk to; the third looks straight down and says how high the
    /// land and all that stands on it is. No shadow is drawn again while the person is there.
    public sealed class ArtShade
    {
        public const int Sheets = 3;
        static readonly int SheetId = Shader.PropertyToID("_ArtShade"), OfId = Shader.PropertyToID("_ArtShadeOf");
        static readonly int DrawId = Shader.PropertyToID("_ArtShadeDraw"), TuneId = Shader.PropertyToID("_ArtShadeTune");
        RenderTexture sheets, page;

        /// A round piece of the world a sheet covers: its middle, how far out it reaches and how deep it looks.
        public struct Piece
        {
            public Vector3 middle;
            public float reach, deep;
        }

        /// How many corners one step draws, or one thing if it has more. The first time a thing is drawn its shape goes to the graphics card, and all of
        /// them in one frame would be a quarter of a second.
        const int Each = 60000;
        /// Fewer on the first sheet, where every shape is new to it.
        const int EachNew = 30000;

        static bool met;

        /// The first shape ever drawn on a sheet makes the graphics card stop to make its program. Asked for while the eyes are
        /// closed on the way in, that is not seen: one triangle of no size, on a sheet of one point.
        public static void Meet(Material with)
        {
            if (met || with == null) return;
            met = true;
            var sheet = new RenderTexture(1, 1, 24, RenderTextureFormat.R16) { dimension = TextureDimension.Tex2DArray, volumeDepth = Sheets };
            var point = new Mesh { vertices = new Vector3[3], normals = new Vector3[3], uv = new Vector2[3], triangles = new[] { 0, 1, 2 } };
            var draw = new CommandBuffer { name = "art shade" };
            draw.SetRenderTarget(sheet, 0, CubemapFace.Unknown, 0);
            draw.SetGlobalMatrix(DrawId, Matrix4x4.identity);
            draw.DrawMesh(point, Matrix4x4.identity, with, 0, 0);
            Graphics.ExecuteCommandBuffer(draw);
            draw.Release();
            sheet.Release();
            ArtRig.Remove(sheet);
            ArtRig.Remove(point);
        }

        /// Draws the sheets from everything solid under `root`, a few things at every step. `skip` leaves out what casts nothing.
        /// Every step has to be a frame of its own: what is asked of the graphics card here costs nothing until it draws.
        public IEnumerable<bool> Bake(Transform root, Vector3 toLight, Piece near, Piece wide, Piece over, Material with, int size, System.Func<string, bool> skip)
        {
            Leave();
            if (with == null)
            {
                Debug.LogError("LUCID art: the shade material is missing, so nothing casts a shadow");
                yield break;
            }
            // Each sheet is drawn on one page and copied from it, so that only the page needs to tell near from far. With that for every
            // sheet they took 300 MB of the graphics card at once, and held up the frame they were made in; most of it for nothing after.
            page = new RenderTexture(size, size, 24, RenderTextureFormat.R16) { name = "art shade page", useMipMap = false };
            page.Create();
            Wipe(page, 0);
            yield return true;
            if (page == null) yield break;
            sheets = new RenderTexture(size, size, 0, RenderTextureFormat.R16)
            {
                name = "art shade", dimension = TextureDimension.Tex2DArray, volumeDepth = Sheets,
                filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, useMipMap = false,
            };
            sheets.Create();
            for (var i = 0; i < Sheets; i++)
            {
                if (sheets == null) yield break;
                Wipe(sheets, i);
                yield return true;
            }
            if (sheets == null) yield break;
            var of = new[] { Along(-toLight, near), Along(-toLight, wide), Along(Vector3.down, over) };
            Shader.SetGlobalMatrixArray(OfId, of);
            // A texel in meters for each of the moon's sheets, and what a step of the last sheet is in meters of height.
            Shader.SetGlobalVector(TuneId, new Vector4(2f * near.reach / size, 2f * wide.reach / size, near.deep, wide.deep));
            Shader.SetGlobalVector("_ArtShadeOver", new Vector4(over.middle.y + over.deep * 0.5f, over.deep, 1f, size));

            var parts = new List<MeshRenderer>();
            foreach (var part in root.GetComponentsInChildren<MeshRenderer>(true))
                if (!skip(part.name)) parts.Add(part);
            for (var i = 0; i < Sheets; i++)
                for (int from = 0, to = 0; from < parts.Count; from = to)
                {
                    if (sheets == null) yield break;
                    var draw = new CommandBuffer { name = "art shade" };
                    draw.SetRenderTarget(page);
                    if (from == 0) draw.ClearRenderTarget(true, true, Color.white);
                    draw.SetGlobalMatrix(DrawId, of[i]);
                    for (var corners = 0; to < parts.Count && (to == from || corners < (i == 0 ? EachNew : Each)); to++)
                    {
                        var mesh = parts[to].GetComponent<MeshFilter>().sharedMesh;
                        corners += mesh.vertexCount;
                        draw.DrawMesh(mesh, parts[to].localToWorldMatrix, with, 0, 0);
                    }
                    if (to == parts.Count) draw.CopyTexture(page, 0, 0, sheets, i, 0);
                    Graphics.ExecuteCommandBuffer(draw);
                    draw.Release();
                    yield return true;
                }
            Drop(ref page);
            Shader.SetGlobalTexture(SheetId, sheets);
        }

        /// From the world to a sheet: across and up from -1 to 1, then how far along the look, from 0 to 1.
        static Matrix4x4 Along(Vector3 look, Piece piece)
        {
            look.Normalize();
            var right = Vector3.Cross(Mathf.Abs(look.y) > 0.99f ? Vector3.forward : Vector3.up, look).normalized;
            var up = Vector3.Cross(look, right);
            Vector4 Row(Vector3 way, float over, float plus) => new Vector4(way.x / over, way.y / over, way.z / over, plus - Vector3.Dot(way, piece.middle) / over);
            var m = Matrix4x4.identity;
            m.SetRow(0, Row(right, piece.reach, 0f));
            m.SetRow(1, Row(up, piece.reach, 0f));
            m.SetRow(2, Row(look, piece.deep, 0.5f));
            return m;
        }

        public void Leave()
        {
            Shader.SetGlobalVector("_ArtShadeOver", Vector4.zero);
            Drop(ref page);
            Drop(ref sheets);
        }

        static void Wipe(RenderTexture sheet, int i)
        {
            var wipe = new CommandBuffer { name = "art shade" };
            wipe.SetRenderTarget(sheet, 0, CubemapFace.Unknown, i);
            wipe.ClearRenderTarget(true, true, Color.white);
            Graphics.ExecuteCommandBuffer(wipe);
            wipe.Release();
        }

        static void Drop(ref RenderTexture one)
        {
            if (one == null) return;
            one.Release();
            if (Application.isPlaying) Object.Destroy(one);
            else Object.DestroyImmediate(one);
            one = null;
        }
    }
}
