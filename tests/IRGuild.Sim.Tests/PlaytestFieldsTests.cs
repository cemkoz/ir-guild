using IRGuild.Sim.Commands;
using IRGuild.Sim.Dynasty;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.Trade;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Tests;

/// <summary>
/// ADR-040, fields from the 1770–1800 Shuttleworth playtest: goods flows and works memos, Send-order tries, order blockers,
/// read-only quotes, succession / departures / learning, site eligibility and retrofit estimates. docs/specs/playtest-fields.md.
/// </summary>
public class PlaytestFieldsTests
{
    private const string P = Simulation.PlayerFirmId;

    private static Simulation Merchant(ulong seed = 42) => new(TestData.Load(), seed, "merchant");

    // ───────── P1 works accounts ─────────

    [Fact]
    public void Flows_Reconcile_SlotBySlot_AfterTheFirstMonth()
    {
        var sim = Merchant();
        sim.State.Firms[0].Cash += 4_800_000;
        sim.Execute(new BuildCommand(0, P, "manchester", "spinning_mill"));
        sim.Execute(new BuildCommand(0, P, "manchester", "weaving_shed"));
        sim.Enqueue(new CreateRouteCommand(0, P, "liverpool", "manchester", "raw_cotton", 2000, BuyAtOrigin: true, SellAtDestination: false));
        for (int m = 0; m < 5; m++) sim.StepMonth();
        var flows = sim.Snapshot().Player!.Flows!;
        Assert.NotEmpty(flows);
        Assert.All(flows, f => Assert.Equal(0, f.Unexplained));
        var yarn = flows.Single(f => f.City == "manchester" && f.Good == "cotton_yarn");
        Assert.True(yarn.Made > 0, "the mill made yarn");
        Assert.True(yarn.Used > 0 && yarn.UsedOwn > 0, "the shed used the mill's yarn");
        Assert.Contains(flows, f => f.City == "liverpool" && f.Good == "raw_cotton" && f.Dispatched > 0 && f.Bought > 0);
        Assert.Contains(flows, f => f.City == "manchester" && f.Good == "raw_cotton" && f.Arrived > 0);
        // AI houses keep no flow book.
        Assert.All(sim.Snapshot().Firms.Where(f => f.IsAi), f => Assert.Null(f.Flows));
    }

    [Fact]
    public void WorksMemos_ShowWriteDownAndLostOutput()
    {
        // Sheffield takes little soda: most of an alkali works' output is written down, and a merchant house loses some of it.
        var sim = Merchant();
        sim.State.Firms[0].Cash += 4_800_000;
        sim.Execute(new BuildCommand(0, P, "sheffield", "alkali_works"));
        for (int m = 0; m < 3; m++) sim.StepMonth();
        var snap = sim.Snapshot();
        var b = snap.Buildings.Single(x => x.Firm == P && x.Type == "alkali_works");
        var a = b.RecentAccounts![^1];
        Assert.True(a.OutputLost > 0, "a merchant house without chemicals know-how loses some output");
        Assert.True(a.WriteDown > 0);
        Assert.True(a.LostValue > 0);
        Assert.Equal(0, a.NotInProfit);
        Assert.Equal(b.ProfitLastMonth, a.Profit);
        var br = snap.Player!.WorksBridge!;
        Assert.True(br.WriteDowns >= a.WriteDown);
        Assert.Equal(br.WorksProfit - br.UnsoldAndTrading - br.Carriage - br.Storage - br.Finance - br.Other, snap.Player.LastMonthProfit);
    }

    // ───────── P1 standing orders ─────────

    [Fact]
    public void SendOrder_LastTry_DistinguishesUntriedIdleSentAndFailed()
    {
        var sim = Merchant();
        sim.Execute(new CreateRouteCommand(0, P, "liverpool", "manchester", "raw_cotton", 1000, BuyAtOrigin: true, SellAtDestination: false));
        // Threshold far above any stock and no buying: tried, but nothing to send.
        sim.Execute(new CreateRouteCommand(0, P, "manchester", "liverpool", "cotton_cloth", 0, BuyAtOrigin: false, SellAtDestination: true, Threshold: 1_000_000));
        // A buy cap of one farthing: it wants cotton but can buy none.
        sim.Execute(new CreateRouteCommand(0, P, "liverpool", "birmingham", "raw_cotton", 1000, BuyAtOrigin: true, SellAtDestination: false, MaxBuyPrice: 1));
        var before = sim.Snapshot().Routes.Where(r => r.Firm == P).ToList();
        Assert.All(before, r => Assert.Equal("untried", r.LastTry!.Status));
        sim.StepMonth();
        var rs = sim.Snapshot().Routes.Where(r => r.Firm == P).OrderBy(r => r.Id).ToList();
        Assert.Equal("sent", rs[0].LastTry!.Status);
        Assert.True(rs[0].LastTry!.Sent > 0 && rs[0].LastTry!.BoughtAtOrigin > 0);
        Assert.NotNull(rs[0].LastTry!.LastDepartTick);
        Assert.True(rs[0].InTransit.Count > 0 || rs[0].LastArrival is not null);
        Assert.Equal("idle", rs[1].LastTry!.Status);
        Assert.Equal("nothing-to-send", rs[1].LastTry!.Blocker);
        Assert.Equal("failed", rs[2].LastTry!.Status);
        Assert.Equal("buy-cap-or-no-supply", rs[2].LastTry!.Blocker);
        Assert.Equal(0, rs[2].LastTry!.Sent);
    }

