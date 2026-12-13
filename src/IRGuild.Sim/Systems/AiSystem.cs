using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Systems;

/// <summary>
/// Rule-based rival firms (Phase 1): greedy return-on-investment builders that ship output to the best
/// market and close persistent loss-makers. Each AI firm reviews every N months (staggered by firm index).
/// They see only current prices, and they account for their own price impact, as a careful merchant would.
/// </summary>
internal static class AiSystem
{
    private const int ClosureAgeDays = 24 * GameClock.DaysPerMonth;

    public static void Run(GameData data, WorldState s)
    {
        int every = Math2.MaxInt(1, data.Scenario.AiReviewEveryMonths);
        foreach (var f in s.Firms)
        {
            if (!f.IsAi || f.Bankrupt) continue;
            // Liquidity (checked monthly): an overdrawn firm sells its weakest works until back in credit.
            while (f.Cash < 0)
            {
                var worst = s.Buildings.Where(b => b.Firm == f.Index)
                    .Select(b => (b, profit: Evaluate(data, s, b.City, b.Type)?.MonthlyProfit ?? long.MinValue))
                    .OrderBy(x => x.profit).ThenBy(x => x.b.Id).FirstOrDefault();
                if (worst.b is null) break;
                FirmActions.Demolish(data, s, f, worst.b);
            }
            if ((GameClock.MonthIndex(s.Tick) + f.Index) % every != 0) continue;
            // Always draw exactly one number per review so the AI stream doesn't depend on choices.
            uint pick = s.AiRng.NextUInt(3);

            // 1. Close persistent loss-makers, and the routes that served them.
            // Judged forward-looking (as if built today, best market), consistent with the build decision.
            foreach (var b in s.Buildings.Where(b => b.Firm == f.Index && s.Tick - b.BuiltTick >= ClosureAgeDays
                         && (Evaluate(data, s, b.City, b.Type)?.MonthlyProfit ?? long.MinValue) < -WageSystem.Monthly(data, s, b.City, data.BuildingTypes[b.Type])).ToList())
            {
                var outputs = data.Recipes[data.BuildingTypes[b.Type].Recipe].Outputs.Select(o => o.Good).ToHashSet();
                if (!s.Buildings.Any(o => o != b && o.Firm == f.Index && o.City == b.City && o.Type == b.Type))
                    s.Routes.RemoveAll(r => r.Firm == f.Index && r.From == b.City && outputs.Contains(r.Good));
                FirmActions.Demolish(data, s, f, b);
            }

            // 2. Expand into the best-returning project it can afford with a 25% cash buffer.
            var options = new List<Option>();
            // A new site beyond the family's span needs a hired manager: salary plus the agency loss (ADR-005).
            var eco = data.Economy;
            int sites = Management.Establishments(s, f.Index), load = Management.Load(s, f.Index);
            bool nextManaged = eco.FamilySpanOfControl > 0 && sites >= eco.FamilySpanOfControl;
            Fixed nextLoss = Fixed.Zero;
            if (nextManaged)
            {
                nextLoss = eco.AgencyLossPerSpan * Fixed.Ratio(Math2.MaxInt(1, load + 1 - eco.FamilySpanOfControl), eco.FamilySpanOfControl);
                if (nextLoss > eco.AgencyLossCap) nextLoss = eco.AgencyLossCap;
            }
            for (int c = 0; c < s.CityCount; c++)
                for (int t = 0; t < data.BuildingTypes.Count; t++)
                {
                    var bt = data.BuildingTypes[t];
                    if (!FirmActions.CanBuildAt(data, c, bt) || FirmActions.AiPlot(data, s, c, bt) < 0) continue;
                    if (bt.BuildCostFarthings + bt.BuildCostFarthings / 4 > f.Cash) continue;
                    var o = Evaluate(data, s, c, t);
                    if (o is null) continue;
                    if (nextManaged)
                        o = o.Value with { MonthlyProfit = o.Value.MonthlyProfit - eco.ManagerSalaryPerMonthFarthings - nextLoss.MulRound(Math2.MaxLong(0, o.Value.Revenue)) };
                    long annualPermille = o.Value.MonthlyProfit * 12 * 1000 / bt.BuildCostFarthings;
                    if (annualPermille < data.Scenario.AiMinAnnualReturn.MulRound(1000)) continue;
                    long owned = s.Buildings.Count(b => b.Firm == f.Index && b.City == c && b.Type == t);
                    options.Add(o.Value with { ReturnPermille = annualPermille / (1 + owned) });
                }
            // Expanding existing works needs no new plot: the outlet for capital once a town fills up.
            foreach (var b in s.Buildings.Where(b => b.Firm == f.Index).OrderBy(b => b.Id))
            {
                long cost = FirmActions.UpgradeCost(data, b);
                if (cost + cost / 4 > f.Cash) continue;
                var o = Evaluate(data, s, b.City, b.Type);
                if (o is null) continue;
                long annualPermille = o.Value.MonthlyProfit * 12 * 1000 / cost;
                if (annualPermille < data.Scenario.AiMinAnnualReturn.MulRound(1000)) continue;
                if (options.Any(x => x.UpgradeId != 0 && x.City == b.City && x.Type == b.Type)) continue;
                long owned = s.Buildings.Count(x => x.Firm == f.Index && x.City == b.City && x.Type == b.Type);
                options.Add(o.Value with { ReturnPermille = annualPermille / (1 + owned), UpgradeId = b.Id });
            }
            if (options.Count == 0) continue;
            options.Sort((a, b) => a.ReturnPermille != b.ReturnPermille ? b.ReturnPermille.CompareTo(a.ReturnPermille)
                : a.City != b.City ? a.City.CompareTo(b.City) : a.Type != b.Type ? a.Type.CompareTo(b.Type) : a.UpgradeId.CompareTo(b.UpgradeId));
            var choice = options[(int)(pick % (uint)Math2.MinInt(3, options.Count))];
            Building? built;
            if (choice.UpgradeId != 0)
            {
                built = s.Buildings.First(b => b.Id == choice.UpgradeId);
                if (!FirmActions.Upgrade(data, s, f, built, out _)) continue;
            }
            else built = FirmActions.Build(data, s, f, choice.City, choice.Type, out _,
                plot: FirmActions.AiPlot(data, s, choice.City, data.BuildingTypes[choice.Type]));
            if (built is null || choice.SellCity == choice.City) continue;
            built.AutoSellOutputs = false;
            var recipe = data.Recipes[data.BuildingTypes[choice.Type].Recipe];
            foreach (var o in recipe.Outputs)
            {
                var existing = s.Routes.FirstOrDefault(r => r.Firm == f.Index && r.From == choice.City && r.To == choice.SellCity && r.Good == o.Good);
                long qty = data.BuildingTypes[choice.Type].BatchesPerMonth * o.Quantity;
                if (existing != null) { existing.QuantityPerMonth += qty; continue; }
                s.Routes.Add(new TradeRoute
                {
                    Id = s.NextEntityId++, Firm = f.Index, From = choice.City, To = choice.SellCity, Good = o.Good,
                    QuantityPerMonth = qty, BuyAtOrigin = false, SellAtDestination = true,
                });
            }
        }
    }

