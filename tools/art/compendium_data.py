#!/usr/bin/env python3
"""Build the Compendium's display data (client/assets/compendium/arts.json) from the Historical Data Atlas.

Source: data/history/technologies.yaml (Gemini tech register, sourced). This file is display-only: the sim does
not read it. Re-run after the register changes:  python3 tools/art/compendium_data.py
"""
import json, pathlib, re, yaml

ROOT = pathlib.Path(__file__).resolve().parents[2]
SRC = ROOT / "data/history/technologies.yaml"
OUT = ROOT / "client/assets/compendium/arts.json"

FAMILIES = [  # id, display name, filter group, sim building types that belong to the family
    ("spinning", "Spinning", "Textiles", ["spinning_mill"]),
    ("weaving", "Weaving", "Textiles", ["weaving_shed"]),
    ("ironmaking", "Iron & steel", "Metals", ["blast_furnace"]),
    ("metal_trades", "Hardware & cutlery", "Metals", ["hardware_workshop", "cutlery_workshop"]),
    ("mining", "Coal mining", "Fuel", ["coal_pit", "iron_mine"]),
    ("power", "Motive power", "Fuel", []),
    ("pottery", "Pottery", "Other", []),
    ("chemicals", "Chemicals", "Other", []),
    ("farming", "Farming", "Other", ["farm"]),
    ("transport", "Carriage", "Transport", []),
    ("communications", "Post & wire", "Transport", []),
    ("electrical", "Electricity", "Fuel", []),
    ("motor", "Motor", "Transport", []),
]
# Building elevation (client/assets/buildings/<art>.svg) for each method; falls back to BUILDING_ART.
METHOD_ART = {
    "hand_spinning_wheel": "terraced_housing", "spinning_jenny": "terraced_housing", "water_frame": "spinning_mill",
    "spinning_mule_hand": "spinning_mill_mule", "power_assisted_mule": "spinning_mill_mule",
    "throstle_frame": "spinning_mill", "self_acting_mule": "spinning_mill_mule", "ring_spinning_frame": "spinning_mill_ring",
    "handloom_flying_shuttle": "terraced_housing", "jacquard_loom": "terraced_housing",
    "crucible_cast_steel": "foundry", "bessemer_converter": "bessemer_works",
    "water_wheel_breastshot_iron": "water_mill", "manual_smithy_and_cutlery_workshop": "cutlers_workshop",
    "water_steam_rolling_and_slitting_mill": "puddling_forge", "nasmyth_steam_hammer_forge": "foundry",
    "canal_navigation": "warehouse", "turnpike_road_wagon": "warehouse", "steam_railway": "railway_station",
    "iron_screw_steamship": "shipyard", "compound_steamship": "shipyard", "sailing_ship_pointer": "dock",
    "electric_telegraph": "telegraph_office", "telephone": "telegraph_office", "mail_coach_post_pointer": "counting_house",
    "central_power_station": "gasworks", "gas_engine": "gasworks", "electric_motor_drive": "steam_mill",
    "interchangeable_parts_machine_shop": "railway_works", "internal_combustion_engine": "railway_works",
    "pneumatic_tyre": "chemical_works", "electroplating": "cutlers_workshop", "coal_cutting_machine": "colliery",
    "siemens_martin_open_hearth": "bessemer_works", "gilchrist_thomas_basic_process": "bessemer_works",
    "stainless_steel": "foundry", "electric_arc_furnace_pointer": "foundry",
}
# Short display name and a one-line plain description (editorial, no figures: numbers come from the register).
DISPLAY = {
    "hand_spinning_wheel": ("Hand wheel", "One spinner, one spindle: the cottage wheel that every later method is measured against."),
    "spinning_jenny": ("Spinning jenny", "A hand-worked frame that turns many spindles at once; cottage work, but only soft weft yarn."),
    "water_frame": ("Water frame", "Rollers draw the cotton and a water wheel drives them: strong warp yarn, and the first true mills."),
    "spinning_mule_hand": ("Mule", "Joins the frame's rollers to the jenny's moving carriage, spinning finer and stronger yarn than either."),
    "power_assisted_mule": ("Power mule", "The mule driven by a steam engine, so mills can leave the river valleys for the towns."),
    "throstle_frame": ("Throstle", "A continuous spinning frame descended from the water frame, worked by young hands on coarser warp."),
    "self_acting_mule": ("Self-acting mule", "A mule that winds and backs off by itself; one minder tends far more spindles."),
    "ring_spinning_frame": ("Ring frame", "Fast continuous spinning that needs little skill to tend."),
    "handloom_flying_shuttle": ("Handloom", "The weaver's loom with the flying shuttle: one person throws the weft across a wide cloth."),
    "early_power_loom": ("Early power loom", "A loom driven by an engine; it breaks threads often and suits only plain coarse cloth."),
    "lancashire_power_loom": ("Lancashire loom", "An improved power loom that stops itself when the weft breaks, so one weaver tends several."),
    "jacquard_loom": ("Jacquard loom", "Punched cards choose the warp threads, so figured cloth no longer needs a draw-boy."),
    "charcoal_blast_furnace": ("Charcoal furnace", "Smelts ore with charcoal, so it sits by woods and streams and is dear in fuel."),
    "coke_blast_furnace_cold_blast": ("Coke furnace", "Smelts ore with coke made from coal, freeing ironmaking from the woods."),
    "hot_blast_furnace": ("Hot blast", "Heats the blast air before it enters the furnace, saving much fuel and allowing raw coal."),
    "charcoal_finery_chafery": ("Finery forge", "Refines pig into bar iron over charcoal hearths; slow and costly in fuel."),
    "potting_and_stamping": ("Potting & stamping", "Refines pig iron with coal by sealing it in clay pots; a stopgap before puddling."),
    "puddling_and_rolling": ("Puddling & rolling", "Stirs molten pig iron in a coal-fired furnace and rolls the bloom into bars between grooved rolls."),
    "wet_puddling_pig_boiling": ("Wet puddling", "Puddling with an iron-oxide lining that makes the charge boil, wasting far less iron."),
    "crucible_cast_steel": ("Crucible steel", "Melts blister steel in clay crucibles for pure cast steel: fine, but dear and in small lots."),
    "bessemer_converter": ("Bessemer converter", "Blows air through molten pig iron to make steel in minutes, cheaply and in bulk."),
    "water_wheel_breastshot_iron": ("Iron water wheel", "A larger, iron-built wheel: power with no fuel bill, wherever a river falls."),
    "newcomen_atmospheric_engine": ("Newcomen engine", "An atmospheric engine that pumps water from mines; it burns coal ravenously."),
    "watt_separate_condenser_pumping": ("Watt pumping engine", "Watt's separate condenser keeps the cylinder hot and cuts the coal burnt."),
    "watt_rotative_steam_engine": ("Rotative engine", "Watt's engine made to turn a shaft, so it can drive mills and works anywhere."),
    "high_pressure_cornish_and_compound_engine": ("High-pressure engine", "Higher steam pressure used expansively; far less coal per horsepower, and small enough to move."),
    "shallow_shaft_horse_gin": ("Horse-gin pit", "A shallow pit wound by a horse and drained by a sough; flooding limits its depth."),
    "steam_pumped_and_wound_colliery": ("Steam colliery", "Engines pump and wind the pit, so shafts go deeper and output rises."),
    "deep_shaft_cage_and_safety_lamp_colliery": ("Deep colliery", "Safety lamps, iron cages and wire rope open the deep, gassy seams."),
    "traditional_slipware_potbank": ("Slipware potbank", "A small workshop throwing local clay on a kick wheel; many pots are lost in the kiln."),
    "wedgwood_factory_potbank": ("Factory potbank", "Fine white ware made by divided labour, with canal-borne clay and flint and engine-turned shapes."),
    "steam_jigger_jolley_potbank": ("Steam potbank", "Steam-driven moulding machines shape standard wares with much less labour."),
    "manual_smithy_and_cutlery_workshop": ("Smithy & workshop", "Hand forging, fly-presses and water-driven grinding: the small masters of Birmingham and Sheffield."),
    "water_steam_rolling_and_slitting_mill": ("Slitting mill", "Rolls iron into sheet and slits it into rods for the nailers and small-ware makers."),
    "steam_stamping_and_grinding_factory": ("Stamping works", "Steam presses blank, stamp and pierce; steam grinding frees cutlers from the river."),
    "nasmyth_steam_hammer_forge": ("Steam hammer", "A steam-driven hammer that forges the heaviest shafts and axles in one piece."),
    "northrop_automatic_loom": ("Automatic loom", "Refills its own shuttle, so one weaver can mind a whole row of looms."),
    "cleveland_furnace_cowper_stoves": ("Cowper-stove furnace", "Tall furnaces whose firebrick stoves recycle waste gas to heat the blast far hotter."),
    "siemens_martin_open_hearth": ("Open hearth", "A regenerative gas-fired hearth that makes steel slowly but to a close specification."),
    "gilchrist_thomas_basic_process": ("Basic process", "A limestone lining that draws phosphorus out, so common phosphoric ores make good steel."),
    "triple_expansion_engine": ("Triple expansion", "Steam used three times over in successive cylinders: much less coal per horsepower."),
    "gas_engine": ("Gas engine", "An engine fired by town gas: no boiler, and economical for small works."),
    "steam_turbine": ("Steam turbine", "Steam spins a bladed rotor directly: smooth, fast power for dynamos and ships."),
    "electric_motor_drive": ("Electric drive", "Machines driven by their own motors on bought current, not by shafts from one engine."),
    "guibal_fan_ventilation": ("Fan ventilation", "A great engine-driven fan draws air through the workings in place of a furnace."),
    "coal_cutting_machine": ("Coal cutter", "Machines undercut the seam and carry coal away, saving the hewer's labour."),
    "screw_making_machinery": ("Screw machinery", "Automatic lathes turn and thread screws by the gross without a skilled hand."),
    "electroplating": ("Electroplating", "Deposits silver on base metal by electric current: cheap plate for the many."),
    "interchangeable_parts_machine_shop": ("Machine shop", "Jigs, gauges and machine tools make identical parts that fit without filing."),
    "stainless_steel": ("Stainless steel", "Chromium steel that does not rust; new at the very end of the period."),
    "canal_navigation": ("Canal", "Still-water navigation: a horse draws many tons, and bulk carriage costs fall steeply."),
    "turnpike_road_wagon": ("Turnpike & wagon", "Trust-kept toll roads carrying broad-wheeled wagons and packhorses."),
    "steam_railway": ("Railway", "Locomotives on iron rails: fast, all-weather carriage for goods and people."),
    "iron_screw_steamship": ("Screw steamer", "An iron hull driven by a screw: larger, steadier ships on regular sailings."),
    "compound_steamship": ("Compound steamer", "Compound engines burn so little coal that steam beats sail on the long ocean routes."),
    "electric_telegraph": ("Telegraph", "News and prices along the wire in minutes rather than days."),
    "telephone": ("Telephone", "Speech over the wire, through exchanges in the great towns."),
    "central_power_station": ("Power station", "One central station sells electricity to many users along its mains."),
    "leblanc_soda": ("Leblanc soda", "Makes soda from salt, sulphuric acid and coal for soap, glass and textiles; foul by-products."),
    "bleaching_powder": ("Bleaching powder", "Chlorine bound in lime bleaches cloth in days instead of months on the grass."),
    "solvay_ammonia_soda": ("Solvay soda", "Makes soda with ammonia, more cheaply and cleanly than the Leblanc works."),
    "synthetic_dyes": ("Coal-tar dyes", "Bright dyes made from coal tar instead of plants and insects."),
    "superphosphate_fertiliser": ("Superphosphate", "Bones or rock treated with acid: a manufactured fertiliser that lifts yields."),
    "norfolk_four_course": ("Four-course rotation", "Turnips and clover in rotation with grain, feeding stock and the soil."),
    "threshing_machine": ("Threshing machine", "Beats grain from the straw by horse or steam power instead of the flail."),
    "tile_drainage": ("Tile drainage", "Clay pipes laid under heavy land carry off water and open it to better crops."),
    "mechanical_reaper": ("Reaper", "A horse-drawn machine cuts the harvest that gangs once cut by hand."),
    "internal_combustion_engine": ("Petrol engine", "A light, fast engine burning petrol: the motor car and the motor lorry."),
    "pneumatic_tyre": ("Pneumatic tyre", "An air-filled rubber tyre: a smoother ride for bicycles, then motor cars."),
    "sailing_ship_pointer": ("Sailing ship", "Wooden, later iron, ocean sailing ships on the long trades."),
    "mail_coach_post_pointer": ("Mail coach", "Fast scheduled coaches carry the post, and with it prices and news."),
    "oil_refining_pointer": ("Oil refining", "Distils imported crude into lamp oil, lubricants and later motor spirit."),
    "electric_arc_furnace_pointer": ("Electric furnace", "Melts steel by electric arc for the finest alloy grades."),
}
BUILDING_ART = {
    "cottage_spinning_workshop": "terraced_housing", "spinning_mill": "spinning_mill", "weaving_shed": "weaving_shed",
    "blast_furnace": "blast_furnace", "iron_forge": "puddling_forge", "steelworks": "bessemer_works",
    "mill_powerhouse": "water_mill", "engine_house": "steam_mill", "coal_pit": "colliery", "potbank": "pottery_kiln",
    "hardware_workshop": "hardware_workshop", "cutlery_workshop": "cutlers_workshop", "engineering_works": "railway_works",
    "alkali_works": "chemical_works", "dye_works": "chemical_works", "oil_refinery": "chemical_works", "farm": "farm",
    "power_station": "gasworks", "rubber_works": "chemical_works", "network_transport": "warehouse",
    "network_communications": "telegraph_office",
}


