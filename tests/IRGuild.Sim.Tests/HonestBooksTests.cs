using IRGuild.Sim.Commands;

namespace IRGuild.Sim.Tests;

/// <summary>Honest works books (economy.worksProfitOnSales) and background trades' demand (cities.json industrialDemandPerMonth).</summary>
public class HonestBooksTests
{
    private const string P = Simulation.PlayerFirmId;

    private static (Simulation sim, long buildingId) AlkaliAt(string city)
    {
        var sim = new Simulation(TestData.Load(), 42, "merchant");
        sim.State.Firms[0].Cash += 4_800_000;
        sim.Execute(new BuildCommand(0, P, city, "alkali_works"));
        return (sim, sim.Snapshot().Buildings.Single(b => b.Firm == P).Id);
    }

    [Fact]
    public void AWorks_ThatCannotSell_ShowsALoss_NotThePostedValueOfItsOutput()
    {
        // Sheffield takes a few tons of soda a month; one alkali works makes ~17. Most of it waits on offer unsold.
        var (sim, id) = AlkaliAt("sheffield");
        for (int m = 0; m < 3; m++) sim.StepMonth();
        var b = sim.Snapshot().Buildings.Single(x => x.Id == id);
        Assert.True(b.BatchesLastMonth > 0);
        Assert.True(b.ProfitLastMonth < 0, $"profit {b.ProfitLastMonth}");
        Assert.True(sim.EstimateBuilding("sheffield", "alkali_works").monthlyProfit < 0);
    }

    [Fact]
    public void SoapAndGlassWorks_BuySoda()
    {
        var data = TestData.Load();
        int soda = data.GoodIndex("soda");
        // Goods wave 1: soap and glass works buy soda, so the interim town demand (PR 209) is gone.
        Assert.All(data.Cities, c => Assert.Equal(0L, c.IndustrialDemand[soda]));
        Assert.Contains(data.Recipes, r => r.Id == "boil_soap" && r.Inputs.Any(i => i.Good == soda));
        Assert.Contains(data.Recipes, r => r.Id == "blow_glass" && r.Inputs.Any(i => i.Good == soda));
        // Where the trades buy, the build estimate counts the town's whole offtake, so it beats Sheffield's.
        var sim = new Simulation(data, 42, "merchant");
        for (int m = 0; m < 2; m++) sim.StepMonth();
        Assert.True(sim.EstimateBuilding("manchester", "alkali_works").monthlyProfit > sim.EstimateBuilding("sheffield", "alkali_works").monthlyProfit);
    }
}
