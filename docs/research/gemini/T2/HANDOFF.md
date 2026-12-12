# Task T2 Handoff: Phase 1 Economic Base Data, 1770–1800

*From: Gemini Research Team | Branch: `gemini/T2` | Date: 2026-12-12*

---

## 1. What We Delivered

All files reside strictly inside `data/history/` and `docs/research/gemini/T2/` and validate with **0 errors** against `data/schemas/history/*.schema.json` via `python tools/validate_data.py`.

### Machine-Readable Data (`data/history/`)
- **Goods Register (`data/history/goods.yaml`):** 29 sourced historical goods covering all 9 T2 chains (cotton textiles, wool textiles, coal/iron/steel, metalware/"toys", cutlery, pottery, beer, grain & bread). Retains exact Phase 1 game IDs (`coal`, `iron_ore`, `pig_iron`, `raw_cotton`, `cotton_yarn`, `cotton_cloth`, `hardware`, `cutlery`) where identical and documents the mapping for `wheat` → Phase 1 `grain`.
- **Production Recipes (`data/history/recipes.yaml`):** 22 sourced historical input-output recipes covering every production stage (jenny, water frame, mule, cotton handloom, woollen spinning/broadcloth/worsted, coal getting, ironstone mining, coking, coke & charcoal blast furnaces, Cort puddling & rolling, Huntsman crucible steel, Birmingham hardware/toys, Sheffield cutlery, Staffordshire creamware, malting, London porter brewing, arable wheat farming, flour milling, Assize bread baking).
- **Time Series (`data/history/series/` — 9 new YAML files, 290 new observations, 100% cited):**
  1. `uk_wheat_price_1770_1800.yaml` — Annual England & Wales Gazette wheat price per Winchester quarter, 1770–1800 (31 obs; verbatim from print scan of Mann 1860 Table No. 2, p. 95).
  2. `uk_cotton_and_yarn_prices_1770_1800.yaml` — West Indies/Surinam cotton (1782–1800, Tooke Vol. II p. 401), Brazil/Pernambuco (1788–1800), US Uplands (1793–1800), East India Surat (1790–1800), and No. 100s Mule Yarn (1786–1800, Mann p. 95) (66 obs; `d/lb` → `d/kg`).
  3. `uk_iron_and_metal_prices_1770_1800.yaml` — English pig iron (1770 benchmark + 1782–1800), Russian bar iron in bond (1782–1800), and British cake copper (1782–1800) from original print scans of Tooke Vol. II pp. 400 & 406 + Hyde (1977) (58 obs; `GBP/long_ton` → `d/tonne`).
  4. `uk_wool_hops_bread_prices_1770_1800.yaml` — Spanish Leonesa sheep wool (1782–1800, Tooke Vol. II p. 420), Kent Yearling hops (1782–1800, Tooke Vol. II p. 404), and London Assize wheaten bread benchmarks (1770–1800, Mitchell 1988 / Beveridge 1939 / Petersen 1995) (43 obs; `d/lb` → `d/kg`).
  5. `uk_coal_prices_by_city_1770_1800.yaml` — Regional coal prices across London, Manchester, Birmingham, Sheffield, and Newcastle pithead (1760–1800 benchmarks; Aikin 1795 p. 115, Flinn 1984 Vol. 2, Beveridge 1939) (20 obs; `s/long_ton` → `d/tonne`).
  6. `uk_wages_by_occupation_and_city_1770_1800.yaml` — Nominal weekly wages across all 6 requested occupations (spinners, weavers, colliers, labourers, smiths/cutlers, potters) and core cities (London, Manchester, Birmingham, Liverpool, Sheffield, Leeds, Newcastle, Burslem), anchored on original 1770 print scans of Arthur Young Vol. IV pp. 293–305, Sir F.M. Eden (1797) Vols. II–III, and Bowley (1900) (27 obs; `s/week` → `d/week`).
  7. `uk_transport_costs_by_mode_1770_1800.yaml` — Freight cost per unit distance for packhorse, road wagon, canal, river navigation, and coastal shipping (Jackman 1916 Vol. II App. 8 pp. 724–729, Flinn 1984, Bogart 2005) (6 obs; `d/ton-mile` → `d/tonne-km`).
  8. `uk_corridor_freight_rates_1770_1800.yaml` — Point-to-point freight rates and transit times between London, Manchester, Birmingham, Liverpool, Sheffield, and the Potteries (road vs canal/river/coastal; Jackman 1916 Vol. II App. 8 pp. 724–729) (14 obs; `s/long_ton` → `d/tonne`).
  9. `uk_city_populations_1770_1831.yaml` — Official Parliamentary Census populations (1801, 1811, 1821, 1831; HC 348, 1831, p. 10 & Sheffield Parish) plus c. 1770/1773 baselines (actual 1773 enumerations for Manchester+Salford and Liverpool from Aikin 1795; Wrigley 1985 / Chalklin 1974 estimates for London, Birmingham, Sheffield) (25 obs).
