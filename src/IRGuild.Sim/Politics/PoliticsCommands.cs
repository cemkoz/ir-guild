using IRGuild.Sim.Commands;
using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.Systems;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Politics;

/// <summary>Shared validation for politics commands.</summary>
public abstract record PoliticsCommand(long Tick, string Firm) : SimCommand(Tick)
{
    internal sealed override void Apply(GameData data, WorldState s)
    {
        var f = s.Firms.FirstOrDefault(x => x.Id == Firm);
        if (!data.Politics.Enabled) { Reject(s, f, "there is no Parliament in this scenario."); return; }
        if (f is null || f.Bankrupt) { Reject(s, f, "unknown or bankrupt firm."); return; }
        var err = Run(data, s, f);
        if (err != null) Reject(s, f, err);
    }

    /// <summary>Do it, or return why not.</summary>
    internal abstract string? Run(GameData data, WorldState s, Firm f);

    private protected static int SideOf(string side) => side switch { "aye" => 1, "no" => -1, _ => 0 };

    private protected static string? Pay(WorldState s, Firm f, long farthings)
    {
        if (farthings < 0) return "amounts must be positive.";
        if (f.Spendable < farthings) return "not enough cash or credit.";
        PoliticsSystem.Spend(s.Politics, f, farthings);
        return null;
    }

    private protected static int OpenAct(PoliticsState ps, string id, out string? error)
    {
        int i = PoliticsSystem.ActIndex(ps, id);
        error = i < 0 ? $"no bill '{id}' before Parliament." : ps.Acts[i].Stage is ActStage.Passed or ActStage.Lapsed ? $"the {ps.Acts[i].Name} is no longer before Parliament." : null;
        return error is null ? i : -1;
    }
}

/// <summary>
/// Spend money and influence for ("aye") or against ("no") a bill this session; Farthings = 0 just declares a stance, which
/// whips the family's seats. Blocking is cheaper than passing. Works on public Acts, player bills and private Acts.
/// </summary>
public sealed record LobbyCommand(long Tick, string Firm, string Act, string Side, long Farthings) : PoliticsCommand(Tick, Firm)
{
    internal override string? Run(GameData data, WorldState s, Firm f)
    {
        var ps = s.Politics;
        int side = SideOf(Side);
        if (side == 0) return "side must be \"aye\" or \"no\".";
        int i = OpenAct(ps, Act, out var err);
        if (i < 0) return err;
        var a = ps.Acts[i];
        if (ps.Debate?.Act == i || ps.DebateQueue.Contains(i)) return "that bill is in a Great Debate; pledge there.";
        if (a.Stance[f.Index] == -side) return "your family has already taken the other side this session.";
        if (Pay(s, f, Farthings) is { } e) return e;
        Fixed effort = PoliticsSystem.EffortFor(data, s, f.Index, Farthings);
        if (side > 0) a.EffortPro[f.Index] += effort; else a.EffortCon[f.Index] += effort;
        a.Stance[f.Index] = side;
        if (a.Kind == ActKind.Private && side < 0 && a.Promoter >= 0 && a.Promoter != f.Index)
            ps.Hostility[a.Promoter * ps.FirmCount + f.Index] += Fixed.Half;
        if (a.Kind == ActKind.Bill && a.Template == BillTemplate.Burden && side > 0 && a.TargetFirm >= 0)
            ps.Hostility[a.TargetFirm * ps.FirmCount + f.Index] += Fixed.Half;
        if (Farthings > 0) s.Log(f.Index, $"{f.Name} spends {Money.Format(Farthings)} {(side > 0 ? "for" : "against")} the {a.Name}.");
        return null;
    }
}

/// <summary>Buy control of a pocket borough (before Reform): a seat in the Commons, at a rising price. Visible capture.</summary>
public sealed record BuyBoroughCommand(long Tick, string Firm) : PoliticsCommand(Tick, Firm)
{
    internal override string? Run(GameData data, WorldState s, Firm f)
    {
        var p = data.Politics; var ps = s.Politics;
        if (!ps.LeverOn[p.BoroughLever]) return "pocket boroughs no longer exist.";
        if (ps.BoroughsSold >= p.Boroughs.Count) return "no borough patron will sell.";
        long price = PoliticsSystem.BoroughPrice(data, s);
        if (Pay(s, f, price) is { } e) return e;
        ps.Boroughs[f.Index]++; ps.BoroughsSold++;
        ps.Notoriety[f.Index] += Fixed.One;
        StatusBridge.SeatsChanged(s, f.Index);
        s.Log(f.Index, $"{f.Name} buys the patronage of a borough for {Money.Format(price)}: one more seat in the Commons.");
        return null;
    }
}

