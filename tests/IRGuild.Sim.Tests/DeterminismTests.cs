using IRGuild.Sim.Commands;

namespace IRGuild.Sim.Tests;

/// <summary>The Phase 0 gate: an economy ticks 100 years headless, and the same seed gives the same state.</summary>
public class DeterminismTests
{
    private const int Years = 100;

    private static string RunHash(ulong seed, int years = Years, Action<Simulation>? setup = null)
    {
        var sim = new Simulation(TestData.Load(), seed);
        setup?.Invoke(sim);
        sim.RunTicks(years * Simulation.TicksPerYear);
        return sim.StateHash();
    }

    [Fact]
    public void SameSeed_HundredYears_IdenticalHash()
    {
        Assert.Equal(RunHash(42), RunHash(42));
    }

    [Fact]
    public void SameSeed_IdenticalHash_AtEveryYear()
    {
        var a = new Simulation(TestData.Load(), 1234);
        var b = new Simulation(TestData.Load(), 1234);
        for (int y = 0; y < Years; y++)
        {
            a.RunTicks(Simulation.TicksPerYear);
            b.RunTicks(Simulation.TicksPerYear);
            Assert.Equal(a.StateHash(), b.StateHash());
        }
    }

    [Fact]
    public void DifferentSeeds_Diverge()
    {
        Assert.NotEqual(RunHash(1, 5), RunHash(2, 5));
    }

    [Fact]
    public void StepwiseAndBatchedRuns_Agree()
    {
        var a = new Simulation(TestData.Load(), 9);
        for (int i = 0; i < 240; i++) a.Step();
        var b = new Simulation(TestData.Load(), 9);
        b.RunTicks(240);
        Assert.Equal(a.StateHash(), b.StateHash());
    }

    [Fact]
    public void Snapshots_DoNotMutateState()
    {
        var a = new Simulation(TestData.Load(), 5);
        var b = new Simulation(TestData.Load(), 5);
        for (int i = 0; i < 120; i++)
        {
            a.Step();
            _ = a.Snapshot();
            b.Step();
        }
        Assert.Equal(a.StateHash(), b.StateHash());
    }

    [Fact]
    public void Commands_AreDeterministic_AndChangeTheOutcome()
    {
        void Setup(Simulation s) => s.Enqueue(new AdjustStockCommand(Tick: 24, City: "manchester", Good: "raw_cotton", Delta: 50_000));
        string withCmd1 = RunHash(42, 10, Setup);
        string withCmd2 = RunHash(42, 10, Setup);
        Assert.Equal(withCmd1, withCmd2);
        Assert.NotEqual(RunHash(42, 10), withCmd1);
    }

    [Fact]
    public void Commands_RoundTripThroughJson()
    {
        SimCommand cmd = new AdjustStockCommand(12, "london", "grain", -100);
        string json = System.Text.Json.JsonSerializer.Serialize(cmd);
        Assert.Contains("\"type\":\"adjust_stock\"", json);
        var back = System.Text.Json.JsonSerializer.Deserialize<SimCommand>(json);
        Assert.Equal(cmd, back);
    }

    [Fact]
    public void PastCommands_AreRejected()
    {
        var sim = new Simulation(TestData.Load(), 1);
        sim.RunTicks(5);
        Assert.Throws<InvalidOperationException>(() => sim.Enqueue(new AdjustStockCommand(2, "london", "grain", 1)));
    }
}
