#!/usr/bin/env python3
"""Goods catalogue wave 1 (docs/plan goods-catalogue proposal; Cem approved waves 1-2 on 2026-12-14).

Adds the 1770 economy's missing goods, their works, Leeds and the Potteries, and class-income demand (ADR-034).
Idempotent: removes every id it owns, then adds them again, so re-running after editing the tables below is safe.

Sources: data/history/series (Gemini T18):
  uk_1770s_wave1_goods_prices_and_output (P = price, Q = GB output), uk_per_capita_consumption_1770_1913 (C),
  moment_consumption_income_elasticities (E). Anything else is marked placeholder-judgement or placeholder-recall.

Money is farthings (1 pound = 960, 1s = 48, 1d = 4). Demand is per 1,000 people a month (per-head a year x 1000/12),
the convention of goods.json (grain 83 quarters = 1 quarter a head a year).
"""
import json, math, pathlib, sys

ROOT = pathlib.Path(__file__).resolve().parents[2]
G = ROOT / "data" / "game"
# Wave 1 is off until it passes the balance gates (Cem, 2026-12-14: "I don't want the economy to break").
# Default: write a copy of data/game with wave 1 to --out DIR (run the sim with IRGUILD_DATA=DIR).
# --in-place writes data/game itself: that is the switch, used only in the PR that turns wave 1 on.
SRC = G
T18P = "historical:uk_1770s_wave1_goods_prices_and_output"
T18C = "historical:uk_per_capita_consumption_1770_1913"
T18E = "historical:moment_consumption_income_elasticities"

# Towns that get the new goods' markets (every British town). Overseas markets are listed per good.
HOME = ["london", "manchester", "birmingham", "liverpool", "sheffield", "newcastle", "leeds", "potteries"]

# ---------------------------------------------------------------- goods
# perHead = units a head a year in 1770 (None = no household demand); eta = Engel elasticity (time series).
GOODS = [
    dict(id="raw_wool", name="Raw wool", category="raw_material", sector="textiles", unit="cwt", kg=50.8, price=3360,
         eps=0.6, freight="bulk", perHead=None,
         cal=f"{T18P} wool_english_fleece_price_d_per_lb 7.5d x 112 lb",
         notes="English fleece wool. GB clip ~78M lb in 1775 (T18)."),
    dict(id="woollen_cloth", name="Woollen cloth", category="consumer", sector="textiles", unit="yard", kg=0.6,
         price=312, eps=1.0, freight="merchandise", perHead=4.5, eta=1.0,
         cal=f"{T18P} woollen_cloth_price_s_per_yard 6.5s; {T18C} woollen_cloth_sq_yards_per_head 4.5 (1770); "
             f"{T18E} woollen_cloth_income_elasticity 1.25 (eta 1.0 here: per-head use only doubled to 1913 while "
             "incomes rose ~3x, placeholder-judgement)",
         notes="Broadcloth, kerseys and worsted stuffs: the West Riding, the West Country and Norwich."),
    dict(id="barley", name="Barley", category="raw_material", sector="farm_food", unit="quarter", kg=203, price=1272,
         eps=0.4, freight="bulk", perHead=None, cal=f"{T18P} barley_price_s_per_quarter 26.5s",
         notes="Malting barley. Bread grain is the separate grain good."),
    dict(id="hops", name="Hops", category="raw_material", sector="farm_food", unit="cwt", kg=50.8, price=4560, eps=0.4,
         freight="merchandise", perHead=None, cal=f"{T18P} hops_kent_price_s_per_cwt 95s",
         notes="Kent, Sussex and Worcestershire hop gardens. Harvests swing hard from year to year."),
    dict(id="beer", name="Beer", category="consumer", sector="drink_groceries", unit="barrel", kg=165, price=1440,
         eps=0.6, freight="merchandise", perHead=0.8, eta=0.3,
         cal=f"{T18P} beer_london_porter_price_s_per_barrel 30s (duty-paid); {T18C} beer_imperial_gallons_per_head "
             f"29 (1770) = 0.8 barrel; {T18E} beer_income_elasticity_urban_all_classes 0.95 (eta 0.3 here: per-head "
             "beer was flat 1770-1913 as tea and temperance took share, placeholder-judgement)",
         notes="Porter and ale. The price includes the beer and malt duties (no separate excise in the sim)."),
    dict(id="meat", name="Meat", category="food", sector="farm_food", unit="cwt", kg=50.8, price=1568, eps=0.7,
         freight="bulk", perHead=0.625, eta=0.7,
         cal=f"placeholder-recall: price ~3.5d/lb at Smithfield in the 1770s; {T18C} meat_lb_per_head 70 (1770); "
             f"{T18E} meat_income_elasticity 0.87 (eta 0.7: 70 -> 130 lb by 1913 on ~2.5x incomes)",
         notes="Beef and mutton. Cattle and sheep walked to market from Wales, Scotland and the shires."),
    dict(id="tallow", name="Tallow", category="intermediate", sector="farm_food", unit="cwt", kg=50.8, price=1728,
         eps=0.5, freight="bulk", perHead=None, cal=f"{T18P} tallow_price_s_per_cwt 36s",
         notes="Rendered fat for soap and candles. Russia supplied much of it through the Baltic."),
    dict(id="salt", name="Salt", category="raw_material", sector="chemicals", unit="ton", kg=1016, price=672, eps=0.2,
         freight="bulk", perHead=15 / 2240, eta=0.2,
         cal=f"{T18P} salt_cheshire_ex_works_price_s_per_ton 14s (ex-works; duty-paid ~7.4 pounds); 15 lb a head "
             "for the table and curing is placeholder-recall (GB output ~95 kt / 8M people = 26 lb incl. industry)",
         notes="Cheshire rock salt and brine; Tyneside and Scottish pans. Salt duty to 1825 is not modelled."),
    dict(id="sulphuric_acid", name="Sulphuric acid", category="intermediate", sector="chemicals", unit="ton",
         kg=1016, price=30720, eps=0.8, freight="bulk", perHead=None,
         cal=f"{T18P} sulphuric_acid_price_gbp_per_ton 32 (low confidence)",
         notes="Oil of vitriol from lead chambers (Roebuck, Prestonpans 1749). Bleaching, then Leblanc soda."),
    dict(id="soap", name="Soap", category="consumer", sector="chemicals", unit="cwt", kg=50.8, price=2912,
         eps=0.7, freight="merchandise", perHead=3.8 / 112, eta=0.75,
         cal=f"{T18P} soap_hard_price_d_per_lb 6.5d x 112; {T18C} soap_lb_per_head 3.8 (1770); "
             f"{T18E} soap_income_elasticity 0.75",
         notes="Hard (soda) soap from tallow. The price includes the soap duty."),
    dict(id="glass", name="Glass", category="consumer", sector="building", unit="cwt", kg=50.8, price=3264,
         eps=0.9, freight="merchandise", perHead=3.3 / 112, eta=1.45,
         cal=f"{T18P} glass_crown_window_price_s_per_cwt 68s; {T18C} glass_lb_per_head 3.3 (1770); "
             f"{T18E} glass_income_elasticity 1.45 (low confidence)",
         notes="Crown window glass, bottles and flint glass. Window tax and glass excise are inside the price."),
    dict(id="earthenware", name="Earthenware", category="consumer", sector="building", unit="dozen", kg=6,
         price=120, eps=1.0, freight="merchandise", perHead=0.25, eta=1.35,
         cal=f"{T18P} earthenware_creamware_price_s_per_dozen_plates 2.5s; 0.25 dozen a head is placeholder-judgement "
             f"from {T18P} earthenware_gb_output_thousand_gbp 400 (about half exported) and {T18C} "
             f"earthenware_1907_shillings_per_head 1.2; {T18E} earthenware_income_elasticity 1.35 (low confidence)",
         notes="Creamware and stoneware from the Potteries: plates, cups, jugs."),
    dict(id="printed_cloth", name="Printed calico", category="consumer", sector="textiles", unit="yard", kg=0.12,
         price=110, eps=1.0, freight="merchandise", perHead=0.5, eta=1.3,
         cal="placeholder-recall: printed calico ~2s 3d a yard in the 1770s; 0.5 yard a head and eta 1.3 placeholder-"
             "judgement (printed goods were a third of calico output by 1800)",
         notes="Calico printed with madder and indigo: Lancashire printworks from the 1760s."),
]