/// <summary>Take a place (sinecure) in the gift of the Crown: annual salary while Old Corruption lasts. Needs high status.</summary>
public sealed record BuyPlaceCommand(long Tick, string Firm) : PoliticsCommand(Tick, Firm)
{
    internal override string? Run(GameData data, WorldState s, Firm f)
    {
        var p = data.Politics; var ps = s.Politics;
        if (!ps.LeverOn[p.PlaceLever]) return "places have been abolished.";
        if (ps.PlacesTaken >= p.Places.Count) return "no place is vacant.";
        if (StatusBridge.Sigma(data, s, f.Index) < p.PlaceMinSigma) return "your family lacks the standing to be given a place.";
        if (Pay(s, f, p.Places.CostFarthings) is { } e) return e;
        ps.Places[f.Index]++; ps.PlacesTaken++;
        ps.Notoriety[f.Index] += Fixed.One;
        s.Log(f.Index, $"{f.Name} secures a place worth {Money.Format(p.Places.SalaryPerYearFarthings)} a year.");
        return null;
    }
}

/// <summary>Put up a candidate at the next session's elections (seat won with a chance that rises with status).</summary>
public sealed record StandForSeatCommand(long Tick, string Firm) : PoliticsCommand(Tick, Firm)
{
    internal override string? Run(GameData data, WorldState s, Firm f)
    {
        var p = data.Politics; var ps = s.Politics;
        if (ps.StandingForSeat[f.Index]) return "your candidate is already standing.";
        if (ps.Seats[f.Index] >= p.Seats.MaxSeatsPerFamily) return "your family already holds as many seats as it can.";
        if (Pay(s, f, p.Seats.ContestCostFarthings) is { } e) return e;
        ps.StandingForSeat[f.Index] = true;
        s.Log(f.Index, $"{f.Name} puts up a candidate ({Money.Format(p.Seats.ContestCostFarthings)} for the contest).");
        return null;
    }
}

