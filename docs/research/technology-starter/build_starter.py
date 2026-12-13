#!/usr/bin/env python3
"""Build the starter technology set in the game's proposed technologies.json shape.

Sources: data/history/technologies.yaml (Gemini T3a, audited) + era3_4_additions.json (Research,
literature recall (L) / placeholder (P), until Gemini T3b lands).
Usage: python3 docs/research/technology-starter/build_starter.py [path/to/technologies.yaml]
Writes docs/research/technology-starter/technologies.starter.json. Engine owns the final data/game shape.
"""
import json, sys, pathlib, yaml

HERE = pathlib.Path(__file__).parent
ROOT = HERE.parents[2]
src = pathlib.Path(sys.argv[1]) if len(sys.argv) > 1 else ROOT / "data/history/technologies.yaml"

# history building -> game building id (existing in data/game/buildings.json) or proposed new building
GAME_BUILDING = {
    "spinning": "spinning_mill", "weaving": "weaving_shed", "mining": "coal_pit",
}
HISTORY_OVERRIDES = {  # id -> (building, proposedBuilding)
    "hand_spinning_wheel": (None, "cottage_industry"), "spinning_jenny": (None, "cottage_industry"),
    "handloom_flying_shuttle": ("weaving_shed", None), "jacquard_loom": ("weaving_shed", None),
    "charcoal_blast_furnace": ("blast_furnace", None), "coke_blast_furnace_cold_blast": ("blast_furnace", None),
    "hot_blast_furnace": ("blast_furnace", None),
    "charcoal_finery_chafery": (None, "bar_iron_works"), "potting_and_stamping": (None, "bar_iron_works"),
    "puddling_and_rolling": (None, "bar_iron_works"), "wet_puddling_pig_boiling": (None, "bar_iron_works"),
    "crucible_cast_steel": (None, "steelworks"), "bessemer_converter": (None, "steelworks"),
    "traditional_slipware_potbank": (None, "potbank"), "wedgwood_factory_potbank": (None, "potbank"),
    "steam_jigger_jolley_potbank": (None, "potbank"),
    "manual_smithy_and_cutlery_workshop": ("hardware_workshop", None),
    "water_steam_rolling_and_slitting_mill": (None, "rolling_mill"),
    "steam_stamping_and_grinding_factory": ("hardware_workshop", None),
    "nasmyth_steam_hammer_forge": (None, "engineering_works"),
}

def year(x):
    return x.get("year") if isinstance(x, dict) else x

def main():
    hist = yaml.safe_load(open(src))
    by = {t["id"]: t for t in hist}
    out = []
    adds = json.load(open(HERE / "era3_4_additions.json"))
    add_ids = {a["id"] for a in adds}
    for t in hist:
        if t["id"] in add_ids:  # T3b records: game effects come from era3_4_additions.json
            continue
        m = t["method"]
        rep = t.get("replaces") or []
        hrs = m["labour"]["hours"]
        lo, hi = (m["labour"].get("range") or [hrs, hrs])
        opw = opw_rng = None
        if rep and rep[0] in by:
            prev = by[rep[0]]["method"]["labour"]["hours"]
            opw = round(prev / hrs, 2)
            opw_rng = [round(prev / hi, 2), round(prev / lo, 2)]
        if t["family"] == "power":
            building, proposed = None, None
        elif t["id"] in HISTORY_OVERRIDES:
            building, proposed = HISTORY_OVERRIDES[t["id"]]
        else:
            building, proposed = GAME_BUILDING.get(t["family"]), None
        cap = m.get("capital") or {}
        out.append({
            "id": t["id"], "family": t["family"], "name": t["name"], "era": t["era"],
            "building": building, "proposedBuilding": proposed, "kind": t["kind"],
            "improves": rep, "requires": t.get("requires") or [],
            "inventionYear": t.get("invention_year"),
            "historicalIntroYear": year(t.get("first_commercial_use")),
            "effects": {
                "outputPerWorker": opw, "outputPerWorkerRange": opw_rng,
                "labourHoursPerUnit": hrs, "unit": f'{m["output"]["quantity"]} {m["output"]["unit"]} {m["output"]["good"]}',
                "coalPerUnit": m["energy"].get("coal_per_unit"), "coalUnit": m["energy"].get("unit"),
                "powerSource": m["energy"].get("source"), "horsepower": m["energy"].get("horsepower"),
                "inputs": m.get("inputs") or [],
                "capitalCostFarthings": cap.get("cost_d", 0) * 4 if cap.get("cost_d") is not None else None,
                "capitalNote": cap.get("description"),
            },
            "diffusion": t.get("diffusion") or [],
            "confidence": t.get("confidence"),
            "source": f"data/history/technologies.yaml#{t['id']}",
            "calibration": f"gemini-T3a:{t['id']}",
        })
    for a in adds:
        a = dict(a)
        a.setdefault("building", None); a.setdefault("proposedBuilding", None)
        if a["id"] in by:  # sourced into the history layer (T3b)
            a["source"] = f"data/history/technologies.yaml#{a['id']}"
            a["calibration"] = f"claude-T3b:{a['id']}" + ("" if "P" not in a.get("basis", {}).values() else ":has-placeholders")
        else:
            a["calibration"] = "research-starter-" + ("L" if "P" not in a.get("basis", {}).values() else "LP")
        out.append(a)
    ids = {r["id"] for r in out}
    dangling = sorted({x for r in out for x in r["improves"] + r["requires"] if x not in ids})
    out.sort(key=lambda r: (r["family"], r["era"], r["historicalIntroYear"] or 0, r["id"]))
    doc = {"_meta": {
        "status": "STARTER. Eras I-II from audited Gemini T3a; Eras III-IV are Research literature recall (L) or placeholders (P), per record 'basis', until Gemini T3b.",
        "effects": "outputPerWorker = labour-hours ratio vs improves[0] (client computes other deltas). coalPerUnit absolute in coalUnit (null = no coal).",
        "eras": {"1": "1770-1810", "2": "1810-1850", "3": "1850-1880", "4": "1880-1914"},
        "pointersNotYetDefined": dangling,
        "count": len(out)}, "technologies": out}
    (HERE / "technologies.starter.json").write_text(json.dumps(doc, indent=1, ensure_ascii=False) + "\n")
    print(len(out), "technologies;", "pointers:", dangling)

if __name__ == "__main__":
    main()
