# The heads of Van Gogh's people

Eleven heads, each painted by himself: the paint comes off his portraits and goes onto a head bent to the sitter's own features.
The app only reads the two files at the end, `Art/Pictures/faces-van-gogh.jpg` and `Art/Resources/LucidArtShapes/faces.bytes`.

1. `list.txt` numbers the portraits. Each is made smaller as `in/<number>.png` in the work folder (`LUCID_FACES_WORK`).
2. `marks.swift` finds eyes, nose and mouth in them; what it found is in `marks.jsonl`.
3. `python fit.py 038 073 ...` fits a head to each and lays the paint on. `WHO` says, by hand, which part of the portrait is the
   sitter's own skin. Nothing outside that outline is used, or the background ends up on a cheek. It writes `fit.png`, every head
   beside its portrait from six sides. Look at it before going on.
4. `python pack.py` writes the picture and the numbers. The order there is the order in `ArtFaces.cs`.

`LUCID_FACES_PAINTINGS` is the folder with the full-size photographs. Where each came from is in `art/ledger.json`.

What works: a sitter seen nearly from the front, in even light. `half` keeps the better-painted half and mirrors it, `lift`
brightens deep shade, `chin` runs a beard on under the jaw. A sitter who needs more than that is better left out.