/// <summary>
/// Introduce a bill. Template "register": bring a dormant Act of the register forward early (Act = its id). Templates "bounty"
/// and "duty" (Good, Permille of price), "regulation" (BuildingType, Permille of wages), "burden" (TargetFirm, Permille of its sales).
/// A family without a seat pays an MP to introduce it (patronage fee).
/// </summary>
/// <param name="Title">The member's own short title for the bill (trimmed, at most <see cref="BillTitle.MaxLength"/> characters);
/// null or blank = the clerk's default. Ignored for register Acts.</param>
public sealed record ProposeBillCommand(long Tick, string Firm, string Template, string? Act = null, string? Good = null,
    string? BuildingType = null, string? TargetFirm = null, int Permille = 0, string? Title = null) : PoliticsCommand(Tick, Firm)
{
    internal override string? Run(GameData data, WorldState s, Firm f)
    {
        var p = data.Politics; var ps = s.Politics;
        long fee = p.Bills.ProposalFeeFarthings + (ps.Boroughs[f.Index] + ps.Seats[f.Index] > 0 ? 0 : p.Bills.PatronageFeeFarthings);
        int year = s.Year(data);
        if (PoliticsSystem.NextBillYear(data, s, f.Index) is var next && year < next)
            return $"your house may bring in one bill every {p.BillCooldownYears} years; the next in {next}.";
        if (Template == "register")
        {
            int i = Act is null ? -1 : PoliticsSystem.ActIndex(ps, Act);
            if (i < 0 || ps.Acts[i].Def < 0) return $"no Act '{Act}' in the register.";
            var a = ps.Acts[i];
            if (a.Stage != ActStage.Dormant) return $"the {a.Name} is not dormant.";
            if (!PoliticsSystem.RequirementsMet(p, ps, p.Acts[a.Def])) return "it needs earlier Acts first.";
            if (Pay(s, f, fee) is { } e0) return e0;
            a.Stage = ActStage.Proposed; a.ProposedYear = s.Year(data); a.Promoter = f.Index; a.StartSessions = a.Sessions;
            ps.LastBillYear[f.Index] = year;
            s.Log(-1, $"{f.Name} has the {a.Name} brought in early.");
            return null;
        }
        var t = Template switch
        {
            "bounty" => BillTemplate.Bounty, "duty" => BillTemplate.Duty, "regulation" => BillTemplate.Regulation, "burden" => BillTemplate.Burden,
            _ => BillTemplate.None,
        };
        if (t == BillTemplate.None) return $"unknown bill template '{Template}'.";
        if (Permille is <= 0 or > 500) return "the rate must be between 1 and 500 per mille.";
        var bill = new ActState
        {
            Kind = ActKind.Bill, Template = t, Promoter = f.Index, Stage = ActStage.Proposed, ProposedYear = s.Year(data),
            Permille = Permille, Alpha = t == BillTemplate.Burden ? p.BurdenAlpha : p.BillAlpha, OpinionInflow = p.BillOpinionInflow,
            Stakes = new Fixed[p.Factions.Length], EffortPro = new Fixed[ps.FirmCount], EffortCon = new Fixed[ps.FirmCount], Stance = new int[ps.FirmCount],
        };
        Fixed scale = Fixed.Min(Fixed.One, Fixed.Ratio(Permille, 200));
        switch (t)
        {
            case BillTemplate.Bounty or BillTemplate.Duty:
            {
                int g = -1;
                for (int i = 0; i < data.Goods.Count; i++) if (data.Goods[i].Id == Good) g = i;
                if (g < 0) return $"unknown good '{Good}'.";
                bill.Good = g;
                int producer = p.GoodFaction[g] >= 0 ? p.GoodFaction[g] : p.ManufacturerFaction;
                for (int k = 0; k < p.Factions.Length; k++)
                    bill.Stakes[k] = k == producer ? p.ProducerStake * scale : -(p.ConsumerStake * scale);
                bill.Name = $"{(t == BillTemplate.Duty ? "Duties on" : "Bounty on")} {data.Goods[g].Name} Bill";
                break;
            }
            case BillTemplate.Regulation:
            {
                int b = -1;
                for (int i = 0; i < data.BuildingTypes.Count; i++) if (data.BuildingTypes[i].Id == BuildingType) b = i;
                if (b < 0) return $"unknown building type '{BuildingType}'.";
                bill.BuildingType = b;
                if (p.RadicalFaction >= 0) bill.Stakes[p.RadicalFaction] = p.RegulationStake * scale;
                if (p.ManufacturerFaction >= 0) bill.Stakes[p.ManufacturerFaction] = -(p.RegulationStake * scale);
                bill.Name = $"{data.BuildingTypes[b].Name} Regulation Bill";
                break;
            }
            case BillTemplate.Burden:
            {
                var target = s.Firms.FirstOrDefault(x => x.Id == TargetFirm);
                if (target is null || target.Index == f.Index || target.Bankrupt) return "no such rival.";
                bill.TargetFirm = target.Index;
                bill.Name = $"{target.Name} Nuisance and Rating Bill";
                break;
            }
        }
        if (BillTitle.Clean(Title) is { } own) bill.Name = own;
        if (Pay(s, f, fee) is { } e) return e;
        ps.LastBillYear[f.Index] = year;
        bill.Id = $"bill-{ps.NextId++}";
        bill.Rng = Random.Rng.ForSubsystem(s.Seed, "politics:bill:" + bill.Id);
        ps.Acts.Add(bill);
        s.Log(-1, $"{f.Name} introduces the {bill.Name}.");
        return null;
    }
}

/// <summary>Promote a private Act for a new plot of a kind in a city (enclosure, improvement, dock Acts). Fees are sunk; rivals may oppose.</summary>
/// <param name="Title">Optional short title of the member's choosing (see <see cref="ProposeBillCommand"/>).</param>
public sealed record PromotePrivateActCommand(long Tick, string Firm, string City, string PlotKind, string? Title = null) : PoliticsCommand(Tick, Firm)
{
    internal override string? Run(GameData data, WorldState s, Firm f)
    {
        var p = data.Politics; var ps = s.Politics;
        int c = -1;
        for (int i = 0; i < data.Cities.Count; i++) if (data.Cities[i].Id == City) c = i;
        if (c < 0 || data.Cities[c].Abroad) return $"Parliament cannot grant land in '{City}'.";
        int k = Array.IndexOf(GameData.PlotKindNames, PlotKind);
        if (k < 0 || p.PrivateFeeByKind[k] < 0) return $"no private Act creates {PlotKind} plots.";
        bool hasKind = false;
        foreach (var kind in data.Cities[c].PlotKinds) if (kind == PlotKind) hasKind = true;
        if (!hasKind) return $"{data.Cities[c].Name} has no {PlotKind} land to extend.";
        if (Pay(s, f, p.PrivateFeeByKind[k]) is { } e) return e;
        var a = new ActState
        {
            Kind = ActKind.Private, Promoter = f.Index, Stage = ActStage.Proposed, ProposedYear = s.Year(data), City = c, PlotKind = k,
            Alpha = p.PrivateAlpha, Stakes = new Fixed[p.Factions.Length], Name = $"{data.Cities[c].Name} {Cap(PlotKind)} Act ({f.Name})",
            EffortPro = new Fixed[ps.FirmCount], EffortCon = new Fixed[ps.FirmCount], Stance = new int[ps.FirmCount],
        };
        if (BillTitle.Clean(Title) is { } own) a.Name = own;
        // The fees are the promoter's first effort: counsel, surveys and agents.
        a.EffortPro[f.Index] = PoliticsSystem.EffortFor(data, s, f.Index, p.PrivateFeeByKind[k]);
        a.Stance[f.Index] = 1;
        a.Id = $"private-{ps.NextId++}";
        a.Rng = Random.Rng.ForSubsystem(s.Seed, "politics:bill:" + a.Id);
        ps.Acts.Add(a);
        s.Log(-1, $"{f.Name} petitions for a private Act: {a.Name}.");
        return null;
    }

