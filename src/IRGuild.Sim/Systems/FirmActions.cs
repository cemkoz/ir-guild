using IRGuild.Sim.Numerics;
using IRGuild.Sim.Data;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Systems;

/// <summary>Validated firm actions shared by player commands and the AI. Each returns false with a reason on rejection.</summary>
internal static class FirmActions
{
    /// <summary>Whether the town has what the works type needs underground: a proven deposit of its mineral (ADR-025).</summary>
    public static bool CanBuildAt(GameData data, WorldState s, int city, BuildingType bt) =>
        bt.RequiresResource < 0 || Deposits.TownHas(data, s, city, bt.RequiresResource);

    /// <summary>Whether the works type may stand on this plot (plot kind and, for pithead plots, the deposit under it).</summary>
    public static bool Fits(GameData data, WorldState s, int city, int plot, BuildingType bt) =>
        Deposits.Fits(data, s, city, plot, bt, PlotKind(data, s, city, plot));

    // Plots: the city's data plots (indices 0..n-1), then extra plots created by private Acts (ADR-011), ids "<kind>-x<n>",
    // in the order the Acts passed. An extra plot is reserved for its promoter.

    /// <summary>Number of plots in the city now (data plots plus extra plots from private Acts).</summary>
    public static int PlotCount(GameData data, WorldState s, int city)
    {
        int n = data.Cities[city].PlotIds.Length;
        foreach (var e in s.Politics.ExtraPlots) if (e.City == city) n++;
        return n;
    }

    private static int ExtraOrdinal(GameData data, WorldState s, int city, int plot, out Politics.ExtraPlot extra)
    {
        int k = plot - data.Cities[city].PlotIds.Length, i = 0;
        foreach (var e in s.Politics.ExtraPlots)
        {
            if (e.City != city) continue;
            if (i == k) { extra = e; return i; }
            i++;
        }
        extra = default;
        return -1;
    }

    /// <summary>Plot kind index into <see cref="GameData.PlotKindNames"/>.</summary>
    public static int PlotKindIndex(GameData data, WorldState s, int city, int plot)
    {
        var c = data.Cities[city];
        if (plot < c.PlotIds.Length) return Array.IndexOf(GameData.PlotKindNames, c.PlotKinds[plot]);
        return ExtraOrdinal(data, s, city, plot, out var e) >= 0 ? e.Kind : -1;
    }

    public static string PlotKind(GameData data, WorldState s, int city, int plot) => GameData.PlotKindNames[PlotKindIndex(data, s, city, plot)];

    public static string PlotId(GameData data, WorldState s, int city, int plot)
    {
        var c = data.Cities[city];
        if (plot < c.PlotIds.Length) return c.PlotIds[plot];
        int k = plot - c.PlotIds.Length, i = 0;
        var counts = new int[GameData.PlotKindNames.Length];
        foreach (var e in s.Politics.ExtraPlots)
        {
            if (e.City != city) continue;
            counts[e.Kind]++;
            if (i++ == k) return $"{GameData.PlotKindNames[e.Kind]}-x{counts[e.Kind]}";
        }
        return "?";
    }

    /// <summary>Plot index for an id ("riverside-2" or "riverside-x1"), or -1.</summary>
    public static int PlotIndex(GameData data, WorldState s, int city, string plotId)
    {
        int i = data.Cities[city].PlotIndex(plotId);
        if (i >= 0) return i;
        int n = PlotCount(data, s, city);
        for (int p = data.Cities[city].PlotIds.Length; p < n; p++) if (PlotId(data, s, city, p) == plotId) return p;
        return -1;
    }

    /// <summary>The firm an extra plot is reserved for, or -1 (data plots are open to all).</summary>
    public static int PlotReservedFor(GameData data, WorldState s, int city, int plot) =>
        plot >= data.Cities[city].PlotIds.Length && ExtraOrdinal(data, s, city, plot, out var e) >= 0 ? e.Firm : -1;

    private static bool UsableBy(GameData data, WorldState s, int city, int plot, int firm)
    {
        int r = PlotReservedFor(data, s, city, plot);
        return r < 0 || r == firm;
    }

