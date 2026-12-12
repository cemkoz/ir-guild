namespace IRGuild.Sim.Tests;

public class TrendTests
{
    private static TrendSnapshot Trend(Simulation s, string id) => s.Snapshot().Trends.Single(t => t.Id == id);

    [Fact]
    public void Trends_AreLoaded_AndGrowTheirGood()
    {
        var sim = new Simulation(TestData.Load(), 42, "merchant");
        Assert.NotEmpty(sim.Snapshot().Trends);
        sim.RunTicks(20L * Simulation.TicksPerYear);
        var coal = Trend(sim, "coal_deep_mining");
        Assert.True(coal.Active);
        Assert.True(coal.LevelPermille > 1000, $"coal supply level {coal.LevelPermille}");
    }

    [Fact]
    public void Trends_AreStochastic_AcrossSeeds_ButReproducible()
    {
        long Level(ulong seed)
        {
            var s = new Simulation(TestData.Load(), seed, "merchant");
            s.RunTicks(30L * Simulation.TicksPerYear);
            return Trend(s, "cotton_gin_south").LevelPermille;
        }
        Assert.Equal(Level(7), Level(7));
        Assert.NotEqual(Level(7), Level(8));
    }

    [Fact]
    public void Trend_IsInactive_BeforeItStarts_AndUnannouncedBeforeAnnouncement()
    {
        var sim = new Simulation(TestData.Load(), 42, "merchant");
        sim.RunTicks(2L * Simulation.TicksPerYear);
        var gin = Trend(sim, "cotton_gin_south");
        Assert.False(gin.Active);
        Assert.False(gin.Announced);
        Assert.Equal(1000, gin.LevelPermille);
    }
}
