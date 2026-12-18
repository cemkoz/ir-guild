using IRGuild.Sim.Hashing;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.Press;

namespace IRGuild.Sim.Tests;

/// <summary>Newspapers (ADR-030): circulation, duties, the weekly issue, paid pieces and their effects, ownership, determinism.</summary>
public class PressTests
{
    private const string P = Simulation.PlayerFirmId;
    private const long Pound = 960;

    /// <summary>One run to January 1822 (both papers in print), cloned by each test.</summary>
    private static readonly Lazy<Simulation> At1822 = new(() =>
    {
        var sim = new Simulation(TestData.Load(), 7, "merchant");
        while (sim.Snapshot().Year < 1822) sim.StepMonth();
        return sim;
    });

    private static Simulation Sim1822() => At1822.Value.Clone();
    private static void Weeks(Simulation sim, int n) { for (int i = 0; i < n * GameClock.DaysPerWeek; i++) sim.Step(); }
    private static PaperSnapshot Paper(Simulation sim, string id) => sim.Snapshot().Press!.Papers.Single(p => p.Id == id);
    private static string Rival(Simulation sim) => sim.State.Firms.First(f => f.IsAi && !f.Bankrupt).Id;

    [Fact]
    public void Data_LoadsTwoPapers_OneWhigOneTory()
    {
        var pd = TestData.Load().Press!;
        Assert.Equal(2, pd.PaperCount);
        Assert.True(pd.Lean[pd.PaperIndex("manchester_guardian")] < Fixed.Zero);
        Assert.True(pd.Lean[pd.PaperIndex("the_times")] > Fixed.Zero);
    }

    [Fact]
    public void BeforeFounding_NoIssues_AfterFounding_WeeklyIssuesAndCirculation()
    {
        var sim = new Simulation(TestData.Load(), 3, "merchant");
        sim.StepMonth();
        Assert.Empty(Paper(sim, "manchester_guardian").Issues);
        Assert.Equal(0, Paper(sim, "manchester_guardian").Circulation);
        Assert.NotEmpty(Paper(sim, "the_times").Issues); // in print from 1770, ahistorically (Cem 2026-12-14)
        Assert.True(Paper(sim, "the_times").Circulation > 0);
        var s = Sim1822();
        Weeks(s, 6);
        var times = Paper(s, "the_times");
        var guardian = Paper(s, "manchester_guardian");
        Assert.True(times.Active && guardian.Active);
        Assert.InRange(times.Circulation, 2_000, 30_000);
        Assert.InRange(guardian.Circulation, 500, 20_000);
        Assert.True(times.Issues.Count >= 5);
        Assert.Equal(times.Issues.Count, times.Issues.Select(i => i.Number).Distinct().Count());
    }

    [Fact]
    public void Stamp_FollowsTheScheduleWhileTheLeverIsOn_AndRepealActsTurnItOff()
    {
        var s = Sim1822();
        var data = s.Data;
        var pd = data.Press!;
        Assert.True(s.State.Politics.LeverOn[pd.HighStampLever]);
        Assert.Equal(16, s.Snapshot().Press!.StampFarthings); // 4d from 1815
        s.State.Politics.LeverOn[pd.HighStampLever] = false;
        Assert.Equal(4, s.Snapshot().Press!.StampFarthings); // 1d
        s.State.Politics.LeverOn[pd.StampLever] = false;
        Assert.Equal(0, s.Snapshot().Press!.StampFarthings);
        Assert.Equal(168, s.Snapshot().Press!.AdvertDutyFarthings); // 3s 6d
        Assert.Contains(data.Politics.Acts, a => a.Id == "stamp_duty_repeal" && a.Effects.LeversOff.Contains(pd.StampLever));
    }

