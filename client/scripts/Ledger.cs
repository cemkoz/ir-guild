using IRGuild.Client.Widgets;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using IRGuild.Sim;
using IRGuild.Sim.Commands;

namespace IRGuild.Client;

/// <summary>
/// The Ledger: your house's books as a two-page spread over the map, in the Price-Current style.
/// Left page, the rows of one section (Accounts, Works, Routes, Warehouses); right page, the folio of the
/// selected row. Rebuilt on every refresh while open, so it follows the game when time runs.
/// </summary>
public partial class Main
{
    private string _ledgerSection = "accounts";
    private string? _ledgerRow;
    private bool _ledgerOpen;
    private int _ledgerMonths;

    private static readonly (string id, string label)[] LedgerSections =
        { ("accounts", "Accounts"), ("works", "Works"), ("routes", "Routes"), ("stock", "Warehouses"), ("loans", "Loans"), ("lines", "Canals & Railways") };

    private void ShowLedger(string? section = null, string? row = null)
    {
        if (_game is null) return;
        if (section != null) { _ledgerSection = section; _ledgerRow = row; if (section == "works") _worksOpen = row; }
        CloseOverlay();
        _inMenu = false;
        var g = _game;
        var p = g.Player;
        // Deep links must reveal the chosen row even if its sector was folded.
        if (section == "works" && row != null && g.Snap.Buildings.FirstOrDefault(b =>
                b.Firm == g.Me && "b" + b.Id.ToString(CultureInfo.InvariantCulture) == row) is { } target)
            g.Sectors.Reveal("ledger-works", g.Sectors.Works(target.Type).Sector);
        if (section == "stock" && row != null && p.Inventory.FirstOrDefault(i =>
                "s" + i.City + "/" + i.Good == row) is { } stock)
            g.Sectors.Reveal("ledger-stock", g.Good(stock.Good).Sector);

        var dim = new ColorRect { Color = Whistle.On ? Whistle.Black : new Color("6b4a2e"), MouseFilter = MouseFilterEnum.Stop };
        dim.SetAnchorsPreset(LayoutPreset.FullRect);
        dim.OffsetTop = TopBarHeight;
        var frame = new PanelContainer();
        frame.AddThemeStyleboxOverride("panel", UiTheme.Box(new Color("3b3430"), new Color("2b2420"), 2, 2, 10, 10));
        frame.SetAnchorsPreset(LayoutPreset.FullRect);
        frame.OffsetLeft = 28; frame.OffsetRight = -28; frame.OffsetTop = 22; frame.OffsetBottom = -22;
        dim.AddChild(frame);
        var spread = new HBoxContainer();
        spread.AddThemeConstantOverride("separation", 6);
        frame.AddChild(spread);

        // ── Left page: section rows.
        var left = LedgerPage();
        left.page.SizeFlagsStretchRatio = 1.45f; // Keep the spine fixed when choosing a section.
        spread.AddChild(left.page);
        var head = Ui.Row();
        var titles = Ui.Column(0);
        titles.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        titles.AddChild(EraTitle("Ledger", 34));
        titles.AddChild(Ui.Label($"{p.Name}, {g.Snap.Day} {Ui.MonthName(g.Snap.Month)} {g.Snap.Year}", 15, UiTheme.InkSoft));
        if (g.Net is { } peer)
            head.AddChild(HouseColours.Badge(peer.Seats.First(s => s.Seat == peer.MySeat), 46, true));
        head.AddChild(titles);
        if (GetViewportRect().Size.X >= 1320 && Tex("res://assets/ui/ledger_plate.svg") is { } ledgerArt)
            head.AddChild(new TextureRect { Texture = ledgerArt, CustomMinimumSize = new Vector2(172, 74),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                MouseFilter = MouseFilterEnum.Ignore });
        var back = Ui.Button("← Back", CloseLedger, "Esc");
        back.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        head.AddChild(back);
        left.body.AddChild(head);

        var tabs = new HFlowContainer();
        tabs.AddThemeConstantOverride("h_separation", 6);
        foreach (var (id, label) in LedgerSections)
        {
            var b = Ui.Button(label, () => ShowLedger(id, null));
            if (GetViewportRect().Size.X >= 1540)
            {
                var icon = id switch { "accounts" => "ledger", "works" => "factory", "routes" => "ship",
                    "stock" => "warehouse", "loans" => "bank", _ => "train" };
                b.Icon = Tex($"res://assets/ui/png/icons/24/{icon}.png");
            }
            b.ToggleMode = true;
            b.SetPressedNoSignal(_ledgerSection == id);
            tabs.AddChild(b);
        }
        left.body.AddChild(tabs);

        var list = Ui.Column(2);
        var right = LedgerPage();
        Control folio = _ledgerSection switch
        {
            "works" => LedgerWorks(list),
            "routes" => LedgerRoutes(list),
            "stock" => LedgerStock(list),
            "loans" => LedgerLoans(list),
            "lines" => LedgerLines(list),
            _ => LedgerAccounts(list),
        };
        var rows = Ui.Scroll(list);
        rows.VerticalScrollMode = ScrollContainer.ScrollMode.Reserve;
        left.body.AddChild(rows);
        spread.AddChild(right.page);
        var details = Ui.Scroll(folio);
        details.VerticalScrollMode = ScrollContainer.ScrollMode.Reserve;
        right.body.AddChild(details);

        AddChild(dim);
        _overlay = dim;
        _ledgerOpen = true;
        _ledgerMonths = g.MyMonths.Count;
    }

