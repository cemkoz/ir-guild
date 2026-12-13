using IRGuild.Sim.Commands;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.Systems;

namespace IRGuild.Sim.Tests;

/// <summary>Loan contracts and local banks (ADR-014).</summary>
public class CreditTests
{
    private const string P = Simulation.PlayerFirmId;

    private static Simulation Gentry() => new(TestData.Load(), 42, "gentry");

    [Fact]
    public void Towns_StartWithFewPrivateBanks_AndNoJointStock()
    {
        var c = Gentry().Snapshot().Credit!;
        Assert.Single(c.Banks, b => b.City == "manchester");
        Assert.Single(c.Banks, b => b.City == "birmingham");
        Assert.Equal(4, c.Banks.Count(b => b.City == "london"));
        Assert.DoesNotContain(c.Banks, b => b.Kind == "joint_stock");
        Assert.DoesNotContain(c.Banks, b => b.City == "new_york" || b.City == "canton");
    }

    [Fact]
    public void NoCreditIsFree_AtStart_ThereIsNoLine()
    {
        var p = Gentry().Snapshot();
        Assert.Equal(0, p.Player!.CreditLimit);
        Assert.Empty(p.Credit!.Loans);
        // The family banks at home already: an established account.
        var home = p.Credit.Banks.Single(b => b.City == "birmingham");
        Assert.Equal(12, home.YourRelationshipMonths);
    }

    [Fact]
    public void Overdraft_CostsAFee_AndRaisesTheLine()
    {
        var sim = Gentry();
        var s0 = sim.Snapshot();
        var bank = s0.Credit!.Banks.Single(b => b.City == "birmingham");
        var offer = s0.Credit.OffersFor(P)!.Banks.Single(o => o.Bank == bank.Id);
        Assert.True(offer.OverdraftLimit > 0, offer.OverdraftWhyNot);
        Assert.True(offer.OverdraftFee > 0);
        sim.Execute(new ArrangeOverdraftCommand(0, P, bank.Id));
        var s1 = sim.Snapshot();
        Assert.Equal(s0.Player!.Cash - offer.OverdraftFee, s1.Player!.Cash);
        Assert.Equal(offer.OverdraftLimit, s1.Player.CreditLimit);
        Assert.Contains(s1.Credit!.Loans, l => l.Kind == "overdraft" && l.Firm == P && l.FeesPaid == offer.OverdraftFee);
    }

    [Fact]
    public void Build_CanUseAnArrangedOverdraft()
    {
        var sim = Gentry();
        sim.Execute(new ArrangeOverdraftCommand(0, P, sim.Snapshot().Credit!.Banks.Single(b => b.City == "birmingham").Id));
        var p = sim.Snapshot().Player!;
        long cost = sim.Data.BuildingTypes.Single(b => b.Id == "hardware_workshop").BuildCostFarthings;
        Assert.True(p.Cash < cost && p.Cash + p.CreditLimit >= cost, $"setup: cash {p.Cash}, line {p.CreditLimit}, cost {cost}");
        sim.Execute(new BuildCommand(0, P, "birmingham", "hardware_workshop"));
        Assert.Contains(sim.Snapshot().Buildings, b => b.Firm == P && b.Type == "hardware_workshop");
        Assert.True(sim.Snapshot().Player!.Cash < 0);
    }

    [Fact]
    public void Overdraft_NeedsAnEstablishedAccount()
    {
        var sim = new Simulation(TestData.Load(), 42, "merchant");
        var data = sim.Data;
        // A Manchester merchant builds in Birmingham so it may bank there, then opens a fresh account: no line yet.
        sim.Execute(new BuildCommand(0, P, "birmingham", "weaving_shed"));
        var bank = sim.Snapshot().Credit!.Banks.First(b => b.City == "birmingham");
        sim.Execute(new OpenAccountCommand(0, P, bank.Id));
        var offer = sim.Snapshot().Credit!.OffersFor(P)!.Banks.Single(o => o.Bank == bank.Id);
        Assert.Equal(0, offer.OverdraftLimit);
        Assert.Contains("months", offer.OverdraftWhyNot);
        sim.Execute(new ArrangeOverdraftCommand(0, P, bank.Id));
        Assert.DoesNotContain(sim.Snapshot().Credit!.Loans, l => l.Bank == bank.Id);
        Assert.True(data.Credit != null);
    }

