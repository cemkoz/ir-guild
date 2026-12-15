# Sim ↔ client contract (v1, Phase 1)

The sim core (`src/IRGuild.Sim`) is driven only through this surface. Godot client, CLI, tests, bots
and future network code all use it. Changing it requires an ADR (`docs/decisions/`).

## Lifecycle
```csharp
var data = GameData.LoadFromDirectory("data/game");  // validates, resolves ids → indices
var sim  = new Simulation(data, seed: 42, startOption: "merchant");   // or "gentry", or "gentry/newcastle/mining" (ADR-032); GameData.LoadEmbedded() in the client
sim.Enqueue(new AdjustStockCommand(Tick: 24, City: "manchester", Good: "raw_cotton", Delta: 500));
sim.Step();                 // one tick = one month
sim.RunTicks(12);           // one year
WorldSnapshot s = sim.Snapshot();   // immutable copy; safe to keep across ticks
string h = sim.StateHash();         // SHA-256 of full state; equal hashes ⇔ identical worlds
var fork = sim.Clone();             // deterministic fork (planners, what-if); same commands ⇒ same hashes
long q = sim.QuoteBuy("london", "grain", 100);   // price-impact quote, no state change (also QuoteSell)
```

## Commands (input)
- Abstract `SimCommand(long Tick)`; JSON-polymorphic on `"type"`.
- Applied at the start of `Tick`, before any system runs, in enqueue order. Commands for past ticks throw.
- Commands reference entities by **string id**, never by index (indices are an internal detail).
- Commands name the acting firm (`"player"` for the human; AI firms act internally). Invalid commands
  don't throw: they're rejected with an event ("Cannot do that: …") for that firm.
- v1 commands: `build {firm, city, buildingType, plot?}` (plot id such as `riverside-2`; omitted = first free suitable plot), `upgrade_building {firm, buildingId}`, `demolish_building`,
  `set_building_automation {firm, buildingId, autoBuyInputs, autoSellOutputs}`, `buy`/`sell {firm, city, good, quantity}`,
  `create_route {firm, from, to, good, quantityPerMonth, buyAtOrigin, sellAtDestination}`, `delete_route {firm, routeId}`,
  `adjust_stock` (debug).
- Lockstep multiplayer (Phase 1.5) = all peers exchange commands per tick and compare `StateHash()` periodically.

## Snapshot (output)
`WorldSnapshot { Tick, Year, Month, Cities[], Firms[], Buildings[], Routes[], Shipments[], Events[], … }`
`CitySnapshot { Id, Name, Population, Markets[], Plots[] }`, `PlotSnapshot { Id, Kind, Building? }`, `MarketSnapshot { Good, Stock, PriceFarthings, HasMarket }`,
`FirmSnapshot { Id, Name, IsPlayer, Cash, NetWorth, LastMonthProfit, Sales, Purchases, Wages, …, Inventory[] }`,
`BuildingSnapshot` (now carries `Plot`), `RouteSnapshot`, `ShipmentSnapshot { From, To, Good, Quantity, Firm, DepartTick, ArrivalTick }`, `EventSnapshot`.
Static data (goods, cities with map coordinates, building types, links, paths) is read from `sim.Data`.
Money is in farthings (4 per penny, 960 per pound). Display formatting (£ s d) is the client's job.

## Tick pipeline (order is part of the contract)
0. reset firms' monthly accounts → 1. due commands → 2. (January) population growth + annual supply shocks →
3. shipment arrivals (firm cargo may sell on arrival) → 4. endowment output → 5. background industries →
6. firm buildings → 7. firm routes → 8. household consumption → 9. background carriers → 10. AI firms →
11. price formation → 12. accounts and bankruptcy → tick++

## ADR-004 changes (daily clock)
- `Tick` is a day (`Simulation.TicksPerMonth` = 28, `TicksPerYear` = 336). `WorldSnapshot` adds `Day` (1–28) and `Trends[]`
  (`TrendSnapshot`: rates in per mille; show only `Announced` ones). `FirmSnapshot.MarketFees`: fees inside last month's purchases and sales.
- Posted prices change only at month end. Quotes (`QuoteBuy`/`QuoteSell`) include impact, spread and the market fee.
- Household buying and firms' automatic local sales run weekly (2026-12-13), so stocks, quotes and cash from sales move once a week.
- ADR-016: market stock above target decays monthly (`goods.json` `overhangLossPerMonth`).

## ADR-005 additions (2026-12-12)
- `FirmSnapshot`: `Establishments`, `SpanOfControl`, `AgencyLossPermille` (output share lost at hired-managed works and routes).
- `BuildingSnapshot.Managed`, `RouteSnapshot.Managed`: true when the establishment is beyond the family's span.
- Economy data: `familySpanOfControl`, `managerSalaryPerMonthFarthings`, `agencyLossPerSpan`, `agencyLossCap`.
- Background carriers now close price gaps (see ADR-005); `traderShareOfStockPerMonth` = share of the gap closed per week.

