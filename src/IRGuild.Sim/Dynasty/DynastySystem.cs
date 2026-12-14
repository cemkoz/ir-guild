using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.Random;
using IRGuild.Sim.Systems;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Dynasty;

/// <summary>
/// The dynasty layer (docs/research/marriage-market-mechanic.md, status-mechanic.md). Runs once a year, on the first
/// day of January, after the economy's annual step: rents and jointures → deaths and births → succession → know-how
/// (learning by doing, teaching, decay) and schooling → the marriage market → AI family choices → status, offices and
/// titles, patronage → ranks. Everything is integer or Fixed; randomness comes from three dynasty streams.
/// </summary>
public static class DynastySystem
{
    /// <param name="humanFamilies">Family spec of each non-AI firm, in firm order (from <see cref="ResolvedStart.Family"/>).</param>
    internal static void Init(GameData data, WorldState s, IReadOnlyList<FamilySpec?> humanFamilies)
    {
        var dd = data.Dynasty;
        if (dd is null) return;
        var file = dd.File;
        var st = DynastyState.Create(s.Seed, file.Status.Titles.Count);
        s.Dynasty = st;
        int year = data.Economy.StartYear;
        var usedSurnames = new HashSet<int>();
        int human = 0;
        foreach (var f in s.Firms)
        {
            FamilySpec spec = f.IsAi
                ? file.AiFamilies.FirstOrDefault(a => a.Id == f.Id) ?? file.DefaultAiFamily ?? new FamilySpec()
                : (human < humanFamilies.Count ? humanFamilies[human++] : null) ?? file.StartOptions.FirstOrDefault() ?? new FamilySpec();
            int surname = spec.Surname is null ? PickSurname(dd, st.Spawn, usedSurnames) : SurnameIndex(dd, spec.Surname, usedSurnames);
            var fam = NewFamily(dd, st, f.Id, surname, f.Index, DynastyData.ParseClass(spec.Class), DynastyData.ParseDenomination(spec.Denomination),
                DynastyData.F(spec.Status), year);
            ApplySpecHoldings(dd, fam, spec.LandFarthings, spec.LandHeldYears, spec.CountryHouse, spec.Title, year);
            AddMembers(dd, st, fam, spec.Members, year);
        }
        foreach (var t in file.BackgroundFamilies)
            for (int i = 0; i < t.Count; i++) SpawnBackground(dd, st, t, year, usedSurnames, newMoney: false);
        Recompute(data, s);
        st.LastAnnualYear = year - 1;
    }

    /// <summary>Dictionaries from data are read in ordinal key order (ADR-001 rule 4).</summary>
    private static IEnumerable<KeyValuePair<string, decimal>> Sorted(Dictionary<string, decimal> d) => d.OrderBy(kv => kv.Key, StringComparer.Ordinal);

    private static int SurnameIndex(DynastyData dd, string name, HashSet<int> used)
    {
        int i = dd.File.Names.Surnames.IndexOf(name);
        if (i < 0) throw new GameDataException($"dynasty.json: surname '{name}' is not in names.surnames.");
        used.Add(i);
        return i;
    }

    private static int PickSurname(DynastyData dd, Rng rng, HashSet<int> used)
    {
        int n = dd.File.Names.Surnames.Count;
        int start = (int)rng.NextUInt((uint)n);
        for (int k = 0; k < n; k++)
        {
            int i = (start + k) % n;
            if (used.Add(i)) return i;
        }
        return start; // all used: reuse
    }

    private static FamilyState NewFamily(DynastyData dd, DynastyState st, string id, int surname, int firm, SocialClass cls, Denomination den,
        Fixed status, int year)
    {
        var fam = new FamilyState
        {
            Index = st.Families.Count, Id = id, SurnameIndex = surname, Firm = firm, KnowHow = new Fixed[dd.IndustryCount],
        };
        fam.Class = cls; fam.Denomination = den; fam.Status = status;
        st.Families.Add(fam);
        return fam;
    }

    private static void ApplySpecHoldings(DynastyData dd, FamilyState fam, long land, int heldYears, bool house, string? title, int year)
    {
        if (land > 0) fam.Land.Add(new LandParcel(land, year - heldYears));
        if (house) fam.HouseStarted = year - dd.File.Status.CountryHouseBuildYears - 10;
        fam.Title = title switch { "baronet" => 1, "peer" => 2, _ => 0 };
    }

    private static Person NewPerson(DynastyData dd, DynastyState st, int family, bool male, int birthYear, int nameIndex, int father = -1, int mother = -1)
    {
        var p = new Person
        {
            Id = st.People.Count, BirthFamily = family, Male = male, BirthYear = birthYear, NameIndex = nameIndex,
            Father = father, Mother = mother, KnowHow = new Fixed[dd.IndustryCount],
        };
        p.Family = family;
        st.People.Add(p);
        var fam = st.Families[family];
        p.Traits = Traits.Draw(dd, st.Seed, st, p, fam.Class, fam.Firm >= 0);
        return p;
    }

    private static int NameIndexOf(DynastyData dd, bool male, string? name, Rng rng)
    {
        var list = male ? dd.File.Names.Male : dd.File.Names.Female;
        if (name != null)
        {
            int i = list.IndexOf(name);
            if (i >= 0) return i;
        }
        return (int)rng.NextUInt((uint)list.Count);
    }

    private static void AddMembers(DynastyData dd, DynastyState st, FamilyState fam, List<MemberSpec> members, int year)
    {
        Person? head = null, spouse = null;
        foreach (var m in members)
        {
            bool male = m.Sex == "m";
            var p = NewPerson(dd, st, fam.Index, male, year - m.Age, NameIndexOf(dd, male, m.Name, st.Spawn),
                m.Role == "child" ? head?.Id ?? -1 : -1, m.Role == "child" ? spouse?.Id ?? -1 : -1);
            foreach (var (k, v) in Sorted(m.KnowHow)) p.KnowHow[dd.IndustryIndex(k)] = DynastyData.F(v);
            if (m.Role == "head") { head = p; fam.Head = p.Id; }
            else if (m.Role == "spouse" && head != null)
            {
                spouse = p; p.Spouse = head.Id; head.Spouse = p.Id;
                p.MarriedYear = head.MarriedYear = year - Math2.MinInt(m.Age - 18, 10);
            }
        }
        if (fam.Head < 0 && st.People.Count > 0) fam.Head = st.People.Last().Family == fam.Index ? st.People.Last().Id : -1;
    }

