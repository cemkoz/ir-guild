# ADR-015: Specialised AI houses and the AI-house count

**Status:** accepted (2026-12-13). **Owner:** AI houses thread. Supersedes the generic Phase 1 rival AI in `AiSystem`.

## Context
Four identical greedy rivals (15% hurdle, build anything, sell at home) gave a world where one firm (the Liverpool trader in
the engine's WIP) held 96% of AI wealth by 1870 while the manufacturers churned (built, then sold at 50% refund) and withered.
Cem asked for houses with distinct strategies, and for the number of rivals to be a setup choice in single player and multiplayer.

## Decision
1. **A pool of eight houses** in `data/game/scenario.json` `aiFirms`, each a mechanism, not a script:
   `focus` (building types it may build; empty = generalist), `trader` (no works, buy-and-sell ventures only), `maxRoutes`,
   `maxOverseas`, `insure` (overseas cargoes), `minAnnualReturn` (own hurdle), `tradeGoods` (`any` or `focus` = inputs and
   outputs of its focus works). Pool order: Halden (Manchester cotton), Corvell (Birmingham iron), Marrick (Sheffield cutlery),
   Tavener & Lowe (Liverpool traders), Ashworth Estates (Tyneside gentry: farms, coal, ore; 12% hurdle; puts 50% of surplus into
   land via the new `aiFamilies[].landShareOfSurplus`), Pemberton, Lacey & Co. (London overseas merchants, insured),
   Garside Brothers (Manchester fustian weavers), Ellerby & Pollard (London projectors, generalist).
2. **Count:** `Simulation(..., aiHouses: int?)` seats the first N of the pool (0..8); null = `scenario.defaultAiHouses` (4).
   The firms are created in id order as before, so the firm list (hashed) is a pure function of the setup. `Simulation.AiHouses`
   exposes it; `Clone()` keeps it. Saves record it (`SaveGame.File.AiHouses`, null = default).
3. **Multiplayer:** the host picks the count in the lobby; `NetMessage.AiHouses` rides on `start` and `resume`, and every peer
   passes it to `LockstepPeer.CreateSimulation`. Protocol 5.
4. **AI discipline** (all houses): close works on their own smoothed accounts (`ProfitTrend < 0` and last month < 0, age ≥ 24 months)
   instead of as-if-new evaluation (which counted a works' own output against it); a house overdrawn and losing money sells its
   weakest works (profit per pound invested) at each review; expansions keep back three months' wages; ventures price the
   agent's salary and agency loss beyond the family's span (ADR-005), the premium or expected loss at sea (ADR-008), and may take at
   most 1/40 of either market's stock a month; capital is spread over the ventures still open.

## Consequences
- 12 seeds × 100 years (`irguild-playtest houses`, report `playtest/reports/2026-12-13-ai-houses.md`): with a six-bot league the best
  house ends near the bot median; survival ≥ 10/12 for most houses. Hands-off worlds are still dominated by whichever sector the
  economy's calibration favours (coal after #81): an economy question, not an AI one.
- Building P&L is value added at local prices before the works' own sales move them; for price-making producers it overstates profit.
  The AI therefore retrenches on the firm's books. Flagged to the engine owner.
- Old saves (no `AiHouses`) load with the default 4; their replay hash differs anyway because the AI changed.

## Addendum (2026-12-13): difficulty, home towns, vintages
- **Rival skill** (`scenario.aiDifficulties`, default `normal`; `Simulation(..., aiDifficulty)`, `sim.AiDifficultyId`, saves,
  `NetMessage.AiDifficulty`, protocol 6). Levers are skill and caution only: review period (12/4/1 months), trade-review period,
  hurdle (+10/+3/−5 pp), choice spread (picks among its top 6/3/1 projects), venture lot cap (1/100, 1/60, 1/25 of stock),
  share of its venture allowance (0.4/0.6/1.0), opening capital (0.5/0.8/1.0 of the scenario figure, never above it), share of
  the credit line it will spend (0/0/0.25). No level changes prices, costs, fees or what a house can see. Hashed in `WorldState.AiDifficulty`.
- **Home towns** (`aiFirms[].towns`): manufacturers build only where they live (Corvell in Birmingham, Marrick in Sheffield,
  Halden and Garside in Manchester, Ashworth on Tyneside). Before this the Birmingham ironmasters ran the Newcastle–London coal trade.
- **Vintages (ADR-012):** a new works uses `Technology.BestNew`; upgrades use the works' own method; re-equipping is an option
  judged on `RetrofitGain`. Inputs are bought where cheapest delivered: another British town via a standing supply route
  (a cotton master buys at Liverpool), stopped when the warehouse holds over two months' worth.
- **Audit for unfair advantages** (Cem: "the AIs are way better than me"): no hidden information (houses read the same stocks and
  quotes the player sees), no free or instant actions the player lacks, same fees, wages, span-of-control and insurance. The real
  gaps were (a) opening capital: houses started with £3,000–5,000 against the merchant's £2,500 (now 0.5–1.0× by difficulty), and
  (b) diligence: houses review every option every quarter (trade monthly), which no new player does. Difficulty now scales (b).

## Addendum (2026-12-13): houses borrow (ADR-014)
- **Temperament** (`aiFirms[].leverage`, `funding`): the most debt (bills, mortgages, partners' capital, overdrawn cash) a house
  carries as a share of assets (plant, stock, land, cash), and the contracts it uses in order. Halden 0.25 bills→mortgage→kin;
  Corvell 0.3 mortgage→kin→bill; Marrick 0.2 kin first; Tavener 0.4 and Pemberton 0.5 bills→sleeping partner; Ashworth 0.3 on its
  land. Values are `placeholder-phase1`.
- **When:** only for the project a review has chosen, for the part its own cash (less the wage reserve) doesn't cover, and never
  while the firm's books show a loss. Traders raise a venture's working capital the same way. Every contract goes through the
  lender's offer (`BillOffer`, `MortgageOffer`, `PartnerOffer`), so eligibility, single-borrower caps, panic rationing and the usury
  cap apply exactly as to the player. Bills are rolled only while spare cash doesn't cover them; surplus cash buys out sleeping
  partners, then mortgages, then kin, once a year.
- **Skill** (`aiDifficulties[].leverageScale`, `panicCaution`, `matchMaturity`): stress = 1 in a panic, else banks' utilisation
  past the panic threshold (both shown in the Loans tab). A house with caution c borrows to `leverage × scale × (1 − c·stress)`,
  holds `1 + 2c·stress` times its wage reserve, and signs no bills when `c·stress ≥ 0.5`. Easy 0.6/0/no, Normal 1/0.5/yes,
  Hard 1/1/yes. Matching maturities funds plant with mortgages and partners before bills.
- **Finding:** with today's economy the houses are cash-rich from about 1800 (idle cash, few projects above the hurdle), so they borrow
  only while young and growing: mean house debt/assets 0.04 in 1770–99, ≈0.01 after (8 seeds, Normal). Panics therefore rarely ruin
  a house after 1800. Historically firms ran 0.2–0.4. Closing the gap needs an outlet for surplus cash (partners' drawings into land
  or the funds), which Cem parked; see the AI-houses thread.

## Addendum (2026-12-13): stalled houses (Cem: "one AI house does well and the others crater")
Diagnosis (seed 42, current main, Normal): returns differ by trade at 1770 prices. Spinning earns ~60–70%/yr on a £1,500 mill,
engineering/coal/ironstone ~20%, cutlery, hardware and furnaces lose money, and pure domestic arbitrage clears no margin at all
after the thin-market spread, carriage and risk. So the cotton house compounds while the cutlers, ironmasters and merchant stall,
and household drawings slowly bleed the idle ones. Two AI faults made it worse:
- **Unfunded choices.** Plans counted leverage headroom the banks would not actually lend (no account history, no sales for bills),
  so a house kept choosing a project it could not pay for and built nothing. Now it asks the bankers once for its chosen project
  and otherwise takes the best project its cash (plus what was raised) covers.
- **No way out of a dead trade.** A house that has built nothing for 24 months (a merchant with no venture) now considers every
  trade in its own towns, judged at the output its family's know-how would actually give (`FamilyKnowHow`, the ADR-013 factor),
  so an unfamiliar trade must clear the hurdle on reduced output.
Probe (`houses 8 30`, Normal, hands-off): idle houses per seed 1775 1.0 → 0.1; leading house's share of house wealth in 1799
0.71 → 0.54 (mean); house bankruptcies 15 → 12 over 40 lineup-seeds. The early lead (~0.75 in 1775) remains: the first spinning
mills earn what Arkwright's did. Economy-side causes (sector return spread; arbitrage killed by the spread) are flagged to playtest.
`AiSystem.Trace` is a diagnostics hook (never set in play) that prints each candidate a review considers.

## Amendment (2026-12-14): trading houses are not rivals
Cem: the trading house should be a neutral market entity, not one of the player's rivals. Tavener & Lowe (Liverpool) and Pemberton, Lacey & Co. (London overseas merchants) are removed from
`scenario.json` and from `dynasty.json`'s AI families. Cem: "rivals should only be industrialists like you". That leaves 6 houses, and the default 4 are now Halden, Corvell,
Marrick and Ashworth. Neutral trade between towns is the background carriers' job (ADR-021, `carriersPayWedge`). They
cross one link at a time, so gaps two links apart are left to firms. The concentration moment (top house's share of
AI wealth) now ranks producing houses only. The `trader` flag and its code stay, so a later neutral or scenario trader can
use them.
