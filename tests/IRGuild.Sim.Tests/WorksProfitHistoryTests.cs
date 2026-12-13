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

    [Fact]
    public void Monthly_accounts_add_up_to_the_works_profit()
    {
        var sim = new Simulation(GameData.LoadEmbedded(), 5);
        sim.Execute(new BuildCommand(sim.Tick, Simulation.PlayerFirmId, "manchester", "weaving_shed"));
        long id = sim.Snapshot().Buildings.Last(b => b.Firm == Simulation.PlayerFirmId).Id;
        for (int m = 0; m < 4; m++) sim.StepMonth();
        var b = sim.Snapshot().Buildings.First(x => x.Id == id);
        Assert.Equal(4, b.RecentAccounts!.Count);
        for (int i = 0; i < 4; i++) Assert.Equal(b.RecentProfits![i], b.RecentAccounts[i].Profit);
        var last = b.RecentAccounts[^1];
        Assert.True(last.Wages > 0);
        Assert.True(last.InputUnitsBought <= last.InputUnitsUsed + 10_000_000);
        Assert.Contains(b.RecentAccounts, a => a.Sales > 0 && a.Inputs > 0 && a.InputUnitsBought > 0 && a.Commission + a.Spread > 0);
    }
}
