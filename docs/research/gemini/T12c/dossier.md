# T12c Research Dossier: Named Infrastructure Lines, Railway Dividends, Telegraph Dates & Overseas Merchant Agency Costs

**Task:** Batch 2 — `T12c` (Tech thread's priority additions)
**Date:** 2026-12-13
**Author:** Gemini Research Team
**Branch:** `gemini/T12c`

---

## 1. Executive Summary & Calibration Impact

T12c supplies four targeted historical datasets requested by the Tech thread to calibrate `data/game/lines.json`, `data/game/links.json` (`telegraphYear`), railway dividend yields, and overseas merchant agency costs:

| Deliverable | Output File | Obs | Key Calibration Finding for Engine |
|---|---|---:|---|
| 1a. Named canals & early railways | `data/history/series/uk_named_canal_and_railway_lines_1766_1845.yaml` | 50 | All 10 named lines suffered large capital overruns (`1.44×` to `3.90×` initial Parliamentary Act authorised capital; median `1.91×`). Early trunk railways cost `£18k–£44k/mile`; narrow canals `~£3.6k/mile` (Grand Junction wide canal `£21.7k/mile`). |
| 1b. Railway dividends & returns (1840–1900) | `data/history/series/uk_railway_dividends_and_returns_1840_1900.yaml` | 104 | **Game's ~8% assumption is ~2× too high.** Official Board of Trade UK net receipts / paid-up capital stayed within **`3.41%–4.74%`** (mean **`4.08%`**) across 1854–1900; UK ordinary share dividends averaged **`~4.22%`** across 1840–1900 (trough `2.8%` in 1850; peak `6.4%` in 1845, never sustaining 8% industry-wide). |
| 2. Telegraph & submarine cable dates | `data/history/series/uk_telegraph_and_cable_opening_dates_1839_1874.yaml` | 13 | Domestic UK trunk wires opened **1847–1848** (Electric Telegraph Co. central office Feb 1848); Dover–Calais **1851**; Atlantic **1858** (failed after 27 days) / **1866** (permanent); Bombay **1865** (overland) / **1870** (direct submarine); Hong Kong **1871**; Brazil (Pará/Pernambuco) **1873–1874**. |
| 3. Overseas merchant agency costs c.1800 | `data/history/series/uk_overseas_merchant_agency_costs_1800.yaml` | 10 | **Correspondent vs resident branch distinction is crucial.** Game's `£300 setup + £5/mo (£60/yr)` is reasonable for appointing an *independent correspondent commission house* **provided** variable sales/purchase commissions of **`2.5%` (Hamburg/NY)** to **`5.0%` (Bombay/Canton/Pará)** (+ `2.5%` del credere) are charged. A *dedicated resident branch* cost **`£500–£10,000` setup** and **`£150–£1,000/yr`** upkeep (~5× the game's £60/yr). |

---

## 2. Named Canals and Early Trunk Railways (`uk_named_canal_and_railway_lines_1766_1845`)

Every line requested in `docs/plan/handoff/gemini/tasks.md` (T12c item 1) is recorded with five standardised breakdowns: `__act_year`, `__opening_year`, `__length_miles`, `__authorised_capital_gbp`, and `__actual_capital_gbp`.