    private static string Cap(string w) => char.ToUpperInvariant(w[0]) + w[1..];
}

/// <summary>Found a League for or against an Act (the Anti-Corn Law League model): pools members' effort and raises opinion.</summary>
public sealed record FoundLeagueCommand(long Tick, string Firm, string Act, string Side) : PoliticsCommand(Tick, Firm)
{
    internal override string? Run(GameData data, WorldState s, Firm f)
    {
        var p = data.Politics; var ps = s.Politics;
        int side = SideOf(Side);
        if (side == 0) return "side must be \"aye\" or \"no\".";
        int i = OpenAct(ps, Act, out var err);
        if (i < 0) return err;
        foreach (var l in ps.Leagues) if (l.Act == i && l.Side == side) return "such a League already exists; join it.";
        // Grievances against a capturer make organising cheaper (Olson; status-mechanic §6).
        Fixed maxH = Fixed.Zero;
        for (int g = 0; g < ps.FirmCount; g++) maxH = Fixed.Max(maxH, ps.Hostility[f.Index * ps.FirmCount + g]);
        Fixed discount = Fixed.Min(Fixed.Half, p.LeagueHostilityDiscount * maxH);
        long cost = (Fixed.One - discount).MulRound(p.LeagueFoundCost);
        if (Pay(s, f, cost) is { } e) return e;
        var league = new League { Id = ps.NextId++, Act = i, Side = side, Founder = f.Index, Members = new bool[ps.FirmCount] };
        league.Members[f.Index] = true;
        ps.Leagues.Add(league);
        s.Log(-1, $"{f.Name} founds a League {(side > 0 ? "for" : "against")} the {ps.Acts[i].Name}.");
        return null;
    }
}

public sealed record JoinLeagueCommand(long Tick, string Firm, int League) : PoliticsCommand(Tick, Firm)
{
    internal override string? Run(GameData data, WorldState s, Firm f)
    {
        var l = s.Politics.Leagues.FirstOrDefault(x => x.Id == League);
        if (l is null) return "no such League.";
        if (l.Members[f.Index]) return "already a member.";
        l.Members[f.Index] = true;
        s.Log(-1, $"{f.Name} joins the League {(l.Side > 0 ? "for" : "against")} the {s.Politics.Acts[l.Act].Name}.");
        return null;
    }
}

// ------------------------------------------------------------------ Great Debates (game paused)

public abstract record DebateCommand(long Tick, string Firm, string Act) : PoliticsCommand(Tick, Firm)
{
    internal sealed override string? Run(GameData data, WorldState s, Firm f)
    {
        var d = s.Politics.Debate;
        if (d is null || s.Politics.Acts[d.Act].Id != Act) return "there is no debate on that bill.";
        int seat = PoliticsSystem.SeatOf(d, f.Index);
        if (seat < 0) return "your family has no seat in this debate.";
        var err = RunSeat(data, s, f, d, seat);
        if (err is null) PoliticsSystem.AutoAdvance(data, s);
        return err;
    }

    internal abstract string? RunSeat(GameData data, WorldState s, Firm f, Debate d, int seat);
}

