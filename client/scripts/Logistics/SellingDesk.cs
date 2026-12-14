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
/// The selling desk (ADR-027; approved mock /mnt/project-files/logistics/mock-selling.png): what you have on offer, town by
/// town, how fast each market takes it, your floor against today's price, and the dealers' cash-now price.
/// </summary>
public partial class SellingDesk : VBoxContainer
{
    private readonly GameSession _game;
    private readonly Action _back;
    private string? _good; // null = all goods
    private readonly VBoxContainer _body = new();

    public SellingDesk() : this(null!, null, () => { }) { }

    public SellingDesk(GameSession game, string? good, Action back)
    {
        _game = game; _good = good; _back = back;
        SizeFlagsVertical = SizeFlags.ExpandFill;
        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        _body.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _body.AddThemeConstantOverride("separation", Kit.Px(12));
        scroll.AddChild(_body);
        AddChild(scroll);
        if (game == null) return;
        Action onChanged = () => { if (IsInsideTree() && !_dragging) Build(); };
        game.Changed += onChanged;
        TreeExiting += () => game.Changed -= onChanged;
        Build();
    }

    private bool _dragging;
    private IReadOnlyList<OfferSnapshot> Offers => _game.Player.OnOffer ?? Array.Empty<OfferSnapshot>();

    /// <summary>One town's offer of the chosen good: your quantity, the market's weekly take and your share of it, weeks to clear.</summary>
    private sealed record Line(string City, long Qty, long Floor, long Price, long Takes, long OnOfferAll, long PerWeek, bool Held, long CashNow);

    private List<Line> Lines(string good) => Offers.Where(o => o.Good == good && o.Quantity > 0).Select(o =>
    {
        var m = _game.Market(o.City, good);
        bool held = o.FloorFarthings > 0 && m.PriceFarthings < o.FloorFarthings;
        long perWeek = held || m.OnOfferTotal <= 0 ? 0 : (long)((Int128)m.AbsorptionPerWeek * o.Quantity / m.OnOfferTotal);
        return new Line(o.City, o.Quantity, o.FloorFarthings, m.PriceFarthings, m.AbsorptionPerWeek, m.OnOfferTotal, Math.Min(o.Quantity, perWeek), held,
            _game.Sim.QuoteSellNow(o.City, good, o.Quantity));
    }).OrderByDescending(l => l.Qty).ToList();

    private void Build()
    {
        Ui.Clear(_body);
        var g = _game;
        var goods = Offers.Where(o => o.Quantity > 0).Select(o => o.Good).Distinct().OrderBy(id => g.Good(id).Name, StringComparer.Ordinal).ToList();
        if (_good != null && !goods.Contains(_good)) _good = goods.FirstOrDefault();
        _good ??= goods.Count == 1 ? goods[0] : null;

        // ── Title, good tabs, back.
        var head = new HBoxContainer();
        head.AddThemeConstantOverride("separation", Kit.Px(20));
        head.AddChild(Kit.Label("Selling desk", Kit.Display, 44, Palette.Ink));
        var sub = Kit.Label("What you have on offer, and how fast each market will take it", Kit.Italic, 20, Palette.InkSoft);
        sub.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        sub.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        head.AddChild(sub);
        var tabs = new HBoxContainer();
        tabs.AddThemeConstantOverride("separation", 0);
        foreach (var id in goods.Take(5))
        {
            var t = RouteDialog.Segment(g.Good(id).Name, () => { _good = id; Build(); }, "Your offers of this good");
            RouteDialog.SegStyle(t, _good == id);
            tabs.AddChild(t);
        }
        var all = RouteDialog.Segment("All goods", () => { _good = null; Build(); }, "Everything you have on offer");
        RouteDialog.SegStyle(all, _good == null);
        tabs.AddChild(all);
        tabs.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        head.AddChild(tabs);
        var back = RouteDialog.PlanButton("‹ Back", _back);
        back.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        head.AddChild(back);
        _body.AddChild(head);

        if (goods.Count == 0)
        {
            _body.AddChild(Kit.Label("Nothing on offer. Your works offer their output in their own town each week; orders and routes can offer goods elsewhere.",
                Kit.Italic, 20, Palette.InkSoft, true));
            return;
        }
        if (_good == null) BuildAll(goods); else BuildGood(_good);
    }

