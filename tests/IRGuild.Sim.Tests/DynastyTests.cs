using System.Text.Json;
using IRGuild.Sim.Commands;
using IRGuild.Sim.Data;
using IRGuild.Sim.Dynasty;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.Systems;
using Xunit.Abstractions;

namespace IRGuild.Sim.Tests;

/// <summary>The dynasty layer: families, know-how, marriage, sons-in-law, status (src/IRGuild.Sim/Dynasty).</summary>
public class DynastyTests(ITestOutputHelper output)
{
    private const string P = Simulation.PlayerFirmId;

    private static Simulation NewSim(string start = "merchant", ulong seed = 42) => new(TestData.Load(), seed, start);

    private static void InRange(Fixed x, Fixed lo, Fixed hi) => Assert.True(x >= lo && x <= hi, $"{x} not in [{lo}, {hi}]");

    private static void RunYears(Simulation sim, int years) => sim.RunTicks(years * Simulation.TicksPerYear);

    private static FamilyState PlayerFamily(Simulation sim) => sim.State.Dynasty.Families[0];

    [Fact]
    public void Init_BuildsFirmAndBackgroundFamilies()
    {
        var sim = NewSim();
        var st = sim.State.Dynasty;
        Assert.True(st.Enabled);
        Assert.Equal(sim.State.Firms.Count, st.Families.Count(f => f.Firm >= 0));
        Assert.True(st.Families.Count(f => f.Firm < 0) >= 30);
        var fam = PlayerFamily(sim);
        Assert.Equal("Ashworth", DynastySystem.Surname(sim.Data.Dynasty!, sim.State, fam));
        Assert.Equal(6, st.Members(0).Count());
        Assert.Equal(Denomination.Unitarian, fam.Denomination);
        var gentry = NewSim("gentry");
        Assert.True(PlayerFamily(gentry).LandValue > 0);
        Assert.True(PlayerFamily(gentry).Sigma > PlayerFamily(sim).Sigma, "gentry start outranks the merchant start");
        var snap = sim.Snapshot();
        Assert.NotNull(snap.Families);
        Assert.Equal(6, snap.Families!.First(f => f.Firm == P).Members.Count);
    }

    [Fact]
    public void Deterministic_AndCloneable_OverSixtyYears()
    {
        var a = NewSim(seed: 7);
        var b = NewSim(seed: 7);
        RunYears(a, 30);
        RunYears(b, 30);
        Assert.Equal(a.StateHash(), b.StateHash());
        var c = a.Clone();
        RunYears(a, 30);
        RunYears(c, 30);
        Assert.Equal(a.StateHash(), c.StateHash());
        Assert.NotEqual(a.StateHash(), NewSim(seed: 8).StateHash());
    }

    [Fact]
    public void DynastyState_IsHashed()
    {
        var a = NewSim();
        var b = NewSim();
        b.Execute(new SetMarriageHoldCommand(0, P, 2, true));
        Assert.NotEqual(a.StateHash(), b.StateHash());
    }

    [Fact]
    public void Demography_KeepsFamiliesAlive_AndHeadsInPlace()
    {
        var sim = NewSim(seed: 3);
        int startAlive = sim.State.Dynasty.People.Count(p => p.Alive);
        RunYears(sim, 100);
        var st = sim.State.Dynasty;
        int alive = st.People.Count(p => p.Alive);
        output.WriteLine($"alive {startAlive} → {alive}; ever lived {st.People.Count}; extinct bg {st.Families.Count(f => f.Extinct)}");
        Assert.InRange(alive, startAlive / 2, startAlive * 4);
        foreach (var f in st.Families.Where(f => f.Firm >= 0))
        {
            Assert.True(f.Head >= 0 && st.People[f.Head].Alive && st.People[f.Head].Family == f.Index, $"family {f.Id} has a living head");
        }
        // Some of the 1770 generation must have died. (Not checked via State.Events: that log keeps only the
        // last WorldState.MaxEvents entries, so a busy economy can scroll the death notices out.)
        Assert.Contains(st.People.Take(startAlive), p => !p.Alive);
    }

