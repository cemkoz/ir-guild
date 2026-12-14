using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using IRGuild.Sim;
using IRGuild.Sim.Commands;
using IRGuild.Sim.Data;
using IRGuild.Sim.Politics;

namespace IRGuild.Net;

/// <summary>
/// One player's end of a lockstep match (ADR-009). The host serialises a single ordered stream of operations,
/// "exec command" and "step one tick", and every peer (host included) applies that stream to its own Simulation.
/// Because the sim is a pure function of (data, seed, commands), all copies stay bit-identical; guests send
/// their state hash at each month start and the host compares. Call <see cref="Poll"/> from one thread (the game loop).
/// </summary>
public abstract class LockstepPeer : IDisposable
{
    protected readonly GameData Data;
    public Simulation? Sim { get; protected set; }
    public string MyName { get; }
    public int MySeat { get; protected set; }
    public string? MyFirm => Seats.FirstOrDefault(s => s.Seat == MySeat)?.FirmId;
    public IReadOnlyList<LobbySeat> Seats { get; protected set; } = Array.Empty<LobbySeat>();
    public abstract bool IsHost { get; }
    public bool Started => Sim != null;
    /// <summary>The host's chosen speed index (0 = paused). Guests display it; only the host acts on it.</summary>
    public int Speed { get; protected set; }
    /// <summary>Set once a copy disagrees with the host. The game should stop trusting the match.</summary>
    public string? Desync { get; protected set; }
    public bool Disconnected { get; protected set; }
    public string? StartOption { get; protected set; }
    public ulong Seed { get; protected set; }
    /// <summary>Great Debates pause the match for player pledges and speeches (ADR-011).</summary>
    public bool InteractiveDebates { get; protected set; }
    /// <summary>Rival AI houses in this match (ADR-014); null = the scenario default.</summary>
    public int? AiHouses { get; protected set; }
    /// <summary>Rival skill in this match (ADR-015); null = the scenario default.</summary>
    public string? AiDifficulty { get; protected set; }

    /// <summary>Raised after every sim tick this peer applies (for month-start bookkeeping in the client).</summary>
    public event Action? Stepped;
    /// <summary>Human-readable notices: joins, leaves, desyncs, chat.</summary>
    public event Action<string>? Notice;
    public event Action? LobbyChanged;
    public event Action? MatchStarted;
    /// <summary>A player's free-text debate speech (name, text), shown to everyone as it is made.</summary>
    public event Action<string, string>? SpeechHeard;

    /// <summary>Free-text speeches are on: the host's clerk (<see cref="SpeechClerk"/>) labels them, no network service needed.</summary>
    public bool CanClassifySpeech { get; protected set; } = true;

    /// <summary>Make a free-text speech in the open debate's speech phase. The host labels it (or falls back to no labels)
    /// and submits the <see cref="DebateSpeechCommand"/> for this player's firm. Longer text is cut to <see cref="MaxSpeechChars"/>.</summary>
    public abstract void Speak(string text);
    public const int MaxSpeechChars = 2000;

    /// <summary>The speech hash the sim records: lowercase hex SHA-256 of the UTF-8 text.</summary>
    public static string SpeechHash(string text) =>
        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(text))).ToLowerInvariant();

    protected LockstepPeer(GameData data, string name) { Data = data; MyName = name; }

    /// <summary>Send this player's order. It takes effect when the host stamps it (a round trip for guests).</summary>
    public abstract void Submit(SimCommand cmd);

    /// <summary>Process network input. Returns the number of sim ticks applied. maxSteps bounds catch-up per frame.</summary>
    public abstract int Poll(int maxSteps = 500);

    protected void RaiseStepped() => Stepped?.Invoke();
    protected void RaiseNotice(string s) => Notice?.Invoke(s);
    protected void RaiseLobby() => LobbyChanged?.Invoke();
    protected void RaiseStarted() => MatchStarted?.Invoke();
    protected void RaiseSpeech(string name, string text) => SpeechHeard?.Invoke(name, text);

    /// <summary>Every seat is an external firm named after its player; no seat is the single-player "player" firm.</summary>
    public static Simulation CreateSimulation(GameData data, ulong seed, string start, IReadOnlyList<LobbySeat> seats, bool debates = false,
        int? aiHouses = null, string? aiDifficulty = null)
    {
        var ordered = seats.OrderBy(s => s.Seat).ToList();
        var sim = new Simulation(data, seed, start, withPlayer: false, externalFirms: ordered.Select(s => s.FirmId).ToList(),
            interactiveDebates: debates, aiHouses: aiHouses, aiDifficulty: aiDifficulty, externalStarts: ordered.Select(s => s.Start).ToList());
        TestSetup?.Invoke(sim);
        return sim;
    }

    /// <summary>Tests only: applied identically to every peer's new world on this thread (e.g. to stage a debate).</summary>
    [ThreadStatic] internal static Action<Simulation>? TestSetup;

    /// <summary>Checks a family start and returns its canonical form; null for "use the match's start". Throws ArgumentException.</summary>
    public static string? CanonicalStart(GameData data, string? start) =>
        string.IsNullOrWhiteSpace(start) ? null : StartSpec.Parse(start).Canonical(data).ToString();

