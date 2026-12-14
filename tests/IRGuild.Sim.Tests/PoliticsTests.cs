using IRGuild.Sim.Commands;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.Politics;

namespace IRGuild.Sim.Tests;

public class PoliticsTests
{
    private const string P = Simulation.PlayerFirmId;
    private const long SessionEndTick = 7 * Simulation.TicksPerMonth - 1; // last day of July 1770

    private static Simulation NewSim(bool interactive = false, string start = "merchant", string[]? others = null)
    {
        var sim = new Simulation(TestData.Load(), 42, start, externalFirms: others, interactiveDebates: interactive);
        foreach (var f in sim.State.Firms) if (!f.IsAi) f.Cash += 20_000 * Money.FarthingsPerPound; // politics is a rich family's game
        return sim;
    }

    private static ActState Act(Simulation sim, string id) => sim.State.Politics.Acts.Single(a => a.Id == id);

    private static void RunToSessionEnd(Simulation sim) { while (sim.Tick <= SessionEndTick && !sim.DebateOpen) sim.Step(); }

    // ------------------------------------------------------------ data, math

    [Fact]
    public void PoliticsData_Loads_WithEveryRecordCalibrated()
    {
        var p = TestData.Load().Politics;
        Assert.True(p.Enabled);
        Assert.True(p.Acts.Length >= 20);
        Assert.All(p.Acts, a => Assert.False(string.IsNullOrEmpty(a.Calibration)));
        Assert.Equal(p.Acts.Select(a => a.Id).OrderBy(x => x, StringComparer.Ordinal), p.Acts.Select(a => a.Id));
        Assert.Contains(p.Acts, a => a.Id == "corn_law_repeal" && a.Major);
    }

    // ------------------------------------------------------------ parties (ADR-011 addendum)

    [Fact]
    public void Parties_SplitInterestsIntoBlocs_PartyQuestionsDivideThem_FreeVotesDoNot()
    {
        var sim = NewSim();
        var p = sim.Data.Politics;
        int tory = Array.FindIndex(p.Parties, q => q.Id == "tory"), whig = Array.FindIndex(p.Parties, q => q.Id == "whig");
        int landed = p.FactionIndex("landed");
        Assert.All(p.Factions, f => Assert.Equal(1m, decimal.Round(f.PartyShare.Aggregate(Fixed.Zero, (a, b) => a + b).ToDecimal(), 6)));

        // Reform 1832 is a party question: Whig squires are pulled toward it, Tory squires away; c = 0.4.
        var reform = Act(sim, "reform_act_1832");
        var whigLanded = PoliticsSystem.BlocLean(p, reform, landed, whig).ToDecimal();
        var toryLanded = PoliticsSystem.BlocLean(p, reform, landed, tory).ToDecimal();
        Assert.InRange(whigLanded, -0.081m, -0.079m);   // 0.6·(−0.8) + 0.4·1
        Assert.InRange(toryLanded, -0.881m, -0.879m);   // 0.6·(−0.8) + 0.4·(−1)
        // The Corn Law of 1815 is a free vote: both parties' squires vote their interest.
        var corn = Act(sim, "corn_law_1815");
        Assert.Equal(corn.Stakes[landed], PoliticsSystem.BlocLean(p, corn, landed, tory));
        Assert.Equal(corn.Stakes[landed], PoliticsSystem.BlocLean(p, corn, landed, whig));
        Assert.Equal(corn.Stakes[landed], PoliticsSystem.InterestLean(p, corn, landed));
    }

    [Fact]
    public void Parties_Snapshot_NamesBlocs_SumsSeats_AndRenamesOverTime()
    {
        var sim = NewSim();
        var pol = sim.Snapshot().Politics!;
        Assert.Equal(new[] { "Tories", "Whigs" }, pol.Parties!.Select(q => q.Name));
        Assert.InRange(pol.Parties!.Sum(q => q.SeatsPermille), 998, 1002);
        Assert.InRange(pol.Blocs!.Sum(b => b.SeatsPermille), 997, 1003);
        Assert.Contains(pol.Blocs!, b => b.Name == "Tory landed interest" && b.Party == "tory" && b.Faction == "landed");
        Assert.DoesNotContain(pol.Blocs!, b => b.Faction == "radicals" && b.Party == "tory");   // zero share: no bloc
        var reform = pol.Acts.Single(a => a.Id == "reform_act_1832");
        Assert.NotNull(reform.PartyLine);
        Assert.Equal(8, reform.Leans!.Count);
        Assert.Null(pol.Acts.Single(a => a.Id == "corn_law_1815").PartyLine);
        var p = sim.Data.Politics;
        Assert.Equal("Conservatives", p.Parties.Single(q => q.Id == "tory").In(1846).Name);
        Assert.Equal("Whigs", p.Parties.Single(q => q.Id == "whig").In(1858).Name);
        Assert.Equal("Liberal", p.Parties.Single(q => q.Id == "whig").In(1859).Adjective);
    }

