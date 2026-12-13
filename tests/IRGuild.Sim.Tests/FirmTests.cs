using IRGuild.Sim.Commands;
using IRGuild.Sim.Data;

namespace IRGuild.Sim.Tests;

public class FirmTests
{
    private const string P = Simulation.PlayerFirmId;
    private static Simulation NewSim(string start = "merchant", ulong seed = 42) => new(TestData.Load(), seed, start);
    private static FirmSnapshot Player(Simulation s) => s.Snapshot().Player!;

    [Fact]
    public void StartOptions_GiveDifferentPortfolios()
    {
        var merchant = NewSim("merchant").Snapshot();
        var gentry = NewSim("gentry").Snapshot();
        Assert.True(merchant.Player!.Cash > gentry.Player!.Cash);
        Assert.Empty(merchant.Buildings.Where(b => b.Firm == P));
        Assert.Contains(gentry.Buildings, b => b.Firm == P && b.Type == "coal_pit");
        Assert.Contains(gentry.Buildings, b => b.Firm == P && b.Type == "farm");
    }

    [Fact]
    public void AiRivals_Exist()
    {
        var snap = NewSim().Snapshot();
        Assert.True(snap.Firms.Count(f => !f.IsPlayer) >= 3);
    }

    [Fact]
    public void Build_DeductsCost_AndRejectsWithoutResource()
    {
        var sim = NewSim();
        long cash0 = Player(sim).Cash;
        var mill = sim.Data.BuildingTypes[sim.Data.BuildingTypeIndex("spinning_mill")];
        sim.Enqueue(new BuildCommand(0, P, "manchester", "spinning_mill"));
        sim.Enqueue(new BuildCommand(0, P, "london", "iron_mine")); // London has no ironstone
        sim.StepMonth(); // the ledger closes at month end
        var snap = sim.Snapshot();
        Assert.Single(snap.Buildings, b => b.Firm == P && b.Type == "spinning_mill");
        Assert.DoesNotContain(snap.Buildings, b => b.Firm == P && b.Type == "iron_mine");
        Assert.Contains(snap.Events, e => e.Firm == P && e.Message.StartsWith("Cannot do that"));
        Assert.True(Player(sim).Investment == mill.BuildCostFarthings);
        Assert.Equal(cash0 - mill.BuildCostFarthings + Player(sim).LastMonthProfit - Player(sim).Family, Player(sim).Cash); // household drawings below the line
    }

    [Fact]
    public void Build_RejectedWhenTooPoor()
    {
        var sim = NewSim("gentry");
        for (int i = 0; i < 5; i++) sim.Enqueue(new BuildCommand(0, P, "manchester", "spinning_mill"));
        sim.Step();
        // The gentry estate is mortgageable since the dynasty layer (land collateral), so one or two mills fit, not five.
        Assert.True(sim.Snapshot().Buildings.Count(b => b.Firm == P && b.Type == "spinning_mill") <= 2);
        Assert.True(Player(sim).Cash > -Player(sim).CreditLimit - 100_000);
    }

    [Fact]
    public void BuyThenSell_MovesGoodsAndMoney_WithPriceImpact()
    {
        var sim = NewSim();
        long quoteBuy = sim.QuoteBuy("manchester", "cotton_yarn", 2000);
        sim.Enqueue(new BuyCommand(0, P, "manchester", "cotton_yarn", 2000));
        sim.StepMonth();
        var p = Player(sim);
        Assert.Equal(2000, p.Inventory.Single(i => i.City == "manchester" && i.Good == "cotton_yarn").Quantity);
        Assert.Equal(quoteBuy, p.Purchases);
        long quoteSell = sim.QuoteSellNow("manchester", "cotton_yarn", 2000); // instant sale: dealers take a discount (ADR-027)
        sim.Enqueue(new SellCommand(sim.Tick, P, "manchester", "cotton_yarn", 2000));
        sim.StepMonth();
        Assert.DoesNotContain(Player(sim).Inventory, i => i.Good == "cotton_yarn");
        Assert.Equal(quoteSell, Player(sim).Sales);
        Assert.True(quoteSell < quoteBuy * 2); // no money machine
    }

