using IRGuild.Sim.Data;
using IRGuild.Sim.Hashing;
using IRGuild.Sim.Systems;

namespace IRGuild.Sim.Tests;

/// <summary>News lags and the telegraph (ADR-023).</summary>
public class TelegraphTests
{
    private static int Link(GameData d, string a, string b)
    {
        int x = d.CityIndex(a), y = d.CityIndex(b);
        return d.Links.First(l => (l.CityA == x && l.CityB == y) || (l.CityA == y && l.CityB == x)).Index;
    }

    [Fact]
    public void NewsComesWithTheShips_UntilTheCable()
    {
        var d = TestData.Load();
        var sim = new Simulation(d, 1, "merchant");
        var s = sim.State;
        int ny = Link(d, "liverpool", "new_york"), road = Link(d, "birmingham", "london"), coal = Link(d, "newcastle", "london");
        Assert.Equal(1866, d.Links[ny].TelegraphYear);
        Assert.Equal(40 / 7, Transport.NewsLagWeeks(d, s, ny));       // a sailing packet's passage
        Assert.Equal(14 / 7, Transport.NewsLagWeeks(d, s, coal));     // colliers
        Assert.Equal(0, Transport.NewsLagWeeks(d, s, road));          // the mail coach outruns the waggons
        s.Tick = (long)(1866 - d.Economy.StartYear) * GameClock.DaysPerYear;
        Assert.Equal(0, Transport.NewsLagWeeks(d, s, ny));
        Assert.Equal(0, Transport.NewsLagWeeks(d, s, coal));
    }

    [Fact]
    public void Carriers_ActOnStaleNews_FromAFarMarket()
    {
        // A sudden glut of cloth in Newcastle is unknown in London for two weeks (news comes with the colliers): the
        // carriers keep shipping as before, then cut back.
        var d = TestData.Load();
        Simulation Run(bool glut, int weeks)
        {
            var sim = new Simulation(d, 2, "merchant");
            int nc = d.CityIndex("newcastle"), cloth = d.GoodIndex("cotton_cloth");
            // Newcastle starts short of cloth, so London ships it north; after four weeks a glut lands there (×80).
            sim.State.Stock[sim.State.Ix(nc, cloth)] /= 4;
            for (int w = 0; w < weeks; w++)
            {
                if (glut && w == 4) sim.State.Stock[sim.State.Ix(nc, cloth)] *= 80;
                sim.RunTicks(GameClock.DaysPerWeek);
            }
            return sim;
        }
        int link = Link(d, "newcastle", "london");
        long Flow(Simulation sim) => sim.State.CarrierFlow[(link * 2 + (d.Links[link].CityA == d.CityIndex("london") ? 0 : 1)) * sim.State.GoodCount + d.GoodIndex("cotton_cloth")];
        // Two weeks of stale news: the same flow as without the glut; in the third week the news is in and they stop.
        Assert.True(Flow(Run(false, 5)) > 0);
        Assert.Equal(Flow(Run(false, 5)), Flow(Run(true, 5)));
        Assert.Equal(Flow(Run(false, 6)), Flow(Run(true, 6)));
        Assert.True(Flow(Run(true, 7)) < Flow(Run(false, 7)));
    }

    [Fact]
    public void NewsHistory_IsHashed()
    {
        var sim = new Simulation(TestData.Load(), 3, "merchant");
        sim.RunTicks(30);
        string h = sim.StateHash();
        sim.State.StockHistory[5] += 1;
        Assert.NotEqual(h, sim.StateHash());
    }
}
