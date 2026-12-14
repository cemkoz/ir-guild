# ADR-036: Experience tiers: a know-how gate on building, practice ceilings, hired expert managers

Status: accepted (2026-12-14). Cem: "someone shouldn't be able to spam steel factories without first building some mines and workshops".
He approved design v0 (`/mnt/project-files/experience/design-v0.md`) with option B: a gate, plus a qualified manager for each tier-3 works.
Amends ADR-013 (know-how).

## Problem (before)
- Know-how only scaled output, by `0.85 + 0.15·min(1, k/0.6)`. A hired manager counted as 0.6 and erased the loss.
- 9 of 17 works types belonged to no industry, so know-how did nothing for them. Steelworks were one of these.
- Nothing gated building. A rush bot holds a median **24.5 steelworks** after 12 years (probe below, gate off).

## Decision
1. **Tiers.** `buildings.json → tier`:
   - 1 = craft or extractive;
   - 2 = process works;
   - 3 = integrated or scientific plant.

   | Industry | T1 | T2 | T3 |
   |---|---|---|---|
   | Agriculture | farm | | |
   | Coal mining | coal pit | | |
   | Iron and steel | iron mine | blast furnace | forge, steelworks |
   | Hardware | hardware, cutlery workshops | | |
   | Textiles | weaving shed | spinning mill | |
   | Engineering | | engineering works | magneto, motor works |
   | Chemicals | | alkali works | dye works |
   | Utilities | | power station, telephone exchange | |

   Every works type now has an industry: `engineering`, `chemicals` and `utilities` are new, and iron mines move to iron. Industries follow
   `sectors.json`. Sectors without works types yet (drink, building, paper) join with goods waves.
   Utilities have no tier 3. Otherwise nobody could ever enter it, because experts come only from running works.
2. **Gate** (`Experience.Check`, run in `FirmActions.Build`). Building tier *t* needs know-how ≥ θ_t, where θ = 0 / 0.30 / 0.60.
   - Know-how comes from the family's best adult (sons-in-law at 0.6, as in ADR-013).
   - Below tier 3 it also gets **spillover**: `min(0.30, 0.5 × best complement know-how)`. Spillover opens tier 2, never tier 3.
   - Failing that, an unplaced hired expert with enough know-how qualifies, and he then runs the new works.
3. **Top-tier managers.** A qualified head of family runs 2 top-tier works in his industry. Each other qualified adult man of the family,
   or son-in-law, runs 1. Each expert runs the works he is placed on. With no slot free, the build is rejected.
4. **Practice ceilings.** Running works teaches up to the ceiling of the highest tier the family runs in the industry (an appointee: the
   tier of his works). Ceilings are 0.45 / 0.75 / 1.0.
   - The rate is `0.25 + 0.05·(works − 1)`, capped at 0.40, so more mines and workshops mean faster learning.
   - Know-how above the ceiling does not decay while practised.
5. **Experts** (`dynasty.json → experts`):
   - A manager hired away from a tier-*t* works has know-how 0.25 / 0.45 / 0.65, and a salary of £3 × (1 + 6k²) a month (a 0.65 man costs £10.6).
   - Each works of that tier in a town supports one hire. Rivals' works count at once; the house's own works count only after 10 years
     (`ownWorksTrainYears`). Without that rule, a climbing bot bred 21 managers out of its own steelworks.
   - The expert runs his works at his know-how and replaces the ordinary manager's salary.
   - The head of family learns from the firm's experts at 0.10 a year.
   - A bankrupt house's experts leave. AI houses let go any expert without a works.
6. **AI houses** use the same gate. A blocked project is still considered when an expert of the needed tier can be hired in its town;
   his salary is then charged against the project.
7. Background houses (ADR-031) have no firm and are untouched. Starting works are grandfathered. Upgrades and retrofits are not gated.
   The cap is per works, and expansion is already limited by ADR-005's load.

All values are `placeholder-phase0` design values.

## Evidence
`irguild-sim experience-report --seeds 8 --years 80` (8 houses). The "gate off" column empties `tierThresholds`.

| | gate on | gate off |
|---|---|---|
| Rush bot (merchant, £50k, tries steelworks monthly, hires when it can): steelworks held at 12 years, median | **0** | 24.5 |
| Climb bot (2 iron mines → 2 blast furnaces → steelworks): first steelworks | 1775 (5 years) | 1770 |
| Climb bot: steelworks held at 12 years, median (max) | 4 (5) | 24.5 |
| AI houses: seeds with a house steelworks by 1850; median first year | 5/8; 1818 | 8/8; 1800 |
| Busiest house's top-tier works in 1850, median (max) | 0.5 (1) | 1.5 (4) |

- Hands-off survival, 32 seeds × 80 years × 8 houses (`irguild-playtest houses 32 80 … 8 default handsoff`): **250/256** alive (main 249/256).
  The largest house's median end share of AI wealth is 0.26 (main 0.22), still inside the ADR-035 gate of ≤ 0.35.
- Hands-off output, 3 seeds, gate on vs off:
  - steel −10% in 1880 and −50% in 1850 (a small base);
  - bar iron −20% in 1850 and ±0 in 1880;
  - pig iron −10% in 1880.
  - Houses reach steel later, so the metal-chain diffusion calibration (ADR-018) needs re-checking in the balance thread.

## Determinism
- The gate and pool are pure functions of `WorldState`, with no RNG.
- `DynastyState.Experts` is hashed and cloned.
- The new commands are `hire_expert`, `place_expert` and `release_expert`.
- Net protocol 11.

## Open
- Partners who bring know-how (extend `TakePartnerCommand`).
- Articling sons to another house.
- Institution effects on the gate (schooled chemists and electricians after 1850).
- A frontier method (Bessemer) raising a works' tier.
- Tuning: the climb bot reaches steel in 5 years, against the ~8 the design sketched.