    private void BuildAll(List<string> goods)
    {
        var g = _game;
        var row = Heads(("GOOD", 0, false), ("ON OFFER", 220, false), ("AT TODAY'S PRICES", 240, false), ("CLEARS IN", 200, false), ("CASH NOW", 260, false));
        _body.AddChild(row);
        foreach (var (rows, id) in g.Sectors.Goods(_body, "selling", goods, g.Good))
        {
            var gd = g.Good(id);
            var lines = Lines(id);
            long q = lines.Sum(l => l.Qty), worth = lines.Sum(l => l.Qty * l.Price), cash = lines.Sum(l => l.CashNow);
            var r = Row();
            var name = Rich.Label($"[b][good:{id}|{Rich.Escape(gd.Name)}][/b]", 23, Palette.Ink);
            name.FitContent = true; name.SizeFlagsHorizontal = SizeFlags.ExpandFill; name.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            r.Item2.AddChild(name);
            Cell(r.Item2, $"{Ui.Qty(q)} {gd.Unit}", 220, Kit.Bold);
            Cell(r.Item2, Ui.Money(worth), 240);
            Cell(r.Item2, Clears(lines), 200);
            var b = RouteDialog.PlanButton("Open ›", () => { _good = id; Build(); });
            var box = new HBoxContainer { CustomMinimumSize = new Vector2(Kit.Px(260), 0), Alignment = BoxContainer.AlignmentMode.End };
            box.AddChild(Kit.Label(Ui.Money(cash) + "  ", Kit.Serif, 21, Palette.InkSoft));
            box.AddChild(b);
            r.Item2.AddChild(box);
            rows.AddChild(r.Item1);
        }
    }

    private string Clears(List<Line> lines)
    {
        var moving = lines.Where(l => !l.Held).ToList();
        var held = lines.Where(l => l.Held).Select(l => _game.City(l.City).Name).ToList();
        string heldNote = held.Count > 0 ? $"; held in {string.Join(", ", held)}" : "";
        if (moving.Count == 0) return "held: price under floor";
        long weeks = moving.Select(l => l.PerWeek > 0 ? (l.Qty + l.PerWeek - 1) / l.PerWeek : 99).Max();
        return (weeks >= 99 ? "the towns take none" : weeks <= 1 ? "this week" : $"about {weeks} weeks") + heldNote;
    }

    private void BuildGood(string good)
    {
        var g = _game;
        var gd = g.Good(good);
        var lines = Lines(good);
        long q = lines.Sum(l => l.Qty), worth = lines.Sum(l => l.Qty * l.Price), cash = lines.Sum(l => l.CashNow);

        // ── Good header: name and your works' tag, then on offer · clears in · sell it all now.
        var top = new HBoxContainer();
        top.AddThemeConstantOverride("separation", Kit.Px(46));
        var id = new HBoxContainer();
        id.AddThemeConstantOverride("separation", Kit.Px(14));
        if (Kit.GoodIcon(good) is { } icon)
            id.AddChild(new TextureRect { Texture = icon, CustomMinimumSize = new Vector2(Kit.Px(64), Kit.Px(64)), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered });
        var idc = new VBoxContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter };
        idc.AddChild(Kit.Label(gd.Name, Kit.Bold, 34, Palette.Ink));
        var makers = g.Snap.Cities.Select(c => (c.Id, RoutePlan.OwnFlows(g, c.Id).TryGetValue(good, out var f) ? f.Made : 0)).Where(x => x.Item2 > 0).ToList();
        if (makers.Count > 0)
        {
            var tag = Kit.Label($"YOU MAKE {Ui.Qty(makers.Sum(m => m.Item2))} {gd.Unit.ToUpperInvariant()} A MONTH · " + string.Join(", ", makers.Select(m => g.City(m.Id).Name.ToUpperInvariant())), Kit.Caps, 13, new Color("8A6A22"));
            tag.AddThemeStyleboxOverride("normal", new StyleBoxFlat { BgColor = new Color("F6EBCB"), BorderColor = Palette.Gilt, ContentMarginLeft = 8, ContentMarginRight = 8, BorderWidthLeft = 3 });
            tag.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
            idc.AddChild(tag);
        }
        id.AddChild(idc);
        top.AddChild(id);
        top.AddChild(Big("ON OFFER", $"{Ui.Qty(q)} {gd.Unit}", $"≈ {Ui.Money(worth)} at today's prices", Palette.Ink));
        top.AddChild(Big("CLEARS IN", Clears(lines), null, lines.All(l => l.Held) ? Palette.LossText : Palette.Ink));
        top.AddChild(Big("SELL IT ALL NOW", Ui.Money(cash), $"dealers pay {g.Data.Economy.DealerDiscount.MulRound(100)}% under", Palette.LossText));
        _body.AddChild(top);

