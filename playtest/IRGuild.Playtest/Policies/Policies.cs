using IRGuild.Sim.Commands;
using System.Diagnostics;
using System.Text.Json;
using IRGuild.Playtest.Agents;
using IRGuild.Playtest.Core;

namespace IRGuild.Playtest.Policies;

/// <summary>
/// Personality parameters θ. Archetypes are points in this space, so an optimiser (CMA-ES, sweeps) can
/// search it for best responses instead of us hand-writing strategies.
/// </summary>
public sealed record Persona(
    string Name,
    double Hurdle,          // minimum estimated annual return on outlay to act
    double Reserve,         // share of net worth kept in cash after any outlay
    double RiskAversion,    // penalty per unit of (outlay / net worth): concentration aversion
    int MaxNewPerReview,    // new commitments per review
    int ReviewEvery,        // months between reviews
    PlanKind[] Kinds,       // which plan families this persona considers
    double Leverage = 0.5,  // share of the firm's credit line it will draw on for new commitments
    bool LinkedBuildsOnly = false) // builds must link to an own works in the town (except the first works)
{
    /// <summary>Whether this persona may take plan <paramref name="p"/> given how many works it owns.</summary>
    public bool Admits(Plan p, int ownWorks) =>
        !LinkedBuildsOnly || p.Kind != PlanKind.Build || p.Linked || ownWorks == 0;

    /// <summary>Plan kinds this persona considers; retrofits (ADR-012) go with upgrades.</summary>
    public IReadOnlySet<PlanKind> KindSet { get; } = new HashSet<PlanKind>(Kinds.Contains(PlanKind.Upgrade) ? Kinds.Append(PlanKind.Retrofit) : Kinds);

    public double Score(Plan p, long netWorth) =>
        p.AnnualReturn - RiskAversion * p.Outlay / Math.Max(1.0, netWorth);

    static readonly PlanKind[] All = { PlanKind.Build, PlanKind.Upgrade, PlanKind.Chain, PlanKind.Route, PlanKind.Close };

    public static readonly Persona Greedy = new("greedy", 0.05, 0.05, 0.0, 2, 1, All, Leverage: 1.0);
    public static readonly Persona Cautious = new("cautious", 0.30, 0.40, 0.5, 1, 3, All, Leverage: 0.0);
    public static readonly Persona Trader = new("trader", 0.10, 0.10, 0.2, 2, 1, new[] { PlanKind.Route, PlanKind.Close });
    public static readonly Persona Industrialist = new("industrialist", 0.15, 0.15, 0.2, 1, 3,
        new[] { PlanKind.Build, PlanKind.Upgrade, PlanKind.Close });
    public static readonly Persona Integrator = new("integrator", 0.15, 0.15, 0.2, 1, 3,
        new[] { PlanKind.Build, PlanKind.Chain, PlanKind.Upgrade, PlanKind.Close }, LinkedBuildsOnly: true);
    public static readonly Persona Balanced = new("balanced", 0.15, 0.20, 0.3, 1, 3, All);

    /// <summary>Leverage-loop probe: borrows to the line for anything returning above ~8% (i = 5%).</summary>
    public static readonly Persona Leverager = new("leverager", 0.08, 0.0, 0.0, 3, 1, All, Leverage: 1.0);

    /// <summary>Optimising trading house for the price-gap validation: routes only, low hurdle, full credit, monthly.</summary>
    public static readonly Persona Arbitrageur = new("arbitrageur", 0.06, 0.0, 0.0, 4, 1, new[] { PlanKind.Route, PlanKind.Close }, Leverage: 1.0);

    public static IReadOnlyList<Persona> Presets { get; } = new[] { Greedy, Cautious, Trader, Industrialist, Integrator, Balanced, Leverager, Arbitrageur };
}

/// <summary>The decision model: picks which candidate plans to execute this review.</summary>
public interface IPolicy
{
    string Name { get; }
    IReadOnlyList<Plan> Choose(BotContext x, IReadOnlyList<Plan> candidates, Persona persona, AgentMemory memory);
}

