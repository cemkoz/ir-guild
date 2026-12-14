using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using IRGuild.Sim;
using IRGuild.Sim.Commands;

namespace IRGuild.Client;

/// <summary>
/// Root of the client: start screen, top bar, map, side panels, event log, time control.
/// Command-line user args (after "--"): --start merchant|gentry  --seed N  --advance MONTHS  --screenshot FILE.png
/// --tab city|firm|markets|rivals|guide  --city ID  (used for headless screenshot checks).
/// </summary>
public partial class Main : Control
{
    private static readonly float[] Speeds = { 0f, 2f, 7f, 28f }; // days per second (a month is 28 days)
    private static readonly long[] TradeSizes = { 1, 10, 100, 1000, 10000 };

    private GameSession? _game;
    private int _speed;
    private double _acc;
    private string _city = "manchester";
    private long _tradeSize = 100;
    private string _chartGood = "cotton_cloth";

    private MapView _map = null!;
    private CityView _cityView = null!;
    private TabContainer _tabs = null!;
    private VBoxContainer _cityBody = null!, _firmBody = null!, _marketsBody = null!, _rivalsBody = null!, _familyBody = null!;
    private int _councilYear;
    private ParliamentPanel _parliament = null!;
    private DebateOverlay _debate = null!;
    private RichTextLabel _log = null!;
    private PanelContainer _card = null!, _dispatches = null!;
    private VBoxContainer _buildCard = null!;
    private Label _strip = null!, _stripCash = null!;
    private Sparkline _spark = null!;
    private Button _dispatchBtn = null!;
    private const int TopBarHeight = 60, StripHeight = 46, CardWidth = 680, CardMargin = 12;
    private string _latestEvent = "";
    private Label _netStatus = null!;
    private Control _treasuryBox = null!;
    private Label _date = null!, _cash = null!, _profit = null!, _house = null!;
    private readonly List<Button> _speedButtons = new();
    private Control? _overlay;
    private RouteDialog _routeDialog = null!;

    // Headless screenshot support.
    private readonly Dictionary<string, string> _args = new();
    private int _frames;

    public override void _Ready()
    {
        Theme = UiTheme.Build();
        InitRichText();   // rich links and nested tooltips (RichText/)
        LoadSettings();
        StartMusic();
        GetWindow().SizeChanged += ApplyUiScale;
        ApplyUiScale();
        var bg = new ColorRect { Color = UiTheme.Background };
        bg.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(bg);
        Engine.MaxFps = 60; // no need to redraw faster; leaves CPU/GPU for voice chat and the like
        ParseArgs();
        LoadBuildLabel();
        if (_args.ContainsKey("host") || _args.ContainsKey("join")) { QuickNet(); return; }
        if (_args.TryGetValue("load", out var load))
        {
            if (SaveGame.Read(load) is { IsMultiplayer: true }) ResumeMultiplayer(load, false); else LoadSaved(load);
            if (_game != null) GD.Print($"loaded {load} tick={_game.Sim.Tick} hash={_game.Sim.StateHash()}");
            if (_args.TryGetValue("ledger", out var lg0)) ShowLedger(lg0);
        }
        else if (_args.TryGetValue("start", out var start))
        {
            ulong seed = _args.TryGetValue("seed", out var s) ? ulong.Parse(s, CultureInfo.InvariantCulture) : 42;
            _startChoice = start;
            _tutorialPending = _args.ContainsKey("guided");
            StartGame(start, seed);
            if (_args.ContainsKey("demo"))
            {
                // A small scripted opening for screenshot checks.
                var g = _game!;
                g.Do(new BuildCommand(g.Tick, g.Me, "manchester", "weaving_shed"));
                g.Do(new SetBuildingAutomationCommand(g.Tick, g.Me, g.Snap.Buildings.Last(b => b.Firm == g.Me).Id, true, false));
                g.Do(new CreateRouteCommand(g.Tick, g.Me, "manchester", "london", "cotton_cloth", 7000, false, true));
                g.Do(new CreateRouteCommand(g.Tick, g.Me, "sheffield", "liverpool", "cutlery", 100, true, true));
            }
            if (_args.TryGetValue("build", out var bld) && bld.Split(':') is [var bCity, var bType]) // --build newcastle:blast_furnace
                _game!.Do(new BuildCommand(_game.Tick, _game.Me, bCity, bType));
            if (_args.TryGetValue("advance", out var adv))
            {
                // No UI refresh per month: hundreds of rebuilds with no frame between them exhaust Godot's message queue.
                _batch = true;
                for (int i = 0; i < int.Parse(adv, CultureInfo.InvariantCulture); i++) _game!.AdvanceMonth();
                _batch = false;
                Refresh();
            }
            if (_args.TryGetValue("city", out var city)) SelectCity(city);
            if (_args.TryGetValue("view", out var view) && view == "town") EnterCity(_city);
            // open before plot, so a plot's build folio (--open build:estate_farm) is open when its card is built
            if (_args.TryGetValue("open", out var open) && open.Split(':') is [var list, var row]) Folio.Open(list, row); // e.g. members:3, build:spinning_mill
            if (_args.TryGetValue("plot", out var plot))
            {
                // --plot mine: the plot of your first works in this town (crash repro and screenshots)
                if (plot == "mine") plot = _game!.Snap.Buildings.FirstOrDefault(b => b.City == _city && b.Firm == _game.Me)?.Plot ?? plot;
                OnPlotClicked(plot, _game!.Snap.Buildings.FirstOrDefault(b => b.City == _city && b.Plot == plot));
            }
            if (_args.TryGetValue("tab", out var tab)) _tabs.CurrentTab = new[] { "city", "firm", "markets", "rivals", "parliament", "family", "guide" }.ToList().IndexOf(tab);
            if (_args.ContainsKey("open")) Refresh();
            // --works N (0-based) or --works idle: open that row of Your works on the Firm tab (screenshots)
            if (_args.TryGetValue("works", out var wk))
            {
                var mineW = _game!.Snap.Buildings.Where(b => b.Firm == _game.Me).ToList();
                var pick = wk == "idle" ? mineW.FirstOrDefault(b => b.Status != "Working") ?? mineW.FirstOrDefault()
                    : int.TryParse(wk, out int wi) && wi < mineW.Count ? mineW[wi] : null;
                if (pick != null) { _worksPanelOpen = pick.Id; Refresh(); }
            }
            if (_args.TryGetValue("compendium", out var cp)) Compendium.Open(this, cp);
            if (_args.ContainsKey("press")) OpenPress();
            if (_args.TryGetValue("pricebook", out var pb)) ShowPriceBook(pb);
            if (_args.TryGetValue("pin", out var pinGood)) _pinnedGood = pinGood;
            if (_args.ContainsKey("dock")) ToggleDock();
            if (_args.TryGetValue("save", out var sv)) GD.Print($"saved {SaveGame.Save(_game!, sv)} tick={_game!.Sim.Tick} hash={_game.Sim.StateHash()}");
            if (_args.ContainsKey("parliament")) OpenParliament();
            if (_args.TryGetValue("ledger", out var lg)) ShowLedger(lg.Split(':')[0], lg.Contains(':') ? lg.Split(':')[1] : null);
            if (_args.TryGetValue("route", out var rt) && rt.Split(':') is var rp && rp.Length >= 1)   // headless check: --route from[:to[:good]]
                OpenRoutePlanner(rp[0], rp.Length > 1 && rp[1] != "" ? rp[1] : null, rp.Length > 2 ? rp[2] : null);
            if (_args.TryGetValue("demo-orders", out var dOrd)) { DemoOrders(dOrd); _game!.AdvanceDays(16); }
            if (_args.TryGetValue("demo-offer", out var dOff)) DemoOffer(dOff);
            if (_args.TryGetValue("warehouse", out var wh)) OpenWarehouse(wh);
            if (_args.TryGetValue("selling", out var sd)) OpenSellingDesk(sd == "" || sd == "all" ? null : sd);   // --selling good|all   // headless check: --warehouse city
            if (_args.TryGetValue("logistics", out var lgm)) { _logisticsLast = lgm == "last"; OpenLogisticsMap(); }   // --logistics [last]
            if (_args.TryGetValue("order", out var ord) && ord.Split(':') is var op)   // --order city[:keep|send|offer|buy|<id>]
                OpenOrderBuilder(op[0], op.Length > 1 && long.TryParse(op[1], out var oid) ? oid : null, op.Length > 1 && !long.TryParse(op[1], out _) ? op[1] : null);
            if (_args.TryGetValue("towntab", out var tt)) { _townTab = tt; Refresh(); }
            // --estate mine|<familyId>: the house screen; --seats: Family tab on the country seats list
            if (_args.TryGetValue("estate", out var es)) ShowEstate(es == "mine" ? _game!.Snap.Families?.FirstOrDefault(f => f.Firm == _game.Me)?.Id ?? "" : es);
            // --found city:type opens the Found… sheet (Civic.cs); --civic service opens that gauge on Growth
            if (_args.TryGetValue("civic", out var cv)) { _civicService = cv; Refresh(); }
            if (_args.TryGetValue("found", out var fo) && fo.Split(':') is { Length: 2 } fp
                && _game!.Snap.Cities.FirstOrDefault(x => x.Id == fp[0])?.Growth?.Civic?.Found.FirstOrDefault(o => o.Type == fp[1]) is { } fopt) ShowFoundSheet(fp[0], fopt);
            if (_args.ContainsKey("seats")) { _familySeats = true; _tabs.CurrentTab = 5; Refresh(); }
            if (_args.TryGetValue("letter", out var lt)) { while (_tutStep >= 0 && _tutStep < int.Parse(lt, CultureInfo.InvariantCulture) - 1) NextLetter(); }
        }
        else
        {
            ShowStartScreen();
            if (_args.TryGetValue("menu", out var page))
            {
                if (page == "house") ShowNewGameHouse();
                else if (page == "begin") ShowNewGameBegin();
                else if (page == "prospectus") ShowProspectus(1, true);
                else if (page == "mp") ShowMultiplayer();
                else if (page == "settings") ShowSettings(false);
                else if (page == "begin-game") { ShowNewGameBegin(); BeginNewGame(); }
            }
        }
    }

    private int _ovStep, _ovWait;

    /// <summary>Headless check (--overflow): visit every card tab and town tab, report any that scroll sideways.</summary>
    private void OverflowCheck()
    {
        var views = new List<(int tab, string town)>();
        foreach (var t in new[] { "market", "industry", "routes", "growth" }) views.Add((0, t));
        for (int i = 1; i < _tabs.GetTabCount(); i++) views.Add((i, ""));
        if (_ovWait++ < 4) return;
        _ovWait = 0;
        if (_ovStep > 0)
        {
            var (pt, ptown) = views[_ovStep - 1];
            foreach (var sc in FindAll<ScrollContainer>(_card))
                if (sc.IsVisibleInTree() && sc.GetHScrollBar().Visible)
                    GD.Print($"OVERFLOW tab={_tabs.GetTabTitle(pt)} {ptown} width={sc.Size.X:0} content={sc.GetChild<Control>(0).GetCombinedMinimumSize().X:0}"
                        + " widest=" + Widest(sc.GetChild<Control>(0)));
        }
        if (_ovStep >= views.Count) { GD.Print("OVERFLOW-CHECK done"); GetTree().Quit(); return; }
        var (tab, town) = views[_ovStep++];
        _tabs.CurrentTab = tab;
        if (town != "") _townTab = town;
        Refresh();
    }