    /// <summary>First free plot in the city that suits the building type (and is open to the firm), or -1.</summary>
    public static int FreePlot(GameData data, WorldState s, int city, BuildingType bt, int firm = -1)
    {
        int n = PlotCount(data, s, city);
        for (int p = 0; p < n; p++)
            if (Fits(data, s, city, p, bt) && !PlotTaken(s, city, p) && UsableBy(data, s, city, p, firm)) return p;
        return -1;
    }

    public static bool PlotTaken(WorldState s, int city, int plot)
    {
        foreach (var b in s.Buildings) if (b.City == city && b.Plot == plot) return true;
        return false;
    }

    /// <summary>
    /// The plot an AI firm would take: a free suitable plot whose kind keeps at least the scenario's reserve share of
    /// that kind free afterwards, preferring the kind with the most room. -1 if none.
    /// </summary>
    public static int AiPlot(GameData data, WorldState s, int city, BuildingType bt, int firm = -1)
    {
        int n = PlotCount(data, s, city);
        int best = -1;
        long bestNum = -1, bestDen = 1;
        for (int p = 0; p < n; p++)
        {
            string kind = PlotKind(data, s, city, p);
            if (!Fits(data, s, city, p, bt) || PlotTaken(s, city, p) || !UsableBy(data, s, city, p, firm)) continue;
            long total = 0, free = 0;
            for (int q = 0; q < n; q++)
            {
                if (PlotKind(data, s, city, q) != kind) continue;
                total++;
                if (!PlotTaken(s, city, q)) free++;
            }
            if ((free - 1) * Fixed.OneRaw < data.Scenario.AiPlotReserveShare.Raw * total) continue;
            // Compare (free-1)/total across kinds without division; first plot wins ties.
            if (best < 0 || (free - 1) * bestDen > bestNum * total) { best = p; bestNum = free - 1; bestDen = total; }
        }
        return best;
    }

    /// <summary>Whether a firm could put this building up in the city now (resources and a free suitable plot).</summary>
    public static bool CanBuildNow(GameData data, WorldState s, int city, BuildingType bt) =>
        CanBuildAt(data, s, city, bt) && FreePlot(data, s, city, bt) >= 0;

    public static bool CanBuildNow(GameData data, WorldState s, int city, BuildingType bt, int firm) =>
        CanBuildAt(data, s, city, bt) && FreePlot(data, s, city, bt, firm) >= 0;

    /// <param name="method">Production method (ADR-012); -1 = the cheapest available now.</param>
    public static Building? Build(GameData data, WorldState s, Firm f, int city, int type, out string? error, bool free = false, int plot = -1, int method = -1)
    {
        var bt = data.BuildingTypes[type];
        var m = method >= 0 ? data.Technology.Methods[method] : Tech.Technology.BestNew(data, s, type, firm: f.Index);
        long cost = m.BuildCostPerLevel;
        var c = data.Cities[city];
        error = null;
        if (plot < 0) plot = FreePlot(data, s, city, bt, f.Index);
        if (f.Bankrupt) error = "The firm is bankrupt.";
        else if (!CanBuildAt(data, s, city, bt))
            error = $"{char.ToUpperInvariant(Article(bt.Name)[0])}{Article(bt.Name)[1..]} {bt.Name} needs a proven {data.Goods[bt.RequiresResource].Name.ToLowerInvariant()} deposit, which {data.Cities[city].Name} lacks.";
        else if (plot < 0 || plot >= PlotCount(data, s, city))
            error = $"There is no free {PlotPhrase(bt)} in {c.Name} for {Article(bt.Name)} {bt.Name}.";
        else if (!bt.FitsPlot(PlotKind(data, s, city, plot)))
            error = $"{Cap(Article(bt.Name))} {bt.Name} can't go on a {PlotKind(data, s, city, plot)} plot; it needs a {PlotPhrase(bt)}.";
        else if (!Fits(data, s, city, plot, bt)) error = DepositMismatch(data, s, city, plot, bt);
        else if (PlotTaken(s, city, plot)) error = $"That plot in {c.Name} is already taken.";
        else if (!UsableBy(data, s, city, plot, f.Index)) error = $"That plot in {c.Name} was granted by private Act to another family.";
        else if (m.BuildingType != type) error = $"{m.Name} is not a method for {Article(bt.Name)} {bt.Name}.";
        else if (m.BackgroundOnly) error = $"{m.Name} is not worked in a manufactory.";
        else if (!free && !Tech.Technology.Available(data, s, m, f.Index)) error = $"{m.Name} is not available until {m.FromYear}.";
        else if (!free && Tech.Technology.Obsolete(data, s, m)) error = $"Nobody builds {m.Name} any more; the trade has moved on.";
        else if (!free && f.Spendable < cost) error = $"Not enough cash or credit to build {Article(bt.Name)} {bt.Name}.";
        if (error != null) return null;

        if (!free)
        {
            f.Cash -= cost;
            f.InvestmentThisMonth += cost;
        }
        var b = new Building { Id = s.NextEntityId++, Firm = f.Index, City = city, Type = type, BuiltTick = s.Tick, Plot = plot, Method = m.Index };
        s.Buildings.Add(b);
        if (!free) s.Log(f.Index, $"{f.Name} built {Article(bt.Name)} {bt.Name} in {data.Cities[city].Name}.");
        return b;
    }

