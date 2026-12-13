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

    [Fact]
    public void Opening_month_moves_no_more_than_a_settled_month()
    {
        // Cem: opening prices must not visibly jump. After the burn-in, month 1's mean |Δ ln p| over home markets
        // should look like any later month of 1770, i.e. noise and trend, not convergence.
        var sim = new Simulation(GameData.LoadEmbedded(), 42);
        double[] Prices() => sim.Snapshot().Cities.Where(c => !c.Abroad).SelectMany(c => c.Markets)
            .Where(m => m.HasMarket && m.PriceFarthings > 0).Select(m => (double)m.PriceFarthings).ToArray();
        var moves = new List<double>();
        var prev = Prices();
        for (int mo = 0; mo < 12; mo++)
        {
            sim.StepMonth();
            var p = Prices();
            moves.Add(p.Select((v, i) => Math.Abs(Math.Log(v / prev[i]))).Average());
            prev = p;
        }
        double later = moves.Skip(1).Average();
        Assert.True(moves[0] <= 1.25 * later, $"month 1 moved {moves[0]:P2}, later months {later:P2}");
    }

    [Fact]
    public void January_brings_no_jump_the_harvest_lands_in_the_autumn()
    {
        // Coordinator/Cem: trends compound monthly and the harvest phases in over August–October, so January moves
        // like any other month.
        var sim = new Simulation(GameData.LoadEmbedded(), 42);
        double[] Prices() => sim.Snapshot().Cities.Where(c => !c.Abroad).SelectMany(c => c.Markets)
            .Where(m => m.HasMarket && m.PriceFarthings > 0).Select(m => (double)m.PriceFarthings).ToArray();
        var moves = new List<double>();
        var prev = Prices();
        for (int mo = 0; mo < 36; mo++)
        {
            sim.StepMonth();
            var p = Prices();
            moves.Add(p.Select((v, i) => Math.Abs(Math.Log(v / prev[i]))).Average());
            prev = p;
        }
        double typical = moves.Average();
        foreach (int jan in new[] { 12, 24 }) // the month that ends on 1 February 1771, 1772
            Assert.True(moves[jan] <= 1.3 * typical, $"January move {moves[jan]:P2} vs typical {typical:P2}");
    }
}
