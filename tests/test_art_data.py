"""The art mode's promises about what a person reads, held as invariants: a fact has a source, a thing whose
shape was guessed says so, an asset has a record, and the copy in the player is the copy that was checked."""

import copy
import importlib.util
import json
import unittest
from pathlib import Path

ART = Path(__file__).resolve().parents[1] / "art"

spec = importlib.util.spec_from_file_location("lucid_artkit", ART / "artkit.py")
artkit = importlib.util.module_from_spec(spec)
spec.loader.exec_module(artkit)


class Shipped(unittest.TestCase):
    """What is in the repository now."""

    def test_there_is_a_scene_and_nothing_is_wrong_with_any(self):
        self.assertTrue(artkit.scene_ids())
        self.assertEqual(artkit.problems(), [])

    def test_the_player_reads_what_was_checked(self):
        """`build` was run after the last edit: the compiled copy in the Unity project is not behind its source."""
        self.assertEqual([p.name for p in artkit.stale()], [])

    def test_every_asset_in_the_unity_art_folder_has_a_record(self):
        rows = artkit.ledger_rows()
        for path in artkit.asset_files():
            self.assertIn(path, rows, f"asset with no record: {path}")

    def test_the_player_says_nothing_of_the_home_it_was_made_in(self):
        """A source is named as anyone could find it, not by the box or the copy it was read from here."""
        for scene_id in artkit.scene_ids():
            shown = json.dumps(artkit.compiled(scene_id), ensure_ascii=False).lower()
            for word in ("offline copy", "file://", "localhost"):
                self.assertNotIn(word, shown, scene_id)

    def test_a_card_nobody_has_checked_says_so_in_the_player(self):
        for scene_id in artkit.scene_ids():
            source = {c["id"]: c for c in artkit.load(scene_id)["cards"]["cards"]}
            for card in artkit.compiled(scene_id)["cards"]:
                self.assertIs(card["reviewed"], source[card["id"]]["reviewed"] is not None, card["id"])

    def test_every_fact_shown_keeps_its_sources_in_the_player(self):
        for scene_id in artkit.scene_ids():
            for card in artkit.compiled(scene_id)["cards"]:
                self.assertTrue(card["sources"], card["id"])
                for source in card["sources"]:
                    self.assertTrue(source["url"].startswith("https://"), card["id"])
                    self.assertTrue(source["retrieved"] and source["license"] and source["confidence"], card["id"])

    def test_the_compiled_copy_is_plain_enough_for_unitys_own_reader(self):
        """No null and no mixed list: Unity's JSON reader would drop the field without a word."""
        def walk(value, where):
            self.assertIsNotNone(value, where)
            if isinstance(value, dict):
                for key, inner in value.items():
                    walk(inner, f"{where}.{key}")
            elif isinstance(value, list):
                self.assertLessEqual(len({type(v) for v in value}), 1, where)
                for i, inner in enumerate(value):
                    walk(inner, f"{where}[{i}]")
        for path, text in artkit.outputs().items():
            walk(json.loads(text), path.name)


