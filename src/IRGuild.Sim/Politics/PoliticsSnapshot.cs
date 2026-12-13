using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Politics;

/// <summary>Read model of politics. Permille values are ×1000; money in farthings. Null when the scenario has no Parliament.</summary>
public sealed record PoliticsSnapshot(
    IReadOnlyList<ActSnapshot> Acts,
    IReadOnlyList<FactionSnapshot> Factions,
    IReadOnlyList<GroupSnapshot> Grievance,
    long ThreatPermille, long BreadIndexPermille, long MoneyEffortPermille,
    IReadOnlyList<LeverSnapshot> Levers,
    IReadOnlyList<FamilyPoliticsSnapshot> Families,
    int BoroughsAvailable, long BoroughPriceFarthings, int PlacesAvailable, long PlaceCostFarthings,
    IReadOnlyList<LeagueSnapshot> Leagues,
    DebateSnapshot? Debate, DivisionSnapshot? LastDivision, bool Revolution, bool InteractiveDebates,
    IReadOnlyList<FrameSnapshot> Frames, int SessionMonth,
    IReadOnlyList<PartySnapshot>? Parties = null, IReadOnlyList<BlocSnapshot>? Blocs = null, long PartyCohesionPermille = 0)
{
    internal static PoliticsSnapshot? From(GameData data, WorldState s)
    {
        var p = data.Politics; var ps = s.Politics;
        if (!p.Enabled) return null;
        int year = s.Year(data);
        string? FirmId(int i) => i >= 0 ? s.Firms[i].Id : null;
        var acts = ps.Acts.Select((a, i) =>
        {
            var def = a.Def >= 0 ? p.Acts[a.Def] : null;
            Fixed pro = Fixed.Zero, con = Fixed.Zero;
            for (int f = 0; f < ps.FirmCount; f++) { pro += a.EffortPro[f]; con += a.EffortCon[f]; }
            long now = 0;
            if (a.Stage == ActStage.Proposed && (def is null || PoliticsSystem.RequirementsMet(p, ps, def)))
            {
                var (h, c) = PoliticsSystem.Logit(data, s, a, year, null);
                Fixed L = h + c;
                now = (a.Major ? PoliticsSystem.Logistic(L + p.DivisionGateOffset) * PoliticsSystem.Logistic(L + p.DivisionOffset) : PoliticsSystem.Logistic(L)).MulRound(1000);
            }
            return new ActSnapshot(a.Id, a.Name, a.Kind.ToString(), a.Stage.ToString(), a.Major, def?.Year ?? 0, a.ProposedYear, a.PassedYear,
                FirmId(a.Promoter), a.Opinion.MulRound(1000), now, a.LastProbabilityPermille, a.LastContestPermille,
                pro.MulRound(Money.FarthingsPerPound), con.MulRound(Money.FarthingsPerPound), a.Template.ToString(),
                a.Good >= 0 ? data.Goods[a.Good].Id : null, a.City >= 0 ? data.Cities[a.City].Id : null,
                a.PlotKind >= 0 ? GameData.PlotKindNames[a.PlotKind] : null, FirmId(a.TargetFirm), a.Permille, def?.Calibration,
                p.Factions.Select(f => new StakeSnapshot(f.Id, a.Stakes[f.Index].MulRound(1000))).ToArray(),
                Enumerable.Range(0, ps.FirmCount).Where(f => a.Stance[f] > 0).Select(f => s.Firms[f].Id).ToArray(),
                Enumerable.Range(0, ps.FirmCount).Where(f => a.Stance[f] < 0).Select(f => s.Firms[f].Id).ToArray())
            {
                SessionsLeft = a.Stage == ActStage.Proposed && a.Promoter >= 0 && a.Kind != ActKind.Private ? p.BillMaxSessions - (a.Sessions - a.StartSessions)
                    : a.Stage == ActStage.Proposed && a.Kind == ActKind.Private ? p.PrivateMaxSessions - a.Sessions : 0,
                PartyLine = PoliticsSystem.PartyLineOf(p, a) is { } line
                    ? p.Parties.Select(q => new PartyLineSnapshot(q.Id, line[q.Index].MulRound(1000))).ToArray() : null,
                Leans = p.Parties.Length == 0 ? null
                    : p.Factions.SelectMany(f => p.Parties.Select(q => new BlocLeanSnapshot(f.Id, q.Id, PoliticsSystem.BlocLean(p, a, f.Index, q.Index).MulRound(1000)))).ToArray(),
            };
        }).ToArray();
        PartySnapshot[]? parties = null; BlocSnapshot[]? blocs = null;
        if (p.Parties.Length > 0)
        {
            parties = p.Parties.Select(q =>
            {
                Fixed seats = Fixed.Zero;
                foreach (var f in p.Factions) seats += ps.FactionSeats[f.Index] * f.PartyShare[q.Index];
                var (name, adj) = q.In(year);
                return new PartySnapshot(q.Id, name, adj, seats.MulRound(1000));
            }).ToArray();
            blocs = p.Factions.SelectMany(f => p.Parties.Where(q => f.PartyShare[q.Index] > Fixed.Zero).Select(q =>
                new BlocSnapshot(f.Id, q.Id, $"{q.In(year).Adjective} {f.Short}", (ps.FactionSeats[f.Index] * f.PartyShare[q.Index]).MulRound(1000)))).ToArray();
        }
        var families = s.Firms.Select(f => new FamilyPoliticsSnapshot(f.Id, ps.Boroughs[f.Index], ps.Places[f.Index], ps.Seats[f.Index],
            ps.StandingForSeat[f.Index], StatusBridge.Sigma(data, s, f.Index).MulRound(1000), ps.SpendLastMonth[f.Index], ps.IncomeLastMonth[f.Index],
            ps.Notoriety[f.Index].MulRound(1000),
            Enumerable.Range(0, ps.FirmCount).Where(g => ps.Hostility[f.Index * ps.FirmCount + g].Raw > 0)
                .Select(g => new HostilitySnapshot(s.Firms[g].Id, ps.Hostility[f.Index * ps.FirmCount + g].MulRound(1000))).ToArray())
            { NextBillYear = PoliticsSystem.NextBillYear(data, s, f.Index) is var nb && nb > year ? nb : 0 }).ToArray();
        DebateSnapshot? debate = null;
        if (ps.Debate is { } d)
        {
            bool reveal = d.Phase > DebatePhase.Pledge;
            var (dh, dc) = PoliticsSystem.Logit(data, s, ps.Acts[d.Act], year, null);
            debate = new DebateSnapshot(ps.Acts[d.Act].Id, d.Phase.ToString(), d.OpenedTick,
                PoliticsSystem.Logistic(dh + dc + p.DivisionOffset).MulRound(1000),
                d.Seats.Select((f, i) =>
                {
                    var b = d.Bids[i];
                    return new DebateSeatSnapshot(s.Firms[f].Id, b.Pledged, b.Spoke, b.Rebutted, b.Abstained,
                        reveal ? b.Side : 0, reveal ? b.PledgeFarthings : 0,
                        d.Phase > DebatePhase.Speech ? b.Speech : null, null);
                }).ToArray());
        }
        DivisionSnapshot? div = null;
        if (ps.LastDivision is { } r)
            div = new DivisionSnapshot(ps.Acts[r.Act].Id, ps.Acts[r.Act].Name, r.Year, r.Passed, r.ProbabilityPermille,
                r.HistoricalLogit.MulRound(1000), r.ResourcesLogit.MulRound(1000), r.PersuasionLogit.MulRound(1000),
                r.Firms.Select((f, i) => new SeatMultiplierSnapshot(s.Firms[f].Id, r.MultiplierPermille[i])).ToArray());
        return new PoliticsSnapshot(acts,
            p.Factions.Select(f => new FactionSnapshot(f.Id, f.Name, ps.FactionSeats[f.Index].MulRound(1000))).ToArray(),
            p.Groups.Select(g => new GroupSnapshot(g.Id, g.Name, ps.Grievance[g.Index].MulRound(1000))).ToArray(),
            ps.Threat.MulRound(1000), (Fixed.One + ps.BreadExcess).MulRound(1000), ps.MoneyEffort.MulRound(1000),
            p.Levers.Select(l => new LeverSnapshot(l.Id, l.Name, ps.LeverOn[l.Index])).ToArray(),
            families,
            ps.LeverOn[p.BoroughLever] ? p.Boroughs.Count - ps.BoroughsSold : 0, PoliticsSystem.BoroughPrice(data, s),
            ps.LeverOn[p.PlaceLever] ? p.Places.Count - ps.PlacesTaken : 0, p.Places.CostFarthings,
            ps.Leagues.Select(l => new LeagueSnapshot(l.Id, ps.Acts[l.Act].Id, l.Side > 0 ? "aye" : "no", s.Firms[l.Founder].Id,
                Enumerable.Range(0, ps.FirmCount).Where(f => l.Members[f]).Select(f => s.Firms[f].Id).ToArray())).ToArray(),
            debate, div, ps.Revolution, ps.InteractiveDebates,
            p.Frames.Where(f => f.FromYear <= year).Select(f => new FrameSnapshot(f.Id, f.Name)).ToArray(), p.SessionMonth,
            parties, blocs, p.PartyCohesion.MulRound(1000));
    }
}