/// <summary>Sealed pledge of money and votes (whip and pledge phase). The host releases all pledges together.</summary>
public sealed record DebatePledgeCommand(long Tick, string Firm, string Act, string Side, long Farthings) : DebateCommand(Tick, Firm, Act)
{
    internal override string? RunSeat(GameData data, WorldState s, Firm f, Debate d, int seat)
    {
        if (d.Phase != DebatePhase.Pledge) return "pledges are closed.";
        var b = d.Bids[seat];
        if (b.Pledged) return "already pledged.";
        int side = SideOf(Side);
        if (side == 0) return "side must be \"aye\" or \"no\".";
        var a = s.Politics.Acts[d.Act];
        if (a.Stance[f.Index] == -side) return "your family lobbied the other way this session.";
        if (Pay(s, f, Farthings) is { } e) return e;
        Fixed effort = PoliticsSystem.EffortFor(data, s, f.Index, Farthings);
        if (side > 0) a.EffortPro[f.Index] += effort; else a.EffortCon[f.Index] += effort;
        a.Stance[f.Index] = side;
        b.Pledged = true; b.Side = side; b.PledgeFarthings = Farthings;
        return null;
    }
}

/// <summary>
/// A speech, as labels. The arbiter (relay /classify or the local client) classifies the text once and sends only the labels and
/// a hash of the text; offline, the player picks labels from menus. The sim never sees or scores the text.
/// </summary>
public sealed record DebateSpeechCommand(long Tick, string Firm, string Act, string SpeechHash, SpeechLabels Labels) : DebateCommand(Tick, Firm, Act)
{
    internal override string? RunSeat(GameData data, WorldState s, Firm f, Debate d, int seat)
    {
        if (d.Phase != DebatePhase.Speech) return "it is not time for speeches.";
        var b = d.Bids[seat];
        if (b.Spoke || b.Abstained) return "you have already spoken.";
        if (b.Side == 0) b.Side = s.Politics.Acts[d.Act].Stance[f.Index];
        b.Spoke = true; b.Speech = Labels; b.SpeechHash = Hashing.Fnv1a.Hash64(SpeechHash ?? "");
        return null;
    }
}

/// <summary>One rebuttal: contest others' claims, or address factions already addressed. No new fronts.</summary>
public sealed record DebateRebuttalCommand(long Tick, string Firm, string Act, SpeechLabels Labels) : DebateCommand(Tick, Firm, Act)
{
    internal override string? RunSeat(GameData data, WorldState s, Firm f, Debate d, int seat)
    {
        if (d.Phase != DebatePhase.Rebuttal) return "it is not time for rebuttals.";
        var b = d.Bids[seat];
        if (b.Rebutted || b.Abstained || !b.Spoke) return "you cannot rebut now.";
        b.Rebutted = true; b.Rebuttal = Labels;
        return null;
    }
}

/// <summary>Stay out of the debate (pledges still count, at M = 1).</summary>
public sealed record DebateAbstainCommand(long Tick, string Firm, string Act) : DebateCommand(Tick, Firm, Act)
{
    internal override string? RunSeat(GameData data, WorldState s, Firm f, Debate d, int seat)
    {
        var b = d.Bids[seat];
        if (d.Phase == DebatePhase.Pledge) { b.Pledged = true; }
        if (b.Spoke) return "you have already spoken.";
        b.Abstained = true;
        return null;
    }
}

/// <summary>Host only (timer ran out): move the open debate to its next phase. Firm is ignored.</summary>
public sealed record DebateAdvanceCommand(long Tick, string Act) : SimCommand(Tick)
{
    internal override void Apply(GameData data, WorldState s)
    {
        var d = s.Politics.Debate;
        if (d is null || s.Politics.Acts[d.Act].Id != Act) { s.Log(-1, "Cannot do that: there is no debate on that bill."); return; }
        PoliticsSystem.Advance(data, s);
        PoliticsSystem.AutoAdvance(data, s);
    }
}

/// <summary>Player-chosen bill titles: whitespace collapsed, control characters dropped, length capped. Pure string work, so deterministic.</summary>
public static class BillTitle
{
    public const int MaxLength = 80;

    public static string? Clean(string? title)
    {
        if (title is null) return null;
        var sb = new System.Text.StringBuilder(title.Length);
        bool space = false;
        foreach (char ch in title)
        {
            if (ch < ' ' || ch == '\u007f' || char.IsWhiteSpace(ch)) { space = sb.Length > 0; continue; }
            if (space) { sb.Append(' '); space = false; }
            sb.Append(ch);
            if (sb.Length >= MaxLength) break;
        }
        return sb.Length == 0 ? null : sb.ToString();
    }
}
