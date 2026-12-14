# Spec: incumbent works on the map (for the GUI team)

Status: draft, depends on ADR-031 landing (Cem picks the variant first). Sim side only so far.

## What the player should see
- Each town's incumbent trades (the old workshops, forges, pits and hand-loom districts that supply the 1770 baseline) appear as
  non-ownable buildings on the city view, drawn in a muted "old works" style, one marker per town industry.
- Hover: trade name, output per month at capacity, share of capacity running this month, the method they use (always the
  oldest method of the type), and "losing money" when their operating margin is negative.
- In the exit variant, a marker fades as capacity leaves; at 0 it becomes a derelict plot (not buildable by itself, purely flavour).

## Snapshot fields needed (engine will add them when a variant lands)
- Per town × industry: `incumbentCapacityShare` (0–1), `incumbentRunShare` (0–1 this month), `incumbentMarginPerBatch` (farthings).

No player commands act on incumbents. They are scenery that sets prices, not a rival.