    [Fact]
    public void Succession_EldestAdultSonInherits_AndKnowHowIsLostWithTheDead()
    {
        var sim = NewSim();
        RunYears(sim, 6); // Thomas (14 in 1770) is 20
        var st = sim.State.Dynasty;
        var fam = PlayerFamily(sim);
        var head = st.People[fam.Head];
        var sons = st.Members(0).Where(p => p.Male && p.Father == head.Id && p.Age(sim.State.Year(sim.Data)) >= 18).OrderBy(p => p.BirthYear).ToList();
        Assert.NotEmpty(sons);
        Fixed headTextiles = head.KnowHow[sim.Data.Dynasty!.IndustryIndex("textiles")];
        head.DeathYear = sim.State.Year(sim.Data);
        st.SetManages(head, -1);
        sim.RunTicks(Simulation.TicksPerYear);
        Assert.Equal(sons[0].Id, PlayerFamily(sim).Head);
        Assert.True(PlayerFamily(sim).KnowHow[sim.Data.Dynasty.IndustryIndex("textiles")] < headTextiles);
    }

    [Fact]
    public void KnowHow_ApprenticeLearns_SchoolboyDoesNot()
    {
        var sim = NewSim();
        var st = sim.State.Dynasty;
        int tex = sim.Data.Dynasty!.IndustryIndex("textiles");
        var thomas = st.Members(0).First(p => p.Male && p.Age(1770) == 14);
        var william = st.Members(0).First(p => p.Male && p.Age(1770) == 9);
        sim.Execute(new SetEducationCommand(0, P, thomas.Id, "works", "textiles"));
        sim.Execute(new SetEducationCommand(0, P, william.Id, "school"));
        Fixed w0 = william.KnowHow[tex];
        RunYears(sim, 5);
        Assert.True(thomas.KnowHow[tex] > DynastyData.F(0.4m), $"apprentice {thomas.KnowHow[tex]}");
        Assert.Equal(w0, william.KnowHow[tex]);
        Assert.True(william.Schooled);
    }

    [Fact]
    public void KnowHow_SetsWorksProductivity()
    {
        var data = TestData.Load();
        var sim = NewSim();
        sim.Execute(new BuildCommand(0, P, "manchester", "spinning_mill"));
        sim.Execute(new BuildCommand(0, P, "sheffield", "cutlery_workshop"));
        var mill = sim.State.Buildings.First(b => b.Type == data.BuildingTypeIndex("spinning_mill"));
        var cutlery = sim.State.Buildings.First(b => b.Type == data.BuildingTypeIndex("cutlery_workshop"));
        Fixed fm = Productivity.KnowHowFactor(data, sim.State, mill, false);
        Fixed fc = Productivity.KnowHowFactor(data, sim.State, cutlery, false);
        Assert.Equal(Fixed.One, fm); // the head knows textiles (0.7 ≥ 0.6 frontier)
        Assert.Equal(DynastyData.F(data.Dynasty!.File.KnowHow.ProductivityFloor), fc); // nobody knows cutlery
        Assert.Equal(2, Productivity.FrontierIndustries(data, sim.State, 0)); // textiles and trade
    }

    [Fact]
    public void MarriageMarket_MatchesPeople_MovesPortions_AndQuakersMarryIn()
    {
        int marriages = 0, quakerIn = 0, quakerOut = 0, crossClass = 0;
        long portions = 0;
        foreach (ulong seed in new ulong[] { 1, 2, 3 })
        {
            var sim = NewSim(seed: seed);
            var st = sim.State.Dynasty;
            var marriedBefore = st.People.Where(p => p.Spouse >= 0).Select(p => p.Id).ToHashSet();
            RunYears(sim, 40);
            foreach (var w in st.People.Where(p => !p.Male && p.Spouse >= 0 && !marriedBefore.Contains(p.Id)))
            {
                var h = st.People[w.Spouse];
                marriages++;
                portions += w.Jointure;
                var bf = st.Families[w.BirthFamily];
                var hf = st.Families[h.BirthFamily];
                if (w.MarriedYear < 1859 && (bf.Denomination == Denomination.Quaker || hf.Denomination == Denomination.Quaker))
                {
                    if (bf.Denomination == hf.Denomination) quakerIn++; else quakerOut++;
                }
                if (bf.Class != hf.Class) crossClass++;
            }
        }
        output.WriteLine($"marriages {marriages}, jointures {portions}, Quaker in/out {quakerIn}/{quakerOut}, cross-class {crossClass}");
        Assert.True(marriages > 60, $"marriages {marriages}");
        Assert.True(portions > 0);
        Assert.True(quakerIn > quakerOut, $"Quaker endogamy {quakerIn} vs {quakerOut}");
        Assert.True(crossClass > 0 && crossClass < marriages);
    }

