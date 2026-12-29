"""The wagon on the roads between his paintings: its wheels, one round of a film loop.

    <a python with numpy, scipy and soundfile> art/sound/wheels.py <the recording, 437077.wav>

"G52-06-Buckboard Wagon" by craigsmith, freesound.org/s/437077, CC0; it is not in the repository. A voice says its number in
the first two seconds, and that is left out. After it the same ten seconds of wagon go around, as the studio's loop did, so
one round of it joins up with itself. How fast and how loud it is heard follows from the wagon (LandSound.cs)."""
import sys
from pathlib import Path

import numpy as np
import soundfile as sf
from scipy.ndimage import uniform_filter1d
from scipy.signal import butter, resample_poly, sosfiltfilt

SR = 44100
OUT = Path(__file__).resolve().parents[2] / "unity/Assets/Lucid/Art/Resources/LucidArtSound/wheels-0.ogg"
FIRST, LAST = 5.0, 48.0         # seconds of the recording with nothing but the wagon in them
ROUND = 10.0738                 # seconds until the same comes again
JOIN = 0.12


def main():
    x, rate = sf.read(sys.argv[1], always_2d=True)
    x = resample_poly(x.mean(1), 147, 160) if rate == 48000 else x.mean(1)
    # Under this there is only the rumble of the film, over it only its hiss.
    x = sosfiltfilt(butter(2, 55, "high", fs=SR, output="sos"), x)
    x = sosfiltfilt(butter(4, 7600, "low", fs=SR, output="sos"), x)
    # The loop swells once in every round, which would be heard as a beat on a long road: its slow swell is evened out.
    slow = np.sqrt(uniform_filter1d(x ** 2, int(1.5 * SR)))
    x = x * (np.median(slow[int(FIRST * SR):int(LAST * SR)]) / np.maximum(slow, 1e-4))
    # Where the end of a round is most like what came before its beginning.
    join, about, best = int(JOIN * SR), int(ROUND * SR), (-1.0, 0, 0)
    for at in range(int(FIRST * SR), int(LAST * SR) - about - join - 400, SR // 10):
        head = x[at - join:at]
        far = x[at - join + about - 400:at + about + 400]
        like = np.correlate(far, head, "valid") / (np.linalg.norm(head) * np.sqrt(np.convolve(far ** 2, np.ones(join), "valid")) + 1e-9)
        k = int(like.argmax())
        best = max(best, (float(like[k]), at, about - 400 + k))
    like, at, long = best
    y = x[at:at + long].copy()
    # Its last moment goes over into what came before its first.
    turn = np.linspace(0, 1, join)
    ends, comes = y[-join:], x[at - join:at]
    y[-join:] = (ends * (1 - turn) + comes * turn) / np.sqrt((1 - turn) ** 2 + turn ** 2 + 2 * max(like, 0) * turn * (1 - turn))
    y *= 0.6 / np.abs(y).max()
    sf.write(OUT, y, SR, format="OGG", subtype="VORBIS")
    print(f"{OUT.name}  from {at / SR:.2f} s  {long / SR:.4f} s long  its ends {like:.2f} alike  level {20 * np.log10(np.sqrt((y ** 2).mean())):.1f} dB  {OUT.stat().st_size // 1024} KB")


if __name__ == "__main__":
    main()
