# Handoff — latest

**Date:** 2026-12-12. **Phase:** 0 (foundations) complete, pending Cem's review of the PR.

## State
- .NET 8 solution: `IRGuild.Sim` (deterministic core), `IRGuild.Sim.Cli`, `IRGuild.Sim.Tests` (51 tests).
- Phase 0 economy: 5 cities (London, Manchester, Birmingham, Liverpool, Sheffield), 9 goods, 5 recipes,
  7 transport links, iso-elastic stock pricing, price-responsive supply and demand, arbitrage carriers
  with lag and tonnage capacity, annual supply shocks. 100 years ≈ 0.2 s.
- Gate met: same seed ⇒ identical SHA-256 state hash (tests + CI on 3 OSes).
- All numbers are `placeholder-phase0`.

## Known issues (Phase 1 input)
- Price stability: with seed 42, 9 of 45 city-good markets have CV > 0.5 or hit the 0.1×/10× clamp over
  100 years (`playtest/tools/price_stability.py`). Mostly thin markets for goods produced elsewhere
  (cutlery in London/Liverpool, pig iron in Sheffield, hardware in Manchester): lumpy shipments vs
  small target stocks. Candidates: price smoothing, target stocks tied to throughput, multi-hop traders.
- No firms, no player yet: industries are city-level and run when profitable.
- Capacities scale with city population (placeholder for endogenous investment).

## Next steps (Phase 1)
1. Lead: spec 001 (firms, buildings, player commands) with numeric acceptance criteria.
2. Research: brief "Britain 1770–1800 production and transport" (roadmap Phase 0 item, deferred) —
   overlaps Gemini T2, so audit/merge Gemini T2 first.
3. Engine: firm entity, build/hire/ship commands, AI firms; fix price stability.
4. Graphics: Godot 4 .NET client skeleton in `client/` against `CONTRACT.md`.
5. Playtest: 1,000-seed batch runner + stability report.

## Graphics (2026-12-12, art-direction thread)
- Art direction v1 + UI style guide: `docs/art/`. Style = "merchant's engraved ledger": ink on paper, hand-tinted washes, no gradients.
- Asset set in `client/assets/` (see its README): theme `.tres`, palette, fonts, Britain map + layout, 41 goods, 31 buildings, UI icons, dynasty/era art.
- Open: verify theme/SVG import in Godot; redraw raw_cotton, shipyard, motor_car (reads post-1914); era1/2 chrome thin.
