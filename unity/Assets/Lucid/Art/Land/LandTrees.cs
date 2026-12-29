using UnityEngine;

namespace Lucid.Art
{
    /// Trees with a trunk that divides and leaves laid on one stroke at a time, around a darker heart that keeps the sky out.
    public sealed partial class PlainLand
    {
        static void Leaf(ArtMesh m, string look, Vector3 at, Vector3 out_, float longer, float wide, int seed, float rise = 0f)
        {
            var side = Vector3.Cross(out_, Vector3.up);
            side = side.sqrMagnitude < 0.05f ? Vector3.right : side.normalized;
            var up = Vector3.Cross(side, out_);
            float a = rise > 0f ? 1.5708f + (Hash(seed, 7f, 2f) - 0.5f) * 0.9f : Hash(seed, 7f, 2f) * 6.2832f;
            var run = side * Mathf.Cos(a) + up * Mathf.Sin(a) + out_ * (0.35f * Hash(seed, 8f, 2f) + rise * 0.3f);
            run.Normalize();
            var over = Vector3.Cross(out_, run).normalized * wide * 0.5f;
            float big = longer * (0.65f + 0.7f * Hash(seed, 9f, 2f)), tone = (Hash(seed, 10f, 2f) - 0.5f) * 0.8f;
            var blade = Blade.Own;
            (blade.at, blade.run, blade.over, blade.out_, blade.big, blade.wide, blade.seed) = (at, run, over, out_, big, wide, seed);
            blade.tone = new Vector4(tone, 0f, 0f, 0f);
            blade.Lay(m, look);
        }

        /// One leaf, broad in the middle and bent a little. Kept for the same reason as Patch.
        sealed class Blade
        {
            [System.ThreadStatic] static Blade own;
            public static Blade Own => own ??= new Blade();
            public Vector3 at, run, over, out_;
            public Vector4 tone;
            public float big, wide;
            public int seed;
            readonly System.Func<float, float, Vector3> shape;
            readonly System.Func<float, float, Vector2> strokes;
            readonly System.Func<Vector3, Vector3> toward;
            readonly System.Func<float, float, Vector4> shade;
            Blade()
            {
                shape = (u, v) => at + run * ((u - 0.4f) * big) + over * ((v * 2f - 1f) * (u == 0.5f ? 1f : 0.3f)) + out_ * (u == 0.5f ? 0.05f : 0f);
                strokes = (u, v) => new Vector2(u * big + seed * 0.37f, v * wide + seed * 0.21f);
                toward = _ => out_;
                shade = (u, v) => tone;
            }
            public void Lay(ArtMesh m, string look) => m.Grid(look, 2, 1, shape, strokes, toward, shade);
        }

        /// Leaves all around a middle, nearly on the skin of it.
        static void Crown(ArtMesh m, string look, string other, Vector3 middle, Vector3 size, int many, float longer, float wide, int seed)
        {
            for (var i = 0; i < many; i++)
            {
                float y = Hash(i, 1f, seed) * 1.9f - 0.9f, a = Hash(i, 2f, seed) * 6.2832f, r = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
                var way = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                Leaf(m, i % 3 == 0 ? other : look, middle + Vector3.Scale(way, size) * (0.8f + 0.3f * Hash(i, 3f, seed)), way, longer, wide, seed * 7 + i);
            }
        }

