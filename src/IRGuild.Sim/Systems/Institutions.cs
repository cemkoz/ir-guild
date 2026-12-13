using System.Text.Json;
using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Systems;

// Civic institutions (ADR-028). Raw shape of data/game/institutions.json (schema: data/schemas/game/institutions.schema.json).

public sealed class InstitutionsFile
{
    public string Calibration { get; init; } = "";
    public string? Notes { get; init; }
    /// <summary>h0, h1: factor on the works term of ADR-026 with no health coverage and with full coverage (the urban penalty).</summary>
    public decimal HealthFactorNone { get; init; } = 0.6m;
    public decimal HealthFactorFull { get; init; } = 1.15m;
    /// <summary>αs, αc, αl: pull added by full coverage of streets, culture and learning.</summary>
    public decimal StreetsPull { get; init; } = 0.15m;
    public decimal CulturePull { get; init; } = 0.10m;
    public decimal LearningPull { get; init; } = 0.10m;
    /// <summary>Quality lost per year while upkeep goes unpaid, and regained per year once it is paid again.</summary>
    public decimal QualityDecayAnnual { get; init; } = 0.05m;
    public decimal QualityRecoverAnnual { get; init; } = 0.2m;
    public int StartingSites { get; init; } = 4;
    public int SitesPerGrowthPlot { get; init; } = 1;
    public int NameMaxLength { get; init; } = 40;
    public decimal RestyleShareOfCapital { get; init; } = 0.1m;
    public int RestyleEveryYears { get; init; } = 10;
    /// <summary>Capital added per ornament step (plain 0 … domed 3).</summary>
    public decimal OrnamentCostStep { get; init; } = 0.15m;
    /// <summary>Status each January while the institution is funded, as a share of the status its founding gave.</summary>
    public decimal StatusYearlyShare { get; init; } = 0.05m;
    /// <summary>Learning effects (phase 2): a mechanics' institute cuts local works' wages by this share at full learning coverage.</summary>
    public decimal MechanicsLabourSaving { get; init; } = 0.03m;
    /// <summary>A university college cuts the cost of re-equipping local works by this share at full learning coverage.</summary>
    public decimal UniversityRetrofitSaving { get; init; } = 0.25m;
    /// <summary>A university college in a family's home town raises its know-how learning by this share at full learning coverage.</summary>
    public decimal UniversityLearnBoost { get; init; } = 1m;
    /// <summary>Years early a house that patronises a funded Literary and Philosophical Society may adopt new methods.</summary>
    public int LitAndPhilEarlyYears { get; init; } = 1;
    /// <summary>AI houses found an institution in their home town when their cash is at least this multiple of its capital…</summary>
    public decimal AiFoundCashMultiple { get; init; } = 20;
    /// <summary>…at most once in this many years.</summary>
    public int AiFoundEveryYears { get; init; } = 15;
    public List<NamedDef> Services { get; init; } = new();
    public List<LookPartDef> Styles { get; init; } = new();
    public List<LookPartDef> Materials { get; init; } = new();
    public List<LookPartDef> Ornaments { get; init; } = new();
    public List<InstitutionTypeDef> Types { get; init; } = new();
    public List<BackgroundInstitutionDef> Background { get; init; } = new();
}

public sealed class NamedDef { public string Id { get; init; } = ""; public string Name { get; init; } = ""; }

public sealed class LookPartDef
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public int FromYear { get; init; }
    /// <summary>Ornaments only: cost and prestige step (0 = plain).</summary>
    public int Step { get; init; }
}

public sealed class InstitutionTypeDef
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string Service { get; init; } = "";
    public int FromYear { get; init; }
    /// <summary>Optional Act (politics.json id) that must have passed before the type can be founded by a house.</summary>
    public string? NeedsAct { get; init; }
    public decimal CapitalPounds { get; init; }
    public decimal UpkeepPounds { get; init; }
    /// <summary>People served at full quality.</summary>
    public long Capacity { get; init; }
    /// <summary>Multiplier on the philanthropy status rate (museums and universities most, streets least).</summary>
    public decimal Prestige { get; init; } = 1;
}