    [Fact]
    public void Proposal_ForDaughter_SettlesInJanuary_WithThePortion()
    {
        var sim = NewSim();
        int from = sim.Data.Dynasty!.File.Marriage.WomenFromAge;
        RunYears(sim, from - 18);
        sim.StepMonth(); // past this January's market: Anne (17 in 1770) reaches the marriageable age at the next one
        var snap = sim.Snapshot();
        var fam = snap.Families!.First(f => f.Firm == P);
        var anne = fam.Members.First(m => m.Name.StartsWith("Anne"));
        var list = fam.Suitors.First(s => s.PersonId == anne.Id).Suitors;
        Assert.NotEmpty(list);
        var best = list[0];
        // Offer over the market's quote: enough to carry the match even if its surplus is slightly negative.
        long scale = Math.Max(best.PortionFarthings, 240_000);
        long portion = best.PortionFarthings + scale * Math.Max(0, -2 * best.TotalPermille + 300) / 1000;
        sim.Execute(new ProposeMatchCommand(sim.Tick, P, anne.Id, best.Id, portion));
        RunYears(sim, 1);
        var a = sim.State.Dynasty.People[(int)anne.Id];
        foreach (var e in sim.State.Events.Where(e => e.Firm == 0)) output.WriteLine(e.Message);
        output.WriteLine($"best {best.Name} total {best.TotalPermille} quote {best.PortionFarthings} offered {portion}");
        Assert.Equal(best.Id, a.Spouse);
        Assert.Equal(DynastyData.F(sim.Data.Dynasty!.File.Marriage.JointureRate).MulRound(portion), a.Jointure);
        Assert.NotEqual(0, a.Family);
        Assert.Contains(sim.State.Events, e => e.Message.Contains("has married"));
    }

    [Fact]
    public void SonInLaw_ManagesWithPartialLoyalty_FamilyWithFull()
    {
        var data = TestData.Load();
        var sim = NewSim();
        var st = sim.State.Dynasty;
        int span = data.Economy.FamilySpanOfControl;
        sim.State.Firms[0].Cash = 50_000_000; // fixture: enough to build past the span
        for (int i = 0; i < span + 2; i++) sim.Execute(new BuildCommand(0, P, "manchester", "weaving_shed"));
        Assert.Equal(span + 2, sim.State.Buildings.Count(b => b.Firm == 0));
        var works = sim.State.Buildings.Where(b => b.Firm == 0).OrderBy(b => b.Id).ToList();
        var hired = works[^1];
        Assert.True(Management.IsManaged(data, sim.State, hired));
        Fixed hiredLoss = DynastyManagement.BuildingLoss(data, sim.State, hired, true);
        Assert.True(hiredLoss > Fixed.Zero);

        // Marry Anne to a background man by hand (a deterministic test fixture), then appoint him.
        var anne = st.Members(0).First(p => !p.Male && p.Age(1770) == 17);
        var groom = st.People.First(p => p.Alive && p.Male && p.Family > 4 && p.Spouse < 0 && p.Age(1770) >= 21);
        anne.Spouse = groom.Id; groom.Spouse = anne.Id; anne.Family = groom.Family;
        DynastySystem.Recompute(data, sim.State);
        InRange(groom.Lambda, DynastyData.F(0.4m), DynastyData.F(0.8m));
        sim.Execute(new AppointManagerCommand(0, P, hired.Id, groom.Id));
        Assert.False(Management.IsManaged(data, sim.State, hired));
        Fixed silLoss = DynastyManagement.BuildingLoss(data, sim.State, hired, false);
        Assert.True(silLoss > Fixed.Zero && silLoss < hiredLoss, $"{silLoss} vs {hiredLoss}");
        Assert.True(DynastyManagement.PaysSalary(data, sim.State, hired, false));

        // A son runs a works with no agency loss and no salary.
        var other = works[^2];
        var thomas = st.Members(0).First(p => p.Male && p.Age(1770) == 14);
        RunYears(sim, 3); // Thomas turns 17
        sim.Execute(new AppointManagerCommand(sim.Tick, P, other.Id, thomas.Id));
        Assert.Equal(Fixed.Zero, DynastyManagement.BuildingLoss(data, sim.State, other, Management.IsManaged(data, sim.State, other)));
        Assert.False(DynastyManagement.PaysSalary(data, sim.State, other, false));

        // Dismissing the son-in-law is a public quarrel.
        Fixed s0 = PlayerFamily(sim).Status;
        sim.Execute(new DismissManagerCommand(sim.Tick, P, hired.Id));
        Assert.True(PlayerFamily(sim).Status < s0);
        Assert.True(groom.LambdaPenalty > Fixed.Zero);
    }

