using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using IRGuild.Sim;
using IRGuild.Sim.Commands;
using IRGuild.Client.Widgets;

namespace IRGuild.Client;

/// <summary>
/// The build list and folio for a vacant plot, laid out as the v3.1 mock (art-preview/v3_1_build_list.png):
/// "BUILD ON &lt;PLOT&gt;" with counts; rows with icon, name, verdict, then Cost / Profit-a-month range with a range
/// bar / Payback; the open row's folio (what it does with an inputs → works → outputs flow, a two-column numbers
/// grid with italic sublines, needs, method); and a full-width dark "Place &lt;works&gt; £cost" button below the list.
/// </summary>
public partial class Main
{
    private const string BuildList = "build";

    private sealed record BuildOption(IRGuild.Sim.Data.BuildingType Type, bool Fits, bool ResourceOk, bool NotYet, string? Method,
        TechnologySnapshot? Tech, long Cost, long Wages, long Estimate, long Low, long High, bool Affordable, string Missing = "")
    {
        public bool Buildable => Fits && ResourceOk && !NotYet;
    }

    private BuildOption Option(IRGuild.Sim.Data.BuildingType bt, PlotSnapshot plot)
    {
        var g = _game!;
        bool fits = plot.Suits(g.Data, bt); // plot kind and, on pithead ground, the deposit under it (ADR-025)
        bool resourceOk = bt.RequiresResource < 0 || g.City(_city).HasResource[bt.RequiresResource];
        var methods = MethodsFor(bt.Id);
        bool notYet = methods.Count == 0 && (g.Snap.Technologies?.Any(t => t.BuildingType == bt.Id) ?? false);
        string? method = _buildMethod.TryGetValue(bt.Id, out var picked) && methods.Any(m => m.Id == picked) ? picked
            : methods.Count > 0 ? g.Sim.DefaultMethod(bt.Id) : null;
        var tech = method is null ? null : TechOf(method);
        long cost = tech?.BuildCostPerLevel ?? bt.BuildCostFarthings;
        long wages = tech?.WagesPerLevel ?? bt.WagesPerMonthFarthings;
        long est = 0, lo = 0, hi = 0;
        string missing = "";
        if (!notYet)
        {
            (_, est) = g.Sim.EstimateBuilding(_city, bt.Id, method);
            (lo, hi) = ProfitRange(bt, method, est);
            // Inputs with no market in this town: the sim's estimate prices them at the national normal price as if they
            // could be had here. Cem: flag them and price them delivered from the cheapest home town instead.
            long extra;
            (missing, extra) = MissingInputs(bt, method);
            est -= extra; lo -= extra; hi -= extra;
        }
        return new BuildOption(bt, fits, resourceOk, notYet, method, tech, cost, wages, est, lo, hi, g.Player.Cash + g.Player.CreditLimit >= cost, missing);
    }

    /// <summary>
    /// Inputs this works needs that no market in this town sells, each with where it would come from, and the extra a month
    /// that bringing them in costs over the estimate's national-normal price (cheapest home town's price plus carriage).
    /// A good no home town sells is "not to be had": the extra is then the whole input bill again, so the row reads loss-making.
    /// </summary>
    private (string text, long extra) MissingInputs(IRGuild.Sim.Data.BuildingType bt, string? method)
    {
        var g = _game!;
        var d = g.Data;
        var r = d.Recipes[bt.Recipe];
        long batches = bt.BatchesPerMonth;
        if (method != null && d.Technology?.Methods.FirstOrDefault(m => m.Id == method) is { } me) { r = d.Recipes[me.Recipe]; batches = me.BatchesPerLevel; }
        int here = d.CityIndex(_city);
        var parts = new List<string>();
        long extra = 0;
        foreach (var i in r.Inputs)
        {
            var gd = d.Goods[i.Good];
            if (g.Market(_city, gd.Id).HasMarket) continue;
            long qty = batches * i.Quantity;
            long normal = qty * gd.BasePriceFarthings;
            (string town, long unit)? best = null;
            foreach (var c in g.Snap.Cities.Where(c => !c.Abroad && c.Id != _city && g.Market(c.Id, gd.Id).HasMarket))
            {
                var (path, perTonne) = g.Sim.Path(d.CityIndex(c.Id), here, i.Good);
                if (!path.Reachable) continue;
                long unit = g.Market(c.Id, gd.Id).PriceFarthings + gd.WeightTonnes.MulRound(perTonne);
                if (best is null || unit < best.Value.unit) best = (c.Name, unit);
            }
            if (best is { } b)
            {
                extra += Math.Max(0, qty * b.unit - normal);
                parts.Add($"{gd.Name.ToLowerInvariant()} from {b.town}");
            }
            else
            {
                extra += normal;
                parts.Add($"no {gd.Name.ToLowerInvariant()} to be had");
            }
        }
        return (string.Join(", ", parts), extra);
    }

