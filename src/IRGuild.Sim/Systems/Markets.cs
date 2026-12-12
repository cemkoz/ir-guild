using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Systems;

/// <summary>
/// Price formation and firm–market transactions. A firm trading q units moves the stock from S to S ∓ q
/// and pays (receives) q × the average of the prices at both ends, so large orders move prices against
/// the trader (no free arbitrage within a month).
/// </summary>
internal static class Markets
{
    /// <summary>p = p̄ (S*/S)^η, clamped to [floor·p̄, ceiling·p̄]. Returns whether the clamp bound.</summary>
    public static long PriceAt(GameData data, WorldState s, int city, int good, long stock, out bool clamped)
    {
        var eco = data.Economy;
        long basePrice = data.Goods[good].BasePriceFarthings;
        long target = Math2.MaxLong(1, s.GrowthFactor(data, city).MulRound(data.Cities[city].TargetStock[good]));
        Fixed ratio = Fixed.Ratio(target, Math2.MaxLong(1, stock));
        Fixed factor = FixedMath.Pow(ratio, eco.PriceFlexibility);
        Fixed bounded = Fixed.Clamp(factor, eco.PriceFloorFactor, eco.PriceCeilingFactor);
        clamped = bounded != factor;
        return Math2.MaxLong(1, bounded.MulRound(basePrice));
    }

    public static long PriceAt(GameData data, WorldState s, int city, int good, long stock) =>
        PriceAt(data, s, city, good, stock, out _);

    /// <summary>Total cost of buying qty now (average of start and end price).</summary>
    public static long BuyCost(GameData data, WorldState s, int city, int good, long qty)
    {
        long stock = s.Stock[s.Ix(city, good)];
        return qty * ((PriceAt(data, s, city, good, stock) + PriceAt(data, s, city, good, stock - qty)) / 2);
    }

    public static long SaleRevenue(GameData data, WorldState s, int city, int good, long qty)
    {
        long stock = s.Stock[s.Ix(city, good)];
        return qty * ((PriceAt(data, s, city, good, stock) + PriceAt(data, s, city, good, stock + qty)) / 2);
    }

    /// <summary>Firm buys up to qty (limited by market stock and the firm's cash). Returns (bought, cost).</summary>
    public static (long qty, long cost) Buy(GameData data, WorldState s, Firm f, int city, int good, long qty)
    {
        if (qty <= 0 || !data.Cities[city].HasMarket[good]) return (0, 0);
        int ix = s.Ix(city, good);
        qty = Math2.MinLong(qty, s.Stock[ix]);
        if (qty <= 0) return (0, 0);
        long cost = BuyCost(data, s, city, good, qty);
        long cash = Math2.MaxLong(0, f.Cash);
        while (qty > 0 && cost > cash)
        {
            qty = cost == 0 ? 0 : Math2.MinLong(qty - 1, (long)((Int128)qty * cash / cost));
            cost = qty > 0 ? BuyCost(data, s, city, good, qty) : 0;
        }
        if (qty <= 0) return (0, 0);
        s.Stock[ix] -= qty;
        f.Inventory[ix] += qty;
        f.Cash -= cost;
        f.PurchasesThisMonth += cost;
        return (qty, cost);
    }

    /// <summary>Firm sells up to qty from its warehouse in this city. Returns (sold, revenue).</summary>
    public static (long qty, long revenue) Sell(GameData data, WorldState s, Firm f, int city, int good, long qty)
    {
        if (qty <= 0 || !data.Cities[city].HasMarket[good]) return (0, 0);
        int ix = s.Ix(city, good);
        qty = Math2.MinLong(qty, f.Inventory[ix]);
        if (qty <= 0) return (0, 0);
        long revenue = SaleRevenue(data, s, city, good, qty);
        s.Stock[ix] += qty;
        f.Inventory[ix] -= qty;
        f.Cash += revenue;
        f.SalesThisMonth += revenue;
        return (qty, revenue);
    }

    /// <summary>
    /// Largest q ≤ maxQty such that selling q keeps the local price at or above minFraction of the current price.
    /// Used by automated selling so a works does not dump its whole output into a thin market.
    /// </summary>
    public static long SellableWithin(GameData data, WorldState s, int city, int good, long maxQty, Fixed minFraction)
    {
        if (maxQty <= 0 || !data.Cities[city].HasMarket[good]) return 0;
        long stock = s.Stock[s.Ix(city, good)];
        long floor = minFraction.MulRound(PriceAt(data, s, city, good, stock));
        if (PriceAt(data, s, city, good, stock + maxQty) >= floor) return maxQty;
        long lo = 0, hi = maxQty; // invariant: lo ok, hi not ok
        while (hi - lo > 1)
        {
            long mid = lo + (hi - lo) / 2;
            if (PriceAt(data, s, city, good, stock + mid) >= floor) lo = mid; else hi = mid;
        }
        return lo;
    }

    /// <summary>Largest q ≤ maxQty such that buying q keeps the local price at or below maxFactor × the current price.</summary>
    public static long BuyableWithin(GameData data, WorldState s, int city, int good, long maxQty, Fixed maxFactor)
    {
        if (maxQty <= 0 || !data.Cities[city].HasMarket[good]) return 0;
        long stock = s.Stock[s.Ix(city, good)];
        maxQty = Math2.MinLong(maxQty, stock);
        long ceiling = maxFactor.MulRound(PriceAt(data, s, city, good, stock));
        if (PriceAt(data, s, city, good, stock - maxQty) <= ceiling) return maxQty;
        long lo = 0, hi = maxQty;
        while (hi - lo > 1)
        {
            long mid = lo + (hi - lo) / 2;
            if (PriceAt(data, s, city, good, stock - mid) <= ceiling) lo = mid; else hi = mid;
        }
        return lo;
    }

    public static readonly Fixed AutoSellFloor = Fixed.FromDecimal(0.7m);
    public static readonly Fixed AutoBuyCeiling = Fixed.FromDecimal(1.4m);

    /// <summary>Unit value for planning: local price if there is a market, else the reference price.</summary>
    public static long UnitValue(GameData data, WorldState s, int city, int good) =>
        data.Cities[city].HasMarket[good] ? s.PriceFarthings[s.Ix(city, good)] : data.Goods[good].BasePriceFarthings;

    /// <summary>Margin of one batch of a recipe at current local prices, net of conversion cost.</summary>
    public static long BatchMargin(GameData data, WorldState s, int city, Recipe r)
    {
        long m = -r.ConversionCostFarthings;
        foreach (var o in r.Outputs) m += o.Quantity * UnitValue(data, s, city, o.Good);
        foreach (var i in r.Inputs) m -= i.Quantity * UnitValue(data, s, city, i.Good);
        return m;
    }
}
