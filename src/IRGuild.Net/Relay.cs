using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace IRGuild.Net;

/// <summary>
/// WebSocket transport through the hosted relay (relay/, ADR-010). The relay never reads game messages:
/// a guest's frames are protocol lines; the host's socket multiplexes guests as {"ev","id","data"} envelopes.
/// </summary>
public static class Relay
{
    /// <summary>Built-in relay. Overridable per run (client --relay URL, or relay.txt next to the game).</summary>
    public const string DefaultUrl = "https://irguild-relay.cemkozanoglu03.workers.dev";

    /// <summary>True for a room code such as "MILL-4821" (as opposed to an IP or host name).</summary>
    public static bool IsRoomCode(string s)
    {
        s = s.Trim();
        int dash = s.IndexOf('-');
        return dash > 0 && dash < s.Length - 1 && s[..dash].All(char.IsLetter) && s[(dash + 1)..].All(char.IsDigit);
    }

    internal static Uri Endpoint(string relayUrl, string path)
    {
        var b = relayUrl.Trim().TrimEnd('/');
        if (b.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) b = "wss://" + b[8..];
        else if (b.StartsWith("http://", StringComparison.OrdinalIgnoreCase)) b = "ws://" + b[7..];
        else if (!b.Contains("://")) b = "wss://" + b;
        return new Uri(b + path);
    }

    internal static ClientWebSocket Open(Uri uri, int timeoutMs)
    {
        var ws = new ClientWebSocket();
        ws.Options.KeepAliveInterval = TimeSpan.FromSeconds(20);
        using var cts = new CancellationTokenSource(timeoutMs);
        try { ws.ConnectAsync(uri, cts.Token).GetAwaiter().GetResult(); }
        catch (Exception e) when (e is WebSocketException or OperationCanceledException or HttpRequestException)
        {
            ws.Dispose();
            throw new IOException(e is OperationCanceledException ? $"The relay did not answer ({uri.Host})."
                : "The relay refused: no such room, or the room is full.", e);
        }
        return ws;
    }
}

/// <summary>A WebSocket carrying text frames, with a background reader and a background sender.</summary>
internal sealed class WsPipe : IDisposable
{
    private readonly ClientWebSocket _ws;
    private readonly BlockingCollection<string> _out = new();
    private readonly CancellationTokenSource _cts = new();
    public volatile bool Closed;

    public WsPipe(ClientWebSocket ws, Action<string> onFrame)
    {
        _ws = ws;
        new Thread(() => ReadLoop(onFrame)) { IsBackground = true, Name = "irguild-ws-read" }.Start();
        new Thread(SendLoop) { IsBackground = true, Name = "irguild-ws-send" }.Start();
    }

    public void Send(string text) { if (!Closed) { try { _out.Add(text); } catch (InvalidOperationException) { } } }

    private void ReadLoop(Action<string> onFrame)
    {
        var buf = new byte[64 * 1024];
        var msg = new MemoryStream();
        try
        {
            while (_ws.State == WebSocketState.Open)
            {
                var r = _ws.ReceiveAsync(buf, _cts.Token).GetAwaiter().GetResult();
                if (r.MessageType == WebSocketMessageType.Close) break;
                msg.Write(buf, 0, r.Count);
                if (!r.EndOfMessage) continue;
                onFrame(Encoding.UTF8.GetString(msg.GetBuffer(), 0, (int)msg.Length));
                msg.SetLength(0);
            }
        }
        catch (Exception e) when (e is WebSocketException or OperationCanceledException or ObjectDisposedException or IOException) { }
        Closed = true;
        _out.CompleteAdding();
    }

    private void SendLoop()
    {
        try
        {
            foreach (var text in _out.GetConsumingEnumerable(_cts.Token))
                _ws.SendAsync(Encoding.UTF8.GetBytes(text), WebSocketMessageType.Text, true, _cts.Token).GetAwaiter().GetResult();
        }
        catch (Exception e) when (e is WebSocketException or OperationCanceledException or ObjectDisposedException or IOException) { }
        Closed = true;
    }

    public void Dispose()
    {
        Closed = true;
        try { _ws.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "bye", CancellationToken.None).Wait(500); }
        catch (Exception e) when (e is WebSocketException or AggregateException or ObjectDisposedException) { }
        _cts.Cancel();
        _ws.Dispose();
    }
}

/// <summary>A guest's link to its host through the relay.</summary>
public sealed class RelayGuestConnection : Connection
{
    private readonly WsPipe _pipe;

