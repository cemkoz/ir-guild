using System.Text.Json;
using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Systems;

// Endogenous town growth (ADR-026). Raw shape of data/game/towns.json (schema: data/schemas/game/towns.schema.json). camelCase keys.

public sealed class TownsFile
{
    public string Calibration { get; init; } = "";
    public string? Notes { get; init; }
    /// <summary>μ: townspeople supported per £ of a works' monthly labour bill at 1770 wages (Method.LabourPerLevel × Level).</summary>
    public decimal PeoplePerPoundWages { get; init; }
    /// <summary>ηw: elasticity of pull to the town's real-wage premium and to a works' own pay premium.</summary>
    public decimal WageElasticity { get; init; } = 1;
    /// <summary>ηπ: elasticity of pull to the provisions index.</summary>
    public decimal ProvisionsElasticity { get; init; } = 1;
    public decimal ProvisionsMin { get; init; } = 0.85m;
    public decimal ProvisionsMax { get; init; } = 1.2m;
    /// <summary>Consumer goods in the cost-of-living basket (quantity weights = household demand per 1,000 people).</summary>
    public List<string> Basket { get; init; } = new();
    /// <summary>α: most pull that civic works can add.</summary>
    public decimal AmenityMax { get; init; }
    /// <summary>r: civic capital per head (£) at which the amenity term is full.</summary>
    public decimal AmenityPoundsPerHead { get; init; } = 1;
    public decimal AmenityDecayAnnual { get; init; }
    /// <summary>Share of the improvement fund spent on civic works each month.</summary>
    public decimal FundSpendShareMonthly { get; init; }
    /// <summary>λ: share of the gap to the target population closed per year when the town grows, and when it shrinks.</summary>
    public decimal AdjustAnnual { get; init; }
    public decimal AdjustDownAnnual { get; init; }
    public int MaxPayPremiumPercent { get; init; } = 50;
    /// <summary>
    /// Bounds on the target population (Cem, 2026-12-13: no accidental blowups or collapses, but a house that spends everything on
    /// a town can make it a great city). Floor: this share of the census path. Ceiling: the larger of this multiple of the census
    /// path and growth since 1770 at this multiple of the historical rate, P1770 · (census / census1770)^multiple, the latter no
    /// larger than the greatest town's census (London): Newcastle can become London, London can triple.
    /// </summary>
    public decimal MinOfCensus { get; init; } = 0.8m;
    public decimal MaxGrowthMultiple { get; init; } = 3m;
    /// <summary>Fastest a town can grow in a year (housing, sanitation and migration take time): 12%, about Middlesbrough's pace.</summary>
    public decimal MaxGrowthAnnual { get; init; } = 0.12m;
    /// <summary>Fastest a town can shrink in a year (people leave slowly; the cotton famine took Lancashire towns down a few per cent).</summary>
    public decimal MaxDeclineAnnual { get; init; } = 0.04m;
    public List<TownGrowthDef> Towns { get; init; } = new();
}

public sealed class TownGrowthDef
{
    public string City { get; init; } = "";
    public string? Source { get; init; }
    /// <summary>Census population (data/history series) the calibration aims at.</summary>
    public List<TownPoint> Census { get; init; } = new();
    /// <summary>B(t): base population path (fitted by towns-calibrate). Piecewise linear by month, flat beyond the ends.</summary>
    public List<TownPoint> Base { get; init; } = new();
    public List<GrowthPlotDef> GrowthPlots { get; init; } = new();
    public List<StageDef> Stages { get; init; } = new();
}

public sealed class TownPoint { public int Year { get; init; } public long Population { get; init; } }

/// <summary>A plot that opens when the town first reaches Population. Plot is its id ("&lt;kind&gt;-&lt;n&gt;", numbered after the city's own plots).</summary>
public sealed class GrowthPlotDef
{
    public string Plot { get; init; } = "";
    public string Kind { get; init; } = "";
    public long Population { get; init; }
    public int? CensusYear { get; init; }
}

/// <summary>Era edition of the town plan that applies once the town first reaches Population.</summary>
public sealed class StageDef { public int Edition { get; init; } public long Population { get; init; } }

