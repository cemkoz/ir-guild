using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using IRGuild.Sim.Commands;
using IRGuild.Client.Widgets;
using IRGuild.Sim.Dynasty;

namespace IRGuild.Client;

/// <summary>
/// The family council (Family tab): standing, know-how, members and their suitors, sons-in-law as managers.
/// Opens by itself each January, after the marriage market has cleared. Reads WorldSnapshot.Families; acts by commands.
/// </summary>
public static class FamilyCouncil
{
    private const long Pound = 960;

    public static void Build(VBoxContainer body, GameSession g, Action refresh)
    {
        Ui.Clear(body);
        var fams = g.Snap.Families;
        var dd = g.Data.Dynasty;
        var fam = fams?.FirstOrDefault(f => f.Firm == g.Me);
        if (fams is null || dd is null || fam is null)
        {
            body.AddChild(Ui.Label("No family records available.", 14, UiTheme.InkSoft, true));
            return;
        }
        int live = fams.Count(f => !f.Extinct);
        int place = fams.Count(f => !f.Extinct && f.SigmaPermille > fam.SigmaPermille) + 1;

        // ── Header: crest, name, standing ──
        var head = Ui.Row();
        head.AddThemeConstantOverride("separation", 16);
        head.AddChild(Crest(g, fam));
        var hc = Ui.Column(2);
        hc.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        hc.AddChild(Ui.Label($"The {fam.Surname} family", 22, UiTheme.Ink, true));
        hc.AddChild(Ui.Label($"{ClassName(fam.Class)}, {fam.Denomination}. {RankText(fam)}", 14, UiTheme.InkSoft, true));
        hc.AddChild(Tip(Ui.Label($"Standing: {Ordinal(place)} of {live} families", 16, UiTheme.Gold, true),
            "Status is positional: what counts is your rank among families, so the price of rank rises as everyone gets richer. " +
            "Rank improves marriages, credit, patronage and your weight in Parliament."));
        hc.AddChild(Ui.Row(Ui.Button("Family tree", () => OpenTree(body, g, fam, dd, refresh),
            "Three generations: parents, the head and his wife, children and their husbands and wives, grandchildren. The recent dead are in mourning frames.")));
        head.AddChild(hc);
        body.AddChild(head);

        // ── Members ──
        body.AddChild(Ui.Rule());
        // Keep the order stable when an education command is sent. Put current decisions first.
        int Priority(PersonSnapshot p) =>
            p.Eligible && !p.Held && fam.Suitors.Any(s => s.PersonId == p.Id && s.Suitors.Count > 0) ? 0 :
            CanTeach(dd, p) && p.Age >= dd.File.KnowHow.TeachFromAge ? 1 :
            p.Role == "head" ? 2 : p.Role == "wife" ? 3 : 4;
        foreach (var m in fam.Members.OrderBy(Priority).ThenByDescending(m => m.Age))
        {
            var mm = m;
            var suit = fam.Suitors.FirstOrDefault(x => x.PersonId == m.Id);
            string desc = RoleWord(m.Role) + " · " + m.Age;
            if (CanTeach(dd, m)) desc += " · " + EducationText(dd, m);
            if (m.Manages is long b) desc += " · " + WorksName(g, b);
            var verdict = suit is { Suitors.Count: > 0 } && !m.Held ? Folio.Verdict.Marginal : Folio.Verdict.Neutral;
            Folio.AddRow(body, "members", m.Id.ToString(CultureInfo.InvariantCulture), null, m.Name, desc, Array.Empty<Folio.Figure>(), verdict,
                verdict == Folio.Verdict.Marginal ? "MARRIAGEABLE" : null, () => MemberFolio(g, dd, fam, mm, suit, refresh), refresh,
                lead: CouncilPortrait(g, fam, dd, m, 48));
        }

        // ── Sons-in-law ──
        if (fam.SonsInLaw.Count > 0)
        {
            body.AddChild(Ui.Rule());
            body.AddChild(Ui.Heading("Sons-in-law"));
            body.AddChild(Ui.Label("Sons-in-law lose less output than hired managers. Dismissal causes a public quarrel.", 13, UiTheme.InkSoft, true));
            foreach (var s in fam.SonsInLaw)
            {
                var ss = s;
                Folio.AddRow(body, "sil", s.Id.ToString(CultureInfo.InvariantCulture), null, s.Name, $"Married to your daughter {s.SpouseName}. Of the {s.BirthFamily} family.",
                    new List<Folio.Figure>
                    {
                        new("Loyalty", $"{s.LambdaPermille / 10}%", null,
                            "How much of the family's interest he takes as his own (40–80%). Children and a happy match raise it; widowhood and quarrels lower it."),
                        new("Best trade", BestTrade(dd, s.KnowHowPermille)),
                        new("Runs", s.Manages is long sb ? WorksName(g, sb) : "nothing"),
                    }, Folio.Verdict.Neutral, null, () => AppointFolio(g, fam, ss, refresh), refresh, lead: CouncilPortrait(g, fam, dd, s, 48));
            }
        }

        var figs = new List<Folio.Figure>
        {
            new("Status", (fam.StatusMilli / 1000.0).ToString("0.0", CultureInfo.InvariantCulture) + " " + Trend(fam.StatusTrendMilli),
                null, StatusTip(fam)),
            new("Household", Ui.Money(fam.DrawingsPerYear) + " a year", null,
                "What the family spends on living: a base, plus a share of its fortune, more the higher its standing, scaled by the head's " +
                "and wife's tastes (Frugal, Spendthrift, Collector...). Drawn monthly from the firm's cash above a working reserve; it shows on " +
                "the Family line of the accounts." +
                (fam.GamblingLastYear > 0 ? $"\nLast year the head won {Ui.Money(fam.GamblingLastYear)} at the tables." :
                 fam.GamblingLastYear < 0 ? $"\nLast year the head lost {Ui.Money(-fam.GamblingLastYear)} at the tables." : "")),
            new("Credit", $"×{fam.CreditMultiplierPermille / 1000.0:0.00}", null,
                "Bankers lend on character: the overdraft a bank will grant you is multiplied by this, from ×0.80 at the bottom of society to ×1.20 at the top."),
            new("In trade", $"{fam.VisibleTradePermille / 10}%", null,
                "The smell of the shop: how visibly the family runs its own works. Standing decays faster in trade, more so for gentry."),
            new("Frontier", $"{fam.FrontierIndustries} industr{(fam.FrontierIndustries == 1 ? "y" : "ies")}", null,
                "Industries in which someone in the family (or a son-in-law, at a discount) knows the trade well enough to run works at full output."),
        };
        Folio.AddRow(body, "family", "estate", null, "Land, house and good works",
            fam.LandFarthings > 0
                ? $"{Ui.Money(fam.LandFarthings)} of land, {fam.LandMaturePermille / 10}% of it held long enough to count in full."
                : "No land. New land counts for little until the family has held it for a generation.",
            figs, Folio.Verdict.Neutral, null, () => EstateFolio(g, fam, dd), refresh);

        // ── Know-how ──
        body.AddChild(Ui.Rule());
        body.AddChild(Tip(Ui.Heading("What the family knows"),
            "Relatives learn a trade by running works and can teach children. Their knowledge dies with them. A son-in-law contributes less."));
        body.AddChild(Ui.Label("Works without know-how lose up to 15% of output.", 13, UiTheme.InkSoft, true));
        body.AddChild(KnowHowGrid(dd, fam.KnowHowPermille, (int)(dd.File.KnowHow.FrontierThreshold * 1000)));
    }

