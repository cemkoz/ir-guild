using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using IRGuild.Client.Widgets;
using IRGuild.Sim;
using IRGuild.Sim.Commands;

namespace IRGuild.Client;

/// <summary>
/// Civic institutions (ADR-028), to the mocks Cem approved (graphics/institutions/institutions-town-mock-v3-dropdown.png,
/// institutions-found-mock.png): service gauges at the top of town card › Growth (one opens in place: what serves it, what
/// it does, what to found next), the town's institutions with patron actions, Found tiles, and the Found… sheet with the
/// name and look picker drawn by graphics' CivicArt.
/// </summary>
public partial class Main
{
    private string? _civicService = "health";   // the open service gauge
    private long _civicOpen;                     // the open institution row

    private static readonly (string Id, string Name, int From)[] CivicStyles =
        { ("palladian", "Palladian", 1770), ("greek_revival", "Greek Revival", 1800), ("gothic_revival", "Gothic Revival", 1835), ("italianate", "Italianate", 1845) };
    private static readonly (string Id, string Name, int From)[] CivicMaterials =
        { ("brick", "Brick", 1770), ("stone", "Stone", 1770), ("terracotta", "Terracotta", 1860) };
    private static readonly (string Id, string Name)[] CivicOrnaments =
        { ("plain", "Plain"), ("columned", "Columned"), ("towered", "Towered"), ("domed", "Domed") };

    private static Color ServiceColour(string id) => id switch
    {
        "health" => Palette.Madder, "streets" => Palette.Umber, "culture" => Palette.Ochre, _ => Palette.Prussian,
    };

    private static string CivPct(long permille) => $"{(permille + 5) / 10}%";

    /// <summary>Services, institutions and Found tiles at the top of the Growth tab.</summary>
    private void CivicSection(CitySnapshot c, CivicSnapshot civ)
    {
        var g = _game!;
        _cityBody.AddChild(Kit.Label("SERVICES", Kit.Caps, 14, Palette.InkSoft));
        foreach (var s in civ.Services)
        {
            bool open = _civicService == s.Id;
            var box = new PanelContainer();
            var sb = new StyleBoxFlat { BgColor = open ? Palette.PaperLight : Palette.Paper, BorderColor = open ? Palette.Prussian : Palette.PaperDeep };
            sb.SetBorderWidthAll(open ? 2 : 1);
            sb.SetContentMarginAll(Kit.Px(10));
            box.AddThemeStyleboxOverride("panel", sb);
            var col = new VBoxContainer();
            col.AddThemeConstantOverride("separation", Kit.Px(4));
            box.AddChild(col);

            var head = new HBoxContainer();
            var name = new LinkButton { Text = s.Name + (open ? " ▾" : " ›"), Underline = LinkButton.UnderlineMode.Never };
            name.AddThemeFontOverride("font", Kit.Serif);
            name.AddThemeFontSizeOverride("font_size", Kit.Px(20));
            name.AddThemeColorOverride("font_color", Palette.Ink);
            string sid = s.Id;
            name.Pressed += () => { _civicService = open ? null : sid; Refresh(); };
            head.AddChild(name);
            head.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
            head.AddChild(Kit.Label(CivPct(s.CoveragePermille), Kit.Bold, 20, Palette.Ink));
            col.AddChild(head);
            col.AddChild(Gauge(s.CoveragePermille / 1000f, ServiceColour(s.Id), 8));

            if (open) ServiceDetail(c, civ, s, col);
            _cityBody.AddChild(box);
        }

        // Institutions.
        var ih = new HBoxContainer();
        ih.AddChild(Kit.Label("INSTITUTIONS", Kit.Caps, 14, Palette.InkSoft));
        ih.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        ih.AddChild(Kit.Label($"SITES {civ.SitesUsed} OF {civ.Sites}", Kit.Caps, 14, civ.SitesUsed >= civ.Sites ? Palette.LossText : Palette.InkSoft));
        _cityBody.AddChild(new Control { CustomMinimumSize = new Vector2(0, Kit.Px(6)) });
        _cityBody.AddChild(ih);
        if (civ.Institutions.Count == 0)
            _cityBody.AddChild(Kit.Label("None yet: the town has only background provision (dispensaries, charities, the vestry).", Kit.Italic, 17, Palette.InkSoft, true));
        foreach (var i in civ.Institutions) InstitutionRow(c, i);

        // Found tiles.
        _cityBody.AddChild(new Control { CustomMinimumSize = new Vector2(0, Kit.Px(6)) });
        _cityBody.AddChild(Kit.Label("FOUND", Kit.Caps, 14, Palette.InkSoft));
        var grid = new GridContainer { Columns = 3 };
        grid.AddThemeConstantOverride("h_separation", Kit.Px(8));
        grid.AddThemeConstantOverride("v_separation", Kit.Px(8));
        bool noSite = civ.SitesUsed >= civ.Sites;
        foreach (var o in civ.Found.OrderBy(o => o.Locked != null).ThenBy(o => o.Capital))
        {
            string? why = o.Locked ?? (noSite ? "No free civic site in this town." : null);
            var b = new Button { Text = $"{o.Name}\n{Ui.Money(o.Capital)}", Disabled = why != null, SizeFlagsHorizontal = SizeFlags.ExpandFill,
                AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(Kit.Px(60), Kit.Px(58)) };
            b.AddThemeFontOverride("font", Kit.Bold);
            b.AddThemeFontSizeOverride("font_size", Kit.Px(16));
            b.TooltipText = why ?? $"Serves {Ui.Qty(o.Capacity)} people · upkeep {Ui.Money(o.UpkeepPerYear)} a year";
            var opt = o;
            string city = c.Id;
            b.Pressed += () => ShowFoundSheet(city, opt);
            grid.AddChild(b);
        }
        _cityBody.AddChild(grid);
        _cityBody.AddChild(new Control { CustomMinimumSize = new Vector2(0, Kit.Px(10)) });
    }

