# Playtest report 2026-12-12: first bot baseline on the Phase 1 sim

Sim: `main` @ 2092269 (Phase 1 + town plots; exact-integral pricing, 6% spread, liquidation net worth,
external firms). Monthly ticks (before ADR-004). Data: all `placeholder-phase0`. Harness: `playtest/` @ this PR.
Scoring: net worth = liquidation value; bankruptcy = game over = CAGR −100%. Start: merchant (£2,500) unless noted.

## Metrics (headline)

| metric | value | n |
|---|---|---|
| Best strategy, solo, 50y (balanced:utility) | median CAGR 10.7% (IQR 10.4–10.9%), 0% bankrupt | 200 seeds |
| Pure trader (never builds), solo | 9.7%, 0% bankrupt, max drawdown 7% | 200 |
| Industrialist (builds only), solo | 8.3%, 0% bankrupt, max drawdown 46% | 200 |
| Vertical integrator, solo | 5.2%, 8% bankrupt, max drawdown 37% | 200 |
| Greedy (5% hurdle, 5% reserve), solo | 10.4%, 6.5% bankrupt; median peak net worth of the bankrupt ones £147k (59× start) | 200 |
| Built-in AI rivals (AI-only baseline) | 4.9% CAGR, 0% bankrupt | 800 firms |
| EGTA equilibrium (8 strategies, pairwise, 40y) | **trader 89%, balanced 11%**; no pure industry strategy in the support | 36 pairs × 50 seeds |
| League (8 bots in one world) | greedy and trader rank 1.6–1.7 of 8; AI rivals fall to −1.9% CAGR | 100 |
| Runaway (>100× start in 50y), best 2 bots | 99% of seeds; balanced is 17× by year 10, 58× by 25, 160× by 50 | 200 |
| Markets flagged (CV > 0.5 or clamp), AI only | 1.5 of 31 per world (Phase 0: 9 of 45, seed 42) | 200 |
| Markets flagged with 8 bot firms (league) | 6.2 of 31 | 100 |
| Split-order pump probe | −16.8% CAGR (fixed, now a regression test) | 200 |
| Rollout planner vs utility, same persona (30y) | 17.3% vs 15.5%; rollout wins 24 of 24 seeds | 24 |
| Gentry start: passive (estate runs itself) / balanced | 4.4% / 12.1% | 100 |

## Ranked issues (severity × frequency)

1. **Balance, high, all worlds: trade beats industry.** The pairwise meta-game puts 89% of the mass on
   `trader:utility`, a firm that never builds. The other 11% goes to `balanced`, which mostly trades
   early. Builders earn 2–5 points less with 5× the drawdown (industrialist 46%, integrator 37%). For an
   Industrial Revolution game the incentive is backwards.
   - Mechanism: the best trade route earns 589% a year on working capital at year 10, 933% at year 25
     and 1,026% at year 40 (median over 20 AI-only worlds, `economics` probe). Builds earn 8–62%.
   - 52 of 60 best routes are raw cotton Liverpool → Manchester. AI-only median price ratio is
     0.25–0.63 in Liverpool against 0.85–1.50 in Manchester, a 2–3× wedge on a canal costing 0.1 f/lb.
   - The wedge is not a background-carrier tuning issue. Sweeping `traderShareOfStockPerMonth` over
     {0.5, 1, 2} × `minArbitrageMargin` over {0.05, 0.02} moves trader CAGR by at most 0.6 points
     (9.7–10.3%). At share 2.0 it also triples flagged markets (1.5 → 4.8) and cuts the industrialist to
     5.5–6.3%. Hypothesis for the engine: AI import houses dump raw cotton into Liverpool locally, and
     background trade on that link does not clear a stock far above target. `backgroundCostMultiplier`
     and how background trade sizes its shipments are the suspects.
   - Remedies to test once the wedge is understood: (a) background carriers clear direct-link gaps
     above carriage plus a few percent; (b) AI firms also run trade routes, since they never trade now;
     (c) a per-route fixed cost or capacity (agent, warehouse), so trade cannot scale with no limit at
     near-zero capital.

