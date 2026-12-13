using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using IRGuild.Sim;

namespace IRGuild.Client;

/// <summary>
/// Intelligence › Dispatches (every entry the sim still holds, filterable by house) and The Nation
/// (money market, the temper of the country, Parliament's balance, and the trends in the trade at large).
/// </summary>
public partial class Main
{
    private string _dispatchFilter = "all";

    // ───────────── Dispatches

    private Control InfoDispatches(VBoxContainer list)
    {
        var g = _game!;
        var filters = new HFlowContainer();
        filters.AddThemeConstantOverride("h_separation", 6);
        var opts = new List<(string id, string label)> { ("all", "All"), ("me", "Yours"), ("others", "Rivals'"), ("trade", "The trade") };
        foreach (var f in g.Snap.Firms.Where(f => !g.IsMe(f))) opts.Add((f.Id, f.Name));
        foreach (var (id, label) in opts)
        {
            var b = Ui.Button(label, () => { _dispatchFilter = id; _infoRow = null; ShowInfo(); });
            b.ToggleMode = true;
            b.SetPressedNoSignal(_dispatchFilter == id);
            filters.AddChild(b);
        }
        list.AddChild(filters);

        bool Keep(EventSnapshot e) => _dispatchFilter switch
        {
            "all" => true,
            "me" => e.Firm == g.Me,
            "others" => e.Firm != null && e.Firm != g.Me,
            "trade" => e.Firm == null,
            var id => e.Firm == id,
        };
        var events = g.Snap.Events.Select((e, i) => (e, i)).Where(x => Keep(x.e)).Reverse().ToList();
        if (events.Count == 0) list.AddChild(Ui.Label("No dispatches.", 14, UiTheme.InkSoft));
        int lastMonth = -1;
        foreach (var (e, i) in events)
        {
            int month = (int)(e.Tick / GameClock.DaysPerMonth);
            if (month != lastMonth)
            {
                lastMonth = month;
                list.AddChild(Ui.Label($"{Ui.MonthName(GameClock.MonthOfYear(e.Tick))} {g.Data.Economy.StartYear + e.Tick / GameClock.DaysPerYear}".ToUpperInvariant(), 12, UiTheme.InkSoft));
            }
            bool bad = e.Firm == g.Me && e.Message.StartsWith("Cannot", StringComparison.Ordinal);
            list.AddChild(InfoRow("e" + i.ToString(CultureInfo.InvariantCulture), null, e.Message,
                $"{GameClock.DayOfMonth(e.Tick) + 1} {Ui.MonthName(GameClock.MonthOfYear(e.Tick))[..3]} · {FirmName(e.Firm)}",
                new (string, Color?)[] { (bad ? "refused" : "", bad ? UiTheme.Bad : null) }, new float[] { 70 }));
        }

        var col = Ui.Column(12);
        int idx = _infoRow is { } r && r.StartsWith('e') && int.TryParse(r[1..], out var k) ? k : -1;
        if (idx >= 0 && idx < g.Snap.Events.Count)
        {
            var e = g.Snap.Events[idx];
            InfoTitle(col, "DISPATCH · " + InfoDate(e.Tick).ToUpperInvariant(), e.Message, e.Firm == g.Me ? "Concerning your house." : "Concerning " + FirmName(e.Firm) + ".");
            if (e.Firm != null && e.Firm != g.Me) col.AddChild(InfoLink("houses", e.Firm, "Dossier on " + FirmName(e.Firm)));
        }
        else InfoTitle(col, "DISPATCHES", "News of the trade", "Click a dispatch to read it in full.");
        InfoSection(col, "Tally", "in the dispatches held");
        col.AddChild(InfoNumbers(
            ("Yours", g.Snap.Events.Count(e => e.Firm == g.Me).ToString(CultureInfo.InvariantCulture), null),
            ("Refused orders", g.Snap.Events.Count(e => e.Firm == g.Me && e.Message.StartsWith("Cannot", StringComparison.Ordinal)).ToString(CultureInfo.InvariantCulture), "Commands the clerks could not carry out"),
            ("Rivals'", g.Snap.Events.Count(e => e.Firm != null && e.Firm != g.Me).ToString(CultureInfo.InvariantCulture), null),
            ("The trade", g.Snap.Events.Count(e => e.Firm == null).ToString(CultureInfo.InvariantCulture), "Markets, harvests, Parliament and the money market"),
            ("Since", g.Snap.Events.Count > 0 ? InfoDate(g.Snap.Events[0].Tick) : "–", "Older dispatches are filed away")));
        return col;
    }

    // ───────────── The Nation