/// <summary>A historical institution, founded by public subscription when its town first reaches its census population in Year.</summary>
public sealed class BackgroundInstitutionDef
{
    public string City { get; init; } = "";
    public string Type { get; init; } = "";
    public string Name { get; init; } = "";
    public int Year { get; init; }
}

public static class Service
{
    public const int Health = 0, Streets = 1, Culture = 2, Learning = 3, Count = 4;
}

public sealed class InstitutionsData
{
    public required InstitutionsFile File { get; init; }
    public required int[] TypeService { get; init; }
    public required long[] TypeCapital { get; init; }
    public required long[] TypeUpkeep { get; init; }
    /// <summary>Per background entry: city, type, and the peak population at which it is founded (0 = before the game starts).</summary>
    public required int[] BgCity { get; init; }
    public required int[] BgType { get; init; }
    public required long[] BgAt { get; init; }
    /// <summary>Type indexes with special effects (−1 if absent).</summary>
    public required int MechanicsType, UniversityType, LitAndPhilType;
    public required Fixed MechanicsSaving, UniversitySaving, UniversityLearn, AiCashMultiple;
    public required Fixed H0, H1, StreetsPull, CulturePull, LearningPull, DecayMonthly, RecoverMonthly, OrnamentStep, RestyleShare, StatusYearly;

    public int TypeIndex(string id)
    {
        for (int i = 0; i < File.Types.Count; i++) if (File.Types[i].Id == id) return i;
        return -1;
    }

    public static int PartIndex(List<LookPartDef> parts, string? id)
    {
        if (id is null) return 0;
        for (int i = 0; i < parts.Count; i++) if (parts[i].Id == id) return i;
        return -1;
    }

    /// <summary>Capital to found a type with an ornament (each step adds <see cref="InstitutionsFile.OrnamentCostStep"/>).</summary>
    public long Capital(int type, int ornament) =>
        (Fixed.One + OrnamentStep * Fixed.FromInt(File.Ornaments[ornament].Step)).MulRound(TypeCapital[type]);