public sealed class TownsData
{
    public required TownsFile File { get; init; }
    /// <summary>Per city: its town entry, or null (fixed growth rate from cities.json).</summary>
    public required TownGrowthDef?[] OfCity { get; init; }
    /// <summary>Per city, per plot index: population at which the plot opens (0 = open from the start).</summary>
    public required long[][] PlotOpensAt { get; init; }
    public required int[] Basket { get; init; }
    public required Fixed MinOfCensus, MaxGrowthMultiple, MaxGrowthMonthly, MaxDeclineMonthly;
    public required Fixed Mu, EtaW, EtaP, ProvMin, ProvMax, AmenityMax, AmenityDecayMonthly, FundSpend, AdjustUp, AdjustDown;
    public required long AmenityFarthingsPerHead;

    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        ReadCommentHandling = JsonCommentHandling.Skip,
    };

    /// <summary>Parses towns.json and adds each town's growth plots to its city's plot list (ids and kinds; ordered by kind, then n).</summary>
    public static TownsData Parse(string json, GameData data)
    {
        var file = JsonSerializer.Deserialize<TownsFile>(json, JsonOptions) ?? throw new GameDataException("Empty towns.json.");
        var of = new TownGrowthDef?[data.Cities.Count];
        var opens = new long[data.Cities.Count][];
        foreach (var t in file.Towns)
        {
            int c = data.CityIndex(t.City);
            if (of[c] != null) throw new GameDataException($"towns.json: town '{t.City}' listed twice.");
            if (data.Cities[c].Abroad) throw new GameDataException($"towns.json: '{t.City}' is abroad.");
            if (t.Base.Count == 0) throw new GameDataException($"towns.json: town '{t.City}' has no base path.");
            if (t.Census.Count == 0) throw new GameDataException($"towns.json: town '{t.City}' has no census path.");
            for (int i = 1; i < t.Census.Count; i++)
                if (t.Census[i].Year <= t.Census[i - 1].Year) throw new GameDataException($"towns.json: '{t.City}' census years must increase.");
            for (int i = 1; i < t.Base.Count; i++)
                if (t.Base[i].Year <= t.Base[i - 1].Year) throw new GameDataException($"towns.json: '{t.City}' base years must increase.");
            of[c] = t;
        }
        for (int c = 0; c < data.Cities.Count; c++)
        {
            var city = data.Cities[c];
            var t = of[c];
            if (t is null || t.GrowthPlots.Count == 0) { opens[c] = new long[city.PlotIds.Length]; continue; }
            var rows = new List<(string Kind, int N, string Id, long Opens)>();
            var count = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int p = 0; p < city.PlotIds.Length; p++)
            {
                string k = city.PlotKinds[p];
                count[k] = count.GetValueOrDefault(k) + 1;
                rows.Add((k, count[k], city.PlotIds[p], 0));
            }
            foreach (var g in t.GrowthPlots)
            {
                if (Array.IndexOf(GameData.PlotKindNames, g.Kind) < 0) throw new GameDataException($"towns.json: '{t.City}' unknown plot kind '{g.Kind}'.");
                if (g.Population <= 0) throw new GameDataException($"towns.json: '{t.City}' growth plot needs a population.");
                int n = count.GetValueOrDefault(g.Kind) + 1;
                count[g.Kind] = n;
                string id = $"{g.Kind}-{n}";
                if (g.Plot != "" && g.Plot != id) throw new GameDataException($"towns.json: '{t.City}' growth plot '{g.Plot}' should be '{id}'.");
                rows.Add((g.Kind, n, id, g.Population));
            }
            var sorted = rows.OrderBy(r => r.Kind, StringComparer.Ordinal).ThenBy(r => r.N).ToList();
            ((List<City>)data.Cities)[c] = city with { PlotIds = sorted.Select(r => r.Id).ToArray(), PlotKinds = sorted.Select(r => r.Kind).ToArray() };
            opens[c] = sorted.Select(r => r.Opens).ToArray();
        }
        var basket = file.Basket.Select(data.GoodIndex).OrderBy(i => i).ToArray();
        Fixed F(decimal d) => Fixed.FromDecimal(d);
        return new TownsData
        {
            File = file, OfCity = of, PlotOpensAt = opens, Basket = basket,
            MinOfCensus = F(file.MinOfCensus), MaxGrowthMultiple = F(file.MaxGrowthMultiple),
            MaxGrowthMonthly = F(file.MaxGrowthAnnual) / Fixed.FromInt(12), MaxDeclineMonthly = F(file.MaxDeclineAnnual) / Fixed.FromInt(12),
            Mu = F(file.PeoplePerPoundWages), EtaW = F(file.WageElasticity), EtaP = F(file.ProvisionsElasticity),
            ProvMin = F(file.ProvisionsMin), ProvMax = F(file.ProvisionsMax), AmenityMax = F(file.AmenityMax),
            AmenityDecayMonthly = F(file.AmenityDecayAnnual) / Fixed.FromInt(12), FundSpend = F(file.FundSpendShareMonthly),
            AdjustUp = F(file.AdjustAnnual) / Fixed.FromInt(12), AdjustDown = F(file.AdjustDownAnnual) / Fixed.FromInt(12),
            AmenityFarthingsPerHead = F(file.AmenityPoundsPerHead).MulRound(960),
        };
    }

    /// <summary>B(t) for a town in a month (month 0 = January): linear between the listed years, flat beyond the ends.</summary>
    public long Base(int city, int year, int month) => Path(OfCity[city]!.Base, year, month);

    /// <summary>The census path for a town in a month, interpolated the same way.</summary>
    public long Census(int city, int year, int month) => Path(OfCity[city]!.Census, year, month);

    /// <summary>Lowest and highest target population allowed now (see <see cref="TownsFile.MinOfCensus"/>).</summary>
    public (long Min, long Max) Band(int city, int year, int month)
    {
        long census = Census(city, year, month);
        long start = OfCity[city]!.Census[0].Population;
        Fixed growth = Fixed.Max(Fixed.One, Fixed.Ratio(census, start));
        long rate = FixedMath.Pow(growth, MaxGrowthMultiple).MulRound(start);
        long largest = 0; // no town outgrows the greatest city of the day, unless by MaxGrowthMultiple × its own path
        for (int c = 0; c < OfCity.Length; c++) if (OfCity[c] != null) largest = Math2.MaxLong(largest, Census(c, year, month));
        return (MinOfCensus.MulRound(census), Math2.MaxLong(MaxGrowthMultiple.MulRound(census), Math2.MinLong(rate, largest)));
    }

    private static long Path(List<TownPoint> pts, int year, int month)
    {
        long at = (long)year * 12 + month;
        if (at <= (long)pts[0].Year * 12) return pts[0].Population;
        for (int i = 1; i < pts.Count; i++)
        {
            long b = (long)pts[i].Year * 12;
            if (at > b) continue;
            long a = (long)pts[i - 1].Year * 12;
            return pts[i - 1].Population + Fixed.Ratio(at - a, b - a).MulRound(pts[i].Population - pts[i - 1].Population);
        }
        return pts[^1].Population;
    }
}

