# ADR-030: Newspapers

**Status:** accepted (2026-12-13); Cem OK'd the design with the changes below. **Owner:** Engine (newspapers thread).
Builds on ADR-011 (Acts, opinion, seats, levers), ADR-013 (status, family events), ADR-015 (AI houses) and ADR-009 (lockstep).
The client is out of scope for this thread: UI needs are in `docs/specs/newspapers-ui.md` for the GUI team.

## Problem
Cem (2026-12-13) wants papers that print business, politics and family news generated from the game. Players buy a paper (very
expensive, late game), place adverts, attack rivals (lowers their standing) and run political campaigns. The player writes the
copy, and **that exact text is printed**.

Cem's rulings:
- **Two papers**, one Whig and one Tory.
- **Text is for fun.** The text has no influence and no claim in it is checked. Every effect is preset and deterministic, from the
  structured choices only.
- **Extras in:** stamp duty and the 1855 repeal, the paper as an information asset and a lever on Parliament, wedding and obituary
  notices for standing, and AI houses using the press.
- **Extras out:** libel suits, subsidised editors, any AI judging of the text.
- **Real mastheads.**

## Text is cosmetic
- The copy rides inside the command as a string. It is stored in the issue and hashed (FNV-1a), so every lockstep peer prints the
  same words.
- The sim never reads it. The only processing: headlines are capped at 80 characters and bodies at 600, and control characters are
  stripped.
- An empty text gets a template.
- Every effect comes from: paper, kind of piece, target (house or Act), side, and intensity.

## The two papers
| Id | Masthead | Town | From | Lean |
|---|---|---|---|---|
| `manchester_guardian` | *The Manchester Guardian* | Manchester | 1821 (J. E. Taylor) | Whig/Liberal (−0.6) |
| `the_times` | *The Times* | London | 1785 (as *The Daily Universal Register*, renamed 1788) | Tory/establishment (+0.5) |

- The Times stands in for the Tory side. The real paper was more independent; it backed the Reform Bill under Barnes. A
  Manchester Courier (1825, Tory) is one record in `newspapers.json` if a second Manchester paper is wanted later.
- Before 1785 there is no press. From 1785 to 1821 there is only The Times.
- The Guardian prints weekly until 1836, twice a week until 1855, then daily. The Times is daily throughout. Editions per week set
  copy sales.

## Model
Notation: paper j, year t, town c, house f. Money is in farthings (£1 = 960; 1d = 4 farthings).

**Circulation**, recomputed monthly:
```
R_j(t) = Σ_c w_jc · P_c(t)                                                 reachable population (towns are endogenous, ADR-026)
C_j(t) = k_j · λ(t) · R_j(t) · (price_j(t) / price_ref)^(−ε) · (1 − ρ · ownedShare_j)
price_j(t) = cover_j(t) + stamp(t) + paperDuty(t)                          pence per copy
```
- The reach weights w_jc are as follows. Guardian: Manchester 1, Liverpool 0.4, Sheffield 0.15, Birmingham 0.1, Newcastle 0.05,
  London 0.02. Times: London 1, every other British town 0.1.
- λ(t) is a literacy index (yearly points in data).
- ε = 1.5.
- k_j is fitted so that hands-off circulation hits the targets under Calibration.
- ownedShare is the owner's share of paid space over the last 12 issues, with ρ = 0.5: readers leave a house organ.

**Influence** `I_j = C_j / 10,000`. Every effect scales with it, so a piece is worth more in the 1860s than the 1800s, and more in
The Times than in the Guardian.

**Taxes on knowledge.** These are new Parliament levers, so Acts switch them off rather than the calendar:
| Lever | While on | Act that turns it off (statute year, hands-off median after `politics-calibrate`) |
|---|---|---|
| `high_stamp` | the stamp follows the schedule: 1½d from 1776, 2d from 1789, 3½d from 1797, 4d from 1815 | `stamp_duty_reduction` (1836), which leaves 1d |
| `newspaper_stamp` | 1d once `high_stamp` is off | `stamp_duty_repeal` (1855) |
| `advert_duty` | 2s from 1770, 2s 6d from 1780, 3s from 1789, 3s 6d from 1815, 1s 6d from 1833, on every advert and notice | `advertisement_duty_repeal` (1853) |
| `paper_duty` | +1d on the cover price | `paper_duty_repeal` (1861) |