    public RelayGuestConnection(string relayUrl, string code, int timeoutMs = 8000)
    {
        var ws = Relay.Open(Relay.Endpoint(relayUrl, "/join/" + Uri.EscapeDataString(code.Trim().ToUpperInvariant())), timeoutMs);
        Remote = "room " + code.Trim().ToUpperInvariant();
        _pipe = new WsPipe(ws, Receive);
    }

    protected override void SendLines(string lines) { if (_pipe.Closed) IsClosed = true; else _pipe.Send(lines); }
    public override bool Closed => IsClosed || _pipe.Closed;
    public override void Dispose() { IsClosed = true; _pipe.Dispose(); }

}

/// <summary>The host's single socket to the relay; it surfaces each relayed guest as its own <see cref="Connection"/>.</summary>
public sealed class RelayHostLink : IDisposable
{
    private readonly WsPipe _pipe;
    private readonly ConcurrentDictionary<int, Guest> _guests = new();
    private readonly Action<Connection> _onGuest;
    private volatile string? _code;
    private int _rid;

    public string? Code => _code;
    /// <summary>The relay can label debate speeches (it holds an LLM key).</summary>
    public bool CanClassify { get; private set; }
    /// <summary>Classifier answers: request id, then labels (null with an error).</summary>
    public ConcurrentQueue<(int Rid, JsonNode? Labels, string? Error)> Classified { get; } = new();
    public bool Closed => _pipe.Closed;

    public RelayHostLink(string relayUrl, Action<Connection> onGuest, int timeoutMs = 8000)
    {
        _onGuest = onGuest;
        var ws = Relay.Open(Relay.Endpoint(relayUrl, "/host"), timeoutMs);
        _pipe = new WsPipe(ws, OnFrame);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (_code is null && !_pipe.Closed && sw.ElapsedMilliseconds < timeoutMs) Thread.Sleep(10);
        if (_code is null) { Dispose(); throw new IOException("The relay did not give a room code."); }
    }

    private void OnFrame(string frame)
    {
        JsonNode? n;
        try { n = JsonNode.Parse(frame); } catch (JsonException) { return; }
        if (n is null) return;
        string ev = (string?)n["ev"] ?? "";
        int id = (int?)n["id"] ?? 0;
        switch (ev)
        {
            case "room": CanClassify = (bool?)n["classify"] ?? false; _code = (string?)n["code"]; break;
            case "labels":
                Classified.Enqueue(((int?)n["rid"] ?? 0, n["labels"]?.DeepClone(), (string?)n["error"]));
                break;
            case "open":
                var g = new Guest(this, id);
                _guests[id] = g;
                _onGuest(g);
                break;
            case "msg":
                if (_guests.TryGetValue(id, out var gm)) gm.Deliver((string?)n["data"] ?? "");
                break;
            case "close":
                if (_guests.TryRemove(id, out var gc)) gc.MarkClosed();
                break;
        }
    }

    private void SendTo(int id, string line) =>
        _pipe.Send(new JsonObject { ["to"] = id, ["data"] = line }.ToJsonString());

    /// <summary>Ask the relay to label a speech (ADR-010 amendment). Returns the request id echoed in <see cref="Classified"/>.</summary>
    public int Classify(JsonObject request)
    {
        int rid = Interlocked.Increment(ref _rid);
        request["rid"] = rid;
        _pipe.Send(new JsonObject { ["classify"] = request }.ToJsonString());
        return rid;
    }

    /// <summary>A frame the relay ignores, to keep the socket warm while the game is paused.</summary>
    public void Heartbeat() => _pipe.Send("{\"hb\":1}");

    private void Kick(int id) => _pipe.Send(new JsonObject { ["kick"] = id }.ToJsonString());

    public void Dispose()
    {
        _pipe.Dispose();
        foreach (var g in _guests.Values) g.MarkClosed();
    }

    private sealed class Guest : Connection
    {
        private readonly RelayHostLink _link;
        private readonly int _id;
        public Guest(RelayHostLink link, int id) { _link = link; _id = id; Remote = $"relay guest {id}"; }
        public override bool Closed => IsClosed || _link.Closed;
        protected override void SendLines(string lines)
        {
            if (_link.Closed) IsClosed = true;
            if (!IsClosed) _link.SendTo(_id, lines);
        }
        internal void Deliver(string frame) => Receive(frame);
        public override void Dispose() { if (!IsClosed) _link.Kick(_id); IsClosed = true; }
    }
}
