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
        long target = Target(data, s, city, good);
        Fixed ratio = Fixed.Ratio(target, Math2.MaxLong(1, stock));
        Fixed factor = FixedMath.Pow(ratio, eco.PriceFlexibility);
        Fixed bounded = Fixed.Clamp(factor, eco.PriceFloorFactor, eco.PriceCeilingFactor);
        clamped = bounded != factor;
        return Math2.MaxLong(1, bounded.MulRound(basePrice));
    }

    /// <summary>
    /// S*: the data's target stock grown with the town. A good that comes in after 1770 (ADR-019) starts from almost
    /// nothing, so its markets also deepen with its demand trend (ADR-020); otherwise a market sized for the first
    /// year's trade stays a few days of consumption deep, carriers' gap-closing flows (sized on stocks) stay small and
    /// posted prices stick far above landed cost. 1770 goods are unchanged.
    /// </summary>
    private static long Target(GameData data, WorldState s, int city, int good)
    {
        Fixed depth = s.GrowthFactor(data, city, good);
        if (data.Goods[good].FromYear > 0) depth *= Fixed.Max(Fixed.One, s.DemandTrend[s.Ix(city, good)]);
        return Math2.MaxLong(1, depth.MulRound(data.Cities[city].TargetStock[good]));
    }

    /// <summary>The stock at which the market posts its reference price (S*, grown with the town).</summary>
    public static long TargetStock(GameData data, WorldState s, int city, int good) =>
        Target(data, s, city, good);

    public static long PriceAt(GameData data, WorldState s, int city, int good, long stock) =>
        PriceAt(data, s, city, good, stock, out _);

    /// <summary>
    /// F(S) = ∫₀^S p(x) dx for the clamped iso-elastic price curve, in farthings. Trades are charged
    /// F(S_before) − F(S_after), so cost depends only on the endpoints: splitting an order into pieces costs
    /// exactly the same as one lump (telescoping), which rules out split-order money pumps.
    /// Regions: S ≤ S_c (price at ceiling), S_c..S_f (p̄(T/S)^η), S ≥ S_f (price at floor).
    /// Requires η ≠ 1 (checked at data load).
    /// </summary>
    internal static long Integral(GameData data, WorldState s, int city, int good, long stock)
    {
        var eco = data.Economy;
        long pBar = data.Goods[good].BasePriceFarthings;
        long target = Target(data, s, city, good);
        Fixed oneMinusEta = Fixed.One - eta(eco);
        // G(S) = p̄ · T · (S/T)^(1−η) / (1−η): antiderivative of p̄ (T/S)^η.
        long G(long x) => (FixedMath.Pow(Fixed.Ratio(x, target), oneMinusEta) / oneMinusEta).MulRound(pBar * target);

        // Curve constants depend only on (good, target); cached per market (a pure function, not state).
        int ix = s.Ix(city, good);
        var cache = s.CurveCache;
        if (cache.Target[ix] != target)
        {
            Fixed invEta = Fixed.One / eco.PriceFlexibility;
            // Stocks where the curve meets the clamps: (T/S)^η = c  ⇒  S = T · c^(−1/η).
            long sc = Math2.MaxLong(1, FixedMath.Pow(eco.PriceCeilingFactor, -invEta).MulRound(target));
            long sf = Math2.MaxLong(sc, FixedMath.Pow(eco.PriceFloorFactor, -invEta).MulRound(target));
            cache.Target[ix] = target;
            cache.SCeil[ix] = sc;
            cache.SFloor[ix] = sf;
            cache.GCeil[ix] = G(sc);
            cache.GFloor[ix] = G(sf);
        }
        long sCeil = cache.SCeil[ix], sFloor = cache.SFloor[ix];
        long pCeil = eco.PriceCeilingFactor.MulRound(pBar);
        long pFloor = eco.PriceFloorFactor.MulRound(pBar);

        if (stock <= sCeil) return pCeil * stock;
        long atCeil = pCeil * sCeil;
        if (stock <= sFloor) return atCeil + G(stock) - cache.GCeil[ix];
        return atCeil + cache.GFloor[ix] - cache.GCeil[ix] + pFloor * (stock - sFloor);
    }

    private static Fixed eta(Economy eco) => eco.PriceFlexibility;

    // Ask/bid curves: the integral scaled by (1 ± (spread/2 + market fee)), rounded as a function of S, so that
    // order splitting still telescopes exactly (no rounding leak either way). The fee (brokerage, search, carting;
    // ADR-004) is what a firm saves by feeding its works from its own production instead of the market.
    // ADR-025: the spread widens in thin markets, s = s₀ · (Q_ref / S*)^κ capped at s_max, where Q_ref is the good's deepest
    // British market and S* this market's (grown) reference stock. Deep markets trade near s₀; a thin town's spread makes
    // in-house supply (no wedge) pay, and it narrows as the town deepens. κ = 0 is the old uniform spread.
    /// <summary>Share of the mid price a buyer pays over it, or a seller gets under it: half the spread plus the market fee.</summary>
    public static Fixed Wedge(GameData d, WorldState s, int c, int g) => Spread(d, s, c, g) * Fixed.Half + d.Economy.MarketFeeShare;

    /// <summary>Full bid-ask spread in this market now (share of price).</summary>
    public static Fixed Spread(GameData d, WorldState s, int c, int g)
    {
        var e = d.Economy;
        if (e.SpreadDepthExponent == Fixed.Zero) return e.BidAskSpread;
        long refStock = 1;
        foreach (var city in d.Cities) if (!city.Abroad) refStock = Math2.MaxLong(refStock, city.TargetStock[g]);
        Fixed widen = FixedMath.Pow(Fixed.Max(Fixed.One, Fixed.Ratio(refStock, Math2.MaxLong(1, Target(d, s, c, g)))), e.SpreadDepthExponent);
        return Fixed.Min(e.BidAskSpreadMax, e.BidAskSpread * widen);
    }

    private static long Ask(GameData d, WorldState s, int c, int g, long stock)
    {
        long f = Integral(d, s, c, g, stock);
        return f + Wedge(d, s, c, g).MulRound(f);
    }

    private static long Bid(GameData d, WorldState s, int c, int g, long stock)
    {
        long f = Integral(d, s, c, g, stock);
        return f - Wedge(d, s, c, g).MulRound(f);
    }

    /// <summary>The market-fee part of a purchase cost or sale revenue (for the accounts; already inside the amount).</summary>
    internal static long FeeIn(GameData d, WorldState s, int c, int g, long amount, bool purchase)
    {
        var e = d.Economy;
        if (e.MarketFeeShare <= Fixed.Zero || amount <= 0) return 0;
        Fixed w = Wedge(d, s, c, g);
        Fixed factor = purchase ? Fixed.One + w : Fixed.One - w;
        return (e.MarketFeeShare / factor).MulRound(amount);
    }

    /// <summary>
    /// The stock the price reads (ADR-027): dealers' stock plus κ × all firms' goods on offer there, since buyers know a glut
    /// is waiting. Equal to the stock when nothing is on offer (and always under the pre-ADR-027 rules, κ = 0).
    /// </summary>
    public static long Seen(GameData data, WorldState s, int ix)
    {
        var k = data.Economy.OfferPriceWeight;
        if (k <= Fixed.Zero) return s.Stock[ix];
        long offered = s.OnOfferTotal(ix);
        return offered == 0 ? s.Stock[ix] : Math2.SatAdd(s.Stock[ix], k.MulRound(offered));
    }

    /// <summary>Bid for one unit at the stock the price reads: what a fill of goods on offer earns a unit (ADR-027).</summary>
    public static long UnitBid(GameData data, WorldState s, int city, int good)
    {
        long p = PriceAt(data, s, city, good, Seen(data, s, s.Ix(city, good)));
        return Math2.MaxLong(0, p - Wedge(data, s, city, good).MulRound(p));
    }

    /// <summary>The market-fee part of a fill's revenue.</summary>
    internal static long WedgeFee(GameData d, WorldState s, int c, int g, long revenue) => FeeIn(d, s, c, g, revenue, purchase: false);

    /// <summary>Total cost of buying qty now: ∫ p dS over the stock removed, plus half the bid-ask spread.</summary>
    public static long BuyCost(GameData data, WorldState s, int city, int good, long qty)
    {
        long stock = Seen(data, s, s.Ix(city, good));
        return Ask(data, s, city, good, stock) - Ask(data, s, city, good, stock - qty);
    }

    /// <summary>Total revenue from selling qty now: ∫ p dS over the stock added.</summary>
    public static long SaleRevenue(GameData data, WorldState s, int city, int good, long qty)
    {
        long stock = Seen(data, s, s.Ix(city, good));
        return Bid(data, s, city, good, stock + qty) - Bid(data, s, city, good, stock);
    }

    /// <summary>Firm buys up to qty (limited by market stock and the firm's cash). Returns (bought, cost).</summary>
    public static (long qty, long cost) Buy(GameData data, WorldState s, Firm f, int city, int good, long qty)
    {
        if (qty <= 0 || !data.Cities[city].HasMarket[good] || !s.Introduced(data, good)) return (0, 0);
        int ix = s.Ix(city, good);
        qty = Math2.MinLong(qty, s.Stock[ix]);
        if (qty <= 0) return (0, 0);
        long cost = BuyCost(data, s, city, good, qty);
        long cash = Math2.MaxLong(0, f.Spendable);
        while (qty > 0 && cost > cash)
        {
            qty = cost == 0 ? 0 : Math2.MinLong(qty - 1, (long)((Int128)qty * cash / cost));
            cost = qty > 0 ? BuyCost(data, s, city, good, qty) : 0;
        }
        if (qty <= 0) return (0, 0);
        s.Stock[ix] -= qty;
        s.Offtake[ix] = Math2.SatAdd(s.Offtake[ix], qty);
        f.Inventory[ix] += qty;
        f.Cash -= cost;
        f.PurchasesThisMonth += cost;
        f.AddFlow(Firm.Flow.Bought, ix, qty);
        f.AddFlow(Firm.Flow.Cost, ix, cost);
        f.MarketFeesThisMonth += FeeIn(data, s, city, good, cost, purchase: true);
        return (qty, cost);
    }

    /// <summary>Firm sells up to qty from its warehouse in this city. Returns (sold, revenue).</summary>
    public static (long qty, long revenue) Sell(GameData data, WorldState s, Firm f, int city, int good, long qty)
    {
        if (qty <= 0 || !data.Cities[city].HasMarket[good] || !s.Introduced(data, good)) return (0, 0);
        int ix = s.Ix(city, good);
        qty = Math2.MinLong(qty, f.Inventory[ix]);
        if (qty <= 0) return (0, 0);
        long revenue = SaleRevenue(data, s, city, good, qty);
        s.Stock[ix] = Math2.SatAdd(s.Stock[ix], qty);
        f.Inventory[ix] -= qty;
        if (f.SoldUnitsThisMonth.Length > 0) f.SoldUnitsThisMonth[ix] = Math2.SatAdd(f.SoldUnitsThisMonth[ix], qty);
        f.AddFlow(Firm.Flow.Sold, ix, qty);
        f.AddFlow(Firm.Flow.Revenue, ix, revenue);
        f.Cash += revenue;
        f.SalesThisMonth += revenue;
        f.MarketFeesThisMonth += FeeIn(data, s, city, good, revenue, purchase: false);
        return (qty, revenue);
    }

    /// <summary>
    /// Largest q ≤ maxQty such that selling q keeps the local price at or above minFraction of the current price.
    /// Used by automated selling so a works does not dump its whole output into a thin market.
    /// </summary>
    public static long SellableWithin(GameData data, WorldState s, int city, int good, long maxQty, Fixed minFraction)
    {
        if (maxQty <= 0 || !data.Cities[city].HasMarket[good]) return 0;
        long stock = Seen(data, s, s.Ix(city, good));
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
        maxQty = Math2.MinLong(maxQty, s.Stock[s.Ix(city, good)]);
        long stock = Seen(data, s, s.Ix(city, good));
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

    /// <summary>Largest q ≤ maxQty whose sale keeps the price at or above <paramref name="minPrice"/> (farthings a unit).</summary>
    public static long SellableAbove(GameData data, WorldState s, int city, int good, long maxQty, long minPrice)
    {
        if (maxQty <= 0 || !data.Cities[city].HasMarket[good]) return 0;
        long stock = Seen(data, s, s.Ix(city, good));
        if (PriceAt(data, s, city, good, stock + maxQty) >= minPrice) return maxQty;
        if (PriceAt(data, s, city, good, stock) < minPrice) return 0;
        long lo = 0, hi = maxQty;
        while (hi - lo > 1)
        {
            long mid = lo + (hi - lo) / 2;
            if (PriceAt(data, s, city, good, stock + mid) >= minPrice) lo = mid; else hi = mid;
        }
        return lo;
    }

    /// <summary>Largest q ≤ maxQty whose purchase keeps the price at or below <paramref name="maxPrice"/> (farthings a unit).</summary>
    public static long BuyableBelow(GameData data, WorldState s, int city, int good, long maxQty, long maxPrice)
    {
        if (maxQty <= 0 || !data.Cities[city].HasMarket[good]) return 0;
        maxQty = Math2.MinLong(maxQty, s.Stock[s.Ix(city, good)]);
        long stock = Seen(data, s, s.Ix(city, good));
        if (PriceAt(data, s, city, good, stock - maxQty) <= maxPrice) return maxQty;
        if (PriceAt(data, s, city, good, stock) > maxPrice) return 0;
        long lo = 0, hi = maxQty;
        while (hi - lo > 1)
        {
            long mid = lo + (hi - lo) / 2;
            if (PriceAt(data, s, city, good, stock - mid) <= maxPrice) lo = mid; else hi = mid;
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
