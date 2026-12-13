# Handoff: graphics and GUI department

**Date:** 2026-12-13. **From:** the Claude graphics thread. **To:** the incoming graphics/GUI team (ChatGPT).
**Creative Director:** Cem. He has final say on design and does not review code. Teams merge their own PRs once CI is green.

Read these first, in this order:
1. This file.
2. `CLAUDE.md` (repo rules, determinism, build commands).
3. `docs/art/art-direction.md` and `docs/art/ui-style-guide.md`.
4. `docs/art/ui-disclosure-spec.md`.
5. `client/scripts/Widgets/README.md`.

---

## 1. Rules Cem has set (binding)

- **Mocks before builds.** Every new or redesigned menu or screen needs a mock shown to Cem and approved by him before anyone implements it (rule set 2026-12-13). Small fixes inside an approved layout don't need a new round.
- **Row → Folio → Ledger** (`docs/art/ui-disclosure-spec.md`):
  - **Row:** each list item shows 2–4 salient figures.
  - **Folio:** a click expands detail in place (a dropdown).
  - **Ledger:** the full detail and history live there, as an optional deep view.
  - Explanations go in hover cards, not inline sentences.
  - Cem's recurring note is "a smidge too dense", so cut text before adding it.
- **Money** is decimal pounds (£1,204.38), never £sd. Text is large and the UI uncluttered.
- **Layered zoom:** Britain map → town plan (plots) → screens.
- **Originality:** genre mechanics only. Use no art, names or layouts from The Guild, Anno, Victoria or any other game.
- **Hands off ChatGPT's earlier work.** Cem ran a separate ChatGPT graphics experiment. Its design proposal was adopted except the navy house bar (shipped in PR 77). Claude threads were told not to touch its branches.
- **Ownership (CLAUDE.md layout table, as practised):**
  - Graphics owns `client/assets/`, `tools/art/`, `docs/art/`, `client/scripts/Widgets/`, `client/scripts/Compendium/`, `CityPlotMarks.cs`, `CityEditions.cs`, the drawing parts of `CityView.cs`, and map items in `MapView.cs`.
  - The engine thread owns `Main.cs`, the frame, `Ledger*.cs`, `PriceBook.cs`, `Folio.cs`, `Settings.cs`, and the screens that wire widgets to the sim (Firm tab / `WorksPanel.cs`, `Logistics/`, `Civic.cs`, `TownGrowth.cs`, `EstateScreen.cs`, `MapSeats.cs`).
  - Family owns `FamilyCouncil.cs`. Parliament owns `ParliamentScreen.cs` / `ParliamentPanel.cs` / `DebateOverlay.cs`. The Info thread owns `client/scripts/Info/`.
  - If you are taking over the whole GUI, agree with Cem which of these the other threads keep.

## 2. Style in one paragraph

**"Merchant's engraved ledger."**
- Ink `#2B2420` on paper `#EFE6D2`, with flat Georgian-pigment washes: madder `#8E2F3A`, Prussian `#2F4F6F`, sap green `#6F7F3F`, umber `#7A5434`, ochre `#C3913A`, gilt `#B08D3C`, soot `#4A4440`, verdigris `#346454` (profit text).
- Engraver's hatching for shade, light from the upper left, so hatching sits on the right side.
- No gradients, glows or isometric views.
- Fonts: Libre Caslon Text, Caslon Display and Libre Franklin (`client/assets/fonts/`).
- The full palette is in `client/assets/ui/palette.json` and `client/assets/ui/Palette.cs`.
- Era ornament changes 1770 → 1914: `EraKit.For(year)` gives eras I–IV with boundaries 1815 / 1848 / 1880.
- Goods are coded by colour **and** frame shape: food = circle, raw = octagon, intermediate = double ring, consumer = beaded, luxury = scalloped, tech = gear.
- House ownership is shown by a madder swallowtail flag.

## 3. Build, run, screenshot

These run in a Linux cloud container. Godot 4.8 mono is at `/usr/local/bin/godot`. The .NET 10 SDK is in `~/.dotnet` (8.0 for the sim, 10.0 for the client).

