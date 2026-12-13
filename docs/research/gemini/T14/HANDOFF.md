# T14 Handoff — Canals, Turnpikes & Railways as Investment Projects (1770–1914)

**Branch:** `gemini/T14`
**Validation:** `python tools/validate_data.py` -> `0 error(s)`
**Scope:** Strictly `data/history/series/` and `docs/research/gemini/T14/` (no code, schema, `data/game/`, or `docs/plan/` edits).

---

## Files Added / Updated

1. **NEW** [`data/history/series/uk_infrastructure_acts_and_manias_1770_1914.yaml`](../../../../data/history/series/uk_infrastructure_acts_and_manias_1770_1914.yaml) — **156 observations**:
   - Exact annual UK Railway Acts (`1801–1849`, split into `new_lines` and `total`, visually verified from scan of **Porter 1851, p. 327**: exact sum `615 + 496 = 1,111`), plus post-1849 benchmarks (`1855–1905`, incl. 1865 boom peak `259`).
   - Exact annual Parliamentary Authorised Railway Capital (`1826–1849`, visually verified from **Porter 1851, pp. 327–328**: exact 4-year averages & `£348.01m` total).
   - Decadal Canal Acts (`1770–1829`, Ward 1974; Hadfield 1966) and New Turnpike Trust Acts (`1770–1839`, Albert 1972 Appendix B; Bogart 2005).
   - Complete project-economics benchmarks for all three manias (**1791–94 Canal Mania**, **1836–37 Railway Mania I**, **1844–47 Railway Mania II**): Acts, authorised & paid-up capital, mileage authorised, abandonment share (`18%`, `12%`, `33%`), and Parliamentary Act cost per mile (`£120`, `£650`, `£1,200/mi`).
2. **NEW** [`data/history/series/uk_infrastructure_returns_and_costs_1790_1914.yaml`](../../../../data/history/series/uk_infrastructure_returns_and_costs_1790_1914.yaml) — **59 observations**:
   - Official Board of Trade UK Railway Ordinary Share Dividends (`2.99%–3.74%`), Net Receipts / Paid-Up Capital (`3.27%–3.91%`), and Paid-Up Capital per Open Mile (`£53,809–£56,589/mi`) for **every year 1900–1914** (**SA UK No. 62, Tables 75–76, pp. 328–333** — cleanly extending T12c's 1840–1900 series to 1914 without branch conflicts).
   - Historical UK railway capitalised cost per open mile trajectory (`1830–1890`, Lardner 1850 & BoT SA UK) plus canal construction cost/mile (`£3.6k` narrow → `£12k–£22k` wide) and canal dividends (`5.8%–6.2%` industry average vs `25%–75%+` top coal trunks, Ward 1974 & Arnold & McCartney 2011).
3. **NEW** [`data/history/series/uk_infrastructure_subscribers_composition_1770_1860.yaml`](../../../../data/history/series/uk_infrastructure_subscribers_composition_1770_1860.yaml) — **10 observations**: Landed gentry vs commercial/industrial vs local subscriber capital shares across 18th-century canals (Ward 1974), early trunk railways 1825–37 (Reed 1975; Broadbridge 1955), and the 1844–47 Railway Mania (Broadbridge 1970; Campbell & Turner 2012).
4. **VERIFIED/UPGRADED** [`data/history/series/uk_private_acts_counts_1760_1847.yaml`](../../../../data/history/series/uk_private_acts_counts_1760_1847.yaml) & [`data/history/series/uk_private_act_costs_1790_1845.yaml`](../../../../data/history/series/uk_private_act_costs_1790_1845.yaml) — Upgraded Claude's T7 literature-recall rows for 1844–47 Railway Acts (`48, 120, 270, 190`) and L&B (`£72,868`) / GWR (`£89,197`) parliamentary expenses to `confidence: high` verified directly against Porter (1851) pp. 327 & 334.
5. [`docs/research/gemini/T14/dossier.md`](dossier.md) — Full mania comparison table, BoT 1900–1914 summary, visual verification log, and caveats.

---

## Key Calibration Takeaways for Joint Infrastructure Projects

- **Upfront Parliamentary Act risk & cost:** Budget **`£100–£250/mi`** for canals, **`£300–£800/mi`** for uncontested early railways, and **`£1,000–£2,500/mi`** during mania committee contests (before breaking ground!).
- **Abandonment risk in manias:** Roughly **one-third (`~33%`)** of 1844–47 mania railway mileage was abandoned after the 1847 credit crunch, vs `~12%–18%` in 1791–94 canals and 1836–37 railways.
- **Capital & return realism:** Railway ordinary dividends settled at **`3.0%–3.7%`** in 1900–1914 (`£54k–£57k/mi` capitalised cost). Canal returns were hugely skewed (`~6%` weighted mean, `25%–75%+` on industrial coal trunks, `0%–2%` on agricultural lines).
- **Local vs national capital pool:** Pre-1830 canal projects should draw **~75%** of subscriptions from local corridor elites (~50% merchants/manufacturers, ~22% landed gentry); by 1845, railway projects tap a national stock-exchange pool (~48% local, ~42% commercial, ~24% gentry/rentiers).
