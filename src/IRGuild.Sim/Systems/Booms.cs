using System.Text.Json;
using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.Random;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Systems;

// Entry booms and busts (ADR-021). Raw shape of data/game/booms.json (schema: data/schemas/game/booms.schema.json). camelCase keys.

public sealed class BoomsFile
{
    public string Calibration { get; init; } = "";
    /// <summary>Required return on operating assets over the bank rate (risk premium ρ), annual.</summary>
    public decimal RiskPremium { get; init; }
    /// <summary>Months of the trailing mean of excess returns (π − r − ρ).</summary>
    public int WindowMonths { get; init; } = 24;
    /// <summary>Months the trailing mean must stay on one side of zero before a boom (or bust) can fire.</summary>
    public int MinRunMonths { get; init; } = 24;
    /// <summary>Annual hazard once the run condition holds (the floor that stops rents persisting).</summary>
    public decimal BaseHazardPerYear { get; init; }
    /// <summary>Extra annual hazard per unit of trailing excess return.</summary>
    public decimal HazardPerExcess { get; init; }
    /// <summary>Share of the return gap a boom closes: entrants add closeShare × gap / (r + ρ) of the town's current monthly output (capped).</summary>
    public decimal CloseShare { get; init; }
    /// <summary>Largest single boom step (entrants add at most maxStep × the town's output); busts are capped at half of it.</summary>
    public decimal MaxStep { get; init; }
    /// <summary>Floor on the background capacity factor that busts cut once no entrants are left.</summary>
    public decimal MinFactor { get; init; } = 0.5m;
    /// <summary>Entrants' output is capped at (maxFactor − 1) × the town's output when the boom fires.</summary>
    public decimal MaxFactor { get; init; } = 8m;
    /// <summary>Busts: annual hazard multiplier relative to booms (0 = no busts).</summary>
    public decimal BustHazardShare { get; init; } = 1m;
    /// <summary>Entrants' running cost relative to the recipe's (economy backgroundCostMultiplier is the old background's). New capital
    /// with the national technique: near a firm's own cost.</summary>
    public decimal EntrantCostMultiplier { get; init; } = 1.6m;
    /// <summary>Bank rate used when lenders.json is absent.</summary>
    public decimal FallbackRate { get; init; } = 0.05m;
}

public sealed class BoomsData
{
    public required BoomsFile File { get; init; }
    public Fixed RiskPremium { get; private init; }
    public Fixed BaseHazard { get; private init; }
    public Fixed HazardPerExcess { get; private init; }
    public Fixed CloseShare { get; private init; }
    public Fixed MaxStep { get; private init; }
    public Fixed MinFactor { get; private init; }
    public Fixed MaxFactor { get; private init; }
    public Fixed BustShare { get; private init; }
    public Fixed FallbackRate { get; private init; }
    public Fixed EntrantCostMultiplier { get; private init; }
    /// <summary>Per city × good: whether the town has background output of the good (a hinterland endowment or a workshop recipe).</summary>
    public required bool[] HasBackground { get; init; }
    /// <summary>Per city × good: the recipe boom entrants run (the town's background recipe, else the first recipe making it; −1 none or abroad).</summary>
    public required int[] EntrantRecipe { get; init; }

    public static BoomsData Parse(string json, GameData data)
    {
        var f = JsonSerializer.Deserialize<BoomsFile>(json, WagesData.JsonOptions) ?? throw new GameDataException("Empty booms.json.");
        if (f.WindowMonths < 1 || f.MinRunMonths < 1) throw new GameDataException("booms.json: windowMonths and minRunMonths must be >= 1.");
        int G = data.Goods.Count;
        var has = new bool[data.Cities.Count * G];
        foreach (var c in data.Cities)
        {
            foreach (var e in c.Endowments) has[c.Index * G + e.Good] = true;
            foreach (var ind in c.Industries) has[c.Index * G + data.Recipes[ind.Recipe].Outputs[0].Good] = true;
        }
        var entrant = Enumerable.Repeat(-1, data.Cities.Count * G).ToArray();
        foreach (var c in data.Cities)
        {
            if (c.Abroad) continue;
            foreach (var ind in c.Industries)
            {
                int ix = c.Index * G + data.Recipes[ind.Recipe].Outputs[0].Good;
                if (entrant[ix] < 0) entrant[ix] = ind.Recipe;
            }
            for (int r = 0; r < data.Recipes.Count; r++)
            {
                int ix = c.Index * G + data.Recipes[r].Outputs[0].Good;
                if (entrant[ix] < 0) entrant[ix] = r;
            }
        }
        return new BoomsData
        {
            File = f, HasBackground = has, EntrantRecipe = entrant,
            RiskPremium = Fixed.FromDecimal(f.RiskPremium), BaseHazard = Fixed.FromDecimal(f.BaseHazardPerYear),
            HazardPerExcess = Fixed.FromDecimal(f.HazardPerExcess), CloseShare = Fixed.FromDecimal(f.CloseShare),
            MaxStep = Fixed.FromDecimal(f.MaxStep), MinFactor = Fixed.FromDecimal(f.MinFactor), MaxFactor = Fixed.FromDecimal(f.MaxFactor),
            BustShare = Fixed.FromDecimal(f.BustHazardShare), FallbackRate = Fixed.FromDecimal(f.FallbackRate),
            EntrantCostMultiplier = Fixed.FromDecimal(f.EntrantCostMultiplier),
        };
    }
}

