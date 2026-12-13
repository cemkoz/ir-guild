using IRGuild.Sim.Commands;
using IRGuild.Sim.Data;

namespace IRGuild.Playtest.Core;

/// <summary>
/// Enumerates candidate plans from the contract's commands and the static data, with nothing hard-coded
/// about particular goods, cities or buildings. New building types, recipes, links or cities show up as
/// new candidates automatically; a new command type needs one new generator method.
/// Profit estimates use the sim's own price-impact quotes for a full month's flow.
/// </summary>
public sealed class CandidateGenerator
{
    /// <summary>Route sizes tried, as shares of the origin market's stock.</summary>
    public double[] RouteSizes { get; init; } = { 0.02, 0.05, 0.10 };
    /// <summary>Discount on shipped revenue for risk and capital in transit (the built-in AI uses 5%).</summary>
    public double ShippingHaircut { get; init; } = 0.05;
    /// <summary>Don't rely on buying more than this share of a market's stock each month.</summary>
    public double MaxShareOfStock { get; init; } = 0.5;
    /// <summary>Months of inputs and running costs a new works must be able to pay before revenue arrives.</summary>
    public int WorkingCapitalMonths { get; init; } = 3;

    public List<Plan> Generate(BotContext x, IReadOnlySet<PlanKind> kinds)
    {
        var plans = new List<Plan> { Plan.Hold(x.Tick) };
        if (kinds.Contains(PlanKind.Build)) plans.AddRange(Builds(x));
        if (kinds.Contains(PlanKind.Upgrade)) plans.AddRange(Upgrades(x));
        if (kinds.Contains(PlanKind.Chain)) plans.AddRange(Chains(x));
        if (kinds.Contains(PlanKind.Route)) plans.AddRange(Routes(x));
        if (kinds.Contains(PlanKind.Close)) plans.AddRange(Closures(x));
        return SpanAware ? plans.Select(p => WithSpanCost(x, p)).ToList() : plans;
    }

    /// <summary>Price the span of control (ADR-005) into estimates: beyond the family's span each new site pays a
    /// manager and loses a share of its output, and every extra load unit raises the loss on all managed sites.</summary>
    public bool SpanAware { get; init; } = true;

    private static Plan WithSpanCost(BotContext x, Plan p)
    {
        var e = x.Data.Economy;
        int span = e.FamilySpanOfControl;
        if (span <= 0 || p.Kind == PlanKind.Hold) return p;
        int sites = 0, levels = 0;
        foreach (var c in p.Commands)
            switch (c)
            {
                case BuildCommand or CreateRouteCommand: sites++; break;
                case DemolishBuildingCommand or DeleteRouteCommand: sites--; break;
                case UpgradeBuildingCommand: levels++; break;
            }
        if (sites == 0 && levels == 0) return p;
        int extra = x.MyBuildings.Sum(b => b.Level - 1);
        int est = x.MyBuildings.Count() + x.MyRoutes.Count();
        int load = est + extra / 2, load2 = est + sites + (extra + levels) / 2;
        int m0 = Math.Max(0, load - span), m1 = Math.Max(0, load2 - span);
        double a = Num.D(e.AgencyLossPerSpan), cap = Num.D(e.AgencyLossCap);
        double Loss(int m) => Math.Min(cap, a * m / span);
        double managedSales = est == 0 ? 0 : x.Firm.Sales * (double)Math.Max(0, est - span) / est;
        double cost = (Loss(m1) - Loss(m0)) * managedSales;
        int newManaged = Math.Max(0, Math.Min(sites, est + sites - span));
        if (newManaged > 0)
        {
            long rev = p.EstMonthlyRevenue > 0 ? p.EstMonthlyRevenue : 3 * Math.Max(0, p.EstMonthlyProfit);
            cost += newManaged * (e.ManagerSalaryPerMonthFarthings + Loss(m1) * rev / sites);
        }
        return p with { EstMonthlyProfit = p.EstMonthlyProfit - (long)cost };
    }

    // ---- valuation helpers -------------------------------------------------------------------------

