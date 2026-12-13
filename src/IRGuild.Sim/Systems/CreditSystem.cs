using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Systems;

/// <summary>
/// Loan contracts and local banks (ADR-014): banks founded per town over time, five kinds of credit each with a fixed
/// arrangement fee, the usury cap turning panics into quantity rationing before 1833/1854, and panics that cut lines,
/// refuse renewals and break banks. All draws are keyed streams; all state is in <see cref="CreditState"/>.
/// </summary>
public static class CreditSystem
{
    private const int MonthTicks = GameClock.DaysPerMonth;
    private const int YearTicks = GameClock.DaysPerYear;

    // ───────────────────────── Setup and the yearly round ─────────────────────────

    /// <summary>Create the banks of the start year and give every firm an account at its home town's first bank.</summary>
    internal static void Init(GameData data, WorldState s)
    {
        var cd = data.Credit;
        if (cd is null) return;
        s.Credit = CreditState.Create(s.Firms.Count);
        FoundBanks(data, s, log: false);
        foreach (var f in s.Firms)
        {
            var b = FirstAliveBank(s, f.HomeCity);
            if (b != null) b.Relationship[f.Index] = cd.File.Banks.StartRelationshipMonths;
        }
    }

    /// <summary>January: banks' capacity grows, new banks open where a town is below its target, AI firms review their lines.</summary>
    internal static void Annual(GameData data, WorldState s)
    {
        var cd = data.Credit;
        if (cd is null || !s.Credit.Enabled) return;
        if (s.Tick > 0)
        {
            Fixed g = Fixed.One + CreditData.F(cd.File.Banks.CapacityGrowthAnnual);
            foreach (var b in s.Credit.Banks) if (!b.Failed) b.Capacity = g.MulRound(b.Capacity);
            FoundBanks(data, s, log: true);
        }
        foreach (var f in s.Firms)
        {
            if (f.Bankrupt || !f.IsAi) continue;
            // An AI house with no living account opens one at home; then takes the best line its bank offers.
            if (!s.Credit.Banks.Any(b => !b.Failed && b.Relationship[f.Index] >= 0))
            {
                var home = FirstAliveBank(s, f.HomeCity);
                if (home != null) home.Relationship[f.Index] = 0;
            }
            if (s.Credit.Loans.Any(l => l.Firm == f.Index && l.Kind == LoanKind.Overdraft)) continue;
            foreach (var b in s.Credit.Banks)
            {
                if (b.Failed || b.Relationship[f.Index] < 0) continue;
                var (limit, _) = OverdraftOffer(data, s, f, b);
                if (limit > 0 && f.Spendable >= OverdraftFee(cd, limit)) { ArrangeOverdraft(data, s, f, b, limit); break; }
            }
        }
    }

    private static Bank? FirstAliveBank(WorldState s, int city)
    {
        foreach (var b in s.Credit.Banks) if (!b.Failed && b.City == city) return b;
        return null;
    }

    private static void FoundBanks(GameData data, WorldState s, bool log)
    {
        var cd = data.Credit!;
        int year = s.Year(data);
        for (int c = 0; c < data.Cities.Count; c++)
        {
            var t = cd.TownOfCity[c];
            if (t is null) continue;
            int wantPrivate = CreditData.CountAt(t.PrivateBanks, year), wantJs = cd.JointStockTarget(t, year);
            int havePrivate = 0, haveJs = 0;
            foreach (var b in s.Credit.Banks)
                if (b.City == c && !b.Failed) { if (b.Kind == BankKind.Private) havePrivate++; else haveJs++; }
            // At game start a town gets its whole complement; later at most one new bank of each kind a year.
            int addP = wantPrivate - havePrivate, addJ = wantJs - haveJs;
            if (log) { addP = Math2.MinInt(addP, 1); addJ = Math2.MinInt(addJ, 1); }
            for (int i = 0; i < addP; i++) NewBank(data, s, c, BankKind.Private, year, log);
            for (int i = 0; i < addJ; i++) NewBank(data, s, c, BankKind.JointStock, year, log);
        }
    }

    private static void NewBank(GameData data, WorldState s, int city, BankKind kind, int year, bool log)
    {
        var cd = data.Credit!;
        var bf = cd.File.Banks;
        int n = 1;
        foreach (var b in s.Credit.Banks) if (b.City == city) n++;
        string cityName = data.Cities[city].Name;
        string name;
        if (kind == BankKind.JointStock)
            name = n % 2 == 0 ? $"{cityName} Banking Company" : $"{cityName} and District Bank";
        else
        {
            var rng = Random.Rng.ForSubsystem(s.Seed, $"credit:bankname:{city}:{n}");
            int a = (int)rng.NextUInt((uint)bf.Names.Count), c = (int)rng.NextUInt((uint)bf.Names.Count);
            if (c == a) c = (c + 1) % bf.Names.Count;
            name = $"{bf.Names[a]}, {bf.Names[c]} & Co.";
        }
        long cap = kind == BankKind.JointStock ? bf.JointStockCapacity1770Farthings : bf.PrivateCapacity1770Farthings;
        Fixed g = Fixed.One + CreditData.F(bf.CapacityGrowthAnnual);
        for (int y = data.Economy.StartYear; y < year; y++) cap = g.MulRound(cap);
        var bank = new Bank
        {
            Index = s.Credit.Banks.Count, Id = $"{data.Cities[city].Id}-{n}", City = city, Kind = kind, Name = name, FoundedYear = year,
            Capacity = cap, Relationship = Enumerable.Repeat(-1, s.Firms.Count).ToArray(),
        };
        s.Credit.Banks.Add(bank);
        if (log)
            foreach (var f in s.Firms)
                if (f.IsPlayer && !f.Bankrupt && Present(s, f, city))
                    s.Log(f.Index, $"{name} opens its doors in {cityName}{(kind == BankKind.JointStock ? ", a joint-stock bank with deep pockets" : "")}.");
    }

