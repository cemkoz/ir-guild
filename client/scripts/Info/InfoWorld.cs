using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using IRGuild.Sim;

namespace IRGuild.Client;

/// <summary>
/// Intelligence › Towns, Overseas and Afloat. Towns: population, plots, local output and demand, works by house, banks,
/// carriage. Overseas: the foreign ports, how they are reached, what is cheap and dear there. Afloat: every cargo on the way.
/// </summary>
public partial class Main
{
    // ───────────── Towns

    private Control InfoTowns(VBoxContainer list)
    {
        var g = _game!;
        var widths = new float[] { 100, 80, 70 };
        list.AddChild(LedgerColumnHeads("TOWN", widths, "SOULS", "FREE PLOTS", "YOURS"));
        foreach (var c in g.Snap.Cities.Where(c => !c.Abroad).OrderByDescending(c => c.Population))
        {
            int free = c.Plots.Count(p => p.Building is null);
            int mine = g.Snap.Buildings.Count(b => b.City == c.Id && b.Firm == g.Me);
            list.AddChild(InfoRow(c.Id, null, c.Name, TownTier(c.Population) + (c.Region != null ? " · " + c.Region : ""), new (string, Color?)[]
            {
                (Ui.Qty(c.Population), null),
                ($"{free} of {c.Plots.Count}", free == 0 ? UiTheme.InkSoft : null),
                (mine > 0 ? mine.ToString(CultureInfo.InvariantCulture) : "–", null),
            }, widths, link: "town:" + c.Id));
        }
        var sel = g.Snap.Cities.FirstOrDefault(c => c.Id == _infoRow && !c.Abroad) ?? g.CitySnap(_city);
        if (sel.Abroad) sel = g.Snap.Cities.First(c => !c.Abroad);
        _infoRow = sel.Id;
        return TownFolio(sel);
    }

    private static string TownTier(long pop) =>
        pop >= 200_000 ? "Metropolis" : pop >= 50_000 ? "Great town" : pop >= 20_000 ? "Borough" : "Market town";

