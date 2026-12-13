# GUI / client handoff (engine thread → new GUI owner)

State at **build-112** (main `13b67f5`, 2026-12-13). Owner of design decisions: **Cem**. This covers the Godot client
in `client/`. The deterministic sim in `src/` stays with the Claude engine/sim threads.

## 1. Ground rules (read first)

1. **Original game only.** No names, art, building lists or tech trees from The Guild, Anno, Victoria or anything else.
2. **Mock first.** Cem's standing rule: any new screen or menu redesign is shown to him as a mock and approved
   *before* it is implemented. Small fixes and adding missing information in the existing style need no mock.
3. **Don't restyle what exists.** Cem: "the stuff you showed me earlier was good enough". Add information in the same
   style; don't change the look of existing screens without an approved mock.
4. **The client never mutates sim state.** It reads `WorldSnapshot` and sends `SimCommand`s (`GameSession.Do`).
5. **Sidebar never scrolls sideways** (Cem). Check with `--overflow` (below) before merging card changes.
6. UI copy: short, plain, no "batches" (say "Made X of Y yards of cloth"), money in decimal pounds (`Ui.Money`),
   less text and subtitles, detail in hover cards rather than on screen.

## 2. What the GUI may and may not touch

| Path | GUI may | Notes |
|---|---|---|
| `client/**` | **edit freely** | C# UI in `client/scripts/`, assets in `client/assets/`, `project.godot`, `Main.tscn` |
| `docs/art/`, `client/assets/ui/_mock_*` | edit | style guide `docs/art/ui-style-guide.md`, menu/compendium/disclosure specs |
| `.github/workflows/release.yml` | edit with care | Windows build pipeline (section 6) |
| `src/IRGuild.Sim/**`, `src/IRGuild.Net/**` | **no** | Deterministic sim (ADR-001: no floats, no `System.Math`, hashed state). Ask the sim side for new snapshot fields or commands. |
| `CONTRACT.md` | **no** (read it) | The Command + Snapshot API. Changes need an ADR from the sim side. |
| `data/game/**`, `data/history/**` | no | Calibrated, sourced data |
| `tests/`, `playtest/`, `relay/` | no | `relay/` = Cloudflare multiplayer relay; a deploy drops live games |

**Asking for sim data:** write what you need (field/command, meaning, units) into a note in
`docs/handoff/gui/requests.md` or ask Cem to relay it. Snapshot money is `long` farthings (£1 = 960);
ratios are permille `long`s; never parse sim internals (`GameData` internals are not public).

## 3. Architecture

Godot 4.8 .NET, `net10.0` (own `client/global.json`). One scene, `Main.tscn`; everything is built in C# code.
`Main` is one `partial class` split over many files; each file owns one screen.

**Core**
- `GameSession.cs`: wraps the sim (`Simulation`), the snapshot `Snap`, `Do(cmd)`, `Me` (the human's firm id;
  **always use `g.Me` / `g.IsMe`, never `IsPlayer`** because MP seats are external firms), `Player`, `City(id)`,
  `Net` (lockstep, null in SP), helper gates (`OverseasOpen`, `HasAgency`).
- `Main.cs`: frame (top bar, right card with tabs Town/Firm/Markets/Rivals/Parliament/Family/Guide), `Refresh()`
  rebuilds the card each month or on demand, speed (`SetSpeed`, Space), args parsing (`_args`), `CloseOverlay()`
  and `_overlay` for full-screen sheets, `StatusText(BuildingSnapshot)`.
- `Ui.cs` (labels/buttons/money/qty, `Ui.Scale` = 1.25× text with 12 px floor), `UiTheme.cs` (theme, colours),
  `Folio.cs` (rows → folio detail pattern, `Folio.Numbers`, `Folio.Header`), `Widgets/` (graphics kit:
  `Kit.Label/Px/Serif/Bold/Italic/Caps`, `Palette`, `BandChart`, `Cards`, `Bars`, `Portrait`, `FamilyTree`,
  `EstateHouse`, `CivicArt`, `EraKit`; see `Widgets/README.md`; preview scene `WidgetPreview.tscn`).
- `RichText/`: `Rich.Label` markup `[good:id] [town:id] [term:x] [arts:id] [method:id] [house:id] [act:id]`,
  `Rich.Auto`, `Tips.Attach`. Every tooltip is a rich, lockable card (Godot native tooltips are off in
  `project.godot`). `TooltipText = "@key"` gives a card plus click-to-follow; `"~text"` gives a card only.