    private Control InfoNation(VBoxContainer list)
    {
        var g = _game!;
        var widths = new float[] { 120 };
        var rows = new List<(string id, string name, string desc, string fig)>();
        if (g.Snap.Credit is { } cr)
            rows.Add(("money", "The money market", cr.Conditions.Panic ? (cr.Conditions.PanicLabel ?? "Panic") : "Bank Rate and credit", Permille(cr.Conditions.BankRatePermille)));
        if (g.Snap.Politics is { } pol)
        {
            rows.Add(("temper", "The temper of the country", "Grievance, threat and the price of bread", "threat " + Permille(pol.ThreatPermille)));
            var lead = pol.Factions.OrderByDescending(f => f.SeatsPermille).FirstOrDefault();
            rows.Add(("house", "The House of Commons", "Parties' seats and the bills before it", lead is null ? "–" : $"{lead.Name} {Permille(lead.SeatsPermille)}"));
        }
        int known = g.Snap.Trends.Count(t => t.Announced && t.Active);
        rows.Add(("trends", "The trade at large", "Every known secular trend", $"{known} in effect"));
        list.AddChild(LedgerColumnHeads("", widths, ""));
        foreach (var (id, name, desc, fig) in rows) list.AddChild(InfoRow(id, null, name, desc, new (string, Color?)[] { (fig, null) }, widths));
        string sel = rows.Any(x => x.id == _infoRow) ? _infoRow! : rows[0].id;
        _infoRow = sel;
        return sel switch
        {
            "money" => NationMoney(),
            "temper" => NationTemper(),
            "house" => NationHouse(),
            _ => NationTrends(),
        };
    }

    private Control NationMoney()
    {
        var g = _game!;
        var c = g.Snap.Credit!.Conditions;
        var col = Ui.Column(12);
        InfoTitle(col, "THE NATION", "The money market", c.Panic ? $"{c.PanicLabel ?? "A panic"}: {c.PanicMonthsLeft} months to run, severity {Permille(c.PanicSeverityPermille)}." : "No panic.");
        col.AddChild(InfoFigures(
            ("Bank Rate", Permille(c.BankRatePermille), null),
            ("Usury cap", c.UsuryCapPermille is long u ? Permille(u) : "repealed", null),
            ("Credit on offer", Permille(c.AvailabilityPermille), c.AvailabilityPermille < 900 ? UiTheme.Bad : null)));
        col.AddChild(InfoNumbers(
            ("What credit would cost", Permille(c.ShadowRatePermille), "Bank Rate plus the panic premium, before the usury cap"),
            ("Bills discounted at", Permille(c.BillRatePermille) + (c.BillsExempt ? " (exempt from the cap)" : ""), null),
            ("Overdrafts at", Permille(c.OverdraftRatePermille), null),
            ("Mortgages at", Permille(c.MortgageRatePermille), null),
            ("Trade credit costs", Permille(c.TradeCreditCostPermille), "The implicit cost of buying on suppliers' credit"),
            ("Banks' lending used", Permille(c.UtilisationPermille), null),
            ("Panics so far", c.PanicCount == 0 ? "none" : $"{c.PanicCount}, last in {c.LastPanicYear}: {c.LastPanicBankFailures} of {c.LastPanicBanksAtStart} banks failed", null)));
        var banks = g.Snap.Credit.Banks;
        InfoSection(col, "Banks", $"{banks.Count(b => !b.Failed)} open, {banks.Count(b => b.Failed)} failed");
        foreach (var town in banks.GroupBy(b => b.City).OrderBy(x => x.Key))
            col.AddChild(Ui.Label($"{g.City(town.Key).Name}: " + string.Join(", ", town.Select(b => b.Name + (b.Failed ? $" (failed {b.FailedYear})" : ""))), 14, UiTheme.Ink, true));
        col.AddChild(Ui.Label("Your own accounts, loans and offers are in the Ledger, under Loans.", 13, UiTheme.InkSoft, true));
        return col;
    }

