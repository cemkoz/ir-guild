# ADR-021: Profit-rate levers — convex agency loss and entry booms

Status: accepted (2026-12-13). Cem: "any recommendations to cut profit rates?" — chose (3) a convex span-of-control cost and (1) background
entry, then refined (1): "instead of background catch-up being direct, it just increases the probability of random demand/supply shocks …
if someone is making a lot of money selling coal in Birmingham, it should be more likely to trigger a coal boom event there", and "make sure
that the boom/bust mechanism only triggers after long periods of excess profit, say 2–3 years". Plot ground rents parked.

## Problem
Hands-off and league returns on operating assets run 55–100% a year against a historical 11–22% (moment_profit_rates); coal pits ~100%.
Nothing brings competitors in: background capacity follows exogenous trends only, and a firm can add sites with an agency loss that is
linear and capped at 25%.

## Mechanism
1. **Convex agency loss.** Loss per hired-managed establishment `L(m) = a·(m/span)^γ`, capped (`a` 0.08, `γ` 2, cap 0.6; span 4). Two managed
   sites lose 2% each, four 8%, six 18%, eight 32%. The marginal site costs `(m+1)L(m+1) − mL(m)` of managed output, which grows steeply:
   the family firm stays the efficient unit, as in the 1850s Lancashire evidence (171 workers per mill, few multi-mill firms).
2. **Entry booms.** Per town × good: π = annualised last-month profit of firms' works making it ÷ their build cost
   (operating assets). `E` = trailing mean (EMA, `windowMonths`) of π − (bank rate + ρ). Once `E` has stayed positive for `minRunMonths`,
   a boom fires with annual hazard `λ0 + κE`. Entrants then add `min(maxStep, closeShare·E/(r+ρ))` × the town's monthly output of the good
   (firms' and background), capped at `(maxFactor − 1)` × that output. They run as background workshops (`EconomySystems.BoomEntrants`): they use
   the town's background recipe, or else the first recipe making the good, buy inputs in the town, and pay background costs. So a boom
   bids up its inputs and only produces while it pays. The event resets the run, so a second boom needs another run. Sustained losses can
   trigger a slump symmetrically (`bustHazardShare`): entrants leave first, then the town's own background capacity shrinks (floor `minFactor`).
   Entry is sized by the *town's* output, not the background's. A first version scaled background capacity, and it saturated (×8) where firms
   dominate a good, such as Birmingham machinery and Sheffield steel, while rents persisted.
   It is driven by all firms' returns, not the player's own profit (no rubber-banding). The floor `λ0` stops rents persisting, and overshoot gives cycles.
3. **Signals.** Dispatch on each boom/slump; `SectorBoomSnapshot.HazardPermillePerYear` exposes the build-up as a rumour (Intelligence).

## Determinism
State `WorldState.Booms` (entrant output, factor, trailing excess, run, output seen, last event year, RNG) is hashed; one uniform draw per town × good per month.

## Calibration
Playtest owns `booms.json` and the agency-loss values; target: sector returns in 11–22% with early mechanisation windfalls kept
(see `playtest/calibration/LOG.md`).
