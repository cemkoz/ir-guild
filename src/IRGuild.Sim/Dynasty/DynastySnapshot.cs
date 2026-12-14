using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Dynasty;

/// <summary>
/// A family as the client sees it. Shares and ranks are per mille. Members, sons-in-law and suitors are filled for
/// firm-backed families (suitors only for non-AI ones: the player and multiplayer seats); background families carry ranks only.
/// KnowHowPermille is indexed like sim.Data.Dynasty.Industries.
/// </summary>
public sealed record FamilySnapshot(string Id, string Surname, string? Firm, string Class, string Denomination,
    long StatusMilli, long SigmaPermille, long WealthRankPermille, string Rank, bool Magistrate, int Title, int Seats,
    long LandFarthings, long LandMaturePermille, string House, long LandRentLastYear, long PatronageLastYear, long? HeadId,
    long[] KnowHowPermille, int FrontierIndustries, long CreditMultiplierPermille, long VisibleTradePermille, bool Extinct,
    IReadOnlyList<PersonSnapshot> Members, IReadOnlyList<PersonSnapshot> SonsInLaw, IReadOnlyList<SuitorListSnapshot> Suitors,
    IReadOnlyList<StatusDriverSnapshot>? StatusDrivers = null, long StatusTrendMilli = 0, long DrawingsPerYear = 0,
    long GamblingLastYear = 0, long RetrofitCostPermille = 1000, int EarlyAccessYears = 0,
    IReadOnlyList<PersonSnapshot>? Kin = null, SeatSnapshot? Seat = null)
{
    /// <summary>The heir presumptive (eldest present son of the head, any age), null if none (ADR-040).</summary>
    public long? HeirId { get; init; }
    /// <summary>Who would head the family if the head died today, best first (ADR-040). Empty = a cousin would inherit.</summary>
    public IReadOnlyList<SuccessorSnapshot> Succession { get; init; } = Array.Empty<SuccessorSnapshot>();
    /// <summary>Year of the coming January's family step (learning, departures, marriages).</summary>
    public int NextJanuary { get; init; }
}

/// <summary>A place in the line of succession (ADR-040). Rank: "son" (adult son of the head), "man" (another adult man), "widow"
/// (the head's wife), "adult", "minor".</summary>
public sealed record SuccessorSnapshot(long PersonId, string Name, string Rank);

/// <summary>
/// A member's know-how outlook and last January's change (ADR-040), indexed like FamilySnapshot.KnowHowPermille. Practises: industries
/// the person will practise at the coming January as things stand (the works they run; the head: the family's works they attend to;
/// adult sons: the family's main trade). Learner: will be taught at the coming January (age TeachFromAge..TeachToAge, not at school).
/// Teacher: the best know-how they would learn from, per industry. Last*: last January's change, per mille: practised (gain), taught
/// (gain), decayed (loss, positive). LastYear: that January's year, null if none yet.
/// </summary>
public sealed record LearningSnapshot(string[] Practises, bool Learner, long[] TeacherPermille, long[] LastPractisedPermille,
    long[] LastTaughtPermille, long[] LastDecayedPermille, int? LastYear);

/// <summary>The family's country seat: name, county and position in Britain-map units (client/assets/map/britain_layout.json).
/// Null until the family first holds land or begins a house; FamilySnapshot.House says whether the house is built.</summary>
public sealed record SeatSnapshot(string Name, string CountyId, string County, int MapX, int MapY);

/// <summary>One source of the family's yearly status change, in thousandths of a status point a year (decay is negative).</summary>
public sealed record StatusDriverSnapshot(string Source, long MilliPerYear);

public sealed record PersonSnapshot(long Id, string Name, bool Male, int Age, string Role, long? SpouseId, string? SpouseName,
    string? SpouseFamily, long[] KnowHowPermille, string Education, string? ApprenticeIndustry, bool Schooled, long? Manages,
    long LambdaPermille, bool Held, bool Eligible, long JointureFarthings, string BirthFamily, string[]? Traits = null,
    long? FatherId = null, long? MotherId = null, int? DeathYear = null)
{
    /// <summary>Know-how outlook and last January's change (ADR-040); null for the dead and for kin outside the family.</summary>
    public LearningSnapshot? Learning { get; init; }
    /// <summary>Leaves the family's books at the coming January as things stand (a younger son with no works to run), ADR-040.</summary>
    public bool LeavesInJanuary { get; init; }
    /// <summary>The first January he would leave if nothing changes (reaches DepartAge without a works, not head or heir); null if never.</summary>
    public int? LeavesYear { get; init; }
}

