using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using IRGuild.Sim;

namespace IRGuild.Client;

/// <summary>
/// The Price-Current book (_mock_ledger_screen): a two-page spread over the map. Left, every good × every
/// home town, shaded by distance from the national mean; right, the selected good's history by town.
/// </summary>
public partial class Main
{
    private Control? _priceBookOverlay;
    private int _priceBookMonth;
    private string _bookGood = "wheat";
    private string _bookFilter = "all";

    private static readonly Color CheapDeep = new("37566a"), CheapLight = new("c0d1d4"), DearLight = new("e2bf97"), DearDeep = new("825632");

    private void ShowPriceBook(string? good = null)
    {
        if (_game is null) return;
        _tutSawPriceBook = true;
        if (good != null) _bookGood = good;
        var catalogue = new GoodsList(_game, GoodsView.PriceBook);
        if (!catalogue.Items.Any(x => x.Id == _bookGood)) _bookGood = catalogue.Items.FirstOrDefault()?.Id ?? "";
        CloseOverlay();
        _inMenu = false;
        var g = _game;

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

        // ── Left page: the grid.
        var left = Page();
        left.page.SizeFlagsStretchRatio = 1.4f;
        spread.AddChild(left.page);
        var head = Ui.Row();
        var titles = Ui.Column(0);
        titles.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        titles.AddChild(Ui.Label("Price-Current", 34, UiTheme.Ink));
        titles.AddChild(Ui.Label($"Prices at market, {g.Snap.Day} {Ui.MonthName(g.Snap.Month)} {g.Snap.Year}, in pounds", 15, UiTheme.InkSoft));
        head.AddChild(titles);
        var back = Ui.Button("← Back to map", CloseOverlay, "Esc");
        back.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        head.AddChild(back);
        left.body.AddChild(head);

        var filters = Ui.Row();
        foreach (var (id, label) in new[] { ("all", "All goods"), ("food", "Food"), ("raw_material", "Raw materials"), ("intermediate", "Intermediate"), ("consumer", "Consumer") })
        {
            var b = Ui.Button(label, () => { _bookFilter = id; ShowPriceBook(); });
            b.ToggleMode = true;
            b.SetPressedNoSignal(_bookFilter == id);
            filters.AddChild(b);
        }
        left.body.AddChild(filters);

        var towns = g.Snap.Cities.Where(c => !g.City(c.Id).Abroad).ToList();
        // One grid per sector lets the heading span the full table. Share column minima so prices align.
        var table = Ui.Column(2);
        var grids = new List<GridContainer>();
        GridContainer Grid(Container parent)
        {
            var grid = new GridContainer { Columns = towns.Count + 1 };
            grid.AddThemeConstantOverride("h_separation", 2);
            grid.AddThemeConstantOverride("v_separation", 2);
            parent.AddChild(grid);
            grids.Add(grid);
            return grid;
        }
        var headings = Grid(table);
        headings.AddChild(Ui.Label("GOOD", 12, UiTheme.InkSoft));
        foreach (var t in towns)
        {
            var l = Ui.Label(Short(t.Name), 13, UiTheme.InkSoft);
            l.HorizontalAlignment = HorizontalAlignment.Right;
            l.CustomMinimumSize = new Vector2(80, 0);
            headings.AddChild(l);
        }
        var choices = new GoodsList(g, GoodsView.PriceBook, include: x => _bookFilter == "all" || x.Category == _bookFilter);
        foreach (var group in g.Sectors.Groups(choices.Items, x => x.Sector))
        {
            var grid = Grid(g.Sectors.Section(table, "pricebook", group.Key, group.Count()));
            foreach (var gd in group.OrderBy(SectorGuide.Stage))
            {
                var quotes = towns.Select(t => g.Market(t.Id, gd.Id)).ToList();
                var live = quotes.Where(q => q.Status == GoodStatus.Active).Select(q => (double)q.PriceFarthings).ToList();
                double mean = live.Count == 0 ? 1 : live.Average();
                string gid = gd.Id;
                var name = Ui.Row(GoodIconRect(gid, 28));
                var nm = Ui.Column(0);
                var nml = Ui.Label(gd.Name, 16, UiTheme.Ink, true);
                nml.CustomMinimumSize = new Vector2(130, 0);
                nm.AddChild(nml);
                nm.AddChild(Ui.Label("per " + Ui.PerUnit(gd), 12, UiTheme.InkSoft));
                nm.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                name.AddChild(nm);
                grid.AddChild(Cell(name, gid == _bookGood ? new Color("fbf6e8") : new Color("f3ead5"), () => { _bookGood = gid; ShowPriceBook(); }, 205));
                for (int i = 0; i < towns.Count; i++)
                {
                    var q = quotes[i];
                    if (q.Status != GoodStatus.Active)
                    {
                        string note = q.Status == GoodStatus.Dormant && (choices.Expanded || g.Player.GoodsInPlay.Contains(gid)) ? "No trade here" : "–";
                        grid.AddChild(Cell(Ui.Label(note, 12, UiTheme.InkSoft, true), new Color("f3ead5"), null, 80, right: true));
                        continue;
                    }
                    double rel = q.PriceFarthings / mean;
                    var (bg, ink) = rel <= 0.85 ? (CheapDeep, new Color("fbf6e8")) : rel <= 0.95 ? (CheapLight, UiTheme.Ink)
                        : rel < 1.05 ? (new Color("f3ead5"), UiTheme.Ink) : rel < 1.15 ? (DearLight, UiTheme.Ink) : (DearDeep, new Color("fbf6e8"));
                    var v = Ui.Label(Ui.Money(q.PriceFarthings * Ui.Lot(gd)), 16, ink);
                    v.HorizontalAlignment = HorizontalAlignment.Right;
                    var c = Cell(v, bg, () => { _bookGood = gid; ShowPriceBook(); }, 80, right: true);
                    c.TooltipText = $"{gd.Name} in {towns[i].Name}: {Ui.UnitPrice(q.PriceFarthings, gd)}, {(rel - 1) * 100:+0;-0}% vs the national mean";
                    grid.AddChild(c);
                }
            }
        }
        SectorGuide.Align(grids);
        left.body.AddChild(Ui.Scroll(table));
        choices.AddToggle(left.body, () => ShowPriceBook());
        var key = Ui.Row();
        foreach (var (col, lbl) in new[] { (CheapDeep, "CHEAP"), (CheapLight, ""), (new Color("f3ead5"), "MEAN"), (DearLight, ""), (DearDeep, "DEAR") })
        {
            key.AddChild(new ColorRect { Color = col, CustomMinimumSize = new Vector2(26, 12) });
            if (lbl != "") key.AddChild(Ui.Label(lbl, 11, UiTheme.InkSoft));
        }
        key.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        key.AddChild(Ui.Label("Shading: distance from the national mean", 13, UiTheme.InkSoft));
        left.body.AddChild(key);

        // ── Right page: the selected good.
        var right = Page();
        spread.AddChild(right.page);
        AddChild(dim);
        _overlay = _priceBookOverlay = dim;
        _priceBookMonth = g.MyMonths.Count;
        if (_bookGood == "")
        {
            right.body.AddChild(Ui.Label("No goods in trade.", 15, UiTheme.InkSoft));
            return;
        }
        var sel = g.Good(_bookGood);
        right.body.AddChild(Ui.Label("SELECTED", 12, UiTheme.InkSoft));
        var st = Ui.Row(GoodIconRect(sel.Id, 40), Ui.Label(sel.Name, 32, UiTheme.Ink), Ui.Label("per " + Ui.PerUnit(sel), 17, UiTheme.InkSoft));
        right.body.AddChild(st);
        var here = g.Market(_city, sel.Id);
        var homeLive = towns.Select(t => g.Market(t.Id, sel.Id)).Where(m => m.Status == GoodStatus.Active).Select(m => (double)m.PriceFarthings).ToList();
        double nmean = homeLive.Count == 0 ? 0 : homeLive.Average();
        var figs = Ui.Row();
        figs.AddThemeConstantOverride("separation", 36);
        long lot = Ui.Lot(sel);
        figs.AddChild(Fig(g.City(_city).Name.ToUpperInvariant(), here.Status == GoodStatus.Active ? Ui.Money(here.PriceFarthings * lot) : here.Status == GoodStatus.Dormant ? "No trade here" : "–", here.Status == GoodStatus.Active ? UiTheme.Ink : UiTheme.InkSoft));
        figs.AddChild(Fig("NATIONAL MEAN", nmean > 0 ? Ui.Money((long)Math.Round(nmean * lot)) : "–", UiTheme.Ink));
        if (here.Status == GoodStatus.Active && nmean > 0)
        {
            double d = (here.PriceFarthings / nmean - 1) * 100;
            figs.AddChild(Fig("VS MEAN", d.ToString("+0;-0;0", CultureInfo.InvariantCulture) + "%", d > 0 ? DearDeep : d < 0 ? CheapDeep : Palette.Ink));
        }
        right.body.AddChild(figs);
        var bchart = PriceCurrentChart(g, sel, towns.Select(t => t.Id).ToList());
        bchart.SizeFlagsVertical = SizeFlags.ExpandFill;
        bchart.MinMock = new Vector2(320, 420);
        right.body.AddChild(bchart);
        var pin = Ui.Button(_pinnedGood == sel.Id ? "Pinned ✓" : "Pin this good", () => { _pinnedGood = _pinnedGood == sel.Id ? null : sel.Id; ShowPriceBook(); RefreshDock(); },
            "Keep this good's chart in the dock at the foot of the map");
        pin.ToggleMode = true;
        pin.SetPressedNoSignal(_pinnedGood == sel.Id);
        var acts = Ui.Row(
            Ui.Button("Plan a shipment", () => { OpenRoutePlanner(null, null, sel.Id); }, "Open the route planner with this good"),
            pin,
            Ui.Button("In the Compendium", () => Compendium.Open(this, "goods:" + sel.Id), "The good's history and uses"));
        right.body.AddChild(acts);


        static (PanelContainer page, VBoxContainer body) Page()
        {
            var p = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            p.AddThemeStyleboxOverride("panel", UiTheme.Box(UiTheme.Parchment, UiTheme.Rule, 1, 0, 34, 26));
            var b = Ui.Column(14);
            p.AddChild(b);
            return (p, b);
        }

        static Control Fig(string label, string value, Color color)
        {
            var c = Ui.Column(0);
            c.AddChild(Ui.Label(label, 12, UiTheme.InkSoft));
            c.AddChild(Ui.Label(value, 28, color));
            return c;
        }
    }

