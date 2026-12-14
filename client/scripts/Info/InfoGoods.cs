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
        foreach (var cat in catalogue.Items.GroupBy(x => x.Category))
        {
            list.AddChild(Ui.Label(CategoryName(cat.Key).ToUpperInvariant(), 12, UiTheme.InkSoft));
            foreach (var gd in cat)
            {
                var hist = NationalPrice(gd.Id);
                long now = hist.Count == 0 ? 0 : hist[^1];
                long? yearAgo = hist.Count > 12 ? hist[^13] : null;
                var (sup, dem) = TrendDirection(gd.Id);
                list.AddChild(InfoRow(gd.Id, GoodIcon(gd.Id), gd.Name, "per " + gd.Unit, new (string, Color?)[]
                {
                    (hist.Count == 0 ? "No trade" : Ui.Money(now), hist.Count == 0 ? UiTheme.InkSoft : null),
                    (yearAgo is long y && y > 0 ? ChangeText(now, y) : "–", null),
                    (TrendGlyph(sup, dem), null),
                }, widths, link: "good:" + gd.Id));
            }
        }
        catalogue.AddToggle(list, ShowInfo);
        if (_infoRow == null || !g.Snap.Goods.Any(x => x.Id == _infoRow && x.Status != GoodStatus.NotYet))
        {
            _infoRow = null;
            var col = Ui.Column(12);
            InfoTitle(col, "GOODS", "Choose a good", "Each good has its own page: ten years of prices, the secular trends moving it, the outlook, its supply chain and where it trades.");
            return col;
        }
        return GoodFolio(_infoRow);
    }

    private static string CategoryName(string c) => c switch
    {
        "food" => "Food", "raw_material" => "Raw materials", "intermediate" => "Intermediate goods", "consumer" => "Consumer goods",
        "" => "Other", _ => char.ToUpperInvariant(c[0]) + c[1..].Replace('_', ' '),
    };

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

    private static double PerDecade(long permillePerYear) => Math.Pow(1 + permillePerYear / 1000.0, 10) - 1;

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
        var head = new HBoxContainer();
        head.AddThemeConstantOverride("separation", Kit.Px(20));
        head.AddChild(Kit.Label(gd.Name, Kit.Display, 46, Palette.Ink));
        head.AddChild(new TextureRect { Texture = Kit.GoodIcon(goodId), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, CustomMinimumSize = new Vector2(58, 58) * Kit.U, SizeFlagsVertical = SizeFlags.ShrinkCenter });
        var priceL = hist.Count == 0 ? Kit.Label("No trade", Kit.Sans, 24, Palette.InkSoft)
            : Kit.Label(Ui.Money(now * Ui.Lot(gd)), Kit.Sans, 34, Palette.Ink);
        priceL.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        head.AddChild(priceL);
        if (hist.Count > 0)
        {
            var perL = Kit.Label("per " + Ui.PerUnit(gd), Kit.Italic, 18, Palette.InkSoft);
            perL.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            head.AddChild(perL);
        }
        if (hist.Count > 12 && hist[^13] > 0)
        {
            var chl = Kit.Label(ChangeText(now, hist[^13]) + " on the year", Kit.Sans, 18, Palette.Ink);
            chl.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            head.AddChild(chl);
        }
        var stamp = new PostedStamp("Price-current posted", $"1 {Ui.MonthName(g.Snap.Month)} {g.Snap.Year}") { SizeFlagsVertical = SizeFlags.ShrinkCenter };
        head.AddChild(stamp);
        head.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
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
        var band = Ui.Row();
        band.AddThemeConstantOverride("separation", 26);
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
        band.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        band.AddChild(Ui.Label("A base moves only with the slow trends listed below.", 14, UiTheme.InkSoft));
        var bandBox = new PanelContainer();
        bandBox.AddThemeStyleboxOverride("panel", UiTheme.Box(BookBand, UiTheme.Rule, 1, 0, 14, 8));
        bandBox.AddChild(band);
        col.AddChild(bandBox);

        // ── Price, ten years (left) | Secular trends (right).
        var split = new HBoxContainer();
        split.AddThemeConstantOverride("separation", Kit.Px(36));
        var leftCol = new VBoxContainer { CustomMinimumSize = new Vector2(1040 * Kit.U, 0) };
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
        var chart = new BandChart { MinMock = new Vector2(1040, 252), Format = v => Ui.Money((long)Math.Round(v * 960)) };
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
            chart.Series.Add(new ChartSeries(gd.Name, mean, Palette.Prussian));
            foreach (var e in trends.Where(t => t.Active).Select(t => (idx: t.StartYear * 12 - firstMonth, t.Name)).Where(e => e.idx > 0 && e.idx < n).GroupBy(e => e.idx))
                chart.Events.Add(new ChartEvent(e.Key, e.Count() == 1 ? e.First().Name : $"{e.Count()} trends begin"));
        }
        leftCol.AddChild(chart);

        rightCol.AddChild(new FieldHead("Secular trends", "moving the base"));
        foreach (var t in trends.Take(4))
        {
            string rate = PctSigned(PerDecade(t.MeanPermille)) + "/dec";
            var card = t.Active
                ? new TrendCard(Certainty.Confirmed, t.Name, rate, $"{t.Kind} · in effect since {t.StartYear}", t.MeanPermille >= 0)
                : new TrendCard(Certainty.Likely, t.Name, rate, $"{t.Kind} · likely c.{t.StartYear}–{t.EndYear} · reported in the trade");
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
        long supLvl = supLevel, demLvl = demLevel;
        var (sMean, sLo, sHi) = Project(trends.Where(t => t.Kind == "supply"), g.Snap.Year, 10);
        var (dMean, dLo, dHi) = Project(trends.Where(t => t.Kind == "demand"), g.Snap.Year, 10);
        string F(double x) => "×" + x.ToString("0.00", CultureInfo.InvariantCulture);
        col.AddChild(Kit.Label($"Today supply stands at {F(supLvl / 1000.0)} and demand at {F(demLvl / 1000.0)} of their 1770 base. By {g.Snap.Year + 10}, if the known trends run at their means: "
            + $"supply {F(sMean)} (likely {F(sLo)}–{F(sHi)}), demand {F(dMean)} (likely {F(dLo)}–{F(dHi)}); "
            + (dMean / sMean > 1.05 ? "pressure on price upward." : dMean / sMean < 0.95 ? "pressure on price downward." : "little pressure on price either way."),
            Kit.Italic, 17, Palette.InkSoft, true));

        // ── Supply chain: inputs → this good → what it goes into, with your capacity at each stage.
        col.AddChild(new FieldHead("Supply chain", "your capacity at each stage"));
        var makers = d.BuildingTypes.Where(bt => d.Recipes[bt.Recipe].Outputs.Any(o => o.Good == gi)).ToList();
        var users = d.BuildingTypes.Where(bt => d.Recipes[bt.Recipe].Inputs.Any(o => o.Good == gi)).ToList();
        bool Exists(int good) => d.Goods[good].FromYear <= g.Snap.Year;
        var upstream = makers.SelectMany(bt => d.Recipes[bt.Recipe].Inputs.Select(i => i.Good)).Where(Exists).Distinct().Take(2).ToList();
        var downstream = users.SelectMany(bt => d.Recipes[bt.Recipe].Outputs.Select(o => o.Good)).Where(x => x != gi && Exists(x)).Distinct().Take(2).ToList();
        var strip = new ChainStrip(upstream.Concat(new[] { gi }).Concat(downstream).Select(s => ChainStageFor(s, s == gi)).ToList());
        strip.StageClicked += id => { if (id != goodId) { _infoRow = id; ShowInfo(); } };
        col.AddChild(strip);

        // ── Where it trades (every town, the one grid on the page).
        col.AddChild(new FieldHead("Where it trades", "price now · × normal · stock held"));
        var grid = new GridContainer { Columns = 8 };
        grid.AddThemeConstantOverride("h_separation", 22);
        foreach (var c in g.Snap.Cities.Where(c => g.Market(c.Id, goodId).Status == GoodStatus.Active).OrderBy(c => g.Market(c.Id, goodId).PriceFarthings))
        {
            var m = g.Market(c.Id, goodId);
            grid.AddChild(Ui.Label(c.Name + (c.Abroad ? $" ({c.Region})" : ""), 14));
            grid.AddChild(Ui.Label(Ui.UnitPrice(m.PriceFarthings, gd), 14));
            grid.AddChild(Ui.RelPrice(m.PriceFarthings, gd.BasePriceFarthings));
            grid.AddChild(Ui.Label($"{K(m.Stock)} held", 13, UiTheme.InkSoft));
        }
        col.AddChild(grid);
        col.AddChild(Ui.Row(Ui.Button("Open in the Price-Current", () => ShowPriceBook(goodId)), CompendiumLink("goods:" + goodId, "About this good in the Compendium")));
        return col;
    }

    /// <summary>One stage of the supply-chain strip: name, national price, your capacity (or how you get it).</summary>
    private ChainStage ChainStageFor(int good, bool focus)
    {
        var g = _game!;
        var gd = g.Data.Goods[good];
        var hist = NationalPrice(gd.Id);
        string price = hist.Count > 0 ? Ui.UnitPrice(hist[^1], gd) : "No trade";
        var works = g.Snap.Buildings.Where(b => b.Firm == g.Me && WorksRecipe(b).Outputs.Any(o => o.Good == good)).ToList();
        string note = "You buy on the market; no own supply";
        if (works.Count > 0)
        {
            long perWeek = works.Sum(b => WorksRecipe(b).Outputs.First(o => o.Good == good).Quantity * b.CapacityPerMonth) / 4;
            note = $"Your capacity {Ui.Qty(perWeek)} {gd.Unit}/wk · " + string.Join(", ", works.GroupBy(b => b.Type).Select(x => $"{x.Count()} {BuildingName(x.Key)}"));
        }
        return new ChainStage(gd.Id, gd.Name, price, note, focus);
    }

    /// <summary>Product of (1 + mean)^overlap over the trends' remaining years in [year, year+span], with a ±1 sd band in logs.</summary>
    private static (double mean, double lo, double hi) Project(IEnumerable<TrendSnapshot> trends, int year, int span)
    {
        double logMean = 0, logVar = 0;
        foreach (var t in trends)
        {
            int from = Math.Max(year, t.StartYear), to = Math.Min(year + span, t.EndYear);
            int yrs = to - from;
            if (yrs <= 0) continue;
            logMean += yrs * Math.Log(1 + t.MeanPermille / 1000.0);
            logVar += yrs * Math.Pow(t.SdPermille / 1000.0, 2);
        }
        double sd = Math.Sqrt(logVar);
        return (Math.Exp(logMean), Math.Exp(logMean - sd), Math.Exp(logMean + sd));
    }
}
