using IRGuild.Sim.Numerics;
using IRGuild.Sim.Random;

namespace IRGuild.Sim.Dynasty;

public enum EducationKind { None, School, Works }

/// <summary>A person in any family. Ids are dense (person i has Id i), so the list is also canonical order.</summary>
public sealed class Person
{
    public required int Id { get; init; }
    /// <summary>Family the person belongs to now (a bride moves to her husband's family).</summary>
    public int Family { get; internal set; }
    public required int BirthFamily { get; init; }
    public required bool Male { get; init; }
    public required int BirthYear { get; init; }
    public required int NameIndex { get; init; }
    public int DeathYear { get; internal set; } = -1;
    public int Spouse { get; internal set; } = -1;
    public int Father { get; init; } = -1;
    public int Mother { get; init; } = -1;
    public required Fixed[] KnowHow { get; init; }
    public EducationKind Education { get; internal set; }
    public int ApprenticeIndustry { get; internal set; } = -1;
    public bool Schooled { get; internal set; }
    /// <summary>Building id this person manages (-1 = none).</summary>
    public long Manages { get; internal set; } = -1;
    /// <summary>For a husband: how much of his wife's birth family's value he internalises (son-in-law lambda).</summary>
    public Fixed Lambda { get; internal set; }
    public Fixed LambdaPenalty { get; internal set; }
    /// <summary>Surplus of the marriage when made (raises a son-in-law's loyalty).</summary>
    public Fixed MatchSurplus { get; internal set; }
    /// <summary>Annual jointure owed to this person as a widow (set at her wedding), farthings.</summary>
    public long Jointure { get; internal set; }
    /// <summary>Kept out of the marriage market by the family council.</summary>
    public bool Held { get; internal set; }
    public int MarriedYear { get; internal set; } = -1;

    /// <summary>Year a younger son (with wife and children) left to make his own way: Church, Army, law, colonies (-1 = never).</summary>
    public int LeftYear { get; internal set; } = -1;

    /// <summary>Character traits: bit i = DynastyData.Traits[i]. Drawn at birth (ADR-013 addendum "Character traits").</summary>
    public ulong Traits { get; internal set; }
    public bool Has(int trait) => trait >= 0 && (Traits & (1UL << trait)) != 0;

    /// <summary>Present in the model: neither dead nor gone.</summary>
    public bool Alive => DeathYear < 0 && LeftYear < 0;

    /// <summary>Last January's know-how change per industry (ADR-040), members of non-AI firm families only (empty otherwise):
    /// gained by practice, gained by being taught, lost to disuse (a positive amount).</summary>
    public Fixed[] PracticedLastYear { get; internal set; } = Array.Empty<Fixed>();
    public Fixed[] TaughtLastYear { get; internal set; } = Array.Empty<Fixed>();
    public Fixed[] DecayedLastYear { get; internal set; } = Array.Empty<Fixed>();
    /// <summary>Year of the January those three arrays describe (−1 = none yet).</summary>
    public int LearnYear { get; internal set; } = -1;
    public int Age(int year) => year - BirthYear;

    internal Person Clone() => new()
    {
        Id = Id, Family = Family, BirthFamily = BirthFamily, Male = Male, BirthYear = BirthYear, NameIndex = NameIndex, DeathYear = DeathYear,
        Spouse = Spouse, Father = Father, Mother = Mother, KnowHow = (Fixed[])KnowHow.Clone(), Education = Education,
        ApprenticeIndustry = ApprenticeIndustry, Schooled = Schooled, Manages = Manages, Lambda = Lambda, LambdaPenalty = LambdaPenalty,
        MatchSurplus = MatchSurplus, Jointure = Jointure, Held = Held, MarriedYear = MarriedYear, LeftYear = LeftYear, Traits = Traits,
        PracticedLastYear = (Fixed[])PracticedLastYear.Clone(), TaughtLastYear = (Fixed[])TaughtLastYear.Clone(),
        DecayedLastYear = (Fixed[])DecayedLastYear.Clone(), LearnYear = LearnYear,
    };
}

public readonly record struct LandParcel(long Farthings, int YearBought);

