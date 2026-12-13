using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace IRGuild.Client.Widgets;

/// <summary>
/// Headless harness: lays the widgets out like the v3.1 mocks with the mocks' placeholder numbers, so a
/// screenshot can be compared side by side with client/assets/ui/_mock_v3_*.png. Not part of the game.
/// godot --path client res://scripts/Widgets/WidgetPreview.tscn -- --page commodity|works|era|portraits|tree|estate|civic --shot /tmp/w.png
/// </summary>
public partial class WidgetPreview : Control
{
    private int _frames;
    private string _shot = "";

    public override void _Ready()
    {
        Theme = UiTheme.Build();
        var a = OS.GetCmdlineUserArgs();
        string page = "commodity";
        for (int i = 0; i + 1 < a.Length; i++)
        {
            if (a[i] == "--page") page = a[i + 1];
            if (a[i] == "--shot") _shot = a[i + 1];
        }
        AddChild(new ColorRect { Color = Palette.Umber, AnchorRight = 1, AnchorBottom = 1 });
        var sheet = new PanelContainer();
        var sb = new StyleBoxFlat { BgColor = Palette.Paper, BorderColor = Palette.Ink };
        sb.SetBorderWidthAll(2);
        sb.ContentMarginLeft = 32 * Kit.U; sb.ContentMarginRight = 32 * Kit.U; sb.ContentMarginTop = 18 * Kit.U; sb.ContentMarginBottom = 12 * Kit.U;
        sheet.AddThemeStyleboxOverride("panel", sb);
        sheet.Position = new Vector2(36, 76) * Kit.U;
        sheet.Size = new Vector2(1848, 990) * Kit.U;
        AddChild(sheet);
        sheet.AddChild(page == "works" ? Works() : page == "era" ? Eras() : page == "portraits" ? Portraits() : page == "tree" ? Tree() : page == "estate" ? Estate() : page == "civic" ? Civic() : Commodity());
    }

    public override void _Process(double delta)
    {
        if (++_frames == 6 && _shot != "")
        {
            GetViewport().GetTexture().GetImage().SavePng(_shot);
            GetTree().Quit();
        }
    }

    private static Control Tree()
    {
        int y = 1852;
        PortraitSpec P(long id, bool m, int age, string[]? tr = null, bool dead = false) => new(id, m, age, y, "Manufacturer", tr, dead);
        var t = new FamilyTree { PortraitWidth = 96 };
        t.Nodes = new[]
        {
            new TreeNode(10, "Josiah Halden", "d. 1849 · founder", -1, P(10, true, 74, new[] { "old_fashioned" }, true)),
            new TreeNode(11, "Martha Halden", "widow, 70", -1, P(11, false, 70), PartnerOf: 10),
            new TreeNode(1, "Samuel Halden", "head, 48 · Ancoats mill", 0, P(1, true, 48), Head: true),
            new TreeNode(2, "Ann Halden", "wife, 44 · née Corvell", 0, P(2, false, 44), PartnerOf: 1),
            new TreeNode(3, "Edward", "heir, 23 · manages the foundry", 1, P(3, true, 23, new[] { "dandy" })),
            new TreeNode(4, "Mary", "19 · married", 1, P(4, false, 19)),
            new TreeNode(5, "Thomas Marrick", "son-in-law, 31 · engineer", 1, P(5, true, 31), PartnerOf: 4),
            new TreeNode(6, "Harriet", "12 · at school", 1, P(6, false, 12)),
            new TreeNode(7, "William", "7", 1, P(7, true, 7)),
        };
        return t;
    }

    private partial class SeatDemo : Control
    {
        public override void _Draw()
        {
            EstateHouse.DrawSeat(this, new Vector2(70, 90), 1.2f, new Color("2F4F6F"), "built", true);
            EstateHouse.DrawSeat(this, new Vector2(210, 90), 1.0f, new Color("6F7F3F"), "building", false);
        }
    }

    private static Control Civic()
    {
        var grid = new GridContainer { Columns = 5 };
        string[] styles = { "Palladian", "Greek Revival", "Gothic Revival", "Italianate" }, orns = { "plain", "columned", "towered", "domed" }, mats = { "brick", "stone", "terracotta" };
        for (int i = 0; i < 4; i++)
        {
            foreach (var o in orns)
                grid.AddChild(new CivicElevation { Look = new CivicLook(styles[i], i == 2 ? "brick" : "stone", o), Frieze = "Ashworth Institute", CustomMinimumSize = new Vector2(340, 232) * Kit.U });
            grid.AddChild(i < 3 ? new CivicElevation { Look = new CivicLook("Italianate", mats[i], "plain"), CustomMinimumSize = new Vector2(340, 232) * Kit.U } : new SeatDemo { CustomMinimumSize = new Vector2(340, 232) * Kit.U });
        }
        return grid;
    }