<<<<<<< HEAD
    /// <summary>A nickname as the lobby keeps it: trimmed, control characters dropped, at most 24 chars; null if nothing is left.</summary>
    public static string? CleanName(string? name)
    {
        var s = new string((name ?? "").Where(ch => !char.IsControl(ch)).ToArray()).Trim();
        if (s.Length > Wire.MaxNameChars) s = s[..Wire.MaxNameChars].Trim();
        return s.Any(char.IsLetterOrDigit) ? s : null;
    }

=======
>>>>>>> origin/main
    /// <summary>A firm id from a player name: printable, unique among seats, not a reserved or AI firm id.</summary>
    public static string FirmIdFor(GameData data, string name, IEnumerable<string> taken)
    {
        var clean = new string((name ?? "").Trim().Where(ch => char.IsLetterOrDigit(ch) || ch is ' ' or '-' or '_' or '&' or '\'').ToArray()).Trim();
        if (clean.Length > Wire.MaxHouseChars) clean = clean[..Wire.MaxHouseChars].Trim();
        if (clean.Length == 0) clean = "Player";
        var used = new HashSet<string>(taken, StringComparer.OrdinalIgnoreCase) { Simulation.PlayerFirmId };
        foreach (var ai in data.Scenario.AiFirms) { used.Add(ai.Id); used.Add(ai.Name); }
        string id = clean;
        for (int n = 2; used.Contains(id); n++) id = clean + " " + n;
        return id;
    }

    public abstract void Dispose();
}

/// <summary>The hosting player: runs the relay (a TCP listener), owns the clock and stamps every command.</summary>
public sealed class LockstepHost : LockstepPeer
{
    public const int MaxSeats = 4;
    private readonly ConcurrentQueue<Connection> _incoming = new();
    private readonly List<(Connection conn, LobbySeat seat)> _guests = new();
    private readonly Dictionary<long, string> _hashes = new(); // by step sequence
    private readonly Queue<long> _hashOrder = new();
    private long _seq;
    private string? _dataHashCache;
    private string _dataHash => _dataHashCache ??= Wire.DataHash(Data);
    private readonly List<SimCommand> _local = new();
    private readonly List<JournalOp> _journal = new(); // everything every peer has applied, for hot-joins
    private volatile bool _stopping;

    public override bool IsHost => true;
    /// <summary>Direct-join TCP port, or -1 when not listening.</summary>
    public int Port { get; } = -1;

    /// <summary>Online room code from the relay (e.g. "MILL-4821"); null when hosting by IP only.</summary>
    public string? RoomCode => _relay?.Code;
    private readonly RelayHostLink? _relay;
    private readonly TcpListener? _listener;
    private bool _relayLost;

    /// <param name="port">TCP port for direct (IP) joins; null = none. With a relay, a busy port is ignored.</param>
    /// <param name="relayUrl">Hosted relay (ADR-010); null = direct only.</param>
    public LockstepHost(GameData data, string name, int? port = Wire.DefaultPort, string? relayUrl = null) : base(data, name)
    {
        string nick = CleanName(name) ?? "Host";
        Seats = new[] { new LobbySeat(0, nick, FirmIdFor(data, nick, Array.Empty<string>())) { Colour = Wire.HouseColours[0], Ready = true } };
        MySeat = 0;
        StartOption = data.Scenario.StartOptions.FirstOrDefault()?.Id;
        if (!string.IsNullOrWhiteSpace(relayUrl)) { _relay = new RelayHostLink(relayUrl, c => _incoming.Enqueue(c)); }
        if (port is null) return;
        try
        {
            _listener = new TcpListener(IPAddress.Any, port.Value);
            _listener.Start();
        }
        catch (SocketException) when (_relay != null) { _listener = null; return; }
        Port = ((IPEndPoint)_listener.LocalEndpoint).Port;
        var listener = _listener;
        var t = new Thread(() =>
        {
            while (!_stopping)
            {
                try { _incoming.Enqueue(new TcpConnection(listener.AcceptTcpClient())); }
                catch (SocketException) { if (_stopping) break; }
                catch (ObjectDisposedException) { break; }
                catch (InvalidOperationException) { break; }
            }
        }) { IsBackground = true, Name = "irguild-net-accept" };
        t.Start();
    }

    // ---- Lobby (protocol 9) -------------------------------------------------------------------------------------------

    /// <summary>Every guest has said they are ready (true with no guests). The client greys out Start until then.</summary>
    public bool AllReady => Seats.All(s => s.Seat == 0 || s.Ready);

    /// <summary>Set the match options everyone sees in the lobby (the default start, debates, rival houses and skill).
    /// Changing them clears every guest's ready flag. Returns why not, or null.</summary>
    public string? SetMatchOptions(string? start = null, bool? debates = null, int? aiHouses = null, string? aiDifficulty = null, bool defaultAiHouses = false)
    {
        if (Started) return "The game has started.";
        var scen = Data.Scenario;
        if (start != null && scen.StartOptions.All(o => o.Id != start)) return $"Unknown start '{start}'.";
        if (aiHouses is { } n && (n < 0 || n > scen.AiFirms.Length)) return $"Rival houses must be 0 to {scen.AiFirms.Length}.";
        if (aiDifficulty != null && scen.AiDifficultyIndex(aiDifficulty) < 0) return $"Unknown rival skill '{aiDifficulty}'.";
        if (start != null) StartOption = start;
        if (debates is { } d) InteractiveDebates = d;
        if (aiHouses != null || defaultAiHouses) AiHouses = aiHouses;
        if (aiDifficulty != null) AiDifficulty = aiDifficulty;
        Seats = Seats.Select(s => s.Seat == 0 ? s : s with { Ready = false }).ToArray();
        BroadcastLobby();
        return null;
    }

