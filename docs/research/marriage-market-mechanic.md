---
title: Marriage markets — matching, settlements, know-how and the status-for-money trade
author: Research team
date: 2026-12-12
status: draft v1 for Lead/Engine (Phase 2 input)
---

# Marriage markets: matching, settlements, know-how and the status-for-money trade

## Question
How should marriage work so that it is (1) historically realistic for gentry, merchant and manufacturing
families in 1770–1914, (2) a real economic decision that moves capital, status and **know-how** (the
specialisation mechanic Cem chose: know-how stocks held by family members, learned, taught, lost at
death, gained by marriage), and (3) calibrated so that hands-off runs reproduce historical sorting
patterns?

## Definitions
- **Matching market**: two sides (here, eligible men and women), each person matched to at most one
  partner or to no one (single, the "outside option").
- **Surplus** Φ_ij: the joint value of the match between i and j, over their values of staying single.
- **Non-transferable utility (NTU)**: no side payments; each person ranks partners. **Gale–Shapley (1962)
  deferred acceptance** finds a stable matching (no pair would both rather match with each other).
- **Transferable utility (TU)**: partners can split Φ_ij by side payments (here, dowries/portions,
  settlements and jointures). In the **assignment game** (Shapley and Shubik 1972), the stable matching
  maximises total surplus Σ Φ_ij μ_ij, and the dual variables u_i, v_j are each person's equilibrium
  payoff; transfers follow from them.
- **Becker (1973, *JPE* 81(4))**: if Φ is supermodular in the partners' traits (∂²Φ/∂x∂y > 0), the
  stable matching is **positively assortative**: like marries like. If traits are substitutes, the
  matching is negatively assortative.
- **Choo and Siow (2006, *JPE* 114(1))**: TU matching with logit (extreme-value) taste shocks. The
  number of matches between types x and y satisfies
  μ_xy / √(μ_x0 · μ_0y) = exp(Φ_xy / 2),
  where μ_x0 and μ_0y are the numbers of singles of each type. This identifies Φ from observed match
  counts, so the game's surplus parameters can be **estimated from historical marriage tables** rather
  than guessed.
- **Kelso and Crawford (1982)**: deferred acceptance with discrete transfers (a "salary adjustment"
  process) reaches a stable TU outcome. This is a practical deterministic algorithm for our sim.
- **Portion / dowry**: capital a bride's family pays with her. **Jointure**: the widow's income secured on
  the husband's estate. **Pin money**: the wife's separate allowance. **Marriage settlement**: the deed
  that fixes all three, often through trustees.
- **Strict settlement**: a land settlement making the current holder a life tenant and entailing the
  estate on the eldest son, with portions for younger children charged on it.
- **Coverture**: the common-law rule that a married woman's personal property passed to her husband,
  except property settled in trust for her separate use; reformed by the Married Women's Property Acts
  of 1870 and 1882.

## Historical findings that constrain the design
(Numbers and claims below are for Gemini T8 to verify and extend; sources are the standard literature.)
1. **Marriage was a property contract among the propertied.** Settlements fixed portion, jointure and pin
   money, and the strict settlement tied land to the line (Habakkuk, *Marriage, Debt and the Estates
   System: English Landownership 1650–1950*, 1994; Bonfield, *Marriage Settlements 1601–1740*, 1983).
   Portions were capital transfers that often paid off estate debts, which is why the trade of status for
   money existed.
2. **Status for money existed, but was rarer than the stereotype.** Stone and Stone (*An Open Elite?
   England 1540–1880*, 1984) argue that few new men bought or married into the landed elite before the
   late nineteenth century. F. M. L. Thompson (*Gentrification and the Enterprise Culture*, 2001) and
   Rubinstein stress the slow and partial gentrification of business wealth. The design should make
   cross-class matches *available and valuable* but *not the default*.
3. **Business families used marriage to build firms.** In middle-class Birmingham and Essex, kin and
   in-law networks supplied partners, credit, managers and trust (Davidoff and Hall, *Family Fortunes*,
   1987). Quaker and Unitarian dynasties (Darby, Lloyd, Barclay, Gurney, Galton, Wedgwood–Darwin)
   intermarried heavily; Quakers who "married out" were disowned until 1859. Religious **endogamy** was
   therefore a credit and know-how network, not just a preference.
