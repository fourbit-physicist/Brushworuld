"""The land behind Lisa, carried on round her in the panel's own paint: one picture for LeonardoLand.hlsl.

It is built as a painter builds one, from far to near: the sky, the far peaks, the lake and dark hills, the brown rocks,
the red earth. Each piece is cut from the panel along its own edge and laid down soft, no two alike; where he painted
the land himself, his own stays. Rows 0-879 the land, 900-1339 the sky alone, 1360-1799 how much mountain stands before it.
"""
import sys
import numpy as np
from PIL import Image
from scipy import ndimage as nd

SRC, OUT = sys.argv[1], sys.argv[2]
d = np.load(SRC)
H, W, MID, F = 880, 8192, 4096, 3193.0
A = np.asarray(Image.fromarray(d["a"]).resize((1000, 940), Image.BOX)).astype(np.float32)[:H] / 255
her = d["her"][:H]
rng = np.random.default_rng(1503)
yy, xx = np.mgrid[0:H, 0:1000].astype(np.float32)


def ss(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def cloud(h, w, size, seed):
    g = np.random.default_rng(seed)
    n = nd.gaussian_filter(g.standard_normal((h, w)), size, mode="wrap")
    return (n / (n.std() + 1e-9)).astype(np.float32)


def lum(c):
    return c @ np.array([.3, .55, .15], np.float32)


# ---- the sky: his color at each height, and his own unevenness over it
clear = ~nd.binary_dilation(her, iterations=6) & (xx > 24) & (xx < 976)
sky_ok = clear & ((yy < 235) | ((yy < 392) & (xx > 842) & (xx < 925)) | ((yy < 340) & (xx > 246) & (xx < 300)))
S = np.zeros((H, 3), np.float32)
for y in range(H):
    q = sky_ok[y]
    S[y] = np.median(A[y][q], 0) if q.sum() > 20 else np.nan
last = 391
S[last:] = S[last - 6:last].mean(0)
bad = np.isnan(S[:, 0])
for c in range(3):
    S[bad, c] = np.interp(np.flatnonzero(bad), np.flatnonzero(~bad), S[~bad, c])
S = nd.gaussian_filter1d(S, 14, axis=0, mode="nearest")
rest = np.where(sky_ok[..., None], A - S[:, None], 0)[:230]
hole = sky_ok[:230].astype(np.float32)
fill = np.stack([nd.gaussian_filter(rest[..., c], 14) for c in range(3)], -1) / np.maximum(nd.gaussian_filter(hole, 14), .05)[..., None]
rest = np.where(hole[..., None] > 0, rest, fill)
sky = np.repeat(S[:440, None], W, 1).copy()
over = np.zeros_like(sky)
for k in range(230):
    w = int(rng.integers(420, 760)); x0 = int(rng.integers(24, 976 - w)); p = rest[20:225, x0:x0 + w]
    if rng.random() < .5: p = p[:, ::-1]
    p = nd.zoom(p, (rng.uniform(.9, 1.5), rng.uniform(1.0, 1.7), 1), order=1)
    h, w = p.shape[:2]; x = int(rng.integers(-w // 2, W - w // 2)); y = int(rng.integers(-90, 400))
    u, v = np.linspace(-1, 1, w), np.linspace(-1, 1, h)
    m = (ss(1, .35, np.abs(u))[None] * ss(1, .35, np.abs(v))[:, None])[..., None] * .62
    xa, xb, ya, yb = max(x, 0), min(x + w, W), max(y, 0), min(y + h, 440)
    mm = m[ya - y:yb - y, xa - x:xb - x]; over[ya:yb, xa:xb] = over[ya:yb, xa:xb] * (1 - mm) + p[ya - y:yb - y, xa - x:xb - x] * mm

sky += over


class Cut:
    """A piece of the panel with a soft edge of its own. `base`: the row it stands on."""

    def __init__(self, box, base, poly=None, matte=None, feather=(26, 26, 10, 26), rough=5.0, seed=0):
        x0, y0, x1, y1 = box
        self.c, self.base = A[y0:y1, x0:x1], base - y0
        h, w = y1 - y0, x1 - x0
        v, u = np.mgrid[0:h, 0:w].astype(np.float32)
        wob, wob2 = cloud(h, w, 7, seed) * rough, cloud(h, w, 7, seed + 50) * rough
        l, r, t, b = feather
        m = np.ones((h, w), np.float32)
        if l: m *= ss(0, l, u + np.minimum(wob, 0))
        if r: m *= ss(0, r, w - 1 - u + np.minimum(wob, 0))
        if t: m *= ss(0, t, v + np.minimum(wob2, 0))
        if b: m *= ss(0, b, h - 1 - v + np.minimum(wob2, 0))
        if poly is not None:
            top = np.interp(np.arange(x0, x1), [p[0] for p in poly], [p[1] for p in poly]) - y0
            m *= ss(-2.5, 2.5, v - top[None] + cloud(h, w, 2.2, seed + 90) * 1.6)
        if matte is not None: m *= matte[y0:y1, x0:x1]
        m *= 1 - nd.gaussian_filter(nd.binary_dilation(her[y0:y1, x0:x1], iterations=5).astype(np.float32), 3)
        self.m = m


land = np.zeros((H, W, 3), np.float32)
land[:440] = sky
land[440:] = S[-1]
peaks = np.zeros((440, W), np.float32)


def lay(cut, x, base, sx=1.0, sy=1.0, flip=False, lean=0.0, much=1.0, tint=None, tone=1.0, peak=False):
    c, m = cut.c, cut.m
    if flip: c, m = c[:, ::-1], m[:, ::-1]
    h, w = m.shape
    nh, nw = max(4, round(h * sy)), max(4, round(w * sx))
    pad = int(abs(lean) * nh) + 2
    v, u = np.mgrid[0:nh, 0:nw + 2 * pad].astype(np.float32)
    at = [v / sy, (u - pad + lean * (v - cut.base * sy)) / sx]
    m = nd.map_coordinates(m, at, order=1, cval=0) * much
    c = np.stack([nd.map_coordinates(c[..., k], at, order=1, mode="nearest") for k in range(3)], -1) * tone
    if tint is not None: c = c * (1 - tint[1]) + tint[0] * tint[1]
    x, y = int(x - (nw + 2 * pad) / 2), int(round(base - cut.base * sy))
    nh, nw = m.shape
    xa, xb, ya, yb = max(x, 0), min(x + nw, W), max(y, 0), min(y + nh, H)
    if xa >= xb or ya >= yb: return
    mm, cc = m[ya - y:yb - y, xa - x:xb - x], c[ya - y:yb - y, xa - x:xb - x]
    land[ya:yb, xa:xb] = land[ya:yb, xa:xb] * (1 - mm[..., None]) + cc * mm[..., None]
    if peak and ya < 440:
        e = min(yb, 440)
        peaks[ya:e, xa:xb] = 1 - (1 - peaks[ya:e, xa:xb]) * (1 - mm[:e - ya])


def along(step, wander, start=0.0):
    x = start - 200
    while x < W + 200:
        yield x + rng.uniform(-wander, wander)
        x += step * rng.uniform(.65, 1.4)


# How much a place on the panel is mountain and not sky: darker or bluer than the air at its height.
air = np.repeat(S[:, None], 1000, 1)
matte = ss(.045, .15, nd.gaussian_filter(lum(air) - lum(A), 1.2) + .55 * nd.gaussian_filter((air[..., 0] - A[..., 0]) - (air[..., 2] - A[..., 2]), 1.5))

west = Cut((22, 262, 246, 404), 395, matte=matte, feather=(55, 6, 0, 14), seed=1)
west_a = Cut((22, 262, 150, 404), 395, matte=matte, feather=(40, 40, 0, 14), seed=2)
west_b = Cut((140, 270, 246, 404), 395, matte=matte, feather=(34, 6, 0, 14), seed=3)
knob = Cut((244, 338, 303, 404), 395, matte=matte, feather=(10, 8, 0, 14), seed=4)
east = Cut((688, 240, 842, 398), 393, matte=matte, feather=(30, 6, 0, 8), seed=5)
east_a = Cut((688, 240, 775, 398), 393, matte=matte, feather=(24, 24, 0, 8), seed=6)
east_b = Cut((750, 250, 842, 398), 393, matte=matte, feather=(24, 6, 0, 8), seed=7)
faint = Cut((925, 285, 984, 400), 394, matte=matte, feather=(16, 16, 0, 8), seed=8)
bay = Cut((688, 384, 984, 424), 398, feather=(60, 40, 9, 12), seed=9)
hills = Cut((706, 402, 984, 590), 402, feather=(60, 60, 12, 50), rough=9, seed=10)
hills_b = Cut((800, 405, 984, 575), 405, feather=(50, 50, 16, 50), rough=9, seed=11)
haze = Cut((112, 396, 300, 560), 396, feather=(50, 50, 24, 50), rough=9, seed=12)
lake = Cut((118, 528, 316, 604), 530, feather=(60, 50, 16, 14), rough=6, seed=13)
lake_b = Cut((30, 588, 140, 645), 590, feather=(30, 30, 16, 14), rough=6, seed=14)
dark = Cut((22, 398, 118, 590), 575, feather=(30, 16, 20, 14), rough=9, seed=15,
           poly=[(22, 470), (40, 462), (52, 464), (66, 470), (70, 488), (84, 500), (100, 512), (112, 545), (118, 562)])
rocks = Cut((96, 584, 312, 752), 720, feather=(12, 26, 0, 42), rough=6, seed=16,
            poly=[(96, 660), (104, 640), (122, 618), (140, 600), (158, 592), (170, 598), (180, 604), (196, 592), (212, 596), (228, 606), (246, 616), (268, 608), (284, 606), (298, 602), (312, 600)])
rocks_a = Cut((96, 584, 226, 740), 720, feather=(12, 22, 0, 40), rough=6, seed=17,
              poly=[(96, 660), (104, 640), (122, 618), (140, 600), (158, 592), (170, 598), (180, 604), (196, 592), (212, 596), (226, 606)])
terrace = Cut((806, 566, 984, 772), 760, feather=(34, 40, 24, 30), rough=8, seed=18)
clump = Cut((728, 584, 862, 640), 628, feather=(26, 12, 12, 12), rough=5, seed=19)
earth = Cut((22, 622, 232, 800), 790, feather=(26, 40, 0, 26), rough=8, seed=20,
            poly=[(22, 634), (40, 646), (66, 654), (90, 662), (106, 700), (126, 712), (150, 736), (170, 742), (200, 744), (232, 746)])
road = Cut((62, 742, 214, 872), 860, feather=(40, 46, 26, 30), rough=8, seed=21)

pale = S[330]
flip = lambda: bool(rng.random() < .5)
# far peaks, farthest and palest first
for x in along(110, 50): lay([faint, east_a, west_b, east_b][rng.integers(4)], x, 394, rng.uniform(1.1, 2.0), rng.uniform(.55, .95), flip(), rng.uniform(-.2, .2), .55, (pale, .35), peak=True)
for x in along(135, 70): lay([west, east, west_a, east_b, west, east][rng.integers(6)], x, 396, rng.uniform(.9, 1.7), rng.uniform(.5, 1.12), flip(), rng.uniform(-.22, .22), rng.uniform(.75, .95), (pale, .14), peak=True)
for x in along(420, 190): lay([west, east, west_b, west, east_a][rng.integers(5)], x, 398, rng.uniform(.8, 1.3), rng.uniform(.8, 1.2), flip(), rng.uniform(-.18, .18), 1.0, tone=rng.uniform(.9, 1.0), peak=True)
# and his high ranges: towers side by side, lower to both ends, with open air from one range to the next
for middle in along(1150, 260):
    tall, wide = rng.uniform(1.25, 1.9), rng.uniform(190, 420)
    for k in np.argsort(-np.abs(np.linspace(-1, 1, 7))):
        t = np.linspace(-1, 1, 7)[k]
        up = tall * (1 - .62 * abs(t) ** 1.4) * rng.uniform(.82, 1.12)
        lay([east, west, east_a, west_a, east_b, west_b][rng.integers(6)], middle + t * wide + rng.uniform(-30, 30), 399, rng.uniform(.75, 1.35), up, flip(), rng.uniform(-.16, .16), rng.uniform(.8, .97), (pale, .10 * up / 1.9 + .03), rng.uniform(.9, 1.0), peak=True)
# the middle distance: its color by height first, then his hills and water over it
G = np.zeros((H, 3), np.float32)
right = clear & (xx > 712) & (xx < 975)
left = clear & (xx > 112) & (xx < 300)
for y in range(396, 600): G[y] = .5 * A[y][right[y]].mean(0) + .5 * A[y][left[y]].mean(0)
for y in range(600, H):
    q = clear[y] & ((xx[y] > 26) & (xx[y] < 200) | (xx[y] > 880) & (xx[y] < 975)) & ~((yy[y] > 795) & (xx[y] < 62))
    G[y] = A[y][q].mean(0)
G[:396] = G[396:404].mean(0)
G[396:] = nd.gaussian_filter1d(G[396:], 9, axis=0, mode="nearest")
edge = ss(392, 404, np.arange(H, dtype=np.float32)[:, None] + cloud(1, W, 30, 5) * 2.0)[..., None]
land = land * (1 - edge) + G[:, None] * edge
for x in along(420, 150): lay(bay, x, 398 + rng.uniform(-1, 1), rng.uniform(.9, 1.8), rng.uniform(.7, 1.1), flip(), much=.9)
for r in range(4):
    for x in along(150, 80, r * 45): lay([hills, hills_b, haze][rng.integers(3)], x, 403 + rng.uniform(-4, 50), rng.uniform(.9, 1.7), rng.uniform(.75, 1.15), flip(), much=.8, tone=rng.uniform(.92, 1.08))
for x in along(300, 120): lay(lake, x, 534 + rng.uniform(-8, 26), rng.uniform(1.0, 2.0), rng.uniform(.8, 1.25), flip(), much=.92)
for x in along(380, 150): lay(lake_b, x, 590 + rng.uniform(-8, 8), rng.uniform(1.2, 2.3), rng.uniform(.9, 1.2), flip(), much=.9)
# drawn out wide and thin into dark shores: at its own size one sees the same tree again and again
for x in along(900, 380): lay(dark, x, 572 + rng.uniform(-60, 10), rng.uniform(3.0, 5.5), rng.uniform(.28, .5), flip(), much=.55)
# the near side of the water
for x in along(170, 80): lay([terrace, terrace, rocks][rng.integers(3)], x, 770 + rng.uniform(-20, 20), rng.uniform(1.3, 2.4), rng.uniform(.7, .95), flip(), much=.85, tone=rng.uniform(.9, 1.05))
for x in along(330, 130): lay(terrace, x, 752 + rng.uniform(-14, 10), rng.uniform(.9, 1.6), rng.uniform(.8, 1.05), flip(), much=.95)
for x in along(620, 260): lay(clump, x, 634 + rng.uniform(-18, 16), rng.uniform(.9, 2.4), rng.uniform(.6, 1.0), flip(), much=.95)
for x in along(210, 110): lay([rocks, rocks_a][rng.integers(2)], x, 722 + rng.uniform(-16, 14), rng.uniform(.9, 1.7), rng.uniform(.6, 1.12), flip(), rng.uniform(-.14, .14), tone=rng.uniform(.84, 1.06))
ground = ss(752, 800, np.arange(H, dtype=np.float32)[:, None] + cloud(1, W, 60, 6) * 12)[..., None]
land = land * (1 - ground) + G[:, None] * ground
for r in range(3):
    for x in along(190, 100, r * 60): lay(road, x, 862 + rng.uniform(-40, 18), rng.uniform(1.4, 3.0), rng.uniform(.75, 1.1), flip(), rng.uniform(-.25, .25), .9, tone=rng.uniform(.92, 1.06))
for x in along(290, 150): lay(earth, x, 806 + rng.uniform(-24, 34), rng.uniform(1.0, 2.2), rng.uniform(.55, 1.05), flip(), rng.uniform(-.1, .1), .97, tone=rng.uniform(.9, 1.05))
# he laid all of it in one light, uneven only over long stretches
land *= (1 + .05 * cloud(1, W, 300, 8))[..., None]

# ---- and where he painted it himself, it stays as he painted it
X = (np.arange(W) - MID) / F
near = np.abs(X) < .18
px = np.where(near, np.tan(np.clip(X, -.3, .3)) * F + 500, -99)
col = np.flatnonzero((px > 2) & (px < 997))
cx, cy = np.meshgrid(px[col], np.arange(H))
cy = (cy - 395) / np.cos(X[col])[None] + 395
keep = ~nd.binary_dilation(her, iterations=2) & ~(nd.binary_dilation(her, iterations=14) & (yy > 660)) & ~((yy > 690) & (xx > 962)) & (xx > 20) & (xx < 984) & ~((yy > 765) & ((xx < 62) | (xx > 930))) & (yy < 872) & (yy > 10)
soft = nd.distance_transform_edt(keep)
soft = ss(0, 26, soft + np.minimum(cloud(H, 1000, 9, 31) * 6, 0)).astype(np.float32)
m = nd.map_coordinates(soft, [cy, cx], order=1, mode="nearest")
low = ss(14, 40, np.minimum(px[col], 1000 - px[col]))[None]
side = ss(14, 190, np.minimum(px[col], 1000 - px[col]))[None]
down = ss(225, 300, np.arange(H, dtype=np.float32))[:, None]
m = m * (side * (1 - down) + low * down)
# What the frame cuts through goes on beyond it, drawn out ever wider, until the land from elsewhere has taken over.
beyond = np.zeros((H, W, 3), np.float32); share = np.zeros((H, W), np.float32); mount = np.zeros((440, W), np.float32)
for edge_, sign in ((26, -1), (972, 1)):
    far = np.arange(-40, 330, dtype=np.float32)
    # Quickly wider and sliding downhill, or one would see the same shape twice, face to face.
    into = .30 * np.maximum(far, 0) + 16 * (1 - np.exp(-np.maximum(far, 0) / 22)) + np.minimum(far, 0)
    at = MID + sign * (far + abs(edge_ - 500)); k = at.astype(int)
    v = np.arange(H, dtype=np.float32)[:, None] + cloud(H, len(far), 60, 40 + sign)[:] * 9 * ss(10, 120, far)[None]
    v = v - np.exp(-((v - 500) / 170) ** 2) * (.42 if sign < 0 else -.30) * np.maximum(far, 0)[None] * ss(396, 440, v)
    u = np.broadcast_to((edge_ - sign * into)[None], v.shape)
    ok = nd.map_coordinates((~nd.binary_dilation(her, iterations=8) & ~((yy > 740) & ((xx < 66) | (xx > 926)))).astype(np.float32), [v, u], order=1, mode="nearest")
    ok = np.minimum(nd.gaussian_filter(ok, 7), np.clip(ok, 0, 1)) * ss(745, 700, np.arange(H, dtype=np.float32))[:, None]
    fade = ok * ss(190, 30, far + 30 * cloud(H, len(far), 22, 60 + sign))
    fade[:300] *= ss(200, 300, np.arange(300, dtype=np.float32))[:, None]
    beyond[:, k] = np.stack([nd.map_coordinates(A[..., c], [v, u], order=1, mode="nearest") for c in range(3)], -1); share[:, k] = fade
    mount[:, k] = nd.map_coordinates(np.where(yy > 392, 1, matte).astype(np.float32), [v[:440], u[:440]], order=1, mode="nearest")
land = land * (1 - share[..., None]) + beyond * share[..., None]
peaks = peaks * (1 - share[:440]) + mount * share[:440]
own = np.stack([nd.map_coordinates(A[..., c], [cy, cx], order=1, mode="nearest") for c in range(3)], -1)
land[:, col] = land[:, col] * (1 - m[..., None]) + own * m[..., None]
mt = nd.map_coordinates(np.where(yy > 392, 1, matte).astype(np.float32), [cy, cx], order=1, mode="nearest")
sk = np.where(mt[..., None] > .5, S[:, None], own)
sk = nd.gaussian_filter(sk, (3, 3, 0)) * mt[..., None] + own * (1 - mt[..., None])
k = m[:440, :, None]
sky[:, col] = sky[:, col] * (1 - k) + sk[:440] * k
peaks[:, col] = peaks[:, col] * (1 - k[..., 0]) + mt[:440] * k[..., 0]
peaks *= 1 - ss(404, 424, np.arange(440, dtype=np.float32))[:, None]

out = np.zeros((2048, W, 3), np.float32)
out[:H] = land; out[H:900] = land[H - 1]
out[900:1340] = sky; out[1340:1360] = sky[-1]
out[1360:1800] = peaks[..., None]
g = np.random.default_rng(9).uniform(-.5, .5, out.shape) / 255
im = Image.fromarray((np.clip(out + g, 0, 1) * 255 + .5).astype(np.uint8))
im.save(OUT + "/lisa-land.jpg", quality=93, subsampling=0)
im.crop((MID - 1500, 0, MID + 1500, H)).resize((2000, 587), Image.LANCZOS).save(OUT + "/v-mid.jpg", quality=90)
im.crop((MID + 700, 0, MID + 2700, H)).save(OUT + "/v-right.jpg", quality=90)
im.crop((MID - 2700, 0, MID - 700, H)).save(OUT + "/v-left.jpg", quality=90)
im.crop((MID - 1500, 900, MID + 1500, 1800)).resize((1500, 450)).save(OUT + "/v-sky.jpg", quality=90)