    private Control TownFolio(CitySnapshot c)
    {
        var g = _game!;
        var d = g.Data;
        var cd = g.City(c.Id);
        var col = Ui.Column(12);
        InfoTitle(col, "TOWN" + (c.Region != null ? " · " + c.Region.ToUpperInvariant() : ""), c.Name, TownTier(c.Population));
        double growth = cd.AnnualPopulationGrowth.ToDecimal() is var gr ? (double)gr : 0;
        col.AddChild(InfoFigures(
            ("Souls", Ui.Qty(c.Population), null),
            ("In 1770", Ui.Qty(cd.Population1770), null),
            ("Growth", (growth >= 0 ? "+" : "") + growth.ToString("0.0%", CultureInfo.InvariantCulture) + " a year", null)));
        col.AddChild(Ui.Row(Ui.Button("Open the town plan", () => { CloseOverlay(); EnterCity(c.Id); })));

        InfoSection(col, "Plots", "building land, by kind");
        var grid = new GridContainer { Columns = 4 };
        grid.AddThemeConstantOverride("h_separation", 22);
        foreach (var h in new[] { "Kind", "Free", "Yours", "Others'" }) grid.AddChild(Ui.Label(h, 12, UiTheme.InkSoft));
        foreach (var kind in c.Plots.GroupBy(p => p.Kind).OrderBy(k => k.Key))
        {
            var ids = kind.Select(p => p.Building).Where(b => b != null).Select(b => b!.Value).ToHashSet();
            int yours = g.Snap.Buildings.Count(b => ids.Contains(b.Id) && b.Firm == g.Me);
            grid.AddChild(Ui.Label(kind.Key.Replace('_', ' '), 14));
            grid.AddChild(Ui.Label(kind.Count(p => p.Building is null).ToString(CultureInfo.InvariantCulture), 14));
            grid.AddChild(Ui.Label(yours.ToString(CultureInfo.InvariantCulture), 14));
            grid.AddChild(Ui.Label((ids.Count - yours).ToString(CultureInfo.InvariantCulture), 14));
        }
        col.AddChild(grid);
        col.AddChild(Ui.Label("Towns gain plots as they grow; a private Act of Parliament can enclose more.", 13, UiTheme.InkSoft, true));

        InfoSection(col, "Works here", "by house");
        var here = g.Snap.Buildings.Where(b => b.City == c.Id).ToList();
        if (here.Count == 0) col.AddChild(Ui.Label("No house owns works here yet.", 14, UiTheme.InkSoft));
        foreach (var grp in here.GroupBy(b => b.Firm))
            col.AddChild(Ui.Label($"{FirmName(grp.Key)}: " + string.Join(", ", grp.GroupBy(b => b.Type).Select(t =>
                $"{BuildingName(t.Key)}{(t.Count() > 1 ? " ×" + t.Count() : "")}")), 14, grp.Key == g.Me ? UiTheme.Gold : UiTheme.Ink, true));

        InfoSection(col, "The town's own trade", "a month, before prices and shocks");
        var lines = new List<string>();
        bool Exists(int good) => d.Goods[good].FromYear <= g.Snap.Year;
        foreach (var e in cd.Endowments.Where(e => e.BaseOutputPerMonth > 0 && Exists(e.Good)))
            lines.Add($"Native output: {Ui.Qty(e.BaseOutputPerMonth)} {d.Goods[e.Good].Unit} {d.Goods[e.Good].Name.ToLowerInvariant()}");
        foreach (var ind in cd.Industries.Where(i => i.BatchesPerMonth > 0 && d.Recipes[i.Recipe].Outputs.All(o => Exists(o.Good))))
        {
            var r = d.Recipes[ind.Recipe];
            string Part(IRGuild.Sim.Data.GoodQty q) => $"{Ui.Qty(q.Quantity * ind.BatchesPerMonth)} {d.Goods[q.Good].Unit} {d.Goods[q.Good].Name.ToLowerInvariant()}";
            lines.Add($"Local {r.Name.ToLowerInvariant()}: " + (r.Inputs.Length == 0 ? "" : string.Join(" + ", r.Inputs.Select(Part)) + " → ") + string.Join(" + ", r.Outputs.Select(Part)));
        }
        if (lines.Count == 0) lines.Add("No native output or local trades beyond the households.");
        foreach (var l in lines) col.AddChild(Ui.Label(l, 14, UiTheme.Ink, true));
        var wants = d.Goods.Where(x => x.HouseholdDemandPer1000PerMonth > IRGuild.Sim.Numerics.Fixed.Zero && g.Market(c.Id, x.Id).Status == GoodStatus.Active)
            .Select(x => (x, q: x.HouseholdDemandPer1000PerMonth.MulRound(c.Population) / 1000)).OrderByDescending(x => x.q * x.x.BasePriceFarthings).Take(6).ToList();
        if (wants.Count > 0)
            col.AddChild(Ui.Label("Households buy, at normal prices: " + string.Join(", ", wants.Select(w => $"{Ui.Qty(w.q)} {w.x.Unit} {w.x.Name.ToLowerInvariant()}")) + ".", 14, UiTheme.InkSoft, true));
        var res = d.Goods.Where(x => x.Index < cd.HasResource.Length && cd.HasResource[x.Index] && Exists(x.Index)).Select(x => x.Name.ToLowerInvariant()).ToList();
        if (res.Count > 0) col.AddChild(Ui.Label("Resources for works here: " + string.Join(", ", res) + ".", 14, UiTheme.InkSoft, true));

        InfoSection(col, "Market", "cheapest and dearest against normal");
        var ms = c.Markets.Where(m => m.Status == GoodStatus.Active).Select(m => (m, rel: m.PriceFarthings / (double)Math.Max(1, g.Good(m.Good).BasePriceFarthings))).OrderBy(x => x.rel).ToList();
        string Rel((MarketSnapshot m, double rel) x) => $"{g.Good(x.m.Good).Name} ×{x.rel.ToString("0.00", CultureInfo.InvariantCulture)}";
        if (ms.Count > 0)
        {
            col.AddChild(Ui.Label("Cheap: " + string.Join(", ", ms.Take(3).Select(Rel)), 14, UiTheme.Ink, true));
            col.AddChild(Ui.Label("Dear: " + string.Join(", ", ms.AsEnumerable().Reverse().Take(3).Select(Rel)), 14, UiTheme.Ink, true));
        }
        col.AddChild(Ui.Label($"{ms.Count} goods traded here. The full list is on the town card's Market tab.", 13, UiTheme.InkSoft, true));

        var talk = TradeTalk(b => b.City == c.Id);
        if (talk.Count > 0)
        {
            InfoSection(col, "Talk in the trade", "rumours of new works and closures here");
            AddTradeTalkLines(col, talk.Take(6).ToList(), showTown: false, showGood: true);
        }

        if (g.Snap.Credit is { } credit)
        {
            var banks = credit.Banks.Where(b => b.City == c.Id).ToList();
            InfoSection(col, "Banks");
            if (banks.Count == 0) col.AddChild(Ui.Label("No bank in the town.", 14, UiTheme.InkSoft));
            foreach (var b in banks)
                col.AddChild(Ui.Label($"{b.Name} ({b.Kind}, {b.FoundedYear})" + (b.Failed ? $": failed {b.FailedYear}" : $": lent {Ui.Money(b.Lent)} of {Ui.Money(b.Capacity)}")
                    + (b.YourRelationshipMonths >= 0 ? " · your bank" : ""), 14, b.Failed ? UiTheme.InkSoft : UiTheme.Ink, true));
        }

        var links = (g.Snap.Links ?? Array.Empty<LinkSnapshot>()).Where(l => l.CityA == c.Id || l.CityB == c.Id).OrderBy(l => l.LagDays).ToList();
        if (links.Count > 0)
        {
            InfoSection(col, "Carriage", "days · per ton, bulk and goods");
            foreach (var l in links)
                col.AddChild(Ui.Label($"{g.City(l.CityA == c.Id ? l.CityB : l.CityA).Name}: {ModeName(l.Mode)}, {l.LagDays} days, {Ui.Money(l.BulkFarthingsPerTonne)} / {Ui.Money(l.MerchandiseFarthingsPerTonne)}"
                    + (l.NextEraYear is int y ? $" · changes c.{y}" + (l.NextEraMode != null ? $" ({ModeName(l.NextEraMode).ToLowerInvariant()})" : "") : ""), 14, UiTheme.Ink, true));
        }
        return col;
    }

