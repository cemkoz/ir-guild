using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using IRGuild.Sim;

namespace IRGuild.Client;

/// <summary>
/// Intelligence › Works: the full accounts of one of your works. Method and labour productivity (with the alternatives),
/// a unit-cost breakdown at today's prices against what the output fetches here and where your routes take it, profit
/// over time and return on capital, where every input comes from and where every output goes, running rate and stocks.
/// Figures are computed in the client from the snapshot and data, the way the sim computes them (FirmSystems.Buildings).
/// </summary>
public partial class Main
{
    public void OpenWorks(long buildingId) => OpenInfo("works", "w" + buildingId.ToString(CultureInfo.InvariantCulture));

    private Control InfoWorks(VBoxContainer list)
    {
        var g = _game!;
        var mine = g.Snap.Buildings.Where(b => b.Firm == g.Me).OrderBy(b => b.City, StringComparer.Ordinal).ThenBy(b => b.Id).ToList();
        var widths = new float[] { 110, 80 };
        list.AddChild(LedgerColumnHeads("YOUR WORKS", widths, "PROFIT / MO", "RUNNING"));
        if (mine.Count == 0)
        {
            list.AddChild(Ui.Label("None yet. Open a town on the map and build on a plot.", 14, UiTheme.InkSoft, true));
            return EmptyFolio("No works", "The full accounts of each of your mills, pits, forges and farms will be here.");
        }
        foreach (var (rows, b) in g.Sectors.Buildings(list, "info-works", mine, b => g.Sectors.Works(b.Type)))
        {
            int util = b.CapacityPerMonth > 0 ? (int)(100 * b.BatchesLastMonth / b.CapacityPerMonth) : 0;
            rows.AddChild(InfoRow("w" + b.Id.ToString(CultureInfo.InvariantCulture), CityView.Icon(b.Type), BuildingName(b.Type) + (b.Level > 1 ? $" (size {b.Level})" : ""),
                g.City(b.City).Name + (b.Status == "Working" ? "" : " · " + StatusText(b)),
                new (string, Color?)[] { (Signed(b.ProfitLastMonth), Ui.ProfitColor(b.ProfitLastMonth)), ($"{util}%", util < 50 ? UiTheme.Bad : null) }, widths, link: "arts:" + b.Type));
        }
        var sel = mine.FirstOrDefault(b => "w" + b.Id.ToString(CultureInfo.InvariantCulture) == _infoRow) ?? mine[0];
        _infoRow = "w" + sel.Id.ToString(CultureInfo.InvariantCulture);
        return WorksFolio(sel);
    }