    [Fact]
    public void Attack_IsPrintedVerbatim_LowersStanding_AndRepeatsHurtLess()
    {
        var s = Sim1822();
        var baseline = Sim1822(); // same world without the attacks: other status flows cancel out
        string rival = Rival(s);
        int t = s.State.Firms.First(f => f.Id == rival).Index;
        foreach (var x in new[] { s, baseline }) x.State.Firms[0].Cash += 50_000 * Pound;
        string text = "Sir, — Mr. Ångström's mills are a disgrace; ½ the hands go unpaid! 🙂\u0007";
        s.Execute(new PrintAttackCommand(s.Tick, P, "the_times", rival, "cruelty", 3, "A Disgrace", text));
        Weeks(s, 1); Weeks(baseline, 1);
        Fixed hit1 = Dynasty.StatusQuery.StatusStock(baseline.State, t) - Dynasty.StatusQuery.StatusStock(s.State, t);
        var item = s.Snapshot().Press!.Papers.Single(p => p.Id == "the_times").Issues.SelectMany(i => i.Items).Single(i => i.Kind == "attack");
        Assert.Equal("Sir, — Mr. Ångström's mills are a disgrace; ½ the hands go unpaid! 🙂", item.Body); // control character stripped
        Assert.Equal("A Disgrace", item.Headline);
        Assert.Equal(P, item.Author);
        Assert.Equal(rival, item.Target);
        Assert.True(hit1 > Fixed.Zero);
        s.Execute(new PrintAttackCommand(s.Tick, P, "the_times", rival, "cruelty", 3, "", ""));
        Weeks(s, 1); Weeks(baseline, 1);
        Fixed hit2 = Dynasty.StatusQuery.StatusStock(baseline.State, t) - Dynasty.StatusQuery.StatusStock(s.State, t) - hit1;
        Assert.True(hit2 > Fixed.Zero && hit2 < hit1, $"press heat: the second attack must hurt less ({hit1} then {hit2})");
        Assert.Equal(2, s.State.Press.AttacksOn[t] - baseline.State.Press.AttacksOn[t]);
    }

    [Fact]
    public void Text_IsCapped_AndHasNoEffect()
    {
        var a = Sim1822(); var b = Sim1822();
        string rival = Rival(a);
        foreach (var s in new[] { a, b }) s.State.Firms[0].Cash += 50_000 * Pound;
        a.Execute(new PrintAttackCommand(a.Tick, P, "the_times", rival, "scandal", 2, new string('x', 200), new string('y', 2000)));
        b.Execute(new PrintAttackCommand(b.Tick, P, "the_times", rival, "scandal", 2, "short", "short"));
        Weeks(a, 1); Weeks(b, 1);
        int t = a.State.Firms.First(f => f.Id == rival).Index;
        Assert.Equal(Dynasty.StatusQuery.StatusStock(b.State, t), Dynasty.StatusQuery.StatusStock(a.State, t));
        Assert.Equal(b.State.Firms[0].Cash, a.State.Firms[0].Cash);
        var item = a.Snapshot().Press!.Papers.Single(p => p.Id == "the_times").Issues.SelectMany(i => i.Items).Single(i => i.Kind == "attack");
        Assert.Equal(80, item.Headline.Length);
        Assert.Equal(600, item.Body.Length);
    }

    [Fact]
    public void Owner_RefusesAttacksOnItself_PaysNoSpace_EarnsProfit()
    {
        var s = Sim1822();
        var me = s.State.Firms[0];
        me.Cash += 500_000 * Pound;
        long value = Paper(s, "manchester_guardian").Value;
        long cash = me.Cash;
        s.Execute(new BuyNewspaperCommand(s.Tick, P, "manchester_guardian"));
        Assert.Equal(cash - value, me.Cash);
        Assert.Equal(P, Paper(s, "manchester_guardian").Owner);
        var ai = s.State.Firms.First(f => f.IsAi && !f.Bankrupt);
        ai.Cash += 50_000 * Pound;
        int before = s.State.Press.Pending.Count;
        s.Execute(new PrintAttackCommand(s.Tick, ai.Id, "manchester_guardian", P, "insolvency", 1));
        Assert.Equal(before, s.State.Press.Pending.Count);
        Assert.Contains(s.Snapshot().Events, e => e.Message.Contains("proprietor"));
        Assert.Equal(0, PressSystem.Cost(s.Data, s.State, s.Data.Press!.PaperIndex("manchester_guardian"), PieceKind.Attack, 3, me.Index));
        for (int i = 0; i < 3; i++) s.StepMonth();
        Assert.Contains(s.State.Press.Papers[s.Data.Press.PaperIndex("manchester_guardian")].ProfitRing, x => x > 0);
        s.Execute(new SellNewspaperCommand(s.Tick, P, "manchester_guardian"));
        Assert.Null(Paper(s, "manchester_guardian").Owner);
    }