    // ───────────────────────── Folios ─────────────────────────

    private static Control EstateFolio(GameSession g, FamilySnapshot fam, DynastyData dd)
    {
        var col = Ui.Column(6);
        var sd = dd.File.Status;
        col.AddChild(Folio.Section(1, "Land"));
        var income = Ui.Label($"Rent last year {Ui.Money(fam.LandRentLastYear)} · Land drawings ≈ {Ui.Money(g.Player.LandDrawingsPerYear)} a year", 14, UiTheme.Ink, true);
        income.MouseFilter = Control.MouseFilterEnum.Pass;
        income.TooltipText = "Household spending rises with wealth and standing. Land counts in both. Cash earns no rent.";
        col.AddChild(income);
        col.AddChild(Ui.Label($"Rent about {sd.LandRentAnnual * 100:0}% a year · Eligible collateral · Full standing after {sd.LandMaturityYears} years", 13, UiTheme.InkSoft, true));
        col.AddChild(Ui.Row(
            Ui.Button("Buy £500", () => g.Do(new BuyLandCommand(g.Tick, g.Me, 500 * Pound))),
            Ui.Button("Buy £2,000", () => g.Do(new BuyLandCommand(g.Tick, g.Me, 2000 * Pound))),
            Ui.Button("Sell £500", () => g.Do(new SellLandCommand(g.Tick, g.Me, 500 * Pound)), "Newest land goes first", fam.LandFarthings <= 0)));
        col.AddChild(Folio.Section(2, "Country house"));
        string house = fam.House switch { "built" => "The family has its country house.", "building" => "The house is being built.", _ => $"A country house costs {Ui.Money(sd.CountryHouseCostFarthings)} and takes {sd.CountryHouseBuildYears} years to build." };
        col.AddChild(Ui.Label(house, 13, UiTheme.InkSoft, true));
        if (fam.House == "none") col.AddChild(Ui.Button("Build a country house", () => g.Do(new BuildCountryHouseCommand(g.Tick, g.Me))));
        col.AddChild(Folio.Section(3, "Good works"));
        col.AddChild(Ui.Label("Gifts raise your standing immediately.", 13, UiTheme.InkSoft, true));
        col.AddChild(Ui.Row(
            Ui.Button("Give £100", () => g.Do(new PhilanthropyCommand(g.Tick, g.Me, 100 * Pound))),
            Ui.Button("Give £500", () => g.Do(new PhilanthropyCommand(g.Tick, g.Me, 500 * Pound)))));
        col.AddChild(Folio.Section(4, "Offices and honours"));
        col.AddChild(FactRow("Magistrate", fam.Magistrate ? "Yes" : "No", null));
        if (!fam.Magistrate)
            col.AddChild(Ui.Label($"Requires {Ui.Money(sd.MagistrateMinLandFarthings)} in land and standing in the top half of society. Dissenters qualify from {sd.DissenterOfficeYear}.", 13, UiTheme.InkSoft, true));
        col.AddChild(FactRow("Commons seats", fam.Seats.ToString(CultureInfo.InvariantCulture), null));
        if (fam.PatronageLastYear > 0) col.AddChild(FactRow("Patronage last year", Ui.Money(fam.PatronageLastYear), null));
        return col;
    }