    /// <summary>A background (non-firm) family: head, wife and 0–4 children. Uses a fixed number of draws.</summary>
    private static FamilyState SpawnBackground(DynastyData dd, DynastyState st, BackgroundTemplate t, int year, HashSet<int>? used, bool newMoney)
    {
        var rng = st.Spawn;
        int surname = used is null ? (int)rng.NextUInt((uint)dd.File.Names.Surnames.Count) : PickSurname(dd, rng, used);
        Fixed statusSpan = DynastyData.F(t.StatusMax - t.StatusMin);
        Fixed status = DynastyData.F(t.StatusMin) + (newMoney ? Fixed.Zero : statusSpan * rng.NextUnit());
        var fam = NewFamily(dd, st, $"bg{st.Families.Count}", surname, -1, DynastyData.ParseClass(t.Class), DynastyData.ParseDenomination(t.Denomination),
            status, year);
        fam.Wealth = t.WealthFarthings / 2 + (long)rng.NextUInt((uint)Math2.MinLong(int.MaxValue, Math2.MaxLong(1, t.WealthFarthings)));
        if (t.LandFarthings > 0 && !newMoney) fam.Land.Add(new LandParcel(t.LandFarthings, year - 30));
        fam.Title = t.Title switch { "baronet" => 1, "peer" => 2, _ => 0 };
        int headAge = 30 + (int)rng.NextUInt(25);
        var head = NewPerson(dd, st, fam.Index, true, year - headAge, (int)rng.NextUInt((uint)dd.File.Names.Male.Count));
        var wife = NewPerson(dd, st, fam.Index, false, year - headAge + 2 + (int)rng.NextUInt(6), (int)rng.NextUInt((uint)dd.File.Names.Female.Count));
        head.Spouse = wife.Id; wife.Spouse = head.Id; head.MarriedYear = wife.MarriedYear = year - Math2.MaxInt(0, headAge - 28);
        fam.Head = head.Id;
        foreach (var (k, v) in Sorted(t.KnowHow)) head.KnowHow[dd.IndustryIndex(k)] = DynastyData.F(v);
        int children = (int)rng.NextUInt(5);
        int maxChildAge = Math2.MaxInt(1, headAge - 24);
        for (int c = 0; c < 4; c++)
        {
            bool male = rng.NextUInt(2) == 0;
            int age = (int)rng.NextUInt((uint)maxChildAge);
            uint nameDraw = rng.NextUInt(1000);
            if (c >= children) continue;
            var ch = NewPerson(dd, st, fam.Index, male, year - age,
                (int)(nameDraw % (uint)(male ? dd.File.Names.Male.Count : dd.File.Names.Female.Count)), head.Id, wife.Id);
            foreach (var (k, v) in Sorted(t.KnowHow))
                ch.KnowHow[dd.IndustryIndex(k)] = DynastyData.F(v) * Fixed.Ratio(Math2.MinInt(age, 20), 30);
        }
        return fam;
    }

    // ---------------------------------------------------------------------------------------------------------------
    // Annual cycle
    // ---------------------------------------------------------------------------------------------------------------

    internal static void Annual(GameData data, WorldState s)
    {
        var dd = data.Dynasty;
        var st = s.Dynasty;
        if (dd is null || !st.Enabled) return;
        int year = s.Year(data);
        if (st.LastAnnualYear >= year) return;
        st.LastAnnualYear = year;

        RentsAndJointures(data, s, year);
        Traits.Gambling(data, s, year);
        Demography(data, s, year);
        foreach (var fam in st.Families) if (!fam.Extinct) Succession(data, s, fam, year);
        Recompute(data, s);
        KnowHowAndSchooling(data, s, year);
        Experience.Teach(data, s); // ADR-036: heads learn from hired expert managers
        Recompute(data, s);
        Marriage.Clear(data, s, year);
        Departures(data, s, year);
        // A widowed head who remarried out, or a head who left, hands the family on now, not next January.
        foreach (var fam in st.Families) if (!fam.Extinct) Succession(data, s, fam, year);
        AiChoices(data, s, year);
        UpdateStatus(data, s, year);
        Recompute(data, s);
        Offices(data, s, year);
        Patronage(data, s);
        Recompute(data, s);
        ReplaceExtinct(data, s, year);
    }

    /// <summary>
    /// Land rent, monthly (ADR-034 addendum): a twelfth of the year's rent at the family's land value, into the firm's cash on its own
    /// ledger line (not Family), or into a background family's wealth. Was paid once a year in January inside Family.
    /// </summary>
    private static void Rents(GameData data, WorldState s)
    {
        var dd = data.Dynasty!;
        var st = s.Dynasty;
        foreach (var fam in st.Families)
        {
            if (fam.Extinct) continue;
            long year = (DynastyData.F(dd.File.Status.LandRentAnnual) * Traits.Head(dd, st, fam, t => t.LandRent)).MulRound(fam.LandValue);
            fam.LastLandRent = year;
            long month = year / GameClock.MonthsPerYear;
            if (month <= 0) continue;
            if (fam.Firm < 0) { fam.Wealth += month; continue; }
            var f = s.Firms[fam.Firm];
            if (f.Bankrupt) continue;
            f.Cash += month;
            f.RentThisMonth += month;
        }
    }

    private static void RentsAndJointures(GameData data, WorldState s, int year)
    {
        var dd = data.Dynasty!;
        var st = s.Dynasty;
        foreach (var fam in st.Families)
        {
            if (fam.Extinct) continue;
            if (fam.Firm < 0) fam.Wealth += DynastyData.F(dd.File.Status.BackgroundWealthGrowth).MulRound(Math2.MaxLong(0, fam.Wealth));
        }
        foreach (var p in st.People)
        {
            if (!p.Alive || p.Jointure <= 0 || p.Spouse < 0 || st.People[p.Spouse].Alive) continue;
            // A widow's jointure is a charge on her late husband's family.
            var payer = st.Families[st.People[p.Spouse].Family];
            // Paid out of what the estate has: arrears lapse rather than break the house (a jointure alone never bankrupts it).
            long due = p.Jointure;
            if (payer.Firm >= 0) due = s.Firms[payer.Firm].Bankrupt ? 0 : Math2.MinLong(due, Math2.MaxLong(0, s.Firms[payer.Firm].Cash));
            else due = Math2.MinLong(due, Math2.MaxLong(0, payer.Wealth));
            Pay(s, payer, due);
        }
    }

    /// <summary>Money leaves (amount &gt; 0) or reaches (amount &lt; 0) a family: firm cash, or a background family's wealth.</summary>
    internal static void Pay(WorldState s, FamilyState fam, long amount)
    {
        if (amount == 0) return;
        if (fam.Firm >= 0)
        {
            var f = s.Firms[fam.Firm];
            if (f.Bankrupt) return;
            f.Cash -= amount;
            f.FamilyThisMonth += amount;
        }
        else fam.Wealth -= amount;
    }

    internal static long Spendable(WorldState s, FamilyState fam) =>
        fam.Firm >= 0 ? (s.Firms[fam.Firm].Bankrupt ? 0 : Math2.MaxLong(0, s.Firms[fam.Firm].Spendable)) : Math2.MaxLong(0, fam.Wealth);

    /// <summary>The family's wealth for portions and the wealth rank: cash, plant and stock (credit collateral) and land.</summary>
    internal static long WealthOf(GameData data, WorldState s, FamilyState fam)
    {
        if (fam.Firm < 0) return Math2.MaxLong(0, fam.Wealth) + fam.LandValue;
        var f = s.Firms[fam.Firm];
        if (f.Bankrupt) return fam.LandValue;
        return Math2.MaxLong(0, f.Cash + Credit.Collateral(data, s, f) + fam.LandValue);
    }

