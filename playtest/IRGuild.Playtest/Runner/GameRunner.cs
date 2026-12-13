using IRGuild.Playtest.Agents;
using IRGuild.Playtest.Core;
using IRGuild.Playtest.Policies;
using IRGuild.Sim;
using IRGuild.Sim.Data;

namespace IRGuild.Playtest.Runner;

/// <summary>Year-end state. Debt = credit drawn (−cash when negative); Profit = sum of the year's monthly operating profit.</summary>
public sealed record YearRow(int Year, long NetWorth, long Cash, bool Bankrupt, long Debt = 0, long Profit = 0, long CreditLimit = 0);
public sealed record MarketStat(string City, string Good, double Cv, double Min, double Max, bool Clamped)
{
    public bool Flagged(double cvLimit) => Cv > cvLimit || Clamped;
}
public sealed record AiOutcome(string Firm, long StartNetWorth, long FinalNetWorth, bool Bankrupt);

/// <summary>One bot seat in one world.</summary>
public sealed record SeatResult(string Agent, string Firm, long StartNetWorth, IReadOnlyList<YearRow> Yearly, int Rejections)
{
    public long FinalNetWorth => Yearly.Count == 0 ? StartNetWorth : Yearly[^1].NetWorth;
    public bool Bankrupt => Yearly.Count > 0 && Yearly[^1].Bankrupt;
    public double Cagr(int years) => Stats.Cagr(StartNetWorth, FinalNetWorth, years);
    public double MaxDrawdown
    {
        get
        {
            double peak = StartNetWorth, dd = 0;
            foreach (var y in Yearly)
            {
                peak = Math.Max(peak, y.NetWorth);
                if (peak > 0) dd = Math.Max(dd, 1 - y.NetWorth / peak);
            }
            return dd;
        }
    }
}

public sealed record WorldResult(string Scenario, ulong Seed, string StartOption, int Years, IReadOnlyList<SeatResult> Seats,
    IReadOnlyList<AiOutcome> Ai, IReadOnlyList<MarketStat> Markets, long Ms, string FinalHash,
    long MonthlyMovesOver10Pct = 0, long MarketMonths = 0)
{
    public IReadOnlyDictionary<string, IReadOnlyList<YearRow>> AiYearly { get; init; } = new Dictionary<string, IReadOnlyList<YearRow>>();
}

public static class Stats
{
    public static double Cagr(long start, long end, int years) =>
        start <= 0 || years <= 0 ? 0 : end <= 0 ? -1 : Math.Pow((double)end / start, 1.0 / years) - 1;
}

/// <summary>
/// Plays one world. Seat 0 is the "player" firm; further seats are external (non-AI) firms. The
/// scenario's AI rivals always play too. Seats act in a rotating order each tick so no seat always
/// trades first. An empty seat list is the AI-only baseline.
/// </summary>
public static class GameRunner
{
    public const string Baseline = "baseline_no_player";

    private static YearRow Row(WorldSnapshot s, FirmSnapshot f, Dictionary<string, long> profit) =>
        new(s.Year - 1, f.NetWorth, f.Cash, f.Bankrupt, Math.Max(0, -f.Cash), profit.TryGetValue(f.Id, out var p) ? p : 0, f.CreditLimit);

    public static IAgent MakeAgent(string spec, ulong seed)
    {
        // Forms: passive | exploit_split_pump | <persona>[:utility|rollout|random|external=<cmd>[+rollouts]]
        if (spec == "passive") return new PassiveAgent();
        if (spec == "exploit_split_pump") return new SplitOrderPumpAgent();
        if (spec == "exploit_corner") return new CornerProbeAgent();
        var parts = spec.Split(':', 2);
        var persona = Persona.Presets.FirstOrDefault(p => p.Name == parts[0]) ?? throw new ArgumentException($"unknown persona '{parts[0]}'");
        string pol = parts.Length > 1 ? parts[1] : "utility";
        IPolicy policy = pol switch
        {
            "utility" => new UtilityPolicy(),
            "rollout" => new RolloutPolicy(),
            "random" => new RandomPolicy((int)(seed % int.MaxValue)),
            _ when pol.StartsWith("external=", StringComparison.Ordinal) => MakeExternal(pol["external=".Length..]),
            _ => throw new ArgumentException($"unknown policy '{pol}'"),
        };
        return new PolicyAgent(spec, persona, policy);
    }

    private static ExternalPolicy MakeExternal(string cmdline)
    {
        bool roll = cmdline.EndsWith("+rollouts", StringComparison.Ordinal);
        if (roll) cmdline = cmdline[..^"+rollouts".Length];
        var parts = cmdline.Split(' ', 2);
        return new ExternalPolicy("external", parts[0], parts.Length > 1 ? parts[1] : "", roll);
    }

