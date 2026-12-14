# ADR-039: Selling is a standing order ("sell surplus here"), not a switch on the works

Status: accepted (2026-12-14). Cem: "get rid of the auto sell button on the factories and move it to the standing orders".
Amends ADR-027 (standing orders, paced selling). Supersedes Cem's 2026-12-13 rule that works have "Sell output here" on by default;
the default survives as an order rather than a switch. Follows PR 238 (own supply first).

## Problem
- Selling lived in two places: the works' `AutoSellOutputs` switch (a hidden base layer that ran after every order) and the
  warehouse's Offer orders. Players could not see or reorder the base layer, and it ignored the firm's other works in town
  until PR 238 patched in a hold-back.

## Decision
1. **New order kind `sell`** (`OrderKind.Sell`): on a warehouse (city, good) it holds back `max(amount, weeks × the firm's local
   works' weekly use)` and offers the rest at floor `priceLimit`, or at `priceLimit = 0` the auto-sell floor (70% of today's price,
   re-read weekly). Sell orders always run **after** every keep / offer / send item, so a route or keep set up later is not starved.
   Among themselves they run in priority order.
2. **Default.** Every new works (player, AI, starting works) gets a sell order for each output its firm does not already sell
   there: `weeks = 4` (a month of own use, the free yard), `amount = 0`, `priceLimit = 0`. One order per firm, town and good, however
   many works make it. Simple stays simple: a new player's mill still sells; the order is the one place to change it.
3. **The switch goes.** `Building.AutoSellOutputs` is removed from state and the hash. `BuildingSnapshot.AutoSellOutputs` stays,
   derived: an enabled sell order offers one of the works' outputs in its town. A works "sells locally" (AI run rule, ADR-027 pause
   rule, honest-books write-down) exactly when that is true.
4. **Compatibility.** `set_building_automation` keeps its shape. `autoSellOutputs` true adds the default sell orders where none
   sells, false removes the works' sell orders, unchanged leaves the player's orders alone. Old command logs therefore replay
   sensibly (not bit-identically: rules version bump). AI houses that ship a works' output away remove its sell orders.
5. Unpaced rules (θ = 0) sell the same surplus at once in `FirmSystems.WeeklySales`.

## Effect
- AI-only, 30 years, 6 seeds: identical survival (0/24 dead) and total net worth within 1% of PR 238. One seed moves (£115k → £119k).
- Tests: `SellOrderTests` (default order and hold-back, no order = stays in store, shim on/off, route set later still served,
  amount hold-back), `OwnSupplyTests`.

## Rejected
- Keeping the switch and showing it as a pseudo-order: two sources of truth again.
- No default order: a first-time player's output would pile up paying storage until they found the warehouse screen.
