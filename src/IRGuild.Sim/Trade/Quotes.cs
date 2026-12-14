using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.Systems;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Trade;

/// <summary>
/// Read-only planning quotes for clients (ADR-040). None of these change state; all are pure functions of (data, state).
/// Prices are farthings a unit, totals farthings, quantities units, times days (ticks).
///
/// Price terms used everywhere:
/// - Mid: the quoted market price (<c>MarketSnapshot.Price</c>), the price curve at the stock the market reads.
/// - Ask: what one more unit costs a buyer now, all-in: mid plus half the bid-ask spread plus the broker's fee.
/// - Bid: what one more unit earns a seller now: mid less the same wedge. Paced fills earn the bid.
/// Price limits on orders (buy caps, sell floors) are compared with the MID price the trade moves the market to, not with the ask
/// or bid: a buy cap of £x stops when the mid would pass £x, so each unit's all-in cost can be up to the wedge above the cap.
/// </summary>
public static class Quotes
{
    /// <summary>
    /// What buying up to qty here now would do, and how far a mid-price cap lets it go (0 = no cap). AllInAtCap is the ask when
    /// the mid stands at the cap: the dearest a unit bought under that cap costs.
    /// </summary>
    public static BuyQuote Buy(GameData data, WorldState s, int city, int good, long qty, long cap)
    {
        int ix = s.Ix(city, good);
        if (!data.Cities[city].HasMarket[good]) return new BuyQuote(0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
        long mid = s.PriceFarthings[ix];
        Fixed w = Markets.Wedge(data, s, city, good);
        long ask = Markets.BuyCost(data, s, city, good, Math2.MinLong(1, s.Stock[ix]));
        long want = Math2.MinLong(Math2.MaxLong(0, qty), s.Stock[ix]);
        long within = cap > 0 ? Markets.BuyableBelow(data, s, city, good, want, cap) : want;
        long cost = within > 0 ? Markets.BuyCost(data, s, city, good, within) : 0;
        long seen = Markets.Seen(data, s, ix);
        long midAfter = Markets.PriceAt(data, s, city, good, seen - within);
        long allInAtCap = cap > 0 ? cap + w.MulRound(cap) : 0;
        return new BuyQuote(mid, ask, Markets.UnitBid(data, s, city, good), s.Stock[ix], within, cost, within > 0 ? cost / within : 0, midAfter,
            allInAtCap, w.MulRound(1000));
    }

    /// <summary>
    /// Paced sale (ADR-027) of qty more units on offer here at a floor (0 = the order's default, 70% of today's price; −1 = any price).
    /// Assumes the market's absorption and everyone else's offers stand as they are now and the bid stays at today's: an
    /// estimate, not a promise. WeeksToClear = −1 when nothing would sell (floor not met or no offtake).
    /// </summary>
    public static PacedSaleQuote PacedSale(GameData data, WorldState s, Firm f, int city, int good, long qty, long floor)
    {
        int ix = s.Ix(city, good);
        if (!data.Cities[city].HasMarket[good]) return new PacedSaleQuote(0, 0, 0, false, 0, 0, 0, 0, 0, -1, 0, 0);
        long mid = s.PriceFarthings[ix];
        long bid = Markets.UnitBid(data, s, city, good);
        long fl = floor < 0 ? 0 : floor == 0 ? Markets.AutoSellFloor.MulRound(mid) : floor;
        bool met = fl <= 0 || bid >= fl;
        long absorb = data.Economy.AbsorptionShare.MulRound(Logistics.AbsorptionBase(s, ix, s.OfftakeLastWeek[ix]));
        long mine = Math2.SatAdd(f.OnOffer[ix], Math2.MaxLong(0, qty));
        long others = 0;
        foreach (var o in s.Firms)
            if (o.Index != f.Index && !o.Bankrupt && o.OnOffer[ix] > 0 && (o.OfferFloor[ix] <= 0 || bid >= o.OfferFloor[ix])) others = Math2.SatAdd(others, o.OnOffer[ix]);
        long eligible = met ? Math2.SatAdd(mine, others) : others;
        long share = !met || eligible <= 0 || mine <= 0 ? 0 : (long)((Int128)Math2.MinLong(absorb, eligible) * mine / eligible);
        long weeks = share <= 0 ? -1 : (mine + share - 1) / share;
        long sellNow = Markets.SaleRevenue(data, s, city, good, Math2.MaxLong(0, qty));
        sellNow -= data.Economy.DealerDiscount.MulRound(sellNow);
        return new PacedSaleQuote(mid, bid, fl, met, absorb, others, f.OnOffer[ix], mine, share, weeks, share * bid, sellNow);
    }

    /// <summary>
    /// Cost of landing qty units of a good from one town at another now, as a Send order would (ADR-007/008/027): buying the shortfall
    /// over the firm's free stock at origin when buyAtOrigin (within a mid-price cap, 0 = none), carriage at this week's congestion,
    /// insurance, an agent's salary share and losses when the order would be beyond the family's span, and the marine risk.
    /// routeId ≥ 0 quotes for that existing order (its own management status); else for a new order.
    /// </summary>
    public static DeliveredQuote Delivered(GameData data, WorldState s, Firm f, int from, int to, int good, long qty, bool buyAtOrigin,
        long maxBuyPrice, bool insured, long routeId = -1)
    {
        qty = Math2.MaxLong(0, qty);
        var path = Transport.Path(data, s, from, to, good);
        if (!path.Reachable) return DeliveredQuote.Blocked("unreachable");
        if (Transport.ClosedLink(data, s, path) is int cl && cl >= 0) return DeliveredQuote.Blocked("closed-to-private-trade");
        Fixed tpu = data.Goods[good].WeightTonnes;
        long space = tpu > Fixed.Zero ? (Fixed.FromInt(Transport.PathRemainingTonnes(data, s, path)) / tpu).Floor() : long.MaxValue;
        long fromStock = Math2.MinLong(qty, f.Inventory[s.Ix(from, good)]);
        long buyUnits = 0, buyCost = 0;
        if (buyAtOrigin && qty > fromStock)
        {
            var bq = Buy(data, s, from, good, qty - fromStock, maxBuyPrice);
            buyUnits = bq.UnitsWithinCap;
            buyCost = bq.Cost;
        }
        long units = Math2.MinLong(Math2.MinLong(qty, fromStock + buyUnits), Math2.MaxLong(0, space));
        long rate = Transport.PathCostNow(data, s, path, data.Goods[good].Bulk);
        long carriage = (tpu * units).MulRound(rate);
        bool managed = routeId >= 0 && s.Routes.FirstOrDefault(r => r.Id == routeId) is { } rt ? Management.IsManaged(data, s, rt) : Management.NewRouteManaged(data, s, f.Index);
        long agentLoss = managed ? Management.LossShare(data, s, f.Index).MulRound(units) : 0;
        long salary = managed ? data.Economy.ManagerSalaryPerMonthFarthings : 0;
        long landed = units - agentLoss;
        Fixed lossRate = Transport.PathLossRate(data, s, path);
        long value = landed * Markets.UnitValue(data, s, from, good);
        long premium = insured && lossRate > Fixed.Zero ? (lossRate * data.Economy.InsuranceLoading).MulRound(value) : 0;
        // Goods taken from the firm's own stock are valued at the origin's bid (what it gives up by not selling them there).
        long ownValue = (units - Math2.MinLong(units, buyUnits)) * Markets.UnitBid(data, s, from, good);
        long boughtUsed = Math2.MinLong(units, buyUnits);
        long buyUsedCost = buyUnits > 0 ? (long)((Int128)buyCost * boughtUsed / buyUnits) : 0;
        long total = ownValue + buyUsedCost + carriage + premium;
        string? blocker = units <= 0 ? (space <= 0 ? "no-carrier-space" : buyAtOrigin ? "buy-cap-or-no-supply" : "no-stock")
            : units < qty ? (space < qty ? "no-carrier-space" : buyAtOrigin ? "buy-cap-or-no-supply" : "no-stock") : null;
        long destMid = data.Cities[to].HasMarket[good] ? s.PriceFarthings[s.Ix(to, good)] : data.Goods[good].BasePriceFarthings;
        return new DeliveredQuote(units, units - boughtUsed, boughtUsed, buyUsedCost, ownValue, carriage, premium, salary, managed, agentLoss, landed,
            landed > 0 ? total / landed : 0, destMid, path.LagDays, lossRate.MulRound(1000), space == long.MaxValue ? -1 : space, blocker);
    }

}

/// <summary>
/// Buying here now. Mid, Ask (all-in for one unit), Bid: farthings a unit. Stock: dealers' stock. UnitsWithinCap: units buyable before
/// the mid passes the cap (all requested, within stock, when no cap). Cost: all-in for those units; AvgAllIn = Cost / units. MidAfter: the
/// mid once bought. AllInAtCap: the ask at a mid equal to the cap (0 without cap). WedgePermille: half-spread + fee, per mille of mid.
/// </summary>
public sealed record BuyQuote(long Mid, long Ask, long Bid, long Stock, long UnitsWithinCap, long Cost, long AvgAllIn, long MidAfter,
    long AllInAtCap, long WedgePermille);

/// <summary>
/// A paced sale (ADR-027): Mid and Bid now; Floor applied and whether the bid meets it; the market's weekly absorption (units), others'
/// eligible offers, what the firm already has on offer, and its total waiting with the new units; WeeklyShare = units of the firm's that
/// would fill per week, pro rata; WeeksToClear (−1 = never at these terms); WeeklyRevenue at today's bid; SellNowRevenue = an instant sale
/// of the new units to the dealers (bid curve less the dealer discount).
/// </summary>
public sealed record PacedSaleQuote(long Mid, long Bid, long Floor, bool FloorMet, long WeeklyAbsorption, long OthersOnOffer, long AlreadyOnOffer,
    long Waiting, long WeeklyShare, long WeeksToClear, long WeeklyRevenue, long SellNowRevenue);

/// <summary>
/// Landing goods by a Send order now. Units = that leave the origin (FromStock + Bought); BuyCost = all-in purchase of Bought; OwnStockValue
/// = FromStock at the origin bid; Carriage, Insurance (premium): farthings. AgentSalaryPerMonth: the agent's monthly pay when Managed (paid
/// weekly while the order runs, not per cargo). AgentLoss: units an agent loses at departure; Landed = Units − AgentLoss.
/// DeliveredCostPerUnit = (OwnStockValue + BuyCost + Carriage + Insurance) / Landed, excluding the agent's salary. DestinationMid: the
/// destination's quoted price. LagDays, LossPermille (marine risk, before insurance), CarrierSpace (units left this week, −1 = no limit).
/// Blocker: null, or why fewer than asked would go (unreachable, closed-to-private-trade, no-carrier-space, buy-cap-or-no-supply, no-stock).
/// </summary>
public sealed record DeliveredQuote(long Units, long FromStock, long Bought, long BuyCost, long OwnStockValue, long Carriage, long Insurance,
    long AgentSalaryPerMonth, bool Managed, long AgentLoss, long Landed, long DeliveredCostPerUnit, long DestinationMid, int LagDays,
    long LossPermille, long CarrierSpace, string? Blocker)
{
    internal static DeliveredQuote Blocked(string why) => new(0, 0, 0, 0, 0, 0, 0, 0, false, 0, 0, 0, 0, 0, 0, 0, why);
}
