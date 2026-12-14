using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Dynasty;

/// <summary>
/// Complexity tiers and the build gate (ADR-036). Every works type has a tier (buildings.json) and an industry (dynasty.json).
/// A house may build a works of tier t only with know-how ≥ θ_t in its industry, from the family (the best adult member, sons-in-law
/// discounted), related industries (spillover, capped, never enough for the top tier) or a hired expert manager, who then runs
/// that works. Each top-tier works must also have its own qualified manager: a qualified head covers HeadTopTierWorks of them,
/// every other qualified adult of the family one, every expert one. Pure functions of state except Hire/Release/Place.
/// Background houses have no firm and never build, so the gate does not touch them.
/// </summary>
public static class Experience
{
    public static bool On(GameData data, WorldState s) => data.Dynasty is { Tiers: true } && s.Dynasty.Enabled;

    public static Fixed Threshold(DynastyData dd, int tier) => DynastyData.F(dd.File.KnowHow.TierThresholds[tier - 1]);
    public static Fixed Ceiling(DynastyData dd, int tier) => DynastyData.F(dd.File.KnowHow.TierCeilings[tier - 1]);
    private static int Top(DynastyData dd) => 3;

    /// <summary>Know-how the family draws from related industries (complements), capped. Also reports which industry gives it.</summary>
    public static Fixed Spillover(DynastyData dd, FamilyState fam, int n, out int from)
    {
        from = -1;
        Fixed best = Fixed.Zero;
        for (int j = 0; j < dd.IndustryCount; j++)
            if (j != n && dd.Complement[n, j] > Fixed.Zero && fam.KnowHow[j] > best) { best = fam.KnowHow[j]; from = j; }
        var kh = dd.File.KnowHow;
        return Fixed.Min(DynastyData.F(kh.SpilloverCap), best * DynastyData.F(kh.SpilloverShare));
    }

    /// <summary>The family's know-how for the gate of a tier: own best, plus spillover below the top tier.</summary>
    public static Fixed FamilyGateKnowHow(DynastyData dd, FamilyState fam, int n, int tier, out Fixed spill)
    {
        spill = tier >= Top(dd) ? Fixed.Zero : Spillover(dd, fam, n, out _);
        return Fixed.Min(Fixed.One, fam.KnowHow[n] + spill);
    }

    /// <summary>Top-tier works the family's own people can run in this industry: HeadTopTierWorks for a qualified head, one per
    /// other qualified adult member or son-in-law.</summary>
    public static int FamilyTopSlots(GameData data, WorldState s, FamilyState fam, int n)
    {
        var dd = data.Dynasty!;
        var st = s.Dynasty;
        Fixed need = Threshold(dd, Top(dd));
        int year = s.Year(data), adult = dd.File.Demography.AdultAge, slots = 0;
        foreach (var p in st.Members(fam.Index))
        {
            if (p.Age(year) < adult || p.KnowHow[n] < need) continue;
            if (p.Id == fam.Head) slots += dd.File.KnowHow.HeadTopTierWorks;
            else if (p.Male) slots++;
        }
        foreach (var p in st.SonsInLaw(fam.Index))
            if (p.Age(year) >= adult && p.KnowHow[n] >= need && !DynastySystem.IsHeadOfOwnFamily(st, p)) slots++;
        return slots;
    }

    /// <summary>The firm's top-tier works in this industry that no qualified expert runs (they draw on the family's slots).</summary>
    public static int TopTierWorksOnFamily(GameData data, WorldState s, int firm, int n)
    {
        var dd = data.Dynasty!;
        Fixed need = Threshold(dd, Top(dd));
        int c = 0;
        foreach (var b in s.Buildings)
        {
            if (b.Firm != firm || dd.IndustryOfBuildingType[b.Type] != n || data.BuildingTypes[b.Type].Tier < Top(dd)) continue;
            if (ExpertAt(s, b) is { } e && e.KnowHow >= need) continue;
            c++;
        }
        return c;
    }

