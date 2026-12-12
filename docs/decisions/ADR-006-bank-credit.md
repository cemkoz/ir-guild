# ADR-006: Bank credit (overdraft secured on plant and stock)

Status: accepted (2026-12-12). Cem: "credit should 100% be a thing." Context: playtest PR 17 found firms dying of illiquidity
(bankrupt with a median £147k net worth) because no credit existed.

## Mechanism (first slice)
- Each month end the firm's bankers set `CreditLimit = creditCollateralShare × collateral`, where collateral = plant (half build
  cost per level, as in net worth) + warehouse stock at posted local prices (half reference where no market).
- Cash may go negative down to −CreditLimit. Market purchases, conversion costs, carriage, building and expansion can all
  draw on the line (`Firm.Spendable = Cash + CreditLimit`).
- Interest: `creditInterestAnnual / 12` on the overdrawn balance at each month end, booked as `Interest` in the ledger and
  deducted from operating profit.
- Distress: the bankruptcy clock (`BankruptcyMonths`) now runs only while the firm is **beyond** its line.
- AI firms still plan on cash with a 25% buffer (conservative); bots and players may lever up.

## Values (placeholder-phase1, to be sourced by research)
- `creditInterestAnnual` 0.05: the Usury Laws capped interest at 5% (Usury Act 1714); bills under 3 months were exempted in 1833
  and the laws repealed in 1854. Country-bank overdrafts in practice ran at or near the cap.
- `creditCollateralShare` 0.5: placeholder.

## Not yet (planned)
- Bills of exchange (trade credit with a tenor, discounted at Bank Rate), partner capital (family layer), mortgages on land.
- Panics (1825, 1847, 1857, 1866): an economy-wide credit-conditions factor that cuts the collateral share and raises the rate,
  calling in lines and triggering distress for over-levered firms. The rate cap gives the 1825 squeeze its historical bite.
- Snapshot: `FirmSnapshot.CreditLimit`, `FirmSnapshot.Interest` (last month).
