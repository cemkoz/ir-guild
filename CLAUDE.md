# IR Guild — instructions for Claude sessions

A dynasty-and-industry simulation set in Britain, 1770–1914. Original game; genre mechanics only
(no names, art, building lists or tech trees from The Guild, Anno, Victoria or any other game).
Creative Director: **Cem** (final say on design and on history-vs-fun trade-offs). Vision and plan: `docs/plan/`.

## Layout
| Path | What | Owner |
|---|---|---|
| `src/IRGuild.Sim/` | Deterministic sim core (C#/.NET 8). **No engine references.** | Engine |
| `src/IRGuild.Sim.Cli/` | Headless runner `irguild-sim run --seed N --years N [--metrics f.csv]` | Engine |
| `tests/IRGuild.Sim.Tests/` | xUnit: unit, determinism, invariants | Engine |
| `data/game/` | Game data (JSON) the sim loads. Every record has `calibration`. | Research (values), Engine (shape) |
| `data/schemas/` | JSON Schemas for `data/game` and `data/history` | Engine + Research |
| `data/history/` | Historical Data Atlas (YAML, sourced). External Gemini team writes here. | Research / Gemini |
| `client/` | Godot 4.8 .NET client (net10.0; own `global.json`). Reads snapshots, sends commands. UI built in C# (`client/scripts/`), styling in `UiTheme.cs`. | Graphics |
| `playtest/` | Bot strategies, analysis tools, `reports/` | Playtest |
| `docs/specs/` `docs/decisions/` `docs/research/` `docs/handoff/` | Specs, ADRs, research briefs, session handoffs | Lead / Research |
| `CONTRACT.md` | Command + Snapshot API between sim and everything else. Changes need an ADR. | Lead |

Agent role definitions: `.claude/agents/{lead,research,engine,graphics,playtest}.md`. Do not edit files another role owns; send the owner a note via a spec, issue or handoff file instead.

## Commands
```bash
dotnet build -c Release                 # warnings are errors; banned-API analyzer runs here
dotnet test                             # all tests
dotnet run --project src/IRGuild.Sim.Cli -- run --seed 42 --years 100 --metrics /tmp/m.csv
python3 tools/validate_data.py          # schemas (pip install jsonschema pyyaml)
python3 playtest/tools/price_stability.py /tmp/m.csv
scripts/quality-gate.sh                 # everything above + 2-run determinism check
# Client (needs .NET 10 SDK + Godot 4.8 .NET):
dotnet build client/IRGuildClient.csproj
godot --path client -- --start merchant --demo --advance 12 --tab firm --screenshot /tmp/shot.png
# town layer: add --view town [--city manchester] [--plot riverside-2]   # headless check via xvfb-run
```
Windows builds are published by `.github/workflows/release.yml` (GitHub Releases) by hand or every 3 hours if the game changed on main — not on every push. Threads say "merged"; the coordinator announces releases.
If `dotnet` is missing: `curl -sSL https://dot.net/v1/dotnet-install.sh | bash -s -- --channel 8.0` then `export PATH=$HOME/.dotnet:$PATH`.

## Determinism rules (ADR-001) — non-negotiable
The sim must produce bit-identical state from (data, seed, command log) on every OS and CPU.
1. **No floating point in `src/IRGuild.Sim`.** Money = `long` farthings (£1 = 960). Quantities = `long` units. Ratios/rates = `Fixed` (Q32.32). Transcendentals = `FixedMath`. Data-file decimals enter via `Fixed.FromDecimal`.
2. **No `System.Math`, `System.Random`, wall clock, `GetHashCode`, `Guid.NewGuid`, `Parallel`.** Enforced by `BannedSymbols.txt` (build error RS0030).
3. **Randomness** only via `Rng.ForSubsystem(seed, "<name>")`, one stream per subsystem. Draw a fixed number of values per tick regardless of data, so adding content doesn't shift other streams.
4. **Iteration order** is canonical: dense arrays indexed by ids sorted ordinally. Never iterate a `Dictionary`/`HashSet` in sim logic.
5. **All state lives in `WorldState`** and is hashed in `StateHasher`. New field ⇒ add it to the hasher in the same change.
6. **Outside changes go through `SimCommand`s**, applied at the start of their tick. Clients never mutate state.

## Working rules
- Test first for sim changes. A change is done only when `scripts/quality-gate.sh` passes (the Stop/TaskCompleted hooks run it).
- Every historical number in `data/` cites a source (`data/history` series id or citation). Placeholders say `"calibration": "placeholder-phase0"`. Never invent a number and present it as historical.
- Counterfactuals are open: model mechanisms, not scripted outcomes. Calibrate so hands-off runs centre on history.
- Decisions that change the contract, determinism scheme or data shape get an ADR in `docs/decisions/`.
- End each working session by updating `docs/handoff/latest.md` (state, open tasks, next steps).
- Cem prefers short, sharp, analytical reports: results and numbers first.
