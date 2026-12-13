# ADR-030: Newspapers

**Status:** proposed (2026-12-13), awaiting Cem's OK on this summary before the build. **Owner:** Engine (newspapers thread).
Builds on ADR-011 (Acts, opinion, seats), ADR-013 (status σ, family events), ADR-014 (credit distress), ADR-015 (AI houses),
ADR-009 (lockstep). The client is out of scope for this thread: UI needs are in `docs/specs/newspapers-ui.md`.

## Problem
Cem (2026-12-13): papers in Manchester and London that print business, politics and family news; players buy a paper (very
expensive, late game), place adverts, slander rivals (lowers their standing) and run political campaigns. The player writes the
campaign or slander copy, and **that exact text is printed**.

Cem's choices on the extras: **in** are stamp duty and the 1855 repeal arc, the paper as an information asset and a lever on
Parliament, wedding and obituary notices for standing, and AI houses using the press. **Out** are libel suits and subsidised editors.
No AI judging of the text. Mastheads get "realistic names".

## Constraint: text is cosmetic, choices are mechanical
Multiplayer is lockstep (ADR-009), and the relay's LLM classifier is off (no API key; Cem, 2026-12-13). The sim never reads player
copy. Every effect comes from a **structured choice**: paper, target, issue, charge and intensity. The copy rides inside the
command as a string, is stored in the issue, and is hashed (FNV-1a), so every peer prints the same words. It is capped at 600
characters for the body and 80 for the headline, with control characters stripped; that is all the processing it gets. If the copy is empty, a
template fills in.

## Mastheads (decision: lightly fictionalised)
"Realistic names" read as period-plausible names that echo the real papers without being them. The reasons:
- The player writes free text, including slander, that is printed under the masthead, and the Guardian and The Times are living
  titles.
- Counterfactual runs will have these papers printing things the real ones never did.

| Id | Masthead | Town | Founded | Lean | Echoes |
|---|---|---|---|---|---|
| `manchester_sentinel` | *The Manchester Sentinel* | Manchester | 1821 | −0.6 (Whig/Liberal, free trade) | Manchester Guardian (J. E. Taylor, 1821) |
| `manchester_courant` | *The Manchester Courant* | Manchester | 1825 | +0.6 (Tory) | Manchester Courier (1825) |
| `morning_intelligencer` | *The Morning Intelligencer* | London | 1785 | +0.1 (establishment, drifts with the Ministry) | The Times (Daily Universal Register, 1785) |

Using the real names is a one-line data change (`name` in `newspapers.json`) if Cem prefers. Two Manchester papers of opposite
lean give a real choice of venue; the London paper reaches the whole country.

## Model
Notation: paper j, year t, town c, firm (house) f. Money is in farthings (£1 = 960).

**Reach and circulation.** Paper j has a reach weight w_jc per town (Manchester papers: Manchester 1, Liverpool 0.4, the other
Lancashire towns 0.3; London paper: London 1, everywhere else 0.15). Then

```
R_j(t)  = Σ_c w_jc · P_c(t)                                   reachable population (endogenous towns, ADR-026)
C_j(t)  = k_j · λ(t) · R_j(t) · ((p_j + τ(t)) / (p_j + τ_1815))^(−ε) · (1 − ρ · owned_share_j)
```

- λ(t) is a literacy index (data series).
- p_j is the cover price net of tax, and τ(t) is the newspaper stamp. ε ≈ 1.5 is a placeholder elasticity.
- `owned_share_j` is the share of the last 12 issues' paid space taken by the owner's own pieces. Readers leave a house organ, with
  ρ ≈ 0.5.
- k_j is fitted so the hands-off paths hit the targets under Calibration.

**Influence** is the paper's weight in standing and opinion: `I_j = C_j / C_ref` with C_ref = 10,000 copies. Every effect below
scales with I_j, so the same piece is worth more in the 1870s than in the 1820s, and more in the London paper than in a Manchester one.

**Taxes on knowledge** (`newspapers.json` duties, placeholders from literature recall):
- The newspaper stamp: 2d from 1789, 3½d from 1797, 4d from 1815, 1d from 1836, abolished 1855.
- The advertisement duty: 3s from 1789, 3s 6d from 1815, 1s 6d from 1833, abolished 1853. It is charged on every advert and notice.
- The paper duty: abolished 1861, modelled as a cover-price cut.