    [Fact]
    public void ManagedSendOrder_ShowsTheAgentsLoss_AndTheCargoLandsLess()
    {
        var data = TestData.Load();
        int span = data.Economy.FamilySpanOfControl;
        var sim = Merchant();
        for (int i = 0; i <= span; i++)
            sim.Enqueue(new CreateRouteCommand(0, P, "liverpool", "manchester", "raw_cotton", 4320, BuyAtOrigin: true, SellAtDestination: false));
        sim.StepMonth();
        sim.StepMonth();
        var r = sim.Snapshot().Routes.Where(x => x.Firm == P).OrderBy(x => x.Id).Last();
        Assert.True(r.Managed);
        Assert.True(r.AgentLossPermille > 0);
        var t = r.LastTry!;
        Assert.True(t.Sent > 0);
        Assert.InRange(t.AgentLoss, r.AgentLossPermille * t.Sent / 1000 - 1, r.AgentLossPermille * t.Sent / 1000 + 1);
        Assert.Equal(t.Sent - t.AgentLoss, t.Delivered);
        Assert.NotNull(r.LastArrival);
        Assert.True(r.LastArrival!.Quantity <= t.Sent);
    }

    [Fact]
    public void Orders_SayWhyTheyDidNothing()
    {
        var sim = Merchant();
        sim.Execute(new SetOrderCommand(0, P, "manchester", "raw_cotton", "buy", 500, PriceLimit: 1));
        sim.Execute(new SetOrderCommand(0, P, "manchester", "coal", "offer", 0));
        sim.StepMonth();
        var orders = sim.Snapshot().Player!.Orders!;
        var buy = orders.Single(o => o.Kind == "buy");
        Assert.Equal("price-limit", buy.Blocker);
        Assert.Equal(500, buy.Requested);
        var offer = orders.Single(o => o.Kind == "offer");
        Assert.Equal("nothing-free", offer.Blocker);
    }

    [Fact]
    public void Quotes_ChangeNothing_AndPriceTheBuyCapOnTheMid()
    {
        var sim = Merchant();
        sim.StepMonth();
        string h = sim.StateHash();
        var mkt = sim.Snapshot().Cities.Single(c => c.Id == "liverpool").Markets.Single(m => m.Good == "raw_cotton");
        long cap = mkt.PriceFarthings * 11 / 10;
        var bq = sim.QuoteBuyOrder("liverpool", "raw_cotton", 1_000_000, cap);
        Assert.Equal(mkt.PriceFarthings, bq.Mid);
        Assert.True(bq.Ask > bq.Mid && bq.Bid < bq.Mid);
        Assert.True(bq.UnitsWithinCap > 0 && bq.UnitsWithinCap < 1_000_000);
        Assert.True(bq.MidAfter <= cap);
        Assert.True(bq.AllInAtCap > cap, "a unit under a mid-price cap can cost more than the cap all-in");
        var dq = sim.QuoteDelivered(P, "liverpool", "manchester", "raw_cotton", 2000, buyAtOrigin: true);
        Assert.Null(dq.Blocker);
        Assert.Equal(2000, dq.Landed + dq.AgentLoss);
        Assert.True(dq.DeliveredCostPerUnit > bq.Mid, "landed cotton costs more than Liverpool's mid");
        Assert.True(dq.Carriage > 0);
        var pq = sim.QuotePacedSale(P, "manchester", "cotton_yarn", 1000, -1);
        Assert.True(pq.WeeklyAbsorption >= 0);
        Assert.True(pq.FloorMet);
        Assert.True(pq.SellNowRevenue > 0);
        var sq = sim.SiteEligibility(P, "manchester", "spinning_mill");
        Assert.Equal(h, sim.StateHash());
        Assert.NotNull(sq);
    }

    // ───────── P2 steam and sites ─────────

