using IRGuild.Net;
using IRGuild.Sim.Commands;

namespace IRGuild.Sim.Tests;

/// <summary>Lockstep over real loopback TCP: a host and guests (bots) stay bit-identical; desyncs are caught.</summary>
public class LockstepTests
{
    private static void Until(Func<bool> cond, Action pump, int ms = 10000)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (!cond())
        {
            pump();
            if (sw.ElapsedMilliseconds > ms) throw new TimeoutException("condition not reached");
            Thread.Sleep(2);
        }
    }

    private static (LockstepHost host, List<LockstepGuest> guests) Match(int guests, ulong seed = 7, int? aiHouses = null, string? aiDifficulty = null)
    {
        var data = TestData.Load();
        var host = new LockstepHost(data, "Cem", port: 0);
        var gs = new List<LockstepGuest>();
        for (int i = 0; i < guests; i++)
        {
            var g = LockstepGuest.Connect(data, "127.0.0.1:" + host.Port, "Bot" + i, timeoutMs: 5000);
            gs.Add(g);
            Until(() => g.MySeat > 0 && host.Seats.Count == i + 2, () => { host.Poll(); g.Poll(); });
        }
        host.StartMatch(seed, data.Scenario.StartOptions[0].Id, aiHouses: aiHouses, aiDifficulty: aiDifficulty);
        Until(() => gs.All(g => g.Started), () => { foreach (var g in gs) g.Poll(); });
        return (host, gs);
    }

    [Fact]
    public void Guests_follow_host_bit_identically_with_orders_from_every_seat()
    {
        var (host, guests) = Match(2);
        using var _h = host;
        Assert.Equal(new[] { "Cem", "Bot0", "Bot1" }, host.Seats.Select(s => s.FirmId).ToArray());
        Assert.Equal("Bot1", guests[1].MyFirm);
        var city = host.Sim!.Data.Cities[0].Id;
        var good = host.Sim.Data.Goods[0].Id;

        for (int day = 0; day < 3 * Simulation.TicksPerMonth; day++)
        {
            if (day % 9 == 0)
            {
                host.Submit(new BuyCommand(0, "Cem", city, good, 5));
                guests[0].Submit(new BuyCommand(0, "Bot0", city, good, 3));
                guests[1].Submit(new BuyCommand(0, "Bot1", city, good, 1));
                guests[1].Submit(new BuyCommand(0, "Cem", city, good, 1000)); // not their firm: dropped
                Thread.Sleep(5);
            }
            host.StepOnce();
        }
        Until(() => guests.All(g => g.Sim!.Tick == host.Sim.Tick), () => { host.Poll(); foreach (var g in guests) g.Poll(); });
        Until(() => true, () => { }); // drain
        host.Poll();
        string h = host.Sim.StateHash();
        foreach (var g in guests) Assert.Equal(h, g.Sim!.StateHash());
        Assert.Null(host.Desync);
        Assert.True(host.Sim.CommandLog.Count > 0);
        Assert.DoesNotContain(host.Sim.CommandLog, c => c is BuyCommand b && b.Quantity == 1000);
        foreach (var g in guests) g.Dispose();
    }

    [Fact]
    public void A_human_house_can_bring_a_burden_bill_against_another_human_house()
    {
        var (host, guests) = Match(1, seed: 11);
        using var _h = host;
        host.Submit(new IRGuild.Sim.Politics.ProposeBillCommand(0, "Cem", "burden", TargetFirm: "Bot0", Permille: 20));
        Until(() => host.Sim!.CommandLog.Count == 1, () => host.Poll());
        for (int i = 0; i < 2 * Simulation.TicksPerMonth; i++) host.StepOnce();
        Until(() => guests[0].Sim!.Tick == host.Sim!.Tick, () => { host.Poll(); guests[0].Poll(); });
        host.Poll();
        var bill = host.Sim!.State.Politics.Acts.Single(a => a.Kind == IRGuild.Sim.Politics.ActKind.Bill);
        Assert.Equal("Bot0", host.Sim.State.Firms[bill.TargetFirm].Id);
        Assert.Equal(host.Sim.StateHash(), guests[0].Sim!.StateHash());
        Assert.Null(host.Desync);
        guests[0].Dispose();
    }

    [Fact]
    public void Lockstep_matches_an_offline_replay_of_the_command_log()
    {
        var (host, guests) = Match(1, seed: 99);
        using var _h = host;
        var city = host.Sim!.Data.Cities[1].Id;
        var good = host.Sim.Data.Goods[1].Id;
        guests[0].Submit(new BuyCommand(0, "Bot0", city, good, 4));
        Until(() => host.Sim.CommandLog.Count == 1, () => host.Poll());
        for (int i = 0; i < 40; i++) host.StepOnce();

        var replay = LockstepPeer.CreateSimulation(host.Sim.Data, 99, host.StartOption!, host.Seats);
        foreach (var c in host.Sim.CommandLog) replay.Enqueue(c);
        replay.RunTicks(40);
        Assert.Equal(host.Sim.StateHash(), replay.StateHash());
        guests[0].Dispose();
    }

    [Fact]
    public void Host_flags_a_guest_whose_world_diverges()
    {
        var (host, guests) = Match(1);
        using var _h = host;
        var g = guests[0];
        // Corrupt the guest's copy behind the protocol's back: a local-only order.
        var city = g.Sim!.Data.Cities[0].Id;
        g.Sim.Execute(new AdjustStockCommand(g.Sim.Tick, city, g.Sim.Data.Goods[0].Id, 12345));
        for (int i = 0; i < Simulation.TicksPerMonth; i++) host.StepOnce();
        Until(() => host.Desync != null && g.Desync != null, () => { g.Poll(); host.Poll(); });
        Assert.Contains("Bot0", host.Desync);
        g.Dispose();
    }

    [Fact]
    public void Commands_round_trip_on_the_wire()
    {
        var m = new NetMessage { T = "exec", Cmd = new BuildCommand(12, "Cem", "manchester", "weaving_shed", "riverside-2") };
        var back = Wire.Decode(Wire.Encode(m))!;
        Assert.Equal(m.Cmd, back.Cmd);
        Assert.Equal("Cem", Wire.FirmOf(back.Cmd!));
    }

    [Fact]
    public void A_guest_on_another_build_is_told_which_build_to_get()
    {
        var data = TestData.Load();
        using var host = new LockstepHost(data, "Cem", port: 0);
        using var conn = new TcpConnection(new System.Net.Sockets.TcpClient("127.0.0.1", host.Port));
        conn.Send(new NetMessage { T = "hello", Protocol = Wire.ProtocolVersion, Name = "Old", Build = "21", DataHash = Wire.DataHash(data) });
        Until(() => conn.Inbox.TryPeek(out _), () => host.Poll());
        conn.Inbox.TryDequeue(out var m);
        Assert.Equal("reject", m!.T);
        Assert.Contains("build dev", m.Text);
        Assert.Contains("build 21", m.Text);
        Assert.Single(host.Seats);
    }

    [Fact]
    public void A_dropped_player_rejoins_a_running_game_and_stays_in_sync()
    {
        var (host, guests) = Match(2, seed: 11);
        using var _h = host;
        var data = host.Sim!.Data;
        var city = data.Cities[0].Id; var good = data.Goods[0].Id;
        guests[0].Submit(new BuyCommand(0, "Bot0", city, good, 2));
        for (int i = 0; i < 40; i++) host.StepOnce();
        guests[1].Dispose(); // Bot1 drops
        Until(() => host.ConnectedSeats == 2, () => { host.Poll(); guests[0].Poll(); });
        for (int i = 0; i < 30; i++) host.StepOnce();

        var back = LockstepGuest.Connect(data, "127.0.0.1:" + host.Port, "bot1", timeoutMs: 5000); // name match is case-insensitive
        Until(() => back.Started, () => { host.Poll(); back.Poll(); });
        Assert.Equal("Bot1", back.MyFirm);
        back.Submit(new BuyCommand(0, "Bot1", city, good, 1));
        Thread.Sleep(20);
        for (int i = 0; i < 2 * Simulation.TicksPerMonth; i++) host.StepOnce();
        Until(() => back.Sim!.Tick == host.Sim.Tick && guests[0].Sim!.Tick == host.Sim.Tick,
            () => { host.Poll(); back.Poll(); guests[0].Poll(); });
        Thread.Sleep(200); host.Poll();
        Assert.Equal(host.Sim.StateHash(), back.Sim!.StateHash());
        Assert.Equal(host.Sim.StateHash(), guests[0].Sim!.StateHash());
        Assert.Null(host.Desync);
        Assert.Contains(host.Sim.CommandLog, c => c is BuyCommand { Firm: "Bot1" });

        // A stranger can't join when every seat is connected.
        var extra = LockstepGuest.Connect(data, "127.0.0.1:" + host.Port, "Zed", timeoutMs: 5000);
        Until(() => extra.Disconnected, () => { host.Poll(); extra.Poll(); });
        Assert.Contains("every seat", extra.RejectReason);
        back.Dispose(); guests[0].Dispose(); extra.Dispose();
    }

    [Fact]
    public void The_hosts_AI_house_count_reaches_guests_and_hot_joiners()
    {
        var (host, guests) = Match(1, seed: 23, aiHouses: 7, aiDifficulty: "hard");
        using var _h = host;
        var data = host.Sim!.Data;
        Assert.Equal(7, guests[0].AiHouses);
        Assert.Equal("hard", guests[0].AiDifficulty);
        Assert.Equal("hard", guests[0].Sim!.AiDifficultyId);
        Assert.Equal(7, host.Sim.Snapshot().Firms.Count(f => f.IsAi));
        Assert.Equal(7, guests[0].Sim!.Snapshot().Firms.Count(f => f.IsAi));
        for (int i = 0; i < 3 * Simulation.TicksPerMonth; i++) host.StepOnce();
        guests[0].Dispose();
        Until(() => host.ConnectedSeats == 1, () => host.Poll());
        var back = LockstepGuest.Connect(data, "127.0.0.1:" + host.Port, "Bot0", timeoutMs: 5000);
        Until(() => back.Started, () => { host.Poll(); back.Poll(); });
        Assert.Equal(7, back.AiHouses);
        Assert.Equal("hard", back.Sim!.AiDifficultyId);
        for (int i = 0; i < Simulation.TicksPerMonth; i++) host.StepOnce();
        Until(() => back.Sim!.Tick == host.Sim.Tick, () => { host.Poll(); back.Poll(); });
        Thread.Sleep(200); host.Poll();
        Assert.Equal(host.Sim.StateHash(), back.Sim!.StateHash());
        Assert.Null(host.Desync);
        back.Dispose();
    }
}
