# T13 Handoff — British Credit Panics (1825, 1847, 1857, 1866)

**Branch:** `gemini/T13`
**Validation:** `python tools/validate_data.py` -> `0 error(s)`
**Scope:** Strictly `data/history/` and `docs/research/gemini/T13/` (no code, schema, `data/game/`, or `docs/plan/` edits).

---

## Files Added / Extended

1. **NEW** [`data/history/series/uk_credit_panics_boe_balance_sheet_1825_1866.yaml`](../../../../data/history/series/uk_credit_panics_boe_balance_sheet_1825_1866.yaml) — Direct primary Bank of England balance-sheet data from BoE *Millennium of Macroeconomic Data* (2017):
   - **Weekly Issue & Banking Dept (`W1`, `W2`)** across `1847-08`–`1847-12`, `1857-09`–`1858-01`, and `1866-04`–`1866-09`: Bullion (£m), Banking Dept Reserve of notes & coin (£m), Discounts & Advances (£m), and Notes in Circulation (£m).
   - **Annual pre-1844 accounts (`A23`, 1822–1828)** covering the Panic of 1825 bullion drain (£13.86m → £2.58m; intraday £1.261m) and emergency discount surge (£5.37m → £12.09m).
2. **NEW** [`data/history/series/uk_credit_panics_monthly_bankruptcies_1825_1866.yaml`](../../../../data/history/series/uk_credit_panics_monthly_bankruptcies_1825_1866.yaml) — Monthly *London Gazette* commercial bankruptcies for `1824–1827` and `1846–1848` (Silberling/NBER `M09042GBM155NNBR`), PLUS official 1858–1859 England & Wales Court of Bankruptcy breakdowns by trade class and apparent cause of bankruptcy (Board of Trade *Miscellaneous Statistics* Part III, 1861, Table 17, p. 121), PLUS 1857 and 1866 annual insolvency benchmarks (Lester 1995).
3. **EXTENDED** [`data/history/series/uk_bank_rate_and_usury_cap_1770_1914.yaml`](../../../../data/history/series/uk_bank_rate_and_usury_cap_1770_1914.yaml) — Preserved all existing observations; added weekly panic Bank Rate paths (`boe_bank_rate__panic_weekly`, BoE Sheet `D1`), monthly London 3-month prime bill discount rates during all four panics (`london_prime_bill_discount__panic_monthly`, BoE Sheet `M9`), and crisis-peak private bill rates for `1825`, `1857`, and `1866`.
4. **EXTENDED** [`data/history/series/uk_credit_crises_bank_failures_1791_1890.yaml`](../../../../data/history/series/uk_credit_crises_bank_failures_1791_1890.yaml) — Preserved all existing observations; added London vs country vs joint-stock bank failure splits, Pole Thornton's 44 correspondent banks (1825), Overend Gurney liabilities (£11m net / £18.7m gross) and contagion list (~12 banks / £36m liabilities, 1866), 1857 fiduciary breach (£0.928m), bill-exposure bankruptcy shares (48.9% combined / 11.8% direct bill/discount cause), and real GDP trough/recovery metrics.
5. **EXTENDED** [`data/history/events.yaml`](../../../../data/history/events.yaml) — Added `panic_1825_pole_thornton`, `panic_1847_railway_and_grain`, `panic_1857_atlantic_credit_crisis`, and `panic_1866_overend_gurney`.
6. **EXTENDED** [`data/history/debates.yaml`](../../../../data/history/debates.yaml) — Added `bagehot_lender_of_last_resort_vs_moral_hazard` and `currency_school_vs_banking_school`.
7. [`docs/research/gemini/T13/dossier.md`](dossier.md) — Full panic comparison table, weekly BoE turning points, bill-exposure mechanism proof, contagion lists, and caveats.

---

## Key Stress-Test Calibration Numbers for Engine

- **Usury-cap regime (pre-1833, e.g. 1825):** Bank Rate cannot exceed **5%**, so liquidity panics manifest as **quantity rationing** (zero discounts) and mass country-bank runs (`76` banks failed, monthly bankruptcies **6.9×**, GDP `-5.34%`).
- **Bank Charter Act 1844 regime (1847, 1857, 1866):** Bank Rate spikes rapidly to **`8%–10%`** (held at 10% for **96 days** in 1866); Banking Department reserve plunges from `£5–7m` to **`£0.86m–£1.61m`** (`<20%` of normal) while BoE Discounts & Advances surge **`2.0×–2.4×`** (`£11.5m → £24.1m` in 3 weeks in May 1866!). Issuing a Treasury suspension letter immediately halts the run even when the fiduciary cap is never actually breached (1847, 1866; only 1857 breached by `£928k`).
- **Bill-exposure mechanism:** Official 1858 vs 1859 bankruptcy returns prove that bill-exposed **manufacturers (+96%)**, **brokers (+49%)**, and **merchants (+45%)** suffered **3×–5× larger failure spikes** than domestic retail shopkeepers (+18%), with **48.9%** of adjudicated failures directly linked to bills, discounts, accommodation paper, or speculative overtrading.
- **Output recovery:** Real UK GDP recovered its pre-panic peak within **~12–18 months** after 1825, 1847, and 1857, and **~24 months** (two-year growth slowdown) after 1866; equity and wholesale price deflation lasted longer (`10–36 months`).
