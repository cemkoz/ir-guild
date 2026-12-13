using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using IRGuild.Sim;

namespace IRGuild.Client;

/// <summary>
/// Ledger › Works, laid out as the v3.1 mock (art-preview/v3_1_firm_works.png). Left page: a table of works (profit last month,
/// utilisation bar, stock days, verdict) whose rows open in place to the last three months' accounts and the works' facts.
/// Right page: "Your chain" and the selected works' input sourcing (own supply against the market) with what own supply saved,
/// then its orders.
/// </summary>
public partial class Main
{
    private string? _worksOpen;

    private const float WProfit = 120, WUtil = 96, WStock = 66, WVerdict = 118, WChevron = 18;

    private Control LedgerWorks(VBoxContainer list)
    {
        var g = _game!;
        var mine = g.Snap.Buildings.Where(b => b.Firm == g.Me).OrderBy(b => b.City, StringComparer.Ordinal).ThenBy(b => b.Id).ToList();
        if (mine.Count == 0) { list.AddChild(Ui.Label("None yet. Open a town on the map and build on a plot.", 14, UiTheme.InkSoft, true)); return EmptyFolio("No works", "Your mills, pits, forges and farms will be listed here."); }

        long profit = mine.Sum(b => b.ProfitLastMonth);
        list.AddChild(Ui.Italic($"{mine.Count} works · profit last month " + Signed(profit), 15, UiTheme.InkSoft));

        // Table head, on the darker band of the mock.
        var headBox = new PanelContainer();
        headBox.AddThemeStyleboxOverride("panel", UiTheme.Box(Palette.PaperDeep, Palette.PaperEdge, 1, 0, 12, 6));
        var head = Ui.Row();
        head.AddThemeConstantOverride("separation", 12);
        head.AddChild(Ui.Spacer(44));
        var wh = Ui.Caps("Works", 10);
        wh.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        head.AddChild(wh);
        foreach (var (t, w) in new[] { ("Profit last month", WProfit), ("Utilisation", WUtil), ("Stock days", WStock), ("Verdict", WVerdict) })
        {
            var l = Ui.Caps(t, 10);
            l.CustomMinimumSize = new Vector2(w, 0);
            l.HorizontalAlignment = t == "Verdict" ? HorizontalAlignment.Left : HorizontalAlignment.Right;
            head.AddChild(l);
        }
        head.AddChild(Ui.Spacer(WChevron));
        headBox.AddChild(head);
        list.AddChild(headBox);

        var sel = mine.FirstOrDefault(b => "b" + b.Id.ToString(CultureInfo.InvariantCulture) == _ledgerRow) ?? mine[0];
        _ledgerRow = "b" + sel.Id.ToString(CultureInfo.InvariantCulture);
        foreach (var b in mine) list.AddChild(WorksRow(b, b == sel));
        return WorksSide(mine, sel);
    }