    [Fact]
    public void Logistic_IsMonotoneAndCentred()
    {
        Assert.InRange(PoliticsSystem.Logistic(Fixed.Zero).ToDecimal(), 0.4999m, 0.5001m);
        Assert.InRange(PoliticsSystem.Logistic(Fixed.FromInt(2)).ToDecimal(), 0.8806m, 0.8809m);
        Fixed prev = Fixed.Zero;
        for (int x = -40; x <= 40; x++)
        {
            var y = PoliticsSystem.Logistic(Fixed.FromInt(x) / Fixed.FromInt(4));
            Assert.True(y >= prev);
            prev = y;
        }
    }

    // ------------------------------------------------------------ hands-off history

    [Fact]
    public void HandsOff_PassesCoreActsInOrder_AndReformDissolvesBoroughs()
    {
        var sim = new Simulation(TestData.Load(), 7, withPlayer: false);
        sim.RunTicks(80L * Simulation.TicksPerYear); // to 1850
        var ps = sim.State.Politics;
        var corn = Act(sim, "corn_law_1815");
        var repeal = Act(sim, "corn_law_repeal");
        var reform = Act(sim, "reform_act_1832");
        Assert.Equal(ActStage.Passed, corn.Stage);
        Assert.Equal(ActStage.Passed, reform.Stage);
        if (repeal.Stage == ActStage.Passed) Assert.True(repeal.PassedYear > corn.PassedYear);
        Assert.False(ps.LeverOn[sim.Data.Politics.BoroughLever]);
    }

    // ------------------------------------------------------------ lobbying

    private static Fixed Share(Simulation s, string act) =>
        PoliticsSystem.ContestShare(s.Data, s.State, Act(s, act), null);

    [Fact]
    public void Lobbying_ShiftsTheOdds_AndCostsCash()
    {
        var baseSim = NewSim();
        Act(baseSim, "economical_reform").Stage = ActStage.Proposed;
        var s0 = Share(baseSim, "economical_reform");
        var pro = baseSim.Clone();
        pro.Execute(new LobbyCommand(0, P, "economical_reform", "aye", 1000 * Money.FarthingsPerPound));
        var con = baseSim.Clone();
        con.Execute(new LobbyCommand(0, P, "economical_reform", "no", 1000 * Money.FarthingsPerPound));
        Assert.True(Share(pro, "economical_reform") > s0);
        Assert.True(Share(con, "economical_reform") < s0);
        Assert.Equal(baseSim.Snapshot().Player!.Cash - 1000 * Money.FarthingsPerPound, pro.Snapshot().Player!.Cash);
        Assert.Equal(1000 * Money.FarthingsPerPound, pro.Snapshot().Politics!.Families.Single(f => f.Firm == P).SpendLastMonth
            + pro.State.Politics.SpendThisMonth[0]);
        Assert.NotEqual(baseSim.StateHash(), pro.StateHash());
    }

    [Fact]
    public void Blocking_IsCheaperThanPassing()
    {
        // A burden bill has no faction stakes, so only the two families' money counts: equal sums favour the blockers.
        var sim = NewSim(others: new[] { "rival" });
        sim.Execute(new ProposeBillCommand(0, P, "burden", TargetFirm: "rival", Permille: 20));
        var bill = sim.State.Politics.Acts.Single(a => a.Kind == ActKind.Bill);
        sim.Execute(new LobbyCommand(0, P, bill.Id, "aye", 500 * Money.FarthingsPerPound));
        sim.Execute(new LobbyCommand(0, "rival", bill.Id, "no", 500 * Money.FarthingsPerPound));
        Assert.True(Share(sim, bill.Id) < Fixed.Half);
    }

