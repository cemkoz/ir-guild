IR Guild prototype (Phase 1)
============================

To play: double-click IRGuild.exe. Keep it in this folder next to the "data_IRGuildClient_windows_x86_64" folder.
You don't need to install anything else.

If Windows says "Windows protected your PC": click "More info", then "Run anyway".
The prototype isn't code-signed, so Windows doesn't recognise it yet.

How to play: open the "How to play" tab in the game. Short version:
- Pick a start: merchant (cash) or landed gentry (an estate farm and a coal pit).
- The game starts paused. Use the speed buttons at the top, or press Space.
- Click a town on the map to see its market and build works there.
- Use "Your firm" > "New trade route" to ship goods between towns every month.
- Grow your net worth. Don't let your cash stay below zero for 6 months.

Multiplayer (2 to 4 players)
============================
Everyone needs the SAME build (same zip). One player hosts; their game is the server.

Online with a room code (easiest)
- The host clicks "Multiplayer...", then "Host online (room code)". The lobby shows a code like MILL-4821.
- Friends click "Multiplayer...", type the code in "Room code or address" and click "Join".
- Nothing else to set up: no Tailscale, no router settings.

Try it on one PC first
- Start IRGuild.exe, click "Multiplayer...", type a name, click "Host".
- Start IRGuild.exe a second time, "Multiplayer...", another name, address 127.0.0.1, "Join".
- In the first window click "Start the game".
  (Shortcut: from a command prompt in this folder:
     IRGuild.exe -- --host --name Alice --autostart 2
     IRGuild.exe -- --join 127.0.0.1 --name Bob )

Same house or office network
- The host clicks "Host". The lobby shows the host's address (e.g. 192.168.1.23).
- Friends type that address and click "Join".
- If Windows Firewall asks about IR Guild on the host, tick Private (and Public) networks and click Allow.

Over the internet: easiest way, Tailscale (free, about 2 minutes each)
1. Everyone installs Tailscale from https://tailscale.com/download and signs in.
2. The host invites friends to their tailnet: Tailscale admin console > Users > Invite users
   (or Machines > the host's PC > Share... to share just that one machine).
3. The host clicks "Host". The lobby lists an address starting with 100. (the Tailscale address).
4. Friends type that 100.x.y.z address and click "Join".
(ZeroTier or Radmin VPN work the same way: join the same network, then use the host's address on it.)

Over the internet: without a VPN, port forwarding
1. On the host's router, forward TCP port 7777 to the host PC's LAN address (shown in the lobby).
2. The host finds their public address (search "what is my ip").
3. Friends join that public address. Allow IR Guild through Windows Firewall on the host.

How a match works
- The host controls pause and speed for everyone; other players' speed buttons follow the host.
- Orders (build, buy, sell, routes) work for everyone at any time, including while paused.
- Each player runs a family firm with the start the host chose; the four AI houses play too.
- Every month the games check they still agree. If the top bar says OUT OF SYNC, the copies
  have drifted apart (please tell us); start a new match.
- Not yet: rejoining after a dropped connection, saving a multiplayer game, chat.
  If someone drops, the game continues and their firm stands idle.
