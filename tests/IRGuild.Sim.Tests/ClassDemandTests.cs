using System.Text.Json.Nodes;
using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.Systems;

namespace IRGuild.Sim.Tests;

/// <summary>Class-income household demand (ADR-034).</summary>
public class ClassDemandTests
{
    private static string CopyData(Action<JsonObject>? editClasses = null, bool dropClasses = false)
    {
        string dir = Path.Combine(Path.GetTempPath(), "irg-classes-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        foreach (var f in Directory.GetFiles(TestData.GameDataDir, "*.json")) File.Copy(f, Path.Combine(dir, Path.GetFileName(f)));
        string cp = Path.Combine(dir, "classes.json");
        if (dropClasses) File.Delete(cp);
        else if (editClasses != null)
        {
            var root = JsonNode.Parse(File.ReadAllText(cp))!.AsObject();
            editClasses(root);
            File.WriteAllText(cp, root.ToJsonString());
        }
        return dir;
    }

    private static JsonObject Rate(string cls, decimal per1000, decimal eta) =>
        new() { ["class"] = cls, ["per1000PerMonth"] = per1000, ["incomeElasticity"] = eta };

    [Fact]
    public void WithNoGoodListed_TheEconomyIsExactlyAsBefore()
    {
        var with = new Simulation(GameData.LoadFromDirectory(CopyData(root => root["demand"] = new JsonArray())), 11, "merchant");
        var without = new Simulation(GameData.LoadFromDirectory(CopyData(dropClasses: true)), 11, "merchant");
        Assert.NotNull(with.Data.Classes);
        Assert.Null(without.Data.Classes);
        for (int m = 0; m < 24; m++) { with.StepMonth(); without.StepMonth(); }
        Assert.Equal(without.StateHash(), with.StateHash());
    }

    [Fact]
    public void Per1000_IsTheShareWeightedSumOfClassRates_ScaledByIncomeToTheEta()
    {
        string dir = CopyData(root => root["demand"] = new JsonArray(new JsonObject
        {
            ["good"] = "cutlery", ["calibration"] = "test",
            ["classes"] = new JsonArray(Rate("labouring", 1m, 0m), Rate("middling", 10m, 1m), Rate("upper", 40m, 2m)),
        }));
        var d = GameData.LoadFromDirectory(dir);
        var sim = new Simulation(d, 1, "merchant");
        var s = sim.State;
        int london = d.CityIndex("london"), cutlery = d.GoodIndex("cutlery");
        Assert.True(ClassDemand.UsesClasses(d, cutlery));
        // 1770: incomes all 1, London shares 0.62/0.32/0.06.
        Fixed expect1770 = Fixed.FromDecimal(0.62m * 1 + 0.32m * 10 + 0.06m * 40);
        AssertNear(expect1770, ClassDemand.Per1000(d, s, london, cutlery));

        // 1871: middling income 2.0 (η 1 → ×2), upper 1.9 (η 2 → ×3.61); labouring η 0 ignores wages.
        s.Tick = (long)(1871 - d.Economy.StartYear) * GameClock.DaysPerYear;
        Fixed shLab = d.Classes!.Share(london, 0, 1871), shMid = d.Classes.Share(london, 1, 1871), shUp = d.Classes.Share(london, 2, 1871);
        Fixed expect1871 = shLab * Fixed.One + shMid * Fixed.FromInt(10) * Fixed.FromInt(2) + shUp * Fixed.FromInt(40) * Fixed.FromDecimal(3.61m);
        AssertNear(expect1871, ClassDemand.Per1000(d, s, london, cutlery));
        Assert.True(ClassDemand.Per1000(d, s, london, cutlery) > expect1770);
    }

    [Fact]
    public void LabouringDemand_FollowsTheTownsWageLevel()
    {
        string dir = CopyData(root => root["demand"] = new JsonArray(new JsonObject
        {
            ["good"] = "cutlery", ["calibration"] = "test", ["classes"] = new JsonArray(Rate("labouring", 10m, 1m)),
        }));
        var d = GameData.LoadFromDirectory(dir);
        var sim = new Simulation(d, 1, "merchant");
        var s = sim.State;
        int c = d.CityIndex("manchester"), g = d.GoodIndex("cutlery");
        Fixed before = ClassDemand.Per1000(d, s, c, g);
        s.Wages.Level[c] = s.Wages.Level[c] * Fixed.FromDecimal(1.5m);
        AssertNear(before * Fixed.FromDecimal(1.5m), ClassDemand.Per1000(d, s, c, g));
    }

    [Fact]
    public void AListedGood_DrivesHouseholdConsumption()
    {
        string dir = CopyData(root => root["demand"] = new JsonArray(new JsonObject
        {
            ["good"] = "cutlery", ["calibration"] = "test", ["classes"] = new JsonArray(Rate("upper", 0m, 0m)),
        }));
        var d = GameData.LoadFromDirectory(dir);
        var sim = new Simulation(d, 1, "merchant");
        int london = d.CityIndex("london"), g = d.GoodIndex("cutlery");
        Assert.False(ClassDemand.HasHouseholdDemand(d, g));
        long stock = sim.State.Stock[sim.State.Ix(london, g)];
        EconomySystems.Households(d, sim.State, 0);
        Assert.Equal(stock, sim.State.Stock[sim.State.Ix(london, g)]); // a zero class rate means nobody buys it
    }

    [Theory]
    [InlineData("shares-sum")]
    [InlineData("unknown-class")]
    [InlineData("no-default")]
    public void BadClassData_IsRejected(string kind)
    {
        string dir = CopyData(root =>
        {
            switch (kind)
            {
                case "shares-sum": root["shares"]![0]!["points"]![0]!["values"] = new JsonArray(0.5m, 0.2m, 0.1m); break;
                case "unknown-class":
                    root["demand"] = new JsonArray(new JsonObject { ["good"] = "coal", ["calibration"] = "t", ["classes"] = new JsonArray(Rate("clergy", 1m, 0m)) });
                    break;
                case "no-default": root["shares"]![0]!["city"] = "liverpool"; break;
            }
        });
        Assert.Throws<GameDataException>(() => GameData.LoadFromDirectory(dir));
    }

    private static void AssertNear(Fixed expected, Fixed actual)
    {
        Fixed diff = expected - actual; if (diff < Fixed.Zero) diff = Fixed.Zero - diff;
        Assert.True(diff <= Fixed.FromDecimal(0.02m) * Fixed.Max(Fixed.One, expected), $"expected {expected}, got {actual}");
    }
}
