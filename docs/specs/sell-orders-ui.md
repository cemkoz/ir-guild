# Sell orders replace the works' "Sell output here" switch (ADR-038): client spec

The sim side is in. Cem asked to remove the auto-sell switch from the works and to make selling a standing order. Every new works now
gets a **"Sell surplus here"** order on its warehouse. The order holds back a month of your own works' use in that town and offers the
rest at 70% of today's price. Nothing in the client breaks if this spec waits, but the warehouse screen shows sell orders with the wrong
wording until it lands.

## Data and commands
- `OrderSnapshot.Kind == "sell"`. `Weeks` = weeks of own works' use held back (default 4). `Amount` = a fixed minimum held back
  (default 0). `PriceLimit` = floor in farthings (0 = "70% of today's price"). `Holding` = units held back now. `LastWeek` = offered last week.
- Create or edit: `new SetOrderCommand(tick, me, city, good, "sell", amount, Weeks: w, PriceLimit: floor, OrderId: id)`.
  Delete: `DeleteOrderCommand`. Sell orders **always run last**, whatever their `Priority`. `MoveOrderCommand` only orders them among themselves.
- `BuildingSnapshot.AutoSellOutputs` is now derived: true when an enabled sell order offers one of the works' outputs in its town.
- `SetBuildingAutomationCommand` still works. `autoSellOutputs` true adds the default order, and false removes the works' sell orders.
  Use it only for "Buy inputs here" from now on. Pass the current `b.AutoSellOutputs` unchanged so you don't touch the orders.

## Screens
1. **Works panel** (`WorksPanel.cs` ~l.312) and **works card** (`Main.cs` ~l.1059). Remove the "Sell output here" checkbox and keep
   "Buy inputs here". Under **Makes**, show the order where the sale text is now, e.g. "sold here by your standing order: keeps a month
   for your works, offers the rest at ≥ 70% of price". Make it a link that opens the order in the warehouse screen.
   With no sell order, show "kept in store" and an "Add a sell order" button. That button sends `SetOrderCommand(..., "sell", 0, Weeks: 4)`.
   Delete the "Until standing orders land" comment.
2. **Warehouse screen** (`WarehouseScreen.cs` l.162, l.300, l.353). Add the `"sell"` case. Sentence: "**Sell** [good] surplus here,
   after keeping {weeks} weeks of my works' use" plus ", no lower than £x" or ", at 70% of today's price or better". Last week: "offered N".
   List sell orders **below** every other order and route, with a thin rule and a caption: "Sold last, after the orders above".
   Hide ▲▼ across that rule.
3. **Order builder** (`OrderBuilder.cs` l.218). Add a verb **Sell surplus** with these fields: weeks of own use (0–12, default 4),
   minimum held back (units), floor (none = 70% of today's price, or a fixed price). Keep "Offer" for one-off thresholds.
   The curve preview works as it does for Offer.
4. **Ledger works page** (`LedgerWorks.cs` l.269). "Sold to" reads "{town} market (sell order)" or "your {town} warehouse".
5. **Info works** (`Info/InfoWorks.cs` l.227). Same wording as the works panel.
6. **Glossary**: add a "sell order" entry: "A standing order that sells what your warehouse holds beyond what your own works in the town
   need. Every new works gets one; edit it in the warehouse."
7. **Saves**: bump `SaveGame.RulesVersion` to **4** (PR 238 + ADR-038). Older saves replay sensibly, but their hash check will not match.

## Acceptance
- No "Sell output here" checkbox remains anywhere.
- A new mill shows a sell order on the Manchester warehouse, and its works panel links to it.
- Deleting the order makes the panel say "kept in store", with "Add a sell order".
- A mill feeding your own weaving shed next door: the warehouse shows "keeps 2,000 lb for my works".
- Headless shots: `--start merchant --demo --advance 2 --tab firm` (works panel) and `--warehouse manchester`.
