using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using IRGuild.Sim;
using IRGuild.Sim.Lines;
using IRGuild.Sim.Politics;

namespace IRGuild.Client;

/// <summary>
/// The Ledger's Canals &amp; Railways section (ADR-022): every line project with its stage, your stake and your dividend;
/// the folio of the selected project lets you promote it (pay for the Bill), subscribe capital, or lobby its Act.
/// </summary>
public partial class Main
{
    private static readonly long[] LineStakes = { 100, 500, 1_000, 5_000, 20_000 };   // pounds

    private static string StageName(string stage) => stage switch
    {
        "bill" => "Bill before Parliament",
        "building" => "Building",
        "open" => "Open",
        _ => "Not yet promoted",
    };

    private static long MyStake(GameSession g, LineSnapshot l) => l.Subscriptions.Where(s => s.Firm == g.Me).Sum(s => s.Farthings);

    /// <summary>Your share of last month's net revenue: pro rata to subscribed capital over the company's capital now.</summary>
    private static long MyDividend(GameSession g, LineSnapshot l)
    {
        long mine = MyStake(g, l);
        if (mine <= 0 || l.Stage != "open" || l.CapitalNowFarthings <= 0) return 0;
        return (long)((decimal)l.RevenueLastMonthFarthings * mine / l.CapitalNowFarthings);
    }

    private Control LedgerLines(VBoxContainer list)
    {
        var g = _game!;
        var lines = g.Snap.Lines;
        if (lines is null || lines.Count == 0) return EmptyFolio("No projects", "No canals or railways proposed.");
        var widths = new float[] { 150, 110, 100 };
        long stakes = lines.Sum(l => MyStake(g, l)), divs = lines.Sum(l => MyDividend(g, l));
        list.AddChild(Ui.Italic($"Your stakes {Ui.Money(stakes)} · dividends last month {Ui.Money(divs)}", 15, UiTheme.InkSoft));

        void Group(string head, IEnumerable<LineSnapshot> ls)
        {
            var items = ls.ToList();
            if (items.Count == 0) return;
            list.AddChild(LedgerColumnHeads(head, widths, "STAGE", "YOUR STAKE", "DIVIDEND"));
            foreach (var l in items)
            {
                long mine = MyStake(g, l), div = MyDividend(g, l);
                string when = l.Stage switch
                {
                    "open" => $"opened {l.OpenedYear}",
                    "building" when l.OpensTick is long t => $"opens about {TickDate(t)}",
                    "bill" => "Act before Parliament",
                    _ => l.AvailableYear > g.Snap.Year ? $"can be promoted from {l.AvailableYear}" : "can be promoted now",
                };
                list.AddChild(LedgerRow("line" + l.Id, null, l.Name, $"{(l.Kind == "canal" ? "Canal" : "Railway")} · {RouteText(g, l)} · {when}",
                    new (string, Color?)[]
                    {
                        (StageName(l.Stage), l.Stage == "bill" ? Palette.Umber : null),
                        (Ui.Money(mine), mine > 0 ? null : UiTheme.InkSoft),
                        (mine > 0 && l.Stage == "open" ? (div > 0 ? "+" : "") + Ui.Money(div) : "–", div > 0 ? UiTheme.Good : UiTheme.InkSoft),
                    }, widths));
            }
        }
        Group("YOUR LINES", lines.Where(l => MyStake(g, l) > 0));
        Group("SEEKING CAPITAL", lines.Where(l => MyStake(g, l) == 0 && l.Stage is "bill" or "building"));
        Group("OPEN", lines.Where(l => MyStake(g, l) == 0 && l.Stage == "open"));
        Group("PROJECTED", lines.Where(l => MyStake(g, l) == 0 && l.Stage == "unpromoted").OrderBy(l => l.AvailableYear));

        var sel = lines.FirstOrDefault(l => "line" + l.Id == _ledgerRow)
            ?? lines.FirstOrDefault(l => MyStake(g, l) > 0) ?? lines.FirstOrDefault(l => l.Stage is "bill" or "building") ?? lines[0];
        _ledgerRow = "line" + sel.Id;
        return LineFolio(sel);
    }

    private static string RouteText(GameSession g, LineSnapshot l) => string.Join(", ", l.Links.Select(k =>
    {
        var p = k.Split('-');
        return p.Length == 2 ? $"{g.City(p[0]).Name}–{g.City(p[1]).Name}" : k;
    }));

