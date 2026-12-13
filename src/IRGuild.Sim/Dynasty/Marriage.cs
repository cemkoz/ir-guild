using IRGuild.Sim.Data;
using IRGuild.Sim.Hashing;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.Random;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Dynasty;

/// <summary>The surplus of one match, decomposed for the family council (all in surplus units).</summary>
public readonly record struct Surplus(Fixed Status, Fixed Money, Fixed KnowHow, Fixed Religion, Fixed Age, Fixed Prestige, Fixed Affection, Fixed Cost)
{
    public Fixed Total => Status + Money + KnowHow + Religion + Age + Prestige + Affection + Cost;
}

/// <summary>
/// The annual marriage market (marriage-market-mechanic.md §2–3, §7). Transferable utility: a match forms when its joint
/// surplus is positive, and the portion (dowry) moves money from the bride's family to the groom's.
/// Clearing is greedy by surplus (largest first, ties by id): deterministic, and stable whenever no blocking pair has a
/// larger surplus than both partners' matches. The council's own proposals are settled first.
///
///   Φ = a·σᵢσⱼ + b·(σᵢwⱼ + σⱼwᵢ) + c·⟨Kᵢ, A·Kⱼ⟩/N + d·1[same church] − f·|ageᵢ − ageⱼ − m|
///       − κ·|σᵢ − σⱼ|·(1 + ν·1[higher family titled]) − cost + ε
/// with σ the families' status ranks, w their wealth ranks, K their know-how vectors and ε a seeded taste shock.
/// </summary>
public static class Marriage
{
    public static bool Eligible(DynastyData dd, DynastyState st, Person p, int year)
    {
        if (!p.Alive || st.Families[p.Family].Extinct) return false;
        if (p.Spouse >= 0 && st.People[p.Spouse].Alive) return false;
        var m = dd.File.Marriage;
        int age = p.Age(year);
        // A widow stays in the market longer than a maid (jointure and children notwithstanding).
        int womenTo = p.MarriedYear >= 0 && m.WidowToAge > m.WomenToAge ? m.WidowToAge : m.WomenToAge;
        return p.Male ? age >= m.MenFromAge && age <= m.MenToAge : age >= m.WomenFromAge && age <= womenTo;
    }

    /// <summary>Seeded affection shock for a pair in a market year: N(0, sd), independent of every other draw.</summary>
    public static Fixed Affection(DynastyData dd, ulong seed, int year, int man, int woman)
    {
        ulong key = Rng.SplitMix64(((ulong)(uint)year << 40) ^ ((ulong)(uint)man << 20) ^ (uint)woman);
        var rng = Rng.ForSubsystem(seed ^ key, "dynasty-affection");
        return rng.NextStandardNormalApprox() * DynastyData.F(dd.File.Marriage.AffectionSd);
    }

