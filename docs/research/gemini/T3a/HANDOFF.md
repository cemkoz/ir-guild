# Task T3a Handoff: Core Technology Method Lineages (Eras I–II, 1770–1850)

*From: Gemini Research Team | Branch: `gemini/T3a` | Date: 2026-12-12*

---

## 1. Deliverables Included on `gemini/T3a`

All files reside strictly within `data/history/` and `docs/research/gemini/T3a/` and validate with **0 errors** via `python tools/validate_data.py` against current `origin/main` (`data/schemas/history/technologies.schema.json`).

- **`data/history/technologies.yaml` (36 methods across all 7 core T3a families):**
  1. **`spinning` (8):** `hand_spinning_wheel` → `spinning_jenny` → `water_frame` → `spinning_mule_hand` → `power_assisted_mule` → `throstle_frame` → `self_acting_mule` → `ring_spinning_frame` *(Era 3/4 pointer)*.
  2. **`weaving` (4):** `handloom_flying_shuttle` → `early_power_loom` → `lancashire_power_loom` (+ `jacquard_loom` figured-cloth branch).
  3. **`ironmaking` (9):** smelting (`charcoal_blast_furnace` → `coke_blast_furnace_cold_blast` → `hot_blast_furnace`), refining (`charcoal_finery_chafery` → `potting_and_stamping` → `puddling_and_rolling` → `wet_puddling_pig_boiling`), steel (`crucible_cast_steel` → `bessemer_converter` *(Era 3 pointer)*).
  4. **`power` (5):** `water_wheel_breastshot_iron`, `newcomen_atmospheric_engine` → `watt_separate_condenser_pumping` → `watt_rotative_steam_engine` → `high_pressure_cornish_and_compound_engine`.
  5. **`mining` (3):** `shallow_shaft_horse_gin` → `steam_pumped_and_wound_colliery` → `deep_shaft_cage_and_safety_lamp_colliery`.
  6. **`pottery` (3):** `traditional_slipware_potbank` → `wedgwood_factory_potbank` → `steam_jigger_jolley_potbank`.
  7. **`metal_trades` (4):** `manual_smithy_and_cutlery_workshop` → `water_steam_rolling_and_slitting_mill`, `steam_stamping_and_grinding_factory` → `nasmyth_steam_hammer_forge`.
- **`data/history/debates.yaml`:** Appended the 3 required T3 debates (`allen_high_wage_cheap_energy`, `mokyr_industrial_enlightenment`, `watt_patent_and_diffusion`) onto the existing T1+T5 entries (total 9 debates).
- **`docs/research/gemini/T3a/dossier.md`:** Full family lineage tables with implied `outputPerWorker` multipliers, coal changes, and capital jumps for Engine & Compendium UI mapping.

---

## 2. Primary Sources Directly Verified

- **Thomas Ellison, *The Cotton Trade of Great Britain* (1886), pp. 33–34, 59, 65–68:** Verbatim self-acting mule vs throstle comparison (`1,920` mule spindles vs `2,686` throstle spindles for `1,673 lb` of 36s twist per 58h wk), waste rates (`11%` to 1860, `7%` by 1880–82), and UK-wide operative productivity (`1819–21`, `1829–31`, `1844–46`, `1859–61`, `1880–82`).
- **Edward Baines, *History of the Cotton Manufacture* (1835), pp. 155–242:** 1787 Colquhoun mill/jenny/mule counts, 1811 Crompton spindle census, 1813/1820/1829 power-loom diffusion, and 1834 self-acting mule adoption (`400,000` spindles).
- **Harry Scrivenor, *A Comprehensive History of the Iron Trade* (1854), pp. 86–97, 119–126, 260–262:** 1788 charcoal vs coke furnace census and verbatim Clyde Iron Works hot-blast coal savings (`8t 1cwt 1qr` → `5t 3cwt 1qr` → `2t 5cwt 1qr` coal/ton pig).
- **Robert L. Galloway, *Annals of Coal Mining* (1898), pp. 285–436, 488:** Newcomen/Watt pumping, Davy safety lamp (1815), and T.Y. Hall's Dec 1834 iron pit-cage at South Hetton Colliery.
- **Secondary cliometric anchors:** Hyde (1977), Allen (2009), Kanefsky & Robey (1980), Von Tunzelmann (1978), Nuvolari (2004, 2011), Flinn (1984), Church (1986), Weatherill (1971), McKendrick (1970), Berg (1994), Hopkins (1989), Hey (1991).