    /// <summary>Change the host's own seat (nickname, house, colour, start). Returns why not, or null.</summary>
    public string? EditMySeat(LobbySeat wanted) => Started ? "The game has started." : EditSeat(0, wanted with { Ready = true });

    /// <summary>Apply a seat's wanted settings: nickname 1–24 chars and unique, house name up to 32 and unique, a free colour,
    /// a known start. Any change other than the ready flag clears ready. The firm id follows the house (or nickname).</summary>
    private string? EditSeat(int seatNo, LobbySeat wanted)
    {
        var cur = Seats.First(s => s.Seat == seatNo);
        var others = Seats.Where(s => s.Seat != seatNo).ToList();
        string? name = CleanName(wanted.Name);
        if (name is null) return "A nickname needs at least one letter or digit.";
        if (others.Any(s => string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase))) return $"Someone here is already called {name}.";
        string? house = string.IsNullOrWhiteSpace(wanted.House) ? null : wanted.House.Trim();
        if (house is { Length: > Wire.MaxHouseChars }) house = house[..Wire.MaxHouseChars].Trim();
        if (house != null && others.Any(s => string.Equals(s.House, house, StringComparison.OrdinalIgnoreCase))) return $"Another player's house is already called {house}.";
        string? colour = wanted.Colour ?? cur.Colour;
        if (colour != null && !Wire.HouseColours.Contains(colour)) return $"Unknown colour '{colour}'.";
        if (colour != null && others.Any(s => s.Colour == colour)) return "Another player has that colour.";
        string? start;
        try { start = CanonicalStart(Data, wanted.Start); }
        catch (ArgumentException e) { return e.Message; }
        var next = cur with { Name = name, House = house, Colour = colour, Start = start };
        bool edited = next != cur;
        next = next with { Ready = seatNo == 0 || (!edited && wanted.Ready) };
        if (next.Name != cur.Name || next.House != cur.House)
            next = next with { FirmId = FirmIdFor(Data, house ?? name, others.Select(s => s.FirmId)) };
        Seats = others.Append(next).OrderBy(s => s.Seat).ToArray();
        BroadcastLobby();
        return null;
    }

    private string UniqueName(string name)
    {
        string n = name;
        for (int i = 2; Seats.Any(s => string.Equals(s.Name, n, StringComparison.OrdinalIgnoreCase)); i++) n = $"{name} {i}";
        return n;
    }

    /// <summary>Start the match with the options set in the lobby.</summary>
    public void StartMatch(ulong seed) => StartMatch(seed, StartOption ?? Data.Scenario.StartOptions[0].Id, InteractiveDebates, AiHouses, AiDifficulty);

    /// <summary>Close the lobby and start the match for everyone seated.</summary>
    /// <param name="debates">Pause for Great Debates (players pledge, speak, rebut). Off until the client has the debate screens.</param>
    /// <param name="aiHouses">Rival AI houses (0..scenario pool size); null = the scenario default.</param>
    /// <param name="aiDifficulty">Rival skill id ("easy", "normal", "hard"); null = the scenario default.</param>
    public void StartMatch(ulong seed, string start, bool debates = false, int? aiHouses = null, string? aiDifficulty = null)
    {
        if (Started) return;
        Seed = seed;
        StartOption = start;
        InteractiveDebates = debates;
        AiHouses = aiHouses;
        AiDifficulty = aiDifficulty;
        Sim = CreateSimulation(Data, seed, start, Seats, debates, aiHouses, aiDifficulty);
        _hashes[0] = Sim.StateHash();
        Broadcast(new NetMessage { T = "start", Seed = seed, Start = start, Seats = Seats.ToArray(), Debates = debates, AiHouses = aiHouses, AiDifficulty = aiDifficulty });
        foreach (var (conn, _) in _guests) conn.Flush();
        RaiseStarted();
    }

    /// <summary>Everything applied so far (orders and runs of steps), oldest first: a saved match is this plus its start.</summary>
    public IReadOnlyList<JournalOp> Journal => _journal;

    /// <summary>
    /// Resume a saved match: rebuild the world by replaying its journal. Seats keep their saved names and firms and stand idle
    /// until their players join; a joiner takes back the seat with their name (or any idle one), as in a hot-join.
    /// </summary>
    /// <param name="aiDifficulty">The saved match's rival skill. Must be the one it started with, or the replay builds a different world.</param>
    public void ResumeMatch(ulong seed, string start, IReadOnlyList<LobbySeat> seats, bool debates, int? aiHouses, IEnumerable<JournalOp> journal, string? aiDifficulty = null)
    {
        if (Started) return;
        if (seats.Count == 0 || seats.All(s => s.Seat != 0)) throw new ArgumentException("A saved match needs the host's seat (0).");
        Seed = seed;
        StartOption = start;
        InteractiveDebates = debates;
        AiHouses = aiHouses;
        AiDifficulty = aiDifficulty;
        Seats = seats.OrderBy(s => s.Seat).ToArray();
        MySeat = 0;
        var sim = CreateSimulation(Data, seed, start, Seats, debates, aiHouses, aiDifficulty);
        foreach (var op in journal)
        {
            if (op.Cmd != null) sim.Execute(op.Cmd);
            else for (int i = 0; i < op.Steps; i++) { sim.Step(); _seq++; }
            _journal.Add(op);
        }
        Sim = sim;
        Speed = 0;
        _hashes[_seq] = Sim.StateHash();
        _hashOrder.Enqueue(_seq);
        RaiseStarted();
    }

    public override void Submit(SimCommand cmd)
    {
        if (Sim is null) return;
        _local.Add(cmd);
    }

    public void SetSpeed(int speed)
    {
        Speed = speed;
        Broadcast(new NetMessage { T = "speed", Speed = speed });
    }

    /// <summary>Lobby only: the host's own family (ADR-032). Null = the match's start. Throws ArgumentException on a bad start.</summary>
    public void ChooseStart(string? start)
    {
        if (Started) return;
<<<<<<< HEAD
        var err = EditMySeat(Seats.First(s => s.Seat == 0) with { Start = start });
        if (err != null) throw new ArgumentException(err);
    }

    public void Chat(string text) { var me = Seats.First(s => s.Seat == 0).Name; Broadcast(new NetMessage { T = "chat", Name = me, Text = text }); RaiseNotice($"{me}: {text}"); }
