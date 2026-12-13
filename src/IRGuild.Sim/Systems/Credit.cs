using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Systems;

/// <summary>
/// Credit lines. Collateral = plant at half its build cost per level plus warehouse stock at local unit value (half the
/// reference price where there is no market), plus canal and railway subscriptions at par (ADR-022). Contracts, banks and panics: <see cref="CreditSystem"/> (ADR-014).
/// A firm is only in distress when it is beyond its line.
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
                long q = f.Inventory[s.Ix(c, g)] + (f.OnOffer.Length > 0 ? f.OnOffer[s.Ix(c, g)] : 0); // ADR-027: goods on offer are still the firm's
                if (q <= 0) continue;
                stock += data.Cities[c].HasMarket[g] ? q * s.PriceFarthings[s.Ix(c, g)] : q * data.Goods[g].BasePriceFarthings / 2;
            }
        return plant + stock + Lines.LineSystem.Holdings(s, f.Index);
    }

    /// <summary>
    /// Revolving credit open to the firm (what <see cref="Firm.Spendable"/> adds to cash). With lenders.json: trade credit plus
    /// overdraft lines (ADR-014). Without it, the ADR-006 line: a share of plant and stock.
    /// </summary>
    public static long Limit(GameData data, WorldState s, Firm f) =>
        f.Bankrupt ? 0 : data.Credit != null && s.Credit.Enabled ? CreditSystem.Limit(data, s, f)
            : data.Economy.CreditCollateralShare.MulRound(Collateral(data, s, f));
}