# ---------------------------------------------------------------- recipes (one batch)
RECIPES = [
    dict(id="shear_wool", name="Sheep walk", inputs=[], outputs=[("raw_wool", 10)], conv=29920,
         cal="placeholder-judgement: rent and flock costs leave ~15% on the walk's capital", notes="Batch of 10 cwt fleece."),
    dict(id="fatten_cattle", name="Grazing farm", inputs=[], outputs=[("meat", 20)], conv=26880,
         cal="placeholder-judgement", notes="Batch of 20 cwt of beef and mutton. Hides and tallow come with wave 2."),
    dict(id="grow_barley", name="Barley", inputs=[], outputs=[("barley", 20)], conv=20960,
         cal="placeholder-judgement (same rent share as farm_grain)", notes="Batch of 20 quarters."),
    dict(id="grow_hops", name="Hop garden", inputs=[], outputs=[("hops", 4)], conv=14560,
         cal="placeholder-judgement", notes="Batch of 4 cwt. Hop gardens were capital- and labour-heavy per acre."),
    dict(id="brew_beer", name="Brewing", inputs=[("barley", 25), ("hops", 1)], outputs=[("beer", 50)], conv=22000,
         cal="placeholder-recall: ~2 barrels of porter per quarter of malt and ~4 lb hops per barrel; the malt, beer "
             "and hop duties are inside the conversion",
         notes="Malting and brewing in one works. Batch of 50 barrels."),
    dict(id="weave_woollens", name="Woollen manufacture", inputs=[("raw_wool", 1)], outputs=[("woollen_cloth", 56)],
         conv=10900, cal=f"{T18P}: 78M lb clip, ~35M yards (11.5M pounds / 6.5s) -> ~2 lb wool a yard; labour share placeholder",
         notes="Scribbling, spinning, weaving and fulling. Batch: 1 cwt of wool to 56 yards."),
    dict(id="boil_salt", name="Salt boiling", inputs=[("coal", 2)], outputs=[("salt", 4)], conv=1100,
         cal="placeholder-recall: open-pan boiling took ~0.5 t coal per ton of salt; brine pumping in the conversion",
         notes="Brine pans at Northwich and Shields. Batch of 4 tons."),
    dict(id="make_vitriol", name="Lead-chamber acid", inputs=[("coal", 1)], outputs=[("sulphuric_acid", 1)],
         conv=21000, cal="placeholder-judgement: Sicilian sulphur and nitre are inside the conversion (~two-thirds of cost)",
         notes="Burning sulphur with nitre over water in lead chambers. Batch of 1 ton."),
    dict(id="boil_soap", name="Soap boiling", inputs=[("tallow", 80), ("soda", 1), ("coal", 2)], outputs=[("soap", 130)],
         conv=183600, cal="placeholder-recall: ~60 lb fat and ~15 lb soda ash per 100 lb hard soap; soap duty (~1d/lb) in the conversion",
         notes="Batch of 130 cwt."),
    dict(id="blow_glass", name="Glass making", inputs=[("soda", 1), ("coal", 10)], outputs=[("glass", 60)],
         conv=110000, cal="placeholder-recall: ~3 t coal per t glass and ~1/3 t alkali (as soda ash) per t; sand, lime and "
             "the glass excise are in the conversion",
         notes="Crown and bottle glass. Batch of 60 cwt (3 t)."),
    dict(id="fire_earthenware", name="Pottery", inputs=[("coal", 4)], outputs=[("earthenware", 300)], conv=26440,
         cal="placeholder-judgement: Cornish china clay, flint and lead glaze in the conversion",
         notes="Batch of 300 dozen."),
    dict(id="print_calico", name="Calico printing", inputs=[("cotton_cloth", 5000), ("sulphuric_acid", 1)],
         outputs=[("printed_cloth", 5000)], conv=210000,
         cal="placeholder-judgement: madder, indigo and logwood (imported natural dyes) are in the conversion until coal-tar dyestuff (1857); acid sours for bleaching",
         notes="Bleaching, mordanting and block or cylinder printing. Batch of 5,000 yards."),
]

