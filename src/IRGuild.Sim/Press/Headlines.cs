using System.Text.Json;
using IRGuild.Sim.Data;

namespace IRGuild.Sim.Press;

// Historical headlines (ADR-036): stories from Britain 1770–1914 that the papers print as flavour, either on their historical date or
// when the matching thing happens in this game. Raw shape of data/game/headlines.json (schema: data/schemas/game/headlines.schema.json).

public sealed class HeadlinesFile
{
    public string Calibration { get; init; } = "";
    public string? Notes { get; init; }
    public List<StoryDef> Stories { get; init; } = new();
}

public sealed class StoryText { public string? Headline { get; init; } public string? Body { get; init; } }

public sealed class StoryDef
{
    public string Id { get; init; } = "";
    /// <summary>"YYYY-MM-DD" or "YYYY-MM": the day the story reached the British papers. Exactly one of Date and On.</summary>
    public string? Date { get; init; }
    /// <summary>A game event that prints the story: "act:&lt;id&gt;" (passed), "line:&lt;id&gt;" (opened), "panic:&lt;year&gt;" (the
    /// panic of that shock year begins).</summary>
    public string? On { get; init; }
    public string Category { get; init; } = "";
    public string Headline { get; init; } = "";
    public string Body { get; init; } = "";
    public StoryText? Whig { get; init; }
    public StoryText? Tory { get; init; }
    /// <summary>Conditions that must all hold when the story is due: "act:&lt;id&gt;" passed, "lever:&lt;id&gt;" on, "line:&lt;id&gt;" open.</summary>
    public List<string> Requires { get; init; } = new();
    /// <summary>Conditions any one of which suppresses the story (it is then dropped, never printed late).</summary>
    public List<string> Excludes { get; init; } = new();
    public string? Source { get; init; }
}

public enum CondKind { Act = 0, Lever = 1, Line = 2, Panic = 3 }

/// <summary>A resolved condition. Index: Politics.Acts def index (Act), lever index, line project index, credit shock index (Panic).
/// Id keeps the Act's id, since live Acts are found by id.</summary>
public readonly record struct StoryCond(CondKind Kind, int Index, string Id);

public sealed class Story
{
    public required StoryDef Def { get; init; }
    /// <summary>Tick the story falls due, or −1 for a story set off by a game event.</summary>
    public long Tick { get; init; } = -1;
    public StoryCond? Trigger { get; init; }
    public StoryCond[] Requires { get; init; } = Array.Empty<StoryCond>();
    public StoryCond[] Excludes { get; init; } = Array.Empty<StoryCond>();
    public Section Section { get; init; }
}

/// <summary>Resolved headlines, in data order (the file is kept in date order; event-set stories follow).</summary>
public sealed class HeadlinesData
{
    public static readonly string[] Categories =
    {
        "war", "politics", "unrest", "economy", "empire", "crime", "scandal", "disaster", "royal", "science", "technology",
        "exploration", "sport", "arts", "religion", "society", "health",
    };

    public required HeadlinesFile File { get; init; }
    public required Story[] Stories { get; init; }
    public int Count => Stories.Length;

    public int IndexOf(string id) { for (int i = 0; i < Stories.Length; i++) if (Stories[i].Def.Id == id) return i; return -1; }

    /// <summary>The day a calendar date falls on in the game clock (12 months of 28 days): the day of the month is scaled to 28.</summary>
    public static long TickOf(int startYear, int year, int month, int day) =>
        (long)(year - startYear) * GameClock.DaysPerYear + (long)(month - 1) * GameClock.DaysPerMonth + (day - 1) * GameClock.DaysPerMonth / 31;

    public static HeadlinesData Parse(string json, GameData data)
    {
        var file = JsonSerializer.Deserialize<HeadlinesFile>(json, PressData.JsonOptions) ?? throw new GameDataException("Empty headlines.json.");
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var stories = new Story[file.Stories.Count];
        for (int i = 0; i < stories.Length; i++)
        {
            var d = file.Stories[i];
            string where = $"headlines.json: story '{d.Id}'";
            if (!ids.Add(d.Id)) throw new GameDataException($"{where} listed twice.");
            if ((d.Date is null) == (d.On is null)) throw new GameDataException($"{where} needs exactly one of date and on.");
            if (Array.IndexOf(Categories, d.Category) < 0) throw new GameDataException($"{where}: unknown category '{d.Category}'.");
            if (d.Headline.Length == 0 || d.Body.Length == 0) throw new GameDataException($"{where} needs a headline and a body.");
            long tick = -1;
            if (d.Date is not null)
            {
                var parts = d.Date.Split('-');
                if (parts.Length is < 2 or > 3 || !int.TryParse(parts[0], out int y) || !int.TryParse(parts[1], out int m) || m is < 1 or > 12)
                    throw new GameDataException($"{where}: bad date '{d.Date}'.");
                int day = 1;
                if (parts.Length == 3 && (!int.TryParse(parts[2], out day) || day is < 1 or > 31)) throw new GameDataException($"{where}: bad date '{d.Date}'.");
                tick = TickOf(data.Economy.StartYear, y, m, day);
            }
            StoryCond? trigger = d.On is null ? null : Resolve(d.On, data, where, allowPanic: true);
            stories[i] = new Story
            {
                Def = d, Tick = tick, Trigger = trigger,
                Requires = d.Requires.Select(c => Resolve(c, data, where, false)).ToArray(),
                Excludes = d.Excludes.Select(c => Resolve(c, data, where, false)).ToArray(),
                Section = d.Category switch
                {
                    "politics" or "unrest" => Section.Politics,
                    "economy" => Section.Business,
                    _ => Section.News,
                },
            };
        }
        return new HeadlinesData { File = file, Stories = stories };
    }

    private static StoryCond Resolve(string cond, GameData data, string where, bool allowPanic)
    {
        int colon = cond.IndexOf(':');
        if (colon <= 0) throw new GameDataException($"{where}: bad condition '{cond}'.");
        string kind = cond[..colon], id = cond[(colon + 1)..];
        int ix;
        switch (kind)
        {
            case "act":
                ix = data.Politics.ActIndex(id);
                if (ix < 0) throw new GameDataException($"{where}: no Act '{id}' in politics.json.");
                return new StoryCond(CondKind.Act, ix, id);
            case "lever":
                ix = data.Politics.LeverIndex(id);
                if (ix < 0) throw new GameDataException($"{where}: no lever '{id}' in politics.json.");
                return new StoryCond(CondKind.Lever, ix, id);
            case "line":
                ix = -1;
                if (data.Lines is not null) for (int p = 0; p < data.Lines.Projects.Length; p++) if (data.Lines.Projects[p].Id == id) ix = p;
                if (ix < 0) throw new GameDataException($"{where}: no line '{id}' in lines.json.");
                return new StoryCond(CondKind.Line, ix, id);
            case "panic" when allowPanic:
                ix = -1;
                if (data.Credit is not null && int.TryParse(id, out int year))
                {
                    var shocks = data.Credit.File.Panics.Shocks;
                    for (int k = 0; k < shocks.Count; k++) if (shocks[k].Year == year) ix = k;
                }
                if (ix < 0) throw new GameDataException($"{where}: no panic shock for year '{id}' in lenders.json.");
                return new StoryCond(CondKind.Panic, ix, id);
            default:
                throw new GameDataException($"{where}: unknown condition kind '{kind}'.");
        }
    }
}