    [Fact]
    public void Campaign_MovesActOpinion_AndAPartisanPaperRefusesTheOtherSide()
    {
        var s = Sim1822();
        s.State.Firms[0].Cash += 50_000 * Pound;
        var ps = s.State.Politics;
        int a = Politics.PoliticsSystem.ActIndex(ps, "reform_act_1832");
        Assert.True(a >= 0);
        Fixed o0 = ps.Acts[a].Opinion;
        s.Execute(new PrintCampaignCommand(s.Tick, P, "manchester_guardian", "act", "reform_act_1832", "pro", 3, "Reform!", "Now."));
        Weeks(s, 1);
        Assert.True(ps.Acts[a].Opinion > o0);
        Fixed o1 = ps.Acts[a].Opinion;
        int n = s.State.Press.Pending.Count;
        s.Execute(new PrintCampaignCommand(s.Tick, P, "manchester_guardian", "act", "reform_act_1832", "con", 1));
        Assert.Equal(n, s.State.Press.Pending.Count); // the Whig paper will not campaign against Reform
        s.Execute(new PrintCampaignCommand(s.Tick, P, "the_times", "act", "reform_act_1832", "con", 3));
        Weeks(s, 1);
        Assert.True(ps.Acts[a].Opinion < o1);
    }

    [Fact]
    public void Advert_GivesABrandPremiumOnConsumerGoodsOnly()
    {
        var s = Sim1822();
        s.State.Firms[0].Cash += 50_000 * Pound;
        int mcr = s.Data.CityIndex("manchester"), cloth = s.Data.GoodIndex("cotton_cloth"), coal = s.Data.GoodIndex("pig_iron");
        Assert.Equal(Fixed.Zero, PressSystem.BrandPremium(s.Data, s.State, 0, mcr, cloth));
        s.Execute(new PlaceAdvertCommand(s.Tick, P, "manchester_guardian", "cotton_cloth", 3));
        int n = s.State.Press.Pending.Count;
        s.Execute(new PlaceAdvertCommand(s.Tick, P, "manchester_guardian", "pig_iron", 3));
        Assert.Equal(n, s.State.Press.Pending.Count);
        Weeks(s, 1);
        Fixed prem = PressSystem.BrandPremium(s.Data, s.State, 0, mcr, cloth);
        Assert.True(prem > Fixed.Zero && prem <= Fixed.FromDecimal(0.05m));
        Assert.Equal(Fixed.Zero, PressSystem.BrandPremium(s.Data, s.State, 0, mcr, coal));
        Assert.Equal(Fixed.Zero, PressSystem.BrandPremium(s.Data, s.State, 1, mcr, cloth)); // only the advertiser's own sales
    }