# ---------------------------------------------------------------- works (building types)
BUILDINGS = [
    dict(id="sheep_walk", name="Sheep walk", recipe="shear_wool", cost=900, wages=8, batches=6, res="raw_wool", plots=["field"]),
    dict(id="grazing_farm", name="Grazing farm", recipe="fatten_cattle", cost=1200, wages=8, batches=6, res="meat", plots=["field"]),
    dict(id="barley_farm", name="Barley farm", recipe="grow_barley", cost=1200, wages=8, batches=6, res="barley", plots=["field"]),
    dict(id="hop_garden", name="Hop garden", recipe="grow_hops", cost=800, wages=10, batches=6, res="hops", plots=["field"]),
    dict(id="brewery", name="Brewery", recipe="brew_beer", cost=3000, wages=15, batches=4, plots=["town", "wharf", "riverside"]),
    dict(id="woollen_mill", name="Woollen mill", recipe="weave_woollens", cost=1500, wages=25, batches=16, plots=["riverside", "town"]),
    dict(id="salt_works", name="Salt works", recipe="boil_salt", cost=800, wages=6, batches=30, res="salt", plots=["wharf", "riverside", "field"]),
    dict(id="vitriol_works", name="Vitriol works", recipe="make_vitriol", cost=2000, wages=8, batches=4, plots=["wharf", "riverside", "field"]),
    dict(id="soap_works", name="Soap works", recipe="boil_soap", cost=2000, wages=10, batches=1, plots=["town", "wharf", "riverside"]),
    dict(id="glassworks", name="Glassworks", recipe="blow_glass", cost=2500, wages=20, batches=1, plots=["wharf", "riverside", "field"]),
    dict(id="pottery", name="Pottery", recipe="fire_earthenware", cost=1000, wages=15, batches=4, plots=["field", "riverside", "town"]),
    dict(id="print_works", name="Calico printworks", recipe="print_calico", cost=2500, wages=20, batches=1, plots=["riverside"]),
]
BG_WAGE_FACTOR = 1.1     # wages.json backgroundLabourShare 0.5 x town wage levels ~1.0-1.33 in 1770
BG_BREAKEVEN = 0.97      # background makers break even at 97% of base price
FIRM_ROI = 0.20          # a works' return at base price
BUILD_CAL = ("placeholder-judgement: sized so a works earns 15-25% on its build cost at base prices (wave-1 balance "
             "gate 8-30%); levels of comparable trades in buildings.json")

# ---------------------------------------------------------------- towns
NEW_CITIES = [
    dict(id="leeds", name="Leeds", population1770=16000, annualPopulationGrowth=0.025, mapX=487, mapY=187,
         plots={"riverside": 8, "town": 5, "field": 4, "wharf": 2, "pithead": 2},
         notes="Leeds and the West Riding woollen district (cloth halls 1711, 1758, 1775). Population placeholder-recall "
               "(history:city_population_leeds: 17k in 1775, 53k in 1801)."),
    dict(id="potteries", name="The Potteries", population1770=15000, annualPopulationGrowth=0.025, mapX=330, mapY=396,
         plots={"field": 6, "pithead": 3, "town": 4, "wharf": 2, "riverside": 1},
         notes="Burslem, Hanley, Stoke and the other pottery towns of north Staffordshire. Population placeholder-recall "
               "(history:city_population_potteries consistent_1911_cb, 15k in 1770)."),
]
# Background industry, batches a month by town (1770). Sized so British output roughly meets British household
# demand at base prices (checked by --report).
# Background industry: share of Britain's 1770 household demand for the output made in each town (the batch counts
# follow from the demand; see --report). Beer is brewed where it is drunk.
MAKERS = {
    "woollen_cloth": {"leeds": 0.85, "manchester": 0.05, "london": 0.12},
    "soap": {"london": 0.7, "liverpool": 0.22, "newcastle": 0.1},
    "glass": {"newcastle": 0.4, "london": 0.35, "birmingham": 0.15, "liverpool": 0.12},
    "earthenware": {"potteries": 1.25},
    "printed_cloth": {"london": 0.5, "manchester": 0.55},
    "salt": {"liverpool": 0.75, "newcastle": 0.3},
}
BREW_COVER = 1.02
ACID = {"london": 0.5, "manchester": 0.4, "birmingham": 0.2}     # share of the printworks' acid
# Hinterland endowments: ("own", f) = f x the town's own need (households + its background works' inputs);
# ("all", f) = f x Britain's need.
ENDOW = {
    "meat": {"london": ("own", 0.95), "manchester": ("own", 1.0), "birmingham": ("own", 1.05), "liverpool": ("own", 1.0),
             "sheffield": ("own", 1.0), "newcastle": ("own", 1.1), "leeds": ("own", 1.1), "potteries": ("own", 1.1)},
    "barley": {t: ("own", 1.05) for t in HOME},
    "hops": {"london": ("all", 0.85), "birmingham": ("all", 0.25)},
    # Manchester grows its own (gate run 9: Newcastle wool to Manchester, two links apart, paid the London trading house
    # GBP 50-85k by 1830 at a 39% gap that one-link carriers cannot close).
    "raw_wool": {"leeds": ("all", 0.75), "newcastle": ("all", 0.06), "birmingham": ("all", 0.1), "hamburg": ("all", 0.12),
                 "manchester": ("own", 1.0)},
    "tallow": {"london": ("all", 0.6), "liverpool": ("all", 0.15), "newcastle": ("all", 0.1), "birmingham": ("all", 0.1), "hamburg": ("all", 0.3)},
    "salt": {"liverpool": ("own", 0), "newcastle": ("own", 0)},
}
SHOCK = {"meat": (0.4, 0.08), "barley": (0.3, 0.12), "hops": (0.3, 0.15), "raw_wool": (0.4, 0.08), "tallow": (0.5, 0.1), "salt": (0.5, 0.05)}
# Coal a little under the town's own use (households 50/1000 + the potbanks' firing; at exactly own use the Potteries still sat at 0.45 and leaked south). Endowments grow with the town (GrowthFactor),
# and these towns grow 10-15x, so any 1770 surplus became a glut that ran down the canals (gate run 10: Manchester
# coal 0.35 against main's 0.62 in 1815-20; coal pits and the ironmasters' and bots' coal plays lost their margin).
NEW_TOWN_STAPLES = {"leeds": [("grain", 1300, 0.3, 0.12), ("coal", 680, 0.5, 0.05)],
                    "potteries": [("coal", 900, 0.5, 0.05), ("grain", 1250, 0.3, 0.12)]}  # grain ~ 83 qr/1000/month x 15k (gate run 9: short, fed from Hamburg)
# Extra British markets for inputs where a player may build (the works' input has no flow there yet).
ENDOW_MARKET_TOWNS = {"raw_wool": ("manchester",), "tallow": ("manchester", "birmingham"), "sulphuric_acid": ("liverpool", "newcastle"),
                      "barley": (), "hops": ("leeds", "manchester", "liverpool", "sheffield", "newcastle", "potteries")}
