# T15 Research Dossier: UK Motor Cars & Late-Era Frontier Inputs (1870–1914)

**Task:** Batch 2 — `T15` (Motor cars and late-era inputs, 1896–1914)
**Date:** 2026-12-13
**Author:** Gemini Research Team
**Branch:** `gemini/T15`

---

## 1. Critical Calibration Finding: The "5,700 Cars in 1913" Benchmark Error

`docs/plan/handoff/gemini/tasks.md` flagged the game's `~5.0k` cars vs a `5.7k` historical benchmark for a check (`T15 item 1`). Checking primary Board of Trade trade tables against S.B. Saul (*Business History*, 1962), Roy Church (1994), the 1907 Census of Production, and SMMT statistics reveals a **major benchmark mix-up**:

- **Actual 1913 UK motor vehicle production was `~34,000` vehicles** (`~25,000` private cars + `~9,000` commercial vehicles — Saul 1962, pp. 22–44; Church 1994; SMMT).
- Ford's Trafford Park (Manchester) assembly plant **alone** produced **`6,139–7,310` Model Ts in 1913**, followed by Wolseley (`~3,000`), Humber (`~2,500`), Rover (`~1,800`), Sunbeam (`~1,700`), and Austin (`~1,500`) across `~100–115` active UK makers.
- **Where did `5,700` come from?** Official **Board of Trade *Statistical Abstract for the UK* No. 62 (1900–1914), Table 38** shows UK **imports of complete foreign motor cars** were `5,378` (1904), `5,622` (1905), and **`5,776`** (1906) — and `~6,820` complete cars (+ `~7,958` chassis) in 1913! Thus `~5,700` matches **1906 complete-car imports** (or ~1904 domestic output of `~5,000`), NOT 1913 domestic production (`~25,000` cars / `~34,000` total vehicles).

---

## 2. UK Motor Vehicle Output, Trade, Prices & Registrations (1896–1914)

Recorded in [`uk_motor_industry_and_registrations_1896_1914.yaml`](../../../../data/history/series/uk_motor_industry_and_registrations_1896_1914.yaml):

| Year | UK Total Output (Vehicles) | UK Complete Cars Imported (BoT) | BoT Imported Car Avg CIF Price (£) | Typical UK Retail Car Price (£) | GB Private Cars Registered (Mitchell/SMMT) |
|---:|---:|---:|---:|---:|---:|
| 1896 | ~50 | — | — | — | — |
| 1900 | ~175 | — | — | — | — |
| 1904 | ~5,000 | **5,378** | **£386.83** | £350–£650 | **8,465** |
| 1906 | — | **5,776** | **£430.47** | — | — |
| 1907 | **~12,000** (10.3k cars, 1.7k comm.) | — | — | — | — |
| 1908 | ~10,500 (shakeout) | — | **£362.81** | — | **40,902** |
| 1910 | ~14,000 | — | **£318.86** | — | **53,169** |
| 1911 | ~19,000 (Ford UK opens) | — | **£253.46** | — | — |
| 1912 | ~23,200 | — | **£247.75** | — | — |
| **1913** | **~34,000** (25k cars, 9k comm.) | ~6,820 (+7,958 chassis) | **£254.91** | **£250–£350** (Ford T £135) | **105,734** |
| 1914 | — | — | **£247.14** | — | **132,015** |

- **Industry structure (Saul 1962):** Over 200 firms entered between 1896 and 1914; ~50% failed during the **1906–1910 shakeout**; ~113 firms operated in 1913 employing `~90,000–100,000` workers (up from `~34,000` in the 1907 Census of Production).
- **Price compression:** Official BoT CIF imported-car prices fell **`-32%`** between 1908 (`£362.81`) and 1912–1914 (`£247.14`) as American mass-produced vehicles entered Britain, forcing British craft makers to cut touring-car prices toward `£175–£300`.

---

## 3. Late-Era Frontier Raw Materials: Prices & UK Import Volumes (1870–1914)

Resolves the TODO in `docs/research/claude-takeover/T4-supply-chains.md`. All four commodities are extracted from **Board of Trade *Statistical Abstracts for the UK*** (Nos. 26, 37/39, 49, 62 — Tables 38, 39, 54, 55) plus **Bank of England Millennium Dataset Sheet `A47` Col 21** (BP Statistical Review US average crude oil price) and recorded in [`uk_late_era_inputs_prices_and_imports_1870_1914.yaml`](../../../../data/history/series/uk_late_era_inputs_prices_and_imports_1870_1914.yaml):

