# ADR-022: Canals and railways as projects

Status: accepted (2026-12-13, technology thread). Cem: endogenous transport goes ahead. Lines are projects that need a private Act and subscribed capital, and players can build, hasten or block them. Subscriptions run through partner and credit cash, with no share market. The stock market (railway mania) is parked.

## Problem
Link eras in `links.json` opened on fixed dates (canal 1777, rail 1830, ...). Transport, the biggest productivity shock of the period, was the one technology a family could not touch.

## Decision
- `data/game/lines.json` lists **projects**. Each project names the link eras it opens. It also has capital (historical cost / 6, game scale), build months, `availableYear` (the technology exists), `promoteYear` (the background hazard centre) and an Act fee. A project already `underway` in 1770 (Act passed) is being built at the start.
- **Gating.** An era that names a project opens when that project opens, early or late, regardless of its date. A later era of the same mode on the link is gated by the project that brought the mode (e.g. rail widening on London–Birmingham waits for the L&B), but it still keeps its date. Eras with no project are dated as before. Without `lines.json` nothing changes.
- **Stages.** Each project moves through `Unpromoted → Bill → Building → Open`.
  - Promotion: a family can promote with `promote_line` (pays the Act fee as political spend, which becomes its first effort for the bill). Otherwise outside investors promote it. They take one RNG draw per project per January (stream `lines:<id>`), with hazard σ(slope·(year − promoteYear) + w·(u − ½)), where u is last year's tonnage over capacity on the project's links.
  - Parliament: the bill is a private `ActState` with `Line = project` (ADR-011). Families lobby for or against it on its `ActId`; blocking is the same `LobbyCommand`. Passing authorises it: it is built over `buildMonths`, then opens. A lapsed bill returns the project to Unpromoted and refunds subscriptions.
- **Capital.** Families `subscribe_line` while the project is at Bill or Building, up to the capital not yet taken. Outside investors take the rest, so a line never waits on families' money. Subscriptions count at par in collateral, so they show in net worth, credit and dynasty wealth.
- **Dividends.** Net revenue = `tollShareOfCarriage` × `otherRevenueFactor` × tonnes × the mean of the bulk and merchandise rates, accrued weekly on the links where the project is the working line. It is paid monthly pro rata to `CapitalNow`. Later gated eras add capacity, and are paid for by new outside capital in proportion: `CapitalNow = capital × Σcap_now / Σcap_own`. So early subscribers are diluted rather than earning 400% on a line that has quadrupled.
- **Snapshot and commands.** Snapshot: `WorldSnapshot.Lines` (`LineSnapshot`). Commands: `promote_line`, `subscribe_line`. CLI: `--lines FILE.csv` writes a per-year stage, opening year, revenue and capital per project.

## Calibration (placeholders; hands-off, 6 seeds)
| project | historical | opened (seeds 1-6) |
|---|---|---|
| Trent & Mersey, Oxford (underway) | 1777, 1790 | exact |
| Grand Junction Canal | 1805 | 1803–1807 |
| Liverpool & Manchester | 1830 | 1829–1831 |
| Grand Junction Rly | 1837 | 1835–1839 |
| London & Birmingham | 1838 | 1830–1839 (median 1838) |
| Birmingham–Sheffield | 1840 | 1837–1844 |
| Newcastle–Sheffield | 1844 | 1843–1846 |
| Woodhead | 1845 | 1841–1846 |

Parameters: slope 1.0/yr, utilisation weight 1, toll share 0.5, `otherRevenueFactor` 1. Railway returns on `CapitalNow`, 1850–1900, have a median of about 8% and a range of 2–25%, against historical dividends of about 4–10% (MS&L near zero, L&NWR about 7–10%). Canals before the railways earn 15–90%, which is in line with the famous Trent & Mersey and Oxford dividends.

## Consequences and open seams
- Hands-off openings are now stochastic (about ±2 years), which shifts every downstream path. Tests that pinned a date now wait for the project.
- Dividends are paid to cash but are not yet a ledger row (Ledger is contract; the engine thread can add one). AI houses subscribe (addendum) but do not promote. There is no UI yet (engine thread).
- Not modelled: competing lines on one link, a share market or railway mania (parked by Cem), the telegraph, and turnpikes as projects.

## Addendum: AI houses subscribe (2026-12-13)
At each review (`AiSystem.InvestInLines`, after the plant choice), a house puts up to half its spare cash into lines that are at Bill or Building stage. Spare cash means cash beyond `Reserve`; a house never borrows for this.
- **When it subscribes:** the expected return must clear half the house's plant hurdle. The expected return is what open lines of the same kind earn now on `CapitalNow`. Before any line of that kind is open, it uses half of what the other kind earns.
- **Caps:** holdings may reach a quarter of the house's assets, and a fifth of any one line. Holdings are at par and already counted in `Assets` through collateral, so a house can borrow for plant against them.
- **RNG:** no draws.
- **Hands-off result (seeds 1, 2, 3, 42):** houses hold 0–38% of a line's capital. L&M holdings are 20–38% (Liverpool and Manchester merchants), Oxford and GJ canals 5–24%, and the L&B about 0. Houses do not promote lines.

## Addendum (2026-12-13): sourced capital and returns
- Capital, Act and opening years now come from `data/history/series/uk_named_canal_and_railway_lines_1766_1845` (UK/6): T&M £334k, Oxford £330k, GJC £1.95M, L&M £820k, GJR £1.5M, L&B £5.0M, Birmingham–Derby–Sheffield £4.05M (B&DJR + North Midland), Woodhead £1.75M. York & NM–Newcastle stays at £3M (the series has only the York & NM's £670k, one part of the through route).
- `tollShareOfCarriage` 0.5 → 0.25, and `otherRevenueFactor` GJR 0.3, L&B 0.4 (tuned: with no parallel competing trunk lines these two stay saturated and earn monopoly rents). Target: `uk_infrastructure_returns_and_costs_1790_1914`, railway net receipts 3.4-4.4% of paid-up capital (1855-1914), canal weighted dividends ~6% (1811-25), top trunk canals far higher.
- Result, 6 seeds, 1850-1899 mean net return per line (median across seeds): L&M 3.6%, GJR 6.9%, L&B 6.2%, Birmingham–Sheffield 4.1%, Newcastle 2.5%, Woodhead 3.4%; capital-weighted ≈ 4.6%, unweighted median 3.9%. Canals 1790-1835: T&M 19.8%, Oxford 3.3%, GJC 5.5%. Openings unchanged (within ±2 years, except one seed's L&B in 1830).
