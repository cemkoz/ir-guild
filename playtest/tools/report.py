#!/usr/bin/env python3
"""Balance report from `irguild-playtest batch` CSVs.

Usage: python3 playtest/tools/report.py OUT_DIR [OUT_DIR ...] [--md report.md]
Several dirs (e.g. a solo run and a pairs run) are concatenated. Needs pandas.

Scoring: bankruptcy is game over, so a bankrupt seat scores CAGR = -100% (cagr_eff).
Runaway: final net worth > 100x start. Dominance: paired by seed (same world, same AI rivals).
EGTA: pairs-mode payoff matrix M[i][j] = mean cagr_eff of i when facing j; the symmetric
meta-game is solved by replicator dynamics; a strategy is dominant if it takes > 90% of the mass.
"""
import argparse, math, pathlib, sys
import pandas as pd

ap = argparse.ArgumentParser()
ap.add_argument("dirs", nargs="+")
ap.add_argument("--md")
ap.add_argument("--cv", type=float, default=0.5)
a = ap.parse_args()

def load(name):
    frames = [pd.read_csv(pathlib.Path(d) / name) for d in a.dirs if (pathlib.Path(d) / name).exists()]
    return pd.concat(frames, ignore_index=True) if frames else pd.DataFrame()

seats, worlds, markets, ai = load("seats.csv"), load("worlds.csv"), load("markets.csv"), load("ai.csv")
seats["cagr_eff"] = seats["cagr"].where(seats["bankrupt"] == 0, -1.0)
seats["runaway"] = (seats["final_nw"] > 100 * seats["start_nw"]).astype(int)
out = []
P = out.append
pct = lambda v: f"{100*v:.1f}%"

years = sorted(int(y) for y in worlds["years"].unique())
P(f"Worlds: {len(worlds)}; seeds per lineup: {worlds.groupby(['scenario','lineup']).size().median():.0f}; years: {years}; "
  f"start: {sorted(set(worlds['start_option']) - {'-'})}")

# ---- 1. solo strategy table ----------------------------------------------------------------------
ai_w = ai.merge(worlds[["scenario", "lineup", "seed"]], on=["scenario", "lineup", "seed"])
ai_w["cagr_eff"] = ai_w["cagr"].where(ai_w["bankrupt"] == 0, -1.0)
ai_med = ai_w.groupby(["scenario", "lineup", "seed"])["cagr_eff"].median().rename("ai_median")
solo = seats[seats.scenario == "solo"].merge(ai_med.reset_index(), on=["scenario", "lineup", "seed"], how="left")
if len(solo):
    P("\n## 1. Solo: each bot alone in the player seat vs the 4 built-in AI rivals\n")
    P("| agent | n | median CAGR | IQR | P(bankrupt) | P(runaway >100x) | median max drawdown | beats median AI rival |")
    P("|---|---|---|---|---|---|---|---|")
    g = solo.groupby("agent")
    rows = []
    for name, d in g:
        q1, q2, q3 = d.cagr_eff.quantile([.25, .5, .75])
        rows.append((q2, f"| {name} | {len(d)} | {pct(q2)} | {pct(q1)} to {pct(q3)} | {pct(d.bankrupt.mean())} | "
                         f"{pct(d.runaway.mean())} | {pct(d.max_drawdown.median())} | {pct((d.cagr_eff > d.ai_median).mean())} |"))
    for _, r in sorted(rows, reverse=True): P(r)

    # paired dominance
    piv = solo.pivot_table(index="seed", columns="agent", values="cagr_eff")
    names = list(piv.columns)
    P("\nPaired win rate (row beats column on the same seed):\n")
    P("| | " + " | ".join(names) + " |")
    P("|---|" + "---|" * len(names))
    for r in names:
        P(f"| {r} | " + " | ".join("" if r == c else pct((piv[r] > piv[c]).mean()) for c in names) + " |")
    dom = [r for r in names if all((piv[r] > piv[c]).mean() >= 0.75 for c in names if c != r)]
    P(f"\nStrategies beating every other on ≥75% of seeds: {dom or 'none'}")

