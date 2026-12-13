# Starter technology set (Research → Engine)

`technologies.starter.json` contains **73 methods across 14 families and Eras I–IV**, in the game shape proposed in
`docs/art/ui-compendium-spec.md` §4 and `docs/research/technology-data-format.md`. Engine owns the final
`data/game/technologies.json` shape and its ADR. Copy, rename or reshape the records as you need.

## Provenance
- **Eras I–II (36 records, `calibration: gemini-T3a:<id>`).** These come from Gemini T3a `data/history/technologies.yaml`, which passed its Research audit on 2026-12-13 (PR #42).
  - `outputPerWorker` is the ratio of labour hours against `improves[0]`.
  - The range comes from the history `labour.range`.
- **Eras III–IV and new families (37 records, `calibration: claude-T3b:<id>`, with `:has-placeholders` where any value is P).** Gemini's usage ran out on 2026-12-13, so Claude Research took over T3b. These records are now also in `data/history/technologies.yaml` (history layer, with provenance in `notes`). Values checked against a source carry VERIFIED in their notes: 8% of coal machine-cut in 1913, Steinwender's cable effect, the Bessemer peak in 1889, the Solvay cost advantage. Previously: These are Research literature recall.
  - Each record's `basis` marks every number as **L** (literature recall, citation given, not re-verified) or **P** (placeholder judgement).
  - Gemini T3b, now first in the Gemini queue, replaces them.
- Rebuild after T3b with `python3 docs/research/technology-starter/build_starter.py`.

## Families
| Family | Status |
|---|---|
| spinning, weaving, power | full lineages, Eras I–IV |
| ironmaking (smelting, bar iron, steel), mining | full lineages, Eras I–IV |
| metal_trades, pottery | Eras I–III (pottery Era II only) |
| farming | four-course, threshing, drainage, superphosphate, reaper |
| transport | road, canal, railway, iron screw and compound steamships (freight values point to T9) |
| communications | telegraph, telephone (effect on the information lag) |
| chemicals | bleaching powder, Leblanc, Solvay, coal-tar dyes |
| electrical, motor | central station, petrol engine and motor car, pneumatic tyre (end-game frontier) |

## Notes for Engine
- **Effects.** `coalPerUnit` is absolute in `coalUnit`. Power methods (lb coal per 100 hp-hr) work best as a *modifier* on steam-driven methods' coal use, rather than as a traded good.
- **Proposed new buildings.** `proposedBuilding` names buildings the game lacks: bar_iron_works, steelworks, potbank, rolling_mill, engineering_works, alkali_works, dye_works, power_station, rubber_works, cottage_industry. Gate them by era. Their arrival is how supply chains lengthen.
- **Dangling pointers.** `_meta.pointersNotYetDefined` lists ids referenced but not defined: sailing ship, mail post, oil refining, electric arc furnace. T3b will define them.
- **Simplified `requires`.** Some `requires` entries are game simplifications and are flagged in `notes`, e.g. the automatic loom requiring electric drive.
- **Depletion is separate.** UK coal output per man-year fell after about 1880 because seams deepened. Model that as resource depletion, not as a technology effect.
