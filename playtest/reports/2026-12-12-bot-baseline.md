# Playtest report 2026-12-12: first bot baseline on the Phase 1 sim

Sim: engine branch `claude/project-thread-8wjkjx` @ 824125c (exact-integral pricing, 6% spread, liquidation
net worth, external firms). Data: all `placeholder-phase0`. Harness: `playtest/` @ this PR.
Scoring: net worth = liquidation value; bankruptcy = game over = CAGR −100%. Start: merchant (£2,500) unless noted.

## Metrics (headline)

| metric | value | n |
|---|---|---|
| Best strategy, solo, 50y (balanced:utility) | median CAGR 10.6% (IQR 10.2–10.9%), 0% bankrupt | 200 seeds |
| Pure trader, solo, 50y | 10.1%, 0% bankrupt, max drawdown 7% | 200 |
| Industrialist (builds only), solo | 8.1%, 6.5% bankrupt, max drawdown 46% | 200 |
| Vertical integrator, solo | 3.7%, 23% bankrupt | 200 |
| Greedy (5% hurdle, 5% reserve), solo | 70% bankrupt; median peak net worth before failure £115k (46× start) | 200 |
| Built-in AI rivals (AI-only baseline) | 5.1% CAGR, 0% bankrupt | 800 firms |
| EGTA equilibrium (8 strategies, pairwise, 40y) | **100% trader:utility** (strict Nash) | 36 pairs × 50 seeds |
| League (8 bots in one world) | trader first in mean rank 1.31 of 8 | 100 |
| Runaway (>100× start in 50y), best 3 bots | 90–97% of seeds; balanced is 16× by year 10, 57× by 25, 151× by 50 | 200 |
| Markets flagged (CV > 0.5 or clamp), AI only | 1.4 of 31 per world on average (Phase 0: 9 of 45, seed 42) | 200 |
| Markets flagged with 8 bot firms (league) | 4.6 of 31 | 100 |
| Split-order pump probe | −17% CAGR (fixed, now a regression test) | 200 |
| Rollout planner vs utility, same persona (30y) | 17.1% vs 15.3%; rollout wins 24 of 24 seeds | 24 |
| Gentry start: passive (estate runs itself) / trader | 2.8% / 12.1% | 100 |

## Ranked issues (severity × frequency)

1. **Balance, high, 100% of worlds: pure trade is the dominant strategy, and industry is dominated.**
   In the pairwise meta-game, replicator dynamics put all the mass on `trader:utility`, a firm that never
   builds. Industry-only bots earn 2–7 points less, with 6–23× the drawdown and 6–23% bankruptcy. For an
   Industrial Revolution game the incentive is backwards.
   - Mechanism: the best trade route earns 670% a year on working capital at year 10, 1,190% at year 25
     and 1,410% at year 40 (median over 20 AI-only worlds, `economics` probe). Builds earn 1–54%.
   - 47 of 60 best routes are raw cotton Liverpool → Manchester. AI-only median price ratio is
     0.19–0.63 in Liverpool against 0.81–1.46 in Manchester, a 2–4× wedge on a canal costing 0.1 f/lb.
   - The wedge is not a background-carrier tuning issue. Sweeping `traderShareOfStockPerMonth` over
     {0.5, 1, 2} × `minArbitrageMargin` over {0.05, 0.02} moves trader CAGR by at most 0.6 points (10.0–10.6%).
     At share 2.0 it also triples flagged markets (1.3 → 4.5). Hypothesis for the engine: AI import
     houses sell their raw cotton into Liverpool locally, and some background-trade path fails to clear
     the gap. Either `backgroundCostMultiplier`, or how background trade sizes against a stock far above
     target, deserves a look.
   - Remedies to test once the wedge is understood: (a) make background carriers clear direct-link gaps
     above carriage plus a few percent; (b) give AI firms trade routes, since they never trade today;
     (c) route capacity or a per-route fixed cost (a warehouse or agent), so trade cannot scale with no
     limit at near-zero capital.