    private readonly record struct Option(int City, int Type, int SellCity, long MonthlyProfit, long ReturnPermille = 0, long UpgradeId = 0, long Revenue = 0);

    /// <summary>
    /// Monthly profit of one new building at city c, including the price impact of buying a full month's inputs
    /// and selling a full month's output, in the best reachable market (net of carriage).
    /// </summary>
    private static Option? Evaluate(GameData data, WorldState s, int c, int t)
    {
        var bt = data.BuildingTypes[t];
        var r = data.Recipes[bt.Recipe];
        long cap = bt.BatchesPerMonth;
        long cost = WageSystem.Monthly(data, s, c, bt) + cap * r.ConversionCostFarthings;
        foreach (var i in r.Inputs)
        {
            if (!data.Cities[c].HasMarket[i.Good]) return null;
            long q = cap * i.Quantity;
            if (q > s.Stock[s.Ix(c, i.Good)] / 2) return null; // can't source reliably
            cost += Markets.BuyCost(data, s, c, i.Good, q);
        }
        long bestRevenue = long.MinValue;
        int bestCity = -1;
        for (int d = 0; d < s.CityCount; d++)
        {
            // AI manufacturers sell at home; overseas ventures are the merchant's game (ADR-008).
            if (data.Cities[d].Abroad) continue;
            if (!Transport.Path(data, s, c, d, r.Outputs[0].Good).Reachable) continue;
            long revenue = 0;
            bool ok = true;
            foreach (var o in r.Outputs)
            {
                if (!data.Cities[d].HasMarket[o.Good]) { ok = false; break; }
                long q = cap * o.Quantity;
                revenue += Markets.SaleRevenue(data, s, d, o.Good, q);
                if (d != c) revenue -= (data.Goods[o.Good].WeightTonnes * q).MulRound(Transport.Path(data, s, c, d, o.Good).CostFarthingsPerTonne);
            }
            if (!ok) continue;
            if (d != c) revenue -= revenue / 20; // prefer local sales unless shipping clearly pays (risk, capital in transit)
            if (revenue > bestRevenue) { bestRevenue = revenue; bestCity = d; }
        }
        if (bestCity < 0) return null;
        return new Option(c, t, bestCity, bestRevenue - cost, Revenue: bestRevenue);
    }
}