### A. Raw Rubber (Caoutchouc) — The 1910 Amazon Spike & 1913–14 Plantation Crash
- **Landed UK import price (`d/lb`, BoT SA UK Average Import Prices):**
  - 1875–1899 (wild Amazon Pará & West African): stable around **`18.8–32.5 d/lb`** (`£8.77–£15.16/cwt`).
  - 1900–1907 (early motor-tyre boom): climbed from **`29.16 d/lb`** (1900) to **`35.16 d/lb`** (1906).
  - **1910 Amazon Pará Price Shock:** UK all-rubber average nearly doubled to **`63.72 d/lb` (`5.31 s/lb`)** (fine hard Pará peaked at **150 d/lb [12s 6d]** in April 1910!).
  - **1911–1914 Malayan Plantation Supply Wave:** Plantations in Malaya & Ceylon overtook wild Amazon supply, driving UK average rubber prices down **`-60.6%`** to **`31.32 d/lb`** (1913) and **`25.08 d/lb`** (1914).
- **UK Gross Import Volumes:** Surged **24×** from **`2,892 tons`** (1861) → **`11,876 tons`** (1887) → **`25,664 tons`** (1900) → **`~70,285 tons`** (1913 gross; ~25,000 tons retained after London entrepôt re-exports).

### B. Petroleum (Crude Oil, Kerosene/Lamp Oil & Motor Spirit)
- **World Crude Oil (`$/bbl`, BoE `A47` Col 21 / BP):** Fell from **`$3.86/bbl`** (1870) to **`$0.61–$0.95/bbl`** (1880–1913) as Pennsylvania, Baku (Russia), Texas (1901), and Persian fields scaled up.
- **UK Lamp/Kerosene Import Price (`d/imp. gallon`, BoT):** Fell from **`9.62–13.74 d/gal`** (1875–77) → **`3.06–4.87 d/gal`** (1894–1909).
- **UK Motor Spirit / Petrol (`d/imp. gallon`, BoT Table 54):** First broken out in **1903** at **`5.40 d/gal`** CIF, rose to **`7.01 d/gal`** (1907), dipped to **`5.61 d/gal`** (1909, when Lloyd George's People's Budget imposed a **3d/gal petrol duty**), and jumped to **`~9.05 d/gal`** CIF by 1913 (`£3.80m` imported in 1913, `£4.30m` in 1914 — **3.8×** growth in 6 years!).
- **UK Total Petroleum Imports:** Expanded **14×** from **`33.9m gallons`** (1875) → **`105.1m gal`** (1890) → **`~488m gal`** (1913, incl. ~101m gal motor spirit and ~95m gal Admiralty/industrial fuel oil).

### C. Chilean Nitrate (Nitrate of Soda / Cubic Nitre)
- **UK Landed Import Price (`£/long ton`, BoT SA UK Nos. 49 & 62 — continuous 1887–1914 observed!):** Remarkably steady monopoly band **`£7.08–£11.08/ton`** (trough `£7.08` in 1897, peak `£11.08` in 1907, **`£10.58/ton`** in 1913, **`£10.01/ton`** in 1914) until Haber–Bosch synthetic ammonia (1913) broke Chile's monopoly after WWI.
- **UK Import Volumes:** Rose from **`56,625 tons`** (1870) → **`108,892 tons`** (1890) → **`140,926 tons`** (1913) → **`171,910 tons`** (1914 wartime munitions surge).

### D. Copper (Unwrought & Part Wrought)
- **London / UK Price (`£/long ton`, Schmitz 1979 & BoT SA UK No. 62):** Highly cyclical industrial metal — **`£84.5/t`** (1873 boom) → **`£44.1/t`** (1885) → **`£81.5/t`** (1888 Secrétan syndicate corner) → **`£40.4/t`** (1894 trough) → **`£100.0/t`** (1907 electrification peak!) → **`£56.82–£72.16/t`** (1908–1914; **`£70.31/t`** in 1913).
- **UK Unwrought Import Volumes:** Climbed from **`71,086 tons`** (1900) to **`~106,948 tons`** (1913, plus regulus/precipitate), driven by electric cables, dynamos, telephony, and motor-car radiators/wiring.

---

## 4. Known Gaps & Limitations
1. **Rubber `1908` price & Motor Spirit `1910–1912` price:** In `sa_1900_1914.txt` Table 54 OCR, the leftmost column (`1908`) of p. 265 and rightmost columns (`1910–1914`) of p. 263 were clipped; rather than interpolating silently, we omit `1908` for rubber and report `1913` motor spirit explicitly as an estimate derived from Table 39 value (`£3.803m`) / Annual Statement quantity (`~100.9m gal`).
2. **Pre-1907 UK motor output:** No official UK production census existed prior to 1907; 1896–1904 and 1908–1913 annual domestic production figures are standard SMMT / Saul (1962) / Church (1994) estimates (`type: estimate`, `confidence: medium`).
