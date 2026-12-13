using IRGuild.Sim.Commands;

namespace IRGuild.Sim.Tests;

/// <summary>Transport eras, freight classes and shared capacity (ADR-007).</summary>
public class TransportTests
{
    private const string P = Simulation.PlayerFirmId;
    private static LinkSnapshot Link(WorldSnapshot s, string a, string b) =>
        s.Links!.Single(l => (l.CityA == a && l.CityB == b) || (l.CityA == b && l.CityB == a));

    [Fact]
    public void Railway_ReplacesTheWaterway_WhenItsLineOpens()
    {
        var d = TestData.Load();
        var sim = new Simulation(d, 42, "merchant");
        var before = Link(sim.Snapshot(), "liverpool", "manchester");
        Assert.Equal("river_canal", before.Mode);
        Assert.Equal(1830, before.NextEraYear);
        // The era waits for the Liverpool and Manchester Railway (ADR-022); hands-off it opens within a few years of 1830.
        int lm = d.Lines!.ProjectIndex("liverpool_manchester_railway");
        while (sim.State.Lines.Stage[lm] != IRGuild.Sim.Lines.LineStage.Open && sim.State.Year(d) < 1840) sim.StepMonth();
        Assert.InRange(sim.State.Lines.OpenedYear[lm], 1826, 1836);
        var after = Link(sim.Snapshot(), "liverpool", "manchester");
        Assert.Equal("rail", after.Mode);
        Assert.True(after.LagDays < before.LagDays);
        Assert.Contains(sim.Snapshot().Events, e => e.Message.Contains("Liverpool and Manchester Railway"));
    }

    [Fact]
    public void Bulk_TravelsCheaperThanMerchandise()
    {
        var l = Link(new Simulation(TestData.Load(), 42, "merchant").Snapshot(), "birmingham", "london");
        Assert.True(l.BulkFarthingsPerTonne < l.MerchandiseFarthingsPerTonne);
    }

    [Fact]
    public void Route_IsLimitedByLinkCapacity_AndArrivesInDays()
    {
        var sim = new Simulation(TestData.Load(), 42, "merchant");
        long cap = Link(sim.Snapshot(), "manchester", "sheffield").CapacityTonnesPerMonth;
        // Far more grain (≈0.22 t per quarter) than the turnpike can carry in a month.
        long quarters = cap * 20;
        sim.Enqueue(new CreateRouteCommand(0, P, "manchester", "sheffield", "grain", quarters, BuyAtOrigin: true, SellAtDestination: false));
        sim.StepMonth();
        var snap = sim.Snapshot();
        var r = snap.Routes.Single(x => x.Firm == P);
        double tonnes = r.ShippedLastMonth * 0.218;
        Assert.True(tonnes <= cap * 1.01, $"shipped {tonnes:F0} t over a {cap} t/month road");
        Assert.True(r.ShippedLastMonth > 0);
        Assert.True(r.LagDays is >= 1 and < 28);
    }

    [Fact]
    public void Congestion_RaisesFreight_AboveTheThreshold()
    {
        var sim = new Simulation(TestData.Load(), 42, "merchant");
        long cap = Link(sim.Snapshot(), "manchester", "sheffield").CapacityTonnesPerMonth;
        sim.Enqueue(new CreateRouteCommand(0, P, "manchester", "sheffield", "grain", cap * 20, BuyAtOrigin: true, SellAtDestination: false));
        sim.RunTicks(1); // week 1's shipments have used the road
        Assert.True(Link(sim.Snapshot(), "manchester", "sheffield").CongestionPermille > 1000);
    }
}
