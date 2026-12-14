using System.Text.Json;
using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;

namespace IRGuild.Sim.Politics;

// Raw shape of data/game/politics.json (schema: data/schemas/game/politics.schema.json). camelCase JSON.
// Dictionaries here are only read once, in sorted key order, to build dense arrays; sim logic never iterates them.

public sealed record PoliticsFile(
    string Calibration,
    int SessionMonth,
    HazardFile Hazard,
    List<FactionFile> Factions,
    List<GroupFile> Groups,
    GrievanceFile Grievance,
    List<LeverFile> Levers,
    List<FrameFile> Frames,
    List<ActFile> Acts,
    BoroughFile Boroughs,
    PlaceFile Places,
    SeatFile Seats,
    BillFile Bills,
    PrivateActFile PrivateActs,
    LeagueFile Leagues,
    DebateFile Debate,
    string BreadCity,
    string BreadGood,
    Dictionary<string, string>? GoodFactions = null,
    Dictionary<string, string>? StartFactions = null,
    List<PartyFile>? Parties = null,
    decimal PartyCohesion = 0m,
    SpeechLexiconFile? Speech = null,
    AiBillFile? AiBills = null);

/// <summary>
/// The clerk's lexicon for free-text speeches (ADR-011 addendum: the clerk). Phrases are lowercase words; a trailing
/// <c>*</c> matches any word that starts with the stem. Keys are faction / frame ids.
/// </summary>
public sealed record SpeechLexiconFile(string Calibration, Dictionary<string, List<string>> Addressees, Dictionary<string, List<string>> Frames,
    List<string> Manipulation, List<AnachronismFile> Anachronisms, int MaxFrames = 2,
    List<string>? PopulationWords = null, List<string>? Dearer = null, List<string>? Cheaper = null,
    List<string>? Passed = null, List<string>? Negations = null);
public sealed record AnachronismFile(string Phrase, int FromYear, string? Source = null);

/// <summary>A parliamentary party (ADR-011 addendum: parties). Interests split between parties into blocs.</summary>
public sealed record PartyFile(string Id, string Name, string Adjective, List<PartyRenameFile>? Renames = null, string? Source = null);
public sealed record PartyRenameFile(int From, string Name, string Adjective);

public sealed record HazardFile(decimal Beta, decimal Gamma, decimal Theta, decimal TullockR, decimal BlockAdvantage,
    decimal OpinionDecay, decimal BaseOrganisedPounds, decimal DivisionGateOffset, decimal DivisionOffset,
    decimal BreadWeight, decimal ThreatWeight, decimal BreadMemory, decimal StatusEffortWeight);

/// <param name="Party">Share of the interest's members sitting with each party (normalised); omitted = no party split.</param>
/// <param name="Short">Short name used in bloc names ("landed interest" in "Tory landed interest").</param>
public sealed record FactionFile(string Id, string Name, decimal Seats, decimal Organisation, string? Notes = null,
    Dictionary<string, decimal>? Party = null, string? Short = null);

public sealed record GroupFile(string Id, string Name, decimal Weight, decimal BreadIncidence);

public sealed record GrievanceFile(decimal Persistence, decimal BreadSensitivity, decimal ThreatKappa, decimal ThreatMidpoint,
    decimal RiotScale, decimal RiotDamagePermille, decimal RevolutionScale, decimal RevolutionExpropriationPermille, string Calibration);

public sealed record LeverFile(string Id, string Name, bool InitiallyOn, decimal Visibility, Dictionary<string, decimal>? Incidence, string? Notes = null);

public sealed record FrameFile(string Id, string Name, int FromYear, Dictionary<string, decimal> Receptivity);

public sealed record ActEffectsFile(
    List<string>? LeversOff = null, List<string>? LeversOn = null,
    Dictionary<string, decimal>? SeatShift = null, decimal? MoneyEffortMultiplier = null,
    Dictionary<string, decimal>? GrievanceShift = null,
    Dictionary<string, int>? DutyPermille = null,
    List<string>? RegulatedBuildings = null, int? RegulationPermilleOfWages = null,
    List<string>? Flags = null);

public sealed record ActFile(string Id, string Name, int Year, bool Major, int ProposedFrom, int AgitationFrom,
    decimal Alpha, decimal OpinionInflow, Dictionary<string, decimal> Stakes, decimal BreadTrigger, decimal ThreatTrigger,
    List<string>? Requires, ActEffectsFile Effects, List<string>? RelevantGoods, string Calibration, string Source, string? Notes = null,
    Dictionary<string, decimal>? PartyLine = null);

