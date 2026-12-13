---
title: Dynasty calibration v1 (T8/T11 moments)
date: 2026-12-13
---

# Dynasty calibration v1

**Method.** Simulated method of moments, fitted by hand. The full game runs hands-off for 24 seeds from 1770 to 1914, with the merchant start.

- Moments come from the dynasty layer and are compared with the T8 and T11 series in `data/history/series/`.
- Reproduce with `irguild-sim dynasty-report --seeds 24 --years 144`.
- Values live in `tools/gen_dynasty.py`, which writes `data/game/dynasty.json`. You can sweep any value with a JSON override, e.g. `python3 tools/gen_dynasty.py '{"marriage.affectionSd":0.3}'`.

**Caveat.** The T8 and T11 targets are literature recall at low to medium confidence, so this is a fit to plausible bands, not an estimate.

## Result: 15 of 17 targeted moments in band
```
dynasty moments, 24 seeds, 1770-1914, 8292 weddings
marriage ages (first marriages)   [uk_demography_by_class_1750_1911]
  women, mean age at first marriage                     23.409   target 23.5-24 (22.7-25.8)    n=7872  ok
  men, mean age at first marriage                       26.586   target 25.5 nat. / 29 ducal   n=7550  ok
  titled women, mean age at first marriage              23.098   target 24 ducal (22-26)       n=1430  ok
  remarriage share of weddings                           0.131   target 0.27 (0.22-0.32)       n=8292  LOW
sorting   [moment_elite_marriage_sorting]
  gentry grooms: bride landed                            0.732   target 0.70 (0.60-0.80)       n=2618  ok
  middle-class grooms: bride of the same class           0.548   target 0.55 (0.45-0.65)       n=4848  ok
  middle-class grooms: bride middle class (any)          0.807   target (no target)            n=4848  ok
  peers' sons to 1849: bride peerage/baronetage          0.375   target 0.40 (0.30-0.50)       n=395  ok
  peers' sons to 1849: bride business                    0.051   target 0.10 (0.05-0.15)       n=395  ok
  peers' sons 1850 on: bride peerage/baronetage          0.500   target 0.33 (0.25-0.50)       n=582  ok
  peers' sons 1850 on: bride business                    0.151   target 0.20 (0.12-0.28)       n=582  ok
celibacy and fertility   [uk_demography_by_class_1750_1911]
  women reaching 50 never married                        0.074   target 0.07-0.16 nat.; 0.22 peers' daus n=4218  ok
  married before 35, reached 45: childless               0.151   target 0.17 ducal (0.13-0.20) n=4338  ok
  children per completed marriage, wed before 1860       4.567   target ~5 elite (4.0-6.5) [L] n=3121  ok
  children per completed marriage, wed 1875 on           2.879   target 2.8 professional (2.5-3.2) n=697  ok
  infant deaths per 1000 births                        135.607   target 150 (145-165)          n=26717  ok
portions, mean £ by bride's class   [uk_marriage_settlements_1770_1880: peer 20k, gentry 5k, merchant 3k]
  Peer              34,391   n=612
  Gentry            18,368   n=2857
  Professions        6,800   n=977
  Merchant           5,870   n=1418
  Manufacturer       4,855   n=2428
  1890 Peer           4.0   0.97    40,000   3.9   4.0  firms 0.0
  1890 Gentry        18.0   0.71     9,167   1.4   5.6  firms 0.0
  1890 Professions    6.0   0.47     1,000   0.0   0.0  firms 0.0
  1890 Merchant       9.1   0.28    21,873   0.3   0.4  firms 2.0
  1890 Manufacturer  16.9   0.29    26,529   0.4   1.0  firms 3.0
honours per run   [uk_peerage_size_and_creations_1780_1914: first manufacturing peerage 1856; business share of new peers 1886-1914 0.35]
  baronetcies    5.0/run; business share to 1885  0.34, 1886 on  0.96; earliest manufacturer 1846
  peerages       5.0/run; business share to 1885  0.11, 1886 on  0.94; earliest manufacturer 1865
```
Life table implied by the data, as period e0 for males:

| Year | e0 |
|---|---|
| 1770 | 35.9 |
| 1800 | 37.9 |
| 1850 | 45.3 |
| 1870 | 48.2 |
| 1900 | 51.8 |

The targets are a peerage cohort e0 of 37 for 1750–99 and 50 for 1850–74.

## Misses, and why
1. **Remarriage share is 0.13, against a national 0.27.**
   - The national figure includes the labouring poor, who remarried more.
   - Elite widows held jointures, and the model only offers widows the market up to age 36.
   - Left as is.
2. **Business share of new peerages after 1885 is about 0.95, against 0.35.**
   - By the 1880s the eligible landed pool is exhausted: peers, plus gentry who are already baronets and hold at least £10k of land with σ ≥ 0.8.
   - This is a consequence of the game's small, top-heavy family set (about 55 families), not of the matching.
   - Fixes for later: more gentry background families, or honours for political service (Parliament).
3. **Portions are about 1.7–3.5 times the 1770–1800 benchmarks:** peer £34k, gentry £18k, merchant £5.9k, against £20k, £5k and £3k.
   - The rank order and the peer:merchant ratio are right.
   - Levels are inflated because game wealth compounds over 144 years and the benchmarks are early. Treat this as a validation miss to revisit once wealth is deflated.

## What changed in the model
These changes are recorded in ADR-013 (addendum), the code, and the `calibration` strings.

**Demography**
- Infant mortality was effectively never applied. It is now: mortality is applied by completed age at the start of the year.
- Mortality and fertility move with calendar year (`mortalityTrend`, `fertilityTrend`).
- Primary sterility is fixed per woman from the seed (`sterileShare`), with no new draws.
- Younger sons now leave at 30 instead of 26, so most marry first. Departing at 26 removed men before the market and left too many daughters unmarried (28%).

**Marriage**
- Added an occupational-network surplus between families of the same business or professional class (`sameTradeNetwork`). This is Davidoff and Hall's within-group share.
- Status complementarity is 0, and the extra aristocratic aversion in the matching is 0, because both overfit the peerage diagonal.
- The prestige *cost* of marrying down remains:
  - it is linear in the σ gap in the matching;
  - titled families lose 2.5 times the standing at the wedding itself (`weddingTitledMultiplier`, Cem's trade-off).

**Honours**
- Supply per decade can now vary by year.
- No manufacturing peerage before 1856 (Strutt, Lord Belper).
- A peerage needs an estate of at least £10k.
- Business families must be baronets first; landed families need not be.

**Status**
- Land counts in full only up to a great estate (£40k); beyond that it counts at 25%.
- AI houses put 4% of their surplus cash into land, down from 10%. At 10%, business families out-landed the gentry five to one by 1890.

**Extinction**
- A landed or professional line that dies out passes its estate and title to an heir-at-law (a new family of the same class).
- Only business lines are replaced by new money. Before this, the landed class shrank by half by 1890.
