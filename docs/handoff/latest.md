# Handoff — latest

> **2026-12-14: the whole project is handed to ChatGPT/Codex.** Start at [`docs/handoff/chatgpt/README.md`](chatgpt/README.md).
> The client is being converted to 3D outside Claude threads. Its handover (contract, spec status, plots, map
> coordinates, open asks) is [`docs/handoff/3d/README.md`](3d/README.md).

**Date:** 2026-12-12. **Phase:** 1 (playable supply-chain MVP) — PR open/merged from `claude/project-thread-8wjkjx`.

## State
- Sim: firms (player, AI rivals, external bot firms), 9 building types, markets priced by the exact integral of a clamped
  iso-elastic curve plus a 6% bid-ask spread (split-order invariant), standing trade routes over cheapest paths,
  greedy-ROI AI with price-impact-aware evaluation, bankruptcy, `Clone()`, `Execute()` + command log. 80+ tests.
- Client: Godot 4.8 .NET, `client/`. Start screen (merchant/gentry), schematic map, City/Your firm/Markets/Rivals/How to play tabs,
  route dialog, event log, speed control. Headless screenshot args (see CLAUDE.md).
- Windows build: GitHub Releases via `release.yml`.

## Goods-catalogue thread, 2026-12-15 (wave 1 on; handover for 3D)
- Wave 1 is now on in `data/game` (13 goods, 12 works types, Leeds + the Potteries), written by
  `tools/goods/wave1.py --in-place` and then `irguild-sim towns-calibrate --seeds 8 --passes 4 --write` (worst census gap 7.9%).
  Soda's interim town IndustrialDemand (PR 209) is gone: soap and glass works buy it.
- Gate (`tools/goods/gate.sh`, 8 seeds × 131 y) vs main with the cotton fix: price flags 1.8% vs 3.8%, scorecard J 6.6k vs
  22.5k, AI houses alive 157 vs 156/160, top-house share 0.61 vs 0.60, houses with NW > £5k 111 vs 118/160, league bots
  37 vs 35/40. Solo trader CAGR 3.4% vs 8.1% (no soda rent).
- Cotton fix (PR 244): the jenny's relative wage went from 0.5 to 1.5, and raw-cotton supply trends were fit to imports/6.
- The 3D client needs: `docs/specs/3d-handover-goods-towns.md` (goods, sectors/colours, works models, new towns, plots v2,
  hide-goods filters, construction bills).
- Open: wave 2 (Glasgow, Bristol, West Indies port, sugar, tobacco, paper, leather, bricks, timber); leased ground (plots step 3);
  construction bills are off (ADR-038); 13 `Outputs[0]` assumptions in src; recheck rival thriving with wave 1 on.

## Playtest-fields thread, 2026-12-14 (ADR-040)
- From the 1770–1800 Shuttleworth playtest (ChatGPT): read-only fields and quotes, spec `docs/specs/playtest-fields.md`.
  `FirmSnapshot.Flows` (pooled goods flows per slot), works memos (restart, expert, write-down, lost output), bridge memos,
  Send-order `LastTry` / `InTransit` / `LastArrival` (shipments carry `RouteId`), order `Blocker`, quotes (`QuoteBuyOrder`,
  `QuotePacedSale`, `QuoteDelivered`), `SiteEligibility`, `RetrofitEstimates`, family `Succession` / `HeirId`, person `Learning` /
  `LeavesInJanuary`. Expert salary now in the works' profit (non-AI only). Death notices only claim lost know-how when it was.
- AI-only 16 seeds × 40y: identical to main except the hash. Client: RulesVersion 5.
- Cem chose both balance fixes (PR 243, merged): write-down counts delivered output only; a woman head practises. AI NW −15% ± 6%.
- ADR-041 (Cem "go ahead with both"): plot kinds per method; steam spinning mills also take town/wharf plots. Order limits stay on
  the mid; client labels them "market price ≤ / ≥" (spec). Client: RulesVersion 6. AI-only 16 × 40y unchanged.
