using IRGuild.Sim.Commands;
using IRGuild.Sim.Systems;

namespace IRGuild.Sim.Tests;

/// <summary>Civic institutions (ADR-028): services, the urban penalty on works, founding, upkeep, naming and look.</summary>
public class CivicInstitutionTests
{
    private const string P = Simulation.PlayerFirmId;
    private const long Pound = 960;
    private static Simulation NewSim(ulong seed = 42) => new(TestData.Load(), seed, "merchant");
    private static CivicSnapshot Civic(Simulation sim, string id) => sim.Snapshot().Cities.Single(c => c.Id == id).Growth!.Civic!;
    private static void Months(Simulation sim, int n) { for (int i = 0; i < n; i++) sim.StepMonth(); }

    [Fact]
    public void Background_HistoricalInstitutions_ExistFromTheStart_AndLaterOnesWaitForTheTownToGrow()
    {
        var sim = NewSim();
        var mcr = Civic(sim, "manchester");
        Assert.Contains(mcr.Institutions, i => i.Name == "Manchester Infirmary" && i.Patron is null);
        Assert.DoesNotContain(mcr.Institutions, i => i.Name == "Owens College");
        Assert.Equal(4, mcr.Sites);
        Assert.Equal(0, mcr.SitesUsed); // public institutions take no civic site

        int c = sim.Data.CityIndex("manchester");
        sim.State.Population[c] = 450_000; // past its 1851 census
        Months(sim, 2);
        Assert.Contains(Civic(sim, "manchester").Institutions, i => i.Name == "Owens College");
        Assert.True(Civic(sim, "manchester").Sites > 4); // growth plots opened bring civic sites
    }

    [Fact]
    public void Coverage_IsServedOverPopulation_AndHealthScalesTheWorksTerm()
    {
        var sim = NewSim();
        Months(sim, 1);
        var civ = Civic(sim, "manchester");
        var health = civ.Services.Single(x => x.Id == "health");
        long pop = sim.State.Population[sim.Data.CityIndex("manchester")];
        Assert.InRange(health.CoveragePermille, Math.Min(1000, 1000 * health.Served / pop) - 30, Math.Min(1000, 1000 * health.Served / pop + 30));
        Assert.InRange(civ.HealthFactorPermille, 600 + 550 * health.CoveragePermille / 1000 - 2, 600 + 550 * health.CoveragePermille / 1000 + 2);
        Assert.Equal(civ.HealthFactorPermille, health.EffectPermille);
        Assert.Equal(600, health.EffectMinPermille);
        Assert.Equal(1150, health.EffectMaxPermille);
    }

    [Fact]
    public void Found_PaysCapitalWithOrnament_TakesASite_NamesItAfterTheHouse_AndRaisesHealth()
    {
        var sim = NewSim();
        var f = sim.State.Firms[0];
        f.Cash += 40_000 * Pound;
        Months(sim, 1);
        long before = Civic(sim, "sheffield").Services.Single(x => x.Id == "health").CoveragePermille;
        long cash = f.Cash;
        sim.Execute(new FoundInstitutionCommand(sim.Tick, P, "sheffield", "infirmary", Ornament: "columned"));
        Assert.Equal(cash - 23_000 * Pound, f.Cash); // £20,000 + 15% for one ornament step
        var civ = Civic(sim, "sheffield");
        var mine = Assert.Single(civ.Institutions, i => i.Patron == P);
        Assert.Equal($"The {f.Name} Infirmary", mine.Name);
        Assert.Equal("columned", mine.Ornament);
        Assert.Equal(1, civ.SitesUsed);
        Months(sim, 1);
        Assert.True(Civic(sim, "sheffield").Services.Single(x => x.Id == "health").CoveragePermille > before + 500);
    }

    [Fact]
    public void Found_IsRefused_BeforeItsYear_ForUnfashionableLooks_LongNames_AndWhenSitesAreFull()
    {
        var sim = NewSim();
        sim.State.Firms[0].Cash += 1_000_000 * Pound;
        sim.Execute(new FoundInstitutionCommand(sim.Tick, P, "newcastle", "waterworks"));          // from 1810
        sim.Execute(new FoundInstitutionCommand(sim.Tick, P, "newcastle", "infirmary", Material: "terracotta")); // from 1860
        sim.Execute(new FoundInstitutionCommand(sim.Tick, P, "newcastle", "infirmary", Name: new string('x', 41)));
        Assert.Empty(Civic(sim, "newcastle").Institutions.Where(i => i.Patron == P));
        for (int k = 0; k < 5; k++) sim.Execute(new FoundInstitutionCommand(sim.Tick, P, "newcastle", "improvement_commission", Name: $"Commission {k}"));
        Assert.Equal(4, Civic(sim, "newcastle").Institutions.Count(i => i.Patron == P));
        Assert.Contains(sim.State.Events, e => e.Message.Contains("no civic site free"));
        Assert.Equal("no civic site free", Civic(sim, "newcastle").Found.Single(o => o.Type == "infirmary").Locked);
    }

