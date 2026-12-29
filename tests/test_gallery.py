"""The gallery: it opens what is there, it stays offline, and it is the scene a build starts with."""
import json
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
GALLERY = ROOT / "unity" / "Assets" / "Gallery"
CODE = {p.name: re.sub(r"//.*", "", p.read_text(encoding="utf-8")) for p in GALLERY.rglob("*.cs")}


class Gallery(unittest.TestCase):
    def test_it_never_goes_online_and_keeps_nothing(self):
        for name, text in CODE.items():
            self.assertNotRegex(text, r"\b(UnityWebRequest|HttpClient|WebClient|Socket|System\.Net|OpenURL|Process\.Start|PlayerPrefs|persistentDataPath)\b", name)
        for package in json.loads((ROOT / "unity/Packages/manifest.json").read_text())["dependencies"]:
            self.assertNotIn("webrequest", package)

    def test_a_painting_held_back_is_a_painting_that_exists(self):
        held = re.search(r"Unfinished = \{([^}]*)\}", CODE["Visit.cs"]).group(1)
        scenes = {p.name for p in (ROOT / "art" / "scenes").iterdir() if (p / "scene.json").is_file()}
        self.assertLessEqual(set(re.findall(r'"([a-z-]+)"', held)), scenes)

    def test_a_build_starts_in_the_gallery(self):
        text = (ROOT / "unity/ProjectSettings/EditorBuildSettings.asset").read_text()
        self.assertIn("path: Assets/Gallery/Gallery.unity", text)
        guid = re.search(r"guid: (\w+)", (GALLERY / "Gallery.unity.meta").read_text()).group(1)
        self.assertIn("guid: " + guid, text)

    def test_every_file_has_its_meta(self):
        for p in [GALLERY, *GALLERY.rglob("*")]:
            if p.suffix != ".meta":
                self.assertTrue(p.with_name(p.name + ".meta").is_file(), p.name)

    def test_every_file_someone_else_made_is_credited(self):
        credits = (ROOT / "CREDITS.md").read_text(encoding="utf-8")
        for ledger in [ROOT / "art/ledger.json", *(ROOT / "art/scenes").glob("*/ledger.json")]:
            for row in json.loads(ledger.read_text(encoding="utf-8"))["rows"]:
                if row["origin"] == "third-party":
                    self.assertIn(f"`{Path(row['path']).name}`", credits)
                    self.assertIn(f"<{row['source_url']}>", credits)


if __name__ == "__main__":
    unittest.main()
