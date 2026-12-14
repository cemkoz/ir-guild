using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using S = IRGuild.Client.ArtsData.State;

namespace IRGuild.Client;

/// <summary>Compendium › Arts: building families on the left; the selected family's lineage across the four eras,
/// "how the works change" elevations, and the selected method's folio on the right (ui-compendium-spec.md §3).</summary>
public partial class ArtsPage : HBoxContainer
{
    private static string _family = "spinning";
    private static string? _method;
    private static string _group = "All";

    private readonly GameSession? _game;
    private readonly CompendiumBook _book;
    private readonly ArtsData _data = ArtsData.Load();
    private readonly int _year;
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public ArtsPage(GameSession? game, string? target, CompendiumBook book)
    {
        _game = game;
        _book = book;
        _year = game?.Snap.Year ?? 1770;
        ArtsData.SyncFromSim(game?.Snap);
        if (target != null)
        {
            if (_data.Families.Any(f => f.Id == target)) { _family = target; _method = null; }
            else if (_data.Get(target) is { } m) { _family = m.Family; _method = m.Id; }
            else if (_data.Families.FirstOrDefault(f => f.SimTypes.Contains(target)) is { } bf) { _family = bf.Id; _method = null; }
        }
        AddThemeConstantOverride("separation", 28);
        Rebuild();
    }

    private void Rebuild()
    {
        Ui.Clear(this);
        if (_data.Methods.Count == 0) { AddChild(Ui.Label("The technology register is missing (assets/compendium/arts.json).", 16, UiTheme.Bad)); return; }
        AddChild(FamilyColumn());
        AddChild(LineageColumn());
    }

    // ───────── left: families ─────────

    private int YourWorks(ArtsData.Family f) =>
        _game == null ? 0 : _game.Snap.Buildings.Count(b => b.Firm == _game.Me && f.SimTypes.Contains(b.Type));

    private Control FamilyColumn()
    {
        var col = new VBoxContainer { CustomMinimumSize = new Vector2(370, 0) };
        col.AddThemeConstantOverride("separation", 10);
        var head = new HBoxContainer();
        var h = CompendiumBook.SectionHead("Families of works");
        h.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        head.AddChild(h);
        var groups = new[] { "All", "Textiles", "Metals", "Fuel", "Transport", "Other" };
        var pick = new OptionButton { FocusMode = FocusModeEnum.None, TooltipText = "Show one group of trades" };
        foreach (var g in groups) pick.AddItem(g == "All" ? "All trades" : g);
        pick.Selected = Array.IndexOf(groups, _group);
        pick.ItemSelected += i =>
        {
            _group = groups[i];
            if (_group != "All" && _data.Families.First(f => f.Id == _family).Group != _group)
            { _family = _data.Families.First(f => f.Group == _group).Id; _method = null; }
            Rebuild();
        };
        head.AddChild(pick);
        col.AddChild(head);
        var list = Ui.Column(10);
        var guide = _game?.Sectors ?? SectorGuide.Active;
        var families = _data.Families.Where(f => _group == "All" || f.Group == _group);
        foreach (var group in guide.Groups(families, f => guide.FamilySector(f, _data)))
        {
            var rows = guide.Section(list, "compendium-works", group.Key, group.Count());
            if (group.Key == "") rows.AddChild(Ui.Caps("Other trades", 12));
            foreach (var f in group) rows.AddChild(FamilyCard(f, group.Key));
        }
        var scroll = Ui.Scroll(list);
        scroll.HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled;
        col.AddChild(scroll);
        return col;
    }

