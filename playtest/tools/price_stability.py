#!/usr/bin/env python3
"""Price-stability report for a CLI metrics CSV (irguild-sim run --metrics FILE).

Flags a market when its yearly price (relative to the good's reference price) has
coefficient of variation > --cv, or touches the price floor/ceiling clamp.
Usage: python3 playtest/tools/price_stability.py metrics.csv [--cv 0.5]
"""
import argparse, collections, csv, json, pathlib, statistics, sys

import os
ROOT = pathlib.Path(__file__).resolve().parents[2]
GAME = pathlib.Path(os.environ["IRGUILD_DATA"]) if os.environ.get("IRGUILD_DATA") else ROOT / "data/game"
ap = argparse.ArgumentParser()
ap.add_argument("metrics")
ap.add_argument("--cv", type=float, default=0.5)
a = ap.parse_args()

base = {g["id"]: g["basePriceFarthings"] for g in json.loads((GAME / "goods.json").read_text())}
eco = json.loads((GAME / "economy.json").read_text())
lo, hi = eco["priceFloorFactor"] * 1.001, eco["priceCeilingFactor"] * 0.999

series = collections.defaultdict(list)
for r in csv.DictReader(open(a.metrics)):
    series[(r["city"], r["good"])].append(int(r["price_farthings"]) / base[r["good"]])

flagged = 0
for (city, good), v in sorted(series.items()):
    cv = statistics.pstdev(v) / statistics.mean(v)
    if cv > a.cv or max(v) >= hi or min(v) <= lo:
        flagged += 1
        print(f"{city:12} {good:14} cv={cv:4.2f} min={min(v):5.2f} max={max(v):5.2f}  every 10y: {[round(x, 2) for x in v[::10]]}")
print(f"flagged {flagged} of {len(series)} markets")
