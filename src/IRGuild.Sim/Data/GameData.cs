using System.Text.Json;
using IRGuild.Sim.Numerics;

namespace IRGuild.Sim.Data;

/// <summary>
/// Immutable, index-resolved game data. All string ids are resolved to dense integer indices,
/// sorted by ordinal id, so iteration order is canonical regardless of file order.
/// </summary>
public sealed class GameData
{
    public required IReadOnlyList<Good> Goods { get; init; }
    public required IReadOnlyList<City> Cities { get; init; }
    public required IReadOnlyList<Recipe> Recipes { get; init; }
    public required IReadOnlyList<Link> Links { get; init; }
    public required Economy Economy { get; init; }

    public int GoodIndex(string id) => IndexOf(Goods, g => g.Id, id, "good");
    public int CityIndex(string id) => IndexOf(Cities, c => c.Id, id, "city");

    private static int IndexOf<T>(IReadOnlyList<T> list, Func<T, string> key, string id, string kind)
    {
        for (int i = 0; i < list.Count; i++)
            if (string.Equals(key(list[i]), id, StringComparison.Ordinal)) return i;
        throw new GameDataException($"Unknown {kind} id '{id}'.");
    }

    public static GameData LoadFromDirectory(string dir)
    {
        var opts = new JsonSerializerOptions { ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = false };
        T Read<T>(string file)
        {
            string path = Path.Combine(dir, file);
            if (!File.Exists(path)) throw new GameDataException($"Missing data file: {path}");
            return JsonSerializer.Deserialize<T>(File.ReadAllText(path), opts)
                   ?? throw new GameDataException($"Empty data file: {path}");
        }
        return Build(
            Read<List<GoodFile>>("goods.json"),
            Read<List<CityFile>>("cities.json"),
            Read<List<RecipeFile>>("recipes.json"),
            Read<List<LinkFile>>("links.json"),
            Read<EconomyFile>("economy.json"));
    }

    public static GameData Build(
        IEnumerable<GoodFile> goodFiles, IEnumerable<CityFile> cityFiles, IEnumerable<RecipeFile> recipeFiles,
        IEnumerable<LinkFile> linkFiles, EconomyFile economy)
    {
        var goodsSorted = goodFiles.OrderBy(g => g.Id, StringComparer.Ordinal).ToList();
        RequireUnique(goodsSorted.Select(g => g.Id), "good");
        int G(string id)
        {
            int i = goodsSorted.FindIndex(g => string.Equals(g.Id, id, StringComparison.Ordinal));
            if (i < 0) throw new GameDataException($"Unknown good id '{id}'.");
            return i;
        }

        var goods = goodsSorted.Select((g, i) =>
        {
            if (g.BasePriceFarthings <= 0) throw new GameDataException($"Good '{g.Id}': basePriceFarthings must be > 0.");
            if (g.HouseholdDemandPer1000PerMonth < 0) throw new GameDataException($"Good '{g.Id}': negative demand.");
            if (g.WeightKgPerUnit <= 0) throw new GameDataException($"Good '{g.Id}': weightKgPerUnit must be > 0.");
            return new Good(i, g.Id, g.Name, g.Unit, Fixed.FromDecimal(g.WeightKgPerUnit / 1000m), g.BasePriceFarthings, g.HouseholdDemandPer1000PerMonth,
                Fixed.FromDecimal(g.DemandElasticity));
        }).ToList();

        var recipesSorted = recipeFiles.OrderBy(r => r.Id, StringComparer.Ordinal).ToList();
        RequireUnique(recipesSorted.Select(r => r.Id), "recipe");
        var recipes = recipesSorted.Select((r, i) =>
        {
            if (r.Outputs.Count == 0) throw new GameDataException($"Recipe '{r.Id}' has no outputs.");
            return new Recipe(i, r.Id, r.Name,
                r.Inputs.Select(q => new GoodQty(G(q.Good), Positive(q.Quantity, r.Id))).ToArray(),
                r.Outputs.Select(q => new GoodQty(G(q.Good), Positive(q.Quantity, r.Id))).ToArray(),
                r.ConversionCostFarthings);
        }).ToList();
        int R(string id)
        {
            int i = recipesSorted.FindIndex(r => string.Equals(r.Id, id, StringComparison.Ordinal));
            if (i < 0) throw new GameDataException($"Unknown recipe id '{id}'.");
            return i;
        }

        var citiesSorted = cityFiles.OrderBy(c => c.Id, StringComparer.Ordinal).ToList();
        RequireUnique(citiesSorted.Select(c => c.Id), "city");
        var cities = citiesSorted.Select((c, i) =>
        {
            var initial = new long[goods.Count];
            var target = new long[goods.Count];
            var hasMarket = new bool[goods.Count];
            // Only listed goods are traded in this city. Unlisted goods have no market: no price
            // formation, no trade, no household demand.
            RequireUnique(c.Markets.Select(m => m.Good), $"market in city '{c.Id}'");
            foreach (var m in c.Markets)
            {
                int g = G(m.Good);
                if (m.TargetStock <= 0 || m.InitialStock < 0) throw new GameDataException($"City '{c.Id}' market '{m.Good}': bad stock.");
                initial[g] = m.InitialStock;
                target[g] = m.TargetStock;
                hasMarket[g] = true;
            }
            var endow = c.Endowments.OrderBy(e => e.Good, StringComparer.Ordinal).Select(e => new Endowment(
                G(e.Good), e.BaseOutputPerMonth, Fixed.FromDecimal(e.SupplyElasticity), Fixed.FromDecimal(e.AnnualShockSd))).ToArray();
            var inds = c.Industries.OrderBy(x => x.Recipe, StringComparer.Ordinal)
                .Select(x => new Industry(R(x.Recipe), x.BatchesPerMonth)).ToArray();
            foreach (var e in endow)
                if (!hasMarket[e.Good]) throw new GameDataException($"City '{c.Id}': endowment good '{goods[e.Good].Id}' has no market.");
            foreach (var ind in inds)
                foreach (var q in recipes[ind.Recipe].Inputs.Concat(recipes[ind.Recipe].Outputs))
                    if (!hasMarket[q.Good]) throw new GameDataException($"City '{c.Id}': recipe '{recipes[ind.Recipe].Id}' uses '{goods[q.Good].Id}' with no market.");
            for (int g = 0; g < goods.Count; g++)
                if (goods[g].HouseholdDemandPer1000PerMonth > 0 && !hasMarket[g])
                    throw new GameDataException($"City '{c.Id}': consumer good '{goods[g].Id}' needs a market.");
            return new City(i, c.Id, c.Name, c.Population1770, Fixed.FromDecimal(c.AnnualPopulationGrowth),
                initial, target, hasMarket, endow, inds);
        }).ToList();
        int C(string id)
        {
            int i = citiesSorted.FindIndex(c => string.Equals(c.Id, id, StringComparison.Ordinal));
            if (i < 0) throw new GameDataException($"Unknown city id '{id}'.");
            return i;
        }

        var links = linkFiles
            .Select(l =>
            {
                int a = C(l.From), b = C(l.To);
                if (a == b) throw new GameDataException($"Link {l.From}->{l.To} is a self-loop.");
                if (l.LagMonths < 0 || l.CostFarthingsPerTonne < 0 || l.CapacityTonnesPerMonth <= 0)
                    throw new GameDataException($"Link {l.From}->{l.To}: bad lag, cost or capacity.");
                return (a: Math2.MinInt(a, b), b: Math2.MaxInt(a, b), l);
            })
            .OrderBy(x => x.a).ThenBy(x => x.b).ThenBy(x => x.l.Mode, StringComparer.Ordinal)
            .Select((x, i) => new Link(i, x.a, x.b, x.l.Mode, x.l.CostFarthingsPerTonne, x.l.LagMonths, x.l.CapacityTonnesPerMonth))
            .ToList();

        var eco = new Economy(economy.StartYear,
            Fixed.FromDecimal(economy.PriceFlexibility),
            Fixed.FromDecimal(economy.PriceFloorFactor),
            Fixed.FromDecimal(economy.PriceCeilingFactor),
            Fixed.FromDecimal(economy.TraderShareOfStockPerMonth),
            Fixed.FromDecimal(economy.MinArbitrageMargin));
        if (eco.PriceFloorFactor <= Fixed.Zero || eco.PriceCeilingFactor <= Fixed.One)
            throw new GameDataException("economy: price floor must be > 0 and ceiling > 1.");

        return new GameData { Goods = goods, Cities = cities, Recipes = recipes, Links = links, Economy = eco };
    }

