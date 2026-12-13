using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using IRGuild.Sim;
using IRGuild.Sim.Data;

// Town growth calibration (ADR-026).
//   irguild-sim towns-report    [--seeds N]
//   irguild-sim towns-calibrate [--seeds N] [--passes N] [--write]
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
                default: Console.Error.WriteLine($"unknown option {args[i]}"); return 2;
            }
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
}