public sealed record SuitorListSnapshot(long PersonId, IReadOnlyList<SuitorSnapshot> Suitors);

/// <summary>A candidate for one of the family's children, with the surplus decomposed and the portion the market expects.</summary>
public sealed record SuitorSnapshot(long Id, string Name, string Family, string FamilyId, int Age, string Class, string Denomination,
    long SigmaPermille, long StatusPermille, long MoneyPermille, long KnowHowPermille, long ReligionPermille, long AgePermille,
    long PrestigePermille, long AffectionPermille, long CostPermille, long TotalPermille, long PortionFarthings, long[] FamilyKnowHowPermille,
    string[]? Traits = null);

public static class DynastySnapshots
{
    private static long Pm(Fixed x) => x.MulRound(1000);

    internal static IReadOnlyList<FamilySnapshot>? From(GameData data, WorldState s)
    {
        var dd = data.Dynasty;
        var st = s.Dynasty;
        if (dd is null || !st.Enabled) return null;
        int year = s.Year(data);
        int marketYear = st.LastAnnualYear < year ? year : year + 1; // the next January market
        var list = new List<FamilySnapshot>(st.Families.Count);
        foreach (var fam in st.Families)
        {
            bool firm = fam.Firm >= 0;
            string surname = DynastySystem.Surname(dd, s, fam);
            var members = new List<PersonSnapshot>();
            var sils = new List<PersonSnapshot>();
            var suitors = new List<SuitorListSnapshot>();
            List<PersonSnapshot>? kin = null;
            if (firm && !fam.Extinct && !s.Firms[fam.Firm].IsAi)
            {
                // For the family tree: the dead of the last two generations (role "deceased", with DeathYear) and the
                // family's living daughters who married out (role "daughter-out").
                kin = new List<PersonSnapshot>();
                var living = st.Members(fam.Index).ToList();
                bool Ancestor(Person d) => living.Any(l => l.Father == d.Id || l.Mother == d.Id
                    || (l.Father >= 0 && (st.People[l.Father].Father == d.Id || st.People[l.Father].Mother == d.Id))
                    || (l.Mother >= 0 && (st.People[l.Mother].Father == d.Id || st.People[l.Mother].Mother == d.Id)));
                foreach (var p in st.People)
                {
                    if (p.DeathYear >= 0 && p.Family == fam.Index && (year - p.DeathYear <= 30 || Ancestor(p)))
                        kin.Add(Person(data, s, fam, p, year, marketYear, "deceased"));
                    else if (p.Alive && p.BirthFamily == fam.Index && p.Family != fam.Index && !p.Male)
                        kin.Add(Person(data, s, fam, p, year, marketYear, "daughter-out"));
                }
            }
            if (firm && !fam.Extinct)
            {
                foreach (var p in st.Members(fam.Index)) members.Add(Person(data, s, fam, p, year, marketYear));
                foreach (var p in st.SonsInLaw(fam.Index)) sils.Add(Person(data, s, fam, p, year, marketYear));
                if (!s.Firms[fam.Firm].IsAi)
                    foreach (var p in st.Members(fam.Index))
                    {
                        if (!Marriage.Eligible(dd, st, p, marketYear)) continue;
                        var sl = Marriage.Suitors(data, s, p, marketYear, dd.File.Marriage.SuitorsShown).Select(x =>
                        {
                            var cf = st.Families[x.Candidate.Family];
                            var u = x.Surplus;
                            return new SuitorSnapshot(x.Candidate.Id, DynastySystem.FullName(dd, s, x.Candidate), DynastySystem.Surname(dd, s, cf), cf.Id,
                                x.Candidate.Age(year), cf.Class.ToString(), cf.Denomination.ToString(), Pm(cf.Sigma), Pm(u.Status), Pm(u.Money),
                                Pm(u.KnowHow), Pm(u.Religion), Pm(u.Age), Pm(u.Prestige), Pm(u.Affection), Pm(u.Cost), Pm(u.Total), x.Portion,
                                cf.KnowHow.Select(Pm).ToArray(), TraitIds(dd, x.Candidate));
                        }).ToList();
                        suitors.Add(new SuitorListSnapshot(p.Id, sl));
                    }
            }
            long mature = 0, land = fam.LandValue;
            foreach (var parcel in fam.Land)
                mature += Fixed.Ratio(Math2.MinInt(year - parcel.YearBought, dd.File.Status.LandMaturityYears), Math2.MaxInt(1, dd.File.Status.LandMaturityYears)).MulRound(parcel.Farthings);
            var fl = DynastySystem.FlowsOf(data, s, fam, year);
            var drivers = new List<StatusDriverSnapshot>();
            void Add(string what, Fixed v) { long m = v.MulRound(1000); if (m != 0) drivers.Add(new StatusDriverSnapshot(what, m)); }
            Add("land", fl.Land); Add("house", fl.House); Add("schooling", fl.Schooling); Add("office", fl.Office); Add("titles", fl.Titles);
            Add("fortune", fl.Wealth); Add("character", fl.Character);
            Add("decay", -(fl.BaseDecayRate * fam.Status));
            Add("trade", -(fl.TradeDecayRate * fam.Status));
            long trend = drivers.Sum(d => d.MilliPerYear);
            string house = fam.HouseStarted < 0 ? "none" : year - fam.HouseStarted >= dd.File.Status.CountryHouseBuildYears ? "built" : "building";
            list.Add(new FamilySnapshot(fam.Id, surname, firm ? s.Firms[fam.Firm].Id : null, fam.Class.ToString(), fam.Denomination.ToString(),
                fam.Status.MulRound(1000), Pm(fam.Sigma), Pm(fam.WealthRank),
                firm ? StatusQuery.Rank(data, s, fam.Firm).ToString() : fam.Title >= 2 ? "Peer" : fam.Title == 1 ? "Baronet" : fam.Magistrate ? "Magistrate" : "None",
                fam.Magistrate, fam.Title, fam.Seats, land, land <= 0 ? 0 : mature * 1000 / land, house, fam.LastLandRent, fam.LastPatronage,
                fam.Head >= 0 ? fam.Head : null, fam.KnowHow.Select(Pm).ToArray(),
                firm ? Productivity.FrontierIndustries(data, s, fam.Firm) : 0,
                firm ? Pm(StatusQuery.CreditMultiplier(data, s, fam.Firm)) : 1000,
                Pm(DynastySystem.VisibleTrade(data, s, fam)), fam.Extinct, members, sils, suitors, drivers, trend,
                DynastySystem.DrawingsPerYear(data, s, fam), fam.GamblingLastYear,
                firm ? Pm(StatusQuery.RetrofitCostFactor(data, s, fam.Firm)) : 1000,
                firm ? StatusQuery.EarlyAccessYears(data, s, fam.Firm) : 0, kin, Seat(dd.File.Seats, fam))
            {
                HeirId = !fam.Extinct && DynastySystem.Heir(st, fam) is int h && h >= 0 ? h : null,
                Succession = firm && !fam.Extinct && fam.Head >= 0
                    ? DynastySystem.SuccessionLine(data, s, fam, fam.Head, year).Take(5)
                        .Select(x => new SuccessorSnapshot(x.Person.Id, DynastySystem.FullName(dd, s, x.Person), RankName(x.Rank))).ToList()
                    : Array.Empty<SuccessorSnapshot>(),
                NextJanuary = marketYear,
            });
        }
        return list;
    }

