using IRGuild.Sim.Hashing;
using IRGuild.Sim.Numerics;

namespace IRGuild.Sim.Systems;

public enum BankKind { Private = 0, JointStock = 1 }

public enum LoanKind { Bill = 0, Overdraft = 1, Mortgage = 2, Partner = 3 }

/// <summary>A bank in a town (ADR-014). Index in <see cref="CreditState.Banks"/> is its id order; failed banks stay listed.</summary>
public sealed class Bank
{
    public required int Index { get; init; }
    public required string Id { get; init; }
    public required int City { get; init; }
    public required BankKind Kind { get; init; }
    public required string Name { get; init; }
    public required int FoundedYear { get; init; }
    /// <summary>Lending capacity now (grows yearly, less losses).</summary>
    public long Capacity { get; internal set; }
    /// <summary>Bad debts written off since founding.</summary>
    public long Losses { get; internal set; }
    public bool Failed { get; internal set; }
    public int FailedYear { get; internal set; } = -1;
    /// <summary>Months each firm has kept its account here (-1 = no account). [firm].</summary>
    public required int[] Relationship { get; init; }

    internal Bank Clone() => new()
    {
        Index = Index, Id = Id, City = City, Kind = Kind, Name = Name, FoundedYear = FoundedYear, Capacity = Capacity, Losses = Losses,
        Failed = Failed, FailedYear = FailedYear, Relationship = (int[])Relationship.Clone(),
    };
}

/// <summary>A credit contract. Bills and mortgages are bullet loans; an overdraft is a line; partner capital is equity with a profit share.</summary>
public sealed class Loan
{
    public required long Id { get; init; }
    public required int Firm { get; init; }
    public required LoanKind Kind { get; init; }
    /// <summary>Lending bank, or -1 (a mortgage from an attorney's client, a partner).</summary>
    public required int Bank { get; init; }
    /// <summary>Face value (bill), limit (overdraft), principal (mortgage), capital (partner).</summary>
    public long Principal { get; internal set; }
    /// <summary>Annual rate fixed at signing (bill discount, mortgage). Overdrafts float.</summary>
    public Fixed Rate { get; internal set; }
    public required long StartTick { get; init; }
    /// <summary>Tick when the principal falls due (bill, mortgage, a partner who gave notice); overdraft: next yearly review. -1 = none.</summary>
    public long DueTick { get; internal set; }
    public int TenorMonths { get; internal set; }
    public bool Renew { get; internal set; }
    /// <summary>Mortgaged works (building id), or -1.</summary>
    public long CollateralBuilding { get; init; } = -1;
    public bool CollateralLand { get; init; }
    /// <summary>Partner: share of positive operating profit paid out each month.</summary>
    public Fixed ProfitShare { get; init; }
    /// <summary>Partner from the in-law families (true) or a sleeping partner (false).</summary>
    public bool Kin { get; init; }
    /// <summary>Partner gave notice (repay at DueTick).</summary>
    public bool Notice { get; internal set; }
    public long FeesPaid { get; internal set; }
    public long InterestPaid { get; internal set; }

    internal Loan Clone() => (Loan)MemberwiseClone();
}

/// <summary>Per-firm credit standing that is not a contract.</summary>
public sealed class FirmCredit
{
    /// <summary>Smoothed monthly purchases and sales (trade credit and the real-bills limit).</summary>
    public long PurchasesTrend { get; internal set; }
    public long SalesTrend { get; internal set; }
    /// <summary>Trade credit available now (after panic cuts).</summary>
    public long TradeCreditLimit { get; internal set; }
    internal FirmCredit Clone() => (FirmCredit)MemberwiseClone();
}

/// <summary>All credit state (ADR-014). Hashed in full.</summary>
public sealed class CreditState
{
    public bool Enabled { get; private init; }
    public List<Bank> Banks { get; private init; } = new();
    public List<Loan> Loans { get; private init; } = new();
    public List<FirmCredit> Firms { get; private init; } = new();
    public int PanicMonthsLeft { get; internal set; }
    public Fixed PanicSeverity { get; internal set; }
    /// <summary>Index of the shock behind the current panic (-1 = a home-grown panic, or none).</summary>
    public int PanicShock { get; internal set; } = -1;
    public int PanicCount { get; internal set; }
    /// <summary>Banks failed in the current or last panic, and alive when it began.</summary>
    public int PanicBankFailures { get; internal set; }
    public int PanicBanksAtStart { get; internal set; }
    public int LastPanicYear { get; internal set; } = -1;
    public long NextLoanId { get; internal set; } = 1;

    public bool InPanic => PanicMonthsLeft > 0;

    public static CreditState Disabled() => new() { Enabled = false };
    internal static CreditState Create(int firms)
    {
        var s = new CreditState { Enabled = true };
        for (int i = 0; i < firms; i++) s.Firms.Add(new FirmCredit());
        return s;
    }

    internal CreditState Clone() => new()
    {
        Enabled = Enabled, Banks = Banks.Select(b => b.Clone()).ToList(), Loans = Loans.Select(l => l.Clone()).ToList(),
        Firms = Firms.Select(f => f.Clone()).ToList(), PanicMonthsLeft = PanicMonthsLeft, PanicSeverity = PanicSeverity,
        PanicShock = PanicShock, PanicCount = PanicCount, PanicBankFailures = PanicBankFailures, PanicBanksAtStart = PanicBanksAtStart,
        LastPanicYear = LastPanicYear, NextLoanId = NextLoanId,
    };

    internal void Hash(Action<long> w, Action<ulong> u)
    {
        w(Enabled ? 1 : 0);
        if (!Enabled) return;
        w(Banks.Count);
        foreach (var b in Banks)
        {
            u(Fnv1a.Hash64(b.Id)); w(b.City); w((long)b.Kind); u(Fnv1a.Hash64(b.Name)); w(b.FoundedYear); w(b.Capacity); w(b.Losses);
            w(b.Failed ? 1 : 0); w(b.FailedYear);
            foreach (var r in b.Relationship) w(r);
        }
        w(Loans.Count);
        foreach (var l in Loans)
        {
            w(l.Id); w(l.Firm); w((long)l.Kind); w(l.Bank); w(l.Principal); w(l.Rate.Raw); w(l.StartTick); w(l.DueTick); w(l.TenorMonths);
            w(l.Renew ? 1 : 0); w(l.CollateralBuilding); w(l.CollateralLand ? 1 : 0); w(l.ProfitShare.Raw); w(l.Kin ? 1 : 0); w(l.Notice ? 1 : 0);
            w(l.FeesPaid); w(l.InterestPaid);
        }
        w(Firms.Count);
        foreach (var f in Firms) { w(f.PurchasesTrend); w(f.SalesTrend); w(f.TradeCreditLimit); }
        w(PanicMonthsLeft); w(PanicSeverity.Raw); w(PanicShock); w(PanicCount); w(PanicBankFailures); w(PanicBanksAtStart); w(LastPanicYear); w(NextLoanId);
    }
}
