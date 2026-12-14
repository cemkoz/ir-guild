using System;
using System.Linq;
using Godot;
using IRGuild.Client.Widgets;
using IRGuild.Net;
using IRGuild.Sim;
using IRGuild.Sim.Data;

namespace IRGuild.Client;

public partial class Main
{
    /// <summary>Pre-game room only. Keep the local editor alive while other seats and match settings change.</summary>
    private sealed class LobbyView
    {
        private readonly Main _main;
        private readonly LockstepPeer _peer;
        private readonly GameData _data = GameData.LoadEmbedded();
        private readonly LockstepHost? _host;
        private readonly LockstepGuest? _guest;
        private readonly VBoxContainer[] _slots = new VBoxContainer[LockstepHost.MaxSeats];
        private VBoxContainer _options = null!;
        private HBoxContainer _footer = null!;
        private Label _message = null!;
        private bool _choosingFamily;
        private Action<LobbySeat, ResolvedStart>? _refreshMine;
        private LobbySeat? _pending;
        private bool _editRefused;

        public LobbyView(Main main, LockstepPeer peer)
        {
            _main = main;
            _peer = peer;
            _host = peer as LockstepHost;
            _guest = peer as LockstepGuest;
            peer.LobbyChanged += Refresh;
            peer.Notice += Notice;
        }

        public void Detach()
        {
            _peer.LobbyChanged -= Refresh;
            _peer.Notice -= Notice;
        }

        private void Notice(string text)
        {
            // A refused edit leaves the authoritative seat unchanged.
            if (_pending != null)
            {
                _pending = null;
                Refresh();
            }
            Toast(text);
        }

        // Menu buttons do not take focus. Commit a live name before leaving the card.
        private bool CommitName()
        {
            _editRefused = false;
            if (_main.GetViewport().GuiGetFocusOwner() is LineEdit field) field.ReleaseFocus();
            return !_editRefused;
        }

        private void Toast(string text)
        {
            var message = _message;
            message.Text = text;
            _main.GetTree().CreateTimer(5).Timeout += () =>
            {
                if (IsInstanceValid(message) && message.Text == text) message.Text = "";
            };
        }

        public void Show()
        {
            _choosingFamily = false;
            _refreshMine = null;
            string address = _host?.RoomCode ?? (_host != null
                ? string.Join("  ·  ", LocalAddresses().Select(ip => $"{ip}:{_host.Port}"))
                : _main._lastJoin?.address ?? "");
            string heading = _host?.RoomCode != null ? "Room code" : "Multiplayer";
            var col = _main.HouseSheet($"{heading} · {address}", "Houses in the match",
                _host?.RoomCode is { } code ? Ui.Button("Copy code", () => DisplayServer.ClipboardSet(code)) : null, wide: true);

            var seats = Ui.Column(14);
            for (int i = 0; i < _slots.Length; i += 2)
            {
                var line = Ui.Row(_slots[i] = Ui.Column(0), _slots[i + 1] = Ui.Column(0));
                line.AddThemeConstantOverride("separation", 14);
                line.SizeFlagsVertical = SizeFlags.ExpandFill;
                line.CustomMinimumSize = new Vector2(0, 291);
                seats.AddChild(line);
            }
            seats.SizeFlagsStretchRatio = 2.5f;
            _options = Ui.Column(14);
            var settings = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            settings.AddThemeStyleboxOverride("panel", UiTheme.Box(Palette.PaperLight, Palette.PaperEdge, 1, 0, 18, 16));
            settings.AddChild(_options);
            var body = Ui.Row(seats, settings);
            body.AddThemeConstantOverride("separation", 16);
            col.AddChild(body);
            _footer = Ui.Row();
            _message = Kit.Label("", Kit.Serif, 19, Palette.Prussian, true);
            _message.VerticalAlignment = VerticalAlignment.Center;
            col.AddChild(Ui.Row(Ui.Button("Leave", _main.LeaveLobby), _message, _footer));
            Refresh();
        }

