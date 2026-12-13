using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;

namespace IRGuild.Client;

/// <summary>Display data for the Arts page, generated from data/history/technologies.yaml by
/// tools/art/compendium_data.py. Display-only; the sim does not read it.</summary>
public sealed class ArtsData
{
    public sealed record Input(string Good, double? Qty, string Unit);
    public sealed record Diffusion(int? Year, string Metric, string Value, string Source);
    public sealed record Method(string Id, string Name, string FullName, string Does, string Family, int Era, string Kind, string Building, string Art,
        string Inventor, int? InventionYear, int? Year, string Place, string[] Replaces, string[] Requires,
        string OutputGood, string OutputUnit, double? LabourHours, double?[]? LabourRange, string Skill,
        double? CapitalPounds, string CapitalNote, string Power, double? Horsepower, double? CoalPerUnit, string CoalUnit,
        Input[] Inputs, string MethodSource, string Confidence, Diffusion[] Diffusion, string Notes, string[] Sources)
    {
        public int SortYear => Year ?? InventionYear ?? 1770;
        public bool IsUpgrade => Kind == "upgrade";
    }
    public sealed record Family(string Id, string Name, string Group, string[] SimTypes);
    private sealed record FileShape(string Source, Family[] Families, Method[] Methods);

    public IReadOnlyList<Family> Families { get; }
    public IReadOnlyList<Method> Methods { get; }
    private readonly Dictionary<string, Method> _byId;

    private ArtsData(FileShape f)
    {
        Families = f.Families;
        Methods = f.Methods.OrderBy(m => m.SortYear).ThenBy(m => m.Id, StringComparer.Ordinal).ToArray();
        _byId = Methods.ToDictionary(m => m.Id);
    }

    public Method? Get(string id) => _byId.TryGetValue(id, out var m) ? m : null;
    public IEnumerable<Method> InFamily(string family) => Methods.Where(m => m.Family == family);

    private static ArtsData? _cached;
    public static ArtsData Load()
    {
        if (_cached != null) return _cached;
        const string path = "res://assets/compendium/arts.json";
        var text = FileAccess.FileExists(path) ? FileAccess.GetFileAsString(path) : "{\"source\":\"\",\"families\":[],\"methods\":[]}";
        var f = JsonSerializer.Deserialize<FileShape>(text, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
        return _cached = new ArtsData(f);
    }

    // ───────── what the player knows (until the sim carries per-firm technology state) ─────────

    public enum State { InUse, Available, Expected, Rumoured, Unknown }

    /// <summary>Knowledge by date for now: methods in use in Britain are known; the next 15 years are expected,
    /// the 15 after that rumoured; anything later is unknown. Information assets will widen these windows later.</summary>
    public static State StateOf(Method m, int year)
    {
        // The sim's methods (ADR-012) win where they map to this art: available there = known here; otherwise by its year.
        if (SimMethods.TryGetValue(m.Id, out var sim))
            return sim.available ? State.Available
                : sim.fromYear <= year + 15 ? State.Expected
                : sim.fromYear <= year + 30 ? State.Rumoured
                : State.Unknown;
        return ByDate(m, year);
    }

    /// <summary>Sim technology state by art id (TechnologySnapshot.HistoryId), refreshed when the book opens.</summary>
    public static readonly System.Collections.Generic.Dictionary<string, (bool available, int fromYear)> SimMethods = new();

    public static void SyncFromSim(IRGuild.Sim.WorldSnapshot? snap)
    {
        SimMethods.Clear();
        foreach (var t in snap?.Technologies ?? System.Array.Empty<IRGuild.Sim.TechnologySnapshot>())
            if (t.HistoryId is { } h)
                SimMethods[h] = SimMethods.TryGetValue(h, out var o) ? (o.available || t.Available, System.Math.Min(o.fromYear, t.FromYear)) : (t.Available, t.FromYear);
    }

    private static State ByDate(Method m, int year) =>
        m.SortYear <= year ? State.Available
        : m.SortYear <= year + 15 ? State.Expected
        : m.SortYear <= year + 30 ? State.Rumoured
        : State.Unknown;

    public static readonly (string Name, int From, int To)[] Eras =
        { ("Era I", 1770, 1815), ("Era II", 1815, 1850), ("Era III", 1850, 1880), ("Era IV", 1880, 1914) };

    public static int EraOf(Method m) => m.SortYear < 1815 ? 0 : m.SortYear < 1850 ? 1 : m.SortYear < 1880 ? 2 : 3;

    public static string DateText(Method m, State s) => s switch
    {
        State.Rumoured => $"c.{m.SortYear / 10 * 10}s?",
        State.Unknown => Eras[EraOf(m)].Name,
        _ => m.SortYear < 1770 ? "before 1770" : (s == State.Expected ? "c." : "") + m.SortYear,
    };
}