# Overseas markets for the new goods (they trade, they don't all eat them).
OVERSEAS_MARKETS = {"hamburg": ["tallow", "raw_wool", "woollen_cloth", "earthenware", "glass"],
                    "new_york": ["woollen_cloth", "earthenware", "glass", "printed_cloth"],
                    "us_south": ["woollen_cloth", "earthenware", "printed_cloth"],
                    }
OVERSEAS_DYES = {}
# Overseas markets make most of what they use (as with cotton cloth in cities.json); Britain exports the rest.
# Gate run 5: with no local supply, export prices sat at 1.7-2.8x and one London trading house took 55-67% of AI wealth.
OVERSEAS_LOCAL = 0.85

def calib(rec):
    """Schema: calibration is placeholder-phase0, tuned or historical:...; judgement and recall detail goes to notes."""
    c = rec.get("calibration", "")
    if c.startswith(("historical:", "placeholder-phase0", "tuned")): return rec
    rec["calibration"] = "placeholder-phase0"
    rec["notes"] = (rec.get("notes", "") + " Calibration: " + c).strip()
    return rec

def per1000(per_head):
    return round(per_head * 1000 / 12, 3)

def load(name):
    return json.loads((SRC / f"{name}.json").read_text())

def dump(name, obj):
    (G / f"{name}.json").write_text(json.dumps(obj, indent=2, ensure_ascii=False) + "\n")