/// <summary>Shared feasibility rule: closures always pass; new commitments must leave the cash reserve.</summary>
public static class Budget
{
    public static List<Plan> Greedy(BotContext x, IEnumerable<Plan> ranked, Persona persona, Func<Plan, bool> accept)
    {
        long nw = Math.Max(1, x.NetWorth());
        long cash = x.Firm.Cash + (long)(persona.Leverage * x.Firm.CreditLimit);
        var chosen = new List<Plan>();
        var claimed = new List<(int City, int Type)>();
        var ranked2 = ranked.ToList();
        // Buildings being demolished this review: don't also upgrade or reconfigure them.
        var closing = ranked2.Where(p => p.Kind == PlanKind.Close).SelectMany(p => p.Commands)
            .OfType<DemolishBuildingCommand>().Select(c => c.BuildingId).ToHashSet();
        int added = 0;
        foreach (var p in ranked2)
        {
            if (p.Kind == PlanKind.Hold) continue;
            if (p.Kind == PlanKind.Close) { chosen.Add(p); continue; }
            if (p.Commands.OfType<UpgradeBuildingCommand>().Any(c => closing.Contains(c.BuildingId))) continue;
            if (added >= persona.MaxNewPerReview) continue;
            if (!accept(p)) continue;
            if (cash - p.Outlay < persona.Reserve * nw) continue;
            if (!PlotsFree(x, claimed, p.Plots)) continue;
            claimed.AddRange(p.Plots);
            cash -= p.Outlay;
            chosen.Add(p);
            added++;
        }
        return chosen;
    }

    /// <summary>Plots for this plan still free after plans already chosen this review claimed theirs.</summary>
    private static bool PlotsFree(BotContext x, List<(int City, int Type)> claimed, IReadOnlyList<(int City, int Type)> need)
    {
        foreach (var grp in claimed.Concat(need).GroupBy(t => t.City))
        {
            var free = x.Snap.Cities[grp.Key].Plots.Where(p => p.Building is null).Select(p => p.Kind).ToList();
            foreach (var (_, type) in grp)
            {
                int i = free.FindIndex(x.Data.BuildingTypes[type].FitsPlot);
                if (i < 0) return false;
                free.RemoveAt(i);
            }
        }
        return true;
    }
}

/// <summary>Tier 1: myopic expected-return utility with a concentration penalty.</summary>
public sealed class UtilityPolicy : IPolicy
{
    public string Name => "utility";
    public IReadOnlyList<Plan> Choose(BotContext x, IReadOnlyList<Plan> candidates, Persona persona, AgentMemory memory)
    {
        long nw = Math.Max(1, x.NetWorth());
        var ranked = candidates.OrderByDescending(p => p.Kind == PlanKind.Close ? double.MaxValue : persona.Score(p, nw))
                               .ThenBy(p => p.Label, StringComparer.Ordinal);
        return Budget.Greedy(x, ranked, persona, p => p.EstMonthlyProfit > 0 && persona.Score(p, nw) >= persona.Hurdle);
    }
}

/// <summary>Control: random affordable plans. Anything that cannot beat this is not a strategy.</summary>
public sealed class RandomPolicy : IPolicy
{
    private readonly Random _rng;
    public string Name => "random";
    public RandomPolicy(int seed) => _rng = new Random(seed);
    public IReadOnlyList<Plan> Choose(BotContext x, IReadOnlyList<Plan> candidates, Persona persona, AgentMemory memory)
    {
        var shuffled = candidates.Select(p => (p, k: _rng.Next())).OrderBy(t => t.k).Select(t => t.p).ToList();
        return Budget.Greedy(x, shuffled, persona, _ => _rng.NextDouble() < 0.3);
    }
}

/// <summary>
/// Tier 2: Monte Carlo lookahead on the sim itself. For the top-K candidates by utility, fork the world
/// (Simulation.Clone), apply the plan, run H months with housekeeping only, and score terminal
/// liquidation net worth plus a capitalised run-rate of the last months' operating profit. The
/// deterministic sim is an exact model of itself; uncertainty would come from other agents and shocks
/// (shocks are seeded, so a fork sees the true future: an upper bound on foresight, noted in reports).
/// </summary>
public sealed class RolloutPolicy : IPolicy
{
    public int K { get; init; } = 6;
    public int Horizon { get; init; } = 24;
    public double TerminalMonths { get; init; } = 24;
    public string Name => $"rollout_k{K}_h{Horizon}";
    public long Rollouts { get; private set; }

    public IReadOnlyList<Plan> Choose(BotContext x, IReadOnlyList<Plan> candidates, Persona persona, AgentMemory memory)
    {
        long nw = Math.Max(1, x.NetWorth());
        var closes = candidates.Where(p => p.Kind == PlanKind.Close).ToList();
        var top = candidates.Where(p => p.Kind is not (PlanKind.Close or PlanKind.Hold) && p.EstMonthlyProfit > 0)
                            .OrderByDescending(p => persona.Score(p, nw)).ThenBy(p => p.Label, StringComparer.Ordinal)
                            .Take(K).ToList();
        double baseline = Simulate(x, closes, memory);
        var scored = top.Select(p => (p, v: Simulate(x, closes.Append(p), memory) - baseline))
                        .Where(t => t.v > 0).OrderByDescending(t => t.v).Select(t => t.p);
        return Budget.Greedy(x, closes.Concat(scored), persona, _ => true);
    }

