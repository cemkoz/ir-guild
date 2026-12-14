# Town plots v2: more slots for a bigger catalogue (spec for the client owner)

Status: sim steps 1–2 shipped 2026-12-14. Leased ground (step 3) is deferred, because hands-off peak use is 24% and
plots don't bind yet; it returns with goods wave 1 if needed. Client owner: ChatGPT.

**Shipped (sim):** base plots in `data/game/cities.json`. Growth plots come from `tools/towns/build_towns.py --keep-base`
(`GROWTH_COUNT`, log-spaced between the 1770 population and the census peak). New plots take the next ids, kind by kind.
A plot id that used to be a growth plot (e.g. Manchester `riverside-10`) is now a base plot, open from 1770. Saves keep
their buildings. The growth ring is renumbered after the new base plots, and `CitySnapshot.Growth.UpcomingPlots` lists
each plot with its opening population. Probe (4 seeds × 141 years, 6 rival houses): peak use is 24% of open plots,
against 42% on main.
Do not start the redraw until Cem approves a mock (rule of 2026-12-13: every screen redesign is shown to Cem first).

## Why
Goods waves 1–2 roughly double the works types (17 → ~33: woollen mill, maltings, brewery, cattle farm, salt works,
vitriol works, soap works, glassworks, pottery, brickworks, timber yard, print works, sugar house, tobacco works,
paper mill, tannery). Today's hands-off runs (4 seeds, 8 AI houses, 1911) use at most 39% of a town's plots
(Manchester 8–12 of 31, Sheffield 6–7 of 26, Birmingham 2–10 of 22, London 0–4 of 38). Plots are not binding yet, but
with twice the trades, AI houses focused by sector, and a player plus rivals, the same rule would fill Manchester.
Target: peak use ≤ 50% hands-off and ≤ 75% with player + bots, so plots shape *where* you build, not *whether*.

## Sim side (Claude, with wave 1)
1. **Base plots about ×2** in `data/game/cities.json` (ids stay `<kind>-<n>`; new plots get the next numbers, so
   existing ids and saves keep meaning). Indicative 1770 counts:

   | Town | Now (base + growth) | v2 base | v2 growth | Notes |
   |---|---|---|---|---|
   | London | 30 + 8 | 44 | 36 | wharves along the Thames; field plots east (Bow, Stratford) |
   | Manchester | 23 + 8 | 30 | 34 | riverside mills early, town/field plots later |
   | Birmingham | 14 + 8 | 22 | 26 | town plots (workshops); canal wharves from the 1790s |
   | Liverpool | 19 + 8 | 26 | 28 | docks: wharf plots open with dock building |
   | Sheffield | 18 + 8 | 24 | 26 | riverside (water wheels) early, field (crucible/steel) later |
   | Newcastle | 18 + 8 | 24 | 26 | pitheads + staithes (wharf) |
   | Leeds (new) | — | 20 | 24 | riverside (Aire) woollen mills, field plots |
   | Potteries (new) | — | 18 | 20 | pithead (coal + clay), canal wharf from 1777 |
   | Glasgow (new, wave 2) | — | 22 | 28 | Clyde wharves, riverside |
   | Bristol (new, wave 2) | — | 22 | 18 | wharves (sugar, tobacco), town plots |

2. **Growth plots follow population** (ADR-026): one plot opens per fixed step of peak population above 1770
   (step = P1770 / base plots, rounded), replacing today's 8 hand-placed thresholds. A town that grows 3× has ~3× the
   plots; a stagnant one stays small. The order plots open in comes from `plots.json` (`opens_order`), so the
   map fills outward.
3. **Buy ground (soft cap).** New command `lease_ground {city, kind}`. When every open plot of a kind is taken, a
   firm can open an extra edge plot. The premium is a ground rent that rises with how full the town is:
   `rent = base_rent × (1 + 4·(taken/open)^2)` per month, plus a one-off survey fee. There is at most
   max(4, 15% of base) leased plots per town, and AI houses lease only when the expected return clears hurdle + rent.
   No hard wall before that cap. These plots draw as a generic "outskirts" ring, so they need no art per plot.
4. Snapshot: `PlotSnapshot.OpensAtPopulation`, `PlotSnapshot.Leased`, `CitySnapshot.PlotsFree[kind]` and
   `CitySnapshot.GroundRent[kind]`. All are additive.

## Client side (ChatGPT)
1. **Redraw the six town plans** (`client/assets/city/<town>/plan*.svg`, all era editions) to hold the v2 counts.
   Keep the 2400×1600 canvas, and use smaller plots near the core. Works plots run about 60% of today's footprint at
   1770 scale, because levels stack on one plot. The visual size should grow with `Level`, not with plot area.
2. `plots.json`: add the new plots (same schema), plus a new `opens_order` integer per growth plot (lower opens
   first, inner to outer), plus 6–10 `outskirts` anchor points per town for leased plots.
3. **New towns:** draw plans for Leeds and Potteries (wave 1), and for Glasgow and Bristol (wave 2), in the same
   engraved-ledger style with all six era editions.
4. **Plot colour = sector colour** of the works on it (docs/specs/sectors-and-colours.md). Vacant plots keep the
   kind wash and badge (CityPlotMarks).
5. **Density:** at Britain-map zoom, show per town only `free/open` plots by kind as a small bar. Detail goes in the
   town view, per the disclosure rule (Row → Folio → Ledger page).
6. **Buy-ground affordance:** when the build list's chosen kind is full, the button reads "Lease ground at the
   edge: £X/month", with a hover that explains the rent curve.

## Acceptance
- Hands-off 16 seeds to 1911: peak plot use ≤ 50% in every town; with the bot league ≤ 75%. Leased plots appear in
  < 25% of seeds.
- No existing plot id changes meaning; old saves load.
- The towns refit stays within ±7% of census (re-run `towns-calibrate`).
