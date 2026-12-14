using System.Globalization;
using IRGuild.Playtest.Policies;
using IRGuild.Playtest.Runner;
using IRGuild.Sim.Data;

// irguild-playtest batch [--modes solo,league,pairs] [--agents a,b,...|all] [--seeds N | --seed-from A --seed-to B] [--years N]
//                        [--start merchant|gentry] [--out DIR] [--data DIR] [--jobs N]
// irguild-playtest list   (agent specs)
static int Usage()
{
    Console.Error.WriteLine("usage: irguild-playtest batch [--modes solo,league,pairs] [--agents LIST|all] [--seeds N] [--seed-from A] [--years N] [--start ID] [--out DIR] [--data DIR] [--jobs N]");
    Console.Error.WriteLine("       irguild-playtest list");
    return 2;
}

static string FindDataDir()
{
    if (Environment.GetEnvironmentVariable("IRGUILD_DATA") is { Length: > 0 } env) return env; // calibration scans
    for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
    {
        var c = Path.Combine(dir.FullName, "data", "game");
        if (Directory.Exists(c)) return c;
    }
    return Path.Combine(Directory.GetCurrentDirectory(), "data", "game");
}

var standard = new List<string> { GameRunner.Baseline, "passive", "exploit_split_pump" };
standard.AddRange(Persona.Presets.Select(p => $"{p.Name}:utility"));
standard.Add("balanced:random");
standard.Add("balanced:rollout");

