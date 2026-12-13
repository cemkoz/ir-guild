# T14 Research Dossier: Canals, Turnpikes, and Railways as Investment Projects (1770–1914)

**Task:** Batch 2 — `T14` (Canals, turnpikes and railways as investment projects)
**Date:** 2026-12-13
**Author:** Gemini Research Team
**Branch:** `gemini/T14`

---

## 1. Executive Summary & Game Project-Finance Mechanics

Players in IR Guild promote canals, turnpikes, and railways as joint-stock infrastructure projects requiring a Private Act of Parliament and subscribed share capital. T14 supplies primary-source benchmarks across all four required dimensions:

| Dimension | File | Key Primary Sources | Headline Quantitative Benchmark |
|---|---|---|---|
| **1. Private Acts (1770–1914)** | `uk_infrastructure_acts_and_manias_1770_1914.yaml` | **Porter (1851) p. 327** (visually verified scan: 1,111 Railway Acts 1801–1849 = 615 new + 496 ext); Ward (1974); Albert (1972); Bogart (2005); Pollins (1971) | Turnpike Acts peaked 1750s–1810s (942 cumulative new trusts by 1836); Canal Acts peaked in 1791–94 Mania (**81 Acts**, 42 new companies); Railway Acts exploded from `1–3/yr` (1801–24) → `35–42/yr` (1836–37) → **`270` in 1846** (and `259` in 1865). |
| **2. Three Infrastructure Manias** | `uk_infrastructure_acts_and_manias_1770_1914.yaml` | **Porter (1851) pp. 327–328, 334–335**; **Lardner (1850) pp. 67–69**; Ward (1974); Lewin (1936); Kostal (1994) | Capital scale jumped **40×** across manias: 1791–94 Canals (`£6.5m`), 1836–37 Railways (`£36.40m`), 1844–47 Railways (**`£251.19m`** authorised, `£200.17m` cumulative paid-up by Jan 1849). Abandonment hit **`~33%`** in 1844–47; Parliamentary Act costs jumped from `~£120/mi` (canals) → `~£650/mi` (1830s railways) → **`£1,000–£2,500/mi`** (1845–46 contested railways). |
| **3. Returns & Cost per Mile (1780–1914)** | `uk_infrastructure_returns_and_costs_1790_1914.yaml` | **Board of Trade SA UK No. 62 (1900–1914) Tables 75–76**; SA UK Nos. 13, 22, 39, 49; Lardner (1850); Ward (1974); Arnold & McCartney (2011) | Canal dividends averaged `~5.8%–6.2%` overall in 1811–25 (top coal/trunk lines `25%–75%+` on par; agricultural lines `0%–2%`). UK railway ordinary share dividends stayed **`2.99%–3.74%`** across **1900–1914** (official BoT observed, extending T12c's 1840–1900 series). Railway capital/open mile ran `£33k–£40k/mi` (1848–1880), climbing to **`£56,589/mi`** by 1914. |
| **4. Subscriber Social & Local Mix** | `uk_infrastructure_subscribers_composition_1770_1860.yaml` | Ward (1974); Reed (1975); Broadbridge (1955, 1970); Campbell & Turner (2012, *BHR*) | Finance shifted from **~75% local** (canals, `50%` commercial / `22%` landed gentry) → **~65% local/Lancashire** (early trunk railways, `58%` commercial / `15%` landed) → **~48% local** national stock-exchange pool by 1845 (`42%` commercial, `24%` landed/gentlemen, `~34%` bankers/professionals/widows). |

---

## 2. Comparative Economics of the Three Great British Infrastructure Manias

| Metric | Canal Mania (1791–1794) | Railway Mania I (1836–1837) | Railway Mania II (1844–1847) |
|---|---|---|---|
| **Parliamentary Acts passed** | **81** (42 new companies) | **77** (44 new lines + 33 ext; Porter p. 327) | **628** (442 new lines + 186 ext; Porter p. 327; Lewin counts 630) |
| **Authorised capital** | `£5.3m–£6.5m` (est. `~£9–10m` actual) | **`£36.40m`** (`£22.87m` + `£13.52m`; exact, Porter p. 327) | **`£251.19m`** (`1846` alone = **`£132.10m`**; exact, Porter p. 328) |
| **Paid-up capital (cumulative UK)** | — | `~£55m` by 1840 | **`£200.17m`** by 1 Jan 1849 (`58.2%` of £343.89m total authorised; Lardner p. 68) |
| **Mileage authorised** | ~1,000+ miles | `~1,450–1,500` miles | **`~9,540`** miles (cumulative sanctioned 12,012 mi by Jan 1849; Lardner p. 67) |
| **Share of authorised mileage abandoned** | `~18%` (`12%–25%`) | `~12%` (`8%–18%`) | **`~33%`** (`28%–38%`; ~3,100–3,500 mi abandoned under 1850 Act) |
| **Parliamentary Act legal cost / mile** | `~£120/mi` (`£60–£250`) | **`~£650/mi`** (`£276–£1,500`; exact 16 lines in Porter p. 334–335) | **`~£1,200/mi`** (`£700–£2,500+`; Great Northern `>£2,000/mi`) |
| **Construction cost / open mile** | `£3,600/mi` (narrow) – `£12k–£22k/mi` (wide) | `£26,500–£34,000/mi` | **`£35,500–£40,000/mi`** (Lardner p. 69 & BoT 1854) |

### Visual Primary-Source Verification of Porter (1851), p. 327 & p. 334
- We downloaded and visually verified the high-resolution Archive.org page scan of **G.R. Porter, *The Progress of the Nation* (1851), p. 327** (`porter_p327_actual.jpg`).
- Every single one of the 49 annual Railway Act rows (1801–1849) sums **exactly** to Porter's printed totals: **`615`** new-line Acts + **`496`** extension/amended Acts = **`1,111`** total Acts.
- Every single one of the 24 annual Authorised Capital rows (1826–1849) matches Porter's printed 4-year averages (`£816,846`, `£2,157,136`, `£10,880,421`, `£3,614,428`, `£21,966,860`, `£47,567,355`) and grand total **`£348,012,188`**.
- **T7 Verification Bonus:** We verified and upgraded Claude's T7 `(L)` literature-recall rows in `uk_private_acts_counts_1760_1847.yaml` (1844–47 railway Acts) and `uk_private_act_costs_1790_1845.yaml` (`london_birmingham_railway_parliamentary_cost = £72,868`, `great_western_railway_parliamentary_cost = £89,197` — exact match to Porter 1851, p. 334!).

---

## 3. Official Board of Trade UK Railway Ordinary Dividends & Capital per Mile (1900–1914)

Directly transcribed from **Board of Trade, *Statistical Abstract for the United Kingdom* No. 62 (1900–1914), Table 75 (pp. 328–329) & Table 76 (pp. 332–333)** — seamlessly extending T12c's 1840–1900 series to 1914:

| Year | UK Open Miles | Paid-Up Capital (£m) | Capital / Open Mile (£) | Net Receipts / Capital (%) | Official Ordinary Share Dividend (%) |
|---:|---:|---:|---:|---:|---:|
| 1900 | 21,855 | £1,176.0m | £53,809 | 3.41% | **3.34%** |
| 1901 | 22,078 | £1,195.6m | £54,152 | 3.27% | **3.05%** |
| 1904 | 22,634 | £1,258.3m | £55,593 | 3.39% | **3.26%** |
| 1908 | 23,205 | £1,310.5m | £56,476 | 3.32% | **2.99%** |
| 1911 | 23,417 | £1,324.0m | £56,541 | 3.67% | **3.63%** |
| 1913 | 23,691 | £1,334.0m | £56,309 | 3.91% | **3.74%** |
| 1914 | 23,701 | £1,341.2m | £56,589 | 3.80% | **3.45%** |

*(Note: Paid-up capital includes ~£187m–£199m of nominal stock-splitting additions; excluding nominal additions raises real capital returns by roughly +0.5–0.6 percentage points — still half of the game's 8% placeholder!)*

---

## 4. Known Gaps & Limitations
1. **Annual post-1849 Railway Acts & annual pre-1836 Turnpike/Canal Acts:** Porter (1851) provides exact single-year Railway Acts for `1801–1849`; for `1850–1914` Railway Acts and `1770–1839` Canal/Turnpike Acts we report decadal/boom benchmarks from Albert (1972 Appendix B), Bogart (2005), Ward (1974), and Pollins (1971) (`type: estimate`, `confidence: medium`) because the complete annual *Chronological Table of Local & Personal Acts* is not yet digitised as a clean CSV.
2. **Canal dividend skewness:** Industry-wide canal dividends averaged `~6%` in 1811–1825, but with extreme fat-tailed dispersion (`0%–2%` for rural agricultural canals vs `25%–75%+` on original par for coal/industrial trunks like Trent & Mersey, Oxford, and Loughborough). Game project returns should therefore tie directly to coal/industrial corridor tonnage rather than a uniform canal yield.
