using System.Text.Json;
using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Systems;

// Class-income household demand (ADR-034). Raw shape of data/game/classes.json (schema data/schemas/game/classes.schema.json).

public sealed class ClassesFile
{
    public string Calibration { get; init; } = "";
    public string? Notes { get; init; }
    /// <summary>Social classes in a fixed order. Income "wages" = the town's wage level (ADR-017) relative to its 1770 level.</summary>
    public List<ClassDef> Classes { get; init; } = new();
    /// <summary>Population shares by class, piecewise linear in year. "default" applies to towns without their own entry.</summary>
    public List<ClassShares> Shares { get; init; } = new();
    /// <summary>Goods bought by class. Goods not listed keep the single householdDemandPer1000PerMonth of goods.json.</summary>
    public List<GoodClassDemand> Demand { get; init; } = new();
}

public sealed class ClassDef
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    /// <summary>"wages" or "index".</summary>
    public string Income { get; init; } = "index";
    /// <summary>Real income per head, 1770 = 1, when Income is "index".</summary>
    public List<IndexPoint> IncomeIndex { get; init; } = new();
    public string? Source { get; init; }
}

public sealed class ClassShares
{
    /// <summary>A city id, or "default".</summary>
    public string City { get; init; } = "default";
    /// <summary>Per year, one share per class in the order of Classes; they must sum to 1.</summary>
    public List<SharePoint> Points { get; init; } = new();
    public string? Source { get; init; }
}

public sealed class SharePoint { public int Year { get; init; } public List<decimal> Values { get; init; } = new(); }

public sealed class GoodClassDemand
{
    public string Good { get; init; } = "";
    public string Calibration { get; init; } = "";
    /// <summary>One entry per class it sells to.</summary>
    public List<ClassRate> Classes { get; init; } = new();
}

public sealed class ClassRate
{
    public string Class { get; init; } = "";
    /// <summary>Units a month per 1,000 people of this class at the 1770 income and the base price.</summary>
    public decimal Per1000PerMonth { get; init; }
    /// <summary>Engel (income) elasticity: demand scales with (income / 1770 income)^this.</summary>
    public decimal IncomeElasticity { get; init; }
}

public sealed class ClassesData
{
    public required ClassesFile File { get; init; }
    public required int ClassCount { get; init; }
    /// <summary>Index of the class whose income follows wages, or −1.</summary>
    public required int WagesClass { get; init; }
    /// <summary>Per city: its share points (own entry or default).</summary>
    public required SharePoint[][] SharesOfCity { get; init; }
    /// <summary>Per good: per class (rate per 1,000 of that class, elasticity); null when the good keeps the legacy single rate.</summary>
    public required (Fixed Rate, Fixed Eta)[]?[] ByGood { get; init; }

    private static readonly Fixed IncomeFloor = Fixed.FromDecimal(0.2m), IncomeCeiling = Fixed.FromInt(10);

    public static ClassesData Parse(string json, GameData data)
    {
        var file = JsonSerializer.Deserialize<ClassesFile>(json, WagesData.JsonOptions) ?? throw new GameDataException("Empty classes.json.");
        int k = file.Classes.Count;
        if (k == 0) throw new GameDataException("classes.json: at least one class.");
        var ids = file.Classes.Select(c => c.Id).ToList();
        if (ids.Distinct(StringComparer.Ordinal).Count() != k) throw new GameDataException("classes.json: duplicate class id.");
        int wages = -1;
        for (int i = 0; i < k; i++)
        {
            var c = file.Classes[i];
            if (c.Income == "wages") { if (wages >= 0) throw new GameDataException("classes.json: only one class may follow wages."); wages = i; }
            else if (c.Income != "index") throw new GameDataException($"classes.json: class {c.Id}: income must be wages or index.");
            for (int p = 1; p < c.IncomeIndex.Count; p++)
                if (c.IncomeIndex[p].Year <= c.IncomeIndex[p - 1].Year) throw new GameDataException($"classes.json: class {c.Id}: income years must rise.");
        }
        SharePoint[]? def = null;
        var byCity = new SharePoint[]?[data.Cities.Count];
        foreach (var sh in file.Shares)
        {
            for (int p = 0; p < sh.Points.Count; p++)
            {
                var pt = sh.Points[p];
                if (pt.Values.Count != k) throw new GameDataException($"classes.json: shares for {sh.City} {pt.Year}: need {k} values.");
                if (pt.Values.Any(v => v < 0) || Math2Abs(pt.Values.Sum() - 1m) > 0.001m) throw new GameDataException($"classes.json: shares for {sh.City} {pt.Year} must be ≥ 0 and sum to 1.");
                if (p > 0 && pt.Year <= sh.Points[p - 1].Year) throw new GameDataException($"classes.json: shares for {sh.City}: years must rise.");
            }
            if (sh.Points.Count == 0) throw new GameDataException($"classes.json: shares for {sh.City} empty.");
            if (sh.City == "default") def = sh.Points.ToArray();
            else byCity[data.CityIndex(sh.City)] = sh.Points.ToArray();
        }
        if (def is null) throw new GameDataException("classes.json: shares need a \"default\" entry.");
        var byGood = new (Fixed, Fixed)[]?[data.Goods.Count];
        foreach (var d in file.Demand)
        {
            int g = data.GoodIndex(d.Good);
            if (byGood[g] != null) throw new GameDataException($"classes.json: good {d.Good} listed twice.");
            var rates = new (Fixed, Fixed)[k];
            foreach (var r in d.Classes)
            {
                int ci = ids.IndexOf(r.Class);
                if (ci < 0) throw new GameDataException($"classes.json: good {d.Good}: unknown class {r.Class}.");
                if (r.Per1000PerMonth < 0) throw new GameDataException($"classes.json: good {d.Good}: negative rate.");
                rates[ci] = (Fixed.FromDecimal(r.Per1000PerMonth), Fixed.FromDecimal(r.IncomeElasticity));
            }
            byGood[g] = rates;
        }
        return new ClassesData
        {
            File = file, ClassCount = k, WagesClass = wages,
            SharesOfCity = Enumerable.Range(0, data.Cities.Count).Select(c => byCity[c] ?? def).ToArray(),
            ByGood = byGood,
        };
    }

