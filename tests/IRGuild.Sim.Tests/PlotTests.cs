using IRGuild.Sim.Commands;

namespace IRGuild.Sim.Tests;

public class PlotTests
{
    private const string P = Simulation.PlayerFirmId;
    private static Simulation NewSim(string start = "merchant") => new(TestData.Load(), 42, start);

    [Fact]
    public void Cities_ExposePlots_WithStableIds()
    {
        var mcr = NewSim().Snapshot().Cities.Single(c => c.Id == "manchester");
        Assert.NotEmpty(mcr.Plots);
        Assert.Equal(mcr.Plots.Count, mcr.Plots.Select(p => p.Id).Distinct().Count());
        Assert.All(mcr.Plots, p => Assert.StartsWith(p.Kind + "-", p.Id));
        Assert.Contains(mcr.Plots, p => p.Id == "riverside-1");
    }

    [Fact]
    public void Build_OnNamedPlot_OccupiesIt()
    {
        var sim = NewSim();
        sim.Enqueue(new BuildCommand(0, P, "manchester", "spinning_mill", "riverside-3"));
        sim.Step();
        var snap = sim.Snapshot();
        var mill = snap.Buildings.Single(b => b.Firm == P && b.Type == "spinning_mill");
        Assert.Equal("riverside-3", mill.Plot);
        Assert.Equal(mill.Id, snap.Cities.Single(c => c.Id == "manchester").Plots.Single(p => p.Id == "riverside-3").Building);
    }

    [Fact]
    public void Build_RejectsTakenPlot_WrongKind_AndUnknownPlot()
    {
        var sim = NewSim();
        sim.Enqueue(new BuildCommand(0, P, "manchester", "spinning_mill", "riverside-1"));
        sim.Step();
        long cash = sim.Snapshot().Player!.Cash;
        int before = sim.Snapshot().Buildings.Count(b => b.Firm == P);
        long t = sim.State.Tick;
        sim.Enqueue(new BuildCommand(t, P, "manchester", "weaving_shed", "riverside-1")); // taken
        sim.Enqueue(new BuildCommand(t, P, "manchester", "spinning_mill", "town-1"));     // mills need water
        sim.Enqueue(new BuildCommand(t, P, "manchester", "spinning_mill", "moon-1"));     // no such plot
        sim.Step();
        var snap = sim.Snapshot();
        Assert.Equal(before, snap.Buildings.Count(b => b.Firm == P));
        Assert.True(snap.Player!.Cash > cash - 500 * Money.FarthingsPerPound); // nothing was charged for the rejected builds
        Assert.Contains(snap.Events, e => e.Message.Contains("already taken"));
        Assert.Contains(snap.Events, e => e.Message.Contains("riverside plot"));
        Assert.Contains(snap.Events, e => e.Message.Contains("no plot 'moon-1'"));
    }

    [Fact]
    public void Build_WithoutPlot_TakesFirstFree_AndFailsWhenFull()
    {
        var sim = NewSim();
        var mcr = sim.Snapshot().Cities.Single(c => c.Id == "manchester");
        int riverside = mcr.Plots.Count(p => p.Kind == "riverside" && p.Building is null);
        sim.State.Firms.Single(f => f.Id == P).Cash = 1_000_000 * Money.FarthingsPerPound;
        for (int i = 0; i < riverside + 1; i++) sim.Enqueue(new BuildCommand(0, P, "manchester", "spinning_mill"));
        sim.Step();
        var snap = sim.Snapshot();
        var mills = snap.Buildings.Where(b => b.City == "manchester" && b.Type == "spinning_mill" && b.Firm == P).ToList();
        Assert.Equal(riverside, mills.Count);
        Assert.Equal(mills.Count, mills.Select(m => m.Plot).Distinct().Count());
        Assert.Contains(snap.Events, e => e.Message.Contains("no free riverside plot"));
    }

    [Fact]
    public void Demolish_FreesThePlot()
    {
        var sim = NewSim();
        sim.Enqueue(new BuildCommand(0, P, "manchester", "spinning_mill", "riverside-2"));
        sim.Step();
        long id = sim.Snapshot().Buildings.Single(b => b.Firm == P).Id;
        sim.Enqueue(new DemolishBuildingCommand(sim.State.Tick, P, id));
        sim.Step();
        Assert.Null(sim.Snapshot().Cities.Single(c => c.Id == "manchester").Plots.Single(p => p.Id == "riverside-2").Building);
    }

    [Fact]
    public void NoTwoBuildings_ShareAPlot_InALongRun()
    {
        var sim = NewSim("gentry");
        sim.RunTicks(30L * Simulation.TicksPerYear);
        var snap = sim.Snapshot();
        Assert.Equal(snap.Buildings.Count, snap.Buildings.Select(b => (b.City, b.Plot)).Distinct().Count());
    }

    [Fact]
    public void AiRivals_LeaveRoom_ForThePlayer()
    {
        var sim = NewSim();
        sim.RunTicks(40L * Simulation.TicksPerYear);
        var snap = sim.Snapshot();
        double reserve = (double)sim.Data.Scenario.AiPlotReserveShare.ToDecimal();
        Assert.True(reserve > 0);
        foreach (var c in snap.Cities)
            foreach (var kind in c.Plots.Select(p => p.Kind).Distinct())
            {
                var plots = c.Plots.Where(p => p.Kind == kind).ToList();
                int free = plots.Count(p => p.Building is null);
                // AI takes a plot only if the reserve share of that kind stays free afterwards.
                Assert.True(free >= reserve * plots.Count, $"{c.Id}/{kind}: {free} of {plots.Count} free, below the AI reserve");
            }
    }
}