- `EraFrame.cs`: era UI kits by year (era I = the base look); `CityEditions.cs`: town plans redrawn by era.

**Map and town**
- `MapView.cs` (Britain map, routes, cargo along paths, ports abroad gated by `OverseasOpen`), `MapSeats.cs`
  (country-seat layer, hover card, click → house), `CityView.cs` + `CityPlotMarks.cs` (town plan, plots from
  `client/assets/city/<city>/plan.svg` + `plots.json` keyed by sim plot ids), `BuildList.cs` (build folio + method picker).
- Town card tabs: Market / Industry / Routes / Growth (`TownGrowth.cs` + `Civic.cs`: services, institutions,
  Found… sheet).

**Firm, family, politics**
- `WorksPanel.cs` (Firm tab works list + detail: why idle, fix buttons, pay premium, method/retrofit).
- `EstateScreen.cs` (house cutaway sheet, Family tab "Your family | Country seats"), `FamilyCouncil.cs`.
- `ParliamentPanel.cs`, `ParliamentScreen.cs`, `DebateOverlay.cs` (debates; MP-synced).
- `Notices.cs`: news popups and Year in Review. They pause the game; **Continue** on the last one restores the speed (PR 188).

**Books and screens**
- `Ledger.cs` (L key) + `LedgerWorks.cs`, `LedgerLoans.cs`, `LedgerLines.cs` (canals and railways).
- `PriceBook.cs` / `PriceChart.cs` / `Sparkline.cs` (Price-Current), `Dock.cs` (bottom dock and pinned goods).
- `Info/` (I key, Intelligence book: goods, houses, towns, overseas, afloat, dispatches, nation, booms).
- `Compendium/` (arts, goods, towns, glossary pages).
- `Logistics/` (warehouses, order builder, selling desk, logistics map; ADR-027) and `RouteDialog.cs` + `Routes/`
  (route planner sheet). These were built by the logistics thread.
- `MainMenu.cs` + `MenuSheets.cs` (title, begin, MP and house sheets), `CrestArt.cs` (house crest builder).
- `Settings.cs` (`user://settings.cfg`: zoom, music, "towns change with the times", etc.), `Music.cs`
  (MusicPlayer: `client/assets/music/*.ogg`, each loop plays twice with a 2.5 s crossfade, ♪ in the top bar).
- `SaveGame.cs`: a save = start + seed + tick + state hash + command log; loading replays it. Autosave each January.
  **Saves replay commands, so any sim rule change breaks old saves**: the sim side bumps the rules version.
- `Multiplayer.cs`: lockstep host/guest (ADR-009), relay room codes (ADR-010), hot-join, MP save/resume.
  The host runs the clock; guests mirror `Net.Speed`.
- `Tutorial.cs`: the guided first year (letters).

**Scaling:** we ignore Windows DPI. scale = (windowHeight/1200)^0.5 × Ctrl +/- zoom; minimum layout 1280×720; F11 toggles full screen.

## 4. Build, run, screenshot

```bash
# .NET 10 SDK: curl -sSL https://dot.net/v1/dotnet-install.sh | bash -s -- --channel 10.0 ; export PATH=$HOME/.dotnet:$PATH
# Godot 4.8 stable mono (linux x86_64) from GitHub releases → $G
cd client && dotnet build IRGuildClient.csproj
$G --headless --path . --import          # makes .import / .cs.uid files (commit them); may print "Aborted" at exit: harmless
DOTNET_ROOT=$HOME/.dotnet xvfb-run -a -s '-screen 0 1920x1080x24' $G --audio-driver Dummy --rendering-driver opengl3 \
  --resolution 1920x1080 --path . -- --start gentry --advance 3 --tab city --city manchester --towntab growth --screenshot /tmp/x.png
```
CI job "Godot client compiles" must pass. The sim's own gate is `scripts/quality-gate.sh`: don't run sim changes.

**Test args** (after `--`; parsed in `Main.cs`, `MainMenu.cs`, `Multiplayer.cs`):
- Start and time: `--start merchant|gentry` (gentry has works), `--seed N`, `--demo`, `--advance N` (months),
  `--months`, `--speed N`, `--load NAME`, `--save NAME`.
