# ADR-032: Custom family start (home town and expertise)

**Status:** accepted (2026-12-14). **Owner:** Engine (start-family thread). Builds on ADR-013 (dynasty, know-how) and ADR-009 (lockstep).
The menu is out of scope here: client needs are in `docs/specs/custom-start-ui.md`.

## Problem
Cem (2026-12-14): "You should be able to customise your starting family more in the launch menu: choose your town, industry
expertise and so on." Today a start is one of two presets (merchant, gentry) in `scenario.json` + `dynasty.json`.

## Options considered
1. **Point budget** (20 points at shadow prices for cash, land, works, know-how, class; town, faith, age, children free). Rejected by Cem
   in favour of something simpler.
2. **Presets + free home town + free head's main expertise.** Chosen (Cem, 2026-12-14).

## Decision
- A start is a `StartSpec(Preset, Town?, Expertise?)`, wire form `preset[/town[/expertise]]` (e.g. `gentry/newcastle/mining`,
  `merchant//trade`). Empty or omitted segments keep the preset's choice.
- **Canonical form** drops choices equal to the preset's own, so `merchant` = `merchant/manchester/textiles`. A bare preset id builds
  exactly the pre-ADR world: old saves, replays and tests are unchanged.
- **Town**: any British town with plots (`StartSpec.Towns`), not an overseas port. The firm's home town, country-seat county and the
  preset's free works move there. A work the new town cannot hold (no deposit, e.g. a coal pit in London) is paid out at its
  `buildCostFarthings` in cash, so a town choice never destroys wealth.
- **Expertise**: any `dynasty.json` industry. The head's main industry (highest know-how) and the chosen one **swap levels in every
  family member**. Total family skill is unchanged; only its direction moves (e.g. merchant//iron: head iron 0.7, trade 0.6).
- Nothing new in `WorldState`: the spec only shapes the initial state, which `StateHasher` already covers.
- `Simulation(data, seed, startOption, …, externalStarts)`: `startOption` takes a preset id or a wire string. `externalStarts`
  gives each external firm its own start (null = `startOption`). `Simulation.StartOptionId` returns the canonical wire string.
- **Multiplayer** (protocol 9): `LobbySeat.Start` (canonical, null = match start). Guests send `family {start}` in the lobby; the
  host checks it (bad start → notice, seat keeps its old choice) and rebroadcasts the lobby. `LockstepHost.ChooseStart`,
  `LockstepGuest.ChooseStart`. `start`/`resume` carry seats with their starts, so saves and hot-joins rebuild the same world.

## Balance
See `playtest/reports/2026-12-14-custom-starts.md`.

## Consequences
- Client saves already store the start as a string: a wire string saves and loads with no format change.
- AI houses are unchanged.
