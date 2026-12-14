using System.Text.Json;
using IRGuild.Sim.Commands;
using IRGuild.Sim.Trade;

namespace IRGuild.Sim.Tests;

/// <summary>ADR-027: paced selling, standing orders, Send orders on a surplus, sell-now discount, warehouse upkeep.</summary>
public class LogisticsTests
{
    private const string P = Simulation.PlayerFirmId;
    private static Simulation NewSim(string start = "merchant", ulong seed = 42) => new(TestData.Load(), seed, start);
    private static FirmSnapshot Player(Simulation s) => s.Snapshot().Player!;
    private static long Held(Simulation s, string city, string good) =>
        Player(s).Inventory.Where(i => i.City == city && i.Good == good).Sum(i => i.Quantity);
    private static long Offered(Simulation s, string city, string good) =>
        Player(s).OnOffer!.Where(i => i.City == city && i.Good == good).Sum(i => i.Quantity);

    [Fact]
    public void Offered_goods_sell_over_weeks_at_the_markets_pace_not_at_once()
    {
        var sim = NewSim();
        Assert.True(Logistics.Paced(sim.Data));
        sim.Enqueue(new BuyCommand(0, P, "manchester", "cotton_cloth", 1_000_000));
        sim.StepMonth();
        sim.RunTicks(1); // mid-week: the offer waits for the next weekly fill
        long held = Held(sim, "manchester", "cotton_cloth");
        Assert.True(held > 0);
        sim.Enqueue(new OfferCommand(sim.Tick, P, "manchester", "cotton_cloth", held));
        sim.RunTicks(1);
        Assert.Equal(held, Offered(sim, "manchester", "cotton_cloth"));
        var market = sim.Snapshot().Cities.First(c => c.Id == "manchester").Markets.First(m => m.Good == "cotton_cloth");
        Assert.True(market.OnOfferTotal >= held);
        long cap = market.AbsorptionPerWeek;
        Assert.True(cap > 0 && cap < held, $"the market takes {cap} a week of {held} offered");
        long cash0 = Player(sim).Cash;
        sim.RunTicks(GameClock.DaysPerWeek);
        long left = Offered(sim, "manchester", "cotton_cloth");
        // The shown figure is the 4-week average; the fill takes θ × max(last week's offtake, that average) (ADR-027).
        int ix = sim.State.Ix(sim.Data.CityIndex("manchester"), sim.Data.GoodIndex("cotton_cloth"));
        long fillCap = sim.Data.Economy.AbsorptionShare.MulRound(Logistics.AbsorptionBase(sim.State, ix, sim.State.OfftakeLastWeek[ix]));
        Assert.True(fillCap >= cap);
        Assert.InRange(held - left, 1, fillCap);
        Assert.True(Player(sim).Cash > cash0, "fills pay the bid");
        // Withdrawing puts the rest back in the warehouse.
        sim.Enqueue(new WithdrawOfferCommand(sim.Tick, P, "manchester", "cotton_cloth", left));
        sim.RunTicks(1);
        Assert.Equal(0, Offered(sim, "manchester", "cotton_cloth"));
        Assert.Equal(left, Held(sim, "manchester", "cotton_cloth"));
    }

    [Fact]
    public void Absorption_rides_out_a_week_when_nobody_draws_on_the_market()
    {
        var sim = NewSim();
        var s = sim.State;
        sim.StepMonth();
        int ix = s.Ix(sim.Data.CityIndex("manchester"), sim.Data.GoodIndex("cotton_yarn"));
        long avg = s.OfftakeAvg[ix];
        Assert.True(avg > 0, "a month of weaving draws on yarn");
        // A week in which background weavers pause: the fill is still sized on the moving average, not on nothing.
        Assert.Equal(avg, Logistics.AbsorptionBase(s, ix, 0));
        Assert.Equal(avg * 2, Logistics.AbsorptionBase(s, ix, avg * 2));
    }

    [Fact]
    public void A_floor_above_the_bid_sells_nothing()
    {
        var sim = NewSim();
        sim.Enqueue(new BuyCommand(0, P, "manchester", "cotton_yarn", 2000));
        sim.StepMonth();
        long held = Held(sim, "manchester", "cotton_yarn");
        long price = sim.Snapshot().Cities.First(c => c.Id == "manchester").Markets.First(m => m.Good == "cotton_yarn").PriceFarthings;
        sim.Enqueue(new OfferCommand(sim.Tick, P, "manchester", "cotton_yarn", held, Floor: price * 3));
        sim.RunTicks(GameClock.DaysPerMonth);
        Assert.Equal(held, Offered(sim, "manchester", "cotton_yarn"));
    }

    [Fact]
    public void Sell_now_takes_the_dealer_discount()
    {
        var sim = NewSim();
        sim.Enqueue(new BuyCommand(0, P, "manchester", "cotton_yarn", 2000));
        sim.StepMonth();
        long market = sim.QuoteSell("manchester", "cotton_yarn", 2000);
        long now = sim.QuoteSellNow("manchester", "cotton_yarn", 2000);
        Assert.Equal(market - sim.Data.Economy.DealerDiscount.MulRound(market), now);
        Assert.True(now < market);
    }

