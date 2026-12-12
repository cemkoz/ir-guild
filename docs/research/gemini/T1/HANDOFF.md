# Task T1 Handoff: Cotton Supply Chains & the American Civil War Dossier

*From: Gemini Research Team | Branch: `gemini/T1` | Date: 2026-12-12*

---

## 1. What We Delivered

All files reside strictly within the assigned paths (`data/history/` and `docs/research/gemini/T1/`) and follow `docs/plan/handoff/gemini/schemas.md` (v1).

### Machine-Readable Data (`data/history/`)
- **Time Series (`data/history/series/` — 12 YAML files, 1,302 total observations):**
  1. `raw_cotton_imports_by_origin.yaml` — Annual UK raw cotton imports by origin (`usa`, `india`, `egypt`, `brazil`, `west_indies`, `other`), 1815–1875 (366 obs; exact lb → kg). Every single year 1815–1875 sum-checked against official Board of Trade grand totals.
  2. `liverpool_cotton_price_middling.yaml` — Annual Liverpool raw cotton price, American Upland / Middling, 1815–1875 (61 obs; d/lb → d/kg).
  3. `liverpool_cotton_price_surat.yaml` — Annual Liverpool raw cotton price, Indian Surat / Fair Surat, 1815–1875 (61 obs; d/lb → d/kg).
  4. `liverpool_cotton_price_monthly_1860_1866.yaml` — Monthly Liverpool spot prices (Jan 1860–Dec 1866) across 5 grades (`american_middling_upland`, `american_middling_orleans`, `surat_fair`, `egyptian_fair`, `brazil_pernambuco_fair`), digitized from *The Economist* weekly issues via Hanlon (2015) *Econometrica* (420 obs; 419 non-null, 1 unquoted month explicitly `null`).
  5. `uk_cotton_exports_yarn_volume.yaml` — Annual UK cotton yarn exports by weight, 1815–1875 (61 obs; 56 non-null 1820–1875; 1815–1819 explicitly `null` because Board of Trade began reporting physical quantities in 1820).
  6. `uk_cotton_exports_yarn_value.yaml` — Annual UK cotton yarn exports by declared real value, 1815–1875 (61 obs; GBP → d).
  7. `uk_cotton_exports_piece_goods_volume.yaml` — Annual UK cotton piece-goods exports by length, 1815–1875 (61 obs; 56 non-null 1820–1875; 1815–1819 explicitly `null`; yards → metres).
  8. `uk_cotton_exports_piece_goods_value.yaml` — Annual UK cotton piece-goods (`piece_goods_only`, 1849–1875) and total cotton manufactures (`cotton_manufactures_total`, 1815–1875) exports by declared real value (88 obs; GBP → d).
  9. `uk_raw_cotton_stocks_1858_1866.yaml` — UK year-end raw cotton stocks (1858–1866: observed 1858, 1859, 1861; transparent mass-balance estimates for 1860 and 1862–1866) plus observed Jan 1 UK stocks of cotton yarn and manufactured goods (1860–1866) from Ellison (1886) via Hanlon (2015) (16 obs).
  10. `lancashire_cotton_employment_1860_1866.yaml` — Lancashire cotton mill employment: 31 consecutive monthly observations (Nov 1862–May 1865) of wholly unemployed operatives (`out_of_work`) from Watts (1866) pp. 227–229, plus Maclure Central Executive Relief Committee benchmarks (`full_time`, `short_time`) for Nov 1861–May 1865, with 1860 and 1866 explicitly marked `null` (42 obs).
  11. `lancashire_poor_relief_1860_1866.yaml` — 36 consecutive monthly observations (June 1862–May 1865) plus Nov 1861 baseline of total persons relieved by Poor Law Guardians & Relief Committees combined (Watts 1866 pp. 227–229), paired with official Poor Law Board half-yearly able-bodied paupers in Northwest Counties for 1860, 1863, and 1866 via Hanlon (2017) (43 obs).
  12. `uk_cotton_spindles_and_looms_1830_1875.yaml` — Official UK Factory Inspectors' Returns for spindles (`spindles_total`, `spindles_spinning_only`) and looms (`power_looms`, `hand_looms`) across all census benchmark years (1835, 1850, 1856, 1861, 1868, 1870, 1874) plus contemporary 1830, 1835, and 1845 estimates (22 obs).
- **Events (`data/history/events.yaml`):** 10 richly sourced event entries covering every requested T1 milestone with exact dates, precursors, quantitative `effects_observed` linked to our series, and `british_policy_options_debated`.
- **Debates (`data/history/debates.yaml`):** 4 balanced multi-position historiographical debates (`cotton_famine_causes`, `lancashire_workers_civil_war_opinion`, `king_cotton_embargo_vs_blockade`, `british_non_intervention_1862`).

### Research Dossier (`docs/research/gemini/T1/`)
- `dossier.md` — Full T1 narrative dossier covering quantitative shock anatomy, Surat/Egyptian/Indian technical and supply-response substitution analysis, British political map across 6 interest groups, balanced historiographical debates, and 8 historically grounded `design_hooks`.

---

## 2. Coverage Summary