2. **Balance, high, ~95% of worlds: snowballing with no tension.** The best bots grow 16× in 10 years and
   about 150× in 50, with 2–8% max drawdown, while AI rivals grow 5% a year. Once the trade wedge is fixed
   this may fall away. If not, look for diminishing returns: management span, wages that rise with firm
   size, or competition for the same routes.

3. **Design, medium, 70% of greedy runs: firms die of illiquidity, not insolvency.** Greedy firms go
   bankrupt at a median peak net worth of £115k with cash below zero. No credit exists, so six months
   overdrawn ends the game whatever the balance sheet says. Historically, bills of exchange, country
   banks and partnership capital carried exactly this gap. Options for Cem and the Lead: a credit line
   secured on plant and stock at an interest rate; automatic forced sales before bankruptcy; or keep it
   harsh as a difficulty lever. This is a design decision, not a bug.

4. **Balance, low: market stability.** The Phase 0 issue (9 of 45 markets) is largely resolved: 1.4 of 31
   are flagged on average in AI-only worlds. Remaining: Birmingham cutlery (flagged in 76% of seeds,
   price 0.16–1.48× ref) and Liverpool cutlery (46%). Many active firms do destabilise markets: 4.6
   flagged in the 8-bot league against 1.5 with one bot.

5. **Bot, open: the integrator underperforms its own estimate by about 20×.** Chains are estimated at
   60–80% a year but realise 3.7% with 23% bankruptcy. I fixed one bot bug in this cycle: upgraded works
   overflowed their in-house routes. My suspicion is that more of the gap is on the bot side (planning
   with one month of quotes, upstream works with auto-sell off running regardless of margin). The next
   step is per-works realised P&L accounting before blaming the game.

6. **Bug, fixed:** order-splitting money pump (+3–4% risk-free per round trip). Fixed by the engine in
   9cdbea4; `exploit_split_pump` now loses 17% a year and is a unit test.

## Proposed tuning diffs
None to `data/game` yet. The sweep shows the carrier parameters are not the lever for issue 1, and changing
them would only destabilise markets. The next diff should follow the engine's look at the raw-cotton wedge.

## Decision-model benchmark (tier comparison)
| policy | CAGR (30y, solo) | note |
|---|---|---|
| utility (tier 1) | 15.3% | ~10 ms per game-year |
| rollout K=6, H=24 (tier 2) | 17.1% (wins 24/24 paired) | ~0.3 s per game-year; forks see seeded shocks, so this is an upper bound on foresight |
| external stub + rollouts (tier 3 plumbing) | 13.2% (8 seeds) | JSON-lines protocol works end to end; LLM or Jev plug in here |
| random | 0.6% | control |

## Method
Commands: `irguild-playtest batch --modes solo|pairs|league`, `economics`, `trace`; `playtest/tools/report.py`.
Solo: 200 seeds × 50y (merchant), 100 × 50y (gentry). Pairs: 8 strategies, 36 pairings × 50 seeds × 40y.
League: 100 × 50y. Sweep: 6 configs × 4 lineups × 40 seeds × 50y. Seats act in rotating order each tick.
Caveats: bots plan with current quotes (no forecast); personas are hand-set (CMA-ES search over θ is next);
all data are placeholders, so magnitudes matter less than orderings.

## Appendix: generated tables

### main

Worlds: 3900; seeds per lineup: 50; years: [40, 50]; start: ['merchant']

## 1. Solo: each bot alone in the player seat vs the 4 built-in AI rivals

