# T12c Handoff — Tech Thread Priority Additions

**Branch:** `gemini/T12c`
**Validation:** `python tools/validate_data.py` -> `0 error(s)` (all 4 new history series validated)
**Scope:** Strictly `data/history/series/` and `docs/research/gemini/T12c/` (no code, schema, `data/game/`, or `docs/plan/` edits).

---

## Files Added

1. [`data/history/series/uk_named_canal_and_railway_lines_1766_1845.yaml`](../../../../data/history/series/uk_named_canal_and_railway_lines_1766_1845.yaml) — **50 observations** covering all 10 named canals and early trunk railways requested for `data/game/lines.json` (Trent & Mersey, Oxford, Grand Junction Canal; Liverpool & Manchester, Grand Junction, London & Birmingham, Birmingham & Derby Junction, North Midland, Sheffield–Manchester/Woodhead, York & North Midland): Act year, opening year, length (miles), initial authorised capital (£), and actual capital to completion (£).
2. [`data/history/series/uk_railway_dividends_and_returns_1840_1900.yaml`](../../../../data/history/series/uk_railway_dividends_and_returns_1840_1900.yaml) — **104 observations**:
   - `railway_net_receipts_pct_paidup_capital` (45 observed years, 1854–1900, arithmetic-verified directly from Board of Trade *Statistical Abstracts for the UK* Nos. 13, 22, 37, 39, 49, 62; 1859 & 1868 omitted by BoT and not interpolated).
   - `railway_ordinary_dividend_rate_pct` (59 estimated years, 1840–1900, Gourvish 1980 / Campbell 2012 / Mitchell 1988).
3. [`data/history/series/uk_telegraph_and_cable_opening_dates_1839_1874.yaml`](../../../../data/history/series/uk_telegraph_and_cable_opening_dates_1839_1874.yaml) — **13 observed observations** covering domestic UK trunks (1839 GWR, 1847–1848 London–Birmingham/Manchester/Liverpool/Glasgow) and international submarine cables (Dover–Calais 1851, Atlantic 1858 brief / 1866 permanent, Bombay 1865 overland / 1870 direct submarine, Hong Kong/Shanghai 1871, Brazil Pará 1873 coastal / Pernambuco 1874 Europe link) for `links.json` `telegraphYear`.
4. [`data/history/series/uk_overseas_merchant_agency_costs_1800.yaml`](../../../../data/history/series/uk_overseas_merchant_agency_costs_1800.yaml) — **10 observations** detailing commission rates (2.5%–5.0%), correspondent setup costs (£0–£300), dedicated resident branch setup capital (£500–£10,000), and annual resident agent upkeep (£150–£1,000/yr) across Hamburg, New York, Bombay, Canton, and Pará.
5. [`docs/research/gemini/T12c/dossier.md`](dossier.md) — Full provenance tables, calibration takeaways, and known gaps.

---

## Headline Takeaways for Engine / Tech Thread

- **Railway dividends (`~8%` placeholder -> `~3.5%–5.0%`):** Official UK railway net return on paid-up capital never exceeded **`4.74%`** (1872 peak) between 1854 and 1900 (mean **`4.08%`**, falling to **`3.41%`** by 1900). Ordinary share dividends peaked around **`6.4%`** during the 1845 mania, crashed to **`2.8%`** in 1850, and averaged **`4.22%`** across 1840–1900. Early monopoly trunk lines (L&M, L&B, GJR) paid 7%–10% briefly before 1846, but an 8% flat railway dividend is roughly **2×** too high.
- **Line capital overruns (`1.44×`–`3.90×`):** Every named canal and railway exceeded its initial Act authorised capital (median **`1.91×`**). If `lines.json` uses a single capital requirement, use `actual_capital_gbp` (or model overruns via supplemental calls).
- **`telegraphYear` values for `links.json`:** Domestic UK `1847–1848`; Europe (Hamburg) `1851`; US (NY/New Orleans) `1866`; India (Bombay) `1870` (or `1865` overland); China (Hong Kong/Canton) `1871`; Brazil (Pará) `1874` (Europe cable live June 1874 after Dec 1873 coastal link).
- **Overseas agency cost (`£300 + £5/mo`):** Accurate for an **independent correspondent** *if* the game also charges `2.5%` (Hamburg/NY) to `5.0%` (Bombay/Canton/Pará) trade commissions. For a **dedicated salaried resident branch** that eliminates commissions, multiply setup to `£1,500–£3,000` and upkeep to `£25–£42/month` (`£300–£500/yr`).
- **T12c Item 4 status:** T12 Item 3 (all 37 `"claude-T3b"` technology methods) has already been completed and pushed on `gemini/T12-part2`; T15 Item 1 (motor output verification) will be handled on `gemini/T15` after T13 and T14.

---

## Audit & Provenance Checklist
- Every observation has an explicit `source` with author/table/page, `low`/`high`/`band_basis`, and `confidence: high` restricted strictly to `type: observed` primary records.
- Board of Trade railway arithmetic (`Gross − Working = Net`) verified for all 45 observed years; 4 OCR digit flips caught and fixed; official BoT omissions (`1859`, `1868`) documented and not silently interpolated.
- `python tools/validate_data.py` passed with `0 error(s)`.