    private static string ModeName(string mode) => mode switch
    {
        "road" => "Turnpike road", "canal" or "river_canal" => "River / canal", "rail" => "Railway", "coastal_sea" => "Coastal shipping",
        "ocean" => "Ocean sail", "ocean_steam" => "Ocean steam", _ => char.ToUpperInvariant(mode[0]) + mode[1..].Replace('_', ' '),
    };

    // ───────────── Overseas

    private Control InfoOverseas(VBoxContainer list)
    {
        var g = _game!;
        var abroad = g.Snap.Cities.Where(c => c.Abroad).ToList();
        var widths = new float[] { 80, 80, 80 };
        list.AddChild(LedgerColumnHeads("PORT", widths, "VOYAGE", "LOSSES", "YOUR ROUTES"));
        if (abroad.Count == 0)
        {
            list.AddChild(Ui.Label("No foreign ports in this game.", 14, UiTheme.InkSoft, true));
            return EmptyFolio("No overseas trade", "This scenario has no ports abroad.");
        }
        foreach (var c in abroad.OrderBy(c => c.Region).ThenBy(c => c.Name))
        {
            var link = PortLink(c.Id);
            int routes = g.Snap.Routes.Count(r => r.Firm == g.Me && (r.From == c.Id || r.To == c.Id));
            list.AddChild(InfoRow(c.Id, null, c.Name, (c.Region ?? "") + (g.HasAgency(c.Id) ? " · your agency" : "") + (link is { PrivateTrade: false } ? " · closed to private trade" : ""), new (string, Color?)[]
            {
                (link is null ? "–" : Ui.Days(link.LagDays), null),
                (link is null ? "–" : Permille(link.LossPermille), null),
                (routes > 0 ? routes.ToString(CultureInfo.InvariantCulture) : "–", null),
            }, widths, link: "town:" + c.Id));
        }
        var sel = abroad.FirstOrDefault(c => c.Id == _infoRow) ?? abroad.OrderBy(c => c.Region).ThenBy(c => c.Name).First();
        _infoRow = sel.Id;
        return PortFolio(sel);
    }

