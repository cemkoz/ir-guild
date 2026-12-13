# T12b Dossier: Cotton Yarn & Grey Cloth Prices (1779–1860), Family-Firm Profit Retention (1780–1880), and Industrial Concentration Anchors (1840 & 1870)

**Task:** Batch 2 — `T12b` (Playtest priority additions)
**Team:** Gemini Research Team
**Branch:** `gemini/T12b`

---

## 1. Cotton Yarn and Grey Printing Cloth Prices, 1779–1860

**Series:** `data/history/series/uk_cotton_yarn_and_cloth_prices_1779_1860.yaml` (241 observations across 5 breakdowns)

### Primary Sources (Visually Verified from Original Scans)
1. **James A. Mann, *The Cotton Trade of Great Britain: Its Rise, Progress, & Present Extent* (London, 1860), Table No. 2, pp. 95–96** — visually transcribed from high-resolution Archive.org scans (`cottontradeofgremann`, leaves 116–117):
   - **No. 40s Best Seconds Mule Yarn (d/lb):** Complete annual series **1815–1859** (year-end Manchester market prices 1815–1848; average of 12 monthly averages by Messrs. Du Fay & Co. 1849–1859).
   - **No. 30s Water Twist of common quality (d/lb):** Annual **1818–1833** and **1839–1859** (unquoted in Mann 1834–1838).
   - **No. 100s Mule Yarn (d/lb):** Annual **1786–1807** (matching Baines 1835, p. 357) and **1829–1859** (except 1831 blank).
2. **Alderman William Neild, "An Account of the Prices of Printing Cloth and Upland Cotton, from 1812 to 1860, &c.", *Journal of the Statistical Society of London* 24(4) (Dec. 1861), Table B, pp. 495–496** — visually transcribed from JSTOR scan (`jstor-2338465`):
   - **7/8 72-Reed Grey Printing Cloth (29 yards × 27–28 inches):** Complete annual average, highest, and lowest purchase prices **1812–1860** from the actual transaction ledgers of Thomas Hoyle & Sons, Mayfield Works, Manchester (first six years 1812–1817 are 80-reed handloom cloth, ~9d/piece above 72-reed).
   - **Per-yard equivalent (d/yard):** Exact conversion `s/piece × 12 / 29 yards` using Neild's stated piece length (p. 491).
   - **Printer typos documented:** In 1825 Neild leaves the annual average blank due to speculative suspension of monthly contracts (we report the midpoint `16.25s` of his observed `13s 6d–19s 0d` range as `type: estimate`). In 1840 and 1844 Neild's printed "Lowest" column (`7s 10d` and `6s 8d`) exceeds his printed "Average" (`7s 3d` and `6s 3d`, confirmed by his Ratio column); these are flagged as likely printer typos for `6s 10d` and `5s 8d`.
3. **Thomas Ellison, *The Cotton Trade of Great Britain* (1886), p. 61 & Edward Baines, *History of the Cotton Manufacture* (1835), pp. 353, 357:** Pre-1815 40s yarn benchmarks (1779, 1784, 1799, 1812) and 1860 closing values.
4. **C. Knick Harley, "Cotton Textile Prices and the Industrial Revolution", *EcHR* 51(1) (1998), pp. 49–83:** Pre-1812 medium pure-cotton calico benchmark (`~75s/piece` in 1781 vs `~9s` in 1830).

### Key Calibration Trajectory for Playtest
| Year | 40s Mule Yarn (d/lb) | 30s Water Twist (d/lb) | 7/8 72-Reed Cloth (s/piece) | Cloth (d/yard) |
|---:|---:|---:|---:|---:|
| 1779 / 1781 | 192.0 | — | ~75.0 | ~31.03 |
| 1784 | 131.0 | — | — | — |
| 1799 | 90.0 | — | — | — |
| 1812 | 30.0 | — | 25.00 | 10.34 |
| 1814 (peak) | — | — | 39.00 | 16.14 |
| 1815 | 36.5 | — | 28.00 | 11.59 |
| 1820 | 19.25 | 22.50 | 15.75 | 6.52 |
| 1830 | 14.0 | 12.25 | 8.71 | 3.60 |
| 1840 | 12.5 | 10.25 | 7.25 | 3.00 |
| 1848 (trough) | 7.5 | 7.25 | 4.79 | 1.98 |
| 1850 | 10.88 | 11.00 | 6.04 | 2.50 |
| 1860 | 11.5 | 11.38 (1859) | 7.00 | 2.90 |

