# ADR-025: Integration frictions (depth-scaled spreads, restart cost, stock carry)

Status: accepted (2026-12-13). Owner: playtest (values), engine (shape). Follows ADR-021.

## Context
Cem's playtest (build-~30): "you just build profitable factories and they make a bunch of money … £100k+ in the first 20 years,
the game felt solved in 1790". Measured on main @ c5c7ee9 (8 seeds × 20 yrs, solo): rollout bot 18.7% median CAGR, utility bots
9–10%. Integration earned nothing: works sourcing inputs in-house had ROA 49% against 43% for spot-sourced works (1770–1814).
Buying and selling were frictionless enough that a chain was just two separately profitable works.

Coordinator design approved by Cem: (1) elastic entry above ~6% ROA, (2) spot spread s = s₀·(Q_ref/depth)^½,
(3) restart switching costs and hysteresis, (4) working capital and in-transit stock charged at the bank rate.

## Decision
All are data-gated. With the new keys at their defaults the state hash is unchanged.
1. **Depth-scaled spread.** `Markets.Spread(d,s,c,g) = min(bidAskSpreadMax, bidAskSpread · (refStock_g / target_{c,g})^spreadDepthExponent)`,
   where refStock_g is the largest home-market target stock for g. Wedge = Spread/2 + marketFeeShare, per market. Own inventory
   feeding own works pays no wedge, so the integration premium is endogenous and largest where markets are thin.
   Values: s₀ 0.03 (was a flat 0.06), exponent 0.35, cap 0.12 (0.5 and 0.20 at first, which bankrupted the AI trading house; see LOG.md). A London-depth market pays 3%, and the thinnest markets pay 8–12%.
2. **Hysteresis** (`runHysteresis`, PR 151): an auto-selling works stops below −h·(batch output value) and restarts only above +h.
   **Restart cost** (`restartCostMonthsOfWages` = 1.0): each Unprofitable → running transition pays a month's wages per level,
   booked as Wages.
3. **Stock carry** (`stockCarryShareOfBankRate` = 1.0): each month a firm pays (bank rate, or the credit rate when there is no bank)
   × share / 12 on inventory plus its own goods in transit, valued at unit value and booked as InterestThisMonth. Ships and
   warehouses therefore tie up money.
4. **Entry** (ADR-021 booms): riskPremium 0.08 → 0.01, so a boom's excess return is measured over bank rate + 1% (≈6%).
   entrantCostMultiplier 1.6 → 1.3. Run length stays at 36 months (Cem: only after 2–3 years of excess profit).
5. **AI houses clear surplus stock** (`AiSystem.ClearSurplusStock`, monthly): stock in a town beyond two months of what the
   house's own works there use and its own routes carry away is sold locally, no lower than the auto-sell floor. Before this, a closed
   works or route stranded its stock for decades: soda and machinery worth £20–60k sat in one house's warehouses while still being
   counted as net worth. Under the carry charge that stock bled the house, and AI-house survival fell from 50 to 37 of 64
   house-runs. With the fix it is 54/64, and the leading house's share falls from 60% to 52%.
   With ADR-027 (paced selling) it offers the surplus through `Logistics.Offer`; stock nothing of the house's uses is
   `Logistics.ClearDeadStock`'s. The carry charge covers goods on offer, and the per-market spread feeds `UnitBid`/`WedgeFee`.
   A works selling locally pauses while more than two months of its output waits on offer unsold. Otherwise Manchester mills
   piled up 90k units of yarn on offer, and survival was 41/64; with the pause it is 47/64. Most deaths are the two trading
   houses, which die about as often with the carry charge off.
6. **Capital refits** with sources in buildings.json and build_methods.py: iron forge £2,500 → £5,000, blast furnace
   £1,500 → £2,400, puddling k 0.57 → 0.8 (and farm £600 → £1,560, PR 151).

## Consequences
- Bots (8 seeds × 20 yrs, solo, main @ ff347ef + this): rollout 18.7% → 15.8% median CAGR (median NW 1789 £43k, best seed £131k);
  balanced utility 9.8% → 3.6%; the integrator bot, which now builds only works linked to its own, earns 9.3%.
  Naive building no longer compounds. A planned chain does.
- Works ROA 1770–1814 (sectors probe, 8 seeds × 45 yrs): spot-sourced 43% → 36%; with some own inputs 49% → 49%. The integration
  premium widens from +6 pp to +13 pp.
- Still high: early iron (forge 130–150% in 1770–99), engineering 40–50%, hardware 30–50%, and the first five years
  (all bots ~×4 by 1775, before a boom can fire under the 36-month rule).
- Town base paths (ADR-026) were refitted with `towns-calibrate --write` (worst census gap 9.7%), because more houses now survive and build.
- Price volatility is unchanged. See-saw switching falls by about 2×.
- Diffusion RMSE 0.048 → 0.062 (3 seeds). Puddling reaches 100% by 1800 (bound ≥ 0.80 in 1805), and the 1788 finery share is 0.66 against 0.50.
