# ADR-023: News lags and the telegraph

Status: accepted (2026-12-13, technology thread; coordinator relayed Cem's standing go-ahead).

## Problem
Background carriers arbitraged on the far market's current stock. They saw New York or Canton instantly in 1780, so the telegraph and the submarine cables, among the period's biggest market-integration shocks, had nothing to change.

## Decision
- **News lag.** Carriers judge the far end of a link by its stock as it was `NewsLagWeeks` ago:
  - Overland (road, canal, rail): 0 weeks, because the post outruns the freight.
  - By sea (coastal and ocean, sail or steam): the era's passage, `lagDays / 7`, because news came with the ships.
  - After a link's `telegraphYear` (new optional field in `links.json`): 0.
  - Their own goods afloat still count as landed. Shipments that have landed since the news left are missed, so a glut or famine is answered late and overshoots.
- **State.** `WorldState.StockHistory` is a ring of 24 weekly stock vectors written at the start of `Trade`, with a counter `NewsWeek`. Both are cloned and hashed. There are no RNG draws.
- **Snapshot.** `LinkSnapshot.NewsLagDays` and `TelegraphYear` (additive). Player commands still trade at current prices, and the client shows current prices.
- **Telegraph dates (placeholders, literature recall):**
  - Domestic trunk lines: 1847, and about 1850 for Newcastle and Sheffield (Electric Telegraph Co.).
  - North Sea to Hamburg: 1853.
  - Atlantic cable: 1866 (US South, New York).
  - Bombay: 1870.
  - China: 1871.
  - Pará: 1874.

## Effect (seeds 1–3, telegraph vs instant news)
- **Newcastle–London coal:** 2-week news lag before 1850. Gap sd before 1846 is 0.050, against 0.028 with instant news. London coal price volatility is 15.6% a year against 2.5%. After 1850 the two runs are the same.
- **Liverpool–US South cotton:** gap and volatility differ little. Harvest shocks dominate, and the 1866 cable coincides with steam.
- **Grain via Hamburg:** no change.
- **Domestic overland trade:** unchanged by construction.

This is the Garbade–Silber pattern in miniature. Most of the integration comes from steam; what the cable adds is a narrower dispersion of the gap.

## Open
- Players see every price instantly. "Information as an asset" (stale abroad prices for players without an agent, the telegraph as a subscription) would hide prices in the client using `NewsLagDays`; that needs a contract decision.
- Telegraph dates are fixed, not projects.
