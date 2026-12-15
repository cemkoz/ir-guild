#!/usr/bin/env python3
"""Validate data/game/*.json and data/history/**/*.y?ml against data/schemas/.

History files are matched to a schema by name: series/<id>.yaml -> series, and
goods|recipes|technologies|events|debates|acts(.yaml|.json) -> that schema. Exit 1 on any error.
Usage: python3 tools/validate_data.py   (requires: pip install jsonschema pyyaml)
"""
import os
import json, pathlib, sys
import jsonschema, yaml

ROOT = pathlib.Path(__file__).resolve().parent.parent
SCHEMAS = ROOT / "data" / "schemas"
errors = 0

def load_schema(kind, name):
    return json.loads((SCHEMAS / kind / f"{name}.schema.json").read_text(encoding="utf-8"))

def check(path, schema):
    global errors
    text = path.read_text(encoding="utf-8")
    doc = json.loads(text) if path.suffix == ".json" else yaml.safe_load(text)
    v = jsonschema.Draft202012Validator(schema)
    for e in sorted(v.iter_errors(doc), key=lambda e: list(e.path)):
        errors += 1
        loc = "/".join(str(p) for p in e.path) or "<root>"
        print(f"{path}: {loc}: {e.message}")

game = pathlib.Path(os.environ["IRGUILD_DATA"]) if os.environ.get("IRGUILD_DATA") else ROOT / "data" / "game"
for name in ["goods", "recipes", "cities", "links", "economy", "buildings", "scenario", "dynasty", "politics", "lenders", "technologies", "wages", "booms", "lines", "towns", "institutions", "newspapers", "headlines", "classes", "sectors"]:
    if name in ("politics", "technologies", "lines") and not (game / f"{name}.json").exists():
        continue
    check(game / f"{name}.json", load_schema("game", name))

hist = ROOT / "data" / "history"
named = {"goods", "recipes", "technologies", "events", "debates", "acts", "dynasties"}
checked = 0
for path in sorted(hist.rglob("*")):
    if path.suffix not in (".yaml", ".yml", ".json"):
        continue
    if path.parent.name == "series":
        check(path, load_schema("history", "series")); checked += 1
    elif path.stem in named:
        check(path, load_schema("history", path.stem)); checked += 1

print(f"validated game data + {checked} history file(s): {errors} error(s)")
sys.exit(1 if errors else 0)
