using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Art
{
    /// The Scream as a place to stand in. A road runs along a hillside above a fjord, with a rail on the side of the drop,
    /// and the sky has gone red. Munch wrote that he felt a scream go through nature, so here it does: it comes over the
    /// water as a wave that bends the hills, the fjord and the sky, passes through whoever stands there, and goes on into
    /// the trees. The figure at the rail is only there until someone takes its place.
    ///
    /// x is east, y up, z north. The picture looks west. Most of the land is laid out along the road instead: `s` is how
    /// far along it, toward the two friends, and `d` how far to its right, toward the water. It is a straight stretch with
    /// a wide bend at each end, so both ways of naming a spot can be worked out exactly.
    public sealed partial class Scream : PaintedPlace
    {
        public const string SceneId = "the-scream";

        const float Straight = 20f, Round = 170f, RoadHalf = 2.9f, RailAt = 2.75f, GateFrom = -13.4f, GateTo = -11.4f;
        /// The road leaves the picture 48 degrees left of its middle.
        static readonly Vector2 Along = new Vector2(-0.6691306f, -0.7431448f), Out = new Vector2(-0.7431448f, 0.6691306f);

        float water, jettyS, jettyLong, figureS, figureD;
        Vector3 light;

        protected override string SkyLook => "mu-sky";
        protected override string FloorLook => "mu-road";
        protected override string ShadeLook => "mu-shade";
        protected override Vector3 Light => light;
        protected override ArtShade.Piece[] Shaded => new[]
        {
            new ArtShade.Piece { middle = new Vector3(-2f, -4f, 0f), reach = 42f, deep = 260f },
            new ArtShade.Piece { middle = new Vector3(-45f, -14f, 50f), reach = 170f, deep = 560f },
            new ArtShade.Piece { middle = new Vector3(-45f, 6f, 50f), reach = 170f, deep = 120f },
        };

        public override void Ambient(out Color sky, out Color equator, out Color ground)
        {
            sky = new Color(0.42f, 0.26f, 0.20f);
            equator = new Color(0.34f, 0.25f, 0.20f);
            ground = new Color(0.12f, 0.11f, 0.12f);
        }

        protected override void Lay(ArtScene s)
        {
            water = -s.Layout("water_drop");
            jettyS = s.Layout("jetty_at");
            jettyLong = s.Layout("jetty_length");
            figureS = s.Layout("figure_along");
            figureD = s.Layout("figure_out");
            float up = s.Layout("light_height") * Mathf.Deg2Rad;
            light = new Vector3(-Mathf.Cos(up) * 0.94f, Mathf.Sin(up), Mathf.Cos(up) * 0.34f).normalized;
        }

        // ---- the sky ----

        // From the hills up. The first fifteen are read off the canvas, from its lowest band to its top edge; the rest is
        // ours, the same reds going on over the head and darkening where the bands wind in.
        static readonly string[] Bands =
        {
            "#d99a33", "#e0a63c", "#c8472f", "#cf5436", "#d8806a", "#b99a66", "#ddb14e", "#c9a56a", "#c23f2c", "#cf5a40",
            "#c7a27c", "#d9846c", "#c4452f", "#bfa27c", "#c5ab86", "#b83c2a", "#d6923e", "#a93526", "#c96a4a", "#8f2c24",
            "#cf8a3c", "#7c2622", "#a63a28", "#5a2028", "#8a2f26", "#3a1c2a", "#6e2624", "#241a2c",
        };

        protected override void Sky()
        {
            Shader.SetGlobalTexture("_ArtStrokes", Resources.Load<Texture2D>(ArtMaterials.Crayon));
            Shader.SetGlobalVectorArray("_MunchBand", Pigments(Bands));
            Shader.SetGlobalVector("_MunchLow", new Vector4(-Out.x, -Out.y, LowWest, LowEast));
            Shader.SetGlobalVector("_ArtMoonDir", root.TransformDirection(light));
            Shader.SetGlobalVector("_ArtMoonColor", new Color(1.00f, 0.86f, 0.68f).linear);
            Shader.SetGlobalVector("_ArtAir", new Color(0.52f, 0.44f, 0.40f).linear);
            var mist = ArtMaterials.Hex("#6b5a58").linear;
            Shader.SetGlobalVector("_ArtMist", new Vector4(mist.r, mist.g, mist.b, 0.00022f));
            ArtBreeze.Blow(root, 0.8f, -0.6f, 0.4f);
            var board = ArtMaterials.Hex("#b89f78").linear;
            Shader.SetGlobalVector("_ArtGround", new Vector4(board.r, board.g, board.b, 1f));
            Shader.SetGlobalVector("_ArtDusk", new Vector4(0.60f, 0.60f, 0.74f, 1f));
            Cry(0f, 0f, 0f);
        }

        // ---- where things are ----

        static Vector2 Spot(float s, float d)
        {
            float a = s, b = d;
            var past = Mathf.Abs(s) - Straight;
            if (past > 0f)
            {
                var turn = past / Round;
                a = Mathf.Sign(s) * (Straight + (Round + d) * Mathf.Sin(turn));
                b = (Round + d) * Mathf.Cos(turn) - Round;
            }
            return Along * a + Out * b;
        }

        /// The way the road runs there, and the way to the water.
        static Vector2 Way(float s, out Vector2 out_)
        {
            var turn = Mathf.Sign(s) * Mathf.Max(0f, Mathf.Abs(s) - Straight) / Round;
            float c = Mathf.Cos(turn), n = Mathf.Sin(turn);
            out_ = Along * n + Out * c;
            return Along * c - Out * n;
        }

        static void Off(float x, float z, out float s, out float d)
        {
            var p = new Vector2(x, z);
            float a = Vector2.Dot(p, Along), b = Vector2.Dot(p, Out), past = Mathf.Abs(a) - Straight;
            s = a;
            d = b;
            if (past <= 0f) return;
            s = Mathf.Sign(a) * (Straight + Round * Mathf.Atan2(past, b + Round));
            d = Mathf.Sqrt(past * past + (b + Round) * (b + Round)) - Round;
        }

        /// How far the shore is from the road: near on the left of the picture, where the water comes in under the road,
        /// and far on the right, where the land goes out in long curves.
        static float Shore(float s) => 76f + 128f * Smooth(118f, -52f, s) + 5f * Mathf.Sin(s * 0.055f) + 3f * Mathf.Sin(s * 0.13f + 1f);

        /// The dark hook of land in the middle of the water: 0 off it, 1 along its back.
        static float Hook(float x, float z)
        {
            Vector2 tip = new Vector2(-236f, 8f), root_ = new Vector2(-70f, 330f), along = root_ - tip;
            var t = Mathf.Clamp01(Vector2.Dot(new Vector2(x, z) - tip, along) / along.sqrMagnitude);
            // It bends as it goes, as a hook does.
            var middle = tip + along * t + new Vector2(-along.y, along.x).normalized * (34f * Mathf.Sin(t * 3.1416f));
            var wide = Mathf.Lerp(8f, 92f, Mathf.Pow(t, 1.2f));
            return Mathf.Clamp01(1f - (new Vector2(x, z) - middle).magnitude / wide);
        }

        /// The land itself, under the water too.
        float Earth(float x, float z)
        {
            Off(x, z, out var s, out var d);
            var shore = Shore(s);
            float y;
            if (d > RoadHalf)
            {
                var t = (d - RoadHalf) / (shore - RoadHalf);
                y = t < 1f ? water * (1f - Mathf.Pow(1f - t, 1.75f)) : water - Mathf.Min((d - shore) * 0.22f, 8f);
                // Long swells that run with the shore, and hummocks.
                var free = Smooth(4f, 26f, d) * (1f - Smooth(0.86f, 1f, t));
                y += free * (1.5f * Mathf.Sin(d * 0.13f + 1.6f * Mathf.Sin(s * 0.028f)) + (Noise(x * 0.09f, z * 0.09f, 4) - 0.5f) * 1.8f);
                y += (Noise(x * 0.5f, z * 0.5f, 7) - 0.5f) * 0.16f * Smooth(3.2f, 6f, d) * (1f - Smooth(0.9f, 0.98f, t));
            }
            else if (d < -RoadHalf)
            {
                var u = -d - RoadHalf;
                y = 48f * (1f - Mathf.Exp(-u / 78f)) + (Noise(x * 0.07f, z * 0.07f, 9) - 0.5f) * 3f * Smooth(3f, 20f, u) + (Noise(x * 0.45f, z * 0.45f, 11) - 0.5f) * 0.2f * Smooth(0f, 3f, u);
            }
            // Two ruts, and a crown between them.
            else y = -0.05f * Mathf.Exp(-Mathf.Pow((Mathf.Abs(d) - 0.95f) / 0.28f, 2f));
            var hook = Hook(x, z);
            if (hook > 0f) y = Mathf.Max(y, water - 1.5f + 8.5f * Mathf.Sqrt(hook));
            return y;
        }

        bool OnJetty(float s, float d) => Mathf.Abs(s - jettyS) < 1.25f && d > Shore(jettyS) - 5f && d < Shore(jettyS) + jettyLong;

        public override float Ground(float x, float z)
        {
            Off(x, z, out var s, out var d);
            if (OnJetty(s, d)) return water + 0.95f;
            return Mathf.Max(Earth(x, z), water);
        }

        protected override bool Walkable(float x, float z)
        {
            Off(x, z, out var s, out var d);
            return OnJetty(s, d) && d < Shore(jettyS) + jettyLong - 0.4f || Mathf.Abs(s) < 190f && d > -74f && d < Shore(s) - 1.2f;
        }

        /// Trodden ways: from the gate in the rail down to the jetty, and along the shore. Each point is along, then out.
        static readonly Vector2[] Down = { new Vector2(-12.4f, 2.4f), new Vector2(-13f, 7f), new Vector2(-24f, 30f), new Vector2(-4f, 60f), new Vector2(-31f, 96f), new Vector2(-16f, 128f), new Vector2(-40f, 160f), new Vector2(-45f, 196f) };

        static float FromPath(float s, float d)
        {
            var best = float.MaxValue;
            var p = new Vector2(s, d);
            for (var i = 0; i + 1 < Down.Length; i++)
            {
                var leg = Down[i + 1] - Down[i];
                best = Mathf.Min(best, (p - Down[i] - leg * Mathf.Clamp01(Vector2.Dot(p - Down[i], leg) / leg.sqrMagnitude)).magnitude);
            }
            return s > -48f && s < 90f ? Mathf.Min(best, Mathf.Abs(d - Shore(s) + 9f)) : best;
        }

        protected override int Underfoot(float x, float z)
        {
            Off(x, z, out var s, out var d);
            if (OnJetty(s, d)) return 2;
            return Mathf.Abs(d) < RoadHalf || FromPath(s, d) < 0.9f ? 1 : 0;
        }

        Vector3 On(float s, float d, float up = 0f)
        {
            var p = Spot(s, d);
            return new Vector3(p.x, Earth(p.x, p.y) + up, p.y);
        }

        // ---- the land ----

        protected override System.Action<ArtMesh>[] Parts(ArtScene s) => new System.Action<ArtMesh>[]
        {
            Slopes, Road, Water, Hills, Rail, m => Trees(m, 0), m => Trees(m, 1), Grass, m => { Jetty(m); Town(m); House(m); }, m => Easel(m, s, "mu-rail", "picture-the-scream", 0.735f, 0.91f),
        };

        /// Where the strokes of the land lie: along the road and the shore, swinging as they go. The bends keep their shape
        /// true, so a stroke is never stretched on the outside of one.
        static Vector2 Sweep(float s, float d)
        {
            var out_ = Round * Mathf.Log(Mathf.Max(0.12f, 1f + d / Round));
            return new Vector2(s + 7f * Mathf.Sin(d * 0.055f), out_ + 7f * Mathf.Sin(s * 0.048f + d * 0.022f) + 2.4f * Mathf.Sin(s * 0.14f - d * 0.05f));
        }

        void Slopes(ArtMesh m)
        {
            m.Zone("land");
            // Close together beside the road and wider down the slope.
            float[] Rows(float from, float to)
            {
                var rows = new List<float> { from };
                while (Mathf.Abs(rows[rows.Count - 1]) < Mathf.Abs(to))
                    rows.Add(rows[rows.Count - 1] + Mathf.Sign(to) * Mathf.Clamp(Mathf.Abs(rows[rows.Count - 1]) * 0.05f, 0.28f, 3.2f));
                return rows.ToArray();
            }
            // One row lies along the shore, wherever it goes, so that the water meets the land in a clean line.
            const float Middle = 140f;
            void Side(float[] rows)
            {
                float D(float s, float v)
                {
                    var row = rows[Mathf.RoundToInt(v * (rows.Length - 1))];
                    var shore = Shore(s);
                    return row <= RoadHalf ? row : row < Middle ? RoadHalf + (row - RoadHalf) * (shore - RoadHalf) / (Middle - RoadHalf) : shore + row - Middle;
                }
                m.Grid("mu-slope", 560, rows.Length - 1,
                    (u, v) => On(Mathf.Lerp(-330f, 330f, u), D(Mathf.Lerp(-330f, 330f, u), v)),
                    (u, v) => Sweep(Mathf.Lerp(-330f, 330f, u), D(Mathf.Lerp(-330f, 330f, u), v)),
                    p => Vector3.up,
                    (u, v) => Tint(Mathf.Lerp(-330f, 330f, u), D(Mathf.Lerp(-330f, 330f, u), v)));
            }
            var down = new List<float>(Rows(RoadHalf - 0.02f, Middle - 1f));
            down.RemoveAll(d => d > Middle - 1f);
            down.AddRange(new[] { Middle - 1f, Middle, Middle + 1f });
            // Out under the water, for the hook of land that comes up in the middle of it.
            for (var d = Middle + 4f; d < Middle + 250f; d += 3.4f) down.Add(d);
            Side(down.ToArray());
            Side(Rows(-RoadHalf + 0.02f, -140f));
        }

        /// Olive and buff on the right of the picture, blue-black in its middle, and paler where feet have gone.
        static Vector4 Tint(float s, float d)
        {
            var across = Sweep(s, d).y;
            var tone = 0.10f * Mathf.Sin(across * 0.55f) + 0.07f * Mathf.Sin(across * 1.31f + 1f);
            var blue = 0.86f * Smooth(8f, 44f, s) * Smooth(9f, 30f, d) + 0.5f * Smooth(0.7f, 0.95f, d / Shore(s));
            if (d < 0f) blue = 0.35f * Smooth(10f, 60f, -d);
            tone -= 0.16f * Mathf.Clamp01(blue);
            var worn = 1f - Smooth(0.4f, 1.3f, FromPath(s, d));
            return new Vector4(tone + 0.24f * worn, 0f, 0f, Mathf.Clamp01(blue) * (1f - worn));
        }

        void Road(ArtMesh m)
        {
            m.Zone("land");
            m.Grid("mu-road", 330, 14,
                (u, v) => On(Mathf.Lerp(-330f, 330f, u), Mathf.Lerp(-RoadHalf, RoadHalf, v)),
                (u, v) => new Vector2(Mathf.Lerp(-330f, 330f, u), Mathf.Lerp(-RoadHalf, RoadHalf, v)),
                p => Vector3.up,
                (u, v) => new Vector4(0.06f * Mathf.Sin(v * 29f) - 0.10f * Mathf.Exp(-Mathf.Pow((Mathf.Abs(Mathf.Lerp(-RoadHalf, RoadHalf, v)) - 0.95f) / 0.4f, 2f)), 0f, 0f, 0f));
        }

        void Water(ArtMesh m)
        {
            m.Zone("far water");
            float D(float s, float v) => Shore(s) - 5f + 1100f * v * v * v + 60f * v;
            m.Grid("mu-water", 220, 70,
                (u, v) =>
                {
                    var s = Mathf.Lerp(-330f, 330f, u);
                    var p = Spot(s, D(s, v));
                    return new Vector3(p.x, water, p.y);
                },
                (u, v) =>
                {
                    float s = Mathf.Lerp(-330f, 330f, u), d = D(s, v);
                    // The bands of the water follow its shore.
                    return new Vector2(1.5f * s + 9f * Mathf.Sin(d * 0.02f), 1.5f * Round * Mathf.Log(1f + d / Round) + 6f * Mathf.Sin(s * 0.05f + 0.6f));
                },
                p => Vector3.up,
                (u, v) =>
                {
                    float s = Mathf.Lerp(-330f, 330f, u), d = D(s, v);
                    var p = Spot(s, d);
                    var off = d - Shore(s);
                    var near = 1f - Smooth(2f, 26f, off + 6f * Mathf.Sin(s * 0.07f));
                    var by = Smooth(0.25f, 0f, 0.25f - Mathf.Max(Hook(p.x - 9f, p.y), Hook(p.x + 9f, p.y - 6f)));
                    var far = Smooth(380f, 620f, off);
                    // Three pale blue bands between the yellow ones, as he put them.
                    var band = Mathf.Max(Mathf.Exp(-Mathf.Pow((off - 62f) / 10f, 2f)), Mathf.Exp(-Mathf.Pow((off - 175f) / 26f, 2f)));
                    return new Vector4(0.05f * Mathf.Sin(off * 0.21f) - 0.10f * near, 0.3f, 0f, Mathf.Clamp01(Mathf.Max(Mathf.Max(near * 0.95f, by), Mathf.Max(far * 0.8f, band * 0.6f))));
                });
            // Where the water comes to the land: one pale line, now broad and now thin, and a second one behind it.
            for (var line = 0; line < 2; line++)
            {
                var k = line;
                m.Grid("mu-foam", 560, 2,
                    (u, v) =>
                    {
                        var s = Mathf.Lerp(-330f, 330f, u);
                        var wide = (k == 0 ? 0.55f : 0.22f) * (0.6f + 0.4f * Mathf.Sin(s * 0.31f + k));
                        var p = Spot(s, Shore(s) + (k == 0 ? -0.15f : 2.6f + 0.8f * Mathf.Sin(s * 0.17f)) + (v * 2f - 1f) * wide);
                        return new Vector3(p.x, Hook(p.x, p.y) > 0f ? water - 2f : Mathf.Max(Earth(p.x, p.y), water) + 0.05f, p.y);
                    },
                    (u, v) => new Vector2(Mathf.Lerp(-330f, 330f, u), v + k * 3f), p => Vector3.up, (u, v) => new Vector4(0f, 0.1f, 0f, 0f));
            }
        }

        // Degrees to the right of the picture's middle, then degrees above eye level. From -40 to 40 read off the canvas.
        static readonly float[] Crest = { -180f, 5f, -110f, 5.5f, -70f, 4.2f, -40f, 3.0f, -25f, 3.4f, -8f, 1.7f, 2f, 1.4f, 14f, 3.6f, 26f, 7.0f, 36f, 8.0f, 46f, 7.0f, 70f, 5f, 110f, 6f, 180f, 5f };
        static readonly float[] Low = { -180f, 1f, -70f, 1.6f, -40f, 0.9f, -20f, 0.7f, 0f, 0.4f, 16f, 0.9f, 32f, 2.8f, 45f, 3.6f, 80f, 2.4f, 180f, 1f };

        static float Rise(float[] table, float bearing)
        {
            for (var i = 0; i + 3 < table.Length; i += 2)
                if (bearing <= table[i + 2])
                {
                    var t = Mathf.InverseLerp(table[i], table[i + 2], bearing);
                    return Mathf.Lerp(table[i + 1], table[i + 3], t * t * (3f - 2f * t));
                }
            return table[table.Length - 1];
        }

        /// So many meters from the start, so many degrees to the right of the picture's middle.
        static Vector3 Bearing(float far, float right, float y = 0f) => new Vector3(-far * Mathf.Cos(right * Mathf.Deg2Rad), y, far * Mathf.Sin(right * Mathf.Deg2Rad));

        void Hills(ArtMesh m)
        {
            m.Zone("far hills");
            void Ridge(float far, float thick, float[] crest, float seed, float tone)
            {
                m.Grid("mu-hill", 360, 12,
                    (u, v) =>
                    {
                        var bearing = u * 360f - 180f;
                        var top = eye + far * Mathf.Tan((Rise(crest, bearing) + 0.12f * Mathf.Sin(u * 62f + seed)) * Mathf.Deg2Rad);
                        var fold = Mathf.Sin(u * 113f + seed + v * 2f) + 0.6f * Mathf.Sin(u * 201f - seed);
                        var away = v < 0.7f ? far - thick * (1f - v / 0.7f) + fold * thick * 0.07f * Mathf.Sin(v / 0.7f * 3.1416f) : far + thick * (v - 0.7f);
                        var y = v < 0.7f ? Mathf.Lerp(water - 3f, top, Mathf.Sin(v / 0.7f * 1.5708f)) : Mathf.Lerp(top, water, Mathf.Pow((v - 0.7f) / 0.3f, 2f));
                        return Bearing(away, bearing, y);
                    },
                    // Long level strokes that rise and fall together.
                    (u, v) => new Vector2(u * 6.2832f * far, v * thick * 1.2f + 26f * Mathf.Sin(u * 40f + v * 2f)),
                    p => Vector3.up,
                    (u, v) => new Vector4(tone + 0.10f * v, 0f, 0f, 0f));
            }
            Ridge(1180f, 260f, Crest, 1.3f, 0.02f);
            Ridge(860f, 90f, Low, 4.1f, -0.10f);
        }

        /// The rail along the drop: posts, a broad board on top that takes the sky's light, and two below it.
        void Rail(ArtMesh m)
        {
            m.Zone("land");
            const float Bay = 2.6f;
            for (var s = -84f; s < 118f; s += Bay)
            {
                var gate = s < GateTo && s + Bay > GateFrom;
                float a = s, b = s + Bay;
                void Post(float at)
                {
                    m.Tone = new Vector4((Hash(Mathf.RoundToInt(at * 7f), 0, 3) - 0.5f) * 0.12f, 0f, 0f, 0f);
                    var foot = On(at, RailAt, -0.3f);
                    Way(at, out var o);
                    m.Board("mu-rail", foot + Vector3.up * 0.72f, new Vector3(0.13f, 1.44f, 0.13f), Mathf.Atan2(o.x, o.y) * Mathf.Rad2Deg);
                }
                void Boards(float from, float to)
                {
                    if (to - from < 0.1f) return;
                    var mid = (from + to) * 0.5f;
                    var way = Way(mid, out _);
                    var yaw = Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg;
                    var p = On(mid, RailAt);
                    // Along a bend each board is a little longer than its bay, so the joints close.
                    var length = to - from + 0.04f;
                    void Board(string look, float y, float wide, float tall)
                    {
                        // Nothing hand-sawn is quite straight.
                        m.Tone = new Vector4((Hash(Mathf.RoundToInt(mid * 11f), Mathf.RoundToInt(y * 50f), 5) - 0.5f) * 0.14f, 0f, 0f, 0f);
                        m.Board(look, new Vector3(p.x, y, p.z), new Vector3(wide, tall, length), yaw);
                    }
                    Board("mu-rail", 1.08f, 0.19f, 0.13f);
                    Board("mu-lit", 1.155f, 0.21f, 0.03f);
                    Board("mu-rail", 0.70f, 0.07f, 0.17f);
                    Board("mu-rail", 0.27f, 0.07f, 0.19f);
                    Board("mu-ember", 0.375f, 0.09f, 0.025f);
                }
                Post(gate && a > GateFrom ? GateTo : a);
                if (!gate) Boards(a, b);
                else
                {
                    Boards(a, Mathf.Min(b, GateFrom));
                    Boards(Mathf.Max(a, GateTo), b);
                    if (a < GateFrom) Post(GateFrom);
                }
            }
            m.Tone = Vector4.zero;
        }

        /// True where a tree would stand between the start and what the canvas shows.
        bool Hides(Vector3 top)
        {
            var bearing = Mathf.Atan2(top.z, -top.x) * Mathf.Rad2Deg;
            var far = new Vector2(top.x, top.z).magnitude;
            return bearing > -60f && bearing < 47f && (top.y - eye) / far > -0.20f;
        }

        readonly List<Vector4> trunks = new List<Vector4>();

        void Trees(ArtMesh m, int part)
        {
            var random = new System.Random(1893 + part);
            float R(float from, float to) => Mathf.Lerp(from, to, (float)random.NextDouble());
            for (var i = 0; i < ArtLevel.Of(230, 0.6f); i++)
            {
                float s = R(-215f, 215f), d = part == 0 ? -R(9f, 118f) : R(14f, Shore(s) - 14f), tall = R(6.5f, 13.5f), thin = part == 0 ? 1f : 0.7f;
                bool on = random.NextDouble() < thin;
                var hook = part == 1 && i % 4 == 0;
                Vector3 foot;
                if (hook)
                {
                    var t = R(0.12f, 0.9f);
                    var p = Vector2.Lerp(new Vector2(-236f, 8f), new Vector2(-70f, 330f), t) + new Vector2(R(-1f, 1f), R(-1f, 1f)) * (30f * t) + new Vector2(-28f, -15f) * Mathf.Sin(t * 3.14f);
                    foot = new Vector3(p.x, Earth(p.x, p.y), p.y);
                    on = foot.y > water + 1.5f;
                    tall *= 0.7f;
                }
                else foot = On(s, d);
                var seed = random.Next(10000);
                float lean = R(-0.05f, 0.05f), lean2 = R(-0.05f, 0.05f), shade = R(-0.12f, 0.12f);
                if (!on || !hook && (FromPath(s, d) < 2.4f || Mathf.Abs(s - jettyS) < 26f && d > Shore(s) - 48f) || Hides(foot + Vector3.up * tall)) continue;
                Pine(m, foot, tall, new Vector3(lean, 0f, lean2), seed, shade, new Vector2(foot.x, foot.z).magnitude < 95f);
                lock (trunks) trunks.Add(new Vector4(foot.x, foot.y, foot.z, tall));
            }
        }

        /// A pine as he drew them by the shore at Åsgårdstrand: a bare red trunk that sways, and dark crowns laid one on
        /// another like slow smoke.
        void Pine(ArtMesh m, Vector3 foot, float tall, Vector3 lean, int seed, float shade, bool near)
        {
            m.Zone("soft trees");
            float Of(int k) => Hash(seed, k, 21);
            var top = foot + Vector3.up * (tall * 0.9f) + lean * tall;
            var bow = new Vector3(Of(1) - 0.5f, 0f, Of(2) - 0.5f) * (tall * 0.09f);
            m.Tone = new Vector4(shade, 0f, 0f, 0f);
            m.Limb("mu-trunk", foot - Vector3.up * 0.4f, top, tall * 0.021f + 0.05f, 0.04f, bow, near ? 9 : 5);
            var crowns = near ? 7 : 5;
            for (var k = 0; k < crowns; k++)
            {
                var v = Mathf.Lerp(0.40f, 1f, (k + 0.3f) / crowns);
                var wide = tall * 0.21f * (1.15f - v * 0.72f) * (0.75f + 0.5f * Of(k + 5));
                var turn = Of(k + 30) * 6.2832f;
                var at = Vector3.Lerp(foot, top, v) + bow * Mathf.Sin(v * 3.1416f) + new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn)) * (wide * 0.35f);
                m.Tone = new Vector4(shade + (Of(k + 60) - 0.5f) * 0.12f, 0.25f * v, 0f, 0f);
                m.Ball("mu-pine", at, new Vector3(wide, wide * 0.46f, wide * 0.92f), seed + k, 0.34f, false, near ? 8 : 5, near ? 14 : 8, new Vector2(wide * 6f, wide * 1.6f));
                if (near && k > 0) m.Limb("mu-trunk", Vector3.Lerp(foot, top, v - 0.05f) + bow * Mathf.Sin((v - 0.05f) * 3.1416f), at, 0.05f, 0.02f, Vector3.zero, 5);
            }
            m.Tone = Vector4.zero;
            if (near) m.Perches.Add(top + Vector3.up * (tall * 0.06f));
        }

        protected override IEnumerable<string> Solid()
        {
            var n = 0;
            foreach (var t in trunks)
            {
                var go = new GameObject("trunk");
                go.transform.SetParent(land, false);
                go.transform.localPosition = new Vector3(t.x, t.y + 1.5f, t.z);
                var post = go.AddComponent<CapsuleCollider>();
                post.radius = t.w * 0.021f + 0.05f;
                post.height = 4f;
                if (++n % 24 == 0) yield return "trunks";
            }
        }

        void Grass(ArtMesh m)
        {
            var random = new System.Random(63);
            float R(float from, float to) => Mathf.Lerp(from, to, (float)random.NextDouble());
            m.Zone("soft grass");
            for (var i = 0; i < ArtLevel.Of(15000); i++)
            {
                var s = 62f * Mathf.Pow(R(0f, 1f), 1.25f) * (random.Next(2) == 0 ? -1f : 1f);
                var hill = random.Next(3) == 0;
                var d = hill ? -RoadHalf - 0.1f - 16f * Mathf.Pow(R(0f, 1f), 1.8f) : RoadHalf + 0.15f + 34f * Mathf.Pow(R(0f, 1f), 1.8f);
                var bare = FromPath(s, d) < 0.8f;
                var blue = Tint(s, d).w;
                for (var b = 0; b < 4; b++)
                {
                    float s2 = s + R(-0.16f, 0.16f), d2 = d + R(-0.12f, 0.12f) * (Mathf.Abs(d) > RoadHalf + 0.3f ? 1f : 0f), tall = R(0.14f, 0.46f), yaw = R(0f, 6.2832f), lean = R(0.15f, 0.8f), tone = R(-0.35f, 0.3f);
                    if (bare) continue;
                    Blade(m, blue > R(0.2f, 0.9f) ? "mu-reed" : "mu-grass", On(s2, d2, -0.02f), tall, R(0.02f, 0.04f), yaw, lean, tone);
                }
            }
        }

        /// The jetty, with a rowing boat beside it.
        void Jetty(ArtMesh m)
        {
            m.Zone("land");
            var from = Shore(jettyS) - 5f;
            var way = Way(jettyS, out var out_);
            var yaw = Mathf.Atan2(out_.x, out_.y) * Mathf.Rad2Deg;
            var deck = water + 0.95f;
            Vector3 At(float side, float d, float y)
            {
                var p = Spot(jettyS, d) + way * side;
                return new Vector3(p.x, y, p.y);
            }
            for (var d = from; d < from + jettyLong + 5f; d += 0.24f)
            {
                m.Tone = new Vector4((Hash(Mathf.RoundToInt(d * 9f), 1, 6) - 0.5f) * 0.3f, 0f, 0f, 0f);
                m.Board("mu-plank", At(0f, d, deck - 0.03f), new Vector3(2.5f + 0.12f * Hash(Mathf.RoundToInt(d * 9f), 2, 6), 0.06f, 0.21f), yaw);
            }
            m.Tone = Vector4.zero;
            for (var d = from + 3f; d < from + jettyLong + 5f; d += 4.2f)
                for (var side = -1; side <= 1; side += 2)
                    m.Post("mu-rail", At(side * 1.15f, d, water - 3f), 0.12f, d > from + jettyLong ? 5f : 3.8f, 9, 0.10f);
        }

        /// Far off at the head of the fjord, the town he could see: a church and its roofs, no more than touches of paint.
        void Town(ArtMesh m)
        {
            m.Zone("far town");
            var random = new System.Random(1624);
            float R(float from, float to) => Mathf.Lerp(from, to, (float)random.NextDouble());
            for (var i = 0; i < 46; i++)
            {
                float right = R(24f, 44f), far = R(740f, 800f), w = R(9f, 20f), h = R(7f, 16f);
                var at = Bearing(far, right, water + 6f + 11f * Smooth(24f, 38f, right));
                m.Tone = new Vector4(R(-0.2f, 0.25f), 0f, 0f, 0f);
                m.Box("mu-town", at + Vector3.up * (h * 0.5f), new Vector3(w, h, w), right);
                m.Turned("mu-roof", at + Vector3.up * h, new[] { new Vector2(w * 0.74f, 0f), new Vector2(0.1f, w * 0.42f) }, 4);
            }
            var church = Bearing(745f, 34f, water + 14f);
            m.Tone = new Vector4(0.1f, 0f, 0f, 0f);
            m.Box("mu-town", church + Vector3.up * 11f, new Vector3(16f, 22f, 34f), 34f);
            m.Box("mu-town", church + Vector3.up * 19f, new Vector3(11f, 38f, 11f), 34f);
            m.Turned("mu-roof", church + Vector3.up * 38f, new[] { new Vector2(7.4f, 0f), new Vector2(3f, 9f), new Vector2(0.1f, 26f) }, 6);
            m.Tone = Vector4.zero;
        }

        /// The white house and the great round trees behind the pier, from his Girls on the Pier.
        void House(ArtMesh m)
        {
            var way = Way(jettyS, out var out_);
            Vector3 At(float side, float back, float up)
            {
                var p = Spot(jettyS, Shore(jettyS) - back) + way * side;
                return new Vector3(p.x, Earth(p.x, p.y) + up, p.y);
            }
            var yaw = Mathf.Atan2(out_.x, out_.y) * Mathf.Rad2Deg;
            var middle = At(13f, 27f, -0.4f);
            Vector3 O(float side, float y, float front) => middle + new Vector3(way.x, 0f, way.y) * side + new Vector3(out_.x, 0f, out_.y) * front + Vector3.up * y;
            m.Zone("land");
            m.Box("mu-white", O(0f, 3.1f, 0f), new Vector3(11f, 6.2f, 7.5f), yaw);
            for (var side = -1; side <= 1; side += 2)
            {
                m.Quad("mu-roof", O(-5.9f, 6f, side * 4.2f), O(5.9f, 6f, side * 4.2f), O(5.9f, 9f, 0f), O(-5.9f, 9f, 0f), O(0f, 40f, side * 30f));
                m.Quad("mu-roof", O(-5.9f, 6f, side * 4.2f), O(5.9f, 6f, side * 4.2f), O(5.9f, 9f, 0f), O(-5.9f, 9f, 0f), O(0f, 0f, 0f));
                m.Corner("mu-white", O(side * 5.5f, 6.1f, -3.75f), O(side * 5.5f, 6.1f, 3.75f), O(side * 5.5f, 8.8f, 0f), O(side * 30f, 7f, 0f));
            }
            m.Box("mu-rail", O(-2f, 9.2f, 0f), new Vector3(0.8f, 1.6f, 0.8f), yaw);
            for (var k = 0; k < 8; k++)
            {
                var at = O((k % 4 - 1.5f) * 2.6f, k < 4 ? 1.9f : 4.7f, 3.78f);
                var lit = k == 1 || k == 6 || k == 7;
                m.Box("mu-rail", at, new Vector3(1.05f, 1.45f, 0.06f), yaw);
                m.Box(lit ? "mu-window" : "mu-pane", at + new Vector3(out_.x, 0f, out_.y) * 0.03f, new Vector3(0.85f, 1.25f, 0.06f), yaw);
                if (lit) lock (lamps) lamps.Add(new Lamp { at = at + new Vector3(out_.x, 0f, out_.y) * 0.8f, color = new Color(1f, 0.72f, 0.3f) * 1.5f, reach = 9f });
            }
            // The trees: one round mass each, as on the canvas, where they are as large as the house.
            m.Zone("soft trees");
            for (var k = 0; k < 3; k++)
            {
                var foot = At(k == 0 ? 2.5f : k == 1 ? 23f : 29f, k == 0 ? 33f : 25f, 0f);
                var big = k == 2 ? 3.6f : 5.2f;
                m.Limb("mu-trunk", foot - Vector3.up * 0.4f, foot + Vector3.up * (big * 1.1f), 0.34f, 0.2f, Vector3.zero, 9);
                for (var c = 0; c < 5; c++)
                {
                    var a = c * 1.2566f;
                    m.Tone = new Vector4(0.05f * (c - 2), 0.1f, 0f, 0f);
                    m.Ball("mu-linden", foot + new Vector3(Mathf.Cos(a) * big * 0.32f, big * (1.35f + 0.16f * (c % 3)), Mathf.Sin(a) * big * 0.32f), new Vector3(big * 0.74f, big * 0.7f, big * 0.74f), 70 + c + k * 9, 0.14f, false, 12, 20, new Vector2(big * 4.6f, big * 2.2f));
                }
                m.Tone = Vector4.zero;
                lock (trunks) trunks.Add(new Vector4(foot.x, foot.y, foot.z, 14f));
            }
        }

        protected override void Gone()
        {
            Cry(0f, 0f, 0f);
            trunks.Clear();
            Vanish();
        }
    }
}