The 1836 cut and the abolitions are **register Acts** (ADR-011), not dates: `stamp_duty_reduction` (1836),
`advertisement_duty_repeal` (1853), `stamp_duty_repeal` (1855) and `paper_duty_repeal` (1861). Hands-off runs centre on the statute
years after `politics-calibrate`. The press can campaign for its own liberation, and a Tory-dominated Commons can delay it. A new
Act effect `pressDuty: {stamp|advert|paper: newValue}` carries the change.

**Space and prices.** Each paper prints a **weekly issue** (one per sim week, a game abstraction for the daily editions). Paid
space costs `rate_j · (C_j / 1000) · intensity + advert duty`, with intensity i ∈ {1, 2, 3}: a paragraph, a column, a leader-page
letter. An owner pays nothing but forgoes the revenue. A paper will not print a piece against its owner. A partisan paper will not
take a campaign against its line: it refuses when `lean_j · line(Act, side) < −0.5`, where line comes from the Act's `partyLine`.

## Interactions

**1. News (automatic).** Systems post typed items to a **wire**: `{tick, kind, firm, city, good, act, amount}`. Each issue picks the
items whose town is in the paper's reach, by a fixed priority, up to 8 per section. The kinds are:
- business: a works opened or closed above a size, a bankruptcy, a panic or run, a foreclosure, a price move over 20% in a month,
  a method first adopted, a town milestone;
- politics: an Act passed or lapsed, a division, an election, a riot, unrest;
- family: a birth, a marriage, a death, a title or peerage.

Text comes from templates in `newspapers.json` with a **lean variant**, so the Sentinel and the Courant spin the same division
differently. There is no RNG in the choice of items or the text.

**2. Adverts** `place_advert {firm, paper, good, intensity}`. They build an advert stock `A_fg` (decaying 25% a quarter). The house
then gets a **brand premium** on its own sales of a consumer good in the paper's reach: `π = π_max · (1 − e^(−A/A0))`, with
π_max = 5%. It applies only to goods with household demand, because nobody bought pig iron from a newspaper advert. The 1853 duty
repeal and the post-1855 circulation boom make adverts cheaper and stronger together, as they were.

**3. Attacks ("slander")** `print_attack {firm, paper, targetFirm, charge, intensity, headline, text}`.
- **Charges** (closed list): insolvency, cruelty to hands, corruption, private scandal, incompetence.
- **Effect on the target:** `ΔS_target = −a · i · I_j · v(charge) / (1 + H_target)`.
  - H is the target's **press heat**. Each attack on the target adds 1 to it, and it halves each year. Ten attacks a year hurt far
    less than ten times one.
- **Truth multiplier v.** Code checks the charge against the world, never against the text:
  - insolvency: debt over assets above 0.6;
  - cruelty: a pay premium below 0 at any works, or wages cut in the last year;
  - corruption: the target bought a borough or place;
  - incompetence: a loss over the last 12 months;
  - private scandal: unverifiable.
  - A true charge gets v = 1.5; an unverifiable one 1.0; a false one 0.5.
- **Backlash** replaces the dropped libel suits: a false charge at intensity 3 costs the author `0.3 · |ΔS|` of their own standing.
  Making things up should not be free.
- **Man of letters:** a head with the Letters trait gets +25% on the effect of every piece (attacks, campaigns, notices).
- **Effect on the author:** none beyond the cost and the backlash. The target sees who paid for it (the papers printed initials,
  and the town knew).

**4. Campaigns** `print_campaign {firm, paper, kind: act|seat, act?, side?, intensity, headline, text}`.
- **On an Act:** `ΔOpinion_act = b · i · I_j · side`, on the existing Opinion stock (it decays 10% a year; ADR-011 hazard
  `γ · Opinion`). b is sized so that a year of column-length pieces in a 1870s London paper moves Opinion about as much as a
  10-member league (0.1 per member).
- **For your own candidacy:** adds `s · i · I_j` to the seat chance at the next session, capped at +0.15. The house must have stood
  for a seat (`StandForSeatCommand`).

**5. Notices** `place_notice {firm, paper, kind: wedding|birth|obituary, personId, text}`. These are allowed within 3 months of a
wedding, birth or death in the house's own family, once per event per paper. Standing rises by `n · I_j · (1 + rank)`: a peer's
obituary in the London paper counts for more than a cotton-spinner's wedding in Manchester. It is cheap: the advert duty plus a
column rate at i = 1.

