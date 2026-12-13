using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using IRGuild.Sim;
using IRGuild.Sim.Data;

// Town growth calibration (ADR-026).
//   irguild-sim towns-report    [--seeds N]
//   irguild-sim towns-calibrate [--seeds N] [--passes N] [--write]
//   irguild-sim towns-stress    [--seeds N] [--town ID]   (boom and bust players; worst deviation from the census per town)
//   irguild-sim towns-civic     [--seeds N] [--town ID]   (ADR-028: health as a complement to works; payoff PV / cost per institution type)
// Hands-off runs (AI houses only, no player). The calibration rescales each town's base path B(t) at the census years by
// census / hands-off median, pass by pass, so the median population sits on the census.
internal static class TownsTool
{
    public static int Run(string[] args, string dataDir)
    {
        int seeds = 16, passes = 4;
        bool write = false;
        for (int i = 1; i < args.Length; i++)
            switch (args[i])
            {
                case "--seeds": seeds = int.Parse(args[++i], CultureInfo.InvariantCulture); break;
                case "--passes": passes = int.Parse(args[++i], CultureInfo.InvariantCulture); break;
                case "--write": write = true; break;
                case "--data": dataDir = args[++i]; break;
                case "--town": i++; break;
                default: Console.Error.WriteLine($"unknown option {args[i]}"); return 2;
            }
        string? only = null;
        for (int i = 1; i < args.Length; i++) if (args[i] == "--town") only = args[i + 1];
        if (args[0] == "towns-stress") return Stress(GameData.LoadFromDirectory(dataDir), seeds, only);
        if (args[0] == "towns-civic") return Civic(GameData.LoadFromDirectory(dataDir), seeds, only ?? "newcastle");
        if (args[0] == "towns-report")
        {
            var data = GameData.LoadFromDirectory(dataDir);
            Print(data, Medians(data, seeds));
            return 0;
        }
        // Iterate on a scratch copy of the data; --write copies the fitted towns.json back.
        string work = Path.Combine(Path.GetTempPath(), $"irguild-towns-{Environment.ProcessId}");
        Directory.CreateDirectory(work);
        foreach (var f in Directory.GetFiles(dataDir)) File.Copy(f, Path.Combine(work, Path.GetFileName(f)), true);
        string path = Path.Combine(work, "towns.json");
        for (int pass = 0; pass < passes; pass++)
        {
            var data = GameData.LoadFromDirectory(work);
            var med = Medians(data, seeds);
            Console.WriteLine($"pass {pass + 1}:");
            double worst = Print(data, med);
            var root = JsonNode.Parse(File.ReadAllText(path))!;
            foreach (var town in root["towns"]!.AsArray())
            {
                string city = town!["city"]!.GetValue<string>();
                var census = town["census"]!.AsArray().ToDictionary(p => p!["year"]!.GetValue<int>(), p => p!["population"]!.GetValue<long>());
                foreach (var b in town["base"]!.AsArray())
                {
                    int y = b!["year"]!.GetValue<int>();
                    if (y <= data.Economy.StartYear || !census.TryGetValue(y, out long target) || !med.TryGetValue((city, y), out long got) || got <= 0) continue;
                    long old = b["population"]!.GetValue<long>();
                    b["population"] = (long)Math.Round(old * (double)target / got);
                }
            }
            File.WriteAllText(path, root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + "\n");
            if (worst < 0.02) break;
        }
        Console.WriteLine("final check:");
        var fitted = GameData.LoadFromDirectory(work);
        Print(fitted, Medians(fitted, seeds));
        if (write)
        {
            File.Copy(path, Path.Combine(dataDir, "towns.json"), true);
            Console.WriteLine($"wrote base paths to {Path.Combine(dataDir, "towns.json")}");
        }
        Directory.Delete(work, true);
        return 0;
    }