    private Control WorksRow(BuildingSnapshot b, bool selected)
    {
        var g = _game!;
        string id = "b" + b.Id.ToString(CultureInfo.InvariantCulture);
        bool open = _worksOpen == id;
        var card = new PanelContainer { MouseFilter = MouseFilterEnum.Stop };
        var sb = new StyleBoxFlat { BgColor = open || selected ? Palette.PaperLight : new Color(Palette.PaperLight, 0.55f), BorderColor = open ? Palette.Prussian : Palette.PaperEdge };
        sb.BorderWidthBottom = 1;
        sb.BorderWidthLeft = open ? 3 : 0;
        sb.ContentMarginLeft = 12; sb.ContentMarginRight = 12; sb.ContentMarginTop = 10; sb.ContentMarginBottom = 10;
        card.AddThemeStyleboxOverride("panel", sb);
        var col = Ui.Column(10);
        card.AddChild(col);

        var row = Ui.Row();
        row.AddThemeConstantOverride("separation", 12);
        row.MouseFilter = MouseFilterEnum.Stop;
        row.MouseDefaultCursorShape = CursorShape.PointingHand;
        row.AddChild(new TextureRect { Texture = CityView.Icon(b.Type), CustomMinimumSize = new Vector2(44, 38), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, SizeFlagsVertical = SizeFlags.ShrinkCenter });
        var names = Ui.Column(0);
        names.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var nm = Ui.Row(Ui.Label(BuildingName(b.Type) + (b.Level > 1 ? $" ×{b.Level}" : ""), 17, UiTheme.Ink), Ui.Label("· " + g.City(b.City).Name, 16, UiTheme.InkSoft));
        names.AddChild(nm);
        names.AddChild(Ui.Italic(InOut(b) + (b.Status == "Working" ? "" : " · " + StatusText(b.Status)), 13, b.Status == "Working" ? UiTheme.InkSoft : UiTheme.Bad));
        row.AddChild(names);

        var p = Ui.Label(Signed(b.ProfitLastMonth), 17, Ui.ProfitColor(b.ProfitLastMonth));
        p.CustomMinimumSize = new Vector2(WProfit, 0);
        p.HorizontalAlignment = HorizontalAlignment.Right;
        p.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        row.AddChild(p);

        int util = b.CapacityPerMonth > 0 ? (int)(100 * b.BatchesLastMonth / b.CapacityPerMonth) : 0;
        var uc = Ui.Column(2);
        uc.CustomMinimumSize = new Vector2(WUtil, 0);
        uc.SizeFlagsHorizontal = SizeFlags.Fill;
        uc.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        var ul = Ui.Label($"{util}%", 16, UiTheme.Ink);
        ul.HorizontalAlignment = HorizontalAlignment.Right;
        uc.AddChild(ul);
        var bar = new UtilBarMini { Fraction = util / 100f, CustomMinimumSize = new Vector2(WUtil, 5), Tint = util >= 75 ? Palette.Verdigris : util >= 50 ? Palette.Ochre : Palette.Vermilion };
        uc.AddChild(bar);
        row.AddChild(uc);

        var (days, daysTip) = StockDays(b);
        var sd = Ui.Label(days < 0 ? "–" : days.ToString(CultureInfo.InvariantCulture), 17, UiTheme.Ink);
        sd.CustomMinimumSize = new Vector2(WStock, 0);
        sd.HorizontalAlignment = HorizontalAlignment.Right;
        sd.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        sd.TooltipText = daysTip;
        sd.MouseFilter = MouseFilterEnum.Pass;
        row.AddChild(sd);

        var (vt, vc) = WorksVerdict(b);
        var v = Ui.Caps(vt, 10, vc);
        v.CustomMinimumSize = new Vector2(WVerdict, 0);
        v.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        var vbox = Ui.Pad(v, 0);
        vbox.AddThemeConstantOverride("margin_left", 14);
        row.AddChild(vbox);
        var chev = Ui.Label(open ? "⌄" : "›", 20, UiTheme.InkSoft);
        chev.CustomMinimumSize = new Vector2(WChevron, 0);
        chev.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        row.AddChild(chev);
        row.GuiInput += e =>
        {
            if (e is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) return;
            _worksOpen = open ? null : id;
            _ledgerRow = id;
            ShowLedger();
        };
        col.AddChild(row);
        if (open) col.AddChild(WorksDetail(b));
        return card;
    }

    /// <summary>"Raw cotton in, cotton yarn out" (mock italic descriptor).</summary>
    private string InOut(BuildingSnapshot b)
    {
        var d = _game!.Data;
        var r = RecipeOf(b);
        string Names(IEnumerable<IRGuild.Sim.Data.GoodQty> q) => string.Join(" and ", q.Select(x => d.Goods[x.Good].Name.ToLowerInvariant()));
        string s = r.Inputs.Length == 0 ? $"{Names(r.Outputs)} out" : $"{Names(r.Inputs)} in, {Names(r.Outputs)} out";
        return char.ToUpperInvariant(s[0]) + s[1..];
    }

    private IRGuild.Sim.Data.Recipe RecipeOf(BuildingSnapshot b)
    {
        var d = _game!.Data;
        var bt = d.BuildingTypes[d.BuildingTypeIndex(b.Type)];
        var m = d.Technology is { Enabled: true } && b.Method != "" ? d.Technology.Methods.FirstOrDefault(x => x.Id == b.Method) : null;
        return d.Recipes[m?.Recipe ?? bt.Recipe];
    }

    private long BatchesPerMonthAtFull(BuildingSnapshot b) => Math.Max(1, b.CapacityPerMonth);

