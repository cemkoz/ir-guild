# Project handover to ChatGPT: everything

Written 2026-12-14 at `main` `1409cf4` (PR 244). From now on ChatGPT/Codex owns the whole project: the sim, the data and balance,
playtesting, research and the client. Before this, Claude threads owned the sim and ChatGPT owned the client. Read this file first,
then `CLAUDE.md` (its rules still apply; only the name is out of date), `CONTRACT.md`, and the client handover
[`docs/handoff/3d/README.md`](../3d/README.md).

**Your instructions, in short**
1. Cem is the Creative Director. He decides design, balance and history-versus-fun trade-offs. He does not review code.
2. Keep the sim deterministic (section 3). That rule protects saves and multiplayer and cannot be broken.
3. A change is done when `scripts/quality-gate.sh` passes. A change that moves balance is also done only when the balance gate
   (section 5) says it is no worse than `main`.
4. **Standing merge rule (Cem, 2026-12-14):** "merge anything that passes CI and the balance gate, and only ask me about balance
   choices". Merge your own PRs on green. Put balance choices to Cem as 2–4 options with numbers and a recommendation.
5. Show Cem a mock (or a still) of any new screen or redesign and get his approval **before** building it.
6. Every historical number in `data/` cites a source. Placeholders say so. Never invent a number and present it as historical.
7. Report to Cem in short, sharp, analytical notes: the result and the numbers first.

Contents: 1 Repo and tools · 2 Build, CI, release · 3 Sim architecture and determinism · 4 ADR index · 5 Balance gate, scorecard,
bots and probes · 6 Data generators · 7 Cem's standing rules and decisions · 8 Open decisions and parked items · 9 Work in flight ·
10 Research and data sources · 11 Hand-off loose ends

---

## 1. Repo and tools