/// <summary>Per-town growth state (ADR-026). Cloned and hashed.</summary>
public sealed class TownState
{
    public bool Enabled { get; private init; }
    /// <summary>Improvement fund not yet spent (farthings).</summary>
    public long[] Fund { get; private init; } = Array.Empty<long>();
    /// <summary>Civic works stock A (farthings, depreciating).</summary>
    public long[] Amenity { get; private init; } = Array.Empty<long>();
    /// <summary>Highest population reached: plots and plan editions follow it and never close.</summary>
    public long[] Peak { get; private init; } = Array.Empty<long>();
    /// <summary>Provisions index at the first month (the 1770 reference); zero until then.</summary>
    public Fixed[] ProvisionsRef { get; private init; } = Array.Empty<Fixed>();
    // Last month's terms, for the snapshot (and the town card's "why").
    public long[] Target { get; private init; } = Array.Empty<long>();
    /// <summary>Census path this month (the band's centre).</summary>
    public long[] Census { get; private init; } = Array.Empty<long>();
    public long[] BasePeople { get; private init; } = Array.Empty<long>();
    public long[] WorksPeople { get; private init; } = Array.Empty<long>();
    public Fixed[] WagePull { get; private init; } = Array.Empty<Fixed>();
    public Fixed[] ProvisionsPull { get; private init; } = Array.Empty<Fixed>();
    public Fixed[] AmenityPull { get; private init; } = Array.Empty<Fixed>();
    /// <summary>Total each firm has given to each town, at firm × city count + city (grows as firms are added).</summary>
    public List<long> Given { get; private init; } = new();
    /// <summary>Civic institutions in every town (ADR-028), in founding order.</summary>
    public List<Institution> Institutions { get; private init; } = new();
    public long NextInstitutionId { get; internal set; } = 1;
    /// <summary>Per institutions.json background entry: founded yet.</summary>
    public bool[] BackgroundFounded { get; private init; } = Array.Empty<bool>();
    /// <summary>Last month's coverage, [city * Service.Count + service], and health factor on the works term.</summary>
    public Fixed[] Coverage { get; private init; } = Array.Empty<Fixed>();
    public Fixed[] HealthFactor { get; private init; } = Array.Empty<Fixed>();