    private void CloseLedger() => CloseOverlay();

    /// <summary>One clickable row of the left page: icon, name and descriptor, then right-aligned figures.</summary>
    private Control LedgerRow(string id, Texture2D? icon, string name, string descriptor, IEnumerable<(string text, Color? color)> figures, float[] widths, string? link = null)
    {
        bool selected = _ledgerRow == id;
        var row = Ui.Row();
        row.AddThemeConstantOverride("separation", 12);
        row.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        if (icon != null)
            row.AddChild(new TextureRect { Texture = icon, CustomMinimumSize = new Vector2(32, 32), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, SizeFlagsVertical = SizeFlags.ShrinkCenter });
        var nm = Ui.Column(0);
        nm.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var nameL = Ui.Label(name, 17, link != null ? Rich.Ink(Rich.KindOf(link)) : UiTheme.Ink, true);
        if (link != null) { nameL.TooltipText = "~" + link; nameL.MouseFilter = MouseFilterEnum.Pass; }   // hover card (RichText/)
        nm.AddChild(nameL);
        if (descriptor != "") nm.AddChild(Rich.Label(Rich.Auto(descriptor), 14, UiTheme.InkSoft));
        row.AddChild(nm);
        int i = 0;
        foreach (var (text, color) in figures)
        {
            var l = Ui.Label(text, 16, color ?? UiTheme.Ink);
            l.HorizontalAlignment = HorizontalAlignment.Right;
            l.CustomMinimumSize = new Vector2(widths[Math.Min(i++, widths.Length - 1)], 0);
            l.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            row.AddChild(l);
        }
        return Cell(row, selected ? new Color("fbf6e8") : new Color("f3ead5"), () => { _ledgerRow = id; ShowLedger(); }, 0);
    }

    private static Control LedgerColumnHeads(string first, float[] widths, params string[] heads)
    {
        var row = Ui.Row();
        row.AddThemeConstantOverride("separation", 12);
        var f = Ui.Label(first, 12, UiTheme.InkSoft);
        f.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var pad = new MarginContainer();
        pad.AddThemeConstantOverride("margin_left", 6);
        pad.AddThemeConstantOverride("margin_right", 6);
        row.AddChild(f);
        for (int i = 0; i < heads.Length; i++)
        {
            var l = Ui.Label(heads[i], 12, UiTheme.InkSoft);
            l.HorizontalAlignment = HorizontalAlignment.Right;
            l.CustomMinimumSize = new Vector2(widths[Math.Min(i, widths.Length - 1)], 0);
            row.AddChild(l);
        }
        pad.AddChild(row);
        return pad;
    }