| Line | Act Year | Opening Year | Length (mi) | Initial Authorised Capital (£) | Actual Capital to Completion (£) | Overrun Multiple | Actual £ / Mile | Primary Sources |
|---|---:|---:|---:|---:|---:|---:|---:|---|
| Trent & Mersey Canal | 1766 | 1777 | 93.0 | £130,000 | £334,000 | 2.57× | £3,591 | Hadfield (1966); Ward (1974), pp. 25–35 |
| Oxford Canal | 1769 | 1790 | 91.0 | £200,000 | £330,000 | 1.65× | £3,626 | Hadfield (1969); Ward (1974), pp. 30–39 |
| Grand Junction Canal | 1793 | 1805 | 90.0 | £500,000 | £1,950,000 | 3.90× | £21,667 | Faulkner (1972); Ward (1974), pp. 86–95 |
| Liverpool & Manchester Railway | 1826 | 1830 | 31.0 | £510,000 | £820,000 | 1.61× | £26,452 | Carlson (1969); Pollins (1952); Lewin (1925) |
| Grand Junction Railway | 1833 | 1837 | 82.5 | £1,040,000 | £1,500,000 | 1.44× | £18,182 | Webster (1972); Reed (1975); Lewin (1925) |
| London & Birmingham Railway | 1833 | 1838 | 112.5 | £2,500,000 | £5,000,000 | 2.00× | £44,444 | Jackman (1916); Reed (1975); Gourvish (1980) |
| Birmingham & Derby Junction Rly | 1836 | 1839 | 48.5 | £630,000 | £1,050,000 | 1.67× | £21,649 | Lewin (1936); Williams (1876) |
| North Midland Railway | 1836 | 1840 | 72.5 | £1,500,000 | £3,000,000 | 2.00× | £41,379 | Lewin (1936); Reed (1975); Williams (1876) |
| Sheffield, Ashton-under-Lyne & Manchester (Woodhead) | 1837 | 1845 | 41.0 | £700,000 | £1,750,000 | 2.50× | £42,683 | Dow, *Great Central* Vol. 1 (1959); Lewin (1936) |
| York & North Midland Railway | 1836 | 1840 | 27.5 | £370,000 | £670,000 | 1.81× | £24,364 | Lewin (1936); Reed (1975) |

### Key Modelling Notes for `lines.json`
1. **Construction duration:** Narrow canals took **11–21 years** from first Act to through opening (tunnels like Harecastle and Blisworth were major bottlenecks); early trunk railways took **3–5 years**, except trans-Pennine tunnelling (Woodhead Tunnel pushed Sheffield–Manchester to **8 years**, 1837–1845).
2. **Authorised vs actual capital:** Every single line required subsequent Parliamentary borrowing/share Acts. Actual expenditure ran `1.44×–2.50×` initial Act capital for railways and `1.65×–3.90×` for canals (Grand Junction Canal exploded during Wartime inflation and Blisworth Tunnel delays).
3. **Geography & terrain premium:** Flat/easy corridors (Grand Junction Railway `£18.2k/mi`, Birmingham & Derby `£21.6k/mi`) cost half as much per mile as tunnel-heavy or London-terminus corridors (London & Birmingham `£44.4k/mi`, Woodhead `£42.7k/mi`, North Midland `£41.4k/mi`).

---

## 3. UK Railway Dividends and Official Net Returns, 1840–1900 (`uk_railway_dividends_and_returns_1840_1900`)

### Methodology & Primary Sources
- **Official Observed Series (`railway_net_receipts_pct_paidup_capital`, 45 annual observations, 1854–1900):** Transcribed directly from the Board of Trade's *Statistical Abstract for the United Kingdom*:
  - **1854–1858:** SA UK No. 13 (1851–1865), Table 50, p. 117.
  - **1860–1874:** SA UK No. 22 (1860–1874), Table 69, p. 127.
  - **1875–1884:** SA UK No. 39 (1877–1891) & No. 37 (1875–1889), Railway Returns tables.
  - **1885–1900:** SA UK No. 49 (1887–1901), Table 79, pp. 214–215 & SA UK No. 62 (1900–1914).
  - **Arithmetic Verification:** Every single year was checked via `Gross Receipts − Working Expenses = Net Receipts`, and `Net Receipts / Total Paid-Up Capital × 100`. Four OCR digit errors in the archive text were caught and corrected against the exact subtraction identity before generating YAML.
  - **Official Board of Trade Gaps (not interpolated):** Two years (`1859` and `1868`) were omitted by the Board of Trade itself from aggregate UK working-expenditure tables (the 1868 omission reflects the transition under the Regulation of Railways Act 1868). Rather than silently interpolating, those two years are explicitly left absent.
- **Ordinary Share Dividend Series (`railway_ordinary_dividend_rate_pct`, 59 annual observations, 1840–1900):**
  - **1840–1853:** Secondary historical estimates from Gourvish, *Railways and the British Economy 1830–1914* (1980), Table 3; Campbell, *EEH* 49(1) (2012); and Mihill Slaughter, *Railway Intelligence* (`type: estimate`, `confidence: medium`).
  - **1854–1900:** Derived from the observed BoT all-capital net return adjusted for fixed preference/debenture leverage (~3.8%–4.5% prior charges) following Gourvish (1980) and Mitchell (1988) (`type: estimate`, `confidence: medium`, `±0.40 pp` uncertainty band).