    /// <summary>
    /// Today's estimate re-priced at each of the last 12 months' local prices (inputs and outputs together, so the range is
    /// what the works would actually have earned), lowest and highest.
    /// </summary>
    private (long lo, long hi) ProfitRange(IRGuild.Sim.Data.BuildingType bt, string? method, long est)
    {
        var g = _game!;
        var d = g.Data;
        var r = d.Recipes[bt.Recipe];
        long batches = bt.BatchesPerMonth;
        if (method != null && d.Technology?.Methods.FirstOrDefault(m => m.Id == method) is { } me) { r = d.Recipes[me.Recipe]; batches = me.BatchesPerLevel; }
        var city = g.City(_city);
        var lines = r.Inputs.Select(q => (q, sign: -1L)).Concat(r.Outputs.Select(q => (q, sign: 1L)))
            .Where(x => city.HasMarket[x.q.Good]).ToList();
        int months = 12;
        var hist = lines.Select(x => g.PriceHistory.TryGetValue(_city + "/" + d.Goods[x.q.Good].Id, out var h) ? h : new List<long>()).ToList();
        int n = hist.Count == 0 ? 0 : Math.Min(months, hist.Min(h => h.Count));
        long lo = est, hi = est;
        for (int k = 1; k <= n; k++)
        {
            long delta = 0;
            for (int i = 0; i < lines.Count; i++)
            {
                var h = hist[i];
                delta += lines[i].sign * lines[i].q.Quantity * batches * (h[^k] - h[^1]);
            }
            lo = Math.Min(lo, est + delta);
            hi = Math.Max(hi, est + delta);
        }
        return (lo, hi);
    }

    private static string Years(double y) => y.ToString(y < 10 ? "0.0" : "0", CultureInfo.InvariantCulture);
    private static double PaybackYears(long cost, long monthly) => monthly > 0 ? cost / (double)monthly / 12.0 : double.PositiveInfinity;

    /// <summary>Whole pounds, as the mock's "£38–£61" (exact figures are in the tooltip and the Ledger).</summary>
    private static string Pounds(long f) => (f < 0 ? "−£" : "£") + (Math.Abs(f) + 480) / 960;

    private static string Range(long lo, long hi) => Pounds(lo) == Pounds(hi) ? Pounds(lo) : $"{Pounds(lo)}–{Pounds(hi)}";

