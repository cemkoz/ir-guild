# Multiplayer lobby screen (for the client owner)

Cem (2026-12-14): "a proper lobby where people can customise their houses, edit their nicknames etc".
The engine side is done (protocol 10, ADR-009 amendment "Lobby"). This note says what the lobby screen should show and
which calls to make. It replaces the current lobby list in `client/scripts/Multiplayer.cs` (`ShowLobby`).
Nothing here changes the sim. Everything is lobby-only: once the match starts, seats are fixed.

## Data the screen reads
- `peer.Seats`: a `LobbySeat` for each player, in seat order:
  - `Seat`, where 0 is the host.
  - `Name`: the nickname.
  - `House`: the house name, or null.
  - `FirmId`: the house's name in the game. It follows `House`, or `Name` when there is no house.
  - `Colour`: one of `Wire.HouseColours`.
  - `Start`: the family start string from ADR-032, or null for the match default.
  - `Ready`.
- `peer.MySeat`. Guests also have `guest.Mine`, their own seat.
- Match options, the same for everyone:
  - `peer.StartOption`: the default family for seats that pick none.
  - `peer.InteractiveDebates`.
  - `peer.AiHouses`: null means the scenario default.
  - `peer.AiDifficulty`.
  - Guests now see these live in the lobby, not only at the start.
- `LobbyChanged` fires on every change. `Notice` carries refusals such as "Someone here is already called Ada." or "Another player has that colour." Show them as a toast.

## Layout
1. **Header**: the room code (or the IP list) as today.
2. **Seat cards**, one per player, up to 4, in a 2×2 grid or a column:
   - A colour swatch, the house name in large type (`FirmId`), the nickname in small type, and "(host)" / "you".
   - The family summary: the preset name, the town and the head's expertise, using `StartSpec.Parse(Start ?? StartOption)`
     and the ADR-032 helpers.
   - A ready badge: "Ready ✓" or "Choosing…". The host's seat is always ready.
   - **Your own card is editable**:
     - Nickname field, 1–24 characters.
     - House name field, up to 32 characters. The placeholder is "<nickname>'s house"; an empty field means none.
     - Colour row: 8 swatches, with swatches taken by others greyed out.
     - "Family…" button, which opens the custom-start picker from `docs/specs/custom-start-ui.md`.
     - A "Ready" toggle (guests only).
   - Send an edit when a field loses focus or Enter is pressed, not on every keystroke.
3. **Match options**:
   - Host: editable. Default family, Great Debates on/off, rival houses (the existing picker) and rival skill.
   - Guests: the same options, read-only.
4. **Footer**:
   - Host: "Start the game (N players)". Disable it until `host.AllReady`. Its tooltip lists who is not ready yet.
   - "Leave".

## Calls
| Action | Host | Guest |
|---|---|---|
| Nickname / house / colour | `host.EditMySeat(host.Seats[0] with { Name = .., House = .., Colour = .. })` returns an error string or null | `guest.EditSeat(name:, house:, colour:)`. Pass `house: ""` to clear the house name. |
| Family | `host.ChooseStart(start)` (throws ArgumentException) or `EditMySeat(... with { Start = .. })` | `guest.EditSeat(start: ..)` or `guest.ChooseStart(start)`. Pass `""` / null to use the match default. |
| Ready | always ready | `guest.SetReady(true/false)` |
| Match options | `host.SetMatchOptions(start:, debates:, aiHouses:, aiDifficulty:)`. Pass `defaultAiHouses: true` to reset to the scenario default. | read-only |
| Start | `host.StartMatch(seed)` uses the lobby options | none |

Rules the host enforces, so the screen should not duplicate them beyond greying out choices:
- Nicknames are unique, ignoring case.
- House names are unique.
- Each colour is used by one seat only.
- A family start must be valid.
- Any edit to a seat clears that seat's ready flag, and any change to the match options clears every guest's ready flag. Say so in small print under the Ready toggle: "Changing anything un-readies you."

## Colours (suggested paint; ids are fixed)
| id | suggested | | id | suggested |
|---|---|---|---|---|
| madder | #A23B2C | | umber | #6B4A2B |
| prussian | #1F3B5A | | viridian | #2F7A68 |
| sap | #5B7A2E | | indigo | #3A3F7A |
| gamboge | #D9A21B | | rose | #C2667A |

Use the house colour wherever the game marks a player house:
- The ledger and rankings.
- Map pins for a house's works.
- The "How they split" Parliament card.
- Multiplayer status.

The colour is not sim state. Keep it with the save (`SaveGame.File.Seats` already serialises `LobbySeat`, so it does).

## Saves and rejoining
- Saved seats keep their house names, colours and starts.
- A player rejoining a running or resumed match takes back the seat with their nickname, as today. So a nickname changed in the lobby is the one to type when rejoining.