    /// <summary>Days of working the warehouse here could feed: the scarcest input (or, with none, days of output held unsold).</summary>
    private (int days, string tip) StockDays(BuildingSnapshot b)
    {
        var g = _game!;
        var d = g.Data;
        var r = RecipeOf(b);
        long cap = BatchesPerMonthAtFull(b);
        long Held(int good) => g.Holding(b.City, d.Goods[good].Id);
        if (r.Inputs.Length > 0)
        {
            int best = int.MaxValue;
            string which = "";
            foreach (var i in r.Inputs)
            {
                long perDay = Math.Max(1, i.Quantity * cap / GameClock.DaysPerMonth);
                int dd = (int)Math.Min(999, Held(i.Good) / perDay);
                if (dd < best) { best = dd; which = d.Goods[i.Good].Name.ToLowerInvariant(); }
            }
            return (best, $"Days of full working the {which} in your {g.City(b.City).Name} warehouse would feed");
        }
        if (r.Outputs.Length == 0) return (-1, "");
        var o = r.Outputs[0];
        long made = Math.Max(1, o.Quantity * cap / GameClock.DaysPerMonth);
        return ((int)Math.Min(999, Held(o.Good) / made), $"Days of output ({d.Goods[o.Good].Name.ToLowerInvariant()}) held unsold in your {g.City(b.City).Name} warehouse");
    }

    private static (string text, Color color) WorksVerdict(BuildingSnapshot b)
    {
        long sales = b.RecentAccounts is { Count: > 0 } a ? a[^1].Sales : 0;
        if (b.ProfitLastMonth < 0) return ("▼ loss-making", Palette.Vermilion);
        if (b.ProfitLastMonth == 0 || (sales > 0 && b.ProfitLastMonth * 10 < sales) || b.ProfitTrend < 0) return ("◆ marginal", Palette.Gamboge);
        return ("● profitable", Palette.Verdigris);
    }

    /// <summary>The open row: monthly accounts for the last three months beside the works' facts.</summary>
    private Control WorksDetail(BuildingSnapshot b)
    {
        var g = _game!;
        var d = g.Data;
        var row = Ui.Row();
        row.AddThemeConstantOverride("separation", 34);
        var pad = Ui.Pad(row, 0);
        pad.AddThemeConstantOverride("margin_left", 56);
        pad.AddThemeConstantOverride("margin_right", 8);

        // Monthly accounts.
        var acc = Ui.Column(4);
        acc.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        acc.SizeFlagsStretchRatio = 1.4f;
        acc.AddChild(SectionHead("Monthly accounts", "last three months"));
        var months = (b.RecentAccounts ?? Array.Empty<WorksMonth>()).TakeLast(3).ToList();
        if (months.Count == 0) acc.AddChild(Ui.Italic("No month closed yet: the first accounts appear at the start of next month.", 14, UiTheme.InkSoft, true));
        else
        {
            var grid = new GridContainer { Columns = months.Count + 1 };
            grid.AddThemeConstantOverride("h_separation", 18);
            grid.AddThemeConstantOverride("v_separation", 6);
            grid.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
            for (int i = 0; i < months.Count; i++)
            {
                int back = months.Count - i; // months before the current one
                int m = ((g.Snap.Month - back) % 12 + 12) % 12;
                int y = g.Snap.Year - (g.Snap.Month - back < 0 ? 1 : 0);
                var l = Ui.Caps($"{Ui.MonthName(m)[..3]} {y}", 10);
                l.HorizontalAlignment = HorizontalAlignment.Right;
                l.CustomMinimumSize = new Vector2(84, 0);
                grid.AddChild(l);
            }
            void Line(string label, Func<WorksMonth, long> f, bool negate, bool bold = false)
            {
                var k = Ui.Label(label, 15, UiTheme.Ink);
                k.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                grid.AddChild(k);
                foreach (var mo in months)
                {
                    long v = negate ? -f(mo) : f(mo);
                    var c = Ui.Label((v < 0 ? "−" : "") + Ui.Money(Math.Abs(v)), bold ? 16 : 15, bold ? Ui.ProfitColor(v) : UiTheme.Ink);
                    c.HorizontalAlignment = HorizontalAlignment.Right;
                    grid.AddChild(c);
                }
            }
            Line("Sales", m => m.Sales, false);
            if (months.Any(m => m.Inputs != 0)) Line("Inputs", m => m.Inputs, true);
            Line("Wages", m => m.Wages, true);
            if (months.Any(m => m.Running != 0)) Line("Running and upkeep", m => m.Running, true);
            acc.AddChild(grid);
            acc.AddChild(new HSeparator());
            var tot = new GridContainer { Columns = months.Count + 1 };
            tot.AddThemeConstantOverride("h_separation", 18);
            var pk = Ui.Label("Profit", 16, UiTheme.Ink);
            pk.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            tot.AddChild(pk);
            foreach (var mo in months)
            {
                var c = Ui.Label(Signed(mo.Profit), 16, Ui.ProfitColor(mo.Profit));
                c.HorizontalAlignment = HorizontalAlignment.Right;
                c.CustomMinimumSize = new Vector2(84, 0);
                tot.AddChild(c);
            }
            var shade = new PanelContainer();
            shade.AddThemeStyleboxOverride("panel", UiTheme.Box(new Color(Palette.PaperDeep, 0.7f), new Color(Palette.PaperDeep, 0.7f), 0, 0, 6, 4));
            shade.AddChild(tot);
            acc.AddChild(shade);
        }
        row.AddChild(acc);

        // This works.
        var facts = Ui.Column(4);
        facts.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        facts.AddChild(SectionHead("This works", null));
        var r = RecipeOf(b);
        if (r.Outputs.Length > 0)
        {
            var o = r.Outputs[0];
            facts.AddChild(Fact("Output", $"{Ui.Qty(b.CapacityPerMonth * o.Quantity)} {d.Goods[o.Good].Unit} {d.Goods[o.Good].Name.ToLowerInvariant()} / month"));
        }
        if (b.Method != "" && TechOf(b.Method) is { } t) facts.AddChild(Fact("Method", $"{t.Name}, {b.Level}"));
        facts.AddChild(Fact("Sold to", b.AutoSellOutputs ? $"{g.City(b.City).Name} market" : $"your {g.City(b.City).Name} warehouse"));
        if (b.ProfitToDate != 0) facts.AddChild(Fact("Profit to date", Signed(b.ProfitToDate)));
        var lastM = b.RecentAccounts is { Count: > 0 } ra ? ra[^1] : null;
        string? note = lastM is null || lastM.Sales <= 0 ? null
            : lastM.Wages * 4 > lastM.Sales ? $"Wages take {(int)(100 * lastM.Wages / lastM.Sales)}% of sales; running fuller would spread them."
            : lastM.Inputs * 10 > lastM.Sales * 7 ? $"Inputs take {(int)(100 * lastM.Inputs / lastM.Sales)}% of sales: cheaper supply is the lever."
            : null;
        if (note != null) facts.AddChild(Ui.Italic(note, 13, UiTheme.InkSoft, true));
        var link = CompendiumLinkAction("Open full page ↗", () => { CloseLedger(); OpenWorks(b.Id); });
        link.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
        facts.AddChild(link);
        row.AddChild(facts);
        return pad;
    }

