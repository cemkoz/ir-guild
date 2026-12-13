using System.Linq;
using Godot;

namespace IRGuild.Client;

/// <summary>Compendium › Glossary: every term that carries a dotted underline elsewhere. Definitions describe the
/// mechanism, not its current tuning, so they stay true while the numbers are calibrated.</summary>
public static class GlossaryPage
{
    private static readonly (string Term, string Definition)[] Terms =
    {
        ("Agency loss", "What a hired manager costs you beyond his salary: output and care lost because the works is not watched by the family. It grows with the size of the firm and is capped."),
        ("Arts", "The methods of making things. Each family of works passes through several methods; newer ones save labour or fuel but cost more capital."),
        ("Batch", "One run of a works' method: a fixed bundle of inputs turned into outputs. Capacity is counted in batches per month."),
        ("Bid–ask spread", "The gap between the price at which a market will sell to you and the price at which it will buy from you. Every round trip pays it."),
        ("Bulk good", "Heavy, cheap goods such as coal, grain and ore. They travel at the lower bulk freight rate but still pay by the ton."),
        ("Carriage", "The cost of moving goods between towns, per ton, set by the mode (road, river, canal, sea, rail) and by congestion on the link."),
        ("Credit limit", "How much the country bank will lend you against your works and stocks. Interest is charged monthly; months in debt beyond the limit lead to ruin."),
        ("Era", "One of four periods (1770–1815, 1815–50, 1850–80, 1880–1914). Each brings its own methods, carriage and look."),
        ("Folio", "The fold-out detail beneath a row. Click any row to open it; one folio is open at a time."),
        ("Insurance", "A premium paid on goods at sea, above the expected loss, that repays you if the ship is lost."),
        ("Market fee", "A small share of the value of every sale or purchase on a town market: the wedge that makes owning both stages of a chain worth something."),
        ("Secular trend", "A slow drift in supply or demand that lasts decades, such as cheaper raw cotton or a growing taste for cloth. Shown as % per decade."),
        ("Span of control", "How many establishments the family can run itself. Beyond it you must hire managers and accept agency loss."),
        ("Upgrade in place", "A new method fitted to an existing works: it keeps its plot but pays the capital cost and stands idle while refitted."),
        ("Vertical integration", "Owning successive stages (spinning and weaving, say). Goods pass between your own works without market fees or the spread."),
    };

    public static Control Build(string? target)
    {
        var col = Ui.Column(4);
        col.AddChild(CompendiumBook.SectionHead("Terms of the trade", $"{Terms.Length} entries"));
        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", 36);
        grid.AddThemeConstantOverride("v_separation", 14);
        foreach (var (term, def) in Terms.OrderBy(t => t.Term, System.StringComparer.Ordinal))
        {
            var t = Ui.Label(term, 16, target != null && term.ToLowerInvariant() == target.ToLowerInvariant() ? Palette.Prussian : UiTheme.Ink);
            t.CustomMinimumSize = new Vector2(240, 0);
            t.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
            grid.AddChild(t);
            grid.AddChild(Ui.Label(def, 15, UiTheme.InkSoft, true));
        }
        var scroll = Ui.Scroll(Ui.Pad(grid, 4));
        scroll.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        col.AddChild(scroll);
        return col;
    }
}
