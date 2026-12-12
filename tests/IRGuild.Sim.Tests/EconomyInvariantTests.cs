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
}
