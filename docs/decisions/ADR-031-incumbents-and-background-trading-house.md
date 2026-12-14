# ADR-031: Incumbent works and a background trading house

Status: **trading house accepted (2026-12-14); incumbents parked.** Cem chose "Trading house, k = 1.2": `economy.json` sets
`carriersPayWedge: true` and `carrierYieldMultiplier: 1.2`. The incumbent keys stay in the code, off. Report: `playtest/reports/2026-12-14-incumbents-and-trading-house.md`.

## Context
Cem wants profit to equal a firm's cost advantage over the baseline it displaces, and an integration premium. He asked for two tests:
1. **Incumbents.** Local works that are on the map from the start and supply the baseline. They are always staffed, use old
   techniques, innovate slowly, build no supply chains, and may run at a loss.
2. **Background trading house.** Automated carriers that run profitable routes unless a player already runs them, so markets
   equilibrate geographically.

Today each town's background workshops run only when a batch pays at local prices. That makes a step supply at the background unit
cost c_b. Carriers close gaps at mid prices, while firms pay the wedge (half spread + 3% fee) at both ends, so no firm can profit
from domestic trade.

## Mechanism (all in `economy.json`)
| key | default | meaning |
|---|---|---|
| `incumbentMode` | 0 | 0 = as now. 1 = always run. 2 = utilisation falls linearly to 0 as the margin falls to −band × unit cost. 3 = as 4, and capacity exits at λ/month while losing (no re-entry). 4 = staffed regardless (running cost sunk), but materials are bought only while output value covers them. |
| `incumbentShare` | 1 | share of the town's background capacity that incumbents run |
| `incumbentOnTop` | false | true: the background keeps all its capacity and incumbents add `incumbentShare` on top |
| `incumbentSmoothBand` | 0.2 | band for mode 2 |
| `incumbentExitPerMonth` | 0 | λ for mode 3 |
| `incumbentTechLocked` | false | incumbents keep the base method's cost, inputs and output (no diffusion) |
| `incumbentCrowdOut` | 0 | incumbent capacity falls by this share of firms' capacity in the same good and town |
| `carriersPayWedge` | false | carriers need the wedge at both ends on top of their margin, as firms do |
| `carrierYieldMultiplier` | 0 | on a lane where a non-AI firm has goods on the road, carriers trade only gaps above k × their cost (carriage + margin + loss + wedges) |

State: `WorldState.IncumbentCapacity` (mode 3 only) and `IncumbentLossFarthings` (a probe). Both are hashed, and neither adds
bytes to the hash when off.

Lane detection is by route endpoints (from, to, good). A multi-hop player route doesn't protect the single links it crosses.

## Findings (8 seeds; details in the report)
- **Mode 1, always on, can't be used.** Loss-making incumbents keep buying inputs at any price, so intermediate demand becomes
  perfectly inelastic. Pig iron goes to £59 against £5–9, and pooled returns reach 131–287%.
- **Exit without re-entry (mode 3) raises rents.** Capacity leaves during slumps and never comes back: λ 0.10 gives 103% hands-off in 1770.
- **Mode 4 (staffed, materials rule) lowers the hands-off profit rate toward history.** The 1800 economy-wide moment's z² falls from
  267 to 58. But it inverts the integration premium: the integrator bot falls from 7.6% to 0.3% CAGR. It also breaks the Liverpool to
  Manchester cotton gap (z² 422 → 1,096). The rollout bot is unchanged at 11–14%.
- **Carriers paying the wedge is a clear gain.** Scorecard J falls from 843 to 588 (to 1815), and the cotton gap is fixed (z² 422 → 3).
  Trading bots go from −2…−3.5% to +4…6% CAGR. The AI trader no longer dies, AI-house survival rises from 52/64 to 58/64, the top
  house's share falls from 45% to 35%, and the worst town census gap falls from 23% to 11%.
- **The step-back multiplier k is a rent dial with a threshold.** Arbitrageur median CAGR: 6.0% (off), 8.3% (1.2), 25.5% (1.3),
  23.7% (1.5), 27.7% (2.0). At 1.2, 3 of 8 seeds already reach ~17%.

## Decision
Land `carriersPayWedge: true` with `carrierYieldMultiplier: 1.2`. Keep the incumbent keys in the code, off, until the integration
problem has a fix. The candidate fix is incumbents with a sunk-labour share below 1, so they are partly price-elastic.

## Addendum (2026-12-14): honest works books
Cem chose "Honest books + add alkali buyers". `economy.worksProfitOnSales`: a works selling locally books profit only on the
share of its month's output that its firm sold in that town (the rest is written off from Sales). The build estimate sells only
what the town absorbs in a month. Interim soda demand in cities.json `industrialDemandPerMonth` (calibration log, 2026-12-14).

## Addendum (2026-12-14): background workshops taper
`economy.backgroundSmoothBand` (0.1): below break-even a background workshop's output falls linearly to 0 at a loss of 10% of
unit cost, instead of stopping outright. Default 0 keeps the old on/off rule and the old state hash. Calibration log, 2026-12-14.

## Addendum (2026-12-14): damped carriers
`economy.carrierFlowMemory` (0.1): carriers set a lane's weekly flow to a slow average of past flows plus
traderShareOfStockPerMonth × the gap-closing quantity, instead of adding that term to last week's flow. The old rule cycled on
thin lanes (Newcastle coal to London 0 ↔ 18k a week). WorldState.CarrierFlowAvg (hashed; empty when 0). Calibration log, 2026-12-14.

## Addendum (2026-12-14): depth-scaled carrier margin
`economy.carrierDeepMarketShare` (0.1): carriers' minimum margin and market fee scale with market depth, from 10% of the full
rate at the base spread to the full rate at bidAskSpreadMax; spreads are paid in full. A firm on a deep lane pays the full fee, so
deep staple arbitrage is thin for players while thin lanes keep the ADR-031 trading margin. Calibration log, 2026-12-14.
