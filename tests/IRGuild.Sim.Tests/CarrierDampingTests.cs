using IRGuild.Sim.Numerics;
using IRGuild.Sim.Systems;

namespace IRGuild.Sim.Tests;

/// <summary>Carriers' damped flow controller (economy.carrierFlowMemory) and Indian cotton for Lancashire.</summary>
public class CarrierDampingTests
{
    private static long[] NewcastleCoalToLondon(Simulation sim, int weeks)
    {
        var d = sim.Data; var s = sim.State;
        int nc = d.CityIndex("newcastle"), ld = d.CityIndex("london"), g = d.GoodIndex("coal");
        var link = d.Links.Single(l => (l.CityA == nc && l.CityB == ld) || (l.CityA == ld && l.CityB == nc));
        int ix = (link.Index * 2 + (link.CityA == nc ? 0 : 1)) * s.GoodCount + g;
        var flows = new long[weeks];
        for (int w = 0; w < weeks; w++) { sim.RunTicks(GameClock.DaysPerWeek); flows[w] = s.CarrierFlow[ix]; }
        return flows;
    }

    [Fact]
    public void ShippedData_DampsCarriers_SoTheColliersSailEveryWeek()
    {
        var sim = new Simulation(TestData.Load(), 1, "merchant");
        Assert.True(sim.Data.Economy.CarrierFlowMemory > Fixed.Zero);
        while (sim.State.Tick < 5L * GameClock.DaysPerYear) sim.RunTicks(GameClock.DaysPerWeek);
        var f = NewcastleCoalToLondon(sim, 30);
        // The undamped controller cycled 0 ↔ ~18k a week every ~15 weeks; damped, the flow never stops and stays within ±25%.
        Assert.All(f, x => Assert.True(x > 0));
        Assert.True(f.Max() * 4 < f.Min() * 5 + f.Min(), $"{f.Min()}..{f.Max()}");
    }

    [Fact]
    public void FlowMemory_IsKeptInState()
    {
        var on = new Simulation(TestData.Load(), 1, "merchant");
        Assert.NotEmpty(on.State.CarrierFlowAvg);
        on.RunTicks(GameClock.DaysPerWeek * 3);
        Assert.Contains(on.State.CarrierFlowAvg, x => x > 0);
    }

    [Fact]
    public void IndianCotton_ReachesLiverpool_AfterTheCharterAct()
    {
        var sim = new Simulation(TestData.Load(), 1, "merchant");
        var d = sim.Data; var s = sim.State;
        int lv = d.CityIndex("liverpool"), bo = d.CityIndex("bombay"), g = d.GoodIndex("raw_cotton");
        while (s.Tick < (1835L - d.Economy.StartYear) * GameClock.DaysPerYear) sim.RunTicks(GameClock.DaysPerWeek);
        long india = 0;
        // Ten years, not one: Bombay ships in some years and not others (the gap to Liverpool is near the carriers' cost).
        for (int w = 0; w < 480 && india == 0; w++)
        {
            long t0 = s.Tick; sim.RunTicks(GameClock.DaysPerWeek);
            foreach (var sh in s.InTransit) if (sh.Good == g && sh.DepartTick >= t0 && sh.ToCity == lv && sh.FromCity == bo) india += sh.Quantity;
        }
        Assert.True(india > 0);
    }
}

public class CarrierDepthMarginTests
{
    [Fact]
    public void DeepMarkets_ChargeCarriersAShareOfTheMargin_ThinOnesTheFullRate()
    {
        var sim = new Simulation(TestData.Load(), 1, "merchant");
        var d = sim.Data; var s = sim.State;
        Assert.True(d.Economy.CarrierDeepMarketShare > Numerics.Fixed.Zero);
        var deep = Systems.EconomySystems.CarrierDepthShare(d, s, d.CityIndex("manchester"), d.GoodIndex("raw_cotton"));
        Assert.True(deep < Numerics.Fixed.FromDecimal(0.5m), $"{deep}");
        Assert.True(deep >= d.Economy.CarrierDeepMarketShare);
        foreach (var c in d.Cities)
            foreach (var g in d.Goods)
            {
                var x = Systems.EconomySystems.CarrierDepthShare(d, s, c.Index, g.Index);
                Assert.True(x >= d.Economy.CarrierDeepMarketShare && x <= Numerics.Fixed.One);
            }
    }
}
