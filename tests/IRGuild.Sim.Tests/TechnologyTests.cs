using System.Text.Json;
using IRGuild.Sim.Commands;
using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.Tech;

namespace IRGuild.Sim.Tests;

/// <summary>Technology vintages (ADR-012): methods, building and retrofitting, patents, background diffusion.</summary>
public class TechnologyTests
{
    private const string P = Simulation.PlayerFirmId;
    private static GameData Data => TestData.Load();
    private static int M(string id) => Data.Technology.MethodIndex(id);

    /// <summary>One simulation run to 1850, shared by the read-only tests below (the sim is deterministic).</summary>
    private static readonly Lazy<(Simulation Sim, Dictionary<int, Fixed[]> Shares)> To1850 = new(() =>
    {
        var sim = new Simulation(Data, 7, "merchant");
        var shares = new Dictionary<int, Fixed[]>();
        for (int y = 1770; y < 1850; y++)
        {
            sim.RunTicks(Simulation.TicksPerYear);
            shares[y] = (Fixed[])sim.State.Technology.Share.Clone();
        }
        return (sim, shares);
    });

    [Fact]
    public void Data_LoadsMethodsForEveryWorksType()
    {
        var tech = Data.Technology;
        Assert.True(tech.Enabled);
        Assert.True(tech.Methods.Count >= 30);
        for (int t = 0; t < Data.BuildingTypes.Count; t++)
        {
            Assert.NotEmpty(tech.MethodsOf[t]);
            Assert.Equal(t, tech.Methods[tech.BaseOf[t]].BuildingType);
            Fixed sum = Fixed.Zero;
            foreach (int k in tech.MethodsOf[t]) sum += tech.Methods[k].InitialShare;
            Assert.True(Math.Abs((sum - Fixed.One).Raw) <= 1 << 16, $"{Data.BuildingTypes[t].Id} initial shares sum to {sum}");
        }
        // Every method that names the register points at a real history record.
        var history = File.ReadAllText(Path.Combine(TestData.RepoRoot(), "data", "history", "technologies.yaml"));
        foreach (var m in tech.Methods.Where(m => m.HistoryId != null))
            Assert.Contains("id: " + m.HistoryId, history);
    }

    [Fact]
    public void BaseMethod_HasTheTypesOwnFigures_WhenThe1770MixIsTheBase()
    {
        var d = Data;
        foreach (var id in new[] { "weaving_shed", "blast_furnace", "coal_pit", "farm", "hardware_workshop", "cutlery_workshop", "iron_mine" })
        {
            var bt = d.BuildingTypes[d.BuildingTypeIndex(id)];
            var m = d.Technology.Methods[d.Technology.BaseOf[bt.Index]];
            Assert.Equal(Fixed.One, d.Technology.LabourCostScale[bt.Index]);
            Assert.Equal(bt.BatchesPerMonth, m.BatchesPerLevel);
            Assert.Equal(bt.WagesPerMonthFarthings, m.WagesPerLevel);
            Assert.Equal(bt.BuildCostFarthings, m.BuildCostPerLevel);
            Assert.Equal(d.Recipes[bt.Recipe].ConversionCostFarthings, m.ConversionPerBatch);
        }
        // Spinning: the type's figures are the 1770 average, mostly hand-spun, so a water-frame mill's labour is cheaper (Arkwright's rents).
        int spin = d.BuildingTypeIndex("spinning_mill");
        Assert.True(d.Technology.LabourCostScale[spin] < Fixed.Half);
        Assert.True(d.Technology.Methods[M("water_frame")].WagesPerLevel < d.BuildingTypes[spin].WagesPerMonthFarthings);
    }

