using System.Globalization;
using System.Text;
using IRGuild.Sim;
using IRGuild.Sim.Data;

// Headless runner for the IR Guild simulation.
//   irguild-sim run [--seed N] [--years N] [--data DIR] [--metrics FILE.csv] [--monthly-metrics FILE.csv] [--tech-metrics FILE.csv] [--start merchant|gentry|none] [--quiet]
// Prints the final state hash on the last line as `hash=<sha256>` (CI compares these across OSes).

static int Usage()
{
    Console.Error.WriteLine("usage: irguild-sim run [--seed N] [--years N] [--data DIR] [--metrics FILE.csv] [--monthly-metrics FILE.csv] [--tech-metrics FILE.csv] [--start merchant|gentry|none] [--quiet]");
    return 2;
}

static string FindDataDir()
{
    var dir = new DirectoryInfo(AppContext.BaseDirectory);
    while (dir != null)
    {
        var candidate = Path.Combine(dir.FullName, "data", "game");
        if (Directory.Exists(candidate)) return candidate;
        dir = dir.Parent;
    }
    var cwd = Path.Combine(Directory.GetCurrentDirectory(), "data", "game");
    return cwd;
}

if (args.Length > 0 && args[0] is "politics-calibrate" or "politics-report") return PoliticsTool.Run(args, FindDataDir());
if (args.Length > 0 && args[0] == "dynasty-report") return DynastyTool.Run(args, FindDataDir());
if (args.Length == 0 || args[0] != "run") return Usage();

ulong seed = 42;
int years = 100;
string? dataDir = null;
string? metricsPath = null;
string? monthlyPath = null;
string? techPath = null;
bool quiet = false;
string start = "merchant";
for (int i = 1; i < args.Length; i++)
{
    string Next() => i + 1 < args.Length ? args[++i] : throw new ArgumentException($"{args[i]} needs a value");
    switch (args[i])
    {
        case "--seed": seed = ulong.Parse(Next(), CultureInfo.InvariantCulture); break;
        case "--years": years = int.Parse(Next(), CultureInfo.InvariantCulture); break;
        case "--data": dataDir = Next(); break;
        case "--metrics": metricsPath = Next(); break;
        case "--monthly-metrics": monthlyPath = Next(); break;
        case "--tech-metrics": techPath = Next(); break;
        case "--quiet": quiet = true; break;
        case "--start": start = Next(); break;
        default: return Usage();
    }
}

GameData data;
try { data = GameData.LoadFromDirectory(dataDir ?? FindDataDir()); }
catch (GameDataException e) { Console.Error.WriteLine($"data error: {e.Message}"); return 3; }

// The headless player is passive (no commands); "none" runs AI firms only.
var sim = start == "none" ? new Simulation(data, seed, withPlayer: false) : new Simulation(data, seed, start);
var csv = metricsPath is null ? null : new StringBuilder("year,city,good,price_farthings,stock\n");
var monthly = monthlyPath is null ? null : new StringBuilder("month,city,good,price_farthings,stock\n");
var tech = techPath is null ? null : new StringBuilder("year,type,method,share_permille,output_share_permille,unit_cost_farthings,firm_levels\n");
void TechRows(WorldSnapshot snap, int year)
{
    foreach (var t in snap.Technologies ?? Array.Empty<TechnologySnapshot>())
        tech!.Append(CultureInfo.InvariantCulture,
            $"{year},{t.BuildingType},{t.Id},{t.SharePermille},{t.OutputSharePermille},{t.UnitCostPerBatch},{snap.Buildings.Where(b => b.Method == t.Id).Sum(b => b.Level)}\n");
}
if (tech != null) TechRows(sim.Snapshot(), data.Economy.StartYear - 1); // the 1770 mix, before its first diffusion step
var wall = System.Diagnostics.Stopwatch.StartNew();

for (int y = 0; y < years; y++)
{
    for (int m = 0; m < GameClock.MonthsPerYear; m++)
    {
        sim.StepMonth();
        if (monthly is null) continue;
        var ms = sim.Snapshot();
        foreach (var c in ms.Cities)
            foreach (var mk in c.Markets.Where(mk => mk.HasMarket))
                monthly.Append(CultureInfo.InvariantCulture, $"{y * 12 + m},{c.Id},{mk.Good},{mk.PriceFarthings},{mk.Stock}\n");
    }
    var snap = sim.Snapshot();
    if (csv != null)
        foreach (var c in snap.Cities)
            foreach (var m in c.Markets)
                csv.Append(CultureInfo.InvariantCulture, $"{snap.Year - 1},{c.Id},{m.Good},{m.PriceFarthings},{m.Stock}\n");
    if (tech != null) TechRows(snap, snap.Year - 1);
}

if (csv != null) File.WriteAllText(metricsPath!, csv.ToString());
if (monthly != null) File.WriteAllText(monthlyPath!, monthly.ToString());
if (tech != null) File.WriteAllText(techPath!, tech.ToString());

var final = sim.Snapshot();
if (!quiet)
{
    Console.WriteLine($"Ran {years} years (seed {seed}) in {wall.ElapsedMilliseconds} ms. Now: {final.Year}-{final.Month + 1:00}.");
    Console.WriteLine($"price clamp hits: {final.PriceClampHits}, unmet demand units: {final.UnmetDemandUnits}, shipments in transit: {final.ShipmentsInTransit}");
    var goods = data.Goods.Select(g => g.Id).ToList();
    Console.WriteLine("price index (current / reference), by city:");
    Console.WriteLine($"{"",-12}" + string.Concat(goods.Select(g => $"{g,13}")));
    foreach (var c in final.Cities)
    {
        var row = new StringBuilder($"{c.Id,-12}");
        foreach (var m in c.Markets)
        {
            var g = data.Goods[data.GoodIndex(m.Good)];
            bool active = data.Cities[data.CityIndex(c.Id)].HasMarket[g.Index];
            row.Append(active ? $"{(decimal)m.PriceFarthings / g.BasePriceFarthings,13:0.00}" : $"{"-",13}");
        }
        Console.WriteLine(row);
    }
    Console.WriteLine("firms:");
    foreach (var f in final.Firms)
    {
        int nb = final.Buildings.Count(b => b.Firm == f.Id);
        var kinds = string.Join(", ", final.Buildings.Where(b => b.Firm == f.Id).GroupBy(b => $"{b.Type}@{b.City}").Select(g => $"{g.Key}×{g.Count()}"));
        Console.WriteLine($"  {f.Name,-20} {(f.Bankrupt ? "BANKRUPT" : ""),-8} net worth {Money.Format(f.NetWorth),-14} cash {Money.Format(f.Cash),-14} {nb} buildings: {kinds}");
    }
}
Console.WriteLine($"hash={sim.StateHash()}");
return 0;
