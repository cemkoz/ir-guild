using System.Globalization;
using IRGuild.Sim;
using IRGuild.Sim.Commands;
using IRGuild.Sim.Data;
using IRGuild.Sim.Dynasty;

/// <summary>
/// irguild-sim experience-report [--seeds N] [--years N] [--ai N] [--data dir]
/// ADR-036 probe. (1) Hands-off: when the AI houses first hold each top-tier (tier-3) works type, and how many top-tier works and hired
/// experts the busiest house holds by year. (2) A "rush steel" player bot (merchant start, £50k, tries a steelworks in Sheffield each month,
/// hiring a manager when one is on offer) and a "climb" bot (iron mines, then a blast furnace once the gate opens, then steelworks):
/// year of the first steelworks and steelworks held after 12 years. Doubles are fine here: analysis outside the sim.
/// </summary>
internal static class ExperienceTool
{
    public static int Run(string[] args, string dataDir)
    {
        int seeds = 8, years = 80;
        int? ai = 8;
        for (int i = 1; i < args.Length; i++)
        {
            string Next() => args[++i];
            switch (args[i])
            {
                case "--seeds": seeds = int.Parse(Next(), CultureInfo.InvariantCulture); break;
                case "--years": years = int.Parse(Next(), CultureInfo.InvariantCulture); break;
                case "--ai": ai = int.Parse(Next(), CultureInfo.InvariantCulture); break;
                case "--data": dataDir = Next(); break;
            }
        }
        var data = GameData.LoadFromDirectory(dataDir);
        var top = data.BuildingTypes.Where(b => b.Tier == 3).ToList();

        Console.WriteLine($"Hands-off, {seeds} seeds x {years} years, {ai} houses");
        var first = top.ToDictionary(t => t.Id, _ => new List<int>());
        var maxTop = new Dictionary<int, List<int>>();
        var experts = new Dictionary<int, List<int>>();
        int[] checkpoints = { 12, 30, 50, years };
        var results = Enumerable.Range(1, seeds).AsParallel().AsOrdered().Select(seed =>
        {
            var sim = new Simulation(data, (ulong)seed, "merchant", withPlayer: false, aiHouses: ai);
            var firstYear = top.ToDictionary(t => t.Id, _ => -1);
            var cp = new Dictionary<int, (int MaxTop, int Experts)>();
            for (int y = 1; y <= years; y++)
            {
                sim.RunTicks(Simulation.TicksPerYear);
                foreach (var t in top)
                    if (firstYear[t.Id] < 0 && sim.State.Buildings.Any(b => b.Type == t.Index && sim.State.Firms[b.Firm].IsAi)) firstYear[t.Id] = y;
                if (checkpoints.Contains(y))
                {
                    int mt = sim.State.Firms.Where(f => f.IsAi).Select(f => sim.State.Buildings.Count(b => b.Firm == f.Index && data.BuildingTypes[b.Type].Tier == 3)).DefaultIfEmpty(0).Max();
                    cp[y] = (mt, sim.State.Dynasty.Experts.Count);
                }
            }
            return (firstYear, cp);
        }).ToList();
        foreach (var (fy, cp) in results)
        {
            foreach (var kv in fy) first[kv.Key].Add(kv.Value);
            foreach (var kv in cp)
            {
                if (!maxTop.ContainsKey(kv.Key)) { maxTop[kv.Key] = new(); experts[kv.Key] = new(); }
                maxTop[kv.Key].Add(kv.Value.MaxTop);
                experts[kv.Key].Add(kv.Value.Experts);
            }
        }
        int y0 = data.Economy.StartYear;
        foreach (var t in top)
        {
            var built = first[t.Id].Where(x => x >= 0).OrderBy(x => x).ToList();
            Console.WriteLine($"  first {t.Id,-18} by a house in {built.Count}/{seeds} seeds; median year {(built.Count == 0 ? "-" : (y0 + built[built.Count / 2]).ToString(CultureInfo.InvariantCulture))}");
        }
        foreach (var y in checkpoints.Where(maxTop.ContainsKey))
            Console.WriteLine($"  year {y0 + y}: busiest house's top-tier works median {Median(maxTop[y])}, max {maxTop[y].Max()}; experts hired (all houses) median {Median(experts[y])}");

        Console.WriteLine($"Player bots, {seeds} seeds x 12 years (merchant start, £50,000)");
        foreach (var climb in new[] { false, true })
        {
            var r = Enumerable.Range(1, seeds).AsParallel().AsOrdered().Select(seed => Bot(data, (ulong)seed, ai, climb)).ToList();
            var firsts = r.Where(x => x.First >= 0).Select(x => x.First).OrderBy(x => x).ToList();
            Console.WriteLine($"  {(climb ? "climb" : "rush "),-6}: first steelworks in {firsts.Count}/{seeds} seeds, median year {(firsts.Count == 0 ? "-" : (y0 + firsts[firsts.Count / 2]).ToString(CultureInfo.InvariantCulture))} "
                + $"(earliest {(firsts.Count == 0 ? "-" : (y0 + firsts[0]).ToString(CultureInfo.InvariantCulture))}); steelworks held at 12 years median {Median(r.Select(x => x.Held).ToList())}, max {r.Max(x => x.Held)}; experts hired median {Median(r.Select(x => x.Experts).ToList())}");
        }
        return 0;
    }

    private static (int First, int Held, int Experts) Bot(GameData data, ulong seed, int? ai, bool climb)
    {
        var sim = new Simulation(data, seed, "merchant", aiHouses: ai);
        const string P = Simulation.PlayerFirmId;
        sim.State.Firms[0].Cash = 960L * 50_000;
        int steel = data.BuildingTypeIndex("steelworks"), furnace = data.BuildingTypeIndex("blast_furnace"), mine = data.BuildingTypeIndex("iron_mine");
        int iron = data.Dynasty!.IndustryIndex("iron");
        int first = -1, hires = 0;
        int Count(int type) => sim.State.Buildings.Count(b => b.Firm == 0 && b.Type == type);
        for (int m = 0; m < 12 * 12; m++)
        {
            if (climb)
            {
                if (Count(mine) < 2) { sim.Execute(new BuildCommand(sim.Tick, P, "birmingham", "iron_mine")); sim.Execute(new BuildCommand(sim.Tick, P, "newcastle", "iron_mine")); }
                if (Count(furnace) < 2) sim.Execute(new BuildCommand(sim.Tick, P, Count(furnace) == 0 ? "birmingham" : "newcastle", "blast_furnace"));
            }
            foreach (var town in new[] { "sheffield", "birmingham" })
            {
                if (!Experience.Check(data, sim.State, 0, steel).Ok && Experience.ExpertsOn(data, sim.State)
                    && Experience.Available(data, sim.State, data.CityIndex(town), iron, 3, 0) > 0)
                {
                    sim.Execute(new HireExpertCommand(sim.Tick, P, town, "iron", 3));
                    hires++;
                }
                sim.Execute(new BuildCommand(sim.Tick, P, town, "steelworks"));
            }
            if (first < 0 && Count(steel) > 0) first = m / 12;
            sim.RunTicks(Simulation.TicksPerMonth);
            sim.State.Firms[0].Cash = Math.Max(sim.State.Firms[0].Cash, 960L * 20_000); // keep money out of the question
        }
        return (first, Count(steel), hires);
    }

    private static double Median(List<int> xs)
    {
        if (xs.Count == 0) return 0;
        var s = xs.OrderBy(x => x).ToList();
        return s.Count % 2 == 1 ? s[s.Count / 2] : (s[s.Count / 2 - 1] + s[s.Count / 2]) / 2.0;
    }
}
