# GUI brief for the client team: pending specs, in priority order

Written 2026-12-14 for the client owner (ChatGPT). It gathers every open client spec in `docs/specs/` in one place.
Each item has one paragraph; the linked spec is the source of truth, with the data, commands and acceptance checks.

**Checked against `client/` on main at de60f00.** None of the specs below is built yet: there have been no client
commits since the GUI handoff (PRs 190–194) apart from PR 200's multiplayer fixes. Nothing has been dropped for being done.

## Standing rules (from `docs/handoff/gui/client.md`, `graphics.md`, `audit.md`)
1. **Mock first.** Any new screen, or any redesign of a menu or screen, goes to Cem as a mock, and he approves it *before* you
   build it. Small fixes, and new information added in the existing style, need no mock. Each item below says which kind it is.
2. **Keep the "merchant's engraved ledger" style** (`docs/art/`, `UiTheme.cs`, `client/scripts/Widgets/`). Don't restyle
   existing screens without an approved mock. Money is decimal pounds (£1,204.38). Text stays large and the UI uncluttered.
3. **Don't touch `src/`** (the sim and the network code; ADR-001 determinism). The client reads `WorldSnapshot` and sends
   `SimCommand`s through `g.Do`, and never mutates state. If you need a field or a command, ask for it in a spec note.
4. The sidebar never scrolls sideways: check with `--overflow`. Use `g.Me` / `g.IsMe`, never `IsPlayer`.
5. Done means `dotnet build client/IRGuildClient.csproj` is clean, the "Godot client compiles" CI job passes, and the PR has
   screenshots (`godot --path client -- --start merchant --demo --advance 12 --screenshot …`).