    /// <summary>A firm can bank in a town where it is at home or has a works.</summary>
    public static bool Present(WorldState s, Firm f, int city)
    {
        if (f.HomeCity == city) return true;
        foreach (var b in s.Buildings) if (b.Firm == f.Index && b.City == city) return true;
        return false;
    }

    // ───────────────────────── Prices and conditions ─────────────────────────

    public static bool CapApplies(CreditData cd, LoanKind kind, int year) =>
        year < cd.File.Usury.RepealedInYear && !(kind == LoanKind.Bill && year >= cd.File.Usury.BillsExemptFromYear);

    /// <summary>Shadow rate: Bank Rate plus the panic premium (what money would cost without a cap).</summary>
    public static Fixed ShadowRate(GameData data, WorldState s)
    {
        var cd = data.Credit!;
        Fixed r = cd.BankRate(s.Year(data));
        if (s.Credit.InPanic) r += s.Credit.PanicSeverity * CreditData.F(cd.File.Panics.PremiumMax);
        return r;
    }

    public static Fixed Rate(GameData data, WorldState s, LoanKind kind)
    {
        var cd = data.Credit!;
        Fixed spread = kind switch
        {
            LoanKind.Bill => CreditData.F(cd.File.Bill.Spread),
            LoanKind.Overdraft => CreditData.F(cd.File.Overdraft.Spread),
            LoanKind.Mortgage => CreditData.F(cd.File.Mortgage.Spread),
            _ => Fixed.Zero,
        };
        Fixed r = ShadowRate(data, s) + spread;
        return CapApplies(cd, kind, s.Year(data)) ? Fixed.Min(r, CreditData.F(cd.File.Usury.CapAnnual)) : r;
    }

    /// <summary>
    /// Share of normal credit on offer now. A panic cuts it by baseCut × severity; while the cap binds on bank lending the
    /// excess of the shadow rate over the cap is rationed by quantity instead of price (rationingPerPoint per unit of rate).
    /// </summary>
    public static Fixed Availability(GameData data, WorldState s)
    {
        var cd = data.Credit!;
        var p = cd.File.Panics;
        if (!s.Credit.InPanic) return Fixed.One;
        Fixed cut = s.Credit.PanicSeverity * CreditData.F(p.BaseCut);
        if (CapApplies(cd, LoanKind.Overdraft, s.Year(data)))
        {
            Fixed excess = ShadowRate(data, s) - CreditData.F(cd.File.Usury.CapAnnual);
            if (excess > Fixed.Zero) cut += excess * CreditData.F(p.RationingPerPoint);
        }
        return Fixed.One - Fixed.Min(cut, CreditData.F(p.MaxCut));
    }

    /// <summary>What a bank has committed: overdraft limits and bills it holds.</summary>
    public static long Lent(WorldState s, int bank, int exceptFirm = -1)
    {
        long v = 0;
        foreach (var l in s.Credit.Loans)
            if (l.Bank == bank && l.Firm != exceptFirm && (l.Kind == LoanKind.Overdraft || l.Kind == LoanKind.Bill)) v += l.Principal;
        return v;
    }

    private static long Exposure(WorldState s, int bank, int firm)
    {
        long v = 0;
        foreach (var l in s.Credit.Loans)
            if (l.Bank == bank && l.Firm == firm && (l.Kind == LoanKind.Overdraft || l.Kind == LoanKind.Bill)) v += l.Principal;
        return v;
    }

    /// <summary>Banking system utilisation: committed over capacity, across living banks.</summary>
    public static Fixed Utilisation(WorldState s)
    {
        long lent = 0, cap = 0;
        foreach (var b in s.Credit.Banks)
            if (!b.Failed) { cap += b.Capacity; lent += Lent(s, b.Index); }
        return cap <= 0 ? Fixed.Zero : Fixed.Ratio(lent, cap);
    }

    /// <summary>Most a bank will lend one firm in total, given availability: singleBorrowerShare of capacity, within what it has free.</summary>
    private static long BankRoom(GameData data, WorldState s, Bank b, Firm f)
    {
        var cd = data.Credit!;
        long cap = Availability(data, s).MulRound(b.Capacity);
        long single = CreditData.F(cd.File.Banks.SingleBorrowerShare).MulRound(cap) - Exposure(s, b.Index, f.Index);
        long free = cap - Lent(s, b.Index);
        return Math2.MaxLong(0, Math2.MinLong(single, free));
    }

    // ───────────────────────── Offers (what a firm could sign now) ─────────────────────────

