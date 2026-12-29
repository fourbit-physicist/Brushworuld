using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Art
{
    /// What of the land is not worth drawing. From an open spot one looks along all of it, and every piece costs the processor its
    /// part, seen or not: so straw, fences and clods are left out where they would be smaller than a dot.
    public sealed class LandFar
    {
        /// How near the nearest of them must come to be drawn, in meters. None stands half a meter high.
        const float Small = 260f, Again = 20f;
        const int Each = 40;
        static readonly string[] Kinds = { "soft straw", "soft fences", "soft clods", "soft fallen", "soft poppies" };

        readonly List<MeshRenderer> small = new List<MeshRenderer>();
        int next;

        /// For a test: how many there are, and how many of them are left out.
        public int Count => small.Count;
        public int Hidden { get; private set; }

        public LandFar(Transform land)
        {
            foreach (var piece in land.GetComponentsInChildren<MeshRenderer>(true))
                foreach (var kind in Kinds)
                    if (piece.name.StartsWith(kind, System.StringComparison.Ordinal)) { small.Add(piece); break; }
        }

        /// Some of them each frame, or all after a jump.
        public void Tick(Vector3 eye, bool all = false)
        {
            for (var i = all ? small.Count : Mathf.Min(Each, small.Count); i > 0; i--)
            {
                next = (next + 1) % small.Count;
                var piece = small[next];
                var off = piece.forceRenderingOff;
                var far = piece.bounds.SqrDistance(eye);
                var want = off ? far > Small * Small : far > (Small + Again) * (Small + Again);
                if (want == off) continue;
                piece.forceRenderingOff = want;
                Hidden += want ? 1 : -1;
            }
        }
    }
}
