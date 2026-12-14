using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Systems;

/// <summary>
/// ADR-038 construction bills: a works' capital cost C is paid partly in goods bought at the town's market. Good g takes
/// share σ_g of C, i.e. q_g = σ_g·C / p̄_g units at the market's ask (removing stock, counting as offtake); whatever the
/// market can't supply (no market, not yet introduced, or beyond maxShareOfStock of its stock) is fetched in at
/// p̄_g·(1 + shortfallPremium). The rest, (1 − Σσ)·C, is cash (labour, land, fees). At base prices and deep markets the
/// bill ≈ C; gluts make building cheaper and building draws gluts down.
/// </summary>
public static class ConstructionBills
{
    /// <summary>What building capital worth <paramref name="cost"/> at base prices costs in this town now.</summary>
    public static long Quote(GameData data, WorldState s, int city, long cost) => Run(data, s, null, city, cost);

    /// <summary>Pay the bill: cash out, goods out of the market. Returns the amount paid.</summary>
    public static long Charge(GameData data, WorldState s, Firm f, int city, long cost)
    {
        long paid = Run(data, s, f, city, cost);
        f.Cash -= paid;
        f.InvestmentThisMonth += paid;
        return paid;
    }

    private static long Run(GameData data, WorldState s, Firm? f, int city, long cost)
    {
        var bill = data.Economy.ConstructionBill;
        if (bill is null || cost <= 0) return cost;
        long total = 0, goodsValue = 0;
        for (int i = 0; i < bill.Goods.Length; i++)
        {
            int g = bill.Goods[i];
            long value = bill.Shares[i].MulRound(cost);
            goodsValue += value;
            long basePrice = data.Goods[g].BasePriceFarthings;
            long q = value / basePrice;
            long remainder = value - q * basePrice; // the fraction of a unit is paid in cash at base
            long bought = 0;
            if (q > 0 && data.Cities[city].HasMarket[g] && s.Introduced(data, g))
            {
                int ix = s.Ix(city, g);
                bought = Math2.MinLong(q, bill.MaxShareOfStock.MulRound(s.Stock[ix]));
                if (bought > 0)
                {
                    total += Markets.BuyCost(data, s, city, g, bought);
                    if (f is not null)
                    {
                        s.Stock[ix] -= bought;
                        s.Offtake[ix] = Math2.SatAdd(s.Offtake[ix], bought);
                    }
                }
            }
            total += (Fixed.One + bill.ShortfallPremium).MulRound((q - bought) * basePrice) + remainder;
        }
        return total + (cost - goodsValue);
    }
}