    [Fact]
    public void WithoutTechnologyFile_EveryTypeHasOneImplicitMethodWithItsOwnFigures()
    {
        var d = Data;
        var implicitTech = TechnologyData.Implicit(d);
        Assert.False(implicitTech.Enabled);
        Assert.Equal(d.BuildingTypes.Count, implicitTech.Methods.Count);
        foreach (var bt in d.BuildingTypes)
        {
            var m = implicitTech.Methods[implicitTech.BaseOf[bt.Index]];
            Assert.Equal((bt.BatchesPerMonth, bt.WagesPerMonthFarthings, bt.BuildCostFarthings, d.Recipes[bt.Recipe].ConversionCostFarthings),
                (m.BatchesPerLevel, m.WagesPerLevel, m.BuildCostPerLevel, m.ConversionPerBatch));
        }
    }

    [Fact]
    public void Resolve_RejectsBadData()
    {
        var d = Data;
        TechnologyFile File(params MethodFile[] ms) => new() { Types = { new TypeTechFile { BuildingType = "weaving_shed", Methods = ms.ToList() } } };
        var b = new MethodFile { Id = "b", Base = true, InitialShare = 1m };
        Assert.Throws<GameDataException>(() => TechnologyData.Resolve(File(new MethodFile { Id = "x", InitialShare = 1m }), d)); // no base
        Assert.Throws<GameDataException>(() => TechnologyData.Resolve(File(b, new MethodFile { Id = "x", Improves = { "nope" } }), d));
        Assert.Throws<GameDataException>(() => TechnologyData.Resolve(File(b, new MethodFile { Id = "x", LabourProductivity = 0 }), d));
        Assert.Throws<GameDataException>(() => TechnologyData.Resolve(File(b, new MethodFile { Id = "x", Kind = "magic" }), d));
        Assert.Throws<GameDataException>(() => TechnologyData.Resolve(File(b, new MethodFile { Id = "x", Recipe = "spin_yarn" }), d)); // other outputs
        Assert.Throws<GameDataException>(() => TechnologyData.Resolve(File(new MethodFile { Id = "b", Base = true, InitialShare = 0.5m }), d)); // shares ≠ 1
    }

    [Fact]
    public void Build_UsesTheCheapestAvailableMethod_AndRefusesUnavailableOrCottageMethods()
    {
        var sim = new Simulation(Data, 42, "merchant");
        sim.Enqueue(new BuildCommand(0, P, "birmingham", "blast_furnace", Method: "hot_blast_furnace")); // not until 1829
        sim.Enqueue(new BuildCommand(0, P, "manchester", "spinning_mill", Method: "spinning_jenny"));      // cottage only
        sim.Enqueue(new BuildCommand(0, P, "manchester", "spinning_mill", Method: "nope"));
        sim.Enqueue(new BuildCommand(0, P, "manchester", "spinning_mill"));
        sim.Step();
        var snap = sim.Snapshot();
        Assert.DoesNotContain(snap.Buildings, x => x.Firm == P && x.Type == "blast_furnace");
        Assert.Equal(3, snap.Events.Count(e => e.Firm == P && e.Message.StartsWith("Cannot do that")));
        var mill = Assert.Single(snap.Buildings, x => x.Firm == P && x.Type == "spinning_mill");
        Assert.Equal("water_frame", mill.Method);
        Assert.Equal("water_frame", sim.DefaultMethod("spinning_mill"));
        Assert.Equal(Data.Technology.Methods[M("water_frame")].BatchesPerLevel, mill.CapacityPerMonth);
    }

