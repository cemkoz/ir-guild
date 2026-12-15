using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using IRGuild.Sim;
using IRGuild.Sim.Data;
using IRGuild.Sim.Politics;

namespace IRGuild.Client;

/// <summary>
/// The Parliament tab (ADR-011): the temper of the country, bills before the House as Row → Folio lists with lobbying,
/// your influence (boroughs, places, seats), bills you can introduce, and private Acts for new plots.
/// </summary>
public partial class ParliamentPanel : VBoxContainer
{
    private GameSession? _g;
    private Action? _changed;

    /// <summary>Mount anywhere: <c>var p = new ParliamentPanel(); p.Bind(session, onCommandSent); parent.AddChild(p);</c>
    /// then call <see cref="Refresh"/> whenever the snapshot changes. Pair with a <see cref="DebateOverlay"/> on the root.</summary>
    public void Bind(GameSession g, Action? onCommandSent = null) { _g = g; _changed = onCommandSent; Refresh(); }

    public void Refresh()
    {
        if (_g is null) return;
        Ui.Clear(this);
        Build(this, _g, () => { if (_changed is null) Refresh(); else _changed(); });
    }

    public override void _Ready() { SizeFlagsHorizontal = SizeFlags.ExpandFill; AddThemeConstantOverride("separation", 6); }

    private static readonly long[] Amounts = { 100, 500, 1000, 5000, 20000 };
    private static int _amountIx = 1;
    // Bill composer state survives refreshes.
    private static int _template, _good, _building, _rival, _rate = 1, _city, _plotKind;
    private static string _billTitle = "", _privateTitle = "";

    /// <summary>"Short title" box: the member names the bill; blank leaves the clerk's default (shown as the placeholder).</summary>
    private static Control TitleBox(string current, string clerkDefault, Action<string> set)
    {
        var box = new LineEdit { Text = current, PlaceholderText = clerkDefault, MaxLength = BillTitle.MaxLength, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            TooltipText = "Name your bill. Leave blank for the clerk's title." };
        box.TextChanged += t => set(t);
        var row = Ui.Row(Ui.Label("Short title", 13, UiTheme.InkSoft), box);
        return row;
    }
    private static readonly int[] Rates = { 20, 50, 100, 200 };

    /// <summary>House colours per graphics mock (PR 65): landed sap green, commerce Prussian, Crown &amp; Church madder, radicals gamboge.</summary>
    public static Color FactionColor(string id) => id switch
    {
        "landed" => Palette.SapGreen,
        "manufacturers" => Palette.Prussian,
        "crown_church" => Palette.Madder,
        "radicals" => Palette.Gamboge,
        _ => Palette.Umber,
    };

    public static void Build(VBoxContainer body, GameSession g, Action refresh)
    {
        var pol = g.Snap.Politics;
        if (pol is null) { body.AddChild(Ui.Label("There is no Parliament in this scenario.", 15, UiTheme.InkSoft)); return; }
        var data = g.Data.Politics;

        body.AddChild(Temper(g, pol));
        body.AddChild(Ui.Spacer(0, 6));

        // ---- Bills before Parliament
        var open = pol.Acts.Where(a => a.Stage == "Proposed").OrderByDescending(a => a.ProbabilityNowPermille).ToList();
        body.AddChild(SectionHead("Bills before Parliament", $"Session ends in {Ui.MonthName(pol.SessionMonth)}. Blocking a bill costs less than passing it."));
        if (open.Count == 0) body.AddChild(Ui.Label("No bills before the House.", 14, UiTheme.InkSoft));
        else
        {
            body.AddChild(AmountPicker(refresh));
            foreach (var a in open) ActRow(body, g, pol, a, refresh);
        }

        // ---- Your influence
        body.AddChild(SectionHead("Your influence", "Seats whip your family's votes onto every bill you take a side on."));
        InfluenceRow(body, g, pol, refresh);

        // ---- Private Acts
        body.AddChild(SectionHead("Private Acts", "A successful petition grants your house one exclusive plot."));
        PrivateRow(body, g, pol, refresh);

        // ---- Introduce a bill
        body.AddChild(SectionHead("Introduce a bill", "Factions react to what a bill does. A family without a seat pays an MP to bring it in."));
        BillRow(body, g, pol, refresh);
        DormantRows(body, g, pol, refresh);

        // ---- Statute book
        var passed = pol.Acts.Where(a => a.Stage == "Passed").OrderBy(a => a.PassedYear).ToList();
        if (passed.Count > 0)
        {
            body.AddChild(SectionHead("The statute book", ""));
            foreach (var a in passed.AsEnumerable().Reverse().Take(12))
                body.AddChild(Ui.Label($"{a.PassedYear}   {a.Name}", 14, UiTheme.InkSoft, true));
        }
    }

