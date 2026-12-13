using IRGuild.Sim.Data;
using IRGuild.Sim.Systems;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Commands;

/// <summary>Base for credit commands (ADR-014): resolves the firm and, optionally, a bank by id.</summary>
public abstract record CreditCommand(long Tick, string Firm) : SimCommand(Tick)
{
    private protected bool Resolve(GameData data, WorldState s, out Firm? f)
    {
        f = FindFirm(s, Firm);
        if (f is null || data.Credit is null || !s.Credit.Enabled) { Reject(s, f, "there are no banks in this game."); return false; }
        if (f.Bankrupt) { Reject(s, f, "the firm is bankrupt."); return false; }
        return true;
    }

    private protected static Bank? FindBank(WorldState s, Firm f, string id)
    {
        var b = s.Credit.Banks.FirstOrDefault(x => x.Id == id);
        if (b is null) Reject(s, f, "no such bank.");
        else if (b.Failed) { Reject(s, f, $"{b.Name} has failed."); return null; }
        return b;
    }

    private protected static bool CanPay(WorldState s, Firm f, long fee, string what)
    {
        if (f.Spendable >= fee) return true;
        Reject(s, f, $"not enough cash or credit for the {what} fee.");
        return false;
    }
}

/// <summary>Open an account at a bank in a town where the firm is at home or has a works. Free; the relationship starts at 0 months.</summary>
public sealed record OpenAccountCommand(long Tick, string Firm, string Bank) : CreditCommand(Tick, Firm)
{
    internal override void Apply(GameData data, WorldState s)
    {
        if (!Resolve(data, s, out var f)) return;
        var b = FindBank(s, f!, Bank);
        if (b is null) return;
        if (b.Relationship[f!.Index] >= 0) { Reject(s, f, $"you already bank with {b.Name}."); return; }
        if (!CreditSystem.Present(s, f, b.City)) { Reject(s, f, $"{b.Name} lends only to houses of {data.Cities[b.City].Name}: build a works there first."); return; }
        b.Relationship[f.Index] = 0;
        if (f.IsPlayer) s.Log(f.Index, $"You open an account with {b.Name}. Bankers lend to customers they know: an overdraft needs {data.Credit!.File.Overdraft.MinRelationshipMonths} months.");
    }
}

/// <summary>Arrange (or re-arrange) an overdraft at a bank for the limit it offers now. Pays the arrangement fee and commission.</summary>
public sealed record ArrangeOverdraftCommand(long Tick, string Firm, string Bank) : CreditCommand(Tick, Firm)
{
    internal override void Apply(GameData data, WorldState s)
    {
        if (!Resolve(data, s, out var f)) return;
        var b = FindBank(s, f!, Bank);
        if (b is null) return;
        var (limit, why) = CreditSystem.OverdraftOffer(data, s, f!, b);
        if (limit <= 0) { Reject(s, f, $"{b.Name} will not grant an overdraft: {why}."); return; }
        long fee = CreditSystem.OverdraftFee(data.Credit!, limit);
        if (!CanPay(s, f!, fee, "overdraft")) return;
        CreditSystem.ArrangeOverdraft(data, s, f!, b, limit);
        if (f!.IsPlayer) s.Log(f.Index, $"{b.Name} grants an overdraft of {Money.Format(limit)} (fee {Money.Format(fee)}), reviewed yearly.");
    }
}

/// <summary>Discount a bill of exchange at a bank: cash now (face less discount and fee), face repaid in TenorMonths. Renew = roll it over if the bank will.</summary>
public sealed record DiscountBillCommand(long Tick, string Firm, string Bank, long Farthings, int TenorMonths, bool Renew = false) : CreditCommand(Tick, Firm)
{
    internal override void Apply(GameData data, WorldState s)
    {
        if (!Resolve(data, s, out var f)) return;
        var b = FindBank(s, f!, Bank);
        if (b is null) return;
        var cd = data.Credit!;
        if (!cd.File.Bill.TenorsMonths.Contains(TenorMonths)) { Reject(s, f, $"bills run {string.Join(" or ", cd.File.Bill.TenorsMonths)} months."); return; }
        if (Farthings <= 0) { Reject(s, f, "the amount must be positive."); return; }
        var (face, why) = CreditSystem.BillOffer(data, s, f!, b);
        if (Farthings > face) { Reject(s, f, face <= 0 ? $"{b.Name} will not discount your bills: {why}." : $"{b.Name} will discount at most {Money.Format(face)}."); return; }
        var l = CreditSystem.DiscountBill(data, s, f!, b, Farthings, TenorMonths, Renew);
        if (f!.IsPlayer)
            s.Log(f.Index, $"{b.Name} discounts your {TenorMonths}-month bill for {Money.Format(Farthings)}; you receive {Money.Format(Farthings - l.InterestPaid - l.FeesPaid)} now.");
    }
}