    private static string DepositMismatch(GameData data, WorldState s, int city, int plot, BuildingType bt)
    {
        var d = Deposits.At(s, city, plot);
        if (d is null) return $"There is no {data.Goods[bt.RequiresResource].Name.ToLowerInvariant()} under that plot.";
        if (!d.Discovered) return "That ground is unproven: nothing can be sunk or built there yet.";
        if (d.Remaining <= 0) return $"The {d.Name} there is worked out.";
        if (bt.RequiresResource < 0) return $"That plot holds the {d.Name}; only a mine for its {data.Goods[d.Mineral].Name.ToLowerInvariant()} may go there.";
        return $"That plot holds {data.Goods[d.Mineral].Name.ToLowerInvariant()} (the {d.Name}), not {data.Goods[bt.RequiresResource].Name.ToLowerInvariant()}.";
    }

    private static string Cap(string w) => char.ToUpperInvariant(w[0]) + w[1..];

    private static string PlotPhrase(BuildingType bt) =>
        bt.PlotKinds.Length == 0 ? "plot" : string.Join(" or ", bt.PlotKinds) + " plot";

    internal static string Article(string noun) => "aeiouAEIOU".Contains(noun[0]) ? "an" : "a";

    public static long UpgradeCost(GameData data, Building b) => Tech.Technology.Of(data, b).BuildCostPerLevel * b.Level;

    /// <summary>Re-equip a works (all its levels) with a later method of its lineage (ADR-012).</summary>
    public static bool Retrofit(GameData data, WorldState s, Firm f, Building b, int method, out string? error)
    {
        var m = data.Technology.Methods[method];
        long cost = Tech.Technology.RetrofitCost(data, s, b, m);
        error = f.Bankrupt ? "The firm is bankrupt." : Tech.Technology.RetrofitBlocked(data, s, b, m)
            ?? (f.Spendable < cost ? "Not enough cash or credit to re-equip." : null);
        if (error != null) return false;
        f.Cash -= cost;
        f.InvestmentThisMonth += cost;
        b.Method = m.Index;
        s.Log(f.Index, $"{f.Name} re-equipped its {data.BuildingTypes[b.Type].Name} in {data.Cities[b.City].Name} with {m.Name}.");
        return true;
    }

    public static bool Upgrade(GameData data, WorldState s, Firm f, Building b, out string? error)
    {
        long cost = UpgradeCost(data, b);
        error = f.Spendable < cost ? "Not enough cash or credit to expand." : null;
        if (error != null) return false;
        f.Cash -= cost;
        f.InvestmentThisMonth += cost;
        b.Level++;
        s.Log(f.Index, $"{f.Name} expanded its {data.BuildingTypes[b.Type].Name} in {data.Cities[b.City].Name} to size {b.Level}.");
        return true;
    }

    public static void Demolish(GameData data, WorldState s, Firm f, Building b)
    {
        var bt = data.BuildingTypes[b.Type];
        long invested = 0, unit = Tech.Technology.Of(data, b).BuildCostPerLevel;
        for (int l = 1; l <= b.Level; l++) invested += unit * l;
        long refund = data.Scenario.DemolishRefundShare.MulRound(invested);
        f.Cash += refund;
        s.Buildings.Remove(b);
        s.Log(f.Index, $"{f.Name} sold its {bt.Name} in {data.Cities[b.City].Name}.");
    }
}