    [Fact]
    public void Account_OnlyWhereTheFirmIsPresent()
    {
        var sim = Gentry();
        var bank = sim.Snapshot().Credit!.Banks.First(b => b.City == "newcastle");
        sim.Execute(new OpenAccountCommand(0, P, bank.Id));
        Assert.Equal(-1, sim.Snapshot().Credit!.Banks.Single(b => b.Id == bank.Id).YourRelationshipMonths);
    }

    [Fact]
    public void LandMortgage_PaysFeeAndInterest_AtTheCap()
    {
        var sim = Gentry();
        var s0 = sim.Snapshot();
        var offer = s0.Credit!.OffersFor(P)!.Mortgages.Single(m => m.Building is null);
        Assert.True(offer.MaxPrincipal > 0, offer.WhyNot);
        long amount = offer.MaxPrincipal / 2;
        sim.Execute(new TakeMortgageCommand(0, P, null, amount, 10));
        var s1 = sim.Snapshot();
        long fee = CreditSystem.MortgageFee(sim.Data.Credit!, amount);
        Assert.Equal(s0.Player!.Cash + amount - fee, s1.Player!.Cash);
        var loan = s1.Credit!.Loans.Single(l => l.Kind == "mortgage");
        Assert.True(loan.RatePermille <= 50, "usury cap: 5% until 1854");
        sim.StepMonth();
        var after = sim.Snapshot().Credit!.Loans.Single(l => l.Kind == "mortgage");
        Assert.InRange(after.InterestPaid, amount * loan.RatePermille / 12 / 1000 - 2, amount * loan.RatePermille / 12 / 1000 + 2);
    }

    [Fact]
    public void Bill_IsDiscounted_ThenRepaidAtMaturity()
    {
        var sim = Gentry();
        for (int i = 0; i < 4; i++) sim.StepMonth(); // build a sales record
        var c = sim.Snapshot().Credit!;
        var bank = c.Banks.Single(b => b.City == "birmingham");
        var offer = c.OffersFor(P)!.Banks.Single(o => o.Bank == bank.Id);
        Assert.True(offer.BillFace > 0, offer.BillWhyNot);
        long face = offer.BillFace;
        long cash0 = sim.Snapshot().Player!.Cash;
        sim.Execute(new DiscountBillCommand(sim.Tick, P, bank.Id, face, 2, Renew: false));
        var loan = sim.Snapshot().Credit!.Loans.Single(l => l.Kind == "bill");
        long proceeds = face - loan.InterestPaid - loan.FeesPaid;
        Assert.Equal(cash0 + proceeds, sim.Snapshot().Player!.Cash);
        Assert.True(loan.InterestPaid > 0 && loan.FeesPaid > 0);
        // Discount ≈ 5% × 2/12 × face.
        Assert.InRange(loan.InterestPaid, face * 50 * 2 / 12 / 1000 - 1, face * 50 * 2 / 12 / 1000 + 1);
        sim.StepMonth(); sim.StepMonth(); sim.StepMonth();
        Assert.DoesNotContain(sim.Snapshot().Credit!.Loans, l => l.Kind == "bill");
    }

    [Fact]
    public void Bill_CannotExceedTheRealBillsLimit()
    {
        var sim = Gentry();
        var bank = sim.Snapshot().Credit!.Banks.Single(b => b.City == "birmingham");
        // No sales yet: nothing to draw against.
        sim.Execute(new DiscountBillCommand(0, P, bank.Id, 96000, 2));
        Assert.Empty(sim.Snapshot().Credit!.Loans);
    }

    [Fact]
    public void Panic_UnderTheCap_RationsQuantity_AfterRepeal_RaisesPrice()
    {
        var sim = Gentry();
        var data = sim.Data;
        var s = sim.State;
        s.Credit.PanicMonthsLeft = 3;
        s.Credit.PanicSeverity = Fixed.One;
        // 1770: cap binds.
        Assert.Equal(Fixed.FromDecimal(0.05m), CreditSystem.Rate(data, s, LoanKind.Overdraft));
        var capped = CreditSystem.Availability(data, s);
        Assert.True(capped < Fixed.FromDecimal(0.5m), $"capped availability {capped}");
        // 1860: no cap, price rises, quantity cut is only the base cut.
        s.Tick = (1860 - data.Economy.StartYear) * (long)GameClock.DaysPerYear;
        Assert.True(CreditSystem.Rate(data, s, LoanKind.Overdraft) > Fixed.FromDecimal(0.08m));
        Assert.True(CreditSystem.Availability(data, s) > capped);
    }