/// <summary>Per city × good: entrants' monthly output (units), background capacity factor (busts), trailing excess return of firms' works,
/// run length (months; negative = losses), and the cumulative output seen last month. Hashed.</summary>
public sealed class BoomState
{
    public bool Enabled { get; private init; }
    public Fixed[] Factor { get; private init; } = Array.Empty<Fixed>();
    public long[] Extra { get; private init; } = Array.Empty<long>();
    public long[] SeenProduced { get; private init; } = Array.Empty<long>();
    public Fixed[] Excess { get; private init; } = Array.Empty<Fixed>();
    public int[] Run { get; private init; } = Array.Empty<int>();
    public int[] LastEventYear { get; private init; } = Array.Empty<int>();
    internal Rng Rng { get; private init; } = new(0, 0);

    public static BoomState Disabled() => new() { Enabled = false };
    internal static BoomState Create(int n, ulong seed) => new()
    {
        Enabled = true, Factor = Enumerable.Repeat(Fixed.One, n).ToArray(), Extra = new long[n], SeenProduced = new long[n], Excess = new Fixed[n], Run = new int[n],
        LastEventYear = Enumerable.Repeat(-1, n).ToArray(), Rng = Rng.ForSubsystem(seed, "booms"),
    };
    internal BoomState Clone() => new()
    {
        Enabled = Enabled, Factor = (Fixed[])Factor.Clone(), Extra = (long[])Extra.Clone(), SeenProduced = (long[])SeenProduced.Clone(), Excess = (Fixed[])Excess.Clone(), Run = (int[])Run.Clone(),
        LastEventYear = (int[])LastEventYear.Clone(), Rng = Rng.Clone(),
    };

    internal void Hash(Action<long> w)
    {
        w(Enabled ? 1 : 0);
        if (!Enabled) return;
        foreach (var x in Factor) w(x.Raw);
        foreach (var x in Extra) w(x);
        foreach (var x in SeenProduced) w(x);
        foreach (var x in Excess) w(x.Raw);
        foreach (var x in Run) w(x);
        foreach (var x in LastEventYear) w(x);
        w((long)Rng.State); w((long)Rng.Increment);
    }
}

/// <summary>
/// Entry booms and busts (ADR-021). Each month, for every town × good, firms' works whose main output is
/// that good earn a return on operating assets π (last month's profit × 12 over the works' build cost). The trailing mean E of
/// π − (bank rate + ρ) feeds a hazard: once E has stayed positive for MinRunMonths, a boom fires with annual probability
/// λ0 + κ·E; entrants then add closeShare × E / (r + ρ) (capped) of the town's monthly output of that good, run as background
/// workshops (EconomySystems.BoomEntrants), which closes most of the gap through prices. Sizing by the whole town's output, not
/// the background's, lets booms bite where firms dominate. Sustained losses can, symmetrically, trigger a bust: entrants leave
/// first, then the town's own background capacity shrinks. Excess profit, not the player's own, drives it.
/// One uniform draw per town × good per month, whatever the data, keeps the stream stable.
/// </summary>
public static class BoomSystem
{
    internal static void Init(GameData data, WorldState s)
    {
        if (data.Booms is null) return;
        s.Booms = BoomState.Create(s.CityCount * s.GoodCount, s.Seed);
    }

    /// <summary>Background capacity factor for a town × good (1 without booms.json).</summary>
    public static Fixed Factor(WorldState s, int ix) => s.Booms.Enabled ? s.Booms.Factor[ix] : Fixed.One;

    /// <summary>Required return r + ρ this year.</summary>
    public static Fixed Hurdle(GameData data, WorldState s)
    {
        var bd = data.Booms!;
        Fixed r = data.Credit is { } cd ? cd.BankRate(s.Year(data)) : bd.FallbackRate;
        return r + bd.RiskPremium;
    }

