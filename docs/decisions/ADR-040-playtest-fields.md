# ADR-040: Fields from the 1770–1800 Shuttleworth playtest (flows, order tries, quotes, family outlook, sites)

Status: accepted (2026-12-14). Asked for by the client owner (ChatGPT/Codex) after the Shuttleworth playtest on sim 10e6c2b,
relayed by Cem. Additive to the contract except for the hash and one accounting line (expert salaries).

## Problem
The playtest could not tell where a works' output went (works −£697 vs firm +£226 in December 1790, reconciled only in aggregate by
the ADR-034 bridge), why a standing order sat idle, what a buy cap or paced sale would actually cost or earn, who succeeds the head,
who leaves in January and who is learning, and where a steam mule mill may stand.

## Decision
1. **Flow book.** Non-AI firms keep, per warehouse slot (city × good), this month's and last month's units made, lost, bought, arrived,
   used (and of that, own supply), sold, dispatched (and of that, lost by an agent), plus revenue and cost and the opening holding.
   Hooks sit where inventory moves (Markets.Buy/Sell, fills, production, Ship, arrivals), so Closing = Opening + in − out exactly.
   It stays at firm × town × good: pooled sales are never attributed to one works. AI houses keep none (cost).
2. **Works memos.** Account lines 8–13: restart and expert pay (inside Wages), write-down and lost output value (already off Sales),
   output units made and lost. A hired expert's salary now reduces his works' ProfitLastMonth (it was in the account but not the
   profit); experts serve non-AI houses only, so AI behaviour is unchanged. AI restart costs stay out of profit (Cem, 2026-12-14),
   shown as NotInProfit.
3. **Order tries.** Each Send order records its last weekly try (requested, sent, bought at origin, agent loss, the free-stock,
   carrier-space and cash limits, the first limit that cut it) and its last arrival; shipments carry their route id. Warehouse orders
   record a blocker and what they asked for. "untried" (no pass yet) and "idle" (tried, asked for nothing) are distinct from "failed".
4. **Quotes** (pure functions): buy within a mid-price cap, paced sale (absorption, pro-rata share, weeks to clear), delivered cost
   of a Send order, site eligibility (plot kinds, free/upcoming plots, blockers in Build's order), retrofit estimates at the works'
   own town prices and wages beside the national figure AI uses.
5. **Family outlook.** Succession line (the same ranking Succession uses, now shared), heir, January departures as the January step
   would decide them, learners and their best teacher, and last January's practice / teaching / decay per member of non-AI families.
6. Death notices name the trades whose know-how died with the person, and say nothing of know-how when none was lost.

## Addendum (Cem, 2026-12-14: "Merge both fixes")
- The honest-books write-down counts delivered output only (lost output was written off twice), and a woman heading the firm
  practises its trade like any head. AI-only 16 seeds × 40y: AI net worth −15% ± 6% (write-down −8% ± 7%, woman head −7% ± 3%).

## Later decisions (Cem, 2026-12-14: "go ahead with both")
- Steam spinning mills may use town and wharf plots as well as riverside: plot kinds per method, ADR-041.
- Order price limits keep comparing with the mid; the client labels them "market price ≤ / ≥" (spec `playtest-fields.md`).

## Effect
- 16 seeds × 40 years AI-only: every firm's net worth and works identical to main; only the state hash differs (new hashed fields).
- Tests: `PlaytestFieldsTests` (12).
