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
    public bool HasMarket(int c, int g) => Data.Cities[c].HasMarket[g];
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
        var p = Data.Paths[from, to];
        return (long)Math.Ceiling(Num.D(Data.Goods[g].WeightTonnes) * q * p.CostFarthingsPerTonne);
    }

    /// <summary>Commands issued through this context (for traces and tests).</summary>
    public List<SimCommand> Issued { get; } = new();
    public void Issue(SimCommand cmd) { Sim.Enqueue(cmd); Issued.Add(cmd); }

    /// <summary>Net worth as the sim reports it (liquidation value since Phase 1 commit 9cdbea4).</summary>
    public long NetWorth() => Firm.NetWorth;
}

public static class Num
{
    public static double D(IRGuild.Sim.Numerics.Fixed f) => f.Raw / (double)IRGuild.Sim.Numerics.Fixed.OneRaw;
}