    /// <summary>Current annual hazard of a boom (positive) or bust (negative) in this sector; zero before the run condition holds.</summary>
    public static Fixed Hazard(GameData data, WorldState s, int ix)
    {
        var bd = data.Booms;
        if (bd is null || !s.Booms.Enabled) return Fixed.Zero;
        var b = s.Booms;
        int run = b.Run[ix];
        if (run >= bd.File.MinRunMonths) return bd.BaseHazard + bd.HazardPerExcess * b.Excess[ix];
        if (run <= -bd.File.MinRunMonths) return -(bd.BustShare * (bd.BaseHazard + bd.HazardPerExcess * (Fixed.Zero - b.Excess[ix])));
        return Fixed.Zero;
    }

    internal static void MonthEnd(GameData data, WorldState s)
    {
        var bd = data.Booms;
        if (bd is null || !s.Booms.Enabled) return;
        var b = s.Booms;
        int n = s.CityCount * s.GoodCount;
        var profit = new long[n];
        var capital = new long[n];
        foreach (var w in s.Buildings)
        {
            if (s.Firms[w.Firm].Bankrupt) continue;
            var m = Tech.Technology.Of(data, w);
            int ix = s.Ix(w.City, data.Recipes[m.Recipe].Outputs[0].Good);
            profit[ix] = Math2.SatAdd(profit[ix], w.ProfitLastMonth * 12);
            capital[ix] = Math2.SatAdd(capital[ix], m.BuildCostPerLevel * w.Level);
        }
        Fixed hurdle = Hurdle(data, s), alpha = Fixed.Ratio(1, bd.File.WindowMonths);
        int year = s.Year(data);
        for (int ix = 0; ix < n; ix++)
        {
            Fixed u = b.Rng.NextUnit(); // drawn for every sector every month
            long output = Math2.MaxLong(0, s.Produced[ix] - b.SeenProduced[ix]);
            b.SeenProduced[ix] = s.Produced[ix];
            if (!bd.HasBackground[ix] && bd.EntrantRecipe[ix] < 0) continue;
            Fixed x = capital[ix] > 0 ? Fixed.Ratio(profit[ix], capital[ix]) - hurdle : Fixed.Zero;
            if (capital[ix] <= 0) { b.Excess[ix] = b.Excess[ix] - alpha * b.Excess[ix]; b.Run[ix] = 0; continue; }
            b.Excess[ix] = b.Excess[ix] + alpha * (x - b.Excess[ix]);
            b.Run[ix] = b.Excess[ix] > Fixed.Zero ? Math2.MaxInt(1, b.Run[ix] + 1) : b.Excess[ix] < Fixed.Zero ? Math2.MinInt(-1, b.Run[ix] - 1) : 0;
            Fixed h = Hazard(data, s, ix);
            if (h == Fixed.Zero) continue;
            Fixed monthly = (h < Fixed.Zero ? -h : h) / Fixed.FromInt(12);
            if (u >= monthly) continue;
            int c = ix / s.GoodCount, g = ix % s.GoodCount;
            Fixed gap = (b.Excess[ix] < Fixed.Zero ? -b.Excess[ix] : b.Excess[ix]) / Fixed.Max(hurdle, Fixed.Ratio(1, 100));
            if (h > Fixed.Zero)
            {
                if (bd.EntrantRecipe[ix] < 0 || output <= 0) continue;
                Fixed step = Fixed.Min(bd.MaxStep, bd.CloseShare * gap);
                long cap = (bd.MaxFactor - Fixed.One).MulRound(output);
                b.Extra[ix] = Math2.MinLong(Math2.MaxLong(b.Extra[ix], cap), Math2.SatAdd(b.Extra[ix], step.MulRound(output)));
                s.Log(-1, $"A {data.Goods[g].Name.ToLowerInvariant()} boom in {data.Cities[c].Name}: years of fat profits draw in new capital, and output there rises by {step.MulRound(100)}%.");
            }
            else
            {
                Fixed step = Fixed.Min(bd.MaxStep / Fixed.FromInt(2), bd.CloseShare * gap);
                if (b.Extra[ix] > 0) b.Extra[ix] = Math2.MaxLong(0, b.Extra[ix] - step.MulRound(Math2.MaxLong(output, b.Extra[ix])));
                else if (bd.HasBackground[ix]) b.Factor[ix] = Fixed.Max(bd.MinFactor, b.Factor[ix] * (Fixed.One - step));
                else continue;
                s.Log(-1, $"A slump in {data.Goods[g].Name.ToLowerInvariant()} at {data.Cities[c].Name}: after years of losses, small makers shut and output there falls by {step.MulRound(100)}%.");
            }
            b.Excess[ix] = b.Excess[ix] * (Fixed.One - bd.CloseShare);
            b.Run[ix] = 0;
            b.LastEventYear[ix] = year;
        }
    }
}
