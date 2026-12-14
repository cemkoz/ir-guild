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
/// A standing route splits its monthly target between weekly departures.
/// </summary>
public partial class RouteDialog : VBoxContainer
{
    private readonly GameSession _game;
    private readonly Action<SimCommand> _submit;
    public event Action? Cancelled;

    private string? _from, _to, _good, _hintOverride;
    private enum Step { From = 1, To, Cargo }
    private Step _step;
    private bool _buy = true, _sell = true, _insure;
    private bool _fromStock; // Outbound works orders use our warehouse, never the origin market.
    private GoodsList? _routeGoods;
    private List<GoodLine> _lines = new();
    private long _month = -1;
    private readonly VBoxContainer _supply = new() { Visible = false, SizeFlagsVertical = SizeFlags.ExpandFill };
    private Action? _refreshSupply;

    private readonly HFlowContainer _steps = new();
    private readonly MapView _map = new() { MouseFilter = MouseFilterEnum.Stop };
    private readonly HFlowContainer _way = new();
    private readonly Label _hint, _tableHead, _footnote;
    private readonly Control _columnTitles;
    private readonly VBoxContainer _rows = new();
    private readonly HFlowContainer _footer = new();
    private readonly SpinBox _qty = new() { MinValue = 0, MaxValue = 100_000_000, Step = 1, Value = 0, SelectAllOnFocus = true };
    private readonly Label _qtyNote, _risk, _riskNote, _profit, _profitNote;
    private readonly CheckBox _buyBox, _insureBox;
    private readonly Button _toWarehouse, _toOffer, _best;
    private readonly SpinBox _floor = MoneyBox(), _cap = MoneyBox();
    private readonly Label _atTo, _atFrom, _floorUnit, _capUnit, _sub;
    private readonly HBoxContainer _floorRow;
    private readonly Control _riskBlock;
    private string? _pricedFor; // good + towns the floor and cap defaults were set for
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
        _sub = Kit.Label("Monthly target · weekly departures", Kit.Italic, 20, Palette.InkSoft);
        _sub.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _sub.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _sub.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        head.AddChild(_sub);
        var back = PlanButton("‹ Back", () => Cancelled?.Invoke());
        back.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        head.AddChild(back);
        AddChild(head);
        _steps.AddThemeConstantOverride("h_separation", Kit.Px(14));
        AddChild(_steps);

        // ── Body: map | ledger.
        var body = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        body.AddThemeConstantOverride("separation", Kit.Px(32));
        AddChild(body);