    [Fact]
    public void Retrofit_OnlyAlongTheLineage_ForRetrofitKinds_AndChargesTheShare()
    {
        var sim = new Simulation(Data, 7, "merchant");
        sim.RunTicks(Simulation.TicksPerYear * 22); // 1792: hand mules and steam mule mills exist
        sim.State.Firms[0].Cash += 9_600_000;        // an idle house has spent down to its reserve on living (ADR-013); fund the test
        // A spinning mill needs textile know-how (ADR-036); by 1792 an idle merchant family's may have lapsed.
        var fam = sim.State.Dynasty.Families[0];
        sim.State.Dynasty.People[fam.Head].KnowHow[Data.Dynasty!.IndustryIndex("textiles")] = Fixed.FromDecimal(0.7m);
        IRGuild.Sim.Dynasty.DynastySystem.Recompute(Data, sim.State);
        long t = sim.Tick;
        sim.Enqueue(new BuildCommand(t, P, "manchester", "spinning_mill", Method: "water_frame"));
        sim.Enqueue(new BuildCommand(t, P, "manchester", "weaving_shed", Method: "handloom_flying_shuttle"));
        sim.Step();
        var mill = sim.Snapshot().Buildings.Single(x => x.Firm == P && x.Type == "spinning_mill");
        var shed = sim.Snapshot().Buildings.Single(x => x.Firm == P && x.Type == "weaving_shed");
        Assert.Equal("water_frame", mill.Method);

        var opts = sim.RetrofitOptions(mill.Id).Select(o => o.Method).ToList();
        Assert.Equal(new[] { "spinning_mule_hand" }, opts);  // the mule fits a water-frame mill
        Assert.Empty(sim.RetrofitOptions(shed.Id));          // power looms need a new shed (and aren't out yet)
        // Through a rebuild (the steam mule mill) the self-actor can't reach a water-frame mill.
        Assert.False(Technology.IsRetrofitAncestor(Data, M("water_frame"), M("self_acting_mule")));
        Assert.True(Technology.IsRetrofitAncestor(Data, M("power_assisted_mule"), M("self_acting_mule")));
        Assert.True(Technology.IsRetrofitAncestor(Data, M("water_frame"), M("throstle_frame")));

        long cash = sim.Snapshot().Player!.Cash;
        var mule = Data.Technology.Methods[M("spinning_mule_hand")];
        sim.Execute(new RetrofitBuildingCommand(sim.Tick, P, mill.Id, mule.Id));
        sim.Execute(new RetrofitBuildingCommand(sim.Tick, P, mill.Id, "power_assisted_mule"));
        var snap = sim.Snapshot();
        Assert.Equal(mule.Id, snap.Buildings.Single(x => x.Id == mill.Id).Method);
        Assert.Equal(mule.BatchesPerLevel, snap.Buildings.Single(x => x.Id == mill.Id).CapacityPerMonth);
        Assert.Equal(cash - mule.RetrofitShare.MulRound(mule.BuildCostPerLevel), snap.Player!.Cash);
        Assert.Contains(snap.Events, e => e.Firm == P && e.Message.Contains("needs a new works"));
    }

    [Fact]
    public void ObsoleteMethods_CannotBeBuiltOnceTheTradeHasMovedOn()
    {
        var sim = To1850.Value.Sim.Clone();
        sim.RunTicks(Simulation.TicksPerYear * 10); // 1860: power looms carry the trade
        var hand = Data.Technology.Methods[M("handloom_flying_shuttle")];
        Assert.True(Technology.Obsolete(Data, sim.State, hand));
        Assert.True(sim.Snapshot().Technologies!.Single(x => x.Id == hand.Id).Obsolete);
        Assert.NotEqual(hand.Id, sim.DefaultMethod("weaving_shed"));
        sim.Execute(new BuildCommand(sim.Tick, P, "manchester", "weaving_shed", Method: hand.Id));
        Assert.DoesNotContain(sim.Snapshot().Buildings, x => x.Firm == P && x.Method == hand.Id);
        Assert.False(Technology.Obsolete(Data, sim.State, Data.Technology.Methods[M("lancashire_power_loom")]));
    }

    [Fact]
    public void Patent_ChargesALicencePerBatch_UntilItExpires()
    {
        var d = Data;
        var hot = d.Technology.Methods[M("hot_blast_furnace")];
        Assert.Equal(1842, hot.PatentUntilYear);
        var sim = To1850.Value.Sim;
        Assert.False(Technology.Patented(d, sim.State, hot));
        Assert.Equal(hot.ConversionPerBatch, Technology.ConversionPerBatch(d, sim.State, hot));
        var early = new Simulation(d, 1, "merchant");
        while (early.State.Year(d) < 1835) early.State.Tick += Simulation.TicksPerYear; // clock only: patents depend on the year
        Assert.True(Technology.Patented(d, early.State, hot));
        Assert.Equal(hot.ConversionPerBatch + 48, Technology.ConversionPerBatch(d, early.State, hot));
    }

