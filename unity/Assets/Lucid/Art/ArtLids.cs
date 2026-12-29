using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Art
{
    /// The lids an animal blinks with, two on each eye. They turn around the middle of the eye, out of the head and over the ball,
    /// so they lie on it all the way, however slowly they close. Open, they are inside the head and are not drawn at all.
    public sealed class ArtLids
    {
        public delegate void Make(string name, Vector3 at, System.Action<ArtMesh> shape, Transform under);

        readonly List<(Transform at, Vector3 across, float open)> halves = new List<(Transform, Vector3, float)>();
        /// The dark line on each upper lid. The brim of the open lid is thin, and the line would come through it on its way
        /// down, so it is drawn only from where all of it is out on the eye.
        readonly List<GameObject> lines = new List<GameObject>();
        float shut;

#if UNITY_EDITOR
        /// For the pictures, which look at an animal with its eyes half and wholly shut.
        public static readonly List<ArtLids> All = new List<ArtLids>();
        public bool On(Transform animal) => halves[0].at != null && halves[0].at.IsChildOf(animal);
#endif

        public ArtLids(Transform head, ArtHide.EyeAt eye, string lid, string dark, Make make)
        {
            foreach (var at in new[] { eye, eye.Other })
            foreach (var upper in new[] { true, false })
            {
                var pivot = new GameObject("Lids").transform;
                pivot.SetParent(head, false);
                pivot.localPosition = at.center;
                var one = at.From(at.center);
                halves.Add((pivot, Vector3.Cross(Vector3.up, at.look).normalized, ArtMesh.LidOpen(at, upper)));
                make("Lid", Vector3.zero, m => m.Lid(one, upper, lid), pivot);
                if (!upper) continue;
                var line = new GameObject("Line").transform;
                line.SetParent(pivot, false);
                lines.Add(line.gameObject);
                make("Seam", Vector3.zero, m => m.LidLine(one, dark), line);
            }
            Set(0f);
#if UNITY_EDITOR
            All.Add(this);
#endif
        }

        /// How far shut they are, from 0 to 1.
        public void Set(float to)
        {
            shut = Mathf.Clamp01(to);
            foreach (var (at, across, open) in halves)
            {
                at.gameObject.SetActive(shut > 0.04f);
                at.localRotation = Quaternion.AngleAxis(open * (1f - shut) * Mathf.Rad2Deg, across);
            }
            foreach (var line in lines) line.SetActive(shut > 0.45f);
        }

        /// The same, but they take a moment to get there, as lids do.
        public void Follow(float to, float dt) => Set(Mathf.Lerp(shut, Mathf.Clamp01(to), dt > 0f ? 1f - Mathf.Exp(-dt * 14f) : 1f));
    }
}