    public static TownState Disabled() => new() { Enabled = false };

    internal static TownState Create(int cities, long[] population, int background) => new()
    {
        Enabled = true, BackgroundFounded = new bool[background], Coverage = new Fixed[cities * Service.Count], HealthFactor = Ones(cities), Fund = new long[cities], Amenity = new long[cities], Peak = (long[])population.Clone(),
        ProvisionsRef = new Fixed[cities], Target = (long[])population.Clone(), Census = (long[])population.Clone(), BasePeople = (long[])population.Clone(),
        WorksPeople = new long[cities], WagePull = Ones(cities), ProvisionsPull = Ones(cities), AmenityPull = Ones(cities),
    };

    private static Fixed[] Ones(int n) => Enumerable.Repeat(Fixed.One, n).ToArray();

    internal TownState Clone() => new()
    {
        Enabled = Enabled, Fund = (long[])Fund.Clone(), Amenity = (long[])Amenity.Clone(), Peak = (long[])Peak.Clone(),
        ProvisionsRef = (Fixed[])ProvisionsRef.Clone(), Target = (long[])Target.Clone(), Census = (long[])Census.Clone(), BasePeople = (long[])BasePeople.Clone(),
        WorksPeople = (long[])WorksPeople.Clone(), WagePull = (Fixed[])WagePull.Clone(), ProvisionsPull = (Fixed[])ProvisionsPull.Clone(),
        AmenityPull = (Fixed[])AmenityPull.Clone(), Given = new List<long>(Given),
        Institutions = Institutions.Select(i => i.Clone()).ToList(), NextInstitutionId = NextInstitutionId,
        BackgroundFounded = (bool[])BackgroundFounded.Clone(), Coverage = (Fixed[])Coverage.Clone(), HealthFactor = (Fixed[])HealthFactor.Clone(),
    };

    internal void Hash(Action<long> w)
    {
        w(Enabled ? 1 : 0);
        if (!Enabled) return;
        foreach (var a in new[] { Fund, Amenity, Peak, Target, Census, BasePeople, WorksPeople }) foreach (var v in a) w(v);
        foreach (var a in new[] { ProvisionsRef, WagePull, ProvisionsPull, AmenityPull }) foreach (var v in a) w(v.Raw);
        w(Given.Count);
        foreach (var v in Given) w(v);
        w(NextInstitutionId);
        w(Institutions.Count);
        foreach (var i in Institutions) i.Hash(w);
        foreach (var b in BackgroundFounded) w(b ? 1 : 0);
        foreach (var a in new[] { Coverage, HealthFactor }) foreach (var v in a) w(v.Raw);
    }
}

/// <summary>
/// Towns grow from what is built in them (ADR-026). Each month, for each town in towns.json:
/// P* = U · (B(t) + μ · Σ works' labour bill · (1 + pay premium)^ηw), U = (Level/Path)^ηw · provisions^ηπ · amenity,
/// and the population closes a share of the gap. Plots and the plan's era edition follow the highest population reached.
/// </summary>
public static class TownSystem
{
    internal static void Init(GameData data, WorldState s)
    {
        if (data.Towns is null) return;
        s.Towns = TownState.Create(s.CityCount, s.Population, data.Civic?.BgCity.Length ?? 0);
        InstitutionSystem.FoundBackground(data, s);
    }

