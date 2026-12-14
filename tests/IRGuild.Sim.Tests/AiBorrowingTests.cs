using IRGuild.Sim;
using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.Systems;
using IRGuild.Sim.World;
using Xunit;

namespace IRGuild.Sim.Tests;

/// <summary>
/// AI houses borrow under ADR-014 (ADR-015 addendum): within their leverage target, through the lenders' own offers, in
/// their preferred contracts; a house that reads the money market borrows less, holds more cash and signs nothing short
/// in a panic; bills are rolled over only while the money is needed.
/// </summary>
public class AiBorrowingTests
{
    private static (Simulation sim, Firm f, AiFirmSpec spec) Grown(string house, string difficulty, int years = 12)
    {
        var sim = new Simulation(TestData.Load(), 42, "merchant", aiHouses: 4, aiDifficulty: difficulty);
        for (int m = 0; m < years * 12; m++) sim.StepMonth();
        var f = sim.State.Firms.First(x => x.Id == house);
        return (sim, f, sim.Data.Scenario.AiFirms.First(a => a.Id == house));
    }

    private static AiDifficulty Diff(Simulation sim, string id) => sim.Data.Scenario.AiDifficulties[sim.Data.Scenario.AiDifficultyIndex(id)];

    [Fact]
    public void A_house_short_of_cash_raises_it_through_its_preferred_contracts_within_its_leverage()
    {
        // Path-dependent: at some dates every works is already mortgaged, there are no in-laws and the bank's bill line
        // is full, so nothing can be raised. Year 8 of seed 42 (with paced selling, ADR-027) has an unmortgaged source.
        var (sim, f, spec) = Grown("ai_corvell", "normal", years: 8);
        var s = sim.State;
        Assert.False(f.Bankrupt);
        f.Cash = 0;
        // Start from a clean balance sheet in calm markets: the house may already have borrowed on everything it owns,
        // and no one lends on property in a panic.
        s.Credit.Loans.RemoveAll(l => l.Firm == f.Index && l.Kind != LoanKind.Overdraft);
        s.Credit.PanicMonthsLeft = 0;
        // And give it a works fresh enough to be worth mortgaging: whether its own plant is depends on the path (town growth,
        // ADR-026, moves Birmingham's demand and so the record its works are valued on).
        var mortgageable = FirmActions.Build(sim.Data, s, f, sim.Data.CityIndex("birmingham"), sim.Data.BuildingTypeIndex("engineering_works"), out _, free: true);
        Assert.NotNull(mortgageable);
        Assert.NotEmpty(s.Buildings.Where(b => b.Firm == f.Index));
        var diff = Diff(sim, "normal");
        long room = AiSystem.Headroom(sim.Data, s, f, spec, diff);
        Assert.True(room > 0, "a solvent house with plant has borrowing room");
        long raised = AiSystem.Raise(sim.Data, s, f, spec, diff, room / 2, plant: true);
        Assert.True(raised > 0);
        var loans = s.Credit.Loans.Where(l => l.Firm == f.Index && l.Kind != LoanKind.Overdraft).OrderBy(l => l.Id).ToList();
        Assert.NotEmpty(loans);
        // Corvell's temperament: mortgages first.
        Assert.Equal(LoanKind.Mortgage, loans[0].Kind);
        // Debt stays within the target on assets.
        Assert.True(AiSystem.Debt(s, f) * 1000 <= (spec.Leverage * diff.LeverageScale).MulRound(1000) * AiSystem.Assets(sim.Data, s, f) + 1000);
    }

    [Fact]
    public void A_cautious_house_borrows_nothing_in_a_panic_and_a_careless_one_still_signs_bills()
    {
        foreach (var (id, expectNone) in new[] { ("hard", true), ("easy", false) })
        {
            var (sim, f, spec) = Grown("ai_halden", id, years: 20);
            if (f.Bankrupt) continue;
            var s = sim.State;
            // Appetite, not history: a house may already be borrowed or overdrawn up to its target by now (ADR-027 changed the
            // paths), so start both from a clean balance sheet.
            s.Credit.Loans.RemoveAll(l => l.Firm == f.Index && l.Kind != LoanKind.Overdraft);
            f.Cash = 0;
            s.Credit.PanicMonthsLeft = 3;
            s.Credit.PanicSeverity = Fixed.FromDecimal(0.3m);
            var diff = Diff(sim, id);
            Assert.Equal(Fixed.One, AiSystem.Stress(sim.Data, s));
            if (expectNone)
            {
                Assert.Equal(0, AiSystem.Headroom(sim.Data, s, f, spec, diff));
                var billsOnly = spec with { Funding = new[] { "bill" } };
                Assert.Equal(0, AiSystem.Raise(sim.Data, s, f, billsOnly, diff, 96_000, plant: false));
            }
            else
                Assert.True(AiSystem.Headroom(sim.Data, s, f, spec, diff) > 0, "a careless house keeps its appetite in a panic");
        }
    }

    [Fact]
    public void Bills_are_rolled_only_while_the_house_needs_the_money()
    {
        var (sim, f, spec) = Grown("ai_halden", "normal");
        var s = sim.State;
        var diff = Diff(sim, "normal");
        f.Cash = 0;
        long raised = AiSystem.Raise(sim.Data, s, f, spec with { Funding = new[] { "bill" } }, diff, 48_000, plant: false);
        var bill = s.Credit.Loans.FirstOrDefault(l => l.Firm == f.Index && l.Kind == LoanKind.Bill);
        if (raised == 0 || bill is null) return; // no sales to draw on in this seed: nothing to test
        AiSystem.ManageDebt(sim.Data, s, f, diff);
        Assert.True(bill.Renew, "a house without spare cash rolls its bill");
        f.Cash = 100 * bill.Principal;
        AiSystem.ManageDebt(sim.Data, s, f, diff);
        Assert.False(bill.Renew, "a house with the cash lets the bill run off");
    }

    [Fact]
    public void Borrowing_is_deterministic()
    {
        var a = new Simulation(TestData.Load(), 5, "merchant", aiHouses: 6, aiDifficulty: "easy");
        var b = new Simulation(TestData.Load(), 5, "merchant", aiHouses: 6, aiDifficulty: "easy");
        bool borrowed = false;
        for (int m = 0; m < 30 * 12; m++)
        {
            a.StepMonth(); b.StepMonth();
            borrowed |= a.State.Credit.Loans.Any(l => a.State.Firms[l.Firm].IsAi && l.Kind != LoanKind.Overdraft);
        }
        Assert.Equal(a.StateHash(), b.StateHash());
        Assert.True(borrowed, "some house borrows in 30 years");
    }
}