    private static Control Gauge(float frac, Color colour, float h)
    {
        var bar = new Control { CustomMinimumSize = new Vector2(0, Kit.Px(h)) };
        bar.Draw += () =>
        {
            bar.DrawRect(new Rect2(0, 0, bar.Size.X, bar.Size.Y), Palette.PaperDeep);
            bar.DrawRect(new Rect2(0, 0, bar.Size.X * Mathf.Clamp(frac, 0, 1), bar.Size.Y), colour);
        };
        return bar;
    }

    private void ServiceDetail(CitySnapshot c, CivicSnapshot civ, ServiceSnapshot s, VBoxContainer col)
    {
        var g = _game!;
        var hd = new HBoxContainer();
        hd.AddChild(Kit.Label("WHAT SERVES IT", Kit.Caps, 14, Palette.InkSoft));
        hd.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        hd.AddChild(Kit.Label("PEOPLE SERVED", Kit.Caps, 14, Palette.InkSoft));
        col.AddChild(hd);
        long covered = s.CoveragePermille * c.Population / 1000;
        foreach (var i in civ.Institutions.Where(i => i.Service == s.Id))
            Line(i.Name + (i.Patron == g.Me ? "  ⚑" : ""), $"{Ui.Qty(i.Capacity)} × quality {CivPct(i.QualityPermille)}", i.Served);
        if (s.FundServed > 0) Line("The improvement fund", "paving, water, lighting", s.FundServed);
        long background = Math.Max(0, covered - civ.Institutions.Where(i => i.Service == s.Id).Sum(i => i.Served) - s.FundServed);
        if (background * 100 > c.Population) Line("Background provision", s.Id == "health" ? "dispensaries, charities" : "the vestry, subscriptions", background);
        var tot = new HBoxContainer();
        tot.AddChild(Kit.Label($"served of {Ui.Qty(c.Population)} people", Kit.Italic, 17, Palette.InkSoft));
        tot.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        tot.AddChild(Kit.Label($"{Ui.Qty(covered)} · {CivPct(s.CoveragePermille)}", Kit.Bold, 17, Palette.Ink));
        col.AddChild(tot);

        col.AddChild(Kit.Label("WHAT IT DOES", Kit.Caps, 14, Palette.InkSoft));
        if (s.Id == "learning")
        {
            void Benefit(string text) => col.AddChild(Kit.Label(text, Kit.Serif, 17, Palette.Ink, true));
            if (civ.WageFactorPermille != 1000)
                Benefit($"Works here pay {(1000 - civ.WageFactorPermille) / 10m:0.#}% less in wages (mechanics’ institute).");
            if (civ.RetrofitFactorPermille != 1000)
                Benefit($"Re-equipping works here costs {(1000 - civ.RetrofitFactorPermille) / 10m:0.#}% less (university college).");
            if (civ.LearnFactorPermille != 1000)
                Benefit($"Families based here learn their trade ×{civ.LearnFactorPermille / 1000m:0.###} faster (university college).");
        }
        col.AddChild(Kit.Label(s.Id == "health"
            ? "Works here keep this share of the people they draw:"
            : "It draws people to the town: the pull on everyone who might come:", Kit.Serif, 17, Palette.Ink, true));
        float lo = s.EffectMinPermille, hi = Math.Max(s.EffectMaxPermille, s.EffectMinPermille + 1);
        float at = (s.EffectPermille - lo) / (hi - lo);
        var scale = new Control { CustomMinimumSize = new Vector2(0, Kit.Px(44)) };
        scale.Draw += () =>
        {
            float w = scale.Size.X, y = Kit.Px(20);
            scale.DrawRect(new Rect2(0, y, w, Kit.Px(6)), Palette.PaperDeep);
            scale.DrawRect(new Rect2(0, y, w * Mathf.Clamp(at, 0, 1), Kit.Px(6)), new Color(ServiceColour(s.Id), 0.45f));
            float x = w * Mathf.Clamp(at, 0, 1);
            scale.DrawLine(new Vector2(x, y - Kit.Px(6)), new Vector2(x, y + Kit.Px(12)), Palette.Ink, 2);
            var f = Kit.Bold; int fs = Kit.Px(14);
            string now = Times(s.EffectPermille);
            float tw = f.GetStringSize(now, HorizontalAlignment.Left, -1, fs).X;
            scale.DrawString(f, new Vector2(Mathf.Clamp(x - tw / 2, 0, w - tw), y - Kit.Px(8)), now, HorizontalAlignment.Left, -1, fs, Palette.Ink);
            var fi = Kit.Italic; int fs2 = Kit.Px(12);
            scale.DrawString(fi, new Vector2(0, y + Kit.Px(22)), Times(s.EffectMinPermille) + " none", HorizontalAlignment.Left, -1, fs2, Palette.InkSoft);
            string r = Times(s.EffectMaxPermille) + " all";
            scale.DrawString(fi, new Vector2(w - fi.GetStringSize(r, HorizontalAlignment.Left, -1, fs2).X, y + Kit.Px(22)), r, HorizontalAlignment.Left, -1, fs2, Palette.InkSoft);
        };
        col.AddChild(scale);

        // The cheapest thing you could found for it.
        var next = civ.Found.Where(o => o.Service == s.Id && o.Locked == null).OrderBy(o => o.Capital).FirstOrDefault();
        if (next != null && civ.SitesUsed < civ.Sites && s.CoveragePermille < 1000)
        {
            long more = Math.Min(next.Capacity, Math.Max(0, c.Population - covered));
            long newCov = c.Population > 0 ? Math.Min(1000, (covered + more) * 1000 / c.Population) : 1000;
            long newEff = (long)(s.EffectMinPermille + (s.EffectMaxPermille - s.EffectMinPermille) * newCov / 1000.0);
            var tip = new PanelContainer();
            var tsb = new StyleBoxFlat { BgColor = new Color("F6EBC8"), BorderColor = Palette.Ochre, BorderWidthLeft = 3 };
            tsb.SetContentMarginAll(Kit.Px(8));
            tip.AddThemeStyleboxOverride("panel", tsb);
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", Kit.Px(10));
            var txt = Kit.Label($"{CivArticle(next.Name)[..1].ToUpperInvariant()}{CivArticle(next.Name)[1..]} {next.Name.ToLowerInvariant()} would serve {Ui.Qty(more)} more: {s.Name} {CivPct(newCov)}, {(s.Id == "health" ? "works keep" : "pull")} {Times(newEff)}.",
                Kit.Serif, 17, Palette.Ink, true);
            txt.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            row.AddChild(txt);
            string city = c.Id;
            row.AddChild(Ui.Button($"Found… {Ui.Money(next.Capital)}", () => ShowFoundSheet(city, next)));
            tip.AddChild(row);
            col.AddChild(tip);
        }

        void Line(string who, string how, long n)
        {
            var r = new HBoxContainer();
            r.AddThemeConstantOverride("separation", Kit.Px(8));
            var a = Kit.Label(who, Kit.Serif, 18, Palette.Ink);
            a.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            a.ClipText = true;
            r.AddChild(a);
            r.AddChild(Kit.Label(how, Kit.Italic, 16, Palette.InkSoft));
            var v = Kit.Label(Ui.Qty(n), Kit.Bold, 18, Palette.Ink);
            v.CustomMinimumSize = new Vector2(Kit.Px(70), 0);
            v.HorizontalAlignment = HorizontalAlignment.Right;
            r.AddChild(v);
            col.AddChild(r);
        }
    }