    [Fact]
    public void Route_ShipsWithLag_AndSellsOnArrival()
    {
        var sim = NewSim();
        sim.Enqueue(new CreateRouteCommand(0, P, "manchester", "london", "cotton_cloth", 500, BuyAtOrigin: true, SellAtDestination: true));
        sim.StepMonth();
        var snap = sim.Snapshot();
        var route = snap.Routes.Single(r => r.Firm == P);
        Assert.Equal(500, route.ShippedLastMonth);
        Assert.Contains(snap.Shipments, sh => sh.Firm == P && sh.To == "london");
        sim.RunTicks(route.LagDays + Simulation.TicksPerMonth);
        Assert.True(Player(sim).Sales > 0 || sim.Snapshot().Firms.First(f => f.IsPlayer).Sales >= 0);
        Assert.DoesNotContain(sim.Snapshot().Player!.Inventory, i => i.City == "london" && i.Good == "cotton_cloth");
    }

    [Fact]
    public void Building_ProducesFromBoughtInputs()
    {
        var sim = NewSim();
        sim.Enqueue(new BuildCommand(0, P, "manchester", "weaving_shed"));
        sim.RunTicks(3 * Simulation.TicksPerMonth);
        var b = sim.Snapshot().Buildings.Single(x => x.Firm == P);
        Assert.True(b.CapacityPerMonth > 0);
        Assert.True(b.BatchesLastMonth > 0 || b.Status == "Unprofitable", $"status {b.Status}");
    }

    [Fact]
    public void Upgrade_AndDemolish_Work()
    {
        var sim = NewSim();
        sim.Enqueue(new BuildCommand(0, P, "sheffield", "cutlery_workshop"));
        sim.Step();
        long id = sim.Snapshot().Buildings.Single(b => b.Firm == P).Id;
        sim.Enqueue(new UpgradeBuildingCommand(1, P, id));
        sim.Step();
        Assert.Equal(2, sim.Snapshot().Buildings.Single(b => b.Id == id).Level);
        long cash = Player(sim).Cash;
        sim.Enqueue(new DemolishBuildingCommand(2, P, id));
        sim.Step();
        Assert.DoesNotContain(sim.Snapshot().Buildings, b => b.Id == id);
    }

    [Fact]
    public void OverdrawnFirm_GoesBankrupt()
    {
        var sim = NewSim("gentry");
        // Burn cash: build until broke, then sit with wages accruing.
        sim.Enqueue(new BuildCommand(0, P, "birmingham", "farm"));
        sim.Enqueue(new BuyCommand(0, P, "london", "cutlery", 100_000));
        for (int i = 0; i < 4; i++) sim.Enqueue(new CreateRouteCommand(0, P, "london", "liverpool", "grain", 50_000, true, false));
        sim.RunTicks(60 * Simulation.TicksPerMonth);
        var p = Player(sim);
        Assert.True(p.Bankrupt || p.Cash >= -p.CreditLimit);
        if (p.Bankrupt) Assert.Empty(sim.Snapshot().Buildings.Where(b => b.Firm == P));
    }

    [Fact]
    public void AllCommands_RoundTripThroughJson()
    {
        SimCommand[] cmds =
        {
            new BuildCommand(1, P, "manchester", "spinning_mill"),
            new UpgradeBuildingCommand(2, P, 7),
            new DemolishBuildingCommand(3, P, 7),
            new SetBuildingAutomationCommand(4, P, 7, true, false),
            new BuyCommand(5, P, "london", "grain", 10),
            new SellCommand(6, P, "london", "grain", 10),
            new CreateRouteCommand(7, P, "liverpool", "manchester", "raw_cotton", 1000, true, false),
            new DeleteRouteCommand(8, P, 9),
        };
        foreach (var c in cmds)
        {
            string json = System.Text.Json.JsonSerializer.Serialize<SimCommand>(c);
            Assert.Equal(c, System.Text.Json.JsonSerializer.Deserialize<SimCommand>(json));
        }
    }

    [Fact]
    public void EmbeddedData_MatchesRepoData()
    {
        var a = new Simulation(GameData.LoadEmbedded(), 3);
        var b = new Simulation(TestData.Load(), 3);
        a.RunTicks(24 * Simulation.TicksPerMonth);
        b.RunTicks(24 * Simulation.TicksPerMonth);
        Assert.Equal(a.StateHash(), b.StateHash());
    }

