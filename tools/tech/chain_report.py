#!/usr/bin/env python3
"""Hands-off output and prices of the metal chains (ADR-018) from `irguild-sim run --metrics` CSVs (one per seed).

Output is British towns' production per year (background producers and works), averaged over seeds, against
uk_output_benchmarks_1770_1913 at the game's iron scale (1/6 of the UK).
Usage: python3 tools/tech/chain_report.py [good,good,...] /tmp/m_*.csv
"""
import csv
import sys
from collections import defaultdict

import pathlib
import yaml

ROOT = pathlib.Path(__file__).resolve().parents[2]
SCALE = 6  # UK tons per game ton in the iron chain
GOODS = sys.argv[1].split(",") if len(sys.argv) > 1 and not sys.argv[1].endswith(".csv") else ["iron_ore", "pig_iron", "bar_iron", "steel", "machinery", "coal", "hardware", "cutlery"]
YEARS = [1775, 1788, 1800, 1806, 1820, 1830, 1840, 1850, 1860, 1870, 1880, 1890, 1900, 1913]

abroad = {"us_south", "new_york", "hamburg", "bombay", "canton", "para"}
cum = defaultdict(lambda: defaultdict(float))   # (good) -> year -> cumulative over British towns, summed over seeds
price = defaultdict(lambda: defaultdict(list))  # good -> year -> British prices
files = [a for a in sys.argv[1:] if a.endswith(".csv")]
for f in files:
    for r in csv.DictReader(open(f)):
        if r["city"] in abroad:
            continue
        y, g = int(r["year"]), r["good"]
        cum[g][y] += float(r.get("produced_cumulative") or 0) / len(files)
        price[g][y].append(int(r["price_farthings"]))

bench = defaultdict(dict)
series = yaml.safe_load(open(ROOT / "data/history/series/uk_output_benchmarks_1770_1913.yaml"))
for o in series["observations"]:
    bench[o["breakdown"]][o["year"]] = o["value"] * 1e6

print(f"British output per year (mean of {len(files)} seeds); UK benchmark / {SCALE} in brackets; price in GBP")
print(f"{'year':>5} " + " ".join(f"{g:>20}" for g in GOODS))
for y in YEARS:
    cells = []
    for g in GOODS:
        out = cum[g][y] - cum[g].get(y - 1, 0.0)
        ps = price[g].get(y)
        p = sum(ps) / len(ps) / 960 if ps else float("nan")
        b = bench.get(f"{g}_output_million_long_tons", {}).get(y)
        btxt = f"[{b / SCALE / 1000:.0f}k]" if b else ""
        cells.append(f"{out / 1000:7.1f}k {btxt:>6} {p:5.1f}")
    print(f"{y:>5} " + " ".join(f"{c:>20}" for c in cells))
