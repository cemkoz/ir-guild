# ADR-008: International trade (a light layer)

Status: accepted (2026-12-12). Cem: "players should be able to specialise in being merchants to deal with international
markets. It shouldn't be nearly as fleshed out as Britain, but you should be able to make some trades with foreign markets
in America, Europe, India, China."

## Mechanism
- **Foreign ports are cities with `abroad: true`** and a `region` (America, Europe, India, China): `us_south` (cotton South),
  `new_york`, `hamburg`, `bombay`, `canton`. They have markets, local endowments and a few background industries, but no
  plots: players cannot build there and AI firms don't plan routes to them (`AiSystem.Evaluate` skips abroad destinations).
  `marketDepthMultiplier` (20) makes them deep, so a single British merchant moves them little.
- **Supply and demand trends are city-scoped.** `goods.trends[].cities` limits a trend to listed cities (default: all).
  `SupplyTrend`/`DemandTrend` are now per city·good (`s.Ix(c, g)`), with `TrendLevel` hashed. The cotton gin trend runs only in
  `us_south`; coal, ironstone, mechanised spinning and power weaving trends only in Britain. Raw cotton now enters Britain only by
  sea: the Liverpool raw-cotton endowment, the `import_house` building and its recipe are removed.
- **Ocean links** (`ocean`, `ocean_steam` modes) have eras like inland links (ADR-007) plus two fields:
  - `privateTrade` (default true): false closes the link to firms' routes (a chartered monopoly). London–Bombay is closed until
    1814 (Charter Act 1813), London–Canton and Bombay–Canton until 1834 (Charter Act 1833). Background carriers still trade,
    standing in for the Company. A route over a closed link ships nothing and shows `ClosedBecause` (the era's note).
  - `lossRate`: chance per voyage that a cargo is lost (wreck, capture, blockade). Wars raise it: 1776–83 and 1812–15 on the
    Atlantic, 1806–14 Continental System on London–Hamburg, 1861–65 Union blockade of the South (loss 0.3, capacity 800 t/month).
- **Loss draw**: `Transport.DrawLoss` uses its own RNG stream per (tick, firm, from, to, good), so adding cargoes never shifts
  another stream. A lost shipment (`Shipment.Lost`) still occupies the voyage and is never delivered.
- **Insurance**: `CreateRouteCommand(..., Insured: true)`. Premium = loss rate × `insuranceLoading` (1.3) × cargo value at the
  origin price, paid on departure; a lost insured cargo pays its insured value on the arrival date. Net premiums less claims are
  booked as `Insurance` in the ledger and deducted from operating profit.
- **Carriers price in risk**: the background carriers' minimum margin includes the link's loss rate.

## Controller fix found while calibrating
The PI carrier controller (ADR-007) sized its step by the harmonic mean of origin and destination stocks. A stocked-out
destination (price on the ceiling) drove the gain to ~0, so Manchester sat at zero raw cotton for years while Liverpool held
20m lb. The destination stock in that formula is now floored at a tenth of its reference stock. Effect (seed 42, 100 years):
flagged markets 11 → 1, and the Cotton Famine now shows (below).

## Calibration (seed 42, 100 years; all values placeholder-phase0)
- Monthly |Δlog p|: median 0.002, p90 0.022, 0.6% of market-months above 10%. 1 of 66 markets flagged (Newcastle pithead coal
  drifts down: known, ADR-007 follow-up).
- Raw cotton at Liverpool (farthings/lb): 56 (1775), 95 (1805), 33 (1835), 25 (1858); Cotton Famine 39, 52, 35, 70 (1861–64),
  then 24 (1866). Historical: roughly ×3–4 at the 1863–64 peak; ours ×2–2.8.
- Cloth in Manchester: 56 (1790) → 30 (1858–68); yarn 173 → 81–118. Historical falls were larger; trends to be sourced (Gemini T9/T3a).
- Overseas cloth runs 1.0–1.5× Manchester (carriage + risk + margin).
- Trends: `mechanised_spinning` 0.06/yr and `power_weaving` 0.055/yr in Britain (lower values starved the yarn market). Added a
  1850 era to Liverpool–Manchester (capacity 120k t/month, placeholder).

## Not yet
- Bills of exchange and freight/insurance markets as tradeable objects; consular information; tariffs (Corn Laws, Navigation
  Acts as explicit duties); exogenous foreign price trends beyond the cotton gin; Hamburg yarn (rises steadily: no yarn supply
  reaches it); colonial produce (sugar, tea) as goods.
- Pure trade must not dominate: playtest should check trader-only CAGR with the new ports.