    public static ExpertHire? ExpertAt(WorldState s, Building b)
    {
        foreach (var e in s.Dynasty.Experts) if (e.Building == b.Id && e.Firm == b.Firm) return e;
        return null;
    }

    /// <summary>The firm's best unplaced expert in this industry with at least this know-how (ties: earliest hired).</summary>
    public static ExpertHire? FreeExpert(WorldState s, int firm, int n, Fixed need)
    {
        ExpertHire? best = null;
        foreach (var e in s.Dynasty.Experts)
            if (e.Firm == firm && e.Industry == n && e.Building < 0 && e.KnowHow >= need && (best is null || e.KnowHow > best.KnowHow)) best = e;
        return best;
    }

    /// <summary>Result of the build gate. Via: "family", "related" (spillover was needed), "expert" or "none".</summary>
    public readonly record struct Gate(bool Ok, int Tier, int Industry, Fixed Need, Fixed Have, Fixed Spill, string Via, ExpertHire? UseExpert,
        int TopSlots, int TopUsed, string? Reason);

    public static Gate Check(GameData data, WorldState s, int firm, int type)
    {
        var dd = data.Dynasty;
        var bt = data.BuildingTypes[type];
        var fam = On(data, s) ? s.Dynasty.OfFirm(firm) : null;
        if (dd is null || fam is null) return new Gate(true, bt.Tier, -1, Fixed.Zero, Fixed.One, Fixed.Zero, "family", null, 0, 0, null);
        int n = dd.IndustryOfBuildingType[type], tier = bt.Tier;
        Fixed need = Threshold(dd, tier);
        Fixed have = FamilyGateKnowHow(dd, fam, n, tier, out var spill);
        string ind = dd.Industries[n].Name.ToLowerInvariant();
        string via = have >= need ? (fam.KnowHow[n] >= need ? "family" : "related") : "none";
        if (tier < Top(dd))
        {
            if (have >= need) return new Gate(true, tier, n, need, have, spill, via, null, 0, 0, null);
            var e = FreeExpert(s, firm, n, need);
            if (e != null) return new Gate(true, tier, n, need, have, spill, "expert", e, 0, 0, null);
            return new Gate(false, tier, n, need, have, spill, "none", null, 0, 0,
                $"{Art(bt.Name)} {bt.Name} needs {ind} know-how of {Pm(need)}; the family has {Pm(have)}"
                + (spill > Fixed.Zero ? $" (with {Pm(spill)} from related trades)" : "")
                + ". Run simpler works in the trade, or hire a manager who knows it.");
        }
        int slots = have >= need ? FamilyTopSlots(data, s, fam, n) : 0;
        int used = TopTierWorksOnFamily(data, s, firm, n);
        if (slots > used) return new Gate(true, tier, n, need, have, spill, "family", null, slots, used, null);
        var ex = FreeExpert(s, firm, n, need);
        if (ex != null) return new Gate(true, tier, n, need, have, spill, "expert", ex, slots, used, null);
        string why = have < need
            ? $"{Art(bt.Name)} {bt.Name} is top-tier work: it needs {ind} know-how of {Pm(need)} and the family has {Pm(have)}. Climb through simpler works in the trade, or hire a manager from such a works."
            : $"Every top-tier {ind} works needs its own manager who knows the trade, and all {slots} the family can spare are in use. Hire a manager, or bring on a son or son-in-law.";
        return new Gate(false, tier, n, need, have, spill, "none", null, slots, used, why);
    }

    private static string Pm(Fixed k) => (k.MulRound(100) / 100m).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
    private static string Art(string noun) { var a = Systems.FirmActions.Article(noun); return char.ToUpperInvariant(a[0]) + a[1..]; }

    // -----------------------------------------------------------------------------------------------------------------
    // Expert managers
    // -----------------------------------------------------------------------------------------------------------------

    public static bool ExpertsOn(GameData data, WorldState s) => On(data, s) && data.Dynasty!.File.Experts.KnowHowByTier.Count == 3;