    /// <summary>ADR-024: trade at a port abroad needs an agency there (a fee, then monthly upkeep).</summary>
    private void AgencyRow(VBoxContainer col, CitySnapshot c)
    {
        var g = _game!;
        long fee = g.Data.Economy.AgencyFeeFarthings, upkeep = g.Data.Economy.AgencyUpkeepPerMonthFarthings;
        if (g.HasAgency(c.Id))
        {
            int routes = g.Snap.Routes.Count(r => r.Firm == g.Me && (r.From == c.Id || r.To == c.Id));
            col.AddChild(Ui.Label($"Your agency here: you may buy, sell and run routes. Upkeep {Ui.Money(upkeep)} a month.", 15, UiTheme.Ink, true));
            col.AddChild(Ui.Row(Ui.Button("Close the agency", () => g.Do(new IRGuild.Sim.Trade.CloseAgencyCommand(g.Tick, g.Me, c.Id)),
                routes > 0 ? $"Ends your {routes} route(s) through this port" : "Stops the upkeep")));
        }
        else
        {
            col.AddChild(Ui.Label($"You have no agency here, so you cannot trade at {c.Name}. A correspondent house costs {Ui.Money(fee)} to set up and {Ui.Money(upkeep)} a month; "
                + "with one, the port's prices join your Markets list and the new-route form.", 15, UiTheme.InkSoft, true));
            var b = Ui.Button($"Open an agency at {c.Name} ({Ui.Money(fee)}, then {Ui.Money(upkeep)} a month)", () => g.Do(new IRGuild.Sim.Trade.OpenAgencyCommand(g.Tick, g.Me, c.Id)));
            b.Disabled = g.Player.Cash < fee;
            col.AddChild(b);
        }
    }

    /// <summary>The link that reaches a foreign port from home (the shortest, if several).</summary>
    private LinkSnapshot? PortLink(string port) =>
        (_game!.Snap.Links ?? Array.Empty<LinkSnapshot>()).Where(l => l.CityA == port || l.CityB == port).OrderBy(l => l.LagDays).FirstOrDefault();

