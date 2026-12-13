using IRGuild.Sim.Data;
using IRGuild.Sim.Hashing;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.Systems;

namespace IRGuild.Sim.Tests;

/// <summary>Petroleum, dyes, magnetos and telephones (ADR-020), and how goods that come in after 1770 grow.</summary>
public class LateGoodsTests
{
    private static GameData Data => TestData.Load();

    [Fact]
    public void Data_HasTheLateGoodsAndWorks()
    {
        var d = Data;
        Assert.Equal(1862, d.Goods[d.GoodIndex("petroleum")].FromYear);
        Assert.Equal(1857, d.Goods[d.GoodIndex("dyestuff")].FromYear);
        Assert.Equal(1896, d.Goods[d.GoodIndex("magneto")].FromYear);
        var tel = d.Goods[d.GoodIndex("telephony")];
        Assert.Equal(1879, tel.FromYear);
        Assert.False(tel.Tradable);
        foreach (var t in new[] { "dye_works", "telephone_exchange" })
            Assert.True(d.Technology.MethodsOf[d.BuildingTypeIndex(t)].Length >= 2, t);
        Assert.Contains(d.BuildingTypes, b => b.Id == "magneto_works");
        // Motor cars take a magneto each.
        var car = d.Recipes.First(r => r.Id == "build_motor_car");
        Assert.Contains(car.Inputs, i => i.Good == d.GoodIndex("magneto"));
        foreach (var c in new[] { "london", "manchester", "birmingham", "liverpool", "sheffield", "newcastle" })
            Assert.Contains(d.Cities[d.CityIndex(c)].Industries, i => d.Recipes[i.Recipe].Id == "run_telephone_exchange");
    }

    [Fact]
    public void ALateGood_GrowsWithItsTownFromItsIntroduction_And_ItsMarketsDeepenWithDemand()
    {
        var d = Data;
        var sim = new Simulation(d, 5, "merchant");
        var s = sim.State;
        int tel = d.GoodIndex("telephony"), grain = d.GoodIndex("grain"), london = d.CityIndex("london");
        int ixT = s.Ix(london, tel), ixG = s.Ix(london, grain);
        long pop1770 = d.Cities[london].Population1770;
        Assert.Equal(pop1770, s.IntroPopulation[ixT]);

        s.Tick = (long)(1879 - d.Economy.StartYear) * GameClock.DaysPerYear;
        s.Population[london] = pop1770 * 3;
        EconomySystems.Annual(d, s);
        Assert.Equal(s.Population[london], s.IntroPopulation[ixT]); // counts from now
        Assert.Equal(pop1770, s.IntroPopulation[ixG]);              // 1770 goods unchanged
        Assert.Equal(Fixed.One, s.GrowthFactor(d, london, tel));
        Assert.Equal(s.GrowthFactor(d, london), s.GrowthFactor(d, london, grain));
        Assert.Equal(d.Cities[london].TargetStock[tel], Markets.TargetStock(d, s, london, tel));

        // Depth follows the demand trend for a late good, not for a 1770 good.
        long grainTarget = Markets.TargetStock(d, s, london, grain);
        s.DemandTrend[ixT] = Fixed.FromInt(10);
        s.DemandTrend[ixG] = Fixed.FromInt(10);
        Assert.Equal(10 * d.Cities[london].TargetStock[tel], Markets.TargetStock(d, s, london, tel));
        Assert.Equal(grainTarget, Markets.TargetStock(d, s, london, grain));
    }

    [Fact]
    public void IntroPopulation_IsHashed()
    {
        var d = Data;
        var s = new Simulation(d, 5, "merchant").State;
        string h = StateHasher.Hash(s);
        s.IntroPopulation[0] += 1;
        Assert.NotEqual(h, StateHasher.Hash(s));
    }
}
