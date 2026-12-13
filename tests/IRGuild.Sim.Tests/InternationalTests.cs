using IRGuild.Sim.Commands;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.Systems;

namespace IRGuild.Sim.Tests;

/// <summary>Foreign ports, chartered monopolies, sea losses and insurance (ADR-008).</summary>
public class InternationalTests
{
    private const string P = Simulation.PlayerFirmId;

    [Fact]
    public void ForeignPorts_AreAbroad_AndHaveMarkets()
    {
        var snap = new Simulation(TestData.Load(), 42, "merchant").Snapshot();
        foreach (var id in new[] { "us_south", "new_york", "hamburg", "bombay", "canton" })
        {
            var c = snap.Cities.Single(x => x.Id == id);
            Assert.True(c.Abroad);
            Assert.NotNull(c.Region);
            Assert.Contains(c.Markets, m => m.HasMarket);
        }
        Assert.DoesNotContain(snap.Cities.Where(c => !c.Abroad), c => c.Region == "India");
    }

    [Fact]
    public void EastIndiaCompany_ClosesLondonBombay_ToPrivateTrade()
    {
        var sim = new Simulation(TestData.Load(), 42, "merchant");
        sim.Enqueue(new IRGuild.Sim.Trade.OpenAgencyCommand(0, P, "bombay")); // ADR-024
        sim.Enqueue(new CreateRouteCommand(0, P, "manchester", "bombay", "cotton_cloth", 1000, BuyAtOrigin: true, SellAtDestination: true));
        sim.StepMonth();
        var r = sim.Snapshot().Routes.Single(x => x.Firm == P && x.To == "bombay");
        Assert.Equal(0, r.ShippedLastMonth);
        Assert.NotNull(r.ClosedBecause);
        Assert.Contains("East India Company", r.ClosedBecause);
        var london = sim.Snapshot().Links!.Single(l => (l.CityA == "london" && l.CityB == "bombay") || (l.CityA == "bombay" && l.CityB == "london"));
        Assert.False(london.PrivateTrade);
        Assert.Equal(1814, london.NextEraYear);
    }

    [Fact]
    public void InsuredAtlanticRoute_PaysAPremium()
    {
        var sim = new Simulation(TestData.Load(), 42, "merchant");
        sim.Enqueue(new IRGuild.Sim.Trade.OpenAgencyCommand(0, P, "new_york")); // ADR-024
        sim.Enqueue(new CreateRouteCommand(0, P, "manchester", "new_york", "cotton_cloth", 2000, BuyAtOrigin: true, SellAtDestination: true, Insured: true));
        sim.StepMonth();
        var snap = sim.Snapshot();
        var r = snap.Routes.Single(x => x.Firm == P && x.To == "new_york");
        Assert.True(r.ShippedLastMonth > 0);
        Assert.True(r.Insured);
        Assert.True(r.LossPermille > 0);
        Assert.True(snap.Firms.Single(f => f.Id == P).Insurance > 0, "an insured voyage costs a premium");
    }

    [Fact]
    public void LossDraws_MatchTheRate_AndAreDeterministic()
    {
        var sim = new Simulation(TestData.Load(), 42, "merchant");
        var rate = Fixed.FromDecimal(0.3m);
        int lost = 0;
        for (int f = 0; f < 2000; f++) if (Transport.DrawLoss(sim.State, rate, f, 0, 1, 2)) lost++;
        Assert.InRange(lost, 520, 680);
        int again = 0;
        for (int f = 0; f < 2000; f++) if (Transport.DrawLoss(sim.State, rate, f, 0, 1, 2)) again++;
        Assert.Equal(lost, again);
        Assert.False(Transport.DrawLoss(sim.State, Fixed.Zero, 0, 0, 1, 2));
    }
}