    private static long Positive(long q, string ctx) =>
        q > 0 ? q : throw new GameDataException($"Recipe '{ctx}': quantities must be > 0.");

    private static void RequireUnique(IEnumerable<string> ids, string kind)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in ids)
            if (!seen.Add(id)) throw new GameDataException($"Duplicate {kind} id '{id}'.");
    }
}

public sealed record Good(int Index, string Id, string Name, string Unit, Fixed WeightTonnes, long BasePriceFarthings,
    long HouseholdDemandPer1000PerMonth, Fixed DemandElasticity);
public readonly record struct GoodQty(int Good, long Quantity);
public sealed record Recipe(int Index, string Id, string Name, GoodQty[] Inputs, GoodQty[] Outputs, long ConversionCostFarthings);
public readonly record struct Endowment(int Good, long BaseOutputPerMonth, Fixed SupplyElasticity, Fixed AnnualShockSd);
public readonly record struct Industry(int Recipe, long BatchesPerMonth);
public sealed record City(int Index, string Id, string Name, long Population1770, Fixed AnnualPopulationGrowth,
    long[] InitialStock, long[] TargetStock, bool[] HasMarket, Endowment[] Endowments, Industry[] Industries);
public sealed record Link(int Index, int CityA, int CityB, string Mode, long CostFarthingsPerTonne, int LagMonths, long CapacityTonnesPerMonth);
public sealed record Economy(int StartYear, Fixed PriceFlexibility, Fixed PriceFloorFactor, Fixed PriceCeilingFactor,
    Fixed TraderShareOfStockPerMonth, Fixed MinArbitrageMargin);

public sealed class GameDataException(string message) : Exception(message);

internal static class Math2
{
    public static int MinInt(int a, int b) => a < b ? a : b;
    public static int MaxInt(int a, int b) => a > b ? a : b;
    public static long MinLong(long a, long b) => a < b ? a : b;
    public static long MaxLong(long a, long b) => a > b ? a : b;
}
