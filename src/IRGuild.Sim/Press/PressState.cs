using IRGuild.Sim.Data;
using IRGuild.Sim.Hashing;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.Random;

namespace IRGuild.Sim.Press;

/// <summary>What a wire item reports (ADR-030). The int values are hashed: append only.</summary>
public enum WireKind
{
    WorksOpened = 0, Bankrupt = 1, PriceRise = 2, PriceFall = 3,
    ActPassed = 4, BillPassed = 5, Elected = 6,
    Birth = 7, Wedding = 8, Death = 9, Baronetcy = 10, Peerage = 11,
    /// <summary>A historical headline (ADR-036): Amount = story index, Subject = story id.</summary>
    History = 12,
}

/// <summary>A paid piece. The int values are hashed: append only.</summary>
public enum PieceKind { Advert = 0, Attack = 1, Campaign = 2, Notice = 3, Editorial = 4 }

/// <summary>News: home and foreign news that is not business, politics or family (historical headlines, ADR-036).</summary>
public enum Section { Business = 0, Politics = 1, Family = 2, Advertisements = 3, Correspondence = 4, News = 5 }

/// <summary>A fact posted by a system. Subject is pre-rendered text (a name, an Act's title); Amount depends on the kind.</summary>
public sealed record WireItem(long Seq, long Tick, WireKind Kind, int Firm, int City, int Good, long Amount, string Subject);

/// <summary>One printed item. Author = the paying house (−1 for news).</summary>
public sealed record PressItem(Section Section, string Kind, string Headline, string Body, int Author, bool Paid, int Target, string? Act);

public sealed class PressIssue
{
    public int Paper;
    public long Tick;
    public int Number;
    public List<PressItem> Items = new();
    public PressIssue Clone() { var c = (PressIssue)MemberwiseClone(); c.Items = new List<PressItem>(Items); return c; }
}

/// <summary>A paid piece waiting for the next issue. It is already paid for.</summary>
public sealed class PressPiece
{
    public int Firm, Paper, Intensity, Target = -1, Act = -1, Side, Good = -1, Charge = -1;
    public long Notice = -1;
    public PieceKind Kind;
    public bool Seat;
    public long Cost;
    public string Headline = "", Body = "";
    public PressPiece Clone() => (PressPiece)MemberwiseClone();
}

/// <summary>A family event a notice may be placed for (until Tick + window). Used[paper] once placed in that paper.</summary>
public sealed class OpenNotice
{
    public long Id;
    public int Firm, Person;
    public WireKind Kind;
    public long Tick;
    public string Subject = "";
    public bool[] Used = Array.Empty<bool>();
    public OpenNotice Clone() { var c = (OpenNotice)MemberwiseClone(); c.Used = (bool[])Used.Clone(); return c; }
}

public sealed class PaperState
{
    public int Owner = -1;
    public Fixed Lean;
    /// <summary>Editorial causes: (Act id, side ±1). At most two.</summary>
    public List<(string Act, int Side)> Causes = new();
    public long Circulation;
    public int NextNumber = 1;
    public long LastSeq;
    /// <summary>Monthly profit, ring of 12.</summary>
    public long[] ProfitRing = new long[12];
    public long Months;
    /// <summary>Paid-space units this issue, ring of IssuesKept: owner's and others'.</summary>
    public long[] OwnedSpace = Array.Empty<long>(), OtherSpace = Array.Empty<long>();
    public long PaidRevenueThisMonth;
    public List<PressIssue> Issues = new();
    public PaperState Clone()
    {
        var c = (PaperState)MemberwiseClone();
        c.Causes = new List<(string, int)>(Causes);
        c.ProfitRing = (long[])ProfitRing.Clone();
        c.OwnedSpace = (long[])OwnedSpace.Clone(); c.OtherSpace = (long[])OtherSpace.Clone();
        c.Issues = Issues.Select(i => i.Clone()).ToList();
        return c;
    }
}

/// <summary>All press state (ADR-030). Hashed in full, text included.</summary>
public sealed class PressState
{
    public bool Enabled;
    public PaperState[] Papers = Array.Empty<PaperState>();
    public List<WireItem> Wire = new();
    public long NextSeq = 1;
    public List<PressPiece> Pending = new();
    public List<OpenNotice> Notices = new();
    public long NextNoticeId = 1;
    /// <summary>Press heat per house (attacks) and per Act (campaigns; parallel to Politics.Acts, grows with it).</summary>
    public Fixed[] Heat = Array.Empty<Fixed>();
    public List<Fixed> ActHeat = new();
    /// <summary>Seat-chance bonus per house for the next session.</summary>
    public Fixed[] SeatBonus = Array.Empty<Fixed>();
    /// <summary>Advert stock per [firm][paper · goods + good].</summary>
    public Fixed[][] Adverts = Array.Empty<Fixed[]>();
    /// <summary>Prices at the last month end, for price-move news (0 = not yet seen).</summary>
    public long[] LastPrice = Array.Empty<long>();
    /// <summary>Attacks printed on each house (lifetime count; for probes and the AI-attack calibration).</summary>
    public int[] AttacksOn = Array.Empty<int>();
    /// <summary>Per historical headline: true once it fell due (printed, or dropped because the world went another way).</summary>
    public bool[] StoryDone = Array.Empty<bool>();
    public Rng Rng = null!;