    [Fact]
    public void Lobbying_CannotChangeSides_OrSpendMissingCash()
    {
        var sim = NewSim();
        Act(sim, "economical_reform").Stage = ActStage.Proposed;
        sim.Execute(new LobbyCommand(0, P, "economical_reform", "aye", 0));
        sim.Execute(new LobbyCommand(0, P, "economical_reform", "no", 10));
        sim.Execute(new LobbyCommand(0, P, "economical_reform", "aye", 1_000_000_000_000));
        Assert.Equal(2, sim.Snapshot().Events.Count(e => e.Message.StartsWith("Cannot do that")));
    }

    // ------------------------------------------------------------ boroughs, places, Reform

    [Fact]
    public void Boroughs_GiveSeats_AtRisingPrices_UntilReform()
    {
        var sim = NewSim();
        var pol = sim.Snapshot().Politics!;
        long price0 = pol.BoroughPriceFarthings;
        sim.Execute(new BuyBoroughCommand(0, P));
        var pol1 = sim.Snapshot().Politics!;
        Assert.Equal(1, pol1.Families.Single(f => f.Firm == P).Boroughs);
        Assert.True(pol1.BoroughPriceFarthings > price0);
        Assert.Equal(pol.BoroughsAvailable - 1, pol1.BoroughsAvailable);

        // Seats add effort to a declared stance.
        Act(sim, "economical_reform").Stage = ActStage.Proposed;
        var before = Share(sim, "economical_reform");
        sim.Execute(new LobbyCommand(0, P, "economical_reform", "aye", 0));
        Assert.True(Share(sim, "economical_reform") > before);

        PoliticsSystem.Pass(sim.Data, sim.State, Act(sim, "reform_act_1832"), 1770);
        var after = sim.Snapshot().Politics!;
        Assert.Equal(0, after.Families.Single(f => f.Firm == P).Boroughs);
        Assert.Equal(0, after.BoroughsAvailable);
        sim.Execute(new BuyBoroughCommand(0, P));
        Assert.Contains(sim.Snapshot().Events, e => e.Message.Contains("pocket boroughs no longer exist"));
        Assert.True(after.MoneyEffortPermille < 1000);
    }

    // ------------------------------------------------------------ private Acts → extra plots

    [Fact]
    public void PrivateAct_CreatesAPlot_ReservedForItsPromoter()
    {
        var sim = NewSim();
        sim.Execute(new PromotePrivateActCommand(0, P, "manchester", "riverside"));
        var bill = sim.State.Politics.Acts.Single(a => a.Kind == ActKind.Private);
        int plotsBefore = sim.Snapshot().Cities.Single(c => c.Id == "manchester").Plots.Count;
        PoliticsSystem.Pass(sim.Data, sim.State, bill, 1770);
        var mcr = sim.Snapshot().Cities.Single(c => c.Id == "manchester");
        Assert.Equal(plotsBefore + 1, mcr.Plots.Count);
        Assert.Contains(mcr.Plots, p => p.Id == "riverside-x1" && p.Kind == "riverside" && p.ReservedFor == P);
        Assert.All(mcr.Plots.Where(p => p.Id != "riverside-x1"), p => Assert.Null(p.ReservedFor));

        sim.Execute(new BuildCommand(0, P, "manchester", "spinning_mill", "riverside-x1"));
        var mill = sim.Snapshot().Buildings.Single(b => b.Firm == P);
        Assert.Equal("riverside-x1", mill.Plot);
        var clone = sim.Clone();
        Assert.Equal(sim.StateHash(), clone.StateHash());
    }

    [Fact]
    public void Bills_CarryTheMembersOwnTitle_Cleaned()
    {
        var sim = NewSim();
        sim.Execute(new ProposeBillCommand(0, P, "bounty", Good: "grain", Permille: 100, Title: "  Halden's\tCorn\n Bounty  "));
        sim.State.Politics.LastBillYear[0] = int.MinValue;   // the one-bill-per-3-years rule is tested elsewhere
        sim.Execute(new ProposeBillCommand(0, P, "bounty", Good: "grain", Permille: 100, Title: "   "));
        sim.Execute(new PromotePrivateActCommand(0, P, "manchester", "riverside", new string('x', 200)));
        var mine = sim.State.Politics.Acts.Where(a => a.Kind != ActKind.Public).ToList();
        Assert.Equal("Halden's Corn Bounty", mine[0].Name);
        Assert.EndsWith("Bill", mine[1].Name);   // blank → the clerk's default
        Assert.Equal(BillTitle.MaxLength, mine[2].Name.Length);
        Assert.Equal(sim.StateHash(), sim.Clone().StateHash());
    }