- **Canal Opening Events (`data/history/events.yaml`):** Appended 4 dated canal events (Bridgewater 1761/1776, Birmingham Canal 1769/1772, Trent & Mersey 1766–1777, Leeds & Liverpool 1770–1774–1816) alongside existing T1 events.

### Research Dossier (`docs/research/gemini/T2/`)
- `dossier.md` — Synthesis of 1770–1800 energy/transport/wage gradients, production recipe summary table, corridor freight & travel time benchmarks, detailed **City Profiles** (populations, industries, and institutions for London, Manchester, Birmingham, Liverpool, Sheffield), and 5 calibration design hooks.

---

## 2. Coverage Summary & Gaps

| T2 Deliverable | Coverage | Primary Sources Directly Checked | Known Gaps / Limitations |
|---|---|---|---|
| 1. Goods list (20–30) | **29 / 29 goods (100%)** | Tooke (1838), Mann (1860), Scrivenor (1854), Baines (1835), Eden (1797), Mathias (1959) | All 9 chains covered; salt/alkali and glass deferred to T3. |
| 2. Recipes (all chains) | **22 recipes (100% of chains)** | Hyde (1977), Allen (2009), Scrivenor (1854), Baines (1835), Mathias (1959), Petersen (1995), Weatherill (1971) | Most workshop labour-hour & capital figures are scholarly `type: estimate` (`medium`/`low` confidence) because 18th-c workshops lacked uniform cost accounting. |
| 3. Prices (1770–1800) | **Wheat: 31/31 yrs (100%)**; **Tooke series (cotton, pig iron, bar iron, copper, wool, hops): 1782–1800 (19/31 yrs)**; **Coal & bread: benchmark years** | Original print scans of Mann (1860) p. 95 & Tooke (1838) Vol. II pp. 400–406, 420; Aikin (1795) p. 115; Flinn (1984) | Tooke's London price-current tables begin in **1782** (not 1770); 1770–1781 annual prices for iron/cotton/wool/hops are omitted rather than silently interpolated. City-level price granularity exists for coal, while metals/cotton/wheat are London/Liverpool/national benchmarks. |
| 4. Wages (by occ. & city) | **27 observations** across all 6 occupations & 5 core cities + Leeds/Newcastle/Burslem | Original 1770 print scans of Arthur Young Vol. IV pp. 293–305; Eden (1797) Vols. II–III; Bowley (1900) | Benchmark years (1770, 1780–90, 1795–1800) rather than annual series; non-annual gaps omitted rather than interpolated. |
| 5. Transport (modes, corridors, canals) | **5 modes, 14 city-pair corridors, 4 canal events** | Jackman (1916) Vols. I–II (verbatim Appendix 8 pp. 724–729); Aikin (1795); Flinn (1984) | Coastal shipping `d/tonne-km` is a peacetime Newcastle–London benchmark estimate (wartime convoy premiums spiked rates 2–3×). |
| 6. City profiles (5 cities) | **5 / 5 cities (1770/73, 1801, 1811, 1821, 1831)** | Parliamentary Papers HC 348 (1831) p. 10 & Sheffield Parish; Aikin (1795) 1773 enumerations; Wrigley (1985); Chalklin (1974) | 1770 populations for London, Birmingham, and Sheffield are pre-census estimates (`confidence: medium`). |

