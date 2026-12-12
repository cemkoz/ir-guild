# IR Guild — Plan (draft v0.1, 2026-12-12)

A dynasty-and-industry game set in Britain from 1770 to 1914. It is inspired by genre mechanics only. It is not a recreation of The Guild or Anno.

| Doc | What it covers |
|---|---|
| [01-vision-and-pillars.md](01-vision-and-pillars.md) | Pitch, 5 pillars, minimal market model, design tensions, non-goals |
| [02-roadmap.md](02-roadmap.md) | Phases 0–7 with acceptance gates |
| [03-tech-stack.md](03-tech-stack.md) | C# sim core + Godot 4 client, lockstep multiplayer, architecture |
| [04-agent-teams-and-dev-loops.md](04-agent-teams-and-dev-loops.md) | Roles, ownership, communication, dev loops, sources |

| [handoff/gemini/](handoff/gemini/README.md) | Self-contained brief for an external (Gemini) research team |

## Decisions (updated 2026-12-12)
- ✅ **Unit of agency: the family.** Two starting portfolios, landed gentry and merchant/manufacturer (see 01).
- ✅ **Private GitHub repo:** yes. Waiting on Cem to connect GitHub to Claude.
- ✅ **Budget:** generous, on a premium subscription. External (non-Claude) agents are welcome. The Gemini team takes the historical data atlas (see handoff).
- ✅ **Cotton and slavery explicit. The American Civil War is a flagship crisis** (see 01, 02 Phase 5).
- ⏳ **Tech stack:** C# + Godot recommended, with pros, cons and alternatives in 03. Waiting for Cem's call.
- ✅ **Counterfactuals: fully open.** Mechanisms are calibrated so that a hands-off run reproduces history on average (see 01).
- ✅ **Span: 1770–1914**, in four eras. The difficulty curve is the frontier-technology Red Queen: margins decay as techniques diffuse, and supply chains deepen (see 01).

## Next step once those are answered
Phase 0: scaffold the repo, agent role files, CI and the determinism harness. Research's first brief covers 1770–1800 production chains and transport costs.