    private Control WorksFolio(BuildingSnapshot b)
    {
        var g = _game!;
        var d = g.Data;
        var bt = d.BuildingTypes[d.BuildingTypeIndex(b.Type)];
        var tech = d.Technology;
        var method = tech is { Enabled: true } && b.Method != "" ? tech.Methods.FirstOrDefault(m => m.Id == b.Method) : null;
        var ms = g.Snap.Technologies?.FirstOrDefault(t => t.Id == b.Method);
        var recipe = d.Recipes[method?.Recipe ?? bt.Recipe];
        long batchesPerLevel = method?.BatchesPerLevel ?? bt.BatchesPerMonth;
        long capacity = batchesPerLevel * b.Level;
        long wageLevel = g.Snap.Wages?.Towns.FirstOrDefault(t => t.City == b.City)?.LevelPermille ?? 1000;
        long wagesBase = (method?.WagesPerLevel ?? bt.WagesPerMonthFarthings) * b.Level;
        long wages = wagesBase * wageLevel / 1000;
        long salary = b.Managed ? d.Economy.ManagerSalaryPerMonthFarthings : 0;
        bool patented = method != null && g.Snap.Year < method.PatentUntilYear;
        long running = method?.ConversionPerBatch ?? recipe.ConversionCostFarthings;
        long licence = patented ? method!.LicencePerBatch : 0;
        var p = g.Player;
        long agency = b.Managed ? p.AgencyLossPermille : 0;
        long Local(int good) => d.Cities[d.CityIndex(b.City)].HasMarket[good] ? g.Market(b.City, d.Goods[good].Id).PriceFarthings : d.Goods[good].BasePriceFarthings;

        var col = Ui.Column(12);
        var head = Ui.Row();
        head.AddChild(new TextureRect { Texture = CityView.Icon(b.Type), CustomMinimumSize = new Vector2(56, 56), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, SizeFlagsVertical = SizeFlags.ShrinkCenter });
        var ht = Ui.Column(0);
        ht.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        InfoTitle(ht, "WORKS · FULL ACCOUNTS", $"{bt.Name}, {g.City(b.City).Name}",
            $"Size {b.Level} · built {InfoDate(b.BuiltTick)} · plot {b.Plot}" + (b.Managed ? " · run by a hired manager" : " · run by the family"));
        head.AddChild(ht);
        col.AddChild(head);
        int util = capacity > 0 ? (int)(100 * b.BatchesLastMonth / capacity) : 0;
        col.AddChild(InfoFigures(
            ("Profit last month", Signed(b.ProfitLastMonth), Ui.ProfitColor(b.ProfitLastMonth)),
            ("Running", $"{util}%", util < 50 ? UiTheme.Bad : null),
            ("Status", b.Status == "Working" ? "Working" : StatusText(b), b.Status == "Working" ? null : UiTheme.Bad)));

        // ── 1. Method.
        InfoSection(col, "Method");
        if (method is null) col.AddChild(Ui.Label("Only one production method is available.", 14, UiTheme.InkSoft, true));
        else
        {
            col.AddChild(Ui.Label(method.Name + (ms?.Obsolete == true ? " (obsolete: the trade has moved on)" : ""), 17, UiTheme.Ink, true));
            col.AddChild(InfoNumbers(
                ("In use since", method.FromYear.ToString(CultureInfo.InvariantCulture), null),
                ("Labour productivity", "×" + ((double)method.LabourProductivity.ToDecimal()).ToString("0.00", CultureInfo.InvariantCulture), "Output per worker, against the type's first method"),
                ("Capacity", $"{Ui.Qty(capacity)} batches a month ({Ui.Qty(batchesPerLevel)} per size)", null),
                ("Wage bill", $"{Ui.Money(wages)} a month", $"Base {Ui.Money(wagesBase)} × the {g.City(b.City).Name} wage level {Permille(wageLevel)}"),
                ("Running cost", $"{Ui.Money(running)} a batch", "Fuel, repairs, materials other than inputs"),
                ("Patent licence", patented ? $"{Ui.Money(licence)} a batch until {method.PatentUntilYear}" : "none", null),
                ("Share of the trade", ms is null ? "–" : $"{Permille(ms.SharePermille)} of Britain's capacity uses it", null)));
            var alts = (g.Snap.Technologies ?? Array.Empty<TechnologySnapshot>())
                .Where(t => t.BuildingType == b.Type && t.Id != b.Method && !t.BackgroundOnly).OrderBy(t => t.FromYear).ToList();
            if (alts.Count > 0)
            {
                col.AddChild(Ui.Label("OTHER METHODS FOR THIS WORKS", 12, UiTheme.InkSoft));
                // The head of family's character scales re-equipping (Innovator cheaper, Old-fashioned dearer).
                var myFam = g.Snap.Families?.FirstOrDefault(f => f.Firm == g.Me);
                long retroPm = myFam?.RetrofitCostPermille ?? 1000;
                int early = myFam?.EarlyAccessYears ?? 0;
                foreach (var t in alts)
                {
                    var tm = tech!.Methods.FirstOrDefault(m => m.Id == t.Id);
                    string prod = tm is null ? "" : $"productivity ×{((double)tm.LabourProductivity.ToDecimal()).ToString("0.00", CultureInfo.InvariantCulture)} · ";
                    string state = !t.Available && t.FromYear > g.Snap.Year + early ? $"from {t.FromYear}" : t.Obsolete ? "obsolete" : t.Improves.Contains(b.Method) ? $"re-equip for {Ui.Money(t.RetrofitCostPerLevel * b.Level * retroPm / 1000)}" : "build new";
                    col.AddChild(Ui.Label($"{t.Name}: {prod}{Ui.Money(t.UnitCostPerBatch)} a batch at national prices · {state}", 14, t.Available ? UiTheme.Ink : UiTheme.InkSoft, true));
                }
                if (ms != null) col.AddChild(Ui.Label($"This works' method: {Ui.Money(ms.UnitCostPerBatch)} a batch at national prices. Re-equip from the works card.", 13, UiTheme.InkSoft, true));
            }
        }

        // ── 2. Cost and price, per unit of the main output.
        var main = recipe.Outputs.Length > 0 ? recipe.Outputs[0] : default;
        var mg = recipe.Outputs.Length > 0 ? d.Goods[main.Good] : null;
        if (mg != null)
        {
            long lot = Ui.Lot(mg);
            long unitsFull = Math.Max(1, main.Quantity * capacity);
            long unitsLast = main.Quantity * b.BatchesLastMonth;
            InfoSection(col, "Cost and price", $"per {Ui.PerUnit(mg)} of {mg.Name.ToLowerInvariant()}, at today's local prices, running full");
            var eco = WorksEconomics.Unit(g, b)!;
            long PerLot(long total, long units) => total * lot / Math.Max(1, units);
            long unit = eco.UnitCost, price = eco.PriceHere;
            var rows = new List<(string, string, string?)>();
            foreach (var l in eco.Lines)
            {
                if (l.Kind == "input")
                {
                    var ig = g.Good(l.Good!);
                    var iq = recipe.Inputs.First(x => d.Goods[x.Good].Id == l.Good);
                    rows.Add((l.Label, $"{Ui.Money(l.PerLot)}   ({Ui.Qty(iq.Quantity)} {ig.Unit} a batch at {Ui.UnitPrice(Local(iq.Good), ig)})", null));
                }
                else rows.Add((l.Label, l.PerLot < 0 ? "−" + Ui.Money(-l.PerLot) : Ui.Money(l.PerLot), l.Kind switch
                {
                    "wages" => $"{Ui.Money(eco.WagesPerMonth)} a month over {Ui.Qty(unitsFull)} {mg.Unit} at full capacity",
                    "agency" => $"{Permille(eco.AgencyPermille)} of output goes astray at hired-managed works",
                    "byproduct" => string.Join(", ", recipe.Outputs.Skip(1).Select(o => d.Goods[o.Good].Name.ToLowerInvariant())),
                    _ => null,
                }));
            }
            col.AddChild(InfoNumbers(rows.ToArray()));
            col.AddChild(InfoFigures(
                ("Unit cost", Ui.Money(unit), null),
                (g.Market(b.City, mg.Id).HasMarket ? "Price here" : "Reference price", Ui.Money(price), null),
                ("Margin", Signed(price - unit), Ui.ProfitColor(price - unit))));
            if (util > 0 && util < 100 && unitsLast > 0)
                col.AddChild(Ui.Label($"At last month's rate ({util}%), wages come to {Ui.Money(PerLot(wages + salary, unitsLast))} per {Ui.PerUnit(mg)}: idle hands still draw pay.", 13, UiTheme.InkSoft, true));
            var outRoutes = g.Snap.Routes.Where(r => r.Firm == g.Me && r.From == b.City && r.Good == mg.Id).ToList();
            foreach (var r in outRoutes)
            {
                long there = g.Market(r.To, mg.Id).PriceFarthings * lot;
                long carry = r.CarriagePerUnitFarthings * lot;
                long risk = there * r.LossPermille / 1000;
                col.AddChild(Ui.Label($"At {g.City(r.To).Name} prices, {Ui.Money(there)} less carriage {Ui.Money(carry)}" + (risk > 0 ? $" and losses {Ui.Money(risk)}" : "")
                    + $" = {Ui.Money(there - carry - risk)}, margin {Signed(there - carry - risk - unit)}.", 14, UiTheme.Ink, true));
            }
            col.AddChild(Ui.Label("Works profit includes unsold output at local or reference prices. Sales receipts depend on how much sells and where.", 13, UiTheme.InkSoft, true));
        }

        // ── Talk of newcomers or closures in this town's trade in what the works makes.
        var outs = recipe.Outputs.Select(o => d.Goods[o.Good].Id).ToHashSet();
        var talk = TradeTalk(x => x.City == b.City && outs.Contains(x.Good));
        if (talk.Count > 0)
        {
            InfoSection(col, "Talk in the trade");
            AddTradeTalkLines(col, talk, showTown: false, showGood: true);
        }

        // ── 3. Profit over time.
        InfoSection(col, "Operating profit");
        var hist = b.RecentProfits ?? Array.Empty<long>();
        long last12 = hist.Sum();
        long capital = (method?.BuildCostPerLevel ?? bt.BuildCostFarthings) * (1 + (long)b.Level * (b.Level - 1) / 2);
        long annual = hist.Count >= 12 ? last12 : hist.Count > 0 ? last12 * 12 / hist.Count : b.ProfitLastMonth * 12;
        col.AddChild(InfoNumbers(
            ("Last month", Signed(b.ProfitLastMonth), null),
            ("Trend", b.ProfitTrend == 0 ? "–" : Signed(b.ProfitTrend) + " a month", "The smoothed monthly profit"),
            (hist.Count >= 12 ? "Last 12 months" : $"Last {hist.Count} months", hist.Count == 0 ? "–" : Signed(last12), null),
            ("Since it was built", Signed(b.ProfitToDate), $"All operating profit since {InfoDate(b.BuiltTick)}"),
            ("Capital laid out", "≈ " + Ui.Money(capital), "Building and expansions at this method's prices"),
            ("Return on capital", capital > 0 ? Permille(annual * 1000 / capital) + " a year" : "–", hist.Count >= 12 ? "Last 12 months' profit over capital" : "Recent months' profit at a yearly rate, over capital"),
            ("Payback", annual > 0 ? (capital / (double)annual).ToString("0.0", CultureInfo.InvariantCulture) + " years" : "not at this rate", null),
            ("Cost covered", capital > 0 ? Permille(Math.Max(0, b.ProfitToDate) * 1000 / capital) + " of capital" : "–", "Profit to date over capital laid out")));
        if (hist.Count > 1)
        {
            var chart = new PriceChart { SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 160), Title = "Monthly profit", LastMonthIndex = g.Snap.Year * 12 + g.Snap.Month - 1, MonthlyBars = true, Window = 12 };
            chart.Series.Add(("Profit", UiTheme.Canal, hist.ToList()));
            col.AddChild(chart);
        }

