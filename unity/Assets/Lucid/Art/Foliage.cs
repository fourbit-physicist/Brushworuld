using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Art
{
    /// Leaves as single touches of a brush, laid over the round masses of a tree or a bush. Which way they lie is what tells one
    /// tree of his from another: standing out like a brush, hanging, or curling.
    public static class Foliage
    {
        static float Hash(int a, int b, int seed)
        {
            unchecked
            {
                var n = (uint)(a * 374761393 + b * 668265263 + seed * 1442695041);
                n = (n ^ (n >> 13)) * 1274126177u;
                return ((n ^ (n >> 16)) & 0xffffff) / 16777215f;
            }
        }

        public struct Lobe
        {
            public Vector3 at, size;
            public Lobe(Vector3 at, Vector3 size) { this.at = at; this.size = size; }
        }

        /// One paint, and its share of the strokes.
        public struct Touch
        {
            public string look;
            public float share;
            public Touch(string look, float share) { this.look = look; this.share = share; }
        }

        public static string Pick(Touch[] touches, float with)
        {
            foreach (var t in touches) { if (with < t.share) return t.look; with -= t.share; }
            return touches[touches.Length - 1].look;
        }

        /// Some round masses that make up one crown: a ring of them, and one on top.
        public static List<Lobe> Heap(Vector3 middle, Vector3 size, int many, int seed)
        {
            var all = new List<Lobe> { new Lobe(middle, size * 0.72f) };
            for (var k = 0; k < many; k++)
            {
                float a = k * 2.399963f + seed, up = Mathf.Lerp(-0.55f, 0.75f, Hash(k, seed, 1)), r = Mathf.Sqrt(1f - up * up) * 0.58f;
                all.Add(new Lobe(middle + new Vector3(Mathf.Cos(a) * r * size.x, up * 0.62f * size.y, Mathf.Sin(a) * r * size.z), size * Mathf.Lerp(0.34f, 0.50f, Hash(k, seed, 2))));
            }
            return all;
        }

        /// One touch of a crown. There are hundreds of thousands, so it leaves nothing behind.
        struct Leaf : ArtMesh.ISheet
        {
            public Vector3 foot, way, side, out_;
            public float longer, half, bend, away, tone;
            public int turn;
            public Vector3 At(float u, float v) => foot + way * ((u - 0.35f) * longer) + side * ((v - 0.5f) * 2f * half * Mathf.Sin(Mathf.Lerp(0.45f, 2.9f, u)) + bend * u * u) + out_ * (0.012f + away * u * u);
            public Vector2 Strokes(float u, float v) => new Vector2(u * longer * 2f + turn, v * half * 4f);
            public Vector3 Toward(Vector3 at) => out_;
            public Vector4 Tone(float u, float v) => new Vector4(tone, 0f, 0f, 0f);
        }

        /// The dark inside, and strokes over it. `lie` says which way a stroke goes from the way its leaf faces; it is bent by `curl`.
        public static void Crown(ArtMesh m, List<Lobe> lobes, string heart, Touch[] touches, int many, Vector2 lengths, float wide, System.Func<Vector3, Vector3> lie, float lift, float curl, int seed, float inner = 0.93f)
        {
            foreach (var l in lobes) m.Ball(heart, l.at, l.size * inner, seed, 0.2f, false, 7, 11);
            var sum = 0f;
            foreach (var l in lobes) sum += l.size.x * l.size.y;
            many = ArtLevel.Of(many);
            var k = 0;
            foreach (var l in lobes)
            {
                var mine = Mathf.CeilToInt(many * l.size.x * l.size.y / sum);
                for (var i = 0; i < mine; i++, k++)
                {
                    float up = Mathf.Lerp(-0.82f, 1f, (i + 0.5f) / mine), a = i * 2.399963f + seed + l.at.x, r = Mathf.Sqrt(Mathf.Max(0f, 1f - up * up));
                    Vector3 n = new Vector3(Mathf.Cos(a) * r, up, Mathf.Sin(a) * r), p = l.at + Vector3.Scale(n, l.size);
                    // What lies inside another mass is never seen.
                    var hidden = false;
                    foreach (var o in lobes)
                    {
                        if (o.at == l.at) continue;
                        var q = p - o.at;
                        if (new Vector3(q.x / o.size.x, q.y / o.size.y, q.z / o.size.z).sqrMagnitude < 0.72f) { hidden = true; break; }
                    }
                    if (hidden) continue;
                    var out_ = new Vector3(n.x / l.size.x, n.y / l.size.y, n.z / l.size.z).normalized;
                    var way = lie(out_) + new Vector3(Hash(k, seed, 3) - 0.5f, Hash(k, seed, 4) - 0.5f, Hash(k, seed, 5) - 0.5f) * 0.55f;
                    way = Vector3.ProjectOnPlane(way, out_).normalized;
                    if (way.sqrMagnitude < 0.5f) way = Vector3.ProjectOnPlane(Vector3.right, out_).normalized;
                    var side = Vector3.Cross(out_, way);
                    float longer = Mathf.Lerp(lengths.x, lengths.y, Hash(k, seed, 6)), half = wide * Mathf.Lerp(0.35f, 0.65f, Hash(k, seed, 7)), bend = curl * longer * (Hash(k, seed, 8) - 0.5f) * 2f, away = lift * longer * Mathf.Lerp(0.4f, 1f, Hash(k, seed, 9));
                    var tone = (Hash(k, seed, 10) - 0.5f) * 0.4f + 0.14f * up;
                    m.Grid(Pick(touches, Hash(k, seed, 11)), 4, 1, new Leaf { foot = p, way = way, side = side, out_ = out_, longer = longer, half = half, bend = bend, away = away, turn = k, tone = tone });
                }
            }
        }

        /// A flat dab of thick paint on ground of any shape.
        public static void Dab(ArtMesh m, string look, System.Func<float, float, float> ground, float x, float z, Vector2 run, float longer, float wide, float tone, float seed, float thick)
        {
            var side = new Vector2(-run.y, run.x);
            m.Grid(look, 5, 2, (u, v) =>
            {
                var p = new Vector2(x, z) + run * ((u - 0.5f) * longer) + side * ((v - 0.5f) * wide * Mathf.Sin(Mathf.Lerp(0.35f, 2.79f, u)) + 0.04f * longer * Mathf.Sin(u * 3f + seed));
                return new Vector3(p.x, ground(p.x, p.y) + 0.005f + thick * Mathf.Sin(v * Mathf.PI) * Mathf.Sin(Mathf.Lerp(0.3f, 2.84f, u)), p.y);
            }, (u, v) => new Vector2(u * longer + seed % 61, v * wide * 2f), q => Vector3.up, (u, v) => new Vector4(tone, 0f, 0f, 0f));
        }
    }
}