def main():
    goods, recipes, buildings, cities, tech, classes = (load(n) for n in ("goods", "recipes", "buildings", "cities", "technologies", "classes"))
    shares0 = {x["city"]: x["points"][0]["values"] for x in classes["shares"]}
    crate = {}
    for g in GOODS:
        if g["perHead"] is None: continue
        m = [1.0, 3.0 ** (g["eta"] / 2), 15.0 ** (g["eta"] / 2)]
        a1 = per1000(g["perHead"]) / sum(x * y for x, y in zip(shares0["default"], m))
        crate[g["id"]] = [a1 * y for y in m]
    def town_rate(good, town):
        """Household demand a month per 1,000 people in this town in 1770 (class mix of the town, ADR-034)."""
        if good in crate:
            return sum(x * y for x, y in zip(shares0.get(town, shares0["default"]), crate[good]))
        return gmap[good]["householdDemandPer1000PerMonth"]
    gid = {g["id"] for g in GOODS}; rid = {r["id"] for r in RECIPES}; bid = {b["id"] for b in BUILDINGS}
    cid = {c["id"] for c in NEW_CITIES}

    # goods: append (order matters for ids: new goods go after the existing ones, so old indices keep their meaning)
    goods = [g for g in goods if g["id"] not in gid]
    for g in GOODS:
        goods.append({"id": g["id"], "name": g["name"], "category": g["category"], "sector": g["sector"], "unit": g["unit"],
                      "weightKgPerUnit": g["kg"], "basePriceFarthings": g["price"],
                      "householdDemandPer1000PerMonth": 0 if g["perHead"] is None else per1000(g["perHead"]),
                      "demandElasticity": g["eps"], "freightClass": g["freight"], "calibration": g["cal"], "notes": g["notes"]})
    soda = next(g for g in goods if g["id"] == "soda")
    soda["householdDemandPer1000PerMonth"] = 0
    soda["notes"] += " Household demand removed in wave 1: soap and glass works buy it."
    soda["trends"] = [t for t in soda.get("trends", []) if t["kind"] != "demand"]


    # Printed calico is part of calico use: households' grey cotton cloth falls by what printworks take, so the grey
    # cloth market keeps its 1770 balance.
    cc = next(g for g in goods if g["id"] == "cotton_cloth")
    pc = next(g for g in GOODS if g["id"] == "printed_cloth")
    if "wave1" not in cc.get("notes", ""):
        cc["householdDemandPer1000PerMonth"] = round(cc["householdDemandPer1000PerMonth"] - per1000(pc["perHead"]), 3)
        cc["notes"] = cc.get("notes", "") + " wave1: households' grey cloth less 0.5 yard a head that is bought printed."
    recipes = [r for r in recipes if r["id"] not in rid]
    for r in RECIPES:
        recipes.append({"id": r["id"], "name": r["name"], "inputs": [{"good": g, "quantity": q} for g, q in r["inputs"]],
                        "outputs": [{"good": g, "quantity": q} for g, q in r["outputs"]], "conversionCostFarthings": r["conv"],
                        "calibration": r["cal"], "notes": r["notes"]})

    # Price is set by the background makers' cost (EconomySystems.RunBackground: conversion x economy.backgroundCostMultiplier
    # x the wage factor, and they make only while the margin is positive). So each recipe's conversion is set so the
    # background breaks even a little below base price, and each works' build cost so a firm earns ~20% there
    # (gate runs 1-4: with conversion fixed for firms, background never ran at base, prices sat at 1.3-1.8x and works earned 60-500%).
    eco = load("economy"); bgm = eco["backgroundCostMultiplier"] * BG_WAGE_FACTOR
    P = {g["id"]: g["basePriceFarthings"] for g in goods}
    ENDOWMENT_PRICED = {"shear_wool", "fatten_cattle", "grow_barley", "grow_hops"}   # price set by hinterland supply, not makers
    for r in recipes:
        if r["id"] not in rid or r["id"] in ENDOWMENT_PRICED: continue
        va = sum(o["quantity"] * P[o["good"]] for o in r["outputs"]) - sum(o["quantity"] * P[o["good"]] for o in r["inputs"])
        r["conversionCostFarthings"] = int(round(BG_BREAKEVEN * va / bgm))
    # Kelp alkali (an old recipe) now sells only to the soap and glass works. At its old conversion the background
    # broke even at ~GBP 11.5 a ton, so soda settled at 0.85x base and alkali works lost money (16-seed check: on main
    # soda ran short at 1.4-1.9x and alkali paid 100-150% a year, which was most of the bots' edge there).
    for r in recipes:
        if r["id"] == "make_soda_kelp":
            va = sum(o["quantity"] * P[o["good"]] for o in r["outputs"]) - sum(o["quantity"] * P[o["good"]] for o in r["inputs"])
            r["conversionCostFarthings"] = int(round(BG_BREAKEVEN * va / bgm))
            r["notes"] = r.get("notes", "") + " Conversion set by tools/goods/wave1.py so background kelp breaks even near base price."
    Rr = {r["id"]: r for r in recipes}
    for b in BUILDINGS:
        r = Rr[b["recipe"]]
        if r["id"] in ENDOWMENT_PRICED: continue
        va = sum(o["quantity"] * P[o["good"]] for o in r["outputs"]) - sum(o["quantity"] * P[o["good"]] for o in r["inputs"])
        profit = b["batches"] * (va - r["conversionCostFarthings"]) - b["wages"] * 960
        b["cost"] = max(300, int(round(profit * 12 / FIRM_ROI / 960, -1)))
    buildings = [b for b in buildings if b["id"] not in bid]
    for b in BUILDINGS:
        rec = {"id": b["id"], "name": b["name"], "recipe": b["recipe"], "buildCostFarthings": b["cost"] * 960,
               "wagesPerMonthFarthings": b["wages"] * 960, "batchesPerMonth": b["batches"], "calibration": "placeholder-phase0"}  # BUILD_CAL
        if "res" in b: rec["requiresResource"] = b["res"]
        rec["plotKinds"] = b["plots"]
        buildings.append(rec)

    tech["types"] = [t for t in tech["types"] if t["buildingType"] not in bid]
    for b in BUILDINGS:
        tech["types"].append({"buildingType": b["id"], "diffusionRate": 0.3, "labourShareOfRunningCost": 0.5,
                              "calibration": "placeholder-judgement: one base method until research adds the trade's methods",
                              "methods": [{"id": b["id"] + "_1770", "name": b["name"], "base": True, "kind": "rebuild",
                                           "fromYear": 1700, "initialShare": 1, "calibration": "placeholder-phase0"}]})

    # cities
    cities = [c for c in cities if c["id"] not in cid]
    at = next(i for i, c in enumerate(cities) if c["id"] == "newcastle") + 1
    for nc in reversed(NEW_CITIES):
        base = next(c for c in cities if c["id"] == "manchester")
        c = {"id": nc["id"], "name": nc["name"], "population1770": nc["population1770"],
             "annualPopulationGrowth": nc["annualPopulationGrowth"], "markets": [], "endowments": [], "industries": [],
             "calibration": "placeholder-phase0", "notes": nc["notes"], "mapX": nc["mapX"], "mapY": nc["mapY"],
             "plots": nc["plots"]}
        for m in base["markets"]:
            if m["good"] in ("raw_cotton", "cotton_yarn"): continue
            c["markets"].append({"good": m["good"], "initialStock": 0, "targetStock": 0})
        cities.insert(at, c)
    pop = {c["id"]: c["population1770"] for c in cities}
    gmap = {g["id"]: g for g in goods}
    for c in cities:
        own = c["id"]
        # markets for new goods
        want = set(gid) if own in HOME else set(OVERSEAS_MARKETS.get(own, []))
        c["markets"] = [m for m in c["markets"] if m["good"] not in gid]
        have = {m["good"] for m in c["markets"]}
        for g in [x["id"] for x in GOODS]:
            if g in want and g not in have:
                c["markets"].append({"good": g, "initialStock": 0, "targetStock": 0})
        # targets for new towns' old goods and every new good: two months of household demand (min 10)
        for m in c["markets"]:
            if own in cid or m["good"] in gid:
                v = max(10, round(2 * gmap[m["good"]]["householdDemandPer1000PerMonth"] * pop[own] / 1000))
                if c.get("abroad") or own in OVERSEAS_MARKETS: v = max(v, 50)
                m["initialStock"] = m["targetStock"] = v
            if m["good"] == "soda": m.pop("industrialDemandPerMonth", None)
        c["industries"] = [i for i in c["industries"] if i["recipe"] not in rid]
        c["endowments"] = [e for e in c["endowments"] if e["good"] not in gid and not (own in OVERSEAS_DYES and e["good"] == "dyestuff")]
        for g, q, el, sd in NEW_TOWN_STAPLES.get(own, []):
            c["endowments"] = [e for e in c["endowments"] if e["good"] != g]
            c["endowments"].append({"good": g, "baseOutputPerMonth": q, "supplyElasticity": el, "annualShockSd": sd})
        if own in OVERSEAS_DYES:
            c["endowments"].append({"good": "dyestuff", "baseOutputPerMonth": OVERSEAS_DYES[own], "supplyElasticity": 0.5, "annualShockSd": 0.1})

    # Overseas cloth makers shrink with overseas grey-cloth demand (households there also buy 0.5 yard a head printed,
    # mostly their own). Gate run 8: with their 1770 output kept, abroad was glutted, British cloth exports fell and the
    # Manchester cotton house ended at a quarter of its main-branch wealth (the top-house share rose to 47%).
    cut = cc["householdDemandPer1000PerMonth"] / (cc["householdDemandPer1000PerMonth"] + per1000(pc["perHead"]))
    for c in cities:
        if c["id"] in HOME or c["id"] in cid: continue
        for e in c["endowments"]:
            if e["good"] == "cotton_cloth": e["baseOutputPerMonth"] = round(e["baseOutputPerMonth"] * cut)
        for i in c["industries"]:
            if i["recipe"] in ("weave_cloth", "spin_yarn"): i["batchesPerMonth"] = round(i["batchesPerMonth"] * cut)
    for c in cities:
        for g in OVERSEAS_MARKETS.get(c["id"], ()):
            if g not in crate: continue
            q = round(OVERSEAS_LOCAL * town_rate(g, c["id"]) * c["population1770"] / 1000)
            c["endowments"].append({"good": g, "baseOutputPerMonth": q, "supplyElasticity": 0.6, "annualShockSd": 0.1})
    # background works: batches from Britain's household demand for their output
    R = {r["id"]: r for r in recipes}
    by_output = {r["outputs"][0][0]: r for r in RECIPES}
    def hh(good, town=None):
        # Britain's makers also supply the overseas markets that buy the good (exports: about a third of woollens).
        return sum(town_rate(good, c["id"]) * c["population1770"] / 1000 * (1 if c["id"] in HOME else 1 - OVERSEAS_LOCAL)
                   for c in cities
                   if (c["id"] in HOME or good in OVERSEAS_MARKETS.get(c["id"], ())) and (town is None or c["id"] == town))
    ind = {t: {} for t in HOME}
    for good, towns in MAKERS.items():
        r = by_output[good]; per = r["outputs"][0][1]
        for t, share in towns.items():
            ind[t][r["id"]] = max(1, round(share * hh(good) / per))
    for t in HOME:
        ind[t]["brew_beer"] = max(1, round(BREW_COVER * hh("beer", t) / 50))
    prints = sum(ind[t].get("print_calico", 0) for t in HOME)
    for t, share in ACID.items():
        ind[t]["make_vitriol"] = max(1, round(share * prints))
    city = {c["id"]: c for c in cities}
    # kelp alkali sized to what the soap and glass works use (was 100 t a month for a placeholder household demand)
    for t, n in (("liverpool", 10), ("newcastle", 8)):
        for i in city[t]["industries"]:
            if i["recipe"] == "make_soda_kelp": i["batchesPerMonth"] = n
    # Local utilities (not tradable) in the new towns, scaled from Manchester's by population (gate run 2: Leeds and the
    # Potteries had electricity and telephone markets with no supply, so prices sat at the ceiling).
    man = city["manchester"]
    for t in cid:
        for i in man["industries"]:
            r = R[i["recipe"]]
            if any(not gmap[o["good"]].get("tradable", True) for o in r["outputs"]):
                ind[t][i["recipe"]] = max(1, round(i["batchesPerMonth"] * city[t]["population1770"] / man["population1770"]))
    for t in HOME:
        for r, n in ind[t].items():
            city[t]["industries"].append({"recipe": r, "batchesPerMonth": n})
    # inputs the background works need, by town
    need = {}
    for t in HOME:
        for i in city[t]["industries"]:
            for g, q in [(x["good"], x["quantity"]) for x in R[i["recipe"]]["inputs"]]:
                need[(t, g)] = need.get((t, g), 0) + q * i["batchesPerMonth"]
    for good, towns in ENDOW.items():
        total = hh(good) + sum(v for (t, g), v in need.items() if g == good)
        for t, (mode, f) in towns.items():
            own_need = hh(good, t) + need.get((t, good), 0)
            q = round(f * (own_need if mode == "own" else total))
            el, sd = SHOCK[good]
            city[t]["endowments"].append({"good": good, "baseOutputPerMonth": q, "supplyElasticity": el, "annualShockSd": sd})

    # class demand (ADR-034): cross-section multipliers by class from income ratios a head (middling 3x, upper 15x the
    # labouring, placeholder-recall from Massie/Colquhoun via Lindert & Williamson) raised to half the time-series eta
    # (Engel curves flatten at the top), then scaled so the 1770 national mix gives the per-head figure.
    shares = next(s for s in classes["shares"] if s["city"] == "default")["points"][0]["values"]
    demand = [d for d in classes.get("demand", []) if d["good"] not in gid]
    for g in GOODS:
        if g["perHead"] is None: continue
        eta = g["eta"]; m = [1.0, 3.0 ** (eta / 2), 15.0 ** (eta / 2)]
        a1 = per1000(g["perHead"]) / sum(s * x for s, x in zip(shares, m))
        demand.append({"good": g["id"], "calibration": g["cal"] + "; class multipliers placeholder-judgement (income a head "
                       "middling 3x, upper 15x labouring, to the power eta/2)",
                       "classes": [{"class": k, "per1000PerMonth": round(a1 * x, 3), "incomeElasticity": eta}
                                   for k, x in zip(["labouring", "middling", "upper"], m)]})
    classes["demand"] = demand

    # Markets: a British town trades a good only where households buy it or works make or use it (thin markets with
    # nothing flowing through them made phantom price gaps that bankrupted the trading bots in gate run 1). Target stock
    # = two months of the flow through the market (households + works' use + output), at least 20.
    for c in cities:
        own = c["id"]
        if own not in HOME: continue
        flow = {}
        for m in c["markets"]:
            flow[m["good"]] = town_rate(m["good"], own) * c["population1770"] / 1000
        for e in c["endowments"]: flow[e["good"]] = flow.get(e["good"], 0) + e["baseOutputPerMonth"]
        for i in c["industries"]:
            r = R[i["recipe"]]
            for x in r["inputs"] + r["outputs"]: flow[x["good"]] = flow.get(x["good"], 0) + x["quantity"] * i["batchesPerMonth"]
        keep = []
        for m in c["markets"]:
            touched = m["good"] in gid or own in cid
            if touched and flow.get(m["good"], 0) <= 0 and not (own in ENDOW_MARKET_TOWNS.get(m["good"], ())): continue
            if touched:
                m["initialStock"] = m["targetStock"] = max(20, round(2 * flow.get(m["good"], 0)))
            keep.append(m)
        c["markets"] = keep

    # Supply trends: household demand grows with population x income^eta (ADR-034), background supply only with
    # population (GrowthFactor). Without a trend every new good drifts into shortage. Real incomes rose ~2.6x 1770-1913
    # (wages.json national index; classes.json middling 2.8, upper 2.0), so per-head use grows eta x ln(2.6)/143 a year.
    # Inputs follow the good they go into. placeholder-phase0; firms' new works add to it.
    INC = math.log(2.6) / 143
    eta = {g["id"]: g.get("eta", 0) for g in GOODS}
    follows = {"raw_wool": "woollen_cloth", "barley": "beer", "hops": "beer", "tallow": "soap", "sulphuric_acid": "printed_cloth"}
    makers = {}
    for c in cities:
        for e in c["endowments"]:
            if e["good"] in gid: makers.setdefault(e["good"], set()).add(c["id"])
        for i in c["industries"]:
            o = R[i["recipe"]]["outputs"][0]["good"]
            if o in gid: makers.setdefault(o, set()).add(c["id"])
    for g in goods:
        if g["id"] not in gid or g["id"] not in makers: continue
        # + 0.3%/yr: technique and scale (no methods yet for these trades) so real prices drift down as they did
        # (gate run 3: without it soap, glass and woollens ended 1.4-1.8x base and works earned 100-200%).
        rate = eta[follows.get(g["id"], g["id"])] * INC + (0.003 if g["id"] not in ("raw_wool", "barley", "hops", "tallow", "meat", "salt") else 0.0015)
        if rate <= 0: continue
        g["trends"] = [{"id": g["id"] + "_per_head", "name": "Rising incomes", "kind": "supply", "startYear": 1771,
                        "endYear": 1913, "meanAnnualGrowth": round(rate, 4), "annualSd": 0.01, "announcedYear": 1770,
                        "cities": sorted(makers[g["id"]]), "calibration": "placeholder-phase0",
                        "notes": "Matches the per-head demand growth of class-income demand (tools/goods/wave1.py)."}]
    # Printed calico shares grey calico's fashion trend (cotton_cloth demand trend calico_fashion, 2%/yr 1770-1850):
    # its households' 0.5 yard a head came out of grey cloth, and without the trend that slice grew at ~0.9%/yr against
    # grey cloth's ~3%, so by 1830 Manchester's yarn and cloth stocks were 30-70% above main and the cotton house
    # stalled (gate run 8). Print and vitriol works' supply follows it.
    gg = {g["id"]: g for g in goods}
    for t in [t for t in gg["cotton_cloth"].get("trends", []) if t["kind"] == "demand"]:
        d = dict(t, id=t["id"] + "_printed", calibration="placeholder-phase0",
                 notes="Copy of cotton_cloth's " + t["id"] + " (tools/goods/wave1.py): printed calico is calico.")
        gg["printed_cloth"].setdefault("trends", []).append(d)
        for gid2 in ("printed_cloth", "sulphuric_acid"):
            if gid2 not in makers: continue
            sup = {k: v for k, v in d.items() if k != "cities"}
            sup.update(id=t["id"] + "_" + gid2 + "_makers", kind="supply", cities=sorted(makers[gid2]))
            gg[gid2].setdefault("trends", []).append(sup)
    towns_and_links(cities)
    for lst in (goods, recipes, cities):
        for r in lst: calib(r)
    for n, o in (("goods", goods), ("recipes", recipes), ("buildings", buildings), ("cities", cities), ("technologies", tech), ("classes", classes)):
        dump(n, o)
    if "--report" in sys.argv: report(goods, recipes, buildings, cities, town_rate)

