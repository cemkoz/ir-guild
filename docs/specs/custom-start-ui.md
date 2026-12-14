# Custom family start (ADR-032): client spec

Sim side merged (this PR). The client team builds the menu; nothing in `client/` changes in this PR.

## What the player chooses
On **New game, step 2 "Your house"** (`MenuSheets.ShowNewGameHouse`), after picking a preset card:
1. **Home town**: a dropdown below the cards. Options = `StartSpec.Towns(data)` (Manchester, Birmingham, Liverpool, Sheffield,
   Newcastle, London), preset's own town first and marked "(family seat)".
2. **Head's trade**: a dropdown of `StartSpec.Expertises(data)` names (e.g. "Ironmaking"). Default = the preset's
   (`StartSpec.PresetDefaults(data, preset).Expertise`).
3. Switching preset resets both to that preset's defaults.

## Live preview (same card, same style)
Build the start with `StartSpec(preset, town, expertise).Resolve(data)` and show:
- Cash `Ui.Money(rs.Cash)`, Starting works from `rs.Buildings`, Home town `data.Cities[rs.HomeCity].Name`.
- If a preset work could not move (e.g. the gentry's coal pit in London), one line in soft ink:
  "No coal at London: the coal pit is sold before you begin (+£1,000 cash)." (compare `rs.Preset.Buildings` with `rs.Buildings`).
- Head's know-how: the two highest of `rs.Family.Members[head].KnowHow` as "Ironmaking 0.7 · Trade 0.6".
- Short hint under the dropdowns: "Your family's skill moves to the trade you pick; it does not grow."

## Starting the game
- Single player: `new Simulation(data, seed, rs.Spec.ToString(), …)`. Save `sim.StartOptionId` as the save's `Start` (no format change).
- Step 3 subtitle: `House of X · Merchant-manufacturer · London · Trade`.
- Multiplayer lobby: each seat shows its family ("Ada: Landed gentry, Newcastle, Mining"). A player sets their own with
  `ChooseStart(spec)` (host: `LockstepHost.ChooseStart`; guest: `LockstepGuest.ChooseStart`) and the lobby updates when the
  host rebroadcasts. `LobbySeat.Start` null = the match start. Same two dropdowns plus preset, on the lobby sheet.

## Errors
Bad ids throw `ArgumentException` with a readable message; in the lobby a rejected choice arrives as a notice. With the dropdowns
above neither should happen.

## Mock first
Per Cem's rule, show him a mock of the changed step-2 sheet before building it.
