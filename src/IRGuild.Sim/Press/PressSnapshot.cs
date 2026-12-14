using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.Politics;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Press;

/// <summary>
/// Newspapers (ADR-030). Duties are per copy (stamp, paper) and per advert or notice (AdvertDuty), in farthings. Lean per mille
/// (−1000 Whig … +1000 Tory). Owner = firm id or null. Value = what buy_newspaper costs now (or what selling raises).
/// </summary>
public sealed record PressSnapshot(IReadOnlyList<PaperSnapshot> Papers, long StampFarthings, long AdvertDutyFarthings, long PaperDutyFarthings,
    IReadOnlyList<string> Charges, IReadOnlyList<OpenNoticeSnapshot> OpenNotices, IReadOnlyList<PendingPieceSnapshot> Pending,
    IReadOnlyList<CampaignQuoteSnapshot> Campaigns)
{
    internal static PressSnapshot? From(GameData data, WorldState s)
    {
        var pd = data.Press;
        var ps = s.Press;
        if (pd is null || !ps.Enabled) return null;
        string? Id(int f) => f >= 0 && f < s.Firms.Count ? s.Firms[f].Id : null;
        var papers = new List<PaperSnapshot>();
        for (int j = 0; j < pd.PaperCount; j++)
        {
            var def = pd.File.Papers[j]; var p = ps.Papers[j];
            var costs = new List<PieceCostSnapshot>();
            foreach (var k in new[] { PieceKind.Advert, PieceKind.Attack, PieceKind.Campaign, PieceKind.Notice })
                costs.Add(new PieceCostSnapshot(Kind(k), Enumerable.Range(1, 3).Select(i => PressSystem.Cost(data, s, j, k, i, -1)).ToArray()));
            var issues = p.Issues.Select(i => new IssueSnapshot(i.Number, i.Tick,
                i.Items.Select(it => new PressItemSnapshot(it.Section.ToString(), it.Kind, it.Headline, it.Body, Id(it.Author), it.Paid, Id(it.Target), it.Act)).ToList())).ToList();
            IntelligenceSnapshot? intel = p.Owner >= 0 ? Intelligence(data, s, p.Owner) : null;
            papers.Add(new PaperSnapshot(def.Id, def.Name, data.Cities[pd.PaperCity[j]].Id, def.Founded, PressSystem.Active(data, s, j),
                p.Lean.MulRound(1000), Id(p.Owner), p.Circulation, PressSystem.Influence(data, s, j).MulRound(1000),
                PressSystem.CoverPence(data, s, j).MulRound(4), PressSystem.PricePence(data, s, j).MulRound(4),
                PressSystem.Editions(data, s, j).MulRound(1000), PressSystem.Value(data, s, j), PressSystem.OwnedShare(data, s, j).MulRound(1000),
                p.Causes.Select(c => new CauseSnapshot(c.Act, c.Side > 0 ? "pro" : "con")).ToList(), costs, issues, intel));
        }
        var notices = ps.Notices.Select(n => new OpenNoticeSnapshot(n.Id, Id(n.Firm)!, n.Kind switch
            {
                WireKind.Wedding => "wedding", WireKind.Birth => "birth", _ => "obituary",
            }, n.Subject, n.Tick + (long)pd.File.NoticeWindowMonths * GameClock.DaysPerMonth,
            pd.File.Papers.Where((_, j) => n.Used[j]).Select(x => x.Id).ToList())).ToList();
        var pending = ps.Pending.Select(pc => new PendingPieceSnapshot(Id(pc.Firm)!, pd.File.Papers[pc.Paper].Id, pc.Seat ? "campaign_seat" : Kind(pc.Kind),
            pc.Intensity, pc.Cost, Id(pc.Target), pc.Act >= 0 ? s.Politics.Acts[pc.Act].Id : null, pc.Headline, pc.Body)).ToList();
        var campaigns = new List<CampaignQuoteSnapshot>();
        for (int a = 0; a < s.Politics.Acts.Count; a++)
        {
            var act = s.Politics.Acts[a];
            if (act.Stage is ActStage.Passed or ActStage.Lapsed) continue;
            for (int j = 0; j < pd.PaperCount; j++)
                campaigns.Add(new CampaignQuoteSnapshot(act.Id, pd.File.Papers[j].Id,
                    PressSystem.Refusal(data, s, j, PieceKind.Campaign, -1, -1, a, 1), PressSystem.Refusal(data, s, j, PieceKind.Campaign, -1, -1, a, -1)));
        }
        return new PressSnapshot(papers, PressSystem.StampPence(data, s).MulRound(4), PressSystem.AdvertDutyPence(data, s).MulRound(4),
            PressSystem.PaperDutyPence(data, s).MulRound(4), pd.File.Charges, notices, pending, campaigns);
    }

    private static string Kind(PieceKind k) => k switch
    {
        PieceKind.Advert => "advert", PieceKind.Attack => "attack", PieceKind.Campaign => "campaign", PieceKind.Notice => "notice", _ => "editorial",
    };

    /// <summary>The proprietor's private intelligence: rivals in arrears, and this year's drawn harvest and supply shocks (from July).</summary>
    private static IntelligenceSnapshot Intelligence(GameData data, WorldState s, int owner)
    {
        var rivals = new List<RivalIntelSnapshot>();
        foreach (var f in s.Firms)
        {
            if (f.Index == owner || f.Bankrupt) continue;
            long debt = Systems.AiSystem.Debt(s, f), assets = Systems.AiSystem.Assets(data, s, f);
            if (f.MonthsInDebt > 0 || (assets > 0 && debt * 2 > assets))
                rivals.Add(new RivalIntelSnapshot(f.Id, f.MonthsInDebt, assets > 0 ? debt * 1000 / assets : 0));
        }
        var shocks = new List<ShockIntelSnapshot>();
        if (s.Month >= 6)
            for (int c = 0; c < s.CityCount; c++)
                for (int g = 0; g < s.GoodCount; g++)
                {
                    Fixed x = s.SupplyShockNext[s.Ix(c, g)];
                    if (x != Fixed.One && data.Cities[c].HasMarket[g]) shocks.Add(new ShockIntelSnapshot(data.Cities[c].Id, data.Goods[g].Id, x.MulRound(1000)));
                }
        return new IntelligenceSnapshot(rivals, shocks);
    }
}

