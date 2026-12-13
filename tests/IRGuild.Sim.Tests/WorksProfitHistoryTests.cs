using System.Collections.Generic;
using System.Linq;
using IRGuild.Sim;
using IRGuild.Sim.Commands;
using IRGuild.Sim.Data;
using Xunit;

namespace IRGuild.Sim.Tests;

public class WorksProfitHistoryTests
{
    [Fact]
    public void Profit_to_date_and_last_twelve_months_match_the_monthly_figures()
    {
        var sim = new Simulation(GameData.LoadEmbedded(), 3);
        sim.Execute(new BuildCommand(sim.Tick, Simulation.PlayerFirmId, "manchester", "spinning_mill"));
        long id = sim.Snapshot().Buildings.Last(b => b.Firm == Simulation.PlayerFirmId).Id;
        var monthly = new List<long>();
        for (int m = 0; m < 15; m++)
        {
            sim.StepMonth();
            monthly.Add(sim.Snapshot().Buildings.First(b => b.Id == id).ProfitLastMonth);
        }
        var snap = sim.Snapshot().Buildings.First(b => b.Id == id);
        Assert.Equal(monthly.Sum(), snap.ProfitToDate);
        Assert.Equal(monthly.Skip(3).ToArray(), snap.RecentProfits!.ToArray());
        Assert.Contains(monthly, p => p != 0);
    }

    [Fact]
    public void A_new_works_has_no_history()
    {
        var sim = new Simulation(GameData.LoadEmbedded(), 3);
        sim.Execute(new BuildCommand(sim.Tick, Simulation.PlayerFirmId, "manchester", "spinning_mill"));
        var b = sim.Snapshot().Buildings.Last(x => x.Firm == Simulation.PlayerFirmId);
        Assert.Equal(0, b.ProfitToDate);
        Assert.Empty(b.RecentProfits!);
    }
}