| Path | What |
|---|---|
| `src/IRGuild.Sim/` | Deterministic sim (C#/.NET 8, no engine refs). `Simulation.cs` (API), `World/` (state), `Systems/` (economy, firms, AI, credit, towns, booms, institutions, wages…), `Trade/` (quotes, logistics, agencies), `Technology/`, `Dynasty/`, `Politics/`, `Press/`, `Lines/`, `Numerics/` (Fixed, FixedMath), `Random/` (Rng), `Hashing/` (StateHasher), `WorldSnapshot.cs` |
| `src/IRGuild.Net/` | Lockstep multiplayer (protocol 11), relay client |
| `src/IRGuild.Sim.Cli/` | `irguild-sim`: headless runs and the calibration/report tools (section 5) |
| `tests/IRGuild.Sim.Tests/` | ~65 xUnit files: unit, determinism, invariants, calibration guards, lockstep soak |
| `data/game/*.json` + `data/schemas/` | Game data the sim loads; every record has `calibration` |
| `data/history/` | Historical Data Atlas (YAML series), section 10 |
| `client/` | Godot 4.8 .NET client (net10.0). See the 3D handover |
| `playtest/` | Bot harness (`irguild-playtest`), calibration scorecard, reports |
| `tools/` | Data generators (section 6), art generators (`tools/art/`), `validate_data.py` |
| `relay/` | Cloudflare Worker relay for online multiplayer (room codes) |
| `docs/` | `plan/` (vision, roadmap), `decisions/` (ADRs), `specs/`, `research/`, `art/`, `handoff/` |
| `.claude/agents/*.md` | Role definitions used by the Claude threads (lead, engine, graphics, playtest, research). Useful as role briefs |

## 2. Build, CI, release

```bash
# .NET 8 SDK (sim) and .NET 10 (client): curl -sSL https://dot.net/v1/dotnet-install.sh | bash -s -- --channel 8.0 ; export PATH=$HOME/.dotnet:$PATH
dotnet build -c Release          # warnings are errors; the banned-API analyzer (RS0030) runs here
dotnet test
dotnet run --project src/IRGuild.Sim.Cli -- run --seed 42 --years 100 --metrics /tmp/m.csv
pip install jsonschema pyyaml pandas && python3 tools/validate_data.py
scripts/quality-gate.sh          # schemas + build + tests + two 100-year runs with the same hash
```
- **CI** (`.github/workflows/ci.yml`, every push and PR): data schemas; build + test + 100-year soak on Linux, Windows and macOS;
  **same state hash on all three OSes**; Godot client compiles; price-stability report (informational).
- **Playtest CI** (`playtest.yml`): harness tests and a smoke batch; manual runs take seeds/years.
- **Release** (`release.yml`): Windows zip on GitHub Releases as `build-N`. Manual run always publishes; pushes to main and a
  3-hourly schedule publish only if `client/`, `src/` or `data/game/` changed and the last release is ≥ 3 h old (Cem wants few builds).
  Release builds write `build.txt`; a multiplayer host rejects guests on another build.
- **Relay** (`relay.yml`): deploys only on `relay/src` or `wrangler.toml` changes and waits while `/status` shows rooms. A deploy
  restarts every room and drops live games: never force-deploy while Cem plays. Secrets `CLOUDFLARE_API_TOKEN`, `CLOUDFLARE_ACCOUNT_ID`.
- The Claude hooks in `.claude/settings.json` ran the quality gate on every stop. Without them, run it yourself before each merge.

## 3. Sim architecture and determinism

**ADR-001, non-negotiable.** The sim must give bit-identical state from (data, seed, command log) on every OS and CPU.
1. No floating point in `src/IRGuild.Sim`. Money is `long` farthings (£1 = 960). Quantities are `long` units of the good.
   Ratios are `Fixed` (Q32.32). Transcendentals come from `FixedMath`. Decimals in data enter through `Fixed.FromDecimal`.
2. No `System.Math`, `System.Random`, wall clock, `GetHashCode`, `Guid.NewGuid` or `Parallel`. `BannedSymbols.txt` makes them build errors.
3. Randomness only from `Rng.ForSubsystem(seed, "<name>")`, one stream per subsystem, with a **fixed number of draws per tick**
   whatever the data, so new content doesn't shift other streams.
4. Iteration in canonical order: dense arrays indexed by ids sorted ordinally. Never iterate a `Dictionary`/`HashSet` in sim logic.
5. All state lives in `WorldState` and is hashed by `StateHasher`. **A new field goes into the hasher in the same change.**
6. Outside changes come only as `SimCommand`s, applied at the start of their tick. Clients never mutate state.

**Clock.** 1 tick = 1 day, 7-day weeks, 28-day months, 336-day years. The tick pipeline order is part of the contract
(`CONTRACT.md`): commands → (January) annual steps: population, supply shocks, technology diffusion, dynasty year, credit year,
lines → weekly: offtake roll, press issue, buy orders, works, warehouse pass, carriers, households, fills → month end: prices,
booms, credit month, accounts and bankruptcy, press. A 36-month burn-in before 1770 settles opening prices.

**Core economics in one paragraph.** Each town has markets per good, priced from stock against a target by a clamped iso-elastic
curve (exact integral, so split orders cost the same). Background makers supply the 1770 baseline and run when they break even
(prices settle where background makers break even, at about conversion × 1.6 × wage factor). Background carriers close regional
price gaps over links with capacity and era-dependent modes. Firms (the player, AI houses, external seats) build works on plots,
use technology methods, trade through standing orders and paced selling, borrow from local banks, and are run by families whose
know-how gates what they can build.

**Saves and lockstep.** A save is start + seed + AI settings + tick + state hash + command log; loading replays it. So any rule
change breaks old saves: bump the client's `SaveGame.RulesVersion` and note it in `CONTRACT.md` (current: **5**; PR 246 makes
it 6). Multiplayer is lockstep: the host serialises all seats' commands into one step stream; guests compare hashes; a drifted
guest is rebuilt from the host's journal. Peers must match build, data hash and `Wire.ProtocolVersion` (11; bump it when the wire
or command set changes). `LockstepSoakTests` + `CommandFuzzer` cover every command type by reflection; `WireCoverageTests`
fails when a new command can't round-trip.

**Contract changes** (commands, snapshot shape) and changes to the determinism scheme or data shape need an ADR in
`docs/decisions/` and an entry in `CONTRACT.md`. Prefer additive snapshot fields.