if (args.Length == 0) return Usage();
if (args[0] == "list") { standard.ForEach(Console.WriteLine); return 0; }
if (args[0] == "trace")
{
    // irguild-playtest trace <agent> [seed] [years] [start]
    var d = GameData.LoadFromDirectory(FindDataDir());
    Trace.Run(d, args.Length > 2 ? ulong.Parse(args[2], CultureInfo.InvariantCulture) : 1, args.Length > 3 ? int.Parse(args[3], CultureInfo.InvariantCulture) : 10,
        args[1], args.Length > 4 ? args[4] : "merchant", Console.Out);
    return 0;
}
if (args[0] == "league-trace")
{
    // irguild-playtest league-trace <seed> <years> <seat> <fromYear> <toYear>: the standard league, one seat's events and monthly books
    var d = GameData.LoadFromDirectory(FindDataDir());
    int seat = int.Parse(args[3], CultureInfo.InvariantCulture), y0 = int.Parse(args[4], CultureInfo.InvariantCulture), y1 = int.Parse(args[5], CultureInfo.InvariantCulture);
    GameRunner.Run(d, ulong.Parse(args[1], CultureInfo.InvariantCulture), int.Parse(args[2], CultureInfo.InvariantCulture), standard, "league", "merchant",
        (sim, s, ids) =>
        {
            if (s.Year < y0 || s.Year > y1) return;
            var f = s.Firms.First(f => f.Id == ids[seat]);
            Console.WriteLine($"{s.Year}-{s.Month:00} cash £{f.Cash / 960.0:F0} NW £{f.NetWorth / 960.0:F0} profit £{f.LastMonthProfit / 960.0:F0} works {s.Buildings.Count(b => b.Firm == f.Id)} routes {s.Routes.Count(r => r.Firm == f.Id)}");
            foreach (var e in s.Events.Where(e => e.Tick >= sim.Tick - IRGuild.Sim.Simulation.TicksPerMonth && e.Firm == f.Id)) Console.WriteLine($"   {e.Message}");
        });
    return 0;
}
if (args[0] == "cashflow")
{
    // irguild-playtest cashflow <agent> <seed> <years>: yearly cash change of seat 0 decomposed by account, plus unexplained residual
    var d = GameData.LoadFromDirectory(FindDataDir());
    long last = -1; var acc = new long[9]; int yr = 0;
    GameRunner.Run(d, ulong.Parse(args[2], CultureInfo.InvariantCulture), int.Parse(args[3], CultureInfo.InvariantCulture), args[1] == "league" ? standard : new List<string> { args[1] }, "solo", "merchant",
        (sim, s, ids) =>
        {
            var f = s.Firms.First(f => f.Id == ids[0]);
            if (last < 0) { last = f.Cash; yr = s.Year; return; }
            long[] v = { f.Sales, -f.Purchases, -f.Wages, -f.ProductionCosts, -f.Carriage, -f.Investment, -f.MarketFees, -f.Interest, -f.Insurance };
            for (int k = 0; k < v.Length; k++) acc[k] += v[k];
            if (s.Month == 0)
            {
                long dc = f.Cash - last, expl = acc.Sum();
                Console.WriteLine($"{yr}: dCash {dc / 960.0,9:F0} sales {acc[0] / 960.0:F0} purch {acc[1] / 960.0:F0} wages {acc[2] / 960.0:F0} prod {acc[3] / 960.0:F0} carr {acc[4] / 960.0:F0} invest {acc[5] / 960.0:F0} fees {acc[6] / 960.0:F0} interest {acc[7] / 960.0:F0} insur {acc[8] / 960.0:F0} | unexplained {(dc - expl) / 960.0:F0}");
                foreach (var e in s.Events.Where(e => e.Tick >= sim.Tick - IRGuild.Sim.Simulation.TicksPerYear && e.Firm == f.Id && (e.Message.Contains('£')))) Console.WriteLine($"      {e.Message}");
                last = f.Cash; Array.Clear(acc); yr = s.Year;
            }
        });
    return 0;
}
if (args[0] == "booms")
{
    // irguild-playtest booms <seed> <years> [league]: boom/slump dispatches and sector entry pressure (ADR-021), hands-off or league
    var d = GameData.LoadFromDirectory(FindDataDir());
    var specs = args.Length > 3 && args[3] == "league" ? standard : new List<string> { GameRunner.Baseline };
    GameRunner.Run(d, ulong.Parse(args[1], CultureInfo.InvariantCulture), int.Parse(args[2], CultureInfo.InvariantCulture), specs, "booms", "merchant",
        (sim, s, ids) =>
        {
            foreach (var e in s.Events.Where(e => e.Tick >= sim.Tick - IRGuild.Sim.Simulation.TicksPerMonth && e.Firm is null && (e.Message.Contains(" boom ") || e.Message.Contains("slump"))))
                Console.WriteLine($"{s.Year}-{s.Month:00} {e.Message}");
            if (s.Month == 0 && s.Year % 20 == 0 && s.Booms is { } b)
                foreach (var x in b.Where(x => x.RunMonths != 0 || x.CapacityPermille != 1000).OrderByDescending(x => x.ExcessReturnPermille).Take(8))
                    Console.WriteLine($"   {s.Year} {x.City}/{x.Good} excess {x.ExcessReturnPermille / 10.0:F1}% run {x.RunMonths} hazard {x.HazardPermillePerYear} cap {x.CapacityPermille}");
        });
    return 0;
}
if (args[0] == "economics")
{
    // irguild-playtest economics [seeds] > econ.csv
    Economics.Run(GameData.LoadFromDirectory(FindDataDir()), args.Length > 1 ? int.Parse(args[1], CultureInfo.InvariantCulture) : 20,
        new[] { 0, 10, 25, 40 }, Console.Out);
    return 0;
}
if (args[0] == "impact")
{
    // irguild-playtest impact [seeds] [plans per point] > impact.csv
    ImpactProbe.Run(GameData.LoadFromDirectory(FindDataDir()), args.Length > 1 ? int.Parse(args[1], CultureInfo.InvariantCulture) : 10,
        new[] { 2, 10, 25 }, args.Length > 2 ? int.Parse(args[2], CultureInfo.InvariantCulture) : 12, Console.Out);
    return 0;
}
if (args[0] == "gaps")
{
    // irguild-playtest gaps [seeds] [years] [outDir] [traderSpec]: lineups none, 1 trader, 3 traders
    int gs = args.Length > 1 ? int.Parse(args[1], CultureInfo.InvariantCulture) : 10;
    int gy = args.Length > 2 ? int.Parse(args[2], CultureInfo.InvariantCulture) : 80;
    string od = args.Length > 3 ? args[3] : "playtest/out/gaps";
    string ts = args.Length > 4 ? args[4] : "arbitrageur:utility";
    GapProbe.Run(GameData.LoadFromDirectory(FindDataDir()), gs, gy,
        new[] { Array.Empty<string>(), new[] { ts }, new[] { ts, ts, ts } }, od, Environment.ProcessorCount);
    Console.WriteLine($"gaps → {od}");
    return 0;
}
if (args[0] == "sectors")
{
    // irguild-playtest sectors [seeds] [years] [outDir] : hands-off vs bot league, profit rate per building type per year
    int ss = args.Length > 1 ? int.Parse(args[1], CultureInfo.InvariantCulture) : 10;
    int sy = args.Length > 2 ? int.Parse(args[2], CultureInfo.InvariantCulture) : 60;
    string od = args.Length > 3 ? args[3] : "playtest/out/sectors";
    var lg = "leverager:utility,greedy:utility,cautious:utility,industrialist:utility,integrator:utility,balanced:utility".Split(',');
    SectorProbe.Run(GameData.LoadFromDirectory(FindDataDir()), ss, sy,
        new[] { ("handsoff", Array.Empty<string>()), ("league", lg) }, od, Environment.ProcessorCount);
    Console.WriteLine($"sectors → {od}");
    return 0;
}
if (args[0] == "contention")
{
    // irguild-playtest contention [seeds] [years] [outDir] [agents,comma,separated]
    int cs = args.Length > 1 ? int.Parse(args[1], CultureInfo.InvariantCulture) : 12;
    int cy = args.Length > 2 ? int.Parse(args[2], CultureInfo.InvariantCulture) : 30;
    string od = args.Length > 3 ? args[3] : "playtest/out/contention";
    var ag = (args.Length > 4 ? args[4] : "passive,leverager:utility,greedy:utility,cautious:utility,trader:utility,industrialist:utility,integrator:utility,balanced:utility,balanced:random").Split(',');
    Contention.Run(GameData.LoadFromDirectory(FindDataDir()), cs, cy, ag, od, Environment.ProcessorCount);
    Console.WriteLine($"contention → {od}");
    return 0;
}
if (args[0] == "houses")
{
    // irguild-playtest houses [seeds] [years] [outDir] [aiHouses|default] [difficulty|default] : AI houses in a hands-off world and against a bot league
    int hs = args.Length > 1 ? int.Parse(args[1], CultureInfo.InvariantCulture) : 8;
    int hy = args.Length > 2 ? int.Parse(args[2], CultureInfo.InvariantCulture) : 100;
    string od = args.Length > 3 ? args[3] : "playtest/out/houses";
    int? n = args.Length > 4 && args[4] != "default" ? int.Parse(args[4], CultureInfo.InvariantCulture) : null;
    string? diff = args.Length > 5 && args[5] != "default" ? args[5] : null;
    var lg = "leverager:utility,greedy:utility,cautious:utility,industrialist:utility,integrator:utility,balanced:utility".Split(',');
    // "balanced" and "cautious": one player-like bot in the player's seat against the houses (the difficulty yardstick).
    // Optional 7th argument: comma list of lineups to run (default all).
    var lineups = new[] { ("handsoff", Array.Empty<string>()), ("balanced", new[] { "balanced:utility" }), ("cautious", new[] { "cautious:utility" }), ("novice", new[] { "balanced:random" }), ("league", lg) };
    if (args.Length > 6) lineups = lineups.Where(l => args[6].Split(',').Contains(l.Item1)).ToArray();
    HouseProbe.Run(GameData.LoadFromDirectory(FindDataDir()), hs, hy, lineups, n, od, Environment.ProcessorCount, Console.Out, diff);
    Console.WriteLine($"houses → {od}");
    return 0;
}
if (args[0] != "batch") return Usage();

