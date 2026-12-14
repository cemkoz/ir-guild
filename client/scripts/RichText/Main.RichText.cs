using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using IRGuild.Sim;

namespace IRGuild.Client;

/// <summary>
/// Rich-text thread: what each kind of link shows on hover and where a click goes.
/// Goods → Intelligence › Goods (trends and outlook), with a Price-Current link inside the card. Towns, terms, arts and
/// methods → the Compendium. Houses → Intelligence › Houses. Acts → the Compendium's politics page.
/// </summary>
public partial class Main
{
    private void InitRichText()
    {
        Tips.Install(this);
        Tips.Content = TipContent;
        Tips.FollowLink = FollowLink;
        Rich.NameOf = LinkName;
        Rich.TermSource = LinkTerms;
        Rich.TermOwner = () => _game;
        Rich.ResetTerms();
        // Headless check: --tip good:cotton_yarn,arts:spinning_mill[@x,y] opens a chain of locked cards.
        Callable.From(() =>
        {
            if (_args.TryGetValue("mouse", out var mouse))
                Tips.DebugMouse = mouse.Split(';').Select(p => p.Split(',')).Select(p => new Vector2(float.Parse(p[0], CultureInfo.InvariantCulture), float.Parse(p[1], CultureInfo.InvariantCulture))).ToList();
            if (!_args.TryGetValue("tip", out var tip)) return;
            var parts = tip.Split('@');
            var at = parts.Length > 1 && parts[1].Split(',') is [var x, var y] ? new Vector2(float.Parse(x, CultureInfo.InvariantCulture), float.Parse(y, CultureInfo.InvariantCulture)) : new Vector2(200, 150);
            Callable.From(() => Tips.DebugChain(parts[0].Split(','), at)).CallDeferred();
        }).CallDeferred();
    }

    private void FollowLink(string key)
    {
        var (kind, id) = Split(key);
        switch (kind)
        {
            case "good" when _game != null: CloseCompendiumIfOpen(); OpenInfo("goods", id); break;
            case "pricebook" when _game != null: CloseCompendiumIfOpen(); ShowPriceBook(id); break;
            case "house" when _game != null: CloseCompendiumIfOpen(); OpenInfo("houses", id); break;
            case "good": Compendium.Open(this, "goods:" + id); break;
            case "town": Compendium.Open(this, "towns:" + id); break;
            case "term": Compendium.Open(this, "glossary:" + id); break;
            case "arts": Compendium.Open(this, "arts:" + id); break;
            case "method": Compendium.Open(this, "arts:" + (TechOfId(id)?.HistoryId ?? TechOfId(id)?.BuildingType ?? id)); break;
            case "act": Compendium.Open(this, "politics"); break;
        }
    }

    private void CloseCompendiumIfOpen() { if (Compendium.IsOpen(this)) Compendium.Close(this); }

    private static (string kind, string id) Split(string key)
    {
        int c = key.IndexOf(':');
        return c < 0 ? (key, "") : (key[..c], key[(c + 1)..]);
    }

    private TechnologySnapshot? TechOfId(string id) => _game?.Snap.Technologies?.FirstOrDefault(t => t.Id == id);

    private string? LinkName(string key)
    {
        var (kind, id) = Split(key);
        var d = _game?.Data;
        switch (kind)
        {
            case "good" or "pricebook" when d != null:
                return d.Goods.FirstOrDefault(x => x.Id == id)?.Name.ToLowerInvariant();
            case "town" when d != null:
                return d.Cities.FirstOrDefault(x => x.Id == id)?.Name;
            case "arts" when d != null:
                return d.BuildingTypes.FirstOrDefault(x => x.Id == id)?.Name.ToLowerInvariant() ?? IRGuild.Client.ArtsData.Load().Get(id)?.Name;
            case "arts":
                return IRGuild.Client.ArtsData.Load().Get(id)?.Name;
            case "method":
                return TechOfId(id)?.Name.ToLowerInvariant();
            case "house":
                return _game?.Snap.Firms.FirstOrDefault(f => f.Id == id)?.Name;
            case "act":
                return _game?.Snap.Politics?.Acts.FirstOrDefault(a => a.Id == id)?.Name;
            case "term":
                return id.ToLowerInvariant();
        }
        return null;
    }