    [Fact]
    public void Upkeep_ComesFromTheEndowmentFirst_ThenThePatron_AndUnfundedQualityDecays()
    {
        var sim = NewSim();
        var f = sim.State.Firms[0];
        f.Cash += 30_000 * Pound;
        sim.Execute(new FoundInstitutionCommand(sim.Tick, P, "liverpool", "infirmary", Name: "Mercy"));
        var id = Civic(sim, "liverpool").Institutions.Single(i => i.Name == "Mercy").Id;
        sim.Execute(new EndowInstitutionCommand(sim.Tick, P, id, 250 * Pound)); // two months of £1,500 a year
        Months(sim, 2);
        var inst = sim.State.Towns.Institutions.Single(i => i.Id == id);
        Assert.Equal(0, inst.Endowment);
        Assert.True(inst.Funded);

        sim.Execute(new SetPatronageCommand(sim.Tick, P, id, false));
        Months(sim, 12);
        Assert.False(inst.Funded);
        Assert.InRange(inst.Quality.MulRound(1000), 940, 960); // 5% a year

        sim.Execute(new SetPatronageCommand(sim.Tick, P, id, true));
        long cash = f.Cash;
        Months(sim, 1);
        Assert.True(inst.Funded);
        Assert.True(inst.Quality.MulRound(1000) > 950);
    }

    [Fact]
    public void OnlyThePatron_RenamesOrRestyles_AndRestylingWaitsADecade()
    {
        var sim = NewSim();
        sim.State.Firms[0].Cash += 30_000 * Pound;
        sim.Execute(new FoundInstitutionCommand(sim.Tick, P, "birmingham", "infirmary", Name: "Old Name", Style: "palladian", Material: "brick"));
        var inst = sim.State.Towns.Institutions.Single(i => i.Name == "Old Name");
        sim.Execute(new RenameInstitutionCommand(sim.Tick, P, inst.Id, "The Queen's Infirmary"));
        Assert.Equal("The Queen's Infirmary", inst.Name);
        var bg = sim.State.Towns.Institutions.First(i => i.Patron < 0);
        string bgName = bg.Name;
        sim.Execute(new RenameInstitutionCommand(sim.Tick, P, bg.Id, "Mine Now"));
        Assert.Equal(bgName, bg.Name);

        sim.Execute(new RestyleInstitutionCommand(sim.Tick, P, inst.Id, Material: "stone"));
        Assert.Equal(0, inst.Material); // too soon
        inst.Restyled -= 10;
        long cash = sim.State.Firms[0].Cash;
        sim.Execute(new RestyleInstitutionCommand(sim.Tick, P, inst.Id, Material: "stone"));
        Assert.Equal("stone", Civic(sim, "birmingham").Institutions.Single(i => i.Id == inst.Id).Material);
        Assert.Equal(cash - 2_000 * Pound, sim.State.Firms[0].Cash);
    }

    [Fact]
    public void Health_IsAComplementToWorks_TheSameWorksDrawMorePeopleWhereTheTownIsHealthy()
    {
        var sick = NewSim();
        var well = NewSim();
        foreach (var sim in new[] { sick, well })
        {
            sim.State.Firms[0].Cash += 400_000 * Pound;
            foreach (var plot in new[] { "riverside-1", "riverside-2", "riverside-4", "riverside-5" })
                sim.Execute(new BuildCommand(sim.Tick, P, "newcastle", "weaving_shed", plot));
        }
        int c = sick.Data.CityIndex("newcastle");
        sick.State.Population[c] = well.State.Population[c] = 60_000; // one infirmary no longer covers the town
        for (int k = 0; k < 4; k++) well.Execute(new FoundInstitutionCommand(well.Tick, P, "newcastle", "infirmary", Name: $"Infirmary {k}"));
        Months(sick, 1); Months(well, 1);
        var a = sick.Snapshot().Cities.Single(c => c.Id == "newcastle").Growth!;
        var b = well.Snapshot().Cities.Single(c => c.Id == "newcastle").Growth!;
        Assert.True(b.Civic!.HealthFactorPermille >= 1140);
        Assert.True(b.WorksPeople > a.WorksPeople * 13 / 10, $"{b.WorksPeople} vs {a.WorksPeople}");
    }

    [Fact]
    public void Founding_GivesStatusByPrestige()
    {
        var sim = NewSim();
        if (sim.Data.Dynasty is null) return;
        sim.State.Firms[0].Cash += 30_000 * Pound;
        var fam = sim.State.Dynasty.OfFirm(0)!;
        var before = fam.Status;
        sim.Execute(new FoundInstitutionCommand(sim.Tick, P, "london", "infirmary"));
        var inst = sim.State.Towns.Institutions.Single(i => i.Patron == 0);
        Assert.True(inst.FoundingStatus > Numerics.Fixed.Zero);
        Assert.True(fam.Status >= before + inst.FoundingStatus - Numerics.Fixed.Ratio(1, 100));
    }