    public static Fixed ExpertKnowHow(DynastyData dd, int tier) => DynastyData.F(dd.File.Experts.KnowHowByTier[tier - 1]);

    public static long ExpertSalary(DynastyData dd, Fixed k)
    {
        var x = dd.File.Experts;
        return (Fixed.One + DynastyData.F(x.SalaryQuadratic) * k * k).MulRound(x.SalaryBasePerMonthFarthings);
    }

    /// <summary>Managers of this tier and industry that a firm can still hire in the town: PerWorks for each works of that tier
    /// there run by another house, or by this firm for at least OwnWorksTrainYears (it takes years to bring on a manager of
    /// one's own), less those already hired out of the town.</summary>
    public static int Available(GameData data, WorldState s, int city, int n, int tier, int firm)
    {
        var dd = data.Dynasty!;
        long train = (long)dd.File.Experts.OwnWorksTrainYears * GameClock.DaysPerYear;
        int works = 0, hired = 0;
        foreach (var b in s.Buildings)
            if (b.City == city && dd.IndustryOfBuildingType[b.Type] == n && data.BuildingTypes[b.Type].Tier == tier
                && (b.Firm != firm || s.Tick - b.BuiltTick >= train)) works++;
        foreach (var e in s.Dynasty.Experts) if (e.City == city && e.Industry == n && e.Tier == tier) hired++;
        return Math2.MaxInt(0, works * dd.File.Experts.PerWorks - hired);
    }

    /// <summary>The best tier with a manager free in the town (0 if none), at or above minTier.</summary>
    public static int BestAvailableTier(GameData data, WorldState s, int city, int n, int firm, int minTier = 1)
    {
        for (int t = 3; t >= Math2.MaxInt(1, minTier); t--) if (Available(data, s, city, n, t, firm) > 0) return t;
        return 0;
    }

    public static ExpertHire? Hire(GameData data, WorldState s, int firm, int city, int n, int tier, out string? error)
    {
        error = null;
        var dd = data.Dynasty!;
        if (!ExpertsOn(data, s)) { error = "no managers can be hired in this game."; return null; }
        if (s.Dynasty.OfFirm(firm) is null) { error = "no such family."; return null; }
        if (tier == 0) tier = BestAvailableTier(data, s, city, n, firm);
        if (tier is < 1 or > 3 || Available(data, s, city, n, tier, firm) <= 0)
        {
            error = $"no one in {data.Cities[city].Name} has run {(tier >= 1 ? $"tier-{tier} " : "")}{dd.Industries[n].Name.ToLowerInvariant()} works to be hired away.";
            return null;
        }
        Fixed k = ExpertKnowHow(dd, tier);
        var e = new ExpertHire
        {
            Id = s.NextEntityId++, Firm = firm, City = city, Industry = n, Tier = tier, KnowHow = k,
            SalaryPerMonth = ExpertSalary(dd, k), HiredYear = s.Year(data),
        };
        s.Dynasty.Experts.Add(e);
        return e;
    }

    public static void Release(WorldState s, ExpertHire e) => s.Dynasty.Experts.Remove(e);

    /// <summary>Weekly: pay every expert his slice (booked on the works he runs, else on the firm), and unplace those whose works
    /// is gone. Bankrupt firms' experts leave.</summary>
    public static void PaySalaries(GameData data, WorldState s, int week)
    {
        if (!On(data, s) || s.Dynasty.Experts.Count == 0) return;
        s.Dynasty.Experts.RemoveAll(e => s.Firms[e.Firm].Bankrupt);
        foreach (var e in s.Dynasty.Experts)
        {
            Building? b = null;
            if (e.Building >= 0)
            {
                foreach (var x in s.Buildings) if (x.Id == e.Building) { b = x; break; }
                if (b is null || b.Firm != e.Firm) { e.Building = -1; b = null; }
            }
            long pay = GameClock.Slice(e.SalaryPerMonth, week, GameClock.WeeksPerMonth);
            var f = s.Firms[e.Firm];
            f.Cash -= pay;
            f.WagesThisMonth += pay;
            if (b is not null)
            {
                b.Book(Building.Acct.Wages, pay);
                b.Book(Building.Acct.Expert, pay);
                b.ProfitThisMonth -= pay; // the works' own profit carries its manager's salary (experts serve non-AI houses only)
            }
        }
    }

