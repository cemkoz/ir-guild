using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using IRGuild.Client.Widgets;
using IRGuild.Sim;
using IRGuild.Sim.Commands;

namespace IRGuild.Client;

/// <summary>
/// Town card › Growth (ADR-026): why the town is growing. People drawn by the works' payrolls against the rest,
/// the three pull terms (wages, provisions, amenity), the next plots and the next edition of the town plan,
/// and "Give to the town" (fund_town, counted as philanthropy).
/// </summary>
public partial class Main
{
    private static string Times(long permille) => "×" + (permille / 1000.0).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);

    private void TownGrowth(CitySnapshot c)
    {
        var g = _game!;
        var gr = c.Growth;
        if (gr is null)
        {
            _cityBody.AddChild(Ui.Label("This town grows at its own pace; nothing you build here changes it.", 14, UiTheme.InkSoft, true));
            return;
        }
        // The band (PR 168): history's path this month, and how far play can move the town from it.
        if (gr.Census > 0)
            _cityBody.AddChild(Ui.Label($"Historically about {Ui.Qty(gr.Census)} souls by now; your town can range from {Ui.Qty(gr.MinTarget)} to {Ui.Qty(gr.MaxTarget)}.",
                14, UiTheme.InkSoft, true));

        if (gr.Civic is { } civ) CivicSection(c, civ);

        // People: the works' payrolls against the rest of the town.
        Section("Where the people come from");
        long total = Math.Max(1, gr.BasePeople + gr.WorksPeople);
        float share = gr.WorksPeople / (float)total;
        var bar = new Control { CustomMinimumSize = new Vector2(0, Kit.Px(12)) };
        bar.Draw += () =>
        {
            bar.DrawRect(new Rect2(0, 0, bar.Size.X, bar.Size.Y), Palette.PaperDeep);
            bar.DrawRect(new Rect2(0, 0, bar.Size.X * share, bar.Size.Y), Palette.Prussian);
        };
        _cityBody.AddChild(bar);
        _cityBody.AddChild(Folio.Numbers(
            ("Drawn by the works", Ui.Qty(gr.WorksPeople), "Hands and their families the works' payrolls support, before the pull below. Paying over the town rate in a works' folio weighs its payroll more."),
            ("The rest of the town", Ui.Qty(gr.BasePeople), "Trade, service and the countryside's natural growth"),
            ("Pull", Times(gr.PullPermille), "Wages × provisions × amenity: multiplies both")));

        // The three pull terms.
        Section("What draws people here");
        Term("Wages", gr.WagePermille, "Wages here against the town's own trend: they rise when the works here hire many hands per head.");
        Term("Provisions", gr.ProvisionsPermille, "The cost of living here (grain, coal, cloth, hardware, cutlery) against the average British town. Making or shipping cheap goods here draws people.");
        Term("Amenity", gr.AmenityPermille, gr.AmenityFull > 0
            ? $"Civic works: {Ui.Money(gr.Amenity)} of the {Ui.Money(gr.AmenityFull)} a town this size needs." + (gr.Fund > 0 ? $" {Ui.Money(gr.Fund)} in the fund, still to be spent." : "")
            : "Civic works: paving, water, lighting.");

        // Plots and the plan.
        Section("What growth opens");
        var next = gr.UpcomingPlots.Take(3).ToList();
        if (next.Count == 0) _cityBody.AddChild(Ui.Label("Every plot in the town plan is open.", 14, UiTheme.InkSoft, true));
        foreach (var p in next)
            _cityBody.AddChild(Ui.Label($"A {PlotKindText(p.Id).ToLowerInvariant()} plot at {Ui.Qty(p.Population)} souls" +
                (p.Population <= gr.Target ? " (on the way)" : ""), 15, p.Population <= gr.Target ? UiTheme.Ink : UiTheme.InkSoft, true));
        if (gr.UpcomingPlots.Count > next.Count) _cityBody.AddChild(Ui.Label($"…and {gr.UpcomingPlots.Count - next.Count} more beyond.", 13, UiTheme.InkSoft));
        string edition = gr.Edition == 0 ? "the 1770 plan" : $"the {gr.Edition} plan";
        _cityBody.AddChild(Ui.Label(gr.NextEditionAt > 0
            ? $"The town is drawn on {edition}; it is redrawn at {Ui.Qty(gr.NextEditionAt)} souls."
            : $"The town is drawn on {edition}, its last.", 14, UiTheme.InkSoft, true));

        // Gifts and the give button.
        Section("Give to the town");
        _cityBody.AddChild(Ui.Label("Spent on paving, water and lighting over the coming months: it raises amenity, and the family's standing as philanthropy.", 14, UiTheme.InkSoft, true));
        var p0 = g.Player;
        long spend = p0.Cash + p0.CreditLimit;
        var gives = new HFlowContainer();
        gives.AddThemeConstantOverride("h_separation", Kit.Px(8));
        foreach (long pounds in new long[] { 100, 500, 1_000, 5_000 })
        {
            long f = pounds * 960;
            string city = c.Id;
            gives.AddChild(Ui.Button("Give " + Ui.Money(f), () => g.Do(new FundTownCommand(g.Tick, g.Me, city, f)), null, spend < f));
        }
        _cityBody.AddChild(gives);
        foreach (var gift in gr.Gifts.OrderByDescending(x => x.Farthings))
        {
            var firm = g.Snap.Firms.FirstOrDefault(f => f.Id == gift.Firm);
            bool me = gift.Firm == g.Me;
            _cityBody.AddChild(Ui.Label($"{(me ? "Your house" : firm?.Name ?? gift.Firm)} has given {Ui.Money(gift.Farthings)}", 14, me ? UiTheme.Gold : UiTheme.InkSoft));
        }

        void Section(string t)
        {
            _cityBody.AddChild(new Control { CustomMinimumSize = new Vector2(0, Kit.Px(6)) });
            _cityBody.AddChild(Kit.Label(t.ToUpperInvariant(), Kit.Caps, 13, Palette.InkSoft));
        }
        void Term(string name, long permille, string why)
        {
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", Kit.Px(10));
            var n = Kit.Label(name, Kit.Serif, 18, Palette.Ink);
            n.CustomMinimumSize = new Vector2(Kit.Px(110), 0);
            row.AddChild(n);
            var v = Kit.Label(Times(permille), Kit.Bold, 18, permille > 1020 ? Palette.ProfitText : permille < 980 ? Palette.LossText : Palette.Ink);
            v.CustomMinimumSize = new Vector2(Kit.Px(60), 0);
            row.AddChild(v);
            var w = Kit.Label(why, Kit.Italic, 15, Palette.InkSoft, true);
            w.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            row.AddChild(w);
            _cityBody.AddChild(row);
        }
    }
}
