using System.Collections.Concurrent;
using System.Globalization;
using System.Text;
using IRGuild.Sim.Data;

namespace IRGuild.Playtest.Runner;

public sealed record Lineup(string Label, IReadOnlyList<string> Agents);

/// <summary>Runs scenarios × seeds in parallel and writes tidy CSVs (sorted, so output is order-independent).</summary>
public static class Batch
{
    /// <summary>solo: each agent alone in the player seat (plus the AI-only baseline).</summary>
    public static IEnumerable<Lineup> Solo(IEnumerable<string> agents) =>
        agents.Select(a => new Lineup(a == GameRunner.Baseline ? "baseline" : "solo", new[] { a }));

    /// <summary>league: every agent in one world.</summary>
    public static Lineup League(IEnumerable<string> agents) =>
        new("league", agents.Where(a => a != GameRunner.Baseline).ToList());

    /// <summary>pairs: every unordered pair including self-play, for the EGTA meta-game payoff matrix.</summary>
    public static IEnumerable<Lineup> Pairs(IReadOnlyList<string> agents)
    {
        var a = agents.Where(x => x != GameRunner.Baseline).ToList();
        for (int i = 0; i < a.Count; i++)
            for (int j = i; j < a.Count; j++)
                yield return new Lineup("pair", new[] { a[i], a[j] });
    }

    public static List<WorldResult> Run(GameData data, IReadOnlyList<Lineup> scenarios, IReadOnlyList<ulong> seeds, int years,
        string startOption, int parallelism, Action<string>? log = null)
    {
        var jobs = scenarios.SelectMany(sc => seeds.Select(s => (sc, s))).ToList();
        var results = new ConcurrentBag<WorldResult>();
        int done = 0;
        Parallel.ForEach(jobs, new ParallelOptions { MaxDegreeOfParallelism = parallelism }, job =>
        {
            results.Add(GameRunner.Run(data, job.s, years, job.sc.Agents, job.sc.Label, startOption));
            int k = Interlocked.Increment(ref done);
            if (log != null && (k % Math.Max(1, jobs.Count / 10) == 0 || k == jobs.Count)) log($"{k}/{jobs.Count} worlds");
        });
        return results.OrderBy(r => r.Scenario, StringComparer.Ordinal)
                      .ThenBy(r => string.Join("|", r.Seats.Select(s => s.Agent)), StringComparer.Ordinal)
                      .ThenBy(r => r.Seed).ToList();
    }

    public static void Write(string dir, IReadOnlyList<WorldResult> results, double cvLimit = 0.5)
    {
        Directory.CreateDirectory(dir);
        var inv = CultureInfo.InvariantCulture;
        var worlds = new StringBuilder("scenario,lineup,seed,start_option,years,flagged_markets,ai_mean_cagr,ai_bankrupt,monthly_moves_gt10,market_months,ms,hash\n");
        var seats = new StringBuilder("scenario,lineup,seed,seat,firm,agent,start_nw,final_nw,cagr,max_drawdown,bankrupt,rejections\n");
        var yearly = new StringBuilder("scenario,lineup,seed,firm,agent,year,net_worth,cash,debt,profit,credit_limit\n");
        var markets = new StringBuilder("scenario,lineup,seed,city,good,cv,min,max,clamped\n");
        var ai = new StringBuilder("scenario,lineup,seed,firm,start_nw,final_nw,cagr,bankrupt\n");
        foreach (var r in results)
        {
            string lineup = r.Seats.Count == 0 ? "-" : string.Join("+", r.Seats.Select(s => s.Agent));
            string key = $"{r.Scenario},{lineup},{r.Seed}";
            var aiC = r.Ai.Select(a => Stats.Cagr(a.StartNetWorth, a.FinalNetWorth, r.Years)).ToList();
            worlds.Append(inv, $"{key},{r.StartOption},{r.Years},{r.Markets.Count(m => m.Flagged(cvLimit))},{(aiC.Count > 0 ? aiC.Average() : 0):F5},{r.Ai.Count(a => a.Bankrupt)},{r.MonthlyMovesOver10Pct},{r.MarketMonths},{r.Ms},{r.FinalHash}\n");
            for (int i = 0; i < r.Seats.Count; i++)
            {
                var s = r.Seats[i];
                seats.Append(inv, $"{key},{i},{s.Firm},{s.Agent},{s.StartNetWorth},{s.FinalNetWorth},{s.Cagr(r.Years):F5},{s.MaxDrawdown:F4},{(s.Bankrupt ? 1 : 0)},{s.Rejections}\n");
                foreach (var y in s.Yearly) yearly.Append(inv, $"{key},{s.Firm},{s.Agent},{y.Year},{y.NetWorth},{y.Cash},{y.Debt},{y.Profit},{y.CreditLimit}\n");
            }
            foreach (var (firm, rows) in r.AiYearly)
                foreach (var y in rows) yearly.Append(inv, $"{key},{firm},ai,{y.Year},{y.NetWorth},{y.Cash},{y.Debt},{y.Profit},{y.CreditLimit}\n");
            foreach (var m in r.Markets) markets.Append(inv, $"{key},{m.City},{m.Good},{m.Cv:F4},{m.Min:F3},{m.Max:F3},{(m.Clamped ? 1 : 0)}\n");
            foreach (var (a, c) in r.Ai.Zip(aiC)) ai.Append(inv, $"{key},{a.Firm},{a.StartNetWorth},{a.FinalNetWorth},{c:F5},{(a.Bankrupt ? 1 : 0)}\n");
        }
        File.WriteAllText(Path.Combine(dir, "worlds.csv"), worlds.ToString());
        File.WriteAllText(Path.Combine(dir, "seats.csv"), seats.ToString());
        File.WriteAllText(Path.Combine(dir, "yearly.csv"), yearly.ToString());
        File.WriteAllText(Path.Combine(dir, "markets.csv"), markets.ToString());
        File.WriteAllText(Path.Combine(dir, "ai.csv"), ai.ToString());
    }
}