        void Tree(ArtMesh m, string look, float x, float z, float high, float wide, int seed)
        {
            seed = Mathf.Abs(seed % 9973);
            var foot = On(x, z, -0.2f);
            m.Zone(Part("trees", x, z));
            var fork = foot + new Vector3((Hash(seed, 1f, 6f) - 0.5f) * high * 0.1f, high * 0.36f, (Hash(seed, 2f, 6f) - 0.5f) * high * 0.1f);
            m.Limb("yh-bark", foot, fork, high * 0.038f, high * 0.026f, new Vector3(0.12f, 0f, 0.08f), 8);
            m.Limb("yh-bark", foot, foot + (fork - foot) * 0.14f, high * 0.058f, high * 0.036f, Vector3.zero, 8);
            string other = look == "yh-leaf" ? "yh-leaf-dark" : look == "yh-leaf-ochre" ? "yh-orange" : look, dark = look == "yh-leaf" ? "yh-leaf-dark" : look;
            for (var k = 0; k < 5; k++)
            {
                float a = k * 1.2566f + Hash(seed, 3f, 6f) * 6f, up = high * (0.62f + 0.2f * Hash(seed, k, 7f));
                var top = foot + new Vector3(Mathf.Cos(a) * wide * 0.62f, up, Mathf.Sin(a) * wide * 0.62f);
                if (k == 4) top = foot + Vector3.up * high * 0.84f;
                m.Zone(Part("soft boughs", x, z));
                m.Limb("yh-bark", fork - Vector3.up * high * 0.02f, top, high * 0.018f, high * 0.006f, new Vector3(0f, -high * 0.03f, 0f), 5);
                // Each bough holds a cloud of its own, so that the crown has hollows to see into.
                var size = new Vector3(wide * 0.56f, high * 0.17f, wide * 0.56f) * (0.85f + 0.3f * Hash(seed, k, 8f));
                m.Zone(Part("soft leaves", x, z));
                m.Ball(dark, top, size * 0.72f, seed + k, 0.3f, false, 7, 10, new Vector2(wide * 3f, high * 0.4f));
                Crown(m, look, other, top, size, 96, high * 0.062f, high * 0.024f, seed + k * 13);
            }
        }

