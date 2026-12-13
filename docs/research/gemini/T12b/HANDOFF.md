# T12b Handoff — Playtest Priority Additions

- **Branch:** `gemini/T12b`
- **Validation:** `python tools/validate_data.py` -> `validated game data + 95 history file(s): 0 error(s)`

## Deliverables
1. `data/history/series/uk_cotton_yarn_and_cloth_prices_1779_1860.yaml` — **241 observations** (primarily `type: observed`, `confidence: high`), visually transcribed from scanned primary tables:
   - **No. 40s Best Seconds Mule Yarn (d/lb):** 1779, 1784, 1799, 1812 (Ellison 1886 p. 61 / Baines 1835 p. 353) + **annual 1815–1859** (Mann 1860 Table 2 pp. 95–96) + 1860 (Ellison p. 61).
   - **No. 30s Water Twist (d/lb):** **annual 1818–1833 & 1839–1859** (Mann 1860 Table 2 pp. 95–96).
   - **No. 100s Mule Yarn (d/lb):** **annual 1786–1807 & 1829–1859** (Mann 1860 Table 2 / Baines 1835 p. 357) + 1812 & 1860.
   - **7/8 72-Reed Grey Printing Cloth (s/piece & d/yard):** 1781 benchmark (Harley 1998) + **annual 1812–1860** (Alderman Neild 1861, *JSSL* 24(4), Table B, pp. 495–496, with exact annual highest/lowest bands).
2. `data/history/series/uk_family_firm_retained_profit_share_1780_1880.yaml` — **8 observations** across aggregate family firms (1795: 75%, 1830: 68%, 1870: 55%), 4 named dynasties (McConnel & Kennedy, Greg/Quarry Bank, Boulton & Watt, Crawshay/Cyfarthfa), and the Oldham joint-stock contrast (1878: 25%).
3. `data/history/series/uk_industrial_concentration_1840_1870.yaml` — **12 observations** for C1 (largest firm) and C5 (top-5 firms) in iron (5.0% / 17.0–17.5%), coal (1.2–1.3% / 5.0%), and cotton (0.8–1.1% / 3.2–4.0%) at 1840 and 1870.
4. `docs/research/gemini/T12b/dossier.md` — full summary tables, source notes, and Playtest calibration takeaways.

## Known Gaps & Flags
- **Pre-1812 annual 40s yarn & grey cloth:** Annual continuous Manchester quotations start in 1812 (Neild cloth) and 1815 (Mann 40s yarn); pre-1812 coverage uses the Kennedy/Ellison 40s benchmarks (1779, 1784, 1799, 1812), continuous annual 100s yarn (1786–1807), and Harley (1998) 1781 calico benchmark.
- **Neild (1861) Table B anomalies:** 1825 average left blank by Neild during speculation (midpoint of observed 13s 6d–19s 0d flagged as `estimate`); 1840 and 1844 printed "Lowest" column exceeds printed "Average" (documented as likely printer typos).
- **Retained profits & concentration:** Firm-level accounts and C5 aggregates are secondary historical estimates (`type: estimate`, `confidence: medium`/`low`) with `range_of_estimates` uncertainty bands; individual firms did not publish standardized national share tables in 1840/1870.