    [Fact]
    public void PrivateAct_PlotIsClosedToOtherFamilies()
    {
        var data = TestData.Load();
        var sim = new Simulation(data, 42, "merchant", externalFirms: new[] { "rival" });
        sim.Execute(new PromotePrivateActCommand(0, P, "manchester", "riverside"));
        PoliticsSystem.Pass(sim.Data, sim.State, sim.State.Politics.Acts.Single(a => a.Kind == ActKind.Private), 1770);
        sim.Execute(new BuildCommand(0, "rival", "manchester", "spinning_mill", "riverside-x1"));
        Assert.Contains(sim.Snapshot().Events, e => e.Message.Contains("granted by private Act to another family"));
    }

    [Fact]
    public void PrivateAct_RivalCanBlock_AndBecomesHostile()
    {
        var sim = NewSim(others: new[] { "rival" });
        sim.Execute(new PromotePrivateActCommand(0, P, "manchester", "riverside"));
        var bill = sim.State.Politics.Acts.Single(a => a.Kind == ActKind.Private);
        long p0 = sim.Snapshot().Politics!.Acts.Single(a => a.Id == bill.Id).ProbabilityNowPermille;
        sim.Execute(new LobbyCommand(0, "rival", bill.Id, "no", 2000 * Money.FarthingsPerPound));
        var pol = sim.Snapshot().Politics!;
        Assert.True(pol.Acts.Single(a => a.Id == bill.Id).ProbabilityNowPermille < p0);
        Assert.Contains(pol.Families.Single(f => f.Firm == P).Hostility, h => h.Toward == "rival");
    }

    // ------------------------------------------------------------ player bills

    [Fact]
    public void Bills_OnePerHouseEveryThreeYears_PrivateActsNotCounted()
    {
        var sim = NewSim();
        sim.Execute(new ProposeBillCommand(0, P, "bounty", Good: "grain", Permille: 100));
        sim.Execute(new ProposeBillCommand(0, P, "regulation", BuildingType: "spinning_mill", Permille: 50));
        sim.Execute(new PromotePrivateActCommand(0, P, "manchester", "riverside"));
        var ps = sim.State.Politics;
        Assert.Single(ps.Acts, a => a.Kind == ActKind.Bill);           // the second bill was refused
        Assert.Single(ps.Acts, a => a.Kind == ActKind.Private);        // a petition for land is not a bill
        Assert.Equal(1773, sim.Snapshot().Politics!.Families.Single(f => f.Firm == P).NextBillYear);
        sim.RunTicks(3L * Simulation.TicksPerYear);
        sim.Execute(new ProposeBillCommand(sim.Tick, P, "regulation", BuildingType: "spinning_mill", Permille: 50));
        Assert.Equal(2, ps.Acts.Count(a => a.Kind == ActKind.Bill && a.Promoter == 0));
    }

    [Fact]
    public void Bills_LapseAfterThreeFailedSessions_EarlyRegisterActsReturnToTheRegister()
    {
        var sim = NewSim();
        sim.Execute(new ProposeBillCommand(0, P, "burden", TargetFirm: sim.State.Firms.First(f => f.IsAi).Id, Permille: 20));
        var bill = sim.State.Politics.Acts.Single(a => a.Kind == ActKind.Bill);
        bill.Alpha = Fixed.FromInt(-12);                              // cannot pass
        sim.State.Politics.LastBillYear[0] = int.MinValue;
        sim.Execute(new ProposeBillCommand(0, P, "register", Act: "combination_acts"));
        var early = Act(sim, "combination_acts");
        Assert.Equal(ActStage.Proposed, early.Stage);
        early.Alpha = Fixed.FromInt(-12);
        sim.RunTicks(2L * Simulation.TicksPerYear + 8 * Simulation.TicksPerMonth);   // sessions of 1770, 1771, 1772
        Assert.Equal(ActStage.Lapsed, bill.Stage);
        Assert.Equal(ActStage.Dormant, early.Stage);
        Assert.Equal(-1, early.Promoter);
        Assert.Equal(sim.StateHash(), sim.Clone().StateHash());
    }

