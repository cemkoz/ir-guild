using IRGuild.Sim.Commands;
using IRGuild.Sim.Dynasty;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Tests;

/// <summary>Complexity tiers, the know-how build gate and hired expert managers (ADR-036).</summary>
public class ExperienceTests
{
    private const string P = Simulation.PlayerFirmId;

    private static Simulation NewSim(string start = "merchant", ulong seed = 42, int? aiHouses = null)
    {
        var sim = new Simulation(TestData.Load(), seed, start, aiHouses: aiHouses);
        sim.State.Firms[0].Cash = 960L * 200_000; // money is never the constraint here
        return sim;
    }

    private static FamilyState Fam(Simulation sim) => sim.State.Dynasty.Families[0];
    private static int Ind(Simulation sim, string id) => sim.Data.Dynasty!.IndustryIndex(id);
    private static Person Head(Simulation sim) => sim.State.Dynasty.People[Fam(sim).Head];

    private static void SetKnowHow(Simulation sim, Person p, string industry, decimal k)
    {
        p.KnowHow[Ind(sim, industry)] = Fixed.FromDecimal(k);
        DynastySystem.Recompute(sim.Data, sim.State);
    }

    private static bool Build(Simulation sim, string type, string city = "sheffield")
    {
        int before = sim.State.Buildings.Count;
        sim.Execute(new BuildCommand(sim.Tick, P, city, type));
        return sim.State.Buildings.Count == before + 1;
    }

    private static string LastLog(Simulation sim) => sim.Snapshot().Events.Last().Message;

    [Fact]
    public void EveryWorksType_HasATierAndAnIndustry()
    {
        var d = TestData.Load();
        Assert.True(d.Dynasty!.Tiers);
        foreach (var bt in d.BuildingTypes)
        {
            Assert.InRange(bt.Tier, 1, 3);
            Assert.True(d.Dynasty.IndustryOfBuildingType[bt.Index] >= 0, bt.Id);
        }
        Assert.Equal(3, d.BuildingTypes[d.BuildingTypeIndex("steelworks")].Tier);
        Assert.Equal(1, d.BuildingTypes[d.BuildingTypeIndex("iron_mine")].Tier);
    }

    [Fact]
    public void Merchant_CannotSpamSteelworks_ButCanOpenTheTradesHeKnows()
    {
        var sim = NewSim();
        Assert.True(Build(sim, "spinning_mill", "manchester"), LastLog(sim)); // textiles 0.7: tier 2 open
        Assert.True(Build(sim, "hardware_workshop"), LastLog(sim));          // tier 1 open to anyone
        Assert.False(Build(sim, "steelworks"));
        Assert.Contains("know-how", LastLog(sim));
        Assert.False(Build(sim, "blast_furnace"));                            // tier 2 iron, no iron know-how
    }

    [Fact]
    public void Spillover_OpensTierTwo_NeverTierThree()
    {
        var sim = NewSim();
        SetKnowHow(sim, Head(sim), "metalwares", 0.7m);
        var g2 = Experience.Check(sim.Data, sim.State, 0, sim.Data.BuildingTypeIndex("engineering_works"));
        Assert.True(g2.Ok, g2.Reason);
        Assert.Equal("related", g2.Via);
        var g3 = Experience.Check(sim.Data, sim.State, 0, sim.Data.BuildingTypeIndex("magneto_works"));
        Assert.False(g3.Ok);
        Assert.Equal(Fixed.Zero, g3.Spill);
    }

    [Fact]
    public void TopTier_EachWorksNeedsItsOwnManager()
    {
        var sim = NewSim();
        sim.RunTicks(Simulation.TicksPerYear * 2); // Thomas (14) comes of age
        SetKnowHow(sim, Head(sim), "iron", 0.7m);
        Assert.True(Build(sim, "steelworks"), LastLog(sim));
        Assert.True(Build(sim, "steelworks"), LastLog(sim)); // the head runs two himself
        Assert.False(Build(sim, "steelworks"));
        Assert.Contains("its own manager", LastLog(sim));
        // An adult son who knows the trade covers one more.
        var son = sim.State.Dynasty.Members(0).First(p => p.Male && p.Id != Fam(sim).Head && p.Age(sim.State.Year(sim.Data)) >= 16);
        SetKnowHow(sim, son, "iron", 0.65m);
        Assert.True(Build(sim, "steelworks"), LastLog(sim));
        Assert.False(Build(sim, "steelworks"));
    }

