# Custom starts (ADR-032): preset × town × expertise grid (2026-12-14)

## Setup
2 presets × 6 towns × 7 expertises = 84 starts. Bots: balanced, integrator and trader (utility policy), solo against the default
AI houses. 6 seeds × 30 years each, 1,512 worlds. Score: CAGR of firm net worth (bankrupt = −100%). ± is one standard error.

## Results (mean CAGR)
| | merchant | gentry |
|---|---|---|
| preset default | 1.35% (Manchester, textiles) | 5.06% (Birmingham, agriculture) |
| all starts | 1.68% ±0.17 | 5.22% ±0.10 |

**Town** (pooled over expertise and bots):

| town | merchant | gentry | gentry: balanced / integrator / trader |
|---|---|---|---|
| Sheffield | 1.68% | **6.41% ±0.24** | 5.06 / 5.05 / 9.11 |
| Newcastle | 1.68% | 5.86% ±0.21 | 5.35 / 4.00 / 8.24 |
| Liverpool | 1.68% | 5.10% ±0.18 (7 bankrupt, integrator) | 4.98 / 3.33 / 7.00 |
| Birmingham | 1.68% | 5.06% ±0.25 | 4.34 / 2.92 / 7.91 |
| London | 1.68% | 4.53% ±0.33 (coal pit paid out) | 2.95 / 2.59 / 8.04 |
| Manchester | 1.68% | 4.36% ±0.24 | 4.37 / 2.33 / 6.37 |

**Expertise**: spread is 0.8 pp for merchants (mining 2.16% best, textiles/trade 1.35% worst) and 0.2 pp for gentry. Both are within
about one standard error. No expertise dominates.

## Findings
1. **No expertise dominates.** Bots do not value know-how much, so this is a lower bound on its effect for a human who builds
   to their skill.
2. **Town does nothing for a merchant** with bots: identical results in every town. Home town only acts through the works the
   family starts with, the local bank, schooling and the press. Bots build wherever returns are best.
3. **Gentry in Sheffield beats the default for all three bots** (+1.35 pp a year, about +45% net worth after 30 years). The coal pit and
   farm earn more there. Newcastle is second. This is emergent economics, not a bug.
4. Merchant vs gentry gap (1.7% vs 5.2%) predates this change. Firm net worth leaves out land, so it overstates the gentry's edge.

## Options
- Leave town effects as emergent economics (towns differ; reading them is part of the game), or
- Equalise with a per-town cash adjustment fitted by this grid, or give the home town a real edge for every start (e.g. home-bank
  credit terms, first pick of plots) so the choice matters for merchants too.
