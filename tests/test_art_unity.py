"""The art mode's code, held by what it must never do: reach off the box, keep anything, or be loaded by a
session that is not about a painting. And by what keeps the scene file and the builder in step."""

import json
import math
import re
import struct
import unittest
from pathlib import Path

APP = Path(__file__).resolve().parents[1] / "unity" / "Assets" / "Lucid"
ART = APP / "Art"
SCENES = Path(__file__).resolve().parents[1] / "art" / "scenes"

#: The same list the app's own test holds, plus opening a link or starting a program.
OUTWARD = re.compile(r"\b(UnityWebRequest|HttpClient|WebClient|TcpClient|UdpClient|WebSocket|System\.Net|Analytics|"
                     r"CloudProjectSettings|RemoteConfig|Socket|OpenURL|Process\.Start|System\.Diagnostics)\b")
#: Anything that would leave a trace of a visit: a file, a preference, a line in the session.
KEEPS = re.compile(r"\b(File\.|Directory\.|StreamWriter|FileStream|PlayerPrefs|persistentDataPath|SessionLog|"
                   r"System\.IO)\b")


def strip_comments(text: str) -> str:
    return re.sub(r"//.*", "", text)


def player_code():
    """The art code that ships in the player: everything but the editor steps."""
    return sorted(p for p in ART.rglob("*.cs") if "Editor" not in p.relative_to(ART).parts)


class Wall(unittest.TestCase):
    def test_there_is_art_code(self):
        self.assertTrue(player_code())

    def test_nothing_in_the_art_mode_reaches_outward(self):
        for path in sorted(ART.rglob("*.cs")):
            hit = OUTWARD.search(strip_comments(path.read_text(encoding="utf-8")))
            self.assertIsNone(hit, f"{path.name}: {hit and hit.group(0)}")

    def test_no_address_is_written_into_the_code(self):
        """A source's link is data a person reads on a card. Code that holds one is code that could open it."""
        for path in sorted(ART.rglob("*.cs")):
            self.assertNotRegex(path.read_text(encoding="utf-8"), r"https?:|www\.", path.name)

    def test_a_visit_leaves_no_trace(self):
        for path in player_code():
            hit = KEEPS.search(strip_comments(path.read_text(encoding="utf-8")))
            self.assertIsNone(hit, f"{path.name}: {hit and hit.group(0)}")

    def test_the_editor_steps_write_only_where_they_say(self):
        """Setup writes inside the art folder. Stills go to the folder the caller names, outside the project by default."""
        setup = (ART / "Editor" / "ArtSetup.cs").read_text(encoding="utf-8")
        self.assertEqual(set(re.findall(r'"(Assets/[^"]*)"', setup)), {"Assets/Lucid/Art/Generated/Resources/LucidArtGen", "Assets/Lucid/Art/Pictures"})
        self.assertNotRegex(setup, r"(Write|Create|Delete|Copy)\w*\([^;]*Pictures")
        stills = (ART / "Editor" / "ArtPreview.cs").read_text(encoding="utf-8")
        self.assertIn('"../../shots"', stills)
        self.assertNotRegex(stills, r'"Assets/')

    def test_the_worlds_stand_alone(self):
        """They know nothing of the gallery, so any other project can take them. Only the joined land asks for a host, by the
        small contract in `Assets/Lucid/Wonder`."""
        asmdef = json.loads((ART / "Lucid.Art.asmdef").read_text(encoding="utf-8"))
        self.assertEqual(asmdef["name"], "Lucid.Art")
        self.assertIs(asmdef["autoReferenced"], False)
        self.assertEqual(set(asmdef["references"]), {"UnityEngine.UI", "Lucid.Wonder",
                                                     "Unity.RenderPipelines.Core.Runtime", "Unity.RenderPipelines.Universal.Runtime"})
        for path in player_code():
            if path.relative_to(ART).as_posix() not in ("Land/LandWorld.cs",):
                self.assertNotRegex(strip_comments(path.read_text(encoding="utf-8")), r"Lucid\.Wonder|Rendering\.Universal", path.name)
        editor = json.loads((ART / "Editor" / "Lucid.Art.Editor.asmdef").read_text(encoding="utf-8"))
        self.assertEqual(editor["includePlatforms"], ["Editor"])
        self.assertIs(editor["autoReferenced"], False)

    def test_the_land_leaves_someone_in_a_boat_alone(self):
        """The stick rows there: it must not walk them out of the painting, and no press may put them on the wagon."""
        stage = strip_comments((ART / "Land" / "LandStage.cs").read_text(encoding="utf-8"))
        self.assertIn("bool Afloat => Shown && place.World is IArtCarries one && one.Afloat;", stage)
        world = strip_comments((ART / "Land" / "LandWorld.cs").read_text(encoding="utf-8"))
        self.assertRegex(world, r"pushed = !aboard && !Afloat && [^;]*Leaving\(")
        self.assertIn("if (!aboard && !Afloat && OnWagon(", world)


class InStep(unittest.TestCase):
    """The scene file says where things are; the builder draws them there."""

    def setUp(self):
        self.code = "\n".join(p.read_text(encoding="utf-8") for p in player_code())

    def scenes(self):
        return [json.loads((p / "scene.json").read_text(encoding="utf-8")) for p in sorted(SCENES.iterdir()) if (p / "scene.json").is_file()]

    def test_every_scene_has_a_builder_and_every_builder_a_scene(self):
        built = set(re.findall(r'const string SceneId = "([a-z0-9-]+)";', self.code))
        self.assertEqual(built, {s["id"] for s in self.scenes()})

    def test_every_length_the_builder_asks_for_is_in_the_scene_and_none_is_idle(self):
        asked = set(re.findall(r'\.Layout\("([a-z0-9_]+)"\)', self.code))
        self.assertTrue(asked)
        given = {row["key"] for s in self.scenes() for row in s["layout"]}
        self.assertEqual(asked, given)

    def test_every_thing_the_builder_places_is_a_thing_in_the_scene(self):
        placed = set(re.findall(r'\.At\("([a-z0-9-]+)"\)', self.code))
        self.assertTrue(placed)
        self.assertLessEqual(placed, {e["id"] for s in self.scenes() for e in s["elements"]})

    def test_every_material_the_builder_names_is_one_the_setup_step_writes(self):
        made = set(re.findall(r'new ArtLook \{ name = "([a-z-]+)"', self.code))
        used = set(re.findall(r'(?:Quad|Sheet|Box|Post|Bar|Ball|Opening|Window|Block|Panel)\(m?,? ?"([a-z-]+)"', self.code))
        used |= set(re.findall(r'ArtMaterials\.Get\("([a-z-]+)"\)', self.code))
        used |= set(re.findall(r'"((?:window|shutter|plaster|wood)-[a-z]+)"', self.code))
        self.assertTrue(used)
        self.assertLessEqual(used, made, sorted(used - made))