    private Control PortFolio(CitySnapshot c)
    {
        var g = _game!;
        var col = Ui.Column(12);
        InfoTitle(col, "PORT ABROAD · " + (c.Region ?? "").ToUpperInvariant(), c.Name);
        AgencyRow(col, c);
        var links = (g.Snap.Links ?? Array.Empty<LinkSnapshot>()).Where(l => l.CityA == c.Id || l.CityB == c.Id).ToList();
        foreach (var l in links)
        {
            string home = g.City(l.CityA == c.Id ? l.CityB : l.CityA).Name;
            col.AddChild(InfoFigures(
                ("From", home, null),
                ("Voyage", Ui.Days(l.LagDays), null),
                ("Freight / ton", $"{Ui.Money(l.BulkFarthingsPerTonne)} bulk", null),
                ("Cargoes lost", Permille(l.LossPermille), l.LossPermille >= 50 ? UiTheme.Bad : null)));
            col.AddChild(Ui.Label(NewsText(g, l), 14, l.NewsLagDays > 0 ? UiTheme.InkSoft : UiTheme.Ink, true));   // ADR-023
            if (!l.PrivateTrade) col.AddChild(Ui.Label("Closed to private trade" + (l.Notes != null ? ": " + l.Notes : "."), 15, UiTheme.Bad, true));
            else if (l.Notes != null) col.AddChild(Ui.Label(l.Notes, 14, UiTheme.InkSoft, true));
            if (l.NextEraYear is int y) col.AddChild(Ui.Label($"Expected to change around {y}" + (l.NextEraMode != null ? $" ({ModeName(l.NextEraMode).ToLowerInvariant()})." : "."), 14, UiTheme.InkSoft, true));
        }
        col.AddChild(Ui.Label("Insure a route to be paid for cargoes lost at sea; the premium is charged on each sailing.", 13, UiTheme.InkSoft, true));

        InfoSection(col, "Prices here against home", "× normal · the home market to trade against");
        var headings = new GridContainer { Columns = 4 };
        headings.AddThemeConstantOverride("h_separation", 22);
        foreach (var h in new[] { "Good", "Here", "×", "At home" }) headings.AddChild(Ui.Label(h, 12, UiTheme.InkSoft));
        col.AddChild(headings);
        var grids = new List<GridContainer> { headings };
        var overseas = new GoodsList(g, GoodsView.Overseas, c.Id);
        foreach (var group in g.Sectors.Groups(overseas.Items, x => x.Sector))
        {
            var grid = new GridContainer { Columns = 4 };
            grid.AddThemeConstantOverride("h_separation", 22);
            g.Sectors.Section(col, "overseas", group.Key, group.Count()).AddChild(grid);
            grids.Add(grid);
            foreach (var gd in group.OrderBy(SectorGuide.Stage))
            {
                var m = g.Market(c.Id, gd.Id);
                if (m.Status == GoodStatus.Dormant)
                {
                    grid.AddChild(Ui.Label(gd.Name, 14));
                    grid.AddChild(Ui.Label("No trade here", 14, UiTheme.InkSoft));
                    grid.AddChild(Ui.Label(""));
                    grid.AddChild(Ui.Label(""));
                    continue;
                }
                var homes = g.Snap.Cities.Where(x => !x.Abroad && g.Market(x.Id, m.Good).Status == GoodStatus.Active).ToList();
                var cheapest = homes.OrderBy(x => g.Market(x.Id, m.Good).PriceFarthings).FirstOrDefault();
                var dearest = homes.OrderByDescending(x => g.Market(x.Id, m.Good).PriceFarthings).FirstOrDefault();
                bool cheapHere = cheapest == null || m.PriceFarthings < g.Market(cheapest.Id, m.Good).PriceFarthings;
                var other = cheapHere ? dearest : cheapest;
                grid.AddChild(Ui.Label(gd.Name, 14));
                grid.AddChild(Ui.Label($"{Ui.Money(m.PriceFarthings)} /{gd.Unit}", 14));
                grid.AddChild(Ui.RelPrice(m.PriceFarthings, gd.BasePriceFarthings));
                grid.AddChild(Ui.Label(other == null ? "no home market" : (cheapHere ? "dearest " : "cheapest ") + $"{Ui.Money(g.Market(other.Id, m.Good).PriceFarthings)}, {other.Name}", 13, UiTheme.InkSoft));
            }
        }
        SectorGuide.Align(grids);
        overseas.AddToggle(col, ShowInfo);
        col.AddChild(Ui.Label("Before freight, losses and insurance: check a route's net before you commit.", 13, UiTheme.InkSoft, true));

        InfoSection(col, "Your trade here");
        var mine = g.Snap.Routes.Where(r => r.Firm == g.Me && (r.From == c.Id || r.To == c.Id)).ToList();
        if (mine.Count == 0) col.AddChild(Ui.Label("No routes of yours call here.", 14, UiTheme.InkSoft));
        foreach (var r in mine)
            col.AddChild(Ui.Label($"{g.City(r.From).Name} → {g.City(r.To).Name}: {Ui.Qty(r.QuantityPerMonth)} {g.Good(r.Good).Unit} {g.Good(r.Good).Name.ToLowerInvariant()} a month"
                + (r.Insured ? ", insured" : "") + (r.ClosedBecause != null ? $" · suspended: {r.ClosedBecause}" : ""), 14, r.ClosedBecause != null ? UiTheme.Bad : UiTheme.Ink, true));
        int afloat = g.Snap.Shipments.Count(s => s.Firm == g.Me && (s.To == c.Id || s.From == c.Id));
        if (afloat > 0) col.AddChild(Ui.Label($"{afloat} of your cargoes are at sea on this voyage.", 14, UiTheme.InkSoft, true));
        var rivals = g.Snap.Routes.Where(r => r.Firm != g.Me && (r.From == c.Id || r.To == c.Id)).Select(r => FirmName(r.Firm)).Distinct().ToList();
        if (rivals.Count > 0) col.AddChild(Ui.Label("Also trading here: " + string.Join(", ", rivals) + ".", 14, UiTheme.InkSoft, true));
        return col;
    }

