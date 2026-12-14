using IRGuild.Sim.Data;
using IRGuild.Sim.Dynasty;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Commands;

/// <summary>Base for the family council's commands: resolves the firm's family and (optionally) one of its people.</summary>
public abstract record DynastyCommand(long Tick, string Firm) : SimCommand(Tick)
{
    private protected bool Resolve(GameData data, WorldState s, out Firm? f, out FamilyState? fam)
    {
        f = FindFirm(s, Firm);
        fam = f is null ? null : s.Dynasty.OfFirm(f.Index);
        if (f is null || fam is null || data.Dynasty is null) { Reject(s, f, "no such family."); return false; }
        if (f.Bankrupt) { Reject(s, f, "the firm is bankrupt."); return false; }
        return true;
    }

    /// <summary>Pay from the firm's cash: land and a house are capital (Building line), a gift is family spending (Family line).</summary>
    private protected static bool Pay(WorldState s, Firm f, long amount, string what, bool capital = true)
    {
        if (amount <= 0) { Reject(s, f, "the amount must be positive."); return false; }
        if (f.Spendable < amount) { Reject(s, f, $"not enough cash or credit for {what}."); return false; }
        f.Cash -= amount;
        if (capital) f.InvestmentThisMonth += amount;
        else f.FamilyThisMonth += amount;
        return true;
    }
}

/// <summary>Buy land (status after it matures, rent, collateral). Its tenure clock starts now.</summary>
public sealed record BuyLandCommand(long Tick, string Firm, long Farthings) : DynastyCommand(Tick, Firm)
{
    internal override void Apply(GameData data, WorldState s)
    {
        if (!Resolve(data, s, out var f, out var fam) || !Pay(s, f!, Farthings, "the land")) return;
        fam!.Land.Add(new LandParcel(Farthings, s.Year(data)));
        DynastySystem.Recompute(data, s);
        if (f!.IsPlayer) s.Log(f.Index, $"Bought land for {Money.Format(Farthings)}. It will count in full for the family's standing once held for a generation.");
    }
}

/// <summary>Sell land, newest purchases first (old land, which carries the most standing, goes last).</summary>
public sealed record SellLandCommand(long Tick, string Firm, long Farthings) : DynastyCommand(Tick, Firm)
{
    internal override void Apply(GameData data, WorldState s)
    {
        if (!Resolve(data, s, out var f, out var fam)) return;
        long want = Math2.MinLong(Farthings, fam!.LandValue);
        if (want <= 0) { Reject(s, f, "the family has no land to sell."); return; }
        DynastySystem.RemoveLand(fam, want);
        f!.Cash += want;
        f.InvestmentThisMonth -= want; // capital realised
        DynastySystem.Recompute(data, s);
        if (f.IsPlayer) s.Log(f.Index, $"Sold land for {Money.Format(want)}.");
    }
}

/// <summary>Begin a country house: counts for status once built.</summary>
public sealed record BuildCountryHouseCommand(long Tick, string Firm) : DynastyCommand(Tick, Firm)
{
    internal override void Apply(GameData data, WorldState s)
    {
        if (!Resolve(data, s, out var f, out var fam)) return;
        if (fam!.HouseStarted >= 0) { Reject(s, f, "the family already has a country house."); return; }
        long cost = data.Dynasty!.File.Status.CountryHouseCostFarthings;
        if (!Pay(s, f!, cost, "a country house")) return;
        fam.HouseStarted = s.Year(data);
        if (f!.IsPlayer) s.Log(f.Index, $"Work begins on a country house ({Money.Format(cost)}). It will be finished in {data.Dynasty.File.Status.CountryHouseBuildYears} years.");
    }
}

/// <summary>Give to a hospital, chapel or school: status now, at a modest rate.</summary>
public sealed record PhilanthropyCommand(long Tick, string Firm, long Farthings) : DynastyCommand(Tick, Firm)
{
    internal override void Apply(GameData data, WorldState s)
    {
        if (!Resolve(data, s, out var f, out var fam) || !Pay(s, f!, Farthings, "the gift", capital: false)) return;
        fam!.Status += DynastyData.F(data.Dynasty!.File.Status.PhilanthropyStatusPerThousandPounds) * Fixed.Ratio(Farthings, 960_000);
        DynastySystem.Recompute(data, s);
        if (f!.IsPlayer) s.Log(f.Index, $"The family gives {Money.Format(Farthings)} to good causes.");
    }
}

