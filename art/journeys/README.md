# One painter's world as one land

`van-gogh.json` says where each place stands on one shared land, how high the land is, where the river and the hills lie,
which roads join the places and where the carriage stops. `../land.py` turns it into heights, hours and distances:
`python3 art/land.py` writes the app's copy (`unity/Assets/Lucid/Art/Land`) and prints how far each place is from the Yellow House.
Status: a draft. The plain land (`Art/Land/PlainLand.cs`) draws in the preview; nobody has walked it, in the preview or in a headset, and no
finished place stands on it yet.

## How it works

It is one world to walk around in, with a ride of his time between the places and a map to jump by.

- **One place is live at a time**, in full detail: the one the person is in or nearest to. The Starry Night alone is
  2.6 million faces, and no place has been measured on the headset's machine yet. Every other place stands as a far form.
- **The land owns what is shared**: ground between the places, roads, river, hills, sky, and all light and air. A place
  hands its light over as data and draws only what stands inside its bounds. The live place's shadow maps are the only ones.
- **The hour belongs to the spot**: `Land.hour(x, z)` is a place's own hour inside it and a blend in between.
- **Finds** are spots from his other pictures in the country between: a drawbridge, an orchard, a harvest. They are small,
  always there and part of the land, so that no stretch of road is more than 300 m from something. A test holds that.
- **Night falls once** on the way to The Starry Night, and stays until the hill: his moonrise, his twilight and his white
  house stand along those roads, each at an hour of its own evening or night. A test holds that.
- **One sky** over all of it (`Art/Land/LandSky.cs`), in The Starry Night's brushwork: the hour sets the blues, brings the
  stars out, and says whether a sun or a moon stands there. The whirls never move, so no stroke jumps.
- **It can grow**: a new place or find is one entry and a road. Any find can become a whole place later.
- **The carriage** follows the roads at 5 m/s. It is one horse and an open blue wagon (`Art/Land/LandCarriage.cs`,
  `LandWay.cs`). The preview checks every way between stops, and that a hoof that is down does not slip. Nobody can step on yet. **The map** in the hand moves the person straight to a place.
- The Night Café is the room behind the Café's terrace door, in place of the Café's own inner room.
- Bearings are true ones for the Arles places. The Rhône is built along his view, so its root turns 240 degrees.

## The scenes asked for

Edges are open ground: a scene draws nothing beyond its bounds, and its ground meets the land's height along its outline.

| Scene | Picture (`van-gogh/`) | Hour and light | Bounds, own frame (x, z) | Roads come in at | What it must hold |
|---|---|---|---|---|---|
| `night-road` | `Vincent van Gogh - Road with Cypress and Star - c. 12-15 May 1890.jpg` | 3 AM; thin crescent high right, one great ringed star high left | -20..20, -34..62 | the south edge near x 0; the far end near (14, 62), about 3 m higher | wheat left, the double cypress in the middle, two walkers coming, a horse and carriage behind them, the inn with lit windows |
| `rising-sun` | `Van Gogh - Enclosed Wheat Field with Rising Sun (KM 106.596).jpg` | 5 AM; sun just over the hills | -50..50, -12..88, looking east | the far end, past the gate at (11.5, 46): one leaves anywhere along z 84 | his room with its window over the field, green wheat, the wall running downhill |
| `poets-garden` | `Vincent van Gogh - The Poet's Garden - 1933.433 - Art Institute of Chicago.jpg` | 6:30 PM; yellow-green sky, low sun | -34..34, -22..46 | z -22, z 46, and the east side near z 33; one leaves by either end of the path, at x 11.5 and -11.5 | the round bush, the weeping tree, deep grass with flowers |
| `olive-trees` | `Van Gogh The Olive Trees..jpg` | 9 AM; one great white cloud | -30..32, -26..44 | 4 m past the edge at z -26; one leaves between the rows on either side, at x 17 and -15 | the twisted trees, the rolling ground |

Open: his window already stands in The Starry Night's asylum, 14 m below that hill's top, so a sunrise could not be seen
from it. The field therefore has its own wing. Whether the two become one building is not settled.

## True and not true

The Rhône, the cafés, the garden and the Yellow House are Arles, 1888. The Starry Night, the field and the olives are
Saint-Rémy, 1889, 26 km away by road; here it is under 2 km. The road picture is from May 1890, painted at
Saint-Rémy; using it as the way out of Arles is ours. The two cafés were different cafés in different parts of town; one
door between them is ours. The cards have to say so. Among the finds, the siesta is after Millet and was painted at Saint-Rémy in 1890.

## Trying the land in the app

It is the ring on the gallery's floor. A squeeze of the left hand, or Q on a keyboard, takes the map out or puts it away. Point at a picture and press: on foot one is there at once, in the wagon it drives there.
Point at the wagon and press to climb on; when it stands, point at the ground beside it to get off.
`art/land_map.py` draws the map again after a place or a find has moved. `LandRehearsal` goes through all of this without a
headset and checks each step.

A finished painting stands on the land by way of `LandStage`. It is built out of sight while someone is on their way and
swapped in behind a blink, with its own light and sky; the plain land is hidden meanwhile and the wagon stays. All nine
do so. To add one, check it moved and turned first, then name it in `LandStage.Can`.
