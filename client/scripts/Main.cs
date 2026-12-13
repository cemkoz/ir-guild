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
    private HSplitContainer _split = null!;
    private TabContainer _tabs = null!;
    private VBoxContainer _cityBody = null!, _firmBody = null!, _marketsBody = null!, _rivalsBody = null!;
    private RichTextLabel _log = null!;
    private Label _netStatus = null!;
    private Label _date = null!, _cash = null!, _worth = null!, _profit = null!;
    private readonly List<Button> _speedButtons = new();
    private Control? _overlay;
    private RouteDialog _routeDialog = null!;

    // Headless screenshot support.
    private readonly Dictionary<string, string> _args = new();
    private int _frames;

    public override void _Ready()
    {
        Theme = UiTheme.Build();
        var bg = new ColorRect { Color = UiTheme.Background };
        bg.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(bg);
        ParseArgs();
        if (_args.ContainsKey("host") || _args.ContainsKey("join")) { QuickNet(); return; }
        if (_args.TryGetValue("start", out var start))
        {
            ulong seed = _args.TryGetValue("seed", out var s) ? ulong.Parse(s, CultureInfo.InvariantCulture) : 42;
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
            if (_args.TryGetValue("advance", out var adv)) for (int i = 0; i < int.Parse(adv, CultureInfo.InvariantCulture); i++) _game!.AdvanceMonth();
            if (_args.TryGetValue("city", out var city)) SelectCity(city);
            if (_args.TryGetValue("view", out var view) && view == "town") EnterCity(_city);
            if (_args.TryGetValue("plot", out var plot)) OnPlotClicked(plot, _game!.Snap.Buildings.FirstOrDefault(b => b.City == _city && b.Plot == plot));
            if (_args.TryGetValue("tab", out var tab)) _tabs.CurrentTab = new[] { "city", "firm", "markets", "rivals", "guide" }.ToList().IndexOf(tab);
        }
        else ShowStartScreen();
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
        if (PumpLobby()) return;
        if (_game?.Net != null)
        {
            _game.PumpNet();
            if (_game.IsGuest) { if (_speed != _game.Net.Speed) SetSpeed(_game.Net.Speed); return; }
        }
        if (_game is null || _game.GameOver || _speed == 0) return;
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

    private void ShowStartScreen()
    {
        var data = IRGuild.Sim.Data.GameData.LoadEmbedded();
        var col = Ui.Column(14);
        col.Alignment = BoxContainer.AlignmentMode.Center;
        col.AddChild(Ui.Label("IR Guild", 44));
        col.AddChild(Ui.Label("A family firm in industrialising Britain, 1770–1914", 20, UiTheme.InkSoft));
        col.AddChild(Ui.Label("Build works, buy and sell in five towns, and ship goods along roads, rivers and the coast. "
            + "Prices answer to supply: flood a market and it collapses, starve one and it soars. Four rival houses are doing the same. "
            + "Grow your family's fortune, and don't go bankrupt.", 15, null, true));
        col.AddChild(Ui.Spacer(0, 8));
        col.AddChild(Ui.Label("Choose how your family begins:", 17));
        var cards = Ui.Row();
        cards.AddThemeConstantOverride("separation", 20);
        foreach (var opt in data.Scenario.StartOptions)
        {
            var card = new PanelContainer { CustomMinimumSize = new Vector2(380, 0) };
            var c = Ui.Column(8);
            c.AddChild(Ui.Label(opt.Name, 22));
            c.AddChild(Ui.Label(opt.Description, 14, UiTheme.InkSoft, true));
            c.AddChild(Ui.Label("Cash: " + Ui.Money(opt.Cash), 15));
            c.AddChild(Ui.Label("Home: " + data.Cities[opt.HomeCity].Name, 15));
            if (opt.Buildings.Length > 0)
                c.AddChild(Ui.Label("Owns: " + string.Join(", ", opt.Buildings.Select(b => data.BuildingTypes[b.Type].Name + " near " + data.Cities[b.City].Name)), 15, null, true));
            string id = opt.Id;
            c.AddChild(Ui.Button("Begin as " + opt.Name.ToLowerInvariant(), () =>
            {
                CloseOverlay();
                StartGame(id, (ulong)(Time.GetUnixTimeFromSystem() * 1000) % 1_000_000);
            }));
            card.AddChild(Ui.Pad(c, 12));
            cards.AddChild(card);
        }
        col.AddChild(cards);
        col.AddChild(Ui.Row(Ui.Button("Multiplayer…", ShowMultiplayer, "Host a game for up to four players, or join a friend's")));
        col.AddChild(Ui.Spacer(0, 6));
        col.AddChild(Ui.Label("Prototype (Phase 1). All numbers are placeholders, not yet calibrated to history.", 12, UiTheme.InkSoft));
        ShowOverlay(col, 860);
    }

    private void ShowOverlay(Control content, float width)
    {
        CloseOverlay();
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

    private void CloseOverlay()
    {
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

        var root = new VBoxContainer();
        root.SetAnchorsPreset(LayoutPreset.FullRect);
        root.AddThemeConstantOverride("separation", 0);
        AddChild(root);
        root.AddChild(BuildTopBar());

        var split = _split = new HSplitContainer { SizeFlagsVertical = SizeFlags.ExpandFill, SplitOffset = 240 };
        root.AddChild(split);

        var left = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        left.AddThemeConstantOverride("separation", 0);
        _map = new MapView { SizeFlagsVertical = SizeFlags.ExpandFill, SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Stop };
        _map.Bind(_game);
        _map.Select(_city);
        _map.CityClicked += EnterCity;
        var stack = new Control { SizeFlagsVertical = SizeFlags.ExpandFill, SizeFlagsHorizontal = SizeFlags.ExpandFill, ClipContents = true };
        _map.SetAnchorsPreset(LayoutPreset.FullRect);
        stack.AddChild(_map);
        _cityView = new CityView { Visible = false };
        _cityView.SetAnchorsPreset(LayoutPreset.FullRect);
        _cityView.Bind(_game);
        _cityView.BackRequested += LeaveCity;
        _cityView.PlotClicked += OnPlotClicked;
        stack.AddChild(_cityView);
        left.AddChild(stack);
        var logPanel = new PanelContainer { CustomMinimumSize = new Vector2(0, 150) };
        _log = new RichTextLabel { BbcodeEnabled = true, ScrollFollowing = false, SizeFlagsVertical = SizeFlags.ExpandFill };
        logPanel.AddChild(_log);
        left.AddChild(logPanel);
        split.AddChild(left);

        _tabs = new TabContainer { CustomMinimumSize = new Vector2(640, 0) };
        _tabs.TabChanged += _ => { if (_ready) Refresh(); };
        split.AddChild(_tabs);
        _cityBody = AddTab("City", BuildCityHeader());
        _firmBody = AddTab("Your firm", BuildFirmHeader());
        _marketsBody = AddTab("Markets", BuildMarketsHeader());
        _rivalsBody = AddTab("Rivals", null);
        var guide = AddTab("How to play", null);
        BuildGuide(guide);

        _routeDialog = new RouteDialog(_game, cmd => { _game.Do(cmd); CloseRouteDialog(); });
        _routeDialog.Cancelled += CloseRouteDialog;
        _ready = true;
        Refresh();
    }

    private bool _ready;

    private VBoxContainer AddTab(string title, Control? header)
    {
        var col = Ui.Column(8);
        col.Name = title.Replace(" ", "");
        if (header != null) col.AddChild(header);
        var body = Ui.Column(6);
        col.AddChild(Ui.Scroll(Ui.Pad(body, 4)));
        _tabs.AddChild(Ui.Pad(col, 8));
        _tabs.SetTabTitle(_tabs.GetTabCount() - 1, title);
        return body;
    }

    private Control BuildTopBar()
    {
        var bar = new PanelContainer();
        bar.AddThemeStyleboxOverride("panel", UiTheme.Box(UiTheme.ParchmentDark, UiTheme.Rule, 1, 0, 12, 6));
        var row = Ui.Row();
        row.AddThemeConstantOverride("separation", 18);
        row.AddChild(Ui.Label("IR Guild", 22));
        _date = Ui.Label("", 18);
        _date.CustomMinimumSize = new Vector2(150, 0);
        row.AddChild(_date);
        _cash = Ui.Label("", 16);
        _worth = Ui.Label("", 16);
        _profit = Ui.Label("", 16);
        row.AddChild(_cash);
        row.AddChild(_worth);
        row.AddChild(_profit);
        row.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        string[] labels = { "❚❚ Pause", "▶ Slow", "▶▶ Normal", "▶▶▶ Fast" };
        for (int i = 0; i < labels.Length; i++)
        {
            int idx = i;
            var b = Ui.Button(labels[i], () => SetSpeed(idx), i == 0 ? "Pause (Space)" : $"{Speeds[i]} days per second");
            b.ToggleMode = true;
            _speedButtons.Add(b);
            row.AddChild(b);
        }
        _netStatus = Ui.Label("", 14);
        row.AddChild(_netStatus);
        row.AddChild(Ui.Button("Next week ›", () => { _game!.AdvanceDays(7); if (_game.GameOver) ShowGameOver(); }, "Advance one week"));
        row.AddChild(Ui.Button("Next month »", () => { _game!.AdvanceMonth(); if (_game.GameOver) ShowGameOver(); }, "Advance to the start of next month, when prices are posted and accounts close"));
        bar.AddChild(row);
        return bar;
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (_game != null && e is InputEventKey { Pressed: true, Keycode: Key.Space }) SetSpeed(_speed == 0 ? 2 : 0);
        if (_overlay != null && e is InputEventKey { Pressed: true, Keycode: Key.Escape }) { CloseOverlay(); GetViewport().SetInputAsHandled(); }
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
        _split.SplitOffset = 600; // the town plan gets the room; the side panel shrinks to its minimum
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
        _map.Visible = true;
        _split.SplitOffset = 240;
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
            content.AddChild(Ui.Heading($"Build on a {CityView.KindName(plot.Kind)} plot in {g.City(_city).Name}"));
            content.AddChild(Ui.Label("Click a row for details. Profit is per month at today's local prices, after wages and your own price impact.", 13, UiTheme.InkSoft, true));
            var list = Ui.Column(0);
            var types = g.Data.BuildingTypes.OrderBy(t => t.FitsPlot(plot.Kind) ? 0 : 1).ThenBy(t => t.BuildCostFarthings).ToList();
            void Fill()
            {
                Ui.Clear(list);
                foreach (var bt in types) AddBuildRow(list, bt, plot, plotId, Fill);
            }
            Fill();
            var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(0, 520), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
            list.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            scroll.AddChild(list);
            content.AddChild(scroll);
        }
        content.AddChild(Ui.Row(Ui.Button("Close", CloseOverlay, "Esc")));
        ShowOverlay(content, 720);
    }

    private void AddBuildRow(VBoxContainer list, IRGuild.Sim.Data.BuildingType bt, PlotSnapshot plot, string plotId, Action refill)
    {
        var g = _game!;
        bool fits = bt.FitsPlot(plot.Kind);
        bool resourceOk = bt.RequiresResource < 0 || g.City(_city).HasResource[bt.RequiresResource];
        var (_, est) = g.Sim.EstimateBuilding(_city, bt.Id);
        bool affordable = g.Player.Cash + g.Player.CreditLimit >= bt.BuildCostFarthings;
        double payback = est > 0 ? bt.BuildCostFarthings / (double)est / 12.0 : double.PositiveInfinity;
        var verdict = !fits || !resourceOk ? Folio.Verdict.Unavailable
            : est <= 0 ? Folio.Verdict.LossMaking : payback <= 5 ? Folio.Verdict.Profitable : Folio.Verdict.Marginal;
        string? chip = !fits ? "OTHER PLOT" : !resourceOk ? "NO " + g.Data.Goods[bt.RequiresResource].Name.ToUpperInvariant() : null;
        var figs = new List<Folio.Figure>
        {
            new("Cost", Ui.Money(bt.BuildCostFarthings), affordable ? null : UiTheme.Bad, affordable ? null : "More than your cash plus credit line"),
            new("Profit / month", fits && resourceOk ? (est >= 0 ? "+" : "") + Ui.Money(est) : "–", fits && resourceOk ? Ui.ProfitColor(est) : UiTheme.InkSoft),
            new("Payback", fits && resourceOk && est > 0 ? $"{payback:0.#} years" : "–"),
        };
        string descriptor = fits ? RecipeText(bt) : $"Needs a {string.Join(" or ", bt.PlotKinds.Select(CityView.KindName))} plot";
        Folio.AddRow(list, "build", bt.Id, CityView.Icon(bt.Id), bt.Name, descriptor, figs, verdict, chip, () =>
        {
            var f = Ui.Column(8);
            f.AddChild(Folio.Section(1, "What it does"));
            var r = g.Data.Recipes[bt.Recipe];
            string Part(IRGuild.Sim.Data.GoodQty q) => $"{q.Quantity} {g.Data.Goods[q.Good].Unit} {g.Data.Goods[q.Good].Name.ToLowerInvariant()}";
            f.AddChild(Ui.Label($"Each batch: {(r.Inputs.Length == 0 ? "(no inputs)" : string.Join(" + ", r.Inputs.Select(Part)))} → {string.Join(" + ", r.Outputs.Select(Part))}. Up to {bt.BatchesPerMonth} batches a month.", 14, null, true));
            f.AddChild(Folio.Section(2, "Numbers"));
            f.AddChild(Folio.Numbers(
                ("Build cost", Ui.Money(bt.BuildCostFarthings), null),
                ("Wages", Ui.Money(bt.WagesPerMonthFarthings) + " / month", "Paid whether or not the works runs"),
                ("Profit", fits && resourceOk ? Ui.Money(est) + " / month" : "–", "At today's local prices, after wages, inputs and your own price impact"),
                ("Payback", fits && resourceOk && est > 0 ? $"{payback:0.#} years" : "–", null)));
            f.AddChild(Folio.Section(3, "Needs"));
            var needs = new List<string> { fits ? $"A {CityView.KindName(plot.Kind)} plot (this one fits)." : $"A {string.Join(" or ", bt.PlotKinds.Select(CityView.KindName))} plot: not this one." };
            if (bt.RequiresResource >= 0) needs.Add(resourceOk ? $"Local {g.Data.Goods[bt.RequiresResource].Name.ToLowerInvariant()}: present here." : $"Local {g.Data.Goods[bt.RequiresResource].Name.ToLowerInvariant()}: not found in {g.City(_city).Name}.");
            foreach (var q in r.Inputs)
            {
                var gd = g.Data.Goods[q.Good];
                bool market = g.City(_city).HasMarket[q.Good];
                needs.Add($"{gd.Name}: " + (market ? "bought in the market here" : "no market here, so ship it in with a route") + ".");
            }
            f.AddChild(Ui.Label(string.Join("\n", needs), 14, null, true));
            string id = bt.Id;
            f.AddChild(Ui.Row(Ui.Button("Build " + Ui.Money(bt.BuildCostFarthings), () => { g.Do(new BuildCommand(g.Tick, g.Me, _city, id, plotId)); CloseOverlay(); },
                affordable ? "Starts work next week" : "Not enough cash and credit", !fits || !resourceOk || !affordable)));
            return f;
        }, refill);
    }

    // ───────────────────────── Refresh ─────────────────────────

    private void Refresh() => Refresh(false);

    private void Refresh(bool fromTick)
    {
        if (_game is null) return;
        var g = _game;
        var p = g.Player;
        _date.Text = $"{g.Snap.Day} {Ui.MonthName(g.Snap.Month)} {g.Snap.Year}";
        _cash.Text = "Cash " + Ui.Money(p.Cash);
        _cash.AddThemeColorOverride("font_color", p.Cash < 0 ? UiTheme.Bad : UiTheme.Ink);
        _worth.Text = "Net worth " + Ui.Money(p.NetWorth);
        _profit.Text = "Last month " + (p.LastMonthProfit >= 0 ? "+" : "") + Ui.Money(p.LastMonthProfit);
        _profit.AddThemeColorOverride("font_color", Ui.ProfitColor(p.LastMonthProfit));
        SetSpeed(_speed);
        _map.QueueRedraw();
        _cityView.QueueRedraw();
        if (fromTick && !g.NewWeek) return; // panels rebuild weekly while time runs; the top bar and maps update daily
        switch (_tabs.CurrentTab)
        {
            case 0: RefreshCity(); break;
            case 1: RefreshFirm(); break;
            case 2: RefreshMarkets(); break;
            case 3: RefreshRivals(); break;
        }
        RefreshLog();
        _map.QueueRedraw();
        _cityView.QueueRedraw();
    }

    private void RefreshLog()
    {
        var g = _game!;
        var lines = g.Snap.Events.AsEnumerable().Reverse().Take(14).Select(e =>
        {
            string when = $"{GameClock.DayOfMonth(e.Tick) + 1} {Ui.MonthName(GameClock.MonthOfYear(e.Tick))[..3]} {g.Data.Economy.StartYear + e.Tick / GameClock.DaysPerYear}";
            bool mine = e.Firm == g.Me;
            string color = mine ? (e.Message.StartsWith("Cannot") ? "#9b2c2c" : "#2b2116") : "#7a6a55";
            return $"[color=#7a6a55]{when}[/color]  [color={color}]{e.Message}[/color]";
        });
        string warn = g.Player.MonthsInDebt > 0
            ? $"[color=#9b2c2c][b]Overdrawn for {g.Player.MonthsInDebt} month(s): bankruptcy after {g.Data.Scenario.BankruptcyMonths}.[/b][/color]\n" : "";
        if (g.Net != null)
        {
            var net = g.Net;
            _netStatus.Text = net.Desync != null ? "OUT OF SYNC" : net.Disconnected ? "Disconnected"
                : $"Online · {net.Seats.Count} players" + (net.IsHost ? " · you host" : " · host sets speed");
            _netStatus.AddThemeColorOverride("font_color", net.Desync != null || net.Disconnected ? UiTheme.Bad : UiTheme.InkSoft);
            if (net.Desync != null) warn = $"[color=#9b2c2c][b]{net.Desync} Save nothing from this match; start a new one.[/b][/color]\n" + warn;
            var netLines = g.NetLog.AsEnumerable().Reverse().Take(4).Select(t => $"[color=#2b5c8a]{t}[/color]");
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
        _cityBody.AddChild(Ui.Heading($"{c.Name}  ·  population {Ui.Qty(c.Population)}"));

        // Market table.
        _cityBody.AddChild(Ui.Label("Market", 17));
        var grid = new GridContainer { Columns = 6 };
        grid.AddThemeConstantOverride("h_separation", 12);
        foreach (var h in new[] { "Good", "Price", "vs normal", "Yours here", "", "" })
            grid.AddChild(Ui.Label(h, 13, UiTheme.InkSoft));
        foreach (var m in c.Markets.Where(m => m.HasMarket))
        {
            var good = g.Good(m.Good);
            long mine = g.Holding(_city, m.Good);
            var name = Ui.Label(good.Name, 15, null, true);
            name.CustomMinimumSize = new Vector2(190, 0);
            grid.AddChild(name);
            var price = Ui.Label($"{Ui.Money(m.PriceFarthings)} /{good.Unit}", 15);
            price.MouseFilter = MouseFilterEnum.Pass;
            price.TooltipText = $"{Ui.Qty(m.Stock)} {good.Unit} on the market here.\nNormal price {Ui.Money(good.BasePriceFarthings)}.";
            grid.AddChild(price);
            grid.AddChild(Ui.RelPrice(m.PriceFarthings, good.BasePriceFarthings));
            grid.AddChild(Ui.Label(mine > 0 ? Ui.Qty(mine) : "–", 15));
            long qBuy = g.Sim.QuoteBuy(_city, m.Good, _tradeSize);
            long qSell = g.Sim.QuoteSell(_city, m.Good, Math.Min(_tradeSize, mine));
            string goodId = m.Good;
            grid.AddChild(Ui.Button($"Buy {Ui.Qty(_tradeSize)}", () => g.Do(new BuyCommand(g.Tick, g.Me, _city, goodId, _tradeSize)),
                $"Costs about {Ui.Money(qBuy)} (the price rises as you buy, plus the merchant's margin)", qBuy > g.Player.Cash + g.Player.CreditLimit || m.Stock == 0));
            grid.AddChild(Ui.Button(mine >= _tradeSize ? $"Sell {Ui.Qty(_tradeSize)}" : "Sell all", () => g.Do(new SellCommand(g.Tick, g.Me, _city, goodId, Math.Min(_tradeSize, mine))),
                $"Raises about {Ui.Money(qSell)}", mine == 0));
        }
        _cityBody.AddChild(grid);
        var noMarket = c.Markets.Where(m => !m.HasMarket).Select(m => g.Good(m.Good).Name).ToList();
        if (noMarket.Count > 0) _cityBody.AddChild(Ui.Label("No market here for: " + string.Join(", ", noMarket) + ". Ship them elsewhere.", 12, UiTheme.InkSoft, true));

        // Works in town.
        _cityBody.AddChild(Ui.Rule());
        _cityBody.AddChild(Ui.Label("Works in " + c.Name, 17));
        var here = g.Snap.Buildings.Where(b => b.City == _city).ToList();
        if (here.Count == 0) _cityBody.AddChild(Ui.Label("No firm owns works here yet.", 13, UiTheme.InkSoft));
        foreach (var grp in here.GroupBy(b => b.Firm))
        {
            var firm = g.Snap.Firms.First(f => f.Id == grp.Key);
            string who = g.IsMe(firm) ? "You" : firm.Name;
            _cityBody.AddChild(Ui.Label($"{who}: " + string.Join(", ", grp.GroupBy(b => b.Type).Select(t =>
                $"{BuildingName(t.Key)}{(t.Count() > 1 ? " ×" + t.Count() : "")}")), 14, g.IsMe(firm) ? UiTheme.Gold : UiTheme.Ink, true));
        }

        _cityBody.AddChild(Ui.Rule());
        _cityBody.AddChild(Ui.Label(_cityView.Visible ? "To build, click an empty plot on the town plan." : "To build, open the town: click it on the map.", 14, UiTheme.InkSoft, true));
    }

    private string BuildingName(string typeId) => _game!.Data.BuildingTypes[_game.Data.BuildingTypeIndex(typeId)].Name;

    private string RecipeText(IRGuild.Sim.Data.BuildingType bt)
    {
        var d = _game!.Data;
        var r = d.Recipes[bt.Recipe];
        string Part(IRGuild.Sim.Data.GoodQty q) => $"{q.Quantity * bt.BatchesPerMonth:N0} {d.Goods[q.Good].Unit} {d.Goods[q.Good].Name.ToLowerInvariant()}";
        string ins = r.Inputs.Length == 0 ? "(no inputs)" : string.Join(" + ", r.Inputs.Select(Part));
        return $"{ins} → {string.Join(" + ", r.Outputs.Select(Part))} per month";
    }

    // ───────────────────────── Firm tab ─────────────────────────

    /// <summary>Controls for one of your works (used in the firm tab and when you click it on the town plan).</summary>
    private Control BuildingCard(BuildingSnapshot b, bool closeAfter = false)
    {
        var g = _game!;
        var p = g.Player;
        void Then(IRGuild.Sim.Commands.SimCommand c) { g.Do(c); if (closeAfter) CloseOverlay(); }
        var box = new PanelContainer();
        var col = Ui.Column(4);
        col.AddChild(Ui.Row(
            Ui.Label($"{BuildingName(b.Type)}, {g.City(b.City).Name}" + (b.Level > 1 ? $" (size {b.Level})" : ""), 15),
            Ui.Label((b.ProfitLastMonth >= 0 ? "+" : "") + Ui.Money(b.ProfitLastMonth) + "/mo", 14, Ui.ProfitColor(b.ProfitLastMonth))));
        var status = Ui.Label($"{StatusText(b.Status)} · ran {b.BatchesLastMonth} of {b.CapacityPerMonth} batches", 12,
            b.Status == "Working" ? UiTheme.InkSoft : UiTheme.Bad);
        status.MouseFilter = MouseFilterEnum.Pass;
        status.TooltipText = "Profit is valued at local prices: output you ship elsewhere may earn more.";
        col.AddChild(status);
        long id = b.Id;
        var buy = new CheckBox { Text = "Buy inputs here", ButtonPressed = b.AutoBuyInputs, TooltipText = "Buy a month's inputs in this town's market, when it pays" };
        var sell = new CheckBox { Text = "Sell output here", ButtonPressed = b.AutoSellOutputs, TooltipText = "Sell output in this town (stops when the price falls 30%). Untick to ship it with a route." };
        buy.Toggled += on => g.Do(new SetBuildingAutomationCommand(g.Tick, g.Me, id, on, sell.ButtonPressed));
        sell.Toggled += on => g.Do(new SetBuildingAutomationCommand(g.Tick, g.Me, id, buy.ButtonPressed, on));
        col.AddChild(Ui.Row(buy, sell,
            Ui.Button("Expand " + Ui.Money(b.UpgradeCost), () => Then(new UpgradeBuildingCommand(g.Tick, g.Me, id)),
                "Adds capacity (and wages) equal to the original works", p.Cash + p.CreditLimit < b.UpgradeCost),
            Ui.Button("Sell works", () => Then(new DemolishBuildingCommand(g.Tick, g.Me, id)),
                $"Recovers {g.Data.Scenario.DemolishRefundShare.ToDecimal():P0} of what you put in")));
        box.AddChild(col);
        return box;
    }

    private Control BuildFirmHeader() =>
        Ui.Row(Ui.Button("＋ New trade route…", OpenRouteDialog, "Ship goods every month between your warehouses"));

    private void OpenRouteDialog()
    {
        _routeDialog.Reset(_city);
        ShowOverlay(_routeDialog, 560);
    }

    private void CloseRouteDialog()
    {
        if (_overlay != null && _routeDialog.GetParent() != null) _routeDialog.GetParent().RemoveChild(_routeDialog);
        CloseOverlay();
    }

    private void RefreshFirm()
    {
        var g = _game!;
        var p = g.Player;
        Ui.Clear(_firmBody);
        var acc = new GridContainer { Columns = 4 };
        acc.AddThemeConstantOverride("h_separation", 24);
        void Line(string k, long v, bool cost = false)
        {
            acc.AddChild(Ui.Label(k, 14, UiTheme.InkSoft));
            acc.AddChild(Ui.Label((cost && v > 0 ? "−" : "") + Ui.Money(v), 14, cost && v > 0 ? UiTheme.Bad : UiTheme.Ink));
        }
        Line("Sales", p.Sales); Line("Purchases", p.Purchases, true);
        Line("Wages", p.Wages, true); Line("Running costs", p.ProductionCosts, true);
        Line("Carriage", p.Carriage, true); Line("Building", p.Investment, true);
        Line("Interest", p.Interest, true);
        if (p.Insurance != 0) Line(p.Insurance > 0 ? "Insurance (premiums less claims)" : "Insurance (claims less premiums)", p.Insurance, true);
        Line("Market fees (in the above)", p.MarketFees, true);
        acc.AddChild(Ui.Label("Operating profit", 14));
        acc.AddChild(Ui.Label((p.LastMonthProfit >= 0 ? "+" : "") + Ui.Money(p.LastMonthProfit), 14, Ui.ProfitColor(p.LastMonthProfit)));
        long costs = p.Sales - p.LastMonthProfit;
        Folio.AddRow(_firmBody, "firm", "accounts", null, "Accounts, last month", "Click for the full ledger: wages, carriage, interest, insurance.",
            new List<Folio.Figure>
            {
                new("Sales", Ui.Money(p.Sales)),
                new("Costs", Ui.Money(costs), costs > 0 ? UiTheme.Bad : null),
                new("Operating profit", (p.LastMonthProfit >= 0 ? "+" : "") + Ui.Money(p.LastMonthProfit), Ui.ProfitColor(p.LastMonthProfit)),
            },
            p.LastMonthProfit > 0 ? Folio.Verdict.Profitable : p.LastMonthProfit == 0 ? Folio.Verdict.Neutral : Folio.Verdict.LossMaking, null,
            () => acc, RefreshFirm);
        if (p.CreditLimit > 0 || p.Cash < 0)
        {
            long drawn = Math.Max(0, -p.Cash);
            var cl = Ui.Label(drawn == 0
                ? $"Credit line {Ui.Money(p.CreditLimit)}, undrawn."
                : $"Credit line {Ui.Money(p.CreditLimit)}: {Ui.Money(drawn)} drawn, {Ui.Money(Math.Max(0, p.CreditLimit - drawn))} left.",
                13, drawn > p.CreditLimit ? UiTheme.Bad : UiTheme.InkSoft, true);
            cl.TooltipText = "Your bankers let you overdraw against half the value of your works and stock, at 5% a year (the legal ceiling under the Usury Laws). Purchases and building can use it. Going beyond the line for six months means bankruptcy.";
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
        _firmBody.AddChild(Ui.Heading("Your works"));
        var mine = g.Snap.Buildings.Where(b => b.Firm == g.Me).ToList();
        if (mine.Count == 0) _firmBody.AddChild(Ui.Label("None yet. Open a town (click it on the map) and build.", 13, UiTheme.InkSoft, true));
        foreach (var b in mine)
        {
            var bb = b;
            int util = b.CapacityPerMonth > 0 ? (int)(100 * b.BatchesLastMonth / b.CapacityPerMonth) : 0;
            var verdict = b.Status != "Working" ? Folio.Verdict.LossMaking : b.ProfitLastMonth > 0 ? Folio.Verdict.Profitable : b.ProfitLastMonth == 0 ? Folio.Verdict.Marginal : Folio.Verdict.LossMaking;
            Folio.AddRow(_firmBody, "works", b.Id.ToString(CultureInfo.InvariantCulture), CityView.Icon(b.Type),
                $"{BuildingName(b.Type)}, {g.City(b.City).Name}" + (b.Level > 1 ? $" (size {b.Level})" : ""),
                b.Status == "Working" ? "" : StatusText(b.Status),
                new List<Folio.Figure>
                {
                    new("Profit / month", (b.ProfitLastMonth >= 0 ? "+" : "") + Ui.Money(b.ProfitLastMonth), Ui.ProfitColor(b.ProfitLastMonth), "Valued at local prices: output you ship elsewhere may earn more."),
                    new("Running", $"{util}%", util < 50 ? UiTheme.Bad : null, $"{b.BatchesLastMonth} of {b.CapacityPerMonth} batches last month"),
                },
                verdict, b.Status == "Working" ? null : StatusText(b.Status).ToUpperInvariant(), () => BuildingCard(bb), RefreshFirm);
        }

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
        _firmBody.AddChild(Ui.Heading("Warehouses"));
        if (p.Inventory.Count == 0) _firmBody.AddChild(Ui.Label("Empty.", 13, UiTheme.InkSoft));
        foreach (var inv in p.Inventory.OrderBy(i => i.City))
        {
            var good = g.Good(inv.Good);
            bool market = g.Market(inv.City, inv.Good).HasMarket;
            string city = inv.City, gid = inv.Good;
            long q = inv.Quantity;
            _firmBody.AddChild(Ui.Row(
                Ui.Label($"{g.City(inv.City).Name}: {Ui.Qty(inv.Quantity)} {good.Unit} {good.Name.ToLowerInvariant()}", 14),
                market ? Ui.Button("Sell all here (" + Ui.Money(g.Sim.QuoteSell(city, gid, q)) + ")", () => g.Do(new SellCommand(g.Tick, g.Me, city, gid, q)))
                       : Ui.Label("no market here: ship it", 12, UiTheme.InkSoft)));
        }
    }

    private static string StatusText(string s) => s switch
    {
        "Working" => "Working",
        "NoInputs" => "Idle: no inputs in the warehouse",
        "Unprofitable" => "Idle: doesn't pay at local prices",
        "NoCash" => "Idle: no cash for wages and materials",
        _ => s,
    };

    // ───────────────────────── Markets tab ─────────────────────────

    private Control BuildMarketsHeader()
    {
        var goods = new OptionButton();
        var ids = _game!.Data.Goods.Select(x => x.Id).ToList();
        foreach (var gd in _game.Data.Goods) goods.AddItem(gd.Name);
        goods.Selected = ids.IndexOf(_chartGood);
        goods.ItemSelected += i => { _chartGood = ids[(int)i]; Refresh(); };
        return Ui.Row(Ui.Label("Price history of", 14), goods);
    }

    private void RefreshMarkets()
    {
        var g = _game!;
        Ui.Clear(_marketsBody);
        var chart = new PriceChart { SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 260), Title = g.Good(_chartGood).Name + " price, per " + g.Good(_chartGood).Unit, Format = Ui.Money };
        int ci = 0;
        foreach (var c in g.Snap.Cities)
        {
            if (!g.Market(c.Id, _chartGood).HasMarket) { ci++; continue; }
            chart.Series.Add((c.Name, UiTheme.CityPalette[ci++ % UiTheme.CityPalette.Length], g.PriceHistory[c.Id + "/" + _chartGood]));
        }
        _marketsBody.AddChild(chart);
        _marketsBody.AddChild(Ui.Label("Prices everywhere (× normal). Green is cheap, red is dear: buy green, ship, sell red.", 13, UiTheme.InkSoft, true));
        var grid = new GridContainer { Columns = g.Snap.Cities.Count + 1 };
        grid.AddThemeConstantOverride("h_separation", 14);
        grid.AddChild(Ui.Label("", 12));
        foreach (var c in g.Snap.Cities) grid.AddChild(Ui.Label(c.Name, 13, UiTheme.InkSoft));
        foreach (var gd in g.Data.Goods)
        {
            grid.AddChild(Ui.Label(gd.Name, 13));
            foreach (var c in g.Snap.Cities)
            {
                var m = g.Market(c.Id, gd.Id);
                grid.AddChild(m.HasMarket ? Ui.RelPrice(m.PriceFarthings, gd.BasePriceFarthings) : Ui.Label("–", 13, UiTheme.InkSoft));
            }
        }
        _marketsBody.AddChild(grid);
    }

    // ───────────────────────── Rivals tab ─────────────────────────

    private void RefreshRivals()
    {
        var g = _game!;
        Ui.Clear(_rivalsBody);
        var chart = new PriceChart { SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 240), Title = "Net worth", Format = Ui.Money, Window = 240 };
        int i = 0;
        foreach (var f in g.Snap.Firms)
            chart.Series.Add((g.IsMe(f) ? "You" : f.Name, g.IsMe(f) ? UiTheme.Gold : UiTheme.CityPalette[i++ % UiTheme.CityPalette.Length], g.NetWorthHistory[f.Id]));
        _rivalsBody.AddChild(chart);
        var grid = new GridContainer { Columns = 5 };
        grid.AddThemeConstantOverride("h_separation", 18);
        foreach (var h in new[] { "House", "Net worth", "Cash", "Works", "Last month" }) grid.AddChild(Ui.Label(h, 13, UiTheme.InkSoft));
        foreach (var f in g.Snap.Firms.OrderByDescending(f => f.NetWorth))
        {
            var col = g.IsMe(f) ? UiTheme.Gold : UiTheme.Ink;
            grid.AddChild(Ui.Label((g.IsMe(f) ? "You" : f.Name) + (f.Bankrupt ? " (bankrupt)" : ""), 14, col));
            grid.AddChild(Ui.Label(Ui.Money(f.NetWorth), 14, col));
            grid.AddChild(Ui.Label(Ui.Money(f.Cash), 14));
            grid.AddChild(Ui.Label(g.Snap.Buildings.Count(b => b.Firm == f.Id).ToString(CultureInfo.InvariantCulture), 14));
            grid.AddChild(Ui.Label((f.LastMonthProfit >= 0 ? "+" : "") + Ui.Money(f.LastMonthProfit), 14, Ui.ProfitColor(f.LastMonthProfit)));
        }
        _rivalsBody.AddChild(grid);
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
        P("This is the Phase 1 prototype: the supply-chain core. Families, politics, inventions and the Empire come in later phases. All numbers are placeholders, not yet calibrated to history.");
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
