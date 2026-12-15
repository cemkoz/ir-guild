using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using IRGuild.Sim;
using IRGuild.Client.Widgets;

namespace IRGuild.Client;

/// <summary>
/// Intelligence › Goods: the commodity folio (ui-disclosure-spec §5, _mock_v3_commodity). Rows: national price,
/// change on the year, the direction of the announced trends. Folio: national book, ten-year price, secular trends
/// in % per decade, a ten-year outlook from the announced trends, the supply chain and your capacity, and where it trades.
/// </summary>
public partial class Main
{
    private Control InfoGoods(VBoxContainer list)
    {
        var g = _game!;
        var widths = new float[] { 110, 90, 90 };
        list.AddChild(LedgerColumnHeads("GOOD", widths, "MEAN PRICE", "ON THE YEAR", "TRENDS"));
        var catalogue = new GoodsList(g, GoodsView.Intelligence);
        foreach (var (rows, gd) in g.Sectors.Goods(list, "info-goods", catalogue.Items, x => x))
        {
            var hist = NationalPrice(gd.Id);
            long now = hist.Count == 0 ? 0 : hist[^1];
            long? yearAgo = hist.Count > 12 ? hist[^13] : null;
            var (sup, dem) = TrendDirection(gd.Id);
            rows.AddChild(InfoRow(gd.Id, GoodIcon(gd.Id), gd.Name, "per " + Ui.PerUnit(gd), new (string, Color?)[]
            {
                (hist.Count == 0 ? "No trade" : Ui.Money(now * Ui.Lot(gd)), hist.Count == 0 ? UiTheme.InkSoft : null),
                (yearAgo is long y && y > 0 ? ChangeText(now, y) : "–", null),
                (TrendGlyph(sup, dem), null),
            }, widths, link: "good:" + gd.Id));
        }
        catalogue.AddToggle(list, ShowInfo);
        if (_infoRow == null || !g.Snap.Goods.Any(x => x.Id == _infoRow && x.Status != GoodStatus.NotYet))
        {
            _infoRow = null;
            var col = Ui.Column(12);
            InfoTitle(col, "GOODS", "Choose a good");
            return col;
        }
        return GoodFolio(_infoRow);
    }

    private static string ChangeText(long now, long then)
    {
        double ch = (now - then) / (double)then;
        return (ch >= 0 ? "▲ " : "▼ ") + Math.Abs(ch).ToString("0%", CultureInfo.InvariantCulture);
    }

    /// <summary>Monthly national mean price (simple mean over towns with a market), oldest first.</summary>
    private List<long> NationalPrice(string good)
    {
        var g = _game!;
        var series = g.Snap.Cities.Where(c => g.Market(c.Id, good).Status == GoodStatus.Active && g.PriceHistory.ContainsKey(c.Id + "/" + good))
            .Select(c => g.PriceHistory[c.Id + "/" + good]).ToList();
        if (series.Count == 0) return new List<long>();
        int n = series.Min(s => s.Count);
        var mean = new List<long>(n);
        for (int i = 0; i < n; i++)
        {
            long sum = 0;
            foreach (var s in series) sum += s[s.Count - n + i];
            mean.Add(sum / series.Count);
        }
        return mean;
    }

    /// <summary>Net announced, active trend rate per year (per mille) on supply and on demand.</summary>
    private (long supply, long demand) TrendDirection(string good)
    {
        var g = _game!;
        long s = 0, d = 0;
        foreach (var t in g.Snap.Trends.Where(t => t.Good == good && t.Announced && t.Active))
            if (t.Kind == "supply") s += t.MeanPermille; else d += t.MeanPermille;
        return (s, d);
    }

    /// <summary>One glyph per side: supply ▲/▼ pushes price the other way; demand ▲/▼ pushes it the same way.</summary>
    private static string TrendGlyph(long supply, long demand)
    {
        if (supply == 0 && demand == 0) return "–";
        long pressure = demand - supply;
        return pressure > 2 ? "dearer" : pressure < -2 ? "cheaper" : "steady";
    }

    private static double PerDecade(long permillePerYear) => Math.Pow(1 + permillePerYear / 12000.0, 120) - 1;

    private static string PctSigned(double x) => (Math.Abs(x) < 0.005 ? "±" : x > 0 ? "+" : "−") + Math.Abs(x).ToString("0%", CultureInfo.InvariantCulture);

    private static readonly Color BookBand = new("e6dcc4");