4. **The American heiresses** ("dollar princesses", c. 1870–1914): heavily indebted peers married rich
   American brides (Jennie Jerome and Lord Randolph Churchill 1874; Consuelo Vanderbilt and the 9th Duke
   of Marlborough 1895). Montgomery (*Gilded Prostitution*, 1989) gives counts. This is the
   status-for-money trade on an international market, timed with the agricultural depression's hit to
   rents after the late 1870s.
5. **Demography.** English women's mean age at first marriage fell over the eighteenth century and was
   around the mid-twenties; it was higher in the elite and the professions (Wrigley and Schofield,
   *The Population History of England 1541–1871*, 1981; Wrigley et al., *English Population History from
   Family Reconstitution*, 1997; Hollingsworth's peerage studies). Elite fertility began falling from
   the 1870s. Child mortality makes the number of surviving heirs stochastic, which is exactly what
   makes succession and know-how loss dangerous.
6. **Law changes the rules.** The Marriage Act 1753 required parental consent under 21; the
   Matrimonial Causes Act 1857 created civil divorce; the Married Women's Property Acts (1870, 1882)
   ended coverture; marriage with a deceased wife's sister was void until 1907. Several of these can be
   Acts in the Parliament mechanic.
7. **Theory of dowries.** Botticini and Siow ("Why Dowries?", *AER* 93(4), 2003) model dowries as
   pre-mortem inheritance for daughters when sons stay with the family business, which fits the British
   pattern of land and firm to sons, portions to daughters. Anderson ("The Economics of Dowry and
   Brideprice", *JEP* 21(4), 2007) surveys the price-like behaviour of dowries.

## Proposed mechanic

### 1. Types
Each eligible person i has a type x_i:
- status σ (rank: peerage, gentry, professions, merchant, manufacturer, artisan);
- expected wealth: the portion or inheritance they bring, w;
- **know-how vector** k ∈ ℝ₊ᴺ (one entry per industry or technique family);
- religion/denomination ρ (Anglican, Dissenter by denomination, Catholic, Jewish);
- age, region, traits (drive, piety, sociability), and family connections (correspondents, credit lines,
  seats in Parliament).

### 2. Surplus
For a match between i and j:

  Φ_ij = a·σ_i·σ_j + b·(σ_i·w_j + σ_j·w_i) + c·⟨k_i, A·k_j⟩ + d·1[ρ_i = ρ_j] + e·(network_i ∩ network_j) − f·|age_i − age_j − m| + ε_ij

- **a > 0**: status complementarity → positive assortative sorting on rank (Becker).
- **b**: the **status-for-money term**. When b·σ·w is large relative to a·σ·σ', a cash-rich manufacturer's
  daughter matches with a status-rich, cash-poor gentry son. The size of b relative to a sets how open
  the elite is; Stone and Stone imply it is small for most of the period, and rents falling after 1879
  raise the gentry's marginal value of w (the dollar princesses).
- **c and A**: know-how complementarity. A is a matrix of how industries' know-how combine (e.g. iron and
  engineering high, cotton and banking moderate). The spouse brings their birth family's know-how into
  the household, where it can be taught to children.
- **d**: religious endogamy; for Dissenters this also unlocks the denomination's credit and partnership
  network. Large d for Quakers before 1859 (marrying out cost membership).
- ε_ij: an idiosyncratic logit shock (affection, chance), drawn from the RNG stream `marriage`.

### 3. Market clearing and transfers
Each year, at the family council, the eligible pool in each marriage market (region × broad class band,
plus a London Season market for the elite and, after 1870, a transatlantic market) is cleared:
- AI families: **deterministic Kelso–Crawford deferred acceptance** with portions on a discrete grid
  (e.g. £0, £1,000, £2,500, £5,000, £10,000, £25,000…), proposals in canonical id order. This is
  deterministic, float-free (surplus in `Fixed`), and converges to a stable TU outcome.
- The equilibrium transfer is the **portion and jointure** written into the settlement: money moves
  between the two families' balance sheets, and a jointure becomes a charge on the husband's estate.
- **Calibration:** pick (a, b, c, d, f) so that, under Choo–Siow, the hands-off match frequencies by
  type reproduce historical tables (share of peers marrying daughters of commoners or business, Dissenter
  endogamy rates, age gaps). This is a standard estimation exercise once Gemini T8 supplies the counts.

### 4. Player decisions
- The player sees a shortlist of candidates for each eligible child, with the surplus decomposed
  (status, money, know-how, religion, connections) and the portion the other family would require or
  offer at the current market price.
- **Levers:** raise a child's value (education raises know-how; a seat or a title raises status), pay a
  larger portion, enter the London Season (a costly entry fee for the elite market), or wait (age reduces
  value at different rates by sex and period, which is historical and harsh).
- **Settlement terms are choices with later consequences:** a strict settlement protects the estate but
  prevents selling land to fund industry (a real tension for gentry-industrialists); a generous jointure
  burdens the heir; settling property on a daughter's separate use protects it from a spendthrift
  son-in-law (before 1882).

### 5. Links to other systems
- **Specialisation (know-how):** a family can stay on the frontier only in industries where its members
  hold know-how. Marriage is the main way to **acquire know-how in a new industry**, besides hiring
  managers or educating children; death without teaching loses it. This makes the marriage market part
  of the Red Queen difficulty curve.
- **Credit and partnerships:** in-laws become preferred partners and lenders (lower interest, higher
  trust). Partnership dissolution at death (pre-1844) interacts with this.
- **Politics:** marrying into a family that controls a borough or an MP raises influence for the
  Parliament mechanic; marriage law itself can change through Acts.
- **Succession:** the number and sex of surviving children (demography stream) determine whether the
  estate passes, splits, or falls to a cousin under the settlement.

### 6. Sons-in-law as managers: know-how and the agency problem (Cem, 2026-12-12)
The intended strategy: marry a daughter to a skilled suitor (e.g. a mining engineer) and make him a
manager. This should be a **reliable but imperfect** substitute for an heir who holds the know-how.

**Historical anchor.** Richard Reynolds married Hannah Darby (1757) and ran the Coalbrookdale works
during the Darby heirs' minority; in-law partners and managers were common in business families
(Davidoff and Hall 1987). Gemini T8 should collect more cases and any evidence on in-law managers'
performance versus hired managers.

**Formalisation.** A manager m chooses effort e and diversion d (embezzlement, side deals, shirking).
His payoff is w + λ_m · V_family(e, d) + (1 − λ_m) · d − c(e), where λ_m ∈ [0, 1] is how much of the
family's value he internalises.
- Hired manager: λ ≈ 0, so incentives must come from pay and monitoring (costly; output falls with
  distance and with the owner's own know-how gap, because the owner cannot judge his work).
- **Son-in-law: λ_sil ∈ (0.4, 0.8)**, rising with the strength of the match (surplus, affection ε, children
  born, whether his own capital is in the firm). Diversion and shirking fall accordingly. He can still
  leave, quarrel, or favour his own birth family if his λ toward them is higher.
- Heir: λ ≈ 1 (subject to traits: a spendthrift or conservative heir has other problems).

**Know-how accounting.** Let k_m be the son-in-law's know-how vector.
- While he manages a works in industry n, the works uses k_m[n] at full strength: he is the skilled
  person on site.
- For the *family's* frontier test (which industries the family can stay on the frontier in), his
  know-how counts at a discount δ < 1 (e.g. 0.6). He is not the decision-maker, and he can leave.
- His children (the family's grandchildren) can be **taught** his know-how, which converts it into the
  family's own stock over one generation. This is the slow, reliable path Cem describes.
- If the daughter dies or the marriage breaks down, λ_sil drops sharply, so the arrangement carries risk
  through the demography stream.

**Balance check for Playtest.** "Hire a manager" vs "marry in a manager" vs "educate an heir" should
each be best in some situations: hiring is fast but leaky; marriage is slower (it needs a marriageable
daughter and a suitable match on the market) but more loyal; educating an heir is slowest and most
complete.

### 7. The cost of marrying down: prestige as a stock (Cem, 2026-12-12)
**Decision:** calibrate to the T8 data, but make a less prestigious match a real trade-off, especially for
aristocrats.

**Mechanism.** The family's **standing** G (the dynasty-level stock in the games study, R5) and each
child's **birth prestige** depend on both parents' status:

  prestige_child = π · σ_father + (1 − π) · σ_mother (π ≈ 0.6–0.7, patrilineal title law),

and a match below the family's rank costs standing at the wedding:

  ΔG = −κ_rank · max(0, σ_family − σ_spouse) · (1 + ν · 1[titled]),

with ν > 0, so the penalty is larger for titled families (snobbery about "trade" was strongest at the
top). The losses are concrete:
- the heir's prestige lowers his own marriage prospects next generation (a compounding cost);
- standing feeds into influence in the Parliament mechanic (fewer invitations, weaker patronage) and
  into access to the London Season market;
- some offices and honours have minimum prestige thresholds.

The cash side of the trade (the portion b·σ·w) is paid now; the prestige cost compounds over
generations. That is the intertemporal trade-off: cash to save the estate today versus standing for
the line. The penalty **decays** over time (κ falls with the number of generations since the match, and
falls for the whole society after about 1880), so "new money" becomes "old money" in two or three
generations, which matches the gentrification literature (Thompson 2001).

**Calibration.** Fit (a, b, κ_rank, ν) jointly to T8's sorting tables: the hands-off share of peers
marrying business daughters must match the data by decade. The prestige penalty is what keeps that
share low even when b is large, so the two parameters are identified separately by the rise in
cross-class marriage when rents fell after 1879 (b·w rises in value; κ does not change).

## Design hooks
1. **The portion squeeze.** Several daughters at once can drain a firm's working capital in a slump.
2. **Gentry and trade.** A cash-poor estate with coal under it and a manufacturer with no status: the
   match funds the colliery and buys the manufacturer's grandchildren a place in society.
3. **The Quaker network.** Marrying within the denomination opens cheap credit; marrying out closes it.
4. **The American heiress.** After 1879, rents fall and a transatlantic market opens for indebted titles.
5. **A know-how merger.** An ironmaster's daughter marries an engineer's son; the grandchildren hold
   both, and the family can take the next frontier step.

## Anachronism warnings
- Love matches were the ideal by the late eighteenth century, but among the propertied, parental consent
  and settlements remained central. Show affection (ε) but do not let it dominate.
- Women could not hold most property independently of trustees before 1870–82. Daughters' know-how
  counts within the household (and historically many wives ran parts of businesses), but legal control
  of capital follows the law of the period.
- Same-sex marriage is outside the period's law; avoid implying otherwise in the mechanic.
- Divorce before 1857 needed a private Act of Parliament: rare, expensive and almost only for men.

## Debates
- **An open elite?** Stone and Stone (largely closed) vs earlier accounts of easy mobility (e.g. Perkin,
  *The Origins of Modern English Society*, 1969) and later nuance (Thompson 2001). The b parameter is
  where this debate sits; calibrate it to the data, not the trope.
- **Companionate marriage:** Stone (*The Family, Sex and Marriage*, 1977) argued for a rise of
  affective individualism; critics (Macfarlane 1986; Houlbrooke) see more continuity. This sets how
  large the ε shock should be relative to the economic terms.
- **Separate spheres:** Davidoff and Hall emphasise middle-class women's withdrawal from business; Vickery
  (*The Gentleman's Daughter*, 1998) and work on women in business challenge how complete it was. This
  bears on whether wives' know-how should be usable directly.

## Gaps
Claims here come from standard works cited by author; Gemini T8 is asked to supply page-level figures
(sorting tables, portion sizes by rank and decade, ages at marriage, fertility and child mortality by
class). Perspectives: economic theory (Becker, matching) and social history (Davidoff and Hall, Stone,
Vickery) are both represented; feminist legal history of coverture (e.g. Staves; Erickson,
*Women and Property in Early Modern England*, 1993) should be added for the settlement law.
