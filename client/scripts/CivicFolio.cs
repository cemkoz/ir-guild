using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using IRGuild.Client.Widgets;
using IRGuild.Sim;
using IRGuild.Sim.Commands;
using IRGuild.Sim.Systems;

namespace IRGuild.Client;

public partial class Main
{
    private (VBoxContainer left, VBoxContainer right, HBoxContainer foot, Control layer) CivicFolio(string town, string title)
    {
        CloseOverlay();
        var dim = new ColorRect { Color = new Color(.10f, .14f, .16f, .72f), MouseFilter = MouseFilterEnum.Stop };
        dim.SetAnchorsPreset(LayoutPreset.FullRect);
        dim.OffsetTop = TopBarHeight;
        var frame = new PanelContainer();
        frame.AddThemeStyleboxOverride("panel", UiTheme.Box(Palette.Paper, Palette.Ink, 3, 0, 22, 16));
        dim.AddChild(frame);
        frame.SetAnchorsPreset(LayoutPreset.FullRect);
        void Fit()
        {
            float x = Mathf.Max(24, (dim.Size.X - 1230) / 2), y = Mathf.Max(16, (dim.Size.Y - 760) / 2);
            frame.OffsetLeft = x; frame.OffsetRight = -x; frame.OffsetTop = y; frame.OffsetBottom = -y;
        }
        dim.Resized += Fit;
        var sheet = Ui.Column(10);
        frame.AddChild(sheet);
        var heading = Kit.Label(title, Kit.Display, 36, Palette.Prussian, true);
        sheet.AddChild(Ui.Row(heading, Ui.Caps(town), Ui.Button("×", CloseOverlay, "Close (Esc)")));
        sheet.AddChild(Ui.Rule());
        var left = Ui.Column(10);
        var right = Ui.Column(9);
        var body = Ui.Row(left, new VSeparator(), right);
        body.AddThemeConstantOverride("separation", 19);
        left.SizeFlagsHorizontal = right.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var scroll = Ui.Scroll(body);
        scroll.HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled;
        sheet.AddChild(scroll);
        sheet.AddChild(Ui.Rule());
        var foot = Ui.Row();
        sheet.AddChild(foot);
        AddChild(dim);
        Fit();
        _overlay = dim;
        return (left, right, foot, dim);
    }

    private static CivicElevation CivicPortrait(VBoxContainer parent, CivicLook look, string name)
    {
        var drawing = new CivicElevation { Look = look, Frieze = name, CustomMinimumSize = new Vector2(0, 270) };
        var field = new PanelContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        field.AddThemeStyleboxOverride("panel", UiTheme.Box(new Color("D7D9CA"), Palette.PaperEdge, 1, 0, 6, 6));
        field.AddChild(drawing);
        parent.AddChild(field);
        return drawing;
    }