    public static bool Grows(GameData data, int city) => data.Towns?.OfCity[city] != null;

    /// <summary>Whether a plot is open: city plots always; growth plots once the town has reached their population.</summary>
    public static bool PlotOpen(GameData data, WorldState s, int city, int plot)
    {
        var t = data.Towns;
        if (t is null) return true;
        if (!s.Towns.Enabled) return !IsGrowthPlot(data, city, plot);
        var opens = t.PlotOpensAt[city];
        return plot >= opens.Length || opens[plot] <= s.Towns.Peak[city];
    }

    private static bool IsGrowthPlot(GameData data, int city, int plot) =>
        data.Towns is { } t && plot < t.PlotOpensAt[city].Length && t.PlotOpensAt[city][plot] > 0;

    /// <summary>The newest era edition the town has reached (0 = the 1770 plan).</summary>
    public static int Edition(GameData data, WorldState s, int city)
    {
        var def = data.Towns?.OfCity[city];
        if (def is null || !s.Towns.Enabled) return 0;
        int e = 0;
        foreach (var st in def.Stages) if (s.Towns.Peak[city] >= st.Population && st.Edition > e) e = st.Edition;
        return e;
    }

    /// <summary>A works' contribution to the town's works term, in £ of monthly labour bill at 1770 wages, weighted by its pay: W · (1 + premium)^ηw.</summary>
    internal static Fixed WorksWeight(GameData data, TownsData t, Building b)
    {
        var method = Tech.Technology.Of(data, b);
        Fixed w = Fixed.Ratio(Math2.MaxLong(method.WagesPerLevel, method.LabourPerLevel) * b.Level, 960);
        if (b.PayPremiumPercent > 0) w = w * FixedMath.Pow(Fixed.One + Fixed.Ratio(b.PayPremiumPercent, 100), t.EtaW);
        return w;
    }

    /// <summary>Cost of the basket in a town at posted prices (Σ household demand per 1,000 × price).</summary>
    private static long BasketCost(GameData data, TownsData t, WorldState s, int city)
    {
        long sum = 0;
        foreach (int g in t.Basket)
            if (data.Cities[city].HasMarket[g]) sum += data.Goods[g].HouseholdDemandPer1000PerMonth.MulRound(s.PriceFarthings[s.Ix(city, g)]);
        return sum;
    }

