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

    private void HostLobby(string name, string start, int port, bool online)
    {
        try
        {
            var host = new LockstepHost(GameData.LoadEmbedded(), name, port, online ? RelayUrl() : null);
            var error = host.SetMatchOptions(start, debates: true, aiHouses: _aiHouses < 0 ? null : AiHousesChoice, aiDifficulty: AiDifficultyChoice);
            if (error != null) { host.Dispose(); _lobbyError = error; ShowMultiplayer(); return; }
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
            host.ResumeMatch(f.Seed, f.Start, f.Seats, f.Debates, f.AiHouses, f.Journal!, f.AiDifficulty);
            _lobby?.Dispose();
            _lobby = host;
            _lobbyError = "";
            PumpLobby(); // starts the game frame at once
            _councilYear = _game!.Snap.Year; _seenTech = null; _notices.Clear();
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

    private LobbyView? _room;

    private void AttachLobby(LockstepPeer peer)
    {
        _lobby?.Dispose();
        _lobby = peer;
        _lobbyError = "";
        _room = new LobbyView(this, peer);
        _room.Show();
    }

    private void LeaveLobby()
    {
        _room?.Detach();
        _room = null;
        _lobby?.Dispose();
        _lobby = null;
        ShowMultiplayer();
    }

    /// <summary>Pump the lobby while no game runs. True while a lobby is open (the caller skips its game loop).</summary>
    private bool PumpLobby()
    {
        if (_lobby is null) return false;
        _lobby.Poll();
        if (_lobby is LockstepGuest g && g.Disconnected)
        {
            _lobbyError = g.RejectReason ?? "Lost the connection to the host.";
            LeaveLobby();
            return true;
        }
        if (_lobby is LockstepHost h && !h.Started && _args.TryGetValue("autostart", out var n)
            && int.TryParse(n, out var need) && h.Seats.Count >= need)
            h.StartMatch(42); // explicit command-line test hook
        if (_lobby.Started)
        {
            var peer = _lobby;
            _room?.Detach();
            _room = null;
            _inMenu = false;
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
        if (_args.ContainsKey("host")) HostLobby(name, _args.TryGetValue("start", out var s) ? s : "merchant", Wire.DefaultPort, _args.ContainsKey("online"));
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
