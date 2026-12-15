using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using IRGuild.Sim;

namespace IRGuild.Client;

/// <summary>One good, one selected market. Book navigation must never retarget the map.</summary>
public partial class Main
{
    private string _bookGood = "wheat";
    private string? _bookTown, _pinnedTown;

    private void ShowPriceBook(string? good = null, string? town = null)
    {
        if (_game is not { } g) return;
        var catalogue = new GoodsList(g, GoodsView.PriceBook);
        var goods = catalogue.Items;
        var towns = g.Snap.Cities.Where(c => !g.City(c.Id).Abroad).Select(c => c.Id).ToList();
        if (goods.Count == 0 || towns.Count == 0) return;
        _tutSawPriceBook = true;
        _bookGood = goods.Any(x => x.Id == (good ?? _bookGood)) ? (good ?? _bookGood) : goods[0].Id;
        _bookTown = town ?? _bookTown ?? _city;
        if (!towns.Contains(_bookTown)) _bookTown = towns[0];
        CloseOverlay();
        _inMenu = false;

        var dim = new ColorRect { Color = new Color("6b4a2e"), MouseFilter = MouseFilterEnum.Stop };
        dim.SetAnchorsPreset(LayoutPreset.FullRect);
        dim.OffsetTop = TopBarHeight;
        var frame = new PanelContainer();
        frame.AddThemeStyleboxOverride("panel", UiTheme.Box(UiTheme.Parchment, UiTheme.Ink, 3, 0, 26, 18));
        frame.SetAnchorsPreset(LayoutPreset.FullRect);
        frame.OffsetLeft = 28; frame.OffsetRight = -28; frame.OffsetTop = 18; frame.OffsetBottom = -18;
        dim.AddChild(frame);

        var page = Ui.Column(12);
        frame.AddChild(page);
        var picker = new OptionButton { FitToLongestItem = false, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        void PickGoods()
        {
            g.Sectors.PickList(picker, goods.Select((x, i) => (i, x.Name, x.Sector, SectorGuide.Stage(x))), goods.FindIndex(x => x.Id == _bookGood));
        }
        PickGoods();
        var icon = GoodIconRect(_bookGood, 46);
        var date = Ui.Label("", 15);
        var back = Ui.Button("‹ Map", CloseOverlay, "Close the book (Esc)");
        back.FocusMode = FocusModeEnum.All;
        page.AddChild(Ui.Row(Ui.Label("Price-Current", 29), Ui.Spacer(18), icon, picker, Ui.Spacer(18), date, back));
        page.AddChild(Ui.Rule());
        var spread = Ui.Row();
        spread.AddThemeConstantOverride("separation", 22);
        spread.SizeFlagsVertical = SizeFlags.ExpandFill;
        var left = Ui.Column(6);
        left.SizeFlagsStretchRatio = 1.12f;
        var right = Ui.Column(9);
        spread.AddChild(left);
        spread.AddChild(new VSeparator());
        spread.AddChild(right);
        page.AddChild(spread);
        bool outlook = false;
        var selected = _bookTown!;
        ScrollContainer? townList = null;
        string CityName(string id) => Short(g.City(id).Name);

        static Label Figure(string value, Color color)
        {
            var label = Ui.Label(value, 16, color);
            label.AddThemeFontOverride("font", Widgets.Kit.Sans);
            return label;
        }

        static Control Row(Control townCell, Label priceCell, Label changeCell)
        {
            townCell.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            priceCell.CustomMinimumSize = new Vector2(143, 0);
            changeCell.CustomMinimumSize = new Vector2(112, 0);
            priceCell.HorizontalAlignment = changeCell.HorizontalAlignment = HorizontalAlignment.Right;
            return Ui.Row(townCell, priceCell, changeCell);
        }

        void DrawQuote(bool focusTown = false)
        {
            int offset = townList?.ScrollVertical ?? 0;
            Ui.Clear(left);
            Ui.Clear(right);
            date.Text = $"{g.Snap.Day} {Ui.MonthName(g.Snap.Month)} {g.Snap.Year}";
            catalogue = new GoodsList(g, GoodsView.PriceBook);
            if (!catalogue.Items.SequenceEqual(goods))
            {
                goods = catalogue.Items;
                if (!goods.Any(x => x.Id == _bookGood) && goods.Count > 0) _bookGood = goods[0].Id;
                PickGoods();
            }
            var gd = g.Good(_bookGood);
            icon.Texture = GoodIcon(gd.Id);
            var live = towns.Select(id => g.Market(id, gd.Id)).Where(m => m.Status == GoodStatus.Active).ToList();
            double mean = live.Count == 0 ? 0 : live.Average(m => (double)m.PriceFarthings);
            string Offset(long price) => mean <= 0 ? "–" : ((price / mean - 1) * 100).ToString("+0;−0;0", CultureInfo.InvariantCulture) + "%";
            string unit = Ui.PerUnit(gd);
            long lot = Ui.Lot(gd);
            var headings = Row(Ui.Caps("Town"), Ui.Caps("Per " + unit), Ui.Caps("Vs mean"));
            left.AddChild(Ui.Pad(headings, 9));
            var rows = Ui.Column(4);
            var scroller = Ui.Scroll(rows);
            townList = scroller;
            scroller.HorizontalScrollMode = ScrollContainer.ScrollMode.ShowNever;
            scroller.VerticalScrollMode = ScrollContainer.ScrollMode.Reserve;
            left.AddChild(scroller);
            catalogue.AddToggle(left, () => DrawQuote());
            foreach (string id in towns)
            {
                var quote = g.Market(id, gd.Id);
                var active = selected == id;
                var ink = active ? Palette.PaperLight : Palette.Ink;
                string price = quote.Status == GoodStatus.Active ? Ui.Money(quote.PriceFarthings * lot) : quote.Status == GoodStatus.Dormant ? "No trade here" : "–";
                var line = Row(Ui.Label((active ? "›  " : "    ") + CityName(id), 17, ink),
                    Figure(price, ink), Figure(quote.Status == GoodStatus.Active ? Offset(quote.PriceFarthings) : "–", ink));
                line.MouseFilter = MouseFilterEnum.Ignore;
                foreach (Control child in line.GetChildren()) child.MouseFilter = MouseFilterEnum.Ignore;
                var b = new Button
                {
                    CustomMinimumSize = new Vector2(0, 54), MouseDefaultCursorShape = CursorShape.PointingHand,
                    TooltipText = quote.Status == GoodStatus.Active ? $"{gd.Name} in {CityName(id)} · {price} per {unit} · {Offset(quote.PriceFarthings)} against the national mean"
                        : $"No market for {gd.Name.ToLowerInvariant()} in {CityName(id)}."
                };
                foreach (string style in new[] { "normal", "hover", "pressed" })
                    b.AddThemeStyleboxOverride(style, UiTheme.Box(active ? Palette.Prussian : style == "normal" ? Palette.PaperLight : Palette.PaperDeep, active ? Palette.Gilt : Palette.PaperEdge, 1, 0, 0, 0));
                b.AddChild(line);
                line.SetAnchorsPreset(LayoutPreset.FullRect);
                line.OffsetLeft = 9; line.OffsetRight = -9;
                b.Pressed += () => { selected = id; _bookTown = id; DrawQuote(true); };
                rows.AddChild(b);
                if (active && focusTown) b.CallDeferred(Control.MethodName.GrabFocus);
            }
            if (offset != 0) scroller.SetDeferred(ScrollContainer.PropertyName.ScrollVertical, offset);
            left.AddChild(Ui.Rule());
            left.AddChild(Ui.Row(Ui.Label("National mean", 17, UiTheme.Ink, true),
                Figure(mean > 0 ? $"{Ui.Money((long)Math.Round(mean * lot))} per {unit}" : "–", UiTheme.Ink)));

            string here = selected;
            var local = g.Market(here, gd.Id);
            bool pinned = _pinnedGood == gd.Id && (_pinnedTown ?? _city) == here;
            var pin = Ui.Button(pinned ? "Unpin" : "Pin", () =>
            {
                _pinnedGood = pinned ? null : gd.Id;
                _pinnedTown = pinned ? null : here;
                RefreshDock();
                DrawQuote();
            }, "Keep this town and good in the price dock.");
            pin.FocusMode = FocusModeEnum.All;
            right.AddChild(Ui.Row(Ui.Label(CityName(here), 23, UiTheme.Ink, true), pin));
            right.AddChild(Ui.Label(local.Status == GoodStatus.Active ? Ui.UnitPrice(local.PriceFarthings, gd) : local.Status == GoodStatus.Dormant ? "No trade here" : "No market here", 23, Palette.Prussian, true));
            bool hasHistory = local.Status == GoodStatus.Active && g.PriceHistory.TryGetValue(here + "/" + gd.Id, out var prices) && prices.Count > 1;
            if (outlook || !hasHistory)
            {
                var notes = Ui.Column(10);
                void Fact(string name, string value)
                {
                    var number = Ui.Label(value, 15);
                    number.HorizontalAlignment = HorizontalAlignment.Right;
                    notes.AddChild(Ui.Row(Ui.Label(name, 15, Palette.InkSoft, true), number));
                }
                Fact("Your warehouse", $"{Ui.Qty(g.Holding(here, gd.Id))} {gd.Unit}");
                if (local.Status == GoodStatus.Active)
                {
                    Fact("Market stock", $"{Ui.Qty(local.Stock)} {gd.Unit}");
                    if (local.Stock >= lot)
                        Fact($"Cost to buy {unit}", Ui.Money(g.Sim.QuoteBuy(here, gd.Id, lot)));
                }
                notes.AddChild(Ui.Rule());
                if (!outlook)
                {
                    if (local.Status == GoodStatus.Active) notes.AddChild(Ui.Italic("Price history begins after the next posting.", 15, Palette.InkSoft, true));
                    else notes.AddChild(Ui.Italic("Choose another town to compare market prices.", 15, Palette.InkSoft, true));
                }
                else
                {
                    var trends = g.Snap.Trends.Where(t => t.Good == gd.Id && t.Active && t.Announced
                        && g.Data.Trends.Any(x => x.Id == t.Id && x.AppliesTo(g.City(here).Index))).ToList();
                    if (trends.Count == 0) notes.AddChild(Ui.Italic("No active trend announced.", 15));
                    foreach (var change in trends)
                        Fact(change.Name, $"{PctSigned(PerDecade(change.MeanPermille))} per decade");
                    notes.AddChild(Ui.Button("Full outlook in Intelligence ›", () => OpenInfo("goods", gd.Id)));
                }
                var detail = Ui.Scroll(notes);
                detail.HorizontalScrollMode = ScrollContainer.ScrollMode.ShowNever;
                detail.VerticalScrollMode = ScrollContainer.ScrollMode.Reserve;
                right.AddChild(detail);
            }
            else
            {
                right.AddChild(Ui.Label($"Monthly · {CityName(here)} against the range of home markets", 13, Palette.InkSoft, true));
                var chart = PriceCurrentChart(g, gd, towns, town: here);
                chart.SizeFlagsVertical = SizeFlags.ExpandFill;
                right.AddChild(chart);
            }
            var actions = new HFlowContainer();
            var ship = RouteDialog.PlanButton("Plan a shipment", () =>
                OpenRoutePlanner(here, null, gd.Id, () => ShowPriceBook(gd.Id, here)), primary: true,
                tip: gd.Tradable ? $"From {CityName(here)} · {gd.Name}" : "This good cannot be shipped.");
            ship.Disabled = !gd.Tradable;
            actions.AddChild(ship);
            actions.AddChild(Ui.Button(outlook ? "‹ History" : "Outlook", () => { outlook = !outlook; DrawQuote(); }));
            actions.AddChild(Ui.Button("Compendium", () => Compendium.Open(this, "goods:" + gd.Id)));
            foreach (Control button in actions.GetChildren()) button.FocusMode = FocusModeEnum.All;
            right.AddChild(actions);
        }

        picker.ItemSelected += index => { _bookGood = goods[picker.GetItemId((int)index)].Id; DrawQuote(); };
        DrawQuote();
        AddChild(dim);
        _overlay = dim;
        void UpdateQuote()
        {
            if (_overlay == dim && dim.IsInsideTree() && g.NewWeek) DrawQuote();
        }
        g.Changed += UpdateQuote;
        dim.TreeExiting += () => g.Changed -= UpdateQuote;
    }

    private Widgets.BandChart PriceCurrentChart(GameSession g, IRGuild.Sim.Data.Good sel, IReadOnlyList<string> townIds,
        int months = 121, bool legend = true, string? town = null)
    {
        long lot = Ui.Lot(sel);
        var chart = new Widgets.BandChart { Format = v => Ui.Money((long)Math.Round(v * lot)), Legend = legend, ShowToday = true, TodaySuffix = "" };
        var selected = town ?? _pinnedTown ?? _city;
        var ids = townIds.Where(id => g.Market(id, sel.Id).Status == GoodStatus.Active && g.PriceHistory.ContainsKey(id + "/" + sel.Id)).ToList();
        if (!ids.Contains(selected)) return chart;
        var histories = ids.Select(id => g.PriceHistory[id + "/" + sel.Id]).ToList();
        int n = Math.Min(histories.Min(h => h.Count), months);
        int first = g.Snap.Year * 12 + g.Snap.Month - n + 1;
        int every = n > 72 ? 2 : 1;
        chart.XLabels = Enumerable.Range(0, n).Select(i => (first + i) % 12 == 0 && ((first + i) / 12) % every == 0
            ? ((first + i) / 12).ToString(CultureInfo.InvariantCulture) : null).ToList();
        chart.BandLow = Enumerable.Range(0, n).Select(i => histories.Min(h => (double)h[h.Count - n + i])).ToList();
        chart.BandHigh = Enumerable.Range(0, n).Select(i => histories.Max(h => (double)h[h.Count - n + i])).ToList();
        var chosen = g.PriceHistory[selected + "/" + sel.Id];
        chart.Series.Add(new Widgets.ChartSeries(Short(g.City(selected).Name), chosen.Skip(chosen.Count - n).Select(v => (double?)v).ToList(), g.Sectors.Ink(sel.Sector), Width: 3));
        return chart;
    }

    private static string Short(string town) => town.Replace(" upon Tyne", "");

    private TextureRect GoodIconRect(string good, int px) => new TextureRect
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
