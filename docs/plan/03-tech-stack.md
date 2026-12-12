# 03 — Recommended Tech Stack

*Draft, 2026-12-12. Claims about tools were checked against the sources linked. Items marked (guess) were not.*

## Recommendation

| Layer | Choice | Why |
|---|---|---|
| **Simulation core** | **C# / .NET class library, engine-agnostic and deterministic** | The economy, family, politics and tech models live here, with **no engine dependency**. It runs headless under `dotnet test` and as a CLI. That is what makes the playtest swarm possible: thousands of simulated decades per hour, no renderer. |
| **Client / view** | **Godot 4 (.NET build)** | Godot's scene and project files are plain text and it has a clean `--headless` CLI, which suits AI coding agents ([abagames on DEV](https://dev.to/abagames/godot-is-well-suited-for-game-development-with-ai-coding-agents-2lcm)). It is MIT-licensed. It scales from 2D icons (MVP) to 3D city views later. Community MCP servers exist if we want live editor control ([Coding-Solo/godot-mcp](https://mcpservers.org/servers/Coding-Solo/godot-mcp)), but the CLI is enough to start. |
| **Data** | Goods, recipes, buildings, technologies, events and people as **JSON or YAML in `data/`**, schema-validated | Research and Playtest edit data, not code. Every historical datum carries a `source:` field. |
| **Multiplayer** | **Deterministic lockstep** (send commands, not state) | This is the standard architecture for economy and RTS sims with large state (Factorio uses it). It needs determinism from day 1: fixed-point or integer money, a seeded PRNG per subsystem, stable iteration order, no wall-clock reads in the sim. A Godot .NET deterministic-lockstep library exists ([Klotho](https://godotengine.org/asset-library/asset/5234)). We will probably hand-roll a thin layer because our sim is outside Godot anyway. |
| **Repo and CI** | Git + GitHub (private) + GitHub Actions: build, tests, determinism check, 100-year soak run | This is the durable coordination substrate for the agent teams (see 04). |
| **Agent tooling** | Claude Code with agent teams, project subagent definitions in `.claude/agents/`, hooks as quality gates | See 04. |

## C# + Godot: pros and cons (Cem asked, 2026-12-12)

**Pros**
- **C# is right for the sim regardless of engine.** It is statically typed, fast (JIT, value types, `Span<T>`), and has mature testing (xUnit) and profiling tools. It is also heavily represented in LLM training data, so agents write it well and refactor it safely.
- **The C# core hedges the engine choice.** Unity is also C#, so if Godot disappoints at the "immersive" stage, the sim core moves over almost unchanged. Only the view layer is rewritten.
- **Godot is agent-friendly.** Its scene and project files are plain text and it runs headless from the CLI. It is MIT-licensed, has no royalties or runtime fees, and the editor iterates fast. Its 2D is excellent, which covers MVP through Phase 4.

**Cons**
- **C# is second-class in Godot.** Most docs and examples are GDScript. Web export isn't official yet. There is marshalling overhead on calls across the engine boundary. Our architecture keeps hot loops in the pure-.NET sim, which mostly neutralises this.
- **Godot's 3D ceiling.** It is adequate for stylised 2.5D/3D city views, but behind Unity and Unreal for large detailed scenes, and its asset marketplace is thinner.
- **Genre precedent.** Most successful indie management and industry sims shipped on **Unity/C#**: RimWorld, Cities: Skylines, Oxygen Not Included, Captain of Industry. The big historical ones (Victoria, Anno, Factorio, The Guild) use **custom engines**. Godot has few shipped deep sims so far. That is evidence of ecosystem maturity, not of capability.
- **Consoles** are harder with Godot. I'm treating that as irrelevant here.

**Alternatives, ranked**
1. **Unity + C# sim core.** Best genre precedent, stronger 3D and assets, console path. Downsides: the 2023 runtime-fee episode (since reversed) is a governance risk, its YAML/GUID scene files are harder for agents, and the editor is heavier. **This is the fallback, and it is cheap because the sim is C#.**
2. **Browser (TypeScript + PixiJS/Three.js).** Fastest MVP and trivially shareable. Multiplayer over WebSockets is easy and Playwright playtesting comes for free. The sim would be TS (slower, weaker numeric typing) and the visual ceiling is lower.
3. **Rust + Bevy.** ECS and determinism are excellent. API churn between versions and weak UI make it agent-hostile today.
4. **Unreal.** Best visuals. C++ iteration is slow and it is overkill for a management sim.
5. **Custom (C# + MonoGame/Raylib).** Total control, no editor. Writing UI from scratch is a large tax.

**Verdict:** Godot for agent ergonomics and licensing, with Unity kept as a live fallback. The engine decision is effectively **reversible until the Phase 6 graphics push**, because nothing engine-specific touches the sim. We should revisit at the end of Phase 4.

## Why not the alternatives (summary)

- **Unity**: binary-ish `.meta` and GUID references make it harder for agents to edit safely, and licensing has been volatile. Its tooling is stronger, but that isn't decisive for us.
- **Unreal**: overkill for a management sim. C++ iteration is slow for agents.
- **Rust + Bevy**: lovely for ECS sims, but the API still churns between versions. That raises agent error rates (agents write against stale APIs). It also has a weaker UI story.
- **TypeScript + PixiJS (browser)**: the fastest path to a playable MVP and the easiest to playtest with Playwright. Graphics would hit a ceiling when you want "immersive", and the sim would need rewriting or porting. It is a credible **fallback for the MVP view only**, because the sim core is separate. (Option B below.)
- **GDScript for the sim**: dynamic typing and weaker tooling for a large numeric model. Fine for UI glue.

## Known risks

1. **Godot C# can't export to the web officially yet.** As of Godot 4.5 there is a prototype only ([Godot blog](https://godotengine.org/article/live-from-godotcon-boston-web-dotnet-prototype/), [docs](https://docs.godotengine.org/en/4.5/tutorials/export/exporting_for_web.html)). Target **desktop (Windows, then macOS and Linux)**. That is fine for this genre.
2. **Floating point and determinism.** Use fixed-point (e.g. `long` in pence or farthings, rates in basis points) for money and quantities in the sim. CI check: same seed and same command log must give the same state hash on all platforms.
3. **Sim performance.** Fine at the MVP scale (~10 towns, ~30 goods, ~10² firms). If we later model individual households, we'd need a data-oriented layout (arrays of structs). That is a guess at what's needed, not a measured need.

## Architecture sketch

```
data/  (JSON/YAML + JSON Schema)          ← Research owns
  goods, recipes, buildings, techs, events, people, cities
sim/   (C# lib, no Godot refs)             ← Engine owns
  World state · Tick pipeline: production → transport → markets → households → politics
  Command API (all player/AI actions are serialisable commands)
  Snapshot API (read-only view model for clients)
sim.cli/  run N years headless, dump metrics CSV/JSON   ← Playtest drives
sim.tests/  unit + property + determinism tests
client/ (Godot 4 .NET)                     ← Graphics owns
  reads Snapshot, issues Commands; never mutates sim directly
net/   lockstep command relay               ← Engine, Phase 5+
```

The **Command/Snapshot boundary** is the key contract. It lets Graphics and Engine work in parallel. It makes multiplayer (commands are what get networked), replays and save files cheap. It also lets the playtest bots and LLM playtesters use the same interface as a human.
