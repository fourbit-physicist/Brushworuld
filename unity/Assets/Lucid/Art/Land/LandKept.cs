using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Art
{
    /// All that one place says to the whole app: its light, its lamps, its baked shade, its sky. Only one place can be seen at a
    /// time, but the next is built while someone is still in the last, so each keeps its own here and says it when it is shown.
    public sealed class LandKept
    {
        static int[] Ids(params string[] names) => System.Array.ConvertAll(names, Shader.PropertyToID);

        static readonly int[] Vectors = Ids("_ArtMoonDir", "_ArtMoonColor", "_ArtAir", "_ArtMist", "_ArtWind", "_ArtDusk", "_ArtWest", "_ArtGround", "_ArtWake", "_ArtWalker",
            "_ArtGaze", "_ArtHeaven", "_ArtCryTune", "_ArtShadeOver", "_ArtShadeTune", "_ArtSkyX", "_ArtSkyY", "_ArtSkyZ", "_ArtSkyBand", "_ArtSkyTune", "_ArtSkyTilt", "_ArtCanvas", "_ArtMoon", "_RhoneTune");
        static readonly int[] Arrays = Ids("_ArtLampPos", "_ArtLampColor", "_ArtBlob", "_ArtBreeze", "_ArtWhirl", "_ArtStar", "_ArtStarLook", "_ArtSkyCool", "_ArtSkyWarm", "_RhoneStar", "_CafeStar", "_CafeBlue", "_RhoneSky", "_HouseBlue");
        static readonly int[] Floats = Ids("_ArtTime", "_ArtWhirlCount");
        static readonly int[] Sheets = Ids("_ArtStrokes", "_ArtShade");
        static readonly int Turns = Shader.PropertyToID("_ArtShadeOf");

        readonly Vector4[] vectors = new Vector4[Vectors.Length];
        readonly List<Vector4>[] arrays = System.Array.ConvertAll(Arrays, _ => new List<Vector4>());
        readonly float[] floats = new float[Floats.Length];
        readonly Texture[] sheets = new Texture[Sheets.Length];
        readonly List<Matrix4x4> turns = new List<Matrix4x4>();
        Color sky, equator, ground;

        public void Take()
        {
            for (var i = 0; i < Vectors.Length; i++) vectors[i] = Shader.GetGlobalVector(Vectors[i]);
            for (var i = 0; i < Arrays.Length; i++) Shader.GetGlobalVectorArray(Arrays[i], arrays[i]);
            for (var i = 0; i < Floats.Length; i++) floats[i] = Shader.GetGlobalFloat(Floats[i]);
            for (var i = 0; i < Sheets.Length; i++) sheets[i] = Shader.GetGlobalTexture(Sheets[i]);
            Shader.GetGlobalMatrixArray(Turns, turns);
            sky = RenderSettings.ambientSkyColor;
            equator = RenderSettings.ambientEquatorColor;
            ground = RenderSettings.ambientGroundColor;
        }

        public void Put()
        {
            for (var i = 0; i < Vectors.Length; i++) Shader.SetGlobalVector(Vectors[i], vectors[i]);
            // What nobody had said yet is left as it is: there is no unsaying it.
            for (var i = 0; i < Arrays.Length; i++) if (arrays[i].Count > 0) Shader.SetGlobalVectorArray(Arrays[i], arrays[i]);
            for (var i = 0; i < Floats.Length; i++) Shader.SetGlobalFloat(Floats[i], floats[i]);
            for (var i = 0; i < Sheets.Length; i++) if (sheets[i] != null) Shader.SetGlobalTexture(Sheets[i], sheets[i]);
            if (turns.Count > 0) Shader.SetGlobalMatrixArray(Turns, turns);
            RenderSettings.ambientSkyColor = sky;
            RenderSettings.ambientEquatorColor = equator;
            RenderSettings.ambientGroundColor = ground;
        }
    }
}
