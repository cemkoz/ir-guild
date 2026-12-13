using IRGuild.Sim.Commands;

namespace IRGuild.Sim.Tests;

/// <summary>ADR-029: a player's works runs at the staffing set by hand; it never switches itself on and off.</summary>
public class StaffingTests
{
    private const string P = Simulation.PlayerFirmId;

    private static (Simulation sim, long id) OneMill()
    {
        var sim = new Simulation(TestData.Load(), 1, "merchant");
        sim.State.Firms[0].Cash += 9_600_000;
        sim.Execute(new BuildCommand(sim.Tick, P, "manchester", "spinning_mill", "riverside-1"));
        var b = sim.Snapshot().Buildings.Single(x => x.Firm == P);
        Assert.Equal(100, b.StaffPercent);
        return (sim, b.Id);
    }

    [Fact]
    public void PlayerWorks_NeverIdlesItselfForPrice()
    {
        var (sim, id) = OneMill();
        for (int m = 0; m < 36; m++)
        {
            sim.StepMonth();
            Assert.NotEqual("Unprofitable", sim.Snapshot().Buildings.Single(x => x.Id == id).Status);
        }
    }

    [Fact]
    public void HalfStaff_HalvesCapacityInUse_AndWages()
    {
        var (full, idF) = OneMill();
        var (half, idH) = OneMill();
        half.Execute(new SetStaffingCommand(half.Tick, P, idH, 50));
        full.StepMonth(); half.StepMonth();
        long wf = full.Snapshot().Buildings.Single(x => x.Id == idF).RecentAccounts![^1].Wages;
        long wh = half.Snapshot().Buildings.Single(x => x.Id == idH).RecentAccounts![^1].Wages;
        Assert.InRange(wh, wf / 2 - wf / 20, wf / 2 + wf / 20);
        long bf = full.Snapshot().Buildings.Single(x => x.Id == idF).BatchesLastMonth;
        long bh = half.Snapshot().Buildings.Single(x => x.Id == idH).BatchesLastMonth;
        Assert.True(bh <= bf / 2 + 1, $"{bh} vs {bf}");
    }

    [Fact]
    public void Unstaffed_PaysNoWages_AndRestaffingCostsTheRestart()
    {
        var (sim, id) = OneMill();
        sim.Execute(new SetStaffingCommand(sim.Tick, P, id, 0));
        sim.StepMonth();
        var b = sim.Snapshot().Buildings.Single(x => x.Id == id);
        Assert.Equal("Unstaffed", b.Status);
        Assert.Equal(0, b.BatchesLastMonth);
        Assert.Equal(0, b.RecentAccounts![^1].Wages);
        long cash = sim.State.Firms[0].Cash;
        sim.Execute(new SetStaffingCommand(sim.Tick, P, id, 100));
        Assert.True(sim.State.Firms[0].Cash < cash, "taking the hands back on is free");
    }

    [Fact]
    public void AiHouses_AndBadLevels_AreRejected()
    {
        var sim = new Simulation(TestData.Load(), 1, "merchant", aiHouses: 4);
        for (int m = 0; m < 24 && !sim.Snapshot().Buildings.Any(b => b.Firm != P); m++) sim.StepMonth();
        var ai = sim.Snapshot().Buildings.First(b => b.Firm != P);
        sim.Execute(new SetStaffingCommand(sim.Tick, ai.Firm, ai.Id, 0));
        Assert.Equal(100, sim.Snapshot().Buildings.Single(b => b.Id == ai.Id).StaffPercent);
        var (own, id) = OneMill();
        own.Execute(new SetStaffingCommand(own.Tick, P, id, 120));
        Assert.Equal(100, own.Snapshot().Buildings.Single(b => b.Id == id).StaffPercent);
    }
}
