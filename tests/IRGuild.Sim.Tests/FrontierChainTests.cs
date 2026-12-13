using IRGuild.Sim.Commands;
using IRGuild.Sim.Data;
using IRGuild.Sim.Systems;

namespace IRGuild.Sim.Tests;

/// <summary>Chemicals, electricity, rubber and motor (ADR-019): goods that appear in a given year, goods that cannot be carried.</summary>
public class FrontierChainTests
{
    private const string P = Simulation.PlayerFirmId;
    private static GameData Data => TestData.Load();

    [Fact]
    public void Data_HasTheFrontierGoodsWorksAndThePort()
    {
        var d = Data;
        Assert.Equal(1882, d.Goods[d.GoodIndex("electricity")].FromYear);
        Assert.False(d.Goods[d.GoodIndex("electricity")].Tradable);
        Assert.Equal(1896, d.Goods[d.GoodIndex("motor_car")].FromYear);
        Assert.True(d.Goods[d.GoodIndex("soda")].Tradable);
        foreach (var t in new[] { "alkali_works", "power_station", "motor_works" })
            Assert.True(d.Technology.MethodsOf[d.BuildingTypeIndex(t)].Length >= 2, t);
        var para = d.Cities[d.CityIndex("para")];
        Assert.True(para.Abroad);
        Assert.False(para.HasMarket[d.GoodIndex("grain")]); // abroad ports may leave out consumer goods
        Assert.Contains(d.Links, l => d.Cities[l.CityA].Id == "liverpool" && d.Cities[l.CityB].Id == "para");
    }

    [Fact]
    public void BeforeItsYear_AGoodIsNotEatenTradedOrPriced_ThenItsMarketsOpenAtTarget()
    {
        var d = Data;
        var sim = new Simulation(d, 5, "merchant");
        var s = sim.State;
        int el = d.GoodIndex("electricity"), london = d.CityIndex("london");
        int ix = s.Ix(london, el);
        long stock0 = s.Stock[ix];
        sim.RunTicks(Simulation.TicksPerYear);
        Assert.Equal(stock0, s.Stock[ix]);
        Assert.Equal(d.Goods[el].BasePriceFarthings, s.PriceFarthings[ix]);
        sim.Execute(new BuyCommand(s.Tick, P, "london", "electricity", 1));
        Assert.Contains(sim.Snapshot().Events, e => e.Message.Contains("not made or sold before 1882"));
        sim.Execute(new BuildCommand(s.Tick, P, "london", "power_station"));
        Assert.DoesNotContain(s.Buildings, b => d.BuildingTypes[b.Type].Id == "power_station");

        // January 1882: every market for it opens at its target stock.
        s.Tick = (long)(1882 - d.Economy.StartYear) * GameClock.DaysPerYear;
        s.Stock[ix] = 0;
        EconomySystems.Annual(d, s);
        Assert.Equal(Markets.TargetStock(d, s, london, el), s.Stock[ix]);
        Assert.True(s.Introduced(d, el));
    }

    [Fact]
    public void ANonTradableGood_HasNoPath_AndNoRoute()
    {
        var d = Data;
        var sim = new Simulation(d, 5, "merchant");
        int el = d.GoodIndex("electricity");
        Assert.False(Transport.Path(d, sim.State, d.CityIndex("manchester"), d.CityIndex("liverpool"), el).Reachable);
        Assert.True(Transport.Path(d, sim.State, d.CityIndex("manchester"), d.CityIndex("liverpool"), d.GoodIndex("soda")).Reachable);
        sim.Execute(new CreateRouteCommand(sim.State.Tick, P, "manchester", "liverpool", "electricity", 10, true, true));
        Assert.Empty(sim.State.Routes);
        Assert.Contains(sim.Snapshot().Events, e => e.Message.Contains("cannot be carried"));
    }
}
