using System;
using System.Linq;
using Godot;

namespace IRGuild.Client;

/// <summary>Title screen, new-game wizard and Prospectus (docs/art/ui-menu-spec.md).</summary>
public partial class Main
{
    public const string GameTitle = "A Nation of Shopkeepers";
    private bool _inMenu;
    private string _startChoice = "merchant";

    private static Texture2D? Tex(string path) => ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;

    /// <summary>Full-screen page over the vignette backdrop; content sits on a paper sheet.</summary>
    private void ShowMenuPage(Control content, float width, bool left = false)
    {
        CloseOverlay();
        _inMenu = true;
        var root = new Control { MouseFilter = MouseFilterEnum.Stop };
        root.SetAnchorsPreset(LayoutPreset.FullRect);
        root.AddChild(new ColorRect { Color = Palette.Paper, AnchorRight = 1, AnchorBottom = 1 });
        var bg = Tex("res://assets/menu/png/2x/title_vignette.png");
        if (bg != null)
        {
            var tr = new TextureRect { Texture = bg, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered };
            tr.SetAnchorsPreset(LayoutPreset.FullRect);
            root.AddChild(tr);
        }
        var panel = new PanelContainer { CustomMinimumSize = new Vector2(width, 0) };
        var sb = new StyleBoxFlat { BgColor = new Color(Palette.PaperLight, 0.96f), BorderColor = Palette.PaperEdge, ShadowColor = new Color(0, 0, 0, 0.25f), ShadowSize = 8 };
        sb.SetBorderWidthAll(1);
        panel.AddThemeStyleboxOverride("panel", sb);
        panel.AddChild(Ui.Pad(content, 28));
        if (left)
        {
            var box = new MarginContainer();
            box.SetAnchorsPreset(LayoutPreset.FullRect);
            box.AddThemeConstantOverride("margin_left", 80);
            box.AddThemeConstantOverride("margin_top", 60);
            box.AddThemeConstantOverride("margin_bottom", 60);
            var v = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.End };
            panel.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
            v.AddChild(panel);
            box.AddChild(v);
            root.AddChild(box);
        }
        else
        {
            var center = new CenterContainer();
            center.SetAnchorsPreset(LayoutPreset.FullRect);
            center.AddChild(panel);
            root.AddChild(center);
        }
        AddChild(root);
        _overlay = root;
    }

    private Button MenuItem(string text, Action onPress, string hint, bool disabled = false)
    {
        var b = Ui.Button(text, onPress, hint, disabled);
        b.AddThemeFontSizeOverride("font_size", Ui.Scale(20));
        b.Alignment = HorizontalAlignment.Left;
        b.Flat = true;
        return b;
    }

    /// <summary>Title and main menu (the game launches here unless --start is given).</summary>
    private void ShowStartScreen()
    {
        GetWindow().Title = GameTitle;
        var col = Ui.Column(2);
        var logo = Tex("res://assets/brand/png/logo_full@2x.png");
        if (logo == null)
        {
            col.AddChild(Ui.Label(GameTitle, 30));
            col.AddChild(Ui.Label("Industry and Dynasty, 1770–1914", 14, UiTheme.InkSoft));
            col.AddChild(Ui.Spacer(0, 8));
        }
        var saves = SaveGame.List();
        var sp = saves.Where(x => !x.meta.IsMultiplayer).ToList(); // Continue = the latest single-player game
        if (sp.Count > 0)
        {
            var (latest, meta, _) = sp[0];
            col.AddChild(MenuItem("Continue", () => LoadSaved(latest), $"{meta.House}, {Ui.MonthName(meta.Month)} {meta.Year}"));
        }
        col.AddChild(MenuItem("New game", ShowNewGameHouse, "Begin a new house in 1770"));
        col.AddChild(MenuItem("Multiplayer", ShowMultiplayer, "Host a game for up to four houses, or join a friend's"));
        col.AddChild(MenuItem("Overview of the game", () => ShowProspectus(0, false), "Six short pages on how the game works"));
        col.AddChild(MenuItem("Compendium", () => Compendium.Open(this), "The reference book: arts and methods, goods, towns, glossary (F1)"));
        col.AddChild(MenuItem("Load game", ShowLoadScreen, saves.Count == 0 ? "No saved games yet" : $"{saves.Count} saved game(s)", saves.Count == 0));
        col.AddChild(MenuItem("Settings", () => ShowSettings(false), "Interface size, full screen, autosave"));
        col.AddChild(MenuItem("Quit", () => GetTree().Quit(), "Close the game"));
        col.AddChild(Ui.Spacer(0, 8));
        col.AddChild(Ui.Label("Prototype. Numbers are placeholders, not yet calibrated to history.", 11, UiTheme.InkSoft, true));
        ShowMenuPage(col, 340, left: true);
        // _mock_menu_title: the cartouche stands on its own, top centre, over the vignette.
        if (logo != null && _overlay != null)
        {
            var tr = new TextureRect { Texture = logo, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = MouseFilterEnum.Ignore };
            tr.SetAnchorsPreset(LayoutPreset.CenterTop);
            tr.OffsetLeft = -330; tr.OffsetRight = 330; tr.OffsetTop = 24; tr.OffsetBottom = 300;
            _overlay.AddChild(tr);
        }
    }

    /// <summary>New game, page 1 of 2: choose your house.</summary>
    private void ShowNewGameHouse()
    {
        var data = IRGuild.Sim.Data.GameData.LoadEmbedded();
        var col = Ui.Column(14);
        col.AddChild(Ui.Label("New game · 1 of 2", 13, UiTheme.InkSoft));
        col.AddChild(Ui.Label("Your house", 30));
        col.AddChild(Ui.Label("1770: the age of water. You play a family, not just a firm: cash, works and reputation pass down the line.", 15, UiTheme.InkSoft, true));
        var cards = Ui.Row();
        cards.AddThemeConstantOverride("separation", 20);
        foreach (var opt in data.Scenario.StartOptions)
        {
            var card = new PanelContainer { CustomMinimumSize = new Vector2(400, 0) };
            var c = Ui.Column(8);
            var art = Tex($"res://assets/menu/png/2x/start_{opt.Id}.png");
            if (art != null) c.AddChild(new TextureRect { Texture = art, CustomMinimumSize = new Vector2(380, 200), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered, ClipContents = true });
            c.AddChild(Ui.Label(opt.Name, 22));
            c.AddChild(Ui.Label(opt.Description, 14, UiTheme.InkSoft, true));
            var figs = Ui.Row(
                Fig("Cash", Ui.Money(opt.Cash)),
                Fig("Starting works", opt.Buildings.Length.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                Fig("Home town", data.Cities[opt.HomeCity].Name));
            figs.AddThemeConstantOverride("separation", 26);
            c.AddChild(figs);
            string id = opt.Id;
            c.AddChild(Ui.Button("Choose " + opt.Name.ToLowerInvariant() + "  ›", () => { _startChoice = id; ShowNewGameBegin(); }));
            card.AddChild(Ui.Pad(c, 12));
            cards.AddChild(card);
        }
        col.AddChild(cards);
        col.AddChild(Ui.Row(Ui.Button("‹ Back", ShowStartScreen, "Esc")));
        ShowMenuPage(col, 880);
    }

    private static Control Fig(string label, string value)
    {
        var c = Ui.Column(0);
        c.AddChild(Ui.Label(label.ToUpperInvariant(), 11, UiTheme.InkSoft));
        c.AddChild(Ui.Label(value, 17));
        return c;
    }

    /// <summary>New game, page 2 of 2: overview or straight in.</summary>
    private void ShowNewGameBegin()
    {
        var col = Ui.Column(14);
        col.AddChild(Ui.Label("New game · 2 of 2", 13, UiTheme.InkSoft));
        col.AddChild(Ui.Label("Before you begin", 30));
        var cards = Ui.Row();
        cards.AddThemeConstantOverride("separation", 20);
        Control Card(string title, string text, string button, Action go, bool disabled = false)
        {
            var card = new PanelContainer { CustomMinimumSize = new Vector2(300, 0) };
            var c = Ui.Column(10);
            c.AddChild(Ui.Label(title, 21));
            c.AddChild(Ui.Label(text, 14, UiTheme.InkSoft, true));
            c.AddChild(Ui.Button(button, go, null, disabled));
            card.AddChild(Ui.Pad(c, 14));
            return card;
        }
        cards.AddChild(Card("Read the overview", "Recommended for a first game: six short pages on making, moving, prices and time. Then the game starts, paused.", "Read the overview  ›", () => ShowProspectus(0, true)));
        cards.AddChild(Card("Straight in", "Start paused on 1 January 1770. The 'How to play' tab is always there.", "Begin  ›", BeginNewGame));
        cards.AddChild(Card("Guided first year", "Letters from a senior clerk, one task at a time: open your town, build a works, ship goods, read the books. Dismiss them whenever you like.", "Begin guided  ›", () => { _tutorialPending = true; BeginNewGame(); }));
        col.AddChild(AiHousesPicker(ShowNewGameBegin));
        col.AddChild(cards);
        col.AddChild(Ui.Row(Ui.Button("‹ Back", ShowNewGameHouse)));
        ShowMenuPage(col, 980);
    }

    private void BeginNewGame()
    {
        _inMenu = false;
        CloseOverlay();
        StartGame(new GameSession(_startChoice, (ulong)(Time.GetUnixTimeFromSystem() * 1000) % 1_000_000, AiHousesChoice, AiDifficultyChoice));
    }

    /// <summary>Rival AI houses for the next game (single player or the host's lobby); -1 until chosen = the scenario default.</summary>
    private int _aiHouses = -1;

    private int AiHousesChoice
    {
        get
        {
            var scen = IRGuild.Sim.Data.GameData.LoadEmbedded().Scenario;
            return _aiHouses < 0 ? scen.DefaultAiHouses : Math.Clamp(_aiHouses, 0, scen.AiFirms.Length);
        }
    }

    /// <summary>Rival skill for the next game; null until chosen = the scenario default.</summary>
    private string? _aiDifficulty;

    private string AiDifficultyChoice
    {
        get
        {
            var scen = IRGuild.Sim.Data.GameData.LoadEmbedded().Scenario;
            return _aiDifficulty is { } d && scen.AiDifficultyIndex(d) >= 0 ? d : scen.DefaultAiDifficulty;
        }
    }

    /// <summary>"Rival houses  − 4 +" and the names of the houses that will be seated (the first N of the scenario's list).</summary>
    private Control AiHousesPicker(Action redraw, bool editable = true)
    {
        var scen = IRGuild.Sim.Data.GameData.LoadEmbedded().Scenario;
        int n = AiHousesChoice, max = scen.AiFirms.Length;
        var col = Ui.Column(4);
        var row = Ui.Row(Ui.Label("Rival houses", 17));
        row.AddThemeConstantOverride("separation", 12);
        if (editable)
        {
            row.AddChild(Ui.Button("−", () => { _aiHouses = Math.Max(0, n - 1); redraw(); }, "Fewer AI rivals", n <= 0));
            row.AddChild(Ui.Label(n.ToString(System.Globalization.CultureInfo.InvariantCulture), 20));
            row.AddChild(Ui.Button("+", () => { _aiHouses = Math.Min(max, n + 1); redraw(); }, "More AI rivals", n >= max));
        }
        else row.AddChild(Ui.Label(n.ToString(System.Globalization.CultureInfo.InvariantCulture), 20));
        col.AddChild(row);
        string names = n == 0 ? "None: the towns' own trade and industry only."
            : string.Join(" · ", scen.AiFirms.Take(n).Select(a => a.Name));
        col.AddChild(Ui.Label(names, 13, UiTheme.InkSoft, true));
        // Rival skill: how often they review, how well they choose, how boldly they trade. Never cheaper costs or more information.
        var skill = Ui.Row(Ui.Label("Rival skill", 17));
        skill.AddThemeConstantOverride("separation", 12);
        string cur = AiDifficultyChoice;
        foreach (var d in scen.AiDifficulties)
        {
            string id = d.Id;
            if (editable) skill.AddChild(Ui.Button(d.Name, () => { _aiDifficulty = id; redraw(); }, d.Description, id == cur));
            else if (id == cur) skill.AddChild(Ui.Label(d.Name, 17));
        }
        col.AddChild(skill);
        var curDesc = scen.AiDifficulties[Math.Max(0, scen.AiDifficultyIndex(cur))].Description;
        if (curDesc.Length > 0) col.AddChild(Ui.Label(curDesc, 13, UiTheme.InkSoft, true));
        return col;
    }

    private static readonly (string art, string title, string text)[] Prospectus =
    {
        ("prospectus_house", "Your house", "You play a family, not just a firm. Choose a merchant-manufacturer with ready money or a landed squire with land and little cash. Grow the house's fortune across generations, and don't go bankrupt."),
        ("prospectus_making", "Making things", "Works turn inputs into outputs: a spinning mill turns raw cotton into yarn, a weaving shed turns yarn into cloth. Each works pays wages whether or not it runs, so keep it supplied. Click a plot in a town to build."),
        ("prospectus_moving", "Moving things", "Goods travel by turnpike road (dear, slow), river and canal (cheap), coast and ocean, and later railway. Trade routes ship every month between your warehouses. Overseas voyages take weeks and some cargoes are lost; you can insure them."),
        ("prospectus_prices", "Prices", "Every town posts a price for each good, set by its stock. Flood a market and it collapses; starve one and it soars. Buy where goods are cheap, sell where they are dear, and watch your own price impact."),
        ("prospectus_knowing", "Knowing first", "Prices drift with harvests, inventions and wars. The Markets tab compares towns; the event log reports new canals, railways, wars and blockades. Those who see a shift first profit from it."),
        ("prospectus_time", "Time", "Each tick is a day; works produce weekly and prices settle monthly. The game starts paused: press Space or the speed buttons. You can overdraw against your works at 5%, but six months beyond your credit line means ruin."),
    };

    private void ShowProspectus(int page, bool thenStart)
    {
        var (art, title, text) = Prospectus[page];
        var col = Ui.Column(12);
        col.AddChild(Ui.Label($"Prospectus · {page + 1} of {Prospectus.Length}", 13, UiTheme.InkSoft));
        var t = Tex($"res://assets/menu/png/2x/{art}.png");
        if (t != null) col.AddChild(new TextureRect { Texture = t, CustomMinimumSize = new Vector2(560, 300), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered });
        col.AddChild(Ui.Label(title, 28));
        col.AddChild(Ui.Label(text, 16, null, true));
        col.AddChild(Ui.Label(string.Join("  ", Enumerable.Range(0, Prospectus.Length).Select(i => i == page ? "●" : "○")), 14, UiTheme.InkSoft));
        var back = Ui.Button("‹ Back", () => { if (page > 0) ShowProspectus(page - 1, thenStart); else if (thenStart) ShowNewGameBegin(); else ShowStartScreen(); });
        bool last = page == Prospectus.Length - 1;
        var next = Ui.Button(last ? (thenStart ? "Begin the game  ›" : "Done") : "Next  ›", () =>
        {
            if (!last) ShowProspectus(page + 1, thenStart);
            else if (thenStart) BeginNewGame();
            else ShowStartScreen();
        });
        col.AddChild(Ui.Row(back, next));
        ShowMenuPage(col, 640);
    }

    /// <summary>Esc in game: pause and offer the menu (spec §1).</summary>
    private void ShowPauseSheet()
    {
        if (_game is { Net: null }) SetSpeed(0);
        var col = Ui.Column(6);
        col.AddChild(Ui.Label("Paused", 26));
        col.AddChild(MenuItem("Resume", CloseOverlay, "Back to the game (Esc)"));
        col.AddChild(MenuItem("Overview of the game", () => ShowInGameProspectus(0), "The six-page Prospectus"));
        col.AddChild(MenuItem("Compendium", () => { CloseOverlay(); Compendium.Open(this); }, "The reference book (F1)"));
        bool canSave = _game is { Net: null } || _game?.Net is { IsHost: true };
        col.AddChild(MenuItem("Save game", SaveNow, !canSave ? "Only the host can save a multiplayer game"
            : _game?.Net != null ? "Save the match; load it from Load game to host it again, and friends rejoin their houses by name"
            : "Save to a new file; the game also saves itself each January", !canSave));
        col.AddChild(MenuItem("Settings", () => ShowSettings(true), "Interface size, full screen, autosave"));
        if (_saveNotice != null) col.AddChild(Ui.Label(_saveNotice, 13, UiTheme.Good, true));
        _saveNotice = null;
        col.AddChild(MenuItem("Main menu", () => { CloseOverlay(); foreach (var c in GetChildren().Skip(1)) c.QueueFree(); _game = null; ShowStartScreen(); }, "Leave this game (unsaved progress since January's autosave is lost)"));
        col.AddChild(MenuItem("Quit", () => GetTree().Quit(), "Close the game (unsaved progress since January's autosave is lost)"));
        ShowOverlay(col, 380);
    }

    private void ShowInGameProspectus(int page)
    {
        var (art, title, text) = Prospectus[page];
        var col = Ui.Column(12);
        col.AddChild(Ui.Label($"Prospectus · {page + 1} of {Prospectus.Length}", 13, UiTheme.InkSoft));
        var t = Tex($"res://assets/menu/png/2x/{art}.png");
        if (t != null) col.AddChild(new TextureRect { Texture = t, CustomMinimumSize = new Vector2(560, 300), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered });
        col.AddChild(Ui.Label(title, 28));
        col.AddChild(Ui.Label(text, 16, null, true));
        bool last = page == Prospectus.Length - 1;
        col.AddChild(Ui.Row(
            Ui.Button("‹ Back", () => { if (page > 0) ShowInGameProspectus(page - 1); else ShowPauseSheet(); }),
            Ui.Button(last ? "Done" : "Next  ›", () => { if (!last) ShowInGameProspectus(page + 1); else CloseOverlay(); })));
        ShowOverlay(col, 640);
    }

    // ───────────── Saved games.

    private string? _saveNotice;
    private int _autosaveYear;

    private void SaveNow()
    {
        if (_game is not { } g || g.IsGuest) return;
        try { _saveNotice = "Saved as \"" + SaveGame.Save(g) + "\"."; }
        catch (Exception e) when (e is System.IO.IOException or UnauthorizedAccessException) { _saveNotice = "Could not save: " + e.Message; }
        ShowPauseSheet();
    }

    /// <summary>Called from Refresh: one autosave each January in single-player.</summary>
    private void MaybeAutosave(GameSession g)
    {
        if (!_autosaveOn || g.IsGuest || g.GameOver || g.Snap.Month != 0 || g.Snap.Tick == 0 || g.Snap.Year <= _autosaveYear) return;
        _autosaveYear = g.Snap.Year;
        try { SaveGame.Save(g, g.Net != null ? SaveGame.AutosaveName + "-mp" : SaveGame.AutosaveName); }
        catch (Exception e) when (e is System.IO.IOException or UnauthorizedAccessException) { GD.PushWarning("Autosave failed: " + e.Message); }
    }

    private void ShowLoadScreen()
    {
        var col = Ui.Column(6);
        col.AddChild(Ui.Label("Load game", 26));
        var saves = SaveGame.List();
        if (saves.Count == 0) col.AddChild(Ui.Label("No saved games yet.", 14, UiTheme.InkSoft));
        var list = Ui.Column(4);
        foreach (var (name, meta, _) in saves.Take(30))
        {
            string n = name;
            var row = Ui.Row();
            var info = Ui.Column(0);
            info.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            info.AddChild(Ui.Label((name.StartsWith(SaveGame.AutosaveName) ? "Autosave: " : "") + $"{meta.House}, {Ui.MonthName(meta.Month)} {meta.Year}", 16));
            info.AddChild(Ui.Label($"Net worth {Ui.Money(meta.NetWorth)} · saved {meta.SavedAt}" + (meta.Build != IRGuild.Net.Wire.Build ? $" · build {meta.Build}" : ""), 12, UiTheme.InkSoft));
            if (meta.IsMultiplayer)
                info.AddChild(Ui.Label("Multiplayer: " + string.Join(", ", meta.Seats!.Select(s => s.Name)), 12, UiTheme.InkSoft, true));
            row.AddChild(info);
            if (meta.IsMultiplayer)
            {
                bool online = RelayUrl().Length > 0;
                row.AddChild(Ui.Button("Host online", () => ResumeMultiplayer(n, true), "Get a room code; friends join it and take back their houses by name", !online));
                row.AddChild(Ui.Button("Host by IP", () => ResumeMultiplayer(n, false), "Friends connect to this computer's address"));
            }
            else row.AddChild(Ui.Button("Load", () => LoadSaved(n)));
            row.AddChild(Ui.Button("Delete", () => { SaveGame.Delete(n); ShowLoadScreen(); }, "Removes this file"));
            list.AddChild(row);
        }
        var sc = Ui.Scroll(list);
        sc.CustomMinimumSize = new Vector2(0, 360);
        col.AddChild(sc);
        col.AddChild(Ui.Row(Ui.Button("‹ Back", ShowStartScreen, "Esc")));
        ShowMenuPage(col, 620);
    }

    /// <summary>Host a saved multiplayer match again: replay its journal, open a lobby (paused), friends rejoin by name.</summary>
    private void ResumeMultiplayer(string name, bool online)
    {
        var f = SaveGame.Read(name);
        if (f is not { IsMultiplayer: true }) { ShowLoadScreen(); return; }
        LockstepHostResume(f, online);
    }

    private void LoadSaved(string name)
    {
        var f = SaveGame.Read(name);
        if (f == null) { ShowLoadScreen(); return; }
        var session = new GameSession(f.Start, f.Seed, f.AiHouses, f.AiDifficulty);
        bool same = session.Replay(f.Commands, f.Tick, f.Hash);
        StartGame(session);
        _councilYear = session.Snap.Year;
        _autosaveYear = session.Snap.Year;
        if (!same)
        {
            var col = Ui.Column(8);
            col.AddChild(Ui.Label("This game was saved by another build", 22));
            col.AddChild(Ui.Label($"It was saved by build {f.Build}. The rules have changed since, so replaying your orders gave a slightly different position from the one you saved. You can play on from here.", 14, null, true));
            col.AddChild(Ui.Row(Ui.Button("Play on", CloseOverlay)));
            ShowOverlay(col, 520);
        }
    }
}