```bash
export PATH=$HOME/.dotnet:$PATH DOTNET_ROOT=$HOME/.dotnet
# If dotnet is missing:
curl -sSL https://dot.net/v1/dotnet-install.sh | bash -s -- --channel 10.0   # and --channel 8.0 for the sim
cd client                          # build the client from inside client/: its global.json selects .NET 10 (NETSDK1045 from repo root)
dotnet build
godot --headless --path . --import # after adding or changing any asset
# Game screenshot (headless):
timeout 150 xvfb-run -a -s "-screen 0 1920x1080x24" godot --path . --resolution 1920x1080 -- \
  --start merchant --demo --advance 3 --view town --city manchester [--plot riverside-2] [--edition 1871_rail] [--tab firm] --screenshot /tmp/x.png
# Widget harness (no game state): pages commodity | works | era | portraits | tree | estate | civic
timeout 150 xvfb-run -a -s "-screen 0 1920x1080x24" godot --path . --resolution 1920x1080 res://scripts/Widgets/WidgetPreview.tscn -- --page estate --shot /tmp/w.png
# Compendium harness:
godot --path . res://scripts/Compendium/CompendiumPreview.tscn
```

- The base viewport is 1600×900. Mocks are 1920×1080, so widgets paint in "mock px" scaled by `Kit.U = 1/1.2`.
- CI checks: "Godot client compiles", sim build/test/soak on three OSes, the determinism hash, and schema validation.
- Windows builds come from `.github/workflows/release.yml` (manual, or every 3 h if main changed). The coordinator announces releases.

**Rendering mocks and SVGs:**
- `node tools/art/render.js --sheet out.png page.html 1920` renders an HTML mock. Output is at 2× (3840×2160).
- `node tools/art/render.js <outdir> <width> a.svg b.svg` renders SVGs.
- Playwright and Chromium are preinstalled; don't reinstall them.
- The renderer does **not** load `<image href>` inside an SVG; composite with PIL instead.
- Python generators run with `python3 -I`. They need `shapely` and `Pillow`.

## 4. Where things are

### Assets (`client/assets/` = `res://assets/`)

| Dir | What | Generator |
|---|---|---|
| `ui/` | theme textures, icons (`png/icons/48`), buttons, `palette.json`, `Palette.cs`, **all mocks `_mock_*.html/.png`** | `tools/art/ui/gen.py`, `theme.py`, mock scripts below |
| `goods/` | goods icons (SVG + png/64) by category frame | `python3 -I tools/art/goods/build.py` |
| `buildings/` | building elevations 128×96 (works, bank, country_house, mechanics_institute, scaffold, player_flag…) + `buildings_manifest.json` | `python3 -I tools/art/buildings/build.py mvp p2 extra` (`p3.py`, `spin_variants.py`) |
| `map/` | Britain map `britain[_1815/_1848/_1880].svg`, `png/britain_1600.png`, `britain_layout.json` (projection: x = 800 + (lon+3.5)·0.5807·165, y = 1000 − (lat−55.3)·165), link/city/port symbols | `make_map.py` (Natural Earth input), `make_symbols.py`, `map_editions.py` |
| `city/<town>/` | town plans for the 6 towns (manchester, birmingham, liverpool, london, sheffield, newcastle): `plan.svg` (1770) + `plan_<era>[_rail].svg` for 1815/1835/1848/1871/1895 (lossy WebP import ~0.6 MB), `plots.json` (polygons keyed to sim plot ids, ADR-003; includes 8 `growth_*` plots per town, ADR-026) | `tools/art/city/run.py` (below) |
| `dynasty/` | crest kit (shields, divisions, 13 charges, mantling), portrait frames per era, silhouettes, tree nodes | `node tools/art/dynasty/{crest,frames,sil}.js` |
| `brand/` | logo (shop fascia), emblem (scale + chimney + coronet), `icon.ico`, splash | `tools/art/brand/*.py` |
| `menu/` | title screen and menu cards | `tools/art/menu/*.py` |
| `compendium/` | `arts.json` for the reference book | `python3 tools/art/compendium_data.py` (re-run when `data/history/technologies.yaml` changes) |
| `era/` | era kit frames/ornaments | `tools/art/ui/era_kits.py` |
| `fonts/`, `music/` | fonts; music | — |