    public static Surplus SurplusOf(GameData data, WorldState s, Person man, Person woman, int year)
    {
        var dd = data.Dynasty!;
        var st = s.Dynasty;
        var m = dd.File.Marriage;
        var fi = st.Families[man.Family];
        var fj = st.Families[woman.Family];
        Fixed si = fi.Sigma, sj = fj.Sigma, wi = fi.WealthRank, wj = fj.WealthRank;
        Fixed status = DynastyData.F(m.StatusComplementarity) * si * sj;
        Fixed money = DynastyData.F(m.StatusForMoney) * (si * wj + sj * wi);
        Fixed kdot = Fixed.Zero;
        for (int a = 0; a < dd.IndustryCount; a++)
        {
            if (fi.KnowHow[a] == Fixed.Zero) continue;
            for (int b = 0; b < dd.IndustryCount; b++)
                if (dd.Complement[a, b] != Fixed.Zero) kdot += fi.KnowHow[a] * dd.Complement[a, b] * fj.KnowHow[b];
        }
        Fixed know = DynastyData.F(m.KnowHowComplementarity) * kdot / Fixed.FromInt(dd.IndustryCount);
        // Occupational networks: merchants marry merchants, manufacturers manufacturers (Davidoff & Hall's within-group share).
        if (fi.Class == fj.Class && fi.Class is SocialClass.Merchant or SocialClass.Manufacturer or SocialClass.Professions)
            know += DynastyData.F(m.SameTradeNetwork);
        Fixed religion = Fixed.Zero;
        if (fi.Denomination == fj.Denomination) religion += DynastyData.F(m.SameDenomination);
        bool quakerEra = year < m.QuakerDisownmentEndYear;
        if (quakerEra && (fi.Denomination == Denomination.Quaker || fj.Denomination == Denomination.Quaker))
            religion += fi.Denomination == fj.Denomination ? DynastyData.F(m.QuakerEndogamy) : -DynastyData.F(m.QuakerEndogamy);
        int gap = man.Age(year) - woman.Age(year) - m.PreferredAgeGap;
        Fixed age = -DynastyData.F(m.AgeGapPenaltyPerYear) * (gap < 0 ? -gap : gap);
        var hi = si >= sj ? fi : fj;
        Fixed diff = si >= sj ? si - sj : sj - si;
        Fixed prestige = -DynastyData.F(m.PrestigeCostRank) * diff * (hi.Title > 0 ? Fixed.One + DynastyData.F(m.PrestigeTitledMultiplier) : Fixed.One);
        Fixed eps = Affection(dd, s.Seed, year, man.Id, woman.Id);
        return new Surplus(status, money, know, religion, age, prestige, eps, -DynastyData.F(m.MarriageCost));
    }

    /// <summary>The portion the bride's family is expected to pay: a share of its wealth, more when she marries up; on the grid.</summary>
    public static long QuotePortion(GameData data, WorldState s, Person man, Person woman)
    {
        var dd = data.Dynasty!;
        var m = dd.File.Marriage;
        var st = s.Dynasty;
        var fi = st.Families[man.Family];
        var fj = st.Families[woman.Family];
        long w = DynastySystem.WealthOf(data, s, fj);
        Fixed up = fi.Sigma > fj.Sigma ? fi.Sigma - fj.Sigma : Fixed.Zero;
        Fixed share = Fixed.Min(DynastyData.F(m.PortionShareOfWealth) + DynastyData.F(m.PortionStatusPremium) * up, DynastyData.F(m.PortionMaxShare));
        return Snap(m, share.MulRound(w));
    }

    private static long Snap(MarriageDef m, long q)
    {
        if (m.PortionGridFarthings.Count == 0) return q;
        long best = 0;
        foreach (var g in m.PortionGridFarthings) if (g <= q && g > best) best = g;
        return best;
    }

    /// <summary>Money's weight in surplus units when a council offers more (or asks less) than the quoted portion.</summary>
    private static Fixed MoneyAdjustment(long offered, long quote, bool payerIsProposer)
    {
        long scale = Math2.MaxLong(quote, 240_000); // £250 minimum scale
        long diff = payerIsProposer ? offered - quote : quote - offered;
        return Fixed.Ratio(diff, scale) * Fixed.Half;
    }