    /// <summary>Monthly cost of buying a building's full inputs at city c (null if not sourceable).</summary>
    private long? InputCost(BotContext x, int c, Recipe r, long batches, int skipGood = -1)
    {
        long cost = 0;
        foreach (var i in r.Inputs)
        {
            if (i.Good == skipGood) continue;
            if (!x.HasMarket(c, i.Good)) return null;
            long q = batches * i.Quantity;
            if (q > x.Stock(c, i.Good) * MaxShareOfStock) return null;
            cost += x.QuoteBuy(c, i.Good, q);
        }
        return cost;
    }

    /// <summary>Best market for a month's output from city c: (city, revenue net of carriage and haircut).</summary>
    private (int City, long Revenue) BestOutlet(BotContext x, int c, Recipe r, long batches)
    {
        int best = -1; long bestRev = long.MinValue;
        for (int d = 0; d < x.Data.Cities.Count; d++)
        {
            if (d != c && !r.Outputs.All(o => x.Reachable(c, d, o.Good))) continue;
            long rev = 0; bool ok = true;
            foreach (var o in r.Outputs)
            {
                if (!x.HasMarket(d, o.Good)) { ok = false; break; }
                long q = batches * o.Quantity;
                long sale = x.QuoteSell(d, o.Good, q);
                rev += sale - x.Carriage(c, d, o.Good, q) - (long)(sale * x.Risk(c, d, o.Good).LossRate);
            }
            if (!ok) continue;
            if (d != c) rev -= (long)(rev * ShippingHaircut);
            if (rev > bestRev) { bestRev = rev; best = d; }
        }
        return (best, bestRev);
    }

    /// <summary>Whether two buildings can both find plots in one city (greedy on distinct free plots).</summary>
    private static bool TwoFit(BotContext x, int c, BuildingType a, BuildingType b)
    {
        var free = x.Snap.Cities[c].Plots.Where(p => p.Building is null).Select(p => p.Kind).ToList();
        int ia = free.FindIndex(a.FitsPlot);
        if (ia < 0) return false;
        free.RemoveAt(ia);
        return free.Exists(b.FitsPlot);
    }

    private static bool CanBuildAt(GameData d, int c, BuildingType bt) => bt.RequiresResource < 0 || d.Cities[c].HasResource[bt.RequiresResource];

    private static long Running(BuildingType bt, Recipe r, long levels = 1) =>
        levels * (bt.WagesPerMonthFarthings + bt.BatchesPerMonth * r.ConversionCostFarthings);

    // ---- generators ---------------------------------------------------------------------------------

    private IEnumerable<Plan> Builds(BotContext x)
    {
        var d = x.Data;
        for (int c = 0; c < d.Cities.Count; c++)
            foreach (var bt in d.BuildingTypes)
            {
                if (!CanBuildAt(d, c, bt) || x.FreePlots(c, bt) == 0) continue;
                var r = d.Recipes[bt.Recipe];
                var inCost = InputCost(x, c, r, bt.BatchesPerMonth);
                if (inCost is null) continue;
                var (outlet, rev) = BestOutlet(x, c, r, bt.BatchesPerMonth);
                if (outlet < 0) continue;
                long profit = rev - inCost.Value - Running(bt, r);
                var cmds = new List<SimCommand> { new BuildCommand(x.Tick, x.FirmId, d.Cities[c].Id, bt.Id) };
                var fu = new List<FollowUp>();
                if (outlet != c)
                {
                    fu.Add(new FollowUp(d.Cities[c].Id, bt.Id, true, false, x.Tick));
                    foreach (var o in r.Outputs)
                        cmds.Add(new CreateRouteCommand(x.Tick, x.FirmId, d.Cities[c].Id, d.Cities[outlet].Id, d.Goods[o.Good].Id,
                            bt.BatchesPerMonth * o.Quantity, false, true));
                }
                long wc = WorkingCapitalMonths * (inCost.Value + Running(bt, r));
                yield return new Plan($"build {bt.Id} in {d.Cities[c].Id}" + (outlet != c ? $", sell in {d.Cities[outlet].Id}" : ""),
                    PlanKind.Build, cmds, fu, bt.BuildCostFarthings + wc, profit) { Plots = new[] { (c, bt.Index) }, EstMonthlyRevenue = rev };
            }
    }

