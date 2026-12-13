using IRGuild.Playtest.Core;
using IRGuild.Playtest.Policies;
using IRGuild.Sim.Commands;

namespace IRGuild.Playtest.Agents;

/// <summary>One firm's controller. Called once per tick, before the sim steps.</summary>
public interface IAgent
{
    string Name { get; }
    void Act(BotContext x);
}

/// <summary>Per-firm state a planner must copy when it forks the world (pending configuration steps).</summary>
public sealed class AgentMemory
{
    public List<FollowUp> FollowUps { get; } = new();
    public HashSet<long> Configured { get; } = new();
    public AgentMemory Clone()
    {
        var m = new AgentMemory();
        m.FollowUps.AddRange(FollowUps);
        m.Configured.UnionWith(Configured);
        return m;
    }
}

/// <summary>Mechanical upkeep every agent runs each tick, also inside rollouts.</summary>
public static class Housekeeping
{
    public static void Run(BotContext x, AgentMemory mem)
    {
        var d = x.Data;
        // 1. Configure automation on newly built works.
        for (int i = mem.FollowUps.Count - 1; i >= 0; i--)
        {
            var fu = mem.FollowUps[i];
            var b = x.MyBuildings.Where(b => b.City == fu.City && b.Type == fu.BuildingType && b.BuiltTick >= fu.AfterTick
                                             && !mem.Configured.Contains(b.Id)).OrderBy(b => b.Id).FirstOrDefault();
            if (b is null)
            {
                if (x.Tick - fu.AfterTick > 3 * IRGuild.Sim.Simulation.TicksPerMonth) mem.FollowUps.RemoveAt(i); // build was rejected
                continue;
            }
            x.Issue(new SetBuildingAutomationCommand(x.Tick, x.FirmId, b.Id, fu.AutoBuyInputs, fu.AutoSellOutputs));
            mem.Configured.Add(b.Id);
            mem.FollowUps.RemoveAt(i);
        }
        // 1b. Staffing (ADR-029): a player's works runs at the staffing set by hand, so the bot does what a careful player would:
        //     stand a works selling locally down when a month at full staff loses more than 5% of its sales, and take the hands
        //     back on when it would earn more than 5% (the band keeps it from see-sawing around break-even).
        foreach (var b in x.MyBuildings.Where(b => b.AutoSellOutputs).OrderBy(b => b.Id))
        {
            var month = CandidateGenerator.LocalMonth(x, b);
            if (month is null) continue;
            long band = month.Value.Revenue / 20;
            if (b.StaffPercent > 0 && month.Value.Margin < -band)
                x.Issue(new SetStaffingCommand(x.Tick, x.FirmId, b.Id, 0));
            else if (b.StaffPercent == 0 && month.Value.Margin > band)
                x.Issue(new SetStaffingCommand(x.Tick, x.FirmId, b.Id, 100));
        }
        // 2. Liquidity: an overdrawn firm (no credit exists) sells its stock, stops buying routes, and after
        //    three months in debt sells its weakest works, as the built-in AI does.
        if (x.Firm.Cash + x.Firm.CreditLimit < 0) // beyond the credit line (PR 22): the bankruptcy clock runs
        {
            foreach (var inv in x.Firm.Inventory)
                if (x.HasMarket(d.CityIndex(inv.City), d.GoodIndex(inv.Good)))
                    x.Issue(new SellCommand(x.Tick, x.FirmId, inv.City, inv.Good, inv.Quantity));
            foreach (var r in x.MyRoutes.Where(r => r.BuyAtOrigin))
                x.Issue(new DeleteRouteCommand(x.Tick, x.FirmId, r.Id));
            if (x.Firm.MonthsInDebt >= 3)
            {
                var worst = x.MyBuildings.OrderBy(b => b.ProfitTrend).ThenBy(b => b.Id).FirstOrDefault();
                if (worst != null) x.Issue(new DemolishBuildingCommand(x.Tick, x.FirmId, worst.Id));
            }
            return;
        }
        // 3. Between reviews, drop trading routes that lose money at the margin of the firm's other routes
        //    (a glutted origin or destination can turn a route into a monthly bleed long before the next review).
        foreach (var r in x.MyRoutes.Where(r => r.BuyAtOrigin && r.SellAtDestination).OrderBy(r => r.Id).ToList())
            if (CandidateGenerator.RouteMargin(x, r) < 0) x.Issue(new DeleteRouteCommand(x.Tick, x.FirmId, r.Id));
        // 4. Sell stranded stock: goods no own works or in-house route will use, or input stock above 3 months' need.
        foreach (var inv in x.Firm.Inventory)
        {
            int c = d.CityIndex(inv.City), g = d.GoodIndex(inv.Good);
            if (!x.HasMarket(c, g)) continue;
            // Goods on an outbound route: keep two months of that route's flow, sell the rest locally.
            long routed = x.MyRoutes.Where(r => r.From == inv.City && r.Good == inv.Good).Sum(r => r.QuantityPerMonth);
            if (routed > 0)
            {
                long over = inv.Quantity - 2 * routed;
                if (over > 0) x.Issue(new SellCommand(x.Tick, x.FirmId, inv.City, inv.Good, over));
                continue;
            }
            long need = 0;
            foreach (var b in x.MyBuildings.Where(b => b.City == inv.City))
            {
                var r = d.Recipes[d.BuildingTypes[d.BuildingTypeIndex(b.Type)].Recipe];
                foreach (var i in r.Inputs) if (i.Good == g) need += i.Quantity * b.CapacityPerMonth;
            }
            long excess = inv.Quantity - 3 * need;
            if (excess > 0) x.Issue(new SellCommand(x.Tick, x.FirmId, inv.City, inv.Good, excess));
        }
    }
}

