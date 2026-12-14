using System.Linq;
using IRGuild.Sim;
using IRGuild.Sim.Commands;
using Xunit;

namespace IRGuild.Sim.Tests;

/// <summary>The works' profits and the firm's operating profit tell one story: the bridge between them adds up exactly.</summary>
public class AccountsReconcileTests
{
    private static void AssertBridge(FirmSnapshot f)
    {
        var w = f.WorksBridge!;
        Assert.Equal(f.LastMonthProfit, w.WorksProfit - w.UnsoldAndTrading - w.Carriage - w.Storage - w.Finance - w.Other);
    }

    [Fact]
    public void Newcastle_pit_and_ironstone_mine_bridge_from_works_to_operating_profit()
    {
        var sim = new Simulation(TestData.Load(), 1);
        sim.Execute(new BuildCommand(sim.Tick, Simulation.PlayerFirmId, "newcastle", "coal_pit"));
        sim.Execute(new BuildCommand(sim.Tick, Simulation.PlayerFirmId, "newcastle", "iron_mine"));
        for (int m = 0; m < 6; m++)
        {
            sim.StepMonth();
            var s = sim.Snapshot();
            var f = s.Firms.First(x => x.Id == Simulation.PlayerFirmId);
            AssertBridge(f);
            long works = s.Buildings.Where(b => b.Firm == f.Id).Sum(b => b.ProfitLastMonth);
            Assert.Equal(works, f.WorksBridge!.WorksProfit);
            // Ironstone piles up unsold at Newcastle. With honest books (economy.worksProfitOnSales) the works write the unsold
            // share off, so what is left between them and the till (selling away from the quoted price, earlier stock) is small.
            Assert.True(System.Math.Abs(f.WorksBridge.UnsoldAndTrading) * 4 < f.Sales, $"month {m}: {f.WorksBridge}");
            // No routes, no agencies: nothing is carriage. The ironstone pile over the yard's capacity is warehousing.
            Assert.Equal(0, f.Carriage);
            Assert.Equal(f.Storage, f.WorksBridge.Storage);
            Assert.Equal(0, f.WorksBridge.Other);
        }
    }

    [Fact]
    public void Every_firm_bridges_over_a_long_run()
    {
        var sim = new Simulation(TestData.Load(), 7);
        sim.Execute(new BuildCommand(sim.Tick, Simulation.PlayerFirmId, "manchester", "spinning_mill"));
        for (int m = 0; m < 30; m++)
        {
            sim.StepMonth();
            foreach (var f in sim.Snapshot().Firms.Where(x => !x.Bankrupt)) AssertBridge(f);
        }
    }

    [Fact]
    public void Restarting_a_stopped_works_counts_in_its_profit_as_in_its_accounts()
    {
        var sim = new Simulation(TestData.Load(), 3);
        sim.Execute(new BuildCommand(sim.Tick, Simulation.PlayerFirmId, "newcastle", "coal_pit"));
        long id = sim.Snapshot().Buildings.Last(b => b.Firm == Simulation.PlayerFirmId).Id;
        sim.StepMonth();
        sim.Execute(new SetStaffingCommand(sim.Tick, Simulation.PlayerFirmId, id, 0));
        sim.StepMonth();
        sim.Execute(new SetStaffingCommand(sim.Tick, Simulation.PlayerFirmId, id, 100));
        sim.StepMonth();
        var b = sim.Snapshot().Buildings.First(x => x.Id == id);
        Assert.Equal(b.RecentAccounts![^1].Profit, b.ProfitLastMonth);
        Assert.Equal(b.RecentAccounts.Select(a => a.Profit), b.RecentProfits!);
    }
}