    private static Control Estate()
    {
        IRGuild.Sim.Dynasty.PersonSnapshot P(long id, string name, bool m, int age, string role, long? manages = null, bool eligible = false, string edu = "none",
            string? appr = null, string[]? tr = null, long[]? kh = null, int? died = null, string? spouseFam = null, long jointure = 0) =>
            new(id, name, m, age, role, null, null, spouseFam, kh ?? new long[7], edu, appr, edu != "none", manages, 1000, false, eligible, jointure, "Ashworth", tr, DeathYear: died);
        var members = new[]
        {
            P(1, "Thomas Ashworth", true, 52, "head", manages: 11, tr: new[] { "Counting-house mind" }, kh: new long[] { 0, 60, 0, 0, 640, 300, 0 }),
            P(2, "Mary Ashworth", false, 47, "wife"),
            P(3, "Edward Ashworth", true, 24, "son", manages: 12, kh: new long[] { 0, 0, 0, 0, 640, 120, 0 }),
            P(4, "Charlotte Ashworth", false, 19, "daughter", eligible: true),
            P(5, "William Ashworth", true, 16, "son", edu: "grammar school", appr: "iron", tr: new[] { "Mechanical turn", "Chess player" }, kh: new long[] { 0, 180, 220, 0, 90, 40, 0 }),
            P(6, "Ned Ashworth", true, 8, "son"), P(7, "Sophy Ashworth", false, 6, "daughter"),
            P(8, "Ann Ashworth", false, 74, "widow", jointure: 120 * 960),
        };
        var sils = new[] { P(9, "James Ridley", true, 31, "son-in-law", manages: 13, kh: new long[] { 0, 520, 200, 0, 0, 0, 0 }) };
        var kin = new[] { P(20, "Josiah Ashworth", true, 71, "deceased", died: 1809), P(21, "Hannah Ashworth", false, 66, "deceased", died: 1806),
                          P(22, "Eliza Halden", false, 27, "daughter-out", spouseFam: "Halden") };
        var suitors = new[] { new IRGuild.Sim.Dynasty.SuitorListSnapshot(4, new IRGuild.Sim.Dynasty.SuitorSnapshot[3]) };
        var fam = new IRGuild.Sim.Dynasty.FamilySnapshot("ashworth", "Ashworth", "player", "Manufacturer", "Anglican", 0, 0, 0, "Gentleman", true, 0, 1,
            14_200 * 960, 620, "built", 410 * 960, 0, 1, new long[7], 0, 1000, 0, false, members, sils, suitors, DrawingsPerYear: 780 * 960, Kin: kin);
        string? Works(long id) => id switch { 11 => "spinning mill", 12 => "weaving shed at Manchester", 13 => "coal pit at Wigan", _ => null };
        var names = new[] { "Agriculture", "Mining", "Ironmaking", "Hardware", "Spinning and weaving", "Trade and carrying", "Banking" };
        var m = EstateHouse.FromFamily(fam, 1815, names, Works, "Hatherley Park", "Cheshire");
        var body = EstateHouse.Build(m, null, id => new[] { new EstateAction("Apprentice to iron · Wigan", () => { }, true), new EstateAction("Send to university · £90 a yr", () => { }) });
        body.CustomMinimumSize = new Vector2(1800, 960) * Kit.U;
        return body;
    }

    private static Control Portraits()
    {
        var grid = new GridContainer { Columns = 9 };
        grid.AddThemeConstantOverride("h_separation", Kit.Px(14));
        grid.AddThemeConstantOverride("v_separation", Kit.Px(4));
        var people = new (long id, bool male, int age, string cls, string[] tr, string who)[]
        {
            (1, true, 46, "Manufacturer", new string[0], "Father, 46"), (2, false, 41, "Manufacturer", new string[0], "Mother, 41"),
            (3, true, 21, "Manufacturer", new[] { "dandy" }, "Son, 21, dandy"), (4, false, 17, "Manufacturer", new string[0], "Daughter, 17"),
            (5, true, 8, "Manufacturer", new string[0], "Son, 8"), (6, false, 6, "Manufacturer", new string[0], "Daughter, 6"),
            (7, true, 72, "Manufacturer", new[] { "old_fashioned" }, "Grandfather, 72"), (8, true, 52, "Gentry", new[] { "robust" }, "Squire, 52"),
            (9, false, 64, "Gentry", new[] { "sickly" }, "Dowager, 64"),
        };
        foreach (var y in new[] { 1775, 1820, 1852, 1876, 1900 })
            foreach (var p in people)
            {
                var col = new VBoxContainer();
                col.AddChild(new Portrait(new PortraitSpec(p.id, p.male, p.age, y, p.cls, p.tr), 150 * Kit.U));
                col.AddChild(Kit.Label(p.id == 1 ? $"{y} · {p.who}" : p.who, Kit.Sans, 11, Palette.InkSoft));
                grid.AddChild(col);
            }
        return grid;
    }

