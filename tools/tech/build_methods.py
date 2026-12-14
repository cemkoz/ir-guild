#!/usr/bin/env python3
"""Writes data/game/technologies.json (ADR-012) from the coefficients below, with their derivations in each record.

Edit the numbers here, rerun, then check hands-off diffusion with tools/tech/diffusion_report.py.
labourProductivity comes from the register (data/history/technologies.yaml labour hours); the rest is judgement or fitted (see notes).
Usage: python3 tools/tech/build_methods.py
"""
import pathlib
import json
H = "history:"
def M(id, name, frm, hist=None, base=False, kind="retrofit", bg=False, improves=(), p=1, k=1, f=1, scale=1, bgout=None,
      recipe=None, share=0, patent=None, licence=0, cal=None, notes=None, retro=None, wage=None):
    d = {"id": id, "name": name}
    if hist: d["historyId"] = hist
    if base: d["base"] = True
    d["kind"] = kind
    if bg: d["backgroundOnly"] = True
    d["fromYear"] = frm
    if improves: d["improves"] = list(improves)
    if not base:
        d.update({"labourProductivity": p, "capitalPerOutput": k, "otherCostFactor": f, "scale": scale})
    if wage is not None: d["relativeWage"] = wage
    if bgout is not None: d["backgroundOutput"] = bgout
    if recipe: d["recipe"] = recipe
    if retro is not None: d["retrofitShare"] = retro
    if share: d["initialShare"] = share
    if patent: d["patentUntilYear"] = patent
    if licence: d["licenceFarthingsPerBatch"] = licence
    d["calibration"] = cal or (f"derived:{H}{hist}; capitalPerOutput, otherCostFactor and scale are placeholder-judgement" if hist else "placeholder-phase0")
    if notes: d["notes"] = notes
    return d

types = []
def T(bt, rate, theta, cal, methods):
    types.append({"buildingType": bt, "diffusionRate": rate, "labourShareOfRunningCost": theta, "calibration": cal, "methods": methods})