/// <summary>A paper. Prices in farthings per copy (Cover net of duties; Price = what a reader pays). Influence per mille of 10,000 copies.
/// EditionsPerWeek per mille. OwnedShare per mille (the owner's share of paid space; readers leave a house organ).
/// Intelligence is present when the paper is owned: show it to the owner only.</summary>
public sealed record PaperSnapshot(string Id, string Name, string City, int Founded, bool Active, long LeanPermille, string? Owner,
    long Circulation, long InfluencePermille, long CoverFarthings, long PriceFarthings, long EditionsPerWeekPermille, long Value,
    long OwnedSharePermille, IReadOnlyList<CauseSnapshot> Causes, IReadOnlyList<PieceCostSnapshot> Costs, IReadOnlyList<IssueSnapshot> Issues,
    IntelligenceSnapshot? Intelligence);

/// <summary>Cost of a piece at intensity 1, 2, 3 for a house that does not own the paper (an owner pays only the advert duty).</summary>
public sealed record PieceCostSnapshot(string Kind, long[] ByIntensity);

public sealed record CauseSnapshot(string Act, string Side);

/// <summary>An issue, newest last. Items in print order.</summary>
public sealed record IssueSnapshot(int Number, long Tick, IReadOnlyList<PressItemSnapshot> Items);

/// <summary>Section: Business, Politics, Family, Advertisements, Correspondence, News (historical headlines, ADR-036). Author = paying house (null for news). Paid pieces
/// show the player's own text verbatim.</summary>
public sealed record PressItemSnapshot(string Section, string Kind, string Headline, string Body, string? Author, bool Paid, string? Target, string? Act);

/// <summary>A family event a notice may still be placed for, until Deadline (tick). UsedIn = papers already carrying it.</summary>
public sealed record OpenNoticeSnapshot(long Id, string Firm, string Kind, string Subject, long Deadline, IReadOnlyList<string> UsedIn);

public sealed record PendingPieceSnapshot(string Firm, string Paper, string Kind, int Intensity, long Cost, string? Target, string? Act, string Headline, string Body);

/// <summary>Whether a paper takes a campaign on an Act: null = yes, else the reason it refuses (per side).</summary>
public sealed record CampaignQuoteSnapshot(string Act, string Paper, string? RefusesPro, string? RefusesCon);

public sealed record IntelligenceSnapshot(IReadOnlyList<RivalIntelSnapshot> Rivals, IReadOnlyList<ShockIntelSnapshot> Shocks);

/// <summary>A rival house in difficulty: months beyond its credit line, debt / assets per mille.</summary>
public sealed record RivalIntelSnapshot(string Firm, int MonthsInArrears, long DebtToAssetsPermille);

/// <summary>This year's supply shock in a market, already drawn (×1000; below 1000 = a short harvest), before prices feel it.</summary>
public sealed record ShockIntelSnapshot(string City, string Good, long ShockPermille);