string agentsArg = "all", start = "merchant", outDir = "playtest/out", dataDir = FindDataDir(), modes = "solo";
int seeds = 50, years = 50, jobs = Environment.ProcessorCount;
ulong seedFrom = 1;
for (int i = 1; i < args.Length; i++)
{
    string Next() => i + 1 < args.Length ? args[++i] : throw new ArgumentException($"{args[i]} needs a value");
    switch (args[i])
    {
        case "--agents": agentsArg = Next(); break;
        case "--seeds": seeds = int.Parse(Next(), CultureInfo.InvariantCulture); break;
        case "--seed-from": seedFrom = ulong.Parse(Next(), CultureInfo.InvariantCulture); break;
        case "--years": years = int.Parse(Next(), CultureInfo.InvariantCulture); break;
        case "--start": start = Next(); break;
        case "--out": outDir = Next(); break;
        case "--data": dataDir = Next(); break;
        case "--jobs": jobs = int.Parse(Next(), CultureInfo.InvariantCulture); break;
        case "--modes": modes = Next(); break;
        default: return Usage();
    }
}

var data = GameData.LoadFromDirectory(dataDir);
var agents = agentsArg == "all" ? standard : agentsArg.Split(',').ToList();
var seedList = Enumerable.Range(0, seeds).Select(k => seedFrom + (ulong)k).ToList();
var wall = System.Diagnostics.Stopwatch.StartNew();
var scenarios = new List<Lineup>();
foreach (var m in modes.Split(','))
    switch (m)
    {
        case "solo": scenarios.AddRange(Batch.Solo(agents)); break;
        case "league": scenarios.Add(Batch.League(agents)); break;
        case "pairs": scenarios.AddRange(Batch.Pairs(agents)); break;
        default: return Usage();
    }
var results = Batch.Run(data, scenarios, seedList, years, start, jobs, Console.Error.WriteLine);
Batch.Write(outDir, results);
Console.WriteLine($"{results.Count} worlds ({scenarios.Count} lineups × {seeds} seeds × {years} years, start={start}) in {wall.Elapsed.TotalSeconds:F1}s → {outDir}");
foreach (var g in results.SelectMany(r => r.Seats.Select(s => (r.Scenario, s, r.Years))).GroupBy(t => (t.Scenario, t.s.Agent)))
{
    var c = g.Select(t => t.s.Cagr(t.Years)).OrderBy(v => v).ToList();
    Console.WriteLine($"{g.Key.Scenario,-7} {g.Key.Agent,-22} median CAGR {c[c.Count / 2],7:P1}  bankrupt {g.Count(t => t.s.Bankrupt),3}/{g.Count()}  rejections/run {g.Average(t => t.s.Rejections),6:F1}");
}
return 0;