    internal static void Clear(GameData data, WorldState s, int year)
    {
        var dd = data.Dynasty!;
        var st = s.Dynasty;
        var married = new bool[st.People.Count];

        // 1. The council's proposals, in the order made.
        foreach (var pr in st.Proposals)
        {
            if (pr.Person < 0 || pr.Person >= st.People.Count || pr.Candidate < 0 || pr.Candidate >= st.People.Count) continue;
            var p = st.People[pr.Person];
            var c = st.People[pr.Candidate];
            var fam = st.Families[p.Family];
            string? why = married[p.Id] || married[c.Id] ? "already promised elsewhere"
                : p.Male == c.Male || p.Family == c.Family || p.BirthFamily == c.BirthFamily ? "not a possible match"
                : !p.Alive || !c.Alive ? "death or departure"
                : !Eligible(dd, st, p, year) || !Eligible(dd, st, c, year) ? "one of them is married or of the wrong age"
                : c.Held ? "the other family is not letting their child marry" : null;
            if (why != null)
            {
                Log(s, fam, $"The match proposed for {DynastySystem.GivenName(dd, p)} could not go ahead: {why}.");
                continue;
            }
            var man = p.Male ? p : c;
            var woman = p.Male ? c : p;
            long quote = QuotePortion(data, s, man, woman);
            bool proposerPays = !p.Male;
            Fixed phi = SurplusOf(data, s, man, woman, year).Total + MoneyAdjustment(pr.Portion, quote, proposerPays);
            if (proposerPays && DynastySystem.Spendable(s, fam) < pr.Portion)
            {
                Log(s, fam, $"The family cannot raise the {Money.Format(pr.Portion)} portion it offered for {DynastySystem.GivenName(dd, p)}.");
                continue;
            }
            if (phi <= Fixed.Zero)
            {
                Log(s, fam, $"The {DynastySystem.Surname(dd, s, st.Families[c.Family])} family declined the match with {DynastySystem.GivenName(dd, p)}.");
                continue;
            }
            Wed(data, s, man, woman, pr.Portion, phi, year);
            married[man.Id] = married[woman.Id] = true;
        }
        st.Proposals.Clear();

        // 2. The open market: who is out this year (one draw per eligible single, fixed order).
        var men = new List<Person>();
        var women = new List<Person>();
        Fixed meet = DynastyData.F(dd.File.Marriage.AnnualMeetRate);
        foreach (var p in st.People)
        {
            if (married[p.Id] || !Eligible(dd, st, p, year)) continue;
            Fixed u = st.Market.NextUnit();
            if (p.Held || u >= meet) continue;
            (p.Male ? men : women).Add(p);
        }
        Fixed maxDist = DynastyData.F(dd.File.Marriage.MaxSigmaDistance);
        var pairs = new List<(Fixed phi, int man, int woman)>();
        foreach (var man in men)
        {
            var fi = st.Families[man.Family];
            foreach (var woman in women)
            {
                if (woman.BirthFamily == man.BirthFamily || woman.Family == man.Family) continue;
                var fj = st.Families[woman.Family];
                Fixed dist = fi.Sigma >= fj.Sigma ? fi.Sigma - fj.Sigma : fj.Sigma - fi.Sigma;
                if (dist > maxDist) continue;
                Fixed phi = SurplusOf(data, s, man, woman, year).Total;
                if (phi > Fixed.Zero) pairs.Add((phi, man.Id, woman.Id));
            }
        }
        pairs.Sort((x, y) => y.phi.Raw != x.phi.Raw ? y.phi.Raw.CompareTo(x.phi.Raw) : x.man != y.man ? x.man.CompareTo(y.man) : x.woman.CompareTo(y.woman));
        foreach (var (phi, mi, wi) in pairs)
        {
            if (married[mi] || married[wi]) continue;
            var man = st.People[mi];
            var woman = st.People[wi];
            long quote = QuotePortion(data, s, man, woman);
            long portion = Math2.MinLong(quote, DynastySystem.Spendable(s, st.Families[woman.Family]));
            Wed(data, s, man, woman, portion, phi, year);
            married[mi] = married[wi] = true;
        }
    }

    private static void Log(WorldState s, FamilyState fam, string msg)
    {
        if (DynastySystem.IsPlayer(s, fam)) s.Log(fam.Firm, msg);
    }