        // ── Towns.
        _body.AddChild(Heads(("TOWN", 0, false), ("ON OFFER", 170, false), ("MARKET TAKES", 190, true), ("YOUR SHARE", 150, true), ("TO CLEAR", 330, false),
            ("LOWEST YOU'LL TAKE", 420, false), ("CASH NOW", 250, false)));
        foreach (var l in lines)
        {
            var (card, row) = Row();
            var town = Rich.Label($"[b][town:{l.City}][/b]", 23, Palette.Ink);
            town.FitContent = true; town.SizeFlagsHorizontal = SizeFlags.ExpandFill; town.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            row.AddChild(town);
            Cell(row, $"{Ui.Qty(l.Qty)} {gd.Unit}", 170, Kit.Bold);
            Cell(row, $"{Ui.Qty(l.Takes)} {gd.Unit} / wk", 190);
            Cell(row, l.OnOfferAll > 0 ? $"{l.Qty * 100 / l.OnOfferAll}%" : "—", 150);
            long wk = l.PerWeek > 0 ? (l.Qty + l.PerWeek - 1) / l.PerWeek : 0;
            var clear = Cell(row, l.Held ? "HELD · PRICE UNDER YOUR FLOOR" : wk == 0 ? "the town takes none" : wk <= 1 ? "this week" : $"about {wk} weeks", 330, l.Held ? Kit.Caps : Kit.Serif, l.Held ? Palette.LossText : Palette.Ink);
            if (l.Held) clear.AddThemeFontSizeOverride("font_size", Kit.Px(15));
            var slot = new MarginContainer { CustomMinimumSize = new Vector2(Kit.Px(420), Kit.Px(64)) };
            slot.AddThemeConstantOverride("margin_left", Kit.Px(24));
            var city = l.City; var qty = l.Qty;
            var slider = new FloorSlider(l.Floor, l.Price, gd, f =>
            {
                _dragging = false;
                g.Do(new WithdrawOfferCommand(g.Tick, g.Me, city, good, qty));
                g.Do(new OfferCommand(g.Tick, g.Me, city, good, qty, f));
            }, () => _dragging = true)
            { TooltipText = "Drag to set the least you take a unit. Lower sells sooner; the price falls as you sell. Your works' own selling resets its floor to 70% of the price each week: use an Offer order to keep your own." };
            slot.AddChild(slider);
            row.AddChild(slot);
            var sellBox = new HBoxContainer { CustomMinimumSize = new Vector2(Kit.Px(250), 0), Alignment = BoxContainer.AlignmentMode.End };
            var sell = RouteDialog.PlanButton($"Sell now −{g.Data.Economy.DealerDiscount.MulRound(100)}% · {Ui.Money(l.CashNow)}",
                () => g.Do(new SellCommand(g.Tick, g.Me, city, good, qty)), tip: "Sold at once to the dealers, who take their discount");
            sell.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            sellBox.AddChild(sell);
            row.AddChild(sellBox);
            _body.AddChild(card);
        }

