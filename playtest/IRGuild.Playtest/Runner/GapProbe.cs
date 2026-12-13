using System.Collections.Concurrent;
using System.Globalization;
using System.Text;
using IRGuild.Playtest.Core;
using IRGuild.Sim;
using IRGuild.Sim.Data;

namespace IRGuild.Playtest.Runner;

/// <summary>
/// Calibration validation (Cem's principle: the constraints should reproduce historical regional price gaps
/// even against optimising traders). For each direct link and good traded at both ends, records the annual
/// mean price ratio (dearer end / cheaper end, posted prices), the link's utilisation and congestion, with
/// 0, 1 or k optimising trader bots in the world; plus each trader's return by decade window.
/// Output: gaps.csv (lineup, seed, year, link, good, ratio, util) and traders.csv (lineup, seed, decade, seat, cagr).
/// </summary>
public static class GapProbe
{
    public static void Run(GameData data, int seeds, int years, IReadOnlyList<string[]> lineups, string outDir, int jobs)
    {
        Directory.CreateDirectory(outDir);
        var gaps = new ConcurrentBag<string>();
        var traders = new ConcurrentBag<string>();
        var work = lineups.SelectMany(l => Enumerable.Range(1, seeds).Select(s => (l, (ulong)s))).ToList();
        Parallel.ForEach(work, new ParallelOptions { MaxDegreeOfParallelism = jobs }, w => One(data, w.l, w.Item2, years, gaps, traders));
        File.WriteAllText(Path.Combine(outDir, "gaps.csv"),
            "lineup,seed,year,city_a,city_b,good,price_a,price_b,ratio,util,congestion_permille\n" + string.Concat(gaps.OrderBy(x => x, StringComparer.Ordinal)));
        File.WriteAllText(Path.Combine(outDir, "traders.csv"),
            "lineup,seed,seat,agent,decade,nw_start,nw_end,cagr,debt_end\n" + string.Concat(traders.OrderBy(x => x, StringComparer.Ordinal)));
    }

    private static void One(GameData data, string[] lineup, ulong seed, int years, ConcurrentBag<string> gaps, ConcurrentBag<string> traders)
    {
        var inv = CultureInfo.InvariantCulture;
        string name = lineup.Length == 0 ? "none" : string.Join("+", lineup);
        int n = lineup.Length;
        var ids = Enumerable.Range(0, n).Select(i => i == 0 ? Simulation.PlayerFirmId : $"bot_{i}").ToList();
        var sim = new Simulation(data, seed, n == 0 ? null : "merchant", withPlayer: n > 0, externalFirms: n > 1 ? ids.Skip(1).ToList() : null);
        var agents = lineup.Select((s, i) => GameRunner.MakeAgent(s, seed * 1000 + (ulong)i)).ToList();
        int C = data.Cities.Count, G = data.Goods.Count;
        var priceSum = new double[C * G];
        var linkUtil = new Dictionary<(string, string), (double util, double cong, int k)>();
        var nwByYear = ids.Select(_ => new List<(long nw, long debt)>()).ToList();
        var s0 = sim.Snapshot();
        for (int i = 0; i < n; i++) nwByYear[i].Add((s0.Firms.First(f => f.Id == ids[i]).NetWorth, 0));

        for (int m = 0; m < years * 12; m++)
        {
            if (n > 0)
            {
                var snap = sim.Snapshot();
                for (int k = 0; k < n; k++)
                {
                    int i = (m + k) % n;
                    var x = new BotContext(sim, ids[i], snap);
                    if (!x.Firm.Bankrupt) agents[i].Act(x);
                }
            }
            sim.StepMonth();
            var s = sim.Snapshot();
            for (int c = 0; c < C; c++)
                for (int g = 0; g < G; g++) priceSum[c * G + g] += s.Cities[c].Markets[g].PriceFarthings;
            foreach (var l in s.Links ?? Array.Empty<LinkSnapshot>())
            {
                var key = (l.CityA, l.CityB);
                linkUtil.TryGetValue(key, out var u);
                linkUtil[key] = (u.util + (l.WeeklyCapacityTonnes > 0 ? l.TonnesThisWeek / (double)l.WeeklyCapacityTonnes : 0),
                                 u.cong + l.CongestionPermille, u.k + 1);
            }
            if ((m + 1) % 12 != 0) continue;
            int year = s.Year - 1;
            foreach (var link in data.Links)
            {
                int a = link.CityA, b = link.CityB;
                string A = data.Cities[a].Id, B = data.Cities[b].Id;
                linkUtil.TryGetValue((A, B), out var u);
                double util = u.k > 0 ? u.util / u.k : 0, cong = u.k > 0 ? u.cong / u.k : 0;
                for (int g = 0; g < G; g++)
                {
                    if (!data.Cities[a].HasMarket[g] || !data.Cities[b].HasMarket[g]) continue;
                    double pa = priceSum[a * G + g] / 12, pb = priceSum[b * G + g] / 12;
                    double ratio = Math.Max(pa, pb) / Math.Max(1, Math.Min(pa, pb));
                    gaps.Add(string.Create(inv, $"{name},{seed},{year},{A},{B},{data.Goods[g].Id},{pa:F1},{pb:F1},{ratio:F4},{util:F4},{cong:F0}\n"));
                }
            }
            Array.Clear(priceSum);
            linkUtil.Clear();
            for (int i = 0; i < n; i++)
            {
                var f = s.Firms.First(f => f.Id == ids[i]);
                nwByYear[i].Add((f.NetWorth, Math.Max(0, -f.Cash)));
            }
        }
        // Trader returns by decade window (index 0 = start of 1770).
        for (int i = 0; i < n; i++)
            for (int d0 = 0; d0 + 10 <= years; d0 += 10)
            {
                var (a, _) = nwByYear[i][d0];
                var (b, debt) = nwByYear[i][d0 + 10];
                traders.Add(string.Create(inv, $"{name},{seed},{i},{lineup[i]},{data.Economy.StartYear + d0}s,{a},{b},{Stats.Cagr(a, b, 10):F5},{debt}\n"));
            }
        foreach (var ag in agents) (ag as IDisposable)?.Dispose();
    }
}