=======
        var canon = CanonicalStart(Data, start);
        Seats = Seats.Select(s => s.Seat == 0 ? s with { Start = canon } : s).ToArray();
        BroadcastLobby();
    }

    public void Chat(string text) { Broadcast(new NetMessage { T = "chat", Name = MyName, Text = text }); RaiseNotice($"{MyName}: {text}"); }
>>>>>>> origin/main

    /// <summary>Advance the shared world one tick: tell everyone, then step locally.</summary>
    public void StepOnce()
    {
        if (Sim is null) return;
        Poll(0); // stamp any queued orders first, so they apply on this tick everywhere
        if (Sim.DebateOpen) return; // a Great Debate holds the clock; it moves on by orders and the host's timer
        Broadcast(new NetMessage { T = "step", Tick = Sim.Tick });
        long before = Sim.Tick;
        Sim.Step();
        _seq++;
        if (_journal.Count > 0 && _journal[^1].Cmd is null) _journal[^1].Steps++;
        else _journal.Add(new JournalOp { Steps = 1 });
        if (Sim.Tick != before && Sim.Tick % Simulation.TicksPerMonth == 0)
        {
            _hashes[_seq] = Sim.StateHash();
            _hashOrder.Enqueue(_seq);
            if (_hashOrder.Count > 24) _hashes.Remove(_hashOrder.Dequeue());
        }
        RaiseStepped();
    }

    public override int Poll(int maxSteps = 500)
    {
        while (_incoming.TryDequeue(out var c)) { c.Buffered = true; _guests.Add((c, new LobbySeat(-1, "", ""))); }
        if (_relay is { Closed: true } && !_relayLost)
        {
            _relayLost = true;
            RaiseNotice("Lost the connection to the online relay: players who joined by room code are cut off.");
        }
        for (int i = 0; i < _guests.Count; i++)
        {
            var (conn, seat) = _guests[i];
            while (conn.Inbox.TryDequeue(out var m)) seat = Handle(conn, seat, m);
            _guests[i] = (conn, seat);
        }
        foreach (var cmd in _local) Route(cmd);
        _local.Clear();
        RunDebate();
        // Drop the departed.
        for (int i = _guests.Count - 1; i >= 0; i--)
        {
            var (conn, seat) = _guests[i];
            if (!conn.Closed) continue;
            _guests.RemoveAt(i);
            conn.Dispose();
            if (seat.Seat < 0) continue;
            if (!Started) { Seats = Seats.Where(s => s.Seat != seat.Seat).ToArray(); BroadcastLobby(); }
            RaiseNotice($"{seat.Name} left the game" + (Started ? "; their house stands idle." : "."));
            Broadcast(new NetMessage { T = "notice", Text = $"{seat.Name} left the game." });
        }
        if (_heartbeat.ElapsedMilliseconds >= HeartbeatMs)
        {
            // Keep idle sockets (paused game) from being closed by routers or the relay's edge.
            Broadcast(new NetMessage { T = "hb" });
            _relay?.Heartbeat();
            _heartbeat.Restart();
        }
        if (!Started || _flushClock.ElapsedMilliseconds >= FlushIntervalMs)
        {
            foreach (var (conn, _) in _guests) conn.Flush();
            _flushClock.Restart();
        }
        return 0;
    }

    /// <summary>Guests get at most one bundled send per interval once the match runs (≤ 10 packets/s, any speed).</summary>
    public const int FlushIntervalMs = 100;
    private readonly System.Diagnostics.Stopwatch _flushClock = System.Diagnostics.Stopwatch.StartNew();
    public const int HeartbeatMs = 15000;
    private readonly System.Diagnostics.Stopwatch _heartbeat = System.Diagnostics.Stopwatch.StartNew();

    private LobbySeat Handle(Connection conn, LobbySeat seat, NetMessage m)
    {
        switch (m.T)
        {
            case "hello":
                if (seat.Seat >= 0) break;
                bool sameBuild = m.Protocol == Wire.ProtocolVersion && m.Build == Wire.Build && m.DataHash == _dataHash;
                string? why = !sameBuild
                    ? $"The host is on build {Wire.Build}; you have {(m.Build is null ? "an older build" : "build " + m.Build)}. "
                      + "Everyone needs the same build: download the latest IRGuild-windows.zip from the releases page."
                    : Started ? (FreeSeatFor(m.Name) is null ? "The game is running and every seat is taken." : null)
                    : Seats.Count >= MaxSeats ? $"The game is full ({MaxSeats} players)." : null;
                if (why != null) { conn.Send(new NetMessage { T = "reject", Text = why }); conn.Flush(); conn.Dispose(); break; }
                if (Started)
                {
                    // Hot-join: take back your own seat (same name), or an idle one, and replay the match so far.
                    seat = FreeSeatFor(m.Name)!;
                    conn.Send(new NetMessage { T = "welcome", Seat = seat.Seat, Classify = CanClassifySpeech });
                    SendResume(conn);
                    RaiseNotice($"{m.Name} joined the running game as {seat.Name}'s house.");
                    Broadcast(new NetMessage { T = "notice", Text = $"{m.Name} joined the running game as {seat.Name}'s house." });
                    break;
                }
                int next = Enumerable.Range(1, MaxSeats).First(n => Seats.All(s => s.Seat != n));
                string nick = UniqueName(CleanName(m.Name) ?? $"Player {next + 1}");
                seat = new LobbySeat(next, nick, FirmIdFor(Data, nick, Seats.Select(s => s.FirmId)))
                    { Colour = Wire.HouseColours.First(c => Seats.All(s => s.Colour != c)) };
                Seats = Seats.Append(seat).OrderBy(s => s.Seat).ToArray();
                conn.Send(new NetMessage { T = "welcome", Seat = seat.Seat, Classify = CanClassifySpeech });
                BroadcastLobby();
                conn.Send(LobbyMessage()); // the joiner is not in the broadcast list until this message is handled
                RaiseNotice($"{seat.Name} joined from {conn.Remote}.");
                break;
            case "seat":
                if (seat.Seat < 0 || Started || m.Mine is null) break;
                var err = EditSeat(seat.Seat, m.Mine);
                if (err != null) conn.Send(new NetMessage { T = "notice", Text = err });
                seat = Seats.First(s => s.Seat == seat.Seat);
                break;
            case "cmd":
                if (seat.Seat < 0 || m.Cmd is null || Sim is null) break;
                if (Wire.FirmOf(m.Cmd) != seat.FirmId) break; // a seat may only order its own firm
                Route(m.Cmd);
                break;
            case "hash":
                if (seat.Seat < 0 || m.Hash is null) break;
                if (_hashes.TryGetValue(m.Seq, out var mine) && mine != m.Hash && Desync is null)
                    Resync(conn, seat, $"at day {m.Tick}");
                break;
            case "resync": // the guest noticed it is off the host's stream (e.g. a lost step) and asks to be rebuilt
                if (seat.Seat < 0 || Sim is null || Desync != null) break;
                Resync(conn, seat, "(lost its place in the stream)");
                break;
            case "speech":
                if (seat.Seat < 0 || string.IsNullOrWhiteSpace(m.Text)) break;
                HearSpeech(seat.FirmId, seat.Name, m.Text);
                break;
<<<<<<< HEAD
            case "family": // lobby: the guest picks their own family (ADR-032); same checks as "seat"
                if (seat.Seat < 0 || Started) break;
                var ferr = EditSeat(seat.Seat, seat with { Start = string.IsNullOrWhiteSpace(m.Start) ? null : m.Start, Ready = false });
                if (ferr != null) conn.Send(new NetMessage { T = "notice", Text = ferr });
                seat = Seats.First(s => s.Seat == seat.Seat);
=======
            case "family": // lobby: the guest picks their own family (ADR-032)
                if (seat.Seat < 0 || Started) break;
                try
                {
                    var canon = CanonicalStart(Data, m.Start);
                    int n = seat.Seat;
                    seat = seat with { Start = canon };
                    Seats = Seats.Select(s => s.Seat == n ? s with { Start = canon } : s).ToArray();
                    BroadcastLobby();
                }
                catch (ArgumentException e) { conn.Send(new NetMessage { T = "notice", Text = e.Message }); }
>>>>>>> origin/main
                break;
            case "chat":
                if (seat.Seat < 0 || string.IsNullOrWhiteSpace(m.Text)) break;
                Broadcast(new NetMessage { T = "chat", Name = seat.Name, Text = m.Text });
                RaiseNotice($"{seat.Name}: {m.Text}");
                break;
        }
        return seat;
    }

    /// <summary>A started match's seat with nobody connected: the one with this player's name first, else the first idle one.</summary>
    private LobbySeat? FreeSeatFor(string? name)
    {
        var idle = Seats.Where(s => s.Seat != 0 && _guests.All(g => g.seat.Seat != s.Seat || g.conn.Closed)).ToList();
        return idle.FirstOrDefault(s => string.Equals(s.Name, name?.Trim(), StringComparison.OrdinalIgnoreCase)) ?? idle.FirstOrDefault();
    }

    /// <summary>Times one seat may be rebuilt in a match before the host gives up and flags the whole match: a game that keeps
    /// drifting after a clean rebuild points to a real determinism bug, which a resync cannot cure.</summary>
    public const int MaxResyncsPerSeat = 3;
    private readonly Dictionary<int, int> _resyncs = new();

    /// <summary>How many times each seat has been resynced (tests, diagnostics).</summary>
    public int ResyncCount(int seat) => _resyncs.GetValueOrDefault(seat);

    /// <summary>
    /// A guest's world drifted from the host's. The host is authoritative: send that guest the match from the start again
    /// (seed, start options, journal) and it rebuilds its world by replay, exactly as a hot-join does. Nobody else pauses.
    /// </summary>
    private void Resync(Connection conn, LobbySeat seat, string where)
    {
        int n = _resyncs[seat.Seat] = _resyncs.GetValueOrDefault(seat.Seat) + 1;
        if (n > MaxResyncsPerSeat)
        {
            Desync = $"{seat.Name}'s game keeps disagreeing with the host's {where}, even after {MaxResyncsPerSeat} resyncs. The match is out of sync.";
            Broadcast(new NetMessage { T = "desync", Text = Desync });
            RaiseNotice(Desync);
            return;
        }
        string text = $"{seat.Name}'s game drifted out of step {where}; it is being rebuilt from the host's record.";
        RaiseNotice(text);
        Broadcast(new NetMessage { T = "notice", Text = text });
        SendResume(conn);
    }

    /// <summary>The match so far, for a hot-join or a resync. The journal goes in chunks: a long match's is far bigger than one relay frame.</summary>
    private void SendResume(Connection conn)
    {
        var chunks = _journal.Chunk(ResumeChunkOps).ToList();
        conn.Send(new NetMessage { T = "resume", Seed = Seed, Start = StartOption, Seats = Seats.ToArray(), Ops = chunks.FirstOrDefault() ?? Array.Empty<JournalOp>(),
            More = chunks.Count > 1, Speed = Speed, Debates = InteractiveDebates, AiHouses = AiHouses, AiDifficulty = AiDifficulty });
        for (int k = 1; k < chunks.Count; k++) conn.Send(new NetMessage { T = "ops", Ops = chunks[k], More = k < chunks.Count - 1 });
        conn.Flush();
    }

    /// <summary>Journal entries per resume chunk (~100 bytes each, well under a relay frame).</summary>
    public const int ResumeChunkOps = 500;

    /// <summary>Seats with a player connected right now (the host's always).</summary>
    public int ConnectedSeats => 1 + _guests.Count(g => g.seat.Seat > 0 && !g.conn.Closed);

    // ── Free-text speeches (ADR-011 addendum: the clerk) ──
    public override void Speak(string text) { if (MyFirm != null) HearSpeech(MyFirm, MyName, text); }

    /// <summary>The host hears a speech, shows it to everyone, and its clerk labels it into the command it stamps.</summary>
    private void HearSpeech(string firm, string name, string text)
    {
        text = text.Trim();
        if (text.Length > MaxSpeechChars) text = text[..MaxSpeechChars];
        var d = Sim?.Snapshot().Politics?.Debate;
        if (Sim is null || d is null || !d.Phase.Equals("speech", StringComparison.OrdinalIgnoreCase) || text.Length == 0) return;
        if (d.Seats.Any(x => x.Firm == firm && x.Spoke)) return; // one speech per seat
        Broadcast(new NetMessage { T = "said", Name = name, Text = text });
        RaiseSpeech(name, text);
        Route(new DebateSpeechCommand(Sim.Tick, firm, d.Act, SpeechHash(text), SpeechClerk.Label(Sim, d.Act, text)));
    }

    // ── Great Debates (ADR-011) ──
    /// <summary>Seconds each debate phase waits for players before the host moves it on.</summary>
    public int DebatePhaseSeconds { get; set; } = 120;
    private readonly List<DebatePledgeCommand> _sealed = new();
    private string? _debateKey;
    private readonly System.Diagnostics.Stopwatch _phaseClock = new();

    /// <summary>Pledges are sealed: held here until every seat has pledged (or abstained) or the phase times out,
    /// then released together in seat order, so nobody sees another's pledge before making their own.</summary>
    private void Route(SimCommand cmd)
    {
        if (cmd is DebatePledgeCommand p && Sim is { DebateOpen: true })
        {
            if (_sealed.All(x => x.Firm != p.Firm)) _sealed.Add(p);
            return;
        }
        Exec(cmd);
    }

    private void RunDebate()
    {
        if (Sim is null || !Sim.DebateOpen) { _debateKey = null; _sealed.Clear(); _phaseClock.Reset(); return; }
        var d = Sim.Snapshot().Politics?.Debate;
        if (d is null) return;
        string key = d.Act + "/" + d.Phase + "/" + d.OpenedTick;
        if (key != _debateKey) { _debateKey = key; _phaseClock.Restart(); }
        bool pledgePhase = d.Phase.Equals("pledge", StringComparison.OrdinalIgnoreCase);
        bool timedOut = _phaseClock.Elapsed.TotalSeconds >= DebatePhaseSeconds;
        if (pledgePhase && _sealed.Count > 0)
        {
            var waiting = d.Seats.Where(s => !s.Pledged && !s.Abstained).Select(s => s.Firm).ToHashSet();
            if (timedOut || waiting.All(f => _sealed.Any(x => x.Firm == f)))
            {
                var order = Seats.OrderBy(s => s.Seat).Select(s => s.FirmId).ToList();
                foreach (var p in _sealed.OrderBy(x => order.IndexOf(x.Firm) is var i && i < 0 ? int.MaxValue : i)) Exec(p);
                _sealed.Clear();
                return; // the sim auto-advances when every seat has acted
            }
        }
        if (timedOut)
        {
            _sealed.Clear();
            Exec(new DebateAdvanceCommand(Sim.Tick, d.Act));
            _phaseClock.Restart();
        }
    }

    private void Exec(SimCommand cmd)
    {
        var stamped = cmd with { Tick = Sim!.Tick };
        try { Sim.Execute(stamped); }
        catch (Exception e) when (e is InvalidOperationException or ArgumentException or GameDataException)
        { RaiseNotice("Order refused: " + e.Message); return; }
        _journal.Add(new JournalOp { Cmd = stamped });
        Broadcast(new NetMessage { T = "exec", Cmd = stamped });
    }

    private NetMessage LobbyMessage() =>
        new() { T = "lobby", Seats = Seats.ToArray(), Start = StartOption, Debates = InteractiveDebates, AiHouses = AiHouses, AiDifficulty = AiDifficulty };

    private void BroadcastLobby()
    {
        Broadcast(LobbyMessage());
        RaiseLobby();
    }

    private void Broadcast(NetMessage m)
    {
        foreach (var (conn, seat) in _guests) if (seat.Seat >= 0) conn.Send(m);
    }

    public override void Dispose()
    {
        _stopping = true;
        foreach (var (c, _) in _guests) c.Flush();
        try { _listener?.Stop(); } catch (SocketException) { }
        _relay?.Dispose();
        foreach (var (c, _) in _guests) c.Dispose();
    }
}