2. **Balance, high, 99% of worlds: snowballing with no tension.** The best bots grow 17× in 10 years and
   160× in 50, with 2–8% max drawdown, while AI rivals grow 5% a year. In the 8-bot league the AI rivals
   shrink (−1.9%). Issue 1 drives most of the early growth. Once it is fixed, check for missing diminishing
   returns: management span, wages that rise with firm size, competition on the same routes.

3. **Design, medium: firms die of illiquidity, not insolvency.** Greedy firms that go bankrupt peak at a
   median £147k net worth with cash below zero. Town plots cut this from 70% to 6.5% of runs by capping
   expansion, but the mechanism is unchanged: no credit exists, so six months overdrawn ends the game
   whatever the balance sheet says. Historically, bills of exchange, country banks and partnership capital
   carried exactly this gap. Options for Cem and the Lead: a credit line secured on plant and stock at
   interest; forced sales before bankruptcy; or keep it harsh as a difficulty lever. This is a design
   decision, not a bug.

4. **Balance, low: market stability.** The Phase 0 issue (9 of 45 markets) is largely resolved: 1.5 of 31
   are flagged on average in AI-only worlds. Remaining: Liverpool cutlery, flagged in 80% of seeds with
   prices from 0.36× to 6.4× the reference. Many active firms do destabilise markets: 6.2 flagged in the
   8-bot league against 2.0 with one bot. ADR-004 (8× deeper markets, slow posted prices) should help;
   I'll verify it next.

5. **Bot, open: the integrator underperforms its own estimate by about 15×.** Chains are estimated at
   74–84% a year but realise 5.2%, with 8% bankruptcy. I fixed one bot bug this cycle (upgraded works
   overflowed their in-house routes). My suspicion is that more of the gap is on the bot side (planning
   from one month of quotes, upstream works with auto-sell off running regardless of margin). Next step:
   per-works realised P&L accounting before blaming the game.

6. **Bug, fixed:** order-splitting money pump (+3–4% risk-free per round trip). Fixed by the engine in
   9cdbea4; `exploit_split_pump` now loses 17% a year and is a unit test.

## Proposed tuning diffs
None to `data/game` yet. The sweep shows the carrier parameters are not the lever for issue 1, and changing
them only destabilises markets. The next diff should follow the engine's look at the raw-cotton wedge.

## Decision-model benchmark (tier comparison)
| policy | CAGR (30y, solo, balanced persona) | note |
|---|---|---|
| utility (tier 1) | 15.5% | ~10 ms per game-year |
| rollout K=6, H=24 (tier 2) | 17.3% (wins 24/24 paired) | ~0.4 s per game-year; forks see the seeded shocks, so this is an upper bound on foresight |
| external stub + rollouts (tier 3 plumbing) | 15.7% (8 seeds) | the JSON-lines protocol works end to end; an LLM or Jev plugs in here |
| random | 0.0% | control |

## Method
Commands: `irguild-playtest batch --modes solo|pairs|league`, `economics`, `trace`; `playtest/tools/report.py`.
Solo: 200 seeds × 50y (merchant), 100 × 50y (gentry). Pairs: 8 strategies, 36 pairings × 50 seeds × 40y.
League: 100 × 50y. Sweep: 6 configs × 4 lineups × 40 seeds × 50y. Seats act in rotating order each tick.
Caveats: bots plan with current quotes and no forecast; personas are hand-set (CMA-ES search over θ is next);
all data are placeholders, so orderings matter more than magnitudes.

## Appendix: generated tables

### main

Worlds: 3900; seeds per lineup: 50; years: [40, 50]; start: ['merchant']

## 1. Solo: each bot alone in the player seat vs the 4 built-in AI rivals

