using IRGuild.Net;

namespace IRGuild.Sim.Tests;

/// <summary>The multiplayer lobby (protocol 9): nicknames, house names, colours, per-seat starts, ready flags, match options.</summary>
public class LockstepLobbyTests
{
    private static void Until(Func<bool> cond, Action pump, int ms = 10000, Func<string>? onTimeout = null)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (!cond())
        {
            pump();
            if (sw.ElapsedMilliseconds > ms) throw new TimeoutException("condition not reached " + onTimeout?.Invoke());
            Thread.Sleep(2);
        }
    }

    private static (LockstepHost host, List<LockstepGuest> guests, List<string> notices) Lobby(params string[] names)
    {
        var data = TestData.Load();
        var host = new LockstepHost(data, "Cem", port: 0);
        var gs = new List<LockstepGuest>();
        var notices = new List<string>();
        foreach (var n in names)
        {
            var g = LockstepGuest.Connect(data, "127.0.0.1:" + host.Port, n, timeoutMs: 5000);
            g.Notice += notices.Add;
            gs.Add(g);
            int want = gs.Count + 1;
            Until(() => g.MySeat > 0 && host.Seats.Count == want, () => { host.Poll(); foreach (var x in gs) x.Poll(); });
        }
        Settle(host, gs);
        return (host, gs, notices);
    }

    private static void Settle(LockstepHost host, List<LockstepGuest> gs) =>
        Until(() => gs.All(g => g.Seats.SequenceEqual(host.Seats) && g.StartOption == host.StartOption
                                && g.AiHouses == host.AiHouses && g.AiDifficulty == host.AiDifficulty && g.InteractiveDebates == host.InteractiveDebates),
            () => { host.Poll(); foreach (var g in gs) g.Poll(); }, onTimeout: () =>
                string.Join(" | ", gs.Select(g => $"{string.Join(",", g.Seats)} start={g.StartOption}")) + " HOST " + string.Join(",", host.Seats) + " start=" + host.StartOption);

    [Fact]
    public void Joiners_get_distinct_names_and_colours()
    {
        var (host, gs, _) = Lobby("Ada", "ada", "Brunel");
        using var _h = host;
        Assert.Equal(new[] { "Cem", "Ada", "ada 2", "Brunel" }, host.Seats.Select(s => s.Name));
        Assert.Equal(4, host.Seats.Select(s => s.Colour).Distinct().Count());
        Assert.All(host.Seats, s => Assert.Contains(s.Colour, Wire.HouseColours));
        Assert.True(host.Seats[0].Ready);
        Assert.False(host.AllReady);
        foreach (var g in gs) g.Dispose();
    }

    [Fact]
    public void A_guest_renames_itself_names_its_house_and_picks_a_colour()
    {
        var (host, gs, notices) = Lobby("Ada", "Brunel");
        using var _h = host;
        var ada = gs[0];
        ada.EditSeat(name: "Ada L", house: "Lovelace & Daughters", colour: "rose");
        Until(() => host.Seats[1].Name == "Ada L", () => { host.Poll(); ada.Poll(); });
        Settle(host, gs);
        var seat = ada.Mine!;
        Assert.Equal("Lovelace & Daughters", seat.House);
        Assert.Equal("Lovelace & Daughters", seat.FirmId); // the firm is named after the house
        Assert.Equal("rose", seat.Colour);

        // Taken name and taken colour are refused with a notice; the seat is unchanged.
        gs[1].EditSeat(name: "ada l");
        gs[1].EditSeat(colour: "rose");
        Until(() => notices.Count >= 2, () => { host.Poll(); foreach (var g in gs) g.Poll(); });
        Assert.Contains(notices, n => n.Contains("already called"));
        Assert.Contains(notices, n => n.Contains("has that colour"));
        Assert.Equal("Brunel", host.Seats[2].Name);

        // Clearing the house name gives the firm back the nickname.
        ada.EditSeat(house: "");
        Until(() => host.Seats[1].House is null, () => { host.Poll(); ada.Poll(); });
        Assert.Equal("Ada L", host.Seats[1].FirmId);
        foreach (var g in gs) g.Dispose();
    }

    [Fact]
    public void Ready_flags_clear_on_edits_and_on_new_match_options()
    {
        var (host, gs, _) = Lobby("Ada", "Brunel");
        using var _h = host;
        foreach (var g in gs) g.SetReady(true);
        Until(() => host.AllReady, () => { host.Poll(); foreach (var g in gs) g.Poll(); });
        Settle(host, gs);
        Assert.All(gs, g => Assert.True(g.Mine!.Ready));

        gs[0].EditSeat(colour: Wire.HouseColours.First(c => host.Seats.All(s => s.Colour != c)));
        Until(() => !host.AllReady, () => { host.Poll(); foreach (var g in gs) g.Poll(); });
        Assert.False(host.Seats[1].Ready);
        Assert.True(host.Seats[2].Ready);

        var other = TestData.Load().Scenario;
        string start = other.StartOptions[^1].Id;
        Assert.Null(host.SetMatchOptions(start: start, debates: true, aiHouses: 2, aiDifficulty: other.AiDifficulties[^1].Id));
        Settle(host, gs);
        Assert.All(host.Seats.Where(s => s.Seat != 0), s => Assert.False(s.Ready));
        Assert.All(gs, g => Assert.Equal(start, g.StartOption));
        Assert.All(gs, g => Assert.Equal(2, g.AiHouses));
        Assert.All(gs, g => Assert.True(g.InteractiveDebates));
        Assert.NotNull(host.SetMatchOptions(start: "no-such-start"));
        foreach (var g in gs) g.Dispose();
    }

    [Fact]
    public void The_match_starts_with_the_lobby_options_houses_and_each_seats_start_and_stays_in_sync()
    {
        var (host, gs, _) = Lobby("Ada", "Brunel");
        using var _h = host;
        var scen = TestData.Load().Scenario;
        Assert.True(scen.StartOptions.Length >= 2, "needs two start presets");
        string a = scen.StartOptions[0].Id, b = scen.StartOptions[1].Id;
        host.SetMatchOptions(start: a, aiHouses: 1);
        Assert.Null(host.EditMySeat(host.Seats[0] with { House = "Kozanoglu Brothers" }));
        gs[0].EditSeat(house: "Lovelace & Daughters", start: b);
        Until(() => host.Seats[1].Start == b, () => { host.Poll(); foreach (var g in gs) g.Poll(); });
        Settle(host, gs);

        host.StartMatch(11);
        Until(() => gs.All(g => g.Started), () => { foreach (var g in gs) g.Poll(); });
        var sim = host.Sim!;
        Assert.Equal(new[] { "Kozanoglu Brothers", "Lovelace & Daughters", "Brunel" },
            host.Seats.Select(s => s.FirmId));
        var lov = sim.State.Firms.Single(f => f.Id == "Lovelace & Daughters");
        var cem = sim.State.Firms.Single(f => f.Id == "Kozanoglu Brothers");
        Assert.Equal(scen.StartOptions[1].HomeCity, lov.HomeCity);
        Assert.Equal(scen.StartOptions[0].HomeCity, cem.HomeCity);

        for (int i = 0; i < Simulation.TicksPerMonth + 2; i++) host.StepOnce();
        Until(() => gs.All(g => g.Sim!.Tick == sim.Tick), () => { host.Poll(); foreach (var g in gs) g.Poll(); });
        Assert.All(gs, g => Assert.Equal(sim.StateHash(), g.Sim!.StateHash()));
        Assert.Null(host.Desync);

        // Edits after the start are ignored.
        gs[0].EditSeat(name: "Late");
        Assert.NotNull(host.EditMySeat(host.Seats[0] with { Name = "Late" }));
        foreach (var g in gs) g.Dispose();
    }
}