public sealed record BoroughFile(int Count, long PriceFarthings, decimal PriceGrowth, string Lever, decimal SeatEffortPounds, string Calibration);
public sealed record PlaceFile(int Count, long CostFarthings, long SalaryPerYearFarthings, decimal MinSigma, string Lever, string Calibration);
public sealed record SeatFile(long ContestCostFarthings, decimal BaseChance, decimal SigmaWeight, int MaxSeatsPerFamily, string Calibration);
public sealed record BillFile(long ProposalFeeFarthings, long PatronageFeeFarthings, decimal Alpha, decimal OpinionInflow,
    decimal ProducerStake, decimal ConsumerStake, decimal RegulationStake, decimal BurdenAlpha, string Calibration,
    int MaxSessions = 3, int CooldownYears = 3);
/// <summary>
/// AI houses in Parliament (burden bills): when they bring one in, whom they aim at, and what they spend to pass or block one.
/// Human and AI houses are equally eligible targets.
/// </summary>
public sealed record AiBillFile(int ProposeMonth, decimal ChancePerYear, decimal HostilityChance, decimal MaxChance, decimal HostilityWeight,
    long MinCashFarthings, int Permille, decimal DefendShare, decimal PromoteShare, decimal MaxSpendShareOfCash, string Calibration);
public sealed record PrivateActFile(Dictionary<string, long> FeeFarthings, decimal Alpha, decimal ScarcityWeight, int MaxSessions, string Calibration);
public sealed record LeagueFile(long FoundCostFarthings, decimal MemberEffortMultiplier, decimal OpinionPerMember, decimal HostilityDiscount, string Calibration);
public sealed record DebateFile(decimal MinMultiplier, decimal MaxMultiplier, decimal Gain, decimal FrameDecay, decimal EvidenceBonus,
    decimal FalseClaimPenalty, decimal RefutationBonus, int MaxClaims, decimal AnachronismPenalty, decimal RebuttalWeight,
    decimal ClaimTolerance, decimal SwingStakeBand, string Calibration);

public sealed record AiBills(int ProposeMonth, Fixed ChancePerYear, Fixed HostilityChance, Fixed MaxChance, Fixed HostilityWeight,
    long MinCashFarthings, int Permille, Fixed DefendShare, Fixed PromoteShare, Fixed MaxSpendShareOfCash);

public sealed record Faction(int Index, string Id, string Name, Fixed Seats, Fixed Organisation)
{
    /// <summary>Share of this interest's members in each party (sums to 1), empty when parties are off.</summary>
    public Fixed[] PartyShare { get; init; } = Array.Empty<Fixed>();
    public string Short { get; init; } = "";
}

/// <summary>A party; its name and adjective change over time (Tories → Conservatives, Whigs → Liberals).</summary>
public sealed record Party(int Index, string Id, string Name, string Adjective, (int From, string Name, string Adjective)[] Renames)
{
    public (string Name, string Adjective) In(int year)
    {
        var r = (Name, Adjective);
        foreach (var x in Renames) if (year >= x.From) r = (x.Name, x.Adjective);
        return r;
    }
}
public sealed record Group(int Index, string Id, string Name, Fixed Weight, Fixed BreadIncidence);
public sealed record Lever(int Index, string Id, string Name, bool InitiallyOn, Fixed Visibility, Fixed[] Incidence);
public sealed record Frame(int Index, string Id, string Name, int FromYear, Fixed[] Receptivity);

public sealed record ActEffects(int[] LeversOff, int[] LeversOn, Fixed[] SeatShift, Fixed MoneyEffortMultiplier, Fixed[] GrievanceShift,
    (int Good, int Permille)[] Duties, int[] RegulatedBuildings, int RegulationPermille, string[] Flags)
{
    public static ActEffects None(int factions, int groups) =>
        new(Array.Empty<int>(), Array.Empty<int>(), new Fixed[factions], Fixed.One, new Fixed[groups],
            Array.Empty<(int, int)>(), Array.Empty<int>(), 0, Array.Empty<string>());
}

