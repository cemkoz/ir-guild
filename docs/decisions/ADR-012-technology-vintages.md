# ADR-012: Technology vintages — methods per works type, endogenous diffusion, retrofit or rebuild

**Status:** accepted (2026-12-13). **Owner:** Engine (technology thread). Data: `data/game/technologies.json`
(schema `data/schemas/game/technologies.schema.json`), derived from the tech register
(`data/history/technologies.yaml`, `docs/research/technology-starter/`).

## Problem
The game's difficulty curve is adapting to frontier technology. Until now technology entered only as exogenous secular
supply trends (`mechanised_spinning`, `power_weaving`, `coal_deep_mining`) that scaled background output on a fixed path.
That is scripted, and a firm could not choose, adopt or fall behind a technique.

## Decision
A separate module, `src/IRGuild.Sim/Technology/` (namespace `IRGuild.Sim.Tech`). Without `technologies.json` every type gets one
implicit base method with its own figures, so the economy behaves exactly as before (hashes change only because `Building.Method`
is now hashed).

**Methods.** Each works type has an ordered list of methods (vintages); the first listed with `base: true` is the type's own
figures. A method carries four primitive economic coefficients relative to the base, from the register:
- `labourProductivity` p: output per worker (register labour hours ratio, chained through `improves`);
- `capitalPerOutput` κ: plant cost per unit of output (register capital ÷ capacity where the register gives capacity,
  otherwise judgement, flagged);