| agent | n | median CAGR | IQR | P(bankrupt) | P(runaway >100x) | median max drawdown | beats median AI rival |
|---|---|---|---|---|---|---|---|
| balanced:utility | 200 | 10.6% | 10.2% to 10.9% | 0.0% | 94.5% | 7.8% | 100.0% |
| cautious:utility | 200 | 10.5% | 10.2% to 10.8% | 0.0% | 96.5% | 2.2% | 100.0% |
| trader:utility | 200 | 10.1% | 9.9% to 10.3% | 0.0% | 89.5% | 7.2% | 100.0% |
| industrialist:utility | 200 | 8.1% | 6.7% to 9.1% | 6.5% | 8.5% | 46.3% | 89.0% |
| integrator:utility | 200 | 2.5% | 0.6% to 4.3% | 23.0% | 1.0% | 38.3% | 28.0% |
| balanced:random | 200 | 0.6% | -3.9% to 2.7% | 3.5% | 0.0% | 83.5% | 7.0% |
| passive | 200 | 0.0% | 0.0% to 0.0% | 0.0% | 0.0% | 0.0% | 0.0% |
| exploit_split_pump | 200 | -17.1% | -17.3% to -17.0% | 0.0% | 0.0% | 100.0% | 0.0% |
| greedy:utility | 200 | -100.0% | -100.0% to 9.8% | 70.0% | 26.0% | 48.8% | 30.0% |

Paired win rate (row beats column on the same seed):

| | balanced:random | balanced:utility | cautious:utility | exploit_split_pump | greedy:utility | industrialist:utility | integrator:utility | passive | trader:utility |
|---|---|---|---|---|---|---|---|---|---|
| balanced:random |  | 0.0% | 0.0% | 96.5% | 66.5% | 6.5% | 35.5% | 53.5% | 0.0% |
| balanced:utility | 100.0% |  | 47.5% | 100.0% | 90.5% | 97.5% | 100.0% | 100.0% | 75.0% |
| cautious:utility | 100.0% | 52.0% |  | 100.0% | 91.5% | 98.0% | 100.0% | 100.0% | 78.5% |
| exploit_split_pump | 3.5% | 0.0% | 0.0% |  | 70.0% | 6.5% | 23.0% | 0.0% | 0.0% |
| greedy:utility | 30.0% | 9.0% | 8.5% | 30.0% |  | 28.5% | 30.0% | 30.0% | 17.5% |
| industrialist:utility | 93.5% | 2.5% | 2.0% | 93.5% | 66.5% |  | 88.5% | 93.5% | 4.5% |
| integrator:utility | 63.5% | 0.0% | 0.0% | 77.0% | 52.5% | 10.0% |  | 77.0% | 0.0% |
| passive | 46.5% | 0.0% | 0.0% | 100.0% | 70.0% | 6.5% | 23.0% |  | 0.0% |
| trader:utility | 100.0% | 24.5% | 21.5% | 100.0% | 82.5% | 95.5% | 100.0% | 100.0% |  |

Strategies beating every other on ≥75% of seeds: none

## 2. Built-in AI rivals

| scenario | n firms | median CAGR | P(bankrupt) | P(runaway) |
|---|---|---|---|---|
| baseline | 800 | 5.1% | 0.0% | 7.9% |
| league | 400 | 1.1% | 0.0% | 1.2% |
| pair | 7200 | 3.3% | 0.0% | 3.1% |
| solo | 7200 | 3.8% | 0.0% | 7.1% |

## 3. Pairwise meta-game (EGTA)

Payoff = mean CAGR (bankrupt = -100%) of row when facing column:

| | balanced:random | balanced:utility | cautious:utility | greedy:utility | industrialist:utility | integrator:utility | passive | trader:utility |
|---|---|---|---|---|---|---|---|---|
| balanced:random | -1.3% | -1.2% | -0.9% | -0.5% | -0.5% | 0.0% | -6.7% | -5.0% |
| balanced:utility | 12.4% | 8.2% | 8.5% | 9.1% | 12.3% | 12.5% | 12.3% | 8.4% |
| cautious:utility | 12.4% | 7.5% | 8.0% | 8.9% | 12.3% | 12.3% | 12.3% | 8.3% |
| greedy:utility | -46.3% | -42.6% | -44.6% | -41.5% | -62.0% | -48.6% | -64.2% | -30.4% |
| industrialist:utility | 4.1% | -10.6% | -12.6% | -8.2% | -5.0% | 2.9% | 8.7% | 1.0% |
| integrator:utility | -20.4% | -17.3% | -15.4% | -7.0% | -19.0% | -22.7% | -28.5% | -25.1% |
| passive | 0.0% | 0.0% | 0.0% | 0.0% | 0.0% | 0.0% | 0.0% | 0.0% |
| trader:utility | 11.9% | 10.6% | 10.6% | 10.4% | 11.9% | 11.9% | 11.9% | 8.8% |

Replicator-dynamics equilibrium mix: trader:utility 100.0%

Dominant strategy (>90% mass): trader:utility

## 4. League: all bots in one world

| agent | median CAGR | P(bankrupt) | mean rank |
|---|---|---|---|
| trader:utility | 8.4% | 0.0% | 1.31 |
| industrialist:utility | 5.1% | 22.0% | 3.68 |
| balanced:utility | 3.6% | 0.0% | 3.88 |
| cautious:utility | 2.9% | 0.0% | 4.42 |
| greedy:utility | 3.2% | 49.0% | 4.62 |
| integrator:utility | 1.5% | 23.0% | 5.61 |
| balanced:random | -0.4% | 0.0% | 6.14 |
| passive | 0.0% | 0.0% | 6.35 |

## 5. Market stability (flag: CV of annual price/reference > 0.5, or touched the clamp)

| scenario | worlds | markets | mean flagged | max flagged |
|---|---|---|---|---|
| baseline | 200 | 31 | 1.4 | 3 |
| league | 100 | 31 | 4.6 | 7 |
| pair | 1800 | 31 | 1.8 | 7 |
| solo | 1800 | 31 | 1.5 | 5 |

Baseline (AI only) markets flagged in >25% of seeds:

| city | good | P(flag) | median CV | median min | median max |
|---|---|---|---|---|---|
| birmingham | cutlery | 76.0% | 0.63 | 0.16 | 1.48 |
| liverpool | cutlery | 46.5% | 0.48 | 0.38 | 2.39 |

### gentry

Worlds: 900; seeds per lineup: 100; years: [50]; start: ['gentry']

## 1. Solo: each bot alone in the player seat vs the 4 built-in AI rivals

| agent | n | median CAGR | IQR | P(bankrupt) | P(runaway >100x) | median max drawdown | beats median AI rival |
|---|---|---|---|---|---|---|---|
| trader:utility | 100 | 12.1% | 11.9% to 12.4% | 0.0% | 100.0% | 10.0% | 100.0% |
| balanced:utility | 100 | 11.3% | 10.7% to 11.9% | 1.0% | 96.0% | 9.2% | 99.0% |
| cautious:utility | 100 | 11.0% | 10.6% to 11.6% | 0.0% | 94.0% | 4.8% | 100.0% |
| industrialist:utility | 100 | 7.6% | 6.7% to 9.0% | 2.0% | 10.0% | 5.6% | 97.0% |
| balanced:random | 100 | 4.2% | 3.0% to 5.4% | 1.0% | 0.0% | 41.3% | 41.0% |
| passive | 100 | 2.8% | 2.4% to 3.1% | 0.0% | 0.0% | 7.1% | 14.0% |
| integrator:utility | 100 | 2.7% | 1.9% to 3.4% | 0.0% | 0.0% | 36.7% | 14.0% |
| greedy:utility | 100 | -100.0% | -100.0% to -100.0% | 84.0% | 14.0% | 84.6% | 16.0% |

Paired win rate (row beats column on the same seed):

