using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using IRGuild.Sim;
using IRGuild.Sim.Politics;

namespace IRGuild.Client;

/// <summary>
/// The full-screen House of Commons (graphics mock client/assets/ui/_mock_parliament_screen.png): the chamber with every seat
/// coloured by faction (your seats ringed in gilt, rival houses' dashed), the order paper of bills by their odds, the temper of
/// the country, and your interest. Actions open the same Row → Folio rows as the sidebar tab (<see cref="ParliamentPanel"/>).
/// Mount as a full-rect child below the top bar; call <see cref="Refresh"/> when the snapshot changes. Great Debates still run
/// in <see cref="DebateOverlay"/>, which raises itself above this screen.
/// </summary>
public partial class ParliamentScreen : Control
{
    private readonly GameSession _g;
    private readonly Action _close, _changed;
    private string? _selected;        // act id whose folio is open on the right, or a panel: "bill", "private", "influence"
    private ScrollContainer? _leftScroll, _rightScroll;

    public ParliamentScreen(GameSession g, Action close, Action changed)
    {
        _g = g; _close = close; _changed = changed;
        SetAnchorsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
    }

    public override void _Ready() => Refresh();

    /// <summary>Seat colours from the mock (tools/art/ui/make_parliament_screen.py).</summary>
    public static Color SeatColor(string faction) => faction switch
    {
        "landed" => new Color("6F7F3F"),
        "manufacturers" => new Color("2F4F6F"),
        "crown_church" => new Color("8E2F3A"),
        "radicals" => new Color("D9A936"),
        _ => new Color("8a7a60"),
    };