class Refused(unittest.TestCase):
    """The checker turns away each kind of mistake. Each case breaks one thing in a copy of the real scene."""

    def setUp(self):
        self.id = artkit.scene_ids()[0]
        data = artkit.load(self.id)
        self.scene, self.cards = copy.deepcopy(data["scene"]), copy.deepcopy(data["cards"])

    def card_problems(self):
        return artkit.card_problems(self.id, self.scene, self.cards)

    def scene_problems(self):
        return artkit.scene_problems(self.id, self.scene)

    def test_the_untouched_copy_passes(self):
        self.assertEqual(self.card_problems() + self.scene_problems(), [])

    def test_a_card_with_no_source(self):
        self.cards["cards"][0]["sources"] = []
        self.assertTrue(any("no source" in p for p in self.card_problems()))

    def test_a_source_with_no_link_date_or_license(self):
        for key, word in (("url", "https"), ("retrieved", "date"), ("license", "license")):
            with self.subTest(key=key):
                cards = copy.deepcopy(self.cards)
                del cards["cards"][0]["sources"][0][key]
                self.assertTrue(any(word in p for p in artkit.card_problems(self.id, self.scene, cards)))

    def test_documented_needs_a_source_that_was_read(self):
        card = next(c for c in self.cards["cards"] if c["kind"] == "documented")
        for source in card["sources"]:
            source["confidence"] = "search"
        self.assertTrue(any("no source was read" in p for p in self.card_problems()))

    def test_a_card_too_long_to_read_in_a_headset(self):
        self.cards["cards"][0]["body"] = "word " * (artkit.BODY_WORDS + 1)
        self.assertTrue(any("words" in p for p in self.card_problems()))

    def test_copy_that_promises_an_outcome(self):
        self.cards["cards"][0]["body"] = "Standing here reduces stress."
        self.assertTrue(any("outcome" in p for p in self.card_problems()))

    def test_a_long_quotation_or_one_from_a_text_still_in_copyright(self):
        source = self.cards["cards"][0]["sources"][0]
        source["quote"] = "three short words"
        self.assertTrue(any("quotation" in p for p in self.card_problems()), "not public domain")
        source["license"] = "public-domain"
        self.assertEqual(self.card_problems(), [])
        source["quote"] = "word " * (artkit.QUOTE_WORDS + 1)
        self.assertTrue(any("quotation" in p for p in self.card_problems()), "too long")

    def test_what_is_heard_is_his_and_says_who_speaks(self):
        self.id = "starry-night"
        data = artkit.load(self.id)
        good = next(c for c in data["cards"]["cards"] if "heard" in c)
        def broken(change):
            cards = copy.deepcopy(data["cards"])
            change(next(c for c in cards["cards"] if c["id"] == good["id"]))
            return artkit.card_problems(self.id, data["scene"], cards)
        self.assertEqual(broken(lambda c: None), [])
        def copyrighted(c):
            for source in c["sources"]:
                source["license"] = "translation in copyright"
        for name, change, word in (
                ("no guide first", lambda c: c["heard"]["lines"].pop(0), "starts with the guide"),
                ("a stranger", lambda c: c["heard"]["lines"][1].update(who="narrator"), "starts with the guide"),
                ("too long", lambda c: c["heard"]["lines"][1].update(text="word " * artkit.HEARD_WORDS), "over"),
                ("nothing said", lambda c: c["heard"]["lines"][1].update(text=""), "empty"),
                ("from nowhere", lambda c: c["heard"].update({"from": "https://example.org"}), "own sources"),
                ("from a text in copyright", copyrighted, "public domain"),
                ("never recorded", lambda c: c.update(id="no-such-card"), "letters.py")):
            with self.subTest(name=name):
                self.assertTrue(any(word in p for p in broken(change)))

    def test_a_card_marked_checked_without_who_and_when(self):
        self.cards["cards"][0]["reviewed"] = {"by": "", "on": "2026-12-24"}
        self.assertTrue(any("reviewed" in p for p in self.card_problems()))
        del self.cards["cards"][0]["reviewed"]
        self.assertTrue(any("reviewed" in p for p in self.card_problems()))

    def test_a_thing_to_point_at_with_nothing_to_read(self):
        self.scene["elements"].append({"id": "orphan", "title": "Orphan", "basis": "invented", "anchor": [0, 0, 0], "radius": 1})
        self.assertTrue(any("nothing to read" in p for p in self.card_problems()))

    def test_a_card_about_a_thing_that_is_not_there(self):
        self.cards["cards"][0]["element"] = "nowhere"
        self.assertTrue(any("not in the scene" in p for p in self.card_problems()))

    def test_a_length_that_does_not_say_how_it_is_known(self):
        del self.scene["layout"][0]["basis"]
        self.assertTrue(any("basis" in p for p in self.scene_problems()))

    def test_a_measured_length_with_no_source(self):
        self.scene["layout"][0]["basis"] = "measured"
        self.assertTrue(any("names its source" in p for p in self.scene_problems()))

    def test_a_thing_that_does_not_say_whether_it_is_documented(self):
        del self.scene["elements"][0]["basis"]
        self.assertTrue(any("basis" in p for p in self.scene_problems()))

    def test_two_places_to_start(self):
        for spot in self.scene["viewpoints"]:
            spot["start"] = True
        self.assertTrue(any("exactly one" in p for p in self.scene_problems()))


class Ledger(unittest.TestCase):
    ROW = {"id": "x", "path": "x.png", "type": "texture", "origin": "third-party", "author": "A", "license": "CC0 1.0",
           "retrieved": "2026-12-24", "source_url": "https://example.org/x", "license_url": "https://example.org/l",
           "attribution": "A", "flags": {"noncommercial": False, "sharealike": False, "territorial": False}}

    def problems_for(self, row):
        """Run the ledger check against one made-up row, with nothing else in the ledger."""
        real = artkit.ledger_rows
        artkit.ledger_rows = lambda: {row.get("path"): [("test", row)]}
        try:
            return [p for p in artkit.ledger_problems() if "x.png" in p and "is not in the Unity art folder" not in p]
        finally:
            artkit.ledger_rows = real

    def test_a_complete_row_passes(self):
        self.assertEqual(self.problems_for(dict(self.ROW)), [])

    def test_a_third_party_asset_needs_where_it_came_from_and_its_license(self):
        for key in ("source_url", "license_url", "attribution", "license", "author", "retrieved"):
            with self.subTest(key=key):
                row = dict(self.ROW)
                del row[key]
                self.assertTrue(self.problems_for(row), key)

    def test_a_non_commercial_asset_is_marked_replaceable(self):
        row = dict(self.ROW, flags={"noncommercial": True, "sharealike": False, "territorial": False})
        self.assertTrue(any("replaceable" in p for p in self.problems_for(row)))
        self.assertEqual(self.problems_for(dict(row, replaceable=True)), [])

    def test_a_generated_asset_names_what_made_it(self):
        row = {k: v for k, v in self.ROW.items() if k not in ("source_url", "license_url", "attribution")}
        row["origin"] = "generated-here"
        self.assertTrue(any("names the step" in p for p in self.problems_for(row)))
        self.assertEqual(self.problems_for(dict(row, made_by="LucidArtEditor.ArtSetup.Run")), [])


if __name__ == "__main__":
    unittest.main()
