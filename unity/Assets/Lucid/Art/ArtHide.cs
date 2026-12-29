using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Art
{
    /// The body of an animal, in one skin. Muscle and bone are given as a few round shapes that run into one another, as clay
    /// does under a thumb; one surface is laid over all of them, and then its coat, in short strokes that lie the way hair grows.
    /// Everything is worked out from numbers when the place is built, and it is safe on any thread.
    public sealed class ArtHide
    {
        struct Shape { public Vector3 a, b, size; public Quaternion turn; public float from, to, blend; public bool limb, cut; }

        readonly List<Shape> given = new List<Shape>();
        Shape[] shapes;
        readonly List<Vector3> points = new List<Vector3>(), outs = new List<Vector3>();
        readonly List<int> corners = new List<int>();

        /// A round shape. `blend` is how far it runs into what is there already.
        public ArtHide Ball(Vector3 at, Vector3 size, float blend, Quaternion? turn = null)
        {
            given.Add(new Shape { a = at, size = size, blend = blend, turn = Quaternion.Inverse(turn ?? Quaternion.identity) });
            return this;
        }

        /// A stretch of limb, thick at one end and thinner at the other. `flat` makes it narrower from side to side.
        public ArtHide Limb(Vector3 a, Vector3 b, float from, float to, float blend, float flat = 1f)
        {
            given.Add(new Shape { a = a, b = b, from = from, to = to, blend = blend, size = new Vector3(flat, 1f, 1f), limb = true });
            return this;
        }

        /// The same on the left and on the right.
        public ArtHide Balls(Vector3 at, Vector3 size, float blend) => Ball(at, size, blend).Ball(new Vector3(-at.x, at.y, at.z), size, blend);
        public ArtHide Limbs(Vector3 a, Vector3 b, float from, float to, float blend, float flat = 1f) =>
            Limb(a, b, from, to, blend, flat).Limb(new Vector3(-a.x, a.y, a.z), new Vector3(-b.x, b.y, b.z), from, to, blend, flat);

        /// A hollow: a nostril, the socket of an eye, the line of a mouth. It takes from what was added before it.
        public ArtHide Cut(Vector3 at, Vector3 size, float blend, Quaternion? turn = null)
        {
            given.Add(new Shape { a = at, size = size, blend = blend, turn = turn != null ? Quaternion.Inverse(turn.Value) : Quaternion.identity, cut = true });
            return this;
        }

        /// How far a point is outside the skin, or, below nothing, inside it.
        float Off(Vector3 p)
        {
            var d = 1e3f;
            for (var i = 0; i < shapes.Length; i++)
            {
                ref var s = ref shapes[i];
                float one;
                if (s.limb)
                {
                    var line = s.b - s.a;
                    var h = Mathf.Clamp01(Vector3.Dot(p - s.a, line) / line.sqrMagnitude);
                    var off = p - s.a - line * h;
                    off.x /= s.size.x;
                    one = (off.magnitude - (s.from + (s.to - s.from) * h)) * Mathf.Min(1f, s.size.x);
                }
                else
                {
                    var q = s.turn * (p - s.a);
                    var near = new Vector3(q.x / s.size.x, q.y / s.size.y, q.z / s.size.z);
                    var steep = new Vector3(near.x / s.size.x, near.y / s.size.y, near.z / s.size.z).magnitude;
                    var k = near.magnitude;
                    one = steep < 1e-5f ? -Mathf.Min(s.size.x, Mathf.Min(s.size.y, s.size.z)) : k * (k - 1f) / steep;
                }
                if (s.cut)
                {
                    var h = Mathf.Clamp01(0.5f - 0.5f * (d + one) / s.blend);
                    d = Mathf.Lerp(d, -one, h) + s.blend * h * (1f - h);
                }
                else if (one < d + s.blend)
                {
                    var h = Mathf.Clamp01(0.5f + 0.5f * (d - one) / s.blend);
                    d = Mathf.Lerp(d, one, h) - s.blend * h * (1f - h);
                }
            }
            return d;
        }

        Vector3 Steep(Vector3 p, float e)
        {
            var g = new Vector3(Off(p + new Vector3(e, 0f, 0f)) - Off(p - new Vector3(e, 0f, 0f)),
                Off(p + new Vector3(0f, e, 0f)) - Off(p - new Vector3(0f, e, 0f)),
                Off(p + new Vector3(0f, 0f, e)) - Off(p - new Vector3(0f, 0f, e)));
            return g / (2f * e);
        }

        /// Where an eye sits: the middle of its ball, the way it looks, and how large it is.
        public struct EyeAt
        {
            public Vector3 center, look;
            /// `skin`: how far from its middle the head's own skin lies, against its size.
            public float size, skin;
            /// How far a point is from the head's skin, where the head is known. `pivot` is where this one is seen from.
            public System.Func<Vector3, float> off;
            public Vector3 pivot;
            public EyeAt Other => new EyeAt { center = new Vector3(-center.x, center.y, center.z), look = new Vector3(-look.x, look.y, look.z), size = size, skin = skin, off = off, pivot = pivot };
            /// The same as seen from a pivot, for eyes that close or turn by themselves.
            public EyeAt From(Vector3 pivot) => new EyeAt { center = center - pivot, look = look, size = size, skin = skin, off = off, pivot = this.pivot + pivot };
        }

        readonly List<EyeAt> eyesAt = new List<EyeAt>();

        /// Places for a pair of eyes, on the right and on the left. From a point inside the head it goes the way they look until it
        /// comes out of the skin, so an eye can be neither buried nor stuck on: `out_` of its ball stands out. No hair grows over it.
        /// `size` is about half as wide as the eye looks. The ball is larger and lies deep, as a real one does, so it shows a shallow curve and not a bead.
        public EyeAt Eyes(Vector3 inside, Vector3 look, float size, float out_ = 0.30f)
        {
            shapes = given.ToArray();
            look.Normalize();
            size *= 1.25f;
            var at = inside;
            for (var i = 0; i < 400 && Off(at) < 0f; i++) at += look * Mathf.Max(0.0002f, -Off(at) * 0.5f);
            var one = new EyeAt { center = at - look * (size * (1f - out_)), look = look, size = size, skin = 1f - out_, off = Off };
            eyesAt.Add(one);
            eyesAt.Add(one.Other);
            return one;
        }

        /// Whether hair from here to there would lie over an eye.
        bool Over(Vector3 a, Vector3 b)
        {
            foreach (var one in eyesAt)
            {
                var line = b - a;
                var near = a + line * Mathf.Clamp01(Vector3.Dot(one.center - a, line) / Mathf.Max(line.sqrMagnitude, 1e-9f));
                if ((near - one.center).magnitude < one.size * 1.12f) return true;
            }
            return false;
        }

        /// The skin, in steps of `cell` meters. `look` says which paint is where, and `shade` how much lighter or darker.
        public ArtHide Skin(ArtMesh m, float cell, System.Func<Vector3, string> look, System.Func<Vector3, float> shade = null)
        {
            if (ArtLevel.Light) cell *= 1.35f;
            shapes = given.ToArray();
            Vector3 lo = Vector3.one * 1e3f, hi = -lo;
            foreach (var s in shapes)
            {
                if (s.cut) continue;
                var r = s.limb ? Vector3.one * Mathf.Max(s.from, s.to) : Vector3.one * Mathf.Max(s.size.x, Mathf.Max(s.size.y, s.size.z));
                if (!s.limb && s.turn == Quaternion.identity) r = s.size;
                lo = Vector3.Min(lo, Vector3.Min(s.a, s.limb ? s.b : s.a) - r);
                hi = Vector3.Max(hi, Vector3.Max(s.a, s.limb ? s.b : s.a) + r);
            }
            lo -= Vector3.one * (cell * 2.6f);
            hi += Vector3.one * (cell * 2.6f);
            int nx = Mathf.CeilToInt((hi.x - lo.x) / cell) + 1, ny = Mathf.CeilToInt((hi.y - lo.y) / cell) + 1, nz = Mathf.CeilToInt((hi.z - lo.z) / cell) + 1;
            int At(int x, int y, int z) => (x * ny + y) * nz + z;
            var off = new float[nx * ny * nz];
            for (var x = 0; x < nx; x++)
            for (var y = 0; y < ny; y++)
            for (var z = 0; z < nz; z++)
            {
                var d = off[At(x, y, z)] = Off(lo + new Vector3(x, y, z) * cell);
                // Far from the skin the next few need no answer of their own: they are as far, less the way there.
                for (var skip = Mathf.Min((int)(Mathf.Abs(d) / cell * 0.5f) - 2, nz - 1 - z); skip > 0; skip--) off[At(x, y, ++z)] = d;
            }
            // One point in every box the skin goes through, in the middle of where it crosses the edges, and then onto the skin itself.
            var own = new int[off.Length];
            for (var x = 0; x < nx - 1; x++)
            for (var y = 0; y < ny - 1; y++)
            for (var z = 0; z < nz - 1; z++)
            {
                own[At(x, y, z)] = -1;
                Vector3 sum = Vector3.zero;
                var many = 0;
                for (var e = 0; e < 12; e++)
                {
                    int axis = e / 4, u = e & 1, v = e >> 1 & 1;
                    int ax = axis == 0 ? 0 : u, ay = axis == 1 ? 0 : axis == 0 ? u : v, az = axis == 2 ? 0 : v;
                    float a = off[At(x + ax, y + ay, z + az)], b = off[At(x + ax + (axis == 0 ? 1 : 0), y + ay + (axis == 1 ? 1 : 0), z + az + (axis == 2 ? 1 : 0))];
                    if (a < 0f == b < 0f) continue;
                    var one = new Vector3(ax, ay, az);
                    one[axis] += a / (a - b);
                    sum += one;
                    many++;
                }
                if (many == 0) continue;
                var p = lo + (new Vector3(x, y, z) + sum / many) * cell;
                for (var k = 0; k < 2; k++)
                {
                    var g = Steep(p, cell * 0.3f);
                    p -= Vector3.ClampMagnitude(g * (Off(p) / Mathf.Max(g.sqrMagnitude, 0.05f)), cell * 0.5f);
                }
                own[At(x, y, z)] = points.Count;
                points.Add(p);
                outs.Add(Steep(p, cell * 0.4f).normalized);
            }
            for (var x = 1; x < nx - 1; x++)
            for (var y = 1; y < ny - 1; y++)
            for (var z = 1; z < nz - 1; z++)
            {
                var a = off[At(x, y, z)] < 0f;
                if (a != off[At(x + 1, y, z)] < 0f) Four(own[At(x, y - 1, z - 1)], own[At(x, y, z - 1)], own[At(x, y, z)], own[At(x, y - 1, z)]);
                if (a != off[At(x, y + 1, z)] < 0f) Four(own[At(x - 1, y, z - 1)], own[At(x, y, z - 1)], own[At(x, y, z)], own[At(x - 1, y, z)]);
                if (a != off[At(x, y, z + 1)] < 0f) Four(own[At(x - 1, y - 1, z)], own[At(x, y - 1, z)], own[At(x, y, z)], own[At(x - 1, y, z)]);
            }
            // One heap of corners to each paint.
            var heaps = new Dictionary<string, List<int>>();
            for (var i = 0; i < corners.Count; i += 3)
            {
                var name = look((points[corners[i]] + points[corners[i + 1]] + points[corners[i + 2]]) / 3f);
                if (!heaps.TryGetValue(name, out var heap)) heaps[name] = heap = new List<int>();
                heap.Add(corners[i]);
                heap.Add(corners[i + 1]);
                heap.Add(corners[i + 2]);
            }
            foreach (var heap in heaps) m.Skin(heap.Key, points, outs, heap.Value, p => new Vector2(p.z, p.y + Mathf.Abs(p.x)), p => -0.08f + (shade != null ? shade(p) : 0f));
            return this;
        }

        void Four(int a, int b, int c, int d)
        {
            if (a < 0 || b < 0 || c < 0 || d < 0) return;
            corners.AddRange(new[] { a, b, c, a, c, d });
        }

        /// Its coat: so many strokes, all over it alike. `lie` says which way the hair grows at a point; it is laid along the skin. Where `look` gives nothing, the skin is bare.
        public ArtHide Fur(ArtMesh m, int strokes, float longest, float wide, int seed, System.Func<Vector3, string> look, System.Func<Vector3, Vector3> lie, System.Func<Vector3, float> shade = null, float lift = 0.12f)
        {
            var sums = new float[corners.Count / 3];
            var all = 0f;
            for (var i = 0; i < sums.Length; i++)
                sums[i] = all += Vector3.Cross(points[corners[i * 3 + 1]] - points[corners[i * 3]], points[corners[i * 3 + 2]] - points[corners[i * 3]]).magnitude;
            var chance = new System.Random(seed * 7919 + 17);
            float Any() => (float)chance.NextDouble();
            for (var k = 0; k < ArtLevel.Of(strokes); k++)
            {
                var i = System.Array.BinarySearch(sums, Any() * all);
                i = Mathf.Min(i < 0 ? ~i : i, sums.Length - 1) * 3;
                float u = Any(), v = Any();
                if (u + v > 1f) (u, v) = (1f - u, 1f - v);
                var at = points[corners[i]] * (1f - u - v) + points[corners[i + 1]] * u + points[corners[i + 2]] * v;
                var name = look(at);
                if (name == null) continue;
                var up = (outs[corners[i]] * (1f - u - v) + outs[corners[i + 1]] * u + outs[corners[i + 2]] * v).normalized;
                var way = Vector3.ProjectOnPlane(lie(at), up);
                if (way.sqrMagnitude < 1e-4f) way = Vector3.ProjectOnPlane(new Vector3(0.3f, -1f, -0.2f), up);
                way.Normalize();
                var side = Vector3.Cross(up, way);
                way = (way + side * ((Any() - 0.5f) * 0.5f)).normalized;
                side = Vector3.Cross(up, way);
                float longer = longest * Mathf.Lerp(0.5f, 1f, Any()), broad = wide * Mathf.Lerp(0.7f, 1.2f, Any()) * 0.5f;
                if (eyesAt.Count > 0 && Over(at, at + way * longer)) continue;
                // Its middle and its tip come back to the skin, and stand off it a very little.
                Vector3 On(float q)
                {
                    var p = at + way * (longer * q);
                    return p + up * (Mathf.Clamp(-Off(p), -longer * 0.6f, longer * 0.3f) + longer * lift * (0.12f + q));
                }
                m.Stroke(name, On(0f), On(0.5f), On(1f), side, up, broad, new Vector2(at.z + 3f * Any(), at.y + Any()), (Any() - 0.45f) * 0.42f + (shade != null ? shade(at) : 0f));
            }
            return this;
        }
    }
}