    public static InstitutionsData Parse(string json, GameData data)
    {
        var file = JsonSerializer.Deserialize<InstitutionsFile>(json, TownsData.JsonOptions) ?? throw new GameDataException("Empty institutions.json.");
        string[] services = { "health", "streets", "culture", "learning" };
        if (file.Services.Count != Service.Count || file.Services.Select(x => x.Id).Where((id, i) => id != services[i]).Any())
            throw new GameDataException("institutions.json: services must be health, streets, culture, learning in that order.");
        if (file.Styles.Count == 0 || file.Materials.Count == 0 || file.Ornaments.Count == 0)
            throw new GameDataException("institutions.json: needs styles, materials and ornaments.");
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var svc = new int[file.Types.Count];
        var cap = new long[file.Types.Count];
        var up = new long[file.Types.Count];
        for (int i = 0; i < file.Types.Count; i++)
        {
            var t = file.Types[i];
            if (!ids.Add(t.Id)) throw new GameDataException($"institutions.json: type '{t.Id}' listed twice.");
            svc[i] = Array.IndexOf(services, t.Service);
            if (svc[i] < 0) throw new GameDataException($"institutions.json: '{t.Id}' has unknown service '{t.Service}'.");
            if (t.Capacity <= 0 || t.CapitalPounds <= 0) throw new GameDataException($"institutions.json: '{t.Id}' needs capacity and capital.");
            cap[i] = Fixed.FromDecimal(t.CapitalPounds).MulRound(960);
            up[i] = Fixed.FromDecimal(t.UpkeepPounds).MulRound(960);
        }
        var towns = data.Towns ?? throw new GameDataException("institutions.json needs towns.json.");
        int n = file.Background.Count;
        var bc = new int[n];
        var bt = new int[n];
        var at = new long[n];
        for (int i = 0; i < n; i++)
        {
            var b = file.Background[i];
            bc[i] = data.CityIndex(b.City);
            if (towns.OfCity[bc[i]] is null) throw new GameDataException($"institutions.json: '{b.City}' is not a growing town.");
            bt[i] = Array.FindIndex(file.Types.ToArray(), t => t.Id == b.Type);
            if (bt[i] < 0) throw new GameDataException($"institutions.json: background '{b.Name}' has unknown type '{b.Type}'.");
            int first = towns.OfCity[bc[i]]!.Census[0].Year;
            at[i] = b.Year <= first ? 0 : towns.Census(bc[i], b.Year, 0);
        }
        Fixed F(decimal d) => Fixed.FromDecimal(d);
        return new InstitutionsData
        {
            MechanicsType = file.Types.FindIndex(t => t.Id == "mechanics_institute"),
            UniversityType = file.Types.FindIndex(t => t.Id == "university_college"),
            LitAndPhilType = file.Types.FindIndex(t => t.Id == "lit_and_phil"),
            MechanicsSaving = F(file.MechanicsLabourSaving), UniversitySaving = F(file.UniversityRetrofitSaving),
            UniversityLearn = F(file.UniversityLearnBoost), AiCashMultiple = F(file.AiFoundCashMultiple),
            File = file, TypeService = svc, TypeCapital = cap, TypeUpkeep = up, BgCity = bc, BgType = bt, BgAt = at,
            H0 = F(file.HealthFactorNone), H1 = F(file.HealthFactorFull), StreetsPull = F(file.StreetsPull), CulturePull = F(file.CulturePull),
            LearningPull = F(file.LearningPull), DecayMonthly = F(file.QualityDecayAnnual) / Fixed.FromInt(12),
            RecoverMonthly = F(file.QualityRecoverAnnual) / Fixed.FromInt(12), OrnamentStep = F(file.OrnamentCostStep),
            RestyleShare = F(file.RestyleShareOfCapital), StatusYearly = F(file.StatusYearlyShare),
        };
    }
}

/// <summary>A hospital, waterworks, park, museum, society or college in a town (ADR-028). Patron −1 = public subscription (background).</summary>
public sealed class Institution
{
    public required long Id { get; init; }
    public required int City { get; init; }
    public required int Type { get; init; }
    public required int Patron { get; init; }
    public required int Founded { get; init; }
    /// <summary>Capital paid at founding (farthings; includes the ornament).</summary>
    public required long Capital { get; init; }
    public string Name { get; internal set; } = "";
    public int Style { get; internal set; }
    public int Material { get; internal set; }
    public int Ornament { get; internal set; }
    public int Restyled { get; internal set; }
    public Fixed Quality { get; internal set; } = Fixed.One;
    public long Endowment { get; internal set; }
    public bool PatronPays { get; internal set; } = true;
    /// <summary>Status the founding gave the patron's family (the base of the yearly status).</summary>
    public Fixed FoundingStatus { get; internal set; }
    /// <summary>Whether last month's upkeep was met (endowment, patron, or subscription).</summary>
    public bool Funded { get; internal set; } = true;

    internal Institution Clone() => new()
    {
        Id = Id, City = City, Type = Type, Patron = Patron, Founded = Founded, Capital = Capital, Name = Name, Style = Style,
        Material = Material, Ornament = Ornament, Restyled = Restyled, Quality = Quality, Endowment = Endowment, PatronPays = PatronPays,
        FoundingStatus = FoundingStatus, Funded = Funded,
    };

    internal void Hash(Action<long> w)
    {
        w(Id); w(City); w(Type); w(Patron); w(Founded); w(Capital); w(Style); w(Material); w(Ornament); w(Restyled);
        w(Quality.Raw); w(Endowment); w(PatronPays ? 1 : 0); w(FoundingStatus.Raw); w(Funded ? 1 : 0);
        w(Name.Length);
        foreach (char ch in Name) w(ch);
    }
}

