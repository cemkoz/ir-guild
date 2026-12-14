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
    private string _chartGood = "cotton_cloth";

    private MapView _map = null!;
    private CityView _cityView = null!;
    private TabContainer _tabs = null!;
    private HBoxContainer _townTabs = null!;
    private (string City, string Tab)? _displayedTownPage;
    private (string City, string Plot)? _buildSite;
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
    private const int TopBarHeight = 72, StripHeight = 46, CardWidth = 680, CardMargin = 12;
    private string _latestEvent = "";
    private Label _netStatus = null!;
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
            // A requested build preview belongs to this one launch plot only.
            string? preview = null;
            if (_args.TryGetValue("open", out var open) && open.Split(':') is [var list, var row])
            {
                if (list == "build") preview = row;
                else if (list == "market") _expandedMarket.Add((_city, row));
                else if (list == "works" && _args.GetValueOrDefault("towntab") == "works" && int.TryParse(row, out int localIndex) && localIndex >= 0
                    && _game!.Snap.Buildings.Where(b => b.Firm == _game.Me && b.City == _city).ElementAtOrDefault(localIndex) is { } local)
                    SelectWorks(local.Id); // --towntab works --open works:0
                else Folio.Open(list, row);
            }
            if (_args.TryGetValue("plot", out var plot))
            {
                // --plot mine: the plot of your first works in this town (crash repro and screenshots)
                if (plot == "mine") plot = _game!.Snap.Buildings.FirstOrDefault(b => b.City == _city && b.Firm == _game.Me)?.Plot ?? plot;
                OpenPlot(plot, _game!.Snap.Buildings.FirstOrDefault(b => b.City == _city && b.Plot == plot), preview);
            }
            if (_args.TryGetValue("tab", out var tab)) _tabs.CurrentTab = new[] { "city", "firm", "markets", "rivals", "parliament", "family", "guide" }.ToList().IndexOf(tab);
            if (_args.ContainsKey("open")) Refresh();
            // --works N (0-based) or --works idle: open that row of Your works on the Firm tab (screenshots)
            if (_args.TryGetValue("works", out var wk))
            {
                var mineW = _game!.Snap.Buildings.Where(b => b.Firm == _game.Me).ToList();
                var pick = wk == "idle" ? mineW.FirstOrDefault(b => b.Status != "Working") ?? mineW.FirstOrDefault()
                    : int.TryParse(wk, out int wi) && wi >= 0 && wi < mineW.Count ? mineW[wi] : null;
                if (pick != null) { SelectPage(1); SelectWorks(pick.Id); Refresh(); }
            }
            if (_args.TryGetValue("compendium", out var cp)) Compendium.Open(this, cp);
            if (_args.TryGetValue("pricebook", out var pb)) ShowPriceBook(pb);
            if (_args.TryGetValue("pin", out var pinGood)) _pinnedGood = pinGood;
            if (_args.ContainsKey("dock")) ToggleDock();
            if (_args.TryGetValue("save", out var sv)) GD.Print($"saved {SaveGame.Save(_game!, sv)} tick={_game!.Sim.Tick} hash={_game.Sim.StateHash()}");
            if (_args.ContainsKey("parliament")) OpenParliament();
            if (_args.ContainsKey("press")) OpenPress();
            if (_args.ContainsKey("dispatches")) ToggleLedger();
            if (_args.TryGetValue("ledger", out var lg)) ShowLedger(lg.Split(':')[0], lg.Contains(':') ? lg.Split(':')[1] : null);
            if (_args.TryGetValue("mode", out var mode) && int.TryParse(mode, out int lens) && lens is >= 1 and <= 7) SetMapMode(lens);
            if (_args.TryGetValue("supply", out var request) && request.Split(':') is [var dest, var input, var units] && long.TryParse(units, out long qty)) OpenSupplyPlanner(dest, input, qty);
            if (_args.TryGetValue("route", out var rt) && rt.Split(':') is var rp && rp.Length >= 1)   // headless check: --route from[:to[:good]]
                OpenRoutePlanner(string.IsNullOrEmpty(rp[0]) ? null : rp[0], rp.Length > 1 && rp[1] != "" ? rp[1] : null, rp.Length > 2 ? rp[2] : null);
            if (_args.TryGetValue("demo-orders", out var dOrd)) { DemoOrders(dOrd); _game!.AdvanceDays(16); }
            if (_args.TryGetValue("demo-offer", out var dOff)) DemoOffer(dOff);
            if (_args.TryGetValue("warehouse", out var wh)) OpenWarehouse(wh);
            if (_args.TryGetValue("selling", out var sd)) OpenSellingDesk(sd == "" || sd == "all" ? null : sd);   // --selling good|all   // headless check: --warehouse city
            if (_args.TryGetValue("logistics", out var lgm)) { _logisticsLast = lgm == "last"; OpenLogisticsMap(); }   // --logistics [last]
            if (_args.TryGetValue("order", out var ord) && ord.Split(':') is var op)   // --order city[:keep|send|offer|buy|<id>]
                OpenOrderBuilder(op[0], op.Length > 1 && long.TryParse(op[1], out var oid) ? oid : null, op.Length > 1 && !long.TryParse(op[1], out _) ? op[1] : null);
            if (_args.TryGetValue("towntab", out var tt))
            {
                _townTab = tt;
                SelectPage(0);
            }
            // --estate mine|<familyId>: the house screen; --seats: Family tab on the country seats list
            if (_args.TryGetValue("estate", out var es)) ShowEstate(es == "mine" ? _game!.Snap.Families?.FirstOrDefault(f => f.Firm == _game.Me)?.Id ?? "" : es);
            // --found city:type opens the Found… sheet (Civic.cs); --civic service opens that gauge on Growth
            if (_args.TryGetValue("civic", out var cv)) { _civicService = cv; Refresh(); }
            if (_args.TryGetValue("found", out var fo) && fo.Split(':') is { Length: 2 } fp
                && _game!.Snap.Cities.FirstOrDefault(x => x.Id == fp[0])?.Growth?.Civic?.Found.FirstOrDefault(o => o.Type == fp[1]) is { } fopt) ShowFoundSheet(fp[0], fopt);
            if (_args.ContainsKey("seats")) { _familySeats = true; _tabs.CurrentTab = 5; Refresh(); }
            if (_args.TryGetValue("knowhow", out var industry)) OpenKnowHow(industry);
            if (_args.ContainsKey("managers")) OpenManagers();
            if (_args.TryGetValue("hire", out var town))
                OpenHiring(_game!.Snap.Cities.Any(c => c.Id == town) ? town : _city, preview);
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
        foreach (var t in new[] { "market", "industry", "works", "routes", "growth" }) views.Add((0, t));
        for (int i = 1; i < _tabs.GetTabCount(); i++) views.Add((i, ""));
        if (_ovWait++ < 4) return;
        _ovWait = 0;
        if (_ovStep > 0)
        {
            var (pt, ptown) = views[_ovStep - 1];
            foreach (var sc in FindAll<ScrollContainer>(_card))
                if (sc.IsVisibleInTree() && sc.GetChildCount() > 0 && (sc.GetHScrollBar().Visible ||
                    sc.GetChild<Control>(0).GetCombinedMinimumSize().X > sc.Size.X - sc.GetVScrollBar().Size.X + 1))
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
        if (_overlay != null && IsInstanceValid(_routeDialog) && _overlay.IsAncestorOf(_routeDialog))
        {
            _routeDialog.Visible = false;
            _routeDialog.Reparent(_card.GetParent(), false);
        }
        _overlay?.QueueFree();
        _overlay = null;
        _routeReturn = null;
        ResumeUnreadNotices();
    }

    // ───────────────────────── Game layout ─────────────────────────

    private void StartGame(string start, ulong seed) => StartGame(new GameSession(start, seed));

    private void StartGame(GameSession session)
    {
        foreach (var child in GetChildren().Skip(1)) child.QueueFree(); // keep background
        _overlay = null;
        _ready = _mapClickArmed = false;
        _buildSite = null;
        ClearHiring();
        _waitingForHire = null;
        _managersOpen = _showPayroll = false;
        _assignExpert = _dismissExpert = null;
        ResetKnowHow();
        _displayedTownPage = null;
        _routeReturn = null;
        _speedButtons.Clear();
        _game = session;
        _marketLots.Clear();
        _expandedMarket.Clear();
        _dispatchesSeenTick = -1;
        _clientDispatches.Clear();
        _activeWorksWarnings.Clear();
        _surveyYear = 0;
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
        stage.OffsetLeft = RailWidth;
        stage.OffsetTop = TopBarHeight;
        stage.OffsetBottom = -StripHeight;
        root.AddChild(stage);
        _map = new MapView { Lens = 1, MouseFilter = MouseFilterEnum.Stop, InsetRight = CardWidth + 2 * CardMargin };
        _map.SetAnchorsPreset(LayoutPreset.FullRect);
        _map.Bind(_game);
        _map.Select(_city);
        _map.SeatClicked += ShowEstate;   // country seats (MapSeats.cs / EstateScreen.cs)
        _map.CityClicked += id => { if (_mapMode == 3) { _map.Select(_city); ShowPriceBook(_chartGood, id); return; } if (id == _city && _mapClickArmed && !_game!.CitySnap(id).Abroad) EnterCity(id); else SelectCity(id); _mapClickArmed = true; }; // one click: the town card; a second: the plan
        stage.AddChild(_map);
        _cityView = new CityView { Visible = false, InsetRight = CardWidth + 2 * CardMargin };
        _cityView.SetAnchorsPreset(LayoutPreset.FullRect);
        _cityView.Bind(_game);
        _cityView.BackRequested += LeaveCity;
        _cityView.PlotClicked += (plot, building) => OpenPlot(plot, building);
        _cityView.CivicClicked += OnCivicClicked;
        stage.AddChild(_cityView);
        stage.AddChild(MakeMapStrip());
        root.AddChild(MakeRail());

        var top = BuildTopBar();
        top.SetAnchorsPreset(LayoutPreset.TopWide);
        top.CustomMinimumSize = new Vector2(0, TopBarHeight);
        root.AddChild(top);

        root.AddChild(BuildPriceCurrent());


        // Dispatches: the event log, opened from the top bar or the strip, above the strip on the left.
        _dispatches = new PanelContainer { Visible = false };
        _dispatches.AddThemeStyleboxOverride("panel", UiTheme.Box(UiTheme.Parchment, UiTheme.Rule, 1, 2, 14, 10));
        _dispatches.SetAnchorsPreset(LayoutPreset.BottomLeft);
        _dispatches.OffsetLeft = RailWidth + CardMargin;
        _dispatches.OffsetRight = RailWidth + CardMargin + 640;
        _dispatches.OffsetBottom = -StripHeight - CardMargin;
        _dispatches.OffsetTop = -StripHeight - CardMargin - 300;
        var dcol = Ui.Column(6);
        dcol.AddChild(Ui.Row(Ui.Heading("Dispatches"), new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill }, Ui.Button("Newspapers", () => ReadPaper()), InfoLink("dispatches", null, "All"), Ui.Button("Close", ToggleLedger)));
        _log = new RichTextLabel { BbcodeEnabled = true, ScrollFollowing = false, SizeFlagsVertical = SizeFlags.ExpandFill };
        _log.MetaClicked += value =>
        {
            if (value.AsString().Split(':', 2) is not [var kind, var number] || !long.TryParse(number, out var id)) return;
            if (kind == "works")
            {
                if (_game == null || !_game.Snap.Buildings.Any(b => b.Id == id && b.Firm == _game.Me)) return;
                _dispatches.Visible = false;
                InspectWorks(id);
            }
            else ReadPaper(kind, id);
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
        var cardStack = Ui.Column(4);
        cardStack.AddChild(MakeContext());
        _card.AddChild(cardStack);
        _tabs = new TabContainer { TabsVisible = false, SizeFlagsVertical = SizeFlags.ExpandFill, ClipContents = true, ClipTabs = true };
        _tabs.TabChanged += _ =>
        {
            if (!_ready) return;
            if (_tabs.CurrentTab != 5) ResetKnowHow();
            ShowCardTabs();
            Refresh();
        };
        cardStack.AddChild(_tabs);
        _buildCard = new VBoxContainer { Visible = false, SizeFlagsVertical = SizeFlags.ExpandFill };
        cardStack.AddChild(_buildCard);
        root.AddChild(_card);
        root.AddChild(BuildDock());

        _townTabs = MakeTownTabs();
        _cityBody = AddTab("Town", _townTabs);
        _cityBody.VisibilityChanged += SyncCivicSites;
        _firmBody = AddTab("Firm", null);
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
        _routeDialog.Visible = false;
        root.AddChild(_routeDialog);
        _debate = new DebateOverlay();
        _debate.Closed += () => Refresh();
        AddChild(_debate);
        _tabs.CurrentTab = 1;
        SelectWorks(-1);
        _ready = true;
        SetMapMode(1);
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
        var scroll = Ui.Scroll(inner);
        scroll.HorizontalScrollMode = ScrollContainer.ScrollMode.ShowNever;
        scroll.VerticalScrollMode = ScrollContainer.ScrollMode.Reserve;
        col.AddChild(scroll);
        _tabs.AddChild(Ui.Pad(col, 8));
        _tabs.SetTabTitle(_tabs.GetTabCount() - 1, title);
        return body;
    }

    private Control BuildTopBar()
    {
        // _mock_hud: crest · House · Treasury | date · speed | Ledger · Dispatches · Compendium · ⚙
        var bar = new PanelContainer();
        bar.AddThemeStyleboxOverride("panel", UiTheme.Box(Whistle.On ? Palette.PaperLight : UiTheme.ParchmentDark, UiTheme.Rule, 1, 0, 16, 6));
        Whistle.Rule(bar,true);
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
        _house = Ui.Label("", 17, Palette.Prussian);
        _house.ClipText = true;
        _house.CustomMinimumSize = new Vector2(110, 0);
        _house.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _house.MouseFilter = MouseFilterEnum.Stop;
        _house.GuiInput += ev => { if (ev is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } && _overlay == null) SelectPage(1); };
        _house.MouseDefaultCursorShape = CursorShape.PointingHand;
        if (_game?.Net != null)
        {
            var identity = Ui.Column(0);
            identity.CustomMinimumSize = new Vector2(192, 0);
            identity.AddChild(_house);
            _netStatus = Ui.Label("", 12);
            _netStatus.ClipText = true;
            identity.AddChild(_netStatus);
            row.AddChild(identity);
        }
        else row.AddChild(_house);
        Label Account(string title, Action open, int min)
        {
            row.AddChild(new VSeparator());
            var group = Ui.Column(0);
            group.MouseFilter = MouseFilterEnum.Stop;
            group.MouseDefaultCursorShape = CursorShape.PointingHand;
            group.AccessibilityName = title.TrimEnd(' ', '›');
            group.FocusMode = FocusModeEnum.All;
            group.GuiInput += ev =>
            {
                if (ev is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }
                    && !ev.IsActionPressed("ui_accept")) return;
                group.AcceptEvent();
                open();
            };
            group.AddChild(Ui.Caps(title, 11, Palette.Prussian));
            var value = Ui.Label("", 16);
            value.ClipText = true;
            value.AddThemeFontOverride("font", Widgets.Kit.Sans);
            value.AddThemeFontSizeOverride("font_size", Ui.Scale(15));
            value.CustomMinimumSize = new Vector2(min, 0);
            group.FocusEntered += () => value.AddThemeStyleboxOverride("normal", UiTheme.Box(new Color("f7efd9"), Palette.Prussian, 1, 0, 0, 0));
            group.FocusExited += () => value.RemoveThemeStyleboxOverride("normal");
            group.AddChild(value);
            row.AddChild(group);
            return value;
        }
        _cash = Account("Treasury ›", () => ShowLedger("loans", "tc"), 131);
        _profit = Account("Last month ›", () => ShowLedger("accounts", "profit"), 119);
        _netWorth = Account("Net worth ›", () => ShowLedger("accounts", "networth"), 134);
        _creditRisk = Ui.Button("", () => ShowLedger("loans", "tc"));
        _creditRisk.AddThemeFontSizeOverride("font_size", Ui.Scale(11));
        _creditRisk.AddThemeColorOverride("font_color", UiTheme.Bad);
        _creditRisk.Visible = false;
        row.AddChild(_creditRisk);
        _date = Ui.Label("", 16);
        _date.CustomMinimumSize = new Vector2(135, 0);
        _date.HorizontalAlignment = HorizontalAlignment.Center;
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
            b.CustomMinimumSize = new Vector2(37, 40);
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
        _dispatchBtn = Ui.Button("", ToggleLedger, "News of your house and its rivals");
        _dispatchBtn.Icon = Widgets.Kit.Icon("newspaper");
        _dispatchBtn.ExpandIcon = true;
        _dispatchBtn.CustomMinimumSize = new Vector2(64, 40);
        row.AddChild(_dispatchBtn);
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
        if (_game is null || e is not InputEventKey { Pressed: true, Echo: false } k || k.CtrlPressed || k.AltPressed || k.MetaPressed) return;
        if (k.Keycode == Key.Escape) BackToContext();
        else if (GetViewport().GuiGetFocusOwner() is LineEdit or TextEdit) return;
        else if (k.Keycode == Key.Space && GetViewport().GuiGetFocusOwner() is not BaseButton) SetSpeed(_speed == 0 ? 2 : 0);
        else if ((k.Keycode == Key.L && _ledgerOpen) || (k.Keycode == Key.P && _overlay is ParliamentScreen)) CloseOverlay();
        else if (_overlay != null || _game.GameOver) return;
        else if (k.Keycode >= Key.Key1 && k.Keycode <= Key.Key7) SetMapMode((int)k.Keycode - (int)Key.Key0);
        else switch (k.Keycode)
        {
            case Key.L: ShowLedger(); break;
            case Key.P: OpenParliament(); break;
            case Key.M: ShowPriceBook(); break;
            case Key.G: ShowLedger("routes"); break;
            case Key.H: _familySeats = false; SelectPage(5); break;
            case Key.F: SelectPage(1); break;
            default: return;
        }
        GetViewport().SetInputAsHandled();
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
        if (_dispatches.Visible) { _dispatchesSeenTick = _game!.Tick; if (_dock.Visible) ToggleDock(); }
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
        row.AddChild(Ui.Label("NET WORTH · 2 YR", 11, UiTheme.InkSoft));
        _spark = new Sparkline { CustomMinimumSize = new Vector2(130, 26) };
        row.AddChild(_spark);
        _stripCash = Ui.Label("", 15);
        _stripCash.CustomMinimumSize = new Vector2(154, 0);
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
        ClearHiring();
        var site = _buildSite;
        _buildSite = null;
        _cityView?.SetPreview(null, null);
        _buildCard.Visible = false;
        _tabs.Visible = true;
        if (!_ready) return;
        SyncContext();
        // A successful build on the vacant site opens that works. Backing out restores the previous page.
        if (site is { } built && built.City == _city && _game is { } g
            && g.Snap.Buildings.FirstOrDefault(b => b.City == built.City && b.Plot == built.Plot && b.Firm == g.Me) is { } placed)
            InspectWorks(placed.Id);
    }

    private void ShowBuildCard(Control content)
    {
        Ui.Clear(_buildCard);
        _buildCard.AddChild(content);
        _tabs.Visible = false;
        _buildCard.Visible = true;
        SyncContext();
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
        SelectPage(0);
    }

    // ───────────────────────── Town layer ─────────────────────────

    private void EnterCity(string id)
    {
        if (_city != id || _townTab != "works") _townTab = "industry";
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

    private void OpenPlot(string plotId, BuildingSnapshot? b, string? preview = null, BuildReturn? resume = null)
    {
        ClearHiring();
        var g = _game!;
        if (b != null && b.Firm != g.Me) return;
        var plot = g.CitySnap(_city).Plots.First(p => p.Id == plotId);
        if (b != null) { InspectWorks(b.Id); return; }
        var content = Ui.Column(10);
        content.AddChild(BuildListContent(plot, plotId, preview, resume));
        content.SizeFlagsVertical = SizeFlags.ExpandFill;
        var back = Ui.Button("‹ Back", ShowCardTabs, "Back to the town card (Esc)");
        back.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        content.AddChild(back);
        content.MoveChild(back, 0);
        var padded = Ui.Pad(content, 6);
        padded.SizeFlagsVertical = SizeFlags.ExpandFill;
        _buildSite = (_city, plotId);
        ShowBuildCard(padded);
    }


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
        _music.SetYear(g.Snap.Year);
        var p = g.Player;
        _date.Text = $"{g.Snap.Day} {Ui.MonthName(g.Snap.Month)} {g.Snap.Year}";
        _house.Text = g.HouseTitle;
        _house.TooltipText = g.HouseTitle;
        _netWorth.Text = Ui.Money(p.NetWorth);
        _netWorth.GetParent<Control>().TooltipText = "~treasury:networth";
        long gap = -p.Cash - p.CreditLimit;
        _creditRisk.Visible = gap > 0 || p.MonthsInDebt > 0;
        _creditRisk.Text = gap > 0 ? $"Over by {Ui.Money(gap)}\n{p.MonthsInDebt} of {g.Data.Scenario.BankruptcyMonths} months" : "Within limit\nCheck pending";
        _cash.Text = Ui.Money(p.Cash);
        _cash.AddThemeColorOverride("font_color", p.Cash < 0 ? UiTheme.Bad : UiTheme.Ink);
        _creditRisk.TooltipText = "~treasury:credit";
        if (g.NetWorthHistory.TryGetValue(p.Id, out var nw)) _spark.Values = nw.Skip(Math.Max(0, nw.Count - 24)).ToList();
        _spark.QueueRedraw();
        _stripCash.Text = g.NetWorthHistory.TryGetValue(p.Id, out var history) && history.Count > 1
            ? Ui.Money(p.NetWorth - history[Math.Max(0, history.Count - 24)]) + " change" : "No history";
        _stripCash.AddThemeColorOverride("font_color", UiTheme.Ink);
        _profit.Text = (p.LastMonthProfit >= 0 ? "+" : "") + Ui.Money(p.LastMonthProfit);
        _profit.AddThemeColorOverride("font_color", Ui.ProfitColor(p.LastMonthProfit));
        _profit.GetParent<Control>().TooltipText = "~treasury:month";
        // News popups and, each January, the year in review (which leads to the family council) (Notices.cs).
        CheckNotices(g);
        MaybeAutosave(g);
        MaybeNewSurvey(g);
        ApplyEra();
        SetSpeed(_speed);
        _debate?.Sync(g);
        _map.QueueRedraw();
        if (_cityView.Visible) _cityView.RefreshTownFigures();
        _cityView.QueueRedraw();
        if (_ledgerOpen && _overlay != null && (!fromTick || g.MyMonths.Count != _ledgerMonths)) ShowLedger(); // the Ledger follows each month and each command
        if (_overlay is ParliamentScreen house && (!fromTick || g.NewWeek)) house.Refresh();
        RefreshInfo(fromTick); // Intelligence (Info/), likewise
        if (fromTick && !g.NewWeek) return; // panels rebuild weekly while time runs; the top bar and maps update daily
        SyncContext();
        RefreshDock();
        RefreshHiring(g);
        RefreshBuildPermission();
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
        CheckWorksWarnings(g);
        var mentions = HouseMentions(g).ToList();
        var entries = g.Snap.Events.Select(e => (e.Tick, e.Message, Mine: e.Firm == g.Me, Client: false))
            .Concat(_clientDispatches.Select(c => (c.Tick, c.Message, Mine: true, Client: true)))
            .Concat(mentions)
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
        _strip.Text = (g.Player.Cash < -g.Player.CreditLimit ? $"BEYOND CREDIT · {g.Player.MonthsInDebt} monthly checks · " : "") + _latestEvent;
        _strip.AddThemeColorOverride("font_color", g.Player.Cash < -g.Player.CreditLimit ? UiTheme.Bad : UiTheme.Ink);
        int mine = g.Snap.Events.Count(e => e.Firm == g.Me && e.Tick > _dispatchesSeenTick);
        mine += mentions.Count(e => e.Tick > _dispatchesSeenTick) + _clientDispatches.Count(e => e.Tick > _dispatchesSeenTick);
        _dispatchBtn.Text = mine > 0 ? mine.ToString(CultureInfo.InvariantCulture) : "";
        string warn = g.Player.Cash < -g.Player.CreditLimit
            ? $"[color=#9b2c2c][b]Overdrawn for {g.Player.MonthsInDebt} month(s): bankruptcy after {g.Data.Scenario.BankruptcyMonths}.[/b][/color]\n" : "";
        if (g.Net != null)
        {
            var net = g.Net;
            bool failed = !g.Resyncing && net.Desync != null;
            _netStatus.Text = net.Disconnected ? "Disconnected" : g.Resyncing ? "Resyncing with the host…" : failed ? "OUT OF SYNC"
                : $"{net.Seats.Count} online" + (net.IsHost ? " · you host" : " · host sets speed");
            _netStatus.AddThemeColorOverride("font_color", failed || net.Disconnected ? UiTheme.Bad : UiTheme.InkSoft);
            _netStatus.TooltipText = _netStatus.Text;
            if (failed) warn = $"[color=#9b2c2c][b]{net.Desync} The host's save is still good: load it and everyone rejoins.[/b][/color]\n" + warn;
            var netLines = g.NetLog.AsEnumerable().Reverse().Where(t => !failed || t != net.Desync).Take(4).Select(t => $"[color=#2b5c8a]{t}[/color]");
            _log.Text = warn + string.Join("\n", netLines.Concat(lines));
            return;
        }
        _log.Text = warn + string.Join("\n", lines);
    }

    // ───────────────────────── City tab ─────────────────────────

    private void SyncCivicSites()
    {
        _cityView.ShowCivicSites = _cityView.Visible && _tabs.CurrentTab == 0 && _townTab == "growth" && _cityBody.IsVisibleInTree();
    }

    private Control BuildCityHeader()
    {
        var row = Ui.Row();
        row.AddChild(Ui.Button("Compare prices", () => ShowPriceBook(_chartGood, _city)));
        var warehouse = Ui.Button("Warehouse", () => OpenWarehouse(_city), "Your stock and standing orders in this town");
        warehouse.Icon = GD.Load<Texture2D>("res://assets/ui/png/icons/24/warehouse.png");
        warehouse.FocusMode = FocusModeEnum.All;
        row.AddChild(warehouse);
        return row;
    }

    // These stay within reach while a long works account or market is open.
    private HBoxContainer MakeTownTabs()
    {
        var tabs = Ui.Row();
        tabs.AddThemeConstantOverride("separation", 4);
        foreach (var (id, label) in new[] { ("market", "Market"), ("industry", "Industry"),
                     ("works", "Your works"), ("routes", "Routes"), ("growth", "Growth") })
        {
            var tab = Ui.Button(label, () => { _townTab = id; RefreshCity(); });
            Whistle.ButtonFace(tab);
            tab.Name = id;
            tab.FocusMode = FocusModeEnum.All;
            tab.ToggleMode = true;
            tab.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            tabs.AddChild(tab);
        }
        return tabs;
    }

    private void RefreshCity()
    {
        var g = _game!;
        Ui.Clear(_cityBody);
        var c = g.CitySnap(_city);
        if (c.Abroad && !g.HasAgency(c.Id))   // ADR-024: no trading here without an agency
            _cityBody.AddChild(InfoLink("overseas", c.Id, "No agency here: open one to buy, sell or run routes"));
        if (c.Growth == null && _townTab == "growth") _townTab = "market";
        foreach (Button tab in _townTabs.GetChildren())
        {
            string id = tab.Name.ToString();
            tab.Visible = id != "growth" || c.Growth != null;
            tab.SetPressedNoSignal(id == _townTab);
        }
        if (_displayedTownPage != (_city, _townTab))
        {
            _displayedTownPage = (_city, _townTab);
            if (_cityBody.GetParent().GetParent() is ScrollContainer scroll) scroll.ScrollVertical = 0;
        }
        SyncCivicSites();
        if (_townTab == "industry") { TownIndustry(c); return; }
        if (_townTab == "works") { AddWorksPanel(_cityBody, c.Id); return; }
        if (_townTab == "routes") { TownRoutes(c); return; }
        if (_townTab == "growth") { TownGrowth(c); return; }

        _cityBody.AddChild(BuildCityHeader());
        TownMarket(c);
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
        _cityBody.AddChild(Ui.Button("+ New trade route…", () => OpenRoutePlanner(_city, null, null)));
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
                names.AddChild(Ui.Italic(mine ? "Your house" : firm.Name, 13, mine ? UiTheme.Gold : UiTheme.InkSoft));
                names.AddChild(Ui.Label(OutputText(g.Data, b), 13, UiTheme.InkSoft, true));
                row.AddChild(names);
                string st = mine && b.StaffPercent == 0 ? "stood down" : b.Status switch { "Working" => "working", "NoInputs" => "short of inputs", "Unprofitable" => "idle: unprofitable", "NoCash" => "idle: no cash", _ => b.Status.ToLowerInvariant() };
                var stl = Ui.Caps(st, 10, !mine || b.StaffPercent == 0 ? UiTheme.InkSoft : b.Status == "Working" ? Palette.Verdigris : Palette.Vermilion);
                stl.SizeFlagsVertical = SizeFlags.ShrinkCenter;
                row.AddChild(stl);
                if (mine)
                {
                    var p = Ui.Label((b.ProfitLastMonth >= 0 ? "+" : "−") + Ui.Money(Math.Abs(b.ProfitLastMonth)) + " /mo", 15, Ui.ProfitColor(b.ProfitLastMonth));
                    p.SizeFlagsVertical = SizeFlags.ShrinkCenter;
                    row.AddChild(p);
                }
                if (mine) row.AddChild(Ui.Button("Manage", () => InspectWorks(b.Id)));
                card.AddChild(row);
                rows.AddChild(card);
        }

        _cityBody.AddChild(Ui.Rule());
        _cityBody.AddChild(InfoLink(c.Abroad ? "overseas" : "towns", _city, "Plots, local trade, banks and carriage"));
        if (!c.Abroad && g.Experience != null)
        {
            _cityBody.AddChild(Ui.Rule());
            _cityBody.AddChild(Ui.Row(Ui.Label("Managers", 18, null, true),
                ManagerButton("Hire a manager ›", () => OpenHiring(_city))));
        }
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
            ml.TooltipText = "Production method. Select a replacement below to re-equip.";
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
        var sell = new CheckBox { Text = "Sell output here", ButtonPressed = b.AutoSellOutputs, TooltipText = "Offer spare output locally after warehouse orders. Buyers pay weekly, subject to demand and your minimum price." };
        buy.Toggled += on => g.Do(new SetBuildingAutomationCommand(g.Tick, g.Me, id, on, sell.ButtonPressed));
        sell.Toggled += on => g.Do(new SetBuildingAutomationCommand(g.Tick, g.Me, id, buy.ButtonPressed, on));
        col.AddChild(Ui.Row(buy, sell));
        col.AddChild(Ui.Row(
            Ui.Button("Expand " + Ui.Money(b.UpgradeCost), () => Then(new UpgradeBuildingCommand(g.Tick, g.Me, id)),
                "Adds capacity (and wages) equal to the original works", p.Cash + p.CreditLimit < b.UpgradeCost),
            Ui.Button("Sell · " + Ui.Money(SaleValue(b)) + "…", () => ReviewSale(b),
                $"Recovers {g.Data.Scenario.DemolishRefundShare.ToDecimal():P0} of what you put in")));
        col.AddChild(InfoLink("works", "w" + id.ToString(CultureInfo.InvariantCulture), "Full accounts: method, costs, inputs and outputs"));
        box.AddChild(col);
        return box;
    }

    private static Button FirmIcon(string title, Action open, string? icon = null)
    {
        var button = Ui.Button("", open, title);
        button.AccessibilityName = title;
        button.FocusMode = FocusModeEnum.All;
        button.MouseDefaultCursorShape = CursorShape.PointingHand;
        button.CustomMinimumSize = new Vector2(42, 36);
        button.IconAlignment = HorizontalAlignment.Center;
        if (icon != null)
            button.Icon = GD.Load<Texture2D>($"res://assets/ui/png/icons/24/{icon}.png");
        else
        {
            // Paired carriage arrows, inked at native resolution.
            button.Draw += () =>
            {
                var mid = button.Size / 2;
                foreach (int direction in new[] { 1, -1 })
                {
                    var end = mid + new Vector2(11, -5) * direction;
                    button.DrawLine(end - new Vector2(22 * direction, 0), end, Palette.Prussian, 2, true);
                    button.DrawPolyline(new[] { end - new Vector2(6, 5) * direction, end,
                        end - new Vector2(6, -5) * direction }, Palette.Prussian, 2, true);
                }
            };
        }
        return button;
    }

    private void OpenRouteDialog() => OpenRoutePlanner(_cityView.Visible ? _city : null, null, null);

    /// <summary>The route planner: a full sheet over the game like the Ledger (graphics mock route-planner-mock.png).</summary>
    private void OpenRoutePlanner(string? from, string? to, string? good, Action? onReturn = null, long? desiredQuantity = null, bool fromStock = false)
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
        _routeDialog.Reparent(page, false);
        _routeDialog.Visible = true;
        dim.AddChild(frame);
        AddChild(dim);
        _overlay = dim;
        _routeReturn = onReturn;
        _routeDialog.Reset(from, to, good, desiredQuantity, fromStock);
    }

    private void CloseRouteDialog()
    {
        var resume = _routeReturn;
        CloseOverlay();
        resume?.Invoke();
    }

    private void RefreshFirm()
    {
        var g = _game!;
        var p = g.Player;
        Ui.Clear(_firmBody);
        AddWorksPanel(_firmBody);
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
        Folio.AddRow(_firmBody, "firm", "accounts", null, "Accounts, last month", "",
            new List<Folio.Figure>
            {
                new("Sales", Ui.Money(p.Sales)),
                new("Costs", Ui.Money(costs), costs > 0 ? UiTheme.Bad : null),
                new("Operating profit", (p.LastMonthProfit >= 0 ? "+" : "") + Ui.Money(p.LastMonthProfit), Ui.ProfitColor(p.LastMonthProfit)),
            },
            p.LastMonthProfit > 0 ? Folio.Verdict.Profitable : p.LastMonthProfit == 0 ? Folio.Verdict.Neutral : Folio.Verdict.LossMaking, null,
            Accounts, RefreshFirm);
        _firmBody.AddChild(Ui.Rule());
        _firmBody.AddChild(Ui.Row(Ui.Heading("Trade routes"), FirmIcon("Plan a new trade route", OpenRouteDialog)));
        var routes = g.Snap.Routes.Where(r => r.Firm == g.Me).ToList();
        if (routes.Count == 0) _firmBody.AddChild(Ui.Label("No routes yet.", 13, UiTheme.InkSoft, true));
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
        _firmBody.AddChild(Ui.Row(Ui.Heading("Warehouses"),
            FirmIcon($"Open the {g.City(_city).Name} warehouse", () => OpenWarehouse(_city), "warehouse")));
        var stock = new List<(IRGuild.Sim.Data.Good good, Control row)>();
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
                Ui.Label($"{g.City(inv.City).Name} · {Ui.Qty(inv.Quantity)} {good.Unit} {good.Name.ToLowerInvariant()}", 14, null, true),
                Ui.Button("Orders", () => OpenWarehouse(city)),
                market ? Ui.Button("Sell all here (" + Ui.Money(g.Sim.QuoteSellNow(city, gid, q)) + ")", () => g.Do(new SellCommand(g.Tick, g.Me, city, gid, q)))
                       : Ui.Label("no market here: ship it", 12, UiTheme.InkSoft))));
        }
        foreach (var (rows, item) in g.Sectors.Goods(_firmBody, "firm-stock", stock, x => x.good)) rows.AddChild(item.row);
        AddManagers(g);
    }

    /// <summary>The session the static status/output helpers read (set on every refresh).</summary>
    private static GameSession? _statusGame;

    /// <summary>A works' status; when it is short of inputs, names which ones and whether they can be bought in the town.</summary>
    private static string StatusText(BuildingSnapshot b)
    {
        var g = _statusGame;
        if (b.StaffPercent == 0 && b.Firm == g?.Me) return "Stood down";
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
        var chart = new PriceChart { PricePatterns = true, SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 260), Title = g.Good(_chartGood).Name + " price, per " + Ui.PerUnit(g.Good(_chartGood)), LastMonthIndex = g.Snap.Year * 12 + g.Snap.Month };
        var ink = g.Sectors.Ink(g.Good(_chartGood).Sector);
        bool abroad = g.OverseasOpen;
        foreach (var c in g.Snap.Cities)
        {
            if (g.Market(c.Id, _chartGood).Status != GoodStatus.Active || !g.HasAgency(c.Id)) continue;
            chart.Series.Add((c.Name, ink, g.PriceHistory[c.Id + "/" + _chartGood].TakeLast(chart.Window).Select(price => price * Ui.Lot(g.Good(_chartGood))).ToArray()));
        }
        if (chart.Series.Any(x => x.values.Count > 1)) _marketsBody.AddChild(chart);
        else
        {
            chart.QueueFree();
            _marketsBody.AddChild(Ui.Caps("Current quotes · select a town for details", 11, Palette.Prussian));
            var good = g.Good(_chartGood);
            var lines = new GridContainer { Columns = 2 };
            foreach (var city in g.Snap.Cities.Where(c => g.HasAgency(c.Id) && g.Market(c.Id, _chartGood).Status == GoodStatus.Active))
            {
                var market = g.Market(city.Id, _chartGood);
                var quote = Ui.Button($"{city.Name}   {Ui.UnitPrice(market.PriceFarthings, good)}", () => ShowPriceBook(good.Id, city.Id));
                quote.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                quote.ClipText = true;
                quote.TooltipText = $"{city.Name} · {Ui.Qty(market.Stock)} {good.Unit} available";
                lines.AddChild(quote);
            }
            _marketsBody.AddChild(lines);
        }
        _marketsBody.AddChild(Ui.Button("Open the Price-Current (every good, every town)", () => ShowPriceBook(_chartGood)));
        _marketsBody.AddChild(Ui.Label("Local prices as multiples of base price."
            + (abroad ? "" : " Ports abroad show only where you keep an agency (open one in Intelligence › Overseas)."), 13, UiTheme.InkSoft, true));
        foreach (var (rows, gd) in g.Sectors.Goods(_marketsBody, "markets", goods.Items, x => x))
        {
            var quotes = g.Snap.Cities.Where(c => g.Market(c.Id, gd.Id).Status == GoodStatus.Active && g.HasAgency(c.Id))
                .Select(c => (c, p: g.Market(c.Id, gd.Id).PriceFarthings)).OrderBy(x => x.p).ToList();
            if (quotes.Count == 0) { rows.AddChild(Ui.Label($"{gd.Name} · no trade here", 15, UiTheme.InkSoft, true)); continue; }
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
                Folio.Verdict.Neutral,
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
                    f.AddChild(Ui.Row(Ui.Button("Compare quotes", () => ShowPriceBook(gid, lo.c.Id)), InfoLink("goods", gid, "Trends and outlook")));
                    f.AddChild(grid);
                    f.AddChild(Ui.Label("Spread excludes carriage and losses at sea.", 12, UiTheme.InkSoft, true));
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
        var chart = new PriceChart { SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 240), Title = "Net worth", LastMonthIndex = g.Snap.Year * 12 + g.Snap.Month, Window = 240 };
        int i = 0;
        foreach (var f in g.Snap.Firms)
            chart.Series.Add((g.IsMe(f) ? "You" : f.Name, HouseColours.For(g, f.Id) ?? (g.IsMe(f) ? UiTheme.Gold : PriceChart.ComparisonInk(i++)), g.NetWorthHistory[f.Id]));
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
        P("Grow your family’s net worth. Six months beyond your credit limit means bankruptcy.");
        H("Time");
        P("Time runs in days. Works produce weekly. Buyers take a share of goods on offer each week, and market prices are posted (and your accounts closed) at the end of each four-week month. The game starts paused: use the buttons at the top (or Space) to run time, or step a week or a month. Orders you give take effect at once.");
        H("Towns and markets");
        P("A town’s Market lists the price, multiple of base price and estimated monthly demand. Open a good to choose a lot and trade. Larger trades move the price, and merchants charge a margin.");
        H("Works");
        P("Select a town twice to open its plan. Choose a plot and check materials, wages and buyers before you build. Goods on offer bring in cash only when sold.");
        H("Supply chains and shipping");
        P("Use the arrows beside Trade routes in Firm to move stock between warehouses. You can buy at departure and offer goods on arrival. Compare carriage costs before choosing a destination.");
        P("Overseas shipments leave from Liverpool or London. Check restrictions and insurance before sailing, especially in wartime.");
        H("Tips");
        P("If the local market is glutted, turn off Sell output here and ship to another town. Keep enough cash for wages.");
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