    // ───────────── Afloat

    private Control InfoAfloat(VBoxContainer list)
    {
        var g = _game!;
        var widths = new float[] { 110, 90 };
        list.AddChild(LedgerColumnHeads("YOUR CARGO", widths, "QUANTITY", "ARRIVES"));
        var mine = g.Snap.Shipments.Where(s => s.Firm == g.Me).OrderBy(s => s.ArrivalTick).ToList();
        if (mine.Count == 0) list.AddChild(Ui.Label("Nothing of yours is on the way.", 14, UiTheme.InkSoft, true));
        for (int i = 0; i < mine.Count; i++)
        {
            var s = mine[i];
            var gd = g.Good(s.Good);
            long days = Math.Max(0, s.ArrivalTick - g.Tick);
            list.AddChild(InfoRow("s" + i.ToString(CultureInfo.InvariantCulture), GoodIcon(s.Good), gd.Name, $"{g.City(s.From).Name} → {g.City(s.To).Name}", new (string, Color?)[]
            {
                ($"{Ui.Qty(s.Quantity)} {gd.Unit}", null),
                (days == 0 ? "today" : $"in {Ui.Days((int)days)}", null),
            }, widths, link: "good:" + s.Good));
        }
        var col = Ui.Column(12);
        InfoTitle(col, "ON THE WAY", "Afloat and on the road", $"{g.Snap.ShipmentsInTransit} consignments are moving across the country, {mine.Count} of them yours.");
        long value = 0;
        foreach (var s in mine) value += s.Quantity * g.Market(s.To, s.Good).PriceFarthings;
        col.AddChild(InfoFigures(
            ("Your cargoes", mine.Count.ToString(CultureInfo.InvariantCulture), null),
            ("Worth at destination", Ui.Money(value), null)));
        int idx = _infoRow is { } r && r.StartsWith('s') && int.TryParse(r[1..], out var k) ? k : -1;
        if (idx >= 0 && idx < mine.Count)
        {
            var s = mine[idx];
            var gd = g.Good(s.Good);
            InfoSection(col, "Selected cargo");
            col.AddChild(InfoNumbers(
                ("Goods", $"{Ui.Qty(s.Quantity)} {gd.Unit} {gd.Name.ToLowerInvariant()}", null),
                ("From", $"{g.City(s.From).Name}, left {InfoDate(s.DepartTick)}", null),
                ("To", $"{g.City(s.To).Name}, due {InfoDate(s.ArrivalTick)}", null),
                ("Price there now", $"{Ui.Money(g.Market(s.To, s.Good).PriceFarthings)} /{gd.Unit}", null),
                ("Worth there now", Ui.Money(s.Quantity * g.Market(s.To, s.Good).PriceFarthings), null)));
        }
        InfoSection(col, "By destination");
        foreach (var grp in mine.GroupBy(s => s.To).OrderBy(x => x.Key))
            col.AddChild(Ui.Label($"{g.City(grp.Key).Name}: " + string.Join(", ", grp.GroupBy(s => s.Good).Select(x => $"{Ui.Qty(x.Sum(s => s.Quantity))} {g.Good(x.Key).Unit} {g.Good(x.Key).Name.ToLowerInvariant()}")), 14, UiTheme.Ink, true));
        var others = g.Snap.Shipments.Where(s => s.Firm != g.Me).GroupBy(s => s.Firm).Select(x => $"{(x.Key is null ? "Common carriers" : FirmName(x.Key))} {x.Count()}").ToList();
        if (others.Count > 0)
        {
            InfoSection(col, "Others' consignments");
            col.AddChild(Ui.Label(string.Join(" · ", others), 14, UiTheme.InkSoft, true));
        }
        return col;
    }
}