        var left = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsStretchRatio = 0.66f };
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
        _way.AddThemeConstantOverride("h_separation", Kit.Px(10));
        left.AddChild(_way);
        _hint = Kit.Label("", Kit.Italic, 18, Palette.InkSoft, true);
        left.AddChild(_hint);
        body.AddChild(left);

        var right = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        right.AddThemeConstantOverride("separation", Kit.Px(6));
        _tableHead = Kit.Label("", Kit.Caps, 16, Palette.InkSoft, true);
        right.AddChild(_tableHead);
        _columnTitles = Header();
        right.AddChild(_columnTitles);
        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.ShowNever, VerticalScrollMode = ScrollContainer.ScrollMode.Reserve };
        _rows.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _rows.AddThemeConstantOverride("separation", 0);
        scroll.AddChild(_rows);
        right.AddChild(scroll);
        _footnote = Kit.Label("Your goods first. Monthly profit assumes today’s best load. Grey rows show a loss.",
            Kit.Italic, 17, Palette.InkSoft, true);
        right.AddChild(_footnote);
        body.AddChild(right);

        // ── Footer.
        AddChild(new ColorRect { Color = Palette.Ink, CustomMinimumSize = new Vector2(0, 2) });
        _footer.AddThemeConstantOverride("h_separation", Kit.Px(14));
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
        _best = PlanButton("Best", () => { if (Line() is { BestQty: > 0 } l) _qty.Value = l.BestQty; }, tip: "The load that nets the most at today's prices");
        stepper.AddChild(_best);
        _qtyNote = Kit.Label("", Kit.Caps, 13, new Color("8A6A22"));
        _footer.AddChild(Block("Load each month", stepper, _qtyNote));

        // At the destination: into the warehouse, or on offer at the market with a floor (ADR-027: sales clear at the market's pace).
        var seg = new HBoxContainer();
        seg.AddThemeConstantOverride("separation", 0);
        _toWarehouse = Segment("To my warehouse", () => { _sell = false; UpdateFooter(); }, "The goods wait in your warehouse there: for your works, or for an order to send or offer them");
        _toOffer = Segment("Put on offer", () => { _sell = true; UpdateFooter(); }, "On arrival the goods go on offer at the market and sell over the following weeks, as fast as the town takes them");
        seg.AddChild(_toWarehouse); seg.AddChild(_toOffer);
        _floorUnit = Kit.Label("", Kit.Serif, 20, Palette.InkSoft);
        _floorRow = new HBoxContainer();
        _floorRow.AddThemeConstantOverride("separation", Kit.Px(8));
        _floorRow.AddChild(Kit.Label("no lower than", Kit.Serif, 20, Palette.Ink));
        _floorRow.AddChild(_floor); _floorRow.AddChild(_floorUnit);
        _floorRow.TooltipText = "The least you take: goods wait on offer while the bid is lower";
        var toCol = new VBoxContainer();
        toCol.AddThemeConstantOverride("separation", Kit.Px(6));
        toCol.AddChild(seg); toCol.AddChild(_floorRow);
        var toBlock = Block("At", toCol, null);
        _atTo = (Label)toBlock.GetChild(0);
        _footer.AddChild(toBlock);

        // At the origin: buy what the warehouse lacks, within a cap; insure the cargo where the way is risky.
        _buyBox = Check("Buy if short, no dearer than", v => { _buy = v; UpdateFooter(); }, "Buy at the origin market what your warehouse there cannot supply, but never above this price");
        _capUnit = Kit.Label("", Kit.Serif, 20, Palette.InkSoft);
        var buyRow = new HBoxContainer();
        buyRow.AddThemeConstantOverride("separation", Kit.Px(8));
        buyRow.AddChild(_buyBox); buyRow.AddChild(_cap); buyRow.AddChild(_capUnit);
        _insureBox = Check("Insure", v => { _insure = v; Recompute(); }, "@term:insurance");
        _insureBox.AddThemeColorOverride("font_color", Palette.Prussian);
        var fromCol = new VBoxContainer();
        fromCol.AddThemeConstantOverride("separation", Kit.Px(6));
        fromCol.AddChild(buyRow); fromCol.AddChild(_insureBox);
        var fromBlock = Block("At", fromCol, null);
        _atFrom = (Label)fromBlock.GetChild(0);
        _footer.AddChild(fromBlock);

        _risk = Kit.Label("", Kit.Bold, 30, Palette.Ink);
        _riskNote = Kit.Label("loss a trip", Kit.Italic, 17, Palette.InkSoft);
        _riskNote.SizeFlagsVertical = SizeFlags.ShrinkEnd;
        var riskRow = new HBoxContainer();
        riskRow.AddChild(_risk); riskRow.AddChild(_riskNote);
        // Risk shows only on risky ways (sea), next to Insure: inland the footer stays short.
        _riskBlock = Block("Risk", riskRow, null, "Share of cargoes lost to wreck, capture or blockade on this way");
        _footer.AddChild(_riskBlock);

        // News age sits on the way line under the map (the footer must fit 1280 px).

        _footer.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        _profit = Kit.Label("", Kit.Display, 52, Palette.ProfitText);
        _profit.HorizontalAlignment = HorizontalAlignment.Right;
        _profitNote = Kit.Label("", Kit.Italic, 16, Palette.InkSoft);
        _profitNote.HorizontalAlignment = HorizontalAlignment.Right;
        var pcol = new VBoxContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter };
        pcol.AddThemeConstantOverride("separation", 0);
        pcol.AddChild(_profit); pcol.AddChild(_profitNote);
        _footer.AddChild(pcol);
        _create = PlanButton("Save as order ›", Submit, primary: true, tip: "Save it among your standing orders: it runs every month until you stop it");
        _create.CustomMinimumSize = new Vector2(Kit.Px(250), Kit.Px(66));
        _create.AddThemeFontOverride("font", Kit.Bold);
        _create.AddThemeFontSizeOverride("font_size", Kit.Px(26));
        _create.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _footer.AddChild(_create);

        AddChild(_supply);
        _game.Changed += () =>
        {
            if (!IsInsideTree() || !IsVisibleInTree()) return;
            if (_refreshSupply != null)
            {
                if (_game.NewWeek) _refreshSupply();
                return;
            }
            _map.QueueRedraw();
            if (_game.Snap.Tick / GameClock.DaysPerMonth != _month) Recompute();
        };
    }

    // ───────────────────────── Public ─────────────────────────

    /// <summary>Opens a blank planner from Britain, or one prefilled by a town or works.</summary>
    public void Reset(string? fromCity, string? to = null, string? good = null, long? desiredQuantity = null, bool fromStock = false)
    {
        _refreshSupply = null;
        Ui.Clear(_supply);
        _fromStock = fromStock;
        bool inbound = !fromStock && desiredQuantity.HasValue && to != null && good != null;
        foreach (Control control in GetChildren()) control.Visible = control == _supply ? inbound : !inbound;
        if (inbound)
        {
            OpenSupply(to!, good!, desiredQuantity!.Value);
            return;
        }
        _pricedFor = null;
        _buy = !fromStock;
        _sell = true;
        _best.Visible = !fromStock;
        _insure = false;
        _from = !string.IsNullOrEmpty(fromCity) && MayUse(fromCity) ? fromCity : null;
        _to = to != null && to != _from && MayUse(to) ? to : null;
        _good = good;
        _step = _from == null ? Step.From : _to == null ? Step.To : Step.Cargo;
        _hintOverride = null;
        _lines.Clear(); // The quantity change must not quote the previous route.
        _qty.Value = fromStock ? desiredQuantity.GetValueOrDefault() : 0;
        Recompute();
    }


    // An input shortage already fixes both the good and the destination. Keep this path separate
    // from the speculative trade table so neither a profitable export nor Sell can become the default.
    private void OpenSupply(string destination, string good, long requested)
    {
        var g = _game;
        var gd = g.Good(good);
        var scroll = new ScrollContainer
        {
            SizeFlagsVertical = SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.ShowNever, VerticalScrollMode = ScrollContainer.ScrollMode.Reserve
        };
        var sheet = Ui.Column(14);
        scroll.AddChild(sheet);
        _supply.AddChild(scroll);
        string Qty(long n) => $"{Ui.Qty(n)} {gd.Unit}";
        var quantity = new SpinBox
        {
            MinValue = 1, MaxValue = Math.Max(100_000_000L, requested), Step = 1, Value = Math.Max(1, requested),
            SelectAllOnFocus = true, Suffix = gd.Unit, CustomMinimumSize = new Vector2(184, 42)
        };
        var buy = new CheckBox { ButtonPressed = true, Text = "Buy the shortfall", TooltipText = "Use stock from your own warehouse first. Buy only what is missing." };
        var insure = new CheckBox { Text = "Insure cargo", TooltipText = "@term:insurance" };
        var cap = MoneyBox();
        cap.TooltipText = $"Limit per {Ui.PerUnit(gd)}. Zero means no limit. A cap can reduce the load.";
        var suppliers = Ui.Column(6);
        var invoice = Ui.Column(7);
        var destinationNote = Ui.Label("", 14, Palette.InkSoft, true);
        RoutePlan.Supply? current = null;
        var submit = PlanButton("Save monthly order", Send, primary: true);
        var cancel = PlanButton("‹ Back", () => Cancelled?.Invoke());
        cancel.FocusMode = submit.FocusMode = FocusModeEnum.All;
        var title = Ui.Label($"Supply {Name(destination)} · {gd.Name}", 26, Palette.Ink, true);
        Ui.UseDisplayFont(title);
        sheet.AddChild(Ui.Row(title, cancel));
        var shipControls = Ui.Row(buy, Ui.Spacer(4), Ui.Label("Price cap", 14), cap, Ui.Label("/ " + Ui.PerUnit(gd), 14), insure);
        sheet.AddChild(Ui.Row(Ui.Caps("Quantity"), quantity, Ui.Spacer(8), shipControls));
        var localQuote = Ui.Column(6);
        var localPanel = new PanelContainer();
        localPanel.AddThemeStyleboxOverride("panel", UiTheme.Box(Palette.PaperLight, Palette.Gilt, 1, 0, 16, 12));
        localPanel.AddChild(localQuote);
        sheet.AddChild(localPanel);
        sheet.AddChild(Ui.Rule());

        var columns = Ui.Row(suppliers, new VSeparator(), invoice);
        columns.AddThemeConstantOverride("separation", 19);
        sheet.AddChild(columns);
        sheet.AddChild(Ui.Rule());
        sheet.AddChild(Ui.Row(destinationNote, submit));

        string? source = null;
        long Amount() => (long)quantity.Value;
        long Ceiling() => (long)Math.Round(cap.Value * 960 / Ui.Lot(gd));

        void Send()
        {
            if (current is not { } q || g.Player.Bankrupt) return;
            _submit(new CreateRouteCommand(g.Tick, g.Me, q.City, destination, good, Amount(),
                buy.ButtonPressed && q.HasMarket, false, insure.ButtonPressed && q.Way.LossPermille > 0,
                MaxBuyPrice: buy.ButtonPressed && q.HasMarket ? Ceiling() : 0));
        }

        void RefreshSupply()
        {
            Ui.Clear(suppliers);
            Ui.Clear(invoice);
            long wanted = Amount();
            var local = g.Market(destination, good);
            long here = local.Status == GoodStatus.Active ? Math.Min(local.Stock, wanted) : 0;
            long price = here > 0 ? g.Sim.QuoteBuy(destination, good, here) : 0;
            string posted = local.Status == GoodStatus.Active ? $"{Ui.UnitPrice(local.PriceFarthings, gd)} posted · {Qty(local.Stock)} on sale" : "No local market";
            var details = Ui.Column(6);
            details.AddChild(Ui.Caps(Name(destination) + " · buy once"));
            details.AddChild(Ui.Label(posted, 16, Palette.Ink, true));
            if (here > 0)
            {
                string cost = $"{Qty(here)} · {Ui.Money(price)} including the dealer’s margin and price impact";
                details.AddChild(Ui.Label(cost, 16, Palette.Prussian, true));
                if (here < wanted) details.AddChild(Ui.Italic($"{Qty(wanted - here)} still needed after buying all local stock.", 14, Palette.Umber, true));
                if (price > g.Player.Cash)
                    details.AddChild(Ui.Italic($"Cash {Ui.Money(g.Player.Cash)} · credit and stock may limit the fill.", 14, Palette.Umber, true));
            }
            var once = PlanButton(here > 0 ? $"Buy {Qty(here)} now" : "None available", () =>
                _submit(new BuyCommand(g.Tick, g.Me, destination, good, here)),
                primary: here > 0, tip: "One purchase into your warehouse, subject to available cash and credit. No standing order.");
            once.Disabled = here <= 0 || g.Player.Bankrupt || !g.HasAgency(destination) ||
                g.Player.Cash + g.Player.CreditLimit < g.Sim.QuoteBuy(destination, good, 1);
            once.FocusMode = FocusModeEnum.All;
            once.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            Ui.Clear(localQuote);
            localQuote.AddChild(Ui.Row(details, once));
            var quotes = RoutePlan.Suppliers(g, destination, gd, wanted, buy.ButtonPressed)
                .OrderByDescending(q => q.Units).ThenBy(q => q.Outlay).ThenBy(q => q.Way.LagDays).ToList();
            current = quotes.FirstOrDefault(q => q.City == source) ?? quotes.FirstOrDefault();
            source = current?.City;
            suppliers.AddChild(Ui.Caps(quotes.Count > 0 ? "Monthly supply   ·   Load   ·   Cash outlay" : "Supply by route"));
            foreach (var option in quotes)
            {
                var lead = $"{Name(option.City)}  ·  {Ui.Days(option.Way.LagDays)}";
                var load = option.Units > 0 ? $"{Qty(option.Units)}   {Ui.Money(option.Outlay)}" : "No stock or room";
                var button = Ui.Button((source == option.City ? "›  " : "") + lead + "     " + load,
                    () => { source = option.City; RefreshSupply(); },
                    $"{option.Way.Modes} · {Qty(option.Own)} of yours · {Qty(option.Buy)} to buy · carriage {Ui.Money(option.Freight)}");
                button.FocusMode = FocusModeEnum.All;
                button.CustomMinimumSize = new Vector2(0, 42);
                button.Alignment = HorizontalAlignment.Left;
                button.AddThemeFontOverride("font", Kit.Sans);
                button.AddThemeFontSizeOverride("font_size", Ui.Scale(14));
                button.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
                SegStyle(button, source == option.City);
                suppliers.AddChild(button);
            }
            if (quotes.Count > 0) suppliers.AddChild(Ui.Italic("Fullest loads first, then lowest outlay. Your own goods need no new purchase.", 13, Palette.InkSoft, true));
            var storage = g.Player.Warehouses?.FirstOrDefault(w => w.City == destination);
            long capacity = storage?.CapacityTonnes ?? g.Data.Economy.WarehouseBaseTonnes;
            long held = storage?.TonnesHeld ?? 0;
            long inbound = g.Snap.Shipments.Where(s => s.Firm == g.Me && s.To == destination && s.Good == good).Sum(s => s.Quantity);
            destinationNote.Text = $"{Name(destination)} warehouse · {Qty(g.Holding(destination, good))} in store · {Qty(inbound)} on the way · {held} t held · {capacity} t capacity";
            var active = current;
            shipControls.Visible = submit.Visible = active != null;
            submit.Disabled = active == null || g.Player.Bankrupt;
            insure.Visible = active is { Way.LossPermille: > 0 };
            cap.Editable = buy.ButtonPressed && active is { HasMarket: true };
            if (active == null)
            {
                suppliers.AddChild(Ui.Label("No other accessible town can supply this good by route.", 15, Palette.InkSoft, true));
                invoice.AddChild(Ui.Caps("Cash on hand"));
                invoice.AddChild(Ui.Label(Ui.Money(g.Player.Cash), 20, Palette.Ink));
                return;
            }
            var way = active.Way;
            invoice.AddChild(Ui.Caps("Monthly estimate · " + Name(active.City)));
            invoice.AddChild(Ui.Label($"{way.Modes} · {Ui.Days(way.LagDays)} in transit · delivered to storage", 15, Palette.Ink, true));
            void LineItem(string name, string value, bool total = false)
            {
                var label = Ui.Label(name, 15, null, true);
                var figure = Ui.Label(value, total ? 19 : 15, total ? Palette.Prussian : Palette.Ink);
                figure.AddThemeFontOverride("font", Kit.Sans);
                invoice.AddChild(Ui.Row(label, figure));
            }
            LineItem($"Own stock · {Qty(active.Kept)} reserved", Qty(active.Own));
            LineItem($"Buy {Qty(active.Buy)} of {Qty(active.MarketStock)} available", Ui.Money(active.Purchase));
            LineItem($"Carriage · {Qty(active.Units)}", Ui.Money(active.Freight));
            invoice.AddChild(Ui.Rule());
            LineItem("Purchase and carriage", Ui.Money(active.Outlay), true);

            var notes = new List<string>();
            if (active.Units < wanted) notes.Add($"Short by {Qty(wanted - active.Units)} at current stock and capacity.");
            if (active.Earlier > 0) notes.Add($"Earlier offers or sends for this stock: {active.Earlier}.");
            if (cap.Editable && Ceiling() > 0) notes.Add("The cap may reduce purchases. Figures are before the cap.");
            if (active.Outlay > g.Player.Cash) notes.Add($"Above cash on hand ({Ui.Money(g.Player.Cash)}). Credit or smaller loads may be needed.");
            if (way.LossPermille > 0)
                notes.Add($"Cargo risk {way.LossPermille / 10.0:0.#}% per trip." + (insure.ButtonPressed ? " Premium charged separately." : ""));
            if (held + gd.WeightTonnes.ToDecimal() * active.Units > capacity)
                notes.Add($"Beyond the free works yard and warehouse, storage costs {Ui.Money(g.Data.Economy.StoragePerTonneMonthFarthings)}/t a month.");
            if (g.Snap.Routes.Any(r => r.Firm == g.Me && r.From == source && r.To == destination && r.Good == good))
                notes.Add("A matching route exists. Saving adds another.");
            if (notes.Count > 0) invoice.AddChild(Ui.Label(string.Join(" ", notes), 14, Palette.Umber, true));
            invoice.AddChild(Ui.Italic($"Sends up to {Qty(wanted)} each month in weekly loads. Prices, carrier space and earlier orders can change the fill.", 13, Palette.InkSoft, true));
        }

        _refreshSupply = RefreshSupply;
        quantity.ValueChanged += _ => RefreshSupply();
        buy.Toggled += _ => RefreshSupply();
        insure.Toggled += _ => RefreshSupply();
        cap.ValueChanged += _ => RefreshSupply();
        RefreshSupply();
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
        string? oldFrom = _from;
        if (_step == Step.From)
        {
            if (id == _to) _to = _from;
            _from = id;
        }
        else if (id != _from) _to = id;
        else if (_to != null) (_from, _to) = (_to, _from);
        _step = _to == null ? Step.To : Step.Cargo;
        _lines.Clear();
        if (!_fromStock || _from != oldFrom) _qty.Value = 0;
        Recompute();
    }

    // ───────────────────────── Data ─────────────────────────

    private bool MayUse(string city) => _game.HasAgency(city);

    private GoodLine? Line() => _lines.FirstOrDefault(l => l.Good.Id == _good);

    private bool BuyAtOrigin(GoodLine line) => !_fromStock && line.MarketFrom && _buy;

    private long DefaultQty(GoodLine l) => l.MadeFrom > 0 ? l.MadeFrom : _fromStock ? l.Holding
        : l.UsedTo > 0 ? l.UsedTo : l.BestQty > 0 ? l.BestQty : Ui.Lot(l.Good) * 10;

    private string Name(string? id) => id == null ? "" : _game.City(id).Name;

    private void Recompute()
    {
        _month = _game.Snap.Tick / GameClock.DaysPerMonth;
        _routeGoods = null;
        _lines = new List<GoodLine>();
        if (_from != null && _to != null && _from != _to)
        {
            _routeGoods = new GoodsList(_game, GoodsView.Routes, _from, x => x.Tradable, allowStorage: true, destination: _to);
            _lines = RoutePlan.Lines(_game, _from, _to, _insure, _routeGoods.Items);
        }
        if (_fromStock && _good != null)
        {
            // Goods without a local market sort last in the usual comparison of trading margins.
            int index = _lines.FindIndex(l => l.Good.Id == _good);
            if (index > 0) { var selected = _lines[index]; _lines.RemoveAt(index); _lines.Insert(0, selected); }
        }
        else if (_lines.Count > 0 && Line() == null) _good = _lines[0].Good.Id;
        if (Line() is { } line && _qty.Value <= 0) { _buy = !_fromStock && line.MadeFrom <= 0; _qty.Value = DefaultQty(line); }
        Sync();
    }

    // ───────────────────────── Layout ─────────────────────────

    private void Sync()
    {
        var line = Line();
        Ui.Clear(_steps);
        void Edit(Step step)
        {
            _step = step;
            _hintOverride = null;
            Sync();
        }
        int at = (int)_step;
        AddStep(1, _from == null ? "Choose origin" : $"From {Name(_from)}", at, () => Edit(Step.From));
        AddStep(2, _to == null ? "Choose destination" : $"To {Name(_to)}", at, _from == null ? null : () => Edit(Step.To));
        var chosen = _game.Data.Goods.FirstOrDefault(x => x.Id == _good);
        AddStep(3, chosen?.Name ?? "Pick a good", at, null);
        if (line == null)
        {
            _sub.Text = "Monthly target · weekly departures";
            if (_from != null && chosen != null)
            {
                var source = _game.Market(_from, chosen.Id);
                _sub.Text = $"{chosen.Name} at {Name(_from)} · " + (source.Status == GoodStatus.Active ? Ui.UnitPrice(source.PriceFarthings, chosen) : "no local market");
            }
        }
        AddStep(4, "Load and where it goes", at, null);

        _map.Select(null);
        _map.SetPlan(_from, _to, line?.Leg.Path ?? Array.Empty<string>(),
            line is { Leg.Reachable: true } ? $"{line.Leg.Modes} · {Ui.Days(line.Leg.LagDays)}" : null);
        // A route close-up can hide the next town. Show all Britain while picking either end.
        if (_step != Step.Cargo) _map.FocusOn(null);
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
            var news = Kit.Label(leg.NewsDays > 0 ? $"· {Name(_to)} prices {Ui.Days(leg.NewsDays)} old" : "· same-day prices", Kit.Italic, 16, leg.NewsDays > 0 ? Palette.Umber : Palette.InkSoft);
            news.TooltipText = "How old the far market's prices are when the news arrives: by post and packet until the telegraph";
            news.MouseFilter = MouseFilterEnum.Stop;
            _way.AddChild(news);
        }
        string closed = line?.Leg.ClosedBecause is { } why ? $" Closed to private traders now ({why}); the route waits until it opens." : "";
        string guide = _step switch
        {
            Step.From => "Select an origin on the map.",
            Step.To => $"Choose a destination from {Name(_from)}.",
            _ => "Select a town to change the destination."
        };
        guide += _game.OverseasOpen ? " Ports abroad show where you keep an agency." : " Ports abroad open once you keep an agency there.";
        _hint.Text = (_hintOverride ?? guide) + closed;
        _hint.AddThemeColorOverride("font_color", _hintOverride != null || closed != "" ? Palette.Umber : Palette.InkSoft);

        _columnTitles.Visible = _tableHead.Visible = _from != null && _to != null;
        _tableHead.Text = _fromStock ? "SHIP FROM YOUR WAREHOUSE"
            : _from != null && _to != null ? $"{Name(_from)} → {Name(_to)}".ToUpperInvariant() : "WHAT PAYS ON THIS WAY";
        Ui.Clear(_rows);
        if (_from == null || _to == null)
        {
            var intro = Ui.Column(10);
            intro.AddChild(new TextureRect
            {
                Texture = GD.Load<Texture2D>("res://assets/ui/docks_plate.svg"),
                CustomMinimumSize = new Vector2(0, 165),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                MouseFilter = MouseFilterEnum.Ignore
            });
            var title = Kit.Label(_step == Step.From ? "New shipment" : $"Shipping from {Name(_from)}", Kit.Display, 36, Palette.Ink, true);
            title.HorizontalAlignment = HorizontalAlignment.Center;
            intro.AddChild(title);
            _rows.AddChild(intro);
        }
        else if (_lines.Count == 0)
            _rows.AddChild(Kit.Label("Nothing can be carried between these two.", Kit.Italic, 24, Palette.InkSoft, true));
        else
            foreach (var (rows, l) in _game.Sectors.Goods(_rows, "route", _lines, x => x.Good)) rows.AddChild(Row(l));
        if (_from != null && _to != null) _routeGoods?.AddToggle(_rows, Recompute);
        _footnote.Visible = !_fromStock && _lines.Count > 0;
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
        l.MouseFilter = MouseFilterEnum.Ignore;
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
        _qty.Step = 1;
        _qty.Suffix = gd.Unit;
        long q = (long)_qty.Value;
        long avail = (line.MarketFrom ? line.StockFrom : 0) + line.Holding;
        _qtyNote.Text = _fromStock ? $"{Ui.Qty(line.Holding)} {gd.Unit} IN STORE"
            : line.MadeFrom > 0 && q == line.MadeFrom ? "= YOUR WORKS' OUTPUT" : line.UsedTo > 0 && q == line.UsedTo ? "= YOUR WORKS' USE THERE"
            : line.BestQty > 0 && q == line.BestQty ? "= THE BEST LOAD TODAY" : "";

        bool buy = BuyAtOrigin(line);
        _buyBox.SetPressedNoSignal(buy);
        _buyBox.Disabled = _fromStock || !line.MarketFrom;
        _cap.Editable = buy;
        _insureBox.Visible = line.Leg.LossPermille > 0;
        _riskBlock.Visible = line.Leg.LossPermille > 0;
        _insureBox.SetPressedNoSignal(_insure);
        _atTo.Text = "AT " + Name(_to).ToUpperInvariant();
        _atFrom.Text = "AT " + Name(_from).ToUpperInvariant();
        bool offer = _sell && line.MarketTo;
        _toOffer.Disabled = !line.MarketTo;
        SegStyle(_toWarehouse, !offer);
        SegStyle(_toOffer, offer);
        _floorRow.Modulate = offer ? Colors.White : new Color(1, 1, 1, 0.35f);
        _floor.Editable = offer;
        _floorUnit.Text = "/ " + Ui.PerUnit(gd);
        _capUnit.Text = "/ " + Ui.PerUnit(gd);
        string key = gd.Id + _from + _to;
        if (_pricedFor != key)
        {
            // Defaults: take no less than 97% of today's bid there; pay no more than 107% of today's asking price here.
            _pricedFor = key;
            _floor.Value = line.MarketTo ? Math.Round(line.SellLot * 0.97 / 960.0, 3) : 0;
            _cap.Value = line.MarketFrom ? Math.Round(line.BuyLot * 1.07 / 960.0, 3) : 0;
        }
        _sub.Text = q > 0 ? $"{Ui.Qty(q)} {gd.Unit} {gd.Name.ToLowerInvariant()}/mo · weekly departures"
            : "Monthly target · weekly departures";

        var leg = line.Leg;
        _risk.Text = leg.LossPermille > 0 ? $"{leg.LossPermille / 10.0:0.#}% " : "None";
        _risk.AddThemeColorOverride("font_color", leg.LossPermille >= 30 ? Palette.Umber : Palette.Ink);
        _riskNote.Visible = leg.LossPermille > 0;

        var run = RoutePlan.Run(_game, _from!, _to!, gd, leg, q, buy, offer, _insure && leg.LossPermille > 0);
        _create.Disabled = !leg.Reachable || q <= 0;
        if (!leg.Reachable) SetProfit("No way through", Palette.InkSoft, "no road, water or sea links these two for this good");
        else if (run is { } r)
        {
            string risk = r.Risk > 0 ? $" · {(_insure ? "insurance" : "losses")} {Ui.Money(r.Risk)}" : "";
            SetProfit($"{(r.Net >= 0 ? "+" : "−")}{Ui.Money(Math.Abs(r.Net))} a month", r.Net >= 0 ? Palette.ProfitText : Palette.LossText,
                _fromStock ? $"if sold · before production costs · carriage {Ui.Money(r.Carriage)}{risk}" :
                "one load · " + (buy ? (avail > 0 ? $"{q * 100 / Math.Max(1, avail)}% of stock there" : "none for sale there") : "your own goods") + $" · carriage {Ui.Money(r.Carriage)}{risk}");
        }
        else
        {
            string what = !buy ? $"from your {Name(_from)} warehouse" : "";
            if (!offer) what += (what == "" ? "" : " · ") + $"to your {Name(_to)} warehouse";
            long purchase = buy ? _game.Sim.QuoteBuy(_from!, gd.Id, Math.Max(0, q - line.Holding)) : 0;
            long freight = RoutePlan.Freight(gd, leg, q);
            SetProfit($"{Ui.Money(purchase + freight)} outlay", Palette.Ink, $"buy {Ui.Money(purchase)} · carriage {Ui.Money(freight)} · {what}");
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
        ("Buy", "What a lot costs you at the origin (the dealers' asking price)"), ("Sell", "What a lot fetches at the destination (the dealers' bid)"),
        ("Carriage", "@term:carriage"),
        ("Delivered", "What a unit costs you on the far quay: origin price plus carriage. Sell above it and the trip pays."),
        ("Margin", "What a lot fetches less its delivered cost, before your load's own effect on prices"),
        ("Est. net/mo", "Net of one month's load at the size that pays best today, after the load's own effect on both markets and expected losses"),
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
        Color ink = pays || (_fromStock && sel) ? Palette.Ink : Faint;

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
            name.AddChild(new TextureRect { Texture = icon, CustomMinimumSize = new Vector2(Kit.Px(36), Kit.Px(36)), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, Modulate = pays || l.Own ? Colors.White : new Color(1, 1, 1, 0.55f), SizeFlagsVertical = SizeFlags.ShrinkCenter, TooltipText = "@good:" + gd.Id, MouseFilter = _fromStock ? MouseFilterEnum.Pass : MouseFilterEnum.Stop });
        var titles = new VBoxContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        titles.AddThemeConstantOverride("separation", 0);
        var line1 = new HBoxContainer();
        line1.AddThemeConstantOverride("separation", Kit.Px(8));
        var nl = Kit.Label(gd.Name, Kit.Bold, 23, pays || l.Own ? Rich.Ink(Rich.Kind.Good) : Faint);
        nl.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; // long names shrink on narrow screens
        nl.CustomMinimumSize = new Vector2(Kit.Px(130), 0);
        nl.TooltipText = "@good:" + gd.Id;
        nl.MouseFilter = _fromStock ? MouseFilterEnum.Pass : MouseFilterEnum.Stop;
        line1.AddChild(nl);
        string why = !l.Leg.Reachable ? "no way through" : _fromStock ? (l.MarketTo ? "from stock" : "storage only")
            : !l.MarketFrom ? "no market there" : !l.MarketTo ? "no market here" : "/" + Ui.PerUnit(gd);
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
        row.AddChild(Fig(l.Tradeable ? S(l.Margin) : "–", l.Tradeable && l.Margin > 0 ? Palette.Prussian : Faint, 4));
        // Per month: the best load's net; for goods that never pay, what a small load loses.
        long shown = pays ? l.BestNet : l.SmallNet;
        var pm = Fig(l.Tradeable ? S(shown) : "–", pays ? Palette.Prussian : Faint, 5, Kit.Bold, 24);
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
                if (_good != gd.Id) { _good = gd.Id; _buy = !_fromStock && l.MadeFrom <= 0; _qty.Value = DefaultQty(l); Sync(); }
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

    internal static Control Block(string caption, Control main, Control? note, string? tip = null)
    {
        var col = new VBoxContainer { TooltipText = tip ?? "", MouseFilter = tip != null ? MouseFilterEnum.Stop : MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        col.AddThemeConstantOverride("separation", Kit.Px(4));
        col.AddChild(Kit.Label(caption.ToUpperInvariant(), Kit.Caps, 14, Palette.InkSoft));
        col.AddChild(main);
        if (note != null) col.AddChild(note);
        return col;
    }

    /// <summary>Price box in pounds a display lot, like the table.</summary>
    internal static SpinBox MoneyBox()
    {
        var b = new SpinBox { MinValue = 0, MaxValue = 100_000, Step = 0.001, Prefix = "£", SelectAllOnFocus = true, CustomMinimumSize = new Vector2(Kit.Px(130), Kit.Px(40)) };
        b.GetLineEdit().AddThemeFontOverride("font", Kit.Bold);
        b.GetLineEdit().AddThemeFontSizeOverride("font_size", Kit.Px(20));
        b.GetLineEdit().AddThemeColorOverride("font_color", Palette.Prussian);
        return b;
    }

    /// <summary>One half of the mock's two-way switch: Prussian when chosen, parchment when not.</summary>
    internal static Button Segment(string text, Action onPress, string tip)
    {
        var b = new Button { Text = text, TooltipText = tip, FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(0, Kit.Px(44)) };
        b.Pressed += onPress;
        b.AddThemeFontOverride("font", Kit.Serif);
        b.AddThemeFontSizeOverride("font_size", Kit.Px(21));
        return b;
    }

    internal static void SegStyle(Button b, bool on)
    {
        var fill = on ? Palette.Prussian : Palette.PaperLight;
        var ink = on ? Palette.PaperLight : Palette.Ink;
        foreach (var s in new[] { "normal", "hover", "pressed", "disabled" })
            b.AddThemeStyleboxOverride(s, UiTheme.Box(fill, Palette.Ink, 1, 0, Kit.Px(16), Kit.Px(6)));
        foreach (var c in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color" }) b.AddThemeColorOverride(c, ink);
        b.AddThemeColorOverride("font_disabled_color", Palette.InkFaint);
    }

    internal static CheckBox Check(string text, Action<bool> onToggle, string tip)
    {
        var b = new CheckBox { Text = text, TooltipText = tip, FocusMode = FocusModeEnum.None };
        foreach (var s in new[] { "normal", "hover", "pressed", "hover_pressed", "focus", "disabled" }) b.AddThemeStyleboxOverride(s, new StyleBoxEmpty());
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
    internal static Button PlanButton(string text, Action onPress, bool primary = false, string? tip = null)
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
        long lot = Math.Max(1, Ui.Lot(line.Good));
        bool buy = BuyAtOrigin(line), sell = _sell && line.MarketTo;
        long PerUnit(SpinBox b) => (long)Math.Round(b.Value * 960.0 / lot);
        _submit(new CreateRouteCommand(_game.Tick, _game.Me, _from, _to, line.Good.Id, (long)_qty.Value, buy, sell,
            _insure && line.Leg.LossPermille > 0, OfferFloor: sell ? PerUnit(_floor) : 0, MaxBuyPrice: buy ? PerUnit(_cap) : 0));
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
            if (_share > 0) DrawRect(new Rect2(0, 0, Size.X * _share, Size.Y), Palette.Prussian);
            DrawRect(r, Palette.InkFaint, false, 1);
        }
    }
}