    private static string Widest(Control c)
    {
        var path = new List<string>();
        var cur = c;
        while (true)
        {
            var kids = cur.GetChildren().OfType<Control>().Where(k => k.Visible).ToList();
            if (kids.Count == 0) break;
            var w = kids.OrderByDescending(k => k.GetCombinedMinimumSize().X).First();
            if (cur is HBoxContainer || cur is HFlowContainer || cur is GridContainer)
            {
                path.Add($"{cur.GetType().Name}[{string.Join(",", kids.Select(k => $"{k.GetType().Name}:{k.GetCombinedMinimumSize().X:0}" + (k is Label l ? $"'{l.Text}'" : k is Button b ? $"'{b.Text}'" : "")))}]");
                break;
            }
            cur = w;
        }
        return string.Join(" > ", path);
    }

    private static IEnumerable<T> FindAll<T>(Node n) where T : Node
    {
        foreach (var c in n.GetChildren())
        {
            if (c is T t) yield return t;
            foreach (var d in FindAll<T>(c)) yield return d;
        }
    }

    private void ParseArgs()
    {
        var a = OS.GetCmdlineUserArgs();
        for (int i = 0; i < a.Length; i++)
            if (a[i].StartsWith("--")) _args[a[i][2..]] = i + 1 < a.Length && !a[i + 1].StartsWith("--") ? a[++i] : "true";
    }

    public override void _Process(double delta)
    {
        if (_args.TryGetValue("screenshot", out var shot) && ++_frames == (_args.TryGetValue("frames", out var fr) ? int.Parse(fr, CultureInfo.InvariantCulture) : 8))
        {
            GetViewport().GetTexture().GetImage().SavePng(shot);
            GetTree().Quit();
        }
        if (_args.ContainsKey("overflow") && _game != null) { OverflowCheck(); return; }
        if (PumpLobby()) return;
        if (_game?.Net != null)
        {
            _game.PumpNet();
            CheckDropped();
            if (_game.IsGuest) { if (_speed != _game.Net.Speed) SetSpeed(_game.Net.Speed); return; }
        }
        if (_game is null || _game.GameOver || _speed == 0 || _game.Sim.DebateOpen) return; // a Great Debate pauses the game
        _acc += delta * Speeds[_speed];
        while (_acc >= 1)
        {
            _acc -= 1;
            _game.Advance();
            if (_game.GameOver) { ShowGameOver(); break; }
        }
        _map.TickProgress = (float)_acc;
        _map.QueueRedraw();
    }

    // ───────────────────────── Start screen ─────────────────────────

    private void ShowOverlay(Control content, float width)
    {
        CloseOverlay();
        _inMenu = false;
        var dim = new ColorRect { Color = new Color(0, 0, 0, 0.35f), MouseFilter = MouseFilterEnum.Stop };
        dim.SetAnchorsPreset(LayoutPreset.FullRect);
        var center = new CenterContainer();
        center.SetAnchorsPreset(LayoutPreset.FullRect);
        var panel = new PanelContainer { CustomMinimumSize = new Vector2(width, 0) };
        panel.AddChild(Ui.Pad(content, 22));
        center.AddChild(panel);
        dim.AddChild(center);
        AddChild(dim);
        _overlay = dim;
    }

    /// <summary>The full-screen House of Commons (ParliamentScreen.cs), below the top bar like the Ledger.</summary>
    private void OpenParliament()
    {
        if (_game is null) return;
        CloseOverlay();
        _inMenu = false;
        var house = new ParliamentScreen(_game, CloseOverlay, () => Refresh()) { OffsetTop = TopBarHeight };
        house.SetAnchorsPreset(LayoutPreset.FullRect, true);
        house.OffsetTop = TopBarHeight;
        AddChild(house);
        _overlay = house;
        _debate?.Sync(_game);   // a debate in progress stays on top
    }

    private void CloseOverlay()
    {
        _ledgerOpen = false;
        // The route planner is built once and reused: take it out before its sheet is freed.
        if (_overlay != null && _routeDialog != null && _overlay.IsAncestorOf(_routeDialog)) _routeDialog.GetParent().RemoveChild(_routeDialog);
        _overlay?.QueueFree();
        _overlay = null;
    }

    // ───────────────────────── Game layout ─────────────────────────

    private void StartGame(string start, ulong seed) => StartGame(new GameSession(start, seed));

    private void StartGame(GameSession session)
    {
        foreach (var child in GetChildren().Skip(1)) child.QueueFree(); // keep background
        _overlay = null;
        _speedButtons.Clear();
        _game = session;
        _game.Changed += () => Refresh(fromTick: true);
        _city = _game.Data.Cities[_game.Data.CityIndex(_game.Player.HomeCity)].Id;
        _speed = 0;

        // Frame (v3, _mock_hud / _mock_city_view): the map or town plan fills the window; the top bar, the
        // Price-Current strip and a floating card on the right sit over it.
        var root = new Control();
        root.SetAnchorsPreset(LayoutPreset.FullRect);
        root.MouseFilter = MouseFilterEnum.Ignore;
        AddChild(root);

        var stage = new Control { ClipContents = true, MouseFilter = MouseFilterEnum.Pass };
        stage.SetAnchorsPreset(LayoutPreset.FullRect);
        stage.OffsetTop = TopBarHeight;
        stage.OffsetBottom = -StripHeight;
        root.AddChild(stage);
        _map = new MapView { MouseFilter = MouseFilterEnum.Stop, InsetRight = CardWidth + 2 * CardMargin };
        _map.SetAnchorsPreset(LayoutPreset.FullRect);
        _map.Bind(_game);
        _map.Select(_city);
        _map.SeatClicked += ShowEstate;   // country seats (MapSeats.cs / EstateScreen.cs)
        _map.CityClicked += id => { if (id == _city && _mapClickArmed) EnterCity(id); else SelectCity(id); _mapClickArmed = true; }; // one click: the town card; a second: the plan
        stage.AddChild(_map);
        _cityView = new CityView { Visible = false, InsetRight = CardWidth + 2 * CardMargin };
        _cityView.SetAnchorsPreset(LayoutPreset.FullRect);
        _cityView.Bind(_game);
        _cityView.BackRequested += LeaveCity;
        _cityView.PlotClicked += OnPlotClicked;
        _cityView.CivicClicked += OnCivicClicked;
        _reface = null;
        stage.AddChild(_cityView);

        var top = BuildTopBar();
        top.SetAnchorsPreset(LayoutPreset.TopWide);
        top.CustomMinimumSize = new Vector2(0, TopBarHeight);
        root.AddChild(top);

        root.AddChild(BuildPriceCurrent());
        root.AddChild(BuildDock());

        // Dispatches: the event log, opened from the top bar or the strip, above the strip on the left.
        _dispatches = new PanelContainer { Visible = false };
        _dispatches.AddThemeStyleboxOverride("panel", UiTheme.Box(UiTheme.Parchment, UiTheme.Rule, 1, 2, 14, 10));
        _dispatches.SetAnchorsPreset(LayoutPreset.BottomLeft);
        _dispatches.OffsetLeft = CardMargin;
        _dispatches.OffsetRight = CardMargin + 640;
        _dispatches.OffsetBottom = -StripHeight - CardMargin;
        _dispatches.OffsetTop = -StripHeight - CardMargin - 300;
        var dcol = Ui.Column(6);
        dcol.AddChild(Ui.Row(Ui.Heading("Dispatches"), new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill }, Ui.Button("Newspapers", () => ReadPaper()), InfoLink("dispatches", null, "All"), Ui.Button("Close", ToggleLedger)));
        _log = new RichTextLabel { BbcodeEnabled = true, ScrollFollowing = false, SizeFlagsVertical = SizeFlags.ExpandFill };
        _log.MetaClicked += key =>
        {
            if (key.AsString().Split(':') is [var id, var number] && long.TryParse(number, out var issue)
                && _game?.Snap.Press?.Papers.Any(p => p.Id == id) == true) ReadPaper(id, issue);
        };
        dcol.AddChild(_log);
        _dispatches.AddChild(dcol);
        root.AddChild(_dispatches);

        // The floating card: town, your firm, markets, rivals, guide. A plot's Build list replaces it in the town view.
        _card = new PanelContainer();
        _card.AddThemeStyleboxOverride("panel", UiTheme.Box(UiTheme.Parchment, UiTheme.Rule, 1, 2, 10, 8));
        _card.SetAnchorsPreset(LayoutPreset.RightWide);
        _card.OffsetLeft = -CardWidth - CardMargin;
        _card.OffsetRight = -CardMargin;
        _card.OffsetTop = TopBarHeight + CardMargin;
        _card.OffsetBottom = -StripHeight - CardMargin;
        var cardStack = new VBoxContainer();
        _card.AddChild(cardStack);
        _tabs = new TabContainer { SizeFlagsVertical = SizeFlags.ExpandFill, ClipContents = true, ClipTabs = true };
        _tabs.TabChanged += _ => { if (_ready) Refresh(); };
        cardStack.AddChild(_tabs);
        _buildCard = new VBoxContainer { Visible = false, SizeFlagsVertical = SizeFlags.ExpandFill };
        cardStack.AddChild(_buildCard);
        root.AddChild(_card);

        _cityBody = AddTab("Town", BuildCityHeader());
        _cityBody.VisibilityChanged += SyncCivicSites;
        _firmBody = AddTab("Firm", BuildFirmHeader());
        _marketsBody = AddTab("Markets", BuildMarketsHeader());
        _rivalsBody = AddTab("Rivals", null);
        _parliament = new ParliamentPanel();
        AddTab("Parliament", null).AddChild(_parliament);
        _parliament.Bind(_game, Refresh);
        _familyBody = AddTab("Family", null);
        var guide = AddTab("Guide", null);
        BuildGuide(guide);

