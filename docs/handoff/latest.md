# Handoff — latest

**Date:** 2026-12-12. **Phase:** 1 (playable supply-chain MVP) — PR open/merged from `claude/project-thread-8wjkjx`.

## State
- Sim: firms (player, AI rivals, external bot firms), 9 building types, markets priced by the exact integral of a clamped
  iso-elastic curve plus a 6% bid-ask spread (split-order invariant), standing trade routes over cheapest paths,
  greedy-ROI AI with price-impact-aware evaluation, bankruptcy, `Clone()`, `Execute()` + command log. 80+ tests.
- Client: Godot 4.8 .NET, `client/`. Start screen (merchant/gentry), schematic map, City/Your firm/Markets/Rivals/How to play tabs,
  route dialog, event log, speed control. Headless screenshot args (see CLAUDE.md).
- Windows build: GitHub Releases via `release.yml`.

## Known issues / next
- Balance: AI rivals compound fast (~20%/yr); late-century thin markets still spike (pig iron in Sheffield). Research proposes
  S* = κ·trailing throughput (docs/research/comparable-games-mechanics.md).
- Building profit shown at local prices (misleading for works whose output is shipped).
- Graphics thread delivered `client/assets/` (theme .tres, palette, fonts, map SVG, icons): not yet wired into the client.
- Phase 1 gate (b)/(c) metrics need the playtest thread's 1,000-seed runner.

## Graphics (2026-12-12, art-direction thread)
- Art direction v1 + UI style guide: `docs/art/`. Style = "merchant's engraved ledger": ink on paper, hand-tinted washes, no gradients.
- Asset set in `client/assets/` (see its README): theme `.tres`, palette, fonts, Britain map + layout, 41 goods, 31 buildings, UI icons, dynasty/era art.
- Open: verify theme/SVG import in Godot; redraw raw_cotton, shipyard, motor_car (reads post-1914); era1/2 chrome thin.