    private void SyncCivicSites() =>
        _cityView.ShowCivicSites = _townTab == "growth" && _cityBody.IsVisibleInTree() && _cityView.City == _city;

    private bool _revealCivic;

    private void OnCivicClicked(int index)
    {
        string city = _cityView.City;
        if (_game?.CitySnap(city).Growth?.Civic is not { } civic || index < 0 || index >= civic.Sites) return;
        var house = civic.Institutions.Where(i => i.Patron != null).OrderBy(i => i.Id).ElementAtOrDefault(index);
        if (house == null)
        {
            var options = civic.Found.Where(o => o.Locked == null).OrderBy(o => o.Capital).ToArray();
            if (options.Length > 0) ShowFoundSheet(city, options[0], options);
            return;
        }

        ShowCardTabs();
        _townTab = "growth";
        _tabs.CurrentTab = 0;
        _civicOpen = house.Id;
        _revealCivic = true;
        SelectCity(city);
    }

    private async void RevealInstitution(Control row)
    {
        var tree = GetTree();
        await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        if (!IsInstanceValid(row) || !row.IsVisibleInTree()) return;
        var scroll = row.GetParent();
        while (scroll != null && scroll is not ScrollContainer) scroll = scroll.GetParent();
        if (scroll is ScrollContainer sc)
            sc.ScrollVertical += Mathf.RoundToInt(row.GlobalPosition.Y - sc.GlobalPosition.Y);
    }

