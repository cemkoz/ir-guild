using IRGuild.Playtest.Agents;
using IRGuild.Playtest.Core;
using IRGuild.Playtest.Policies;
using IRGuild.Playtest.Runner;
using IRGuild.Sim;
using IRGuild.Sim.Data;

namespace IRGuild.Playtest.Tests;

public class HarnessTests
{
    private static readonly GameData Data = GameData.LoadFromDirectory(FindData());

    private static string FindData()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
        {
            var c = Path.Combine(d.FullName, "data", "game");
            if (Directory.Exists(c)) return c;
        }
        throw new DirectoryNotFoundException("data/game");
    }

    [Fact]
    public void Same_seed_and_lineup_give_identical_worlds()
    {
        var lineup = new[] { "balanced:utility", "trader:utility", "balanced:random" };
        var a = GameRunner.Run(Data, 7, 5, lineup, "test");
        var b = GameRunner.Run(Data, 7, 5, lineup, "test");
        Assert.Equal(a.FinalHash, b.FinalHash);
        Assert.Equal(a.Seats.Select(s => s.FinalNetWorth), b.Seats.Select(s => s.FinalNetWorth));
    }

    [Fact]
    public void Rollouts_do_not_touch_the_live_world()
    {
        var sim = new Simulation(Data, 3, "merchant");
        for (int m = 0; m < 6; m++) sim.StepMonth();
        string before = sim.StateHash();
        var x = new BotContext(sim, Simulation.PlayerFirmId);
        var plans = new CandidateGenerator().Generate(x, Persona.Balanced.KindSet);
        var policy = new RolloutPolicy { K = 3, Horizon = 6 };
        policy.Choose(x, plans, Persona.Balanced, new AgentMemory());
        Assert.True(policy.Rollouts >= 2);
        Assert.Equal(before, sim.StateHash());
    }

    [Fact]
    public void Generated_plans_are_legal_commands()
    {
        var sim = new Simulation(Data, 11, "merchant");
        for (int m = 0; m < 12; m++) sim.StepMonth();
        var x = new BotContext(sim, Simulation.PlayerFirmId);
        var plans = new CandidateGenerator().Generate(x, Persona.Greedy.KindSet);
        Assert.Contains(plans, p => p.Kind == PlanKind.Build);
        Assert.Contains(plans, p => p.Kind == PlanKind.Chain);
        foreach (var p in plans.Where(p => p.Kind != PlanKind.Hold))
        {
            var fork = sim.Clone();
            foreach (var c in p.Commands) fork.Enqueue(c);
            fork.StepMonth();
            var rejected = fork.Snapshot().Events.Where(e => e.Tick >= sim.Tick && e.Firm == Simulation.PlayerFirmId
                && e.Message.StartsWith("Cannot do that", StringComparison.Ordinal)
                && !e.Message.Contains("cash", StringComparison.OrdinalIgnoreCase)).ToList();
            Assert.True(rejected.Count == 0, $"{p.Label}: {string.Join("; ", rejected.Select(e => e.Message))}");
        }
    }

    [Fact]
    public void Split_order_pump_no_longer_pays()
    {
        // Regression probe for the trapezoid-pricing money pump (fixed in the sim by exact-integral pricing).
        var r = GameRunner.Run(Data, 1, 3, new[] { "exploit_split_pump" }, "test");
        Assert.True(r.Seats[0].FinalNetWorth <= r.Seats[0].StartNetWorth,
            $"pump grew net worth {r.Seats[0].StartNetWorth} -> {r.Seats[0].FinalNetWorth}");
    }

    [Fact]
    public void Utility_bots_issue_no_rejected_commands()
    {
        // Solo: with several seats, two bots can race for the same plot in one tick (a legitimate rejection).
        foreach (var agent in new[] { "balanced:utility", "trader:utility", "integrator:utility" })
        {
            var r = GameRunner.Run(Data, 5, 10, new[] { agent }, "test");
            Assert.True(r.Seats[0].Rejections == 0, $"{agent}: {r.Seats[0].Rejections} rejected commands");
        }
    }

    [Fact]
    public void External_policy_round_trips_over_stdio()
    {
        string root = Path.GetFullPath(Path.Combine(FindData(), "..", ".."));
        string stub = Path.Combine(root, "playtest", "policies", "ranker_stub.py");
        if (!File.Exists(stub) || !OnPath("python3")) return; // optional dependency
        var r = GameRunner.Run(Data, 2, 2, new[] { $"balanced:external=python3 {stub}" }, "test");
        Assert.False(r.Seats[0].Bankrupt);
        Assert.Equal(0, r.Seats[0].Rejections);
    }

    private static bool OnPath(string exe) =>
        (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator).Any(p => File.Exists(Path.Combine(p, exe)));
}