        // ── Left on offer, week by week, at today's floors and pace.
        var rule = new HBoxContainer();
        rule.AddThemeConstantOverride("separation", Kit.Px(12));
        rule.AddChild(Kit.Label("LEFT ON OFFER, WEEK BY WEEK", Kit.Caps, 14, Palette.Ink));
        rule.AddChild(Kit.Label("AT TODAY'S FLOORS AND PACE · ALL TOWNS", Kit.Caps, 13, Palette.InkSoft));
        _body.AddChild(new Control { CustomMinimumSize = new Vector2(0, Kit.Px(8)) });
        _body.AddChild(rule);
        var left = new long[7];
        var rest = lines.Select(l => l.Qty).ToArray();
        for (int w = 0; w < 7; w++)
        {
            left[w] = rest.Sum();
            for (int i = 0; i < rest.Length; i++) rest[i] = Math.Max(0, rest[i] - lines[i].PerWeek);
        }
        var chart = new WeekBars(left) { CustomMinimumSize = new Vector2(Kit.Px(1200), Kit.Px(220)), SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
        _body.AddChild(chart);
        _body.AddChild(Kit.Label($"Each market takes about {g.Data.Economy.AbsorptionShare.MulRound(100)}% of its usual weekly trade from sellers like you; sellers share that pro rata. Lower your floor to sell faster; the price falls as you sell.",
            Kit.Italic, 19, Palette.InkSoft, true));
    }

    // ───────────── Small builders.

