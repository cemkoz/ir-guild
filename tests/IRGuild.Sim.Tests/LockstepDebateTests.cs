using IRGuild.Net;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.Politics;

namespace IRGuild.Sim.Tests;

/// <summary>Great Debates (ADR-011) over lockstep: the clock holds, pledges stay sealed at the host, timers advance.</summary>
public class LockstepDebateTests
{
    private const string Act = "reform_act_1832";

    internal static void Until(Func<bool> cond, Action pump, int ms = 15000)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (!cond())
        {
            pump();
            if (sw.ElapsedMilliseconds > ms) throw new TimeoutException("condition not reached");
            Thread.Sleep(2);
        }
    }

    /// <summary>Same staging as PoliticsTests.SimInDebate, applied to every peer's world.</summary>
    private static void StageReformDebate(Simulation sim)
    {
        foreach (var f in sim.State.Firms) if (!f.IsAi) f.Cash += 20_000 * Money.FarthingsPerPound;
        var a = sim.State.Politics.Acts.Single(x => x.Id == Act);
        foreach (var r in sim.Data.Politics.Acts[a.Def].Requires) sim.State.Politics.Acts[r].Stage = ActStage.Passed;
        a.Stage = ActStage.Proposed;
        a.Alpha = Fixed.FromInt(20);
    }

    /// <param name="relayUrl">Play through this relay by room code instead of direct TCP.</param>
    internal static (LockstepHost, LockstepGuest[]) DebateMatch(string? relayUrl = null)
    {
        LockstepPeer.TestSetup = StageReformDebate;
        var data = TestData.Load();
        var host = relayUrl is null ? new LockstepHost(data, "Cem", port: 0) : new LockstepHost(data, "Cem", port: null, relayUrl: relayUrl);
        string addr = relayUrl is null ? "127.0.0.1:" + host.Port : host.RoomCode!;
        var gs = new[] { LockstepGuest.Connect(data, addr, "Ada", relayUrl, timeoutMs: 8000),
                         LockstepGuest.Connect(data, addr, "Brunel", relayUrl, timeoutMs: 8000) };
        Until(() => host.Seats.Count == 3 && gs.All(g => g.MySeat > 0), () => { host.Poll(); foreach (var g in gs) g.Poll(); });
        host.StartMatch(42, "merchant", debates: true);
        Until(() => gs.All(g => g.Started), () => { foreach (var g in gs) g.Poll(); });
        for (int i = 0; i < 8 * Simulation.TicksPerMonth && !host.Sim!.DebateOpen; i++) host.StepOnce();
        Assert.True(host.Sim!.DebateOpen);
        return (host, gs);
    }

    /// <summary>Everyone pledges a little, leaving the debate in its speech phase.</summary>
    internal static void ToSpeeches(LockstepHost host, LockstepGuest[] gs)
    {
        foreach (var (peer, firm) in new (LockstepPeer, string)[] { (host, "Cem"), (gs[0], "Ada"), (gs[1], "Brunel") })
            peer.Submit(new DebatePledgeCommand(0, firm, Act, firm == "Ada" ? "no" : "aye", 100 * Money.FarthingsPerPound));
        Until(() => host.Sim!.Snapshot().Politics!.Debate?.Phase == "Speech", () => { host.Poll(); foreach (var g in gs) g.Poll(); });
        Sync(host, gs);
    }

    internal static void Sync(LockstepHost host, LockstepGuest[] gs)
    {
        Thread.Sleep(150);
        Until(() => { host.Poll(); return gs.All(g => g.Sim!.CommandLog.Count == host.Sim!.CommandLog.Count && g.Sim.Tick == host.Sim.Tick); },
            () => { foreach (var g in gs) g.Poll(); });
    }

    [Fact]
    public void Pledges_stay_sealed_until_every_seat_pledges_then_the_debate_runs_in_sync()
    {
        var (host, gs) = DebateMatch();
        try
        {
            long t = host.Sim!.Tick;
            for (int i = 0; i < 10; i++) host.StepOnce();
            Assert.Equal(t, host.Sim.Tick); // the debate holds the clock

            gs[0].Submit(new DebatePledgeCommand(0, "Ada", Act, "aye", 300 * Money.FarthingsPerPound));
            host.Submit(new DebatePledgeCommand(0, "Cem", Act, "no", 200 * Money.FarthingsPerPound));
            Thread.Sleep(100); host.Poll();
            Assert.All(host.Sim.Snapshot().Politics!.Debate!.Seats, s => Assert.False(s.Pledged)); // held at the host

            gs[1].Submit(new DebatePledgeCommand(0, "Brunel", Act, "aye", 100 * Money.FarthingsPerPound));
            Until(() => host.Sim.Snapshot().Politics!.Debate!.Phase != "Pledge", () => host.Poll());
            Sync(host, gs);

            var none = SpeechLabels.Empty;
            foreach (var (peer, firm) in new (LockstepPeer, string)[] { (host, "Cem"), (gs[0], "Ada"), (gs[1], "Brunel") })
                peer.Submit(new DebateAbstainCommand(0, firm, Act));
            Until(() => host.Sim.Snapshot().Politics!.Debate?.Phase != "Speech", () => host.Poll());
            foreach (var (peer, firm) in new (LockstepPeer, string)[] { (host, "Cem"), (gs[0], "Ada"), (gs[1], "Brunel") })
                peer.Submit(new DebateAbstainCommand(0, firm, Act));
            Until(() => !host.Sim.DebateOpen, () => host.Poll());
            for (int i = 0; i < Simulation.TicksPerMonth; i++) host.StepOnce();
            Sync(host, gs);
            Assert.NotNull(host.Sim.Snapshot().Politics!.LastDivision);
            foreach (var g in gs) Assert.Equal(host.Sim.StateHash(), g.Sim!.StateHash());
            Assert.Null(host.Desync);
        }
        finally { LockstepPeer.TestSetup = null; host.Dispose(); foreach (var g in gs) g.Dispose(); }
    }

    [Fact]
    public void The_host_timer_moves_a_stalled_debate_on()
    {
        var (host, gs) = DebateMatch();
        try
        {
            host.DebatePhaseSeconds = 0; // every phase times out at once
            gs[0].Submit(new DebatePledgeCommand(0, "Ada", Act, "aye", 50 * Money.FarthingsPerPound)); // others never act
            Until(() => !host.Sim!.DebateOpen, () => host.Poll());
            Assert.Contains(host.Sim!.CommandLog, c => c is DebateAdvanceCommand);
            host.StepOnce();
            Sync(host, gs);
            foreach (var g in gs) Assert.Equal(host.Sim.StateHash(), g.Sim!.StateHash());
        }
        finally { LockstepPeer.TestSetup = null; host.Dispose(); foreach (var g in gs) g.Dispose(); }
    }

    [Fact]
    public void Free_text_speeches_reach_everyone_and_go_in_unlabelled_without_a_classifier()
    {
        var (host, gs) = DebateMatch();
        try
        {
            Assert.False(host.CanClassifySpeech);
            Assert.All(gs, g => Assert.False(g.CanClassifySpeech));
            ToSpeeches(host, gs);

            var heard = new List<string>();
            gs[1].SpeechHeard += (n, t) => heard.Add(n + ": " + t);
            const string text = "Bread in Manchester is dearer than in living memory.";
            gs[0].Speak(text);
            Until(() => host.Sim!.CommandLog.OfType<DebateSpeechCommand>().Any(c => c.Firm == "Ada"), () => host.Poll());
            var cmd = host.Sim!.CommandLog.OfType<DebateSpeechCommand>().Single(c => c.Firm == "Ada");
            Assert.Equal(LockstepPeer.SpeechHash(text), cmd.SpeechHash);
            Assert.Empty(cmd.Labels.Frames);
            Sync(host, gs);
            Until(() => heard.Count > 0, () => gs[1].Poll());
            Assert.Equal("Ada: " + text, heard[0]);
            foreach (var g in gs) Assert.Equal(host.Sim.StateHash(), g.Sim!.StateHash());
        }
        finally { LockstepPeer.TestSetup = null; host.Dispose(); foreach (var g in gs) g.Dispose(); }
    }

    [Fact]
    public void Relay_labels_parse_into_speech_labels()
    {
        var n = System.Text.Json.Nodes.JsonNode.Parse("""
            {"addressees":["radicals",3],"frames":["bread_price"],"flags":[],
             "claims":[{"kind":"price","city":"manchester","good":"grain","value":1200},{"kind":"bread","value":1300},
                       {"kind":"threat","value":600},{"kind":"population","value":9}]}
            """);
        var l = LockstepHost.ParseLabels(n);
        Assert.Equal(new[] { "radicals" }, l.Addressees);
        Assert.Equal(3, l.Claims.Length);
        Assert.Equal(new Claim("price", "manchester", "grain", null, 1200), l.Claims[0]);
        Assert.Same(SpeechLabels.Empty, LockstepHost.ParseLabels(null));
    }
}