## 4. ADR index (`docs/decisions/`)

| ADR | Decision | State |
|---|---|---|
| 001 | Deterministic, engine-free sim core | accepted |
| 002 | Data formats and provenance | accepted |
| 003 | City plots (`<kind>-<n>` ids) | accepted |
| 004 | Daily clock, deep markets, secular trends, integration wedge | accepted |
| 005 | Gap-sized background carriers; span of control (managers, agency loss) | accepted |
| 006 | Bank credit (overdraft) | superseded by 014 |
| 007 | Transport eras, freight classes, shared link capacity | accepted |
| 008 | International trade (abroad ports, insurance, EIC closures) | accepted |
| 009 / 010 | Lockstep multiplayer; Cloudflare relay with room codes | accepted |
| 011 | Parliament and politics (Acts, debates, parties, private Acts, bills, leagues) | accepted |
| 012 | Technology vintages (methods, diffusion, retrofit/rebuild, patents) | accepted |
| 013 | Dynasty (family, know-how, marriage, status, traits, seats) | accepted |
| 014 | Loan contracts and local banks, usury cap, panics | accepted |
| 015 | Specialised AI houses, count and difficulty | accepted |
| 016 | Market overhang loss | accepted |
| 017 | Wage model (historical index, adaptive after labour debates) | accepted |
| 018 / 019 / 020 | Metal chains; chemicals, electricity, rubber, motor; petroleum, dyes, magnetos, telephones | accepted |
| 021 | Profit-rate levers: convex agency loss, entry booms | accepted |
| 022 / 023 / 024 | Canals and railways as projects; telegraph news lag; overseas agencies | accepted |
| 025 | Integration frictions (depth spreads, restart cost, stock carry) | accepted |
| 026 | Towns grow from what is built in them | accepted |
| 027 | Standing orders, paced selling, warehouses | accepted |
| 028 | Civic institutions | accepted (phases 1–2) |
| 029 | Hand-set staffing for player works | accepted |
| 030 | Newspapers | accepted |
| 031 | Background trading house (carriers pay the wedge, k = 1.2) | accepted; **incumbents parked** |
| 032 | Custom family start (preset/town/expertise) | accepted |
| 033 | (number unused) | — |
| 034 | Class-income demand; works-to-firm bridge (two ADRs share 034) | accepted |
| 035 | AI houses' liquidity and trade choice by return | accepted |
| 036 | Experience tiers: know-how build gate, expert managers | accepted |
| 037 | Historical headlines | file says proposed; shipped in PR 228 |
| 038 | Construction bills (works paid partly in goods) | shipped **off** |
| 039 | Sell orders replace the works' auto-sell switch | accepted |
| 040 | Playtest fields (flows, order tries, quotes, sites) | accepted |
| 041 | Steam spinning mills on town and wharf plots | PR 246, open |

## 5. Balance gate, scorecard, bots and probes

Build the tools once: `dotnet build -c Release && dotnet build playtest/IRGuild.Playtest.sln -c Release`.
`CLI=src/IRGuild.Sim.Cli/bin/Release/net8.0/irguild-sim.dll`, `PT=playtest/IRGuild.Playtest/bin/Release/net8.0/irguild-playtest.dll`.
Any tool takes another data folder with `IRGUILD_DATA=DIR` (or `--data DIR`): copy `data/game`, edit the copy, compare.

### 5.1 The balance gate (run before merging anything that moves balance)
`tools/goods/gate.sh DATA_DIR OUT_DIR 8 131` (arrives on main with goods wave 1; until then it is on branch
`claude/goods-wave1-1797224914`). It runs: price stability on 3 hands-off seeds × 141 years; sector returns and regional gaps →
scorecard; AI houses survival and concentration (hands-off and against bots, 80 years); a solo bot batch (30 years); gluts.
Output `OUT/summary.txt`. **Pass = no worse than `main` run the same way.** Reference figures on main (after PR 244):

| Measure | Main | Note |
|---|---|---|
| Price-stability flags | 28 / 720 | `playtest/tools/price_stability.py` against `price_paths.json` history |
| Scorecard J (hands-off) | 22.5k | Σ z² over the T10 moments; lower is better |
| AI houses alive | 158 / 160 | `houses` lineups × seeds |
| Top-house share of house net worth | 0.55 | mean over lineup × seed of max/sum |
| League bots alive | 36 / 40 | |