/// <summary>
/// The generic bot: candidates from the generator, choice from a pluggable policy, every N months.
/// Personas (greedy, cautious, trader, industrialist, integrator, ...) are just parameter sets.
/// </summary>
public sealed class PolicyAgent : IAgent, IDisposable
{
    public string Name { get; }
    public IPolicy Policy { get; }
    public Persona Persona { get; }
    public CandidateGenerator Generator { get; init; } = new();
    public AgentMemory Memory { get; } = new();

    public PolicyAgent(string name, Persona persona, IPolicy policy)
    {
        Name = name; Persona = persona; Policy = policy;
    }

    public void Act(BotContext x)
    {
        Housekeeping.Run(x, Memory);
        if (x.MonthIndex % Persona.ReviewEvery != 0) return;
        int own = x.MyBuildings.Count();
        var candidates = Generator.Generate(x, Persona.KindSet).Where(p => Persona.Admits(p, own)).ToList();
        foreach (var p in Policy.Choose(x, candidates, Persona, Memory))
        {
            foreach (var c in p.Commands) x.Issue(c);
            Memory.FollowUps.AddRange(p.FollowUps);
        }
    }

    public void Dispose() => (Policy as IDisposable)?.Dispose();
}

/// <summary>Does nothing: the cash-holding baseline.</summary>
public sealed class PassiveAgent : IAgent
{
    public string Name => "passive";
    public void Act(BotContext x) { }
}

/// <summary>
/// Exploit probe: order-splitting round trip (buy in k chunks, sell in one lump, same city, same tick).
/// Profitable only while the sim prices a trade by the trapezoid q·(p(S)+p(S∓q))/2 on a convex curve.
/// Kept as a regression probe: after a pricing fix its return should be ≤ 0.
/// </summary>
public sealed class SplitOrderPumpAgent : IAgent
{
    public string Name => "exploit_split_pump";
    public int Chunks { get; init; } = 20;
    public double CashShare { get; init; } = 0.9;

    public void Act(BotContext x)
    {
        var d = x.Data;
        long budget = (long)(Math.Max(0, x.Firm.Cash) * CashShare);
        (int c, int g, long q, long notional) best = (-1, -1, 0, 0);
        for (int c = 0; c < d.Cities.Count; c++)
            for (int g = 0; g < d.Goods.Count; g++)
            {
                if (!x.HasMarket(c, g)) continue;
                long q = x.Stock(c, g) / 2 / Chunks * Chunks;
                long cost = x.QuoteBuy(c, g, q);
                while (q > 0 && cost > budget) { q = q / 2 / Chunks * Chunks; cost = x.QuoteBuy(c, g, q); }
                if (q > 0 && cost > best.notional) best = (c, g, q, cost);
            }
        if (best.c < 0) return;
        string city = d.Cities[best.c].Id, good = d.Goods[best.g].Id;
        for (int k = 0; k < Chunks; k++) x.Issue(new BuyCommand(x.Tick, x.FirmId, city, good, best.q / Chunks));
        x.Issue(new SellCommand(x.Tick, x.FirmId, city, good, best.q));
    }
}

/// <summary>
/// Exploit probe: cornering. Buys a large share of a thin market's stock, holds while households keep
/// consuming at the slowly adjusting posted price, then sells back. Profitable only if the lagged posted
/// price, depleted stock and the fee and spread together leave a rent. Expected: loses money.
/// </summary>
public sealed class CornerProbeAgent : IAgent
{
    public string Name => "exploit_corner";
    public double ShareOfStock { get; init; } = 0.5;
    public int HoldMonths { get; init; } = 3;
    private (int c, int g, long q, long month)? _pos;

    public void Act(BotContext x)
    {
        var d = x.Data;
        if (_pos is { } p)
        {
            if (x.MonthIndex - p.month >= HoldMonths)
            {
                x.Issue(new SellCommand(x.Tick, x.FirmId, d.Cities[p.c].Id, d.Goods[p.g].Id, x.Inv(d.Cities[p.c].Id, d.Goods[p.g].Id)));
                _pos = null;
            }
            return;
        }
        long budget = Math.Max(0, x.Firm.Cash) * 9 / 10;
        (int c, int g, long q, long cost) best = (-1, -1, 0, long.MaxValue);
        for (int c = 0; c < d.Cities.Count; c++)
            for (int g = 0; g < d.Goods.Count; g++)
            {
                if (!x.HasMarket(c, g)) continue;
                long q = (long)(x.Stock(c, g) * ShareOfStock);
                long cost = x.QuoteBuy(c, g, q);
                if (q > 0 && cost <= budget && cost < best.cost) best = (c, g, q, cost); // thinnest affordable market
            }
        if (best.c < 0) return;
        x.Issue(new BuyCommand(x.Tick, x.FirmId, d.Cities[best.c].Id, d.Goods[best.g].Id, best.q));
        _pos = (best.c, best.g, best.q, x.MonthIndex);
    }
}