    /// <summary>First day of each month, after <see cref="EconomySystems.Monthly"/>.</summary>
    internal static void Monthly(GameData data, WorldState s)
    {
        var t = data.Towns;
        var ts = s.Towns;
        if (t is null || !ts.Enabled) return;
        int year = s.Year(data), month = s.Month;
        var civic = data.Civic;
        InstitutionSystem.Monthly(data, s);
        InstitutionSystem.AiFound(data, s);

        // Provisions: mean basket cost over the growing towns relative to this town's.
        long total = 0;
        int n = 0;
        var cost = new long[s.CityCount];
        for (int c = 0; c < s.CityCount; c++)
        {
            if (t.OfCity[c] is null) continue;
            cost[c] = BasketCost(data, t, s, c);
            total += cost[c];
            n++;
        }

        var works = new Fixed[s.CityCount];
        foreach (var b in s.Buildings)
            if (t.OfCity[b.City] != null && !s.Firms[b.Firm].Bankrupt) works[b.City] = works[b.City] + WorksWeight(data, t, b);

        for (int c = 0; c < s.CityCount; c++)
        {
            if (t.OfCity[c] is null) continue;
            long p = s.Population[c];

            Fixed prov = Fixed.One;
            if (cost[c] > 0 && n > 0)
            {
                Fixed raw = Fixed.Ratio(total, cost[c] * n);
                if (ts.ProvisionsRef[c] == Fixed.Zero) ts.ProvisionsRef[c] = raw;
                prov = Fixed.Clamp(FixedMath.Pow(raw / ts.ProvisionsRef[c], t.EtaP), t.ProvMin, t.ProvMax);
            }

            Fixed wage = Fixed.One;
            if (data.Wages != null && s.Wages.Enabled && s.Wages.Path[c] > Fixed.Zero)
                wage = FixedMath.Pow(s.Wages.Level[c] / s.Wages.Path[c], t.EtaW);

            long spend = t.FundSpend.MulRound(ts.Fund[c]);
            if (ts.Fund[c] > 0 && spend == 0) spend = ts.Fund[c];
            ts.Fund[c] -= spend;
            ts.Amenity[c] += spend - t.AmenityDecayMonthly.MulRound(ts.Amenity[c]);
            Fixed fill = Fixed.Min(Fixed.One, Fixed.Ratio(ts.Amenity[c], Math2.MaxLong(1, t.AmenityFarthingsPerHead * p)));
            Fixed amen, health = Fixed.One;
            if (civic is null) amen = Fixed.One + t.AmenityMax * fill;
            else
            {
                // ADR-028: the fund's civic stock counts as streets; health scales the works term, the other services add pull.
                var cov = InstitutionSystem.Coverage(data, s, c, fill);
                for (int k = 0; k < Service.Count; k++) ts.Coverage[c * Service.Count + k] = cov[k];
                health = InstitutionSystem.HealthFactor(civic, cov[Service.Health]);
                amen = InstitutionSystem.CivicPull(civic, cov);
            }
            ts.HealthFactor[c] = health;

            long basePeople = t.Base(c, year, month);
            long worksPeople = (t.Mu * health * works[c]).Round();
            long census = t.Census(c, year, month);
            long target = (wage * prov * amen).MulRound(basePeople + worksPeople);
            var (lo, hi) = t.Band(c, year, month);
            target = Math2.MaxLong(lo, Math2.MinLong(hi, target));
            Fixed rate = target >= p ? t.AdjustUp : t.AdjustDown;
            long step = rate.MulRound(target - p);
            step = Math2.MaxLong(-t.MaxDeclineMonthly.MulRound(p), Math2.MinLong(step, Math2.MaxLong(1, t.MaxGrowthMonthly.MulRound(p))));
            s.Population[c] = Math2.MaxLong(1000, p + step);

            ts.Target[c] = target; ts.Census[c] = census; ts.BasePeople[c] = basePeople; ts.WorksPeople[c] = worksPeople;
            ts.WagePull[c] = wage; ts.ProvisionsPull[c] = prov; ts.AmenityPull[c] = amen;
            if (s.Population[c] > ts.Peak[c]) Grow(data, s, c, s.Population[c]);
        }
    }

    private static void Grow(GameData data, WorldState s, int city, long peak)
    {
        var t = data.Towns!;
        var ts = s.Towns;
        long old = ts.Peak[city];
        int oldEd = Edition(data, s, city);
        ts.Peak[city] = peak;
        var name = data.Cities[city].Name;
        var opens = t.PlotOpensAt[city];
        for (int p = 0; p < opens.Length; p++)
            if (opens[p] > old && opens[p] <= peak)
                LogPlayers(s, $"{name} has grown past {peak / 1000:N0},000 people: a new {data.Cities[city].PlotKinds[p]} plot is open ({data.Cities[city].PlotIds[p]}).");
        int ed = Edition(data, s, city);
        if (ed > oldEd) LogPlayers(s, $"{name} has grown into a town of the {ed}s.");
    }

    private static void LogPlayers(WorldState s, string message)
    {
        foreach (var f in s.Firms) if (f.IsPlayer) s.Log(f.Index, message);
    }

    /// <summary>Total a firm has given to a town's improvement fund.</summary>
    public static long GivenBy(WorldState s, int city, int firm)
    {
        int i = firm * s.CityCount + city;
        return i < s.Towns.Given.Count ? s.Towns.Given[i] : 0;
    }

    internal static void Give(WorldState s, int city, int firm, long farthings)
    {
        s.Towns.Fund[city] += farthings;
        int i = firm * s.CityCount + city;
        while (s.Towns.Given.Count <= i) s.Towns.Given.Add(0);
        s.Towns.Given[i] += farthings;
    }
}