- `otherCostFactor` f: non-labour running cost per unit (fuel, materials, waste), from the register's coal and input coefficients;
- `scale` σ: output per size level (how large one works of this vintage is);
- `relativeWage` w: its workers' wage relative to the type's (cottage spinners earned about half a mill hand's rate).

The engine derives the works figures in one place (`TechnologyData.Resolve`):
batches/level = base·σ, wages/level = base·σ·g·w/p, conversion/batch = base·(θ·g·w/p + (1−θ)·f), build cost/level = base·σ·κ,
where θ is the type's labour share of running cost. A method may override the recipe (e.g. hot blast burns half the coal).

**The type's figures are the 1770 national average.** For every type but spinning the 1770 mix is the base method, so g = 1 and
the base method has exactly the type's figures. Spinning in 1770 was ~90% hand-spun: the labour-cost scale g (≈0.2) solves
Σ s₁₇₇₀·cost_m = the type's cost, so a water-frame mill's labour is far cheaper than the 1770 average and early mills earn
Arkwright's rents (~70%/yr at 1770 prices) until diffusion brings yarn prices down.

**Kinds.** `retrofit` methods can be fitted to an existing works whose method is an ancestor through `improves` without passing
through a `rebuild` method, for `retrofitShare` × the new build cost per level (the mule in a water-frame mill, hot blast stoves on a furnace).
`rebuild` methods need a new works (the power-loom shed, the steam stamping manufactory). `backgroundOnly` methods (hand wheel,
jenny) exist only in the background economy. Firms build the method with the lowest unit cost at national prices unless they name another.

**Availability and patents.** A method is available from `fromYear` (first commercial use, not invention). While patented
(`patentUntilYear`) firms pay `licenceFarthingsPerBatch` (Neilson's hot blast: 1s per ton) and background diffusion runs at
`patentDrag` × its rate.

**Diffusion (background economy).** Background producers in British towns (industries by recipe, hinterland endowments by
good) hold a national mix of methods per works type, shares s_m summing to 1. Each January, at national mean prices:
c_m = non-input unit cost u_m + input cost per unit, ū = Σ s u, c̄ = Σ s c, and

  Δs_m = λ_t · s_m · (c̄ − c_m) / ū      (replicator dynamics; Σ Δs = 0)

so for two methods the share follows a logistic with rate λ·(cost advantage as a share of value added): Mansfield (1961) and
Griliches (1957)'s profitability-driven logistic, Metcalfe's replicator. A method enters at `seedShare` in its `fromYear`.
Diffusion is endogenous: relative prices (cheap coal, dear labour), patents and market gluts change its speed, so counterfactuals
are open. λ_t per type (`diffusionRate`) is calibrated so hands-off runs centre on the register's diffusion anchors.

**Background effects.** Capacity × Σ s·o_m / Σ s₁₇₇₀·o_m, with o_m = p (a trade's workforce grows by the residual trend, its
output per worker by technique) or the method's `backgroundOutput` (farm yields). Running cost × Σ s·u_m / Σ s₁₇₇₀·u_m.
Input coefficients are the share-weighted recipe. Normalising to 1770 keeps the 1770 calibration. Overseas towns keep their own
base technique. The placeholder technology trends are cut to the residual (workforce, capital) growth they no longer explain.

**Determinism.** No randomness. Shares are `Fixed` (Q32.32), renormalised each step with the remainder put on the largest share
so they sum to exactly 1. `WorldState.Technology` is cloned and hashed; `Building.Method` is hashed.

## Calibration (hands-off, seeds 1-3, `tools/tech/diffusion_report.py`)
| Anchor (register, share of output) | Sim | History |
|---|---|---|
| hand spinning 1770 | 0.90 | 0.90 |
| mule spindles 1811 | 0.97 | 0.93 |
| power looms 1820 / 1845 | 0.11 / 0.91 | 0.11 / 0.88 |
| ring spindles 1885 / 1913 | 0.06 / 0.17 | 0.02 / 0.19 |
| Sheffield steam grinding 1845 | 0.61 | >0.50 |
| machine-cut coal 1913 | 0.07 | 0.08 |
| hot blast 1840 (Scotland ~1.0 is an upper bound for Britain) | 0.84 | ≤0.95 |
RMSE 0.045. Diffusion has no randomness, so seeds differ only through prices. Fitted: λ per type, ring's `otherCostFactor`
(0.95), self-acting mule κ. labourProductivity is the register's; κ, f, σ, w are judgement unless a note says otherwise.
`tools/tech/build_methods.py` writes `technologies.json` with each record's derivation. The technology trends are cut to residuals against the
totals of PR 81 (`goods.json` names them `residual-ADR-012 of …`): spinning +4.05%/yr then 1.29%/yr of technique comes from methods,
so `mechanised_spinning` → 0 and `lancashire_maturity_spin` → −2.27%/yr; weaving 1.71%/yr then 0.05%/yr (`power_weaving` 2.34%,
maturity −1.05%); coal 0.38%/yr then 0.52%/yr (`coal_deep_mining` 0.42%, `_2` 0.77%). Demand trends unchanged. Real prices of manufactures fall over the century
(1913 vs 1775: cloth −75%, pig iron −65%, hardware −65%), where before they were flat; pig iron output still lacks a growth source.

**Obsolescence.** A method can't be built once its national share is under 2% and a later method of the same type holds more
than 50% ("Nobody builds … any more"). Existing works keep running and can re-equip. Stops firms building handlooms in the 1860s.

## Contract additions
- Commands: `build {…, method?}`, `retrofit_building {firm, buildingId, method}`.
- Snapshot: `BuildingSnapshot.Method`; capacity and expansion cost are method-aware. `WorldSnapshot.Technologies[]`
  `{Id, Name, BuildingType, Kind, FromYear, Available, BackgroundOnly, Improves[], SharePermille, OutputSharePermille,
  PatentUntilYear, HistoryId, BatchesPerLevel, WagesPerLevel, ConversionPerBatch, BuildCostPerLevel, RetrofitCostPerLevel,
  LicencePerBatch, UnitCostPerBatch}`.
- Planning: `Simulation.EstimateBuilding(city, type, method?)`, `Simulation.DefaultMethod(type)`,
  `Simulation.RetrofitOptions(buildingId)` → (method, cost, monthly gain).
- Metrics CLI: `--tech-metrics FILE.csv` (year, method, share, output share).

## Not in this ADR (seams)
- New works types and goods for the long Era III–IV chains (bar iron, steel, engineering, chemicals, electricity, rubber, motor):
  the method shape already covers them; each needs goods, recipes, markets and plots.
- Power as a modifier (engine vintages changing steam-driven methods' coal use); transport and communications stay in ADR-007/008.
- Know-how: a new method could start the family's know-how lower (Bessen's learning-by-doing). Dynasty's `KnowHowFactor`
  multiplies alongside today.
- AI houses (`AiSystem`) still evaluate builds at base figures; they build the newest method through `FirmActions.Build`.
  `Technology.RetrofitGain` is the hook for their re-equipping decision. Credit, politics and dynasty plant values use base cost.