/// <summary>A dynasty. Families 0..FirmCount-1 back the firms (same index); the rest are background families.</summary>
public sealed class FamilyState
{
    public required int Index { get; init; }
    public required string Id { get; init; }
    public required int SurnameIndex { get; init; }
    /// <summary>Firm index, or -1 for a background family.</summary>
    public required int Firm { get; init; }
    public SocialClass Class { get; internal set; }
    public Denomination Denomination { get; internal set; }
    public Fixed Status { get; internal set; }
    /// <summary>Positional status: percentile rank of Status among living families, in [0, 1].</summary>
    public Fixed Sigma { get; internal set; }
    /// <summary>Wealth rank among living families in [0, 1] (the w of the marriage surplus).</summary>
    public Fixed WealthRank { get; internal set; }
    /// <summary>Background families' notional wealth (firm families use firm cash and assets).</summary>
    public long Wealth { get; internal set; }
    public List<LandParcel> Land { get; internal set; } = new();
    /// <summary>Year the country house was begun (-1 none). Counts once built.</summary>
    public int HouseStarted { get; internal set; } = -1;
    public int Head { get; internal set; } = -1;
    public bool Extinct { get; internal set; }
    public bool Magistrate { get; internal set; }
    /// <summary>0 none, 1 baronet, 2 peer.</summary>
    public int Title { get; internal set; }
    /// <summary>Parliamentary seats the family holds (set by the politics module).</summary>
    public int Seats { get; internal set; }
    /// <summary>Best know-how per industry among adult members (sons-in-law discounted). Recomputed annually and on appointments.</summary>
    public required Fixed[] KnowHow { get; init; }
    public long LastPatronage { get; internal set; }
    public long LastLandRent { get; internal set; }
    /// <summary>Last year's gambling result (won &gt; 0, lost &lt; 0), farthings.</summary>
    public long GamblingLastYear { get; internal set; }
    /// <summary>Country seat (Seats.cs): county index into seats.counties, or -1 until the family first holds land or a house.</summary>
    public int SeatCounty { get; internal set; } = -1;
    /// <summary>Generated seat name code (stem, ending, kind).</summary>
    public int SeatName { get; internal set; }
    /// <summary>Offset of the seat from its county point, map units.</summary>
    public int SeatDx { get; internal set; }
    public int SeatDy { get; internal set; }

    public long LandValue { get { long v = 0; foreach (var p in Land) v += p.Farthings; return v; } }

    internal FamilyState Clone() => new()
    {
        Index = Index, Id = Id, SurnameIndex = SurnameIndex, Firm = Firm, Class = Class, Denomination = Denomination, Status = Status,
        Sigma = Sigma, WealthRank = WealthRank, Wealth = Wealth, Land = new List<LandParcel>(Land), HouseStarted = HouseStarted, Head = Head,
        Extinct = Extinct, Magistrate = Magistrate, Title = Title, Seats = Seats, KnowHow = (Fixed[])KnowHow.Clone(),
        LastPatronage = LastPatronage, LastLandRent = LastLandRent, GamblingLastYear = GamblingLastYear,
        SeatCounty = SeatCounty, SeatName = SeatName, SeatDx = SeatDx, SeatDy = SeatDy,
    };
}

/// <summary>A marriage the family council has proposed; settled at the next January market.</summary>
public readonly record struct Proposal(int Person, int Candidate, long Portion);

/// <summary>All dynasty state. Lives in WorldState.Dynasty, cloned and hashed with it.</summary>
/// <summary>A manager hired from outside the family for his know-how (ADR-036). Building = the works he runs, −1 while unplaced.</summary>
public sealed class ExpertHire
{
    public long Id { get; init; }
    public int Firm { get; init; }
    /// <summary>The town he was hired in (his pool).</summary>
    public int City { get; init; }
    public int Industry { get; init; }
    /// <summary>Tier of the works he was poached from (his know-how and salary follow from it).</summary>
    public int Tier { get; init; }
    public Fixed KnowHow { get; init; }
    public long SalaryPerMonth { get; init; }
    public int HiredYear { get; init; }
    public long Building { get; internal set; } = -1;
    internal ExpertHire Clone() => (ExpertHire)MemberwiseClone();
}

public sealed class DynastyState
{
    /// <summary>Hired expert managers of every firm (ADR-036), in hiring order.</summary>
    public List<ExpertHire> Experts { get; private set; } = new();
    public List<FamilyState> Families { get; private set; } = new();
    public List<Person> People { get; private set; } = new();
    public List<Proposal> Proposals { get; private set; } = new();
    /// <summary>Accumulated title creations not yet awarded, per title in data order.</summary>
    public Fixed[] TitleBacklog { get; private set; } = Array.Empty<Fixed>();
    internal Rng Demography { get; private set; } = null!;
    internal Rng Market { get; private set; } = null!;
    internal Rng Spawn { get; private set; } = null!;
    public bool Enabled { get; private set; }

    /// <summary>Derived: building id → appointee's person id. Not state (rebuilt from People.Manages), so not hashed.</summary>
    private Dictionary<long, int>? _appointees;

    internal void SetManages(Person p, long buildingId)
    {
        p.Manages = buildingId;
        _appointees = null;
    }

    internal int AppointeeOf(long buildingId)
    {
        if (_appointees is null)
        {
            _appointees = new Dictionary<long, int>();
            foreach (var p in People) if (p.Alive && p.Manages >= 0) _appointees[p.Manages] = p.Id;
        }
        return _appointees.TryGetValue(buildingId, out int id) ? id : -1;
    }
    public int LastAnnualYear { get; internal set; } = -1;