    private static Control Big(string caption, string value, string? note, Color c)
    {
        var col = new VBoxContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter };
        col.AddThemeConstantOverride("separation", 0);
        col.AddChild(Kit.Label(caption, Kit.Caps, 13, Palette.InkSoft));
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", Kit.Px(10));
        row.AddChild(Kit.Label(value, Kit.Bold, 34, c));
        if (note != null) { var n = Kit.Label(note, Kit.Italic, 20, Palette.InkSoft); n.SizeFlagsVertical = SizeFlags.ShrinkEnd; row.AddChild(n); }
        col.AddChild(row);
        return col;
    }

    private static Control Heads(params (string Text, float Width, bool Prussian)[] cols)
    {
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", Kit.Px(4));
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 0);
        foreach (var (t, w, p) in cols)
        {
            var l = Kit.Label(t, Kit.Caps, 13, p ? Palette.Prussian : Palette.InkSoft);
            if (w <= 0) l.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            else { l.CustomMinimumSize = new Vector2(Kit.Px(w), 0); l.HorizontalAlignment = HorizontalAlignment.Right; }
            row.AddChild(l);
        }
        box.AddChild(row);
        box.AddChild(new ColorRect { Color = Palette.Ink, CustomMinimumSize = new Vector2(0, 1) });
        return box;
    }

    private static (PanelContainer, HBoxContainer) Row()
    {
        var card = new PanelContainer();
        card.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = new Color(0, 0, 0, 0), BorderColor = Palette.PaperEdge, BorderWidthBottom = 1, ContentMarginTop = Kit.Px(10), ContentMarginBottom = Kit.Px(10), ContentMarginLeft = Kit.Px(8), ContentMarginRight = Kit.Px(8) });
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 0);
        card.AddChild(row);
        return (card, row);
    }

    private static Label Cell(HBoxContainer row, string text, float w, Font? f = null, Color? c = null)
    {
        var l = Kit.Label(text, f ?? Kit.Serif, 22, c ?? Palette.Ink);
        l.CustomMinimumSize = new Vector2(Kit.Px(w), 0);
        l.HorizontalAlignment = HorizontalAlignment.Right;
        l.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        row.AddChild(l);
        return l;
    }

    /// <summary>Track from 0 to twice today's price: a line for the price now and a draggable Prussian knob for your floor.</summary>
    private sealed partial class FloorSlider : Control
    {
        private long _floor;
        private readonly long _price;
        private readonly IRGuild.Sim.Data.Good _good;
        private readonly Action<long>? _set;
        private readonly Action? _start;
        private bool _drag;

        public FloorSlider() : this(0, 1, null!, null, null) { }
        public FloorSlider(long floor, long price, IRGuild.Sim.Data.Good good, Action<long>? set, Action? start)
        { _floor = floor; _price = Math.Max(1, price); _good = good; _set = set; _start = start; MouseFilter = MouseFilterEnum.Stop; MouseDefaultCursorShape = CursorShape.Drag; }

        private float X(long v) => Math.Clamp(v / (2f * _price), 0, 1) * Size.X;

        public override void _GuiInput(InputEvent e)
        {
            if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left } b)
            {
                if (b.Pressed) { _drag = true; _start?.Invoke(); Move(b.Position.X); }
                else if (_drag) { _drag = false; _set?.Invoke(_floor); }
                AcceptEvent();
            }
            else if (e is InputEventMouseMotion m && _drag) { Move(m.Position.X); AcceptEvent(); }
        }

        private void Move(float x)
        {
            long lot = Math.Max(1, Ui.Lot(_good));
            double perLot = Math.Clamp(x / Math.Max(1, Size.X), 0, 1) * 2 * _price * lot;
            // Snap to a tenth of a penny on the display lot, so floors read cleanly.
            _floor = (long)Math.Round(Math.Round(perLot / 0.96) * 0.96 / lot);
            QueueRedraw();
        }

        public override void _Draw()
        {
            float y = Size.Y / 2;
            DrawRect(new Rect2(0, y - 2, Size.X, 4), Palette.PaperDeep);
            DrawRect(new Rect2(0, y - 2, X(_floor), 4), new Color("C9917F"));
            float px = X(_price);
            DrawLine(new Vector2(px, y - Kit.Px(14)), new Vector2(px, y + Kit.Px(14)), Palette.Ink, 2);
            Kit.Text(this, Kit.Caps, Kit.Px(12), new Vector2(px, y - Kit.Px(18)), "PRICE NOW " + Ui.Money(_price * Ui.Lot(_good)), Palette.Ink, HorizontalAlignment.Center);
            float fx = X(_floor);
            DrawRect(new Rect2(fx - Kit.Px(8), y - Kit.Px(11), Kit.Px(16), Kit.Px(22)), Palette.Prussian);
            Kit.Text(this, Kit.Caps, Kit.Px(12), new Vector2(fx, y + Kit.Px(28)), _floor > 0 ? "YOUR FLOOR " + Ui.Money(_floor * Ui.Lot(_good)) : "ANY PRICE", Palette.Prussian, HorizontalAlignment.Center);
        }
    }

    /// <summary>Bars of what is left on offer: now, then week by week.</summary>
    private sealed partial class WeekBars : Control
    {
        private readonly long[] _v;
        public WeekBars() : this(Array.Empty<long>()) { }
        public WeekBars(long[] v) { _v = v; }
        public override void _Draw()
        {
            if (_v.Length == 0) return;
            float top = Kit.Px(26), bottom = Size.Y - Kit.Px(28), h = bottom - top;
            long max = Math.Max(1, _v.Max());
            float slot = Size.X / _v.Length, bw = slot * 0.56f;
            for (int i = 0; i < _v.Length; i++)
            {
                float cx = slot * (i + 0.5f), bh = h * _v[i] / max;
                var c = new Color("4A6680").Lerp(new Color("9AA8B4"), i / (float)Math.Max(1, _v.Length - 1));
                DrawRect(new Rect2(cx - bw / 2, bottom - bh, bw, bh), c);
                Kit.Text(this, Kit.Serif, Kit.Px(17), new Vector2(cx, bottom - bh - Kit.Px(6)), Ui.Qty(_v[i]), Palette.Ink, HorizontalAlignment.Center);
                Kit.Text(this, Kit.Serif, Kit.Px(18), new Vector2(cx, bottom + Kit.Px(22)), i == 0 ? "now" : $"wk {i}", Palette.InkSoft, HorizontalAlignment.Center);
            }
            DrawLine(new Vector2(0, bottom), new Vector2(Size.X, bottom), Palette.Ink, 1.5f);
        }
    }
}
