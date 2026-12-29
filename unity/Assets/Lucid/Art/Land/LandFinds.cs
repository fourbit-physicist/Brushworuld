using UnityEngine;

namespace Lucid.Art
{
    /// What is met on the way, each after one of his other pictures. Nobody is in them yet.
    public sealed partial class PlainLand
    {
        PainterLand.Place Find(string id) => System.Array.Find(land.finds, f => f.id == id);

        void Many(string id, int many, float within, System.Action<float, float, int> each)
        {
            var f = Find(id);
            for (var i = 0; i < many; i++)
            {
                float a = Hash(i, 3f, many) * 6.283f, r = f.radius * within * Mathf.Sqrt(Hash(i, 4f, many));
                float x = f.x + r * Mathf.Cos(a), z = f.z + r * Mathf.Sin(a);
                if (land.FromRoad(x, z) > 4.5f && !land.Wet(x, z)) each(x, z, i);
            }
        }

        /// The ground of a find, laid over the field with an edge that is not round.
        void Ground(ArtMesh m, string id, string look, float within, float up = 0.05f)
        {
            var f = Find(id);
            m.Zone(Part("land", f.x, f.z));
            m.Grid(look, 40, 7, (u, v) =>
            {
                float a = u * 6.2832f, r = f.radius * within * v * (0.88f + 0.16f * Mathf.Sin(a * 3f + f.x) + 0.08f * Mathf.Sin(a * 7f));
                float x = f.x + Mathf.Cos(a) * r, z = f.z + Mathf.Sin(a) * r;
                return new Vector3(x, land.Bed(x, z) + (v >= 1f ? -0.15f : up), z);
            }, (u, v) => { float a = u * 6.2832f, r = f.radius * v; return new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r); }, _ => Vector3.up);
        }

        void Rock(ArtMesh m, string look, float x, float z, Vector3 size, int seed) => m.Ball(look, On(x, z, size.y * 0.25f), size, seed, 0.5f, false, 7, 9, new Vector2(size.x * 5f, size.y * 3f));

        void Finds(ArtMesh m)
        {
            // The great cypress and the one beside it, an olive bush, poppies at the edge.
            var w = Find("wheat-cypresses");
            Cypress(m, w.x + 6f, w.z - 9f, 20f, 760);
            Cypress(m, w.x + 3.4f, w.z - 7.4f, 12f, 761);
            Standing(m, new Field { a = new Vector2(w.x - 38f, w.z - 5f), b = new Vector2(w.x + 38f, w.z - 5f), c = new Vector2(w.x + 34f, w.z + 9f), d = new Vector2(w.x - 34f, w.z + 9f), seed = 78 }, false);
            for (var i = 0; i < 5; i++) Bush(m, w.x - 12f + i * 5f, w.z - 8f + 3f * Hash(i, 1f, 6f), 1.7f, i % 2 == 0 ? "yh-leaf" : "yh-limepane", 770 + i);
            Many("wheat-cypresses", 80, 0.9f, (x, z, i) => Poppy(m, x, z, i));
            Many("wheat-cypresses", 5, 0.8f, (x, z, i) => { m.Zone(Part("rocks", x, z)); Rock(m, "yh-pale", x, z, new Vector3(1.1f, 0.6f, 0.9f), i); });
            Ground(m, "poppies", "yh-grass", 0.95f);
            Many("poppies", 1500, 0.95f, (x, z, i) => Poppy(m, x, z, i));
            // Two stacks and the sheaves around them; the two who sleep there come with the figures.
            var s = Find("siesta");
            Ground(m, "siesta", "yh-ochre", 0.95f);
            Stack(m, s.x - 6f, s.z - 6f, 5f);
            Stack(m, s.x + 7f, s.z - 11f, 4.4f);
            Many("siesta", 14, 0.8f, (x, z, i) => { if (new Vector2(x - s.x, z - s.z + 7f).magnitude > 6f) Sheaf(m, x, z, 1.3f); });
            // Sheaves in rows under the rising moon.
            Ground(m, "moonrise", "yh-ochre", 0.95f);
            var n = Find("moonrise");
            for (var i = -4; i <= 4; i++) for (var j = -4; j <= 4; j++) if (i * i + j * j < 17 && land.FromRoad(n.x + i * 6.5f, n.z + j * 6.5f) > 5f) Sheaf(m, n.x + i * 6.5f + j, n.z + j * 6.5f, 1.35f);
            // Two pear trees, dark against what is left of the light, and the lane that goes between them.
            var t = Find("twilight");
            Tree(m, "yh-leaf-dark", t.x - 8f, t.z + 3f, 11f, 4.6f, 790);
            Tree(m, "yh-leaf-dark", t.x + 9f, t.z + 6f, 12f, 4.4f, 791);
            for (var i = 0; i < 9; i++) Bush(m, t.x - 26f + i * 6.5f, t.z + 19f, 1.6f, "yh-leaf-dark", 800 + i);
            Night(m);
            Many("ravine", 34, 0.95f, (x, z, i) => { m.Zone(Part("rocks", x, z)); Rock(m, i % 3 == 0 ? "yh-lilac" : i % 3 == 1 ? "yh-gray" : "yh-violet", x, z, new Vector3(1.6f + 3.4f * Hash(i, 1f, 5f), 1.4f + 4.6f * Hash(i, 2f, 5f), 1.6f + 2.4f * Hash(i, 3f, 5f)), 780 + i); });
            Many("ravine", 12, 0.95f, (x, z, i) => Bush(m, x, z, 1.1f, i % 2 == 0 ? "yh-leaf-ochre" : "yh-leaf", 830 + i));
        }