    /// <summary>Names the auto-linker looks for: glossary terms, goods (known by now), towns.</summary>
    private IEnumerable<(string, string)> LinkTerms()
    {
        foreach (var (term, _) in GlossaryPage.Terms)
            if (term != "Folio") yield return (term, "term:" + term.ToLowerInvariant());
        if (_game == null) yield break;
        foreach (var gd in _game.Data.Goods) yield return (gd.Name, "good:" + gd.Id);
        foreach (var c in _game.Data.Cities) yield return (c.Name, "town:" + c.Id);
    }

    private (string, Control)? TipContent(string key)
    {
        var (kind, id) = Split(key);
        try
        {
            return kind switch
            {
                "worth" when _game?.Snap.Firms.FirstOrDefault(f => f.Id == id) is { } firm => ("Net worth", WorthAmounts(firm)),
                "treasury" => TreasuryTip(id),
                "marketgood" => MarketGoodTip(id),
                "good" or "pricebook" => GoodTip(id),
                "town" => TownTip(id),
                "term" => TermTip(id),
                "arts" => ArtsTip(id),
                "method" => MethodTip(id),
                "house" => HouseTip(id),
                "act" => ActTip(id),
                _ => null,
            };
        }
        catch (Exception e)
        {
            GD.PushWarning($"tooltip {key}: {e.Message}");
            return null;
        }
    }

    private static VBoxContainer TipColumn() { var c = Ui.Column(4); c.MouseFilter = MouseFilterEnum.Ignore; return c; }
    private static RichLabel TipText(string markup, int size = 15, Color? color = null)
    {
        var l = Rich.Label(markup, size, color);
        l.CustomMinimumSize = new Vector2(Ui.Scale(340), 0);
        return l;
    }
    private static RichLabel TipFoot(string markup) => TipText(markup, 12, UiTheme.InkSoft);

    private static GridContainer TipAmounts(params (string Label, string Amount)[] rows)
    {
        var table = new GridContainer
        {
            Columns = 2,
            CustomMinimumSize = new Vector2(Ui.Scale(234), 0),
            MouseFilter = MouseFilterEnum.Ignore
        };
        table.AddThemeConstantOverride("h_separation", Ui.Scale(18));
        table.AddThemeConstantOverride("v_separation", 3);
        foreach (var (name, value) in rows)
        {
            table.AddChild(Ui.Label(name, 15, UiTheme.InkSoft));
            var amount = Ui.Label(value, 15);
            amount.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            amount.HorizontalAlignment = HorizontalAlignment.Right;
            table.AddChild(amount);
        }
        return table;
    }

    private static VBoxContainer WorthAmounts(FirmSnapshot firm)
    {
        var col = TipColumn();
        void Row(string name, long amount)
        {
            var figure = Ui.Label(Ui.Money(amount), 15);
            figure.HorizontalAlignment = HorizontalAlignment.Right;
            figure.CustomMinimumSize = new Vector2(Ui.Scale(118), 0);
            var label = Ui.Label(name, 15, UiTheme.InkSoft);
            label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            col.AddChild(Ui.Row(label, figure));
        }
        if (firm.NetWorthParts is { } parts)
        {
            Row("Cash", firm.Cash);
            Row("Stock", parts.Stock);
            Row("Works", parts.Plant);
            Row("Shares", parts.Shares);
            Row("Land", parts.Land);
            Row("Less debts", -parts.Debts);
            col.AddChild(Ui.Rule());
        }
        Row("Net worth", firm.NetWorth);
        return col;
    }

