# ADR-003: City plots

Status: accepted (2026-12-12)

## Context
Cem asked for a second map layer: zoom from Britain into a town such as Manchester and place works on actual plots.
The client needs stable plot ids to draw against, and scarce land is a mechanism worth having in the sim
(urban rents and water-power sites).

## Decision
- Each city declares plot counts by kind in `data/game/cities.json` (`"plots": {"riverside": 6, "town": 8, ...}`).
  The kinds are `field`, `pithead`, `riverside`, `town` and `wharf`. Ids are `<kind>-<n>`, ordered by kind (ordinal) and then by n.
- Each building type lists the `plotKinds` it may stand on (`buildings.json`). An empty list means any plot.
- `Building.Plot` (an index into the city's plot list) is part of the hashed state. One building per plot. Demolishing frees the plot.
- `build` takes an optional `plot`. When it is omitted, the sim takes the first free suitable plot. The AI uses this.
- Snapshots expose `CitySnapshot.Plots` and `BuildingSnapshot.Plot`. Plot geometry is presentation only:
  the client holds it in `client/assets/city/<city>_plots.json`, keyed by the same ids.

## Consequences
- AI firms take a plot only if `aiPlotReserveShare` (0.34) of that plot kind stays free afterwards, so the player can always get in. They prefer the kind with most room.
- Manchester and Birmingham counts follow the art plans (`client/assets/city/<city>/plots.json`, `sim_plot_counts`).
- Land now binds. In a 30-year seed-42 run, AI rivals build about 75 works instead of about 170, and top net worth is similar.
- The counts are game-design values (`placeholder-phase1`), not historical.
- Planned follow-up: plots open as a town's population grows, so a town that the AI has filled can still be entered later.
