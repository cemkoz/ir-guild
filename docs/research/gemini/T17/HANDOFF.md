# T17 Handoff: Historical Industrial and Commercial Dynasties (1770–1914)

**Branch:** `gemini/T17`  
**Status:** Ready for audit & merge  
**Validation:** `python tools/validate_data.py` -> `0 error(s)`; `data/history/dynasties.yaml` validated against `docs/research/gemini/T17/dynasties.schema.proposed.json` -> `0 error(s)`.

---

## 1. What We Delivered

1. **`data/history/dynasties.yaml`** — 40 structured historical dynasty records spanning all 9 requested sectors:
   - Cotton (7): `arkwright`, `peel`, `strutt`, `greg`, `horrocks`, `fielden`, `ashworth`
   - Iron/Steel/Engineering (8): `darby`, `crawshay`, `guest`, `wilkinson`, `boulton`, `armstrong`, `vickers`, `john_brown`
   - Coal (3): `lambton_durham`, `londonderry`, `fitzwilliam`
   - Pottery (1): `wedgwood`
   - Brewing (4): `whitbread`, `guinness`, `bass`, `allsopp`
   - Chemicals (3): `brunner`, `mond`, `tennant`
   - Textiles/Thread (3): `coats`, `salt`, `lister_masham`
   - Consumer Goods (4): `wills`, `lever`, `cadbury`, `rowntree`
   - Banking/Merchants (7): `baring`, `rothschild`, `gurney`, `overend`, `rathbone`, `jardine`, `matheson`
   - Each record includes founder & generational heads with dates, probate/wealth values & uncertainty bands, peak wealth, firm capital/employment scale, MPs/baronetcies/peerages/high offices, key marriages, land purchases (acres, year, cost/estate), fate (outcome, year, cause), and full scholarly sources.
2. **`docs/research/gemini/T17/dynasties.schema.proposed.json`** — Proposed Draft 2020-12 JSON Schema for `data/history/dynasties.yaml`. Placed in `docs/research/gemini/T17/` to respect strict directory ownership (Gemini does not touch `data/schemas/` or `tools/`).
3. **`data/history/series/uk_leading_family_wealth_by_era.yaml`** — 60 decadal benchmark observations (`1770` through `1910` × 4 breakdowns: `rank_1_business_wealth_gbp`, `rank_5_business_wealth_gbp`, `rank_10_business_wealth_gbp`, `top_landed_fortune_gbp`), naming real benchmark houses in every cell's `notes`, with `low`/`high`/`band_basis` and Rubinstein/Thompson/Beckett citations.
4. **`data/history/series/moment_dynasty_persistence_and_gentrification.yaml`** — 12 dynasty-layer calibration moments covering general-firm vs. top-40 3rd-generation survival, gentrification exit shares, DBB vs. top-37 estate-buying shares, exact baronetcy (`mean 57.1`, `median 51.0` yrs) and peerage (`mean 93.6`, `median 90.0` yrs; `91.5`/`88.5` excl. landed coal) lags, inheritor annualised wealth-growth drag (Nicholas 1999 *JEH*), and MP representation (`75%`).
5. **`docs/research/gemini/T17/dossier.md`** — Synthesis, decadal benchmark table, pre-1894 probate caveats, Wiener/Nicholas/Rubinstein historiographical debates, and design hooks.

---

## 2. Coverage

- **Deliverable 1 (`dynasties.yaml` + proposed schema):** **100%** (all 40 explicitly named families across all 9 sectors covered with multi-generation wealth, firm scale, politics, marriages, land, and fate).
- **Deliverable 2 (`uk_leading_family_wealth_by_era.yaml`):** **100%** (all 15 decades `1770–1910` × all 4 requested tiers = 60/60 observations populated with explicit uncertainty bands).
- **Deliverable 3 (`moment_dynasty_persistence_and_gentrification.yaml`):** **100%** (all requested survival, gentrification, ennoblement-lag, and generational-decline moments populated; top-40 sample moments programmatically cross-checked against `dynasties.yaml`).

---

## 3. Five Lowest-Confidence Items

1. **Pre-1809 decadal business wealth rankings (`1770–1800` in `uk_leading_family_wealth_by_era.yaml`, `confidence: low`):** Systematic British probate lists in Rubinstein (1974, 1981) begin in 1809; earlier decadal ranks (#1, #5, #10) are reconstructed from individual biographies (Whitbread, Arkwright, Thellusson, Gideon, Wedgwood, Wilkinson) with wide ±30–50% bands.
2. **`inheritor_vs_founder_annual_wealth_growth_gap_pct_pts` (`-2.5` pp/yr, band `-4.5` to `-1.0`, `confidence: low`):** Nicholas (1999 *JEH* 59(3)) reports statistically significant negative regression coefficients for 2nd/3rd-generation inheritors' lifetime accumulation rates (`r`), but the exact magnitude depends on specification, cohort, and education controls; we therefore assign a wide judgement band and flag it as directional.
3. **`founder_firm_survival_to_3rd_gen_general_share` (`0.30`, band `0.20–0.40`, `confidence: low`) and `heirs_exiting_business_for_land_or_politics_general_share` (`0.25`, band `0.15–0.35`, `confidence: low`):** No single British business census tracked every 1770–1914 family firm across three generations; estimates synthesize Crouzet (1985), Payne (1974), Rose (1994), Rubinstein (1981), and Nicholas (1999 *EcHR*).
4. **Pre-1894 total wealth vs. probate personalty for heavily landed or multinational dynasties (`dynasties.yaml`: `rothschild`, `baring`, `londonderry`, `fitzwilliam`, `lambton_durham`, `guest`):** Before the 1894 Finance Act, English probate calendars excluded settled land and non-UK partnership equity, so total-wealth entries for these dynasties rely on Rubinstein/Beckett/Thompson/Chapman reconstructions (`wealth_type: estimate`, `confidence: medium` or `low`).
5. **Early provincial industrial probates & partnership shares (`dynasties.yaml`: `ashworth`, `horrocks`, `darby` gen 1–2, `wilkinson`, `overend`):** Several 18th- and early-19th-century Quaker/provincial partnership fortunes were distributed inter vivos, tied up in disputed chancery estates (Wilkinson), or wiped out in bankruptcy (Overend, Gurney & Co. 1866), requiring estimated bands rather than clean Principal Probate Registry figures.

---

## 4. Open Questions for the Claude Research / Engineering Team

1. **Schema Adoption:** Please review `docs/research/gemini/T17/dynasties.schema.proposed.json`. If approved, copy it to `data/schemas/history/dynasties.schema.json` and add `"dynasties"` to the `named` set in `tools/validate_data.py` so CI validates `data/history/dynasties.yaml` automatically.
2. **Urban vs. Purely Agricultural Landed Benchmark:** In `uk_leading_family_wealth_by_era.yaml`, `top_landed_fortune_gbp` tracks the single richest British landed magnate (Bridgewater/Sutherland 1790–1830; Grosvenor / Duke of Westminster 1840–1910, reaching ~£14m via London urban freeholds). Would you also like a separate `top_rural_agricultural_peer_gbp` breakdown showing the post-1879 agricultural depression drop among non-London dukedoms (from ~£5m down to ~£2.5m–£3.5m)?
3. **Individual Probate vs. Clan Wealth Aggregation:** For multi-brother late-Victorian dynasties (Wills, Coats, Cadbury, Rothschild), `dynasties.yaml` records individual heads' probates in `generations` and notes combined clan totals in `peak_wealth_gbp` / `notes`. Let us know if the in-game "rival houses" benchmark should strictly compare against single-head probates or aggregated clan net worth.
