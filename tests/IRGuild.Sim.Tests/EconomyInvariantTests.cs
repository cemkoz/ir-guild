namespace IRGuild.Sim.Tests;

/// <summary>Sanity invariants over a 100-year run. Balance targets (CV thresholds etc.) belong to Phase 1.</summary>
public class EconomyInvariantTests
{
    [Theory]
    [InlineData(42ul)]
    [InlineData(7ul)]
    [InlineData(2026ul)]
    public void HundredYears_StaysWithinStructuralBounds(ulong seed)
    {
        var data = TestData.Load();
        var sim = new Simulation(data, seed);
        for (int y = 0; y < 100; y++)
        {
            sim.RunTicks(Simulation.TicksPerYear);
            var snap = sim.Snapshot();
            foreach (var c in snap.Cities)
            {
                Assert.True(c.Population > 0);
                foreach (var m in c.Markets)
                {
                    var good = data.Goods[data.GoodIndex(m.Good)];
                    Assert.True(m.Stock >= 0, $"{snap.Year} {c.Id}/{m.Good}: negative stock {m.Stock}");
                    Assert.InRange(m.PriceFarthings, good.BasePriceFarthings / 10, good.BasePriceFarthings * 10);
                }
            }
        }
        Assert.Equal(1870, sim.Snapshot().Year);
    }

    [Fact]
    public void Trade_Happens()
    {
        var sim = new Simulation(TestData.Load(), 42);
        sim.RunTicks(3 * Simulation.TicksPerMonth);
        Assert.True(sim.Snapshot().ShipmentsInTransit > 0);
    }

    [Fact]
    public void PostedPrices_MoveSlowly_MonthToMonth()
    {
        // Cem's playtest (2026-12-12): prices were too volatile to judge investments. Deep markets + monthly
        // partial adjustment should keep almost every monthly move under 10% once the economy has warmed up.
        var sim = new Simulation(TestData.Load(), 42, "merchant");
        for (int m = 0; m < 12; m++) sim.StepMonth();
        var prev = sim.Snapshot();
        int moves = 0, big = 0;
        for (int m = 0; m < 12 * 20; m++)
        {
            sim.StepMonth();
            var now = sim.Snapshot();
            for (int c = 0; c < now.Cities.Count; c++)
                for (int g = 0; g < now.Cities[c].Markets.Count; g++)
                {
                    var a = prev.Cities[c].Markets[g];
                    if (!a.HasMarket) continue;
                    long p0 = a.PriceFarthings, p1 = now.Cities[c].Markets[g].PriceFarthings;
                    moves++;
                    if (p1 * 10 > p0 * 11 || p1 * 11 < p0 * 10) big++;
                }
            prev = now;
        }
        Assert.True(big * 50 <= moves, $"{big} of {moves} monthly price moves exceeded 10%");
    }
}