    [Fact]
    public void Status_LandMaturesSlowly_AndTradeCostsStanding()
    {
        var data = TestData.Load();
        var sim = NewSim("gentry");
        var fam = PlayerFamily(sim);
        sim.Execute(new BuyLandCommand(0, P, 480_000)); // within the squire's cash: no free credit line (ADR-014)
        Assert.Equal(2, fam.Land.Count);
        Assert.Equal(sim.State.Year(data), fam.Land[1].YearBought);

        // Visible trade: the squire running his own coal pit has v > 0; a family without works has v = 0.
        Assert.True(DynastySystem.VisibleTrade(data, sim.State, fam) > Fixed.Zero);
        Assert.Equal(Fixed.Zero, DynastySystem.VisibleTrade(data, sim.State, sim.State.Dynasty.Families.First(f => f.Class == SocialClass.Peer)));
    }

    [Fact]
    public void Status_RaisesCreditLine_WithinBounds()
    {
        var data = TestData.Load();
        var sim = NewSim("gentry");
        var f = sim.State.Firms[0];
        Fixed m = StatusQuery.CreditMultiplier(data, sim.State, 0);
        InRange(m, DynastyData.F(0.8m), DynastyData.F(1.2m));
        long before = Credit.Limit(data, sim.State, f);
        sim.Execute(new BuyLandCommand(0, P, 96_000));
        Assert.True(Credit.Limit(data, sim.State, f) > before - 96_000, "land is collateral, though less than cash");
        foreach (var fam in sim.State.Dynasty.Families) InRange(StatusQuery.CreditMultiplier(data, sim.State, fam.Firm), DynastyData.F(0.8m), DynastyData.F(1.2m));
    }

    [Fact]
    public void StatusQuery_SeatsAndAddStatus_ForPolitics()
    {
        var data = TestData.Load();
        var sim = NewSim();
        Assert.Equal(StatusRank.None, StatusQuery.Rank(data, sim.State, 0));
        StatusQuery.SetSeatsHeld(sim.State, 0, 2);
        Assert.Equal(2, StatusQuery.SeatsHeld(sim.State, 0));
        Assert.Equal(StatusRank.MemberOfParliament, StatusQuery.Rank(data, sim.State, 0));
        Fixed sig = StatusQuery.Sigma(data, sim.State, 0);
        StatusQuery.AddStatus(data, sim.State, 0, Fixed.FromInt(500), "test");
        Assert.True(StatusQuery.Sigma(data, sim.State, 0) > sig);
        Assert.Equal(Fixed.One, StatusQuery.Sigma(data, sim.State, 0));
        StatusQuery.AddStatus(data, sim.State, 0, Fixed.FromInt(-10_000), "");
        Assert.Equal(Fixed.Zero, StatusQuery.StatusStock(sim.State, 0));
    }

    [Fact]
    public void StatusQuery_LandValue_IsTheEstateAtCost()
    {
        var gentry = NewSim("gentry");
        Assert.Equal(PlayerFamily(gentry).LandValue, StatusQuery.LandValue(gentry.State, 0));
        Assert.Equal(6000L * 960, StatusQuery.LandValue(gentry.State, 0));
        Assert.Equal(0, StatusQuery.LandValue(NewSim("merchant").State, 0));
        Assert.Equal(0, StatusQuery.LandValue(gentry.State, 999));
    }

    [Fact]
    public void StatusQuery_KinLenders_AreTheLivingInLawFamilies()
    {
        var sim = NewSim("gentry", 3);
        var st = sim.State.Dynasty;
        int years = 0;
        while (years < 20 && StatusQuery.KinLenders(sim.State, 0).Count == 0) { RunYears(sim, 1); years++; }
        var (n, w) = StatusQuery.KinLenders(sim.State, 0);
        Assert.True(n > 0, "a gentry family with two marriageable children forms an in-law link within 20 years");
        var kin = st.People.Where(p => p.Alive && p.Spouse >= 0 && st.People[p.Spouse].Alive)
            .Select(p => p.Family == 0 && p.BirthFamily != 0 ? p.BirthFamily : p.BirthFamily == 0 && p.Family != 0 ? p.Family : -1)
            .Where(f => f > 0 && !st.Families[f].Extinct).Distinct().ToList();
        Assert.Equal(kin.Count, n);
        Assert.Equal(kin.Sum(f => st.Families[f].Wealth), w);
        Assert.Equal((0, 0L), StatusQuery.KinLenders(sim.State, 999));
    }