| agent | n | median CAGR | IQR | P(bankrupt) | P(runaway >100x) | median max drawdown | beats median AI rival |
|---|---|---|---|---|---|---|---|
| balanced:utility | 200 | 10.7% | 10.4% to 10.9% | 0.0% | 99.0% | 8.4% | 100.0% |
| cautious:utility | 200 | 10.6% | 10.3% to 10.9% | 0.0% | 99.0% | 2.3% | 100.0% |
| greedy:utility | 200 | 10.4% | 10.0% to 10.8% | 6.5% | 87.5% | 7.4% | 93.5% |
| trader:utility | 200 | 9.7% | 9.5% to 9.9% | 0.0% | 64.0% | 7.3% | 100.0% |
| industrialist:utility | 200 | 8.3% | 7.6% to 9.1% | 0.0% | 10.0% | 46.0% | 99.5% |
| integrator:utility | 200 | 5.2% | 3.6% to 6.8% | 8.0% | 0.0% | 36.5% | 69.5% |
| passive | 200 | 0.0% | 0.0% to 0.0% | 0.0% | 0.0% | 0.0% | 6.0% |
| balanced:random | 200 | -0.5% | -3.9% to 4.1% | 1.0% | 0.0% | 76.9% | 32.0% |
| exploit_split_pump | 200 | -16.8% | -16.9% to -16.6% | 0.0% | 0.0% | 100.0% | 0.0% |

Paired win rate (row beats column on the same seed):

| | balanced:random | balanced:utility | cautious:utility | exploit_split_pump | greedy:utility | industrialist:utility | integrator:utility | passive | trader:utility |
|---|---|---|---|---|---|---|---|---|---|
| balanced:random |  | 0.0% | 0.0% | 99.0% | 6.5% | 0.5% | 20.5% | 49.0% | 0.0% |
| balanced:utility | 100.0% |  | 56.5% | 100.0% | 66.0% | 100.0% | 100.0% | 100.0% | 97.5% |
| cautious:utility | 100.0% | 43.5% |  | 100.0% | 58.5% | 99.5% | 100.0% | 100.0% | 96.0% |
| exploit_split_pump | 1.0% | 0.0% | 0.0% |  | 6.5% | 0.0% | 8.0% | 0.0% | 0.0% |
| greedy:utility | 93.5% | 33.5% | 41.0% | 93.5% |  | 92.0% | 93.5% | 93.5% | 82.5% |
| industrialist:utility | 99.5% | 0.0% | 0.5% | 100.0% | 8.0% |  | 95.5% | 100.0% | 8.5% |
| integrator:utility | 79.5% | 0.0% | 0.0% | 92.0% | 6.5% | 4.5% |  | 91.5% | 0.0% |
| passive | 51.0% | 0.0% | 0.0% | 100.0% | 6.5% | 0.0% | 8.5% |  | 0.0% |
| trader:utility | 100.0% | 2.5% | 4.0% | 100.0% | 17.5% | 91.5% | 100.0% | 100.0% |  |

Strategies beating every other on ≥75% of seeds: none

## 2. Built-in AI rivals

| scenario | n firms | median CAGR | P(bankrupt) | P(runaway) |
|---|---|---|---|---|
| baseline | 800 | 4.9% | 0.0% | 4.9% |
| league | 400 | -1.9% | 0.0% | 0.0% |
| pair | 7200 | 2.1% | 0.0% | 1.0% |
| solo | 7200 | 3.7% | 0.0% | 3.1% |

## 3. Pairwise meta-game (EGTA)

Payoff = mean CAGR (bankrupt = -100%) of row when facing column:

| | balanced:random | balanced:utility | cautious:utility | greedy:utility | industrialist:utility | integrator:utility | passive | trader:utility |
|---|---|---|---|---|---|---|---|---|
| balanced:random | 0.8% | -0.5% | 0.2% | -1.5% | -1.1% | 0.3% | -0.0% | -1.3% |
| balanced:utility | 12.7% | 8.2% | 8.4% | 8.9% | 12.4% | 12.6% | 12.6% | 8.9% |
| cautious:utility | 12.5% | 7.8% | 8.0% | 8.8% | 12.3% | 12.5% | 12.6% | 8.8% |
| greedy:utility | -1.1% | 11.2% | 11.1% | 9.8% | 1.0% | 12.6% | 5.6% | 6.5% |
| industrialist:utility | 9.4% | 7.3% | 7.6% | 6.6% | 6.1% | 7.9% | 9.3% | 9.0% |
| integrator:utility | -4.3% | -2.6% | -2.4% | 3.2% | -4.6% | -2.5% | 0.2% | -5.1% |
| passive | 0.0% | 0.0% | 0.0% | 0.0% | 0.0% | 0.0% | 0.0% | 0.0% |
| trader:utility | 11.6% | 10.5% | 10.5% | 10.0% | 11.5% | 11.6% | 11.6% | 8.6% |

Replicator-dynamics equilibrium mix: trader:utility 89.1%, balanced:utility 10.9%

Dominant strategy (>90% mass): none

## 4. League: all bots in one world

| agent | median CAGR | P(bankrupt) | mean rank |
|---|---|---|---|
| greedy:utility | 8.1% | 3.0% | 1.64 |
| trader:utility | 7.2% | 0.0% | 1.74 |
| industrialist:utility | 4.9% | 5.0% | 3.47 |
| integrator:utility | 3.1% | 3.0% | 4.78 |
| balanced:utility | 2.6% | 0.0% | 4.95 |
| cautious:utility | 1.6% | 0.0% | 5.81 |
| balanced:random | 0.4% | 0.0% | 6.55 |
| passive | 0.0% | 0.0% | 7.07 |

## 5. Market stability (flag: CV of annual price/reference > 0.5, or touched the clamp)

| scenario | worlds | markets | mean flagged | max flagged |
|---|---|---|---|---|
| baseline | 200 | 31 | 1.5 | 5 |
| league | 100 | 31 | 6.2 | 9 |
| pair | 1800 | 31 | 2.4 | 9 |
| solo | 1800 | 31 | 2.0 | 6 |

Baseline (AI only) markets flagged in >25% of seeds:

| city | good | P(flag) | median CV | median min | median max |
|---|---|---|---|---|---|
| liverpool | cutlery | 79.5% | 0.81 | 0.36 | 6.38 |

### gentry

Worlds: 900; seeds per lineup: 100; years: [50]; start: ['gentry']

## 1. Solo: each bot alone in the player seat vs the 4 built-in AI rivals

| agent | n | median CAGR | IQR | P(bankrupt) | P(runaway >100x) | median max drawdown | beats median AI rival |
|---|---|---|---|---|---|---|---|
| greedy:utility | 100 | 12.1% | 11.5% to 12.5% | 4.0% | 94.0% | 10.9% | 96.0% |
| balanced:utility | 100 | 12.1% | 11.9% to 12.4% | 0.0% | 100.0% | 11.0% | 100.0% |
| trader:utility | 100 | 12.0% | 11.7% to 12.2% | 0.0% | 100.0% | 5.8% | 100.0% |
| cautious:utility | 100 | 11.9% | 11.6% to 12.2% | 0.0% | 100.0% | 6.1% | 100.0% |
| industrialist:utility | 100 | 8.5% | 7.5% to 9.0% | 0.0% | 8.0% | 5.3% | 98.0% |
| balanced:random | 100 | 6.1% | 4.8% to 7.2% | 1.0% | 0.0% | 23.0% | 83.0% |
| integrator:utility | 100 | 5.5% | 4.1% to 6.8% | 3.0% | 0.0% | 20.0% | 70.0% |
| passive | 100 | 4.4% | 4.2% to 4.5% | 0.0% | 0.0% | 0.2% | 56.0% |

Paired win rate (row beats column on the same seed):