    /// <summary>Take land out of the estate, newest parcels first (the last bought is the first sold). Returns farthings removed.</summary>
    internal static long RemoveLand(FamilyState fam, long farthings)
    {
        long left = Math2.MinLong(farthings, fam.LandValue), removed = left;
        while (left > 0 && fam.Land.Count > 0)
        {
            int last = fam.Land.Count - 1;
            for (int i = 0; i < fam.Land.Count; i++) if (fam.Land[i].YearBought > fam.Land[last].YearBought) last = i;
            var p = fam.Land[last];
            if (p.Farthings <= left) { left -= p.Farthings; fam.Land.RemoveAt(last); }
            else { fam.Land[last] = p with { Farthings = p.Farthings - left }; left = 0; }
        }
        return removed;
    }

    /// <summary>Primary sterility, fixed per woman from the seed (no draw from the demography stream).</summary>
    internal static bool Sterile(DynastyData dd, ulong seed, Person woman)
    {
        decimal share = dd.File.Demography.SterileShare;
        if (share <= 0) return false;
        var rng = Rng.ForSubsystem(seed ^ Rng.SplitMix64((ulong)(uint)woman.Id), "dynasty-sterility");
        return rng.NextUnit() < DynastyData.F(share);
    }

    private static Fixed MortalityAt(DynastyData dd, int age)
    {
        for (int i = 0; i < dd.MortalityToAge.Length; i++) if (age < dd.MortalityToAge[i]) return dd.MortalityRate[i];
        return Fixed.One;
    }

    private static void Demography(GameData data, WorldState s, int year)
    {
        var dd = data.Dynasty!;
        var st = s.Dynasty;
        var demo = dd.File.Demography;
        var rng = st.Demography;
        Fixed birthRate = DynastyData.F(demo.AnnualBirthRate) * DynastyData.AtYear(demo.FertilityTrend, year, Fixed.One);
        Fixed maleShare = DynastyData.F(demo.MaleBirthShare);
        Fixed deathTrend = DynastyData.AtYear(demo.MortalityTrend, year, Fixed.One);
        int n = st.People.Count; // births this year are not processed until next year
        for (int i = 0; i < n; i++)
        {
            var p = st.People[i];
            if (!p.Alive) continue;
            // Three draws per living person per year, whatever happens.
            Fixed uDeath = rng.NextUnit(), uBirth = rng.NextUnit(), uSex = rng.NextUnit();
            int age = p.Age(year);
            // Mortality over the year just past, by completed age at its start: a child born last January faces the infant rate.
            if (uDeath < MortalityAt(dd, age - 1) * deathTrend * Traits.Product(dd, p, t => t.Mortality)) { Die(data, s, p, year); continue; }
            if (p.Male || p.Spouse < 0 || age < demo.FertileFromAge || age > demo.FertileToAge) continue;
            var husband = st.People[p.Spouse];
            if (!husband.Alive || uBirth >= birthRate * Traits.Product(dd, p, t => t.Fertility) || Sterile(dd, s.Seed, p)) continue;
            bool male = uSex < maleShare;
            var child = NewPerson(dd, st, p.Family, male, year, (int)((uBirth.Raw ^ uSex.Raw) % (male ? dd.File.Names.Male.Count : dd.File.Names.Female.Count)),
                husband.Id, p.Id);
            var fam = st.Families[p.Family];
            if (fam.Firm >= 0)
                Press.PressSystem.Post(s, Press.WireKind.Birth, fam.Firm, -1, -1, male ? 1 : 0,
                    $"{GivenName(dd, husband)} and {GivenName(dd, p)} {Surname(dd, s, fam)}", child.Id);
            if (fam.Firm >= 0 && s.Firms[fam.Firm].IsPlayer)
                s.Log(fam.Firm, $"A {(male ? "son" : "daughter")}, {GivenName(dd, child)}, is born to {GivenName(dd, husband)} and {GivenName(dd, p)} {Surname(dd, s, fam)}.");
        }
    }

    private static void Die(GameData data, WorldState s, Person p, int year)
    {
        var dd = data.Dynasty!;
        p.DeathYear = year;
        s.Dynasty.SetManages(p, -1);
        var fam = s.Dynasty.Families[p.Family];
        if (fam.Firm >= 0 && p.Age(year) >= 16)
            Press.PressSystem.Post(s, Press.WireKind.Death, fam.Firm, -1, -1, p.Age(year), FullName(dd, s, p), p.Id);
        if (fam.Firm >= 0 && s.Firms[fam.Firm].IsPlayer)
        {
            // Say the know-how went with them only when it did: they knew a trade better than any living adult of the family.
            var lost = KnowHowLostWith(data, s, p, year);
            s.Log(fam.Firm, $"{FullName(dd, s, p)} has died, aged {p.Age(year)}."
                + (lost.Count > 0 ? $" What they knew of {string.Join(" and ", lost.Select(n => dd.Industries[n].Name.ToLowerInvariant()))} dies with them." : ""));
        }
        else if (p.Spouse >= 0)
        {
            // A player's daughter or son-in-law: tell the player too.
            var sp = s.Dynasty.People[p.Spouse];
            var other = s.Dynasty.Families[sp.BirthFamily];
            if (other.Firm >= 0 && s.Firms[other.Firm].IsPlayer && sp.BirthFamily != p.Family)
                s.Log(other.Firm, $"{FullName(dd, s, p)}, husband or wife of your {(sp.Male ? "son" : "daughter")} {GivenName(dd, sp)}, has died.");
        }
    }

    /// <summary>
    /// Industries whose family know-how falls (by more than 1%) with this person gone: an adult whose know-how there beat every other
    /// living adult member's (the family's know-how is the best of its adults'; sons-in-law count for their wives' families, not here).
    /// </summary>
    internal static List<int> KnowHowLostWith(GameData data, WorldState s, Person p, int year)
    {
        var dd = data.Dynasty!;
        var lost = new List<int>();
        int adult = dd.File.Demography.AdultAge;
        if (p.Age(year) < adult) return lost;
        Fixed eps = Fixed.FromDecimal(0.01m);
        for (int n = 0; n < dd.IndustryCount; n++)
        {
            Fixed best = Fixed.Zero;
            foreach (var o in s.Dynasty.People)
                if (o.Id != p.Id && o.Alive && o.Family == p.Family && o.Age(year) >= adult) best = Fixed.Max(best, o.KnowHow[n]);
            if (p.KnowHow[n] > best + eps) lost.Add(n);
        }
        return lost;
    }

