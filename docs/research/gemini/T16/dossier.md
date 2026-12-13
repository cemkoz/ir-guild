# T16 Research Dossier: Non-Industrial Savings Outlets — Consols, Agricultural Land, and Urban Rents (1770–1914)

**Task:** Batch 2 — `T16` (Savings outlets: Consols, land and rents)
**Date:** 2026-12-13
**Author:** Gemini Research Team
**Branch:** `gemini/T16`

---

## 1. Executive Summary & Asset-Return Hierarchy for Family Wealth

T16 supplies the non-industrial asset-return ladder for dynastic wealth preservation and social-status investment in Britain (1770–1914). Combined with T12/T14 industrial and railway returns, the historical return hierarchy across 1770–1914 is remarkably clear:

| Savings Outlet | Typical Annual Net Yield (1820–1914) | Capital Risk & Liquidity | Social / Status Value | Primary Series File |
|---|---|---|---|---|
| **3% / 2.5% British Consols** (risk-free benchmark) | **`2.26% – 3.55%`** peacetime (`4.5% – 5.93%` during 1780–1815 wars) | Ultra-liquid London market; mark-to-market rate risk | Zero status bonus (pure rentier income) | `uk_consols_and_safe_asset_yields_1770_1914.yaml` |
| **Prime Corporate / Railway Debentures** | **`2.51% – 4.06%`** (`+25–80 bps` over Consols, 1870–1914) | High liquidity; low default risk | Low | `uk_consols_and_safe_asset_yields_1770_1914.yaml` |
| **Agricultural Landed Estates** | **`2.0% – 3.7%`** net (`2.6% – 4.8%` gross; `21–38 YP`) | Illiquid; **-58% capital crash 1875–1895** (Great Agricultural Depression!) | **Maximum positional/status premium** (peerage, county politics, estate patronage) | `uk_agricultural_land_and_urban_rents_1770_1914.yaml` |
| **Urban Freehold Ground Rents** (99-yr leases) | **`3.0% – 4.5%`** (`22–33 YP`) | Low management burden; reversionary upside | Moderate–high (aristocratic urban estates) | `uk_agricultural_land_and_urban_rents_1770_1914.yaml` |
| **Urban Terraced Rental Housing** | **`4.5% – 6.5%`** net (`6.5% – 8.5%` gross) | Local management/voids risk; rents climbed **+18%** (1875–1913) | Low (classic middle-class/tradesman savings) | `uk_agricultural_land_and_urban_rents_1770_1914.yaml` |
| **UK Railway Ordinary Shares** (cf. T12c/T14) | **`3.0% – 5.1%`** (1850–1914) | Liquid stock exchange | Low | `uk_railway_dividends_and_returns_1840_1900.yaml` |
| **Industrial Family Firm Capital** (cf. T12) | **`10% – 20%+`** (frontier higher) | High cyclical/panic failure risk; illiquid | Earned industrial prestige (contested) | `moment_profit_rates_by_sector.yaml` |

---

## 2. Consols & Safe-Asset Yields (1770–1914)

Extracted directly from **Bank of England, *A Millennium of Macroeconomic Data for the UK* (v3.1, 2017), Sheet `A31` Cols 19, 20, 9, 11** (sourcing Homer & Sylla, Klovland 1994, Mitchell 1988, Allen 1988, and Hobson 1953) — covering **every single year 1770–1914** (145 consecutive observations):

- **1770–1815 (War Era):** Rose from **`3.62%`** (1770) to **`4.90%`** (1780 American War), eased to **`3.89%`** (1790), then surged to an all-time peak of **`5.93%`** in **1798** (Nore mutiny & Bank Restriction) and stayed **`4.5%–5.3%`** through Waterloo (`5.04%` in 1815).
- **1816–1887 (Pax Britannica 3% Consols Stability):** Compressed swiftly to **`3.39%`** (1825) and hovered remarkably tight within **`3.0%–3.4%`** for six decades (`3.14%` in 1850, `3.27%` in 1870, `3.06%` in 1880).
- **1888–1902 (Goschen Conversion & Cheap Money Peak):** Chancellor Goschen's 1888 conversion stepped the coupon from `3% → 2.75% → 2.5%` (effective 1903). Yield plunged to its secular trough of **`2.26%`** in **1897** (corporate bonds `2.51%`, only +25 bps spread!).
- **1900–1914 (Boer War & Pre-WWI Reflation):** Boer War borrowing, overseas capital exports, and naval arms spending lifted Consols back to **`3.43%`** (1913) and **`3.48%`** (1914), inflicting a ~30% nominal capital loss on 1897 buyers.

