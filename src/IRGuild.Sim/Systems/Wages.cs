using System.Text.Json;
using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Systems;

// Wage model (ADR-017). Raw shape of data/game/wages.json (schema: data/schemas/game/wages.schema.json). camelCase keys.

public sealed class WagesFile
{
    public string Calibration { get; init; } = "";
    /// <summary>National index (1770 = 1) used by towns without their own series. Piecewise linear; flat beyond the ends.</summary>
    public List<IndexPoint> NationalIndex { get; init; } = new();
    public List<TownWages> Towns { get; init; } = new();
    /// <summary>Share of background (putting-out) industry's conversion cost that is labour, scaled by the town's wage level.</summary>
    public decimal BackgroundLabourShare { get; init; }
    public AdaptiveDef Adaptive { get; init; } = new();
}

public sealed class IndexPoint { public int Year { get; init; } public decimal Value { get; init; } public string? Source { get; init; } }

public sealed class TownWages
{
    public string City { get; init; } = "";
    /// <summary>Town's wage level relative to the national index (regional premium or discount).</summary>
    public decimal RegionalFactor { get; init; } = 1;
    /// <summary>Optional own index (1770 = 1, before the regional factor); else the national index.</summary>
    public List<IndexPoint> Index { get; init; } = new();
}

public sealed class AdaptiveDef
{
    public string Calibration { get; init; } = "";
    /// <summary>Wages turn adaptive in the January after the first of these Acts reaches TriggerStage.</summary>
    public List<string> TriggerActs { get; init; } = new();
    /// <summary>"proposed" (the debate has begun) or "passed".</summary>
    public string TriggerStage { get; init; } = "proposed";
    public List<PolicyShift> PolicyShifts { get; init; } = new();
}

/// <summary>An Act's wage effect: a total proportional shift spread evenly over Years from the January after it passes.</summary>
public sealed class PolicyShift
{
    public string Act { get; init; } = "";
    public decimal Shift { get; init; }
    public int Years { get; init; } = 1;
    public string? Source { get; init; }
}

public sealed class WagesData
{
    public required WagesFile File { get; init; }
    /// <summary>Per city: its town entry, or null (national index, factor 1).</summary>
    public required TownWages?[] TownOfCity { get; init; }

    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        ReadCommentHandling = JsonCommentHandling.Skip,
    };

    public static WagesData Parse(string json, GameData data)
    {
        var file = JsonSerializer.Deserialize<WagesFile>(json, JsonOptions) ?? throw new GameDataException("Empty wages.json.");
        var towns = new TownWages?[data.Cities.Count];
        foreach (var t in file.Towns)
        {
            int c = data.CityIndex(t.City);
            if (towns[c] != null) throw new GameDataException($"wages.json: town '{t.City}' listed twice.");
            towns[c] = t;
        }
        if (file.NationalIndex.Count == 0) throw new GameDataException("wages.json: nationalIndex must not be empty.");
        if (file.Adaptive.TriggerStage is not ("proposed" or "passed")) throw new GameDataException("wages.json: adaptive.triggerStage must be proposed or passed.");
        return new WagesData { File = file, TownOfCity = towns };
    }

    /// <summary>Piecewise-linear interpolation of a yearly series (points sorted by year), flat beyond its ends.</summary>
    public static Fixed Interpolate(List<IndexPoint> pts, int year)
    {
        if (pts.Count == 0) return Fixed.One;
        if (year <= pts[0].Year) return Fixed.FromDecimal(pts[0].Value);
        for (int i = 1; i < pts.Count; i++)
        {
            if (year > pts[i].Year) continue;
            Fixed a = Fixed.FromDecimal(pts[i - 1].Value), b = Fixed.FromDecimal(pts[i].Value);
            return a + (b - a) * Fixed.Ratio(year - pts[i - 1].Year, pts[i].Year - pts[i - 1].Year);
        }
        return Fixed.FromDecimal(pts[^1].Value);
    }

    /// <summary>The historical wage level of a town in a year: its index (or the national one) × its regional factor.</summary>
    public Fixed Historical(int city, int year)
    {
        var t = TownOfCity[city];
        Fixed ix = Interpolate(t is { Index.Count: > 0 } ? t.Index : File.NationalIndex, year);
        return t is null ? ix : Fixed.FromDecimal(t.RegionalFactor) * ix;
    }
}

/// <summary>Per-town wage levels (multipliers on each works' base wage). Hashed.</summary>
public sealed class WageState
{
    public bool Enabled { get; private init; }
    public Fixed[] Level { get; private init; } = Array.Empty<Fixed>();
    /// <summary>Year wages turned adaptive (-1 = still on the historical path).</summary>
    public int AdaptiveFromYear { get; internal set; } = -1;
    public int LastYear { get; internal set; } = -1;

