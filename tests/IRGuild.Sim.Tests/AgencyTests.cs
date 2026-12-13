using IRGuild.Sim.Commands;
using IRGuild.Sim.Data;
using IRGuild.Sim.Trade;

namespace IRGuild.Sim.Tests;

/// <summary>Overseas agencies (ADR-024): trading at a port abroad needs your own agent there.</summary>
public class AgencyTests
{
    private const string P = Simulation.PlayerFirmId;

    [Fact]
    public void WithoutAnAgency_PortsAbroadAreClosedToYou()
    {
        var d = TestData.Load();
        var sim = new Simulation(d, 1, "merchant");
        sim.Enqueue(new CreateRouteCommand(0, P, "manchester", "new_york", "cotton_cloth", 100, true, true));
        sim.Enqueue(new BuyCommand(0, P, "new_york", "raw_cotton", 10));
        sim.Enqueue(new CreateRouteCommand(0, P, "manchester", "london", "cotton_cloth", 100, true, true)); // home: no agent needed
        sim.RunTicks(1);
        var me = sim.Snapshot().Player!;
        Assert.DoesNotContain(sim.Snapshot().Routes, r => r.To == "new_york");
        Assert.Contains(sim.Snapshot().Routes, r => r.To == "london");
        Assert.DoesNotContain(me.Inventory, i => i.City == "new_york" && i.Quantity > 0);
        Assert.Empty(me.Agencies!);
    }

    [Fact]
    public void AnAgency_CostsItsFee_AndUpkeep_AndOpensThePort()
    {
        var d = TestData.Load();
        var sim = new Simulation(d, 1, "merchant");
        long cash0 = sim.State.Firms[0].Cash;
        sim.Enqueue(new OpenAgencyCommand(0, P, "new_york"));
        sim.Enqueue(new OpenAgencyCommand(0, P, "london")); // rejected: home town
        sim.RunTicks(1);
        var f = sim.State.Firms.First(x => x.Id == P);
        Assert.Equal(new[] { "new_york" }, sim.Snapshot().Player!.Agencies);
        Assert.Equal(cash0 - d.Economy.AgencyFeeFarthings, f.Cash);
        sim.Enqueue(new CreateRouteCommand(sim.State.Tick, P, "manchester", "new_york", "cotton_cloth", 100, true, true));
        sim.StepMonth();
        Assert.Contains(sim.Snapshot().Routes, r => r.To == "new_york");
        Assert.True(f.LastMonth.Carriage >= d.Economy.AgencyUpkeepPerMonthFarthings);

        // Closing it ends the routes there.
        sim.Enqueue(new CloseAgencyCommand(sim.State.Tick, P, "new_york"));
        sim.RunTicks(1);
        Assert.DoesNotContain(sim.Snapshot().Routes, r => r.To == "new_york" && r.Firm == P);
        Assert.Empty(sim.Snapshot().Player!.Agencies!);
    }

    [Fact]
    public void TheAgentTakesItsCommission_OnPurchasesAbroad_NotAtHome()
    {
        // ADR-024 addendum (uk_overseas_merchant_agency_costs_1800): 2.5% at New York, 5% at Bombay, nothing at home.
        var d = TestData.Load();
        Assert.Equal(Numerics.Fixed.FromDecimal(0.025m), d.Cities[d.CityIndex("new_york")].AgencyCommission);
        Assert.Equal(Numerics.Fixed.FromDecimal(0.05m), d.Cities[d.CityIndex("bombay")].AgencyCommission);
        var sim = new Simulation(d, 1, "merchant");
        sim.Enqueue(new OpenAgencyCommand(0, P, "new_york"));
        sim.RunTicks(1);
        var f = sim.State.Firms.First(x => x.Id == P);
        long cash0 = f.Cash, carriage0 = f.CarriageThisMonth, bought0 = f.PurchasesThisMonth;
        sim.Enqueue(new BuyCommand(sim.State.Tick, P, "new_york", "grain", 10));
        sim.RunTicks(1);
        long cost = f.PurchasesThisMonth - bought0, commission = f.CarriageThisMonth - carriage0;
        Assert.True(cost > 0);
        Assert.Equal(Numerics.Fixed.FromDecimal(0.025m).MulRound(cost), commission);
        Assert.Equal(cash0 - cost - commission, f.Cash);

        long carriage1 = f.CarriageThisMonth;
        sim.Enqueue(new BuyCommand(sim.State.Tick, P, "london", "grain", 10));
        sim.RunTicks(1);
        Assert.Equal(carriage1, f.CarriageThisMonth);
    }

    [Fact]
    public void AiTradingHouses_OpenAgenciesWhereTheyTrade()
    {
        // Overseas ventures are rare and seed-dependent (the first is around 1805-1830), so watch two seeds for 60 years.
        var d = TestData.Load();
        bool seen = false;
        foreach (ulong seed in new ulong[] { 1, 2 })
        {
            var sim = new Simulation(d, seed, "merchant");
            var s = sim.State;
            for (int y = 0; y < 60; y++)
            {
                sim.RunTicks(Simulation.TicksPerYear);
                foreach (var r in s.Routes.Where(r => s.Firms[r.Firm].IsAi))
                    foreach (int c in new[] { r.From, r.To })
                        Assert.True(Agencies.MayTrade(d, s.Firms[r.Firm], c), $"{s.Firms[r.Firm].Id} trades at {d.Cities[c].Id} without an agent");
                seen |= s.Firms.Any(f => f.IsAi && f.Agencies.Any(a => a));
            }
        }
        Assert.True(seen, "no AI house ever opened an agency");
    }

    [Fact]
    public void Agencies_AreHashed()
    {
        var sim = new Simulation(TestData.Load(), 2, "merchant");
        string h = sim.StateHash();
        sim.State.Firms[0].Agencies[sim.Data.CityIndex("new_york")] = true;
        Assert.NotEqual(h, sim.StateHash());
    }
}
