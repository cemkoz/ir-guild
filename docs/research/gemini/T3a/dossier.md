# Task T3a Research Dossier: Core Technology Method Lineages (Eras I–II, 1770–1850)

*Prepared by: Gemini Research Team | Branch: `gemini/T3a` | Date: 2026-12-12*

---

## 1. Executive Summary & Game Integration Architecture

Task **T3a** delivers the historical method-lineage register (`data/history/technologies.yaml`, **36 entries** across all 7 core Era I–II building/process families, plus Era III pointers for ring spinning and Bessemer steel) in the extended schema defined by `docs/plan/handoff/gemini/schemas.md` §4 and `docs/research/technology-data-format.md`.

Every entry provides:
- **Lineage & upgrade topology:** `family`, `building`, `kind` (`upgrade` vs `new_building`), `era` (1–3), `replaces`, `requires`, and `inputs_chain`.
- **Dated historical anchors:** `invention_year`, `patent` history (including voidings, Acts of Parliament, and trade secrets), `first_commercial_use.year` (the game's `historicalIntroYear`), and primary-sourced `diffusion` counts.
- **Per-unit input-output coefficients (`method`):** `output`, `inputs`, `labour` (hours, skill, and contested/empirical `range`), `energy` (`source`, `coal_per_unit`, `horsepower`), and `capital` (`cost_d`, `year`, typical installation description) — aligned directly with our audited T2 `data/history/recipes.yaml` Era I baselines so the Engine and Compendium Arts page compute clean, unbroken deltas across every lineage step.

---

## 2. Family Lineages & Implied Engine/Compendium Deltas

Deltas (`outputPerWorker` = replaced method labour hours ÷ new method labour hours) are computed dynamically by the client from adjacent `replaces` entries (`docs/research/technology-data-format.md`). The summary tables below allow Engine and Research to verify every transition at a glance.

### 2.1 Spinning (`family: spinning`, unit: `1 lb cotton_yarn`)
| Era | ID | Commercial Intro | Kind | Labour (hrs/lb) | Raw Cotton (lb/lb) | Coal (lb/lb) | Typical Capital | Output/Worker vs Replaced |
|---|---|---:|---|---:|---:|---:|---:|---|
| 1 | `hand_spinning_wheel` | 1530 | `new_building` | 150.0 (120–180) | 1.10 | `null` | £1 | Baseline |
| 1 | `spinning_jenny` | 1767 | `upgrade` | 20.0 (15–25) | 1.12 | `null` | £5 | **7.50×** vs hand wheel |
| 1 | `water_frame` | 1771 | `new_building` | 8.0 (6–10) | 1.15 | `null` | £4,000 | **2.50×** vs jenny (unlocks warp) |
| 1 | `spinning_mule_hand` | 1780 | `upgrade` | 6.0 (4.5–7.5) | 1.18 | `null` | £40 | **3.33×** vs jenny (fine counts) |
| 1 | `power_assisted_mule` | 1790 | `new_building` | 2.5 (2.2–4.0) | 1.12 | 2.5 | £10,000 | **2.40×** vs hand mule |
| 2 | `throstle_frame` | 1805 | `upgrade` | 2.2 (1.8–2.8) | 1.12 | 2.8 | £8,000 | **3.64×** vs water frame |
| 2 | `self_acting_mule` | 1830 | `upgrade` | 1.15 (0.9–1.4) | 1.12 | 1.8 | £15,000 | **2.17×** vs power mule |
| 3 | `ring_spinning_frame` *(pointer)* | 1875 (UK) | `upgrade` | 0.55 (0.45–0.65) | 1.08 | 1.4 | £20,000 | **4.00×** vs throstle / **2.09×** vs self-actor |

*Primary verification:* Thomas Ellison (1886), pp. 33–34, 59, 65–67, provides exact UK-wide spinning benchmarks: 110,000 spinning operatives produced 106.5m lb yarn in 1819–21 (3.98 hrs/lb at 74 hrs/wk), 140,000 produced 216.5m lb in 1829–31 (2.32 hrs/lb at 69 hrs/wk), and 190,000 produced 523.3m lb in 1844–46 (1.13 hrs/lb at 60 hrs/wk). Waste fell from 11% (to 1860) to 7% (1880–82).

### 2.2 Weaving (`family: weaving`, unit: `28 yard cotton_cloth` calico piece, ~4.5 lb)
| Era | ID | Commercial Intro | Kind | Labour (hrs/piece) | Yarn (lb) | Coal (lb/piece) | Typical Capital | Output/Worker vs Replaced |
|---|---|---:|---|---:|---:|---:|---:|---|
| 1 | `handloom_flying_shuttle` | 1760 | `new_building` | 26.0 (22–30) | 5.0 | `null` | £2.5 | Baseline (~2× pre-1733 shuttle) |
| 1 | `early_power_loom` | 1805 | `new_building` | 12.0 (10–15) | 5.0 | 4.0 | £6,000 | **2.17×** vs handloom (2 looms/weaver) |
| 2 | `lancashire_power_loom` | 1825 | `upgrade` | 6.0 (4.0–7.5) | 4.9 | 2.8 | £10,000 | **2.00×** vs early power loom (3–4 looms) |
| 2 | `jacquard_loom` *(figured branch)* | 1820 (UK) | `upgrade` | 18.0 (14–24) | 5.2 | `null` | £30 | **~2.9×** vs figured drawloom (~52 hrs) |

*Primary verification:* Edward Baines (1835), p. 235 (power looms: 2,400 in 1813 → 14,150 in 1820 → 55,500 in 1829); Thomas Ellison (1886), pp. 65–68 (power looms: 249,627 in 1850 → 399,992 in 1861; cotton handlooms fell from 240,000 in 1820 to 60,000 in 1845 and near-zero by 1860).

### 2.3 Ironmaking (`family: ironmaking`, unit: `1 long_ton`)
| Sub-chain | Era | ID | Commercial Intro | Kind | Labour (hrs/ton) | Fuel / Coal (t/ton) | Key Metal Input | Typical Capital |
|---|---|---|---:|---|---:|---:|---|---:|
| Smelting (`pig_iron`) | 1 | `charcoal_blast_furnace` | 1496 | `new_building` | 30.0 | 1.8t charcoal (`null` coal) | 2.8t ore | £1,500 |
| Smelting (`pig_iron`) | 1 | `coke_blast_furnace_cold_blast` | 1709 (1776 steam) | `new_building` | 24.0 | 4.5t coal equiv | 3.0t ore | £3,000 |
| Smelting (`pig_iron`) | 2 | `hot_blast_furnace` | 1829 | `upgrade` | 14.0 | 2.5t raw coal | 2.8t ore | £5,000 |
| Refining (`bar_iron`) | 1 | `charcoal_finery_chafery` | 1500 | `new_building` | 65.0 | 2.4t charcoal (`null` coal) | 1.35t pig | £1,500 |
| Refining (`bar_iron`) | 1 | `potting_and_stamping` | 1766 | `new_building` | 48.0 | 3.5t coal | 1.45t pig | £2,500 |
| Refining (`bar_iron`) | 1 | `puddling_and_rolling` | 1787 | `new_building` | 35.0 | 2.5t coal | 1.35t pig | £5,000 |
| Refining (`bar_iron`) | 2 | `wet_puddling_pig_boiling` | 1830 | `upgrade` | 24.0 | 2.0t coal | 1.12t pig | £6,000 |
| Steel (`steel`) | 1 | `crucible_cast_steel` | 1751 | `new_building` | 120.0 | 3.0t coke (6.0t coal) | 1.05t bar | £2,000 |
| Steel (`steel`) | 3 | `bessemer_converter` *(pointer)* | 1858 | `new_building` | 6.0 | 0.4t coal | 1.18t pig | £20,000 |

*Primary verification:* Harry Scrivenor (1854), p. 87 (1788: 24 charcoal furnaces making 13,100 tons [avg 545t] vs 53 coke furnaces making 55,200 tons [Shropshire/Glamorgan avg 1,100t]); p. 261 verbatim Clyde Iron Works hot-blast table (`1829 cold-blast coke: 8t 1cwt 1qr coal/ton pig` → `1830 hot-blast coke: 5t 3cwt 1qr` → `1833 hot-blast raw coal: 2t 5cwt 1qr`); Charles K. Hyde (1977), Ch. 2–10.

### 2.4 Power (`family: power`, unit: `100 hp_hour mechanical_power`)
| Era | ID | Commercial Intro | Kind | Coal (lb / 100 hp-hr) | Coal (lb / hp-hr) | Labour (hrs) | Typical Capital |
|---|---|---:|---|---:|---:|---:|---:|
| 1 | `water_wheel_breastshot_iron` | 1760 | `new_building` | `null` | 0.0 | 0.5 | £1,000 |
| 1 | `newcomen_atmospheric_engine` | 1712 | `new_building` | 2,500 | 25.0 (17–40) | 4.0 | £1,500 |
| 1 | `watt_separate_condenser_pumping` | 1776 | `upgrade` | 850 | 8.5 (7–10) | 2.5 | £2,000 |
| 1 | `watt_rotative_steam_engine` | 1784 | `new_building` | 900 | 9.0 (8–11) | 2.5 | £1,800 |
| 2 | `high_pressure_cornish_and_compound_engine` | 1812 | `upgrade` | 300 | 3.0 (2.0–4.5) | 1.8 | £2,500 |

*Primary verification:* Kanefsky & Robey (1980), Kanefsky (1979: waterpower still equalled steam at 165,000 hp in 1830!), Von Tunzelmann (1978), and Nuvolari (2004: Lean's Cornish *Engine Reporter* duty rising from 19.3m ft-lb/bushel in 1813 to 47.8m avg / >100m best by 1835–42).

### 2.5 Coal Mining (`family: mining`, unit: `1 long_ton coal`)
| Era | ID | Commercial Intro | Kind | Labour (hrs/ton) | Pithead Coal Burn (t/t) | Typical Capital | Key Unlock |
|---|---|---:|---|---:|---:|---:|---|
| 1 | `shallow_shaft_horse_gin` | 1650 | `new_building` | 15.0 | `null` | £800 | <150 ft seams |
| 1 | `steam_pumped_and_wound_colliery` | 1784 | `upgrade` | 12.0 | 0.08 | £3,000 | 600–800 ft seams |
| 2 | `deep_shaft_cage_and_safety_lamp_colliery` | 1834 | `upgrade` | 8.5 | 0.06 | £15,000 | >1,500 ft gassy seams (Davy 1815, Hall cage Dec 1834, wire rope 1840) |

### 2.6 Pottery (`family: pottery`, unit: `1 long_ton earthenware`)
| Era | ID | Commercial Intro | Kind | Labour (hrs/ton) | Coal (t/ton) | Typical Capital |
|---|---|---:|---|---:|---:|---:|
| 1 | `traditional_slipware_potbank` | 1680 | `new_building` | 240.0 | 4.5 | £300 |
| 1 | `wedgwood_factory_potbank` | 1769 | `new_building` | 160.0 | 3.5 | £1,500 |
| 2 | `steam_jigger_jolley_potbank` | 1840 | `upgrade` | 95.0 | 2.8 | £3,000 |

### 2.7 Metal Trades (`family: metal_trades`, unit: `1 cwt hardware`)
| Era | ID | Commercial Intro | Kind | Labour (hrs/cwt) | Coal (cwt/cwt) | Typical Capital |
|---|---|---:|---|---:|---:|---:|
| 1 | `manual_smithy_and_cutlery_workshop` | 1700 | `new_building` | 40.0 | 1.5 | £100 |
| 1 | `water_steam_rolling_and_slitting_mill` | 1785 | `new_building` | 8.0 | 0.8 | £2,000 |
| 1 | `steam_stamping_and_grinding_factory` | 1788 | `new_building` | 18.0 | 1.8 | £1,500 |
| 2 | `nasmyth_steam_hammer_forge` | 1843 | `upgrade` | 6.0 | 1.4 | £3,000 |

---

## 3. Historiographical Debates Appended to `data/history/debates.yaml`

1. **`allen_high_wage_cheap_energy`:** Robert C. Allen's induced-innovation thesis (Britain's unique high-wage / cheap-coal factor-price ratio made labour-saving, energy-intensive inventions profitable only in Britain) vs wage-data critiques (Stephenson 2018; Humphries & Schneider 2019) and mechanical-human-capital accounts (Kelly, Mokyr & Ó Gráda 2023).
2. **`mokyr_industrial_enlightenment`:** Joel Mokyr's knowledge-economy framework (propositional science linked to prescriptive artisanal practice via societies and publications) vs empirical trial-and-error / commercial-incentive views (Mathias 1972; Allen 2009).
3. **`watt_patent_and_diffusion`:** Boldrin & Levine (2008) and Nuvolari (2004) on whether Watt's 25-year 1775 statutory patent extension suppressed rival compound/high-pressure steam engines until 1800 vs Selgin & Turner (2011), Dutton (1984), and MacLeod (1988) defending patent-enabled R&D financing and precision engineering.

---

## 4. Scope Boundary for T3b

Per `tasks.md`, **T3a** covers the 7 core Era I–II families needed immediately by the Engine and Compendium Arts page (plus Era III pointers for `ring_spinning_frame` and `bessemer_converter`). **T3b** will extend `data/history/technologies.yaml` to the full 80–100 technology register covering Era III–IV technologies: open-hearth & Thomas-Gilchrist basic steel, railways/locomotives/iron & steel steamships, Leblanc & Solvay alkali, synthetic aniline dyes, electric telegraph & telephone, dynamos & electricity grids, internal combustion engines, motor cars, pneumatic tyres, and oil refining.