T("spinning_mill", 0.7, 0.6, "diffusionRate fitted to register anchors (tools/tech/diffusion_report.py); labour share placeholder-judgement", [
  M("hand_spinning_wheel", "Hand spinning wheel", 1530, "hand_spinning_wheel", bg=True, p=0.0533, k=0.15, share=0.985, wage=0.5,
    notes="p = 8/150 labour hours per lb (Allen 2009; Catling 1970). 1770 capacity share set so hand spinning makes ~90% of yarn (register, Baines 1835). relativeWage 0.5: cottage spinners (women, children) earned about half a mill hand's rate, placeholder-judgement."),
  M("spinning_jenny", "Spinning jenny", 1767, "spinning_jenny", bg=True, improves=["hand_spinning_wheel"], p=0.4, k=0.15, share=0.015, wage=1.5,
    notes="p = 8/20. Cottage machine: background only. relativeWage 1.5: adult women at ~6-8s a week against the water frame's children at ~4-5s (the base; see the hand mule's note). Jenny spinners out-earned wheel spinners (Allen 2009, ch. 8); placeholder-judgement. At 0.5 the cottage jenny undercut every water-frame mill and no firm could spin at a profit."),
  M("water_frame", "Water frame mill", 1770, "water_frame", base=True, kind="rebuild", improves=["spinning_jenny"],
    cal="derived:history:water_frame (base: the type's own figures)", share=0, patent=1785, licence=0,
    notes="Historically first commercial use 1771 (Cromford); available from the start so the merchant start can own a mill. Arkwright's patents were annulled in 1785."),
  M("spinning_mule_hand", "Hand mule", 1780, "spinning_mule_hand", improves=["water_frame"], p=1.33, k=0.9, f=1.0, scale=1.0, wage=2.5,
    notes="p = 8/6. Fitted into a water-frame mill (retrofit). relativeWage 2.5: Crew wage relative to the water-frame base (children at ~4-5s a week): a mule spinner (~25s) with two piecers (~5s) averages ~12s (literature recall: Wood 1910, cotton wages; placeholder-judgement)."),
  M("power_assisted_mule", "Steam mule mill", 1790, "power_assisted_mule", kind="rebuild", improves=["spinning_mule_hand"], p=3.2, k=0.6, f=1.1, scale=3.0, wage=2.5,
    recipe="spin_yarn_fine", notes="p = 8/2.5. relativeWage 2.5 as for the hand mule (skilled spinner and piecers). Multi-storey steam mill, a new works. Waste 1.12 lb raw per lb yarn (register) -> 11 raw per 10 yarn."),
  M("throstle_frame", "Throstle frames", 1805, "throstle_frame", improves=["water_frame"], p=3.64, k=0.8, f=1.1, scale=3.0, wage=1.5,
    recipe="spin_yarn_fine", notes="p = 8/2.2. relativeWage 1.5: women and girls at ~7s against the water frame's children (placeholder-judgement). Steam-driven successor of the water frame for warp."),
  M("self_acting_mule", "Self-acting mule", 1830, "self_acting_mule", improves=["power_assisted_mule"], p=6.96, k=0.45, f=1.0, scale=6.0, wage=2.0,
    recipe="spin_yarn_fine", notes="p = 8/1.15 (Roberts). relativeWage 2.0: the self-actor's minder needed less skill than the mule spinner, still with piecers (placeholder-judgement)."),
  M("ring_spinning_frame", "Ring frames", 1875, "ring_spinning_frame", improves=["throstle_frame", "self_acting_mule"], p=14.5, k=0.45, f=0.95, scale=12.0, wage=1.5,
    recipe="spin_yarn_fine",
    notes="p = 8/0.55; relativeWage 1.5 as for throstles (women and girls); waste 1.08 (register). otherCostFactor is unsourced and fitted so ring reaches ~19% of spindles by 1913 (register). The mule-vs-ring debate (Sandberg 1969, Lazonick 1981, Leunig 2001) turns on yarn counts and skilled mule spinners, which the game does not model."),
])
T("weaving_shed", 0.45, 0.8, "diffusionRate fitted to register anchors; labour share placeholder-judgement", [
  M("handloom_flying_shuttle", "Handlooms (flying shuttle)", 1760, "handloom_flying_shuttle", base=True, kind="rebuild", share=1,
    cal="derived:history:handloom_flying_shuttle (base)"),
  M("early_power_loom", "Power-loom shed", 1805, "early_power_loom", kind="rebuild", improves=["handloom_flying_shuttle"], p=2.17, k=3.0, f=1.2, scale=3.5,
    notes="p = 26/12 hours per 28-yd piece. Capital per piece far above the handloom's (register: £6,000 shed of 100 looms vs £2.5 a loom)."),
  M("lancashire_power_loom", "Lancashire looms", 1825, "lancashire_power_loom", improves=["early_power_loom"], p=4.33, k=2.2, f=1.1, scale=7.0,
    notes="p = 26/6."),
  M("northrop_automatic_loom", "Northrop automatic looms", 1902, "northrop_automatic_loom", improves=["lancashire_power_loom"], p=10.8, k=3.6, f=1.1, scale=17.0,
    notes="p = 4.33 x 2.5 (register). Capital per output placeholder-judgement; Britain adopted few (Lazonick)."),
])
T("coal_pit", 1.0, 0.7, "diffusionRate placeholder-judgement (no share anchors in the register except coal cutting 1913)", [
  M("shallow_shaft_horse_gin", "Horse-gin pit", 1650, "shallow_shaft_horse_gin", base=True, share=1, cal="derived:history:shallow_shaft_horse_gin (base)"),
  M("steam_pumped_and_wound_colliery", "Steam-drained colliery", 1784, "steam_pumped_and_wound_colliery", improves=["shallow_shaft_horse_gin"],
    p=1.25, k=0.45, f=1.3, scale=3.0, notes="p = 15/12. Capital per ton from register: £3,000 for 30-50,000 t/yr vs ~£800 horse-gin pit. f carries the engine's own coal (0.08 t/t)."),
  M("deep_shaft_cage_and_safety_lamp_colliery", "Deep shaft colliery", 1834, "deep_shaft_cage_and_safety_lamp_colliery",
    improves=["steam_pumped_and_wound_colliery"], p=1.76, k=0.5, f=1.3, scale=6.0, notes="p = 15/8.5."),
  M("guibal_fan_ventilation", "Guibal fan ventilation", 1862, "guibal_fan_ventilation", improves=["deep_shaft_cage_and_safety_lamp_colliery"],
    p=1.94, k=0.5, f=1.25, scale=6.0, notes="p x1.1 (register)."),
  M("coal_cutting_machine", "Machine-cut longwall", 1895, "coal_cutting_machine", improves=["guibal_fan_ventilation"], p=2.52, k=0.75, f=1.4, scale=6.0,
    notes="p x1.3 (register). Fitted so ~8% of coal is machine-cut by 1913 (register, VERIFIED)."),
])
T("farm", 0.4, 0.7, "diffusionRate placeholder-judgement; register gives no share anchors", [
  M("norfolk_four_course", "Four-course rotation", 1730, "norfolk_four_course", base=True, share=1, cal="derived:history:norfolk_four_course (base)",
    notes="Earlier open-field husbandry is not modelled; the improvements are a single cumulative chain (game simplification)."),
  M("threshing_machine", "Threshing machine", 1790, "threshing_machine", improves=["norfolk_four_course"], p=1.15, k=1.1, f=1.0, scale=1.0, bgout=1.0,
    notes="Labour saving only: yields unchanged."),
  M("tile_drainage", "Tile drainage", 1840, "tile_drainage", improves=["threshing_machine"], p=1.32, k=1.3, f=1.0, scale=1.15, bgout=1.15,
    notes="Yield x1.15 (register, range 1.05-1.3)."),
  M("superphosphate_fertiliser", "Superphosphate", 1843, "superphosphate_fertiliser", improves=["tile_drainage"], p=1.6, k=1.25, f=1.3, scale=1.265, bgout=1.265,
    notes="Yield x1.1 and labour x1.1 on drainage (register); f = bought fertiliser."),
  M("mechanical_reaper", "Mechanical reaper", 1855, "mechanical_reaper", improves=["superphosphate_fertiliser"], p=1.92, k=1.3, f=1.3, scale=1.265, bgout=1.265,
    notes="Labour x1.2 (register)."),
])
T("blast_furnace", 0.9, 0.4, "diffusionRate fitted to the Scottish hot-blast anchor (register); labour share placeholder-judgement", [
  M("coke_blast_furnace_cold_blast", "Cold-blast coke furnace", 1709, "coke_blast_furnace_cold_blast", base=True, kind="rebuild", share=1,
    cal="derived:history:coke_blast_furnace_cold_blast (base)",
    notes="Charcoal furnaces (about a third of furnaces in 1788) are not modelled: the game has no charcoal good."),
  M("hot_blast_furnace", "Hot blast (Neilson)", 1829, "hot_blast_furnace", improves=["coke_blast_furnace_cold_blast"], p=1.71, k=0.33, f=1.0, scale=2.0,
    recipe="smelt_pig_iron_hot_blast", patent=1842, licence=48,
    notes="p = 24/14; coal 4.5 -> 2.5 t per t (register) -> recipe 2 coal per ton for 4. Capital per ton from register (£1/t vs £3/t). Neilson's patent 1828-42 at a licence of 1s a ton (= 48 farthings per batch of 1 ton)."),
  M("cleveland_furnace_cowper_stoves", "Cleveland furnace, Cowper stoves", 1860, "cleveland_furnace_cowper_stoves", improves=["hot_blast_furnace"],
    p=3.42, k=0.3, f=0.9, scale=4.0, recipe="smelt_pig_iron_hot_blast", notes="p x2 on hot blast (register); coal 1.9 t/t rounds to the hot-blast recipe."),
])
T("hardware_workshop", 0.2, 0.7, "diffusionRate placeholder-judgement (anchor: 169 steam engines in Birmingham by 1835, register)", [
  M("manual_smithy", "Hand smithy and fly-press shop", 1700, "manual_smithy_and_cutlery_workshop", base=True, kind="rebuild", share=1,
    cal="derived:history:manual_smithy_and_cutlery_workshop (base)"),
  M("steam_stamping_works", "Steam stamping manufactory", 1788, "steam_stamping_and_grinding_factory", kind="rebuild", improves=["manual_smithy"],
    p=2.22, k=1.2, f=1.1, scale=2.0, notes="p = 40/18."),
  M("screw_making_machinery", "Automatic screw machinery", 1854, "screw_making_machinery", improves=["steam_stamping_works"], p=6.67, k=1.0, f=1.0, scale=3.0,
    notes="p x3 on steam stamping (register)."),
])
T("cutlery_workshop", 0.2, 0.7, "diffusionRate fitted to the Sheffield anchor (>50% of grinding troughs steam-driven by the 1840s, register)", [
  M("manual_cutlers_shop", "Cutlers' hand shop and water troughs", 1700, "manual_smithy_and_cutlery_workshop", base=True, kind="rebuild", share=1,
    cal="derived:history:manual_smithy_and_cutlery_workshop (base)"),
  M("steam_grinding_hull", "Steam grinding hull", 1788, "steam_stamping_and_grinding_factory", kind="rebuild", improves=["manual_cutlers_shop"],
    p=2.22, k=1.2, f=1.1, scale=2.0, notes="Sheffield side of the register's steam stamping and grinding record; p = 40/18."),
  M("electroplating", "Electroplating (EPNS)", 1840, "electroplating", improves=["steam_grinding_hull"], p=3.33, k=1.1, f=1.3, scale=2.0,
    notes="p x1.5 (register); f = silver salts and battery or dynamo current. Elkington's 1840 patents are not modelled."),
])

