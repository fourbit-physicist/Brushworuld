"""What is heard in the painted places: makes, levels and packs the app's files.

    <a python with numpy, scipy and soundfile> art/sound/ship.py <folder of made sounds> [name ...]

The folder is what Render.cs writes. With names, only those are made again. Wind, steps, bell, cat, crows, strings and piano
are recordings, all CC0; they are not in the repository. LUCID_RECORDINGS names the folder shared with the core app,
LUCID_FOUND the one with this place's own (<number>/<number>.ogg), LUCID_MURMUR the folder murmur.py fills, and LUCID_BAND the folder with the core app's band.py.
Every file here has a row in the scene's ledger."""
import os
import sys
from pathlib import Path

sys.dont_write_bytecode = True
HERE = Path(__file__).resolve().parent
sys.path.insert(0, os.environ.get("LUCID_BAND", str(HERE.parents[1] / "music")))
import numpy as np
import soundfile as sf
from scipy.signal import butter, fftconvolve, resample_poly, sosfilt, sosfiltfilt
from band import REC, SR, Player, Tape, midi as M

OUT = Path(os.environ.get("LUCID_OUT") or HERE.parents[1] / "unity" / "Assets" / "Lucid" / "Art" / "Resources" / "LucidArtSound")
FOUND = Path(os.environ.get("LUCID_FOUND", str(REC / "found")))
ONLY = set(sys.argv[2:])
rng = np.random.default_rng(18)


def load(path, mono=True):
    x, sr = sf.read(path, always_2d=True)
    x = x.mean(1) if mono else x
    return resample_poly(x, 147, 160, axis=0) if sr == 48000 else x


def low(x, hz, n=1):
    return sosfilt(butter(n, hz, "low", fs=SR, output="sos"), x, axis=0)


def high(x, hz, n=2):
    return sosfilt(butter(n, hz, "high", fs=SR, output="sos"), x, axis=0)


def even(x, level):
    return x * level / np.sqrt((x ** 2).mean())


def two_ears(x, seconds):
    """One microphone at two different moments, so the two ears never hear the same gust."""
    m = int(seconds * SR)
    return np.stack([x[:len(x) - m], x[m:]], 1)


def calm(x, over=1.6):
    """Holds down whatever is suddenly louder than what goes on around it, such as a slap against wood."""
    def level(hz):
        return np.sqrt(np.maximum(sosfiltfilt(butter(1, hz, "low", fs=SR, output="sos"), (x ** 2).mean(1)), 1e-12))
    return x * np.minimum(1, over * level(.25) / level(12))[:, None]


def lapping(x, seconds=41, join=1.0):
    """Goes on from a few seconds of it: pieces laid over one another in no order, two at a time, each a little turned to the other ear."""
    r = np.random.default_rng(1)
    out = np.zeros((int((seconds + 6) * SR), 2))
    for layer in range(2):
        t, last = -r.uniform(0, 2), None
        while t < seconds + 5:
            long_ = r.uniform(2.4, 3.6)
            start = r.uniform(0, len(x) / SR - long_)
            if last is not None and abs(start - last) < .8:
                continue
            last = start
            n, j = int(long_ * SR), int(join * SR)
            w = np.ones(n)
            w[:j] = np.sin(np.linspace(0, np.pi / 2, j))
            w[-j:] = np.cos(np.linspace(0, np.pi / 2, j))
            piece = x[int(start * SR):int(start * SR) + n] * w[:, None]
            if layer:
                piece = piece[:, ::-1] * .7
            i = int(t * SR)
            a, b = max(0, -i), min(n, len(out) - i)
            if b > a:
                out[i + a:i + b] += piece[a:b]
            t += long_ - join
    return round_again(out, 5)


def oar(x, start, long_=1.5):
    """A blade drawn through still water: it comes, and it goes, with no knock at either end."""
    n = int(long_ * SR)
    t = np.linspace(0, 1, n)
    y = calm(x, 1.1)[int(start * SR):int(start * SR) + n]
    y = low(np.tanh(y / (2.2 * np.sqrt((y ** 2).mean()))), 2600)
    return y * (np.sin(np.pi * t ** .62) ** 1.6)[:, None]


def round_again(x, lap):
    """A loop with no join: its end is laid under its beginning."""
    m = int(lap * SR)
    k = np.linspace(0, np.pi / 2, m).reshape((-1,) + (1,) * (x.ndim - 1))
    y = x[:len(x) - m].copy()
    y[:m] = y[:m] * np.sin(k) + x[-m:] * np.cos(k)
    return y


def wanted(name):
    return not ONLY or name.split("-")[0] in ONLY


