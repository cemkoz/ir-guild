using IRGuild.Sim.Hashing;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.Random;

namespace IRGuild.Sim.Politics;

public enum ActKind { Public = 0, Bill = 1, Private = 2 }
public enum ActStage { Dormant = 0, Proposed = 1, Passed = 2, Lapsed = 3 }
/// <summary>Templates for player bills (status-mechanic §4, Acts note §4).</summary>
public enum BillTemplate { None = 0, Bounty = 1, Duty = 2, Regulation = 3, Burden = 4 }
public enum DebatePhase { Pledge = 0, Speech = 1, Rebuttal = 2 }

/// <summary>One bill before Parliament: a register Act, a player's bill or a private Act. Efforts are this session's, in pounds.</summary>
public sealed class ActState
{
    public int Def = -1;
    public ActKind Kind;
    public string Id = "";
    public string Name = "";
    public bool Major;
    public int Promoter = -1;
    public ActStage Stage;
    public int ProposedYear, PassedYear, Sessions;
    /// <summary><see cref="Sessions"/> when a family brought the Act in (bills, early register Acts); its lapse clock.</summary>
    public int StartSessions;
    public Fixed Alpha, OpinionInflow, Opinion;
    public Fixed[] Stakes = Array.Empty<Fixed>();
    public BillTemplate Template;
    public int Good = -1, TargetFirm = -1, BuildingType = -1, Permille, City = -1, PlotKind = -1;
    /// <summary>Canal or railway project of a line Act (a private Act, ADR-021), or -1.</summary>
    public int Line = -1;
    public Fixed[] EffortPro = Array.Empty<Fixed>(), EffortCon = Array.Empty<Fixed>();
    /// <summary>Per firm: +1 aye, -1 no, 0 none (whips the firm's seats this session).</summary>
    public int[] Stance = Array.Empty<int>();
    public long LastProbabilityPermille, LastContestPermille;
    /// <summary>Division draw held while the Act waits for (or is in) a Great Debate.</summary>
    public Fixed PendingDraw;
    public Rng Rng = null!;

    public ActState Clone()
    {
        var c = (ActState)MemberwiseClone();
        c.Stakes = (Fixed[])Stakes.Clone(); c.EffortPro = (Fixed[])EffortPro.Clone(); c.EffortCon = (Fixed[])EffortCon.Clone();
        c.Stance = (int[])Stance.Clone(); c.Rng = Rng.Clone();
        return c;
    }
}

public sealed class League
{
    public int Id, Act, Side, Founder;
    public bool[] Members = Array.Empty<bool>();
    public League Clone() { var c = (League)MemberwiseClone(); c.Members = (bool[])Members.Clone(); return c; }
}

/// <summary>A plot created by a private Act, reserved for its promoter.</summary>
public readonly record struct ExtraPlot(int City, int Kind, int Firm);

public sealed class SeatSpeech
{
    public bool Pledged, Spoke, Rebutted, Abstained;
    public int Side;
    public long PledgeFarthings;
    public ulong SpeechHash;
    public SpeechLabels? Speech, Rebuttal;
    public SeatSpeech Clone() => (SeatSpeech)MemberwiseClone();
}

/// <summary>An open Great Debate (Acts note §3b). The game is paused while one is open.</summary>
public sealed class Debate
{
    public int Act;
    public DebatePhase Phase;
    public int[] Seats = Array.Empty<int>();
    public SeatSpeech[] Bids = Array.Empty<SeatSpeech>();
    /// <summary>The uniform draw for the division, taken when the debate opened (fixed draw count per session).</summary>
    public Fixed Draw;
    public long OpenedTick;
    public Debate Clone()
    {
        var c = (Debate)MemberwiseClone();
        c.Seats = (int[])Seats.Clone(); c.Bids = Bids.Select(b => b.Clone()).ToArray();
        return c;
    }
}

/// <summary>The last division of a major Act, with its decomposition, for the client's result screen.</summary>
public sealed record DivisionResult(int Act, int Year, bool Passed, long ProbabilityPermille, Fixed HistoricalLogit,
    Fixed ResourcesLogit, Fixed PersuasionLogit, long[] MultiplierPermille, int[] Firms);

