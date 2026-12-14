using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using IRGuild.Client.Routes;
using IRGuild.Client.Widgets;
using IRGuild.Sim;
using IRGuild.Sim.Commands;
using IRGuild.Sim.Trade;

namespace IRGuild.Client;

/// <summary>
/// The order builder (ADR-027; approved mock /mnt/project-files/logistics/mock-order.png): a standing order written as a
/// sentence whose blanks are drop-downs and boxes, with what it would do a month at today's prices beside it.
/// Kinds: keep (for my works) · send (surplus or a fixed amount, to a town, to the warehouse or on offer there) ·
/// offer (surplus here, with a floor) · buy (up to a level, with a cap).
/// </summary>
public partial class OrderBuilder : VBoxContainer
{
    private readonly GameSession _game;
    private readonly string _city;
    private readonly Action _close;
    private readonly long? _editId;

    private string _kind = "keep";
    private string _good = "";
    private string? _to;
    private bool _surplus = true, _onOffer = true, _buyIfShort;
    private int _weeks = 2;
    private readonly SpinBox _amount = Big(), _floor = RouteDialog.MoneyBox(), _cap = RouteDialog.MoneyBox();
    private readonly HFlowContainer _line1 = new(), _line2 = new();
    private readonly Label _place, _sub;
    private readonly VBoxContainer _estimate = new();
    private readonly SellCurve _curve = new();
    private readonly Label _curveHead;
    private bool _building;
    private readonly Button _save;

    private readonly string? _editKind; // "send" when editId is a route's id (route and order ids are separate series)
    public OrderBuilder() : this(null!, "", null, null, () => { }) { }