    private static string RankName(int r) => r switch { 0 => "son", 1 => "man", 2 => "widow", 3 => "adult", _ => "minor" };

    private static LearningSnapshot Learning(GameData data, WorldState s, FamilyState fam, Person p, int jan)
    {
        var dd = data.Dynasty!;
        var st = s.Dynasty;
        var kh = dd.File.KnowHow;
        int age = p.Age(jan);
        var practise = new List<string>();
        if (age >= dd.File.Demography.AdultAge)
        {
            if (p.Manages >= 0)
            {
                var b = s.Buildings.FirstOrDefault(x => x.Id == p.Manages);
                if (b is not null && dd.IndustryOfBuildingType[b.Type] is int n && n >= 0) practise.Add(dd.Industries[n].Id);
            }
            else if (fam.Head == p.Id) practise.AddRange(DynastySystem.HeadIndustries(data, s, fam).Select(n => dd.Industries[n].Id));
            else if (p.Male && p.Family == p.BirthFamily && DynastySystem.HeadIndustries(data, s, fam) is { Count: > 0 } hi) practise.Add(dd.Industries[hi[0]].Id);
        }
        bool learner = age >= kh.TeachFromAge && age <= kh.TeachToAge && p.Education != EducationKind.School;
        var teacher = new long[dd.IndustryCount];
        if (learner)
            for (int n = 0; n < dd.IndustryCount; n++)
            {
                Fixed t = Fixed.Zero;
                if (p.Father >= 0 && st.People[p.Father].Alive) t = Fixed.Max(t, st.People[p.Father].KnowHow[n]);
                if (p.Mother >= 0 && st.People[p.Mother].Alive) t = Fixed.Max(t, st.People[p.Mother].KnowHow[n]);
                if (p.Education == EducationKind.Works && (p.ApprenticeIndustry < 0 || p.ApprenticeIndustry == n)) t = Fixed.Max(t, fam.KnowHow[n]);
                teacher[n] = Pm(t);
            }
        long[] Arr(Fixed[] a) => a.Length == 0 ? new long[dd.IndustryCount] : a.Select(Pm).ToArray();
        return new LearningSnapshot(practise.ToArray(), learner, teacher, Arr(p.PracticedLastYear), Arr(p.TaughtLastYear), Arr(p.DecayedLastYear),
            p.LearnYear >= 0 ? p.LearnYear : null);
    }

