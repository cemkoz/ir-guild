# Status, state capture and reform: mechanic note (v1.0, 2026-12-12)

**Status.** Design approved by Cem: a positional family stock, slow conversion, a trade penalty, status as an
input (not a score), and discrete thresholds. Cem added: "The status competition should actually be important…
higher status people should be able to make legislation to punish their opponents, capture the state and so on."
This note formalises that, plus the brakes that stop a runaway leader.
Values marked (L) are literature recall; (P) are placeholders. Gemini T11 replaces both.

## 0. Definitions

| Symbol | Meaning |
|---|---|
| f | family (the unit of agency) |
| S_f | status stock (≥ 0), a family-level state variable |
| σ_f | **positional status** = rank of S_f among all families (player and background), scaled to [0,1]. This is the σ used in `marriage-market-mechanic.md`. |
| δ_f | status depreciation per year |
| I_f^k | spending on status input k (land, seat, schooling, philanthropy, house, marriage) |
| τ | years an input has been held (tenure) |
| R_a | annual rent from capture action a |
| Γ_j | **grievance** stock of social group j (labourers, artisans, manufacturing middle class, Dissenters, Irish) |
| Θ | revolutionary **threat**, a function of Γ |
| λ_ℓ ∈ {0,1} | availability of capture lever ℓ (pocket boroughs, sinecures, …); Reform Acts set λ_ℓ = 0 |

The marriage note's ΔG (prestige cost of marrying down) is a change to S_f, not a separate stock.

## 1. Accumulation

S_{f,t+1} = (1 − δ_f) S_{f,t} + Σ_k h_k(I_f^k, τ) + E_{f,t}