    // ------------------------------------------------------------------ header

    private static Control Temper(GameSession g, PoliticsSnapshot pol)
    {
        var box = new PanelContainer();
        box.AddThemeStyleboxOverride("panel", UiTheme.Box(Palette.PaperLight, UiTheme.Rule, 1, 2, 14, 10));
        var col = Ui.Column(6);
        box.AddChild(col);
        var figs = new HFlowContainer(); // wraps in the narrow card instead of widening it
        figs.AddThemeConstantOverride("h_separation", 32);
        string temper = pol.ThreatPermille switch { < 150 => "Quiet", < 350 => "Restless", < 600 => "Agitated", _ => "Revolutionary" };
        var tc = pol.ThreatPermille < 350 ? UiTheme.InkSoft : pol.ThreatPermille < 600 ? Palette.Gamboge : Palette.Vermilion;
        figs.AddChild(Fig("Temper of the country", $"{temper}  {Pct(pol.ThreatPermille)}", tc,
            "Threat of disorder, from grievances: dear bread and visible privilege. It raises the odds of Reform and the risk of riots."));
        figs.AddChild(Fig("Bread", $"{Pct(pol.BreadIndexPermille)} of normal", pol.BreadIndexPermille > 1150 ? Palette.Vermilion : UiTheme.Ink,
            "London grain price against its ten-year average."));
        figs.AddChild(Fig("A pound of influence buys", $"{Pct(pol.MoneyEffortPermille)}", UiTheme.Ink,
            "Reform, the ballot and corrupt-practices laws make money count for less in Parliament."));
        col.AddChild(figs);

        // Faction seat shares as one bar.
        var bar = new HBoxContainer { CustomMinimumSize = new Vector2(0, 18) };
        bar.AddThemeConstantOverride("separation", 0);
        for (int i = 0; i < pol.Factions.Count; i++)
        {
            var f = pol.Factions[i];
            var seg = new ColorRect { Color = FactionColor(f.Id), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                SizeFlagsStretchRatio = Math.Max(1, f.SeatsPermille), TooltipText = $"{f.Name}: {Pct(f.SeatsPermille)} of the House", MouseFilter = Control.MouseFilterEnum.Pass };
            bar.AddChild(seg);
        }
        col.AddChild(bar);
        var legend = new HFlowContainer();
        legend.AddThemeConstantOverride("h_separation", 16);
        for (int i = 0; i < pol.Factions.Count; i++)
            legend.AddChild(Ui.Label($"■ {pol.Factions[i].Name} {Pct(pol.Factions[i].SeatsPermille)}", 12, FactionColor(pol.Factions[i].Id)));
        col.AddChild(legend);
        var levers = string.Join("   ", pol.Levers.Select(l => (l.On ? "● " : "○ ") + l.Name));
        col.AddChild(Ui.Label(levers, 12, UiTheme.InkSoft, true));
        if (pol.Revolution) col.AddChild(Ui.Label("The old order has fallen to revolution.", 14, Palette.Vermilion));
        return box;
    }

    private static Control Fig(string label, string value, Color color, string tip)
    {
        var c = Ui.Column(0);
        c.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        c.AddChild(Ui.Label(label.ToUpperInvariant(), 11, UiTheme.InkSoft));
        var v = Ui.Label(value, 17, color);
        v.MouseFilter = Control.MouseFilterEnum.Pass; v.TooltipText = tip;
        c.AddChild(v);
        return c;
    }

    internal static Control SectionHead(string title, string sub)
    {
        var c = Ui.Column(0);
        c.AddChild(Ui.Spacer(0, 8));
        c.AddChild(Ui.Heading(title));
        if (sub != "") c.AddChild(Ui.Label(sub, 13, UiTheme.InkSoft, true));
        return c;
    }

    internal static Control AmountPicker(Action refresh)
    {
        var row = Ui.Row(Ui.Label("Spend per order", 13, UiTheme.InkSoft));
        var pick = new OptionButton();
        foreach (var a in Amounts) pick.AddItem("£" + a.ToString("N0", CultureInfo.InvariantCulture));
        pick.Selected = _amountIx;
        pick.ItemSelected += i => { _amountIx = (int)i; refresh(); };
        row.AddChild(pick);
        return row;
    }

