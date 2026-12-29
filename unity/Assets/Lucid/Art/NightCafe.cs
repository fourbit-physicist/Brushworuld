using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Art
{
    /// The Night Café as a room to be in, ten past twelve and on: blood red and dull yellow under a green ceiling, the
    /// billiard table with its great shadow, four lamps, and whoever has nowhere else to sleep.
    ///
    /// x is to the right and z into the picture. Lengths come from the canvas, read as a picture plane along the back wall:
    /// the lines of both side walls meet at the height of his eyes, 1.6 m, a little to the right of where he stood, and that
    /// gives the room's width, its height and where each table is. The billiard table keeps to no such rule. He turned it so
    /// that the floor runs away under it, and here it is turned part of the way. What lies behind him is ours.
    public sealed partial class NightCafe : ArlesPlace
    {
        public const string SceneId = "night-cafe";

        const float Left = -0.94f, Right = 4.63f, Front = -4.2f, Back = 7.43f, High = 3.57f, Wainscot = 1.14f;
        const float Street = Front - 0.3f, HallBack = 10.4f, HallLeft = 0.1f, HallRight = 3.1f;
        const float WayLeft = 0.8f, WayRight = 1.71f, WayHigh = 2.4f, DoorLeft = 1.55f, DoorRight = 2.75f, DoorHigh = 2.5f;

        static readonly PaintedHouses.Trim Room = new PaintedHouses.Trim
        {
            wall = "nc-blood", frame = "nc-olive", shutter = "nc-olive", door = "nc-olive", pane = "nc-pane", window = "nc-lit", stone = "nc-olive", roof = "nc-roof", iron = "nc-iron",
        };
        static readonly PaintedHouses.Trim Hall = Room.Walled("nc-butter");
        static readonly PaintedHouses.Trim Night = new PaintedHouses.Trim
        {
            wall = "nc-dusk", frame = "nc-olive", shutter = "nc-green", door = "nc-green", pane = "nc-pane", window = "nc-lit", stone = "nc-duskstone", roof = "nc-roof", iron = "nc-iron",
        };
        static readonly PaintedHouses.Trim NightBlue = Night.Walled("nc-duskblue");

        static readonly Vector3 light = new Vector3(0.45f, 0.66f, -0.60f).normalized;

        protected override string Paint => "nc-";
        protected override float Lit => Glowing;
        protected override string SkyLook => "nc-sky";
        protected override string FloorLook => "nc-plank";
        protected override string ShadeLook => "nc-shade";
        protected override Vector3 Light => light;
        protected override ArtShade.Piece[] Shaded => new[]
        {
            new ArtShade.Piece { middle = new Vector3(2f, 1f, -10f), reach = 14f, deep = 50f },
            new ArtShade.Piece { middle = new Vector3(2f, 3f, -20f), reach = 44f, deep = 130f },
            new ArtShade.Piece { middle = new Vector3(2f, 3f, -20f), reach = 44f, deep = 40f },
        };

        public override void Ambient(out Color sky, out Color equator, out Color ground)
        {
            sky = new Color(0.20f, 0.36f, 0.28f);
            equator = new Color(0.48f, 0.26f, 0.16f);
            ground = new Color(0.46f, 0.38f, 0.16f);
        }

        protected override void Lay(ArtScene s) { }

        static readonly string[] Blues = { "#081238", "#0c1c50", "#12306c", "#1c4884", "#386c9c", "#7ca0a8" };

        protected override void Sky()
        {
            Shader.SetGlobalTexture("_ArtStrokes", Resources.Load<Texture2D>(ArtMaterials.Strokes));
            var stars = new Vector4[64];
            for (var i = 0; i < stars.Length; i++)
            {
                float up = Mathf.Lerp(0.12f, 0.95f, Hash(i, 1, 70)), a = Hash(i, 2, 70) * 6.2832f, r = Mathf.Sqrt(1f - up * up);
                var d = new Vector3(Mathf.Cos(a) * r, up, Mathf.Sin(a) * r);
                stars[i] = new Vector4(d.x, d.y, d.z, Mathf.Lerp(0.18f, 0.42f, Hash(i, 3, 70)) * Mathf.Deg2Rad);
            }
            Shader.SetGlobalVectorArray("_CafeStar", stars);
            Shader.SetGlobalVectorArray("_CafeBlue", Pigments(Blues));
            Shader.SetGlobalVector("_ArtMoonDir", root.TransformDirection(light));
            Shader.SetGlobalVector("_ArtMoonColor", new Color(0.50f, 0.62f, 0.80f).linear);
            Shader.SetGlobalVector("_ArtAir", new Color(0.26f, 0.32f, 0.36f).linear);
            var mist = ArtMaterials.Hex("#101f4c").linear;
            Shader.SetGlobalVector("_ArtMist", new Vector4(mist.r, mist.g, mist.b, 0.0030f));
            ArtBreeze.Blow(root, 0.4f, 0.6f, 0.2f);
            // Under those lamps a shadow is olive, and not blue.
            var shade = new Color(0.62f, 0.60f, 0.40f).linear;
            Shader.SetGlobalVector("_ArtDusk", new Vector4(shade.r, shade.g, shade.b, 1f));
        }

        // ---- where one can be ----

        static bool In(float x, float z, float x0, float x1, float z0, float z1) => x > x0 && x < x1 && z > z0 && z < z1;
        static bool Indoors(float x, float z) => In(x, z, Left - 0.2f, Right + 0.2f, Street, HallBack);
        /// For a test: whether a spot is under the café's roof.
        public static bool Under(Vector3 at) => Indoors(at.x, at.z) && at.y < High;

        const float Deck = 0.1f;
        /// The street lies a step lower than the floor.
        public override float Ground(float x, float z) => Indoors(x, z) || In(x, z, DoorLeft - 0.3f, DoorRight + 0.3f, Street - 0.45f, Street + 0.01f) ? 0f : -Deck;

        protected override bool Walkable(float x, float z) => Open(x, z);

        public bool Open(float x, float z)
        {
            const float Side = 0.3f;
            if (z > Street - 0.35f)
            {
                var ok = In(x, z, Left + Side, Right - Side, Front + Side, Back - Side)
                    || In(x, z, DoorLeft + 0.27f, DoorRight - 0.27f, Street - 0.4f, Front + 0.4f)
                    || In(x, z, WayLeft + 0.2f, WayRight - 0.2f, Back - 0.4f, Back + 0.6f) || In(x, z, HallLeft + Side, HallRight - Side, Back + 0.45f, HallBack - Side);
                if (!ok) return false;
            }
            else if (!In(x, z, -15f, 21f, -34f, 0f)) return false;
            foreach (var b in Solid_)
                if (In(x, z, b.x - 0.22f, b.y + 0.22f, b.z - 0.22f, b.w + 0.22f)) return false;
            foreach (var p in inWay)
                if ((x - p.x) * (x - p.x) + (z - p.y) * (z - p.y) < p.z * p.z) return false;
            var on = OnCloth(new Vector3(x, 0f, z));
            return Mathf.Abs(on.x) > HalfWide + 0.26f || Mathf.Abs(on.z) > HalfLong + 0.26f;
        }

        /// The bar and the benches along the walls: x from and to, z from and to.
        static readonly Vector4[] Solid_ = { new Vector4(1.80f, 3.20f, 6.62f, Back), new Vector4(2.45f, 3.1f, 8.6f, 9.7f), new Vector4(2.78f, 2.84f, Front, Front + 1.16f) };
        readonly List<Vector3> inWay = new List<Vector3>();

        protected override int Underfoot(float x, float z) => Indoors(x, z) ? 1 : 0;

        // ---- what stands in it ----

        /// A marble-topped table: where its middle is, how wide and how deep, and which way it is turned.
        struct Board { public float x, z, wide, deep, yaw, high; public string top; }
        static readonly Board[] Tables =
        {
            new Board { x = -0.42f, z = 1.80f, wide = 0.78f, deep = 0.55f, high = 0.73f }, new Board { x = -0.42f, z = 2.95f, wide = 0.82f, deep = 0.52f, high = 0.73f }, new Board { x = -0.50f, z = 4.72f, wide = 0.66f, deep = 0.55f, high = 0.73f },
            new Board { x = 0.10f, z = 6.72f, wide = 0.72f, deep = 0.55f, high = 0.73f }, new Board { x = 4.02f, z = 5.72f, wide = 0.62f, deep = 0.9f, high = 0.73f }, new Board { x = 4.02f, z = 4.18f, wide = 0.64f, deep = 0.9f, high = 0.73f },
            new Board { x = 3.72f, z = 2.55f, wide = 1.10f, deep = 0.62f, high = 0.73f }, new Board { x = 3.92f, z = 6.95f, wide = 1.0f, deep = 0.6f, high = 0.80f, top = "nc-scarlet" },
            new Board { x = -0.38f, z = -2.6f, wide = 0.7f, deep = 0.9f, high = 0.73f }, new Board { x = 4.0f, z = -2.5f, wide = 0.7f, deep = 0.9f, high = 0.73f },
        };

        /// Chairs, each at x, z, which way it faces, and whose it is: 0 nobody's.
        static readonly Vector4[] Chairs =
        {
            new Vector4(0.42f, 0.98f, 318f, 0f), new Vector4(-0.36f, 1.12f, 12f, 0f), new Vector4(0.32f, 2.36f, 262f, 0f), new Vector4(-0.50f, 5.36f, 180f, 1f), new Vector4(-0.45f, 6.76f, 90f, 2f), new Vector4(0.02f, 6.08f, 8f, 3f),
            new Vector4(0.72f, 6.58f, 272f, 0f), new Vector4(3.98f, 4.95f, 176f, 0f), new Vector4(3.38f, 4.02f, 84f, 0f), new Vector4(3.95f, 3.36f, 2f, 0f), new Vector4(3.62f, 3.20f, 182f, 4f), new Vector4(3.08f, 2.0f, 40f, 0f), new Vector4(3.98f, 1.90f, 356f, 5f),
            new Vector4(-0.38f, -1.86f, 180f, 0f), new Vector4(0.28f, -2.65f, 270f, 0f), new Vector4(3.36f, -2.5f, 90f, 0f), new Vector4(4.0f, -1.76f, 180f, 0f), new Vector4(4.0f, -3.25f, 0f, 0f),
        };

        static readonly Vector3 StoveAt = new Vector3(0.02f, 0f, 3.98f), HostAt = new Vector3(3.02f, 0f, 5.05f), BarTop = new Vector3(2.5f, 1.12f, 7.0f), ClockAt = new Vector3(1.75f, 2.94f, Back - 0.10f);
        /// Four lamps, each at its flame: over the billiard table, before the bar, over the couple, and by the arched mirror.
        static readonly Vector3[] Lights = { new Vector3(1.78f, 2.36f, 3.62f), new Vector3(3.05f, 2.24f, 6.05f), new Vector3(0.16f, 2.26f, 6.10f), new Vector3(3.98f, 2.26f, 3.72f) };
        static readonly Vector3[] Gaslights = { new Vector3(-3.4f, 3.3f, -10.2f), new Vector3(8.6f, 3.3f, -13.5f) };

        /// The top of whatever stands under a point, so that what is let go stays on it.
        float? Top(Vector3 at)
        {
            var on = OnCloth(at);
            if (Mathf.Abs(on.x) < HalfWide && Mathf.Abs(on.z) < HalfLong && at.y > Cloth - 0.12f) return Cloth;
            foreach (var t in Tables)
                if (Mathf.Abs(at.x - t.x) < t.wide * 0.5f && Mathf.Abs(at.z - t.z) < t.deep * 0.5f && at.y > t.high - 0.12f) return t.high;
            if (In(at.x, at.z, 1.78f, 3.22f, 6.6f, Back) && at.y > BarTop.y - 0.12f) return BarTop.y;
            if ((new Vector2(at.x, at.z) - new Vector2(StoveAt.x, StoveAt.z)).sqrMagnitude < 0.08f && at.y > 0.8f) return 0.93f;
            return null;
        }

        protected override System.Action<ArtMesh>[] Parts(ArtScene s)
        {
            inWay.Clear();
            Sow();
            foreach (var t in Tables)
            {
                // Two circles along its longer side.
                float d = Mathf.Abs(t.wide - t.deep) * 0.5f, r = Mathf.Min(t.wide, t.deep) * 0.5f + 0.16f;
                foreach (var k in new[] { -1f, 1f }) inWay.Add(t.wide > t.deep ? new Vector3(t.x + k * d, t.z, r) : new Vector3(t.x, t.z + k * d, r));
            }
            // A chair nobody sits on is as solid as one that is taken, and a little narrower.
            foreach (var c in Chairs) inWay.Add(new Vector3(c.x, c.y, c.w > 0f ? 0.38f : 0.34f));
            inWay.Add(new Vector3(StoveAt.x, StoveAt.z, 0.46f));
            inWay.Add(new Vector3(HostAt.x, HostAt.z, 0.36f));
            foreach (var g in Gaslights) inWay.Add(new Vector3(g.x, g.z, 0.4f));
            foreach (var t in Trees) inWay.Add(new Vector3(t.x, t.y, 0.55f));
            var easel = s.At("painting");
            inWay.Add(new Vector3(easel.x, easel.z, 0.55f));
            var parts = new List<System.Action<ArtMesh>> { Floor, Walls, Overhead, Bar, Billiard, Furniture, Stove, OnWalls, Fixtures, Behind, Outside, Square, Far, Heavens, m => { m.Own = 0.55f; Easel(m, s, "nc-chair", "picture-night-cafe", 0.92f, 0.724f); } };
            for (var i = 0; i < Trees.Length; i++)
            {
                var n = i;
                parts.Add(m => Tree(m, Trees[n], n));
            }
            return parts.ToArray();
        }

        // ---- the room ----

        /// What the lamps leave alone: the color each thing has by itself.
        const float Glowing = 0.40f;

        /// Where the billiard table's shadow begins and ends along a line of the floor at `x`. He drew it far larger than the table.
        static bool Shadow(float x, out float from, out float to)
        {
            Vector3 at = OnCloth(new Vector3(x + 0.10f, 0f, 0.42f)), way = Quaternion.Inverse(Turned_) * Vector3.forward;
            from = -99f;
            to = 99f;
            for (var axis = 0; axis < 3; axis += 2)
            {
                float most = axis == 0 ? HalfWide + 0.30f : HalfLong + 0.34f, a = (-most - at[axis]) / way[axis], b = (most - at[axis]) / way[axis];
                from = Mathf.Max(from, Mathf.Min(a, b));
                to = Mathf.Min(to, Mathf.Max(a, b));
            }
            if (to > from) return true;
            from = to = (from + to) * 0.5f;
            return false;
        }

        void Floor(ArtMesh m)
        {
            m.Zone("land");
            m.Own = Glowing;
            m.Quad("nc-joint", V(Left - 0.1f, -0.014f, Street), V(Left - 0.1f, -0.014f, HallBack), V(Right + 0.1f, -0.014f, HallBack), V(Right + 0.1f, -0.014f, Street), V(1f, 9f, 0f));
            const float Wide = 0.165f;
            var n = 0;
            for (var x = Left; x < Right - 0.01f; x += Wide)
            {
                n++;
                float x0 = x, w = Mathf.Min(Wide, Right - x) - 0.009f, tone = (Hash(n, 1, 3) - 0.5f) * 0.30f, deep = x > HallLeft && x < HallRight ? HallBack : Back;
                bool one = Shadow(x0, out var a0, out var b0), two = Shadow(x0 + w, out var a1, out var b1);
                // Each board bends a little and wears a tone of its own. It is cut where the shadow's edge crosses it.
                void Plank(string look, float z0, float z1, float y0, float y1)
                {
                    m.Grid(look, Mathf.Max(1, Mathf.CeilToInt((Mathf.Max(y0, y1) - Mathf.Min(z0, z1)) / 0.35f)), 2, (u, v) => V(x0 + v * w, 0.0025f * Mathf.Sin(v * Mathf.PI), Mathf.Lerp(Mathf.Lerp(z0, z1, v), Mathf.Lerp(y0, y1, v), u)),
                        (u, v) => new Vector2(Mathf.Lerp(Mathf.Lerp(z0, z1, v), Mathf.Lerp(y0, y1, v), u) + n * 0.37f, v * w * 2.2f + n * 0.53f), p => Vector3.up,
                        (u, v) => new Vector4(tone + (Noise(n * 3.1f, Mathf.Lerp(z0, y0, u) * 0.7f, 5) - 0.5f) * 0.24f, 0f, 0f, 0f));
                }
                if (one || two)
                {
                    Plank("nc-plank", Street, Street, a0, a1);
                    Plank("nc-shadow", a0, a1, b0, b1);
                    Plank("nc-plank", b0, b1, deep, deep);
                }
                else Plank("nc-plank", Street, Street, deep, deep);
                // Long strokes of green and orange run down the boards, all toward the far wall.
                for (var k = 0; k < 9; k++)
                {
                    float at = x0 + Mathf.Lerp(0.02f, w - 0.02f, Hash(n, k, 31)), z0 = Mathf.Lerp(Street + 0.1f, deep - 1.6f, Hash(n, k, 32)), far = Mathf.Lerp(0.35f, 1.5f, Hash(n, k, 33)), half = Mathf.Lerp(0.004f, 0.010f, Hash(n, k, 34));
                    if (z0 < b0 + 0.02f && z0 + far > a0 - 0.02f && (one || two)) continue;
                    m.Grid(k % 3 == 0 ? "nc-streak" : k % 3 == 1 ? "nc-streakgreen" : "nc-streakpale", 5, 1, (u, v) => V(at + (v - 0.5f) * 2f * half * Mathf.Sin(Mathf.Lerp(0.35f, 2.79f, u)) + 0.006f * Mathf.Sin(u * 5f + k), 0.0042f, z0 + u * far),
                        (u, v) => new Vector2(u * far + k, v * half * 3f), p => Vector3.up, (u, v) => new Vector4((Hash(n, k, 35) - 0.5f) * 0.4f, 0f, 0f, 0f));
                }
            }
        }

        static List<PaintedHouses.Hole> None => new List<PaintedHouses.Hole>();

        // Two windows on the square, from the floor of the room up.
        static readonly Vector4[] Windows = { new Vector4(-0.55f, 0.85f, 0.95f, 2.55f), new Vector4(3.35f, 4.35f, 0.95f, 2.55f) };

        static List<PaintedHouses.Hole> FrontHoles(float right, bool turned)
        {
            var holes = new List<PaintedHouses.Hole>();
            float At(float a, float b) => turned ? right - b : a - right;
            foreach (var w in Windows) holes.Add(new PaintedHouses.Hole { x = At(w.x, w.y), y = w.z, w = w.y - w.x, h = w.w - w.z, through = true, deep = 0.15f });
            holes.Add(new PaintedHouses.Hole { x = At(DoorLeft, DoorRight), y = 0f, w = DoorRight - DoorLeft, h = DoorHigh, door = true, through = true, deep = 0.15f });
            return holes;
        }

        void Walls(ArtMesh m)
        {
            m.Zone("land");
            m.Own = Glowing;
            var h = new PaintedHouses(m) { Sunk = 0.05f };
            h.Face(Room, V(Right, 0f, Front), Vector3.left, Vector3.forward, Right - Left, High, FrontHoles(Right, true), 3, "nc-wainscot", Wainscot);
            h.Face(Room, V(Left, 0f, Front), Vector3.forward, Vector3.right, Back - Front, High, None, 4, "nc-wainscot", Wainscot);
            h.Face(Room, V(Left, 0f, Back), Vector3.right, Vector3.back, Right - Left, High, new List<PaintedHouses.Hole> { new PaintedHouses.Hole { x = WayLeft - Left, y = 0f, w = WayRight - WayLeft, h = WayHigh, door = true, through = true } }, 5, "nc-wainscot", Wainscot);
            h.Face(Room, V(Right, 0f, Back), Vector3.back, Vector3.left, Back - Front, High, None, 6, "nc-wainscot", Wainscot);
            // The wainscot's boards lie level, one over the other, and a rail runs along the top.
            void Boards(Vector3 a, Vector3 b, Vector3 in_)
            {
                var yaw = Mathf.Atan2(-(b - a).z, (b - a).x) * Mathf.Rad2Deg;
                var far = (b - a).magnitude;
                for (var k = 0; k < 7; k++)
                {
                    m.Tone = new Vector4((Hash(k, (int)(a.x * 9f + a.z * 5f), 8) - 0.5f) * 0.34f, 0f, 0f, 0f);
                    m.Board("nc-wainscot", (a + b) * 0.5f + Vector3.up * (0.09f + k * 0.155f) + in_ * 0.012f, new Vector3(far, 0.146f, 0.024f), yaw);
                }
                m.Tone = Vector4.zero;
                m.Board("nc-olive", (a + b) * 0.5f + Vector3.up * (Wainscot + 0.01f) + in_ * 0.02f, new Vector3(far, 0.035f, 0.05f), yaw);
            }
            Boards(V(Left, 0f, Front), V(Left, 0f, Back), Vector3.right);
            Boards(V(Right, 0f, Front), V(Right, 0f, Back), Vector3.left);
            Boards(V(Left, 0f, Back), V(WayLeft, 0f, Back), Vector3.back);
            Boards(V(WayRight, 0f, Back), V(Right, 0f, Back), Vector3.back);
            Boards(V(DoorRight, 0f, Front), V(Right, 0f, Front), Vector3.forward);
            Boards(V(Left, 0f, Front), V(DoorLeft, 0f, Front), Vector3.forward);
            // His dark lines where the walls meet, and the green that comes down over the doorway.
            foreach (var c in new[] { V(Left, 0f, Front), V(Left, 0f, Back), V(Right, 0f, Front), V(Right, 0f, Back) }) m.Bar("nc-line", c, c + Vector3.up * High, 0.026f);
            m.Board("nc-deepgreen", V(1.55f, 3.08f, Back - 0.03f), new Vector3(1.86f, 0.98f, 0.06f));
            m.Board("nc-line", V(2.50f, 3.08f, Back - 0.035f), new Vector3(0.03f, 0.98f, 0.075f));
            m.Board("nc-line", V(0.62f, 3.08f, Back - 0.035f), new Vector3(0.03f, 0.98f, 0.075f));
            m.Board("nc-ceiling", V(2.60f, 3.08f, Back - 0.03f), new Vector3(0.18f, 0.98f, 0.055f));
            m.Board("nc-olive", V(1.25f, WayHigh + 0.09f, Back - 0.03f), new Vector3(1.12f, 0.2f, 0.07f));
            // The panes of the two windows are only their bars: the night stands open behind them.
            foreach (var w in Windows)
            {
                float mid = (w.x + w.y) * 0.5f, y = (w.z + w.w) * 0.5f;
                m.Board("nc-olive", V(mid, y, Front - 0.15f), new Vector3(0.06f, w.w - w.z, 0.05f));
                for (var k = 1; k < 3; k++) m.Board("nc-olive", V(mid, Mathf.Lerp(w.z, w.w, k / 3f), Front - 0.15f), new Vector3(w.y - w.x, 0.04f, 0.045f));
            }
        }

        void Overhead(ArtMesh m)
        {
            m.Zone("land");
            m.Own = Glowing;
            m.Grid("nc-ceiling", 14, 28, (u, v) => V(Mathf.Lerp(Left, Right, u), High, Mathf.Lerp(Front, Back, v)), (u, v) => new Vector2(u * 5.6f, v * 11.6f), p => Vector3.down, (u, v) => new Vector4((Noise(u * 6f, v * 12f, 9) - 0.5f) * 0.3f, 0f, 0f, 0f));
            foreach (var x in new[] { Left, Right }) m.Bar("nc-line", V(x, High - 0.012f, Front), V(x, High - 0.012f, Back), 0.024f);
            foreach (var z in new[] { Front, Back }) m.Bar("nc-line", V(Left, High - 0.012f, z), V(Right, High - 0.012f, z), 0.024f);
        }

        void Bottle(ArtMesh m, Vector3 at, int seed)
        {
            m.Tone = new Vector4((Hash(seed, 1, 6) - 0.5f) * 0.4f, 0f, 0f, 0f);
            float k = 0.92f + 0.2f * Hash(seed, 2, 6);
            m.Turned(Hash(seed, 3, 6) < 0.6f ? "nc-bottle" : "nc-bottledark", at, new[] { W(0.036f, 0f), W(0.038f, 0.02f), W(0.037f, 0.17f * k), W(0.014f, 0.225f * k), W(0.014f, 0.29f * k), W(0.001f, 0.292f * k) }, 11);
            m.Tone = Vector4.zero;
        }

        void Bar(ArtMesh m)
        {
            m.Zone("land");
            m.Own = Glowing + 0.08f;
            m.Board("nc-bar", V(2.5f, 0.60f, 7.02f), new Vector3(1.36f, 1.0f, 0.72f));
            m.Board("nc-line", V(2.5f, 0.05f, 7.02f), new Vector3(1.42f, 0.1f, 0.78f));
            m.Board("nc-barpale", V(2.5f, 1.095f, 7.0f), new Vector3(1.46f, 0.05f, 0.82f));
            foreach (var x in new[] { 1.86f, 3.14f }) m.Board("nc-barpale", V(x, 0.6f, 6.65f), new Vector3(0.05f, 0.96f, 0.03f));
            m.Board("nc-barpale", V(2.5f, 0.98f, 6.65f), new Vector3(1.24f, 0.05f, 0.03f));
            m.Board("nc-barpale", V(2.5f, 0.18f, 6.65f), new Vector3(1.24f, 0.05f, 0.03f));
            for (var k = 0; k < 30; k++)
            {
                if (k % 15 == 7) continue;
                Bottle(m, V(1.90f + (k % 15) * 0.084f + 0.02f * Hash(k, 1, 4), BarTop.y, 7.06f + (k / 15) * 0.16f + 0.05f * Hash(k, 2, 4)), k);
            }
            // The pink flowers, the only tender thing in the room.
            var foot = V(2.48f, BarTop.y, 6.86f);
            m.Turned("nc-vase", foot, new[] { W(0.05f, 0f), W(0.075f, 0.05f), W(0.07f, 0.12f), W(0.032f, 0.19f), W(0.045f, 0.25f), W(0.03f, 0.245f) }, 16);
            for (var k = 0; k < 74; k++)
            {
                float up = Mathf.Lerp(-0.35f, 1f, (k + 0.5f) / 74f), a = k * 2.4f, r = Mathf.Sqrt(1f - up * up);
                var way = V(Mathf.Cos(a) * r, up, Mathf.Sin(a) * r);
                var at = foot + Vector3.up * 0.40f + Vector3.Scale(way, V(0.20f, 0.155f, 0.17f)) * Mathf.Lerp(0.86f, 1.04f, Hash(k, 3, 4));
                m.Tone = new Vector4((Hash(k, 4, 4) - 0.5f) * 0.5f, 0f, 0f, 0f);
                if (k % 5 == 4) m.Ball("nc-leaf", at, V(0.036f, 0.014f, 0.030f), k, 0.3f, false, 4, 7);
                else
                    for (var q = 0; q < 5; q++)
                    {
                        // A blossom of five petals that opens outward.
                        Vector3 side = Vector3.Cross(way, Vector3.up + Vector3.right * 0.1f).normalized, over = Vector3.Cross(side, way), to = side * Mathf.Cos(q * 1.2566f + k) + over * Mathf.Sin(q * 1.2566f + k);
                        m.Ball(k % 3 == 0 ? "nc-rosepale" : "nc-rose", at + to * 0.021f + way * 0.004f, V(0.019f, 0.017f, 0.019f), k + q, 0.25f, false, 4, 6);
                    }
            }
            m.Tone = Vector4.zero;
            for (var k = 0; k < 7; k++) m.Limb("nc-leaf", foot + Vector3.up * 0.2f, foot + V(0.10f * Mathf.Cos(k), 0.36f, 0.09f * Mathf.Sin(k)), 0.005f, 0.004f, Vector3.zero, 5);
        }

        void Furniture(ArtMesh m)
        {
            m.Zone("land");
            m.Own = Glowing + 0.05f;
            for (var i = 0; i < Tables.Length; i++)
            {
                var t = Tables[i];
                m.Tone = new Vector4((Hash(i, 1, 9) - 0.5f) * 0.14f, 0f, 0f, 0f);
                m.Board(t.top ?? "nc-marble", V(t.x, t.high - 0.017f, t.z), new Vector3(t.wide, 0.034f, t.deep));
                m.Tone = Vector4.zero;
                m.Board("nc-line", V(t.x, t.high - 0.043f, t.z), new Vector3(t.wide - 0.05f, 0.02f, t.deep - 0.05f));
                foreach (var a in new[] { -1f, 1f })
                    foreach (var b in new[] { -1f, 1f })
                    {
                        var top = V(t.x + a * (t.wide * 0.5f - 0.06f), t.high - 0.05f, t.z + b * (t.deep * 0.5f - 0.06f));
                        if (t.top != null) m.Board("nc-chair", V(top.x, top.y * 0.5f, top.z), new Vector3(0.05f, top.y, 0.05f));
                        else m.Limb("nc-iron", top, V(top.x + a * 0.02f, 0f, top.z + b * 0.02f), 0.013f, 0.012f, V(-a * 0.02f, 0f, 0f), 7);
                    }
            }
            foreach (var c in Chairs) Rush(m, V(c.x, 0f, c.y), c.z);
            // Bottles and glasses where he put them. The ones nearest the person can be picked up, and are not here.
            Vector3 On(int t, float x, float z) => V(Tables[t].x + x, Tables[t].high, Tables[t].z + z);
            Bottle(m, On(1, -0.28f, 0.10f), 40);
            Bottle(m, On(0, -0.14f, 0.12f), 41);
            Bottle(m, On(3, 0.06f, 0.12f), 42);
            Bottle(m, On(5, 0.05f, 0.10f), 43);
            m.Turned("nc-glass", On(0, -0.27f, 0.15f), new[] { W(0.045f, 0f), W(0.055f, 0.04f), W(0.05f, 0.13f), W(0.022f, 0.19f), W(0.030f, 0.23f), W(0.02f, 0.228f) }, 14);
            foreach (var at in new[] { On(3, -0.12f, -0.05f), On(5, -0.12f, 0.0f), On(6, 0.34f, -0.10f), On(4, 0f, 0.1f) }) Tumbler(m, at, (int)(at.z * 10f));
        }

        void Tumbler(ArtMesh m, Vector3 at, int seed)
        {
            // What is left in it shows below, and clear glass above.
            m.Turned(seed % 2 == 0 ? "nc-wine" : "nc-absinthe", at, new[] { W(0.030f, 0f), W(0.034f, 0.012f), W(0.0372f, 0.050f), W(0.034f, 0.051f), W(0.001f, 0.051f) }, 15);
            m.Turned("nc-glass", at + Vector3.up * 0.050f, new[] { W(0.0372f, 0f), W(0.040f, 0.045f), W(0.0385f, 0.046f), W(0.0355f, 0.002f) }, 15);
        }

        /// The café's own chair: bent posts of orange wood, two curved slats, a woven seat.
        void Rush(ArtMesh m, Vector3 at, float yaw)
        {
            var turn = Quaternion.Euler(0f, yaw, 0f);
            Vector3 L(float x, float y, float z) => at + turn * new Vector3(x, y, z);
            m.Tone = new Vector4((Hash((int)(at.x * 31f), (int)(at.z * 17f), 4) - 0.5f) * 0.3f, 0f, 0f, 0f);
            m.Board("nc-rush", L(0f, 0.445f, 0f), new Vector3(0.38f, 0.035f, 0.36f), yaw);
            // The weave runs in from its four sides to the middle.
            for (var k = 0; k < 4; k++)
            {
                var t = Quaternion.Euler(0f, yaw + k * 90f, 0f);
                for (var q = 0; q < 4; q++) m.Bar("nc-rush", at + t * V(-0.17f + q * 0.045f, 0.468f, 0.165f - q * 0.045f), at + t * V(0.17f - q * 0.045f, 0.468f, 0.165f - q * 0.045f), 0.022f);
            }
            for (var s = -1; s <= 1; s += 2)
            {
                m.Limb("nc-chair", L(s * 0.17f, 0.49f, 0.16f), L(s * 0.185f, 0f, 0.185f), 0.019f, 0.015f, Vector3.zero, 8);
                m.Limb("nc-chair", L(s * 0.165f, 0.93f, -0.25f), L(s * 0.17f, 0.45f, -0.175f), 0.018f, 0.020f, turn * V(0f, 0f, 0.03f), 8);
                m.Limb("nc-chair", L(s * 0.17f, 0.46f, -0.175f), L(s * 0.18f, 0f, -0.22f), 0.020f, 0.016f, turn * V(0f, 0f, 0.015f), 8);
                foreach (var y in new[] { 0.16f, 0.29f }) m.Limb("nc-chair", L(s * 0.178f, y, 0.175f), L(s * 0.175f, y, -0.19f), 0.010f, 0.010f, Vector3.zero, 6);
            }
            for (var s = -1; s <= 1; s += 2)
            {
                m.Ball("nc-chair", L(s * 0.165f, 0.93f, -0.25f), Vector3.one * 0.0195f, 0, 0f, false, 6, 9);
                m.Ball("nc-chair", L(s * 0.17f, 0.488f, 0.16f), Vector3.one * 0.0205f, 0, 0f, false, 6, 9);
            }
            foreach (var y in new[] { 0.20f, 0.33f }) m.Limb("nc-chair", L(-0.18f, y, 0.178f), L(0.18f, y, 0.178f), 0.010f, 0.010f, Vector3.zero, 6);
            foreach (var y in new[] { 0.62f, 0.76f, 0.89f })
            {
                float z = Mathf.Lerp(-0.18f, -0.25f, (y - 0.45f) / 0.48f);
                var slat = new Vector3[5];
                var round = new Vector2[5];
                for (var k = 0; k < 5; k++)
                {
                    var u = k / 4f;
                    slat[k] = L(Mathf.Lerp(-0.168f, 0.168f, u), y + 0.012f * Mathf.Sin(u * Mathf.PI), z - 0.035f * Mathf.Sin(u * Mathf.PI));
                    round[k] = W(0.009f, 0.030f);
                }
                m.Loft("nc-chair", slat, round, turn * Vector3.right, 9, 2);
            }
            m.Tone = Vector4.zero;
        }

        /// The stove, cold in September, with a marble top that serves as one more table.
        void Stove(ArtMesh m)
        {
            m.Zone("land");
            m.Own = Glowing;
            m.Turned("nc-stove", StoveAt, new[] { W(0.29f, 0f), W(0.29f, 0.07f), W(0.24f, 0.10f), W(0.235f, 0.16f), W(0.205f, 0.20f), W(0.185f, 0.80f), W(0.22f, 0.85f), W(0.22f, 0.86f) }, 26);
            m.Turned("nc-olive", StoveAt + Vector3.up * 0.855f, new[] { W(0.22f, 0f), W(0.262f, 0.015f), W(0.262f, 0.055f), W(0.235f, 0.07f) }, 26);
            m.Turned("nc-marble", StoveAt + Vector3.up * 0.905f, new[] { W(0.245f, 0f), W(0.24f, 0.022f), W(0.001f, 0.024f) }, 26);
            m.Board("nc-iron", StoveAt + V(0.13f, 0.42f, -0.14f), new Vector3(0.17f, 0.2f, 0.03f), -43f);
            m.Ball("nc-gold", StoveAt + V(0.185f, 0.43f, -0.13f), Vector3.one * 0.016f, 0, 0f, false, 5, 8);
        }

        void Billiard(ArtMesh m)
        {
            m.Zone("land");
            m.Own = Glowing + 0.05f;
            Vector3 L(float x, float y, float z) => BilliardAt + Turned_ * V(x, y, z);
            m.Board("nc-cloth", L(0f, Cloth - 0.02f, 0f), new Vector3(PlayWide * 2f + 0.06f, 0.04f, PlayLong * 2f + 0.06f), BilliardYaw);
            foreach (var s in new[] { -1f, 1f })
            {
                // The cushion leans in over the cloth; the rail behind it is dark, with a worn light edge.
                m.Grid("nc-cushion", 1, 24, (u, v) => L(s * (PlayWide + u * 0.055f), Cloth + (u < 0.5f ? 0.012f : 0.052f), Mathf.Lerp(-PlayLong - 0.05f, PlayLong + 0.05f, v)), (u, v) => new Vector2(v * 2.3f, u * 0.06f), p => Turned_ * V(-s, 1f, 0f));
                m.Grid("nc-cushion", 1, 14, (u, v) => L(Mathf.Lerp(-PlayWide - 0.05f, PlayWide + 0.05f, v), Cloth + (u < 0.5f ? 0.012f : 0.052f), s * (PlayLong + u * 0.055f)), (u, v) => new Vector2(v * 1.2f, u * 0.06f), p => Turned_ * V(0f, 1f, -s));
                m.Board("nc-rail", L(s * (HalfWide - 0.035f), Cloth + 0.022f, 0f), new Vector3(0.075f, 0.066f, HalfLong * 2f), BilliardYaw);
                m.Board("nc-rail", L(0f, Cloth + 0.022f, s * (HalfLong - 0.035f)), new Vector3(HalfWide * 2f, 0.066f, 0.075f), BilliardYaw);
                m.Board("nc-line", L(s * (HalfWide + 0.006f), Cloth + 0.03f, 0f), new Vector3(0.014f, 0.055f, HalfLong * 2f + 0.03f), BilliardYaw);
                m.Board("nc-line", L(0f, Cloth + 0.03f, s * (HalfLong + 0.006f)), new Vector3(HalfWide * 2f + 0.03f, 0.055f, 0.014f), BilliardYaw);
            }
            // The body narrows downward in two steps, as heavy as a boat.
            void Ring(float y0, float in0, float y1, float in1, string look)
            {
                for (var k = 0; k < 4; k++)
                {
                    var t = Quaternion.Euler(0f, k * 90f, 0f);
                    float a = k % 2 == 0 ? HalfWide : HalfLong, b = k % 2 == 0 ? HalfLong : HalfWide;
                    m.Grid(look, 12, 2, (u, v) => { float i = Mathf.Lerp(in0, in1, v); return BilliardAt + Turned_ * (t * V((u - 0.5f) * 2f * (a - i), Mathf.Lerp(y0, y1, v), b - i)); }, (u, v) => new Vector2(u * a * 2f, v * (y0 - y1)), p => Turned_ * (t * V(0f, -0.2f, 1f)));
                }
            }
            Ring(Cloth - 0.01f, 0.0f, Cloth - 0.12f, 0.045f, "nc-billiard");
            Ring(Cloth - 0.12f, 0.03f, Cloth - 0.15f, 0.035f, "nc-line");
            Ring(Cloth - 0.15f, 0.05f, Cloth - 0.31f, 0.15f, "nc-billiard");
            m.Board("nc-line", L(0f, Cloth - 0.32f, 0f), new Vector3((HalfWide - 0.15f) * 2f, 0.03f, (HalfLong - 0.15f) * 2f), BilliardYaw);
            foreach (var x in new[] { -1f, 1f })
                foreach (var z in new[] { -1f, 1f })
                    m.Turned("nc-leg", L(x * (HalfWide - 0.24f), 0f, z * (HalfLong - 0.25f)), new[] { W(0.05f, 0f), W(0.068f, 0.03f), W(0.045f, 0.07f), W(0.062f, 0.13f), W(0.088f, 0.20f), W(0.055f, 0.27f), W(0.060f, 0.30f), W(0.105f, 0.36f), W(0.11f, 0.43f), W(0.07f, 0.49f), W(0.09f, 0.56f) }, 18);
        }

        void OnWalls(ArtMesh m)
        {
            m.Zone("land");
            m.Own = Glowing;
            // The arched mirror on the right wall, with what it sees of the room in a few strokes.
            Vector3 R(float z, float y, float o) => V(Right - o, y, z);
            const float Z0 = 4.78f, Z1 = 5.5f, Y0 = 1.22f, Y1 = 2.68f;
            Vector3 Arch(float a, float grow, float o) => R((Z0 + Z1) * 0.5f + Mathf.Cos(a) * (0.36f + grow), Y1 - 0.36f + Mathf.Sin(a) * (0.36f + grow), o);
            m.Quad("nc-mirror", R(Z0, Y0, 0.03f), R(Z0, Y1 - 0.36f, 0.03f), R(Z1, Y1 - 0.36f, 0.03f), R(Z1, Y0, 0.03f), R(5.1f, 1.8f, 4f));
            for (var k = 0; k < 14; k++)
            {
                float a = k * Mathf.PI / 14f, b = (k + 1) * Mathf.PI / 14f;
                m.Corner("nc-mirror", R((Z0 + Z1) * 0.5f, Y1 - 0.36f, 0.03f), Arch(a, 0f, 0.03f), Arch(b, 0f, 0.03f), R(5.1f, 1.8f, 4f));
                m.Bar("nc-frame", Arch(a, 0.035f, 0.03f), Arch(b, 0.035f, 0.03f), 0.075f);
            }
            foreach (var z in new[] { Z0 - 0.035f, Z1 + 0.035f }) m.Bar("nc-frame", R(z, Y0 - 0.04f, 0.03f), R(z, Y1 - 0.36f, 0.03f), 0.075f);
            m.Bar("nc-frame", R(Z0 - 0.07f, Y0 - 0.04f, 0.03f), R(Z1 + 0.07f, Y0 - 0.04f, 0.03f), 0.08f);
            for (var k = 0; k < 26; k++)
            {
                float z = Mathf.Lerp(Z0 + 0.08f, Z1 - 0.08f, Hash(k, 1, 20)), y = Mathf.Lerp(Y0 + 0.1f, Y1 - 0.4f, Hash(k, 2, 20)), tall = Mathf.Lerp(0.06f, 0.2f, Hash(k, 3, 20));
                m.Limb(y < 1.7f ? "nc-scarlet" : k % 3 == 0 ? "nc-gold" : "nc-olive", R(z, y, 0.034f), R(z + 0.05f * (Hash(k, 4, 20) - 0.5f), y + tall, 0.034f), 0.008f, 0.004f, Vector3.zero, 5);
            }
            // A picture on the left wall that runs off his canvas, and a pale looking-glass over the couple.
            Framed(m, V(Left, 1.87f, 3.55f), Vector3.right, 0.95f, 0.86f, "nc-olive", "nc-gold");
            Framed(m, V(-0.15f, 1.54f, Back), Vector3.back, 0.56f, 0.72f, "nc-pale", "nc-line");
            // The clock's case. Its face and hands go, so they are not part of the wall.
            for (var k = 0; k < 28; k++)
            {
                float a = k * 0.2244f, b = (k + 1) * 0.2244f;
                Vector3 O(float q, float r, float o) => V(ClockAt.x + Mathf.Cos(q) * r * 0.92f, ClockAt.y + Mathf.Sin(q) * r, Back - o);
                m.Quad("nc-clockcase", O(a, 0.335f, 0.06f), O(b, 0.335f, 0.06f), O(b, 0.30f, 0.14f), O(a, 0.30f, 0.14f), ClockAt + V(0f, 0f, -4f));
                m.Quad("nc-clockcase", O(a, 0.30f, 0.14f), O(b, 0.30f, 0.14f), O(b, 0.215f, 0.12f), O(a, 0.215f, 0.12f), ClockAt + V(0f, 0f, -4f));
                m.Quad("nc-line", O(a, 0.335f, 0.06f), O(b, 0.335f, 0.06f), O(b, 0.335f, 0f), O(a, 0.335f, 0f), ClockAt + V(Mathf.Cos(a), Mathf.Sin(a), 0f) * 5f);
                m.Bar("nc-gold", O(a, 0.222f, 0.125f), O(b, 0.222f, 0.125f), 0.012f);
            }
        }

        static void Framed(ArtMesh m, Vector3 at, Vector3 out_, float w, float h, string look, string frame)
        {
            var side = Vector3.Cross(out_, Vector3.up).normalized;
            Vector3 Q(float x, float y, float o) => at + side * (x * w * 0.5f) + Vector3.up * (y * h * 0.5f) + out_ * o;
            m.Quad(look, Q(-1f, -1f, 0.025f), Q(-1f, 1f, 0.025f), Q(1f, 1f, 0.025f), Q(1f, -1f, 0.025f), at + out_ * 5f);
            foreach (var s in new[] { -1f, 1f })
            {
                m.Bar(frame, Q(s, -1.05f, 0.025f), Q(s, 1.05f, 0.025f), 0.055f);
                m.Bar(frame, Q(-1f, s, 0.025f), Q(1f, s, 0.025f), 0.055f);
            }
        }

        /// What holds the lamps up. The lamps themselves can be turned down, so they are made with what lives.
        void Fixtures(ArtMesh m)
        {
            m.Zone("land");
            m.Own = Glowing;
            for (var i = 0; i < Lights.Length; i++)
            {
                var at = Lights[i];
                m.Bar("nc-iron", V(at.x, at.y + 0.42f, at.z), V(at.x, High, at.z), i == 0 ? 0.045f : 0.018f);
                m.Turned("nc-iron", V(at.x, High - 0.05f, at.z), new[] { W(0.02f, 0f), W(0.07f, 0.05f) }, 12);
                // Two bent arms go around the glass and meet under the burner.
                foreach (var s in new[] { -1f, 1f })
                {
                    m.Limb("nc-iron", at + V(0f, 0.43f, 0f), at + V(s * 0.19f, 0.10f, 0f), 0.008f, 0.008f, V(s * 0.05f, 0.04f, 0f), 6);
                    m.Limb("nc-iron", at + V(s * 0.19f, 0.10f, 0f), at + V(0f, -0.20f, 0f), 0.008f, 0.008f, V(s * 0.05f, -0.03f, 0f), 6);
                }
            }
            // The big one over the table wears a dark hood.
            m.Turned("nc-hood", Lights[0] + Vector3.up * 0.13f, new[] { W(0.26f, 0f), W(0.262f, 0.02f), W(0.17f, 0.10f), W(0.08f, 0.16f), W(0.06f, 0.26f), W(0.035f, 0.30f) }, 24);
            m.Turned("nc-hoodin", Lights[0] + Vector3.up * 0.128f, new[] { W(0.255f, 0f), W(0.165f, 0.09f), W(0.02f, 0.14f) }, 24, true);
        }

        /// Through the curtain: the yellow room with the green door that shows at the end of his.
        void Behind(ArtMesh m)
        {
            m.Zone("land");
            m.Own = 0.72f;
            var h = new PaintedHouses(m) { Sunk = 0.05f };
            float near = Back + 0.2f;
            h.Face(Hall, V(HallRight, 0f, near), Vector3.left, Vector3.forward, HallRight - HallLeft, 2.9f, new List<PaintedHouses.Hole> { new PaintedHouses.Hole { x = HallRight - WayRight, y = 0f, w = WayRight - WayLeft, h = WayHigh, door = true, through = true, deep = 0.1f } }, 13);
            h.Face(Hall, V(HallLeft, 0f, near), Vector3.forward, Vector3.right, HallBack - near, 2.9f, None, 14);
            h.Face(Hall, V(HallLeft, 0f, HallBack), Vector3.right, Vector3.back, HallRight - HallLeft, 2.9f, None, 15);
            h.Face(Hall, V(HallRight, 0f, HallBack), Vector3.back, Vector3.left, HallBack - near, 2.9f, None, 16);
            m.Quad("nc-butter", V(HallLeft, 2.9f, near), V(HallLeft, 2.9f, HallBack), V(HallRight, 2.9f, HallBack), V(HallRight, 2.9f, near), V(1.5f, -5f, 9f));
            m.Board("nc-green", V(1.42f, 1.03f, HallBack - 0.03f), new Vector3(0.86f, 2.06f, 0.05f));
            foreach (var x in new[] { 0.95f, 1.89f }) m.Board("nc-gold", V(x, 1.05f, HallBack - 0.04f), new Vector3(0.08f, 2.14f, 0.08f));
            m.Board("nc-gold", V(1.42f, 2.13f, HallBack - 0.04f), new Vector3(1.02f, 0.08f, 0.08f));
            foreach (var y in new[] { 0.55f, 1.5f }) m.Board("nc-leaf", V(1.42f, y, HallBack - 0.062f), new Vector3(0.6f, 0.7f, 0.02f));
            m.Ball("nc-gold", V(1.76f, 1.0f, HallBack - 0.09f), Vector3.one * 0.028f, 0, 0f, false, 6, 9);
            // A kitchen table with bread and a jug, and the pots on their nails.
            m.Board("nc-chair", V(2.77f, 0.76f, 9.15f), new Vector3(0.62f, 0.04f, 1.1f));
            foreach (var a in new[] { -1f, 1f }) foreach (var b in new[] { -1f, 1f }) m.Board("nc-chair", V(2.77f + a * 0.26f, 0.37f, 9.15f + b * 0.5f), new Vector3(0.05f, 0.74f, 0.05f));
            m.Turned("nc-vase", V(2.8f, 0.78f, 9.4f), new[] { W(0.06f, 0f), W(0.085f, 0.07f), W(0.05f, 0.17f), W(0.06f, 0.21f), W(0.045f, 0.205f) }, 15);
            m.Loft("nc-crust", new[] { V(2.70f, 0.80f, 8.82f), V(2.70f, 0.815f, 8.88f), V(2.72f, 0.82f, 9.02f), V(2.74f, 0.815f, 9.14f), V(2.75f, 0.80f, 9.19f) }, new[] { W(0.01f, 0.01f), W(0.05f, 0.038f), W(0.062f, 0.048f), W(0.05f, 0.038f), W(0.01f, 0.01f) }, Vector3.forward, 12, 3);
            for (var k = 0; k < 4; k++) m.Turned("nc-copper", V(HallRight - 0.06f - 0.03f * k, 1.62f, 8.6f + k * 0.34f), new[] { W(0.09f + 0.02f * (k % 2), 0f), W(0.11f + 0.02f * (k % 2), 0.10f), W(0.10f, 0.10f), W(0.08f, 0.01f) }, 14);
            Shine(V(1.6f, 2.2f, 9.2f), 0.9f, 4.4f);
            m.Turned("nc-flame", V(1.6f, 2.3f, 9.2f), new[] { W(0.02f, 0f), W(0.09f, 0.05f), W(0.08f, 0.15f), W(0.02f, 0.2f) }, 14);
            m.Bar("nc-iron", V(1.6f, 2.48f, 9.2f), V(1.6f, 2.9f, 9.2f), 0.02f);
            // The curtain, gathered to both sides so that the way narrows upward like a flame.
            m.Zone("soft curtain");
            m.Own = 0.6f;
            foreach (var s in new[] { -1f, 1f })
                m.Grid("nc-curtain", 14, 16, (u, v) =>
                {
                    float y = Mathf.Lerp(WayHigh, 0.05f, v), hang = Mathf.Lerp(0.43f, 0.10f, Mathf.Pow(Mathf.Sin(Mathf.Clamp01(v * 1.35f) * Mathf.PI * 0.5f), 1.4f)), mid = (WayLeft + WayRight) * 0.5f, edge = (WayRight - WayLeft) * 0.5f;
                    return V(mid + s * (edge - u * hang), y, Back + 0.09f + 0.022f * Mathf.Sin(u * 19f));
                }, (u, v) => new Vector2(v * 2.4f, u * 0.6f), p => Vector3.back, (u, v) => new Vector4(0.24f * Mathf.Sin(u * 19f), 0f, 0f, 0f));
        }

        // ---- the square outside, asleep ----

        static readonly Vector2[] Trees = { new Vector2(-9f, -17f), new Vector2(-4.5f, -21f), new Vector2(13f, -19f), new Vector2(18f, -12f), new Vector2(3f, -27f) };

        void Shine(Vector3 at, float strong, float reach)
        {
            lock (lamps) lamps.Add(new Lamp { at = at, color = new Color(1f, 0.84f, 0.42f) * strong, reach = reach });
        }

        void Outside(ArtMesh m)
        {
            // The house around the room, seen from the square: two floors, the upper one asleep.
            new PaintedHouses(m).Block(Night, Left - 0.3f, Right + 0.3f, Street, HallBack + 0.3f, 7.2f, PaintedHouses.Sides.South, 61, (side, w) =>
            {
                var holes = FrontHoles(Left - 0.3f, false);
                for (var i = 0; i < holes.Count; i++) { var h = holes[i]; if (h.door) { h.y = -0.0f; } holes[i] = h; }
                for (var k = 0; k < 3; k++) holes.Add(new PaintedHouses.Hole { x = 0.75f + k * 1.95f, y = 4.35f, w = 0.95f, h = 1.55f, shutters = true });
                return holes;
            });
            m.Zone("land");
            m.Own = 0.25f;
            m.Board("nc-duskstone", V((DoorLeft + DoorRight) * 0.5f, -0.05f, Street - 0.22f), new Vector3(1.8f, 0.10f, 0.46f));
            m.Board("nc-olive", V(1.85f, 3.3f, Street - 0.06f), new Vector3(3.6f, 0.46f, 0.08f));
            Sign(m, "CAFÉ DE LA GARE", V(1.85f, 3.3f, Street - 0.11f), 3.2f, 0.23f);
            Shine(V(2.15f, 1.7f, Street - 1.3f), 0.75f, 5.5f);
            // The street door stands open, back against the wall of the room.
            m.Own = Glowing;
            m.Board("nc-green", V(DoorRight + 0.06f, 1.22f, Front + 0.60f), new Vector3(0.05f, 2.42f, 1.12f));
            // Its neighbors along the row.
            m.Own = 0f;
            var houses = new PaintedHouses(m);
            houses.Block(NightBlue, Left - 8.4f, Left - 0.3f, Street + 0.1f, 9f, 6.6f, PaintedHouses.Sides.South | PaintedHouses.Sides.West, 62);
            houses.Block(NightBlue, Right + 0.3f, Right + 7.6f, Street + 0.2f, 9f, 7.8f, PaintedHouses.Sides.South | PaintedHouses.Sides.East, 63);
        }

        static readonly Dictionary<char, float[][]> Letters = new Dictionary<char, float[][]>
        {
            ['C'] = new[] { new[] { 0.9f, 0.85f, 0.6f, 1f, 0.2f, 0.85f, 0.05f, 0.5f, 0.2f, 0.15f, 0.6f, 0f, 0.9f, 0.15f } }, ['A'] = new[] { new[] { 0f, 0f, 0.5f, 1f, 1f, 0f }, new[] { 0.2f, 0.36f, 0.8f, 0.36f } },
            ['F'] = new[] { new[] { 0.1f, 0f, 0.1f, 1f, 0.9f, 1f }, new[] { 0.1f, 0.52f, 0.7f, 0.52f } }, ['E'] = new[] { new[] { 0.9f, 0f, 0.1f, 0f, 0.1f, 1f, 0.9f, 1f }, new[] { 0.1f, 0.52f, 0.7f, 0.52f } },
            ['É'] = new[] { new[] { 0.9f, 0f, 0.1f, 0f, 0.1f, 1f, 0.9f, 1f }, new[] { 0.1f, 0.52f, 0.7f, 0.52f }, new[] { 0.4f, 1.16f, 0.72f, 1.34f } }, ['D'] = new[] { new[] { 0.1f, 0f, 0.1f, 1f, 0.55f, 0.95f, 0.92f, 0.5f, 0.55f, 0.05f, 0.1f, 0f } },
            ['L'] = new[] { new[] { 0.1f, 1f, 0.1f, 0f, 0.85f, 0f } }, ['G'] = new[] { new[] { 0.9f, 0.85f, 0.6f, 1f, 0.2f, 0.85f, 0.05f, 0.5f, 0.2f, 0.15f, 0.6f, 0f, 0.9f, 0.15f, 0.9f, 0.45f, 0.55f, 0.45f } },
            ['R'] = new[] { new[] { 0.1f, 0f, 0.1f, 1f, 0.7f, 0.95f, 0.82f, 0.72f, 0.6f, 0.5f, 0.1f, 0.5f }, new[] { 0.45f, 0.5f, 0.9f, 0f } },
        };

        /// Letters laid on with a brush, for someone who stands before them and looks along z.
        static void Sign(ArtMesh m, string words, Vector3 middle, float wide, float tall)
        {
            var each = wide / words.Length;
            for (var i = 0; i < words.Length; i++)
            {
                if (!Letters.TryGetValue(words[i], out var strokes)) continue;
                var x = middle.x - wide * 0.5f + each * (i + 0.14f);
                foreach (var s in strokes)
                    for (var k = 0; k + 3 < s.Length; k += 2)
                        m.Limb("nc-gold", V(x + s[k] * each * 0.72f, middle.y - tall * 0.5f + s[k + 1] * tall, middle.z), V(x + s[k + 2] * each * 0.72f, middle.y - tall * 0.5f + s[k + 3] * tall, middle.z), 0.014f, 0.013f, Vector3.zero, 6);
            }
        }

        // ---- the sky over it ----

        static readonly Vector3 Below = new Vector3(2.6f, 1.5f, -12f);
        static readonly string[] Air = { "nc-air-deep", "nc-air-dark", "nc-air-mid", "nc-air-light", "nc-air-pale" };

        /// So far off, or as much farther as it takes to hang over every roof.
        static float Clear(Vector3 way, float far) => Mathf.Max(far, 13.5f / Mathf.Max(way.y, 0.02f));

        void Sow()
        {
            var near = new List<ArtHeavens.Star>();
            for (var k = 0; near.Count < 44 && k < 400; k++)
            {
                float up = Mathf.Lerp(0.16f, 0.985f, Hash(k, 2, 95)), a = Hash(k, 1, 95) * 6.2832f, r = Mathf.Sqrt(1f - up * up), wide = Mathf.Lerp(0.45f, 1.3f, Mathf.Pow(Hash(k, 3, 95), 1.8f));
                var way = V(Mathf.Cos(a) * r, up, Mathf.Sin(a) * r);
                if (near.Exists(o => Vector3.Dot(o.way, way) > 0.985f)) continue;
                near.Add(new ArtHeavens.Star { way = way, wide = wide * Mathf.Deg2Rad, far = Clear(way, Mathf.Lerp(105f, 34f, Mathf.InverseLerp(0.45f, 1.3f, wide)) * Mathf.Lerp(0.8f, 1.25f, Hash(k, 4, 95))) });
            }
            heavens = near.ToArray();
        }

        ArtHeavens.Star[] heavens = new ArtHeavens.Star[0];

        void Heavens(ArtMesh m)
        {
            m.Zone("far heavens");
            float Fold(Vector3 way, int seed) => Noise(way.x * 2.6f + way.y * 1.3f + 7f, way.z * 2.6f - way.y * 0.9f + 7f, seed);
            for (var layer = 0; layer < 3; layer++)
            {
                var n = layer;
                ArtHeavens.Strokes(m, Below, 5200, 960 + n, Air, heavens,
                    way =>
                    {
                        var fold = Fold(way, 41 + n);
                        if (fold < 0.45f) return 0f;
                        var far = Clear(way, Mathf.Lerp(new[] { 62f, 100f, 150f }[n], new[] { 24f, 58f, 105f }[n], Mathf.InverseLerp(0.45f, 0.85f, fold)));
                        return far > 230f ? 0f : far;
                    },
                    way => 0.42f + 0.16f * Mathf.Exp(-Mathf.Pow((Mathf.Asin(way.y) - 0.42f) / 0.4f, 2f)) - 0.18f * Smooth(0.7f, 1.5f, Mathf.Asin(way.y)) + 1.15f * (Fold(way, 41 + n) - 0.62f) - 0.05f * n,
                    way => V(-way.z, 0.35f, way.x) + 0.7f * V(Mathf.Sin(way.z * 4f + n), 0f, Mathf.Cos(way.x * 4f + n)), 0.040f, 0.0105f);
            }
        }

        void Square(ArtMesh m)
        {
            m.Zone("land");
            m.Grid("nc-ground", 60, 44, (u, v) => V(Mathf.Lerp(-46f, 52f, u), -Deck - 0.01f, Mathf.Lerp(-62f, Street + 0.05f, v)), (u, v) => new Vector2(u * 98f, v * 58f), p => Vector3.up, (u, v) => new Vector4((Noise(u * 30f, v * 18f, 3) - 0.5f) * 0.4f, 0f, 0f, 0f));
            var random = new System.Random(534);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            for (var k = 0; k < ArtLevel.Of(4200); k++)
            {
                float x = R(-16f, 22f), z = R(-34f, Street - 0.6f);
                m.Sett(R(0f, 1f) < 0.5f ? "nc-dab" : "nc-dabblue", V(x, -Deck - 0.012f, z), new Vector2(R(0.08f, 0.2f), R(0.018f, 0.034f)), 0.008f, R(-0.35f, 0.3f), 0f, R(-0.2f, 0.2f), true);
            }
            foreach (var g in Gaslights)
            {
                m.Turned("nc-iron", V(g.x, -Deck, g.z), new[] { W(0.16f, 0f), W(0.13f, 0.12f), W(0.06f, 0.5f), W(0.04f, 0.9f), W(0.032f, 3.0f), W(0.08f, 3.08f) }, 12);
                m.Turned("nc-flame", g - Vector3.up * 0.2f, new[] { W(0.08f, 0f), W(0.15f, 0.36f), W(0.03f, 0.42f) }, 6);
                m.Turned("nc-iron", g + Vector3.up * 0.18f, new[] { W(0.17f, 0f), W(0.05f, 0.14f), W(0.001f, 0.22f) }, 8);
                Shine(g, 1.1f, 8.5f);
            }
        }

        /// Across the square: the house he had rented and could not sleep in yet, with a lit window that is ours.
        void Far(ArtMesh m)
        {
            var h = new PaintedHouses(m);
            h.Block(Night.Walled("nc-house"), -12f, -6.2f, -52f, -43f, 6.5f, PaintedHouses.Sides.North | PaintedHouses.Sides.East, 71, (side, w) => side != PaintedHouses.Sides.North ? None : new List<PaintedHouses.Hole>
            {
                new PaintedHouses.Hole { x = 0.9f, y = 4.3f, w = 1.0f, h = 1.4f, lit = true }, new PaintedHouses.Hole { x = 3.4f, y = 4.3f, w = 1.0f, h = 1.4f, shutters = true },
                new PaintedHouses.Hole { x = 0.9f, y = 0f, w = 1.1f, h = 2.4f, door = true }, new PaintedHouses.Hole { x = 3.3f, y = 1f, w = 1.2f, h = 1.7f, shutters = true },
            });
            h.Block(Night.Walled("nc-house"), -18f, -12f, -52f, -43f, 6.5f, PaintedHouses.Sides.North, 72);
            for (var k = 0; k < 5; k++) h.Block(k % 2 == 0 ? NightBlue : Night, 0f + k * 9.5f, 9f + k * 9.5f, -54f, -44f - k, 6f + 2.4f * Hash(k, 1, 73), PaintedHouses.Sides.North | PaintedHouses.Sides.West, 74 + k);
            for (var k = 0; k < 3; k++) h.Block(k % 2 == 0 ? Night : NightBlue, -27.5f - k * 9.5f, -18.5f - k * 9.5f, -52f, -41f - k, 6f + 2.4f * Hash(k, 2, 73), PaintedHouses.Sides.North | PaintedHouses.Sides.East, 84 + k);
            foreach (var x in new[] { -36f, 34f }) for (var k = 0; k < 4; k++) h.Block(k % 2 == 0 ? NightBlue : Night, x - 4f, x + 4f, -40f + k * 10f, -31f + k * 10f, 6f + 2.2f * Hash(k, 3, (int)x), x < 0f ? PaintedHouses.Sides.East | PaintedHouses.Sides.North | PaintedHouses.Sides.South : PaintedHouses.Sides.West | PaintedHouses.Sides.North | PaintedHouses.Sides.South, 94 + k);
        }

        void Tree(ArtMesh m, Vector2 at, int seed)
        {
            m.Zone("land");
            var foot = V(at.x, -Deck, at.y);
            float tall = 6.4f + 2f * Hash(seed, 1, 40);
            m.Limb("nc-bark", foot, foot + Vector3.up * tall * 0.55f, 0.2f, 0.12f, V(0.1f, 0f, 0.05f), 10);
            for (var k = 0; k < 6; k++) m.Limb("nc-bark", foot + Vector3.up * tall * 0.42f, foot + V(Mathf.Cos(k * 1.05f) * 1.3f, tall * 0.72f, Mathf.Sin(k * 1.05f) * 1.3f), 0.08f, 0.03f, V(0f, -0.15f, 0f), 7);
            m.Zone("soft leaves");
            for (var k = 0; k < ArtLevel.Of(420); k++)
            {
                float up = Hash(k, seed, 41) * 2f - 1f, a = Hash(k, seed, 42) * 6.2832f, r = Mathf.Sqrt(1f - up * up), out_ = Mathf.Lerp(0.6f, 1.05f, Hash(k, seed, 43));
                var way = V(Mathf.Cos(a) * r, up, Mathf.Sin(a) * r);
                var p = foot + Vector3.up * tall * 0.78f + Vector3.Scale(way, V(2.2f, 1.9f, 2.2f)) * out_;
                var side = Vector3.Cross(way, Vector3.up).normalized;
                if (side.sqrMagnitude < 0.1f) side = Vector3.right;
                var run = (Vector3.Cross(side, way) + side * (Hash(k, seed, 44) - 0.5f) * 1.6f).normalized;
                var over = Vector3.Cross(way, run).normalized;
                float longer = Mathf.Lerp(0.22f, 0.42f, Hash(k, seed, 45)), tone = (Hash(k, seed, 46) - 0.5f) * 0.6f;
                m.Grid(k % 3 == 0 ? "nc-treeblue" : "nc-tree", 3, 1, (u, v) => p + run * ((u - 0.5f) * longer) + over * ((v - 0.5f) * 0.10f * Mathf.Sin(Mathf.Lerp(0.4f, 2.7f, u))) + way * (0.05f * Mathf.Sin(u * Mathf.PI)), (u, v) => new Vector2(u * longer + k, v * 0.1f), q => way, (u, v) => new Vector4(tone, 0.5f, 0f, 0f));
            }
        }
    }
}