- These levers are a small radical and middle-class grievance (visibility 0.03).
- Campaigns can hasten or delay these Acts like any other.
- The dates and rates are literature recall, placeholders for Research to verify.

## Interactions
Intensity i ∈ {1, 2, 3}: a paragraph, a column, a leader-page letter. Its effect multiplier m_i is {1, 2.5, 6} and its cost
multiplier {1, 3, 8}. Paid space costs `rate_kind · C_j / 1000 · cost(i)`, plus the advert duty on adverts and notices. The owner of
a paper pays nothing for space in it.

**1. News (automatic).** Systems post typed items to a **wire**: `{tick, kind, house, town, good, act, amount, subject}`.
- **Business:** a works opened (by a house), a house bankrupt, and a monthly price move over 20% in a town the paper reaches.
- **Politics:** an Act or bill passed, and a member returned to Parliament.
- **Family:** a birth, wedding or death in a house's family, and a baronetcy or peerage (any family).

Each weekly issue prints the items since the last issue whose town is in reach (Times: all British towns), up to 6 per section, in
wire order. Headline and body come from templates with a Whig and a Tory version, picked by the paper's lean. There is no RNG.

**2. Adverts** `place_advert {paper, good, intensity}`.
- Each advert adds m_i · I_j to an advert stock A[f, good, paper], which decays 25% a quarter.
- In town c the house earns a brand premium on its own sales of that good: `π_c = 5% · (1 − exp(−Σ_j w_jc · A[f,g,j] / 10))`.
- Only consumer and food goods qualify.

**3. Attacks** `print_attack {paper, targetFirm, charge, intensity, headline, text}`.
- Effect on the target: `ΔStatus = −0.05 · m_i · I_j / (1 + H_target)`.
- H is the target's press heat: +1 per attack, halving each January. A fifth attack in a year does a fifth of the first's damage.
- `charge` (insolvency, cruelty to hands, corruption, scandal, incompetence) only picks the template and the label. It has no
  effect, and nothing is checked.
- A paper will not print an attack on its owner.

**4. Campaigns** `print_campaign {paper, kind: act|seat, act?, side, intensity, headline, text}`.
- **On an Act:** `ΔOpinion = 0.006 · m_i · I_j · side / (1 + H_act / 4)`, on the ADR-011 opinion stock. H_act is the Act's own
  press heat.
- A partisan paper refuses a campaign against its line, that is when `lean_j · partyLine(Act, side) < −0.5`.
- **For your own seat:** adds `0.01 · m_i · I_j` to the chance at the next session, up to +0.15. You must be standing.

**5. Notices** `place_notice {paper, kind: wedding|birth|obituary, personId, text}`.
- Allowed within 3 months of the event in your own family, once per event per paper.
- Standing rises by `0.05 · I_j · (1 + title + [holds a seat])`.

**6. Owning a paper** `buy_newspaper {paper}` / `sell_newspaper {paper}`.
- Profit is `margin · (copies × editions × cover price + advert revenue)`.
- Price is `max(12 × trailing 12-month profit, floor_j)`. It is calibrated so the Guardian is worth about £240k and The Times about
  £320k around 1908 (C. P. Scott 1907; Northcliffe 1908; literature recall).
- The seller is the proprietor (outside the game) or the owning house.
- **The owner gets:**
  - the profit, monthly;
  - free space;
  - attacks on the owner are refused;
  - **editorial line:** `set_editorial_line {paper, lean, causes ≤ 2}`. Each cause (an Act and a side) gains
    `0.05 · I_j` Opinion a year, paid monthly. Lean sets which template version prints, and which campaigns the paper accepts;
  - **intelligence:** owner-only snapshot fields.
    - Rival houses in arrears with their bank (months beyond the credit line) and their debt-to-assets ratio.
    - This year's harvest and supply shocks once drawn: from July, before markets feel them in August to October.