    /// <summary>The commodity page (_mock_v3_commodity): full width when a good is open.</summary>
    private Control GoodFolio(string goodId)
    {
        var g = _game!;
        var d = g.Data;
        var gd = g.Good(goodId);
        int gi = d.GoodIndex(goodId);
        var col = Ui.Column(14);
        var hist = NationalPrice(goodId);
        long now = hist.Count > 0 ? hist[^1] : gd.BasePriceFarthings;

        // ── Head: name, token, price per lot, change on the year, the posting stamp, back.
        var head = new HFlowContainer();
        head.AddThemeConstantOverride("h_separation", Kit.Px(20));
        head.AddChild(Kit.Label(gd.Name, Kit.Display, 46, Palette.Ink));
        head.AddChild(new TextureRect { Texture = Kit.GoodIcon(goodId), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, CustomMinimumSize = new Vector2(58, 58) * Kit.U, SizeFlagsVertical = SizeFlags.ShrinkCenter });
        var priceL = Kit.Label(hist.Count == 0 ? "No trade" : Ui.Money(now * Ui.Lot(gd)), Kit.Sans, 34, Palette.Ink);
        priceL.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        head.AddChild(priceL);
        var perL = Kit.Label("per " + Ui.PerUnit(gd), Kit.Italic, 18, Palette.InkSoft);
        perL.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        head.AddChild(perL);
        if (hist.Count > 12 && hist[^13] > 0)
        {
            var chl = Kit.Label(ChangeText(now, hist[^13]) + " on the year", Kit.Sans, 18, Palette.Ink);
            chl.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            head.AddChild(chl);
        }
        var stamp = new PostedStamp("Price-current posted", $"1 {Ui.MonthName(g.Snap.Month)} {g.Snap.Year}") { SizeFlagsVertical = SizeFlags.ShrinkCenter };
        head.AddChild(stamp);
        head.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        var treeHead = new FieldHead("Supply chain", "inputs → this good → products");
        void JumpToTree()
        {
            if (!treeHead.IsInsideTree()) return;
            Node? parent = treeHead.GetParent();
            while (parent != null && parent is not ScrollContainer) parent = parent.GetParent();
            if (parent is ScrollContainer scroll)
                scroll.ScrollVertical += Mathf.RoundToInt(treeHead.GlobalPosition.Y - scroll.GlobalPosition.Y);
        }
        var jump = Ui.Button("Supply chain ↓", JumpToTree);
        jump.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        head.AddChild(jump);
        var back = Ui.Button("← Back", () => { _infoRow = null; ShowInfo(); }, "All goods");
        back.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        head.AddChild(back);
        col.AddChild(head);

        // ── National book band.
        long stock = g.Snap.Cities.Sum(c => g.Market(c.Id, goodId).Stock);
        long mine = g.Player.Inventory.Where(i => i.Good == goodId).Sum(i => i.Quantity);
        long supLevel = g.Snap.Trends.Where(t => t.Good == goodId && t.Kind == "supply").Select(t => t.LevelPermille).DefaultIfEmpty(1000).First();
        long demLevel = g.Snap.Trends.Where(t => t.Good == goodId && t.Kind == "demand").Select(t => t.LevelPermille).DefaultIfEmpty(1000).First();
        long baseSupply = 0, industryDemand = 0;
        foreach (var c in d.Cities)
        {
            foreach (var e in c.Endowments) if (e.Good == gi) baseSupply += e.BaseOutputPerMonth;
            foreach (var ind in c.Industries)
            {
                var r = d.Recipes[ind.Recipe];
                foreach (var o in r.Outputs) if (o.Good == gi) baseSupply += o.Quantity * ind.BatchesPerMonth;
                foreach (var inp in r.Inputs) if (inp.Good == gi) industryDemand += inp.Quantity * ind.BatchesPerMonth;
            }
        }
        long households = gd.HouseholdDemandPer1000PerMonth.MulRound(g.Snap.Cities.Where(c => !c.Abroad).Sum(c => c.Population)) / 1000;
        long supplyNow = baseSupply * supLevel / 1000, demandNow = households * demLevel / 1000 + industryDemand;
        string K(long q) => q >= 10_000 ? $"{q / 1000:N0}k" : Ui.Qty(q);
        var band = new HFlowContainer();
        band.AddThemeConstantOverride("h_separation", 20);
        band.AddChild(Ui.Label("NATIONAL BOOK", 13, UiTheme.Ink));
        void BandFig(string label, string value, string tip)
        {
            var r = Ui.Row(Ui.Label(label, 15, UiTheme.InkSoft), Ui.Label(value, 15, UiTheme.Ink));
            r.TooltipText = tip;
            r.MouseFilter = MouseFilterEnum.Pass;
            band.AddChild(r);
        }
        BandFig("base supply", $"{K(supplyNow)} {gd.Unit}/mo", "Native output and background trades at the supply trend's level");
        BandFig("base demand", $"{K(demandNow)} {gd.Unit}/mo", $"Households {K(households * demLevel / 1000)}, trades {K(industryDemand)}, at normal prices");
        BandFig("your share", stock + mine > 0 ? Permille(mine * 1000 / (stock + mine)) : "–", "Your warehouses' share of all stock held");
        BandFig("merchants hold", $"{K(stock)} {gd.Unit}", "Stock on every town's market");
        band.TooltipText = "A base moves only with the slow trends listed below.";
        var bandBox = new PanelContainer();
        bandBox.AddThemeStyleboxOverride("panel", UiTheme.Box(BookBand, UiTheme.Rule, 1, 0, 14, 8));
        bandBox.AddChild(band);
        col.AddChild(bandBox);

        AddGoodTrades(col, gi);

        // ── Price, ten years (left) | Secular trends (right).
        var split = new HBoxContainer();
        split.AddThemeConstantOverride("separation", Kit.Px(36));
        var leftCol = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsStretchRatio = 1.6f };
        var rightCol = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        rightCol.AddThemeConstantOverride("separation", Kit.Px(12));
        split.AddChild(leftCol);
        split.AddChild(rightCol);
        col.AddChild(split);