| | balanced:random | balanced:utility | cautious:utility | greedy:utility | industrialist:utility | integrator:utility | passive | trader:utility |
|---|---|---|---|---|---|---|---|---|
| balanced:random |  | 1.0% | 0.0% | 84.0% | 5.0% | 79.0% | 77.0% | 0.0% |
| balanced:utility | 99.0% |  | 62.0% | 91.0% | 99.0% | 99.0% | 99.0% | 15.0% |
| cautious:utility | 100.0% | 37.0% |  | 93.0% | 99.0% | 100.0% | 100.0% | 10.0% |
| greedy:utility | 16.0% | 8.0% | 7.0% |  | 15.0% | 16.0% | 16.0% | 1.0% |
| industrialist:utility | 95.0% | 1.0% | 1.0% | 83.0% |  | 98.0% | 98.0% | 0.0% |
| integrator:utility | 21.0% | 1.0% | 0.0% | 84.0% | 2.0% |  | 49.0% | 0.0% |
| passive | 23.0% | 1.0% | 0.0% | 84.0% | 2.0% | 51.0% |  | 0.0% |
| trader:utility | 100.0% | 85.0% | 90.0% | 99.0% | 100.0% | 100.0% | 100.0% |  |

Strategies beating every other on ≥75% of seeds: ['trader:utility']

## 2. Built-in AI rivals

| scenario | n firms | median CAGR | P(bankrupt) | P(runaway) |
|---|---|---|---|---|
| baseline | 400 | 5.1% | 0.0% | 6.5% |
| solo | 3200 | 4.0% | 0.0% | 7.2% |

## 5. Market stability (flag: CV of annual price/reference > 0.5, or touched the clamp)

| scenario | worlds | markets | mean flagged | max flagged |
|---|---|---|---|---|
| baseline | 100 | 31 | 1.4 | 3 |
| solo | 800 | 31 | 1.4 | 5 |

Baseline (AI only) markets flagged in >25% of seeds:

| city | good | P(flag) | median CV | median min | median max |
|---|---|---|---|---|---|
| birmingham | cutlery | 75.0% | 0.64 | 0.16 | 1.49 |
| liverpool | cutlery | 45.0% | 0.48 | 0.34 | 2.47 |

### rollout

Worlds: 96; seeds per lineup: 24; years: [30]; start: ['merchant']

## 1. Solo: each bot alone in the player seat vs the 4 built-in AI rivals

| agent | n | median CAGR | IQR | P(bankrupt) | P(runaway >100x) | median max drawdown | beats median AI rival |
|---|---|---|---|---|---|---|---|
| balanced:rollout | 24 | 17.1% | 16.7% to 17.4% | 0.0% | 79.2% | 0.0% | 100.0% |
| cautious:rollout | 24 | 16.4% | 15.1% to 17.0% | 0.0% | 50.0% | 13.3% | 100.0% |
| trader:rollout | 24 | 15.7% | 15.4% to 15.9% | 0.0% | 0.0% | 0.0% | 100.0% |
| balanced:utility | 24 | 15.3% | 14.8% to 15.5% | 0.0% | 0.0% | 8.4% | 100.0% |

Paired win rate (row beats column on the same seed):

| | balanced:rollout | balanced:utility | cautious:rollout | trader:rollout |
|---|---|---|---|---|
| balanced:rollout |  | 100.0% | 79.2% | 100.0% |
| balanced:utility | 0.0% |  | 20.8% | 16.7% |
| cautious:rollout | 20.8% | 79.2% |  | 66.7% |
| trader:rollout | 0.0% | 83.3% | 33.3% |  |

Strategies beating every other on ≥75% of seeds: ['balanced:rollout']

## 2. Built-in AI rivals

| scenario | n firms | median CAGR | P(bankrupt) | P(runaway) |
|---|---|---|---|---|
| solo | 384 | 4.2% | 0.0% | 0.3% |

## 5. Market stability (flag: CV of annual price/reference > 0.5, or touched the clamp)

| scenario | worlds | markets | mean flagged | max flagged |
|---|---|---|---|---|
| solo | 96 | 31 | 1.2 | 4 |