    /// <summary>Head of family: eldest adult son of the late head, then other adult men, the widow, any adult, any member; else a cousin (firm) or extinction.</summary>
    private static void Succession(GameData data, WorldState s, FamilyState fam, int year)
    {
        var dd = data.Dynasty!;
        var st = s.Dynasty;
        if (fam.Head >= 0 && st.People[fam.Head].Alive && st.People[fam.Head].Family == fam.Index) return;
        int old = fam.Head;
        var line = SuccessionLine(data, s, fam, old, year);
        Person? pick = line.Count > 0 ? line[0].Person : null;
        bool player = fam.Firm >= 0 && s.Firms[fam.Firm].IsPlayer;
        if (pick is null)
        {
            if (fam.Firm < 0) { fam.Extinct = true; fam.Head = -1; return; }
            // A firm never dies with its family: a cousin inherits, knowing about half what the family knew.
            pick = NewPerson(dd, st, fam.Index, true, year - 30, (int)st.Spawn.NextUInt((uint)dd.File.Names.Male.Count));
            for (int i = 0; i < dd.IndustryCount; i++) pick.KnowHow[i] = fam.KnowHow[i] * Fixed.Half;
            if (player) s.Log(fam.Firm, $"The direct line has failed. A cousin, {FullName(dd, s, pick)}, inherits the firm.");
        }
        else if (player) s.Log(fam.Firm, $"{FullName(dd, s, pick)} is now head of the family.");
        fam.Head = pick.Id;
    }

    /// <summary>
    /// Who would head the family after <paramref name="old"/> (the head now, or the late head), best first, with each one's rank:
    /// 0 = an adult son of the late head, 1 = another adult man, 2 = the widow, 3 = any other adult, 4 = a minor. Ties go to the elder,
    /// then the lower id. The old head is left out. An empty line means a cousin inherits (firm) or the family dies out.
    /// </summary>
    internal static List<(Person Person, int Rank)> SuccessionLine(GameData data, WorldState s, FamilyState fam, int old, int year)
    {
        int minAge = data.Dynasty!.File.Demography.HeadMinAge;
        int Rank(Person p)
        {
            bool adult = p.Age(year) >= minAge;
            if (p.Male && adult && old >= 0 && p.Father == old) return 0;
            if (p.Male && adult) return 1;
            if (old >= 0 && p.Spouse == old) return 2;
            if (adult) return 3;
            return 4;
        }
        var line = new List<(Person, int)>();
        foreach (var p in s.Dynasty.Members(fam.Index)) if (p.Id != old) line.Add((p, Rank(p)));
        line.Sort((a, b) => a.Item2 != b.Item2 ? a.Item2.CompareTo(b.Item2)
            : a.Item1.BirthYear != b.Item1.BirthYear ? a.Item1.BirthYear.CompareTo(b.Item1.BirthYear) : a.Item1.Id.CompareTo(b.Item1.Id));
        return line;
    }

    /// <summary>
    /// Whether a member would leave at the coming January's departures, as things stand (ADR-040): a man of DepartAge or more that
    /// year who neither heads the family, is its heir, runs one of its works, nor is a firm family's son-in-law.
    /// </summary>
    internal static bool WouldDepart(GameData data, WorldState s, FamilyState fam, Person p, int janYear)
    {
        var st = s.Dynasty;
        if (!p.Alive || !p.Male || p.Age(janYear) < data.Dynasty!.File.Demography.DepartAge || p.Manages >= 0) return false;
        if (p.Family != fam.Index || fam.Head == p.Id || Heir(st, fam) == p.Id) return false;
        return !(p.Spouse >= 0 && st.People[p.Spouse].Alive && st.Families[st.People[p.Spouse].BirthFamily].Firm >= 0
                 && st.People[p.Spouse].BirthFamily != p.Family);
    }

    /// <summary>The heir presumptive: the eldest present son of the head (any age), else -1.</summary>
    internal static int Heir(DynastyState st, FamilyState fam)
    {
        if (fam.Head < 0) return -1;
        Person? best = null;
        foreach (var p in st.Members(fam.Index))
            if (p.Male && p.Father == fam.Head && (best is null || p.BirthYear < best.BirthYear)) best = p;
        return best?.Id ?? -1;
    }

    /// <summary>
    /// Younger sons leave the family's books at DepartAge unless they head it, are its heir or run one of its works
    /// (or one of their in-laws' works). Wife and young children go with them. This keeps each family a line, not a clan.
    /// </summary>
    private static void Departures(GameData data, WorldState s, int year)
    {
        var dd = data.Dynasty!;
        var st = s.Dynasty;
        int departAge = dd.File.Demography.DepartAge;
        var heirs = st.Families.Select(f => f.Extinct ? -1 : Heir(st, f)).ToArray();
        foreach (var p in st.People)
        {
            if (!p.Alive || !p.Male || p.Age(year) < departAge || p.Manages >= 0) continue;
            var fam = st.Families[p.Family];
            if (fam.Head == p.Id || heirs[fam.Index] == p.Id) continue;
            // A son-in-law of a firm family stays on the books: his in-laws may give him a works.
            if (p.Spouse >= 0 && st.People[p.Spouse].Alive && st.Families[st.People[p.Spouse].BirthFamily].Firm >= 0
                && st.People[p.Spouse].BirthFamily != p.Family) continue;
            p.LeftYear = year;
            foreach (var o in st.People)
                if (o.Alive && (o.Id == p.Spouse || (o.Father == p.Id && o.Age(year) < departAge))) { o.LeftYear = year; s.Dynasty.SetManages(o, -1); }
            if (IsPlayer(s, fam))
                s.Log(fam.Firm, $"{FullName(dd, s, p)}, with no place in the firm, leaves to make his own way in the Church, the Army or the law. " +
                                "Give a younger son a works to run if you want to keep him.");
        }
    }

    // ---------------------------------------------------------------------------------------------------------------
    // Know-how
    // ---------------------------------------------------------------------------------------------------------------

    /// <summary>Industries the head personally attends to: those of the family-run establishments, most establishments first.</summary>
    internal static List<int> HeadIndustries(GameData data, WorldState s, FamilyState fam)
    {
        var dd = data.Dynasty!;
        var counts = new int[dd.IndustryCount];
        if (fam.Firm >= 0)
        {
            foreach (var b in s.Buildings)
            {
                if (b.Firm != fam.Firm || Management.IsManaged(data, s, b) || DynastyManagement.Appointee(data, s, b) != null) continue;
                int n = dd.IndustryOfBuildingType[b.Type];
                if (n >= 0) counts[n] += b.Level;
            }
            int trade = TradeIndustry(dd);
            if (trade >= 0) foreach (var r in s.Routes) if (r.Firm == fam.Firm && !Management.IsManaged(data, s, r)) counts[trade]++;
        }
        else
            for (int n = 0; n < dd.IndustryCount; n++) counts[n] = fam.KnowHow[n].Raw > 0 ? (int)(fam.KnowHow[n] * 1000).Round() : 0;
        var order = Enumerable.Range(0, dd.IndustryCount).Where(n => counts[n] > 0).OrderByDescending(n => counts[n]).ThenBy(n => n).ToList();
        return order.Take(dd.File.KnowHow.AttentionIndustries).ToList();
    }

