using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lucid.Art
{
    /// Geometry for a place, gathered by zone and material and then joined, so a whole street is a few draws.
    /// A zone is a part of the place that its own few lamps light: the renderer gives each mesh only its
    /// nearest lights, so one mesh for the whole square would lose the far lamps.
    /// Every triangle is turned to face the way its corners' normals point, so a builder never has to think
    /// about winding. Texture coordinates are in meters, so a scanned material tiles at its true size.
    public sealed class ArtMesh
    {
        sealed class Part
        {
            public readonly ArtPile<Vector3> at = new ArtPile<Vector3>(), normal = new ArtPile<Vector3>();
            public readonly ArtPile<Vector2> uv = new ArtPile<Vector2>();
            public readonly ArtPile<Vector4> tone = new ArtPile<Vector4>();
            public readonly ArtPile<int> tris = new ArtPile<int>();
            /// The way out at each corner, for the line around a thing. Null when nothing draws one.
            public ArtPile<Vector3> lined;

            public void Free()
            {
                at.Free();
                normal.Free();
                uv.Free();
                tone.Free();
                tris.Free();
                lined?.Free();
            }
        }

        /// What a painted surface also needs to know at each corner: lighter or darker than its material (x),
        /// how much it sways, 0 at a root and 1 at a tip (y), how much it shines by itself (z), and a number
        /// of its own (w). Set it, then add shapes; plain materials ignore it.
        public Vector4 Tone;

        /// The least own light of everything added after it is set: a room indoors, where a painter leaves the shadows out.
        public float Own;

        /// Bends everything added after it is set, so walls lean and roofs sag the way he drew them. It must
        /// give the same answer for the same point, or the corners of a box would come apart.
        public System.Func<Vector3, Vector3> Warp;

        /// Places a bird might sit, noted by whoever built them. Each builder has its own mesh, so builders can work at
        /// the same time and never write to one list.
        public readonly List<Vector3> Perches = new List<Vector3>();

        /// The most corners of triangles in one piece: a larger one takes too long to hand over in one frame.
        const int Most = 3 * 16000;

        sealed class Piece { public string key; public string[] name; public ArtLook look; public bool painted; public Part part; }

        readonly Dictionary<string, Part> parts = new Dictionary<string, Part>();
        List<Piece> ready;
        string zone = "near";

        public void Zone(string name) => zone = name;

        Part For(string material)
        {
            // Asked for every stroke there is, and mostly for the same one again. A name put together each time would be the
            // most thrown away of all.
            if (lastPart != null && ReferenceEquals(zone, lastZone) && ReferenceEquals(material, lastMaterial)) return lastPart;
            if (!found.TryGetValue((zone, material), out var part))
            {
                var key = zone + "|" + material;
                if (!parts.TryGetValue(key, out part)) parts[key] = part = new Part();
                found[(zone, material)] = part;
            }
            lastZone = zone;
            lastMaterial = material;
            return lastPart = part;
        }

        /// The parts by what they are asked for with, so that no name has to be put together to find one.
        readonly Dictionary<(string zone, string material), Part> found = new Dictionary<(string, string), Part>();
        string lastZone, lastMaterial;
        Part lastPart;

        void Forget()
        {
            parts.Clear();
            found.Clear();
            lastPart = null;
        }

        int Vertex(Part p, Vector3 at, Vector3 normal, Vector2 uv) => Vertex(p, at, normal, uv, Tone);

        int Vertex(Part p, Vector3 at, Vector3 normal, Vector2 uv, Vector4 tone)
        {
            p.at.Add(Warp != null ? Warp(at) : at);
            p.normal.Add(normal);
            p.uv.Add(uv);
            p.tone.Add(new Vector4(tone.x, tone.y, Mathf.Max(tone.z, Own), tone.w));
            return p.at.Count - 1;
        }

        [System.ThreadStatic] static Vector3[] ownPoints;
        [System.ThreadStatic] static int[] ownIndex;
        [System.ThreadStatic] static int[] ownRings;

        /// A flat picture, whole: `a` is its lower left corner to whoever looks at it, then upper left, upper right, lower right.
        public void Picture(string material, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 facing)
        {
            var p = For(material);
            var normal = Vector3.Cross(b - a, c - a).normalized;
            if (Vector3.Dot(normal, facing - (a + c) * 0.5f) < 0f) normal = -normal;
            int i = Vertex(p, a, normal, Vector2.zero), j = Vertex(p, b, normal, Vector2.up), k = Vertex(p, c, normal, Vector2.one), l = Vertex(p, d, normal, Vector2.right);
            Tri(p, i, j, k);
            Tri(p, i, k, l);
        }

        /// A sheet over a grid of `across` by `up` steps, for ground, hills, tree crowns and anything else that
        /// curves. `at` gives each point from two numbers that run 0 to 1, `strokes` gives where it lies on the
        /// sheet of brushstrokes in meters (strokes run along the first number), and `toward` says which way is
        /// outside at a point, so the surface faces out. `tone` may be null.
        public void Grid(string material, int across, int up, System.Func<float, float, Vector3> at,
            System.Func<float, float, Vector2> strokes, System.Func<Vector3, Vector3> toward,
            System.Func<float, float, Vector4> tone = null) =>
            Grid(material, across, up, new Told { at = at, strokes = strokes, toward = toward, tone = tone, flat = Tone });

        /// What a sheet is, for one that is laid ten thousand times: as a struct it leaves nothing behind to be swept, where four
        /// functions that remember their numbers leave half a thousand bytes each time.
        public interface ISheet
        {
            Vector3 At(float u, float v);
            Vector2 Strokes(float u, float v);
            Vector3 Toward(Vector3 at);
            Vector4 Tone(float u, float v);
        }

        struct Told : ISheet
        {
            public System.Func<float, float, Vector3> at;
            public System.Func<float, float, Vector2> strokes;
            public System.Func<Vector3, Vector3> toward;
            public System.Func<float, float, Vector4> tone;
            public Vector4 flat;
            public Vector3 At(float u, float v) => at(u, v);
            public Vector2 Strokes(float u, float v) => strokes(u, v);
            public Vector3 Toward(Vector3 p) => toward(p);
            public Vector4 Tone(float u, float v) => tone != null ? tone(u, v) : flat;
        }

        /// The same sheet from a struct. See `ISheet`.
        public void Grid<T>(string material, int across, int up, T sheet) where T : struct, ISheet
        {
            var p = For(material);
            // A place is made of a hundred thousand little sheets. New arrays for each would keep the memory being swept, and
            // a sweep stops every thread, the one that draws among them.
            var row = up + 1;
            if (ownPoints == null || ownPoints.Length < (across + 1) * row)
            {
                ownPoints = new Vector3[Mathf.Max(256, (across + 1) * row)];
                ownIndex = new int[ownPoints.Length];
            }
            var points = ownPoints;
            var index = ownIndex;
            for (var i = 0; i <= across; i++)
            for (var j = 0; j <= up; j++)
                points[i * row + j] = sheet.At((float)i / across, (float)j / up);
            // A sheet that closes on itself, such as a trunk, is one surface where its edges meet: no seam in its light.
            var round = across > 2;
            for (var j = 0; j <= up && round; j++) round = (points[j] - points[across * row + j]).sqrMagnitude < 1e-6f;
            for (var i = 0; i <= across; i++)
            for (var j = 0; j <= up; j++)
            {
                int next = i < across ? i + 1 : round ? 1 : across, last = i > 0 ? i - 1 : round ? across - 1 : 0;
                var a = points[next * row + j] - points[last * row + j];
                var b = points[i * row + Mathf.Min(j + 1, up)] - points[i * row + Mathf.Max(j - 1, 0)];
                var normal = Vector3.Cross(a, b);
                var outside = sheet.Toward(points[i * row + j]);
                // Where the grid closes to a point the two edges lie along each other, or one is nothing: the outside is the
                // answer. That is measured against the edges themselves, since a face is made of cells half a millimeter wide.
                // Unity's own `normalized` gives nothing at all for anything that short.
                normal = normal.sqrMagnitude <= Mathf.Max(1e-5f * a.sqrMagnitude * b.sqrMagnitude, 1e-20f) ? outside.normalized : normal / Mathf.Sqrt(normal.sqrMagnitude);
                if (Vector3.Dot(normal, outside) < 0f) normal = -normal;
                float u = (float)i / across, v = (float)j / up;
                index[i * row + j] = Vertex(p, points[i * row + j], normal, sheet.Strokes(u, v), sheet.Tone(u, v));
            }
            for (var i = 0; i < across; i++)
            for (var j = 0; j < up; j++)
            {
                Tri(p, index[i * row + j], index[(i + 1) * row + j], index[(i + 1) * row + j + 1]);
                Tri(p, index[i * row + j], index[(i + 1) * row + j + 1], index[i * row + j + 1]);
            }
        }

        /// A paving stone: a rounded square set in the ground, worn into a low dome. `turn` is the way it was laid, and
        /// the brush goes straight over it that way. A plain one leaves out the ring of its shoulder, for the edges.
        public void Sett(string material, Vector3 middle, Vector2 half, float high, float turn, float brush, float tone, bool plain)
        {
            const int Round = 8;
            var p = For(material);
            float c = Mathf.Cos(turn), s = Mathf.Sin(turn), bc = Mathf.Cos(brush), bs = Mathf.Sin(brush);
            int Put(float x, float z, float y, float lean, float shade)
            {
                var flat = new Vector3(x * c - z * s, 0f, x * s + z * c);
                var way = flat.sqrMagnitude > 1e-8f ? flat.normalized : Vector3.zero;
                return Vertex(p, middle + flat + Vector3.up * y, (Vector3.up + way * lean).normalized, new Vector2(flat.x * bc + flat.z * bs + middle.x * 3.1f, flat.z * bc - flat.x * bs + middle.z * 2.3f), new Vector4(tone + shade, 0f, 0f, 0f));
            }
            int first = 0, second = 0;
            for (var i = 0; i < Round; i++)
            {
                var a = (i + 0.5f) * Mathf.PI * 2f / Round;
                float x = Mathf.Cos(a), z = Mathf.Sin(a), full = 1f / Mathf.Pow(Mathf.Pow(Mathf.Abs(x), 3.4f) + Mathf.Pow(Mathf.Abs(z), 3.4f), 1f / 3.4f);
                x *= full * half.x;
                z *= full * half.y;
                var at = Put(x, z, 0f, 2.2f, -0.24f);
                if (i == 0) first = at;
                if (plain) continue;
                at = Put(x * 0.78f, z * 0.78f, high * 0.8f, 0.42f, 0f);
                if (i == 0) second = at;
            }
            var top = Put(0f, 0f, high, 0f, 0.04f);
            for (var i = 0; i < Round; i++)
            {
                var n = (i + 1) % Round;
                if (plain) { Tri(p, first + i, first + n, top); continue; }
                int o = first + i * 2, on = first + n * 2, q = second + i * 2, qn = second + n * 2;
                Tri(p, o, on, qn);
                Tri(p, o, qn, q);
                Tri(p, q, qn, top);
            }
        }

        /// Three corners, for a gable or a spire's side. `facing` is any point of view it should be seen from.
        public void Corner(string material, Vector3 a, Vector3 b, Vector3 c, Vector3 facing)
        {
            var p = For(material);
            var normal = Vector3.Cross(b - a, c - a).normalized;
            if (Vector3.Dot(normal, facing - (a + b + c) / 3f) < 0f) normal = -normal;
            Tri(p, Vertex(p, a, normal, Flat(a, normal)), Vertex(p, b, normal, Flat(b, normal)), Vertex(p, c, normal, Flat(c, normal)));
        }

        static void Tri(Part p, int a, int b, int c)
        {
            var face = Vector3.Cross(p.at[b] - p.at[a], p.at[c] - p.at[a]);
            if (face.sqrMagnitude < 1e-14f) return;      // two corners on one point: nothing to draw
            if (Vector3.Dot(face, p.normal[a] + p.normal[b] + p.normal[c]) < 0f) (b, c) = (c, b);
            p.tris.Add(a);
            p.tris.Add(b);
            p.tris.Add(c);
        }

        /// A surface worked out elsewhere, by its corners, for `ArtHide`: only the points that `faces` names are taken.
        public void Skin(string material, List<Vector3> points, List<Vector3> outs, List<int> faces, System.Func<Vector3, Vector2> strokes, System.Func<Vector3, float> shade)
        {
            var p = For(material);
            var mine = new Dictionary<int, int>();
            int Mine(int i)
            {
                if (!mine.TryGetValue(i, out var at)) mine[i] = at = Vertex(p, points[i], outs[i], strokes(points[i]), Tone + new Vector4(shade(points[i]), 0f, 0f, 0f));
                return at;
            }
            for (var i = 0; i < faces.Count; i += 3) Tri(p, Mine(faces[i]), Mine(faces[i + 1]), Mine(faces[i + 2]));
        }

        /// One stroke of a brush laid on something, from `a` over `b` to `c`, where it ends thin.
        public void Stroke(string material, Vector3 a, Vector3 b, Vector3 c, Vector3 side, Vector3 up, float half, Vector2 from, float shade)
        {
            var p = For(material);
            var tone = Tone + new Vector4(shade, 0f, 0f, 0f);
            var far = (c - a).magnitude;
            int Two(Vector3 at, float wide, float q)
            {
                Vertex(p, at - side * wide, up, from + new Vector2(q * far, -wide), tone);
                return Vertex(p, at + side * wide, up, from + new Vector2(q * far, wide), tone);
            }
            int i = Two(a, half * 0.8f, 0f), j = Two(b, half, 0.5f), k = Two(c, half * 0.2f, 1f);
            Tri(p, i - 1, i, j);
            Tri(p, i - 1, j, j - 1);
            Tri(p, j - 1, j, k);
            Tri(p, j - 1, k, k - 1);
        }

        static Vector2 Flat(Vector3 at, Vector3 normal)
        {
            if (Mathf.Abs(normal.y) > 0.7f) return new Vector2(at.x, at.z);
            var along = Vector3.Cross(Vector3.up, normal).normalized;
            return new Vector2(Vector3.Dot(at, along), at.y);
        }

        /// Four corners in order around the face. `facing` is any point of view the face should be seen from.
        public void Quad(string material, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 facing)
        {
            var p = For(material);
            var normal = Vector3.Cross(b - a, c - a).normalized;
            if (Vector3.Dot(normal, facing - (a + c) * 0.5f) < 0f) normal = -normal;
            int i = Vertex(p, a, normal, Flat(a, normal)), j = Vertex(p, b, normal, Flat(b, normal));
            int k = Vertex(p, c, normal, Flat(c, normal)), l = Vertex(p, d, normal, Flat(d, normal));
            Tri(p, i, j, k);
            Tri(p, i, k, l);
        }

        /// A thin thing seen from both sides, such as cloth.
        public void Sheet(string material, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            var normal = Vector3.Cross(b - a, c - a).normalized;
            var middle = (a + c) * 0.5f;
            Quad(material, a, b, c, d, middle + normal);
            Quad(material, a, b, c, d, middle - normal);
        }

        /// A box by its center and full size, turned by `yaw` degrees about the vertical.
        public void Box(string material, Vector3 center, Vector3 size, float yaw = 0f)
        {
            var turn = Quaternion.Euler(0f, yaw, 0f);
            var h = size * 0.5f;
            Vector3 P(float x, float y, float z) => center + turn * new Vector3(x * h.x, y * h.y, z * h.z);
            void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d) => Quad(material, a, b, c, d, (a + c) * 0.5f * 2f - center);
            Face(P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1));
            Face(P(-1, -1, 1), P(-1, 1, 1), P(1, 1, 1), P(1, -1, 1));
            Face(P(-1, -1, -1), P(-1, 1, -1), P(-1, 1, 1), P(-1, -1, 1));
            Face(P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1));
            Face(P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1));
            Face(P(-1, -1, -1), P(-1, -1, 1), P(1, -1, 1), P(1, -1, -1));
        }

        /// A sawn board: a box whose strokes run along its longest side, whichever way it is turned.
        public void Board(string material, Vector3 center, Vector3 size, float yaw = 0f)
        {
            var p = For(material);
            var turn = Quaternion.Euler(0f, yaw, 0f);
            var h = size * 0.5f;
            var longest = size.x >= size.y && size.x >= size.z ? 0 : size.y >= size.z ? 1 : 2;
            // No two boards are cut from the same stretch of the sheet.
            var from = new Vector2(center.x * 3.7f + center.z * 1.9f, center.y * 5.3f + center.x * 0.7f);
            for (var axis = 0; axis < 3; axis++)
                for (var side = -1; side <= 1; side += 2)
                {
                    int one = (axis + 1) % 3, two = (axis + 2) % 3;
                    if (two == longest) (one, two) = (two, one);
                    var out_ = Vector3.zero;
                    out_[axis] = side;
                    int At(int a, int b)
                    {
                        var at = Vector3.zero;
                        at[axis] = side * h[axis]; at[one] = a * h[one]; at[two] = b * h[two];
                        return Vertex(p, center + turn * at, turn * out_, from + new Vector2(at[one], at[two] + 0.31f * axis * side));
                    }
                    int i = At(-1, -1), j = At(-1, 1), k = At(1, 1), l = At(1, -1);
                    Tri(p, i, j, k);
                    Tri(p, i, k, l);
                }
        }

        /// An upright round post or disc, from `foot` up, round to the eye: its side normals follow the curve.
        public void Post(string material, Vector3 foot, float radius, float height, int sides = 14, float topRadius = -1f)
        {
            var p = For(material);
            if (topRadius < 0f) topRadius = radius;
            var around = 2f * Mathf.PI * Mathf.Max(radius, topRadius);
            var low = new int[sides + 1];
            var high = new int[sides + 1];
            for (var i = 0; i <= sides; i++)
            {
                var a = i * 2f * Mathf.PI / sides;
                var out_ = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var u = around * i / sides;
                low[i] = Vertex(p, foot + out_ * radius, out_, new Vector2(u, 0f));
                high[i] = Vertex(p, foot + out_ * topRadius + Vector3.up * height, out_, new Vector2(u, height));
            }
            for (var i = 0; i < sides; i++)
            {
                Tri(p, low[i], high[i], high[i + 1]);
                Tri(p, low[i], high[i + 1], low[i + 1]);
            }
            Cap(p, foot + Vector3.up * height, topRadius, Vector3.up, sides);
            Cap(p, foot, radius, Vector3.down, sides);
        }

        void Cap(Part p, Vector3 center, float radius, Vector3 normal, int sides)
        {
            if (radius <= 0f) return;
            var hub = Vertex(p, center, normal, new Vector2(center.x, center.z));
            var rim = new int[sides];
            for (var i = 0; i < sides; i++)
            {
                var a = i * 2f * Mathf.PI / sides;
                var at = center + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius;
                rim[i] = Vertex(p, at, normal, new Vector2(at.x, at.z));
            }
            for (var i = 0; i < sides; i++) Tri(p, hub, rim[i], rim[(i + 1) % sides]);
        }

        /// A straight bar between two points, for brackets, rails and legs at any angle.
        public void Bar(string material, Vector3 from, Vector3 to, float thickness)
        {
            var along = to - from;
            var length = along.magnitude;
            if (length < 1e-4f) return;
            var turn = Quaternion.FromToRotation(Vector3.up, along / length);
            var h = thickness * 0.5f;
            Vector3 P(float x, float y, float z) => from + turn * new Vector3(x * h, y * length, z * h);
            var center = (from + to) * 0.5f;
            void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d) => Quad(material, a, b, c, d, (a + c) - center);
            Face(P(-1, 0, -1), P(-1, 1, -1), P(1, 1, -1), P(1, 0, -1));
            Face(P(-1, 0, 1), P(-1, 1, 1), P(1, 1, 1), P(1, 0, 1));
            Face(P(-1, 0, -1), P(-1, 1, -1), P(-1, 1, 1), P(-1, 0, 1));
            Face(P(1, 0, -1), P(1, 1, -1), P(1, 1, 1), P(1, 0, 1));
            Face(P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1));
            Face(P(-1, 0, -1), P(-1, 0, 1), P(1, 0, 1), P(1, 0, -1));
        }

        /// A lumpy ball, for a mass of leaves seen in the dark. `inside` turns it to be seen from within, for a sky.
        /// `strokes` is how many meters of the sheet of brushstrokes go around it and from top to bottom; left
        /// out, the whole sheet is wrapped on once, which suits a sky and makes a small thing look fine-grained.
        public void Ball(string material, Vector3 center, Vector3 radii, int seed = 0, float lump = 0f, bool inside = false,
            int rings = 10, int sides = 16, Vector2 strokes = default)
        {
            if (strokes == default) strokes = Vector2.one;
            var p = For(material);
            var row = sides + 1;
            if (ownRings == null || ownRings.Length < (rings + 1) * row) ownRings = new int[Mathf.Max(256, (rings + 1) * row)];
            var grid = ownRings;
            for (var r = 0; r <= rings; r++)
            for (var s = 0; s <= sides; s++)
            {
                var polar = Mathf.PI * r / rings;
                var a = 2f * Mathf.PI * (s % sides) / sides;
                var dir = new Vector3(Mathf.Sin(polar) * Mathf.Cos(a), Mathf.Cos(polar), Mathf.Sin(polar) * Mathf.Sin(a));
                var swell = 1f + lump * (Hash(seed, r == 0 || r == rings ? 0 : s % sides, r) - 0.5f);
                var at = center + Vector3.Scale(dir, radii) * swell;
                grid[r * row + s] = Vertex(p, at, inside ? -dir : dir, new Vector2((float)s / sides * strokes.x, (1f - (float)r / rings) * strokes.y));
            }
            for (var r = 0; r < rings; r++)
            for (var s = 0; s < sides; s++)
            {
                Tri(p, grid[r * row + s], grid[(r + 1) * row + s], grid[(r + 1) * row + s + 1]);
                Tri(p, grid[r * row + s], grid[(r + 1) * row + s + 1], grid[r * row + s + 1]);
            }
        }

        /// A piece of a ball's skin around the way it looks: from one angle off that way to another, each by how far round one is.
        void Shell(string material, Vector3 center, Vector3 look, System.Func<float, float> radius, System.Func<float, float> from, System.Func<float, float> to, int rings, int sides, System.Func<float, float> shade = null)
        {
            var p = For(material);
            var right = Vector3.Cross(Vector3.up, look).normalized;
            var up = Vector3.Cross(look, right);
            var grid = new int[(rings + 1) * (sides + 1)];
            for (var r = 0; r <= rings; r++)
            for (var s = 0; s <= sides; s++)
            {
                var a = 2f * Mathf.PI * (s % sides) / sides;
                var q = (float)r / rings;
                var off = Mathf.Lerp(from(a), to(a), q);
                var dir = look * Mathf.Cos(off) + (right * Mathf.Cos(a) - up * Mathf.Sin(a)) * Mathf.Sin(off);
                grid[r * (sides + 1) + s] = Vertex(p, center + dir * radius(q), dir, new Vector2(0.5f + 0.3f * Mathf.Cos(a) * off, 0.5f + 0.3f * Mathf.Sin(a) * off), Tone + new Vector4(shade != null ? shade(q) : 0f, 0f, 0f, 0f));
            }
            for (var r = 0; r < rings; r++)
            for (var s = 0; s < sides; s++)
            {
                int a = r * (sides + 1) + s, b = a + sides + 1;
                Tri(p, grid[a], grid[b], grid[b + 1]);
                Tri(p, grid[a], grid[b + 1], grid[a + 1]);
            }
        }

        /// How an animal's lids lie on its eye: how far they open to the side and up and down, in angles, how square the pupil is, and
        /// how long the hair is that grows on the lids, against the size of the eye.
        /// How the lids stand around an eye. `open` is measured from its middle to where the skin meets the ball: at 1 there would be no lid at all.
        public struct Lids
        {
            public Vector2 open;
            public float square, hair;
            /// How much lower the upper lid hangs than an open one: 0 wide awake, 0.3 calm.
            public float calm;
            /// A beast's: longer than it is high, so that the color never shows all the way around. A bird's is round.
            public static readonly Lids Beast = new Lids { open = new Vector2(0.86f, 0.68f), square = 2f, hair = 0.55f };
            public static readonly Lids Bird = new Lids { open = new Vector2(0.92f, 0.88f), square = 2f, hair = 0.35f };
        }

        /// An animal's eye: a wet ball that lies in its head, its color darker toward the lids, the pupil, one small light, a thin dark
        /// edge, and lids that swell out of the skin with the animal's own hair on them. `pupil` is how wide and how high it is, in angles.
        public void Eye(ArtHide.EyeAt at, string dark, string color, string light, string lid, Vector2 pupil, Lids? lids = null)
        {
            var on = lids ?? Lids.Beast;
            var skin = at.skin > 0f ? at.skin : 0.55f;
            // The angle at which the skin meets the ball: everything about the eye is measured by it.
            var edge = Mathf.Acos(Mathf.Min(skin, 0.95f));
            on.open *= edge;
            pupil *= edge;
            float Oval(float a, Vector2 size, float square) => Mathf.Pow(Mathf.Pow(Mathf.Abs(Mathf.Cos(a)) / size.x, square) + Mathf.Pow(Mathf.Abs(Mathf.Sin(a)) / size.y, square), -1f / square);
            // The upper lid comes down a little farther than the lower one comes up.
            float Open(float a) => Oval(a, new Vector2(on.open.x, on.open.y * (Mathf.Sin(a) < 0f ? 0.94f - on.calm : 1f)), 2f);
            var r = at.size;
            Shell(dark, at.center, at.look, _ => r, _ => 0f, _ => 1.5f, 5, 18);
            // Darker toward its rim, where the lids' shadow falls on it.
            Shell(color, at.center, at.look, _ => r * 1.008f, _ => 0f, a => Open(a) + 0.03f, 8, 24, q => 0.02f - 0.62f * Mathf.SmoothStep(0f, 1f, (q - 0.40f) / 0.60f));
            // The iris must not show through the pupil. Its faces are flat and lie lower than their corners, so it stands well clear
            // of the iris; and a small one has fewer corners, since `Tri` leaves out a face too fine to matter.
            Shell(dark, at.center, at.look, _ => r * 1.024f, _ => 0f, a => Oval(a, pupil, on.square), 3, r < 0.007f ? 14 : 28);
            // The light of the sky in it, high and a little to the front.
            Shell(light, at.center, (at.look + new Vector3(0f, 0.34f, 0.28f) * edge).normalized, _ => r * 1.034f, _ => 0f, _ => 0.10f * edge * Mathf.Max(1f, 0.0052f / r), 1, 9);
            // The wet edge of the lid, a thin line, heavier above.
            Shell(dark, at.center, at.look, _ => r * 1.020f, a => Open(a) - (Mathf.Sin(a) < 0f ? 0.045f : 0.015f), a => Open(a) + 0.06f, 1, 24);
            Shell(lid, at.center, at.look, q => r * (1.022f + 0.085f * Mathf.Sin(Mathf.Min(1f, q * 5f) * 1.5708f) - 0.30f * Mathf.Max(0f, q - 0.5f)), a => Open(a) + 0.02f, _ => 1.6f, 9, 24, q => -0.22f * Mathf.Max(0f, 1f - q * 4f));
            var right = Vector3.Cross(Vector3.up, at.look).normalized;
            var up = Vector3.Cross(at.look, right);
            // On a very small eye each hair is as broad as the lid: there they begin behind its edge, or they would fray it.
            var clear = r < 0.005f ? 0.16f : 0f;
            // On the lid as long as that stands out of the head, and along the head from there.
            var under = Mathf.Sqrt(Mathf.Max(0f, 1.23f - skin * skin));
            Vector3 On(float a, float along, float over)
            {
                var p = at.center + r * ((right * Mathf.Cos(a) - up * Mathf.Sin(a)) * along + at.look * (along < 1.09f ? Mathf.Max(Mathf.Sqrt(1.21f - along * along), skin) : skin - 0.10f * along * along));
                // Where the head is known, back to its own skin.
                if (at.off != null && along > under) { var far = at.off(p + at.pivot); p -= at.look * Mathf.Clamp(far, -0.6f * r, 0.9f * r); }
                return p + at.look * (r * over);
            }
            for (var ring = 0; ring < 3; ring++)
            for (var k = 0; k < 22; k++)
            {
                float a = 6.2832f * (k + 0.5f * ring + 0.6f * (Hash(k, ring, 61) - 0.5f)) / 22f, near = Mathf.Sin(Open(a) + 0.07f) * 1.07f + 0.17f * ring + clear;
                float longer = on.hair * Mathf.Lerp(0.7f, 1.15f, Hash(k, ring, 62)), bend = (Hash(k, ring, 63) - 0.5f) * 0.35f;
                Vector3 one = On(a, near, 0.035f), two = On(a + bend * 0.5f, near + longer * 0.5f, 0.075f), three = On(a + bend, near + longer, 0.04f);
                var out_ = ((one + three) * 0.5f - at.center).normalized;
                Stroke(lid, one, two, three, Vector3.Cross(out_, (three - one).normalized), out_, r * 0.105f, new Vector2(one.z + Hash(k, ring, 64), one.y), (Hash(k, ring, 65) - 0.55f) * 0.55f);
            }
        }

        /// Half as wide as an eye is open, in angles: where the skin of the head meets the ball.
        static float Edge(ArtHide.EyeAt at) => Mathf.Acos(Mathf.Min(at.skin > 0f ? at.skin : 0.55f, 0.95f));

        /// Where the lids meet when they are shut: low, and at one height all along. On a ball that is a line that arches while the
        /// lid is up and hangs like a smile when it is down. A straight one looks like an angry brow.
        static float Seam(float edge) => -0.42f * edge;

        /// How far a lid turns until all of it is inside the head: the upper one up, the lower one down.
        public static float LidOpen(ArtHide.EyeAt at, bool upper)
        {
            var edge = Edge(at);
            return upper ? -(edge + 0.15f + 0.42f * edge) : edge + 0.15f - 0.42f * edge + 0.06f;
        }

        /// A point on the ball of an eye, `x` to the side and `y` up from the way it looks, in angles. Turning a lid only adds to `y`.
        static Vector3 OnEye(ArtHide.EyeAt at, float r, float x, float y)
        {
            var right = Vector3.Cross(Vector3.up, at.look).normalized;
            var up = Vector3.Cross(at.look, right);
            return at.center + r * (right * Mathf.Sin(x) + (at.look * Mathf.Cos(y) + up * Mathf.Sin(y)) * Mathf.Cos(x));
        }

        /// One lid, as it lies when the eye is shut; `ArtLids` turns it. The lower one goes a little way in under the upper. Fine
        /// enough that its flat faces stay clear of the light in the eye.
        public void Lid(ArtHide.EyeAt at, bool upper, string lid)
        {
            float edge = Edge(at), wide = edge + 0.15f, r = at.size * (upper ? 1.075f : 1.063f);
            Vector2 Lies(float u, float v) => new Vector2(Mathf.Lerp(-wide, wide, u), upper ? Mathf.Lerp(Seam(edge), wide, v) : Mathf.Lerp(-wide, Seam(edge) + 0.06f, v));
            Grid(lid, 16, 8, (u, v) => { var p = Lies(u, v); return OnEye(at, r, p.x, p.y); }, (u, v) => new Vector2(0.5f, 0.5f) + 0.3f * Lies(u, v), p => (p - at.center).normalized);
        }

        /// The dark line along the edge of the upper lid, half sunk into it.
        public void LidLine(ArtHide.EyeAt at, string dark)
        {
            var edge = Edge(at);
            Vector3 Along(int k) => OnEye(at, at.size * 1.060f, 0.88f * edge * (k / 5f - 1f), Seam(edge));
            // Each piece goes a little way into the next, for their ends are open.
            for (var k = 0; k < 10; k++) { Vector3 a = Along(k), b = Along(k + 1), more = (b - a) * 0.12f; Limb(dark, a - more, b + more, at.size * 0.032f, at.size * 0.032f, Vector3.zero, 5); }
        }

        /// A round limb from one point to another that narrows on the way and bows a little. Its ends are open:
        /// they belong inside whatever it joins.
        public void Limb(string material, Vector3 from, Vector3 to, float thick, float thin, Vector3 bow, int sides = 7)
        {
            var along = to - from;
            var length = along.magnitude;
            if (length < 1e-4f) return;
            var turn = Quaternion.FromToRotation(Vector3.up, along / length);
            Vector3 Middle(float v) => Vector3.Lerp(from, to, v) + bow * Mathf.Sin(Mathf.PI * v);
            Grid(material, sides, 4,
                (u, v) => Middle(v) + turn * new Vector3(Mathf.Cos(u * 6.2832f), 0f, Mathf.Sin(u * 6.2832f)) * Mathf.Lerp(thick, thin, v),
                // The strokes run along a limb, as he drew bark.
                (u, v) => new Vector2(v * length + from.x, u * 6.2832f * thick + from.z),
                p => p - Middle(Mathf.Clamp01(Vector3.Dot(p - from, along) / (length * length))));
        }

        /// A body drawn through rings, for a torso or a neck or anything that swells and narrows along its
        /// length. Each ring lies across `axis`: `middles` says where, `radii` how wide (x) and how tall (y).
        /// The surface runs smoothly through them and the strokes run along it.
        public void Loft(string material, Vector3[] middles, Vector2[] radii, Vector3 axis, int sides = 12, int steps = 3)
        {
            var n = middles.Length;
            var wide = new Vector3[n];
            var center = Vector3.zero;
            var length = 0f;
            var most = 0f;
            for (var i = 0; i < n; i++)
            {
                wide[i] = radii[i];
                center += middles[i] / n;
                most = Mathf.Max(most, Mathf.Max(radii[i].x, radii[i].y));
                if (i > 0) length += (middles[i] - middles[i - 1]).magnitude;
            }
            var turn = Quaternion.FromToRotation(Vector3.forward, axis.normalized);
            Grid(material, sides, (n - 1) * steps,
                (u, v) =>
                {
                    var f = v * (n - 1);
                    var r = Through(wide, f);
                    return Through(middles, f) + turn * new Vector3(Mathf.Cos(u * 6.2832f) * Mathf.Max(r.x, 0f), Mathf.Sin(u * 6.2832f) * Mathf.Max(r.y, 0f), 0f);
                },
                (u, v) => new Vector2(v * length, u * 6.2832f * most),
                p =>
                {
                    var best = middles[0];
                    foreach (var middle in middles)
                        if ((p - middle).sqrMagnitude < (p - best).sqrMagnitude) best = middle;
                    var out_ = p - best;
                    out_ -= axis.normalized * Vector3.Dot(out_, axis.normalized) * 0.7f;
                    return out_.sqrMagnitude > 1e-9f ? out_ : p - center;
                });
        }

        /// A tube that follows a line, for a sleeve or a tail: every ring lies square across the way the line goes there, and
        /// is carried along without twisting. `radii` as in Loft, x across and y the other way, where `side` says what across is.
        public void Tube(string material, Vector3[] middles, Vector2[] radii, Vector3 side, int sides = 14, int steps = 4)
        {
            int n = middles.Length, rows = (n - 1) * steps;
            var wide = new Vector3[n];
            for (var i = 0; i < n; i++) wide[i] = radii[i];
            Vector3[] line = new Vector3[rows + 1], across = new Vector3[rows + 1], other = new Vector3[rows + 1];
            float length = 0f, most = 0f;
            for (var i = 0; i <= rows; i++) line[i] = Through(middles, i / (float)steps);
            for (var i = 0; i <= rows; i++)
            {
                var along = (line[Mathf.Min(i + 1, rows)] - line[Mathf.Max(i - 1, 0)]).normalized;
                var from = i == 0 ? side : across[i - 1];
                from -= along * Vector3.Dot(from, along);
                across[i] = from.sqrMagnitude > 1e-8f ? from.normalized : Vector3.Cross(along, Vector3.up).normalized;
                other[i] = Vector3.Cross(along, across[i]);
                if (i > 0) length += (line[i] - line[i - 1]).magnitude;
            }
            for (var i = 0; i < n; i++) most = Mathf.Max(most, Mathf.Max(radii[i].x, radii[i].y));
            Grid(material, sides, rows,
                (u, v) =>
                {
                    var i = Mathf.Clamp(Mathf.RoundToInt(v * rows), 0, rows);
                    var r = Through(wide, i / (float)steps);
                    return line[i] + across[i] * (Mathf.Cos(u * 6.2832f) * Mathf.Max(r.x, 0f)) + other[i] * (Mathf.Sin(u * 6.2832f) * Mathf.Max(r.y, 0f));
                },
                (u, v) => new Vector2(v * length, u * 6.2832f * most),
                p =>
                {
                    var best = line[0];
                    for (var i = 0; i < rows; i++)
                    {
                        var d = line[i + 1] - line[i];
                        var q = line[i] + d * Mathf.Clamp01(Vector3.Dot(p - line[i], d) / Mathf.Max(d.sqrMagnitude, 1e-10f));
                        if ((p - q).sqrMagnitude < (p - best).sqrMagnitude) best = q;
                    }
                    return (p - best).sqrMagnitude > 1e-10f ? p - best : line[rows] - line[0];
                });
        }

        /// A thing turned on a lathe: `profile` is its outline from the bottom up, each point a distance from the
        /// middle (x) and a height (y). `within` turns the surface to be seen from inside, for the hollow of a well.
        public void Turned(string material, Vector3 foot, Vector2[] profile, int sides = 12, bool within = false)
        {
            var most = 0f;
            var length = 0f;
            for (var i = 0; i < profile.Length; i++)
            {
                most = Mathf.Max(most, profile[i].x);
                if (i > 0) length += (profile[i] - profile[i - 1]).magnitude;
            }
            // Each piece of the outline is a surface of its own, so an edge in the outline is an edge in the light.
            for (var k = 0; k + 1 < profile.Length; k++)
            {
                Vector2 a = profile[k], b = profile[k + 1];
                var lean = new Vector2(b.y - a.y, a.x - b.x).normalized * (within ? -1f : 1f);
                Grid(material, sides, 1,
                    (u, v) =>
                    {
                        var r = Mathf.Lerp(a.x, b.x, v);
                        return foot + new Vector3(Mathf.Cos(u * 6.2832f) * r, Mathf.Lerp(a.y, b.y, v), Mathf.Sin(u * 6.2832f) * r);
                    },
                    (u, v) => new Vector2(u * 6.2832f * most + foot.x, Mathf.Lerp(a.y, b.y, v) + foot.z),
                    p =>
                    {
                        var out_ = new Vector3(p.x - foot.x, 0f, p.z - foot.z);
                        out_ = out_.sqrMagnitude > 1e-8f ? out_.normalized : Vector3.zero;
                        return out_ * lean.x + Vector3.up * (lean.y + 1e-4f);
                    });
            }
        }

        /// A smooth curve through the points, `f` counting them from 0.
        public static Vector3 Through(Vector3[] k, float f)
        {
            var i = Mathf.Clamp((int)f, 0, k.Length - 2);
            var t = Mathf.Clamp01(f - i);
            Vector3 a = k[Mathf.Max(i - 1, 0)], b = k[i], c = k[i + 1], d = k[Mathf.Min(i + 2, k.Length - 1)];
            return 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));
        }

        static float Hash(int seed, int a, int b)
        {
            unchecked
            {
                var n = (uint)(seed * 374761393 + a * 668265263 + b * 2147483647);
                n = (n ^ (n >> 13)) * 1274126177u;
                return ((n ^ (n >> 16)) & 0xffff) / 65535f;
            }
        }

        /// How wide a block of a large part is, in meters. Only the blocks a person can see are drawn.
        const float Block = 34f;

        /// Join everything gathered so far into one object per zone and material, under `parent`. A part with much
        /// in it is cut into blocks of land, so that what lies behind the person costs nothing.
        public void Build(Transform parent)
        {
            foreach (var part in Raise(parent))
                if (Solid(part)) part.gameObject.AddComponent<MeshCollider>().sharedMesh = part.sharedMesh;
        }

        /// The same, one piece each time it is asked, for a place that is built while someone is already there. What is
        /// solid is left to the one who asks, since working out a solid shape is slow and can be done on other threads.
        public IEnumerable<MeshFilter> Raise(Transform parent)
        {
            if (ready == null) Prepare();
            foreach (var piece in ready)
            {
                var part = Join(parent, piece.key, piece.name, piece.look, piece.painted, piece.part);
                piece.part.Free();
                yield return part;
            }
            ready = null;
        }

        /// The looks of all that is waiting to be joined.
        public IEnumerable<string> Looks()
        {
            if (ready != null) foreach (var piece in ready) yield return piece.name[1];
        }

        /// Gives back what has not been joined, for a place that is left before it is whole. Harmless at any other time.
        public void Drop()
        {
            foreach (var part in parts.Values) part.Free();
            Forget();
            if (ready != null) foreach (var piece in ready) piece.part.Free();
            ready = null;
        }

        /// Solid to a ray, so a card is never set down inside a wall and a thing behind one is not offered.
        /// The sky, far hills and anything soft enough to walk through (zones named so) are not solid.
        public static bool Solid(MeshFilter part) => Solid(part.name);

        /// The part of the joining that touches nothing of Unity's, so that it can run on any thread.
        public void Prepare()
        {
            ready = new List<Piece>();
            foreach (var pair in parts)
            {
                var p = pair.Value;
                if (p.tris.Count == 0) continue;
                var name = pair.Key.Split('|');
                var look = ArtMaterials.Find(name[1]);
                var painted = look != null && look.paint != null;
                // Only a thing with a line around it needs the way to push that line, and only scans need tangents.
                p.lined = !painted || look.paint.lineWidth > 0f ? Rounded(p) : null;
                if (p.tris.Count < 3 * 12000 || name[0] == "sky")
                {
                    ready.Add(new Piece { key = pair.Key, name = name, look = look, painted = painted, part = p });
                    continue;
                }
                var blocks = new Dictionary<Vector2Int, ArtPile<int>>();
                for (var i = 0; i < p.tris.Count; i += 3)
                {
                    var at = p.at[p.tris[i]];
                    var key = new Vector2Int(Mathf.FloorToInt(at.x / Block), Mathf.FloorToInt(at.z / Block));
                    // Far away the blocks are larger: there is less in each.
                    if (at.x * at.x + at.z * at.z > 260f * 260f) key = new Vector2Int(1000 + Mathf.FloorToInt(at.x / 400f), Mathf.FloorToInt(at.z / 400f));
                    if (!blocks.TryGetValue(key, out var tris)) blocks[key] = tris = new ArtPile<int>();
                    tris.Add(p.tris[i]);
                    tris.Add(p.tris[i + 1]);
                    tris.Add(p.tris[i + 2]);
                }
                // Where each corner of the whole went in the piece being made, and -1 where it is not in it.
                var index = new ArtPile<int>();
                index.Fill(p.at.Count, -1);
                foreach (var whole in blocks.Values)
                {
                    for (var from = 0; from < whole.Count; from += Most)
                    {
                        var to = Mathf.Min(from + Most, whole.Count);
                        var own = new Part { lined = p.lined != null ? new ArtPile<Vector3>() : null };
                        for (var i = from; i < to; i++)
                        {
                            var was = whole[i];
                            var now = index[was];
                            if (now < 0)
                            {
                                index[was] = now = own.at.Count;
                                own.at.Add(p.at[was]);
                                own.normal.Add(p.normal[was]);
                                own.uv.Add(p.uv[was]);
                                own.tone.Add(p.tone[was]);
                                own.lined?.Add(p.lined[was]);
                            }
                            own.tris.Add(now);
                        }
                        for (var i = from; i < to; i++) index[whole[i]] = -1;
                        ready.Add(new Piece { key = pair.Key, name = name, look = look, painted = painted, part = own });
                    }
                    whole.Free();
                }
                index.Free();
                p.Free();
            }
            Forget();
        }

        static MeshFilter Join(Transform parent, string key, string[] name, ArtLook look, bool painted, Part p)
        {
            var mesh = new Mesh { name = key };
            if (p.at.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(p.at.All);
            mesh.SetNormals(p.normal.All);
            mesh.SetUVs(0, p.uv.All);
            mesh.SetUVs(1, p.tone.All);
            if (p.lined != null) mesh.SetUVs(3, p.lined.All);
            mesh.SetIndices(p.tris.All, MeshTopology.Triangles, 0);
            mesh.RecalculateBounds();
            // A sky is drawn around the eye wherever the eye is, so it must never be judged out of view.
            if (name[0] == "sky") mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 100000f);
            // What sways may lean a little out of its block.
            else if (painted && look.paint.sway > 0f) mesh.bounds = new Bounds(mesh.bounds.center, mesh.bounds.size + Vector3.one * (look.paint.sway * 4f));
            if (!painted) mesh.RecalculateTangents();
            var go = new GameObject(name[0] + " " + name[1]);
            go.transform.SetParent(parent, false);
            var shape = go.AddComponent<MeshFilter>();
            shape.sharedMesh = mesh;
            var draw = go.AddComponent<MeshRenderer>();
            draw.sharedMaterial = ArtMaterials.Get(name[1]);
            var flat = look != null && (look.unlit || look.paint != null);
            draw.shadowCastingMode = flat ? ShadowCastingMode.Off : ShadowCastingMode.On;
            draw.receiveShadows = !flat;
            return shape;
        }

        static bool Solid(string zone) => zone != "sky" && !zone.StartsWith("far") && !zone.StartsWith("soft");

        /// For the dark line around a thing: at each corner, the direction halfway between all the faces that
        /// meet there. Pushing a box out along its faces' own directions would open a gap at every edge.
        static ArtPile<Vector3> Rounded(Part p)
        {
            // Corners at one spot find each other through a table of twice as many places: the first to come keeps the sum.
            int count = p.at.Count, places = Mathf.NextPowerOfTwo(count * 2);
            ArtPile<int> table = new ArtPile<int>(), first = new ArtPile<int>();
            ArtPile<Vector3> sums = new ArtPile<Vector3>(), rounded = new ArtPile<Vector3>();
            table.Fill(places, -1);
            Vector3Int Key(Vector3 at) => new Vector3Int(Mathf.RoundToInt(at.x * 500f), Mathf.RoundToInt(at.y * 500f), Mathf.RoundToInt(at.z * 500f));
            for (var i = 0; i < count; i++)
            {
                var key = Key(p.at[i]);
                var place = unchecked((int)(((uint)key.x * 73856093u ^ (uint)key.y * 19349663u ^ (uint)key.z * 83492791u) * 2654435769u >> 7)) & (places - 1);
                while (table[place] >= 0 && Key(p.at[table[place]]) != key) place = (place + 1) & (places - 1);
                if (table[place] < 0) table[place] = i;
                var one = table[place];
                first.Add(one);
                sums.Add(one == i ? p.normal[i] : Vector3.zero);
                if (one != i) sums[one] += p.normal[i];
            }
            for (var i = 0; i < count; i++)
            {
                var sum = sums[first[i]];
                rounded.Add(sum.sqrMagnitude > 1e-6f ? sum.normalized : p.normal[i]);
            }
            table.Free();
            first.Free();
            sums.Free();
            return rounded;
        }
    }
}