    private static int? LeavesYear(GameData data, WorldState s, FamilyState fam, Person p, int jan)
    {
        int depart = data.Dynasty!.File.Demography.DepartAge;
        for (int y = jan; y <= jan + depart; y++) if (DynastySystem.WouldDepart(data, s, fam, p, y)) return y;
        return null;
    }

    private static PersonSnapshot Person(GameData data, WorldState s, FamilyState fam, Person p, int year, int marketYear, string? roleOverride = null)
    {
        var dd = data.Dynasty!;
        var st = s.Dynasty;
        string role;
        var spouse = p.Spouse >= 0 ? st.People[p.Spouse] : null;
        if (fam.Head == p.Id) role = "head";
        else if (p.Family != fam.Index) role = "son-in-law";
        else if (spouse != null && fam.Head == spouse.Id) role = "wife";
        else if (spouse != null && !spouse.Alive && p.BirthFamily != fam.Index) role = "widow";
        else if (p.BirthFamily != fam.Index) role = p.Male ? "member" : "daughter-in-law";
        else role = p.Male ? "son" : "daughter";
        if (roleOverride != null) role = roleOverride;
        string? ind = p.ApprenticeIndustry >= 0 ? dd.Industries[p.ApprenticeIndustry].Id : null;
        return new PersonSnapshot(p.Id, DynastySystem.FullName(dd, s, p), p.Male, p.DeathYear >= 0 ? p.DeathYear - p.BirthYear : p.Age(year), role,
            spouse != null && spouse.Alive ? spouse.Id : null, spouse != null && spouse.Alive ? DynastySystem.FullName(dd, s, spouse) : null,
            spouse != null && spouse.Alive ? DynastySystem.Surname(dd, s, st.Families[spouse.BirthFamily]) : null,
            p.KnowHow.Select(Pm).ToArray(), p.Education.ToString().ToLowerInvariant(), ind, p.Schooled, p.Manages >= 0 ? p.Manages : null,
            p.Family == fam.Index ? 1000 : Pm(p.Lambda), p.Held, Marriage.Eligible(dd, st, p, marketYear), p.Jointure,
            DynastySystem.Surname(dd, s, st.Families[p.BirthFamily]), TraitIds(dd, p),
            p.Father >= 0 ? p.Father : null, p.Mother >= 0 ? p.Mother : null, p.DeathYear >= 0 ? p.DeathYear : null)
        {
            Learning = p.Alive && p.Family == fam.Index && roleOverride is null ? Learning(data, s, fam, p, marketYear) : null,
            LeavesInJanuary = p.Alive && p.Family == fam.Index && DynastySystem.WouldDepart(data, s, fam, p, marketYear),
            LeavesYear = p.Alive && p.Family == fam.Index ? LeavesYear(data, s, fam, p, marketYear) : null,
        };
    }

    private static SeatSnapshot? Seat(SeatsDef sd, FamilyState fam)
    {
        if (fam.SeatCounty < 0 || fam.SeatCounty >= sd.Counties.Count) return null;
        var c = sd.Counties[fam.SeatCounty];
        return new SeatSnapshot(Seats.Name(sd, fam.SeatName), c.Id, c.Name, c.X + fam.SeatDx, c.Y + fam.SeatDy);
    }

    /// <summary>Trait ids in data order (names and descriptions are in dynasty.json, which the client reads).</summary>
    private static string[] TraitIds(DynastyData dd, Person p)
    {
        var list = new List<string>();
        for (int i = 0; i < dd.Traits.Length; i++) if (p.Has(i)) list.Add(dd.Traits[i].Def.Id);
        return list.ToArray();
    }
}