    /// <summary>"4.5%" from a rate, without floating point.</summary>
    public static string Percent(Fixed r)
    {
        long pm = r.MulRound(1000);
        return pm % 10 == 0 ? $"{pm / 10}%" : $"{pm / 10}.{pm % 10}%";
    }

    public static long Fee(long fixedFee, decimal share, long amount) => fixedFee + CreditData.F(share).MulRound(amount);
    public static long OverdraftFee(CreditData cd, long limit) => Fee(cd.File.Overdraft.FeeFarthings, cd.File.Overdraft.CommissionShare, limit);
    public static long BillFee(CreditData cd, long face) => Fee(cd.File.Bill.FeeFarthings, cd.File.Bill.FeeShare, face);
    public static long MortgageFee(CreditData cd, long principal) => Fee(cd.File.Mortgage.FeeFarthings, cd.File.Mortgage.FeeShare, principal);

    /// <summary>Status multiplier on an overdraft: 1 + slope·(σ − ½), bounded. Bankers lent on character.</summary>
    public static Fixed StatusFactor(GameData data, WorldState s, Firm f)
    {
        var od = data.Credit!.File.Overdraft;
        Fixed sigma = Dynasty.StatusQuery.Sigma(data, s, f.Index);
        Fixed m = Fixed.One + CreditData.F(od.StatusSlope) * (sigma - Fixed.Half);
        return Fixed.Clamp(m, CreditData.F(od.StatusMin), CreditData.F(od.StatusMax));
    }

    /// <summary>The overdraft limit this bank would grant now (0 with the reason when it would not).</summary>
    public static (long Limit, string? Why) OverdraftOffer(GameData data, WorldState s, Firm f, Bank b)
    {
        var od = data.Credit!.File.Overdraft;
        if (f.Bankrupt) return (0, "the firm is bankrupt");
        if (b.Failed) return (0, "the bank has failed");
        if (b.Relationship[f.Index] < 0) return (0, "you keep no account here");
        if (b.Relationship[f.Index] < od.MinRelationshipMonths)
            return (0, $"the partners want {od.MinRelationshipMonths} months of your account first ({b.Relationship[f.Index]} so far)");
        if (Dynasty.StatusQuery.Sigma(data, s, f.Index) < CreditData.F(od.MinSigma)) return (0, "your family's standing is too low");
        long secured = (CreditData.F(od.CollateralShare) * StatusFactor(data, s, f)).MulRound(Credit.Collateral(data, s, f));
        long existing = 0;
        foreach (var l in s.Credit.Loans) if (l.Firm == f.Index && l.Kind == LoanKind.Overdraft) existing += l.Principal;
        long room = BankRoom(data, s, b, f) + Exposure(s, b.Index, f.Index) - BillsAt(s, f.Index, b.Index);
        long limit = Math2.MinLong(Availability(data, s).MulRound(secured) - existing + OverdraftAt(s, f.Index, b.Index), room);
        if (limit <= 0) return (0, secured <= 0 ? "you have no works or stock to secure a line" : "the bank has no more to lend you");
        return (limit, null);
    }

    private static long BillsAt(WorldState s, int firm, int bank)
    {
        long v = 0;
        foreach (var l in s.Credit.Loans) if (l.Firm == firm && l.Bank == bank && l.Kind == LoanKind.Bill) v += l.Principal;
        return v;
    }

    private static long OverdraftAt(WorldState s, int firm, int bank)
    {
        long v = 0;
        foreach (var l in s.Credit.Loans) if (l.Firm == firm && l.Bank == bank && l.Kind == LoanKind.Overdraft) v += l.Principal;
        return v;
    }

    /// <summary>Face value of bills this bank would discount now: the real-bills rule (a multiple of monthly sales) and its room.</summary>
    public static (long Face, string? Why) BillOffer(GameData data, WorldState s, Firm f, Bank b, long exceptLoan = -1)
    {
        var bill = data.Credit!.File.Bill;
        if (f.Bankrupt) return (0, "the firm is bankrupt");
        if (b.Failed) return (0, "the bank has failed");
        if (b.Relationship[f.Index] < 0) return (0, "you keep no account here");
        long outstanding = 0, self = 0;
        foreach (var l in s.Credit.Loans)
            if (l.Firm == f.Index && l.Kind == LoanKind.Bill) { if (l.Id == exceptLoan) self = l.Principal; else outstanding += l.Principal; }
        long real = CreditData.F(bill.SalesMonths).MulRound(s.Credit.Firms[f.Index].SalesTrend) - outstanding;
        long face = Math2.MinLong(real, BankRoom(data, s, b, f) + self);
        if (face <= 0) return (0, real <= 0 ? "you have no sales to draw bills against" : "the bank has no more to lend you");
        return (face, null);
    }

    /// <summary>Plant value of a works (half its build cost per level), the basis of a mortgage on it.</summary>
    public static long WorksValue(GameData data, Building b)
    {
        long v = 0;
        for (int l = 1; l <= b.Level; l++) v += data.BuildingTypes[b.Type].BuildCostFarthings * l / 2;
        return v;
    }

    public static long LandValue(WorldState s, int firm) => s.Dynasty.OfFirm(firm)?.LandValue ?? 0;