/// <summary>A public Act in the register (historical, abstracted into game effects).</summary>
public sealed record ActDef(int Index, string Id, string Name, int Year, bool Major, int ProposedFrom, int AgitationFrom,
    Fixed Alpha, Fixed OpinionInflow, Fixed[] Stakes, Fixed BreadTrigger, Fixed ThreatTrigger, int[] Requires,
    ActEffects Effects, int[] RelevantGoods, string Calibration)
{
    /// <summary>The party line on a "party question", per party in [-1, 1]; null = a free vote (no whip).</summary>
    public Fixed[]? PartyLine { get; init; }
}

/// <summary>Resolved politics data (dense arrays in canonical id order). Empty = politics switched off.</summary>
public sealed class PoliticsData
{
    public static readonly PoliticsData Empty = new();
    public bool Enabled => Acts.Length > 0;

    public int SessionMonth { get; init; } = 6;
    public Fixed Beta, Gamma, Theta, TullockR = Fixed.Half, BlockAdvantage = Fixed.One, OpinionDecay, BaseOrganisedPounds,
        DivisionGateOffset, DivisionOffset, BreadWeight, ThreatWeight, BreadMemory, StatusEffortWeight;
    public int BreadCity = -1, BreadGood = -1;
    public Faction[] Factions { get; init; } = Array.Empty<Faction>();
    /// <summary>Parties (ADR-011 addendum). Empty = no party model; bloc leans then equal interest stakes.</summary>
    public Party[] Parties { get; init; } = Array.Empty<Party>();
    /// <summary>Weight c of the party line in a bloc's lean on a party question: lean = (1−c)·stake + c·line.</summary>
    public Fixed PartyCohesion;
    public Group[] Groups { get; init; } = Array.Empty<Group>();
    public Fixed GrievancePersistence, BreadSensitivity, ThreatKappa, ThreatMidpoint, RiotScale, RevolutionScale;
    public long RiotDamagePermille, RevolutionExpropriationPermille;
    public Lever[] Levers { get; init; } = Array.Empty<Lever>();
    public Frame[] Frames { get; init; } = Array.Empty<Frame>();
    public ActDef[] Acts { get; init; } = Array.Empty<ActDef>();
    public BoroughFile Boroughs { get; init; } = null!;
    public int BoroughLever, PlaceLever;
    public Fixed BoroughPriceGrowth, BoroughSeatEffortPounds;
    public PlaceFile Places { get; init; } = null!;
    public Fixed PlaceMinSigma;
    public SeatFile Seats { get; init; } = null!;
    public Fixed SeatBaseChance, SeatSigmaWeight;
    public BillFile Bills { get; init; } = null!;
    /// <summary>Cem 2026-12-13: a house brings in at most one bill per <see cref="BillCooldownYears"/>; a family's bill lapses
    /// (an early register Act falls back into the register) after <see cref="BillMaxSessions"/> sessions without passing.</summary>
    public int BillMaxSessions = 3, BillCooldownYears = 3;
    public Fixed BillAlpha, BillOpinionInflow, ProducerStake, ConsumerStake, RegulationStake, BurdenAlpha;
    /// <summary>AI houses' burden bills; null = AI houses stay out of Parliament.</summary>
    public AiBills? Ai { get; init; }
    public long[] PrivateFeeByKind { get; init; } = Array.Empty<long>();
    public Fixed PrivateAlpha, PrivateScarcityWeight;
    public int PrivateMaxSessions;
    public long LeagueFoundCost;
    public Fixed LeagueMemberMult, LeagueOpinionPerMember, LeagueHostilityDiscount;
    public Fixed DebateMin = Fixed.FromDecimal(0.8m), DebateMax = Fixed.FromDecimal(1.3m), DebateGain, FrameDecay, EvidenceBonus,
        FalseClaimPenalty, RefutationBonus, AnachronismPenalty, RebuttalWeight, ClaimTolerance, SwingStakeBand;
    public int MaxClaims = 3;
    /// <summary>The clerk's lexicon (free-text speeches → labels). Null = free text goes in unlabelled.</summary>
    public SpeechLexiconFile? Speech { get; init; }
    /// <summary>Faction whose members produce each good (stakes for bounty/duty bills), -1 = none.</summary>
    public int[] GoodFaction { get; init; } = Array.Empty<int>();
    /// <summary>Faction of each start option (player families); AI firms are manufacturers.</summary>
    public Dictionary<string, int> StartFaction { get; init; } = new(StringComparer.Ordinal);
    public int ManufacturerFaction = -1, LandedFaction = -1, RadicalFaction = -1;