    [Fact]
    public void Experts_ComeOnlyFromWorksAlreadyRunning_AndRunTheWorksTheyOpen()
    {
        var sim = NewSim();
        int iron = Ind(sim, "iron");
        int sheffield = sim.Data.CityIndex("sheffield");
        Assert.Equal(0, Experience.Available(sim.Data, sim.State, sheffield, iron, 3, 0));
        sim.Execute(new HireExpertCommand(sim.Tick, P, "sheffield", "iron", 3));
        Assert.Empty(sim.State.Dynasty.Experts);

        // A rival's steelworks in Sheffield makes one steel manager hireable there.
        var rival = sim.State.Firms.First(f => f.IsAi);
        Assert.NotNull(Systems.FirmActions.Build(sim.Data, sim.State, rival, sheffield, sim.Data.BuildingTypeIndex("steelworks"), out _, free: true));
        Assert.Equal(1, Experience.Available(sim.Data, sim.State, sheffield, iron, 3, 0));
        sim.Execute(new HireExpertCommand(sim.Tick, P, "sheffield", "iron"));
        var e = Assert.Single(sim.State.Dynasty.Experts);
        Assert.Equal(3, e.Tier);
        Assert.Equal(0, Experience.Available(sim.Data, sim.State, sheffield, iron, 3, 0));

        Assert.True(Build(sim, "steelworks"), LastLog(sim));
        var b = sim.State.Buildings.Last();
        Assert.Equal(b.Id, e.Building);
        Assert.False(Build(sim, "steelworks")); // one expert, one works

        // He draws his salary weekly, booked on the works he runs.
        long wagesBefore = sim.State.Firms[0].WagesThisMonth;
        sim.Step();
        Assert.True(sim.State.Firms[0].WagesThisMonth - wagesBefore >= 0);
        sim.RunTicks(GameClock.DaysPerMonth * 2);
        Assert.True(b.RecentAccounts().Last()[(int)Building.Acct.Wages] >= e.SalaryPerMonth - 4);

        // Released, he is gone; the works stays.
        sim.Execute(new ReleaseExpertCommand(sim.Tick, P, e.Id));
        Assert.Empty(sim.State.Dynasty.Experts);
        Assert.Contains(sim.State.Buildings, x => x.Id == b.Id);
    }

    [Fact]
    public void Practice_IsCappedByTheTierYouRun()
    {
        var sim = NewSim(aiHouses: 0); // no rival families: know-how can also arrive by marriage, and this test is about practice alone
        Assert.True(Build(sim, "iron_mine", "birmingham"), LastLog(sim));
        Assert.True(Build(sim, "iron_mine", "newcastle"), LastLog(sim));
        sim.RunTicks(Simulation.TicksPerYear * 12);
        Fixed iron = Fam(sim).KnowHow[Ind(sim, "iron")];
        Fixed ceiling = Experience.Ceiling(sim.Data.Dynasty!, 1);
        Assert.True(iron <= ceiling, $"iron know-how {iron} above the tier-1 ceiling");
        Assert.True(iron >= Experience.Threshold(sim.Data.Dynasty!, 2), $"iron know-how {iron}: twelve years of mines should open a blast furnace");
        Assert.True(Build(sim, "blast_furnace", "birmingham"), LastLog(sim));
        Assert.False(Build(sim, "steelworks"));
    }

    [Fact]
    public void StartingWorks_AreGrandfathered()
    {
        var sim = NewSim("gentry");
        Assert.Contains(sim.State.Buildings, b => b.Firm == 0 && sim.Data.BuildingTypes[b.Type].Id == "coal_pit");
    }

    [Fact]
    public void Experts_AreHashed_AndCloned()
    {
        var sim = NewSim();
        var rival = sim.State.Firms.First(f => f.IsAi);
        Assert.NotNull(Systems.FirmActions.Build(sim.Data, sim.State, rival, sim.Data.CityIndex("sheffield"), sim.Data.BuildingTypeIndex("blast_furnace"), out _, free: true));
        var a = sim.Clone();
        string before = a.StateHash();
        a.Execute(new HireExpertCommand(a.Tick, P, "sheffield", "iron"));
        Assert.Single(a.State.Dynasty.Experts);
        Assert.NotEqual(before, a.StateHash());
        Assert.Empty(sim.State.Dynasty.Experts);
        var c = a.Clone();
        a.RunTicks(400);
        c.RunTicks(400);
        Assert.Equal(a.StateHash(), c.StateHash());
    }

    [Fact]
    public void Snapshot_ExplainsTheGate()
    {
        var sim = NewSim();
        var x = Assert.Single(sim.Snapshot().Experience!);
        var steel = x.Build.Single(b => b.BuildingType == "steelworks");
        Assert.False(steel.Ok);
        Assert.Equal(3, steel.Tier);
        Assert.Equal(600, steel.NeedPermille);
        Assert.NotNull(steel.Reason);
        Assert.True(x.Build.Single(b => b.BuildingType == "spinning_mill").Ok);
        Assert.Contains(x.Industries, i => i.Id == "textiles" && i.OwnPermille >= 600);
    }
}
