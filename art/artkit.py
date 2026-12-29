#!/usr/bin/env python3
"""The art mode's data, checked and compiled for the Unity project. Standard library only.

A scene is a folder under `scenes/`: `scene.json` (the place, the moment, where things stand), `cards.json`
(what a person can read, every claim with its source) and `ledger.json` (one row per asset: where it came
from and under which license). `check` says what is wrong; `build` writes what the player loads.

    python3 art/artkit.py check
    python3 art/artkit.py build
"""

import datetime
import hashlib
import json
import re
import sys
from pathlib import Path

ART = Path(__file__).resolve().parent
SCENES = ART / "scenes"
UNITY_ART = ART.parent / "unity" / "Assets" / "Lucid" / "Art"
COMPILED = UNITY_ART / "Resources" / "LucidArt"

SCENE_SCHEMA = "lucid.art-scene/1"
CARDS_SCHEMA = "lucid.art-cards/1"
LEDGER_SCHEMA = "lucid.art-ledger/1"
COMPILED_SCHEMA = "lucid.art-compiled/1"

#: How a thing in a scene, or a claim on a card, is known.
BASES = ("documented", "reconstructed", "invented")
#: How far a source was checked: read on the page, seen only in search results, or not checked.
CONFIDENCE = ("read", "search", "unverified")
CERTAINTY = ("exact", "about", "between")
MEASURES = ("measured", "estimated")
#: A card is read at arm's length in a headset, at a letter height of 1.5 degrees or more, so it is short.
TITLE_WORDS, BODY_WORDS, QUOTE_WORDS = 6, 60, 14
#: A letter read aloud: the guide says when he wrote it, then a voice reads his words, in our own English. Short enough
#: to stand still for.
HEARD_BY, HEARD_WORDS = ("guide", "letter"), 60
HEARD = "LucidArtLetters"
#: The house rule for copy: explore and learn about, never a promise of what it does to the reader.
OUTCOME = re.compile(r"\b(boosts?|improves?|heals?|cures?|therap(y|eutic)|guaranteed|proven to|reduces? (stress|anxiety)|"
                     r"will make you|makes you (calm|smart|happy))\b", re.I)
#: Files in the Unity art folder that are code or are written by `build`, so they are not assets with a row.
NOT_ASSETS = {".cs", ".meta", ".asmdef", ".md", ".shader", ".hlsl"}
ID = re.compile(r"^[a-z0-9]+(-[a-z0-9]+)*$")


def read(path: Path):
    return json.loads(path.read_text(encoding="utf-8"))


def scene_ids():
    return sorted(p.name for p in SCENES.iterdir() if (p / "scene.json").is_file()) if SCENES.is_dir() else []


def load(scene_id: str) -> dict:
    folder = SCENES / scene_id
    return {"scene": read(folder / "scene.json"), "cards": read(folder / "cards.json"),
            "ledger": read(folder / "ledger.json")}


def heard_path(scene_id: str, card_id: str) -> str:
    return f"Resources/{HEARD}/{scene_id}-{card_id}.ogg"


def words(text: str) -> int:
    return len(text.split())


def is_date(text) -> bool:
    try:
        datetime.date.fromisoformat(text)
        return True
    except (TypeError, ValueError):
        return False


def is_vec3(value) -> bool:
    return isinstance(value, list) and len(value) == 3 and all(isinstance(v, (int, float)) for v in value)


