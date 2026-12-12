#!/usr/bin/env python3
"""Month-to-month price volatility from `irguild-sim run --monthly-metrics FILE`.

Reports, across all markets, the median and 90th percentile of |log(p_t / p_{t-1})|,
plus the share of months with a move above 10%. Lower is calmer.
Usage: python3 playtest/tools/monthly_volatility.py monthly.csv [--skip-months 12]
"""
import argparse, collections, csv, math, statistics

ap = argparse.ArgumentParser()
ap.add_argument("monthly")
ap.add_argument("--skip-months", type=int, default=12, help="ignore the warm-up")
a = ap.parse_args()

series = collections.defaultdict(list)
for r in csv.DictReader(open(a.monthly)):
    if int(r["month"]) >= a.skip_months:
        series[(r["city"], r["good"])].append(int(r["price_farthings"]))

moves = []
worst = []
for key, v in series.items():
    m = [abs(math.log(v[i] / v[i - 1])) for i in range(1, len(v)) if v[i - 1] > 0 and v[i] > 0]
    moves += m
    if m:
        worst.append((statistics.median(m), key))
moves.sort()
p = lambda q: moves[int(q * (len(moves) - 1))]
print(f"monthly |dlog p|: median {p(0.5):.3f}  p90 {p(0.9):.3f}  share >10%: {sum(x > 0.1 for x in moves) / len(moves):.1%}")
for med, (city, good) in sorted(worst, reverse=True)[:5]:
    print(f"  noisiest: {city:11} {good:14} median {med:.3f}")