    private void InstitutionRow(CitySnapshot c, InstitutionSnapshot i)
    {
        var g = _game!;
        bool mine = i.Patron == g.Me;
        bool open = _civicOpen == i.Id;
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", Kit.Px(10));
        var art = new CivicElevation { Look = new CivicLook(i.Style, i.Material, i.Ornament), CustomMinimumSize = new Vector2(Kit.Px(64), Kit.Px(48)), MouseFilter = MouseFilterEnum.Ignore };
        row.AddChild(art);
        var nm = new Button { Text = i.Name, Flat = true, ClipText = true, TooltipText = i.Name, Alignment = HorizontalAlignment.Left, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        nm.AddThemeFontOverride("font", Kit.Bold);
        nm.AddThemeFontSizeOverride("font_size", Kit.Px(18));
        nm.AddThemeColorOverride("font_color", Palette.Ink);
        long id = i.Id;
        nm.Pressed += () => { _civicOpen = open ? 0 : id; Refresh(); };
        row.AddChild(nm);
        if (mine) row.AddChild(Kit.Label("⚑", Kit.Bold, 18, Palette.Madder));
        var q = new Control { CustomMinimumSize = new Vector2(Kit.Px(80), Kit.Px(14)), SizeFlagsVertical = SizeFlags.ShrinkCenter };
        int filled = (int)Math.Round(i.QualityPermille / 200.0);
        q.Draw += () =>
        {
            float s = Kit.Px(12), gap = Kit.Px(4);
            for (int k = 0; k < 5; k++)
            {
                var r = new Rect2(k * (s + gap), 1, s, s);
                if (k < filled) q.DrawRect(r, Palette.SapGreen); else q.DrawRect(r, Palette.Ink, false, 1);
            }
        };
        q.TooltipText = $"~Quality {CivPct(i.QualityPermille)}" + (i.Funded ? "" : ": upkeep not met last month, so it is falling");
        row.AddChild(q);
        row.AddChild(Kit.Label(open ? "▾" : "›", Kit.Bold, 18, Palette.InkSoft));
        _cityBody.AddChild(row);
        if (!open) return;

        var d = new VBoxContainer();
        d.AddThemeConstantOverride("separation", Kit.Px(4));
        string who = i.Patron is null ? "public subscription" : mine ? "your house" : g.Snap.Firms.FirstOrDefault(f => f.Id == i.Patron)?.Name ?? i.Patron;
        d.AddChild(Kit.Label($"{i.TypeName}, founded {i.Founded} by {who}. Serves {Ui.Qty(i.Served)} of its {Ui.Qty(i.Capacity)} places.", Kit.Italic, 17, Palette.InkSoft, true));
        if (i.Type == "lit_and_phil" && i.Patron != null && c.Growth!.Civic!.EarlyMethodsYears is > 0 and var years)
        {
            string when = i.Funded && i.QualityPermille >= 500 ? "" : " when upkeep is paid and quality reaches 50%";
            d.AddChild(Kit.Label($"Its patron may adopt new methods {years} {(years == 1 ? "year" : "years")} early{when}.",
                Kit.Serif, 17, Palette.Ink, true));
        }
        if (i.Patron != null)
            d.AddChild(Folio.Numbers(
                ("Endowment", Ui.Money(i.Endowment), "Upkeep is paid from the endowment first"),
                ("Upkeep", Ui.Money(i.UpkeepPerYear) + " a year", i.PatronPays ? "The patron pays what the endowment does not" : "Only the endowment pays: if it runs dry, quality falls"),
                ("Last month", i.Funded ? "paid" : "unpaid", i.Funded ? "Upkeep met" : "Quality is falling")));
        if (mine)
        {
            var acts = new HFlowContainer();
            acts.AddThemeConstantOverride("h_separation", Kit.Px(8));
            long spend = g.Player.Cash + g.Player.CreditLimit;
            foreach (long pounds in new long[] { 1_000, 5_000, 20_000 })
            {
                long f = pounds * 960;
                acts.AddChild(Ui.Button("Endow " + Ui.Money(f), () => g.Do(new EndowInstitutionCommand(g.Tick, g.Me, id, f)), null, spend < f));
            }
            var pays = new CheckBox { Text = "Pay its upkeep each January", ButtonPressed = i.PatronPays };
            pays.Toggled += on => g.Do(new SetPatronageCommand(g.Tick, g.Me, id, on));
            acts.AddChild(pays);
            d.AddChild(acts);

            var ren = new HBoxContainer();
            ren.AddThemeConstantOverride("separation", Kit.Px(8));
            var le = new LineEdit { Text = i.Name, MaxLength = 40, SizeFlagsHorizontal = SizeFlags.ExpandFill };
            ren.AddChild(le);
            ren.AddChild(Ui.Button("Rename", () => { if (le.Text.Trim().Length > 0) g.Do(new RenameInstitutionCommand(g.Tick, g.Me, id, le.Text.Trim())); }));
            d.AddChild(ren);

            if (g.Snap.Year >= i.RestyleFrom) d.AddChild(CivicRestyle(i, spend));
            else d.AddChild(Kit.Label($"Change style or material from {i.RestyleFrom}.", Kit.Italic, 16, Palette.InkSoft));
        }
        _cityBody.AddChild(d);
        if (_revealCivic) { _revealCivic = false; RevealInstitution(row); }
    }

    // The town card is rebuilt each week. Keep the unsubmitted pair until a refacing takes effect.
    private (long Id, int From, string Style, string Material)? _reface;

    private Control CivicRestyle(InstitutionSnapshot i, long spend)
    {
        var g = _game!;
        OptionButton Picker((string Id, string Name, int From)[] options, string current)
        {
            var picker = new OptionButton { FitToLongestItem = false, ClipText = true, SizeFlagsHorizontal = SizeFlags.ExpandFill };
            foreach (var part in options)
            {
                bool locked = part.From > g.Snap.Year;
                picker.AddItem(locked ? $"{part.Name} · from {part.From}" : part.Name);
                picker.SetItemDisabled(picker.ItemCount - 1, locked);
                if (part.Id == current) picker.Select(picker.ItemCount - 1);
            }
            return picker;
        }

        var row = Ui.Row();
        var choice = _reface is { } draft && draft.Id == i.Id && draft.From == i.RestyleFrom
            ? (draft.Style, draft.Material) : (i.Style, i.Material);
        var style = Picker(CivicStyles, choice.Style);
        var material = Picker(CivicMaterials, choice.Material);
        long cost = g.Data.Civic!.RestyleShare.MulRound(i.Capital);
        string Style() => CivicStyles[style.Selected].Id;
        string Material() => CivicMaterials[material.Selected].Id;
        var go = Ui.Button("Reface · " + Ui.Money(cost), () =>
            g.Do(new RestyleInstitutionCommand(g.Tick, g.Me, i.Id, Style(), Material())),
            spend < cost ? "Not enough cash or credit" : "Change style, material or both once a decade. Ornament is fixed.");
        void Update(long _)
        {
            _reface = (i.Id, i.RestyleFrom, Style(), Material());
            go.Disabled = spend < cost || (Style() == i.Style && Material() == i.Material);
        }
        style.ItemSelected += Update;
        material.ItemSelected += Update;
        Update(0);
        row.AddChild(style);
        row.AddChild(material);
        row.AddChild(go);
        return row;
    }

    /// <summary>The Found… sheet: name, style, material, ornament, live elevation, cost.</summary>
    private void ShowFoundSheet(string cityId, InstitutionOptionSnapshot opt, InstitutionOptionSnapshot[]? choices = null)
    {
        var g = _game;
        if (g is null) return;
        CloseOverlay();
        int year = g.Snap.Year;
        string surname = g.Snap.Families?.FirstOrDefault(f => f.Firm == g.Me)?.Surname ?? "";
        string SuggestedName()
        {
            string name = $"The {(surname.Length > 0 ? surname : g.City(cityId).Name)} {opt.Name}";
            return name.Length > 40 ? name[..40] : name;
        }
        string defName = SuggestedName();
        string style = CivicStyles.Last(s => s.From <= year).Id, material = "brick", ornament = "plain";

        var dim = new ColorRect { Color = new Color(0.42f, 0.29f, 0.18f, 0.75f), MouseFilter = MouseFilterEnum.Stop };
        dim.SetAnchorsPreset(LayoutPreset.FullRect);
        dim.OffsetTop = TopBarHeight;
        var frame = new PanelContainer();
        var sb = new StyleBoxFlat { BgColor = Palette.Paper, BorderColor = Palette.Ink };
        sb.SetBorderWidthAll(3);
        sb.SetContentMarginAll(Kit.Px(24));
        frame.AddThemeStyleboxOverride("panel", sb);
        frame.SetAnchorsPreset(LayoutPreset.FullRect);
        frame.OffsetLeft = 90; frame.OffsetRight = -90; frame.OffsetTop = 30; frame.OffsetBottom = -30;
        dim.AddChild(frame);
        var outer = new VBoxContainer();
        outer.AddThemeConstantOverride("separation", Kit.Px(12));
        frame.AddChild(outer);

        var head = new HBoxContainer();
        head.AddThemeConstantOverride("separation", Kit.Px(10));
        OptionButton? picker = null;
        if (choices != null)
        {
            picker = new OptionButton();
            head.AddChild(Kit.Label("Found", Kit.Bold, 30, Palette.Ink));
            foreach (var o in choices) picker.AddItem(o.Name);
            head.AddChild(picker);
        }
        else head.AddChild(Kit.Label("Found " + CivArticle(opt.Name) + " " + opt.Name.ToLowerInvariant(), Kit.Bold, 30, Palette.Ink));
        head.AddChild(Kit.Label($"· {g.City(cityId).Name} · on a free civic site", Kit.Italic, 18, Palette.InkSoft));
        head.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        head.AddChild(Ui.Button("×", CloseOverlay, "Esc"));
        outer.AddChild(head);

        var cols = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        cols.AddThemeConstantOverride("separation", Kit.Px(28));
        outer.AddChild(cols);
        var left = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        left.AddThemeConstantOverride("separation", Kit.Px(8));
        var right = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        right.AddThemeConstantOverride("separation", Kit.Px(6));
        cols.AddChild(left);
        cols.AddChild(right);

        left.AddChild(Kit.Label("ITS NAME · ON THE FRONT OF THE BUILDING", Kit.Caps, 14, Palette.InkSoft));
        var nameRow = new HBoxContainer();
        var le = new LineEdit { Text = defName, MaxLength = 40, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        le.AddThemeFontOverride("font", Kit.Serif);
        le.AddThemeFontSizeOverride("font_size", Kit.Px(22));
        nameRow.AddChild(le);
        var count = Kit.Label("", Kit.Italic, 16, Palette.InkSoft);
        nameRow.AddChild(count);
        left.AddChild(nameRow);

        var preview = new CivicElevation { CustomMinimumSize = new Vector2(0, Kit.Px(470)), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var pbg = new PanelContainer();
        var psb = new StyleBoxFlat { BgColor = new Color("DDE3DC"), BorderColor = Palette.PaperDeep };
        psb.SetBorderWidthAll(1);
        pbg.AddThemeStyleboxOverride("panel", psb);
        pbg.AddChild(preview);
        right.AddChild(Kit.Label("AS IT WILL STAND", Kit.Caps, 14, Palette.InkSoft));
        right.AddChild(pbg);
        var costs = new VBoxContainer();
        right.AddChild(costs);
        var foot = new HBoxContainer();
        foot.AddThemeConstantOverride("separation", Kit.Px(10));
        foot.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        foot.AddChild(Ui.Button("Cancel", CloseOverlay));
        var go = Ui.Button("Found it", () => { }, null);
        foot.AddChild(go);
        right.AddChild(foot);

        var tiles = new List<(Button B, string Kind, string Id)>();
        void Group(string title, IEnumerable<(string Id, string Name, string Sub, bool Locked)> items, string kind)
        {
            left.AddChild(Kit.Label(title, Kit.Caps, 14, Palette.InkSoft));
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", Kit.Px(8));
            foreach (var it in items)
            {
                var b = new Button { ToggleMode = true, Disabled = it.Locked, CustomMinimumSize = new Vector2(Kit.Px(190), Kit.Px(180)) };
                var v = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
                v.SetAnchorsPreset(LayoutPreset.FullRect);
                v.OffsetLeft = 6; v.OffsetRight = -6; v.OffsetTop = 6; v.OffsetBottom = -6;
                var look = kind switch
                {
                    "style" => new CivicLook(it.Id, "stone", "plain"),
                    "material" => new CivicLook("palladian", it.Id, "plain"),
                    _ => new CivicLook(style, material, it.Id),
                };
                var el = new CivicElevation { Look = look, CustomMinimumSize = new Vector2(0, Kit.Px(80)), SizeFlagsVertical = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore, Modulate = it.Locked ? new Color(1, 1, 1, 0.45f) : Colors.White };
                v.AddChild(el);
                var n = Kit.Label(it.Name, Kit.Bold, 17, Palette.Ink); n.HorizontalAlignment = HorizontalAlignment.Center; v.AddChild(n);
                var s2 = Kit.Label(it.Sub, Kit.Italic, 14, it.Locked ? Palette.Ochre : Palette.InkSoft); s2.HorizontalAlignment = HorizontalAlignment.Center; v.AddChild(s2);
                b.AddChild(v);
                string id = it.Id;
                b.Pressed += () =>
                {
                    if (kind == "style") style = id; else if (kind == "material") material = id; else ornament = id;
                    Update();
                };
                row.AddChild(b);
                tiles.Add((b, kind, id));
            }
            left.AddChild(row);
        }
        Group("STYLE", CivicStyles.Select(s => (s.Id, s.Name, s.From <= year ? "no extra cost" : $"from about {s.From}", s.From > year)), "style");
        Group("MATERIAL", CivicMaterials.Select(m => (m.Id, m.Name, m.From <= year ? "no extra cost" : $"from {m.From}", m.From > year)), "material");
        Group("ORNAMENT · EACH STEP ADDS 15% TO THE COST AND TO THE PRESTIGE",
            CivicOrnaments.Select(o => (o.Id, o.Name, "", false)), "ornament");

        void Update()
        {
            int step = CivicArt.OrnamentStep(ornament);
            long total = opt.Capital + opt.Capital * 15 * step / 100;
            foreach (var t in tiles)
            {
                t.B.SetPressedNoSignal(t.Kind == "style" ? t.Id == style : t.Kind == "material" ? t.Id == material : t.Id == ornament);
                if (t.Kind == "ornament")
                {
                    var tile = t.B.GetChild(0);
                    tile.GetChild<CivicElevation>(0).Look = new CivicLook(style, material, t.Id);
                    int level = CivicArt.OrnamentStep(t.Id);
                    tile.GetChild<Label>(2).Text = level == 0 ? "+£0" : $"+{Ui.Money(opt.Capital * 15 * level / 100)} · +{15 * level}%";
                }
            }
            preview.Look = new CivicLook(style, material, ornament);
            preview.Frieze = le.Text.Trim().ToUpperInvariant();
            count.Text = $"  {le.Text.Length} of 40";
            foreach (var ch in costs.GetChildren()) ch.QueueFree();
            void Cost(string k, string v, Color? col = null)
            {
                var r = new HBoxContainer();
                r.AddChild(Kit.Label(k, Kit.Italic, 20, Palette.InkSoft));
                r.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
                r.AddChild(Kit.Label(v, Kit.Serif, 20, col ?? Palette.Ink));
                costs.AddChild(r);
            }
            Cost("To found", step == 0 ? Ui.Money(total) : $"{Ui.Money(opt.Capital)} + {ornament} {Ui.Money(total - opt.Capital)} = {Ui.Money(total)}");
            Cost("Upkeep", $"{Ui.Money(opt.UpkeepPerYear)} a year · endow it or pay each January");
            Cost("Serves", $"{Ui.Qty(opt.Capacity)} people");
            Cost("Standing", "a gift to the town, and more prestige while it bears your name", Palette.ProfitText);
            costs.AddChild(Kit.Label("Rename it whenever you like. Change style or material once a decade for 10% of the capital cost.", Kit.Italic, 16, Palette.InkSoft, true));
            long spend = g.Player.Cash + g.Player.CreditLimit;
            go.Text = "Found it · " + Ui.Money(total);
            go.Disabled = spend < total || le.Text.Trim().Length == 0;
            go.TooltipText = spend < total ? "~Not enough cash or credit" : "";
        }
        if (picker != null && choices != null)
            picker.ItemSelected += index =>
            {
                bool automatic = le.Text == defName;
                opt = choices[(int)index];
                defName = SuggestedName();
                if (automatic) le.Text = defName;
                Update();
            };
        le.TextChanged += _ => Update();
        go.Pressed += () =>
        {
            g.Do(new FoundInstitutionCommand(g.Tick, g.Me, cityId, opt.Type, le.Text.Trim(), style, material, ornament));
            CloseOverlay();
        };
        Update();

        AddChild(dim);
        _overlay = dim;
    }

    private static string CivArticle(string w) => "aeiouAEIOU".IndexOf(w[0]) >= 0 ? "an" : "a";
}
