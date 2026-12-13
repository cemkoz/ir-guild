using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.Systems;

namespace IRGuild.Sim.Tests;

/// <summary>ADR-025: depth-scaled spreads, the working-capital charge on stock, and the restart cost of idle works.</summary>
public class IntegrationFrictionTests
{
    private static int City(GameData d, string id) => d.Cities.Single(c => c.Id == id).Index;
    private static int Good(GameData d, string id) => d.Goods.Single(g => g.Id == id).Index;

    [Fact]
    public void Spread_IsWiderInAThinMarket_AndNarrowsToTheBaseInTheDeepest()
    {
        var d = TestData.Load();
        var sim = new Simulation(d, 1, "merchant");
        int ore = Good(d, "iron_ore");
        Fixed thin = Markets.Spread(d, sim.State, City(d, "newcastle"), ore);
        Fixed deep = Markets.Spread(d, sim.State, City(d, "birmingham"), ore);
        Assert.True(thin > deep, $"{thin} vs {deep}");
        Assert.Equal(d.Economy.BidAskSpread, deep);
        Assert.True(thin <= d.Economy.BidAskSpreadMax);
    }

    [Fact]
    public void BuyingThenSelling_InAThinMarket_LosesMoreThanInADeepOne()
    {
        var d = TestData.Load();
        var sim = new Simulation(d, 1, "merchant");
        var s = sim.State;
        int ore = Good(d, "iron_ore");
        double RoundTrip(int c)
        {
            long q = Math.Max(1, s.Stock[s.Ix(c, ore)] / 50);
            return 1.0 - (double)Markets.SaleRevenue(d, s, c, ore, q) / Markets.BuyCost(d, s, c, ore, q);
        }
        Assert.True(RoundTrip(City(d, "newcastle")) > RoundTrip(City(d, "birmingham")) + 0.05);
    }

    [Fact]
    public void Stock_IsChargedAtTheBankRate()
    {
        var d = TestData.Load();
        var with = new Simulation(d, 2, "merchant");
        var without = new Simulation(d, 2, "merchant");
        int c = City(d, "birmingham"), g = Good(d, "iron_ore");
        with.State.Firms[0].Inventory[with.State.Ix(c, g)] += 10_000;
        without.State.Firms[0].Inventory[without.State.Ix(c, g)] += 10_000;
        with.StepMonth();
        without.State.Firms[0].Inventory[without.State.Ix(c, g)] -= 10_000; // same month, no stock
        without.StepMonth();
        Assert.True(with.State.Firms[0].Cash < without.State.Firms[0].Cash, "holding stock costs interest");
    }

    [Fact]
    public void AiHouse_SellsStockNoWorksOrRouteOfItsNeeds()
    {
        // Stock left behind by a closed works or route used to sit for decades (and, with the carry charge, bleed the house).
        var d = TestData.Load();
        var sim = new Simulation(d, 1, "merchant", aiHouses: 8);
        var s = sim.State;
        var house = s.Firms.First(f => f.IsAi);
        int c = City(d, "london"), g = Good(d, "coal");
        Assert.DoesNotContain(s.Buildings, b => b.Firm == house.Index && b.City == c);
        house.Inventory[s.Ix(c, g)] += 500;
        long before = house.Inventory[s.Ix(c, g)];
        sim.StepMonth();
        Assert.True(house.Inventory[s.Ix(c, g)] < before, $"{house.Id} still holds {house.Inventory[s.Ix(c, g)]} of {before}");
    }
}