## ADR-006 additions (2026-12-12)
- `FirmSnapshot.CreditLimit` (overdraft line, farthings) and `FirmSnapshot.Interest` (last month). Cash may be negative down to −CreditLimit.
- Economy data: `creditCollateralShare`, `creditInterestAnnual`.

## ADR-007 additions (2026-12-12)
- `RouteSnapshot.LagDays` replaces `LagMonths`. New `WorldSnapshot.Links` (`LinkSnapshot`).
- `GameData.Paths` removed: use `Simulation.Path(from, to, good)` (path + freight per tonne at current congestion).
- Data: `links.json` entries have `eras`; `economy.transportModes`, `economy.congestionThreshold`; `goods.freightClass`.

## ADR-008 additions (2026-12-12)
- `CreateRouteCommand` gains optional `bool Insured = false`.
- `CitySnapshot.Abroad`, `CitySnapshot.Region`; `RouteSnapshot.Insured`, `LossPermille`, `ClosedBecause`;
  `LinkSnapshot.PrivateTrade`, `LossPermille`; `FirmSnapshot.Insurance` (premiums less claims, last month).
- `Simulation.PathRisk(path)` → (loss permille, closed-because or null) for clients.
- State: `SupplyTrend`/`DemandTrend`/`TrendLevel` are indexed per city·good (`Ix(c, g)`); `Shipment.Lost`, `Shipment.InsuredValue`.
- Data: `cities.abroad`, `cities.region`, `cities.marketDepthMultiplier`; link eras `privateTrade`, `lossRate`; modes `ocean`,
  `ocean_steam`; `economy.insuranceLoading`; `goods.trends[].cities`. `import_house` and `import_raw_cotton` removed.

## ADR-009 (multiplayer, 2026-12-13)
No sim API change. Multiplayer seats are `externalFirms` with `withPlayer: false`; clients must identify "me" by firm id,
not `FirmSnapshot.IsPlayer` (false for every multiplayer seat). Lockstep code lives in `src/IRGuild.Net`.

## ADR-011 (Parliament and politics, 2026-12-13)
- `Simulation(data, seed, start, withPlayer, externalFirms, interactiveDebates = false)`; `sim.DebateOpen` (game paused: `Step()` applies
  due commands but does not advance `Tick`). Lockstep peers must agree on `interactiveDebates`.
- Commands: `lobby {firm, act, side: aye|no, farthings}`, `buy_borough`, `buy_place`, `stand_for_seat`,
  `propose_bill {firm, template: register|bounty|duty|regulation|burden, act?, good?, buildingType?, targetFirm?, permille}`,
  `promote_private_act {firm, city, plotKind}`, `found_league {firm, act, side}`, `join_league {firm, league}`,
  `debate_pledge {firm, act, side, farthings}`, `debate_speech {firm, act, speechHash, labels}`, `debate_rebuttal {firm, act, labels}`,
  `debate_abstain {firm, act}`, `debate_advance {act}` (host timer). `labels` = `SpeechLabels {addressees[], frames[], claims[{kind, city?, good?, act?, value}], flags[], contests?[{firm, claim}]}`.
- `WorldSnapshot.Politics` (`PoliticsSnapshot`): Acts (stage, odds now/last session, pro/con effort, stakes), factions' seat shares,
  grievance by group, threat, bread index, levers, families (boroughs, places, seats, σ, spend/income, hostility), leagues,
  open `Debate` (pledges sealed until the pledge phase ends), `LastDivision` (probability with historical / resources / persuasion logits),
  available frames. Plots may include `"<kind>-x<n>"` extra plots from private Acts.

- Free-text speeches (ADR-011 addendum: the clerk): `SpeechClerk.Label(sim, act, text, menu?)` → `SpeechLabels` for `DebateSpeechCommand`; deterministic, no network. `LockstepPeer.CanClassifySpeech` is always true.
- Parties (ADR-011 addendum): `PoliticsSnapshot.Parties` / `Blocs` / `PartyCohesionPermille`; `ActSnapshot.PartyLine` (null on a free vote) and `Leans` (lean of every interest × party bloc, permille).

## ADR-013 (dynasty layer, 2026-12-13)
- Commands: `buy_land`, `sell_land`, `build_country_house`, `philanthropy`, `set_education`, `appoint_manager`, `dismiss_manager`,
  `propose_match`, `set_marriage_hold` (people referenced by numeric `person` id from `FamilySnapshot.Members`).
