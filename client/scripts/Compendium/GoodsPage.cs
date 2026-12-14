using System.Linq;
using Godot;
using IRGuild.Sim;

namespace IRGuild.Client;

/// <summary>Compendium › Goods: one row per good (national price, spread between towns, your stock); the folio
/// holds the town-by-town table, what makes it and what uses it.</summary>
public static class GoodsPage
{
    private const string List = "compendium-goods";

    public static Control Build(GameSession? game, string? target, CompendiumBook book)
    {
        if (game == null) return NoGame("Prices, stocks and trades appear here once a game is under way.");
        if (target != null) Folio.Open(List, target);
        var holder = new VBoxContainer();
        void Fill()
        {
            Ui.Clear(holder);
            holder.AddChild(CompendiumBook.SectionHead("Every good traded in Britain", "click a row for the town-by-town table"));
            var rows = Ui.Column(6);
            var catalogue = new GoodsList(game, GoodsView.Compendium);
            foreach (var (section, g) in game.Sectors.Goods(rows, List, catalogue.Items, x => x))
            {
                var prices = game.Snap.Cities.Where(c => !c.Abroad).SelectMany(c => c.Markets.Where(m => m.Good == g.Id && m.Status == GoodStatus.Active).Select(m => m.PriceFarthings)).ToList();
                if (prices.Count == 0)
                {
                    Folio.AddRow(section, List, g.Id, CompendiumBook.GoodIcon(g.Id), g.Name, "No trade here",
                        System.Array.Empty<Folio.Figure>(), Folio.Verdict.Neutral, null, () => GoodFolio(game, g, book), Fill);
                    continue;
                }
                long mean = prices.Sum() / prices.Count, lo = prices.Min(), hi = prices.Max();
                long mine = game.Player.Inventory.Where(i => i.Good == g.Id).Sum(i => i.Quantity);
                long spreadPct = lo > 0 ? (hi - lo) * 100 / lo : 0;
                var figs = new[]
                {
                    new Folio.Figure("Mean price", Ui.Money(mean) + " / " + g.Unit, null, $"Mean of {prices.Count} town markets"),
                    new Folio.Figure("Spread", $"{spreadPct}%", spreadPct > 30 ? UiTheme.Good : null, $"Cheapest {Ui.Money(lo)}, dearest {Ui.Money(hi)}: room for carriage and profit"),
                    new Folio.Figure("Your stock", mine == 0 ? "—" : Ui.Qty(mine) + " " + g.Unit),
                };
                Folio.AddRow(section, List, g.Id, CompendiumBook.GoodIcon(g.Id), g.Name, g.Bulk ? "Bulk: carried at the cheaper freight rate" : "",
                    figs, Folio.Verdict.Neutral, null, () => GoodFolio(game, g, book), Fill);
            }
            catalogue.AddToggle(rows, Fill);
            holder.AddChild(Ui.Scroll(rows));
            holder.GetChild<Control>(holder.GetChildCount() - 1).SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        }
        Fill();
        return holder;
    }

    private static Control GoodFolio(GameSession game, IRGuild.Sim.Data.Good g, CompendiumBook book)
    {
        var cols = new HBoxContainer();
        cols.AddThemeConstantOverride("separation", 40);

        var left = Ui.Column(6);
        left.AddChild(Folio.Section(1, "Town by town"));
        var grid = new GridContainer { Columns = 3 };
        grid.AddThemeConstantOverride("h_separation", 28);
        grid.AddChild(Ui.Label("TOWN", 11, UiTheme.InkSoft));
        grid.AddChild(Ui.Label("PRICE", 11, UiTheme.InkSoft));
        grid.AddChild(Ui.Label("STOCK", 11, UiTheme.InkSoft));
        foreach (var (c, m) in game.Snap.Cities.SelectMany(c => c.Markets.Where(m => m.Good == g.Id && m.Status == GoodStatus.Active).Select(m => (c, m))).OrderBy(x => x.m.PriceFarthings))
        {
            grid.AddChild(Ui.Label(c.Name + (c.Abroad ? " (abroad)" : ""), 14));
            grid.AddChild(Ui.Label(Ui.Money(m.PriceFarthings), 14));
            grid.AddChild(Ui.Label(Ui.Qty(m.Stock), 14, UiTheme.InkSoft));
        }
        left.AddChild(grid);
        cols.AddChild(left);

        var right = Ui.Column(6);
        int gi = game.Data.GoodIndex(g.Id);
        var makes = game.Data.Recipes.Where(r => r.Outputs.Any(o => o.Good == gi)).ToList();
        var uses = game.Data.Recipes.Where(r => r.Inputs.Any(i => i.Good == gi)).ToList();
        right.AddChild(Folio.Section(2, "Made by"));
        right.AddChild(Ui.Label(makes.Count == 0 ? "Imported or grown abroad" : string.Join(", ", makes.Select(r => r.Name)), 14, UiTheme.Ink, true));
        right.AddChild(Folio.Section(3, "Used in"));
        right.AddChild(Ui.Label(uses.Count == 0 ? "Sold to households" : string.Join(", ", uses.Select(r => r.Name)), 14, UiTheme.Ink, true));
        var arts = ArtsData.Load().Methods.Where(m => m.OutputGood == g.Id).ToList();
        if (arts.Count > 0)
        {
            right.AddChild(Folio.Section(4, "Methods of making it"));
            var link = new LinkButton { Text = $"{arts.Count} methods in the Arts ↗", FocusMode = Control.FocusModeEnum.None };
            link.AddThemeColorOverride("font_color", Palette.Prussian);
            link.Pressed += () => book.Go("arts:" + arts[0].Family);
            right.AddChild(link);
        }
        cols.AddChild(right);
        return cols;
    }

    internal static Control NoGame(string text)
    {
        var c = Ui.Column(12);
        c.AddChild(Ui.Spacer(0, 40));
        c.AddChild(CompendiumBook.Italic(text, 18, UiTheme.InkSoft, true));
        return c;
    }
}
