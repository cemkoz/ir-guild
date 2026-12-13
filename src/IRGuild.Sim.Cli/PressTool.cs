using System.Globalization;
using IRGuild.Sim;
using IRGuild.Sim.Data;

// Newspapers probe (ADR-030).
//   irguild-sim press-report [--seeds N] [--to YEAR]
// Hands-off runs with a passive merchant player. Prints median circulation of each paper at checkpoint years, its value in 1908,
// the passage years of the taxes-on-knowledge Acts, attacks on the player per decade, and a sample issue.
internal static class PressTool
{
    private static readonly int[] Years = { 1790, 1815, 1825, 1835, 1845, 1854, 1856, 1860, 1870, 1880, 1895, 1908 };
    private static readonly string[] Acts = { "stamp_duty_reduction", "advertisement_duty_repeal", "stamp_duty_repeal", "paper_duty_repeal" };

    public static int Run(string[] args, string dataDir)
    {
        int seeds = 8, to = 1909;
        for (int i = 1; i < args.Length; i++)
            switch (args[i])
            {
                case "--seeds": seeds = int.Parse(args[++i], CultureInfo.InvariantCulture); break;
                case "--to": to = int.Parse(args[++i], CultureInfo.InvariantCulture); break;
                case "--data": dataDir = args[++i]; break;
                default: Console.Error.WriteLine($"unknown option {args[i]}"); return 2;
            }
        var data = GameData.LoadFromDirectory(dataDir);
        if (data.Press is null) { Console.Error.WriteLine("no newspapers.json"); return 1; }
        int papers = data.Press.PaperCount;
        var circ = new List<long>[papers, Years.Length];
        for (int j = 0; j < papers; j++) for (int y = 0; y < Years.Length; y++) circ[j, y] = new();
        var value1908 = Enumerable.Range(0, papers).Select(_ => new List<long>()).ToArray();
        var passed = Acts.ToDictionary(a => a, _ => new List<int>());
        var attacks = new List<double>();
        var allAttacks = new List<double>();
        var pieces = new List<int>();
        string? sample = null;
        for (int seed = 1; seed <= seeds; seed++)
        {
            var sim = new Simulation(data, (ulong)seed);
            int start = data.Economy.StartYear;
            for (int year = start; year < to; year++)
            {
                for (int m = 0; m < 12; m++) sim.StepMonth();
                var snap = sim.Snapshot();
                int y = Array.IndexOf(Years, snap.Year - 1);
                // Snapshot at 1 January of year+1 reports the year just ended.
                for (int j = 0; j < papers; j++)
                {
                    var p = snap.Press!.Papers[j];
                    if (y >= 0) circ[j, y].Add(p.Circulation);
                    if (snap.Year - 1 == 1908) value1908[j].Add(p.Value / 960);
                }
                if (seed == 1 && snap.Year - 1 == 1840 && sample is null)
                {
                    var iss = snap.Press!.Papers[^1].Issues.Where(i => i.Items.Count > 0).LastOrDefault();
                    if (iss != null) sample = string.Join("\n", iss.Items.Select(it => $"  [{it.Section}] {it.Headline} — {it.Body}"));
                }
            }
            var fin = sim.Snapshot();
            foreach (var a in Acts)
            {
                var act = fin.Politics?.Acts.FirstOrDefault(x => x.Id == a);
                passed[a].Add(act is { PassedYear: > 0 } ? act.PassedYear : 9999);
            }
            int player = sim.State.Firms.FindIndex(f => f.IsPlayer);
            int n = player >= 0 ? sim.State.Press.AttacksOn[player] : 0;
            attacks.Add(n * 10.0 / (to - start));
            allAttacks.Add(sim.State.Press.AttacksOn.Sum() * 10.0 / (to - start));
            pieces.Add(sim.State.Press.Papers.Sum(p => p.Issues.Sum(i => i.Items.Count(it => it.Paid))));
            Console.Error.Write('.');
        }
        Console.Error.WriteLine();
        static long Med(List<long> x) { if (x.Count == 0) return 0; var o = x.OrderBy(v => v).ToList(); return o[o.Count / 2]; }
        Console.WriteLine($"median circulation ({seeds} seeds):");
        Console.WriteLine("year   " + string.Join("  ", Enumerable.Range(0, papers).Select(j => data.Press.File.Papers[j].Id.PadLeft(20))));
        for (int y = 0; y < Years.Length; y++)
            Console.WriteLine($"{Years[y]}   " + string.Join("  ", Enumerable.Range(0, papers).Select(j => Med(circ[j, y]).ToString("N0", CultureInfo.InvariantCulture).PadLeft(20))));
        Console.WriteLine("value 1908 (£): " + string.Join(", ", Enumerable.Range(0, papers).Select(j => $"{data.Press.File.Papers[j].Id} {Med(value1908[j]):N0}")));
        foreach (var a in Acts) Console.WriteLine($"{a}: median {Med(passed[a].Select(v => (long)v).ToList())}  ({string.Join(" ", passed[a].OrderBy(v => v))})");
        Console.WriteLine($"attacks on the passive player per decade: mean {attacks.Average():F2}, max {attacks.Max():F2}");
        Console.WriteLine($"AI attacks on any house per decade: mean {allAttacks.Average():F2}; paid pieces in the last 12 issues at the end: mean {pieces.Average():F1}");
        if (sample != null) Console.WriteLine("sample issue (seed 1, end of 1840):\n" + sample);
        return 0;
    }
}