public sealed record StakeSnapshot(string Faction, long Permille);
public sealed record ActSnapshot(string Id, string Name, string Kind, string Stage, bool Major, int HistoricalYear, int ProposedYear, int PassedYear,
    string? Promoter, long OpinionPermille, long ProbabilityNowPermille, long LastProbabilityPermille, long LastContestPermille,
    long ProEffortFarthings, long ConEffortFarthings, string Template, string? Good, string? City, string? PlotKind, string? TargetFirm,
    int Permille, string? Calibration, IReadOnlyList<StakeSnapshot> Stakes, IReadOnlyList<string> For, IReadOnlyList<string> Against)
{
    /// <summary>Sessions a family's bill or petition has left before it lapses (0 = not on a lapse clock).</summary>
    public int SessionsLeft { get; init; }
    /// <summary>Party line per party on a party question (permille, −1000..1000); null = free vote.</summary>
    public IReadOnlyList<PartyLineSnapshot>? PartyLine { get; init; }
    /// <summary>Lean of every (interest, party) bloc on this Act, permille; null when there is no party model.</summary>
    public IReadOnlyList<BlocLeanSnapshot>? Leans { get; init; }
}
/// <summary>A party with its name in the current year (Tories → Conservatives 1834, Whigs → Liberals 1859) and seat share.</summary>
public sealed record PartySnapshot(string Id, string Name, string Adjective, long SeatsPermille);
/// <summary>An interest's members within one party, e.g. "Tory landed interest".</summary>
public sealed record BlocSnapshot(string Faction, string Party, string Name, long SeatsPermille);
public sealed record PartyLineSnapshot(string Party, long Permille);
public sealed record BlocLeanSnapshot(string Faction, string Party, long Permille);
public sealed record FactionSnapshot(string Id, string Name, long SeatsPermille);
public sealed record GroupSnapshot(string Id, string Name, long GrievancePermille);
public sealed record LeverSnapshot(string Id, string Name, bool On);
public sealed record HostilitySnapshot(string Toward, long Permille);
public sealed record FamilyPoliticsSnapshot(string Firm, int Boroughs, int Places, int Seats, bool Standing, long SigmaPermille,
    long SpendLastMonth, long IncomeLastMonth, long NotorietyPermille, IReadOnlyList<HostilitySnapshot> Hostility)
{
    /// <summary>Year the family may next bring in a bill; 0 = it may now.</summary>
    public int NextBillYear { get; init; }
}
public sealed record LeagueSnapshot(int Id, string Act, string Side, string Founder, IReadOnlyList<string> Members);
public sealed record DebateSeatSnapshot(string Firm, bool Pledged, bool Spoke, bool Rebutted, bool Abstained, int Side, long PledgeFarthings,
    SpeechLabels? Speech, SpeechLabels? Rebuttal);
/// <summary>An open Great Debate. Pledges are sealed (Side/Pledge 0) until the pledge phase closes; speeches show once rebuttals open.</summary>
public sealed record DebateSnapshot(string Act, string Phase, long OpenedTick, long DivisionPermilleNow, IReadOnlyList<DebateSeatSnapshot> Seats);
public sealed record SeatMultiplierSnapshot(string Firm, long MultiplierPermille);
/// <summary>Division result with its decomposition (logits ×1000): historical forces, money and influence, persuasion.</summary>
public sealed record DivisionSnapshot(string Act, string Name, int Year, bool Passed, long ProbabilityPermille,
    long HistoricalLogitPermille, long ResourcesLogitPermille, long PersuasionLogitPermille, IReadOnlyList<SeatMultiplierSnapshot> Multipliers);
public sealed record FrameSnapshot(string Id, string Name);
