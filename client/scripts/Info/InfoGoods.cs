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
        string sel = _infoRow != null && g.Data.Goods.Any(x => x.Id == _infoRow) ? _infoRow : g.Data.Goods[0].Id;
        _infoRow = sel;
        return GoodFolio(sel);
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

    private Control GoodFolio(string goodId)
    {
        var g = _game!;
        var d = g.Data;
        var gd = g.Good(goodId);
        int gi = d.GoodIndex(goodId);
        var col = Ui.Column(12);
        var hist = NationalPrice(goodId);
        long now = hist.Count > 0 ? hist[^1] : gd.BasePriceFarthings;

        var head = Ui.Row();
        if (GoodIcon(goodId) is { } icon)
            head.AddChild(new TextureRect { Texture = icon, CustomMinimumSize = new Vector2(56, 56), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, SizeFlagsVertical = SizeFlags.ShrinkCenter });
        var ht = Ui.Column(0);
        ht.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        InfoTitle(ht, "GOOD · " + CategoryName(gd.Category).ToUpperInvariant(), gd.Name);
        head.AddChild(ht);
        col.AddChild(head);
        col.AddChild(InfoFigures(
            ("Mean price", $"{Ui.Money(now)} /{gd.Unit}", null),
            ("On the year", hist.Count > 12 && hist[^13] > 0 ? ChangeText(now, hist[^13]) : "–", null),
            ("Normal price", Ui.Money(gd.BasePriceFarthings), null)));
        col.AddChild(CompendiumLink("goods:" + goodId, "About this good in the Compendium"));

        // ── National book: what the towns' merchants hold, the base flows, and your part.
        InfoSection(col, "National book", "stocks now; base flows per month at today's trend levels");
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
        col.AddChild(InfoNumbers(
            ("Held by merchants", $"{Ui.Qty(stock)} {gd.Unit}", "Stock on every town's market"),
            ("In your warehouses", $"{Ui.Qty(mine)} {gd.Unit}" + (stock + mine > 0 ? $" ({Permille(mine * 1000 / Math.Max(1, stock + mine))} of all held)" : ""), null),
            ("Base supply", $"{Ui.Qty(baseSupply * supLevel / 1000)} {gd.Unit} /mo", "Native output and background trades at the supply trend's level; prices and shocks move it month to month"),
            ("Household demand", $"{Ui.Qty(households * demLevel / 1000)} {gd.Unit} /mo", "Home towns' population at the demand trend's level, at the normal price"),
            ("Trades' demand", industryDemand > 0 ? $"{Ui.Qty(industryDemand)} {gd.Unit} /mo" : "–", "Background industries that use it as an input")));

        // ── Price, ten years: mean, cheapest and dearest town.
        InfoSection(col, "Price, ten years", "monthly · mean of the towns, with the cheapest and dearest");
        var chart = new PriceChart { SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 220), Title = gd.Name + ", per " + gd.Unit, Format = Ui.Money, FromZero = false };
        var towns = g.Snap.Cities.Where(c => g.Market(c.Id, goodId).HasMarket && g.PriceHistory.ContainsKey(c.Id + "/" + goodId)).ToList();
        if (towns.Count > 0)
        {
            int n = towns.Min(c => g.PriceHistory[c.Id + "/" + goodId].Count);
            var lo = new List<long>(n); var hi = new List<long>(n);
            for (int i = 0; i < n; i++)
            {
                var vals = towns.Select(c => { var h = g.PriceHistory[c.Id + "/" + goodId]; return h[h.Count - n + i]; }).ToList();
                lo.Add(vals.Min()); hi.Add(vals.Max());
            }
            chart.Series.Add(("Dearest", UiTheme.CityPalette[1 % UiTheme.CityPalette.Length], hi));
            chart.Series.Add(("Mean", UiTheme.Ink, hist));
            chart.Series.Add(("Cheapest", UiTheme.CityPalette[0], lo));
        }
        col.AddChild(chart);

        // ── Secular trends.
        InfoSection(col, "Secular trends", "moving the base · % per decade");
        var trends = g.Snap.Trends.Where(t => t.Good == goodId && t.Announced).OrderBy(t => t.StartYear).ToList();
        if (trends.Count == 0) col.AddChild(Ui.Label("No trend is known to be moving this good's supply or demand.", 14, UiTheme.InkSoft, true));
        foreach (var t in trends)
        {
            bool ended = g.Snap.Year > t.EndYear;
            string when = t.Active ? $"in effect since {t.StartYear}, expected to run to {t.EndYear}"
                : ended ? $"ran {t.StartYear}–{t.EndYear}" : $"expected from {t.StartYear} to {t.EndYear}";
            double dec = PerDecade(t.MeanPermille);
            var row = Ui.Row();
            var name = Ui.Column(0);
            name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            name.AddChild(Ui.Label((t.MeanPermille > 0 ? "▲ " : t.MeanPermille < 0 ? "▼ " : "◆ ") + t.Name, 16, ended ? UiTheme.InkSoft : UiTheme.Ink, true));
            name.AddChild(Ui.Label($"{t.Kind} · {when}" + (t.Active ? $" · this year {Permille(t.ThisYearPermille)}" : ""), 13, UiTheme.InkSoft, true));
            row.AddChild(name);
            var fig = Ui.Label(PctSigned(dec) + "/dec", 16, ended ? UiTheme.InkSoft : UiTheme.Ink);
            fig.TooltipText = $"Mean {Permille(t.MeanPermille)} a year, give or take {Permille(t.SdPermille)} from year to year.";
            fig.MouseFilter = MouseFilterEnum.Pass;
            fig.HorizontalAlignment = HorizontalAlignment.Right;
            row.AddChild(fig);
            row.TooltipText = t.Notes;
            col.AddChild(row);
        }
        if (trends.Count > 0 || g.Snap.Trends.Any(t => t.Good == goodId))
            col.AddChild(Ui.Label("Only trends already reported in the trade are shown. Others may come.", 13, UiTheme.InkSoft, true));

        // ── Outlook: where the announced trends take supply and demand over ten years, with their spread.
        InfoSection(col, "Outlook", $"to {g.Snap.Year + 10}, if the known trends run at their means");
        var (sMean, sLo, sHi) = Project(trends.Where(t => t.Kind == "supply"), g.Snap.Year, 10);
        var (dMean, dLo, dHi) = Project(trends.Where(t => t.Kind == "demand"), g.Snap.Year, 10);
        string F(double x) => "×" + x.ToString("0.00", CultureInfo.InvariantCulture);
        col.AddChild(InfoNumbers(
            ("Supply", $"{F(sMean)}  (likely {F(sLo)}–{F(sHi)})", "Product of the known supply trends over the next ten years; the range is one standard deviation either way"),
            ("Household demand", $"{F(dMean)}  (likely {F(dLo)}–{F(dHi)})", "Known demand trends only; population growth comes on top"),
            ("Pressure on price", dMean / sMean > 1.05 ? "upward" : dMean / sMean < 0.95 ? "downward" : "little either way",
                "Demand growth against supply growth. Population, wars, Acts and your rivals' building move prices as well.")));

        // ── Supply chain: who makes it, who uses it, your capacity at each stage.
        InfoSection(col, "Supply chain", "your capacity at each stage");
        foreach (var bt in d.BuildingTypes)
        {
            var r = d.Recipes[bt.Recipe];
            bool makes = r.Outputs.Any(o => o.Good == gi), uses = r.Inputs.Any(o => o.Good == gi);
            if (!makes && !uses) continue;
            string Part(IRGuild.Sim.Data.GoodQty q) => $"{Ui.Qty(q.Quantity * bt.BatchesPerMonth)} {d.Goods[q.Good].Unit} {d.Goods[q.Good].Name.ToLowerInvariant()}";
            string flow = (r.Inputs.Length == 0 ? "" : string.Join(" + ", r.Inputs.Select(Part)) + " → ") + string.Join(" + ", r.Outputs.Select(Part));
            var works = g.Snap.Buildings.Where(b => b.Firm == g.Me && b.Type == bt.Id).ToList();
            long q = (makes ? r.Outputs.First(o => o.Good == gi) : r.Inputs.First(o => o.Good == gi)).Quantity;
            string you = works.Count == 0 ? "none of yours"
                : $"yours: {works.Count}, {(makes ? "making" : "using")} up to {Ui.Qty(works.Sum(b => b.CapacityPerMonth) * q)} {gd.Unit}/mo";
            var line = Ui.Column(0);
            line.AddChild(Ui.Label((makes ? "Made by: " : "Used by: ") + bt.Name + " · " + you, 15, works.Count > 0 ? UiTheme.Ink : UiTheme.InkSoft, true));
            line.AddChild(Ui.Label("a month: " + flow, 13, UiTheme.InkSoft, true));
            col.AddChild(line);
        }
        var natives = d.Cities.Where(c => c.Endowments.Any(e => e.Good == gi && e.BaseOutputPerMonth > 0)).Select(c => c.Name).ToList();
        if (natives.Count > 0) col.AddChild(Ui.Label("Native output (farms, pits, fisheries): " + string.Join(", ", natives) + ".", 14, UiTheme.InkSoft, true));

        // ── Where it trades.
        InfoSection(col, "Where it trades", "price now, × normal");
        var grid = new GridContainer { Columns = 4 };
        grid.AddThemeConstantOverride("h_separation", 22);
        foreach (var c in g.Snap.Cities.Where(c => g.Market(c.Id, goodId).HasMarket).OrderBy(c => g.Market(c.Id, goodId).PriceFarthings))
        {
            var m = g.Market(c.Id, goodId);
            grid.AddChild(Ui.Label(c.Name + (c.Abroad ? $" ({c.Region})" : ""), 14));
            grid.AddChild(Ui.Label($"{Ui.Money(m.PriceFarthings)} /{gd.Unit}", 14));
            grid.AddChild(Ui.RelPrice(m.PriceFarthings, gd.BasePriceFarthings));
            grid.AddChild(Ui.Label($"{Ui.Qty(m.Stock)} held", 13, UiTheme.InkSoft));
        }
        col.AddChild(grid);
        var none = g.Snap.Cities.Where(c => !g.Market(c.Id, goodId).HasMarket).Select(c => c.Name).ToList();
        if (none.Count > 0) col.AddChild(Ui.Label("No market in " + string.Join(", ", none) + ".", 13, UiTheme.InkSoft, true));
        col.AddChild(Ui.Row(Ui.Button("Open in the Price-Current", () => ShowPriceBook(goodId))));
        return col;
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
