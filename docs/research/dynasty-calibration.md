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

## Result (v1.1): all 17 targeted moments in band
```
dynasty moments, 24 seeds, 1770-1914, 10008 weddings
marriage ages (first marriages)   [uk_demography_by_class_1750_1911]
  women, mean age at first marriage                     23.417   target 23.5-24 (22.7-25.8)    n=9127  ok
  men, mean age at first marriage                       26.284   target 25.5 nat. / 29 ducal   n=8924  ok
  titled women, mean age at first marriage              23.127   target 24 ducal (22-26)       n=1677  ok
  remarriage share of weddings                           0.173   target 0.27 (0.22-0.32)       n=10008  ok
sorting   [moment_elite_marriage_sorting]
  gentry grooms: bride landed                            0.740   target 0.70 (0.60-0.80)       n=3973  ok
  middle-class grooms: bride of the same class           0.491   target 0.55 (0.45-0.65)       n=5129  ok
  middle-class grooms: bride middle class (any)          0.742   target (no target)            n=5129  ok
  peers' sons to 1849: bride peerage/baronetage          0.345   target 0.40 (0.30-0.50)       n=429  ok
  peers' sons to 1849: bride business                    0.061   target 0.10 (0.05-0.15)       n=429  ok
  peers' sons 1850 on: bride peerage/baronetage          0.433   target 0.33 (0.25-0.50)       n=554  ok
  peers' sons 1850 on: bride business                    0.125   target 0.20 (0.12-0.28)       n=554  ok
celibacy and fertility   [uk_demography_by_class_1750_1911]
  women reaching 50 never married                        0.081   target 0.07-0.16 nat.; 0.22 peers' daus n=4696  ok
  married before 35, reached 45: childless               0.151   target 0.17 ducal (0.13-0.20) n=4522  ok
  children per completed marriage, wed before 1860       4.711   target ~5 elite (4.0-6.5) [L] n=3266  ok
  children per completed marriage, wed 1875 on           2.954   target 2.8 professional (2.5-3.2) n=676  ok
  infant deaths per 1000 births                        135.855   target 150 (145-165)          n=31070  ok
portions, mean £ by bride's class   [uk_marriage_settlements_1770_1880: peer 20k, gentry 5k, merchant 3k]
  Peer              34,119   n=750
  Gentry            20,775   n=4219
  Professions        8,753   n=999
  Merchant           5,538   n=1557
  Manufacturer       6,269   n=2483
honours per run   [uk_peerage_size_and_creations_1780_1914: first manufacturing peerage 1856; business share of new peers 1886-1914 0.35]
  baronetcies    5.0/run; business share to 1885  0.14, 1886 on  0.88 (n 1.0/run, firm houses 0.28); earliest manufacturer 1846
  peerages       5.0/run; business share to 1885  0.01, 1886 on  0.38 (n 2.0/run, firm houses 0.16); earliest manufacturer 1865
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

## v1.1 fixes (2026-12-13, coordinator and AI-houses thread)

**Peerages after 1885.** The business share was about 0.95 and is now 0.38, against a target of 0.35.
- Added 6 greater-gentry background families with £20k of land, giving a deeper landed pool.
- Honours are now patronage among the qualifying families, chosen by a seeded lottery from the `dynasty-honours` side stream. Before, the top σ always won.
- Only 16% of peerages go to the AI firm houses, so the share does not hinge on how many AI houses there are.

**Remarriage.** The share of weddings that are remarriages was 0.13 and is now 0.17.
- Widows now stay in the market to age 45 (`widowToAge`).
- This is still below the national 0.27. That figure includes the labouring poor; elite widows held jointures and remarried less.

**Marriage parameters.** With more gentry, peers' sons had less reason to marry money, so two parameters were re-fitted:
- `prestigeCostRank` went from 0.9 to 0.5;
- `statusForMoney` went from 0.4 to 0.5.

**Head succession.** A widowed head who remarries out of the family, or a head who leaves, now hands the family on in the same January. Found by the loans thread.

## Remaining caveats
- **Portions run about 1.7–4 times the 1770–1800 benchmarks.**
  - The rank order is right.
  - The levels are inflated because game wealth compounds over 144 years.
  - Revisit once wealth is deflated.
- **Business families take 0.88 of baronetcies after 1885.**
  - There is no data target for this.
  - Most landed families already hold a title by then.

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

## Household drawings (2026-12-13)

**Formula:** (£150 + 2% of wealth) × (1 + σ) a year.

| Family in 1771 | Drawings a year | Wealth |
|---|---|---|
| Merchant | £330 | £5.2k |
| Manufacturer | £250 | £3.2k |
| Gentry | £1,000 | £21k |
| Peer | £3,500 | £81k |

Background families now grow at 5% gross.

Comparison runs: 16 seeds with drawings against 12 seeds without, 1770–1914.

**Idle-cash share of AI houses** (cash as a share of net worth):

| Year | Without | With |
|---|---|---|
| 1830 | 0.37 | 0.31 |
| 1870 | 0.46 | 0.35 |
| 1910 | 0.67 | 0.43 |

**Bankruptcies.**
- AI houses: 0.02 without drawings, 0.03 with.
- Idle player seat: 0.08–0.17 bankrupt by 1870–1910 without; never with. Its cash settles near the £500 reserve.

**Calibration moments.** All 17 stay in band. The business share of peerages after 1885 is 0.50, against a target of 0.35. That is 2 peerages a run, so the sampling noise is large.

## Character traits (2026-12-13)
All 17 moments stay in band with traits on (16 seeds, 1770–1914). Peerages to business after 1886: 0.31 (target 0.35).
Inheritance measured: P(trait | a parent has it) 0.37, P(trait | neither) 0.06. Robust people die at 24 on average, sickly ones at 16 (seed 5, all births).

Risky-trait probes: `irguild-sim dynasty-report --seeds 16 --years 144 --brief --force-trait <id>`. The trait is put on every member of
every firm house; 4 AI houses × 16 seeds = 64 houses. The baseline has traits drawn at random.

| 1910 (1870)     | bankrupt    | mean net worth £ | median £          | CV          | top house share | method vintage |
|-----------------|-------------|------------------|-------------------|-------------|-----------------|----------------|
| baseline        | 0.13 (0.13) | 2.31M (519k)     | 1.85M (317k)      | 1.00 (1.03) | 0.59            | 1867 (1837)    |
| Gambler         | 0.23 (0.23) | 2.07M (435k)     | 0.81M (127k)      | 1.21 (1.21) | 0.72            | 1867 (1827)    |
| Innovator       | 0.16 (0.16) | 2.71M (490k)     | 1.83M (239k)      | 1.04 (1.04) | 0.59            | 1867 (1830)    |
| Old-fashioned   | 0.13 (0.13) | 2.04M (373k)     | 1.46M (276k)      | 0.91 (0.84) | 0.54            | 1857 (1806)    |

- **Gambler**: the failures come early. Bankruptcies reach 0.16 by 1810 (baseline 0.06) and the 1830 median house is worth £800 (baseline £35k).
  Dispersion and concentration rise. Risky, but not a death sentence.
- **Innovator**: higher mean (+17% in 1910) and more early failures (0.11 by 1810 against 0.06). Its vintage is no newer, because AI
  re-equipping is rare. It is weak as an AI temperament; for the player it means 15% cheaper re-equipping and 10% faster learning.
- **Old-fashioned**: decline without bankruptcy. Its works run methods 30 years behind by 1870, net worth is 28% lower in 1870 and
  12% lower in 1910, and bankruptcies stay at the baseline.

### Innovator early access (2026-12-13, Cem: "a year early")
An Innovator head may now build or re-equip with a method one year before the trade (`earlyAccessYears`, `Technology.Available(…, firm)`).
I re-ran the probe on the current main economy, whose levels are lower than in the table above, so compare within rows only.
16 seeds, 64 houses, Innovator forced against random traits:

| | 1870 | 1910 |
|---|---|---|
| mean net worth | +23% | +6% |
| median net worth | about the same | +42% |
| vintage | 4 years newer | 4 years newer |
| bankruptcy | | 0.14 vs 0.13 |
