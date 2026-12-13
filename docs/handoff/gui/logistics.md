# Handoff: logistics GUI (warehouse, order builder, selling desk, logistics map, route planner)

**From:** the logistics thread (Claude). The sim side stays here (ADR-027, `src/IRGuild.Sim/Trade/Logistics*.cs`). The GUI now belongs to the new GUI owner.
**State:** all five screens are built to mocks Cem approved and are merged: PR 174 (sim and route planner footer) and PR 183 (four screens).

## Cem's rules for these screens
- **Simple stays simple.** Each works' "Buy inputs here" and "Sell output here" are ON by default, and local selling is paced automatically at a 70% floor. Orders, routes and floors are an optional layer for experienced players; they should earn more than the defaults, but never be required.
- **Selling is an active choice, and not instant.** Offered goods clear over days to weeks at the market's pace. "Sell now" is the escape hatch, at a 15% dealer discount.
- **Warehouses matter.** They have capacity (120 t base, +100 t per enlargement) and upkeep only where you have no works. Storage is charged per ton-month over capacity.
- **Mocks first.** Show Cem any screen or menu redesign mock and get his OK before building it.
- No "batches" in the UI. Use goods and units ("Made 400 yd of cloth"). Use bigger type with less text, rich hoverable links (`Rich.Label`: `[good:id]`, `[town:id]`), and a card that never scrolls sideways.

## Files (client)
| File | What |
|---|---|
| `client/scripts/RouteDialog.cs` | Route planner: a full sheet with a small map, per-good rows (price gap, delivered cost, transit, news age, capacity, profit a month), a YOUR WORKS plate, and a footer (To my warehouse / Put on offer + floor, buy-if-short cap, **Save as order ›**). Its static builders `PlanButton`, `MoneyBox`, `Check`, `Segment`/`SegStyle` and `Block` are reused by the screens below. |
| `client/scripts/Routes/RoutePlan.cs` | Pure helpers: `Leg` (modes, lag, carriage), `Run`/`Best` (a month's P&L), `OwnFlows(city)` (your works' monthly Made/Used per good), `Lines`. |
| `client/scripts/Logistics/WarehouseScreen.cs` | Town warehouse. Goods table (on hand, YOUR WORKS make/use, reserved, on offer, afloat, weeks of cover) and the standing orders as sentences. Each order has ▲▼ (MoveOrder), an on/off switch, × (delete) and click to edit. Also space/upkeep, +100 t and a last-week summary. |
| `client/scripts/Logistics/OrderBuilder.cs` | One sentence of picker slots: Keep / Send / Offer / Buy, the good, the amount, the town, on offer vs store, a floor and a buy cap. Right panel: a month at today's prices. Left: a week-by-week sell projection. |
| `client/scripts/Logistics/SellingDesk.cs` | Offers by good and town: on offer, market takes, your share, time to clear, a draggable floor slider (`FloorSlider`), Sell now. Also an "all goods" table and a week-by-week bar chart. |
| `client/scripts/Logistics/LogisticsMap.cs` | MapView plus a `FlowLayer` overlay. Routes are arrows sized by the month's volume; blocked routes are red dashed and paused ones faint. Click an arrow to open its order. The right column has NEEDS YOU cards (offers stuck under their floor, warehouses ≥85% full) and the month's totals. This/last month toggle. |
| `client/scripts/Logistics/Main.Logistics.cs` | `OpenSheet`, `OpenWarehouse`, `OpenSellingDesk`, `OpenOrderBuilder`, `OpenLogisticsMap`, plus the headless demo helpers. |
| `client/scripts/MapView.cs` | Hooks added for these screens: `FocusOn(towns)`, `ScreenPos(id)`, `ShowMyRoutes`, `ShowLegend`, `ShowPort`, `FitPlan`, `SetPlan`. |
| Entry points | Ledger › Warehouses folio (town warehouse, Selling desk, Logistics map). Ledger › Routes (Logistics map, New trade route). Town card "+ New trade route…". |

Mocks: `/mnt/project-files/logistics/mock-{warehouse,order,route,selling,map}.png`. Current screenshots: `screen-*.png` in the same folder.

