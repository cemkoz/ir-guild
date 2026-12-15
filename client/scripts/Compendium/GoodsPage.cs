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
        holder.AddChild(CompendiumBook.SectionHead("British markets"));
        var rows = Ui.Column(6);
        var scroll = Ui.Scroll(rows);
        scroll.HorizontalScrollMode = ScrollContainer.ScrollMode.ShowNever;
        scroll.VerticalScrollMode = ScrollContainer.ScrollMode.Reserve;
        holder.AddChild(scroll);
        float anchor = 0;
        void Fill()
        {
            Ui.Clear(rows);
            var catalogue = new GoodsList(game, GoodsView.Compendium);
            if (target != null && game.Data.Goods.FirstOrDefault(x => x.Id == target) is { } wanted)
                game.Sectors.Reveal(List, wanted.Sector);
            foreach (var (section, g) in game.Sectors.Goods(rows, List, catalogue.Items, x => x))
            {
                var prices = game.Snap.Cities.Where(c => !c.Abroad).SelectMany(c => c.Markets.Where(m => m.Good == g.Id && m.Status == GoodStatus.Active).Select(m => m.PriceFarthings)).ToList();
                long mean = prices.Count == 0 ? 0 : prices.Sum() / prices.Count;
                long lo = prices.DefaultIfEmpty().Min(), hi = prices.DefaultIfEmpty().Max();
                long mine = game.Player.Inventory.Where(i => i.Good == g.Id).Sum(i => i.Quantity);
                long spreadPct = lo > 0 ? (hi - lo) * 100 / lo : 0;
                var figs = new[]
                {
                    new Folio.Figure("Mean price", prices.Count == 0 ? "—" : Ui.UnitPrice(mean, g), null, prices.Count == 0 ? "No British market" : $"Mean of {prices.Count} British markets"),
                    new Folio.Figure("Spread", lo == 0 ? "—" : $"{spreadPct}%", null, lo == 0 ? null : $"{Ui.UnitPrice(lo, g)} to {Ui.UnitPrice(hi, g)} before freight"),
                    new Folio.Figure("Your stock", Ui.Qty(mine) + " " + g.Unit),
                };
                int index = section.GetChildCount();
                Folio.AddRow(section, List, g.Id, CompendiumBook.GoodIcon(g.Id), g.Name, prices.Count == 0 ? "No trade here" : g.Bulk ? "Bulk freight" : "",
                    figs, Folio.Verdict.Neutral, null, () => GoodFolio(game, g, book), () =>
                    {
                        target = g.Id;
                        anchor = section.GetChild<Control>(index).GlobalPosition.Y - scroll.GlobalPosition.Y;
                        Fill();
                    });
                if (target == g.Id)
                {
                    target = null;
                    CompendiumBook.ScrollToEntry(scroll, section.GetChild<Control>(index), anchor);
                }
            }
            catalogue.AddToggle(rows, Fill);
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
        void Number(string value, int size, Color? ink = null)
        {
            var cell = Ui.Label(value, size, ink);
            cell.HorizontalAlignment = HorizontalAlignment.Right;
            grid.AddChild(cell);
        }
        Number("PRICE / " + Ui.PerUnit(g).ToUpperInvariant(), 12, UiTheme.InkSoft);
        Number("STOCK · " + g.Unit.ToUpperInvariant(), 12, UiTheme.InkSoft);
        foreach (var (c, m) in game.Snap.Cities.SelectMany(c => c.Markets.Where(m => m.Good == g.Id && m.Status == GoodStatus.Active).Select(m => (c, m))).OrderBy(x => x.m.PriceFarthings))
        {
            grid.AddChild(Ui.Label(c.Name + (c.Abroad ? " · abroad" : ""), 14, null, true));
            Number(Ui.Money(m.PriceFarthings * Ui.Lot(g)), 14);
            Number(Ui.Qty(m.Stock), 14, UiTheme.InkSoft);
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
            var link = new LinkButton { Text = $"{arts.Count} methods in the Arts ↗", FocusMode = Control.FocusModeEnum.All };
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