**6. Owning a paper** `buy_newspaper {firm, paper}` / `sell_newspaper`.
- **Price:** `max(m · trailing annual profit, floor_j)` with m = 12. Profit is copies × net cover price + advert revenue − running cost.
- Calibrated so the London paper is worth about £320k and a Manchester one about £240k around 1908. These are the Times sale to
  Northcliffe (1908) and C. P. Scott's purchase of the Guardian (1907), both literature recall to be verified. That puts ownership
  in the late game, as Cem asked.
- **The owner gets:**
  - profits;
  - free space;
  - **editorial line:** `set_editorial_line {firm, paper, lean, causes[≤2]}`. Each cause is an Act and a side, and the paper presses
    it every issue for `ΔOpinion = e · I_j` a year (Cem's "lever on the Parliament temper");
  - a **spike:** attacks on the owner are refused;
  - **first sight of the wire:** the owner reads items one month before they are printed. These include the rival houses' credit
    distress (arrears, a mortgage call) and each Act's division forecast before the session. That is an information edge with a
    real use: sell to a house before it fails, lobby before a close division.
- **The cost of using it:** the circulation penalty ρ above. A paper that is all owner copy loses readers, so its influence and its
  price fall.

**7. AI houses use the press.** At the monthly review, each AI house draws a fixed **4 values** from `Rng.ForSubsystem(seed, "press")`
whether or not it acts:
- **Adverts:** when it sells consumer goods and the premium pays for itself.
- **Campaigns:** on Acts where it already lobbies (stake above 0.3).
- **Attacks:** on its sharpest rival, which may be the player. The rival is the house with the most overlap in the same good in the
  same towns. The rate is low (target: about one attack per AI house per 5 years) and rises with a Gambler head and with difficulty, and falls with a Serious one.
  AI copy comes from templates.
- **Notices:** for its own big events. AI houses buy papers only on Hard (phase 2).

## State, commands, snapshot (additive)
- **State:** `WorldState.Press`, cloned and hashed:
  - per paper: owner, lean, causes, circulation, owned-space ring, profit ring;
  - per firm: heat, advert stock by good and paper;
  - a pending-notices list;
  - a wire ring of 256 items;
  - a ring of the last 12 issues per paper, items with text.
- **Commands:** `place_advert`, `print_attack`, `print_campaign`, `place_notice`, `buy_newspaper`, `sell_newspaper` and
  `set_editorial_line`. Pieces are applied at the next issue (the next week start) and charged when printed.
- **Snapshot:** `WorldSnapshot.Press`:
  - `Papers[]`: id, masthead, town, founded, lean, owner, circulation, cover and stamp price, rate per intensity, value;
  - `Issues[]`: paper, tick, sections; items with kind, headline, body, author firm or null, paid flag;
  - `Quotes` for the player: cost per piece by paper and intensity, whether the paper accepts it, and the truth status of each
    charge against each rival (true, unverifiable or false). The player sees what the code will check.
  - `PlayerWire[]` for owners.
- `CONTRACT.md` gets the new commands and fields under this ADR.

## Calibration (playtest targets)
- **Circulation, hands-off median:**
  - the London paper about 5k in 1815, about 10k in 1835, 40–60k in 1854, then a post-repeal rise;
  - the Sentinel about 3k in the 1820s, about 30–40k by the 1860s.
  - These are literature-recall placeholders; the Research thread verifies them against Lee (1976) and Brown (1985).
- **Repeal:** the post-1855 circulation jump in the hands-off run is at least 2×.
- **Attacks:** four column-length attacks in a year in the 1860s London paper, against a median-σ house, cost it about 8–12
  percentiles of σ. The fifth adds less than half as much as the first.
- **AI houses:** with 6 houses, the player is attacked 0–3 times a decade on Normal.
- **Determinism:** two-run hash check, and an MP replay test with commands carrying non-ASCII text.

## Parked
- **Share prospectuses** for a railway-mania stock market. They hook onto the paper as a venue once the stock market exists.
- **Libel suits and subsidised editors.** Cem dropped them.
- **AI-labelled copy.** There is no API key. The design never needs it.