    private static Control MemberFolio(GameSession g, DynastyData dd, FamilySnapshot fam, PersonSnapshot m, SuitorListSnapshot? suit, Action refresh)
    {
        var col = Ui.Column(14);
        int frontier = (int)(dd.File.KnowHow.FrontierThreshold * 1000);

        int n = 0;
        if (CanTeach(dd, m))
            col.AddChild(Education(g, dd, fam, m));
        if (m.Age >= dd.File.Demography.AdultAge && m.Male)
        {
            col.AddChild(SectionRule(++n, "Works"));
            col.AddChild(AppointFolio(g, fam, m, refresh));
            if (m.Role == "son" && m.Manages is null)
                col.AddChild(Ui.Italic($"A younger son with nothing to run leaves at {dd.File.Demography.DepartAge} for the Church, the Army or the law.", 13, UiTheme.InkSoft, true));
        }
        if (m.Role is "son" or "daughter" && m.SpouseId is null)
        {
            col.AddChild(SectionRule(++n, "Marriage"));
            int from = m.Male ? dd.File.Marriage.MenFromAge : dd.File.Marriage.WomenFromAge;
            if (m.Age < from)
                col.AddChild(Ui.Italic($"Too young to marry: {(m.Male ? "sons" : "daughters")} enter the January marriage market at {from}.", 13, UiTheme.InkSoft, true));
            else
            {
                if (m.Held || m.Eligible) col.AddChild(Ui.Label(m.Held ? "Excluded from January matches." : "Eligible for a January match unless kept at home.", 13, UiTheme.InkSoft, true));
                col.AddChild(Ui.Row(Ui.Button(m.Held ? "Let them marry" : "Keep at home", () => g.Do(new SetMarriageHoldCommand(g.Tick, g.Me, m.Id, !m.Held)))));
                if (suit is { Suitors.Count: > 0 }) col.AddChild(SuitorTable(g, dd, m, suit));
                else if (!m.Held) col.AddChild(Ui.Italic(m.Eligible ? "No suitable match on the market this year." : "Not on the market this year.", 13, UiTheme.InkSoft));
            }
        }
        var details = Ui.Column(8);
        details.AddChild(Ui.Label(Describe(g, dd, m), 14, UiTheme.InkSoft, true));
        // ── Top: portrait beside the facts; then character and know-how (the panel is narrow, so these stack) ──
        var top = new HBoxContainer();
        top.AddThemeConstantOverride("separation", 20);
        top.AddChild(CouncilPortrait(g, fam, dd, m, 96));
        var side = Ui.Column(0);
        side.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        var facts = new List<(string, string, string?)>
        {
            ("Age", m.Age.ToString(CultureInfo.InvariantCulture), null),
            ("Role", RoleWord(m.Role), null),
        };
        if (m.Schooled) facts.Add(("Education", "Schooled", "A schooled head of family adds to its standing every year."));
        facts.Add(("Marriage", MarriageStatus(dd, m), null));
        if (m.Manages is long mb) facts.Add(("Runs", WorksName(g, mb), null));
        foreach (var (k, v, tip) in facts) side.AddChild(FactRow(k, v, tip));
        top.AddChild(side);
        details.AddChild(top);

        var ch = Ui.Column(6);
        ch.AddChild(Caps("Character"));
        if (m.Traits is { Length: > 0 })
            foreach (var id in m.Traits)
            {
                var tdef = TraitOf(dd, id);
                var line = Ui.Column(0);
                line.AddChild(Ui.Label(tdef?.Name ?? id, 15, UiTheme.Ink));
                if (tdef != null) line.AddChild(Ui.Italic(tdef.Description, 13, UiTheme.InkSoft, true));
                ch.AddChild(line);
            }
        else ch.AddChild(Ui.Label("No traits yet.", 13, UiTheme.InkSoft));
        details.AddChild(ch);
        var kh = Ui.Column(6);
        kh.AddChild(Caps("Know-how"));
        kh.AddChild(PersonKnowHow(dd, m.KnowHowPermille, fam.KnowHowPermille, frontier));
        details.AddChild(kh);

        details.Visible = false;
        var more = Ui.Button("Character and know-how  ▸", () => details.Visible = !details.Visible);
        details.VisibilityChanged += () => more.Text = details.Visible ? "Character and know-how  ▾" : "Character and know-how  ▸";
        col.AddChild(more);
        col.AddChild(details);
        return col;
    }

    private static bool CanTeach(DynastyData dd, PersonSnapshot m) =>
        m.Age < dd.File.KnowHow.TeachToAge && m.Role is "son" or "daughter";