    private (string, Control)? TreasuryTip(string id)
    {
        if (_game is not { } g) return null;
        var p = g.Player;
        var col = TipColumn();
        switch (id)
        {
            case "networth":
                col.AddChild(TipAmounts(WealthSources(g).Select(x => (x.Name, Ui.Money(x.Value))).ToArray()));
                col.AddChild(Ui.Rule());
                col.AddChild(TipAmounts(("Net worth", Ui.Money(p.NetWorth))));
                break;
            case "month":
                var rows = new List<(string, string)>();
                foreach (var line in AccountLines.TakeWhile(line => line.Id != "profit"))
                {
                    long amount = line.Value(p);
                    if (line.Cost && amount == 0) continue;
                    rows.Add((line.Name, Ui.Money(line.Cost ? -amount : amount)));
                }
                if (rows.Count == 1) rows.Add(("Costs", Ui.Money(0)));
                col.AddChild(TipAmounts(rows.ToArray()));
                col.AddChild(Ui.Rule());
                col.AddChild(TipAmounts(("Operating profit", (p.LastMonthProfit > 0 ? "+" : "") + Ui.Money(p.LastMonthProfit))));
                break;
            case "credit":
                col.AddChild(TipAmounts(
                    ("Credit limit", Ui.Money(p.CreditLimit)),
                    ("Drawn", Ui.Money(Math.Max(0, -p.Cash))),
                    ("Over limit", Ui.Money(Math.Max(0, -p.Cash - p.CreditLimit)))));
                col.AddChild(TipFoot("Open Loans to review the next monthly check."));
                break;
            default:
                return null;
        }
        return ("", col);
    }

    // ---- Goods: price here, the last two years, supply and demand, where it's cheap and dear, chain ----

    private (string, Control)? GoodTip(string id)
    {
        var g = _game;
        if (g == null) return null;
        var gd = g.Data.Goods.FirstOrDefault(x => x.Id == id);
        if (gd == null) return null;
        var col = TipColumn();
        string town = g.Market(_city, id).Status is GoodStatus.Active or GoodStatus.Dormant ? _city : g.Snap.Cities.FirstOrDefault(c => !c.Abroad && g.Market(c.Id, id).Status == GoodStatus.Active)?.Id ?? _city;
        var m = g.Market(town, id);
        if (!g.Known(gd))
            col.AddChild(TipText($"Not yet made in Britain (from {gd.FromYear})."));
        else if (m.Status == GoodStatus.Dormant) col.AddChild(TipText($"No trade here in [town:{town}].", 15, UiTheme.InkSoft));
        else if (m.Status == GoodStatus.Active)
        {
            double rel = m.PriceFarthings / (double)Math.Max(1, gd.BasePriceFarthings);
            col.AddChild(TipText($"[b]{Ui.UnitPrice(m.PriceFarthings, gd)}[/b] in [town:{town}], ×{rel.ToString("0.00", CultureInfo.InvariantCulture)} of normal", 16));
            if (g.PriceHistory.TryGetValue(town + "/" + id, out var h) && h.Count > 2)
            {
                var spark = new Sparkline { Ink = Palette.Prussian, Values = h.Skip(Math.Max(0, h.Count - 24)).ToList(), CustomMinimumSize = new Vector2(Ui.Scale(340), Ui.Scale(28)), MouseFilter = MouseFilterEnum.Ignore };
                col.AddChild(spark);
                col.AddChild(TipFoot("Price here, last " + Math.Min(24, h.Count) + " months"));
            }
        }

        // Supply and demand: what the market holds and the announced secular trends.
        long sup = 0, dem = 0;
        foreach (var t in g.Snap.Trends.Where(t => t.Good == id && t.Announced && t.Active))
            if (t.Kind == "supply") sup += t.MeanPermille; else dem += t.MeanPermille;
        string Dir(long p) => p > 2 ? "growing" : p < -2 ? "falling" : "steady";
        string pressure = dem - sup > 2 ? "dearer" : dem - sup < -2 ? "cheaper" : "steady";
        if (m.Status == GoodStatus.Active) col.AddChild(TipText($"On the market here: {Ui.Qty(m.Stock)} {gd.Unit}"));
        if (sup != 0 || dem != 0)
            col.AddChild(TipText($"Supply {Dir(sup)} ({TipPct(sup)}/decade), demand {Dir(dem)} ({TipPct(dem)}/decade): tending [b]{pressure}[/b]"));
        else col.AddChild(TipText("No [term:secular trend] announced for it."));

        // Cheapest and dearest town.
        var towns = g.Snap.Cities.Where(c => !c.Abroad && g.Market(c.Id, id).Status == GoodStatus.Active).Select(c => (c.Id, p: g.Market(c.Id, id).PriceFarthings)).OrderBy(x => x.p).ToList();
        if (towns.Count > 1)
            col.AddChild(TipText($"Cheapest in [town:{towns[0].Id}] {Ui.Money(towns[0].p * Ui.Lot(gd))}, dearest in [town:{towns[^1].Id}] {Ui.Money(towns[^1].p * Ui.Lot(gd))}"));

        // The chain: which works make it and which use it.
        var d = g.Data;
        var makers = d.BuildingTypes.Where(b => g.WorksAvailable(b) && d.Recipes[b.Recipe].Outputs.Any(q => q.Good == gd.Index)).Select(b => $"[arts:{b.Id}]").ToList();
        var users = d.BuildingTypes.Where(b => g.WorksAvailable(b) && d.Recipes[b.Recipe].Inputs.Any(q => q.Good == gd.Index)).Select(b => $"[arts:{b.Id}]").ToList();
        if (makers.Count > 0) col.AddChild(TipText("Made by " + string.Join(", ", makers.Take(4))));
        if (users.Count > 0) col.AddChild(TipText("Used by " + string.Join(", ", users.Take(4))));
        long mine = g.Snap.Firms.First(f => f.Id == g.Me).Inventory.Where(i => i.Good == id).Sum(i => i.Quantity);
        if (mine > 0) col.AddChild(TipText($"You hold {Ui.Qty(mine)} {gd.Unit}"));
        col.AddChild(TipFoot($"Click for trends and outlook · [pricebook:{id}|Price-Current]"));
        return (gd.Name, col);
    }