**Town generator:** `tools/art/city/` has `city_lib.py` plus one spec file per town.
- `python3 -I run.py <towns>` writes `plan.svg` + `plots.json` (about 16 s for six towns).
- `python3 -I run.py --eras <towns>` writes the era editions (about 2.5 min for three towns).
- Spec keys: `plots`, `keepouts`, `fillers`, `park` (`from` year), `rails` (`from`), `docks` (`from`; London Dock 1805).
- Manchester and Birmingham keep the sim ids of the legacy plots.json.
- Growth plots: `python3 -I growth_plots.py data/game/towns.json` writes `growth_plots.json`, which `run.py` merges into the plans. Re-run it when towns.json changes its growth plots.
- `run.py --eras` asserts that no plot is hit by water or rail in any edition.

### Client code that graphics wrote

- **`client/scripts/Widgets/`** (see its README). It holds the v3.1 mock widgets:
  - BandChart, OutlookTimeline, TrendCard, ChainStrip, IntelSourceCard, VerdictPill, UtilBar, RangeBar, FlowDiagram, SourcingBar, CostBreakdownCard, FieldHead, PostedStamp, all on `MockControl` and `Kit` (fonts, text, dashed lines, hatching).
  - `EraKit`.
  - `Portrait.cs`: runtime engraved profile portraits, seeded per person, varying with age, era, class and traits.
  - `FamilyTree.cs`.
  - `EstateHouse.cs`: the country-house cutaway. `Build`, `FromFamily` and `DrawSeat` (map glyph); `TraitName`.
  - `CivicArt.cs`: civic elevations from parts, 4 styles × 3 materials × 4 ornaments. `CivicElevation` control.
  - `WidgetPreview.cs/.tscn`: the harness.
- **`client/scripts/Compendium/`** is the reference book. Entry point: `Compendium.Open(main, "arts:spinning")`; the engine wires F1, the top bar and the menu.
- **`CityView.cs`** (town plan; drawing parts):
  - plan underlay, plot polygons, building art on plots;
  - ghost preview `SetPreview(plot, type)`;
  - hover card and the madder ownership flag.
- **`CityPlotMarks.cs`** codes vacant plot kinds by wash, texture and badge shape, plus the "Vacant plots" key at top-right:
  - riverside: Prussian ripples, water-wheel badge;
  - wharf: ochre planks, anchor badge;
  - town: madder hatching, house badge;
  - field: green furrows, wheatsheaf badge;
  - pithead: soot cross-hatching, hexagon badge.
- **`CityEditions.cs`** chooses the plan edition from `CitySnapshot.Growth.Edition` (town size, ADR-026), falling back to the year when Growth is null. It cross-fades between editions. The Settings checkbox is `CityView.PeriodEditions`.
- **`CrestArt.cs`** composes crests from the dynasty kit.

### Mock generators (`tools/art/ui/`)
- `mock.py`, `mock_v3.py`, `mock_menu.py`, `mock_compendium.py` and the `render_mocks*.sh` scripts produce the v3 screens, menus and compendium.
- `make_route_planner.py` → `make_logistics_mocks.py` → `make_works_panel.py` / `make_estate_mocks.py` / `make_institution_mocks.py`. Each imports the previous for its CSS and top bar.
- `make_parliament_mocks.py` and `make_parliament_screen.py`.
- `civic_kit.py` is the Python prototype of `CivicArt`.

Mocks reuse the CSS of `_mock_v3_commodity.html`. In those pages `.pg` is positioned at top:84px, so absolute children shift by about 86 px vertically and 31 px horizontally.

