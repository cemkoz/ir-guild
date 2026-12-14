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
        void Fill()
        {
            Ui.Clear(holder);
            holder.AddChild(CompendiumBook.SectionHead("Gazetteer", "towns at home, then ports abroad"));
            var rows = Ui.Column(6);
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
                        new Folio.Figure("Your works", works == 0 ? "—" : works.ToString()),
                    };
                Folio.AddRow(rows, List, c.Id, null, c.Name, c.Abroad ? "Port abroad: reached by sea" : "",
                    figs, Folio.Verdict.Neutral, null, () => TownFolio(game, c), Fill);
            }
            var scroll = Ui.Scroll(rows);
            scroll.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
            holder.AddChild(scroll);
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
        mid.AddChild(Folio.Section(2, "Cheap here"));
        foreach (var x in rel.Take(3)) mid.AddChild(Line(game, x.Good, x.ratio));
        cols.AddChild(mid);
        var right = Ui.Column(6);
        right.AddChild(Folio.Section(3, "Dear here"));
        foreach (var x in rel.AsEnumerable().Reverse().Take(3)) right.AddChild(Line(game, x.Good, x.ratio));
        cols.AddChild(right);
        return cols;
    }

    private static Control Line(GameSession game, string good, double ratio)
    {
        var h = new HBoxContainer();
        h.AddChild(CompendiumBook.Picture(CompendiumBook.GoodIcon(good), 26, 26));
        h.AddChild(Ui.Label(game.Good(good).Name, 14));
        var pct = (int)System.Math.Round((ratio - 1) * 100);
        h.AddChild(Ui.Label((pct >= 0 ? "+" : "−") + System.Math.Abs(pct) + "% vs national", 13, pct > 0 ? UiTheme.Bad : UiTheme.Good));
        return h;
    }

    private static string Cap(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];
}
