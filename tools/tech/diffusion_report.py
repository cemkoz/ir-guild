#!/usr/bin/env python3
"""Hands-off technology diffusion vs the register's anchors (ADR-012).

Rows are end-of-year shares (after that January's diffusion step); row 1769 is the starting 1770 mix.
Usage: python3 tools/tech/diffusion_report.py TECH.csv [TECH2.csv ...]
  TECH.csv from: irguild-sim run --years 144 --tech-metrics TECH.csv   (several seeds are averaged)
Prints, per anchor, the simulated background share against the register value, and per method a logistic fit
s(t) = 1/(1+exp(-r(t-t50))) of its output share (t50 = year of 50%, r = rate/yr) over the years it is between 1% and 99%.
Anchors are output (or capacity) shares read off data/history/technologies.yaml diffusion entries; see ANCHORS notes.
"""
import csv, math, sys
from collections import defaultdict

# (year, methods summed, register share, kind, note). kind: "output" = share of background output.
ANCHORS = [
    (1769, ["hand_spinning_wheel"], 0.90, "output", "hand wheel ~90% of yarn in 1770 (Baines 1835; Allen 2009); row 1769 = start of 1770"),
    (1811, ["spinning_mule_hand", "power_assisted_mule", "self_acting_mule"], 0.93, "output",
     "mule 4.21m of 4.52m spindles 1811 (Crompton census; register)"),
    (1820, ["early_power_loom", "lancashire_power_loom"], 0.11, "output",
     "14,150 power vs 240,000 handlooms 1820, power loom ~2x output per loom (register)"),
    (1845, ["early_power_loom", "lancashire_power_loom"], 0.88, "output",
     "~225k power vs 60k handlooms 1845 (register, Factory Returns)"),
    (1840, ["hot_blast_furnace"], 0.95, "upper", "Scotland near-100% hot blast 1840: an upper bound for Britain (register)"),
    (1885, ["ring_spinning_frame"], 0.02, "output", "UK ring ~2% of spindles 1885 (register)"),
    (1913, ["ring_spinning_frame"], 0.19, "output", "UK ring 10.4m of 55.6m spindles 1913 (register)"),
    (1845, ["steam_grinding_hull", "electroplating"], 0.5, "output", ">50% of Sheffield grinding troughs steam-driven by the 1840s (register)"),
    (1913, ["coal_cutting_machine"], 0.08, "output", "8% of coal machine-cut 1913 (register, VERIFIED)"),
    # ADR-018 metal chains
    (1788, ["charcoal_finery_chafery"], 0.50, "output", "fineries 15-20 kt of ~32 kt British bar 1788, potting ~50% (register)"),
    (1805, ["puddling_and_rolling", "wet_puddling_pig_boiling"], 0.80, "lower", ">80% of British bar iron puddled by 1805 (register)"),
    (1880, ["bessemer_converter", "gilchrist_thomas_basic_process"], 0.80, "output", "Bessemer 1.044 of 1.30 Mt UK steel 1880 (register; benchmarks)"),
]

def load(paths):
    acc = defaultdict(list)  # (year, method) -> [output share]
    types = {}
    for p in paths:
        for row in csv.DictReader(open(p)):
            acc[(int(row["year"]), row["method"])].append(int(row["output_share_permille"]) / 1000)
            types[row["method"]] = row["type"]
    return {k: sum(v) / len(v) for k, v in acc.items()}, types

def fit(series):
    pts = [(y, s) for y, s in series if 0.01 < s < 0.99]
    if len(pts) < 3: return None
    xs = [y for y, _ in pts]; ys = [math.log(s / (1 - s)) for _, s in pts]
    n = len(xs); mx = sum(xs) / n; my = sum(ys) / n
    sxx = sum((x - mx) ** 2 for x in xs)
    if sxx == 0: return None
    r = sum((x - mx) * (y - my) for x, y in zip(xs, ys)) / sxx
    if r == 0: return None
    return r, mx - my / r

def main(paths):
    share, types = load(paths)
    years = sorted({y for y, _ in share})
    print(f"{len(paths)} run(s), {years[0]}-{years[-1]}\n")
    print("anchor checks (simulated vs register share of background output)")
    sq = []
    for y, ms, target, kind, note in ANCHORS:
        if y not in years: continue
        sim = sum(share.get((y, m), 0) for m in ms)
        if kind == "upper": sq.append(max(0.0, sim - target) ** 2)
        elif kind == "lower": sq.append(max(0.0, target - sim) ** 2)
        else: sq.append((sim - target) ** 2)
        rel = {"upper": "<=", "lower": ">="}.get(kind, "  ")
        print(f"  {y} {'+'.join(ms)[:48]:<48} sim {sim:5.2f}  hist{rel}{target:4.2f}  | {note}")
    if sq: print(f"  RMSE {math.sqrt(sum(sq) / len(sq)):.3f} (bounds count only when violated)\n")
    print("logistic fits of each method's output share (t50 = year it reaches 50% if the logistic continued)")
    for m in sorted({m for _, m in share}, key=lambda m: (types[m], m)):
        series = [(y, share.get((y, m), 0)) for y in years]
        peak = max(series, key=lambda x: x[1])
        f = fit([p for p in series if p[0] <= peak[0]])
        fs = f"r {f[0]:+.3f}/yr  t50 {f[1]:6.0f}" if f else "  (no 1-99% rise)      "
        at = "  ".join(f"{y}:{share.get((y, m), 0):.2f}" for y in (1780, 1800, 1820, 1840, 1860, 1880, 1900, 1913) if y in years)
        print(f"  {types[m]:<18}{m:<42}{fs}  peak {peak[1]:.2f} in {peak[0]}  | {at}")

if __name__ == "__main__":
    if len(sys.argv) < 2: sys.exit(__doc__)
    main(sys.argv[1:])
