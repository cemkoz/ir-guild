# 3D client handover

Written 2026-12-14 for the team converting the IR Guild client to 3D (ChatGPT/Codex). Checked against `main` at
`8b7bcfb` (PR 247, goods wave 1 on) and the open client PRs listed in section 2. Cem is the Creative Director and approves every new
screen as a mock before it is built.

**In one paragraph.** The game is a deterministic C# sim (`src/IRGuild.Sim`, .NET 8) driven only through
`SimCommand`s and read only through `WorldSnapshot` plus a few read-only queries. The client (Godot 4.8 .NET, `client/`) is a
view: it can be rewritten in 3D freely, as long as it keeps (1) sending commands, never mutating state, (2) identifying the
local house by firm id, and (3) the save and lockstep rules in section 3.6. Everything in 3D that is not in the sim
(camera, models, terrain, plot positions, map coordinates) is client data, and the client can change it. The sim's ids
(towns, plot ids, goods, works types) must stay the keys.

Contents
1. Ground rules
2. Where the client actually is (main vs open PRs)
3. The sim/client contract
4. Client-facing specs and their status
5. Towns and plots
6. Britain map coordinates
7. Open client asks
8. Sim work in flight that will touch the client
9. Build, run, test

---

## 1. Ground rules

1. **Don't edit `src/`, `data/`, `tests/`, `relay/` or `CONTRACT.md`.** They belong to the sim side (Claude threads). If you need a
   field, a query or a command, write the ask (field, meaning, units) into `docs/handoff/gui/requests.md`, or ask Cem to relay it.
   Contract changes need an ADR from the sim side.
2. **The sim is deterministic (ADR-001).** No floats, `System.Math`, `Random` or wall clock inside `src/IRGuild.Sim`. The client
   may use floats freely (rendering, interpolation, camera) but must never feed a float or anything render-side back into a command.
3. **The client never mutates sim state.** It sends commands (`g.Do(...)`) and redraws from the next snapshot. Rejected commands
   come back as events ("Cannot do that: …"). Never pre-apply a command in the UI.
4. **"Me" is a firm id**: `g.Me` / `g.IsMe(firmId)`. `FirmSnapshot.IsPlayer` is false for every multiplayer seat.
5. **Mock first** (Cem, standing rule since 2026-12-13): any new screen or redesign goes to Cem as a mock and he approves it
   before it is built. A 3D conversion is a redesign, so show him the 3D map, town and works views as mocks or captured stills.
6. **Original game only.** No names, art, building lists or tech trees from The Guild, Anno, Victoria or any other game.
7. Cem's UI rules that still bind: money in decimal pounds (`£1,204.38`), no "batches" (say "Made 4,320 of 5,000 lb of yarn"),
   large text and little of it with detail in hover cards, the sidebar never scrolls sideways, green and red only for the
   house's own results, and the madder swallowtail marks the player's property.

## 2. Where the client actually is

`client/` on `main` has had **no client commits since PR 200** (2026-12-13, build-112). Almost every client spec since then has
been built by Codex in open PRs that are **not merged**:

| PR | Branch | What | Spec |
|---|---|---|---|
| [230](https://github.com/cemkoz/ir-guild/pull/230) | `codex/gui-letterpress` | **Integration branch**: the approved Letterpress look plus #214–#227. `SaveGame.RulesVersion = 5`. Built on `80130e7`. | — |
| [214](https://github.com/cemkoz/ir-guild/pull/214) | `codex/gui-accounts` | Works-to-firm bridge, Warehousing, rent, net worth | accounts-bridge-ui |
| [215](https://github.com/cemkoz/ir-guild/pull/215) | `codex/gui-resync` | MP resync banner | mp-resync-ui |
| [216](https://github.com/cemkoz/ir-guild/pull/216) | `codex/gui-upkeep` | "Pay its upkeep" wording | institutions-ui §4 |
| [217](https://github.com/cemkoz/ir-guild/pull/217) | `codex/gui-staffing` | Staff control beside Pay | staffing-ui |
| [218](https://github.com/cemkoz/ir-guild/pull/218) | `codex/gui-goods` | Hide goods not in play | goods-visibility-ui |
| [219](https://github.com/cemkoz/ir-guild/pull/219) | `codex/gui-speeches` | SP free-text speeches (clerk) | free-text-speeches-clerk |
| [221](https://github.com/cemkoz/ir-guild/pull/221) | `codex/gui-start` | Home town and trade in New Game | custom-start-ui |
| [222](https://github.com/cemkoz/ir-guild/pull/222) | `codex/gui-institutions` | Civic sites, learning effects, materials | institutions-ui §1–3 |
| [225](https://github.com/cemkoz/ir-guild/pull/225) | `codex/gui-newspapers` | Papers, composer, masthead owner | newspapers-ui |
| [226](https://github.com/cemkoz/ir-guild/pull/226) | `codex/gui-sectors` | Sector grouping and colours | sectors-and-colours |
| [227](https://github.com/cemkoz/ir-guild/pull/227) | `codex/gui-lobby` | MP lobby seats, families, colours | mp-lobby-ui |
| [231](https://github.com/cemkoz/ir-guild/pull/231) | `codex/gui-uptake` | Four-week demand wording | — |
| [233](https://github.com/cemkoz/ir-guild/pull/233) | `codex/gui-headlines` | Historical news in the papers | ADR-037 |
| [234](https://github.com/cemkoz/ir-guild/pull/234) | `codex/gui-experience` | Build gate in pricing and placing | experience-tiers §1 |
| [235](https://github.com/cemkoz/ir-guild/pull/235) | `codex/gui-managers` | Family know-how, hire managers | experience-tiers §2–3 |

**Decide the base first.** A 3D client should start from #230 plus #231–#235 (or merge them), not from `main`'s client,
or it will lose eleven features. `main`'s `SaveGame.RulesVersion` is still **3** while the sim needs **6** (section 3.6);
#230 sets 5, so bump it to 6.

Not in any PR yet: sell orders (ADR-039), the playtest fields (ADR-040) and the town plots v2 client part.

## 3. The sim/client contract

`CONTRACT.md` is the authority (one section per ADR, all additive since v1). This is the map of it.

### 3.1 Lifecycle and clock
```csharp
var data = GameData.LoadEmbedded();   // client; LoadFromDirectory("data/game") in tools
var sim  = new Simulation(data, seed, startOption, withPlayer, externalFirms, interactiveDebates, aiHouses, aiDifficulty, externalStarts);
sim.Execute(cmd);        // single-player: apply now (cmd.Tick must equal sim.Tick); logged
sim.Step();              // one tick = one DAY
WorldSnapshot s = sim.Snapshot();   // immutable; safe to keep; ~cheap but not free: the client takes one per advance
string h = sim.StateHash();         // SHA-256 of all state
var fork = sim.Clone();             // deterministic what-if fork
```
- 1 tick = 1 day; 7 days a week, 28 a month (`GameClock`), 336 a year. Posted prices move only at month end; household buying,
  paced-sale fills and auto-buys run weekly. So a 3D view that animates per day mostly shows shipments moving; markets change weekly.
- The game starts after a 36-month pre-1770 burn-in (`Simulation.BurnInMonths`); the player sees January 1770.
- Client speeds (`Main.Speeds`): 0, 2, 7, 28 days per real second. `Main._Process` accumulates and calls `GameSession.Advance()`;
  `MapView.TickProgress` (0–1) is the fraction to the next day, for smooth motion between ticks. Keep that pattern for 3D.
- A Great Debate pauses the clock (`sim.DebateOpen`): `Step()` applies commands but does not advance.

### 3.2 Commands (input)
- Abstract `SimCommand(long Tick)`, JSON-polymorphic on `"type"`. Entities by **string id** (towns, goods, works types, firms,
  banks `"<city>-<n>"`, plots `"<kind>-<n>"`), except buildings, loans, orders, routes, people and experts, which are numeric ids from the snapshot.
- Single-player: `GameSession.Do(cmd)` calls `sim.Execute` at once. Multiplayer: `Net.Submit(cmd)`; the host orders it into the
  lockstep stream. Build commands as `new XCommand(g.Tick, g.Me, ...)`.
- The 68 command types on main: `build, upgrade_building, retrofit_building, demolish_building, set_building_automation,
  set_staffing, set_pay, buy, sell, offer, withdraw_offer, create_route, delete_route, set_route_order, set_order, delete_order,
  move_order, expand_warehouse, open_agency, close_agency, fund_town, found_institution, endow_institution, set_patronage,
  rename_institution, restyle_institution, buy_land, sell_land, build_country_house, philanthropy, set_education,
  appoint_manager, dismiss_manager, hire_expert, place_expert, release_expert, propose_match, set_marriage_hold, open_account,
  arrange_overdraft, discount_bill, take_mortgage, take_partner, repay_loan, set_bill_renewal, promote_line, subscribe_line,
  lobby, buy_borough, buy_place, stand_for_seat, propose_bill, promote_private_act, found_league, join_league, debate_pledge,
  debate_speech, debate_rebuttal, debate_abstain, debate_advance, place_advert, print_attack, print_campaign, place_notice,
  buy_newspaper, sell_newspaper, set_editorial_line, adjust_stock` (debug). Arguments: `CONTRACT.md` per ADR.
- `build {firm, city, buildingType, plot?, method?}`: `plot` is a plot id; omitted = first free suitable plot. In 3D the player
  clicks a plot, so always send it.

### 3.3 Snapshot (output)
`WorldSnapshot(Tick, Year, Month, Day, Cities, …, Firms, Buildings, Routes, Shipments, Events, Trends, Links, Politics, Families,
Technologies, Credit, Wages, Booms, Lines)` plus init-only `Goods`, `Experience`, `Press`. What a 3D view needs most:

| Need | Where |
|---|---|
| Towns, population, era edition | `CitySnapshot {Id, Name, Population, Abroad, Region}`, `.Growth.Edition` (0, 1815, 1835, 1848, 1871, 1895; never goes back), `.Growth.Peak` |
| Plots and who holds them | `CitySnapshot.Plots[]` = `PlotSnapshot(Id, Kind, Building?, ReservedFor?)`, **open plots only**; `.Growth.UpcomingPlots[] (Id, Kind, Population)` |
| Works on a plot | `BuildingSnapshot {Id, Firm, City, Type, Level, Method, Plot, Status, StaffPercent, PayPremiumPercent, Managed, CapacityPerMonth, ProfitLastMonth, RecentAccounts…}` |
| Civic buildings | `CitySnapshot.Growth.Civic.Institutions[]` (type, name, patron, style/material/ornament, quality) and `.Sites/.SitesUsed` |
| Goods moving | `ShipmentSnapshot {From, To, Good, Quantity, Firm, DepartTick, ArrivalTick}`; `RouteSnapshot.InTransit`; `Simulation.Path(from, to, good)` for the path |
| Transport network | `WorldSnapshot.Links[]` (`LinkSnapshot`: mode by era, `PrivateTrade`, `LossPermille`, `NewsLagDays`, `TelegraphYear`); `Lines[]` (canal and railway projects, stage, `OpensTick`) |
| Markets | `CitySnapshot.Markets[]` (`MarketSnapshot {Good, Stock, PriceFarthings, Status, OnOfferTotal, AbsorptionPerWeek, Produced}`), `WorldSnapshot.Goods[]` |
| Houses and families | `FirmSnapshot` (cash, net worth and parts, accounts, orders, warehouses, flows, agencies), `Families[]` (members, seats `Seat {CountyId, MapX, MapY}`, know-how) |
| Politics, press, credit, tech | `Politics`, `Press`, `Credit`, `Technologies`, `Experience` |

Static data (goods, works types with `plotKinds` and `Tier`, recipes, sectors with colours, links) is in `sim.Data`.

### 3.4 Read-only queries (no state change; call between steps on the main thread)
`QuoteBuy`, `QuoteSell`, `QuoteSellNow` (instant dealer sale), `QuoteBuyOrder`, `QuotePacedSale`, `QuoteDelivered` (ADR-040),
`EstimateBuilding(city, type, method?)`, `DefaultMethod(type)`, `RetrofitOptions(buildingId)`, `RetrofitEstimates(buildingId)`,
`SiteEligibility(firm, city, type, method?)`, `Path(from, to, good)`, `PathRisk(path)`, `Markets.Spread(...)`.
Examples with real numbers: `docs/specs/playtest-fields.md` §"Read-only quotes" and §P2.

### 3.5 Units
Money `long` farthings (£1 = 960; format with `Ui.Money`). Quantities in the good's own unit (lb, cwt, yard, gross…; `Good.Unit`).
Shares and rates per mille. Times in ticks (days). Know-how per mille, shown 0.00–1.00.

### 3.6 Saves, rules version, lockstep
- **A save is not a state dump.** It is start + seed + AI count/difficulty + tick + state hash + the command log
  (`client/scripts/SaveGame.cs`); loading replays the log and checks the hash. So any sim rule change breaks old saves, and the client
  carries `SaveGame.RulesVersion`. Current sim rules = **6** (ADR-027 → 2, absorption smoothing PR 183 → 3, ADR-039 → 4, ADR-040 → 5, ADR-041 → 6; ADR-030 also changed rules without a bump). Goods wave 1 (PR 247) changed `data/game` without a bump: a save from an older build replays on new data and fails its hash check, so bump to **7** when you next touch saves.
  Bump it whenever the sim side says so in `CONTRACT.md`. Anything 3D-only (camera, chosen view, house crest) goes in the save
  file as extra client fields, never into commands.
- **Multiplayer is lockstep** (ADR-009/010, `src/IRGuild.Net`, protocol 11). The host serialises every seat's commands into one
  step stream; guests run the same sim and send hashes; a drifted guest is rebuilt from the host's journal (resync); after three
  resyncs the match is flagged. Peers must agree on build (`build.txt` from the release workflow), data hash, protocol, start,
  seed, AI count/difficulty and `interactiveDebates`. The relay (`relay/`, Cloudflare) is not client code: a relay deploy drops live games.
- So the 3D client must be **the same sim build on every seat**, and render state must never influence commands' timing or content
  beyond what the player chose.

## 4. Client-facing specs and their status

"Main" = built in `client/` on main. All sim sides below are merged unless noted.

| Spec (`docs/specs/`) | What the client must do | Status |
|---|---|---|
| `BRIEF-chatgpt.md` | Priority-ordered index of the specs below (written for de60f00) | index |
| `accounts-bridge-ui.md` | Warehousing line, capital below the line, works→firm bridge, net worth parts | PR 214 / 230 |
| `goods-visibility-ui.md` | Show a good only if `Active` there or in `GoodsInPlay`; "show all" toggle; greyed "from 18xx" works | PR 218 / 230 |
| `mp-resync-ui.md` | Resync banner wording, "Resyncing with the host…" | PR 215 / 230 |
| `institutions-ui.md` | §1 draw institutions + civic sites on the plan, §2 learning effects, §3 restyle material, §4 upkeep wording | PRs 216, 222 / 230 (adds `civicSites` to plots.json) |
| `staffing-ui.md` | Staff control (0/25/50/75/100) and STOOD DOWN status | PR 217 / 230 |
| `newspapers-ui.md` | Front page with 12 issues, composer, adverts, owner's panel, taxes on knowledge | PR 225 / 230; ADR-037 headlines PR 233 |
| `custom-start-ui.md` | Home town + head's trade + preview in New Game | PR 221 / 230 |
| `mp-lobby-ui.md` | Seat cards, ready, colours, family picker; house colours in play | PR 227 / 230 |
| `free-text-speeches-clerk.md` | SP free-text box and "The clerk records: …" | PR 219 / 230 |
| `sectors-and-colours.md` | Group by 11 sectors; sector colour on icons, charts, plan badges | PR 226 / 230 |
| `experience-tiers.md` | Tier badges and locks in the build list, know-how panel, hire/place/release experts | PRs 234, 235 (not in 230) |
| `sell-orders-ui.md` | "Sell surplus here" order kind `sell` in warehouse/order builder; works switch now means "has a sell order" | **not built** |
| `playtest-fields.md` | Flows table, route/order "last try" and blockers, quotes in builders, heir/succession, site eligibility, retrofit estimates; ADR-041 plot kinds per method; RulesVersion 6 | **not built** (only RulesVersion, in 230) |
| `town-plots-v2.md` | Plans redrawn for the v2 plot counts, `opens_order`, sector-coloured plots, free/open bar on the map | **not built**; see section 5 |
| `3d-handover-goods-towns.md` | Goods wave 1 (13 goods, 12 works types needing models, Leeds + Potteries), sector colours in 3D, plots v2 scene positions, construction bills (off) | sim merged with wave 1; **not built** |
| `incumbents-ui.md` | Incumbent works as scenery | **parked**: ADR-031 incumbents not chosen; no snapshot fields |

Older client handoffs with their own open lists: `docs/handoff/gui/client.md` (architecture, test flags), `graphics.md`
(art kit, weak drawings), `logistics.md`, `richtext.md`, `audit.md` (unapproved navigation proposal: rail of books,
contextual card, Outliner, map lenses; a 3D rework is the moment to show it to Cem).

## 5. Towns and plots

### 5.1 The sim's plot model
- Each home town has plots of five **kinds**: `riverside`, `wharf`, `town`, `field`, `pithead`. Plot ids are `<kind>-<n>`
  (n from 1), stable forever. Counts: `data/game/cities.json` `plots` (base, open from 1770) and `data/game/towns.json`
  `towns[].growthPlots` (`{plot, kind, population, censusYear}`: opens when the town first reaches that population).
- A private Act (`promote_private_act {city, plotKind}`) adds extra plots `"<kind>-x<n>"`.
- `PlotSnapshot.Building` = the building id on it; `ReservedFor` = firm id holding it for a works under construction.
- Which kinds a works may use: `buildings.json` `plotKinds` per type (e.g. `iron_forge` riverside, wharf, field), overridden per
  method by `technologies.json` `plotKinds` (ADR-041: steam spinning methods take riverside, town or wharf; water frame stays riverside). Resource works (`coal_pit`, `iron_mine`, `farm`) also need the town's resource.
- **Ask the sim, don't recompute**: `sim.SiteEligibility(me, city, type, method)` returns per kind `{Fits, Open, Free, Upcoming}`,
  `FirstFreePlot`, `Bill`, `CanBuild`, `Blockers` codes and a `Reason` sentence. Use it to light plots in a 3D town.
- Plots v2 (PR 239, shipped): base and growth counts per town are now:

  | Town | Base | Growth | Drawn in `plots.json` | Sim plots with no drawing |
  |---|---|---|---|---|
  | London | 44 | 36 | 38 | 42 |
  | Manchester | 30 | 34 | 31 | 33 |
  | Birmingham | 22 | 26 | 22 | 26 |
  | Liverpool | 26 | 28 | 27 | 27 |
  | Sheffield | 24 | 26 | 26 | 24 |
  | Newcastle | 24 | 26 | 26 | 24 |

  Every drawn `sim_id` is a real sim plot, but more than half of the sim's plots have no drawing. Today `CityView.PlaceUnplannedPlots`
  fills the gap at run time (spare art plots of matching terrain, else copies of a same-kind plot slid clear). For 3D, author
  positions for **every** base and growth plot id (the "Shipped" list in `town-plots-v2.md` gives the sizes; the build list
  wants ~60% of today's footprint near the core, and the model's size should grow with `Level`, not plot area).
- **Not shipped** from the v2 spec: `opens_order` in plots.json, leased ground (`lease_ground`, outskirts ring),
  `PlotSnapshot.OpensAtPopulation`, `CitySnapshot.PlotsFree/GroundRent`. The opening population is in `Growth.UpcomingPlots`.

### 5.2 The 2D art data (`client/assets/city/<town>/`)
- `plan.svg` (1770) and `plan_<era>[_rail].svg` editions, 2400×1600 plan units, north up, not geo-registered to the map.
- `plots.json`: `{city, width, height, plots[], props[], sim_plot_counts, notes?}`. Each plot: `id`, `kind: plot|fixture`,
  `polygon` (4 points), `anchor` (centre of the building's ground line), `size` (small/medium/large), `terrain`
  (`waterside|canal|street|edge` → sim kind riverside/wharf/town/field; pitheads by override), `initial_state`, `building`,
  `draw_scale`, `notes`, `sim_id`, `sim_kind`. Fixtures (church, market hall…) have `sim_id: null` and are scenery.
  Full schema and drawing rules: `client/assets/city/README.md`. PR 222 adds `civicSites` for institutions.
- These are the best source for a 3D town layout: polygons give footprints, `terrain` says where water and quays are, the SVG
  groups (`ground`, `water`, `streets`, `blocks`, `decor`) can be extruded or used as height/texture masks.
- Era editions: `CityEditions.cs` shows the newest edition at or before the game year, the `_rail` variant only with a working
  rail link, and cross-fades. A 3D town should keep "year picks style, sim picks features" (Cem's rule, 2026-12-13).

### 5.3 New towns and works from goods wave 1 (merged 2026-12-15, PR 247)
Full list for the 3D team: [`docs/specs/3d-handover-goods-towns.md`](../../specs/3d-handover-goods-towns.md) (13 goods, 12 works
types with plot kinds and model suggestions, sector colours). Two new towns:

| Town | Base plots | Growth plots | Sim `mapX, mapY` | Layout id |
|---|---|---|---|---|
| Leeds (`leeds`) | 21: riverside 8, town 5, field 4, wharf 2, pithead 2 | 0 | 487, 187 | `leeds` |
| The Potteries (`potteries`) | 16: field 6, pithead 3, town 4, wharf 2, riverside 1 | 0 | 330, 396 | `stoke` |

Neither has a plan, plots.json or growth plots yet (they grow in population, but no plots open with it). Glasgow, Bristol and
a West Indies port follow in wave 2 (not started).

## 6. Britain map coordinates

- **Art space**: `client/assets/map/britain_layout.json`, viewBox 1600×2000, equirectangular:
  `x = 800 + (lon + 3.5) × 0.580703 × 165`, `y = 1000 − (lat − 55.3) × 165` (`MapView.Project`). 35 towns with `lat, lon, x, y,
  tier` (metropolis / great_town / borough / town) and `mvp`. Also `title_slot`, `scale_bar` (47.7 px = 20 miles).
  **For 3D use `lat, lon`** and your own projection; the x/y are only the 2D art's.
- **Sim space**: `cities.json` `mapX, mapY` are schematic (`x = (lon + 3.5) × 250`, `y = (54.2 − lat) × 330`).
  `MapView` uses the layout entry by id and falls back to inverting this when a town is missing from the layout.
  Ids that differ: sim `potteries` = layout `stoke`.
- **Country seats**: `FamilySnapshot.Seat.MapX/MapY` and `dynasty.json` counties `x, y` are in **art space** (layout units).
  Invert the projection to get lon/lat.
- **Ports abroad** (`CitySnapshot.Abroad`: us_south, new_york, para, hamburg, bombay, canton) have no map position. MapView draws
  them as edge badges (`AbroadEdge`: Americas left, Europe and the East right) with ocean exits from Liverpool, London and Newcastle
  and hand-made coastal sea lanes (`SeaLanes`, lon/lat waypoints). Show them only where the house has an agency
  (`FirmSnapshot.Agencies`) or the player opts in.
- Map editions: `britain.svg`, `britain_1815/1848/1880.svg`.

## 7. Open client asks

Beyond the unbuilt specs in section 4:
1. **Plot art for every sim plot** (section 5.1), plus town layouts for Leeds and the Potteries and models for the 12 wave-1 works types.
2. **Draw institutions on the town** and free civic sites (institutions-ui §1; PR 222 starts it).
3. **Own property visible at a glance** (audit fix 3): madder marks on map and plan, a selection ring; own vs rival works look
   near-identical today. Matters more in 3D.
4. **Plot kinds now depend on the method** (ADR-041): pick the method before lighting plots, and read `SiteEligibility(…, method)`.
5. **Order price limits compare with the mid price**, not the all-in ask/bid: label builders' limits "market price".
6. **Logistics gaps** (`gui/logistics.md`): ▲▼ instead of drag, no glossary terms for warehouse/on offer/standing order/dealer
   discount, Keep/Offer/Buy orders not drawn on the logistics map, clunky number entry.
7. **Rich text gaps** (`gui/richtext.md`): dispatches and Year in Review are plain text; no link kind for traits/know-how.
8. **Notices pause too often** (audit fix 7): only Acts, bankruptcy and Year in Review should pause.
9. **Weak drawings** (`gui/graphics.md`): raw cotton icon, shipyard, motor car, era I/II chrome; deposit badges wait for sim PR 116.
10. **Test harness**: `--overflow` skips the Growth tab, folios, seats and dock; `--demo --advance` goes bankrupt by 1772.
11. Theme default font on tabs and buttons (~18 px) is unscaled; era accent on sub-heads not done.

## 8. Sim work in flight that will touch the client

| Item | State | Client effect |
|---|---|---|
| Goods wave 1 | Merged (PR 247) | 2 towns, 12 works types, 13 goods; lists are data-driven, town layouts and models are not |
| Construction bills (ADR-038) | Merged, off by default | None; costs include bills when on |
| Deposits under pithead plots | Sim PR 116 open | `PlotSnapshot.Deposit`; badge patch parked in `docs/handoff/gui/parked/` |
| Overseas agents' commission | Sim PR 184 open | A cost line |
| AI burden bills | Sim PR 204 open | Parliament items |
| The Times from 1770 | Sim PR 229 open | Press list |
| Steam mills on town/wharf plots (ADR-041) | Merged (PR 246) | Plot kinds per method; `RulesVersion` 6 |

Rule changes bump `RulesVersion`; watch `CONTRACT.md` for the line "client `SaveGame.RulesVersion` N".

## 9. Build, run, test

```bash
dotnet build -c Release && dotnet test                     # sim (don't change it; useful to check your base)
cd client && dotnet build IRGuildClient.csproj             # .NET 10 SDK, own global.json; build from inside client/
godot --path client -- --start gentry --advance 12 --view town --city manchester --screenshot /tmp/x.png
```
Headless: `xvfb-run -a -s '-screen 0 1920x1080x24' $G --audio-driver Dummy --rendering-driver opengl3 …`. All test flags:
`docs/handoff/gui/client.md` §4. CI job "Godot client compiles" must pass. Windows builds: `.github/workflows/release.yml`
(manual, or on main pushes when the game changed and the last build is ≥ 3 h old).
