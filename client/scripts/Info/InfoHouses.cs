using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using IRGuild.Sim;

namespace IRGuild.Client;

/// <summary>
/// Intelligence › Houses: a dossier on every house in the game, yours included for comparison. Rows: net worth,
/// last month, works. Folio: accounts, credit and debts, family and standing, interest in Parliament, works and routes.
/// </summary>
public partial class Main
{
    private Control InfoHouses(VBoxContainer list)
    {
        var g = _game!;
        var widths = new float[] { 110, 100, 60 };
        list.AddChild(LedgerColumnHeads("HOUSE", widths, "NET WORTH", "LAST MONTH", "WORKS"));
        foreach (var f in g.Snap.Firms.OrderByDescending(f => f.NetWorth))
        {
            int works = g.Snap.Buildings.Count(b => b.Firm == f.Id);
            list.AddChild(InfoRow(f.Id, HouseColours.Arms(g, f.Id), (g.IsMe(f) ? "You: " : "") + f.Name + (f.Bankrupt ? " (bankrupt)" : ""), HouseTrade(f), new (string, Color?)[]
            {
                (Ui.Money(f.NetWorth), g.IsMe(f) ? UiTheme.Gold : null),
                (Signed(f.LastMonthProfit), null),
                (works.ToString(CultureInfo.InvariantCulture), null),
            }, widths, link: "house:" + f.Id));
        }
        var sel = g.Snap.Firms.FirstOrDefault(f => f.Id == _infoRow) ?? g.Snap.Firms.Where(f => !g.IsMe(f)).OrderByDescending(f => f.NetWorth).FirstOrDefault() ?? g.Player;
        _infoRow = sel.Id;
        return HouseFolio(sel);
    }

    private string HouseTrade(FirmSnapshot f)
    {
        var g = _game!;
        var main = g.Snap.Buildings.Where(b => b.Firm == f.Id).GroupBy(b => b.Type).OrderByDescending(x => x.Count()).ThenBy(x => x.Key).FirstOrDefault();
        string home = g.City(f.HomeCity).Name;
        if (main != null) return $"{home} · mainly {BuildingName(main.Key).ToLowerInvariant()}";
        return g.Snap.Routes.Any(r => r.Firm == f.Id) ? $"{home} · trading" : $"{home} · no works yet";
    }

    private Control HouseFolio(FirmSnapshot f)
    {
        var g = _game!;
        var col = Ui.Column(12);
        bool me = g.IsMe(f);
        var fam = g.Snap.Families?.FirstOrDefault(x => x.Firm == f.Id);
        InfoTitle(col, me ? "YOUR HOUSE" : f.IsAi ? "RIVAL HOUSE" : "HOUSE", f.Name,
            $"Of {g.City(f.HomeCity).Name}" + (fam != null ? (fam.Rank is "None" or "" ? "" : $" · {fam.Rank}") + $" · {fam.Class}, {fam.Denomination}" : "") + (f.Bankrupt ? " · bankrupt" : ""));
        var summary = InfoFigures(
            ("Net worth", Ui.Money(f.NetWorth), me ? UiTheme.Gold : null),
            ("Cash", Ui.Money(f.Cash), me && f.Cash < 0 ? UiTheme.Bad : null),
            ("Last month", Signed(f.LastMonthProfit), me ? Ui.ProfitColor(f.LastMonthProfit) : null));
        summary.GetChild<Control>(0).TooltipText = "~worth:" + f.Id;
        col.AddChild(summary);
        if (g.NetWorthHistory.TryGetValue(f.Id, out var nw) && nw.Count > 1)
        {
            var chart = new PriceChart { SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 170), Title = "Net worth", LastMonthIndex = g.Snap.Year * 12 + g.Snap.Month, Window = 240 };
            chart.Series.Add((me ? "You" : f.Name, HouseColours.For(g, f.Id) ?? (me ? UiTheme.Gold : PriceChart.ComparisonInk(0)), nw));
            if (!me && g.NetWorthHistory.TryGetValue(g.Me, out var mine)) chart.Series.Add(("You", HouseColours.For(g, g.Me) ?? UiTheme.Gold, mine));
            col.AddChild(chart);
        }