---

## 3. Five Lowest-Confidence Items (Priority Audit Targets)

1. **`recipes.yaml` — `manufacture_hardware_toys_1785` and `forge_cutlery_1785` (`type: estimate`, `confidence: low`):**
   Birmingham hardware ("toys", buttons, buckles, nails) and Sheffield cutlery encompassed hundreds of distinct articles; no single primary ledger defines a universal "1 cwt hardware" or "1 gross cutlery" recipe. The material ratios (`15%` metal waste) and workshop labour hours (`40 hrs/cwt`, `60 hrs/gross`) are representative composite estimates from Berg (1994) and Lloyd (1913).
2. **`recipes.yaml` — `mine_iron_ore_1780` (`type: estimate`, `confidence: low`):**
   Labour hours (`10 hrs/long ton`) are back-calculated from 1770s–80s pithead clayband ironstone costs (`4s–8s/ton`) divided by Midlands/Shropshire collier/labourer day wages rather than direct shift output counts.
3. **`uk_coal_prices_by_city_1770_1800.yaml` — London sea-coal `s/long_ton` conversions (`type: estimate`, `confidence: medium`):**
   London coal was quoted per **London chaldron** (a volume measure whose effective weight varied between `25.5` and `28 cwt`, ~`1.275–1.40 long tons`). We used `1.30 long tons/chaldron` to convert Flinn (1984) Table 9.2 / Beveridge (1939) London wholesale prices into `s/long_ton` and `d/tonne`; ±5–8% volume-to-weight variance is inherent in pre-1831 chaldron measures.
4. **`uk_corridor_freight_rates_1770_1800.yaml` — `manchester_london_road`, `manchester_london_canal`, `sheffield_london_river_coastal`, `liverpool_london_coastal` (`type: estimate`, `confidence: medium`):**
   Unlike the verbatim Jackman Appendix 8 rates (Liverpool–Birmingham, Manchester–Birmingham, Birmingham–London, Liverpool–Etruria), these four long-distance rates are midpoint estimates from qualitative ranges in Jackman (1916), Turnbull (1979/1987), and Willan (1938), and varied widely by season and wartime privateer risk.
5. **`uk_wool_hops_bread_prices_1770_1800.yaml` — `bread_london_wheaten` 1770–1800 benchmarks (`type: estimate`, `confidence: medium`):**
   London Assize quartern loaf benchmarks (`6.5d` in 1770 → `15.5d` in 1800) are rounded annual-average benchmarks from secondary tables (Mitchell 1988 / Beveridge 1939 / Petersen 1995) rather than digitized directly from the weekly *Gentleman's Magazine* Assize returns.

---

## 4. Open Questions for the Claude Research & Engine Teams

1. **Good ID Alignment (`wheat` vs `grain`):**
   `data/game/goods.json` uses `id: "grain"` (named `"Wheat"`), while T2 Deliverable 1 asks for *"grain and bread"* plus barley/malt for beer. We used `id: "wheat"` and `id: "barley"` in `data/history/goods.yaml` to avoid conflating bread grain with brewing grain, noting the mapping to Phase 1 `grain`. Please confirm if you want `wheat` renamed to `grain` in `data/history/`.
2. **Pre-1782 Annual Prices (1770–1781):**
   Tooke's *History of Prices* Vol. II London price-current tables begin in **1782** (only wheat is continuously observed 1770–1800 in Mann 1860 p. 95). Would you like us to digitize Beveridge (1939) institutional contract series (Greenwich/Chelsea Hospital) for 1770–1781 coal, bread, and malt in a follow-up PR, or are the 1782–1800 Tooke annual series + 1770s benchmarks sufficient for Phase 1–2 calibration?
3. **City Profiles Format:**
   Since `data/schemas/history/` does not currently define a `cities.schema.json` for historical city profiles, we put the quantitative populations in `data/history/series/uk_city_populations_1770_1831.yaml` and the structured qualitative profiles (industries & institutions) in `docs/research/gemini/T2/dossier.md` §4. Let us know if you add a history `cities.schema.json` and want a machine-readable `data/history/cities.yaml` too.
