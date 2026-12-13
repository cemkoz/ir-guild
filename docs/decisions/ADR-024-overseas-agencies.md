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

## Addendum (2026-12-13): the agent's commission
Source: `data/history/series/uk_overseas_merchant_agency_costs_1800` (Gemini T12c). British houses traded abroad through correspondents who took a commission on turnover: 2.5% at Hamburg and New York (US factors likewise), 5% at the Bombay and Canton agency houses and the Brazilian ports. A resident agent cost £300-500 a year.
- **Commission, not flat upkeep.** New optional city field `agencyCommission` (schema: cities; 0.025 for US South, New York, Hamburg; 0.05 for Bombay, Canton, Pará). `Trade.Agencies.Commission` charges it in cash on every firm purchase (`Markets.Buy`) and sale (`Markets.Sell`, paced sales in `Logistics.Fill`) at that port, booked with carriage as trade overhead. AI `TradeMargin` deducts it on both legs. Del credere (a further 2.5% to guarantee the buyer) is not charged: the game has no buyer default.
- **Why not the resident agent's £300-500/yr.** As a flat monthly upkeep it bankrupted small AI overseas houses (AI survival over 24 seeds fell from 0.70 to 0.65; AiHouseTests guards 2/3). A commission scales with the business, as it did historically. With it, AI survival is 132/192 vs 128/192 without, the leading house's share 0.59 vs 0.58, and AI agency use is unchanged.
- **Fee stays £300, upkeep £5.** The series puts a correspondent's setup at £0-300 (central £100), but at £100 AI survival fell to 121/192: cheap entry draws marginal houses abroad. £300 is the top of the sourced range (passage, legal costs, references for a first venture).
- `SellNow`'s dealer discount now subtracts from cash rather than resetting it, so the commission survives an instant sale.
- Client: the agency dialogue should show the port's commission (`City.AgencyCommission`) next to the fee and upkeep (engine thread).
