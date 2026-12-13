# Task T9 Handoff — Transport & Trade Capacity, Regional Price Gaps, Trade Credit, and International Trade (1770–1914)

## Deliverables Included on `gemini/T9`
- **15 single-unit, schema-validated YAML series under `data/history/series/`:**
  1. `uk_freight_rates_by_mode_1770_1914.yaml` (`d/tonne-km`, 39 obs — packhorse, road wagon, fly wagon, canal + separated tolls, river navigation, coastal shipping excl. duties, railway minerals & merchandise; verifies L–M 15s→10s benchmark)
  2. `uk_transport_capacity_and_tonnage_1770_1914.yaml` (`long_tons` / `tonnes`, 54 obs — Bridgewater Canal 1791–1905, 9 major English canals 1905 & all E&W waterways 1888–1905, L&MR 1831–1844, E&W/Scotland national railways 1875–1913, vehicle/vessel payloads, honest `null` for archival pre-1888 canal series)
  3. `uk_london_coal_imports_and_port_clearances_1770_1913.yaml` (`long_tons` / `tonnes`, 43 obs — London coal imports by sea/rail/canal 1800–1905, Newcastle/GB coastwise coal 1801–1849, UK foreign shipping cleared 1801–1849, principal ports 1900–1913)
  4. `uk_transit_times_by_corridor_1770_1914.yaml` (`hours`, 24 obs — all starter city pairs + London–Exeter & Newcastle–London across road, canal, coastal, and rail)
  5. `uk_coal_regional_prices_and_london_duties_1770_1913.yaml` (`shillings/long_ton` / `d/tonne`, 98 obs — verbatim paired Porter 1851 Newcastle Tyne f.o.b. vs London Coal Exchange 1813–1850 with King's & City duties separated, Bridgewater effect 7d→3.5d–4d/cwt, and 1870–1913 convergence through 1889 duty expiry)
  6. `uk_wheat_regional_prices_and_dispersion_1770_1913.yaml` (`shillings/quarter` / `d/quarter`, 14 obs — Gazette averages + declining inter-county spatial dispersion benchmarks)
  7. `uk_iron_regional_prices_1770_1913.yaml` (`GBP/long_ton` / `d/tonne`, 14 obs — ironworks/Glasgow/Staffordshire vs London pig & bar iron 1770–1913)
  8. `uk_cotton_and_cloth_regional_spreads_1780_1913.yaml` (`d/lb` / `d/kg`, 14 obs — raw cotton Liverpool vs Manchester + grey cotton cloth Manchester vs London)
  9. `uk_bank_rate_and_usury_cap_1770_1914.yaml` (`percent`, 65 obs — exact official Bank of England annual average Bank Rate 1770–1914 from FRED `BOERUKM` / BoE Millennium dataset, statutory 5% Usury Law cap milestones 1714–1854, and exact crisis peaks 1839–1914)
  10. `uk_bank_note_circulation_1825_1914.yaml` (`GBP_millions` / `GBP`, 15 obs — Bank of England & English country bank note circulation 1825–1902 from Porter 1851, Palgrave 1903 Table 8, and Statistical Abstracts)
  11. `uk_credit_crises_bank_failures_1791_1890.yaml` (`count`, 11 obs — verified 1793, 1814–16, 1825, 1847, 1857, 1866, 1890 crisis bank failures & Bank Charter Act suspensions)
  12. `uk_ocean_voyage_times_sail_vs_steam_1770_1914.yaml` (`days`, 19 obs — T9 item 7 sail vs steam & Cape vs Suez across `liverpool-new_york`, `liverpool-new_orleans`, `liverpool-charleston`, `london-hamburg`, `london-bombay`, `london-canton`)
  13. `uk_ocean_freight_and_international_cotton_spreads_1790_1913.yaml` (`d/lb` / `d/kg`, 15 obs — T9 item 7 ocean cotton freight & validation gaps `liverpool-new_orleans`, Surat–Upland, Calcutta–Manchester)
  14. `uk_marine_insurance_and_shipping_loss_rates_1790_1913.yaml` (`percent`, 12 obs — T9 item 7 Lloyd's peace/war premia & official Board of Trade UK sail vs steam fleet loss rates)
  15. `uk_cotton_piece_goods_exports_by_destination_1820_1913.yaml` (`million_yards` / `yards`, 65 obs — T9 item 7 verbatim Ellison 1886 p. 63 decadal destination matrix 1820–1882 + 1890–1913 totals; pairs with total declared £ export values in `uk_cotton_exports_piece_goods_value.yaml`)
- **3 historiographical debates** appended to `data/history/debates.yaml`: `railway_social_savings`, `canals_vs_roads_market_integration`, `pre_railway_transport_constraint`.
- **12 historical events** appended to `data/history/events.yaml` (preserving all 10 T1 + 4 T2 events intact): `panic_of_1825`, `liverpool_manchester_railway_opening_1830`, `repeal_coastwise_coal_duty_1831`, `usury_laws_relaxation_and_repeal_1833_1854`, `commercial_crisis_1847`, `crisis_of_1857`, `overend_gurney_crisis_1866`, `continental_system_1806_1814`, `us_embargo_act_1807_1809`, `war_of_1812_trade_disruption`, `east_india_company_monopoly_abolition_1813_1833`, `repeal_of_navigation_acts_1849`.
- **Narrative dossier & starter-table crosswalk:** `docs/research/gemini/T9/dossier.md`.

## Validation & Audit Notes
- Validated with `python tools/validate_data.py` against current `origin/main` schemas: **0 errors**.
- Every series file has a single homogeneous unit and zero duplicate `(date, dimensions)` keys.
- All starter `(L)`, `(P)`, and `null` rows in `docs/research/transport-credit-starter.md` are explicitly mapped in `dossier.md` §2.
- Only `data/history/` and `docs/research/gemini/T9/` were touched; no code, CI, schema, or `docs/plan/` files were modified.
