using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using IRGuild.Client.Routes;
using IRGuild.Client.Widgets;
using IRGuild.Sim;
using IRGuild.Sim.Commands;

namespace IRGuild.Client;

/// <summary>
/// Route planner (graphics mock /mnt/project-files/route-planner/route-planner-mock.png; replaces the old New-trade-route
/// form). A full sheet: a steps strip, a map on the left where you click the origin and then the destination, a ledger
/// of every good for that pair on the right (best first), and a footer with the load, orders, risk, news age and the
/// profit of one load. Ports abroad can be picked only where the house keeps an agency (ADR-024).
/// A standing route ships its load once a month, so "a trip" and "a month" are the same here.
/// </summary>
public partial class RouteDialog : VBoxContainer
{
    private readonly GameSession _game;
    private readonly Action<SimCommand> _submit;
    public event Action? Cancelled;

    private string? _from, _to, _good, _hintOverride;
    private bool _pickingTo;          // which end the next map click sets
    private bool _buy = true, _sell = true, _insure;
    private List<GoodLine> _lines = new();
    private long _month = -1;

    private readonly HBoxContainer _steps = new();
    private readonly MapView _map = new() { MouseFilter = MouseFilterEnum.Stop };
    private readonly HBoxContainer _way = new();
    private readonly Label _hint, _tableHead, _footnote;
    private readonly VBoxContainer _rows = new();
    private readonly HBoxContainer _footer = new();
    private readonly SpinBox _qty = new() { MinValue = 0, MaxValue = 100_000_000, Step = 1, Value = 0, SelectAllOnFocus = true };
    private readonly Label _qtyNote, _risk, _riskNote, _news, _newsNote, _profit, _profitNote;
    private readonly CheckBox _buyBox, _sellBox, _insureBox;
    private readonly Button _create;

    private static Color Faint => Palette.InkFaint;