    [Fact]
    public void StatusQuery_ForecloseLand_TakesNewestParcelsAndStanding()
    {
        var data = TestData.Load();
        var sim = NewSim("gentry");
        var fam = PlayerFamily(sim);
        fam.Land.Add(new LandParcel(1000L * 960, sim.State.Year(data)));   // a recent purchase
        long before = fam.LandValue;
        Fixed status = fam.Status;
        long taken = StatusQuery.ForecloseLand(data, sim.State, 0, 1500L * 960);
        Assert.Equal(1500L * 960, taken);
        Assert.Equal(before - taken, fam.LandValue);
        Assert.Single(fam.Land);                                         // the new parcel went first, then 500 of the old
        Assert.Equal(5500L * 960, fam.Land[0].Farthings);
        Assert.True(fam.Status < status);
        Assert.Equal(5500L * 960, StatusQuery.ForecloseLand(data, sim.State, 0, long.MaxValue / 2)); // capped at holdings
        Assert.Empty(fam.Land);
        Assert.Equal(0, StatusQuery.ForecloseLand(data, sim.State, 0, 960));
    }

    /// <summary>A widowed head who remarries out of the family (or leaves) hands it on in the same January, not a year later.</summary>
    [Theory]
    [InlineData(3UL)]
    [InlineData(7UL)]
    [InlineData(12UL)]
    public void Heads_AreAlwaysLivingMembers_AfterEveryJanuary(ulong seed)
    {
        var sim = NewSim(seed: seed);
        var st = sim.State.Dynasty;
        for (int y = 0; y < 80; y++)
        {
            RunYears(sim, 1);
            foreach (var f in st.Families.Where(f => !f.Extinct))
            {
                Assert.True(f.Head >= 0, $"{f.Id} has no head in {sim.State.Year(sim.Data)}");
                var h = st.People[f.Head];
                Assert.True(h.Alive && h.Family == f.Index, $"{f.Id}: head {h.Id} alive={h.Alive} family={h.Family} in {sim.State.Year(sim.Data)}");
            }
        }
    }

    /// <summary>Family money shows in the accounts: land is capital (Building), gifts and portions are family drawings (Family).</summary>
    [Fact]
    public void FamilyFlows_AppearInTheLedger_BelowOperatingProfit()
    {
        var sim = NewSim("gentry");
        var f = sim.State.Firms[0];
        long profit = f.OperatingProfitThisMonth;
        sim.Execute(new BuyLandCommand(sim.Tick, P, 96_000));
        Assert.Equal(96_000, f.InvestmentThisMonth);
        sim.Execute(new PhilanthropyCommand(sim.Tick, P, 9_600));
        Assert.Equal(9_600, f.FamilyThisMonth);
        DynastySystem.Pay(sim.State, PlayerFamily(sim), -4_800); // rent received
        Assert.Equal(4_800, f.FamilyThisMonth);
        Assert.Equal(profit, f.OperatingProfitThisMonth);
        sim.StepMonth(); // land rent now arrives monthly on its own line (ADR-034 addendum), not inside Family
        Assert.Equal(f.LastMonth.Family, sim.Snapshot().Firms.First(x => x.IsPlayer).Family);
        Assert.True(f.LastMonth.Rent > 0, "the month's land rent is on the Rent line");
        Assert.Equal(f.LastMonth.Rent, sim.Snapshot().Firms.First(x => x.IsPlayer).Rent);
    }

