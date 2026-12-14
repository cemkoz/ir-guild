using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using IRGuild.Sim.Commands;

namespace IRGuild.Client;

/// <summary>
/// Saved games. The sim is deterministic (ADR-001), so a save is the start option, the seed, the number of AI houses, the tick reached
/// and the command log; loading replays it. The state hash at the save is kept to check the replay.
/// Files live in user://saves (on Windows, %APPDATA%\Godot\app_userdata\...\saves).
/// </summary>
public static class SaveGame
{
    /// <summary>
    /// Sim rules the command log replays under. Bump when the rules change so an old log no longer reaches the same state
    /// (2 = ADR-027 paced selling and standing orders). Saves with a lower Version predate the change.
    /// </summary>
    public const int RulesVersion = 4;

    public sealed class File
    {
        public int Version { get; set; } = RulesVersion;
        public string Build { get; set; } = "";
        public string House { get; set; } = "";
        public int Year { get; set; }
        public int Month { get; set; }
        public long NetWorth { get; set; }
        public string Start { get; set; } = "";
        public ulong Seed { get; set; }
        /// <summary>Rival AI houses at the start (ADR-015); null in older saves = the scenario default.</summary>
        public int? AiHouses { get; set; }
        /// <summary>Rival skill (ADR-015); null in older saves = the scenario default.</summary>
        public string? AiDifficulty { get; set; }
        public long Tick { get; set; }
        public string Hash { get; set; } = "";
        public List<SimCommand> Commands { get; set; } = new();
        public string SavedAt { get; set; } = "";
        /// <summary>Multiplayer (host's save): the seats and the lockstep journal; resuming replays it and friends rejoin by name.</summary>
        public List<IRGuild.Net.LobbySeat>? Seats { get; set; }
        public List<IRGuild.Net.JournalOp>? Journal { get; set; }
        public bool Debates { get; set; }
        /// <summary>Single player: the chosen surname and arms (CrestSpec.Encode); null in older saves.</summary>
        public string? HouseName { get; set; }
        public string? Crest { get; set; }
        [System.Text.Json.Serialization.JsonIgnore] public bool IsMultiplayer => Journal != null && Seats != null;
    }

    public const string Dir = "user://saves";
    public const string AutosaveName = "autosave";

    private static readonly JsonSerializerOptions Options = new() { WriteIndented = false };

    public static string PathFor(string name) => ProjectSettings.GlobalizePath($"{Dir}/{name}.json");

    public static string Save(GameSession g, string? name = null)
    {
        var p = g.Player;
        var f = new File
        {
            Build = IRGuild.Net.Wire.Build, House = g.HouseTitle, HouseName = g.HouseName, Crest = g.Crest?.Encode(), Year = g.Snap.Year, Month = g.Snap.Month, NetWorth = p.NetWorth,
            Start = g.StartOption, Seed = g.Seed, AiHouses = g.Sim.AiHouses, AiDifficulty = g.Sim.AiDifficultyId, Tick = g.Sim.Tick, Hash = g.Sim.StateHash(),
            Commands = g.Sim.CommandLog.ToList(), SavedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
        };
        if (g.Net is IRGuild.Net.LockstepHost h)
        {
            f.Seats = h.Seats.ToList();
            f.Journal = h.Journal.ToList();
            f.Debates = h.InteractiveDebates;
            f.Commands = new(); // the journal carries the orders
        }
        name ??= (f.IsMultiplayer ? "mp-" : "") + $"{Slug(g.HouseName ?? p.Name)}-{g.Snap.Year}-{g.Snap.Month + 1:00}";
        Directory.CreateDirectory(ProjectSettings.GlobalizePath(Dir));
        var path = PathFor(name);
        System.IO.File.WriteAllText(path, JsonSerializer.Serialize(f, Options));
        return name;
    }

    /// <summary>Saved games, newest first.</summary>
    public static List<(string name, File meta, DateTime written)> List()
    {
        var dir = ProjectSettings.GlobalizePath(Dir);
        if (!Directory.Exists(dir)) return new();
        var list = new List<(string, File, DateTime)>();
        foreach (var path in Directory.GetFiles(dir, "*.json"))
        {
            try
            {
                var f = JsonSerializer.Deserialize<File>(System.IO.File.ReadAllText(path), Options);
                if (f != null) list.Add((System.IO.Path.GetFileNameWithoutExtension(path), f, System.IO.File.GetLastWriteTimeUtc(path)));
            }
            catch (Exception e) when (e is JsonException or IOException or NotSupportedException) { }
        }
        return list.OrderByDescending(x => x.Item3).ToList();
    }

    public static File? Read(string name)
    {
        try { return JsonSerializer.Deserialize<File>(System.IO.File.ReadAllText(PathFor(name)), Options); }
        catch (Exception e) when (e is JsonException or IOException or NotSupportedException) { return null; }
    }

    public static void Delete(string name)
    {
        var path = PathFor(name);
        if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
    }

    private static string Slug(string s) => new string(s.ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray()).Trim('-');
}
