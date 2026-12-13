using IRGuild.Sim.Data;
using IRGuild.Sim.Systems;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Tests;

/// <summary>Mineral deposits under pithead plots (ADR-022).</summary>
public class DepositTests
{
    private static GameData WithDeposits(string json)
    {
        var gd = GameData.LoadFromDirectory(TestData.GameDataDir);
        gd.Deposits = DepositsData.Parse(json, gd);
        return gd;
    }

    private static Firm Rich(Simulation sim)
    {
        var f = sim.State.Firms[0];
        f.Cash = 100_000_000;
        return f;
    }

    private static PlotSnapshot Plot(Simulation sim, string city, string plot) =>
        sim.Snapshot().Cities.Single(c => c.Id == city).Plots.Single(p => p.Id == plot);

    private static Building? Build(Simulation sim, string city, string type, string plot, out string? error)
    {
        int c = sim.Data.CityIndex(city);
        return FirmActions.Build(sim.Data, sim.State, Rich(sim), c, sim.Data.BuildingTypeIndex(type), out error,
            plot: FirmActions.PlotIndex(sim.Data, sim.State, c, plot));
    }

    [Fact]
    public void ShippedData_PlacesCoalAndIronstoneSeparately()
    {
        var sim = new Simulation(TestData.Load(), 42, "merchant");
        Assert.Equal("coal", Plot(sim, "birmingham", "pithead-1").Deposit!.Mineral);
        Assert.Equal("iron_ore", Plot(sim, "birmingham", "pithead-2").Deposit!.Mineral);
        Assert.Null(Plot(sim, "london", "pithead-1").Deposit);
        var cleveland = Plot(sim, "newcastle", "pithead-6").Deposit!;
        Assert.False(cleveland.Proven);
        Assert.Equal("", cleveland.Mineral); // unproven ground tells nothing of what lies beneath
        Assert.All(sim.Snapshot().Cities.SelectMany(c => c.Plots).Where(p => p.Deposit is { Proven: true }),
            p => Assert.Equal(p.Deposit!.Reserves, p.Deposit.Remaining));
    }

    [Fact]
    public void OnlyTheMatchingMineGoesOnADeposit()
    {
        var sim = new Simulation(TestData.Load(), 42, "merchant");
        Assert.Null(Build(sim, "birmingham", "iron_mine", "pithead-1", out var e1));
        Assert.Contains("coal", e1);
        Assert.Null(Build(sim, "birmingham", "blast_furnace", "pithead-2", out var e2));
        Assert.Contains("only a mine", e2);
        Assert.NotNull(Build(sim, "birmingham", "iron_mine", "pithead-2", out _));
        Assert.NotNull(Build(sim, "birmingham", "coal_pit", "pithead-1", out _));
        // London's pithead ground has no seam: no pit, but a furnace may stand there.
        Assert.Null(Build(sim, "london", "coal_pit", "pithead-1", out var e3));
        Assert.Contains("proven coal deposit", e3);
        Assert.NotNull(Build(sim, "london", "blast_furnace", "pithead-1", out _));
    }

    [Fact]
    public void AutoPlot_PicksTheMatchingDeposit()
    {
        var sim = new Simulation(TestData.Load(), 42, "merchant");
        int c = sim.Data.CityIndex("birmingham");
        var bt = sim.Data.BuildingTypes[sim.Data.BuildingTypeIndex("iron_mine")];
        Assert.Equal("pithead-2", FirmActions.PlotId(sim.Data, sim.State, c, FirmActions.FreePlot(sim.Data, sim.State, c, bt)));
        Assert.Equal("pithead-2", FirmActions.PlotId(sim.Data, sim.State, c, FirmActions.AiPlot(sim.Data, sim.State, c, bt)));
    }