/// <summary>A joining player: follows the host's stream and reports its state hash monthly.</summary>
public sealed class LockstepGuest : LockstepPeer
{
    private readonly Connection _conn;
    public override bool IsHost => false;
    public string? RejectReason { get; private set; }

    private LockstepGuest(GameData data, string name, Connection conn) : base(data, name)
    {
        _conn = conn;
        MySeat = -1;
        _conn.Send(new NetMessage { T = "hello", Protocol = Wire.ProtocolVersion, Name = name, Build = Wire.Build, DataHash = Wire.DataHash(data) });
    }

    /// <summary>Connect to a host ("1.2.3.4", "1.2.3.4:7777" or a host name). Throws on failure.</summary>
    /// <summary>A room code ("MILL-4821") goes through the relay; anything else is a direct TCP address.</summary>
    public static LockstepGuest Connect(GameData data, string address, string name, string? relayUrl, int timeoutMs = 8000)
    {
        if (Relay.IsRoomCode(address))
        {
            if (string.IsNullOrWhiteSpace(relayUrl)) throw new IOException("This build has no online relay set; join by IP address.");
            return new LockstepGuest(data, name, new RelayGuestConnection(relayUrl, address, timeoutMs));
        }
        return Connect(data, address, name, timeoutMs);
    }