        void Bush(ArtMesh m, float x, float z, float big, string look, int seed)
        {
            if (land.FromRoad(x, z) < 4f) return;
            m.Zone(Part("soft leaves", x, z));
            var at = On(x, z, big * 0.55f);
            m.Ball("yh-leaf-dark", at, new Vector3(big, big * 0.72f, big) * 0.86f, seed, 0.4f, false, 6, 8, new Vector2(big * 5f, big * 2f));
            Crown(m, look, "yh-leaf-dark", at, new Vector3(big, big * 0.8f, big), 90, big * 0.36f, big * 0.1f, seed);
        }

        void Poppy(ArtMesh m, float x, float z, int i)
        {
            m.Zone(Part("soft poppies", x, z));
            var high = 0.3f + 0.3f * Hash(i, 5f, 2f);
            var top = On(x, z, high);
            m.Bar("yh-grass", On(x, z, -0.02f), top, 0.018f);
            for (var k = 0; k < 3; k++) { var a = k * 2.094f + i; Leaf(m, "yh-comb", top, new Vector3(Mathf.Cos(a) * 0.7f, 0.7f, Mathf.Sin(a) * 0.7f), 0.16f, 0.13f, i * 3 + k); }
        }

        void Orchard(ArtMesh m)
        {
            var f = Find("pink-orchard");
            Ground(m, "pink-orchard", "yh-grass", 1f);
            for (var i = -3; i <= 3; i++)
            for (var j = -3; j <= 3; j++)
            {
                float x = f.x + i * 7.6f + 1.6f * (Hash(i, j, 3f) - 0.5f), z = f.z + j * 7.6f + 1.6f * (Hash(j, i, 4f) - 0.5f);
                if (new Vector2(x - f.x, z - f.z).magnitude < f.radius * 0.88f && land.FromRoad(x, z) > 5f) Blossom(m, x, z, 4.4f + Hash(i, j, 5f), 700 + i * 9 + j);
            }
        }