/// <summary>Education for a child: "none" (taught at home), "school" (status, no trade), "works" (apprenticed in an industry, or all).</summary>
public sealed record SetEducationCommand(long Tick, string Firm, long Person, string Kind, string? Industry = null) : DynastyCommand(Tick, Firm)
{
    internal override void Apply(GameData data, WorldState s)
    {
        if (!Resolve(data, s, out var f, out var fam)) return;
        if (Person < 0 || Person >= s.Dynasty.People.Count || s.Dynasty.People[(int)Person] is not { Alive: true } p || p.Family != fam!.Index)
        { Reject(s, f, "no such member of the family."); return; }
        var kind = Kind switch { "none" => EducationKind.None, "school" => EducationKind.School, "works" => EducationKind.Works, _ => (EducationKind)(-1) };
        if ((int)kind < 0) { Reject(s, f, $"unknown education '{Kind}'."); return; }
        int ind = -1;
        if (kind == EducationKind.Works && Industry != null)
        {
            ind = data.Dynasty!.Industries.Select((x, i) => (x, i)).FirstOrDefault(t => t.x.Id == Industry, (null!, -1)).Item2;
            if (ind < 0) { Reject(s, f, $"unknown industry '{Industry}'."); return; }
        }
        p.Education = kind;
        p.ApprenticeIndustry = ind;
    }
}

/// <summary>Put a family member or a son-in-law in charge of a works (replaces a hired manager there).</summary>
public sealed record AppointManagerCommand(long Tick, string Firm, long BuildingId, long Person) : DynastyCommand(Tick, Firm)
{
    internal override void Apply(GameData data, WorldState s)
    {
        if (!Resolve(data, s, out var f, out var fam)) return;
        var b = s.Buildings.FirstOrDefault(x => x.Id == BuildingId);
        if (b is null || b.Firm != f!.Index) { Reject(s, f, "no such works."); return; }
        var st = s.Dynasty;
        if (Person < 0 || Person >= st.People.Count || st.People[(int)Person] is not { Alive: true } p) { Reject(s, f, "no such person."); return; }
        int year = s.Year(data);
        bool family = p.Family == fam!.Index;
        if (!family && !DynastyManagement.IsSonInLaw(st, p, fam.Index)) { Reject(s, f, "only family members and sons-in-law can be appointed."); return; }
        if (p.Age(year) < data.Dynasty!.File.Demography.AdultAge) { Reject(s, f, "too young to run a works."); return; }
        if (!family && DynastySystem.IsHeadOfOwnFamily(st, p)) { Reject(s, f, "he runs his own family's firm."); return; }
        if (p.Manages >= 0 && p.Manages != BuildingId) { Reject(s, f, "already runs another works; dismiss him there first."); return; }
        DynastyManagement.Appoint(data, s, fam, p, b);
        if (f.IsPlayer) s.Log(f.Index, $"{DynastySystem.FullName(data.Dynasty, s, p)} now runs the {data.BuildingTypes[b.Type].Name} in {data.Cities[b.City].Name}.");
    }
}

/// <summary>Remove an appointee. Dismissing a son-in-law is a public quarrel: standing falls and his loyalty never fully recovers.</summary>
public sealed record DismissManagerCommand(long Tick, string Firm, long BuildingId) : DynastyCommand(Tick, Firm)
{
    internal override void Apply(GameData data, WorldState s)
    {
        if (!Resolve(data, s, out var f, out var fam)) return;
        var b = s.Buildings.FirstOrDefault(x => x.Id == BuildingId);
        var p = b is null ? null : DynastyManagement.Appointee(data, s, b);
        if (b is null || b.Firm != f!.Index || p is null) { Reject(s, f, "no one is appointed there."); return; }
        s.Dynasty.SetManages(p, -1);
        if (p.Family != fam!.Index)
        {
            var m = data.Dynasty!.File.Managers;
            p.LambdaPenalty += DynastyData.F(m.DismissalLambdaPenalty);
            fam.Status = Fixed.Max(Fixed.Zero, fam.Status - DynastyData.F(m.DismissalStatusCost) * fam.Status);
            DynastySystem.Recompute(data, s);
            if (f.IsPlayer) s.Log(f.Index, $"{DynastySystem.FullName(data.Dynasty, s, p)} is dismissed. The quarrel is the talk of the county.");
        }
    }
}

