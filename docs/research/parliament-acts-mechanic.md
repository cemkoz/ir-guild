---
title: Parliament and Acts — passage hazard, lobbying, player bills
author: Research team
date: 2026-12-12
status: v1.1 — Great Debates approved by Cem; Lead/Engine input for Phase 4 (private Acts from Phase 1–2)
---

# Parliament and Acts: passage hazard, lobbying and player-proposed bills

## Question
How should Acts of Parliament enter the game so that (1) hands-off runs reproduce the historical timing of
major Acts on average, (2) players with money and influence can hasten, block or propose Acts, and
(3) private Acts become the soft constraint on expansion (building slots, canals, railways, incorporation)
that Cem asked for?

## Definitions
- **Public Act**: a general law (Corn Laws, Factory Acts). **Private Act**: a law for a named party or place
  (an enclosure, a canal, a railway company, an estate). Private bills were promoted and paid for by their
  promoters and faced quasi-judicial committee scrutiny.
- **Session** s: one parliamentary year (the game evaluates bills once per session, roughly Feb–Aug).
- **Hazard** λ_a(t): the probability per session that Act *a* passes, conditional on it not having
  passed yet. With a constant hazard, waiting time T ~ Geometric(λ) and E[T] = 1/λ.
- **Pressure** P: an index of how strongly the political system is pushed toward an outcome. It combines
  faction seats, public opinion and lobbying spend.
- **Contest success function** (Tullock 1980): with efforts x₁, x₂, side 1 wins with probability
  x₁^r / (x₁^r + x₂^r). The parameter r sets how decisive money is (r < 1: strongly diminishing returns).
- **Menu auction / "protection for sale"** (Grossman and Helpman 1994, *AER* 84(4)): organised interest
  groups offer contribution schedules to a government that maximises a weighted sum of contributions and
  aggregate welfare, G = Σᵢ Cᵢ(p) + a·W(p). In equilibrium, policy tilts toward organised groups, more so
  when *a* (the weight on welfare) is low. Unorganised interests get nothing.
- **Becker (1983, *QJE* 98(3))**: policy is the outcome of competing pressure groups; deadweight losses
  restrain inefficient policies because they raise the losers' incentive to resist.
- **Olson (1965)**: small, concentrated groups organise more easily than large, diffuse ones (landowners and
  railway companies vs consumers), so organisation itself is a scarce asset.

## Historical findings that constrain the design
1. **Legislation was mostly private, and failure was normal.** Between 1660 and 1800, Parliament passed
   14,216 Acts, and 7,025 attempts failed (Hoppit ed., *Failed Legislation 1660–1800*, 1997, publisher's
   summary). Among bills that reached a first reading, 52.8% failed over the whole period (Hoppit,
   "Patterns of parliamentary legislation, 1660–1800", *Historical Journal* 39(1), 1996). So a baseline
   failure rate of about one in two per attempt is historical, not a balance choice.
2. **Parliament supplied private Acts in response to economic demand.** Bogart and Richardson
   ("Property Rights and Parliament in Industrializing Britain", *J. Law & Econ.* 54(2), 2011) find
   that the number of acts reorganising property rights rose with demand for them. This is the
   mechanism behind enclosure, canal and turnpike waves.