/// <summary>Coverage, upkeep, background founding and status of civic institutions (ADR-028). Called from <see cref="TownSystem.Monthly"/>.</summary>
public static class InstitutionSystem
{
    /// <summary>Civic sites a town has for houses' institutions: the starting pool plus one per growth plot opened.</summary>
    public static int Sites(GameData data, WorldState s, int city)
    {
        var civic = data.Civic;
        var t = data.Towns;
        if (civic is null || t is null) return 0;
        int n = civic.File.StartingSites;
        foreach (long at in t.PlotOpensAt[city]) if (at > 0 && at <= s.Towns.Peak[city]) n += civic.File.SitesPerGrowthPlot;
        return n;
    }

    public static int SitesUsed(WorldState s, int city)
    {
        int n = 0;
        foreach (var i in s.Towns.Institutions) if (i.City == city && i.Patron >= 0) n++;
        return n;
    }

    /// <summary>People served by an institution now: capacity × quality.</summary>
    public static long Served(GameData data, Institution i) => i.Quality.MulRound(data.Civic!.File.Types[i.Type].Capacity);

    /// <summary>Why a house cannot found this type here now, or null if it can.</summary>
    public static string? Locked(GameData data, WorldState s, int city, int type)
    {
        var civic = data.Civic!;
        var def = civic.File.Types[type];
        int year = s.Year(data);
        if (year < def.FromYear) return $"not before {def.FromYear}";
        if (def.NeedsAct is { } act && !s.Politics.Acts.Any(a => a.Id == act && a.Stage == Politics.ActStage.Passed)) return "needs an Act of Parliament";
        if (SitesUsed(s, city) >= Sites(data, s, city)) return "no civic site free";
        return null;
    }

    /// <summary>Founds background institutions the town has grown into, then updates quality and upkeep; returns nothing.</summary>
    internal static void Monthly(GameData data, WorldState s)
    {
        var civic = data.Civic;
        var ts = s.Towns;
        if (civic is null || !ts.Enabled) return;
        int year = s.Year(data);
        FoundBackground(data, s);

        bool january = s.Month == 0;
        bool statusChanged = false;
        foreach (var i in ts.Institutions)
        {
            if (i.Patron < 0) { i.Funded = true; continue; } // public subscription keeps it up
            long due = civic.TypeUpkeep[i.Type] / 12;
            bool paid = false;
            if (i.Endowment >= due) { i.Endowment -= due; paid = true; }
            else
            {
                var f = s.Firms[i.Patron];
                long rest = due - i.Endowment;
                if (i.PatronPays && !f.Bankrupt && f.Spendable >= rest)
                {
                    i.Endowment = 0;
                    f.Cash -= rest;
                    f.FamilyThisMonth += rest;
                    paid = true;
                }
            }
            i.Funded = paid;
            i.Quality = paid ? Fixed.Min(Fixed.One, i.Quality + civic.RecoverMonthly) : Fixed.Max(Fixed.Zero, i.Quality - civic.DecayMonthly);
            if (january && paid && i.Founded < year && data.Dynasty != null && s.Dynasty.OfFirm(i.Patron) is { } fam && i.Quality >= Fixed.Half)
            {
                fam.Status += civic.StatusYearly * i.FoundingStatus;
                statusChanged = true;
            }
        }
        if (statusChanged) Dynasty.DynastySystem.Recompute(data, s);
    }

    /// <summary>Founds the historical institutions each town has grown into (public subscription: no site, upkeep paid by subscribers).</summary>
    internal static void FoundBackground(GameData data, WorldState s)
    {
        var civic = data.Civic;
        var ts = s.Towns;
        if (civic is null || !ts.Enabled) return;
        int year = s.Year(data);
        for (int b = 0; b < civic.BgCity.Length; b++)
        {
            if (ts.BackgroundFounded[b] || civic.BgAt[b] > ts.Peak[civic.BgCity[b]]) continue;
            ts.BackgroundFounded[b] = true;
            int type = civic.BgType[b];
            ts.Institutions.Add(new Institution
            {
                Id = ts.NextInstitutionId++, City = civic.BgCity[b], Type = type, Patron = -1, Founded = civic.BgAt[b] == 0 ? civic.File.Background[b].Year : year, Capital = civic.TypeCapital[type],
                Name = civic.File.Background[b].Name, Restyled = year,
            });
            if (s.Tick > 0)
                foreach (var f in s.Firms)
                    if (f.IsPlayer) s.Log(f.Index, $"{data.Cities[civic.BgCity[b]].Name}: the {civic.File.Background[b].Name} is founded by public subscription.");
        }
    }

