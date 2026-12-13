using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.Systems;
using IRGuild.Sim.World;

namespace IRGuild.Sim;

/// <summary>Credit (ADR-014): conditions, banks, every firm's contracts and the player's offers. Rates in permille per year.</summary>
public sealed record CreditSnapshot(
    CreditConditionsSnapshot Conditions,
    IReadOnlyList<BankSnapshot> Banks,
    IReadOnlyList<LoanSnapshot> Loans,
    IReadOnlyList<FirmCreditSnapshot> Firms,
    IReadOnlyList<CreditOffersSnapshot> Offers)
{
    /// <summary>What this (human-run) firm could sign now; null for AI firms.</summary>
    public CreditOffersSnapshot? OffersFor(string firm) => Offers.FirstOrDefault(o => o.Firm == firm);

    internal static CreditSnapshot? From(GameData data, WorldState s)
    {
        var cd = data.Credit;
        if (cd is null || !s.Credit.Enabled) return null;
        var cs = s.Credit;
        int year = s.Year(data);
        long Pm(Fixed f) => f.MulRound(1000);
        string? label = cs.InPanic ? cs.PanicShock >= 0 ? cd.File.Panics.Shocks[cs.PanicShock].Label : "A run on the banks" : null;
        var cond = new CreditConditionsSnapshot(
            Pm(cd.BankRate(year)), Pm(CreditSystem.ShadowRate(data, s)),
            CreditSystem.CapApplies(cd, LoanKind.Overdraft, year) ? Pm(CreditData.F(cd.File.Usury.CapAnnual)) : null,
            !CreditSystem.CapApplies(cd, LoanKind.Bill, year),
            Pm(CreditSystem.Rate(data, s, LoanKind.Bill)), Pm(CreditSystem.Rate(data, s, LoanKind.Overdraft)),
            Pm(CreditSystem.Rate(data, s, LoanKind.Mortgage)), Pm(CreditData.F(cd.File.TradeCredit.CostAnnual)),
            cs.InPanic, Pm(cs.PanicSeverity), cs.PanicMonthsLeft, label, Pm(CreditSystem.Availability(data, s)),
            Pm(CreditSystem.Utilisation(s)), cs.PanicCount, cs.LastPanicYear, cs.PanicBankFailures, cs.PanicBanksAtStart);

        var player = s.Firms.FirstOrDefault(f => f.IsPlayer);
        var banks = cs.Banks.Select(b => new BankSnapshot(b.Id, data.Cities[b.City].Id, b.Name, b.Kind == BankKind.JointStock ? "joint_stock" : "private",
            b.FoundedYear, b.Capacity, CreditSystem.Lent(s, b.Index), b.Losses, b.Failed, b.FailedYear,
            player is null ? -1 : b.Relationship[player.Index])).ToList();

        var loans = cs.Loans.Select(l => new LoanSnapshot(l.Id, s.Firms[l.Firm].Id, KindId(l.Kind), l.Bank >= 0 ? cs.Banks[l.Bank].Id : null,
            l.Bank >= 0 ? cs.Banks[l.Bank].Name : l.Kind == LoanKind.Partner ? (l.Kin ? "In-law family" : "Sleeping partner") : "Attorney's client",
            l.Principal, l.Kind == LoanKind.Overdraft ? Pm(CreditSystem.Rate(data, s, LoanKind.Overdraft)) : Pm(l.Rate), l.StartTick,
            l.DueTick, l.TenorMonths, l.Renew, l.CollateralBuilding >= 0 ? l.CollateralBuilding : null, l.CollateralLand,
            Pm(l.ProfitShare), l.Kin, l.Notice, l.FeesPaid, l.InterestPaid,
            l.Kind == LoanKind.Overdraft ? CreditSystem.Availability(data, s).MulRound(l.Principal) : l.Principal)).ToList();

        var firms = s.Firms.Select(f =>
        {
            var fc = cs.Firms[f.Index];
            long debt = Math2.MaxLong(0, -f.Cash), bills = 0, mortgages = 0, partners = 0;
            foreach (var l in cs.Loans)
                if (l.Firm == f.Index)
                    switch (l.Kind)
                    {
                        case LoanKind.Bill: bills += l.Principal; break;
                        case LoanKind.Mortgage: mortgages += l.Principal; break;
                        case LoanKind.Partner: partners += l.Principal; break;
                    }
            long assets = Math2.MaxLong(0, f.Cash) + Credit.Collateral(data, s, f) + CreditSystem.LandValue(s, f.Index);
            long totalDebt = debt + bills + mortgages;
            return new FirmCreditSnapshot(f.Id, fc.TradeCreditLimit, Math2.MinLong(debt, fc.TradeCreditLimit), debt, bills, mortgages, partners,
                assets, assets > 0 ? Fixed.Ratio(totalDebt, assets).MulRound(1000) : 0, fc.SalesTrend, fc.PurchasesTrend);
        }).ToList();

        return new CreditSnapshot(cond, banks, loans, firms, s.Firms.Where(f => !f.IsAi && !f.Bankrupt).Select(f => BuildOffers(data, s, f)).ToList());
    }

    public static string KindId(LoanKind k) => k switch
    {
        LoanKind.Bill => "bill", LoanKind.Overdraft => "overdraft", LoanKind.Mortgage => "mortgage", _ => "partner",
    };

    private static CreditOffersSnapshot BuildOffers(GameData data, WorldState s, Firm f)
    {
        var cd = data.Credit!;
        var banks = new List<BankOfferSnapshot>();
        foreach (var b in s.Credit.Banks)
        {
            if (b.Failed || !(b.Relationship[f.Index] >= 0 || CreditSystem.Present(s, f, b.City))) continue;
            var (od, odWhy) = CreditSystem.OverdraftOffer(data, s, f, b);
            var (bill, billWhy) = CreditSystem.BillOffer(data, s, f, b);
            banks.Add(new BankOfferSnapshot(b.Id, b.Relationship[f.Index] >= 0, b.Relationship[f.Index], od, od > 0 ? CreditSystem.OverdraftFee(cd, od) : 0,
                odWhy, bill, billWhy));
        }
        var mortgages = new List<MortgageOfferSnapshot>();
        var (land, landWhy) = CreditSystem.MortgageOffer(data, s, f, -1);
        mortgages.Add(new MortgageOfferSnapshot(null, "The family's land", land, land > 0 ? CreditSystem.MortgageFee(cd, land) : 0, landWhy));
        foreach (var b in s.Buildings)
        {
            if (b.Firm != f.Index) continue;
            var (m, why) = CreditSystem.MortgageOffer(data, s, f, b.Id);
            mortgages.Add(new MortgageOfferSnapshot(b.Id, $"{data.BuildingTypes[b.Type].Name}, {data.Cities[b.City].Name}", m,
                m > 0 ? CreditSystem.MortgageFee(cd, m) : 0, why));
        }
        var (kin, kinWhy) = CreditSystem.PartnerOffer(data, s, f, true);
        var (sleep, sleepWhy) = CreditSystem.PartnerOffer(data, s, f, false);
        return new CreditOffersSnapshot(f.Id, banks, mortgages, kin, kin > 0 ? CreditSystem.PartnerShare(data, s, f, kin).MulRound(1000) : 0, kinWhy,
            sleep, sleep > 0 ? CreditSystem.PartnerShare(data, s, f, sleep).MulRound(1000) : 0, sleepWhy,
            cd.File.Partner.FeeFarthings, cd.File.Bill.TenorsMonths.ToArray(), cd.File.Mortgage.TermsYears.ToArray(),
            cd.File.Bill.FeeFarthings, (long)(cd.File.Bill.FeeShare * 10000m));
    }
}