    private static Control Education(GameSession g, DynastyData dd, FamilySnapshot fam, PersonSnapshot child)
    {
        var kh = dd.File.KnowHow;
        var sd = dd.File.Status;
        var line = Ui.Row();
        line.AddThemeConstantOverride("separation", 16);
        var kin = fam.Members.Concat(fam.Kin ?? Array.Empty<PersonSnapshot>()).ToList();
        var nodes = new List<TreeNode>();
        void Add(PersonSnapshot p, int generation, long? partner = null) =>
            nodes.Add(new TreeNode(p.Id, p.Name.Split(' ')[0], p.DeathYear is int year ? $"d. {year}" : p.Age.ToString(CultureInfo.InvariantCulture),
                generation, Spec(g, fam, p), partner));
        if (kin.FirstOrDefault(p => p.Id == child.FatherId) is { } father) Add(father, 0);
        if (kin.FirstOrDefault(p => p.Id == child.MotherId) is { } mother) Add(mother, 0, nodes.FirstOrDefault()?.Id);
        Add(child, 1);
        var tree = new FamilyTree { PortraitWidth = 52, Nodes = nodes, MouseFilter = Control.MouseFilterEnum.Ignore };
        line.AddChild(tree);
        line.AddChild(new VSeparator());

        var choices = Ui.Column(6);
        choices.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        line.AddChild(choices);
        choices.AddChild(Ui.Label("Education", 19, Palette.Ink));
        var heading = Ui.Row(Ui.Caps("Apprenticeships"),
            Tip(Ui.Italic($"{kh.ApprenticeTeachMultiplier:0.##}× teaching rate", 13, Palette.Prussian, true),
                $"From age {kh.TeachFromAge}, the family's best knowledge sets the pace in the chosen trade."));
        choices.AddChild(heading);
        Button Choice(string label, string kind, string? industry, string tip)
        {
            bool chosen = child.Education == kind && (kind != "works" || child.ApprenticeIndustry == industry);
            var button = Ui.Button(label,
                () => g.Do(new SetEducationCommand(g.Tick, g.Me, child.Id, kind, industry)), tip);
            button.FocusMode = Control.FocusModeEnum.All;
            button.ToggleMode = true;
            button.SetPressedNoSignal(chosen);
            if (chosen)
            {
                button.AddThemeStyleboxOverride("pressed", UiTheme.Box(Palette.Prussian, Palette.Gilt, 1, 3, 12, 4));
                button.AddThemeColorOverride("font_pressed_color", Palette.PaperLight);
            }
            return button;
        }
        int trades = 0;
        for (int i = 0; i < dd.Industries.Count; i++)
        {
            if (fam.KnowHowPermille[i] <= 0) continue;
            var industry = dd.Industries[i];
            trades++;
            var row = Ui.Row();
            if (industry.BuildingTypes.FirstOrDefault() is string type && CityView.Icon(type) is { } image)
                row.AddChild(new TextureRect { Texture = image, CustomMinimumSize = new Vector2(46, 38),
                    ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered });
            var label = Ui.Column(0);
            label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            label.AddChild(Ui.Label(industry.Name, 15, Palette.Ink, true));
            label.AddChild(Tip(Ui.Label($"Family skill · {fam.KnowHowPermille[i] / 10}%", 13, Palette.Prussian, true),
                $"{child.Name} knows {child.KnowHowPermille[i] / 10}%. Full output requires {kh.FrontierThreshold * 100:0}% knowledge."));
            row.AddChild(label);
            row.AddChild(Choice("Apprentice",
                "works", industry.Id, $"Learn {industry.Name.ToLowerInvariant()} from the family’s best."));
            choices.AddChild(Ui.Rule());
            choices.AddChild(row);
        }
        if (trades == 0) choices.AddChild(Ui.Italic("The family has no trade to teach yet.", 14, Palette.InkSoft, true));
        choices.AddChild(Ui.Rule());
        var other = new HFlowContainer();
        other.AddChild(Choice("At home", "none", null, "Learn from parents at the usual rate."));
        if (child.Age <= sd.SchoolToAge)
            other.AddChild(Choice($"School · {Ui.Money(sd.SchoolingCostPerYearFarthings)} a year", "school", null,
                $"Fees apply from ages {sd.SchoolFromAge} to {sd.SchoolToAge}. A schooled head improves family standing."));
        choices.AddChild(other);
        string note = child.Age < kh.TeachFromAge ? $"Trade teaching begins at {kh.TeachFromAge}." :
            child.Education == "works" ? "Learns the chosen trade from the family’s best." :
            child.Education == "school" ? "School pauses trade teaching. A schooled head improves standing." :
            "Learns from parents at the usual rate.";
        var teaching = Ui.Italic(note, 14, Palette.InkSoft, true);
        teaching.CustomMinimumSize = new Vector2(0, 48);
        choices.AddChild(teaching);
        return line;
    }

    private static Control Caps(string text)
    {
        var c = Ui.Column(2);
        c.AddChild(Ui.Label(text.ToUpperInvariant(), 13, UiTheme.InkSoft));
        c.AddChild(Ui.Rule());
        return c;
    }

    private static Control SectionRule(int n, string title)
    {
        var c = Ui.Column(2);
        c.AddChild(Folio.Section(n, title));
        c.AddChild(Ui.Rule());
        return c;
    }

    /// <summary>One "key ........ value" line with a hairline, as in the works folio's "This pit" list.</summary>
    private static Control FactRow(string key, string value, string? tip)
    {
        var c = Ui.Column(2);
        var row = new HBoxContainer();
        var k = Ui.Label(key.ToUpperInvariant(), 13, UiTheme.InkSoft);
        k.CustomMinimumSize = new Vector2(118, 0);
        row.AddChild(k);
        var v = Ui.Label(value, 15, UiTheme.Ink, true);
        v.HorizontalAlignment = HorizontalAlignment.Right;
        if (tip != null) { v.TooltipText = tip; v.MouseFilter = Control.MouseFilterEnum.Pass; }
        row.AddChild(v);
        c.AddChild(row);
        c.AddChild(Ui.Rule());
        return c;
    }