## Dependencies on sim PRs
Three specs read fields that are not on main yet. Build them once their PR merges, and check the PR list first.
- **Accounts bridge**: `FirmSnapshot.Storage` and `WorksBridge` are in [PR 203](https://github.com/cemkoz/ir-guild/pull/203).
- **Sectors and colours**: `GameData.Sectors` and `GoodSnapshot.Sector` are in [PR 210](https://github.com/cemkoz/ir-guild/pull/210).
- **Multiplayer lobby**: protocol 10 (`EditMySeat`, `SetReady`, …) is on branch `claude/project-thread-e17d25`; no PR yet.

Everything else is on main now.

---

## Priority 1: broken or misleading information

**1. Firm accounts: the works-to-firm bridge and the Warehousing line.** [accounts-bridge-ui.md](accounts-bridge-ui.md)
(spec on PR 203's branch until it merges). Cem saw works lines summing to +£47 beside an operating loss of −£6, and "Building
−£1,500" listed among the costs but left out of their total. Once PR 203 merges, warehousing leaves `Carriage` and gets its own
`Storage` field, so the card's listed costs stop adding up until you add a "Warehousing" line. The four musts: the Warehousing line;
capital below the line ("Spent on building" and "Cash flow after building" after Operating profit); the "From works to operating
profit" bridge block; and "Works, at quoted prices" as the label under the works list. The fifth item, unsold stock on offer, is
optional. The Ledger tab (`Ledger.cs` AccountLines) already puts Building below the line, but the firm card does not
(`Main.cs:1121` lists `Line("Building", …)` among the costs), and you can fix that part now. *No mock: information in the existing style.*

**2. Hide goods that are not in play.** [goods-visibility-ui.md](goods-visibility-ui.md). Ready on main. Every goods list (market board,
price current, commodity picker, route and order builders, warehouse, selling desk, Industry card) shows a good only when its
status there is `Active` or it is in `FirmSnapshot.GoodsInPlay`. Closed and not-yet goods are never shown, and dormant ones sit behind a
"show all goods (N more)" toggle. In the build list, works types that open within 10 years show greyed with "from 18xx". This
matters more each week: the catalogue is growing from 20 goods to about 44. The acceptance figure is 10 goods on the London board
in 1770, where 20 show today. *No mock for the filter. The category grouping can wait for item 10, which replaces it with
sectors.*

**3. Multiplayer: out-of-sync wording.** [mp-resync-ui.md](mp-resync-ui.md). Ready on main, and small. The red banner's "Save nothing
from this match; start a new one." is now wrong: the host's save stays good, so the banner should say "The host's save is still good: load it and everyone
rejoins." While `guest.Resyncing` is true, show a small "Resyncing with the host…" status instead of OUT OF SYNC, with no
modal. *No mock.*

**4. Institutions: upkeep wording.** [institutions-ui.md](institutions-ui.md) §4. The checkbox reads "Pay its upkeep each January"
(`Civic.cs:254`, and the Found sheet cost line at `:417`), but upkeep is paid monthly. Change the text to "Pay its upkeep". The rest of
that spec is item 11. *No mock.*

## Priority 2: features the player can't see without a screen

**5. Staffing control for player works.** [staffing-ui.md](staffing-ui.md). Ready on main, and **the most urgent item in this
priority**. Since ADR-029, player works no longer stand themselves down, and the player has no control in the client to do it.
So a losing works runs on at full wages. Add a "Staff" OptionButton next to Pay in the works panel (stood down, 25%, 50%, 75%, full complement)
that sends `SetStaffingCommand`, with the hint that re-hiring costs a month's wages. Add a "STOOD DOWN" status for `Unstaffed`.
Optionally, add a "loses £X a month at full staff" line so the player knows when to use it. *No mock: one control in an approved panel.*

**6. Newspapers.** [newspapers-ui.md](newspapers-ui.md). The sim side is complete (`WorldSnapshot.Press`, seven commands), but
nothing shows it, so papers, adverts, attacks, campaigns and ownership are invisible. Cem asked for five things: the paper itself
(a readable front page with 12 issues to flip back through); one composer for attacks, campaigns and notices, with live cost and acceptance
and a preview that prints exactly what was typed; adverts with the brand premium before and after; an owner's panel (price, buy,
editorial line, causes, intelligence, circulation history); and the taxes on knowledge. *Mock first. These are new screens, so start
with the front page and the composer.*

**7. Custom family start in the New Game menu.** [custom-start-ui.md](custom-start-ui.md). Sim merged in PR 208 (ADR-032). On step 2,
"Your house", add a Home town dropdown and a Head's trade dropdown under the preset cards, and a live preview (cash, works, a note
for any works sold because the town can't hold them, and the head's top two know-hows). Then start the game with the
`StartSpec` string. *Mock first, which the spec asks for.* Build this before item 8, because the lobby reuses the picker.

**8. Multiplayer lobby.** [mp-lobby-ui.md](mp-lobby-ui.md). Spec and engine are on branch `claude/project-thread-e17d25`, waiting
for a PR. This replaces `Multiplayer.ShowLobby` with seat cards, at most four. Each card shows a colour swatch, the house name,
nickname, family summary and ready badge. Your own card is editable (nickname, house name, colour, "Family…" opening item 7's
picker, and Ready). The host edits the match options and guests see them read-only. "Start the game" stays disabled until everyone
is ready. Then use the house colour wherever the game marks a player house (ledger, rankings, map pins, Parliament split, MP status).
*Mock first: new screen.*

**9. Free-text speeches in single-player.** [free-text-speeches-clerk.md](free-text-speeches-clerk.md). Ready on main. A
deterministic clerk (`SpeechClerk.Label`) now labels typed speeches without an LLM. Show the existing free-text box in single-player
above the ADDRESS / ARGUE FROM / CITE menus. Enable Deliver when there is text or at least one tick. Show the line "The clerk
records: …" so the player sees what was heard, and replace the footnote about online judges. *No mock: the box already exists in
multiplayer.*

## Priority 3: polish and consistency

**10. Sectors and one colour scheme.** [sectors-and-colours.md](sectors-and-colours.md) (on PR 210's branch until it merges).
There are 11 sectors, each with a fixed colour from `GameData.Sectors`. Every goods or works list groups by sector under collapsible
swatch headers. Icons take the sector colour as the wash inside their category frame. Price-graph lines take the sector colour,
with dash patterns to tell apart two goods of one sector. Works badges on the town plan take their sector colour. The reserved
colours (profit/loss, madder for the player, gilt for money) stay reserved, and the client holds no hard-coded goods-to-colour
tables. Each swatch needs 3:1 contrast on paper `#EFE6D2`. Do this together with item 2's grouping. *Mock first: it changes the
look of existing screens, so show one sheet (market board, build list, price graph, town plan) before rolling it out.*

**11. Institutions: the remaining gaps.** [institutions-ui.md](institutions-ui.md) §1–3. First, draw founded institutions on the
town plan with `CivicArt.Draw`, plus dashed "Civic site · Found here ›" boxes that open the Found sheet. This needs `civicSites` in
`client/assets/city/<town>/plots.json`. Second, show the Learning effects lines in the Learning dropdown (wage, retrofit, learning
speed, early methods). Third, let Restyle change the material as well as the style. *Built to the approved institutions mocks in
`/mnt/project-files/graphics/institutions/`, so no new round is needed.*

## Parked (don't build yet)
- [incumbents-ui.md](incumbents-ui.md): a draft that waits for the sim to choose an ADR-031 variant and add the snapshot fields.
- The GUI audit's proposals ([docs/handoff/gui/audit.md](../handoff/gui/audit.md)): none are approved. Treat them as mocks to show Cem,
  not as work orders.
