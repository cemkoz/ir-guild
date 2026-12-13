using System;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using Godot;
using IRGuild.Net;
using IRGuild.Sim.Data;

namespace IRGuild.Client;

/// <summary>
/// Multiplayer menu and lobby (ADR-009, ADR-010). Online: the host gets a room code from the Cloudflare relay and
/// friends type it. Direct: friends connect to the host's address on TCP 7777.
/// Command-line shortcuts for testing two copies on one PC: "-- --host [--online] [--name A] [--start merchant] [--autostart 2]"
/// and "-- --join 127.0.0.1|MILL-4821 [--name B]". "--relay URL" (or a relay.txt next to the game) overrides the relay.
/// </summary>
public partial class Main
{
    private LockstepPeer? _lobby;
    private string _lobbyError = "";

    /// <summary>Read build.txt (written by the release workflow) so joins can check everyone runs the same build.</summary>
    private static void LoadBuildLabel()
    {
        try
        {
            var file = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(OS.GetExecutablePath()) ?? ".", "build.txt");
            if (System.IO.File.Exists(file)) Wire.Build = System.IO.File.ReadAllText(file).Trim();
        }
        catch (System.IO.IOException) { }
    }

    private void ShowMultiplayer()
    {
        var data = GameData.LoadEmbedded();
        var col = Ui.Column(10);
        col.AddChild(Ui.Label("Multiplayer", 30));
        col.AddChild(Ui.Label("Up to four families compete in the same Britain. One player hosts; the others join the host's address. "
            + $"Everyone needs the same build of the game (this is build {Wire.Build}).", 14, UiTheme.InkSoft, true));
        var name = new LineEdit { Text = System.Environment.UserName is { Length: > 0 } u ? u : "Player", CustomMinimumSize = new Vector2(240, 0) };
        col.AddChild(Ui.Row(Ui.Label("Your name", 15), name));
        col.AddChild(Ui.Rule());

        col.AddChild(Ui.Label("Host a game", 19));
        var start = new OptionButton();
        foreach (var o in data.Scenario.StartOptions) start.AddItem(o.Name);
        var port = new LineEdit { Text = Wire.DefaultPort.ToString(CultureInfo.InvariantCulture), CustomMinimumSize = new Vector2(90, 0) };
        col.AddChild(Ui.Row(Ui.Label("Every family begins as", 15), start, Ui.Label("Port", 15), port));
        bool online = RelayUrl().Length > 0;
        col.AddChild(Ui.Row(
            Ui.Button("Host online (room code)", () => HostLobby(name.Text, data.Scenario.StartOptions[start.Selected].Id, Wire.DefaultPort, true),
                online ? "Get a room code; friends anywhere type it to join. Nothing to set up." : "This build has no online relay", !online),
            Ui.Button("Host by IP address", () =>
            {
                int p = int.TryParse(port.Text, out var pp) ? pp : Wire.DefaultPort;
                HostLobby(name.Text, data.Scenario.StartOptions[start.Selected].Id, p, false);
            }, "Friends connect to this computer directly: same PC, same network, Tailscale or a forwarded port")));
        col.AddChild(Ui.Rule());

        col.AddChild(Ui.Label("Join a game", 19));
        var addr = new LineEdit { Text = "", PlaceholderText = "room code (e.g. MILL-4821) or address (e.g. 127.0.0.1)", CustomMinimumSize = new Vector2(360, 0) };
        col.AddChild(Ui.Row(Ui.Label("Room code or address", 15), addr, Ui.Button("Join", () => JoinLobby(name.Text, addr.Text))));
        col.AddChild(Ui.Label("Online: type the host's room code. Same PC: 127.0.0.1. Same network: the host's LAN address (shown in their lobby). "
            + "See README.txt.", 13, UiTheme.InkSoft, true));
        if (_lobbyError.Length > 0) col.AddChild(Ui.Label(_lobbyError, 14, UiTheme.Bad, true));
        col.AddChild(Ui.Row(Ui.Button("Back", () => { _lobbyError = ""; CloseOverlay(); ShowStartScreen(); }, "Esc")));
        ShowOverlay(col, 720);
    }

    private void HostLobby(string name, string start, int port, bool online)
    {
        try
        {
            var host = new LockstepHost(GameData.LoadEmbedded(), name, port, online ? RelayUrl() : null);
            _pendingStart = start;
            AttachLobby(host);
        }
        catch (SocketException e) { _lobbyError = $"Could not open port {port}: {e.Message}"; ShowMultiplayer(); }
        catch (System.IO.IOException e) { _lobbyError = "Could not reach the online relay: " + e.Message; ShowMultiplayer(); }
    }

    private void LockstepHostResume(SaveGame.File f, bool online)
    {
        _inMenu = false;
        CloseOverlay();
        try
        {
            var host = new LockstepHost(GameData.LoadEmbedded(), f.Seats![0].Name, Wire.DefaultPort, online ? RelayUrl() : null);
            host.ResumeMatch(f.Seed, f.Start, f.Seats, f.Debates, f.AiHouses, f.Journal!);
            _pendingStart = f.Start;
            _lobby?.Dispose();
            _lobby = host;
            _lobbyError = "";
            PumpLobby(); // starts the game frame at once
            _councilYear = _game!.Snap.Year;
            _autosaveYear = _game.Snap.Year;
            ShowResumeNotice(host, f);
        }
        catch (System.Net.Sockets.SocketException e) { _lobbyError = "Could not open the port: " + e.Message; ShowMultiplayer(); }
        catch (System.IO.IOException e) { _lobbyError = "Could not reach the online relay: " + e.Message; ShowMultiplayer(); }
    }

    private void ShowResumeNotice(LockstepHost host, SaveGame.File f)
    {
        var col = Ui.Column(10);
        col.AddChild(Ui.Label("Match resumed, paused", 24));
        if (host.Sim!.StateHash() != f.Hash)
            col.AddChild(Ui.Label($"Saved by build {f.Build}; the rules have changed since, so the position differs slightly from the save.", 13, UiTheme.InkSoft, true));
        if (host.RoomCode is { } code)
        {
            col.AddChild(Ui.Label("Room code", 15));
            col.AddChild(Ui.Label(code, 40, UiTheme.Gold));
            col.AddChild(Ui.Row(Ui.Button("Copy code", () => DisplayServer.ClipboardSet(code))));
        }
        else foreach (var ip in LocalAddresses()) col.AddChild(Ui.Label($"Friends join {ip} (port {host.Port})", 16, UiTheme.Gold));
        var others = host.Seats.Where(s => s.Seat != 0).Select(s => s.Name).ToList();
        col.AddChild(Ui.Label((others.Count > 0 ? "Each friend joins with the name they played under and gets their house back: " + string.Join(", ", others) + ". "
            : "") + "Houses with nobody seated stand idle. Start the clock when everyone is in.", 14, null, true));
        col.AddChild(Ui.Row(Ui.Button("To the game", CloseOverlay)));
        ShowOverlay(col, 560);
    }

    /// <summary>The relay URL: --relay, else relay.txt next to the game, else the build's default.</summary>
    private string RelayUrl()
    {
        if (_args.TryGetValue("relay", out var r)) return r;
        try
        {
            var file = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(OS.GetExecutablePath()) ?? ".", "relay.txt");
            if (System.IO.File.Exists(file)) return System.IO.File.ReadAllText(file).Trim();
        }
        catch (System.IO.IOException) { }
        return Relay.DefaultUrl;
    }

    private (string name, string address)? _lastJoin;
    private bool _dropShown;

    /// <summary>A guest who lost the host gets a Rejoin button (hot-join puts them back in their seat).</summary>
    private void CheckDropped()
    {
        if (_game?.Net is not LockstepGuest { Disconnected: true } || _dropShown) return;
        _dropShown = true;
        var col = Ui.Column(10);
        col.AddChild(Ui.Label("Connection lost", 26));
        col.AddChild(Ui.Label("The link to the host dropped. If the host's game is still open you can rejoin: you get your seat back "
            + "and catch up to the present.", 15, null, true));
        var row = Ui.Row();
        if (_lastJoin is { } j) row.AddChild(Ui.Button("Rejoin", () => { _dropShown = false; _game?.Net?.Dispose(); JoinLobby(j.name, j.address); }));
        row.AddChild(Ui.Button("Main menu", () =>
        {
            _dropShown = false;
            _game?.Net?.Dispose();
            CloseOverlay();
            foreach (var c in GetChildren().Skip(1)) c.QueueFree();
            _game = null;
            ShowStartScreen();
        }));
        col.AddChild(row);
        ShowOverlay(col, 560);
    }

    private void JoinLobby(string name, string address)
    {
        _lastJoin = (name, address);
        try { AttachLobby(LockstepGuest.Connect(GameData.LoadEmbedded(), address, name, RelayUrl())); }
        catch (Exception e) when (e is System.IO.IOException or SocketException or AggregateException or ArgumentException)
        { _lobbyError = $"Could not join {address}: {e.GetBaseException().Message}"; ShowMultiplayer(); }
    }

    private string _pendingStart = "merchant";

    private void AttachLobby(LockstepPeer peer)
    {
        _lobby?.Dispose();
        _lobby = peer;
        _lobbyError = "";
        peer.LobbyChanged += ShowLobby;
        ShowLobby();
    }

    private void ShowLobby()
    {
        if (_lobby is null || _lobby.Started) return;
        var l = _lobby;
        var col = Ui.Column(10);
        col.AddChild(Ui.Label(l.IsHost ? "Your lobby" : "Waiting for the host", 28));
        if (l is LockstepHost { RoomCode: { } code })
        {
            GD.Print("Room code: " + code);
            col.AddChild(Ui.Label("Room code", 15));
            col.AddChild(Ui.Label(code, 40, UiTheme.Gold));
            col.AddChild(Ui.Row(Ui.Button("Copy code", () => DisplayServer.ClipboardSet(code))));
            col.AddChild(Ui.Label("Friends click Multiplayer, type this code and Join. Nothing else to set up.", 14, UiTheme.InkSoft, true));
        }
        else if (l is LockstepHost h)
        {
            var ips = LocalAddresses();
            col.AddChild(Ui.Label($"Friends join this address (port {h.Port}):", 15));
            foreach (var ip in ips) col.AddChild(Ui.Label("    " + ip + (ip.StartsWith("100.") ? "   (Tailscale: use this over the internet)" : "   (same network)"), 16, UiTheme.Gold));
            col.AddChild(Ui.Label("A second copy on this PC can join 127.0.0.1. Windows may ask to let IR Guild through the firewall: allow it.", 13, UiTheme.InkSoft, true));
        }
        col.AddChild(Ui.Rule());
        col.AddChild(Ui.Label("Players", 18));
        foreach (var s in l.Seats)
            col.AddChild(Ui.Label($"{s.Seat + 1}. {s.Name}" + (s.Seat == 0 ? " (host)" : "") + (s.Seat == l.MySeat ? "  ← you" : ""), 16));
        if (l.Seats.Count == 0) col.AddChild(Ui.Label("Connecting…", 15, UiTheme.InkSoft));
        // The host chooses the rival AI houses; guests learn the number when the match starts (ADR-015).
        if (l.IsHost) { col.AddChild(Ui.Rule()); col.AddChild(AiHousesPicker(ShowLobby)); }
        else col.AddChild(Ui.Label("The host chooses how many rival AI houses join, and how skilled they are.", 13, UiTheme.InkSoft, true));
        var row = Ui.Row();
        if (l is LockstepHost host)
            row.AddChild(Ui.Button($"Start the game ({l.Seats.Count} player{(l.Seats.Count == 1 ? "" : "s")})",
                () => host.StartMatch((ulong)(Time.GetUnixTimeFromSystem() * 1000) % 1_000_000, _pendingStart, debates: true, aiHouses: AiHousesChoice, aiDifficulty: AiDifficultyChoice)));
        row.AddChild(Ui.Button("Leave", () => { _lobby?.Dispose(); _lobby = null; CloseOverlay(); ShowMultiplayer(); }));
        col.AddChild(row);
        ShowOverlay(col, 640);
    }

    /// <summary>Pump the lobby while no game runs. True while a lobby is open (the caller skips its game loop).</summary>
    private bool PumpLobby()
    {
        if (_lobby is null) return false;
        _lobby.Poll();
        if (_lobby is LockstepGuest g && g.Disconnected)
        {
            _lobbyError = g.RejectReason ?? "Lost the connection to the host.";
            _lobby.Dispose();
            _lobby = null;
            ShowMultiplayer();
            return true;
        }
        if (_lobby is LockstepHost h && !h.Started && _args.TryGetValue("autostart", out var n)
            && int.TryParse(n, out var need) && h.Seats.Count >= need)
            h.StartMatch(42, _pendingStart, debates: true, aiHouses: AiHousesChoice, aiDifficulty: AiDifficultyChoice);
        if (_lobby.Started)
        {
            var peer = _lobby;
            _lobby = null;
            StartGame(new GameSession(peer));
            // Test hooks: --demo places a weaving shed for this seat; --speed N sets the host's speed.
            if (_args.ContainsKey("demo")) _game!.Do(new IRGuild.Sim.Commands.BuildCommand(_game.Tick, _game.Me, "manchester", "weaving_shed"));
            if (_args.TryGetValue("speed", out var sp)) SetSpeed(int.Parse(sp, CultureInfo.InvariantCulture));
            // --mpsteps N --save NAME: the host steps N days and saves (headless check of multiplayer saves).
            if (peer is LockstepHost hs && _args.TryGetValue("mpsteps", out var ms) && _args.TryGetValue("save", out var svn))
            {
                for (int i = 0; i < int.Parse(ms, CultureInfo.InvariantCulture); i++) hs.StepOnce();
                GD.Print($"saved {SaveGame.Save(_game!, svn)} tick={hs.Sim!.Tick} hash={hs.Sim.StateHash()}");
            }
        }
        return true;
    }

    private void QuickNet()
    {
        string name = _args.TryGetValue("name", out var n) ? n : (_args.ContainsKey("host") ? "Host" : "Guest");
        if (_args.TryGetValue("start", out var s)) _pendingStart = s;
        if (_args.ContainsKey("host")) HostLobby(name, _pendingStart, Wire.DefaultPort, _args.ContainsKey("online"));
        else JoinLobby(name, _args["join"]);
    }

    private static string[] LocalAddresses()
    {
        try
        {
            var list = Dns.GetHostAddresses(Dns.GetHostName())
                .Where(a => a.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a))
                .Select(a => a.ToString()).Distinct().ToArray();
            return list.Length > 0 ? list : new[] { "127.0.0.1" };
        }
        catch (SocketException) { return new[] { "127.0.0.1" }; }
    }

    public override void _ExitTree()
    {
        _lobby?.Dispose();
        _game?.Net?.Dispose();
    }
}
