using IRGuild.Net;
using IRGuild.Sim.Commands;

namespace IRGuild.Sim.Tests;

/// <summary>
/// End to end through the Cloudflare relay (relay/, ADR-010). Needs a running relay: CI starts `wrangler dev` and sets
/// IRGUILD_RELAY_URL (e.g. http://127.0.0.1:8787). Without it these tests check only the offline pieces.
/// </summary>
public class RelayTests
{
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

    /// <summary>
    /// A relay started with a fake key and CLASSIFY_URL pointing at a mock Messages API on this machine
    /// (CI: a second `wrangler dev` with --var). The host's speech is labelled by the mock and lands in every copy.
    /// </summary>
    [Fact]
    public void Speeches_are_labelled_through_the_relay_classifier()
    {
        var url = Environment.GetEnvironmentVariable("IRGUILD_RELAY_CLASSIFY_URL");
        if (string.IsNullOrEmpty(url)) return;
        int port = int.TryParse(Environment.GetEnvironmentVariable("IRGUILD_CLASSIFY_MOCK_PORT"), out var p) ? p : 8899;
        using var mock = new System.Net.HttpListener();
        mock.Prefixes.Add($"http://127.0.0.1:{port}/");
        mock.Start();
        string? asked = null;
        _ = Task.Run(() =>
        {
            while (mock.IsListening)
            {
                System.Net.HttpListenerContext ctx;
                try { ctx = mock.GetContext(); } catch (Exception) { return; }
                asked = new StreamReader(ctx.Request.InputStream).ReadToEnd();
                var labels = """{"addressees":["radicals"],"frames":["bread_price"],"claims":[{"kind":"bread","value":1300}],"flags":[]}""";
                var body = System.Text.Json.JsonSerializer.Serialize(new { stop_reason = "end_turn", content = new[] { new { type = "text", text = labels } } });
                var bytes = System.Text.Encoding.UTF8.GetBytes(body);
                ctx.Response.ContentType = "application/json";
                ctx.Response.OutputStream.Write(bytes);
                ctx.Response.Close();
            }
        });

        var (host, gs) = LockstepDebateTests.DebateMatch(url);
        try
        {
            Assert.True(host.CanClassifySpeech);
            Assert.All(gs, g => Assert.True(g.CanClassifySpeech));
            LockstepDebateTests.ToSpeeches(host, gs);
            gs[1].Speak("The bread of the poor costs a third more than it did; reform or riot.");
            Until(() => host.Sim!.CommandLog.OfType<IRGuild.Sim.Politics.DebateSpeechCommand>().Any(), () => host.Poll(), 30000);
            var cmd = host.Sim!.CommandLog.OfType<IRGuild.Sim.Politics.DebateSpeechCommand>().Single();
            Assert.Equal("Brunel", cmd.Firm);
            Assert.Equal(new[] { "bread_price" }, cmd.Labels.Frames);
            Assert.Equal(1300, cmd.Labels.Claims.Single().Value);
            Assert.Contains("reform or riot", asked);
            Assert.Contains("json_schema", asked);
            LockstepDebateTests.Sync(host, gs);
            foreach (var g in gs) Assert.Equal(host.Sim.StateHash(), g.Sim!.StateHash());
        }
        finally { LockstepPeer.TestSetup = null; host.Dispose(); foreach (var g in gs) g.Dispose(); mock.Stop(); }
    }
}