def scene_problems(scene_id: str, scene: dict) -> list:
    out = []
    say = lambda text: out.append(f"{scene_id}/scene.json: {text}")
    if scene.get("schema") != SCENE_SCHEMA:
        say(f"schema is not {SCENE_SCHEMA}")
    if scene.get("id") != scene_id or not ID.match(scene_id):
        say("id must match its folder, lower case with hyphens")
    for key in ("title", "artist"):
        if not scene.get(key):
            say(f"{key} is missing")
    size = scene.get("painting", {}).get("size_cm")
    if not (isinstance(size, list) and len(size) == 2 and all(isinstance(x, (int, float)) and x > 0 for x in size)):
        say("painting.size_cm is the canvas's width and height in centimeters")
    if "painting" not in [e.get("id") for e in scene.get("elements", [])]:
        say("a scene has an element called painting: the ring at its foot is the way back to the gallery")
    painted = scene.get("painted", {})
    if not is_date(painted.get("date")) or painted.get("certainty") not in CERTAINTY or not painted.get("source"):
        say("painted needs a date, a certainty and a source")
    place = scene.get("place", {})
    if not place.get("name") or not isinstance(place.get("lat"), float) or not isinstance(place.get("lon"), float) \
            or not place.get("source"):
        say("place needs a name, lat, lon and a source")
    moment = scene.get("moment", {})
    if not is_date(moment.get("date")) or not re.match(r"^\d\d:\d\d$", str(moment.get("local_time", ""))) \
            or moment.get("basis") not in BASES:
        say("moment needs a date, a local_time and a basis")
    if not scene.get("painting", {}).get("holder"):
        say("painting.holder is missing")
    keys = set()
    for row in scene.get("layout", []):
        key = row.get("key")
        if not key or key in keys or not isinstance(row.get("value"), (int, float)) or not row.get("unit"):
            say(f"layout row {key!r} needs a unique key, a number and a unit")
        keys.add(key)
        if row.get("basis") not in MEASURES:
            say(f"layout {key}: basis must be one of {MEASURES}")
        if row.get("basis") == "measured" and not row.get("source"):
            say(f"layout {key}: a measured value names its source")
    seen, starts = set(), 0
    for group in ("viewpoints", "elements"):
        rows = scene.get(group, [])
        if not rows:
            say(f"{group} is empty")
        for row in rows:
            rid = row.get("id", "")
            if not ID.match(rid) or (group, rid) in seen:
                say(f"{group} id {rid!r} must be unique, lower case with hyphens")
            seen.add((group, rid))
            if not row.get("title") or row.get("basis") not in BASES:
                say(f"{group} {rid}: needs a title and a basis from {BASES}")
            where = row.get("position" if group == "viewpoints" else "anchor")
            if not is_vec3(where):
                say(f"{group} {rid}: needs three numbers for where it is")
            if group == "viewpoints":
                starts += bool(row.get("start"))
                if not isinstance(row.get("yaw"), (int, float)):
                    say(f"viewpoints {rid}: needs a yaw")
            elif not isinstance(row.get("radius"), (int, float)) or row["radius"] <= 0:
                say(f"elements {rid}: needs a radius above zero")
    if starts != 1:
        say("exactly one viewpoint is the start")
    return out


