# ADR-013: Dynasty layer — families, know-how, marriage market, status

**Status:** accepted (2026-12-13). **Owner:** Engine (dynasty thread). Design: `docs/research/marriage-market-mechanic.md`,
`docs/research/status-mechanic.md` (both approved by Cem).

## Decision
A separate module, `src/IRGuild.Sim/Dynasty/`, owns families and people. It runs once a year (first day of January, after
`EconomySystems.Annual`) and touches the core only through small hooks.

**State** (`WorldState.Dynasty`, cloned and hashed): families (one per firm, same index, plus ~50 background families that have
wealth but no firm), people (dense ids), council proposals, title backlog, three RNG streams (`dynasty-demography`,
`dynasty-marriage`, `dynasty-spawn`) plus a per-pair seeded affection draw (`dynasty-affection`, keyed by year and ids) that
consumes no stream. Off when `data/game/dynasty.json` is absent: every hook is then neutral (bit-identical to before).

**Annual order:** land rent and jointures → deaths and births (3 draws per person) → succession → know-how (teaching, learning by
doing, decay) and school fees → marriage market (council proposals first, then greedy TU clearing by surplus) → younger sons leave
→ AI families appoint sons and sons-in-law, buy land → status update → offices and honours (rationed per decade) → patronage →
ranks → replace extinct background families with new money.