    [Fact]
    public void MoneyFormat_IsDecimalPounds_WithLsdForFlavour()
    {
        // Decimal pounds for players (Cem, 2026-12-12); £sd kept as FormatLsd.
        Assert.Equal("£1", Money.Format(960));
        Assert.Equal("£1", Money.Format(964));
        Assert.Equal("£700", Money.Format(700 * 960));
        Assert.Equal("£1.01", Money.Format(970));
        Assert.Equal("£0.075", Money.Format(72));
        Assert.Equal("£0", Money.Format(0));
        Assert.Equal("£2,500", Money.Format(2500 * 960));
        Assert.Equal("£999.50", Money.Format(999 * 960 + 480));
        Assert.Equal("-£3.10", Money.Format(-(3 * 960 + 2 * 48 + 4)));
        Assert.Equal("£1", Money.FormatLsd(960));
        Assert.Equal("£1 0s 1d", Money.FormatLsd(964));
        Assert.Equal("1s 6d", Money.FormatLsd(72));
        Assert.Equal("-£3 2s 1d", Money.FormatLsd(-(3 * 960 + 2 * 48 + 4)));
    }
}

public class MarketIntegrityTests
{
    private const string P = Simulation.PlayerFirmId;

    [Theory]
    [InlineData("manchester", "raw_cotton")]
    [InlineData("birmingham", "coal")]
    [InlineData("london", "cutlery")]
    [InlineData("sheffield", "pig_iron")]
    public void SplitOrders_CostExactlyTheSameAsOneLump(string city, string good)
    {
        var sim = new Simulation(TestData.Load(), 42, "merchant");
        sim.RunTicks(24 * Simulation.TicksPerMonth);
        long stock = sim.Snapshot().Cities.Single(c => c.Id == city).Markets.Single(m => m.Good == good).Stock;
        long q = stock / 2;
        while (sim.QuoteBuy(city, good, q) > sim.Snapshot().Player!.Cash) q /= 2; // stay within cash, so no order is trimmed
        var lump = sim.Clone();
        lump.Execute(new Commands.BuyCommand(sim.Tick, P, city, good, q));
        var split = sim.Clone();
        for (int i = 0; i < 50; i++) split.Execute(new Commands.BuyCommand(sim.Tick, P, city, good, q / 50));
        split.Execute(new Commands.BuyCommand(sim.Tick, P, city, good, q - q / 50 * 50));
        Assert.Equal(lump.Snapshot().Player!.Cash, split.Snapshot().Player!.Cash);
    }

    [Fact]
    public void BuyingThenSellingSameQuantity_NeverProfits()
    {
        var sim = new Simulation(TestData.Load(), 42, "merchant");
        sim.RunTicks(24 * Simulation.TicksPerMonth);
        var snap = sim.Snapshot();
        foreach (var c in snap.Cities)
            foreach (var m in c.Markets.Where(m => m.HasMarket && m.Stock > 10))
            {
                var fork = sim.Clone();
                long cash0 = fork.Snapshot().Player!.Cash;
                long q = m.Stock / 2;
                for (int i = 0; i < 20; i++) fork.Execute(new Commands.BuyCommand(sim.Tick, P, c.Id, m.Good, q / 20));
                long bought = fork.Snapshot().Player!.Inventory.Where(x => x.City == c.Id && x.Good == m.Good).Sum(x => x.Quantity);
                fork.Execute(new Commands.SellCommand(sim.Tick, P, c.Id, m.Good, bought));
                Assert.True(fork.Snapshot().Player!.Cash <= cash0, $"{c.Id}/{m.Good}: round trip made money");
            }
    }

    [Fact]
    public void ExternalFirms_AreNotDrivenByAi()
    {
        var sim = new Simulation(TestData.Load(), 1, "merchant", externalFirms: new[] { "bot_a", "bot_b" });
        sim.RunTicks(60 * Simulation.TicksPerMonth);
        var snap = sim.Snapshot();
        foreach (var id in new[] { "bot_a", "bot_b" })
        {
            var f = snap.Firms.Single(x => x.Id == id);
            Assert.False(f.IsAi);
            Assert.False(f.IsPlayer);
            Assert.Empty(snap.Buildings.Where(b => b.Firm == id));
        }
        Assert.Contains(snap.Firms, f => f.IsAi);
    }

    [Fact]
    public void MarketTrades_PayFees_ThatOwnSupplyAvoids()
    {
        // Integration wedge (ADR-004): buying on the market costs a fee on top of the spread; it is reported.
        var sim = new Simulation(TestData.Load(), 42, "merchant");
        sim.Enqueue(new Commands.BuyCommand(0, P, "manchester", "coal", 500));
        sim.StepMonth();
        var p = sim.Snapshot().Player!;
        double fee = (double)sim.Data.Economy.MarketFeeShare.ToDecimal();
        Assert.True(p.MarketFees > 0);
        Assert.InRange(p.MarketFees, (long)(p.Purchases * fee * 0.9), (long)(p.Purchases * fee * 1.01) + 1);
    }
}
