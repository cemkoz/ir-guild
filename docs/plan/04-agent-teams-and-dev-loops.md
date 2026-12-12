# 04 — Agent Team Structure and Dev Loops

*Draft, 2026-12-12. Based on the sources listed at the end. Where I go beyond them, I say so.*

## What the evidence says (and the pushback)

1. **Multi-agent works best on breadth-first, parallel work and worse on tightly coupled coding.** Anthropic's research system beat a single agent by 90% on research tasks. The same post says coding has "fewer truly parallelizable pieces" and that agents are weak at real-time coordination ([Anthropic, multi-agent research system](https://www.anthropic.com/engineering/multi-agent-research-system)). **Implication:** the swarm pays off for Research and Playtest, which are naturally parallel. Engine work should be *few agents with strict file ownership*, not a crowd.
2. **Cost:** multi-agent runs used about **15× the tokens of a chat** (same source). Four or five always-on teammates on Opus get expensive fast. Run teams per milestone task, not continuously. Use cheaper models for bulk playtest and research sub-work.
3. **Team size:** the Claude Code docs recommend **3–5 teammates**, **5–6 tasks per teammate**, and **no two teammates editing the same file** ([Claude Code agent teams docs](https://code.claude.com/docs/en/agent-teams)). Your four teams plus a lead fit this exactly.
4. **Persistence gap:** agent teams are experimental. In-process teammates don't survive `/resume`, there is one team per session, and teammates can't spawn sub-teams (same docs). **Implication:** the *durable* team memory has to live in the repo (specs, decision log, task board), not in agent mailboxes.
5. **Prior art for game studios:** "Claude Code Game Studios" uses a three-tier director → lead → specialist hierarchy with domain-scoped file ownership and escalation to a shared parent ([Donchitos/Claude-Code-Game-Studios](https://github.com/Donchitos/Claude-Code-Game-Studios)). 49 agents is, in my view, far too many for one person's project. Coordination costs grow roughly with the number of communicating pairs, n(n−1)/2. We borrow the *ownership and escalation rules*, not the headcount.

## Roles

| Role | Who | Owns (write access) | Reads | Model (suggested) |
|---|---|---|---|---|
| **Creative Director** | **Cem** | Vision docs, final say on design and history-versus-fun trade-offs | everything | — |
| **Lead / Producer** | the team-lead Claude session | `docs/specs/`, `docs/decisions/`, the task board, milestone plans | everything | Opus |
| **Research** | 1 teammate, fans out to subagents | `docs/research/`, `data/` historical fields + `source:` citations | game design references, academic history | Sonnet subagents, Opus synthesis |
| **Engine** | 1–2 teammates (sim-core; later net) | `sim/`, `sim.tests/`, `sim.cli/`, `net/` | specs, data schemas | Opus |
| **Graphics / UI** | 1 teammate | `client/`, `assets/` | Snapshot/Command contract, specs | Sonnet or Opus |
| **Playtest / Balance** | 1 teammate, fans out to bot runs and LLM-player subagents | `playtest/` (bot strategies, scenarios, reports), proposed tuning values in `data/balance/` | everything | Sonnet / Haiku for bulk |

Missing role I'm adding: **design authority**. Research says what *was* and how other games do it. Engine says what's *feasible*. Someone has to say what's *fun*. That is the Lead, with Cem as tiebreaker. Without it, research-heavy teams produce encyclopaedias, not games.

## How teams communicate

**Ephemeral layer (within a session):** Claude Code agent teams. That means a shared task list with dependencies, direct teammate-to-teammate messages, and plan-approval for risky changes.

**Durable layer (across sessions), which is the source of truth:**
- `docs/specs/NNN-feature.md` is the **feature spec**: goal, player-facing behaviour, data needed, Command/Snapshot changes, and **numeric acceptance criteria**.
- `docs/research/` holds **research briefs** in a fixed template: question → findings with citations → "design hooks" (3–5 mechanics this suggests) → anachronism warnings.
- `docs/decisions/ADR-NNN.md` holds architecture and design decision records (context, options, decision, consequences).
- `playtest/reports/YYYY-MM-DD-*.md` holds **playtest reports**: metrics tables, plots, ranked issues, proposed tuning diffs.
- **GitHub Issues** (or `docs/board.md` if no GitHub) is the backlog. Labels: `team:*`, `phase:*`, `type:bug|balance|history|feature`.
- `CONTRACT.md` is the Command and Snapshot interface. It may change only through an ADR. This is what lets Engine and Graphics work in parallel.

**Handoff rule:** every handoff is an artifact plus a message pointing to it. A message on its own is not a handoff, because it disappears with the session.

**Escalation:** a disagreement between two teams goes to the Lead. Fun versus history, or any change to the vision, goes to Cem.

## Dev loops

### Outer loop: the milestone cycle (one per roadmap sub-milestone)
1. **Frame** (Lead + Cem): pick the milestone goal and the acceptance criteria.
2. **Research sprint** (Research fan-out, in parallel): history briefs and comparable-mechanics briefs. Research challenges the Lead's draft spec for anachronisms.
3. **Spec** (Lead): write the spec. Engine and Graphics review it in **plan mode** and send objections back before any code.
4. **Build** (Engine ∥ Graphics, split at the contract): Engine works test-first. Graphics builds against a mock Snapshot until the real sim lands.
5. **Verify** (Playtest): headless batch runs plus LLM-player sessions plus screenshot review, ending in a report with ranked issues.
6. **Fix and tune** (Engine/Research, data diffs from Playtest): loop back to step 5 until the criteria pass.
7. **Review** (Cem plays the build). Feedback becomes issues. The Lead updates the roadmap and ADRs.

### Inner loops
- **Engine TDD loop:** write a failing test → implement → `dotnet test` → determinism hash check. A **hook on `TaskCompleted`** blocks completion unless tests and the determinism check pass (the hooks mechanism is in the agent-teams docs).
- **Balance loop** (Playtest): parameter sweep → N seeds per point → metrics → propose a tuning diff. RuleSmith shows that LLM self-play plus Bayesian optimisation over rule parameters can reach target balance ([RuleSmith, arXiv 2602.06232](https://arxiv.org/abs/2602.06232)). The lesson for us: **use cheap scripted bots for volume and LLM players for qualitative "is this interesting" judgments**, and optimise parameters with a surrogate model, not by hand-wiggling. The balance objective, analogous to RuleSmith's loss, is a weighted sum of: price stability, the dispersion of strategy returns (no dominant strategy), the share of runs with bankruptcy or runaway, and the deviation from historical targets.
- **History-fidelity loop** (Research ↔ Playtest): Research publishes target series (cotton prices, adoption dates, urban growth). Playtest reports simulated versus historical. Large gaps go to the Lead as "fix it, or justify it as a design choice".
- **Visual loop** (Graphics): headless Godot screenshot capture → the agent reviews its own screenshots and checks them against the spec, so layout bugs get caught without Cem.

## Session operating model (practical)

- Cem works with **one Lead session per milestone**. The Lead spawns the 4 teammates using the role definitions in `.claude/agents/*.md` (research, engine, graphics, playtest), so roles stay consistent between sessions.
- Agent teams need `CLAUDE_CODE_EXPERIMENTAL_AGENT_TEAMS=1`, and an interactive Claude Code session, not headless `-p` (docs).
- At the end of each session the Lead writes `docs/handoff/latest.md` (state, open tasks, next steps), so the next session's team can start cold.
- **Guess, to validate in Phase 0:** whether full agent teams beat a single Lead with plain subagents for our case. I'd run Phase 0 with subagents only, which is cheaper, and switch to teams in Phase 1, when Engine and Graphics genuinely run in parallel.

## External (non-Claude) teams

External agents can't join Claude agent-team mailboxes, so they work **only through the durable layer**: a branch, a PR, and a `HANDOFF.md`.

Good external work has four properties:
1. It is parallel and needs no shared context.
2. It goes through a schema-defined contract.
3. It has no overlap with files the Claude teams own.
4. It benefits from a different model family, because errors are less correlated.

**Historical research data meets all four.** So the first external package is the **Historical Data Atlas**, given to a Gemini team (`handoff/gemini/`).

The Claude Research team audits a 10% random sample before merging. A second candidate for later is an **independent playtest red team**: a different model family playing the text interface and hunting for dominant strategies. Code ownership stays with Claude Engine and Graphics. Splitting code ownership across model families with no shared mailbox is where coordination costs would blow up.

## Sources
- Anthropic, "How we built our multi-agent research system": https://www.anthropic.com/engineering/multi-agent-research-system
- Claude Code docs, "Orchestrate teams of Claude Code sessions": https://code.claude.com/docs/en/agent-teams
- Addy Osmani, "Claude Code Swarms": https://addyosmani.com/blog/claude-code-agent-teams/
- Donchitos, Claude Code Game Studios: https://github.com/Donchitos/Claude-Code-Game-Studios
- RuleSmith: Multi-Agent LLMs for Automated Game Balancing: https://arxiv.org/abs/2602.06232
- "Godot is well suited for game development with AI coding agents": https://dev.to/abagames/godot-is-well-suited-for-game-development-with-ai-coding-agents-2lcm
- Victoria 3 economy deep dive (design reference): https://www.gamedeveloper.com/design/deep-dive-modeling-the-global-economy-in-victoria-3

**Viewpoint caveat:** most of the multi-agent sources come from Anthropic or the Claude Code ecosystem, so they have an interest in multi-agent being useful. The independent counterweight is the academic game-balancing literature (RuleSmith, and earlier [Pfau et al. on autonomous balance agents](https://arxiv.org/pdf/2304.08699)). I found no rigorous independent evaluation of LLM swarms building a whole game.
