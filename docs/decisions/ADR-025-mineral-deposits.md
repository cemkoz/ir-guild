# ADR-025: Mineral deposits under pithead plots

**Status:** accepted (2026-12-13). **Owner:** Engine (loans/wages thread). Amends ADR-003 (plots). Requested by Cem: "you shouldn't be
able to choose between coal and iron, there should be specific coal/iron deposits that you build the respective mine on."

## Problem
Pithead plots were generic: any pithead in a town with a coal endowment took a coal pit, and the same plot could take an ironstone mine.
Mineral wealth was a town-wide flag, so the map could not show what lay where, nothing ran out, and Teesside's ironstone existed in 1770.

## Decision
- **One deposit per pithead plot** (`data/game/deposits.json`): mineral (a good: `coal`, `iron_ore`), name (the seam or field), size class,
  optional `discoveredYear`. Plot ids are unchanged (ADR-003), so `plots.json` and saves keep working.
- **Build rule.** A mine goes only on a proven, unexhausted deposit of its mineral. Other works may not use deposit ground, proven or not,
  so furnaces cannot crowd out seams. A pithead plot without a deposit (London's two) is ordinary ground for furnaces.
  `FirmActions.Fits` / `PlotSnapshot.Suits` carry the rule for the sim, AI and client; `CanBuildAt` now asks for a proven deposit in the town.
- **Depletion.** Reserves = size level-years × the mine type's base output per level-year (coal pit 1,440 t, ironstone mine 2,880 t).
  Classes: small 350, medium 1,750, large 5,000. A mine extracts at most what is left; running cost per batch rises by up to
  `depthCostMax` (50%) as the deposit is worked out (deeper, wetter, thinner seams); a worked-out deposit stops the mine and can take
  no new one.
- **Discovery.** A deposit with `discoveredYear` is unproven ground until that January, then announced. Cleveland's Main Seam
  (Newcastle node stands for Teesside, ADR-018) is proven in 1850.
- **Extensions.** A private Act's new pithead plot (ADR-011) opens the town's extension deposit (coal, small–medium). Towns without
  one (London) cannot promote pithead Acts.
- **Background supply is unchanged.** Town endowments still stand for the rest of each coalfield; only works draw down deposits.

## Addendum: method-specific depth (requested by playtest, for the colliery capital refit)
- Each mining method has a **depth sensitivity** (`methodDepthSensitivity`, method id → multiplier on `depthCostMax`; default 1).
  Placeholders: horse gin 3, steam 1, deep shaft 0.5, Guibal fan and coal-cutting 0.4.
- **Firm works:** cost × (1 + depthCostMax × share of its plot's deposit extracted × sensitivity).
- **National field depth** per mineral (`fields`): D = cumulative British output (background and works, `WorldState.Produced`) /
  `shallowReserves`, capped at 1.
  - A method's unit cost gets × (1 + depthCostMax × D × sensitivity). That cost drives diffusion, the method chosen for new works
    and the background cost factor.
  - So the hinterland deepens too, and steam spreads because shallow coal runs out, not only because it is cheaper (Flinn 1984).
- Coal `shallowReserves` is a placeholder at 400 Mt game units, about the hands-off cumulative output to 1880 (D ≈ 0.34 in 1850).
- Seed 1, 131 years, current capital: horse gin share is 136‰ in 1830 without depth and 1‰ with it.
  Deep shaft is 217‰ in 1850 without depth and 450‰ with it.
- Playtest fits the sensitivities and the reserves to the diffusion anchors after refitting pit capital (PR 125).

## Placement (literature recall; sources per record)
| Town | Deposits |
|---|---|
| Birmingham (Black Country) | Thick Coal, medium; Black Country ironstone, medium (worked out from the 1860s historically) |
| Liverpool (SW Lancashire) | Wigan Arley/cannel, large; St Helens–Prescot, large |
| Manchester | Worsley (Bridgewater), large; Oldham–Ashton, large |
| Newcastle (Great Northern field, Teesside) | High Main, Low Main, Hutton, Durham steam coal, Northumberland coal, all large; Cleveland ironstone, large, 1850 |
| Sheffield (South Yorkshire) | Barnsley seam, large; Silkstone, large; Sheffield Park shallow coal, small |
| London | none |

## Calibration
Sizes were set so hands-off firm pits do not run dry before 1914 on the large fields. Lancashire, Yorkshire and the North East grew to
1913. The Black Country's medium seams are the ones a heavy-extracting player can exhaust. A first pass (small 60 / medium 150 /
large 400 level-years) ran most fields dry by 1850, because technology multiplies output per level about 4–5×.

Scorecard (8 seeds × 131 years; `irguild-playtest gaps/sectors`, `scorecard.py`):
- Hands-off firm coal output is 6–10% below main: 1850 7,875 vs 8,370 t/month; 1890 7,530 vs 8,340.
- The league is 30–55% below main, because bots can no longer sink pits on any pithead plot.
- J rose from 18.1k to 28.6k. Almost all of the rise is two moments that main already missed by 40–100σ:
  - The coal-mining return rose from 95% to 127%, against a 10% target.
  - The economy-wide return rose from 95–183% to 103–242%, against an 11–22% target.
  - The direction is the expected Ricardian rent on scarcer seams.
- Every other family is flat or better. Cotton survival z² went from 24 to 0.4. Iron mature went from 5.8 to 0.5.
- J is noisy at this level: three data variants gave 16.9k, 20.2k and 28.6k.
- The coal-rent miss sits with calibration (playtest thread): pit conversion cost and background coal supply elasticity.

## Consequences / open
- Map icons: graphics reads `PlotSnapshot.Deposit` (mineral, size, remaining, proven) for icons on the town plan and Britain map.
- Prospecting (paying to prove ground), deposits for goods not yet in the game (copper, tin, salt, clay), and depletion of background
  endowments (the Black Country's ironstone collapse affected the whole district, not only firm pits) are left for later.
- London's two pithead plots have no seam; graphics may redraw them as yards.