    public double Simulate(BotContext x, IEnumerable<Plan> plans, AgentMemory memory)
    {
        Rollouts++;
        var sim = x.Sim.Clone();
        var mem = memory.Clone();
        foreach (var p in plans)
        {
            foreach (var c in p.Commands) sim.Enqueue(c);
            mem.FollowUps.AddRange(p.FollowUps);
        }
        double profitTail = 0; int tailN = Math.Min(6, Horizon);
        for (int h = 0; h < Horizon; h++)
        {
            var fx = new BotContext(sim, x.FirmId);
            Housekeeping.Run(fx, mem);
            sim.StepMonth();
            if (h >= Horizon - tailN)
                profitTail += sim.Snapshot().Firms.First(f => f.Id == x.FirmId).LastMonthProfit;
        }
        var end = new BotContext(sim, x.FirmId);
        if (end.Firm.Bankrupt) return -1e18;
        return end.NetWorth() + TerminalMonths * profitTail / tailN;
    }
}

/// <summary>
/// Tier 3 adapter: hands the decision to an external process (LLM strategist, a typed judgment model
/// such as Jev, a human, a Python RL policy) over JSON lines on stdin/stdout. Request: firm summary and
/// candidates with features, optionally with rollout outcomes precomputed in code (so the model ranks
/// simulated consequences rather than doing arithmetic). Response: {"choose": [candidate ids]}.
/// Dominated candidates (lower estimate and higher outlay than another) are flagged in code.
/// </summary>
public sealed class ExternalPolicy : IPolicy, IDisposable
{
    private readonly Process _proc;
    private readonly RolloutPolicy? _rollouts;
    public string Name { get; }
    public long Calls { get; private set; }

    public ExternalPolicy(string name, string command, string args, bool withRollouts)
    {
        Name = name;
        _rollouts = withRollouts ? new RolloutPolicy() : null;
        _proc = Process.Start(new ProcessStartInfo(command, args)
        {
            RedirectStandardInput = true, RedirectStandardOutput = true, UseShellExecute = false,
        }) ?? throw new InvalidOperationException($"cannot start {command}");
    }

    public IReadOnlyList<Plan> Choose(BotContext x, IReadOnlyList<Plan> candidates, Persona persona, AgentMemory memory)
    {
        Calls++;
        var list = candidates.Where(p => p.Kind != PlanKind.Hold).Take(40).ToList();
        double baseline = _rollouts?.Simulate(x, Array.Empty<Plan>(), memory) ?? 0;
        var req = new
        {
            tick = x.Tick, year = x.Snap.Year, month = x.Snap.Month + 1,
            firm = new { cash = x.Firm.Cash, credit_limit = x.Firm.CreditLimit, net_worth = x.NetWorth(), last_month_profit = x.Firm.LastMonthProfit,
                         buildings = x.MyBuildings.Count(), routes = x.MyRoutes.Count() },
            persona = new { persona.Hurdle, persona.Reserve, persona.MaxNewPerReview },
            candidates = list.Select((p, i) => new
            {
                id = i, label = p.Label, kind = p.Kind.ToString(), outlay = p.Outlay, est_monthly_profit = p.EstMonthlyProfit,
                est_annual_return = Math.Round(p.AnnualReturn, 4),
                dominated = list.Any(q => q != p && q.EstMonthlyProfit >= p.EstMonthlyProfit && q.Outlay <= p.Outlay
                                          && (q.EstMonthlyProfit > p.EstMonthlyProfit || q.Outlay < p.Outlay)),
                rollout_gain = _rollouts is null ? (double?)null : _rollouts.Simulate(x, new[] { p }, memory) - baseline,
            }),
        };
        _proc.StandardInput.WriteLine(JsonSerializer.Serialize(req));
        _proc.StandardInput.Flush();
        var line = _proc.StandardOutput.ReadLine() ?? "{\"choose\":[]}";
        var ids = JsonDocument.Parse(line).RootElement.GetProperty("choose").EnumerateArray().Select(e => e.GetInt32()).ToHashSet();
        var picked = list.Where((p, i) => ids.Contains(i));
        return Budget.Greedy(x, picked, persona, _ => true);
    }

    public void Dispose()
    {
        try { _proc.StandardInput.Close(); _proc.WaitForExit(2000); } catch (InvalidOperationException) { }
        _proc.Dispose();
    }
}