        leftCol.AddChild(new FieldHead("Price, ten years", $"monthly · per {Ui.PerUnit(gd)} · band shows the cheapest to dearest tenth of towns"));
        var towns = g.Snap.Cities.Where(c => g.Market(c.Id, goodId).Status == GoodStatus.Active && g.PriceHistory.ContainsKey(c.Id + "/" + goodId)).ToList();
        var trends = g.Snap.Trends.Where(t => t.Good == goodId && t.Announced && g.Snap.Year <= t.EndYear).OrderBy(t => t.StartYear).ToList();
        long lot = Ui.Lot(gd);
        int nowMonth = g.Snap.Year * 12 + g.Snap.Month;    // months since year 0, Month is 0-based
        var chart = new BandChart { MinMock = new Vector2(0, 252), Format = v => Ui.Money((long)Math.Round(v * 960)) };
        if (towns.Count > 0 && hist.Count > 0)
        {
            int n = Math.Min(hist.Count, 121);
            int total = towns.Min(c => g.PriceHistory[c.Id + "/" + goodId].Count);
            var lo = new List<double>(n); var hi = new List<double>(n); var mean = new List<double?>(n);
            for (int i = total - n; i < total; i++)
            {
                var vals = towns.Select(c => { var h = g.PriceHistory[c.Id + "/" + goodId]; return h[h.Count - total + i]; }).OrderBy(v => v).ToList();
                lo.Add(vals[(int)Math.Floor(0.1 * (vals.Count - 1))] * lot / 960.0);
                hi.Add(vals[(int)Math.Ceiling(0.9 * (vals.Count - 1))] * lot / 960.0);
                mean.Add(hist[hist.Count - total + i] * lot / 960.0);
            }
            int firstMonth = nowMonth - (n - 1);
            chart.XLabels = Enumerable.Range(0, n).Select(i => (firstMonth + i) % 12 == 0 ? ((firstMonth + i) / 12).ToString(CultureInfo.InvariantCulture) : null).ToList();
            chart.BandLow = lo;
            chart.BandHigh = hi;
            chart.Series.Add(new ChartSeries(gd.Name, mean, g.Sectors.Ink(gd.Sector)));
            foreach (var e in trends.Where(t => t.Active).Select(t => (idx: t.StartYear * 12 - firstMonth, t.Name)).Where(e => e.idx > 0 && e.idx < n).GroupBy(e => e.idx))
                chart.Events.Add(new ChartEvent(e.Key, e.Count() == 1 ? e.First().Name : $"{e.Count()} trends begin"));
        }
        leftCol.AddChild(chart);

        rightCol.AddChild(new FieldHead("Secular trends", "per decade"));
        foreach (var t in trends.Take(4))
        {
            string rate = PctSigned(PerDecade(t.MeanPermille));
            var card = t.Active
                ? new TrendCard(Certainty.Confirmed, t.Name, rate, $"{t.Kind} · in effect since {t.StartYear}", t.MeanPermille >= 0)
                : new TrendCard(Certainty.Likely, t.Name, rate, $"{t.Kind} · likely c.{t.StartYear}–{t.EndYear}");
            card.TooltipText = $"{t.Name}: mean {Permille(t.MeanPermille)} a year on {t.Kind}, give or take {Permille(t.SdPermille)}"
                + (t.Active ? $"; this year {Permille(t.ThisYearPermille)}" : "") + $". Runs to {t.EndYear}." + (string.IsNullOrEmpty(t.Notes) ? "" : "\n" + t.Notes);
            rightCol.AddChild(card);
        }
        if (trends.Count == 0) rightCol.AddChild(Kit.Label("No trend is reported to be moving this good.", Kit.Italic, 16, Palette.InkSoft, true));
        AddTradeTalkCards(rightCol, goodId, 3);
        rightCol.AddChild(new LockedTrendCard("More trends unknown", "revealed when the trade reports them, usually a few years before they bite"));

