using IRGuild.Sim.Commands;

namespace IRGuild.Sim.Tests;

/// <summary>Span of control and agency loss (ADR-005).</summary>
public class ManagementTests
{
    private const string P = Simulation.PlayerFirmId;

    private static Simulation WithRoutes(int n, long qty = 1000)
    {
        var sim = new Simulation(TestData.Load(), 42, "merchant");
        for (int i = 0; i < n; i++)
            sim.Enqueue(new CreateRouteCommand(0, P, "liverpool", "manchester", "raw_cotton", qty, BuyAtOrigin: true, SellAtDestination: true));
        sim.StepMonth();
        return sim;
    }

    [Fact]
    public void FamilyRunsItsSpan_ThenHiresManagers()
    {
        int span = new Simulation(TestData.Load(), 42, "merchant").Data.Economy.FamilySpanOfControl;
        Assert.True(span > 0);
        var snap = WithRoutes(span + 2).Snapshot();
        Assert.Equal(span + 2, snap.Player!.Establishments);
        var mine = snap.Routes.Where(r => r.Firm == P).OrderBy(r => r.Id).ToList();
        Assert.All(mine.Take(span), r => Assert.False(r.Managed));
        Assert.All(mine.Skip(span), r => Assert.True(r.Managed));
        Assert.True(snap.Player.AgencyLossPermille > 0);
    }

    [Fact]
    public void AgencyLoss_GrowsWithSize_UpToTheCap()
    {
        var eco = new Simulation(TestData.Load(), 42, "merchant").Data.Economy;
        int span = eco.FamilySpanOfControl;
        int small = WithRoutes(span + 1).Snapshot().Player!.AgencyLossPermille;
        int large = WithRoutes(span + 3).Snapshot().Player!.AgencyLossPermille;
        int huge = WithRoutes(span * 20).Snapshot().Player!.AgencyLossPermille;
        Assert.True(large > small && small > 0, $"{small} {large}");
        Assert.Equal((int)(eco.AgencyLossCap * 1000).Round(), huge);
    }

    [Fact]
    public void ManagedRoute_LosesGoods_AndPaysAnAgent()
    {
        int span = new Simulation(TestData.Load(), 42, "merchant").Data.Economy.FamilySpanOfControl;
        var sim = WithRoutes(span + 1, qty: 4000);
        var mine = sim.Snapshot().Routes.Where(r => r.Firm == P).OrderBy(r => r.Id).ToList();
        Assert.True(mine[0].ShippedLastMonth > 0);
        Assert.True(mine[^1].ShippedLastMonth < mine[0].ShippedLastMonth,
            $"managed route shipped {mine[^1].ShippedLastMonth}, family route {mine[0].ShippedLastMonth}");

        var baseline = WithRoutes(span, qty: 4000);
        Assert.True(sim.Snapshot().Player!.Wages > baseline.Snapshot().Player!.Wages);
    }

    [Fact]
    public void AgencyLoss_IsConvexBeyondTheSpan()
    {
        // Each further managed establishment costs more than the last (Cem: harsh scaling beyond 4-5 works).
        var data = TestData.Load();
        Assert.True(data.Economy.AgencyLossExponent >= 2);
        var l = Enumerable.Range(0, 6).Select(m => Systems.Management.AgencyLoss(data, m)).ToList();
        Assert.Equal(IRGuild.Sim.Numerics.Fixed.Zero, l[0]);
        for (int m = 2; m < 6; m++)
            Assert.True(l[m] - l[m - 1] > l[m - 1] - l[m - 2] || l[m] == data.Economy.AgencyLossCap, $"m={m}");
    }
}