    internal static int TradeIndustry(DynastyData dd)
    {
        for (int i = 0; i < dd.IndustryCount; i++) if (dd.Industries[i].Id == "trade") return i;
        return -1;
    }

    private static void KnowHowAndSchooling(GameData data, WorldState s, int year)
    {
        var dd = data.Dynasty!;
        var st = s.Dynasty;
        var kh = dd.File.KnowHow;
        Fixed learn = DynastyData.F(kh.LearnByDoingPerYear), decay = DynastyData.F(kh.DecayPerYear), teach = DynastyData.F(kh.TeachRatePerYear);
        Fixed apprentice = DynastyData.F(kh.ApprenticeTeachMultiplier);
        int adult = dd.File.Demography.AdultAge;
        var practise = new bool[dd.IndustryCount];
        var headInd = new List<int>[st.Families.Count];
        for (int f = 0; f < st.Families.Count; f++) headInd[f] = st.Families[f].Extinct ? new List<int>() : HeadIndustries(data, s, st.Families[f]);

        // Teaching first, from last year's knowledge (so the order of people does not matter).
        var taught = new Fixed[st.People.Count][];
        foreach (var p in st.People)
        {
            if (!p.Alive) continue;
            int age = p.Age(year);
            if (age < kh.TeachFromAge || age > kh.TeachToAge || p.Education == EducationKind.School) continue;
            var fam = st.Families[p.Family];
            var gain = new Fixed[dd.IndustryCount];
            for (int n = 0; n < dd.IndustryCount; n++)
            {
                Fixed teacher = Fixed.Zero;
                if (p.Father >= 0 && st.People[p.Father].Alive) teacher = Fixed.Max(teacher, st.People[p.Father].KnowHow[n]);
                if (p.Mother >= 0 && st.People[p.Mother].Alive) teacher = Fixed.Max(teacher, st.People[p.Mother].KnowHow[n]);
                Fixed rate = teach;
                if (p.Education == EducationKind.Works && (p.ApprenticeIndustry < 0 || p.ApprenticeIndustry == n))
                {
                    // Apprenticed in the family works: learns from whoever in the family knows most, sons-in-law included.
                    teacher = Fixed.Max(teacher, fam.KnowHow[n]);
                    rate = teach * apprentice;
                }
                if (teacher > p.KnowHow[n]) gain[n] = rate * (teacher - p.KnowHow[n]);
            }
            taught[p.Id] = gain;
        }

        // ADR-028: a university college in the family's home town speeds its learning.
        var civicLearn = new Fixed[st.Families.Count];
        for (int i = 0; i < civicLearn.Length; i++) civicLearn[i] = Systems.InstitutionSystem.LearnFactor(data, s, st.Families[i].Firm);
        // ADR-036: works per industry per family (more works, faster learning) for the learning-by-doing rate.
        var worksIn = new int[st.Families.Count, dd.IndustryCount];
        if (dd.Tiers)
            foreach (var b in s.Buildings)
                if (st.OfFirm(b.Firm) is { } of && dd.IndustryOfBuildingType[b.Type] is int bn && bn >= 0) worksIn[of.Index, bn]++;
        foreach (var p in st.People)
        {
            if (!p.Alive) continue;
            int age = p.Age(year);
            var fam = st.Families[p.Family];
            Array.Clear(practise);
            if (age >= adult)
            {
                if (p.Manages >= 0)
                {
                    var b = s.Buildings.FirstOrDefault(x => x.Id == p.Manages);
                    if (b is null) s.Dynasty.SetManages(p, -1);
                    else if (dd.IndustryOfBuildingType[b.Type] is int n && n >= 0) practise[n] = true;
                }
                // The head attends to the family's works whoever she or he is (a widow heading the firm practises too).
                else if (p.Male && fam.Head == p.Id) foreach (var n in headInd[fam.Index]) practise[n] = true;
                else if (p.Male && p.Family == p.BirthFamily && headInd[fam.Index].Count > 0) practise[headInd[fam.Index][0]] = true;
            }
            bool track = fam.Firm >= 0 && !s.Firms[fam.Firm].IsAi;
            if (track)
            {
                p.PracticedLastYear = new Fixed[dd.IndustryCount];
                p.TaughtLastYear = new Fixed[dd.IndustryCount];
                p.DecayedLastYear = new Fixed[dd.IndustryCount];
                p.LearnYear = year;
            }
            for (int n = 0; n < dd.IndustryCount; n++)
            {
                Fixed k = p.KnowHow[n], k0 = k, kp;
                if (practise[n])
                {
                    // ADR-036: running works of tier t teaches only up to that tier's ceiling; already past it, nothing is lost.
                    Fixed ceiling = Experience.PracticeCeiling(data, s, fam, n, p.Manages);
                    Fixed rate = dd.Tiers ? Experience.LearnRate(dd, worksIn[fam.Index, n]) : learn;
                    if (k < ceiling) k += rate * Traits.LearnFactor(dd, p, n) * civicLearn[fam.Index] * (ceiling - k);
                }
                else if (age >= adult) k -= decay * k;
                kp = k;
                if (taught[p.Id] is { } g) k += g[n];
                p.KnowHow[n] = Fixed.Clamp(k, Fixed.Zero, Fixed.One);
                if (track)
                {
                    // Split the year's change: practice (or decay) first, then teaching, as computed; clamping trims teaching.
                    if (kp >= k0) p.PracticedLastYear[n] = kp - k0; else p.DecayedLastYear[n] = k0 - kp;
                    p.TaughtLastYear[n] = Fixed.Max(Fixed.Zero, p.KnowHow[n] - Fixed.Clamp(kp, Fixed.Zero, Fixed.One));
                }
            }
            // Schooling: fees while at school; the mark of a gentleman is kept for life.
            if (p.Education == EducationKind.School && age >= dd.File.Status.SchoolFromAge && age <= dd.File.Status.SchoolToAge)
            {
                if (Spendable(s, fam) >= dd.File.Status.SchoolingCostPerYearFarthings)
                {
                    Pay(s, fam, dd.File.Status.SchoolingCostPerYearFarthings);
                    p.Schooled = true;
                }
            }
            if (p.Education != EducationKind.None && age > Math2.MaxInt(kh.TeachToAge, dd.File.Status.SchoolToAge)) p.Education = EducationKind.None;
        }
    }

    // ---------------------------------------------------------------------------------------------------------------
    // Ranks and family know-how
    // ---------------------------------------------------------------------------------------------------------------