    [Fact]
    public void Drawings_ScaleWithWealthAndStanding_AndNeverOverdraw()
    {
        var sim = NewSim("gentry");
        var st = sim.State.Dynasty;
        long Gbp(FamilyState f) => DynastySystem.DrawingsPerYear(sim.Data, sim.State, f) / 960;
        var gentry = st.Families.Where(f => f.Firm < 0 && f.Class == SocialClass.Gentry).ToList();
        var merchants = st.Families.Where(f => f.Firm < 0 && f.Class == SocialClass.Merchant).ToList();
        double g = gentry.Average(f => (double)Gbp(f)), m = merchants.Average(f => (double)Gbp(f));
        output.WriteLine($"drawings: gentry £{g:0}, merchant £{m:0}, player squire £{Gbp(PlayerFamily(sim))}");
        Assert.InRange(g, 600, 3000);     // landed households spend from about £1,000 (Cem's band £1-3k)
        Assert.InRange(m, 150, 700);      // middling households: a few hundred a year
        // An idle family with no income runs its cash down to the reserve, never below zero, and never goes bankrupt on drawings.
        var idle = NewSim("merchant", 4);
        RunYears(idle, 30);
        var f0 = idle.State.Firms[0];
        Assert.False(f0.Bankrupt);
        Assert.True(f0.Cash >= 0);
    }

    [Fact]
    public void Jointure_IsPaidOnlyFromCashOnHand()
    {
        var sim = NewSim("merchant");
        var st = sim.State.Dynasty;
        var f = sim.State.Firms[0];
        var fam = PlayerFamily(sim);
        var head = st.People[fam.Head];
        var wife = st.People[head.Spouse];
        wife.Jointure = 10_000_000;                      // a huge jointure
        head.DeathYear = sim.State.Year(sim.Data);       // and a widow
        f.Cash = 960;
        RunYears(sim, 2);
        Assert.False(f.Bankrupt);
    }

    [Fact]
    public void YearSeries_InterpolatesAndHoldsFlat()
    {
        var series = new List<YearValue> { new() { Year = 1800, Value = 1.2m }, new() { Year = 1850, Value = 0.7m } };
        Assert.Equal(DynastyData.F(1.2m), DynastyData.AtYear(series, 1770, Fixed.One));
        Assert.Equal(DynastyData.F(0.95m), DynastyData.AtYear(series, 1825, Fixed.One));
        Assert.Equal(DynastyData.F(0.7m), DynastyData.AtYear(series, 1900, Fixed.One));
        Assert.Equal(Fixed.One, DynastyData.AtYear(new List<YearValue>(), 1825, Fixed.One));
    }

    [Fact]
    public void Sterility_IsFixedPerWoman_AtRoughlyTheDataShare()
    {
        var sim = NewSim();
        var dd = sim.Data.Dynasty!;
        var women = sim.State.Dynasty.People.Where(p => !p.Male).ToList();
        int sterile = women.Count(w => DynastySystem.Sterile(dd, sim.State.Seed, w));
        Assert.Equal(sterile, women.Count(w => DynastySystem.Sterile(dd, sim.State.Seed, w)));
        double share = sterile / (double)women.Count, target = (double)dd.File.Demography.SterileShare;
        output.WriteLine($"sterile {sterile}/{women.Count} vs {target}");
        Assert.InRange(share, target / 3, target * 3);
    }

    [Fact]
    public void ExtinctLandedLine_PassesEstateAndTitleToAnHeir()
    {
        var sim = NewSim(seed: 9);
        var st = sim.State.Dynasty;
        var peer = st.Families.First(f => f.Firm < 0 && f.Class == SocialClass.Peer);
        long land = peer.LandValue;
        int classCount = st.Families.Count(f => !f.Extinct && f.Class == SocialClass.Peer);
        foreach (var p in st.Members(peer.Index).ToList()) p.DeathYear = sim.State.Year(sim.Data);
        RunYears(sim, 1);
        Assert.True(peer.Extinct);
        Assert.Equal(0, peer.LandValue);
        var heir = st.Families.Last(f => f.Class == SocialClass.Peer && !f.Extinct);
        Assert.Equal(2, heir.Title);
        Assert.True(heir.LandValue >= land);
        Assert.Equal(classCount, st.Families.Count(f => !f.Extinct && f.Class == SocialClass.Peer));
    }

    [Fact]
    public void Titles_AreRationed_AndGoToTheTop()
    {
        var sim = NewSim(seed: 5);
        var st = sim.State.Dynasty;
        int titled0 = st.Families.Count(f => f.Title > 0);
        RunYears(sim, 50);
        int titled = st.Families.Count(f => f.Title > 0 && !f.Extinct);
        output.WriteLine($"titled {titled0} → {titled}");
        // 1.5 baronetcies + 0.5 peerages a decade: about 10 new honours in 50 years, never 30.
        Assert.InRange(st.Families.Count(f => f.Title > 0) - titled0, 1, 15);
    }

