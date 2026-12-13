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
/// Multiplayer menu and lobby (ADR-009). The host's game is the relay: friends connect to its address on TCP 7777.
/// Command-line shortcuts for testing two copies on one PC: "-- --host [--name A] [--start merchant] [--autostart 2]"
/// and "-- --join 127.0.0.1 [--name B]".
/// </summary>
public partial class Main
{
    private LockstepPeer? _lobby;
    private string _lobbyError = "";

    private void ShowMultiplayer()
    {
        var data = GameData.LoadEmbedded();
        var col = Ui.Column(10);
        col.AddChild(Ui.Label("Multiplayer", 30));
        col.AddChild(Ui.Label("Up to four families compete in the same Britain. One player hosts; the others join the host's address. "
            + "Everyone needs the same build of the game.", 14, UiTheme.InkSoft, true));
        var name = new LineEdit { Text = System.Environment.UserName is { Length: > 0 } u ? u : "Player", CustomMinimumSize = new Vector2(240, 0) };
        col.AddChild(Ui.Row(Ui.Label("Your name", 15), name));
        col.AddChild(Ui.Rule());

        col.AddChild(Ui.Label("Host a game", 19));
        var start = new OptionButton();
        foreach (var o in data.Scenario.StartOptions) start.AddItem(o.Name);
        var port = new LineEdit { Text = Wire.DefaultPort.ToString(CultureInfo.InvariantCulture), CustomMinimumSize = new Vector2(90, 0) };
        col.AddChild(Ui.Row(Ui.Label("Every family begins as", 15), start, Ui.Label("Port", 15), port));
        col.AddChild(Ui.Row(Ui.Button("Host", () =>
        {
            int p = int.TryParse(port.Text, out var pp) ? pp : Wire.DefaultPort;
            HostLobby(name.Text, data.Scenario.StartOptions[start.Selected].Id, p);
        }, "Open a lobby on this computer")));
        col.AddChild(Ui.Rule());

        col.AddChild(Ui.Label("Join a game", 19));
        var addr = new LineEdit { Text = "127.0.0.1", PlaceholderText = "host address, e.g. 100.101.102.103", CustomMinimumSize = new Vector2(300, 0) };
        col.AddChild(Ui.Row(Ui.Label("Host address", 15), addr, Ui.Button("Join", () => JoinLobby(name.Text, addr.Text))));
        col.AddChild(Ui.Label("Same PC: 127.0.0.1. Same network: the host's LAN address (shown in their lobby). "
            + "Over the internet: the host's Tailscale address, or their public address if they forwarded TCP port 7777. See README.txt.",
            13, UiTheme.InkSoft, true));
        if (_lobbyError.Length > 0) col.AddChild(Ui.Label(_lobbyError, 14, UiTheme.Bad, true));
        col.AddChild(Ui.Row(Ui.Button("Back", () => { _lobbyError = ""; CloseOverlay(); ShowStartScreen(); }, "Esc")));
        ShowOverlay(col, 720);
    }

    private void HostLobby(string name, string start, int port)
    {
        try
        {
            var host = new LockstepHost(GameData.LoadEmbedded(), name, port);
            _pendingStart = start;
            AttachLobby(host);
        }
        catch (SocketException e) { _lobbyError = $"Could not open port {port}: {e.Message}"; ShowMultiplayer(); }
    }

    private void JoinLobby(string name, string address)
    {
        try { AttachLobby(LockstepGuest.Connect(GameData.LoadEmbedded(), address, name)); }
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
        if (l is LockstepHost h)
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
        var row = Ui.Row();
        if (l is LockstepHost host)
            row.AddChild(Ui.Button($"Start the game ({l.Seats.Count} player{(l.Seats.Count == 1 ? "" : "s")})",
                () => host.StartMatch((ulong)(Time.GetUnixTimeFromSystem() * 1000) % 1_000_000, _pendingStart)));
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
            h.StartMatch(42, _pendingStart);
        if (_lobby.Started)
        {
            var peer = _lobby;
            _lobby = null;
            StartGame(new GameSession(peer));
            // Test hooks: --demo places a weaving shed for this seat; --speed N sets the host's speed.
            if (_args.ContainsKey("demo")) _game!.Do(new IRGuild.Sim.Commands.BuildCommand(_game.Tick, _game.Me, "manchester", "weaving_shed"));
            if (_args.TryGetValue("speed", out var sp)) SetSpeed(int.Parse(sp, CultureInfo.InvariantCulture));
        }
        return true;
    }

    private void QuickNet()
    {
        string name = _args.TryGetValue("name", out var n) ? n : (_args.ContainsKey("host") ? "Host" : "Guest");
        if (_args.TryGetValue("start", out var s)) _pendingStart = s;
        if (_args.ContainsKey("host")) HostLobby(name, _pendingStart, Wire.DefaultPort);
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
