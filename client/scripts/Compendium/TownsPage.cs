using System.Linq;
using Godot;
using IRGuild.Sim;

namespace IRGuild.Client;

/// <summary>Compendium › Towns: a gazetteer row per town (population, plots, your works); the folio lists plots
/// by kind and the town's cheapest and dearest goods against the national mean.</summary>
public static class TownsPage
{
    private const string List = "compendium-towns";

    public static Control Build(GameSession? game, string? target, CompendiumBook book)
    {
        if (game == null) return GoodsPage.NoGame("The gazetteer fills in once a game is under way.");
        if (target != null) Folio.Open(List, target);
        var holder = new VBoxContainer();
        holder.AddChild(CompendiumBook.SectionHead("Gazetteer"));
        var rows = Ui.Column(6);
        var scroll = Ui.Scroll(rows);
        scroll.HorizontalScrollMode = ScrollContainer.ScrollMode.ShowNever;
        scroll.VerticalScrollMode = ScrollContainer.ScrollMode.Reserve;
        holder.AddChild(scroll);
        void Fill()
        {
            Ui.Clear(rows);
            foreach (var c in game.Snap.Cities.OrderBy(c => c.Abroad).ThenByDescending(c => c.Population))
            {
                int works = game.Snap.Buildings.Count(b => b.City == c.Id && b.Firm == game.Me);
                int free = c.Plots.Count(p => p.Building == null);
                var figs = c.Abroad
                    ? new[] { new Folio.Figure("Region", c.Region ?? "Abroad"), new Folio.Figure("Goods traded", c.Markets.Count(m => m.Status == GoodStatus.Active).ToString()) }
                    : new[]
                    {
                        new Folio.Figure("Population", Ui.Qty(c.Population)),
                        new Folio.Figure("Free plots", $"{free} of {c.Plots.Count}"),
                        new Folio.Figure("Your works", works.ToString()),
                    };
                int index = rows.GetChildCount();
                Folio.AddRow(rows, List, c.Id, null, c.Name, "",
                    figs, Folio.Verdict.Neutral, null, () => TownFolio(game, c), () => CompendiumBook.Refill(scroll, rows, index, Fill));
                if (target == c.Id)
                {
                    target = null;
                    CompendiumBook.ScrollToEntry(scroll, rows.GetChild<Control>(index), 0);
                }
            }
        }
        Fill();
        return holder;
    }

    private static Control TownFolio(GameSession game, IRGuild.Sim.CitySnapshot c)
    {
        var cols = new HBoxContainer();
        cols.AddThemeConstantOverride("separation", 40);
        var left = Ui.Column(6);
        left.AddChild(Folio.Section(1, "Plots"));
        foreach (var k in c.Plots.GroupBy(p => p.Kind))
            left.AddChild(Ui.Label($"{Cap(k.Key)}: {k.Count(p => p.Building == null)} free of {k.Count()}", 14));
        if (c.Plots.Count == 0) left.AddChild(Ui.Label("No plots to build on", 14, UiTheme.InkSoft));
        cols.AddChild(left);

        var rel = c.Markets.Where(m => m.Status == GoodStatus.Active).Select(m =>
        {
            var all = game.Snap.Cities.Where(x => !x.Abroad).SelectMany(x => x.Markets.Where(y => y.Good == m.Good && y.Status == GoodStatus.Active)).ToList();
            long mean = all.Count == 0 ? m.PriceFarthings : all.Sum(y => y.PriceFarthings) / all.Count;
            return (m.Good, ratio: mean == 0 ? 1.0 : (double)m.PriceFarthings / mean);
        }).OrderBy(x => x.ratio).ToList();
        var mid = Ui.Column(6);
        mid.AddChild(Folio.Section(2, "Below British mean"));
        foreach (var x in rel.Where(x => x.ratio < 0.995).Take(3)) mid.AddChild(Line(game, x.Good, x.ratio));
        if (mid.GetChildCount() == 1) mid.AddChild(Ui.Label("None", 14, UiTheme.InkSoft));
        cols.AddChild(mid);
        var right = Ui.Column(6);
        right.AddChild(Folio.Section(3, "Above British mean"));
        foreach (var x in rel.AsEnumerable().Reverse().Where(x => x.ratio > 1.005).Take(3)) right.AddChild(Line(game, x.Good, x.ratio));
        if (right.GetChildCount() == 1) right.AddChild(Ui.Label("None", 14, UiTheme.InkSoft));
        cols.AddChild(right);
        return cols;
    }

    private static Control Line(GameSession game, string good, double ratio)
    {
        var h = new HBoxContainer();
        h.AddChild(CompendiumBook.Picture(CompendiumBook.GoodIcon(good), 26, 26));
        h.AddChild(Ui.Label(game.Good(good).Name, 14, null, true));
        var pct = (int)System.Math.Round((ratio - 1) * 100);
        h.AddChild(Ui.Label((pct >= 0 ? "+" : "−") + System.Math.Abs(pct) + "%", 13, Palette.Prussian));
        return h;
    }

    private static string Cap(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];
}
