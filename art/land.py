"""Where the places of one painter's world stand on one land, how high it is, and how far apart they are by road.

Run it after a change to a journey: it writes the app's copy and prints the distances."""

import heapq
import json
import math
from pathlib import Path

HERE = Path(__file__).resolve().parent
APP = Path("unity/Assets/Lucid/Art/Land/Resources/LucidArtLand")


def smooth(a, b, v):
    t = min(max((v - a) / (b - a), 0.0), 1.0)
    return t * t * (3 - 2 * t)


def from_line(p, a, b):
    dx, dz = b[0] - a[0], b[1] - a[1]
    t = min(max(((p[0] - a[0]) * dx + (p[1] - a[1]) * dz) / (dx * dx + dz * dz), 0.0), 1.0)
    return math.hypot(p[0] - a[0] - t * dx, p[1] - a[1] - t * dz)


class Land:
    def __init__(self, path):
        self.data = json.loads(Path(path).read_text())
        self.places = {p["id"]: p for p in self.data["places"]}
        self.finds = {p["id"]: {**p, "yaw": 0} for p in self.data.get("finds", [])}

    def out(self, place, x, z):
        """From a place's own frame to the land's."""
        p = self.places[place]
        a = math.radians(p["yaw"])
        return p["at"][0] + x * math.cos(a) + z * math.sin(a), p["at"][1] - x * math.sin(a) + z * math.cos(a)

    def own(self, place, x, z):
        """From the land's frame to a place's own."""
        p = self.places.get(place) or self.finds[place]
        a, x, z = math.radians(p["yaw"]), x - p["at"][0], z - p["at"][1]
        return x * math.cos(a) - z * math.sin(a), x * math.sin(a) + z * math.cos(a)

    def outline(self, place, around=48):
        p = self.places[place]
        if "radius" in p:
            return [self.out(place, p["radius"] * math.cos(i * 2 * math.pi / around), p["radius"] * math.sin(i * 2 * math.pi / around)) for i in range(around)]
        w, e, s, n = p["bounds"]
        return [self.out(place, x, z) for x, z in ((w, s), (e, s), (e, n), (w, n))]

    def off(self, place, x, z):
        """How far a spot lies outside a place, in meters; 0 inside."""
        p = self.places.get(place) or self.finds[place]
        x, z = self.own(place, x, z)
        if "radius" in p:
            return max(0.0, math.hypot(x, z) - p["radius"])
        w, e, s, n = p["bounds"]
        return math.hypot(max(w - x, x - e, 0.0), max(s - z, z - n, 0.0))

    def ground(self, x, z):
        """The land's own height, before any place lays its details on it."""
        climb, hill = self.data["ground"]["climb"], self.data["ground"]["hill"]
        y = climb[0][1] if x <= climb[0][0] else climb[-1][1]
        for (a, ya), (b, yb) in zip(climb, climb[1:]):
            if a <= x <= b:
                y = ya + (yb - ya) * (x - a) / (b - a)
        ax, az = self.places[hill["of"]]["at"]
        r = math.hypot(x - ax, z - az)
        out = max(0.0, r - 3.5)
        own = hill["top"] - hill["drop"] * (1 - math.exp(-out * out / (out + 7) / 42))
        for m in self.data["ground"].get("mounds", []):
            y += m["high"] * (1 - smooth(0, m["wide"], math.dist((x, z), m["at"])))
        hills = self.data["hills"]
        far = min(from_line((x, z), a, b) for a, b in zip(hills["crest"], hills["crest"][1:]))
        return own + (y - own) * smooth(120, hill["until"], r) + hills["high"] * (1 - smooth(0, hills["wide"], far)) * (
            0.70 + 0.18 * math.sin(x * 0.0061 + z * 0.0083) + 0.12 * math.sin(x * 0.017 - z * 0.0132))

    def hour(self, x, z):
        """The time of day at a spot: each place's own inside it, and in between more of whichever is nearer."""
        sum_, all_ = 0.0, 0.0
        for id_, p in {**self.places, **self.finds}.items():
            if "inside" in p:
                continue
            off = self.off(id_, x, z)
            if off <= 0:
                return p["hour"]
            sum_, all_ = sum_ + p["hour"] / off ** 2, all_ + 1 / off ** 2
        return sum_ / all_

    def wet(self, x, z):
        canal, river = self.data["canal"], self.data["river"]
        if min(from_line((x, z), a, b) for a, b in zip(canal["points"], canal["points"][1:])) < canal["wide"] / 2:
            return True
        x, z = self.own(river["of"], x, z)
        bank, inside = river["bank"], False
        for (ax, az), (bx, bz) in zip(bank, bank[1:] + bank[:1]):
            if (az > z) != (bz > z) and x < ax + (z - az) / (bz - az) * (bx - ax):
                inside = not inside
        return inside

    def ways(self):
        """Every road as a net of points, and each place's stops joined across the place."""
        net = {}

        def join(a, b):
            far = math.dist(a, b)
            net.setdefault(a, {})[b] = far
            net.setdefault(b, {})[a] = far

        for road in self.data["roads"]:
            points = [tuple(p) for p in road["points"]]
            for a, b in zip(points, points[1:]):
                join(a, b)
        for id_, p in self.places.items():
            if "inside" not in p:
                near = [a for a in net if self.off(id_, *a) < 3]
                for i, a in enumerate(near):
                    for b in near[i + 1:]:
                        join(a, b)
        return net

    def drive(self, a, b):
        """Meters by road from one place's stop to another's; None when no road leads there."""
        stops = self.data["carriage"]["stops"]
        net, start, end = self.ways(), tuple(stops[a]), tuple(stops[b])
        done, todo = set(), [(0.0, start)]
        while todo:
            far, at = heapq.heappop(todo)
            if at == end:
                return far
            if at in done:
                continue
            done.add(at)
            for next_, more in net.get(at, {}).items():
                heapq.heappush(todo, (far + more, next_))
        return None

    def flat(self):
        """The same for the app, whose reader knows no list inside a list. `probes` are spots worked out here (x, z, height,
        hour), so that the app's own sums can be held against these."""
        d = self.data
        line = lambda points: [n for p in points for n in p]
        probes = []
        for x in range(-700, 2501, 200):
            for z in range(-900, 901, 200):
                probes += [x, z, round(self.ground(x, z), 4), round(self.hour(x, z), 4)]
        return {
            "id": d["id"], "title": d["title"],
            "places": [{"id": p["id"], "title": p["title"], "hour": p["hour"], "built": p["scene"] == "built", "inside": p.get("inside", ""),
                        "x": p["at"][0], "z": p["at"][1], "yaw": p["yaw"], "radius": p.get("radius", 0), "bounds": p.get("bounds", []), "doors": line(p.get("doors", []))} for p in d["places"]],
            "finds": [{"id": f["id"], "title": f["title"], "hour": f["hour"], "x": f["at"][0], "z": f["at"][1], "yaw": 0, "radius": f["radius"]} for f in d["finds"]],
            "mounds": [{"x": m["at"][0], "z": m["at"][1], "high": m["high"], "wide": m["wide"]} for m in d["ground"]["mounds"]],
            "canal": {"wide": d["canal"]["wide"], "points": line(d["canal"]["points"])},
            "climb": line(d["ground"]["climb"]), "hill": d["ground"]["hill"], "river": {**d["river"], "bank": line(d["river"]["bank"])},
            "hills": {**d["hills"], "crest": line(d["hills"]["crest"])},
            "roads": [{"id": r["id"], "points": line(r["points"])} for r in d["roads"]],
            "speed": d["carriage"]["speed"], "stops": [{"id": i, "x": p[0], "z": p[1]} for i, p in d["carriage"]["stops"].items()],
            "probes": probes,
        }

    def app(self):
        """Where the app reads it, and what that file must hold."""
        return HERE.parent / APP / f"{self.data['id']}.json", json.dumps(self.flat(), ensure_ascii=False, indent=1) + "\n"


if __name__ == "__main__":
    land = Land(HERE / "journeys" / "van-gogh.json")
    path, text = land.app()
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(text, encoding="utf-8")
    speed = land.data["carriage"]["speed"]
    for id_ in land.data["carriage"]["stops"]:
        far = land.drive("yellow-house", id_)
        print(f"{id_:14} {far:6.0f} m   on foot {far / 1.4 / 60:4.1f} min   by carriage {far / speed / 60:4.1f} min")
