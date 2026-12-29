using UnityEngine;

namespace Lucid.Art
{
    /// What is seen of a painting from across the land, before one is there: its lights above all.
    /// They stand where the painting has them, so that nothing jumps when the finished place takes over.
    public sealed partial class PlainLand
    {
        /// A spot in a place's own frame, on the land.
        Vector3 In(PainterLand.Place p, float x, float z, float up = 0f) { var at = PainterLand.Out(p, x, z); return On(at.x, at.y, up); }

        /// A window with a lamp behind it, on the side of a wall that `toward` faces, and a little proud of it.
        void Lit(ArtMesh m, Vector3 at, Vector3 toward, float wide, float high)
        {
            var side = Vector3.Cross(Vector3.up, toward).normalized * wide * 0.5f;
            at += toward.normalized * 0.09f;
            var up = Vector3.up * high * 0.5f;
            m.Quad("rh-lit", at - side - up, at - side + up, at + side + up, at + side - up, at + toward);
        }

        /// A flame and the short strokes he set around one. They carry their own light, so the night does not dim them.
        static void Flame(ArtMesh m, Vector3 at, float seed)
        {
            m.Ball("rh-flame", at, new Vector3(0.26f, 0.36f, 0.26f), 1, 0f, false, 6, 8);
            for (var i = 0; i < 44; i++)
            {
                float y = Hash(i, 1f, seed) * 2f - 1f, a = Hash(i, 2f, seed) * 6.2832f, c = Mathf.Sqrt(1f - y * y), far = 0.5f + 0.75f * Hash(i, 3f, seed);
                Vector3 way = new Vector3(Mathf.Cos(a) * c, y, Mathf.Sin(a) * c), side = Vector3.Cross(way, Vector3.up).normalized * 0.035f;
                m.Quad(far < 0.8f ? "rh-lit" : "rh-glow", at + way * far - side, at + way * (far + 0.3f) - side, at + way * (far + 0.3f) + side, at + way * far + side, at + way * 9f + Vector3.up);
            }
        }

        void Lamp(ArtMesh m, Vector3 foot, float high)
        {
            m.Zone(Part("marks", foot.x, foot.z));
            m.Bar("yh-iron", foot - Vector3.up * 0.2f, foot + Vector3.up * high, 0.12f);
            m.Zone(Part("soft lights", foot.x, foot.z));
            Flame(m, foot + Vector3.up * (high + 0.25f), foot.x);
        }

        void Afar(ArtMesh m)
        {
            // The village under the hill: most of its houses have someone awake.
            var s = land.Of("starry-night");
            Vector3 hill = new Vector3(s.x, 0f, s.z);
            for (var i = 0; i < 34; i++)
            {
                float a = Hash(i, 1f, 7f) * 6.283f, r = 14f + 42f * Hash(i, 2f, 7f), x = s.x + 119f + r * Mathf.Cos(a), z = s.z - 26f + r * 1.2f * Mathf.Sin(a);
                if (Hash(i, 3f, 7f) > 0.75f) continue;
                m.Zone(Part("soft lights", x, z));
                var turn = Quaternion.Euler(0f, 90f * (i % 2) + 12f, 0f);
                foreach (var side in new[] { Vector3.left, Vector3.right, Vector3.back, Vector3.forward })
                {
                    var way = turn * side;
                    // Only what looks toward the hill or the road that leads there.
                    if (Vector3.Dot(way, Vector3.left) < 0.1f && Vector3.Dot(way, Vector3.back) < 0.5f) continue;
                    var half = Mathf.Abs(side.x) > 0.5f ? 4f : 3f;
                    for (var k = -1; k <= 1; k += 2) if (Hash(i, k, side.x * 3f + side.z) < 0.7f) Lit(m, On(x, z, 1.9f) + way * half + Vector3.Cross(Vector3.up, way) * k * 1.5f, way, 0.8f, 1.1f);
                }
            }

            // Gaslights along the quay of the Rhône, to be seen from the road.
            var n = land.Of("rhone");
            for (var x = -18f; x <= 24f; x += 7f) Lamp(m, In(n, x, -7.5f), 3.6f);

            // The café's terrace, one yellow light from the far end of the street, and windows above it.
            var c = land.Of("cafe-terrace");
            m.Zone(Part("soft lights", c.x, c.z));
            for (var i = 0; i < 4; i++) Lit(m, new Vector3(c.x + 3f, land.Ground(c.x, c.z) + 1.7f, c.z - 14.6f + i * 3f), Vector3.left, 2.2f, 2.9f);
            for (var i = 0; i < 8; i++)
            {
                float z = c.z - 30f - i / 2 * 13f + i % 2 * 4f, up = land.Ground(c.x, z) + 4.2f + i % 3;
                if (i % 3 != 2) Lit(m, new Vector3(c.x + 1.5f, up, z), Vector3.left, 0.9f, 1.4f);
                if (i % 3 != 0) Lit(m, new Vector3(c.x - 5f, up + 0.6f, z), Vector3.right, 0.9f, 1.4f);
            }
            Flame(m, new Vector3(c.x + 0.6f, land.Ground(c.x, c.z) + 3f, c.z - 6f), 3f);

            // The inn beyond the cypresses of the night road, with its lamps lit.
            var d = land.Of("night-road");
            var inn = PainterLand.Out(d, 14f, 50f);
            if (land.FromRoad(inn.x, inn.y) > 9f)
            {
                m.Zone(Part("marks", inn.x, inn.y));
                House(m, inn.x, inn.y, 11f, 7f, 4.4f, d.yaw, 642, "yh-butter");
                var back = Quaternion.Euler(0f, d.yaw, 0f) * Vector3.back;
                for (var k = -1; k <= 1; k++) Lit(m, On(inn.x, inn.y, 1.9f) + back * 3.5f + Vector3.Cross(Vector3.up, back) * k * 3f, back, 0.9f, 1.3f);
            }

            // The poet's garden: round bushes and a weeping tree over a lawn.
            var g = land.Of("poets-garden");
            for (var i = 0; i < 16; i++)
            {
                var at = PainterLand.Out(g, Mathf.Lerp(-22f, 22f, Hash(i, 1f, 9f)), Mathf.Lerp(6f, 35f, Hash(i, 2f, 9f)));
                if (land.FromRoad(at.x, at.y) < 5f) continue;
                if (i % 4 == 0) Tree(m, i % 8 == 0 ? "yh-leaf-ochre" : "yh-leaf", at.x, at.y, 7f + 3f * Hash(i, 3f, 9f), 3.4f, 960 + i);
                else Bush(m, at.x, at.y, 1.5f + Hash(i, 3f, 9f), "yh-leaf", 960 + i);
            }
        }
    }
}
