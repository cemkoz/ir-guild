using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using IRGuild.Sim;
using IRGuild.Sim.Commands;
using IRGuild.Sim.Dynasty;
using IRGuild.Client.Widgets;

namespace IRGuild.Client;

/// <summary>Vacant plot choices, with a pinned construction command and a separate, optional inbound plan.</summary>
public partial class Main
{
    private sealed record BuildOption(IRGuild.Sim.Data.BuildingType Type, bool Fits, bool ResourceOk, bool NotYet, string? Method,
        TechnologySnapshot? Tech, long Cost, long Wages, long Estimate, long Low, long High, bool Affordable, string Missing, bool HasQuote, long FreightAdjustment, int Samples, string? NoBuyer, BuildGateSnapshot? Gate)
    {
        public bool Buildable => Fits && ResourceOk && !NotYet && Gate?.Ok != false;
    }

    private BuildOption Option(IRGuild.Sim.Data.BuildingType bt, PlotSnapshot plot, string? picked = null)
    {
        var g = _game!;
        bool fits = bt.FitsPlot(plot.Kind);
        bool resourceOk = bt.RequiresResource < 0 || g.City(_city).HasResource[bt.RequiresResource];
        var methods = MethodsFor(bt.Id);
        bool notYet = methods.Count == 0 && (g.Snap.Technologies?.Any(t => t.BuildingType == bt.Id) ?? false);
        string? method = picked != null && methods.Any(m => m.Id == picked) ? picked
            : methods.Count > 0 ? g.Sim.DefaultMethod(bt.Id) : null;
        var tech = method is null ? null : TechOf(method);
        long cost = tech?.BuildCostPerLevel ?? bt.BuildCostFarthings;
        long wages = tech?.WagesPerLevel ?? bt.WagesPerMonthFarthings;
        var gate = g.BuildGate(bt.Id);
        long est = 0, lo = 0, hi = 0;
        string missing = "";
        bool quoted = true;
        int samples = 0;
        long extra = 0;
        if (!notYet)
        {
            (_, est) = g.Sim.EstimateBuilding(_city, bt.Id, method);
            (lo, hi, samples) = ProfitRange(bt, method, est);
            // Inputs with no market in this town: the sim's estimate prices them at the national normal price as if they
            // could be had here. Cem: flag them and price them delivered from the cheapest home town instead.
            (missing, extra, quoted) = MissingInputs(bt, method);
            // A hired manager moves from family overhead to this works when it is built.
            long managerPay = gate?.UsesExpert is long id
                ? g.Experience?.Experts.FirstOrDefault(e => e.Id == id)?.SalaryPerMonthFarthings ?? 0 : 0;
            long adjustment = extra + managerPay;
            est -= adjustment; lo -= adjustment; hi -= adjustment;
        }
        var chosen = method == null ? null : g.Data.Technology?.Methods.FirstOrDefault(m => m.Id == method);
        var recipe = g.Data.Recipes[chosen?.Recipe ?? bt.Recipe];
        string? noBuyer = recipe.Outputs.Select(q => g.Data.Goods[q.Good]).FirstOrDefault(gd => g.Market(_city, gd.Id).Status != GoodStatus.Active)?.Name;
        return new BuildOption(bt, fits, resourceOk, notYet, method, tech, cost, wages, est, lo, hi, g.Player.Cash + g.Player.CreditLimit >= cost, missing, quoted && noBuyer == null, extra, samples, noBuyer, gate);
    }

    /// <summary>
    /// Inputs this works needs that no market in this town sells, each with where it would come from, and the extra a month
    /// that bringing them in costs over the estimate's national-normal price (cheapest home town's price plus carriage).
    /// Suppress a numerical return if no domestic delivered quote exists.
    /// </summary>
    private (string text, long extra, bool quoted) MissingInputs(IRGuild.Sim.Data.BuildingType bt, string? method)
    {
        var g = _game!;
        var d = g.Data;
        var r = d.Recipes[bt.Recipe];
        long batches = bt.BatchesPerMonth;
        if (method != null && d.Technology?.Methods.FirstOrDefault(m => m.Id == method) is { } me) { r = d.Recipes[me.Recipe]; batches = me.BatchesPerLevel; }
        int here = d.CityIndex(_city);
        var parts = new List<string>();
        bool quoted = true;
        long extra = 0;
        foreach (var i in r.Inputs)
        {
            var gd = d.Goods[i.Good];
            if (g.Market(_city, gd.Id).Status == GoodStatus.Active) continue;
            long qty = batches * i.Quantity;
            long normal = qty * gd.BasePriceFarthings;
            (string town, long unit)? best = null;
            foreach (var c in g.Snap.Cities.Where(c => !c.Abroad && c.Id != _city && g.Market(c.Id, gd.Id).Status == GoodStatus.Active))
            {
                var (path, perTonne) = g.Sim.Path(d.CityIndex(c.Id), here, i.Good);
                if (!path.Reachable || g.Sim.PathRisk(path).ClosedBecause != null) continue;
                long unit = g.Market(c.Id, gd.Id).PriceFarthings + gd.WeightTonnes.MulRound(perTonne);
                if (best is null || unit < best.Value.unit) best = (c.Id, unit);
            }
            if (best is { } b)
            {
                extra += Math.Max(0, qty * b.unit - normal);
                parts.Add($"[good:{gd.Id}] from [town:{b.town}]");
            }
            else
            {
                quoted = false;
                parts.Add($"[good:{gd.Id}] · no domestic quote");
            }
        }
        return (string.Join(", ", parts), extra, quoted);
    }

