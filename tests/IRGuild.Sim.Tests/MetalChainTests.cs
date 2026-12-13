using System.Text.Json.Nodes;
using IRGuild.Sim.Data;
using IRGuild.Sim.Hashing;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.Systems;
using IRGuild.Sim.Tech;

namespace IRGuild.Sim.Tests;

/// <summary>Bar iron, steel and engineering (ADR-018): methods that change input goods, fractional final demand, output counters.</summary>
public class MetalChainTests
{
    private static GameData Data => TestData.Load();

    [Fact]
    public void Data_HasTheChainGoodsWorksAndMethods()
    {
        var d = Data;
        foreach (var g in new[] { "bar_iron", "steel", "machinery" }) Assert.True(d.GoodIndex(g) >= 0);
        foreach (var t in new[] { "iron_forge", "steelworks", "engineering_works" })
            Assert.True(d.Technology.MethodsOf[d.BuildingTypeIndex(t)].Length >= 3, t);
    }

    [Fact]
    public void Methods_MayTakeOtherInputGoods_AndBackgroundIndustryUsesTheUnion()
    {
        var d = Data;
        var tech = d.Technology;
        int steel = d.BuildingTypeIndex("steelworks");
        var goods = tech.InputGoods[steel].Select(g => d.Goods[g].Id).ToArray();
        Assert.Equal(new[] { "bar_iron", "coal", "pig_iron" }, goods);
        int pig = Array.IndexOf(goods, "pig_iron"), bar = Array.IndexOf(goods, "bar_iron");
        int crucible = tech.MethodIndex("crucible_cast_steel"), bessemer = tech.MethodIndex("bessemer_converter");
        Assert.Equal(0, tech.MethodInputs[crucible][pig]);
        Assert.Equal(0, tech.MethodInputs[bessemer][bar]);

        // Sheffield's background steel takes bar iron in 1770 and pig iron once converters have the trade.
        var s = new Simulation(d, 3, "merchant").State;
        int sheffield = d.CityIndex("sheffield");
        Assert.Equal(Fixed.Zero, Technology.InputPerBatch(d, s, steel, sheffield, pig));
        Assert.Equal(Fixed.FromInt(5), Technology.InputPerBatch(d, s, steel, sheffield, bar));
        foreach (int k in tech.MethodsOf[steel]) s.Technology.Share[k] = Fixed.Zero;
        s.Technology.Share[bessemer] = Fixed.One;
        Assert.Equal(Fixed.FromInt(6), Technology.InputPerBatch(d, s, steel, sheffield, pig));
        Assert.Equal(Fixed.Zero, Technology.InputPerBatch(d, s, steel, sheffield, bar));
    }

    [Fact]
    public void FractionalFinalDemand_IsConsumed()
    {
        var d = Data;
        int steel = d.GoodIndex("steel"), london = d.CityIndex("london");
        Assert.Equal(Fixed.FromDecimal(0.04m), d.Goods[steel].HouseholdDemandPer1000PerMonth);
        var s = new Simulation(d, 3, "merchant").State;
        long before = s.Stock[s.Ix(london, steel)];
        for (int w = 0; w < GameClock.WeeksPerMonth; w++) EconomySystems.Households(d, s, w);
        long eaten = before - s.Stock[s.Ix(london, steel)];
        // 750,000 people × 0.04 per 1000 per month ≈ 30 t at the reference price.
        Assert.InRange(eaten, 15, 45);
    }

    [Fact]
    public void Produced_CountsBackgroundOutput_AndIsHashed()
    {
        var sim = new Simulation(Data, 3, "merchant");
        int bham = Data.CityIndex("birmingham"), bar = Data.GoodIndex("bar_iron");
        sim.RunTicks(Simulation.TicksPerYear);
        long made = sim.State.Produced[sim.State.Ix(bham, bar)];
        Assert.True(made > 0);
        Assert.Equal(made, sim.Snapshot().Cities.First(c => c.Id == "birmingham").Markets.First(m => m.Good == "bar_iron").Produced);
        string h = StateHasher.Hash(sim.State);
        sim.State.Produced[0]++;
        Assert.NotEqual(h, StateHasher.Hash(sim.State));
    }

    [Fact]
    public void Load_RejectsAnIndustryWhoseMethodsNeedAGoodTheTownDoesNotTrade()
    {
        var dir = Directory.CreateTempSubdirectory("irguild-chain-");
        try
        {
            foreach (var f in Directory.GetFiles(TestData.GameDataDir)) File.Copy(f, Path.Combine(dir.FullName, Path.GetFileName(f)));
            var path = Path.Combine(dir.FullName, "cities.json");
            var cities = JsonNode.Parse(File.ReadAllText(path))!.AsArray();
            var sheffield = cities.First(c => (string)c!["id"]! == "sheffield")!;
            var markets = sheffield["markets"]!.AsArray();
            markets.Remove(markets.First(m => (string)m!["good"]! == "pig_iron"));
            File.WriteAllText(path, cities.ToJsonString());
            var e = Assert.Throws<GameDataException>(() => GameData.LoadFromDirectory(dir.FullName));
            Assert.Contains("pig_iron", e.Message);
        }
        finally { dir.Delete(true); }
    }
}
