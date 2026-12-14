#!/usr/bin/env python3
"""Price-stability report for a CLI metrics CSV (irguild-sim run --metrics FILE).

Flags a market when its yearly price (relative to the good's reference price) has
coefficient of variation > --cv, or touches the price floor/ceiling clamp.
Goods with a known historical price trend (playtest/tools/price_paths.json) are measured against that path, so
a historical fall is not flagged; --no-history measures every good against its 1770 base price.
Usage: python3 playtest/tools/price_stability.py metrics.csv [--cv 0.5] [--no-history]
"""
import argparse, collections, csv, json, os, pathlib, statistics, sys

ROOT = pathlib.Path(__file__).resolve().parents[2]
GAME = pathlib.Path(os.environ["IRGUILD_DATA"]) if os.environ.get("IRGUILD_DATA") else ROOT / "data/game"
ap = argparse.ArgumentParser()
ap.add_argument("metrics")
ap.add_argument("--cv", type=float, default=0.5)
ap.add_argument("--no-history", action="store_true")
a = ap.parse_args()

base = {g["id"]: g["basePriceFarthings"] for g in json.loads((GAME / "goods.json").read_text())}
eco = json.loads((GAME / "economy.json").read_text())
lo, hi = eco["priceFloorFactor"] * 1.001, eco["priceCeilingFactor"] * 0.999

paths = {} if a.no_history else json.loads((ROOT / "playtest/tools/price_paths.json").read_text())["paths"]


def path(good, year):
    pts = paths.get(good, {}).get("points")
    if not pts:
        return 1.0
    if year <= pts[0][0]:
        return pts[0][1]
    for (y0, v0), (y1, v1) in zip(pts, pts[1:]):
        if year <= y1:
            return v0 + (v1 - v0) * (year - y0) / (y1 - y0)
    return pts[-1][1]


series = collections.defaultdict(list)
raw = collections.defaultdict(list)  # vs base, for the floor/ceiling clamp test
for r in csv.DictReader(open(a.metrics)):
    rel = int(r["price_farthings"]) / base[r["good"]]
    raw[(r["city"], r["good"])].append(rel)
    series[(r["city"], r["good"])].append(rel / path(r["good"], int(r["year"])))

flagged = 0
for (city, good), v in sorted(series.items()):
    cv = statistics.pstdev(v) / statistics.mean(v)
    if cv > a.cv or max(raw[(city, good)]) >= hi or min(raw[(city, good)]) <= lo:
        flagged += 1
        print(f"{city:12} {good:14} cv={cv:4.2f} min={min(v):5.2f} max={max(v):5.2f}  every 10y: {[round(x, 2) for x in v[::10]]}")
print(f"flagged {flagged} of {len(series)} markets")
