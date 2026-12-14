using System;
using System.Linq;
using Godot;

namespace IRGuild.Client;

/// <summary>
/// Guided first year (docs/art/ui-menu-spec.md §3): letters from the senior clerk, one task each, ticked off
/// from what the player has actually done. Client-side only; it sends no commands and can be dismissed at any time.
/// The letter sits top-left over the map, in the Dispatches panel's style.
/// </summary>
public partial class Main
{
    private bool _tutorialPending;          // set by the menu; the letters start with the next game
    private int _tutStep = -1;              // -1 = no guided game
    private bool _tutStepDone;
    private bool _tutSawPriceBook;
    private int _tutBuildings, _tutRoutes;
    private long _tutStartTick;
    private PanelContainer? _tutPanel;

    private sealed record Letter(string Title, string Body, string Task, Func<Main, bool> Done);

    private Letter[] Letters()
    {
        var g = _game!;
        string home = g.Data.Cities[g.Data.CityIndex(g.Player.HomeCity)].Name;
        var start = IRGuild.Sim.StartSpec.Parse(g.StartOption);
        bool gentry = start.Preset == "gentry";
        bool moved = start.Town != null;
        string works = moved
            ? $"Look at the estimated profit in each folio. Check that {home} can supply the materials your new works needs."
            : gentry
            ? "Your estate farm and coal pit already run. With little cash in hand, a small works that uses your own coal, or a second pit, is the cautious step; the Treasury shows what credit you have."
            : "Cotton is the trade of this town. A spinning mill turns raw cotton into yarn; a weaving shed turns yarn into cloth. Look at the estimated profit in each folio before you commit.";
        string route = moved
            ? $"Compare prices in the Price-Current. Send goods from {home} to a dearer market, allowing for carriage."
            : gentry
            ? "Coal is heavy and cheap; it pays only where water carriage is cheap. Try a route from " + home + " to a dearer town."
            : "Raw cotton lands at Liverpool. A route from Liverpool to " + home + " keeps your mill supplied each month; another can carry your yarn to where it is dear.";
        return new[]
        {
            new Letter("Your home town", $"Sir, the house's business begins at {home}. Every town keeps its own market and its own plots; the map shows how they are joined by road, river and canal. One click on a town opens its card (markets, industry, routes); a second click opens its town plan.",
                $"Click {home} twice on the map to open its town plan.", m => m._cityView.Visible),
            new Letter("A plot of ground", "Each plot in the town plan suits certain works: a riverside plot for a mill, a pithead for a pit, a town plot for a workshop. Clicking one lists what can be built there: each works with its cost, a profit range priced at the last year's prices, its payback and a verdict. Open a row to see what it takes in and puts out.",
                "Click an empty plot and read the build list.", m => m._buildCard.Visible || m.MyBuildings() > m._tutBuildings),
            new Letter("Build a works", works + " Every works pays wages whether it runs or not, so keep it supplied.",
                "Build one works.", m => m.MyBuildings() > m._tutBuildings),
            new Letter("Set the clock going", "Nothing moves while the clock is stopped. Each tick is a day: works produce weekly and prices settle monthly. Space pauses and resumes; the buttons beside the date set the pace.",
                "Let a week pass.", m => m._game!.Tick >= m._tutStartTick + 7),
            new Letter("Moving goods", route + " Open the town card's Routes tab to set one up.",
                "Set up a trade route.", m => m.MyRoutes() > m._tutRoutes),
            new Letter("The Price-Current", "Prices differ from town to town and drift with harvests, wars and inventions. The Price-Current, on the strip at the foot of the screen, sets every good in every town side by side, with ten years of prices by town. Pin a good there and the ↑ on the strip opens a dock with your town's prices, your goods on the way and the pinned good's chart.",
                "Open the Price-Current.", m => m._tutSawPriceBook),
            new Letter("Keeping the books", "The Ledger (key L) shows what each works and route earned and cost, month by month. Under Works, open a row for its last three months' accounts, its chain, and what supplying yourself saves over buying at market. Read it before you add to a losing line.",
                "Open the Ledger.", m => m._ledgerOpen),
            new Letter("See out the year", "You have the tools of the trade. Watch your cash: six months beyond your credit line means ruin. The Guide tab and the Compendium answer most questions.",
                "Reach January 1771.", m => m._game!.Snap.Year >= 1771),
        };
    }