    /// <summary>
    /// A person's know-how: only the trades they or the family know, each with its value against the frontier
    /// (the level at which a works runs at full output).
    /// </summary>
    private static Control PersonKnowHow(DynastyData dd, long[] mine, long[] family, int frontier)
    {
        var col = Ui.Column(4);
        var grid = new GridContainer { Columns = 3 };
        grid.AddThemeConstantOverride("h_separation", 12);
        grid.AddThemeConstantOverride("v_separation", 4);
        int shown = 0;
        for (int i = 0; i < dd.IndustryCount; i++)
        {
            if (mine[i] <= 0 && family[i] <= 0) continue;
            shown++;
            grid.AddChild(Ui.Label(dd.Industries[i].Name, 14, mine[i] >= frontier ? UiTheme.Ink : UiTheme.InkSoft, true));
            var bar = new ProgressBar { MinValue = 0, MaxValue = frontier, Value = Math.Min(mine[i], frontier), ShowPercentage = false, CustomMinimumSize = new Vector2(120, 10) };
            bar.AddThemeStyleboxOverride("fill", new StyleBoxFlat { BgColor = mine[i] >= frontier ? Palette.Verdigris : Palette.Gamboge });
            bar.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            bar.TooltipText = $"This member {mine[i] / 10}% · Family best {family[i] / 10}% · Full output from {frontier / 10}%";
            grid.AddChild(bar);
            grid.AddChild(Ui.Label($"{mine[i] / 10}%" + (mine[i] >= frontier ? " · full" : ""), 14, mine[i] >= frontier ? UiTheme.Good : UiTheme.Ink));
        }
        if (shown == 0) col.AddChild(Ui.Italic("Knows no trade yet, and the family has none to teach.", 13, UiTheme.InkSoft, true));
        else
        {
            col.AddChild(grid);
            col.AddChild(Ui.Label($"Full output from {frontier / 10}% know-how.", 12, UiTheme.InkSoft, true));
        }
        return col;
    }

    private static string MarriageStatus(DynastyData dd, PersonSnapshot m)
    {
        if (m.SpouseId != null) return "Married to " + m.SpouseName;
        if (m.Role is not ("son" or "daughter")) return m.Role == "widow" ? "Widowed" : "—";
        int from = m.Male ? dd.File.Marriage.MenFromAge : dd.File.Marriage.WomenFromAge;
        if (m.Age < from) return $"Too young (from {from})";
        return m.Held ? "Kept at home" : "On the market";
    }

    private static string RoleWord(string role) => role switch
    {
        "head" => "Head of the family", "wife" => "Wife of the head", "daughter-in-law" => "Daughter-in-law", "son-in-law" => "Son-in-law",
        _ => Cap(role),
    };

    private static string Cap(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];

