using System.Collections.Concurrent;
using System.Globalization;
using IRGuild.Playtest.Core;
using IRGuild.Sim;
using IRGuild.Sim.Data;

namespace IRGuild.Playtest.Runner;

/// <summary>
/// Do bots interfere and specialise? For each league world records, per firm (bots and the AI houses pooled as "ai"),
/// the value of its monthly market transactions by market (city, good, side): works inputs bought and outputs sold
/// on automation, route purchases at origin and sales at destination, at posted prices. From that:
/// specialisation (HHI over goods, count of output sectors) and pairwise overlap Σ_m min(s_f(m), s_h(m)).
/// Externalities: the league is re-run with each bot replaced by `passive` (same seats, same firms, same seed);
/// the change in every other seat's CAGR is the cross-firm effect of that bot.
/// Output: exposure.csv (lineup_variant, seed, firm, agent, city, good, side, value_gbp) and seats.csv.
/// </summary>
public static class Contention
{
    public static void Run(GameData data, int seeds, int years, IReadOnlyList<string> specs, string outDir, int jobs)
    {
        Directory.CreateDirectory(outDir);
        var exp = new ConcurrentBag<string>();
        var seats = new ConcurrentBag<string>();
        var variants = new List<(string Name, string[] Specs)> { ("full", specs.ToArray()) };
        for (int i = 0; i < specs.Count; i++)
            if (specs[i] != "passive")
            {
                var v = specs.ToArray(); v[i] = "passive";
                variants.Add(($"minus{i}", v));
            }
        var work = variants.SelectMany(v => Enumerable.Range(1, seeds).Select(s => (v, (ulong)s))).ToList();
        Parallel.ForEach(work, new ParallelOptions { MaxDegreeOfParallelism = jobs }, w =>
        {
            var (v, seed) = w;
            var acc = new Dictionary<(string Firm, int C, int G, char Side), double>();
            var r = GameRunner.Run(data, seed, years, v.Specs, "contention", "merchant", v.Name == "full" ? (sim, s, ids) =>
            {
                var bot = ids.ToHashSet(StringComparer.Ordinal);
                string Who(string f) => bot.Contains(f) ? f : "ai";
                double P(int c, int g) => s.Cities[c].Markets[g].PriceFarthings / 960.0;
                void Add(string f, int c, int g, char side, double q)
                {
                    if (q <= 0 || !data.Cities[c].HasMarket[g]) return;
                    var k = (Who(f), c, g, side);
                    acc[k] = (acc.TryGetValue(k, out var a) ? a : 0) + q * P(c, g);
                }
                foreach (var b in s.Buildings)
                {
                    int c = data.CityIndex(b.City);
                    var rc = data.Recipes[data.BuildingTypes[data.BuildingTypeIndex(b.Type)].Recipe];
                    if (b.AutoBuyInputs) foreach (var io in rc.Inputs) Add(b.Firm, c, io.Good, 'B', b.BatchesLastMonth * io.Quantity);
                    if (b.AutoSellOutputs) foreach (var io in rc.Outputs) Add(b.Firm, c, io.Good, 'S', b.BatchesLastMonth * io.Quantity);
                }
                foreach (var rt in s.Routes)
                {
                    int g = data.GoodIndex(rt.Good);
                    if (rt.BuyAtOrigin) Add(rt.Firm, data.CityIndex(rt.From), g, 'B', rt.ShippedLastMonth);
                    if (rt.SellAtDestination) Add(rt.Firm, data.CityIndex(rt.To), g, 'S', rt.ShippedLastMonth);
                }
            } : null);
            foreach (var ((f, c, g, side), val) in acc)
            {
                string agent = f == "ai" ? "ai" : r.Seats.First(x => x.Firm == f).Agent;
                exp.Add(string.Create(CultureInfo.InvariantCulture,
                    $"{v.Name},{seed},{f},{agent},{data.Cities[c].Id},{data.Goods[g].Id},{side},{val / years:F1}\n"));
            }
            for (int i = 0; i < r.Seats.Count; i++)
            {
                var st = r.Seats[i];
                seats.Add(string.Create(CultureInfo.InvariantCulture,
                    $"{v.Name},{seed},{i},{st.Firm},{st.Agent},{st.Cagr(years):F5},{(st.Bankrupt ? 1 : 0)}\n"));
            }
        });
        File.WriteAllText(Path.Combine(outDir, "exposure.csv"),
            "variant,seed,firm,agent,city,good,side,gbp_per_year\n" + string.Concat(exp.OrderBy(x => x, StringComparer.Ordinal)));
        File.WriteAllText(Path.Combine(outDir, "seats.csv"),
            "variant,seed,seat,firm,agent,cagr,bankrupt\n" + string.Concat(seats.OrderBy(x => x, StringComparer.Ordinal)));
    }
}
