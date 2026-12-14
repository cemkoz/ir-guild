# ADR-034: Works profit reconciles with the firm's accounts; warehousing is its own line

Status: accepted (2026-12-14).

## Context
Cem's Newcastle firm (coal pit + ironstone mine, first month): the works lines summed to +£47.31 while "Accounts, last month"
showed an operating loss of −£6.44. He also paid "carriage" with no routes.

- A works' profit (`ProfitLastMonth`) is value added at the town's quoted (middle) price **as output is made**: output − inputs −
  running − wages. The firm's accounts are cash: they count a sale only when the market takes the goods. The mine makes 240 t of
  ironstone a month; Newcastle takes under 100 t, so the rest waits on offer. The works credited it at £0.26/t; the till got nothing.
  Gap that month: £52.82 = output not sold, or sold under the quoted price.
- Storage over the works' yard/warehouse capacity (ADR-027, 12 farthings per tonne-month) and the upkeep of warehouses away from
  works were booked as Carriage. The ore pile cost ~£20 a month in "carriage" after a year.
- Separate bug: the restart charge (taking hands back on, ADR-025/029) was booked in a works' account lines but left out of its
  headline `ProfitLastMonth`.

## Decision
- Keep the works figure on the quoted-price basis. It answers "does a batch pay at today's price", which is what the run rule and the
  staffing hint need. Valuing at realised prices would need FIFO attribution of shared stock to works; not worth it.
- Add an exact bridge to the snapshot, `FirmSnapshot.WorksBridge`:
  `LastMonthProfit = WorksProfit − UnsoldAndTrading − Carriage − Storage − Finance − Other`.
  Computed from existing hashed state (works account rings and the firm ledger), so no new state.
- New ledger line `Firm.StorageThisMonth` / `Ledger.Storage` / `FirmSnapshot.Storage` (hashed): warehouse upkeep and storage over
  capacity. Agency upkeep stays in Carriage. Operating profit is unchanged (storage was already in it, as carriage).
- The player's restart charge (`set_staffing` from 0) now reduces `ProfitThisMonth`, so a player works' `ProfitLastMonth ==
  RecentAccounts[^1].Profit`. AI houses' automatic restart is left as it was: charging it to `ProfitTrend` makes them close
  more works and moved the town-growth test (Manchester +2,090 people over control instead of >3,000). That is a balance change
  and needs Cem's call; until then the AI's restart shows in the bridge's `Other`.
- Capital outlay (`Investment`, "Building") is not a cost of the month. It belongs below operating profit, as the Ledger already
  says. The firm card must show it there (client spec `docs/specs/accounts-bridge-ui.md`).

## Consequences
- No behaviour change for AI houses or markets. A player works' `ProfitTrend` now includes its restart charge (display only).
- Until the client shows `Storage`, its firm card lists costs that no longer add to operating profit. The spec puts that first.
- Running costs were checked and not changed: the coal pit alone earns £14–28 a month on £1,000 (17–33% a year). The loss is a
  demand problem: ironstone at Newcastle has no furnace to feed (its price falls from £0.29 to £0.08 a ton in a year of glut).

## Addendum (2026-12-14): honest books
PR 209 (`economy.worksProfitOnSales`) writes off the unsold share of a locally selling works' output at month end, as negative works
Sales. The bridge needs no change: `WorksProfit` is now net of the write-off, and `UnsoldAndTrading` shrinks to selling away from the
quoted price, stock sold from earlier months, and trading. In the Newcastle case month 1 reads works −£4.63, gap −£2.29, operating
profit −£2.41 (was works +£42.30, gap £52.82).

## Addendum (2026-12-14): net worth and land rent
- `FirmSnapshot.NetWorth` left out land, canal/railway shares and debts (the client tooltip already said "less debt"). It is now
  Cash + Stock + Plant + Shares + Land − Debts (bills, mortgages, partners' capital; an overdraft is negative cash), matching
  `CreditSystem.NetWorth`. `FirmSnapshot.NetWorthParts` gives the parts. The country house is not counted (sunk, illiquid).
  Snapshot only: no sim behaviour changes, but bot reports, house probes and dynasty benchmarks that read NetWorth will shift
  (land-buying AI houses up, borrowers down).
- Land rent was paid once a year in January inside Family, so the Family line jumped. It is now paid monthly (a twelfth of the
  year's rent) on its own line: `Firm.RentThisMonth` / `Ledger.Rent` / `FirmSnapshot.Rent` (hashed), below operating profit.
  Cash timing changes slightly (rent arrives earlier on average); the yield is unchanged at 3% × trait.
- Cem decided (2026-12-14): keep it, explain it on screen (`FirmSnapshot.LandDrawingsPerYear`). Land never pays for itself in the family accounts, because drawings are (base + 2% × wealth) × (1 + σ) and land
  counts in wealth and raises σ. A marginal £ of land earns 3% rent and adds 2–4% to drawings.