    // ───────────── Accounts: one row per account line, the last four months side by side.

    private const string StorageHint = "Upkeep of warehouses away from your works, and storage on goods held over your capacity. Sell, ship or enlarge to cut it.";
    private const string QuotedHint = "Each works’ output at the town price when made, less inputs, wages and running costs.";

    private sealed record AccountLine(string Id, string Name, string Explain, Func<FirmSnapshot, long> Value, bool Cost)
    {
        public long Amount(FirmSnapshot f) => Cost ? -Value(f) : Value(f);
    }

    // The opening balance has no corresponding month of activity.
    private static IEnumerable<(int Year, int Month, FirmSnapshot Accounts)> ClosedMonths(GameSession g)
        => g.MyMonths.Where(m => m.Year != g.Data.Economy.StartYear || m.Month != 0);

    private static readonly AccountLine[] AccountLines =
    {
        new("sales", "Sales", "What your works and routes sold at market, after market fees.", f => f.Sales, false),
        new("purchases", "Purchases", "Inputs and goods bought at market, including what routes buy at their origin.", f => f.Purchases, true),
        new("wages", "Wages", "Hands at your works, plus the salaries of hired managers.", f => f.Wages, true),
        new("running", "Running costs", "Fuel, repairs and the other costs of keeping works going.", f => f.ProductionCosts, true),
        new("carriage", "Carriage", "Freight on your routes and the upkeep of agencies.", f => f.Carriage, true),
        new("storage", "Warehousing", StorageHint, f => f.Storage, true),
        new("interest", "Finance costs", "Interest, bill discounts, arrangement fees, commissions and partners' shares of profit.", f => f.Interest, true),
        new("insurance", "Insurance", "Marine premiums, less claims paid out on lost cargoes.", f => f.Insurance, true),
        new("profit", "Operating profit", "Sales less the costs above. Building is capital spending and sits below this line.", f => f.LastMonthProfit, false),
        new("family", "Family", "Marriage portions received, less schooling, gifts, daughters’ portions and widows’ jointures.", f => f.Family, true),
        new("rent", "Land rent", "Rent received on family estates this month.", f => f.Rent, false),
        new("building", "Building", "New works, expansions and plots: capital, not a running cost.", f => f.Investment, true),
        new("networth", "Net worth", "Cash, stock, works, shares and land, less debts.", f => f.NetWorth, false),
    };

    private Control LedgerAccounts(VBoxContainer list)
    {
        var g = _game!;
        var months = ClosedMonths(g).TakeLast(4).ToList();
        var widths = new float[] { 96 };
        // Each snapshot holds the month before its date: label columns by the month just closed.
        static string Closed(int year, int month) => Ui.MonthName((month + 11) % 12)[..3] + " " + (month == 0 ? year - 1 : year).ToString(CultureInfo.InvariantCulture)[2..];
        list.AddChild(LedgerColumnHeads("ACCOUNT", widths, months.Select(m => Closed(m.Year, m.Month).ToUpperInvariant()).ToArray()));
        foreach (var line in AccountLines)
        {
            if (line.Id is "insurance" or "interest" && !ClosedMonths(g).Any(m => line.Amount(m.Accounts) != 0)) continue;
            if (line.Id == "family" && !ClosedMonths(g).Any(m => m.Accounts.Family != 0 || m.Accounts.Rent != 0)) continue;
            if (line.Id == "profit") list.AddChild(Ui.Rule());
            list.AddChild(LedgerRow(line.Id, null, line.Name, "",
                months.Select(m => AccountAmount(line, line.Amount(m.Accounts))), widths));
        }
        if (g.Player.CreditLimit > 0 || g.Player.Cash < 0) list.AddChild(LedgerRow("credit", null, "Credit lines", "Trade credit and overdrafts: details under Loans",
            new (string, Color?)[] { (g.Player.Cash < 0 ? "−" + Ui.Money(-g.Player.Cash) : "undrawn", g.Player.Cash < 0 ? UiTheme.Bad : null) }, new float[] { 140 }));

        if (_ledgerRow == "credit") { _ledgerSection = "loans"; _ledgerRow = "tc"; return LedgerLoans(new VBoxContainer()); }
        var sel = AccountLines.FirstOrDefault(l => l.Id == _ledgerRow) ?? AccountLines.First(l => l.Id == "networth");
        if (_ledgerRow == null) _ledgerRow = sel.Id;
        return AccountFolio(sel);
    }

