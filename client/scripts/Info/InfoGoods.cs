using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using IRGuild.Sim;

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
        foreach (var cat in g.Data.Goods.GroupBy(x => x.Category))
        {
            list.AddChild(Ui.Label(CategoryName(cat.Key).ToUpperInvariant(), 12, UiTheme.InkSoft));
            foreach (var gd in cat)
            {
                var hist = NationalPrice(gd.Id);
                if (hist.Count == 0) continue;
                long now = hist[^1];
                long? yearAgo = hist.Count > 12 ? hist[^13] : null;
                var (sup, dem) = TrendDirection(gd.Id);
                list.AddChild(InfoRow(gd.Id, GoodIcon(gd.Id), gd.Name, "per " + gd.Unit, new (string, Color?)[]
                {
                    (Ui.Money(now), null),
                    (yearAgo is long y && y > 0 ? ChangeText(now, y) : "–", null),
                    (TrendGlyph(sup, dem), null),
                }, widths));
            }
        }
        if (_infoRow == null || !g.Data.Goods.Any(x => x.Id == _infoRow))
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
        var series = g.Snap.Cities.Where(c => g.Market(c.Id, good).HasMarket && g.PriceHistory.ContainsKey(c.Id + "/" + good))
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

    private static readonly Color BookBand = new("e6dcc4"), CardPaper = new("f7f1e3"), Vermilion = new("b5432f");

    /// <summary>A bordered card in the mock's paper style; dashed is drawn as a lighter border.</summary>
    private static PanelContainer InfoCard(Control content, bool strong = false, bool faint = false)
    {
        var p = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        p.AddThemeStyleboxOverride("panel", UiTheme.Box(faint ? UiTheme.Parchment : CardPaper, strong ? UiTheme.Ink : UiTheme.Rule, strong ? 2 : 1, 0, 14, 10));
        p.AddChild(content);
        return p;
    }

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
        var head = Ui.Row();
        head.AddThemeConstantOverride("separation", 18);
        head.AddChild(Ui.Label(gd.Name, 34, UiTheme.Ink));
        if (GoodIcon(goodId) is { } icon)
            head.AddChild(new TextureRect { Texture = icon, CustomMinimumSize = new Vector2(52, 52), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, SizeFlagsVertical = SizeFlags.ShrinkCenter });
        var price = Ui.Row(Ui.Label(Ui.Money(now * Ui.Lot(gd)), 30, UiTheme.Ink), Ui.Label("per " + Ui.PerUnit(gd), 16, UiTheme.InkSoft));
        price.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        head.AddChild(price);
        if (hist.Count > 12 && hist[^13] > 0)
        {
            double ch = (now - hist[^13]) / (double)hist[^13];
            var chl = Ui.Label((ch >= 0 ? "▲ " : "▼ ") + Math.Abs(ch).ToString("0%", CultureInfo.InvariantCulture) + " on the year", 16, UiTheme.Ink);
            chl.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            head.AddChild(chl);
        }
        var stampText = Ui.Column(0);
        stampText.AddChild(Ui.Label("PRICE-CURRENT POSTED", 13, Vermilion));
        stampText.AddChild(Ui.Label($"1 {Ui.MonthName(g.Snap.Month).ToUpperInvariant()} {g.Snap.Year}", 11, Vermilion));
        var stamp = new PanelContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter, RotationDegrees = -2 };
        stamp.AddThemeStyleboxOverride("panel", UiTheme.Box(new Color(0, 0, 0, 0), Vermilion, 2, 0, 10, 4));
        stamp.AddChild(stampText);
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
        var split = Ui.Row();
        split.AddThemeConstantOverride("separation", 28);
        var leftCol = Ui.Column(8);
        leftCol.SizeFlagsStretchRatio = 1.55f;
        var rightCol = Ui.Column(8);
        split.AddChild(leftCol);
        split.AddChild(rightCol);
        col.AddChild(split);

        leftCol.AddChild(Heading2("Price, ten years", "monthly · lines show the dearest and cheapest tenth of towns"));
        var chart = new PriceChart { SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 260), Title = $"{gd.Name}, per {Ui.PerUnit(gd)}",
            Format = v => Ui.Money(v * Ui.Lot(gd)), FromZero = false };
        var towns = g.Snap.Cities.Where(c => g.Market(c.Id, goodId).HasMarket && g.PriceHistory.ContainsKey(c.Id + "/" + goodId)).ToList();
        if (towns.Count > 0)
        {
            int n = towns.Min(c => g.PriceHistory[c.Id + "/" + goodId].Count);
            var p10 = new List<long>(n); var p90 = new List<long>(n);
            for (int i = 0; i < n; i++)
            {
                var vals = towns.Select(c => { var h = g.PriceHistory[c.Id + "/" + goodId]; return h[h.Count - n + i]; }).OrderBy(v => v).ToList();
                p10.Add(vals[(int)Math.Floor(0.1 * (vals.Count - 1))]);
                p90.Add(vals[(int)Math.Ceiling(0.9 * (vals.Count - 1))]);
            }
            chart.Series.Add(("P90", new Color("9fb7b5"), p90));
            chart.Series.Add(("Mean", UiTheme.Canal, hist));
            chart.Series.Add(("P10", new Color("9fb7b5"), p10));
        }
        leftCol.AddChild(chart);

        rightCol.AddChild(Heading2("Secular trends", "moving the base"));
        var trends = g.Snap.Trends.Where(t => t.Good == goodId && t.Announced && g.Snap.Year <= t.EndYear).OrderBy(t => t.StartYear).ToList();
        foreach (var t in trends)
        {
            bool confirmed = t.Active;
            var row = Ui.Row();
            row.AddThemeConstantOverride("separation", 12);
            row.AddChild(Ui.Label(t.MeanPermille > 0 ? "▲" : t.MeanPermille < 0 ? "▼" : "◆", 16, UiTheme.Good));
            var name = Ui.Column(0);
            name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            name.AddChild(Ui.Label(t.Name, 17, UiTheme.Ink, true));
            name.AddChild(Ui.Label(confirmed ? $"{t.Kind} · in effect since {t.StartYear} · CONFIRMED" : $"{t.Kind} · likely from {t.StartYear} to {t.EndYear} · reported in the trade",
                13, UiTheme.InkSoft, true));
            row.AddChild(name);
            var fig = Ui.Label(PctSigned(PerDecade(t.MeanPermille)) + "/dec", 16, UiTheme.Ink);
            fig.TooltipText = $"Mean {Permille(t.MeanPermille)} a year, give or take {Permille(t.SdPermille)}" + (t.Active ? $"; this year {Permille(t.ThisYearPermille)}" : "") + $". Runs to {t.EndYear}.";
            fig.MouseFilter = MouseFilterEnum.Pass;
            row.AddChild(fig);
            row.TooltipText = t.Notes;
            rightCol.AddChild(InfoCard(row, strong: confirmed));
        }
        if (trends.Count == 0) rightCol.AddChild(Ui.Label("No trend is reported to be moving this good.", 14, UiTheme.InkSoft, true));
        var locked = Ui.Column(0);
        locked.AddChild(Ui.Label("🔒  More trends unknown", 16, UiTheme.InkSoft));
        locked.AddChild(Ui.Label("Revealed when the trade reports them, usually a few years before they bite.", 13, UiTheme.InkSoft, true));
        rightCol.AddChild(InfoCard(locked, faint: true));

        // ── Outlook: dated changes from the known trends and the carriers, then what lies beyond.
        col.AddChild(Heading2("Outlook", "what is known to be coming · confirmed and likely"));
        var outlook = Ui.Column(4);
        var dated = new List<(int year, string text, bool likely)>();
        foreach (var t in trends)
        {
            if (!t.Active && t.StartYear > g.Snap.Year) dated.Add((t.StartYear, $"{t.Name} begins: {t.Kind} {PctSigned(PerDecade(t.MeanPermille))}/dec", true));
            if (t.EndYear > g.Snap.Year) dated.Add((t.EndYear, $"{t.Name} runs out", !t.Active));
        }
        foreach (var l in (g.Snap.Links ?? Array.Empty<LinkSnapshot>()).Where(l => l.NextEraYear is int y && y > g.Snap.Year && y <= g.Snap.Year + 15)
                     .Where(l => towns.Any(c => c.Id == l.CityA) && towns.Any(c => c.Id == l.CityB)).OrderBy(l => l.NextEraYear).Take(3))
                dated.Add((l.NextEraYear!.Value, $"{g.City(l.CityA).Name}–{g.City(l.CityB).Name}: {ModeName(l.NextEraMode ?? l.Mode).ToLowerInvariant()} expected", true));
        var (sMean, sLo, sHi) = Project(trends.Where(t => t.Kind == "supply"), g.Snap.Year, 10);
        var (dMean, dLo, dHi) = Project(trends.Where(t => t.Kind == "demand"), g.Snap.Year, 10);
        string F(double x) => "×" + x.ToString("0.00", CultureInfo.InvariantCulture);
        outlook.AddChild(Ui.Label($"Today, {g.Snap.Year}: supply {F(supLevel / 1000.0)}, demand {F(demLevel / 1000.0)} of their 1770 base.", 14, Vermilion, true));
        foreach (var (year, text, likely) in dated.OrderBy(x => x.year).Take(8))
            outlook.AddChild(Ui.Label($"{year}  ·  {text}  ·  {(likely ? "likely" : "confirmed")}", 15, UiTheme.Ink, true));
        outlook.AddChild(Ui.Label($"By {g.Snap.Year + 10}, if the known trends run at their means: supply {F(sMean)} (likely {F(sLo)}–{F(sHi)}), demand {F(dMean)} (likely {F(dLo)}–{F(dHi)}); "
            + (dMean / sMean > 1.05 ? "pressure on price upward." : dMean / sMean < 0.95 ? "pressure on price downward." : "little pressure on price either way."), 14, UiTheme.Ink, true));
        int horizon = dated.Where(x => x.year <= g.Snap.Year + 15).Select(x => x.year).DefaultIfEmpty(g.Snap.Year + 1).Max();
        outlook.AddChild(Ui.Label($"After {horizon}: beyond your intelligence. Population, wars, Acts and your rivals' building move prices too.", 14, UiTheme.InkSoft, true));
        var ob = new PanelContainer();
        ob.AddThemeStyleboxOverride("panel", UiTheme.Box(BookBand, UiTheme.Rule, 1, 0, 16, 12));
        ob.AddChild(outlook);
        col.AddChild(ob);

        // ── Supply chain: inputs → this good → what it goes into, with your capacity at each stage.
        col.AddChild(Heading2("Supply chain", "your capacity at each stage"));
        var makers = d.BuildingTypes.Where(bt => d.Recipes[bt.Recipe].Outputs.Any(o => o.Good == gi)).ToList();
        var users = d.BuildingTypes.Where(bt => d.Recipes[bt.Recipe].Inputs.Any(o => o.Good == gi)).ToList();
        var upstream = makers.SelectMany(bt => d.Recipes[bt.Recipe].Inputs.Select(i => i.Good)).Distinct().Take(2).ToList();
        var downstream = users.SelectMany(bt => d.Recipes[bt.Recipe].Outputs.Select(o => o.Good)).Where(x => x != gi).Distinct().Take(2).ToList();
        var chain = Ui.Row();
        chain.AddThemeConstantOverride("separation", 14);
        bool first = true;
        foreach (var stage in upstream.Concat(new[] { gi }).Concat(downstream))
        {
            if (!first) { var arrow = Ui.Label("→", 26, UiTheme.Ink); arrow.SizeFlagsVertical = SizeFlags.ShrinkCenter; chain.AddChild(arrow); }
            first = false;
            chain.AddChild(ChainCard(stage, stage == gi));
        }
        col.AddChild(chain);

        // ── Where it trades (every town, the one grid on the page).
        col.AddChild(Heading2("Where it trades", "price now · × normal · stock held"));
        var grid = new GridContainer { Columns = 8 };
        grid.AddThemeConstantOverride("h_separation", 22);
        foreach (var c in g.Snap.Cities.Where(c => g.Market(c.Id, goodId).HasMarket).OrderBy(c => g.Market(c.Id, goodId).PriceFarthings))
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

    private static Control Heading2(string title, string gloss)
    {
        var row = Ui.Row(Ui.Label(title.ToUpperInvariant(), 14, UiTheme.Ink), Ui.Label(gloss.ToUpperInvariant(), 12, UiTheme.InkSoft));
        row.AddThemeConstantOverride("separation", 12);
        return row;
    }

    /// <summary>One stage of the supply-chain strip: token, name, price, your capacity (or how you get it).</summary>
    private Control ChainCard(int good, bool focus)
    {
        var g = _game!;
        var d = g.Data;
        var gd = d.Goods[good];
        var row = Ui.Row();
        row.AddThemeConstantOverride("separation", 12);
        if (GoodIcon(gd.Id) is { } icon)
            row.AddChild(new TextureRect { Texture = icon, CustomMinimumSize = new Vector2(48, 48), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, SizeFlagsVertical = SizeFlags.ShrinkCenter });
        var c = Ui.Column(0);
        c.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        c.AddChild(Ui.Label(gd.Name, 17, UiTheme.Ink, true));
        var hist = NationalPrice(gd.Id);
        c.AddChild(Ui.Label(Ui.UnitPrice(hist.Count > 0 ? hist[^1] : gd.BasePriceFarthings, gd), 14, UiTheme.Ink));
        var works = g.Snap.Buildings.Where(b => b.Firm == g.Me && WorksRecipe(b).Outputs.Any(o => o.Good == good)).ToList();
        if (works.Count == 0) c.AddChild(Ui.Label("You buy on the market; no own supply", 13, UiTheme.InkSoft, true));
        else
        {
            long perWeek = works.Sum(b => WorksRecipe(b).Outputs.First(o => o.Good == good).Quantity * b.CapacityPerMonth) / 4;
            c.AddChild(Ui.Label($"Your capacity {Ui.Qty(perWeek)} {gd.Unit}/wk · " + string.Join(", ", works.GroupBy(b => b.Type).Select(x => $"{x.Count()} {BuildingName(x.Key)}")), 13, UiTheme.InkSoft, true));
        }
        var card = InfoCard(row, strong: focus);
        row.AddChild(c);
        card.MouseDefaultCursorShape = CursorShape.PointingHand;
        if (!focus) card.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) { _infoRow = gd.Id; ShowInfo(); } };
        return card;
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