    private static Control SectionHead(string title, string? sub)
    {
        var row = Ui.Row(Ui.Caps(title, 10, UiTheme.Ink));
        row.AddThemeConstantOverride("separation", 8);
        if (sub != null) row.AddChild(Ui.Caps(sub, 10));
        row.AddChild(new HSeparator { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter });
        return row;
    }

    private static Control Fact(string label, string value)
    {
        var c = Ui.Column(0);
        var r = Ui.Row(Ui.Caps(label, 10));
        var v = Ui.Label(value, 15, UiTheme.Ink);
        v.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        v.HorizontalAlignment = HorizontalAlignment.Right;
        r.AddChild(v);
        c.AddChild(r);
        c.AddChild(new HSeparator());
        return c;
    }

    private Control CompendiumLinkAction(string text, Action go)
    {
        var b = new LinkButton { Text = text, Underline = LinkButton.UnderlineMode.Always };
        b.AddThemeColorOverride("font_color", Palette.Prussian);
        b.AddThemeFontSizeOverride("font_size", Ui.Scale(14));
        b.Pressed += go;
        return b;
    }

    // ───────────── Right page: your chain, input sourcing, orders.

    private Control WorksSide(List<BuildingSnapshot> mine, BuildingSnapshot sel)
    {
        var g = _game!;
        var d = g.Data;
        var col = Ui.Column(16);

        // Your chain: your works types ordered so each one's suppliers come first, joined by madder threads.
        var chainBox = SideBox();
        var cc = Ui.Column(8);
        cc.AddChild(Ui.Caps("Your chain", 10));
        var types = mine.Select(b => b.Type).Distinct().ToList();
        var ordered = ChainOrder(types);
        var strip = new HFlowContainer();
        strip.AddThemeConstantOverride("h_separation", 6);
        for (int i = 0; i < ordered.Count; i++)
        {
            if (i > 0)
            {
                bool linked = Feeds(ordered[i - 1], ordered[i]);
                var dash = Ui.Label(linked ? "——" : "  ", 16, Palette.Madder);
                dash.SizeFlagsVertical = SizeFlags.ShrinkCenter;
                strip.AddChild(dash);
            }
            strip.AddChild(new TextureRect { Texture = CityView.Icon(ordered[i]), CustomMinimumSize = new Vector2(40, 34), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, TooltipText = BuildingName(ordered[i]) });
        }
        cc.AddChild(strip);
        int links = Enumerable.Range(1, Math.Max(0, ordered.Count - 1)).Count(i => Feeds(ordered[i - 1], ordered[i]));
        cc.AddChild(Ui.Italic(links > 0 ? "A thread joins works whose output another of your works uses." : "None of your works feeds another yet: each buys its inputs.", 13, UiTheme.InkSoft, true));
        chainBox.AddChild(cc);
        col.AddChild(chainBox);

        // Input sourcing for the selected works.
        var src = SideBox();
        var sc = Ui.Column(8);
        sc.AddChild(Ui.Row(new TextureRect { Texture = CityView.Icon(sel.Type), CustomMinimumSize = new Vector2(40, 34), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered }, Ui.Column(0)));
        var hdr = (VBoxContainer)((HBoxContainer)sc.GetChild(0)).GetChild(1);
        hdr.AddChild(Ui.Caps("Input sourcing · selected works", 10));
        hdr.AddChild(Ui.Label($"{BuildingName(sel.Type)}, {g.City(sel.City).Name}", 18, UiTheme.Ink));
        var r = RecipeOf(sel);
        var months = (sel.RecentAccounts ?? Array.Empty<WorksMonth>()).ToList();
        if (r.Inputs.Length == 0)
            sc.AddChild(Ui.Italic("It takes no inputs: everything it makes is its own.", 14, UiTheme.InkSoft, true));
        else
        {
            var lastM = months.LastOrDefault();
            long used = lastM?.InputUnitsUsed ?? 0, bought = Math.Min(used, lastM?.InputUnitsBought ?? 0);
            double own = used > 0 ? 1 - bought / (double)used : 0;
            foreach (var i in r.Inputs)
            {
                var gd = d.Goods[i.Good];
                long perWeek = i.Quantity * sel.CapacityPerMonth / GameClock.WeeksPerMonth;
                var top = Ui.Row(GoodIconRect(gd.Id, 24), Ui.Label(gd.Name, 16, UiTheme.Ink));
                var wk = Ui.Italic($"{Ui.Qty(perWeek)} {gd.Unit} / week", 13);
                wk.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                wk.HorizontalAlignment = HorizontalAlignment.Right;
                top.AddChild(wk);
                sc.AddChild(top);
            }
            sc.AddChild(new SourcingBarMini { Own = (float)own, CustomMinimumSize = new Vector2(0, 16) });
            var legend = Ui.Row(Ui.Label("■", 13, Palette.Madder), Ui.Label($"Own supply {(int)Math.Round(own * 100)}% · {Ui.Qty(used - bought)}", 13, UiTheme.Ink),
                new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill }, Ui.Label("■", 13, Palette.Sea), Ui.Label($"Market {(int)Math.Round((1 - own) * 100)}% · {Ui.Qty(bought)}", 13, UiTheme.Ink));
            sc.AddChild(legend);
            sc.AddChild(Ui.Italic(used == 0 ? "It used no inputs last month."
                : sel.AutoBuyInputs ? $"Own supply is what your {g.City(sel.City).Name} warehouse already held (from your routes and works); the rest its own buying took from the market."
                : "Its own buying is off: everything it used came from your warehouse.", 13, UiTheme.InkSoft, true));

            // Own-supply saving: what the own-supplied units would have cost through a broker, at this works' own purchase terms.
            long ownUnits = 0, commission = 0, spread = 0;
            foreach (var m in months)
            {
                long b2 = Math.Min(m.InputUnitsUsed, m.InputUnitsBought), o2 = m.InputUnitsUsed - b2;
                ownUnits += o2;
                if (m.InputUnitsBought > 0) { commission += m.Commission * o2 / m.InputUnitsBought; spread += m.Spread * o2 / m.InputUnitsBought; }
            }
            sc.AddChild(new HSeparator());
            var saving = Ui.Row(Ui.Label("own-supply saving", 15, UiTheme.Ink), Ui.Italic($"last {months.Count} month{(months.Count == 1 ? "" : "s")}", 13));
            var sv = Ui.Label(Ui.Money(commission + spread), 22, UiTheme.Good);
            sv.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            sv.HorizontalAlignment = HorizontalAlignment.Right;
            saving.AddChild(sv);
            sc.AddChild(saving);
            var card = new PanelContainer();
            card.AddThemeStyleboxOverride("panel", UiTheme.Box(Palette.PaperLight, Palette.Ink, 1, 0, 12, 8));
            var cg = Ui.Column(3);
            cg.AddChild(Ui.Row(Ui.Label("Own-supply saving", 15, UiTheme.Ink), Ui.Italic($"{Ui.Money(commission + spread)}", 13)));
            cg.AddChild(Ui.Label("What you did not pay by using goods already in your warehouse instead of buying them through a broker.", 13, UiTheme.Ink, true));
            void CL(string k, long v, bool bold = false)
            {
                var rr = Ui.Row(Ui.Label(k, 14, UiTheme.Ink));
                var vv = Ui.Label(Ui.Money(v), bold ? 15 : 14, UiTheme.Ink);
                vv.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                vv.HorizontalAlignment = HorizontalAlignment.Right;
                rr.AddChild(vv);
                cg.AddChild(rr);
                cg.AddChild(new HSeparator());
            }
            CL("Broker's commission", commission);
            CL("Buy / sell spread", spread);
            CL("Total", commission + spread, true);
            cg.AddChild(Ui.Italic("Carriage on your own routes is in the Routes ledger.", 12, UiTheme.InkSoft, true));
            card.AddChild(cg);
            sc.AddChild(card);
        }
        src.AddChild(sc);
        col.AddChild(src);