    private static long Amount => Amounts[_amountIx] * Money.FarthingsPerPound;

    public static string Pct(long permille) => (permille / 10.0).ToString(permille < 100 ? "0.#" : "0", CultureInfo.InvariantCulture) + "%";

    // ------------------------------------------------------------------ bills

    internal static void ActRow(VBoxContainer body, GameSession g, PoliticsSnapshot pol, ActSnapshot a, Action refresh)
    {
        long p = a.ProbabilityNowPermille;
        var verdict = p >= 150 && p < 500 ? Folio.Verdict.Marginal : Folio.Verdict.Neutral;
        string vt = p >= 500 ? "LIKELY" : p >= 150 ? "CONTESTED" : "UNLIKELY";
        var def = a.Kind == "Public" ? g.Data.Politics.Acts[g.Data.Politics.ActIndex(a.Id)] : null;
        string desc = a.Kind switch
        {
            "Private" => $"Private bill promoted by {FirmName(g, a.Promoter)}",
            "Bill" => $"Introduced by {FirmName(g, a.Promoter)}",
            _ => a.Major ? "A great question: it will come to a Great Debate" : "Public bill",
        };
        var mine = MyStance(g, a);
        var figs = new List<Folio.Figure>
        {
            new("Odds this session", Pct(p), null, a.Major ? "Chance that it reaches a division and carries this session." : "Chance it passes this session."),
            new("Money for / against", $"{Ui.Money(a.ProEffortFarthings)} / {Ui.Money(a.ConEffortFarthings)}", null, "What families have spent this session (on top of the factions' standing pressure)."),
            new("Your side", mine),
        };
        if (a.SessionsLeft > 0) figs.Add(new("Sessions left", a.SessionsLeft.ToString(), null, "A family's bill lapses if it has not passed within this many more sessions."));
        var actions = Ui.Row(
            Ui.Button("For", () => Lobby(g, a.Id, "aye"), $"Spend {Ui.Money(Amount)} for this bill", mine == "Against"),
            Ui.Button("Against", () => Lobby(g, a.Id, "no"), $"Spend {Ui.Money(Amount)} against this bill", mine == "For"));
        Folio.AddRow(body, "parliament-acts", a.Id, null, ShortName(a.Name), Gloss(a.Name, desc), figs, verdict, vt, () => ActFolio(g, pol, a, def), refresh, actions, link: "act:" + a.Id);
    }

    private static string MyStance(GameSession g, ActSnapshot a) =>
        a.For.Contains(g.Me) ? "For" : a.Against.Contains(g.Me) ? "Against" : "—";

    private static HFlowContainer Actions(params Control[] buttons)
    {
        var row = new HFlowContainer();
        row.AddThemeConstantOverride("h_separation", 8);
        row.AddThemeConstantOverride("v_separation", 6);
        foreach (var button in buttons) row.AddChild(button);
        return row;
    }

