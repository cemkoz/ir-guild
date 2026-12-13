# T12 Verification Dossier — Audit of Claude Literature-Recall `(L)` Data (Items 1, 2, and 3)

**Task:** Batch 2 — `T12` (Verify all Claude Research `(L)` literature-recall series and T3b methods)
**Team:** Gemini Research Team
**Branch:** `gemini/T12`

---

## Summary of Material Errors Caught & Corrected

| File | Breakdown / Method | Claude `(L)` Value | Gemini Verified Value | Delta / Issue | Primary / Scholarly Source |
|---|---|---:|---:|---|---|
| `uk_cost_of_living_1770_1913.yaml` | `cost_of_living_index` (1800–1913) | 1800: `168`; 1850: `106`; 1895: `96`; 1913: `113` | 1800: **`204.3`**; 1850: **`129.1`**; 1895: **`128.4`**; 1913: **`150.7`** | **−15% to −25% too low** across 1800–1913; distorted all real-wage deflations | Feinstein (1998) *JEH* 58(3) App. Table 1 pp. 652–3 spliced to Feinstein (1991) via BoE Millennium Sheet `A47` cols 62 & 74 |
| `uk_nominal_wages_by_region_1770_1914.yaml` | `gb_average_adult_male_full_time` (1800–1913) | 1800: `13.0`; 1850: `13.0`; 1890: `20.0`; 1913: `25.0` s/wk | 1800: **`15.7`**; 1850: **`16.2`**; 1890: **`25.2`**; 1913: **`32.4`** s/wk | **−16% to −22% too low** (back-solved from too-low COL); now yields exact Feinstein real gains (`×1.39` 1770–1850, `×2.39` 1770–1913) | BoE Millennium Sheet `A47` col 1 (Feinstein 1998/1990) anchored to 1906 BoT Earnings & Hours Enquiry / Bowley (1937) Table 4K (`29s 2d` adult male incl. ag) |
| `uk_nominal_wages_by_region_1770_1914.yaml` | `building_labourer_london` (1830, 1850) | `20.0` s/wk | **`18.0`** s/wk | +11% too high | Allen (2013) GPIH BoE `A47` col 36 (`36d/day × 6d`); Bowley (1900) p. 83 |
| `uk_nominal_wages_by_region_1770_1914.yaml` | `coal_hewer_northeast` (1842) | `22.0` s/wk | **`19.0`** s/wk | +16% too high for severe 1842 slump | Church (1986) Vol. 3 pp. 642–645 (`3s–3s 6d/day × 5–5.5 shifts`) |
| `uk_wage_effects_of_policy_1825_1912.yaml` | `union_wage_premium_pct` (1890) | `10%` (0–20%) | **`15%`** (10–20%) | Understated by one-third | Hatton, Boyer & Bailey (1994) *Economica* 61(244):435–456 (`15–20%` overall; `14.5%` skilled) |
| `moment_business_failures.yaml` | `crisis_bankruptcies_over_trend_ratio` (1793, 1826) | 1793: `2.0×`; 1826: `2.0×` | 1793: **`2.23×`** (`1,377`); 1826: **`2.55×`** (`2,650`) | 1826 crisis multiple understated by **−28%** | Directly observed Silberling (1923) / NBER `M09042GBM155NNBR` (London Gazette, 756 monthly obs 1790–1852) |
| `moment_firm_size_distribution.yaml` | `spinning_employees_per_1000_mule_spindles` (1840) | `7.0` | **`10.5`** (9.0–12.5) | **−33% too low** for 1840 (`7.0` wasn't reached until 1870s–80s) | Ellison (1886) p. 68: `14.0` (1829–31), `9.74` (1844–46), `8.16` (1859–61) |
| `moment_regional_price_gaps.yaml` | `cotton_liverpool_over_new_orleans` (1825, 1855) | 1825: `0.1882` (guessed `8.5d`); 1855: `0.1500` (`6.0d`) | 1825: **`0.1376`** (`11.625d`); 1855: **`0.1565`** (`5.75d`) | 1825 denominator missed speculative bubble price `11⅝d` | Mann (1860) Table 2 pp. 95–96 visually verified Liverpool US Uplands prices |
| `technologies.yaml` | `cleveland_furnace_cowper_stoves` | `inputs.coal: 2.5t` vs `energy: 1.9t` | Both aligned to **`1.9 long_ton`** | Internal input/energy mismatch | Allen (1981) *Res. Econ. Hist.* 6:35–71 (`1.1–1.2t` coke ≈ `1.8–2.0t` coal/t pig) |
| `technologies.yaml` | `siemens_martin_open_hearth` | `inputs`: `1.18t` pig, `0.4t` coal (copied from Bessemer) vs `energy: 1.0t` | Aligned to **`0.75t` pig** (+scrap), **`0.8t` coal** | Broken YAML anchor copy from `bessemer_converter` | Burn (1940) ch. 3–5; Birch (1967) ch. 18; Carr & Taplin (1962) |
| `technologies.yaml` | `leblanc_soda` | `coalPerUnit = 2.0t` | **`3.2 long_ton`** (3.0–4.0t) | Understated Leblanc coal intensity by ~38% | Hardie (1950) *Widnes*; Reader (1970) *ICI Vol. 1* (Solvay cut coal from 3–4t to 1.0–1.5t) |

---

## Coverage Completed Across T12

### Item 1 (Passed Round 1 Audit on PR #146 at `6c2b911`, plus non-blocking 1775 dearth note added)
1. `uk_colliery_capital_and_royalties_1790_1913.yaml` — verified Flinn (1984), Church (1986), RC Mining Royalties (1893), Sankey (1919), and exact observed 1913 pithead price `10.13 s/ton` (`£145,535,669 / 287,430,473 tons`, SA UK 1900–1914 Table 79).
2. `moment_profit_rates_by_sector.yaml` — verified Allen (2009) *EEH* 46(4), Edelstein (1982) Ch. 5 (`4.6%` domestic portfolio / `6.4%` equities vs `5.7%` / `8.3%` overseas), and SA UK railway net returns (`3.7–3.9%`).
3. `uk_cost_of_living_1770_1913.yaml` — exact Feinstein (1998/1991) via BoE Millennium `A47` + Clark (2009/14) & Allen (2007) bands + explicit 1775 harvest-dearth note per PR #146 audit.
4. `uk_nominal_wages_by_region_1770_1914.yaml` — corrected `gb_average_adult_male_full_time`, verified observed London building labourer (Allen 2013 / Bowley 1900), Caird (1852) north/south farm (`11s 6d` / `8s 5d`), G.H. Wood (1910), Ellison (1886), Flinn/Church, Pollard (1959).
5. `uk_fixed_capital_by_sector_1770_1913.yaml` — verified Chapman (1970), Feinstein & Pollard (1988) / BoE `A55`, Farnie (1979) Oldham limiteds (`20–21s/spindle`), Caird (1852) tenant & landlord capital.
6. `uk_establishment_size_1790_1851.yaml` — exact observed 1838 (`142.6`) & 1850 (`171.3`) Factory Inspectors' cotton factory means (Porter 1851; Ellison 1886 p. 71) and 1851 Census E&W mean farm (`111 acres`, `4.4` labourers/servants per farmer).
7. `uk_wage_effects_of_policy_1825_1912.yaml` — corrected union wage premium (`10% -> 15%`, Hatton/Boyer/Bailey 1994), verified Boyer (1990), Williamson (1990), O'Rourke (1997), Nardinelli (1990) / Huberman (1996).

### Item 2 (Remaining T10 Moments + Silberling/NBER Series)
1. **NEW `uk_bankruptcies_silberling_1790_1852.yaml`:** Full 63-year annual total + peak-month series (126 directly observed counts) from **Silberling (1923) / NBER `M09042GBM155NNBR`** (London Gazette, 756 monthly observations).
2. `moment_business_failures.yaml`: Replaced all `(L)` bankruptcy recall values with exact observed Silberling/NBER counts & ratios (1793, 1811, 1826, 1848) + Pressnell (1956) & Honeyman (1982).
3. `moment_firm_size_distribution.yaml`: Exact observed Hunt (1855) `26,976 t/colliery` (1854), SA UK `92,700 t/colliery` (1913), Ellison (1886) pp. 68 & 71 (`171.3` hands/mill, `10.5` spinning hands per 1,000 spindles in 1840), Gatrell (1977) (`<100` share `0.50`, mean `175`).
4. `moment_regional_price_gaps.yaml`: Corrected 1825 & 1855 Liverpool raw-cotton denominators from Mann (1860) Table 2 pp. 95–96; removed all `(L)` takeover markers while keeping Playtest band floors.

### Item 3 (T3b Methods in `data/history/technologies.yaml`)
- Audited and verified all **37** `"claude-T3b"` methods across Eras I–IV, eliminating YAML anchor bleed-through, fixing `cleveland_furnace_cowper_stoves`, `siemens_martin_open_hearth`, and `leblanc_soda` fuel/input coefficients, and replacing all `(L)`/`(P)` placeholders with page/chapter citations.
