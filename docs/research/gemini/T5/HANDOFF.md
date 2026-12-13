# Task T5 Handoff: British City and Town Populations, 1770–1914

*From: Gemini Research Team | Branch: `gemini/T5` | Date: 2026-12-12*

---

## 1. What We Delivered

All files reside strictly within `data/history/` and `docs/research/gemini/T5/` and validate with **0 errors** via `python tools/validate_data.py`.

### Machine-Readable Data (`data/history/`)
- **25 Individual City & Town Series (`data/history/series/city_population_<id>.yaml`):**
  Every single one of the 20 places specified in `tasks.md` T5 Deliverable 2, plus 5 Top-20 additions (`edinburgh`, `portsmouth`, `plymouth`, `sunderland`, `cardiff`) covering the Top 20 British cities in 1801, 1851, and 1911:
  - `london` (3 breakdowns: `administrative_county_metropolis`, `greater_london`, `city_of_london`)
  - `manchester` (3 breakdowns: `manchester_and_salford`, `manchester_cb`, `salford_cb`)
  - `birmingham`, `liverpool`, `sheffield`, `leeds`, `potteries` (Stoke-on-Trent & Six Towns), `coalbrookdale` (Madeley Parish, Shropshire), `bristol`, `glasgow`, `newcastle`, `bradford`, `nottingham`, `leicester`, `hull`, `bolton`, `oldham`, `preston`, `merthyr_tydfil`, `norwich`, `edinburgh`, `portsmouth`, `plymouth`, `sunderland`, `cardiff`.
  - Every file includes decennial 1801–1911 census observations (12/12 censuses per place), pre-1801 benchmarks explicitly typed `type: estimate` with method stated, and explicit boundary-unit & boundary-change notes.
- **National Totals (`data/history/series/uk_national_population_1770_1911.yaml`):**
  Exact 1801–1911 decennial Census totals for `great_britain`, `england_and_wales`, `england`, `wales`, and `scotland` (sum-checked to the last person) plus Wrigley & Schofield (1981) 1771/1781/1791 England estimates and Flinn (1977) 1771 Scotland estimate.
- **Demographic Components (`data/history/series/uk_urban_demographic_components_1851_1911.yaml`):**
  Exact official Registrar-General decadal `births`, `deaths`, `natural_increase`, and `net_migration` for England & Wales, London Registration County, and Lancashire Registration County in 1891–1901 (1901 Census Summary Table XVII) and 1901–1911 (1911 Census Summary Table 25), plus earlier 1851–1881 London, Manchester, and Liverpool net-migration estimates from Cairncross (1949), Lawton (1968), and Woods (2000).
- **Debates (`data/history/debates.yaml`):**
  Appended 2 balanced multi-position debates (`urban_penalty_and_mortality` and `pre_1801_urban_population_estimates`) alongside existing T1 debates.

### Research Dossier (`docs/research/gemini/T5/`)
- `dossier.md` — National & 25-city comparative tables, classic boundary-trap guide (London, Manchester/Salford, Birmingham Nov 1911, Potteries 1910, Glasgow 1912), demographic components synthesis, and simulation design hooks.

---

## 2. Primary Sources Directly Verified

- **1861–1911 England & Wales cities:** Transcribed directly from original JPG scans of *Census of England and Wales, 1911: Summary Tables* (Cd. 7929, 1915), Table 14, pp. 64–65 (consistent 1911 County Borough boundaries).
- **1851 England & Wales cities:** Transcribed from *Census of England and Wales, 1901: Summary Tables* (Cd. 1523, 1903), Table XIV, pp. 102–103 (consistent 1901 County Borough boundaries).
- **1801–1831 Great Britain cities & Madeley parish:** Transcribed from *Comparative Account of the Population of Great Britain, 1801, 1811, 1821, and 1831* (Parliamentary Papers HC 348, 1831).
- **1801–1911 Glasgow & Edinburgh:** Transcribed verbatim from *Census of Scotland, 1911: Vol. I* (Cd. 6097, 1912), Table VI.
- **1801–1911 National totals:** Verified verbatim from *Census of England and Wales, 1911: Summary Tables*, Tables 1 & 93, and Cheshire (1854), Table IV.
- **1891–1911 Births, Deaths, Natural Increase, Net Migration:** Verified verbatim from *Census 1901 Summary Tables* Table XVII (pp. 108–110) and *Census 1911 Summary Tables* Table 25 (pp. 80–81).
- **Pre-1801 local counts:** John Aikin (1795) 1773 enumerations for Manchester & Salford (`27,246`) and Liverpool (`34,407`); Sir F.M. Eden (1797) 1790 Liverpool (`55,732`) & 1775 Leeds township (`17,117`).

---

## 3. Five Lowest-Confidence Items (Priority Audit Targets)

1. **`uk_urban_demographic_components_1851_1911.yaml` — `manchester_and_salford_net_migration` (1861: `+28,000`) and `liverpool_and_west_derby_net_migration` (1861: `+45,000`) (`type: estimate`, `confidence: low`):**
   While our 1891–1901 and 1901–1911 England & Wales, London, and Lancashire counts are exact Registrar-General figures, the 1851–61 city-level net-migration figures for Manchester & Liverpool are rounded scholarly estimates from secondary summaries of Lawton (1968) and Cairncross (1949) rather than directly transcribed from the 1851–60 Registrar-General Decennial Supplement.
2. **Pre-1801 small-town estimates (`city_population_coalbrookdale.yaml`, `bradford`, `oldham`, `merthyr_tydfil`, `cardiff`, `portsmouth`, `plymouth`, `sunderland`, `potteries` — c. 1770, `type: estimate`, `confidence: low`):**
   No local house-to-house enumerations survived for c. 1770 in these towns; figures are ±15–25% historical reconstructions from Chalklin (1974), Trinder (1973), Weatherill (1971), and Daunton (1977).