        private void Refresh()
        {
            if (_peer.Started) return;
            if (_guest?.Mine is { } mine && _main._lastJoin is { } join)
                _main._lastJoin = (mine.Name, join.address);
            if (_choosingFamily) return;
            for (int i = 0; i < _slots.Length; i++)
            {
                var slot = _slots[i];
                var seat = _peer.Seats.FirstOrDefault(s => s.Seat == i);
                bool own = seat != null && seat.Seat == _peer.MySeat;
                if (!own || _refreshMine == null) Ui.Clear(slot);
                if (seat == null)
                {
                    var vacant = Kit.Label(_peer.Seats.Count == 0 && i == 0 ? "Connecting…" : "Open seat", Kit.Display, 33, Palette.InkSoft);
                    vacant.VerticalAlignment = VerticalAlignment.Center;
                    vacant.HorizontalAlignment = HorizontalAlignment.Center;
                    vacant.SizeFlagsVertical = SizeFlags.ExpandFill;
                    vacant.AddThemeStyleboxOverride("normal", UiTheme.Box(new Color(Palette.PaperLight, .4f), Palette.PaperEdge, 1, 0, 10, 10));
                    slot.AddChild(vacant);
                    continue;
                }
                var family = Resolve(seat.Start);
                if (!own || _refreshMine == null) slot.AddChild(SeatCard(seat, family, own));
                if (own)
                {
                    if (_pending is { } p && seat.Name == p.Name && seat.House == p.House && seat.Colour == p.Colour && seat.Start == p.Start)
                        _pending = null;
                    _refreshMine!(seat, family);
                }
            }
            if (_guest != null || _options.GetChildCount() == 0) MatchOptions();
            UpdatePosition();
            Ui.Clear(_footer);
            if (_host != null)
            {

                var start = MockButton($"Start the game ({_host.Seats.Count} player{(_host.Seats.Count == 1 ? "" : "s")})", () =>
                {
                    if (_host.AllReady && CommitName()) _host.StartMatch((ulong)(Time.GetUnixTimeFromSystem() * 1000) % 1_000_000);
                }, primary: true, disabled: !_host.AllReady);
                if (!_host.AllReady)
                {
                    start.TooltipText = "Waiting for " + string.Join(", ", _host.Seats.Where(s => !s.Ready).Select(s => s.Name));
                    var summary = Kit.Label(start.TooltipText, Kit.Serif, 18, Palette.InkSoft);
                    summary.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
                    summary.CustomMinimumSize = new Vector2(270, 0);
                    summary.HorizontalAlignment = HorizontalAlignment.Right;
                    summary.VerticalAlignment = VerticalAlignment.Center;
                    _footer.AddChild(summary);
                }
                _footer.AddChild(start);
            }
            else _footer.AddChild(Kit.Label("The host starts the game when everyone is ready.", Kit.Serif, 18, Palette.InkSoft));
        }

        private ResolvedStart Resolve(string? start) =>
            StartSpec.Parse(start ?? _peer.StartOption ?? _data.Scenario.StartOptions[0].Id).Resolve(_data);