        InfoSection(col, "Accounts", "last month");
        col.AddChild(InfoNumbers(
            ("Sales", Ui.Money(f.Sales), null),
            ("Purchases", Ui.Money(f.Purchases), null),
            ("Wages", Ui.Money(f.Wages), null),
            ("Running costs", Ui.Money(f.ProductionCosts), null),
            ("Net insurance", Ui.Money(f.Insurance), "Premiums less insurance claims"),
            ("Carriage", Ui.Money(f.Carriage), null),
            ("Warehousing", Ui.Money(-f.Storage), StorageHint),
            ("Finance costs", Ui.Money(f.Interest), "Interest, discounts, fees and partners' shares"),
            ("Building", Ui.Money(f.Investment), "Capital spent on new works and expansions"),
            ("Span of control", f.SpanOfControl > 0 ? $"{f.Establishments} of {f.SpanOfControl} establishments" + (f.AgencyLossPermille > 0 ? $", {Permille(f.AgencyLossPermille)} lost to agency" : "") : "–",
                "Works and routes the family can oversee itself; beyond that, hired managers shirk")));

        if (g.Snap.Credit is { } credit && credit.Firms.FirstOrDefault(x => x.Firm == f.Id) is { } fc)
        {
            InfoSection(col, "Credit and debts");
            var loans = credit.Loans.Where(l => l.Firm == f.Id).ToList();
            col.AddChild(InfoNumbers(
                ("Debt to assets", Permille(fc.DebtToAssetsPermille), "Bills, overdraft drawn, mortgages and trade credit used, over cash, plant, stock and land"),
                ("Assets", Ui.Money(fc.Assets), null),
                ("Trade credit", $"{Ui.Money(fc.TradeCreditUsed)} used of {Ui.Money(fc.TradeCreditLimit)}", null),
                ("Overdrawn", Ui.Money(fc.Overdrawn), null),
                ("Bills afloat", Ui.Money(fc.Bills), null),
                ("Mortgages", Ui.Money(fc.Mortgages), null),
                ("Partners' capital", Ui.Money(fc.PartnerCapital), null),
                ("Contracts", loans.Count == 0 ? "none" : string.Join(", ", loans.GroupBy(l => l.Kind).Select(k => $"{k.Count()} {k.Key}{(k.Count() > 1 ? "s" : "")}")), null)));
            var banks = loans.Where(l => l.Bank != null).Select(l => l.Lender).Distinct().ToList();
            if (banks.Count > 0) col.AddChild(Ui.Label("Banks with " + string.Join(", ", banks) + ".", 13, UiTheme.InkSoft, true));
        }

        if (fam != null)
        {
            InfoSection(col, "Family and standing");
            var head = fam.Members.FirstOrDefault(m => m.Id == fam.HeadId);
            var d = g.Data.Dynasty;
            string know = "none";
            if (d != null)
            {
                var top = fam.KnowHowPermille.Select((k, i) => (k, i)).Where(x => x.k >= 100).OrderByDescending(x => x.k).Take(3)
                    .Select(x => $"{d.Industries[x.i].Name} {x.k / 10}%").ToList();
                if (top.Count > 0) know = string.Join(", ", top);
            }
            col.AddChild(InfoNumbers(
                ("Head", head is null ? "–" : $"{head.Name}, {head.Age}", null),
                ("Family", $"{fam.Members.Count} living" + (fam.SonsInLaw.Count > 0 ? $", {fam.SonsInLaw.Count} sons-in-law" : ""), null),
                ("Standing", (fam.Rank is "None" or "" ? "no rank" : fam.Rank) + (fam.Title > 0 ? ", titled" : "") + (fam.Magistrate ? ", on the bench" : ""), "Rank in county society; σ " + Permille(fam.SigmaPermille)),
                ("Wealth rank", $"top {Permille(1000 - fam.WealthRankPermille)}", "Share of families richer than this one"),
                ("Land", fam.LandFarthings > 0 ? $"{Ui.Money(fam.LandFarthings)}, rents {Ui.Money(fam.LandRentLastYear)} a year" : "none", null),
                ("Seat", string.IsNullOrEmpty(fam.House) ? "–" : fam.House, null),
                ("Know-how", know, "What the family's members know, by trade (per cent of the frontier)")));
            var heirs = fam.Members.Where(m => m.Role is "heir" or "son" or "daughter").OrderByDescending(m => m.Age).Take(6).ToList();
            if (heirs.Count > 0)
                col.AddChild(Ui.Label("Children: " + string.Join(", ", heirs.Select(m => $"{m.Name} ({m.Age}{(m.SpouseName != null ? ", m. " + m.SpouseFamily : "")})")) + ".", 13, UiTheme.InkSoft, true));
        }