        void Harvest(ArtMesh m)
        {
            var f = Find("harvest");
            Ground(m, "harvest", "yh-wheat", 0.95f);
            Stack(m, f.x - 14f, f.z - 6f, 7.4f);
            Stack(m, f.x - 25f, f.z + 5f, 4.6f);
            Fence(m, new Vector2(f.x - 34f, f.z + 13f), new Vector2(f.x + 30f, f.z + 10f), 3);
            for (var i = 0; i < 12; i++) Bush(m, f.x - 22f + i * 4.2f, f.z + 7.6f, 1.2f + 0.5f * Hash(i, 1f, 8f), i % 3 == 0 ? "yh-leaf-ochre" : "yh-leaf", 840 + i);
            m.Zone(Part("farms", f.x, f.z));
            House(m, f.x + 24f, f.z - 24f, 8f, 8f, 8.6f, 90f, 851, "yh-white");
            House(m, f.x + 5f, f.z - 30f, 13f, 6f, 3.4f, 4f, 852, "yh-white");
            Cart(m, f.x + 6f, f.z + 0.5f, 100f);
        }

        void Wheel(ArtMesh m, string look, Vector3 middle, Vector3 axle, float big)
        {
            axle.Normalize();
            Vector3 up = Vector3.up, side = Vector3.Cross(axle, up).normalized;
            Vector3 At(float a, float r) => middle + (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * r;
            for (var k = 0; k < 16; k++) m.Bar(look, At(k * 0.3927f, big), At((k + 1) * 0.3927f, big), 0.075f);
            for (var k = 0; k < 10; k++) m.Bar(look, middle, At(k * 0.6283f, big), 0.045f);
            m.Bar("yh-wood", middle - axle * 0.13f, middle + axle * 0.13f, 0.17f);
        }

        /// The blue cart that stands in the middle of the harvest, resting on its shafts.
        void Cart(ArtMesh m, float x, float z, float yaw)
        {
            m.Zone(Part("carts", x, z));
            var foot = On(x, z);
            var turn = Quaternion.Euler(0f, yaw, 0f);
            Vector3 P(float a, float b, float c) => foot + turn * new Vector3(a, b, c);
            foreach (var s in new[] { -1f, 1f })
            {
                Wheel(m, "yh-cart", P(s * 0.86f, 0.8f, 0f), turn * Vector3.right, 0.78f);
                m.Bar("yh-cart", P(s * 0.6f, 1.05f, -1.4f), P(s * 0.6f, 0.95f, 1.3f), 0.09f);
                m.Bar("yh-cart", P(s * 0.5f, 0.95f, 1.3f), P(s * 0.4f, 0.1f, 3.4f), 0.08f);
                for (var k = 0; k < 6; k++) m.Bar("yh-cart", P(s * 0.62f, 1.05f, -1.3f + k * 0.5f), P(s * 0.78f, 1.6f, -1.35f + k * 0.52f), 0.05f);
                m.Bar("yh-cart", P(s * 0.78f, 1.62f, -1.45f), P(s * 0.78f, 1.58f, 1.35f), 0.06f);
            }
            for (var k = 0; k < 9; k++) m.Bar("yh-plank", P(-0.6f, 1.09f, -1.35f + k * 0.32f), P(0.6f, 1.09f, -1.35f + k * 0.32f), 0.16f);
        }

        /// The drawbridge: courses of yellow stone, two gallows with their beams, chains, struts, and a deck that rises a little.
        void Bridge(ArtMesh m)
        {
            var b = Find("langlois-bridge");
            Vector3 P(float x, float y, float z) => new Vector3(b.x + x, y, b.z + z);
            foreach (var s in new[] { -1f, 1f })
            {
                m.Zone(Part("bridge", b.x, b.z));
                for (var c = 0; c < 9; c++)
                    for (var k = 0; k < 6; k++)
                    {
                        // The face toward the water and the two sides, one stone at a time.
                        var y = -3.2f + c * 0.37f;
                        float shift = c % 2 * 0.55f, tone = 0.8f * (Hash(c, k, 5f + s) - 0.5f);
                        m.Tone = new Vector4(tone, 0f, 0f, 0f);
                        var look = Hash(c, k, 9f + s) < 0.3f ? "yh-ochre" : "yh-stone";
                        m.Box(look, P(-2.75f + k * 1.1f + shift * 0.5f, y, s * 5.25f), new Vector3(1.06f, 0.34f, 0.5f));
                        foreach (var e in new[] { -3.1f, 3.1f }) m.Box(look, P(e, y, s * (5.6f + k * 1.15f + shift)), new Vector3(0.45f, 0.34f, 1.1f));
                    }
                m.Tone = Vector4.zero;
                m.Box("yh-stone", P(0f, -1.55f, s * 8.8f), new Vector3(6f, 3.3f, 7f));
                // Low walls on the way up.
                foreach (var e in new[] { -3.05f, 3.05f }) m.Box("yh-stone", P(e, 0.35f, s * 8.6f), new Vector3(0.4f, 0.75f, 7f));
                foreach (var e in new[] { -2.4f, 2.4f })
                {
                    m.Bar("yh-gold", P(e, 0f, s * 5.6f), P(e, 5.9f, s * 5.6f), 0.36f);
                    m.Bar("yh-gold", P(e, 4.4f, s * 5.6f), P(e, 5.75f, s * 6.9f), 0.2f);
                    m.Bar("yh-iron", P(e, 0.2f, s * 9.6f), P(e, 4.6f, s * 5.7f), 0.09f);
                    // The beam, heavy on the land side, and the chain down to the deck.
                    m.Bar("yh-gold", P(e, 5.75f, s * 11.4f), P(e, 6.5f, s * 0.7f), 0.32f);
                    for (var k = 0; k < 16; k++) m.Bar("yh-iron", P(e, 6.4f - k * 0.37f, s * (0.8f + 0.035f * (k % 2))), P(e, 6.1f - k * 0.37f, s * (0.8f + 0.035f * ((k + 1) % 2))), 0.055f);
                }
                foreach (var z in new[] { 11.2f, 8.4f, 5.6f, 0.9f }) m.Bar("yh-gold", P(-2.5f, z == 0.9f ? 6.48f : 5.78f + (11.4f - z) * 0.07f, s * z), P(2.5f, z == 0.9f ? 6.48f : 5.78f + (11.4f - z) * 0.07f, s * z), 0.24f);
                m.Bar("yh-gold", P(-2.4f, 4.7f, s * 5.6f), P(-1.3f, 5.7f, s * 5.6f), 0.18f);
                m.Bar("yh-gold", P(2.4f, 4.7f, s * 5.6f), P(1.3f, 5.7f, s * 5.6f), 0.18f);
                // Struts under the deck.
                foreach (var e in new[] { -1.8f, -0.6f, 0.6f, 1.8f }) m.Bar("yh-wood", P(e, -1.7f, s * 5f), P(e, -0.05f, s * 1.6f), 0.15f);
                for (var k = 0; k < 13; k++) m.Bar("yh-plank", P(-2.35f, 0.16f + 0.05f * (12 - k) / 12f, s * (0.21f + k * 0.42f)), P(2.35f, 0.16f + 0.05f * (12 - k) / 12f, s * (0.21f + k * 0.42f)), 0.36f);
                foreach (var e in new[] { -2.35f, 2.35f })
                {
                    m.Bar("yh-iron", P(e, 1.15f, s * 5.4f), P(e, 1.2f, 0f), 0.06f);
                    for (var k = 0; k < 5; k++) m.Bar("yh-iron", P(e, 0.2f, s * (0.5f + k * 1.1f)), P(e, 1.17f, s * (0.5f + k * 1.1f)), 0.05f);
                }
            }
            // The half-sunk boat by the bank, reeds, and the bare poplars beyond.
            m.Zone(Part("bridge", b.x, b.z));
            var level = land.river.level;
            m.Loft("yh-ochre", new[] { P(-15f, level + 0.35f, 2.2f), P(-13.6f, level + 0.12f, 2.4f), P(-11.5f, level - 0.02f, 2.7f), P(-9.6f, level - 0.06f, 2.9f), P(-8.6f, level - 0.2f, 3f) }, new[] { new Vector2(0.08f, 0.1f), new Vector2(0.55f, 0.32f), new Vector2(0.72f, 0.38f), new Vector2(0.5f, 0.3f), new Vector2(0.06f, 0.08f) }, Vector3.right, 10, 3);
            for (var i = 0; i < 7; i++)
            {
                float x = b.x + 13f + i * 2.3f, z = b.z + 13f + 3f * Hash(i, 1f, 1f);
                m.Zone(Part("trees", x, z));
                m.Limb("yh-bark", On(x, z, -0.2f), On(x, z, 11f), 0.16f, 0.03f, new Vector3(0.15f, 0f, 0f), 6);
                m.Zone(Part("soft boughs", x, z));
                for (var k = 0; k < 26; k++) { float y = 2.2f + k * 0.34f, a = k * 2.4f; m.Bar("yh-ochredoor", On(x, z, y), On(x + Mathf.Cos(a) * 0.55f, z + Mathf.Sin(a) * 0.55f, y + 1.2f), 0.035f); }
            }
        }

        /// The old burial walk: blue trunks, orange earth, stone coffins between them, leaves coming down.
        void Tombs(ArtMesh m)
        {
            var a = Find("alyscamps");
            Ground(m, "alyscamps", "yh-orange", 0.96f);
            for (var i = -4; i <= 4; i++)
            foreach (var s in new[] { -1f, 1f })
            {
                float x = a.x + s * 6.4f, z = a.z + i * 6.6f;
                if (land.FromRoad(x, z) < 4f) continue;
                m.Zone(Part("trees", x, z));
                m.Limb(i % 2 == 0 ? "yh-smock" : "yh-shawl", On(x, z, -0.3f), On(x + 0.2f, z, 15f), 0.40f, 0.17f, new Vector3(0.12f, 0f, 0.1f), 11);
                m.Limb("yh-shawl", On(x, z, -0.3f), On(x, z, 0.5f), 0.62f, 0.42f, Vector3.zero, 11);
                m.Zone(Part("soft leaves", x, z));
                for (var k = 0; k < 4; k++) Crown(m, "yh-leaf-ochre", k % 2 == 0 ? "yh-petal" : "yh-orange", On(x + 0.5f * Mathf.Cos(k * 2f), z + 0.5f * Mathf.Sin(k * 2f), 8f + k * 2.5f), new Vector3(1.5f, 1.8f, 1.5f), 60, 0.5f, 0.17f, 720 + i * 8 + k + (s > 0f ? 100 : 0));
                m.Zone(Part("tombs", x, z));
                float tx = a.x + s * 4f, tz = z + 3.2f;
                if (land.FromRoad(tx, tz) < 3.4f) continue;
                m.Box("yh-gray", On(tx, tz, 0.42f), new Vector3(0.95f, 0.95f, 2.2f), 4f * Hash(i, s, 2f));
                m.Box("yh-pale", On(tx, tz, 0.97f), new Vector3(1.12f, 0.16f, 2.4f), 4f * Hash(i, s, 2f));
            }
            for (var i = 0; i < 420; i++)
            {
                float x = a.x + 20f * (Hash(i, 1f, 3f) - 0.5f), z = a.z + 64f * (Hash(i, 2f, 3f) - 0.5f);
                m.Zone(Part("soft fallen", x, z));
                Leaf(m, i % 3 == 0 ? "yh-petal" : "yh-leaf-ochre", On(x, z, 0.09f), Vector3.up, 0.26f, 0.13f, 7000 + i);
            }
        }

        void Planes(ArtMesh m)
        {
            var p = Find("plane-trees");
            Ground(m, "plane-trees", "yh-sand", 0.95f);
            for (var i = -3; i <= 3; i++) { float x = p.x + i * 7.4f, z = p.z + (i % 2 == 0 ? 7f : -8f); if (land.FromRoad(x, z) > 4.5f) Plane(m, x, z, 14f, 740 + i); }
            // The road is up: heaps of stone and the new curbs lying ready.
            m.Zone(Part("rocks", p.x, p.z));
            for (var h = 0; h < 3; h++)
                for (var i = 0; i < 46; i++)
                {
                    float r = 2.1f * Mathf.Sqrt(Hash(i, h, 1f)), a = 6.2832f * Hash(i, h, 2f), x = p.x - 10f + h * 9f + r * Mathf.Cos(a), z = p.z + (h - 1) * 5.4f + 6f + r * Mathf.Sin(a);
                    if (land.FromRoad(x, z) > 3.4f) m.Ball(i % 4 == 0 ? "yh-lilac" : "yh-white", On(x, z, 0.15f + 0.7f * (1f - r / 2.1f)), Vector3.one * (0.2f + 0.12f * Hash(i, h, 3f)), i, 0.35f, false, 5, 7, new Vector2(1.4f, 0.8f));
                }
            for (var i = 0; i < 8; i++) { float x = p.x + 4f + i * 1.5f, z = p.z - 4f - 0.3f * i; if (land.FromRoad(x, z) > 3.4f) m.Box("yh-white", On(x, z, 0.24f), new Vector3(0.5f, 0.5f, 1.3f), 12f * i); }
        }

        void Vines(ArtMesh m)
        {
            var f = Find("red-vineyard");
            Ground(m, "red-vineyard", "yh-orange", 0.96f);
            for (var r = -10; r <= 10; r++)
            for (var k = -18; k <= 18; k++)
            {
                float x = f.x + r * 2.8f + 0.12f * k, z = f.z + k * 1.75f;
                if (new Vector2(x - f.x, z - f.z).magnitude > f.radius * 0.86f || land.FromRoad(x, z) < 4.5f) continue;
                m.Zone(Part("soft vines", x, z));
                m.Limb("yh-wood", On(x, z, -0.05f), On(x + 0.08f, z, 0.45f), 0.05f, 0.035f, new Vector3(0.05f, 0f, 0f), 5);
                Crown(m, "yh-comb", (r + k) % 3 == 0 ? "yh-leaf-ochre" : "yh-rose", On(x, z, 0.62f), new Vector3(0.7f, 0.42f, 0.7f), 26, 0.34f, 0.17f, 5000 + r * 40 + k);
            }
        }

        /// Broken violet earth up to a wall of ripe corn, and the pollard that crosses the picture.
        void Sower(ArtMesh m)
        {
            var f = Find("sower");
            Ground(m, "sower", "yh-lilac", 0.96f);
            Many("sower", 900, 0.94f, (x, z, i) =>
            {
                m.Zone(Part("soft clods", x, z));
                m.Ball(i % 4 == 0 ? "yh-ochre" : i % 4 == 1 ? "yh-shawl" : "yh-lilac", On(x, z, 0.03f), new Vector3(0.22f, 0.10f, 0.13f) * (0.8f + 0.9f * Hash(i, 6f, 1f)), i, 0.4f, false, 4, 6, new Vector2(1f, 0.5f));
            });
            Standing(m, new Field { a = new Vector2(f.x - 60f, f.z - 34f), b = new Vector2(f.x - 36f, f.z - 34f), c = new Vector2(f.x - 36f, f.z + 34f), d = new Vector2(f.x - 60f, f.z + 34f), seed = 77 });
            m.Zone(Part("trees", f.x, f.z));
            Vector3 foot = On(f.x - 6f, f.z + 9f, -0.2f), knee = foot + new Vector3(0.9f, 2.4f, 0.2f);
            m.Limb("yh-bark", foot, knee, 0.34f, 0.26f, new Vector3(-0.25f, 0f, 0f), 9);
            for (var k = 0; k < 7; k++)
            {
                var a = k * 0.9f;
                var tip = knee + new Vector3(Mathf.Cos(a) * 1.5f, 1.9f + 0.5f * Hash(k, 1f, 1f), Mathf.Sin(a) * 1.5f);
                m.Zone(Part("soft boughs", f.x, f.z));
                m.Limb("yh-bark", knee, tip, 0.09f, 0.02f, new Vector3(0f, -0.2f, 0f), 6);
                m.Zone(Part("soft leaves", f.x, f.z));
                Crown(m, "yh-leaf-ochre", "yh-red", tip, new Vector3(0.6f, 0.5f, 0.6f), 16, 0.4f, 0.14f, 860 + k);
            }
        }

        /// The abbey on its rock, with scrub oaks and heather below.
        void Abbey(ArtMesh m)
        {
            m.Zone(Part("rocks", 740f, 645f));
            for (var i = 0; i < 26; i++) Rock(m, i % 2 == 0 ? "yh-pale" : "yh-stone", 742f + 40f * (Hash(i, 1f, 4f) - 0.5f), 646f + 30f * (Hash(i, 2f, 4f) - 0.5f), new Vector3(3f + 4f * Hash(i, 3f, 4f), 2f + 3f * Hash(i, 4f, 4f), 3f + 3f * Hash(i, 5f, 4f)), 870 + i);
            m.Box("yh-stone", On(735f, 645f, 6f), new Vector3(16f, 14f, 12f), 20f);
            m.Box("yh-stone", On(752f, 650f, 9f), new Vector3(8f, 22f, 8f), 20f);
            var turn = Quaternion.Euler(0f, 20f, 0f);
            for (var k = 0; k < 4; k++)
            {
                m.Box("yh-stone", On(752f, 650f, 20.6f) + turn * new Vector3(k % 2 == 0 ? 3f : -3f, 0f, k < 2 ? 3f : -3f), new Vector3(1.8f, 1.4f, 1.8f), 20f);
                m.Box("yh-pane", On(735f, 645f, 7f) + turn * new Vector3(-6f + k * 4f, 0f, -6.05f), new Vector3(1.3f, 3.4f, 0.12f), 20f);
            }
            var f = Find("montmajour");
            Many("montmajour", 46, 0.95f, (x, z, i) => { if (i % 5 == 0) Tree(m, "yh-leaf-ochre", x, z, 4.6f, 2.4f, 900 + i); else Bush(m, x, z, 0.8f + 0.7f * Hash(i, 7f, 1f), i % 3 == 0 ? "yh-rush" : i % 3 == 1 ? "yh-leaf-ochre" : "yh-leaf", 900 + i); });
        }

        /// The white house after dark, with the lamp lit behind its red windows.
        void Night(ArtMesh m)
        {
            var h = Find("white-house");
            float x = h.x, z = h.z + 12f;
            m.Zone(Part("farms", x, z));
            House(m, x, z, 15f, 8f, 6.4f, 0f, 853, "yh-white");
            for (var i = 0; i < 4; i++) m.Box("yh-lamplit", On(x - 5.4f + i * 3.6f, z - 4.12f, i % 2 == 0 ? 1.8f : 4.7f), new Vector3(1.1f, 1.5f, 0.1f));
            m.Box("yh-red", On(x + 3f, z - 4.14f, 1.05f), new Vector3(1.1f, 2.2f, 0.1f));
            for (var i = 0; i < 7; i++) Bush(m, x - 12f + i * 4f, z - 9f, 1f, "yh-leaf", 920 + i);
            Tree(m, "yh-leaf-dark", x - 13f, z + 2f, 10f, 3.8f, 930);
            Tree(m, "yh-leaf-dark", x + 13f, z + 3f, 9f, 3.4f, 931);
        }
    }
}
