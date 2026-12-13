# ADR-026: Towns grow from what is built in them

**Status:** accepted (2026-12-13). **Owner:** Engine (town-growth thread). Touches the contract (two commands, `CitySnapshot.Growth`).

## Problem
Cem (playtest, 2026-12-13): "Towns should be way more endogenous to gameplay instead of deterministic: they should develop and grow
based on how many factories you've built and how many people you employ, how much you're paying them, how many consumer goods
you're producing, how much you're funding the town council."

Today a town's population compounds at a fixed rate from `cities.json` (Manchester 2.5% a year, whatever happens), its plots are
fixed, and the client picks the era edition of the town plan by calendar year. Nothing the player does moves any of the three.

## Theory
Three textbook pieces, each with one parameter:

1. **Economic base** (Hoyt; Tiebout 1956). A town's population is a multiple of its *basic* employment, the jobs that sell outside
   the town. Works are basic employment: each £ of wages a works pays supports μ townspeople (hands, families, the shops, carters
   and publicans who serve them).
2. **Migration to expected utility** (Harris–Todaro 1970; Rosen 1979, Roback 1982). People move until the utility of the town equals
   the outside option. A town's pull rises with its real wage relative to the trend (the labour-market premium of ADR-017, and any
   pay premium a works offers), with cheap provisions, and with amenities. Williamson (*Coping with City Growth*, 1990) finds
   British town wages carried a 10–30% premium as compensation for urban disamenity, which bounds how big these terms can be.
3. **Partial adjustment.** Migration closes a share λ of the gap a year; towns empty slower than they fill (housing and ties are
   sticky).

## Decision
For each British town with an entry in the new `data/game/towns.json` (overseas cities keep the old fixed rate):

```
P*  = U · [ B(t) + μ · Σ_works W_b · (1 + premium_b)^ηw ]        target population
U   = (Level/Path)^ηw · π^ηπ · a                                    pull of the town (1 hands-off before the wage Acts)
a   = 1 + α · min(1, A / (r · P))                                   amenity from council works
π   = (mean British CPI / town CPI) / (same at 1770), clamped        provisions: cheap local consumer goods
P  += (λ/12) · (P* − P)  each month (λ_down when P* < P)
```

- `B(t)` is the **base population**: everything the game does not model (agriculture, the port, the professions, the background
  trades). It is a per-town yearly path in `towns.json`, **calibrated** so that hands-off runs (AI houses building, no player)
  reproduce the census (`data/history/series/city_population_*`). Natural increase lives inside it.
- `W_b` is the works' whole monthly labour bill at 1770 wages, in pounds: its wages plus the labour share θ of its running cost (hands
  paid by the piece), per size level (`Method.LabourPerLevel`, ADR-012 figures) × Level. Every works of every house counts, AI
  included, so the calibration nets out what AI houses build in a typical run. μ = 30 people per £ a month: a handloom weaving
  shed level (£65 a month) supports about 2,000 townspeople (hands plus families and the trades that serve them), a crucible steel
  shop (£176) about 5,000. A game-design value (`placeholder`), sized so a serious industrial house can add a third to a town.
  Spinning mills are labour-light in the technology data (£8–10 a level), so cotton spinning alone moves a town little; that is a
  question for the technology calibration, not hidden here.
- **Pay**: `set_pay` sets a works' premium over the town rate (0–50%). It raises the wage bill and that works' pull.
- **Provisions**: the CPI basket is grain, coal, cotton cloth, hardware and cutlery at household-demand weights. Making them in a
  town (or shipping them there) lowers local prices relative to other towns and raises π. Clamped to [0.85, 1.2].
- **Council**: `fund_town` gives money to a town's improvement fund. A twelfth of the fund is spent each month on civic works
  (paving, lighting, water, schools), which form a stock A that wears out at 3% a year. Pull rises up to α = 30% when the stock
  reaches r = £1 a head; it dilutes as the town grows, so keeping a big town attractive costs more. The gift earns status at the
  philanthropy rate (ADR-013).
- **Plots** open as the town grows (the follow-up promised in ADR-003). `towns.json` lists *growth plots* with a population
  threshold each, defaulting to the town's census population in some year. They are part of the city's plot list from the start
  (stable indices and ids, e.g. `riverside-10`) but closed until the town reaches the threshold, and stay open after.