    private void ShowInstitution(string cityId, long id)
    {
        var g = _game!;
        var town = g.CitySnap(cityId);
        if (town.Growth?.Civic is not { } civic || civic.Institutions.FirstOrDefault(x => x.Id == id) is not { } i) return;
        var (left, right, foot, layer) = CivicFolio(town.Name, i.Name);
        var look = new CivicLook(i.Style, i.Material, i.Ornament);
        CivicPortrait(left, look, i.Name);
        left.AddChild(Kit.Label($"{i.TypeName} · {CivicPatron(g, i)} · {i.Founded}", Kit.Bold, 20, Palette.Ink, true));
        left.AddChild(Kit.Label($"{i.Style.Replace('_', ' ')} · {i.Material} · {i.Ornament}", Kit.Italic, 18, Palette.InkSoft, true));
        right.AddChild(Ui.Caps("Service and quality"));
        right.AddChild(Kit.Label($"{Ui.Qty(i.Served)} of {Ui.Qty(i.Capacity)} places · {CivPct(i.QualityPermille)} quality", Kit.Bold, 22, Palette.Ink, true));
        right.AddChild(Gauge(i.QualityPermille / 1000f, Palette.Ochre, 8));
        if (i.Type == "lit_and_phil" && i.Patron != null && civic.EarlyMethodsYears > 0)
            right.AddChild(Ui.Label($"Its patron may adopt new methods {civic.EarlyMethodsYears} year{(civic.EarlyMethodsYears == 1 ? "" : "s")} early while it is funded at 50% quality or better.", 14, Palette.Prussian, true));
        var status = Ui.Label("", 14, Palette.InkSoft, true);
        var available = Ui.Label("", 14, Palette.InkSoft, true);
        if (i.Patron != null) right.AddChild(status);
        else right.AddChild(Ui.Italic("Subscribers meet the upkeep.", 14));
        var gifts = new List<(Button button, long cost)>();
        if (i.Patron == g.Me)
        {
            var pay = new CheckBox { Text = "Pay its upkeep", ButtonPressed = i.PatronPays };
            pay.Toggled += on => g.Do(new SetPatronageCommand(g.Tick, g.Me, id, on));
            right.AddChild(pay);
            right.AddChild(Ui.Label("The endowment pays first. Unpaid upkeep lowers quality.", 14, Palette.InkSoft, true));
            right.AddChild(Ui.Caps("Add to endowment"));
            var donations = new HFlowContainer();
            foreach (long amount in new long[] { 1_000, 5_000, 20_000 })
            {
                long gift = amount * 960;
                var b = Ui.Button(Ui.Money(gift), () => g.Do(new EndowInstitutionCommand(g.Tick, g.Me, id, gift)));
                donations.AddChild(b);
                gifts.Add((b, gift));
            }
            right.AddChild(donations);
            right.AddChild(Ui.Rule());
            right.AddChild(Ui.Caps("Name on the building"));
            var le = new LineEdit { Text = i.Name, MaxLength = g.Data.Civic!.File.NameMaxLength, SizeFlagsHorizontal = SizeFlags.ExpandFill };
            var rename = Ui.Button("Rename", () =>
            {
                g.Do(new RenameInstitutionCommand(g.Tick, g.Me, id, le.Text.Trim()));
                if (g.Net == null) ShowInstitution(cityId, id); else CloseOverlay();
            }, null, true);
            le.TextChanged += value => rename.Disabled = value.Trim().Length == 0 || value.Trim() == i.Name || value.Trim().Length > le.MaxLength;
            right.AddChild(Ui.Row(le, rename));
            if (g.Snap.Year >= i.RestyleFrom)
                right.AddChild(Ui.Button($"Reface · {Ui.Money(g.Data.Civic.RestyleShare.MulRound(i.Capital))} ›", () =>
                    DesignInstitution(cityId, civic.Found.First(o => o.Type == i.Type), i)));
            else right.AddChild(Ui.Italic($"Style and material can change from {i.RestyleFrom}.", 14, null, true));
        }

        void Update()
        {
            if (_overlay != layer) return;
            long cash = g.Player.Cash + g.Player.CreditLimit;
            available.Text = $"{Ui.Money(cash)} available with credit";
            foreach (var (button, cost) in gifts)
            {
                button.Disabled = cash < cost;
                button.TooltipText = button.Disabled ? $"Short by {Ui.Money(cost - cash)} with credit" : "Add to the endowment";
            }
            if (g.CitySnap(cityId).Growth?.Civic?.Institutions.FirstOrDefault(x => x.Id == id) is { } current)
                status.Text = $"{Ui.Money(current.Endowment)} endowed · {Ui.Money(current.UpkeepPerYear / 12)} monthly upkeep · " +
                    (current.Funded ? "Paid last month" : "Unpaid last month");
        }
        foot.AddChild(available);
        foot.AddChild(Ui.Button("Done", CloseOverlay));
        Update();
        g.Changed += Update;
        layer.TreeExiting += () => g.Changed -= Update;
    }

    private void ShowFoundSheet(string cityId, InstitutionOptionSnapshot opt) => DesignInstitution(cityId, opt, null);