- 3D handover: the sim side of this thread is done; the client (2D or 3D) needs only `docs/specs/playtest-fields.md`. Every field
  is read-only, so a new client can adopt it piecemeal.
- Open: idle cutlery order needs the save to replay. Throstle frames (steam, 1805) still riverside-only: a later call.

## Own-supply thread, 2026-12-14 (ADR-027 fix)
- Bug: a works on "sell output here" offered all its output each week before the firm's other works in town could use it, so a
  downstream works built before its supplier bought every input at market (100% bought). And honest books wrote off as unsold
  the output a firm's own works used next door (a mill feeding its own shed showed -£2,100/yr instead of +£1,100).
- Fix: auto-sell keeps a month of the firm's same-town works' use back (`Logistics.OwnWorksReserve`); a works' auto-buy takes
  the firm's own goods back off offer before buying; own supply used counts as disposed of in `SoldUnitsThisMonth`.
- Effect: mill+shed chain cash +£180-240/yr (~25%); AI 30-year probe, 6 seeds: bankruptcies 3/24 -> 0/24, total net worth +14%.
- ADR-039 (same PR): the works' auto-sell switch is gone; selling is a `sell` standing order ("sell surplus here", runs after all
  other orders/routes, holds a month of own works' use, floor 70% of price). Every new works gets one (Cem chose the default).
  `BuildingSnapshot.AutoSellOutputs` derived; `set_building_automation` shim adds/removes the orders. AI balance unchanged.
- Open: client spec `docs/specs/sell-orders-ui.md` (ChatGPT): remove the checkbox, warehouse/builder "sell" kind, RulesVersion 4.

## Experience thread, 2026-12-14 (ADR-036)
- Every works type has a tier (1-3) and an industry; building tier t needs know-how 0 / 0.30 / 0.60 (family, related-trade spillover
  that opens tier 2 only, or a hired expert). Each tier-3 works needs its own qualified manager (head covers 2). Practice ceilings
  0.45 / 0.75 / 1.0 force the climb. Experts come from running works in the town (own works after 10 years).
- Probe: `irguild-sim experience-report`. Rush-steel bot 0 steelworks at 12 years (24.5 with the gate off); AI survival 250/256.
- Open: steel/iron output 1850 lower (houses reach steel later) - re-check ADR-018 diffusion; partners with know-how; articling;
  institutions in the gate; client screens `docs/specs/experience-tiers.md` (ChatGPT).

## Accounts thread, 2026-12-14 (ADR-034)
- Works profit (quoted prices, as made) vs firm accounts (cash, as sold) now reconcile via `FirmSnapshot.WorksBridge`.
- Storage over capacity and warehouse upkeep moved out of Carriage into `Storage`. A player works' restart charge now counts in its `ProfitLastMonth` (AI restart left alone: balance call for Cem).
- Open: client spec `docs/specs/accounts-bridge-ui.md` (Storage line is urgent: the card's costs don't add up until it lands).

## Start-family thread, 2026-12-14 (ADR-032)
- Starts are `preset[/town[/expertise]]` (`StartSpec`). Town moves the firm, seat and free works (works a town can't hold are paid
  out at build cost). Expertise swaps the head's main know-how with the chosen industry in every member. Bare preset = old world.
- MP protocol 9: per-seat `LobbySeat.Start`, guest `family` message. Multiplayer thread builds the lobby on top (protocol 10).
- Balance grid: `playtest/reports/2026-12-14-custom-starts.md`. No expertise dominates; gentry in Sheffield beats the default by
  1.35 pp CAGR; town is inert for merchants. Open: Cem's call on town effects. Menu: `docs/specs/custom-start-ui.md` (client team).

