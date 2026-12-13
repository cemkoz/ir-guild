# ADR-016: Market overhang loss and saturating stock sums

Status: accepted (2026-12-13)

## Context
Hands-off runs to 1914 pile up market stock without bound: Manchester cotton cloth 215M yards, Newcastle coal 207M tons
(playtest, seed 1). Supply trends outrun household demand, prices stop above the floor, and nothing clears the overhang.
With higher coastal capacity, `EconomySystems.Trade` overflowed `long` around 1890–1914.

## Decision
1. **Overhang loss.** Each month, before prices, a market loses `overhangLossPerMonth × max(0, stock − target)` of each good.
   It stands for spoilage, storage costs, and goods drawn off to markets the model does not represent. Only the overhang
   decays, so normal equilibria near target are untouched. Steady-state overhang ≈ monthly surplus ÷ rate.
   Per-good field in goods.json; placeholder defaults by category: food and consumer goods 2%, intermediate goods 1%,
   raw materials 0.5% (placeholder-phase0; the playtest thread calibrates).
2. **Saturating sums.** Stock additions and in-transit tallies use `Math2.SatAdd`, so a runaway is a bad number, not a crash.

Firm inventories are not decayed (players carry storage risk via prices, not hidden losses).

## Consequences
State hash changes. Price levels in glutted markets rise slightly; playtest re-scores.
Option (2) in the playtest note, background supply responding to stock, is left to calibration if overhangs remain large.