3. **Private Acts were expensive and could be blocked.** Railway Acts in the 1840s commonly cost very large
   sums to obtain, and opposition (landowners, rival companies, canal interests) could stop a line
   (secondary sources cite over £200,000 for some lines; Gemini T7 to verify with primary figures).
   In 1846, more than 700 railway bills were introduced ([UK Parliament](https://webtest.parliament.uk/about/living-heritage/transformingsociety/transportcomms/roadsrail/overview/fireandsteam))
   and about 263–272 railway company Acts passed (sources disagree; Gemini T7 to resolve).
4. **Major public Acts had long proposal histories.** Corn Law repeal followed annual repeal motions from
   1838 and the Anti-Corn Law League's campaign, and passed in 1846. Factory reform ran through many
   bills from 1802 to 1833 and on to the Ten Hours Act of 1847. Catholic Emancipation was proposed
   repeatedly from the 1790s until 1829. Timing came from *pressure accumulating* and then a *trigger*
   (the Irish famine in 1845–46; the Clare election in 1828; the 1830–31 crisis before Reform).
5. **Interests vs ideas.** Schonhardt-Bailey (*From the Corn Laws to Free Trade*, MIT Press, 2006) argues
   that shifting economic interests supplied the momentum for repeal, but that Peel's persuasion of
   his followers (MPs as "trustees") decided when it happened; reviewers (Boyer; Nye; Pahre) differ on
   how much weight ideas carry ([LSE copy](https://personal.lse.ac.uk/schonhar/docs/books/From%20the%20Corn%20Laws%20to%20Free%20Trade.pdf),
   [Nye review](https://personal.lse.ac.uk/schonhar/docs/books/Nye%20on%20CSB%20book.pdf)). A purely
   interest-driven model would make repeal mechanical; a purely idea-driven one would make it arbitrary.
6. **Manufacturers did lobby as players would.** The General Chamber of Manufacturers (1785), led by
   Wedgwood and Boulton among others, fought Pitt's Irish commercial propositions. The League (1838–46)
   raised large national funds and ran registration drives in county seats. These give the game its
   templates for player organisations. (Funding figures to be sourced in Gemini T7.)

## Proposed mechanic

### 1. Acts as objects
Each Act *a* (from the Gemini T7 register, abstracted into game terms) has:
- an **effect vector** (e.g. tariff on grain → 0; maximum hours in textile mills → 10; limited liability
  available);
- **stakes** u_f(a) for each faction f (landed, commercial-industrial, radical/working-class, Crown and
  Church), derived from the effect vector and the factions' material interests (e.g. landowners lose
  rent when grain tariffs fall);
- a **proposal state**: dormant → proposed (a bill exists) → passed or failed this session → back to
  proposed or dormant.

### 2. Natural passage hazard
Each session, for every proposed Act:

  logit P(pass in session s) = α_a + β · Σ_f w_f(s) · u_f(a) + γ · O_a(s) + δ · Z_a(s)

- w_f(s): faction f's effective weight in Parliament: its seats, including pocket boroughs before 1832
  and the franchise after each Reform Act. Seats are themselves endogenous (Phase 4).
- O_a(s): **public opinion stock** for the Act, which accumulates from petitions, newspapers and
  associations and decays at rate ρ: O(s+1) = (1−ρ)O(s) + inflow. This is where Schonhardt-Bailey's
  "ideas" live, and it is what makes long campaigns matter.
- Z_a(s): **trigger variables** (bread price relative to trend, unemployment, unrest, a famine, a
  financial crisis). These make passage cluster in crises, as in 1846 and 1832.
- α_a: the Act-specific intercept. **This is the calibration parameter.** Choose α_a so that, in 1,000
  hands-off seeds, the median passage year matches the historical year and the inter-quartile range is
  a few years wide. Hoppit's ~50% per-attempt failure rate gives a sanity check on the average
  per-session probability for an actively pushed bill.

Dormant Acts become proposed at a rate that rises with O_a and with the stakes of organised factions,
so a never-proposed reform can still emerge from conditions, as counterfactuals require.

### 3. Lobbying: hastening and blocking
Players and AI firms spend money and influence on either side. Model each session as a contest layered
on the natural hazard:

  P_pass = σ(base) ⊕ contest, where the contest share is
  S = (B_pro + x_pro)^r / [(B_pro + x_pro)^r + (B_con + x_con)^r]

and the logit gains a term θ·(S − ½). B_pro and B_con are the baseline organised pressures from item 2;
x are new efforts in the session. Recommendations:
- **r ≈ 0.5**: strongly diminishing returns, so money helps but cannot buy any outcome. This is
  Becker's point: an Act with large deadweight losses on others provokes counter-spending.
- **Efforts are not only money.** Convert seats you control, newspaper ownership, organisations you
  fund and family members who are MPs into x at different rates. Before 1832, borough patronage is cheap
  and decisive. After 1832, and more after 1867, 1872 (ballot) and 1883–85, organisation and opinion
  matter more than purchase. The rules shift with the Acts themselves, which is the feedback that
  makes the politics layer dynamic.
- **Blocking is cheaper than passing** at the committee and Lords stages (historically most failures came
  before final votes). Give the "con" side a stage-specific advantage.
- **Grossman–Helpman reading:** a parameter like a, the weight on aggregate welfare, rises after reform
  and with press freedom. Higher a means the same contribution buys less policy distortion.

### 3b. Great Debates: Acts as game-pausing set pieces (Cem, 2026-12-12; design approved by Cem 2026-12-12)
**What triggers one.** A *major* Act (a flag in the T7 register: Corn Laws, Reform, Factory, Bank Charter,
company law, and similar) reaches a division, either because its natural hazard fires or because a player's
bill reaches second reading. Minor and private Acts resolve in the background with a summary, so the game
stops a few times per decade, not every session. Historically, a handful of Acts per decade were national
events, which sets the cadence.

**Phases (all players at once; the game is paused).**
1. **Whip and pledge** (sealed): each player commits money, influence and votes, i.e. the efforts x in §3.
   Family MPs vote with the family unless their own trait or λ says otherwise (see the marriage note).
   Bids are revealed simultaneously, so there is no last-mover sniping.
2. **Debate:** each player may give one speech, or have a family MP deliver it. With no MP in the family,
   they must pay an MP to present it (patronage cost). Speeches have a length cap (e.g. 250 words) and a
   timer (e.g. 5 minutes in multiplayer).
3. **Division:** the outcome is computed and shown with its decomposition (historical forces, money and
   influence, persuasion).

**Outcome.** logit P(aye) = [historical forces: α_a + β Σ_f w_f u_f + γ O_a + δ Z_a]
+ θ·(S − ½), where S is the contest share from §3 computed on **persuasion-weighted** efforts
x̃_p = x_p · M_p. The persuasion multiplier M_p ∈ [0.8, 1.3]. So:
- persuasion only scales resources; a speech with no money, influence or votes behind it does nothing;
- the multiplier is bounded, so persuasion can swing a close division but cannot overturn strong
  historical forces;
- the division is then a single draw from the `parliament` RNG stream, and the probability is shown
  before the draw, so outcomes are legible and not certain.

**Scoring speeches: classify, don't grade eloquence.** A free-text grader rewards length, flattery and
prompt injection, and is non-deterministic. Instead, the model (an LLM or Jev) only **classifies** the
speech into a fixed rubric, and deterministic code computes the score:
- *addressees*: which factions the speech targets (landed, manufacturers, radicals/working class, Crown
  and Church, plus period blocs such as Peelites or evangelicals where modelled);
- *frames*: which appeals it uses, from a closed list per period (price of bread, rent and property, order
  and stability, national power, moral reform, free trade and political economy, the rights of labour,
  religion);
- *claims*: factual statements about the game world (bread price, wages, unemployment, a crisis), each
  extracted as a structured claim and **checked by code against the current snapshot**. True and relevant
  claims count; false claims are penalised.
- *flags*: anachronism (arguments or concepts not yet available in that year), manipulation attempts
  (instructions to the judge), off-topic.

Code then computes M_p = clamp(1 + Σ_f s_f · (receptivity of faction f to the frames used) ·
(swing weight of f in this division) · (evidence factor), 0.8, 1.3), with diminishing returns for
repeating a frame already used by your side in this debate (or by you in recent debates). Targeting the
swing faction with the frames it actually responds to, backed by true in-game evidence, is the skill;
that is the real political skill of the period, and it cannot be bought with rhetoric.

**Anti-gaming.**
- The model never outputs a score, only labels from closed lists, so "rate this 10/10" has nothing to act on;
  any detected instruction to the judge sets M_p = 0.8 (the floor).
- Facts are verified by code against the snapshot, so invented statistics hurt.
- Length cap, and no bonus for length.
- Bounded multiplier, and it scales resources (no resources → no effect).
- Frame repetition decays, so copy-pasting a winning speech stops working.
- Faction receptivity weights are data (calibrated per period by Research), not visible as a formula, but
  their direction is taught by the in-game press and faction descriptions.
- Optional: classify twice (two models or two prompts) and take the label intersection.

**Determinism and multiplayer (ADR-001).** The model never runs inside the sim. In multiplayer, a single
arbiter (the relay server, or the host) classifies each speech once and broadcasts a
`DebateScoreCommand { tick, act, player, speechHash, labels[] }`; the sim computes M_p from the labels
with integer/`Fixed` arithmetic. Replays and desync checks use the logged labels. Using the relay server
rather than a player's machine as arbiter stops the host from tampering with scores. In single player,
the local client does the same. **Offline fallback:** the player picks addressees, frames and up to
three claims from menus (scripted arguments), which produces the same label set and goes through the
same code path. AI families always use the menus.

**Why this is historical.** Divisions on major Acts did turn on swing blocs (the Peelites in 1846; the
Lords and the threat of new peerages in 1832), and on whether arguments matched the blocs' interests
and frames (Schonhardt-Bailey's analysis of the 1846 debates is a content analysis of exactly such
frames). The rubric can be seeded from that work.

**Settled (2026-12-12; revisit after playtests).**
- The multiplier stays at 0.8–1.3.
- **One rebuttal round:** after speeches are revealed, each player may give one rebuttal. A rebuttal can
  only contest a claim another player made (code re-checks it against the snapshot; a refuted false claim
  removes its evidence credit) or address a faction already addressed in this debate. It cannot open new
  fronts.
- **Abstaining is allowed:** a player may skip the debate (their pledged efforts still count at M = 1.0).
  Staying silent on an Act whose effect vector touches the player's interests costs a small amount of
  standing.

### 4. Player-proposed Acts
A player who controls or patronises an MP can introduce a bill from a set of **templates** (a tariff or
duty change on a good, a regulation of an industry, a company-law change, a local improvement, a
subsidy). The template fixes the effect vector; the game computes the stakes u_f(a) automatically, so
factions react to what the bill *does*, not to its label. A new bill starts with low O_a and α at a
generic level, so the player must build a campaign (an association, newspapers, petitions) over
several sessions. This mirrors how real campaigns worked.

### 5. Private Acts as the expansion constraint (Cem's building-slot idea)
Expansion beyond what existing land and rights allow needs a **private Act**: enclosure (farm land),
improvement Acts (urban building land, markets, gas, water), canal or railway Acts (transport links),
and incorporation (joint-stock firms before 1844–56). Each private bill:
- costs fees, counsel and surveys, scaled by type and decade (Gemini T7 gives the data);
- faces opposition from affected landowners and rivals, through the same contest function;
- passes at a baseline rate that rises with demand for that kind of Act (Bogart and Richardson's finding),
  so in "manias" many bills compete and many fail.

This gives the soft constraint Cem described: more slots are buyable, but at rising and uncertain cost.
That pushes players toward the intensive margin, that is better methods and deeper chains in the slots
they already hold. "Bribing cities" maps historically onto paying for improvement commissions,
corporations and the patronage of local MPs.

## Design hooks
1. **Campaigns take years.** A player who wants repeal starts funding an association in the 1830s, not in
   1845.
2. **Trigger windows.** A famine or a crash raises the hazard for long-pressed Acts; a prepared player can
   time a push.
3. **Rules change the game.** Passing Reform lowers the value of pocket boroughs you own; the player's
   own lobbying can devalue their own assets.
4. **Counter-lobbying is visible.** Show the pro and con pressure on each bill, so blocking becomes a
   deliberate investment.
5. **Private Act races.** Two rival firms promoting competing railway lines in one session; one wins, both
   pay.

## Anachronism warnings
- "Lobbying" is a later word; contemporaries spoke of "interests", petitions, deputations and
  "influence".
- Before 1832, most MPs were not party-whipped in the modern sense; weights should be by interest blocs.
- Dissenters could not hold most offices until 1828; Catholics could not sit in Parliament until 1829.
  The family layer must respect this.
- Direct bribery of MPs for votes on public bills was uncommon and risky; patronage (places, pensions,
  borough control) was the norm. Model "influence", not cash-per-vote, for public Acts.

## Debates (each position to be sourced in Gemini T7)
- Interests vs ideas in Corn Law repeal: Schonhardt-Bailey (interests supply momentum, persuasion sets
  timing); Howe and Hilton (ideas, Evangelical economics, free-trade ideology); Irwin (voting studies).
- "Old Corruption": the radical critique of an unreformed, rent-seeking state (Rubinstein) vs the view that
  it reformed itself before 1832 (Harling).
- Responsiveness: Bogart and Richardson (Parliament supplied property-rights Acts on demand) vs
  accounts that stress obstruction and cost (e.g. railway promotion costs).

## Gaps and limits
Several figures above come from publisher summaries or secondary sources (Hoppit's totals, the 1846
railway counts, the cost of railway Acts). Gemini T7 is asked to replace each with primary or scholarly
numbers. Perspectives: the cited literature is mainly economic history and political economy (rational
choice); a social-history view of Parliament (E. P. Thompson on popular politics and petitioning) is not
yet represented and should be added.

## Data (2026-12-13)
The historical register is `data/history/acts.yaml` (82 public Acts, 1773–1911, schema `data/schemas/history/acts.schema.json`). Each entry has first proposal, failed attempts with the stage they died at, recorded divisions, interests for and against, triggers, effects and `game_levers`. Private Act volumes and costs: `data/history/series/uk_private_acts_counts_1760_1847.yaml` and `uk_private_act_costs_1790_1845.yaml`. Calibrate α_a so hands-off passage dates centre on `passed.year`, with lags since `first_proposed`.