    public void Refresh()
    {
        int leftAt = _leftScroll?.ScrollVertical ?? 0, rightAt = _rightScroll?.ScrollVertical ?? 0;
        foreach (var c in GetChildren()) { RemoveChild(c); c.QueueFree(); }
        var g = _g;
        var pol = g.Snap.Politics;

        var dim = new ColorRect { Color = new Color("6b4a2e"), MouseFilter = MouseFilterEnum.Stop };
        dim.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(dim);
        var frame = new PanelContainer();
        frame.AddThemeStyleboxOverride("panel", UiTheme.Box(new Color("3b3430"), new Color("2b2420"), 2, 2, 10, 10));
        frame.SetAnchorsPreset(LayoutPreset.FullRect);
        frame.OffsetLeft = 28; frame.OffsetRight = -28; frame.OffsetTop = 22; frame.OffsetBottom = -22;
        dim.AddChild(frame);
        var page = new PanelContainer();
        page.AddThemeStyleboxOverride("panel", UiTheme.Box(Palette.PaperLight, Palette.PaperEdge, 1, 2, 26, 18));
        frame.AddChild(page);
        var col = Ui.Column(10);
        page.AddChild(col);

        if (pol is null)
        {
            col.AddChild(Ui.Label("There is no Parliament in this scenario.", 18, UiTheme.InkSoft));
            col.AddChild(Ui.Button("‹ Back to the map", _close));
            return;
        }

        int members = g.Snap.Year >= 1801 ? 658 : 558; // Union with Ireland, 1801
        // ── Header
        var head = Ui.Row();
        head.AddThemeConstantOverride("separation", 18);
        var title = Ui.Label("Parliament", 40, UiTheme.Ink);
        Ui.UseDisplayFont(title);
        head.AddChild(title);
        var sub = Ui.Label($"Session ends {Ui.MonthName(pol.SessionMonth)}", 15, UiTheme.InkSoft, true);
        Explain(sub, $"House of Commons · {g.Snap.Year} · {members} members");
        sub.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        sub.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        head.AddChild(sub);
        var debateAct = pol.Debate is { } d0 ? pol.Acts.FirstOrDefault(a => a.Id == d0.Act) : null;
        var dueMajor = pol.Acts.Where(a => a.Stage == "Proposed" && a.Major && a.ProbabilityNowPermille >= 250).OrderByDescending(a => a.ProbabilityNowPermille).FirstOrDefault();
        if (debateAct != null) head.AddChild(Stamp("GAME PAUSED", "GREAT DEBATE IN SESSION"));
        else if (dueMajor != null) head.AddChild(Stamp("GREAT DEBATE DUE", ParliamentPanel.ShortName(dueMajor.Name).ToUpperInvariant()));
        head.AddChild(Ui.Button("‹ Back to the map", _close, "Close (Esc or P)"));
        col.AddChild(head);

        var body = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        body.AddThemeConstantOverride("separation", 28);
        col.AddChild(body);

        // ── Left: chamber, legend, temper + interest
        var left = Ui.Column(12);
        left.SizeFlagsVertical = SizeFlags.ExpandFill;
        _leftScroll = PageColumn(left, 1.25f, leftAt);
        body.AddChild(_leftScroll);
        var fam = pol.Families.FirstOrDefault(f => f.Firm == g.Me);
        int mySeats = fam is null ? 0 : fam.Seats + fam.Boroughs;
        int rivalSeats = pol.Families.Where(f => f.Firm != g.Me).Sum(f => f.Seats + f.Boroughs);
        var chamber = new Chamber(pol, members, mySeats, rivalSeats, debateAct != null) { CustomMinimumSize = new Vector2(0, 380), SizeFlagsVertical = SizeFlags.ExpandFill };
        left.AddChild(chamber);
        left.AddChild(Legend(pol, members, mySeats, rivalSeats));
        var lower = new GridContainer();
        lower.AddThemeConstantOverride("h_separation", 18);
        lower.AddThemeConstantOverride("v_separation", 12);
        // Break on the allocated width, never on the length of a bill or company name.
        var viewport = _leftScroll;
        void ArrangeCards() => lower.Columns = viewport.Size.X >= 830 ? 2 : 1;
        viewport.Resized += ArrangeCards;
        ArrangeCards();
        lower.AddChild(TemperCard(pol));
        lower.AddChild(InterestCard(g, pol, fam));
        left.AddChild(lower);

        // ── Right: order paper, lately decided, the open folio
        var right = Ui.Column(10);
        _rightScroll = PageColumn(right, 1f, rightAt);
        body.AddChild(_rightScroll);
        right.AddChild(Caption("ORDER PAPER", "Bills grouped by their chance of passing this session."));
        right.AddChild(OrderPaper(g, pol));
        if (SplitAct(pol, debateAct) is { } splitAct && pol.Blocs is { Count: > 0 }) right.AddChild(SplitCard(pol, splitAct));
        var decided = pol.Acts.Where(a => a.Stage == "Passed").OrderByDescending(a => a.PassedYear).Take(4).ToList();
        if (decided.Count > 0 || pol.LastDivision != null)
        {
            right.AddChild(Caption("LATELY DECIDED", ""));
            if (pol.LastDivision is { } div)
            {
                var da = pol.Acts.FirstOrDefault(a => a.Id == div.Act);
                right.AddChild(Ui.Label($"{(da != null ? ParliamentPanel.ShortName(da.Name) : div.Act)} · {(div.Passed ? "PASSED" : "LOST")} · {div.Year} · chance before division {ParliamentPanel.Pct(div.ProbabilityPermille)}", 15,
                    Palette.Prussian, true));
            }
            foreach (var a in decided.Where(a => pol.LastDivision?.Act != a.Id))
                right.AddChild(Ui.Label($"{ParliamentPanel.ShortName(a.Name)} · passed {a.PassedYear}" + (a.Kind == "Private" && a.Promoter == g.Me ? " · your plot granted" : ""), 15, UiTheme.InkSoft, true));
        }

        right.AddChild(Caption("LEVERS IN FORCE", "Filled circles mark provisions in force. Parliament can change them by passing Acts."));
        right.AddChild(Levers(pol));

        if (_selected != null)
        {
            right.AddChild(Ui.Spacer(0, 6));
            var box = Ui.Column(6);
            Action refresh = _changed;   // Main refreshes everything, this screen included
            switch (_selected)
            {
                case "bill":
                    box.AddChild(ParliamentPanel.SectionHead("Introduce a bill", "Factions react to what a bill does. A family without a seat pays an MP to bring it in."));
                    Folio.Open("parliament-bills", "new");
                    ParliamentPanel.BillRow(box, g, pol, refresh);
                    ParliamentPanel.DormantRows(box, g, pol, refresh);
                    break;
                case "private":
                    box.AddChild(ParliamentPanel.SectionHead("Private Acts", "Each one that passes adds one plot to a town, which only your family may build on."));
                    Folio.Open("parliament-private", "new");
                    ParliamentPanel.PrivateRow(box, g, pol, refresh);
                    break;
                case "influence":
                    box.AddChild(ParliamentPanel.SectionHead("Your influence", "Seats whip your family's votes onto every bill you take a side on."));
                    Folio.Open("parliament-influence", "influence");
                    ParliamentPanel.InfluenceRow(box, g, pol, refresh);
                    break;
                default:
                    if (pol.Acts.FirstOrDefault(a => a.Id == _selected) is { } act)
                    {
                        box.AddChild(ParliamentPanel.AmountPicker(refresh));
                        Folio.Open("parliament-acts", act.Id);
                        ParliamentPanel.ActRow(box, g, pol, act, refresh);
                    }
                    break;
            }
            var bar = Ui.Row(Ui.Button("Close", () => { _selected = null; Refresh(); }));
            box.AddChild(bar);
            right.AddChild(box);
        }
    }

    // The two pages own their widths. Opening a folio or showing a scrollbar must never shift the chamber.
    private static ScrollContainer PageColumn(Control content, float ratio, int scroll)
    {
        var pane = Ui.Scroll(content);
        pane.HorizontalScrollMode = ScrollContainer.ScrollMode.ShowNever;
        pane.VerticalScrollMode = ScrollContainer.ScrollMode.Reserve;
        pane.SizeFlagsStretchRatio = ratio;
        if (scroll > 0) Callable.From(() =>
        {
            if (IsInstanceValid(pane) && pane.IsInsideTree()) pane.ScrollVertical = scroll;
        }).CallDeferred();
        return pane;
    }

    private void Select(string what) { _selected = _selected == what ? null : what; Refresh(); }

    // ──────────────────────────────────────── parts