    private static decimal Math2Abs(decimal x) => x < 0 ? -x : x;

    /// <summary>Population share of class k in a town in a year (piecewise linear, flat beyond the ends).</summary>
    public Fixed Share(int city, int k, int year)
    {
        var pts = SharesOfCity[city];
        if (year <= pts[0].Year) return Fixed.FromDecimal(pts[0].Values[k]);
        for (int i = 1; i < pts.Length; i++)
        {
            if (year > pts[i].Year) continue;
            Fixed a = Fixed.FromDecimal(pts[i - 1].Values[k]), b = Fixed.FromDecimal(pts[i].Values[k]);
            return a + (b - a) * Fixed.Ratio(year - pts[i - 1].Year, pts[i].Year - pts[i - 1].Year);
        }
        return Fixed.FromDecimal(pts[^1].Values[k]);
    }

    /// <summary>Real income per head of class k in a town now, relative to 1770, bounded to [0.2, 10].</summary>
    public Fixed Income(GameData data, WorldState s, int city, int k, int year)
    {
        Fixed y;
        if (k == WagesClass)
        {
            Fixed base1770 = data.Wages is null ? Fixed.One : data.Wages.Historical(city, data.Economy.StartYear);
            y = base1770 <= Fixed.Zero ? Fixed.One : WageSystem.Level(data, s, city) / base1770;
        }
        else y = WagesData.Interpolate(File.Classes[k].IncomeIndex, year);
        return Fixed.Clamp(y, IncomeFloor, IncomeCeiling);
    }
}

/// <summary>Household demand rate per 1,000 people of a town (ADR-034): Σ_k share_k · rate_gk · (y_k / y_k,1770)^η_gk.</summary>
public static class ClassDemand
{
    public static bool UsesClasses(GameData data, int good) => data.Classes?.ByGood[good] != null;

    /// <summary>True when households buy the good at all (legacy rate or any class rate).</summary>
    public static bool HasHouseholdDemand(GameData data, int good)
    {
        var rates = data.Classes?.ByGood[good];
        if (rates is null) return data.Goods[good].HouseholdDemandPer1000PerMonth > Fixed.Zero;
        foreach (var r in rates) if (r.Rate > Fixed.Zero) return true;
        return false;
    }

    public static Fixed Per1000(GameData data, WorldState s, int city, int good)
    {
        var cd = data.Classes;
        var rates = cd?.ByGood[good];
        if (cd is null || rates is null) return data.Goods[good].HouseholdDemandPer1000PerMonth;
        int year = s.Year(data);
        Fixed sum = Fixed.Zero;
        for (int k = 0; k < rates.Length; k++)
        {
            if (rates[k].Rate == Fixed.Zero) continue;
            Fixed share = cd.Share(city, k, year);
            if (share == Fixed.Zero) continue;
            Fixed engel = rates[k].Eta == Fixed.Zero ? Fixed.One : FixedMath.Pow(cd.Income(data, s, city, k, year), rates[k].Eta);
            sum += share * rates[k].Rate * engel;
        }
        return sum;
    }
}