    [Fact]
    public void BountyBill_PaysProducers_AndBurdenBillLeviesTheTarget()
    {
        var sim = new Simulation(TestData.Load(), 42, "gentry", externalFirms: new[] { "rival" });
        sim.State.Firms[0].Cash += 10_000 * Money.FarthingsPerPound;
        sim.Execute(new ProposeBillCommand(0, P, "bounty", Good: "grain", Permille: 100));
        sim.State.Politics.LastBillYear[0] = int.MinValue;   // this test needs two bills at once; the cooldown has its own test
        sim.Execute(new ProposeBillCommand(0, P, "burden", TargetFirm: "rival", Permille: 50));
        var bills = sim.State.Politics.Acts.Where(a => a.Kind == ActKind.Bill).ToList();
        Assert.Equal(2, bills.Count);
        var landed = sim.Data.Politics.LandedFaction;
        Assert.True(bills[0].Stakes[landed] > Fixed.Zero);
        foreach (var b in bills) PoliticsSystem.Pass(sim.Data, sim.State, b, 1770);
        for (int m = 0; m < 3; m++) sim.StepMonth();
        var fam = sim.Snapshot().Politics!.Families;
        Assert.True(fam.Single(f => f.Firm == P).IncomeLastMonth > 0, "the gentry farm should draw the grain bounty");
        Assert.Contains(fam.Single(f => f.Firm == "rival").Hostility, h => h.Toward == P);
    }

    // ------------------------------------------------------------ AI houses bring burden bills (human targets too)

    private static AiBills Always(Simulation sim) => sim.Data.Politics.Ai! with { ChancePerYear = Fixed.One, MaxChance = Fixed.One, MinCashFarthings = 0 };

    [Fact]
    public void AiHouse_BurdensAHumanRival_ItBearsAGrudgeAgainst()
    {
        var sim = NewSim();
        var s = sim.State; var ps = s.Politics;
        var ai = s.Firms.First(f => f.IsAi);
        var me = s.Firms[0];
        me.LastMonth = me.LastMonth with { Sales = 1000 * Money.FarthingsPerPound };
        ps.Hostility[ai.Index * ps.FirmCount + me.Index] = Fixed.FromInt(3);   // e.g. after the player burdened it
        AiPolitics.Propose(sim.Data, s, s.Year(sim.Data), Always(sim));
        var bill = ps.Acts.Single(a => a.Kind == ActKind.Bill && a.Promoter == ai.Index);
        Assert.Equal(BillTemplate.Burden, bill.Template);
        Assert.Equal(me.Index, bill.TargetFirm);
        Assert.Contains(sim.Snapshot().Events, e => e.Message.Contains("bill to burden your house"));
        Assert.Equal(sim.StateHash(), sim.Clone().StateHash());
    }

    [Fact]
    public void AiHouse_AimsAtTheBiggestRivalInItsOwnTrades_HumanOrAi()
    {
        var sim = NewSim(others: new[] { "rival" });
        var s = sim.State; var ps = s.Politics; var ai = sim.Data.Politics.Ai!;
        int types = sim.Data.BuildingTypes.Count, n = ps.FirmCount;
        var a = s.Firms.First(f => f.IsAi);
        var human = s.Firms.Single(f => f.Id == "rival");
        var otherAi = s.Firms.Last(f => f.IsAi);
        foreach (var f in s.Firms) f.LastMonth = f.LastMonth with { Sales = 100 * Money.FarthingsPerPound };
        var levels = new long[n * types];
        levels[a.Index * types + 0] = 1;
        levels[human.Index * types + 0] = 3;     // the human house runs more of the same works
        levels[otherAi.Index * types + 0] = 2;
        levels[otherAi.Index * types + 1] = 9;   // ... a trade the AI house is not in does not count
        Assert.Equal(human.Index, AiPolitics.Target(s, ai, levels, types, a.Index));
        human.LastMonth = human.LastMonth with { Sales = 0 };   // nothing to levy: not worth a bill
        Assert.Equal(otherAi.Index, AiPolitics.Target(s, ai, levels, types, a.Index));
    }

    [Fact]
    public void AiHouses_SpendToBlockBurdensOnThem_AndToPassTheirOwn()
    {
        var sim = NewSim();
        var s = sim.State; var ps = s.Politics;
        var ai = s.Firms.First(f => f.IsAi);
        ai.Cash += 10_000 * Money.FarthingsPerPound;
        ai.LastMonth = ai.LastMonth with { Sales = 2000 * Money.FarthingsPerPound };
        sim.Execute(new ProposeBillCommand(0, P, "burden", TargetFirm: ai.Id, Permille: 50));
        var bill = ps.Acts.Single(a => a.Kind == ActKind.Bill);
        AiPolitics.Lobby(sim.Data, s);
        Assert.Equal(-1, bill.Stance[ai.Index]);
        Assert.True(bill.EffortCon[ai.Index] > Fixed.Zero);
        Assert.True(PoliticsSystem.ContestShare(sim.Data, s, bill, null) < Fixed.Half);
    }