- `WorldSnapshot.Families` (null when `data/game/dynasty.json` is absent): `FamilySnapshot`, `PersonSnapshot`, `SuitorSnapshot`.
  Know-how vectors are per mille, indexed like `sim.Data.Dynasty.Industries`.
- Tick pipeline: step 2 (January) now also runs the dynasty year after the economy's annual step.
- Other modules read and write status through `IRGuild.Sim.Dynasty.StatusQuery`.
  Credit contracts (engine) read `Sigma`, `Rank`, `LandValue` (farthings) and `KinLenders` (count and wealth of living
  in-law families), and call `ForecloseLand` (removes newest parcels first, costs standing) when a mortgage is called in.

- `FirmSnapshot.Family` (ADR-013): last month's net family drawings (portions, jointures, schooling, gifts out; land rent and
  portions in). Not part of `LastMonthProfit`. Land and house purchases count under `Investment`.
  Household drawings are on the same line. `FamilySnapshot.StatusDrivers` (source and milli-points a year), `StatusTrendMilli`,
  `DrawingsPerYear`.
- Character traits (ADR-013 addendum): `PersonSnapshot.Traits` and `SuitorSnapshot.Traits` (trait ids; names and descriptions in
  `dynasty.json → traits.list`), `FamilySnapshot.GamblingLastYear` (farthings, won > 0), `RetrofitCostPermille` (the head's
  re-equipping cost factor). StatusQuery: `RetrofitCostFactor`, `AiRetrofitAppetite`, `AiLeverageFactor`, `MinMethodAge`, `Oratory`,
  `Leaning`, `HeadTraits`.
- Family tree (ADR-013): `PersonSnapshot.FatherId`, `MotherId`, `DeathYear`; `FamilySnapshot.Kin` (player family only): the dead of the last
  two generations (role `deceased`, age at death) and living daughters married out (role `daughter-out`).
- Country seat (ADR-013): `FamilySnapshot.Seat {Name, CountyId, County, MapX, MapY}` (Britain-map units of
  client/assets/map/britain_layout.json); null until the family first holds land or begins a house. `House` says none/building/built.
## ADR-012 (technology vintages, 2026-12-13)
- Commands: `build {…, method?}` (null = cheapest available now), `retrofit_building {firm, buildingId, method}`.
- `BuildingSnapshot.Method`; `CapacityPerMonth` and `UpgradeCost` are the method's. `WorldSnapshot.Technologies[]` (`TechnologySnapshot`,
  empty without `data/game/technologies.json`): per method its type, kind (`retrofit`|`rebuild`), `FromYear`, `Available`,
  `BackgroundOnly`, `Improves[]`, background `SharePermille`/`OutputSharePermille`, patent, `HistoryId` (→ Compendium/Arts), per-level figures.
- Planning: `EstimateBuilding(city, type, method?)`, `DefaultMethod(type)`, `RetrofitOptions(buildingId)` → (method, cost, monthly gain).
- Tick pipeline: step 2 (January) runs the technology diffusion step after the economy's annual step, before the dynasty year.
## ADR-014 (loan contracts and local banks, 2026-12-13)
- Commands: `open_account {firm, bank}`, `arrange_overdraft {firm, bank}`, `discount_bill {firm, bank, farthings, tenorMonths, renew}`,
  `take_mortgage {firm, building|null (land), farthings, years}`, `take_partner {firm, farthings, kin}`, `repay_loan {firm, loan}`,
  `set_bill_renewal {firm, loan, renew}`. Banks are referenced by string id (`"<city>-<n>"`), loans by numeric id.
- `WorldSnapshot.Credit` (null when `data/game/lenders.json` is absent): `CreditConditionsSnapshot` (Bank Rate, shadow rate, usury cap,
  contract rates, panic, availability), `BankSnapshot[]`, `LoanSnapshot[]` (all firms), `FirmCreditSnapshot[]` (trade credit, debts by kind,
  debt to assets), `Offers` (`CreditOffersSnapshot` per human-run firm, `OffersFor(id)`: per bank: overdraft limit/fee/why-not and bill capacity; mortgage offers per works
  and for land; kin and sleeping-partner capital and profit share). Rates are permille per year.
- `FirmSnapshot.CreditLimit` keeps its meaning (what may be drawn below zero cash): now trade credit + overdraft limits, cut in a panic.
  `FirmSnapshot.Interest` now includes all finance costs: interest, discounts, arrangement fees, commissions and partners' profit shares.
- Tick pipeline: January runs the credit year (bank capacity, new banks, AI lines) after the dynasty year; month end runs the credit month
  (relationships, panics, bank failures) before firms' accounts; each firm's accounts first settle its contracts.