        // ── 4. Inputs: where they come from.
        InfoSection(col, "Inputs", "per month at full capacity");
        if (recipe.Inputs.Length == 0) col.AddChild(Ui.Label("None: it works the land, the seam or the water.", 14, UiTheme.InkSoft, true));
        foreach (var i in recipe.Inputs)
        {
            var gd = d.Goods[i.Good];
            long need = i.Quantity * capacity;
            long held = g.Holding(b.City, gd.Id);
            var c = Ui.Column(0);
            c.AddChild(Ui.Label($"{gd.Name}: {Ui.Qty(need)} {gd.Unit} a month · {Ui.Qty(held)} in store here" + (need > 0 ? $" ({held * 28 / need} days)" : ""), 15, UiTheme.Ink, true));
            var src = new List<string>();
            foreach (var w in g.Snap.Buildings.Where(x => x.Firm == g.Me && x.City == b.City && x.Id != b.Id))
            {
                var wr = WorksRecipe(w);
                var o = wr.Outputs.FirstOrDefault(o => o.Good == i.Good);
                if (o.Quantity > 0) src.Add($"your {BuildingName(w.Type).ToLowerInvariant()} here, {Ui.Qty(o.Quantity * w.BatchesLastMonth)} {gd.Unit} last month");
            }
            foreach (var r in g.Snap.Routes.Where(r => r.Firm == g.Me && r.To == b.City && r.Good == gd.Id))
                src.Add($"your route from {g.City(r.From).Name}, {Ui.Qty(r.ShippedLastMonth)} {gd.Unit} last month, landing at {Ui.UnitPrice(g.Market(r.From, gd.Id).PriceFarthings + r.CarriagePerUnitFarthings, gd)}");
            if (b.AutoBuyInputs)
                src.Add(g.Market(b.City, gd.Id).HasMarket ? $"local buying enabled · {Ui.UnitPrice(g.Market(b.City, gd.Id).PriceFarthings, gd)} ({Ui.Qty(g.Market(b.City, gd.Id).Stock)} available)" : "no market here to buy from");
            c.AddChild(Ui.Label(src.Count == 0 ? "No source: buy it here (tick \"Buy inputs here\"), make it, or ship it in." : "From " + string.Join("; ", src) + ".", 13, src.Count == 0 ? UiTheme.Bad : UiTheme.InkSoft, true));
            col.AddChild(c);
        }