Wave 1 + cotton fix measured 1.3% flags, J 8.1k, 159/160, 0.57, 38/40. Expect these references to move when wave 1 lands: re-run
the gate on main and keep the new numbers.

### 5.2 Calibration tools and their pass bands
| Tool | Command | Pass |
|---|---|---|
| Scorecard | `$PT gaps 8 131 OUT && $PT sectors 8 131 OUT && python3 playtest/calibration/scorecard.py OUT [--lineup league]` | J no worse than main; log changes in `playtest/calibration/LOG.md` |
| Price stability | `$CLI run --seed N --years 141 --metrics m.csv` then `python3 playtest/tools/price_stability.py m.csv` | no new flags |
| Towns | `$CLI towns-calibrate --seeds 8 --passes 4 --write` (~15 min); `towns-report`, `towns-stress --seeds 4`, `towns-civic --seeds N --town ID` | census within ±7% for 1801–1911; **re-run after any economics change** (the census test depends on it) |
| Politics | `$CLI politics-calibrate --seeds 300 --bread-runs 16 --passes 3 --write` (~1.5 min); `politics-report --seeds 64` | hands-off median passage within ±2 years of the statute; re-run after any Act, lever or hazard change |
| Dynasty | `$CLI dynasty-report --seeds 24 --years 144 [--force-trait id --brief]` | all 17 moments in band (`docs/research/dynasty-calibration.md`) |
| Experience | `$CLI experience-report [--data DIR]` | rush bot builds no steelworks in 12 years; climb bot can |
| Press | `$CLI press-report --seeds 6` | circulation plausible (penny-press shares) |
| Technology | `python3 tools/tech/diffusion_report.py`, `chain_report.py` (CLI `--metrics`, `--tech-metrics`) | diffusion RMSE ≈ 0.07 over 12 anchors |
| Lines | `$CLI run … --lines f.csv` | openings within ±2 years; rail net return 1850–99 ≈ 3.4–4.4% |
| Wages/credit | `$CLI run … --wages w.csv --credit c.csv` | 1825 panic in most seeds; ~15% of banks fail |

### 5.3 Bots and probes (`playtest/README.md`)
- `$PT batch --modes solo,pairs,league --agents all --seeds 200 --years 50 --out /tmp/b [--start gentry]`, then
  `python3 playtest/tools/report.py /tmp/b --md playtest/reports/YYYY-MM-DD-topic.md`.
- Agents: passive, greedy, cautious, trader, industrialist, integrator, balanced × policies `utility` (myopic), `rollout`
  (Clone forks, an upper bound on foresight), `random` (control), `external` (JSON lines over stdio for an LLM/Jev policy).
- Probes: `houses SEEDS YEARS OUT [n] [difficulty]` (AI survival and concentration), `contention`, `sectors`, `gaps`, `booms`,
  `economics`, `impact`, `cashflow`, `trace`, `league-trace`. `SplitOrderPumpAgent` is a regression probe for the order-splitting pump.
- Scoring: net worth = liquidation value; bankruptcy = CAGR −100%. Measure profit rates on operating assets, not net worth.
- A/B method for rule changes: two worktrees (main and variant), same seeds, paired per-seed differences of the CLI `firms:` lines.

## 6. Data generators (re-run after edits; never hand-edit their outputs)
| Output | Generator | Then |
|---|---|---|
| `technologies.json` (methods, chains) | `tools/tech/build_chains.py` then `tools/tech/build_methods.py` | `chain_report.py`, `diffusion_report.py`, gate |
| `towns.json` (census, base path, growth plots, editions) | `tools/towns/build_towns.py --keep-base` | `towns-calibrate --write` |
| `dynasty.json` (families, traits, know-how, tiers, experts) | `tools/gen_dynasty.py` | `dynasty-report`, `experience-report` |
| `wages.json` (real wages by town) | `playtest/calibration/build_wages.py` | scorecard |
| goods wave 1 (goods, recipes, works, towns, links, classes) | `tools/goods/wave1.py` (`--out DIR` to test, `--in-place` to switch on) | `towns-calibrate --write`, gate |
| `politics.json` α | `politics-calibrate --write` | `politics-report` |
| client `assets/compendium/arts.json` | `tools/art/compendium_data.py` (from `data/history/technologies.yaml`) | — |
| town plans and plots.json | `tools/art/city/run.py [--eras] <town>` | see `client/assets/city/README.md` |
Other `data/game` files (economy, lenders, booms, lines, institutions, newspapers, headlines, scenario, sectors, classes, links)
are edited by hand; keep `calibration` honest.

