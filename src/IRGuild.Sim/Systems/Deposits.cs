using System.Text.Json;
using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Systems;

// Mineral deposits (ADR-022). Raw shape of data/game/deposits.json (schema: data/schemas/game/deposits.schema.json).

public sealed class DepositsFile
{
    public string Calibration { get; init; } = "";
    /// <summary>Size classes: reserves in level-years (years one level of the matching mine's base type can work it).</summary>
    public Dictionary<string, decimal> SizeLevelYears { get; init; } = new();
    /// <summary>Extra running cost per batch when a deposit is worked out (deeper, wetter, thinner): × (1 + this × share extracted).</summary>
    public decimal DepthCostMax { get; init; }
    public List<DepositDef> Deposits { get; init; } = new();
    /// <summary>What a new pithead plot granted by private Act (ADR-011) opens: per town, the mineral and size. Absent = none.</summary>
    public List<ExtensionDef> Extensions { get; init; } = new();
    /// <summary>
    /// How strongly each mining method's running cost rises with depth (method id → multiplier on DepthCostMax; absent = 1).
    /// Old shallow methods suffer most, so depletion, not only price, drives the shift to steam and deep shafts.
    /// </summary>
    public Dictionary<string, decimal> MethodDepthSensitivity { get; init; } = new();
    /// <summary>National shallow reserves per mineral: depth of the field = cumulative British output / these (capped at 1).</summary>
    public List<FieldDef> Fields { get; init; } = new();
}

public sealed class FieldDef
{
    public string Mineral { get; init; } = "";
    /// <summary>Units of the mineral (all British towns, background and works) after which the shallow field is worked out.</summary>
    public long ShallowReserves { get; init; }
    public string? Calibration { get; init; }
}

public sealed class DepositDef
{
    public string City { get; init; } = "";
    /// <summary>Data plot id (ADR-003), e.g. "pithead-1". Must be a pithead plot.</summary>
    public string Plot { get; init; } = "";
    /// <summary>Good id the matching mine extracts (coal, iron_ore).</summary>
    public string Mineral { get; init; } = "";
    public string Name { get; init; } = "";
    public string Size { get; init; } = "";
    /// <summary>Year the deposit is proven; before it the plot is unproven ground (no works at all). 0 = known in 1770.</summary>
    public int DiscoveredYear { get; init; }
    public string? Source { get; init; }
}

public sealed class ExtensionDef
{
    public string City { get; init; } = "";
    public string Mineral { get; init; } = "";
    public string Name { get; init; } = "";
    public string Size { get; init; } = "";
}

/// <summary>Validated deposit data. Deposits are sorted by (city index, plot index).</summary>
public sealed class DepositsData
{
    public required DepositsFile File { get; init; }
    public required Def[] Deposits { get; init; }
    /// <summary>Per city: its extension, or null.</summary>
    public required Def?[] ExtensionOfCity { get; init; }
    public required Fixed DepthCostMax { get; init; }
    /// <summary>Per technology method index: depth sensitivity (1 when not listed, or without technologies).</summary>
    public required Fixed[] Sensitivity { get; init; }
    /// <summary>Per good: national shallow reserves (0 = no field depth for that good).</summary>
    public required long[] FieldReserves { get; init; }