    private IEnumerable<Plan> Upgrades(BotContext x)
    {
        var d = x.Data;
        foreach (var b in x.MyBuildings)
        {
            var bt = d.BuildingTypes[d.BuildingTypeIndex(b.Type)];
            var r = d.Recipes[bt.Recipe];
            int c = d.CityIndex(b.City);
            // Marginal level: value the extra month of flow on top of the existing one.
            long baseQ = b.CapacityPerMonth, extra = bt.BatchesPerMonth;
            var inAll = InputCost(x, c, r, baseQ + extra);
            var inBase = InputCost(x, c, r, baseQ);
            if (inAll is null || inBase is null) continue;
            var (oAll, revAll) = BestOutlet(x, c, r, baseQ + extra);
            var (_, revBase) = BestOutlet(x, c, r, baseQ);
            if (oAll < 0) continue;
            long profit = (revAll - revBase) - (inAll.Value - inBase.Value) - Running(bt, r);
            var cmds = new List<SimCommand> { new UpgradeBuildingCommand(x.Tick, x.FirmId, b.Id) };
            // If the output is shipped by an in-house route, ship the extra level's output too.
            if (!b.AutoSellOutputs)
                foreach (var o in r.Outputs)
                {
                    var route = x.MyRoutes.Where(rt => rt.From == b.City && rt.Good == d.Goods[o.Good].Id && !rt.BuyAtOrigin)
                                          .OrderBy(rt => rt.Id).FirstOrDefault();
                    if (route != null)
                        cmds.Add(new CreateRouteCommand(x.Tick, x.FirmId, route.From, route.To, route.Good, extra * o.Quantity, false, route.SellAtDestination));
                }
            yield return new Plan($"upgrade {b.Type} #{b.Id} in {b.City} to level {b.Level + 1}", PlanKind.Upgrade,
                cmds, Array.Empty<FollowUp>(),
                b.UpgradeCost + WorkingCapitalMonths * (inAll.Value - inBase.Value + Running(bt, r)), profit);
        }
    }

