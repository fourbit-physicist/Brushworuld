using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lucid.Art
{
    /// The way by road from one place's stop to another's, with its corners taken round so that a carriage can follow it.
    public sealed class LandWay
    {
        /// How much of the road before a corner is used to take it, in meters. A share of the whole stretch would leave the road.
        const float Corner = 9f;
        readonly List<Vector2> points = new List<Vector2>();
        readonly List<float> far = new List<float>();

        public float Length => far.Count > 0 ? far[far.Count - 1] : 0f;
        /// Along the roads as they are drawn, before the corners are rounded: the number `land.py` prints.
        public float Straight { get; private set; }

        /// Null when no road leads there.
        public static LandWay Between(PainterLand land, string from, string to)
        {
            Vector2 Stop(string id) { var s = Array.Find(land.stops, x => x.id == id); return new Vector2(s.x, s.z); }
            return Between(land, Stop(from), Stop(to));
        }

        /// The same from any spot to any other: each is taken to the road nearest to it.
        public static LandWay Between(PainterLand land, Vector2 from, Vector2 to)
        {
            var net = new Dictionary<Vector2, List<Vector2>>();
            void Join(Vector2 a, Vector2 b)
            {
                if (!net.TryGetValue(a, out var x)) net[a] = x = new List<Vector2>();
                if (!net.TryGetValue(b, out var y)) net[b] = y = new List<Vector2>();
                x.Add(b);
                y.Add(a);
            }
            foreach (var r in land.roads)
                for (var i = 0; i + 3 < r.points.Length; i += 2) Join(new Vector2(r.points[i], r.points[i + 1]), new Vector2(r.points[i + 2], r.points[i + 3]));
            foreach (var p in land.places)
            {
                if (!string.IsNullOrEmpty(p.inside)) continue;
                var near = new List<Vector2>();
                foreach (var a in net.Keys) if (PainterLand.Off(p, a.x, a.y) < 3f) near.Add(a);
                for (var i = 0; i < near.Count; i++) for (var j = i + 1; j < near.Count; j++) Join(near[i], near[j]);
            }

            Vector2 start = land.OnRoad(from, out var a0, out var b0), end = land.OnRoad(to, out var a1, out var b1);
            if ((start - end).sqrMagnitude < 1f) return null;
            if (!net.ContainsKey(start)) { Join(start, a0); Join(start, b0); }
            if (!net.ContainsKey(end)) { Join(end, a1); Join(end, b1); }
            if (a0 == a1 && b0 == b1) Join(start, end);
            var best = new Dictionary<Vector2, float> { [start] = 0f };
            var before = new Dictionary<Vector2, Vector2>();
            var open = new List<Vector2> { start };
            while (open.Count > 0)
            {
                var k = 0;
                for (var i = 1; i < open.Count; i++) if (best[open[i]] < best[open[k]]) k = i;
                var at = open[k];
                open.RemoveAt(k);
                if (at == end) break;
                foreach (var next in net[at])
                {
                    var d = best[at] + (next - at).magnitude;
                    if (best.TryGetValue(next, out var old) && old <= d) continue;
                    best[next] = d;
                    before[next] = at;
                    if (!open.Contains(next)) open.Add(next);
                }
            }
            if (!best.ContainsKey(end)) return null;
            var line = new List<Vector2> { end };
            while (line[line.Count - 1] != start) line.Add(before[line[line.Count - 1]]);
            line.Reverse();
            return new LandWay(line) { Straight = best[end] };
        }

        public static LandWay Straightly(Vector2 from, Vector2 to) => new LandWay(new List<Vector2> { from, (to - from).sqrMagnitude < 0.01f ? from + Vector2.right : to });

        LandWay(List<Vector2> line)
        {
            points.Add(line[0]);
            for (var i = 1; i + 1 < line.Count; i++)
            {
                Vector2 a = line[i - 1], b = line[i], c = line[i + 1];
                float cut = Mathf.Min(Corner, (b - a).magnitude * 0.45f, (c - b).magnitude * 0.45f);
                Vector2 p = b + (a - b).normalized * cut, q = b + (c - b).normalized * cut;
                for (var k = 0; k <= 10; k++) points.Add(Vector2.Lerp(Vector2.Lerp(p, b, k / 10f), Vector2.Lerp(b, q, k / 10f), k / 10f));
            }
            points.Add(line[line.Count - 1]);
            var sum = 0f;
            for (var i = 0; i < points.Count; i++) far.Add(sum += i == 0 ? 0f : (points[i] - points[i - 1]).magnitude);
        }

        /// Where one is after so many meters; before the start and past the end the way goes straight on.
        public Vector2 At(float d)
        {
            int lo = 0, hi = far.Count - 2;
            while (lo < hi)
            {
                var mid = (lo + hi + 1) / 2;
                if (far[mid] <= d) lo = mid; else hi = mid - 1;
            }
            var span = Mathf.Max(far[lo + 1] - far[lo], 1e-4f);
            return Vector2.LerpUnclamped(points[lo], points[lo + 1], (d - far[lo]) / span);
        }
    }
}