# Links for the new towns: (from, to, eras, telegraphYear). Opening years are the standard canal and railway
# chronology (placeholder-phase0, literature recall); capacities copy comparable links in links.json.
RAIL_NOTE = "Placeholder: more tracks; capacities scale the opening line's like the other links."
NEW_LINKS = [
    ("leeds", "manchester", [(1770, "road", 43, 2, 300, "Pennine turnpikes"),
                             (1804, "canal", 60, 4, 6000, "Rochdale canal with the Calder and Hebble"),
                             (1841, "rail", 50, 1, 20000, "Manchester and Leeds Railway"),
                             (1880, "rail", 43, 1, 60000, RAIL_NOTE)], 1850),
    ("leeds", "sheffield", [(1770, "road", 33, 2, 300, "Turnpike"),
                            (1840, "rail", 38, 1, 20000, "North Midland Railway via Normanton"),
                            (1870, "rail", 36, 1, 60000, RAIL_NOTE)], 1850),
    ("leeds", "liverpool", [(1770, "road", 75, 3, 300, "Turnpike over the Pennines"),
                            (1816, "canal", 127, 7, 8000, "Leeds and Liverpool canal, finished 1816"),
                            (1841, "rail", 85, 1, 20000, "Via Manchester"),
                            (1880, "rail", 80, 1, 60000, RAIL_NOTE)], 1850),
    ("leeds", "london", [(1770, "coastal_sea", 380, 18, 15000, "Aire and Calder Navigation to Hull, then coastal shipping to London"),
                         (1840, "rail", 205, 1, 20000, "North Midland and London and Birmingham"),
                         (1870, "rail", 186, 1, 60000, "Great Northern main line (1852) and Midland. " + RAIL_NOTE)], 1848),
    ("leeds", "newcastle", [(1770, "road", 95, 4, 300, "Great North Road"),
                            (1844, "rail", 105, 1, 20000, "York and Newcastle"),
                            (1880, "rail", 95, 1, 60000, RAIL_NOTE)], 1850),
    ("leeds", "hamburg", [(1770, "ocean", 560, 12, 6000, "Aire and Calder to Hull, then the North Sea: the West Riding's cloth export route")], 1870),
    ("leeds", "birmingham", [(1770, "road", 115, 4, 300, "Turnpikes via Sheffield and Derby"),
                             (1840, "rail", 120, 1, 20000, "North Midland and Birmingham and Derby"),
                             (1880, "rail", 115, 1, 60000, RAIL_NOTE)], 1850),
    ("potteries", "manchester", [(1770, "road", 38, 2, 300, "Turnpike"),
                                 (1777, "canal", 55, 4, 8000, "Trent and Mersey canal, finished 1777"),
                                 (1848, "rail", 40, 1, 20000, "North Staffordshire Railway"),
                                 (1880, "rail", 40, 1, 60000, RAIL_NOTE)], 1850),
    ("potteries", "birmingham", [(1770, "road", 45, 2, 300, "Turnpike"),
                                 (1777, "canal", 60, 4, 8000, "Trent and Mersey with the Staffs and Worcs canal"),
                                 (1848, "rail", 50, 1, 20000, "North Staffordshire and Grand Junction"),
                                 (1880, "rail", 50, 1, 60000, RAIL_NOTE)], 1850),
    ("potteries", "liverpool", [(1770, "road", 60, 3, 300, "Turnpike; Wedgwood's crates went by packhorse and the Weaver"),
                                (1777, "canal", 70, 5, 8000, "Trent and Mersey to Runcorn and the Mersey"),
                                (1848, "rail", 55, 1, 20000, "North Staffordshire and Grand Junction"),
                                (1880, "rail", 55, 1, 60000, RAIL_NOTE)], 1850),
    ("potteries", "london", [(1770, "road", 150, 5, 300, "Fly waggons"),
                             (1790, "canal", 190, 9, 6000, "Trent and Mersey, Coventry and Oxford canals to the Thames (1790)"),
                             (1848, "rail", 150, 1, 20000, "North Staffordshire and London and North Western"),
                             (1880, "rail", 150, 1, 60000, RAIL_NOTE)], 1850),
]
WAGE_PROXY = {"leeds": ("manchester", "no own series: Lancashire factory proxy for West Riding textiles (placeholder)"),
              "potteries": ("birmingham", "no own series: Birmingham labourer proxy for north Staffordshire (placeholder)")}