    /// <summary>
    /// Today's estimate re-priced at each of the last 12 months' local prices (inputs and outputs together, so the range is
    /// an indicative range, holding other costs fixed). Return the actual count of available price observations.
    /// </summary>
    private (long lo, long hi, int samples) ProfitRange(IRGuild.Sim.Data.BuildingType bt, string? method, long est)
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
        return (lo, hi, n);
    }

    private static string Years(double y) => y.ToString(y < 10 ? "0.0" : "0", CultureInfo.InvariantCulture);
    private static double PaybackYears(long cost, long monthly) => monthly > 0 ? cost / (double)monthly / 12.0 : double.PositiveInfinity;

    /// <summary>Whole pounds, as the mock's "£38–£61" (exact figures are in the tooltip and the Ledger).</summary>
    private static string Pounds(long f) => (f < 0 ? "−£" : "£") + (Math.Abs(f) + 480) / 960;

    private static string Range(long lo, long hi) => Pounds(lo) == Pounds(hi) ? Pounds(lo) : $"{Pounds(lo)}–{Pounds(hi)}";

    // A future site is a date only. Never ask the sim for a quote on a method that cannot run yet.
    private int? FutureWorksYear(IRGuild.Sim.Data.BuildingType bt)
    {
        var g = _game!;
        var outputs = g.Data.Recipes[bt.Recipe].Outputs.Select(q => g.Snap.Goods[q.Good]).ToArray();
        int year = g.Snap.Year;
        int opening = outputs.Length > 0 && outputs.All(x => x.Status == GoodStatus.NotYet)
            ? outputs.Min(x => x.FromYear) : year;
        var methods = g.Snap.Technologies?.Where(t => t.BuildingType == bt.Id && !t.BackgroundOnly && !t.Obsolete).ToArray();
        if (methods is { Length: > 0 } && MethodsFor(bt.Id).Count == 0)
            opening = Math.Max(opening, methods.Min(t => t.FromYear));
        return opening > year && opening <= year + 10 ? opening : null;
    }

    // Carry only plain values across a detour. The original card may have been freed by the time
    // the player hires a manager, and another house may have built on the plot in the meantime.
    private sealed record BuildReturn(Dictionary<string, string> Methods, string Search, int Scope, int ListScroll, int DetailScroll);

    private void ResumeBuild(GameSession g, string city, string plotId, string type, BuildReturn state)
    {
        if (_game != g) return;
        if (_city != city || !_cityView.Visible) EnterCity(city);
        else SelectCity(city);
        var site = g.CitySnap(city).Plots.FirstOrDefault(p => p.Id == plotId);
        if (site != null && site.Building == null && (site.ReservedFor == null || site.ReservedFor == g.Me))
            OpenPlot(plotId, null, type, state);
    }

    private Action? _checkBuildPermission;
    private void RefreshBuildPermission() => _checkBuildPermission?.Invoke();

    /// <summary>The build list for a vacant plot: header, scrolling rows, and the Place button for the open row.</summary>
    private Control BuildListContent(PlotSnapshot plot, string plotId, string? open, BuildReturn? resume)
    {
        // Retain method choices across quote refreshes, never across construction sites.
        var methodsByType = resume?.Methods ?? new Dictionary<string, string>();
        var g = _game!;
        var content = Ui.Column(8);
        content.SizeFlagsVertical = SizeFlags.ExpandFill;
        var options = g.Data.BuildingTypes.Where(bt => g.WorksAvailable(bt)
            && g.Data.Recipes[bt.Recipe].Outputs.Any(q => g.Snap.Goods[q.Good].Status != GoodStatus.NotYet))
            .Select(t => Option(t, plot, methodsByType.GetValueOrDefault(t.Id))).ToList();
        var upcoming = g.Data.BuildingTypes.Where(bt => bt.FitsPlot(plot.Kind) && !options.Any(o => o.Type.Id == bt.Id))
            .Select(bt => (type: bt, year: FutureWorksYear(bt))).Where(x => x.year != null).OrderBy(x => x.year).ToList();
        int toBuild = options.Count(o => o.Fits && o.ResourceOk && !o.NotYet);
        options = options.OrderBy(o => o.Buildable ? (o.HasQuote ? 0 : 1) : o.NotYet && o.Fits ? 2 : 3).ThenBy(o => o.Buildable ? -o.Estimate : o.Cost).ToList();

        var list = Ui.Column(0);
        var top = Ui.Row();
        var back = new Button { Text = "‹ Works list" };
        back.FocusMode = FocusModeEnum.All;
        top.AddChild(back);
        top.AddChild(Rich.Label($"[town:{_city}]  ·  {plotId.Replace('-', ' ')}  ·  {CityView.KindName(plot.Kind)}  ·  {toBuild} fit", 15, Palette.Umber));
        content.AddChild(top);

        // Keep the controls outside the refreshed rows so typing retains focus and the caret.
        var search = new LineEdit
        {
            PlaceholderText = "Find works or output", ClearButtonEnabled = true,
            AccessibilityName = "Search by building or output", SizeFlagsHorizontal = SizeFlags.ExpandFill
        };
        search.AddThemeColorOverride("font_placeholder_color", new Color("615744"));
        search.AddThemeColorOverride("caret_color", Palette.Ink);
        var types = new OptionButton
        {
            FitToLongestItem = false, ClipText = true, AccessibilityName = "Choose a building type",
            SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 36)
        };
        foreach (var field in new Control[] { search, types }) field.AddThemeFontSizeOverride("font_size", Ui.Scale(15));
        var byName = options.OrderBy(o => o.Type.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        types.AddItem("All building types");
        types.AddItem("Fits this plot");
        types.AddSeparator();
        foreach (var o in byName) types.AddIconItem(g.Sectors.Swatch(o.Type.Sector), o.Type.Name);
        var filters = Ui.Row(search, types);
        content.AddChild(filters);
        list.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var place = new Button { SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 40) };
        place.AddThemeFontSizeOverride("font_size", Ui.Scale(16));
        place.Icon = Tex("res://assets/ui/png/icons/24/factory.png");
        place.IconAlignment = HorizontalAlignment.Center;
        foreach (var state in new[] { "normal", "hover", "pressed", "focus" })
        {
            var sb = UiTheme.Box(state == "hover" ? Palette.Soot : new Color("203f57"), new Color("c09957"), 2, 1, 12, 10);
            place.AddThemeStyleboxOverride(state, sb);
        }
        var off = new StyleBoxFlat { BgColor = Palette.InkFaint, ContentMarginTop = 8, ContentMarginBottom = 8 };
        place.AddThemeStyleboxOverride("disabled", off);
        foreach (var c in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color" }) place.AddThemeColorOverride(c, Palette.PaperLight);
        place.AddThemeColorOverride("font_disabled_color", Palette.Paper);
        var warnings = Ui.Column(4);
        Action? placeAction = null;
        place.Pressed += () => placeAction?.Invoke();

        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.ShowNever, VerticalScrollMode = ScrollContainer.ScrollMode.Reserve };
        int scope = resume?.Scope ?? 0;
        int previousScroll = resume?.ListScroll ?? 0;
        back.Pressed += () =>
        {
            open = null;
            Refill();
            scroll.SetDeferred(ScrollContainer.PropertyName.ScrollVertical, previousScroll);
        };
        void Inspect(string id)
        {
            previousScroll = scroll.ScrollVertical;
            scroll.ScrollVertical = 0;
            open = id;
            Refill();
        }
        bool Matches(BuildOption o, string query)
        {
            // A fit is physical. A lock should still teach the player what would open this works.
            if (types.Selected == 1 && (!o.Fits || !o.ResourceOk || o.NotYet)) return false;
            if (query.Length == 0 || o.Type.Name.Contains(query, StringComparison.CurrentCultureIgnoreCase)) return true;
            var method = o.Method == null ? null : g.Data.Technology?.Methods.FirstOrDefault(m => m.Id == o.Method);
            return g.Data.Recipes[method?.Recipe ?? o.Type.Recipe].Outputs.Any(q =>
                g.Data.Goods[q.Good].Name.Contains(query, StringComparison.CurrentCultureIgnoreCase));
        }
        types.Select(scope);
        search.Text = resume?.Search ?? "";
        search.TextChanged += _ => { scroll.ScrollVertical = 0; Fill(); };
        types.ItemSelected += index =>
        {
            if (index >= 3)
            {
                // A named type jumps straight to its preview. Back restores the previous list.
                types.Select(scope);
                Inspect(byName[(int)index - 3].Type.Id);
                return;
            }
            scope = (int)index;
            scroll.ScrollVertical = 0;
            Fill();
        };
        void Fill()
        {
            Ui.Clear(list);
            Ui.Clear(warnings);
            _cityView.SetPreview(null, null);
            back.Visible = open != null && options.Any(o => o.Type.Id == open);
            filters.Visible = !back.Visible;
            string query = search.Text.Trim();
            place.Visible = false;
            placeAction = null;
            if (!back.Visible)
            {
                bool FutureMatches(IRGuild.Sim.Data.BuildingType type) => types.Selected != 1 &&
                    (query.Length == 0 || type.Name.Contains(query, StringComparison.CurrentCultureIgnoreCase)
                        || g.Data.Recipes[type.Recipe].Outputs.Any(q => g.Data.Goods[q.Good].Name.Contains(query, StringComparison.CurrentCultureIgnoreCase)));
                var entries = options.Where(o => Matches(o, query)).Select(o => (type: o.Type, option: (BuildOption?)o, year: (int?)null))
                    .Concat(upcoming.Where(x => FutureMatches(x.type)).Select(x => (type: x.type, option: (BuildOption?)null, year: x.year)));
                foreach (var (rows, entry) in g.Sectors.Buildings(list, "build", entries, x => x.type))
                {
                    if (entry.option is { } available)
                    {
                        rows.AddChild(BuildRow(available, () => Inspect(available.Type.Id)));
                        continue;
                    }
                    var (type, _, year) = entry;
                    var icon = new TextureRect { Texture = CityView.Icon(type.Id), CustomMinimumSize = new Vector2(40, 36),
                        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                        Modulate = new Color(1, 1, 1, .5f) };
                    var muted = new PanelContainer();
                    muted.AddThemeStyleboxOverride("panel", Folio.RowBox(false));
                    muted.AddChild(Ui.Row(icon, Ui.Label(type.Name, 17, UiTheme.InkSoft, true), TierMark(type.Tier), Ui.Label($"from {year}", 15, UiTheme.InkSoft)));
                    rows.AddChild(muted);
                }
            }
            else if (options.FirstOrDefault(x => x.Type.Id == open) is { } o)
            {
                string id = o.Type.Id, city = _city;
                Action SaveReturn()
                {
                    var state = new BuildReturn(new(methodsByType), search.Text, scope, previousScroll, scroll.ScrollVertical);
                    return () => ResumeBuild(g, city, plotId, id, state);
                }
                list.AddChild(BuildFolio(o, plot, warnings, Refill, method => { methodsByType[id] = method; Refill(); }, SaveReturn));
                if (o.Fits) _cityView.SetPreview(plotId, o.Type.Id);
                place.Visible = true;
                place.Text = $"Build {o.Type.Name}   {Ui.Money(o.Cost)}";
                place.Disabled = !o.Buildable || !o.Affordable;
                place.TooltipText = !o.Fits ? "Needs another kind of plot" : !o.ResourceOk ? "The resource it needs isn't found here"
                    : o.NotYet ? "No method for it is known yet" : o.Gate is { Ok: false } denied ? denied.Reason ?? "Experience required" : !o.Affordable ? "More than your cash plus credit line" : "Build only. Supply plans are separate.";
                placeAction = () =>
                {
                    if (g.BuildGate(id)?.Ok == false) { Refill(); return; }
                    g.Do(new BuildCommand(g.Tick, g.Me, city, id, plotId, o.Method));
                    if (g.Net != null || g.CitySnap(city).Plots.Any(p => p.Id == plotId && p.Building != null))
                        ShowCardTabs();
                    else Refill();
                };
            }
            if (!back.Visible && list.GetChildCount() == 0)
                list.AddChild(Ui.Italic("No matching works. Clear the search or choose another type.", 15, Palette.InkSoft, true));
        }
        void Refill()
        {
            options = options.Select(o => Option(o.Type, plot, methodsByType.GetValueOrDefault(o.Type.Id))).ToList()
                .OrderBy(o => o.Buildable ? (o.HasQuote ? 0 : 1) : o.NotYet && o.Fits ? 2 : 3).ThenBy(o => o.Buildable ? -o.Estimate : o.Cost).ToList();
            Fill();
        }
        void UpdatePermission()
        {
            if (!content.IsVisibleInTree() || _game != g || _buildSite is not { } site || site.City != _city || site.Plot != plotId) return;
            if (!options.Any(o => o.Gate != g.BuildGate(o.Type.Id))) return;
            int retained = scroll.ScrollVertical;
            Refill();
            scroll.SetDeferred(ScrollContainer.PropertyName.ScrollVertical, retained);
        }
        _checkBuildPermission = UpdatePermission;
        content.TreeExiting += () => { if (_checkBuildPermission == UpdatePermission) _checkBuildPermission = null; };
        Fill();
        var inner = Ui.Pad(list, 0);
        inner.AddThemeConstantOverride("margin_right", 12); // clear of the scrollbar
        inner.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        scroll.AddChild(inner);
        content.AddChild(scroll);
        content.AddChild(warnings);
        content.AddChild(place);
        if (resume != null) scroll.SetDeferred(ScrollContainer.PropertyName.ScrollVertical, resume.DetailScroll);
        return content;
    }

    private Control BuildRow(BuildOption o, Action toggle)
    {
        var g = _game!;
        var card = new PanelContainer();
        card.AddThemeStyleboxOverride("panel", Folio.RowBox(false));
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
        var name = Ui.Label(o.Type.Name, 18, o.Buildable ? UiTheme.Ink : UiTheme.InkSoft, true);
        names.AddChild(name);
        var (vt, vc) = !o.Fits ? ("▨ other plot", Palette.InkFaint)
            : !o.ResourceOk ? ("▨ no " + g.Data.Goods[o.Type.RequiresResource].Name.ToLowerInvariant() + " here", Palette.InkFaint)
            : o.NotYet ? ("◌ not yet available", Palette.InkFaint)
            : o.Gate is { Ok: false } ? ("Experience required", UiTheme.InkSoft)
            : o.NoBuyer != null ? ($"Warning · No local buyers for {o.NoBuyer.ToLowerInvariant()}", Palette.Umber)
            : o.Missing.Length > 0 ? ("Warning · Supply needed", Palette.Umber)
            : !o.Affordable ? ("Above credit limit", Palette.Umber)
            : !o.HasQuote ? ("Check supply", Palette.Umber)
            : o.Estimate <= 0 ? ("Loss at full output", Palette.Umber)
            : ("At full output", Palette.Prussian);
        var verdict = Ui.Label(vt, 13, vc, true);
        if (o.Gate is { Ok: false } gate)
        {
            string reason = gate.Reason ?? "Experience required";
            head.TooltipText = reason;
            head.AccessibilityName = $"{o.Type.Name} · {reason}";
            foreach (var item in new Control[] { name, verdict, icon })
            {
                item.TooltipText = reason;
                item.MouseFilter = MouseFilterEnum.Pass;
            }
            names.AddChild(Ui.Row(ExperienceLock(reason), verdict));
        }
        else names.AddChild(verdict);
        if (o.Buildable && o.Missing != "")
        {
            var miss = Rich.Label("▲ " + o.Missing, 14, Palette.Umber);
            Tips.Attach(miss, "No market here for these inputs. The estimate prices them delivered with [term:carriage]; set up a route or your own supply.");
            names.AddChild(miss);
        }
        head.AddChild(names);
        head.AddChild(TierMark(o.Type.Tier));

        Control Fig(string label, Control value, float w)
        {
            var c = Ui.Column(0);
            c.CustomMinimumSize = new Vector2(w, 0);
            c.SizeFlagsHorizontal = SizeFlags.Fill;
            c.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            c.AddChild(Ui.Caps(label, 12));
            c.AddChild(value);
            return c;
        }
        var costL = Ui.Label(Ui.Money(o.Cost), 18, o.Affordable ? UiTheme.Ink : UiTheme.Bad);
        if (!o.Affordable) { costL.TooltipText = "More than your cash plus credit line"; costL.MouseFilter = MouseFilterEnum.Pass; }
        head.AddChild(Fig("Cost", costL, 82));
        var prof = Ui.Column(2);
        if (o.Buildable && o.HasQuote)
        {
            var pl = Ui.Label(Range(o.Low, o.High), 17, Palette.Prussian);
            pl.TooltipText = $"Today {(o.Estimate < 0 ? "−" : "+")}{Ui.Money(Math.Abs(o.Estimate))} a month. Repriced over {o.Samples} available local price observations, up to 12 months.";
            pl.MouseFilter = MouseFilterEnum.Pass;
            prof.AddChild(pl);
            double top = Math.Max(1, Math.Max(Math.Abs(o.Low), Math.Abs(o.High)) * 1.25);
            prof.AddChild(new RangeBar(Math.Min(0, o.Low * 1.25), top, o.Low, o.High, o.Estimate, 96));
        }
        else prof.AddChild(Ui.Label("–", 16, UiTheme.InkSoft));
        head.AddChild(Fig("Profit / mo", prof, 112));
        double pb = PaybackYears(o.Cost, o.Estimate);
        head.AddChild(Fig("Payback", Ui.Label(o.Buildable && o.HasQuote && o.Estimate > 0 ? Years(pb) + " yr" : "–", 18, o.Buildable ? UiTheme.Ink : UiTheme.InkSoft), 50));
        head.AddChild(Ui.Label("›", 20, UiTheme.InkSoft));
        head.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) toggle(); };
        col.AddChild(head);

        head.FocusMode = FocusModeEnum.All;
        head.GuiInput += e =>
        {
            if (e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Enter or Key.KpEnter })
            {
                head.AcceptEvent();
                toggle();
            }
        };
        return card;
    }

    private Control BuildFolio(BuildOption o, PlotSnapshot plot, VBoxContainer warnings, Action refill, Action<string> chooseMethod, Func<Action> saveReturn)
    {
        var g = _game!;
        var d = g.Data;
        string city = _city;
        var methods = MethodsFor(o.Type.Id);
        var method = d.Technology?.Methods.FirstOrDefault(m => m.Id == o.Method);
        var recipe = d.Recipes[method?.Recipe ?? o.Type.Recipe];
        long capacity = method?.BatchesPerLevel ?? o.Type.BatchesPerMonth;
        long firstTick = g.Tick + (GameClock.DaysPerWeek - GameClock.DayOfWeek(g.Tick)) % GameClock.DaysPerWeek;
        int week = GameClock.WeekOfMonth(firstTick);
        long first = GameClock.Slice(capacity, week, GameClock.WeeksPerMonth);
        // A slow works may run only one or two batches a month. Quote the first actual
        // production week so a zero slice cannot claim the empty warehouse covers the inputs.
        int wait = 0;
        while (first == 0 && capacity > 0 && wait < GameClock.WeeksPerMonth - 1)
        {
            week = (week + 1) % GameClock.WeeksPerMonth;
            wait++;
            first = GameClock.Slice(capacity, week, GameClock.WeeksPerMonth);
        }
        string period = wait == 0 ? "First week" : $"First batch · week {wait + 1}";
        long after = g.Player.Cash - o.Cost;
        long wageLevel = g.Snap.Wages?.Towns.FirstOrDefault(t => t.City == city)?.LevelPermille ?? 1000;
        long salary = o.Gate?.UsesExpert is long expertId
            ? g.Experience?.Experts.FirstOrDefault(e => e.Id == expertId)?.SalaryPerMonthFarthings ?? 0 : 0;
        long payroll = o.Wages * wageLevel / 1000 + salary;
        long licence = o.Tech is { } tech && tech.PatentUntilYear > g.Snap.Year ? tech.LicencePerBatch : 0;
        long running = (method?.ConversionPerBatch ?? recipe.ConversionCostFarthings) + licence;
        long weekCost = running * first;
        for (int offset = 0; offset <= wait; offset++)
        {
            int part = (week + GameClock.WeeksPerMonth - offset) % GameClock.WeeksPerMonth;
            weekCost += GameClock.Slice(payroll - salary, part, GameClock.WeeksPerMonth)
                      + GameClock.Slice(salary, part, GameClock.WeeksPerMonth);
        }
        bool quote = o.Buildable && o.HasQuote;

        var paper = Ui.Column(8);
        var name = Ui.Label(o.Type.Name, 24, Palette.Ink, true);
        Ui.UseDisplayFont(name);
        bool showGate = o.Gate is { } gate && (!gate.Ok || gate.Tier == 3 || gate.Via is "related" or "expert");
        var title = showGate ? Ui.Row(name) : Ui.Row(TierMark(o.Type.Tier), name);
        if (methods.Count > 1)
        {
            var pick = new OptionButton { FitToLongestItem = false, ClipText = true,
                CustomMinimumSize = new Vector2(242, 38), TooltipText = "Choose a production method. Costs, capacity and inputs change with the method." };
            for (int i = 0; i < methods.Count; i++)
            {
                pick.AddItem(methods[i].Name);
                if (methods[i].Id == o.Method) pick.Selected = i;
            }
            pick.ItemSelected += i => chooseMethod(methods[(int)i].Id);
            title.AddChild(pick);
        }
        else if (o.Tech is { } single)
            title.AddChild(Rich.Label($"[method:{single.Id}|{single.Name}]", 15, Palette.Prussian));
        paper.AddChild(title);
        paper.AddChild(Ui.Rule());

        var summary = Ui.Row();
        summary.AddThemeConstantOverride("separation", 16);
        var art = Ui.Column(3);
        art.SizeFlagsHorizontal = SizeFlags.Fill;
        art.CustomMinimumSize = new Vector2(208, 0);
        art.AddChild(new TextureRect { Texture = CityView.Icon(o.Type.Id), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, CustomMinimumSize = new Vector2(0, 134),
            TooltipText = "~arts:" + o.Type.Id, MouseFilter = MouseFilterEnum.Pass });
        summary.AddChild(art);

        var figures = Ui.Column(6);
        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", 12);
        grid.AddThemeConstantOverride("v_separation", 7);
        grid.AddChild(NumberCell("Build cost", Ui.Money(o.Cost), "Charged once on construction.", o.Affordable ? UiTheme.Ink : UiTheme.Bad));
        grid.AddChild(NumberCell("Cash left", Ui.Money(after), $"After construction, before operations. Credit limit {Ui.Money(g.Player.CreditLimit)}."));
        grid.AddChild(NumberCell("Monthly profit", quote ? Range(o.Low, o.High) : "—",
            quote ? $"Estimate at current prices: {Ui.Money(o.Estimate)}." : "A return cannot be quoted here.", Palette.Prussian));
        grid.AddChild(NumberCell("Payback", quote && o.Estimate > 0 ? Years(PaybackYears(o.Cost, o.Estimate)) + " years" : "—",
            "Build cost divided by estimated earnings at current prices."));
        figures.AddChild(grid);
        var evidence = Ui.Column(5);
        var explain = new Button { Text = "How estimated  ▸", Flat = true };
        explain.AddThemeColorOverride("font_color", Palette.Prussian);
        explain.Pressed += () =>
        {
            evidence.Visible = !evidence.Visible;
            explain.Text = evidence.Visible ? "How estimated  ▾" : "How estimated  ▸";
        };
        figures.AddChild(Ui.Row(Ui.Italic(o.NoBuyer != null ? "No local sale price" : "At full output and sales", 14, Palette.InkSoft, true), explain));
        summary.AddChild(figures);
        paper.AddChild(summary);
        paper.AddChild(evidence);
        evidence.Visible = false;
        evidence.AddChild(Ui.Label($"Monthly wages ≈ {Ui.Money(payroll)}  ·  Running costs {Ui.Money(running * capacity)}"
            + (licence > 0 ? $" including {Ui.Money(licence * capacity)} licence." : "."), 14, Palette.Ink, true));
        if (quote)
        {
            evidence.AddChild(Ui.Label($"Today {Ui.Money(o.Estimate)} a month at full staffing, including the spread and local price impact. "
                + (o.Samples > 1 ? $"Range uses {o.Samples} monthly prices with other costs held fixed." : "No earlier local prices for comparison."), 14, Palette.InkSoft, true));
            if (o.Missing.Length > 0)
                evidence.AddChild(Rich.Label($"Delivered input premium {Ui.Money(o.FreightAdjustment)} a month above reference prices · {o.Missing}", 14));
        }
        else if (o.Missing.Length > 0) evidence.AddChild(Rich.Label(o.Missing, 14));
        evidence.AddChild(Ui.Italic("Assumes all goods sell. Delayed sales, manager costs and interruptions can reduce returns.", 14, Palette.InkSoft, true));
        evidence.AddChild(Rich.Label($"[arts:{o.Type.Id}|History and methods] in the Compendium", 14));

        void Warn(string reason) => paper.AddChild(Ui.Label(reason, 15, Palette.Umber, true));
        if (!o.Fits) Warn($"Needs a {string.Join(" or ", o.Type.PlotKinds.Select(CityView.KindName))} plot. This is a {CityView.KindName(plot.Kind)} plot.");
        if (!o.ResourceOk) Warn($"No local {d.Goods[o.Type.RequiresResource].Name.ToLowerInvariant()}.");
        if (o.NotYet) Warn("No production method is available yet.");
        if (showGate) paper.AddChild(BuildRequirement(g, city, o.Gate!, saveReturn));
        if (!o.Affordable) Warn($"Construction exceeds available credit by {Ui.Money(-after - g.Player.CreditLimit)}.");
        if (!o.Buildable) return paper;

        string Qty(IRGuild.Sim.Data.GoodQty q)
        {
            var good = d.Goods[q.Good];
            return $"{Ui.Qty(q.Quantity * first)} {good.Unit} [good:{good.Id}]";
        }
        string made = string.Join(" + ", recipe.Outputs.Select(Qty));
        string used = string.Join(" + ", recipe.Inputs.Select(Qty));
        paper.AddChild(Rich.Label($"[b]{period}[/b]   " + (used.Length > 0 ? used + "   →   " : "") + made, 15));
        var risks = new List<string>();
        foreach (var q in recipe.Outputs)
        {
            var good = d.Goods[q.Good];
            var market = g.Market(city, good.Id);
            if (market.Status != GoodStatus.Active)
            {
                var nameOut = good.Name.ToLowerInvariant();
                warnings.AddChild(WarningSlip(new($"No local buyers for {nameOut}",
                    HasOutlet(city, q.Good) ? $"Check that your existing routes or works can take the extra {nameOut}."
                        : $"Output stays in {g.City(city).Name} until you ship it or use it here. Wages still accrue.",
                    "Plan route", () => PlanOutlet(city, good.Id, capacity * q.Quantity, refill))));
            }
            else if (market.OnOfferTotal > 0 && market.OnOfferTotal > market.AbsorptionPerWeek * GameClock.WeeksPerMonth)
                risks.Add($"{good.Name} sales are slow. {Ui.Qty(market.OnOfferTotal)} {good.Unit} on offer across town, about {Ui.Qty(market.AbsorptionPerWeek)} {good.Unit} taken per week.");
            else if (g.Tick >= GameClock.DaysPerWeek * GameClock.WeeksPerMonth && market.AbsorptionPerWeek > 0
                     && q.Quantity * capacity > market.AbsorptionPerWeek * GameClock.WeeksPerMonth)
                risks.Add($"Full {good.Name.ToLowerInvariant()} output exceeds the town’s current buying rate. Plan another outlet.");
        }
        bool import = false;
        foreach (var q in recipe.Inputs)
        {
            var good = d.Goods[q.Good];
            var market = g.Market(city, good.Id);
            long needed = q.Quantity * first;
            long held = g.Holding(city, good.Id);
            long gap = Math.Max(0, needed - held);
            long local = market.Status == GoodStatus.Active ? Math.Min(gap, Math.Max(0, market.Stock)) : 0;
            long shortfall = gap - local;
            long price = local > 0 ? g.Sim.QuoteBuy(city, good.Id, local) : 0;
            weekCost += price;
            import |= shortfall > 0;
            if (shortfall > 0)
                risks.Add((market.Status != GoodStatus.Active ? $"No local market for {good.Name.ToLowerInvariant()}. " : "") + $"You need another {Ui.Qty(shortfall)} {good.Unit} of {good.Name.ToLowerInvariant()} for the first production run. Arrange supply or production will be limited.");
            else if (market.Status != GoodStatus.Active && needed > 0)
                risks.Add($"No local supply of {good.Name.ToLowerInvariant()}. Replace the stock you use before it runs out.");
            var strip = new PanelContainer();
            strip.AddThemeStyleboxOverride("panel", UiTheme.Box(shortfall > 0 ? Palette.PaperDeep : Palette.PaperLight,
                shortfall > 0 ? Palette.Gilt : Palette.PaperEdge, 1, 0, 12, 7));
            var supply = Ui.Row();
            var info = Ui.Column(2);
            string status = gap == 0 ? "In store" : shortfall > 0 ? $"{Ui.Qty(shortfall)} {good.Unit} short" :
                $"Buy {Ui.Qty(local)} {good.Unit} locally ≈ {Ui.Money(price)}";
            info.AddChild(Rich.Label($"[good:{good.Id}|{good.Name}]  ·  {status}", 15));
            var detail = market.Status == GoodStatus.Active ? $"{Ui.Qty(market.Stock)} {good.Unit} on the market" : "no local market";
            info.AddChild(Ui.Label($"{Ui.Qty(held)} {good.Unit} in store · {detail}", 13, Palette.InkSoft, true));
            supply.AddChild(info);
            if (gap > 0)
            {
                // The route editor takes a recurring monthly target. Its first
                // departure is one weekly share, not the whole amount.
                long weekly = shortfall > 0 ? shortfall : gap;
                long monthly = Math.Min(weekly * GameClock.WeeksPerMonth, q.Quantity * capacity);
                info.AddChild(Ui.Label($"Route draft · {Ui.Qty(monthly)} {good.Unit}/month in weekly loads", 13, Palette.Prussian, true));
                var plan = Ui.Button("Plan supply  ›", () => OpenRoutePlanner(null, city, good.Id, refill, monthly),
                    $"Allow {Ui.Qty(monthly)} {good.Unit} per month for your warehouse in {g.City(city).Name}. Choose a source and check travel time. No order is placed here.");
                plan.FocusMode = FocusModeEnum.All;
                supply.AddChild(plan);
            }
            strip.AddChild(supply);
            paper.AddChild(strip);
        }
        long headroom = after + g.Player.CreditLimit;
        if (o.Affordable && weekCost > headroom)
            risks.Add($"Costs through the first production run exceed remaining cash and credit by about {Ui.Money(weekCost - headroom)}" + (import ? " before imports." : "."));
        if (risks.Count > 0)
            warnings.AddChild(WarningSlip(new("Before you build", string.Join(" ", risks))));
        if (o.NoBuyer == null)
            paper.AddChild(Ui.Italic("Spare output goes on offer weekly. Cash arrives only when buyers take it.", 14, Palette.InkSoft, true));
        return paper;
    }

    private static TextureRect ExperienceLock(string reason) => new()
    {
        Texture = Tex("res://assets/ui/png/icons/24/lock.png"),
        CustomMinimumSize = new Vector2(20, 20),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        SizeFlagsVertical = SizeFlags.ShrinkCenter,
        MouseFilter = MouseFilterEnum.Pass,
        TooltipText = reason
    };

    private Control BuildRequirement(GameSession g, string city, BuildGateSnapshot gate, Func<Action> saveReturn)
    {
        static string Skill(long value) => (value / 1000m).ToString("0.00", CultureInfo.InvariantCulture);
        static Label Figure(string text) => Ui.Label(text, 16, Palette.Ink);
        var xp = g.Experience!;
        var trade = xp.Industries.First(i => i.Id == gate.Industry);
        var expert = xp.Experts.FirstOrDefault(e => e.Id == gate.UsesExpert);
        bool needsManager = !gate.Ok && gate.Tier == 3 && gate.HavePermille >= gate.NeedPermille;
        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", UiTheme.Box(Palette.PaperLight, Palette.PaperEdge, 1, 0, 16, 12));
        var body = Ui.Column(8);
        panel.AddChild(body);
        var heading = Ui.Label(trade.Name, 21, UiTheme.Ink, true);
        Ui.UseDisplayFont(heading);
        var header = Ui.Row(TierMark(gate.Tier), heading);
        if (!gate.Ok)
        {
            string reason = gate.Reason ?? "Experience required";
            var lockText = Ui.Label(needsManager ? "Manager required" : "Experience required", 15, UiTheme.InkSoft);
            header.AddChild(ExperienceLock(reason));
            header.AddChild(lockText);
            foreach (var part in new Control[] { heading, lockText, panel })
            {
                part.TooltipText = reason;
                part.MouseFilter = MouseFilterEnum.Pass;
            }
        }
        else if (expert != null) header.AddChild(Ui.Label("Manager available", 15, Palette.Prussian));
        body.AddChild(header);
        body.AddChild(Ui.Row(Ui.Label("Family know-how", 15, Palette.Ink, true),
            Figure($"{Skill(gate.HavePermille)} / {Skill(gate.NeedPermille)}")));
        if (gate.NeedPermille > 0)
        {
            var bar = KnowBar(trade.OwnPermille, gate.SpilloverPermille, gate.NeedPermille);
            if (!gate.Ok && gate.Reason != null) { bar.TooltipText = gate.Reason; bar.MouseFilter = MouseFilterEnum.Pass; }
            body.AddChild(bar);
            var marks = Ui.Row();
            marks.AddChild(Ui.Label("I  Workshop", 12, UiTheme.InkSoft, true));
            if (gate.Tier == 3)
            {
                var threshold = g.Data.Dynasty!.File.KnowHow.TierThresholds[1];
                var mid = Ui.Label("II  " + threshold.ToString("0.00", CultureInfo.InvariantCulture), 12, UiTheme.InkSoft, true);
                mid.HorizontalAlignment = HorizontalAlignment.Center;
                marks.AddChild(mid);
            }
            var end = Ui.Label((gate.Tier == 3 ? "III  " : "II  ") + Skill(gate.NeedPermille), 12, UiTheme.InkSoft, true);
            end.HorizontalAlignment = HorizontalAlignment.Right;
            marks.AddChild(end);
            body.AddChild(marks);
        }
        if (gate.SpilloverPermille > 0)
        {
            var source = xp.Industries.FirstOrDefault(i => i.Id == trade.SpilloverFrom)?.Name ?? "related trades";
            body.AddChild(Ui.Label($"{Skill(trade.OwnPermille)} in the trade  ·  +{Skill(gate.SpilloverPermille)} from {source}", 13, UiTheme.InkSoft, true));
        }
        if (gate.Tier == 3)
        {
            body.AddChild(Ui.Rule());
            body.AddChild(Ui.Row(Ui.Label("Family managers · tier III", 15, Palette.Ink, true),
                Figure($"{gate.TopTierUsed} of {gate.TopTierSlots} in use")));
            int waiting = xp.Experts.Count(e => e.Industry == gate.Industry && e.Building == null && e.KnowHowPermille >= gate.NeedPermille);
            if (waiting > 0) body.AddChild(Ui.Label(waiting == 1 ? "1 qualified hire waiting" : $"{waiting} qualified hires waiting", 13, UiTheme.InkSoft));
        }
        if (gate.Via == "expert")
            body.AddChild(Ui.Label("Your hired manager will run it" +
                (expert != null ? $"  ·  {Ui.Money(expert.SalaryPerMonthFarthings)} / month" : ""), 15, Palette.Prussian, true));
        else if (gate.Via == "related")
            body.AddChild(Ui.Label("Opened by related experience", 15, Palette.Prussian));
        else if (!gate.Ok)
            body.AddChild(Ui.Label(needsManager
                ? "All qualified family managers are in charge of other works. Hire a manager to run this one."
                : $"Run simpler works in this trade, or hire a manager with at least {Skill(gate.NeedPermille)} know-how.",
                15, UiTheme.Ink, true));

        var actions = new HFlowContainer();
        if (!gate.Ok || gate.Via == "expert")
        {
            var hire = gate.Ok
                ? Ui.Button("Your managers ›", OpenManagers)
                : Ui.Button("Hire a manager ›", () => OpenHiring(city, gate.BuildingType, saveReturn()));
            hire.FocusMode = FocusModeEnum.All;
            foreach (var state in new[] { "normal", "hover", "pressed" })
            {
                hire.AddThemeStyleboxOverride(state, UiTheme.Box(state == "hover" ? Palette.Soot : Palette.Prussian, Palette.Soot, 1, 0, 11, 5));
                hire.AddThemeColorOverride("font_" + (state == "normal" ? "" : state + "_") + "color", Palette.PaperLight);
            }
            hire.AddThemeColorOverride("font_focus_color", Palette.PaperLight);
            actions.AddChild(hire);
        }
        var family = Ui.Button("Family know-how ›", () => OpenKnowHow(gate.Industry, saveReturn()));
        family.FocusMode = FocusModeEnum.All;
        actions.AddChild(family);
        body.AddChild(actions);
        return panel;
    }

    /// <summary>A labelled figure (value in rich markup); what used to be its italic subline is now its tooltip.</summary>
    private static Control NumberCell(string label, string value, string? tip, Color? color = null)
    {
        var c = Ui.Column(1);
        c.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        c.CustomMinimumSize = new Vector2(136, 0);
        c.AddChild(Ui.Caps(label, 12));
        var v = Rich.Label(value, 18, color ?? UiTheme.Ink);
        c.AddChild(v);
        c.AddChild(new HSeparator());
        if (tip != null) Tips.Attach(c, tip);
        return c;
    }
}