    /// <summary>Most that can be borrowed on a works (building id) or on the family's land (building = -1).</summary>
    public static (long Principal, string? Why) MortgageOffer(GameData data, WorldState s, Firm f, long building)
    {
        var m = data.Credit!.File.Mortgage;
        if (f.Bankrupt) return (0, "the firm is bankrupt");
        if (s.Credit.InPanic) return (0, "no one will lend on property in a panic");
        if (building >= 0)
        {
            var b = s.Buildings.FirstOrDefault(x => x.Id == building && x.Firm == f.Index);
            if (b is null) return (0, "no such works");
            if (s.Credit.Loans.Any(l => l.CollateralBuilding == building)) return (0, "the works is already mortgaged");
            long p = CreditData.F(m.WorksLtv).MulRound(WorksValue(data, b));
            return p > 0 ? (p, null) : (0, "the works is worth too little");
        }
        long land = LandValue(s, f.Index), used = 0;
        foreach (var l in s.Credit.Loans) if (l.Firm == f.Index && l.CollateralLand) used += l.Principal;
        long q = CreditData.F(m.LandLtv).MulRound(land) - used;
        return q > 0 ? (q, null) : (0, land <= 0 ? "the family holds no land" : "the land is mortgaged to its limit");
    }

    /// <summary>In-law families (wives' families, daughters' husbands' families): how many, and their combined wealth.</summary>
    public static (int Count, long Wealth) KinLenders(WorldState s, int firm)
    {
        var st = s.Dynasty;
        var fam = st.OfFirm(firm);
        if (fam is null) return (0, 0);
        var kin = new bool[st.Families.Count];
        foreach (var p in st.People)
        {
            if (!p.Alive) continue;
            if (p.Family == fam.Index && p.BirthFamily != fam.Index) kin[p.BirthFamily] = true;   // a wife's family
            if (p.BirthFamily == fam.Index && p.Family != fam.Index) kin[p.Family] = true;        // a daughter's husband's
        }
        int n = 0;
        long w = 0;
        for (int i = 0; i < kin.Length; i++)
        {
            if (!kin[i] || st.Families[i].Extinct) continue;
            n++;
            var kf = st.Families[i];
            w += kf.Firm >= 0 ? Math2.MaxLong(0, s.Firms[kf.Firm].Cash) + LandValue(s, kf.Firm) : kf.Wealth;
        }
        return (n, w);
    }

    /// <summary>Net worth for sizing a partner's share: cash, plant, stock and land less debts (partner capital excluded).</summary>
    public static long NetWorth(GameData data, WorldState s, Firm f)
    {
        long v = f.Cash + Credit.Collateral(data, s, f) + LandValue(s, f.Index);
        foreach (var l in s.Credit.Loans)
            if (l.Firm == f.Index && l.Kind is LoanKind.Bill or LoanKind.Mortgage or LoanKind.Partner) v -= l.Principal;
        return v;
    }

    public static (long Capital, string? Why) PartnerOffer(GameData data, WorldState s, Firm f, bool kin)
    {
        var p = data.Credit!.File.Partner;
        if (f.Bankrupt) return (0, "the firm is bankrupt");
        long existing = 0;
        foreach (var l in s.Credit.Loans) if (l.Firm == f.Index && l.Kind == LoanKind.Partner && l.Kin == kin) existing += l.Principal;
        if (kin)
        {
            var (n, w) = KinLenders(s, f.Index);
            if (n == 0) return (0, "no in-law family to ask");
            long c = CreditData.F(p.KinShareOfWealth).MulRound(w) - existing;
            return c > 0 ? (c, null) : (0, "your in-laws have put in all they will");
        }
        if (s.Credit.InPanic) return (0, "no one takes a share in a firm during a panic");
        if (Dynasty.StatusQuery.Sigma(data, s, f.Index) < CreditData.F(p.SleepingMinSigma)) return (0, "no one of means knows your family well enough");
        long q = CreditData.F(p.SleepingShareOfNetWorth).MulRound(NetWorth(data, s, f)) - existing;
        return q > 0 ? (q, null) : (0, "the firm is not worth enough to take a partner");
    }

    /// <summary>Share of each month's positive operating profit a partner putting in this capital will take.</summary>
    public static Fixed PartnerShare(GameData data, WorldState s, Firm f, long capital)
    {
        var p = data.Credit!.File.Partner;
        long nw = Math2.MaxLong(NetWorth(data, s, f), capital);
        return Fixed.Min(CreditData.F(p.MaxProfitShare), CreditData.F(p.ProfitPremium) * Fixed.Ratio(capital, nw + capital));
    }

    // ───────────────────────── Signing ─────────────────────────

    private static void Book(WorldState s, Firm f, Loan l, long cost)
    {
        f.Cash -= cost;
        f.InterestThisMonth += cost;
    }

    internal static Loan ArrangeOverdraft(GameData data, WorldState s, Firm f, Bank b, long limit)
    {
        var cd = data.Credit!;
        long fee = OverdraftFee(cd, limit);
        var existing = s.Credit.Loans.FirstOrDefault(l => l.Firm == f.Index && l.Bank == b.Index && l.Kind == LoanKind.Overdraft);
        if (existing != null) s.Credit.Loans.Remove(existing);
        var loan = new Loan
        {
            Id = s.Credit.NextLoanId++, Firm = f.Index, Kind = LoanKind.Overdraft, Bank = b.Index, Principal = limit, StartTick = s.Tick,
            DueTick = s.Tick + YearTicks,
        };
        loan.FeesPaid = fee;
        s.Credit.Loans.Add(loan);
        Book(s, f, loan, fee);
        f.CreditLimit = Credit.Limit(data, s, f);
        return loan;
    }