        if (g.Snap.Politics is { } pol && pol.Families.FirstOrDefault(x => x.Firm == f.Id) is { } fp)
        {
            InfoSection(col, "Interest in Parliament");
            var grudge = fp.Hostility.FirstOrDefault(h => h.Toward == g.Me);
            col.AddChild(InfoNumbers(
                ("Seats", $"{fp.Seats}" + (fp.Standing ? " (standing)" : ""), null),
                ("Boroughs, places", $"{fp.Boroughs}, {fp.Places}", "Pocket boroughs owned; offices and sinecures held"),
                ("Political spend", $"{Ui.Money(fp.SpendLastMonth)} last month", null),
                ("Notoriety", Permille(fp.NotorietyPermille), "How much the public knows of its lobbying"),
                ("Toward you", me ? "–" : grudge is null ? "no grudge" : $"grudge {Permille(grudge.Permille)}", null)));
            var acts = pol.Acts.Where(a => a.For.Contains(f.Id) || a.Against.Contains(f.Id) || a.Promoter == f.Id).Take(6).ToList();
            if (acts.Count > 0)
                col.AddChild(Ui.Label("Bills: " + string.Join("; ", acts.Select(a => (a.Promoter == f.Id ? "promotes " : a.For.Contains(f.Id) ? "for " : "against ") + a.Name)) + ".", 13, UiTheme.InkSoft, true));
        }

        InfoSection(col, "Works");
        var works = g.Snap.Buildings.Where(b => b.Firm == f.Id).ToList();
        if (works.Count == 0) col.AddChild(Ui.Label("None.", 14, UiTheme.InkSoft));
        foreach (var town in works.GroupBy(b => b.City).OrderBy(x => x.Key))
        {
            col.AddChild(Ui.Label(g.City(town.Key).Name, 15, UiTheme.Ink));
            foreach (var b in town)
                col.AddChild(Ui.Label($"   {BuildingName(b.Type)}{(b.Level > 1 ? $" (size {b.Level})" : "")} · {OutputText(g.Data, b).ToLowerInvariant()} · {Signed(b.ProfitLastMonth)}/mo"
                    + (b.Status == "Working" ? "" : " · " + StatusText(b).ToLowerInvariant()), 13, UiTheme.InkSoft, true));
        }
        InfoSection(col, "Routes");
        var routes = g.Snap.Routes.Where(r => r.Firm == f.Id).ToList();
        if (routes.Count == 0) col.AddChild(Ui.Label("None.", 14, UiTheme.InkSoft));
        foreach (var r in routes)
            col.AddChild(Ui.Label($"{g.City(r.From).Name} → {g.City(r.To).Name}: {Ui.Qty(r.ShippedLastMonth)} of {Ui.Qty(r.QuantityPerMonth)} {g.Good(r.Good).Unit} {g.Good(r.Good).Name.ToLowerInvariant()} last month", 13, UiTheme.InkSoft, true));
        if (!me) col.AddChild(Ui.Row(Ui.Button("Their news in Dispatches", () => { _dispatchFilter = f.Id; OpenInfo("dispatches"); })));
        return col;
    }
}