    /// <summary>The build list for a vacant plot: header, scrolling rows, and the Place button for the open row.</summary>
    private Control BuildListContent(PlotSnapshot plot, string plotId)
    {
        var g = _game!;
        var content = Ui.Column(8);
        content.SizeFlagsVertical = SizeFlags.ExpandFill;
        var options = g.Data.BuildingTypes.Where(g.WorksAvailable).Select(t => Option(t, plot)).ToList();   // not-yet-invented works stay off the list
        int toBuild = options.Count(o => o.Buildable), notYet = options.Count(o => o.NotYet && o.Fits);
        options = options.OrderBy(o => o.Buildable ? 0 : o.NotYet && o.Fits ? 1 : 2).ThenBy(o => o.Buildable ? -o.Estimate : o.Cost).ToList();

        var title = Ui.Label($"BUILD ON {plotId.ToUpperInvariant()}", 22, UiTheme.Ink);
        Ui.UseDisplayFont(title);
        content.AddChild(title);
        content.AddChild(Ui.Italic($"Vacant plot · {CityView.KindName(plot.Kind)} · {g.City(_city).Name} · {toBuild} to build"
            + (notYet > 0 ? $", {notYet} not yet available" : ""), 14, UiTheme.InkSoft, true));
        if (plot.DepositLine() is { } depositLine) content.AddChild(Ui.Label(depositLine, 14, UiTheme.Ink, true));

        var list = Ui.Column(0);
        list.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var place = new Button { SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 40) };
        place.AddThemeFontSizeOverride("font_size", Ui.Scale(16));
        foreach (var state in new[] { "normal", "hover", "pressed", "focus" })
        {
            var sb = new StyleBoxFlat { BgColor = state == "hover" ? Palette.Soot : Palette.Ink, ContentMarginTop = 8, ContentMarginBottom = 8 };
            sb.SetCornerRadiusAll(2);
            place.AddThemeStyleboxOverride(state, sb);
        }
        var off = new StyleBoxFlat { BgColor = Palette.InkFaint, ContentMarginTop = 8, ContentMarginBottom = 8 };
        place.AddThemeStyleboxOverride("disabled", off);
        foreach (var c in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color" }) place.AddThemeColorOverride(c, Palette.PaperLight);
        place.AddThemeColorOverride("font_disabled_color", Palette.Paper);
        Action? placeAction = null;
        place.Pressed += () => placeAction?.Invoke();

        void Fill()
        {
            Ui.Clear(list);
            _cityView.SetPreview(null, null);
            string? open = Folio.OpenId(BuildList);
            place.Visible = false;
            foreach (var o in options)
            {
                bool isOpen = open == o.Type.Id;
                list.AddChild(BuildRow(o, plot, plotId, isOpen, () => { Folio.Open(BuildList, isOpen ? null : o.Type.Id); Refill(); }, Refill));
                if (!isOpen) continue;
                if (o.Fits) _cityView.SetPreview(plotId, o.Type.Id);
                place.Visible = true;
                place.Text = $"Place {o.Type.Name}   {Ui.Money(o.Cost)}";
                place.Disabled = !o.Buildable || !o.Affordable;
                place.TooltipText = !o.Fits ? "Needs another kind of plot" : !o.ResourceOk ? "The resource it needs isn't found here"
                    : o.NotYet ? "No method for it is known yet" : !o.Affordable ? "More than your cash plus credit line" : "Starts work next week";
                string id = o.Type.Id, m = o.Method ?? "";
                placeAction = () => { g.Do(new BuildCommand(g.Tick, g.Me, _city, id, plotId, o.Method)); ShowCardTabs(); };
            }
        }
        void Refill()
        {
            options = options.Select(o => Option(o.Type, plot)).ToList()
                .OrderBy(o => o.Buildable ? 0 : o.NotYet && o.Fits ? 1 : 2).ThenBy(o => o.Buildable ? -o.Estimate : o.Cost).ToList();
            Fill();
        }
        Fill();
        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        var inner = Ui.Pad(list, 0);
        inner.AddThemeConstantOverride("margin_right", 12); // clear of the scrollbar
        inner.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        scroll.AddChild(inner);
        content.AddChild(scroll);
        content.AddChild(place);
        return content;
    }