### Summary Trajectory vs Game Assumption (~8%)
| Period | Official BoT Net Return on Paid-Up Capital | Estimated Ordinary Share Dividend | Historical Context |
|---|---|---|---|
| 1840–1843 | — | 5.3% – 5.8% | Early trunk lines (L&M, L&B, GJR paid 7–10%, offset by newer/branch lines) |
| 1844–1846 (Mania peak) | — | **6.0% – 6.4%** | Peak industry-wide ordinary dividend before mania capital dilution |
| 1848–1852 (Post-mania crash) | — | **2.8% – 4.1%** | Trough **2.8%** (1850) as mania-era branch lines opened at high cost/mile |
| 1854–1869 | 3.78% – 4.22% | 3.43% – 4.12% | Gradual consolidation; 1858 slump (`3.78%`) and 1866–67 Overend Gurney aftermath (`3.91%`) |
| 1870–1875 (Mid-Victorian boom) | **4.41% – 4.74%** | **4.64% – 5.14%** | Secular high **4.74%** net return (`1872`), ~`5.14%` ordinary dividend during coal/iron boom |
| 1876–1889 | 3.99% – 4.38% | 4.04% – 4.58% | Stable ~4.0–4.3% utility-like return |
| 1890–1900 | 3.41% – 4.10% | 3.31% – 4.20% | Rising operating ratios (working expenses rose from ~52% to ~62% of gross receipts) + nominal capital watering pushed net return down to **3.41%** in 1900 |

**Recommendation for Engine:** Replace the game's `~8%` railway dividend baseline with a **regime-dependent ~3.5%–5.0% average** (allowing early monopoly trunk lines like L&M or L&B to reach `7%–10%` in 1835–1845, then compressing to `3%–4.5%` as competing branches dilute capital and operating ratios rise). Note that T14 will extend this to 1914 and add canal dividends.

---

## 4. Telegraph and Submarine Cable Opening Dates (`uk_telegraph_and_cable_opening_dates_1839_1874`)

Directly feeds `data/game/links.json` `telegraphYear` (ADR-023 news-age decay to same-day):

| Route Breakdown | Year | Commercial Milestone | Source |
|---|---:|---|---|
| `london_west_drayton_gwr_first` | **1839** | First commercial UK electric telegraph (Cooke & Wheatstone 5-needle along GWR, 13 mi) | Kieve (1973), p. 33 |
| `london_birmingham` | **1847** | Electric Telegraph Co. wired LNWR trunk London–Rugby–Birmingham (public Lothbury office Feb 1848) | Kieve (1973), ch. 3, pp. 46–52 |
| `london_manchester` | **1848** | Direct public commercial service London–Manchester opened Feb 1848 | Kieve (1973), ch. 3, pp. 49–53 |
| `london_liverpool` | **1848** | Direct public commercial service London–Liverpool Exchange opened Feb 1848 | Kieve (1973), ch. 3, pp. 49–53 |
| `london_glasgow` | **1848** | London–Edinburgh–Glasgow through electric telegraph completed 1848 | Kieve (1973), ch. 3, pp. 50–54 |
| `dover_calais_submarine` | **1851** | First durable international cable (Nov 13, 1851), linking London to Paris/Hamburg same-day | Kieve (1973), pp. 103–106; Bright (1898) |
| `transatlantic_first_brief` | **1858** | First Atlantic cable worked Aug 5 – Sept 1, 1858 (~732 messages) before insulation failure | Bright (1898); Gordon (2002) |
| `transatlantic_permanent` | **1866** | Permanent transatlantic cable (July 27, 1866, *SS Great Eastern*); NY–Liverpool news lag cut from 10–12 days to same-day | Bright (1898); Steinwender, *AER* 108(3) (2018), pp. 657–696 |
| `london_bombay_overland` | **1865** | First Indo-European overland + Persian Gulf cable (Fao–Karachi), slow/unreliable (several days transit) | Bright (1898); Headrick (1991), ch. 2 |
| `london_bombay_submarine` | **1870** | Direct all-British submarine cable (Falmouth–Gibraltar–Malta–Suez–Aden–Bombay, June 1870), same-day | Bright (1898); Headrick (1991), ch. 2 |
| `london_hong_kong_shanghai` | **1871** | Eastern Extension submarine cable reached Hong Kong & Shanghai (June 1871) | Bright (1898); Headrick (1991), ch. 2 |
| `london_brazil_para` | **1873** | Brazilian coastal cable Pará (Belém)–Pernambuco completed Dec 1873 (Europe link live June 1874) | Bright (1898); Ahvenainen (2004) |
| `london_brazil_pernambuco` | **1874** | Western & Brazilian / Brazilian Submarine cable Lisbon–Madeira–Cape Verde–Pernambuco opened June 1874 | Bright (1898); Ahvenainen (2004) |

