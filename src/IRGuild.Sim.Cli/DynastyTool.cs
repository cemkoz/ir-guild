using System.Globalization;
using IRGuild.Sim;
using IRGuild.Sim.Data;
using IRGuild.Sim.Dynasty;

/// <summary>
/// irguild-sim dynasty-report [--seeds N] [--years N] [--start merchant|gentry|none] [--ai N] [--force-trait id]... [--brief]
/// Simulated dynasty moments against the T8/T11 targets in data/history (moment_elite_marriage_sorting,
/// uk_demography_by_class_1750_1911, uk_marriage_settlements_1770_1880, uk_peerage_size_and_creations_1780_1914).
/// Doubles are fine here: this is analysis outside the sim.
/// </summary>
internal static class DynastyTool
{
    private sealed record Wedding(int Year, int Bride, int Groom, SocialClass BrideClass, SocialClass GroomClass, int BrideTitle, int GroomTitle,
        int BrideAge, int GroomAge, bool BrideFirst, bool GroomFirst, long Portion);

    private sealed record Honour(int Year, int Title, SocialClass Class, bool Firm);

    private sealed class RunLog
    {
        public List<Wedding> Weddings = new();
        public List<Honour> Honours = new();
        public List<Person> People = new();
        public List<(int Year, SocialClass Class, double Sigma, long Land, int Title, bool Firm)> Fams = new();
        public int StartYear, EndYear;
        public List<(int Year, bool Player, long Cash, long NetWorth, bool Bankrupt)> Firms = new();
        public List<(int Year, SocialClass Class, long Drawings, long Wealth)> Draws = new();
        public List<(int Year, double[] NetWorth, int Bankrupt, double Vintage, int Gambles)> Ai = new();
    }

    public static int Run(string[] args, string dataDir)
    {
        int seeds = 16, years = 100;
        string start = "merchant";
        int? ai = null;
        bool brief = false;
        var forced = new List<string>();
        for (int i = 1; i < args.Length; i++)
        {
            string Next() => args[++i];
            switch (args[i])
            {
                case "--seeds": seeds = int.Parse(Next(), CultureInfo.InvariantCulture); break;
                case "--years": years = int.Parse(Next(), CultureInfo.InvariantCulture); break;
                case "--start": start = Next(); break;
                case "--ai": ai = int.Parse(Next(), CultureInfo.InvariantCulture); break;
                case "--force-trait": forced.Add(Next()); break;
                case "--brief": brief = true; break;
                default: Console.Error.WriteLine($"unknown option {args[i]}"); return 2;
            }
        }
        var data = GameData.LoadFromDirectory(dataDir);
        if (data.Dynasty is null) { Console.Error.WriteLine("no dynasty.json"); return 2; }
        // Probe: every member of every firm house carries these traits (player included; read the AI lines).
        if (forced.Count > 0) { data.Dynasty.ForceTraits(forced); Console.WriteLine($"FORCED TRAITS on firm houses: {string.Join(", ", forced)}"); }
        if (!brief) LifeTable(data);
        var runs = new RunLog[seeds];
        Parallel.For(0, seeds, k => runs[k] = Simulate(data, (ulong)(500 + k), years, start, ai));
        if (!brief) Report(data, runs);
        AiReport(runs);
        return 0;
    }

    /// <summary>Period life expectancy at birth implied by the mortality bands and trend (no simulation).</summary>
    private static void LifeTable(GameData data)
    {
        var demo = data.Dynasty!.File.Demography;
        Console.WriteLine("life table (period e0, IMR) from dynasty.json  | target: peerage male e0 37 (cohort 1750-99), 50 (1850-74); IMR 150");
        foreach (int y in new[] { 1770, 1800, 1830, 1850, 1870, 1900, 1914 })
        {
            double trend = (double)DynastyData.AtYear(demo.MortalityTrend, y, IRGuild.Sim.Numerics.Fixed.One).ToDecimal();
            double alive = 1, e0 = 0;
            for (int age = 0; age < 110; age++)
            {
                double q = 1;
                foreach (var m in demo.Mortality) if (age < m.ToAge) { q = (double)m.Rate; break; }
                q = Math.Min(1, q * trend);
                e0 += alive * (1 - q / 2);
                alive *= 1 - q;
            }
            double q0 = 1;
            foreach (var m in demo.Mortality) if (0 < m.ToAge) { q0 = (double)m.Rate * trend; break; }
            Console.WriteLine($"  {y}: e0 {e0,5:0.0}  IMR {q0 * 1000,4:0}");
        }
        Console.WriteLine();
    }