    public static PressState Disabled() => new();

    public static PressState Create(GameData data, ulong seed, int firms, int cities, int goods)
    {
        var pd = data.Press!;
        var ps = new PressState
        {
            Enabled = true,
            Papers = Enumerable.Range(0, pd.PaperCount).Select(j => new PaperState
            {
                Lean = pd.Lean[j], OwnedSpace = new long[pd.File.IssuesKept], OtherSpace = new long[pd.File.IssuesKept],
            }).ToArray(),
            Heat = new Fixed[firms], SeatBonus = new Fixed[firms], AttacksOn = new int[firms],
            Adverts = Enumerable.Range(0, firms).Select(_ => new Fixed[pd.PaperCount * goods]).ToArray(),
            LastPrice = new long[cities * goods],
            StoryDone = new bool[pd.Headlines?.Count ?? 0],
            Rng = Rng.ForSubsystem(seed, "press"),
        };
        return ps;
    }

    public PressState Clone()
    {
        if (!Enabled) return Disabled();
        var c = (PressState)MemberwiseClone();
        c.Papers = Papers.Select(p => p.Clone()).ToArray();
        c.Wire = new List<WireItem>(Wire);
        c.Pending = Pending.Select(p => p.Clone()).ToList();
        c.Notices = Notices.Select(n => n.Clone()).ToList();
        c.Heat = (Fixed[])Heat.Clone();
        c.ActHeat = new List<Fixed>(ActHeat);
        c.SeatBonus = (Fixed[])SeatBonus.Clone();
        c.Adverts = Adverts.Select(a => (Fixed[])a.Clone()).ToArray();
        c.LastPrice = (long[])LastPrice.Clone();
        c.AttacksOn = (int[])AttacksOn.Clone();
        c.StoryDone = (bool[])StoryDone.Clone();
        c.Rng = Rng.Clone();
        return c;
    }

    internal void Hash(Action<long> w, Action<ulong> u)
    {
        w(Enabled ? 1 : 0);
        if (!Enabled) return;
        void S(string s) { w(s.Length); u(Fnv1a.Hash64(s)); }
        w(Papers.Length);
        foreach (var p in Papers)
        {
            w(p.Owner); w(p.Lean.Raw); w(p.Causes.Count); foreach (var (a, sd) in p.Causes) { S(a); w(sd); }
            w(p.Circulation); w(p.NextNumber); w(p.LastSeq); w(p.Months); w(p.PaidRevenueThisMonth);
            foreach (var x in p.ProfitRing) w(x);
            foreach (var x in p.OwnedSpace) w(x);
            foreach (var x in p.OtherSpace) w(x);
            w(p.Issues.Count);
            foreach (var i in p.Issues)
            {
                w(i.Paper); w(i.Tick); w(i.Number); w(i.Items.Count);
                foreach (var it in i.Items)
                {
                    w((long)it.Section); S(it.Kind); S(it.Headline); S(it.Body); w(it.Author); w(it.Paid ? 1 : 0); w(it.Target); S(it.Act ?? "");
                }
            }
        }
        w(Wire.Count);
        foreach (var x in Wire) { w(x.Seq); w(x.Tick); w((long)x.Kind); w(x.Firm); w(x.City); w(x.Good); w(x.Amount); S(x.Subject); }
        w(NextSeq);
        w(Pending.Count);
        foreach (var p in Pending)
        {
            w(p.Firm); w(p.Paper); w(p.Intensity); w(p.Target); w(p.Act); w(p.Side); w(p.Good); w(p.Charge); w(p.Notice);
            w((long)p.Kind); w(p.Seat ? 1 : 0); w(p.Cost); S(p.Headline); S(p.Body);
        }
        w(Notices.Count);
        foreach (var n in Notices) { w(n.Id); w(n.Firm); w(n.Person); w((long)n.Kind); w(n.Tick); S(n.Subject); foreach (var b in n.Used) w(b ? 1 : 0); }
        w(NextNoticeId);
        foreach (var x in Heat) w(x.Raw);
        w(ActHeat.Count); foreach (var x in ActHeat) w(x.Raw);
        foreach (var x in SeatBonus) w(x.Raw);
        foreach (var a in Adverts) foreach (var x in a) w(x.Raw);
        foreach (var x in LastPrice) w(x);
        foreach (var x in AttacksOn) w(x);
        w(StoryDone.Length); foreach (var b in StoryDone) w(b ? 1 : 0);
        u(Rng.State); u(Rng.Increment);
    }
}
