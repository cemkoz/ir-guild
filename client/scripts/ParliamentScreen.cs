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
    private ScrollContainer? _rightScroll;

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
        float scroll = _rightScroll?.ScrollVertical ?? 0;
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
        var sub = Ui.Italic($"House of Commons · session of {g.Snap.Year} · {members} members · sits until {Ui.MonthName(pol.SessionMonth)}", 19, UiTheme.InkSoft);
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
        left.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        left.SizeFlagsStretchRatio = 1.25f;
        body.AddChild(left);
        var fam = pol.Families.FirstOrDefault(f => f.Firm == g.Me);
        int mySeats = fam is null ? 0 : fam.Seats + fam.Boroughs;
        int rivalSeats = pol.Families.Where(f => f.Firm != g.Me).Sum(f => f.Seats + f.Boroughs);
        var chamber = new Chamber(pol, members, mySeats, rivalSeats, debateAct != null) { CustomMinimumSize = new Vector2(0, 380), SizeFlagsVertical = SizeFlags.ExpandFill };
        left.AddChild(chamber);
        var legend = new HFlowContainer();
        legend.AddThemeConstantOverride("h_separation", 26);
        foreach (var f in pol.Factions.OrderByDescending(f => f.SeatsPermille))
            legend.AddChild(Ui.Label($"● {f.Name}  {(f.SeatsPermille * members + 500) / 1000}", 15, SeatColor(f.Id)));
        legend.AddChild(Ui.Label($"◯ Your seats  {mySeats}", 15, UiTheme.Gold));
        legend.AddChild(Ui.Label($"◌ Rival houses  {rivalSeats}", 15, Palette.Vermilion));
        left.AddChild(legend);
        var lower = new HBoxContainer();
        lower.AddThemeConstantOverride("separation", 18);
        lower.AddChild(TemperCard(pol));
        lower.AddChild(InterestCard(g, pol, fam));
        left.AddChild(lower);

        // ── Right: order paper, lately decided, the open folio
        var right = Ui.Column(10);
        right.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _rightScroll = Ui.Scroll(right);
        _rightScroll.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _rightScroll.HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled;
        body.AddChild(_rightScroll);
        right.AddChild(Caption("ORDER PAPER", $"Session of {g.Snap.Year} · bills by their odds this session · click one to act on it"));
        right.AddChild(OrderPaper(g, pol));
        var decided = pol.Acts.Where(a => a.Stage == "Passed").OrderByDescending(a => a.PassedYear).Take(4).ToList();
        if (decided.Count > 0 || pol.LastDivision != null)
        {
            right.AddChild(Caption("LATELY DECIDED", ""));
            if (pol.LastDivision is { } div)
            {
                var da = pol.Acts.FirstOrDefault(a => a.Id == div.Act);
                right.AddChild(Ui.Label($"{(da != null ? ParliamentPanel.ShortName(da.Name) : div.Act)} · {(div.Passed ? "PASSED" : "LOST")} on division, {div.Year} · the Ayes had {ParliamentPanel.Pct(div.ProbabilityPermille)}", 15,
                    div.Passed ? Palette.SapGreen : Palette.Vermilion, true));
            }
            foreach (var a in decided.Where(a => pol.LastDivision?.Act != a.Id))
                right.AddChild(Ui.Label($"{ParliamentPanel.ShortName(a.Name)} · passed {a.PassedYear}" + (a.Kind == "Private" && a.Promoter == g.Me ? " · your plot granted" : ""), 15, UiTheme.InkSoft, true));
        }

        right.AddChild(Caption("LEVERS IN FORCE", "what the constitution allows now; Acts switch them"));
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
        if (scroll > 0) Callable.From(() => { if (_rightScroll != null && IsInstanceValid(_rightScroll)) _rightScroll.ScrollVertical = (int)scroll; }).CallDeferred();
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

    private static Control Caption(string caps, string rest)
    {
        var r = Ui.Row(Ui.Label(caps, 14, UiTheme.Ink));
        if (rest != "") r.AddChild(Ui.Label(rest, 13, UiTheme.InkSoft));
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
        var grid = new HBoxContainer();
        grid.AddThemeConstantOverride("separation", 12);
        (string head, string sub, Func<ActSnapshot, bool> pick)[] cols =
        {
            ("Long odds", "UNDER 25% THIS SESSION", a => a.ProbabilityNowPermille < 250),
            ("In the balance", "25 TO 60%", a => a.ProbabilityNowPermille is >= 250 and < 600),
            ("Likely to pass", "OVER 60%", a => a.ProbabilityNowPermille >= 600),
        };
        foreach (var (h, s, pick) in cols)
        {
            var c = Ui.Column(8);
            c.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            c.AddChild(Ui.Label(h, 19, UiTheme.Ink));
            c.AddChild(Ui.Label(s, 11, UiTheme.InkSoft));
            var these = open.Where(pick).ToList();
            foreach (var a in these) c.AddChild(BillCard(g, a));
            if (these.Count == 0) c.AddChild(Ui.Italic("none", 14, UiTheme.InkSoft));
            grid.AddChild(c);
        }
        if (open.Count == 0)
        {
            var wrap = Ui.Column(4);
            wrap.AddChild(grid);
            wrap.AddChild(Ui.Italic("No bills are before the House. Bring one in from Your interest, or wait for the next session.", 14, UiTheme.InkSoft, true));
            return wrap;
        }
        return grid;
    }

    private Control BillCard(GameSession g, ActSnapshot a)
    {
        bool mine = a.Promoter == g.Me;
        var card = new PanelContainer { MouseFilter = MouseFilterEnum.Stop, MouseDefaultCursorShape = CursorShape.PointingHand, TooltipText = "Click to lobby, read what it does, or whip your seats." };
        var edge = a.Major ? Palette.Vermilion : mine ? UiTheme.Gold : Palette.PaperEdge;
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
        c.AddChild(Ui.Italic(kind, 13, UiTheme.InkSoft, true));
        var odds = Ui.Row(Ui.Label("ODDS", 11, UiTheme.InkSoft));
        var bar = new OddsBar(a.ProbabilityNowPermille) { CustomMinimumSize = new Vector2(60, 12), SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        odds.AddChild(bar);
        odds.AddChild(Ui.Label(ParliamentPanel.Pct(a.ProbabilityNowPermille), 19, UiTheme.Ink));
        c.AddChild(odds);
        c.AddChild(Ui.Label($"For {Ui.Money(a.ProEffortFarthings)}   Against {Ui.Money(a.ConEffortFarthings)}", 13, UiTheme.InkSoft));
        string id = a.Id;
        card.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) Select(id); };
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
        c.AddChild(Ui.Label(caps, 12, UiTheme.InkSoft));
        var big = Ui.Label(value, 30, v >= alarm ? Palette.Vermilion : UiTheme.Ink);
        Ui.UseDisplayFont(big);
        c.AddChild(big);
        c.AddChild(new OddsBar(v * 1000 / max, color, mark * 1000 / max) { CustomMinimumSize = new Vector2(140, 12) });
        c.AddChild(Ui.Italic(note, 13, UiTheme.InkSoft));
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
            r.AddChild(Ui.Label(v, 17, UiTheme.Ink));
            if (note != null) r.AddChild(Ui.Italic(note, 14, UiTheme.InkSoft));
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

    /// <summary>The Commons: government benches above, opposition below, the Speaker's chair, the table and the bar.</summary>
    private partial class Chamber : Control
    {
        private const int Rows = 5;
        private readonly string[] _seat;                 // faction id per seat, top side then bottom
        private readonly bool[] _mine, _rival;
        private readonly int _perSide;
        private readonly bool _debate;
        private readonly Dictionary<string, string> _names;
        private readonly List<(Vector2 at, int seat)> _dots = new();
        private float _radius;

        public Chamber(PoliticsSnapshot pol, int members, int mySeats, int rivalSeats, bool debate)
        {
            _debate = debate;
            _names = pol.Factions.ToDictionary(f => f.Id, f => f.Name);
            _perSide = (members + 1) / 2;
            _seat = new string[members];
            _mine = new bool[members]; _rival = new bool[members];
            // Seat counts by largest remainder, in a fixed order: landed, Crown & Church, commerce, radicals.
            string[] order = { "landed", "crown_church", "manufacturers", "radicals" };
            var facs = order.Select(id => pol.Factions.FirstOrDefault(f => f.Id == id)).Where(f => f != null).Select(f => f!)
                .Concat(pol.Factions.Where(f => !order.Contains(f.Id))).ToList();
            long total = Math.Max(1, facs.Sum(f => f.SeatsPermille));
            var counts = facs.Select(f => (int)(f.SeatsPermille * members / total)).ToArray();
            var rem = facs.Select((f, i) => (i, r: f.SeatsPermille * members % total)).OrderByDescending(x => x.r).ToList();
            for (int k = 0; counts.Sum() < members; k++) counts[rem[k % rem.Count].i]++;
            int s = 0;
            for (int i = 0; i < facs.Count; i++) for (int n = 0; n < counts[i] && s < members; n++) _seat[s++] = facs[i].Id;
            while (s < members) _seat[s++] = facs.Count > 0 ? facs[^1].Id : "";
            // Your members sit with commerce (or the largest bloc), rival houses' with the landed interest, at the gangway end.
            string myBloc = counts.Length > 2 && counts[2] > 0 ? facs[2].Id : facs.Count > 0 ? facs[0].Id : "";
            int marked = 0;
            for (int i = 0; i < members && marked < mySeats; i++) if (_seat[i] == myBloc) { _mine[i] = true; marked++; }
            marked = 0;
            for (int i = members - 1; i >= 0 && marked < rivalSeats; i--) if (_seat[i] == facs[0].Id && !_mine[i]) { _rival[i] = true; marked++; }
            MouseFilter = MouseFilterEnum.Pass;
        }

        public override void _Draw()
        {
            var font = GetThemeDefaultFont();
            var r = new Rect2(Vector2.Zero, Size);
            DrawRect(r, new Color("e6d7b6"));
            for (float x = 6; x < Size.X; x += 7) DrawLine(new Vector2(x, 0), new Vector2(x, Size.Y), new Color(UiTheme.Ink, 0.035f));
            DrawRect(r.Grow(-1), UiTheme.Ink, false, 2);
            DrawRect(r.Grow(-8), new Color(UiTheme.Ink, 0.4f), false, 1);
            int fs = 18;
            void Centered(string t, float y, int size, Color c)
            {
                float w = font.GetStringSize(t, HorizontalAlignment.Left, -1, size).X;
                DrawString(font, new Vector2((Size.X - w) / 2, y), t, HorizontalAlignment.Left, -1, size, c);
            }
            Centered("Government benches", 30, fs, UiTheme.Ink);
            Centered("Opposition benches", Size.Y - 14, fs, UiTheme.Ink);

            float left = Size.X * 0.14f, right = Size.X * 0.92f;
            float benchTop = 46, benchBottom = Size.Y - 40;
            int cols = (_perSide + Rows - 1) / Rows;
            float pitch = Mathf.Min((right - left) / cols, (benchBottom - benchTop) * 0.36f / Rows);
            _radius = pitch * 0.42f;
            float sideH = pitch * Rows;
            float topY = benchTop, botY = benchBottom - sideH;
            var green = new Color("b9c08f");
            _dots.Clear();
            for (int side = 0; side < 2; side++)
            {
                float y0 = side == 0 ? topY : botY;
                for (int row = 0; row < Rows; row++)
                    DrawRect(new Rect2(left - 4, y0 + row * pitch + 1, cols * pitch + 8, pitch - 2), green);
                for (int k = 0; k < _perSide; k++)
                {
                    int seat = side * _perSide + k;
                    if (seat >= _seat.Length) break;
                    int colIx = k / Rows, row = k % Rows;
                    if (side == 1) colIx = cols - 1 - colIx;               // opposition fills from the bar end
                    var at = new Vector2(left + colIx * pitch + pitch / 2, y0 + row * pitch + pitch / 2);
                    _dots.Add((at, seat));
                    DrawCircle(at, _radius, SeatColor(_seat[seat]));
                    DrawArc(at, _radius, 0, Mathf.Tau, 12, new Color(0, 0, 0, 0.35f), 1);
                    if (_mine[seat]) DrawArc(at, _radius + 2.5f, 0, Mathf.Tau, 16, UiTheme.Gold, 2.5f);
                    if (_rival[seat]) for (int a = 0; a < 8; a += 2) DrawArc(at, _radius + 2.5f, a * Mathf.Tau / 8, (a + 1) * Mathf.Tau / 8, 4, Palette.Vermilion, 2f);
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
            DrawString(font, new Vector2(chair.Position.X, chair.End.Y + 22), "Speaker", HorizontalAlignment.Left, -1, 15, UiTheme.InkSoft);
            float barX = Size.X * 0.955f;
            DrawLine(new Vector2(barX, floorTop - 6), new Vector2(barX, floorBot + 6), UiTheme.Ink, 2.5f);
            DrawSetTransform(new Vector2(barX + 8, floorTop), Mathf.Pi / 2, Vector2.One);
            DrawString(font, Vector2.Zero, "Bar of the House", HorizontalAlignment.Left, -1, 13, UiTheme.InkSoft);
            DrawSetTransform(Vector2.Zero, 0, Vector2.One);
            if (_debate)
            {
                // Members on their feet at the despatch boxes.
                foreach (var (x, y, c) in new[] { (table.Position.X + table.Size.X * 0.6f, floorTop + 4, SeatColor("landed")), (table.Position.X + table.Size.X * 0.6f, floorBot - 4, SeatColor("manufacturers")) })
                {
                    DrawRect(new Rect2(x - 7, y - (y < mid ? 0 : 22), 14, 22), c);
                    DrawCircle(new Vector2(x, y < mid ? y - 6 : y - 28), 7, Palette.PaperLight);
                    DrawArc(new Vector2(x, y < mid ? y - 6 : y - 28), 7, 0, Mathf.Tau, 12, UiTheme.Ink, 1.5f);
                }
                Centered("The House is in debate", mid + 6, 16, Palette.Vermilion);
            }
        }

        public override string _GetTooltip(Vector2 at)
        {
            foreach (var (p, seat) in _dots)
                if (p.DistanceTo(at) <= _radius + 2)
                {
                    string f = _names.TryGetValue(_seat[seat], out var n) ? n : _seat[seat];
                    int count = _seat.Count(x => x == _seat[seat]);
                    return $"{f}: {count} members" + (_mine[seat] ? "\nOne of your seats" : _rival[seat] ? "\nA rival house's seat" : "");
                }
            return "";
        }
    }
}
