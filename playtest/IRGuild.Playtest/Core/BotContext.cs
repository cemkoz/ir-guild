using IRGuild.Sim;
using IRGuild.Sim.Commands;
using IRGuild.Sim.Data;

namespace IRGuild.Playtest.Core;

/// <summary>
/// Everything a bot may see and do in one tick, for one firm: the current snapshot, price-impact quotes
/// and a command queue. Bots never touch sim internals; this is the same surface a human client has
/// (CONTRACT.md v1). Works on a live sim or on a Clone() inside a planner.
/// </summary>
public sealed class BotContext
{
    public Simulation Sim { get; }
    public GameData Data => Sim.Data;
    public string FirmId { get; }
    public WorldSnapshot Snap { get; }
    public long Tick => Sim.Tick;
    /// <summary>Months since the start (bots decide monthly; one tick is a day since ADR-004).</summary>
    public long MonthIndex => Sim.Tick / Simulation.TicksPerMonth;
    public FirmSnapshot Firm { get; }
    private readonly Dictionary<(string, string), long> _inv = new();

    public BotContext(Simulation sim, string firmId, WorldSnapshot? snap = null)
    {
        Sim = sim;
        FirmId = firmId;
        Snap = snap ?? sim.Snapshot();
        Firm = Snap.Firms.First(f => f.Id == firmId);
        foreach (var i in Firm.Inventory) _inv[(i.City, i.Good)] = i.Quantity;
    }

    public long Inv(string city, string good) => _inv.TryGetValue((city, good), out var q) ? q : 0;
    public IEnumerable<BuildingSnapshot> MyBuildings => Snap.Buildings.Where(b => b.Firm == FirmId);
    public IEnumerable<RouteSnapshot> MyRoutes => Snap.Routes.Where(r => r.Firm == FirmId);

    public MarketSnapshot Market(int c, int g) => Snap.Cities[c].Markets[g];
    /// <summary>A market this firm can trade in: ports abroad only where it holds an agency (ADR-024).</summary>
    public bool HasMarket(int c, int g) => Data.Cities[c].HasMarket[g] && (!Data.Cities[c].Abroad || (Firm.Agencies?.Contains(Data.Cities[c].Id) ?? false));
    public long Stock(int c, int g) => Market(c, g).Stock;
    public long Price(int c, int g) => Market(c, g).PriceFarthings;

    /// <summary>Free plots in city c that fit building type bt (the sim's own rule: BuildingType.FitsPlot).</summary>
    public int FreePlots(int c, IRGuild.Sim.Data.BuildingType bt) =>
        Snap.Cities[c].Plots.Count(p => p.Building is null && bt.FitsPlot(p.Kind));

    public long QuoteBuy(int c, int g, long q) => q <= 0 ? 0 : Sim.QuoteBuy(Data.Cities[c].Id, Data.Goods[g].Id, q);
    public long QuoteSell(int c, int g, long q) => q <= 0 ? 0 : Sim.QuoteSell(Data.Cities[c].Id, Data.Goods[g].Id, q);

    public long Carriage(int from, int to, int g, long q)
    {
        if (from == to) return 0;
        var (p, perTonne) = Path(from, to, g);
        return p.Reachable ? (long)Math.Ceiling(Num.D(Data.Goods[g].WeightTonnes) * q * perTonne) : long.MaxValue / 4;
    }

    private readonly Dictionary<(int, int, int), (IRGuild.Sim.Data.PathInfo, long)> _paths = new();
    /// <summary>Cheapest current path and freight per tonne (ADR-007: per good, era and congestion), cached per tick.</summary>
    public (IRGuild.Sim.Data.PathInfo Path, long PerTonne) Path(int from, int to, int g)
    {
        if (!_paths.TryGetValue((from, to, g), out var v)) _paths[(from, to, g)] = v = Sim.Path(from, to, g);
        return v;
    }
    public bool Reachable(int from, int to, int g) => from == to || (Path(from, to, g).Path.Reachable && Risk(from, to, g).Closed is null);

    private readonly Dictionary<(int, int, int), (double, string?)> _risk = new();
    /// <summary>Chance a cargo is lost on the current path (ADR-008 marine and war risk), and why it is closed (null if open).</summary>
    public (double LossRate, string? Closed) Risk(int from, int to, int g)
    {
        if (from == to) return (0, null);
        if (!_risk.TryGetValue((from, to, g), out var v))
        {
            var (lp, closed) = Sim.PathRisk(Path(from, to, g).Path);
            _risk[(from, to, g)] = v = (lp / 1000.0, closed);
        }
        return v;
    }
    public int LagMonths(int from, int to, int g) =>
        from == to ? 0 : (Path(from, to, g).Path.LagDays + Simulation.TicksPerMonth - 1) / Simulation.TicksPerMonth;

    /// <summary>Commands issued through this context (for traces and tests).</summary>
    public List<SimCommand> Issued { get; } = new();
    /// <summary>ADR-036: whether the house has the know-how to build this works type now (snapshot build gate; true when tiers are off).</summary>
    public bool MayBuild(IRGuild.Sim.Data.BuildingType bt) =>
        Snap.Experience?.FirstOrDefault(e => e.Firm == FirmId)?.Build.FirstOrDefault(b => b.BuildingType == bt.Id) is not { Ok: false };

    public void Issue(SimCommand cmd) { Sim.Enqueue(cmd); Issued.Add(cmd); }

    /// <summary>Net worth as the sim reports it (liquidation value since Phase 1 commit 9cdbea4).</summary>
    public long NetWorth() => Firm.NetWorth;
}

public static class Num
{
    public static double D(IRGuild.Sim.Numerics.Fixed f) => f.Raw / (double)IRGuild.Sim.Numerics.Fixed.OneRaw;
}