**Mechanics (all values `placeholder-phase0` until Gemini T8/T11):**
- Know-how k ∈ [0,1] per person per industry (industry = group of building types; `trade` covers routes). Learned by running a
  works (k += 0.25(1−k)), taught to children 12–24 from parents (apprentices ×2, from the family's best), decays 5%/yr unpractised.
  The head attends to at most 2 industries, which caps how many the family keeps at the frontier (threshold 0.6).
- Works output × know-how factor `0.85 + 0.15·min(1, k/0.6)` (`Productivity.KnowHowFactor`), k = appointee's own, else a hired
  manager's 0.6, else the family's best. Engine's technology vintages multiply alongside.
- Appointees: a family member runs a works with no salary and no agency loss; a son-in-law draws a salary and loses
  (1−λ) × the hired loss, λ ∈ [0.4, 0.8] rising with children and match surplus, halved if widowed, −0.2 for good after a dismissal
  (which also costs 3% of status). Appointed works don't count toward the family span. Hired managers' loss rises with the owner's
  know-how gap (×(1 + 0.5·gap)).
- Marriage surplus Φ = a·σσ′ + b·(σw′+σ′w) + c·⟨K,AK′⟩/N + d·[same church] (± Quaker endogamy before 1859) − f·|age gap − 3|
  − κ·|Δσ|(1+ν·titled) − cost + ε. Portion = bride family's wealth × (8% + 25%·max(0, σ_groom − σ_bride)), capped 25%, on a grid;
  jointure 10% of portion a year to the widow. The higher family loses 15%·Δσ (×2.5 if titled) of its status stock at the wedding.
- Status S: S′ = (1−δ)S + h, δ = 2% + 3%·visible trade·(2 if gentry/titled); h from land (full weight after 25 years), country house,
  a schooled head, magistracy, seats, titles; philanthropy adds at once. σ = percentile rank of S (positional).
- Status as an input: marriage (σ in Φ), credit (`Credit.Limit` × 1 + 0.4(σ − ½), bounded 0.8–1.2, plus 25% of land as
  collateral), patronage income for seat- or title-holders above σ 0.7, thresholds: magistrate (land + σ ≥ 0.5; Dissenters from
  1828, Catholics 1829), MP (seats, set by the politics module), baronet 1.5/decade, peer 0.5/decade to the highest eligible σ.

## Contract additions
- Commands: `buy_land`, `sell_land`, `build_country_house`, `philanthropy {firm, farthings}`, `set_education {firm, person, kind:
  none|school|works, industry?}`, `appoint_manager {firm, buildingId, person}`, `dismiss_manager {firm, buildingId}`,
  `propose_match {firm, person, candidate, portion}` (portion = what the bride's family pays), `set_marriage_hold {firm, person, hold}`.
- `WorldSnapshot.Families` (`FamilySnapshot` with members, sons-in-law and, for non-AI firms, suitors with the surplus decomposed).
- `IRGuild.Sim.Dynasty.StatusQuery` for other modules: `Sigma`, `Rank`, `StatusStock`, `SeatsHeld`, `SetSeatsHeld`, `AddStatus`,
  `CreditMultiplier`, `LandCollateral`.

## Consequences
- AI families now divert 10% of cash above £3,000 into land each year: 50-year AI wealth (firms + land) is about 10% below the
  no-dynasty run (seed 42), and their firms grow slower. Intended (the reinvestment-vs-status trade-off); Playtest should watch the
  firm-size and survival moments.
- Younger sons with no works leave at 26, which keeps the people count roughly stable (≈200–280 over 100 years).
- Known gaps: no strict settlement or entail yet; no partible inheritance or death duties; wives' know-how is held and taught but not
  used to run works (period law and the separate-spheres debate); the market is greedy, not exactly surplus-maximising.

## Addendum: calibration v1 (2026-12-13)

**Data shape**
- `demography` gains `mortalityTrend`, `fertilityTrend` (year series, interpolated linearly) and `sterileShare`.
- `marriage` gains `sameTradeNetwork` and `weddingTitledMultiplier`.
- `status` gains `foreclosureStatusPerThousandPounds`, `landStatusFullUpToFarthings` and `landStatusAboveCapShare`.
- Each title gains `perDecadeByYear`, `classFromYear` and `minLandFarthings`.

**Behaviour**
- Mortality is applied by completed age at the start of the year, which fixes infant mortality never being applied.
- Sterility is drawn per woman from a seeded side stream (`dynasty-sterility`). The demography stream's three draws per person are unchanged.
- An extinct landed or professional line passes its estate and title to an heir-at-law family of the same class.

**Loan contracts**
- `StatusQuery.LandValue`, `KinLenders` and `ForecloseLand` serve the engine's discrete loan contracts (ADR-014).
- Eligibility rules live there, not here.

Results and the remaining misses are in `docs/research/dynasty-calibration.md`.

### v1.1
- Honours go by seeded lottery among the qualifying families (`dynasty-honours` side stream keyed by year and honour), no longer to the highest σ.
- `marriage.widowToAge`.
- Succession runs again after the marriage market and departures.

### Household drawings and status drivers (2026-12-13, Cem approved)

**Drawings**
- Each month every family draws `(drawingsBase + drawingsWealthRate × wealth) × (1 + drawingsStatusSlope × σ) / 12` (`DynastySystem.MonthEnd`, called from the month end before the accounts close).
- A firm family draws only from cash above `drawingsReserve` plus two months of running costs, and at most a sixth of that excess in any month. It retrenches rather than borrows.
- Jointures are paid only from cash on hand; arrears lapse.
- All of this lands on `Firm.FamilyThisMonth`, shown as the Family line of the accounts, below operating profit.

**Status flows**
- `DynastySystem.FlowsOf` returns the status flows by source.
- A new source, fortune outside land, is capped.
- `FamilySnapshot.StatusDrivers`, `StatusTrendMilli` and `DrawingsPerYear` feed a status breakdown tooltip in the Family tab.

### Character traits (2026-12-13, list approved by Cem)
- `Person.Traits` (ulong bit mask over `dynasty.json → traits.list`, ≤ 64 traits), cloned and hashed. Drawn once at birth from a side
  stream `dynasty-traits` keyed by seed and person id (fixed draws: two per trait plus one), so traits never shift the demography,
  marriage or spawn streams. Each heritable trait of a parent passes with p = 0.3 (either parent: 1 − 0.7²); then each trait is drawn
  fresh at prevalence × class boost. Groups exclude each other (novelty, party, purse, health); 1–3 traits per person (a flavour trait
  if none drawn). Measured: P(trait | a parent has it) 0.37, P(trait | neither) 0.06.
- Family conduct follows the head (drawings: head × wife, clamped to [0.4, 4]); learning, mortality and fertility follow the person.
- Effects (data keys): drawings, learn (by industry), mortality, fertility, landRent, retrofitCost (every house), aiRetrofit,
  aiLeverage, minMethodAge (AI build and re-equip choices), oratory (debate persuasion multiplier, only when the seat spoke),
  patronage, officeStatus, tradeDecay, magistrateSigma, statusPerYear (new `character` status driver), gambling
  (annual side stream `dynasty-gambling`: loss or win as a share of cash on hand; never overdraws), leaning (politics hook).
- StatusQuery hooks: RetrofitCostFactor, AiRetrofitAppetite, AiLeverageFactor, MinMethodAge, Oratory, Leaning, HeadTraits.
  `Technology.RetrofitCost` now takes WorldState; `Technology.BestNew` takes an optional minimum method age.
- `traits.forceOnFirmHouses` / `irguild-sim dynasty-report --force-trait id` force traits on every member of a firm house (probe only).
- Values are placeholder-phase0 design values, not historical frequencies.

### Country seats (2026-12-13, map/house screen approved by Cem)
- A family gets a seat the first time it holds land or begins a country house (checked in `Recompute`): a county from
  `seats.counties` whose `near` list holds its firm's home town (background families, or no match: any county), a generated
  name (stem + ending + kind, e.g. "Thornley Hall") and an offset of at most `seats.jitter` map units. Side stream
  `dynasty-seat` keyed by family index: no other stream moves.
- The seat stays when land is sold and passes with the estate to an heir-at-law. State: `FamilyState.SeatCounty/SeatName/SeatDx/SeatDy` (hashed).
- County points are approximate rural locations projected with the client map's projection; placeholder-phase0, not historical seats.