    private static RunLog Simulate(GameData data, ulong seed, int years, string start, int? ai)
    {
        var sim = ai is int n ? new Simulation(data, seed, start, aiHouses: n) : new Simulation(data, seed, start);
        var st = sim.State.Dynasty;
        var r = new RunLog { StartYear = sim.State.Year(data) };
        var everMarried = new HashSet<int>();
        foreach (var p in st.People) if (p.Spouse >= 0) everMarried.Add(p.Id);
        var titles = st.Families.Select(f => f.Title).ToList();
        int lastScan = r.StartYear - 1;
        for (int y = 0; y < years; y++)
        {
            sim.RunTicks(Simulation.TicksPerYear);
            int year = sim.State.Year(data);
            foreach (var p in st.People)
            {
                if (p.Male || p.MarriedYear <= lastScan || p.Spouse < 0) continue;
                var g = st.People[p.Spouse];
                var bf = st.Families[p.BirthFamily];
                var gf = st.Families[g.BirthFamily];
                r.Weddings.Add(new Wedding(p.MarriedYear, p.Id, g.Id, bf.Class, gf.Class, bf.Title, gf.Title, p.MarriedYear - p.BirthYear,
                    p.MarriedYear - g.BirthYear, !everMarried.Contains(p.Id), !everMarried.Contains(g.Id), p.Jointure * 10));
                everMarried.Add(p.Id);
                everMarried.Add(g.Id);
            }
            for (int f = 0; f < st.Families.Count; f++)
            {
                if (f >= titles.Count) titles.Add(st.Families[f].Title);
                else if (st.Families[f].Title > titles[f]) r.Honours.Add(new Honour(year, st.Families[f].Title, st.Families[f].Class, st.Families[f].Firm >= 0));
                titles[f] = st.Families[f].Title;
            }
            if (year is 1771 or 1800 or 1830 or 1870 or 1910)
            {
                foreach (var f in sim.Snapshot().Firms) r.Firms.Add((year, f.IsPlayer, f.Cash, f.NetWorth, f.Bankrupt));
                foreach (var f in st.Families) if (!f.Extinct) r.Draws.Add((year, f.Class, DynastySystem.DrawingsPerYear(data, sim.State, f), DynastySystem.WealthOf(data, sim.State, f)));
            }
            if (year % 20 == 10)
            {
                var snap = sim.Snapshot();
                var houses = snap.Firms.Where(f => f.IsAi).ToList();
                var ws = houses.Select(f => f.Bankrupt ? 0.0 : Math.Max(0, f.NetWorth / 960.0)).ToList();
                var aiWorks = sim.State.Buildings.Where(b => sim.State.Firms[b.Firm].IsAi).ToList();
                double vintage = aiWorks.Count == 0 ? double.NaN : aiWorks.Average(b => (double)data.Technology.Methods[b.Method].FromYear);
                int gambles = st.Families.Count(f => f.Firm >= 0 && sim.State.Firms[f.Firm].IsAi && f.GamblingLastYear != 0);
                r.Ai.Add((year, ws.ToArray(), houses.Count(f => f.Bankrupt), vintage, gambles));
            }
            if (year % 40 == 10)
                foreach (var f in st.Families) if (!f.Extinct) r.Fams.Add((year, f.Class, (double)f.Sigma.ToDecimal(), f.LandValue / 960, f.Title, f.Firm >= 0));
            lastScan = year - 1; // the annual step for `year` runs on the next tick
        }
        r.EndYear = sim.State.Year(data);
        r.People = st.People.ToList();
        return r;
    }