        _routeDialog = new RouteDialog(_game, cmd => { _game.Do(cmd); CloseRouteDialog(); });
        _routeDialog.Cancelled += CloseRouteDialog;
        _debate = new DebateOverlay();
        _debate.Closed += () => Refresh();
        AddChild(_debate);
        _ready = true;
        MaybeStartTutorial();
        Refresh();
    }

    private bool _ready;
    private bool _mapClickArmed;

    private VBoxContainer AddTab(string title, Control? header)
    {
        var col = Ui.Column(8);
        col.Name = title.Replace(" ", "");
        if (header != null) col.AddChild(header);
        var body = Ui.Column(6);
        var inner = Ui.Pad(body, 4);
        inner.AddThemeConstantOverride("margin_right", 16); // clear of the scrollbar
        col.AddChild(Ui.Scroll(inner));
        _tabs.AddChild(Ui.Pad(col, 8));
        _tabs.SetTabTitle(_tabs.GetTabCount() - 1, title);
        return body;
    }

    private Control BuildTopBar()
    {
        // _mock_hud: crest · House · Treasury | date · speed | Ledger · Dispatches · Compendium · ⚙
        var bar = new PanelContainer();
        bar.AddThemeStyleboxOverride("panel", UiTheme.Box(UiTheme.ParchmentDark, UiTheme.Rule, 1, 0, 16, 6));
        var row = Ui.Row();
        row.AddThemeConstantOverride("separation", _game?.Net == null ? 14 : 7);
        if (_game?.Net is { } peer)
        {
            var armsRow = Ui.Row();
            armsRow.AddThemeConstantOverride("separation", 0);
            armsRow.AddChild(HouseColours.Badge(peer.Seats.First(s => s.Seat == peer.MySeat), 38, true));
            foreach (var seat in peer.Seats)
                if (seat.Seat != peer.MySeat) armsRow.AddChild(HouseColours.Badge(seat, 23, false));
            row.AddChild(armsRow);
        }
        else if (_game?.Crest is { } arms)
            row.AddChild(new TextureRect { Texture = CrestArt.Shield(arms, 96), CustomMinimumSize = new Vector2(34, 38),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered });
        else if (ResourceLoader.Exists("res://assets/brand/icon.svg"))
            row.AddChild(new TextureRect { Texture = GD.Load<Texture2D>("res://assets/brand/icon.svg"), CustomMinimumSize = new Vector2(34, 34),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered });
        _house = Ui.Label("", 19, UiTheme.Ink);
        if (_game?.Net != null)
        {
            _house.ClipText = true;
            _house.TooltipText = _game.HouseTitle;
            _house.MouseFilter = MouseFilterEnum.Pass;
        }
        _house.CustomMinimumSize = new Vector2(230, 0);
        if (_game?.Net != null)
        {
            // Use the space beneath the house so a status change cannot shift the clock or buttons.
            var identity = Ui.Column(0);
            identity.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
            identity.AddChild(_house);
            _netStatus = Ui.Label("", 12);
            identity.AddChild(_netStatus);
            row.AddChild(identity);
        }
        else row.AddChild(_house);
        row.AddChild(new VSeparator());
        var treasury = Ui.Column(0);
        treasury.AddChild(Ui.Label("TREASURY", 11, UiTheme.InkSoft));
        _cash = Ui.Label("", 22);
        _cash.CustomMinimumSize = new Vector2(170, 0);
        treasury.AddChild(_cash);
        treasury.MouseFilter = MouseFilterEnum.Stop;
        row.AddChild(treasury);
        _treasuryBox = treasury;
        _profit = Ui.Label("", 14);
        _profit.CustomMinimumSize = new Vector2(120, 0);
        _profit.MouseFilter = MouseFilterEnum.Stop;
        row.AddChild(_profit);
        row.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        _date = Ui.Label("", 20);
        _date.CustomMinimumSize = new Vector2(190, 0);
        _date.HorizontalAlignment = HorizontalAlignment.Right;
        row.AddChild(_date);
        var seg = new HBoxContainer();
        seg.AddThemeConstantOverride("separation", 4);
        string[] labels = { "❚❚", "▶", "▶▶", "▶▶▶" };
        string[] tips = { "Pause (Space)", "Slow", "Normal", "Fast" };
        for (int i = 0; i < labels.Length; i++)
        {
            int idx = i;
            var b = Ui.Button(labels[i], () => SetSpeed(idx), i == 0 ? tips[0] : $"{tips[i]}: {Speeds[i]} days per second");
            b.ToggleMode = true;
            b.CustomMinimumSize = new Vector2(44, 40);
            _speedButtons.Add(b);
            seg.AddChild(b);
        }
        row.AddChild(seg);
        var step = new MenuButton { Text = "▾", Flat = false, TooltipText = "Step the clock: next week or next month" };
        step.CustomMinimumSize = new Vector2(30, 40);
        step.AddThemeFontSizeOverride("font_size", 16);
        var pop = step.GetPopup();
        pop.AddThemeFontSizeOverride("font_size", 16);
        pop.AddItem("Next week", 0);
        pop.AddItem("Next month (prices posted, accounts close)", 1);
        pop.IdPressed += id =>
        {
            if (id == 0) _game!.AdvanceDays(7); else _game!.AdvanceMonth();
            if (_game.GameOver) ShowGameOver();
        };
        row.AddChild(step);
        row.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        row.AddChild(Ui.Button("Ledger", () => ShowLedger(), "Your house's accounts, works, routes and warehouses (L)"));
        row.AddChild(Ui.Button("Parliament", () => OpenParliament(), "The House: Bills, divisions, your seats (P)"));
        _dispatchBtn = Ui.Button("Dispatches", ToggleLedger, "News of your house and its rivals");
        row.AddChild(_dispatchBtn);
        row.AddChild(Ui.Button("Compendium", () => Compendium.Open(this), "The reference book (F1)"));
        row.AddChild(Ui.Button("♪", ToggleMusicPanel, "Music: volume and tracks"));
        row.AddChild(Ui.Button("⚙", ShowPauseSheet, "Menu (Esc)"));
        bar.AddChild(row);
        return bar;
    }

    // ── Resolution: a bigger window shows more (native pixels, crisp text), not the same layout blown up.
    // F11 toggles full screen.
    private float _uiZoom = 1f;

    private void ApplyUiScale()
    {
        // Scale from the window's height, not from Windows' display scaling (which made everything 1.5× on
        // laptops): 1080p ≈ 0.95× (a 2020×1140 canvas), 1440p ≈ 1.1×, 4K ≈ 1.34×, so a larger screen shows
        // more at native resolution with text that stays readable. Ctrl +/−/0 adjusts on top.
        var win = GetWindow();
        var size = win.Size;
        if (size.X <= 0 || size.Y <= 0) return;
        float f = Mathf.Pow(size.Y / 1200f, 0.5f) * _uiZoom;
        f = Mathf.Min(f, Mathf.Min(size.X / 1280f, size.Y / 720f)); // never below the 1280×720 minimum layout
        f = Mathf.Clamp(f, 0.5f, 3f);
        win.ContentScaleSize = new Vector2I(Mathf.RoundToInt(size.X / f), Mathf.RoundToInt(size.Y / f));
    }

    public override void _Input(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true, Echo: false } k) return;
        if (k.Keycode == Key.F1 && !Compendium.IsOpen(this))
        {
            Compendium.Open(this);
            GetViewport().SetInputAsHandled();
        }
        else if (k.Keycode == Key.F11)
        {
            var win = GetWindow();
            win.Mode = win.Mode == Window.ModeEnum.Fullscreen ? Window.ModeEnum.Windowed : Window.ModeEnum.Fullscreen; SaveSettings();
            GetViewport().SetInputAsHandled();
        }
        else if (k.CtrlPressed && k.Keycode is Key.Equal or Key.Plus or Key.KpAdd or Key.Minus or Key.KpSubtract or Key.Key0 or Key.Kp0)
        {
            _uiZoom = k.Keycode is Key.Key0 or Key.Kp0 ? 1f
                : Mathf.Clamp(_uiZoom + (k.Keycode is Key.Minus or Key.KpSubtract ? -0.1f : 0.1f), 0.7f, 1.6f);
            ApplyUiScale();
            SaveSettings();
            GetViewport().SetInputAsHandled();
        }
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (_game != null && e is InputEventKey { Pressed: true, Keycode: Key.Space }) SetSpeed(_speed == 0 ? 2 : 0);
        if (_game != null && e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.L } && (_overlay == null || _ledgerOpen))
        {
            if (_ledgerOpen) CloseOverlay(); else ShowLedger();
            GetViewport().SetInputAsHandled();
        }
        if (_game != null && e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.P } && (_overlay == null || _overlay is ParliamentScreen))
        {
            if (_overlay is ParliamentScreen) CloseOverlay(); else OpenParliament();
            GetViewport().SetInputAsHandled();
        }
        if (e is InputEventKey { Pressed: true, Keycode: Key.Escape })
        {
            if (_overlay != null && !_inMenu) { CloseOverlay(); GetViewport().SetInputAsHandled(); }
            else if (_overlay == null && _buildCard.Visible) { ShowCardTabs(); GetViewport().SetInputAsHandled(); }
            else if (_overlay == null && _game != null && !_game.GameOver) { ShowPauseSheet(); GetViewport().SetInputAsHandled(); }
        }
    }

    private Control CompendiumLink(string target, string text)
    {
        var b = Ui.Button(text + " ›", () => Compendium.Open(this, target), "Opens the reference book (F1)");
        b.Flat = true;
        b.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        return b;
    }

    private long _dispatchesSeenTick = -1;

    private void ToggleLedger()
    {
        _dispatches.Visible = !_dispatches.Visible;
        if (_dispatches.Visible) _dispatchesSeenTick = _game!.Tick;
        Refresh();
    }

    /// <summary>The bottom strip (_mock_hud "Price-Current"): cash sparkline and the latest dispatch.</summary>
    private Control BuildPriceCurrent()
    {
        var bar = new PanelContainer { MouseFilter = MouseFilterEnum.Stop };
        bar.AddThemeStyleboxOverride("panel", UiTheme.Box(UiTheme.ParchmentDark, UiTheme.Rule, 1, 0, 16, 6));
        bar.SetAnchorsPreset(LayoutPreset.BottomWide);
        bar.OffsetTop = -StripHeight;
        var row = Ui.Row();
        row.AddThemeConstantOverride("separation", 16);
        var title = Ui.Button("PRICE-CURRENT", () => ShowPriceBook(), "Open the Price-Current: every good in every town");
        title.Flat = true;
        row.AddChild(title);
        _dockToggle = Ui.Button("↑", ToggleDock, "Open the dock: this town's prices, your consignments on the way, your pinned good");
        _dockToggle.Flat = true;
        row.AddChild(_dockToggle);
        row.AddChild(new VSeparator());
        row.AddChild(Ui.Label("NET WORTH, 2 YEARS", 11, UiTheme.InkSoft));
        _spark = new Sparkline { CustomMinimumSize = new Vector2(130, 26) };
        row.AddChild(_spark);
        _stripCash = Ui.Label("", 15);
        _stripCash.CustomMinimumSize = new Vector2(110, 0);
        row.AddChild(_stripCash);
        row.AddChild(new VSeparator());
        var latest = new Button { Flat = true, Alignment = HorizontalAlignment.Left, ClipText = true, SizeFlagsHorizontal = SizeFlags.ExpandFill, TooltipText = "Open the dispatches" };
        latest.Pressed += ToggleLedger;
        _strip = new Label { ClipText = true, SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
        _strip.AddThemeFontSizeOverride("font_size", Ui.Scale(15));
        latest.AddChild(_strip);
        _strip.SetAnchorsPreset(LayoutPreset.FullRect);
        row.AddChild(latest);
        row.AddChild(Ui.Label("LATEST DISPATCH", 11, UiTheme.InkSoft));
        bar.AddChild(row);
        return bar;
    }

    private void ShowCardTabs()
    {
        _cityView?.SetPreview(null, null);
        _buildCard.Visible = false;
        _tabs.Visible = true;
    }

    private void ShowBuildCard(Control content)
    {
        Ui.Clear(_buildCard);
        _buildCard.AddChild(content);
        _tabs.Visible = false;
        _buildCard.Visible = true;
    }

    private void SetSpeed(int s)
    {
        if (_game?.Net is { } net)
        {
            if (!net.IsHost) s = net.Speed; // only the host runs the clock
            else if (net.Speed != s) ((IRGuild.Net.LockstepHost)net).SetSpeed(s);
        }
        _speed = s;
        for (int i = 0; i < _speedButtons.Count; i++) _speedButtons[i].SetPressedNoSignal(i == s);
    }

    private void SelectCity(string id)
    {
        _city = id;
        _map.Select(id);
        _tabs.CurrentTab = 0;
        Refresh();
    }

    // ───────────────────────── Town layer ─────────────────────────

    private void EnterCity(string id)
    {
        SelectCity(id);
        _cityView.Open(id);
        _map.Visible = false;
        _cityView.Visible = true;
        _cityView.Modulate = new Color(1, 1, 1, 0);
        _cityView.Scale = new Vector2(0.94f, 0.94f);
        _cityView.PivotOffset = _cityView.Size / 2;
        var tw = CreateTween().SetParallel();
        tw.TweenProperty(_cityView, "modulate:a", 1f, 0.22);
        tw.TweenProperty(_cityView, "scale", Vector2.One, 0.22).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
        Refresh();
    }

    private void LeaveCity()
    {
        if (_overlay != null) return;
        _cityView.Visible = false;
        _mapClickArmed = false;
        _map.Visible = true;
        ShowCardTabs();
        Refresh();
    }

    private void OnPlotClicked(string plotId, BuildingSnapshot? b)
    {
        var g = _game!;
        if (b != null && b.Firm != g.Me) return;
        var content = Ui.Column(10);
        var plot = g.CitySnap(_city).Plots.First(p => p.Id == plotId);
        if (b != null)
        {
            content.AddChild(BuildingCard(b, closeAfter: true));
        }
        else
        {
            content.AddChild(BuildListContent(plot, plotId));
        }
        content.SizeFlagsVertical = SizeFlags.ExpandFill;
        var back = Ui.Button("‹ Back", ShowCardTabs, "Back to the town card (Esc)");
        back.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        content.AddChild(back);
        content.MoveChild(back, 0);
        var padded = Ui.Pad(content, 6);
        padded.SizeFlagsVertical = SizeFlags.ExpandFill;
        ShowBuildCard(padded);
    }

    private readonly Dictionary<string, string> _buildMethod = new();

    /// <summary>Methods a firm could build this works type with now (ADR-012), oldest first; empty without technology data.</summary>
    private List<IRGuild.Sim.TechnologySnapshot> MethodsFor(string type) =>
        (_game!.Snap.Technologies ?? Array.Empty<IRGuild.Sim.TechnologySnapshot>())
            .Where(t => t.BuildingType == type && (t.Available || t.FromYear <= _game.Snap.Year + EarlyYears()) && !t.BackgroundOnly && !t.Obsolete)
            .OrderBy(t => t.FromYear).ToList();

    /// <summary>An Innovator head of family may use new methods ahead of the trade (ADR-013 "Character traits").</summary>
    private int EarlyYears() => _game!.Snap.Families?.FirstOrDefault(f => f.Firm == _game.Me)?.EarlyAccessYears ?? 0;

    private IRGuild.Sim.TechnologySnapshot? TechOf(string? id) =>
        id is null ? null : _game!.Snap.Technologies?.FirstOrDefault(t => t.Id == id);

    // ───────────────────────── Refresh ─────────────────────────

    private void Refresh() => Refresh(false);

    private bool _batch;

    private void Refresh(bool fromTick)
    {
        if (_game is null || _batch) return;
        var g = _game;
        _statusGame = g;
        SectorGuide.Active = g.Sectors;
        var p = g.Player;
        _date.Text = $"{g.Snap.Day} {Ui.MonthName(g.Snap.Month)} {g.Snap.Year}";
        _house.Text = g.HouseTitle.ToUpperInvariant();
        _cash.Text = Ui.Money(p.Cash);
        _cash.AddThemeColorOverride("font_color", p.Cash < 0 ? UiTheme.Bad : UiTheme.Ink);
        _spark.MouseFilter = MouseFilterEnum.Pass;
        _spark.TooltipText = "~worth:" + p.Id;
        if (g.NetWorthHistory.TryGetValue(p.Id, out var nw)) _spark.Values = nw.Skip(Math.Max(0, nw.Count - 24)).ToList();
        _spark.QueueRedraw();
        _stripCash.Text = (p.LastMonthProfit >= 0 ? "+" : "") + Ui.Money(p.LastMonthProfit);
        _stripCash.AddThemeColorOverride("font_color", Ui.ProfitColor(p.LastMonthProfit));
        _profit.Text = (p.LastMonthProfit >= 0 ? "▲ +" : "▼ ") + Ui.Money(p.LastMonthProfit) + " /mo";
        _profit.AddThemeColorOverride("font_color", Ui.ProfitColor(p.LastMonthProfit));
        _profit.TooltipText = $"Operating profit last month  {Signed(p.LastMonthProfit)}";
        // News popups and, each January, the year in review (which leads to the family council) (Notices.cs).
        CheckNotices(g);
        MaybeAutosave(g);
        MaybeNewSurvey(g);
        ApplyEra();
        SetSpeed(_speed);
        _debate?.Sync(g);
        _map.QueueRedraw();
        _cityView.QueueRedraw();
        if (_ledgerOpen && _overlay != null && (!fromTick || g.MyMonths.Count != _ledgerMonths)) ShowLedger(); // the Ledger follows each month and each command
        if (_overlay is ParliamentScreen house && (!fromTick || g.NewWeek)) house.Refresh();
        if (_overlay != null && _overlay == _priceBookOverlay && (!fromTick || g.MyMonths.Count != _priceBookMonth)) ShowPriceBook();
        RefreshInfo(fromTick); // Intelligence (Info/), likewise
        if (fromTick && !g.NewWeek) return; // panels rebuild weekly while time runs; the top bar and maps update daily
        RefreshDock();
        switch (_tabs.CurrentTab)
        {
            case 0: RefreshCity(); break;
            case 1: RefreshFirm(); break;
            case 2: RefreshMarkets(); break;
            case 3: RefreshRivals(); break;
            case 4: _parliament.Refresh(); break;
            case 5: BuildFamilyTab(g); break; // your family | country seats (EstateScreen.cs)
        }
        RefreshLog();
        _map.QueueRedraw();
        _cityView.QueueRedraw();
    }

    // Client-side dispatches (not sim events): the towns' new surveys when an era edition of the plans arrives.
    private static readonly int[] SurveyYears = { 1815, 1835, 1848, 1871, 1895 };
    private readonly List<(long Tick, string Message)> _clientDispatches = new();
    private int _surveyYear;

    private void MaybeNewSurvey(GameSession g)
    {
        int y = g.Snap.Year;
        if (_surveyYear == 0) { _surveyYear = y; return; }   // loaded or started mid-era: no announcement
        if (y <= _surveyYear) return;
        foreach (int era in SurveyYears)
            if (era > _surveyYear && era <= y && CityView.PeriodEditions)
                _clientDispatches.Add((g.Snap.Tick, $"A new survey of the towns, {era}: the town plans now show the {era} streets."));
        _surveyYear = y;
    }

    // Both ordinary news and hostile copy identify the subject in Target. Paid
    // pieces also identify the author. Keep the masthead clickable in Dispatches.
    private IEnumerable<(long Tick, string Message, bool Mine, bool Client)> HouseMentions(GameSession g)
    {
        if (g.Snap.Press is not { } press) yield break;
        foreach (var paper in press.Papers)
            foreach (var issue in paper.Issues)
                if (issue.Items.Any(item => item.Author == g.Me || item.Target == g.Me))
                    yield return (issue.Tick, $"[url={paper.Id}:{issue.Number}]{paper.Name} · No. {issue.Number}[/url] mentions your house.", true, true);
    }

    private void ReadPaper(string? paper = null, long? issue = null)
    {
        _dispatches.Visible = false;
        OpenPress(paper, issue);
    }

    private void RefreshLog()
    {
        var g = _game!;
        var mentions = HouseMentions(g).ToList();
        var entries = g.Snap.Events.Select(e => (e.Tick, e.Message, Mine: e.Firm == g.Me, Client: false))
            .Concat(mentions)
            .Concat(_clientDispatches.Select(c => (c.Tick, c.Message, Mine: true, Client: true)))
            .OrderBy(e => e.Tick).ToList();
        var lines = entries.AsEnumerable().Reverse().Take(14).Select(e =>
        {
            string when = $"{GameClock.DayOfMonth(e.Tick) + 1} {Ui.MonthName(GameClock.MonthOfYear(e.Tick))[..3]} {g.Data.Economy.StartYear + e.Tick / GameClock.DaysPerYear}";
            string color = e.Client ? "#2b5c8a" : e.Mine ? (e.Message.StartsWith("Cannot") ? "#9b2c2c" : "#2b2116") : "#7a6a55";
            return $"[color=#7a6a55]{when}[/color]  [color={color}]{e.Message}[/color]";
        });
        var last = entries.LastOrDefault();
        _latestEvent = last.Message ?? "No entries yet";
        if (last.Client && _latestEvent.StartsWith("[url="))
            _latestEvent = _latestEvent[(_latestEvent.IndexOf(']') + 1)..].Replace("[/url]", "");
        _strip.Text = (g.Player.MonthsInDebt > 0 ? $"OVERDRAWN {g.Player.MonthsInDebt} mo · " : "") + _latestEvent;
        _strip.AddThemeColorOverride("font_color", g.Player.MonthsInDebt > 0 ? UiTheme.Bad : UiTheme.Ink);
        int mine = g.Snap.Events.Count(e => e.Firm == g.Me && e.Tick > _dispatchesSeenTick);
        mine += mentions.Count(e => e.Tick > _dispatchesSeenTick);
        _dispatchBtn.Text = mine > 0 ? $"Dispatches  {mine}" : "Dispatches";
        string warn = g.Player.MonthsInDebt > 0
            ? $"[color=#9b2c2c][b]Overdrawn for {g.Player.MonthsInDebt} month(s): bankruptcy after {g.Data.Scenario.BankruptcyMonths}.[/b][/color]\n" : "";
        if (g.Net != null)
        {
            var net = g.Net;
            bool failed = !g.Resyncing && net.Desync != null;
            _netStatus.Text = net.Disconnected ? "Disconnected" : g.Resyncing ? "Resyncing with the host…" : failed ? "OUT OF SYNC"
                : $"{net.Seats.Count} online" + (net.IsHost ? " · you host" : " · host sets speed");
            _netStatus.AddThemeColorOverride("font_color", failed || net.Disconnected ? UiTheme.Bad : UiTheme.InkSoft);
            if (failed) warn = $"[color=#9b2c2c][b]{net.Desync} The host's save is still good: load it and everyone rejoins.[/b][/color]\n" + warn;
            var netLines = g.NetLog.AsEnumerable().Reverse().Where(t => !failed || t != net.Desync).Take(4).Select(t => $"[color=#2b5c8a]{t}[/color]");
            _log.Text = warn + string.Join("\n", netLines.Concat(lines));
            return;
        }
        _log.Text = warn + string.Join("\n", lines);
    }

    // ───────────────────────── City tab ─────────────────────────

    private Control BuildCityHeader()
    {
        var row = Ui.Row(Ui.Label("Trade in lots of", 14));
        var sizes = new OptionButton();
        foreach (var s in TradeSizes) sizes.AddItem(Ui.Qty(s));
        sizes.Selected = Array.IndexOf(TradeSizes, _tradeSize);
        sizes.ItemSelected += i => { _tradeSize = TradeSizes[i]; Refresh(); };
        row.AddChild(sizes);
        row.AddChild(Ui.Label("Click a town on the map to open it.", 13, UiTheme.InkSoft));
        return row;
    }

    private void RefreshCity()
    {
        var g = _game!;
        Ui.Clear(_cityBody);
        var c = g.CitySnap(_city);
        // Town card head (_mock_hud): name, tier and souls, then Market · Industry · Routes.
        _cityBody.AddChild(Ui.Label(c.Name.ToUpperInvariant(), 24, UiTheme.Ink));
        string tier = c.Population >= 200_000 ? "Metropolis" : c.Population >= 50_000 ? "Great town" : c.Population >= 20_000 ? "Borough" : "Market town";
        string toward = c.Growth is { } gw && Math.Abs(gw.Target - c.Population) * 200 >= Math.Max(1, c.Population)
            ? (gw.Target > c.Population ? $", growing toward {Ui.Qty(gw.Target)}" : $", shrinking toward {Ui.Qty(gw.Target)}") : "";
        _cityBody.AddChild(Ui.Label($"{tier} · {Ui.Qty(c.Population)} souls{toward}", 15, UiTheme.InkSoft));
        if (c.Abroad && !g.HasAgency(c.Id))   // ADR-024: no trading here without an agency
            _cityBody.AddChild(InfoLink("overseas", c.Id, "No agency here: open one to buy, sell or run routes"));
        var tabs = Ui.Row();
        tabs.AddThemeConstantOverride("separation", 4);
        var townTabs = new List<(string, string)> { ("market", "Market"), ("industry", "Industry"), ("routes", "Routes") };
        if (c.Growth != null) townTabs.Add(("growth", "Growth"));   // ADR-026: why the town grows
        else if (_townTab == "growth") _townTab = "market";
        foreach (var (id, label) in townTabs)
        {
            var b = Ui.Button(label, () => { _townTab = id; RefreshCity(); });
            b.ToggleMode = true;
            b.SetPressedNoSignal(_townTab == id);
            b.CustomMinimumSize = new Vector2(110, 0);
            tabs.AddChild(b);
        }
        _cityBody.AddChild(tabs);
        SyncCivicSites();
        if (_townTab == "industry") { TownIndustry(c); return; }
        if (_townTab == "routes") { TownRoutes(c); return; }
        if (_townTab == "growth") { TownGrowth(c); return; }

        // Market: one row per good (price · vs normal · yours here), buy/sell on the row, detail on click.
        Folio.Header(_cityBody, "market", "Good", "Price", "Vs normal", "Yours here");
        var board = new GoodsList(g, GoodsView.Town, c.Id);
        foreach (var (rows, good) in g.Sectors.Goods(_cityBody, "market", board.Items, x => x))
        {
            var m = g.Market(c.Id, good.Id);
            long mine = g.Holding(_city, m.Good);
            if (m.Status == GoodStatus.Dormant)
            {
                Folio.AddRow(rows, "market", m.Good, GoodIcon(m.Good), good.Name, "No trade here",
                    new Folio.Figure[] { new("Price", "–"), new("Vs normal", "–"), new("Yours here", mine > 0 ? Ui.Qty(mine) : "–") },
                    Folio.Verdict.Locked, null, () => InfoLink("goods", m.Good, "Trends and outlook"), RefreshCity);
                continue;
            }
            long qBuy = g.Sim.QuoteBuy(_city, m.Good, _tradeSize);
            long qSell = g.Sim.QuoteSellNow(_city, m.Good, Math.Min(_tradeSize, mine));
            string goodId = m.Good;
            double rel = m.PriceFarthings / (double)Math.Max(1, good.BasePriceFarthings);
            var verdict = rel <= 0.9 ? Folio.Verdict.Profitable : rel >= 1.1 ? Folio.Verdict.LossMaking : Folio.Verdict.Neutral;
            string? chip = rel <= 0.9 ? "CHEAP" : rel >= 1.1 ? "DEAR" : null;
            var actions = Ui.Row(
                Ui.Button("Buy", () => g.Do(new BuyCommand(g.Tick, g.Me, _city, goodId, _tradeSize)),
                    $"Buy {Ui.Qty(_tradeSize)}: costs about {Ui.Money(qBuy)} (the price rises as you buy, plus the merchant's margin)", qBuy > g.Player.Cash + g.Player.CreditLimit || m.Stock == 0),
                Ui.Button("Sell", () => g.Do(new SellCommand(g.Tick, g.Me, _city, goodId, Math.Min(_tradeSize, mine))),
                    $"Sell {Ui.Qty(Math.Min(_tradeSize, mine))}: raises about {Ui.Money(qSell)}", mine == 0));
            var mm = m;
            Folio.AddRow(rows, "market", m.Good, GoodIcon(m.Good), good.Name, "",
                new List<Folio.Figure>
                {
                    new("Price", Ui.UnitPrice(m.PriceFarthings, good)),
                    new("Vs normal", "×" + rel.ToString("0.00", CultureInfo.InvariantCulture)),
                    new("Yours here", mine > 0 ? Ui.Qty(mine) : "–"),
                },
                verdict, chip, () =>
                {
                    var f = Ui.Column(6);
                    f.AddChild(Ui.Row(InfoLink("goods", goodId, "Trends and outlook"), CompendiumLink("goods:" + goodId, "About this good in the Compendium")));
                    var dearest = g.Snap.Cities.Where(x => x.Id != _city && g.Market(x.Id, goodId).Status == GoodStatus.Active)
                        .OrderByDescending(x => g.Market(x.Id, goodId).PriceFarthings).FirstOrDefault();
                    f.AddChild(Folio.Numbers(
                        ("On the market", $"{Ui.Qty(mm.Stock)} {good.Unit}", "Stock held by the town's merchants"),
                        ("Normal price", Ui.UnitPrice(good.BasePriceFarthings, good), null),
                        ("Buying " + Ui.Qty(_tradeSize), Ui.Money(qBuy), "Including your own price impact and the merchant's margin"),
                        ("Dearest elsewhere", dearest is null ? "–" : $"{dearest.Name} {Ui.UnitPrice(g.Market(dearest.Id, goodId).PriceFarthings, good)}", "Before carriage")));
                    return f;
                }, RefreshCity, actions, link: "good:" + m.Good);
        }
        board.AddToggle(_cityBody, RefreshCity);
        _cityBody.AddChild(Ui.Button("Open the Price-Current", () => ShowPriceBook(), "Every good in every town"));
    }

    private string _townTab = "market";

    /// <summary>How old news is by this link (ADR-023): days by post or packet until the telegraph reaches it.</summary>
    private static string NewsText(GameSession g, LinkSnapshot l)
    {
        string tel = l.TelegraphYear is int ty && ty > g.Snap.Year ? $" The telegraph is expected about {ty}." : "";
        return l.NewsLagDays <= 0
            ? (l.TelegraphYear is int y ? $"News by telegraph since {y}: prices here are known the same day." : "News arrives the same day.")
            : $"News by this way is {l.NewsLagDays} days old when it arrives.{tel}";
    }

    private void TownRoutes(CitySnapshot c)
    {
        var g = _game!;
        var links = (g.Snap.Links ?? Array.Empty<LinkSnapshot>()).Where(l => l.CityA == _city || l.CityB == _city).ToList();
        _cityBody.AddChild(Ui.Label("Carriage from " + c.Name, 17));
        foreach (var l in links.OrderBy(l => l.LagDays))
        {
            string other = l.CityA == _city ? l.CityB : l.CityA;
            string mode = l.Mode switch { "road" => "Turnpike road", "canal" or "river_canal" => "River / canal", "rail" => "Railway", "coastal_sea" => "Coastal shipping", "coastal_steam" => "Coastal steamers", "ocean" => "Ocean shipping", "ocean_steam" => "Ocean steamers", _ => l.Mode.Replace("_", " ") };
            Folio.AddRow(_cityBody, "townlinks", other, null, $"{g.City(other).Name}", mode + (l.PrivateTrade ? "" : " · closed to private trade"),
                new List<Folio.Figure>
                {
                    new("Days", l.LagDays.ToString(CultureInfo.InvariantCulture)),
                    new("Bulk / ton", Ui.Money(l.BulkFarthingsPerTonne)),
                    new("Goods / ton", Ui.Money(l.MerchandiseFarthingsPerTonne)),
                    new("Busy", l.WeeklyCapacityTonnes > 0 ? $"{l.TonnesThisWeek * 100 / l.WeeklyCapacityTonnes}%" : "–", l.WeeklyCapacityTonnes > 0 && l.TonnesThisWeek * 10 > l.WeeklyCapacityTonnes * 8 ? UiTheme.Bad : null, "Share of the link's weekly carrying capacity in use"),
                },
                l.PrivateTrade ? Folio.Verdict.Neutral : Folio.Verdict.Locked, l.PrivateTrade ? null : "MONOPOLY",
                () => Ui.Label(NewsText(g, l) + " " + (l.Notes ?? (l.NextEraYear is int y ? $"Expected to change around {y}" + (l.NextEraMode != null ? $" ({l.NextEraMode})." : ".") : "No change expected.")), 13, UiTheme.InkSoft, true),
                RefreshCity, link: "town:" + other);
        }
        var mine = g.Snap.Routes.Where(r => r.Firm == g.Me && (r.From == _city || r.To == _city)).ToList();
        _cityBody.AddChild(Ui.Rule());
        _cityBody.AddChild(Ui.Label("Your routes here", 17));
        if (mine.Count == 0) _cityBody.AddChild(Ui.Label("None yet.", 13, UiTheme.InkSoft));
        foreach (var r in mine)
            _cityBody.AddChild(Ui.Label($"{g.City(r.From).Name} → {g.City(r.To).Name}: {Ui.Qty(r.QuantityPerMonth)} {g.Good(r.Good).Unit} {g.Good(r.Good).Name.ToLowerInvariant()} a month", 14, UiTheme.Ink, true));
        _cityBody.AddChild(Ui.Button("+ New trade route…", OpenRouteDialog));
    }

    private void TownIndustry(CitySnapshot c)
    {
        var g = _game!;
        var here = g.Snap.Buildings.Where(b => b.City == _city).ToList();
        _cityBody.AddChild(Ui.Label($"Works in {c.Name} · {here.Count}", 17));
        if (here.Count == 0) _cityBody.AddChild(Ui.Label("No firm owns works here yet.", 13, UiTheme.InkSoft));
        // Each works: its building icon, the owner's arms, name and owner, last month's output, and its state.
        var ordered = here.OrderBy(b => b.Firm == g.Me ? 0 : 1).ThenBy(b => b.Firm, StringComparer.Ordinal).ThenBy(b => b.Type, StringComparer.Ordinal).ThenBy(b => b.Id);
        foreach (var (rows, b) in g.Sectors.Buildings(_cityBody, "industry", ordered, b => g.Sectors.Works(b.Type)))
        {
            var firm = g.Snap.Firms.First(f => f.Id == b.Firm);
            bool mine = g.IsMe(firm);
            var card = new PanelContainer();
            card.AddThemeStyleboxOverride("panel", Folio.RowBox(false));
            var row = Ui.Row();
            row.AddThemeConstantOverride("separation", 10);
            row.AddChild(new TextureRect { Texture = CityView.Icon(b.Type), CustomMinimumSize = new Vector2(44, 38), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, SizeFlagsVertical = SizeFlags.ShrinkCenter });
            var crest = new TextureRect { Texture = CrestFor(firm.Id), CustomMinimumSize = new Vector2(30, 34), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, SizeFlagsVertical = SizeFlags.ShrinkCenter, TooltipText = mine ? "Your house" : firm.Name };
            row.AddChild(crest);
            var names = Ui.Column(0);
            names.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            names.AddChild(Ui.Label(BuildingName(b.Type) + (b.Level > 1 ? $", size {b.Level}" : ""), 16, UiTheme.Ink, true));
            names.AddChild(Ui.Italic(mine ? "Your house" : firm.Name, 13, mine ? Palette.Madder : UiTheme.InkSoft));
            names.AddChild(Ui.Label(OutputText(g.Data, b), 13, UiTheme.InkSoft, true));
            row.AddChild(names);
            string st = b.Status switch { "Working" => "working", "NoInputs" => "short of inputs", "Unprofitable" => "idle: unprofitable", "NoCash" => "idle: no cash", _ => b.Status.ToLowerInvariant() };
            var stl = Ui.Caps(st, 10, !mine ? UiTheme.InkSoft : b.Status == "Working" ? Palette.Verdigris : Palette.Vermilion);
            stl.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            row.AddChild(stl);
            if (mine)
            {
                var p = Ui.Label((b.ProfitLastMonth >= 0 ? "+" : "−") + Ui.Money(Math.Abs(b.ProfitLastMonth)) + " /mo", 15, Ui.ProfitColor(b.ProfitLastMonth));
                p.SizeFlagsVertical = SizeFlags.ShrinkCenter;
                row.AddChild(p);
            }
            card.AddChild(row);
            rows.AddChild(card);
        }

        _cityBody.AddChild(Ui.Rule());
        _cityBody.AddChild(Ui.Label(_cityView.Visible ? "To build, click an empty plot on the town plan." : "To build, click the town on the map again to open its plan.", 14, UiTheme.InkSoft, true));
        _cityBody.AddChild(InfoLink(c.Abroad ? "overseas" : "towns", _city, "Plots, local trade, banks and carriage"));
    }

    private static readonly string[] CrestFiles = { "crest_ex1_cog_pale", "crest_ex2_beehive", "crest_ex3_widow_sheaf", "crest_ex4_ship_chief",
        "crest_ex5_anchor_chevron", "crest_ex6_house_mark", "crest_ex7_lion_quarterly", "crest_ex8_stag_bend" };
    private static readonly Dictionary<string, Texture2D?> CrestTex = new();

    /// <summary>A house's arms: the player's by family class (as in the Family tab), rivals' fixed per firm id.</summary>
    private Texture2D? CrestFor(string firmId)
    {
        var g = _game!;
        if (HouseColours.Arms(g, firmId) is { } seatArms) return seatArms;
        string file;
        var fam = g.Snap.Families?.FirstOrDefault(f => f.Firm == firmId);
        if (firmId == g.Me && g.Crest is { } mine) return CrestArt.Shield(mine, 96);
        if (firmId == g.Me && fam != null)
            file = fam.Class switch { "Gentry" or "Peer" => "crest_ex8_stag_bend", "Merchant" => "crest_ex4_ship_chief", "Manufacturer" => "crest_ex1_cog_pale", _ => "crest_ex2_beehive" };
        else
        {
            int h = 0;
            foreach (char ch in firmId) h = (h * 31 + ch) & 0x7fffffff;
            file = CrestFiles[h % CrestFiles.Length];
        }
        if (CrestTex.TryGetValue(file, out var t)) return t;
        string path = $"res://assets/dynasty/crest/examples/{file}.svg";
        return CrestTex[file] = ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
    }

    private static Texture2D? GoodIcon(string good) => SectorGuide.Active.GoodIcon(good);

    private string BuildingName(string typeId) => _game!.Data.BuildingTypes[_game.Data.BuildingTypeIndex(typeId)].Name;

    private string RecipeText(IRGuild.Sim.Data.BuildingType bt, string? method = null)
    {
        var d = _game!.Data;
        var r = d.Recipes[bt.Recipe];
        long batches = bt.BatchesPerMonth;
        if (method != null && d.Technology?.Methods.FirstOrDefault(m => m.Id == method) is { } me) { r = d.Recipes[me.Recipe]; batches = me.BatchesPerLevel; }
        string Part(IRGuild.Sim.Data.GoodQty q) => $"{q.Quantity * batches:N0} {d.Goods[q.Good].Unit} {d.Goods[q.Good].Name.ToLowerInvariant()}";
        string ins = r.Inputs.Length == 0 ? "(no inputs)" : string.Join(" + ", r.Inputs.Select(Part));
        return $"{ins} → {string.Join(" + ", r.Outputs.Select(Part))}";
    }

    // ───────────────────────── Firm tab ─────────────────────────

    /// <summary>Controls for one of your works (used in the firm tab and when you click it on the town plan).</summary>
    private Control BuildingCard(BuildingSnapshot b, bool closeAfter = false)
    {
        var g = _game!;
        var p = g.Player;
        void Then(IRGuild.Sim.Commands.SimCommand c) { g.Do(c); if (closeAfter) { CloseOverlay(); ShowCardTabs(); } }
        var box = new PanelContainer();
        var col = Ui.Column(4);
        col.AddChild(Ui.Row(
            Ui.Label($"{BuildingName(b.Type)}, {g.City(b.City).Name}" + (b.Level > 1 ? $" (size {b.Level})" : ""), 15),
            Ui.Label((b.ProfitLastMonth >= 0 ? "+" : "") + Ui.Money(b.ProfitLastMonth) + "/mo", 14, Ui.ProfitColor(b.ProfitLastMonth))));
        var status = Ui.Label($"{StatusText(b)} · {OutputText(g.Data, b).ToLowerInvariant()}", 12,
            b.Status == "Working" ? UiTheme.InkSoft : UiTheme.Bad);
        status.MouseFilter = MouseFilterEnum.Pass;
        status.TooltipText = "Profit is valued at local prices: output you ship elsewhere may earn more.";
        col.AddChild(status);
        long id = b.Id;
        if (TechOf(b.Method) is { } tech)
        {
            var ml = Ui.Label($"Method: {tech.Name} (since {tech.FromYear})" + (tech.Obsolete ? ", now obsolete" : ""), 13, tech.Obsolete ? UiTheme.Bad : UiTheme.InkSoft, true);
            ml.TooltipText = "How this works is equipped (ADR-012). Re-equip to a newer method below when it pays.";
            ml.MouseFilter = MouseFilterEnum.Pass;
            col.AddChild(ml);
            foreach (var (m, cost, gain) in g.Sim.RetrofitOptions(b.Id).Take(3))
            {
                var mt = TechOf(m);
                string mid = m;
                string verb = mt?.Kind == "rebuild" ? "Rebuild with" : "Re-equip with";
                col.AddChild(Ui.Row(
                    Ui.Button($"{verb} {mt?.Name ?? m}: {Ui.Money(cost)}", () => Then(new RetrofitBuildingCommand(g.Tick, g.Me, id, mid)),
                        (mt?.Kind == "rebuild" ? "The works stops while it is rebuilt. " : "") + "Gain at national prices and full working.", p.Cash + p.CreditLimit < cost),
                    Ui.Label((gain >= 0 ? "+" : "−") + Ui.Money(Math.Abs(gain)) + "/month" + (gain > 0 ? $", pays back in {cost / (double)gain / 12.0:0.#} years" : ""), 13, Ui.ProfitColor(gain))));
            }
        }
        var buy = new CheckBox { Text = "Buy inputs here", ButtonPressed = b.AutoBuyInputs, TooltipText = "Buy a month's inputs in this town's market, when it pays" };
        var sell = new CheckBox { Text = "Sell output here", ButtonPressed = b.AutoSellOutputs, TooltipText = "Sell output in this town (stops when the price falls 30%). Untick to ship it with a route." };
        buy.Toggled += on => g.Do(new SetBuildingAutomationCommand(g.Tick, g.Me, id, on, sell.ButtonPressed));
        sell.Toggled += on => g.Do(new SetBuildingAutomationCommand(g.Tick, g.Me, id, buy.ButtonPressed, on));
        col.AddChild(Ui.Row(buy, sell,
            Ui.Button("Expand " + Ui.Money(b.UpgradeCost), () => Then(new UpgradeBuildingCommand(g.Tick, g.Me, id)),
                "Adds capacity (and wages) equal to the original works", p.Cash + p.CreditLimit < b.UpgradeCost),
            Ui.Button("Sell works", () => Then(new DemolishBuildingCommand(g.Tick, g.Me, id)),
                $"Recovers {g.Data.Scenario.DemolishRefundShare.ToDecimal():P0} of what you put in")));
        col.AddChild(InfoLink("works", "w" + id.ToString(CultureInfo.InvariantCulture), "Full accounts: method, costs, inputs and outputs"));
        box.AddChild(col);
        return box;
    }

    private Control BuildFirmHeader() =>
        Ui.Row(Ui.Button("＋ New trade route…", OpenRouteDialog, "Ship goods every month between your warehouses"));

    private void OpenRouteDialog() => OpenRoutePlanner(null, null, null);

    /// <summary>The route planner: a full sheet over the game like the Ledger (graphics mock route-planner-mock.png).</summary>
    private void OpenRoutePlanner(string? from, string? to, string? good)
    {
        if (_game is null) return;
        CloseOverlay();
        _inMenu = false;
        var dim = new ColorRect { Color = new Color("6b4a2e"), MouseFilter = MouseFilterEnum.Stop };
        dim.SetAnchorsPreset(LayoutPreset.FullRect);
        dim.OffsetTop = TopBarHeight;
        var frame = new PanelContainer();
        frame.AddThemeStyleboxOverride("panel", UiTheme.Box(new Color("3b3430"), new Color("2b2420"), 2, 2, 6, 6));
        frame.SetAnchorsPreset(LayoutPreset.FullRect);
        frame.OffsetLeft = 22; frame.OffsetRight = -22; frame.OffsetTop = 16; frame.OffsetBottom = -16;
        var page = new PanelContainer();
        page.AddThemeStyleboxOverride("panel", UiTheme.Box(UiTheme.Parchment, UiTheme.Rule, 1, 0, 28, 20));
        frame.AddChild(page);
        page.AddChild(_routeDialog);
        dim.AddChild(frame);
        AddChild(dim);
        _overlay = dim;
        _routeDialog.Reset(from ?? _city, to, good);
    }

    private void CloseRouteDialog()
    {
        if (_overlay != null && _routeDialog.GetParent() != null) _routeDialog.GetParent().RemoveChild(_routeDialog);
        CloseOverlay();
    }

    private const string StorageHint = "Upkeep of warehouses away from your works, and storage on goods held over your capacity. Sell, ship or enlarge to cut it.";
    private const string QuotedHint = "Each works’ output at the town price when made, less inputs, wages and running costs.";

    private void RefreshFirm()
    {
        var g = _game!;
        var p = g.Player;
        Ui.Clear(_firmBody);
        Control Accounts()
        {
            var acc = Ui.Column(4);
            void Line(string label, long amount, bool result = false, string? tip = null)
            {
                var value = Ui.Label((result && amount != 0) || amount < 0 ? Signed(amount) : Ui.Money(amount), 14,
                    result || amount < 0 ? Ui.ProfitColor(amount) : UiTheme.Ink);
                value.HorizontalAlignment = HorizontalAlignment.Right;
                var row = Ui.Row(Ui.Label(label, 14, result ? UiTheme.Ink : UiTheme.InkSoft, true), value);
                if (tip != null) row.TooltipText = tip;
                acc.AddChild(row);
            }
            Line("Sales", p.Sales);
            Line("Purchases", -p.Purchases);
            Line("Wages", -p.Wages);
            Line("Running costs", -p.ProductionCosts);
            Line("Carriage", -p.Carriage);
            Line("Warehousing", -p.Storage, tip: StorageHint);
            Line("Finance costs", -p.Interest);
            if (p.Insurance != 0) Line("Insurance, net of claims", -p.Insurance, true);
            Line("Operating profit", p.LastMonthProfit, true,
                $"Market fees of {Ui.Money(p.MarketFees)} are already included.");
            acc.AddChild(Ui.Rule());
            Line("Spent on building", -p.Investment);
            Line("Cash flow after building", p.LastMonthProfit - p.Investment, true,
                "Operating profit less investment in buildings, expansions and plots.");
            Line("Family", -p.Family, true, "Household expenses, gifts and marriage settlements, net of receipts.");
            Line("Land rent", p.Rent, true);
            if (p.WorksBridge is { } b)
            {
                acc.AddChild(Ui.Rule());
                acc.AddChild(Ui.Label("From works to operating profit", 16, Palette.Prussian, true));
                Line("Works, at quoted prices", b.WorksProfit, true, QuotedHint);
                Line(b.UnsoldAndTrading < 0 ? "Earlier stock sold, and trading" :
                    "Sales away from the quoted price, and trading", -b.UnsoldAndTrading, true);
                Line("Carriage", -b.Carriage);
                Line("Warehousing", -b.Storage, tip: StorageHint);
                Line("Finance and insurance", -b.Finance);
                if (b.Other != 0) Line("Other costs no works carries", -b.Other);
                Line("Operating profit", p.LastMonthProfit, true);
            }
            return acc;
        }
        long costs = p.Sales - p.LastMonthProfit;
        Folio.AddRow(_firmBody, "firm", "accounts", null, "Accounts, last month", "Operating costs and capital spending",
            new List<Folio.Figure>
            {
                new("Sales", Ui.Money(p.Sales)),
                new("Costs", Ui.Money(costs), costs > 0 ? UiTheme.Bad : null),
                new("Operating profit", (p.LastMonthProfit >= 0 ? "+" : "") + Ui.Money(p.LastMonthProfit), Ui.ProfitColor(p.LastMonthProfit)),
            },
            p.LastMonthProfit > 0 ? Folio.Verdict.Profitable : p.LastMonthProfit == 0 ? Folio.Verdict.Neutral : Folio.Verdict.LossMaking, null,
            Accounts, RefreshFirm);
        if (p.CreditLimit > 0 || p.Cash < 0)
        {
            long drawn = Math.Max(0, -p.Cash);
            var cl = Ui.Label(drawn == 0
                ? $"Credit line {Ui.Money(p.CreditLimit)}, undrawn."
                : $"Credit line {Ui.Money(p.CreditLimit)}: {Ui.Money(drawn)} drawn, {Ui.Money(Math.Max(0, p.CreditLimit - drawn))} left.",
                13, drawn > p.CreditLimit ? UiTheme.Bad : UiTheme.InkSoft, true);
            cl.TooltipText = "Trade credit from your suppliers plus any overdraft you have arranged with a bank. Purchases and building can use it. A panic can cut it overnight. Going beyond the line for six months means bankruptcy. Banks, bills, mortgages and partners: Ledger, Loans.";
            cl.MouseFilter = Control.MouseFilterEnum.Pass;
            _firmBody.AddChild(cl);
        }
        if (p.SpanOfControl > 0)
        {
            int hired = Math.Max(0, p.Establishments - p.SpanOfControl);
            string mgmt = hired == 0
                ? $"Family-run: {p.Establishments} of {p.SpanOfControl} works and routes the family can oversee itself."
                : $"{hired} works or routes run by hired managers. They draw salaries and lose {p.AgencyLossPermille / 10.0:0.#}% of output; the loss grows as the firm grows.";
            var ml = Ui.Label(mgmt, 13, hired == 0 ? UiTheme.InkSoft : UiTheme.Bad, true);
            ml.TooltipText = "Span of control: a family oversees a few establishments itself. Beyond that, hired managers shirk and goods go astray. Family members with know-how will widen the span.";
            ml.MouseFilter = Control.MouseFilterEnum.Pass;
            _firmBody.AddChild(ml);
        }

        _firmBody.AddChild(Ui.Rule());
        AddWorksPanel(_firmBody); // lean rows, expand in place (WorksPanel.cs; approved mock)

        _firmBody.AddChild(Ui.Rule());
        _firmBody.AddChild(Ui.Heading("Trade routes"));
        var routes = g.Snap.Routes.Where(r => r.Firm == g.Me).ToList();
        if (routes.Count == 0) _firmBody.AddChild(Ui.Label("None. Routes move goods every month between your warehouses; they can buy at the start and sell on arrival.", 13, UiTheme.InkSoft, true));
        foreach (var r in routes)
        {
            var good = g.Good(r.Good);
            string flags = (r.BuyAtOrigin ? "Buys at the origin. " : "") + (r.SellAtDestination ? "Sells on arrival. " : "")
                + (r.LossPermille > 0 ? $"About {r.LossPermille / 10.0:0.#}% of cargoes are lost at sea. " : "") + (r.Insured ? "Insured. " : "");
            long id = r.Id;
            var rr = r;
            var verdict = r.ClosedBecause != null || r.ShippedLastMonth == 0 ? Folio.Verdict.LossMaking : Folio.Verdict.Neutral;
            Folio.AddRow(_firmBody, "routes", r.Id.ToString(CultureInfo.InvariantCulture), null,
                $"{g.City(r.From).Name} → {g.City(r.To).Name}: {good.Name.ToLowerInvariant()}",
                r.ClosedBecause != null ? $"Suspended: {r.ClosedBecause}" : "",
                new List<Folio.Figure>
                {
                    new("Planned / month", $"{Ui.Qty(r.QuantityPerMonth)} {good.Unit}"),
                    new("Shipped last month", Ui.Qty(r.ShippedLastMonth), r.ShippedLastMonth == 0 ? UiTheme.Bad : null),
                    new("On the way", Ui.Days(r.LagDays)),
                },
                verdict, r.ClosedBecause != null ? "SUSPENDED" : r.ShippedLastMonth == 0 ? "IDLE" : null, () =>
                {
                    var f = Ui.Column(8);
                    f.AddChild(Ui.Label($"{flags}Carriage {Ui.Money(rr.CarriagePerUnitFarthings)} per {good.Unit}. Path: {string.Join(" → ", rr.Path.Select(c => g.City(c).Name))}.", 14, null, true));
                    f.AddChild(Ui.Row(Ui.Button("Cancel this route", () => g.Do(new DeleteRouteCommand(g.Tick, g.Me, id)), "Stops new shipments; cargo already afloat still arrives")));
                    return f;
                }, RefreshFirm);
        }

        _firmBody.AddChild(Ui.Rule());
        var stock = new List<(IRGuild.Sim.Data.Good good, Control row)>();
        _firmBody.AddChild(Ui.Heading("Warehouses"));
        var offers = p.OnOffer ?? Array.Empty<OfferSnapshot>();
        if (p.Inventory.Count == 0 && offers.Count == 0) _firmBody.AddChild(Ui.Label("Empty.", 13, UiTheme.InkSoft));
        foreach (var offer in offers.OrderBy(o => o.City).ThenBy(o => o.Good))
        {
            var good = g.Good(offer.Good);
            _firmBody.AddChild(Ui.Label($"On offer at {g.City(offer.City).Name} · {good.Name}  {Ui.Qty(offer.Quantity)} {good.Unit}", 14, UiTheme.InkSoft, true));
        }
        foreach (var inv in p.Inventory.OrderBy(i => i.City))
        {
            var good = g.Good(inv.Good);
            bool market = g.Market(inv.City, inv.Good).Status == GoodStatus.Active;
            string city = inv.City, gid = inv.Good;
            long q = inv.Quantity;
            stock.Add((good, Ui.Row(
                Ui.Label($"{g.City(inv.City).Name}: {Ui.Qty(inv.Quantity)} {good.Unit} {good.Name.ToLowerInvariant()}", 14),
                market ? Ui.Button("Sell all here (" + Ui.Money(g.Sim.QuoteSellNow(city, gid, q)) + ")", () => g.Do(new SellCommand(g.Tick, g.Me, city, gid, q)))
                       : Ui.Label("no trade here", 12, UiTheme.InkSoft))));
        }
        foreach (var (rows, item) in g.Sectors.Goods(_firmBody, "firm-stock", stock, x => x.good)) rows.AddChild(item.row);
    }

    /// <summary>The session the static status/output helpers read (set on every refresh).</summary>
    private static GameSession? _statusGame;

    /// <summary>A works' status; when it is short of inputs, names which ones and whether they can be bought in the town.</summary>
    private static string StatusText(BuildingSnapshot b)
    {
        var g = _statusGame;
        if (b.StaffPercent == 0) return "Stood down";
        if (b.Status != "NoInputs" || g is null || b.Firm != g.Me) return StatusText(b.Status);
        var d = g.Data;
        var r = d.Recipes[d.BuildingTypes[d.BuildingTypeIndex(b.Type)].Recipe];
        var shortOf = new List<string>();
        foreach (var i in r.Inputs)
        {
            var good = d.Goods[i.Good];
            if (g.Holding(b.City, good.Id) >= i.Quantity) continue;
            var m = g.Market(b.City, good.Id);
            shortOf.Add(good.Name.ToLowerInvariant() + (!m.HasMarket ? " (none to buy here)" : !b.AutoBuyInputs ? " (buying is off)" : m.Stock < i.Quantity ? " (sold out here)" : " (too dear here)"));
        }
        return shortOf.Count == 0 ? StatusText(b.Status) : "Idle: short of " + string.Join(", ", shortOf);
    }

    private static string StatusText(string s) => s switch
    {
        "Unstaffed" => "Stood down",
        "Working" => "Working",
        "NoInputs" => "Idle: no inputs in the warehouse",
        "Unprofitable" => "Idle: doesn't pay at local prices",
        "NoCash" => "Idle: no cash for wages and materials",
        _ => s,
    };

    // ───────────────────────── Markets tab ─────────────────────────

    private OptionButton _marketPicker = null!;

    private Control BuildMarketsHeader()
    {
        _marketPicker = new OptionButton();
        _marketPicker.ItemSelected += i =>
        {
            _chartGood = _game!.Data.Goods[_marketPicker.GetItemId((int)i)].Id;
            RefreshMarkets();
        };
        return Ui.Row(Ui.Label("Price history of", 14), _marketPicker);
    }

    private void RefreshMarkets()
    {
        var g = _game!;
        Ui.Clear(_marketsBody);
        var goods = new GoodsList(g, GoodsView.Markets);
        _marketPicker.Clear();
        if (goods.Items.Count == 0)
        {
            goods.AddToggle(_marketsBody, RefreshMarkets);
            return;
        }
        int selected = Math.Max(0, goods.Items.FindIndex(gd => gd.Id == _chartGood));
        _chartGood = goods.Items[selected].Id;
        g.Sectors.PickList(_marketPicker, goods.Items.Select(x => (x.Index, x.Name, x.Sector, SectorGuide.Stage(x))), goods.Items[selected].Index);
        var chart = new PriceChart { PricePatterns = true, SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 260), Title = g.Good(_chartGood).Name + " price, per " + Ui.PerUnit(g.Good(_chartGood)), Format = v => Ui.Money(v * Ui.Lot(g.Good(_chartGood))) };
        var ink = g.Sectors.Ink(g.Good(_chartGood).Sector);
        bool abroad = g.OverseasOpen;
        foreach (var c in g.Snap.Cities)
        {
            if (g.Market(c.Id, _chartGood).Status != GoodStatus.Active || !g.HasAgency(c.Id)) continue;
            chart.Series.Add((Short(c.Name), ink, g.PriceHistory[c.Id + "/" + _chartGood]));
        }
        if (chart.Series.Count > 0) _marketsBody.AddChild(chart);
        else { chart.QueueFree(); _marketsBody.AddChild(Ui.Label("No trade here", 14, UiTheme.InkSoft)); }
        _marketsBody.AddChild(Ui.Button("Open the Price-Current (every good, every town)", () => ShowPriceBook(_chartGood)));
        _marketsBody.AddChild(Ui.Label("Where each good is cheapest and dearest (× normal price). Click a good for every town."
            + (abroad ? "" : " Ports abroad show only where you keep an agency (open one in Intelligence › Overseas)."), 13, UiTheme.InkSoft, true));
        foreach (var (rows, gd) in g.Sectors.Goods(_marketsBody, "markets", goods.Items, x => x))
        {
            var quotes = g.Snap.Cities.Where(c => g.Market(c.Id, gd.Id).Status == GoodStatus.Active && g.HasAgency(c.Id))
                .Select(c => (c, p: g.Market(c.Id, gd.Id).PriceFarthings)).OrderBy(x => x.p).ToList();
            if (quotes.Count == 0)
            {
                rows.AddChild(Ui.Label($"{gd.Name} · no trade here", 15, UiTheme.InkSoft, true));
                continue;
            }
            var lo = quotes[0];
            var hi = quotes[^1];
            double spread = hi.p / (double)Math.Max(1, lo.p);
            string Rel(long p) => "×" + (p / (double)Math.Max(1, gd.BasePriceFarthings)).ToString("0.00", CultureInfo.InvariantCulture);
            var gid = gd.Id;
            Folio.AddRow(rows, "markets", gd.Id, GoodIcon(gd.Id), gd.Name, "",
                new List<Folio.Figure>
                {
                    new("Cheapest", $"{lo.c.Name} {Rel(lo.p)}"),
                    new("Dearest", $"{hi.c.Name} {Rel(hi.p)}"),
                    new("Spread", "×" + spread.ToString("0.00", CultureInfo.InvariantCulture), null, "Dearest price ÷ cheapest, before carriage and risk"),
                },
                spread >= 1.5 ? Folio.Verdict.Profitable : spread >= 1.2 ? Folio.Verdict.Marginal : Folio.Verdict.Neutral,
                spread >= 1.5 ? "WIDE GAP" : spread >= 1.2 ? "GAP" : null, () =>
                {
                    var grid = new GridContainer { Columns = 3 };
                    grid.AddThemeConstantOverride("h_separation", 18);
                    foreach (var (c, p) in quotes)
                    {
                        grid.AddChild(Ui.Label(c.Name + (c.Abroad ? $" ({c.Region})" : ""), 14));
                        grid.AddChild(Ui.Label(Ui.UnitPrice(p, gd), 14));
                        grid.AddChild(Ui.RelPrice(p, gd.BasePriceFarthings));
                    }
                    var f = Ui.Column(6);
                    f.AddChild(InfoLink("goods", gid, "Trends and outlook"));
                    f.AddChild(grid);
                    f.AddChild(Ui.Label("Carriage and, overseas, the risk of loss eat into any gap: check a route's net before you commit.", 12, UiTheme.InkSoft, true));
                    return f;
                }, RefreshMarkets, link: "good:" + gd.Id);
        }
        goods.AddToggle(_marketsBody, RefreshMarkets);
    }

    // ───────────────────────── Rivals tab ─────────────────────────

    private void RefreshRivals()
    {
        var g = _game!;
        Ui.Clear(_rivalsBody);
        var chart = new PriceChart { SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 240), Title = "Net worth", Format = Ui.Money, Window = 240 };
        int i = 0;
        foreach (var f in g.Snap.Firms)
            chart.Series.Add((g.IsMe(f) ? "You" : f.Name, HouseColours.For(g, f.Id) ?? (g.IsMe(f) ? UiTheme.Gold : UiTheme.CityPalette[i++ % UiTheme.CityPalette.Length]), g.NetWorthHistory[f.Id]));
        _rivalsBody.AddChild(chart);
        foreach (var f in g.Snap.Firms.OrderByDescending(f => f.NetWorth))
        {
            var works = g.Snap.Buildings.Where(b => b.Firm == f.Id).ToList();
            var main = works.GroupBy(b => b.Type).OrderByDescending(x => x.Count()).ThenBy(x => x.Key).FirstOrDefault();
            string trade = main is null ? (g.Snap.Routes.Any(r => r.Firm == f.Id) ? "Trading" : "No works yet") : $"Mainly {BuildingName(main.Key).ToLowerInvariant()}s";
            var ff = f;
            Folio.AddRow(_rivalsBody, "rivals", f.Id, HouseColours.Arms(g, f.Id), (g.IsMe(f) ? "You" : f.Name) + (f.Bankrupt ? " (bankrupt)" : ""), trade,
                new List<Folio.Figure>
                {
                    new("Net worth", Ui.Money(f.NetWorth), g.IsMe(f) ? UiTheme.Gold : null),
                    new("Last month", (f.LastMonthProfit >= 0 ? "+" : "") + Ui.Money(f.LastMonthProfit), Ui.ProfitColor(f.LastMonthProfit)),
                    new("Works", works.Count.ToString(CultureInfo.InvariantCulture)),
                },
                f.Bankrupt ? Folio.Verdict.LossMaking : Folio.Verdict.Neutral, f.Bankrupt ? "BANKRUPT" : null, () =>
                {
                    var c = Ui.Column(4);
                    c.AddChild(InfoLink("houses", ff.Id, "Full dossier"));
                    c.AddChild(Ui.Label($"Cash {Ui.Money(ff.Cash)}.", 14));
                    foreach (var town in works.GroupBy(b => b.City).OrderBy(x => x.Key))
                        c.AddChild(Ui.Label($"{g.City(town.Key).Name}: " + string.Join(", ", town.GroupBy(b => b.Type).Select(t =>
                            $"{BuildingName(t.Key)}{(t.Count() > 1 ? " ×" + t.Count() : "")}")), 14, null, true));
                    int routes = g.Snap.Routes.Count(r => r.Firm == ff.Id);
                    if (routes > 0) c.AddChild(Ui.Label($"{routes} standing trade routes.", 14, UiTheme.InkSoft));
                    return c;
                }, RefreshRivals, link: "house:" + f.Id);
        }
    }

    // ───────────────────────── Guide & game over ─────────────────────────

    private static void BuildGuide(VBoxContainer body)
    {
        void P(string t) => body.AddChild(Ui.Label(t, 14, null, true));
        void H(string t) => body.AddChild(Ui.Label(t, 17));
        H("The goal");
        P("Grow your family firm's net worth (cash + goods at what they'd fetch + half the cost of your works). Rival houses are doing the same. If your cash stays below zero for six months, you are bankrupt.");
        H("Time");
        P("Time runs in days. Works produce weekly, goods sell day by day, and market prices are posted (and your accounts closed) at the end of each four-week month. The game starts paused: use the buttons at the top (or Space) to run time, or step a week or a month. Orders you give take effect at once.");
        H("Towns and markets");
        P("Click a town on the map. Its market lists every good traded there with today's price and how it compares with normal (×1.00). Prices answer to stock: buy a lot and the price rises as you go; dump a lot and it falls. There is also a small merchant's margin on every deal, so buying and selling in the same place loses money.");
        H("Works");
        P("Under 'Build here', put up farms, coal pits, mines, mills and workshops. Mines and farms need local deposits. Each works pays wages every month, buys its inputs in the town (if ticked) and sells its output there (if ticked). The estimate shows the monthly profit at today's prices.");
        H("Supply chains and shipping");
        P("The money is in moving goods from where they're cheap to where they're dear, and in turning cheap inputs into dear outputs. Use 'Your firm' → 'New trade route' to ship goods every month between your warehouses, optionally buying at the start and selling on arrival. Roads are dear and slow, rivers, canals and the coast are cheap. Example chain: import raw cotton at Liverpool → ship to a spinning mill in Manchester → weave cloth → sell in London.");
        P("Overseas: five foreign ports sit on the map's edges (the American South and New York, Hamburg, Bombay, Canton). Ship there from Liverpool or London with a trade route. Voyages take weeks, some cargoes are lost at sea (far more in wartime), and you can insure each cargo for a premium. The East India Company keeps India closed to private traders until 1814 and China until 1834; a route over a closed sea waits until it opens.");
        H("Tips");
        P("Untick 'Sell output here' on a works whose town is glutted, and route the output somewhere dearer instead. Watch the Markets tab for red (dear) prices. Don't spend your last pound on a building: wages are due every month.");
        H("About this build");
        P("A playable prototype: supply chains, credit, overseas trade and Parliament's Acts are in; family and marriage, technology vintages and fuller politics are being built. Numbers are still being calibrated to history, so treat them as indicative.");
    }

    private void ShowGameOver()
    {
        var g = _game!;
        _speed = 0;
        var col = Ui.Column(10);
        bool bust = g.Player.Bankrupt;
        col.AddChild(Ui.Label(bust ? "Bankrupt" : "The end of an era", 30));
        col.AddChild(Ui.Label(bust ? $"Your creditors closed the firm in {Ui.MonthName(g.Snap.Month)} {g.Snap.Year}."
            : $"You reached {g.Snap.Year}. Your house is worth {Ui.Money(g.Player.NetWorth)}.", 16, null, true));
        int rank = g.Snap.Firms.OrderByDescending(f => f.NetWorth).ToList().FindIndex(f => g.IsMe(f)) + 1;
        col.AddChild(Ui.Label($"You ranked {rank} of {g.Snap.Firms.Count} houses by net worth.", 15));
        col.AddChild(Ui.Button("New game", () => { CloseOverlay(); foreach (var c in GetChildren().Skip(1)) c.QueueFree(); _game = null; ShowStartScreen(); }));
        ShowOverlay(col, 520);
    }
}
