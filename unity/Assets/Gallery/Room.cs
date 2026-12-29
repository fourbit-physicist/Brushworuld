using System.Collections.Generic;
using Lucid.Art;
using UnityEngine;
using UnityEngine.UI;

namespace Gallery
{
    /// The room the paintings hang in, on three walls, as wide as it has to be for as many as there are. It is invented
    /// and stands for no real gallery.
    public sealed class Room
    {
        const float High = 3.8f, Hang = 1.6f, Apart = 2.8f, Widest = 1.7f, Tallest = 1.4f;
        const int Walls = 3;
        /// Where the ring on the floor lies that leads to the land joining his places.
        public static readonly Vector3 Land = new Vector3(0f, 0f, 1.6f);

        readonly ArtIndexEntry[] hung;
        readonly int each;
        readonly float half;
        public readonly GameObject Root;
        public readonly ArtMarkers Doors;

        public Room(List<ArtIndexEntry> paintings)
        {
            hung = paintings.ToArray();
            each = Mathf.Max(1, Mathf.CeilToInt(hung.Length / (float)Walls));
            half = Mathf.Max(6.4f, each * Apart + 1.4f) * 0.5f;
            Root = new GameObject("Room");
            Build();
            Doors = new ArtMarkers(Signs(), Root.transform);
        }

        /// The west wall first, then the one ahead, then the east.
        static Quaternion Facing(int wall) => Quaternion.Euler(0f, (wall - 1) * 90f, 0f);

        /// The middle of a painting, and which way someone looking at it faces.
        public Vector3 Where(int i, out Quaternion facing)
        {
            var wall = i / each;
            var here = Mathf.Min(each, hung.Length - wall * each);
            facing = Facing(wall);
            return facing * new Vector3((i % each - (here - 1) * 0.5f) * Apart, 0f, half - 0.05f) + Vector3.up * Hang;
        }

        public int Count => hung.Length;
        public string Id(int i) => hung[i].id;
        public int Find(string id) => System.Array.FindIndex(hung, e => e.id == id);

        /// Keeps the person's head inside the walls.
        public Vector3 Inside(Vector3 head)
        {
            var stop = half - 0.45f;
            return new Vector3(Mathf.Clamp(head.x, -stop, stop), head.y, Mathf.Clamp(head.z, -stop, stop));
        }

        /// A mural is hung as a copy small enough for the wall, and everything else at its own size.
        static Vector2 Size(ArtIndexEntry e)
        {
            var size = new Vector2(e.canvas_w > 0.05f ? e.canvas_w : 0.65f, e.canvas_h > 0.05f ? e.canvas_h : 0.8f);
            return size * Mathf.Min(1f, Widest / size.x, Tallest / size.y);
        }

        ArtScene Signs()
        {
            var signs = new ArtScene
            {
                id = "gallery", elements = new ArtElement[hung.Length],
                viewpoints = new[] { new ArtViewpoint { id = Visit.Joined, title = "Walk from one of Van Gogh's places to the next", position = new[] { Land.x, Land.y, Land.z } } },
            };
            for (var i = 0; i < hung.Length; i++)
            {
                var at = Where(i, out var facing) - facing * Vector3.forward * 0.06f;
                var size = Size(hung[i]);
                signs.elements[i] = new ArtElement { id = hung[i].id, title = "Step into " + hung[i].title, anchor = new[] { at.x, at.y, at.z }, radius = Mathf.Max(size.x, size.y) * 0.5f };
            }
            return signs;
        }

        void Build()
        {
            var middle = new Vector3(0f, High * 0.5f, 0f);
            var m = new ArtMesh();
            void Side(string material, Quaternion facing)
            {
                Vector3 P(float x, float y) => facing * new Vector3(x * half, y, half);
                m.Quad(material, P(-1f, 0f), P(-1f, High), P(1f, High), P(1f, 0f), middle);
                m.Box("wood-dark", facing * new Vector3(0f, 0.06f, half - 0.01f), Turned(new Vector3(half * 2f, 0.12f, 0.02f), facing));
            }
            m.Zone("floor");
            m.Quad("wood-floor", new Vector3(-half, 0f, -half), new Vector3(-half, 0f, half), new Vector3(half, 0f, half), new Vector3(half, 0f, -half), middle);
            m.Zone("ceiling");
            m.Quad("plaster-pale", new Vector3(-half, High, -half), new Vector3(-half, High, half), new Vector3(half, High, half), new Vector3(half, High, -half), middle);
            // One piece for each wall, because a lamp only counts for the few pieces nearest to it.
            for (var wall = 0; wall < 4; wall++)
            {
                m.Zone("wall " + wall);
                Side("plaster-pale", Facing(wall));
            }
            for (var i = 0; i < hung.Length; i++)
            {
                m.Zone("frames " + i / each);
                var at = Where(i, out var facing);
                var size = Size(hung[i]);
                m.Box("gilt", at, Turned(new Vector3(size.x + 0.16f, size.y + 0.16f, 0.05f), facing));
                m.Box("canvas", at, Turned(new Vector3(size.x, size.y, 0.06f), facing));
                var picture = "picture-" + hung[i].id;
                if (ArtMaterials.Find(picture) != null)
                {
                    Vector3 front = at - facing * Vector3.forward * 0.031f, right = facing * Vector3.right * (size.x * 0.5f), up = Vector3.up * (size.y * 0.5f);
                    m.Picture(picture, front - right - up, front - right + up, front + right + up, front + right - up, front - facing * Vector3.forward);
                }
                Words(hung[i], at + facing * new Vector3(size.x * 0.5f + 0.2f, 0f, 0.035f), facing);
            }
            m.Build(Root.transform);
            Lamp("Light in the middle", new Vector3(0f, High - 0.5f, 0f), 4f);
            for (var wall = 0; wall < Walls; wall++) Lamp("Light on a wall", Facing(wall) * new Vector3(0f, High - 0.6f, half - 1.7f), 6f);
        }

        /// The walls stand square to each other, so a turned box is one with its width and depth changed over.
        static Vector3 Turned(Vector3 size, Quaternion facing) => Mathf.Abs((facing * Vector3.right).x) > 0.5f ? size : new Vector3(size.z, size.y, size.x);

        void Lamp(string name, Vector3 at, float strength)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(Root.transform, false);
            light.transform.localPosition = at;
            light.type = LightType.Point;
            light.color = new Color(1f, 0.93f, 0.82f);
            light.intensity = strength;
            light.range = half * 2.2f;
            light.shadows = LightShadows.None;
        }

        void Words(ArtIndexEntry e, Vector3 at, Quaternion facing)
        {
            var go = new GameObject("Label: " + e.title, typeof(RectTransform));
            go.transform.SetParent(Root.transform, false);
            go.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            go.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 2f;
            var rect = (RectTransform)go.transform;
            rect.sizeDelta = new Vector2(760f, 500f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.localScale = Vector3.one * 0.001f;
            rect.SetPositionAndRotation(at, facing);
            var column = go.AddComponent<VerticalLayoutGroup>();
            column.spacing = 14f;
            column.childAlignment = TextAnchor.MiddleLeft;
            column.childControlWidth = column.childControlHeight = column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;
            var year = string.IsNullOrEmpty(e.when) ? "" : ", " + e.when.Substring(0, Mathf.Min(4, e.when.Length));
            foreach (var (words, size) in new[] { (e.title, 56), (e.artist + "\n" + e.place + year, 40) })
                Screen.Line(go.transform, words, size, new Color(0.16f, 0.14f, 0.12f), TextAnchor.MiddleLeft);
        }
    }
}
