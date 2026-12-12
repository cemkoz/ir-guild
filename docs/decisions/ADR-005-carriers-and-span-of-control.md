# ADR-005: Gap-sized background carriers and span of control

Status: accepted (2026-12-12). Context: playtest report PR 17 (pure trading dominated; best bots grew 160× in 50 years while AI rivals grew 5% a year).

## 1. Background carriers close direct-link gaps
Before: carriers shipped `share × margin × origin stock` per month, capped at the destination's shortfall against target stock,
priced off posted prices. On the Liverpool→Manchester canal this left a standing raw-cotton wedge.

Now (`EconomySystems.Trade`, weekly):
- Prices are read from stocks (`Markets.PriceAt`), with goods already afloat to the destination counted as landed.
- Excess margin x = (p_to − p_from − carriage − minMargin·p_from) / p_to.
- With p = p̄(T/S)^η, shipping q moves ln p_to by ≈ −ηq/S_to and ln p_from by ≈ +ηq/S_from, so the gap closes at
  q* = x·H/η with H = S_from·S_to/(S_from+S_to). Carriers ship `traderShareOfStockPerMonth` × q* per week
  (the field now means the share of the gap closed per week), limited by link capacity and half the origin stock.
- The destination target-stock cap is gone (it blocked flows into markets whose demand had grown).

Result (seed 42, 30 years, AI only): Manchester/Liverpool raw cotton 1.10–1.17 → 1.07–1.10; monthly |Δln p| p90 0.008;
0 of 31 markets flagged. A player's round trip costs ≈ 12% (spread + 3% fee each side), so standing direct-link arbitrage no
longer pays; trading profits come from shocks, trends and information.

## 2. Span of control (diminishing returns to size)
A family runs its first `familySpanOfControl` (4) establishments itself: works by id, then routes by id. Each establishment
beyond needs a hired manager or agent: `managerSalaryPerMonthFarthings` (£3/month) and an output loss at every managed
establishment of L = min(cap, lossPerSpan × (load − span)/span), where load = sites + routes + ½ per expansion level beyond the first.
Placeholders: lossPerSpan 0.03, cap 0.25. So 6 sites lose 1.5%, 12 lose 6%, 30 lose ~20%.
- Works: output reduced by L (rounded); building profit reflects it. Routes: L of each shipment goes astray.
- AI build valuation subtracts the salary and the marginal loss for a new managed site.
- Nothing new is stored: management is a pure function of state (no hasher change).
- Snapshot: `FirmSnapshot.Establishments`, `SpanOfControl`, `AgencyLossPermille`; `BuildingSnapshot.Managed`, `RouteSnapshot.Managed`.

Why this shape: Williamson/Penrose control loss is the standard account of why firm size is bounded, and it gives the family
layer its economic job. Cem's design (2026-12-12): family members with know-how, including sons-in-law married in for their
skills, will run establishments as family managers, widening the span and cutting the loss. Hired managers are the fallback.

Calibration: all `placeholder-phase1`. Playtest to re-measure runaway (target: best bot well under 100× in 50 years with
real tension) and AI rival growth.
