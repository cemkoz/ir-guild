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
        var target = Ui.Label(Ui.Qty(gr.Target), 18, Palette.Prussian);
        target.AddThemeFontOverride("font", Kit.Bold);
        _cityBody.AddChild(Ui.Row(Ui.Caps("Growth target"), target));
        if (gr.Civic is { } civ) CivicSection(c, civ);

        var people = Section("Population");
        long total = Math.Max(1, gr.BasePeople + gr.WorksPeople);
        float share = gr.WorksPeople / (float)total;
        var bar = new Control { CustomMinimumSize = new Vector2(0, Kit.Px(10)) };
        bar.Draw += () =>
        {
            bar.DrawRect(new Rect2(0, 0, bar.Size.X, bar.Size.Y), Palette.PaperDeep);
            bar.DrawRect(new Rect2(0, 0, bar.Size.X * share, bar.Size.Y), Palette.Prussian);
        };
        people.AddChild(bar);
        Fact(people, "Drawn by the works", Ui.Qty(gr.WorksPeople), "Workers and families supported by local payrolls, before the effect of local conditions.");
        Fact(people, "Rest of town", Ui.Qty(gr.BasePeople), "Trade, services and natural growth.");
        Fact(people, "Pull", Times(gr.PullPermille), "Wages, provisions and amenities multiply the population the town can support.");

        var terms = Section("What draws people here");
        Fact(terms, "Wages", Times(gr.WagePermille), "Local wages relative to their trend. Hiring more hands per resident raises wages.");
        Fact(terms, "Provisions", Times(gr.ProvisionsPermille), "Cheaper grain, coal, cloth, hardware and cutlery attract residents.");
        Fact(terms, "Amenities", Times(gr.AmenityPermille), "Civic spending on paving, water and lighting.");

        var plots = Section("Plots by population");
        var next = gr.UpcomingPlots.Take(3).ToList();
        if (next.Count == 0) plots.AddChild(Ui.Label("All plots open.", 14, UiTheme.InkSoft));
        foreach (var plot in next)
            Fact(plots, PlotKindText(plot.Id) + " plot", Ui.Qty(plot.Population),
                plot.Population <= gr.Target ? "Within the current growth target." : "Beyond the current growth target.");
        if (gr.UpcomingPlots.Count > next.Count)
            plots.AddChild(Ui.Label($"{gr.UpcomingPlots.Count - next.Count} further plots", 13, UiTheme.InkSoft));
        if (gr.NextEditionAt > 0)
            Fact(plots, "Next town plan", Ui.Qty(gr.NextEditionAt), $"Current edition · {(gr.Edition == 0 ? 1770 : gr.Edition)}");

        var gifts = Section("Civic gifts");
        if (gr.AmenityFull > 0) Fact(gifts, "Amenities funded", $"{Ui.Money(gr.Amenity)} / {Ui.Money(gr.AmenityFull)}");
        if (gr.Fund > 0) Fact(gifts, "Awaiting expenditure", Ui.Money(gr.Fund));
        gifts.AddChild(Ui.Label("Paving, water and lighting raise amenities and family standing.", 14, UiTheme.InkSoft, true));
        var gives = new HFlowContainer();
        gives.AddThemeConstantOverride("h_separation", Kit.Px(8));
        foreach (long pounds in new long[] { 100, 500, 1_000, 5_000 })
        {
            long cost = pounds * 960;
            bool beyond = cost > g.Player.Cash + g.Player.CreditLimit;
            gives.AddChild(Ui.Button("Give " + Ui.Money(cost), () => g.Do(new FundTownCommand(g.Tick, g.Me, c.Id, cost)),
                beyond ? "Exceeds your available cash and credit." : null, beyond));
        }
        gifts.AddChild(gives);
        foreach (var gift in gr.Gifts.OrderByDescending(x => x.Farthings))
        {
            var firm = g.Snap.Firms.FirstOrDefault(f => f.Id == gift.Firm);
            Fact(gifts, gift.Firm == g.Me ? "Your house" : firm?.Name ?? gift.Firm, Ui.Money(gift.Farthings));
        }

        VBoxContainer Section(string title)
        {
            var box = new PanelContainer();
            box.AddThemeStyleboxOverride("panel", Folio.RowBox(false));
            var section = Ui.Column(3);
            section.AddChild(Ui.Caps(title, 12, Palette.Prussian));
            box.AddChild(section);
            _cityBody.AddChild(box);
            return section;
        }

        static void Fact(Container section, string name, string value, string? tip = null)
        {
            var row = Ui.Row(Ui.Label(name, 15, null, true), Kit.Label(value, Kit.Bold, 18, Palette.Ink));
            if (tip != null) row.TooltipText = tip;
            section.AddChild(row);
        }
    }
}