/// <summary>Mortgage a works (Building = its id) or the family's land (Building = null) for Years. Pays the attorney's fee.</summary>
public sealed record TakeMortgageCommand(long Tick, string Firm, long? Building, long Farthings, int Years) : CreditCommand(Tick, Firm)
{
    internal override void Apply(GameData data, WorldState s)
    {
        if (!Resolve(data, s, out var f)) return;
        var cd = data.Credit!;
        if (!cd.File.Mortgage.TermsYears.Contains(Years)) { Reject(s, f, $"mortgages run {string.Join(", ", cd.File.Mortgage.TermsYears)} years."); return; }
        if (Farthings <= 0) { Reject(s, f, "the amount must be positive."); return; }
        long bid = Building ?? -1;
        var (max, why) = CreditSystem.MortgageOffer(data, s, f!, bid);
        if (Farthings > max) { Reject(s, f, max <= 0 ? $"no mortgage: {why}." : $"you can raise at most {Money.Format(max)} on it."); return; }
        long fee = CreditSystem.MortgageFee(cd, Farthings);
        if (f!.Spendable + Farthings < fee) { Reject(s, f, "not enough cash or credit for the attorney's fee."); return; }
        CreditSystem.TakeMortgage(data, s, f, bid, Farthings, Years);
        if (f.IsPlayer)
            s.Log(f.Index, $"You raise {Money.Format(Farthings)} on {(bid >= 0 ? "your works" : "the family's land")} for {Years} years at {CreditSystem.Percent(CreditSystem.Rate(data, s, LoanKind.Mortgage))} (fee {Money.Format(fee)}).");
    }
}

/// <summary>Take a partner: Kin = an in-law family, else a sleeping partner. Capital now for a share of each month's profit.</summary>
public sealed record TakePartnerCommand(long Tick, string Firm, long Farthings, bool Kin) : CreditCommand(Tick, Firm)
{
    internal override void Apply(GameData data, WorldState s)
    {
        if (!Resolve(data, s, out var f)) return;
        if (Farthings <= 0) { Reject(s, f, "the amount must be positive."); return; }
        var (max, why) = CreditSystem.PartnerOffer(data, s, f!, Kin);
        if (Farthings > max) { Reject(s, f, max <= 0 ? $"no partner: {why}." : $"a partner would put in at most {Money.Format(max)}."); return; }
        var l = CreditSystem.TakePartner(data, s, f!, Farthings, Kin);
        if (f!.IsPlayer)
            s.Log(f.Index, $"{(Kin ? "Your in-laws put" : "A sleeping partner puts")} {Money.Format(Farthings)} into the firm for {CreditSystem.Percent(l.ProfitShare)} of its monthly profit.");
    }
}

/// <summary>Repay a contract early: retire a bill or mortgage, buy out a partner, or close an overdraft (if the firm stays within its line).</summary>
public sealed record RepayLoanCommand(long Tick, string Firm, long Loan) : CreditCommand(Tick, Firm)
{
    internal override void Apply(GameData data, WorldState s)
    {
        if (!Resolve(data, s, out var f)) return;
        var l = s.Credit.Loans.FirstOrDefault(x => x.Id == Loan && x.Firm == f!.Index);
        if (l is null) { Reject(s, f, "no such contract."); return; }
        if (l.Kind == LoanKind.Overdraft)
        {
            s.Credit.Loans.Remove(l);
            long limit = Credit.Limit(data, s, f!);
            if (f!.Cash < -limit) { s.Credit.Loans.Add(l); s.Credit.Loans.Sort((a, b) => a.Id.CompareTo(b.Id)); Reject(s, f, "pay down the overdraft before closing it."); return; }
            f.CreditLimit = limit;
            if (f.IsPlayer) s.Log(f.Index, "Overdraft closed.");
            return;
        }
        if (f!.Spendable < l.Principal) { Reject(s, f, $"you need {Money.Format(l.Principal)} to repay it."); return; }
        f.Cash -= l.Principal;
        s.Credit.Loans.Remove(l);
        if (f.IsPlayer) s.Log(f.Index, $"Repaid {Money.Format(l.Principal)}.");
    }
}

/// <summary>Whether a bill is rolled over at maturity (if the bank will).</summary>
public sealed record SetBillRenewalCommand(long Tick, string Firm, long Loan, bool Renew) : CreditCommand(Tick, Firm)
{
    internal override void Apply(GameData data, WorldState s)
    {
        if (!Resolve(data, s, out var f)) return;
        var l = s.Credit.Loans.FirstOrDefault(x => x.Id == Loan && x.Firm == f!.Index && x.Kind == LoanKind.Bill);
        if (l is null) { Reject(s, f, "no such bill."); return; }
        l.Renew = Renew;
    }
}