        // ── Outlook: dated changes from the known trends and the carriers, then what lies beyond.
        col.AddChild(new FieldHead("Outlook", "solid = confirmed · dashed = likely · dotted = rumour"));
        double today = g.Snap.Year + g.Snap.Month / 12.0;
        var items = new List<OutlookItem>();
        foreach (var t in trends)
        {
            string what = $"{t.Name}: {t.Kind} {PctSigned(PerDecade(t.MeanPermille))}/dec";
            if (t.Active) { if (t.EndYear <= g.Snap.Year + 15) items.Add(new OutlookItem(t.EndYear, null, $"{t.Name} runs out", $"{t.EndYear} · confirmed", Certainty.Confirmed)); }
            else items.Add(new OutlookItem(t.StartYear, t.EndYear, what, $"c.{t.StartYear}–{t.EndYear} · likely · reported in the trade", Certainty.Likely));
        }
        // Carrier changes on routes between towns that trade this good, one item per year and mode.
        foreach (var grp in (g.Snap.Links ?? Array.Empty<LinkSnapshot>()).Where(l => l.NextEraYear is int y && y > g.Snap.Year && y <= g.Snap.Year + 15)
                     .Where(l => towns.Any(c => c.Id == l.CityA) && towns.Any(c => c.Id == l.CityB))
                     .GroupBy(l => (year: l.NextEraYear!.Value, mode: l.NextEraMode ?? l.Mode)).OrderBy(x => x.Key.year).Take(2))
        {
            var routes = grp.Select(l => $"{g.City(l.CityA).Name}–{g.City(l.CityB).Name}").ToList();
            string title = $"{ModeName(grp.Key.mode)}: " + (routes.Count == 1 ? routes[0] : $"{routes.Count} routes");
            items.Add(new OutlookItem(grp.Key.year, null, title, $"c.{grp.Key.year} · likely", Certainty.Likely));
        }
        // The strongest talk of newcomers or closures, as a rumour for the coming year.
        if (TradeTalk(b => b.Good == goodId && b.HazardPermillePerYear != 0).FirstOrDefault() is { } talk)
        {
            var (title, rate, _, _, _) = TalkLine(talk, showTown: true, showGood: false);
            items.Add(new OutlookItem(today + 0.5, null, title, $"within the year? {rate} · coffee-house talk", Certainty.Rumour));
        }
        int horizon = items.Where(i => i.Certainty != Certainty.Rumour).Select(i => (int)Math.Ceiling(i.Start)).Where(y => y <= g.Snap.Year + 15).DefaultIfEmpty(g.Snap.Year + 2).Max();
        horizon = Math.Max(horizon, g.Snap.Year + 2);
        double toYear = Math.Max(today + 8, horizon + 5.5);
        double known = Math.Max(horizon + 2.5, today + 4);
        var tl = new OutlookTimeline { FromYear = today - 0.4, ToYear = toYear, Today = today, KnownUntil = known,
            BeyondNote = "population, wars, Acts and your rivals' building move prices too" };
        foreach (var it in items.OrderBy(i => i.Start).Take(4))
            tl.Items.Add(it with { Start = Math.Max(it.Start, today), End = it.End is double e ? Math.Min(e, known) : null });
        col.AddChild(tl);
        if (hist.Count > 0 && now > 0)
            col.AddChild(PriceOutlook(goodId, now, nowMonth, trends));
        else col.AddChild(Ui.Label("No posted price for a projection.", 15, UiTheme.InkSoft));

        // ── Supply chain: inputs → this good → what it goes into, with your capacity at each stage.
        col.AddChild(treeHead);
        if (_followGoodChain)
        {
            _followGoodChain = false;
            // Jump only after the wrapping controls have their final height.
            treeHead.Ready += async () =>
            {
                var scene = GetTree();
                await ToSignal(scene, SceneTree.SignalName.ProcessFrame);
                await ToSignal(scene, SceneTree.SignalName.ProcessFrame);
                if (IsInstanceValid(treeHead)) JumpToTree();
            };
        }
        var activeRecipes = d.Technology.Methods.Where(m => m.FromYear <= g.Snap.Year + EarlyYears())
            .Select(m => d.Recipes[m.Recipe]).Distinct().ToArray();
        bool Exists(int good) => d.Goods[good].FromYear <= g.Snap.Year;
        var upstream = activeRecipes.Where(r => r.Outputs.Any(o => o.Good == gi)).SelectMany(r => r.Inputs.Select(i => i.Good)).Where(Exists).Distinct().OrderBy(i => d.Goods[i].Name).ToList();
        var downstream = activeRecipes.Where(r => r.Inputs.Any(i => i.Good == gi)).SelectMany(r => r.Outputs.Select(o => o.Good)).Where(x => x != gi && Exists(x)).Distinct().OrderBy(i => d.Goods[i].Name).ToList();
        col.AddChild(GoodTree(gi, upstream, downstream));