    /// <summary>
    /// A good's price by town on the engraved BandChart (_mock_ledger_screen): the last <paramref name="months"/> months,
    /// one line style per town (your town first in bold), dated ticks each January, legend underneath.
    /// </summary>
    private Widgets.BandChart PriceCurrentChart(GameSession g, IRGuild.Sim.Data.Good sel, IReadOnlyList<string> townIds, int months = 121, bool legend = true)
    {
        long lot = Ui.Lot(sel);
        var chart = new Widgets.BandChart { Format = v => Ui.Money((long)Math.Round(v * lot)), Legend = legend, ShowToday = true, TodaySuffix = "" };
        var ids = townIds.Where(id => g.Market(id, sel.Id).Status == GoodStatus.Active && g.PriceHistory.ContainsKey(id + "/" + sel.Id)).ToList();
        if (ids.Count == 0) return chart;
        ids = ids.OrderBy(id => id == _city ? 0 : 1).ToList();
        int total = ids.Min(id => g.PriceHistory[id + "/" + sel.Id].Count);
        int n = Math.Min(total, months);
        int nowMonth = g.Snap.Year * 12 + g.Snap.Month, first = nowMonth - (n - 1);
        int yearsShown = (n + 11) / 12, every = yearsShown > 6 ? 2 : 1;
        chart.XLabels = Enumerable.Range(0, n).Select(i => (first + i) % 12 == 0 && ((first + i) / 12) % every == 0
            ? ((first + i) / 12).ToString(CultureInfo.InvariantCulture) : null).ToList();
        int k = 0;
        foreach (var id in ids)
        {
            var h = g.PriceHistory[id + "/" + sel.Id];
            var vals = Enumerable.Range(h.Count - n, n).Select(i => (double?)h[i]).ToList();
            var col = g.Sectors.Ink(sel.Sector);
            var dash = Widgets.Kit.Pattern(k++);
            chart.Series.Add(new Widgets.ChartSeries(Short(g.City(id).Name), vals, col, dash, id == _city ? 3f : 2f));
        }
        return chart;
    }

    private static string Short(string town) => town.Replace(" upon Tyne", "");

    private Control GoodIconRect(string good, int px) => new TextureRect
    {
        Texture = GoodIcon(good), CustomMinimumSize = new Vector2(px, px),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        SizeFlagsVertical = SizeFlags.ShrinkCenter,
    };

    private static PanelContainer Cell(Control content, Color bg, Action? onClick, float minWidth, bool right = false)
    {
        var p = new PanelContainer { CustomMinimumSize = new Vector2(minWidth, 44), MouseFilter = MouseFilterEnum.Stop };
        p.AddThemeStyleboxOverride("panel", UiTheme.Box(bg, bg, 0, 0, 6, 3));
        if (right) content.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        content.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        p.AddChild(content);
        if (onClick != null)
        {
            p.MouseDefaultCursorShape = CursorShape.PointingHand;
            p.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) onClick(); };
        }
        return p;
    }
}