    private static Control ActFolio(GameSession g, PoliticsSnapshot pol, ActSnapshot a, ActDef? def)
    {
        var c = Ui.Column(10);
        c.AddChild(Folio.Section(1, "What it does"));
        var effects = Ui.Label(Effects(g, a, def), 14, UiTheme.Ink, true);
        if (def != null)
        {
            effects.MouseFilter = Control.MouseFilterEnum.Pass;
            effects.TooltipText = $"First pressed in {def.ProposedFrom}. Historically passed in {def.Year}.";
        }
        c.AddChild(effects);

        c.AddChild(Folio.Section(2, "Who gains, who loses"));
        var stakes = new HFlowContainer();
        stakes.AddThemeConstantOverride("h_separation", 18);
        foreach (var s in a.Stakes.OrderByDescending(s => s.Permille))
        {
            var f = pol.Factions.First(x => x.Id == s.Faction);
            string mark = s.Permille > 150 ? "▲ for" : s.Permille < -150 ? "▼ against" : "· indifferent";
            stakes.AddChild(Ui.Label($"{f.Name}: {mark}", 13, s.Permille > 150 ? Palette.Prussian : s.Permille < -150 ? Palette.Umber : UiTheme.InkSoft));
        }
        c.AddChild(stakes);

        c.AddChild(Folio.Section(3, "Numbers"));
        c.AddChild(Folio.Numbers(
            ("Odds now", Pct(a.ProbabilityNowPermille), "This session, with what has been spent so far."),
            ("Last session", a.LastProbabilityPermille > 0 ? Pct(a.LastProbabilityPermille) : "—", null),
            ("Public opinion", (a.OpinionPermille / 1000.0).ToString("0.0", CultureInfo.InvariantCulture), "Built by agitation, petitions and Leagues; decays each year."),
            ("Before the House since", a.ProposedYear.ToString(CultureInfo.InvariantCulture), null)));

        c.AddChild(Folio.Section(4, "Act"));
        var row = Actions(
            Ui.Button($"Spend {Ui.Money(Amount)} for", () => Lobby(g, a.Id, "aye")),
            Ui.Button($"Spend {Ui.Money(Amount)} against", () => Lobby(g, a.Id, "no")),
            Ui.Button("Whip my seats for", () => Lobby(g, a.Id, "aye", 0), "Declare for the bill at no cost: your boroughs and seats vote with you."),
            Ui.Button("Whip my seats against", () => Lobby(g, a.Id, "no", 0)));
        c.AddChild(row);
        var leagues = pol.Leagues.Where(l => l.Act == a.Id).ToList();
        var lr = Actions();
        foreach (var l in leagues)
        {
            bool member = l.Members.Contains(g.Me);
            lr.AddChild(Ui.Label($"League {(l.Side == "aye" ? "for" : "against")} ({l.Members.Count} families)", 13, UiTheme.InkSoft));
            if (!member) lr.AddChild(Ui.Button("Join", () => g.Do(new JoinLeagueCommand(g.Tick, g.Me, l.Id))));
        }
        if (!leagues.Any(l => l.Side == "aye")) lr.AddChild(Ui.Button("Found a League for", () => g.Do(new FoundLeagueCommand(g.Tick, g.Me, a.Id, "aye")),
            $"About {Ui.Money(g.Data.Politics.LeagueFoundCost)}. Members' efforts count for more, and the League builds opinion every year."));
        if (!leagues.Any(l => l.Side == "no")) lr.AddChild(Ui.Button("Found a League against", () => g.Do(new FoundLeagueCommand(g.Tick, g.Me, a.Id, "no"))));
        c.AddChild(lr);
        return c;
    }

    private static void Lobby(GameSession g, string act, string side, long? amount = null)
    {
        g.Do(new LobbyCommand(g.Tick, g.Me, act, side, amount ?? Amount));
    }

    internal static string Effects(GameSession g, ActSnapshot a, ActDef? def)
    {
        var p = g.Data.Politics;
        if (a.Kind == "Private") return $"Creates a new {a.PlotKind} plot in {CityName(g, a.City)}, reserved for {FirmName(g, a.Promoter)}.";
        if (a.Kind == "Bill")
            return a.Template switch
            {
                "Bounty" => $"Pays producers of {GoodName(g, a.Good)} a bounty of {a.Permille / 10.0:0.#}% of its price on every unit made.",
                "Duty" => $"Duties on imported {GoodName(g, a.Good)} ({a.Permille / 10.0:0.#}% of price), a rent to home producers.",
                "Regulation" => $"Regulates every works of this kind: costs rise by {a.Permille / 10.0:0.#}% of wages.",
                "Burden" => $"Rating and nuisance clauses against {FirmName(g, a.TargetFirm)}: a levy of {a.Permille / 10.0:0.#}% of its sales.",
                _ => "",
            };
        if (def is null) return "";
        var e = def.Effects;
        var parts = new List<string>();
        foreach (var l in e.LeversOff) parts.Add($"Ends {p.Levers[l].Name.ToLowerInvariant()}");
        foreach (var l in e.LeversOn) parts.Add($"Establishes {p.Levers[l].Name.ToLowerInvariant()}");
        var shifts = p.Factions.Where(f => e.SeatShift[f.Index].Raw != 0).Select(f => $"{f.Name} {(e.SeatShift[f.Index].Raw > 0 ? "gain" : "lose")} seats").ToList();
        if (shifts.Count > 0) parts.Add(string.Join(", ", shifts));
        if (e.MoneyEffortMultiplier.Raw != Sim.Numerics.Fixed.One.Raw) parts.Add("Money counts for less in Parliament");
        foreach (var (good, permille) in e.Duties) parts.Add(permille > 0 ? $"Duties on {g.Data.Goods[good].Name.ToLowerInvariant()}" : $"Free trade in {g.Data.Goods[good].Name.ToLowerInvariant()}");
        if (e.RegulatedBuildings.Length > 0) parts.Add($"Regulates {string.Join(" and ", e.RegulatedBuildings.Select(b => g.Data.BuildingTypes[b].Name.ToLowerInvariant() + "s"))} (+{e.RegulationPermille / 10.0:0.#}% of wages)");
        foreach (var gr in p.Groups.Where(x => e.GrievanceShift[x.Index].Raw != 0))
            parts.Add($"{gr.Name} {(e.GrievanceShift[gr.Index].Raw < 0 ? "are appeased" : "are aggrieved")}");
        if (parts.Count == 0 && e.Flags.Length > 0) parts.Add("Changes the law of " + string.Join(", ", e.Flags.Select(f => f.Replace('_', ' '))));
        return parts.Count == 0 ? "No direct effects listed." : string.Join(". ", parts) + ".";
    }