T("iron_forge", 1.8, 0.6, "diffusionRate placeholder, to fit the register's puddling anchor (>80% of British bar iron by 1805); labour share placeholder-judgement", [
  M("charcoal_finery_chafery", "Charcoal finery and chafery", 1500, "charcoal_finery_chafery", bg=True, p=0.25, k=1.2, f=3.0, scale=0.5,
    recipe="refine_bar_iron_charcoal", share=0.75,
    notes="Forge labour 65 h per t bar (register) plus the woodland labour in 2.4 t of charcoal (cutting, coaling, carting): p = 48/190 is placeholder-judgement. Charcoal is not a good, so its cost sits in labour (p) and f. Capital 1,500 GBP for ~250 t/yr (register). Initial share: fineries still made most British bar in 1770 (15-20 kt of ~32 kt in 1788, register)."),
  M("potting_and_stamping", "Potting and stamping forge", 1770, "potting_and_stamping", base=True, kind="rebuild", improves=["charcoal_finery_chafery"],
    share=0.25, cal="derived:history:potting_and_stamping (base: the type's own figures)",
    notes="Wood and Wright-Jesson patents (1761-73) were not enforced against Black Country forges; no licence modelled."),
  M("puddling_and_rolling", "Puddling furnaces and rolling mill", 1784, "puddling_and_rolling", kind="rebuild", improves=["potting_and_stamping"],
    p=1.37, k=0.8, f=0.9, scale=3.5, recipe="refine_bar_iron_puddled", patent=1789, licence=4800,
    notes="p = 48/35 (register). Capital: uk_fixed_capital_by_sector puddling forge + rolling mill £8,000 for ~1,750 t/yr (1790) = £4.6/t-yr, plus stock in process -> ~£6/t-yr: level = 3.5 x 0.8 x £5,000 = £14,000 for ~2,300 t/yr. Licence: Cort's royalty of 10s a ton (literature recall, Mott 1983), until the Navy Board seized the patents in 1789 (register)."),
  M("wet_puddling_pig_boiling", "Wet puddling (pig boiling)", 1830, "wet_puddling_pig_boiling", improves=["puddling_and_rolling"],
    p=2.0, k=0.6, f=0.9, scale=4.0, recipe="refine_bar_iron_wet", patent=1852,
    notes="p = 48/24; pig 1.12 t per t bar (register). Retrofit of a puddling works. Hall's patent 1838-52 (register): no licence fee recorded, so the patent only slows diffusion."),
])
T("steelworks", 0.3, 0.6, "diffusionRate placeholder, to fit the register's Bessemer anchor (1.04 of 1.30 Mt UK steel in 1880); labour share placeholder-judgement", [
  M("crucible_cast_steel", "Cementation and crucible shop", 1770, "crucible_cast_steel", base=True, kind="rebuild", share=1,
    cal="derived:history:crucible_cast_steel (base: the type's own figures)", notes="Huntsman's process was a trade secret, never patented (register)."),
  M("bessemer_converter", "Bessemer converters", 1858, "bessemer_converter", kind="rebuild", improves=["crucible_cast_steel"],
    p=20.0, k=0.45, f=0.8, scale=30.0, recipe="make_steel_bessemer", patent=1870, licence=4800,
    notes="p = 120/6 labour hours (register). Capital 20,000 GBP (register) for ~8 kt/yr, an early two-converter shop (placeholder-judgement; was 20 kt/yr, which gave 1860s works ~1,800% a year) -> k = 2.5/5.6 per t-yr. Licence 1 GBP a ton is placeholder-judgement (Bessemer licensed at a royalty per ton; rate not in the register)."),
  M("siemens_martin_open_hearth", "Open-hearth furnaces", 1869, "siemens_martin_open_hearth", kind="rebuild", improves=["bessemer_converter"],
    p=16.0, k=0.25, f=0.65, scale=20.0, recipe="make_steel_open_hearth",
    notes="p = 120/7.5 (register). Less pig per ton (scrap) and more coal than Bessemer: see recipe. Its quality edge for ship plate is not modelled."),
  M("gilchrist_thomas_basic_process", "Basic lining (Gilchrist-Thomas)", 1879, "gilchrist_thomas_basic_process", improves=["bessemer_converter"],
    p=20.0, k=0.18, f=0.65, scale=30.0, recipe="make_steel_bessemer",
    notes="Retrofit of a Bessemer shop. Lets cheap phosphoric ores be used: f carries the cheaper ore (placeholder-judgement)."),
])
T("engineering_works", 0.3, 0.75, "placeholder-judgement throughout: the register has no engineering-works anchors", [
  M("millwrights_shop", "Millwrights' and founders' shop", 1770, None, base=True, kind="rebuild", share=1, cal="placeholder-phase0",
    notes="Hand-fitted engines and millwork (Boulton and Watt bought in castings until Soho Foundry, 1796)."),
  M("machine_tool_shop", "Machine-tool shop (lathes, planers)", 1800, None, improves=["millwrights_shop"], p=2.0, k=1.3, f=1.0, scale=1.5,
    cal="placeholder-phase0", notes="Maudslay's screw-cutting lathe (c.1800), Roberts' planer, Nasmyth and Whitworth. p is placeholder-judgement."),
  M("interchangeable_parts_machine_shop", "Machine shop (standard parts, steel)", 1855, "interchangeable_parts_machine_shop", improves=["machine_tool_shop"],
    p=5.0, k=1.0, f=0.9, scale=2.0, recipe="build_machinery_steel",
    notes="Register p = 6/2.4 against Nasmyth-era work, applied on the machine-tool shop. Takes steel in place of bar iron, so it spreads as steel gets cheap."),
])