All 6 requested time-series groups, all requested events, substitution analysis, political map, debates, and design hooks are delivered:

| Requested Series | Requested Span | Filled (Non-Null) | Coverage | Gap / Estimate Notes |
|---|---|---:|---:|---|
| UK raw cotton imports by origin (6 origins) | 1815–1875 (61 yrs) | 61 / 61 yrs (366/366) | **100.0%** | 1815–1857 `egypt` uses Board of Trade "Mediterranean" column (>99% Egypt by 1858; marked `confidence: medium`). |
| Liverpool cotton price: American middling (annual) | 1815–1875 (61 yrs) | 61 / 61 yrs | **100.0%** | 1815–1839 US Uplands (Mann 1860); 1840–1875 Middling Upland (Ellison/Mitchell via Hanlon 2017). |
| Liverpool cotton price: Surat (annual) | 1815–1875 (61 yrs) | 61 / 61 yrs | **100.0%** | 1815–1851 East India Surat (Mann 1860); 1852–1875 Fair Surat (*The Economist* via Hanlon 2015). |
| Liverpool cotton price (monthly, 1860–1866) | 84 months × 5 grades | 419 / 420 cells | **99.8%** | Only Sept 1864 `surat_fair` was unquoted in *The Economist* (explicitly `null`). |
| UK cotton yarn exports (volume) | 1815–1875 (61 yrs) | 56 / 61 yrs | **91.8%** | 1815–1819 explicitly `null`: Board of Trade did not publish physical export weights prior to 1820 (Porter 1851, pp. 179–180). |
| UK cotton yarn exports (value) | 1815–1875 (61 yrs) | 61 / 61 yrs | **100.0%** | Complete nominal GBP declared real value 1815–1875. |
| UK cotton piece-goods exports (volume) | 1815–1875 (61 yrs) | 56 / 61 yrs | **91.8%** | 1815–1819 explicitly `null`: Board of Trade began reporting yardage in 1820 (Porter 1851, pp. 179–180). |
| UK cotton piece-goods exports (value) | 1815–1875 (61 yrs) | 61 / 61 yrs | **100.0%** | `cotton_manufactures_total` 1815–1875; `piece_goods_only` separated 1849–1875. |
| UK raw cotton stocks (ports/warehouses) | 1858–1866 (9 yrs) | 9 / 9 yrs (3 obs, 6 est) | **100.0%** (33% direct obs) | Observed 1858, 1859, 1861; mass-balance `type: estimate` for 1860, 1862–1866. Supplemented by 7/7 observed Jan 1 yarn/goods stocks (1860–1866). |
| Lancashire employment & short-time working | 1860–1866 | 1861–1865 covered (31 monthly `out_of_work` + benchmarks) | **~80%** | Special Central Executive Relief Committee returns only operated late 1861–May 1865; 1860 and 1866 explicitly `null` with reason. |
| Lancashire poor relief & relief committees | 1860–1866 | 1860–1866 covered (36 monthly combined + 6 PLB half-yearly) | **~90%** | Combined Guardians + Relief Committees monthly June 1862–May 1865 + Nov 1861; Poor Law Board half-yearly covers 1860, 1863, 1866. |
| UK spindles and looms in operation | 1830–1875 | 9 benchmark years (all 7 Factory Returns + 2 est.) | **100% of official censuses** | UK Factory Inspectors' Returns were periodic censuses (1835, 1850, 1856, 1861, 1868, 1870, 1874), not annual series; non-census years are not interpolated. |

**Citation completeness:** **100%** of records (1,302 / 1,302 series observations, 10 / 10 events, 4 / 4 debates) carry explicit `source` citations with author, title, year, and page or table numbers.

---

## 3. Five Lowest-Confidence Items (Priority Audit Targets)

1. **`uk_raw_cotton_stocks_1858_1866.yaml` — `raw_cotton_uk_total` for 1865 (`136,078,000 lb`) and 1866 (`233,889,000 lb`) (`type: estimate`, `confidence: low`):**
   Public-domain scans of Thomas Ellison's *The Cotton Trade of Great Britain* (1886) on Internet Archive (`cottontradeofgre00elli`, `cu31924030128239`) did not unfold the back-pocket Statistical Table I sheet containing his direct Liverpool/UK port year-end bale counts. We therefore anchored on George Holt & Co.'s observed stocks (1858–1859, Mann 1860 Table 36) and Arnold's observed close-of-1861 stock (`279,207,000 lb`, Arnold 1864 p. 81), and derived 1860 and 1862–1866 via the exact accounting identity `Stock(t) = Stock(t-1) + NetImports(t) - Consumption(t)`. By 1865–1866 (4–5 cumulative steps), drift against physical Liverpool warehouse counts (especially the late-1865 stock audit revision noted by contemporaries) could exceed 10–20%.
2. **`uk_raw_cotton_stocks_1858_1866.yaml` — `raw_cotton_uk_total` for 1860, 1862, 1863, 1864 (`type: estimate`, `confidence: medium`):**
   Same mass-balance derivation as above. Note that the unanchored 1859→1861 balance yields `244.8m lb` vs. Arnold's observed `279.2m lb` (~12% gap), likely reflecting differences between Board of Trade calendar-year customs weights and spinner/transit stock boundaries.