def card_problems(scene_id: str, scene: dict, cards: dict) -> list:
    out = []
    say = lambda text: out.append(f"{scene_id}/cards.json: {text}")
    if cards.get("schema") != CARDS_SCHEMA or cards.get("scene") != scene_id:
        say(f"schema is not {CARDS_SCHEMA}, or the scene id is wrong")
    elements = {e.get("id") for e in scene.get("elements", [])}
    covered, seen = set(), set()
    for card in cards.get("cards", []):
        cid = card.get("id", "")
        if not ID.match(cid) or cid in seen:
            say(f"card id {cid!r} must be unique, lower case with hyphens")
        seen.add(cid)
        if card.get("element") not in elements:
            say(f"{cid}: its element {card.get('element')!r} is not in the scene")
        covered.add(card.get("element"))
        title, body = card.get("title", ""), card.get("body", "")
        if not title or words(title) > TITLE_WORDS:
            say(f"{cid}: the title is missing or over {TITLE_WORDS} words")
        if not body or words(body) > BODY_WORDS:
            say(f"{cid}: the body is missing or over {BODY_WORDS} words ({words(body)})")
        if OUTCOME.search(title + " " + body):
            say(f"{cid}: copy promises an outcome ({OUTCOME.search(title + ' ' + body).group(0)})")
        if card.get("kind") not in BASES:
            say(f"{cid}: kind must be one of {BASES}")
        sources = card.get("sources", [])
        if not sources:
            say(f"{cid}: a card with no source")
        for i, source in enumerate(sources):
            where = f"{cid} source {i + 1}"
            for key in ("title", "publisher", "license"):
                if not source.get(key):
                    say(f"{where}: {key} is missing")
            if not str(source.get("url", "")).startswith("https://"):
                say(f"{where}: needs an https link")
            if not is_date(source.get("retrieved")):
                say(f"{where}: needs the date it was read")
            if source.get("confidence") not in CONFIDENCE:
                say(f"{where}: confidence must be one of {CONFIDENCE}")
            quote = source.get("quote")
            if quote and (words(quote) > QUOTE_WORDS or not str(source.get("license", "")).startswith("public-domain")):
                say(f"{where}: a quotation is at most {QUOTE_WORDS} words, from a public-domain text")
        if card.get("kind") == "documented" and not any(s.get("confidence") == "read" for s in sources):
            say(f"{cid}: documented, but no source was read on the page")
        if "heard" in card:
            lines = card["heard"].get("lines", [])
            who = [line.get("who") for line in lines]
            if who[:1] != ["guide"] or "letter" not in who or not set(who) <= set(HEARD_BY):
                say(f"{cid}: what is heard starts with the guide, who says when he wrote, and then has his words")
            if not all(line.get("text") for line in lines) or sum(words(line.get("text", "")) for line in lines) > HEARD_WORDS:
                say(f"{cid}: what is heard is empty or over {HEARD_WORDS} words")
            if OUTCOME.search(" ".join(line.get("text", "") for line in lines)):
                say(f"{cid}: what is heard promises an outcome")
            if not any(s.get("url") == card["heard"].get("from") and str(s.get("license", "")).startswith("public-domain") for s in sources):
                say(f"{cid}: what is heard comes from one of the card's own sources, and that text is in the public domain")
            if not (UNITY_ART / heard_path(scene_id, cid)).is_file():
                say(f"{cid}: {heard_path(scene_id, cid)} is not there: record it with art/sound/letters.py")
        reviewed = card.get("reviewed", "absent")
        if reviewed == "absent" or (reviewed is not None and not (reviewed.get("by") and is_date(reviewed.get("on")))):
            say(f"{cid}: reviewed is null until a person has checked the card, then who and when")
    for missing in sorted(elements - covered):
        say(f"element {missing} has nothing to read")
    return out


def asset_files() -> list:
    """Every file in the Unity art folder that is neither code nor written by `build`."""
    if not UNITY_ART.is_dir():
        return []
    out = []
    for path in sorted(UNITY_ART.rglob("*")):
        if path.is_file() and path.suffix not in NOT_ASSETS and COMPILED not in path.parents \
                and path.name != ".DS_Store":
            out.append(path.relative_to(UNITY_ART).as_posix())
    return out


def ledger_rows() -> dict:
    rows = {}
    for scene_id in scene_ids():
        for row in load(scene_id)["ledger"].get("rows", []):
            rows.setdefault(row.get("path"), []).append((scene_id, row))
    shared = ART / "ledger.json"
    if shared.is_file():
        for row in read(shared).get("rows", []):
            rows.setdefault(row.get("path"), []).append(("shared", row))
    return rows