## ADR-017 (wage model, 2026-12-13)
- `data/game/wages.json` (schema `wages.schema.json`): national and per-town wage index, regional factors, background labour share,
  adaptive trigger Acts, per-Act wage shifts and the labour-market elasticity.
- `WorldSnapshot.Wages` (null without wages.json): `TownWageSnapshot(City, LevelPermille, HistoricalPermille)` and `AdaptiveFromYear`.
- Works' wages are `level × wagesPerMonthFarthings` per level; `Simulation.EstimateBuilding` uses the town's level.

## ADR-018 (bar iron, steel and engineering, 2026-12-13)
- New goods `bar_iron`, `steel`, `machinery` (category `capital`) and works types `iron_forge`, `steelworks`, `engineering_works` (with methods).
- `MarketSnapshot.Produced`: cumulative units made in the town since 1770 (background and works). CLI `--metrics` adds `produced_cumulative`.
- Data: `goods.householdDemandPer1000PerMonth` is a number (decimal). A method's recipe may use other input goods than its type's base recipe
  (outputs must match).
## Links (2026-12-13)
- Link eras may set `freightMultiplier` (default 1; e.g. war-time freight). New mode name `coastal_steam` (rates come from `economy.json` `transportModes`).

## ADR-015 (specialised AI houses, 2026-12-13)
- `Simulation(data, seed, start, withPlayer, externalFirms, interactiveDebates, aiHouses = null)`: seats the first `aiHouses` of
  `Scenario.AiFirms` (0..pool size; null = `Scenario.DefaultAiHouses`). `sim.AiHouses` reports it. Lockstep peers must agree.
- `AiFirmSpec` gains `Description`, `Focus`, `Trader`, `MaxRoutes`, `MaxOverseas`, `Insure`, `MinAnnualReturn`, `TradeGoods`.
- Net protocol 5: `NetMessage.AiHouses` on `start`/`resume`; `LockstepHost.StartMatch(seed, start, debates, aiHouses)`;
  `LockstepPeer.CreateSimulation(..., aiHouses)`.
- Difficulty (ADR-015 addendum): `Simulation(..., aiDifficulty = null)` takes an id from `Scenario.AiDifficulties`
  ("easy"/"normal"/"hard"; null = `Scenario.DefaultAiDifficulty`); `sim.AiDifficultyId`. Protocol 6: `NetMessage.AiDifficulty`;
  `StartMatch(..., aiHouses, aiDifficulty)`; `CreateSimulation(..., aiHouses, aiDifficulty)`. `AiFirmSpec.Towns`/`BuildsIn`.


## Works profit history (2026-12-13, additive)
- `BuildingSnapshot.ProfitToDate`: sum of every closed month's `ProfitLastMonth` since the works was built (farthings).
- `BuildingSnapshot.RecentProfits`: the last up-to-12 monthly profits, oldest first (`ProfitLastMonth` is the final entry).
  Kept in `WorldState` (hashed), so saves (command-log replay) restore it exactly.