    private static (string, Color?) AccountAmount(AccountLine line, long v)
    {
        if (line.Cost) return (v == 0 ? "–" : (v < 0 ? "−" : "+") + Ui.Money(Math.Abs(v)), v < 0 ? UiTheme.Bad : v > 0 ? UiTheme.Good : UiTheme.InkSoft);
        if (line.Id == "rent" && v == 0) return ("–", UiTheme.InkSoft);
        if (line.Id is "profit" or "rent") return ((v >= 0 ? "+" : "−") + Ui.Money(Math.Abs(v)), Ui.ProfitColor(v));
        return (Ui.Money(v), null);
    }

    // The same simulation valuation feeds the treasury breakdown and the books.
    private static (string Name, long Value, string Icon, string Tip)[] WealthSources(GameSession g)
    {
        var p = g.Player;
        if (p.NetWorthParts is not { } parts) return Array.Empty<(string, long, string, string)>();
        return new[]
        {
            (p.Cash < 0 ? "Credit drawn" : "Cash in hand", p.Cash, "money", "Cash balance, including any overdraft."),
            ("Stock", parts.Stock, "warehouse", "Sale value of goods in store and on offer."),
            ("Works", parts.Plant, "factory", "Written-down value of your works."),
            ("Shares", parts.Shares, "ledger", "Shares in canals and railways."),
            ("Land", parts.Land, "map", "The family’s landed estate."),
            ("Less debts", -parts.Debts, "bank", "Outstanding debts deducted from net worth.")
        };
    }