    /// <summary>Recompute family know-how, son-in-law loyalty, sigma (status rank) and wealth rank. Pure function of state.</summary>
    internal static void Recompute(GameData data, WorldState s)
    {
        var dd = data.Dynasty;
        var st = s.Dynasty;
        if (dd is null || !st.Enabled) return;
        Seats.Ensure(data, s);
        int year = s.Year(data);
        int adult = dd.File.Demography.AdultAge;
        Fixed silDiscount = DynastyData.F(dd.File.KnowHow.SonInLawFamilyDiscount);
        foreach (var fam in st.Families) Array.Clear(fam.KnowHow);
        foreach (var p in st.People)
        {
            if (!p.Alive || p.Age(year) < adult) continue;
            var fam = st.Families[p.Family];
            for (int n = 0; n < dd.IndustryCount; n++) fam.KnowHow[n] = Fixed.Max(fam.KnowHow[n], p.KnowHow[n]);
            // A husband's know-how also counts, discounted, for his wife's birth family (he is their son-in-law).
            if (p.Male && p.Spouse >= 0)
            {
                var wife = st.People[p.Spouse];
                if (wife.BirthFamily != p.Family)
                {
                    var wf = st.Families[wife.BirthFamily];
                    for (int n = 0; n < dd.IndustryCount; n++) wf.KnowHow[n] = Fixed.Max(wf.KnowHow[n], p.KnowHow[n] * silDiscount);
                    p.Lambda = SonInLawLambda(dd, st, p);
                }
            }
        }
        RankFamilies(st, f => f.Status, (f, v) => f.Sigma = v);
        var wealth = new long[st.Families.Count];
        foreach (var fam in st.Families) wealth[fam.Index] = fam.Extinct ? 0 : WealthOf(data, s, fam);
        RankFamilies(st, f => Fixed.FromRaw(wealth[f.Index]), (f, v) => f.WealthRank = v);
    }

    private static void RankFamilies(DynastyState st, Func<FamilyState, Fixed> key, Action<FamilyState, Fixed> set)
    {
        var live = st.Families.Where(f => !f.Extinct).OrderBy(f => key(f).Raw).ThenBy(f => f.Index).ToList();
        for (int i = 0; i < live.Count; i++) set(live[i], live.Count <= 1 ? Fixed.Half : Fixed.Ratio(i, live.Count - 1));
    }

    internal static Fixed SonInLawLambda(DynastyData dd, DynastyState st, Person husband)
    {
        var m = dd.File.Managers;
        var wife = st.People[husband.Spouse];
        int children = 0;
        foreach (var c in st.People) if (c.Alive && c.Father == husband.Id && c.Mother == wife.Id) children++;
        Fixed lam = DynastyData.F(m.SonInLawLambdaBase) + DynastyData.F(m.LambdaPerChild) * Math2.MinInt(children, 4)
            + DynastyData.F(m.LambdaPerSurplus) * Fixed.Clamp(husband.MatchSurplus, Fixed.Zero, Fixed.One);
        lam = Fixed.Clamp(lam, DynastyData.F(m.SonInLawLambdaMin), DynastyData.F(m.SonInLawLambdaMax));
        if (!wife.Alive) lam *= DynastyData.F(m.WidowerLambdaFactor);
        lam -= husband.LambdaPenalty;
        return Fixed.Clamp(lam, Fixed.Zero, Fixed.One);
    }

    // ---------------------------------------------------------------------------------------------------------------
    // AI families
    // ---------------------------------------------------------------------------------------------------------------

    private static void AiChoices(GameData data, WorldState s, int year)
    {
        var dd = data.Dynasty!;
        var st = s.Dynasty;
        int adult = dd.File.Demography.AdultAge;
        foreach (var fam in st.Families)
        {
            if (fam.Extinct || fam.Firm < 0) continue;
            var f = s.Firms[fam.Firm];
            if (!f.IsAi || f.Bankrupt) continue;
            // Appoint idle adult sons and sons-in-law to hired-managed works, best know-how match first.
            var free = st.Members(fam.Index).Where(p => p.Male && p.Age(year) >= adult && p.Manages < 0 && p.Id != fam.Head)
                .Concat(st.SonsInLaw(fam.Index).Where(p => p.Manages < 0 && p.Age(year) >= adult && !IsHeadOfOwnFamily(st, p))).ToList();
            foreach (var b in s.Buildings.Where(b => b.Firm == f.Index && Management.IsManaged(data, s, b)).ToList())
            {
                if (free.Count == 0) break;
                int n = dd.IndustryOfBuildingType[b.Type];
                var best = free.OrderByDescending(p => n >= 0 ? p.KnowHow[n].Raw : 0).ThenBy(p => p.Id).First();
                DynastyManagement.Appoint(data, s, fam, best, b);
                free.Remove(best);
            }
            long surplus = f.Cash - dd.File.Status.AiCashReserveFarthings;
            if (surplus > 0)
            {
                // A house's own appetite for land (a gentry estate buys more), else the common share.
                decimal share = dd.File.AiFamilies.FirstOrDefault(a => a.Id == fam.Id)?.LandShareOfSurplus ?? dd.File.Status.AiLandShareOfSurplus;
                long buy = DynastyData.F(share).MulRound(surplus);
                if (buy > 0) { f.Cash -= buy; f.InvestmentThisMonth += buy; fam.Land.Add(new LandParcel(buy, year)); }
            }
        }
    }

    internal static bool IsHeadOfOwnFamily(DynastyState st, Person p) => st.Families[p.Family].Head == p.Id && st.Families[p.Family].Firm >= 0;

    // ---------------------------------------------------------------------------------------------------------------
    // Status
    // ---------------------------------------------------------------------------------------------------------------

    /// <summary>Visible trade v in [0, 1]: running works in person, weighted by how much of the family's capital is in trade.</summary>
    internal static Fixed VisibleTrade(GameData data, WorldState s, FamilyState fam)
    {
        if (fam.Firm < 0)
            return fam.Class is SocialClass.Merchant or SocialClass.Manufacturer ? Fixed.Half : Fixed.Zero;
        var f = s.Firms[fam.Firm];
        if (f.Bankrupt) return Fixed.Zero;
        long plant = 0; bool runsInPerson = false; int est = 0;
        foreach (var b in s.Buildings)
        {
            if (b.Firm != f.Index) continue;
            est++;
            for (int l = 1; l <= b.Level; l++) plant += data.BuildingTypes[b.Type].BuildCostFarthings * l / 2;
            var ap = DynastyManagement.Appointee(data, s, b);
            if (ap != null ? ap.Family == fam.Index : !Management.IsManaged(data, s, b)) runsInPerson = true;
        }
        foreach (var r in s.Routes) if (r.Firm == f.Index) { est++; if (!Management.IsManaged(data, s, r)) runsInPerson = true; }
        if (est == 0) return Fixed.Zero;
        long land = fam.LandValue;
        Fixed share = plant + land <= 0 ? Fixed.One : Fixed.Ratio(plant, plant + land);
        return runsInPerson ? share : share * Fixed.FromDecimal(0.3m);
    }

    /// <summary>A family's status flows for the year: what feeds the stock (per source) and how fast it decays.</summary>
    public readonly record struct StatusFlows(Fixed Land, Fixed House, Fixed Schooling, Fixed Office, Fixed Titles, Fixed Wealth, Fixed DecayRate,
        Fixed BaseDecayRate, Fixed Character = default)
    {
        public Fixed Inflow => Land + House + Schooling + Office + Titles + Wealth + Character;
        public Fixed TradeDecayRate => DecayRate - BaseDecayRate;
    }

