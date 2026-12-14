using System.Linq;
using IRGuild.Sim;
using IRGuild.Sim.Commands;
using IRGuild.Sim.Dynasty;
using Xunit;

namespace IRGuild.Sim.Tests;

/// <summary>Net worth is what the house owns less what it owes: land and line shares in, bills, mortgages and partners' capital out.</summary>
public class NetWorthTests
{
    [Fact]
    public void Buying_land_moves_cash_into_land_and_leaves_net_worth_alone()
    {
        var sim = new Simulation(TestData.Load(), 5, "merchant");
        sim.StepMonth();
        long before = sim.Snapshot().Player!.NetWorth;
        sim.Execute(new BuyLandCommand(sim.Tick, Simulation.PlayerFirmId, 1_000 * 960));
        sim.RunTicks(1);
        var p = sim.Snapshot().Player!;
        Assert.Equal(1_000 * 960, sim.State.Dynasty.OfFirm(0)!.LandValue);
        Assert.True(System.Math.Abs(p.NetWorth - before) < 50 * 960, $"{before} -> {p.NetWorth}");
    }

    [Fact]
    public void Snapshot_net_worth_counts_land_and_subtracts_debts()
    {
        var sim = new Simulation(TestData.Load(), 5, "merchant");
        sim.Execute(new BuyLandCommand(sim.Tick, Simulation.PlayerFirmId, 500 * 960));
        for (int m = 0; m < 3; m++) sim.StepMonth();
        var s = sim.State;
        var f = s.Firms[0];
        long debts = s.Credit.Loans.Where(l => l.Firm == 0 && l.Kind != Systems.LoanKind.Overdraft).Sum(l => l.Principal);
        var snap = sim.Snapshot().Player!;
        Assert.Equal(snap.NetWorthParts!.Land, s.Dynasty.OfFirm(0)!.LandValue);
        Assert.Equal(snap.NetWorthParts.Debts, debts);
        var w = snap.NetWorthParts;
        Assert.Equal(snap.NetWorth, f.Cash + w.Stock + w.Plant + w.Shares + w.Land - w.Debts);
    }
}

public class LandRentTests
{
    [Fact]
    public void Land_rent_arrives_monthly_on_its_own_line_not_in_family()
    {
        var sim = new Simulation(TestData.Load(), 5, "merchant");
        sim.Execute(new BuyLandCommand(sim.Tick, Simulation.PlayerFirmId, 1_200 * 960));
        long expected = 0;
        for (int m = 0; m < 14; m++)
        {
            sim.StepMonth();
            var fam = sim.State.Dynasty.OfFirm(0)!;
            expected = fam.LastLandRent / 12;
            Assert.True(expected > 0);
            Assert.Equal(expected, sim.Snapshot().Player!.Rent);
        }
        Assert.True(System.Math.Abs(12 * expected - 1_200 * 960 * 3 / 100) < 12, $"{12 * expected}"); // 3% a year
        // Drawings on land: 2% × (1 + σ) × traits of its value, shown beside the rent.
        long ld = sim.Snapshot().Player!.LandDrawingsPerYear;
        Assert.InRange(ld, 1_200 * 960 / 100, 1_200 * 960 * 8 / 100);
    }
}
