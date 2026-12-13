using System.Collections.Concurrent;
using System.Globalization;
using IRGuild.Sim;
using IRGuild.Sim.Data;

namespace IRGuild.Playtest.Runner;

/// <summary>
/// Profit rates by sector and year: for each building type, Σ monthly profit × 12 / Σ (build cost × level) over all
/// firms' works, plus the count of works and levels, for a given lineup (empty = hands-off AI world).
/// Also works.csv: every works at each year end (id, firm, type, level, monthly batches and output), for firm-size and exit moments.
/// Output: sectors.csv (lineup, seed, year, type, works, levels, capital_gbp, profit_gbp, rate).
/// </summary>
public static class SectorProbe
{
    public static void Run(GameData data, int seeds, int years, IReadOnlyList<(string Name, string[] Specs)> lineups, string outDir, int jobs)
    {
        Directory.CreateDirectory(outDir);
        var rows = new ConcurrentBag<string>();
        var worksRows = new ConcurrentBag<string>();
        var techRows = new ConcurrentBag<string>();
        var work = lineups.SelectMany(l => Enumerable.Range(1, seeds).Select(s => (l, (ulong)s))).ToList();
        Parallel.ForEach(work, new ParallelOptions { MaxDegreeOfParallelism = jobs }, w =>
        {
            var (l, seed) = w;
            int nt = data.BuildingTypes.Count;
            var prof = new double[nt]; var cap = new double[nt]; var works = new int[nt]; var lev = new int[nt];
            int month = 0;
            GameRunner.Run(data, seed, years, l.Specs.Length == 0 ? new[] { GameRunner.Baseline } : l.Specs, "sectors", "merchant", (sim, s, ids) =>
            {
                month++;
                foreach (var b in s.Buildings)
                {
                    int t = data.BuildingTypeIndex(b.Type);
                    prof[t] += b.ProfitLastMonth / 960.0;
                    cap[t] += Capital.PerLevel(data, b) * (double)b.Level / 960.0 / 12.0;
                    if (month % 12 == 0) { works[t]++; lev[t] += b.Level; }
                }
                if (month % 12 != 0) return;
                int year = 1770 + month / 12 - 1;
                foreach (var t in s.Technologies ?? Array.Empty<TechnologySnapshot>())
                    techRows.Add(string.Create(CultureInfo.InvariantCulture,
                        $"{l.Name},{seed},{year},{t.BuildingType},{t.Id},{t.SharePermille},{t.OutputSharePermille},{t.UnitCostPerBatch}\n"));
                foreach (var b in s.Buildings)
                {
                    var r = data.Recipes[data.BuildingTypes[data.BuildingTypeIndex(b.Type)].Recipe];
                    long outQ = r.Outputs.Length == 0 ? 0 : b.BatchesLastMonth * r.Outputs[0].Quantity;
                    // Integration (ADR-025): share of inputs used over the last 12 months that the works did not buy on the spot
                    // market (own supply), its last 12 months' profit and its capital at the method's cost.
                    long used = 0, bought = 0;
                    foreach (var m in b.RecentAccounts ?? Array.Empty<WorksMonth>()) { used += m.InputUnitsUsed; bought += m.InputUnitsBought; }
                    double own = used > 0 ? Math.Clamp(1.0 - (double)bought / used, 0, 1) : -1;
                    long p12 = (b.RecentProfits ?? Array.Empty<long>()).Sum();
                    worksRows.Add(string.Create(CultureInfo.InvariantCulture,
                        $"{l.Name},{seed},{year},{b.Id},{b.Firm},{b.Type},{b.Method},{b.Level},{b.BuiltTick},{b.BatchesLastMonth},{outQ},{own:F3},{p12 / 960.0:F0},{Capital.PerLevel(data, b) * b.Level / 960.0:F0}\n"));
                }
                for (int t = 0; t < nt; t++)
                {
                    if (cap[t] > 0)
                        rows.Add(string.Create(CultureInfo.InvariantCulture,
                            $"{l.Name},{seed},{year},{data.BuildingTypes[t].Id},{works[t]},{lev[t]},{cap[t]:F0},{prof[t]:F0},{prof[t] / cap[t]:F4}\n"));
                    prof[t] = cap[t] = 0; works[t] = lev[t] = 0;
                }
            });
        });
        File.WriteAllText(Path.Combine(outDir, "works.csv"),
            "lineup,seed,year,id,firm,type,method,level,built_tick,batches_month,output_month,own_input_share,profit_12m_gbp,capital_gbp\n" + string.Concat(worksRows.OrderBy(x => x, StringComparer.Ordinal)));
        File.WriteAllText(Path.Combine(outDir, "tech.csv"),
            "lineup,seed,year,type,method,share_permille,output_share_permille,unit_cost_farthings\n" + string.Concat(techRows.OrderBy(x => x, StringComparer.Ordinal)));
        File.WriteAllText(Path.Combine(outDir, "sectors.csv"),
            "lineup,seed,year,type,works,levels,capital_gbp,profit_gbp,rate\n" + string.Concat(rows.OrderBy(x => x, StringComparer.Ordinal)));
    }
}
