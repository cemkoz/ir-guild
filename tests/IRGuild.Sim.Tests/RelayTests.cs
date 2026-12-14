using IRGuild.Net;
using IRGuild.Sim.Commands;

namespace IRGuild.Sim.Tests;

/// <summary>
/// End to end through the Cloudflare relay (relay/, ADR-010). Needs a running relay: CI starts `wrangler dev` and sets
/// IRGUILD_RELAY_URL (e.g. http://127.0.0.1:8787). Without it these tests check only the offline pieces.
/// </summary>
public class RelayTests
{
    private readonly Xunit.Abstractions.ITestOutputHelper _out;
    public RelayTests(Xunit.Abstractions.ITestOutputHelper output) { _out = output; }

    private static readonly string? Url = Environment.GetEnvironmentVariable("IRGUILD_RELAY_URL");

    private static void Until(Func<bool> cond, Action pump, int ms = 15000)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (!cond())
        {
            pump();
            if (sw.ElapsedMilliseconds > ms) throw new TimeoutException("condition not reached");
            Thread.Sleep(5);
        }
    }

    [Theory]
    [InlineData("MILL-4821", true)]
    [InlineData("mill-4821", true)]
    [InlineData("127.0.0.1", false)]
    [InlineData("192.168.1.2:7777", false)]
    [InlineData("my-host", false)]
    public void Room_codes_are_told_apart_from_addresses(string s, bool code) => Assert.Equal(code, Relay.IsRoomCode(s));

    [Fact]
    public async Task Two_guests_by_room_code_and_one_by_ip_stay_in_sync()
    {
        if (string.IsNullOrEmpty(Url)) return; // offline run: covered by the CI relay job
        var data = TestData.Load();
        using var host = new LockstepHost(data, "Cem", port: 0, relayUrl: Url);
        Assert.True(Relay.IsRoomCode(host.RoomCode!));
        using (var http = new HttpClient())
        {
            var status = await http.GetStringAsync(Url!.TrimEnd('/') + "/status");
            Assert.Matches("\"rooms\":[1-9]", status); // this room counts as active
        }
        var a = LockstepGuest.Connect(data, host.RoomCode!.ToLowerInvariant(), "Ada", Url);
        var b = LockstepGuest.Connect(data, host.RoomCode!, "Brunel", Url);
        var c = LockstepGuest.Connect(data, "127.0.0.1:" + host.Port, "Coke", Url);
        var guests = new[] { a, b, c };
        Until(() => host.Seats.Count == 4 && guests.All(g => g.MySeat > 0), () => { host.Poll(); foreach (var g in guests) g.Poll(); });
        host.StartMatch(5, data.Scenario.StartOptions[0].Id);
        Until(() => guests.All(g => g.Started), () => { foreach (var g in guests) g.Poll(); });

        var city = data.Cities[0].Id; var good = data.Goods[0].Id;
        a.Submit(new BuyCommand(0, "Ada", city, good, 2));
        b.Submit(new BuyCommand(0, "Brunel", city, good, 3));
        Until(() => host.Sim!.CommandLog.Count == 2, () => host.Poll());
        for (int i = 0; i < 2 * Simulation.TicksPerMonth; i++) host.StepOnce();
        Until(() => guests.All(g => g.Sim!.Tick == host.Sim!.Tick), () => { host.Poll(); foreach (var g in guests) g.Poll(); });
        Thread.Sleep(300);
        host.Poll();
        foreach (var g in guests) Assert.Equal(host.Sim!.StateHash(), g.Sim!.StateHash());
        Assert.Null(host.Desync);

        b.Dispose();
        Until(() => host.Seats.Count == 4 && host.Sim!.Tick > 0, () => host.Poll()); // seats persist after start
        foreach (var g in guests) g.Dispose();
    }

    [Fact]
    public void Unknown_room_is_refused()
    {
        if (string.IsNullOrEmpty(Url)) return;
        Assert.Throws<IOException>(() => LockstepGuest.Connect(TestData.Load(), "NOPE-0000", "X", Url));
    }

    [Fact]
    public void Guests_learn_when_the_host_leaves()
    {
        if (string.IsNullOrEmpty(Url)) return;
        var data = TestData.Load();
        var host = new LockstepHost(data, "Cem", port: null, relayUrl: Url);
        var g = LockstepGuest.Connect(data, host.RoomCode!, "Ada", Url);
        Until(() => g.MySeat > 0, () => { host.Poll(); g.Poll(); });
        host.Dispose();
        Until(() => g.Disconnected, () => g.Poll());
        g.Dispose();
    }

    /// <summary>The multiplayer soak (every command type, debates, hot-join, save/resume) through the relay.</summary>
    [Fact]
    public void Soak_through_the_relay()
    {
        if (string.IsNullOrEmpty(Url)) return;
        new LockstepSoakTests(_out).Soak(1, Url, seed: 19);
    }

    /// <summary>A long match's journal is far bigger than one relay frame (256 KB): a hot-joiner must still get all of it.</summary>
    [Fact]
    public void A_hot_joiner_gets_a_journal_bigger_than_a_relay_frame()
    {
        if (string.IsNullOrEmpty(Url)) return;
        var data = TestData.Load();
        using var host = new LockstepHost(data, "Cem", port: null, relayUrl: Url);
        var ada = LockstepGuest.Connect(data, host.RoomCode!, "Ada", Url, timeoutMs: 8000);
        Until(() => ada.MySeat > 0 && host.Seats.Count == 2, () => { host.Poll(); ada.Poll(); });
        host.StartMatch(5, data.Scenario.StartOptions[0].Id);
        Until(() => ada.Started, () => { host.Poll(); ada.Poll(); });
        string city = data.Cities[0].Id, good = data.Goods[0].Id;
        for (int i = 0; i < 4000; i++)
        {
            host.Submit(new BuyCommand(0, "Cem", city, good, i % 3));
            if (i % 40 == 0) { host.Poll(); host.StepOnce(); }
        }
        host.Poll();
        ada.Dispose();
        Until(() => host.ConnectedSeats == 1, () => host.Poll());
        Assert.True(Wire.Encode(new NetMessage { T = "resume", Ops = host.Journal.ToArray() }).Length > 256 * 1024);
        using var back = LockstepGuest.Connect(data, host.RoomCode!, "Ada", Url, timeoutMs: 8000);
        Until(() => back.Started && back.Sim!.Tick == host.Sim!.Tick && back.Sim.CommandLog.Count == host.Sim.CommandLog.Count,
            () => { host.Poll(); back.Poll(); }, 60000);
        Assert.Equal(host.Sim!.StateHash(), back.Sim!.StateHash());
    }
}