def write(name, x, level=None, peak=0.84):
    """`level` is how loud a sound that goes on is, on average; a single call is set by its peak."""
    if level is not None:
        x = np.tanh(even(x, level) / 0.9) * 0.9
    else:
        x = x * peak / np.abs(x).max()
    x = x[:, None] if x.ndim == 1 else x
    if not np.isfinite(x).all() or np.abs(x).max() > 0.95:
        raise SystemExit(f"{name}: a bad value, or too loud")
    with sf.SoundFile(OUT / f"{name}.ogg", "w", SR, x.shape[1], format="OGG", subtype="VORBIS") as f:
        for i in range(0, len(x), 65536):
            f.write(x[i:i + 65536])
    seam = np.abs(x[0] - x[-1]).max() / np.abs(np.diff(x, axis=0)).max()
    print(f"{name:10s} {len(x) / SR:5.1f} s  {x.shape[1]} ch  rms {np.sqrt((x ** 2).mean()):.3f}  peak {np.abs(x).max():.2f}  join/largest step {seam:.2f}  {(OUT / (name + '.ogg')).stat().st_size // 1024} KB")


def satie():
    """The first sixteen bars of the first Gymnopedie (1888), played by a person and not a clock, in a small plastered room."""
    grand = Player("piano", "v1|v2")
    beat = 0.88
    t = Tape(48 * beat + 6)
    now = 0.5
    tune = {8: [(0, "F#4", 11.5)]}
    for b in (4, 12):
        tune.update({b: [(1, "F#5", 1), (2, "A5", 1)], b + 1: [(0, "G5", 1), (1, "F#5", 1), (2, "C#5", 1)],
                     b + 2: [(0, "B4", 1), (1, "C#5", 1), (2, "D5", 1)], b + 3: [(0, "A4", 3)]})
    for bar in range(16):
        q = beat * (1.12 if bar % 8 == 7 else 1.05 if bar % 4 == 3 else .97 if bar % 4 == 1 else 1) * (1 + rng.normal(0, .008))
        swell = np.sin(np.pi * (bar % 4 + .5) / 4)

        def press(at, n, beats, loud, bright):
            t.put(grand.note(M(n), beats * q, loud * (1 + rng.normal(0, .06)), .002, 1.1, bright), now + at * q + rng.normal(0, .009), (M(n) - 62) / 90, .22)

        home = bar % 2 == 0
        press(-.02, "G2" if home else "D2", 3.0, .52 + .06 * swell, 1500)
        for k, n in enumerate(("B3", "D4", "F#4") if home else ("A3", "C#4", "F#4")):
            press(1 + .012 * k, n, 2.0, .26 + .03 * k + .04 * swell, 1700)
        for at, n, d in tune.get(bar, []):
            press(at + .02, n, d + .12, .74 + .16 * swell, 3000)
        now += 3 * q
    n = int((now + 4) * SR)
    x = t.dry[:n]
    r = np.random.default_rng(4)
    m = int(.9 * SR)
    e = np.arange(m) / SR
    room = np.stack([low(r.standard_normal(m), 3800) * 10 ** (-3 * e / .75) for _ in (0, 1)], 1)
    room[:int(.004 * SR)] = 0
    room /= np.sqrt((room ** 2).sum(0))
    x = x + .42 * np.stack([fftconvolve(t.wet[:n, c] * 2.2, room[:, c])[:n] for c in (0, 1)], 1)
    # One place in the world, so one channel; then the pianist sits a while before starting again.
    return np.concatenate([x.mean(1), np.zeros(14 * SR)])


NIGHT = (("cello G2", "viola D3", "viola B3", "violin F#4"), ("cello D2", "viola A3", "viola C#4", "violin F#4"),
         ("cello G2", "viola B3", "violin D4", "violin A4"), ("cello D2", "viola A3", "violin D4", "violin F#4"))
# The Scream's evening: one low note that never moves, and over it a minor chord that keeps almost settling.
DUSK = (("cello D2", "cello A2", "viola F3", "viola E4"), ("cello D2", "cello A#2", "viola F3", "viola D4"),
        ("cello D2", "cello A2", "viola E3", "viola C#4"), ("cello D2", "cello G#2", "viola F3", "viola D4"))


def strings(chords=NIGHT):
    """The evening itself: four desks of real strings on a few chords, breathing in and out, round and round. The night's are
    the piano's own two."""
    who = dict(cello=Player("cello", "v1"), viola=Player("viola", "v1"), violin=Player("violin", "^v1"))
    t = Tape(len(chords) * 8.6)
    for k, chord in enumerate(chords):
        for i, voice in enumerate(chord):
            name, n = voice.split()
            for again in (0, 1):
                t.put(who[name].note(M(n), 5.2, (.40, .30, .26, .26)[i] * (1 - .1 * again), 2.8, 3.6, (1400, 2200, 2400, 3200)[i]),
                      k * 8.6 + .3 * i + 4.6 * again + abs(rng.normal(0, .06)), (.35, .1, -.1, -.4)[i], .75)
    t.finish(OUT / "strings.wav", seam=True)
    x, _ = sf.read(OUT / "strings.wav")
    (OUT / "strings.wav").unlink()
    return x