    /// <summary>AI houses: survival, mean and dispersion of net worth, largest house's share, mean vintage (first year of the methods they run).</summary>
    private static void AiReport(RunLog[] runs)
    {
        Console.WriteLine("AI houses: bankrupt share, mean net worth £, median £, CV, top house share, mean method vintage, houses gambling that year");
        foreach (var g in runs.SelectMany(r => r.Ai).GroupBy(x => x.Year).OrderBy(g => g.Key))
        {
            var all = g.SelectMany(x => x.NetWorth).OrderBy(x => x).ToList();
            int n = all.Count;
            double mean = all.Average(), sd = Math.Sqrt(all.Sum(x => (x - mean) * (x - mean)) / Math.Max(1, n - 1));
            double top = g.Average(x => x.NetWorth.Sum() <= 0 ? 0 : x.NetWorth.Max() / x.NetWorth.Sum());
            var v = g.Where(x => !double.IsNaN(x.Vintage)).ToList();
            Console.WriteLine($"  {g.Key}  bankrupt {g.Sum(x => x.Bankrupt) / (double)n,4:0.00}  mean £{mean,10:N0}  median £{all[n / 2],10:N0}  CV {(mean <= 0 ? 0 : sd / mean),5:0.00}" +
                              $"  top {top,4:0.00}  vintage {(v.Count == 0 ? 0 : v.Average(x => x.Vintage)),6:0}  gambling {g.Average(x => x.Gambles),4:0.0}");
        }
    }

    private static bool Landed(SocialClass c, int title) => c is SocialClass.Peer or SocialClass.Gentry || title > 0;
    private static bool Business(SocialClass c) => c is SocialClass.Merchant or SocialClass.Manufacturer;
    private static bool Middle(SocialClass c) => c is SocialClass.Merchant or SocialClass.Manufacturer or SocialClass.Professions;

    private static void Row(string name, double v, string target, double lo, double hi, int n)
    {
        string flag = double.IsNaN(v) ? "  n/a" : v < lo ? "  LOW" : v > hi ? "  HIGH" : "  ok";
        Console.WriteLine($"  {name,-52}{v,8:0.000}   target {target,-22} n={n}{flag}");
    }

    private static double Mean(IEnumerable<double> xs) { var l = xs.ToList(); return l.Count == 0 ? double.NaN : l.Average(); }
    private static double Share<T>(List<T> xs, Func<T, bool> f) => xs.Count == 0 ? double.NaN : xs.Count(f) / (double)xs.Count;

