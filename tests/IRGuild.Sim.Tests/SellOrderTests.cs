using System.Linq;
using IRGuild.Sim.Commands;
using IRGuild.Sim.Trade;
using Xunit;

namespace IRGuild.Sim.Tests;

/// <summary>ADR-038: selling a works' output is a standing "sell surplus here" order on the warehouse, not a switch on the works.</summary>
public class SellOrderTests
{
    private const string P = Simulation.PlayerFirmId;
    private static FirmSnapshot Player(Simulation s) => s.Snapshot().Player!;
    private static long Held(Simulation s, string city, string good) =>
        Player(s).Inventory.Where(i => i.City == city && i.Good == good).Sum(i => i.Quantity);
    private static long Offered(Simulation s, string city, string good) =>
        Player(s).OnOffer!.Where(i => i.City == city && i.Good == good).Sum(i => i.Quantity);
    private static OrderSnapshot? SellOrder(Simulation s, string city, string good) =>
        Player(s).Orders!.SingleOrDefault(o => o.Kind == "sell" && o.City == city && o.Good == good);

    private static (Simulation sim, long mill) MillInManchester()
    {
        var sim = new Simulation(TestData.Load(), 7);
        sim.Execute(new BuildCommand(sim.Tick, P, "manchester", "spinning_mill"));
        return (sim, sim.Snapshot().Buildings.Last(b => b.Firm == P && b.Type == "spinning_mill").Id);
    }

    [Fact]
    public void A_new_works_gets_one_sell_surplus_order_per_output_holding_a_month_of_own_use()
    {
        var (sim, mill) = MillInManchester();
        var o = SellOrder(sim, "manchester", "cotton_yarn");
        Assert.NotNull(o);
        Assert.Equal(Logistics.DefaultSellHoldWeeks, o!.Weeks);
        Assert.Equal(0, o.PriceLimit);
        Assert.Equal(0, o.Holding); // no works of ours uses yarn here yet
        Assert.True(sim.Snapshot().Buildings.First(b => b.Id == mill).AutoSellOutputs);
        // A weaving shed next door: the order now holds a month of its yarn back. A second mill adds no second order.
        sim.Execute(new BuildCommand(sim.Tick, P, "manchester", "weaving_shed"));
        sim.Execute(new BuildCommand(sim.Tick, P, "manchester", "spinning_mill"));
        o = SellOrder(sim, "manchester", "cotton_yarn");
        Assert.Equal(2000, o!.Holding); // 200 batches × 10 lb a month
        sim.StepMonth();
        Assert.True(Offered(sim, "manchester", "cotton_yarn") + Player(sim).Sales > 0, "the surplus over the shed's use sells");
    }

    [Fact]
    public void Without_a_sell_order_a_works_output_stays_in_the_warehouse()
    {
        var (sim, mill) = MillInManchester();
        sim.Execute(new DeleteOrderCommand(sim.Tick, P, SellOrder(sim, "manchester", "cotton_yarn")!.Id));
        Assert.False(sim.Snapshot().Buildings.First(b => b.Id == mill).AutoSellOutputs);
        sim.StepMonth();
        Assert.Equal(0, Offered(sim, "manchester", "cotton_yarn"));
        Assert.True(Held(sim, "manchester", "cotton_yarn") > 0);
    }

    [Fact]
    public void The_old_automation_switch_adds_and_removes_the_sell_order()
    {
        var (sim, mill) = MillInManchester();
        sim.Execute(new SetBuildingAutomationCommand(sim.Tick, P, mill, true, false));
        Assert.Null(SellOrder(sim, "manchester", "cotton_yarn"));
        sim.Execute(new SetBuildingAutomationCommand(sim.Tick, P, mill, true, true));
        Assert.NotNull(SellOrder(sim, "manchester", "cotton_yarn"));
        Assert.Single(Player(sim).Orders!);
    }

    [Fact]
    public void A_send_route_set_up_after_the_works_still_takes_the_surplus_first()
    {
        // Sell orders run after every other order and route, whatever their place in the list.
        var (sim, _) = MillInManchester();
        sim.Execute(new CreateRouteCommand(sim.Tick, P, "manchester", "liverpool", "cotton_yarn", 0, BuyAtOrigin: false,
            SellAtDestination: false, Threshold: 0));
        sim.StepMonth();
        sim.StepMonth();
        Assert.Equal(0, Offered(sim, "manchester", "cotton_yarn"));
        Assert.True(Held(sim, "liverpool", "cotton_yarn") > 0);
    }

    [Fact]
    public void A_sell_order_holds_back_its_amount()
    {
        var (sim, _) = MillInManchester();
        var o = SellOrder(sim, "manchester", "cotton_yarn")!;
        sim.Execute(new SetOrderCommand(sim.Tick, P, "manchester", "cotton_yarn", "sell", 500, Weeks: 0, OrderId: o.Id));
        sim.StepMonth();
        Assert.Equal(500, SellOrder(sim, "manchester", "cotton_yarn")!.Holding);
        Assert.InRange(Held(sim, "manchester", "cotton_yarn"), 500, 500 + 1800 / 4 + 10); // ≤ one week's spinning over the hold
    }
}