    private Control NetWorthFolio(GameSession g)
    {
        var col = Ui.Column(12);
        col.AddChild(Ui.Caps($"{g.Snap.Day} {Ui.MonthName(g.Snap.Month)} {g.Snap.Year}"));
        var total = Ui.Label(Ui.Money(g.Player.NetWorth), 27, Palette.Prussian);
        total.AddThemeFontOverride("font", Kit.Bold);
        col.AddChild(Ui.Row(Ui.Label("Net worth", 26, null, true), total));

        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", Folio.RowBox(false));
        var sources = Ui.Column(7);
        panel.AddChild(sources);
        col.AddChild(panel);
        foreach (var part in WealthSources(g))
        {
            if (sources.GetChildCount() > 0) sources.AddChild(Ui.Rule());
            var art = new TextureRect { Texture = Kit.Icon(part.Icon), MouseFilter = MouseFilterEnum.Ignore,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, CustomMinimumSize = new Vector2(36, 32) };
            var row = Ui.Row(art, Ui.Label(part.Name, 16, null, true), Ui.Label(Ui.Money(part.Value), 17));
            row.TooltipText = part.Tip;
            sources.AddChild(row);
        }

        var months = g.MyMonths.TakeLast(120).ToArray();
        if (months.Length < 2) return col;
        var values = months.Select(m => m.Accounts.NetWorth).ToArray();
        var heading = Ui.Row(Ui.Caps("Monthly balances"), new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        if (months.Length > 12)
        {
            long delta = values[^1] - values[^13];
            heading.AddChild(Ui.Label($"Year   {(delta > 0 ? "+" : "")}{Ui.Money(delta)}", 14, Ui.ProfitColor(delta)));
        }
        col.AddChild(heading);

        var chart = new PriceChart
        {
            CustomMinimumSize = new Vector2(0, 180), SizeFlagsHorizontal = SizeFlags.ExpandFill,
            Title = "Net worth", FromZero = false, LastMonthIndex = months[^1].Year * 12 + months[^1].Month
        };
        chart.Series.Add(("Net worth", HouseColours.For(g, g.Me) ?? Palette.Prussian, values));
        col.AddChild(chart);
        return col;
    }

    private Control AccountFolio(AccountLine line)
    {
        var g = _game!;
        if (line.Id == "networth") return NetWorthFolio(g);
        var col = Ui.Column(14);
        col.SizeFlagsVertical = SizeFlags.ExpandFill;
        col.AddChild(Ui.Label("ACCOUNT", 12, UiTheme.InkSoft));
        col.AddChild(Ui.Label(line.Name, 32, UiTheme.Ink));
        col.AddChild(Ui.Label(line.Explain, 15, UiTheme.InkSoft, true));
        var months = ClosedMonths(g).TakeLast(120).ToArray();
        if (months.Length == 0)
        {
            col.AddChild(Ui.Label("The first month has yet to close.", 15, UiTheme.InkSoft));
            return col;
        }
        var vals = months.Select(m => line.Amount(m.Accounts)).ToArray();
        int count = Math.Min(12, vals.Length);
        var figs = Ui.Row();
        figs.AddThemeConstantOverride("separation", 36);
        void Figure(string label, long amount)
        {
            var (text, color) = AccountAmount(line, amount);
            figs.AddChild(LedgerFig(label, amount == 0 ? "£0" : text, color ?? UiTheme.Ink));
        }
        Figure("LAST MONTH", vals[^1]);
        if (count > 1) Figure($"LAST {count} MONTHS", vals.TakeLast(count).Sum());
        col.AddChild(figs);

        var chart = new PriceChart
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkBegin,
            CustomMinimumSize = new Vector2(0, 236), Title = line.Id == "profit" ? "Monthly profit" : "Monthly cash flow",
            LastMonthIndex = months[^1].Year * 12 + months[^1].Month - 1, MonthlyBars = true
        };
        chart.Series.Add((line.Name, Palette.Prussian, vals));
        if (line.Id == "profit")
            chart.Series.Add(("Sales", UiTheme.Gold, months.Select(m => m.Accounts.Sales).ToArray()));
        col.AddChild(chart);
        return col;
    }

    // ───────────── Works.

    // ───────────── Routes.

