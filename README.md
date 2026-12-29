# Brushworuld

Walk into a painting. Each one is a small world built from the picture itself, not from the real place it was painted at:
the brushstrokes are the ground, the animals answer when you touch them, and what is known about the picture can be read
where it belongs, with its sources.

On the wall: Van Gogh's *The Starry Night*, *Café Terrace at Night*, *The Yellow House* (with *The Bedroom* upstairs),
*The Night Café*, *Starry Night Over the Rhône*, *Road with Cypress and Star*, *Enclosed Wheat Field with Rising Sun*,
*The Poet's Garden* and *The Olive Trees*, Leonardo's *Mona Lisa* and his first landscape, and Munch's *The Scream*.

Two things to try first:

- **The boat on the Rhône.** Walk along the bank, past the couple, and over the plank into the boat. She rows you out to the
  middle of the river and stays there as long as you like, with the stars above you and on the water around you. Take an oar to
  row yourself, or point at the bank and click to go home.
- **The land between Van Gogh's paintings.** Click the ring on the gallery's floor. His nine places stand on one land, and
  you can walk, ride a wagon, or point at the map to go from one to the next.

## See it

Thirty seconds in each world, with sound. Click a picture to open its video.

| [![Out on the Rhône](clips/rhone-boat.jpg)](clips/rhone-boat.mp4)<br>Out on the Rhône | [![The Starry Night](clips/starry-night.jpg)](clips/starry-night.mp4)<br>The Starry Night | [![Café Terrace at Night](clips/cafe-terrace.jpg)](clips/cafe-terrace.mp4)<br>Café Terrace at Night |
| :---: | :---: | :---: |
| [![Starry Night Over the Rhône](clips/rhone.jpg)](clips/rhone.mp4)<br>Starry Night Over the Rhône | [![The Yellow House](clips/yellow-house.jpg)](clips/yellow-house.mp4)<br>The Yellow House | [![The Night Café](clips/night-cafe.jpg)](clips/night-cafe.mp4)<br>The Night Café |
| [![Road with Cypress and Star](clips/night-road.jpg)](clips/night-road.mp4)<br>Road with Cypress and Star | [![Enclosed Wheat Field with Rising Sun](clips/rising-sun.jpg)](clips/rising-sun.mp4)<br>Enclosed Wheat Field with Rising Sun | [![The Poet's Garden](clips/poets-garden.jpg)](clips/poets-garden.mp4)<br>The Poet's Garden |
| [![The Olive Trees](clips/olive-trees.jpg)](clips/olive-trees.mp4)<br>The Olive Trees | [![Mona Lisa](clips/mona-lisa.jpg)](clips/mona-lisa.mp4)<br>Mona Lisa | [![Leonardo's first landscape](clips/first-landscape.jpg)](clips/first-landscape.mp4)<br>Leonardo's first landscape |
| [![The Scream](clips/the-scream.jpg)](clips/the-scream.mp4)<br>The Scream |  |  |

## Open it

You need Unity 6000.0.85f2, a free download from Unity.

1. Open the `unity` folder as a project. The first time takes a while.
2. Open `Assets/Gallery/Gallery.unity` and press Play.
3. Click to take the mouse, walk with W A S D, aim at a painting and click.

Hold E to reach out, hold the right mouse button to take hold of something, and press Esc to go back to the room. On the land,
Q takes the map out or puts it away.

For a headset, choose **Gallery > Set up the headset** once, then **Gallery > Build for Windows**. It uses OpenXR. The left stick
walks, the right stick turns, the trigger chooses, and the upper button on the right controller goes back. A squeeze of the left
hand is the map.

A built copy takes a flag: `-painting starry-night` starts inside that painting, and `-painting van-gogh` on the land.

## What is where

- `art/`: each painting's facts, cards, sources and file credits, and the tool that checks them. Start with `art/README.md`.
- `unity/Assets/Lucid/Art/`: the worlds. They know nothing of the gallery, so another project can take the folder and
  open a world with `new ArtPlace(ArtLibrary.Scene("starry-night"))`. The land asks for a host by the small contract in
  `unity/Assets/Lucid/Wonder/`; `Gallery/Journey.cs` is one.
- `unity/Assets/Gallery/`: the room, the mouse and keyboard, and the headset.
- `clips/`: the short videos above. The project doesn't need them, so you can delete the folder.
- `tests/`: `python3 -m unittest discover -s tests` needs nothing but Python.
- `GalleryEditor.Trial.Go`, run with Unity's `-batchmode -executeMethod`, plays a whole visit by itself: it walks the room, opens
  every painting, checks each step and leaves pictures in `unity/Build/Trial`.

Nothing here goes online, and nothing about a visit is saved.

## Terms

- **Code**, which is every script, shader, test and settings file: [MIT](LICENSE). Use it for anything, and keep the notice.
- **The art and sounds made for this project**, and the words on the cards: [CC BY 4.0](LICENSE-ART.txt). Use them for
  anything, and credit "Brushworuld".
- **Paintings, photographs and recordings by other people** are not ours to license. They keep the terms of the page they
  came from. [CREDITS.md](CREDITS.md) names each one, where it came from, and which pictures show paintings in the Van
  Gogh Museum, whose own terms differ.
