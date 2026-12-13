using System.Text.Json;
using IRGuild.Net;
using IRGuild.Sim.Commands;

namespace IRGuild.Sim.Tests;

/// <summary>A saved multiplayer match (seats + journal, through JSON as the client saves it) resumes bit-identically and players rejoin their seats.</summary>
public class LockstepResumeTests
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

    private sealed class Saved
    {
        public List<LobbySeat> Seats { get; set; } = new();
        public List<JournalOp> Journal { get; set; } = new();
    }

    [Fact]
    public void A_saved_match_resumes_identically_and_a_player_takes_back_their_seat()
    {
        var data = TestData.Load();
        string start = data.Scenario.StartOptions[0].Id;
        string json, hashAtSave;
        long tickAtSave;
        using (var host = new LockstepHost(data, "Cem", port: 0))
        {
            var guest = LockstepGuest.Connect(data, "127.0.0.1:" + host.Port, "Ada", timeoutMs: 5000);
            Until(() => guest.MySeat > 0 && host.Seats.Count == 2, () => { host.Poll(); guest.Poll(); });
            host.StartMatch(11, start, aiHouses: 2);
            Until(() => guest.Started, () => guest.Poll());
            var city = host.Sim!.Data.Cities[0].Id;
            var good = host.Sim.Data.Goods[0].Id;
            for (int day = 0; day < 2 * Simulation.TicksPerMonth; day++)
            {
                if (day % 10 == 0) { host.Submit(new BuyCommand(0, "Cem", city, good, 5)); guest.Submit(new BuyCommand(0, "Ada", city, good, 2)); Thread.Sleep(5); }
                host.StepOnce();
            }
            host.Poll();
            Assert.Contains(host.Journal, op => op.Cmd is BuyCommand { Firm: "Ada" });
            json = JsonSerializer.Serialize(new Saved { Seats = host.Seats.ToList(), Journal = host.Journal.ToList() });
            hashAtSave = host.Sim.StateHash();
            tickAtSave = host.Sim.Tick;
            guest.Dispose();
        }

        var saved = JsonSerializer.Deserialize<Saved>(json)!;
        using var resumed = new LockstepHost(data, "Cem", port: 0);
        resumed.ResumeMatch(11, start, saved.Seats, debates: false, aiHouses: 2, saved.Journal);
        Assert.True(resumed.Started);
        Assert.Equal(tickAtSave, resumed.Sim!.Tick);
        Assert.Equal(hashAtSave, resumed.Sim.StateHash());
        Assert.Equal(new[] { "Cem", "Ada" }, resumed.Seats.Select(s => s.FirmId).ToArray());

        var back = LockstepGuest.Connect(data, "127.0.0.1:" + resumed.Port, "Ada", timeoutMs: 5000);
        Until(() => back.Started, () => { resumed.Poll(); back.Poll(); });
        Assert.Equal(1, back.MySeat);
        Assert.Equal("Ada", back.MyFirm);
        for (int i = 0; i < 30; i++) resumed.StepOnce();
        Until(() => back.Sim!.Tick == resumed.Sim.Tick, () => { resumed.Poll(); back.Poll(); });
        resumed.Poll();
        Assert.Equal(resumed.Sim.StateHash(), back.Sim!.StateHash());
        Assert.Null(resumed.Desync);
        back.Dispose();
    }
}