    internal static StatusFlows FlowsOf(GameData data, WorldState s, FamilyState fam, int year)
    {
        var dd = data.Dynasty!;
        var st = s.Dynasty;
        var sd = dd.File.Status;
        Fixed d0 = DynastyData.F(sd.BaseDepreciation), dtr = DynastyData.F(sd.TradeDepreciation), nu = DynastyData.F(sd.GentryTradeMultiplier);
        Fixed landPerK = DynastyData.F(sd.LandStatusPerThousandPounds);
        bool gentle = fam.Class is SocialClass.Gentry or SocialClass.Peer || fam.Title > 0;
        var head = Traits.HeadOf(st, fam);
        Fixed delta = d0 + dtr * VisibleTrade(data, s, fam) * (gentle ? Fixed.One + nu : Fixed.One) * Traits.Product(dd, head, t => t.TradeDecay);
        Fixed land = Fixed.Zero;
        foreach (var parcel in fam.Land)
        {
            // Bourdieu's slow conversion: land counts in full only after it has been held a generation.
            Fixed tenure = Fixed.Ratio(Math2.MinInt(year - parcel.YearBought, sd.LandMaturityYears), Math2.MaxInt(1, sd.LandMaturityYears));
            land += landPerK * Fixed.Ratio(parcel.Farthings, 960_000) * tenure;
        }
        // Diminishing returns: past a great estate, more acres add little standing.
        if (sd.LandStatusFullUpToFarthings > 0)
        {
            Fixed cap = landPerK * Fixed.Ratio(sd.LandStatusFullUpToFarthings, 960_000);
            if (land > cap) land = cap + (land - cap) * DynastyData.F(sd.LandStatusAboveCapShare);
        }
        Fixed house = fam.HouseStarted >= 0 && year - fam.HouseStarted >= sd.CountryHouseBuildYears ? DynastyData.F(sd.CountryHouseStatusPerYear) : Fixed.Zero;
        Fixed school = fam.Head >= 0 && st.People[fam.Head].Schooled ? DynastyData.F(sd.SchooledHeadStatusPerYear) : Fixed.Zero;
        Fixed office = ((fam.Magistrate ? DynastyData.F(sd.MagistrateStatusPerYear) : Fixed.Zero) + DynastyData.F(sd.MpStatusPerYearPerSeat) * fam.Seats)
            * Traits.Product(dd, head, t => t.OfficeStatus);
        Fixed titles = Fixed.Zero;
        if (fam.Title > 0 && fam.Title <= sd.Titles.Count)
            for (int t = 0; t < fam.Title; t++) titles += DynastyData.F(sd.Titles[t].StatusPerYear);
        // Town respectability: a substantial fortune (outside land) makes an alderman, a commissioner, a subscriber's name. Capped.
        long liquid = Math2.MaxLong(0, WealthOf(data, s, fam) - fam.LandValue);
        if (sd.WealthStatusCapFarthings > 0) liquid = Math2.MinLong(liquid, sd.WealthStatusCapFarthings);
        Fixed wealth = DynastyData.F(sd.WealthStatusPerThousandPounds) * Fixed.Ratio(liquid / 96, 10_000);
        return new StatusFlows(land, house, school, office, titles, wealth, delta, d0, Traits.Sum(dd, head, t => t.StatusPerYear));
    }

    private static void UpdateStatus(GameData data, WorldState s, int year)
    {
        foreach (var fam in s.Dynasty.Families)
        {
            if (fam.Extinct) continue;
            var fl = FlowsOf(data, s, fam, year);
            fam.Status = Fixed.Max(Fixed.Zero, (Fixed.One - fl.DecayRate) * fam.Status + fl.Inflow);
        }
    }

    /// <summary>
    /// Household drawings, monthly: (base + rate × wealth) × (1 + slope × σ) a year, paid from the firm's cash (or a background
    /// family's wealth). A family short of cash retrenches: it never borrows to keep up appearances.
    /// </summary>
    internal static void MonthEnd(GameData data, WorldState s)
    {
        var dd = data.Dynasty;
        var st = s.Dynasty;
        if (dd is null || !st.Enabled) return;
        var sd = dd.File.Status;
        Rents(data, s);
        if (sd.DrawingsBaseFarthings <= 0 && sd.DrawingsWealthRate == 0) return;
        foreach (var fam in st.Families)
        {
            if (fam.Extinct) continue;
            long yearly = DrawingsPerYear(data, s, fam);
            long month = yearly / GameClock.MonthsPerYear;
            if (fam.Firm >= 0)
            {
                var f = s.Firms[fam.Firm];
                if (f.Bankrupt) continue;
                // Working capital first: the house keeps a reserve plus two months' running costs, and draws at most a sixth
                // of what lies above it in any month.
                var lm = f.LastMonth;
                long reserve = sd.DrawingsReserveFarthings + 2 * (lm.Wages + lm.Purchases + lm.ProductionCosts + lm.Carriage + lm.Storage + lm.Interest);
                month = Math2.MinLong(month, Math2.MaxLong(0, f.Cash - reserve) / 6);
            }
            else month = Math2.MinLong(month, Math2.MaxLong(0, fam.Wealth));
            Pay(s, fam, month);
        }
    }

    /// <summary>
    /// The part of a year's drawings that the family's land brings on (Cem, 2026-12-14: land stays a status asset, explained on
    /// screen): the wealth-rate share of drawings on the land's value at today's standing. Leaves out land's lift to standing.
    /// </summary>
    public static long LandDrawingsPerYear(GameData data, WorldState s, FamilyState fam)
    {
        var sd = data.Dynasty!.File.Status;
        long raw = DynastyData.F(sd.DrawingsWealthRate).MulRound(fam.LandValue);
        return ((Fixed.One + DynastyData.F(sd.DrawingsStatusSlope) * fam.Sigma) * Traits.DrawingsFactor(data.Dynasty, s.Dynasty, fam)).MulRound(raw);
    }

    public static long DrawingsPerYear(GameData data, WorldState s, FamilyState fam)
    {
        var sd = data.Dynasty!.File.Status;
        long w = WealthOf(data, s, fam);
        long raw = sd.DrawingsBaseFarthings + DynastyData.F(sd.DrawingsWealthRate).MulRound(w);
        return ((Fixed.One + DynastyData.F(sd.DrawingsStatusSlope) * fam.Sigma) * Traits.DrawingsFactor(data.Dynasty, s.Dynasty, fam)).MulRound(raw);
    }

    internal static bool OfficeEligible(DynastyData dd, FamilyState fam, int year) => fam.Denomination switch
    {
        Denomination.Anglican => true,
        Denomination.Catholic => year >= dd.File.Status.CatholicOfficeYear,
        Denomination.Jewish => year >= 1858,
        _ => year >= dd.File.Status.DissenterOfficeYear,
    };

