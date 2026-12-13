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
    // guest → host: hello, cmd, hash, chat.   host → guest: lobby, reject, start, exec, step, speed, desync, notice, chat.
    public string T { get; set; } = "";
    public int Protocol { get; set; }
    public string? Name { get; set; }
    public int Seat { get; set; }
    public LobbySeat[]? Seats { get; set; }
    public ulong Seed { get; set; }
    public string? Start { get; set; }
    public SimCommand? Cmd { get; set; }
    public long Tick { get; set; }
    public string? Hash { get; set; }
    public int Speed { get; set; }
    public string? Text { get; set; }
}

/// <summary>A player's place in the match. Seat 0 is the host. FirmId is the sim firm that seat controls.</summary>
public sealed record LobbySeat(int Seat, string Name, string FirmId);

public static class Wire
{
    public const int ProtocolVersion = 1;
    public const int DefaultPort = 7777;

    private static readonly JsonSerializerOptions Options = new() { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault };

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

/// <summary>A TCP connection with a background reader that fills <see cref="Inbox"/>. Send is thread-safe.</summary>
public sealed class Connection : IDisposable
{
    private readonly TcpClient _client;
    private readonly StreamWriter _writer;
    private readonly object _lock = new();
    private volatile bool _closed;

    public ConcurrentQueue<NetMessage> Inbox { get; } = new();
    public bool Closed => _closed;
    public string Remote { get; }

    public Connection(TcpClient client)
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
                while (!_closed && (line = reader.ReadLine()) != null)
                    if (Wire.Decode(line) is { } m) Inbox.Enqueue(m);
            }
            catch (IOException) { }
            catch (ObjectDisposedException) { }
            _closed = true;
        }) { IsBackground = true, Name = "irguild-net-read" };
        t.Start();
    }

    public void Send(NetMessage m)
    {
        if (_closed) return;
        string line = Wire.Encode(m);
        lock (_lock)
        {
            try { _writer.WriteLine(line); }
            catch (IOException) { _closed = true; }
            catch (ObjectDisposedException) { _closed = true; }
        }
    }

    public void Dispose()
    {
        _closed = true;
        try { _client.Close(); } catch (SocketException) { }
    }
}
