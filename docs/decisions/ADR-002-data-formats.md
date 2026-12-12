# ADR-002: Data formats and provenance

**Status:** accepted (Phase 0, 2026-12-12)

## Decision
- **Game data** (`data/game/*.json`) is what the sim loads: JSON (no extra parser dependency in the
  sim), validated by JSON Schema (`data/schemas/game/`) in CI and by the loader at runtime.
- **Historical data** (`data/history/`, YAML) is the sourced atlas (Gemini/Research). The sim never
  reads it; game values are calibrated *from* it and cite it via `calibration: "historical:<id>"`.
- Every game record carries `calibration`: `placeholder-phase0` | `tuned` | `historical:<id>`.
  A report of the share of non-placeholder values is a Phase 1 Research KPI.
- Units: money in farthings, weight in kg per unit, transport cost in farthings per tonne, time in months.

## Consequences
Two layers keep research honest (sources live next to numbers) and keep the game tunable (designers
can deviate from history for fun, visibly, via `tuned`).
