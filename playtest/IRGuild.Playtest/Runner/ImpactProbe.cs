using System.Globalization;
using IRGuild.Playtest.Agents;
using IRGuild.Playtest.Core;
using IRGuild.Sim;
using IRGuild.Sim.Data;

namespace IRGuild.Playtest.Runner;

/// <summary>
/// Counterfactual impact and predictability probe. In AI-only worlds (idle player seat), for each candidate
/// plan: fork twice with Clone(); apply the plan in one fork, hold in the other; run 1 and 12 months.
/// Reports (a) the largest posted-price change the plan causes in any market (vs the hold fork), and
/// (b) realised vs estimated annual return, where realised = 12-month difference in operating profit / outlay.
/// Same seed, same shocks, so the difference is the plan's own effect.
/// </summary>
public static class ImpactProbe
{
    public static void Run(GameData data, int seeds, int[] atYears, int maxPlans, TextWriter o)
    {
        var gen = new CandidateGenerator();
        var kinds = new HashSet<PlanKind> { PlanKind.Build, PlanKind.Chain, PlanKind.Route };
        o.WriteLine("year,seed,kind,label,outlay,est_annual_return,realised_annual_return,max_price_move_1m,max_price_move_12m,market_12m");
        for (ulong seed = 1; seed <= (ulong)seeds; seed++)
        {
            var sim = new Simulation(data, seed, "merchant");
            long done = 0;
            foreach (var y in atYears.OrderBy(v => v))
            {
                for (; done < y * 12L; done++) sim.StepMonth();
                var x = new BotContext(sim, Simulation.PlayerFirmId);
                var plans = gen.Generate(x, kinds).Where(p => p.Kind != PlanKind.Hold && p.Outlay <= x.Firm.Cash)
                    .OrderByDescending(p => p.AnnualReturn).ThenBy(p => p.Label, StringComparer.Ordinal).Take(maxPlans).ToList();
                var (hold1, hold12, holdProfit) = Play(sim, null);
                foreach (var p in plans)
                {
                    var (s1, s12, profit) = Play(sim, p);
                    var (m1, _) = MaxMove(hold1, s1);
                    var (m12, where) = MaxMove(hold12, s12);
                    double realised = p.Outlay > 0 ? (profit - holdProfit) / (double)p.Outlay : 0;
                    o.WriteLine(string.Create(CultureInfo.InvariantCulture,
                        $"{y},{seed},{p.Kind},\"{p.Label}\",{p.Outlay},{p.AnnualReturn:F4},{realised:F4},{m1:F4},{m12:F4},{where}"));
                }
            }
        }
    }

    private static (WorldSnapshot After1, WorldSnapshot After12, long OperatingProfit) Play(Simulation live, Plan? plan)
    {
        var sim = live.Clone();
        var mem = new AgentMemory();
        if (plan != null)
        {
            foreach (var c in plan.Commands) sim.Enqueue(c);
            mem.FollowUps.AddRange(plan.FollowUps);
        }
        WorldSnapshot? s1 = null;
        long profit = 0;
        for (int m = 0; m < 12; m++)
        {
            Housekeeping.Run(new BotContext(sim, Simulation.PlayerFirmId), mem);
            sim.StepMonth();
            var s = sim.Snapshot();
            profit += s.Firms.First(f => f.Id == Simulation.PlayerFirmId).LastMonthProfit;
            if (m == 0) s1 = s;
        }
        return (s1!, sim.Snapshot(), profit);
    }

    private static (double Move, string Market) MaxMove(WorldSnapshot a, WorldSnapshot b)
    {
        double best = 0; string where = "-";
        for (int c = 0; c < a.Cities.Count; c++)
            for (int g = 0; g < a.Cities[c].Markets.Count; g++)
            {
                var ma = a.Cities[c].Markets[g];
                if (!ma.HasMarket || ma.PriceFarthings <= 0) continue;
                double mv = Math.Abs(b.Cities[c].Markets[g].PriceFarthings / (double)ma.PriceFarthings - 1);
                if (mv > best) { best = mv; where = $"{a.Cities[c].Id}/{ma.Good}"; }
            }
        return (best, where);
    }
}