## 7. Cem's standing rules and decisions

**Process**
- Merge on CI + balance gate; ask Cem only balance choices (decision with options, numbers, a recommendation).
- Broad autonomy on balance: when a mechanic looks off, research it, prototype realistic fixes, test them, then present options
  and trade-offs. Cem picks what lands when behaviour changes noticeably.
- Mock first for any new screen or redesign. Don't restyle existing screens without an approved mock.
- New content (goods waves) lands **gated and off by default** until it passes the balance gate ("I don't want the economy to break").
- Few builds: threads say "merged"; releases go out in batches.
- Never touch branches or PRs that are not yours or the Gemini team's.

**Design**
- Original game only; genre mechanics only. Title: "A Nation of Shopkeepers: Industry and Dynasty, 1770–1914".
- Counterfactuals are fully open: model mechanisms, not scripted outcomes; calibrate so hands-off runs centre on history.
  Set constraints from independent data (freight rates, capacities) and use price gaps only as validation.
- The game runs at about UK/6 scale: compare outputs to history ÷ 6.
- The main difficulty curve is adapting to frontier technology as supply chains lengthen (to cars and telephones).
- **Rivals are industrialists only**, like the player. No trading-house rivals; neutral trade is done by background carriers.
  Six AI houses, default four (Halden, Corvell, Marrick, Ashworth); difficulty easy/normal/hard with no cheats.
- Simple stays simple: local buying and selling are one-click defaults (every new works gets a "sell surplus here" order at 70%
  of the price); orders, routes and floors are the optional layer for experienced players.
- Player works never stand themselves down: staffing is set by hand. AI houses keep the hysteresis rule.
- Debt is never costless: discrete contracts with fees, scarce early, usury cap, panics.
- Know-how gate: no spamming tier-III works without the experience (option B: each tier-III works needs its own manager with k ≥ 0.6).
- Land stays a 3% status asset; land rent is shown against drawings.
- Newspapers: two papers (Manchester Guardian 1821, The Times 1785); player text has no effect; effects come only from structured choices.
- Free-text speeches: a deterministic clerk labels them; no LLM link ("keep the free-text for now but without a claude API link").
- Money is shown in decimal pounds; no "batches" in the UI; big type, little text, detail in hover cards.
- Town editions: the year picks the style; the sim picks the features.

## 8. Open decisions and parked items

**Waiting on Cem or on a measurement**
- Goods wave 1: approved; being regenerated and gated (section 9). Then recheck **rival withering**: in 6-house probes only ~2.4/6
  houses thrive (net worth > £5k); Cem chose to wait for wave 1 before touching rivals.
- Goods wave 2 (Glasgow, Bristol, West Indies port, remaining ~20 goods): approved in principle, not started.
- Steam mule mill plot kinds and buy caps labelled as market price: PR 246 (ADR-041).
- The Times printing from 1770 (ahistorical) vs no paper before 1785: PR 229.
- Home town giving a real edge in custom starts (gentry in Sheffield +1.35 pp CAGR; merchants see no town effect).
- Dynasty choices Cem has not reviewed: younger sons leave at 30; AI houses put 4% of cash over £3k into land a year; extinct
  landed lines pass to an heir-at-law; titled families lose 2.5× standing marrying down; Family tab opens and pauses each January.
- AI houses hoard cash after ~1800 (debt/assets 0.01–0.04 vs history 0.2–0.4); whether houses should pay drawings into land or funds.
- Steel −50% in 1850 hands-off since the experience gate (ADR-018 refit open).