    [Fact]
    public void Diffusion_SharesSumToOne_NewMethodsEnterInTheirYear_AndCheaperMethodsSpread()
    {
        var (_, shares) = To1850.Value;
        var tech = Data.Technology;
        foreach (var (year, s) in shares)
            for (int t = 0; t < tech.MethodsOf.Length; t++)
            {
                Fixed sum = Fixed.Zero;
                foreach (int k in tech.MethodsOf[t]) { Assert.True(s[k] >= Fixed.Zero); sum += s[k]; }
                Assert.Equal(Fixed.One, sum);
            }
        int hot = M("hot_blast_furnace"), loom = M("early_power_loom"), hand = M("hand_spinning_wheel");
        Assert.Equal(Fixed.Zero, shares[1828][hot]);
        Assert.True(shares[1829][hot] > Fixed.Zero && shares[1829][hot] < Fixed.FromDecimal(0.05m));
        Assert.True(shares[1849][hot] > Fixed.Half, "hot blast should carry most furnaces by 1850");
        Assert.True(shares[1830][loom] > shares[1815][loom]);
        Assert.Equal(Fixed.Zero, shares[1820][hand]); // hand spinning is gone
    }

    [Fact]
    public void Diffusion_RaisesBackgroundCapacity_AndCutsItsCost()
    {
        var (sim, _) = To1850.Value;
        var d = Data;
        int c = d.CityIndex("manchester"), abroad = d.CityIndex("canton"), spin = d.BuildingTypeIndex("spinning_mill");
        Assert.True(Technology.OutputFactor(d, sim.State, spin, c) > Fixed.FromInt(10));
        Assert.True(Technology.CostFactor(d, sim.State, spin, c) < Fixed.Half);
        Assert.Equal(Fixed.One, Technology.OutputFactor(d, sim.State, spin, abroad)); // overseas keeps its own technique
        Assert.Equal(Fixed.One, Technology.OutputFactor(d, new Simulation(d, 7, "merchant").State, spin, c));
    }

    [Fact]
    public void Snapshot_ListsMethods_AndTheRetrofitCommandRoundTrips()
    {
        var snap = To1850.Value.Sim.Snapshot();
        var techs = snap.Technologies!;
        Assert.Equal(Data.Technology.Methods.Count, techs.Count);
        var ring = techs.Single(x => x.Id == "ring_spinning_frame");
        Assert.False(ring.Available);
        Assert.Equal("retrofit", ring.Kind);
        Assert.Contains("self_acting_mule", ring.Improves);
        foreach (var g in techs.GroupBy(x => x.BuildingType)) Assert.InRange(g.Sum(x => x.SharePermille), 998, 1002);

        SimCommand c = new RetrofitBuildingCommand(5, P, 12, "throstle_frame");
        Assert.Equal(c, JsonSerializer.Deserialize<SimCommand>(JsonSerializer.Serialize(c)));
        SimCommand b = new BuildCommand(5, P, "manchester", "spinning_mill", "riverside-1", "water_frame");
        Assert.Equal(b, JsonSerializer.Deserialize<SimCommand>(JsonSerializer.Serialize(b)));
    }

    [Fact]
    public void Determinism_TwoRunsAndAClone_AgreeThroughDiffusion()
    {
        var a = new Simulation(Data, 11, "merchant");
        var b = new Simulation(Data, 11, "merchant");
        a.RunTicks(Simulation.TicksPerYear * 20);
        var fork = a.Clone();
        b.RunTicks(Simulation.TicksPerYear * 20);
        Assert.Equal(a.StateHash(), b.StateHash());
        a.RunTicks(Simulation.TicksPerYear * 5);
        fork.RunTicks(Simulation.TicksPerYear * 5);
        Assert.Equal(a.StateHash(), fork.StateHash());
    }
}