    public static WageState Disabled() => new() { Enabled = false };
    internal static WageState Create(int cities) => new() { Enabled = true, Level = Enumerable.Repeat(Fixed.One, cities).ToArray() };
    internal WageState Clone() => new() { Enabled = Enabled, Level = (Fixed[])Level.Clone(), AdaptiveFromYear = AdaptiveFromYear, LastYear = LastYear };

    internal void Hash(Action<long> w)
    {
        w(Enabled ? 1 : 0);
        if (!Enabled) return;
        foreach (var l in Level) w(l.Raw);
        w(AdaptiveFromYear); w(LastYear);
    }
}

/// <summary>
/// Wages (ADR-017). Phase 1: each town's wage level follows its historical index. Phase 2a: from the January after the first
/// labour Act reaches its trigger stage, levels move by the index's historical growth plus the wage effects of Acts that have
/// passed (data), so the timing of Acts, not the calendar, moves wages. Phase 2b (a local labour-market term) is not built.
/// </summary>
public static class WageSystem
{
    internal static void Init(GameData data, WorldState s)
    {
        if (data.Wages is null) return;
        s.Wages = WageState.Create(s.CityCount);
        Annual(data, s);
    }

    /// <summary>Wage level of a town now (1 = the 1770 base wage in the data). One without wages.json.</summary>
    public static Fixed Level(GameData data, WorldState s, int city) =>
        data.Wages is null || !s.Wages.Enabled ? Fixed.One : s.Wages.Level[city];

    /// <summary>Monthly wages of one level of a works of this type in this town.</summary>
    public static long Monthly(GameData data, WorldState s, int city, BuildingType bt) =>
        Level(data, s, city).MulRound(bt.WagesPerMonthFarthings);

    /// <summary>Background industry's conversion cost multiplier from wages: (1 − share) + share × level.</summary>
    public static Fixed BackgroundCostFactor(GameData data, WorldState s, int city)
    {
        if (data.Wages is null || !s.Wages.Enabled) return Fixed.One;
        Fixed share = Fixed.FromDecimal(data.Wages.File.BackgroundLabourShare);
        return Fixed.One - share + share * s.Wages.Level[city];
    }

    internal static void Annual(GameData data, WorldState s)
    {
        var wd = data.Wages;
        var ws = s.Wages;
        if (wd is null || !ws.Enabled) return;
        int year = s.Year(data);
        if (ws.LastYear >= year) return;
        bool first = ws.LastYear < 0;
        ws.LastYear = year;
        if (ws.AdaptiveFromYear < 0 && !first && Triggered(wd, s)) ws.AdaptiveFromYear = year;
        if (ws.AdaptiveFromYear < 0)
        {
            for (int c = 0; c < s.CityCount; c++) ws.Level[c] = wd.Historical(c, year);
            return;
        }
        Fixed policy = PolicyGrowth(wd, s, year);
        for (int c = 0; c < s.CityCount; c++)
        {
            Fixed prev = wd.Historical(c, year - 1), now = wd.Historical(c, year);
            Fixed g = prev > Fixed.Zero ? now / prev - Fixed.One : Fixed.Zero;
            ws.Level[c] = Fixed.Max(Fixed.Zero, ws.Level[c] * (Fixed.One + g + policy));
        }
    }

    private static bool Triggered(WagesData wd, WorldState s)
    {
        var stage = wd.File.Adaptive.TriggerStage == "passed" ? Politics.ActStage.Passed : Politics.ActStage.Proposed;
        foreach (var a in s.Politics.Acts)
            if (wd.File.Adaptive.TriggerActs.Contains(a.Id) && a.Stage >= stage && a.Stage != Politics.ActStage.Lapsed) return true;
        return false;
    }

    /// <summary>Sum of this year's slices of passed Acts' wage shifts (shift / years for years after passage).</summary>
    private static Fixed PolicyGrowth(WagesData wd, WorldState s, int year)
    {
        Fixed g = Fixed.Zero;
        foreach (var p in wd.File.Adaptive.PolicyShifts)
            foreach (var a in s.Politics.Acts)
            {
                if (a.Id != p.Act || a.Stage != Politics.ActStage.Passed || p.Years <= 0) continue;
                int k = year - a.PassedYear;
                if (k >= 1 && k <= p.Years) g += Fixed.FromDecimal(p.Shift) / Fixed.FromInt(p.Years);
            }
        return g;
    }
}
