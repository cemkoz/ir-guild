# Hide goods that are not in play: client spec

Cem (2026-12-14): "goods not available or produced should not show up in the relevant screens to reduce clutter". The catalogue is
growing from 20 to ~44 goods (goods-catalogue proposal, waves 1–2), so every goods list must filter. Sim side is merged with this spec.

**Data** (read-only; no commands)
- `MarketSnapshot.Status` (enum `GoodStatus`): `Closed` (the town has no market for it), `NotYet` (before the good's year),
  `Dormant` (introduced, but no stock, nothing on offer and nobody makes it in this town), `Active`.
- `WorldSnapshot.Goods[]` (`GoodSnapshot`: `Id, Name, Category, Unit, FromYear, Tradable, Status`), in data order. National status:
  `NotYet` before `FromYear`; `Active` if any town's market is `Active` or any firm holds it; else `Dormant`.
- `FirmSnapshot.GoodsInPlay`: ids of goods the house deals in (held, on offer, made or used by its works, carried on its routes,
  named in its orders), ordinal order.

**Rule for every goods list** (market board, price current, commodity picker, route and order builders, warehouse, selling desk,
town Industry card, newspaper price tables)
1. Show a good when its status in that context is `Active`, or it is in the player's `GoodsInPlay`.
2. Never show `Closed` or `NotYet` in market or price lists.
3. `Dormant` goods hide behind a small "show all goods (N more)" toggle at the foot of the list, off by default, remembered per
   screen for the session.
4. Build list: works types whose outputs are all `NotYet` are hidden, except those whose good opens within 10 years, which show
   greyed with "from 18xx" (use `GoodSnapshot.FromYear`; for methods use `TechnologySnapshot.FromYear`).
5. A good the player deals in but which is `Dormant` here (e.g. stock held where no market trades it) shows with a muted "no trade
   here" tag rather than a price.

**Grouping** (needed once the catalogue passes ~25 goods): group rows by `GoodSnapshot.Category` with collapsible headers, in this
order: food & drink, textiles, raw materials, metals, chemicals, building materials, consumer goods, engineering, colonial goods. The
current categories are food, raw_material, intermediate, consumer, capital; the goods-catalogue wave 1 data will add the sector
categories, so key the header labels by category id with a fallback of the raw id.

**Acceptance**
- 1770 merchant start, London market board: 10 goods shown (today 20 rows incl. closed and not-yet ones). 1900: 17.
- A good appears on the board the first month its market opens (e.g. petroleum in 1862) without a restart.
- Owning a works keeps its inputs and outputs visible in every list even when dormant.
- Screenshot pair (before/after) of the market board and build list at 1771 and 1900 in the PR.
