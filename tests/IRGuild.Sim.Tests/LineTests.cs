using IRGuild.Sim.Data;
using IRGuild.Sim.Hashing;
using IRGuild.Sim.Lines;

namespace IRGuild.Sim.Tests;

/// <summary>Canals and railways as projects: private Act, subscribed capital, dividends (ADR-022).</summary>
public class LineTests
{
    private const string Project = "test_canal";

    /// <summary>Fresh data with one canal project on the Birmingham-London 1790 canal era (no background promotion).</summary>
    private static GameData DataWith(decimal actAlpha, int promoteYear = 3000, decimal slope = 1m)
    {
        var d = GameData.LoadFromDirectory(TestData.GameDataDir);
        d.Lines = LinesData.Resolve(new LinesFile
        {
            Calibration = "placeholder-phase0", HazardSlopePerYear = slope, UtilisationWeight = 0m, TollShareOfCarriage = 0.5m, ActAlpha = actAlpha,
            Projects =
            {
                new LineProjectFile
                {
                    Id = Project, Name = "Test Canal", Kind = "canal", CapitalFarthings = 1000 * 960, BuildMonths = 12,
                    AvailableYear = 1770, PromoteYear = promoteYear, ActFeeFarthings = 100 * 960, Calibration = "placeholder-phase0",
                    Links = { new LineLinkFile { From = "birmingham", To = "london", FromYear = 1790 } },
                },
            },
        }, d);
        return d;
    }

    private static int Link(GameData d, string a, string b)
    {
        int x = d.CityIndex(a), y = d.CityIndex(b);
        return d.Links.First(l => (l.CityA == x && l.CityB == y) || (l.CityA == y && l.CityB == x)).Index;
    }

    private static string Mode(GameData d, Simulation sim, int link) => d.Links[link].Eras[sim.State.LinkEra[link]].Mode;

    [Fact]
    public void Data_ResolvesProjectsAndGates()
    {
        var d = TestData.Load();
        var lines = d.Lines!;
        Assert.Equal(9, lines.Projects.Length);
        int bl = Link(d, "birmingham", "london");
        int lb = lines.ProjectIndex("london_birmingham_railway"), gj = lines.ProjectIndex("grand_junction_canal");
        var eras = d.Links[bl].Eras;
        Assert.Equal(gj, lines.EraProject[bl][Array.FindIndex(eras, e => e.FromYear == 1805)]);
        Assert.Equal(lb, lines.EraProject[bl][Array.FindIndex(eras, e => e.FromYear == 1838)]);
        // Widened rail eras wait for the railway that brought the mode; they belong to no project of their own.
        int e1868 = Array.FindIndex(eras, e => e.FromYear == 1868);
        Assert.Equal(-1, lines.EraProject[bl][e1868]);
        Assert.Equal(lb, lines.EraGate[bl][e1868]);
        Assert.Equal(-1, lines.EraGate[Link(d, "liverpool", "manchester")][0]);
        Assert.Equal(1838, lines.Projects[lb].HistoricalYear);
    }

    [Fact]
    public void HandsOff_AnUnderwayCanalOpensOnItsDate_AndRailWaitsForItsLine()
    {
        var d = TestData.Load();
        var sim = new Simulation(d, 1, "merchant");
        int bliv = Link(d, "birmingham", "liverpool"), lm = Link(d, "liverpool", "manchester");
        int tm = d.Lines!.ProjectIndex("trent_mersey_canal");
        Assert.Equal(LineStage.Building, sim.State.Lines.Stage[tm]);
        while (sim.State.Year(d) < 1776) sim.StepMonth();
        Assert.Equal("road", Mode(d, sim, bliv));
        while (sim.State.Year(d) < 1777) sim.StepMonth();
        Assert.Equal(LineStage.Open, sim.State.Lines.Stage[tm]);
        Assert.Equal(1777, sim.State.Lines.OpenedYear[tm]);
        Assert.Equal("canal", Mode(d, sim, bliv));
        Assert.Equal("river_canal", Mode(d, sim, lm)); // no railway before its Act
    }

    [Fact]
    public void Promote_Pass_Subscribe_OpensEarly_AndPaysDividends()
    {
        var d = DataWith(actAlpha: 15m);
        var sim = new Simulation(d, 3, "merchant");
        var s = sim.State;
        int p = d.Lines!.ProjectIndex(Project), bl = Link(d, "birmingham", "london");
        int me = s.Firms.First(f => f.Id == Simulation.PlayerFirmId).Index;
        sim.Enqueue(new PromoteLineCommand(0, Simulation.PlayerFirmId, Project));
        sim.Enqueue(new SubscribeLineCommand(1, Simulation.PlayerFirmId, Project, 500 * 960));
        sim.StepMonth();
        Assert.Equal(LineStage.Bill, s.Lines.Stage[p]);
        Assert.Equal(500 * 960, s.Lines.Subscribed[p][me]);
        Assert.Contains(s.Politics.Acts, a => a.Line == p && a.Id == s.Lines.ActId[p]);

        while (s.Lines.Stage[p] == LineStage.Bill && s.Year(d) < 1772) sim.StepMonth();
        Assert.Equal(LineStage.Building, s.Lines.Stage[p]);
        Assert.Equal("road", Mode(d, sim, bl));
        while (s.Lines.Stage[p] != LineStage.Open && s.Year(d) < 1774) sim.StepMonth();
        Assert.Equal(LineStage.Open, s.Lines.Stage[p]);
        Assert.True(s.Year(d) < 1790);
        Assert.Equal("canal", Mode(d, sim, bl)); // hastened: open well before its historical date

        for (int m = 0; m < 3; m++) sim.StepMonth();
        long rev = s.Lines.RevenueLastMonth[p];
        Assert.True(rev > 0);
        Assert.InRange(s.Lines.IncomeLastMonth[me], rev / 2 - 1, rev / 2 + 1); // half the capital, half the net revenue
    }

