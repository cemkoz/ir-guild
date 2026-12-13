using System.Collections.Concurrent;
using System.Globalization;
using IRGuild.Sim;
using IRGuild.Sim.Data;

namespace IRGuild.Playtest.Runner;

/// <summary>
/// Specialised AI houses (ADR-014): do they survive, earn sensible returns, and stay out of the way of the player?
/// For each lineup and seed, every firm at each year end: net worth, plant at cost (Σ build cost × level), works,
/// levels, routes, the year's operating profit and the firm's share of all firms' net worth.
/// Output houses.csv (lineup, seed, year, firm, ai, bankrupt, net_worth_gbp, plant_gbp, works, levels, routes, profit_gbp, nw_share)
/// and a summary per lineup × firm on stdout: survival, median net worth at 1800/1830/end, median return on net worth
/// (year's profit / opening net worth) and median net-worth share at the end.
/// </summary>
public static class HouseProbe
{
    private sealed record Row(string Lineup, ulong Seed, int Year, string Firm, bool Ai, bool Bankrupt, double NetWorth, double Plant,
        int Works, int Levels, int Routes, double Profit, double Share, double DebtShare = 0, bool PanicYear = false);

    public static void Run(GameData data, int seeds, int years, IReadOnlyList<(string Name, string[] Specs)> lineups, int? aiHouses,
        string outDir, int jobs, TextWriter summary, string? aiDifficulty = null)
    {
        Directory.CreateDirectory(outDir);
        var rows = new ConcurrentBag<Row>();
        var work = lineups.SelectMany(l => Enumerable.Range(1, seeds).Select(s => (l, (ulong)s))).ToList();
        Parallel.ForEach(work, new ParallelOptions { MaxDegreeOfParallelism = jobs }, w =>
        {
            var (l, seed) = w;
            var profit = new Dictionary<string, double>();
            int month = 0;
            bool panic = false;
            GameRunner.Run(data, seed, years, l.Specs.Length == 0 ? new[] { GameRunner.Baseline } : l.Specs, "houses", "merchant", (sim, s, ids) =>
            {
                month++;
                panic |= s.Credit?.Conditions.Panic == true;
                foreach (var f in s.Firms) profit[f.Id] = profit.GetValueOrDefault(f.Id) + f.LastMonthProfit / 960.0;
                if (month % 12 != 0) return;
                int year = data.Economy.StartYear + month / 12 - 1;
                double total = s.Firms.Where(f => !f.Bankrupt).Sum(f => Math.Max(0, f.NetWorth / 960.0));
                foreach (var f in s.Firms)
                {
                    var bs = s.Buildings.Where(b => b.Firm == f.Id).ToList();
                    double plant = bs.Sum(b => data.BuildingTypes[data.BuildingTypeIndex(b.Type)].BuildCostFarthings * (double)b.Level / 960.0);
                    double nw = f.NetWorth / 960.0;
                    double debt = (s.Credit?.Firms.FirstOrDefault(x => x.Firm == f.Id)?.DebtToAssetsPermille ?? 0) / 1000.0;
                    rows.Add(new Row(l.Name, seed, year, f.Id, f.IsAi, f.Bankrupt, nw, plant, bs.Count, bs.Sum(b => b.Level),
                        s.Routes.Count(r => r.Firm == f.Id), profit.GetValueOrDefault(f.Id), total > 0 && !f.Bankrupt ? Math.Max(0, nw) / total : 0,
                        debt, panic));
                }
                profit.Clear();
                panic = false;
            }, aiHouses, aiDifficulty);
        });
        var all = rows.OrderBy(r => r.Lineup, StringComparer.Ordinal).ThenBy(r => r.Seed).ThenBy(r => r.Year).ThenBy(r => r.Firm, StringComparer.Ordinal).ToList();
        File.WriteAllText(Path.Combine(outDir, "houses.csv"),
            "lineup,seed,year,firm,ai,bankrupt,net_worth_gbp,plant_gbp,works,levels,routes,profit_gbp,nw_share,debt_to_assets,panic_year\n" + string.Concat(all.Select(r =>
                string.Create(CultureInfo.InvariantCulture,
                    $"{r.Lineup},{r.Seed},{r.Year},{r.Firm},{(r.Ai ? 1 : 0)},{(r.Bankrupt ? 1 : 0)},{r.NetWorth:F0},{r.Plant:F0},{r.Works},{r.Levels},{r.Routes},{r.Profit:F0},{r.Share:F4},{r.DebtShare:F3},{(r.PanicYear ? 1 : 0)}\n"))));

        int endYear = data.Economy.StartYear + years - 1;
        // The yardstick for difficulty: the player seat's net worth against the median house's, per seed, at the end.
        foreach (var lg in all.Where(r => r.Year == endYear).GroupBy(r => r.Lineup).OrderBy(g => g.Key, StringComparer.Ordinal))
        {
            var ratios = lg.GroupBy(r => r.Seed).Select(sg =>
            {
                var me = sg.FirstOrDefault(r => r.Firm == "player");
                var hs = sg.Where(r => r.Ai).Select(r => r.Bankrupt ? 0 : r.NetWorth).OrderBy(v => v).ToList();
                return me is null || hs.Count == 0 ? double.NaN : (me.Bankrupt ? 0 : me.NetWorth) / Math.Max(1, hs[hs.Count / 2]);
            }).Where(v => !double.IsNaN(v)).OrderBy(v => v).ToList();
            // What a player sees on the Rivals tab: the richest house against them, at 1780, 1800 and the end.
            foreach (int y in new[] { 1780, 1800, endYear })
            {
                var lead = all.Where(r => r.Lineup == lg.Key && r.Year == y).GroupBy(r => r.Seed).Select(sg =>
                {
                    var me = sg.FirstOrDefault(r => r.Firm == "player");
                    var top = sg.Where(r => r.Ai && !r.Bankrupt).Select(r => r.NetWorth).DefaultIfEmpty(0).Max();
                    return me is null ? double.NaN : top / Math.Max(1, me.Bankrupt ? 1 : me.NetWorth);
                }).Where(v => !double.IsNaN(v)).OrderBy(v => v).ToList();
                if (lead.Count > 0)
                    summary.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{lg.Key}: richest house / player in {y}: median {lead[lead.Count / 2]:F2}"));
            }
            if (ratios.Count > 0)
                summary.WriteLine(string.Create(CultureInfo.InvariantCulture,
                    $"{lg.Key}: player / median house net worth at the end: median {ratios[ratios.Count / 2]:F2}, player ahead of the median house in {ratios.Count(v => v > 1)}/{ratios.Count} seeds"));
        }
        // Credit (ADR-014): how leveraged the houses run, and whether their failures bunch in panic years (this year or last).
        foreach (var lg in all.GroupBy(r => r.Lineup).OrderBy(g => g.Key, StringComparer.Ordinal))
        {
            var live = lg.Where(r => r.Ai && !r.Bankrupt).ToList();
            string Period(int y0, int y1)
            {
                var v = live.Where(r => r.Year >= y0 && r.Year <= y1).Select(r => r.DebtShare).OrderBy(x => x).ToList();
                return v.Count == 0 ? "  -  " : string.Create(CultureInfo.InvariantCulture, $"{v[v.Count / 2]:F2}/{v.Average():F2}");
            }
            var panicYears = lg.Where(r => r.PanicYear).Select(r => (r.Seed, r.Year)).ToHashSet();
            var fails = lg.Where(r => r.Ai && r.Bankrupt).GroupBy(r => (r.Seed, r.Firm)).Select(g => (g.Key.Seed, Year: g.Min(r => r.Year))).ToList();
            int inPanic = fails.Count(x => panicYears.Contains((x.Seed, x.Year)) || panicYears.Contains((x.Seed, x.Year - 1)));
            int seedYears = lg.Select(r => (r.Seed, r.Year)).Distinct().Count();
            summary.WriteLine(string.Create(CultureInfo.InvariantCulture,
                $"{lg.Key}: house debt/assets median/mean 1770-99 {Period(1770, 1799)}, 1800-29 {Period(1800, 1829)}, 1830-59 {Period(1830, 1859)}, 1860+ {Period(1860, 3000)}; " +
                $"house failures {fails.Count}, {inPanic} in or just after a panic year (panic years are {(seedYears == 0 ? 0 : 2.0 * panicYears.Count / seedYears):P0} of the window)"));
        }
        summary.WriteLine($"{"lineup",-8} {"firm",-14} {"alive",6} {"nw1800",9} {"nw1830",9} {"nwEnd",10} {"RoNW",6} {"works",5} {"routes",6} {"shareEnd",8}");
        foreach (var g in all.GroupBy(r => (r.Lineup, Kind: r.Ai ? r.Firm : r.Firm == "player" ? "player" : "bots")).OrderBy(g => g.Key.Lineup, StringComparer.Ordinal).ThenBy(g => g.Key.Kind, StringComparer.Ordinal))
        {
            var end = g.Where(r => r.Year == endYear).ToList();
            double Med(IEnumerable<double> v) { var a = v.OrderBy(x => x).ToList(); return a.Count == 0 ? double.NaN : a[a.Count / 2]; }
            // Return on net worth: the year's operating profit over the previous year-end's net worth, solvent years only.
            var byKey = g.ToDictionary(r => (r.Seed, r.Firm, r.Year));
            var ronw = g.Where(r => !r.Bankrupt && byKey.TryGetValue((r.Seed, r.Firm, r.Year - 1), out var p) && p.NetWorth > 0)
                .Select(r => r.Profit / byKey[(r.Seed, r.Firm, r.Year - 1)].NetWorth);
            summary.WriteLine(string.Create(CultureInfo.InvariantCulture,
                $"{g.Key.Lineup,-8} {g.Key.Kind,-14} {end.Count(r => !r.Bankrupt),3}/{end.Count,-2} {Med(g.Where(r => r.Year == 1800).Select(r => r.NetWorth)),9:F0} {Med(g.Where(r => r.Year == 1830).Select(r => r.NetWorth)),9:F0} {Med(end.Select(r => r.NetWorth)),10:F0} {Med(ronw),6:P1} {Med(end.Select(r => (double)r.Works)),5:F0} {Med(end.Select(r => (double)r.Routes)),6:F0} {Med(end.Select(r => r.Share)),8:P1}"));
        }
    }
}