    [Fact]
    public void Keep_then_send_the_surplus_ships_only_what_is_over_the_threshold()
    {
        // Cem's example: Manchester keeps yarn; anything over 1,000 goes to Liverpool's warehouse.
        var sim = NewSim();
        sim.Enqueue(new BuyCommand(0, P, "manchester", "cotton_yarn", 3000));
        sim.StepMonth();
        long held = Held(sim, "manchester", "cotton_yarn");
        Assert.True(held > 1000);
        sim.Enqueue(new SetOrderCommand(sim.Tick, P, "manchester", "cotton_yarn", "keep", 1000));
        sim.Enqueue(new CreateRouteCommand(sim.Tick, P, "manchester", "liverpool", "cotton_yarn", 0, BuyAtOrigin: false,
            SellAtDestination: false, Threshold: 0));
        sim.RunTicks(1);
        var snap = Player(sim);
        Assert.Single(snap.Orders!);
        var route = sim.Snapshot().Routes.Single(r => r.Firm == P);
        Assert.Equal(0, route.Threshold);
        Assert.True(route.Priority > snap.Orders![0].Priority, "a new route runs after the firm's existing orders");
        sim.RunTicks(GameClock.DaysPerMonth * 2);
        Assert.Equal(1000, Held(sim, "manchester", "cotton_yarn"));
        Assert.Equal(held - 1000, Held(sim, "liverpool", "cotton_yarn"));
    }

    [Fact]
    public void Moving_an_order_below_the_route_lets_the_route_take_everything()
    {
        var sim = NewSim();
        sim.Enqueue(new BuyCommand(0, P, "manchester", "cotton_yarn", 3000));
        sim.StepMonth();
        long held = Held(sim, "manchester", "cotton_yarn");
        sim.Enqueue(new SetOrderCommand(sim.Tick, P, "manchester", "cotton_yarn", "keep", 1000));
        sim.Enqueue(new CreateRouteCommand(sim.Tick, P, "manchester", "liverpool", "cotton_yarn", 0, false, false, Threshold: 0));
        sim.RunTicks(1);
        long orderId = Player(sim).Orders![0].Id;
        sim.Enqueue(new MoveOrderCommand(sim.Tick, P, orderId, +1));
        sim.RunTicks(1);
        Assert.True(Player(sim).Orders![0].Priority > sim.Snapshot().Routes.Single(r => r.Firm == P).Priority);
        sim.RunTicks(GameClock.DaysPerMonth * 2);
        Assert.Equal(0, Held(sim, "manchester", "cotton_yarn"));
        Assert.Equal(held, Held(sim, "liverpool", "cotton_yarn"));
    }

    [Fact]
    public void Buy_up_to_tops_the_warehouse_up_within_its_cap()
    {
        var sim = NewSim();
        sim.Enqueue(new SetOrderCommand(0, P, "manchester", "cotton_yarn", "buy", 500));
        sim.RunTicks(GameClock.DaysPerMonth);
        Assert.Equal(500, Held(sim, "manchester", "cotton_yarn"));
        // A cap under the price buys nothing.
        sim.Enqueue(new SetOrderCommand(sim.Tick, P, "manchester", "raw_cotton", "buy", 500, PriceLimit: 1));
        sim.RunTicks(GameClock.DaysPerMonth);
        Assert.Equal(0, Held(sim, "manchester", "raw_cotton"));
    }

    [Fact]
    public void A_warehouse_away_from_your_works_pays_upkeep_and_can_be_enlarged()
    {
        var sim = NewSim();
        var e = sim.Data.Economy;
        sim.Enqueue(new BuyCommand(0, P, "manchester", "cotton_yarn", 500)); // the merchant has no works there: a warehouse
        sim.StepMonth();
        Assert.True(Held(sim, "manchester", "cotton_yarn") > 0);
        Assert.True(Player(sim).Storage >= e.WarehouseUpkeepPerMonthFarthings);
        var wh = Player(sim).Warehouses!.Single(w => w.City == "manchester");
        Assert.Equal(e.WarehouseBaseTonnes, wh.CapacityTonnes);
        sim.Enqueue(new ExpandWarehouseCommand(sim.Tick, P, "manchester"));
        sim.RunTicks(1);
        Assert.Equal(e.WarehouseBaseTonnes + e.WarehouseExpandTonnes, Player(sim).Warehouses!.Single(w => w.City == "manchester").CapacityTonnes);
    }

    [Fact]
    public void Commands_round_trip_and_replays_with_orders_agree()
    {
        SimCommand[] cmds =
        {
            new SetOrderCommand(3, P, "manchester", "cotton_yarn", "keep", 1000, Weeks: 2),
            new DeleteOrderCommand(3, P, 7),
            new MoveOrderCommand(3, P, 7, -1),
            new SetRouteOrderCommand(3, P, 9, 500, Threshold: 1000, OfferFloor: 120, MaxBuyPrice: 150),
            new OfferCommand(3, P, "manchester", "cotton_yarn", 100, 120),
            new WithdrawOfferCommand(3, P, "manchester", "cotton_yarn", 100),
            new ExpandWarehouseCommand(3, P, "liverpool"),
            new CreateRouteCommand(3, P, "manchester", "liverpool", "cotton_yarn", 0, false, true, Threshold: 1000, OfferFloor: 120),
        };
        foreach (var c in cmds) Assert.Equal(c, JsonSerializer.Deserialize<SimCommand>(JsonSerializer.Serialize(c)));

        string Run()
        {
            var sim = NewSim(seed: 7);
            sim.Enqueue(new BuyCommand(0, P, "manchester", "cotton_yarn", 3000));
            sim.Enqueue(new SetOrderCommand(0, P, "manchester", "cotton_yarn", "keep", 800));
            sim.Enqueue(new CreateRouteCommand(0, P, "manchester", "liverpool", "cotton_yarn", 0, false, true, Threshold: 0));
            sim.Enqueue(new SetOrderCommand(0, P, "liverpool", "cotton_yarn", "offer", 100, PriceLimit: 0));
            sim.RunTicks(GameClock.DaysPerMonth * 6);
            return sim.StateHash();
        }
        Assert.Equal(Run(), Run());
    }
}
