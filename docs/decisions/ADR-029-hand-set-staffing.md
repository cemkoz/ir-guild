# ADR-029: Hand-set staffing for player works

Status: accepted (2026-12-13). Decided by Cem: "I just don't think we should have automated employment levels, you should set that by hand."

## Context
Works that sold locally switched themselves on and off at break-even. ADR-025's ±5% hysteresis halved the switching but did not
remove it. A works and the thin market it supplies form a feedback loop: running pushes its own price down, and idling lets the
price recover. Cem still saw the Newcastle forge/mine see-saw.

## Decision
- `Building.StaffPercent` (0–100, default 100) is hashed and shown in the snapshot as `BuildingSnapshot.StaffPercent`.
- A non-AI firm's works (the player, MP seats, bots) runs at its staffing **whatever the price**. Wages and capacity scale with
  staffing; output goes to stock, offers or routes as before. The price-based run rule, the unsold-offer pause and the restart cost
  on the automatic Unprofitable → running transition no longer apply to these works.
- Command `set_staffing {firm, buildingId, staffPercent}`. It is rejected for AI houses and for levels outside 0–100. Going from 0
  to above 0 costs `economy.restartCostMonthsOfWages` (1.0) of the new monthly wage bill, booked as Wages.
- At 0% the status is `Unstaffed` (client: "STOOD DOWN"). There are no wages and no output; a manager's salary is still paid.
- AI houses keep the price rule with ADR-025 hysteresis and the ADR-027 pause.
- Client: a "Staff" dropdown in the works panel (stood down / 25 / 50 / 75 / full), next to Pay.
- Playtest bots stand a locally selling works down when a month at full staff loses more than 5% of sales, and take the hands
  back on when it would earn more than 5% (`Housekeeping` 1b).

## Consequences
- The see-saw is gone by construction for the player. Running a loss-making works is now the player's choice, and so is its cost.
- Idle works don't pay wages any more unless the player keeps them staffed. Standing down and taking back on is the player's lever.
