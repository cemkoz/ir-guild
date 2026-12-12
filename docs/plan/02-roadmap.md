# 02 — Phased Roadmap

*Draft, 2026-12-12. Each phase ends with a **gate**: a playable build Cem plays, plus numeric acceptance criteria checked by the Playtest team. No calendar estimates yet. Durations depend on token budget and how much Cem reviews, so I'd rather measure velocity after Phase 1 than guess.*

## Phase 0 — Foundations
- Repo, solution layout (see 03), CLAUDE.md, agent definitions, hooks, CI.
- Data schemas for goods, recipes, buildings and cities. Research delivers a first **historical brief: Britain 1770–1800 production and transport**.
- **Gate:** `dotnet test` green. An empty world ticks 100 years headless deterministically, with a hash match across 2 runs.

## Phase 1 — MVP: supply-chain core (graphically basic)
- **Map:** London, Manchester, Birmingham + 2–3 towns (e.g. Liverpool, Sheffield) as nodes on a 2D schematic map with roads and canals.
- **Economy:** ~15–20 goods, ~12 building types, local markets with stocks (model in 01), transport with cost and lag.
- **Player:** one firm. Buy land, build, hire (aggregate labour), set prices or auto-sell, run carts and barges.
- **AI competitors:** 3–5 rule-based firms (greedy ROI).
- **Events:** a few exogenous price shocks (harvest failure, war blockade).
- **UI:** icons, panels, price graphs. No animated people.
- **Gate:** (a) Cem plays 30–60 min and makes non-obvious decisions. (b) In 1,000 headless seeds, no price diverges to 0 or ∞, and the coefficient of variation of prices stays below a threshold we set. (c) No single build order dominates: the best bot strategy beats the second-best by less than X% (thresholds set in Phase 1 planning).

## Phase 1.5 — Multiplayer spike (cheap now, expensive later)
- 2 clients in lockstep over LAN or a relay, with a desync detector.
- **Gate:** a 2-hour session with 0 desyncs. If this fails, we fix determinism *before* layering more systems.

## Phase 2 — Family and institutions
- Family members: age, skills, marriage market, succession and inheritance, and specialised roles.
- Legal forms of the firm (partnership → joint-stock → limited), with dates gated by statute.
- Banks and credit, a first institution (a learned society or a country bank).
- **Gate:** a 3-generation run where succession choices measurably change outcomes.

## Phase 3 — Technology and invention (Eras I–III first, then Era IV in Phase 5b)
- Dated inventions, patents, endogenous adoption by relative prices, sponsoring inventors.
- Steam replaces water, rail arrives in 1830, and the transport network rewires.
- Implements the margin-decay model m_k(t) = m̄_k(1−F_k)^θ (see 01).
- **Gate:** under the default settings, simulated adoption curves for 3 key techniques land within a tolerance band of the historical diffusion data Research gathers.

## Phase 4 — Politics
- Factions, Parliament (unreformed boroughs → 1832), Acts as probabilistic hinges, lobbying, newspapers, petitions, unrest hazard.
- **Gate:** the political outcome distribution over 1,000 seeds is centred on history, with credible variance, and the player's lobbying shifts it by a meaningful but bounded amount.

## Phase 5 — Empire and international
- Overseas markets (abstract), raw cotton supply, wars and blockades, the EIC, abolition, free trade, opium. Influence only, no direct control.
- **Flagship:** the American Civil War and Cotton Famine arc (see 01), plus an 1855 scenario start.
- **Gate:** the Cotton Famine and the Continental System are playable crises with multiple viable responses. In the 1855 scenario, at least 3 distinct preparation strategies (diversify, stockpile, lobby) each survive the shock in ≥30% of bot runs.

*Groundwork earlier:* Phase 1 data gives raw cotton an origin attribute. Phase 2 adds the gentry and merchant starting portfolios. Phase 4 politics includes foreign-policy lobbying hooks.

## Phase 5b — Second Industrial Revolution (1880–1914)
- Electricity, chemicals, telephone, cars, oil and rubber chains of 6–10 stages, plus foreign industrial rivals (Germany, the US) as market actors, tariffs, and the drift toward 1914.
- **Gate:** in the history baseline, a firm that never retools after 1870 declines in ≥80% of seeds, and at least 2 distinct retooling paths are viable.

## Phase 6 — Presentation track (runs alongside from Phase 2)
- Moves from 2D schematic to an illustrated map, then 2.5D/3D city views.
- Visible smoke and density that track the sim. Portraits for family members. Audio.
- Rendering individual workers is optional and last.

## Phase 7 — Multiplayer as a feature
- Competitive or co-op dynasties in the same Britain, plus lobby, saves, reconnection and hot-join (the hard part).

## What I'd cut first if scope bites
Phase 5 depth, then Phase 7 hot-join, then 3D. Phases 1–4 are the game.