        /// A cypress is a flame: tongues that turn upward around one another.
        void Cypress(ArtMesh m, float x, float z, float high, int seed)
        {
            seed = Mathf.Abs(seed % 9973);
            var foot = On(x, z);
            m.Zone(Part("trees", x, z));
            m.Limb("yh-bark", foot - Vector3.up * 0.2f, foot + Vector3.up * high * 0.12f, high * 0.018f, high * 0.014f, Vector3.zero, 6);
            m.Zone(Part("soft leaves", x, z));
            float Around(float v) => high * 0.098f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Clamp01(v * 0.94f + 0.05f), 0.62f)), 0.8f);
            Vector3 Skin(float a, float v, float more)
            {
                float turn = a + v * 1.6f, r = Around(v) * (1f + 0.20f * Mathf.Sin(a * 3f + v * 9f + seed) + 0.10f * Mathf.Sin(a * 5f - v * 14f)) * more;
                return foot + new Vector3(Mathf.Cos(turn) * r + high * 0.014f * Mathf.Sin(v * 6f + seed), high * (0.05f + 0.95f * v), Mathf.Sin(turn) * r);
            }
            m.Grid("yh-leaf-dark", 10, 10, (u, v) => Skin(u * 6.2832f, v, 0.9f), (u, v) => new Vector2(v * high, u * high * 0.6f), p => new Vector3(p.x - foot.x, 0.1f, p.z - foot.z));
            var many = land.FromRoad(x, z) < 90f ? 110 : 30;
            for (var i = 0; i < many; i++)
            {
                float v = Mathf.Pow(Hash(i, 1f, seed), 1.1f) * 0.96f, a = Hash(i, 2f, seed) * 6.2832f;
                var at = Skin(a, v, 1.02f);
                var out_ = new Vector3(at.x - foot.x, 0f, at.z - foot.z).normalized;
                Leaf(m, i % 5 == 0 ? "yh-leaf" : "yh-leaf-dark", at, out_, high * 0.085f, high * 0.017f, seed * 5 + i, 1f);
            }
        }

        /// A fruit tree in bloom: the crooked limbs show, and the flowers sit along them.
        void Blossom(ArtMesh m, float x, float z, float high, int seed)
        {
            var foot = On(x, z, -0.15f);
            m.Zone(Part("trees", x, z));
            var fork = foot + new Vector3(0.25f * (Hash(seed, 1f, 6f) - 0.5f) * high * 0.4f, high * 0.3f, 0.1f);
            m.Limb("yh-lilac", foot, fork, 0.17f, 0.12f, new Vector3(0.10f, 0f, 0.05f), 8);
            m.Zone(Part("soft bloom", x, z));
            for (var k = 0; k < 6; k++)
            {
                float a = k * 1.047f + Hash(seed, 2f, 6f) * 6f, out_ = high * (0.30f + 0.16f * Hash(seed, k, 9f));
                var knee = fork + new Vector3(Mathf.Cos(a) * out_ * 0.55f, high * 0.17f, Mathf.Sin(a) * out_ * 0.55f);
                m.Limb("yh-bark", fork, knee, 0.085f, 0.055f, Vector3.up * 0.08f, 6);
                for (var j = 0; j < 4; j++)
                {
                    var b = a + (j - 1.5f) * 0.5f;
                    var tip = knee + new Vector3(Mathf.Cos(b) * out_ * 0.6f, high * (0.18f + 0.22f * Hash(k, j, seed)), Mathf.Sin(b) * out_ * 0.6f);
                    m.Limb("yh-bark", knee, tip, 0.04f, 0.012f, new Vector3(0f, 0.12f, 0f), 5);
                    for (var i = 0; i < 24; i++)
                    {
                        float f = 0.25f + 0.8f * Hash(i, j + k * 4f, seed), c = Hash(i, 5f, seed + j) * 6.2832f, y = Hash(i, 6f, seed + k) * 2f - 1f;
                        var way = new Vector3(Mathf.Cos(c), y, Mathf.Sin(c)).normalized;
                        Leaf(m, i % 6 == 0 ? "yh-grass" : i % 3 == 0 ? "yh-rose" : "yh-linen", Vector3.Lerp(knee, tip, f) + way * (0.09f + 0.2f * Hash(i, 7f, seed)), way, 0.2f, 0.13f, seed * 31 + k * 200 + j * 50 + i);
                    }
                }
            }
        }

        /// An old plane tree of Saint-Remy: a trunk like a wall that opens into arms.
        void Plane(ArtMesh m, float x, float z, float high, int seed)
        {
            var foot = On(x, z, -0.3f);
            m.Zone(Part("trees", x, z));
            Vector3 lean = new Vector3(Hash(seed, 1f, 4f) - 0.5f, 0f, Hash(seed, 2f, 4f) - 0.5f) * 1.6f, fork = foot + lean + Vector3.up * high * 0.3f;
            m.Loft("yh-gray", new[] { foot, foot + lean * 0.2f + Vector3.up * 0.8f, foot + lean * 0.6f + Vector3.up * high * 0.16f, fork }, new[] { new Vector2(1.5f, 1.35f), new Vector2(0.98f, 0.9f), new Vector2(0.82f, 0.78f), new Vector2(1.0f, 0.8f) }, Vector3.up, 14, 3);
            for (var k = 0; k < 4; k++)
            {
                float a = k * 1.571f + Hash(seed, 3f, 4f) * 3f;
                Vector3 out_ = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), knee = fork + out_ * high * 0.15f + Vector3.up * high * 0.16f;
                m.Zone(Part("trees", x, z));
                m.Limb(k % 2 == 0 ? "yh-gray" : "yh-bark", fork - Vector3.up * 0.5f, knee, 0.58f, 0.36f, -Vector3.up * 0.4f + out_ * 0.3f, 10);
                for (var j = 0; j < 2; j++)
                {
                    var b = a + (j - 0.5f) * 1.1f;
                    var tip = knee + new Vector3(Mathf.Cos(b) * high * 0.2f, high * 0.3f, Mathf.Sin(b) * high * 0.2f);
                    m.Zone(Part("soft boughs", x, z));
                    m.Limb("yh-gray", knee - Vector3.up * 0.2f, tip, 0.34f, 0.09f, out_ * 0.6f, 8);
                    m.Zone(Part("soft leaves", x, z));
                    Crown(m, "yh-leaf-ochre", j == 0 ? "yh-orange" : "yh-petal", tip, new Vector3(high * 0.2f, high * 0.13f, high * 0.2f), 130, 0.75f, 0.24f, seed + k * 17 + j * 5);
                }
            }
        }
    }
}