    private Control LineFolio(LineSnapshot l)
    {
        var g = _game!;
        long mine = MyStake(g, l);
        long left = Math.Max(0, l.CapitalFarthings - l.SubscribedFarthings);
        var col = FolioHead(l.Kind == "canal" ? "CANAL" : "RAILWAY", l.Name,
            $"{RouteText(g, l)}. {StageName(l.Stage)}.");   // Notes carry calibration sources, not player text
        col.AddChild(Figs(("CAPITAL", Ui.Money(l.Stage == "open" ? l.CapitalNowFarthings : l.CapitalFarthings), UiTheme.Ink),
            ("SUBSCRIBED", Ui.Money(l.SubscribedFarthings), UiTheme.Ink),
            ("YOUR STAKE", Ui.Money(mine), UiTheme.Ink),
            ("BUILD", l.BuildMonths % 12 == 0 ? $"{l.BuildMonths / 12} yr" : $"{l.BuildMonths} mo", UiTheme.Ink)));

        switch (l.Stage)
        {
            case "unpromoted":
                if (l.AvailableYear > g.Snap.Year)
                    col.AddChild(Ui.Label($"Surveyors think the scheme cannot be carried before {l.AvailableYear}.", 14, UiTheme.InkSoft, true));
                else
                {
                    col.AddChild(Ui.Label($"Promote it: pay {Ui.Money(l.ActFeeFarthings)} for the survey, the engineer's estimate and the private Bill. "
                        + "The Bill then goes before Parliament, where you and others can hasten or block it; once the Act passes, the line is built with subscribed capital.", 14, UiTheme.InkSoft, true));
                    var b = Ui.Button($"Promote the {(l.Kind == "canal" ? "canal" : "railway")} ({Ui.Money(l.ActFeeFarthings)})",
                        () => g.Do(new PromoteLineCommand(g.Tick, g.Me, l.Id)));
                    b.Disabled = g.Player.Cash < l.ActFeeFarthings;
                    if (b.Disabled) b.TooltipText = $"Requires {Ui.Money(l.ActFeeFarthings)} in cash. You hold {Ui.Money(g.Player.Cash)}.";
                    col.AddChild(b);
                }
                break;
            case "bill":
                var act = l.ActId is { } id ? g.Snap.Politics?.Acts.FirstOrDefault(a => a.Id == id) : null;
                col.AddChild(Ui.Label((l.Promoter == g.Me ? "You promoted this Bill. " : l.Promoter is { } p ? $"Promoted by {FirmName(g, p)}. " : "")
                    + (act != null ? $"Chance it passes this session: {ParliamentPanel.Pct(act.ProbabilityNowPermille)}." : ""), 14, UiTheme.InkSoft, true));
                if (l.ActId is { } actId)
                {
                    var row = Ui.Row();
                    row.AddChild(Ui.Button("Lobby for the Bill (£100)", () => g.Do(new LobbyCommand(g.Tick, g.Me, actId, "aye", 100 * 960)), "Hastens the Act"));
                    row.AddChild(Ui.Button("Lobby against (£100)", () => g.Do(new LobbyCommand(g.Tick, g.Me, actId, "no", 100 * 960)), "Delays or blocks the Act"));
                    row.AddChild(Ui.Button("In Parliament ›", () => { CloseLedger(); _tabs.CurrentTab = 4; }));
                    col.AddChild(row);
                }
                SubscribeRow(col, l, left);
                break;
            case "building":
                col.AddChild(Ui.Label(l.OpensTick is long t ? $"Under construction; the engineer expects it to open about {TickDate(t)}." : "Under construction.", 14, UiTheme.InkSoft, true));
                SubscribeRow(col, l, left);
                break;
            default:
                long div = MyDividend(g, l);
                col.AddChild(Figs(("NET REVENUE / MO", Ui.Money(l.RevenueLastMonthFarthings), UiTheme.Ink),
                    ("YOUR DIVIDEND / MO", mine > 0 ? (div > 0 ? "+" : "") + Ui.Money(div) : "–", div > 0 ? UiTheme.Good : UiTheme.InkSoft),
                    ("YIELD / YR", l.CapitalNowFarthings > 0 ? (l.RevenueLastMonthFarthings * 12m * 100 / l.CapitalNowFarthings).ToString("0.0", CultureInfo.InvariantCulture) + "%" : "–", UiTheme.Ink)));
                col.AddChild(Ui.Label($"Open since {l.OpenedYear}. Tolls are shared among the subscribers in proportion to their capital; outside investors hold the rest. "
                    + "Subscriptions close once a line is open.", 14, UiTheme.InkSoft, true));
                break;
        }
        if (l.Subscriptions.Count > 0)
        {
            col.AddChild(Ui.Heading("Subscribers"));
            foreach (var s in l.Subscriptions.OrderByDescending(s => s.Farthings))
                {
                var ink = s.Firm == g.Me ? UiTheme.Ink : UiTheme.InkSoft;
                var amount = Ui.Label(Ui.Money(s.Farthings), 14, ink);
                amount.HorizontalAlignment = HorizontalAlignment.Right;
                col.AddChild(Ui.Row(Ui.Label(FirmName(g, s.Firm), 14, ink, true), amount));
            }
        }
        return Ui.Scroll(col);
    }

    private void SubscribeRow(VBoxContainer col, LineSnapshot l, long left)
    {
        var g = _game!;
        if (left <= 0) { col.AddChild(Ui.Label("Fully subscribed.", 14, UiTheme.InkSoft)); return; }
        col.AddChild(Ui.Label($"{Ui.Money(left)} of capital still to be raised. Your money is locked in until the line pays dividends; it counts toward what banks will lend against.", 14, UiTheme.InkSoft, true));
        var row = new HFlowContainer();
        row.AddThemeConstantOverride("h_separation", 8);
        row.AddThemeConstantOverride("v_separation", 6);
        foreach (long pounds in LineStakes)
        {
            long f = Math.Min(pounds * 960, left);
            var b = Ui.Button($"Subscribe {Ui.Money(f)}", () => g.Do(new SubscribeLineCommand(g.Tick, g.Me, l.Id, f)));
            b.Disabled = g.Player.Cash < f;
            if (b.Disabled) b.TooltipText = $"Requires {Ui.Money(f)} in cash. You hold {Ui.Money(g.Player.Cash)}.";
            row.AddChild(b);
            if (f == left) break;
        }
        col.AddChild(row);
    }

    private static string FirmName(GameSession g, string firmId) => g.Snap.Firms.FirstOrDefault(f => f.Id == firmId)?.Name ?? firmId;
}
