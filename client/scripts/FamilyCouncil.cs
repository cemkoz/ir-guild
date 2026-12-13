using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using IRGuild.Sim.Commands;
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
            body.AddChild(Ui.Label("Family, marriage and status are not in this game's data.", 14, UiTheme.InkSoft, true));
            return;
        }
        int live = fams.Count(f => !f.Extinct);
        int place = fams.Count(f => !f.Extinct && f.SigmaPermille > fam.SigmaPermille) + 1;

        // ── Header: crest, name, standing ──
        var head = Ui.Row();
        head.AddThemeConstantOverride("separation", 16);
        head.AddChild(Crest(g, fam));
        var hc = Ui.Column(2);
        hc.AddChild(Ui.Label($"The {fam.Surname} family", 22, UiTheme.Ink));
        hc.AddChild(Ui.Label($"{ClassName(fam.Class)}, {fam.Denomination}. {RankText(fam)}", 14, UiTheme.InkSoft, true));
        hc.AddChild(Tip(Ui.Label($"Standing: {Ordinal(place)} of {live} families", 16, UiTheme.Gold),
            "Status is positional: what counts is your rank among families, so the price of rank rises as everyone gets richer. " +
            "Rank improves marriages, credit, patronage and your weight in Parliament."));
        head.AddChild(hc);
        body.AddChild(head);

        var figs = new List<Folio.Figure>
        {
            new("Status", (fam.StatusMilli / 1000.0).ToString("0.0", CultureInfo.InvariantCulture) + " " + Trend(fam.StatusTrendMilli),
                fam.StatusTrendMilli < 0 ? UiTheme.Bad : fam.StatusTrendMilli > 0 ? UiTheme.Good : null, StatusTip(fam)),
            new("Household", Ui.Money(fam.DrawingsPerYear) + " a year", null,
                "What the family spends on living: a base, plus a share of its fortune, more the higher its standing, scaled by the head's " +
                "and wife's tastes (Frugal, Spendthrift, Collector...). Drawn monthly from the firm's cash above a working reserve; it shows on " +
                "the Family line of the accounts." +
                (fam.GamblingLastYear > 0 ? $"\nLast year the head won {Ui.Money(fam.GamblingLastYear)} at the tables." :
                 fam.GamblingLastYear < 0 ? $"\nLast year the head lost {Ui.Money(-fam.GamblingLastYear)} at the tables." : "")),
            new("Credit", $"×{fam.CreditMultiplierPermille / 1000.0:0.00}", fam.CreditMultiplierPermille >= 1000 ? UiTheme.Good : UiTheme.Bad,
                "Bankers lend on character: the overdraft a bank will grant you is multiplied by this, from ×0.80 at the bottom of society to ×1.20 at the top."),
            new("In trade", $"{fam.VisibleTradePermille / 10}%", fam.VisibleTradePermille > 500 ? UiTheme.Bad : null,
                "The smell of the shop: how visibly the family runs its own works. Standing decays faster in trade, more so for gentry."),
            new("Frontier", $"{fam.FrontierIndustries} industr{(fam.FrontierIndustries == 1 ? "y" : "ies")}", null,
                "Industries in which someone in the family (or a son-in-law, at a discount) knows the trade well enough to run works at full output."),
        };
        Folio.AddRow(body, "family", "estate", null, "Land, house and good works",
            fam.LandFarthings > 0
                ? $"{Ui.Money(fam.LandFarthings)} of land, {fam.LandMaturePermille / 10}% of it held long enough to count in full. Rent last year {Ui.Money(fam.LandRentLastYear)}."
                : "No land. New land counts for little until the family has held it for a generation.",
            figs, Folio.Verdict.Neutral, null, () => EstateFolio(g, fam, dd), refresh);

        // ── Know-how ──
        body.AddChild(Ui.Rule());
        body.AddChild(Ui.Heading("What the family knows"));
        body.AddChild(Ui.Label("Know-how is learned by running works, taught to children, and lost when the person who held it dies. " +
                               "A son-in-law's knowledge counts at a discount. Works run without know-how lose up to 15% of their output.", 13, UiTheme.InkSoft, true));
        body.AddChild(KnowHowGrid(dd, fam.KnowHowPermille, (int)(dd.File.KnowHow.FrontierThreshold * 1000)));

        // ── Members ──
        body.AddChild(Ui.Rule());
        body.AddChild(Ui.Heading("The family"));
        foreach (var m in fam.Members.OrderBy(m => m.Role == "head" ? 0 : m.Role == "wife" ? 1 : 2).ThenByDescending(m => m.Age))
        {
            var mm = m;
            var suit = fam.Suitors.FirstOrDefault(x => x.PersonId == m.Id);
            string desc = Describe(g, dd, m);
            var mf = new List<Folio.Figure>
            {
                new("Age", m.Age.ToString(CultureInfo.InvariantCulture)),
                new("Best trade", BestTrade(dd, m.KnowHowPermille)),
                new("Character", TraitNames(dd, m.Traits), null, TraitTip(dd, m.Traits)),
            };
            if (m.Manages is long b) mf.Add(new("Runs", WorksName(g, b)));
            var verdict = suit is { Suitors.Count: > 0 } && !m.Held ? Folio.Verdict.Marginal : Folio.Verdict.Neutral;
            Folio.AddRow(body, "members", m.Id.ToString(CultureInfo.InvariantCulture), null, m.Name, desc, mf, verdict,
                verdict == Folio.Verdict.Marginal ? "MARRIAGEABLE" : null, () => MemberFolio(g, dd, fam, mm, suit, refresh), refresh);
        }

        // ── Sons-in-law ──
        if (fam.SonsInLaw.Count > 0)
        {
            body.AddChild(Ui.Rule());
            body.AddChild(Ui.Heading("Sons-in-law"));
            body.AddChild(Ui.Label("A son-in-law can run a works in place of a hired manager. His children are your grandchildren and the settlement ties his " +
                                   "fortune to yours, so he shirks and diverts less than a stranger. He is not family, though: dismissing him is a public quarrel.", 13, UiTheme.InkSoft, true));
            foreach (var s in fam.SonsInLaw)
            {
                var ss = s;
                Folio.AddRow(body, "sil", s.Id.ToString(CultureInfo.InvariantCulture), null, s.Name, $"Married to your daughter {s.SpouseName}. Of the {s.BirthFamily} family.",
                    new List<Folio.Figure>
                    {
                        new("Loyalty", $"{s.LambdaPermille / 10}%", s.LambdaPermille >= 600 ? UiTheme.Good : null,
                            "How much of the family's interest he takes as his own (40–80%). Children and a happy match raise it; widowhood and quarrels lower it."),
                        new("Best trade", BestTrade(dd, s.KnowHowPermille)),
                        new("Runs", s.Manages is long sb ? WorksName(g, sb) : "nothing"),
                    }, Folio.Verdict.Neutral, null, () => AppointFolio(g, fam, ss, refresh), refresh);
            }
        }
    }

    // ───────────────────────── Folios ─────────────────────────

    private static Control EstateFolio(GameSession g, FamilySnapshot fam, DynastyData dd)
    {
        var col = Ui.Column(6);
        var sd = dd.File.Status;
        col.AddChild(Folio.Section(1, "Land"));
        col.AddChild(Ui.Label($"Land pays about {sd.LandRentAnnual * 100:0}% a year in rent and counts as collateral, but it reaches full weight in society only after {sd.LandMaturityYears} years.", 13, UiTheme.InkSoft, true));
        col.AddChild(Ui.Row(
            Ui.Button("Buy £500", () => g.Do(new BuyLandCommand(g.Tick, g.Me, 500 * Pound))),
            Ui.Button("Buy £2,000", () => g.Do(new BuyLandCommand(g.Tick, g.Me, 2000 * Pound))),
            Ui.Button("Sell £500", () => g.Do(new SellLandCommand(g.Tick, g.Me, 500 * Pound)), "Newest land goes first", fam.LandFarthings <= 0)));
        col.AddChild(Folio.Section(2, "Country house"));
        string house = fam.House switch { "built" => "The family has its country house.", "building" => "The house is being built.", _ => $"A country house costs {Ui.Money(sd.CountryHouseCostFarthings)} and takes {sd.CountryHouseBuildYears} years to build." };
        col.AddChild(Ui.Label(house, 13, UiTheme.InkSoft, true));
        if (fam.House == "none") col.AddChild(Ui.Button("Build a country house", () => g.Do(new BuildCountryHouseCommand(g.Tick, g.Me))));
        col.AddChild(Folio.Section(3, "Good works"));
        col.AddChild(Ui.Label("A hospital wing, a chapel, a school: standing now, at a modest rate.", 13, UiTheme.InkSoft, true));
        col.AddChild(Ui.Row(
            Ui.Button("Give £100", () => g.Do(new PhilanthropyCommand(g.Tick, g.Me, 100 * Pound))),
            Ui.Button("Give £500", () => g.Do(new PhilanthropyCommand(g.Tick, g.Me, 500 * Pound)))));
        col.AddChild(Folio.Section(4, "Offices and honours"));
        col.AddChild(Ui.Label($"Magistrate: {(fam.Magistrate ? "yes" : "no")} (needs land worth {Ui.Money(sd.MagistrateMinLandFarthings)} and a place in the upper half of society; " +
                              $"Dissenters only from {sd.DissenterOfficeYear}). Seats in the Commons: {fam.Seats}. Baronetcies and peerages are rare and go to the very top. " +
                              (fam.PatronageLastYear > 0 ? $"Patronage last year: {Ui.Money(fam.PatronageLastYear)}." : ""), 13, UiTheme.InkSoft, true));
        return col;
    }

    private static Control MemberFolio(GameSession g, DynastyData dd, FamilySnapshot fam, PersonSnapshot m, SuitorListSnapshot? suit, Action refresh)
    {
        var col = Ui.Column(6);
        if (m.Traits is { Length: > 0 })
        {
            col.AddChild(Ui.Label("CHARACTER", 12, UiTheme.InkSoft));
            col.AddChild(Ui.Label(TraitTip(dd, m.Traits) + (m.Role == "head" ? "" : "\nAs head of the family, their character would shape its spending and choices."), 13, UiTheme.InkSoft, true));
        }
        col.AddChild(Folio.Section(1, "Know-how"));
        col.AddChild(KnowHowGrid(dd, m.KnowHowPermille, (int)(dd.File.KnowHow.FrontierThreshold * 1000)));
        var sd = dd.File.Status;
        if (m.Age < dd.File.KnowHow.TeachToAge && m.Role is "son" or "daughter")
        {
            col.AddChild(Folio.Section(2, "Education"));
            col.AddChild(Ui.Label($"Now: {EducationText(dd, m)}. At home a child learns from its parents. Apprenticed in the works, faster and from the family's best. " +
                                  $"At school ({Ui.Money(sd.SchoolingCostPerYearFarthings)} a year) a son learns no trade, but a schooled head of family adds to its standing for life.", 13, UiTheme.InkSoft, true));
            var row = new HFlowContainer();
            row.AddThemeConstantOverride("h_separation", 6);
            row.AddChild(Ui.Button("At home", () => g.Do(new SetEducationCommand(g.Tick, g.Me, m.Id, "none"))));
            row.AddChild(Ui.Button("School", () => g.Do(new SetEducationCommand(g.Tick, g.Me, m.Id, "school"))));
            foreach (var ind in dd.Industries.Where((x, i) => fam.KnowHowPermille[i] > 0))
                row.AddChild(Ui.Button("Apprentice: " + ind.Name, () => g.Do(new SetEducationCommand(g.Tick, g.Me, m.Id, "works", ind.Id))));
            col.AddChild(row);
        }
        if (m.Age >= dd.File.Demography.AdultAge && m.Male)
        {
            col.AddChild(Folio.Section(3, "Works"));
            col.AddChild(AppointFolio(g, fam, m, refresh));
            if (m.Role == "son" && m.Manages is null)
                col.AddChild(Ui.Label($"A younger son with nothing to run leaves at {dd.File.Demography.DepartAge} to make his way in the Church, the Army or the law.", 13, UiTheme.InkSoft, true));
        }
        if (m.Role is "son" or "daughter")
        {
            col.AddChild(Folio.Section(4, "Marriage"));
            col.AddChild(Ui.Label(m.Held ? "Kept out of the marriage market." : "In the marriage market: the January market may match them, or propose a match below.", 13, UiTheme.InkSoft, true));
            col.AddChild(Ui.Row(Ui.Button(m.Held ? "Let them marry" : "Keep at home", () => g.Do(new SetMarriageHoldCommand(g.Tick, g.Me, m.Id, !m.Held)))));
            if (suit is { Suitors.Count: > 0 }) col.AddChild(SuitorTable(g, dd, m, suit));
            else if (m.SpouseId is null) col.AddChild(Ui.Label(m.Eligible ? "No suitable match on the market this year." : "Not of marriageable age.", 13, UiTheme.InkSoft));
        }
        return col;
    }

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
            col.AddChild(Ui.Label("Runs " + WorksName(g, b) + ".", 13));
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
            grid.AddChild(Ui.Label(dd.Industries[i].Name, 13, permille[i] >= frontier ? UiTheme.Ink : UiTheme.InkSoft));
            var bar = new ProgressBar { MinValue = 0, MaxValue = 1000, Value = permille[i], ShowPercentage = false, CustomMinimumSize = new Vector2(220, 12) };
            bar.TooltipText = $"{permille[i] / 10}% (full output from {frontier / 10}%)";
            var fill = new StyleBoxFlat { BgColor = permille[i] >= frontier ? Palette.Verdigris : Palette.Gamboge };
            bar.AddThemeStyleboxOverride("fill", fill);
            bar.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            grid.AddChild(bar);
        }
        return grid;
    }

    private static readonly Dictionary<string, Texture2D?> Tex = new();

    private static Texture2D? Load(string path)
    {
        if (Tex.TryGetValue(path, out var t)) return t;
        return Tex[path] = ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
    }

    /// <summary>The family's arms (from the crest kit's composed examples) beside the head's portrait silhouette in a period frame.</summary>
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
        int year = g.Snap.Year;
        string frame = year < 1830 ? "portrait_oval_copperplate_1770" : year < 1860 ? "portrait_oval_steel_1830" : year < 1900 ? "portrait_oval_litho_1860" : "portrait_oval_chromo_1900";
        string sil = $"silhouette_{(headP?.Male ?? true ? "man" : "woman")}_{(year < 1820 ? "1770" : "1850")}";
        var portrait = new Control { CustomMinimumSize = new Vector2(80, 100) };
        foreach (var path in new[] { $"res://assets/dynasty/frames/{sil}.svg", $"res://assets/dynasty/frames/{frame}.svg" })
            if (Load(path) is { } tex)
            {
                var tr = new TextureRect { Texture = tex, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered };
                tr.SetAnchorsPreset(Control.LayoutPreset.FullRect);
                portrait.AddChild(tr);
            }
        if (headP != null) portrait.TooltipText = headP.Name + ", head of the family";
        row.AddChild(portrait);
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