    [Fact]
    public void Commands_RoundTripThroughJson()
    {
        SimCommand[] cmds =
        [
            new BuyLandCommand(3, P, 1000), new SellLandCommand(3, P, 10), new BuildCountryHouseCommand(3, P), new PhilanthropyCommand(3, P, 5),
            new SetEducationCommand(3, P, 4, "works", "textiles"), new AppointManagerCommand(3, P, 7, 4), new DismissManagerCommand(3, P, 7),
            new ProposeMatchCommand(3, P, 2, 99, 240_000), new SetMarriageHoldCommand(3, P, 2, true),
        ];
        foreach (var c in cmds)
        {
            string json = JsonSerializer.Serialize<SimCommand>(c);
            Assert.Equal(c, JsonSerializer.Deserialize<SimCommand>(json));
        }
    }

    [Fact]
    public void WithoutDynastyData_EverythingIsNeutral()
    {
        var data = GameData.LoadFromDirectory(TestData.GameDataDir);
        data.Dynasty = null;
        var sim = new Simulation(data, 42, "merchant");
        Assert.False(sim.State.Dynasty.Enabled);
        Assert.Equal(Fixed.One, StatusQuery.CreditMultiplier(data, sim.State, 0));
        sim.RunTicks(Simulation.TicksPerYear * 2);
        Assert.Null(sim.Snapshot().Families);
    }

    /// <summary>Balance check: what the dynasty layer does to AI firms' net worth after 50 years (printed; loose bound).</summary>
    [Fact]
    public void Diagnostics_AiNetWorth_WithAndWithoutDynasty()
    {
        // Averaged over seeds: seed 42 alone sits at 0.29-0.36 of the no-dynasty wealth while seeds 1-3 sit at 0.5-1.1,
        // so a one-seed bound fails on unrelated calibration changes (e.g. colliery capital, PR 125).
        var ratios = new List<double>();
        foreach (ulong seed in new ulong[] { 42, 1, 2, 3 })
        {
            var off = GameData.LoadFromDirectory(TestData.GameDataDir);
            off.Dynasty = null;
            var a = new Simulation(TestData.Load(), seed, "merchant");
            var b = new Simulation(off, seed, "merchant");
            RunYears(a, 50);
            RunYears(b, 50);
            long wa = a.Snapshot().Firms.Where(f => f.IsAi).Sum(f => f.NetWorth) / 960;
            long wb = b.Snapshot().Firms.Where(f => f.IsAi).Sum(f => f.NetWorth) / 960;
            long land = a.State.Dynasty.Families.Where(f => f.Firm > 0).Sum(f => f.LandValue) / 960;
            output.WriteLine($"seed {seed}, AI net worth 1820: with dynasty £{wa:N0} (+ land £{land:N0}), without £{wb:N0}");
            ratios.Add((double)(wa + land) / Math.Max(1, wb));
        }
        Assert.True(ratios.Average() > 1.0 / 3, $"the dynasty layer must not wreck the AI economy: {string.Join(", ", ratios.Select(r => r.ToString("F2")))}");
    }

    /// <summary>Diagnostics for calibration, printed with -v n (not an assertion on history).</summary>
    [Fact]
    public void Diagnostics_HundredYears()
    {
        var sim = NewSim("merchant", 11);
        var data = sim.Data;
        for (int decade = 0; decade < 10; decade++)
        {
            RunYears(sim, 10);
            var st = sim.State.Dynasty;
            int y = sim.State.Year(data);
            var newWives = st.People.Where(p => !p.Male && p.MarriedYear > y - 10).ToList();
            double meanAge = newWives.Count == 0 ? 0 : newWives.Average(p => p.MarriedYear - p.BirthYear);
            var pf = PlayerFamily(sim);
            output.WriteLine($"{y}: alive {st.People.Count(p => p.Alive)}, families {st.Families.Count(f => !f.Extinct)}, weddings {newWives.Count}, " +
                             $"bride age {meanAge:0.0}, player σ {pf.Sigma} S {pf.Status}, titled {st.Families.Count(f => f.Title > 0 && !f.Extinct)}, " +
                             $"frontier {Productivity.FrontierIndustries(data, sim.State, 0)}, AI land {st.Families.Where(f => f.Firm > 0).Sum(f => f.LandValue) / 960}");
        }
    }
}
