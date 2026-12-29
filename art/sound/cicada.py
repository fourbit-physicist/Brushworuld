"""Cicadas at noon, made here from nothing: a grove full of them, and one close by.

    <a python with numpy, scipy and soundfile> art/sound/cicada.py

A cicada of the south says a short dry "tch" about five times a second. Each is a run of clicks that ring near 4.7 kHz. The grove is
many of them, near and far, each at its own pace. Both go around without a seam. Runs on this Mac only."""
from pathlib import Path

import numpy as np
import soundfile as sf
from scipy.signal import butter, sosfilt

SR = 48000
OUT = Path(__file__).resolve().parents[2] / "unity/Assets/Lucid/Art/Resources/LucidArtSound"
rng = np.random.default_rng(1803)


def ring(note, long_=0.0022):
    t = np.arange(int(SR * long_ * 5)) / SR
    return np.exp(-t / long_) * np.sin(2 * np.pi * note * t)


def one(seconds, pace, note, breath=0.35):
    """One singer that comes out even: a whole number of calls in the time."""
    n = int(seconds * SR)
    calls = round(seconds * pace)
    out = np.zeros(n)
    click = ring(note)
    high = ring(note * 1.32, 0.0014)
    click[:len(high)] += 0.4 * high
    swell = 1 + breath * np.sin(2 * np.pi * np.arange(calls) * 2 / calls + rng.uniform(0, 6.28))
    for c in range(calls):
        start = (c + rng.normal(0, 0.02)) * n / calls
        clicks = rng.integers(15, 20)
        for k in range(clicks):
            at = int(start + k * SR * 0.0052 * (1 + rng.normal(0, 0.03))) % n
            level = swell[c] * np.sin(np.pi * (k + 0.7) / (clicks + 0.7)) ** 0.7 * rng.uniform(0.75, 1.0)
            out[np.arange(at, at + len(click)) % n] += click * level
    return out


def soft(x, top):
    """Far off, the highest part is lost. Run twice around, so the end meets the beginning."""
    return sosfilt(butter(2, top, "low", fs=SR, output="sos"), np.concatenate([x, x]))[len(x):]


def write(name, x, level):
    x = np.tanh(x * level / np.sqrt((x ** 2).mean()) / 0.9) * 0.9
    x = x[:, None] if x.ndim == 1 else x
    sf.write(OUT / f"{name}.ogg", x, SR, format="OGG", subtype="VORBIS")
    print(f"{name}: {len(x) / SR:.1f} s, {x.shape[1]} ch, rms {np.sqrt((x ** 2).mean()):.3f}, peak {np.abs(x).max():.2f}")


def main():
    long_ = 16.0
    grove = np.zeros((int(long_ * SR), 2))
    for k in range(22):
        far = rng.uniform(0.15, 1.0)
        side = rng.uniform(0.1, 0.9)
        x = soft(one(long_, rng.uniform(4.6, 6.2), rng.uniform(4200, 5300)), 11000 - 6500 * far) * (1.1 - far) ** 1.4
        grove += np.roll(x, rng.integers(len(x)))[:, None] * [np.sqrt(1 - side), np.sqrt(side)]
    write("cicadas", grove, 0.05)
    write("cicada", one(8.0, 5.25, 4700, 0.2), 0.07)


if __name__ == "__main__":
    main()