T("alkali_works", 0.4, 0.5, "placeholder-judgement: no share anchors in the register (Leblanc dominant by the 1850s, Solvay ~half of UK alkali by c.1900, literature recall)", [
  M("kelp_and_barilla", "Kelp and barilla alkali works", 1770, None, base=True, kind="rebuild", share=1, cal="placeholder-phase0",
    notes="Burnt seaweed (Scottish kelp) and Spanish barilla, leached and boiled."),
  M("leblanc_soda", "Leblanc soda works", 1823, "leblanc_soda", kind="rebuild", improves=["kelp_and_barilla"], p=3.0, k=0.8, f=0.5, scale=5.0,
    recipe="make_soda_leblanc",
    notes="Muspratt at Liverpool after the salt duty was repealed (1823). Salt, pyrites and limestone in f; p is placeholder-judgement."),
  M("solvay_ammonia_soda", "Ammonia-soda works", 1874, "solvay_ammonia_soda", kind="rebuild", improves=["leblanc_soda"], p=6.0, k=0.8, f=0.3, scale=8.0,
    recipe="make_soda_solvay",
    notes="Brunner Mond, Winnington 1874. Register: output per worker x2 and cost x0.59 against Leblanc; 1 t coal per t."),
])
T("power_station", 0.5, 0.4, "placeholder-judgement", [
  M("central_power_station", "Engine-driven central station", 1882, "central_power_station", base=True, kind="rebuild", share=1,
    cal="derived:history:central_power_station (base)", notes="Holborn Viaduct and Godalming, 1882."),
  M("steam_turbine_station", "Turbo-alternator station", 1894, "steam_turbine", improves=["central_power_station"], p=1.6, k=0.7, f=0.9, scale=3.0,
    recipe="generate_electricity_turbine",
    notes="Parsons' turbo-generators (Forth Banks 1890; general after 1900). Coal per kWh from the register's c.1900 and 1913 figures; p, k placeholder."),
])
T("motor_works", 0.5, 0.7, "placeholder-judgement", [
  M("coachbuilt_motor_works", "Motor works (craft assembly)", 1896, "internal_combustion_engine", base=True, kind="rebuild", share=1,
    cal="derived:history:internal_combustion_engine (base)", notes="Daimler at Coventry, 1896."),
  M("flow_assembly", "Flow assembly of standard models", 1911, None, kind="rebuild", improves=["coachbuilt_motor_works"], p=3.0, k=0.6, f=0.8, scale=5.0,
    cal="placeholder-phase0", notes="Ford's Model T assembly at Trafford Park (1911); the moving line came in 1914. p is placeholder-judgement."),
])