    public static LockstepGuest Connect(GameData data, string address, string name, int timeoutMs = 5000)
    {
        string host = address.Trim();
        int port = Wire.DefaultPort;
        int colon = host.LastIndexOf(':');
        if (colon > 0 && host.IndexOf(':') == colon && int.TryParse(host[(colon + 1)..], out var p)) { port = p; host = host[..colon]; }
        var client = new TcpClient();
        var task = client.ConnectAsync(host, port);
        if (!task.Wait(timeoutMs) || !client.Connected)
        {
            client.Dispose();
            throw new IOException($"Could not reach {host}:{port}.");
        }
        return new LockstepGuest(data, name, new TcpConnection(client));
    }

    public override void Submit(SimCommand cmd) => _conn.Send(new NetMessage { T = "cmd", Cmd = cmd });

    public void Chat(string text) => _conn.Send(new NetMessage { T = "chat", Text = text });

    /// <summary>Lobby only: this player's own family (ADR-032), e.g. "gentry/newcastle/mining". Null = the match's start.
    /// The host checks it; a bad start comes back as a notice and the seat keeps its old choice.</summary>
    public void ChooseStart(string? start) => _conn.Send(new NetMessage { T = "family", Start = start });

<<<<<<< HEAD
    /// <summary>This guest's seat as the host last broadcast it (null before the welcome).</summary>
    public LobbySeat? Mine => Seats.FirstOrDefault(s => s.Seat == MySeat);

