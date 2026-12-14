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
    public void AiHouses_TradeOnlyWhereTheyMay()
    {
        // Rivals are producers only since the trading houses left (ADR-015 amendment); their sell routes must still keep to
        // towns where they may trade. Two seeds, 60 years.
        var d = TestData.Load();
        foreach (ulong seed in new ulong[] { 1, 2 })
        {
            var sim = new Simulation(d, seed, "merchant", aiHouses: 6); // every house
            var s = sim.State;
            for (int y = 0; y < 60; y++)
            {
                sim.RunTicks(Simulation.TicksPerYear);
                foreach (var r in s.Routes.Where(r => s.Firms[r.Firm].IsAi))
                    foreach (int c in new[] { r.From, r.To })
                        Assert.True(Agencies.MayTrade(d, s.Firms[r.Firm], c), $"{s.Firms[r.Firm].Id} trades at {d.Cities[c].Id} without an agent");
            }
        }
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
