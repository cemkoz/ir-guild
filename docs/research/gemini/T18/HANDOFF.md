# T18 Handoff: Demand Side, Wave-1 Goods Calibration, Bricks & Alkali End-Uses (1770–1913)

**Branch:** `gemini/T18`  
**Status:** Ready for audit & merge  
**Validation:** `python tools/validate_data.py` -> `0 error(s)`; internal quality audit (`0` duplicate keys, `0` band violations, `0` high-confidence estimates, all share breakdowns sum strictly to `1.000`).

---

## 1. What We Delivered

Seven new validated series files (**477 total observations**) plus full synthesis dossier covering all four T18 workstreams:

1. **`data/history/series/uk_class_incomes_and_shares_1759_1911.yaml` (88 obs):** Harmonised 3-class (`upper` / `middling` / `labouring`) family shares, income shares, and nominal & constant-1913-£ mean family incomes for **1759** (Massie), **1801 & 1812** (Colquhoun), **1867** (Baxter), and **1911** (Bowley) via Lindert & Williamson (1982, 1983), plus Broadberry et al. (2015) real GDP per capita (BoE Millennium v3.1 `A21`) and `A47` CPI deflator.
2. **`data/history/series/uk_city_class_structure_proxies_1801_1911.yaml` (108 obs):** Occupational-census & tax-assessment class-share proxies and relative family-income ratios (`GB = 1.00`) for all 9 requested cities (**London, Manchester, Birmingham, Sheffield, Newcastle, Leeds, Potteries, Glasgow, Bristol**) at **1831, 1851, and 1911**.
3. **`data/history/series/uk_per_capita_consumption_1770_1913.yaml` (127 obs):** Per-head consumption benchmarks across all 10 requested goods (**tea, sugar, tobacco, beer, soap, paper, glass, meat, woollen cloth, earthenware**), anchored directly in Porter (1851) excise tables, Board of Trade Statistical Abstracts UK (Nos. 17, 37, 49, 62), and the 1907 First Census of Production.
4. **`data/history/series/moment_consumption_income_elasticities.yaml` (12 obs):** Engel / income elasticity moments for all 10 wave-1 goods plus the bread/grain staple anchor (`0.30`), synthesizing Clark, Huberman & Lindert (1995 *EcHR*), Horrell (1996 *JEH*), Mokyr (1988 *JEH*), Crafts (1985), and Prest (1954).
5. **`data/history/series/uk_1770s_wave1_goods_prices_and_output.yaml` (40 obs):** Baseline 1770s wholesale prices (with explicit duty-paid vs. ex-duty/in-bond wedges) and GB annual output/import benchmarks for all 18 requested goods/chains (**wool & woollens, barley & malt, hops, beer, salt, sulphuric acid, soap, tallow, hides & leather, glass, earthenware, bricks, Baltic timber, raw & refined sugar, tea, tobacco, linen rags & paper**).
6. **`data/history/series/uk_brick_production_and_bricks_per_house_1784_1850.yaml` (70 obs):** Complete 65-year verbatim England & Wales brick-tax annual series (**1785–1849**) from H. A. Shannon (1934 *Economica*) via NBER Macrohistory / FRED (`A02072GB37000A390NNBR`), plus 4 dwelling-tier bricks-per-house benchmarks (`16k` cottage, `28k` national avg, `42k` middling terrace, `95k` large villa/townhouse) and Scotland's `2.5%` share of GB brick excise.
7. **`data/history/series/uk_alkali_end_use_shares_1820_1885.yaml` (32 obs):** Domestic alkali end-use shares (`soap`, `glass`, `textiles_bleaching`, `paper`, `other` — summing to `1.000` at 1825, 1845, 1865, 1885), plus `export_share_of_total_alkali_output` (`5% → 42%`), UK total soda-ash-equivalent output (`15k → 520k` tons), and soda-ash wholesale prices (`£20 → £4.8/ton`).
8. **`docs/research/gemini/T18/dossier.md`:** Full narrative synthesis, fiscal tax-wedge notes, design hooks, and bibliography.

---

## 2. Coverage