EDITIONS = [1815, 1835, 1848, 1871, 1895]

def towns_and_links(cities):
    import yaml
    links = load("links"); towns = load("towns"); wages = load("wages")
    new = {c["id"] for c in NEW_CITIES}
    links = [l for l in links if l["from"] not in new and l["to"] not in new]
    for a, b, eras, tel in NEW_LINKS:
        links.append({"from": a, "to": b, "eras": [{"fromYear": y, "mode": m, "miles": mi, "lagDays": lag,
                      "capacityTonnesPerMonth": cap, "notes": n, **({"lossRate": 0.01} if m == "ocean" else {})}
                               for y, m, mi, lag, cap, n in eras],
                      "calibration": "placeholder-phase0",
                      "notes": "Goods catalogue wave 1 (tools/goods/wave1.py): opening years from the standard canal and railway "
                               "chronology (literature recall); miles, lags and capacities copy comparable links.",
                      "telegraphYear": tel})
    dump("links", links)
    towns["towns"] = [t for t in towns["towns"] if t["city"] not in new]
    pop = {c["id"]: c["population1770"] for c in cities}
    for c in NEW_CITIES:
        d = yaml.safe_load((ROOT / "data" / "history" / "series" / f"city_population_{c['id']}.yaml").read_text())
        seen, census = set(), [{"year": 1770, "population": pop[c["id"]]}]
        for o in d["observations"]:
            if o["year"] > 1770 and o["year"] not in seen and o["year"] % 10 == 1:
                seen.add(o["year"]); census.append({"year": o["year"], "population": int(o["value"])})
        def at(y):
            for p, q in zip(census, census[1:]):
                if p["year"] <= y <= q["year"]:
                    return round(p["population"] + (q["population"] - p["population"]) * (y - p["year"]) / (q["year"] - p["year"]), -2)
        towns["towns"].append({"city": c["id"], "source": f"city_population_{c['id']}", "census": census,
                               "base": [dict(x) for x in census],
                               "stages": [{"edition": e, "population": int(at(e))} for e in EDITIONS],
                               "growthPlots": []})
    dump("towns", towns)
    wages["towns"] = [w for w in wages["towns"] if w["city"] not in new]
    for t, (proxy, note) in WAGE_PROXY.items():
        w = json.loads(json.dumps(next(x for x in wages["towns"] if x["city"] == proxy)))
        w["city"] = t  # note: see WAGE_PROXY
        wages["towns"].append(w)
    dump("wages", wages)
    ai_focus()