        // ── Where it trades (every town, the one grid on the page).
        col.AddChild(new FieldHead("Where it trades", "price now · × normal · stock held"));
        var grid = new GridContainer { Columns = 4 };
        grid.Resized += () => { int cols = grid.Size.X >= 1250 ? 8 : 4; if (grid.Columns != cols) grid.Columns = cols; };
        grid.AddThemeConstantOverride("h_separation", 22);
        foreach (var c in g.Snap.Cities.Where(c => g.Market(c.Id, goodId).Status == GoodStatus.Active).OrderBy(c => g.Market(c.Id, goodId).PriceFarthings))
        {
            var m = g.Market(c.Id, goodId);
            grid.AddChild(Ui.Label(c.Name + (c.Abroad ? $" ({c.Region})" : ""), 14, UiTheme.Ink, true));
            var price = Ui.Label(Ui.UnitPrice(m.PriceFarthings, gd), 14);
            var multiple = Ui.RelPrice(m.PriceFarthings, gd.BasePriceFarthings);
            var stockHere = Ui.Label($"{Ui.Qty(m.Stock)} {gd.Unit}", 13, UiTheme.InkSoft);
            price.HorizontalAlignment = multiple.HorizontalAlignment = stockHere.HorizontalAlignment = HorizontalAlignment.Right;
            grid.AddChild(price);
            grid.AddChild(multiple);
            grid.AddChild(stockHere);
        }
        col.AddChild(grid);
        col.AddChild(Ui.Row(Ui.Button("Open in the Price-Current", () => ShowPriceBook(goodId)), CompendiumLink("goods:" + goodId, "About this good in the Compendium")));
        return col;
    }

    private bool _followGoodChain;
    private string? _goodWork, _goodWorkKind;
    private string? _otherTradesForGood;

    /// <summary>Index the actual method recipes. Two methods at the same works may use different raw materials.</summary>
    private void AddGoodTrades(VBoxContainer into, int good)
    {
        var g = _game!;
        var d = g.Data;
        var gd = d.Goods[good];
        var states = (g.Snap.Technologies ?? Array.Empty<TechnologySnapshot>()).ToDictionary(t => t.Id);
        int accessYear = g.Snap.Year + EarlyYears();
        var trades = Ui.Column(5);
        var detail = Ui.Column(6);
        var methods = d.Technology.Methods;
        bool Available(IRGuild.Sim.Tech.Method m) =>
            !m.BackgroundOnly && (states.TryGetValue(m.Id, out var state)
                ? !state.Obsolete && (state.Available || state.FromYear <= accessYear)
                : g.WorksAvailable(d.BuildingTypes[m.BuildingType]));

        void Populate()
        {
            Ui.Clear(trades);
            Ui.Clear(detail);
            detail.Visible = false;
            bool hasOther = false;
            foreach (bool making in new[] { true, false })
            {
                long Amount(IRGuild.Sim.Data.Recipe recipe) =>
                    (making ? recipe.Outputs : recipe.Inputs).Where(q => q.Good == good).Sum(q => q.Quantity);
                var matching = methods.Where(m => Amount(d.Recipes[m.Recipe]) > 0)
                    .GroupBy(m => m.BuildingType).OrderBy(group => d.BuildingTypes[group.Key].Name).ToList();
                string direction = making ? "Produced by" : "Used by";
                var caption = Ui.Caps(direction);
                caption.CustomMinimumSize = new Vector2(136, 0);
                caption.SizeFlagsVertical = SizeFlags.ShrinkCenter;
                var flow = new HFlowContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
                flow.AddThemeConstantOverride("h_separation", 8);
                flow.AddThemeConstantOverride("v_separation", 4);
                trades.AddChild(Ui.Row(caption, flow));
                int later = 0;
                foreach (var match in matching)
                {
                    var type = d.BuildingTypes[match.Key];
                    var works = g.Snap.Buildings.Where(b => b.Type == type.Id && Amount(WorksRecipe(b)) > 0).ToList();
                    bool current = match.Any(Available) || works.Count > 0;
                    if (!current)
                    {
                        hasOther = true;
                        if (_otherTradesForGood != gd.Id) { later++; continue; }
                    }
                    string key = gd.Id + "/" + type.Id;
                    bool open = _goodWork == key && _goodWorkKind == direction;
                    var label = type.Name;
                    if (!current) label += match.Min(m => m.FromYear) > accessYear ? $" · {match.Min(m => m.FromYear)}" : " · unavailable";
                    var button = Ui.Button(label + (open ? " ▾" : " ›"), () =>
                    {
                        _goodWork = open ? null : key;
                        _goodWorkKind = direction;
                        Populate();
                    }, $"{type.Name} · methods, quantities and your works");
                    button.ToggleMode = true;
                    button.SetPressedNoSignal(open);
                    button.Icon = CityView.Icon(type.Id);
                    button.AddThemeConstantOverride("icon_max_width", 34);
                    button.AddThemeFontSizeOverride("font_size", Ui.Scale(13));
                    flow.AddChild(button);
                    if (!open) continue;

                    var page = Ui.Column(6);
                    var panel = new PanelContainer();
                    panel.AddThemeStyleboxOverride("panel", UiTheme.Box(Palette.PaperLight, UiTheme.Rule, 1, 1, 14, 9));
                    panel.AddChild(page);
                    detail.AddChild(panel);
                    detail.Visible = true;
                    page.AddChild(Ui.Row(Ui.Heading(type.Name), Ui.Label($"{works.Count} built  ·  {works.Count(w => w.Firm == g.Me)} yours", 13, UiTheme.InkSoft, true),
                        Ui.Caps((making ? "Output" : "Input") + " per batch")));
                    foreach (var m in match.OrderByDescending(Available).ThenBy(m => m.FromYear))
                    {
                        var recipe = d.Recipes[m.Recipe];
                        var row = Ui.Row();
                        string state = m.BackgroundOnly ? "Background industry" : Available(m) ? "" :
                            states.GetValueOrDefault(m.Id)?.Obsolete == true ? "Obsolete" : $"From {m.FromYear}";
                        var name = Ui.Label(m.Name, 14, UiTheme.Ink, true);
                        row.AddChild(name);
                        if (m.HistoryId is { } id && ArtsData.Load().Get(id) != null)
                            row.AddChild(CompendiumLink("arts:" + id, "Method"));
                        var other = (making ? recipe.Inputs : recipe.Outputs).Select(q => d.Goods[q.Good].Name.ToLowerInvariant());
                        string chain = string.Join(", ", other);
                        row.AddChild(Ui.Label(chain == "" ? "" : (making ? "From " : "Makes ") + chain, 13, UiTheme.InkSoft, true));
                        if (state != "") row.AddChild(Ui.Italic(state, 13));
                        row.AddChild(Ui.Label($"{Ui.Qty(Amount(recipe))} {gd.Unit}", 14, Palette.Prussian));
                        page.AddChild(row);
                    }
                    var mine = works.Where(w => w.Firm == g.Me).ToList();
                    if (mine.Count > 0)
                    {
                        var links = new HFlowContainer();
                        foreach (var w in mine)
                            links.AddChild(InfoLink("works", "w" + w.Id.ToString(CultureInfo.InvariantCulture), $"{g.City(w.City).Name} · {w.Plot}"));
                        page.AddChild(links);
                    }
                }
                if (flow.GetChildCount() == 0)
                    flow.AddChild(Ui.Italic(later > 0 ? "None available yet" : making ? "No producing works" : "No industrial users", 13));
                if (later > 0) flow.AddChild(Ui.Button($"+ {later} more", () => { _otherTradesForGood = gd.Id; Populate(); }, "Include later and unavailable works"));
            }
            if (hasOther && _otherTradesForGood == gd.Id)
            {
                var less = Ui.Button("Hide unavailable works", () => { _otherTradesForGood = null; Populate(); });
                less.Flat = true;
                less.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
                trades.AddChild(less);
            }
        }
        Populate();
        into.AddChild(trades);
        into.AddChild(detail);
    }

    // Each branch touches the selected good exactly once. Its other end is an actual
    // recipe input or output. Sibling goods have no trade with one another implied.
    private Control GoodTree(int focus, List<int> inputs, List<int> outputs)
    {
        var tree = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        tree.AddThemeConstantOverride("separation", 0);

        Control Card(int good)
        {
            var stage = ChainStageFor(good, good == focus);
            var paper = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter };
            paper.AddThemeStyleboxOverride("panel", UiTheme.Box(stage.Highlight ? BookBand : Palette.PaperLight,
                stage.Highlight ? Palette.Prussian : UiTheme.Rule, stage.Highlight ? 2 : 1, 1, 9, 6));
            var icon = new TextureRect { Texture = Kit.GoodIcon(stage.Good), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, CustomMinimumSize = new Vector2(42, 42),
                SizeFlagsVertical = SizeFlags.ShrinkCenter };
            var lines = Ui.Column(2);
            var title = Ui.Button(stage.Name + (stage.Highlight ? "" : " ›"), () =>
            {
                if (stage.Highlight) ShowPriceBook(stage.Good);
                else { _followGoodChain = true; OpenInfo("goods", stage.Good); }
            }, stage.Highlight ? "Open the Price-Current" : "Trace the supply chain for " + stage.Name);
            title.Flat = true;
            title.Alignment = HorizontalAlignment.Left;
            title.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            title.AddThemeFontSizeOverride("font_size", Ui.Scale(15));
            title.AddThemeColorOverride("font_color", Palette.Prussian);
            title.AddThemeStyleboxOverride("normal", new StyleBoxEmpty());
            title.AddThemeStyleboxOverride("hover", UiTheme.Box(BookBand, Palette.Prussian, 0, 0, 0, 0));
            title.AddThemeStyleboxOverride("pressed", UiTheme.Box(UiTheme.ParchmentDark, Palette.Prussian, 0, 0, 0, 0));
            lines.AddChild(title);
            lines.AddChild(Ui.Label(stage.Price, 13, UiTheme.Ink, true));
            lines.AddChild(Ui.Italic(stage.Note, 12, UiTheme.InkSoft, true));
            paper.AddChild(Ui.Row(icon, lines));
            return paper;
        }

        void Branch(List<int> goods, bool inbound)
        {
            if (goods.Count == 0) return;
            var stack = Ui.Column(8);
            stack.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            var fork = new Control { CustomMinimumSize = new Vector2(48, 0), MouseFilter = MouseFilterEnum.Ignore };
            var nodes = goods.Select(Card).ToArray();
            foreach (var node in nodes)
            {
                stack.AddChild(node);
                node.ItemRectChanged += fork.QueueRedraw;
            }
            stack.ItemRectChanged += fork.QueueRedraw;
            fork.Draw += () =>
            {
                float center = fork.Size.Y / 2, mid = fork.Size.X / 2;
                float Y(Control node) => stack.Position.Y + node.Position.Y + node.Size.Y / 2;
                void Bar(float x1, float y1, float x2, float y2) =>
                    fork.DrawLine(new Vector2(x1, y1), new Vector2(x2, y2), Palette.Prussian, 1.6f, true);
                void Arrow(float y)
                {
                    Bar(fork.Size.X - 9, y - 4, fork.Size.X - 2, y);
                    Bar(fork.Size.X - 9, y + 4, fork.Size.X - 2, y);
                }
                Bar(mid, Math.Min(center, Y(nodes[0])), mid, Math.Max(center, Y(nodes[^1])));
                Bar(inbound ? mid : 0, center, inbound ? fork.Size.X - 2 : mid, center);
                if (inbound) Arrow(center);
                foreach (var node in nodes)
                {
                    float y = Y(node);
                    Bar(inbound ? 0 : mid, y, inbound ? mid : fork.Size.X - 2, y);
                    if (!inbound) Arrow(y);
                }
            };
            if (inbound) { tree.AddChild(stack); tree.AddChild(fork); }
            else { tree.AddChild(fork); tree.AddChild(stack); }
        }
        Branch(inputs, true);
        tree.AddChild(Card(focus));
        Branch(outputs, false);
        return tree;
    }

    /// <summary>One stage of the supply tree: name, national price, your capacity (or how you get it).</summary>
    private ChainStage ChainStageFor(int good, bool focus)
    {
        var g = _game!;
        var gd = g.Data.Goods[good];
        var hist = NationalPrice(gd.Id);
        string price = Ui.UnitPrice(hist.Count > 0 ? hist[^1] : gd.BasePriceFarthings, gd);
        var works = g.Snap.Buildings.Where(b => b.Firm == g.Me && WorksRecipe(b).Outputs.Any(o => o.Good == good)).ToList();
        string note = "No works of your own";
        if (works.Count > 0)
        {
            long perWeek = works.Sum(b => WorksRecipe(b).Outputs.First(o => o.Good == good).Quantity * StaffedCapacity(b, b.StaffPercent)) / GameClock.WeeksPerMonth;
            note = $"Your capacity  {Ui.Qty(perWeek)} {gd.Unit}/wk";
        }
        return new ChainStage(gd.Id, gd.Name, price, note, focus);
    }

    // Estimate the effect of the announced trends in isolation.
    // Treat relative demand / supply growth as a proxy for the target / stock ratio.
    private Control PriceOutlook(string goodId, long posted, int month, List<TrendSnapshot> announced)
    {
        var g = _game!;
        var gd = g.Good(goodId);
        var eco = g.Data.Economy;
        double eta = (double)eco.PriceFlexibility.ToDecimal();
        long lot = Ui.Lot(gd);
        double price = posted * lot / (double)Money.FarthingsPerPound;
        double floor = Math.Max(1, eco.PriceFloorFactor.MulRound(gd.BasePriceFarthings)) * lot / (double)Money.FarthingsPerPound;
        double ceiling = eco.PriceCeilingFactor.MulRound(gd.BasePriceFarthings) * lot / (double)Money.FarthingsPerPound;
        double Estimate(double pressure) => Math.Clamp(price * Math.Exp(eta * pressure), floor, ceiling);
        var trends = announced.Where(t => t.StartYear * 12 < month + 120).ToArray();
        var curve = new List<double?>();
        var low = new List<double>();
        var high = new List<double>();
        var supply = new List<double>();
        var demand = new List<double>();
        for (int i = 0; i <= 120; i++)
        {
            double s = 0, d = 0, variance = 0;
            foreach (var t in trends)
            {
                // Each year's rate is drawn once and applied in monthly steps.
                // Both the first and last calendar year of a trend count.
                int start = Math.Max(month, t.StartYear * 12);
                int end = Math.Min(month + i, (t.EndYear + 1) * 12);
                if (end <= start) continue;
                double growth = (end - start) * Math.Log(1 + t.MeanPermille / 12000.0);
                if (t.Kind == "supply") s += growth; else d += growth;
                for (int a = start, b; a < end; a = b)
                {
                    b = Math.Min(end, (a / 12 + 1) * 12);
                    variance += Math.Pow((b - a) * t.SdPermille / (12000.0 + t.MeanPermille), 2);
                }
            }
            double spread = Math.Sqrt(variance);
            supply.Add(Math.Exp(s) - 1);
            demand.Add(Math.Exp(d) - 1);
            curve.Add(Estimate(d - s));
            low.Add(Estimate(d - s - spread));
            high.Add(Estimate(d - s + spread));
        }

        string Format(double v) => Ui.Money((long)Math.Round(v * Money.FarthingsPerPound));
        string Change(double v) => Math.Abs(v) < .0005 ? "0%" : v.ToString("+0.0%;−0.0%", CultureInfo.InvariantCulture);
        string Year(int i) => ((month + i) / 12).ToString(CultureInfo.InvariantCulture);
        bool hasBand = high[^1] > low[^1];
        string note = trends.Length == 0 ? "No announced trends · flat reference" :
            hasBand ? "Dashed estimate · shaded range" : "Announced trends only";
        var panel = Ui.Column(5);
        panel.AddChild(new FieldHead("Estimated price", $"per {Ui.PerUnit(gd)} · {note}"));
        var graph = new BandChart
        {
            SizeFlagsStretchRatio = 1.6f, MinMock = new Vector2(0, 198),
            Format = Format, TodaySuffix = trends.Length == 0 ? " reference" : " est.",
            XLabels = Enumerable.Range(0, 121).Select(i => i == 0 ? "Today" : i % 24 == 0 ? Year(i) : null).ToArray(),
            MouseFilter = MouseFilterEnum.Pass, MinimumSpan = Math.Max(.01, price * .08)
        };
        graph.Series.Add(new ChartSeries("Estimate", curve, g.Sectors.Ink(gd.Sector), Kit.Dash.Dashed, 2.8f));
        if (hasBand) { graph.BandLow = low; graph.BandHigh = high; }
        graph.TooltipText = "The posted national price adjusted for announced demand growth relative to supply. "
            + "The range uses reported annual variation. New works, trade, policy and shocks can move prices outside it.";

        var grid = new GridContainer { Columns = 4, SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ShrinkCenter };
        grid.AddThemeConstantOverride("h_separation", 12);
        grid.AddThemeConstantOverride("v_separation", 9);
        void Row(string name, string start, string mid, string end, Color ink, int size = 15)
        {
            var label = Ui.Label(name, size, UiTheme.InkSoft);
            grid.AddChild(label);
            foreach (var value in new[] { start, mid, end })
            {
                var val = Ui.Label(value, size, ink);
                val.HorizontalAlignment = HorizontalAlignment.Right;
                val.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                grid.AddChild(val);
            }
        }
        Row("", "TODAY", Year(60), Year(120), UiTheme.InkSoft, 12);
        Row("Price", Format(price), Format(curve[60]!.Value), Format(curve[120]!.Value), Palette.Prussian, 17);
        Row("Supply", "—", Change(supply[60]), Change(supply[120]), UiTheme.Ink);
        Row("Demand", "—", Change(demand[60]), Change(demand[120]), UiTheme.Ink);
        var figures = Ui.Column(7);
        figures.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        figures.AddChild(grid);
        figures.TooltipText = "Cumulative change from today, based on announced supply and demand trends.";
        if (hasBand)
        {
            figures.AddChild(Ui.Rule());
            figures.AddChild(Ui.Row(Ui.Label($"{Year(120)} range", 14, UiTheme.InkSoft, true),
                Ui.Label($"{Format(low[^1])} – {Format(high[^1])}", 15, Palette.Prussian)));
        }
        var row = Ui.Row(graph, figures);
        row.AddThemeConstantOverride("separation", 26);
        panel.AddChild(row);
        return panel;
    }
}
