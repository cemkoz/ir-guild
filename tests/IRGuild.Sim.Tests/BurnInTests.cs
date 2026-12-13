using IRGuild.Sim.Data;

namespace IRGuild.Sim.Tests;

public class BurnInTests
{
    [Fact]
    public void A_new_game_starts_on_day_zero_after_the_burn_in_with_a_clean_log()
    {
        var a = new Simulation(GameData.LoadEmbedded(), 9);
        var b = new Simulation(GameData.LoadEmbedded(), 9);
        Assert.Equal(0, a.Tick);
        Assert.Equal(a.StateHash(), b.StateHash());
        var snap = a.Snapshot();
        Assert.Equal(1770, snap.Year);
        Assert.Equal(0, snap.Month);
        Assert.Empty(snap.Events);
        Assert.Empty(a.CommandLog);
        Assert.All(snap.Shipments, s => Assert.True(s.ArrivalTick >= 0 || s.ArrivalTick > s.DepartTick));
    }
}