    /// <summary>Discount a bill: the firm receives face less discount and fee now and repays the face at maturity.</summary>
    internal static Loan DiscountBill(GameData data, WorldState s, Firm f, Bank b, long face, int tenor, bool renew)
    {
        var cd = data.Credit!;
        Fixed rate = Rate(data, s, LoanKind.Bill);
        long discount = (rate * Fixed.Ratio(tenor, GameClock.MonthsPerYear)).MulRound(face), fee = BillFee(cd, face);
        var loan = new Loan
        {
            Id = s.Credit.NextLoanId++, Firm = f.Index, Kind = LoanKind.Bill, Bank = b.Index, Principal = face, Rate = rate, StartTick = s.Tick,
            DueTick = s.Tick + (long)tenor * MonthTicks, TenorMonths = tenor, Renew = renew,
        };
        loan.FeesPaid = fee;
        loan.InterestPaid = discount;
        s.Credit.Loans.Add(loan);
        f.Cash += face;
        Book(s, f, loan, discount + fee);
        return loan;
    }

    internal static Loan TakeMortgage(GameData data, WorldState s, Firm f, long building, long principal, int years)
    {
        var cd = data.Credit!;
        long fee = MortgageFee(cd, principal);
        var loan = new Loan
        {
            Id = s.Credit.NextLoanId++, Firm = f.Index, Kind = LoanKind.Mortgage, Bank = -1, Principal = principal,
            Rate = Rate(data, s, LoanKind.Mortgage), StartTick = s.Tick, DueTick = s.Tick + (long)years * YearTicks, TenorMonths = years * 12,
            CollateralBuilding = building, CollateralLand = building < 0, Renew = true,
        };
        loan.FeesPaid = fee;
        s.Credit.Loans.Add(loan);
        f.Cash += principal;
        Book(s, f, loan, fee);
        return loan;
    }

    internal static Loan TakePartner(GameData data, WorldState s, Firm f, long capital, bool kin)
    {
        var cd = data.Credit!;
        long fee = cd.File.Partner.FeeFarthings;
        var loan = new Loan
        {
            Id = s.Credit.NextLoanId++, Firm = f.Index, Kind = LoanKind.Partner, Bank = -1, Principal = capital, StartTick = s.Tick, DueTick = -1,
            ProfitShare = PartnerShare(data, s, f, capital), Kin = kin,
        };
        loan.FeesPaid = fee;
        s.Credit.Loans.Add(loan);
        f.Cash += capital;
        Book(s, f, loan, fee);
        return loan;
    }

    // ───────────────────────── Month end ─────────────────────────

    /// <summary>Month end, before firms' accounts: relationships age, panics start, run and end, banks fail.</summary>
    internal static void MonthEnd(GameData data, WorldState s)
    {
        var cd = data.Credit;
        if (cd is null || !s.Credit.Enabled) return;
        var cs = s.Credit;
        var p = cd.File.Panics;
        foreach (var b in cs.Banks)
            if (!b.Failed)
                for (int i = 0; i < b.Relationship.Length; i++) if (b.Relationship[i] >= 0) b.Relationship[i]++;

        int year = s.Year(data), month = s.Month;
        Fixed util = Utilisation(s);
        if (cs.InPanic)
        {
            FailBanks(data, s, util);
            cs.PanicMonthsLeft--;
            if (cs.PanicMonthsLeft == 0)
                Broadcast(s, cs.PanicBankFailures > 0
                    ? $"The panic is over. {cs.PanicBankFailures} of {cs.PanicBanksAtStart} banks stopped payment."
                    : "The panic is over. The banks held.");
            return;
        }
        long abs = (long)year * 12 + month;
        Fixed hazard = CreditData.F(p.BaseMonthlyHazard);
        int shock = -1;
        for (int i = 0; i < p.Shocks.Count; i++)
        {
            var sh = p.Shocks[i];
            long from = (long)sh.Year * 12 + (sh.FromMonth - 1);
            if (abs >= from && abs < from + sh.Months) { hazard += CreditData.F(sh.Hazard); if (shock < 0) shock = i; }
        }
        Fixed thr = CreditData.F(p.UtilisationThreshold);
        if (util > thr) hazard += CreditData.F(p.UtilisationSlope) * (util - thr);
        var rng = Random.Rng.ForSubsystem(s.Seed, $"credit:panic:{s.Tick}");
        Fixed u = rng.NextUnit(), u2 = rng.NextUnit(), u3 = rng.NextUnit();
        if (u >= hazard) return;
        Fixed weight = shock >= 0 ? CreditData.F(p.Shocks[shock].Weight) : CreditData.F(p.RandomPanicWeight);
        Fixed minSev = CreditData.F(p.MinSeverity);
        cs.PanicSeverity = Fixed.Min(Fixed.One, weight * (minSev + (Fixed.One - minSev) * u2));
        cs.PanicMonthsLeft = p.MinMonths + (int)u3.MulRound(p.MaxMonths - p.MinMonths + 1) ;
        if (cs.PanicMonthsLeft > p.MaxMonths) cs.PanicMonthsLeft = p.MaxMonths;
        cs.PanicShock = shock;
        cs.PanicCount++;
        cs.LastPanicYear = year;
        cs.PanicBankFailures = 0;
        cs.PanicBanksAtStart = cs.Banks.Count(b => !b.Failed);
        string label = shock >= 0 ? p.Shocks[shock].Label : "A run on the banks";
        string how = CapApplies(cd, LoanKind.Overdraft, year)
            ? "With interest capped by the usury laws, bankers ration credit: lines are cut and bills refused."
            : "Bank Rate climbs and lines are cut.";
        Broadcast(s, $"Panic! {label}. {how}");
    }