    /// <param name="Plot">Data plot index (-1 for an extension template).</param>
    public sealed record Def(int City, int Plot, int Mineral, string Name, string Size, long Reserves, int DiscoveredYear);

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, ReadCommentHandling = JsonCommentHandling.Skip };

    public static DepositsData Parse(string json, GameData data)
    {
        var file = JsonSerializer.Deserialize<DepositsFile>(json, JsonOptions) ?? throw new GameDataException("Empty deposits.json.");
        long Reserves(string size, int mineral, string where)
        {
            if (!file.SizeLevelYears.TryGetValue(size, out var years) || years <= 0)
                throw new GameDataException($"deposits.json: {where}: unknown size '{size}'.");
            var mine = data.BuildingTypes.FirstOrDefault(b => b.RequiresResource == mineral)
                ?? throw new GameDataException($"deposits.json: {where}: no works type mines '{data.Goods[mineral].Id}'.");
            long perLevelYear = 0;
            foreach (var o in data.Recipes[mine.Recipe].Outputs) if (o.Good == mineral) perLevelYear = mine.BatchesPerMonth * o.Quantity * GameClock.MonthsPerYear;
            return Fixed.FromDecimal(years).MulRound(perLevelYear);
        }
        int Mineral(string id, string city, string where)
        {
            int g = data.GoodIndex(id);
            int c = data.CityIndex(city);
            if (!data.Cities[c].HasMarket[g]) throw new GameDataException($"deposits.json: {where}: {city} has no {id} market.");
            return g;
        }
        var defs = new List<Def>();
        foreach (var d in file.Deposits)
        {
            string where = $"{d.City}/{d.Plot}";
            int c = data.CityIndex(d.City);
            int p = data.Cities[c].PlotIndex(d.Plot);
            if (p < 0) throw new GameDataException($"deposits.json: {where}: no such plot.");
            if (data.Cities[c].PlotKinds[p] != "pithead") throw new GameDataException($"deposits.json: {where}: deposits lie under pithead plots.");
            if (defs.Any(x => x.City == c && x.Plot == p)) throw new GameDataException($"deposits.json: {where}: two deposits on one plot.");
            int g = Mineral(d.Mineral, d.City, where);
            defs.Add(new Def(c, p, g, d.Name, d.Size, Reserves(d.Size, g, where), d.DiscoveredYear));
        }
        var ext = new Def?[data.Cities.Count];
        foreach (var e in file.Extensions)
        {
            int c = data.CityIndex(e.City);
            int g = Mineral(e.Mineral, e.City, e.City + " extension");
            ext[c] = new Def(c, -1, g, e.Name, e.Size, Reserves(e.Size, g, e.City + " extension"), 0);
        }
        var tech = data.Technology;
        var sens = new Fixed[tech?.Methods.Count ?? 0];
        for (int k = 0; k < sens.Length; k++) sens[k] = Fixed.One;
        foreach (var (id, v) in file.MethodDepthSensitivity.OrderBy(x => x.Key, StringComparer.Ordinal))
        {
            if (tech is null) continue;
            int k = tech.MethodIndex(id);
            if (v < 0) throw new GameDataException($"deposits.json: depth sensitivity of '{id}' is negative.");
            sens[k] = Fixed.FromDecimal(v);
        }
        var fields = new long[data.Goods.Count];
        foreach (var f in file.Fields)
        {
            if (f.ShallowReserves <= 0) throw new GameDataException($"deposits.json: field '{f.Mineral}' needs positive shallowReserves.");
            fields[data.GoodIndex(f.Mineral)] = f.ShallowReserves;
        }
        return new DepositsData
        {
            Sensitivity = sens,
            FieldReserves = fields,
            File = file,
            Deposits = defs.OrderBy(d => d.City).ThenBy(d => d.Plot).ToArray(),
            ExtensionOfCity = ext,
            DepthCostMax = Fixed.FromDecimal(file.DepthCostMax),
        };
    }
}

/// <summary>A deposit in play: a data deposit, or one opened by a private Act's new pithead plot.</summary>
public sealed class Deposit
{
    public int City { get; init; }
    public int Plot { get; init; }
    public int Mineral { get; init; }
    public string Name { get; init; } = "";
    public string Size { get; init; } = "";
    public long Reserves { get; init; }
    public long Remaining { get; internal set; }
    public int DiscoveredYear { get; init; }
    public bool Discovered { get; internal set; }

    internal Deposit Clone() => (Deposit)MemberwiseClone();
}

/// <summary>Deposits in (city, plot) order of creation: data deposits first, then extensions as their Acts pass. Hashed.</summary>
public sealed class DepositState
{
    public bool Enabled { get; private init; }
    public List<Deposit> List { get; private init; } = new();

    public static DepositState Disabled() => new() { Enabled = false };
    internal static DepositState Create() => new() { Enabled = true };
    internal DepositState Clone() => new() { Enabled = Enabled, List = List.Select(d => d.Clone()).ToList() };

    internal void Hash(Action<long> w)
    {
        w(Enabled ? 1 : 0);
        if (!Enabled) return;
        w(List.Count);
        foreach (var d in List) { w(d.City); w(d.Plot); w(d.Mineral); w(d.Reserves); w(d.Remaining); w(d.Discovered ? 1 : 0); }
    }
}