    public OrderBuilder(GameSession game, string city, long? editId, string? kind, Action close)
    {
        _game = game; _city = city; _editId = editId; _editKind = editId != null ? kind : null; _close = close;
        SizeFlagsVertical = SizeFlags.ExpandFill;
        AddThemeConstantOverride("separation", Kit.Px(16));

        var head = new HBoxContainer();
        head.AddThemeConstantOverride("separation", Kit.Px(20));
        head.AddChild(Kit.Label(editId == null ? "New standing order" : "Change standing order", Kit.Display, 44, Palette.Ink));
        _sub = Kit.Label("", Kit.Italic, 20, Palette.InkSoft);
        _sub.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _sub.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        head.AddChild(_sub);
        var cancel = RouteDialog.PlanButton("Cancel", close);
        cancel.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        head.AddChild(cancel);
        AddChild(head);

        foreach (var f in new[] { _line1, _line2 })
        {
            f.AddThemeConstantOverride("h_separation", Kit.Px(12));
            f.AddThemeConstantOverride("v_separation", Kit.Px(10));
            AddChild(f);
        }
        _place = Kit.Label("", Kit.Italic, 19, Palette.InkSoft, true);
        AddChild(_place);
        AddChild(new Control { CustomMinimumSize = new Vector2(0, Kit.Px(20)) });

        // Below: how the goods would sell (left), the month in short (right).
        var below = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        below.AddThemeConstantOverride("separation", Kit.Px(48));
        var left = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsStretchRatio = 1.0f };
        _curveHead = Kit.Label("", Kit.Caps, 14, Palette.Ink);
        left.AddChild(Rule(_curveHead));
        _curve.CustomMinimumSize = new Vector2(0, Kit.Px(340));
        left.AddChild(_curve);
        below.AddChild(left);
        var right = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsStretchRatio = 1.1f };
        right.AddThemeConstantOverride("separation", Kit.Px(12));
        right.AddChild(Rule(Kit.Label("MONTHLY ESTIMATE · TODAY’S PRICES", Kit.Caps, 14, Palette.Ink)));
        _estimate.AddThemeConstantOverride("separation", Kit.Px(10));
        right.AddChild(_estimate);
        _save = RouteDialog.PlanButton("Save order ›", Save, primary: true, tip: "It runs every week until you switch it off");
        _save.CustomMinimumSize = new Vector2(Kit.Px(230), Kit.Px(62));
        _save.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        right.AddChild(_save);
        below.AddChild(right);
        AddChild(below);

        foreach (var b in new[] { _floor, _cap })
        {
            b.CustomMinimumSize = new Vector2(Kit.Px(190), Kit.Px(58));
            b.GetLineEdit().AddThemeFontSizeOverride("font_size", Kit.Px(34));
        }
        if (game == null) return;
        foreach (var b in new[] { _amount, _floor, _cap }) b.ValueChanged += _ => { if (!_building) Refresh(); };
        Load(kind);
        Rebuild();
        int month = game.MyMonths.Count;
        void AtMonthStart()
        {
            if (month == game.MyMonths.Count || !IsInsideTree()) return;
            month = game.MyMonths.Count;
            Rebuild();
        }
        game.Changed += AtMonthStart;
        TreeExiting += () => game.Changed -= AtMonthStart;
    }

    // ───────────── State in and out.

    private void Load(string? kind)
    {
        var g = _game;
        var o = _editId is long id && _editKind != "send" ? g.Player.Orders?.FirstOrDefault(x => x.Id == id) : null;
        var r = _editId is long rid && o == null ? g.Snap.Routes.FirstOrDefault(x => x.Id == rid && x.Firm == g.Me) : null;
        _building = true;
        if (o != null)
        {
            _kind = o.Kind; _good = o.Good;
            _weeks = o.Weeks;
            _amount.Value = o.Amount;
            SetPrice(o.Kind == "offer" ? _floor : _cap, o.PriceLimit);
        }
        else if (r != null)
        {
            _kind = "send"; _good = r.Good; _to = r.To;
            _surplus = r.Threshold >= 0;
            _amount.Value = r.Threshold >= 0 ? r.Threshold : r.QuantityPerMonth;
            _onOffer = r.SellAtDestination; _buyIfShort = r.BuyAtOrigin;
            SetPrice(_floor, r.OfferFloor); SetPrice(_cap, r.MaxBuyPrice);
        }
        else
        {
            _kind = kind ?? "keep";
            // Default good: one your works here use (keep), else make (send/offer), else what you hold.
            var flows = RoutePlan.OwnFlows(g, _city);
            _good = flows.Where(f => _kind == "keep" || _kind == "buy" ? f.Value.Used > 0 : f.Value.Made > 0).Select(f => f.Key).FirstOrDefault()
                ?? flows.Keys.FirstOrDefault()
                ?? g.Player.Inventory.Where(i => i.City == _city && i.Quantity > 0).Select(i => i.Good).FirstOrDefault()
                ?? g.Data.Goods.First(x => g.Known(x)).Id;
            Defaults();
        }
        _building = false;
    }

    /// <summary>Sensible blanks for a new order or after changing the good or the verb: today's prices, a month of your works' flow.</summary>
    private void Defaults()
    {
        var g = _game;
        var gd = g.Good(_good);
        RoutePlan.OwnFlows(g, _city).TryGetValue(_good, out var f);
        _amount.Step = Math.Max(1, Ui.Lot(gd));
        _amount.Suffix = gd.Unit;
        _amount.Value = _kind switch { "buy" => Math.Max(f.Used / 2, 10 * Ui.Lot(gd)), "send" => _surplus ? 0 : Math.Max(f.Made, 10 * Ui.Lot(gd)), _ => 0 };
        _weeks = _kind == "keep" && f.Used > 0 ? 2 : 0;
        if (_kind == "keep" && f.Used <= 0) _amount.Value = 10 * Ui.Lot(gd);
        var here = g.Market(_city, _good);
        string? dest = _to ?? Destinations().FirstOrDefault();
        long localPrice = here.Status == GoodStatus.Active ? here.PriceFarthings : 0;
        long destPrice = dest != null && g.Market(dest, _good).Status == GoodStatus.Active ? g.Market(dest, _good).PriceFarthings : 0;
        SetPrice(_floor, (_kind == "send" ? destPrice : localPrice) * 90 / 100);
        SetPrice(_cap, localPrice * 110 / 100);
        if (_kind == "send" && _to == null) _to = dest;
    }

    private void SetPrice(SpinBox b, long farthingsPerUnit) =>
        b.Value = Math.Round(farthingsPerUnit * Math.Max(1, Ui.Lot(_game.Good(_good))) / 960.0, 3);

    private long PerUnit(SpinBox b) => (long)Math.Round(b.Value * 960.0 / Math.Max(1, Ui.Lot(_game.Good(_good))));

    private IEnumerable<string> Destinations() =>
        _game.Snap.Cities.Where(c => c.Id != _city && _game.HasAgency(c.Id) && (!_game.City(c.Id).Abroad || _game.OverseasOpen))
            .Select(c => c.Id).Where(c => RoutePlan.Leg(_game, _city, c, _game.Good(_good)).Reachable);

    private void Save()
    {
        var g = _game;
        long amount = (long)_amount.Value;
        if (_kind == "send")
        {
            if (_to == null) return;
            long thr = _surplus ? amount : -1, perMonth = _surplus ? 0 : amount;
            var old = _editId is long rid ? g.Snap.Routes.FirstOrDefault(r => r.Id == rid && r.Firm == g.Me) : null;
            if (old != null && old.To == _to && old.Good == _good && old.BuyAtOrigin == _buyIfShort && old.SellAtDestination == _onOffer)
                g.Do(new SetRouteOrderCommand(g.Tick, g.Me, old.Id, perMonth, thr, _onOffer ? PerUnit(_floor) : 0, _buyIfShort ? PerUnit(_cap) : 0, old.Enabled));
            else
            {
                if (old != null) g.Do(new DeleteRouteCommand(g.Tick, g.Me, old.Id));
                else if (_editId is long oid) g.Do(new DeleteOrderCommand(g.Tick, g.Me, oid)); // was another kind
                g.Do(new CreateRouteCommand(g.Tick, g.Me, _city, _to, _good, perMonth, _buyIfShort, _onOffer, false, thr,
                    _onOffer ? PerUnit(_floor) : 0, _buyIfShort ? PerUnit(_cap) : 0));
            }
        }
        else
        {
            var oldRoute = _editId is long rid ? g.Snap.Routes.FirstOrDefault(r => r.Id == rid && r.Firm == g.Me) : null;
            if (oldRoute != null) g.Do(new DeleteRouteCommand(g.Tick, g.Me, oldRoute.Id));
            var old = _editId is long id ? g.Player.Orders?.FirstOrDefault(o => o.Id == id) : null;
            bool same = old != null && old.Good == _good && old.City == _city;
            if (old != null && !same) g.Do(new DeleteOrderCommand(g.Tick, g.Me, old.Id));
            long price = _kind == "offer" ? PerUnit(_floor) : _kind == "buy" ? PerUnit(_cap) : 0;
            g.Do(new SetOrderCommand(g.Tick, g.Me, _city, _good, _kind, _kind == "keep" && _weeks > 0 ? 0 : amount, _kind == "keep" ? _weeks : 0,
                price, old?.Enabled ?? true, same ? old!.Id : 0));
        }
        _close();
    }

    // ───────────── The sentence.

    private void Rebuild()
    {
        _building = true;
        foreach (var f in new[] { _line1, _line2 })
            foreach (var child in f.GetChildren())
            {
                f.RemoveChild(child);
                if (child != _amount && child != _floor && child != _cap) child.QueueFree(); // the number boxes live on
            }
        var g = _game;
        _sub.Text = $"{g.City(_city).Name} warehouse · runs every week until you stop it";
        void W(HFlowContainer f, string s) { var l = Kit.Label(s, Kit.Serif, 40, Palette.Ink); l.SizeFlagsVertical = SizeFlags.ShrinkCenter; f.AddChild(l); }
        void Add(HFlowContainer f, Control c) { c.SizeFlagsVertical = SizeFlags.ShrinkCenter; f.AddChild(c); }

        var verbs = new (string, string)[] { ("keep", "Keep"), ("send", "Send"), ("offer", "Offer"), ("buy", "Buy") };
        Add(_line1, Slot(verbs.First(v => v.Item1 == _kind).Item2, verbs.Select(v => (v.Item2, "", v.Item1)).ToList(),
            k => { _kind = k; Defaults(); Rebuild(); }));
        var choices = new GoodsList(g, GoodsView.Orders, _city, x => _kind != "send" || x.Tradable,
            allowStorage: _kind is "send" or "keep");
        var goods = GoodChoices(choices);
        _save.Disabled = goods.Count == 0;
        if (goods.Count == 0)
        {
            W(_line1, "No goods available");
            choices.AddToggle(_line2, Rebuild);
            _place.Text = _curveHead.Text = "";
            Ui.Clear(_estimate);
            _curve.Set(Array.Empty<long>(), Array.Empty<string>(), null, "");
            _building = false;
            return;
        }
        if (!choices.Items.Any(x => x.Id == _good)) { _good = goods[0].Item3; Defaults(); }
        var gd = g.Good(_good);
        if (choices.Hidden > 0) goods.Add((choices.ToggleText, "", ""));
        var goodSlot = Slot(gd.Name, goods, id =>
        {
            if (id == "") choices.Toggle();
            else { _good = id; Defaults(); }
            Rebuild();
        }, g.Sectors);
        switch (_kind)
        {
            case "keep":
                Add(_line1, goodSlot);
                W(_line1, "for my works here");
                var weekOpts = new[] { 1, 2, 3, 4, 6, 8 }.Select(w => ($"{w} week{(w == 1 ? "" : "s")}' use", "", w.ToString(CultureInfo.InvariantCulture))).ToList();
                weekOpts.Add(("a fixed amount", "", "0"));
                Add(_line1, Slot(_weeks > 0 ? $"{_weeks} week{(_weeks == 1 ? "" : "s")}' use" : "a fixed amount", weekOpts,
                    w => { _weeks = int.Parse(w, CultureInfo.InvariantCulture); if (_weeks == 0 && _amount.Value <= 0) _amount.Value = 10 * Ui.Lot(gd); Rebuild(); }));
                if (_weeks == 0) { W(_line1, "of"); Add(_line1, _amount); }
                break;
            case "send":
                Add(_line1, Slot(_surplus ? "any surplus" : "a fixed amount", new List<(string, string, string)> { ("any surplus", "what is free over a level you keep", "s"), ("a fixed amount", "the same load every month", "f") },
                    v => { _surplus = v == "s"; Defaults(); Rebuild(); }));
                W(_line1, "of");
                Add(_line1, goodSlot);
                W(_line1, _surplus ? "over" : "");
                Add(_line1, _amount);
                if (!_surplus) W(_line1, "a month");
                W(_line1, "to");
                var dests = Destinations().Select(c =>
                {
                    var leg = RoutePlan.Leg(g, _city, c, gd);
                    var m = g.Market(c, _good);
                    return (g.City(c).Name, $"{leg.Modes.ToLowerInvariant()} · {Ui.Days(leg.LagDays)} · {Ui.Money(leg.CarriagePerUnit * Ui.Lot(gd))}/{Ui.PerUnit(gd)}"
                        + (m.Status == GoodStatus.Active ? $" · price {Ui.Money(m.PriceFarthings * Ui.Lot(gd))}" : " · no market"), c);
                }).ToList();
                Add(_line1, Slot(_to != null ? g.City(_to).Name : "a town", dests, c => { _to = c; Rebuild(); }));
                W(_line2, "and");
                Add(_line2, Slot(_onOffer ? "put it on offer there" : "keep it in my warehouse there",
                    new List<(string, string, string)> { ("put it on offer there", "sells week by week, as fast as the town takes it", "o"), ("keep it in my warehouse there", "for your works there, or another order", "w") },
                    v => { _onOffer = v == "o"; Rebuild(); }));
                if (_onOffer) { W(_line2, ", no lower than"); Add(_line2, _floor); W(_line2, "/ " + Ui.PerUnit(gd)); }
                var buy = RouteDialog.Check("buy here if short, no dearer than", v => { _buyIfShort = v; Refresh(); }, "Buy at this market what the warehouse cannot spare, within the cap");
                buy.ButtonPressed = _buyIfShort;
                buy.AddThemeFontSizeOverride("font_size", Kit.Px(26));
                Add(_line2, buy);
                Add(_line2, _cap);
                break;
            case "offer":
                Add(_line1, goodSlot);
                W(_line1, "surplus over");
                Add(_line1, _amount);
                W(_line1, "here, no lower than");
                Add(_line1, _floor);
                W(_line1, "/ " + Ui.PerUnit(gd));
                break;
            default: // buy
                Add(_line1, goodSlot);
                W(_line1, "up to");
                Add(_line1, _amount);
                W(_line1, ", no dearer than");
                Add(_line1, _cap);
                W(_line1, "/ " + Ui.PerUnit(gd));
                break;
        }
        _amount.Suffix = gd.Unit;
        _amount.Step = Math.Max(1, Ui.Lot(gd));
        _building = false;
        Refresh();
    }

    private List<(string, string, string)> GoodChoices(GoodsList choices)
    {
        var g = _game;
        var flows = RoutePlan.OwnFlows(g, _city);
        return choices.Items
            .OrderBy(x => flows.ContainsKey(x.Id) || g.Holding(_city, x.Id) > 0 ? 0 : 1).ThenBy(x => x.Name, StringComparer.Ordinal)
            .Select(x =>
            {
                flows.TryGetValue(x.Id, out var f);
                string note = string.Join(" · ", new[] { g.Market(_city, x.Id).Status != GoodStatus.Active ? "no trade here" : null, g.Holding(_city, x.Id) > 0 ? $"{Ui.Qty(g.Holding(_city, x.Id))} here" : null,
                    f.Made > 0 ? $"you make {Ui.Qty(f.Made)}/mo" : null, f.Used > 0 ? $"you use {Ui.Qty(f.Used)}/mo" : null }.Where(s => s != null));
                return (x.Name, note, x.Id);
            }).ToList();
    }

    // ───────────── The month in short and the selling curve.

    private void Refresh()
    {
        if (_game == null || _building) return;
        var g = _game;
        var gd = g.Good(_good);
        RoutePlan.OwnFlows(g, _city).TryGetValue(_good, out var f);
        long hold = g.Holding(_city, _good), amount = (long)_amount.Value, useWk = f.Used / 4;
        Ui.Clear(_estimate);
        string Q(long q) => $"{Ui.Qty(q)} {gd.Unit}";

        // Where it runs among this warehouse's orders.
        var mine = (g.Player.Orders ?? Array.Empty<OrderSnapshot>()).Where(o => o.City == _city && o.Kind != "buy").Select(o => (o.Priority, o.Id, Text: WarehouseScreen.Sentence(g, o, null)))
            .Concat(g.Snap.Routes.Where(r => r.Firm == g.Me && r.From == _city).Select(r => (r.Priority, r.Id, Text: WarehouseScreen.Sentence(g, null, r))))
            .Where(x => x.Id != _editId).OrderBy(x => x.Priority).ToList();
        string Plain(string markup) => System.Text.RegularExpressions.Regex.Replace(System.Text.RegularExpressions.Regex.Replace(markup, @"\[(good|town):([^\]|]+)\]", m => m.Groups[1].Value == "good" ? g.Good(m.Groups[2].Value).Name.ToLowerInvariant() : g.City(m.Groups[2].Value).Name), @"\[[^\]]*\]", "");
        _place.Text = _kind == "buy" ? "Runs weekly before production."
            : _editId != null ? "Keeps its current priority."
            : mine.Count == 0 ? "First after production."
            : $"Order {mine.Count + 1} · after “{Plain(mine[^1].Text)}”.";

        long free = Math.Max(0, hold - (_kind == "keep" ? 0 : amount)) + Math.Max(0, f.Made - f.Used);
        var localMarket = g.Market(_city, _good);
        long absHere = localMarket.Status == GoodStatus.Active ? localMarket.AbsorptionPerWeek : 0;
        switch (_kind)
        {
            case "keep":
            {
                long target = _weeks > 0 ? _weeks * useWk : amount;
                Fig("HOLDS BACK", Q(target), useWk > 0 ? $"{(target / (double)useWk):0.#} weeks of your works' use" : "your works here use none");
                Fig("YOU HOLD", Q(hold), hold >= target ? "enough" : $"short by {Q(target - hold)}: add a Buy order or a route in", hold >= target ? null : Palette.LossText);
                Fig("PROTECTS", "from every order below it, and from your works' own selling here", null);
                _curveHead.Text = "WHAT IT KEEPS, AGAINST YOUR WORKS' USE";
                _curve.Set(new[] { target, hold, useWk * 4 }, new[] { "kept", "held now", "a month's use" }, null, gd.Unit);
                break;
            }
            case "offer":
            {
                long sell = Math.Max(0, hold - amount) + f.Made;
                bool held = localMarket.Status == GoodStatus.Active && localMarket.PriceFarthings < PerUnit(_floor);
                if (held) absHere = 0;
                long weeks = absHere > 0 ? (sell + absHere - 1) / absHere : 0;
                long sold = Math.Min(sell, absHere * 4);
                long rev = sold > 0 ? g.Sim.QuoteSell(_city, _good, sold) : 0;
                Fig("ON OFFER", Q(sell), "free stock over your level, plus a month's output");
                Fig("EST. SALES", Q(sold), sell == 0 ? "nothing to offer" : held ? "market price below your floor" : absHere > 0 ? $"four-week average · {Q(absHere)} a week across sellers" : "no sales at the four-week average", sell > 0 && absHere == 0 ? Palette.LossText : null);
                if (sell > sold) Fig("STILL ON OFFER", Q(sell - sold), weeks > 0 ? $"about {weeks - 4} weeks more" : "");
                if (localMarket.Status == GoodStatus.Active) Net(rev, g.Sim.QuoteSellNow(_city, _good, sell), "vs selling it all to the dealers now");
                Curve(sell, absHere);
                break;
            }
            case "buy":
            {
                long need = Math.Max(0, amount - hold);
                var market = g.Market(_city, _good);
                long price = market.PriceFarthings, cap = PerUnit(_cap);
                bool capped = cap > 0 && price > cap;
                long available = capped || market.Status != GoodStatus.Active ? 0 : Math.Min(need, market.Stock);
                string? reason = need == 0 ? "target reached" : market.Status != GoodStatus.Active ? "no market here" : capped ? "above your price cap"
                    : available == 0 ? "no stock on the market" : available < need ? $"only {Q(available)} available" : null;
                Fig("NEEDED", Q(need), reason ?? $"to reach {Q(amount)}", available < need ? Palette.LossText : null);
                if (market.Status == GoodStatus.Active) Fig("PRICE", Ui.UnitPrice(price, gd), null);
                if (available > 0) Fig("EST. COST", Ui.Money(g.Sim.QuoteBuy(_city, _good, available)), $"up to {Q(available)} this week");
                _curveHead.Text = "WHAT IT BUYS, AGAINST YOUR WORKS' USE";
                _curve.Set(new[] { amount, hold, useWk * 4 }, new[] { "level", "held now", "a month's use" }, null, gd.Unit);
                break;
            }
            default: // send
            {
                if (_to == null) { Fig("TO", "pick a town", null); _curve.Set(Array.Empty<long>(), Array.Empty<string>(), null, ""); break; }
                var leg = RoutePlan.Leg(g, _city, _to, gd);
                long sent = _surplus ? free : amount;
                long carriage = leg.CarriagePerUnit * sent;
                Fig("SURPLUS", _surplus ? Q(free) : Q(amount), _surplus ? $"over your {Q(amount)} level, with a month's output" : "a fixed load a month");
                Fig("SENT", Q(sent), $"{Ui.Days(leg.LagDays)} by {leg.Modes.ToLowerInvariant()} · carriage {Ui.Money(carriage)}");
                if (_onOffer)
                {
                    var dest = g.Market(_to, _good);
                    bool held = dest.Status == GoodStatus.Active && dest.PriceFarthings < PerUnit(_floor);
                    long absThere = dest.Status == GoodStatus.Active && !held ? dest.AbsorptionPerWeek : 0, sold = Math.Min(sent, absThere * GameClock.WeeksPerMonth);
                    long rev = sold > 0 && dest.Status == GoodStatus.Active ? g.Sim.QuoteSell(_to, _good, sold) : 0;
                    Fig("EST. SALES", Q(sold), sent == 0 ? "nothing to send" : dest.Status != GoodStatus.Active ? "no market there" : held ? "market price below your floor" : sold > 0 ? $"at {Ui.UnitPrice(rev / sold, gd)} average" : "no sales at the four-week average", sent > 0 && sold == 0 ? Palette.LossText : null);
                    if (sent > sold) Fig("STILL ON OFFER", Q(sent - sold), absThere > 0 ? $"about {(sent - sold + absThere - 1) / absThere} weeks more" : "");
                    long here = Math.Min(sent, absHere * 4);
                    Net(rev - carriage, here > 0 ? g.Sim.QuoteSell(_city, _good, here) : 0, $"vs selling it here in {g.City(_city).Name}");
                    Curve(sent, absThere);
                }
                else
                {
                    Fig("AT " + g.City(_to).Name.ToUpperInvariant(), "into your warehouse", "for your works there or another order", null);
                    _curveHead.Text = $"WHAT IT SENDS · {g.City(_city).Name.ToUpperInvariant()} → {g.City(_to).Name.ToUpperInvariant()}";
                    _curve.Set(new[] { sent / 4, sent / 4, sent / 4, sent / 4 }, new[] { "week 1", "week 2", "week 3", "week 4" }, null, gd.Unit);
                }
                break;
            }
        }
    }

    /// <summary>Weekly fills at the four-week average: sold (verdigris) and still on offer (Prussian) for four weeks.</summary>
    private void Curve(long offered, long perWeek)
    {
        var gd = _game.Good(_good);
        _curveHead.Text = "HOW IT WOULD SELL, WEEK BY WEEK, AT THE FOUR-WEEK AVERAGE";
        var left = new long[4]; var sold = new long[4];
        long rest = offered;
        for (int w = 0; w < 4; w++) { sold[w] = Math.Min(rest, perWeek); rest -= sold[w]; left[w] = rest; }
        _curve.Set(left, new[] { "week 1", "week 2", "week 3", "week 4" }, sold, gd.Unit);
    }

    private void Fig(string caption, string value, string? note, Color? c = null)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", Kit.Px(16));
        var cap = Kit.Label(caption, Kit.Caps, 13, Palette.InkSoft);
        cap.CustomMinimumSize = new Vector2(Kit.Px(150), 0);
        cap.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        row.AddChild(cap);
        var v = Kit.Label(value, Kit.Bold, 24, c ?? Palette.Ink, note == null);
        if (note == null) v.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        else v.CustomMinimumSize = new Vector2(Kit.Px(154), 0);
        v.HorizontalAlignment = HorizontalAlignment.Right;
        row.AddChild(v);
        if (!string.IsNullOrEmpty(note))
        {
            var n = Kit.Label(note, Kit.Serif, 20, Palette.InkSoft, true);
            n.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            n.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            row.AddChild(n);
        }
        _estimate.AddChild(row);
    }

    private void Net(long net, long alt, string vs)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", Kit.Px(16));
        var cap = Kit.Label("TAKES IN", Kit.Caps, 13, Palette.InkSoft);
        cap.CustomMinimumSize = new Vector2(Kit.Px(150), 0);
        cap.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        row.AddChild(cap);
        row.AddChild(Kit.Label((net >= 0 ? "+" : "−") + Ui.Money(Math.Abs(net)), Kit.Display, 40, net >= 0 ? Palette.ProfitText : Palette.LossText));
        var n = Kit.Label($"{vs}: {(alt >= 0 ? "+" : "−")}{Ui.Money(Math.Abs(alt))}", Kit.Italic, 19, Palette.InkSoft);
        n.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        row.AddChild(n);
        _estimate.AddChild(row);
    }

    // ───────────── Widgets.

    private static SpinBox Big()
    {
        var b = new SpinBox { MinValue = 0, MaxValue = 100_000_000, Step = 1, SelectAllOnFocus = true, CustomMinimumSize = new Vector2(Kit.Px(220), Kit.Px(58)) };
        b.GetLineEdit().AddThemeFontOverride("font", Kit.Bold);
        b.GetLineEdit().AddThemeFontSizeOverride("font_size", Kit.Px(34));
        b.GetLineEdit().AddThemeColorOverride("font_color", Palette.Prussian);
        b.GetLineEdit().Alignment = HorizontalAlignment.Center;
        return b;
    }

    /// <summary>A blank in the sentence: Prussian-bordered box with ▾ that opens a list (name, small note, value).</summary>
    private static MenuButton Slot(string text, List<(string Name, string Note, string Value)> options, Action<string> pick, SectorGuide? sectors = null)
    {
        var b = new MenuButton { Text = text + " ▾", FocusMode = FocusModeEnum.None, Flat = false };
        b.AddThemeFontOverride("font", Kit.Bold);
        b.AddThemeFontSizeOverride("font_size", Kit.Px(40));
        foreach (var c in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color" }) b.AddThemeColorOverride(c, Palette.Prussian);
        foreach (var s in new[] { "normal", "hover", "pressed", "focus" })
        {
            var sb = UiTheme.Box(s == "hover" || s == "pressed" ? new Color("E4EAEC") : Palette.PaperLight, Palette.Prussian, 2, 0, Kit.Px(14), Kit.Px(2));
            b.AddThemeStyleboxOverride(s, sb);
        }
        var pop = b.GetPopup();
        pop.AddThemeFontOverride("font", Kit.Serif);
        pop.AddThemeFontSizeOverride("font_size", Kit.Px(22));
        pop.AddThemeColorOverride("font_color", Palette.Ink);
        pop.AddThemeStyleboxOverride("panel", UiTheme.Box(new Color("F8F1E2"), Palette.Ink, 1, 0, Kit.Px(10), Kit.Px(6)));
        if (sectors != null) { sectors.OrderChoices(pop, options, pick); return b; }
        for (int i = 0; i < options.Count; i++)
            pop.AddItem(options[i].Note == "" ? options[i].Name : $"{options[i].Name}     ·  {options[i].Note}", i);
        pop.IdPressed += id => pick(options[(int)id].Value);
        return b;
    }

    private static Control Rule(Label caption)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", Kit.Px(12));
        row.AddChild(caption);
        var line = new ColorRect { Color = Palette.PaperEdge, CustomMinimumSize = new Vector2(0, 1), SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        row.AddChild(line);
        return row;
    }

    /// <summary>Bar pairs: Prussian (main value) and verdigris (second, optional), labelled underneath.</summary>
    private sealed partial class SellCurve : Control
    {
        private long[] _a = Array.Empty<long>();
        private long[]? _b;
        private string[] _labels = Array.Empty<string>();
        private string _unit = "";

        public void Set(long[] a, string[] labels, long[]? b, string unit) { _a = a; _labels = labels; _b = b; _unit = unit; QueueRedraw(); }

        public override void _Draw()
        {
            if (_a.Length == 0) return;
            float top = Kit.Px(40), bottom = Size.Y - Kit.Px(36), h = bottom - top;
            long max = Math.Max(1, Math.Max(_a.Max(), _b?.Max() ?? 0));
            float slot = Size.X / _a.Length, bw = Math.Min(Kit.Px(60), slot / 3);
            var blue = new Color("4A6680"); var green = new Color("4E8C7C");
            // Legend.
            if (_b != null)
            {
                float lx = Size.X - Kit.Px(330);
                DrawRect(new Rect2(lx, Kit.Px(6), Kit.Px(14), Kit.Px(14)), green);
                Kit.Text(this, Kit.Serif, Kit.Px(17), new Vector2(lx + Kit.Px(20), Kit.Px(19)), $"sold ({_unit})", Palette.Ink);
                DrawRect(new Rect2(lx + Kit.Px(150), Kit.Px(6), Kit.Px(14), Kit.Px(14)), blue);
                Kit.Text(this, Kit.Serif, Kit.Px(17), new Vector2(lx + Kit.Px(170), Kit.Px(19)), "still on offer", Palette.Ink);
            }
            for (int i = 0; i < _a.Length; i++)
            {
                float cx = slot * (i + 0.5f);
                void Bar(long v, float x, Color c)
                {
                    float bh = h * v / max;
                    DrawRect(new Rect2(x, bottom - bh, bw, bh), c);
                    Kit.Text(this, Kit.Serif, Kit.Px(16), new Vector2(x + bw / 2, bottom - bh - Kit.Px(6)), Ui.Qty(v), Palette.Ink, HorizontalAlignment.Center);
                }
                if (_b != null) { Bar(_b[i], cx - bw - 2, green); Bar(_a[i], cx + 2, blue); }
                else Bar(_a[i], cx - bw / 2, blue);
                Kit.Text(this, Kit.Serif, Kit.Px(18), new Vector2(cx, bottom + Kit.Px(24)), i < _labels.Length ? _labels[i] : "", Palette.InkSoft, HorizontalAlignment.Center);
            }
            DrawLine(new Vector2(Kit.Px(20), bottom), new Vector2(Size.X - Kit.Px(20), bottom), Palette.Ink, 1.5f);
        }
    }
}