    private Control NationTemper()
    {
        var g = _game!;
        var p = g.Snap.Politics!;
        var col = Ui.Column(12);
        InfoTitle(col, "THE NATION", "The temper of the country", p.Revolution ? "The old order has fallen to revolution." : null);
        col.AddChild(InfoFigures(
            ("Threat of disorder", Permille(p.ThreatPermille), p.ThreatPermille >= 500 ? UiTheme.Bad : null),
            ("Bread index", "×" + (p.BreadIndexPermille / 1000.0).ToString("0.00", CultureInfo.InvariantCulture), null)));
        InfoSection(col, "Grievance", "by group");
        foreach (var gr in p.Grievance.OrderByDescending(x => x.GrievancePermille))
            col.AddChild(BarLine(gr.Name, gr.GrievancePermille));
        if (p.Levers.Count > 0)
        {
            InfoSection(col, "The state's measures");
            col.AddChild(Ui.Label("In force: " + string.Join(", ", p.Levers.Where(l => l.On).Select(l => l.Name)) + ".", 14, UiTheme.Ink, true));
            if (p.Levers.Any(l => !l.On)) col.AddChild(Ui.Label("Not in force: " + string.Join(", ", p.Levers.Where(l => !l.On).Select(l => l.Name)) + ".", 14, UiTheme.InkSoft, true));
        }
        return col;
    }

    private Control NationHouse()
    {
        var g = _game!;
        var p = g.Snap.Politics!;
        var col = Ui.Column(12);
        InfoTitle(col, "THE NATION", "The House of Commons", $"Session month {p.SessionMonth}.");
        InfoSection(col, "Seats", "share of the House");
        foreach (var f in p.Factions.OrderByDescending(x => x.SeatsPermille)) col.AddChild(BarLine(f.Name, f.SeatsPermille));
        var before = p.Acts.Where(a => a.Stage == "Proposed").OrderByDescending(a => a.ProbabilityNowPermille).ToList();
        InfoSection(col, "Bills before the House", $"{before.Count}");
        foreach (var a in before)
            col.AddChild(Ui.Label($"{a.Name}: {Permille(a.ProbabilityNowPermille)} to pass" + (a.Promoter != null ? $" · promoted by {FirmName(a.Promoter)}" : ""), 14, UiTheme.Ink, true));
        var passed = p.Acts.Where(a => a.Stage == "Passed").OrderByDescending(a => a.PassedYear).Take(8).ToList();
        if (passed.Count > 0)
        {
            InfoSection(col, "Acts lately passed");
            foreach (var a in passed) col.AddChild(Ui.Label($"{a.PassedYear}: {a.Name}", 14, UiTheme.InkSoft, true));
        }
        if (p.LastDivision is { } d)
            col.AddChild(Ui.Label($"Last division: {d.Name}, {(d.Passed ? "carried" : "lost")} in {d.Year} (odds were {Permille(d.ProbabilityPermille)}).", 14, UiTheme.Ink, true));
        col.AddChild(Ui.Label("To lobby, propose bills or buy influence, use the card's Parliament tab.", 13, UiTheme.InkSoft, true));
        return col;
    }

    private Control NationTrends()
    {
        var g = _game!;
        var col = Ui.Column(10);
        InfoTitle(col, "THE NATION", "The trade at large", "Every secular trend reported so far, by good. Click through for the good's folio.");
        foreach (var grp in g.Snap.Trends.Where(t => t.Announced).GroupBy(t => t.Good).OrderBy(x => g.Good(x.Key).Name))
        {
            var gd = g.Good(grp.Key);
            var b = Ui.Button(gd.Name + " ›", () => OpenInfo("goods", gd.Id));
            b.Flat = true;
            b.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
            col.AddChild(b);
            foreach (var t in grp.OrderBy(t => t.StartYear))
            {
                string state = t.Active ? "now" : g.Snap.Year > t.EndYear ? "ended" : $"from {t.StartYear}";
                col.AddChild(Ui.Label($"   {t.Name}: {t.Kind} {PctSigned(PerDecade(t.MeanPermille))}/decade, {t.StartYear}–{t.EndYear} ({state})", 13,
                    t.Active ? UiTheme.Ink : UiTheme.InkSoft, true));
            }
        }
        return col;
    }

    /// <summary>A name with a short ink bar for a per-mille share.</summary>
    private static Control BarLine(string name, long permille)
    {
        var row = Ui.Row();
        var l = Ui.Label(name, 14);
        l.CustomMinimumSize = new Vector2(240, 0);
        row.AddChild(l);
        var track = new PanelContainer { CustomMinimumSize = new Vector2(200, 10), SizeFlagsVertical = SizeFlags.ShrinkCenter };
        track.AddThemeStyleboxOverride("panel", UiTheme.Box(new Color("e6dcc4"), UiTheme.Rule, 1, 0, 0, 0));
        var fill = new ColorRect { Color = UiTheme.InkSoft, CustomMinimumSize = new Vector2(200f * Math.Clamp(permille, 0, 1000) / 1000f, 8), SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
        track.AddChild(fill);
        row.AddChild(track);
        row.AddChild(Ui.Label(Permille(permille), 14, UiTheme.InkSoft));
        return row;
    }
}