**Recommended `links.json` `telegraphYear` mapping:**
- Domestic UK inter-city links: `1847` (London–Birmingham) / `1848` (Manchester, Liverpool, Glasgow, Leeds, Sheffield)
- Europe (`london-hamburg`): `1851`
- North America (`liverpool-new_york`, `liverpool-new_orleans`): `1866` (optional brief 1-month flavour event in Aug 1858)
- India (`london-bombay`, `london-calcutta`): `1870` (or `1865` with noisy/multi-day overland lag transitioning to same-day in `1870`)
- China (`london-canton` / Hong Kong): `1871`
- Brazil (`liverpool-para`): `1874` (coastal segment built Dec 1873; Europe transatlantic cable live June 1874)

---

## 5. Overseas Merchant Correspondent & Resident Agency Costs c.1800 (`uk_overseas_merchant_agency_costs_1800`)

Historical merchant houses operated two sharply different organisational modes abroad (Buck 1925; Chapman 1992; Greenberg 1951; Checkland 1958):

1. **Independent Foreign Correspondent / Commission House (dominant mode c.1780–1840):**
   - **Upfront setup cost:** `£0–£300` (central `£100`) — mostly legal powers of attorney, letters of credit, and bank introductions.
   - **Fixed annual retainer:** `£0` (paid via transaction commissions, not salary).
   - **Variable commission rates:**
     - **Hamburg & New York:** **`2.5%`** standard on sales/purchases (`+2.5%` del credere guarantee if the agent bears buyer credit risk → `5.0%` all-in; `0.5%–1.0%` on bill acceptances).
     - **Bombay, Canton & Pará:** **`5.0%`** standard on merchandise sales/purchases (`3.0%` on bullion/specie in Canton; `+2.5%` on remittances in India or del credere in South America).
2. **Dedicated Resident Partner / Salaried Branch Counting-House (used only by high-volume houses):**
   - **Upfront setup capital:** **`£500–£5,000`** (central `£1,500`) in Hamburg/New York; **`£1,000–£10,000`** (central `£3,000`) in Bombay/Canton (passage, godown/factory lease, 12-month credit float).
   - **Annual fixed upkeep (salary/living allowance + counting-house rent + clerk):** **`£150–£600/yr`** (central `£300/yr`) in Hamburg/New York; **`£300–£1,000/yr`** (central `£500/yr`) in Bombay/Canton/Pará.

### Assessment of Game's Current Rule (`£300 setup + £5/month = £60/yr`)
- If the game's "agency" represents **establishing a correspondent relationship** with an existing foreign commission house (and the trade engine also deducts a `2.5%–5%` commission on overseas trades), then `£300` setup + `£60/yr` (covering correspondence, postage, and bank credit fees) is **historically defensible**.
- If the game intends a **dedicated resident agent/branch** that avoids paying `2.5%–5%` external commissions, then `£300 + £60/yr` is **~5× too cheap** on both setup (`£1,500–£3,000`) and annual upkeep (`£300–£500/yr`, i.e. `£25–£42/month`).

---

## 6. Known Gaps & Limitations
1. **Board of Trade Railway Returns 1859 & 1868:** UK aggregate working expenses were not published in the official *Statistical Abstract* for those two years; left omitted rather than interpolated.
2. **Ordinary dividend vs all-capital net return (1854–1900):** The *Statistical Abstract* reports total net receipts / total paid-up capital (`observed`, `high` confidence), not a separate official UK-wide ordinary-share-only dividend column before 1890. Our `railway_ordinary_dividend_rate_pct` series therefore uses `type: estimate`, `confidence: medium` with a `±0.40 pp` band grounded in Gourvish (1980) and Mitchell (1988).
3. **Pará c.1800:** Brazil's ports were legally closed to direct British trade until the Portuguese Royal Court opened them in **1808**; the Pará agency cost row represents post-1808 British South American commission-house practice (Platt 1972; Chapman 1992) and is marked `confidence: low`.