    private static void Broadcast(WorldState s, string msg)
    {
        foreach (var f in s.Firms) if (f.IsPlayer && !f.Bankrupt) s.Log(f.Index, msg);
    }

    private static void FailBanks(GameData data, WorldState s, Fixed util)
    {
        var cd = data.Credit!;
        var cs = s.Credit;
        Fixed basep = cs.PanicSeverity * CreditData.F(cd.File.Panics.BankFailurePerMonth);
        int year = s.Year(data);
        foreach (var b in cs.Banks)
        {
            if (b.Failed) continue;
            Fixed own = b.Capacity > 0 ? Fixed.Ratio(Lent(s, b.Index), b.Capacity) : Fixed.One;
            Fixed loss = b.Capacity > 0 ? Fixed.Ratio(b.Losses, b.Capacity) : Fixed.One;
            Fixed pr = basep * (Fixed.One + own + loss);
            var rng = Random.Rng.ForSubsystem(s.Seed, $"credit:fail:{s.Tick}:{b.Index}");
            if (rng.NextUnit() >= pr) continue;
            b.Failed = true;
            b.FailedYear = year;
            cs.PanicBankFailures++;
            foreach (var f in s.Firms)
            {
                if (f.Bankrupt) continue;
                bool hadAccount = b.Relationship[f.Index] >= 0;
                bool hadLine = s.Credit.Loans.RemoveAll(l => l.Firm == f.Index && l.Bank == b.Index && l.Kind == LoanKind.Overdraft) > 0;
                if (hadLine) f.CreditLimit = Credit.Limit(data, s, f);
                if (f.IsPlayer && (hadAccount || Present(s, f, b.City)))
                    s.Log(f.Index, $"{b.Name} of {data.Cities[b.City].Name} has stopped payment.{(hadLine ? " Your overdraft there is gone." : "")}{(BillsAt(s, f.Index, b.Index) > 0 ? " Your bills with them still fall due and cannot be renewed." : "")}");
            }
            Array.Fill(b.Relationship, -1);
        }
    }

    /// <summary>
    /// One firm's month end, before its books close: trends, interest on the overdrawn balance, mortgage interest, partners'
    /// shares, bills and mortgages falling due (renewed if the lender will), overdraft reviews, trade credit for next month.
    /// </summary>
    internal static void FirmMonthEnd(GameData data, WorldState s, Firm f)
    {
        var cd = data.Credit;
        if (cd is null || !s.Credit.Enabled)
        {
            LegacyInterest(data, s, f);
            return;
        }
        var cs = s.Credit;
        var fc = cs.Firms[f.Index];
        int sm = Math2.MaxInt(1, cd.File.TradeCredit.SmoothingMonths);
        fc.PurchasesTrend += (f.PurchasesThisMonth - fc.PurchasesTrend) / sm;
        fc.SalesTrend += (f.SalesThisMonth - fc.SalesTrend) / sm;
        Fixed avail = Availability(data, s);
        Fixed perMonth = Fixed.Ratio(1, GameClock.MonthsPerYear);

        // Interest on the overdrawn balance: overdraft rate up to the lines, the trade-credit cost beyond.
        if (f.Cash < 0)
        {
            long owed = -f.Cash, od = 0;
            foreach (var l in cs.Loans) if (l.Firm == f.Index && l.Kind == LoanKind.Overdraft) od += avail.MulRound(l.Principal);
            long atOd = Math2.MinLong(owed, od);
            long interest = (Rate(data, s, LoanKind.Overdraft) * perMonth).MulRound(atOd)
                            + (CreditData.F(cd.File.TradeCredit.CostAnnual) * perMonth).MulRound(owed - atOd);
            var first = cs.Loans.FirstOrDefault(l => l.Firm == f.Index && l.Kind == LoanKind.Overdraft);
            if (first != null && atOd > 0) first.InterestPaid += interest;
            f.Cash -= interest;
            f.InterestThisMonth += interest;
        }

        // Partners' shares come out of this month's operating profit, before anything else is booked against it.
        long op = f.OperatingProfitThisMonth;
        var loans = cs.Loans.Where(l => l.Firm == f.Index).ToList();
        foreach (var l in loans)
        {
            if (l.Kind == LoanKind.Partner && op > 0)
            {
                long share = l.ProfitShare.MulRound(op);
                l.InterestPaid += share;
                f.Cash -= share;
                f.InterestThisMonth += share;
            }
            if (l.Kind == LoanKind.Mortgage)
            {
                long i = (l.Rate * perMonth).MulRound(l.Principal);
                l.InterestPaid += i;
                f.Cash -= i;
                f.InterestThisMonth += i;
            }
        }

        foreach (var l in loans)
        {
            if (!cs.Loans.Contains(l)) continue;
            switch (l.Kind)
            {
                case LoanKind.Bill: BillDue(data, s, f, l); break;
                case LoanKind.Mortgage: MortgageDue(data, s, f, l); break;
                case LoanKind.Partner: PartnerMonth(data, s, f, l); break;
                case LoanKind.Overdraft: OverdraftReview(data, s, f, l); break;
            }
        }
        fc.TradeCreditLimit = avail.MulRound(CreditData.F(cd.File.TradeCredit.Months).MulRound(fc.PurchasesTrend));
    }

