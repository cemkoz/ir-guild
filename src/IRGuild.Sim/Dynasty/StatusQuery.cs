using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.Systems;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Dynasty;

public enum StatusRank { None, Magistrate, MemberOfParliament, Baronet, Peer }

/// <summary>
/// Read and write access to family status for other modules (Parliament, credit, patronage). Family index = firm index
/// for firm-backed families. Safe to call with the dynasty layer off: neutral values come back.
/// </summary>
public static class StatusQuery
{
    // ───────── Character traits of the head of a firm's family (ADR-013 addendum "Character traits") ─────────

    private static Fixed HeadProduct(GameData data, WorldState s, int firm, Func<Trait, Fixed> f)
    {
        var fam = s.Dynasty.OfFirm(firm);
        return data.Dynasty is null || fam is null ? Fixed.One : Traits.Head(data.Dynasty, s.Dynasty, fam, f);
    }

    private static Fixed HeadSum(GameData data, WorldState s, int firm, Func<Trait, Fixed> f)
    {
        var fam = s.Dynasty.OfFirm(firm);
        return data.Dynasty is null || fam is null ? Fixed.Zero : Traits.Sum(data.Dynasty, Traits.HeadOf(s.Dynasty, fam), f);
    }

    /// <summary>Cost multiplier on re-equipping a works (Innovator below 1, Old-fashioned above). Applies to every house.</summary>
    public static Fixed RetrofitCostFactor(GameData data, WorldState s, int firm) => HeadProduct(data, s, firm, t => t.RetrofitCost);

    /// <summary>AI appetite for re-equipping: multiplies the return an AI house sees on a retrofit.</summary>
    public static Fixed AiRetrofitAppetite(GameData data, WorldState s, int firm) => HeadProduct(data, s, firm, t => t.AiRetrofit);

    /// <summary>AI leverage temperament: multiplies the house's leverage target (Gambler above 1).</summary>
    public static Fixed AiLeverageFactor(GameData data, WorldState s, int firm) => HeadProduct(data, s, firm, t => t.AiLeverage);

    /// <summary>Years an AI head waits after a method appears before re-equipping with it (Old-fashioned).</summary>
    public static int MinMethodAge(GameData data, WorldState s, int firm)
    {
        var fam = s.Dynasty.OfFirm(firm);
        var head = fam is null ? null : Traits.HeadOf(s.Dynasty, fam);
        if (data.Dynasty is null || head is null) return 0;
        int m = 0;
        for (int i = 0; i < data.Dynasty.Traits.Length; i++) if (head.Has(i)) m = Math2.MaxInt(m, data.Dynasty.Traits[i].MinMethodAge);
        return m;
    }

    /// <summary>Years before the trade that the head may adopt a new method (Innovator: 1).</summary>
    public static int EarlyAccessYears(GameData data, WorldState s, int firm)
    {
        var fam = s.Dynasty.OfFirm(firm);
        var head = fam is null ? null : Traits.HeadOf(s.Dynasty, fam);
        if (data.Dynasty is null || head is null || head.Traits == 0) return 0;
        int m = 0;
        for (int i = 0; i < data.Dynasty.Traits.Length; i++) if (head.Has(i)) m = Math2.MaxInt(m, data.Dynasty.Traits[i].EarlyAccessYears);
        return m;
    }

    /// <summary>Persuasion multiplier from the head's oratory (Orator 1.25). For the debate's persuasion score.</summary>
    public static Fixed Oratory(GameData data, WorldState s, int firm) => HeadProduct(data, s, firm, t => t.Oratory);

    /// <summary>Political leaning of the head: −1 radical … +1 ultra-Tory, 0 none. Hook for politics.</summary>
    public static Fixed Leaning(GameData data, WorldState s, int firm) => HeadSum(data, s, firm, t => t.Leaning);