    /// <summary>Median hands-off population per (town, census year), from 1 January of that year.</summary>
    private static Dictionary<(string, int), long> Medians(GameData data, int seeds)
    {
        var towns = data.Cities.Where(c => data.Towns?.OfCity[c.Index] != null).ToList();
        var years = data.Towns!.File.Towns.SelectMany(t => t.Census.Select(p => p.Year)).Distinct().OrderBy(y => y).ToList();
        int last = years.Max();
        var runs = new Dictionary<(string, int), long>[seeds];
        Parallel.For(0, seeds, k =>
        {
            var sim = new Simulation(data, (ulong)(2000 + k), withPlayer: false);
            var got = new Dictionary<(string, int), long>();
            for (int year = data.Economy.StartYear; year <= last; year++)
            {
                if (year > data.Economy.StartYear) for (int m = 0; m < GameClock.MonthsPerYear; m++) sim.StepMonth();
                if (!years.Contains(year)) continue;
                var snap = sim.Snapshot();
                foreach (var c in towns) got[(c.Id, year)] = snap.Cities.First(x => x.Id == c.Id).Population;
            }
            runs[k] = got;
        });
        var med = new Dictionary<(string, int), long>();
        foreach (var key in runs[0].Keys)
        {
            var v = runs.Select(r => r[key]).OrderBy(x => x).ToList();
            med[key] = v[v.Count / 2];
        }
        return med;
    }

    /// <summary>Prints census vs median by town and year; returns the worst absolute log gap.</summary>
    private static double Print(GameData data, Dictionary<(string, int), long> med)
    {
        double worst = 0;
        foreach (var t in data.Towns!.File.Towns)
        {
            var parts = new List<string>();
            foreach (var p in t.Census)
            {
                if (!med.TryGetValue((t.City, p.Year), out long got)) continue;
                double gap = (double)got / p.Population - 1;
                if (p.Year > data.Economy.StartYear) worst = Math.Max(worst, Math.Abs(Math.Log((double)got / p.Population)));
                parts.Add($"{p.Year}:{got / 1000}k({gap:+0%;-0%;0%})");
            }
            Console.WriteLine($"  {t.City,-11} {string.Join(" ", parts)}");
        }
        Console.WriteLine($"  worst gap {worst:P1}");
        return worst;
    }

    /// <summary>
    /// Stress test (ADR-026). Per town and seed, three players: hands-off; "boom" (each January: build the most
    /// labour-heavy works that fits on every free plot of the town, add a level to every works, pay 50% over the rate, give £50k to
    /// the town; cash topped up to £2m every month); "bust" (boom until 1840, then pull everything down and stop). Reports, per town, the lowest and highest
    /// population/census over the census years, and the largest one-year rise and fall.
    /// </summary>
    private static int Stress(GameData data, int seeds, string? only)
    {
        var towns = data.Towns!.File.Towns.Where(t => only is null || t.City == only).Select(t => t.City).ToList();
        var jobs = new List<(string Town, string Mode, int Seed)>();
        foreach (var t in towns) foreach (var m in new[] { "hands-off", "boom", "bust" }) for (int k = 0; k < seeds; k++) jobs.Add((t, m, k));
        var res = new (double Lo, double Hi, double Up, double Down, long P1911, long Max)[jobs.Count];
        Parallel.For(0, jobs.Count, j => res[j] = StressRun(data, jobs[j].Town, jobs[j].Mode, (ulong)(3000 + jobs[j].Seed)));
        Console.WriteLine("town        player     P/census lo..hi    worst 1-yr rise / fall   1911 pop (census)   peak");
        foreach (var t in towns)
            foreach (var m in new[] { "hands-off", "boom", "bust" })
            {
                var r = jobs.Select((x, i) => (x, i)).Where(z => z.x.Town == t && z.x.Mode == m).Select(z => res[z.i]).ToList();
                long census = data.Towns.OfCity[data.CityIndex(t)]!.Census.Last().Population;
                Console.WriteLine($"{t,-11} {m,-10} {r.Min(x => x.Lo),5:F2}..{r.Max(x => x.Hi),5:F2}       {r.Max(x => x.Up),6:P0} / {r.Max(x => x.Down),6:P0}      " +
                                  $"{r.Select(x => x.P1911).OrderBy(x => x).ElementAt(r.Count / 2) / 1000,6}k ({census / 1000}k)   {r.Max(x => x.Max) / 1000}k");
            }
        return 0;
    }