- Shots: `--screenshot PATH`, `--frames N` (frame to grab, default 8), `--shot`.
- Card and town: `--tab firm|city|markets|...`, `--city ID`, `--towntab market|industry|routes|growth`,
  `--view town`, `--plot ID|mine`, `--open list:row` (e.g. `build:spinning_mill`), `--build city:type`, `--works N|idle`.
- Books: `--ledger section:row` (works rows `b<id>`), `--pricebook GOOD`, `--pin GOOD`, `--dock`, `--info TAB`,
  `--compendium PAGE`.
- Family and civic: `--estate mine|<familyId>`, `--seats`, `--civic SERVICE`, `--found city:type`.
- Logistics: `--route from:to:good`, `--logistics`, `--warehouse`, `--order`, `--selling`, `--demo-orders`, `--demo-offer`.
- Menus, era and tutorial: `--menu house|begin|mp`, `--era N`, `--guided --letter N`, `--notices`, `--parliament`.
- Tooltips and input: `--tip a,b@x,y`, `--mouse x,y;x,y`.
- Multiplayer: `--host [--online] --name A --autostart 2`, `--join IP|CODE --name B`, `--relay URL`, `--mpsteps`.
- `--overflow` prints any card or town tab with a horizontal scrollbar (must print nothing).

Read `Main.cs` around the `_args` block for exact semantics before relying on a flag.

## 5. Contract with the sim (summary; `CONTRACT.md` is authoritative)
- Read: `WorldSnapshot` (`Snap`): cities (markets, plots, `Growth` incl. `Civic`), firms, buildings
  (status, profit to date, pay premium), routes/shipments, families (members, seats, know-how), politics,
  technologies, loans, logistics (warehouses, orders).
- Write: `SimCommand` records only, applied at the start of their tick (`g.Do(new XCommand(g.Tick, g.Me, ...))`).
  Rejected commands come back as dispatches; never pre-apply them in the UI.
- Identity: the human is `g.Me` (firm id). AI vs human checks use `!f.IsAi`, not `IsPlayer`.

## 6. Releases (`.github/workflows/release.yml`)
- A manual run (Actions › Windows build › Run workflow) always publishes `build-N` with a Windows zip.
- Pushes to main and a 3-hourly schedule publish only if `client/`, `src/` or `data/game/` changed since the last
  release **and** that release is at least 3 hours old. Cem wants few builds.
- Release builds write `build.txt`; an MP host rejects guests on another build.
- Dispatch from CLI: `gh api -X POST repos/cemkoz/ir-guild/actions/workflows/release.yml/dispatches -f ref=main`.

## 7. Open items and asks
- **Manual staffing control:** sim + Works panel controls are in **PR 189** (ADR-029, profit-rate thread), open
  when this was written. If it merges, the GUI owns polishing the WorksPanel controls; don't duplicate it.
- **Auto-unpause on Continue:** done in PR 188 (build-112). Notices and the Year in Review restore the speed they paused;
  loading a save starts at normal speed. Verify with Cem.
- Theme default font is still small on tabs and buttons (~18 px); bump it via `UiTheme` (low risk).
- Era accent colour on sub-heads (graphics "hook 4" in `EraFrame`): not done.
- Compendium pages to the graphics mocks (`docs/art/ui-compendium-spec.md`): partial.
- Civic institutions (PR 187) shipped to the mocks, with two simplifications. The service gauges are a vertical
  list, and the closed ones are not tiles in a 3-column row as in the v3 mock. Institution elevations are small.
  The type tile icons are text only.
- Graphics mock-gap audit at `/mnt/project-files/graphics/audit/`: build folio, Ledger › Works, Price-Current and
  dock are mostly done. Check the remaining gaps against the PNGs.
- Logistics screens (PR 183) are new and not yet playtested by Cem.
- Known gotcha: `StatusText(BuildingSnapshot b)` must call `StatusText(b.Status)` (a past blanket replace caused
  infinite recursion and a crash).

## 8. Where things are
- Mocks: `client/assets/ui/_mock_*`, `/mnt/project-files/graphics/` (works, institutions, estate, audit).
- Screenshots of current screens: `/mnt/project-files/engine/shots/`.
- Other handoffs: `docs/handoff/latest.md` (whole project), `/mnt/project-files/handoff/engine-handover.md`.