    private static string TipPct(long permillePerYear)
    {
        double x = Math.Pow(1 + permillePerYear / 1000.0, 10) - 1;
        return (Math.Abs(x) < 0.005 ? "±" : x > 0 ? "+" : "−") + Math.Abs(x).ToString("0%", CultureInfo.InvariantCulture);
    }

    // ---- Towns ----

    private (string, Control)? TownTip(string id)
    {
        var col = TipColumn();
        if (_game is not { } g)
            return null;
        var c = g.Snap.Cities.FirstOrDefault(x => x.Id == id);
        if (c == null) return null;
        col.AddChild(TipText($"Population [b]{Ui.Qty(c.Population)}[/b]" + (c.Region is { Length: > 0 } r ? $" · {r}" : "") + (c.Abroad ? " · overseas" : "")));
        int markets = c.Markets.Count(x => x.Status == GoodStatus.Active);
        int vacant = c.Plots.Count(p => p.Building == null);
        col.AddChild(TipText($"{markets} goods traded · {vacant} of {c.Plots.Count} plots vacant"));
        int mineHere = g.Snap.Buildings.Count(b => b.City == id && b.Firm == g.Me);
        int rivals = g.Snap.Buildings.Count(b => b.City == id && b.Firm != g.Me);
        col.AddChild(TipText($"Your works here: {mineHere} · rivals': {rivals}"));
        // What is cheap here: the goods furthest below their normal price.
        var cheap = c.Markets.Where(x => x.Status == GoodStatus.Active).OrderBy(x => x.PriceFarthings / (double)Math.Max(1, g.Good(x.Good).BasePriceFarthings)).Take(3).Select(x => $"[good:{x.Good}]").ToList();
        if (cheap.Count > 0) col.AddChild(TipText("Cheapest here against normal: " + string.Join(", ", cheap)));
        col.AddChild(TipFoot("Click for the town in the Compendium"));
        return (c.Name, col);
    }

    // ---- Glossary terms (their definitions link other terms: the recursive case) ----

    private (string, Control)? TermTip(string id)
    {
        var t = GlossaryPage.Terms.FirstOrDefault(x => x.Term.Equals(id, StringComparison.OrdinalIgnoreCase));
        if (t.Term == null) return null;
        var col = TipColumn();
        // Link other terms and goods in the definition, but not the term itself.
        string body = Rich.Auto(t.Definition);
        body = System.Text.RegularExpressions.Regex.Replace(body, @"\[term:" + System.Text.RegularExpressions.Regex.Escape(t.Term.ToLowerInvariant()) + @"\|([^\]]*)\]", "$1");
        col.AddChild(TipText(body));
        col.AddChild(TipFoot("Click for the Compendium glossary"));
        return (t.Term, col);
    }

    // ---- Works (arts:<building type>) and methods ----