    internal static DynastyState Disabled() => new();

    internal static DynastyState Create(ulong seed, int titles) => new()
    {
        Enabled = true, TitleBacklog = new Fixed[titles], Seed = seed,
        Demography = Rng.ForSubsystem(seed, "dynasty-demography"),
        Market = Rng.ForSubsystem(seed, "dynasty-marriage"),
        Spawn = Rng.ForSubsystem(seed, "dynasty-spawn"),
    };

    /// <summary>The game seed (constant; keys side streams such as traits). Hashed via WorldState.Seed.</summary>
    internal ulong Seed { get; init; }

    internal DynastyState Clone() => new()
    {
        Seed = Seed,
        Enabled = Enabled, LastAnnualYear = LastAnnualYear,
        Families = Families.Select(f => f.Clone()).ToList(),
        People = People.Select(p => p.Clone()).ToList(),
        Proposals = new List<Proposal>(Proposals),
        Experts = Experts.Select(e => e.Clone()).ToList(),
        TitleBacklog = (Fixed[])TitleBacklog.Clone(),
        Demography = Demography?.Clone()!, Market = Market?.Clone()!, Spawn = Spawn?.Clone()!,
    };

    public FamilyState? OfFirm(int firm) => Enabled && firm >= 0 && firm < Families.Count && Families[firm].Firm == firm ? Families[firm] : null;

    /// <summary>Living members of a family (current family), in id order.</summary>
    public IEnumerable<Person> Members(int family)
    {
        foreach (var p in People) if (p.Alive && p.Family == family) yield return p;
    }

    /// <summary>Husbands of the family's living daughters (born into it, married out): its sons-in-law.</summary>
    public IEnumerable<Person> SonsInLaw(int family)
    {
        foreach (var p in People)
            if (p.Alive && p.Male && p.Spouse >= 0 && People[p.Spouse].BirthFamily == family && People[p.Spouse].Family != family
                && p.Family != family)
                yield return p;
    }

    /// <summary>
    /// Hash every field in canonical order. Called from StateHasher.
    /// </summary>
    internal void Hash(Action<long> w, Action<ulong> u)
    {
        w(Enabled ? 1 : 0);
        if (!Enabled) return;
        w(LastAnnualYear);
        w(Families.Count);
        foreach (var f in Families)
        {
            w(f.Index); u(Hashing.Fnv1a.Hash64(f.Id)); w(f.SurnameIndex); w(f.Firm); w((long)f.Class); w((long)f.Denomination);
            w(f.Status.Raw); w(f.Sigma.Raw); w(f.WealthRank.Raw); w(f.Wealth); w(f.Land.Count);
            foreach (var l in f.Land) { w(l.Farthings); w(l.YearBought); }
            w(f.HouseStarted); w(f.Head); w(f.Extinct ? 1 : 0); w(f.Magistrate ? 1 : 0); w(f.Title); w(f.Seats);
            foreach (var k in f.KnowHow) w(k.Raw);
            w(f.LastPatronage); w(f.LastLandRent); w(f.GamblingLastYear);
            w(f.SeatCounty); w(f.SeatName); w(f.SeatDx); w(f.SeatDy);
        }
        w(People.Count);
        foreach (var p in People)
        {
            w(p.Id); w(p.Family); w(p.BirthFamily); w(p.Male ? 1 : 0); w(p.BirthYear); w(p.NameIndex); w(p.DeathYear); w(p.Spouse);
            w(p.Father); w(p.Mother); foreach (var k in p.KnowHow) w(k.Raw);
            w((long)p.Education); w(p.ApprenticeIndustry); w(p.Schooled ? 1 : 0); w(p.Manages); w(p.Lambda.Raw); w(p.LambdaPenalty.Raw);
            w(p.MatchSurplus.Raw); w(p.Jointure); w(p.Held ? 1 : 0); w(p.MarriedYear); w(p.LeftYear); u(p.Traits);
            w(p.LearnYear); w(p.PracticedLastYear.Length);
            foreach (var k in p.PracticedLastYear) w(k.Raw);
            foreach (var k in p.TaughtLastYear) w(k.Raw);
            foreach (var k in p.DecayedLastYear) w(k.Raw);
        }
        w(Proposals.Count);
        foreach (var x in Proposals) { w(x.Person); w(x.Candidate); w(x.Portion); }
        foreach (var t in TitleBacklog) w(t.Raw);
        w(Experts.Count);
        foreach (var e in Experts) { w(e.Id); w(e.Firm); w(e.City); w(e.Industry); w(e.Tier); w(e.KnowHow.Raw); w(e.SalaryPerMonth); w(e.HiredYear); w(e.Building); }
        u(Demography.State); u(Market.State); u(Spawn.State);
    }
}
