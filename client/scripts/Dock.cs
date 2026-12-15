using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using IRGuild.Sim;

namespace IRGuild.Client;

/// <summary>
/// The bottom dock (graphics mock-gap audit #6): opened with the ↑ beside PRICE-CURRENT on the strip. Three pages above
/// the strip, left of the card: a mini Price-Current for the selected town, your consignments on the way, and the good
/// you pinned in the Price-Current book, charted by town over two years.
/// </summary>
public partial class Main
{
    private string? _pinnedGood;
    private PanelContainer _dock = null!;
    private Button _dockToggle = null!;
    private const int DockHeight = 250;

    private Control BuildDock()
    {
        _dock = new PanelContainer { Visible = false, MouseFilter = MouseFilterEnum.Stop };
        _dock.AddThemeStyleboxOverride("panel", UiTheme.Box(UiTheme.Parchment, UiTheme.Rule, 1, 2, 16, 10));
        _dock.SetAnchorsPreset(LayoutPreset.BottomWide);
        _dock.OffsetLeft = RailWidth + CardMargin;
        _dock.OffsetRight = -CardMargin;
        _dock.OffsetBottom = -StripHeight - CardMargin;
        _dock.OffsetTop = -StripHeight - CardMargin - DockHeight;
        return _dock;
    }

    private void ToggleDock()
    {
        _dock.Visible = !_dock.Visible;
        if (_dock.Visible) _dispatches.Visible = false;
        _dockToggle.Text = _dock.Visible ? "↓" : "↑";
        RefreshDock();
    }

