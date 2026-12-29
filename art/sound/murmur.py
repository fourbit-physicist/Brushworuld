"""The guests of the café, one line to a file, for ship.py to blend until no word is left.

    <a python with mlx-audio> art/sound/murmur.py <new folder>

Made voices (Kokoro, Apache-2.0), nobody's in particular. The lines are ours. Runs on one's own Mac."""
import sys
from pathlib import Path

sys.dont_write_bytecode = True
HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parents[1] / "voice"))
import record
import soundfile as sf

LINES = ("Il a fait chaud aujourd'hui, mais le vent se lève ce soir.", "Encore un verre, s'il vous plaît, et la même chose pour mon ami.",
         "Je l'ai vu hier près du fleuve, il peignait encore en plein soleil.", "Non, non, tu n'y es pas du tout, c'était l'année d'avant.",
         "Et alors, qu'est-ce qu'elle a répondu ?", "La récolte sera bonne si la pluie attend encore une semaine.",
         "Regarde, les étoiles sont toutes dehors ce soir.", "Mon frère arrive demain par le train de Marseille.")
VOICES = ("ff_siwis", "am_michael", "bm_george", "am_fenrir", "bf_emma", "bm_lewis", "am_puck", "af_bella")


def main():
    out = Path(sys.argv[1])
    out.mkdir(parents=True)
    record.load()
    from mlx_audio.tts.utils import load_model
    import mlx.core as mx
    import numpy as np
    model = load_model("mlx-community/Kokoro-82M-bf16")
    for i, voice in enumerate(VOICES):
        for k in range(4):
            text = LINES[(i * 3 + k) % len(LINES)]
            x = np.concatenate([np.array(r.audio.astype(mx.float32)).reshape(-1) for r in model.generate(text, voice=voice, speed=0.92 + 0.05 * k, lang_code="f")])
            sf.write(out / f"{i}-{k}.wav", np.interp(np.arange(0, len(x), 24000 / 44100), np.arange(len(x)), x), 44100)
        print(voice)


if __name__ == "__main__":
    main()
