# T16 Handoff — Savings Outlets: Consols, Land & Rents (1770–1914)

**Branch:** `gemini/T16`
**Validation:** `python tools/validate_data.py` -> `0 error(s)`
**Scope:** Strictly `data/history/series/` and `docs/research/gemini/T16/` (no code, schema, `data/game/`, or `docs/plan/` edits).

---

## Files Added

1. [`data/history/series/uk_consols_and_safe_asset_yields_1770_1914.yaml`](../../../../data/history/series/uk_consols_and_safe_asset_yields_1770_1914.yaml) — **200 observations**:
   - **Continuous annual UK Consols yield (all 145 years 1770–1914, `observed`, `high`)** directly from BoE Millennium Sheet `A31` Col 19 (Klovland 1994 / Homer & Sylla / Mitchell): `3.62%` (1770) → `5.93%` (1798 war peak) → `3.1%–3.4%` (1825–1880) → `2.26%` (1897 trough) → `3.48%` (1914).
   - **Annual UK prime corporate/railway debenture yields (45 years 1870–1914, `observed`, `high`)** from BoE `A31` Col 20 (+25–80 bps over Consols).
   - **Benchmark mortgage rates (1770–1914)** from Allen (1988) & Halifax (BoE `A31` Cols 9, 11).
2. [`data/history/series/uk_agricultural_land_and_urban_rents_1770_1914.yaml`](../../../../data/history/series/uk_agricultural_land_and_urban_rents_1770_1914.yaml) — **105 observations**:
   - **Agricultural land rent (`s./acre`), Years' Purchase (`YP`), and implied freehold price (`£/acre`)** at 14 benchmark dates `1770–1913` (Clark 2002; R.J. Thompson 1907; Turner, Beckett & Afton 1997; F.M.L. Thompson 1963; Offer 1991), capturing the **1875 status-premium peak (`35 YP`, `29.5s/acre`, `~£52/acre`)** and the **1895 Agricultural Depression crash (`21 YP`, `21s/acre`, `~£22/acre`, -58% capital wipeout)**.
   - **Annual UK urban house rent index (`1874–1913`, `observed`, `high`)** from Holmans Table H.2 (BoE `A32` Col 15, climbing `+18.4%` even as farm rents crashed).
   - **Annual London hedonic house price index (`1895–1914`)** from Samy (2015) (BoE `A32` Col 1) plus urban freehold ground-rent (`3.0%–4.5%`) and terraced housing net yield (`4.5%–6.5%`) benchmarks (Offer 1981; Daunton 1983).
3. [`docs/research/gemini/T16/dossier.md`](dossier.md) — Complete asset-return ladder, Consols/land/urban analysis, and game-design hooks.

---

## Headline Calibration Ladder for Family Wealth

- **Risk-free (Consols):** `~3.1%–3.4%` mid-19th c. (`5.9%` wartime peak 1798; `2.26%` cheap-money trough 1897).
- **Landed estates (status asset):** `~2.0%–3.7%` net yield (`27–35 YP` through 1875; yields fell *below* Consols in 1875 due to social prestige, then suffered a `-58%` freehold capital crash by 1895!).
- **Urban property:** `3.0%–4.5%` on prime freehold ground rents; `4.5%–6.5%` net on urban terraced rental housing (steadily rising urban rents 1874–1913).
