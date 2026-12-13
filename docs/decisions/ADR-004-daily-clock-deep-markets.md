# ADR-004: Daily clock, deep markets, secular trends, integration wedge

Status: accepted (2026-12-12). Source: Cem's playtest notes. The game was too fast, prices were too volatile to judge investments, and vertical integration had no point.

## Decision
1. **Clock.** One tick is one day. A month is exactly 4 weeks (28 days) and a year is 336 days, so weekly production and monthly posting line up (`GameClock`).
   - Daily: commands and arrivals. (Household buying and firms' local sales were daily until 2026-12-13; see the amendment below.)
   - Weekly (first day of the week): hinterland output, background industry, firms' works, standing routes, carriers, then household buying and firms' local sales. Monthly data quantities are split into exact weekly or daily slices (`GameClock.Slice`), so monthly totals are unchanged.
   - Monthly (last day of the month): AI reviews, posted prices, accounts, bankruptcy.
   - Lags in months become months × 28 days. `Simulation.StepMonth()` advances to the next month.
2. **Deep markets.** `economy.marketDepthMultiplier` (8) scales every market's initial and target stock. Posted prices close only `priceAdjustmentPerMonth` (0.35) of the gap to the stock-implied price each month. Trades are still charged on the stock curve (the integral), so impact and the split-order guarantee are unchanged. In a 30-year seed-42 run, months with a move above 10% fell from 14.7% to 0–0.3%, and the 90th-percentile monthly move fell from 14.6% to about 2% (`playtest/tools/monthly_volatility.py`).
3. **Secular trends.** Goods carry `trends` (supply or demand). Each year an active trend grows its good's base supply (hinterland output and background industry of that output) or household demand at `mean + sd·z`. The z draw comes from the trend's own RNG stream, so the future is genuinely uncertain. Trends become public at `announcedYear`. Planned: information investments (newspapers, merchant houses, connections) give earlier or more precise signals of next year's draw. Values are `placeholder-phase1`, and Research calibrates them.
4. **Integration wedge.** Firms pay `marketFeeShare` (3%) on market purchases and sales, on top of the half-spread. It is folded into the ask and bid curves, so split orders still telescope. Inputs taken from the firm's own warehouse (its own works, or shipped in by its own routes) pay neither. Supply security comes for free: when a market runs short, auto-buying stops at +40% price impact, but own supply keeps flowing. Fees appear in the accounts (`FirmSnapshot.MarketFees`).

## Consequences
- Snapshots gain `Day`, `Trends[]` and `FirmSnapshot.MarketFees`. Command ticks are days.
- AI firms mostly trade on the market and pay the fee. Making the AI value integration is a follow-up.
- Cities' population growth is still a constant placeholder rate until the Gemini population series lands.


## Amendment (2026-12-13): weekly selling
Cem found treasuries and market stocks moving every day too busy. Household buying and firms' automatic local sales now run
once a week, after production, routes and carriers; each works sells its week's output in one sale (the price-impact floor
`AutoSellFloor` still applies). Monthly totals are unchanged (`GameClock.Slice` by week); the state hash changes.

## Amendment (2026-12-13): burn-in before 1 January 1770
Cem: opening prices should be equilibrium prices, not jump in the first month. `Simulation` now runs `BurnInMonths` (36) months
of the background economy only (Arrivals, Endowments, Industries, carriers' Trade, Households, Overhang, Prices; no firm systems,
no AI, no annual step, no politics/credit) inside the constructor, then sets the clock back to tick 0 (in-flight shipments keep
their remaining journey; events, Produced and diagnostics are cleared). It is part of the start state: deterministic, identical
on lockstep peers, before any command, so save files and the command log start after it. Mean absolute monthly price move in
month 1 (seed 42, all towns × goods): 0.88% → 0.64%; steady state ≈ 0.4–0.6%.
Follow-up (same day): 12 months left residual convergence (month-1/month-2 moves shared sign 72% vs ≈50% when settled; iron chain
drifted 20–60% in 1770), and 1770's annual draw (trend step, harvest shocks, population) landed on day 0, after the burn-in. Now
the burn-in first makes 1770's annual draw (Step skips it on tick 0, so it is still one draw per year) and runs 36 months
(constructor ≈ 65 ms). Five seeds: month-1 mean |Δ ln p| 0.32% vs 0.33–0.37% in months 2–12; sign persistence 46–59%, i.e.
noise and trend. January jumps from 1771 on are the year's harvest and trend news, by design. Test: BurnInTests.
Saves from earlier builds replay to a slightly different position (the load screen says so).

## Amendment (2026-12-13): no January jump
Trend rates and harvest (supply) shocks are still drawn once a year on 1 January in the same canonical order (RNG streams
unchanged), but nothing lands that day: `EconomySystems.Monthly` compounds each active trend and town population growth by a
twelfth on the first day of every month, and moves the supply shock from last year's harvest to this year's over August,
September and October (a third, a half, then the rest), when the harvest was known. The burn-in sets 1770's harvest at once.
State: `SupplyShockNext` (hashed). Test: `January_brings_no_jump_the_harvest_lands_in_the_autumn`.

