# ADR-014: Loan contracts and local banks (replaces the free overdraft of ADR-006)

Status: accepted (2026-12-13). Cem: "debt should have a fixed cost: you shouldn't be able to costlessly take loans. You
need to enter particular contracts and they're limited, especially early in the game. Maybe from local banks."

## Problem
ADR-006 gave every firm an automatic overdraft of half its plant and stock, free to arrange, at 5%. Leverage was costless
and unlimited by who would lend, so the 1770s looked like 1870, and panics had nothing to bite on.

## Mechanism
**Lenders.** Banks are entities in towns (`data/game/lenders.json`: per-town target counts by year). Private country banks
from 1770 (one or two per provincial town, a handful in London), more by 1810, joint-stock banks from the town's
joint-stock year (1826 Act; London from 1834). Each bank has a lending capacity that grows yearly, a single-borrower cap,
accumulated losses, and a relationship (months as a customer) with each firm. Banks lend only to firms with an account,
and only in their own town. A bank is founded when a town is below its target (at most one per kind per year).

**Contracts** (`CreditState.Loans`). Every contract pays a fixed arrangement fee: an absolute floor plus a share.
| Kind | What it is | Limit | Price |
|---|---|---|---|
| Trade credit | Suppliers' book credit; automatic | `months × smoothed monthly purchases` | implicit cost (cash discount forgone), not under usury law |
| Bill | Discount a bill of 2–3 months at your bank; optional renewal | real-bills rule: `salesMonths × smoothed monthly sales` minus bills outstanding; bank capacity | discount at the bill rate, taken up front, + fee |
| Overdraft | A line at your bank, reviewed yearly | needs relationship ≥ N months and standing σ ≥ min; `collateralShare × (plant + stock) × status multiplier`, ≤ bank's single-borrower cap | rate on the drawn balance + yearly commission on the limit |
| Mortgage | On a works or on family land, 5–20 years, bullet | LTV × collateral value | fee (conveyancing) + monthly interest; foreclosure after M months beyond the line |
| Partner capital | Cash from kin (in-law families) or a sleeping partner | share of kin wealth / of net worth (needs standing) | deed fee + a fixed share of each month's positive operating profit until bought out |

`Firm.CreditLimit` (what `Spendable` adds to cash) = available trade credit + overdraft limits. Negative cash is charged
overdraft rate up to the overdraft limits, then the trade-credit cost. Distress and bankruptcy are unchanged (beyond the
line for `bankruptcyMonths`).

**Rates and the usury cap.** Base rate = Bank of England Bank Rate path (sourced, crisis peaks removed). Shadow rate
`r* = base + spread + panic premium`. While the cap applies to a contract (all to 1833; all but bills to 1854) the charged
rate is `min(cap, r*)` and the excess `r* − cap` becomes quantity rationing: availability `A = 1 − baseCut·severity −
rationingPerPoint·max(0, r* − cap)`. After repeal the rate rises instead and only `baseCut` applies. So 1793 and 1825 are
squeezes of quantity, 1857 and 1866 spikes of price, from one rule.

**Panics.** Monthly hazard `h = base + shock(year) + slope·max(0, utilisation − threshold)`, where shocks are external
drains (war, invasion scare, harvest, foreign crisis) in sourced crisis years and utilisation is the banking system's
lent/capacity, so a lending boom by players and AI raises the odds (counterfactuals stay open). A panic has a severity and
lasts 3–6 months. During it: availability A scales trade credit and overdraft limits (calls in lines), bill renewals are
refused with probability `severity × refusal`, sleeping partners may give notice, and each bank fails with probability
`severity × failBase × (1 + utilisation + losses/capacity)`. A failed bank's overdrafts end at once; its bills fall due and
cannot be renewed. Firm bankruptcies write off loans to the bank's losses, which raises its own failure risk.

**Determinism.** All draws use keyed streams (`Rng.ForSubsystem(seed, "credit:<what>:<tick>:<id>")`), so no stream
state is kept and adding a bank or loan never shifts another draw. Banks and loans are lists in id order; all of it is in
`CreditState` and hashed. Commands: `open_account`, `arrange_overdraft`, `discount_bill`, `take_mortgage`, `take_partner`,
`repay_loan`, `set_bill_renewal`.

**Status and land** (ADR-013) feed eligibility: σ gates overdrafts and sleeping partners and scales the overdraft limit;
land is mortgage collateral; in-law families are the kin partner pool. `StatusQuery.CreditMultiplier` and
`LandCollateral` no longer feed `Credit.Limit`.

**AI.** Every firm starts with an account at the first bank of its home town (an established house: 12 months'
relationship). AI firms arrange an overdraft each January when eligible; other contracts are for the AI-houses thread.

## Calibration targets
- Bank failures in a severe capped-rate panic ≈ 10% of banks (1825: 76 English banks, `uk_credit_crises_bank_failures_1791_1890`;
  `moment_business_failures` bank_failures_share 0.1).
- Firm bankruptcies in a crisis year ≈ 2× trend (`moment_business_failures` crisis_bankruptcies_over_trend_ratio).
- Bank Rate crisis peaks after repeal 8–10% (`uk_bank_rate_and_usury_cap_1770_1914`).
- Debt to assets of operating firms ~0.2–0.4, mostly short-term (L: Pollard 1964; Hudson 1986, to be sourced).
Values are `placeholder-phase1` except the usury dates and Bank Rate path.

## Consequences
- Early game: one small bank in most towns, overdrafts need a year's account and standing, so growth is financed by
  retained profit and suppliers. Credit widens as banks multiply; after 1826 joint-stock banks are larger.
- Without `lenders.json` the ADR-006 line is used (tests with minimal data).
- Snapshot: `WorldSnapshot.Credit` (conditions, banks, loans, the player's offers). See CONTRACT.md.

## Addendum (2026-12-14): works draw on an overdraft automatically
Cem: "let them borrow for staffing + running the factory if it's within the credit limit". With `lenders.json`
`overdraft.autoForWorks: true`, a non-AI firm with no overdraft takes the largest line its banks offer, paying the usual fee, when
its works can't pay running costs from cash and credit, or when wages take its cash below zero at month end. This matches what AI
houses do each January. The line is reviewed yearly as before, and a firm beyond its line still faces the bankruptcy countdown.
Effect (8 seeds × 30 years): AI houses unchanged (58/64 alive). In bot leagues, bankruptcies go from 2/40 to 4/40, all of them
the leverager persona, because loss-making works now run on credit until the line is used up.