    private static void LegacyInterest(GameData data, WorldState s, Firm f)
    {
        if (f.Cash >= 0) return;
        long interest = (data.Economy.CreditInterestAnnual / Fixed.FromInt(GameClock.MonthsPerYear)).MulRound(-f.Cash);
        f.Cash -= interest;
        f.InterestThisMonth += interest;
    }

    private static void BillDue(GameData data, WorldState s, Firm f, Loan l)
    {
        if (l.DueTick > s.Tick + 1) return;
        var cd = data.Credit!;
        var b = s.Credit.Banks[l.Bank];
        string? why = null;
        if (!l.Renew) why = "";
        else if (b.Failed) why = $"{b.Name} has failed";
        else
        {
            var rng = Random.Rng.ForSubsystem(s.Seed, $"credit:renew:{s.Tick}:{l.Id}");
            Fixed u = rng.NextUnit();
            if (s.Credit.InPanic && u < s.Credit.PanicSeverity * CreditData.F(cd.File.Panics.RenewalRefusal)) why = $"{b.Name} refuses to renew it in the panic";
            else if (BillOffer(data, s, f, b, l.Id).Face < l.Principal) why = $"{b.Name} will not renew it: your sales no longer cover it";
        }
        if (why is null)
        {
            Fixed rate = Rate(data, s, LoanKind.Bill);
            long discount = (rate * Fixed.Ratio(l.TenorMonths, GameClock.MonthsPerYear)).MulRound(l.Principal), fee = BillFee(cd, l.Principal);
            l.Rate = rate;
            l.DueTick += (long)l.TenorMonths * MonthTicks;
            l.FeesPaid += fee;
            l.InterestPaid += discount;
            Book(s, f, l, discount + fee);
            return;
        }
        f.Cash -= l.Principal;
        s.Credit.Loans.Remove(l);
        if (f.IsPlayer)
            s.Log(f.Index, why.Length == 0 ? $"Your bill for {Money.Format(l.Principal)} with {b.Name} is paid off."
                : $"Your bill for {Money.Format(l.Principal)} falls due and {why}. You pay it from cash.");
    }

    private static void MortgageDue(GameData data, WorldState s, Firm f, Loan l)
    {
        bool gone = l.CollateralBuilding >= 0 && !s.Buildings.Any(b => b.Id == l.CollateralBuilding && b.Firm == f.Index);
        if (!gone && l.DueTick > s.Tick + 1) return;
        var cd = data.Credit!;
        if (!gone && !s.Credit.InPanic)
        {
            long fee = MortgageFee(cd, l.Principal);
            l.Rate = Rate(data, s, LoanKind.Mortgage);
            l.DueTick += (long)l.TenorMonths * MonthTicks;
            l.FeesPaid += fee;
            Book(s, f, l, fee);
            if (f.IsPlayer) s.Log(f.Index, $"Your mortgage of {Money.Format(l.Principal)} is renewed for {l.TenorMonths / 12} years (fee {Money.Format(fee)}).");
            return;
        }
        f.Cash -= l.Principal;
        s.Credit.Loans.Remove(l);
        if (f.IsPlayer)
            s.Log(f.Index, gone ? $"The works under your mortgage is gone: the {Money.Format(l.Principal)} is called in."
                : $"Your mortgage of {Money.Format(l.Principal)} falls due in a panic and the lender will not renew. You repay it.");
    }

    private static void PartnerMonth(GameData data, WorldState s, Firm f, Loan l)
    {
        var p = data.Credit!.File.Partner;
        if (l.Notice)
        {
            if (l.DueTick > s.Tick + 1) return;
            f.Cash -= l.Principal;
            s.Credit.Loans.Remove(l);
            if (f.IsPlayer) s.Log(f.Index, $"Your partner withdraws {Money.Format(l.Principal)} of capital.");
            return;
        }
        if (l.Kin || !s.Credit.InPanic) return;
        var rng = Random.Rng.ForSubsystem(s.Seed, $"credit:partner:{s.Tick}:{l.Id}");
        if (rng.NextUnit() >= s.Credit.PanicSeverity * CreditData.F(p.PanicWithdrawal)) return;
        l.Notice = true;
        l.DueTick = s.Tick + (long)p.NoticeMonths * MonthTicks;
        if (f.IsPlayer) s.Log(f.Index, $"Your sleeping partner takes fright and gives notice: {Money.Format(l.Principal)} to repay in {p.NoticeMonths} months.");
    }