    [Fact]
    public void SteamMuleMill_SiteEligibility_IsExplicit()
    {
        var sim = Merchant();
        var e = sim.SiteEligibility(P, "manchester", "spinning_mill", "power_assisted_mule");
        // ADR-041: a steam mule mill needs no water wheel, so it may also go on town and wharf plots.
        Assert.Equal(new[] { "riverside", "town", "wharf" }, e.PlotKindsNeeded);
        Assert.Contains(e.Kinds, k => k.Kind == "riverside" && k.Fits);
        Assert.Contains(e.Kinds, k => k.Kind == "town" && k.Fits);
        Assert.All(e.Kinds.Where(k => k.Kind is not ("riverside" or "town" or "wharf")), k => Assert.False(k.Fits));
        var water = sim.SiteEligibility(P, "manchester", "spinning_mill", "water_frame");
        Assert.Equal(new[] { "riverside" }, water.PlotKindsNeeded);
        Assert.Contains("not-yet-available", e.Blockers); // 1770: the steam mule mill comes in 1790
        Assert.False(e.CanBuild);
        var ok = sim.SiteEligibility(P, "manchester", "spinning_mill");
        Assert.Equal(ok.Blockers.Count == 0, ok.CanBuild);
    }

    [Fact]
    public void SteamMuleMill_BuildsOnATownPlot_WaterFrameDoesNot()
    {
        var sim = Merchant();
        var data = sim.Data;
        int city = data.CityIndex("manchester"), type = data.BuildingTypeIndex("spinning_mill");
        int town = -1;
        for (int p = 0; p < Systems.FirmActions.PlotCount(data, sim.State, city); p++)
            if (Systems.FirmActions.PlotKind(data, sim.State, city, p) == "town" && !Systems.FirmActions.PlotTaken(sim.State, city, p)
                && Systems.TownSystem.PlotOpen(data, sim.State, city, p)) { town = p; break; }
        Assert.True(town >= 0);
        var f = sim.State.Firms[0];
        var refused = Systems.FirmActions.Build(data, sim.State, f, city, type, out var err, free: true, plot: town,
            method: data.Technology.MethodIndex("water_frame"));
        Assert.Null(refused);
        Assert.Contains("riverside plot", err);
        var steam = Systems.FirmActions.Build(data, sim.State, f, city, type, out err, free: true, plot: town,
            method: data.Technology.MethodIndex("power_assisted_mule"));
        Assert.Null(err);
        Assert.Equal(town, steam!.Plot);
    }

    [Fact]
    public void RetrofitEstimates_ListEveryMethod_WithLocalAndNationalGains()
    {
        var sim = Merchant();
        sim.State.Firms[0].Cash += 2_400_000;
        sim.Execute(new BuildCommand(0, P, "manchester", "spinning_mill"));
        sim.StepMonth();
        long id = sim.Snapshot().Buildings.Single(b => b.Firm == P && b.Type == "spinning_mill").Id;
        var est = sim.RetrofitEstimates(id);
        var steam = est.Single(x => x.Method == "power_assisted_mule");
        Assert.False(steam.CanFit);
        Assert.Equal("needs-new-works", steam.Code);
        var hand = est.Single(x => x.Method == "spinning_mule_hand");
        Assert.Equal("not-yet-available", hand.Code);
        Assert.All(est, x => Assert.True(x.Bill >= x.Cost));
        Assert.DoesNotContain(est, x => x.Method == "water_frame");
    }

    // ───────── P2 family ─────────

    [Fact]
    public void AWomanHeadingTheFirm_PractisesItsTrade()
    {
        var sim = Merchant();
        sim.State.Firms[0].Cash += 2_400_000;
        sim.Execute(new BuildCommand(0, P, "manchester", "spinning_mill")); // a works for the head to attend to
        var st = sim.State.Dynasty;
        var fam = st.Families[0];
        var head = st.People[fam.Head];
        var wife = st.People[head.Spouse];
        fam.Head = wife.Id; // the widow takes the firm (her husband still alive keeps the test simple: only the head practises)
        foreach (var p in st.Members(0)) if (p.Male) p.LeftYear = 1770;
        sim.RunTicks(Simulation.TicksPerYear + 1);
        Assert.Equal(wife.Id, fam.Head);
        Assert.Equal(1771, wife.LearnYear);
        Assert.Contains(wife.PracticedLastYear, x => x > Fixed.Zero);
        var snapWife = sim.Snapshot().Families!.Single(f => f.Firm == P).Members.Single(m => m.Id == wife.Id);
        Assert.NotEmpty(snapWife.Learning!.Practises);
        Assert.Contains(snapWife.Learning.LastPractisedPermille, x => x > 0);
    }

