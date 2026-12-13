# Staffing control (ADR-029): client spec

Sim side merged: player works no longer switch themselves on and off. The player sets staffing by hand.

**Data**
- `BuildingSnapshot.StaffPercent` (int 0–100, default 100).
- `BuildingSnapshot.Status` gains `"Unstaffed"` (staff 0).
- The existing statuses `Working`, `NoInputs`, `NoCash` stay. `Unprofitable` now occurs only on AI-house works.
- `CapacityPerMonth` is full-staff capacity. Output in use is about capacity × staff/100.

**Command**
- `new SetStaffingCommand(tick, me, buildingId, staffPercent)`, JSON `set_staffing {firm, buildingId, staffPercent}`.
- 0–100; rejected for AI houses.
- Going from 0 to above 0 charges a month of the new wage bill. The confirmation or tooltip should say so.

**Control** (works panel, next to Pay; same OptionButton style)
- Label "Staff". Options: stood down (0) · 25% of hands · 50% · 75% · full complement (100).
- Hint: "wages and output scale with it; taking hands back on costs a month's wages".
- Status tag for `Unstaffed`: "STOOD DOWN", soft ink. Ledger/status text: "stood down".
- Show only on the player's own works.
- Optional: a staffing column in the works list, and a "Stand down" quick action where the panel used to suggest fixes for an
  unprofitable works. When margin at full staff is negative (sales < inputs + wages + running at local prices), say so in the
  row ("loses £X a month at full staff") so the player knows when to stand it down.
