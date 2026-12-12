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

public class ExecuteTests
{
    [Fact]
    public void Execute_BetweenTicks_EqualsEnqueue()
    {
        var a = new Simulation(TestData.Load(), 8, "merchant");
        var b = new Simulation(TestData.Load(), 8, "merchant");
        a.RunTicks(5); b.RunTicks(5);
        var cmds = new Commands.SimCommand[]
        {
            new Commands.BuildCommand(5, Simulation.PlayerFirmId, "manchester", "weaving_shed"),
            new Commands.BuyCommand(5, Simulation.PlayerFirmId, "london", "grain", 300),
        };
        foreach (var c in cmds) a.Execute(c);
        foreach (var c in cmds) b.Enqueue(c);
        a.RunTicks(30); b.RunTicks(30);
        Assert.Equal(a.StateHash(), b.StateHash());
        Assert.Equal(2, a.CommandLog.Count);
    }

    [Fact]
    public void CommandLog_ReplaysTheGame()
    {
        var a = new Simulation(TestData.Load(), 8, "gentry");
        a.RunTicks(3);
        a.Execute(new Commands.CreateRouteCommand(3, Simulation.PlayerFirmId, "birmingham", "london", "coal", 50, false, true));
        a.RunTicks(10);
        var replay = new Simulation(TestData.Load(), 8, "gentry");
        foreach (var c in a.CommandLog) replay.Enqueue(c);
        replay.RunTicks(13);
        Assert.Equal(a.StateHash(), replay.StateHash());
    }
}
