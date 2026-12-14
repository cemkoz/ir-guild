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
/// The warehouse in one town (ADR-027; approved mock /mnt/project-files/logistics/mock-warehouse.png): what you hold there and
/// what your works make and use, then the standing orders that run on it every week, top to bottom.
/// </summary>
public partial class WarehouseScreen : VBoxContainer
{
    private readonly GameSession _game;
    private readonly string _city;
    private readonly Action _back;
    private readonly Action<string, long?, string?> _openOrder; // city, order or route id to edit, kind for a new one
    public Action? OpenSelling;
    private readonly VBoxContainer _body = new();

    public WarehouseScreen() : this(null!, "", () => { }, (_, _, _) => { }) { }

    public WarehouseScreen(GameSession game, string city, Action back, Action<string, long?, string?> openOrder)
    {
        _game = game; _city = city; _back = back; _openOrder = openOrder;
        SizeFlagsVertical = SizeFlags.ExpandFill;
        AddThemeConstantOverride("separation", Kit.Px(10));
        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        _body.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _body.AddThemeConstantOverride("separation", Kit.Px(10));
        scroll.AddChild(_body);
        AddChild(scroll);
        if (game == null) return;
        Action onChanged = () => { if (IsInsideTree()) Build(); };
        game.Changed += onChanged;
        TreeExiting += () => game.Changed -= onChanged;
        Build();
    }

    private string Town(string id) => _game.City(id).Name;

    /// <summary>A standing order or a route from this town, in the firm's shared order of evaluation.</summary>
    private sealed record Item(long Priority, long Id, OrderSnapshot? Order, RouteSnapshot? Route)
    {
        public string GoodId => Order?.Good ?? Route!.Good;
        public bool Enabled => Order?.Enabled ?? Route!.Enabled;
    }

    private List<Item> Items()
    {
        var g = _game;
        var items = (g.Player.Orders ?? Array.Empty<OrderSnapshot>()).Where(o => o.City == _city).Select(o => new Item(o.Priority, o.Id, o, null))
            .Concat(g.Snap.Routes.Where(r => r.Firm == g.Me && r.From == _city).Select(r => new Item(r.Priority, r.Id, null, r)))
            .ToList();
        // Buy-up-to orders run before the works (not in the weekly sequence): list them last, as the mock does.
        return items.OrderBy(i => i.Order?.Kind == "buy" ? 1 : 0).ThenBy(i => i.Priority).ThenBy(i => i.Id).ToList();
    }

    private void Build()
    {
        Ui.Clear(_body);
        var g = _game;
        var p = g.Player;

        // ── Title row: name, the rule in one line, space and upkeep, back.
        var head = new HBoxContainer();
        head.AddThemeConstantOverride("separation", Kit.Px(20));
        head.AddChild(Kit.Label($"{Town(_city)} warehouse", Kit.Display, 44, Palette.Ink));
        var sub = Kit.Label("Your goods here wait for your orders. Your works' own output still sells here unless an order keeps it.", Kit.Italic, 19, Palette.InkSoft, true);
        sub.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        sub.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        head.AddChild(sub);
        var wh = p.Warehouses?.FirstOrDefault(w => w.City == _city);
        long cap = wh?.CapacityTonnes ?? g.Data.Economy.WarehouseBaseTonnes, held = wh?.TonnesHeld ?? 0;
        bool works = g.Snap.Buildings.Any(b => b.Firm == g.Me && b.City == _city);
        var space = new VBoxContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter };
        space.AddThemeConstantOverride("separation", Kit.Px(3));
        var spaceCap = Kit.Label("SPACE", Kit.Caps, 13, Palette.InkSoft);
        spaceCap.HorizontalAlignment = HorizontalAlignment.Right;
        space.AddChild(spaceCap);
        space.AddChild(new SpaceBar(held, cap) { CustomMinimumSize = new Vector2(Kit.Px(270), Kit.Px(14)), TooltipText = "Tons held here (free stock and goods on offer) against the warehouse's capacity. Over capacity you pay storage on each ton." });
        var e = g.Data.Economy;
        string upkeep = works ? "your works' yard is free" : $"upkeep {Ui.Money(e.WarehouseUpkeepPerMonthFarthings)} a month";
        if (held > cap) upkeep += $" · storage {Ui.Money((held - cap) * e.StoragePerTonneMonthFarthings)} over";
        var spaceNote = Kit.Label($"{Ui.Qty(held)} of {Ui.Qty(cap)} ton · {upkeep}", Kit.Italic, 16, held > cap ? Palette.LossText : Palette.InkSoft);
        spaceNote.HorizontalAlignment = HorizontalAlignment.Right;
        space.AddChild(spaceNote);
        head.AddChild(space);
        var enlarge = RouteDialog.PlanButton($"+{e.WarehouseExpandTonnes} t", () => g.Do(new ExpandWarehouseCommand(g.Tick, g.Me, _city)),
            tip: $"Enlarge this warehouse by {e.WarehouseExpandTonnes} tons for {Ui.Money(e.WarehouseExpandFarthings)}");
        enlarge.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        head.AddChild(enlarge);
        var desk = RouteDialog.PlanButton("Selling desk", () => OpenSelling?.Invoke(), tip: "Everything you have on offer, town by town");
        desk.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        head.AddChild(desk);
        var back = RouteDialog.PlanButton("‹ Back", _back);
        back.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        head.AddChild(back);
        _body.AddChild(head);