**Parked by Cem** (don't build without asking): incumbent works (ADR-031); stock market / railway mania; savings outlets and
capital outlets (Consols, lending); random event system; leased ground and ground rents (plots v2 step 3); AI buying newspapers,
share prospectuses; charging AI restart costs to ProfitTrend; strict settlement, death duties, AI marriage strategy.

**Known gaps** (fix when relevant): AI stances on register/bounty/duty/regulation Acts; import duties not wired into arrivals;
hardware/cutlery still take pig iron; machinery is final demand only; `AiSystem` ignores some method choices; 13 places in `src`
assume a recipe's `Outputs[0]`; the Halden cotton house is fragile (yarn glut); forges become unbuilt under any nerf;
works' auto-sell used to reset player floors (check after ADR-039); bots need an API key for the Jev/LLM policy.

## 9. Work in flight at hand-over
| Item | Where | State |
|---|---|---|
| Goods wave 1 | branch `claude/goods-wave1-1797224914`; "Broaden the goods catalogue" thread | Cem approved; regenerating on main and gating (~1 h). Lands with `gate.sh`, Leeds and the Potteries, ~14 works types. Must delete the interim soda `industrialDemandPerMonth` in `cities.json` when soap/glass consume soda |
| ADR-041 steam mills on town/wharf plots; buy caps as market price | PR 246 | open; `RulesVersion` 6 |
| The Times from 1770 | PR 229 | open, Cem's call |
| AI burden bills | PR 204 | open |
| Overseas agents' commission 2.5% / 5% | PR 184 | open |
| Mineral deposits under pithead plots; distress sale | PR 116 | open since 2026-12-13; client badge patch parked in `docs/handoff/gui/parked/` |
| Client features | Codex PRs 214–235 (integration 230) | open; see the 3D handover |
| 3D client handover | PR 245 | this hand-over's companion |

## 10. Research and data sources
- **Historical Data Atlas** `data/history/`: `series/<id>.yaml` (112 series: prices, outputs, populations, wages, moments with
  low/high bands), `goods.yaml`, `recipes.yaml`, `technologies.yaml` (tech register, eras I–IV), `acts.yaml` (82 Acts),
  `debates.yaml`, `events.yaml`, `dynasties.yaml` (40 families + wealth by era). Schemas in `data/schemas/history/`. The sim never
  reads it; `data/game` cites it as `"calibration": "historical:<series id>"`.
- Produced by the external **Gemini** team from task packages in `docs/plan/handoff/gemini/` (`README.md` brief, `schemas.md`,
  `tasks.md` T1–T18; T18 = wave-1 goods prices, outputs and per-head consumption). Gemini works on `gemini/T*` branches and acts on
  PR review comments; give it feedback as review comments. Claude audited ~10% of each delivery at plausibility level
  (`docs/research/audits/`). When Gemini was idle, Claude did first passes from the literature with provenance in `notes`
  (`docs/research/claude-takeover/`). Open data gaps: Silberling bankruptcy series, elite sorting matrix, annual turnpike/estate
  Act counts, input prices for rubber/petroleum/nitrates/copper.
- Mechanic notes in `docs/research/`: comparable-games study (R1–R8), Parliament/Acts mechanic (Great Debates approved),
  marriage market, status mechanic (positional status, state capture with Reform and league brakes), transport/credit starter,
  technology data format and starter set, dynasty calibration.
- Calibration log: `playtest/calibration/LOG.md`. Reports: `playtest/reports/`.

## 11. Hand-off loose ends
- Much working material (mocks, gate reports, patches, design drafts) is in the Claude project's shared folder, not the repo:
  goods proposal and wave-1 gate report, experience design v0, logistics design and mocks, institutions and estate mocks, the GUI
  audit's full-resolution baselines. Ask Cem for any you need; the repo copies are in `docs/handoff/gui/` and `docs/specs/`.
- Claude ran an hourly "Gemini PR watcher" that audited and merged `gemini/*` PRs. Once ChatGPT owns research, that duty is yours:
  validate (`tools/validate_data.py`), spot-check sources, merge.
- `docs/handoff/latest.md` is the running project log; update it at the end of each working session.