        private Control SeatCard(LobbySeat seat, ResolvedStart family, bool own)
        {
            var box = new PanelContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
            var style = UiTheme.Box(own ? Palette.PaperLight : new Color("f5efdf"), Palette.PaperEdge, 1, 0, 17, 12);
            box.AddThemeStyleboxOverride("panel", style);
            var col = Ui.Column(8);
            var top = Ui.Column(0);
            var nick = Kit.Label("", Kit.Caps, 15, Palette.InkSoft);
            var firm = Kit.Label("", Kit.Display, 33, Palette.Ink);
            nick.TextOverrunBehavior = firm.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            top.AddChild(nick);
            top.AddChild(firm);
            var badge = MockTag("", Palette.Prussian);
            badge.AddThemeFontSizeOverride("font_size", Kit.Px(15));
            var flag = new ColorRect { CustomMinimumSize = new Vector2(6, 0) };
            box.AddChild(Ui.Row(flag, col));
            col.AddChild(Ui.Row(top, badge));
            var summary = Kit.Label("", Kit.Serif, 18, Palette.InkSoft, true);
            summary.CustomMinimumSize = new Vector2(0, 42);
            col.AddChild(summary);
            void Identity(LobbySeat s, ResolvedStart f)
            {
                flag.Color = HouseColours.Paint(s.Colour ?? Wire.HouseColours[0]);
                nick.Text = s.Name.ToUpperInvariant() + (s.Seat == 0 ? " · HOST" : "") + (own ? " · YOU" : "");
                nick.TooltipText = s.Name;
                firm.Text = firm.TooltipText = s.FirmId;
                badge.Text = s.Ready ? "READY ✓" : "CHOOSING…";
                summary.Text = FamilySummary(_data, f);
            }
            if (!own)
            {
                Identity(seat, family);
                var town = TownEngraving(_data.Cities[family.HomeCity].Id);
                town.SizeFlagsVertical = SizeFlags.ExpandFill;
                col.AddChild(town);
                return box;
            }

            var nickname = new LineEdit { MaxLength = Wire.MaxNameChars };
            var house = new LineEdit { MaxLength = Wire.MaxHouseChars };
            col.AddChild(Ui.Row(FamilyField("Nickname", nickname), FamilyField("House name", house)));
            var swatches = Ui.Row();
            col.AddChild(swatches);
            var actions = Ui.Row(Ui.Button("Family…", Family));
            col.AddChild(actions);
            Button? ready = null;
            if (_guest != null)
            {
                ready = Ui.Button("Ready", () =>
                {
                    if (CommitName() && _guest.Mine is { } s && _pending == null) _guest.SetReady(!s.Ready);
                });
                actions.AddChild(ready);
                col.AddChild(Kit.Label("Changing anything un-readies you.", Kit.Serif, 17, Palette.InkSoft));
            }
            void Editor(LineEdit field, bool isName)
            {
                field.TextSubmitted += _ => field.ReleaseFocus();
                field.FocusExited += () =>
                {
                    if (_main._room != this || _peer.Started || _choosingFamily) return;
                    var value = field.Text.Trim();
                    Edit(s => isName ? s with { Name = value } : s with { House = value.Length > 0 ? value : null });
                };
            }
            Editor(nickname, true);
            Editor(house, false);
            _refreshMine = (s, f) =>
            {
                Identity(s, f);
                var shown = _pending ?? s;
                if (!nickname.HasFocus()) nickname.Text = shown.Name;
                if (!house.HasFocus()) house.Text = shown.House ?? "";
                house.PlaceholderText = $"{shown.Name}’s house";
                if (ready != null)
                {
                    ready.Disabled = _pending != null;
                    ready.Text = s.Ready ? "✓ Ready" : "Ready";
                }
                Ui.Clear(swatches);
                foreach (var colour in Wire.HouseColours)
                {
                    bool taken = _peer.Seats.Any(other => other.Seat != s.Seat && other.Colour == colour);
                    var paint = taken ? new Color("d0cfca") : HouseColours.Paint(colour);
                    var button = Ui.Button(taken ? "╱" : colour == shown.Colour ? "✓" : "",
                        () => { if (CommitName()) Edit(current => current with { Colour = colour }); }, colour + (taken ? " · taken" : ""), taken);
                    button.CustomMinimumSize = new Vector2(32, 32);
                    var circle = UiTheme.Box(paint, Palette.InkSoft, 1, 16, 0, 0);
                    foreach (string state in new[] { "normal", "hover", "pressed", "disabled" })
                        button.AddThemeStyleboxOverride(state, circle);
                    foreach (string key in new[] { "font_color", "font_hover_color", "font_pressed_color" })
                        button.AddThemeColorOverride(key, colour == "gamboge" ? Palette.Ink : Palette.PaperLight);
                    button.AccessibilityName = colour;
                    button.FocusMode = FocusModeEnum.All;
                    swatches.AddChild(button);
                }
            };
            return box;
        }

        private void Edit(Func<LobbySeat, LobbySeat> change)
        {
            if (_peer.Started) return;
            var current = _pending ?? _peer.Seats.First(s => s.Seat == _peer.MySeat);
            var next = change(current);
            if (next == current) return;
            if (_host != null)
            {
                if (_host.EditMySeat(next) is { } error) { _editRefused = true; Refresh(); Toast(error); }
                return;
            }
            // The wire sends a whole seat. Preserve the latest edit if a second field
            // loses focus before the first host acknowledgement arrives.
            _pending = next;
            _guest!.EditSeat(next.Name, next.House ?? "", next.Colour, next.Start ?? "");
            Refresh();
        }

