# T12 Handoff — Full Verification of Claude `(L)` Recall Data (Items 1, 2, and 3)

- **Branch:** `gemini/T12`
- **Validation:** `python tools/validate_data.py` -> `validated game data + 93 history file(s): 0 error(s)`
- **PR #146 Status:** Item 1 (`6c2b911`) passed Round 1 audit (`docs/research/audits/gemini-T12-2026-12-13.md`). Non-blocking note requested for 1775 CoL > 1780 has been added directly in `uk_cost_of_living_1770_1913.yaml`.

## Files Updated / Added on `gemini/T12`
### Item 1 (committed at `6c2b911`, plus 1775 dearth note)
- `data/history/series/uk_cost_of_living_1770_1913.yaml`
- `data/history/series/uk_nominal_wages_by_region_1770_1914.yaml`
- `data/history/series/uk_colliery_capital_and_royalties_1790_1913.yaml`
- `data/history/series/moment_profit_rates_by_sector.yaml`
- `data/history/series/uk_fixed_capital_by_sector_1770_1913.yaml`
- `data/history/series/uk_establishment_size_1790_1851.yaml`
- `data/history/series/uk_wage_effects_of_policy_1825_1912.yaml`

### Item 2 (T10 Moments + Silberling/NBER Bankruptcies)
- **NEW** `data/history/series/uk_bankruptcies_silberling_1790_1852.yaml` (126 directly observed annual & peak-month London Gazette counts from NBER `M09042GBM155NNBR`, 1790–1852)
- `data/history/series/moment_business_failures.yaml`
- `data/history/series/moment_firm_size_distribution.yaml`
- `data/history/series/moment_regional_price_gaps.yaml`

### Item 3 (T3b Technologies Audit)
- `data/history/technologies.yaml` (all 37 `"claude-T3b"` methods verified; `cleveland_furnace_cowper_stoves`, `siemens_martin_open_hearth`, and `leblanc_soda` coefficients corrected; broken YAML anchor copy fixed)

### Documentation
- `docs/research/gemini/T12/dossier.md` (full comparison table of all material errors caught & corrected)
- `docs/research/gemini/T12/HANDOFF.md`

## Top Flags for Playtest & Engine
1. **`uk_cost_of_living_1770_1913` & `gb_average_adult_male_full_time`** (Item 1): Both were 15–25% too low from 1800–1913; now exactly aligned to Feinstein (1998/1991) & 1906 BoT Enquiry (`29s 2d`).
2. **`moment_business_failures`** (Item 2): Exact Silberling/NBER 1826 crisis multiple is **`2.55×`** (`2,650` vs `1,040` trend), not `2.0×`; 1793 is **`2.23×`** (`1,377` vs `616`).
3. **`moment_firm_size_distribution`** (Item 2): 1840 `spinning_employees_per_1000_mule_spindles` raised from `7.0` to **`10.5`** (+50%) per Ellison (1886) p. 68 (`14.0` in 1829–31, `9.74` in 1844–46).
4. **`moment_regional_price_gaps`** (Item 2): 1825 `cotton_liverpool_over_new_orleans` corrected from `0.1882` (guessed `8.5d`) to **`0.1376`** (observed 1825 bubble price `11.625d`, Mann 1860 p. 95).
5. **`technologies.yaml`** (Item 3): Fixed `siemens_martin_open_hearth` (was carrying Bessemer's `1.18t` pig & `0.4t` coal via YAML anchor -> now `0.75t` pig + scrap, `0.8t` coal), `cleveland_furnace_cowper_stoves` (`inputs.coal` aligned `2.5 -> 1.9t`), and `leblanc_soda` (`2.0 -> 3.2t` coal/t soda ash).