T("dye_works", 0.4, 0.5, "placeholder-judgement: no share anchors in the register", [
  M("aniline_dye_works", "Aniline dye works", 1857, "synthetic_dyes", base=True, kind="rebuild", share=1,
    cal="derived:history:synthetic_dyes (base)", notes="Perkin's mauveine works at Greenford, 1857."),
  M("alizarin_azo_dye_works", "Alizarin and azo colours", 1869, None, improves=["aniline_dye_works"], p=2.0, k=1.0, f=0.7, scale=3.0,
    cal="placeholder-phase0",
    notes="Synthetic alizarin (Graebe and Liebermann; Perkin, 1869) and azo dyes. Research laboratories mattered more than plant (Murmann 2003): not modelled, see ADR-020."),
])
T("magneto_works", 0.5, 0.7, "placeholder-judgement", [
  M("magneto_shop", "Magneto shop", 1896, None, base=True, kind="rebuild", share=1, cal="placeholder-phase0",
    notes="Low-tension, then Bosch's high-tension magneto (1902). No British background works: Britain bought from Bosch."),
])
T("telephone_exchange", 0.5, 0.6, "placeholder-judgement", [
  M("manual_exchange", "Manual exchange (magneto bells)", 1879, "telephone", base=True, kind="rebuild", share=1, patent=1890, licence=9600,
    cal="derived:history:telephone (base); licence placeholder-judgement",
    notes="First London exchange 1879. Edison and Bell patents ran to about 1890 (the High Court upheld them against the Post Office in 1880)."),
  M("central_battery_exchange", "Central-battery exchange", 1900, None, improves=["manual_exchange"], p=1.6, k=0.9, f=0.9, scale=2.0,
    cal="placeholder-phase0", notes="Common battery at the exchange; operators handle more lines."),
  M("automatic_exchange", "Automatic exchange (Strowger)", 1912, None, kind="rebuild", improves=["central_battery_exchange"], p=4.0, k=1.4, f=0.8, scale=3.0,
    cal="placeholder-phase0", notes="First British public automatic exchange at Epsom, 1912 (literature recall)."),
])

doc = {
  "calibration": "ADR-012. Coefficients relative to each type's base (buildings.json). labourProductivity from the register's labour hours (data/history/technologies.yaml); capitalPerOutput from register capital and capacity where given, else placeholder-judgement; diffusion rates fitted by tools/tech/diffusion_report.py.",
  "seedShare": 0.01, "extinctionShare": 0.0005, "patentDrag": 0.5, "capitalChargeAnnual": 0.1,
  "types": types,
}
out = pathlib.Path(__file__).resolve().parents[2] / "data" / "game" / "technologies.json"
out.write_text(json.dumps(doc, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
print(sum(len(t["methods"]) for t in types), "methods")