    [Fact]
    public void Institutions_AreClonedAndHashed()
    {
        var sim = NewSim();
        sim.State.Firms[0].Cash += 30_000 * Pound;
        sim.Execute(new FoundInstitutionCommand(sim.Tick, P, "london", "infirmary", Name: "A"));
        var copy = sim.State.Clone();
        Assert.Equal(Hashing.StateHasher.Hash(sim.State), Hashing.StateHasher.Hash(copy));
        copy.Towns.Institutions.Single(i => i.Name == "A").Name = "B";
        Assert.NotEqual(Hashing.StateHasher.Hash(sim.State), Hashing.StateHasher.Hash(copy));
    }

    [Fact]
    public void Commands_RoundTripAsJson()
    {
        SimCommand cmd = new FoundInstitutionCommand(5, P, "london", "museum", "The Gallery", "italianate", "stone", "domed");
        var json = System.Text.Json.JsonSerializer.Serialize(cmd);
        Assert.Contains("found_institution", json);
        Assert.Equal(cmd, System.Text.Json.JsonSerializer.Deserialize<SimCommand>(json));
    }

    [Fact]
    public void MechanicsInstitute_CutsLocalWages_ByLearningCoverage()
    {
        var sim = NewSim();
        int c = sim.Data.CityIndex("sheffield");
        Assert.Equal(Numerics.Fixed.One, InstitutionSystem.WageFactor(sim.Data, sim.State, c));
        sim.State.Firms[0].Cash += 40_000 * Pound;
        sim.State.Population[c] = 10_000; // one institute covers the town
        Months(sim, 1);
        var year = sim.State.Year(sim.Data);
        // Not before 1823: found it by hand on a later state.
        sim.State.Towns.Institutions.Add(new Institution { Id = 999, City = c, Type = sim.Data.Civic!.MechanicsType, Patron = 0, Founded = year, Capital = 1 });
        Months(sim, 1);
        Assert.InRange(InstitutionSystem.WageFactor(sim.Data, sim.State, c).MulRound(1000), 969, 972);
        Assert.InRange(Civic(sim, "sheffield").WageFactorPermille, 969, 972);
        Assert.InRange(InstitutionSystem.RetrofitFactor(sim.Data, sim.State, c).MulRound(1000), 1000, 1000); // no university
        sim.State.Towns.Institutions.Add(new Institution { Id = 1000, City = c, Type = sim.Data.Civic.UniversityType, Patron = 0, Founded = year, Capital = 1 });
        Assert.True(InstitutionSystem.RetrofitFactor(sim.Data, sim.State, c).MulRound(1000) <= 760);
        sim.State.Towns.Institutions.Last().Quality = Numerics.Fixed.FromDecimal(0.4m); // run down: no effect
        Assert.Equal(1000, InstitutionSystem.RetrofitFactor(sim.Data, sim.State, c).MulRound(1000));
    }

    [Fact]
    public void LitAndPhil_Patron_AdoptsNewMethodsAYearEarly()
    {
        var sim = NewSim();
        int year = sim.State.Year(sim.Data);
        sim.State.Towns.Institutions.Add(new Institution { Id = 999, City = sim.Data.CityIndex("london"), Type = sim.Data.Civic!.LitAndPhilType, Patron = 0, Founded = year, Capital = 1 });
        Assert.Equal(1, InstitutionSystem.EarlyAccessYears(sim.Data, sim.State, 0));
        Assert.Equal(0, InstitutionSystem.EarlyAccessYears(sim.Data, sim.State, 1));
        if (!sim.Data.Technology.Enabled) return;
        var next = sim.Data.Technology.Methods.FirstOrDefault(m => m.FromYear == year + 1 + Dynasty.StatusQuery.EarlyAccessYears(sim.Data, sim.State, 0));
        if (next is null) return;
        Assert.True(Tech.Technology.Available(sim.Data, sim.State, next, 0));
        sim.State.Towns.Institutions.RemoveAt(sim.State.Towns.Institutions.Count - 1);
        Assert.False(Tech.Technology.Available(sim.Data, sim.State, next, 0));
    }

    [Fact]
    public void RichAiHouses_FoundWhatTheirHomeTownLacksMost_AtMostOnceInFifteenYears()
    {
        var sim = new Simulation(TestData.Load(), 42, withPlayer: false);
        var ai = sim.State.Firms.First(f => f.IsAi && sim.Data.Towns!.OfCity[f.HomeCity] != null);
        ai.Cash = 5_000_000 * Pound;
        Months(sim, 13);
        var founded = sim.State.Towns.Institutions.Where(i => i.Patron == ai.Index).ToList();
        var one = Assert.Single(founded);
        Assert.Equal(ai.HomeCity, one.City);
        ai.Cash = 5_000_000 * Pound;
        Months(sim, 12);
        Assert.Single(sim.State.Towns.Institutions.Where(i => i.Patron == ai.Index));
    }
}