class Turned(unittest.TestCase):
    """A place may stand anywhere and face any way, so every direction it gives the shaders goes through its own root."""

    # Leonardo's places are made elsewhere, and stand where they were painted.
    HIS = {"MonaLisa.cs", "FirstLandscape.cs", "LeonardoPlace.cs"}

    def test_light_and_wind_turn_with_the_place(self):
        seen = 0
        for path in sorted(ART.glob("*.cs")):
            if path.name in self.HIS:
                continue
            text = path.read_text(encoding="utf-8")
            for name, given in re.findall(r'SetGlobalVector\("(_ArtMoonDir|_ArtWest|_ArtWind)", ([^;]+)\);', text):
                seen += 1
                self.assertTrue(given.startswith("root.TransformDirection("), f"{path.name}: {name} does not turn: {given}")
            # The sky's own shader turns the stars; turned here as well, they would go around twice.
            self.assertNotRegex(text, r"TransformDirection\(Toward\(", path.name)
        self.assertGreater(seen, 5)

    def test_every_sky_turns_with_its_place(self):
        # Leonardo's sky is made elsewhere, as his places are.
        skies = [p for p in sorted((ART / "Shaders").glob("*.shader")) if re.search(r"(Sky|Strokes)$", p.stem) and not p.stem.startswith("Leonardo")]
        self.assertGreater(len(skies), 6)
        for path in skies:
            self.assertIn("TransformObjectToWorldDir(", path.read_text(encoding="utf-8"), f"{path.name} looks the same way whichever way its place stands")


class Metas(unittest.TestCase):
    def test_every_art_file_keeps_its_meta_and_no_meta_is_left_alone(self):
        for path in [ART] + sorted(ART.rglob("*")):
            # Unity ignores a name that starts with a dot (.DS_Store, a tool's own .claude folder).
            if any(part.startswith(".") for part in path.relative_to(ART).parts):
                continue
            if path.suffix == ".meta":
                self.assertTrue(path.with_suffix("").exists(), f"a meta with no asset: {path.name}")
            else:
                self.assertTrue(path.with_name(path.name + ".meta").is_file(), f"no meta: {path.relative_to(APP)}")

    def test_no_two_art_files_share_an_id(self):
        ids = {}
        for path in sorted(APP.rglob("*.meta")):
            found = re.search(r"^guid: ([0-9a-f]{32})$", path.read_text(encoding="utf-8"), re.M)
            self.assertIsNotNone(found, path.name)
            self.assertNotIn(found.group(1), ids, f"{path.name} shares an id with {ids.get(found.group(1))}")
            ids[found.group(1)] = path.name



class Faces(unittest.TestCase):
    """The heads of Van Gogh's people: the numbers, the picture and the code that reads them say the same."""
    CODE = (ART / "ArtFaces.cs").read_text(encoding="utf-8")

    def test_the_packed_heads_are_the_ones_the_code_names(self):
        data = (ART / "Resources" / "LucidArtShapes" / "faces.bytes").read_bytes()
        heads, across, up = struct.unpack("<iii", data[:12])
        self.assertEqual(heads, int(re.search(r"\bAll = (\d+)", self.CODE).group(1)))
        self.assertEqual(len(data), 12 + heads * across * up * 3 * 2)

    def test_every_portrait_used_is_named_in_the_ledger(self):
        used = [line.split("\t")[0] for line in (SCENES.parent / "likeness" / "faces" / "list.txt").read_text(encoding="utf-8").splitlines()]
        rows = json.loads((SCENES.parent / "ledger.json").read_text(encoding="utf-8"))["rows"]
        row = next(r for r in rows if r["path"] == "Pictures/faces-van-gogh.jpg")
        self.assertEqual(len(row["sources"]), len(used))
        self.assertTrue(all(s["source_url"].startswith("https://") and s["license"] for s in row["sources"]))
        # One of them that asks for the same license makes the whole picture ask for it.
        self.assertEqual(any("SA" in s["license"] for s in row["sources"]), row["flags"]["sharealike"])


class Quiet(unittest.TestCase):
    """An even wind that never lets up is heard as a fan left running. So there is none."""
    STEADY = ("wind", "leaves", "trees", "tree", "canes", "treeWind", "air", "wheatWind")
    PLACES = ("StarrySound.cs", "CafeLife.cs", "YellowLife.cs", "NightCafeLife.cs", "RhoneLife.cs", "ScreamLife.cs", "NightRoadLife.cs", "RisingSunLife.cs", "PoetsGardenLife.cs", "OliveTreesLife.cs")

    def test_between_two_gusts_no_wind_is_left_running(self):
        for name in self.PLACES:
            lines = [line.strip() for line in (ART / name).read_text(encoding="utf-8").splitlines() if re.match(r"\s*Lean\((%s)," % "|".join(self.STEADY), line)]
            self.assertTrue(lines, name + " leans no wind at all: is this test looking for the right names?")
            for line in lines:
                self.assertIn("ArtBreeze.Calm", line, name + " keeps a steady wind")

    def test_what_is_left_of_it_is_little(self):
        calm = float(re.search(r"const float Calm = ([0-9.]+)f", (ART / "ArtBreeze.cs").read_text(encoding="utf-8")).group(1))
        self.assertLessEqual(calm, 0.15)