## Newspapers thread, 2026-12-13 (ADR-030)
- **Papers.** The Manchester Guardian (Whig, from 1821) and The Times (Tory, from 1785) print weekly issues.
  - News comes from a wire of game events, with a Whig and a Tory version of each template.
  - Players place adverts (a brand premium on their own consumer-good sales), attacks (lower the target's standing, with press heat),
    campaigns (Act opinion or seat chance) and notices (standing).
  - Players can buy a paper: its profit, free space, an editorial line with 2 causes, no attacks on the owner, and private intelligence.
- **Player text** is printed verbatim and has no effect (Cem).
- **Taxes on knowledge** are 4 levers and 4 Acts. α was re-fitted for every Act.
- **AI houses** advertise, campaign and attack.
- `docs/specs/newspapers-ui.md` is for the GUI team (ChatGPT, via Cem).
- **Open:**
  - share prospectuses (needs a stock market);
  - AI houses buying papers;
  - verifying the circulation and duty figures with Research (literature recall).

## Town growth thread, 2026-12-13 (ADR-026)
- British towns grow from what is built in them: `data/game/towns.json`, `src/IRGuild.Sim/Systems/Towns.cs`. Monthly partial adjustment to
  P* = Pull × (B(t) + 30 people per £ of works' monthly labour bill × (1 + pay premium)^1.5); Pull = labour-market wage premium (ADR-017)
  × provisions (relative cost of a consumer basket) × amenity (civic works from `fund_town`). Overseas cities keep fixed rates.
- 8 growth plots per town open at census-year populations (no pitheads: deposits own those); plan edition (`CitySnapshot.Growth.Edition`)
  follows the highest population. Commands `fund_town`, `set_pay`.
- B(t) fitted by `irguild-sim towns-calibrate --seeds 16 --passes 5 --write`; `towns-report` checks: 16-seed hands-off median within ±7% of
  every census 1801–1911. Re-run after anything that moves AI building (labour bills count AI works).
- Bounds (addendum): target held in [0.8 × census, max(3 × census, min(P1770·(census/P1770)^3, London's census))]; growth ≤12%/yr,
  decline ≤4%/yr. `irguild-sim towns-stress --seeds 4` (hands-off / boom / bust players) reports the worst cases.
- Open: client (town card Growth section, Fund button, pay setting, `CityEditions` by `Growth.Edition`, growth-plot polygons in plots.json);
  spinning mills have a tiny labour bill in technologies.json (£8–10/level vs £65–105 for weaving), so cotton spinning barely grows a town.

## Loans thread, 2026-12-13 (ADR-014)
- Debt is no longer free. `data/game/lenders.json` + `src/IRGuild.Sim/Systems/Credit*.cs`: banks per town (1 private bank in most towns in 1770,
  4 in London, more by 1805, joint-stock from 1829–36), each with capacity, single-borrower cap, losses and a relationship with each firm.
  Contracts with fixed fees: trade credit (automatic, 2 months of purchases, 10%/yr implicit), bills (2–3 months, real-bills limit, renewal),
  overdraft (12 months' account + σ ≥ 0.3, secured on plant+stock × StatusQuery.CreditMultiplier), mortgage (land 66% / works 60% LTV, 5–20y,
  foreclosure), partner (kin or sleeping, profit share). Usury cap 5% to 1854 (bills exempt 1833): panic excess over the cap becomes quantity
  rationing. Panics from sourced shock windows + bank utilisation; bank failures; renewals refused; sleeping partners give notice.
- Client: Ledger → Loans tab (`client/scripts/LedgerLoans.cs`). Accounts "Interest" is now "Finance costs" (fees, discounts, partners' shares).
- Calibration (12 seeds × 60y): 1825 panic in 12/12 runs, ~15% of banks fail (target ~10–14%); 1793/1797/1810/1815–16 panics appear.
  AI houses now borrow (ADR-015 addendum, 2026-12-13), but are cash-rich after 1800, so debt/assets stays ≈0.01–0.04 until surplus cash has an outlet.
- Also fixed a dynasty bug: a widowed head who remarried out left the family headless until next January (second Succession pass).
- Next: AI use of bills/mortgages; Bank of England as lender of last resort (1866 vs 1825); country bank note issue; tune with Playtest.

## Known issues / next
- Balance: AI rivals compound fast (~20%/yr); late-century thin markets still spike (pig iron in Sheffield). Research proposes
  S* = κ·trailing throughput (docs/research/comparable-games-mechanics.md).
- Building profit shown at local prices (misleading for works whose output is shipped).
- Graphics thread delivered `client/assets/` (theme .tres, palette, fonts, map SVG, icons): not yet wired into the client.
- Phase 1 gate (b)/(c) metrics need the playtest thread's 1,000-seed runner.

## Graphics (2026-12-12, art-direction thread)
- Art direction v1 + UI style guide: `docs/art/`. Style = "merchant's engraved ledger": ink on paper, hand-tinted washes, no gradients.
- Asset set in `client/assets/` (see its README): theme `.tres`, palette, fonts, Britain map + layout, 41 goods, 31 buildings, UI icons, dynasty/era art.
- Open: verify theme/SVG import in Godot; redraw raw_cotton, shipyard, motor_car (reads post-1914); era1/2 chrome thin.

## Engine/client, 2026-12-12 (after build-1)
- Shipped: PR 6 (Phase 1 MVP). Windows zip on GitHub Releases (build-N, published on every push to main).
- Cem's feedback applied: decimal pounds (`Money.Format`, with £sd kept as `Money.FormatLsd`), text +20% (`Ui.Scale`), town details shown on hover.
- City plots (ADR-003): plot counts per city by kind; `build` takes an optional `plot`; land binds, so AI builds about 75 works in 30 years instead of about 170.
- Town layer L1: `client/scripts/CityView.cs`. Click a town to zoom in. Hover a plot for a tooltip; click an empty plot for the build popup; click your own works to manage them. The plan is procedural until the graphics thread's `client/assets/city/<city>/plots.json` + `plan.svg` land. Then adapt `CityView.Open` to their schema.
- Next: read the graphics plots.json; L2 per-works screen; collapsed ledger drawer; plots that open as towns grow; AI should leave some room (cap per firm per town?).

## Engine, 2026-12-12 (international trade, ADR-008)
- Foreign ports (Southern ports, New York, Hamburg, Bombay, Canton) as abroad cities with markets; ocean links with war-time
  loss rates, EIC monopoly closures (India to 1814, China to 1834), Union blockade 1861–65; insurance on routes.
- Raw cotton now only arrives by sea. Carrier controller floor fix (see ADR-008): 1 of 66 markets flagged.
- Next: Hamburg yarn supply; Cotton Famine magnitude (×2.8 vs ×3–4); pithead coal drift; trader-only CAGR check with
  ports (playtest); credit panics; family know-how and marriage; UI v3.1 Row→Folio.

## Graphics — Compendium v1 (2026-12-13)
- `client/scripts/Compendium/`: `Compendium.Open(Main host, string? page)` opens the reference book (overlay; Esc/F1 close). Pages: arts, goods, towns, glossary built; routes, houses, institutions, politics show "in preparation". Targets: `"arts:spinning"`, `"arts:<method id>"`, `"arts:<sim building type>"`, `"goods:<good>"`, `"towns:<city>"`.
- `Main.Compendium.cs` adds a read-only `Main.Session` (partial class), so Main.cs is untouched. **Engine: wire F1, a top-bar button and the menu item.**
- Arts data: `client/assets/compendium/arts.json`, generated from `data/history/technologies.yaml` by `python3 tools/art/compendium_data.py` (re-run when the register changes; it asserts every family has a display entry and warns on methods lacking a short name). Display-only; sim does not read it.
- Knowledge state is date-based for now (known ≤ year, expected ≤ +15, rumoured ≤ +30, else unknown). Replace with per-firm tech state once the sim has it.
- Screenshot harness: `godot --path client res://scripts/Compendium/CompendiumPreview.tscn -- --start merchant --demo --advance 3 --compendium arts:spinning --shot /tmp/c.png`.
- Caslon italic: `liga` off (its "st" ligature renders as long-s).
## Graphics — era editions (2026-12-13, PRs 128/130 + map)
- Towns: `plan_<era>[_rail].svg` for 1815/1835/1848/1871/1895 in all six towns (`tools/art/city/run.py --eras <town>`; spec keys `rails`, `park`). `CityEditions.cs` picks the newest edition ≤ year (rail only with a working rail link) and cross-fades. Lossy import (~0.6 MB each).
- UI kits I–IV: `Widgets/EraKit.cs` (boundaries 1815/1848/1880). Engine is wiring it into the frame.
- Map: `britain_{1815,1848,1880}.svg` (`tools/art/map_editions.py`): cartouche, frame and sea tint; MapView swaps by year.
- `CityView.PeriodEditions` off → 1770 look everywhere (Settings checkbox, PR 129).
- Open: deposit badges (local branch `deposit-badges`, commit d3ba51f) waits on PR 116; redo weak drawings (raw_cotton, shipyard, motor_car).

## Politics, 2026-12-13 (ADR-011)
- Shipped: `src/IRGuild.Sim/Politics/` + `data/game/politics.json`. 24 public Acts 1782–1911 (placeholder register until Gemini T7),
  hazard calibrated so hands-off medians match statute years (64 full runs: all medians within ±2 years; `irguild-sim politics-report`).
- Lobbying (Tullock r=0.5, blocking ×1.5), pocket boroughs (gone after 1832), places, seats, bills from templates, private Acts →
  extra plots `<kind>-x<n>` reserved for the promoter, Leagues, grievance → threat → Reform hazards, riots, revolution tail.
- Great Debates: pause with `interactiveDebates: true`; sealed pledges, label-only speeches, one rebuttal, division with decomposition.
- Open: wire import duties into arrivals (engine); dynasty `StatusQuery` swap in `StatusBridge`; multiplayer host buffering + relay
  `/classify`; client Parliament screen (none yet); AI lobbying; Gemini T7/T11 data then `politics-calibrate --write`.
## Dynasty, 2026-12-13 (ADR-013)
- Shipped: `src/IRGuild.Sim/Dynasty/` (families, people, know-how, marriage market, sons-in-law as managers, positional status,
  offices and honours, patronage), `data/game/dynasty.json` (+ schema), Family tab (`client/scripts/FamilyCouncil.cs`), opens each January.
- Hooks in core: WorldState/StateHasher/Simulation (Init + January), Management (appointees), FirmSystems (salary, loss, know-how
  factor), Credit.Limit (status multiplier + land), SimCommand registrations, WorldSnapshot.Families, GameData.Dynasty.
- Politics: `StatusQuery` is the interface (Sigma, Rank, SeatsHeld/SetSeatsHeld, AddStatus). Parliament's StatusBridge swaps to it.
- Calibration v1 (2026-12-13): `irguild-sim dynasty-report` against the T8/T11 series puts all 17 moments in band (v1.1).
  See `docs/research/dynasty-calibration.md`. Values are edited in `tools/gen_dynasty.py`.
  v1.1: all 17 moments are in band. Honours are a seeded lottery among qualifying families, there are 6 greater-gentry families, and widows marry to age 45.
- Loans: `StatusQuery.LandValue/KinLenders/ForecloseLand` feed the engine's loan contracts (ADR-014). The engine removes
  `CreditMultiplier`/`LandCollateral` from Credit.Limit.
- Next: AI marriage strategy (AI uses the open market only); family tree view with the frames/tree art;
  Playtest moments: top-σ persistence, share of AI wealth in land, firm survival with and without the layer.

## Engine — chemicals, electricity, rubber, motor (ADR-019, 2026-12-13)
- `goods.fromYear` and `goods.tradable` (engine). Soda (kelp → Leblanc → Solvay), electricity (from 1882, local only), raw rubber
  from the new port `para` (from 1840), motor cars (from 1896, steel + machinery + rubber). Data from `tools/tech/build_chains.py`.
- Open: client `MapView.AbroadEdge["para"]`, greying of not-yet goods; petrol, magnetos and dyes not modelled; all trends placeholder.

## Engine — bar iron, steel and engineering (ADR-018, 2026-12-13)
- Goods bar_iron, steel, machinery; works iron_forge, steelworks, engineering_works with 11 methods (finery → puddling → wet puddling;
  crucible → Bessemer → open hearth / basic; millwrights → machine tools → standard parts on steel). Generators: `tools/tech/build_chains.py`
  then `tools/tech/build_methods.py`; check with `tools/tech/chain_report.py /tmp/m_*.csv` (needs `--metrics`).
- Methods may now switch input goods (Bessemer takes pig iron, crucible took bar iron); background uses the union of input goods.
- Hands-off pig iron and steel track uk_output_benchmarks/6 within ~25% from 1830 (pig overshoots after 1890). Steel falls to £9 by 1880.
- Open: hardware and cutlery still take pig iron (should take bar iron and steel); machinery is final demand only; supply/demand trends are
  placeholder residuals for Playtest to refit. Next PR: chemicals, electricity, rubber, motor (good introduction years, non-tradable electricity).

## Engine — technology vintages (ADR-012, 2026-12-13)
- `src/IRGuild.Sim/Technology/`, `data/game/technologies.json` (31 methods over the 7 works types with methods; written by
  `tools/tech/build_methods.py`). Works carry a method; `build {method?}` and `retrofit_building`; patents with licence per batch.
- Background economy diffuses methods by replicator dynamics on unit-cost advantage (Mansfield/Griliches logistic). Hands-off runs
  match 8 register anchors, RMSE 0.045 share points (`tools/tech/diffusion_report.py` on `--tech-metrics` CSVs).
- Technology trends cut to residuals of PR 81's totals (ADR-012 calibration section). Obsolete methods (<2%, a later one >50%) can't be built. Price change 1775→1913: cloth −53%, yarn +5% (too flat, open), pig iron −10%, coal +44%.
- Open for other owners:
  - AI houses: `AiSystem.Evaluate` still uses type base figures. Switch it to `Technology.BestNew(data, s, t)` figures, and re-equip with
    `Technology.RetrofitOptions` / `RetrofitGain`, then call `FirmActions.Retrofit`. Hands-off AI builds few textile works by 1913.
  - Client: works folio should show `BuildingSnapshot.Method` and a re-equip button (`Simulation.RetrofitOptions`). The build card
    should show `DefaultMethod` with a method picker. Compendium Arts can light "in use / available" from `WorldSnapshot.Technologies`
    (`HistoryId` = arts id, `OutputSharePermille` = national diffusion).
  - Credit, politics and dynasty plant values still use the type's base build cost (`Technology.Of(data, b).BuildCostPerLevel` is the method's).
  - Playtest: `CandidateGenerator` uses base figures. Diffusion series for logistic fits: `--tech-metrics`.
- Next (parallel track): new works and goods for the Era II–IV chains (bar iron, steel, engineering, chemicals, electricity, rubber, motor)
  using the same method shape; power-engine vintages as a coal-use modifier; know-how penalty on a new method.

## Client team 2 — Intelligence book (2026-12-13)
- New `client/scripts/Info/` (partial `Main`, owned by client team 2): **Intelligence**, a Ledger-style two-page book, key **I**.
  Sections: Goods (commodity folio per ui-disclosure-spec §5: national book, 10-year price, announced secular trends in %/decade,
  10-year outlook with ±1 sd band, supply chain and your capacity, where it trades), Houses (dossier: accounts, credit, family,
  Parliament interest, works, routes), Towns (plots by kind, works by house, local output/demand, banks, carriage), Overseas
  (voyage, losses, monopolies, prices vs home), Afloat (every cargo of yours on the way), Dispatches (all 200 held, filter by house),
  The Nation (money market, grievance/levers, Commons, all known trends).
- Main.cs call sites only: `RefreshInfo(fromTick)` in Refresh, `InfoLink(...)` in the Dispatches drawer, Markets/town-market folios,
  Rivals folio, town Industry tab. Screenshot arg: `--info section[:row]`.
- Not covered (no sim data yet): intelligence sources/lead times (spec §5), P10–P90 price band, AI-house specialisation.

## AI houses (2026-12-13, ADR-015)
- Eight specialised houses in `scenario.json` (focus, trader, maxRoutes/maxOverseas, insure, own hurdle, tradeGoods); count 0–8
  via `Simulation(..., aiHouses)`, the new-game page, the host lobby (protocol 5) and saves. Default 4.
- AI closes works on their own accounts, retrenches when overdrawn and losing, keeps a wage reserve; ventures price agency,
  insurance and a 1/40-of-stock cap. Probe: `irguild-playtest houses SEEDS YEARS OUT N`; report `playtest/reports/2026-12-13-ai-houses.md`.
- Next (same thread): difficulty setting (Easy/Normal/Hard) with Normal ≈ a competent new player; wire tech vintages
  (Technology.BestNew, retrofits) into AiSystem.Evaluate once PR 85 is on main.

## AI difficulty (2026-12-13, ADR-015 addendum)
- Easy/Normal/Hard rival skill (`scenario.aiDifficulties`), picker beside the house count on the new-game page and host lobby,
  saves, protocol 6. Houses build only in home towns; AI uses BestNew methods, re-equips, sources inputs from other towns.
- Report: `playtest/reports/2026-12-13-ai-difficulty.md`. Open: Halden (cotton) survives 6–12/12 hands-off; playtest to rescore
  firm size/exit moments (`irguild-playtest sectors 8 131 D` + scorecard).

## AI borrowing (2026-12-13, ADR-015 addendum)
- `AiSystem.Headroom/Raise/ManageDebt`: houses borrow within a per-house leverage target, through the lenders' offers, with
  difficulty-scaled caution (stress = panic or bank utilisation past threshold). Probe: `irguild-playtest houses 8 100 OUT default normal`
  now prints house debt/assets by period and whether house failures fall in panic years.
- Open: houses hoard cash after ~1800, so leverage stays low and panics rarely bite. Needs a surplus-cash outlet (drawings into
  land/funds), a Cem decision; `aiLandShareOfSurplus` can't simply be raised (tuned against the peerage moment).

## Technology thread, 2026-12-13 (ADR-020)
- Added petroleum (New York; Russian oil via Hamburg from 1884), synthetic dyes (dye_works; Germany via Hamburg), magnetos (Bosch via Hamburg; one per motor car; magneto_works has no British background) and telephony (non-tradable; telephone_exchange in every town; manual → central battery 1900 → Strowger 1912).
- Engine fix: late goods grow from their introduction (`IntroPopulation`), and their markets deepen with their demand trend. Before this, background telephone exchanges and electricity were sized against 1770 population, and New York oil was oversupplied about 15×.
- Hands-off: telephones 1.06M line-months/yr by 1913 (~14 per 1000); petroleum £8.4; motor 2.6k/yr at £304; electricity 268 GWh at £27.9. Diffusion RMSE 0.043.
- Pig iron and steel on main are now below the PR 94 fit (1913 pig 1.53M vs 2.23M; steel 650k vs 1.14M, game units). This comes from main changes since PR 94 (baseline run without ADR-020 shows it), so the playtest thread should refit.
- ROI probe (EstimateBuilding ×12 / build cost) for every works type: /mnt/project-files/tech/roi-probe-2026-12-13.txt. Rents are systemic (background cost multiplier 1.6). Sent to playtest.
- Next: playtest diffusion issues (self-acting mule adopting early, handloom rebuilds in the 1860s), then endogenous transport (canal and railway projects through private Acts plus subscribed capital; the stock market is parked).

## Technology thread, 2026-12-13 (recalibration to Gemini T12b/c)
- lines.json capital/years from `uk_named_canal_and_railway_lines_1766_1845`; toll share 0.25, GJR/L&B revenue factor 0.3/0.4; railway net returns 1850-99 ≈ 4-7% per trunk line, capital-weighted ≈ 4.6% (history 3.4-4.4%). ADR-022 addendum.
- Telegraph: London–Liverpool/Manchester 1848; notes cite `uk_telegraph_and_cable_opening_dates_1839_1874`.
- Agencies: sourced per-port upkeep (£300/yr Europe/US, £500/yr far ports) tried and held back: as a flat cost it bankrupted small AI overseas houses (AI survival 0.70 → 0.65 over 24 seeds) and at a £100 fee one AI house took 95%+ of AI wealth. Next: model the correspondent's 2.5%/5% commission on turnover instead (uk_overseas_merchant_agency_costs_1800).

## Technology thread, 2026-12-13 (cars, rail capacity, Bessemer capital)
- Rail links never gained capacity after opening, so every main line was at 97–100% use from 1850 (London–Birmingham since 1850). This starved Birmingham of magnetos, so car output fell to 2.6k a year. Added widening eras to links.json, e.g. London–Birmingham rail capacity goes 40k → 120k (1868) → 240k (1890) → 360k (1900). These are placeholders following the UK railway goods-tonnage path.
- Motor demand refit: 0.003 per 1000 at +21.5%/yr; supply and magnetos +23.5%. Hands-off: cars 5.0k in 1913 at £298 (UK 34k/6 ≈ 5.7k); steel 1.14M (benchmark 1.28M); pig iron 2.11M (benchmark 1.71M); diffusion RMSE 0.076.
- Bessemer k 0.18 → 0.45. 1860 works were earning about 1,800% a year. Playtest's SectorProbe also counted capital at the type's base cost, not the method's (told them).

## Technology thread, 2026-12-13 (ADR-022: canals and railways as projects)
- Canals and railways are now projects (`data/game/lines.json`, `src/IRGuild.Sim/Lines/`). Each needs a private Act and capital, and players can promote, subscribe or lobby for and against. Outside investors promote on a time and traffic hazard. Hands-off openings are within about 2 years of history (table in the ADR). Railway returns are about 8%.
- `irguild-sim run --lines f.csv` gives openings and returns per project per year.
- AI houses subscribe spare cash to lines (ADR-022 addendum).
- Next: UI (engine thread); a ledger row for dividends; turnpikes/telegraph; colliery depth/exhaustion rule (playtest suggestion) for realistic pit capital.

## Technology thread, 2026-12-13 (ADR-023: telegraph)
- Background carriers on sea links trade on news as old as the passage, until the link's `telegraphYear` (domestic 1847/1850, Hamburg 1853, Atlantic 1866, Bombay 1870, China 1871). Overland news is fresh. Effect: coastal coal gap dispersion and London coal volatility fall after 1850. `LinkSnapshot.NewsLagDays` and `TelegraphYear` are available for the client (e.g. "news from New York: 5 weeks old").
- Next (needs Cem/contract): hide stale abroad prices from players without the telegraph or an agent (information as an asset).

## Technology thread, 2026-12-13 (ADR-024: overseas agencies)
- Ports abroad are opt-in: you need an agency there (£300 to open, £5 a month) to buy, sell or run routes. AI trading houses open agencies as they enter a port and let them go when they leave. The client hides abroad prices and routes without one (engine thread).

## Headlines thread, 2026-12-14 (ADR-037: historical headlines)
- `data/game/headlines.json`: 393 stories 1770–1914 in 17 categories, 107 with Whig/Tory slants. Dated stories print on the day the
  news reached Britain; 33 are set off by this game's Acts, lines and panics instead (`on`). `requires`/`excludes` drop a story for
  good when the world contradicts it. Code: `src/IRGuild.Sim/Press/Headlines.cs`, `PressSystem.FireHeadlines`. Tests: `HeadlinesTests`.
- Seed 42 hands-off: 388 printed; Clare election, Wellington's duel and the unstamped war dropped (emancipation 1826, stamp cut 1835).
- Open: no paper before 1785, so the six 1770–84 stories print nowhere (option: a Morning Chronicle masthead, 1769, Whig). Client
  needs a `News` section and a RulesVersion bump. Research/Gemini to audit dates (calibration `literature-recall-2026-12`).