---

## 3. Agricultural Land Prices, Rents per Acre & Years' Purchase (1770–1913)

Synthesised from **Gregory Clark (2002, *EREH* 6(3))**, **R.J. Thompson (1907, *JRSS* 70(4))**, **Turner, Beckett & Afton (1997)**, **F.M.L. Thompson (1963)**, and **Avner Offer (1991, *EcHR* 44(1))**:

| Year | Rent (`s./acre`) | Years' Purchase (`YP`) | Implied Freehold Price (`£/acre`) | Implied Gross Yield (`%`) | Historical Regime |
|---:|---:|---:|---:|---:|---|
| 1770 | 12.0s | 27.0 | £16.2 | 3.70% | Pre-war enclosure baseline |
| 1815 | **25.5s** | 28.0 | £35.7 | 3.57% | Napoleonic War / Corn Law rent doubling |
| 1850 | 23.5s | 28.5 | £33.5 | 3.51% | Early High Farming resilience |
| **1875** | **29.5s** | **35.0** (32–40) | **£51.6** (prime £70–100) | **2.86%** | **Secular Peak — Positional Status Premium** (yields fell *below* 3.2% Consols!) |
| **1895** | **21.0s** | **21.0** (19–23.5) | **£22.1** | **4.76%** | **Great Agricultural Depression Trough** (**-58% capital crash** vs 1875!) |
| 1913 | 22.5s | 23.5 | £26.4 | 4.26% | Partial livestock/dairy stabilisation; estate breakups |

**Game Design Hook:** Landed estates offer a classic **dynastic trap / status trade-off**: buying an estate in 1860–1875 at `30–38 YP` (~`2.0%–2.6%` net yield) delivers huge political/status prestige (`T11`), but exposes the dynasty to a **`~50%–60%` capital wipeout** when North American prairie grain and steamships trigger the **1879–1896 Agricultural Depression**!

---

## 4. Urban House Rents & Ground Rents (1850–1914)

- **UK Urban House Rent Index (`1900=100`, Holmans Table H.2 via BoE `A32` Col 15, annual 1874–1913):** Climbed steadily **`+18.4%`** from `86.5` (1875) → `92.7` (1890) → `100.0` (1900) → `103.5` (1910) → `102.4` (1913) — completely decoupling from collapsing rural farmland rents!
- **London Hedonic House Price Index (`1895=100`, Samy 2015 via BoE `A32` Col 1, annual 1895–1914):** Boomed to **`121.1`** in 1900 during cheap money, then slumped **`-34%`** to **`80.1`** in 1913 as Consols yields rose back above 3.4% and 1909 Land Value Duties hit property confidence.
- **Urban Yields (Offer 1981; Daunton 1983):** Prime urban freehold ground rents yielded **`3.0%–4.5%`** (`22–33 YP`); working-class terraced housing yielded **`4.5%–6.5%` net** (`6.5%–8.5%` gross).

---

## 5. Known Gaps & Limitations
1. **Pre-1874 urban rent series:** Holmans' official national index begins in 1874 (with Samy's London hedonic house price index beginning in 1895); pre-1874 urban ground-rent yields are therefore given as literature benchmarks (`type: estimate`, `confidence: medium`).
2. **Regional dispersion in agricultural land:** National averages mask sharp regional divergence after 1875 — arable corn counties (Essex, East Anglia, Hampshire) suffered `40%–60%` rent drops, whereas Lancashire/Cheshire dairy and pasture near industrial towns held up far better.