    [Fact]
    public void WriteDown_CountsDeliveredOutputOnly_NotWhatWasLost()
    {
        var sim = Merchant();
        sim.State.Firms[0].Cash += 4_800_000;
        sim.Execute(new BuildCommand(0, P, "sheffield", "alkali_works"));
        for (int m = 0; m < 3; m++) sim.StepMonth();
        var snap = sim.Snapshot();
        var a = snap.Buildings.Single(x => x.Firm == P && x.Type == "alkali_works").RecentAccounts![^1];
        long price = snap.Cities.Single(c => c.Id == "sheffield").Markets.Single(m => m.Good == "soda").PriceFarthings;
        Assert.True(a.OutputLost > 0 && a.WriteDown > 0);
        Assert.True(a.WriteDown <= (a.OutputMade - a.OutputLost) * price, $"write-down {a.WriteDown} > delivered {(a.OutputMade - a.OutputLost)} × {price}");
    }

    [Fact]
    public void Death_ToldAsLosingKnowHow_OnlyWhenItWasLost()
    {
        var sim = Merchant();
        var data = sim.Data;
        var st = sim.State.Dynasty;
        var members = st.Members(0).ToList();
        var child = members.OrderByDescending(p => p.BirthYear).First();
        Assert.Empty(DynastySystem.KnowHowLostWith(data, sim.State, child, 1770));
        var head = st.People[st.Families[0].Head];
        Assert.NotEmpty(DynastySystem.KnowHowLostWith(data, sim.State, head, 1770));
    }

    [Fact]
    public void SuccessionLine_NamesWhoTakesOver()
    {
        var sim = Merchant();
        var fam = sim.State.Dynasty.Families[0];
        var line = sim.Snapshot().Families!.Single(f => f.Firm == P).Succession;
        Assert.NotEmpty(line);
        long next = line[0].PersonId;
        sim.State.Dynasty.People[fam.Head].DeathYear = 1770;
        sim.RunTicks(Simulation.TicksPerYear + 1);
        // The January step's own deaths can change the line; the expected heir must have survived for the check to apply.
        if (sim.State.Dynasty.People[(int)next].Alive) Assert.Equal(next, fam.Head);
    }

    [Fact]
    public void LeavesInJanuary_MatchesTheJanuaryStep()
    {
        for (ulong seed = 1; seed <= 6; seed++)
        {
            var sim = Merchant(seed);
            for (int y = 0; y < 25; y++)
            {
                var fs = sim.Snapshot().Families!.Single(f => f.Firm == P);
                var leaving = fs.Members.Where(m => m.LeavesInJanuary).Select(m => m.Id).ToList();
                int jan = fs.NextJanuary;
                sim.RunTicks(Simulation.TicksPerYear);
                foreach (var id in leaving)
                {
                    var p = sim.State.Dynasty.People[(int)id];
                    // He leaves, unless he died first or married into a firm family at the same January (sons-in-law stay).
                    if (p.DeathYear < 0 && p.MarriedYear != jan) Assert.Equal(jan, p.LeftYear);
                }
                if (leaving.Count > 0) return;
            }
        }
        Assert.Fail("no departure in 6 seeds × 25 years");
    }

    // ───────── determinism, saves, lockstep ─────────

    [Fact]
    public void NewState_IsHashed_Cloned_AndReplays()
    {
        var a = Merchant(9);
        a.Enqueue(new BuildCommand(0, P, "manchester", "spinning_mill"));
        a.Enqueue(new CreateRouteCommand(0, P, "liverpool", "manchester", "raw_cotton", 2000, BuyAtOrigin: true, SellAtDestination: false));
        a.Enqueue(new SetOrderCommand(40, P, "manchester", "raw_cotton", "buy", 500, PriceLimit: 1));
        a.RunTicks(Simulation.TicksPerYear * 2);
        var c = a.Clone();
        a.RunTicks(Simulation.TicksPerYear);
        c.RunTicks(Simulation.TicksPerYear);
        Assert.Equal(a.StateHash(), c.StateHash());

        // A save is the command log replayed from the seed (client SaveGame): the replay reaches the same state.
        var b = Merchant(9);
        foreach (var cmd in a.CommandLog) b.Enqueue(cmd);
        b.RunTicks(a.Tick);
        Assert.Equal(a.StateHash(), b.StateHash());

        // The route's try is in the hash.
        string h = a.StateHash();
        a.State.Routes[0].LastRequested++;
        Assert.NotEqual(h, a.StateHash());
        a.State.Routes[0].LastRequested--;
        a.State.Firms[0].FlowLastMonth[7]++;
        Assert.NotEqual(h, a.StateHash());
    }
}