def scream(lasts=15.0, height=7.4):
    """The scream through nature. No one is in it: sixteen real strings on notes that do not belong together, the high ones
    drawn up and the low ones down until it is over the person, with the wind through the trees blown into a howl. It
    comes on slowly and goes slowly, so that nobody is startled."""
    n = int(lasts * SR)
    t = np.arange(n) / SR
    swell = np.where(t < height, np.sin(np.pi / 2 * np.clip(t / height, 0, 1)) ** 2.4, np.cos(np.pi / 2 * np.clip((t - height) / (lasts - height), 0, 1)) ** 1.7)
    bend = np.where(t < height, np.sin(np.pi / 2 * np.clip(t / height, 0, 1)) ** 3, np.cos(np.pi / 2 * np.clip((t - height) / (lasts - height), 0, 1)) ** 1.2)
    who = dict(cello=Player("cello", "v1"), viola=Player("viola", "v1"), violin=Player("violin", "^v1"))
    out = np.zeros((n, 2))
    for up, loud, voices in ((-4, .9, "cello D2|cello D#2|cello A2|cello G#2"), (2.5, 1.0, "viola F3|viola E3|viola B3|viola C4|violin F#4"),
                             (6, .62, "violin C5|violin C#5|violin G5|violin F#5|violin E5|violin D#5")):
        tape = Tape(lasts + 9)
        for i, voice in enumerate(voices.split("|")):
            name, note = voice.split()
            for again in range(9):
                tape.put(who[name].note(M(note), 3.0, .3, 1.3, 1.7), max(0, again * 2.6 + rng.normal(0, .25)), -.8 + 1.6 * i / max(1, len(voices.split("|")) - 1), .7)
        tape.finish(OUT / "part.wav", seam=False)
        x, _ = sf.read(OUT / "part.wav")
        (OUT / "part.wav").unlink()
        at = 1.5 * SR + np.cumsum(2 ** ((up * bend + .12 * np.sin(2 * np.pi * 4.6 * t) * bend) / 12))
        out += loud * np.stack([np.interp(at, np.arange(len(x)), x[:, c]) for c in (0, 1)], 1)
    # The wind, through a throat that opens as it comes.
    air = two_ears(high(load(REC / "nature/0904.ogg")[40 * SR:], 120), 23.0)[:n]
    howl = np.zeros_like(out)
    for k, hz in enumerate((260, 420, 640, 900, 1250)):
        near = np.exp(-((bend * 4 - k) / 1.1) ** 2)[:, None]
        howl += near * even(sosfilt(butter(2, (hz * .93, hz * 1.07), "band", fs=SR, output="sos"), air, axis=0), .1)
    out = (out + .75 * howl) * (swell * (1 + .10 * np.sin(2 * np.pi * 6.3 * t) * bend))[:, None]
    return np.tanh(out / np.abs(out).max() * 1.6)


def waltz():
    """The café's piano: a slow waltz written here for this room, thirty-two bars and round again, a little out of true as
    such a piano is. Heard from the terrace it is mostly its low notes."""
    grand = Player("piano", "v1|v2")
    beat, now = 0.40, 0.4
    chords = {"Gm": ("G2", "A#3", "D4", "G4"), "D7": ("D2", "A3", "C4", "F#4"), "Cm": ("C3", "G3", "C4", "D#4"), "Bb": ("A#2", "A#3", "D4", "F4"),
              "F7": ("F2", "A3", "D#4", "F4"), "Eb": ("D#2", "G3", "A#3", "D#4"), "G7": ("G2", "B3", "D4", "F4")}
    bars = "Gm Gm D7 D7 D7 D7 Gm Gm G7 G7 Cm Cm Gm D7 Gm Gm Bb Bb F7 F7 F7 F7 Bb Bb Eb Eb Bb G7 Cm D7 Gm Gm".split()
    tune = [[(0, "D5", 2), (2, "G5", 1)], [(0, "F#5", 1), (1, "G5", 1), (2, "A#5", 1)], [(0, "A5", 3)], [(1, "F#5", 1), (2, "D5", 1)],
            [(0, "C5", 2), (2, "F#5", 1)], [(0, "E5", 1), (1, "F#5", 1), (2, "A5", 1)], [(0, "G5", 3)], [(2, "D5", 1)],
            [(0, "G5", 2), (2, "F5", 1)], [(0, "D5", 2), (2, "B4", 1)], [(0, "C5", 2), (2, "D#5", 1)], [(0, "G5", 3)],
            [(0, "A#5", 1), (1, "A5", 1), (2, "G5", 1)], [(0, "F#5", 2), (2, "A5", 1)], [(0, "G5", 3)], [(2, "F5", 1)],
            [(0, "D5", 2), (2, "F5", 1)], [(0, "A#5", 2), (2, "A5", 1)], [(0, "G5", 2), (2, "F5", 1)], [(0, "C5", 3)],
            [(0, "D#5", 2), (2, "G5", 1)], [(0, "F5", 2), (2, "D#5", 1)], [(0, "D5", 3)], [(1, "F5", 1), (2, "A#5", 1)],
            [(0, "G5", 2), (2, "A#5", 1)], [(0, "D#5", 2), (2, "G5", 1)], [(0, "F5", 2), (2, "D5", 1)], [(0, "B4", 1), (1, "D5", 1), (2, "G5", 1)],
            [(0, "D#5", 2), (2, "C5", 1)], [(0, "D5", 1), (1, "F#5", 1), (2, "A5", 1)], [(0, "G5", 3)], []]
    t = Tape(2 * 32 * 3 * beat * 1.1 + 6)
    for turn in (0, 1):
        for bar, name in enumerate(bars):
            q = beat * (1.35 if bar == 31 else 1.10 if bar % 8 == 7 else 1.0 if bar % 2 else 1.03) * (1 + rng.normal(0, .012))

            def press(at, n, beats, loud, bright):
                t.put(grand.note(M(n) - .08 + .10 * ((M(n) * 7) % 5 - 2) / 2, beats * q, loud * (1 + rng.normal(0, .08)), .002, .5, bright), now + at * q + rng.normal(0, .010), (M(n) - 62) / 90, .22)

            chord = chords[name]
            press(0, chord[0], 1.0, .50, 1500)
            # The second beat comes a hair early, as it does under a dancer.
            for at in (.96, 2.0):
                for n in chord[1:]:
                    press(at, n, .45, .20, 1600)
            for at, n, d in tune[bar]:
                press(at, n, d * .96, .62 + .10 * np.sin(np.pi * (bar % 8 + .5) / 8), 2800)
                if turn and d >= 2:
                    press(at, n[:-1] + str(int(n[-1]) - 1), d * .9, .30, 2200)
            now += 3 * q
    x = t.dry[:int((now + 3) * SR)].mean(1) + .5 * t.wet[:int((now + 3) * SR)].mean(1)
    return np.concatenate([x, np.zeros(9 * SR)])