# AI houses take up the new trades of their own sector and town (ADR-035 next step, "focus by sector"). Hands-off
# gate runs 5-7: no house entered any wave-1 trade, and the unfocused houses (Tavener, Ellerby) took the new rents.
# Historical fits (literature recall): Lancashire cotton masters moved into calico printing (Peels of Bury); Tyneside
# coal owners ran the glasshouses and salt pans on their own coal, and their estates grazed cattle and sheep.
AI_FOCUS_ADD = {"ai_halden": ["print_works"],
                "ai_garside": ["print_works"],
                "ai_ashworth": ["glassworks", "salt_works", "grazing_farm", "sheep_walk"]}

# ADR-036: every works type sits in one industry (experience tiers). Wave-1 types join the nearest existing trade.
INDUSTRY_OF = {"sheep_walk": "agriculture", "grazing_farm": "agriculture", "barley_farm": "agriculture",
               "hop_garden": "agriculture", "brewery": "agriculture",
               "woollen_mill": "textiles", "print_works": "textiles",
               "salt_works": "chemicals", "vitriol_works": "chemicals", "soap_works": "chemicals",
               "glassworks": "chemicals", "pottery": "chemicals"}

def industries():
    dy = load("dynasty")
    for ind in dy["industries"]:
        for b, i in INDUSTRY_OF.items():
            if ind["id"] == i and b not in ind["buildingTypes"]: ind["buildingTypes"].append(b)
    dump("dynasty", dy)

def ai_focus():
    industries()
    sc = load("scenario")
    for f in sc["aiFirms"]:
        add = [b for b in AI_FOCUS_ADD.get(f["id"], []) if b not in f.get("focus", [])]
        if add: f["focus"] = f.get("focus", []) + add
    dump("scenario", sc)

def report(goods, recipes, buildings, cities, town_rate):
    P = {g["id"]: g["basePriceFarthings"] for g in goods}; R = {r["id"]: r for r in recipes}
    print("works at base prices:")
    for b in buildings:
        if b["id"] not in {x["id"] for x in BUILDINGS}: continue
        r = R[b["recipe"]]; n = b["batchesPerMonth"]
        rev = n * sum(o["quantity"] * P[o["good"]] for o in r["outputs"]); inp = n * sum(o["quantity"] * P[o["good"]] for o in r["inputs"])
        prof = rev - inp - n * r["conversionCostFarthings"] - b["wagesPerMonthFarthings"]
        print(f"  {b['id']:14} rev {rev/960:7.0f} inputs {inp/960:6.0f} profit/mo {prof/960:6.0f}  ROI {12*prof/b['buildCostFarthings']:5.0%}")
    sup = {g: 0 for g in P}; dem = {g: 0 for g in P}; use = {g: 0 for g in P}
    rate = {g["id"]: g["householdDemandPer1000PerMonth"] for g in goods}
    for c in cities:
        if c["id"] not in HOME:
            for m in c["markets"]:
                if m["good"] in {x["id"] for x in GOODS}: dem[m["good"]] += town_rate(m["good"], c["id"]) * c["population1770"] / 1000
            continue
        for e in c["endowments"]: sup[e["good"]] += e["baseOutputPerMonth"]
        for i in c["industries"]:
            r = R[i["recipe"]]
            for o in r["outputs"]: sup[o["good"]] += o["quantity"] * i["batchesPerMonth"]
            for o in r["inputs"]: use[o["good"]] += o["quantity"] * i["batchesPerMonth"]
        for m in c["markets"]: dem[m["good"]] += town_rate(m["good"], c["id"]) * c["population1770"] / 1000
    print("Britain 1770, a month: supply vs household + industrial use")
    for g in [x["id"] for x in GOODS] + ["soda", "dyestuff", "coal", "cotton_cloth"]:
        print(f"  {g:15} supply {sup[g]:9.0f}  households {dem[g]:9.0f}  works {use[g]:8.0f}  ratio {sup[g]/max(1,dem[g]+use[g]):.2f}")

if __name__ == "__main__":
    if "--in-place" not in sys.argv:
        import shutil
        if "--out" not in sys.argv: sys.exit("usage: wave1.py --out DIR [--report] | --in-place [--report]")
        out = pathlib.Path(sys.argv[sys.argv.index("--out") + 1])
        if out.exists(): shutil.rmtree(out)
        shutil.copytree(G, out)
        G = out
    main()
