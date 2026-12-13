# ADR-017: Wage model — historical town index, adaptive once the labour debates begin

Status: accepted (2026-12-13). Cem: "fix it early on and then make it adaptive when the debates begin." Spec from Playtest; staged with Engine.

## Mechanism
- **Phase 1 (historical).** `data/game/wages.json` gives a national wage index (1770 = 1) and, per town, an optional own index and a
  regional factor. Piecewise linear between observations, flat beyond the ends. Each January a town's wage level =
  regional factor × index(year). A works pays `level × base wage` per level (`WageSystem.Monthly`), which feeds firms' wages,
  the building estimate, AI evaluation and the factory-regulation levy. Background industry's conversion cost scales by
  `(1 − labourShare) + labourShare × level`.
- **Phase 2a (adaptive).** From the January after the first Act in `adaptive.triggerActs` reaches `triggerStage` (default: proposed,
  i.e. the debate has begun), levels move as `w(t+1) = w(t) × (1 + g_hist(t) + Σ policy shifts)`, where `g_hist` is the index's own
  growth that year and each passed Act in `policyShifts` adds `shift / years` for `years` Januaries after it passes. A hands-off run
  whose Acts pass on schedule stays on the historical path shifted by the sized Act effects; early or late Acts move wages with them.
- **Phase 2b (local labour market).** Tightness = works' base wage bill per head of the town's population, relative to its value when
  wages turned adaptive (or when the town first had works). The town's wage = its trend-and-policy path × (1 + clamp(β·(tightness − 1),
  ±maxDeviation)). This is a level effect, not a growth term, so it cannot compound away from the path: hands-off runs (3 seeds,
  1824–1870, β 0.1, bound 0.2, flat index) stay within about 5% of the path. Without it the adaptive phase would be a scripted path.
- State: `WageState` (per-town level, adaptive year) in `WorldState.Wages`, hashed. No randomness.
- Snapshot: `WorldSnapshot.Wages` (per town: level and historical path ×1000; adaptive year).
- Without `wages.json` all levels are 1. The shipped file is a flat placeholder until Playtest fills sourced series.