    // ------------------------------------------------------------------ influence

    internal static void InfluenceRow(VBoxContainer body, GameSession g, PoliticsSnapshot pol, Action refresh)
    {
        var fam = pol.Families.First(f => f.Firm == g.Me);
        var figs = new List<Folio.Figure>
        {
            new("Seats", (fam.Boroughs + fam.Seats).ToString(CultureInfo.InvariantCulture), null, $"{fam.Boroughs} pocket boroughs, {fam.Seats} won at elections"),
            new("Places", fam.Places.ToString(CultureInfo.InvariantCulture)),
            new("Standing", Pct(fam.SigmaPermille), null, "Your family's rank among the great families. It multiplies your influence and opens places and elections."),
        };
        Folio.AddRow(body, "parliament-influence", "influence", null, "Your family's interest", fam.Hostility.Count > 0 ? $"Families bearing you a grudge: {fam.Hostility.Count}" : "",
            figs, Folio.Verdict.Neutral, null, () =>
            {
                var c = Ui.Column(8);
                c.AddChild(Folio.Section(1, "Pocket boroughs"));
                c.AddChild(Ui.Label(pol.BoroughsAvailable > 0
                    ? $"{pol.BoroughsAvailable} borough patrons will sell. Next price {Ui.Money(pol.BoroughPriceFarthings)}. Visible privilege feeds grievance."
                    : "Pocket boroughs no longer exist.", 14, UiTheme.Ink, true));
                c.AddChild(Ui.Button($"Buy a borough ({Ui.Money(pol.BoroughPriceFarthings)})", () => g.Do(new BuyBoroughCommand(g.Tick, g.Me)), null, pol.BoroughsAvailable == 0));
                c.AddChild(Folio.Section(2, "Places"));
                c.AddChild(Ui.Label(pol.PlacesAvailable > 0
                    ? $"{pol.PlacesAvailable} places vacant at {Ui.Money(pol.PlaceCostFarthings)}, paying {Ui.Money(g.Data.Politics.Places.SalaryPerYearFarthings)} a year. Only for families of standing."
                    : "Places have been abolished or none is vacant.", 14, UiTheme.Ink, true));
                c.AddChild(Ui.Button("Take a place", () => g.Do(new BuyPlaceCommand(g.Tick, g.Me)), null, pol.PlacesAvailable == 0));
                c.AddChild(Folio.Section(3, "Elections"));
                c.AddChild(Ui.Label(fam.Standing ? "Your candidate stands at this session's elections."
                    : $"Put up a candidate for {Ui.Money(g.Data.Politics.Seats.ContestCostFarthings)}. Standing improves the chance. Seats last seven years.", 14, UiTheme.Ink, true));
                c.AddChild(Ui.Button("Stand for a seat", () => g.Do(new StandForSeatCommand(g.Tick, g.Me)), null, fam.Standing));
                c.AddChild(Folio.Numbers(("Spent on politics last month", Ui.Money(fam.SpendLastMonth), null), ("Income from the state", Ui.Money(fam.IncomeLastMonth), "Places, bounties and duty rents.")));
                return c;
            }, refresh);
    }

    // ------------------------------------------------------------------ bills you can introduce

    private static readonly string[] Templates = { "bounty", "duty", "regulation", "burden" };
    private static readonly string[] TemplateNames = { "Bounty on a good", "Duties on imports", "Regulate an industry", "Burden a rival" };

