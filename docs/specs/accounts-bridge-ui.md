# Firm accounts card: works-to-firm bridge, warehousing, capital below the line (ADR-034): client spec

Sim side merged. Owner: client team. Context: Cem saw works lines summing to +£47 and an operating loss of −£6 on the same card,
"Building −£1,500" listed among costs but left out of the total, and "carriage" with no routes.

**Data (additive)**
- `FirmSnapshot.Storage` (farthings): warehousing last month. It used to be inside `Carriage`, which is now freight and agency upkeep only.
- `FirmSnapshot.WorksBridge { WorksProfit, UnsoldAndTrading, Carriage, Storage, Finance, Other }`, exact:
  `LastMonthProfit = WorksProfit − UnsoldAndTrading − Carriage − Storage − Finance − Other`.

**1. Must: Storage line** (`Main.RefreshFirm`, `Ledger.cs` lines, `InfoHouses`). Add "Warehousing" after Carriage, cost-coloured.
Tooltip: "Upkeep of warehouses away from your works, and storage on goods held over your capacity. Sell, ship or enlarge to cut it."
Without this the listed costs no longer add up to operating profit.

**2. Must: capital below the line.** In the accounts table, remove "Building" from the cost lines. After "Operating profit", a rule,
then "Spent on building" (−£1,500) and "Cash flow after building" = `LastMonthProfit − Investment`. The headline "Costs" figure is
already `Sales − LastMonthProfit`; keep it.

**3. Must: the bridge.** Under the works list, replace "Last month +£47.31" with "Works, at quoted prices +£47.31", tooltip:
"Each works' output valued at the town's price when made, less its inputs, wages and running costs." In the accounts dropdown add
a block "From works to operating profit":
- Works, at quoted prices  +WorksProfit
- Sales away from the quoted price, and trading  −UnsoldAndTrading (works already write off unsold output, PR 209; if negative show
  "Earlier stock sold, and trading" +|x|)
- Carriage  −Carriage · Warehousing  −Storage · Finance and insurance  −Finance
- Other costs no works carries  −Other (hide when 0)
- Operating profit  (= `LastMonthProfit`)

**4. Should: show what is waiting unsold.** The Warehouses section says "Empty" while 152 t of ironstone sits on offer. List
`FirmSnapshot.OnOffer` there ("On offer at Newcastle: ironstone 152 t"), and on a works row whose output has more than a month's
make on offer, add soft-ink text "N t unsold on offer". `MarketSnapshot.AbsorptionPerWeek` gives "the market takes ~X t a week".

Check: `--start merchant --demo` with a Newcastle coal pit + ironstone mine; screenshot the firm card after 1 and 6 months. The
bridge lines must sum to the operating profit shown.

**5. Must: land rent and net worth (addendum).**
- Ledger and firm card: a "Land rent" line after Family, income-coloured, from `FirmSnapshot.Rent` (monthly now). Update the Family
  tooltip: drop "less land rent".
- The Family chart plots the raw `Family` value (positive = paid out) while the table shows it as a cost with its sign flipped, so
  rent showed +£60 in the table and −£60 on the chart. Plot it with the table's sign.
- Cem chose to keep land as a status asset and explain it (2026-12-14). On the Family tab's land block show: "Rent £X a year ·
  drawings on land about £Y a year" from `FamilySnapshot` LastLandRent and `FirmSnapshot.LandDrawingsPerYear`, with tooltip "Your
  household spends more as the house grows richer and grander; land counts in both. It pays 3% against the 0% cash earns."
- Net worth tooltip and hover: break it down with `NetWorthParts` (cash, stock, works, shares, land, less debts).