    private static void OverdraftReview(GameData data, WorldState s, Firm f, Loan l)
    {
        if (l.DueTick > s.Tick + 1) return;
        var cd = data.Credit!;
        var b = s.Credit.Banks[l.Bank];
        var (limit, why) = OverdraftOffer(data, s, f, b);
        if (limit <= 0)
        {
            s.Credit.Loans.Remove(l);
            if (f.IsPlayer) s.Log(f.Index, $"{b.Name} reviews your account and withdraws your overdraft: {why}.");
            return;
        }
        long commission = CreditData.F(cd.File.Overdraft.CommissionShare).MulRound(limit);
        if (f.IsPlayer && limit != l.Principal)
            s.Log(f.Index, $"{b.Name} reviews your account: your overdraft is now {Money.Format(limit)} (commission {Money.Format(commission)}).");
        l.Principal = limit;
        l.DueTick += YearTicks;
        l.FeesPaid += commission;
        Book(s, f, l, commission);
    }

    /// <summary>Revolving credit open to the firm now: trade credit plus its overdraft lines, cut in a panic.</summary>
    internal static long Limit(GameData data, WorldState s, Firm f)
    {
        if (f.Bankrupt) return 0;
        var cs = s.Credit;
        long v = cs.Firms[f.Index].TradeCreditLimit, od = 0;
        foreach (var l in cs.Loans) if (l.Firm == f.Index && l.Kind == LoanKind.Overdraft) od += l.Principal;
        return v + Availability(data, s).MulRound(od);
    }

    /// <summary>After the distress count: mortgagees foreclose on a firm long beyond its line.</summary>
    internal static void AfterDistress(GameData data, WorldState s, Firm f)
    {
        var cd = data.Credit;
        if (cd is null || !s.Credit.Enabled || f.Bankrupt || f.MonthsInDebt < cd.File.Mortgage.ForeclosureMonths) return;
        Loan? m = null;
        foreach (var l in s.Credit.Loans)
            if (l.Firm == f.Index && l.Kind == LoanKind.Mortgage && (m is null || l.Principal > m.Principal)) m = l;
        if (m is null) return;
        s.Credit.Loans.Remove(m);
        if (m.CollateralBuilding >= 0)
        {
            var b = s.Buildings.FirstOrDefault(x => x.Id == m.CollateralBuilding);
            if (b != null)
            {
                long surplus = Math2.MaxLong(0, WorksValue(data, b) - m.Principal);
                s.Buildings.Remove(b);
                f.Cash += surplus;
                if (f.IsPlayer)
                    s.Log(f.Index, $"Your mortgagee forecloses: the {data.BuildingTypes[b.Type].Name} in {data.Cities[b.City].Name} is sold{(surplus > 0 ? $", and {Money.Format(surplus)} over the debt comes back to you" : "")}.");
            }
        }
        else
        {
            long taken = ForecloseLand(data, s, f.Index, Math2.MinLong(LandValue(s, f.Index), m.Principal));
            if (f.IsPlayer) s.Log(f.Index, $"Your mortgagee forecloses on {Money.Format(taken)} of the family's land.");
        }
        f.CreditLimit = Credit.Limit(data, s, f);
    }

    /// <summary>Take land, newest parcels first (old land carries the most standing). Until StatusQuery.ForecloseLand lands.</summary>
    private static long ForecloseLand(GameData data, WorldState s, int firm, long farthings)
    {
        var fam = s.Dynasty.OfFirm(firm);
        if (fam is null || farthings <= 0) return 0;
        long left = farthings;
        while (left > 0 && fam.Land.Count > 0)
        {
            int last = fam.Land.Count - 1;
            for (int i = 0; i < fam.Land.Count; i++) if (fam.Land[i].YearBought > fam.Land[last].YearBought) last = i;
            var p = fam.Land[last];
            if (p.Farthings <= left) { left -= p.Farthings; fam.Land.RemoveAt(last); }
            else { fam.Land[last] = p with { Farthings = p.Farthings - left }; left = 0; }
        }
        if (data.Dynasty != null) Dynasty.DynastySystem.Recompute(data, s);
        return farthings - left;
    }

    /// <summary>A bankrupt firm's contracts are written off: banks book the bills and the drawn overdraft as losses.</summary>
    internal static void OnBankrupt(GameData data, WorldState s, Firm f)
    {
        if (data.Credit is null || !s.Credit.Enabled) return;
        long drawn = Math2.MaxLong(0, -f.Cash);
        foreach (var l in s.Credit.Loans)
        {
            if (l.Firm != f.Index || l.Bank < 0) continue;
            var b = s.Credit.Banks[l.Bank];
            long loss = l.Kind == LoanKind.Bill ? l.Principal : Math2.MinLong(drawn, l.Principal);
            if (l.Kind == LoanKind.Overdraft) drawn -= loss;
            b.Losses += loss;
            b.Capacity = Math2.MaxLong(0, b.Capacity - loss);
        }
        s.Credit.Loans.RemoveAll(l => l.Firm == f.Index);
        foreach (var b in s.Credit.Banks) b.Relationship[f.Index] = -1;
    }
}