        // Orders for the selected works.
        col.AddChild(BuildingCard(sel));
        var bt = d.BuildingTypes.FirstOrDefault(x => x.Id == sel.Type);
        var acts = Ui.Row(Ui.Button("Show on the town plan", () => { CloseLedger(); SelectCity(sel.City); EnterCity(sel.City); }, "Opens the town and its plots"));
        if (bt != null) acts.AddChild(CompendiumLink("arts:" + bt.Id, "In the Compendium"));
        col.AddChild(acts);
        return col;
    }

    private static PanelContainer SideBox()
    {
        var p = new PanelContainer();
        p.AddThemeStyleboxOverride("panel", UiTheme.Box(Palette.PaperDeep, Palette.PaperEdge, 1, 0, 18, 14));
        return p;
    }

    /// <summary>True when some output of works type a is an input of works type b.</summary>
    private bool Feeds(string a, string b)
    {
        var d = _game!.Data;
        var ra = d.Recipes[d.BuildingTypes[d.BuildingTypeIndex(a)].Recipe];
        var rb = d.Recipes[d.BuildingTypes[d.BuildingTypeIndex(b)].Recipe];
        return ra.Outputs.Any(o => rb.Inputs.Any(i => i.Good == o.Good));
    }

    /// <summary>Suppliers before users (a simple topological order, ties by name).</summary>
    private List<string> ChainOrder(List<string> types)
    {
        var left = types.OrderBy(t => t, StringComparer.Ordinal).ToList();
        var order = new List<string>();
        while (left.Count > 0)
        {
            var next = left.FirstOrDefault(t => !left.Any(o => o != t && Feeds(o, t))) ?? left[0];
            // Prefer one that the last placed works feeds, so threads join up.
            if (order.Count > 0 && left.FirstOrDefault(t => Feeds(order[^1], t) && !left.Any(o => o != t && Feeds(o, t))) is { } follow) next = follow;
            order.Add(next);
            left.Remove(next);
        }
        return order;
    }
}

/// <summary>Utilisation bar (mock): a thin track filled to the share of capacity used.</summary>
public partial class UtilBarMini : Control
{
    public float Fraction;
    public Color Tint = Palette.Verdigris;

    public override void _Draw()
    {
        DrawRect(new Rect2(0, 0, Size.X, Size.Y), Palette.PaperEdge);
        DrawRect(new Rect2(0, 0, Size.X * Math.Clamp(Fraction, 0, 1), Size.Y), Tint);
    }
}

/// <summary>Own supply (madder) against market (sea) as one bar.</summary>
public partial class SourcingBarMini : Control
{
    public float Own;

    public override void _Draw()
    {
        float w = Size.X * Math.Clamp(Own, 0, 1);
        DrawRect(new Rect2(0, 0, Size.X, Size.Y), Palette.Sea);
        DrawRect(new Rect2(0, 0, w, Size.Y), Palette.Madder);
        DrawRect(new Rect2(0, 0, Size.X, Size.Y), Palette.InkSoft, false, 1);
    }
}