---

## 3. Five Lowest-Confidence Items (Priority Audit Targets)

1. **`metal_trades` composite hardware labour hours (`manual_smithy_and_cutlery_workshop` 40 hrs/cwt, `water_steam_rolling_and_slitting_mill` 8 hrs/cwt, `steam_stamping_and_grinding_factory` 18 hrs/cwt, `nasmyth_steam_hammer_forge` 6 hrs/cwt — `confidence: low` to `medium`):**
   Birmingham hardware spanned coarse nails (~12 hrs/cwt) to fine gilt buttons (>100 hrs/cwt), and Sheffield grinding hulls were multi-tenant rented troughs; coefficients represent composite midpoints aligned to T2 `recipes.yaml` rather than a single homogeneous product.
2. **`pottery` labour hours (`traditional_slipware_potbank` 240 hrs/ton, `steam_jigger_jolley_potbank` 95 hrs/ton — `confidence: low`):**
   While kiln coal consumption (3–4.5 tons coal per ton earthenware) and clay/flint body proportions (80/20) are well documented in Weatherill (1971) and Thomas (1971), aggregate labour-hours per ton across heterogeneous flatware/hollowware are scholarly reconstructions with ±25–30% uncertainty ranges.
3. **`jacquard_loom` labour hours (`18.0 hrs` per 28-yd figured piece vs ~52 hrs drawloom — `confidence: low`):**
   Pattern complexity varied enormously between simple damasks and elaborate Spitalfields brocades; the figure represents an indicative figured-fabric midpoint.
4. **Coal-per-unit in `power_assisted_mule` (`2.5 lb/lb`), `self_acting_mule` (`1.8 lb/lb`), `early_power_loom` (`4.0 lb/piece`), `lancashire_power_loom` (`2.8 lb/piece`) (`confidence: medium`):**
   Derived from typical Lancashire mill horsepower per spindle/loom multiplied by period engine coal-per-hp-hour (Von Tunzelmann 1978, Ch. 7), as factory inspectors reported horsepower rather than direct coal-per-lb yarn.
5. **`coke_blast_furnace_cold_blast` vs `hot_blast_furnace` coal savings (`4.5t → 2.5t` representative UK average):**
   Fuel savings were dramatic in Scotland (`8.06t → 2.26t` at Clyde Iron Works with raw splint coal) but smaller in South Wales and Staffordshire (`~3.5t → 2.2–2.5t` with lower-volatile coking coals); `method.notes` flags this regional spread explicitly.

---

## 4. Open Questions for Engine & Research Teams

1. **Power family unit (`100 hp_hour`):** We normalised all 5 `power` methods to `100 hp_hour` of `mechanical_power` so coal burn (`2,500 → 850 → 900 → 300 lb coal`) compares cleanly on one basis, while `spinning`/`weaving`/`ironmaking` methods ALSO carry direct `coal_per_unit` in their own output units. Does Engine want `power` upgrades to multiply the `coal_per_unit` of steam-powered buildings directly, or treat `mechanical_power` as an abstract utility?
2. **Next tasks in priority order:** With T1, T2, and T5 merged, T9 pushed on `gemini/T9`, and T3a now pushed on `gemini/T3a`, we will proceed next to **T7 (Register of economically relevant Acts of Parliament, 1770–1914)** on `gemini/T7` (also folding in T5's tiny non-blocking follow-up: consistent 1911 C.B. breakdowns for Cardiff/Birmingham/Liverpool/Glasgow/Sheffield + marking T2 `uk_city_populations_1770_1831.yaml` superseded), followed by **T10 (Calibration moments)** and **T3b**.
