using System.Collections.Concurrent;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using IRGuild.Sim.Commands;

namespace IRGuild.Net;

/// <summary>One wire message. Newline-delimited JSON over TCP; <see cref="T"/> names the kind (see ADR-009).</summary>
public sealed class NetMessage
{
    // guest → host: hello, seat, family, cmd, hash, resync, speech, chat.
    // host → guest: welcome, lobby (seats + match options), reject, start, resume, ops, exec, step, speed, desync, notice, chat.
    public string T { get; set; } = "";
    public int Protocol { get; set; }
    public string? Name { get; set; }
    public int Seat { get; set; }
    public LobbySeat[]? Seats { get; set; }
    public ulong Seed { get; set; }
    public string? Start { get; set; }
    public SimCommand? Cmd { get; set; }
    public long Tick { get; set; }
    /// <summary>Steps applied since the match started; keys hash checks (a tick can repeat while a debate pauses time).</summary>
    public long Seq { get; set; }
    public string? Hash { get; set; }
    public int Speed { get; set; }
    /// <summary>start/resume: the match pauses for Great Debates (ADR-011); must be equal on every peer.</summary>
    public bool Debates { get; set; }
    /// <summary>start/resume: rival AI houses seated (ADR-014); null = the scenario default. Must be equal on every peer.</summary>
    public int? AiHouses { get; set; }
    /// <summary>start/resume: rival skill ("easy", "normal", "hard"); null = the scenario default. Must be equal on every peer.</summary>
    public string? AiDifficulty { get; set; }
    public string? Text { get; set; }
    /// <summary>welcome/resume: free-text debate speeches are on (the host's clerk labels them; always true since the clerk).</summary>
    public bool Classify { get; set; }
    /// <summary>hello: the guest's build label and game-data fingerprint (version check).</summary>
    public string? Build { get; set; }
    public string? DataHash { get; set; }
    /// <summary>resume/ops: the host's operation stream so far, for a player joining a running game, in chunks.</summary>
    public JournalOp[]? Ops { get; set; }
    /// <summary>resume/ops: more "ops" chunks follow (a long match's journal is bigger than one relay frame).</summary>
    public bool More { get; set; }
    /// <summary>seat (guest → host, lobby only): the guest's wanted nickname, house, colour, start and ready flag.
    /// Seat and FirmId in it are ignored; the host checks the rest and broadcasts the new lobby, or sends a notice why not.</summary>
    public LobbySeat? Mine { get; set; }
}

/// <summary>One entry of the host's operation stream: an order (Cmd) or a run of Steps.</summary>
public sealed class JournalOp
{
    public SimCommand? Cmd { get; set; }
    public int Steps { get; set; }
}

/// <summary>A player's place in the match. Seat 0 is the host. FirmId is the sim firm that seat controls: made from the house
/// name (or the player's nickname while the house has none) and fixed once the match starts. Start is the seat's own family
/// (a canonical <see cref="IRGuild.Sim.StartSpec"/> string, ADR-032); null = the match's start.</summary>
public sealed record LobbySeat(int Seat, string Name, string FirmId, string? Start = null)
{
    /// <summary>Lobby: the player has said they are ready. Any change to their own seat, or to the match options, clears it.
    /// The host's seat counts as always ready.</summary>
    public bool Ready { get; init; }
    /// <summary>The house (firm) name the player chose, e.g. "Ashworth &amp; Sons"; null = named after the player.</summary>
    public string? House { get; init; }
    /// <summary>House colour, one of <see cref="Wire.HouseColours"/>; unique among seats.</summary>
    public string? Colour { get; init; }
}

public static class Wire
{
    public const int ProtocolVersion = 11; // 2: hashes keyed by step sequence; 3: bundled multi-line frames; 4: free-text speeches; 5: AI-house count; 6: AI difficulty; 7: defaults written (fixes dropped false/0), chunked resume; 8: resync (guest "resync" request, resume while playing); 9: per-seat family starts (ADR-032, guest "family"); 10: lobby (nicknames, houses, colours, ready, match options; guest "seat"); 11: experience tiers (ADR-036: hire_expert, place_expert, release_expert, build gate)
    public const int DefaultPort = 7777;

    /// <summary>House colours a seat can pick in the lobby (ids; the client maps them to paint). Unique per seat.</summary>
    public static readonly string[] HouseColours = { "madder", "prussian", "sap", "gamboge", "umber", "viridian", "indigo", "rose" };
    public const int MaxNameChars = 24, MaxHouseChars = 32;

    /// <summary>This copy's build label (the release number, from build.txt beside the game; "dev" locally).</summary>
    public static string Build { get; set; } = "dev";