/// <summary>Propose a match for a child; settled at the January market. Portion: what the bride's family pays.</summary>
public sealed record ProposeMatchCommand(long Tick, string Firm, long Person, long Candidate, long Portion) : DynastyCommand(Tick, Firm)
{
    internal override void Apply(GameData data, WorldState s)
    {
        if (!Resolve(data, s, out var f, out var fam)) return;
        var st = s.Dynasty;
        if (Person < 0 || Person >= st.People.Count || Candidate < 0 || Candidate >= st.People.Count) { Reject(s, f, "no such person."); return; }
        var p = st.People[(int)Person];
        if (p.Family != fam!.Index || !p.Alive) { Reject(s, f, "not a member of the family."); return; }
        if (Portion < 0) { Reject(s, f, "a portion cannot be negative."); return; }
        st.Proposals.RemoveAll(x => x.Person == p.Id);
        st.Proposals.Add(new Proposal(p.Id, (int)Candidate, Portion));
        if (f!.IsPlayer) s.Log(f.Index, $"Proposal made for {DynastySystem.GivenName(data.Dynasty!, p)}: it will be settled in January.");
    }
}

/// <summary>Keep a child out of the marriage market (or let them in again).</summary>
public sealed record SetMarriageHoldCommand(long Tick, string Firm, long Person, bool Hold) : DynastyCommand(Tick, Firm)
{
    internal override void Apply(GameData data, WorldState s)
    {
        if (!Resolve(data, s, out var f, out var fam)) return;
        var st = s.Dynasty;
        if (Person < 0 || Person >= st.People.Count || st.People[(int)Person].Family != fam!.Index) { Reject(s, f, "not a member of the family."); return; }
        st.People[(int)Person].Held = Hold;
    }
}

/// <summary>
/// Hire a manager away from a works in a town for his know-how (ADR-036). Tier 0 = the best on offer there. He waits unplaced
/// (paid) until a works is built that needs him, or until placed on one with <see cref="PlaceExpertCommand"/>.
/// </summary>
public sealed record HireExpertCommand(long Tick, string Firm, string City, string Industry, int Tier = 0) : DynastyCommand(Tick, Firm)
{
    internal override void Apply(GameData data, WorldState s)
    {
        if (!Resolve(data, s, out var f, out _)) return;
        if (!TryIndex(() => data.CityIndex(City), out int c)) { Reject(s, f, "unknown town."); return; }
        if (!TryIndex(() => data.Dynasty!.IndustryIndex(Industry), out int n)) { Reject(s, f, "unknown trade."); return; }
        var e = Experience.Hire(data, s, f!.Index, c, n, Tier, out var err);
        if (e is null) { Reject(s, f, err!); return; }
        s.Log(f.Index, $"Hired a manager from a tier-{e.Tier} {data.Dynasty!.Industries[n].Name.ToLowerInvariant()} works in {data.Cities[c].Name}: know-how {e.KnowHow.MulRound(100) / 100m:0.00}, {Money.Format(e.SalaryPerMonth)} a month.");
    }
}

/// <summary>Let a hired expert manager go (ADR-036). The works he ran falls back to the family or an ordinary manager.</summary>
public sealed record ReleaseExpertCommand(long Tick, string Firm, long Expert) : DynastyCommand(Tick, Firm)
{
    internal override void Apply(GameData data, WorldState s)
    {
        if (!Resolve(data, s, out var f, out _)) return;
        var e = s.Dynasty.Experts.FirstOrDefault(x => x.Id == Expert);
        if (e is null || e.Firm != f!.Index) { Reject(s, f, "no such manager."); return; }
        Experience.Release(s, e);
        s.Log(f.Index, "A hired manager has left your employ.");
    }
}

/// <summary>Put a hired expert in charge of one of the house's works in his trade (ADR-036); BuildingId −1 takes him off.
/// An expert already there is taken off.</summary>
public sealed record PlaceExpertCommand(long Tick, string Firm, long Expert, long BuildingId) : DynastyCommand(Tick, Firm)
{
    internal override void Apply(GameData data, WorldState s)
    {
        if (!Resolve(data, s, out var f, out _)) return;
        var e = s.Dynasty.Experts.FirstOrDefault(x => x.Id == Expert);
        if (e is null || e.Firm != f!.Index) { Reject(s, f, "no such manager."); return; }
        if (BuildingId < 0) { e.Building = -1; return; }
        var b = s.Buildings.FirstOrDefault(x => x.Id == BuildingId);
        if (b is null || b.Firm != f.Index) { Reject(s, f, "no such works."); return; }
        if (data.Dynasty!.IndustryOfBuildingType[b.Type] != e.Industry) { Reject(s, f, "he does not know that trade."); return; }
        if (Experience.ExpertAt(s, b) is { } other && other != e) other.Building = -1;
        e.Building = b.Id;
    }
}
