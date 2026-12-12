# ADR-001: Deterministic, engine-free simulation core

**Status:** accepted (Phase 0, 2026-12-12)

## Context
The plan (docs/plan/03) needs: headless playtest swarms, replays/saves as seed + command log, and
lockstep multiplayer. All three require that (data, seed, commands) → state is a pure function,
bit-identical across Windows/macOS/Linux and x64/ARM64. IEEE-754 `+ − × ÷ √` are deterministic in
.NET, but `Math.Pow/Exp/Log` call platform libm and are not; compilers may also fuse or reorder.

## Decision
- Sim core is a plain .NET 8 class library with no Godot dependency.
- No floating point in the sim. `long` farthings for money, `long` units for goods, Q32.32 `Fixed`
  for rates, integer-only `FixedMath.Log2/Exp2/Pow` (Exp2 table built by integer square roots).
- PCG32 RNG, one stream per subsystem, derived from seed via FNV-1a + SplitMix64.
- Banned APIs enforced at compile time (`BannedSymbols.txt`), floats caught by a post-edit hook.
- State hash = SHA-256 over a canonical encoding of `WorldState`. CI runs the 100-year baseline on
  Linux, Windows and macOS and fails if the hashes differ.

## Consequences
- + Determinism is structural, not a matter of discipline; cheap lockstep later.
- + `Fixed` range (±2.1e9) is enough for city-level quantities; national aggregates may need `long` or Q48.16 later.
- − More verbose numeric code; tuning parameters are written as decimals in data and converted.
- − `FixedMath.Pow` is accurate to ~1e-6 relative over the sim's range; fine for economics, not for physics.
