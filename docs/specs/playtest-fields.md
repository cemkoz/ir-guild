# Playtest fields (ADR-040): client spec

For the client owner (ChatGPT/Codex), from the 1770–1800 Shuttleworth playtest on sim 10e6c2b. Everything here is **read-only**:
new snapshot fields and pure query methods on `Simulation`. No new commands. Money is **farthings** (£1 = 960), quantities are the
good's **units** (lb, cwt, gross…), times are **ticks** (days; 7 a week, 28 a month, `Simulation.TicksPerYear` a year), shares are
**per mille**. Examples are real output: merchant start, seed 42, a spinning mill and weaving shed in Manchester, four Liverpool→Manchester
raw-cotton Send orders of 4,320 lb a month (two beyond the family's span), after 6 months (July 1770).

## What changed on main since 10e6c2b (sim side)
- #236 carriers' fees scale with market depth; #237 the two trading-house rivals are gone; #239 town plots v2; #240 construction
  bills (ADR-038, off by default; every bill/cost below already includes them when on).
- #238 (ADR-039): own works use local stock first; own-used output is no longer written off as unsold; "Sell output here" is now a
  default **sell** standing order (see `sell-orders-ui.md`). Part of the December 1790 gap (−£697 works vs +£226 firm) was the
  write-off of yarn the firm's own shed used.
- **Saves:** this change adds hashed state. Bump `SaveGame.RulesVersion` to **5**. Old saves replay, but their hash check fails.
- **Since then (all merged):** PR 243 (write-down counts delivered output only; a woman heading the firm practises) and ADR-041
  (plot kinds per method: steam spinning mills on town/wharf plots). Both change rules: bump `SaveGame.RulesVersion` to **6**.

## P1 — Works accounts

### `FirmSnapshot.Flows` — where the goods went (last closed month)
`IReadOnlyList<GoodFlowSnapshot>?`, player and other non-AI seats only (null for AI houses). One row per (city, good) slot that moved or
holds anything. All units except `Revenue`/`Cost` (farthings). **Pooled per firm × town × good, never per works.**

| field | meaning |
|---|---|
| Opening / Closing | held at month start / end: warehouse + on offer (in transit excluded) |
| Made | output delivered into this warehouse by the firm's works here (after losses) |
| Lost | memo: output the works made but did not deliver (agency loss, thin know-how) |
| Bought | bought at this market (works' auto-buy, buy orders, Send orders buying at origin, buy commands) |
| Arrived | landed here by the firm's own cargoes |
| Used / UsedOwn | used as inputs by the firm's works here / of which not bought that week (own supply) |
| Sold | sold here: paced fills, sell-now, unpaced sales, sales on arrival |
| Dispatched / AgentLoss | left on Send orders / of which an agent lost at departure |
| Revenue / Cost | farthings for Sold / Bought (Revenue is net of the dealer discount on sell-now) |
| Unexplained | `Closing − (Opening + Made + Bought + Arrived − Used − Sold − Dispatched)`; 0 except a firm's first month |

```json
{"City":"manchester","Good":"cotton_yarn","Opening":0,"Made":1800,"Lost":0,"Bought":200,"Arrived":0,"Used":2000,"UsedOwn":1800,
 "Sold":0,"Dispatched":0,"AgentLoss":0,"Closing":0,"Unexplained":0,"Revenue":0,"Cost":29680}
{"City":"manchester","Good":"raw_cotton","Opening":74180,"Made":0,"Bought":0,"Arrived":16888,"Used":2160,"UsedOwn":2160,
 "Sold":0,"Dispatched":0,"Closing":88908,"Unexplained":0,"Revenue":0,"Cost":0}
```
Screen idea: per works town, a "where it went" table: made → used by your works / sold here / sent away / still held.

### `WorksMonth` memo lines (in `BuildingSnapshot.RecentAccounts`)
`Sales − Inputs − Wages − Running = Profit` is unchanged. New **memos** (do not add them again):
- `Restart` (inside Wages): cost of restarting the idle works. `Expert` (inside Wages): hired expert's salary — now also in the works'
  `ProfitLastMonth` (it was missing before).
- `WriteDown` (already off Sales): unsold output written off at month end (honest books). `LostValue` (already off Sales): value of
  output lost to agents / know-how. Gross sales at quoted prices = `Sales + WriteDown + LostValue`.
- `OutputMade`, `OutputLost`: units. `NotInProfit` = `Profit − ProfitLastMonth` for that month (AI restarts; 0 for the player).
```json
{"Sales":257400,"Inputs":125280,"Wages":2852,"Running":42660,"Profit":86608,"Restart":0,"Expert":0,"WriteDown":0,"LostValue":0,
 "OutputMade":1800,"OutputLost":0,"NotInProfit":0}
```

### `WorksBridge` memos
Still exact: `LastMonthProfit = WorksProfit − UnsoldAndTrading − Carriage − Storage − Finance − Other`. New memos, each already inside a
line: `WriteDowns`, `LostOutput`, `Restarts`, `ExpertSalaries` (in WorksProfit); `WagesOutsideWorks` (route agents, unplaced experts:
inside Other); `NotInWorksProfit` (AI restarts). Example: `"Other":5760,"WagesOutsideWorks":5760` — Other is exactly the two agents' pay.

### Checked, no field needed
- **Expansion** (`expand_building`), **re-equipping** and **building** are Investment (below operating profit); never in works profit.
- **Resale** (`demolish_building`): the refund goes to cash with no ledger line (capital), not in either profit.
- **Collateral**: credit limits are secured on plant and stock (ADR-006/014); no cost line until interest, which is in Finance.
- **Unsold write-down after losses**: the write-down counts the works' *made* units, so output already lost is written off a second
  time. Fixed (Cem chose to merge it): the write-down now counts delivered units only.

## P1 — Standing orders

### `RouteSnapshot` (Send orders)
- `LastTry: RouteTrySnapshot` — the last weekly try. `Status`: `untried` (no weekly pass yet) · `disabled` · `idle` (tried, asked for
  nothing: free stock at or below the threshold, or no share of the monthly amount this week) · `sent` (all it asked) · `partial` ·
  `failed` (asked, sent nothing). `Blocker` (for partial: the first limit that cut it): `none`, `not-tried`, `disabled`,
  `nothing-to-send`, `no-stock`, `unreachable`, `closed-to-private-trade`, `no-carrier-space`, `no-cash`, `buy-cap-or-no-supply`,
  `firm-bankrupt`. `Tick`; `Requested`, `Sent` (left the warehouse), `AgentLoss`, `Delivered = Sent − AgentLoss` (the cargo; can still
  be lost at sea), `BoughtAtOrigin` (units); limits in units: `FreeStock` (free stock when tried), `CarrierSpace` (null = no weight
  limit), `CashAllows` (null = cash did not bind); `LastDepartTick` (null = never departed).
- `AgentLossPermille`: share an agent loses per departure (0 when the family runs it). **This is the 4,320 → 4,124 lb shipment:** 45‰
  of 4,320 = 194 lost, 4,126 landed (±2 lb by weekly rounding).
- `InTransit: [{Quantity, DepartTick, ArrivalTick}]` — this order's cargoes on the way (a loss at sea is not revealed before arrival).
- `LastArrival: {Tick, Quantity, LostAtSea}` — the last cargo to come in (Quantity 0 when lost).
```json
{"Id":7,"Managed":true,"AgentLossPermille":45,
 "LastTry":{"Tick":161,"Status":"sent","Blocker":"none","Requested":1080,"Sent":1080,"AgentLoss":49,"Delivered":1031,
            "BoughtAtOrigin":1080,"FreeStock":0,"CarrierSpace":8262787,"CashAllows":null,"LastDepartTick":161},
 "InTransit":[],"LastArrival":{"Tick":163,"Quantity":1031,"LostAtSea":false}}
{"Id":9,"From":"manchester","To":"liverpool","Good":"cotton_cloth",
 "LastTry":{"Status":"idle","Blocker":"nothing-to-send","Requested":0,"Sent":0,"FreeStock":2000,"LastDepartTick":null}}
```

### `OrderSnapshot` (keep / offer / buy / sell)
- `Blocker`: `none`, `not-tried`, `disabled`, `nothing-free`, `no-market`, `not-yet-traded`, `no-agency`, `price-limit` (buy: the mid would
  pass the cap; offer/sell: the price is under the floor), `market-empty`, `no-cash`, `already-stocked` (buy: holding ≥ amount),
  `all-held-back` (offer/sell: everything free is under the hold-back), `firm-bankrupt`.
- `Requested`: units it wanted last week. `OnOfferNow`: units of the good the firm has on offer here now. `FloorMet`: today's bid meets
  the floor (false = goods wait on offer, no fills).
```json
{"Id":2,"Good":"cotton_yarn","Kind":"sell","Holding":2000,"LastWeek":0,"Blocker":"nothing-free","Requested":0,"OnOfferNow":0,"FloorMet":true}
{"Id":10,"Good":"raw_cotton","Kind":"buy","Amount":500,"PriceLimit":1,"Blocker":"already-stocked","Requested":0}
```

### Idle cutlery order
No save reached me, so I could not replay it. With these fields the order will say why. Likely causes, in order: a **sell** order
holding everything back (`all-held-back`: the hold-back is 4 weeks of the firm's works' use in that town, and a cutlery workshop uses
none, so look for a Keep order or a Send order above it taking the stock first — sell orders always run last); a floor above the bid
(`FloorMet` false); a Send order with a threshold above stock (`idle`, `nothing-to-send`). If you can attach the save, I'll replay it.

### Market price versus all-in price (buy caps and floors)
- **Mid** = `MarketSnapshot.PriceFarthings`. **Ask** = what one more unit costs all-in (mid + half the bid-ask spread + broker's fee).
  **Bid** = what a unit sold earns (mid − the same wedge). The wedge is `WedgePermille` of the mid (46‰ for Liverpool cotton below).
- **Every price limit compares with the mid** the trade moves the market to: a buy cap of £x buys until the *mid* would pass £x, so the
  last units cost up to `AllInAtCap` = cap × (1 + wedge) each, all-in. A sell floor stops offers while the *bid* is under it (paced fills),
  or stops an unpaced sale when the *mid* would fall under it.
- **Decided (Cem, 2026-12-14): limits stay on the mid; the label changes.** Label a buy cap **"Buy while market price ≤ £x"**
  and show beside it "last units cost up to £y all-in" with y = `AllInAtCap` from `QuoteBuyOrder`. Label a floor
  **"Sell while market price ≥ £x"**. Never "pay at most" / "receive at least": both imply all-in, which the sim does not use.

### Read-only quotes (no state change; call any time)
- `sim.QuoteBuyOrder(city, good, qty, capFarthings = 0)` → `BuyQuote(Mid, Ask, Bid, Stock, UnitsWithinCap, Cost, AvgAllIn, MidAfter,
  AllInAtCap, WedgePermille)`.
  `{"Mid":57,"Ask":61,"Bid":55,"Stock":472551,"UnitsWithinCap":5000,"Cost":302499,"AvgAllIn":60,"MidAfter":58,"AllInAtCap":65,"WedgePermille":46}`
- `sim.QuotePacedSale(firm, city, good, qty, floorFarthings = 0)` (0 = the sell order's 70% floor, −1 = any price) →
  `PacedSaleQuote(Mid, Bid, Floor, FloorMet, WeeklyAbsorption, OthersOnOffer, AlreadyOnOffer, Waiting, WeeklyShare, WeeksToClear,
  WeeklyRevenue, SellNowRevenue)`. Assumes absorption, others' offers and the bid stay as now; `WeeksToClear` −1 = never at these terms.
  `{"Mid":47,"Bid":45,"Floor":33,"FloorMet":true,"WeeklyAbsorption":39939,"Waiting":500,"WeeklyShare":500,"WeeksToClear":1,"WeeklyRevenue":22500,"SellNowRevenue":18985}`
- `sim.QuoteDelivered(firm, from, to, good, qty, buyAtOrigin = false, maxBuyPrice = 0, insured = false, routeId = -1)` →
  `DeliveredQuote(Units, FromStock, Bought, BuyCost, OwnStockValue, Carriage, Insurance, AgentSalaryPerMonth, Managed, AgentLoss, Landed,
  DeliveredCostPerUnit, DestinationMid, LagDays, LossPermille, CarrierSpace, Blocker)`. Own stock is valued at the origin bid.
  `DeliveredCostPerUnit` excludes the agent's monthly salary (shown apart). `routeId` quotes an existing order (its own span status).
  `{"Units":4320,"Bought":4320,"BuyCost":261245,"Carriage":950,"AgentSalaryPerMonth":2880,"Managed":true,"AgentLoss":194,"Landed":4126,
    "DeliveredCostPerUnit":63,"DestinationMid":59,"LagDays":2,"LossPermille":0,"Blocker":null}`
  (Liverpool cotton landed in Manchester at 63 farthings a lb all-in against a Manchester mid of 59.)

## P2 — Family

### `FamilySnapshot`
- `HeirId`: heir presumptive (eldest present son of the head, any age), null if none.
- `Succession: [{PersonId, Name, Rank}]` (top 5): who heads the family if the head died today, the same ranking the January step uses.
  Rank `son` (adult son of the head) · `man` (other adult man) · `widow` · `adult` · `minor`. Empty = a cousin would inherit.
  Note the rules: a minor heir ranks **below** the widow until he is 18 (`HeadMinAge`), e.g. `[Mary (widow), Anne (minor), Thomas (minor)…]`
  with `HeirId` = Thomas.
- `NextJanuary`: the year of the coming January step.

### `PersonSnapshot` (members of the family)
- `LeavesInJanuary`: he leaves at the coming January as things stand (a younger son of `DepartAge`+ with no works to run, not head or
  heir, not a firm family's son-in-law). `LeavesYear`: the first January he would leave if nothing changes (null = never). Giving him a
  works to run (`appoint_manager`) clears it.
- `Learning: LearningSnapshot` (null for the dead and kin outside the family), arrays indexed like `KnowHowPermille`:
  `Practises` (industry ids practised at the coming January: works they run; the head: the works they attend to; adult sons: the main
  trade), `Learner` (will be taught: age TeachFromAge–TeachToAge and not at school), `TeacherPermille` (best know-how they learn from),
  `LastPractisedPermille` / `LastTaughtPermille` (gains) and `LastDecayedPermille` (loss, positive) at January `LastYear`.
```json
{"Name":"Thomas Ashworth","Age":14,"Role":"son","Learning":{"Practises":[],"Learner":true,"TeacherPermille":[0,0,0,0,715,0,0,0,730,0],
 "LastTaughtPermille":[0,0,0,0,75,0,0,0,90,0],"LastYear":1770},"LeavesInJanuary":false,"LeavesYear":null}
{"Name":"William Ashworth","Age":9,"Role":"son","LeavesYear":1791}
```
- Notices: a death now says "What they knew of textiles dies with them." only for trades where the dead knew more than every living
  adult of the family; otherwise just the death. The client needs no change for this.

### A woman heading the firm
Fixed: she practises the family's trades like any head (before, only a male head did, so her know-how decayed). `Learning.Practises`
shows it.

## P2 — Steam and sites

### `sim.SiteEligibility(firm, city, buildingType, method = null)` → `SiteEligibility`
`PlotKindsNeeded`; `Kinds: [{Kind, Fits, Open, Free, Upcoming}]` per plot kind in the town (Free = open, untaken and usable by this
house; Upcoming = growth plots not yet open); `FirstFreePlot`; `Bill` (farthings, with construction bills); `CanBuild`; `Blockers`
(codes in Build's order: `firm-bankrupt`, `no-resource`, `no-suitable-plot`, `no-free-plot`, `wrong-method`, `background-only`,
`not-yet-available`, `obsolete`, `no-cash`, `know-how`); `Reason` (first blocker in words).
```json
{"BuildingType":"spinning_mill","Method":"power_assisted_mule","PlotKindsNeeded":["riverside","town","wharf"],
 "Kinds":[{"Kind":"riverside","Fits":true,"Open":11,"Free":8,"Upcoming":9},{"Kind":"town","Fits":true,"Open":8,"Free":8,"Upcoming":13}],
 "FirstFreePlot":"riverside-4","Bill":2592000,"CanBuild":false,"Blockers":["not-yet-available","no-cash"],
 "Reason":"Steam mule mill is not available until 1790."}
```
**Plot kinds now depend on the method (ADR-041, Cem 2026-12-14).** A steam spinning mill (`power_assisted_mule`, and new mills with
`self_acting_mule` or `ring_spinning_frame`) may stand on riverside, town or wharf plots; a water-frame or hand-mule mill still needs
riverside. Always read `PlotKindsNeeded` and `Kinds[].Fits` for the method you are offering, never the building type's list: pass the
method the build screen will use (null = the default new method, which is what `BuildCommand` without a method builds). A works that
already stands keeps its plot when re-equipped. Build refusals name the method: "A spinning mill with water frames can't go on a town
plot; it needs a riverside plot."

### `sim.RetrofitEstimates(buildingId)` → `RetrofitEstimate[]`
Every method of the works' type except its current one, cheapest national unit cost first: `Method, Name, Kind, FromYear, CanFit, Code`
(`ok`, `needs-new-works`, `not-yet-available`, `other-lineage`, `no-cash`, `blocked`), `Reason, Cost, Bill` (farthings),
`LocalMonthlyGain` (full capacity at the works' own town prices and wages), `NationalMonthlyGain` (what AI houses use),
`PaybackMonths` (Bill / local gain, −1 = no gain), `UnitCostPerBatch`. Replaces the older `RetrofitOptions` for screens.
```json
{"Method":"power_assisted_mule","Kind":"rebuild","FromYear":1790,"CanFit":false,"Code":"needs-new-works","Cost":1296000,
 "LocalMonthlyGain":196147,"NationalMonthlyGain":199927,"PaybackMonths":7}
{"Method":"spinning_mule_hand","Kind":"retrofit","FromYear":1780,"Code":"not-yet-available","LocalMonthlyGain":-8269,"PaybackMonths":-1}
```

## Consistency
All new fields are deterministic state or pure functions of it; they are in the state hash, cloned, and reach the same values on
replay and in lockstep multiplayer (tested: clone, command-log replay, hash covers the new fields). AI-only 40-year runs (16 seeds)
are unchanged except for the hash.
