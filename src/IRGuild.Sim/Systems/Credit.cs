using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Systems;

/// <summary>
/// Bank credit (ADR-006). A firm's bankers allow an overdraft up to a share of its collateral: plant at half its
/// build cost per level, and warehouse stock at local unit value (half the reference price where there is no market).
/// Interest accrues monthly on the overdrawn balance. A firm is only in distress when it is beyond its line.
/// Panics (1825, 1847, 1866) will later cut the collateral share and raise the rate.
/// </summary>
public static class Credit
{
    public static long Collateral(GameData data, WorldState s, Firm f)
    {
        long plant = 0;
        foreach (var b in s.Buildings)
            if (b.Firm == f.Index)
                for (int l = 1; l <= b.Level; l++) plant += data.BuildingTypes[b.Type].BuildCostFarthings * l / 2;
        long stock = 0;
        for (int c = 0; c < s.CityCount; c++)
            for (int g = 0; g < s.GoodCount; g++)
            {
                long q = f.Inventory[s.Ix(c, g)];
                if (q <= 0) continue;
                stock += data.Cities[c].HasMarket[g] ? q * s.PriceFarthings[s.Ix(c, g)] : q * data.Goods[g].BasePriceFarthings / 2;
            }
        return plant + stock;
    }

    /// <summary>
    /// The line: a share of plant and stock, plus a share of the family's land, times a bounded status multiplier
    /// (bankers lent on character; status-mechanic.md §2). Both dynasty terms are neutral when the layer is off.
    /// </summary>
    public static long Limit(GameData data, WorldState s, Firm f) =>
        f.Bankrupt ? 0 : Dynasty.StatusQuery.CreditMultiplier(data, s, f.Index).MulRound(
            data.Economy.CreditCollateralShare.MulRound(Collateral(data, s, f)) + Dynasty.StatusQuery.LandCollateral(data, s, f.Index));
}
