using System.Linq;
using IRGuild.Sim.Commands;
using IRGuild.Sim.Trade;
using Xunit;

namespace IRGuild.Sim.Tests;

/// <summary>A works' inputs come first from what the firm's own works in the same town make (own supply), before the market.</summary>
public class OwnSupplyTests
{
    private const string P = Simulation.PlayerFirmId;

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_weaving_shed_uses_the_yarn_its_own_spinning_mill_makes_next_door(bool millFirst)
    {
        var sim = new Simulation(TestData.Load(), 7);
        // Build order sets the order works run in each week: the shed built first runs before the mill has spun.
        foreach (var t in millFirst ? new[] { "spinning_mill", "weaving_shed" } : new[] { "weaving_shed", "spinning_mill" })
            sim.Execute(new BuildCommand(sim.Tick, P, "manchester", t));
        long shed = sim.Snapshot().Buildings.Last(b => b.Firm == P && b.Type == "weaving_shed").Id;
        for (int m = 0; m < 4; m++) sim.StepMonth();
        var w = sim.Snapshot().Buildings.First(b => b.Id == shed).RecentAccounts![^1];
        Assert.True(w.InputUnitsUsed > 0, "the shed wove");
        // The mill makes ~1,800 lb of yarn a month against the shed's ~2,000: most of the shed's yarn should be its own.
        Assert.True(w.InputUnitsBought * 2 < w.InputUnitsUsed, $"bought {w.InputUnitsBought} of {w.InputUnitsUsed} used");
    }

    [Fact]
    public void A_mill_whose_yarn_its_own_shed_weaves_is_not_written_down_as_unsold()
    {
        // Honest books write off output a selling works leaves unsold; yarn the firm's own shed used next door was not unsold.
        var sim = new Simulation(TestData.Load(), 7);
        sim.Execute(new BuildCommand(sim.Tick, P, "manchester", "spinning_mill"));
        sim.Execute(new BuildCommand(sim.Tick, P, "manchester", "weaving_shed"));
        long mill = sim.Snapshot().Buildings.Last(b => b.Firm == P && b.Type == "spinning_mill").Id;
        long profit = 0;
        for (int m = 0; m < 6; m++) { sim.StepMonth(); profit += sim.Snapshot().Buildings.First(b => b.Id == mill).ProfitLastMonth; }
        Assert.True(profit > 0, $"the mill's six months' profit is {profit} farthings");
    }

    [Fact]
    public void A_works_takes_its_firms_own_goods_back_off_offer_before_buying_them()
    {
        var sim = new Simulation(TestData.Load(), 7);
        sim.Execute(new BuyCommand(sim.Tick, P, "manchester", "cotton_yarn", 4000));
        sim.RunTicks(1);
        long held = sim.Snapshot().Player!.Inventory.Where(i => i.City == "manchester" && i.Good == "cotton_yarn").Sum(i => i.Quantity);
        Assert.True(held > 0);
        sim.Execute(new OfferCommand(sim.Tick, P, "manchester", "cotton_yarn", held, Floor: 1_000_000)); // priced out: it never fills
        sim.Execute(new BuildCommand(sim.Tick, P, "manchester", "weaving_shed"));
        long shed = sim.Snapshot().Buildings.Last(b => b.Firm == P && b.Type == "weaving_shed").Id;
        sim.StepMonth();
        sim.StepMonth();
        var w = sim.Snapshot().Buildings.First(b => b.Id == shed).RecentAccounts![^1];
        Assert.True(w.InputUnitsUsed > w.InputUnitsBought, $"bought {w.InputUnitsBought} of {w.InputUnitsUsed} used");
    }
}
