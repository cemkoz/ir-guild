# ADR-027: Standing orders, paced selling and warehouses

Status: accepted (2026-12-13). Cem approved the logistics mocks (/mnt/project-files/logistics/mock-*.png) and the design (logistics-design.md), with warehouse capacity and upkeep.
Reviews: engine thread (engine-review.md) and playtest thread (to be tuned together with ADR-025).

## Cem's asks
1. Complex standing orders. Example: "Manchester keeps all cotton yarn for local works; any surplus over 1,000 goes to Liverpool, to the market or to our warehouse."
2. Warehouses that matter.
3. Selling that is not instant. Goods offered for sale clear over days or weeks, at the pace of local demand.
4. **Simple stays simple** (18:08). Buying and selling locally is a one-click default. The trading layer is fiddlier, and it should earn more than the base option for players who learn it.

## Decision

### Two layers
- **Base layer (default, one click).** Each works keeps `AutoBuyInputs` ("Buy inputs here") and `AutoSellOutputs` ("Sell output here"), both on by default for every firm. Auto-sell now *offers* the output locally. The floor stays at today's 70% of the posted price (`Markets.AutoSellFloor`), and the goods sell at the market's pace. No orders are needed.
- **Trading layer (optional).** Standing orders on each warehouse: keep goods for works, send a surplus or a fixed amount, offer goods with your own floor, and buy up to a level. A firm that runs no orders plays exactly like the base layer.

### Warehouse state (per firm, per city × good)
- `Inventory`: on hand, free.
- `OnOffer`: offered at this town's market. Still owned until a fill.
- `OfferFloor`: the lowest price (farthings per unit) the firm will accept for its goods on offer here. 0 means any price.
- `WarehouseTonnes[city]`: capacity in tonnes. Every firm starts with `economy.warehouseBaseTonnes` in each town.

### Standing orders (`WarehouseOrder`, plus the existing `TradeRoute` acting as the Send order)
- **Kinds**
  - **Keep**: hold `Amount`, or `Weeks` × the firm's local works' weekly use. Keeps protect goods from every order below them.
  - **Offer**: put the free surplus over `Amount` on offer here, with floor `PriceLimit`.
  - **BuyUpTo**: buy to `Amount` on hand, no dearer than `PriceLimit` a unit.
- **Send** = `TradeRoute`, which gains two optional fields:
  - `Threshold`: −1 means a fixed `QuantityPerMonth`, as today. A value of 0 or more means "send the free surplus over Threshold", capped at `QuantityPerMonth` when that is positive.
  - `OfferFloor`: the floor for "put on offer on arrival" (`SellAtDestination`).
- **Order of evaluation.** Each firm's orders and routes share one `Priority` sequence. Each week, after production, the warehouse pass walks them in ascending priority. Each order sees only the *free* stock that earlier orders left. The works' implicit auto-sell offers come last, so a Keep order also protects a works' output from its own auto-sell.
- **Placement in the tick**
  - BuyUpTo runs in the Buildings slot, before production.
  - Keep, Send and Offer run in the Routes slot.
  - Fills run in the WeeklySales slot, after Households.
  - Arrivals only move cargo into `OnOffer`.

