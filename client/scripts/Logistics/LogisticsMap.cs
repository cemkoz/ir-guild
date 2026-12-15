using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using IRGuild.Client.Widgets;
using IRGuild.Sim;
using IRGuild.Sim.Commands;
using IRGuild.Sim.Trade;

namespace IRGuild.Client;

/// <summary>
/// The logistics map (ADR-027; approved mock /mnt/project-files/logistics/mock-map.png): every standing route as an arrow, a month
/// at a time, with what needs your attention (offers held under their floor, warehouses filling up) and the month's totals.
/// </summary>
public partial class LogisticsMap : VBoxContainer
{
    private readonly GameSession _game;
    private readonly Action _back;
    private readonly Action<string, long?, string?> _openOrder;
    private readonly Action<string> _openWarehouse;
    private readonly Action<string?> _openSelling;
    private bool _lastMonth;
    private readonly MapView _map = new();
    private readonly FlowLayer _flows;
    private readonly VBoxContainer _side = new();
    private Button? _thisBtn, _lastBtn;

    public LogisticsMap() : this(null!, () => { }, (_, _, _) => { }, _ => { }, _ => { }) { }

    public LogisticsMap(GameSession game, Action back, Action<string, long?, string?> openOrder, Action<string> openWarehouse, Action<string?> openSelling)
    {
        _game = game; _back = back; _openOrder = openOrder; _openWarehouse = openWarehouse; _openSelling = openSelling;
        SizeFlagsVertical = SizeFlags.ExpandFill;
        AddThemeConstantOverride("separation", Kit.Px(14));
        _flows = new FlowLayer(this);
        if (game == null) return;

        // ── Title, month toggle, back.
        var head = new HBoxContainer();
        head.AddThemeConstantOverride("separation", Kit.Px(20));
        head.AddChild(Kit.Label("Logistics", Kit.Display, 44, Palette.Ink));
        head.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        var seg = new HBoxContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter };
        seg.AddThemeConstantOverride("separation", 0);
        _thisBtn = RouteDialog.Segment("This month", () => SetMonth(false), "So far this month");
        _lastBtn = RouteDialog.Segment("Last month", () => SetMonth(true), "The whole of last month");
        seg.AddChild(_thisBtn);
        seg.AddChild(_lastBtn);
        head.AddChild(seg);
        var backBtn = RouteDialog.PlanButton("‹ Ledger", back);
        backBtn.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        head.AddChild(backBtn);
        AddChild(head);