def ledger_problems() -> list:
    out = []
    rows = ledger_rows()
    for path, found in rows.items():
        for owner, row in found:
            say = lambda text: out.append(f"{owner}/ledger.json: {path}: {text}")
            for key in ("id", "path", "type", "origin", "author", "license", "retrieved"):
                if not row.get(key):
                    say(f"{key} is missing")
            if row.get("origin") not in ("generated-here", "third-party"):
                say("origin is generated-here or third-party")
            if row.get("origin") == "third-party":
                for key in ("source_url", "license_url", "attribution"):
                    if not row.get(key):
                        say(f"a third-party asset needs {key}")
                if not str(row.get("source_url", "")).startswith("https://"):
                    say("source_url needs an https link")
            if row.get("origin") == "generated-here" and not row.get("made_by"):
                say("a generated asset names the step that made it")
            if not is_date(row.get("retrieved")):
                say("retrieved needs a date")
            flags = row.get("flags", {})
            for key in ("noncommercial", "sharealike", "territorial"):
                if not isinstance(flags.get(key), bool):
                    say(f"flags.{key} is true or false")
            if flags.get("noncommercial") and row.get("replaceable") is not True:
                say("a non-commercial asset is marked replaceable")
        if len(found) > 1:
            out.append(f"ledger: {path} has more than one row")
        if path and not (UNITY_ART / path).is_file():
            out.append(f"ledger: {path} is not in the Unity art folder")
    for path in asset_files():
        if path not in rows:
            out.append(f"asset with no record: {path}")
    for scene_id in scene_ids():
        if load(scene_id)["ledger"].get("schema") != LEDGER_SCHEMA:
            out.append(f"{scene_id}/ledger.json: schema is not {LEDGER_SCHEMA}")
    return out


def problems() -> list:
    out = []
    for scene_id in scene_ids():
        data = load(scene_id)
        out += scene_problems(scene_id, data["scene"])
        out += card_problems(scene_id, data["scene"], data["cards"])
    return out + ledger_problems()


def compiled(scene_id: str) -> dict:
    """The shape the player reads: flat, so Unity's own JSON reader takes it without a library."""
    data = load(scene_id)
    scene, cards = data["scene"], data["cards"]
    return {
        "schema": COMPILED_SCHEMA,
        "id": scene["id"],
        "title": scene["title"],
        "artist": scene["artist"],
        "place": scene["place"]["name"],
        "lat": scene["place"]["lat"],
        "lon": scene["place"]["lon"],
        "painted": scene["painted"]["date"],
        "painted_certainty": scene["painted"]["certainty"],
        "moment_date": scene["moment"]["date"],
        "moment_time": scene["moment"]["local_time"],
        "moment_basis": scene["moment"]["basis"],
        "holder": scene["painting"]["holder"],
        "canvas_w": float(scene["painting"]["size_cm"][0]) / 100.0,
        "canvas_h": float(scene["painting"]["size_cm"][1]) / 100.0,
        "layout": [{"key": r["key"], "value": float(r["value"]), "basis": r["basis"]} for r in scene.get("layout", [])],
        "viewpoints": [{"id": v["id"], "title": v["title"], "basis": v["basis"], "start": bool(v.get("start")),
                        "position": [float(x) for x in v["position"]], "yaw": float(v["yaw"])}
                       for v in scene["viewpoints"]],
        "elements": [{"id": e["id"], "title": e["title"], "basis": e["basis"],
                      "anchor": [float(x) for x in e["anchor"]], "radius": float(e["radius"])}
                     for e in scene["elements"]],
        "cards": [{"id": c["id"], "element": c["element"], "title": c["title"], "body": c["body"], "kind": c["kind"],
                   "reviewed": c.get("reviewed") is not None,
                   "heard": f"{HEARD}/{scene_id}-{c['id']}" if "heard" in c else "",
                   "sources": [{"title": s["title"], "publisher": s["publisher"], "url": s["url"],
                                "license": s["license"], "retrieved": s["retrieved"], "confidence": s["confidence"],
                                "quote": s.get("quote", "")} for s in c["sources"]]}
                  for c in cards["cards"]],
    }


def outputs() -> dict:
    """Path to text, for everything `build` writes."""
    out, index = {}, []
    for scene_id in scene_ids():
        one = compiled(scene_id)
        out[COMPILED / f"{scene_id}.json"] = json.dumps(one, ensure_ascii=False, indent=1, sort_keys=True) + "\n"
        index.append({"id": one["id"], "title": one["title"], "artist": one["artist"], "place": one["place"],
                      "when": one["moment_date"], "canvas_w": one["canvas_w"], "canvas_h": one["canvas_h"]})
    out[COMPILED / "index.json"] = json.dumps({"schema": COMPILED_SCHEMA, "scenes": index}, ensure_ascii=False,
                                                indent=1, sort_keys=True) + "\n"
    return out