# ---- 2. AI rivals ---------------------------------------------------------------------------------
if len(ai_w):
    P("\n## 2. Built-in AI rivals\n")
    P("| scenario | n firms | median CAGR | P(bankrupt) | P(runaway) |")
    P("|---|---|---|---|---|")
    for sc, d in ai_w.groupby("scenario"):
        P(f"| {sc} | {len(d)} | {pct(d.cagr_eff.median())} | {pct(d.bankrupt.mean())} | {pct((d.final_nw > 100*d.start_nw).mean())} |")

# ---- 3. EGTA meta-game --------------------------------------------------------------------------
pairs = seats[seats.scenario == "pair"].copy()
if len(pairs):
    P("\n## 3. Pairwise meta-game (EGTA)\n")
    pairs["opp"] = None
    for (lu, seed), d in pairs.groupby(["lineup", "seed"]):
        idx = list(d.index)
        if len(idx) == 2:
            pairs.loc[idx[0], "opp"] = pairs.loc[idx[1], "agent"]
            pairs.loc[idx[1], "opp"] = pairs.loc[idx[0], "agent"]
    M = pairs.groupby(["agent", "opp"])["cagr_eff"].mean().unstack()
    names = sorted(M.index)
    M = M.loc[names, names]
    P("Payoff = mean CAGR (bankrupt = -100%) of row when facing column:\n")
    P("| | " + " | ".join(names) + " |")
    P("|---|" + "---|" * len(names))
    for r in names: P(f"| {r} | " + " | ".join(pct(M.loc[r, c]) for c in names) + " |")
    x = [1 / len(names)] * len(names)
    A = M.values + 1.0  # shift positive for discrete replicator
    for _ in range(20000):
        f = [sum(A[i][j] * x[j] for j in range(len(x))) for i in range(len(x))]
        avg = sum(x[i] * f[i] for i in range(len(x)))
        x = [x[i] * f[i] / avg for i in range(len(x))]
    mix = sorted(zip(names, x), key=lambda t: -t[1])
    P("\nReplicator-dynamics equilibrium mix: " + ", ".join(f"{n} {pct(w)}" for n, w in mix if w > 0.005))
    top = mix[0]
    P(f"\nDominant strategy (>90% mass): {top[0] if top[1] > 0.9 else 'none'}")

# ---- 4. league -----------------------------------------------------------------------------------
lg = seats[seats.scenario == "league"]
if len(lg):
    P("\n## 4. League: all bots in one world\n")
    P("| agent | median CAGR | P(bankrupt) | mean rank |")
    P("|---|---|---|---|")
    lg = lg.copy()
    lg["rank"] = lg.groupby("seed")["cagr_eff"].rank(ascending=False)
    for name, d in sorted(lg.groupby("agent"), key=lambda t: t[1]["rank"].mean()):
        P(f"| {name} | {pct(d.cagr_eff.median())} | {pct(d.bankrupt.mean())} | {d['rank'].mean():.2f} |")

# ---- 5. market stability -------------------------------------------------------------------------
if len(markets):
    P("\n## 5. Market stability (flag: CV of annual price/reference > %.1f, or touched the clamp)\n" % a.cv)
    markets["flag"] = ((markets.cv > a.cv) | (markets.clamped == 1)).astype(int)
    per = markets.groupby(["scenario", "lineup", "seed"]).agg(flagged=("flag", "sum"), n=("flag", "size")).reset_index()
    P("| scenario | worlds | markets | mean flagged | max flagged |")
    P("|---|---|---|---|---|")
    for sc, d in per.groupby("scenario"):
        P(f"| {sc} | {len(d)} | {d.n.iloc[0]} | {d.flagged.mean():.1f} | {d.flagged.max()} |")
    base = markets[markets.scenario == "baseline"]
    if len(base):
        f = base.groupby(["city", "good"]).agg(p=("flag", "mean"), cv=("cv", "median"), lo=("min", "median"), hi=("max", "median"))
        f = f[f.p > 0.25].sort_values("p", ascending=False)
        P("\nBaseline (AI only) markets flagged in >25% of seeds:\n")
        P("| city | good | P(flag) | median CV | median min | median max |")
        P("|---|---|---|---|---|---|")
        for (c, g), r in f.iterrows(): P(f"| {c} | {g} | {pct(r.p)} | {r.cv:.2f} | {r.lo:.2f} | {r.hi:.2f} |")

txt = "\n".join(out)
print(txt)
if a.md: pathlib.Path(a.md).write_text(txt + "\n")
