# T15 Handoff — Motor Cars & Late-Era Frontier Inputs (1870–1914)

**Branch:** `gemini/T15`
**Validation:** `python tools/validate_data.py` -> `0 error(s)`
**Scope:** Strictly `data/history/series/` and `docs/research/gemini/T15/` (no code, schema, `data/game/`, or `docs/plan/` edits).

---

## Files Added

1. [`data/history/series/uk_motor_industry_and_registrations_1896_1914.yaml`](../../../../data/history/series/uk_motor_industry_and_registrations_1896_1914.yaml) — **38 observations**:
   - UK motor vehicle output (`1896–1913`: cars + commercial, Saul 1962 / Church 1994 / 1907 Census / SMMT), firms in operation (`~113` in 1913 after 50% shakeout), employment (`34k` in 1907 → `~95k` in 1913), typical UK car retail prices (`£450` in 1904 → `£275` in 1913; Model T `£135`).
   - Official Board of Trade complete-car imports (`5,378` in 1904 → `5,776` in 1906; `~6,820` + `7,958` chassis in 1913) and official CIF average import prices (`£386.83` in 1904 → `£247.14` in 1914, SA UK No. 62 Tables 38, 39, 54).
   - Official GB private car registrations under Motor Car Act 1903 (`8,465` in 1904 → `40,902` in 1908 → `53,169` in 1910 → `105,734` in 1913 → `132,015` in 1914, Mitchell 1988).
2. [`data/history/series/uk_late_era_inputs_prices_and_imports_1870_1914.yaml`](../../../../data/history/series/uk_late_era_inputs_prices_and_imports_1870_1914.yaml) — **207 observations** (resolving the TODO in `T4-supply-chains.md`):
   - **Raw Rubber (Caoutchouc):** Official BoT average landed import prices (`d/lb`, 1875–1914 — showing the **1910 Amazon spike to `63.72 d/lb`** and **1914 Malayan plantation crash to `25.08 d/lb`**) + UK import volumes (`2,892 tons` in 1861 → `~70,285 tons` gross in 1913).
   - **Petroleum:** Annual BP/BoE Millennium crude oil (`$/bbl`, 1870–1914), official BoT UK lamp/kerosene import prices (`13.74 → 3.75 d/gal`, 1875–1909), official BoT Motor Spirit / petrol prices (`5.40 → 7.01 → ~9.05 d/gal`, 1903–1913), and UK total petroleum imports (`33.9m → ~488m gallons`, 1875–1913).
   - **Chilean Nitrate (Nitrate of Soda / Cubic Nitre):** Continuous official BoT UK landed import prices (`1887–1914`: `£7.08–£11.08/ton`; `£10.58/t` in 1913) + official import volumes (`56.6k → 171.9k tons`, 1870–1914).
   - **Copper (Unwrought & Part Wrought):** London/UK prices (`1870–1914`: `£40.4/t` 1894 trough → `£100.0/t` 1907 electrical boom → `£70.31/t` 1913) + official UK unwrought import volumes (`71k → ~107k tons`, 1900–1913).
3. [`docs/research/gemini/T15/dossier.md`](dossier.md) — Detailed analysis, source citations, and calibration warning.

---

## Headline Calibration Warning for Playtest / Engine

- **Fix the `5,700` 1913 car benchmark!** Historical UK production in **1913** was **`~34,000` vehicles (`~25,000` private cars + `~9,000` commercial vehicles)**, NOT `5,700` (`5,776` was actually **1906 UK imports of complete foreign motor cars** in BoT SA UK Table 38). Ford UK's Manchester plant alone built `6,139–7,310` Model Ts in 1913. If the game is producing `~5,000` cars in 1913, it is still ~5× below true historical UK passenger-car output (`~25,000`).
- **Late-era supply shock events ready to model:** The **1910 Pará rubber price spike** (`+83%` annual UK average to `63.7d/lb`, April spot `150d/lb`) followed by the **1913–14 Malayan plantation price collapse** (`-61%`), the **1888 Secrétan copper corner** (`£44 → £81.5/t`), and the **1907 copper spike** (`£100/t`) are all directly measured in our new BoT series.