        // ── Goods table.
        var flows = RoutePlan.OwnFlows(g, _city);
        var items = Items();
        var goods = p.Inventory.Where(i => i.City == _city && i.Quantity > 0).Select(i => i.Good)
            .Concat((p.OnOffer ?? Array.Empty<OfferSnapshot>()).Where(o => o.City == _city).Select(o => o.Good))
            .Concat(flows.Keys).Concat(items.Select(i => i.GoodId)).Distinct()
            .Where(id => g.Player.GoodsInPlay.Contains(id) || g.Market(_city, id).Status == GoodStatus.Active).ToList();
        // Within a production stage put the house’s own goods first.
        goods = goods.OrderBy(id => flows.ContainsKey(id) ? 0 : 1).ThenBy(id => g.Good(id).Name, StringComparer.Ordinal).ToList();

        _body.AddChild(TableHead());
        if (goods.Count == 0)
            _body.AddChild(Kit.Label("Nothing here yet. Goods arrive from your works, from your routes, or from a buy order.", Kit.Italic, 18, Palette.InkSoft, true));
        var shipments = g.Snap.Shipments.Where(s => s.Firm == g.Me).ToList();
        foreach (var (rows, id) in g.Sectors.Goods(_body, "warehouse", goods, g.Good))
        {
            var gd = g.Good(id);
            long onHand = g.Holding(_city, id);
            long offered = (p.OnOffer ?? Array.Empty<OfferSnapshot>()).Where(o => o.City == _city && o.Good == id).Sum(o => o.Quantity);
            flows.TryGetValue(id, out var f);
            long makeWk = f.Made / 4, useWk = f.Used / 4;
            long reserved = Math.Min(onHand, items.Where(i => i.Order is { Kind: "keep", Enabled: true } && i.GoodId == id).Sum(i => i.Order!.Holding));
            var outgoing = shipments.Where(s => s.From == _city && s.Good == id).GroupBy(s => s.To).Select(x => $"→ {Ui.Qty(x.Sum(s => s.Quantity))} to {Town(x.Key)}");
            var incoming = shipments.Where(s => s.To == _city && s.Good == id).GroupBy(s => s.From)
                .Select(x => $"← {Ui.Qty(x.Sum(s => s.Quantity))} from {Town(x.Key)}, {Ui.Days((int)Math.Max(1, x.Min(s => s.ArrivalTick) - g.Tick))}");
            string afloat = string.Join("; ", outgoing.Concat(incoming));
            string tags = string.Join(" · ", new[] { g.Market(_city, id).Status != GoodStatus.Active ? "NO TRADE HERE" : null, makeWk > 0 ? $"MAKE {Ui.Qty(makeWk)} / WK" : null, useWk > 0 ? $"USE {Ui.Qty(useWk)} / WK" : null }.Where(s => s != null));
            string cover = useWk > 0 ? (onHand / (double)useWk).ToString("0.0", CultureInfo.InvariantCulture) + " wk" : "—";
            rows.AddChild(GoodRow(gd, onHand, tags, reserved, offered, afloat, cover));
        }

