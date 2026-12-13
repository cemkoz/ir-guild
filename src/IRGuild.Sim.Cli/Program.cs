using System.Globalization;
using System.Text;
using IRGuild.Sim;
using IRGuild.Sim.Data;

// Headless runner for the IR Guild simulation.
//   irguild-sim run [--seed N] [--years N] [--data DIR] [--metrics FILE.csv] [--monthly-metrics FILE.csv] [--wages FILE.csv] [--credit FILE.csv] [--deposits FILE.csv] [--tech-metrics FILE.csv] [--lines FILE.csv] [--start merchant|gentry|none] [--quiet]
// Prints the final state hash on the last line as `hash=<sha256>` (CI compares these across OSes).

static int Usage()
{
    Console.Error.WriteLine("usage: irguild-sim run [--seed N] [--years N] [--data DIR] [--metrics FILE.csv] [--monthly-metrics FILE.csv] [--wages FILE.csv] [--credit FILE.csv] [--deposits FILE.csv] [--tech-metrics FILE.csv] [--lines FILE.csv] [--start merchant|gentry|none] [--quiet]");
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
string? wagesPath = null;
string? creditPath = null;
string? depositsPath = null;
string? techPath = null;
string? linesPath = null;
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
        case "--wages": wagesPath = Next(); break;
        case "--credit": creditPath = Next(); break;
        case "--deposits": depositsPath = Next(); break;
        case "--tech-metrics": techPath = Next(); break;
        case "--lines": linesPath = Next(); break;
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
var csv = metricsPath is null ? null : new StringBuilder("year,city,good,price_farthings,stock,produced_cumulative\n");
var monthly = monthlyPath is null ? null : new StringBuilder("month,city,good,price_farthings,stock\n");
var depositsCsv = depositsPath is null ? null : new StringBuilder("year,city,plot,mineral,name,size,reserves,remaining,proven,building\n");
var wagesCsv = wagesPath is null ? null : new StringBuilder("year,city,level_permille,historical_permille,adaptive_from\n");
var creditCsv = creditPath is null ? null : new StringBuilder("year,firm,bankrupt,debt_to_assets_permille,overdrawn,bills,mortgages,partner_capital,trade_credit_limit,banks_alive,banks_failed,panic_count,last_panic_year,bank_rate_permille\n");
var tech = techPath is null ? null : new StringBuilder("year,type,method,share_permille,output_share_permille,unit_cost_farthings,firm_levels\n");
void TechRows(WorldSnapshot snap, int year)
{
    foreach (var t in snap.Technologies ?? Array.Empty<TechnologySnapshot>())
        tech!.Append(CultureInfo.InvariantCulture,
            $"{year},{t.BuildingType},{t.Id},{t.SharePermille},{t.OutputSharePermille},{t.UnitCostPerBatch},{snap.Buildings.Where(b => b.Method == t.Id).Sum(b => b.Level)}\n");
}
if (tech != null) TechRows(sim.Snapshot(), data.Economy.StartYear - 1); // the 1770 mix, before its first diffusion step
var linesCsv = linesPath is null ? null : new StringBuilder("year,project,kind,stage,historical_year,opened_year,capital_farthings,subscribed_farthings,revenue_last_month_farthings,capital_now_farthings\n");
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
    // Year-end rows are labelled with the year just completed (the snapshot is taken on 1 January).
    if (depositsCsv != null)
        foreach (var c in snap.Cities)
            foreach (var p in c.Plots)
                if (p.Deposit is { } d)
                    depositsCsv.Append(CultureInfo.InvariantCulture, $"{snap.Year - 1},{c.Id},{p.Id},{d.Mineral},\"{d.Name}\",{d.Size},{d.Reserves},{d.Remaining},{(d.Proven ? 1 : 0)},{p.Building?.ToString(CultureInfo.InvariantCulture) ?? ""}\n");
    if (wagesCsv != null && snap.Wages is { } w)
        foreach (var t in w.Towns)
            wagesCsv.Append(CultureInfo.InvariantCulture, $"{snap.Year - 1},{t.City},{t.LevelPermille},{t.HistoricalPermille},{w.AdaptiveFromYear?.ToString(CultureInfo.InvariantCulture) ?? ""}\n");
    if (creditCsv != null && snap.Credit is { } cr)
    {
        int alive = cr.Banks.Count(b => !b.Failed), failed = cr.Banks.Count - alive;
        foreach (var fc in cr.Firms)
        {
            var f = snap.Firms.First(x => x.Id == fc.Firm);
            creditCsv.Append(CultureInfo.InvariantCulture, $"{snap.Year - 1},{fc.Firm},{(f.Bankrupt ? 1 : 0)},{fc.DebtToAssetsPermille},{fc.Overdrawn},{fc.Bills},{fc.Mortgages},{fc.PartnerCapital},{fc.TradeCreditLimit},{alive},{failed},{cr.Conditions.PanicCount},{cr.Conditions.LastPanicYear},{cr.Conditions.BankRatePermille}\n");
        }
    }
    if (csv != null)
        foreach (var c in snap.Cities)
            foreach (var m in c.Markets)
                csv.Append(CultureInfo.InvariantCulture, $"{snap.Year - 1},{c.Id},{m.Good},{m.PriceFarthings},{m.Stock},{m.Produced}\n");
    if (tech != null) TechRows(snap, snap.Year - 1);
    if (linesCsv != null)
        foreach (var l in snap.Lines ?? Array.Empty<IRGuild.Sim.Lines.LineSnapshot>())
            linesCsv.Append(CultureInfo.InvariantCulture, $"{snap.Year - 1},{l.Id},{l.Kind},{l.Stage},{l.HistoricalYear},{l.OpenedYear},{l.CapitalFarthings},{l.SubscribedFarthings},{l.RevenueLastMonthFarthings},{l.CapitalNowFarthings}\n");
}

if (csv != null) File.WriteAllText(metricsPath!, csv.ToString());
if (depositsCsv != null) File.WriteAllText(depositsPath!, depositsCsv.ToString());
if (wagesCsv != null) File.WriteAllText(wagesPath!, wagesCsv.ToString());
if (creditCsv != null) File.WriteAllText(creditPath!, creditCsv.ToString());
if (monthly != null) File.WriteAllText(monthlyPath!, monthly.ToString());
if (tech != null) File.WriteAllText(techPath!, tech.ToString());
if (linesCsv != null) File.WriteAllText(linesPath!, linesCsv.ToString());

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