    private Control BuildRow(BuildOption o, PlotSnapshot plot, string plotId, bool open, Action toggle, Action refill)
    {
        var g = _game!;
        var card = new PanelContainer();
        card.AddThemeStyleboxOverride("panel", Folio.RowBox(open));
        var col = Ui.Column(4);
        card.AddChild(col);

        var head = new HBoxContainer { MouseFilter = MouseFilterEnum.Stop, MouseDefaultCursorShape = CursorShape.PointingHand };
        head.AddThemeConstantOverride("separation", 10);
        var icon = new TextureRect { Texture = CityView.Icon(o.Type.Id), CustomMinimumSize = new Vector2(40, 36), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        if (!o.Buildable) icon.Modulate = new Color(1, 1, 1, 0.5f);
        head.AddChild(icon);
        var names = Ui.Column(0);
        names.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        names.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        names.AddChild(Ui.Label(o.Type.Name, 17, o.Buildable ? UiTheme.Ink : UiTheme.InkSoft, true));
        var (vt, vc) = !o.Fits ? ("▨ other plot", Palette.InkFaint)
            : !o.ResourceOk ? ("▨ no " + g.Data.Goods[o.Type.RequiresResource].Name.ToLowerInvariant() + " here", Palette.InkFaint)
            : o.NotYet ? ("◌ not yet available", Palette.InkFaint)
            : o.Estimate <= 0 ? ("▼ loss-making", Palette.Vermilion)
            : PaybackYears(o.Cost, o.Estimate) <= 5 ? ("● profitable", Palette.Verdigris) : ("◆ marginal", Palette.Gamboge);
        if (o.Buildable) names.AddChild(new VerdictPill(o.Estimate <= 0 ? Verdict.LossMaking : PaybackYears(o.Cost, o.Estimate) <= 5 ? Verdict.Profitable : Verdict.Marginal));
        else names.AddChild(Ui.Caps(vt, 10, vc));
        if (o.Buildable && o.Missing != "")
            names.AddChild(Ui.Label("▲ No local market for inputs: " + o.Missing + ". Estimate includes carriage; set up a route or your own supply.", 12,
                o.Missing.Contains("to be had") ? UiTheme.Bad : Palette.Umber, true));
        head.AddChild(names);

        Control Fig(string label, Control value, float w)
        {
            var c = Ui.Column(0);
            c.CustomMinimumSize = new Vector2(w, 0);
            c.SizeFlagsHorizontal = SizeFlags.Fill;
            c.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            c.AddChild(Ui.Caps(label, 10));
            c.AddChild(value);
            return c;
        }
        var costL = Ui.Label(Ui.Money(o.Cost), 16, o.Affordable || !o.Buildable ? UiTheme.Ink : UiTheme.Bad);
        if (!o.Affordable && o.Buildable) { costL.TooltipText = "More than your cash plus credit line"; costL.MouseFilter = MouseFilterEnum.Pass; }
        head.AddChild(Fig("Cost", costL, 62));
        var prof = Ui.Column(2);
        if (o.Buildable)
        {
            var pl = Ui.Label(Range(o.Low, o.High), 16, o.High <= 0 ? UiTheme.Bad : UiTheme.Ink);
            pl.TooltipText = $"Today {(o.Estimate < 0 ? "−" : "+")}{Ui.Money(Math.Abs(o.Estimate))} a month. The range re-prices inputs and output at each of the last 12 months' prices here.";
            pl.MouseFilter = MouseFilterEnum.Pass;
            prof.AddChild(pl);
            double top = Math.Max(1, Math.Max(Math.Abs(o.Low), Math.Abs(o.High)) * 1.25);
            prof.AddChild(new RangeBar(Math.Min(0, o.Low * 1.25), top, o.Low, o.High, o.Estimate, 96));
        }
        else prof.AddChild(Ui.Label("–", 16, UiTheme.InkSoft));
        head.AddChild(Fig("Profit / mo", prof, 100));
        double pb = PaybackYears(o.Cost, o.Estimate);
        head.AddChild(Fig("Payback", Ui.Label(o.Buildable && o.Estimate > 0 ? Years(pb) + " yr" : "–", 16, o.Buildable ? UiTheme.Ink : UiTheme.InkSoft), 50));
        head.AddChild(Ui.Label(open ? "⌄" : "›", 20, UiTheme.InkSoft));
        head.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) toggle(); };
        col.AddChild(head);