    /// <summary>Fingerprint of the game data and start-up rules: the state hash of a fresh world.</summary>
    public static string DataHash(IRGuild.Sim.Data.GameData data) =>
        new IRGuild.Sim.Simulation(data, 1, withPlayer: false).StateHash()[..16];

    // Only nulls are omitted. Omitting defaults (false, 0) corrupted commands whose constructor defaults differ from the type
    // default: SetOrderCommand(Enabled: false) arrived as Enabled = true, CreateRouteCommand(Threshold: 0) as -1 (desync).
    private static readonly JsonSerializerOptions Options = new() { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    public static string Encode(NetMessage m) => JsonSerializer.Serialize(m, Options);
    public static NetMessage? Decode(string line)
    {
        try { return JsonSerializer.Deserialize<NetMessage>(line, Options); }
        catch (JsonException) { return null; }
    }

    /// <summary>The firm a command acts for (its "Firm" property), or null for firm-less (debug) commands.</summary>
    public static string? FirmOf(SimCommand cmd)
    {
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(cmd, Options));
        return doc.RootElement.TryGetProperty("Firm", out var f) && f.ValueKind == JsonValueKind.String ? f.GetString() : null;
    }
}

/// <summary>One peer's link: a queue of decoded inbound messages and a thread-safe Send.</summary>
public abstract class Connection : IDisposable
{
    protected volatile bool IsClosed;
    public ConcurrentQueue<NetMessage> Inbox { get; } = new();
    public virtual bool Closed => IsClosed;
    public string Remote { get; protected init; } = "?";
    public abstract void Dispose();

    private readonly StringBuilder _buf = new();
    private readonly object _bufLock = new();

    /// <summary>When true, Send only queues; <see cref="Flush"/> sends everything queued as one packet/frame.
    /// The host buffers so that guests get a few bundled sends a second, not one per game day.</summary>
    public bool Buffered { get; set; }

    public void Send(NetMessage m)
    {
        if (Closed) return;
        string line = Wire.Encode(m);
        if (!Buffered) { SendLines(line); return; }
        lock (_bufLock)
        {
            if (_buf.Length > 0) _buf.Append('\n');
            _buf.Append(line);
        }
    }

    /// <summary>Largest frame sent in one write, in characters. The relay drops frames over 256 KB (ADR-010), so bundles split at line ends.</summary>
    public const int MaxFrameChars = 128 * 1024;

    public void Flush()
    {
        string s;
        lock (_bufLock)
        {
            if (_buf.Length == 0) return;
            s = _buf.ToString();
            _buf.Clear();
        }
        if (Closed) return;
        int from = 0;
        while (s.Length - from > MaxFrameChars)
        {
            int cut = s.LastIndexOf('\n', from + MaxFrameChars, MaxFrameChars);
            if (cut <= from) cut = s.IndexOf('\n', from + MaxFrameChars); // one oversized line: send it alone
            if (cut < 0) break;
            SendLines(s[from..cut]);
            from = cut + 1;
        }
        SendLines(from == 0 ? s : s[from..]);
    }

    /// <summary>Send one or more newline-separated protocol lines as a single write.</summary>
    protected abstract void SendLines(string lines);

    /// <summary>Decode a frame that may carry several newline-separated lines.</summary>
    protected void Receive(string frame)
    {
        foreach (var line in frame.Split('\n'))
            if (line.Length > 0 && Wire.Decode(line) is { } m) Inbox.Enqueue(m);
    }
    internal void MarkClosed() => IsClosed = true;
}

/// <summary>A direct TCP connection with a background reader. Newline-delimited JSON.</summary>
public sealed class TcpConnection : Connection
{
    private readonly TcpClient _client;
    private readonly StreamWriter _writer;
    private readonly object _lock = new();

    public TcpConnection(TcpClient client)
    {
        _client = client;
        _client.NoDelay = true;
        Remote = client.Client.RemoteEndPoint?.ToString() ?? "?";
        var stream = client.GetStream();
        _writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" };
        var reader = new StreamReader(stream, new UTF8Encoding(false));
        var t = new Thread(() =>
        {
            try
            {
                string? line;
                while (!IsClosed && (line = reader.ReadLine()) != null)
                    if (Wire.Decode(line) is { } m) Inbox.Enqueue(m);
            }
            catch (IOException) { }
            catch (ObjectDisposedException) { }
            IsClosed = true;
        }) { IsBackground = true, Name = "irguild-net-read" };
        t.Start();
    }

    protected override void SendLines(string lines)
    {
        if (IsClosed) return;
        lock (_lock)
        {
            try { _writer.Write(lines + "\n"); }
            catch (IOException) { IsClosed = true; }
            catch (ObjectDisposedException) { IsClosed = true; }
        }
    }

    public override void Dispose()
    {
        IsClosed = true;
        try { _client.Close(); } catch (SocketException) { }
    }
}