    [Fact]
    public void ABlockedBill_Lapses_AndSubscriptionsAreReturned()
    {
        var d = DataWith(actAlpha: -15m);
        var sim = new Simulation(d, 3, "merchant");
        var s = sim.State;
        int p = d.Lines!.ProjectIndex(Project);
        int me = s.Firms.First(f => f.Id == Simulation.PlayerFirmId).Index;
        sim.Enqueue(new PromoteLineCommand(0, Simulation.PlayerFirmId, Project));
        sim.Enqueue(new SubscribeLineCommand(1, Simulation.PlayerFirmId, Project, 200 * 960));
        sim.StepMonth();
        Assert.Equal(LineStage.Bill, s.Lines.Stage[p]);
        while (s.Lines.Stage[p] == LineStage.Bill && s.Year(d) < 1770 + d.Politics.PrivateMaxSessions + 2) sim.StepMonth();
        Assert.Equal(LineStage.Unpromoted, s.Lines.Stage[p]);
        Assert.Equal(0, s.Lines.Subscribed[p][me]);
        Assert.Contains(s.Politics.Acts, a => a.Line == p && a.Stage == Politics.ActStage.Lapsed);

        // The refund itself.
        s.Lines.Subscribed[p][me] = 777;
        long cash = s.Firms[me].Cash;
        LineSystem.Lapsed(d, s, p);
        Assert.Equal(cash + 777, s.Firms[me].Cash);
    }

    [Fact]
    public void OutsideInvestors_PromoteWhenTheTimeComes()
    {
        var d = DataWith(actAlpha: 15m, promoteYear: 1771, slope: 20m);
        var sim = new Simulation(d, 4, "merchant");
        var s = sim.State;
        int p = d.Lines!.ProjectIndex(Project);
        Assert.Equal(LineStage.Unpromoted, s.Lines.Stage[p]);
        while (s.Year(d) < 1772 || s.Month < 1) sim.StepMonth(); // 1772: logit 20, hazard ≈ 1
        Assert.NotEqual(LineStage.Unpromoted, s.Lines.Stage[p]);
        Assert.Equal(-1, s.Lines.Promoter[p]);
    }

    [Fact]
    public void LineState_IsHashed_AndCommandsAreDeterministic()
    {
        var d = DataWith(actAlpha: 15m);
        Simulation Run()
        {
            var sim = new Simulation(d, 9, "merchant");
            sim.Enqueue(new PromoteLineCommand(0, Simulation.PlayerFirmId, Project));
            sim.Enqueue(new SubscribeLineCommand(1, Simulation.PlayerFirmId, Project, 300 * 960));
            for (int m = 0; m < 30; m++) sim.StepMonth();
            return sim;
        }
        var a = Run(); var b = Run();
        string h = a.StateHash();
        Assert.Equal(h, b.StateHash());
        int p = d.Lines!.ProjectIndex(Project);
        b.State.Lines.Subscribed[p][0] += 1;
        Assert.NotEqual(h, b.StateHash());
        Assert.NotNull(a.Snapshot().Lines);
        Assert.Equal("open", a.Snapshot().Lines!.Single().Stage);
    }

    [Fact]
    public void AiHouses_SubscribeSpareCash_WithinTheirCaps()
    {
        var d = TestData.Load();
        var sim = new Simulation(d, 1, "merchant");
        var s = sim.State;
        // Houses put spare cash into works first (an idle house diversifies), so subscriptions come with the canal mania's later years.
        while (s.Year(d) < 1810) sim.StepMonth();
        long total = 0;
        foreach (var f in s.Firms.Where(f => f.IsAi))
        {
            foreach (var p in d.Lines!.Projects)
            {
                long sub = s.Lines.Subscribed[p.Index][f.Index];
                total += sub;
                Assert.True(sub <= p.CapitalFarthings / 5, $"{f.Id} holds over a fifth of {p.Id}");
            }
        }
        Assert.True(total > 0, "no house put money into a line by 1810");
        // Before any canal is open and earning, no house can judge a line: none subscribes to the Trent and Mersey.
        int tm = d.Lines!.ProjectIndex("trent_mersey_canal");
        Assert.All(s.Firms.Where(f => f.IsAi), f => Assert.Equal(0, s.Lines.Subscribed[tm][f.Index]));
    }
}