def talk(voices, lasts=50):
    """People at tables, some way off: many made voices speaking French at once, each turned away and softened until no
    word can be made out, with a glass set down now and then. `voices` is a folder of single lines (murmur.py)."""
    lines = [load(p) for p in sorted(Path(voices).glob("*.wav"))]
    if not lines:
        raise SystemExit("no voices: run murmur.py first")
    n = (lasts + 6) * SR
    out = np.zeros(n)
    for seat in range(9):
        at, far = rng.uniform(0, 5), rng.uniform(.45, 1)
        while at < lasts + 4:
            x = lines[rng.integers(len(lines))]
            x = low(even(x, .08), rng.uniform(900, 1700), 2) * far * rng.uniform(.7, 1.1)
            i = int(at * SR)
            m = min(len(x), n - i)
            out[i:i + m] += eased(x, .03, .08)[:m]
            at += len(x) / SR + rng.uniform(.6, 6.5)
    for k in range(11):
        x = load(sorted((REC / "glass").glob("*.wav"))[k % 4])
        # Only the touch of it: a glass set down does not ring on.
        first = max(0, int(np.argmax(np.abs(x) > .2 * np.abs(x).max())) - 200)
        cut = eased(x[first:first + int(.16 * SR)], .001, .15)
        cut = np.interp(np.arange(0, len(cut), rng.uniform(2.6, 3.8)), np.arange(len(cut)), cut)
        i = int(rng.uniform(1, lasts) * SR)
        out[i:i + len(cut)] += cut / np.abs(cut).max() * rng.uniform(.03, .08)
    m = int(.5 * SR)
    e = np.arange(m) / SR
    room = low(np.random.default_rng(6).standard_normal(m), 2500) * 10 ** (-3 * e / .5)
    out = high(out + .5 * fftconvolve(out, room / np.sqrt((room ** 2).sum()))[:n], 120)
    return round_again(out, 6)


def fountain(lasts=24):
    """Four thin streams falling into a basin, made from what such a sound is: a great many small bubbles, each ringing for
    a moment at the note its size gives it and rising as it nears the surface."""
    n = (lasts + 3) * SR
    out = np.zeros(n)
    for _ in range((lasts + 3) * 190):
        hz = np.exp(rng.normal(np.log(1150), .55))
        long = min(.12, 14 / hz)
        t = np.arange(int(long * SR)) / SR
        x = np.sin(2 * np.pi * hz * (t + rng.uniform(0, 3) * t * t)) * np.exp(-t * 6.5 / long) * np.minimum(1, t * hz * 2)
        i = rng.integers(0, n - len(x))
        out[i:i + len(x)] += x * rng.pareto(2.6) * (600 / hz) ** .35
    hiss = low(high(rng.standard_normal(n), 900), 5200, 2)
    slow = 1 + .25 * np.interp(np.arange(n), np.linspace(0, n, lasts * 3), rng.normal(0, 1, lasts * 3))
    return round_again((even(out, .1) + even(hiss, .016)) * slow, 3)


def breath(shape, dark, bright, seed):
    """Air through a throat or a nose: noise, shaped. `shape` is how strongly it runs at every moment."""
    air = np.random.default_rng(seed).standard_normal(len(shape))
    body = even(high(low(air, bright, 2), dark, 2), .1) + .5 * even(high(low(air, dark * 2.2, 2), dark * .7, 2), .1)
    return body * shape