    public static WorldResult Run(GameData data, ulong seed, int years, IReadOnlyList<string> specs, string scenario,
        string startOption = "merchant", Action<Simulation, WorldSnapshot, IReadOnlyList<string>>? onMonth = null, int? aiHouses = null, string? aiDifficulty = null)
    {
        var wall = System.Diagnostics.Stopwatch.StartNew();
        var seatSpecs = specs.Where(s => s != Baseline).ToList();
        int n = seatSpecs.Count;
        var firmIds = Enumerable.Range(0, n).Select(i => i == 0 ? Simulation.PlayerFirmId : $"bot_{i}").ToList();
        var sim = new Simulation(data, seed, n == 0 ? null : startOption, withPlayer: n > 0,
            externalFirms: n > 1 ? firmIds.Skip(1).ToList() : null, aiHouses: aiHouses, aiDifficulty: aiDifficulty);
        // Agent RNG streams differ per seat so two copies of a random policy don't move in lockstep.
        var agents = seatSpecs.Select((s, i) => MakeAgent(s, seed * 1000 + (ulong)i)).ToList();

        var snap0 = sim.Snapshot();
        var startNw = firmIds.Select(id => snap0.Firms.First(f => f.Id == id).NetWorth).ToList();
        var aiStart = snap0.Firms.Where(f => f.IsAi).ToDictionary(f => f.Id, f => f.NetWorth);
        var yearly = firmIds.Select(_ => new List<YearRow>()).ToList();
        var aiIds = snap0.Firms.Where(f => f.IsAi).Select(f => f.Id).ToList();
        var aiYearly = aiIds.Select(_ => new List<YearRow>()).ToList();
        var profitAcc = new Dictionary<string, long>();
        var rejections = new int[n];
        var prices = new SortedDictionary<(int, int), List<double>>();
        for (int c = 0; c < data.Cities.Count; c++)
            for (int g = 0; g < data.Goods.Count; g++)
                if (data.Cities[c].HasMarket[g]) prices[(c, g)] = new List<double>();

        long bigMoves = 0, marketMonths = 0;
        var lastPrice = new Dictionary<(int, int), long>();
        foreach (var k in prices.Keys) lastPrice[k] = snap0.Cities[k.Item1].Markets[k.Item2].PriceFarthings;
        for (int t = 0; t < years * 12; t++) // one iteration = one month; bots decide on the 1st
        {
            if (n > 0)
            {
                var snap = sim.Snapshot();
                for (int k = 0; k < n; k++)
                {
                    int i = (t + k) % n;
                    var x = new BotContext(sim, firmIds[i], snap);
                    rejections[i] += snap.Events.Count(e => e.Tick >= sim.Tick - Simulation.TicksPerMonth && e.Firm == firmIds[i]
                                                          && e.Message.StartsWith("Cannot do that", StringComparison.Ordinal));
                    if (!x.Firm.Bankrupt) agents[i].Act(x);
                }
            }
            sim.StepMonth();
            var ms = sim.Snapshot();
            onMonth?.Invoke(sim, ms, firmIds);
            foreach (var f in ms.Firms) profitAcc[f.Id] = (profitAcc.TryGetValue(f.Id, out var acc) ? acc : 0) + f.LastMonthProfit;
            foreach (var k in prices.Keys)
            {
                long p = ms.Cities[k.Item1].Markets[k.Item2].PriceFarthings, q = lastPrice[k];
                if (q > 0 && Math.Abs(p - q) * 10 > q) bigMoves++;
                marketMonths++;
                lastPrice[k] = p;
            }
            if (sim.Tick % Simulation.TicksPerYear == 0)
            {
                var s = ms;
                foreach (var ((c, g), list) in prices)
                    list.Add(s.Cities[c].Markets[g].PriceFarthings / (double)data.Goods[g].BasePriceFarthings);
                for (int i = 0; i < n; i++)
                {
                    var f = s.Firms.First(f => f.Id == firmIds[i]);
                    yearly[i].Add(Row(s, f, profitAcc));
                }
                for (int i = 0; i < aiIds.Count; i++) aiYearly[i].Add(Row(s, s.Firms.First(f => f.Id == aiIds[i]), profitAcc));
                profitAcc.Clear();
            }
        }

        var end = sim.Snapshot();
        double lo = Num.D(data.Economy.PriceFloorFactor) * 1.001, hi = Num.D(data.Economy.PriceCeilingFactor) * 0.999;
        var markets = prices.Select(kv =>
        {
            var v = kv.Value;
            double mean = v.Average(), sd = Math.Sqrt(v.Sum(z => (z - mean) * (z - mean)) / v.Count);
            return new MarketStat(data.Cities[kv.Key.Item1].Id, data.Goods[kv.Key.Item2].Id, sd / mean, v.Min(), v.Max(),
                v.Max() >= hi || v.Min() <= lo);
        }).ToList();
        var ai = end.Firms.Where(f => f.IsAi).Select(f => new AiOutcome(f.Id, aiStart[f.Id], f.NetWorth, f.Bankrupt)).ToList();
        foreach (var a in agents) (a as IDisposable)?.Dispose();
        var seats = Enumerable.Range(0, n).Select(i => new SeatResult(seatSpecs[i], firmIds[i], startNw[i], yearly[i], rejections[i])).ToList();
        return new WorldResult(scenario, seed, n == 0 ? "-" : startOption, years, seats, ai, markets, wall.ElapsedMilliseconds, sim.StateHash(),
            bigMoves, marketMonths) { AiYearly = aiIds.Zip(aiYearly).ToDictionary(t => t.First, t => (IReadOnlyList<YearRow>)t.Second) };
    }
}
