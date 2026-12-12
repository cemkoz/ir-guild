using IRGuild.Sim.Data;

namespace IRGuild.Sim.Tests;

public class GameDataTests
{
    [Fact]
    public void RepoData_Loads_WithCanonicalOrdering()
    {
        var data = TestData.Load();
        Assert.NotEmpty(data.Goods);
        Assert.NotEmpty(data.Cities);
        var ids = data.Goods.Select(g => g.Id).ToList();
        Assert.Equal(ids.OrderBy(x => x, StringComparer.Ordinal), ids);
        Assert.All(data.Goods.Select((g, i) => (g, i)), t => Assert.Equal(t.i, t.g.Index));
    }

    [Fact]
    public void CoreCities_ArePresent()
    {
        var data = TestData.Load();
        foreach (var id in new[] { "london", "manchester", "birmingham" })
            Assert.Contains(data.Cities, c => c.Id == id);
    }

    [Fact]
    public void FileOrder_DoesNotAffectResolvedOrder()
    {
        var goods = new List<GoodFile>
        {
            new("b", "B", "food", "unit", 1, 10, 1, 0.5m, "test", null),
            new("a", "A", "food", "unit", 1, 10, 1, 0.5m, "test", null),
        };
        var city = new CityFile("x", "X", 1000, 0m,
            new[] { new MarketFile("a", 10, 10), new MarketFile("b", 10, 10) },
            Array.Empty<EndowmentFile>(), Array.Empty<IndustryFile>(), "test", null);
        var eco = new EconomyFile(1770, 0.5m, 0.1m, 10m, 0.5m, 0.05m, "test");
        var d1 = GameData.Build(goods, new[] { city }, Array.Empty<RecipeFile>(), Array.Empty<LinkFile>(), eco);
        goods.Reverse();
        var d2 = GameData.Build(goods, new[] { city }, Array.Empty<RecipeFile>(), Array.Empty<LinkFile>(), eco);
        Assert.Equal(d1.Goods.Select(g => g.Id), d2.Goods.Select(g => g.Id));
        Assert.Equal("a", d1.Goods[0].Id);
    }

    [Fact]
    public void DuplicateIds_AreRejected()
    {
        var g = new GoodFile("a", "A", "food", "unit", 1, 10, 0, 0m, "test", null);
        var eco = new EconomyFile(1770, 0.5m, 0.1m, 10m, 0.5m, 0.05m, "test");
        Assert.Throws<GameDataException>(() =>
            GameData.Build(new[] { g, g }, Array.Empty<CityFile>(), Array.Empty<RecipeFile>(), Array.Empty<LinkFile>(), eco));
    }

    [Fact]
    public void UnknownGoodInRecipe_IsRejected()
    {
        var g = new GoodFile("a", "A", "food", "unit", 1, 10, 0, 0m, "test", null);
        var r = new RecipeFile("r", "R", new[] { new GoodQuantityFile("nope", 1) }, new[] { new GoodQuantityFile("a", 1) }, 0, "test", null);
        var eco = new EconomyFile(1770, 0.5m, 0.1m, 10m, 0.5m, 0.05m, "test");
        var ex = Assert.Throws<GameDataException>(() =>
            GameData.Build(new[] { g }, Array.Empty<CityFile>(), new[] { r }, Array.Empty<LinkFile>(), eco));
        Assert.Contains("nope", ex.Message);
    }
}