    [Fact]
    public void AiHouses_BringBurdenBills_InHandsOffRuns_AndRunsStayDeterministic()
    {
        bool any = false;
        for (ulong seed = 1; seed <= 4 && !any; seed++)
        {
            var a = new Simulation(TestData.Load(), seed, "merchant");
            a.RunTicks(35L * Simulation.TicksPerYear);
            any = a.State.Politics.Acts.Any(x => x.Template == BillTemplate.Burden && a.State.Firms[x.Promoter].IsAi);
            if (seed == 1)
            {
                var b = new Simulation(TestData.Load(), seed, "merchant");
                b.RunTicks(35L * Simulation.TicksPerYear);
                Assert.Equal(a.StateHash(), b.StateHash());
            }
        }
        Assert.True(any, "rival AI houses in the same trade should come to blows in Parliament within 35 years");
    }

    [Fact]
    public void RegisterBill_BringsADormantActForward()
    {
        var sim = NewSim();
        Assert.Equal(ActStage.Dormant, Act(sim, "factory_act_1833").Stage);
        sim.Execute(new ProposeBillCommand(0, P, "register", Act: "factory_act_1833"));
        Assert.Equal(ActStage.Proposed, Act(sim, "factory_act_1833").Stage);
    }

    // ------------------------------------------------------------ Great Debates

    private static Simulation SimInDebate(string act = "reform_act_1832", string[]? others = null)
    {
        var sim = NewSim(true, others: others);
        var a = Act(sim, act);
        foreach (var r in sim.Data.Politics.Acts[a.Def].Requires) sim.State.Politics.Acts[r].Stage = ActStage.Passed;
        a.Stage = ActStage.Proposed;
        a.Alpha = Fixed.FromInt(20); // the gate certainly opens a division this session
        RunToSessionEnd(sim);
        Assert.True(sim.DebateOpen);
        return sim;
    }

    [Fact]
    public void GreatDebate_PausesTheGame_UntilEverySeatHasActed()
    {
        var sim = SimInDebate(others: new[] { "rival" });
        long t = sim.Tick;
        for (int i = 0; i < 5; i++) sim.Step();
        Assert.Equal(t, sim.Tick);
        var d = sim.Snapshot().Politics!.Debate!;
        Assert.Equal("Pledge", d.Phase);
        Assert.Equal(2, d.Seats.Count);

        sim.Enqueue(new DebatePledgeCommand(t, P, "reform_act_1832", "aye", 500 * Money.FarthingsPerPound));
        sim.Step();
        d = sim.Snapshot().Politics!.Debate!;
        Assert.Equal("Pledge", d.Phase);
        Assert.All(d.Seats, s => Assert.Equal(0, s.Side)); // sealed until every pledge is in

        sim.Enqueue(new DebatePledgeCommand(t, "rival", "reform_act_1832", "no", 100 * Money.FarthingsPerPound));
        var speech = new SpeechLabels(new[] { "manufacturers" }, new[] { "national_power" }, Array.Empty<Claim>(), Array.Empty<string>());
        sim.Enqueue(new DebateSpeechCommand(t, P, "reform_act_1832", "h1", speech));
        sim.Enqueue(new DebateAbstainCommand(t, "rival", "reform_act_1832"));
        sim.Step();
        Assert.True(sim.DebateOpen);
        Assert.Equal("Rebuttal", sim.Snapshot().Politics!.Debate!.Phase);
        Assert.Equal(1, sim.Snapshot().Politics!.Debate!.Seats.Single(s => s.Firm == "rival").Side * -1);

        sim.Enqueue(new DebateRebuttalCommand(t, P, "reform_act_1832", SpeechLabels.Empty));
        sim.Step();
        Assert.False(sim.DebateOpen);
        Assert.Equal(t + 1, sim.Tick);
        var div = sim.Snapshot().Politics!.LastDivision!;
        Assert.Equal("reform_act_1832", div.Act);
        Assert.InRange(div.Multipliers.Single(m => m.Firm == P).MultiplierPermille, 1000, 1300);
        Assert.Equal(1000, div.Multipliers.Single(m => m.Firm == "rival").MultiplierPermille);
    }

