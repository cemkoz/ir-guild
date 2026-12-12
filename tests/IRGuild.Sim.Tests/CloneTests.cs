using IRGuild.Sim.Commands;

namespace IRGuild.Sim.Tests;

public class CloneTests
{
    [Fact]
    public void Clone_HasSameHash_AndSameFuture()
    {
        var sim = new Simulation(TestData.Load(), 11, "merchant");
        sim.Enqueue(new BuildCommand(0, Simulation.PlayerFirmId, "manchester", "weaving_shed"));
        sim.RunTicks(37);
        var fork = sim.Clone();
        Assert.Equal(sim.StateHash(), fork.StateHash());
        sim.RunTicks(120);
        fork.RunTicks(120);
        Assert.Equal(sim.StateHash(), fork.StateHash());
    }

    [Fact]
    public void Clone_IsIndependent()
    {
        var sim = new Simulation(TestData.Load(), 11, "merchant");
        sim.RunTicks(12);
        var fork = sim.Clone();
        fork.Enqueue(new BuyCommand(12, Simulation.PlayerFirmId, "london", "grain", 1000));
        fork.Step();
        sim.Step();
        Assert.NotEqual(sim.StateHash(), fork.StateHash());
        Assert.DoesNotContain(sim.Snapshot().Player!.Inventory, i => i.Good == "grain");
    }

    [Fact]
    public void Clone_CopiesPendingCommands()
    {
        var sim = new Simulation(TestData.Load(), 5, "merchant");
        sim.Enqueue(new BuildCommand(3, Simulation.PlayerFirmId, "sheffield", "cutlery_workshop"));
        var fork = sim.Clone();
        sim.RunTicks(6);
        fork.RunTicks(6);
        Assert.Equal(sim.StateHash(), fork.StateHash());
        Assert.Single(fork.Snapshot().Buildings, b => b.Firm == Simulation.PlayerFirmId);
    }
}