3. **`city_population_coalbrookdale.yaml` — 1841–1911 Madeley Civil Parish (`observed`, `high` via VCH Shropshire Vol. XI):**
   Because Madeley remained a small civil parish (<10,000) excluded from 1901/1911 Summary Table 14 (which covers towns >50,000), 1841–1911 figures rely on Victoria County History Shropshire Vol. XI / Vision of Britain census tabulations rather than our locally downloaded 1901/1911 Summary volumes (1801–1831 were directly verified in HC 348).
4. **1841–1851 Boundary Transitions (`bradford`, `sunderland`, `nottingham`, `potteries`, `plymouth`, `newcastle`):**
   1801–1841 figures come from ancient parish/township/pre-extension borough returns, whereas 1851–1911 come from consistent 1901/1911 County Borough boundaries in Table XIV/14. Every transition is explicitly documented in each file's `notes` so the simulation does not treat an administrative annexation (e.g. Bradford 1847/1882/1899 or Sunderland incorporating Bishopwearmouth) as instantaneous organic population growth.
5. **`city_population_london.yaml` — `greater_london` 1801 (`1,096,784`) & 1841 (`2,207,653`) (`type: estimate`, `confidence: medium`):**
   Back-cast reconstructions of the ~693 sq mi Metropolitan Police District boundary prior to its 1851–1911 census tabulations.

---

## 5. Round 2 Audit Response (`docs/research/audits/gemini-T5-2026-12-12.md`)

All blocking and non-blocking items from Claude's Round 1 audit of PR #28 have been resolved:

### Blocking Item Resolved — Consistent-Boundary Breakdowns (1801–1911)
Every flagged city (plus Hull and Edinburgh, which also showed pre-1851 boundary breaks) now provides a **break-free consistent-boundary breakdown across 1801–1911** alongside an `as_enumerated` breakdown with explicit `BOUNDARY CHANGE` notes, following the `london` / `manchester` multi-breakdown model and sourced directly from *Census of England and Wales, 1861, Vol. III, General Report* (uniform 1801–1861 Principal Boroughs table), parish abstracts, and *Census of England and Wales, 1911, Summary Tables* (consistent 1911 C.B. boundaries):
- **`bradford`:** `consistent_1911_cb` (1851–1911 observed 1911 C.B.; 1801–1841 anchored to Bradford Ancient Parish scaled by 1851 overlap `139,929 / 149,543`, `type: estimate`) + `borough_1847_1861` (exact observed 4-township borough `13,264 → 106,218`) + `as_enumerated`.
- **`sunderland`:** `consistent_1911_cb` (1801–1841 exact observed Parliamentary Borough minus Southwick township `24,369 → 52,006`, joining 1851–1911 Sunderland C.B. `64,720 → 151,159`) + `parliamentary_borough_1861` + `as_enumerated`.
- **`plymouth`:** `consistent_three_towns_1914` (exact observed sum of Plymouth + Devonport/Stoke Damerel + East Stonehouse `43,194 → 208,819`, amalgamated 1914) + `consistent_plymouth_cb` (Plymouth Borough alone `16,040 → 112,030`) + `as_enumerated`.
- **`newcastle`:** `consistent_1911_cb` (1861–1911 observed 1911 C.B. incl. 1904 annexations; 1801–1851 scaled from uniform 1835–1901 Borough at 1861 overlap `117,876 / 109,108`) + `consistent_1901_cb` (exact observed `33,048 → 215,328`, excl. Gateshead) + `as_enumerated`.
- **`potteries`:** `consistent_1911_cb` (1861–1911 observed Federated Stoke-on-Trent C.B. `110,886 → 234,534`; 1801–1851 scaled from Six-Towns Parliamentary Borough at 1861 overlap `110,886 / 101,207`) + `parliamentary_borough_1861` (exact observed `23,278 → 101,207`) + `as_enumerated`.
- **`bolton`:** `consistent_1911_cb` (1851–1911 observed 1911 C.B. `77,806 → 180,851`; 1801–1841 anchored to Bolton-le-Moors Parish scaled at 1851 overlap `77,806 / 86,660`) + `borough_1838_1861` (exact observed `17,966 → 70,395`) + `as_enumerated`.
- **`nottingham`:** `consistent_1911_cb` (1801–1841 exact parish-recomputed sum of Old Borough + Radford + Basford + Sneinton + Lenton + Bulwell `36,290 → 86,268`, joining 1851–1911 extended C.B. `98,911 → 259,904`) + `old_borough_1861` + `as_enumerated`.
- **`hull`:** `consistent_1911_cb` + `borough_1861` (removing the spurious 1801→1811 dip) + `as_enumerated`.
- **`edinburgh`:** `consistent_edinburgh_excl_leith` (exact observed `67,288 → 320,318`, removing the fake 1841→1851 drop when Leith was separated) + `as_enumerated`.

### Non-Blocking Items Resolved
- **Pre-1801 estimates:** Every pre-1801 observation across all 25 city files now states the explicit estimation method, local count / house-count multiplier / parish-register basis, and source in `notes`.
- **Coalbrookdale proxy caveat:** `city_population_coalbrookdale.yaml` explicitly notes in both top-level `notes` and 1801/1851/1861 observations that Madeley parish understates the wider Ironbridge Gorge / East Shropshire industrial district (Madeley Registration District = 27,627 in 1851, 30,395 in 1861).

### Verification
- `python tools/validate_data.py` against current `origin/main` (`484a639`): **0 error(s)**, **0 duplicates** across all 25 city series.
- Growth-rate scan across every `consistent_*` breakdown confirms **zero spurious boundary jumps or drops** between 1801 and 1911.