    /// <summary>Coverage of each service in a town, [Service.Count], each in [0, 1]. Streets also counts the improvement fund's civic stock (ADR-026 fund_town).</summary>
    internal static Fixed[] Coverage(GameData data, WorldState s, int city, Fixed amenityFill)
    {
        var cov = new Fixed[Service.Count];
        long p = Math2.MaxLong(1, s.Population[city]);
        var served = new long[Service.Count];
        foreach (var i in s.Towns.Institutions)
            if (i.City == city) served[data.Civic!.TypeService[i.Type]] += Served(data, i);
        for (int k = 0; k < Service.Count; k++) cov[k] = Fixed.Min(Fixed.One, Fixed.Ratio(served[k], p));
        cov[Service.Streets] = Fixed.Min(Fixed.One, cov[Service.Streets] + amenityFill);
        return cov;
    }

    /// <summary>h = h0 + (h1 − h0) · cov_health.</summary>
    internal static Fixed HealthFactor(InstitutionsData civic, Fixed health) => civic.H0 + (civic.H1 - civic.H0) * health;

    /// <summary>(1 + αs·streets)(1 + αc·culture)(1 + αl·learning).</summary>
    internal static Fixed CivicPull(InstitutionsData civic, Fixed[] cov) =>
        (Fixed.One + civic.StreetsPull * cov[Service.Streets]) * (Fixed.One + civic.CulturePull * cov[Service.Culture])
        * (Fixed.One + civic.LearningPull * cov[Service.Learning]);

    private static bool Has(WorldState s, int city, int type)
    {
        if (type < 0) return false;
        foreach (var i in s.Towns.Institutions) if (i.City == city && i.Type == type && i.Quality >= Fixed.Half) return true;
        return false;
    }

    private static Fixed Learning(WorldState s, int city) => s.Towns.Coverage.Length == 0 ? Fixed.Zero : s.Towns.Coverage[city * Service.Count + Service.Learning];

    /// <summary>Multiplier on a works' wage bill: a mechanics' institute in the town trains hands (1 − saving × learning coverage).</summary>
    public static Fixed WageFactor(GameData data, WorldState s, int city)
    {
        var civic = data.Civic;
        if (civic is null || !s.Towns.Enabled || !Has(s, city, civic.MechanicsType)) return Fixed.One;
        return Fixed.One - civic.MechanicsSaving * Learning(s, city);
    }

    /// <summary>Multiplier on the cost of re-equipping a works: a university college in the town (1 − saving × learning coverage).</summary>
    public static Fixed RetrofitFactor(GameData data, WorldState s, int city)
    {
        var civic = data.Civic;
        if (civic is null || !s.Towns.Enabled || !Has(s, city, civic.UniversityType)) return Fixed.One;
        return Fixed.One - civic.UniversitySaving * Learning(s, city);
    }

    /// <summary>Multiplier on a family's know-how learning: a university college in its home town (1 + boost × learning coverage).</summary>
    public static Fixed LearnFactor(GameData data, WorldState s, int firm)
    {
        var civic = data.Civic;
        if (civic is null || !s.Towns.Enabled || firm < 0 || firm >= s.Firms.Count) return Fixed.One;
        return TownLearnFactor(data, s, s.Firms[firm].HomeCity);
    }

    /// <summary>Know-how learning multiplier for families whose home town is this city.</summary>
    public static Fixed TownLearnFactor(GameData data, WorldState s, int city)
    {
        var civic = data.Civic;
        if (civic is null || !s.Towns.Enabled || !Has(s, city, civic.UniversityType)) return Fixed.One;
        return Fixed.One + civic.UniversityLearn * Learning(s, city);
    }