    [Fact]
    public void GreatDebate_HostCanAdvanceOnTimeout()
    {
        var sim = SimInDebate();
        long t = sim.Tick;
        for (int i = 0; i < 3; i++) sim.Enqueue(new DebateAdvanceCommand(t, "reform_act_1832"));
        sim.Step();
        Assert.False(sim.DebateOpen);
        Assert.NotNull(sim.Snapshot().Politics!.LastDivision);
    }

    [Fact]
    public void GreatDebate_IsDeterministic_AndCloneable()
    {
        string Play(Simulation sim, bool cloneMidway)
        {
            long t = sim.Tick;
            sim.Enqueue(new DebatePledgeCommand(t, P, "reform_act_1832", "no", 300 * Money.FarthingsPerPound));
            sim.Step();
            if (cloneMidway) sim = sim.Clone();
            sim.Enqueue(new DebateSpeechCommand(t, P, "reform_act_1832", "x",
                new SpeechLabels(new[] { "landed" }, new[] { "property_rent" }, new[] { new Claim("price", "london", "grain", Value: 1) }, Array.Empty<string>())));
            sim.Step(); sim.Step();
            sim.Enqueue(new DebateAdvanceCommand(sim.Tick, "reform_act_1832"));
            sim.RunTicks(40);
            return sim.StateHash();
        }
        Assert.Equal(Play(SimInDebate(), false), Play(SimInDebate(), true));
    }

    [Fact]
    public void NonInteractive_ResolvesMajorActsWithoutPausing()
    {
        var sim = NewSim(interactive: false);
        var a = Act(sim, "reform_act_1832");
        a.Stage = ActStage.Proposed; a.Alpha = Fixed.FromInt(20);
        RunToSessionEnd(sim);
        Assert.False(sim.DebateOpen);
        Assert.Equal(ActStage.Passed, a.Stage);
    }

    // ------------------------------------------------------------ persuasion scoring

    private static Fixed M(SpeechLabels speech, SpeechLabels? rebuttal = null, string act = "corn_law_repeal")
    {
        var sim = SimInDebate(act == "corn_law_repeal" ? "corn_law_repeal" : act);
        var d = sim.State.Politics.Debate!;
        d.Bids[0].Spoke = true; d.Bids[0].Speech = speech; d.Bids[0].Rebuttal = rebuttal; d.Bids[0].Side = 1;
        return Persuasion.Multiplier(sim.Data, sim.State, d, 0);
    }

    private static SpeechLabels L(string[] addr, string[] frames, Claim[]? claims = null, string[]? flags = null, ClaimContest[]? contests = null) =>
        new(addr, frames, claims ?? Array.Empty<Claim>(), flags ?? Array.Empty<string>(), contests);

    [Fact]
    public void Persuasion_ManipulationHitsTheFloor_AndScoresAreBounded()
    {
        Assert.Equal(0.8m, decimal.Round(M(L(new[] { "landed" }, new[] { "property_rent" }, flags: new[] { "manipulation" })).ToDecimal(), 6));
        var all = L(new[] { "landed", "manufacturers", "radicals", "crown_church" },
            new[] { "bread_price", "property_rent", "order_stability", "national_power", "religion", "political_economy" },
            new[] { new Claim("price", "london", "grain", Value: 999999), new Claim("bread", Value: 5000) });
        Assert.InRange(M(all).ToDecimal(), 0.8m, 1.3m);
        Assert.Equal(1m, M(SpeechLabels.Empty).ToDecimal());
    }

    [Fact]
    public void Persuasion_RewardsTargetingTheSwingFaction_OverAddressingEveryone()
    {
        // Corn law repeal (placeholder stakes): crown_church (stake -0.2) is the swing bloc; order_stability is its frame.
        var targeted = M(L(new[] { "crown_church" }, new[] { "order_stability" }));
        var scattered = M(L(new[] { "crown_church", "radicals", "manufacturers", "landed" }, new[] { "order_stability" }));
        var wrongFrame = M(L(new[] { "crown_church" }, new[] { "rights_of_labour" }));
        Assert.True(targeted > Fixed.One);
        Assert.True(targeted > scattered);
        Assert.True(wrongFrame < Fixed.One);
    }