    private void RefreshDock()
    {
        if (_game is null || _dock is null || !_dock.Visible) return;
        var g = _game;
        Ui.Clear(_dock);
        var row = Ui.Row();
        row.AddThemeConstantOverride("separation", 22);
        _dock.AddChild(row);

        // 1. Mini Price-Current: this town, the goods that matter to you first.
        var pc = Ui.Column(2);
        pc.CustomMinimumSize = new Vector2(330, 0);
        pc.AddChild(Ui.Caps("PRICE-CURRENT · " + g.City(_city).Name.ToUpperInvariant(), 11, UiTheme.InkSoft));
        var mine = new HashSet<string>(g.Player.Inventory.Where(i => i.Quantity > 0).Select(i => i.Good));
        foreach (var b in g.Snap.Buildings.Where(b => b.Firm == g.Me && b.City == _city))
            foreach (var o in RecipeOf(b).Outputs.Concat(RecipeOf(b).Inputs)) mine.Add(g.Data.Goods[o.Good].Id);
        var goods = new GoodsList(g, GoodsView.Town, _city).Items.Where(gd => g.Market(_city, gd.Id).Status == GoodStatus.Active)
            .OrderBy(gd => gd.Id == _pinnedGood ? 0 : mine.Contains(gd.Id) ? 1 : 2).ThenBy(gd => gd.Name, StringComparer.Ordinal).Take(6);
        foreach (var gd in goods)
        {
            var m = g.Market(_city, gd.Id);
            var line = Ui.Row(GoodIconRect(gd.Id, 22));
            var nm = Ui.Label(gd.Name, 15, UiTheme.Ink);
            nm.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            line.AddChild(nm);
            var price = Ui.Label(Ui.Money(m.PriceFarthings * Ui.Lot(gd)), 15, UiTheme.Ink);
            price.TooltipText = Ui.UnitPrice(m.PriceFarthings, gd);
            price.MouseFilter = Control.MouseFilterEnum.Pass;
            price.HorizontalAlignment = HorizontalAlignment.Right;
            price.CustomMinimumSize = new Vector2(80, 0);
            line.AddChild(price);
            string chg = "";
            if (g.PriceHistory.TryGetValue(_city + "/" + gd.Id, out var h) && h.Count >= 2 && h[^2] > 0)
                chg = ((double)h[^1] / h[^2] - 1).ToString("+0.0%;-0.0%;0.0%", CultureInfo.InvariantCulture);
            var c = Ui.Label(chg, 13, UiTheme.InkSoft);
            c.HorizontalAlignment = HorizontalAlignment.Right;
            c.CustomMinimumSize = new Vector2(58, 0);
            c.TooltipText = "Change on last month";
            line.AddChild(c);
            string gid = gd.Id;
            var cell = new Button { Flat = true, CustomMinimumSize = new Vector2(0, 28), TooltipText = $"Open {gd.Name} in the Price-Current" };
            cell.Pressed += () => ShowPriceBook(gid, _city);
            line.MouseFilter = MouseFilterEnum.Ignore;
            foreach (var ch in line.GetChildren()) if (ch is Control cc) cc.MouseFilter = MouseFilterEnum.Ignore;
            line.SetAnchorsPreset(LayoutPreset.FullRect);
            cell.AddChild(line);
            pc.AddChild(cell);
        }
        row.AddChild(pc);
        row.AddChild(new VSeparator());

        // 2. On the way: your consignments, soonest first.
        var ship = Ui.Column(2);
        ship.CustomMinimumSize = new Vector2(300, 0);
        var afloat = g.Snap.Shipments.Where(s => s.Firm == g.Me).OrderBy(s => s.ArrivalTick).ToList();
        ship.AddChild(Ui.Caps($"ON THE WAY · {afloat.Count} CONSIGNMENT{(afloat.Count == 1 ? "" : "S")}", 11, UiTheme.InkSoft));
        if (afloat.Count == 0) ship.AddChild(Ui.Italic("No shipments in transit.", 14, UiTheme.InkSoft, true));
        foreach (var s in afloat.Take(6))
        {
            var gd = g.Good(s.Good);
            long days = Math.Max(0, s.ArrivalTick - g.Snap.Tick);
            long span = Math.Max(1, s.ArrivalTick - s.DepartTick);
            var l = Ui.Row(GoodIconRect(gd.Id, 20));
            var what = Ui.Label($"{s.Quantity:N0} {gd.Unit} {gd.Name.ToLowerInvariant()}", 14, UiTheme.Ink);
            what.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            what.ClipText = true;
            what.TooltipText = $"{g.City(s.From).Name} → {g.City(s.To).Name}, {span} days in all";
            l.AddChild(what);
            l.AddChild(Ui.Italic("to " + Short(g.City(s.To).Name), 13, UiTheme.InkSoft));
            var eta = Ui.Label(days == 0 ? "today" : $"{days} d", 14, UiTheme.Ink);
            eta.HorizontalAlignment = HorizontalAlignment.Right;
            eta.CustomMinimumSize = new Vector2(52, 0);
            l.AddChild(eta);
            ship.AddChild(l);
        }
        if (afloat.Count > 6) ship.AddChild(Ui.Italic($"and {afloat.Count - 6} more in Intelligence › Afloat", 13, UiTheme.InkSoft));
        row.AddChild(ship);
        row.AddChild(new VSeparator());

        // 3. The pinned good, by town, two years.
        var pin = Ui.Column(2);
        pin.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        if (_pinnedGood is null || !g.Snap.Goods.Any(x => x.Id == _pinnedGood && x.Status is not (GoodStatus.NotYet or GoodStatus.Closed)))
        {
            pin.AddChild(Ui.Caps("PINNED GOOD", 11, UiTheme.InkSoft));
            pin.AddChild(Ui.Italic("Pin a good in the Price-Current to follow it here.", 14, UiTheme.InkSoft, true));
            pin.AddChild(Ui.Button("Open the Price-Current", () => ShowPriceBook(), "Every good in every town"));
        }
        else
        {
            var gd = g.Good(_pinnedGood);
            var head = Ui.Row(Ui.Caps("PINNED · " + gd.Name.ToUpperInvariant() + " · PER " + Ui.PerUnit(gd).ToUpperInvariant() + " · 2 YEARS", 11, UiTheme.InkSoft));
            head.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
            var open = Ui.Button("Open", () => ShowPriceBook(gd.Id, _pinnedTown), "Open in the Price-Current");
            open.Flat = true;
            head.AddChild(open);
            var unpin = Ui.Button("Unpin", () => { _pinnedGood = null; _pinnedTown = null; RefreshDock(); });
            unpin.Flat = true;
            head.AddChild(unpin);
            pin.AddChild(head);
            var towns = g.Snap.Cities.Where(c => !g.City(c.Id).Abroad).Select(c => c.Id).ToList();
            var chart = PriceCurrentChart(g, gd, towns, months: 25, legend: false);
            chart.SizeFlagsVertical = SizeFlags.ExpandFill;
            chart.MinMock = new Vector2(320, 150);
            pin.AddChild(chart);
        }
        row.AddChild(pin);
    }
}
