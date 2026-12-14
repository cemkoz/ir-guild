using IRGuild.Sim.Data;

namespace IRGuild.Sim.Tests;

/// <summary>
/// Goods availability in the snapshot, so clients can hide goods that are not in play (Cem 2026-12-14):
/// MarketSnapshot.Status, WorldSnapshot.Goods and FirmSnapshot.GoodsInPlay. Read-only: nothing here touches state.
/// </summary>
public class GoodsVisibilityTests
{
    private static GameData Data => TestData.Load();

    [Fact]
    public void In1770_LateGoodsAreNotYet_AndOldGoodsAreActive()
    {
        var sim = new Simulation(Data, 3, "merchant");
        var snap = sim.Snapshot();
        var goods = snap.Goods.ToDictionary(g => g.Id);
        Assert.Equal(Data.Goods.Count, snap.Goods.Count);
        Assert.Equal(GoodStatus.NotYet, goods["motor_car"].Status);
        Assert.Equal(1896, goods["motor_car"].FromYear);
        Assert.Equal(GoodStatus.Active, goods["coal"].Status);
        Assert.Equal(GoodStatus.Active, goods["cotton_cloth"].Status);
        Assert.Equal("consumer", goods["cotton_cloth"].Category);

        var london = snap.Cities.First(c => c.Id == "london");
        Assert.Equal(GoodStatus.NotYet, london.Markets.First(m => m.Good == "motor_car").Status);
        Assert.Equal(GoodStatus.Active, london.Markets.First(m => m.Good == "coal").Status);
        // London has no raw-cotton market in the data: closed, not merely dormant.
        var rc = london.Markets.First(m => m.Good == "raw_cotton");
        if (!rc.HasMarket) Assert.Equal(GoodStatus.Closed, rc.Status);
    }

    [Fact]
    public void AnEmptyMarketThatNobodyMakesOrOffers_IsDormant_UntilStockReturns()
    {
        var d = Data;
        var sim = new Simulation(d, 3, "merchant");
        var s = sim.State;
        int london = d.CityIndex("london"), steel = d.GoodIndex("steel");
        int ix = s.Ix(london, steel);
        s.Stock[ix] = 0;
        Assert.Equal(GoodStatus.Dormant, sim.Snapshot().Cities.First(c => c.Id == "london").Markets.First(m => m.Good == "steel").Status);
        s.Stock[ix] = 5;
        Assert.Equal(GoodStatus.Active, sim.Snapshot().Cities.First(c => c.Id == "london").Markets.First(m => m.Good == "steel").Status);
    }

    [Fact]
    public void NationalStatus_IsDormantOnlyWhenNoMarketIsActiveAndNoFirmHoldsIt()
    {
        var d = Data;
        var sim = new Simulation(d, 3, "merchant");
        var s = sim.State;
        int steel = d.GoodIndex("steel");
        for (int c = 0; c < s.CityCount; c++) s.Stock[s.Ix(c, steel)] = 0;
        foreach (var f in s.Firms) for (int c = 0; c < s.CityCount; c++) f.Inventory[s.Ix(c, steel)] = 0;
        bool madeSomewhere = SnapshotGoods.MadeIn(d, s, steel).Any(x => x);
        var status = sim.Snapshot().Goods.First(g => g.Id == "steel").Status;
        Assert.Equal(madeSomewhere ? GoodStatus.Active : GoodStatus.Dormant, status);

        s.Firms[0].Inventory[s.Ix(0, steel)] = 3;
        Assert.Equal(GoodStatus.Active, sim.Snapshot().Goods.First(g => g.Id == "steel").Status);
    }

    [Fact]
    public void GoodsInPlay_CoversHoldingsAndTheInputsAndOutputsOfOwnWorks()
    {
        var d = Data;
        var sim = new Simulation(d, 3, "merchant");
        var s = sim.State;
        var player = s.Firms.First(f => f.IsPlayer);
        foreach (var f in new[] { player }) for (int i = 0; i < f.Inventory.Length; i++) f.Inventory[i] = 0;
        int sheffield = d.CityIndex("sheffield");
        player.Inventory[s.Ix(sheffield, d.GoodIndex("cutlery"))] = 10;
        var inPlay = sim.Snapshot().Player!.GoodsInPlay!;
        Assert.Contains("cutlery", inPlay);

        // Every works the player owns contributes its method's inputs and outputs.
        foreach (var b in s.Buildings.Where(b => b.Firm == player.Index))
        {
            var r = d.Recipes[Tech.Technology.Of(d, b).Recipe];
            foreach (var q in r.Inputs.Concat(r.Outputs)) Assert.Contains(d.Goods[q.Good].Id, inPlay);
        }
        Assert.Equal(inPlay.OrderBy(x => x, StringComparer.Ordinal), inPlay); // canonical order
    }

    [Fact]
    public void Snapshot_DoesNotChangeState()
    {
        var sim = new Simulation(Data, 9, "gentry");
        sim.RunTicks(40);
        string before = sim.StateHash();
        _ = sim.Snapshot();
        Assert.Equal(before, sim.StateHash());
    }
}
