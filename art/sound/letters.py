"""His letters, read aloud: records every card that has something to hear into the app.

    <a python with mlx-audio> art/sound/letters.py [scene/card ...]

What is said is in the scene's `cards.json`, in our own English made from his French. The guide, Lucid's own voice, says
when he wrote; READER is who reads his words. To change the reader, change the one word and run this
again. Every voice is a made one (Kokoro, Apache-2.0), nobody's in particular, and runs on one's own Mac. Needs ffmpeg."""
import json
import sys
from pathlib import Path

sys.dont_write_bytecode = True
HERE = Path(__file__).resolve().parent
sys.path[:0] = [str(HERE.parent), str(HERE.parents[1] / "voice")]
import artkit
import numpy as np
import record
import soundfile as sf

GUIDE = (record.VOICE, record.SPEED, record.LIFT, record.SWING, record.SMOOTH)
READERS = {"american": ("am_michael,am_fenrir", 0.80, 0.98, 1.12, 7), "british": ("bm_george,bm_fable", 0.80, 1.0, 1.12, 7), "guide": GUIDE}
READER = "american"
#: How far under the voice its room is, in dB: hers is the wide one she has everywhere, his is closer.
ROOM = {"guide": -13.4, "letter": -18.0}
AFTER = {"guide": 0.9, "letter": 1.2}


def main():
    speak, room = record.load(), record.hall()
    out = artkit.UNITY_ART / "Resources" / artkit.HEARD
    out.mkdir(parents=True, exist_ok=True)
    for scene in artkit.scene_ids():
        for card in artkit.load(scene)["cards"]["cards"]:
            if "heard" not in card or sys.argv[1:] and f"{scene}/{card['id']}" not in sys.argv[1:]:
                continue
            parts, at = [], int(0.5 * record.RATE)
            for line in card["heard"]["lines"]:
                who = line["who"]
                record.VOICE, record.SPEED, record.LIFT, record.SWING, record.SMOOTH = GUIDE if who == "guide" else READERS[READER]
                dry = record.shape(speak(line["text"]))
                n = len(dry) + len(room) - 1
                wet = np.stack([np.fft.irfft(np.fft.rfft(dry, n) * np.fft.rfft(room[:, c], n), n) for c in (0, 1)], 1)
                wet *= np.sqrt((dry ** 2).mean() * len(dry) / (wet ** 2).sum(0).mean()) * 10 ** (ROOM[who] / 20)
                wet[:len(dry)] += dry[:, None]
                parts.append((at, wet))
                at += len(dry) + int(AFTER[who] * record.RATE)
            mix = np.zeros((at + int(0.8 * record.RATE), 2))
            for start, wet in parts:
                end = min(len(mix), start + len(wet))
                mix[start:end] += wet[:end - start]
            fade = int(0.8 * record.RATE)
            mix[-fade:] *= np.linspace(1, 0, fade)[:, None]
            mix *= min(1, 0.8 / np.abs(mix).max())
            path = out / f"{scene}-{card['id']}.ogg"
            sf.write(path, mix, record.RATE, format="OGG", subtype="VORBIS")
            print(f"{path.name:36s} {len(mix) / record.RATE:5.1f} s  peak {np.abs(mix).max():.2f}  {path.stat().st_size // 1024} KB")


if __name__ == "__main__":
    main()