- `BuildingSnapshot.RecentAccounts`: the same months as `WorksMonth { Sales, Inputs, Wages, Running, InputUnitsUsed, InputUnitsBought,
  Commission, Spread }` (Sales − Inputs − Wages − Running = that month's profit; units bought by its own auto-buy, the rest own supply).
## ADR-034 (works-to-firm bridge, warehousing line, 2026-12-14, additive)
- `FirmSnapshot.Storage`: warehousing last month (upkeep away from works + storage over capacity). No longer inside `Carriage`.
- `FirmSnapshot.WorksBridge { WorksProfit, UnsoldAndTrading, Carriage, Storage, Finance, Other }`:
  `LastMonthProfit = WorksProfit − UnsoldAndTrading − Carriage − Storage − Finance − Other` exactly.
- `FirmSnapshot.NetWorth` = Cash + Stock + Plant + Shares + Land − Debts; parts in `FirmSnapshot.NetWorthParts { Stock, Plant, Shares, Land, Debts }`.
- `FirmSnapshot.Rent`: land rent received last month, now monthly and no longer inside `Family`.
- A player works' restart charge (`set_staffing` from 0) now counts in its `ProfitLastMonth` (it was only in `RecentAccounts`).
## ADR-019 (chemicals, electricity, rubber, motor, 2026-12-13)
- Data: `goods.fromYear` (closed before it: no trade, production, demand or price change; markets open at target that January) and
  `goods.tradable` (false: no path, no carriers, `create_route` refused). Abroad ports may omit consumer-good markets.
- New goods `soda`, `electricity` (not tradable, from 1882), `raw_rubber` (from 1840), `motor_car` (from 1896). New works `alkali_works`,
  `power_station`, `motor_works`, and a new abroad port `para`. Buying or selling a good before its year is refused.

## Late goods (ADR-020)
- New goods: `petroleum` (1862), `dyestuff` (1857), `magneto` (1896), `telephony` (1879, `tradable: false`). New works: `dye_works`, `magneto_works`, `telephone_exchange`. `build_motor_car` takes 5 magnetos per batch of 5 cars.
- `WorldState.IntroPopulation` (per city and good, hashed): growth of a good's background capacity and market depth counts from its `fromYear`. `GrowthFactor(data, city, good)`. Late goods' target stocks also scale with their demand trend. No snapshot or command changes.
## ADR-021 (profit-rate levers: convex agency loss, entry booms, 2026-12-13)
- `economy.json` `agencyLossExponent` (int ≥ 1, default 1): agency loss per managed establishment = `agencyLossPerSpan × (managed/span)^exponent`,
  capped. `Management.AgencyLoss(data, managed)` is the one formula; AI and bots call it.
- `data/game/booms.json` (schema `booms.schema.json`, optional). `WorldSnapshot.Booms` (null without it): `SectorBoomSnapshot(City, Good,
  ExcessReturnPermille, RunMonths, HazardPermillePerYear, CapacityPermille, LastEventYear, EntrantOutputPerMonth)`; a rising `HazardPermillePerYear` is the rumour of
  coming competition (negative = slump). Booms and slumps log a public dispatch (firm = null).
- Tick pipeline: weekly `EconomySystems.BoomEntrants` after background industries (entrants' output); month end runs `BoomSystem.MonthEnd`
  after firms' accounts. One RNG stream `booms`, one draw per town × good per month.
## ADR-022 (canals and railways as projects, 2026-12-13)
- `data/game/lines.json` (schema `lines.schema.json`, optional). A link era that names a project opens when the project opens; later same-mode eras on that link also wait for it.
- `WorldSnapshot.Lines` (null without it): `LineSnapshot(Id, Name, Kind, Links, Stage, Promoter, AvailableYear, HistoricalYear, CapitalFarthings, ActFeeFarthings,
  BuildMonths, SubscribedFarthings, Subscriptions, ActId, OpensTick, OpenedYear, RevenueLastMonthFarthings, CapitalNowFarthings, Notes)`. Stage: unpromoted | bill | building | open.
  While at `bill`, lobby on `ActId` with the existing `lobby` command (aye to hasten, no to block).
- Commands: `promote_line {firm, project}` (pays `ActFeeFarthings`), `subscribe_line {firm, project, farthings}` (stage bill or building; capped at capital left).
- Tick pipeline: January `LineSystem.Annual` (one draw per project, stream `lines:<id>`) before eras update; weekly `LineSystem.Weekly` after sales; month end `LineSystem.MonthEnd` before accounts.
## ADR-023 (news lags and the telegraph, 2026-12-13)
- `links.json` links take an optional `telegraphYear`. `LinkSnapshot` adds `NewsLagDays` (days, a multiple of 7: how stale background carriers' news of the far end is) and `TelegraphYear` (null = none). Background carriers price the far end off its stock `NewsLagDays` ago; firms' commands are unchanged.
## ADR-024 (overseas agencies, 2026-12-13)
- Commands `open_agency {firm, port}` (pays `Economy.AgencyFeeFarthings`) and `close_agency {firm, port}` (ends the firm's routes there). `buy`, `sell` and `create_route` touching a port abroad are rejected without an agency there.
- `FirmSnapshot.Agencies` (port ids). Upkeep `Economy.AgencyUpkeepPerMonthFarthings` per agency per month, in the firm's Carriage line.
## ADR-025 (integration frictions, 2026-12-13, additive)
- economy.json gains `runHysteresis`, `spreadDepthExponent`, `bidAskSpreadMax`, `restartCostMonthsOfWages` and `stockCarryShareOfBankRate`,
  all off by default. `Markets.Spread(d,s,c,g)` is the per-market spread. Quotes, Buy and Sell use it through the wedge, and clients
  showing a spread should call it rather than `Economy.BidAskSpread`.
- Restart costs appear in a works' Wages. The stock carry charge appears in the firm's InterestThisMonth.
- AI houses sell surplus stock monthly (beyond two months of own works' use plus own routes out of the town).

## ADR-026 (towns grow from what is built in them, 2026-12-13)
- `data/game/towns.json` (schema `towns.schema.json`, optional). Towns listed there grow each month toward
  `Pull × (B(t) + μ × Σ works' labour bill × (1 + pay premium)^ηw)`; others keep `annualPopulationGrowth`. Growth plots are in
  `City.PlotIds` from load (stable ids such as `riverside-10`) but closed until the town first reaches their population.
- `CitySnapshot.Plots` lists open plots only. `CitySnapshot.Growth` (null for towns on a fixed rate): `TownGrowthSnapshot(Target, BasePeople,
  WorksPeople, PullPermille, WagePermille, ProvisionsPermille, AmenityPermille, Fund, Amenity, AmenityFull, Edition, NextEditionAt, Peak,
  UpcomingPlots[GrowthPlotSnapshot(Id, Kind, Population)], Gifts[TownGiftSnapshot(Firm, Farthings)])`. `Edition` (0, 1815, 1835, 1848,
  1871, 1895) picks the era edition of the town plan; it follows the highest population reached and never goes back.
  Also `Census` (historical path now), `MinTarget`, `MaxTarget` (the band the target is held in; ADR-026 bounds addendum).
- `BuildingSnapshot.PayPremiumPercent`. `Method.LabourPerLevel` (wages + the labour share of running cost, 1770 wages).
- Commands: `fund_town {firm, city, farthings}` (to the town's improvement fund; status as philanthropy), `set_pay {firm, buildingId,
  premiumPercent}` (0 to `maxPayPremiumPercent`; the works' wages rise by that share).
- Tick pipeline: month start `TownSystem.Monthly` right after `EconomySystems.Monthly`. Overhang no longer touches goods before their year.

## ADR-027 (standing orders, paced selling, warehouses, 2026-12-13)
- Paced selling (`economy.absorptionShare` θ > 0): goods a firm sells at a market go **on offer** and stay its own until the weekly
  fill, which takes at most θ × the week's offtake per market, pro rata among offers whose floor the bid meets. The price reads
  `Stock + offerPriceWeight × OnOfferTotal`. θ = 0 restores instant sales.
- Works' `autoSellOutputs` now offers their free output at the auto-sell floor (70% of posted price); cargo with `sellAtDestination` goes on offer on arrival at the route's `offerFloor`.
- `sell` is an instant sale to the dealers at `economy.dealerDiscount` under the quote (`Simulation.QuoteSellNow`; `QuoteSell` stays the market quote).
- New commands: `set_order {firm, city, good, kind: keep|offer|buy, amount, weeks=0, priceLimit=0, enabled=true, orderId=0}` (0 = new),
  `delete_order {firm, orderId}`, `move_order {firm, id, delta}` (orders and routes share one priority sequence),
  `set_route_order {firm, routeId, quantityPerMonth, threshold=-1, offerFloor=0, maxBuyPrice=0, enabled=true}`,
  `offer {firm, city, good, quantity, floor=0}`, `withdraw_offer {firm, city, good, quantity}`, `expand_warehouse {firm, city}`.
- `create_route` gains optional `threshold = -1` (≥ 0: ship the free surplus over it; `quantityPerMonth` then caps it, 0 = no cap),
  `offerFloor = 0`, `maxBuyPrice = 0`. New routes run after the firm's existing orders.
- Weekly pipeline: offtake counter rolls at week start → … → buy-up-to orders (before works) → works → warehouse pass (keep /
  send / offer orders in priority order, then works' auto-sell offers; replaces the old routes slot) → carriers → households →
  fills. Month end: warehouse upkeep (towns with goods but none of the firm's works) and storage over capacity, booked as Carriage.
- Snapshot (additive): `FirmSnapshot.OnOffer` (city, good, quantity, floorFarthings), `.Warehouses` (city, capacityTonnes,
  tonnesHeld), `.Orders` (id, city, good, kind, amount, weeks, priceLimit, priority, enabled, lastWeek, holding);
  `RouteSnapshot.Threshold/OfferFloor/MaxBuyPrice/Priority/Enabled/SentLastWeek/ShippedThisMonth` (month to date, for the logistics map); `MarketSnapshot.OnOfferTotal/AbsorptionPerWeek`.
  Net worth and credit collateral count goods on offer.
- Saves: the rules changed, so a command log from an older build does not replay to the same state (client `SaveGame` rules version 2).

## Civic institutions (ADR-028)
Commands: `found_institution {firm, city, type, name?, style?, material?, ornament?}`, `endow_institution {firm, institution, farthings}`,
`set_patronage {firm, institution, pays}`, `rename_institution {firm, institution, name}`, `restyle_institution {firm, institution, style?, material?}`.
Snapshot: `CitySnapshot.Growth.Civic` (CivicSnapshot) holds:
- `HealthFactorPermille`;
- `Services[]` with id, coverage, served, fund served, and effect now/min/max;
- `Institutions[]` with id, type, name, patron, founded, quality, capacity, served, endowment, upkeep, funded, style/material/ornament ids, restyleFrom and capital;
- `Sites`, `SitesUsed`;
- `Found[]`, the options for each type, with base capital, upkeep, capacity and Locked reason.

## ADR-029 (hand-set staffing, 2026-12-13)
- Command `set_staffing {firm, buildingId, staffPercent}` (0–100; not for AI houses; 0 → more costs restartCostMonthsOfWages).
- `BuildingSnapshot.StaffPercent` (default 100); new status `Unstaffed`. Non-AI works run at their staffing regardless of price.

## ADR-030 (newspapers, 2026-12-13, additive)
- Commands (text fields are printed verbatim, capped at 80/600 characters, control characters stripped, never read by the sim):
  `place_advert {firm, paper, good, intensity 1–3, headline?, text?}` (consumer goods only),
  `print_attack {firm, paper, target, charge, intensity, headline?, text?}` (`charge` ∈ `Press.Charges`, a label only),
  `print_campaign {firm, paper, kind: act|seat, act?, side: pro|con, intensity, headline?, text?}` (`seat` needs `stand_for_seat` first),
  `place_notice {firm, paper, notice, text?}` (`notice` = an id from `Press.OpenNotices`),
  `buy_newspaper {firm, paper}`, `sell_newspaper {firm, paper}`, `set_editorial_line {firm, paper, leanPermille, causes?: ["act:pro"|"act:con"]}`.
  Pieces are charged at once and printed in the next weekly issue (week start); effects apply when printed.
- Snapshot: `WorldSnapshot.Press` (null without `newspapers.json`): `Papers[]` (id, name, city, founded, active, leanPermille, owner,
  circulation, influencePermille, cover/price farthings, editionsPerWeekPermille, value, ownedSharePermille, causes, `Costs[]` per kind
  by intensity, `Issues[]` (last 12: number, tick, items with section, kind, headline, body, author, paid, target, act), `Intelligence`
  (owner only: rivals in arrears, this year's drawn supply shocks from July)); `StampFarthings`, `AdvertDutyFarthings`,
  `PaperDutyFarthings`; `Charges`; `OpenNotices[]` (id, firm, kind, subject, deadline, usedIn); `Pending[]`; `Campaigns[]` (per Act and
  paper: refusal reason per side, null = accepted).
- Weekly pipeline: the press issue runs last in the week-start block. Month end: press last (price-move news, circulation, profit,
  editorial causes, advert decay, AI press use). Annual: press heat halves.
- Politics: four new levers (`high_stamp`, `newspaper_stamp`, `advert_duty`, `paper_duty`) and four Acts (`stamp_duty_reduction`,
  `advertisement_duty_repeal`, `stamp_duty_repeal`, `paper_duty_repeal`); all α re-fitted. Seat chance gains the press campaign bonus.
- Selling (fills and instant sales) adds the house's brand premium from its adverts.
- Saves: rules changed; older command logs do not replay to the same state.
- Goods visibility (2026-12-14, docs/specs/goods-visibility-ui.md): `MarketSnapshot.Status` (`GoodStatus`: Closed / NotYet / Dormant / Active),
  `WorldSnapshot.Goods[]` (`GoodSnapshot`: id, name, category, unit, fromYear, tradable, national status), `FirmSnapshot.GoodsInPlay`.
  Derived at snapshot time; no state, no commands, hashes unchanged.

## ADR-032 (custom family start, 2026-12-14, additive)
- Start strings: `preset[/town[/expertise]]` (`StartSpec.Parse`, `.Canonical(data)`, `.Resolve(data)`); bare preset ids unchanged.
  `StartSpec.Towns(data)`, `StartSpec.Expertises(data)`, `StartSpec.PresetDefaults(data, preset)` for menus. Bad ids throw ArgumentException.
- `Simulation(..., externalStarts)`: one start per external firm. `StartOptionId` is the canonical wire string.
- Net protocol 9: `LobbySeat.Start`; guest → host `family {start}` (lobby only); `LockstepHost/Guest.ChooseStart(start)`.
- Net protocol 10 (lobby, ADR-009 amendment): `LobbySeat.Ready/House/Colour`, guest `seat {Mine}`, `lobby` carries match options;
  `LockstepHost.EditMySeat`, `SetMatchOptions`, `AllReady`, `StartMatch(seed)`; `LockstepGuest.EditSeat`, `SetReady`, `Mine`. Spec: docs/specs/mp-lobby-ui.md.

## Goods catalogue step 1 (2026-12-14, additive)
- Sectors (2026-12-14, docs/specs/sectors-and-colours.md): `GameData.Sectors` (`Sector`: id, name, colour `#RRGGBB`, pigment; display order),
  `Good.Sector`, `BuildingType.Sector` (default: its recipe's main output's), `GoodSnapshot.Sector`. One colour per sector across goods and works.
- Class-income demand (ADR-034): `data/game/classes.json`; no snapshot change. AI houses (ADR-035): `scenario.json → aiStrategy`; no contract change.

## ADR-037 (historical headlines, 2026-12-14, additive)
- Data: `data/game/headlines.json` (optional; loaded with the press). No new commands.
- Snapshot: `PressItemSnapshot.Section` may be `"News"` (new section), and `Kind` may be `history_<category>` (war, politics, unrest,
  economy, empire, crime, scandal, disaster, royal, science, technology, exploration, sport, arts, religion, society, health).
  Historical items have no author or target. Politics/unrest stories print in `Politics`, economy in `Business`.
- State: `PressState.StoryDone` (hashed). Wire kind `History` = 12.

## ADR-036 (experience tiers and the build gate, 2026-12-14)
- `BuildingType.Tier` (1–3, buildings.json `tier`). Every works type is in one dynasty industry (`Dynasty.IndustryOfBuildingType`, no −1).
  New industries: `engineering`, `chemicals`, `utilities`; `iron` (now "Iron and steel") holds iron mines, forges and steelworks; `mining` is coal.
- `build` is rejected unless the house has the know-how for the tier (`Experience.Check`); the reason is the usual "Cannot do that: …" event.
  Starting works are grandfathered. Upgrades and retrofits are not gated.
- Commands: `hire_expert {firm, city, industry, tier=0 (best on offer)}`, `place_expert {firm, expert, buildingId (−1 = off)}`,
  `release_expert {firm, expert}`.
- Snapshot: `WorldSnapshot.Experience` (non-AI houses; null when tiers are off): `ExperienceSnapshot {Firm, Industries[], Build[], Experts[], Pool[]}`.
  Spec: docs/specs/experience-tiers.md.
- State: `DynastyState.Experts` (hashed). Net protocol 11.

## ADR-039 (sell orders replace the works' auto-sell switch, 2026-12-14)
- `set_order` kind gains `sell`: hold back `max(amount, weeks × local works' use)`, offer the rest at `priceLimit` (0 = 70% of today's
  price). Sell orders run after every other order and route. `OrderSnapshot.Kind = "sell"`, `Holding` = the hold-back now.
- Every new works gets a sell order per output (weeks 4, amount 0, priceLimit 0) unless its firm already sells that good there.
- `BuildingSnapshot.AutoSellOutputs` is now derived (an enabled sell order offers one of its outputs here). `set_building_automation`
  keeps its shape; `autoSellOutputs` adds or removes the works' sell orders.
- Own supply first (PR 238): a works' auto-buy takes the firm's own goods off offer before buying; own supply used is not written
  down as unsold.
- Saves: rules changed (client `SaveGame.RulesVersion` 4).


## ADR-040 (playtest fields: flows, order tries, quotes, family outlook, sites, 2026-12-14, additive)
- `FirmSnapshot.Flows` (non-AI firms): last month's goods per warehouse slot (opening, made, lost, bought, arrived, used, used-own,
  sold, dispatched, agent loss, closing, revenue, cost). `WorksMonth` gains memos Restart, Expert, WriteDown, LostValue, OutputMade,
  OutputLost, NotInProfit; `WorksBridge` gains WriteDowns, LostOutput, Restarts, ExpertSalaries, WagesOutsideWorks, NotInWorksProfit.
- `RouteSnapshot.LastTry` (status untried / disabled / idle / sent / partial / failed, blocker, requested, sent, agent loss, limits),
  `AgentLossPermille`, `InTransit`, `LastArrival`. `OrderSnapshot.Blocker`, `Requested`, `OnOfferNow`, `FloorMet`.
- Read-only queries on `Simulation`: `QuoteBuyOrder`, `QuotePacedSale`, `QuoteDelivered`, `SiteEligibility`, `RetrofitEstimates`.
  Order price limits compare with the mid price (not the all-in ask/bid).
- `FamilySnapshot.HeirId`, `Succession`, `NextJanuary`; `PersonSnapshot.Learning`, `LeavesInJanuary`, `LeavesYear`.
- A hired expert's salary now counts in his works' `ProfitLastMonth` (non-AI houses only). Death notices say know-how went with the
  dead only when it did.
- New hashed state (flows, route/order tries, people's learning): client `SaveGame.RulesVersion` 5. Spec: docs/specs/playtest-fields.md.

## ADR-041 (plot kinds per production method, 2026-12-14, data)
- A method may list its own `plotKinds` (technologies.json), which replace the building type's for a new works with that method.
  Steam spinning (power_assisted_mule, self_acting_mule, ring_spinning_frame): riverside, town, wharf. `SiteEligibility.PlotKindsNeeded`
  and `Kinds[].Fits` follow the method asked about. Saves replay under the new rule: client `SaveGame.RulesVersion` 6.