    private const string Tiny = """
    { "calibration": "test", "sizeLevelYears": { "tiny": 0.05, "big": 400 }, "depthCostMax": 0.5,
      "deposits": [
        { "city": "birmingham", "plot": "pithead-1", "mineral": "coal", "name": "Test seam", "size": "tiny", "source": "test" },
        { "city": "birmingham", "plot": "pithead-2", "mineral": "iron_ore", "name": "Late ironstone", "size": "big", "discoveredYear": 1772, "source": "test" } ] }
    """;

    [Fact]
    public void MinesDrawDownTheirDeposit_ThenStop()
    {
        var sim = new Simulation(WithDeposits(Tiny), 42, "merchant");
        var b = Build(sim, "birmingham", "coal_pit", "pithead-1", out var err);
        Assert.NotNull(b);
        var d = Deposits.At(sim.State, b!.City, b.Plot)!;
        Assert.Equal(72, d.Reserves); // 0.05 level-years × 12 batches × 10 coal × 12 months
        for (int m = 0; m < 3; m++) sim.StepMonth();
        Assert.Equal(0, d.Remaining);
        sim.StepMonth();
        Assert.Equal(0, b.BatchesThisMonth);
        Assert.Contains(sim.State.Events, e => e.Message.Contains("worked out"));
        Assert.True(Deposits.CostFactor(sim.Data, sim.State, b.City, b.Plot) > IRGuild.Sim.Numerics.Fixed.One);
    }

    [Fact]
    public void DepositsAreProvenInTheirYear()
    {
        var sim = new Simulation(WithDeposits(Tiny), 42, "merchant");
        Assert.Null(Build(sim, "birmingham", "iron_mine", "pithead-2", out var e));
        Assert.Contains("proven", e);
        while (sim.State.Year(sim.Data) < 1772) sim.StepMonth();
        sim.StepMonth();
        Assert.True(Plot(sim, "birmingham", "pithead-2").Deposit!.Proven);
        Assert.NotNull(Build(sim, "birmingham", "iron_mine", "pithead-2", out _));
    }

    [Fact]
    public void Rejects_DepositOnANonPitheadPlot()
    {
        var gd = GameData.LoadFromDirectory(TestData.GameDataDir);
        Assert.Throws<GameDataException>(() => DepositsData.Parse("""
            { "calibration": "t", "sizeLevelYears": { "s": 1 }, "depthCostMax": 0,
              "deposits": [ { "city": "birmingham", "plot": "town-1", "mineral": "coal", "name": "x", "size": "s", "source": "t" } ] }
            """, gd));
    }

    [Fact]
    public void FieldDepth_FavoursLessSensitiveMethods()
    {
        var gd = WithDeposits("""
            { "calibration": "t", "sizeLevelYears": { "s": 1 }, "depthCostMax": 0.5,
              "methodDepthSensitivity": { "shallow_shaft_horse_gin": 3, "steam_pumped_and_wound_colliery": 1 },
              "fields": [ { "mineral": "coal", "shallowReserves": 1000, "calibration": "t" } ],
              "deposits": [] }
            """);
        var sim = new Simulation(gd, 42, "merchant");
        int pit = gd.BuildingTypeIndex("coal_pit");
        int gin = gd.Technology.MethodIndex("shallow_shaft_horse_gin"), steam = gd.Technology.MethodIndex("steam_pumped_and_wound_colliery");
        sim.StepMonth(); // a month of British output is far more than 1,000 t: the shallow field is worked out
        Assert.Equal(IRGuild.Sim.Numerics.Fixed.One, Deposits.FieldDepth(gd, sim.State, gd.GoodIndex("coal")));
        Assert.Equal(IRGuild.Sim.Numerics.Fixed.FromDecimal(2.5m), Deposits.MethodCostFactor(gd, sim.State, pit, gin));
        Assert.Equal(IRGuild.Sim.Numerics.Fixed.FromDecimal(1.5m), Deposits.MethodCostFactor(gd, sim.State, pit, steam));
        Assert.Equal(IRGuild.Sim.Numerics.Fixed.One, Deposits.MethodCostFactor(gd, sim.State, gd.BuildingTypeIndex("spinning_mill"), 0));
    }
}