3. **`liverpool_cotton_price_surat.yaml` — Year 1821 (`9.875 d/lb`, `confidence: medium`):**
   Transcribed directly from the original print scan of James A. Mann (1860), Table No. 2, p. 95 (`9 7/8 d`). This is unusually close to (and slightly above) Mann's US Uplands average for 1821 (`9 1/2 d`), whereas Surat normally traded at a 20–35% discount. It may reflect a contemporary typesetter error in Mann (e.g., `6 7/8` inverted to `9 7/8`) or a different East India grade; worth checking against Tooke's *History of Prices* or Ellison's Table I.
4. **`raw_cotton_imports_by_origin.yaml` — `egypt` breakdown for 1815–1857 (`confidence: medium`):**
   Before 1858, Board of Trade customs returns (as reproduced in Mann 1860 Table 12, p. 113) reported Egypt inside a combined "Mediterranean" column (which also included Ottoman/Smyrna cotton). By 1858—the first year Egypt was broken out separately—Egypt was 99.96% of the combined Mediterranean total (`38,232,320 lb` vs. `15,792 lb` for Mediterranean excl. Egypt), but in the early 1815–1822 period (before Muhammad Ali's Jumel cotton boom) the Mediterranean column was predominantly Levantine/Turkish rather than Egyptian.
5. **`lancashire_cotton_employment_1860_1866.yaml` — Nov 1861 baseline `full_time: 533,950` and `lancashire_poor_relief_1860_1866.yaml` — Nov 1861 `total_relieved: 47,537` (`confidence: medium`):**
   While the 31 monthly `out_of_work` figures (Nov 1862–May 1865) and 36 monthly `total_relieved` figures (June 1862–May 1865) were verified verbatim from John Watts (1866), pp. 227–229, the Maclure summary benchmarks (`full_time`, `short_time`, and the Nov 1861 row) were verified from secondary reproductions of Henderson (1934) / Maclure's table rather than directly from a physical print of Henderson's Appendix. All 1862–1865 `out_of_work` and `relieved` overlaps match Watts (1866) within 0.6%, giving high confidence in the summary table, but the Nov 1861 row should be spot-checked against Henderson (1934) Appendix directly.

---

## 4. Open Questions for the Claude Research Team

1. **"Union and Mitchell Relief Fund" in `tasks.md` T1 Deliverable 2:**
   The brief lists *"the Union and Mitchell Relief Fund, and the Public Works (Manufacturing Districts) Act 1863."* In the historical record of the Cotton Famine, the major legislative and charitable relief mechanisms were the **Union Relief Aid Act (August 1862)**, the **Mansion House Relief Fund (London)**, and the **Manchester Central Executive Relief Committee** (chaired by Lord Derby, Hon. Sec. J.W. Maclure). We could not identify a "Mitchell Relief Fund" in Watts (1866), Arnold (1864), or Henderson (1934)—was "Mitchell" a typographical slip for **Mansion House** (or **Manchester Central**), or is there a specific local Lancashire fund you wanted tracked? We documented the Union Relief Aid Act, Mansion House Fund, and Central Executive Relief Committee in `events.yaml` rather than guessing.
2. **Ellison (1886) Fold-Out Statistical Table I (Direct UK Port Stocks 1858–1866):**
   If the Claude Research team has access to a print/library copy of B.R. Mitchell's *British Historical Statistics* (1988) or Thomas Ellison's unfolded Statistical Table I (1886), could you check whether you prefer replacing our 1860/1862–1866 mass-balance estimates in `uk_raw_cotton_stocks_1858_1866.yaml` with Ellison's direct port-only Dec 31 bale counts (or keeping both port-only bales and UK total mass-balance lbs as separate breakdowns)?
3. **Schema Extensions for Monthly Observations and Non-Listed Standard Units (`schemas.md` v1):**
   - For monthly series (`liverpool_cotton_price_monthly_1860_1866.yaml`, `lancashire_cotton_employment_1860_1866.yaml`, `lancashire_poor_relief_1860_1866.yaml`), we kept `year` as an integer and added `month` (integer 1–12) and `date` (ISO string `"YYYY-MM"` or `"YYYY-MM-DD"`) so parsers expecting `year` still succeed while preserving exact dates. Does this match Engine/Data-loader expectations?
   - For compound/unlisted `unit_normalised` values, we used `d/kg` for raw cotton prices (combining `schemas.md`'s standard pence and kilograms), `metres` for exported cloth length (since `km` for cloth yards is awkward), and `count` for spindles/looms/persons. Please confirm if you want `km` or `d/lb` instead.
4. **Separate vs. Combined Series Files (`events.yaml` / `debates.yaml`):**
   We placed T1 events and debates directly in `data/history/events.yaml` and `data/history/debates.yaml` per `schemas.md` §5–6 (assuming T2–T4 will append to them cleanly on sequential PRs). Confirm if you prefer per-task files (e.g., `events/t1_cotton.yaml`) instead.