    /// <summary>Trait ids of the head of a firm's family, in data order.</summary>
    public static IReadOnlyList<string> HeadTraits(GameData data, WorldState s, int firm)
    {
        var fam = s.Dynasty.OfFirm(firm);
        var head = fam is null ? null : Traits.HeadOf(s.Dynasty, fam);
        var list = new List<string>();
        if (data.Dynasty is null || head is null) return list;
        for (int i = 0; i < data.Dynasty.Traits.Length; i++) if (head.Has(i)) list.Add(data.Dynasty.Traits[i].Def.Id);
        return list;
    }

    /// <summary>Positional status: percentile rank of the family's status stock among living families, in [0, 1].</summary>
    public static Fixed Sigma(GameData data, WorldState s, int firm) => s.Dynasty.OfFirm(firm)?.Sigma ?? Fixed.Half;

    public static Fixed StatusStock(WorldState s, int firm) => s.Dynasty.OfFirm(firm)?.Status ?? Fixed.Zero;

    /// <summary>Highest office or honour the family holds.</summary>
    public static StatusRank Rank(GameData data, WorldState s, int firm)
    {
        var f = s.Dynasty.OfFirm(firm);
        if (f is null) return StatusRank.None;
        return f.Title >= 2 ? StatusRank.Peer : f.Title == 1 ? StatusRank.Baronet : f.Seats > 0 ? StatusRank.MemberOfParliament
            : f.Magistrate ? StatusRank.Magistrate : StatusRank.None;
    }

    public static int SeatsHeld(WorldState s, int firm) => s.Dynasty.OfFirm(firm)?.Seats ?? 0;

    /// <summary>Politics module: seats in the Commons held by the family (counts toward the MP threshold and patronage).</summary>
    public static void SetSeatsHeld(WorldState s, int firm, int seats)
    {
        var f = s.Dynasty.OfFirm(firm);
        if (f != null) f.Seats = Math2.MaxInt(0, seats);
    }

    /// <summary>Add (or, if negative, remove) status: capture rents, scandals, a public quarrel. Status floors at zero.</summary>
    public static void AddStatus(GameData data, WorldState s, int firm, Fixed amount, string reason)
    {
        var f = s.Dynasty.OfFirm(firm);
        if (f is null) return;
        f.Status = Fixed.Max(Fixed.Zero, f.Status + amount);
        DynastySystem.Recompute(data, s);
        if (DynastySystem.IsPlayer(s, f) && reason.Length > 0) s.Log(firm, $"Standing {(amount >= Fixed.Zero ? "rises" : "falls")}: {reason}");
    }

    /// <summary>As above without GameData: the stock changes now, sigma is re-ranked at the next annual step or recompute.</summary>
    public static void AddStatus(WorldState s, int firm, Fixed amount, string reason)
    {
        var f = s.Dynasty.OfFirm(firm);
        if (f is null) return;
        f.Status = Fixed.Max(Fixed.Zero, f.Status + amount);
        if (DynastySystem.IsPlayer(s, f) && reason.Length > 0) s.Log(firm, $"Standing {(amount >= Fixed.Zero ? "rises" : "falls")}: {reason}");
    }

    /// <summary>Market value of the family's land in farthings (mortgageable collateral). Zero with the dynasty layer off.</summary>
    public static long LandValue(WorldState s, int firm) => s.Dynasty.OfFirm(firm)?.LandValue ?? 0;

    /// <summary>
    /// Families joined to this one by a living marriage (wives' birth families, daughters' husbands' families), in family-index
    /// order: the pool for partner capital and family loans. Count of distinct living families and their combined wealth.
    /// </summary>
    public static (int Count, long Wealth) KinLenders(WorldState s, int firm)
    {
        var st = s.Dynasty;
        var fam = st.OfFirm(firm);
        if (fam is null) return (0, 0);
        var seen = new bool[st.Families.Count];
        foreach (var p in st.People)
        {
            if (!p.Alive || p.Spouse < 0) continue;
            var sp = st.People[p.Spouse];
            if (!sp.Alive) continue;
            int other = -1;
            if (p.Family == fam.Index && p.BirthFamily != fam.Index) other = p.BirthFamily;      // a wife who married in
            else if (p.BirthFamily == fam.Index && p.Family != fam.Index) other = p.Family;      // a daughter who married out
            if (other >= 0 && other != fam.Index && !st.Families[other].Extinct) seen[other] = true;
        }
        int n = 0; long w = 0;
        for (int i = 0; i < seen.Length; i++) if (seen[i]) { n++; w += st.Families[i].Wealth; }
        return (n, w);
    }