    /// <summary>Annual: each family head learns from the experts his firm employs, towards their know-how.</summary>
    internal static void Teach(GameData data, WorldState s)
    {
        if (!ExpertsOn(data, s)) return;
        var dd = data.Dynasty!;
        Fixed rate = DynastyData.F(dd.File.Experts.TeachPerYear);
        foreach (var e in s.Dynasty.Experts)
        {
            var fam = s.Dynasty.OfFirm(e.Firm);
            if (fam is null || fam.Head < 0) continue;
            var head = s.Dynasty.People[fam.Head];
            if (head.Alive && head.KnowHow[e.Industry] < e.KnowHow) head.KnowHow[e.Industry] += rate * (e.KnowHow - head.KnowHow[e.Industry]);
        }
    }

    /// <summary>Practice ceiling for someone running (or, as head, overseeing) the firm's works in industry n: the ceiling of the
    /// highest tier the firm runs there; 1 for industries without works types or for houses without a firm.</summary>
    internal static Fixed PracticeCeiling(GameData data, WorldState s, FamilyState fam, int n, long managesBuilding)
    {
        var dd = data.Dynasty!;
        if (!dd.Tiers || fam.Firm < 0 || dd.Industries[n].BuildingTypes.Count == 0) return Fixed.One;
        int tier = 0;
        foreach (var b in s.Buildings)
        {
            if (b.Firm != fam.Firm || dd.IndustryOfBuildingType[b.Type] != n) continue;
            if (managesBuilding >= 0 && b.Id != managesBuilding) continue;
            tier = Math2.MaxInt(tier, data.BuildingTypes[b.Type].Tier);
        }
        return tier == 0 ? Fixed.One : Ceiling(dd, tier);
    }

    /// <summary>Learning-by-doing rate for a family running `works` works in the industry: base + extra per further works, capped.</summary>
    internal static Fixed LearnRate(DynastyData dd, int works)
    {
        var kh = dd.File.KnowHow;
        Fixed r = DynastyData.F(kh.LearnByDoingPerYear);
        if (!dd.Tiers || works <= 1) return r;
        return Fixed.Min(DynastyData.F(kh.LearnByDoingMax), r + DynastyData.F(kh.LearnPerExtraWorks) * Fixed.FromInt(works - 1));
    }

    internal static int WorksIn(GameData data, WorldState s, int firm, int n)
    {
        int c = 0;
        if (firm < 0) return 0;
        foreach (var b in s.Buildings) if (b.Firm == firm && data.Dynasty!.IndustryOfBuildingType[b.Type] == n) c++;
        return c;
    }
}