## Sim contract (ADR-027; see `docs/decisions/ADR-027-*.md`, CONTRACT.md)
**Read from the snapshot**
- `FirmSnapshot.OnOffer` holds `OfferSnapshot(City, Good, Quantity, FloorFarthings)`.
- `FirmSnapshot.Warehouses` holds `WarehouseSnapshot(City, CapacityTonnes, TonnesHeld)`.
- `FirmSnapshot.Orders` holds `OrderSnapshot(Id, City, Good, Kind keep|offer|buy, Amount, Weeks, PriceLimit, Priority, Enabled, LastWeek, Holding)`.
- `RouteSnapshot` gains `Threshold` (−1 = fixed amount, otherwise surplus over N), `OfferFloor`, `MaxBuyPrice`, `Priority`, `Enabled`, `SentLastWeek`, `ShippedLastMonth` and `ShippedThisMonth`. A route *is* a Send order.
- `MarketSnapshot.OnOfferTotal`; `AbsorptionPerWeek` = θ × max(this week's offtake, its moving average). That is what the market takes from all sellers, shared pro rata among offers whose floor is met.
- `Simulation.QuoteSellNow(city, good, qty)` gives the sell-now cash, at the 15% discount.
- Economy constants: `WarehouseBaseTonnes`, `WarehouseExpandTonnes`/`Farthings`, `WarehouseUpkeepPerMonthFarthings`, `StoragePerTonneMonthFarthings`, `AbsorptionShare` (θ).

**Commands** (`src/IRGuild.Sim/Trade/LogisticsCommands.cs`)
- `SetOrderCommand(tick, firm, city, good, kind, amount, Weeks, PriceLimit, Enabled, OrderId)`. OrderId 0 creates a new order; an existing id edits it.
- `DeleteOrderCommand(tick, firm, id)` and `MoveOrderCommand(tick, firm, id, ±1)`. Moving renumbers priorities.
- `CreateRouteCommand(..., Threshold, OfferFloor, MaxBuyPrice)` and `SetRouteOrderCommand(tick, firm, routeId, qty, Threshold, OfferFloor, MaxBuyPrice, Enabled)`. Routes are deleted with `DeleteRouteCommand`.
- `OfferCommand(tick, firm, city, good, qty, floor)` and `WithdrawOfferCommand(...)`. To change a floor, withdraw and re-offer.
- `SellCommand` = sell now. `ExpandWarehouseCommand(tick, firm, city)`.

**Rules the UI must explain**
- Each week, orders run top to bottom by Priority across keep, send, offer and buy; each sees only what the ones above left. Buy orders run first, at the week start.
- Your works' own "sell output here" offers whatever is still free after orders, and resets that offer's floor to 70% of price every week.
- Order ids and route ids are separate series. When editing a route, pass kind `"send"` (see `OrderBuilder._editKind`).

## Known gaps / next steps
1. **Floors get reset.** Works' auto-sell resets the player's floor in a town where a works sells the same good. The selling desk tooltip warns about this. This is a sim fix (mine): keep the player's floor if it is higher. Tell me if you hit it.
2. **No glossary terms yet** for warehouse, on offer, standing order or dealer discount (`@term:` keys belong to the Compendium GlossaryPage). Use plain tooltips until they exist.
3. **Deviations from the mocks:**
   - ▲▼ buttons instead of drag-to-reorder.
   - The builder's chart is a projection at today's pace, not a backtest of last month.
   - The stuck card says "Take it off offer" instead of "Bring it home": there is no one-step "ship back" command, though a Send order can do it.
4. **Logistics map:** labels can still crowd when several routes share a corridor; collision avoidance only steps labels outward. Keep/Offer/Buy orders are not drawn, only routes, and offers appear as town marks.
5. **Number entry:** `MoneyBox` spinboxes are clunky for big quantities; consider typed entry with unit hints.

## How to see it headless
Build from inside `client/` (.NET 10; Godot 4.8 mono). Then:
```
xvfb-run -a -s "-screen 0 1920x1080x24" godot --audio-driver Dummy --resolution 1920x1080 --path client -- \
  --start gentry --advance 2 --demo-orders birmingham --demo-offer cotton_cloth:manchester,liverpool \
  --logistics this|last  |  --warehouse birmingham  |  --order birmingham[:keep|send|offer|buy|<id>]  |  --selling cotton_cloth|all  |  --route from:to:good \
  --screenshot /tmp/x.png
```
Always pass a value to these flags; a bare flag swallows the next one. Check the layout at 1600×900 as well, and at the 1280×720 minimum.
