using IRGuild.Sim.Data;
using IRGuild.Sim.Dynasty;
using IRGuild.Sim.Systems;

namespace IRGuild.Sim;

/// <summary>
/// A player's start (ADR-032): a preset family (scenario + dynasty start option) with an optional home town and an optional
/// main expertise for the head. Wire form: <c>preset[/town[/expertise]]</c>, e.g. <c>gentry/newcastle/mining</c> or
/// <c>merchant//trade</c>; an empty segment keeps the preset's own choice. <see cref="Canonical"/> drops choices equal to the
/// preset's, so a bare preset id ("merchant") is the same start as before ADR-032 and replays old saves bit for bit.
/// </summary>
public sealed record StartSpec(string Preset, string? Town = null, string? Expertise = null)
{
    public const char Separator = '/';

    /// <summary>Parses the wire form. Does not check ids against data; <see cref="Resolve"/> does.</summary>
    public static StartSpec Parse(string text)
    {
        var parts = (text ?? "").Trim().Split(Separator);
        if (parts.Length > 3) throw new ArgumentException($"Start '{text}' has more than three parts (preset/town/expertise).");
        static string? Seg(string[] p, int i) => i < p.Length && p[i].Trim().Length > 0 ? p[i].Trim() : null;
        return new StartSpec(Seg(parts, 0) ?? "", Seg(parts, 1), Seg(parts, 2));
    }

    public override string ToString() =>
        Expertise != null ? $"{Preset}{Separator}{Town}{Separator}{Expertise}" : Town != null ? $"{Preset}{Separator}{Town}" : Preset;

    /// <summary>The preset's own home town (city id) and the head's main expertise (industry id, or null without dynasty data).</summary>
    public static (string Town, string? Expertise) PresetDefaults(GameData data, string preset)
    {
        var opt = data.Scenario.StartOptions.FirstOrDefault(o => o.Id == preset)
            ?? throw new ArgumentException($"Unknown start option '{preset}'.");
        return (data.Cities[opt.HomeCity].Id, MainExpertise(data.Dynasty, FamilyOf(data.Dynasty, preset)));
    }

    /// <summary>Towns a family may start in: British towns with building plots (not overseas ports).</summary>
    public static IEnumerable<City> Towns(GameData data) => data.Cities.Where(c => !c.Abroad && c.PlotIds.Length > 0);

    /// <summary>Industries a head may be expert in (dynasty.json industries), or none without dynasty data.</summary>
    public static IEnumerable<IndustryDef> Expertises(GameData data) => data.Dynasty?.File.Industries ?? Enumerable.Empty<IndustryDef>();

    /// <summary>Same start, with choices equal to the preset's own dropped. Throws ArgumentException on an unknown id.</summary>
    public StartSpec Canonical(GameData data) => Resolve(data).Spec;

    /// <summary>Checks the ids and builds the firm and family this start gives.</summary>
    public ResolvedStart Resolve(GameData data)
    {
        var scen = data.Scenario;
        var opt = scen.StartOptions.FirstOrDefault(o => o.Id == Preset)
            ?? throw new ArgumentException($"Unknown start option '{Preset}'.");
        int home = opt.HomeCity;
        if (Town != null)
        {
            var c = Towns(data).FirstOrDefault(c => c.Id == Town)
                ?? throw new ArgumentException($"'{Town}' is not a town a family can start in.");
            home = c.Index;
        }
        var dd = data.Dynasty;
        var baseFamily = FamilyOf(dd, Preset);
        string? main = MainExpertise(dd, baseFamily);
        string? expertise = null;
        if (Expertise != null)
        {
            if (dd is null || dd.File.Industries.All(i => i.Id != Expertise))
                throw new ArgumentException($"'{Expertise}' is not an industry a family can be expert in.");
            expertise = Expertise == main ? null : Expertise;
        }
        var spec = new StartSpec(Preset, home == opt.HomeCity ? null : data.Cities[home].Id, expertise);

        // Starting works move with the family. Works the new town cannot hold (no deposits) are sold before the start: the
        // family gets their build cost in cash instead, so a town choice never destroys wealth.
        long cash = opt.Cash;
        var works = new List<(int City, int Type)>();
        foreach (var (city, type) in opt.Buildings)
        {
            int c = city == opt.HomeCity ? home : city;
            var bt = data.BuildingTypes[type];
            if (FirmActions.CanBuildAt(data, c, bt) && data.Cities[c].PlotKinds.Any(bt.FitsPlot)) works.Add((c, type));
            else cash += bt.BuildCostFarthings;
        }
        var family = baseFamily is null || expertise is null || main is null ? baseFamily : SwapExpertise(baseFamily, main, expertise);
        return new ResolvedStart(spec, opt, cash, home, works.ToArray(), family);
    }

    private static FamilySpec? FamilyOf(DynastyData? dd, string preset) =>
        dd is null ? null : dd.File.StartOptions.FirstOrDefault(o => o.Id == preset) ?? dd.File.StartOptions.FirstOrDefault();

    /// <summary>The head's highest know-how (ties: first industry in dynasty.json order).</summary>
    private static string? MainExpertise(DynastyData? dd, FamilySpec? fam)
    {
        var head = fam?.Members.FirstOrDefault(m => m.Role == "head");
        if (dd is null || head is null || head.KnowHow.Count == 0) return null;
        string? best = null;
        decimal top = decimal.MinValue;
        foreach (var ind in dd.File.Industries)
            if (head.KnowHow.TryGetValue(ind.Id, out var v) && v > top) { top = v; best = ind.Id; }
        return best;
    }

    /// <summary>Exchanges two industries' know-how in every member, so levels (and the family's total skill) are unchanged.</summary>
    private static FamilySpec SwapExpertise(FamilySpec f, string from, string to) => new()
    {
        Id = f.Id, Surname = f.Surname, Class = f.Class, Denomination = f.Denomination, Status = f.Status,
        LandFarthings = f.LandFarthings, LandHeldYears = f.LandHeldYears, CountryHouse = f.CountryHouse, Title = f.Title,
        LandShareOfSurplus = f.LandShareOfSurplus,
        Members = f.Members.Select(m =>
        {
            var kh = new Dictionary<string, decimal>();
            foreach (var (k, v) in m.KnowHow.OrderBy(kv => kv.Key, StringComparer.Ordinal)) kh[k == from ? to : k == to ? from : k] = v;
            return new MemberSpec { Role = m.Role, Sex = m.Sex, Age = m.Age, Name = m.Name, KnowHow = kh };
        }).ToList(),
    };
}

/// <summary>What a <see cref="StartSpec"/> gives: canonical spec, preset, cash (farthings), home town, free works, family.</summary>
public sealed record ResolvedStart(StartSpec Spec, StartOption Preset, long Cash, int HomeCity, (int City, int Type)[] Buildings,
    FamilySpec? Family);