    [Fact]
    public void Notice_NeedsAnOpenFamilyEvent_AndRaisesStanding()
    {
        var s = Sim1822();
        s.State.Firms[0].Cash += 50_000 * Pound;
        s.Execute(new PlaceNoticeCommand(s.Tick, P, "the_times", 999_999, "x"));
        Assert.Contains(s.Snapshot().Events, e => e.Message.Contains("no open family event"));
        PressSystem.Post(s.State, WireKind.Wedding, 0, -1, -1, 0, "John Smith and Mary Jones", 0);
        var open = Assert.Single(s.Snapshot().Press!.OpenNotices, n => n.Firm == P);
        Fixed st0 = Dynasty.StatusQuery.StatusStock(s.State, 0);
        s.Execute(new PlaceNoticeCommand(s.Tick, P, "the_times", open.Id, "At St Ann's, Manchester."));
        s.Execute(new PlaceNoticeCommand(s.Tick, P, "the_times", open.Id, "again"));
        Assert.Contains(s.Snapshot().Events, e => e.Message.Contains("already been placed"));
        Weeks(s, 1);
        Assert.True(Dynasty.StatusQuery.StatusStock(s.State, 0) > st0);
    }

    [Fact]
    public void News_FromTheWire_IsPrinted_WithTheLeanVariant()
    {
        var s = Sim1822();
        PressSystem.Post(s.State, WireKind.ActPassed, -1, -1, -1, 1822, "Test Act");
        Weeks(s, 1);
        string Body(string id) => Paper(s, id).Issues.SelectMany(i => i.Items).Single(i => i.Kind == "act_passed").Body;
        Assert.Contains("Test Act", Body("the_times"));
        Assert.NotEqual(Body("the_times"), Body("manchester_guardian"));
    }

    [Fact]
    public void Determinism_CommandsWithText_SameHashAfterReplayAndClone()
    {
        var a = Sim1822(); var b = Sim1822();
        string rival = Rival(a);
        foreach (var s in new[] { a, b })
        {
            s.State.Firms[0].Cash += 50_000 * Pound;
            s.Execute(new PrintAttackCommand(s.Tick, P, "the_times", rival, "corruption", 2, "Ünïcödé", "Ça va? — «quoted» 中文"));
            s.Execute(new PlaceAdvertCommand(s.Tick, P, "manchester_guardian", "cotton_cloth", 1, null, "Fine cloth"));
        }
        var c = a.Clone();
        for (int i = 0; i < 3; i++) { a.StepMonth(); b.StepMonth(); c.StepMonth(); }
        Assert.Equal(a.StateHash(), b.StateHash());
        Assert.Equal(a.StateHash(), c.StateHash());
        // Text is hashed: different copy, different state.
        var d = Sim1822();
        d.State.Firms[0].Cash += 50_000 * Pound;
        d.Execute(new PrintAttackCommand(d.Tick, P, "the_times", rival, "corruption", 2, "Ünïcödé", "different words"));
        d.Execute(new PlaceAdvertCommand(d.Tick, P, "manchester_guardian", "cotton_cloth", 1, null, "Fine cloth"));
        for (int i = 0; i < 3; i++) d.StepMonth();
        Assert.NotEqual(a.StateHash(), d.StateHash());
    }

    [Fact]
    public void Commands_RoundTripThroughJson()
    {
        var cmds = new Commands.SimCommand[]
        {
            new PlaceAdvertCommand(5, P, "the_times", "cotton_cloth", 2, "H", "B"),
            new PrintAttackCommand(5, P, "the_times", "ai_halden", "scandal", 3, "H", "B"),
            new PrintCampaignCommand(5, P, "the_times", "act", "reform_act_1832", "pro", 1, "H", "B"),
            new PlaceNoticeCommand(5, P, "the_times", 3, "B"),
            new BuyNewspaperCommand(5, P, "the_times"),
            new SellNewspaperCommand(5, P, "the_times"),
            new SetEditorialLineCommand(5, P, "the_times", -300, new[] { "reform_act_1832:pro" }),
        };
        foreach (var c in cmds)
        {
            string json = System.Text.Json.JsonSerializer.Serialize(c);
            var back = System.Text.Json.JsonSerializer.Deserialize<Commands.SimCommand>(json)!;
            Assert.Equal(System.Text.Json.JsonSerializer.Serialize(back), json);
        }
    }
}
