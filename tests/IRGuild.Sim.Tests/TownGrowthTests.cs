using IRGuild.Sim.Commands;
using IRGuild.Sim.Data;
using IRGuild.Sim.Systems;

namespace IRGuild.Sim.Tests;

/// <summary>Endogenous town growth (ADR-026): works, pay, provisions and the improvement fund move towns; plots and plan editions follow.</summary>
public class TownGrowthTests
{
    private const string P = Simulation.PlayerFirmId;
    private static Simulation NewSim(ulong seed = 42) => new(TestData.Load(), seed, "merchant");
    private static CitySnapshot Town(Simulation sim, string id) => sim.Snapshot().Cities.Single(c => c.Id == id);

    private static void Months(Simulation sim, int n) { for (int i = 0; i < n; i++) sim.StepMonth(); }

    [Fact]
    public void ShippedData_BritishTownsGrow_AbroadDoesNot()
    {
        var sim = NewSim();
        Assert.All(sim.Snapshot().Cities.Where(c => !c.Abroad), c => Assert.NotNull(c.Growth));
        Assert.All(sim.Snapshot().Cities.Where(c => c.Abroad), c => Assert.Null(c.Growth));
    }

    [Fact]
    public void GrowthPlots_AreClosedAtTheStart_AndCannotBeBuilt()
    {
        var sim = NewSim();
        var mcr = Town(sim, "manchester");
        Assert.DoesNotContain(mcr.Plots, p => p.Id == "riverside-12");
        Assert.Contains(mcr.Growth!.UpcomingPlots, p => p.Id == "riverside-12");
        Assert.Equal(34, mcr.Growth.UpcomingPlots.Count); // town plots v2: 34 growth plots
        Assert.Contains(mcr.Plots, p => p.Id == "riverside-11"); // v2 base plots are open from the start
        Assert.True(mcr.Growth.UpcomingPlots.Zip(mcr.Growth.UpcomingPlots.Skip(1)).All(x => x.First.Population <= x.Second.Population));

        sim.State.Firms[0].Cash += 9_600_000;
        sim.Execute(new BuildCommand(sim.Tick, P, "manchester", "spinning_mill", "riverside-12"));
        Assert.DoesNotContain(sim.Snapshot().Buildings, b => b.Plot == "riverside-12");
        Assert.Contains(sim.State.Events, e => e.Message.Contains("opens when Manchester reaches"));
    }

    [Fact]
    public void GrowthPlot_OpensWhenTheTownReachesIt_AndStaysOpen()
    {
        var sim = NewSim();
        var first = Town(sim, "manchester").Growth!.UpcomingPlots[0];
        int c = sim.Data.CityIndex("manchester");
        sim.State.Population[c] = first.Population + 10_000;
        Months(sim, 1);
        Assert.Contains(Town(sim, "manchester").Plots, p => p.Id == first.Id);
        Assert.Contains(sim.State.Events, e => e.Message.Contains("plot is open"));
        sim.State.Population[c] = 20_000; // the town empties; the plot does not close
        Months(sim, 1);
        Assert.Contains(Town(sim, "manchester").Plots, p => p.Id == first.Id);
        sim.Execute(new BuildCommand(sim.Tick, P, "manchester", first.Kind == "riverside" ? "spinning_mill" : "hardware_workshop", first.Id));
    }

    [Fact]
    public void Edition_FollowsTheHighestPopulation_AndNeverGoesBack()
    {
        var sim = NewSim();
        int c = sim.Data.CityIndex("birmingham");
        Assert.Equal(0, Town(sim, "birmingham").Growth!.Edition);
        long at1835 = sim.Data.Towns!.OfCity[c]!.Stages.Single(s => s.Edition == 1835).Population;
        sim.State.Population[c] = at1835 * 12 / 10;
        Months(sim, 1);
        Assert.Equal(1835, Town(sim, "birmingham").Growth!.Edition);
        sim.State.Population[c] = 30_000;
        Months(sim, 1);
        Assert.Equal(1835, Town(sim, "birmingham").Growth!.Edition);
    }

    [Fact]
    public void Works_RaiseTheTarget_AndTheTownGrows()
    {
        var control = NewSim();
        var built = NewSim();
        built.State.Firms[0].Cash += 96_000_000;
        foreach (var plot in new[] { "riverside-1", "riverside-2", "riverside-4", "riverside-5" })
            built.Execute(new BuildCommand(built.Tick, P, "manchester", "weaving_shed", plot));
        Months(control, 1); Months(built, 1);
        var g0 = Town(control, "manchester").Growth!;
        var g1 = Town(built, "manchester").Growth!;
        // Four handloom sheds × £65 a month of labour (wages + the labour share of running cost) × 20 people per £ × the health
        // factor (×0.875: the infirmary serves half of 1770 Manchester, ADR-028) ≈ 4,550 more people.
        Assert.True(g1.WorksPeople - g0.WorksPeople is > 4_000 and < 5_100, $"{g1.WorksPeople - g0.WorksPeople}");
        Assert.True(g1.Target > g0.Target);
        Months(control, 119); Months(built, 119);
        // Ten years on, part of the first-month works effect remains in the gap: the sheds displace background weaving (which
        // tapers rather than stopping, economy.backgroundSmoothBand), and carriers that pay the market wedge (ADR-031) leave
        // Manchester's yarn and cloth markets a little thinner.
        Assert.True(Town(built, "manchester").Population > Town(control, "manchester").Population + 750, $"{Town(built, "manchester").Population} vs {Town(control, "manchester").Population}");
    }