/// <summary>All politics state. Lives in WorldState.Politics; hashed by <see cref="Write"/>; deep-cloned.</summary>
public sealed class PoliticsState
{
    public bool InteractiveDebates;
    public List<ActState> Acts = new();
    public bool[] LeverOn = Array.Empty<bool>();
    public Fixed[] FactionSeats = Array.Empty<Fixed>();
    public Fixed MoneyEffort = Fixed.One;
    public Fixed[] Grievance = Array.Empty<Fixed>();
    public Fixed Threat;
    public Fixed BreadEma, BreadExcess;
    public int[] DutyPermille = Array.Empty<int>();
    public int[] Boroughs = Array.Empty<int>(), Places = Array.Empty<int>(), Seats = Array.Empty<int>(), SeatExpiryYear = Array.Empty<int>();
    public bool[] StandingForSeat = Array.Empty<bool>();
    public int BoroughsSold, PlacesTaken;
    public Fixed[] Hostility = Array.Empty<Fixed>();
    public Fixed[] Notoriety = Array.Empty<Fixed>();
    /// <summary>Per firm: year it last brought in a bill (int.MinValue = never); one bill per cooldown.</summary>
    public int[] LastBillYear = Array.Empty<int>();
    public List<League> Leagues = new();
    public List<ExtraPlot> ExtraPlots = new();
    public Debate? Debate;
    public List<int> DebateQueue = new();
    public DivisionResult? LastDivision;
    public long[] SpendThisMonth = Array.Empty<long>(), SpendLastMonth = Array.Empty<long>();
    public long[] IncomeThisMonth = Array.Empty<long>(), IncomeLastMonth = Array.Empty<long>();
    /// <summary>Recent uses of each frame by each firm [firm·frames + frame]; halves each session.</summary>
    public int[] FrameUses = Array.Empty<int>();
    public int NextId = 1;
    public bool Revolution;
    public Rng UnrestRng = null!, SeatRng = null!;

    public int FirmCount => Boroughs.Length;

    internal static PoliticsState Create(Data.GameData data, ulong seed, int firms, bool interactive)
    {
        var p = data.Politics;
        var s = new PoliticsState
        {
            InteractiveDebates = interactive,
            LeverOn = p.Levers.Select(l => l.InitiallyOn).ToArray(),
            FactionSeats = Normalise(p.Factions.Select(f => f.Seats).ToArray()),
            Grievance = new Fixed[p.Groups.Length],
            DutyPermille = new int[data.Goods.Count],
            Boroughs = new int[firms], Places = new int[firms], Seats = new int[firms], SeatExpiryYear = new int[firms],
            StandingForSeat = new bool[firms],
            Hostility = new Fixed[firms * firms], Notoriety = new Fixed[firms],
            LastBillYear = Enumerable.Repeat(int.MinValue, firms).ToArray(),
            SpendThisMonth = new long[firms], SpendLastMonth = new long[firms],
            IncomeThisMonth = new long[firms], IncomeLastMonth = new long[firms],
            FrameUses = new int[firms * p.Frames.Length],
            UnrestRng = Rng.ForSubsystem(seed, "politics:unrest"),
            SeatRng = Rng.ForSubsystem(seed, "politics:seats"),
        };
        foreach (var a in p.Acts)
            s.Acts.Add(new ActState
            {
                Def = a.Index, Kind = ActKind.Public, Id = a.Id, Name = a.Name, Major = a.Major,
                Alpha = a.Alpha, OpinionInflow = a.OpinionInflow, Stakes = (Fixed[])a.Stakes.Clone(),
                EffortPro = new Fixed[firms], EffortCon = new Fixed[firms], Stance = new int[firms],
                Rng = Rng.ForSubsystem(seed, "politics:act:" + a.Id),
            });
        return s;
    }

    internal static Fixed[] Normalise(Fixed[] w)
    {
        Fixed sum = Fixed.Zero;
        for (int i = 0; i < w.Length; i++) { if (w[i] < Fixed.Zero) w[i] = Fixed.Zero; sum += w[i]; }
        if (sum.Raw == 0) return w;
        for (int i = 0; i < w.Length; i++) w[i] = w[i] / sum;
        return w;
    }

    internal PoliticsState Clone()
    {
        var c = (PoliticsState)MemberwiseClone();
        c.Acts = Acts.Select(a => a.Clone()).ToList();
        c.LeverOn = (bool[])LeverOn.Clone(); c.FactionSeats = (Fixed[])FactionSeats.Clone(); c.Grievance = (Fixed[])Grievance.Clone();
        c.DutyPermille = (int[])DutyPermille.Clone();
        c.Boroughs = (int[])Boroughs.Clone(); c.Places = (int[])Places.Clone(); c.Seats = (int[])Seats.Clone();
        c.SeatExpiryYear = (int[])SeatExpiryYear.Clone(); c.StandingForSeat = (bool[])StandingForSeat.Clone();
        c.Hostility = (Fixed[])Hostility.Clone(); c.Notoriety = (Fixed[])Notoriety.Clone(); c.LastBillYear = (int[])LastBillYear.Clone();
        c.Leagues = Leagues.Select(l => l.Clone()).ToList();
        c.ExtraPlots = new List<ExtraPlot>(ExtraPlots);
        c.Debate = Debate?.Clone();
        c.DebateQueue = new List<int>(DebateQueue);
        c.SpendThisMonth = (long[])SpendThisMonth.Clone(); c.SpendLastMonth = (long[])SpendLastMonth.Clone();
        c.IncomeThisMonth = (long[])IncomeThisMonth.Clone(); c.IncomeLastMonth = (long[])IncomeLastMonth.Clone();
        c.FrameUses = (int[])FrameUses.Clone();
        c.UnrestRng = UnrestRng.Clone(); c.SeatRng = SeatRng.Clone();
        return c;
    }