    [Fact]
    public void Panic_CutsLines()
    {
        var sim = Gentry();
        sim.Execute(new ArrangeOverdraftCommand(0, P, sim.Snapshot().Credit!.Banks.Single(b => b.City == "birmingham").Id));
        long before = Credit.Limit(sim.Data, sim.State, sim.State.Firms[0]);
        sim.State.Credit.PanicMonthsLeft = 3;
        sim.State.Credit.PanicSeverity = Fixed.One;
        Assert.True(Credit.Limit(sim.Data, sim.State, sim.State.Firms[0]) < before / 2);
    }

    [Fact]
    public void JointStockBanks_Arrive_After1826()
    {
        var sim = new Simulation(TestData.Load(), 7, "merchant");
        sim.RunTicks((1835 - 1770) * (long)GameClock.DaysPerYear + 1);
        var c = sim.Snapshot().Credit!;
        Assert.Contains(c.Banks, b => b.City == "manchester" && b.Kind == "joint_stock" && b.FoundedYear >= 1829);
        Assert.True(c.Conditions.PanicCount >= 2, $"panics by 1835: {c.Conditions.PanicCount}");
    }

    [Fact]
    public void CreditCommands_RoundTripAsJson_AndReplayIdentically()
    {
        var a = Gentry();
        var bank = a.Snapshot().Credit!.Banks.Single(b => b.City == "birmingham").Id;
        var cmds = new SimCommand[]
        {
            new ArrangeOverdraftCommand(0, P, bank),
            new TakeMortgageCommand(0, P, null, 96000, 10),
            new TakePartnerCommand(28, P, 9600, false),
        };
        foreach (var c in cmds) a.Enqueue(c);
        a.RunTicks(28 * 14);
        var json = System.Text.Json.JsonSerializer.Serialize(a.CommandLog);
        var log = System.Text.Json.JsonSerializer.Deserialize<List<SimCommand>>(json)!;
        var b = Gentry();
        foreach (var c in log) b.Enqueue(c);
        b.RunTicks(28 * 14);
        Assert.Equal(a.StateHash(), b.StateHash());
        Assert.Equal(a.StateHash(), a.Clone().StateHash());
    }

    [Fact]
    public void SolventFirmBeyondItsLine_SellsWorksInsteadOfFailing()
    {
        var sim = new Simulation(TestData.Load(), 42, "merchant");
        var f = sim.State.Firms[0];
        int c = sim.Data.CityIndex("manchester");
        int mill = sim.Data.BuildingTypeIndex("spinning_mill");
        for (int i = 0; i < 3; i++) Assert.NotNull(FirmActions.Build(sim.Data, sim.State, f, c, mill, out _, free: true));
        int works = sim.State.Buildings.Count(b => b.Firm == f.Index);
        f.Cash = -f.CreditLimit - 960 * 100; // £100 beyond the line, with three mills to sell
        f.MonthsInDebt = sim.Data.Scenario.BankruptcyMonths - 1;
        sim.StepMonth();
        Assert.False(f.Bankrupt);
        Assert.True(sim.State.Buildings.Count(b => b.Firm == f.Index) < works);
        Assert.Contains(sim.State.Events, e => e.Message.Contains("under the hammer"));
    }

    [Fact]
    public void FirmWithNothingToSell_StillFails()
    {
        var sim = new Simulation(TestData.Load(), 42, "merchant");
        var f = sim.State.Firms[0];
        foreach (var b in sim.State.Buildings.Where(b => b.Firm == f.Index).ToList()) sim.State.Buildings.Remove(b);
        f.Cash = -f.CreditLimit - 960 * 100_000;
        f.MonthsInDebt = sim.Data.Scenario.BankruptcyMonths - 1;
        sim.StepMonth();
        Assert.True(f.Bankrupt);
    }
}