Copies of what Cem saw are in `/mnt/project-files/graphics/`, under `estates/`, `institutions/`, `parliament/` and `works/`, and in `/mnt/project-files/logistics/` and `/mnt/project-files/route-planner/`. Reviews with in-game screenshots are in `docs/art/reviews/<date>/`.

## 5. Mocks: status

Checked against `client/scripts` on main (13b67f5). "Built" means a screen exists that cites the mock; give each a visual QA pass against its mock.

| Mock | Approved | Built? |
|---|---|---|
| v3 commodity / build list / firm works (`_mock_v3_*`) | yes (v3.1) | yes (Info/, BuildList, widgets) |
| Menus: splash, title, new game house, prospectus, multiplayer, before you begin (`_mock_menu_*`) | yes | yes (MainMenu, MenuSheets, Tutorial) |
| Compendium index/arts | yes | yes |
| Parliament tab/screen/debate v2 (Tory/Whig benches split by interest) | yes | yes (ParliamentScreen, DebateOverlay); check the bench split vs `_mock_parliament_screen.png` |
| Route planner v2 | yes | yes (Routes/RoutePlan) |
| Logistics: warehouse, order builder, route + destination mode, selling desk, logistics map | shown to Cem by the trade-route thread | yes (`Logistics/`) |
| Works panel redesign (lean rows + dropdown, Ledger optional) | yes | yes (`WorksPanel.cs`) |
| Country seats: map layer + house cutaway | yes | yes (MapSeats, EstateScreen, PR 181) |
| Institutions: Found folio + look picker, civic kit, town tab v2, v3 gauge dropdown | yes | yes (`Civic.cs`: rows and look picker use `CivicElevation`); not yet drawn on the town plan's civic sites |
| `_mock_hud`, `_mock_city_view`, `_mock_ledger_screen` | early v1/v2 | superseded by later screens |

There are no approved-but-unbuilt mocks that I know of. The gaps are QA and the open items below.

## 6. Open work (what I'd do next)

1. **Deposit badges** (parked). Sim PR 116 (mineral deposits under pithead plots) is still open and owned by the deposits thread. Once it merges, apply `docs/handoff/gui/parked/deposit-badges.patch`, which adds a `DepositBadge` in WidgetKit, hooks in CityView and MapView, and the review shots. Then switch `CityPlotMarks.MineralsFor` to `PlotSnapshot.Deposit` / `Suits()`.
2. **Weak drawings to redo:**
   - raw_cotton goods icon;
   - the shipyard building;
   - motor_car (it looks post-1914);
   - era I/II chrome.
3. **Era editions:** UI kits for eras II–IV (EraKit has frames; wider screen dressing is open). The Britain map already switches editions (MapView, 1815/1848/1880).
4. **Map crowding:** landed background families mostly have seats from 1770. MapSeats draws firm families at scale 0.62 and prominent landed ones at 0.48. Watch for clutter.
5. **Institutions on the plan:** draw each founded institution with `CivicArt.Draw` on its civic site rect, plus the swallowtail if it is the player's. Engine/town-growth owns the wiring.
6. **Untested from PR 5:** SVG clipPath import in Godot (some building SVGs use clipPath hatching; check they render).
7. Some older generator scripts still carry absolute `/home/user/ir-guild` or `/tmp` paths. Fix them when you first reuse one.

## 7. Open PRs (none are graphics-owned)

- **116**: deposits (deposits thread). This is the one graphics depends on; see item 1 above.
- **184**: overseas agents' commission (engine).
- **189**: hand-set staffing for player works (engine).

All graphics PRs are merged: 145, 150, 175, 177, 180 and 182 today. The graphics branch `claude/project-thread-3lbl2f` has nothing unmerged except this handoff.

## 8. Working with the other teams

The other teams are Claude threads in the same project: engine/client, town growth, family, Parliament, trade routes/logistics, deposits, technology, playtest and research.
- They ask graphics for mocks and art and wire the screens themselves.
- Agree the API of each widget up front; see the EstateHouse and CivicArt sections of the Widgets README.
- Cem plays on Windows from the GitHub Releases zip. He judges by screenshots, so attach PNGs when you show him anything.
