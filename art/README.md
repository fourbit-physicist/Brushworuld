# Lucid's art mode

Step inside a painting. The worlds so far: Van Gogh's *The Starry Night*, Munch's *The Scream*, Van Gogh's *Café Terrace
at Night*, his *Yellow House*, with *The Bedroom* upstairs in it, his *Night Café*, where one can play a game at the
billiard table, his *Starry Night Over the Rhône*, with the river, its bank and the walk along the quay. Leonardo's *Mona Lisa* and
his first landscape are here too. Each is the picture itself built to be walked in, not the real place it was painted from. Van Gogh's own words are paraphrased with a link, never copied from a modern translation.

- `scenes/<id>/`: `scene.json` (places, sizes, what each thing is), `cards.json` (what there is to read, every line with its
  source and how sure it is), `ledger.json` (every file the scene ships, who made it, under what license).
- `artkit.py build` writes what the app reads and gives new files their `.meta`; `artkit.py check` says what is wrong.
- `sound/`: how the sounds are made. `Render.cs` + `ArtTones.cs` make the crickets, the owl and the hiss of the wheat, `ship.py` levels and packs them with the
  recordings (wind, steps, bell, cat, crows, strings and piano, all CC0), `hear.swift` asks macOS what a file sounds like. A made sound that is not heard
  as what it is gets left out: wings were.
- `sound/murmur.py` makes the café's guests, whom `ship.py` blends until no word is left. Arles's houses are `PaintedHouses.cs`,
  shared by every world set there.
- `sound/hooves.py` cuts single hoofbeats out of a recording, for the horse on Van Gogh's land.
- Leonardo's places have no strokes and no outlines: `Sfumato.shader` stands in for the painted surface (`Soft` looks in
  `ArtMaterials.cs`), and `LeonardoPlace.cs` models heads, hands, hair and folds for all of them.
- His first landscape begins as a drawing: `LeonardoInk.hlsl` turns whatever `Sfumato`, `LeonardoSky` and
  `LeonardoWater` paint into pen strokes on paper, and `_LeoInk` says how far the color has come. Off, it costs nothing.
- The Mona Lisa's face has two expressions. `LeonardoPlace.Change` writes the way from one to the other into the mesh, `_LeoSmile`
  says how far it has gone, and looking straight at the mouth lets it fade. `sound/lute.py` makes the lute and its piece.
- `sound/letters.py` records what a card has to hear (`heard` in `cards.json`): the guide says when he wrote, then a made
  voice reads his words in our own English, from his French. `READER` is who reads.
- `letters.py`, `murmur.py` and `ship.py` need helpers and recordings that are not in this repository, so they show how a
  sound was made and do not run as they are. The finished sounds are all here.

A new painting is a `PaintedPlace`: it says what lies where and what lives there, and the rising, the waking color, the
walk, the lamps, the steps and the leaving are done for it. `The Starry Night` came first and still has its own copy of that.
Run `artkit.py build` before Unity ever sees a new sound: Unity's own import settings make the view stand still when it plays.

In Unity: `Assets/Lucid/Art`. `Assets/Gallery` is the room they hang in, `ArtLevel.Light` is the lighter level for a phone, and
`Editor/ArtPreview.cs` draws the pictures and runs the trials with no headset. A world asks the app for sound through
`ArtContext.play` and `loop`, and is whole without either. Not yet tried in a headset or on a phone.