class Sounds(unittest.TestCase):
    """What the painted places ask to be heard is there, and nothing is packed that is never asked for."""
    CODE = "\n".join((ART / name).read_text(encoding="utf-8") for name in ("StarrySound.cs", "PaintedPlace.cs", "ScreamLife.cs", "ArlesPlace.cs", "CafeLife.cs", "YellowLife.cs", "NightCafeLife.cs", "RhoneLife.cs", "RhoneOars.cs", "RhoneBoat.cs", "NightRoadLife.cs", "RisingSunLife.cs", "RisingSunCompany.cs", "PoetsGardenLife.cs", "OliveTreesLife.cs", "FirstLandscapeLife.cs", "MonaLisaLife.cs", "MonaLisaCompany.cs", "Land/LandSound.cs"))
    FILES = {p.stem for p in (ART / "Resources" / "LucidArtSound").glob("*.ogg")}

    def test_every_sound_asked_for_is_a_file_and_every_file_is_asked_for(self):
        asked = set(re.findall(r'(?:On\(|Begin\(ctx, )"([a-z-]+)"', self.CODE))
        for name, many in re.findall(r'Clips\("([a-z]+)", (\d+)\)', self.CODE):
            asked |= {f"{name}-{i}" for i in range(int(many))}
        # What an animal answers with, one of a few: Clip((a ? "x-" : "y-") + chance.Next(n)), and each is loaded before it is needed.
        answers = set()
        for names, many in re.findall(r'Clip\((.+?) \+ chance\.Next\((\d+)\)\)', self.CODE):
            answers |= {f"{name}{i}" for name in re.findall(r'"([a-z-]+-)"', names) for i in range(int(many))}
        loaded = set(re.findall(r'"([a-z-]+-\d)"', self.CODE))
        self.assertLessEqual(answers, loaded)
        asked |= answers
        self.assertGreater(len(asked), 10)
        self.assertEqual(asked, self.FILES)

    def test_every_letter_is_read_from_a_card_and_every_card_that_has_one_finds_it(self):
        heard = set()
        for path in (ART / "Resources" / "LucidArt").glob("*.json"):
            heard |= {c["heard"] for c in json.loads(path.read_text(encoding="utf-8")).get("cards", []) if c["heard"]}
        self.assertGreater(len(heard), 3)
        self.assertEqual(heard, {f"LucidArtLetters/{p.stem}" for p in (ART / "Resources" / "LucidArtLetters").glob("*.ogg")})

    def test_every_sound_is_unpacked_in_the_background(self):
        """Unity's own settings unpack a sound in the frame it is first played, and the view stands still for it."""
        for path in sorted((ART / "Resources").rglob("*.ogg.meta")):
            with self.subTest(path=path.name):
                self.assertIn("loadInBackground: 1", path.read_text(encoding="utf-8"))

    def test_the_scream_is_at_its_height_when_the_world_is(self):
        """The land bends and the sound swells by one clock: the same length and the same height in both."""
        lasts, height = re.search(r"const float Lasts = ([\d.]+)f, Peak = ([\d.]+)f;", self.CODE).groups()
        made = re.search(r"def scream\(lasts=([\d.]+), height=([\d.]+)\)", (SCENES.parent / "sound" / "ship.py").read_text(encoding="utf-8")).groups()
        self.assertEqual((float(lasts), float(height)), tuple(map(float, made)))

    def test_what_would_hold_the_picture_still_is_done_beside_it_or_in_the_dark(self):
        """Paints and the picture on the easel come from disk on another thread before a shape asks for them, and the
        first shadow is drawn before anyone sees the sky."""
        for name in ("PaintedPlace.cs", "StarryNight.cs"):
            code = strip_comments((ART / name).read_text(encoding="utf-8"))
            rise = code[code.index("IEnumerator<string> Raise("):]
            for first, then in (("ArtMaterials.Come(", ".Raise(land)"), ("ArtShade.Meet(", 'yield return "sky"')):
                self.assertIn(first, rise, name)
                self.assertLess(rise.index(first), rise.index(then), f"{name}: {first} comes too late")
        self.assertIn("LoadAsync<Material>", (ART / "ArtMaterials.cs").read_text(encoding="utf-8"))

    def test_the_shade_waits_a_frame_after_each_part_it_asks_the_graphics_card_for(self):
        """What the card is asked for costs the loader nothing until it draws, so a named step, which may share its frame with
        the next one, would pile several parts into one long frame. Only a step without a name ends the frame."""
        for name in ("PaintedPlace.cs", "StarryNight.cs"):
            code = strip_comments((ART / name).read_text(encoding="utf-8"))
            loop = code[code.index("shade.Bake("):]
            self.assertEqual(re.search(r'yield return ("[^"]*")', loop).group(1), '""', name)

    def test_memory_is_always_swept_again_after_a_place_has_come(self):
        """Held back while a place is built, and let go when it is whole, when it is left early, and when too much piles up."""
        place = strip_comments((ART / "ArtPlace.cs").read_text(encoding="utf-8"))
        self.assertEqual(place.count("ArtReady.Hold()"), 1)
        self.assertIn("ArtReady.Free(true)", place[place.index("Wake(feet)"):][:200])
        self.assertIn("ArtReady.Free(false)", place[place.index("public void Leave()"):][:120])
        ready = strip_comments((ART / "ArtReady.cs").read_text(encoding="utf-8"))
        self.assertIn("onBeforeRender += Mind", ready)
        self.assertRegex(ready, r"> Most \|\| .*> Longest\) Free\(false\)")
        self.assertEqual(ready.count("#if !UNITY_EDITOR && UNITY_STANDALONE"), 2)

    def test_a_places_code_is_really_made_ready_beside_the_picture(self):
        """Unity's own runtime answers `PrepareMethod` without doing anything: 1,677 methods in no time at all, against 362 ms
        when each is asked for its address. That also sets each type's fixed values, away from the main thread."""
        ready = strip_comments((ART / "ArtReady.cs").read_text(encoding="utf-8"))
        self.assertIn("MethodHandle.GetFunctionPointer()", ready)
        self.assertNotIn("PrepareMethod", ready)
        fixed = re.compile(r"^\s*(?:(?:public|private|protected|internal|readonly|new)\s+)*static\s+(?!.*=>)[^(;={]*=([^;]*);", re.M)
        barred = re.compile(r"Resources\.|Shader\.Find|Random\.|Application\.|SystemInfo\.|\bTime\.|new (?:Mesh|Material|GameObject|Texture\w*|RenderTexture|ComputeBuffer|MaterialPropertyBlock)\s*\(")
        found = 0
        for file in ART.rglob("*.cs"):
            if "Editor" in file.parts:
                continue
            for value in fixed.findall(strip_comments(file.read_text(encoding="utf-8"))):
                found += 1
                self.assertNotRegex(value, barred, file.name)
        self.assertGreater(found, 60)

    def test_faces_are_read_from_disk_before_the_first_person_is_made(self):
        code = strip_comments((ART / "PaintedPlace.cs").read_text(encoding="utf-8"))
        rise = code[code.index("IEnumerator<string> Raise("):]
        self.assertLess(rise.index("foreach (var one in Fetch(behind))"), rise.index("in Live(s)"))
        self.assertIn("Fetch(bool behind) => ArtFaces.Near(behind)", (ART / "ArlesPlace.cs").read_text(encoding="utf-8"))
        near = (ART / "ArtFaces.cs").read_text(encoding="utf-8")
        near = near[near.index("IEnumerable<string> Near(bool behind)"):][:700]
        self.assertIn("if (behind) foreach (var one in ArtMaterials.Come(", near)
        self.assertIn("if (!behind", near)
        self.assertIn("LoadAsync<TextAsset>", near)
        # Leonardo's people wear other faces, so these are not read for them.
        self.assertIn("Fetch(bool behind) { yield break; }", (ART / "LeonardoPlace.cs").read_text(encoding="utf-8"))


    def test_the_first_moment_is_lived_in_parts_before_all_of_it_runs_at_once(self):
        for name in ("PaintedPlace.cs", "StarryNight.cs"):
            code = strip_comments((ART / name).read_text(encoding="utf-8"))
            rise = code[code.index("IEnumerator<string> Raise("):]
            before = rise[:rise.index("here = true;")]
            self.assertGreaterEqual(before.count('yield return "first moment"'), 4, name)
        for name in ("Yellow", "NightCafe", "Rhone", "NightRoad", "Cafe", "Scream"):
            self.assertIn("IEnumerable<System.Action> First(ArtContext none", (ART / f"{name}Life.cs").read_text(encoding="utf-8"), name)

    def test_the_lands_first_grass_is_drawn_while_the_eyes_are_closed(self):
        """The graphics card stops for a third of a second at the first grass, so one blade is drawn as the land is entered, with
        the same kinds of numbers for each point as real grass, and is gone at the next frame."""
        land = strip_comments((ART / "Land" / "LandWorld.cs").read_text(encoding="utf-8"))
        enter = land[land.index("public void Enter("):land.index("void Arrive(")]
        self.assertIn("ArtGrass.Meet(root, LandGrass.Look)", enter)
        for part in ("public void Tick(", "public void Leave("):
            self.assertIn("ArtGrass.Met(blade)", land[land.index(part):][:900], part)
        grass = strip_comments((ART / "ArtGrass.cs").read_text(encoding="utf-8"))
        kinds = lambda name: set(re.findall(r"mesh\.(SetVertices|SetNormals|SetTangents|SetColors|SetUVs\(\d)", grass[grass.index(name):][:900]))
        self.assertEqual(kinds("GameObject Meet("), kinds("static Mesh Patch("))
        self.assertEqual(len(kinds("static Mesh Patch(")), 3)

    def test_a_material_is_waited_for_only_while_frames_go_by(self):
        # Unity finishes reading it between two frames. A place that is made in one frame would wait for ever.
        found = 0
        for path in ART.rglob("*.cs"):
            code = strip_comments(path.read_text(encoding="utf-8"))
            for at in re.finditer(r"in ArtMaterials\.Come\(", code):
                found += 1
                with self.subTest(path=path.name):
                    self.assertRegex(code[max(0, at.start() - 260):at.start()], r"if \([bB]ehind\)")
        self.assertGreaterEqual(found, 4)

    def test_grass_is_drawn_with_as_few_blades_as_will_be_seen_and_never_fewer(self):
        """The Starry Night came at 20 pictures a second: the card worked on every blade of every patch, and then left most of them out.
        Now the patch with the fewest blades that has all the shader keeps is drawn. If the two disagree, blades go missing."""
        grass, shader = strip_comments((ART / "ArtGrass.cs").read_text(encoding="utf-8")), (ART / "Shaders" / "Grass.shader").read_text(encoding="utf-8")
        near, power = re.search(r"pow\(([\d.]+) / max\(far, \1\), ([\d.]+)\)\) \* _GrassTune\.w", shader).groups()
        self.assertIn(f"Mathf.Pow({near}f / Mathf.Max(off - Slack, {near}f), {power}f)) * much, tall.z) * Blades", grass)
        self.assertIn("saturate((keep - v.own.x) /", shader)
        self.assertIn("(i + 0.5f) / Blades", grass)
        cuts = [float(c) for c in re.search(r"Cuts = \{ (.*?) \}", grass).group(1).replace("f", "").split(",")]
        self.assertEqual(cuts[0], 1)
        self.assertEqual(cuts, sorted(cuts, reverse=True))
        self.assertIn("while (cut > 0 && Each(ring, cut) < seen) cut--;", grass)
        # The beginning of a patch is a patch only if its blades are laid down one kind after another, all over it.
        sow = grass[grass.index("Sown(int side"):]
        self.assertLess(sow.index("i < each"), sow.index("a < side"))
        # The patches are laid out again before anybody has gone as far as is allowed for.
        again = float(re.search(r"\(from - laidFrom\)\.sqrMagnitude < ([\d.]+)f", grass).group(1)) ** 0.5
        self.assertGreater(float(re.search(r"Slack = ([\d.]+)f", grass).group(1)), again + 0.04)

    def test_grass_at_the_edge_of_its_map_does_not_go_away_as_one_comes_near(self):
        """The last spots of the map go on to the end of the largest patch. The small patches must reach as far, or the strip
        out there shows from afar and is gone up close. This does what `Map` does, on fields that end anywhere."""
        grass = strip_comments((ART / "ArtGrass.cs").read_text(encoding="utf-8"))
        self.assertIn("int a0 = c == 0 ? 0 : Mathf.Max(0, ", grass)
        self.assertIn("a1 = c == wide - 1 ? across - 1 : Mathf.Min(across - 1, ", grass)
        self.assertIn("int b0 = r == 0 ? 0 : Mathf.Max(0, ", grass)
        self.assertIn("b1 = r == high - 1 ? up - 1 : Mathf.Min(up - 1, ", grass)
        self.assertIn("Begin(over.x + (wide - 1) * step) + large - left", grass)
        tile, large = 1.5, 4
        begin = lambda at: math.floor(at / (tile * large)) * large
        for start, many, step in ((-18, 73, 0.5), (-13.2, 41, 0.7), (0, 13, 0.5), (4.4, 9, 0.3), (-61, 122, 1.0)):
            left = begin(start)
            across = begin(start + (many - 1) * step) + large - left
            there = set()
            for c in range(many):
                x = start + c * step
                a0 = 0 if c == 0 else max(0, math.floor((x - step) / tile) - left)
                a1 = across - 1 if c == many - 1 else min(across - 1, math.floor((x + step) / tile) - left)
                there.update(range(a0, a1 + 1))
            self.assertEqual(there, set(range(across)))      # grass everywhere: every small patch of every large one
            self.assertEqual({(a + left) // large for a in there}, {begin(start + c * step) // large for c in range(many)})

    def test_the_starry_sky_is_painted_only_where_it_is_seen(self):
        sky = (ART / "Shaders" / "PaintSky.shader").read_text(encoding="utf-8")
        self.assertIn('"Queue"="AlphaTest+10"', sky)
        self.assertIn("ZTest LEqual", sky)
        self.assertIn("o.pos.z = 1e-7 * o.pos.w;", sky)

    def test_the_first_painted_face_is_drawn_behind_the_blink(self):
        """The Mona Lisa stood still for 0.29 seconds as one first turned toward the lute player, since the graphics card made the faces' program then. Now a triangle with the same kinds of numbers meets it in the dark."""
        faces, leonardo, place = (strip_comments((ART / f"{n}.cs").read_text(encoding="utf-8")) for n in ("ArtFaces", "LeonardoFaces", "PaintedPlace"))
        rise = place[place.index("IEnumerator<string> Raise("):]
        meet = rise.index("if (behind) ArtFaces.Meet(living);")
        self.assertLess(rise.index("in Live(s)"), meet)
        self.assertLess(meet, rise.index("here = true;"))
        for text in (faces, leonardo):
            put = text[text.index("GameObject Put("):]
            self.assertIn("Wears(", put[:put.index("return go;")])
        body = faces[faces.index("void Meet("):]
        body = body[:body.index("draw.SetPropertyBlock(")]
        self.assertIn("localBounds", body)
        kinds = lambda text: set(re.findall(r"\.(SetVertices|SetNormals|SetTangents|SetColors|SetUVs\(\d)", text))
        self.assertEqual(kinds(body), kinds(faces[faces.index("void Fill("):][:700]))
        # Leonardo's heads get their normals by themselves, which are the same kind.
        head = leonardo[leonardo.index("static Mesh Head("):]
        self.assertEqual(kinds(body), kinds(head) | {"SetNormals"})
        self.assertIn("mesh.normals = normals;", head)

    def test_a_painting_never_makes_its_own_speaker(self):
        # Whoever opens a painting makes the sounds.
        for path in ART.glob("*.cs"):
            with self.subTest(path=path.name):
                self.assertNotRegex(path.read_text(encoding="utf-8"), r"AddComponent<Audio(Source|Listener)>")


class RhoneBoat(unittest.TestCase):
    """The ride on the river: slow, level, and clear of the banks, of the plank and of the other boat, all the way out and home."""

    BOAT = (ART / "RhoneBoat.cs").read_text(encoding="utf-8")
    RIVER = (ART / "Rhone.cs").read_text(encoding="utf-8")
    LIFE = (ART / "RhoneLife.cs").read_text(encoding="utf-8")
    OARS = (ART / "RhoneOars.cs").read_text(encoding="utf-8")

    def place(self, name, code=None):
        return tuple(map(float, re.search(r"\b" + name + r" = new Vector2\((-?[\d.]+)f, (-?[\d.]+)f\)", code or self.BOAT).groups()))

    @classmethod
    def number(cls, name):
        return float(re.search(r"\b" + name + r" = (-?[\d.]+)f", cls.BOAT).group(1))

    @staticmethod
    def points(code, name):
        body = re.search(re.escape(name) + r"\s*=\s*\{(.*?)\};", code, re.S).group(1)
        return [(float(a), 1.6 if b == "Edge" else float(b)) for a, b in re.findall(r"W\((-?[\d.]+)f, (Edge|-?[\d.]+)f?\)", body)]

    def spots(self):
        """The hull at every tenth of a second or so to the middle and home: the course sailed as `Sail` sails it."""
        n = self.number
        drifts, docks_at, gather, turns, home_yaw, along = (n(k) for k in ("Drifts", "Docks", "Gather", "Turns", "HomeYaw", "SpotAlong"))
        mouth, past, middle = self.place("Mouth"), self.place("Past"), self.place("Middle_")
        out = self.BOAT[self.BOAT.index("void Out_()"):self.BOAT.index("bool Carries(")]
        self.assertEqual(re.findall(r"course\.Add\((\w+)\)", out), ["Past", "Middle_"])

        def onto(yaw):
            return along * math.cos(math.radians(yaw)), -along * math.sin(math.radians(yaw))

        home = (-0.75 + onto(home_yaw)[0], 21.3 + onto(home_yaw)[1])
        course, back = [mouth, past, middle], [past, mouth, home]
        spot, flow, yaw, docks, dt = home, (0.0, 0.0), home_yaw, False, 1 / 30
        for frame in range(30 * 400):
            to = (course[0][0] - spot[0], course[0][1] - spot[1])
            left = math.hypot(*to)
            turn = home_yaw if docks else math.degrees(math.atan2(to[1], -to[0])) if left > 0.2 else yaw
            askew = abs((turn - yaw + 180) % 360 - 180)
            may = docks_at * (askew < 3) if docks else drifts * (1 - 0.65 * min(max((askew - 25) / 75, 0), 1))
            stops = len(course) == 1 or course[0] == mouth and len(course) == 2
            if stops:
                may = min(may, math.sqrt(2 * gather * left))
            want = (to[0] / max(left, 1e-9) * may, to[1] / max(left, 1e-9) * may)
            if left < (0.06 if stops else 4):
                course.pop(0)
                if not course and back:
                    self.assertLess(math.dist(spot, middle), 0.1)
                    course, back = back, []
                    continue
                if not course:
                    yield spot, onto(yaw), yaw, True
                    return
                if stops:
                    docks, want = True, (0.0, 0.0)
            more = (want[0] - flow[0], want[1] - flow[1])
            share = min(1, gather * dt / max(math.hypot(*more), 1e-9))
            flow = (flow[0] + more[0] * share, flow[1] + more[1] * share)
            most = turns * dt * (1 if docks else min(1, 0.25 + math.hypot(*flow) / drifts))
            yaw += max(-most, min(most, (turn - yaw + 180) % 360 - 180))
            spot = (spot[0] + flow[0] * dt, spot[1] + flow[1] * dt)
            if frame % 6 == 0:
                yield spot, onto(yaw), yaw, False
        self.fail("she never comes home")

    def test_she_touches_nothing_on_the_way_out_and_home(self):
        shore, bank = self.points(self.RIVER, "Shoreline"), self.points(self.RIVER, "Bank")
        self.assertGreater(len(shore), 10)
        self.assertGreater(len(bank), 15)
        home = False
        rest, foot = self.place("Rest", self.OARS), self.place("Foot", self.OARS)
        for spot, on, yaw, home in self.spots():
            c, s = math.cos(math.radians(yaw)), math.sin(math.radians(yaw))
            for k in range(-7, 8):
                for side in (-1, 1):
                    u, v = k / 7 * 2.8, side * 0.875 * (1 - abs(k / 7) ** 3)
                    x, z = spot[0] - on[0] + u * c + v * s, spot[1] - on[1] - u * s + v * c
                    for (ax, az), (bx, bz) in zip(shore, shore[1:]):
                        if ax <= x <= bx:
                            self.assertGreater(z, az + (bz - az) * (x - ax) / (bx - ax) + 0.4, (spot, yaw))
                    # The quay to the left runs away from the river as it goes out.
                    for (ax, az), (bx, bz) in zip(bank[4:], bank[5:]):
                        d = (bx - ax, bz - az)
                        t = min(max(((x - ax) * d[0] + (z - az) * d[1]) / (d[0] ** 2 + d[1] ** 2), 0), 1)
                        self.assertGreater(math.hypot(x - ax - t * d[0], z - az - t * d[1]), 1.0, (spot, yaw))
                    # The rail the plank ends on stands 12 cm short of its end, and is 72 cm wide.
                    dx, dz = rest[0] - foot[0], rest[1] - foot[1]
                    ux, uz = dx / math.hypot(dx, dz), dz / math.hypot(dx, dz)
                    ahead, aside = (x - rest[0]) * ux + (z - rest[1]) * uz, abs((x - rest[0]) * uz - (z - rest[1]) * ux)
                    self.assertFalse(ahead < 0.05 and aside < 0.42, (spot, yaw, "over the plank's rail"))
                    # The other boat: 8.8 by 2.1 meters.
                    dx, dz, r = x - 3.0, z - 23.7, math.radians(-3)
                    away = math.hypot(max(abs(dx * math.cos(r) - dz * math.sin(r)) - 4.4, 0), max(abs(dx * math.sin(r) + dz * math.cos(r)) - 1.05, 0))
                    self.assertGreater(away, 0.1, (spot, yaw))
        self.assertTrue(home)

    def test_the_other_boat_and_the_post_are_where_this_test_has_them(self):
        self.assertIn("MakeBoat(1, V(3.0f, Water + 0.05f, 23.7f), -3f, 8.8f, 2.1f,", self.LIFE)
        self.assertIn("MakeBoat(0, HomePlace, HomeYaw, 5.6f, 1.75f,", self.LIFE)
        self.assertIn("HomePlace = new Vector3(-0.75f, Water + 0.04f, 21.3f)", self.BOAT)

    def test_it_is_easy_on_whoever_rides(self):
        self.assertLessEqual(max(self.number("Drifts"), self.number("Rows")), 1.4, "never faster than a walk")
        self.assertLessEqual(self.number("Gather"), 0.4)
        carries = self.BOAT[self.BOAT.index("bool Carries("):self.BOAT.index("void Steer(")]
        self.assertIn("V(here_.x + by.x, Spot.y, here_.z + by.y)", carries, "one height, whatever the boat does")
        self.assertNotRegex(carries, r"rig\.rotation|RotateAround", "nobody is turned")
        self.assertEqual(re.findall(r"ctx\.move\(.*\);", carries), ["ctx.move(back, ctx.head.eulerAngles.y);"],
                         "nobody is blinked about, but for being set back in the boat, facing as they did")
        rides = carries[carries.index("stoodAt = beside;"):]
        self.assertNotIn("ctx.move", rides, "the ride itself never blinks")

    def test_one_can_walk_aboard(self):
        """Past the couple, into the boat, and out to the middle to look around and up."""
        foot, rest = self.place("Foot", self.OARS), self.place("Rest", self.OARS)
        shore = self.points(self.RIVER, "Shoreline")
        edge = next(a[1] + (b[1] - a[1]) * (foot[0] - a[0]) / (b[0] - a[0]) for a, b in zip(shore, shore[1:]) if a[0] <= foot[0] <= b[0])
        self.assertLess(foot[1], edge + 0.1, "it begins on dry land")
        yaw, along = math.radians(self.number("HomeYaw")), self.number("SpotAlong")
        spot = (-0.75 + along * math.cos(yaw), 21.3 - along * math.sin(yaw))
        self.assertLess(math.dist(rest, spot), 1.4, "a step from its end to the boat")
        down = [(float(a), b) for a, b in re.findall(r"W\(([\d.]+)f, (RailHigh|Deck|[\d.]+)f?\)", re.search(r"Down = \{(.*?)\};", self.OARS).group(1))]
        self.assertEqual((down[0][1], down[-1][1]), ("RailHigh", "Deck"))
        self.assertGreater(math.dist(rest, spot) - down[-1][0], 0.1, "one is down on the boards before one stands at the spot")
        crosses = self.OARS[self.OARS.index("bool Crosses("):self.OARS.index("void MakePlank(")]
        self.assertNotIn("ctx.move", crosses, "nobody is blinked over it")
        self.assertIn("(ashore || OnTheWay) && !Open(here_.x, here_.z) ? 6f", crosses, "nor left in the river by a step in their own room")
        self.assertIn("Vector2.ClampMagnitude(at - W(here_.x, here_.z), 1.6f * dt)", crosses, "the app refuses a longer step")
        self.assertNotRegex(crosses, r"rig\.rotation|RotateAround", "nor turned")
        self.assertIn("|| !boatOut", self.RIVER, "with the boat gone, there is nothing past the plank's end to stand on")

    def test_out_in_the_middle_she_waits_for_as_long_as_one_likes(self):
        steer = self.BOAT[self.BOAT.index("void Steer("):self.BOAT.index("void Sail(")]
        self.assertEqual(re.findall(r"if \((.*)\) Out_\(\);", steer), ["!boatOut && idles > Waits"])
        middle = self.place("Middle_")
        self.assertLess(math.dist(middle, self.place("Open_")), 1)
        self.assertGreater(self.number("Waits"), 1 + float(re.search(r"dt / ([\d.]+)f\);", self.OARS).group(1)), "the oars are out by then")

    def test_on_the_river_one_hears_water_and_no_knocks(self):
        """The river once sounded like someone walking: wood slapped in the river's recording, and dull taps came with the oars."""
        ship = (SCENES.parent / "sound" / "ship.py").read_text(encoding="utf-8")
        self.assertIn('Begin(ctx, "lake"', self.LIFE, "still water with small waves, not a river that runs")
        self.assertIn("return calm(calm(lapping(water()), 1.3), 1.3)", ship)
        self.assertIn("(Afloat && boatOut ? 0.8f : 0.16f)", self.LIFE, "nothing of the boat is heard by someone who walks on the bank")
        self.assertIn("[int(.1 * SR):int(8.8 * SR)]", ship, "only the seconds of the recording before the wood is slapped")
        self.assertNotIn('"tap-', self.BOAT, "nothing knocks while she is out")
        row = self.OARS[self.OARS.index("void Row("):]
        self.assertIn('Clip("oar-"', row)
        for knock in ('"tap-', '"dip-', '"stone-', '"path-'):
            self.assertNotIn(knock, row, "a stroke sounds of water only")

    def test_the_blades_reach_the_water_and_clear_it(self):
        n = lambda name: float(re.search(r"\b" + name + r" = ([\d.]+)f", self.OARS).group(1))
        water = -0.04
        blade = lambda deep: n("PostHigh") - n("BladeAt") * math.sin(math.radians(deep))
        self.assertLess(blade(n("Lies_") + n("Dips")), water - 0.1)
        self.assertGreater(blade(n("Lies_") - n("Dips")), water + 0.1)
        self.assertGreater(blade(15), water + 0.1, "at rest they hang clear")

    def test_a_ride_ends_by_a_jump_and_by_nothing_smaller(self):
        self.assertIn("var jump = beside - stoodAt;", self.BOAT)
        gone = float(re.search(r"if \(Afloat && jump\.magnitude > ([\d.]+)f\)", self.BOAT).group(1))
        self.assertGreaterEqual(gone, 1.0, "a lean, or a step the app refused, is no way ashore")
        self.assertIn("class Rhone : IArtCarries", self.BOAT, "the joined land asks this before it lets the river go")

    def test_a_jump_that_lands_in_the_river_puts_one_back_in_the_boat(self):
        """A headset that finds its place anew jumps a step or two. Taken for going ashore, it left one standing in the river."""
        carries = self.BOAT[self.BOAT.index("bool Carries("):self.BOAT.index("void Steer(")]
        self.assertLess(carries.index("!Open(here_.x, here_.z)"), carries.index("Berth();"))
        self.assertIn("- HomeSpot).magnitude > 0.6f", carries, "the marker for the boat goes to where she is moored")
        back = carries[carries.index("var back ="):carries.index("Berth();")]
        self.assertNotIn("ctx.step", back, "the app refuses a step longer than a walk's, and she would lie still for good")

    def test_the_stick_never_takes_her_where_it_no_longer_works(self):
        """It once followed the edge outward a little with every frame, until she lay outside and the stick did nothing."""
        steer = self.BOAT[self.BOAT.index("void Steer("):self.BOAT.index("void Sail(")]
        within = float(re.search(r"course\.Add\(Kept\(spot \+ .*, ([\d.]+)f\)\);", steer).group(1))
        coast = max(self.number("Drifts"), self.number("Rows")) ** 2 / (2 * self.number("Gather"))
        spare = float(re.search(r"\(OpenWide \+ ([\d.]+)f\) \* \(OpenWide", self.BOAT).group(1))
        self.assertIn("var pulls = Mathf.Max(ctx.walk.y > 0.15f && !held ?", steer)
        self.assertIn("if (pulls > 0f && Rowable(spot))", steer)
        self.assertLess(coast, within + spare)
        self.assertLess(self.number("Drifts") ** 2 / (2 * self.number("Gather")), spare, "from the way out")

    def test_one_press_does_one_thing(self):
        place = (ART / "ArtPlace.cs").read_text(encoding="utf-8")
        tick = place[place.index("public void Tick("):]
        self.assertLess(tick.index("ctx.taken = ctx.select"), tick.index("world.Tick(ctx)"))
        self.assertIn("ctx.select && !ctx.taken", self.BOAT)

    def test_the_spot_in_the_scene_is_the_spot_in_the_boat(self):
        scene = json.loads((SCENES / "rhone/scene.json").read_text(encoding="utf-8"))
        at = next(v for v in scene["viewpoints"] if v["id"] == "afloat")["position"]
        yaw = math.radians(self.number("HomeYaw"))
        along = self.number("SpotAlong")
        self.assertLess(math.hypot(at[0] - (-0.75 + along * math.cos(yaw)), at[2] - (21.3 - along * math.sin(yaw))), 0.05)

    def test_the_water_and_the_boat_agree_on_the_stars(self):
        shader = (ART / "Shaders/RhoneWater.shader").read_text(encoding="utf-8")
        self.assertEqual(re.search(r"Mirrored = (\d+)", self.BOAT).group(1), re.search(r"define RHONE_STARS (\d+)", shader).group(1))
        self.assertIn('"_RhoneStar"', self.BOAT)
        self.assertIn('"_RhoneStar"', (ART / "Land/LandKept.cs").read_text(encoding="utf-8"), "the joined land hands it over with the rest")


class Animals(unittest.TestCase):
    """Seen once, and not again: a mouse that ran into the wall, a hare with button eyes and a goat with none."""

    ART = Path(__file__).resolve().parents[1] / "unity/Assets/Lucid/Art"

    def test_the_mouse_never_reaches_a_wall_with_its_nose(self):
        life, room = (self.ART / "NightCafeLife.cs").read_text(encoding="utf-8"), (self.ART / "NightCafe.cs").read_text(encoding="utf-8")
        num = r"(-?[0-9.]+)f"
        left, right, front = map(float, re.search(rf"Left = {num}, Right = {num}, Front = {num}", room).groups())
        nose = float(re.search(rf"const float Nose = {num}", life).group(1))
        head = float(re.search(rf'mouseHead = Pivot\(mouse, "Head", V\(0f, {num}, {num}\)', life).group(2))
        point = re.search(rf'Ball\(V\(0f, -0\.0016f, {num}\), V\([^)]*, {num}\), 0\.001f\)\.Skin\(m, 0\.0008f, _ => "nc-rose"\)', life)
        tip = float(point.group(1)) + float(point.group(2))
        size = float(re.search(rf"mouse\.localScale = Vector3\.one \* {num}", life).group(1))
        self.assertGreater(nose, (head + tip) * size + 0.02)
        stove = [float(v) for v in re.search(rf"StoveAt = new Vector3\({num}, 0f, {num}\)", room).groups()]
        line = re.search(r"Vector2\[\] Rounds = \{(.*?)\};", life).group(1)
        stops = [tuple(map(float, p)) for p in re.findall(rf"new Vector2\({num}, {num}\)", line)]
        self.assertGreaterEqual(len(stops), 5)

        def within(x, y):
            return min(max(x, left + nose), right - nose), min(max(y, front + nose), 6.5)

        # Its rounds walked as `Scurry` walks them: it comes to every stop, and is never nearer a wall than its nose allows.
        x, y = stops[0]
        for stop in stops[1:] + stops[:1]:
            gx, gy = within(*stop)
            for _ in range(700):
                dx, dy = gx - x, gy - y
                far = math.hypot(dx, dy)
                if far < 0.05:
                    break
                step = min(0.85 / 72, far)
                wx, wy = dx / far, dy / far
                nx, ny = x + wx * step, y + wy * step
                off = math.hypot(nx - stove[0], ny - stove[1])
                if off < 0.36:
                    nx = stove[0] + (nx - stove[0]) / off * 0.36 - wy * step
                    ny = stove[1] + (ny - stove[1]) / off * 0.36 + wx * step
                x, y = within(nx, ny)
                self.assertGreaterEqual(x - left, nose - 1e-6)
            self.assertLess(math.hypot(gx - x, gy - y), 0.05, f"it never comes to {stop}")
        self.assertIn("goal = Within(goal);", life)
        self.assertIn("next = Within(next);", life)

    def test_a_patch_is_joined_by_its_own_corners(self):
        # Joined by the number within the patch, every patch after the first was drawn on top of it: the hare had one eye.
        shell = re.search(r"void Shell\(.*?\n        \}\n", (self.ART / "ArtMesh.cs").read_text(encoding="utf-8"), re.S).group(0)
        joined = re.findall(r"Tri\(p, (.*)\);", shell)
        self.assertEqual(len(joined), 2)
        for corners in joined:
            self.assertEqual(corners.count("grid["), 3, corners)

    def test_every_eye_lies_under_lids(self):
        """The goat's, dog's, owl's and cat's eyes once stood out like buttons, with no lid to be seen."""
        import math

        art = "".join(p.read_text(encoding="utf-8") for p in sorted(self.ART.glob("*.cs")))
        opens = [tuple(map(float, m)) for m in re.findall(r"open = new Vector2\(([0-9.]+)f, ([0-9.]+)f\)", art)]
        self.assertGreaterEqual(len(opens), 7)
        for wide, high in opens:
            self.assertTrue(high <= wide <= 0.93, (wide, high))
        self.assertIn("on.open *= edge;", art)
        hide = (self.ART / "ArtHide.cs").read_text(encoding="utf-8")
        outs = [float(re.search(r"float out_ = ([0-9.]+)f\)", hide).group(1))]
        outs += [float(v) for v in re.findall(r"\.Eyes\(V\([^)]*\), V\([^)]*\), [0-9.]+f, ([0-9.]+)f\)", art)]
        self.assertGreaterEqual(len(outs), 4)
        for out in outs:
            # The lid is a tenth thicker than the ball: this much of it has to stand clear of the head beyond the opening.
            edge = math.acos(1 - out)
            self.assertLess(out, 0.45)
            self.assertGreater(1.1 * math.cos(0.93 * edge), 1 - out)

    def test_no_iris_shows_through_a_pupil(self):
        # The pupil is a shell of flat faces over the iris. A face lies lower than its corners, and one too fine is not drawn at
        # all: either way the color of the iris would come through as specks. So every pupil is rebuilt here from its own numbers.
        mesh = (self.ART / "ArtMesh.cs").read_text(encoding="utf-8")
        iris = float(re.search(r"Shell\(color, at\.center, at\.look, _ => r \* ([\d.]+)f", mesh).group(1))
        shell = re.search(r"Shell\(dark, at\.center, at\.look, _ => r \* ([\d.]+)f, _ => 0f, a => Oval\(a, pupil, on\.square\), (\d+), r < ([\d.]+)f \? (\d+) : (\d+)\)", mesh)
        self.assertIsNotNone(shell, "the pupil's shell is written another way: read its numbers anew")
        high, rings, small, few, many = float(shell[1]), int(shell[2]), float(shell[3]), int(shell[4]), int(shell[5])
        finest = math.sqrt(float(re.search(r"face\.sqrMagnitude < ([\de.-]+)f\) return", mesh).group(1)))
        light = float(re.search(r"Shell\(light, .*?_ => r \* ([\d.]+)f", mesh).group(1))
        self.assertGreater(light - 0.006, high, "the light in the eye lies under the pupil")

        def faces(pupil, square, sides, skin):
            edge = math.acos(skin)
            wide, tall = pupil[0] * edge, pupil[1] * edge
            oval = lambda a: ((abs(math.cos(a)) / wide) ** square + (abs(math.sin(a)) / tall) ** square) ** (-1 / square)

            def corner(ring, side):
                a = 2 * math.pi * (side % sides) / sides
                off = oval(a) * ring / rings
                return (high * math.cos(a) * math.sin(off), high * math.sin(a) * math.sin(off), high * math.cos(off))
            for ring in range(rings):
                for side in range(sides):
                    one, two, three, four = corner(ring, side), corner(ring + 1, side), corner(ring + 1, side + 1), corner(ring, side + 1)
                    yield one, two, three
                    if ring:
                        yield one, three, four

        eyes = 0
        for path in sorted(self.ART.glob("*.cs")):
            text = path.read_text(encoding="utf-8")
            for found in re.finditer(r"m\.Eye\(.*", text):
                call = found.group(0)
                even = re.search(r"Vector2\.one \* ([\d.]+)f", call)
                pupil = (float(even[1]),) * 2 if even else tuple(float(n) for n in re.search(r'"?, new Vector2\(([\d.]+)f, ([\d.]+)f\)', call).groups())
                square = float((re.search(r"square = ([\d.]+)f", call) or [0, 2])[1])
                # Its size stands in the call, or where the head was asked for its eyes, just before: `Eyes` makes the ball larger.
                size = re.search(r"size = ([\d.]+)f", call)
                if size:
                    size, skins = float(size[1]), (0.55,)
                else:
                    # How much of the ball stands out says how wide the eye is open. Judged at the widest there is as well.
                    asked, out = re.findall(r"\.Eyes\(V\(.*?\), V\(.*?\), ([\d.]+)f(?:, ([\d.]+)f)?\)", text[:found.start()])[-1]
                    size, skins = 1.25 * float(asked), (0.55, 1 - float(out or 0.30))
                eyes += 1
                for skin in skins:
                    for face in faces(pupil, square, few if size < small else many, skin):
                        # The lowest point of a flat face, near enough: the middles of its sides and its own.
                        for w in ((0.5, 0.5, 0), (0, 0.5, 0.5), (0.5, 0, 0.5), (1 / 3, 1 / 3, 1 / 3)):
                            low = math.sqrt(sum(sum(w[c] * face[c][k] for c in range(3)) ** 2 for k in range(3)))
                            self.assertGreater(low, iris, f"{path.name}: the iris stands through the pupil {pupil}")
                        u, v = ([face[c][k] - face[0][k] for k in range(3)] for c in (1, 2))
                        cross = (u[1] * v[2] - u[2] * v[1], u[2] * v[0] - u[0] * v[2], u[0] * v[1] - u[1] * v[0])
                        self.assertGreater(math.hypot(*cross) * size ** 2, finest, f"{path.name}: a face of the pupil {pupil} is too fine to be drawn")
        self.assertGreaterEqual(eyes, 13)

    def test_lids_lie_on_the_eye_shut_and_inside_the_head_open(self):
        """A shut lid let the pupil through, and a half shut one, squashed flat, stood out over the eye like a visor."""
        mesh = (self.ART / "ArtMesh.cs").read_text(encoding="utf-8")
        lid = mesh[mesh.index("public void Lid("):mesh.index("/// A round limb from one point")]
        over = [float(n) for n in re.search(r"at\.size \* \(upper \? ([\d.]+)f : ([\d.]+)f\)", lid).groups()]
        rim = float(re.search(r"wide = edge \+ ([\d.]+)f", lid)[1])
        lap = float(re.search(r"Seam\(edge\) \+ ([\d.]+)f, v\)", lid)[1])
        across, up = map(int, re.search(r"Grid\(lid, (\d+), (\d+),", lid).groups())
        line = float(re.search(r"Limb\(dark, .*?at\.size \* ([\d.]+)f", lid)[1])
        low = float(re.search(r"float Seam\(float edge\) => -([\d.]+)f \* edge;", mesh)[1])
        seen, broad = map(float, re.search(r"Along\(int k\) => OnEye\(at, at\.size \* ([\d.]+)f, ([\d.]+)f \* edge", lid).groups())
        lids = (self.ART / "ArtLids.cs").read_text(encoding="utf-8")
        drawn = float(re.search(r"lines\) line\.SetActive\(shut > ([\d.]+)f\)", lids)[1])
        # Turned by the rest of the way, about the line from corner to corner as this eye looks, so that right and left both close.
        self.assertIn("Quaternion.AngleAxis(open * (1f - shut) * Mathf.Rad2Deg, across)", lids)
        self.assertIn("Vector3.Cross(Vector3.up, at.look).normalized, ArtMesh.LidOpen(at, upper)", lids)
        # How high the upper lids of the three that blink are open, against the edge of the eye: the upper one hangs a little.
        hangs = float(re.search(r"Mathf\.Sin\(a\) < 0f \? ([\d.]+)f - on\.calm", mesh)[1])
        opens = []
        for name in ("OliveTreesLife", "NightRoadLife", "RisingSunCompany"):
            text = (self.ART / f"{name}.cs").read_text(encoding="utf-8")
            high, calm = re.search(r"new ArtMesh\.Lids \{ open = new Vector2\([\d.]+f, ([\d.]+)f\), square = \d+f, hair = [\d.]+f(?:, calm = ([\d.]+)f)? \}", text).groups()
            opens.append(float(high) * (hangs - float(calm or 0)))
        opened = re.search(r"upper \? -\(edge \+ ([\d.]+)f \+ ([\d.]+)f \* edge\) : edge \+ ([\d.]+)f - ([\d.]+)f \* edge \+ ([\d.]+)f;", mesh)
        a, b, c, d, e = map(float, opened.groups())
        light = max(float(n) for n in re.findall(r"Shell\((?:dark|color|light), [^\n]*?r \* (1\.0[\d]+)f", mesh))
        self.assertGreater(light, 1.03)
        for skin in (0.68, 0.70):
            edge = math.acos(skin)
            seam = -low * edge
            wide = edge + rim
            for upper in (True, False):
                r, turn = over[0 if upper else 1], (edge + a + b * edge) if upper else -(edge + c - d * edge + e)
                def at(u, v, turned=0.0):
                    x = -wide + 2 * wide * u / across
                    y = (seam + (wide - seam) * v / up) if upper else (-wide + (seam + lap + wide) * v / up)
                    return x, y, (r * math.sin(x), r * math.cos(x) * math.sin(y + turned), r * math.cos(x) * math.cos(y + turned))
                for u in range(across):
                    for v in range(up):
                        four = [at(u + i, v + j)[2] for i, j in ((0, 0), (1, 0), (0, 1), (1, 1))]
                        for one, two in ((0, 3), (1, 2)):
                            middle = [(four[one][k] + four[two][k]) / 2 for k in range(3)]
                            self.assertGreater(math.hypot(*middle), light + 0.01, f"the eye shows through a shut lid, skin {skin}, upper {upper}")
                # Open, no part of it is out of the head, the line it carries neither.
                for u in range(across + 1):
                    for v in range(up + 1):
                        self.assertLess(at(u, v, turn)[2][2] + (line if upper and v == 0 else 0), skin, f"an open lid is out of the head, upper {upper}")
            # Together they cover the whole opening, and at its corners they go in under the skin.
            self.assertGreater(lap, 0)
            # Its line is drawn only when it is out on the eye: the open lid's brim is thin, and the line would come through it.
            middle = -low * edge + (edge + a + b * edge) * (1 - drawn)
            self.assertLess(middle + line / seen, min(opens) * edge, f"the lid's line comes through the open lid, skin {skin}")
            self.assertGreater(seen + line, over[0])
            self.assertLess(broad, 1)
            self.assertLess(max(over) * math.cos(wide), skin)
        for name, lids in {"OliveTreesLife": "kidLids.Set(", "NightRoadLife": "owlLids.Follow(", "RisingSunCompany": "hareLids.Follow("}.items():
            text = (self.ART / f"{name}.cs").read_text(encoding="utf-8")
            self.assertIn("new ArtLids(", text, name)
            self.assertIn(lids, text, name)

    def test_lids_that_are_open_are_not_seen(self):
        """Squashed flat, the lids they blink with were a thin dark line over the eye, like a cross brow."""
        lids = (self.ART / "ArtLids.cs").read_text(encoding="utf-8")
        self.assertRegex(lids, r"SetActive\(shut > 0\.04f\)")
        self.assertNotIn("localScale", lids)

    def test_eyes_are_set_into_the_head_and_not_stuck_on(self):
        for name, look in {"RisingSunCompany.cs": "rs-hareeye", "OliveTreesLife.cs": "ot-goateye", "NightRoadLife.cs": "nr-owleye"}.items():
            text = (self.ART / name).read_text(encoding="utf-8")
            self.assertIn("skull.Eyes(", text, name)
            self.assertNotIn(f'm.Ball("{look}"', text, name)
            self.assertRegex(text, rf'm\.Eye\([^;]*"{look}"', name)


if __name__ == "__main__":
    unittest.main()