    /// <summary>
    /// The family tree as a drill-in window (style guide §0: heavy views are their own screens). Rows by generation, partners
    /// beside. Clicking a living member or son-in-law opens their card in the Family tab.
    /// </summary>
    private static void OpenTree(Control anchor, GameSession g, FamilySnapshot fam, DynastyData dd, Action refresh)
    {
        var all = fam.Members.Concat(fam.SonsInLaw).Concat(fam.Kin ?? Array.Empty<PersonSnapshot>()).GroupBy(p => p.Id).Select(x => x.First()).ToList();
        var byId = all.ToDictionary(p => p.Id);
        var head = fam.Members.FirstOrDefault(m => m.Role == "head");
        var nodes = new List<TreeNode>();
        var placed = new HashSet<long>();
        string Line(PersonSnapshot p) => p.DeathYear is int d ? $"d. {d}, aged {p.Age}"
            : $"{p.Age}, {RoleWord(p.Role).ToLowerInvariant()}" + (p.Manages is long b ? $", runs {WorksName(g, b)}" : "");
        void Add(PersonSnapshot p, int gen, long? partnerOf = null)
        {
            if (!placed.Add(p.Id)) return;
            nodes.Add(new TreeNode(p.Id, p.Name, Line(p), gen, Spec(g, fam, p), partnerOf, head != null && p.Id == head.Id));
        }
        // The spouse of p, if known: a living member, a son-in-law, or one of the kin.
        PersonSnapshot? SpouseOf(PersonSnapshot p) =>
            p.SpouseId is long sid && byId.TryGetValue(sid, out var sp) ? sp
            : all.FirstOrDefault(x => x.SpouseId == p.Id);
        void Couple(PersonSnapshot p, int gen)
        {
            Add(p, gen);
            if (SpouseOf(p) is { } sp) Add(sp, gen, p.Id);
        }
        bool ChildOf(PersonSnapshot c, PersonSnapshot p) => c.FatherId == p.Id || c.MotherId == p.Id;

        if (head != null)
        {
            // Parents of the head.
            var father = head.FatherId is long f && byId.TryGetValue(f, out var fp) ? fp : null;
            var mother = head.MotherId is long mo && byId.TryGetValue(mo, out var mp) ? mp : null;
            if (father != null) { Add(father, -1); if (mother != null) Add(mother, -1, father.Id); }
            else if (mother != null) Add(mother, -1);
            Couple(head, 0);
            var couple = new[] { head, SpouseOf(head) }.Where(x => x != null).Select(x => x!).ToList();
            var children = all.Where(c => couple.Any(p => ChildOf(c, p))).OrderByDescending(c => c.Age).ToList();
            foreach (var c in children) Couple(c, 1);
            foreach (var c in children)
                foreach (var gc in all.Where(x => ChildOf(x, c) || (SpouseOf(c) is { } sc && ChildOf(x, sc))).OrderByDescending(x => x.Age))
                    Add(gc, 2);
        }
        // Anyone living left over (a cousin who inherited, a widowed aunt): beside the head's generation.
        foreach (var m in fam.Members.Where(m => !placed.Contains(m.Id))) Add(m, 0);

        var tree = new FamilyTree { Nodes = nodes };
        var win = new Window { Title = $"The {fam.Surname} family", Size = new Vector2I(1240, 760), Exclusive = true, Transient = true, WrapControls = false };
        var scroll = new ScrollContainer();
        scroll.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        var pad = new MarginContainer();
        foreach (var side in new[] { "left", "right", "top", "bottom" }) pad.AddThemeConstantOverride("margin_" + side, 24);
        pad.AddChild(tree);
        scroll.AddChild(pad);
        var bg = new PanelContainer();
        bg.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = Palette.PaperLight });
        bg.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        bg.AddChild(scroll);
        win.AddChild(bg);
        tree.PersonClicked += id =>
        {
            if (fam.Members.Any(m => m.Id == id)) Folio.Open("members", id.ToString(CultureInfo.InvariantCulture));
            else if (fam.SonsInLaw.Any(m => m.Id == id)) Folio.Open("sil", id.ToString(CultureInfo.InvariantCulture));
            else return;
            win.QueueFree();
            refresh();
        };
        win.CloseRequested += win.QueueFree;
        anchor.GetTree().Root.AddChild(win);
        win.PopupCentered();
    }

    // Mirror FamilyTopSlots eligibility. A son-in-law heading his own house cannot also run ours.
    private static Portrait CouncilPortrait(GameSession g, FamilySnapshot fam, DynastyData dd, PersonSnapshot person, int width)
    {
        var portrait = new Portrait(Spec(g, fam, person), width) { TooltipText = person.Name, SizeFlagsVertical = Control.SizeFlags.ShrinkBegin };
        if (!dd.Tiers || g.Experience == null || person.Age < dd.File.Demography.AdultAge ||
            (!person.Male && person.Id != fam.HeadId) ||
            (person.Role == "son-in-law" && g.Snap.Families!.Any(f => f.HeadId == person.Id))) return portrait;
        long threshold = Experience.Threshold(dd, 3).MulRound(1000);
        var trades = dd.Industries.Where((industry, i) => industry.BuildingTypes.Count > 0 && person.KnowHowPermille[i] >= threshold)
            .Select(industry => industry.Name).ToList();
        if (trades.Count == 0) return portrait;
        portrait.TooltipText = $"{person.Name} can manage great works in {string.Join(", ", trades)}.";
        var centre = new Vector2(width - 7, 9);
        var star = Enumerable.Range(0, 10).Select(i => centre + Vector2.Up.Rotated(i * Mathf.Tau / 10) * (i % 2 == 0 ? 9 : 4)).ToArray();
        portrait.Draw += () =>
        {
            portrait.DrawCircle(centre, 11, Palette.Ink);
            portrait.DrawColoredPolygon(star, new Color("f4cb85"));
        };
        return portrait;
    }

    private static PortraitSpec Spec(GameSession g, FamilySnapshot fam, PersonSnapshot m) =>
        new(m.Id, m.Male, m.Age, g.Snap.Year, fam.Class, m.Traits, m.DeathYear != null);

    /// <summary>First trait, and how many more (the full list is on hover and in the card).</summary>
    private static string ShortTraits(DynastyData dd, string[]? ids) =>
        ids is null || ids.Length == 0 ? "—" : (TraitOf(dd, ids[0])?.Name ?? ids[0]) + (ids.Length > 1 ? $" +{ids.Length - 1}" : "");


    private static Control SuitorTable(GameSession g, DynastyData dd, PersonSnapshot m, SuitorListSnapshot suit)
    {
        var col = Ui.Column(8);
        foreach (var s in suit.Suitors)
        {
            var ss = s;
            var card = Ui.Column(2);
            var who = Ui.Label($"{s.Name}, {s.Age}. {ClassName(s.Class)}, {s.Denomination}. Their family knows {BestTrade(dd, s.FamilyKnowHowPermille)}." +
                               (s.Traits is { Length: > 0 } ? $" Character: {TraitNames(dd, s.Traits)}." : ""), 14, UiTheme.Ink, true);
            if (s.Traits is { Length: > 0 }) { who.TooltipText = TraitTip(dd, s.Traits); who.MouseFilter = Control.MouseFilterEnum.Pass; }
            card.AddChild(who);
            var line = new HFlowContainer();
            line.AddThemeConstantOverride("h_separation", 14);
            var total = Ui.Label("Match " + Signed(s.TotalPermille), 14, s.TotalPermille > 0 ? UiTheme.Good : UiTheme.Bad);
            total.TooltipText = $"Surplus of the match (above zero, the other family agrees at the market portion):\n" +
                                $"  status {Signed(s.StatusPermille)}   money for status {Signed(s.MoneyPermille)}   know-how {Signed(s.KnowHowPermille)}\n" +
                                $"  church {Signed(s.ReligionPermille)}   ages {Signed(s.AgePermille)}   rank gap {Signed(s.PrestigePermille)}\n" +
                                $"  affection {Signed(s.AffectionPermille)}   cost {Signed(s.CostPermille)}";
            total.MouseFilter = Control.MouseFilterEnum.Pass;
            line.AddChild(total);
            line.AddChild(Ui.Label($"Portion {Ui.Money(s.PortionFarthings)} ({(m.Male ? "they pay" : "you pay")})", 14, UiTheme.InkSoft));
            long generous = m.Male ? Math.Max(0, s.PortionFarthings / 2) : s.PortionFarthings + Math.Max(s.PortionFarthings, 240_000) / 2;
            line.AddChild(Ui.Button("Propose", () => g.Do(new ProposeMatchCommand(g.Tick, g.Me, m.Id, ss.Id, ss.PortionFarthings)),
                "Settled at the January market, at the market portion."));
            line.AddChild(Ui.Button(m.Male ? $"Ask only {Ui.Money(generous)}" : $"Offer {Ui.Money(generous)}",
                () => g.Do(new ProposeMatchCommand(g.Tick, g.Me, m.Id, ss.Id, generous)),
                m.Male ? "Ask a smaller portion: makes the match more attractive to them." : "A larger portion carries a match whose surplus is a little below zero."));
            card.AddChild(line);
            col.AddChild(card);
        }
        return col;
    }

    private static Control AppointFolio(GameSession g, FamilySnapshot fam, PersonSnapshot p, Action refresh)
    {
        var col = Ui.Column(4);
        var works = g.Snap.Buildings.Where(b => b.Firm == g.Me).ToList();
        if (p.Manages is long b)
        {
            col.AddChild(Ui.Label("Runs " + WorksName(g, b) + ".", 13, null, true));
            col.AddChild(Ui.Row(Ui.Button("Relieve him", () => g.Do(new DismissManagerCommand(g.Tick, g.Me, b)),
                    p.Role == "son-in-law" ? "A public quarrel: the family loses a little standing and his loyalty never fully recovers." : null)));
            return col;
        }
        if (works.Count == 0) { col.AddChild(Ui.Label("The firm has no works for him to run yet.", 13, UiTheme.InkSoft)); return col; }
        col.AddChild(Ui.Label("Put him in charge of a works (no hired manager there, and it no longer uses up the head's span):", 13, UiTheme.InkSoft, true));
        var flow = new HFlowContainer();
        flow.AddThemeConstantOverride("h_separation", 6);
        foreach (var w in works.Where(w => !fam.Members.Any(x => x.Manages == w.Id) && !fam.SonsInLaw.Any(x => x.Manages == w.Id)))
        {
            var ww = w;
            flow.AddChild(Ui.Button(WorksName(g, w.Id) + (w.Managed ? " (hired manager)" : ""), () => g.Do(new AppointManagerCommand(g.Tick, g.Me, ww.Id, p.Id))));
        }
        col.AddChild(flow);
        return col;
    }

    // ───────────────────────── Pieces ─────────────────────────

    private static Control KnowHowGrid(DynastyData dd, long[] permille, int frontier)
    {
        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", 12);
        grid.AddThemeConstantOverride("v_separation", 2);
        for (int i = 0; i < dd.IndustryCount; i++)
        {
            grid.AddChild(Ui.Label(dd.Industries[i].Name, 13, permille[i] >= frontier ? UiTheme.Ink : UiTheme.InkSoft, true));
            var bar = new ProgressBar { MinValue = 0, MaxValue = 1000, Value = permille[i], ShowPercentage = false, CustomMinimumSize = new Vector2(220, 12) };
            bar.TooltipText = $"{permille[i] / 10}% (full output from {frontier / 10}%)";
            var fill = new StyleBoxFlat { BgColor = permille[i] >= frontier ? Palette.Verdigris : Palette.Gamboge };
            bar.AddThemeStyleboxOverride("fill", fill);
            bar.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            grid.AddChild(bar);
        }
        return grid;
    }

    private static readonly Dictionary<string, Texture2D> Tex = new();

    private static Texture2D? Load(string path)
    {
        if (Tex.TryGetValue(path, out var t) && GodotObject.IsInstanceValid(t)) return t;
        if (!ResourceLoader.Exists(path) || GD.Load<Texture2D>(path) is not { } loaded) return null;
        return Tex[path] = loaded;
    }

    /// <summary>The family's arms (from the crest kit's composed examples) beside the head's engraved portrait.</summary>
    private static Control Crest(GameSession g, FamilySnapshot fam)
    {
        var row = Ui.Row();
        string crest = fam.Class switch
        {
            "Gentry" or "Peer" => "crest_ex8_stag_bend", "Merchant" => "crest_ex4_ship_chief", "Manufacturer" => "crest_ex1_cog_pale", _ => "crest_ex2_beehive",
        };
        if (Load($"res://assets/dynasty/crest/examples/{crest}.svg") is { } c)
            row.AddChild(new TextureRect { Texture = c, CustomMinimumSize = new Vector2(96, 96), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered });
        var headP = fam.Members.FirstOrDefault(m => m.Role == "head");
        if (headP != null)
            row.AddChild(new Portrait(Spec(g, fam, headP), 80) { TooltipText = headP.Name + ", head of the family" });
        return row;
    }

    private static TraitDef? TraitOf(DynastyData dd, string id) => dd.File.Traits.List.FirstOrDefault(t => t.Id == id);

    private static string TraitNames(DynastyData dd, string[]? ids) =>
        ids is null || ids.Length == 0 ? "—" : string.Join(", ", ids.Select(i => TraitOf(dd, i)?.Name ?? i));

    private static string TraitTip(DynastyData dd, string[]? ids) =>
        ids is null || ids.Length == 0 ? "" : string.Join("\n", ids.Select(i => TraitOf(dd, i) is { } t ? $"{t.Name}: {t.Description}" : i));

    private static string Describe(GameSession g, DynastyData dd, PersonSnapshot m)
    {
        string role = m.Role switch
        {
            "head" => "Head of the family", "wife" => "Wife of the head", "widow" => "Widow", "daughter-in-law" => "Daughter-in-law",
            "son" => "Son", "daughter" => "Daughter", _ => "Of the family",
        };
        if (m.SpouseName != null && m.Role != "wife" && m.Role != "head") role += $", married to {m.SpouseName}";
        else if (m.Role == "head" && m.SpouseName != null) role += $", married to {m.SpouseName}";
        if (m.Role is "daughter-in-law" or "wife" or "widow" && m.BirthFamily != g.Snap.Families!.First(f => f.Firm == g.Me).Surname) role += $" (born {m.BirthFamily})";
        if (m.Schooled) role += ". Schooled as a gentleman";
        if (m.Education != "none") role += ". " + char.ToUpperInvariant(EducationText(dd, m)[0]) + EducationText(dd, m)[1..];
        if (m.Held) role += ". Kept from the marriage market";
        return role + ".";
    }

    private static string EducationText(DynastyData dd, PersonSnapshot m) => m.Education switch
    {
        "school" => "at school",
        "works" => "apprenticed" + (m.ApprenticeIndustry is { } i ? " in " + dd.Industries.First(x => x.Id == i).Name.ToLowerInvariant() : " in the family works"),
        _ => "taught at home",
    };

    private static string BestTrade(DynastyData dd, long[] k)
    {
        int best = -1;
        for (int i = 0; i < k.Length; i++) if (k[i] > 0 && (best < 0 || k[i] > k[best])) best = i;
        return best < 0 ? "none" : $"{dd.Industries[best].Name} {k[best] / 10}%";
    }

    private static string WorksName(GameSession g, long id)
    {
        var b = g.Snap.Buildings.FirstOrDefault(x => x.Id == id);
        return b is null ? "works" : $"{g.Data.BuildingTypes[g.Data.BuildingTypeIndex(b.Type)].Name}, {g.City(b.City).Name}";
    }

    private static string RankText(FamilySnapshot f) => f.Rank switch
    {
        "Peer" => "A peer of the realm.", "Baronet" => "A baronetcy.", "MemberOfParliament" => $"{f.Seats} seat{(f.Seats == 1 ? "" : "s")} in the Commons.",
        "Magistrate" => "The head sits on the bench as a magistrate.", _ => "No office or honour yet.",
    };

    private static string ClassName(string c) => c switch
    {
        "Peer" => "Peerage", "Gentry" => "Landed gentry", "Professions" => "Professional family", "Merchant" => "Merchant family",
        "Manufacturer" => "Manufacturing family", _ => c,
    };

    private static string Ordinal(int n) => n + (n % 100 is 11 or 12 or 13 ? "th" : (n % 10) switch { 1 => "st", 2 => "nd", 3 => "rd", _ => "th" });

    private static string Signed(long permille) => (permille >= 0 ? "+" : "−") + (Math.Abs(permille) / 1000.0).ToString("0.00", CultureInfo.InvariantCulture);

    private static Control Tip(Control c, string tip)
    {
        c.TooltipText = tip;
        c.MouseFilter = Control.MouseFilterEnum.Pass;
        return c;
    }

    private static string Trend(long milli) => milli == 0 ? "" : (milli > 0 ? "▲" : "▼") + (Math.Abs(milli) / 1000.0).ToString("0.00", CultureInfo.InvariantCulture) + "/yr";

    private static readonly Dictionary<string, string> DriverNames = new()
    {
        ["land"] = "Land (full weight after a generation)", ["house"] = "Country house", ["schooling"] = "A schooled head",
        ["office"] = "Bench and seats", ["titles"] = "Honours", ["fortune"] = "Fortune in town (capped)",
        ["decay"] = "Fading memory (each year)", ["trade"] = "The smell of the shop",
    };

    private static string StatusTip(FamilySnapshot fam)
    {
        var lines = new List<string> { "The family's status stock. This year it changes by:" };
        foreach (var d in fam.StatusDrivers ?? Array.Empty<StatusDriverSnapshot>())
            lines.Add($"  {(d.MilliPerYear >= 0 ? "+" : "−")}{Math.Abs(d.MilliPerYear) / 1000.0:0.00}  {DriverNames.GetValueOrDefault(d.Source, d.Source)}");
        lines.Add($"  = {(fam.StatusTrendMilli >= 0 ? "+" : "−")}{Math.Abs(fam.StatusTrendMilli) / 1000.0:0.00} a year");
        if (fam.StatusTrendMilli < 0)
            lines.Add("Standing fades unless it is fed: buy land and hold it, build a house, school the heir, take office, give to good works.");
        return string.Join("\n", lines);
    }
}