        private void Family()
        {
            if (!CommitName()) return;
            _choosingFamily = true;
            var mine = _pending ?? _peer.Seats.First(s => s.Seat == _peer.MySeat);
            var draft = Resolve(mine.Start).Spec;
            var col = _main.HouseSheet("Multiplayer · " + mine.FirmId, "Your family");
            col.AddChild(_main.FamilyPicker(_data, draft, spec => draft = spec));
            void Apply(string? choice)
            {
                Edit(s => s with { Start = choice });
                Show();
            }
            SheetNav(col, MockButton("←  Cancel", Show), Ui.Button("Use match default", () => Apply(null)),
                MockButton("Choose family", () => Apply(draft.ToString()), primary: true));
        }

        private VBoxContainer _position = null!;

        private void MatchOptions()
        {
            Ui.Clear(_options);
            _options.AddChild(Kit.Label("MATCH OPTIONS", Kit.Caps, 16, Palette.Ink));
            var scenario = _data.Scenario;
            void Option(string title, string[] names, int current, Func<LockstepHost, int, string?> apply)
            {
                if (_host == null)
                {
                    _options.AddChild(Kit.Label(title.ToUpperInvariant(), Kit.Caps, 15, Palette.InkSoft));
                    _options.AddChild(Kit.Label(names[current], Kit.Serif, 21, Palette.Ink, true));
                }
                else _options.AddChild(FamilyChoice(title, names, current, index =>
                {
                    if (apply(_host, index) is { } error) Toast(error);
                }));
            }
            var defaults = scenario.StartOptions;
            Option("Default family", defaults.Select(o => o.Name).ToArray(), Array.FindIndex(defaults, o => o.Id == Resolve(null).Spec.Preset),
                (h, i) => h.SetMatchOptions(start: defaults[i].Id));
            Option("Great Debates", new[] { "On", "Off" }, _peer.InteractiveDebates ? 0 : 1, (h, i) => h.SetMatchOptions(debates: i == 0));
            var rivals = Enumerable.Range(0, scenario.AiFirms.Length + 1).Select(i => i.ToString()).Prepend($"Default ({scenario.DefaultAiHouses})").ToArray();
            Option("Rival houses", rivals, (_peer.AiHouses ?? -1) + 1, (h, i) => i == 0 ? h.SetMatchOptions(defaultAiHouses: true) : h.SetMatchOptions(aiHouses: i - 1));
            var skill = scenario.AiDifficulties;
            Option("Rival skill", skill.Select(d => d.Name).ToArray(), scenario.AiDifficultyIndex(_peer.AiDifficulty ?? scenario.DefaultAiDifficulty),
                (h, i) => h.SetMatchOptions(aiDifficulty: skill[i].Id));
            _options.AddChild(Kit.Label("Changing match options clears every guest’s Ready mark.", Kit.Serif, 18, Palette.InkSoft, true));
            _options.AddChild(Ui.Rule());
            _position = Ui.Column(10);
            _options.AddChild(_position);
        }

        private void UpdatePosition()
        {
            Ui.Clear(_position);
            if (_peer.Seats.FirstOrDefault(s => s.Seat == _peer.MySeat) is not { } mine) return;
            _position.AddChild(Kit.Label("IN PLAY", Kit.Caps, 15, Palette.InkSoft));
            var firm = Kit.Label(mine.FirmId, Kit.Serif, 21, Palette.Ink, true);
            _position.AddChild(Ui.Row(new ColorRect { Color = HouseColours.Paint(mine.Colour ?? Wire.HouseColours[0]), CustomMinimumSize = new Vector2(14, 0) },
                firm, Kit.Label(Ui.Money(Resolve(mine.Start).Cash), Kit.Sans, 21, Palette.Ink)));
            _position.AddChild(Kit.Label("This colour marks your house on the map, in accounts and in Parliament.", Kit.Serif, 18, Palette.InkSoft, true));
        }
    }
}