    [Fact]
    public void PayPremium_CostsWages_AndDrawsPeople()
    {
        var sim = NewSim();
        sim.State.Firms[0].Cash += 9_600_000;
        sim.Execute(new BuildCommand(sim.Tick, P, "manchester", "spinning_mill", "riverside-1"));
        var mill = sim.State.Buildings.Single(b => b.Firm == 0 && b.Type == sim.Data.BuildingTypeIndex("spinning_mill"));
        Months(sim, 1);
        long people = Town(sim, "manchester").Growth!.WorksPeople;
        long wages = mill.RecentAccounts()[^1][2];
        sim.Execute(new SetPayCommand(sim.Tick, P, mill.Id, 20));
        Assert.Equal(20, sim.Snapshot().Buildings.Single(b => b.Id == mill.Id).PayPremiumPercent);
        Months(sim, 2);
        Assert.True(Town(sim, "manchester").Growth!.WorksPeople > people);
        Assert.InRange(mill.RecentAccounts()[^1][2], wages * 115 / 100, wages * 125 / 100);

        sim.Execute(new SetPayCommand(sim.Tick, P, mill.Id, 90)); // above the maximum: rejected
        Assert.Equal(20, mill.PayPremiumPercent);
    }

    [Fact]
    public void FundTown_PaysForCivicWorks_WhichPullPeople_AndEarnStatus()
    {
        var control = NewSim();
        var funded = NewSim();
        funded.State.Firms[0].Cash += 48_000_000;
        long cash = funded.State.Firms[0].Cash;
        var status = funded.State.Dynasty.OfFirm(0)!.Status;
        funded.Execute(new FundTownCommand(funded.Tick, P, "sheffield", 24_000_000)); // £25,000
        Assert.Equal(cash - 24_000_000, funded.State.Firms[0].Cash);
        Assert.True(funded.State.Dynasty.OfFirm(0)!.Status > status);
        Assert.Equal(24_000_000, Town(funded, "sheffield").Growth!.Fund);
        Assert.Equal(24_000_000, Town(funded, "sheffield").Growth!.Gifts.Single(g => g.Firm == P).Farthings);

        Months(control, 24); Months(funded, 24);
        var g = Town(funded, "sheffield").Growth!;
        Assert.True(g.Amenity > 0 && g.Fund < 24_000_000);
        Assert.InRange(g.AmenityPermille, 1_050, 1_300);
        Assert.True(Town(funded, "sheffield").Population > Town(control, "sheffield").Population * 103 / 100);

        funded.Execute(new FundTownCommand(funded.Tick, P, "canton", 960)); // abroad: no fund
        Assert.Contains(funded.State.Events, e => e.Message.Contains("has no improvement fund"));
    }

    [Fact]
    public void Towns_AreClonedAndHashed()
    {
        var sim = NewSim();
        sim.State.Firms[0].Cash += 9_600_000;
        sim.Execute(new FundTownCommand(sim.Tick, P, "london", 960_000));
        Months(sim, 2);
        var copy = sim.State.Clone();
        Assert.Equal(Hashing.StateHasher.Hash(sim.State), Hashing.StateHasher.Hash(copy));
        copy.Towns.Fund[0] += 1;
        Assert.NotEqual(Hashing.StateHasher.Hash(sim.State), Hashing.StateHasher.Hash(copy));
    }

    [Fact]
    public void HandsOff_OneSeed_TracksTheCensus()
    {
        // The calibration (towns-calibrate) fits the 16-seed median; one seed varies with where the AI houses build
        // (towns-stress: hands-off seeds span about 0.75–1.4 of the census, Sheffield and Birmingham widest).
        var sim = new Simulation(TestData.Load(), 7, withPlayer: false);
        Months(sim, (1831 - 1770) * 12);
        foreach (var t in sim.Data.Towns!.File.Towns)
        {
            long census = t.Census.Single(p => p.Year == 1831).Population;
            Assert.InRange(Town(sim, t.City).Population, census * 75 / 100, census * 140 / 100);
        }
    }

    [Fact]
    public void AHugeEmployer_GrowsTheTownAtMost12PercentAYear_UpToTheCeiling()
    {
        var sim = NewSim();
        int c = sim.Data.CityIndex("newcastle");
        var f = sim.State.Firms[0];
        var shed = Systems.FirmActions.Build(sim.Data, sim.State, f, c, sim.Data.BuildingTypeIndex("weaving_shed"), out _, free: true)!;
        shed.Level = 200; // a million people's worth of work
        f.Cash += 960_000_000;
        long p0 = sim.State.Population[c];
        Months(sim, 12);
        var g = Town(sim, "newcastle").Growth!;
        Assert.InRange(g.Target, g.MaxTarget * 99 / 100, g.MaxTarget); // held at the ceiling (3× the census path this early)
        Assert.InRange(sim.State.Population[c], p0 * 110 / 100, p0 * 113 / 100);
    }

    [Fact]
    public void ATownLosingItsWorks_ShrinksAtMost4PercentAYear_AndNotBelowTheFloor()
    {
        var sim = NewSim();
        int c = sim.Data.CityIndex("manchester");
        sim.State.Population[c] = 90_000; // three times its path, with nothing to hold the people
        Months(sim, 12);
        Assert.InRange(sim.State.Population[c], 86_000, 87_000);
        var g = Town(sim, "manchester").Growth!;
        Assert.True(g.MinTarget >= g.Census * 79 / 100 && g.MinTarget <= g.Census * 81 / 100);
        Assert.True(g.Target >= g.MinTarget);
    }
}