        if (open)
        {
            var desc = Ui.Italic(Turns(o.Type, o.Method), 14, UiTheme.InkSoft, true);
            var dp = Ui.Pad(desc, 0);
            dp.AddThemeConstantOverride("margin_left", 52);
            col.AddChild(dp);
            var inner = new PanelContainer();
            var box = new StyleBoxFlat { BgColor = Palette.PaperLight, BorderColor = Palette.PaperEdge };
            box.SetBorderWidthAll(1);
            box.ContentMarginLeft = box.ContentMarginRight = 16; box.ContentMarginTop = box.ContentMarginBottom = 12;
            inner.AddThemeStyleboxOverride("panel", box);
            inner.AddChild(BuildFolio(o, plot, refill));
            col.AddChild(inner);
        }
        return card;
    }

    /// <summary>"Turns raw cotton into cotton yarn" (mock italic descriptor).</summary>
    private string Turns(IRGuild.Sim.Data.BuildingType bt, string? method)
    {
        var d = _game!.Data;
        var r = d.Recipes[bt.Recipe];
        if (method != null && d.Technology?.Methods.FirstOrDefault(m => m.Id == method) is { } me) r = d.Recipes[me.Recipe];
        string Names(IEnumerable<IRGuild.Sim.Data.GoodQty> q) => string.Join(" and ", q.Select(x => d.Goods[x.Good].Name.ToLowerInvariant()));
        return r.Inputs.Length == 0 ? $"Produces {Names(r.Outputs)}" : $"Turns {Names(r.Inputs)} into {Names(r.Outputs)}";
    }

    private Control BuildFolio(BuildOption o, PlotSnapshot plot, Action refill)
    {
        var g = _game!;
        var d = g.Data;
        var bt = o.Type;
        var f = Ui.Column(8);
        var r = d.Recipes[bt.Recipe];
        long batches = bt.BatchesPerMonth;
        long conversion = 0;
        if (o.Method != null && d.Technology?.Methods.FirstOrDefault(m => m.Id == o.Method) is { } me)
        {
            r = d.Recipes[me.Recipe];
            batches = me.BatchesPerLevel;
        }
        if (o.Tech != null) conversion = o.Tech.ConversionPerBatch * batches + o.Tech.LicencePerBatch * batches;
        const int weeks = GameClock.WeeksPerMonth;

        // 1 What it does: inputs → works → outputs, a week at full staff.
        f.AddChild(SectionRule(1, "What it does"));
        f.AddChild(Ui.Label(Turns(bt, o.Method) + (o.Tech != null ? $", using {o.Tech.Name.ToLowerInvariant()}." : "."), 15, UiTheme.Ink, true));
        string Q(IRGuild.Sim.Data.GoodQty q) => $"{Ui.Qty(q.Quantity * batches / weeks)} {d.Goods[q.Good].Unit}";
        f.AddChild(new FlowDiagram(r.Inputs.Select(q => new FlowToken(d.Goods[q.Good].Id, Q(q))).ToList(), bt.Id, bt.Name,
            r.Outputs.Select(q => new FlowToken(d.Goods[q.Good].Id, Q(q))).ToList()));
        f.AddChild(Ui.Italic("A week at full staff.", 13));

        // 2 Numbers: two columns, value and an italic subline, a rule under each.
        f.AddChild(SectionRule(2, "Numbers"));
        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", 22);
        grid.AddThemeConstantOverride("v_separation", 10);
        long after = g.Player.Cash - o.Cost;
        IRGuild.Sim.Data.GoodQty? outQ = r.Outputs.Length > 0 ? r.Outputs[0] : null;
        double pb = PaybackYears(o.Cost, o.Estimate);
        double pbLo = PaybackYears(o.Cost, o.High), pbHi = PaybackYears(o.Cost, o.Low);
        grid.AddChild(NumberCell("Cost", Ui.Money(o.Cost), $"cash after: {(after < 0 ? "−" : "")}{Ui.Money(Math.Abs(after))}" + (after < 0 ? " (on credit)" : ""),
            after < o.Wages ? UiTheme.Bad : null));
        grid.AddChild(NumberCell("Wages", Ui.Money(o.Wages / weeks) + " a week", "paid whether or not it runs"));
        grid.AddChild(NumberCell("Capacity", outQ is not { } oq ? "–" : $"{Ui.Qty(oq.Quantity * batches / weeks)} {d.Goods[oq.Good].Unit} {d.Goods[oq.Good].Name.ToLowerInvariant()} a week", "at full staff"));
        grid.AddChild(NumberCell("Running cost", conversion > 0 ? Ui.Money(conversion / weeks) + " a week" : "–",
            o.Tech?.LicencePerBatch > 0 ? "fuel, wear and patent licence" : "fuel and wear"));
        grid.AddChild(NumberCell("Profit a month", o.Buildable ? Range(o.Low, o.High) : "–", "last 12 months of prices",
            o.Buildable ? (o.High <= 0 ? UiTheme.Bad : null) : null));
        grid.AddChild(NumberCell("Payback", o.Buildable && o.Estimate > 0 ? Years(pb) + " years" : "–",
            o.Buildable && o.Low > 0 && o.High != o.Low ? $"range {Years(pbLo)}–{Years(pbHi)}" : o.Buildable && o.Estimate > 0 && o.Low <= 0 ? "never, at the worst month" : "at today's prices"));
        f.AddChild(grid);

        // 3 Needs: ticks and crosses.
        f.AddChild(SectionRule(3, "Needs"));
        void Need(bool ok, string text) => f.AddChild(Ui.Label((ok ? "✓  " : "✗  ") + text, 15, ok ? UiTheme.Ink : UiTheme.Bad, true));
        Need(o.Fits, o.Fits ? CityView.KindName(plot.Kind) + " plot" : $"A {string.Join(" or ", bt.PlotKinds.Select(CityView.KindName))} plot, not this one");
        if (bt.RequiresResource >= 0)
            Need(o.ResourceOk, $"Local {d.Goods[bt.RequiresResource].Name.ToLowerInvariant()}" + (o.ResourceOk ? "" : $": not found in {g.City(_city).Name}"));
        foreach (var q in r.Inputs)
        {
            bool market = g.City(_city).HasMarket[q.Good];
            Need(true, $"{d.Goods[q.Good].Name}: " + (market ? "bought in the market here" : "no market here, ship it in with a route"));
        }
        Need(o.Affordable, o.Affordable ? "Cash or credit to build" : "More than your cash plus credit line");

        // 4 Method (ADR-012) and the Compendium.
        var methods = MethodsFor(bt.Id);
        if (o.Tech != null)
        {
            f.AddChild(SectionRule(4, "Method"));
            if (methods.Count > 1)
            {
                var pick = new OptionButton();
                for (int i = 0; i < methods.Count; i++)
                {
                    var (_, mest) = g.Sim.EstimateBuilding(_city, bt.Id, methods[i].Id);
                    pick.AddItem($"{methods[i].Name} (since {methods[i].FromYear}): {Ui.Money(methods[i].BuildCostPerLevel)}, {(mest >= 0 ? "+" : "−")}{Ui.Money(Math.Abs(mest))}/month");
                    if (methods[i].Id == o.Method) pick.Selected = i;
                }
                string typeId = bt.Id;
                pick.ItemSelected += i => { _buildMethod[typeId] = methods[(int)i].Id; refill(); };
                pick.TooltipText = "How the works is equipped. Newer methods usually cost more to build and save labour, fuel or materials.";
                f.AddChild(pick);
            }
            else f.AddChild(Ui.Label($"{o.Tech.Name} (since {o.Tech.FromYear}). The only method available now.", 14, null, true));
            if (o.Tech.PatentUntilYear > g.Snap.Year && o.Tech.LicencePerBatch > 0)
                f.AddChild(Ui.Italic($"Under patent until {o.Tech.PatentUntilYear}: a licence is paid to the patentee on every run.", 13, UiTheme.InkSoft, true));
            if (o.Tech.HistoryId != null) f.AddChild(CompendiumLink("arts:" + o.Tech.HistoryId, "This method in the Compendium"));
        }
        f.AddChild(CompendiumLink("arts:" + bt.Id, "Its history and methods in the Compendium"));
        return f;
    }

    /// <summary>"1  WHAT IT DOES ———" (mock section heading with a hairline to the right).</summary>
    private static Control SectionRule(int n, string title)
    {
        var row = Ui.Row(Ui.Caps($"{n}   {title}", 10));
        row.AddThemeConstantOverride("separation", 10);
        var line = new HSeparator { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        row.AddChild(line);
        return row;
    }

    private static Control NumberCell(string label, string value, string? sub, Color? color = null)
    {
        var c = Ui.Column(1);
        c.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        c.CustomMinimumSize = new Vector2(220, 0);
        c.AddChild(Ui.Caps(label, 10));
        c.AddChild(Ui.Label(value, 16, color ?? UiTheme.Ink, true));
        if (sub != null) c.AddChild(Ui.Italic(sub, 13, color ?? UiTheme.InkSoft, true));
        c.AddChild(new HSeparator());
        return c;
    }
}

