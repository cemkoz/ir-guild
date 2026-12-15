#!/usr/bin/env python3
"""Gluts and shortages from irguild-sim --metrics CSVs: British towns' stock in 1911 (and its peak) relative to 1770.
Flags by mean British price in 1911 vs 1770: GLUT below 0.4x, SHORT above 2.5x (stocks grow with towns, so they only inform). Median over the files given."""
import csv, sys, statistics, collections
BRIT = {"london", "manchester", "birmingham", "liverpool", "sheffield", "newcastle", "leeds", "potteries"}
runs = []
for f in sys.argv[1:]:
    st = collections.defaultdict(dict)
    for r in csv.DictReader(open(f)):
        if r["city"] in BRIT: st[(r["city"], r["good"])][int(r["year"])] = (int(r["stock"]), int(r["price_farthings"]))
    runs.append(st)
goods = sorted({g for st in runs for (_, g) in st})
print(f"{'good':15} {'stock 1911/1770':>16} {'price 1911/1770':>16}  flag")
for g in goods:
    sr, pr = [], []
    for st in runs:
        s0 = sum(v[1770][0] for (c, gg), v in st.items() if gg == g and 1770 in v)
        s1 = sum(v[max(v)][0] for (c, gg), v in st.items() if gg == g and v)
        p0 = [v[1770][1] for (c, gg), v in st.items() if gg == g and 1770 in v]
        p1 = [v[max(v)][1] for (c, gg), v in st.items() if gg == g and v]
        if s0 > 0: sr.append(s1 / s0)
        if p0 and p1: pr.append(statistics.mean(p1) / statistics.mean(p0))
    if not sr: continue
    s, p = statistics.median(sr), statistics.median(pr) if pr else float("nan")
    flag = "GLUT" if p < 0.4 else "SHORT" if p > 2.5 else ""
    print(f"{g:15} {s:16.2f} {p:16.2f}  {flag}")