    /// <summary>Ask the host to change this seat (lobby only). Null arguments keep the current value; pass "" for house or
    /// start to clear it. The host answers with a new lobby, or a notice saying why not. Editing clears ready.</summary>
    public void EditSeat(string? name = null, string? house = null, string? colour = null, string? start = null)
    {
        var cur = Mine;
        if (cur is null || Started) return;
        _conn.Send(new NetMessage { T = "seat", Mine = cur with
        {
            Name = name ?? cur.Name,
            House = house is null ? cur.House : house.Length == 0 ? null : house,
            Colour = colour ?? cur.Colour,
            Start = start is null ? cur.Start : start.Length == 0 ? null : start,
            Ready = false,
        } });
        _conn.Flush();
    }

    /// <summary>Say ready (or not) in the lobby.</summary>
    public void SetReady(bool ready)
    {
        var cur = Mine;
        if (cur is null || Started) return;
        _conn.Send(new NetMessage { T = "seat", Mine = cur with { Ready = ready } });
        _conn.Flush();
    }

=======
>>>>>>> origin/main
    private Simulation? _replay; // a hot-join's world while its journal chunks arrive
    private bool _resyncing, _askedResync;
    /// <summary>True while this guest is rebuilding its world after drifting (the journal chunks are arriving).</summary>
    public bool Resyncing => _resyncing;
    /// <summary>Times this guest's world has been rebuilt from the host's record after drifting.</summary>
    public int Resyncs { get; private set; }