    private Control LedgerRoutes(VBoxContainer list)
    {
        var g = _game!;
        var routes = g.Snap.Routes.Where(r => r.Firm == g.Me).OrderBy(r => r.Id).ToList();
        var widths = new float[] { 110, 110 };
        var top = Ui.Row(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill },
            Ui.Button("Logistics map", OpenLogisticsMap, "Every standing order as a flow on the map, and what needs you"),
            Ui.Button("＋ New trade route…", () => { CloseLedger(); OpenRoutePlanner(null, null, null, () => ShowLedger("routes")); }, "Ship goods every month between your warehouses"));
        list.AddChild(top);
        list.AddChild(LedgerColumnHeads("ROUTE", widths, "PLANNED / MO", "SHIPPED"));
        if (routes.Count == 0) { list.AddChild(Ui.Label("None. Routes move goods every month between your warehouses; they can buy at the start and sell on arrival.", 14, UiTheme.InkSoft, true)); return EmptyFolio("No routes", "A route ships a good every month along the cheapest roads, canals and coasts."); }
        foreach (var r in routes)
        {
            var good = g.Good(r.Good);
            list.AddChild(LedgerRow("r" + r.Id.ToString(CultureInfo.InvariantCulture), GoodIcon(r.Good),
                $"{g.City(r.From).Name} → {g.City(r.To).Name}",
                good.Name + (r.ClosedBecause != null ? " · suspended" : r.ShippedLastMonth == 0 ? " · idle" : ""),
                new (string, Color?)[] { ($"{Ui.Qty(r.QuantityPerMonth)} {good.Unit}", null), (Ui.Qty(r.ShippedLastMonth), r.ShippedLastMonth == 0 ? UiTheme.Bad : null) },
                widths));
        }
        var sel = routes.FirstOrDefault(r => "r" + r.Id.ToString(CultureInfo.InvariantCulture) == _ledgerRow) ?? routes[0];
        _ledgerRow = "r" + sel.Id.ToString(CultureInfo.InvariantCulture);
        var sg = g.Good(sel.Good);
        var col = Ui.Column(14);
        col.AddChild(Ui.Label("ROUTE", 12, UiTheme.InkSoft));
        col.AddChild(Ui.Row(GoodIconRect(sel.Good, 40), Ui.Label($"{sg.Name}: {g.City(sel.From).Name} → {g.City(sel.To).Name}", 26, UiTheme.Ink, true)));
        if (sel.ClosedBecause != null) col.AddChild(Ui.Label("Suspended: " + sel.ClosedBecause, 15, UiTheme.Bad, true));
        var figs = Ui.Row();
        figs.AddThemeConstantOverride("separation", 36);
        figs.AddChild(LedgerFig("PLANNED / MONTH", $"{Ui.Qty(sel.QuantityPerMonth)}", UiTheme.Ink));
        figs.AddChild(LedgerFig("SHIPPED", Ui.Qty(sel.ShippedLastMonth), sel.ShippedLastMonth == 0 ? UiTheme.Bad : UiTheme.Ink));
        figs.AddChild(LedgerFig("CARRIAGE / " + sg.Unit.ToUpperInvariant(), sel.CarriagePerUnitFarthings > 0 ? Ui.Money(sel.CarriagePerUnitFarthings) : "under £0.001", UiTheme.Ink));
        figs.AddChild(LedgerFig("ON THE WAY", Ui.Days(sel.LagDays), UiTheme.Ink));
        col.AddChild(figs);
        var from = g.Market(sel.From, sel.Good);
        var to = g.Market(sel.To, sel.Good);
        if (from.Status == GoodStatus.Active && to.Status == GoodStatus.Active)
        {
            long margin = to.PriceFarthings - from.PriceFarthings - sel.CarriagePerUnitFarthings;
            col.AddChild(Ui.Label($"At today's prices: buy {Ui.UnitPrice(from.PriceFarthings, sg)} in {g.City(sel.From).Name}, sell {Ui.UnitPrice(to.PriceFarthings, sg)} in {g.City(sel.To).Name}, "
                + $"carriage {Ui.UnitPrice(sel.CarriagePerUnitFarthings, sg)}: {(margin >= 0 ? "a margin of " : "a loss of ")}{Ui.UnitPrice(Math.Abs(margin), sg)}.", 15, margin >= 0 ? UiTheme.Ink : UiTheme.Bad, true));
        }
        string flags = (sel.BuyAtOrigin ? "Buys at the origin. " : "Ships from your warehouse. ") + (sel.SellAtDestination ? "Sells on arrival. " : "Stores on arrival. ")
            + (sel.LossPermille > 0 ? $"About {sel.LossPermille / 10.0:0.#}% of cargoes are lost at sea. " : "") + (sel.Insured ? "Insured." : "");
        col.AddChild(Ui.Label(flags, 14, UiTheme.InkSoft, true));
        col.AddChild(Ui.Label("Path: " + string.Join(" → ", sel.Path.Select(c => g.City(c).Name)), 14, UiTheme.InkSoft, true));
        long id = sel.Id;
        col.AddChild(Ui.Row(
            Ui.Button("Cancel this route", () => { g.Do(new DeleteRouteCommand(g.Tick, g.Me, id)); _ledgerRow = null; }, "Stops new shipments; cargo already afloat still arrives"),
            Ui.Button("Price-Current for " + sg.Name.ToLowerInvariant(), () => { ShowPriceBook(sel.Good); })));
        return col;
    }

    // ───────────── Warehouses.

    private Control LedgerStock(VBoxContainer list)
    {
        var g = _game!;
        var inv = g.Player.Inventory.Where(i => i.Quantity > 0).OrderBy(i => i.City, StringComparer.Ordinal).ThenBy(i => i.Good, StringComparer.Ordinal).ToList();
        var widths = new float[] { 110, 110 };
        list.AddChild(LedgerColumnHeads("STOCK", widths, "QUANTITY", "WORTH HERE"));
        if (inv.Count == 0) { list.AddChild(Ui.Label("Your warehouses are empty.", 14, UiTheme.InkSoft, true)); return EmptyFolio("Nothing in store", "Goods your works make, and goods your routes carry, wait here until sold or shipped."); }
        long total = 0;
        foreach (var (rows, s) in g.Sectors.Goods(list, "ledger-stock", inv, s => g.Good(s.Good)))
        {
            var good = g.Good(s.Good);
            var m = g.Market(s.City, s.Good);
            long worth = m.Status == GoodStatus.Active ? m.PriceFarthings * s.Quantity : 0;
            total += worth;
            rows.AddChild(LedgerRow("s" + s.City + "/" + s.Good, GoodIcon(s.Good), good.Name, g.City(s.City).Name,
                new (string, Color?)[] { ($"{Ui.Qty(s.Quantity)} {good.Unit}", null), (m.Status == GoodStatus.Active ? Ui.Money(worth) : "no trade here", m.Status == GoodStatus.Active ? null : UiTheme.InkSoft) }, widths));
        }
        var tot = Ui.Row(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill }, Ui.Label("At local prices, in all: " + Ui.Money(total), 15, UiTheme.Ink));
        list.AddChild(tot);

        var sel = inv.FirstOrDefault(s => "s" + s.City + "/" + s.Good == _ledgerRow) ?? inv[0];
        _ledgerRow = "s" + sel.City + "/" + sel.Good;
        var sg = g.Good(sel.Good);
        var here = g.Market(sel.City, sel.Good);
        var col = Ui.Column(14);
        col.AddChild(Ui.Label("IN STORE", 12, UiTheme.InkSoft));
        col.AddChild(Ui.Row(GoodIconRect(sel.Good, 40), Ui.Label($"{sg.Name} at {g.City(sel.City).Name}", 28, UiTheme.Ink, true)));
        var figs = Ui.Row();
        figs.AddThemeConstantOverride("separation", 36);
        figs.AddChild(LedgerFig("QUANTITY", $"{Ui.Qty(sel.Quantity)} {sg.Unit}", UiTheme.Ink));
        figs.AddChild(LedgerFig("PRICE HERE", here.Status == GoodStatus.Active ? Ui.UnitPrice(here.PriceFarthings, sg) : "No trade here", here.Status == GoodStatus.Active ? UiTheme.Ink : UiTheme.InkSoft));
        // Best home market for it, before carriage.
        var best = g.Snap.Cities.Where(c => !g.City(c.Id).Abroad).Select(c => (c, m: g.Market(c.Id, sel.Good))).Where(x => x.m.Status == GoodStatus.Active)
            .OrderByDescending(x => x.m.PriceFarthings).FirstOrDefault();
        if (best.c != null) figs.AddChild(LedgerFig("DEAREST: " + Short(best.c.Name).ToUpperInvariant(), Ui.UnitPrice(best.m.PriceFarthings, sg), UiTheme.Ink));
        col.AddChild(figs);
        string city = sel.City, gid = sel.Good;
        long q = sel.Quantity;
        var acts = Ui.Row();
        if (here.Status == GoodStatus.Active)
        {
            long quote = g.Sim.QuoteSellNow(city, gid, q);
            acts.AddChild(Ui.Button("Sell all here for " + Ui.Money(quote), () => g.Do(new SellCommand(g.Tick, g.Me, city, gid, q)), "Sold at once to the dealers, who take a discount; the quote allows for that and for the price falling as you sell"));
        }
        else col.AddChild(Ui.Label("There is no market for it here: ship it to a town that buys it.", 15, UiTheme.InkSoft, true));
        acts.AddChild(Ui.Button("Plan a shipment", () => { CloseLedger(); OpenRoutePlanner(city, null, gid, () => ShowLedger("stock", _ledgerRow)); }, "Open the route planner with this good"));
        acts.AddChild(Ui.Button("Price-Current", () => { ShowPriceBook(gid); }));
        acts.AddChild(Ui.Button($"{g.City(city).Name} warehouse ›", () => OpenWarehouse(city), "Its stock, your works' flows and the standing orders that run on it"));
        acts.AddChild(Ui.Button("Selling desk", () => OpenSellingDesk(gid), "What you have on offer, town by town"));
        acts.AddChild(Ui.Button("Logistics map", OpenLogisticsMap, "Every standing order as a flow on the map, and what needs you"));
        col.AddChild(acts);
        return col;
    }

    // ───────────── Helpers.

    /// <summary>"Made 6,400 of 7,000 yard cotton cloth": a works' last month in its main output, not in recipe batches (or "new this month").</summary>
    internal static string OutputText(IRGuild.Sim.Data.GameData d, BuildingSnapshot b)
    {
        var bt = d.BuildingTypes[d.BuildingTypeIndex(b.Type)];
        var r = d.Recipes[bt.Recipe];
        // Built this month: no month has closed yet, so "made 0 last month" would read as a fault.
        if (_statusGame is { } g && b.BuiltTick > 0 && IRGuild.Sim.GameClock.MonthIndex(b.BuiltTick) == IRGuild.Sim.GameClock.MonthIndex(g.Tick))
            return "New this month: first output counted at month end";
        if (r.Outputs.Length == 0) return $"Ran at {(b.CapacityPerMonth > 0 ? 100 * b.BatchesLastMonth / b.CapacityPerMonth : 0)}% of capacity last month";
        var o = r.Outputs[0];
        var good = d.Goods[o.Good];
        return $"Made {Ui.Qty(b.BatchesLastMonth * o.Quantity)} of {Ui.Qty(b.CapacityPerMonth * o.Quantity)} {good.Unit} {good.Name.ToLowerInvariant()} last month";
    }

    private static Control EmptyFolio(string title, string text)
    {
        var col = Ui.Column(14);
        col.AddChild(Ui.Label(title, 28, UiTheme.InkSoft));
        col.AddChild(Ui.Label(text, 15, UiTheme.InkSoft, true));
        return col;
    }

    private static Control LedgerFig(string label, string value, Color color)
    {
        var c = Ui.Column(0);
        c.AddChild(Ui.Label(label, 12, UiTheme.InkSoft));
        c.AddChild(Ui.Label(value, 26, color));
        return c;
    }

    private (PanelContainer page, VBoxContainer body) LedgerPage()
    {
        var p = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        p.AddThemeStyleboxOverride("panel", UiTheme.Box(UiTheme.Parchment, UiTheme.Rule, 1, 0, 34, 26));
        if (CurrentEra > 1) p.AddThemeStyleboxOverride("panel", EraBox(EraKit.Get(CurrentEra), 34, 26));
        var b = Ui.Column(14);
        p.AddChild(b);
        if (CurrentEra > 1) p.AddChild(EraPageCorners());
        return (p, b);
    }
}