        // ── Standing orders.
        var rule = new HBoxContainer();
        rule.AddThemeConstantOverride("separation", Kit.Px(12));
        rule.AddChild(Kit.Label("STANDING ORDERS", Kit.Caps, 14, Palette.Ink));
        rule.AddChild(Kit.Label("RUN EVERY WEEK, TOP TO BOTTOM · EACH SEES ONLY WHAT THE ONES ABOVE LEFT · ▲▼ TO REORDER · CLICK ONE TO CHANGE IT", Kit.Caps, 13, Palette.InkSoft));
        _body.AddChild(new Control { CustomMinimumSize = new Vector2(0, Kit.Px(8)) });
        _body.AddChild(rule);
        if (items.Count == 0)
            _body.AddChild(Kit.Label("No orders yet: your works buy their inputs and sell their output here by themselves. Orders are for keeping, sending and selling on your own terms.",
                Kit.Italic, 18, Palette.InkSoft, true));
        for (int i = 0; i < items.Count; i++) _body.AddChild(OrderRow(i + 1, items[i]));

        // ── New order and last week in short.
        var foot = new HBoxContainer();
        foot.AddThemeConstantOverride("separation", Kit.Px(22));
        var add = RouteDialog.PlanButton("+ New order", () => _openOrder(_city, null, null), primary: true);
        foot.AddChild(add);
        var parts = new List<string>();
        foreach (var (id, fl) in flows.Where(x => x.Value.Made > 0)) parts.Add($"made {Ui.Qty(fl.Made / 4)} {g.Good(id).Unit} {g.Good(id).Name.ToLowerInvariant()}");
        foreach (var it in items)
        {
            var gd = g.Good(it.GoodId);
            string u = $"{gd.Unit} {gd.Name.ToLowerInvariant()}";
            if (it.Route is { SentLastWeek: > 0 } r) parts.Add($"[b]sent {Ui.Qty(r.SentLastWeek)} {u} to {Town(r.To)}[/b]");
            else if (it.Order is { LastWeek: > 0 } o)
                parts.Add(o.Kind switch { "keep" => $"kept {Ui.Qty(o.LastWeek)} {u}", "offer" => $"offered {Ui.Qty(o.LastWeek)} {u} here", _ => $"bought {Ui.Qty(o.LastWeek)} {u}" });
        }
        if (parts.Count > 0)
        {
            foot.AddChild(Kit.Label("LAST WEEK", Kit.Caps, 13, Palette.InkSoft));
            var l = Rich.Label(string.Join(" · ", parts), 19, Palette.Ink);
            l.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            l.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            foot.AddChild(l);
        }
        _body.AddChild(foot);
    }

    // Columns after the good: On hand | Your works | Reserved | On offer | Afloat | Weeks of cover (mock px).
    private static readonly float[] Cols = { 130, 270, 150, 140, 410, 210 };

    private static Control TableHead()
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 0);
        var good = Kit.Label("GOOD", Kit.Caps, 13, Palette.InkSoft);
        good.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        row.AddChild(good);
        (string t, string? tip)[] heads =
        {
            ("ON HAND", "In your warehouse here, free or kept"), ("YOUR WORKS", "What your works here make and use a week at last month's pace"),
            ("RESERVED", "Held back by Keep orders for your works"), ("ON OFFER", "Goods put up for sale here: they stay yours and sell week by week, as fast as the town takes them"), ("AFLOAT", "Your cargoes on the way from or to here"),
            ("WEEKS OF COVER", "How long what you hold lasts your works here"),
        };
        for (int i = 0; i < heads.Length; i++)
        {
            var l = Kit.Label(heads[i].t, Kit.Caps, 13, heads[i].tip != null && i >= 2 ? Palette.Prussian : Palette.InkSoft);
            l.CustomMinimumSize = new Vector2(Kit.Px(Cols[i]), 0);
            l.HorizontalAlignment = HorizontalAlignment.Right;
            l.TooltipText = heads[i].tip ?? "";
            l.MouseFilter = MouseFilterEnum.Stop;
            row.AddChild(l);
        }
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", Kit.Px(4));
        box.AddChild(row);
        box.AddChild(new ColorRect { Color = Palette.Ink, CustomMinimumSize = new Vector2(0, 1) });
        return box;
    }

    private Control GoodRow(IRGuild.Sim.Data.Good gd, long onHand, string tags, long reserved, long offered, string afloat, string cover)
    {
        var card = new PanelContainer();
        var sb = new StyleBoxFlat { BgColor = new Color(0, 0, 0, 0), BorderColor = Palette.PaperEdge, BorderWidthBottom = 1, ContentMarginTop = Kit.Px(8), ContentMarginBottom = Kit.Px(8), ContentMarginLeft = Kit.Px(6), ContentMarginRight = Kit.Px(10) };
        card.AddThemeStyleboxOverride("panel", sb);
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 0);
        card.AddChild(row);
        var name = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        name.AddThemeConstantOverride("separation", Kit.Px(10));
        if (Kit.GoodIcon(gd.Id) is { } icon)
            name.AddChild(new TextureRect { Texture = icon, CustomMinimumSize = new Vector2(Kit.Px(34), Kit.Px(34)), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, SizeFlagsVertical = SizeFlags.ShrinkCenter });
        var nl = Rich.Label($"[b][good:{gd.Id}|{Rich.Escape(gd.Name)}][/b] [i][color=#{Palette.InkFaint.ToHtml(false)}]/{gd.Unit}[/color][/i]", 23, Palette.Ink);
        nl.FitContent = true;
        nl.AutowrapMode = TextServer.AutowrapMode.Off;
        nl.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        nl.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        name.AddChild(nl);
        row.AddChild(name);

        Label Num(string s, float w, Font? f = null, int size = 24, Color? c = null)
        {
            var l = Kit.Label(s, f ?? Kit.Bold, size, c ?? Palette.Ink);
            l.CustomMinimumSize = new Vector2(Kit.Px(w), 0);
            l.HorizontalAlignment = HorizontalAlignment.Right;
            l.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            l.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            row.AddChild(l);
            return l;
        }
        Num(Ui.Qty(onHand), Cols[0]);
        var tagBox = new HBoxContainer { CustomMinimumSize = new Vector2(Kit.Px(Cols[1]), 0), Alignment = BoxContainer.AlignmentMode.End };
        if (tags != "")
        {
            var tag = Kit.Label(tags, Kit.Caps, 13, new Color("8A6A22"));
            var tsb = new StyleBoxFlat { BgColor = new Color("F6EBCB"), BorderColor = Palette.Gilt, ContentMarginLeft = 8, ContentMarginRight = 8, ContentMarginTop = 1, ContentMarginBottom = 1, BorderWidthLeft = 3 };
            tag.AddThemeStyleboxOverride("normal", tsb);
            tag.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            tagBox.AddChild(tag);
        }
        row.AddChild(tagBox);
        Num(reserved > 0 ? Ui.Qty(reserved) : "—", Cols[2], Kit.Serif, 22);
        Num(offered > 0 ? Ui.Qty(offered) : "—", Cols[3], Kit.Serif, 22);
        Num(afloat == "" ? "—" : afloat, Cols[4], Kit.Italic, 18, Palette.InkSoft).TooltipText = afloat;
        Num(cover, Cols[5], Kit.Serif, 22);
        return card;
    }

    /// <summary>One order as a sentence, its last week, an on/off switch, ▲▼ to move it and × to delete it. Click to change it.</summary>
    private Control OrderRow(int n, Item it)
    {
        var g = _game;
        var card = new PanelContainer { MouseFilter = MouseFilterEnum.Stop, MouseDefaultCursorShape = CursorShape.PointingHand };
        var sb = new StyleBoxFlat { BgColor = it.Enabled ? new Color("F8F1E2") : new Color("EDE3CF"), BorderColor = Palette.PaperEdge, ContentMarginLeft = Kit.Px(10), ContentMarginRight = Kit.Px(14), ContentMarginTop = Kit.Px(6), ContentMarginBottom = Kit.Px(6) };
        sb.SetBorderWidthAll(1);
        card.AddThemeStyleboxOverride("panel", sb);
        card.GuiInput += ev => { if (ev is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) _openOrder(_city, it.Id, it.Route != null ? "send" : null); };
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", Kit.Px(12));
        card.AddChild(row);

        var arrows = new VBoxContainer();
        arrows.AddThemeConstantOverride("separation", 0);
        Button Arrow(string t, int d, string tip)
        {
            var b = new Button { Text = t, Flat = true, FocusMode = FocusModeEnum.None, TooltipText = tip, CustomMinimumSize = new Vector2(Kit.Px(26), Kit.Px(20)) };
            b.AddThemeFontSizeOverride("font_size", Kit.Px(13));
            b.AddThemeColorOverride("font_color", Palette.InkSoft);
            b.Pressed += () => g.Do(new MoveOrderCommand(g.Tick, g.Me, it.Id, d));
            arrows.AddChild(b);
            return b;
        }
        bool weekly = it.Order?.Kind != "buy";
        Arrow("▲", -1, "Run earlier").Disabled = !weekly;
        Arrow("▼", +1, "Run later").Disabled = !weekly;
        row.AddChild(arrows);
        row.AddChild(new NumberDisc(n));

        var text = Rich.Label(Sentence(it), 23, it.Enabled ? Palette.Ink : Palette.InkFaint);
        text.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        text.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        text.FitContent = true;
        row.AddChild(text);

        var last = new VBoxContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter };
        last.AddThemeConstantOverride("separation", 0);
        var lc = Kit.Label("LAST WEEK", Kit.Caps, 12, Palette.InkSoft);
        lc.HorizontalAlignment = HorizontalAlignment.Right;
        last.AddChild(lc);
        var gd = g.Good(it.GoodId);
        string lw = it.Route != null ? (it.Route.SentLastWeek > 0 ? $"sent {Ui.Qty(it.Route.SentLastWeek)} {gd.Unit}" : "sent —")
            : it.Order!.Kind switch
            {
                "keep" => it.Order.LastWeek > 0 ? $"reserved {Ui.Qty(it.Order.LastWeek)} {gd.Unit}" : "reserved —",
                "offer" => it.Order.LastWeek > 0 ? $"offered {Ui.Qty(it.Order.LastWeek)} {gd.Unit}" : "offered —",
                _ => it.Order.LastWeek > 0 ? $"bought {Ui.Qty(it.Order.LastWeek)} {gd.Unit}" : "bought —",
            };
        var lv = Kit.Label(lw, Kit.Bold, 19, Palette.Ink);
        lv.HorizontalAlignment = HorizontalAlignment.Right;
        last.AddChild(lv);
        row.AddChild(last);

        var sw = new CheckButton { ButtonPressed = it.Enabled, FocusMode = FocusModeEnum.None, TooltipText = it.Enabled ? "On: runs every week" : "Off: kept, but does nothing", SizeFlagsVertical = SizeFlags.ShrinkCenter };
        sw.Toggled += on =>
        {
            if (it.Order is { } o)
                g.Do(new SetOrderCommand(g.Tick, g.Me, o.City, o.Good, o.Kind, o.Amount, o.Weeks, o.PriceLimit, on, o.Id));
            else if (it.Route is { } r)
                g.Do(new SetRouteOrderCommand(g.Tick, g.Me, r.Id, r.QuantityPerMonth, r.Threshold, r.OfferFloor, r.MaxBuyPrice, on));
        };
        row.AddChild(sw);
        var del = new Button { Text = "×", Flat = true, FocusMode = FocusModeEnum.None, TooltipText = "Delete this order", SizeFlagsVertical = SizeFlags.ShrinkCenter };
        del.AddThemeFontSizeOverride("font_size", Kit.Px(24));
        del.AddThemeColorOverride("font_color", Palette.InkSoft);
        del.Pressed += () =>
        {
            if (it.Order != null) g.Do(new DeleteOrderCommand(g.Tick, g.Me, it.Id));
            else g.Do(new DeleteRouteCommand(g.Tick, g.Me, it.Id));
        };
        row.AddChild(del);
        return card;
    }

    private static string U(string s) => $"[u][color=#{Palette.Prussian.ToHtml(false)}]{s}[/color][/u]";

    /// <summary>The order in words, with its settings underlined and goods and towns linked (mock: "Keep cotton yarn for my works here 2 weeks' use").</summary>
    internal string Sentence(object item) => item is Item it ? Sentence(_game, it.Order, it.Route) : "";

    internal static string Sentence(GameSession g, OrderSnapshot? o, RouteSnapshot? r)
    {
        if (r != null)
        {
            var gd = g.Good(r.Good);
            string qty = r.Threshold >= 0
                ? $"{U("Send")} any surplus [good:{gd.Id}] over {U($"{Ui.Qty(r.Threshold)} {gd.Unit}")}" + (r.QuantityPerMonth > 0 ? $", at most {Ui.Qty(r.QuantityPerMonth)} a month," : "")
                : $"{U("Send")} {U($"{Ui.Qty(r.QuantityPerMonth)} {gd.Unit}")} [good:{gd.Id}] a month";
            string buy = r.BuyAtOrigin ? (r.MaxBuyPrice > 0 ? $", buying if short up to {U(Ui.UnitPrice(r.MaxBuyPrice, gd))}" : ", buying if short") : "";
            string there = r.SellAtDestination ? " → " + U("on offer there") + (r.OfferFloor > 0 ? $", no lower than {U(Ui.UnitPrice(r.OfferFloor, gd))}" : "")
                : " → " + U("my warehouse there");
            return $"{qty} to [town:{r.To}]{there}{buy}";
        }
        if (o == null) return "";
        var g2 = g.Good(o.Good);
        string held = o.Holding > 0 && o.Weeks > 0 ? $" [i]≈ {Ui.Qty(o.Holding)} {g2.Unit}[/i]" : "";
        return o.Kind switch
        {
            "keep" => o.Weeks > 0 ? $"{U("Keep")} [good:{g2.Id}] for my works here {U($"{o.Weeks} week{(o.Weeks == 1 ? "" : "s")}' use")}{held}"
                : $"{U("Keep")} {U($"{Ui.Qty(o.Amount)} {g2.Unit}")} [good:{g2.Id}] here",
            "offer" => $"{U("Offer")} [good:{g2.Id}] surplus over {U(Ui.Qty(o.Amount))} here" + (o.PriceLimit > 0 ? $", no lower than {U(Ui.UnitPrice(o.PriceLimit, g2))}" : ", at any price"),
            _ => $"{U("Buy")} [good:{g2.Id}] up to {U($"{Ui.Qty(o.Amount)} {g2.Unit}")}" + (o.PriceLimit > 0 ? $", no dearer than {U(Ui.UnitPrice(o.PriceLimit, g2))}" : ""),
        };
    }

    /// <summary>Warehouse space used: umber fill on paper, madder past capacity.</summary>
    private sealed partial class SpaceBar : Control
    {
        private readonly long _held, _cap;
        public SpaceBar() : this(0, 1) { }
        public SpaceBar(long held, long cap) { _held = held; _cap = Math.Max(1, cap); MouseFilter = MouseFilterEnum.Stop; }
        public override void _Draw()
        {
            var r = new Rect2(Vector2.Zero, Size);
            DrawRect(r, Palette.PaperLight);
            float share = Math.Min(1f, _held / (float)_cap);
            DrawRect(new Rect2(0, 0, Size.X * share, Size.Y), _held > _cap ? Palette.LossText : new Color("7A5634"));
            DrawRect(r, Palette.InkSoft, false, 1);
        }
    }

    /// <summary>Filled number disc for an order's place in the sequence.</summary>
    internal sealed partial class NumberDisc : Control
    {
        private readonly int _n;
        public NumberDisc() : this(1) { }
        public NumberDisc(int n) { _n = n; CustomMinimumSize = new Vector2(Kit.Px(30), Kit.Px(30)); SizeFlagsVertical = SizeFlags.ShrinkCenter; MouseFilter = MouseFilterEnum.Ignore; }
        public override void _Draw()
        {
            var c = Size / 2;
            DrawCircle(c, Size.X / 2 - 1, Palette.Ink);
            Kit.Text(this, Kit.Sans, Kit.Px(16), new Vector2(c.X, c.Y + Kit.Px(6)), _n.ToString(CultureInfo.InvariantCulture), Palette.PaperLight, HorizontalAlignment.Center);
        }
    }
}
