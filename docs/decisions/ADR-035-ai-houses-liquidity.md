# ADR-035: AI houses: why they go broke, and trade choice by return

Status: accepted (2026-12-14). Cem: "we still haven't fixed the bot houses specialisation making them broke? This will need a refactoring
anyways as we change the economy completely by adding more goods and industries."

## Findings (probe: 32 seeds × 80 years × 8 houses, hands-off, 256 house-runs)
Traced bankruptcies month by month (works opened and closed, firm accounts). Houses did not die from their specialisation. They died from:
1. **Working capital.** The cash reserve covered three months of wages only. A mill's cotton or a forge's pig iron is most of its outlay,
   so a house that spent down to the reserve on plant went into overdraft at the first slow month.
2. **Sell routes that stopped paying.** A house shipping its own output to a dearer town (Newcastle coal to London) kept the route after
   prices moved. Carriage of £676 a month against £800 of works profit drained it for years while every works showed a profit.
3. Overdraft retrenchment sells the weakest works at the 50% demolition refund. That destroys capital. But keeping sound works and riding
   the overdraft is worse (212/256 alive), so this rule stays.

Opening trades and towns made things **worse**: houses crowd into the same high-return trades.

Re-run on main after PR 209 (honest works books): caged 232/256 alive (90.6%), chosen settings **246/256 (96.1%)**, top-house share 0.33 → 0.34,
median manufacturers' net worth −6%. Deaths left: Ellerby 6, Corvell 2, Garside 1, Halden 1. The table below is from before PR 209.

| Variant (`aiStrategy`) | Alive / 256 | Top-house share (median) |
|---|---|---|
| ADR-015 cage (no strategy) | 236 | 0.37 |
| + working-capital reserve | 242 | 0.35 |
| + reserve + drop losing sell routes (**chosen**) | 241 | 0.32 |
| sell-route check only | 229 | 0.34 |
| retrench only losers | 212 | 0.36 |
| open trades and towns, haircuts 0.4/0.5 | 207 | 0.42 |
| open, haircuts 0.6/0.7 (with reserve) | 238 | 0.38 |
| open trades only, haircut 0.5 (with reserve) | 237 | 0.38 |

## Decision
`scenario.json → aiStrategy` (absent = ADR-015 exactly):
- `workingCapitalReserve`: reserve = 3 months of each works' whole outlay (inputs + wages + running, from its last closed month). A new works
  must also cover 3 months of its own outlay.
- `dropLosingSellRoutes`: monthly, drop a route selling the house's own output elsewhere once the far bid less carriage no longer beats the
  home bid. The works then sell at home.
- `retrenchOnlyLosers`: off (see 3).
- `outsideFocusHaircut`, `awayTownHaircut`: expected returns outside the house's trades or towns are judged at (1 − haircut). Both are
  **1.0** (shut) for now. After two idle years the trade haircut is waived (PR 196 rule).

## Next (with goods wave 1)
The catalogue grows by sector (`sectors.json`). Each house's focus becomes its sectors, so Halden (textiles) can enter woollens and printed
cloth, while it stays out of trades it does not know. The haircuts are then re-probed. Each wave's gate: hands-off survival ≥ 94% of
house-runs, top house ≤ 35% of AI wealth, and an AI house enters each new trade within 30 years in at least half the seeds.

## Determinism
Data only plus derived values; no new state.