    /// <summary>The settlement: portion to the groom's family, a jointure for the bride, the bride joins his family, prestige moves.</summary>
    private static void Wed(GameData data, WorldState s, Person man, Person woman, long portion, Fixed phi, int year)
    {
        var dd = data.Dynasty!;
        var st = s.Dynasty;
        var m = dd.File.Marriage;
        var gf = st.Families[man.Family];
        var bf = st.Families[woman.Family];
        portion = Math2.MaxLong(0, portion);
        DynastySystem.Pay(s, bf, portion);
        DynastySystem.Pay(s, gf, -portion);
        woman.Jointure = DynastyData.F(m.JointureRate).MulRound(portion);
        man.Spouse = woman.Id; woman.Spouse = man.Id;
        man.MarriedYear = woman.MarriedYear = year;
        man.MatchSurplus = phi;
        man.LambdaPenalty = Fixed.Zero;
        woman.Family = man.Family;
        woman.Held = false;
        if (woman.Manages >= 0) s.Dynasty.SetManages(woman, -1);

        // Prestige: the higher family loses standing for marrying down (more if titled); the lower gains a little.
        var hi = gf.Sigma >= bf.Sigma ? gf : bf;
        var lo = ReferenceEquals(hi, gf) ? bf : gf;
        Fixed gap = hi.Sigma - lo.Sigma;
        if (gap > Fixed.Zero && hi.Index != lo.Index)
        {
            Fixed titled = hi.Title > 0 ? Fixed.One + DynastyData.F(m.WeddingTitledMultiplier) : Fixed.One;
            Fixed loss = DynastyData.F(m.WeddingPrestigeLoss) * gap * titled * hi.Status;
            hi.Status = Fixed.Max(Fixed.Zero, hi.Status - loss);
            lo.Status += DynastyData.F(m.WeddingPrestigeGain) * gap * hi.Status;
        }
        string Desc(FamilyState f) => $"{DynastySystem.Surname(dd, s, f)}";
        string text = $"{DynastySystem.GivenName(dd, man)} {Desc(gf)} has married {DynastySystem.GivenName(dd, woman)} {Desc(bf)}"
                      + (portion > 0 ? $", with a portion of {Money.Format(portion)}." : ".");
        if (DynastySystem.IsPlayer(s, gf)) s.Log(gf.Firm, text);
        else if (DynastySystem.IsPlayer(s, bf)) s.Log(bf.Firm, text);
        string couple = $"{DynastySystem.GivenName(dd, man)} {Desc(gf)} and {DynastySystem.GivenName(dd, woman)} {Desc(bf)}";
        if (gf.Firm >= 0) Press.PressSystem.Post(s, Press.WireKind.Wedding, gf.Firm, -1, -1, portion, couple, man.Id);
        if (bf.Firm >= 0 && bf.Firm != gf.Firm) Press.PressSystem.Post(s, Press.WireKind.Wedding, bf.Firm, -1, -1, portion, couple, woman.Id);
    }

    /// <summary>For the family council: the best-matched candidates for one person (pure; no state change, no draws).</summary>
    public static IReadOnlyList<(Person Candidate, Surplus Surplus, long Portion)> Suitors(GameData data, WorldState s, Person p, int marketYear, int count)
    {
        var dd = data.Dynasty!;
        var st = s.Dynasty;
        var list = new List<(Person, Surplus, long)>();
        if (!Eligible(dd, st, p, marketYear)) return list;
        Fixed maxDist = DynastyData.F(dd.File.Marriage.MaxSigmaDistance);
        var fp = st.Families[p.Family];
        foreach (var c in st.People)
        {
            if (c.Male == p.Male || c.Family == p.Family || c.BirthFamily == p.BirthFamily || c.Held || !Eligible(dd, st, c, marketYear)) continue;
            var fc = st.Families[c.Family];
            Fixed dist = fp.Sigma >= fc.Sigma ? fp.Sigma - fc.Sigma : fc.Sigma - fp.Sigma;
            if (dist > maxDist) continue;
            var man = p.Male ? p : c;
            var woman = p.Male ? c : p;
            list.Add((c, SurplusOf(data, s, man, woman, marketYear), QuotePortion(data, s, man, woman)));
        }
        return list.OrderByDescending(x => x.Item2.Total.Raw).ThenBy(x => x.Item1.Id).Take(count).ToList();
    }
}
