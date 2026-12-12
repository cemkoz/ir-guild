---
title: Technology data — from the historical register to the game's method lineages
author: Research team
date: 2026-12-12
status: proposal agreed with Graphics (Compendium Arts page, PR 24) and Engine; Engine owns the data/game shape and its ADR
---

# Technology data: from the historical register to the game

## Two layers
1. **History layer** (Gemini T3a/T3b, `data/history/technologies.yaml`, schema
   `data/schemas/history/technologies.schema.json`): one entry per *method*, with sourced dates (invention,
   first commercial use, patents, diffusion) and sourced **coefficients per unit of output** (labour hours,
   inputs, coal, capital) for a typical installation. Methods form lineages through `replaces`, grouped by
   `family` and `era`; `kind` says whether adoption historically meant re-equipping (`upgrade`) or building
   anew (`new_building`).
2. **Game layer** (`data/game/technologies.json`, Engine's shape; the Compendium spec in PR 24 proposes it):
   one record per method with `family`, `building`, `kind`, `improves`, `requires`,
   `historicalIntroYear`, `effects` and `calibration`.

## Mapping (Research fills the values; Engine owns the shape)
| Game field | Derived from history |
|---|---|
| `id`, `family`, `kind`, `improves`, `requires` | same-named fields (`improves` = `replaces`) |
| `historicalIntroYear` | `first_commercial_use.year` (not invention year; the game's diffusion starts from first commercial use) |
| `effects.outputPerWorker` | ratio of labour hours per unit: replaced method ÷ this method |
| `effects.inputs` | `method.inputs` coefficients (waste factors etc.), converted to game units |
| `effects.coalPerUnit` | `method.energy.coal_per_unit` converted to game units (null for water and manual power) |
| `effects.capitalCostFarthings` | `method.capital.cost_d` × 4, rescaled to the game's building size |
| `calibration` | the history entry id plus `method.source`, or `placeholder-phase0` while T3a is pending |

**Deltas** shown on the Compendium node folio are computed by the client from two game records (this
method vs the one in `improves`), so no delta is stored twice.

**Uncertainty.** Where historians disagree on a coefficient (e.g. productivity of the early mule vs the
water frame), the history layer records the range and sources; the game takes the midpoint and the
Compendium can show the range as "contested".

**Knowledge states** (in use / available / expected / rumoured / unknown) are game state, not data; they
come from the sim's diffusion and the family's know-how, not from this file.