    /// <summary>
    /// Vertical integration: an upstream works whose output feeds a downstream works (possibly in another
    /// city), the intermediate moving in-house at carriage cost instead of through two markets.
    /// </summary>
    private IEnumerable<Plan> Chains(BotContext x)
    {
        var d = x.Data;
        foreach (var up in d.BuildingTypes)
        foreach (var down in d.BuildingTypes)
        {
            var ru = d.Recipes[up.Recipe]; var rd = d.Recipes[down.Recipe];
            foreach (var link in ru.Outputs)
            {
                var need = rd.Inputs.FirstOrDefault(i => i.Good == link.Good);
                if (need.Quantity == 0) continue;
                int g = link.Good;
                for (int c1 = 0; c1 < d.Cities.Count; c1++)
                {
                    if (!CanBuildAt(d, c1, up) || x.FreePlots(c1, up) == 0) continue;
                    var upIn = InputCost(x, c1, ru, up.BatchesPerMonth);
                    if (upIn is null) continue;
                    for (int c2 = 0; c2 < d.Cities.Count; c2++)
                    {
                        if (!CanBuildAt(d, c2, down) || !x.Reachable(c1, c2, g)) continue;
                        if (x.FreePlots(c2, down) == 0 || (c1 == c2 && !TwoFit(x, c1, up, down))) continue;
                        // Downstream levels to absorb upstream output (at least 1).
                        long supply = up.BatchesPerMonth * link.Quantity;
                        long downLevels = 1; // build one downstream works; the agent upgrades later if it pays
                        long downBatches = Math.Min(down.BatchesPerMonth * downLevels, supply / need.Quantity);
                        if (downBatches <= 0) continue;
                        long moved = downBatches * need.Quantity;
                        var otherIn = InputCost(x, c2, rd, downBatches, skipGood: g);
                        if (otherIn is null) continue;
                        var (outlet, rev) = BestOutlet(x, c2, rd, downBatches);
                        if (outlet < 0) continue;
                        // Surplus intermediate sold upstream.
                        long surplus = supply - moved;
                        long surplusRev = d.Cities[c1].HasMarket[g] ? x.QuoteSell(c1, g, surplus) : 0;
                        long profit = rev + surplusRev - upIn.Value - otherIn.Value - Running(up, ru) - Running(down, rd, downLevels)
                                      - x.Carriage(c1, c2, g, moved);
                        long wc = WorkingCapitalMonths * (upIn.Value + otherIn.Value + Running(up, ru) + Running(down, rd));
                        string C1 = d.Cities[c1].Id, C2 = d.Cities[c2].Id;
                        var cmds = new List<SimCommand>
                        {
                            new BuildCommand(x.Tick, x.FirmId, C1, up.Id),
                            new BuildCommand(x.Tick, x.FirmId, C2, down.Id),
                        };
                        var fu = new List<FollowUp> { new(C1, up.Id, true, false, x.Tick) };
                        if (c1 != c2)
                            cmds.Add(new CreateRouteCommand(x.Tick, x.FirmId, C1, C2, d.Goods[g].Id, moved, false, false));
                        if (outlet != c2)
                        {
                            fu.Add(new FollowUp(C2, down.Id, true, false, x.Tick));
                            foreach (var o in rd.Outputs)
                                cmds.Add(new CreateRouteCommand(x.Tick, x.FirmId, C2, d.Cities[outlet].Id, d.Goods[o.Good].Id,
                                    downBatches * o.Quantity, false, true));
                        }
                        // Upgrades for extra downstream levels are issued as follow-up plans by the agent later.
                        yield return new Plan($"chain {up.Id}@{C1} -> {down.Id}@{C2} ({d.Goods[g].Id})" +
                            (outlet != c2 ? $", sell in {d.Cities[outlet].Id}" : ""),
                            PlanKind.Chain, cmds, fu, up.BuildCostFarthings + down.BuildCostFarthings + wc, profit)
                            { Plots = new[] { (c1, up.Index), (c2, down.Index) } };
                    }
                }
            }
        }
    }

    private static double InsuranceLoading(BotContext x) => Num.D(x.Data.Economy.InsuranceLoading);

    /// <summary>Expected monthly cost of marine risk, insuring when the premium (loading × risk × cost) is below the
    /// expected loss of the sale value carried uninsured.</summary>
    private static (double Risk, bool Insure, long Cost) RiskCost(BotContext x, int a, int b, int g, long buy, long sell)
    {
        double lr = x.Risk(a, b, g).LossRate;
        if (lr <= 0) return (0, false, 0);
        double prem = lr * InsuranceLoading(x) * buy, self = lr * sell;
        return prem < self ? (lr, true, (long)prem) : (lr, false, (long)self);
    }