### Paced selling (fills)
- **Absorption.** For each market, A = θ × `OfftakeLastWeek[ix]`. Here θ = `economy.absorptionShare` (placeholder 0.75; playtest suggests 0.5–1.0). Offtake is one hashed counter of everything drawn from dealers' stock: households, firm purchases, carriers' loads and background industry inputs. It rolls weekly, and last week's value is used, so the result does not depend on system order. *Amended (PR 183):* A = θ × max(last week, `OfftakeAvg`), where `OfftakeAvg` is a weekly moving average (avg += (week − avg)/4, hashed). Without it, a week in which background works pause, such as weavers stopping when the cloth margin dips, set A to 0 for intermediate goods. Halden's yarn then piled up on offer. The probe was 8 seeds × 40 years, 4 AI houses, on main after PR 151: AI survival went from 25/32 to 26/32, and Halden's deaths from 4 to 2. The rest of Halden's losses are spinning margins (Manchester yarn stock grows to 4–7M), not pacing.
- **Eligibility.** Firms whose floor is at or below the current bid share A **pro rata** to their offers. Remainders go by largest remainder, in firm-index order. Each fill is capped so the sale does not push the price under that firm's floor. What one firm cannot take is not passed on to the others (one pass; simple and deterministic).
- **Price.** Each fill pays the usual ∫p dS bid over its slice (`Markets.Sell`).
- **Price sees the offers.** The posted price and all quotes read the stock as S + κ·Σ OnOffer, with κ = `economy.offerPriceWeight` (placeholder 1). Holding goods on offer is therefore no free option (engine review §1).
- **Sell now.** `SellCommand` stays an instant sale, from free stock and then from goods on offer. It now pays the bid less `economy.dealerDiscount` (placeholder 15%). This is the cash-now option.
- **Background flows.** Industries, endowments and background carriers still pour straight into `Stock`: they are the market.

### Warehouse upkeep and capacity
- **Upkeep.** Each month, a firm pays `warehouseUpkeepPerMonthFarthings` in every town where it holds goods (free or on offer) but has none of its own works: that is a warehouse. A works' yard is free: it holds a month of the works' inputs at capacity and a month of its output. Tonnes beyond the yards and over capacity pay `storagePerTonneMonthFarthings` (placeholder 3d a ton a month: about 2.5% of coal's value a month, negligible on yarn, so stockpiling bulk goods costs most). Both are booked as trade overhead in the Carriage line, like agency upkeep.
- **AI housekeeping.** AI houses put on offer, at any price, goods they hold where none of their works uses them and no route of theirs ships them (cargoes that could not leave, closed routes), so dead stock does not sit paying upkeep.
- **Calibration probe (Dec 2026, 8 seeds × 40 years, 8 houses).** AI houses alive: old rules 52/64; paced selling with no upkeep 58/64; with upkeep and storage at 4d/ton 45/64; at 3d with the yard exemption and housekeeping 53/64. Playtest should re-check with ADR-025's carry charge.
- **Expansion.** `ExpandWarehouseCommand` adds `warehouseExpandTonnes` for `warehouseExpandFarthings`, booked as investment. All values are `placeholder-phase0`.

### AI houses
They use the base layer and their routes, as today, so their goods are paced too (playtest: if only the player were paced, the houses' 55–70% shares would grow). When an AI house's spendable cash goes negative, it sells its goods on offer now, at the dealer discount, so production does not outrun cash.

### Saves and the contract
- **Commands.** New: `SetOrderCommand` (create or edit Keep, Offer or BuyUpTo), `DeleteOrderCommand`, `MoveOrderCommand`, `SetRouteOrderCommand` (threshold, floor, buy cap, enabled), `OfferCommand` / `WithdrawOfferCommand` (one-off), and `ExpandWarehouseCommand`.
- **Unchanged.** `CreateRouteCommand` gains optional fields with today's defaults.
- **Snapshot.** `FirmSnapshot` gains `OnOffer`, `Warehouses` and `Orders`. `RouteSnapshot` gains `Threshold`, `OfferFloor`, `Priority`, `Enabled` and `SentLastWeek`. `MarketSnapshot` gains `OnOfferTotal` and `AbsorptionPerWeek`. All changes are additive.
- **Saves.** Saves replay command logs, so `SaveGame.RulesVersion` goes to 2 and older saves are refused with a message. Multiplayer builds already have to match.

## Consequences
- The state hash changes. Revenue now lags production by the weeks goods spend on offer. The ADR-025 working-capital charge prices that lag, so the two are tuned together.
- Playtest re-scores hands-off runs: price-stability flags, the cotton and coal gap moments, sector ROA, integrated-versus-spot works ROA, and inventory days.