        // ── Map on the left, what needs you and the month's figures on the right.
        var body = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        body.AddThemeConstantOverride("separation", Kit.Px(30));
        var frame = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill, ClipContents = true };
        var fsb = new StyleBoxFlat { BgColor = UiTheme.Sea, BorderColor = Palette.Ink };
        fsb.SetBorderWidthAll(2);
        frame.AddThemeStyleboxOverride("panel", fsb);
        _map.ShowLegend = false;
        _map.ShowMyRoutes = false;
        _map.ShowPort = game.HasAgency;
        _map.Bind(game);
        _map.CityClicked += c => { if (HasStore(c)) _openWarehouse(c); };
        _flows.SetAnchorsPreset(LayoutPreset.FullRect);
        _flows.MouseFilter = MouseFilterEnum.Pass;
        _map.AddChild(_flows);
        _map.Draw += () => _flows.QueueRedraw();
        frame.AddChild(_map);
        body.AddChild(frame);
        var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(Kit.Px(560), 0), HorizontalScrollMode = ScrollContainer.ScrollMode.ShowNever, VerticalScrollMode = ScrollContainer.ScrollMode.Reserve };
        _side.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _side.AddThemeConstantOverride("separation", Kit.Px(12));
        scroll.AddChild(_side);
        body.AddChild(scroll);
        AddChild(body);

        Action onChanged = () => { if (IsInsideTree()) Build(false); };
        game.Changed += onChanged;
        TreeExiting += () => game.Changed -= onChanged;
        Build(true);
    }

    private void SetMonth(bool last) { _lastMonth = last; Build(false); }
    internal void ShowLastMonth() => SetMonth(true);

    private IEnumerable<RouteSnapshot> MyRoutes => _game.Snap.Routes.Where(r => r.Firm == _game.Me);
    private IReadOnlyList<OfferSnapshot> Offers => _game.Player.OnOffer ?? Array.Empty<OfferSnapshot>();
    private bool HasStore(string city) =>
        (_game.Player.Warehouses?.Any(w => w.City == city) ?? false) || _game.Snap.Buildings.Any(b => b.Firm == _game.Me && b.City == city)
        || _game.Player.Inventory.Any(i => i.City == city && i.Quantity > 0);

    private long Moved(RouteSnapshot r) => _lastMonth ? r.ShippedLastMonth : r.ShippedThisMonth;

    /// <summary>An offer held: the market's price is under its floor, so it sells nothing.</summary>
    private bool Held(OfferSnapshot o) => o.Quantity > 0 && o.FloorFarthings > 0 && _game.Market(o.City, o.Good).PriceFarthings < o.FloorFarthings;

    internal sealed record Flow(RouteSnapshot Route, long Qty, string Label, bool Blocked, bool Paused);

    private void Build(bool refocus)
    {
        var g = _game;
        RouteDialog.SegStyle(_thisBtn!, !_lastMonth);
        RouteDialog.SegStyle(_lastBtn!, _lastMonth);

        var flows = new List<Flow>();
        foreach (var r in MyRoutes.Where(r => r.ClosedBecause == null || r.Enabled))
        {
            var gd = g.Good(r.Good);
            long q = Moved(r);
            var offer = Offers.FirstOrDefault(o => o.City == r.To && o.Good == r.Good);
            bool blocked = !_lastMonth && r.SellAtDestination && offer != null && Held(offer);
            string name = gd.Name.ToLowerInvariant();
            string label = !_lastMonth && !r.Enabled ? $"{name} · paused"
                 : !_lastMonth && r.ClosedBecause != null ? $"{name} · {r.ClosedBecause}"
                : blocked ? $"{name} · floor {Ui.UnitPrice(offer!.FloorFarthings, gd)} not met"
                : q == 0 ? $"{name} · " + (_lastMonth ? "nothing sent" : "nothing yet")
                : $"{name} {Ui.Qty(q)} {gd.Unit}" + (r.SellAtDestination ? " · on offer" : " · to store");
            flows.Add(new Flow(r, q, label, blocked || (!_lastMonth && r.ClosedBecause != null), !_lastMonth && !r.Enabled));
        }
        var nodes = flows.SelectMany(f => new[] { f.Route.From, f.Route.To })
            .Concat(g.Player.Warehouses?.Where(w => w.TonnesHeld > 0).Select(w => w.City) ?? Enumerable.Empty<string>())
            .Concat(Offers.Where(o => o.Quantity > 0).Select(o => o.City))
            .Where(c => !g.City(c).Abroad || g.HasAgency(c)).Distinct().ToList();
        _flows.Set(flows, nodes.Select(c => (c, HasStore(c))).ToList());
        if (refocus) _map.FocusOn(nodes.Count > 0 ? nodes : null);
        BuildSide(flows);
    }

    private void BuildSide(List<Flow> flows)
    {
        Ui.Clear(_side);
        var g = _game;
        var e = g.Data.Economy;
        _side.AddChild(Heading("CURRENT ALERTS"));
        int cards = 0;
        foreach (var o in Offers.Where(Held).OrderByDescending(o => o.Quantity * o.FloorFarthings).Take(4))
        {
            var gd = g.Good(o.Good);
            long price = g.Market(o.City, o.Good).PriceFarthings;
            string town = g.City(o.City).Name;
            var o1 = o;
            _side.AddChild(Card(Palette.LossText,
                $"[b]{Rich.Escape(gd.Name)} at {Rich.Escape(town)} is stuck.[/b] [town:{o.City}|{Rich.Escape(town)}] pays {Ui.UnitPrice(price, gd)}; your floor is {Ui.UnitPrice(o.FloorFarthings, gd)}. {Ui.Qty(o.Quantity)} {gd.Unit} waiting there.",
                RouteDialog.PlanButton($"Lower floor to {Ui.UnitPrice(price, gd)}", () =>
                {
                    g.Do(new WithdrawOfferCommand(g.Tick, g.Me, o1.City, o1.Good, o1.Quantity));
                    g.Do(new OfferCommand(g.Tick, g.Me, o1.City, o1.Good, o1.Quantity, price));
                }, tip: "Sell at today's price: it starts going at next week's fill"),
                RouteDialog.PlanButton("Take it off offer", () => g.Do(new WithdrawOfferCommand(g.Tick, g.Me, o1.City, o1.Good, o1.Quantity)),
                    tip: $"Keep it in store at {town}; send it elsewhere with an order"),
                RouteDialog.PlanButton("Selling desk ›", () => _openSelling(o1.Good))));
            cards++;
        }
        foreach (var w in g.Player.Warehouses ?? Array.Empty<WarehouseSnapshot>())
        {
            if (w.CapacityTonnes <= 0 || w.TonnesHeld * 100 < w.CapacityTonnes * 85) continue;
            long pct = w.TonnesHeld * 100 / w.CapacityTonnes;
            string town = g.City(w.City).Name;
            var w1 = w;
            _side.AddChild(Card(Palette.Gilt,
                $"[b]{Rich.Escape(town)} warehouse {pct}% full.[/b] Storage over {Ui.Qty(w.CapacityTonnes)} ton costs {Ui.Money(e.StoragePerTonneMonthFarthings)} a ton a month.",
                RouteDialog.PlanButton($"Enlarge · {Ui.Money(e.WarehouseExpandFarthings)}", () => g.Do(new ExpandWarehouseCommand(g.Tick, g.Me, w1.City)),
                    tip: $"+{e.WarehouseExpandTonnes} tons"),
                RouteDialog.PlanButton("Open ›", () => _openWarehouse(w1.City))));
            cards++;
        }
        if (cards == 0)
            _side.AddChild(Kit.Label(flows.Count == 0 ? "No routes yet." : "No alerts.",
                Kit.Italic, 20, Palette.InkSoft, true));

        // ── The month in figures.
        _side.AddChild(Heading(_lastMonth ? "LAST MONTH" : "THIS MONTH SO FAR"));
        var p = g.Player;
        string moved = ByUnit(flows.Select(f => (f.Route.Good, f.Qty)));
        long carriage = _lastMonth ? p.Carriage : flows.Sum(f => f.Qty * f.Route.CarriagePerUnitFarthings);
        Fig("MOVED", moved == "" ? "nothing" : moved, null);
        Fig(_lastMonth ? "CARRIAGE" : "EST. COST", Ui.Money(carriage), _lastMonth ? "all your carriage, routes and works" : "on your routes, at today's rates");
        if (_lastMonth) Fig("SOLD", Ui.Money(p.Sales), "all your sales, works included", Palette.ProfitText);
        string onOffer = ByUnit(Offers.Select(o => (o.Good, o.Quantity)));
        Fig("OFFERED NOW", onOffer == "" ? "nothing" : onOffer, "now");
    }

    /// <summary>"9,600 lb · 2,000 yd": quantities summed by unit.</summary>
    private string ByUnit(IEnumerable<(string Good, long Qty)> items) => string.Join(" · ", items.Where(x => x.Qty > 0)
        .GroupBy(x => _game.Good(x.Good).Unit).OrderByDescending(gr => gr.Sum(x => x.Qty))
        .Select(gr => $"{Ui.Qty(gr.Sum(x => x.Qty))} {gr.Key}"));

    private void Fig(string caption, string value, string? note, Color? c = null)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", Kit.Px(14));
        var cap = Kit.Label(caption, Kit.Caps, 13, Palette.InkSoft);
        cap.CustomMinimumSize = new Vector2(Kit.Px(110), 0);
        cap.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        row.AddChild(cap);
        var v = Kit.Label(value, Kit.Serif, 24, c ?? Palette.Ink, true);
        v.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        v.HorizontalAlignment = HorizontalAlignment.Right;
        if (note != null) { v.MouseFilter = MouseFilterEnum.Pass; v.TooltipText = note; }
        row.AddChild(v);
        _side.AddChild(row);
    }

    private static Control Heading(string text)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", Kit.Px(10));
        row.AddChild(Kit.Label(text, Kit.Caps, 14, Palette.Ink));
        var rule = new ColorRect { Color = Palette.PaperEdge, CustomMinimumSize = new Vector2(0, 1), SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        row.AddChild(rule);
        return row;
    }

    private static Control Card(Color accent, string markup, params Button[] buttons)
    {
        var card = new PanelContainer();
        card.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = new Color("F8F1E2"), BorderColor = accent, BorderWidthLeft = 4,
            ContentMarginLeft = Kit.Px(18), ContentMarginRight = Kit.Px(14), ContentMarginTop = Kit.Px(12), ContentMarginBottom = Kit.Px(12) });
        var col = new VBoxContainer();
        col.AddThemeConstantOverride("separation", Kit.Px(10));
        var text = Rich.Label(markup, Kit.Px(20), Palette.Ink);
        text.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        col.AddChild(text);
        var acts = new HFlowContainer();
        acts.AddThemeConstantOverride("h_separation", Kit.Px(10));
        acts.AddThemeConstantOverride("v_separation", Kit.Px(8));
        foreach (var b in buttons) acts.AddChild(b);
        col.AddChild(acts);
        card.AddChild(col);
        return card;
    }

    /// <summary>Arrows and town marks drawn over the map; clicking an arrow opens its order.</summary>
    private sealed partial class FlowLayer : Control
    {
        private readonly LogisticsMap _owner;
        private List<Flow> _flows = new();
        private List<(string City, bool Store)> _nodes = new();
        private readonly List<(Vector2[] Pts, Rect2 Label)> _hits = new();
        private int _hover = -1;

        public FlowLayer() : this(null!) { }
        public FlowLayer(LogisticsMap owner) { _owner = owner; }

        public void Set(List<Flow> flows, List<(string, bool)> nodes) { _flows = flows; _nodes = nodes; QueueRedraw(); }

        private static Vector2 Bez(Vector2 a, Vector2 c, Vector2 b, float t) => a.Lerp(c, t).Lerp(c.Lerp(b, t), t);

        public override void _Draw()
        {
            var map = _owner._map;
            _hits.Clear();
            long max = Math.Max(1, _flows.Count == 0 ? 1 : _flows.Max(f => f.Qty));
            var font = Kit.Bold;
            int fs = Kit.Px(22);
            var labels = new List<(Vector2 At, string Text, Color C)>();
            var seen = new Dictionary<(string, string), int>();
            for (int i = 0; i < _flows.Count; i++)
            {
                var f = _flows[i];
                // Several routes between the same two towns: each bows a little wider, so arcs and labels don't sit on each other.
                int k0 = seen.TryGetValue((f.Route.From, f.Route.To), out var nk) ? nk : 0;
                seen[(f.Route.From, f.Route.To)] = k0 + 1;
                Vector2 a = map.ScreenPos(f.Route.From), b = map.ScreenPos(f.Route.To);
                float len = a.DistanceTo(b);
                if (len < 30) { _hits.Add((Array.Empty<Vector2>(), new Rect2())); continue; }
                var dir = (b - a) / len;
                var n = new Vector2(-dir.Y, dir.X);
                // Bow every arrow to its own left, so a pair of opposite routes between two towns shows as two arcs.
                var ctrl = (a + b) / 2 + n * (len * 0.16f + k0 * Kit.Px(70));
                var a2 = Bez(a, ctrl, b, 22 / len);
                var b2 = Bez(a, ctrl, b, 1 - 26 / len);
                var pts = new Vector2[25];
                for (int k = 0; k <= 24; k++) pts[k] = Bez(a2, ctrl, b2, k / 24f);
                var col = f.Blocked ? Palette.LossText : f.Paused ? Palette.InkFaint : Palette.Prussian;
                float w = f.Blocked || f.Paused || f.Qty == 0 ? 2.5f : 2.5f + 6f * Mathf.Sqrt(f.Qty / (float)max);
                if (i == _hover) w += 2;
                Kit.Line(this, pts, col, w, f.Blocked || f.Paused ? Kit.Dash.Dashed : Kit.Dash.Solid);
                // Arrowhead.
                var tip = pts[^1];
                var back = (pts[^1] - pts[^3]).Normalized();
                var side = new Vector2(-back.Y, back.X);
                float hs = 9 + w;
                DrawColoredPolygon(new[] { tip + back * 3, tip - back * hs + side * hs * 0.55f, tip - back * hs - side * hs * 0.55f }, col);
                // Label beside the arc's middle, on its outer side.
                var mid = Bez(a2, ctrl, b2, 0.5f) + n * (fs * 0.9f);
                float tw = Kit.Width(font, f.Label, fs);
                var at = new Vector2(mid.X - tw / 2, mid.Y + fs * 0.35f);
                var box = new Rect2(at.X - 4, at.Y - fs, tw + 8, fs * 1.4f);
                // Step outward until the label clears the ones already placed.
                var step = n * (fs * 1.4f);
                for (int tries = 0; tries < 8 && _hits.Any(h => h.Label.Intersects(box)); tries++) { at += step; box.Position += step; }
                labels.Add((at, f.Label, col));
                _hits.Add((pts, box));
            }
            // Town marks: a gilt square where you keep a store, a ring where you only sell.
            foreach (var (city, store) in _nodes)
            {
                var p = map.ScreenPos(city);
                if (store)
                {
                    float s = Kit.Px(30);
                    var r = new Rect2(p - new Vector2(s, s) / 2, new Vector2(s, s));
                    DrawRect(r, Palette.Gilt);
                    DrawRect(r, Palette.Ink, false, 2.5f);
                    DrawRect(new Rect2(p - new Vector2(s * 0.24f, s * 0.12f), new Vector2(s * 0.48f, s * 0.3f)), Palette.Ink);
                }
                else Kit.Circle(this, p, Kit.Px(13), Palette.Ink, 3f, Palette.PaperLight);
            }
            // Labels last, on a paper halo so they read over hatching and coast.
            foreach (var (at, text, c) in labels)
            {
                DrawStringOutline(font, at, text, HorizontalAlignment.Left, -1, fs, 7, new Color(Palette.PaperLight, 0.92f));
                DrawString(font, at, text, HorizontalAlignment.Left, -1, fs, c);
            }
            DrawKey();
        }

        private void DrawKey()
        {
            int fs = Kit.Px(17);
            var font = Kit.Serif;
            float w = Kit.Px(390), h = Kit.Px(86);
            var r = new Rect2(Kit.Px(22), Size.Y - h - Kit.Px(18), w, h);
            DrawRect(r, new Color("FAF4E6"));
            DrawRect(r, Palette.Ink, false, 2);
            float x0 = r.Position.X + Kit.Px(14), x1 = r.Position.X + w * 0.55f, y0 = r.Position.Y + Kit.Px(28), y1 = r.Position.Y + Kit.Px(62);
            float s = Kit.Px(20);
            DrawRect(new Rect2(x0, y0 - s * 0.75f, s, s), Palette.Gilt);
            DrawRect(new Rect2(x0, y0 - s * 0.75f, s, s), Palette.Ink, false, 2);
            Kit.Text(this, font, fs, new Vector2(x0 + s + 10, y0 + 2), "your warehouse", Palette.Ink);
            Kit.Circle(this, new Vector2(x0 + s / 2, y1 - s * 0.25f), s * 0.42f, Palette.Ink, 2f, Palette.PaperLight);
            Kit.Text(this, font, fs, new Vector2(x0 + s + 10, y1 + 2), "market only", Palette.Ink);
            DrawLine(new Vector2(x1, y0 - 5), new Vector2(x1 + Kit.Px(40), y0 - 5), Palette.Prussian, 4);
            Kit.Text(this, font, fs, new Vector2(x1 + Kit.Px(50), y0 + 2), "a route", Palette.Ink);
            Kit.Line(this, new Vector2(x1, y1 - 5), new Vector2(x1 + Kit.Px(40), y1 - 5), Palette.LossText, 2.5f, Kit.Dash.Dashed);
            Kit.Text(this, font, fs, new Vector2(x1 + Kit.Px(50), y1 + 2), "blocked", Palette.Ink);
        }

        private int HitAt(Vector2 pos)
        {
            for (int i = _hits.Count - 1; i >= 0; i--)
            {
                var (pts, label) = _hits[i];
                if (label.HasPoint(pos)) return i;
                for (int k = 0; k + 1 < pts.Length; k++)
                    if (Geometry2D.GetClosestPointToSegment(pos, pts[k], pts[k + 1]).DistanceTo(pos) < 9) return i;
            }
            return -1;
        }

        public override void _GuiInput(InputEvent e)
        {
            if (e is InputEventMouseMotion mm && mm.ButtonMask == 0)
            {
                int h = HitAt(mm.Position);
                if (h != _hover) { _hover = h; QueueRedraw(); }
                MouseDefaultCursorShape = h >= 0 ? CursorShape.PointingHand : CursorShape.Arrow;
                TooltipText = h >= 0 ? $"{_owner._game.City(_flows[h].Route.From).Name} → {_owner._game.City(_flows[h].Route.To).Name}: click to change this order" : "";
                if (h >= 0) AcceptEvent();
            }
            else if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } mb && HitAt(mb.Position) is int i && i >= 0)
            {
                var r = _flows[i].Route;
                _owner._openOrder(r.From, r.Id, "send");
                AcceptEvent();
            }
        }
    }
}