    /// <summary>Years early a firm may adopt new methods: it patronises a funded Literary and Philosophical Society.</summary>
    public static int EarlyAccessYears(GameData data, WorldState s, int firm)
    {
        var civic = data.Civic;
        if (civic is null || !s.Towns.Enabled || firm < 0 || civic.LitAndPhilType < 0) return 0;
        foreach (var i in s.Towns.Institutions)
            if (i.Patron == firm && i.Type == civic.LitAndPhilType && i.Funded && i.Quality >= Fixed.Half) return civic.File.LitAndPhilEarlyYears;
        return 0;
    }

    /// <summary>
    /// Each January, an AI house rich enough (cash ≥ multiple × capital) founds the institution its home town lacks most (the service
    /// with the lowest coverage; the cheapest type of it that is open), at most once in AiFoundEveryYears. Status-seeking, not profit.
    /// </summary>
    internal static void AiFound(GameData data, WorldState s)
    {
        var civic = data.Civic;
        if (civic is null || !s.Towns.Enabled || s.Month != 0) return;
        int year = s.Year(data);
        bool any = false;
        foreach (var f in s.Firms)
        {
            if (!f.IsAi || f.Bankrupt) continue;
            int c = f.HomeCity;
            if (data.Towns?.OfCity[c] is null) continue;
            int last = int.MinValue;
            foreach (var i in s.Towns.Institutions) if (i.Patron == f.Index) last = Math2.MaxInt(last, i.Founded);
            if (last != int.MinValue && year < last + civic.File.AiFoundEveryYears) continue;
            int best = -1;
            Fixed bestCov = Fixed.MaxValue;
            for (int k = 0; k < civic.File.Types.Count; k++)
            {
                if (Locked(data, s, c, k) != null) continue;
                Fixed cov = s.Towns.Coverage[c * Service.Count + civic.TypeService[k]];
                if (cov < bestCov || (cov == bestCov && civic.TypeCapital[k] < civic.TypeCapital[best])) { best = k; bestCov = cov; }
            }
            if (best < 0 || f.Cash < civic.AiCashMultiple.MulRound(civic.TypeCapital[best])) continue;
            long cost = civic.TypeCapital[best];
            f.Cash -= cost;
            f.FamilyThisMonth += cost;
            var inst = new Institution
            {
                Id = s.Towns.NextInstitutionId++, City = c, Type = best, Patron = f.Index, Founded = year, Capital = cost,
                Name = $"The {f.Name} {civic.File.Types[best].Name}", Restyled = year, Style = LatestPart(civic.File.Styles, year),
                Material = LatestPart(civic.File.Materials, year),
            };
            if (data.Dynasty != null && s.Dynasty.OfFirm(f.Index) is { } fam)
            {
                inst.FoundingStatus = Dynasty.DynastyData.F(data.Dynasty.File.Status.PhilanthropyStatusPerThousandPounds) * Fixed.Ratio(cost, 960_000)
                                      * Fixed.FromDecimal(civic.File.Types[best].Prestige);
                fam.Status += inst.FoundingStatus;
            }
            s.Towns.Institutions.Add(inst);
            any = true;
            foreach (var p in s.Firms)
                if (p.IsPlayer) s.Log(p.Index, $"{data.Cities[c].Name}: {f.Name} founds {inst.Name}.");
        }
        if (any && data.Dynasty != null) Dynasty.DynastySystem.Recompute(data, s);
    }

    private static int LatestPart(List<LookPartDef> parts, int year)
    {
        int best = 0;
        for (int i = 0; i < parts.Count; i++) if (parts[i].FromYear <= year && parts[i].FromYear >= parts[best].FromYear) best = i;
        return best;
    }

    internal static Institution? Find(WorldState s, long id)
    {
        foreach (var i in s.Towns.Institutions) if (i.Id == id) return i;
        return null;
    }
}