    private Control FamilyCard(ArtsData.Family f, string sector)
    {
        var methods = _data.InFamily(f.Id).ToList();
        var known = methods.Where(m => ArtsData.StateOf(m, _year) == S.Available).ToList();
        var next = methods.FirstOrDefault(m => ArtsData.StateOf(m, _year) is S.Expected or S.Rumoured);
        bool recent = known.Any(m => m.SortYear > _year - 10 && m.SortYear >= 1770);
        int works = YourWorks(f);
        bool sel = f.Id == _family;

        var card = new PanelContainer { MouseFilter = MouseFilterEnum.Stop, MouseDefaultCursorShape = CursorShape.PointingHand };
        var sb = UiTheme.Box(sel ? Palette.PaperLight : new Color(Palette.PaperLight, 0.55f), sel ? Palette.Ink : Palette.PaperEdge, 1, 2, 16, 12);
        if (sel) sb.BorderWidthLeft = 5;
        if (sel) sb.BorderColor = Palette.Ink;
        card.AddThemeStyleboxOverride("panel", sb);
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 14);
        var newest = known.LastOrDefault() ?? methods[0];
        row.AddChild(CompendiumBook.Picture(SectorGuide.Active.Badge(sector, CompendiumBook.BuildingArt(newest.Art)), 64, 48));
        var c = Ui.Column(4);
        var top = new HBoxContainer();
        var name = Ui.Label(f.Name, 19);
        name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        top.AddChild(name);
        var (chip, chipCol) = recent ? ("◆ NEW METHOD AVAILABLE", Palette.Gamboge.Darkened(0.25f))
            : next is { } n && ArtsData.StateOf(n, _year) == S.Expected ? ("○ CHANGE COMING", Palette.Prussian)
            : ("● SETTLED", Palette.Verdigris);
        top.AddChild(Ui.Label(chip, 11, chipCol));
        c.AddChild(top);
        c.AddChild(CompendiumBook.Italic("Best known: " + Short(newest.Name), 13, UiTheme.InkSoft));
        var figs = new HBoxContainer();
        figs.AddThemeConstantOverride("separation", 26);
        figs.AddChild(CompendiumBook.Figure("Known", $"{known.Count} of {methods.Count}"));
        figs.AddChild(CompendiumBook.Figure(works > 0 ? "Your works" : "Next",
            works > 0 ? works.ToString(Inv) : next == null ? "None known" : ArtsData.DateText(next, ArtsData.StateOf(next, _year))));
        c.AddChild(figs);
        row.AddChild(c);
        card.AddChild(row);
        card.GuiInput += e =>
        {
            if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) { _family = f.Id; _method = null; Rebuild(); }
        };
        return card;
    }

    // ───────── right: filter, evolution strip, lineage, folio ─────────

    private Control LineageColumn()
    {
        var methods = _data.InFamily(_family).ToList();
        var selected = (_method != null ? methods.FirstOrDefault(m => m.Id == _method) : null)
            ?? methods.LastOrDefault(m => ArtsData.StateOf(m, _year) == S.Available) ?? methods[0];

        var col = Ui.Column(14);
        col.SizeFlagsHorizontal = SizeFlags.ExpandFill;

        var filter = new HBoxContainer();
        filter.AddChild(CompendiumBook.SectionHead("How the works change", "same family, successive methods"));
        col.AddChild(filter);
        col.AddChild(EvolutionStrip(methods));
        col.AddChild(CompendiumBook.SectionHead("Lineage", "left to right in time · click a method"));
        col.AddChild(LineageStrip(methods, selected));
        var folio = MethodFolio(selected, methods);
        folio.SizeFlagsVertical = SizeFlags.ExpandFill;
        col.AddChild(folio);
        return col;
    }

    private Control EvolutionStrip(List<ArtsData.Method> methods)
    {
        // One card per distinct elevation, in order of first appearance; at most four.
        var arts = new List<ArtsData.Method>();
        foreach (var m in methods)
            if (arts.All(a => a.Art != m.Art)) arts.Add(m);
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 12);
        int i = 0;
        foreach (var m in arts.Take(3).ToList())
        {
            if (i++ > 0) { var arrow = Ui.Label("→", 22, UiTheme.InkSoft); arrow.SizeFlagsVertical = SizeFlags.ShrinkCenter; row.AddChild(arrow); }
            var st = ArtsData.StateOf(m, _year);
            var card = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            var sb = UiTheme.Box(Palette.PaperLight, st == S.Available ? Palette.Ink : Palette.PaperEdge, 1, 2, 12, 8);
            card.AddThemeStyleboxOverride("panel", sb);
            var h = new HBoxContainer();
            h.AddThemeConstantOverride("separation", 12);
            h.AddChild(CompendiumBook.Picture(st == S.Unknown ? null : CompendiumBook.BuildingArt(m.Art), 84, 58, st == S.Available ? 1f : 0.4f));
            var c = Ui.Column(0);
            c.AddChild(Ui.Label(ArtsData.Eras[ArtsData.EraOf(m)].Name.ToUpperInvariant(), 11, UiTheme.InkSoft));
            if (st == S.Unknown)
            {
                c.AddChild(Ui.Label("Unknown works", 16, UiTheme.InkSoft));
                c.AddChild(CompendiumBook.Italic("Revealed later", 13, UiTheme.InkSoft));
            }
            else
            {
                c.AddChild(Ui.Label(Short(m.Name), 16, st == S.Available ? UiTheme.Ink : UiTheme.InkSoft, true));
                c.AddChild(CompendiumBook.Italic(ArtsData.DateText(m, st) + (st == S.Available ? "" : " · " + st.ToString().ToLowerInvariant()), 13, UiTheme.InkSoft));
            }
            h.AddChild(c);
            card.AddChild(h);
            row.AddChild(card);
        }
        var scroll = new ScrollContainer { VerticalScrollMode = ScrollContainer.ScrollMode.Disabled, CustomMinimumSize = new Vector2(0, 0) };
        row.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        scroll.AddChild(row);
        return scroll;
    }

    private static readonly Color[] EraTint = { new("f3ecdb"), new("e4e3d8"), new("ecdfd3"), new("e0e4d6") };

    private Control LineageStrip(List<ArtsData.Method> methods, ArtsData.Method selected)
    {
        var bands = new HBoxContainer();
        bands.AddThemeConstantOverride("separation", 0);
        var newestKnown = methods.LastOrDefault(m => ArtsData.StateOf(m, _year) == S.Available);
        bool operates = _data.Families.First(f => f.Id == _family) is var fam && YourWorks(fam) > 0;
        for (int e = 0; e < 4; e++)
        {
            var inEra = methods.Where(m => ArtsData.EraOf(m) == e).ToList();
            var band = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsStretchRatio = Math.Max(1, inEra.Count) };
            var sb = UiTheme.Box(EraTint[e], Palette.PaperEdge, 1, 0, 12, 10);
            band.AddThemeStyleboxOverride("panel", sb);
            var c = Ui.Column(8);
            var (name, from, to) = ArtsData.Eras[e];
            var head = new HBoxContainer();
            head.AddChild(Ui.Label(name, 15));
            head.AddChild(Ui.Label($"{from}–{(to == 1914 ? 1914 : to)}", 12, UiTheme.InkSoft));
            c.AddChild(head);
            var nodes = new HBoxContainer();
            nodes.AddThemeConstantOverride("separation", 2);
            var visible = inEra.Where(m => ArtsData.StateOf(m, _year) != S.Unknown).ToList();
            int unknown = inEra.Count - visible.Count;
            int n = 0;
            foreach (var m in visible)
            {
                if (n++ > 0) nodes.AddChild(Arrow());
                nodes.AddChild(Node(m, ArtsData.StateOf(m, _year), m.Id == selected.Id, operates && m == newestKnown));
            }
            if (unknown > 0)
            {
                if (n++ > 0) nodes.AddChild(Arrow());
                nodes.AddChild(UnknownNode(inEra.First(m => ArtsData.StateOf(m, _year) == S.Unknown), unknown));
            }
            if (inEra.Count == 0)
                nodes.AddChild(CompendiumBook.Italic("No new method known for this era", 13, UiTheme.InkSoft, true));
            c.AddChild(nodes);
            band.AddChild(c);
            bands.AddChild(band);
        }
        var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(0, 222), VerticalScrollMode = ScrollContainer.ScrollMode.Disabled };
        bands.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        scroll.AddChild(bands);
        return scroll;
    }

    private static Label Arrow()
    {
        var a = Ui.Label("→", 15, UiTheme.InkSoft);
        a.SizeFlagsVertical = SizeFlags.Fill;
        a.VerticalAlignment = VerticalAlignment.Top;
        a.CustomMinimumSize = new Vector2(0, 62);
        a.VerticalAlignment = VerticalAlignment.Center;
        return a;
    }

    private Control Node(ArtsData.Method m, S st, bool selected, bool pennant)
    {
        var c = new VBoxContainer { CustomMinimumSize = new Vector2(92, 0), MouseFilter = MouseFilterEnum.Stop, MouseDefaultCursorShape = CursorShape.PointingHand };
        c.AddThemeConstantOverride("separation", 2);
        var frame = new NodeFrame { Picture = CompendiumBook.BuildingArt(m.Art), State = st, Selected = selected, Pennant = pennant,
            CustomMinimumSize = new Vector2(86, 62), MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
        c.AddChild(frame);
        var name = st == S.Rumoured ? CompendiumBook.Italic(Short(m.Name), 13, UiTheme.Ink, true) : Ui.Label(Short(m.Name), 13, UiTheme.Ink, true);
        name.HorizontalAlignment = HorizontalAlignment.Center;
        name.CustomMinimumSize = new Vector2(92, 0);
        c.AddChild(name);
        var date = Ui.Label(ArtsData.DateText(m, st), 12, UiTheme.InkSoft);
        date.HorizontalAlignment = HorizontalAlignment.Center;
        c.AddChild(date);
        var state = Ui.Label(pennant ? "YOUR BEST" : StateWord(st), 10, UiTheme.InkSoft);
        state.HorizontalAlignment = HorizontalAlignment.Center;
        c.AddChild(state);
        c.TooltipText = $"{m.FullName}\n{(m.Inventor != "" ? m.Inventor + " · " : "")}first used {m.SortYear}{(m.Place != "" ? ", " + m.Place : "")}\nSource: {m.MethodSource}";
        c.GuiInput += e =>
        {
            if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) { _method = m.Id; Rebuild(); }
        };
        return c;
    }

    private Control UnknownNode(ArtsData.Method first, int count)
    {
        var c = new VBoxContainer { CustomMinimumSize = new Vector2(92, 0), MouseFilter = MouseFilterEnum.Stop, MouseDefaultCursorShape = CursorShape.PointingHand };
        c.AddThemeConstantOverride("separation", 2);
        c.AddChild(new NodeFrame { State = S.Unknown, CustomMinimumSize = new Vector2(86, 62), MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ShrinkCenter });
        var name = Ui.Label(count == 1 ? "Unknown method" : $"{count} unknown methods", 14, UiTheme.Ink, true);
        name.HorizontalAlignment = HorizontalAlignment.Center;
        name.CustomMinimumSize = new Vector2(92, 0);
        c.AddChild(name);
        var sub = CompendiumBook.Italic(ArtsData.Eras[ArtsData.EraOf(first)].Name, 12, UiTheme.InkSoft);
        sub.HorizontalAlignment = HorizontalAlignment.Center;
        c.AddChild(sub);
        var how = Ui.Label("REVEALED LATER", 10, UiTheme.InkSoft);
        how.HorizontalAlignment = HorizontalAlignment.Center;
        c.AddChild(how);
        c.TooltipText = "Not yet known in Britain. Newspapers, institutes and well-placed partners will bring word of it earlier.";
        c.GuiInput += e =>
        {
            if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) { _method = first.Id; Rebuild(); }
        };
        return c;
    }

    private static string StateWord(S s) => s switch
    {
        S.Available => "KNOWN", S.Expected => "EXPECTED", S.Rumoured => "RUMOURED", S.InUse => "IN USE", _ => "UNKNOWN",
    };

    // ───────── folio for one method ─────────

    private Control MethodFolio(ArtsData.Method m, List<ArtsData.Method> family)
    {
        var st = ArtsData.StateOf(m, _year);
        var panel = new PanelContainer();
        var sb = UiTheme.Box(Palette.PaperLight, Palette.PaperEdge, 1, 2, 24, 18);
        sb.BorderWidthLeft = 5;
        sb.BorderColor = Palette.Prussian;
        panel.AddThemeStyleboxOverride("panel", sb);

        if (st == S.Unknown)
        {
            var u = Ui.Column(8);
            u.AddChild(Ui.Label("An unknown method", 20));
            u.AddChild(CompendiumBook.Italic($"Something new is expected in {ArtsData.Eras[ArtsData.EraOf(m)].Name.ToLowerInvariant()}. Its nature, cost and yield are not yet known in Britain.", 15, UiTheme.InkSoft, true));
            u.AddChild(Ui.Label("Word of new methods reaches those who pay for it first: a newspaper subscription, a seat at the Literary and Philosophical Society, or a partner in the trade.", 14, UiTheme.Ink, true));
            panel.AddChild(u);
            return panel;
        }

        var cols = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        cols.AddThemeConstantOverride("separation", 36);
        var folioScroll = Ui.Scroll(cols);
        panel.AddChild(folioScroll);

        // Left column: name, what it does, flow, needs.
        var left = Ui.Column(10);
        left.SizeFlagsStretchRatio = 1.1f;
        var title = new HBoxContainer();
        title.AddThemeConstantOverride("separation", 14);
        var full = Ui.Label(m.Name, 21);
        full.TooltipText = m.FullName; full.MouseFilter = MouseFilterEnum.Pass;
        title.AddChild(full);
        var tag = Ui.Label(StateWord(st) + " · " + ArtsData.DateText(m, st), 12, UiTheme.InkSoft);
        tag.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        title.AddChild(tag);
        left.AddChild(title);
        left.AddChild(CompendiumBook.SectionHead("What it does"));
        left.AddChild(Ui.Label(m.Does != "" ? m.Does : Summary(m.Notes), 16, UiTheme.Ink, true));
        if (m.Notes != "") left.AddChild(CompendiumBook.Italic(Summary(m.Notes), 13, UiTheme.InkSoft, true));
        left.AddChild(Flow(m));
        left.AddChild(CompendiumBook.SectionHead("Needs"));
        var needs = new GridContainer { Columns = 2 };
        needs.AddThemeConstantOverride("h_separation", 22);
        needs.AddThemeConstantOverride("v_separation", 4);
        void Need(string k, string v) { needs.AddChild(Ui.Label(k.ToUpperInvariant(), 11, UiTheme.InkSoft)); needs.AddChild(Ui.Label(v, 14, UiTheme.Ink, true)); }
        Need("Improves on", m.Replaces.Length == 0 ? "Nothing: a first method" : string.Join(", ", m.Replaces.Select(NameOf)));
        Need("Requires", m.Requires.Length == 0 ? "No other art" : string.Join(", ", m.Requires.Select(r => NameOf(r) + Known(r))));
        Need("Build", m.IsUpgrade ? "Upgrade in place: the works keeps its plot" : "New works on a plot of its own");
        if (m.Inventor != "") Need("Inventor", m.Inventor + (m.InventionYear is { } iy ? $" ({iy})" : ""));
        left.AddChild(needs);
        cols.AddChild(left);

        // Right column: numbers against the replaced method, then outlook.
        var right = Ui.Column(10);
        var prev = m.Replaces.Select(id => _data.Get(id)).LastOrDefault(p => p != null && p.Family == m.Family) ?? m.Replaces.Select(id => _data.Get(id)).FirstOrDefault(p => p != null);
        right.AddChild(CompendiumBook.SectionHead(prev != null ? "Against the " + Short(prev.Name).ToLowerInvariant() : "Numbers", prev != null ? null : "the first method of its line"));
        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", 40);
        grid.AddThemeConstantOverride("v_separation", 12);
        foreach (var f in Numbers(m, prev)) grid.AddChild(f);
        right.AddChild(grid);
        if (m.Diffusion.Length > 0)
        {
            right.AddChild(CompendiumBook.SectionHead("Outlook", "how far it had spread"));
            foreach (var d in m.Diffusion.Take(3))
            {
                var l = Ui.Label($"{d.Year?.ToString(Inv) ?? "—"}   {Cap(d.Metric)}: {Trim(d.Value, 60)}", 14, UiTheme.Ink, true);
                l.MouseFilter = MouseFilterEnum.Pass;
                l.TooltipText = "Source: " + d.Source;
                right.AddChild(l);
            }
        }
        var unlocks = family.Where(x => x.Replaces.Contains(m.Id) && ArtsData.StateOf(x, _year) != S.Unknown).ToList();
        if (unlocks.Count > 0)
        {
            var u = new HBoxContainer();
            u.AddChild(Ui.Label("LEADS TO", 11, UiTheme.InkSoft));
            foreach (var x in unlocks)
            {
                var link = new LinkButton { Text = Short(x.Name), Underline = LinkButton.UnderlineMode.Always, FocusMode = FocusModeEnum.None };
                link.AddThemeColorOverride("font_color", Palette.Prussian);
                link.AddThemeFontSizeOverride("font_size", Ui.Scale(14));
                link.Pressed += () => { _method = x.Id; Rebuild(); };
                u.AddChild(link);
            }
            right.AddChild(u);
        }
        var srcText = m.MethodSource != "" ? m.MethodSource : m.Sources.FirstOrDefault() ?? "Historical Data Atlas";
        var src = CompendiumBook.Italic("Source: " + Trim(srcText, 110) + (m.Confidence != "" ? $"  ·  confidence {m.Confidence}" : ""), 12, UiTheme.InkSoft, true);
        src.MouseFilter = MouseFilterEnum.Pass;
        src.TooltipText = string.Join("\n", m.Sources);
        right.AddChild(src);
        cols.AddChild(right);
        return panel;
    }

    private IEnumerable<Control> Numbers(ArtsData.Method m, ArtsData.Method? p)
    {
        string unit = m.OutputUnit.Replace('_', ' ');
        if (m.LabourHours is { } h)
        {
            string value = m.LabourRange is { Length: 2 } r && r[0] is { } lo && r[1] is { } hi && lo != hi
                ? $"{N(lo)}–{N(hi)} hrs" : $"{N(h)} hrs";
            string? delta = null; Color? col = null;
            if (p?.LabourHours is { } ph && ph > 0 && h > 0 && p.OutputUnit == unit)
            {
                double x = ph / h;
                delta = $"×{x.ToString(x >= 10 ? "0" : "0.0", Inv)} per hand";
                col = x >= 1 ? UiTheme.Good : UiTheme.Bad;
            }
            yield return CompendiumBook.Figure($"Labour per {unit}", value, delta, col, m.Skill != "" ? "Skill: " + m.Skill.Replace('_', '-') : null);
        }
        if (m.CapitalPounds is { } c)
        {
            string? delta = null; Color? col = null;
            if (p?.CapitalPounds is { } pc)
            {
                var d = c - pc;
                delta = (d >= 0 ? "+" : "−") + Pounds(Math.Abs(d));
                col = d > 0 ? UiTheme.Bad : UiTheme.Good;
            }
            yield return CompendiumBook.Figure("Capital cost", Pounds(c), delta, col, m.CapitalNote != "" ? m.CapitalNote : null);
        }
        string power = m.Power switch { "manual" => "Hand", "animal" => "Horse", "water" => "Water", "steam" => "Steam", var s => Cap(s) };
        if (m.Horsepower is { } hp && hp > 0) power += $" · {N(hp)} hp";
        if (m.Power != "")
            yield return CompendiumBook.Figure("Power", power, p != null && p.Power != "" && p.Power != m.Power ? "was " + p.Power : null);
        if (m.CoalPerUnit is { } coal)
        {
            string? delta = null; Color? col = null;
            if (p?.CoalPerUnit is { } pcoal && pcoal > 0)
            {
                var pct = (coal - pcoal) / pcoal * 100;
                delta = (pct >= 0 ? "+" : "−") + Math.Abs(pct).ToString("0", Inv) + "%";
                col = pct > 0 ? UiTheme.Bad : UiTheme.Good;
            }
            var coalUnit = m.CoalUnit.Split(' ', 2)[0].Replace('_', ' ');
            int per = m.CoalUnit.IndexOf(" per ", StringComparison.Ordinal);
            string perWhat = per > 0 ? m.CoalUnit[(per + 5)..].Replace('_', ' ') : unit;
            yield return CompendiumBook.Figure("Coal per " + perWhat, $"{N(coal)} {coalUnit}", delta, col, m.CoalUnit.Replace('_', ' '));
        }
    }

    private Control Flow(ArtsData.Method m)
    {
        var col = Ui.Column(4);
        var r = new HBoxContainer();
        r.AddThemeConstantOverride("separation", 8);
        foreach (var i in m.Inputs.Take(3))
        {
            var pic = CompendiumBook.Picture(CompendiumBook.GoodIcon(i.Good), 32, 32);
            pic.TooltipText = GoodName(i.Good);
            r.AddChild(pic);
        }
        if (m.OutputGood == "") return col;
        if (m.Inputs.Length > 0) r.AddChild(Mid("→"));
        r.AddChild(CompendiumBook.Picture(CompendiumBook.BuildingArt(m.Art), 60, 42));
        r.AddChild(Mid("→"));
        r.AddChild(CompendiumBook.Picture(CompendiumBook.GoodIcon(m.OutputGood), 32, 32));
        var o = Ui.Label(GoodName(m.OutputGood), 14); o.SizeFlagsVertical = SizeFlags.ShrinkCenter; r.AddChild(o);
        col.AddChild(r);
        if (_game != null && _game.Data.Goods.Any(g => g.Id == m.OutputGood))
        {
            var link = new LinkButton { Text = "Open " + GoodName(m.OutputGood).ToLowerInvariant() + " in Goods ↗", FocusMode = FocusModeEnum.None };
            link.AddThemeColorOverride("font_color", Palette.Prussian);
            link.Pressed += () => _book.Go("goods:" + m.OutputGood);
            col.AddChild(link);
        }
        return col;
    }

    private static Label Mid(string s) { var l = Ui.Label(s, 18, UiTheme.InkSoft); l.SizeFlagsVertical = SizeFlags.ShrinkCenter; return l; }

    private string GoodName(string id) =>
        _game?.Data.Goods.FirstOrDefault(g => g.Id == id)?.Name ?? Cap(id.Replace('_', ' '));

    private string NameOf(string id) => _data.Get(id) is { } m ? Short(m.Name) : id.Replace('_', ' ');

    private string Known(string id) =>
        _data.Get(id) is { } m && ArtsData.StateOf(m, _year) != S.Available ? " (not yet known)" : "";

    /// <summary>Display names without the register's long qualifiers ("Coke blast furnace (cold blast)").</summary>
    internal static string Short(string name)
    {
        var s = name;
        int p = s.IndexOf(" (", StringComparison.Ordinal);
        if (p > 0) s = s[..p];
        return s.Length > 30 ? s[..28].TrimEnd() + "…" : s;
    }

    private static string Summary(string notes)
    {
        if (notes == "") return "No description in the register yet.";
        var sentences = notes.Split(". ");
        var s = sentences[0].TrimEnd('.') + ".";
        if (s.Length < 140 && sentences.Length > 1) s += " " + sentences[1].TrimEnd('.') + ".";
        return Trim(s, 300);
    }

    private static string Trim(string s, int n) => s.Length <= n ? s : s[..(n - 1)].TrimEnd() + "…";
    private static string Cap(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];
    private static string N(double v) => v.ToString(v >= 100 ? "N0" : v >= 10 ? "0.#" : "0.##", Inv);
    private static string Pounds(double p) => Ui.Money((long)Math.Round(p * 960));
}