    /// <summary>Canonical encoding for StateHasher. Every field above must appear here.</summary>
    internal void Write(Action<long> w, Action<ulong> u)
    {
        void F(Fixed x) => w(x.Raw);
        void Fa(Fixed[] a) { w(a.Length); foreach (var x in a) w(x.Raw); }
        void Ia(int[] a) { w(a.Length); foreach (var x in a) w(x); }
        void La(long[] a) { w(a.Length); foreach (var x in a) w(x); }
        void Ba(bool[] a) { w(a.Length); foreach (var x in a) w(x ? 1 : 0); }
        void Labels(SpeechLabels? l)
        {
            if (l is null) { w(-1); return; }
            w(l.Addressees.Length); foreach (var x in l.Addressees) u(Fnv1a.Hash64(x));
            w(l.Frames.Length); foreach (var x in l.Frames) u(Fnv1a.Hash64(x));
            w(l.Flags.Length); foreach (var x in l.Flags) u(Fnv1a.Hash64(x));
            w(l.Claims.Length);
            foreach (var c in l.Claims) { u(Fnv1a.Hash64(c.Kind)); u(Fnv1a.Hash64(c.City ?? "")); u(Fnv1a.Hash64(c.Good ?? "")); u(Fnv1a.Hash64(c.Act ?? "")); w(c.Value); }
            var cs = l.Contests ?? Array.Empty<ClaimContest>();
            w(cs.Length); foreach (var c in cs) { u(Fnv1a.Hash64(c.Firm)); w(c.Claim); }
        }
        w(InteractiveDebates ? 1 : 0);
        w(Acts.Count);
        foreach (var a in Acts)
        {
            w(a.Def); w((long)a.Kind); u(Fnv1a.Hash64(a.Id)); u(Fnv1a.Hash64(a.Name)); w(a.Major ? 1 : 0); w(a.Promoter); w((long)a.Stage);
            w(a.ProposedYear); w(a.PassedYear); w(a.Sessions); w(a.StartSessions); F(a.Alpha); F(a.OpinionInflow); F(a.Opinion); Fa(a.Stakes);
            w((long)a.Template); w(a.Good); w(a.TargetFirm); w(a.BuildingType); w(a.Permille); w(a.City); w(a.PlotKind); w(a.Line);
            Fa(a.EffortPro); Fa(a.EffortCon); Ia(a.Stance); w(a.LastProbabilityPermille); w(a.LastContestPermille); F(a.PendingDraw);
            u(a.Rng.State); u(a.Rng.Increment);
        }
        Ba(LeverOn); Fa(FactionSeats); F(MoneyEffort); Fa(Grievance); F(Threat); F(BreadEma); F(BreadExcess); Ia(DutyPermille);
        Ia(Boroughs); Ia(Places); Ia(Seats); Ia(SeatExpiryYear); Ba(StandingForSeat); w(BoroughsSold); w(PlacesTaken);
        Fa(Hostility); Fa(Notoriety); Ia(LastBillYear);
        w(Leagues.Count);
        foreach (var l in Leagues) { w(l.Id); w(l.Act); w(l.Side); w(l.Founder); Ba(l.Members); }
        w(ExtraPlots.Count);
        foreach (var e in ExtraPlots) { w(e.City); w(e.Kind); w(e.Firm); }
        if (Debate is null) w(-1);
        else
        {
            w(Debate.Act); w((long)Debate.Phase); Ia(Debate.Seats); F(Debate.Draw); w(Debate.OpenedTick);
            foreach (var b in Debate.Bids)
            {
                w(b.Pledged ? 1 : 0); w(b.Spoke ? 1 : 0); w(b.Rebutted ? 1 : 0); w(b.Abstained ? 1 : 0); w(b.Side); w(b.PledgeFarthings);
                u(b.SpeechHash); Labels(b.Speech); Labels(b.Rebuttal);
            }
        }
        w(DebateQueue.Count); foreach (var q in DebateQueue) w(q);
        if (LastDivision is null) w(-1);
        else
        {
            var d = LastDivision;
            w(d.Act); w(d.Year); w(d.Passed ? 1 : 0); w(d.ProbabilityPermille); F(d.HistoricalLogit); F(d.ResourcesLogit); F(d.PersuasionLogit);
            La(d.MultiplierPermille); Ia(d.Firms);
        }
        La(SpendThisMonth); La(SpendLastMonth); La(IncomeThisMonth); La(IncomeLastMonth); Ia(FrameUses);
        w(NextId); w(Revolution ? 1 : 0);
        u(UnrestRng.State); u(UnrestRng.Increment); u(SeatRng.State); u(SeatRng.Increment);
    }
}
