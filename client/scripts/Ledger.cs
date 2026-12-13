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
        { ("accounts", "Accounts"), ("works", "Works"), ("routes", "Routes"), ("stock", "Warehouses") };

    private void ShowLedger(string? section = null, string? row = null)
    {
        if (_game is null) return;
        if (section != null) { _ledgerSection = section; _ledgerRow = row; }
        CloseOverlay();
        _inMenu = false;
        var g = _game;
        var p = g.Player;

        var dim = new ColorRect { Color = new Color("6b4a2e"), MouseFilter = MouseFilterEnum.Stop };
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
        left.page.SizeFlagsStretchRatio = 1.25f;
        spread.AddChild(left.page);
        var head = Ui.Row();
        var titles = Ui.Column(0);
        titles.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        titles.AddChild(Ui.Label("Ledger", 34, UiTheme.Ink));
        titles.AddChild(Ui.Label($"{p.Name}, {g.Snap.Day} {Ui.MonthName(g.Snap.Month)} {g.Snap.Year}", 15, UiTheme.InkSoft));
        head.AddChild(titles);
        var back = Ui.Button("← Back to map", CloseLedger, "Esc");
        back.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        head.AddChild(back);
        left.body.AddChild(head);

        var tabs = Ui.Row();
        foreach (var (id, label) in LedgerSections)
        {
            var b = Ui.Button(label, () => ShowLedger(id, null));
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
            _ => LedgerAccounts(list),
        };
        left.body.AddChild(Ui.Scroll(list));
        spread.AddChild(right.page);
        right.body.AddChild(folio);

        AddChild(dim);
        _overlay = dim;
        _ledgerOpen = true;
        _ledgerMonths = g.MyMonths.Count;
    }

    private void CloseLedger() => CloseOverlay();

    /// <summary>One clickable row of the left page: icon, name and descriptor, then right-aligned figures.</summary>
    private Control LedgerRow(string id, Texture2D? icon, string name, string descriptor, IEnumerable<(string text, Color? color)> figures, float[] widths)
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
        nm.AddChild(Ui.Label(name, 16, UiTheme.Ink, true));
        if (descriptor != "") nm.AddChild(Ui.Label(descriptor, 12, UiTheme.InkSoft, true));
        row.AddChild(nm);
        int i = 0;
        foreach (var (text, color) in figures)
        {
            var l = Ui.Label(text, 15, color ?? UiTheme.Ink);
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

    private sealed record AccountLine(string Id, string Name, string Explain, Func<FirmSnapshot, long> Value, bool Cost);

    private static readonly AccountLine[] AccountLines =
    {
        new("sales", "Sales", "What your works and routes sold at market, after market fees.", f => f.Sales, false),
        new("purchases", "Purchases", "Inputs and goods bought at market, including what routes buy at their origin.", f => f.Purchases, true),
        new("wages", "Wages", "Hands at your works, plus the salaries of hired managers.", f => f.Wages, true),
        new("running", "Running costs", "Fuel, repairs and the other costs of keeping works going.", f => f.ProductionCosts, true),
        new("carriage", "Carriage", "Freight paid on your routes, by road, canal, coast or sea.", f => f.Carriage, true),
        new("interest", "Interest", "Interest on money owed to your bankers.", f => f.Interest, true),
        new("insurance", "Insurance", "Marine premiums, less claims paid out on lost cargoes.", f => f.Insurance, true),
        new("profit", "Operating profit", "Sales less the costs above. Building is capital spending and sits below this line.", f => f.LastMonthProfit, false),
        new("building", "Building", "New works, expansions and plots: capital, not a running cost.", f => f.Investment, true),
        new("networth", "Net worth", "Cash, stock at market prices and works at their written-down value, less debt.", f => f.NetWorth, false),
    };

    private Control LedgerAccounts(VBoxContainer list)
    {
        var g = _game!;
        var months = g.MyMonths.Skip(Math.Max(0, g.MyMonths.Count - 4)).ToList();
        var widths = new float[] { 96 };
        // Each snapshot holds the month before its date: label columns by the month just closed.
        static string Closed(int year, int month) => Ui.MonthName((month + 11) % 12)[..3] + " " + (month == 0 ? year - 1 : year).ToString(CultureInfo.InvariantCulture)[2..];
        list.AddChild(LedgerColumnHeads("ACCOUNT", widths, months.Select(m => Closed(m.Year, m.Month).ToUpperInvariant()).ToArray()));
        foreach (var line in AccountLines)
        {
            if (line.Id == "insurance" && months.All(m => m.Accounts.Insurance == 0)) continue;
            if (line.Id == "interest" && months.All(m => m.Accounts.Interest == 0)) continue;
            if (line.Id == "profit") list.AddChild(Ui.Rule());
            list.AddChild(LedgerRow(line.Id, null, line.Name, "",
                months.Select(m => AccountCell(line, m.Accounts)), widths));
        }
        if (g.Player.CreditLimit > 0 || g.Player.Cash < 0) list.AddChild(LedgerRow("credit", null, "Bankers' credit", "Overdraft against works and stock",
            new (string, Color?)[] { (g.Player.Cash < 0 ? "−" + Ui.Money(-g.Player.Cash) : "undrawn", g.Player.Cash < 0 ? UiTheme.Bad : null) }, new float[] { 140 }));

        if (_ledgerRow == "credit") return CreditFolio();
        var sel = AccountLines.FirstOrDefault(l => l.Id == _ledgerRow) ?? AccountLines.First(l => l.Id == "networth");
        if (_ledgerRow == null) _ledgerRow = sel.Id;
        return AccountFolio(sel);
    }

    private static (string, Color?) AccountCell(AccountLine line, FirmSnapshot f)
    {
        long v = line.Value(f);
        if (line.Cost) return (v == 0 ? "–" : (v > 0 ? "−" : "+") + Ui.Money(Math.Abs(v)), v > 0 ? UiTheme.Bad : v < 0 ? UiTheme.Good : UiTheme.InkSoft);
        if (line.Id == "profit") return ((v >= 0 ? "+" : "−") + Ui.Money(Math.Abs(v)), Ui.ProfitColor(v));
        return (Ui.Money(v), null);
    }

    private Control AccountFolio(AccountLine line)
    {
        var g = _game!;
        var col = Ui.Column(14);
        col.SizeFlagsVertical = SizeFlags.ExpandFill;
        col.AddChild(Ui.Label("ACCOUNT", 12, UiTheme.InkSoft));
        col.AddChild(Ui.Label(line.Name, 32, UiTheme.Ink));
        col.AddChild(Ui.Label(line.Explain, 15, UiTheme.InkSoft, true));
        var vals = g.MyMonths.Select(m => line.Value(m.Accounts)).ToList();
        var last12 = vals.Skip(Math.Max(0, vals.Count - 12)).ToList();
        var figs = Ui.Row();
        figs.AddThemeConstantOverride("separation", 36);
        figs.AddChild(LedgerFig("LAST MONTH", vals.Count > 0 ? Ui.Money(vals[^1]) : "–", UiTheme.Ink));
        if (line.Id != "networth")
        {
            long year = last12.Sum();
            figs.AddChild(LedgerFig(last12.Count >= 12 ? "LAST 12 MONTHS" : $"LAST {last12.Count} MONTHS", Ui.Money(year),
                line.Id == "profit" ? Ui.ProfitColor(year) : UiTheme.Ink));
        }
        else if (vals.Count > 12)
        {
            long then = vals[^13], now = vals[^1];
            double gr = then != 0 ? (now - then) * 100.0 / Math.Abs(then) : 0;
            figs.AddChild(LedgerFig("OVER THE YEAR", gr.ToString("+0;-0;0", CultureInfo.InvariantCulture) + "%", gr >= 0 ? UiTheme.Good : UiTheme.Bad));
        }
        col.AddChild(figs);
        var chart = new PriceChart { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 280),
            Title = line.Name + ", month by month", Format = Ui.Money, Window = 120, FromZero = vals.Count == 0 || vals.Min() >= 0 };
        chart.Series.Add((line.Name, UiTheme.CityPalette[0], vals));
        if (line.Id == "profit")
            chart.Series.Add(("Sales", UiTheme.CityPalette[2], g.MyMonths.Select(m => m.Accounts.Sales).ToList()));
        col.AddChild(chart);
        return col;
    }

    private Control CreditFolio()
    {
        var p = _game!.Player;
        long drawn = Math.Max(0, -p.Cash);
        var col = Ui.Column(14);
        col.AddChild(Ui.Label("ACCOUNT", 12, UiTheme.InkSoft));
        col.AddChild(Ui.Label("Bankers' credit", 32, UiTheme.Ink));
        var figs = Ui.Row();
        figs.AddThemeConstantOverride("separation", 36);
        figs.AddChild(LedgerFig("LINE", Ui.Money(p.CreditLimit), UiTheme.Ink));
        figs.AddChild(LedgerFig("DRAWN", Ui.Money(drawn), drawn > 0 ? UiTheme.Bad : UiTheme.Ink));
        figs.AddChild(LedgerFig("LEFT", Ui.Money(Math.Max(0, p.CreditLimit - drawn)), UiTheme.Ink));
        col.AddChild(figs);
        col.AddChild(Ui.Label("Your bankers let you overdraw against half the value of your works and stock, at 5% a year, the legal ceiling under the Usury Laws. "
            + "Going beyond the line for six months means bankruptcy." + (p.MonthsInDebt > 0 ? $" You have been over the line for {p.MonthsInDebt} month(s)." : ""), 15, UiTheme.InkSoft, true));
        col.AddChild(Ui.Label("Coming: loans become separate contracts with local banks (bills, overdrafts, mortgages, partners), each with its own fee, limit and renewal risk.", 13, UiTheme.InkSoft, true));
        return col;
    }

    // ───────────── Works.

    private Control LedgerWorks(VBoxContainer list)
    {
        var g = _game!;
        var mine = g.Snap.Buildings.Where(b => b.Firm == g.Me).OrderBy(b => b.City, StringComparer.Ordinal).ThenBy(b => b.Id).ToList();
        var widths = new float[] { 110, 80 };
        list.AddChild(LedgerColumnHeads("WORKS", widths, "PROFIT / MO", "RUNNING"));
        if (mine.Count == 0) { list.AddChild(Ui.Label("None yet. Open a town on the map and build on a plot.", 14, UiTheme.InkSoft, true)); return EmptyFolio("No works", "Your mills, pits, forges and farms will be listed here."); }
        foreach (var b in mine)
        {
            int util = b.CapacityPerMonth > 0 ? (int)(100 * b.BatchesLastMonth / b.CapacityPerMonth) : 0;
            list.AddChild(LedgerRow("b" + b.Id.ToString(CultureInfo.InvariantCulture), CityView.Icon(b.Type),
                BuildingName(b.Type) + (b.Level > 1 ? $" (size {b.Level})" : ""),
                g.City(b.City).Name + (b.Status == "Working" ? "" : " · " + StatusText(b.Status)),
                new (string, Color?)[] { ((b.ProfitLastMonth >= 0 ? "+" : "−") + Ui.Money(Math.Abs(b.ProfitLastMonth)), Ui.ProfitColor(b.ProfitLastMonth)), ($"{util}%", util < 50 ? UiTheme.Bad : null) },
                widths));
        }
        var sel = mine.FirstOrDefault(b => "b" + b.Id.ToString(CultureInfo.InvariantCulture) == _ledgerRow) ?? mine[0];
        _ledgerRow = "b" + sel.Id.ToString(CultureInfo.InvariantCulture);
        var col = Ui.Column(14);
        col.AddChild(Ui.Label("WORKS", 12, UiTheme.InkSoft));
        var icon = CityView.Icon(sel.Type);
        col.AddChild(Ui.Row(
            new TextureRect { Texture = icon, CustomMinimumSize = new Vector2(44, 44), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered },
            Ui.Label($"{BuildingName(sel.Type)}, {g.City(sel.City).Name}", 28, UiTheme.Ink)));
        int u = sel.CapacityPerMonth > 0 ? (int)(100 * sel.BatchesLastMonth / sel.CapacityPerMonth) : 0;
        var figs = Ui.Row();
        figs.AddThemeConstantOverride("separation", 36);
        figs.AddChild(LedgerFig("PROFIT / MONTH", (sel.ProfitLastMonth >= 0 ? "+" : "−") + Ui.Money(Math.Abs(sel.ProfitLastMonth)), Ui.ProfitColor(sel.ProfitLastMonth)));
        figs.AddChild(LedgerFig("RUNNING", $"{u}%", u < 50 ? UiTheme.Bad : UiTheme.Ink));
        figs.AddChild(LedgerFig("SIZE", sel.Level.ToString(CultureInfo.InvariantCulture), UiTheme.Ink));
        col.AddChild(figs);
        col.AddChild(BuildingCard(sel));
        var bt = g.Data.BuildingTypes.FirstOrDefault(x => x.Id == sel.Type);
        var acts = Ui.Row(Ui.Button("Show on the town plan", () => { CloseLedger(); SelectCity(sel.City); EnterCity(sel.City); }, "Opens the town and its plots"));
        if (bt != null) acts.AddChild(CompendiumLink("arts:" + bt.Id, "In the Compendium"));
        col.AddChild(acts);
        return col;
    }

    // ───────────── Routes.

    private Control LedgerRoutes(VBoxContainer list)
    {
        var g = _game!;
        var routes = g.Snap.Routes.Where(r => r.Firm == g.Me).OrderBy(r => r.Id).ToList();
        var widths = new float[] { 110, 110 };
        var top = Ui.Row(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill },
            Ui.Button("＋ New trade route…", () => { CloseLedger(); ShowCardTabs(); _tabs.CurrentTab = 1; OpenRouteDialog(); }, "Ship goods every month between your warehouses"));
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
        if (from.HasMarket && to.HasMarket)
        {
            long margin = to.PriceFarthings - from.PriceFarthings - sel.CarriagePerUnitFarthings;
            col.AddChild(Ui.Label($"At today's prices: buy {Ui.Money(from.PriceFarthings)} in {g.City(sel.From).Name}, sell {Ui.Money(to.PriceFarthings)} in {g.City(sel.To).Name}, "
                + $"carriage {Ui.Money(sel.CarriagePerUnitFarthings)}: {(margin >= 0 ? "a margin of " : "a loss of ")}{Ui.Money(Math.Abs(margin))} per {sg.Unit}.", 15, margin >= 0 ? UiTheme.Ink : UiTheme.Bad, true));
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
        foreach (var s in inv)
        {
            var good = g.Good(s.Good);
            var m = g.Market(s.City, s.Good);
            long worth = m.HasMarket ? m.PriceFarthings * s.Quantity : 0;
            total += worth;
            list.AddChild(LedgerRow("s" + s.City + "/" + s.Good, GoodIcon(s.Good), good.Name, g.City(s.City).Name,
                new (string, Color?)[] { ($"{Ui.Qty(s.Quantity)} {good.Unit}", null), (m.HasMarket ? Ui.Money(worth) : "no market", m.HasMarket ? null : UiTheme.InkSoft) }, widths));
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
        figs.AddChild(LedgerFig("PRICE HERE", here.HasMarket ? Ui.Money(here.PriceFarthings) : "–", UiTheme.Ink));
        // Best home market for it, before carriage.
        var best = g.Snap.Cities.Where(c => !g.City(c.Id).Abroad).Select(c => (c, m: g.Market(c.Id, sel.Good))).Where(x => x.m.HasMarket)
            .OrderByDescending(x => x.m.PriceFarthings).FirstOrDefault();
        if (best.c != null) figs.AddChild(LedgerFig("DEAREST: " + Short(best.c.Name).ToUpperInvariant(), Ui.Money(best.m.PriceFarthings), UiTheme.Ink));
        col.AddChild(figs);
        string city = sel.City, gid = sel.Good;
        long q = sel.Quantity;
        var acts = Ui.Row();
        if (here.HasMarket)
        {
            long quote = g.Sim.QuoteSell(city, gid, q);
            acts.AddChild(Ui.Button("Sell all here for " + Ui.Money(quote), () => g.Do(new SellCommand(g.Tick, g.Me, city, gid, q)), "Selling a large lot pushes the price down: the quote allows for that"));
        }
        else col.AddChild(Ui.Label("There is no market for it here: ship it to a town that buys it.", 15, UiTheme.InkSoft, true));
        acts.AddChild(Ui.Button("Plan a shipment", () => { CloseLedger(); ShowCardTabs(); _tabs.CurrentTab = 1; OpenRouteDialog(); }, "Open the route planner"));
        acts.AddChild(Ui.Button("Price-Current", () => { ShowPriceBook(gid); }));
        col.AddChild(acts);
        return col;
    }

    // ───────────── Helpers.

    /// <summary>"Made 6,400 of 7,000 yard cotton cloth": a works' last month in its main output, not in recipe batches.</summary>
    internal static string OutputText(IRGuild.Sim.Data.GameData d, BuildingSnapshot b)
    {
        var bt = d.BuildingTypes[d.BuildingTypeIndex(b.Type)];
        var r = d.Recipes[bt.Recipe];
        if (r.Outputs.Length == 0) return $"Ran at {(b.CapacityPerMonth > 0 ? 100 * b.BatchesLastMonth / b.CapacityPerMonth : 0)}% of capacity";
        var o = r.Outputs[0];
        var good = d.Goods[o.Good];
        return $"Made {Ui.Qty(b.BatchesLastMonth * o.Quantity)} of {Ui.Qty(b.CapacityPerMonth * o.Quantity)} {good.Unit} {good.Name.ToLowerInvariant()}";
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

    private static (PanelContainer page, VBoxContainer body) LedgerPage()
    {
        var p = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        p.AddThemeStyleboxOverride("panel", UiTheme.Box(UiTheme.Parchment, UiTheme.Rule, 1, 0, 34, 26));
        var b = Ui.Column(14);
        p.AddChild(b);
        return (p, b);
    }
}