/// <summary>
/// What a (non-AI) house can build and why (ADR-036), for the build list, the family tab and the hire-manager panel.
/// Know-how values are per mille. Spec: docs/specs/experience-tiers.md.
/// </summary>
public sealed record ExperienceSnapshot(string Firm, IReadOnlyList<IndustryKnowHowSnapshot> Industries, IReadOnlyList<BuildGateSnapshot> Build,
    IReadOnlyList<ExpertSnapshot> Experts, IReadOnlyList<ExpertPoolSnapshot> Pool)
{
    internal static IReadOnlyList<ExperienceSnapshot>? All(GameData data, WorldState s)
    {
        if (!Experience.On(data, s)) return null;
        var dd = data.Dynasty!;
        var list = new List<ExperienceSnapshot>();
        foreach (var f in s.Firms)
        {
            if (f.IsAi || s.Dynasty.OfFirm(f.Index) is not { } fam) continue;
            var inds = new List<IndustryKnowHowSnapshot>();
            for (int n = 0; n < dd.IndustryCount; n++)
            {
                Fixed spill = Experience.Spillover(dd, fam, n, out int from);
                bool works = dd.Industries[n].BuildingTypes.Count > 0;
                inds.Add(new IndustryKnowHowSnapshot(dd.Industries[n].Id, dd.Industries[n].Name, fam.KnowHow[n].MulRound(1000), spill.MulRound(1000),
                    from >= 0 ? dd.Industries[from].Id : null, Experience.PracticeCeiling(data, s, fam, n, -1).MulRound(1000),
                    works ? Experience.FamilyTopSlots(data, s, fam, n) : 0, works ? Experience.TopTierWorksOnFamily(data, s, f.Index, n) : 0,
                    Experience.WorksIn(data, s, f.Index, n), Experience.LearnRate(dd, Experience.WorksIn(data, s, f.Index, n)).MulRound(1000)));
            }
            var build = new List<BuildGateSnapshot>();
            for (int t = 0; t < data.BuildingTypes.Count; t++)
            {
                var g = Experience.Check(data, s, f.Index, t);
                build.Add(new BuildGateSnapshot(data.BuildingTypes[t].Id, g.Tier, dd.Industries[g.Industry].Id, g.Ok, g.Need.MulRound(1000), g.Have.MulRound(1000),
                    g.Spill.MulRound(1000), g.Via, g.UseExpert?.Id, g.TopSlots, g.TopUsed, g.Reason));
            }
            var experts = s.Dynasty.Experts.Where(e => e.Firm == f.Index).Select(e => new ExpertSnapshot(e.Id, data.Cities[e.City].Id,
                dd.Industries[e.Industry].Id, e.Tier, e.KnowHow.MulRound(1000), e.SalaryPerMonth, e.Building >= 0 ? e.Building : null, e.HiredYear)).ToList();
            var pool = new List<ExpertPoolSnapshot>();
            if (Experience.ExpertsOn(data, s))
                for (int c = 0; c < s.CityCount; c++)
                    for (int n = 0; n < dd.IndustryCount; n++)
                        for (int tier = 1; tier <= 3; tier++)
                        {
                            int a = Experience.Available(data, s, c, n, tier, f.Index);
                            if (a <= 0) continue;
                            Fixed k = Experience.ExpertKnowHow(dd, tier);
                            pool.Add(new ExpertPoolSnapshot(data.Cities[c].Id, dd.Industries[n].Id, tier, a, k.MulRound(1000), Experience.ExpertSalary(dd, k)));
                        }
            list.Add(new ExperienceSnapshot(f.Id, inds, build, experts, pool));
        }
        return list;
    }
}

/// <summary>The house's standing in one industry: own best know-how, related-trade spillover (and from which industry), the ceiling its
/// current works can teach, top-tier manager slots (family) and the top-tier works using them, works run and the yearly learning rate.</summary>
public sealed record IndustryKnowHowSnapshot(string Id, string Name, long OwnPermille, long SpilloverPermille, string? SpilloverFrom,
    long PracticeCeilingPermille, int TopTierSlots, int TopTierUsed, int Works, long LearnRatePermille);

/// <summary>Build gate for one works type. Via = family | related | expert | none; UsesExpert = the hired manager who would run it.</summary>
public sealed record BuildGateSnapshot(string BuildingType, int Tier, string Industry, bool Ok, long NeedPermille, long HavePermille,
    long SpilloverPermille, string Via, long? UsesExpert, int TopTierSlots, int TopTierUsed, string? Reason);

public sealed record ExpertSnapshot(long Id, string City, string Industry, int Tier, long KnowHowPermille, long SalaryPerMonthFarthings,
    long? Building, int HiredYear);

/// <summary>Managers that can be hired away in a town: Available of them, each with this know-how and salary.</summary>
public sealed record ExpertPoolSnapshot(string City, string Industry, int Tier, int Available, long KnowHowPermille, long SalaryPerMonthFarthings);
