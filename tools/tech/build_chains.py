#!/usr/bin/env python3
"""Adds the Era I-IV metal chains (ADR-018) to data/game: goods, recipes, works types, town markets and background industry.

Idempotent: records with the ids below are replaced, everything else is left alone. The methods of the new works types
are in tools/tech/build_methods.py. Rerun both, then check hands-off output with tools/tech/chain_report.py.

Scale: the game's iron economy runs at about 1/6 of the UK's (Birmingham smelts 450 t/month in 1770, against ~32 kt/yr
UK pig iron). Values are literature recall unless a data/history id is named; calibration strings say which.
Usage: python3 tools/tech/build_chains.py
"""
import json
import pathlib

ROOT = pathlib.Path(__file__).resolve().parents[2]
GAME = ROOT / "data" / "game"
BRITISH = ["london", "manchester", "birmingham", "liverpool", "sheffield", "newcastle"]
POP = {}
PH = "placeholder-phase0"


def load(name):
    return json.loads((GAME / f"{name}.json").read_text(encoding="utf-8"))


def save(name, data):
    (GAME / f"{name}.json").write_text(json.dumps(data, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")


def upsert(rows, rec, key="id"):
    for i, r in enumerate(rows):
        if r[key] == rec[key]:
            rows[i] = rec
            return
    rows.append(rec)


# ---------------------------------------------------------------- goods
goods = [
    {"id": "bar_iron", "name": "Bar iron", "category": "intermediate", "unit": "ton", "weightKgPerUnit": 1016,
     "basePriceFarthings": 17280, "householdDemandPer1000PerMonth": 0.6, "demandElasticity": 0.6, "freightClass": "bulk",
     "calibration": "historical:uk_iron_and_metal_prices_1770_1800 bar_iron_russian_in_bond (13-20 GBP/t 1782-1800; English puddled bar 14-18 GBP, Hyde 1977)",
     "notes": "Wrought iron in bars, rods and plates. Final demand stands for smiths, nailers, builders, millwrights, later railways and shipyards (placeholder-phase0: 0.6 t per 1,000 people a month, with export demand abroad; about two-thirds of British use in 1770 was Baltic iron, Hyde 1977).",
     "trends": [
         {"id": "iron_age", "name": "Iron rails, bridges, ships and exports", "kind": "demand", "startYear": 1785, "endYear": 1872,
          "meanAnnualGrowth": 0.025, "annualSd": 0.02, "announcedYear": 1784, "cities": BRITISH, "calibration": PH,
          "notes": "Placeholder: lets British wrought-iron use grow faster than the towns (UK puddled iron ~3 Mt by the early 1870s, literature recall, Mitchell). Playtest to fit."},
         {"id": "steel_for_iron", "name": "Steel takes over rails, plates and girders", "kind": "demand", "startYear": 1876, "endYear": 1913,
          "meanAnnualGrowth": -0.04, "annualSd": 0.02, "announcedYear": 1875, "cities": BRITISH, "calibration": PH,
          "notes": "Placeholder: wrought iron's absolute decline after the mid-1870s (literature recall)."},
     ]},
    {"id": "steel", "name": "Steel", "category": "intermediate", "unit": "ton", "weightKgPerUnit": 1016,
     "basePriceFarthings": 38400, "householdDemandPer1000PerMonth": 0.04, "demandElasticity": 1.2, "freightClass": "bulk",
     "calibration": "historical:technologies.yaml#bessemer_converter (Burn 1940; Hyde 1977: steel fell from ~50 GBP/t to ~7 GBP/t by 1875); 40 GBP is the blister/crucible mix, placeholder-phase0",
     "notes": "Blister and crucible steel for edge tools, files, springs and cutlery; after 1856 bulk steel for rails, ships and plate. Final demand at 1770 is placeholder-phase0: ~2 kt/yr UK (Sheffield made 3-5 kt in 1800, register crucible_cast_steel).",
     "trends": [
         {"id": "edge_tools", "name": "Sheffield steel for tools and export", "kind": "demand", "startYear": 1775, "endYear": 1855,
          "meanAnnualGrowth": 0.025, "annualSd": 0.02, "announcedYear": 1771, "cities": BRITISH, "calibration": PH,
          "notes": "Placeholder: UK crucible and blister steel ~40-50 kt by 1850 (register crucible_cast_steel diffusion)."},
         {"id": "rails_ships_plate", "name": "Steel rails, ships and plate", "kind": "demand", "startYear": 1858, "endYear": 1913,
          "meanAnnualGrowth": 0.04, "annualSd": 0.03, "announcedYear": 1857, "cities": BRITISH, "calibration": PH,
          "notes": "Placeholder on top of the price response: UK steel 0.24 Mt 1870, 1.3 Mt 1880, 4.9 Mt 1900, 7.66 Mt 1913 (uk_output_benchmarks_1770_1913)."},
     ]},
    {"id": "machinery", "name": "Machinery", "category": "capital", "unit": "ton", "weightKgPerUnit": 1016,
     "basePriceFarthings": 38400, "householdDemandPer1000PerMonth": 0.05, "demandElasticity": 1.0, "freightClass": "merchandise",
     "calibration": PH,
     "notes": "Engines, millwork, machine tools and locomotives, by weight. Final demand stands for mill-builders, collieries, railways and export houses. Price and 1770 volume are placeholder-phase0 (no series yet).",
     "trends": [
         {"id": "mechanisation", "name": "Steam power and machine-making spread", "kind": "demand", "startYear": 1780, "endYear": 1913,
          "meanAnnualGrowth": 0.03, "annualSd": 0.02, "announcedYear": 1776, "cities": BRITISH, "calibration": PH,
          "notes": "Placeholder until a mechanical-engineering output series exists."},
     ]},
]

# ---------------------------------------------------------------- recipes (per batch)
recipes = [
    {"id": "refine_bar_iron", "name": "Bar iron (potting and stamping)", "inputs": [{"good": "pig_iron", "quantity": 15}, {"good": "coal", "quantity": 35}],
     "outputs": [{"good": "bar_iron", "quantity": 10}], "conversionCostFarthings": 29000,
     "calibration": "historical:technologies.yaml#potting_and_stamping (1.45 t pig, 3.5 t coal per t bar)",
     "notes": "Batch of 10 t. Conversion set so a works earns ~25%/yr where background forges just break even (placeholder-judgement)."},
    {"id": "refine_bar_iron_charcoal", "name": "Bar iron (charcoal finery)", "inputs": [{"good": "pig_iron", "quantity": 14}],
     "outputs": [{"good": "bar_iron", "quantity": 10}], "conversionCostFarthings": 29000,
     "calibration": "historical:technologies.yaml#charcoal_finery_chafery (1.35 t pig, 2.4 t charcoal per t bar)",
     "notes": "Charcoal is not a good in the game: its cost is in the method's otherCostFactor."},
    {"id": "refine_bar_iron_puddled", "name": "Bar iron (puddling and rolling)", "inputs": [{"good": "pig_iron", "quantity": 14}, {"good": "coal", "quantity": 25}],
     "outputs": [{"good": "bar_iron", "quantity": 10}], "conversionCostFarthings": 29000,
     "calibration": "historical:technologies.yaml#puddling_and_rolling (1.35 t pig, 2.5 t coal per t bar)", "notes": "13.5 t pig rounds to 14."},
    {"id": "refine_bar_iron_wet", "name": "Bar iron (wet puddling)", "inputs": [{"good": "pig_iron", "quantity": 11}, {"good": "coal", "quantity": 20}],
     "outputs": [{"good": "bar_iron", "quantity": 10}], "conversionCostFarthings": 29000,
     "calibration": "historical:technologies.yaml#wet_puddling_pig_boiling (1.12 t pig, 2.0 t coal per t bar)", "notes": ""},
    {"id": "make_steel", "name": "Steel (cementation and crucible)", "inputs": [{"good": "bar_iron", "quantity": 5}, {"good": "coal", "quantity": 15}],
     "outputs": [{"good": "steel", "quantity": 5}], "conversionCostFarthings": 29000,
     "calibration": "historical:technologies.yaml#crucible_cast_steel (1.05 t bar iron, 3 t coke per t)",
     "notes": "Batch of 5 t. Coke is counted as coal."},
    {"id": "make_steel_bessemer", "name": "Steel (Bessemer converter)", "inputs": [{"good": "pig_iron", "quantity": 6}, {"good": "coal", "quantity": 2}],
     "outputs": [{"good": "steel", "quantity": 5}], "conversionCostFarthings": 29000,
     "calibration": "historical:technologies.yaml#bessemer_converter (1.18 t pig, 0.4 t coal per t)", "notes": ""},
    {"id": "make_steel_open_hearth", "name": "Steel (open hearth)", "inputs": [{"good": "pig_iron", "quantity": 5}, {"good": "coal", "quantity": 4}],
     "outputs": [{"good": "steel", "quantity": 5}], "conversionCostFarthings": 29000,
     "calibration": "historical:technologies.yaml#siemens_martin_open_hearth (register: 1.18 t pig, 0.4 t coal)",
     "notes": "Placeholder-judgement: the open hearth melted scrap with pig, so less pig per ton, and fired regenerative gas producers, so more coal than the register's Bessemer-like figures. Scrap is not a good."},
    {"id": "build_machinery", "name": "Machinery (millwrights)", "inputs": [{"good": "pig_iron", "quantity": 3}, {"good": "bar_iron", "quantity": 2}, {"good": "coal", "quantity": 8}],
     "outputs": [{"good": "machinery", "quantity": 4}], "conversionCostFarthings": 48000, "calibration": PH,
     "notes": "Batch of 4 t: castings from pig iron, forgings from bar iron. Placeholder-judgement."},
    {"id": "build_machinery_steel", "name": "Machinery (steel, machine-made parts)", "inputs": [{"good": "pig_iron", "quantity": 3}, {"good": "steel", "quantity": 2}, {"good": "coal", "quantity": 6}],
     "outputs": [{"good": "machinery", "quantity": 4}], "conversionCostFarthings": 48000, "calibration": PH,
     "notes": "Steel forgings replace wrought iron. Placeholder-judgement."},
]

# ---------------------------------------------------------------- works types (type figures = 1770 national average, ADR-012)
buildings = [
    {"id": "iron_forge", "name": "Iron forge", "recipe": "refine_bar_iron", "buildCostFarthings": 2400000, "wagesPerMonthFarthings": 20000,
     "batchesPerMonth": 4, "plotKinds": ["riverside", "wharf", "field"],
     "calibration": "historical:technologies.yaml#potting_and_stamping (~500 t/yr, ~2,500 GBP; 48 labour hours per t -> ~8 forgemen)"},
    {"id": "steelworks", "name": "Steelworks", "recipe": "make_steel", "buildCostFarthings": 1920000, "wagesPerMonthFarthings": 65000,
     "batchesPerMonth": 6, "plotKinds": ["riverside", "town", "wharf"],
     "calibration": "historical:technologies.yaml#crucible_cast_steel (cementation furnace + 12-hole crucible shop, ~2,000 GBP; 120 labour hours per t)"},
    {"id": "engineering_works", "name": "Engineering works", "recipe": "build_machinery", "buildCostFarthings": 1440000, "wagesPerMonthFarthings": 30000,
     "batchesPerMonth": 3, "plotKinds": ["town", "wharf", "riverside"], "calibration": PH},
]

# ---------------------------------------------------------------- towns
# Markets: (good, months of 1770 local final demand held as the target stock). Industries: background batches per month in 1770.
ALL = BRITISH + ["us_south", "new_york", "hamburg", "bombay", "canton"]
MARKETS = {  # goods with final demand need a market in every town (export demand abroad)
    "bar_iron": ALL,
    "steel": ALL,
    "machinery": ALL,
    "pig_iron": ["manchester", "london", "newcastle"],
    "iron_ore": ["newcastle"],  # engineering inputs (Birmingham and Sheffield already trade pig iron)
}
DEMAND = {g["id"]: g["householdDemandPer1000PerMonth"] for g in goods}
DEMAND["pig_iron"] = DEMAND["iron_ore"] = 0
INDUSTRIES = {
    "birmingham": [("refine_bar_iron", 18), ("build_machinery", 4), ("make_steel", 1)],
    "sheffield": [("make_steel", 6)],
    "newcastle": [("smelt_pig_iron", 60), ("make_steel", 1)],
    "manchester": [("build_machinery", 3)],
    "london": [("build_machinery", 4)],
}
# 1770 Birmingham smelting, ore and coal raised so forge pig comes on top of the castings that hardware and cutlery take
# (UK pig ~32 kt in 1770 went about two-thirds to the forges, Hyde 1977; the game's hardware and cutlery already used it all).
INDUSTRY_SCALE = {("birmingham", "smelt_pig_iron"): 650}
ENDOWMENT_SCALE = {("birmingham", "iron_ore"): 1650, ("birmingham", "coal"): 4200}
ENDOWMENTS = {
    "hamburg": [{"good": "bar_iron", "baseOutputPerMonth": 450, "supplyElasticity": 0.5, "annualShockSd": 0.1}],
    # Cleveland ironstone (Middlesbrough, from 1850): small before, then the trend below.
    "newcastle": [{"good": "iron_ore", "baseOutputPerMonth": 180, "supplyElasticity": 0.5, "annualShockSd": 0.1}],
}


# Supply-side growth of the iron districts that the game's towns stand for (Black Country, Shropshire, South Wales,
# Scotland, Cleveland). Rates are the residual of uk_output_benchmarks_1770_1913 pig iron (68 kt 1788, 0.68 Mt 1830,
# 2.25 Mt 1850, 5.96 Mt 1870, 10.26 Mt 1913) after Birmingham's town growth and the blast-furnace technique (ADR-012).
def district(prefix, name, good, cities, periods, note):
    return [{"id": f"{prefix}_{i + 1}", "name": name, "kind": "supply", "startYear": a, "endYear": b, "meanAnnualGrowth": r,
             "annualSd": 0.02, "announcedYear": a - 1, "cities": cities,
             "calibration": "residual-ADR-018 of uk_output_benchmarks_1770_1913 pig_iron_output_million_long_tons at 1/6 scale",
             "notes": note} for i, (a, b, r) in enumerate(periods)]


IRON_PERIODS = [(1775, 1830, 0.03), (1831, 1870, 0.015), (1871, 1913, -0.015)]
EXTRA_TRENDS = {
    "pig_iron": district("ironmasters", "New furnaces in the iron districts", "pig_iron", ["birmingham"], IRON_PERIODS,
                         "Blast-furnace capacity beyond town growth and technique (ADR-018)."),
    "iron_ore": district("ironstone_districts", "Ironstone and blackband seams opened", "iron_ore", ["birmingham"], IRON_PERIODS,
                         "Ore for the furnaces above: 3 t per t of pig."),
    "coal": district("furnace_coal", "Coal for the iron districts", "coal", ["birmingham"], IRON_PERIODS,
                     "Coal for smelting and puddling, so the iron trade does not starve the town's other coal users."),
    "bar_iron": district("forge_districts", "Forges and rolling mills multiply", "bar_iron", ["birmingham"],
                         [(1785, 1870, 0.03), (1871, 1913, -0.02)], "Placeholder-judgement: South Wales and Staffordshire forges (Hyde 1977)."),
    "steel": district("steel_towns", "Sheffield and the new steel towns", "steel", ["sheffield", "birmingham", "newcastle"],
                      [(1775, 1855, 0.018), (1856, 1880, 0.0), (1881, 1913, 0.095)], "Placeholder: UK steel ~45 kt 1850 (register), 1.3 Mt 1880, 7.66 Mt 1913 (benchmarks)."),
    "machinery": district("engineering_districts", "Engine-builders and machine-makers multiply", "machinery", ["birmingham", "manchester", "london"],
                          [(1780, 1913, 0.025)], "Placeholder-judgement."),
}


CLEVELAND = [(1851, 1875, 0.11)]
for good, name in (("pig_iron", "Cleveland furnaces (Middlesbrough)"), ("iron_ore", "Cleveland ironstone")):
    EXTRA_TRENDS[good] = EXTRA_TRENDS[good] + district(f"cleveland_{good}", name, good, ["newcastle"], CLEVELAND,
        "Placeholder: Cleveland made about a third of British pig iron by the early 1870s from nothing in 1850 (literature recall). Newcastle stands for Teesside.")


# ================================================================ ADR-019: chemicals, electricity, rubber, motor
def T1(id, name, kind, a, b, r, cities, note, sd=0.02):
    return {"id": id, "name": name, "kind": kind, "startYear": a, "endYear": b, "meanAnnualGrowth": r, "annualSd": sd,
            "announcedYear": a - 1, "cities": cities, "calibration": PH, "notes": note}


goods2 = [
    {"id": "soda", "name": "Soda ash", "category": "intermediate", "unit": "ton", "weightKgPerUnit": 1016,
     "basePriceFarthings": 14400, "householdDemandPer1000PerMonth": 0.12, "demandElasticity": 0.8, "freightClass": "bulk",
     "calibration": PH, "notes": "Alkali for soap, glass and bleaching. Kelp and barilla ash before Leblanc soda. Price and 1770 volume placeholder-phase0 (literature recall: UK Leblanc soda ~140 kt in the early 1850s).",
     "trends": [T1("soap_glass_bleach", "Soap, glass and bleachworks", "demand", 1780, 1913, 0.02, BRITISH, "Placeholder.")]},
    {"id": "electricity", "name": "Electricity", "category": "consumer", "unit": "MWh", "weightKgPerUnit": 0.001,
     "basePriceFarthings": 24000, "householdDemandPer1000PerMonth": 0.2, "demandElasticity": 1.2, "freightClass": "merchandise",
     "fromYear": 1882, "tradable": False, "overhangLossPerMonth": 0.5,
     "calibration": PH, "notes": "Public supply for light, traction and motors; sold where it is made (cannot be carried). 6d per Board of Trade unit in the 1880s-90s is literature recall (Hannah 1979). Current is not stored: half of any surplus over the target is lost each month (the schema's maximum).",
     "trends": [T1("electric_light_and_power", "Electric light, trams and motors", "demand", 1883, 1913, 0.1, BRITISH,
                   "Placeholder: public supply grew by an order of magnitude a decade after 1890 (literature recall, Hannah 1979).")]},
    {"id": "raw_rubber", "name": "Raw rubber", "category": "raw_material", "unit": "cwt", "weightKgPerUnit": 50.8,
     "basePriceFarthings": 14400, "householdDemandPer1000PerMonth": 0.05, "demandElasticity": 0.8, "freightClass": "merchandise",
     "fromYear": 1840, "calibration": PH,
     "notes": "Wild Para rubber from the Amazon. Final demand stands for waterproofs, hose, belting and tyres (Hancock's vulcanising patent 1843). Price ~15 GBP per cwt (about 2s 8d a lb) is literature recall; the 1910 spike is not modelled.",
     "trends": [T1("rubber_goods", "Vulcanised goods, then tyres", "demand", 1845, 1913, 0.04, BRITISH, "Placeholder.")]},
    {"id": "motor_car", "name": "Motor cars", "category": "consumer", "unit": "car", "weightKgPerUnit": 1000,
     "basePriceFarthings": 240000, "householdDemandPer1000PerMonth": 0.002, "demandElasticity": 1.5, "freightClass": "merchandise",
     "fromYear": 1896, "calibration": PH,
     "notes": "Cars and light vans. 250 GBP is placeholder (Saul 1962: most British cars 200-600 GBP before 1914); UK output ~34,000 in 1913 is literature recall (Saul 1962).",
     "trends": [T1("motoring", "Motoring catches on", "demand", 1897, 1913, 0.2, BRITISH, "Placeholder.", sd=0.04)]},
]

recipes2 = [
    {"id": "make_soda_kelp", "name": "Alkali (kelp and barilla)", "inputs": [{"good": "coal", "quantity": 2}],
     "outputs": [{"good": "soda", "quantity": 5}], "conversionCostFarthings": 30000, "calibration": PH,
     "notes": "Batch of 5 t. Kelp and barilla ash are not goods: their cost is in the conversion."},
    {"id": "make_soda_leblanc", "name": "Soda ash (Leblanc)", "inputs": [{"good": "coal", "quantity": 10}],
     "outputs": [{"good": "soda", "quantity": 5}], "conversionCostFarthings": 30000,
     "calibration": "historical:technologies.yaml#leblanc_soda (2 t coal per t soda ash)", "notes": "Salt, pyrites and limestone are in the method's otherCostFactor."},
    {"id": "make_soda_solvay", "name": "Soda ash (ammonia-soda)", "inputs": [{"good": "coal", "quantity": 5}],
     "outputs": [{"good": "soda", "quantity": 5}], "conversionCostFarthings": 30000,
     "calibration": "historical:technologies.yaml#solvay_ammonia_soda (1 t coal per t)", "notes": ""},
    {"id": "generate_electricity", "name": "Electricity (engines and dynamos)", "inputs": [{"good": "coal", "quantity": 11}],
     "outputs": [{"good": "electricity", "quantity": 5}], "conversionCostFarthings": 40000,
     "calibration": "historical:technologies.yaml#central_power_station (5 lb coal per kWh c.1900 = 2.2 t per MWh)", "notes": "Batch of 5 MWh."},
    {"id": "generate_electricity_turbine", "name": "Electricity (steam turbines)", "inputs": [{"good": "coal", "quantity": 7}],
     "outputs": [{"good": "electricity", "quantity": 5}], "conversionCostFarthings": 40000,
     "calibration": "historical:technologies.yaml#central_power_station (2.5-3 lb per kWh by 1913)", "notes": ""},
    {"id": "build_motor_car", "name": "Motor cars", "inputs": [{"good": "steel", "quantity": 4}, {"good": "machinery", "quantity": 1},
                                                               {"good": "raw_rubber", "quantity": 2}, {"good": "coal", "quantity": 3}],
     "outputs": [{"good": "motor_car", "quantity": 5}], "conversionCostFarthings": 400000, "calibration": PH,
     "notes": "Batch of 5 cars: chassis and body steel, engines and gears (machinery), tyres (~25 kg of rubber a car). Petrol and magnetos are not goods."},
]

buildings2 = [
    {"id": "alkali_works", "name": "Alkali works", "recipe": "make_soda_kelp", "buildCostFarthings": 2400000, "wagesPerMonthFarthings": 14400,
     "batchesPerMonth": 4, "plotKinds": ["wharf", "riverside", "field"], "calibration": PH},
    {"id": "power_station", "name": "Power station", "recipe": "generate_electricity", "buildCostFarthings": 19200000, "wagesPerMonthFarthings": 20000,
     "batchesPerMonth": 20, "plotKinds": ["town", "wharf", "riverside"],
     "calibration": "placeholder-phase0"},
    {"id": "motor_works", "name": "Motor works", "recipe": "build_motor_car", "buildCostFarthings": 19200000, "wagesPerMonthFarthings": 60000,
     "batchesPerMonth": 2, "plotKinds": ["town", "riverside"], "calibration": PH},
]

PARA = {"id": "para", "name": "Pará (Amazon)", "population1770": 20000, "annualPopulationGrowth": 0.01,
        "markets": [{"good": "raw_rubber", "initialStock": 400, "targetStock": 400}],
        "endowments": [{"good": "raw_rubber", "baseOutputPerMonth": 50, "supplyElasticity": 0.6, "annualShockSd": 0.15}],
        "industries": [], "calibration": PH,
        "notes": "Belém do Pará: wild Hevea rubber tapped across the Amazon, shipped to Liverpool. Effective market size, not the region's population (ADR-008). Malayan plantations (after ~1910) are not modelled.",
        "mapX": 0, "mapY": 0, "plots": {}, "abroad": True, "region": "Brazil (Amazon rubber)", "marketDepthMultiplier": 20}
PARA_LINK = {"from": "liverpool", "to": "para", "calibration": PH,
             "notes": "Liverpool-Para packet trade (Booth Line steamers from 1866).",
             "eras": [{"fromYear": 1770, "mode": "ocean", "miles": 4400, "lagDays": 45, "capacityTonnesPerMonth": 2000, "notes": "Sailing ships", "lossRate": 0.03},
                      {"fromYear": 1866, "mode": "ocean_steam", "miles": 4400, "lagDays": 18, "capacityTonnesPerMonth": 20000, "notes": "Booth Line steamers", "lossRate": 0.01}]}

MARKETS2 = {"soda": BRITISH, "electricity": BRITISH, "raw_rubber": BRITISH, "motor_car": BRITISH,
            "steel": ["london", "manchester", "birmingham"], "machinery": ["london", "manchester", "birmingham"]}
INDUSTRIES2 = {
    "liverpool": [("make_soda_kelp", 12), ("generate_electricity", 1)],
    "newcastle": [("make_soda_kelp", 8), ("generate_electricity", 1)],
    "london": [("generate_electricity", 30)],
    "manchester": [("generate_electricity", 1), ("build_motor_car", 1)],
    "birmingham": [("generate_electricity", 1), ("build_motor_car", 1)],
    "sheffield": [("generate_electricity", 1)],
}
EXTRA_TRENDS2 = {
    "soda": district("alkali_districts", "Widnes, St Helens and Tyneside alkali", "soda", ["liverpool", "newcastle"],
                     [(1823, 1880, 0.02)], "Placeholder: Leblanc works multiply after the salt duty goes (1823)."),
    "electricity": district("supply_undertakings", "Supply companies and municipal stations", "electricity", BRITISH,
                            [(1883, 1913, 0.1)], "Placeholder: matches the demand trend so towns stay supplied."),
    "raw_rubber": district("amazon_boom", "The Amazon rubber boom", "raw_rubber", ["para"], [(1851, 1910, 0.055)],
                           "Placeholder: about 17 kt of UK rubber use by 1913 at the 1/6 scale (order of magnitude, literature recall)."),
    "motor_car": district("motor_towns", "Coventry, Birmingham and Trafford Park", "motor_car", ["manchester", "birmingham"],
                          [(1897, 1913, 0.03)], "Placeholder."),
}


def main():
    g = load("goods")
    for x in goods + goods2:
        upsert(g, x)
    for x in g:
        for t in EXTRA_TRENDS.get(x["id"], []) + EXTRA_TRENDS2.get(x["id"], []):
            upsert(x.setdefault("trends", []), t)
    save("goods", g)
    r = load("recipes")
    for x in recipes + recipes2:
        upsert(r, x)
    save("recipes", r)
    b = load("buildings")
    for x in buildings + buildings2:
        upsert(b, x)
    save("buildings", b)
    cities = load("cities")
    upsert(cities, PARA)
    for good, where in MARKETS2.items():
        for w in where:
            MARKETS.setdefault(good, [])
            if w not in MARKETS[good]: MARKETS[good].append(w)
    for cid, inds in INDUSTRIES2.items():
        INDUSTRIES.setdefault(cid, []).extend(inds)
    for x in goods2:
        DEMAND[x["id"]] = x["householdDemandPer1000PerMonth"]
    for c in cities:
        cid = c["id"]
        for good, where in MARKETS.items():
            if cid not in where:
                continue
            # Two months of local final demand, at least 40 units (a working market for industrial buyers).
            target = max(40, round(POP.get(cid, c["population1770"]) * DEMAND[good] / 1000 * 2))
            if cid == "hamburg" and good == "bar_iron":
                target = 900  # Baltic iron awaiting shipment: two months of exports
            upsert(c["markets"], {"good": good, "initialStock": target, "targetStock": target}, key="good")
        for recipe, batches in INDUSTRIES.get(cid, []):
            upsert(c["industries"], {"recipe": recipe, "batchesPerMonth": batches}, key="recipe")
        for e in ENDOWMENTS.get(cid, []):
            upsert(c["endowments"], e, key="good")
        for ind in c["industries"]:
            ind["batchesPerMonth"] = INDUSTRY_SCALE.get((cid, ind["recipe"]), ind["batchesPerMonth"])
        for e in c["endowments"]:
            e["baseOutputPerMonth"] = ENDOWMENT_SCALE.get((cid, e["good"]), e["baseOutputPerMonth"])
    save("cities", cities)
    links = load("links")
    for i, l in enumerate(links):
        if (l["from"], l["to"]) == (PARA_LINK["from"], PARA_LINK["to"]):
            links[i] = PARA_LINK
            break
    else:
        links.append(PARA_LINK)
    save("links", links)
    print(f"{len(goods) + len(goods2)} goods, {len(recipes) + len(recipes2)} recipes, {len(buildings) + len(buildings2)} works types")


if __name__ == "__main__":
    main()