META = {
    "folder": "folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n",
    ".cs": "MonoImporter:\n  externalObjects: {}\n  serializedVersion: 2\n  defaultReferences: []\n  executionOrder: 0\n"
           "  icon: {instanceID: 0}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n",
    ".asmdef": "AssemblyDefinitionImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n",
    ".json": "TextScriptImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n",
    ".shader": "ShaderImporter:\n  externalObjects: {}\n  defaultTextures: []\n  nonModifiableTextures: []\n  preprocessorOverride: 0\n"
               "  userData: \n  assetBundleName: \n  assetBundleVariant: \n",
    # Held packed in memory and unpacked as it plays, so a minute of wind is not forty megabytes.
    ".ogg": "AudioImporter:\n  externalObjects: {}\n  serializedVersion: 8\n  defaultSettings:\n    serializedVersion: 2\n    loadType: 1\n"
            "    sampleRateSetting: 0\n    sampleRateOverride: 44100\n    compressionFormat: 1\n    quality: 0.75\n    conversionMode: 0\n"
            "    preloadAudioData: 1\n  platformSettingOverrides: {}\n  forceToMono: 0\n  normalize: 1\n  loadInBackground: 1\n  ambisonic: 0\n"
            "  3D: 1\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n",
    ".hlsl": "ShaderIncludeImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n",
}


def missing_metas() -> dict:
    """A `.meta` for each folder, script, assembly and compiled file that has none. Unity finds an asset by the
    id inside, so an id is made once, from the path, and never again: an existing `.meta` is left alone.
    Anything Unity must import itself (a material, a texture) gets its `.meta` from Unity."""
    out = {}
    if not UNITY_ART.is_dir():
        return out
    for path in [UNITY_ART] + sorted(UNITY_ART.rglob("*")):
        if path.suffix == ".meta" or any(x.startswith(".") for x in path.relative_to(UNITY_ART).parts):  # as Unity does
            continue
        meta = path.with_name(path.name + ".meta")
        body = META["folder"] if path.is_dir() else META.get(path.suffix)
        if body is None or meta.exists():
            continue
        rel = "Assets/Lucid/" + path.relative_to(UNITY_ART.parent).as_posix()
        guid = hashlib.md5(("lucid.art:" + rel).encode()).hexdigest()
        out[meta] = f"fileFormatVersion: 2\nguid: {guid}\n{body}"
    return out


def build() -> list:
    written = []
    for path, text in outputs().items():
        path.parent.mkdir(parents=True, exist_ok=True)
        if not path.is_file() or path.read_text(encoding="utf-8") != text:
            path.write_text(text, encoding="utf-8")
            written.append(path)
    for path, text in missing_metas().items():
        path.write_text(text, encoding="utf-8")
        written.append(path)
    return written


def stale() -> list:
    """What `build` would change, so a test can say the compiled copy is behind its source."""
    out = [p for p, text in outputs().items() if not p.is_file() or p.read_text(encoding="utf-8") != text]
    return out + list(missing_metas())


def main(argv) -> int:
    verb = argv[1] if len(argv) > 1 else "check"
    if verb == "build":
        found = problems()
        if found:
            print("\n".join(found))
            return 1
        for path in build():
            print("wrote", path.relative_to(ART.parent))
        return 0
    if verb == "check":
        found = problems() + [f"behind its source, run build: {p.relative_to(ART.parent)}" for p in stale()]
        print("\n".join(found) if found else f"{len(scene_ids())} scene(s), nothing wrong")
        return 1 if found else 0
    print(__doc__)
    return 2


if __name__ == "__main__":
    sys.exit(main(sys.argv))