        // ── 5. Outputs: where they go.
        InfoSection(col, "Output", "last month");
        foreach (var o in recipe.Outputs)
        {
            var gd = d.Goods[o.Good];
            var c = Ui.Column(0);
            c.AddChild(Ui.Label($"{gd.Name}: made {Ui.Qty(o.Quantity * b.BatchesLastMonth)} of {Ui.Qty(o.Quantity * capacity)} {gd.Unit} last month · {Ui.Qty(g.Holding(b.City, gd.Id))} in store here", 15, UiTheme.Ink, true));
            long offered = p.OnOffer?.FirstOrDefault(x => x.City == b.City && x.Good == gd.Id)?.Quantity ?? 0;
            if (offered > 0) c.AddChild(Ui.Label($"Your house has {Ui.Qty(offered)} {gd.Unit} on offer here, awaiting buyers.", 13, UiTheme.InkSoft, true));
            var dest = new List<string>();
            if (b.AutoSellOutputs) dest.Add(g.Market(b.City, gd.Id).HasMarket ? $"Local offers on · posted price {Ui.UnitPrice(g.Market(b.City, gd.Id).PriceFarthings, gd)}" : "No local buyers · ship it or use it here");
            foreach (var r in g.Snap.Routes.Where(r => r.Firm == g.Me && r.From == b.City && r.Good == gd.Id))
                dest.Add($"Route to {g.City(r.To).Name} · {Ui.Qty(r.ShippedLastMonth)} of {Ui.Qty(r.QuantityPerMonth)} last month · posted price {Ui.UnitPrice(g.Market(r.To, gd.Id).PriceFarthings, gd)} less carriage {Ui.UnitPrice(r.CarriagePerUnitFarthings, gd)}");
            foreach (var w in g.Snap.Buildings.Where(x => x.Firm == g.Me && x.City == b.City && x.Id != b.Id))
                if (WorksRecipe(w).Inputs.Any(x => x.Good == o.Good)) dest.Add($"Input for your {BuildingName(w.Type).ToLowerInvariant()} here");
            if (dest.Count == 0) dest.Add("Local offers are off. Check warehouse orders or plan a route.");
            c.AddChild(Ui.Label(string.Join(" · ", dest), 13, UiTheme.InkSoft, true));
            col.AddChild(c);
        }

        col.AddChild(Ui.Row(Ui.Button("Show on the town plan", () => { CloseOverlay(); SelectCity(b.City); EnterCity(b.City); }),
            InfoLink("goods", mg?.Id, "Trends for " + (mg?.Name.ToLowerInvariant() ?? "its output"))));
        return col;
    }

    private IRGuild.Sim.Data.Recipe WorksRecipe(BuildingSnapshot w)
    {
        var d = _game!.Data;
        var m = d.Technology is { Enabled: true } && w.Method != "" ? d.Technology.Methods.FirstOrDefault(x => x.Id == w.Method) : null;
        return d.Recipes[m?.Recipe ?? d.BuildingTypes[d.BuildingTypeIndex(w.Type)].Recipe];
    }
}