- **Stage** (era edition of the plan): `towns.json` lists the population at which each edition (1815, 1835, 1848, 1871, 1895)
  applies, defaulting to the census population of that year. `Stage` is the highest edition reached (never goes back). The client
  picks the edition by stage, not by year, so a booming Manchester looks like 1835 in 1810, and a neglected one stays Georgian.
  The railway variant stays tied to an actual rail link.

All of it is in `WorldState.Towns` (cloned and hashed). Commands: `fund_town {firm, city, farthings}`,
`set_pay {firm, building, premiumPercent}`. Snapshot: `CitySnapshot.Growth` (target, base, works term, pull components, fund,
amenity stock, stage, next plot threshold) so the town card can explain why the town is growing.

## Bounds (addendum, 2026-12-13)
Cem: "no blowups or massive shrinkages … your actions should just shift the levels of the historical growth", but with a high cap:
"x3 the historical rate; I should be able to make Newcastle into a London-sized town if I spend all my money and time on it".
- **Floor:** the target never falls below 0.8 × the census path (interpolated), so losing every works cannot empty a town.
- **Ceiling:** the larger of 3 × the census path and growth since 1770 at 3 × the historical rate, `P1770 · (census/census1770)^3`.
  The second term is capped at the largest town's census (London). So Newcastle can become London, and London can triple.
- **Speed:** a town grows at most 12% a year (about Middlesbrough's pace) and shrinks at most 4% a year.

`irguild-sim towns-stress --seeds 4` runs three scripted players per town and seed:
- **Hands-off.**
- **Boom:** cash topped up to £2m every month; each January it fills every free plot with the most labour-heavy works, adds a level to
  every works, pays 50% over the rate and gives £50k to the town.
- **Bust:** the boom until 1840, then demolishes everything.

Results (4 seeds, population/census over the census years):

| town | hands-off | boom: range, 1911 | bust: 1911 | worst 1-yr rise / fall |
|---|---|---|---|---|
| London | 0.89–1.04 | 2.8–3.0×, 13.6M | 4.5M (census 4.5M) | 13% / 4% |
| Manchester | 0.95–1.16 | 4.8–8.3×, 4.5M | 1.03M (0.95M) | 13% / 4% |
| Birmingham | 0.80–1.23 | 3.8–9.6×, 4.5M | 0.60M (0.53M) | 13% / 4% |
| Liverpool | 0.94–1.05 | 4.6–8.7×, 4.5M | 0.78M (0.75M) | 13% / 4% |
| Sheffield | 0.77–1.35 | 2.9–16×, 4.5M | 0.49M (0.45M) | 13% / 4% |
| Newcastle | 0.90–1.09 | 2.8–23×, 4.5M | 0.30M (0.27M) | 13% / 4% |

The 13% is the 12% cap compounded monthly. Hands-off spread comes from where AI houses build: Sheffield and Birmingham, with steel
and engineering works that have large labour bills, vary most by seed. After a bust a town drifts back to its historical path within
about 30 years.

## Calibration
`irguild-sim towns-calibrate --seeds 16 --passes 4 --write` runs hands-off seeds, takes the median population per town and census
year and rescales `B(t)` multiplicatively (damped) until the median sits on the census. `towns-report` prints the fit. Acceptance:
hands-off median within ±10% of the census at every decade 1801–1911 for the six British towns.

## Consequences
- Population now feeds back into demand, background capacity and market depth (ADR-020) where the player builds: an
  agglomeration loop. It is bounded: finite growth plots, the labour-premium term falls as the town fills (ADR-017 tightness is per
  head), and amenity per head dilutes.
- Hands-off population paths change from smooth exponentials to the census shape (Manchester's 1801–1831 surge). Politics and wage
  calibrations depend on population and should be re-checked by their owners.
- The client needs growth-plot polygons in `plots.json` (graphics) and must draw only open plots; until then growth plots with no
  polygon are still buildable from the build list.
- Not done here: AI houses funding towns, urban mortality (the "urban penalty") as a separate disamenity, efficiency-wage
  productivity from pay premia.