def short_source(s):
    s = str(s)
    return s if len(s) <= 140 else s[:137] + "…"


def clean_notes(text):
    """The register's notes, minus its internal cross-references to task ids (T2, T3a, pointers)."""
    text = re.sub(r"\s+", " ", str(text or "")).strip()
    keep = [x for x in re.split(r"(?<=\.) ", text) if not re.search(r"\bT\d|pointer|tasks\.md|Aligns", x)]
    return " ".join(keep)


def num(v):
    try:
        return float(v)
    except (TypeError, ValueError):
        return None


def main():
    techs = yaml.safe_load(SRC.read_text())
    out = []
    for t in techs:
        m = t.get("method") or {}
        lab = m.get("labour") or {}
        cap = m.get("capital") or {}
        en = m.get("energy") or {}
        outp = m.get("output") or {}
        fcu = t.get("first_commercial_use") or {}
        rng = lab.get("range")
        out.append({
            "id": t["id"], "name": DISPLAY.get(t["id"], (t["name"], ""))[0], "fullName": t["name"],
            "does": DISPLAY.get(t["id"], ("", ""))[1], "family": t["family"], "era": t.get("era") or 1,
            "kind": t.get("kind", "new_building"), "building": t.get("building", ""),
            "art": METHOD_ART.get(t["id"], BUILDING_ART.get(t.get("building", ""), "warehouse")),
            "inventor": t.get("inventor") or "", "inventionYear": t.get("invention_year"),
            "year": fcu.get("year"), "place": fcu.get("place") or "",
            "replaces": t.get("replaces") or [], "requires": t.get("requires") or [],
            "outputGood": outp.get("good") or "", "outputUnit": outp.get("unit") or "unit",
            "labourHours": num(lab.get("hours")),
            "labourRange": [num(rng[0]), num(rng[1])] if isinstance(rng, list) and len(rng) == 2 else None,
            "skill": lab.get("skill") or "",
            "capitalPounds": round(num(cap.get("cost_d")) / 240, 2) if num(cap.get("cost_d")) is not None else None,
            "capitalNote": cap.get("description") or "",
            "power": en.get("source") or "", "horsepower": num(en.get("horsepower")),
            "coalPerUnit": num(en.get("coal_per_unit")), "coalUnit": en.get("unit") or "",
            "inputs": [{"good": i.get("good"), "qty": num(i.get("quantity")), "unit": i.get("unit") or ""}
                       for i in (m.get("inputs") or [])],
            "methodSource": short_source(m.get("source") or ""),
            "confidence": t.get("confidence") or m.get("confidence") or "",
            "diffusion": [{"year": d.get("year"), "metric": str(d.get("metric") or ""), "value": str(d.get("value") or ""),
                           "source": short_source(d.get("source") or "")} for d in (t.get("diffusion") or [])][:4],
            "notes": clean_notes(t.get("notes")),
            "sources": [short_source(s) for s in (t.get("sources") or [])][:4],
        })
    missing_display = [x["id"] for x in out if not x["does"]]
    if missing_display:
        print("warning: no display entry for", missing_display)
    fams = [{"id": f, "name": n, "group": g, "simTypes": s} for f, n, g, s in FAMILIES
            if any(x["family"] == f for x in out)]
    missing = sorted({x["family"] for x in out} - {f["id"] for f in fams})
    assert not missing, f"families without a display entry: {missing}"
    OUT.write_text(json.dumps({"source": "data/history/technologies.yaml", "families": fams, "methods": out},
                              indent=1, ensure_ascii=False) + "\n")
    print(f"wrote {OUT.relative_to(ROOT)}: {len(out)} methods, {len(fams)} families")


if __name__ == "__main__":
    main()