/// <summary>
/// Mineral deposits (ADR-022). Each pithead plot may hold one deposit of one mineral; only the matching mine may be built on it,
/// and nothing else may use a deposit plot (proven or not). A pithead plot without a deposit is ordinary ground. Mines draw the
/// deposit down; running cost rises as it is worked out, and a worked-out deposit stops the mine.
/// </summary>
public static class Deposits
{
    internal static void Init(GameData data, WorldState s)
    {
        if (data.Deposits is null) return;
        s.Deposits = DepositState.Create();
        foreach (var d in data.Deposits.Deposits)
            s.Deposits.List.Add(new Deposit
            {
                City = d.City, Plot = d.Plot, Mineral = d.Mineral, Name = d.Name, Size = d.Size,
                Reserves = d.Reserves, Remaining = d.Reserves, DiscoveredYear = d.DiscoveredYear,
            });
        Annual(data, s, announce: false);
    }

    /// <summary>January: prove deposits whose year has come.</summary>
    internal static void Annual(GameData data, WorldState s, bool announce = true)
    {
        if (!s.Deposits.Enabled) return;
        int year = s.Year(data);
        foreach (var d in s.Deposits.List)
        {
            if (d.Discovered || d.DiscoveredYear > year) continue;
            d.Discovered = true;
            if (announce && d.DiscoveredYear > 0)
                s.Log(-1, $"{d.Name} proven near {data.Cities[d.City].Name}: a {d.Size} {data.Goods[d.Mineral].Name.ToLowerInvariant()} deposit open to a mine.");
        }
    }

    /// <summary>A private Act has added a pithead plot (the last plot of the town): open the town's extension deposit on it.</summary>
    internal static void OnExtraPlot(GameData data, WorldState s, int city, int plot)
    {
        if (!s.Deposits.Enabled || data.Deposits!.ExtensionOfCity[city] is not { } e) return;
        s.Deposits.List.Add(new Deposit
        {
            City = city, Plot = plot, Mineral = e.Mineral, Name = e.Name, Size = e.Size,
            Reserves = e.Reserves, Remaining = e.Reserves, Discovered = true,
        });
    }

    /// <summary>Whether a private Act may add a pithead plot here (it needs a seam to extend), when deposits are modelled.</summary>
    public static bool CanExtend(GameData data, int city) => data.Deposits is null || data.Deposits.ExtensionOfCity[city] is not null;

    /// <summary>The deposit under a plot, or null.</summary>
    public static Deposit? At(WorldState s, int city, int plot)
    {
        if (!s.Deposits.Enabled) return null;
        foreach (var d in s.Deposits.List) if (d.City == city && d.Plot == plot) return d;
        return null;
    }

    /// <summary>
    /// Whether this works type may stand on the plot: its plot kind fits, and, with deposits modelled, a mine needs a proven
    /// deposit of its mineral that is not worked out, while any other works needs a plot with no deposit.
    /// </summary>
    public static bool Fits(GameData data, WorldState s, int city, int plot, BuildingType bt, string kind)
    {
        if (!bt.FitsPlot(kind)) return false;
        if (!s.Deposits.Enabled) return true;
        var d = At(s, city, plot);
        if (bt.RequiresResource < 0) return d is null;
        return d is { Discovered: true } && d.Mineral == bt.RequiresResource && d.Remaining > 0;
    }

    /// <summary>Whether the town has a proven, unexhausted deposit of this mineral (legacy: the town's endowment).</summary>
    public static bool TownHas(GameData data, WorldState s, int city, int mineral)
    {
        if (!s.Deposits.Enabled) return data.Cities[city].HasResource[mineral];
        foreach (var d in s.Deposits.List)
            if (d.City == city && d.Mineral == mineral && d.Discovered && d.Remaining > 0) return true;
        return false;
    }

    /// <summary>Depth sensitivity of a method (1 without deposits data or when the method is not listed).</summary>
    public static Fixed Sensitivity(GameData data, int method) =>
        data.Deposits is { } dd && method >= 0 && method < dd.Sensitivity.Length ? dd.Sensitivity[method] : Fixed.One;

