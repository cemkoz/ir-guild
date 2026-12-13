using System.Linq;
using IRGuild.Sim;
using IRGuild.Sim.Data;
using IRGuild.Sim.Systems;
using Xunit;

namespace IRGuild.Sim.Tests;

public class OverhangTests
{
    [Fact]
    public void Overhang_above_target_decays_and_stock_at_target_does_not()
    {
        var sim = new Simulation(GameData.LoadEmbedded(), 1);
        var s = sim.State;
        var d = sim.Data;
        int c = d.CityIndex("manchester"), g = d.GoodIndex("cotton_cloth");
        int ix = s.Ix(c, g);
        long target = Markets.TargetStock(d, s, c, g);
        s.Stock[ix] = target + 1_000_000;
        EconomySystems.Overhang(d, s);
        long lost = target + 1_000_000 - s.Stock[ix];
        Assert.Equal(d.Goods[g].OverhangLossPerMonth.MulRound(1_000_000), lost);
        Assert.True(lost > 0);
        s.Stock[ix] = target;
        EconomySystems.Overhang(d, s);
        Assert.Equal(target, s.Stock[ix]);
    }

    [Fact]
    public void Saturating_add_does_not_overflow()
    {
        Assert.Equal(long.MaxValue, Math2.SatAdd(long.MaxValue - 5, 10));
        Assert.Equal(15, Math2.SatAdd(5, 10));
    }
}