    private static (double, double, double, double, long, long) StressRun(GameData data, string town, string mode, ulong seed)
    {
        var sim = new Simulation(data, seed, "merchant");
        int c = data.CityIndex(town);
        var def = data.Towns!.OfCity[c]!;
        var f = sim.State.Firms.First(x => x.IsPlayer);
        double lo = 9, hi = 0, up = 0, down = 0;
        long prev = sim.State.Population[c], max = prev;
        var types = data.BuildingTypes.Select(bt => bt.Index).ToList();
        for (int year = data.Economy.StartYear; year < 1912; year++)
        {
            bool active = mode == "boom" || (mode == "bust" && year < 1840);
            if (active)
            {
                foreach (var b in sim.State.Buildings.Where(b => b.Firm == f.Index && b.City == c).ToList())
                    sim.Execute(new IRGuild.Sim.Commands.UpgradeBuildingCommand(sim.Tick, f.Id, b.Id));
                // The most labour-heavy works available now that fits each free plot.
                var ranked = types.Select(t => (t, l: data.Technology.Enabled ? IRGuild.Sim.Tech.Technology.BestNew(data, sim.State, t).LabourPerLevel : 0))
                                  .OrderByDescending(x => x.l).Select(x => x.t).ToList();
                for (int guard = 0; guard < 40; guard++)
                {
                    bool built = false;
                    foreach (int t in ranked)
                    {
                        var bt = data.BuildingTypes[t];
                        if (!IRGuild.Sim.Systems.FirmActions.CanBuildNow(data, sim.State, c, bt, f.Index)) continue;
                        if (IRGuild.Sim.Systems.FirmActions.Build(data, sim.State, f, c, t, out _) != null) { built = true; break; }
                    }
                    if (!built) break;
                }
                foreach (var b in sim.State.Buildings.Where(b => b.Firm == f.Index && b.City == c).ToList())
                    sim.Execute(new IRGuild.Sim.Commands.SetPayCommand(sim.Tick, f.Id, b.Id, data.Towns.File.MaxPayPremiumPercent));
                sim.Execute(new IRGuild.Sim.Commands.FundTownCommand(sim.Tick, f.Id, town, 48_000_000));
            }
            else if (mode == "bust" && year == 1840)
                foreach (var b in sim.State.Buildings.Where(b => b.Firm == f.Index).ToList())
                    sim.Execute(new IRGuild.Sim.Commands.DemolishBuildingCommand(sim.Tick, f.Id, b.Id));
            for (int m = 0; m < GameClock.MonthsPerYear; m++)
            {
                if (active && f.Cash < 1_920_000_000) f.Cash = 1_920_000_000; // an unlimited purse: the house never fails
                sim.StepMonth();
            }
            long p = sim.State.Population[c];
            max = Math.Max(max, p);
            up = Math.Max(up, (double)p / prev - 1);
            down = Math.Max(down, 1 - (double)p / prev);
            prev = p;
            if (Environment.GetEnvironmentVariable("TOWNS_DEBUG") == "1" && year % 10 == 0)
                Console.Error.WriteLine($"{mode} {year} pop {p} bankrupt {f.Bankrupt} cash {f.Cash / 960} works {sim.State.Buildings.Count(b => b.Firm == f.Index && b.City == c)} levels {sim.State.Buildings.Where(b => b.Firm == f.Index && b.City == c).Sum(b => b.Level)} worksPeople {sim.State.Towns.WorksPeople[c]} target {sim.State.Towns.Target[c]}");
            var cen = def.Census.FirstOrDefault(x => x.Year == year + 1);
            if (cen != null) { double r = (double)p / cen.Population; lo = Math.Min(lo, r); hi = Math.Max(hi, r); }
        }
        return (lo, hi, up, down, sim.State.Population[c], max);
    }