    private int MyBuildings() => _game!.Snap.Buildings.Count(b => b.Firm == _game.Me);
    private int MyRoutes() => _game!.Snap.Routes.Count(r => r.Firm == _game.Me);

    /// <summary>Called once the game frame is built: starts the letters if the player chose the guided year.</summary>
    private void MaybeStartTutorial()
    {
        _tutPanel = null;
        _tutStep = -1;
        if (!_tutorialPending || _game is null || _game.Net != null) return;
        _tutorialPending = false;
        _tutStep = 0;
        _tutStepDone = false;
        _tutSawPriceBook = false;
        _tutBuildings = MyBuildings();
        _tutRoutes = MyRoutes();
        _tutStartTick = _game.Tick;
        var timer = new Timer { WaitTime = 0.3, Autostart = true };
        timer.Timeout += TutorialCheck;
        AddChild(timer);
        ShowLetter();
    }

    private void TutorialCheck()
    {
        if (_tutStep < 0 || _game is null) return;
        var letters = Letters();
        if (_tutStep >= letters.Length) return;
        if (_tutStep == 3 && !_tutStepDone && _game.Tick < _tutStartTick) _tutStartTick = _game.Tick;
        if (!_tutStepDone && letters[_tutStep].Done(this))
        {
            _tutStepDone = true;
            ShowLetter();
        }
    }

    private void NextLetter()
    {
        _tutStep++;
        _tutStepDone = false;
        if (_tutStep == 3) _tutStartTick = _game!.Tick;
        if (_tutStep >= Letters().Length) { EndTutorial(); return; }
        ShowLetter();
        TutorialCheck(); // a task already done (e.g. the plot clicked early) ticks off at once
    }

    private void EndTutorial()
    {
        _tutStep = -1;
        _tutPanel?.QueueFree();
        _tutPanel = null;
    }

    private void ShowLetter()
    {
        if (_tutStep < 0 || _game is null) return;
        var letters = Letters();
        var l = letters[_tutStep];
        if (_tutPanel is null || !IsInstanceValid(_tutPanel))
        {
            _tutPanel = new PanelContainer { MouseFilter = MouseFilterEnum.Stop };
            _tutPanel.AddThemeStyleboxOverride("panel", UiTheme.Box(UiTheme.Parchment, UiTheme.Rule, 1, 2, 14, 10));
            _tutPanel.SetAnchorsPreset(LayoutPreset.TopLeft);
            _tutPanel.OffsetLeft = CardMargin;
            _tutPanel.OffsetTop = TopBarHeight + CardMargin;
            _tutPanel.OffsetRight = CardMargin + 400;
            _tutPanel.OffsetBottom = TopBarHeight + CardMargin + 40;
            _tutPanel.GrowVertical = GrowDirection.End;
            // Above the frame, below overlays (the Ledger and Price-Current cover it while open).
            var frame = GetChildren().OfType<Control>().Skip(1).FirstOrDefault();
            if (frame != null) frame.AddChild(_tutPanel); else AddChild(_tutPanel);
        }
        foreach (var c in _tutPanel.GetChildren()) c.QueueFree();
        var col = Ui.Column(8);
        col.CustomMinimumSize = new Vector2(372, 0);
        col.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        col.AddChild(Ui.Row(Ui.Label($"LETTER {_tutStep + 1} OF {letters.Length} · FROM THE SENIOR CLERK", 11, UiTheme.InkSoft),
            new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill },
            Ui.Button("Dismiss", EndTutorial, "End the guided year; the Guide tab stays")));
        col.AddChild(Ui.Heading(l.Title));
        col.AddChild(Ui.Label(l.Body, 14, null, true));
        col.AddChild(Ui.Label((_tutStepDone ? "✓  " : "☐  ") + l.Task, 15, _tutStepDone ? UiTheme.Good : UiTheme.Ink, true));
        bool last = _tutStep == letters.Length - 1;
        var row = Ui.Row(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        if (!_tutStepDone && !last) row.AddChild(Ui.Button("Skip", NextLetter, "Go on to the next letter"));
        row.AddChild(Ui.Button(last ? "Close" : "Next letter  ›", NextLetter, null, !_tutStepDone && !last));
        col.AddChild(row);
        _tutPanel.AddChild(col);
        _tutPanel.OffsetBottom = _tutPanel.OffsetTop + 40; // shrink to the new letter's height
    }
}
