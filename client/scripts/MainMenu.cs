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
        col.AddChild(MenuItem("New game", ShowNewGameHouse, "Begin a new house in 1770"));
        col.AddChild(MenuItem("Multiplayer", ShowMultiplayer, "Host a game for up to four houses, or join a friend's"));
        col.AddChild(MenuItem("Overview of the game", () => ShowProspectus(0, false), "Six short pages on how the game works"));
        col.AddChild(MenuItem("Compendium", () => Compendium.Open(this), "The reference book: arts and methods, goods, towns, glossary (F1)"));
        col.AddChild(MenuItem("Load game", () => { }, "In preparation", true));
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
        cards.AddChild(Card("Guided first year", "Letters from a senior clerk, one task at a time.", "In preparation", () => { }, true));
        col.AddChild(cards);
        col.AddChild(Ui.Row(Ui.Button("‹ Back", ShowNewGameHouse)));
        ShowMenuPage(col, 980);
    }

    private void BeginNewGame()
    {
        _inMenu = false;
        CloseOverlay();
        StartGame(_startChoice, (ulong)(Time.GetUnixTimeFromSystem() * 1000) % 1_000_000);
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
        col.AddChild(MenuItem("Save game", () => { }, "In preparation", true));
        col.AddChild(MenuItem("Main menu", () => { CloseOverlay(); foreach (var c in GetChildren().Skip(1)) c.QueueFree(); _game = null; ShowStartScreen(); }, "Leave this game (it is not saved)"));
        col.AddChild(MenuItem("Quit", () => GetTree().Quit(), "Close the game (it is not saved)"));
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
}