def pant(seed, breaths=6):
    """A dog that is pleased: in and out, quick and soft, the out-breath lower."""
    r = np.random.default_rng(seed)
    out = []
    for k in range(breaths):
        for dark, bright, loud, long in ((900, 4200, .55, .15), (420, 2300, 1.0, .19)):
            n = int(long * r.uniform(.9, 1.12) * SR)
            t = np.linspace(0, 1, n)
            out.append(breath(np.sin(np.pi * t ** .8) ** 1.6 * loud * r.uniform(.8, 1) * np.sin(np.pi * (k + .7) / (breaths + .4)) ** .5, dark, bright, seed * 100 + len(out)))
            out.append(np.zeros(int(.012 * SR)))
    return np.concatenate(out)


def sniff(seed, many=4):
    r = np.random.default_rng(seed)
    out = []
    for k in range(many):
        t = np.linspace(0, 1, int(r.uniform(.07, .10) * SR))
        out += [breath(np.sin(np.pi * t ** .6) ** 1.3 * r.uniform(.6, 1), 1500, 6500, seed * 90 + k), np.zeros(int(r.uniform(.05, .09) * SR))]
    return np.concatenate(out)


def coat(seed):
    """A palm along a coat: a great many hairs, each a tiny tick."""
    r = np.random.default_rng(seed)
    n = int(r.uniform(.22, .30) * SR)
    x = np.zeros(n)
    at = r.integers(0, n, 2600)
    x[at] = r.pareto(3, 2600) * r.choice([-1, 1], 2600)
    return low(high(x, 700), 4200, 2) * np.sin(np.pi * np.linspace(0, 1, n)) ** 1.4


def water():
    return calm(high(load(FOUND / "1444/1444.ogg", False)[int(.1 * SR):int(8.8 * SR)], 400), 1.3)


def quiet_river():
    return calm(calm(lapping(water()), 1.3), 1.3)


#: Where in `quiet_river` a small wave can be cut, and how long: of 76 tried, those that hear.swift takes for water and never for steps.
WAVES = ((32, 1.7), (24, 2.6), (9, 2.6), (25, 1.7), (27, 2.6), (20, 1.7), (31, 2.6), (18, 1.7), (2, 2.6))


def lake(seconds=83):
    """A still lake at night: long quiet, and now and then a small wave that comes up against the bank and runs back. No two come evenly,
    since anything even is heard as steps."""
    r = np.random.default_rng(7)
    x = low(quiet_river(), 2600)
    out = np.zeros((int(seconds * SR), 2))
    t, turn = 1.0, []
    while t < seconds - 6:
        turn = turn or list(r.permutation(len(WAVES)))
        start, long_ = WAVES[turn.pop()]
        n = int(long_ * SR)
        wave = x[int(start * SR):int(start * SR) + n] * (np.sin(np.pi * np.linspace(0, 1, n) ** .7) ** 2)[:, None]
        i = int(t * SR)
        out[i:i + n] += wave / np.sqrt((wave ** 2).mean()) * r.uniform(.4, 1) * r.uniform(.7, 1, 2)
        t += long_ + r.uniform(.4, 5.5)
    # Between them hardly anything.
    still = np.tile(low(x, 1200), (3, 1))[:len(out)]
    return round_again(out + .04 * still / np.sqrt((still ** 2).mean()), 3)


def flop(seed, many=650, mid=2200):
    """A fish that jumps and falls back: the water it opens, then a cloud of small bubbles. Bursts of noise were heard as shots."""
    r = np.random.default_rng(seed)
    n = int(1.5 * SR)
    out = np.zeros(n)
    for _ in range(many):
        at = min(1.2, .012 + r.exponential(.11)) if r.random() > .08 else r.uniform(.25, 1)
        hz = np.exp(r.normal(np.log(mid), .6))
        i = int(at * SR)
        t = np.arange(min(int(min(.12, 14 / hz) * SR), n - i)) / SR
        out[i:i + len(t)] += (600 / hz) ** .7 * r.uniform(.2, 1) * np.exp(-at / .35) * np.sin(2 * np.pi * hz * (t + r.uniform(0, 3) * t * t) + r.uniform(0, 6)) * np.exp(-t * hz * .30) * np.minimum(1, t * hz * 1.5)
    t = np.arange(int(.16 * SR)) / SR
    i = int(.05 * SR)
    out[i:i + len(t)] += .7 * np.abs(out).max() * np.sin(2 * np.pi * (230 * t + 900 * t * t)) * np.exp(-t / .045) * np.minimum(1, t / .008)
    return out