- **Maturation (Bourdieu's slow conversion).** h_k rises with tenure: h_land(L, τ) = θ_L · L · min(1, τ/T_L), with T_L ≈ 25 years (P).
  Land bought this year counts for little; the grandson inherits "old" land. Schooling (Eton, Oxbridge) pays into S
  only when the schooled heir becomes head. A country house pays only once it is built (3–6 years (P)).
- **Endowments E.** Titles, offices and inheritance of a status-rich spouse's connections (marriage note §7).
- **Depreciation with a trade penalty.** δ_f = δ_0 + δ_tr · v_f · (1 + ν · 1[gentry or titled]),
  where v_f ∈ [0,1] is **visible trade**: the share of family income from firms the head personally manages.
  Owning shares or land rents is not visible; running a mill is. δ_0 ≈ 0.02, δ_tr ≈ 0.03, ν ≈ 1 (P).
  This is the "smell of the shop": the cheapest climb is to withdraw from management, which forfeits know-how
  (span of control, ADR-005) and compounding returns.

**Why positional.** Payoffs use σ, not S. As the middle class gets rich, everyone's S rises and the price of a
given rank rises with it (Hirsch 1976). The status sink therefore scales with the economy and cannot be bought out
by late game. It also makes status races zero-sum, which is what makes capture worth fighting over.

## 2. Payoffs: status as an input

| Channel | Mechanism | Link |
|---|---|---|
| Marriage | σ enters surplus Φ via a·σσ′ and b·σw | marriage note §3 |
| Parliament | faction weight w_f and a family's lobbying effort multiplier m(σ) = 1 + μσ (μ ≈ 1 (P)) | Acts note §2 |
| Credit | loan-to-value cap ℓ(σ) = ℓ_0 + ℓ_1 σ. Before 1833/1854 the usury cap rationed credit by quantity, so who got lent to was decided by reputation (Pressnell 1956; Hudson 1986) | transport-credit-starter §5 |
| Patronage | government contracts (navy victualling, ordnance), EIC writerships for younger sons, Church livings | §4 below |
| Thresholds | discrete offices unlock actions (§3) | — |

## 3. Thresholds

| Rank | Entry rule (historical) | Unlocks |
|---|---|---|
| Justice of the Peace | landed qualification £100/yr (1744 Act) (L); Lord Lieutenant's nomination | Poor Law and wage-setting, Combination Act prosecutions, licensing; selective enforcement (§4) |
| MP | property qualification £600/yr county, £300 borough until 1858 (L); a seat (bought, controlled, or contested) | votes, private-bill committees, proposing bills |
| Baronet / knight | Crown grant: Peel (cotton) baronet 1800; Arkwright knighted 1786 (L) | +E, marriage σ |
| Peer | Crown grant, scarce: a supply of creations per decade from data (T11). Few manufacturers before the 1880s; Strutt (Lord Belper, 1856) is an early case (L) | Lords seat (veto on Acts), top σ |

Thresholds are **rationed by quantity**, with supply from T11, not by an S cut-off. That keeps them positional too.

## 4. Adversarial actions: capturing the state

Each capture action a costs influence c_a, pays rent R_a, and has visibility g_a, which feeds grievance (§5).

| Action | Historical model | Rent R_a | g_a |
|---|---|---|---|
| **Sectoral protection Act** | Corn Law 1815; timber duties; sugar duties for West India interest | price wedge on own output | high |
| **Block a rival's private Act** | landowners opposing canal and railway bills, or extracting compensation (Bogart & Richardson 2011) | rival denied slot; or a cash settlement | low |
| **Targeted burden** | an Act or bylaw raising a rival's costs: tolls, rating, smoke or nuisance clauses | rival's cost up | medium |
| **Sinecure / place** | Old Corruption: Exchequer tellerships, colonial offices (Rubinstein 1983; Harling 1996) | annual salary | medium |
| **Pocket borough** | buy control of a borough's seats (Gatton, Old Sarum) | +w_f, seats for clients | medium |
| **Selective enforcement** (JP only) | Combination Acts against a rival's workforce, game laws, licensing | rival's labour disrupted | medium |
| **Patronage contract** | navy, ordnance, EIC supply | margin on contract | low |

Targeted actions record **hostility** H_{gf} of the victim g toward f. Hostility lowers the cost of coalitions against f (§6).

**Feedback risk.** Status → capture → rents → status is a positive loop. With nothing else the leading family
locks in by about 1800. §5–§6 are the brakes.

## 5. Brake 1: grievance, threat and Reform (Acemoglu–Robinson)

**Grievance** of group j:

Γ_{j,t+1} = ρ Γ_{j,t} + Σ_a g_a · x_{a,j} + η · max(0, p_bread,t / p̄_bread − 1) + χ · D_t

- x_{a,j} is the incidence of capture a on group j (the Corn Laws hit labourers and manufacturers alike);
- the bread-price term reads the wheat series in `data/history` (T2/T6), so 1795, 1800, 1812, 1817, 1839–42 bite on their own;
- D_t covers demobilisation and trade slumps (1816–19);
- ρ ≈ 0.8 per year (P).

**Threat** Θ_t = logistic(κ_Γ · Σ_j ω_j Γ_j − θ*). Θ does three things.

1. **It enters Reform hazards.** Θ is in the Z_a trigger term for Reform-type Acts in the Acts logit. Empirical anchor: Aidt & Franck (2015, *Econometrica*) find Swing-riot intensity near a constituency raised its MPs' pro-Reform vote in 1831.
2. **It triggers unrest events.** Machine-breaking (Luddites 1811–12, Swing 1830, Plug Plot 1842) falls hardest on visible capturers and mechanisers.
3. **It carries a small revolution tail.** Revolution expropriates a share of top-σ families' land and rents. It is open-ended and counterfactual, but rare under hands-off calibration.

**Reform Acts dissolve capture levers.** They set λ_ℓ = 0 (or cut R_a):

| Act | Lever removed |
|---|---|
| Economical reform 1782; sinecure abolitions 1810s–1830s | sinecures (gradual) |
| Repeal of the Combination Acts 1824 | selective enforcement (partial) |
| Reform Act 1832 | pocket boroughs (56 disfranchised (L)) |
| Municipal Corporations Act 1835 | closed borough corporations |
| Corn Law repeal 1846 | sectoral protection on grain |
| Navigation Acts repeal 1849 | shipping protection |
| Northcote–Trevelyan 1854, open competition 1870 | civil service patronage |
| Ballot Act 1872; Corrupt Practices Act 1883 | vote buying, treating |

The elite's strategic problem is A–R's: extract until the expected cost of Θ (riots, revolution tail, losing the lever entirely)
exceeds the marginal rent. Conceding early (a moderate Reform) can preserve more than holding out. In Great Debates, top-σ
players choose whether to oppose or concede; that is the 1831–32 and 1846 decision made playable.

## 6. Brake 2: rival coalitions (Olson)

- **Organisation costs.** Small concentrated groups (landowners, West India interest) organise cheaply. Large diffuse ones (consumers, manufacturers) need an entrepreneur to pay a fixed cost F (Olson 1965).
- **Leagues as player institutions.** A player can found a League (the Anti-Corn Law League model, 1838) by paying F. Members then pool lobbying effort in the Tullock contest, and the League raises O_a (public opinion) for its target Act. Hostility H toward the capturer lowers F and raises member effort.
- **Rent dissipation.** Contests are Tullock with r ≈ 0.5 (Acts note), so contested rents are partly dissipated. Capture is profitable mainly when uncontested, i.e. before rivals coalesce.

## 7. Calibration targets and lock-in check

**Hands-off moments (from T11 when delivered):**
- peerage creations per decade and the share going to commercial or industrial families;
- the share of land bought by new wealth;
- MPs by interest (land, commerce, industry, law), 1790–1900;
- **top-σ persistence:** the probability that a top-decile family is still top-decile 50 years on.

Stone & Stone (1984) argue the landed elite was nearly closed to new money. Rubinstein (1977, 1981) finds the very rich were mainly
London commerce and finance, not northern industry. F.M.L. Thompson (2001) finds more gentrification than Stone allows.

**Lock-in test (playtest).** Over 1,000 seeds:
- the leading family's share of total S in 1830 should stay below a cap (P: 3× its 1770 share);
- top-decile persistence should fall inside the historical band;
- reinvestment share s (industry vs land) should spread across families rather than collapse to "everyone exits industry".

The last guards against the coordinator's risk: status as an input made too strong.

## 8. Debates to keep open

- **Why Reform?** Acemoglu & Robinson (2000, QJE) say threat of revolution forced franchise extension. Lizzeri & Persico (2004, QJE) say elites extended it voluntarily to get public goods instead of patronage. The game encodes both: Θ in Z_a, plus the elite's own gain from public-goods Acts (sanitation, railways).
- **How corrupt was Old Corruption?** Rubinstein (1983) and Harling (1996) argue it was largely cleaned up internally by 1830, before 1832. This argues for gradual λ_ℓ decay rather than switching levers off overnight.
- **Gentrification.** Wiener (1981) argues the industrial spirit decayed as manufacturers gentrified. Rubinstein, Thompson and others dispute the scale. Our trade penalty δ_tr is the knob; calibrate it to the land-purchase moment, not to Wiener's thesis.

## 9. Engine and data hooks

- **WorldState.** S_f, τ per input, v_f, H_{gf}, Γ_j, λ_ℓ. All are Fixed and hashed.
- **Commands.** `CaptureAction {family, action, target?}`, `FoundLeague {act}`, `JoinLeague`.
- **Snapshot.** σ_f, threshold ranks, Γ by group (shown as a "temper of the country" gauge), Θ band.
- **Data.** `data/game/status.json`: h_k, T_L, δ_0, δ_tr, ν, capture table, Reform → lever map; each record carries `calibration`.
- **Gemini T11** supplies: peerage creations, land purchases, MPs by interest, sinecure costs, borough counts, the electorate, and Reform dates.
