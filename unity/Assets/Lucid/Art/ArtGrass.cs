using System.Collections.Generic;
using Tasks = System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lucid.Art
{
    /// Long grass that lies the way wind and rain have combed it: strap leaves, thousands to every square meter, that lean on
    /// one another in waves and turn from one wave into the next.
    ///
    /// Only what is around the person exists. A map of the land says how high it is at each spot, how long the grass grows there
    /// and which way it lies; a few patches of blades are laid out around whoever walks, and the shader bends every blade to that
    /// map. Farther off there are fewer blades and broader ones, as many as the eye can tell apart. So a hill may be as large as it likes.
    public sealed class ArtGrass
    {
        /// What grows at a spot. `tall` is the length of a blade in meters, none at 0; `lie` is the way it lies, and how flat by its length.
        /// `less` is the share of the blades that are not needed there, because something taller stands over them.
        public struct Spot { public float height, tall, less; public Vector2 lie; }

        /// Dark between the tufts, a blade in shade, in light, the yellow ones, and the shine along those that lie toward the light.
        /// `meet`, if given, is what the ground gives back of the light where the grass ends (linear, and its alpha how far the blades
        /// go over into it): far ones become the ground's color, so that no line is seen there.
        public struct Colors { public string deep, leaf, light, dry, shine; public Vector4 meet; }

        const float Tile = 1.5f;
        const int Blades = 2200;
        /// The patches: how many of the near ones to a side, the share of blades they keep, how many cells to a blade, and how near they come.
        static readonly (int side, float keep, int rows, float from)[] Rings = { (1, 1f, 6, 0f), (2, 0.42f, 4, 5f), (4, 0.115f, 3, 14f) };
        /// The shader leaves out more blades with every meter, but the card has worked on each of them by then. So every patch is there
        /// with fewer of its blades too, and the smallest one that still has all that will be seen is drawn.
        static readonly float[] Cuts = { 1f, 0.75f, 0.55f, 0.4f, 0.28f, 0.2f };
        /// The person may have gone this far, and an eye is this much beside the head, before the patches are laid out again.
        const float Slack = 0.4f;
        static float Reach => ArtLevel.Light ? 18f : 44f;

        static readonly int MapId = Shader.PropertyToID("_GrassMap"), OverId = Shader.PropertyToID("_GrassOver"), ToId = Shader.PropertyToID("_GrassTo"), FromId = Shader.PropertyToID("_GrassFrom"),
            PaintId = Shader.PropertyToID("_GrassPaint"), HandId = Shader.PropertyToID("_GrassHand"), TuneId = Shader.PropertyToID("_GrassTune"), MeetId = Shader.PropertyToID("_GrassMeet");

        readonly Rect over;
        readonly float step;
        readonly int wide, high;
        readonly float[] spots;
        /// For each size of patch, by where one may lie: how low and high its land is, and the largest share of blades needed anywhere on
        /// it. A patch on which nothing grows is not there.
        readonly Dictionary<Vector2Int, Vector3>[] cells = { new Dictionary<Vector2Int, Vector3>(), new Dictionary<Vector2Int, Vector3>(), new Dictionary<Vector2Int, Vector3>() };
        readonly float[] needed;
        float much = 1f;
        Texture2D map;
        Transform root;
        Material look;
        /// The three patches are the same wherever grass grows, so every field there is shares them. The last one to leave takes them along.
        static readonly Mesh[] patches = new Mesh[Rings.Length * Cuts.Length];
        static readonly int[] sown = new int[Rings.Length * Cuts.Length];
        static int holders;
        bool holds;
        /// Their points, worked out once and away from the picture: it is thirty thousand blades.
        static readonly System.Lazy<(Vector3[] points, Vector2[] shape, Vector4[] own, int[] faces)>[] raw = System.Array.ConvertAll(Rings,
            ring => new System.Lazy<(Vector3[], Vector2[], Vector4[], int[])>(() => Sown(ring.side, ring.keep, ring.rows)));
        readonly List<(MeshRenderer draw, MeshFilter shape)> pool = new List<(MeshRenderer, MeshFilter)>();
        readonly Vector4[] hands = new Vector4[2];
        Vector2 laidFrom = new Vector2(float.MaxValue, 0f);
        int used;
        volatile bool gone;

        public ArtGrass(Rect over, float step = 0.3f)
        {
            this.over = over;
            this.step = step;
            wide = Mathf.CeilToInt(over.width / step) + 1;
            high = Mathf.CeilToInt(over.height / step) + 1;
            spots = new float[wide * high * 4];
            needed = new float[wide * high];
        }

        /// Asks about every spot of the land. It touches nothing of Unity's, so it may run on any thread.
        public void Map(System.Func<float, float, Spot> at, Tasks.ParallelOptions some = null)
        {
            Tasks.Parallel.For(0, high, some ?? new Tasks.ParallelOptions(), (r, all) =>
            {
                if (gone) { all.Stop(); return; }
                for (var c = 0; c < wide; c++)
                {
                    var s = at(over.x + c * step, over.y + r * step);
                    var i = (r * wide + c) * 4;
                    spots[i] = s.height;
                    spots[i + 1] = s.tall;
                    spots[i + 2] = s.lie.x;
                    spots[i + 3] = s.lie.y;
                    needed[r * wide + c] = 1f - s.less;
                }
            });
            if (gone) return;
            foreach (var one in raw) _ = one.Value;
            // The smallest patches first. A blade's numbers are blended from the spots around it, so a spot counts one step beyond its own patch too.
            // Past the edge of the map its last spots go on, to the end of the largest patch and no farther. The small ones end there as well,
            // or the grass out there would go away as somebody comes near.
            var large = Rings[2].side;
            int Begin(float from) => Mathf.FloorToInt(from / (Tile * large)) * large;
            int left = Begin(over.x), low = Begin(over.y), across = Begin(over.x + (wide - 1) * step) + large - left, up = Begin(over.y + (high - 1) * step) + large - low;
            var there = new Vector3[across * up];
            for (var r = 0; r < high; r++)
            for (var c = 0; c < wide; c++)
            {
                var i = (r * wide + c) * 4;
                if (spots[i + 1] <= 0.01f) continue;
                float x = over.x + c * step, z = over.y + r * step, h = spots[i], need = needed[r * wide + c];
                int a0 = c == 0 ? 0 : Mathf.Max(0, Mathf.FloorToInt((x - step) / Tile) - left), a1 = c == wide - 1 ? across - 1 : Mathf.Min(across - 1, Mathf.FloorToInt((x + step) / Tile) - left);
                int b0 = r == 0 ? 0 : Mathf.Max(0, Mathf.FloorToInt((z - step) / Tile) - low), b1 = r == high - 1 ? up - 1 : Mathf.Min(up - 1, Mathf.FloorToInt((z + step) / Tile) - low);
                for (var a = a0; a <= a1; a++)
                for (var b = b0; b <= b1; b++)
                {
                    var was = there[b * across + a];
                    there[b * across + a] = was.z > 0f ? new Vector3(Mathf.Min(was.x, h), Mathf.Max(was.y, h), Mathf.Max(was.z, need)) : new Vector3(h, h, need);
                }
            }
            for (var b = 0; b < up; b++)
            for (var a = 0; a < across; a++)
            {
                var one = there[b * across + a];
                if (one.z <= 0f) continue;
                for (var k = 0; k < Rings.Length; k++)
                {
                    var cell = new Vector2Int(Mathf.FloorToInt((a + left) / (float)Rings[k].side), Mathf.FloorToInt((b + low) / (float)Rings[k].side));
                    cells[k][cell] = cells[k].TryGetValue(cell, out var was) ? new Vector3(Mathf.Min(was.x, one.x), Mathf.Max(was.y, one.y), Mathf.Max(was.z, one.z)) : one;
                }
            }
        }

        /// The way grass lies on open land: around slow whirls and quick ones, and downhill where the land is steep.
        public static Vector2 Combed(float x, float z, Vector2 downhill, int seed)
        {
            // Along the lines of an unseen hilly sheet: such lines never cross and never end.
            const float e = 0.12f;
            float Sheet(float a, float b)
            {
                float u = 0.83f * a + 0.56f * b, v = 0.83f * b - 0.56f * a;
                return 6.0f * Soft(a * 0.105f, b * 0.105f, seed) + 2.1f * Soft(u * 0.29f, v * 0.29f, seed + 1) + 0.42f * Soft(v * 0.83f, u * 0.83f, seed + 2);
            }
            var along = new Vector2(Sheet(x, z + e) - Sheet(x, z - e), Sheet(x - e, z) - Sheet(x + e, z)) / (2f * e) + downhill * 1.6f;
            var much = along.magnitude;
            return much < 1e-4f ? Vector2.right * 0.2f : along / much * Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(much * 1.8f));
        }

        static float Soft(float x, float z, int seed)
        {
            int xi = Mathf.FloorToInt(x), zi = Mathf.FloorToInt(z);
            float fx = x - xi, fz = z - zi;
            // The fifth power, so that the lines run on smoothly from one cell to the next.
            fx = fx * fx * fx * (fx * (fx * 6f - 15f) + 10f);
            fz = fz * fz * fz * (fz * (fz * 6f - 15f) + 10f);
            return Mathf.Lerp(Mathf.Lerp(Hash(xi, zi, seed), Hash(xi + 1, zi, seed), fx), Mathf.Lerp(Hash(xi, zi + 1, seed), Hash(xi + 1, zi + 1, seed), fx), fz);
        }

        static float Hash(int a, int b, int seed)
        {
            unchecked
            {
                var n = (uint)(a * 374761393 + b * 668265263 + seed * 1442695041);
                n = (n ^ (n >> 13)) * 1274126177u;
                return ((n ^ (n >> 16)) & 0xffffff) / 16777215f;
            }
        }

        /// Puts it into the place, after `Map` is done. As `wheat` it is stalks with an ear on each, and only some of them have a leaf.
        public IEnumerable<string> Raise(Transform under, string material, Colors colors, bool wheat = false)
        {
            root = under;
            // A material of its own: two kinds may grow in one place, and two places may stand in one world.
            look = new Material(ArtMaterials.Get(material));
            map = new Texture2D(wide, high, TextureFormat.RGBAFloat, false, true) { name = "grass", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            map.SetPixelData(spots, 0);
            map.Apply(false, true);
            yield return "grass map";
            if (!holds) holders++;
            holds = true;
            for (var i = 0; i < patches.Length; i++)
            {
                if (patches[i] != null) continue;
                patches[i] = ArtRig.Share(Patch(i / Cuts.Length, i % Cuts.Length));
                yield return "grass";
            }
            look.SetTexture(MapId, map);
            look.SetVector(OverId, new Vector4(over.x, over.y, 1f / step, wheat ? 1f : 0f));
            var paint = new Vector4[5];
            var hex = new[] { colors.deep, colors.leaf, colors.light, colors.dry, colors.shine };
            for (var i = 0; i < 5; i++) paint[i] = ArtMaterials.Hex(hex[i]).linear;
            look.SetVectorArray(PaintId, paint);
            look.SetVector(MeetId, colors.meet);
            much = (ArtLevel.Light ? 0.45f : 1f) * (wheat ? 0.6f : 1f);
            look.SetVector(TuneId, new Vector4(wide, high, Reach, much));
        }

        /// A square of blades. The same blades come first in every patch, so that one far off is one of those that are there up close, and
        /// those that stay the longest come first in it, so that its beginning is the same patch with fewer blades.
        static (Vector3[], Vector2[], Vector4[], int[]) Sown(int side, float keep, int rows)
        {
            int each = Mathf.CeilToInt(Blades * keep), many = each * side * side, corners = rows * 2 + 1;
            var points = new Vector3[many * corners];
            var shape = new Vector2[many * corners];
            var own = new Vector4[many * corners];
            var faces = new int[many * (rows * 2 - 1) * 3];
            int p = 0, f = 0;
            for (var i = 0; i < each; i++)
                for (var a = 0; a < side; a++)
                for (var b = 0; b < side; b++)
                {
                    // Spread evenly, however few of them there are.
                    float x = Mathf.Repeat(0.5f + i * 0.7548777f, 1f), z = Mathf.Repeat(0.5f + i * 0.5698403f, 1f);
                    x = Mathf.Repeat(x + 0.018f * (Hash(i, 1, 5) - 0.5f), 1f);
                    z = Mathf.Repeat(z + 0.018f * (Hash(i, 2, 5) - 0.5f), 1f);
                    var foot = new Vector3((a + x) * Tile, 0f, (b + z) * Tile);
                    var mine = new Vector4((i + 0.5f) / Blades, Hash(i, 3, 5), Hash(i, 4, 5), Hash(i, 5, 5));
                    for (var r = 0; r < rows; r++)
                    {
                        // Closer together where a blade bends most.
                        var v = (float)r / rows;
                        for (var s = -1; s <= 1; s += 2)
                        {
                            points[p] = foot;
                            shape[p] = new Vector2(s, v);
                            own[p] = mine;
                            p++;
                        }
                        if (r == 0) continue;
                        var q = p - 4;
                        faces[f++] = q; faces[f++] = q + 2; faces[f++] = q + 1;
                        faces[f++] = q + 1; faces[f++] = q + 2; faces[f++] = q + 3;
                    }
                    points[p] = foot;
                    shape[p] = new Vector2(0f, 1f);
                    own[p] = mine;
                    faces[f++] = p - 2; faces[f++] = p; faces[f++] = p - 1;
                    p++;
                }
            return (points, shape, own, faces);
        }

        static int Each(int ring, int cut) => Mathf.CeilToInt(Mathf.CeilToInt(Blades * Rings[ring].keep) * Cuts[cut]);

        static Mesh Patch(int ring, int cut)
        {
            var (points, shape, own, faces) = raw[ring].Value;
            var side = Rings[ring].side;
            int many = sown[ring * Cuts.Length + cut] = Each(ring, cut) * side * side, corners = many * (Rings[ring].rows * 2 + 1);
            var mesh = new Mesh { name = "grass", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(points, 0, corners);
            mesh.SetUVs(0, shape, 0, corners);
            mesh.SetUVs(1, own, 0, corners);
            mesh.SetTriangles(faces, 0, many * (Rings[ring].rows * 2 - 1) * 3, 0, false);
            mesh.bounds = new Bounds(new Vector3(side * Tile * 0.5f, 0f, side * Tile * 0.5f), new Vector3(side * Tile + 1f, 2f, side * Tile + 1f));
            mesh.UploadMeshData(true);
            return mesh;
        }

        /// The first grass ever drawn makes the graphics card stop to make its program, for a third of a second. One blade of no size,
        /// drawn by the same eye while it is closed, has that done unseen. Give it back to `Met` once a picture has been drawn.
        public static GameObject Meet(Transform under, string material)
        {
            var one = new GameObject("first blade");
            one.transform.SetParent(under, false);
            // The same kinds of numbers for each point as in `Patch`, since the program is made for those.
            var mesh = new Mesh { name = "first blade", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(new Vector3[3]);
            mesh.SetUVs(0, new Vector2[3]);
            mesh.SetUVs(1, new Vector4[3]);
            mesh.SetTriangles(new[] { 0, 1, 2 }, 0, false);
            one.AddComponent<MeshFilter>().sharedMesh = mesh;
            var draw = Drawn(one, new Material(ArtMaterials.Get(material)));
            // Wherever the eye looks.
            draw.localBounds = new Bounds(Vector3.zero, Vector3.one * 20000f);
            return one;
        }

        public static void Met(GameObject one)
        {
            if (one == null) return;
            Off(one.GetComponent<MeshFilter>().sharedMesh);
            Off(one.GetComponent<MeshRenderer>().sharedMaterial);
            Off(one);
        }

        static MeshRenderer Drawn(GameObject on, Material with)
        {
            var made = on.AddComponent<MeshRenderer>();
            made.sharedMaterial = with;
            made.shadowCastingMode = ShadowCastingMode.Off;
            made.receiveShadows = false;
            made.lightProbeUsage = LightProbeUsage.Off;
            made.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return made;
        }

        /// `head` is in the place's own meters.
        public void Tick(ArtContext ctx, Vector3 head)
        {
            if (root == null || map == null) return;
            look.SetMatrix(ToId, root.worldToLocalMatrix);
            look.SetMatrix(FromId, root.localToWorldMatrix);
            for (var i = 0; i < 2; i++)
            {
                var hand = i == 0 ? ctx.left : ctx.right;
                hands[i] = hand.tracked ? new Vector4(hand.position.x, hand.position.y, hand.position.z, 0.17f) : new Vector4(0f, -9999f, 0f, 0.01f);
            }
            look.SetVectorArray(HandId, hands);
            var from = new Vector2(head.x, head.z);
            if ((from - laidFrom).sqrMagnitude < 0.09f) return;
            laidFrom = from;
            used = 0;
            var Big = Tile * Rings[2].side;
            var far = Mathf.CeilToInt(Reach / Big);
            int cx = Mathf.FloorToInt(head.x / Big), cz = Mathf.FloorToInt(head.z / Big);
            for (var x = cx - far; x <= cx + far; x++)
            for (var z = cz - far; z <= cz + far; z++)
                Lay(2, x, z, from);
            for (var i = used; i < pool.Count; i++) pool[i].draw.enabled = false;
        }

        /// One square as one patch, or as four finer ones where it comes nearer than such a patch may.
        void Lay(int ring, int across, int up, Vector2 from)
        {
            if (!cells[ring].TryGetValue(new Vector2Int(across, up), out var tall)) return;
            float size = Tile * Rings[ring].side, x = across * size, z = up * size;
            var off = new Vector2(Mathf.Max(Mathf.Abs(x + size * 0.5f - from.x) - size * 0.5f, 0f), Mathf.Max(Mathf.Abs(z + size * 0.5f - from.y) - size * 0.5f, 0f)).magnitude;
            if (off > Reach) return;
            if (ring > 0 && off < Rings[ring].from)
            {
                for (var k = 0; k < 4; k++) Lay(ring - 1, across * 2 + (k & 1), up * 2 + (k >> 1), from);
                return;
            }
            if (used == pool.Count)
            {
                var go = new GameObject("soft grass patch");
                go.transform.SetParent(root, false);
                var shape = go.AddComponent<MeshFilter>();
                pool.Add((Drawn(go, look), shape));
            }
            var one = pool[used++];
            // As many as the shader keeps at its nearest corner (`keep` in Grass.shader), and no more than are needed there at all.
            var seen = Mathf.Min(Mathf.Min(1f, Mathf.Pow(4.2f / Mathf.Max(off - Slack, 4.2f), 1.35f)) * much, tall.z) * Blades;
            var cut = Cuts.Length - 1;
            while (cut > 0 && Each(ring, cut) < seen) cut--;
            one.shape.sharedMesh = patches[ring * Cuts.Length + cut];
            one.draw.transform.localPosition = new Vector3(x, (tall.x + tall.y) * 0.5f, z);
            one.draw.localBounds = new Bounds(new Vector3(size * 0.5f, 0.45f, size * 0.5f), new Vector3(size + 1.2f, tall.y - tall.x + 2.1f, size + 1.2f));
            one.draw.enabled = true;
        }

        /// For a test: how many patches lie there, and how many blades that is.
        public (int patches, int blades) Laid
        {
            get
            {
                var many = 0;
                for (var i = 0; i < used; i++)
                    for (var k = 0; k < patches.Length; k++) if (pool[i].shape.sharedMesh == patches[k]) many += sown[k];
                return (used, many);
            }
        }

        static void Off(Object one)
        {
            if (one == null) return;
            if (Application.isPlaying) Object.Destroy(one);
            else Object.DestroyImmediate(one);
        }

        public void Leave()
        {
            gone = true;
            foreach (var (draw, _) in pool) if (draw != null) Off(draw.gameObject);
            pool.Clear();
            if (holds && --holders == 0) for (var i = 0; i < patches.Length; i++) { if (patches[i] != null) ArtRig.Unshare(patches[i]); patches[i] = null; }
            holds = false;
            Off(map);
            Off(look);
            look = null;
            map = null;
            root = null;
            used = 0;
        }
    }
}