- **The cost of using it** is the circulation penalty ρ above.

**7. AI houses** use the press at the monthly review. Each AI house draws a fixed **4 values** a month from
`Rng.ForSubsystem(seed, "press")`, whatever it does:
- **Advert** (p 0.25): when it sells a consumer good and its advert stock is under 10.
- **Campaign** (p 0.05): on a proposed Act where the manufacturers' stake is at least 0.5, on that side.
- **Attack** (p 1/60, ×0.5 Easy, ×1.5 Hard, ×1.5 Gambler head, ×0.5 Serious head): on the house with the most overlap in the same
  good and town. That may be the player.
- **Notice** (p 0.5): for an open event in its family.

AI houses don't buy papers in v1. Their copy comes from templates.

## State, commands, snapshot (all additive)
- **State:** `WorldState.Press`, cloned and hashed:
  - per paper: owner, lean, causes, circulation, profit ring, owned-space ring, next issue number;
  - per house: heat, seat bonus, advert stock [good × paper];
  - per Act: heat;
  - open notices;
  - the wire ring (256 items);
  - the last 12 issues per paper, with their text;
  - last month's prices, for price-move news.
- **Commands:** the seven above. Paid pieces are charged and printed in the next weekly issue. Effects apply when printed.
- **Snapshot:** `WorldSnapshot.Press`:
  - papers;
  - issues;
  - quotes for the player (cost per kind and intensity, acceptance and reasons, open notices);
  - pending pieces;
  - intelligence for owners.
  - `CONTRACT.md` lists the fields.

## Calibration (placeholders; probe `irguild-sim press-report`)
- **Times circulation:** about 5k in 1815, 10k in 1835, 40k in 1855.
- **Guardian circulation:** about 3k in the 1820s and 30k+ in the 1860s.
- **Repeal:** circulation after the 1855 repeal at least 1.5× the 1854 level in a hands-off run.
- **Attacks:** four column attacks in a year in the 1860s Times move a median house's status by about as much as a baronetcy (5) ×
  0.25. To be measured by the probe.
- **AI attacks:** with the default houses on Normal, the player is attacked 0–3 times a decade.
- **Determinism:** two-run hash, and a replay with non-ASCII player text.

## Parked
Share prospectuses (railway-mania stock market), AI houses buying papers, a second paper per town, libel, editors.

## As built (2026-12-13)
- Code: `src/IRGuild.Sim/Press/` (data, state, system, commands, snapshot); `data/game/newspapers.json` + schema; probe
  `irguild-sim press-report [--seeds N] [--to YEAR]`; tests `PressTests` (12).
- **Market share.** A per-paper `marketShare` series stands in for the penny papers that entered after the repeal (Daily Telegraph
  1855, the Manchester Examiner, the halfpenny press). Without it, the 1857 penny Guardian reached 370k copies by 1908.
- **Probe, 6 seeds, hands-off median.**
  - Times: 5.7k (1815), 18k (1835), 33k (1854), 60k (1870), 45k (1908).
  - Guardian: 3.0k (1825), 24k (1854), 37k (1856), 40k (1870), 44k (1908).
  - Value in 1908: Guardian £275k, Times £309k (targets about £240k and £320k).
- **Taxes-on-knowledge Acts.** After `politics-calibrate --seeds 300 --passes 3`, the medians hit the statute years: 1836, 1853, 1855
  and 1861. Every other Act's median is unchanged.
- **AI attacks.** About 4 per decade across all houses. A passive merchant player gets about 0.2 per decade; a player whose works
  compete with an AI house gets more. Without a trade rival, an AI house attacks the house just above it in standing.
- Charges are labels only. Coal counts as a consumer good, because it has household demand.