    public RouteDialog(GameSession game, Action<SimCommand> submit)
    {
        _game = game;
        _submit = submit;
        SizeFlagsVertical = SizeFlags.ExpandFill;
        AddThemeConstantOverride("separation", Kit.Px(14));

        // ── Title row and steps.
        var head = new HBoxContainer();
        head.AddThemeConstantOverride("separation", Kit.Px(20));
        head.AddChild(Kit.Label("Route planner", Kit.Display, 44, Palette.Ink));
        var sub = Kit.Label("A standing order to carry goods between two towns, every month, until you stop it", Kit.Italic, 20, Palette.InkSoft);
        sub.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        sub.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        head.AddChild(sub);
        var back = PlanButton("‹ Back to the map", () => Cancelled?.Invoke());
        back.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        head.AddChild(back);
        AddChild(head);
        _steps.AddThemeConstantOverride("separation", Kit.Px(14));
        AddChild(_steps);

        // ── Body: map | ledger.
        var body = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        body.AddThemeConstantOverride("separation", Kit.Px(32));
        AddChild(body);

        var left = new VBoxContainer { CustomMinimumSize = new Vector2(Kit.Px(740), 0) };
        left.AddThemeConstantOverride("separation", Kit.Px(10));
        var mapFrame = new PanelContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        mapFrame.AddThemeStyleboxOverride("panel", UiTheme.Box(Palette.Sea, Palette.Ink, 2, 0, 2, 2));
        _map.ShowLegend = false;
        _map.ShowPort = game.HasAgency;
        _map.FitPlan = true;
        _map.Bind(game);
        _map.CityClicked += PickTown;
        mapFrame.AddChild(_map);
        left.AddChild(mapFrame);
        _way.AddThemeConstantOverride("separation", Kit.Px(10));
        left.AddChild(_way);
        _hint = Kit.Label("", Kit.Italic, 18, Palette.InkSoft, true);
        left.AddChild(_hint);
        body.AddChild(left);

        var right = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        right.AddThemeConstantOverride("separation", Kit.Px(6));
        _tableHead = Kit.Label("", Kit.Caps, 14, Palette.InkSoft);
        right.AddChild(_tableHead);
        right.AddChild(Header());
        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        _rows.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _rows.AddThemeConstantOverride("separation", 0);
        scroll.AddChild(_rows);
        right.AddChild(scroll);
        _footnote = Kit.Label("Your own goods first (gilt tags), then the rest by profit. Per month is one load at the size that pays best today. Greyed goods lose money here.",
            Kit.Italic, 17, Palette.InkSoft, true);
        right.AddChild(_footnote);
        body.AddChild(right);

        // ── Footer.
        AddChild(new ColorRect { Color = Palette.Ink, CustomMinimumSize = new Vector2(0, 2) });
        _footer.AddThemeConstantOverride("separation", Kit.Px(44));
        AddChild(_footer);

        _qty.CustomMinimumSize = new Vector2(Kit.Px(190), Kit.Px(52));
        _qty.Alignment = HorizontalAlignment.Center;
        _qty.GetLineEdit().AddThemeFontOverride("font", Kit.Sans);
        _qty.GetLineEdit().AddThemeFontSizeOverride("font_size", Kit.Px(26));
        _qty.ValueChanged += _ => UpdateFooter();
        var stepper = new HBoxContainer();
        stepper.AddThemeConstantOverride("separation", 0);
        stepper.AddChild(PlanButton("−", () => _qty.Value = Math.Max(0, _qty.Value - _qty.Step * 10)));
        stepper.AddChild(_qty);
        stepper.AddChild(PlanButton("+", () => _qty.Value += _qty.Step * 10));
        stepper.AddChild(Ui.Spacer(Kit.Px(8)));
        stepper.AddChild(PlanButton("Best", () => { if (Line() is { BestQty: > 0 } l) _qty.Value = l.BestQty; }, tip: "The load that nets the most at today's prices"));
        _qtyNote = Kit.Label("", Kit.Caps, 13, new Color("8A6A22"));
        _footer.AddChild(Block("Load each month", stepper, _qtyNote));

        _buyBox = Check("Buy there", v => { _buy = v; UpdateFooter(); }, "Buy at the origin market, after using what your warehouse there holds");
        _sellBox = Check("Sell here", v => { _sell = v; UpdateFooter(); }, "Sell on arrival; otherwise the goods wait in your warehouse (e.g. for your works there)");
        _insureBox = Check("Insure", v => { _insure = v; Recompute(); }, "Insurance at Lloyd's: premium = risk × 1.3 of the cargo's cost, repaid in full if lost");
        _insureBox.AddThemeColorOverride("font_color", Palette.Prussian);
        var orders = new HBoxContainer();
        orders.AddThemeConstantOverride("separation", Kit.Px(16));
        orders.AddChild(_buyBox); orders.AddChild(_sellBox); orders.AddChild(_insureBox);
        _footer.AddChild(Block("Orders", orders, null));

        _risk = Kit.Label("", Kit.Bold, 30, Palette.Ink);
        _riskNote = Kit.Label("loss a trip", Kit.Italic, 17, Palette.InkSoft);
        _riskNote.SizeFlagsVertical = SizeFlags.ShrinkEnd;
        var riskRow = new HBoxContainer();
        riskRow.AddChild(_risk); riskRow.AddChild(_riskNote);
        _footer.AddChild(Block("Risk", riskRow, null, "Share of cargoes lost to wreck, capture or blockade on this way"));

        _news = Kit.Label("", Kit.Bold, 26, Palette.Umber);
        _newsNote = Kit.Label("", Kit.Italic, 16, Palette.InkSoft);
        _footer.AddChild(Block("News", _news, _newsNote, "How old the far market's prices are when the news arrives: by post and packet until the telegraph"));

        _footer.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        _profit = Kit.Label("", Kit.Display, 52, Palette.ProfitText);
        _profit.HorizontalAlignment = HorizontalAlignment.Right;
        _profitNote = Kit.Label("", Kit.Italic, 16, Palette.InkSoft);
        _profitNote.HorizontalAlignment = HorizontalAlignment.Right;
        var pcol = new VBoxContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter };
        pcol.AddThemeConstantOverride("separation", 0);
        pcol.AddChild(_profit); pcol.AddChild(_profitNote);
        _footer.AddChild(pcol);
        _create = PlanButton("Create route ›", Submit, primary: true);
        _create.CustomMinimumSize = new Vector2(Kit.Px(250), Kit.Px(66));
        _create.AddThemeFontOverride("font", Kit.Bold);
        _create.AddThemeFontSizeOverride("font_size", Kit.Px(26));
        _create.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _footer.AddChild(_create);

