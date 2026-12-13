using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using IRGuild.Sim;
using IRGuild.Client.Widgets;

namespace IRGuild.Client;

/// <summary>
/// Entry booms and slumps (ADR-021) as trade rumours: a town's trade in a good that has paid above the hurdle for long enough draws
/// talk of new works (HazardPermillePerYear &gt; 0); one that has lost money draws talk of closures (&lt; 0). A boom or slump that has
/// happened shows as fact (CapacityPermille ≠ 1000). Shown on the commodity page, the town page and your works' accounts.
/// </summary>
public partial class Main
{
    /// <summary>Booms worth reporting: talk (non-zero hazard) or a boom/slump that has changed capacity. Strongest first.</summary>
    private List<SectorBoomSnapshot> TradeTalk(Func<SectorBoomSnapshot, bool> where) =>
        (_game!.Snap.Booms ?? Array.Empty<SectorBoomSnapshot>())
            .Where(b => b.HazardPermillePerYear != 0 || b.CapacityPermille != 1000)
            .Where(where)
            .OrderByDescending(b => Math.Abs(b.HazardPermillePerYear)).ThenByDescending(b => Math.Abs(b.CapacityPermille - 1000))
            .ThenBy(b => b.City, StringComparer.Ordinal).ThenBy(b => b.Good, StringComparer.Ordinal)
            .ToList();

    private static string TalkPct(long permille) => (Math.Abs(permille) / 10.0).ToString(Math.Abs(permille) < 100 ? "0.#" : "0", CultureInfo.InvariantCulture) + "%";

    /// <summary>Title, figure and note for one town × good, in the voice of the trade.</summary>
    private (string title, string rate, string note, Certainty certainty, bool rising) TalkLine(SectorBoomSnapshot b, bool showTown, bool showGood)
    {
        var g = _game!;
        string good = g.Good(b.Good).Name.ToLowerInvariant();
        string where = showTown ? g.City(b.City).Name : "";
        string what = showGood && showTown ? $"{good}, {where}" : showGood ? good : where;
        string excess = b.ExcessReturnPermille >= 0 ? $"{TalkPct(b.ExcessReturnPermille)} a year above the bank rate" : $"{TalkPct(b.ExcessReturnPermille)} a year below the bank rate";
        string run = $"{b.RunMonths} months";
        if (b.HazardPermillePerYear > 0)
            return ($"Talk of new works{(what != "" ? ": " + what : "")}", $"~{TalkPct(b.HazardPermillePerYear)}/yr",
                $"returns {excess} for {run} · coffee-house talk", Certainty.Rumour, true);
        if (b.HazardPermillePerYear < 0)
            return ($"Talk of closures{(what != "" ? ": " + what : "")}", $"~{TalkPct(b.HazardPermillePerYear)}/yr",
                $"returns {excess} for {run} · coffee-house talk", Certainty.Rumour, false);
        bool up = b.CapacityPermille > 1000;
        string since = b.LastEventYear is int y ? $" in {y}" : "";
        return ($"{(up ? "New works came in" : "Works closed")}{(what != "" ? ": " + what : "")}", $"{(up ? "+" : "−")}{TalkPct(b.CapacityPermille - 1000)} capacity",
            (up ? $"newcomers{since} make {Ui.Qty(b.EntrantOutputPerMonth)} {g.Good(b.Good).Unit} a month" : $"the trade shrank{since}") + " · reported in the trade", Certainty.Confirmed, up);
    }

    /// <summary>Commodity page: rumour and fact cards across every town that trades in the good.</summary>
    private void AddTradeTalkCards(VBoxContainer into, string goodId, int max)
    {
        var talk = TradeTalk(b => b.Good == goodId);
        foreach (var b in talk.Take(max))
        {
            var (title, rate, note, certainty, rising) = TalkLine(b, showTown: true, showGood: false);
            var card = new TrendCard(certainty, title, rate, note, rising);
            card.TooltipText = TalkTip(b);
            into.AddChild(card);
        }
        if (talk.Count > max) into.AddChild(Kit.Label($"…and talk in {talk.Count - max} more towns.", Kit.Italic, 16, Palette.InkSoft));
    }

    /// <summary>Town and works pages: the same lines as plain ledger text.</summary>
    private void AddTradeTalkLines(VBoxContainer col, List<SectorBoomSnapshot> talk, bool showTown, bool showGood)
    {
        foreach (var b in talk)
        {
            var (title, rate, note, certainty, _) = TalkLine(b, showTown, showGood);
            var l = Ui.Label($"{title} · {rate} · {note}", 14, certainty == Certainty.Rumour ? UiTheme.InkSoft : UiTheme.Ink, true);
            l.TooltipText = TalkTip(b);
            l.MouseFilter = MouseFilterEnum.Pass;
            col.AddChild(l);
        }
    }

    private static string TalkTip(SectorBoomSnapshot b) =>
        b.HazardPermillePerYear > 0
            ? "When a trade pays well for long enough, newcomers build. The longer and richer the run, the likelier they come within the year; their output then bids up inputs and pushes the price down."
            : b.HazardPermillePerYear < 0
                ? "A trade that loses money for long enough sheds works: newcomers leave first, then the town's own workshops shrink."
                : "Capacity in this town's trade against its trend; newcomers stay only while they pay.";
}