    /// <summary>
    /// Running-cost multiplier for a firm's works on this plot: 1 + DepthCostMax × share of its deposit extracted × the method's
    /// depth sensitivity (1 off deposits).
    /// </summary>
    public static Fixed CostFactor(GameData data, WorldState s, int city, int plot, int method = -1)
    {
        if (At(s, city, plot) is not { } d || d.Reserves <= 0) return Fixed.One;
        return Fixed.One + data.Deposits!.DepthCostMax * Fixed.Ratio(d.Reserves - d.Remaining, d.Reserves) * Sensitivity(data, method);
    }

    /// <summary>Depth of the national shallow field in a mineral: cumulative British output / shallow reserves, in [0, 1].</summary>
    public static Fixed FieldDepth(GameData data, WorldState s, int mineral)
    {
        if (data.Deposits is not { } dd || mineral < 0 || dd.FieldReserves[mineral] <= 0) return Fixed.Zero;
        long made = 0;
        for (int c = 0; c < s.CityCount; c++)
            if (!data.Cities[c].Abroad) made = Math2.SatAdd(made, s.Produced[s.Ix(c, mineral)]);
        return made >= dd.FieldReserves[mineral] ? Fixed.One : Fixed.Ratio(made, dd.FieldReserves[mineral]);
    }

    /// <summary>
    /// National running-cost multiplier for a mining method as the shallow field is worked out: 1 + DepthCostMax × field depth ×
    /// sensitivity. Used by the method's unit cost (diffusion, new works) and background industry's cost (ADR-022 addendum).
    /// </summary>
    public static Fixed MethodCostFactor(GameData data, WorldState s, int buildingType, int method)
    {
        if (data.Deposits is null || buildingType < 0) return Fixed.One;
        int mineral = data.BuildingTypes[buildingType].RequiresResource;
        if (mineral < 0) return Fixed.One;
        Fixed depth = FieldDepth(data, s, mineral);
        return depth <= Fixed.Zero ? Fixed.One : Fixed.One + data.Deposits.DepthCostMax * depth * Sensitivity(data, method);
    }

    /// <summary>Largest number of batches the deposit allows this week for a recipe yielding <paramref name="perBatch"/> of its mineral.</summary>
    internal static long MaxBatches(WorldState s, Building b, Recipe r, long wanted)
    {
        if (At(s, b.City, b.Plot) is not { } d) return wanted;
        foreach (var o in r.Outputs)
            if (o.Good == d.Mineral && o.Quantity > 0) return Math2.MinLong(wanted, d.Remaining / o.Quantity);
        return wanted;
    }

    internal static void Extract(GameData data, WorldState s, Building b, Recipe r, long batches)
    {
        if (At(s, b.City, b.Plot) is not { } d) return;
        foreach (var o in r.Outputs)
            if (o.Good == d.Mineral)
            {
                long before = d.Remaining;
                d.Remaining = Math2.MaxLong(0, d.Remaining - batches * o.Quantity);
                if (d.Remaining < o.Quantity) d.Remaining = 0; // a part-batch left in the ground is not worth getting
                if (d.Remaining == 0 && before > 0)
                    s.Log(b.Firm, $"The {d.Name} under {s.Firms[b.Firm].Name}'s {data.BuildingTypes[b.Type].Name} in {data.Cities[b.City].Name} is worked out.");
            }
    }
}

/// <summary>The deposit under a plot. Size is the class (small, medium, large); reserves and remaining are in units of the mineral.</summary>
public sealed record DepositSnapshot(string Mineral, string MineralName, string Name, string Size, long Reserves, long Remaining, bool Proven)
{
    public static DepositSnapshot? From(GameData data, WorldState s, int city, int plot)
    {
        if (Deposits.At(s, city, plot) is not { } d) return null;
        // An unproven deposit shows only as unproven ground: no mineral, name or size until it is found.
        return d.Discovered
            ? new DepositSnapshot(data.Goods[d.Mineral].Id, data.Goods[d.Mineral].Name, d.Name, d.Size, d.Reserves, d.Remaining, true)
            : new DepositSnapshot("", "", "Unproven ground", "", 0, 0, false);
    }
}
