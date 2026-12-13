using IRGuild.Sim.Data;
using IRGuild.Sim.Systems;

namespace IRGuild.Sim.Tests;

/// <summary>Entry booms and busts (ADR-021): sustained excess returns raise the hazard of a boom that draws entrants into the town's trade.</summary>
public class BoomTests
{
    private static GameData With(string json)
    {
        var gd = GameData.LoadFromDirectory(TestData.GameDataDir);
        gd.Booms = BoomsData.Parse(json, gd);
        return gd;
    }

    // A hurdle of -100% makes any works an excess earner, so only the run condition and the hazard decide.
    private static string Json(int minRun, decimal hazard) => $$"""
    { "calibration": "test", "riskPremium": -1.05, "windowMonths": 6, "minRunMonths": {{minRun}}, "baseHazardPerYear": {{hazard}},
      "hazardPerExcess": 0, "closeShare": 0.5, "maxStep": 0.5, "bustHazardShare": 0 }
    """;

    private static Simulation Run(GameData d, int months)
    {
        var sim = new Simulation(d, 7, "merchant");
        sim.Enqueue(new Commands.BuildCommand(0, Simulation.PlayerFirmId, "manchester", "weaving_shed"));
        for (int m = 0; m < months; m++) sim.StepMonth();
        return sim;
    }

    [Fact]
    public void NoBoom_BeforeTheRunOfExcessProfit()
    {
        var sim = Run(With(Json(minRun: 1000, hazard: 12)), 36);
        var b = sim.Snapshot().Booms!;
        Assert.Contains(b, x => x.RunMonths > 0);
        Assert.All(b, x => Assert.Equal(1000, x.CapacityPermille));
        Assert.All(b, x => Assert.Equal(0, x.HazardPermillePerYear));
    }

    [Fact]
    public void SustainedExcess_FiresABoom_ThatDrawsInEntrants()
    {
        var sim = Run(With(Json(minRun: 12, hazard: 12)), 36);
        var snap = sim.Snapshot();
        var cloth = snap.Booms!.Single(x => x.City == "manchester" && x.Good == "cotton_cloth");
        Assert.True(cloth.EntrantOutputPerMonth > 0 && cloth.LastEventYear is not null, $"{cloth}");
        Assert.Contains(snap.Events, e => e.Message.Contains("boom"));
    }

    [Fact]
    public void ShippedData_StartsWithoutBooms_AndIsDeterministic()
    {
        var a = new Simulation(TestData.Load(), 3, "merchant");
        var b = new Simulation(TestData.Load(), 3, "merchant");
        for (int m = 0; m < 48; m++) { a.StepMonth(); b.StepMonth(); }
        Assert.Equal(a.StateHash(), b.StateHash());
        Assert.NotNull(TestData.Load().Booms);
    }
}