    private static Control Eras()
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", Kit.Px(24));
        foreach (var (n, years) in new[] { (1, "1770–1814"), (2, "1815–1847"), (3, "1848–1879"), (4, "1880–1914") })
        {
            var k = EraKit.Get(n);
            var p = new EraPanel { Kit_ = k, CustomMinimumSize = new Vector2(420, 470) * Kit.U, SizeFlagsVertical = SizeFlags.ShrinkBegin };
            var col = new VBoxContainer();
            col.AddThemeConstantOverride("separation", Kit.Px(10));
            var m = new MarginContainer();
            foreach (var side in new[] { "left", "right", "top", "bottom" }) m.AddThemeConstantOverride("margin_" + side, Kit.Px(34));
            m.AddChild(col); p.AddChild(m);
            col.AddChild(Kit.Label($"ERA {new[] { "", "I", "II", "III", "IV" }[n]} · {years}", Kit.Caps, 15, Palette.InkSoft));
            string title = "Cotton yarn";
            col.AddChild(Kit.Label(k.TitleCaps ? title.ToUpperInvariant() : title, k.TitleFont, 40, Palette.Ink));
            col.AddChild(k.RuleControl());
            col.AddChild(Kit.Label(k.Name, Kit.Italic, 20, k.Accent));
            col.AddChild(Kit.Label("Price £4.21 a bundle, 3% above normal. Your mills supply half of what your weavers use.", Kit.Serif, 19, Palette.Ink, true));
            col.AddChild(new VerdictPill(Verdict.Profitable));
            col.AddChild(new UtilBar(0.72f));
            row.AddChild(p);
        }
        return row;
    }

    private static Control Commodity()
    {
        var col = new VBoxContainer();
        col.AddThemeConstantOverride("separation", Kit.Px(6));

        var head = new HBoxContainer();
        head.AddThemeConstantOverride("separation", Kit.Px(20));
        head.AddChild(Kit.Label("Cotton yarn", Kit.Display, 46, Palette.Ink));
        head.AddChild(new TextureRect { Texture = Kit.GoodIcon("cotton_yarn"), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, CustomMinimumSize = new Vector2(58, 58) * Kit.U });
        head.AddChild(Kit.Label("£4.21", Kit.Sans, 34, Palette.Ink));
        head.AddChild(new PostedStamp("Price-current posted", "1 March 1771"));
        col.AddChild(head);

        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", Kit.Px(36));
        var left = new VBoxContainer { CustomMinimumSize = new Vector2(1040 * Kit.U, 0) };
        left.AddChild(new FieldHead("Price, ten years", "monthly · band shows P10–P90"));
        var rng = new RandomNumberGenerator { Seed = 7 };
        int n = 121;
        var mid = new List<double?>();
        double v = 6.1;
        for (int i = 0; i < n; i++) { v += rng.Randfn(-0.015f, 0.09f); mid.Add(v); }
        var chart = new BandChart
        {
            XLabels = Enumerable.Range(0, n).Select(i => i % 12 == 0 ? (1761 + i / 12).ToString() : null).ToList(),
            BandLow = mid.Select(m => m!.Value - 0.35).ToList(),
            BandHigh = mid.Select(m => m!.Value + 0.3).ToList(),
            MinMock = new Vector2(1040, 252),
        };
        chart.Series.Add(new ChartSeries("Cotton yarn", mid, Palette.Prussian));
        chart.Events.Add(new ChartEvent(100, "Water-frame mills begin"));
        left.AddChild(chart);
        row.AddChild(left);

        var right = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        right.AddThemeConstantOverride("separation", Kit.Px(12));
        right.AddChild(new FieldHead("Secular trends", "moving the base"));
        right.AddChild(new TrendCard(Certainty.Confirmed, "Water-frame mills spread", "+18%/dec", "supply · in effect since 1769"));
        right.AddChild(new TrendCard(Certainty.Likely, "Mule spinning", "+25%/dec", "supply · likely c.1780–84 · source: Liverpool merchant house"));
        right.AddChild(new TrendCard(Certainty.Rumour, "Rotative steam drive", "+10%/dec?", "supply · rumour c.1785–90 · source: coffee-house talk"));
        right.AddChild(new LockedTrendCard("More trends unknown", "reveal with London newspaper subscription · +12 months lead · £40/yr"));
        row.AddChild(right);
        col.AddChild(row);

        col.AddChild(new FieldHead("Outlook", "solid = confirmed · dashed = likely · dotted = rumour"));
        var tl = new OutlookTimeline { FromYear = 1770.8, ToYear = 1779, Today = 1771.2, KnownUntil = 1776, BeyondNote = "a London newspaper would extend this by 12 months" };
        tl.Items.Add(new OutlookItem(1771.45, null, "Canal opens: carriage −12%", "Jun 1771 · confirmed", Certainty.Confirmed));
        tl.Items.Add(new OutlookItem(1771.75, 1772.2, "Poor harvest: demand −4%", "Oct 1771–Mar 1772 · confirmed", Certainty.Confirmed));
        tl.Items.Add(new OutlookItem(1773.0, 1773.5, "Credit squeeze: demand −6%", "early 1773 · likely · Liverpool merchant house", Certainty.Likely));
        tl.Items.Add(new OutlookItem(1774.3, null, "Cotton duty debated: demand −3%?", "c.1774 · rumour · coffee-house talk", Certainty.Rumour));
        col.AddChild(tl);

        col.AddChild(new FieldHead("Supply chain", "your capacity at each stage"));
        col.AddChild(new ChainStrip(new[]
        {
            new ChainStage("raw_cotton", "Raw cotton", "£0.29 / lb", "You buy on the market; no own supply"),
            new ChainStage("cotton_yarn", "Cotton yarn", "£0.42 / lb", "Your capacity 400 lb/wk · 1 Spinning mill", true),
            new ChainStage("cotton_cloth", "Cotton cloth", "£0.12 / yd", "Your capacity 320 yd/wk · 1 Weaving shed"),
        }));
        col.AddChild(new FieldHead("Intelligence sources", "what you pay to know earlier"));
        var intel = new HBoxContainer();
        intel.AddThemeConstantOverride("separation", Kit.Px(20));
        intel.AddChild(new IntelSourceCard("bank", "Liverpool merchant house", true, "Lead +6 months", "£12/yr", "demand shocks"));
        intel.AddChild(new IntelSourceCard("newspaper", "London newspaper", false, "Lead +12 months", "£40/yr", "trends early", () => { }));
        intel.AddChild(new IntelSourceCard("politics", "Your MP", false, "Lead +18 months", "£120/yr", "tariffs", () => { }));
        col.AddChild(intel);
        return col;
    }

    private static Control Works()
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", Kit.Px(36));
        var left = new VBoxContainer { CustomMinimumSize = new Vector2(1000 * Kit.U, 0) };
        left.AddThemeConstantOverride("separation", Kit.Px(18));
        left.AddChild(new FieldHead("Works", "profit · utilisation · verdict"));
        foreach (var (name, util, verdict) in new[] { ("Spinning mill", 0.92f, Verdict.Profitable), ("Coal pit", 0.64f, Verdict.Marginal), ("Warehouse", 0.41f, Verdict.LossMaking) })
        {
            var r = new HBoxContainer();
            r.AddThemeConstantOverride("separation", Kit.Px(40));
            r.AddChild(Kit.Label(name, Kit.Bold, 20, Palette.Ink));
            r.AddChild(new UtilBar(util));
            r.AddChild(new VerdictPill(verdict));
            left.AddChild(r);
        }
        left.AddChild(new FieldHead("Build list", "profit range"));
        var b = new HBoxContainer();
        b.AddThemeConstantOverride("separation", Kit.Px(20));
        b.AddChild(Kit.Label("£38–£61", Kit.Sans, 18, Palette.Ink));
        b.AddChild(new RangeBar(0, 80, 38, 61, 45));
        b.AddChild(new RangeBar(-20, 80, -12, 8, 0));
        left.AddChild(b);
        left.AddChild(new FieldHead("What it does"));
        left.AddChild(new FlowDiagram(new[] { new FlowToken("raw_cotton", "120 lb") }, "spinning_mill", "Spinning mill", new[] { new FlowToken("cotton_yarn", "100 lb") }));
        left.AddChild(new FlowDiagram(new[] { new FlowToken("pig_iron", "9 ton"), new FlowToken("bar_iron", "6 ton"), new FlowToken("coal", "24 ton") }, "engineering_works", "Engineering works", new[] { new FlowToken("machinery", "12 ton") }));
        row.AddChild(left);

        var right = new VBoxContainer { CustomMinimumSize = new Vector2(420 * Kit.U, 0) };
        right.AddThemeConstantOverride("separation", Kit.Px(14));
        right.AddChild(new FieldHead("Input sourcing", "row under the pointer"));
        right.AddChild(new SourcingBar(0.35f, "35% · 168 lb", "65% · 312 lb"));
        right.AddChild(new CostBreakdownCard("Own-supply saving", "to date £84.20",
            "What you did not pay by taking raw cotton from your Liverpool warehouse instead of buying through a broker.",
            new[] { ("Broker's commission", "£31.40"), ("Buy / sell spread", "£38.10"), ("Carriage", "£14.70") }, "Total", "£84.20"));
        row.AddChild(right);
        return row;
    }
}