/// <summary>
/// BankRate: Bank of England rate. ShadowRate: what credit would cost uncapped (Bank Rate + panic premium). UsuryCap: null once
/// repealed (1854). BillsExempt: bills escape the cap (from 1833). Availability: share of normal lines and trade credit on offer.
/// </summary>
public sealed record CreditConditionsSnapshot(long BankRatePermille, long ShadowRatePermille, long? UsuryCapPermille, bool BillsExempt,
    long BillRatePermille, long OverdraftRatePermille, long MortgageRatePermille, long TradeCreditCostPermille,
    bool Panic, long PanicSeverityPermille, int PanicMonthsLeft, string? PanicLabel, long AvailabilityPermille, long UtilisationPermille,
    int PanicCount, int LastPanicYear, int LastPanicBankFailures, int LastPanicBanksAtStart);

/// <summary>A bank. YourRelationshipMonths: months the player has banked here (-1 = no account).</summary>
public sealed record BankSnapshot(string Id, string City, string Name, string Kind, int FoundedYear, long Capacity, long Lent, long Losses,
    bool Failed, int FailedYear, int YourRelationshipMonths);

/// <summary>A contract. Principal: face (bill), limit (overdraft), principal (mortgage), capital (partner). Available: the overdraft limit after panic cuts.</summary>
public sealed record LoanSnapshot(long Id, string Firm, string Kind, string? Bank, string Lender, long Principal, long RatePermille,
    long StartTick, long DueTick, int TenorMonths, bool Renew, long? CollateralBuilding, bool CollateralLand, long ProfitSharePermille,
    bool Kin, bool Notice, long FeesPaid, long InterestPaid, long Available);

/// <summary>Per firm: trade credit, what is owed by kind, assets (cash, plant, stock, land) and debt to assets.</summary>
public sealed record FirmCreditSnapshot(string Firm, long TradeCreditLimit, long TradeCreditUsed, long Overdrawn, long Bills, long Mortgages,
    long PartnerCapital, long Assets, long DebtToAssetsPermille, long SalesTrend, long PurchasesTrend);

public sealed record BankOfferSnapshot(string Bank, bool HasAccount, int RelationshipMonths, long OverdraftLimit, long OverdraftFee,
    string? OverdraftWhyNot, long BillFace, string? BillWhyNot);

public sealed record MortgageOfferSnapshot(long? Building, string Label, long MaxPrincipal, long Fee, string? WhyNot);

/// <summary>What a human-run firm could sign now. Bill fee = BillFeeFarthings + BillFeeBasisPoints/10000 × face.</summary>
public sealed record CreditOffersSnapshot(string Firm, IReadOnlyList<BankOfferSnapshot> Banks, IReadOnlyList<MortgageOfferSnapshot> Mortgages,
    long KinCapital, long KinSharePermille, string? KinWhyNot, long SleepingCapital, long SleepingSharePermille, string? SleepingWhyNot,
    long PartnerFee, int[] BillTenors, int[] MortgageTerms, long BillFeeFarthings, long BillFeeBasisPoints);