    private static void Report(GameData data, RunLog[] runs)
    {
        var w = runs.SelectMany(r => r.Weddings).ToList();
        int y0 = runs[0].StartYear, y1 = runs[0].EndYear;
        Console.WriteLine($"dynasty moments, {runs.Length} seeds, {y0}-{y1}, {w.Count} weddings");

        Console.WriteLine("marriage ages (first marriages)   [uk_demography_by_class_1750_1911]");
        var fw = w.Where(x => x.BrideFirst).ToList();
        var fm = w.Where(x => x.GroomFirst).ToList();
        Row("women, mean age at first marriage", Mean(fw.Select(x => (double)x.BrideAge)), "23.5-24 (22.7-25.8)", 22.7, 25.8, fw.Count);
        Row("men, mean age at first marriage", Mean(fm.Select(x => (double)x.GroomAge)), "25.5 nat. / 29 ducal", 25.5, 31, fm.Count);
        Row("titled women, mean age at first marriage", Mean(fw.Where(x => x.BrideTitle > 0 || x.BrideClass == SocialClass.Peer).Select(x => (double)x.BrideAge)), "24 ducal (22-26)", 22, 26,
            fw.Count(x => x.BrideTitle > 0 || x.BrideClass == SocialClass.Peer));
        Row("remarriage share of weddings", Share(w, x => !x.BrideFirst || !x.GroomFirst), "0.27 (0.22-0.32)", 0.15, 0.32, w.Count);

        Console.WriteLine("sorting   [moment_elite_marriage_sorting]");
        var landedGrooms = w.Where(x => Landed(x.GroomClass, x.GroomTitle) && x.GroomClass != SocialClass.Peer && x.GroomTitle < 2).ToList();
        Row("gentry grooms: bride landed", Share(landedGrooms, x => Landed(x.BrideClass, x.BrideTitle)), "0.70 (0.60-0.80)", 0.6, 0.8, landedGrooms.Count);
        var mid = w.Where(x => Middle(x.GroomClass)).ToList();
        Row("middle-class grooms: bride of the same class", Share(mid, x => x.BrideClass == x.GroomClass), "0.55 (0.45-0.65)", 0.45, 0.65, mid.Count);
        Row("middle-class grooms: bride middle class (any)", Share(mid, x => Middle(x.BrideClass)), "(no target)", 0, 1, mid.Count);
        foreach (var (lo, hi, tPeer, tBus, label) in new[] { (y0, 1849, (0.4, 0.3, 0.5), (0.10, 0.05, 0.15), "to 1849"), (1850, 9999, (0.33, 0.25, 0.5), (0.20, 0.12, 0.28), "1850 on") })
        {
            var peers = w.Where(x => (x.GroomTitle >= 2 || x.GroomClass == SocialClass.Peer) && x.Year >= lo && x.Year <= hi).ToList();
            Row($"peers' sons {label}: bride peerage/baronetage", Share(peers, x => x.BrideTitle > 0 || x.BrideClass == SocialClass.Peer), $"{tPeer.Item1:0.00} ({tPeer.Item2:0.00}-{tPeer.Item3:0.00})", tPeer.Item2, tPeer.Item3, peers.Count);
            Row($"peers' sons {label}: bride business", Share(peers, x => Business(x.BrideClass)), $"{tBus.Item1:0.00} ({tBus.Item2:0.00}-{tBus.Item3:0.00})", tBus.Item2, tBus.Item3, peers.Count);
        }

        Console.WriteLine("celibacy and fertility   [uk_demography_by_class_1750_1911]");
        var women50 = new List<Person>();
        var completed = new List<(Person p, int kids)>();
        int infants = 0, infantDeaths = 0;
        foreach (var r in runs)
        {
            var kids = new int[r.People.Count];
            foreach (var p in r.People) if (p.Mother >= 0) kids[p.Mother]++;
            foreach (var p in r.People)
            {
                bool reached(int a) => p.BirthYear + a <= r.EndYear && (p.DeathYear < 0 || p.DeathYear - p.BirthYear >= a) && (p.LeftYear < 0 || p.LeftYear - p.BirthYear >= a);
                if (!p.Male && p.BirthYear >= r.StartYear - 20 && reached(50)) women50.Add(p);
                if (!p.Male && p.MarriedYear >= r.StartYear && p.MarriedYear - p.BirthYear < 35 && reached(45)) completed.Add((p, kids[p.Id]));
                if (p.BirthYear > r.StartYear && p.BirthYear < r.EndYear - 1 && p.Mother >= 0)
                {
                    infants++;
                    if (p.DeathYear >= 0 && p.DeathYear - p.BirthYear <= 1) infantDeaths++;
                }
            }
        }
        Row("women reaching 50 never married", Share(women50, p => p.MarriedYear < 0 && p.Spouse < 0), "0.07-0.16 nat.; 0.22 peers' daus", 0.07, 0.25, women50.Count);
        Row("married before 35, reached 45: childless", Share(completed, c => c.kids == 0), "0.17 ducal (0.13-0.20)", 0.13, 0.20, completed.Count);
        var early = completed.Where(c => c.p.MarriedYear < 1860).ToList();
        var late = completed.Where(c => c.p.MarriedYear >= 1875).ToList();
        Row("children per completed marriage, wed before 1860", Mean(early.Select(c => (double)c.kids)), "~5 elite (4.0-6.5) [L]", 4.0, 6.5, early.Count);
        Row("children per completed marriage, wed 1875 on", Mean(late.Select(c => (double)c.kids)), "2.8 professional (2.5-3.2)", 2.5, 3.2, late.Count);
        Row("infant deaths per 1000 births", infants == 0 ? double.NaN : 1000.0 * infantDeaths / infants, "150 (145-165)", 120, 170, infants);

        Console.WriteLine("portions, mean £ by bride's class   [uk_marriage_settlements_1770_1880: peer 20k, gentry 5k, merchant 3k]");
        foreach (var c in new[] { SocialClass.Peer, SocialClass.Gentry, SocialClass.Professions, SocialClass.Merchant, SocialClass.Manufacturer })
        {
            var ps = w.Where(x => x.BrideClass == c).ToList();
            Console.WriteLine($"  {c,-14}{(ps.Count == 0 ? 0 : ps.Average(x => x.Portion / 960.0)),10:N0}   n={ps.Count}");
        }

        Console.WriteLine("firms: mean cash, net worth, idle-cash share (cash/net worth, cash>0), bankrupt share   [player idle start]");
        foreach (var g in runs.SelectMany(r => r.Firms).GroupBy(f => (f.Year, f.Player)).OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Player))
        {
            var live = g.Where(f => !f.Bankrupt && f.NetWorth > 0).ToList();
            Console.WriteLine($"  {g.Key.Year} {(g.Key.Player ? "player" : "AI    ")}  cash £{(live.Count == 0 ? 0 : live.Average(f => f.Cash / 960.0)),10:N0}  worth £{(live.Count == 0 ? 0 : live.Average(f => f.NetWorth / 960.0)),10:N0}" +
                              $"  idle {(live.Count == 0 ? 0 : live.Sum(f => Math.Max(0, f.Cash)) / (double)live.Sum(f => f.NetWorth)),5:0.00}  bankrupt {g.Count(f => f.Bankrupt) / (double)g.Count(),4:0.00}");
        }
        Console.WriteLine("drawings a year by class: mean £ (mean wealth £)");
        foreach (var g in runs.SelectMany(r => r.Draws).GroupBy(f => (f.Year, f.Class)).Where(g => g.Key.Year is 1771 or 1870).OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Class))
            Console.WriteLine($"  {g.Key.Year} {g.Key.Class,-13} £{g.Average(f => f.Drawings / 960.0),8:N0}   (£{g.Average(f => f.Wealth / 960.0):N0})");
        Console.WriteLine("families by class: count, mean sigma, mean land £, share sigma>=0.9, titled   (per run)");
        foreach (var g in runs.SelectMany(r => r.Fams).GroupBy(f => (f.Year, f.Class)).OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Class))
            Console.WriteLine($"  {g.Key.Year} {g.Key.Class,-13}{g.Count() / (double)runs.Length,5:0.0}{g.Average(f => f.Sigma),7:0.00}{g.Average(f => (double)f.Land),10:N0}" +
                              $"{g.Count(f => f.Sigma >= 0.9) / (double)runs.Length,6:0.0}{g.Count(f => f.Title > 0) / (double)runs.Length,6:0.0}  firms {g.Count(f => f.Firm) / (double)runs.Length:0.0}");
        Console.WriteLine("honours per run   [uk_peerage_size_and_creations_1780_1914: first manufacturing peerage 1856; business share of new peers 1886-1914 0.35]");
        var h = runs.SelectMany(r => r.Honours).ToList();
        foreach (int t in new[] { 1, 2 })
        {
            var ht = h.Where(x => x.Title == t).ToList();
            var first = ht.Where(x => x.Class == SocialClass.Manufacturer).Select(x => x.Year).DefaultIfEmpty(0).Min();
            Console.WriteLine($"  {(t == 1 ? "baronetcies" : "peerages"),-12} {ht.Count / (double)runs.Length,5:0.0}/run; business share to 1885 " +
                              $"{Share(ht.Where(x => x.Year <= 1885).ToList(), x => Business(x.Class)),5:0.00}, 1886 on {Share(ht.Where(x => x.Year > 1885).ToList(), x => Business(x.Class)),5:0.00} " +
                              $"(n {ht.Count(x => x.Year > 1885) / (double)runs.Length:0.0}/run, firm houses {Share(ht, x => x.Firm):0.00}); " +
                              $"earliest manufacturer {(first == 0 ? "-" : first.ToString(CultureInfo.InvariantCulture))}");
        }
    }
}
