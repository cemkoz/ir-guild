using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.Press;

namespace IRGuild.Sim.Tests;

/// <summary>Historical headlines (ADR-036): the data, the date and event triggers, the conditions, the party slants.</summary>
public class HeadlinesTests
{
    /// <summary>Fresh data with both papers in print from 1770 and the given stories in place of headlines.json.</summary>
    private static GameData DataWith(string storiesJson) => DataWithFile("{\"calibration\":\"test\",\"stories\":[" + storiesJson + "]}");

    private static GameData DataWithFile(string headlinesJson)
    {
        var gd = GameData.LoadFromDirectory(TestData.GameDataDir);
        string press = File.ReadAllText(Path.Combine(TestData.GameDataDir, "newspapers.json"))
            .Replace("\"founded\": 1785", "\"founded\": 1770").Replace("\"founded\": 1821", "\"founded\": 1770");
        gd.Press = PressData.Parse(press, gd);
        gd.Press.ResolveTraits(gd.Dynasty);
        gd.Press.Headlines = HeadlinesData.Parse(headlinesJson, gd);
        return gd;
    }

    private const string Slanted = """
        {"id":"slanted","date":"1770-02-10","category":"war","headline":"Plain","body":"Plain body.",
         "whig":{"headline":"Whig headline","body":"Whig body."},"tory":{"headline":"Tory headline"}}
        """;

    private static List<PressItemSnapshot> History(Simulation sim, string paper) =>
        sim.Snapshot().Press!.Papers.Single(p => p.Id == paper).Issues.SelectMany(i => i.Items).Where(i => i.Kind.StartsWith("history_")).ToList();

    private static void Months(Simulation sim, int n) { for (int i = 0; i < n; i++) sim.StepMonth(); }

    [Fact]
    public void Data_HasABroadListInDateOrder_AndEveryConditionResolves()
    {
        var hd = TestData.Load().Press!.Headlines!;
        Assert.True(hd.Count >= 200, $"only {hd.Count} stories");
        var dated = hd.Stories.Where(s => s.Trigger is null).Select(s => s.Tick).ToList();
        Assert.Equal(dated.OrderBy(t => t), dated);
        Assert.True(hd.Stories.Count(s => s.Trigger is not null) >= 20);
        foreach (var c in HeadlinesData.Categories) Assert.Contains(hd.Stories, s => s.Def.Category == c);
        Assert.All(hd.Stories, s => Assert.True(s.Def.Headline.Length <= 80 && s.Def.Body.Length <= 600, s.Def.Id));
    }

    [Theory]
    [InlineData("""{"id":"x","date":"1800-01","on":"act:reform_act_1832","category":"war","headline":"h","body":"b"}""", "exactly one")]
    [InlineData("""{"id":"x","on":"act:no_such_act","category":"war","headline":"h","body":"b"}""", "no Act")]
    [InlineData("""{"id":"x","date":"1800-01","category":"gossip","headline":"h","body":"b"}""", "category")]
    [InlineData("""{"id":"x","date":"1800-13","category":"war","headline":"h","body":"b"}""", "bad date")]
    [InlineData("""{"id":"x","date":"1800-01","category":"war","headline":"h","body":"b","requires":["panic:1825"]}""", "condition kind")]
    [InlineData("""{"id":"x","on":"panic:1826","category":"war","headline":"h","body":"b"}""", "panic")]
    public void Parse_RejectsBadStories(string story, string why)
    {
        var ex = Assert.Throws<GameDataException>(() => HeadlinesData.Parse("{\"calibration\":\"t\",\"stories\":[" + story + "]}", TestData.Load()));
        Assert.Contains(why, ex.Message);
    }

    [Fact]
    public void DatedStory_PrintsOnceInEachPaper_InItsPartysSlant()
    {
        var sim = new Simulation(DataWith(Slanted), 5, "merchant");
        Months(sim, 1);
        Assert.Empty(History(sim, "the_times"));
        Months(sim, 2);
        var whig = Assert.Single(History(sim, "manchester_guardian"));
        var tory = Assert.Single(History(sim, "the_times"));
        Assert.Equal(("Whig headline", "Whig body."), (whig.Headline, whig.Body));
        Assert.Equal(("Tory headline", "Plain body."), (tory.Headline, tory.Body)); // body falls back to the plain text
        Assert.Equal("News", tory.Section);
        Assert.Equal("history_war", tory.Kind);
    }

    [Fact]
    public void Conditions_PrintWhenTheWorldMatches_DropForGoodWhenItDoesNot()
    {
        // pocket_boroughs is on at the start: "requires" holds, "excludes" fails.
        var sim = new Simulation(DataWith("""
            {"id":"kept","date":"1770-02-01","category":"politics","headline":"Kept","body":"b","requires":["lever:pocket_boroughs"]},
            {"id":"dropped","date":"1770-02-01","category":"politics","headline":"Dropped","body":"b","excludes":["lever:pocket_boroughs"]}
            """), 5, "merchant");
        Months(sim, 4);
        var items = History(sim, "the_times");
        Assert.Equal(new[] { "Kept" }, items.Select(i => i.Headline));
        Assert.Equal("Politics", items[0].Section);
        Assert.All(sim.State.Press.StoryDone, Assert.True);
    }

    [Fact]
    public void PanicStory_WaitsForItsPanic_ThenPrintsOnce()
    {
        var data = DataWith("""{"id":"run","on":"panic:1825","category":"economy","headline":"Run on the banks","body":"b"}""");
        var sim = new Simulation(data, 5, "merchant");
        Months(sim, 2);
        Assert.Empty(History(sim, "the_times"));
        int shock = data.Credit!.File.Panics.Shocks.FindIndex(k => k.Year == 1825);
        sim.State.Credit.PanicShock = shock;
        sim.State.Credit.PanicMonthsLeft = 3;
        Months(sim, 1);
        var item = Assert.Single(History(sim, "the_times"));
        Assert.Equal("Business", item.Section);
        sim.State.Credit.PanicMonthsLeft = 3;
        Months(sim, 1);
        Assert.Single(History(sim, "the_times"));
    }

    [Fact]
    public void StoriesBeforeTheStart_AreNeverPrinted()
    {
        var sim = new Simulation(DataWith("""{"id":"old","date":"1769-06-01","category":"arts","headline":"Old news","body":"b"}"""), 5, "merchant");
        Assert.True(sim.State.Press.StoryDone[0]);
        Months(sim, 2);
        Assert.Empty(History(sim, "the_times"));
    }

    [Fact]
    public void HandsOff_RealData_PrintsDatedHeadlinesInBothPapers_Deterministically()
    {
        var a = new Simulation(DataWithFile(File.ReadAllText(Path.Combine(TestData.GameDataDir, "headlines.json"))), 9, "merchant");
        var b = a.Clone();
        Months(a, 12 * 4);
        Months(b, 12 * 4);
        Assert.Equal(Hashing.StateHasher.Hash(a.State), Hashing.StateHasher.Hash(b.State));
        // The Boston tea party is dated January 1774.
        Months(a, 2);
        Assert.Contains(History(a, "the_times"), i => i.Kind == "history_empire");
        Assert.Contains(History(a, "manchester_guardian"), i => i.Headline == "Ministers Reap the Harvest of the Tea Duty");
    }
}
