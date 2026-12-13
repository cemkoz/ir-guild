using IRGuild.Sim.Commands;

namespace IRGuild.Sim.Tests;

/// <summary>Bank credit (ADR-006).</summary>
public class CreditTests
{
    private const string P = Simulation.PlayerFirmId;

    [Fact]
    public void Gentry_CanBorrowAgainstTheEstate()
    {
        var p = new Simulation(TestData.Load(), 42, "gentry").Snapshot().Player!;
        Assert.True(p.CreditLimit > 0);
    }

    [Fact]
    public void Overdraft_PaysInterest_WithoutBankruptcy()
    {
        var sim = new Simulation(TestData.Load(), 42, "gentry");
        long limit = sim.Snapshot().Player!.CreditLimit;
        long cash = sim.Snapshot().Player!.Cash;
        // Spend past cash but well within the line: buy coal worth about cash + half the line, and keep it as collateral.
        long price = sim.Snapshot().Cities.Single(c => c.Id == "birmingham").Markets.Single(m => m.Good == "coal").PriceFarthings;
        sim.Enqueue(new BuyCommand(0, P, "birmingham", "coal", (cash + limit / 2) / (price * 2)));
        sim.Enqueue(new BuildCommand(0, P, "birmingham", "hardware_workshop"));
        sim.StepMonth();
        sim.StepMonth();
        var p = sim.Snapshot().Player!;
        Assert.False(p.Bankrupt);
        if (p.Cash < 0)
        {
            Assert.True(p.Interest > 0, "an overdrawn firm pays interest");
            double monthly = (double)sim.Data.Economy.CreditInterestAnnual.ToDecimal() / 12;
            Assert.True(p.Interest <= (long)(-p.Cash * monthly * 1.2) + 1);
        }
        Assert.True(p.Cash >= -p.CreditLimit);
    }

    [Fact]
    public void Build_CanUseTheCreditLine()
    {
        var sim = new Simulation(TestData.Load(), 42, "gentry");
        var before = sim.Snapshot();
        long cost = sim.Data.BuildingTypes.Single(b => b.Id == "weaving_shed").BuildCostFarthings;
        Assert.True(before.Player!.Cash < cost && before.Player.Cash + before.Player.CreditLimit >= cost,
            $"setup: cash {before.Player.Cash}, line {before.Player.CreditLimit}, cost {cost}");
        // Execute, not Enqueue + RunTicks: since 2026-12-13 the estate's week of sales lands on the same first tick
        // and can refill the overdraft, which is beside the point here.
        sim.Execute(new BuildCommand(0, P, "manchester", "weaving_shed"));
        Assert.Contains(sim.Snapshot().Buildings, b => b.Firm == P && b.Type == "weaving_shed");
        Assert.True(sim.Snapshot().Player!.Cash < 0);
    }
}