    private static Control Stamp(string big, string small)
    {
        var p = new PanelContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter, RotationDegrees = -2 };
        p.AddThemeStyleboxOverride("panel", UiTheme.Box(new Color(Palette.Vermilion, 0.06f), Palette.Vermilion, 2, 1, 14, 4));
        var c = Ui.Column(0);
        var b = Ui.Label(big, 17, Palette.Vermilion); b.HorizontalAlignment = HorizontalAlignment.Center;
        var s = Ui.Label(small, 12, Palette.Vermilion); s.HorizontalAlignment = HorizontalAlignment.Center;
        c.AddChild(b); c.AddChild(s);
        p.AddChild(c);
        return p;
    }

    private static void Explain(Control target, string text)
    {
        target.MouseFilter = MouseFilterEnum.Pass;
        target.TooltipText = text;
        target.AccessibilityDescription = text;
    }

    private static Control Caption(string caps, string rest)
    {
        var r = Ui.Row(Ui.Label(caps, 14, UiTheme.Ink));
        if (rest != "") Explain(r, rest);
        return r;
    }

    private static PanelContainer Card()
    {
        var p = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        p.AddThemeStyleboxOverride("panel", UiTheme.Box(Palette.Paper, Palette.PaperEdge, 1, 2, 18, 14));
        return p;
    }

    /// <summary>Bills before the House in three columns by odds; your own are marked.</summary>
    private Control OrderPaper(GameSession g, PoliticsSnapshot pol)
    {
        var open = pol.Acts.Where(a => a.Stage == "Proposed").OrderByDescending(a => a.ProbabilityNowPermille).ToList();
        if (open.Count == 0)
        {
            var empty = Card();
            empty.AddChild(Ui.Label("No bills before the House.", 15, UiTheme.InkSoft));
            return empty;
        }
        var grid = new HBoxContainer();
        grid.AddThemeConstantOverride("separation", 12);
        (string head, string sub, Func<ActSnapshot, bool> pick)[] cols =
        {
            ("Long odds", "UNDER 25%", a => a.ProbabilityNowPermille < 250),
            ("In the balance", "25% TO UNDER 60%", a => a.ProbabilityNowPermille is >= 250 and < 600),
            ("Likely to pass", "60% OR MORE", a => a.ProbabilityNowPermille >= 600),
        };
        foreach (var (h, s, pick) in cols)
        {
            var c = Ui.Column(8);
            c.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            c.AddChild(Ui.Label(h, 19, UiTheme.Ink, true));
            c.AddChild(Ui.Label(s, 11, UiTheme.InkSoft, true));
            var these = open.Where(pick).ToList();
            foreach (var a in these) c.AddChild(BillCard(g, a));
            grid.AddChild(c);
        }
        return grid;
    }

    private Control BillCard(GameSession g, ActSnapshot a)
    {
        bool mine = a.Promoter == g.Me;
        var card = new PanelContainer { MouseFilter = MouseFilterEnum.Stop, MouseDefaultCursorShape = CursorShape.PointingHand,
            FocusMode = FocusModeEnum.All, AccessibilityName = a.Name, TooltipText = "Read the bill, lobby or whip your seats." };
        var edge = a.Major ? Palette.Umber : mine ? UiTheme.Gold : Palette.PaperEdge;
        var sb = UiTheme.Box(_selected == a.Id ? Palette.PaperLight : Palette.Paper, edge, 1, 2, 14, 10);
        sb.BorderWidthLeft = 4;
        card.AddThemeStyleboxOverride("panel", sb);
        var c = Ui.Column(4);
        c.MouseFilter = MouseFilterEnum.Ignore;
        card.AddChild(c);
        c.AddChild(Ui.Label(ParliamentPanel.ShortName(a.Name), 17, UiTheme.Ink, true));
        string kind = a.Kind switch
        {
            "Private" => mine ? $"your petition · private Act · +1 {a.PlotKind} plot" : $"private Act for {ParliamentPanel.FirmName(g, a.Promoter)}",
            "Bill" => mine ? "your bill" : $"{ParliamentPanel.FirmName(g, a.Promoter)}'s bill",
            _ => a.Major ? "major Act · Great Debate" : "public bill",
        };
        if (a.SessionsLeft > 0) kind += a.SessionsLeft == 1 ? " · last session" : $" · {a.SessionsLeft} sessions left";
        c.AddChild(Ui.Label(kind, 13, a.SessionsLeft == 1 ? Palette.Umber : UiTheme.InkSoft, true));
        var odds = Ui.Row();
        var bar = new OddsBar(a.ProbabilityNowPermille) { CustomMinimumSize = new Vector2(26, 12), SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        odds.AddChild(bar);
        odds.AddChild(Ui.Label(ParliamentPanel.Pct(a.ProbabilityNowPermille), 19, UiTheme.Ink));
        c.AddChild(odds);
        if (a.ProEffortFarthings != 0 || a.ConEffortFarthings != 0)
            c.AddChild(Ui.Label($"For {Ui.Money(a.ProEffortFarthings)}   Against {Ui.Money(a.ConEffortFarthings)}", 13, UiTheme.InkSoft, true));
        string id = a.Id;
        card.GuiInput += e =>
        {
            if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } || e.IsActionPressed("ui_accept"))
            {
                card.AcceptEvent();
                Select(id);
            }
        };
        return card;
    }

    private static Control TemperCard(PoliticsSnapshot pol)
    {
        var card = Card();
        var c = Ui.Column(6);
        card.AddChild(c);
        c.AddChild(Ui.Label("TEMPER OF THE COUNTRY", 14, UiTheme.Ink));
        var top = new HBoxContainer();
        top.AddThemeConstantOverride("separation", 24);
        string temper = pol.ThreatPermille switch { < 150 => "Quiet", < 350 => "Restless", < 600 => "Agitated", _ => "Revolutionary" };
        top.AddChild(Gauge("THREAT OF DISORDER", temper, pol.ThreatPermille, 1000, 600, 600, Palette.Vermilion, "riots likely past the mark"));
        top.AddChild(Gauge("BREAD INDEX", (pol.BreadIndexPermille / 10).ToString(CultureInfo.InvariantCulture), pol.BreadIndexPermille, 2000, 1000, 1150, Palette.Gamboge,
            "100 = normal" + (pol.BreadIndexPermille > 1150 ? " · dear" : pol.BreadIndexPermille < 900 ? " · cheap" : "")));
        c.AddChild(top);
        if (pol.Grievance.Count > 0)
        {
            c.AddChild(Ui.Label("GRIEVANCES", 12, UiTheme.InkSoft));
            long gmax = Math.Max(1000, pol.Grievance.Max(x => x.GrievancePermille));
            foreach (var gr in pol.Grievance)
            {
                var r = Ui.Row(Ui.Label(gr.Name, 15, UiTheme.Ink));
                r.GetChild<Control>(0).CustomMinimumSize = new Vector2(150, 0);
                r.AddChild(new OddsBar(gr.GrievancePermille * 1000 / gmax, Palette.Vermilion) { CustomMinimumSize = new Vector2(120, 10), SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter });
                r.AddChild(Ui.Label((gr.GrievancePermille / 10).ToString(CultureInfo.InvariantCulture), 15, UiTheme.Ink));
                c.AddChild(r);
            }
        }
        return card;
    }

    private static Control Levers(PoliticsSnapshot pol)
    {
        var levers = new HFlowContainer();
        levers.AddThemeConstantOverride("h_separation", 8);
        levers.AddThemeConstantOverride("v_separation", 6);
        foreach (var l in pol.Levers.OrderByDescending(l => l.On))
        {
            var chip = new PanelContainer();
            chip.AddThemeStyleboxOverride("panel", UiTheme.Box(Palette.PaperLight, l.On ? Palette.Prussian : Palette.PaperEdge, 1, 1, 10, 4));
            chip.AddChild(Ui.Label((l.On ? "● " : "○ ") + l.Name, 14, l.On ? UiTheme.Ink : UiTheme.InkSoft));
            levers.AddChild(chip);
        }
        return levers;
    }

    private static Control Gauge(string caps, string value, long v, long max, long mark, long alarm, Color color, string note)
    {
        var c = Ui.Column(2);
        c.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        c.AddChild(Ui.Label(caps, 12, UiTheme.InkSoft, true));
        var big = Ui.Label(value, 30, v >= alarm ? Palette.Umber : UiTheme.Ink, true);
        Ui.UseDisplayFont(big);
        c.AddChild(big);
        c.AddChild(new OddsBar(v * 1000 / max, color, mark * 1000 / max) { CustomMinimumSize = new Vector2(140, 12) });
        Explain(c, note);
        return c;
    }

    private Control InterestCard(GameSession g, PoliticsSnapshot pol, FamilyPoliticsSnapshot? fam)
    {
        var card = Card();
        var c = Ui.Column(8);
        card.AddChild(c);
        c.AddChild(Ui.Label("YOUR INTEREST", 14, UiTheme.Ink));
        void Line(string k, string v, string? note = null)
        {
            var r = Ui.Row(Ui.Label(k, 12, UiTheme.InkSoft));
            r.GetChild<Control>(0).CustomMinimumSize = new Vector2(110, 0);
            r.AddChild(Ui.Label(v, 17, UiTheme.Ink, true));
            if (note != null) Explain(r, note);
            c.AddChild(r);
        }
        Line("SEATS", (fam?.Seats ?? 0).ToString(CultureInfo.InvariantCulture), fam is { Seats: > 0 } ? "your MPs" : "stand for one, or buy a borough");
        Line("BOROUGHS", (fam?.Boroughs ?? 0).ToString(CultureInfo.InvariantCulture), fam is { Boroughs: > 0 } ? "you are patron" : pol.BoroughsAvailable > 0 ? $"{pol.BoroughsAvailable} for sale at {Ui.Money(pol.BoroughPriceFarthings)}" : "none for sale");
        Line("PLACES", (fam?.Places ?? 0).ToString(CultureInfo.InvariantCulture), pol.PlacesAvailable > 0 ? $"{pol.PlacesAvailable} to be had" : null);
        Line("STANDING", fam is null ? "—" : ParliamentPanel.Pct(fam.SigmaPermille), "among the families");
        var leagues = pol.Leagues.Where(l => l.Members.Contains(g.Me)).ToList();
        Line("LEAGUES", leagues.Count == 0 ? "none" : string.Join(", ", leagues.Select(l => (pol.Acts.FirstOrDefault(a => a.Id == l.Act) is { } a ? ParliamentPanel.ShortName(a.Name) : l.Act) + (l.Side == "aye" ? " (for)" : " (against)"))));
        var mineOpen = pol.Acts.Count(a => a.Promoter == g.Me && a.Stage == "Proposed");
        if (mineOpen > 0) Line("BEFORE THE HOUSE", $"{mineOpen} of your bills");
        var buttons = new HFlowContainer();
        buttons.AddThemeConstantOverride("h_separation", 10);
        buttons.AddThemeConstantOverride("v_separation", 8);
        buttons.AddChild(Ui.Button("Propose a bill", () => Select("bill"), "Bounties, duties, regulation, a burden on a rival, or bring a register Act in early"));
        buttons.AddChild(Ui.Button("Petition for a private Act", () => Select("private"), "One new plot of land in a town, for your family alone"));
        buttons.AddChild(Ui.Button("Seats and boroughs", () => Select("influence"), "Buy a borough, take a place, stand for a seat"));
        c.AddChild(buttons);
        return card;
    }

    // ──────────────────────────────────────── drawing

    /// <summary>A filled bar 0..1000 permille with an optional mark.</summary>
    private partial class OddsBar : Control
    {
        private readonly long _v, _mark;
        private readonly Color _color;
        public OddsBar(long permille, Color? color = null, long mark = -1) { _v = Math.Clamp(permille, 0, 1000); _color = color ?? new Color("4f8a7a"); _mark = mark; MouseFilter = MouseFilterEnum.Ignore; }
        public override void _Draw()
        {
            var r = new Rect2(Vector2.Zero, Size);
            DrawRect(r, new Color("ecd9d0"));
            DrawRect(new Rect2(0, 0, Size.X * _v / 1000f, Size.Y), _color);
            DrawRect(r, new Color(UiTheme.Ink, 0.35f), false, 1);
            if (_mark >= 0) { float x = Size.X * _mark / 1000f; DrawLine(new Vector2(x, -3), new Vector2(x, Size.Y + 3), UiTheme.Ink, 2); }
        }
    }

    /// <summary>Interest names as the mock writes them in bloc rows.</summary>
    public static string InterestLabel(string faction) => faction switch
    {
        "landed" => "Landed", "crown_church" => "Crown & Church", "manufacturers" => "Commerce", "radicals" => "Radicals", _ => faction,
    };

    /// <summary>Party colour for the TORY / WHIG tags (Tory madder, Whig Prussian), as in the v2 mock.</summary>
    public static Color PartyColor(string party) => party == "tory" ? SeatColor("crown_church") : SeatColor("manufacturers");

    private static int Seats(long permille, int members) => (int)((permille * members + 500) / 1000);

    private static Control Legend(PoliticsSnapshot pol, int members, int mySeats, int rivalSeats)
    {
        var col = Ui.Column(2);
        if (pol.Parties is { Count: > 0 } parties && pol.Blocs is { } blocs)
        {
            foreach (var q in parties.OrderByDescending(q => q.SeatsPermille))
            {
                var row = new HFlowContainer();
                row.AddThemeConstantOverride("h_separation", 20);
                var tag = Ui.Label($"{q.Adjective.ToUpperInvariant()} {Seats(q.SeatsPermille, members)}", 17, PartyColor(q.Id));
                tag.CustomMinimumSize = new Vector2(170, 0);
                row.AddChild(tag);
                foreach (var b in blocs.Where(b => b.Party == q.Id).OrderByDescending(b => b.SeatsPermille))
                    row.AddChild(Ui.Label($"● {InterestLabel(b.Faction)} {Seats(b.SeatsPermille, members)}", 15, SeatColor(b.Faction)));
                col.AddChild(row);
            }
            var foot = Ui.Row();
            Explain(col, "Colour shows interest. Benches show party.");
            if (mySeats > 0) foot.AddChild(Ui.Label($"◯ You {mySeats}", 15, UiTheme.Gold));
            if (rivalSeats > 0) foot.AddChild(Ui.Label($"◌ Rivals {rivalSeats}", 15, Palette.Vermilion));
            foot.Visible = foot.GetChildCount() > 0;
            col.AddChild(foot);
            return col;
        }
        var legend = new HFlowContainer();
        legend.AddThemeConstantOverride("h_separation", 26);
        foreach (var f in pol.Factions.OrderByDescending(f => f.SeatsPermille))
            legend.AddChild(Ui.Label($"● {f.Name}  {Seats(f.SeatsPermille, members)}", 15, SeatColor(f.Id)));
        legend.AddChild(Ui.Label($"◯ Your seats  {mySeats}", 15, UiTheme.Gold));
        legend.AddChild(Ui.Label($"◌ Rival houses  {rivalSeats}", 15, Palette.Vermilion));
        col.AddChild(legend);
        return col;
    }

    /// <summary>The Act the split card explains: the one you opened, else the debate, else the likeliest great question.</summary>
    private ActSnapshot? SplitAct(PoliticsSnapshot pol, ActSnapshot? debateAct)
    {
        var open = pol.Acts.Where(a => a.Stage == "Proposed" && a.Leans != null).ToList();
        return open.FirstOrDefault(a => a.Id == _selected) ?? debateAct
            ?? open.Where(a => a.Major).OrderByDescending(a => a.ProbabilityNowPermille).FirstOrDefault()
            ?? open.OrderByDescending(a => a.ProbabilityNowPermille).FirstOrDefault();
    }

    /// <summary>"How they split": every bloc's expected share of Ayes on one bill, and whether the whips are on.</summary>
    private Control SplitCard(PoliticsSnapshot pol, ActSnapshot a)
    {
        var card = Card();
        var c = Ui.Column(4);
        card.AddChild(c);
        bool partyQ = a.PartyLine != null;
        c.AddChild(Ui.Label($"HOW THEY SPLIT · {ParliamentPanel.ShortName(a.Name).ToUpperInvariant()}", 14, UiTheme.Ink, true));
        var head = Ui.Row(
            Ui.Label("EXPECTED AYES ·", 12, UiTheme.InkSoft),
            Ui.Label(partyQ ? "WHIPS ON" : "FREE VOTE", 12, Palette.Umber));
        Explain(head, partyQ
            ? "The whips pull each bench towards its party line. Members of the same interest can vote against each other."
            : "Without the whip, each interest votes its own stake on both benches.");
        c.AddChild(head);
        // A public stance on the Act is distinct from a sealed Great Debate pledge.
        if (_g.Net is { } peer)
        {
            var houses = new HFlowContainer();
            houses.AddThemeConstantOverride("h_separation", 16);
            foreach (var seat in peer.Seats)
            {
                string stance = a.For.Contains(seat.FirmId) ? "For" : a.Against.Contains(seat.FirmId) ? "Against" : "Uncommitted";
                bool mine = seat.Seat == peer.MySeat;
                var firm = Ui.Label(mine ? "You" : seat.FirmId, 15, UiTheme.Ink);
                houses.AddChild(Ui.Row(HouseColours.Badge(seat, 24, mine), firm, Ui.Label(stance, 14, UiTheme.InkSoft)));
            }
            c.AddChild(houses);
        }
        var adj = (pol.Parties ?? Array.Empty<PartySnapshot>()).ToDictionary(q => q.Id, q => q.Adjective.ToUpperInvariant());
        var rows = pol.Blocs!.Select(b => (b, lean: a.Leans!.FirstOrDefault(l => l.Faction == b.Faction && l.Party == b.Party)?.Permille ?? 0))
            .OrderByDescending(x => x.lean).ToList();
        foreach (var (b, lean) in rows)
        {
            long ayes = Math.Clamp((1000 + lean) / 2, 0, 1000);   // lean −1..1 → share of the bloc voting Aye
            var r = new HBoxContainer();
            r.AddThemeConstantOverride("separation", 10);
            var tag = Ui.Label(adj.TryGetValue(b.Party, out var t) ? t : b.Party, 13, PartyColor(b.Party));
            tag.CustomMinimumSize = new Vector2(108, 0);
            r.AddChild(tag);
            var name = Ui.Label($"● {InterestLabel(b.Faction)}", 16, SeatColor(b.Faction));
            name.CustomMinimumSize = new Vector2(170, 0);
            name.TooltipText = $"{b.Name}: {b.SeatsPermille / 10.0:0.#}% of the House";
            name.MouseFilter = MouseFilterEnum.Pass;
            r.AddChild(name);
            r.AddChild(new OddsBar(ayes) { CustomMinimumSize = new Vector2(42, 12), SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter });
            r.AddChild(Ui.Label(ParliamentPanel.Pct(ayes), 16, UiTheme.Ink));
            c.AddChild(r);
        }
        return card;
    }

    /// <summary>The Commons: the governing party on the government benches above, the opposition below, members coloured by
    /// interest; the Speaker's chair, the table and the bar.</summary>
    private partial class Chamber : Control
    {
        private const int Rows = 5;
        private readonly string[] _top, _bottom;          // interest id per seat on each side
        private readonly bool[] _topMine, _botMine, _topRival, _botRival;
        private readonly (string tag, Color color, int seats)? _gov, _opp;
        private readonly bool _debate;
        private readonly Dictionary<string, string> _names;
        private readonly List<(Vector2 at, string faction, bool mine, bool rival)> _dots = new();
        private float _radius;
        private static readonly string[] Order = { "crown_church", "landed", "manufacturers", "radicals" };

        public Chamber(PoliticsSnapshot pol, int members, int mySeats, int rivalSeats, bool debate)
        {
            _debate = debate;
            _names = pol.Factions.ToDictionary(f => f.Id, f => f.Name);
            // Seat counts per (side, interest) by largest remainder over all blocs.
            var cells = new List<(int side, string faction, long permille)>();
            if (pol.Parties is { Count: > 0 } parties && pol.Blocs is { Count: > 0 } blocs)
            {
                var gov = parties.OrderByDescending(q => q.SeatsPermille).First();
                var opp = parties.Where(q => q.Id != gov.Id).OrderByDescending(q => q.SeatsPermille).FirstOrDefault();
                foreach (var b in blocs) cells.Add((b.Party == gov.Id ? 0 : 1, b.Faction, b.SeatsPermille));
                _gov = (gov.Adjective.ToUpperInvariant(), PartyColor(gov.Id), Seats(gov.SeatsPermille, members));
                if (opp != null) _opp = (opp.Adjective.ToUpperInvariant(), PartyColor(opp.Id), members - _gov.Value.seats);
            }
            else
            {
                // No parties: the largest interests fill the government side first.
                long acc = 0;
                foreach (var f in pol.Factions.OrderByDescending(f => f.SeatsPermille)) { cells.Add((acc < 500 ? 0 : 1, f.Id, f.SeatsPermille)); acc += f.SeatsPermille; }
            }
            long total = Math.Max(1, cells.Sum(x => x.permille));
            var counts = cells.Select(x => (int)(x.permille * members / total)).ToArray();
            var rem = cells.Select((x, i) => (i, r: x.permille * members % total)).OrderByDescending(x => x.r).ToList();
            for (int k = 0; counts.Sum() < members && rem.Count > 0; k++) counts[rem[k % rem.Count].i]++;
            List<string> Side(int side) => cells.Select((x, i) => (x, i)).Where(t => t.x.side == side)
                .OrderBy(t => Array.IndexOf(Order, t.x.faction) is var o && o < 0 ? 99 : o)
                .SelectMany(t => Enumerable.Repeat(t.x.faction, counts[t.i])).ToList();
            _top = Side(0).ToArray(); _bottom = Side(1).ToArray();
            _topMine = new bool[_top.Length]; _botMine = new bool[_bottom.Length];
            _topRival = new bool[_top.Length]; _botRival = new bool[_bottom.Length];
            // Your members sit with commerce, rival houses' with the landed interest, wherever those benches are.
            Mark(_top, _botMine.Length > 0 ? _bottom : _top, "manufacturers", mySeats, _topMine, _botMine);
            Mark(_top, _bottom, "landed", rivalSeats, _topRival, _botRival, fromEnd: true);
            MouseFilter = MouseFilterEnum.Pass;
        }

        private void Mark(string[] top, string[] bottom, string faction, int n, bool[] tm, bool[] bm, bool fromEnd = false)
        {
            void Run(string[] side, bool[] m)
            {
                for (int k = 0; k < side.Length && n > 0; k++)
                {
                    int i = fromEnd ? side.Length - 1 - k : k;
                    if (side[i] == faction && !_topMine.ElementAtOrDefault(ReferenceEquals(side, _top) ? i : -1) && !(ReferenceEquals(side, _bottom) && _botMine.ElementAtOrDefault(i))) { m[i] = true; n--; }
                }
            }
            Run(bottom, ReferenceEquals(bottom, _bottom) ? bm : tm);
            Run(top, tm);
        }

        public override void _Draw()
        {
            var font = GetThemeDefaultFont();
            var r = new Rect2(Vector2.Zero, Size);
            DrawRect(r, new Color("e6d7b6"));
            for (float x = 6; x < Size.X; x += 7) DrawLine(new Vector2(x, 0), new Vector2(x, Size.Y), new Color(UiTheme.Ink, 0.035f));
            DrawRect(r.Grow(-1), UiTheme.Ink, false, 2);
            DrawRect(r.Grow(-8), new Color(UiTheme.Ink, 0.4f), false, 1);
            void Caption(string tag, Color tc, string rest, float y)
            {
                int ts = 22, rs = 20;
                var captionFont = font;
                float w1 = font.GetStringSize(tag, HorizontalAlignment.Left, -1, ts).X, w2 = captionFont.GetStringSize(rest, HorizontalAlignment.Left, -1, rs).X;
                float x0 = (Size.X - w1 - w2 - 8) / 2;
                if (tag != "") DrawString(font, new Vector2(x0, y), tag, HorizontalAlignment.Left, -1, ts, tc);
                DrawString(captionFont, new Vector2(x0 + w1 + 8, y), rest, HorizontalAlignment.Left, -1, rs, UiTheme.Ink);
            }
            Caption(_gov?.tag ?? "", _gov?.color ?? UiTheme.Ink, (_gov != null ? "· " : "") + "Government" + (_gov != null ? $" · {_gov.Value.seats}" : ""), 32);
            Caption(_opp?.tag ?? "", _opp?.color ?? UiTheme.Ink, (_opp != null ? "· " : "") + "Opposition" + (_opp != null ? $" · {_opp.Value.seats}" : ""), Size.Y - 14);

            float left = Size.X * 0.14f, right = Size.X * 0.92f;
            float benchTop = 48, benchBottom = Size.Y - 40;
            int cols = (Math.Max(_top.Length, _bottom.Length) + Rows - 1) / Rows;
            float pitch = Mathf.Min((right - left) / Math.Max(1, cols), (benchBottom - benchTop) * 0.36f / Rows);
            _radius = pitch * 0.42f;
            float sideH = pitch * Rows;
            float topY = benchTop, botY = benchBottom - sideH;
            var green = new Color("b9c08f");
            _dots.Clear();
            for (int side = 0; side < 2; side++)
            {
                var seats = side == 0 ? _top : _bottom;
                var mine = side == 0 ? _topMine : _botMine;
                var rival = side == 0 ? _topRival : _botRival;
                float y0 = side == 0 ? topY : botY;
                for (int row = 0; row < Rows; row++)
                    DrawRect(new Rect2(left - 4, y0 + row * pitch + 1, cols * pitch + 8, pitch - 2), green);
                for (int k = 0; k < seats.Length; k++)
                {
                    int colIx = k / Rows, row = k % Rows;
                    var at = new Vector2(left + colIx * pitch + pitch / 2, y0 + row * pitch + pitch / 2);
                    _dots.Add((at, seats[k], mine[k], rival[k]));
                    DrawCircle(at, _radius, SeatColor(seats[k]));
                    DrawArc(at, _radius, 0, Mathf.Tau, 12, new Color(0, 0, 0, 0.35f), 1);
                    if (mine[k]) DrawArc(at, _radius + 2.5f, 0, Mathf.Tau, 16, UiTheme.Gold, 2.5f);
                    if (rival[k]) for (int a = 0; a < 8; a += 2) DrawArc(at, _radius + 2.5f, a * Mathf.Tau / 8, (a + 1) * Mathf.Tau / 8, 4, Palette.Vermilion, 2f);
                }
            }
            // Floor: red lines, the table with the mace, the Speaker's chair, the bar of the House.
            float floorTop = topY + sideH + 10, floorBot = botY - 10;
            for (float x = left; x < left + cols * pitch; x += 14)
            {
                DrawLine(new Vector2(x, floorTop), new Vector2(x + 7, floorTop), Palette.Vermilion, 1.5f);
                DrawLine(new Vector2(x, floorBot), new Vector2(x + 7, floorBot), Palette.Vermilion, 1.5f);
            }
            float mid = (floorTop + floorBot) / 2;
            var table = new Rect2(left + cols * pitch * 0.06f, mid - (floorBot - floorTop) * 0.28f, cols * pitch * 0.36f, (floorBot - floorTop) * 0.56f);
            DrawRect(table, new Color("bba27a"));
            DrawRect(table, UiTheme.Ink, false, 1.5f);
            DrawLine(new Vector2(table.Position.X + table.Size.X * 0.25f, mid), new Vector2(table.End.X - table.Size.X * 0.25f, mid), UiTheme.Gold, 3);
            DrawCircle(new Vector2(table.End.X - table.Size.X * 0.25f, mid), 6, UiTheme.Gold);
            var chair = new Rect2(Size.X * 0.04f, mid - 44, Size.X * 0.06f, 88);
            DrawRect(chair, new Color("bba27a"));
            DrawRect(chair, UiTheme.Ink, false, 1.5f);
            DrawArc(new Vector2(chair.GetCenter().X, chair.Position.Y - 2), chair.Size.X * 0.4f, Mathf.Pi, Mathf.Tau, 12, UiTheme.Gold, 4);
            DrawCircle(chair.GetCenter(), 9, Palette.PaperLight);
            DrawArc(chair.GetCenter(), 9, 0, Mathf.Tau, 16, UiTheme.Ink, 1.5f);
            DrawString(CompendiumBook.ItalicFont ?? font, new Vector2(chair.Position.X, chair.End.Y + 22), "Speaker", HorizontalAlignment.Left, -1, 15, UiTheme.InkSoft);
            float barX = Size.X * 0.955f;
            DrawLine(new Vector2(barX, floorTop - 6), new Vector2(barX, floorBot + 6), UiTheme.Ink, 2.5f);
            DrawSetTransform(new Vector2(barX + 8, floorTop), Mathf.Pi / 2, Vector2.One);
            DrawString(CompendiumBook.ItalicFont ?? font, Vector2.Zero, "Bar of the House", HorizontalAlignment.Left, -1, 13, UiTheme.InkSoft);
            DrawSetTransform(Vector2.Zero, 0, Vector2.One);
            if (_debate)
            {
                foreach (var (x, y, c) in new[] { (table.Position.X + table.Size.X * 0.6f, floorTop + 4, SeatColor("landed")), (table.Position.X + table.Size.X * 0.6f, floorBot - 4, SeatColor("manufacturers")) })
                {
                    DrawRect(new Rect2(x - 7, y - (y < mid ? 0 : 22), 14, 22), c);
                    DrawCircle(new Vector2(x, y < mid ? y - 6 : y - 28), 7, Palette.PaperLight);
                    DrawArc(new Vector2(x, y < mid ? y - 6 : y - 28), 7, 0, Mathf.Tau, 12, UiTheme.Ink, 1.5f);
                }
            }
        }

        public override string _GetTooltip(Vector2 at)
        {
            foreach (var (p, faction, mine, rival) in _dots)
                if (p.DistanceTo(at) <= _radius + 2)
                {
                    string f = _names.TryGetValue(faction, out var n) ? n : faction;
                    int here = _dots.Count(d => d.faction == faction && (d.at.Y < Size.Y / 2) == (p.Y < Size.Y / 2));
                    return $"{f}: {here} on these benches" + (mine ? "\nOne of your seats" : rival ? "\nA rival house's seat" : "");
                }
            return "Colour shows interest. Benches show party.";
        }
    }
}