def dip(seed):
    """Fingers going into still water: a small push and a few bubbles."""
    r = np.random.default_rng(seed)
    n = int(.55 * SR)
    out = np.zeros(n)
    for k in range(16):
        hz = np.exp(r.normal(np.log(780), .45))
        t = np.arange(int(min(.10, 16 / hz) * SR)) / SR
        i = int(min(r.exponential(.07), .40) * SR)
        x = np.sin(2 * np.pi * hz * (t + r.uniform(1, 4) * t * t)) * np.exp(-t * hz * .38) * np.minimum(1, t * hz * 2) * (500 / hz) ** .4 * r.uniform(.3, 1)
        out[i:i + len(x)] += x[:n - i]
    e = np.arange(n) / SR
    return out + .10 * low(high(r.standard_normal(n), 500), 3000) * np.exp(-e * 16) / .5


def swell(t, *points):
    """A line through (moment, value) points."""
    return np.interp(t, [p[0] for p in points], [p[1] for p in points])


def train():
    """A steam engine and its cars, from a recording of one that went by, up to where its driver whistles. The place moves the sound itself, so its coming and
    going is taken out first: what is left is as loud at the end as at the start, and can go round."""
    x = high(found("3009", 5.6, 15.85), 45)
    n = int(1.6 * SR)
    mono = x if x.ndim == 1 else x.mean(1)
    slow = np.sqrt(np.convolve(np.pad(mono ** 2, n // 2, mode="reflect"), np.ones(n) / n, "same")[n // 2:][:len(mono)]) + 1e-4
    return round_again(x / (slow if x.ndim == 1 else slow[:, None]) * .1, 2)


def swift(seed):
    """Swifts that go by over the roofs, screaming: a thin fast trill, high, with others behind."""
    r = np.random.default_rng(seed)
    n = int(1.5 * SR)
    out = np.zeros(n)
    for k in range(3):
        long = r.uniform(.55, .95)
        m = int(long * SR)
        t = np.linspace(0, 1, m)
        hz = r.uniform(4300, 5200) * swell(t, (0, 1.06), (.3, 1.1), (1, .90)) * (1 + .055 * np.sin(2 * np.pi * r.uniform(38, 50) * t * long))
        x = np.sin(2 * np.pi * np.cumsum(hz) / SR) * (.6 + .4 * np.sin(2 * np.pi * 44 * t * long)) * np.sin(np.pi * t) ** .8
        i = int(r.uniform(0, 1.5 - long - .02) * SR)
        out[i:i + m] += x * (1, .45, .3)[k]
    return low(out, 7000, 2)


def struck(seed, tones, noise, dull, lasts):
    """Something hard is hit once. Each of `tones` is how high, how loud and how soon gone, in seconds."""
    r = np.random.default_rng(seed)
    t = np.arange(int(lasts * SR)) / SR
    x = sum(loud * np.sin(2 * np.pi * hz * r.uniform(.97, 1.03) * t + r.uniform(0, 3)) * np.exp(-t / gone) for hz, loud, gone in tones)
    return low(x + noise * r.standard_normal(len(t)) * np.exp(-t / .0025), dull, 2)


def ticking(x):
    """From one tick to a later one, over the same swing of the pendulum, so that nobody hears where it begins again."""
    n = int(.005 * SR)
    fine = np.sqrt([(x[i:i + n] ** 2).mean() for i in range(0, len(x) - n, n)])
    tops = [i for i in range(len(fine)) if fine[i] == fine[max(0, i - 60):i + 61].max() and fine[i] > .35 * fine.max()]
    first = 1
    last = first + (len(tops) - 1 - first) // 2 * 2
    print(f"  {len(tops)} ticks, {last - first} kept, {(tops[last] - tops[first]) * n / SR / (last - first):.3f} s apart")
    # Cut in the quiet just before each.
    return x[(tops[first] - 6) * n:(tops[last] - 6) * n]


def found(number, start=0.0, end=None):
    x = load(FOUND / number / f"{number}.ogg")
    return x[int(start * SR):int(end * SR) if end else None]


def slower(x, by):
    """Played slower, and so lower."""
    return np.interp(np.arange(0, len(x) - 1, 1 / by), np.arange(len(x)), x)


def eased(x, on=0.004, off=0.05):
    """A cut that starts and ends in silence."""
    a, b = int(on * SR), int(off * SR)
    x = x.copy()
    x[:a] *= np.linspace(0, 1, a)
    x[-b:] *= np.cos(np.linspace(0, np.pi / 2, b))
    return x


def steps(x, apart, long, many=8):
    """Whole steps out of a walk, heel and toe together: cut where it is quietest between one and the next. The ones kept
    are the cleanest of those most like the rest, so that no single one stands out when it comes round again. `long` is the most of one that is kept, since a person here walks
    faster than the ones who were recorded."""
    n = int(0.01 * SR)
    fine = np.sqrt([(x[i:i + n] ** 2).mean() for i in range(0, len(x) - n, n)]) + 1e-6
    k = np.hanning(int(apart / 0.01 * 0.7) | 1)
    slow = np.convolve(fine, k / k.sum(), "same")
    gap = int(apart / 0.01 * 0.6)
    tops = [i for i in range(gap, len(slow) - gap) if slow[i] == slow[i - gap:i + gap + 1].max()]
    cuts = [a + int(np.argmin(np.convolve(fine[a:b], np.ones(3) / 3, "same"))) for a, b in zip(tops, tops[1:])]
    all_ = []
    for a, b in zip(cuts, cuts[1:]):
        one, db = x[a * n:b * n], 20 * np.log10(fine[a:b])
        if not 0.5 * apart < len(one) / SR < 1.7 * apart:
            continue
        # From just before the foot comes down.
        start = max(0, int(np.argmax(db > db.max() - 24)) - 1)
        one = one[start * n:][:int(long * SR)]
        power = np.abs(np.fft.rfft(one * np.hanning(len(one)))) ** 2
        hz = np.fft.rfftfreq(len(one), 1 / SR)
        all_.append((one, db.max() - max(db[0], db[-1]), np.log((hz * power).sum() / power.sum()), db.max()))
    clean, tone, loud = (np.array([s[j] for s in all_]) for j in (1, 2, 3))
    odd = np.abs(tone - np.median(tone)) / tone.std() + np.abs(loud - np.median(loud)) / loud.std() - 0.06 * np.minimum(clean, 30)
    best = sorted(np.argsort(odd)[:many])
    print(f"  {len(all_)} steps, {len(best)} kept, {np.mean([len(all_[i][0]) for i in best]) / SR:.2f} s each, {clean[best].min():.0f} dB above their gaps at least")
    # As loud as one another, nearly: a walk is not a machine.
    return [eased(all_[i][0], off=0.4 * long) / np.sqrt(np.sort(all_[i][0] ** 2)[-int(0.05 * SR):].mean()) * 10 ** ((loud[i] - np.median(loud)) * 0.4 / 20) for i in best]


def waterfall(seconds=48, seed=140):
    """Water falling thirteen meters into a pool: a broad roar, the hiss of spray that comes in gusts, and under them
    thousands of small plunges, each a bubble that rings and rises."""
    r = np.random.default_rng(seed)
    n = int(seconds * SR)

    def slow(hz, deep):
        w = low(r.standard_normal(n), hz, 2)
        return np.clip(1 + deep * w / w.std(), 0.2, 2.5)[:, None]

    roar = low(high(r.standard_normal((n, 2)), 90), 700, 1)
    body = low(high(r.standard_normal((n, 2)), 500), 2600, 1)
    spray = low(high(r.standard_normal((n, 2)), 2400), 9000, 1)
    x = even(roar, .10) * slow(.9, .12) + even(body, .07) * slow(2.5, .16) + even(spray, .028) * slow(1.4, .30)
    drops = np.zeros((n, 2))
    for _ in range(int(seconds * 260)):
        hz, long = 380 * 2 ** r.uniform(0, 2.6), r.uniform(.012, .05)
        t = np.arange(int(long * 5 * SR)) / SR
        at = r.integers(0, n - len(t))
        ring = np.sin(2 * np.pi * hz * (t + 2.2 * t * t)) * np.exp(-t / long) * np.minimum(1, t / .0015) * r.exponential(1) * (500 / hz) ** .5
        side = r.uniform(.25, .75)
        drops[at:at + len(t)] += ring[:, None] * [side, 1 - side]
    return round_again(x + even(drops, .055), 4)


def main():
    made = Path(sys.argv[1])
    OUT.mkdir(parents=True, exist_ok=True)
    if wanted("trees") or wanted("air"):
        # The stretch of the trees with no snapping twigs. The birds of that afternoon are above the cut.
        trees = low(high(load(REC / "nature/0904.ogg")[33 * SR:141 * SR], 60), 3000, 5)
        write("trees", round_again(trees[:70 * SR], 6), .10)
        write("air", round_again(two_ears(trees, 41.3)[:66 * SR], 6), .10)
    if wanted("wheat"):
        grass = even(two_ears(high(load(REC / "nature/0908.ogg"), 90), 23.3)[:60 * SR], .1)
        hiss = high(load(made / "wheat.wav", False), 2600)
        grass += np.resize(even(hiss, .04), grass.shape)
        write("wheat", round_again(grass, 5), .10)
    if wanted("crickets"):
        write("crickets", load(made / "crickets.wav", False), .06)
    if wanted("strings"):
        write("strings", strings(), .10)
    if wanted("dusk"):
        write("dusk", strings(DUSK), .10)
    if wanted("scream"):
        write("scream", scream())
    if wanted("piano"):
        write("piano", satie(), None)
    if wanted("cafe"):
        write("cafe-music", waltz(), None)
        write("cafe-talk", talk(os.environ["LUCID_MURMUR"]), .10)
        write("cafe-water", fountain(), .09)
    if wanted("touch"):
        for i in range(2):
            write(f"dog-pant-{i}", eased(pant(31 + i)), peak=.5)
            write(f"dog-sniff-{i}", eased(sniff(41 + i)), peak=.5)
        for i in range(3):
            # One horse in three moods: the same breath, a little slower and lower each time.
            write(f"horse-{i}", eased(slower(high(found("0286"), 60), (1, 1.09, 1.18)[i])), peak=.7)
            write(f"dip-{i}", eased(dip(61 + i)), peak=.6)
        for i in range(4):
            write(f"coat-{i}", eased(coat(71 + i)), peak=.4)
    if wanted("train"):
        write("train", train(), .11)
    if wanted("whistle"):
        write("whistle-0", eased(high(found("3009", 15.92, 17.5), 600), .02, .2), peak=.6)
        write("whistle-1", eased(high(found("3009", 18.85, 20.15), 600), .02, .2), peak=.6)
    if wanted("hen"):
        # Three times she talks to herself, and once she calls out.
        for i, (a, b) in enumerate(((12.25, 13.52), (14.70, 15.52), (16.95, 18.22), (13.30, 14.68))):
            write(f"hen-{i}", eased(high(found("0975", a, b), 180), off=.12), peak=.6)
    if wanted("swift"):
        for i in range(3):
            write(f"swift-{i}", eased(swift(111 + i)), peak=.4)
    if wanted("crunch"):
        for i, (a, b) in enumerate(((4.10, 5.42), (10.00, 11.30))):
            write(f"crunch-{i}", eased(high(found("0620", a, b), 90), off=.15), peak=.6)
    if wanted("hinge"):
        for i, (a, b) in enumerate(((.10, 1.60), (1.70, 2.90))):
            write(f"hinge-{i}", eased(high(found("3205", a, b), 90), off=.15), peak=.5)
    if wanted("river"):
        # Water under a pontoon, from its first seconds only. After those it slaps the wood, and that is heard as somebody
        # walking (hear.swift says so too).
        write("river", quiet_river(), .10)
    if wanted("lake"):
        # The Rhone at night is as still as a lake here: lapping, and quiet between.
        write("lake", lake(), peak=.42)
    if wanted("flop"):
        for i in range(3):
            write(f"flop-{i}", eased(flop(171 + i), off=.2), peak=.5)
    if wanted("oar"):
        for i, start in enumerate((1.3, 5.5, 7.0)):
            write(f"oar-{i}", oar(high(water(), 500), start), peak=.5)
    if wanted("waterfall"):
        write("waterfall", waterfall(), .11)
    if wanted("lute"):
        # lute.py writes these into the folder of made sounds.
        write("lute", load(made / "lute.wav"), peak=.72)
        for i in range(6):
            write(f"lute-{i}", load(made / f"lute-{i}.wav"), peak=.8)
    if wanted("frogs"):
        write("frogs", round_again(high(found("0997", 28, 88), 250), 4), .08)
    if wanted("frog"):
        for i, (a, b) in enumerate(((.20, .92), (3.34, 4.34), (1.06, 1.72))):
            write(f"frog-{i}", eased(high(found("0997", a, b), 400), .02, .12), peak=.5)
    if wanted("snore"):
        write("snore", round_again(high(found("0170"), 45), 1.5), .10)
    if wanted("clock"):
        write("clock", eased(ticking(high(found("1567"), 60)), .003, .01), .06)
    if wanted("billiard"):
        for i in range(3):
            write(f"ball-{i}", eased(struck(121 + i, ((2750, .5, .007), (4300, .4, .005), (6900, .3, .0035), (310, .25, .012)), .5, 11000, .12), .0003), peak=.6)
            write(f"cushion-{i}", eased(struck(131 + i, ((105, 1, .035), (178, .6, .022), (420, .15, .012)), .12, 1400, .25), .001), peak=.5)
        for i in range(2):
            write(f"tap-{i}", eased(struck(141 + i, ((1840, .5, .07), (4170, .35, .05), (6630, .2, .03), (2920, .2, .05)), .15, 9000, .4), .0005), peak=.35)
    if wanted("owl"):
        for i in range(4):
            write(f"owl-{i}", load(made / f"owl-{i}.wav"))
    if wanted("purr"):
        write("purr", round_again(high(found("1010", 9, 45), 25), 4), .12)
    if wanted("bell"):
        # Struck once, for the half hour, and five times.
        for i, number in enumerate(("3446", "3445")):
            write(f"bell-{i}", eased(high(found(number), 70), 0.002, 1.5))
    if wanted("crow"):
        for i, (number, a, b) in enumerate((("3462", 0, None), ("3465", 0.05, 1.95), ("3465", 2.0, None), ("3462", 0.40, None))):
            write(f"crow-{i}", eased(high(found(number, a, b), 180), 0.004, 0.12))
    for name, number, apart, long in (("grass", "0854", 0.90, 0.62), ("path", "3216", 0.69, 0.55), ("stone", "0606", 0.50, 0.50)):
        if wanted(name):
            print(name)
            cuts = steps(high(found(number), 60), apart, long)
            top = max(np.abs(c).max() for c in cuts)
            for i, c in enumerate(cuts):
                write(f"{name}-{i}", c, peak=0.84 * np.abs(c).max() / top)


if __name__ == "__main__":
    main()