    /// <summary>Apply one chunk of the host's journal; the world goes live (Started) after the last chunk.</summary>
    private void Replay(NetMessage m)
    {
        foreach (var op in m.Ops ?? Array.Empty<JournalOp>())
        {
            if (op.Cmd != null) { _replay!.Execute(op.Cmd); continue; }
            for (int i = 0; i < op.Steps; i++) { _replay!.Step(); _seq++; }
        }
        if (m.More) return;
        Sim = _replay;
        _replay = null;
        SendHash();
        if (_resyncing)
        {
            _resyncing = false;
            Desync = null;
            _askedResync = false;
            Resyncs++;
            RaiseNotice("Back in step with the host.");
            return;
        }
        RaiseStarted();
    }

    public override void Speak(string text)
    {
        text = text.Trim();
        if (text.Length > MaxSpeechChars) text = text[..MaxSpeechChars];
        if (text.Length > 0) _conn.Send(new NetMessage { T = "speech", Text = text });
    }

    public override int Poll(int maxSteps = 500)
    {
        int steps = 0;
        while (steps < maxSteps && _conn.Inbox.TryPeek(out var m))
        {
            _conn.Inbox.TryDequeue(out _);
            switch (m.T)
            {
                case "welcome": MySeat = m.Seat; CanClassifySpeech = m.Classify; break;
                case "said": RaiseSpeech(m.Name ?? "", m.Text ?? ""); break;
                case "reject": RejectReason = m.Text; Disconnected = true; RaiseNotice("Refused: " + m.Text); break;
                case "lobby":
                    Seats = m.Seats ?? Array.Empty<LobbySeat>();
                    StartOption = m.Start; InteractiveDebates = m.Debates; AiHouses = m.AiHouses; AiDifficulty = m.AiDifficulty;
                    RaiseLobby();
                    break;
                case "resume":
                    Seats = m.Seats ?? Seats;
                    Seed = m.Seed;
                    StartOption = m.Start;
                    Speed = m.Speed;
                    InteractiveDebates = m.Debates;
                    AiHouses = m.AiHouses;
                    AiDifficulty = m.AiDifficulty;
                    _resyncing = Sim != null; // a resume while playing is a resync: rebuild from the start
                    _seq = 0;
                    _replay = CreateSimulation(Data, m.Seed, m.Start!, Seats, m.Debates, m.AiHouses, m.AiDifficulty);
                    Replay(m);
                    break;
                case "ops":
                    if (_replay != null) Replay(m);
                    break;
                case "start":
                    Seats = m.Seats ?? Seats;
                    Seed = m.Seed;
                    StartOption = m.Start;
                    InteractiveDebates = m.Debates;
                    AiHouses = m.AiHouses;
                    AiDifficulty = m.AiDifficulty;
                    Sim = CreateSimulation(Data, m.Seed, m.Start!, Seats, m.Debates, m.AiHouses, m.AiDifficulty);
                    SendHash();
                    RaiseStarted();
                    break;
                case "exec":
                    if (Sim != null && m.Cmd != null) Sim.Execute(m.Cmd);
                    break;
                case "step":
                    if (Sim is null) break;
                    if (m.Tick != Sim.Tick) { FlagDesync($"Lost step: host at day {m.Tick}, this game at day {Sim.Tick}. Asking the host to resync.", askResync: true); break; }
                    long before = Sim.Tick;
                    Sim.Step();
                    steps++;
                    _seq++;
                    if (Sim.Tick != before && Sim.Tick % Simulation.TicksPerMonth == 0) SendHash();
                    RaiseStepped();
                    break;
                case "speed": Speed = m.Speed; break;
                case "desync": FlagDesync(m.Text ?? "Out of sync."); break;
                case "notice": RaiseNotice(m.Text ?? ""); break;
                case "chat": RaiseNotice($"{m.Name}: {m.Text}"); break;
            }
        }
        if (_hb.ElapsedMilliseconds >= LockstepHost.HeartbeatMs) { _conn.Send(new NetMessage { T = "hb" }); _hb.Restart(); }
        if (_conn.Closed && _conn.Inbox.IsEmpty && !Disconnected)
        {
            Disconnected = true;
            RaiseNotice("Lost the connection to the host.");
        }
        return steps;
    }

    /// <summary>Ticks received from the host but not yet applied (lag indicator).</summary>
    public int Backlog => _conn.Inbox.Count;

    private long _seq;
    private readonly System.Diagnostics.Stopwatch _hb = System.Diagnostics.Stopwatch.StartNew();
    private void SendHash() => _conn.Send(new NetMessage { T = "hash", Tick = Sim!.Tick, Seq = _seq, Hash = Sim.StateHash() });

    private void FlagDesync(string why, bool askResync = false)
    {
        if (Desync != null) return;
        Desync = why;
        RaiseNotice(why);
        if (askResync && !_askedResync) { _askedResync = true; _conn.Send(new NetMessage { T = "resync" }); }
    }

    public override void Dispose() => _conn.Dispose();
}