        _game.Changed += () =>
        {
            if (!IsInsideTree() || !IsVisibleInTree()) return;
            _map.QueueRedraw();
            if (_game.Snap.Tick / GameClock.DaysPerMonth != _month) Recompute();
        };
    }

    // ───────────────────────── Public ─────────────────────────

    /// <summary>Opens the planner from a town (and optionally a destination and a good).</summary>
    public void Reset(string fromCity, string? to = null, string? good = null)
    {
        _from = MayUse(fromCity) ? fromCity : _game.Player.HomeCity;
        _to = to != null && to != _from && MayUse(to) ? to : null;
        _good = good;
        _pickingTo = true;
        _hintOverride = null;
        _qty.Value = 0;
        Recompute();
    }

    /// <summary>A town clicked on the map.</summary>
    public void PickTown(string id)
    {
        _hintOverride = null;
        if (!MayUse(id))
        {
            var e = _game.Data.Economy;
            _hintOverride = $"No agency at {_game.City(id).Name}. Open one in Intelligence › Overseas ({Ui.Money(e.AgencyFeeFarthings)}, then {Ui.Money(e.AgencyUpkeepPerMonthFarthings)} a month), then plan a route there.";
            Sync();
            return;
        }
        if (_pickingTo) { if (id == _from) _from = _to; _to = id; }
        else { if (id == _to) _to = _from; _from = id; _pickingTo = true; }
        if (_from == null) { _from = _to; _to = null; _pickingTo = true; }
        _qty.Value = 0;
        Recompute();
    }

    // ───────────────────────── Data ─────────────────────────

    private bool MayUse(string city) => _game.HasAgency(city);

    private GoodLine? Line() => _lines.FirstOrDefault(l => l.Good.Id == _good);

    /// <summary>Your own output by default (what your works made last month), else the best load, else ten lots.</summary>
    private static long DefaultQty(GoodLine l) => l.MadeFrom > 0 ? l.MadeFrom : l.UsedTo > 0 ? l.UsedTo : l.BestQty > 0 ? l.BestQty : Ui.Lot(l.Good) * 10;

    private string Name(string? id) => id == null ? "" : _game.City(id).Name;

    private void Recompute()
    {
        _month = _game.Snap.Tick / GameClock.DaysPerMonth;
        _lines = _from != null && _to != null && _from != _to ? RoutePlan.Lines(_game, _from, _to, _insure) : new List<GoodLine>();
        if (_lines.Count > 0 && Line() == null) _good = _lines[0].Good.Id;
        if (Line() is { } line && _qty.Value <= 0) { _buy = line.MadeFrom <= 0; _qty.Value = DefaultQty(line); }
        Sync();
    }

    // ───────────────────────── Layout ─────────────────────────

    private void Sync()
    {
        var line = Line();
        Ui.Clear(_steps);
        int at = _from == null || !_pickingTo ? 1 : _to == null ? 2 : 3;
        AddStep(1, _from == null ? "From" : $"From {Name(_from)}", at, () => { _pickingTo = false; Sync(); });
        AddStep(2, _to == null ? "To" : $"To {Name(_to)}", at, () => { _pickingTo = true; Sync(); });
        AddStep(3, line == null ? "Pick a good" : line.Good.Name, at, null);
        AddStep(4, "Load and go", at, null);

        _map.Select(null);
        _map.SetPlan(_from, _to, line?.Leg.Path ?? Array.Empty<string>(),
            line is { Leg.Reachable: true } ? $"{line.Leg.Modes} · {Ui.Days(line.Leg.LagDays)}" : null);
        _map.SetPlanNotes(TownNote(_from), TownNote(_to));
        Ui.Clear(_way);
        if (line is { Leg.Reachable: true })
        {
            var leg = line.Leg;
            _way.AddChild(Kit.Label("WAY", Kit.Caps, 14, Palette.InkSoft));
            var chip = Kit.Label($"{leg.Modes} · {Ui.Days(leg.LagDays)} · {Ui.Money(leg.CarriagePerUnit * Ui.Lot(line.Good))}/{Ui.PerUnit(line.Good)}".ToUpperInvariant(), Kit.Caps, 15, Palette.Ink);
            var sb = new StyleBoxFlat { BgColor = Palette.PaperLight, BorderColor = Palette.Prussian, ContentMarginLeft = 10, ContentMarginRight = 10, ContentMarginTop = 3, ContentMarginBottom = 3 };
            sb.SetBorderWidthAll(2);
            chip.AddThemeStyleboxOverride("normal", sb);
            chip.TooltipText = "The cheapest way for this good today: " + string.Join(" → ", leg.Path.Select(Name));
            chip.MouseFilter = MouseFilterEnum.Stop;
            _way.AddChild(chip);
            if (leg.SpareTonnesPerMonth != long.MaxValue)
                _way.AddChild(Kit.Label($"room for {Ui.Qty(leg.SpareTonnesPerMonth)} t a month", Kit.Italic, 16, Palette.InkSoft));
        }
        string closed = line?.Leg.ClosedBecause is { } why ? $" Closed to private traders now ({why}); the route waits until it opens." : "";
        string guide = !_pickingTo || _from == null ? "Click the town to ship from." : _to == null ? $"Now click where to ship to from {Name(_from)}." : "Click a town to change the destination, or step 1 to change the origin.";
        guide += _game.OverseasOpen ? " Ports abroad show where you keep an agency." : " Ports abroad open once you keep an agency there.";
        _hint.Text = (_hintOverride ?? guide) + closed;
        _hint.AddThemeColorOverride("font_color", _hintOverride != null || closed != "" ? Palette.LossText : Palette.InkSoft);

        _tableHead.Text = _from != null && _to != null ? $"What pays on this way  ·  {Name(_from)} → {Name(_to)}  ·  best first  ·  click a row to pick".ToUpperInvariant() : "WHAT PAYS ON THIS WAY";
        Ui.Clear(_rows);
        if (_from == null || _to == null)
            _rows.AddChild(Kit.Label(_from == null ? "Click a town on the map to ship from." : $"Now click a town to ship to from {Name(_from)}.", Kit.Italic, 26, Palette.InkSoft, true));
        else if (_lines.Count == 0)
            _rows.AddChild(Kit.Label("Nothing can be carried between these two.", Kit.Italic, 24, Palette.InkSoft, true));
        else
            foreach (var l in _lines) _rows.AddChild(Row(l));
        _footnote.Visible = _lines.Count > 0;
        UpdateFooter();
    }

    private void AddStep(int n, string text, int at, Action? onClick)
    {
        bool done = n < at, now = n == at;
        if (n > 1) _steps.AddChild(Kit.Label("—", Kit.Serif, 20, Faint));
        var c = done ? Palette.Ink : now ? Palette.Prussian : Faint;
        var row = new HBoxContainer { MouseFilter = onClick != null ? MouseFilterEnum.Stop : MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", Kit.Px(8));
        row.AddChild(new StepDot(n, done, c));
        var l = Kit.Label(text, Kit.Bold, 22, c);
        l.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        row.AddChild(l);
        if (onClick != null)
        {
            row.MouseDefaultCursorShape = CursorShape.PointingHand;
            row.TooltipText = "Click, then click a town on the map";
            row.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) onClick(); };
        }
        _steps.AddChild(row);
    }

    private void UpdateFooter()
    {
        var line = Line();
        _footer.Visible = line != null;
        if (line == null) return;
        var gd = line.Good;
        long lot = Math.Max(1, Ui.Lot(gd));
        _qty.Step = lot;
        _qty.Suffix = gd.Unit;
        long q = (long)_qty.Value;
        long avail = (line.MarketFrom ? line.StockFrom : 0) + line.Holding;
        _qtyNote.Text = line.MadeFrom > 0 && q == line.MadeFrom ? "= YOUR WORKS' OUTPUT" : line.UsedTo > 0 && q == line.UsedTo ? "= YOUR WORKS' USE THERE"
            : line.BestQty > 0 && q == line.BestQty ? "= THE BEST LOAD TODAY" : "";

        _buyBox.SetPressedNoSignal(_buy && line.MarketFrom);
        _buyBox.Disabled = !line.MarketFrom;
        _sellBox.SetPressedNoSignal(_sell && line.MarketTo);
        _sellBox.Disabled = !line.MarketTo;
        _insureBox.Visible = line.Leg.LossPermille > 0;
        _insureBox.SetPressedNoSignal(_insure);

        var leg = line.Leg;
        _risk.Text = leg.LossPermille > 0 ? $"{leg.LossPermille / 10.0:0.#}% " : "None";
        _risk.AddThemeColorOverride("font_color", leg.LossPermille >= 30 ? Palette.LossText : Palette.Ink);
        _riskNote.Visible = leg.LossPermille > 0;
        _news.Text = leg.NewsDays > 0 ? $"prices {Ui.Days(leg.NewsDays)} old" : "same-day prices";
        _newsNote.Text = leg.NewsDays > 0 ? $"{Name(_to)} price by the packet" : $"{Name(_to)} price by post or telegraph";

        var run = RoutePlan.Run(_game, _from!, _to!, gd, leg, q, _buy && line.MarketFrom, _sell && line.MarketTo, _insure && leg.LossPermille > 0);
        _create.Disabled = !leg.Reachable || q <= 0;
        if (!leg.Reachable) SetProfit("No way through", Palette.InkSoft, "no road, water or sea links these two for this good");
        else if (run is { } r)
        {
            string risk = r.Risk > 0 ? $" · {(_insure ? "insurance" : "losses")} {Ui.Money(r.Risk)}" : "";
            SetProfit($"{(r.Net >= 0 ? "+" : "−")}{Ui.Money(Math.Abs(r.Net))} a month", r.Net >= 0 ? Palette.ProfitText : Palette.LossText,
                "one load · " + (_buy && line.MarketFrom ? (avail > 0 ? $"{q * 100 / Math.Max(1, avail)}% of stock there" : "none for sale there") : "your own goods") + $" · carriage {Ui.Money(r.Carriage)}{risk}");
        }
        else
        {
            string what = !(_buy && line.MarketFrom) ? $"from your {Name(_from)} warehouse" : "";
            if (!(_sell && line.MarketTo)) what += (what == "" ? "" : " · ") + $"to your {Name(_to)} warehouse";
            SetProfit($"−{Ui.Money(leg.CarriagePerUnit * q)} a month", Palette.Ink, "carriage only · " + what);
        }
    }

    private void SetProfit(string big, Color c, string small)
    {
        _profit.Text = big;
        _profit.AddThemeColorOverride("font_color", c);
        _profitNote.Text = small;
    }

    // Column widths in mock px after the Good column: Buy | Sell | Carriage | Delivered | Margin | Per month | Stock.
    private static readonly float[] Cols = { 112, 112, 108, 116, 106, 124, 92 };
    private static readonly (string Text, string Tip)[] Heads =
    {
        ("Buy there", "What a lot costs you at the origin (the dealers' asking price)"), ("Sell here", "What a lot fetches at the destination (the dealers' bid)"),
        ("Carriage", "Freight and tolls per unit on this way, at this week's congestion"),
        ("Delivered", "What a unit costs you on the far quay: origin price plus carriage. Sell above it and the trip pays."),
        ("Margin", "What a lot fetches less its delivered cost, before your load's own effect on prices"),
        ("Per month", "Net of one month's load at the size that pays best today, after the load's own effect on both markets and expected losses"),
        ("Stock", "How much of the origin's stock that load would take"),
    };

    private static Control Header()
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 0);
        row.AddChild(Ui.Spacer(Kit.Px(12)));
        var f = Kit.Label("GOOD", Kit.Caps, 14, Palette.InkSoft);
        f.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        row.AddChild(f);
        for (int i = 0; i < Heads.Length; i++)
        {
            bool term = Heads[i].Text is "Carriage" or "Delivered" or "Stock";
            var c = Kit.Label(Heads[i].Text.ToUpperInvariant(), Kit.Caps, 14, term ? Palette.Prussian : Palette.InkSoft);
            c.HorizontalAlignment = HorizontalAlignment.Right;
            c.CustomMinimumSize = new Vector2(Kit.Px(Cols[i]), 0);
            c.TooltipText = Heads[i].Tip;
            c.MouseFilter = MouseFilterEnum.Stop;
            row.AddChild(c);
        }
        row.AddChild(Ui.Spacer(Kit.Px(16)));
        return row;
    }

    private Control Row(GoodLine l)
    {
        bool sel = l.Good.Id == _good;
        var gd = l.Good;
        long lot = Math.Max(1, Ui.Lot(gd));
        bool pays = l.Pays;
        Color ink = pays ? Palette.Ink : Faint;

        var card = new PanelContainer { MouseFilter = MouseFilterEnum.Stop, MouseDefaultCursorShape = CursorShape.PointingHand };
        var sb = new StyleBoxFlat { BgColor = sel ? new Color("E4EAEC") : new Color(0, 0, 0, 0), BorderColor = sel ? Palette.Prussian : Palette.PaperEdge, ContentMarginLeft = Kit.Px(10), ContentMarginRight = Kit.Px(14), ContentMarginTop = Kit.Px(9), ContentMarginBottom = Kit.Px(9) };
        if (sel) sb.SetBorderWidthAll(2); else sb.BorderWidthBottom = 1;
        card.AddThemeStyleboxOverride("panel", sb);
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 0);
        card.AddChild(row);

        var name = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, ClipContents = true };
        name.AddThemeConstantOverride("separation", Kit.Px(10));
        if (Kit.GoodIcon(gd.Id) is { } icon)
            name.AddChild(new TextureRect { Texture = icon, CustomMinimumSize = new Vector2(Kit.Px(36), Kit.Px(36)), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, Modulate = pays || l.Own ? Colors.White : new Color(1, 1, 1, 0.55f), SizeFlagsVertical = SizeFlags.ShrinkCenter });
        var titles = new VBoxContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter };
        titles.AddThemeConstantOverride("separation", 0);
        var line1 = new HBoxContainer();
        line1.AddThemeConstantOverride("separation", Kit.Px(8));
        var nl = Kit.Label(gd.Name, Kit.Bold, 23, pays || l.Own ? Palette.Ink : Faint);
        line1.AddChild(nl);
        string why = !l.Leg.Reachable ? "no way through" : !l.MarketFrom ? "no market there" : !l.MarketTo ? "no market here" : "/" + Ui.PerUnit(gd);
        var ul = Kit.Label(why, Kit.Italic, 17, Faint);
        ul.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        line1.AddChild(ul);
        titles.AddChild(line1);
        if (OwnNote(l) is { } own)
        {
            var tag = Kit.Label(own.ToUpperInvariant(), Kit.Caps, 13, new Color("8A6A22"));
            var tsb = new StyleBoxFlat { BgColor = new Color("F6EBCB"), BorderColor = Palette.Gilt, ContentMarginLeft = 8, ContentMarginRight = 8, ContentMarginTop = 1, ContentMarginBottom = 1, BorderWidthLeft = 3 };
            tag.AddThemeStyleboxOverride("normal", tsb);
            tag.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
            titles.AddChild(tag);
        }
        name.AddChild(titles);
        row.AddChild(name);

        string M(long farthings) => Ui.Money(farthings);
        string S(long v) => (v >= 0 ? "+" : "−") + Ui.Money(Math.Abs(v));
        row.AddChild(Fig(l.MarketFrom ? M(l.BuyLot) : "–", ink, 0));
        row.AddChild(Fig(l.MarketTo ? M(l.SellLot) : "–", ink, 1));
        row.AddChild(Fig(l.Leg.Reachable ? M(l.CarriageLot) : "–", ink, 2));
        row.AddChild(Fig(l.Tradeable ? M(l.Delivered) : "–", ink, 3));
        row.AddChild(Fig(l.Tradeable ? S(l.Margin) : "–", l.Tradeable && l.Margin > 0 ? Palette.ProfitText : Faint, 4));
        // Per month: the best load's net; for goods that never pay, what a small load loses.
        long shown = pays ? l.BestNet : l.SmallNet;
        var pm = Fig(l.Tradeable ? S(shown) : "–", pays ? Palette.ProfitText : Faint, 5, Kit.Bold, 24);
        row.AddChild(pm);
        var barBox = new CenterContainer { CustomMinimumSize = new Vector2(Kit.Px(Cols[6]), 0), MouseFilter = MouseFilterEnum.Pass };
        long avail = l.StockFrom + l.Holding;
        barBox.AddChild(new StockBar(avail > 0 && pays ? Math.Min(1f, (float)l.BestQty / avail) : 0));
        row.AddChild(barBox);

        card.TooltipText = !l.Tradeable ? "" :
            $"{gd.Name} delivered to {Name(_to)} costs {M(l.Delivered)} a {Ui.PerUnit(gd)}: {M(l.BuyLot)} to buy in {Name(_from)} plus carriage {M(l.CarriageLot)}. It fetches {M(l.SellLot)} there.\n"
            + (pays ? $"Best load {Ui.Qty(l.BestQty)} {gd.Unit} a month ({Ui.Qty(l.StockFrom)} for sale)." : $"A load of {Ui.Qty(lot * 10)} {gd.Unit} loses money at today's prices.");
        card.GuiInput += e =>
        {
            if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
            {
                if (_good != gd.Id) { _good = gd.Id; _buy = l.MadeFrom <= 0; _qty.Value = DefaultQty(l); Sync(); }
                card.AcceptEvent();
            }
        };
        return card;
    }

    /// <summary>"you make 6,400 yd a month · your works there use 2,000": your own works' part in this good on this route.</summary>
    private string? OwnNote(GoodLine l)
    {
        var parts = new List<string>();
        if (l.MadeFrom > 0) parts.Add($"you make {Ui.Qty(l.MadeFrom)} {l.Good.Unit} a month here");
        if (l.UsedTo > 0) parts.Add($"your works there use {Ui.Qty(l.UsedTo)} {l.Good.Unit} a month");
        return parts.Count > 0 ? string.Join(" · ", parts) : null;
    }

    /// <summary>For the map's gilt plate: what your works in a town made and used last month (up to two goods each).</summary>
    private string? TownNote(string? city)
    {
        if (city == null) return null;
        var flows = RoutePlan.OwnFlows(_game, city);
        string Q(string id, long q) => $"{Ui.Qty(q)} {_game.Good(id).Unit} {_game.Good(id).Name.ToLowerInvariant()}";
        var made = flows.Where(kv => kv.Value.Made > 0).Select(kv => Q(kv.Key, kv.Value.Made)).ToList();
        var used = flows.Where(kv => kv.Value.Used > 0).Select(kv => Q(kv.Key, kv.Value.Used)).ToList();
        var lines = new List<string>();
        if (made.Count > 0) lines.Add(string.Join(", ", made.Take(2)) + " a month");
        if (used.Count > 0) lines.Add("use " + string.Join(", ", used.Take(2)));
        return lines.Count == 0 ? null : string.Join("\n", lines);
    }

    private static Label Fig(string text, Color c, int col, Font? font = null, float size = 21)
    {
        var l = Kit.Label(text, font ?? Kit.Sans, size, c);
        l.HorizontalAlignment = HorizontalAlignment.Right;
        l.CustomMinimumSize = new Vector2(Kit.Px(Cols[col]), 0);
        l.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        return l;
    }

    private static Control Block(string caption, Control main, Control? note, string? tip = null)
    {
        var col = new VBoxContainer { TooltipText = tip ?? "", MouseFilter = tip != null ? MouseFilterEnum.Stop : MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        col.AddThemeConstantOverride("separation", Kit.Px(4));
        col.AddChild(Kit.Label(caption.ToUpperInvariant(), Kit.Caps, 14, Palette.InkSoft));
        col.AddChild(main);
        if (note != null) col.AddChild(note);
        return col;
    }

    private static CheckBox Check(string text, Action<bool> onToggle, string tip)
    {
        var b = new CheckBox { Text = text, TooltipText = tip, FocusMode = FocusModeEnum.None };
        b.AddThemeFontOverride("font", Kit.Serif);
        b.AddThemeFontSizeOverride("font_size", Kit.Px(22));
        foreach (var c in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_hover_pressed_color" }) b.AddThemeColorOverride(c, Palette.Ink);
        b.Toggled += v => onToggle(v);
        return b;
    }

    private static StyleBox Nine(string file, int content)
    {
        string path = "res://assets/ui/png/" + file;
        if (!ResourceLoader.Exists(path)) return UiTheme.Box(Palette.PaperLight, Palette.PaperEdge, 1, 0, content, content);
        var sb = new StyleBoxTexture { Texture = GD.Load<Texture2D>(path) };
        sb.SetTextureMarginAll(6);
        sb.SetContentMarginAll(content);
        return sb;
    }

    /// <summary>The mock's parchment button, or the dark Prussian primary.</summary>
    private static Button PlanButton(string text, Action onPress, bool primary = false, string? tip = null)
    {
        var b = new Button { Text = text, TooltipText = tip ?? "", FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(0, Kit.Px(52)) };
        b.Pressed += onPress;
        b.AddThemeFontOverride("font", Kit.Serif);
        b.AddThemeFontSizeOverride("font_size", Kit.Px(22));
        string p = primary ? "button_primary_" : "button_";
        b.AddThemeStyleboxOverride("normal", Nine(p + "normal.png", Kit.Px(16)));
        b.AddThemeStyleboxOverride("hover", Nine(p + "hover.png", Kit.Px(16)));
        b.AddThemeStyleboxOverride("pressed", Nine(p + "pressed.png", Kit.Px(16)));
        b.AddThemeStyleboxOverride("disabled", Nine("button_disabled.png", Kit.Px(16)));
        var ink = primary ? Palette.PaperLight : Palette.Ink;
        foreach (var c in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color" }) b.AddThemeColorOverride(c, ink);
        b.AddThemeColorOverride("font_disabled_color", Palette.InkFaint);
        return b;
    }

    private void Submit()
    {
        var line = Line();
        if (line == null || _from == null || _to == null || _from == _to) return;
        _submit(new CreateRouteCommand(_game.Tick, _game.Me, _from, _to, line.Good.Id, (long)_qty.Value,
            _buy && line.MarketFrom, _sell && line.MarketTo, _insure && line.Leg.LossPermille > 0));
    }

    /// <summary>Numbered step disc: filled when done, a ring otherwise.</summary>
    private sealed partial class StepDot : Control
    {
        private readonly int _n;
        private readonly bool _filled;
        private readonly Color _c;
        public StepDot() : this(1, false, Palette.Ink) { }
        public StepDot(int n, bool filled, Color c)
        {
            _n = n; _filled = filled; _c = c;
            CustomMinimumSize = new Vector2(Kit.Px(30), Kit.Px(30));
            SizeFlagsVertical = SizeFlags.ShrinkCenter;
            MouseFilter = MouseFilterEnum.Ignore;
        }
        public override void _Draw()
        {
            var ctr = Size / 2;
            float r = Size.X / 2 - 1;
            if (_filled) DrawCircle(ctr, r, _c); else DrawArc(ctr, r, 0, Mathf.Tau, 32, _c, 2, true);
            Kit.Text(this, Kit.Sans, Kit.Px(16), new Vector2(ctr.X, ctr.Y + Kit.Px(6)), _n.ToString(System.Globalization.CultureInfo.InvariantCulture), _filled ? Palette.PaperLight : _c, HorizontalAlignment.Center);
        }
    }

    /// <summary>Small bar: share of the origin's stock the best load takes.</summary>
    private sealed partial class StockBar : Control
    {
        private readonly float _share;
        public StockBar() : this(0) { }
        public StockBar(float share) { _share = share; CustomMinimumSize = new Vector2(Kit.Px(66), Kit.Px(10)); MouseFilter = MouseFilterEnum.Ignore; }
        public override void _Draw()
        {
            var r = new Rect2(Vector2.Zero, Size);
            DrawRect(r, Palette.PaperDeep);
            if (_share > 0) DrawRect(new Rect2(0, 0, Size.X * _share, Size.Y), Palette.SapGreen);
            DrawRect(r, Palette.InkFaint, false, 1);
        }
    }
}
