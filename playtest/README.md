# Playtest

Bots that play the headless sim through the public contract (`CONTRACT.md`), a batch runner, and
balance reports. Owner: Playtest. Nothing here touches `src/`; the sim is used only via
`Simulation`, commands, snapshots, `QuoteBuy/QuoteSell` and `Clone()`.

```bash
dotnet build playtest/IRGuild.Playtest.sln -c Release && dotnet test playtest/IRGuild.Playtest.sln -c Release
PT="dotnet playtest/IRGuild.Playtest/bin/Release/net8.0/irguild-playtest.dll"
$PT list                                                   # agent specs
$PT batch --modes solo,pairs,league --agents all --seeds 200 --years 50 --out /tmp/b [--start gentry]
$PT trace balanced:utility 1 20                            # one game, every command and event
python3 playtest/tools/report.py /tmp/b --md playtest/reports/YYYY-MM-DD-topic.md   # needs pandas
python3 playtest/tools/price_stability.py metrics.csv      # single CLI run (Phase 0 tool)
```

## Architecture (mechanic-agnostic, decision models pluggable)
1. **Action layer** — `Core/CandidateGenerator` enumerates *plans* (bundles of contract commands:
   build, upgrade, vertical chain, trade route, closure) from the static data, each scored with the
   sim's own price-impact quotes. New buildings/goods/links appear as candidates automatically; a new
   command type needs one generator method.
2. **Decision layer** — `Policies/IPolicy.Choose(context, candidates, persona)`. Implementations:
   - `UtilityPolicy` (tier 1): myopic return with a concentration penalty. Cheap; thousands of seeds.
   - `RolloutPolicy` (tier 2): forks the world with `Simulation.Clone()`, plays each top-K plan forward
     H months, scores terminal net worth + capitalised run-rate. Note: forks see the seeded future, so
     this is an upper bound on foresight.
   - `RandomPolicy`: control; anything that can't beat it is not a strategy.
   - `ExternalPolicy` (tier 3): JSON lines over stdio to any process (LLM strategist, a typed judgment
     model such as Jev, an RL policy, a human). Optional `+rollouts` precomputes each candidate's
     simulated outcome and flags dominated candidates in code. Reference: `policies/ranker_stub.py`.
3. **Personas** — `Persona` θ = (hurdle, reserve, risk aversion, max new per review, review period,
   plan families). Greedy/cautious/trader/industrialist/integrator/balanced are presets; an optimiser
   can search θ directly.
4. **Probes** — `SplitOrderPumpAgent` (order-splitting money pump; regression test now that pricing is
   exact-integral). Add one agent per suspected exploit.

## Modes and metrics
- `solo`: each agent alone in the player seat vs the scenario's AI rivals; `baseline` = AI only.
- `pairs`: every pair incl. self-play (external firms) → EGTA payoff matrix, replicator equilibrium.
- `league`: all agents in one world. Seats act in rotating order each tick.
- Scored on `FirmSnapshot.NetWorth` (liquidation value). Bankruptcy = game over = CAGR −100%.
- Output CSVs: `worlds, seats, yearly, markets, ai`. Reports: `reports/YYYY-MM-DD-*.md`.

## Next
CMA-ES over persona θ (best-response search), MCTS with progressive widening, LLM/Jev strategist via
`ExternalPolicy` (needs an API key), history-fidelity metrics vs `data/history` once series land.
