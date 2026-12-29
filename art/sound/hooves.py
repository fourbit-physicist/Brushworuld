"""The horse on the roads between his paintings: single hoofbeats, cut out of a recording.

    <a python with numpy, scipy and soundfile> art/sound/hooves.py <folder with 1854/1854.ogg>

"Horse walking on a path" (1854) by Joseph Sardin, bigsoundbank.com, CC0; it is not in the repository. It gives hoof-0 to
hoof-7. When each is heard follows from the horse's own legs (LandCarriage.cs), so nothing here has a rhythm. At a walk and
at a trot the listener built into macOS hears a horse in them; it heard a door in the library's trot (0610), made in a studio."""
import sys
from pathlib import Path

import numpy as np
import soundfile as sf
from scipy.signal import butter, find_peaks, resample_poly, sosfilt

SR = 44100
OUT = Path(__file__).resolve().parents[2] / "unity/Assets/Lucid/Art/Resources/LucidArtSound"
MANY = 8


def beats(path, name, apart, lead, tail, peak):
    x, rate = sf.read(path, always_2d=True)
    x = resample_poly(x.mean(1), 147, 160) if rate == 48000 else x.mean(1)
    x = sosfilt(butter(2, 70, "high", fs=SR, output="sos"), x)
    k = int(0.005 * SR)
    bright = sosfilt(butter(2, 300, "high", fs=SR, output="sos"), x)
    e = np.sqrt(np.convolve(bright ** 2, np.ones(k) / k, "same"))[::k]
    at, _ = find_peaks(e, height=np.median(e) * 4, distance=int(0.08 / 0.005))
    found = []
    for i in at:
        a, b = i * k - int(lead * SR), i * k + int(tail * SR)
        if a < 0 or b > len(x):
            continue
        # One beat alone: nothing else within reach comes near its loudness.
        near = [e[j] for j in at if j != i and -apart[0] < (j - i) * 0.005 < apart[1]]
        found.append((e[i] / max(near, default=np.median(e)), i, a, b))
    # The loudest few tell of a stumble and the faintest of the far side, so take those nearest the middle.
    clean = sorted(sorted(found, reverse=True)[:MANY * 2], key=lambda f: abs(np.log(e[f[1]] / np.median([e[g[1]] for g in found]) / 2)))[:MANY]
    if len(clean) < MANY:
        raise SystemExit(f"{name}: only {len(clean)} beats")
    for n, (alone, i, a, b) in enumerate(sorted(clean, key=lambda f: f[1])):
        y = x[a:b].copy()
        m, f = int(0.004 * SR), int(0.09 * SR)
        y[:m] *= np.linspace(0, 1, m)
        y[-f:] *= np.cos(np.linspace(0, np.pi / 2, f)) ** 2
        y *= peak / np.abs(y).max()
        out = OUT / f"{name}-{n}.ogg"
        sf.write(out, y, SR, format="OGG", subtype="VORBIS")
        print(f"{out.name:12s} from {i * 0.005:5.2f} s  {len(y) / SR:.2f} s  {alone:4.1f} times the next loudest near it  {out.stat().st_size // 1024} KB")


def main():
    beats(Path(sys.argv[1]) / "1854/1854.ogg", "hoof", (0.12, 0.26), 0.02, 0.30, 0.7)


if __name__ == "__main__":
    main()