    internal static void BillRow(VBoxContainer body, GameSession g, PoliticsSnapshot pol, Action refresh)
    {
        var p = g.Data.Politics;
        bool seat = pol.Families.First(f => f.Firm == g.Me) is { } fam && fam.Boroughs + fam.Seats > 0;
        long fee = p.Bills.ProposalFeeFarthings + (seat ? 0 : p.Bills.PatronageFeeFarthings);
        int next = NextBill(g, pol);
        Folio.AddRow(body, "parliament-bills", "new", null, "A bill of your own", next > 0 ? $"Your house's next bill: {next}" : "Bounties, duties, regulation, or a burden on a rival",
            new List<Folio.Figure> { new("Fee", Ui.Money(fee), null, seat ? "Your own MP brings it in." : "Includes paying an MP to bring it in."),
                new("Next bill", next > 0 ? next.ToString() : "now", null, BillRuleText(p)) },
            next > 0 ? Folio.Verdict.Locked : Folio.Verdict.Neutral, null, () =>
            {
                var c = Ui.Column(8);
                var kind = new OptionButton();
                foreach (var n in TemplateNames) kind.AddItem(n);
                kind.Selected = _template;
                kind.ItemSelected += i => { _template = (int)i; refresh(); };
                c.AddChild(Ui.Row(Ui.Label("Kind", 13, UiTheme.InkSoft), kind));
                var target = new OptionButton { FitToLongestItem = false, ClipText = true, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                var rivals = g.Snap.Firms.Where(f => f.Id != g.Me && !f.Bankrupt).ToList();
                var eligible = new GoodsList(g, GoodsView.Bills);
                int sel = _template <= 1 ? Math.Max(0, eligible.Items.FindIndex(x => x.Index == _good)) : _template == 2 ? _building : _rival;
                if (_template <= 1)
                    g.Sectors.PickList(target, eligible.Items.Select((x, i) => (i, x.Name, x.Sector, SectorGuide.Stage(x))), sel);
                else if (_template == 2)
                    g.Sectors.PickList(target, g.Data.BuildingTypes.Select((x, i) => (i, x.Name, x.Sector, g.Sectors.Stage(x))), sel);
                else
                {
                    foreach (var r in rivals) target.AddItem(r.Name);
                    if (target.ItemCount > 0) target.Selected = Math.Min(sel, target.ItemCount - 1);
                }
                target.ItemSelected += i =>
                {
                    int index = target.GetItemId((int)i);
                    if (_template <= 1) _good = eligible.Items[index].Index;
                    else if (_template == 2) _building = index;
                    else _rival = index;
                    refresh();
                };
                var rate = new OptionButton();
                foreach (var r in Rates) rate.AddItem($"{r / 10.0:0.#}%");
                rate.Selected = _rate;
                rate.ItemSelected += i => _rate = (int)i;
                c.AddChild(Ui.Row(Ui.Label(_template <= 1 ? "Good" : _template == 2 ? "Works" : "Rival", 13, UiTheme.InkSoft), target, Ui.Label("Rate", 13, UiTheme.InkSoft), rate));
                if (_template <= 1) eligible.AddToggle(c, refresh);
                int tsel = Math.Max(0, target.GetSelectedId());
                string clerk = _template switch
                {
                    0 => $"Bounty on {(eligible.Items.Count > tsel ? eligible.Items[tsel].Name : "")} Bill",
                    1 => $"Duties on {(eligible.Items.Count > tsel ? eligible.Items[tsel].Name : "")} Bill",
                    2 => $"{(g.Data.BuildingTypes.Count > tsel ? g.Data.BuildingTypes[tsel].Name : "")} Regulation Bill",
                    _ => $"{(rivals.Count > tsel ? rivals[tsel].Name : "")} Nuisance and Rating Bill",
                };
                c.AddChild(TitleBox(_billTitle, clerk, t => _billTitle = t));
                c.AddChild(Ui.Label(_template switch
                {
                    0 => "Producers of the good gain; everyone else pays. A bounty on bread grain angers the poor.",
                    1 => "A rent to home producers of the good. Food duties feed grievance.",
                    2 => "Radicals favour regulation; manufacturers resist it.",
                    _ => "Few will care either way, so it rarely passes. The rival will remember.",
                }, 13, UiTheme.InkSoft, true));
                c.AddChild(Ui.Label(BillRuleText(p), 13, UiTheme.InkSoft, true));
                c.AddChild(Ui.Button(next > 0 ? $"Next bill in {next}" : $"Introduce it ({Ui.Money(fee)})", () =>
                {
                    int t = Math.Max(0, target.GetSelectedId());
                    string tpl = Templates[_template];
                    string? title = BillTitle.Clean(_billTitle);
                    g.Do(_template switch
                    {
                        <= 1 => new ProposeBillCommand(g.Tick, g.Me, tpl, Good: eligible.Items[t].Id, Permille: Rates[_rate], Title: title),
                        2 => new ProposeBillCommand(g.Tick, g.Me, tpl, BuildingType: g.Data.BuildingTypes[t].Id, Permille: Rates[_rate], Title: title),
                        _ => new ProposeBillCommand(g.Tick, g.Me, tpl, TargetFirm: rivals.Count > t ? rivals[t].Id : "", Permille: Rates[_rate], Title: title),
                    });
                    _billTitle = "";
                }, null, next > 0 || target.ItemCount == 0));
                return c;
            }, refresh);
    }

    internal static int NextBill(GameSession g, PoliticsSnapshot pol) => pol.Families.First(f => f.Firm == g.Me).NextBillYear;

    internal static string BillRuleText(IRGuild.Sim.Politics.PoliticsData p) =>
        $"One bill per house every {p.BillCooldownYears} years; it lapses if not passed within {p.BillMaxSessions} sessions. Private Acts don't count.";

    internal static void DormantRows(VBoxContainer body, GameSession g, PoliticsSnapshot pol, Action refresh)
    {
        var p = g.Data.Politics;
        int year = g.Snap.Year;
        var soon = pol.Acts.Where(a => a.Stage == "Dormant" && a.Kind == "Public").OrderBy(a => a.HistoricalYear).Take(4).ToList();
        bool seat = pol.Families.First(f => f.Firm == g.Me) is { } fam && fam.Boroughs + fam.Seats > 0;
        long fee = p.Bills.ProposalFeeFarthings + (seat ? 0 : p.Bills.PatronageFeeFarthings);
        int next = NextBill(g, pol);
        foreach (var a in soon)
        {
            var def = p.Acts[p.ActIndex(a.Id)];
            bool ready = def.Requires.All(r => pol.Acts.First(x => x.Id == p.Acts[r].Id).Stage == "Passed");
            Folio.AddRow(body, "parliament-dormant", a.Id, null, ShortName(a.Name), Gloss(a.Name, ready ? "Not yet before Parliament: you could bring it in early" : "Needs earlier Acts first"),
                new List<Folio.Figure> { new("Expected", $"about {def.ProposedFrom}"), new("Fee to bring in", Ui.Money(fee)) },
                ready ? Folio.Verdict.Neutral : Folio.Verdict.Locked, ready ? "DORMANT" : null, () =>
                {
                    var c = Ui.Column(8);
                    c.AddChild(Ui.Label(Effects(g, a, def), 14, UiTheme.Ink, true));
                    if (next > 0) c.AddChild(Ui.Label($"Counts as your house's bill. {BillRuleText(p)}", 13, UiTheme.InkSoft, true));
                    c.AddChild(Ui.Button(next > 0 ? $"Next bill in {next}" : $"Bring it in now ({Ui.Money(fee)})", () => g.Do(new ProposeBillCommand(g.Tick, g.Me, "register", Act: a.Id)), null, !ready || next > 0));
                    return c;
                }, refresh, link: "act:" + a.Id);
        }
    }

    // ------------------------------------------------------------------ private Acts

    internal static void PrivateRow(VBoxContainer body, GameSession g, PoliticsSnapshot pol, Action refresh)
    {
        var p = g.Data.Politics;
        var cities = g.Data.Cities.Where(c => !c.Abroad).ToList();
        var mine = pol.Acts.Where(a => a.Kind == "Private" && a.Promoter == g.Me && a.PlotKind != null).ToList();
        Folio.AddRow(body, "parliament-private", "new", null, "Promote a private Act", "One new plot of land in a town, for your family alone",
            new List<Folio.Figure>(), Folio.Verdict.Neutral, null, () =>
            {
                var c = Ui.Column(8);
                var city = new OptionButton { FitToLongestItem = false, ClipText = true, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                foreach (var ct in cities) city.AddItem(ct.Name);
                city.Selected = Math.Min(_city, cities.Count - 1);
                city.ItemSelected += i => { _city = (int)i; refresh(); };
                var ct0 = cities[Math.Min(_city, cities.Count - 1)];
                var kinds = ct0.PlotKinds.Distinct().Where(k => p.PrivateFeeByKind[Array.IndexOf(GameData.PlotKindNames, k)] >= 0).ToList();
                var kind = new OptionButton();
                foreach (var k in kinds) kind.AddItem(k);
                if (kinds.Count > 0) kind.Selected = Math.Min(_plotKind, kinds.Count - 1);
                kind.ItemSelected += i => { _plotKind = (int)i; refresh(); };
                c.AddChild(Ui.Row(Ui.Label("Town", 13, UiTheme.InkSoft), city, Ui.Label("Land", 13, UiTheme.InkSoft), kind));
                if (kinds.Count > 0)
                {
                    string k = kinds[Math.Min(_plotKind, kinds.Count - 1)];
                    long fee = p.PrivateFeeByKind[Array.IndexOf(GameData.PlotKindNames, k)];
                    var plots = g.CitySnap(ct0.Id).Plots.Where(x => x.Kind == k).ToList();
        c.AddChild(Ui.Label(Grant(g, k, ct0.Id), 14, UiTheme.Ink, true));
                    c.AddChild(Ui.Label($"{ct0.Name} has {plots.Count} {k} plots now, {plots.Count(x => x.Building is null && (x.ReservedFor is null || x.ReservedFor == g.Me))} free to you. " +
                        $"Counsel, surveys and fees: {Ui.Money(fee)}, sunk whether it passes or not. Passes more easily where that land is scarce; fails after {p.PrivateMaxSessions} sessions. Rivals can lobby against it.", 13, UiTheme.InkSoft, true));
                    c.AddChild(TitleBox(_privateTitle, $"{ct0.Name} {char.ToUpperInvariant(k[0])}{k[1..]} Act", t => _privateTitle = t));
                    c.AddChild(Ui.Button($"Petition Parliament ({Ui.Money(fee)})", () =>
                    {
                        g.Do(new PromotePrivateActCommand(g.Tick, g.Me, ct0.Id, k, BillTitle.Clean(_privateTitle)));
                        _privateTitle = "";
                    }));
                }
                return c;
            }, refresh);

        // Your petitions and grants, each saying what it gives.
        foreach (var a in mine.OrderByDescending(a => a.ProposedYear))
        {
            string town = CityName(g, a.City);
            if (a.Stage == "Passed")
            {
                var plot = GrantedPlots(g, a.City!, a.PlotKind!).FirstOrDefault(x => x.Building is null);
                string where = plot is null ? $"built on" : $"vacant: plot {plot.Id}, outlined in gold in {town}'s town view";
                body.AddChild(Ui.Label($"✓ {a.Name} ({a.PassedYear}): granted {Grant(g, a.PlotKind!, a.City!)} Now {where}.", 13, Palette.SapGreen, true));
            }
            else if (a.Stage == "Proposed")
                body.AddChild(Ui.Label($"● {a.Name}: before the House, {Pct(a.ProbabilityNowPermille)} to pass this session. Would grant {Grant(g, a.PlotKind!, a.City!)}", 13, UiTheme.Ink, true));
            else
                body.AddChild(Ui.Label($"✗ {a.Name}: lost. The fees are gone.", 13, UiTheme.InkSoft, true));
        }
    }

    /// <summary>Plain words for what a private Act's plot is good for.</summary>
    private static string Grant(GameSession g, string kind, string city)
    {
        var fits = g.Data.BuildingTypes.Where(t => t.FitsPlot(kind)).Select(t => t.Name.ToLowerInvariant()).ToList();
        return $"one new {kind} plot in {CityName(g, city)}, reserved for your family" + (fits.Count > 0 ? $" (suits {string.Join(", ", fits)})." : ".");
    }

    private static IEnumerable<PlotSnapshot> GrantedPlots(GameSession g, string city, string kind) =>
        g.CitySnap(city).Plots.Where(x => x.Kind == kind && x.ReservedFor == g.Me);

    // ------------------------------------------------------------------ helpers

    /// <summary>Row titles don't wrap: keep the Act's short title there and move "(gloss)" into the descriptor.</summary>
    public static string ShortName(string name) { int i = name.IndexOf(" ("); return i > 0 ? name[..i] : name; }
    private static string Gloss(string name, string desc)
    {
        int i = name.IndexOf(" (");
        if (i <= 0) return desc;
        var gloss = name[(i + 2)..].TrimEnd(')');
        gloss = char.ToUpperInvariant(gloss[0]) + gloss[1..];
        return desc == "" ? gloss : gloss + ". " + desc;
    }

    public static string FirmName(GameSession g, string? id) => id is null ? "" : id == g.Me ? "you" : g.Snap.Firms.FirstOrDefault(f => f.Id == id)?.Name ?? id;
    private static string CityName(GameSession g, string? id) => id is null ? "" : g.City(id).Name;
    private static string GoodName(GameSession g, string? id) => id is null ? "" : g.Good(id).Name.ToLowerInvariant();
}