    /// <summary>
    /// ADR-028 checks in one town. (1) Complement: a "mills" house fills every free plot with the most labour-heavy works in 1800 and
    /// keeps them; "mills+health" does the same and also founds health institutions each January until health coverage is full.
    /// Reports median population in 1851/1881/1911 and works people. (2) Consumption: for each institution type, the "mills" house
    /// founds one in the first year it can (≥ 1800); payoff = PV at 5% a year of the house's extra operating profit against the
    /// plain "mills" run on the same seed; cost = capital + PV of upkeep. Acceptance: payoff / cost &lt; 30% (mostly consumption).
    /// </summary>
    private static int Civic(GameData data, int seeds, string town)
    {
        var civic = data.Civic ?? throw new InvalidOperationException("no institutions.json");
        int c = data.CityIndex(town);
        var modes = new List<string> { "mills", "mills+health" };
        for (int k = 0; k < civic.File.Types.Count; k++) modes.Add("found:" + civic.File.Types[k].Id);
        var jobs = new List<(string Mode, int Seed)>();
        foreach (var m in modes) for (int k = 0; k < seeds; k++) jobs.Add((m, k));
        var res = new CivicRun[jobs.Count];
        Parallel.For(0, jobs.Count, j => res[j] = CivicRunOne(data, c, jobs[j].Mode, (ulong)(5000 + jobs[j].Seed)));
        CivicRun[] Of(string m) => jobs.Select((x, i) => (x, i)).Where(z => z.x.Mode == m).OrderBy(z => z.x.Seed).Select(z => res[z.i]).ToArray();
        long Med(IEnumerable<long> xs) { var a = xs.OrderBy(x => x).ToArray(); return a[a.Length / 2]; }

        Console.WriteLine($"{town}: complement (median of {seeds} seeds)");
        Console.WriteLine("mode            1851      1881      1911   worksPeople1881  health1881");
        foreach (var m in new[] { "mills", "mills+health" })
        {
            var r = Of(m);
            Console.WriteLine($"{m,-13} {Med(r.Select(x => x.P1851)) / 1000,6}k   {Med(r.Select(x => x.P1881)) / 1000,6}k   {Med(r.Select(x => x.P1911)) / 1000,6}k   " +
                              $"{Med(r.Select(x => x.Works1881)),12}   {Med(r.Select(x => x.Health1881)),6}");
        }
        var bases = Of("mills");
        Console.WriteLine();
        Console.WriteLine("type                      founded  cost (PV)   payoff (PV)   payoff/cost");
        double worst = 0;
        for (int k = 0; k < civic.File.Types.Count; k++)
        {
            var r = Of("found:" + civic.File.Types[k].Id);
            if (r.All(x => x.Founded == 0)) { Console.WriteLine($"{civic.File.Types[k].Id,-25} never"); continue; }
            double payoff = 0, cost = 0;
            for (int i = 0; i < r.Length; i++)
            {
                int y0 = r[i].Founded;
                for (int y = y0; y < 1912; y++)
                {
                    double disc = Math.Pow(1.05, -(y - y0));
                    payoff += (r[i].Profit[y - 1770] - bases[i].Profit[y - 1770]) * disc;
                    cost += (y == y0 ? r[i].Capital : 0) + (double)civic.TypeUpkeep[k] * disc;
                }
            }
            double ratio = payoff / cost;
            worst = Math.Max(worst, ratio);
            Console.WriteLine($"{civic.File.Types[k].Id,-25} {r[0].Founded,6}   £{cost / r.Length / 960,9:N0}   £{payoff / r.Length / 960,10:N0}   {ratio,8:P0}");
        }
        Console.WriteLine($"worst payoff/cost {worst:P0} (acceptance: < 30%)");
        return 0;
    }

    private sealed record CivicRun(long P1851, long P1881, long P1911, long Works1881, long Health1881, int Founded, long Capital, double[] Profit);