| | balanced:random | balanced:utility | cautious:utility | greedy:utility | industrialist:utility | integrator:utility | passive | trader:utility |
|---|---|---|---|---|---|---|---|---|
| balanced:random |  | 0.0% | 0.0% | 4.0% | 7.0% | 56.0% | 80.0% | 0.0% |
| balanced:utility | 100.0% |  | 63.0% | 51.0% | 100.0% | 100.0% | 100.0% | 55.0% |
| cautious:utility | 100.0% | 37.0% |  | 43.0% | 100.0% | 100.0% | 100.0% | 43.0% |
| greedy:utility | 96.0% | 49.0% | 57.0% |  | 96.0% | 96.0% | 96.0% | 52.0% |
| industrialist:utility | 93.0% | 0.0% | 0.0% | 4.0% |  | 90.0% | 100.0% | 0.0% |
| integrator:utility | 44.0% | 0.0% | 0.0% | 4.0% | 10.0% |  | 72.0% | 0.0% |
| passive | 20.0% | 0.0% | 0.0% | 4.0% | 0.0% | 28.0% |  | 0.0% |
| trader:utility | 100.0% | 44.0% | 57.0% | 48.0% | 100.0% | 100.0% | 100.0% |  |

Strategies beating every other on ≥75% of seeds: none

## 2. Built-in AI rivals

| scenario | n firms | median CAGR | P(bankrupt) | P(runaway) |
|---|---|---|---|---|
| baseline | 400 | 4.8% | 0.0% | 4.8% |
| solo | 3200 | 3.7% | 0.0% | 3.0% |

## 5. Market stability (flag: CV of annual price/reference > 0.5, or touched the clamp)

| scenario | worlds | markets | mean flagged | max flagged |
|---|---|---|---|---|
| baseline | 100 | 31 | 1.6 | 4 |
| solo | 800 | 31 | 2.0 | 7 |

Baseline (AI only) markets flagged in >25% of seeds:

| city | good | P(flag) | median CV | median min | median max |
|---|---|---|---|---|---|
| liverpool | cutlery | 82.0% | 0.87 | 0.37 | 6.68 |
| sheffield | hardware | 28.0% | 0.30 | 0.52 | 2.51 |

### rollout

Worlds: 96; seeds per lineup: 24; years: [30]; start: ['merchant']

## 1. Solo: each bot alone in the player seat vs the 4 built-in AI rivals

| agent | n | median CAGR | IQR | P(bankrupt) | P(runaway >100x) | median max drawdown | beats median AI rival |
|---|---|---|---|---|---|---|---|
| balanced:rollout | 24 | 17.2% | 16.8% to 17.4% | 0.0% | 83.3% | 0.0% | 100.0% |
| cautious:rollout | 24 | 15.9% | 15.5% to 16.7% | 0.0% | 41.7% | 19.0% | 100.0% |
| balanced:utility | 24 | 15.5% | 15.0% to 15.8% | 0.0% | 0.0% | 8.5% | 100.0% |
| trader:rollout | 24 | 15.4% | 15.3% to 15.9% | 0.0% | 0.0% | 2.3% | 100.0% |

Paired win rate (row beats column on the same seed):

| | balanced:rollout | balanced:utility | cautious:rollout | trader:rollout |
|---|---|---|---|---|
| balanced:rollout |  | 100.0% | 83.3% | 100.0% |
| balanced:utility | 0.0% |  | 25.0% | 54.2% |
| cautious:rollout | 16.7% | 75.0% |  | 66.7% |
| trader:rollout | 0.0% | 45.8% | 33.3% |  |

Strategies beating every other on ≥75% of seeds: ['balanced:rollout']

## 2. Built-in AI rivals

| scenario | n firms | median CAGR | P(bankrupt) | P(runaway) |
|---|---|---|---|---|
| solo | 384 | 4.0% | 0.0% | 0.0% |

## 5. Market stability (flag: CV of annual price/reference > 0.5, or touched the clamp)

| scenario | worlds | markets | mean flagged | max flagged |
|---|---|---|---|---|
| solo | 96 | 31 | 1.7 | 5 |
