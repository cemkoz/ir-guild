using IRGuild.Net;

namespace IRGuild.Sim.Tests;

/// <summary>Custom family starts (ADR-032): preset + home town + head's main expertise.</summary>
public class StartSpecTests
{
    private static readonly Data.GameData D = TestData.Load();

    private static Simulation Sim(string start, ulong seed = 3) => new(D, seed, start, aiHouses: 0);

    private static World.Firm Player(Simulation s) => s.State.Firms.First(f => f.IsPlayer);

    private static decimal KnowHow(Simulation s, int firm, string industry, bool head = true)
    {
        var fam = s.State.Dynasty.Families.First(f => f.Firm == firm);
        int i = D.Dynasty!.IndustryIndex(industry);
        return head ? s.State.Dynasty.People[fam.Head].KnowHow[i].ToDecimal()
            : s.State.Dynasty.People.Where(p => p.Family == fam.Index).Sum(p => p.KnowHow[i].ToDecimal());
    }

    [Fact]
    public void Wire_form_round_trips_and_drops_the_presets_own_choices()
    {
        Assert.Equal("gentry/newcastle/mining", StartSpec.Parse("gentry/newcastle/mining").ToString());
        Assert.Equal("merchant//trade", StartSpec.Parse(" merchant / / trade ").ToString());
        Assert.Equal("merchant", StartSpec.Parse("merchant/manchester/textiles").Canonical(D).ToString());
        Assert.Equal("merchant/london", StartSpec.Parse("merchant/london/textiles").Canonical(D).ToString());
        var (town, exp) = StartSpec.PresetDefaults(D, "gentry");
        Assert.Equal(("birmingham", "agriculture"), (town, exp));
    }

    [Fact]
    public void Bare_preset_and_spelled_out_defaults_build_the_same_world()
    {
        Assert.Equal(Sim("gentry").StateHash(), Sim("gentry/birmingham/agriculture").StateHash());
        Assert.Equal("gentry", Sim("gentry/birmingham/agriculture").StartOptionId);
    }

    [Fact]
    public void Unknown_ids_and_overseas_ports_are_rejected()
    {
        Assert.Throws<ArgumentException>(() => Sim("squire"));
        Assert.Throws<ArgumentException>(() => Sim("merchant/atlantis"));
        Assert.Throws<ArgumentException>(() => Sim("merchant/new_york"));
        Assert.Throws<ArgumentException>(() => Sim("merchant//alchemy"));
        Assert.Throws<ArgumentException>(() => Sim("merchant/a/b/c"));
    }

    [Fact]
    public void Home_town_moves_the_firm_and_its_works_and_refunds_works_the_town_cannot_hold()
    {
        var b = Sim("gentry");
        var l = Sim("gentry/london");
        int london = D.CityIndex("london");
        Assert.Equal(london, Player(l).HomeCity);
        var works = l.State.Buildings.Where(x => x.Firm == Player(l).Index).ToList();
        // London has no coal: the farm moves, the coal pit is paid out at its build cost.
        Assert.Single(works);
        Assert.Equal("farm", D.BuildingTypes[works[0].Type].Id);
        Assert.Equal(london, works[0].City);
        long pit = D.BuildingTypes.First(t => t.Id == "coal_pit").BuildCostFarthings;
        Assert.Equal(Player(b).Cash + pit, Player(l).Cash);

        var n = Sim("gentry/newcastle"); // coal and grain: both works move
        Assert.Equal(2, n.State.Buildings.Count(x => x.Firm == Player(n).Index && x.City == D.CityIndex("newcastle")));
        Assert.Equal(Player(b).Cash, Player(n).Cash);
    }

    [Fact]
    public void Expertise_swaps_levels_so_the_familys_total_skill_is_unchanged()
    {
        var b = Sim("merchant");
        var m = Sim("merchant//iron");
        int p = Player(m).Index;
        Assert.Equal(KnowHow(b, p, "textiles"), KnowHow(m, p, "iron"));
        Assert.Equal(0m, KnowHow(m, p, "textiles"));
        Assert.Equal(KnowHow(b, p, "trade"), KnowHow(m, p, "trade"));
        Assert.Equal(KnowHow(b, p, "textiles", head: false), KnowHow(m, p, "iron", head: false)); // children follow the head's trade

        var t = Sim("merchant//trade"); // second skill becomes the main one: the two levels change places
        Assert.Equal(KnowHow(b, p, "textiles"), KnowHow(t, p, "trade"));
        Assert.Equal(KnowHow(b, p, "trade"), KnowHow(t, p, "textiles"));
    }

    [Fact]
    public void Custom_starts_are_deterministic()
    {
        Assert.Equal(Sim("gentry/sheffield/metalwares", 11).StateHash(), Sim("gentry/sheffield/metalwares", 11).StateHash());
        Assert.NotEqual(Sim("gentry", 11).StateHash(), Sim("gentry/sheffield/metalwares", 11).StateHash());
    }

    [Fact]
    public void External_firms_take_their_own_starts()
    {
        var s = new Simulation(D, 5, "merchant", withPlayer: false, externalFirms: new[] { "Cem", "Ada" }, aiHouses: 0,
            externalStarts: new string?[] { null, "gentry/liverpool/trade" });
        var cem = s.State.Firms.First(f => f.Id == "Cem");
        var ada = s.State.Firms.First(f => f.Id == "Ada");
        Assert.Equal(D.CityIndex("manchester"), cem.HomeCity);
        Assert.Equal(D.CityIndex("liverpool"), ada.HomeCity);
        Assert.Equal(Dynasty.SocialClass.Gentry, s.State.Dynasty.Families.First(f => f.Firm == ada.Index).Class);
        Assert.True(KnowHow(s, ada.Index, "trade") > 0.5m);
        Assert.Throws<ArgumentException>(() => new Simulation(D, 5, "merchant", withPlayer: false, externalFirms: new[] { "Cem" },
            externalStarts: new string?[] { null, null }));
    }

    [Fact]
    public void Each_multiplayer_seat_picks_its_own_family_and_peers_stay_identical()
    {
        var host = new LockstepHost(D, "Cem", port: 0);
        using var _h = host;
        var g = LockstepGuest.Connect(D, "127.0.0.1:" + host.Port, "Ada", timeoutMs: 5000);
        using var _g = g;
        Pump(() => g.MySeat > 0 && host.Seats.Count == 2, host, g);
        host.ChooseStart("gentry/newcastle/mining");
        g.ChooseStart("merchant/london/trade");
        Pump(() => host.Seats.All(s => s.Start != null), host, g);
        Assert.Equal("gentry/newcastle/mining", host.Seats[0].Start);
        Assert.Equal("merchant/london/trade", host.Seats[1].Start);
        g.ChooseStart("merchant/atlantis"); // rejected: the seat keeps its choice
        host.StartMatch(7, "merchant");
        Pump(() => g.Started, host, g);
        Assert.Equal(D.CityIndex("london"), g.Sim!.State.Firms.First(f => f.Id == g.MyFirm).HomeCity);
        Assert.Equal(D.CityIndex("newcastle"), host.Sim!.State.Firms.First(f => f.Id == host.MyFirm).HomeCity);
        Assert.Equal(host.Sim.StateHash(), g.Sim.StateHash());
    }

    private static void Pump(Func<bool> cond, LockstepHost h, LockstepGuest g)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (!cond())
        {
            h.Poll(); g.Poll();
            if (sw.ElapsedMilliseconds > 10000) throw new TimeoutException("condition not reached");
            Thread.Sleep(2);
        }
    }
}