    [Fact]
    public void Persuasion_TrueRelevantEvidenceHelps_FalseClaimsHurt_AnachronismsCost()
    {
        var sim = SimInDebate("corn_law_repeal");
        long bread = sim.State.PriceFarthings[sim.State.Ix(sim.Data.CityIndex("london"), sim.Data.GoodIndex("grain"))];
        var d = sim.State.Politics.Debate!;
        Fixed Score(SpeechLabels l) { d.Bids[0].Spoke = true; d.Bids[0].Speech = l; d.Bids[0].Side = 1; return Persuasion.Multiplier(sim.Data, sim.State, d, 0); }
        var plain = Score(L(new[] { "crown_church" }, new[] { "order_stability" }));
        var trueClaim = Score(L(new[] { "crown_church" }, new[] { "order_stability" }, new[] { new Claim("price", "london", "grain", Value: bread) }));
        var falseClaim = Score(L(new[] { "crown_church" }, new[] { "order_stability" }, new[] { new Claim("price", "london", "grain", Value: bread * 3) }));
        Assert.True(trueClaim > plain);
        Assert.True(falseClaim < plain);
        // "The rights of labour" before 1791 is an anachronism in 1770.
        var anachronism = Score(L(new[] { "radicals" }, new[] { "rights_of_labour" }));
        Assert.True(anachronism < Fixed.One);
    }

    [Fact]
    public void Persuasion_OnlyScalesResources()
    {
        // A brilliant speech with nothing pledged behind it moves nothing; the same speech with money behind it does.
        var sim = SimInDebate();
        var a = sim.State.Politics.Acts[sim.State.Politics.Debate!.Act];
        int me = 0;
        var m = Enumerable.Repeat(Fixed.One, sim.State.Politics.FirmCount).ToArray();
        var hi = (Fixed[])m.Clone(); hi[me] = Fixed.FromDecimal(1.3m);
        Assert.Equal(PoliticsSystem.ContestShare(sim.Data, sim.State, a, m), PoliticsSystem.ContestShare(sim.Data, sim.State, a, hi));
        a.EffortPro[me] = Fixed.FromInt(5000);
        Assert.True(PoliticsSystem.ContestShare(sim.Data, sim.State, a, hi) > PoliticsSystem.ContestShare(sim.Data, sim.State, a, m));
    }

    [Fact]
    public void PoliticsCommands_RoundTripThroughJson()
    {
        var cmds = new SimCommand[]
        {
            new LobbyCommand(3, P, "corn_law_repeal", "aye", 960), new BuyBoroughCommand(3, P), new BuyPlaceCommand(3, P),
            new StandForSeatCommand(3, P), new ProposeBillCommand(3, P, "bounty", Good: "grain", Permille: 50),
            new PromotePrivateActCommand(3, P, "london", "wharf"), new FoundLeagueCommand(3, P, "corn_law_repeal", "aye"),
            new JoinLeagueCommand(3, P, 4), new DebatePledgeCommand(3, P, "corn_law_repeal", "no", 10),
            new DebateSpeechCommand(3, P, "corn_law_repeal", "abc", L(new[] { "landed" }, new[] { "religion" }, new[] { new Claim("threat", Value: 400) })),
            new DebateRebuttalCommand(3, P, "corn_law_repeal", L(Array.Empty<string>(), Array.Empty<string>(), contests: new[] { new ClaimContest("rival", 0) })),
            new DebateAbstainCommand(3, P, "corn_law_repeal"), new DebateAdvanceCommand(3, "corn_law_repeal"),
        };
        foreach (var c in cmds)
        {
            string json = System.Text.Json.JsonSerializer.Serialize(c);
            var back = System.Text.Json.JsonSerializer.Deserialize<SimCommand>(json)!;
            Assert.Equal(c.GetType(), back.GetType());
            Assert.Equal(json, System.Text.Json.JsonSerializer.Serialize(back));
        }
    }

    [Fact]
    public void League_PoolsMembersEffort()
    {
        var sim = NewSim(others: new[] { "rival" });
        Act(sim, "economical_reform").Stage = ActStage.Proposed;
        sim.Execute(new LobbyCommand(0, P, "economical_reform", "aye", 1000 * Money.FarthingsPerPound));
        var withoutLeague = sim.Clone();
        sim.Execute(new FoundLeagueCommand(0, P, "economical_reform", "aye"));
        Assert.True(Share(sim, "economical_reform") > Share(withoutLeague, "economical_reform"));
        int id = sim.Snapshot().Politics!.Leagues.Single().Id;
        sim.Execute(new JoinLeagueCommand(0, "rival", id));
        Assert.Equal(2, sim.Snapshot().Politics!.Leagues.Single().Members.Count);
    }
}
