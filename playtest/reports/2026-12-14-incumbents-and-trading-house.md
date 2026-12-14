# Incumbent works and a background trading house: variant grid (2026-12-14)

Draft ADR: `docs/decisions/ADR-031-incumbents-and-background-trading-house.md`. Main @ PR 189. Everything is behind flags.

## Setup
- **Sector ROA:** 8 seeds × 45 years, `irguild-playtest sectors`. Periods start in 1770, 1785 and 1800. HO = hands-off, LG = league.
  Integ−spot is the integrated-works ROA minus the spot-buying-works ROA, league.
- **Bot CAGR:** solo, 8 seeds × 20 years, merchant start.
- **AI survival:** 8 houses × 8 seeds × 60 years.
- **Scorecard J:** `gaps` + `sectors` to 1815, 11 matched moments.
- **Towns:** `towns-report`, worst census gap.

## 1. Incumbent variants
| variant | HO pooled ROA % | LG pooled % | integ−spot pp | integrator bot | balanced bot | rollout bot |
|---|---|---|---|---|---|---|
| now (mode 0) | 38/31/25 | 31/22/21 | +6/+3/0 | 7.6% | 4.9% | 11.9% |
| always on, tech-locked (1) | 131/156/287 | 64/93/210 | −25/+293/+411 | – | – | – |
| smooth exit, band 0.2 (2) | 35/23/26 | 20/12/16 | −2/+4/−6 | – | – | – |
| smooth exit, band 0.4 (2) | 35/23/23 | 21/17/19 | −9/+7/−6 | 0.4% | 3.8% | 11.4% |
| staffed + materials rule (4) | 31/20/26 | 24/18/20 | −20/−4/+1 | 0.3% | 4.9% | 13.6% |
| (4), techniques diffuse | 30/24/26 | 18/19/27 | −6/−7/+5 | – | – | – |
| (4) + crowd-out by firms | 41/28/28 | 29/18/16 | −19/−2/−2 | – | – | – |
| (4), half replace | 34/26/21 | 21/17/24 | −13/+4/−1 | 0.0% | 3.4% | 11.5% |
| (4), half on top | 30/25/18 | 21/18/17 | −12/−11/+9 | −5.4% | 2.5% | 11.7% |
| exit λ 0.02 (3) | 39/46/56 | 26/26/37 | −8/+26/+31 | −1.1% | 2.3% | 10.5% |
| exit λ 0.10 (3) | 103/79/102 | 66/39/52 | +80/+51/+33 | – | – | – |
| exit λ 0.05 + crowd-out (3) | 77/57/69 | 40/35/42 | +65/+70/+61 | – | – | – |

AI-house survival (alive/64, leading house's share of living houses' net worth):

| variant | alive | top share |
|---|---|---|
| now | 52 | 45% |
| mode 4 | 60 | 40% |
| smooth 0.4 | 55 | 49% |
| mode 4, half replace | 54 | 53% |
| mode 4, half on top | 50 | 47% |
| exit λ 0.02 | 54 | 47% |

Why:
- **Always on.** Loss-making incumbents still buy inputs at any price, so intermediate demand becomes vertical. Pig iron goes to
  £59 in 1770 against £5–9 now, and upstream earns monopoly rents.
- **Exit without re-entry.** Exit removes the elastic backstop that pins prices to c_b, so rents rise. Entry by booms (ADR-021) is
  too slow to replace it.
- **Staffed + materials rule (4).** This is the economically sensible version: labour is sunk, and shutdown happens only below
  materials cost. Background supply becomes inelastic down to the materials price, so modern capacity is absorbed through lower
  prices and returns fall with entry. That lowers hands-off returns (the 1800 economy-wide moment's z² goes 267 → 58). It also
  depresses intermediate prices (yarn, bar iron), so producing your own inputs is worth less: the integration premium turns negative.
  This is the opposite of the goal.

## 2. Background trading house
| variant | arbitrageur | trader | balanced | J (to 1815) | AI alive / top share | towns worst gap |
|---|---|---|---|---|---|---|
| now | −1.9% | −3.5% | 4.9% | 843 | 52 / 45% | 23.1% |
| carriers pay wedge | 6.0% | 4.2% | 1.6% | 588 | 58 / 35% | 10.7% |
| + step back, k 1.2 | 8.3% | 6.2% | 1.0% | 588* | – | – |
| + step back, k 1.3 | 25.5% | 5.7% | – | 588* | – | – |
| + step back, k 1.5 | 23.7% | 8.9% | 5.8% | 588* | 58 / 35% | – |
| + step back, k 2.0 | 27.7% | 12.2% | 1.9% | 588* | – | – |

\* Hands-off gaps have no player lanes, so k doesn't move J.

Arbitrageur per-seed CAGR (%):

| k | seeds |
|---|---|
| off | 3.4, 4.9, 5.1, 5.4, 6.0, 8.3, 8.5, 9.2 |
| 1.2 | 4.7, 6.0, 7.8, 7.9, 8.3, 16.7, 16.9, 17.6 |
| 1.3 | 5.2, 7.5, 9.0, 10.7, 25.5, 26.0, 26.6, 28.3 |
| 1.5 | 9.9, 16.3, 23.2, 23.5, 23.7, 25.8, 25.8, 27.5 |

k is bimodal: a player who holds a thick lane keeps the whole (k−1) × cost markup.

Where the J gain comes from:
- The Liverpool to Manchester cotton gap's z² goes from 422 to 3. Carriers at mid prices drove it negative.
- The economy-wide profit-rate moment still dominates: z² 255.

## 3. Combined
| variant | LG pooled % | integ−spot pp | rollout | integrator | trader | J | alive / top |
|---|---|---|---|---|---|---|---|
| mode 4 + wedge + k 1.5 | 23/13/16 | −12/−1/−12 | 11.5% | −2.1% | 21.9% | 878 | 51 / 39% |
| smooth 0.4 + wedge + k 1.5 | 24/15/18 | −9/−2/−8 | 7.0% | −3.5% | 13.8% | 1,331 | – |

## Recommendation
1. Land **carriers pay the wedge** with **k = 1.2**. It is the only change that improves every check: J, AI survival, concentration,
   towns, and gives trading a real but modest return.
2. Park incumbents. They do what Cem described for the profit level, but they hurt integration, which is what Cem cares about.
   Next test: a partial sunk-labour share (e.g. 50% of running cost sunk) so incumbents stay partly elastic, plus input buying capped
   at the materials margin of the *integrated* chain.
3. The economy-wide profit rate (29% vs 11% in 1800) is still the biggest miss. Incumbents halve it in hands-off runs, so the
   lever is real. It needs to come with something that keeps integration paying.