    /// <summary>
    /// A mortgagee takes land: parcels go newest first, and the family loses standing in proportion (status-mechanic.md:
    /// a forced sale is public). Returns the farthings of land actually taken (at most what the family holds).
    /// </summary>
    public static long ForecloseLand(GameData data, WorldState s, int firm, long farthings)
    {
        var dd = data.Dynasty;
        var f = s.Dynasty.OfFirm(firm);
        if (dd is null || f is null || farthings <= 0) return 0;
        long taken = DynastySystem.RemoveLand(f, farthings);
        if (taken <= 0) return 0;
        Fixed loss = DynastyData.F(dd.File.Status.ForeclosureStatusPerThousandPounds) * Fixed.FromInt(taken / 960) / Fixed.FromInt(1000);
        f.Status = Fixed.Max(Fixed.Zero, f.Status - loss);
        DynastySystem.Recompute(data, s);
        if (DynastySystem.IsPlayer(s, f)) s.Log(firm, $"The mortgagee has foreclosed on {Money.Format(taken)} of the family's land. The county talks of nothing else.");
        return taken;
    }

    /// <summary>Bankers lend on character: credit line multiplier 1 + slope·(σ − ½), bounded (status-mechanic.md §2).</summary>
    public static Fixed CreditMultiplier(GameData data, WorldState s, int firm)
    {
        var dd = data.Dynasty;
        var f = s.Dynasty.OfFirm(firm);
        if (dd is null || f is null) return Fixed.One;
        var sd = dd.File.Status;
        Fixed m = Fixed.One + DynastyData.F(sd.CreditSlope) * (f.Sigma - Fixed.Half);
        return Fixed.Clamp(m, DynastyData.F(sd.CreditMin), DynastyData.F(sd.CreditMax));
    }

}

/// <summary>Who runs a works: family members and sons-in-law appointed by the council (marriage-market-mechanic.md §6).</summary>
public static class DynastyManagement
{
    /// <summary>The living family member or son-in-law appointed to this works, if any.</summary>
    public static Person? Appointee(GameData data, WorldState s, Building b)
    {
        var st = s.Dynasty;
        var fam = st.OfFirm(b.Firm);
        if (fam is null) return null;
        int id = st.AppointeeOf(b.Id);
        if (id < 0) return null;
        var p = st.People[id];
        return p.Alive && (p.Family == fam.Index || IsSonInLaw(st, p, fam.Index)) ? p : null;
    }

    public static bool IsSonInLaw(DynastyState st, Person p, int family) =>
        p.Male && p.Family != family && p.Spouse >= 0 && st.People[p.Spouse].BirthFamily == family;

    /// <summary>How much of the owning family's value the appointee internalises: 1 for family, λ for a son-in-law.</summary>
    public static Fixed Loyalty(DynastyState st, Person p, int family) => p.Family == family ? Fixed.One : p.Lambda;

    internal static void Appoint(GameData data, WorldState s, FamilyState fam, Person p, Building b)
    {
        foreach (var o in s.Dynasty.People) if (o.Manages == b.Id) s.Dynasty.SetManages(o, -1);
        s.Dynasty.SetManages(p, b.Id);
        if (p.Family != fam.Index) p.Lambda = DynastySystem.SonInLawLambda(data.Dynasty!, s.Dynasty, p);
    }

