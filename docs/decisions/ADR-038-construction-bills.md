# ADR-038: Construction bills (works paid for partly in goods)

Status: proposed (2026-12-14), shipped **off** (`economy.constructionBill.enabled = false`).
Ask: goods-catalogue waves 1–2 (Cem, 2026-12-14 "massively broaden the goods"), construction bills listed with class demand.

## Mechanism
A works' capital cost C (build, expansion, re-equip) is no longer all cash. Each listed good g takes share σ_g of C:

- q_g = σ_g·C / p̄_g units are bought at the town's market at the ask (∫p dS plus the wedge), removing stock and counting as offtake.
- What the market can't supply (no market, good not yet introduced, or beyond `maxShareOfStock` of its stock) comes in at
  p̄_g·(1 + `shortfallPremium`).
- The rest, (1 − Σσ)·C, is cash (labour, land, fees).

So bill(C) = (1 − Σσ)·C + Σ_g [Ask_g(q_g^market) + (1+π)·p̄_g·q_g^short]. At base prices in deep markets bill ≈ C; a glut in
machinery or bar iron makes building cheaper, and building draws the glut down. `ConstructionBills.Quote` is used for the
affordability check; `Charge` pays it. Boom entrants and free start works are not billed.

Placeholder shares: machinery 0.15, bar_iron 0.05, hardware 0.03, coal 0.02 (Σ 0.25), premium 0.25, max 50% of stock.
Bricks and timber join when goods wave 1 lands (they do not exist yet).

## Gate (8 seeds; scorecard 8 × 131 y; houses probe 8 × 80 y; prices 2 × 141 y)

| | off (main) | on |
|---|---|---|
| Scorecard J | 69.8k | 40.1k |
| J excluding colliery-output moment | 13.3k | 15.6k |
| Price flags (seed 1 / 2) | 26 / 18 of 240 | 19 / 18 |
| AI houses alive (5 lineups) | 157/160 | 154/160 |
| League bots alive | 32/40 | 38/40 |
| Bar iron price / base, 1860 · 1910 | 0.33 · 0.47 | 0.32 · 0.48 |
| Machinery price / base, 1860 · 1910 | 0.63 · 0.83 | 0.62 · 0.88 |

The J drop is the colliery-size moment (few pits, noisy); without it the switch is neutral within 8-seed noise.

## Finding: firms' investment is too small to move capital-goods markets
Hands-off, all AI houses together add ~£1–2.7k of plant a year (houses probe, plant_gbp). A 25% bill is ~£0.7k of goods a year,
i.e. a few tons of bar iron against 100–580k t a year of game output (1830–1860). The bar iron, steel and machinery gluts come
from background makers whose output follows supply trends with no matching investment demand. Historically British gross
fixed capital formation was ~£20m a year around 1800 and ~£60m in the 1850s (Feinstein; recall, to be checked), with railways
taking a large share of iron after 1835. At UK/6 game scale that is millions a year, against thousands from firms.

So construction bills are the right player-facing rule (capital costs follow capital-goods prices; wave 1's bricks and timber
plug in here), but the glut fix needs **background capital formation**: a monthly demand for capital goods in each town,
proportional to an investment rate × the town's output (plus a railway-building term 1830–1875), calibrated so hands-off
prices of bar iron, machinery and steel stay near history.

## Consequences
- New optional data block; contract unchanged (costs in snapshots stay headline C; the bill differs by a few percent).
- Hash unchanged with the switch off (all paths return C when `ConstructionBill` is null).