    private IEnumerable<Plan> Routes(BotContext x)
    {
        var d = x.Data;
        for (int a = 0; a < d.Cities.Count; a++)
        for (int b = 0; b < d.Cities.Count; b++)
        {
            if (a == b) continue;
            for (int g = 0; g < d.Goods.Count; g++)
            {
                if (!x.HasMarket(a, g) || !x.HasMarket(b, g) || !x.Reachable(a, b, g)) continue;
                if (x.MyRoutes.Any(r => r.From == d.Cities[a].Id && r.To == d.Cities[b].Id && r.Good == d.Goods[g].Id)) continue;
                // Cheap screen at the margin before quoting sizes.
                double unitCarriage = Num.D(d.Goods[g].WeightTonnes) * x.Path(a, b, g).PerTonne;
                if (x.Price(b, g) * (1 - ShippingHaircut) - x.Price(a, g) - unitCarriage <= 0) continue;
                Plan? best = null;
                foreach (var share in RouteSizes)
                {
                    long q = (long)(x.Stock(a, g) * share);
                    if (q <= 0) continue;
                    long buy = x.QuoteBuy(a, g, q);
                    long sell = x.QuoteSell(b, g, q);
                    var (risk, insure, riskCost) = RiskCost(x, a, b, g, buy, sell);
                    long profit = (long)(sell * (1 - ShippingHaircut)) - buy - x.Carriage(a, b, g, q) - riskCost;
                    long workingCapital = (buy + x.Carriage(a, b, g, q)) * (x.LagMonths(a, b, g) + 1);
                    var p = new Plan($"route {q} {d.Goods[g].Id}/month {d.Cities[a].Id}->{d.Cities[b].Id}" + (insure ? " insured" : ""), PlanKind.Route,
                        new SimCommand[] { new CreateRouteCommand(x.Tick, x.FirmId, d.Cities[a].Id, d.Cities[b].Id, d.Goods[g].Id, q, true, true, insure) },
                        Array.Empty<FollowUp>(), workingCapital, profit);
                    if (best is null || p.EstMonthlyProfit > best.EstMonthlyProfit) best = p;
                }
                if (best is { EstMonthlyProfit: > 0 }) yield return best;
            }
        }
    }

    /// <summary>Close loss-makers: routes whose current margin is negative, works losing money on trend.</summary>
    private IEnumerable<Plan> Closures(BotContext x)
    {
        var d = x.Data;
        foreach (var r in x.MyRoutes)
        {
            if (!r.BuyAtOrigin || !r.SellAtDestination) continue; // in-house legs are judged with their works
            int a = d.CityIndex(r.From), b = d.CityIndex(r.To), g = d.GoodIndex(r.Good);
            long q = r.QuantityPerMonth;
            long sell = x.QuoteSell(b, g, q), buy = x.QuoteBuy(a, g, q);
            double lr = x.Risk(a, b, g).LossRate;
            long riskCost = r.Insured ? (long)(lr * InsuranceLoading(x) * buy) : (long)(lr * sell);
            long margin = x.Risk(a, b, g).Closed is not null ? -1 : sell - buy - x.Carriage(a, b, g, q) - riskCost;
            if (margin < 0)
                yield return new Plan($"close route #{r.Id} {r.Good} {r.From}->{r.To}", PlanKind.Close,
                    new SimCommand[] { new DeleteRouteCommand(x.Tick, x.FirmId, r.Id) }, Array.Empty<FollowUp>(), 0, -margin);
        }
        var mine = x.MyBuildings.ToList();
        var losers = mine.Where(b => x.Tick - b.BuiltTick >= 24 * IRGuild.Sim.Simulation.TicksPerMonth
            && b.ProfitTrend < -d.BuildingTypes[d.BuildingTypeIndex(b.Type)].WagesPerMonthFarthings).ToList();
        var deletedRoutes = new HashSet<long>();
        foreach (var b in losers)
        {
            var bt = d.BuildingTypes[d.BuildingTypeIndex(b.Type)];
            var cmds = new List<SimCommand> { new DemolishBuildingCommand(x.Tick, x.FirmId, b.Id) };
            // Drop the output routes only when no works of this type stays in the city.
            bool lastOfKind = mine.Where(o => o.City == b.City && o.Type == b.Type).All(o => losers.Contains(o));
            if (lastOfKind)
            {
                var outs = d.Recipes[bt.Recipe].Outputs.Select(o => d.Goods[o.Good].Id).ToHashSet();
                foreach (var r in x.MyRoutes.Where(r => r.From == b.City && outs.Contains(r.Good) && !r.BuyAtOrigin))
                    if (deletedRoutes.Add(r.Id)) cmds.Add(new DeleteRouteCommand(x.Tick, x.FirmId, r.Id));
            }
            yield return new Plan($"demolish {b.Type} #{b.Id} in {b.City}", PlanKind.Close, cmds, Array.Empty<FollowUp>(), 0, -b.ProfitTrend);
        }
    }
}