    /// <summary>
    /// Output share lost at a works to agency (replaces the span-of-control loss where an appointee runs it).
    /// Family: none. Son-in-law: (1 − λ) × the hired loss. Hired manager: span loss × (1 + gap × owner's know-how gap).
    /// </summary>
    public static Fixed BuildingLoss(GameData data, WorldState s, Building b, bool hiredManaged)
    {
        var e = data.Economy;
        var dd = data.Dynasty;
        var ap = dd is null ? null : Appointee(data, s, b);
        if (ap != null)
        {
            var fam = s.Dynasty.OfFirm(b.Firm)!;
            if (ap.Family == fam.Index) return Fixed.Zero;
            Fixed hired = Fixed.Max(Management.LossShare(data, s, b.Firm), e.FamilySpanOfControl > 0 ? e.AgencyLossPerSpan / Fixed.FromInt(e.FamilySpanOfControl) : e.AgencyLossPerSpan);
            return Fixed.Min(e.AgencyLossCap, (Fixed.One - ap.Lambda) * hired);
        }
        if (!hiredManaged) return Fixed.Zero;
        Fixed loss = Management.LossShare(data, s, b.Firm);
        if (dd is null) return loss;
        int n = dd.IndustryOfBuildingType[b.Type];
        var family = s.Dynasty.OfFirm(b.Firm);
        if (n < 0 || family is null) return loss;
        Fixed threshold = DynastyData.F(dd.File.KnowHow.FrontierThreshold);
        Fixed gap = Fixed.One - Fixed.Min(Fixed.One, family.KnowHow[n] / threshold);
        return Fixed.Min(e.AgencyLossCap, loss * (Fixed.One + DynastyData.F(dd.File.KnowHow.OwnerGapAgencyLoss) * gap));
    }

    /// <summary>True when the works pays a manager's salary: hired managers and sons-in-law (family members draw none).</summary>
    public static bool PaysSalary(GameData data, WorldState s, Building b, bool hiredManaged)
    {
        var ap = data.Dynasty is null ? null : Appointee(data, s, b);
        if (ap != null) return ap.Family != s.Dynasty.OfFirm(b.Firm)!.Index;
        if (data.Dynasty is not null && Experience.ExpertAt(s, b) is not null) return false; // his own salary is paid instead (ADR-036)
        return hiredManaged;
    }
}

/// <summary>Output multipliers on a works. Know-how now; technology vintages (ADR-012) multiply in alongside.</summary>
public static class Productivity
{
    /// <summary>
    /// Know-how factor: floor + (1 − floor)·min(1, k / threshold), where k is the appointee's own know-how (a son-in-law at full
    /// strength on site), a hired manager's, or the family's best.
    /// </summary>
    public static Fixed KnowHowFactor(GameData data, WorldState s, Building b, bool hiredManaged)
    {
        var dd = data.Dynasty;
        if (dd is null) return Fixed.One;
        var fam = s.Dynasty.OfFirm(b.Firm);
        int n = dd.IndustryOfBuildingType[b.Type];
        if (fam is null || n < 0) return Fixed.One;
        var kh = dd.File.KnowHow;
        var ap = DynastyManagement.Appointee(data, s, b);
        // ADR-036: an expert hired for the works runs it at his own know-how.
        Fixed k = ap != null ? ap.KnowHow[n] : Experience.ExpertAt(s, b) is { } e ? e.KnowHow
            : hiredManaged ? DynastyData.F(kh.HiredManagerKnowHow) : fam.KnowHow[n];
        Fixed floor = DynastyData.F(kh.ProductivityFloor);
        return floor + (Fixed.One - floor) * Fixed.Min(Fixed.One, k / DynastyData.F(kh.FrontierThreshold));
    }

    /// <summary>Number of industries in which the family is at the frontier (know-how ≥ threshold).</summary>
    public static int FrontierIndustries(GameData data, WorldState s, int firm)
    {
        var dd = data.Dynasty;
        var fam = s.Dynasty.OfFirm(firm);
        if (dd is null || fam is null) return 0;
        Fixed t = DynastyData.F(dd.File.KnowHow.FrontierThreshold);
        int c = 0;
        foreach (var k in fam.KnowHow) if (k >= t) c++;
        return c;
    }
}
