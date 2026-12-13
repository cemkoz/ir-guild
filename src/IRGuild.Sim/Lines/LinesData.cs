using System.Text.Json;
using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;

namespace IRGuild.Sim.Lines;

// Raw shape of data/game/lines.json (schema: data/schemas/game/lines.schema.json), ADR-022. camelCase keys.
// Canal and railway lines as projects: a link era that names a project opens when the project's works are finished,
// not on its date. Money in farthings.

public sealed class LinesFile
{
    public string Calibration { get; init; } = "";
    public string? Notes { get; init; }
    /// <summary>Background promotion hazard: logit = slope × (year − promoteYear) + utilisationWeight × (u − ½), u = last year's tonnage / capacity.</summary>
    public decimal HazardSlopePerYear { get; init; } = 0.5m;
    public decimal UtilisationWeight { get; init; } = 1m;
    /// <summary>Share of the carriage on a line that the company keeps as net revenue (tolls, or rates less working expenses).</summary>
    public decimal TollShareOfCarriage { get; init; } = 0.5m;
    /// <summary>Logit of a line Act in Parliament before lobbying (private bills, ADR-011).</summary>
    public decimal ActAlpha { get; init; } = 1m;
    public List<LineProjectFile> Projects { get; init; } = new();
}

public sealed class LineLinkFile
{
    public string From { get; init; } = "";
    public string To { get; init; } = "";
    /// <summary>The link era (by its fromYear in links.json) that this project opens.</summary>
    public int FromYear { get; init; }
}

public sealed class LineProjectFile
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string Kind { get; init; } = "canal";
    public List<LineLinkFile> Links { get; init; } = new();
    public long CapitalFarthings { get; init; }
    public int BuildMonths { get; init; }
    /// <summary>First year anyone can promote it (the technology exists).</summary>
    public int AvailableYear { get; init; }
    /// <summary>Background hazard centre (fitted so hands-off openings centre on the historical year).</summary>
    public int PromoteYear { get; init; }
    /// <summary>Act passed before 1770: being built at the start, opens on its era's date.</summary>
    public bool Underway { get; init; }
    public long ActFeeFarthings { get; init; }
    /// <summary>Revenue not from goods (passengers, mails) as a multiple of goods revenue.</summary>
    public decimal OtherRevenueFactor { get; init; } = 1m;
    public string Calibration { get; init; } = "";
    public string? Notes { get; init; }
}

public sealed record LineProject(int Index, string Id, string Name, string Kind, (int Link, int Era)[] Eras, long CapitalFarthings,
    int BuildMonths, int AvailableYear, int PromoteYear, bool Underway, int HistoricalYear, long ActFeeFarthings, Fixed OtherRevenueFactor, string? Notes);

public sealed class LinesData
{
    public required LinesFile File { get; init; }
    public required LineProject[] Projects { get; init; }
    public Fixed HazardSlope { get; init; }
    public Fixed UtilisationWeight { get; init; }
    public Fixed TollShare { get; init; }
    public Fixed ActAlpha { get; init; }
    /// <summary>[link][era]: the project that opens this era, or -1.</summary>
    public required int[][] EraProject { get; init; }
    /// <summary>[link][era]: the project this era waits for (its own, or an earlier era of the same mode on the link), or -1.</summary>
    public required int[][] EraGate { get; init; }

    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase, ReadCommentHandling = JsonCommentHandling.Skip,
    };

    public static LinesData Parse(string json, GameData data) =>
        Resolve(JsonSerializer.Deserialize<LinesFile>(json, JsonOptions) ?? throw new GameDataException("Empty lines.json."), data);

    public static LinesData Resolve(LinesFile file, GameData data)
    {
        var eraProject = data.Links.Select(l => Enumerable.Repeat(-1, l.Eras.Length).ToArray()).ToArray();
        var projects = new List<LineProject>();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var p in file.Projects.OrderBy(p => p.Id, StringComparer.Ordinal))
        {
            if (!ids.Add(p.Id)) throw new GameDataException($"lines.json: project '{p.Id}' listed twice.");
            if (p.Kind is not ("canal" or "railway")) throw new GameDataException($"lines.json: {p.Id}: kind must be canal or railway.");
            if (p.CapitalFarthings <= 0 || p.BuildMonths <= 0 || p.Links.Count == 0)
                throw new GameDataException($"lines.json: {p.Id}: needs capital, build months and at least one link.");
            int ix = projects.Count;
            var eras = new List<(int, int)>();
            foreach (var l in p.Links)
            {
                int a = data.CityIndex(l.From), b = data.CityIndex(l.To);
                var link = data.Links.FirstOrDefault(x => (x.CityA == a && x.CityB == b) || (x.CityA == b && x.CityB == a))
                    ?? throw new GameDataException($"lines.json: {p.Id}: no link {l.From}-{l.To}.");
                int e = Array.FindIndex(link.Eras, x => x.FromYear == l.FromYear);
                if (e <= 0) throw new GameDataException($"lines.json: {p.Id}: link {l.From}-{l.To} has no era from {l.FromYear} after its first.");
                if (eraProject[link.Index][e] >= 0) throw new GameDataException($"lines.json: {p.Id}: era {l.From}-{l.To} {l.FromYear} already has a project.");
                eraProject[link.Index][e] = ix;
                eras.Add((link.Index, e));
            }
            int hist = eras.Min(x => data.Links[x.Item1].Eras[x.Item2].FromYear);
            projects.Add(new LineProject(ix, p.Id, p.Name, p.Kind, eras.ToArray(), p.CapitalFarthings, p.BuildMonths, p.AvailableYear,
                p.PromoteYear, p.Underway, hist, p.ActFeeFarthings, Fixed.FromDecimal(p.OtherRevenueFactor), p.Notes));
        }
        // A later era of the same mode on the link (more trains, a doubled line) waits for the project that brought the mode.
        var gate = new int[data.Links.Count][];
        for (int l = 0; l < data.Links.Count; l++)
        {
            var eras = data.Links[l].Eras;
            gate[l] = new int[eras.Length];
            for (int e = 0; e < eras.Length; e++)
            {
                gate[l][e] = eraProject[l][e];
                if (gate[l][e] >= 0) continue;
                for (int k = e - 1; k > 0; k--)
                    if (eraProject[l][k] >= 0 && eras[k].Mode == eras[e].Mode) { gate[l][e] = eraProject[l][k]; break; }
            }
        }
        return new LinesData
        {
            File = file, Projects = projects.ToArray(), EraProject = eraProject, EraGate = gate,
            HazardSlope = Fixed.FromDecimal(file.HazardSlopePerYear), UtilisationWeight = Fixed.FromDecimal(file.UtilisationWeight),
            TollShare = Fixed.FromDecimal(file.TollShareOfCarriage), ActAlpha = Fixed.FromDecimal(file.ActAlpha),
        };
    }

    public int ProjectIndex(string id)
    {
        foreach (var p in Projects) if (p.Id == id) return p.Index;
        return -1;
    }
}
