# ADR-024: Overseas agencies

Status: accepted (2026-12-13). Cem: "I want the distant port prices to be unimportant unless you choose to engage with them actively, ie by being a trading house, or buying a port or something like that which gives you international trade capacity. Currently both the prices and the trade route screen end up being overcluttered."

## Decision
- A firm may buy, sell or run a route at a port abroad (`City.Abroad`) only if it holds an **agency** there (`Firm.Agencies[city]`, cloned and hashed). Home towns need none. Background carriers are unaffected.
- `open_agency {firm, port}` costs `economy.agencyFeeFarthings` (£300, placeholder: the agent's engagement, passage, first commission), booked as investment. Each agency costs `agencyUpkeepPerMonthFarthings` a month (£5, placeholder: clerk, correspondence, retainer), booked with carriage as trade overhead in the firm's month-end accounts.
- `close_agency {firm, port}` stops the upkeep and ends the firm's routes to or from that port. Goods in its warehouse there stay.
- **AI trading houses.** A house's first venture to a port carries the fee in its budget test and the upkeep in its margin. The house opens the agency when it opens the route. At each trade review it lets go of agents at ports where it no longer has routes or cargo.
- **Snapshot.** `FirmSnapshot.Agencies` lists the port ids. The client hides abroad ports' prices and overseas route options unless the player holds an agency there (engine thread), and reads the fee and upkeep from `GameData.Economy`.

## Why agencies and not "buy a port"
Historically, British merchants traded abroad through correspondents and commission houses. A family firm opening a house in New York or Bombay was the step into overseas trade. Agencies give the player a cheap, explicit opt-in, and keep the opt-out screens clean. Buying port infrastructure (docks, warehouses) could later be layered on as a capacity upgrade at a port where you hold an agency.

## Open
- The merchant start could begin with one agency (e.g. New York) if playtests show overseas trade is too hidden.
- A richer agent: information lag on abroad prices for players without the telegraph (ADR-023), and an agent's skill or trustworthiness (agency loss).

## Addendum (2026-12-13): sourced costs, upkeep per port
Recalibrated to `data/history/series/uk_overseas_merchant_agency_costs_1800` (Gemini T12c):
- **Fee stays £300.** The series puts a correspondent's setup at £0-300 (central £100). At £100, AI trading houses entered overseas trade so cheaply that one house ended with 95-98% of AI wealth in 3 of 8 seeds (AiHouseTests), the pure-trade dominance the design rules out. £300 is the top of the sourced range: passage, legal costs and references for a first venture.
- **Upkeep per port.** New optional city field `agencyUpkeepPerMonthFarthings` (schema: cities) overrides the economy default (still £5). Ports: US South, New York and Hamburg £25/month (£300/yr); Bombay, Canton and Pará £41.67/month (£500/yr), the series' resident-agent costs. `Trade.Agencies.UpkeepAt(data, city)` resolves it; the month-end upkeep and AI margins use it.
- **Why a flat cost, not the 2.5-5% commission.** Historically a correspondent took 2.5% (Europe, US) or 5% (India, China, Brazil) on turnover. For a small house moving a few thousand pounds a year through one port, that is the same order as the resident-agent figure, so the flat upkeep stands in for it without adding a fee to every trade. A per-trade commission is the natural next step if playtests show the flat cost is too heavy for small traders or too light for large ones.
- Test: the Manchester/Liverpool raw-cotton loose band widened +0.25 → +0.30 (one seed-year 1788 glut at 1.32 once AI cotton imports thinned). Client: the agency dialogue should read the port's figure via `Agencies.UpkeepAt` (engine thread).