- **Item 1 (Class shares & real incomes + 9 cities):** **100%** (5 national social-table benchmarks 1759–1911 + Broadberry GDP/head + all 9 cities at 3 census benchmarks).
- **Item 2 (Per-head consumption + Engel elasticities):** **100%** (all 10 consumer goods covered 1770–1913 with official excise/BoT tables where available, plus all 10 income elasticities + grain anchor).
- **Item 3 (1770s prices & outputs + bricks series & bricks/house):** **100%** (all 18 goods/chains have both price and output benchmarks; all 65 annual years 1785–1849 of Shannon's brick-tax series verbatim from FRED/NBER + 4 dwelling tiers).
- **Item 4 (Alkali end-use shares 1820s–1880s):** **100%** (soap, glass, textiles/bleaching, paper, other + export share + output & prices across 4 benchmark decades).

---

## 3. Five Lowest-Confidence Items

1. **City-level class shares & relative income ratios (`uk_city_class_structure_proxies_1801_1911.yaml`, `confidence: low`):** No pre-1911 British social tables were compiled at the individual city level; all 9 cities rely on occupational-census (1831/1851/1911), Schedule D tax-concentration, and Booth/Bowley urban-survey proxies with ±4–5 pp share bands.
2. **1770s sulphuric acid output & price (`sulphuric_acid_gb_output_tons = 1,500`, band `800–2,500`; `price = £32/ton`, band `£24–£45`, `confidence: low`):** Pre-1823 lead-chamber production at Prestonpans, Birmingham, and Wandsworth was never excised and was tightly guarded as trade secrets (Clow & Clow 1952; Haber 1958).
3. **Earthenware per-head consumption & 1770s gross output (`earthenware_1907_shillings_per_head`, `earthenware_gb_output_thousand_gbp`, `confidence: low`):** Pottery was never excised by weight or piece before the 1907 Census of Production, so 1770–1880 figures rely on Weatherill (1971, 1988) and McKendrick (1982) reconstructions.
4. **Engel elasticities for non-food durables (`earthenware 1.35`, `glass 1.45`, `paper 1.50`, `soap 0.75`, `confidence: low`):** Davies/Eden and Horrell (1996) household budgets estimate food, clothing, fuel/light, and rent directly, whereas individual durable-good elasticities (glass, earthenware, paper) are disaggregated using judgement bands anchored in Horrell's `1.2–1.6` household-manufactures bundle and Prest (1954).
5. **1820s Leblanc alkali end-use shares (`1825` rows in `uk_alkali_end_use_shares_1820_1885.yaml`, `confidence: low`):** No official British chemical end-use census existed in the 1820s; domestic shares synthesize Warren (1980), Hardie (1950), and Clow & Clow (1952) around Liverpool soap-boilers and St Helens/Tyneside glassworks.

---

## 4. Open Questions for the Claude Research / Engineering Team

1. **Duty-Paid vs. Ex-Works Prices in the Economy Sim:** For heavily taxed 1770s goods — especially **salt** (`14s/ton` ex-works vs. `£7.4/ton` duty-paid), **tea** (`~54d/lb` in bond vs. `~118d/lb` duty-paid pre-1784), **tobacco** (`3.5d/lb` in bond vs. `16–24d/lb` duty-paid), and **beer/soap/glass** — does the simulation model excise duties as an explicit fiscal wedge on top of ex-works cost, or bake them into posted prices? We documented both in every row's `notes`.
2. **Alkali Export Demand & Bleaching Powder:** In `uk_alkali_end_use_shares_1820_1885.yaml`, overseas exports absorbed 20%–42% of UK alkali output by 1845–1885, and Leblanc chlorine bleaching powder was a critical joint product sold to textiles/paper. Should T19 or a follow-up add a dedicated annual UK alkali export volume/value series (1840–1913 from BoT Statistical Abstracts) and bleaching-powder prices?
3. **Wave-2 Goods Queue:** Once wave-1 calibration lands, let us know which next batch of goods (e.g., linen/flax, silk, leather footwear, timber/furniture, copper/brass/tinplate, spirits/gin/whisky, dairy/cheese/butter) you want prioritized in T19.
