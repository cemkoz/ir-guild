# ADR-011: Parliament and politics module

**Status:** accepted (2026-12-13). **Design:** `docs/research/parliament-acts-mechanic.md` (§2–§5, §3b Great Debates) and
`docs/research/status-mechanic.md` (§4–§6), both approved by Cem.

## Decision
Politics is a self-contained module, `src/IRGuild.Sim/Politics/`, with its own data file `data/game/politics.json`
(schema `data/schemas/game/politics.schema.json`). Absent file ⇒ `GameData.Politics.Enabled == false` and the module is inert.

### Hooks in the core (agreed with the engine thread)
| Where | What |
|---|---|
| `WorldState.Politics` | all politics state (`PoliticsState`), deep-cloned, hashed by `PoliticsState.Write` from `StateHasher` |
| `Simulation(..., interactiveDebates = false)` | `true` pauses for Great Debates; must be equal on all lockstep peers |
| `Simulation.Step` | after due commands: `if Paused return` (no tick advance while a debate is open); month end: `PoliticsSystem.MonthEnd` before accounts |
| `Simulation.DebateOpen` | read-only; `StepMonth` returns early when a debate opens |
| `FirmActions.PlotCount/PlotKind/PlotId/PlotIndex/PlotReservedFor` | data plots + extra plots from private Acts (`"<kind>-x<n>"`), reserved for the promoter; `FreePlot`, `AiPlot`, `Build`, snapshots go through them |
| `WorldSnapshot.Politics` | `PoliticsSnapshot` (null when disabled) |

### Model (all `Fixed`, no floats)
- **Session** = end of `sessionMonth` (July). Per proposed Act: logit L = α_a + β Σ_f w_f u_f + γ O_a + δ_b·bread_a·B + δ_θ·threat_a·Θ + θ(S − ½).
  S is a Tullock share with r = 0.5 on baseline organised pressure (faction weight × organisation × stake × £base) plus families'
  efforts; the "no" side is multiplied by `blockAdvantage` (blocking cheaper).
- **Major Acts**: a gate draw σ(L + gateOffset) decides whether the Act reaches a division; the division passes with σ(L + divisionOffset).
  Exactly two draws per proposed Act per session from its own stream `politics:act:<id>` (bills: `politics:bill:<id>`).
- **Calibration**: `irguild-sim politics-calibrate` records bread series from full runs, replays politics alone, and bisects α_a so the
  share passed by the statute year crosses ½ (median = history). `irguild-sim politics-report` validates on full runs.
- **Grievance/threat** (status note §5): yearly Γ_j = ρΓ_j + bread term + Σ active levers × visibility × incidence × usage. Θ = σ(κ(Σω Γ − θ*)).
  Θ raises Reform-type hazards; riots (draw 1) hit the most notorious family; a revolution tail (draw 2) switches every lever off.
- **Capture** (status note §4): pocket boroughs (seats, rising price, dissolved by the 1832 Act), places (salary; need σ ≥ minSigma),
  bills from templates (bounty, duty, regulation, burden on a rival), blocking rivals' private Acts. Targeted actions build hostility;
  hostility cuts the cost of founding a League (Olson brake); League members' effort is multiplied and raises the Act's opinion.
- **Effort conversion** falls as Reform, Ballot and Corrupt Practices Acts pass (`moneyEffortMultiplier`).

### Great Debates (lockstep)
Phases advance only through commands: `debate_pledge` (sealed; the host buffers and releases all at once), `debate_speech`
(labels only), `debate_rebuttal`, `debate_abstain`, `debate_advance` (host timer). Auto-advance when every seat has acted.
The model never runs in the sim: the arbiter (the clerk, `SpeechClerk`, since 2026-12-13; formerly relay `/classify`) classifies the speech text into
`SpeechLabels {addressees, frames, claims, flags, contests}` once and broadcasts them. `Persuasion.Multiplier` computes
M ∈ [0.8, 1.3] from labels in Fixed arithmetic: weight × swing closeness × frame receptivity averaged over addressees,
frame repetition decay, claims checked against state (true+relevant +, false −, refuted false −−), anachronistic frames −,
"manipulation" ⇒ floor. M multiplies only the family's efforts, so a speech with nothing behind it does nothing.
The division draw is taken when the session opens the debate, so outcomes don't depend on phase timing.
Offline fallback and AI: `Persuasion.Suggest` / menus produce the same labels. With `interactiveDebates = false` (CLI, bots, tests)
major Acts resolve at once with M = 1.

### Status interface
`StatusBridge` is the single seam to the dynasty module (`IRGuild.Sim.Dynasty.StatusQuery`: `Sigma`, `SetSeatsHeld`, `AddStatus`).
Until it lands, σ = wealth rank among solvent families and the push calls are no-ops.

## Consequences / known limits
- Import duties are stored (`PoliticsState.DutyPermille`) but not yet charged on foreign arrivals; meanwhile the producer's
  rent is paid as a bounty on domestic output. Engine to wire duties into `Arrivals` (then drop the proxy).