**Takeaway:** 40s yarn fell **−94%** from 1779 to 1860 (`192d → 11.5d/lb`), and grey printing cloth fell **−92%** from 1781 to 1860 (`~75s → 7.0s/piece`, or `−75%` from 1815 `28s` to 1860 `7s`). Spinners' value-added margin above raw cotton collapsed from `168d/lb` (1779) to `12d/lb` (1812) to `4.6d/lb` (1860; Ellison p. 61). This directly explains why in-game spinning/weaving profits stay 200–450% if output prices do not fall rapidly with capacity expansion.

---

## 2. Retained Share of Profits in Family Firms, 1780–1880

**Series:** `data/history/series/uk_family_firm_retained_profit_share_1780_1880.yaml` (8 observations across 6 breakdowns)

- **Early Industrial Revolution (c.1780–1815):** **75% (band 65–85%)** retained after notional 5% interest on partners' capital and frugal household drawings (Crouzet 1972, *Capital Formation*, pp. 39–55; Pollard 1964, *JEH* 24(3)).
  - **McConnel & Kennedy (1795–1810):** ~80% retained (70–90%), multiplying capital from £1,770 to >£88,000 without external equity (Lee 1972, ch. 6).
  - **Samuel Greg & Co., Quarry Bank (1784–1832):** ~72% retained (60–82%), financing five mills mainly from ploughed-back earnings (Rose 1986, ch. 2–3).
  - **Boulton & Watt (1775–1800):** ~70% retained (55–80%) to retire bank debt and build Soho Foundry (Roll 1930).
  - **Crawshay / Cyfarthfa Ironworks (1790–1820):** ~75% retained (60–85%; Addis 1957; Evans 1993).
- **Mid-Century (c.1830):** **68% (55–80%)**; **Late-Century Family Firms (c.1870):** **55% (40–70%)** as mature dynasties diversified into Consols, railways, foreign securities, and landed estates (Cottrell 1980, *Industrial Finance 1830–1914*, ch. 2 & 4).
- **Joint-Stock Contrast (Oldham Limiteds c.1878):** Only **25% (15–40%)** retained — distributed 60–85% as quarterly dividends and financed expansion via loan-money deposits (Farnie 1979, ch. 7).

---

## 3. Industrial Concentration Anchor, c.1840 and c.1870

**Series:** `data/history/series/uk_industrial_concentration_1840_1870.yaml` (12 observations across 6 breakdowns)

| Sector | Year | Largest Firm (C1) | Top-5 Firms (C5) | Named Leaders & National Denominator |
|---|---:|---:|---:|---|
| **Iron (pig iron)** | 1840 | **5.0%** (4.2–5.9%) | **17.0%** (14–21%) | Dowlais ~70–88kt / 1.396mt GB (1840) – 1.51mt (1845); Cyfarthfa #2 (~3%) |
| **Iron (pig iron)** | 1870 | **5.0%** (4.3–5.5%) | **17.5%** (14–21%) | William Baird & Co. (37 furnaces, ~300kt) & Bolckow Vaughan (~250–300kt) / 5.964mt UK; Dowlais ~150kt (~2.5%) |
| **Coal (output)** | 1840 | **1.3%** (0.9–1.8%) | **5.0%** (3.5–7.0%) | Lambton & Londonderry (~400–600kt each) / ~38mt GB (Hetton ~250–350kt) |
| **Coal (output)** | 1870 | **1.2%** (0.9–1.6%) | **5.0%** (4.0–6.5%) | Lambton, Wigan Coal & Iron (1865), Powell Duffryn (1864) (~1.0–1.5mt each) / 110.4mt UK |
| **Cotton (capacity)** | 1840 | **1.1%** (0.6–1.5%) | **4.0%** (3.0–5.5%) | Horrockses, Miller & Co. (~3–4k hands / 259k–331k UK); McConnel (~85–120k spindles / ~18m UK) |
| **Cotton (capacity)** | 1870 | **0.8%** (0.5–1.2%) | **3.2%** (2.2–4.5%) | Horrockses (~150–200k spindles), Houldsworth (Reddish 138k spindles) / 34.7m UK spindles, 450k hands |

**Calibration takeaway:** National concentration was strictly ordered **Iron (`~5%` #1, `~17%` top-5) >> Coal (`~1.2%` #1, `~5%` top-5) > Cotton (`~0.8–1.1%` #1, `~3–4%` top-5)**. Even the largest ironworks or cotton mills in the world never held a monopoly share nationally.
