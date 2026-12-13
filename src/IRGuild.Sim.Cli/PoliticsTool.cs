using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using IRGuild.Sim;
using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.Politics;

/// <summary>
/// irguild-sim politics-calibrate [--seeds N] [--bread-runs N] [--passes N] [--write]   fit α_a so median passage = historical year
/// irguild-sim politics-report [--seeds N] [--years N]                                  passage years in full hands-off runs
/// </summary>
internal static class PoliticsTool
{
    public static int Run(string[] args, string dataDir)
    {
        int seeds = 200, breadRuns = 16, passes = 2, years = 144;
        bool write = false;
        for (int i = 1; i < args.Length; i++)
        {
            string Next() => args[++i];
            switch (args[i])
            {
                case "--seeds": seeds = int.Parse(Next(), CultureInfo.InvariantCulture); break;
                case "--bread-runs": breadRuns = int.Parse(Next(), CultureInfo.InvariantCulture); break;
                case "--passes": passes = int.Parse(Next(), CultureInfo.InvariantCulture); break;
                case "--years": years = int.Parse(Next(), CultureInfo.InvariantCulture); break;
                case "--write": write = true; break;
                default: Console.Error.WriteLine($"unknown option {args[i]}"); return 2;
            }
        }
        var data = GameData.LoadFromDirectory(dataDir);
        return args[0] == "politics-report" ? Report(data, seeds, years) : Calibrate(data, dataDir, seeds, breadRuns, passes, write);
    }

    private static int Report(GameData data, int seeds, int years)
    {
        var results = new int[seeds][];
        Parallel.For(0, seeds, k =>
        {
            var sim = new Simulation(data, (ulong)(1000 + k));
            sim.RunTicks((long)years * Simulation.TicksPerYear);
            results[k] = PoliticsCalibrator.PassYears(sim);
        });
        Print(data, results);
        return 0;
    }

    private static void Print(GameData data, int[][] results)
    {
        Console.WriteLine($"{"act",-26}{"hist",6}{"p25",6}{"med",6}{"p75",6}{"never",7}");
        var acts = data.Politics.Acts.OrderBy(a => a.Year).ToList();
        foreach (var a in acts)
        {
            var ys = results.Select(r => r[a.Index] == 0 ? 9999 : r[a.Index]).OrderBy(y => y).ToArray();
            int Q(int pct) => ys[(ys.Length - 1) * pct / 100];
            string F(int y) => y == 9999 ? "  -  " : y.ToString(CultureInfo.InvariantCulture);
            Console.WriteLine($"{a.Id,-26}{a.Year,6}{F(Q(25)),6}{F(Q(50)),6}{F(Q(75)),6}{ys.Count(y => y == 9999) * 100 / ys.Length,6}%");
        }
    }

    private static int Calibrate(GameData data, string dataDir, int seeds, int breadRuns, int passes, bool write)
    {
        int span = 144;
        Console.WriteLine($"recording bread series from {breadRuns} full runs…");
        var bread = new Fixed[breadRuns][];
        Parallel.For(0, breadRuns, k => bread[k] = PoliticsCalibrator.RecordBread(data, (ulong)(500 + k), span));
        var alphas = PoliticsCalibrator.CurrentAlphas(data);
        var acts = data.Politics.Acts.OrderBy(a => a.Year).ThenBy(a => a.Id, StringComparer.Ordinal).ToList();
        int end = data.Economy.StartYear + span - 1;

        // Share of seeds that have passed act a by the end of its historical year's session.
        decimal Share(int a, int byYear)
        {
            int hit = 0;
            object gate = new();
            Parallel.For(0, seeds, k =>
            {
                var ys = PoliticsCalibrator.PassYears(data, (ulong)(1000 + k), bread[k % breadRuns], alphas, byYear);
                if (ys[a] != 0 && ys[a] <= byYear) lock (gate) hit++;
            });
            return (decimal)hit / seeds;
        }

        for (int pass = 0; pass < passes; pass++)
            foreach (var a in acts)
            {
                // Median passage year = historical year ⇔ share passed by that year crosses ½. Share rises with α.
                Fixed lo = Fixed.FromInt(-16), hi = Fixed.FromInt(8);
                for (int it = 0; it < 16; it++)
                {
                    Fixed mid = Fixed.FromRaw((lo.Raw + hi.Raw) / 2);
                    alphas[a.Index] = mid;
                    if (Share(a.Index, a.Year) >= 0.5m) hi = mid; else lo = mid;
                }
                alphas[a.Index] = hi;
                Console.WriteLine($"pass {pass + 1}: {a.Id,-26} α = {Math.Round(hi.ToDecimal(), 3),8}");
            }

        var results = new int[seeds][];
        Parallel.For(0, seeds, k => results[k] = PoliticsCalibrator.PassYears(data, (ulong)(1000 + k), bread[k % breadRuns], alphas, end));
        Print(data, results);

        if (write)
        {
            string path = Path.Combine(dataDir, "politics.json");
            var root = JsonNode.Parse(File.ReadAllText(path))!;
            foreach (var node in root["acts"]!.AsArray())
            {
                var def = data.Politics.Acts[data.Politics.ActIndex(node!["id"]!.GetValue<string>())];
                node["alpha"] = Math.Round(alphas[def.Index].ToDecimal(), 3);
            }
            File.WriteAllText(path, root.ToJsonString(new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }) + "\n");
            Console.WriteLine($"wrote α to {path}");
        }
        return 0;
    }
}
