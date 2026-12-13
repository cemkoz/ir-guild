#!/usr/bin/env python3
"""Build data/game/wages.json (ADR-017) from data/history series.

The sim has no general price level: goods prices are relative and their trends
were fitted to nominal series whose endpoints sit near the 1770 price level, while
the 1795-1820 wartime inflation is absent from them. So wages enter in REAL terms:
index = nominal wage index / cost-of-living index (both 1770 = 1).

Nominal: uk_nominal_wages_by_region_1770_1914 (Research, PR 86).
Cost of living: uk_cost_of_living_1770_1913 (Feinstein 1998 to 1850, Feinstein 1991/Bowley after).
Towns follow the national (average) real path times a time-varying premium: the
occupational series' level relative to the GB average, normalised to its first year
(Research: average sets the economy-wide path, occupational series set the premia).
Usage: python3 playtest/calibration/build_wages.py [--check]
"""
import json, sys, pathlib, yaml

ROOT = pathlib.Path(__file__).resolve().parents[2]
SER = ROOT / "data/history/series/uk_nominal_wages_by_region_1770_1914.yaml"
OUT = ROOT / "data/game/wages.json"
NOM = "uk_nominal_wages_by_region_1770_1914"
COL_SER = ROOT / "data/history/series/uk_cost_of_living_1770_1913.yaml"
COL_SRC = "uk_cost_of_living_1770_1913"
COL = {o["year"]: float(o["value"]) for o in yaml.safe_load(COL_SER.read_text())["observations"]}

def interp(pts, y):
    ys = sorted(pts)
    if y <= ys[0]: return pts[ys[0]]
    if y >= ys[-1]: return pts[ys[-1]]
    for a, b in zip(ys, ys[1:]):
        if a <= y <= b: return pts[a] + (pts[b] - pts[a]) * (y - a) / (b - a)

def series():
    d = yaml.safe_load(SER.read_text())
    s = {}
    for o in d["observations"]:
        s.setdefault(o["breakdown"], {})[o["year"]] = float(o["value"])
    return s

def real(pts, base):
    """Real index (1770 = 1 in base's units): pts / base / CoL, at the observation years and CoL knots."""
    years = sorted(set(pts) | {y for y in COL if min(pts) <= y <= max(pts)})
    return [{"year": y, "value": round(interp(pts, y) / base / (interp(COL, y) / 100), 3)} for y in years]

def build():
    s = series()
    gb = s["gb_average_adult_male_full_time"]
    g70 = gb[1770]
    nat = {p["year"]: p["value"] for p in real(gb, g70)}
    def town(city, key, note, unit_premium=False):
        pts = s[key]
        y0 = min(pts)
        prem0 = pts[y0] / interp(gb, y0)
        years = sorted(set(pts) | set(nat))
        idx = [{"year": y, "value": round(interp(nat, y) * (interp(pts, max(y, y0)) / interp(gb, max(y, y0))) / prem0, 3)} for y in years]
        return {"city": city, "regionalFactor": 1.0 if unit_premium else round(prem0, 3), "index": idx,
                "_note": f"{key} ({NOM}); {note}"}
    towns = [
        town("london", "building_labourer_london", "labourer, metropolitan premium"),
        town("birmingham", "labourer_birmingham", "labourer"),
        town("manchester", "cotton_factory_adult_male_unskilled_lancashire", "unskilled factory male from 1795; flat before"),
        town("liverpool", "cotton_factory_adult_male_unskilled_lancashire", "no own series: Lancashire factory proxy"),
        town("sheffield", "cutler_skilled_sheffield", "cutler premium path; level 1 in 1770 (skill premium is in base wages)", True),
        town("newcastle", "coal_hewer_northeast", "hewer premium path (1873 coal boom); level 1 in 1770 (skill premium is in base wages)", True),
    ]
    for t in towns:
        t["source"] = t.pop("_note")
    out = {
        "calibration": f"Real wage index = nominal GB average ({NOM}) / cost of living ({COL_SRC}); towns x occupational premium path; built by playtest/calibration/build_wages.py. "
                       "Real terms because the sim has no general price level. Town index points: " +
                       "; ".join(f"{t['city']}: {t.pop('source')}" for t in towns),
        "nationalIndex": [dict(p, source=f"{NOM} gb_average_adult_male_full_time / CoL") for p in real(gb, g70)],
        "towns": towns,
        "backgroundLabourShare": 0.5,
        "adaptive": {
            "calibration": "Policy shifts from uk_wage_effects_of_policy_1825_1912 (Research, PR 86; literature recall, low confidence). "
                           "Ten Hours uses the hourly effect (+10%): the sim does not cut output per level for shorter hours, so the unit labour cost is what moves. "
                           "Combination repeal: research gives +3% short-lived; entered as +1% lasting. Union premium +10% on organised trades, about half the game's works labour: +5% over 10 years.",
            "triggerActs": ["repeal_combination_acts", "factory_act_1833", "ten_hours_act", "trade_union_act"],
            "triggerStage": "proposed",
            "policyShifts": [
                {"act": "repeal_combination_acts", "shift": 0.01, "years": 1, "source": "uk_wage_effects_of_policy_1825_1912 combination_acts_repeal_wage_effect_pct (3, short-lived)"},
                {"act": "ten_hours_act", "shift": 0.10, "years": 3, "source": "uk_wage_effects_of_policy_1825_1912 ten_hours_act_hourly_wage_effect_pct"},
                {"act": "trade_union_act", "shift": 0.05, "years": 10, "source": "uk_wage_effects_of_policy_1825_1912 union_wage_premium_pct x coverage ~0.5"},
            ],
        },
    }
    return out

if __name__ == "__main__":
    txt = json.dumps(build(), indent=2) + "\n"
    if "--check" in sys.argv:
        sys.exit(0 if OUT.read_text() == txt else 1)
    OUT.write_text(txt)
    d = json.loads(txt)
    print("national", [(p["year"], p["value"]) for p in d["nationalIndex"]])
    for t in d["towns"]:
        print(t["city"], t["regionalFactor"], [(p["year"], p["value"]) for p in t["index"]][::3])