    private void DesignInstitution(string cityId, InstitutionOptionSnapshot opt, InstitutionSnapshot? original)
    {
        var g = _game!;
        var data = g.Data.Civic!;
        var town = g.CitySnap(cityId);
        var civic = town.Growth!.Civic!;
        bool founding = original == null;
        var (left, right, foot, layer) = CivicFolio(town.Name, founding ? "Found an institution" : "Reface " + original!.Name);
        string surname = g.Snap.Families?.FirstOrDefault(f => f.Firm == g.Me)?.Surname ?? town.Name;
        string SuggestedName()
        {
            var value = $"The {surname} {opt.Name}";
            return value[..Math.Min(value.Length, data.File.NameMaxLength)];
        }
        string style = original?.Style ?? data.File.Styles.Last(s => s.FromYear <= g.Snap.Year).Id;
        string material = original?.Material ?? data.File.Materials.First().Id;
        string ornament = original?.Ornament ?? data.File.Ornaments.First().Id;
        var name = new LineEdit { Text = original?.Name ?? SuggestedName(), MaxLength = data.File.NameMaxLength };
        var preview = CivicPortrait(left, new CivicLook(style, material, ornament), name.Text);
        var facts = Kit.Label("", Kit.Serif, 19, Palette.Ink, true);
        var tiles = new List<(Button button, LookPartDef part, Func<string> selected)>();
        var status = Ui.Label("", 14, Palette.Ink, true);
        var go = new Button();
        left.AddChild(facts);
        facts.CustomMinimumSize = new Vector2(0, 85);
        if (founding)
        {
            right.AddChild(Ui.Caps("Institution"));
            var options = civic.Found.OrderBy(o => o.Locked != null).ThenBy(o => o.Capital).ToList();
            var pick = new OptionButton { FitToLongestItem = false, ClipText = true };
            foreach (var o in options)
                pick.AddItem(o.Name + " · " + (o.Locked ?? Ui.Money(o.Capital)));
            pick.Select(options.FindIndex(o => o.Type == opt.Type));
            pick.ItemSelected += idx =>
            {
                bool automatic = name.Text == SuggestedName();
                opt = options[(int)idx];
                if (automatic) name.Text = SuggestedName();
                Update();
            };
            right.AddChild(pick);
            right.AddChild(Ui.Caps("Name on the building"));
            right.AddChild(name);
        }
        else
        {
            foot.AddChild(Ui.Button("‹ Folio", () => ShowInstitution(cityId, original!.Id)));
            right.AddChild(Ui.Italic($"The {ornament} ornament stays. The next refacing will be available in {g.Snap.Year + data.File.RestyleEveryYears}.", 15, null, true));
        }
        void Group(string title, List<LookPartDef> parts, Func<string> selected, Action<string> choose)
        {
            right.AddChild(Ui.Caps(title));
            var group = new HFlowContainer();
            foreach (var part in parts)
            {
                var b = new Button { Text = part.Name, ToggleMode = true, Disabled = part.FromYear > g.Snap.Year,
                    TooltipText = part.FromYear > g.Snap.Year ? $"Available from {part.FromYear}" : "" };
                b.AddThemeFontSizeOverride("font_size", Kit.Px(19));
                b.Pressed += () => { choose(part.Id); Update(); };
                group.AddChild(b);
                tiles.Add((b, part, selected));
            }
            right.AddChild(group);
        }
        Group("Style", data.File.Styles, () => style, value => style = value);
        Group("Material", data.File.Materials, () => material, value => material = value);
        if (founding)
        {
            Group("Ornament", data.File.Ornaments, () => ornament, value => ornament = value);
            right.AddChild(Ui.Italic($"Each step adds {data.File.OrnamentCostStep:P0} to capital and prestige. Ornament stays for life.", 14, null, true));
        }
        go.CustomMinimumSize = new Vector2(220, 0);
        status.CustomMinimumSize = new Vector2(0, 48);
        foot.AddChild(status);
        foot.AddChild(go);

        void Update()
        {
            if (layer != _overlay) return;
            foreach (var (button, part, selected) in tiles)
            {
                button.SetPressedNoSignal(part.Id == selected());
                button.Disabled = part.FromYear > g.Snap.Year;
            }
            preview.Look = new CivicLook(style, material, ornament);
            preview.Frieze = name.Text.Trim();
            var current = g.CitySnap(cityId).Growth!.Civic!;
            var option = current.Found.First(o => o.Type == opt.Type);
            long cost = original != null ? data.RestyleShare.MulRound(original.Capital)
                : data.Capital(data.TypeIndex(opt.Type), InstitutionsData.PartIndex(data.File.Ornaments, ornament));
            long spend = g.Player.Cash + g.Player.CreditLimit;
            string? why = founding ? option.Locked : original!.Style == style && original.Material == material ? "Choose a different style or material." : null;
            if (why == null && spend < cost) why = $"Short by {Ui.Money(cost - spend)} including credit.";
            if (why == null && (name.Text.Trim().Length == 0 || name.Text.Trim().Length > name.MaxLength)) why = $"Use 1 to {name.MaxLength} characters.";
            var service = current.Services.First(s => s.Id == opt.Service);
            facts.Text = $"{service.Name} · {Ui.Qty(opt.Capacity)} places · {Ui.Money(opt.UpkeepPerYear / 12)} monthly upkeep";
            if (founding && current.SitesUsed < current.Sites) facts.Text += $"\nCivic site {current.SitesUsed + 1} of {current.Sites} · The family pays until endowed.";
            go.Text = (founding ? "Found" : "Reface") + " · " + Ui.Money(cost);
            go.Disabled = why != null;
            status.Text = why ?? $"{Ui.Money(g.Player.Cash - cost)} cash left · {Ui.Money(spend - cost)} with credit";
        }
        name.TextChanged += _ => Update();
        go.Pressed += () =>
        {
            Update();
            if (go.Disabled) return;
            if (original != null)
                g.Do(new RestyleInstitutionCommand(g.Tick, g.Me, original.Id, style, material));
            else
                g.Do(new FoundInstitutionCommand(g.Tick, g.Me, cityId, opt.Type, name.Text.Trim(), style, material, ornament));
            CloseOverlay();
        };
        Update();
        g.Changed += Update;
        layer.TreeExiting += () => g.Changed -= Update;
    }
}
