using IRGuild.Net;
using IRGuild.Sim.Commands;
using IRGuild.Sim.Data;
using Xunit.Abstractions;

namespace IRGuild.Sim.Tests;

/// <summary>A guest whose world drifts is rebuilt from the host's record and play goes on; persistent drift still stops the match.</summary>
public class LockstepResyncTests
{
    private readonly ITestOutputHelper _out;
    public LockstepResyncTests(ITestOutputHelper output) { _out = output; }

    private static void Until(Func<bool> cond, Action pump, int ms = 60000)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (!cond())
        {
            pump();
            if (sw.ElapsedMilliseconds > ms) throw new TimeoutException("condition not reached");
            Thread.Sleep(1);
        }
    }

    private static (LockstepHost, LockstepGuest[]) Match(GameData data)
    {
        var host = new LockstepHost(data, "Cem", port: 0);
        var gs = new[] { LockstepGuest.Connect(data, "127.0.0.1:" + host.Port, "Ada", timeoutMs: 5000),
                         LockstepGuest.Connect(data, "127.0.0.1:" + host.Port, "Brunel", timeoutMs: 5000) };
        Until(() => host.Seats.Count == 3 && gs.All(g => g.MySeat > 0), () => { host.Poll(); foreach (var g in gs) g.Poll(); });
        host.StartMatch(9, data.Scenario.StartOptions[0].Id, aiHouses: 2);
        Until(() => gs.All(g => g.Started), () => { foreach (var g in gs) g.Poll(); });
        return (host, gs);
    }

    private static void Month(LockstepHost host, LockstepGuest[] gs, string city, string good)
    {
        host.Submit(new BuyCommand(0, "Cem", city, good, 3));
        gs[0].Submit(new BuyCommand(0, "Ada", city, good, 2));
        Thread.Sleep(5);
        host.Poll();
        for (int i = 0; i < Simulation.TicksPerMonth; i++) host.StepOnce();
        foreach (var g in gs) g.Poll();
        Thread.Sleep(20);
        host.Poll(); // hashes in
    }

    private static void InStep(LockstepHost host, LockstepGuest[] gs) =>
        Until(() => { host.Poll(); foreach (var g in gs) g.Poll(); return gs.All(g => g.Sim!.Tick == host.Sim!.Tick && g.Sim.CommandLog.Count == host.Sim.CommandLog.Count); }, () => { });

    /// <summary>Corrupts a guest's world the way a bug would: something outside the command stream changes its state.</summary>
    private static void Drift(LockstepGuest g) => g.Sim!.State.Firms.First(f => f.Id == g.MyFirm).Cash += 1;

    [Fact]
    public void A_drifted_guest_is_rebuilt_and_the_match_goes_on_in_sync()
    {
        var data = TestData.Load();
        var (host, gs) = Match(data);
        try
        {
            string city = data.Cities[0].Id, good = data.Goods[0].Id;
            for (int m = 0; m < 3; m++) Month(host, gs, city, good);
            InStep(host, gs);

            Drift(gs[1]);
            Month(host, gs, city, good); // month-start hash disagrees → host resyncs Brunel only
            Until(() => gs[1].Resyncs == 1, () => { host.Poll(); foreach (var g in gs) g.Poll(); });
            Assert.Equal(1, host.ResyncCount(2));
            Assert.Equal(0, gs[0].Resyncs);

            for (int m = 0; m < 3; m++) Month(host, gs, city, good);
            InStep(host, gs);
            foreach (var g in gs) Assert.Equal(host.Sim!.StateHash(), g.Sim!.StateHash());
            Assert.Null(host.Desync);
            Assert.All(gs, g => Assert.Null(g.Desync));
        }
        finally { host.Dispose(); foreach (var g in gs) g.Dispose(); }
    }

    [Fact]
    public void A_guest_that_keeps_drifting_stops_the_match_after_three_resyncs()
    {
        var data = TestData.Load();
        var (host, gs) = Match(data);
        try
        {
            string city = data.Cities[0].Id, good = data.Goods[0].Id;
            Month(host, gs, city, good);
            InStep(host, gs);
            for (int k = 1; k <= LockstepHost.MaxResyncsPerSeat; k++)
            {
                Drift(gs[0]);
                Month(host, gs, city, good);
                int want = k;
                Until(() => gs[0].Resyncs == want, () => { host.Poll(); foreach (var g in gs) g.Poll(); });
            }
            Assert.Null(host.Desync);
            Drift(gs[0]);
            Month(host, gs, city, good);
            Until(() => host.Desync != null && gs.All(g => g.Desync != null), () => { host.Poll(); foreach (var g in gs) g.Poll(); });
            Assert.Contains("even after 3 resyncs", host.Desync);
        }
        finally { host.Dispose(); foreach (var g in gs) g.Dispose(); }
    }

    /// <summary>What a resync costs: the drifted player's pause while it replays the match. Others keep playing.</summary>
    [Fact]
    public void Resync_time_after_years_of_play()
    {
        int years = int.TryParse(Environment.GetEnvironmentVariable("IRGUILD_RESYNC_YEARS"), out var y) ? y : 3;
        var data = TestData.Load();
        var (host, gs) = Match(data);
        try
        {
            string city = data.Cities[0].Id, good = data.Goods[0].Id;
            for (int m = 0; m < years * 12; m++) Month(host, gs, city, good);
            InStep(host, gs);
            Drift(gs[1]);
            var sw = System.Diagnostics.Stopwatch.StartNew();
            Month(host, gs, city, good);
            Until(() => gs[1].Resyncs == 1, () => { host.Poll(); foreach (var g in gs) g.Poll(); }, 600000);
            InStep(host, gs);
            _out.WriteLine($"Resync after {years} years ({host.Journal.Count} journal entries): {sw.Elapsed.TotalSeconds:0.0} s");
            Assert.Equal(host.Sim!.StateHash(), gs[1].Sim!.StateHash());
        }
        finally { host.Dispose(); foreach (var g in gs) g.Dispose(); }
    }
}