    private static CivicRun CivicRunOne(GameData data, int c, string mode, ulong seed)
    {
        var civic = data.Civic!;
        var sim = new Simulation(data, seed, "merchant");
        var f = sim.State.Firms.First(x => x.IsPlayer);
        string town = data.Cities[c].Id;
        var types = data.BuildingTypes.Select(bt => bt.Index).ToList();
        var profit = new double[1912 - 1770];
        long p1851 = 0, p1881 = 0, w1881 = 0, h1881 = 0, capital = 0;
        int founded = 0;
        string? foundType = mode.StartsWith("found:") ? mode[6..] : null;
        int ft = foundType is null ? -1 : civic.TypeIndex(foundType);
        for (int year = data.Economy.StartYear; year < 1912; year++)
        {
            if (year == 1800)
            {
                var ranked = types.Select(t => (t, l: data.Technology.Enabled ? IRGuild.Sim.Tech.Technology.BestNew(data, sim.State, t).LabourPerLevel : 0))
                                  .OrderByDescending(x => x.l).Select(x => x.t).ToList();
                f.Cash = Math.Max(f.Cash, 1_920_000_000);
                for (int guard = 0; guard < 40; guard++)
                {
                    bool built = false;
                    foreach (int t in ranked)
                    {
                        if (!IRGuild.Sim.Systems.FirmActions.CanBuildNow(data, sim.State, c, data.BuildingTypes[t], f.Index)) continue;
                        if (IRGuild.Sim.Systems.FirmActions.Build(data, sim.State, f, c, t, out _) != null) { built = true; break; }
                    }
                    if (!built) break;
                }
            }
            if (mode == "mills+health" && year >= 1800)
            {
                f.Cash = Math.Max(f.Cash, 1_920_000_000);
                var health = sim.State.Towns.Coverage[c * IRGuild.Sim.Systems.Service.Count];
                for (int guard = 0; guard < 20 && health < IRGuild.Sim.Numerics.Fixed.FromDecimal(0.95m); guard++)
                {
                    int before = sim.State.Towns.Institutions.Count;
                    string pick = year >= 1810 ? "waterworks" : "infirmary";
                    sim.Execute(new IRGuild.Sim.Commands.FoundInstitutionCommand(sim.Tick, f.Id, town, pick, Name: $"H{year}-{guard}"));
                    if (sim.State.Towns.Institutions.Count == before) break;
                    // count the new capacity now so the loop stops in time
                    var cov = IRGuild.Sim.Systems.InstitutionSystem.Served(data, sim.State.Towns.Institutions[^1]);
                    health += IRGuild.Sim.Numerics.Fixed.Ratio(cov, Math.Max(1, sim.State.Population[c]));
                }
            }
            if (ft >= 0 && founded == 0 && year >= Math.Max(1800, civic.File.Types[ft].FromYear))
            {
                f.Cash = Math.Max(f.Cash, 1_920_000_000);
                int before = sim.State.Towns.Institutions.Count;
                sim.Execute(new IRGuild.Sim.Commands.FoundInstitutionCommand(sim.Tick, f.Id, town, foundType!));
                if (sim.State.Towns.Institutions.Count > before) { founded = year; capital = sim.State.Towns.Institutions[^1].Capital; }
            }
            double yp = 0;
            for (int m = 0; m < GameClock.MonthsPerYear; m++)
            {
                if (f.Cash < 960_000_000) f.Cash = 960_000_000; // never short of cash: profits compare like with like
                sim.StepMonth();
                yp += f.LastMonthProfit;
            }
            profit[year - 1770] = yp;
            if (year == 1850) p1851 = sim.State.Population[c];
            if (year == 1880) { p1881 = sim.State.Population[c]; w1881 = sim.State.Towns.WorksPeople[c]; h1881 = sim.State.Towns.HealthFactor[c].MulRound(1000); }
        }
        return new CivicRun(p1851, p1881, sim.State.Population[c], w1881, h1881, founded, capital, profit);
    }
}