    private static bool ClassOpen(TitleDef def, SocialClass cls, int year)
    {
        foreach (var c in def.ClassFromYear)
            if (DynastyData.ParseClass(c.Class) == cls && year < c.Year) return false;
        return true;
    }

    private static void Offices(GameData data, WorldState s, int year)
    {
        var dd = data.Dynasty!;
        var st = s.Dynasty;
        var sd = dd.File.Status;
        Fixed jpSigma = DynastyData.F(sd.MagistrateMinSigma);
        foreach (var fam in st.Families)
        {
            if (fam.Extinct) continue;
            bool was = fam.Magistrate;
            var head = fam.Head >= 0 ? st.People[fam.Head] : null;
            fam.Magistrate = head is { Male: true } && head.Age(year) >= 21 && fam.LandValue >= sd.MagistrateMinLandFarthings
                && fam.Sigma >= jpSigma + Traits.Sum(dd, head, t => t.MagistrateSigma) && OfficeEligible(dd, fam, year);
            if (!was && fam.Magistrate && IsPlayer(s, fam))
                s.Log(fam.Firm, $"{FullName(dd, s, head!)} has been put in the commission of the peace: the family now has a magistrate.");
        }
        // Honours are rationed by quantity (a supply per decade), not by a status cut-off: positional, like everything else.
        for (int t = 0; t < sd.Titles.Count; t++)
        {
            var def = sd.Titles[t];
            Fixed supply = DynastyData.AtYear(def.PerDecadeByYear, year, DynastyData.F(def.PerDecade));
            st.TitleBacklog[t] = Fixed.Min(st.TitleBacklog[t] + supply / Fixed.FromInt(10), Fixed.FromInt(3));
            while (st.TitleBacklog[t] >= Fixed.One)
            {
                // Patronage, not a league table: the honour goes to one of the qualifying families (σ above the bar, an estate,
                // the lesser honour first for trade), drawn from a side stream keyed by year and honour.
                var pool = new List<FamilyState>();
                foreach (var fam in st.Families)
                {
                    if (fam.Extinct || fam.Title > t || fam.Sigma < DynastyData.F(def.MinSigma)) continue;
                    // A peerage goes to a landed family, or to a business family only once it holds the lesser honour.
                    if (t > 0 && fam.Title < t && fam.Class is SocialClass.Merchant or SocialClass.Manufacturer or SocialClass.Artisan) continue;
                    if (fam.LandValue < Math2.MaxLong(sd.MagistrateMinLandFarthings, def.MinLandFarthings)) continue;
                    if (!ClassOpen(def, fam.Class, year)) continue;
                    pool.Add(fam);
                }
                if (pool.Count == 0) break;
                var draw = Rng.ForSubsystem(s.Seed ^ Rng.SplitMix64(((ulong)(uint)year << 8) ^ ((ulong)(uint)t << 4) ^ (ulong)pool.Count), "dynasty-honours");
                var best = pool[(int)draw.NextUInt((uint)pool.Count)];
                best.Title = t + 1;
                best.Status += DynastyData.F(def.OnAward);
                st.TitleBacklog[t] -= Fixed.One;
                if (IsPlayer(s, best)) s.Log(best.Firm, $"The Crown has made the head of the family a {(t == 0 ? "baronet" : "peer of the realm")}.");
                if (best.Head >= 0)
                    Press.PressSystem.Post(s, t == 0 ? Press.WireKind.Baronetcy : Press.WireKind.Peerage, best.Firm, -1, -1, 0, FullName(dd, s, st.People[best.Head]));
            }
        }
    }

    private static void Patronage(GameData data, WorldState s)
    {
        var dd = data.Dynasty!;
        var sd = dd.File.Status;
        Fixed min = DynastyData.F(sd.PatronageMinSigma);
        foreach (var fam in s.Dynasty.Families)
        {
            fam.LastPatronage = 0;
            if (fam.Extinct || (fam.Seats <= 0 && fam.Title == 0) || fam.Sigma < min || min >= Fixed.One) continue;
            long income = ((fam.Sigma - min) / (Fixed.One - min) * Traits.Head(dd, s.Dynasty, fam, t => t.Patronage)).MulRound(sd.PatronageAnnualFarthings);
            if (income <= 0) continue;
            fam.LastPatronage = income;
            Pay(s, fam, -income);
            if (IsPlayer(s, fam)) s.Log(fam.Firm, $"Patronage: government contracts worth {Money.Format(income)} this year.");
        }
    }

    private static void ReplaceExtinct(GameData data, WorldState s, int year)
    {
        var dd = data.Dynasty!;
        var st = s.Dynasty;
        var newMoney = dd.File.BackgroundFamilies.Where(t => t.Class is "merchant" or "manufacturer").ToList();
        if (newMoney.Count == 0) return;
        int n = st.Families.Count;
        bool any = false;
        for (int i = 0; i < n; i++)
        {
            var f = st.Families[i];
            if (!f.Extinct || f.Firm >= 0 || f.Head == -2) continue;
            f.Head = -2; // replaced marker
            any = true;
            // Landed and professional lines pass to an heir-at-law (a cousin takes the name, the estate and any title);
            // a business line that dies out is replaced by new money.
            string cls = ClassId(f.Class);
            var heirs = dd.File.BackgroundFamilies.Where(t => t.Class == cls && t.Class is not ("merchant" or "manufacturer")).ToList();
            var pool = heirs.Count > 0 ? heirs : newMoney;
            var t = pool[(int)st.Spawn.NextUInt((uint)pool.Count)];
            var heir = SpawnBackground(dd, st, t, year, null, newMoney: heirs.Count == 0);
            if (heirs.Count > 0)
            {
                heir.Land.Clear();
                heir.Land.AddRange(f.Land);
                f.Land.Clear();
                Seats.Transfer(f, heir);
                heir.Title = f.Title;
                heir.Status = Fixed.Max(heir.Status, f.Status);
                heir.Wealth = Math2.MaxLong(heir.Wealth, f.Wealth);
            }
        }
        if (any) Recompute(data, s);
    }

    private static string ClassId(SocialClass c) => c switch
    {
        SocialClass.Peer => "peer", SocialClass.Gentry => "gentry", SocialClass.Professions => "professions",
        SocialClass.Merchant => "merchant", SocialClass.Manufacturer => "manufacturer", _ => "artisan",
    };

    // ---------------------------------------------------------------------------------------------------------------
    // Names
    // ---------------------------------------------------------------------------------------------------------------

    internal static bool IsPlayer(WorldState s, FamilyState fam) => fam.Firm >= 0 && s.Firms[fam.Firm].IsPlayer;
    public static string GivenName(DynastyData dd, Person p) => (p.Male ? dd.File.Names.Male : dd.File.Names.Female)[p.NameIndex];
    public static string Surname(DynastyData dd, WorldState s, FamilyState fam) => dd.File.Names.Surnames[fam.SurnameIndex];
    public static string FullName(DynastyData dd, WorldState s, Person p) =>
        GivenName(dd, p) + " " + Surname(dd, s, s.Dynasty.Families[p.Family]);
}