    private (string, Control)? ArtsTip(string id)
    {
        var col = TipColumn();
        var d = _game?.Data;
        var bt = d?.BuildingTypes.FirstOrDefault(b => b.Id == id);
        if (bt != null && _game is { } g)
        {
            var r = d!.Recipes[bt.Recipe];
            string Names(IEnumerable<IRGuild.Sim.Data.GoodQty> q) => string.Join(" and ", q.Select(x => $"[good:{d.Goods[x.Good].Id}]"));
            col.AddChild(TipText(r.Inputs.Length == 0 ? $"Produces {Names(r.Outputs)}" : $"Turns {Names(r.Inputs)} into {Names(r.Outputs)}"));
            var method = g.Sim.DefaultMethod(bt.Id);
            var tech = method == null ? null : TechOfId(method);
            col.AddChild(TipText($"Costs [b]{Ui.Money(tech?.BuildCostPerLevel ?? bt.BuildCostFarthings)}[/b] to build" + (tech != null ? $", using [method:{tech.Id}]" : "")));
            int owned = g.Snap.Buildings.Count(b => b.Type == id && b.Firm == g.Me);
            if (owned > 0) col.AddChild(TipText($"You own {owned}"));
            col.AddChild(TipFoot("Click for its history and methods in the Compendium"));
            return (bt.Name, col);
        }
        var art = IRGuild.Client.ArtsData.Load().Get(id);
        if (art == null) return null;
        col.AddChild(TipText(Rich.Auto(art.Does)));
        var when = art.Year ?? art.InventionYear;
        if (when != null || art.Inventor != "") col.AddChild(TipText((art.Inventor != "" ? art.Inventor : "") + (when != null ? $" ({when})" : "")));
        col.AddChild(TipFoot("Click for the Compendium"));
        return (art.Name, col);
    }

    private (string, Control)? MethodTip(string id)
    {
        var t = TechOfId(id);
        if (t == null || _game is not { } g) return null;
        var col = TipColumn();
        var bt = g.Data.BuildingTypes.FirstOrDefault(b => b.Id == t.BuildingType);
        col.AddChild(TipText($"A method for the [arts:{t.BuildingType}], since {t.FromYear}" + (t.Obsolete ? " (obsolete)" : "")));
        col.AddChild(TipAmounts(("Build cost", Ui.Money(t.BuildCostPerLevel)), ("Monthly wages", Ui.Money(t.WagesPerLevel))));
        if (t.SharePermille > 0) col.AddChild(TipText($"{t.SharePermille / 10.0:0.#}% of British capacity uses it"));
        if (t.PatentUntilYear > g.Snap.Year) col.AddChild(TipText($"Under patent until {t.PatentUntilYear}: a licence is paid on every run"));
        col.AddChild(TipFoot("Click for the Compendium"));
        return (t.Name, col);
    }

    // ---- Houses and Acts ----

    private (string, Control)? HouseTip(string id)
    {
        var f = _game?.Snap.Firms.FirstOrDefault(x => x.Id == id);
        if (f == null || _game is not { } g) return null;
        var col = TipColumn();
        col.AddChild(TipText($"Of [town:{f.HomeCity}]" + (f.Bankrupt ? " · [color=#{UiTheme.Bad.ToHtml(false)}]bankrupt[/color]" : "")));
        col.AddChild(TipText($"Worth about [b]{Ui.Money(f.NetWorth)}[/b] · {g.Snap.Buildings.Count(b => b.Firm == id)} works"));
        col.AddChild(TipFoot("Click for the house in Intelligence"));
        return (f.Name, col);
    }

    private (string, Control)? ActTip(string id)
    {
        var a = _game?.Snap.Politics?.Acts.FirstOrDefault(x => x.Id == id);
        if (a == null) return null;
        var col = TipColumn();
        col.AddChild(TipText(a.PassedYear > 0 ? $"Passed in {a.PassedYear}" : $"{char.ToUpperInvariant(a.Stage[0])}{a.Stage[1..]} · historically {a.HistoricalYear}"));
        if (a.Good != null) col.AddChild(TipText($"Touches [good:{a.Good}]"));
        if (a.ProbabilityNowPermille > 0 && a.PassedYear == 0) col.AddChild(TipText($"Chance of passing now: {a.ProbabilityNowPermille / 10}%"));
        col.AddChild(TipFoot("Click for politics in the Compendium"));
        return (a.Name, col);
    }
}