    public int ActIndex(string id) { for (int i = 0; i < Acts.Length; i++) if (Acts[i].Id == id) return i; return -1; }
    public int FactionIndex(string id) { for (int i = 0; i < Factions.Length; i++) if (Factions[i].Id == id) return i; return -1; }
    public int FrameIndex(string id) { for (int i = 0; i < Frames.Length; i++) if (Frames[i].Id == id) return i; return -1; }
    public int LeverIndex(string id) { for (int i = 0; i < Levers.Length; i++) if (Levers[i].Id == id) return i; return -1; }

    private static readonly JsonSerializerOptions Opts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase, ReadCommentHandling = JsonCommentHandling.Skip,
    };

    public static PoliticsFile Parse(string json) =>
        JsonSerializer.Deserialize<PoliticsFile>(json, Opts) ?? throw new GameDataException("Empty politics.json");

    public static PoliticsFile Parse(Stream json) =>
        JsonSerializer.Deserialize<PoliticsFile>(json, Opts) ?? throw new GameDataException("Empty politics.json");

    public static PoliticsData Build(PoliticsFile f, GameData g)
    {
        static Fixed F(decimal d) => Fixed.FromDecimal(d);
        var parties = (f.Parties ?? new()).OrderBy(x => x.Id, StringComparer.Ordinal)
            .Select((x, i) => new Party(i, x.Id, x.Name, x.Adjective,
                (x.Renames ?? new()).OrderBy(r => r.From).Select(r => (r.From, r.Name, r.Adjective)).ToArray())).ToArray();
        int Pty(string id) { for (int i = 0; i < parties.Length; i++) if (parties[i].Id == id) return i; throw new GameDataException($"politics: unknown party '{id}'."); }
        Fixed[] ByParty(Dictionary<string, decimal>? d)
        {
            var a = new Fixed[parties.Length];
            if (d != null) foreach (var k in d.Keys.OrderBy(k => k, StringComparer.Ordinal)) a[Pty(k)] = F(d[k]);
            return a;
        }
        Fixed[] Shares(FactionFile x)
        {
            if (parties.Length == 0) return Array.Empty<Fixed>();
            if (x.Party is null) throw new GameDataException($"politics: faction '{x.Id}' needs a party split when parties are defined.");
            var a = ByParty(x.Party);
            Fixed sum = Fixed.Zero;
            foreach (var v in a) { if (v < Fixed.Zero) throw new GameDataException($"politics: negative party share for '{x.Id}'."); sum += v; }
            if (sum <= Fixed.Zero) throw new GameDataException($"politics: party shares for '{x.Id}' sum to zero.");
            for (int i = 0; i < a.Length; i++) a[i] = a[i] / sum;
            return a;
        }
        var factions = f.Factions.OrderBy(x => x.Id, StringComparer.Ordinal)
            .Select((x, i) => new Faction(i, x.Id, x.Name, F(x.Seats), F(x.Organisation)) { PartyShare = Shares(x), Short = x.Short ?? x.Name }).ToArray();
        var groups = f.Groups.OrderBy(x => x.Id, StringComparer.Ordinal)
            .Select((x, i) => new Group(i, x.Id, x.Name, F(x.Weight), F(x.BreadIncidence))).ToArray();
        int Fac(string id) { for (int i = 0; i < factions.Length; i++) if (factions[i].Id == id) return i; throw new GameDataException($"politics: unknown faction '{id}'."); }
        int Grp(string id) { for (int i = 0; i < groups.Length; i++) if (groups[i].Id == id) return i; throw new GameDataException($"politics: unknown group '{id}'."); }
        Fixed[] ByFaction(Dictionary<string, decimal>? d)
        {
            var a = new Fixed[factions.Length];
            if (d != null) foreach (var k in d.Keys.OrderBy(k => k, StringComparer.Ordinal)) a[Fac(k)] = F(d[k]);
            return a;
        }
        Fixed[] ByGroup(Dictionary<string, decimal>? d)
        {
            var a = new Fixed[groups.Length];
            if (d != null) foreach (var k in d.Keys.OrderBy(k => k, StringComparer.Ordinal)) a[Grp(k)] = F(d[k]);
            return a;
        }
        var levers = f.Levers.OrderBy(x => x.Id, StringComparer.Ordinal)
            .Select((x, i) => new Lever(i, x.Id, x.Name, x.InitiallyOn, F(x.Visibility), ByGroup(x.Incidence))).ToArray();
        int Lev(string id) { for (int i = 0; i < levers.Length; i++) if (levers[i].Id == id) return i; throw new GameDataException($"politics: unknown lever '{id}'."); }
        var frames = f.Frames.OrderBy(x => x.Id, StringComparer.Ordinal)
            .Select((x, i) => new Frame(i, x.Id, x.Name, x.FromYear, ByFaction(x.Receptivity))).ToArray();
        var actFiles = f.Acts.OrderBy(x => x.Id, StringComparer.Ordinal).ToList();
        if (actFiles.Select(a => a.Id).Distinct().Count() != actFiles.Count) throw new GameDataException("politics: duplicate act id.");
        int ActIx(string id) { int i = actFiles.FindIndex(a => a.Id == id); return i >= 0 ? i : throw new GameDataException($"politics: unknown act '{id}'."); }
        int Bt(string id) { try { return g.BuildingTypeIndex(id); } catch (GameDataException) { throw new GameDataException($"politics: unknown building type '{id}'."); } }
        int Gd(string id) { try { return g.GoodIndex(id); } catch (GameDataException) { throw new GameDataException($"politics: unknown good '{id}'."); } }
        var acts = actFiles.Select((a, i) =>
        {
            var e = a.Effects;
            var eff = new ActEffects(
                (e.LeversOff ?? new()).Select(Lev).ToArray(), (e.LeversOn ?? new()).Select(Lev).ToArray(),
                ByFaction(e.SeatShift), e.MoneyEffortMultiplier is { } m ? F(m) : Fixed.One, ByGroup(e.GrievanceShift),
                (e.DutyPermille ?? new()).Keys.OrderBy(k => k, StringComparer.Ordinal).Select(k => (Gd(k), e.DutyPermille![k])).ToArray(),
                (e.RegulatedBuildings ?? new()).Select(Bt).ToArray(), e.RegulationPermilleOfWages ?? 0,
                (e.Flags ?? new()).ToArray());
            return new ActDef(i, a.Id, a.Name, a.Year, a.Major, a.ProposedFrom, a.AgitationFrom, F(a.Alpha), F(a.OpinionInflow),
                ByFaction(a.Stakes), F(a.BreadTrigger), F(a.ThreatTrigger), (a.Requires ?? new()).Select(ActIx).ToArray(), eff,
                (a.RelevantGoods ?? new()).Select(Gd).ToArray(), a.Calibration)
            { PartyLine = a.PartyLine is null || parties.Length == 0 ? null : ByParty(a.PartyLine) };
        }).ToArray();
        var goodFaction = Enumerable.Repeat(-1, g.Goods.Count).ToArray();
        if (f.GoodFactions != null) foreach (var k in f.GoodFactions.Keys.OrderBy(k => k, StringComparer.Ordinal)) goodFaction[Gd(k)] = Fac(f.GoodFactions[k]);
        var startFaction = new Dictionary<string, int>(StringComparer.Ordinal);
        if (f.StartFactions != null) foreach (var k in f.StartFactions.Keys) startFaction[k] = Fac(f.StartFactions[k]);
        var fee = new long[GameData.PlotKindNames.Length];
        for (int k = 0; k < fee.Length; k++)
            fee[k] = f.PrivateActs.FeeFarthings.TryGetValue(GameData.PlotKindNames[k], out var v) ? v : -1;
        var h = f.Hazard; var gr = f.Grievance; var d = f.Debate;
        if (f.PartyCohesion is < 0m or > 1m) throw new GameDataException("politics: partyCohesion must be in [0, 1].");
        if (f.SessionMonth is < 0 or > 11) throw new GameDataException("politics: sessionMonth must be 0–11.");
        if (d.MinMultiplier > 1m || d.MaxMultiplier < 1m) throw new GameDataException("politics: debate multiplier bounds must bracket 1.");
        int OptFac(string id) { for (int i = 0; i < factions.Length; i++) if (factions[i].Id == id) return i; return -1; }
        SpeechLexiconFile? Lexicon(SpeechLexiconFile? x)
        {
            if (x is null) return null;
            foreach (var k in x.Addressees.Keys) if (OptFac(k) < 0) throw new GameDataException($"politics: speech lexicon names unknown faction '{k}'.");
            foreach (var k in x.Frames.Keys) if (!frames.Any(fr => fr.Id == k)) throw new GameDataException($"politics: speech lexicon names unknown frame '{k}'.");
            if (x.MaxFrames < 1) throw new GameDataException("politics: speech maxFrames must be at least 1.");
            return x;
        }
        return new PoliticsData
        {
            SessionMonth = f.SessionMonth,
            Beta = F(h.Beta), Gamma = F(h.Gamma), Theta = F(h.Theta), TullockR = F(h.TullockR), BlockAdvantage = F(h.BlockAdvantage),
            OpinionDecay = F(h.OpinionDecay), BaseOrganisedPounds = F(h.BaseOrganisedPounds), DivisionGateOffset = F(h.DivisionGateOffset),
            DivisionOffset = F(h.DivisionOffset), BreadWeight = F(h.BreadWeight), ThreatWeight = F(h.ThreatWeight), BreadMemory = F(h.BreadMemory), StatusEffortWeight = F(h.StatusEffortWeight),
            BreadCity = g.CityIndex(f.BreadCity), BreadGood = Gd(f.BreadGood),
            Factions = factions, Groups = groups, Parties = parties, PartyCohesion = F(f.PartyCohesion),
            GrievancePersistence = F(gr.Persistence), BreadSensitivity = F(gr.BreadSensitivity), ThreatKappa = F(gr.ThreatKappa),
            ThreatMidpoint = F(gr.ThreatMidpoint), RiotScale = F(gr.RiotScale), RiotDamagePermille = (long)gr.RiotDamagePermille,
            RevolutionScale = F(gr.RevolutionScale), RevolutionExpropriationPermille = (long)gr.RevolutionExpropriationPermille,
            Levers = levers, Frames = frames, Acts = acts,
            Boroughs = f.Boroughs, BoroughLever = Lev(f.Boroughs.Lever), BoroughPriceGrowth = F(f.Boroughs.PriceGrowth),
            BoroughSeatEffortPounds = F(f.Boroughs.SeatEffortPounds),
            Places = f.Places, PlaceLever = Lev(f.Places.Lever), PlaceMinSigma = F(f.Places.MinSigma),
            Seats = f.Seats, SeatBaseChance = F(f.Seats.BaseChance), SeatSigmaWeight = F(f.Seats.SigmaWeight),
            Bills = f.Bills, BillMaxSessions = f.Bills.MaxSessions, BillCooldownYears = f.Bills.CooldownYears, BillAlpha = F(f.Bills.Alpha), BillOpinionInflow = F(f.Bills.OpinionInflow), ProducerStake = F(f.Bills.ProducerStake),
            ConsumerStake = F(f.Bills.ConsumerStake), RegulationStake = F(f.Bills.RegulationStake), BurdenAlpha = F(f.Bills.BurdenAlpha),
            PrivateFeeByKind = fee, PrivateAlpha = F(f.PrivateActs.Alpha), PrivateScarcityWeight = F(f.PrivateActs.ScarcityWeight),
            PrivateMaxSessions = f.PrivateActs.MaxSessions,
            LeagueFoundCost = f.Leagues.FoundCostFarthings, LeagueMemberMult = F(f.Leagues.MemberEffortMultiplier),
            LeagueOpinionPerMember = F(f.Leagues.OpinionPerMember), LeagueHostilityDiscount = F(f.Leagues.HostilityDiscount),
            DebateMin = F(d.MinMultiplier), DebateMax = F(d.MaxMultiplier), DebateGain = F(d.Gain), FrameDecay = F(d.FrameDecay),
            EvidenceBonus = F(d.EvidenceBonus), FalseClaimPenalty = F(d.FalseClaimPenalty), RefutationBonus = F(d.RefutationBonus),
            MaxClaims = d.MaxClaims, AnachronismPenalty = F(d.AnachronismPenalty), RebuttalWeight = F(d.RebuttalWeight),
            ClaimTolerance = F(d.ClaimTolerance), SwingStakeBand = F(d.SwingStakeBand),
            GoodFaction = goodFaction, StartFaction = startFaction, Speech = Lexicon(f.Speech),
            Ai = f.AiBills is { } ai ? new AiBills(ai.ProposeMonth, F(ai.ChancePerYear), F(ai.HostilityChance), F(ai.MaxChance),
                F(ai.HostilityWeight), ai.MinCashFarthings, ai.Permille, F(ai.DefendShare), F(ai.PromoteShare), F(ai.MaxSpendShareOfCash)) : null,
            ManufacturerFaction = OptFac("manufacturers"), LandedFaction = OptFac("landed"), RadicalFaction = OptFac("radicals"),
        };
    }
}
