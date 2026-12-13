using IRGuild.Sim.Commands;
using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.Systems;

namespace IRGuild.Sim.Tests;

/// <summary>Wage model (ADR-017): historical town index, then adaptive after the labour debates begin.</summary>
public class WageTests
{
    private const string P = Simulation.PlayerFirmId;

    private static GameData WithWages(string json)
    {
        var gd = GameData.LoadFromDirectory(TestData.GameDataDir);
        gd.Wages = WagesData.Parse(json, gd);
        return gd;
    }

    private const string Rising = """
    { "calibration": "test", "nationalIndex": [ { "year": 1770, "value": 1.0 }, { "year": 1780, "value": 1.2 } ],
      "towns": [ { "city": "manchester", "regionalFactor": 1.1, "index": [ { "year": 1770, "value": 1.0 }, { "year": 1790, "value": 2.0 } ] } ],
      "backgroundLabourShare": 0.5,
      "adaptive": { "calibration": "test", "triggerActs": ["factory_act_1833"], "triggerStage": "proposed",
        "policyShifts": [ { "act": "factory_act_1833", "shift": 0.2, "years": 2 } ] } }
    """;

    private static void ToYear(Simulation sim, int year)
    {
        while (sim.State.Year(sim.Data) < year || !GameClock.IsMonthStart(sim.Tick)) sim.StepMonth();
        sim.RunTicks(1); // the January step
    }

    [Fact]
    public void ShippedData_StartsOnTheHistoricalPath()
    {
        // Shipped wages.json is the sourced index (playtest/calibration/build_wages.py): towns start at their 1770 regional level.
        var sim = new Simulation(TestData.Load(), 42, "merchant");
        Assert.All(sim.Snapshot().Wages!.Towns, t => Assert.Equal(t.HistoricalPermille, t.LevelPermille));
        Assert.All(sim.Snapshot().Wages!.Towns, t => Assert.InRange(t.LevelPermille, 900, 1400));
    }

    [Fact]
    public void Phase1_FollowsTheTownIndex_WithRegionalFactor()
    {
        var sim = new Simulation(WithWages(Rising), 42, "merchant");
        ToYear(sim, 1780);
        var w = sim.Snapshot().Wages!;
        Assert.Null(w.AdaptiveFromYear);
        Assert.Equal(1650, w.Towns.Single(t => t.City == "manchester").LevelPermille); // 1.1 × 1.5
        Assert.Equal(1200, w.Towns.Single(t => t.City == "birmingham").LevelPermille); // national
    }

    [Fact]
    public void WorksPayTheTownWage()
    {
        var sim = new Simulation(WithWages(Rising), 42, "merchant");
        ToYear(sim, 1780);
        sim.State.Firms[0].Cash += 9_600_000; // an idle house has spent down to its reserve on living (ADR-013); fund the test
        sim.Execute(new BuildCommand(sim.Tick, P, "manchester", "weaving_shed"));
        var bt = sim.Data.BuildingTypes.Single(b => b.Id == "weaving_shed");
        Assert.Equal(Fixed.FromDecimal(1.65m).MulRound(bt.WagesPerMonthFarthings), WageSystem.Monthly(sim.Data, sim.State, sim.Data.CityIndex("manchester"), bt));
        sim.StepMonth();
        sim.StepMonth();
        // A whole month at the works: three-quarters of the town wage at least (weekly slices), more than the 1770 base.
        Assert.True(sim.Snapshot().Player!.Wages >= bt.WagesPerMonthFarthings * 165 / 100 - 4, $"wages {sim.Snapshot().Player!.Wages}");
    }

    [Fact]
    public void Phase2_TurnsAdaptive_WhenTheDebateBegins_AndActsShiftWages()
    {
        var sim = new Simulation(WithWages(Rising), 42, "merchant");
        var act = sim.State.Politics.Acts.Single(a => a.Id == "factory_act_1833");
        int mc = sim.Data.CityIndex("manchester");
        ToYear(sim, 1775);
        act.Stage = Politics.ActStage.Proposed;
        ToYear(sim, 1776);
        Assert.Equal(1776, sim.State.Wages.AdaptiveFromYear);
        Fixed before = sim.State.Wages.Level[mc];
        act.Stage = Politics.ActStage.Passed;
        act.PassedYear = 1776;
        ToYear(sim, 1777);
        // g_hist (1.35/1.3 − 1) plus half the Act's 20% shift.
        Fixed expect = before * (Fixed.One + (Fixed.FromDecimal(1.35m) / Fixed.FromDecimal(1.3m) - Fixed.One) + Fixed.FromDecimal(0.1m));
        Assert.InRange(sim.State.Wages.Level[mc].Raw, expect.Raw - 1000, expect.Raw + 1000);
        Assert.NotNull(sim.Snapshot().Wages!.AdaptiveFromYear);
    }

    [Fact]
    public void Phase2b_TighterLocalLabourMarket_RaisesWages_Bounded()
    {
        var json = Rising.Replace("\"policyShifts\": [", "\"labourMarket\": { \"calibration\": \"t\", \"elasticity\": 0.5, \"maxDeviation\": 0.03 }, \"policyShifts\": [");
        var sim = new Simulation(WithWages(json), 42, "merchant");
        var act = sim.State.Politics.Acts.Single(a => a.Id == "factory_act_1833");
        int lv = sim.Data.CityIndex("liverpool");
        ToYear(sim, 1775);
        act.Stage = Politics.ActStage.Proposed;
        ToYear(sim, 1776);
        Assert.True(sim.State.Wages.ReferenceDemand[lv] > 0 || WageSystem.LabourDemand(sim.Data, sim.State, lv) == 0);
        Fixed before = sim.State.Wages.Level[lv];
        long ref0 = sim.State.Wages.ReferenceDemand[lv];
        // Double the works in Liverpool: demand per head rises sharply; the premium over the path is positive and at most the 3% bound.
        foreach (var t in new[] { "weaving_shed", "weaving_shed", "hardware_workshop" })
            sim.Execute(new BuildCommand(sim.Tick, P, "liverpool", t));
        ToYear(sim, 1777);
        Fixed g = WagesData.Interpolate(new() { new() { Year = 1770, Value = 1.0m }, new() { Year = 1780, Value = 1.2m } }, 1777)
                  / WagesData.Interpolate(new() { new() { Year = 1770, Value = 1.0m }, new() { Year = 1780, Value = 1.2m } }, 1776) - Fixed.One;
        Fixed growth = sim.State.Wages.Level[lv] / sim.State.Wages.Path[lv] - Fixed.One;
        if (ref0 > 0) Assert.InRange(growth.Raw, Fixed.FromDecimal(0.001m).Raw, Fixed.FromDecimal(0.0301m).Raw);
        else Assert.True(sim.State.Wages.ReferenceDemand[lv] > 0, "the town's reference is set once it has works");
    }

    [Fact]
    public void Wages_AreDeterministic_AndCloned()
    {
        var a = new Simulation(WithWages(Rising), 9, "merchant");
        var b = new Simulation(WithWages(Rising), 9, "merchant");
        a.RunTicks(GameClock.DaysPerYear * 12);
        b.RunTicks(GameClock.DaysPerYear * 12);
        Assert.Equal(a.StateHash(), b.StateHash());
        Assert.Equal(a.StateHash(), a.Clone().StateHash());
    }
}