- AI families do not lobby yet; their stake is inside the faction baselines.
- Act register, faction weights, receptivities and costs are placeholders until Gemini T7 (Acts) and T11 (status, boroughs, places).
  Re-run `politics-calibrate --write` after any change to the register or hazard parameters.
- Effects flagged only (`bank_charter`, `limited_liability`, …) wait for the credit and company-law systems to read them.

## Addendum (2026-12-13): parties and blocs
Cem: "make it more explicitly Tory/Whig … breaking down into subgroups, i.e. Tory landed interest, Whig manufacturer …
which means they differ from issue to issue."

- `politics.json` gains `parties` (Tories → Conservatives from 1834; Whigs → Liberals from 1859), each faction gains a `party`
  split (share of its members per party) and a `short` name, and an Act may carry a `partyLine` (per party, in [−1, 1]) when it
  is a *party question*. `partyCohesion` = c.
- A bloc is (interest f, party q) with seats `seats_f · share_fq`. Its lean on an Act is
  `lean_fq = (1−c)·stake_f + c·line_q` on a party question, and `stake_f` on a free vote. The hazard's pressure term becomes
  `Σ_f seats_f · Σ_q share_fq · lean_fq`, and the contest's organised baselines split by bloc lean. Without `partyLine` this is
  identical to the interest-only model, so free-vote Acts keep their calibration; α was re-fitted for the party questions.
- Snapshot: `PoliticsSnapshot.Parties` (current name, adjective, seat share), `Blocs` ("Tory landed interest", seats),
  `PartyCohesionPermille`; `ActSnapshot.PartyLine` and `Leans` (every bloc's lean, permille).
- Splits, lines and c are placeholder-phase0 (research to source from party-in-Parliament series). Party seat shares move only
  through interest seat shifts (e.g. Reform 1832 moves landed seats to commerce, which is mostly Whig).

## Addendum (2026-12-13): the clerk, free-text speeches without an LLM
Cem: "let's keep the free-text for now but without a claude API link." A **test case**; it may be extended if it proves worthwhile.
- `SpeechClerk.Label(sim, act, text, menu?)` turns the text into `SpeechLabels` with the phrase lexicon in
  `politics.json → speech`:
  - Addressees: every faction whose phrases occur in the text.
  - Frames: the `maxFrames` (2) most-used lines of argument, which limits keyword stuffing. A frame not yet available still
    counts, so Persuasion treats it as an anachronism.
  - Claims, at most `MaxClaims`, read from digits:
    - price: a sum in £/s/d in a sentence that names a good and a city. Wheat defaults to the bread city.
    - population: N, N thousand or N million followed by people/souls/inhabitants, in a sentence naming a city.
    - bread: "bread … N% (or a third, half…) dearer/cheaper".
    - act_passed: names another Act plus passed or carried, with a negation giving 0.
  - Flags:
    - manipulation: appeals to the clerk, labels or scoring.
    - anachronism: a dated phrase list, e.g. railway 1825, telegraph 1837.
    - off_topic: nothing recognised.
  - Where the text gives no addressee, frame or claim, that part of the menu choice is used.
- Pure function of (data, state, text), no floats. It runs once, on the host in multiplayer and on the client in single-player.
  The labels travel in `DebateSpeechCommand` exactly as before, so lockstep and scoring are unchanged.
- The relay classifier (ADR-010 amendment 2) and its `ANTHROPIC_API_KEY` dependency are removed.
- Known limits: no negation of appeals; figures must be digits; no threat claims; English only.

## Addendum (2026-12-14): AI houses bring burden bills (human houses are targets too)
- **Why.** Cem: "parliamentary acts like burdening can only be passed on AIs in my game." The sim and screen never limited targets
  (any non-bankrupt rival, human or AI, was valid; human-vs-human was already tested), but AI houses never brought or opposed a bill,
  so in single-player only the player ever burdened anyone and AI grudges (`Hostility`) had no effect.
- **What.** `src/IRGuild.Sim/Politics/AiPolitics.cs`, data `politics.json` → `aiBills` (placeholder design values; schema updated).
  - In `proposeMonth` (January, six months before the session) each AI house may bring a burden bill (`permille`, 5% of sales) through
    the ordinary `ProposeBillCommand`, so fees, the 3-year cooldown and the 3-session lapse apply as to players.
  - Target = the rival (human or AI) with the most works levels in the house's own trades + `hostilityWeight` × its grudge; no sales, no bill.
    Chance per year = `chancePerYear` + `hostilityChance` × grudge, capped at `maxChance`. One standing burden per (promoter, target) pair.
  - At the session's start an AI target spends `defendShare` of a year's levy at stake to block; an AI promoter spends `promoteShare`
    to pass; each capped at `maxSpendShareOfCash` of cash. Uses `LobbyCommand`, so hostility accrues as for players.
  - The targeted house gets a dispatch at proposal time and has until the session to lobby against.
- **Determinism.** One stream per year (`politics:ai:YEAR`), exactly one draw per house index; nothing new persists, so no hasher change.
- **Effect.** Hands-off 100-year runs, seeds 1–4: 13–31 AI burden bills, 2–3 passed. Register Acts are untouched (no stakes), so α needs no re-fit.
