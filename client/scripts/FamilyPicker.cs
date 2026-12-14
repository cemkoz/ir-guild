using System;
using System.Linq;
using Godot;
using IRGuild.Client.Widgets;
using IRGuild.Sim;
using IRGuild.Sim.Data;

namespace IRGuild.Client;

public partial class Main
{
    private bool CompactHouse => GetWindow().ContentScaleSize.Y is > 0 and < 920;

    // The same engraved sheet holds a single-player family or the houses in a room.
    private VBoxContainer HouseSheet(string heading, string title, Control? field = null, bool wide = false)
    {
        CloseOverlay();
        _inMenu = true;
        var root = new Control { MouseFilter = MouseFilterEnum.Stop };
        root.SetAnchorsPreset(LayoutPreset.FullRect);
        var backdrop = new TextureRect { Texture = Tex(TourDir + "red-bank.png"),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered };
        backdrop.SetAnchorsPreset(LayoutPreset.FullRect);
        root.AddChild(backdrop);
        root.AddChild(new ColorRect { Color = new Color("11202b42"), AnchorRight = 1, AnchorBottom = 1 });
        // Window size and zoom can change after the sheet opens. Keep the bottom actions reachable.
        var centre = new CenterContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        var viewport = Ui.Scroll(centre);
        viewport.SetAnchorsPreset(LayoutPreset.FullRect);
        viewport.FollowFocus = true;
        root.AddChild(viewport);
        var sheet = new PanelContainer { CustomMinimumSize = new Vector2(wide ? 1490 : 1100, 0) };
        sheet.AddThemeStyleboxOverride("panel", Nine("panel_sheet.png", 12, 0));
        centre.AddChild(sheet);
        var col = Ui.Column(CompactHouse ? 6 : 14);
        sheet.AddChild(Ui.Pad(col, CompactHouse ? 14 : 30));
        var top = Ui.Column(0);
        top.AddChild(Kit.Label(heading.ToUpperInvariant(), Kit.Caps, 16, Palette.InkSoft));
        top.AddChild(Kit.Label(title, Kit.Display, CompactHouse ? 39 : 52, Palette.Ink));
        var row = Ui.Row(top);
        if (field != null)
        {
            field.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            row.AddChild(field);
        }
        col.AddChild(row);
        col.AddChild(Ui.Rule());
        AddChild(root);
        _overlay = root;
        return col;
    }

    private static string FamilySummary(GameData data, ResolvedStart family)
    {
        var tradeId = family.Spec.Expertise ?? StartSpec.PresetDefaults(data, family.Spec.Preset).Expertise;
        string? trade = StartSpec.Expertises(data).FirstOrDefault(t => t.Id == tradeId)?.Name;
        return $"{family.Preset.Name} · {data.Cities[family.HomeCity].Name}" + (trade == null ? "" : $" · {trade}");
    }

    private static Control FamilyField(string title, Control input)
    {
        var field = Ui.Column(5);
        field.AddChild(Kit.Label(title.ToUpperInvariant(), Kit.Caps, 15, Palette.InkSoft));
        input.CustomMinimumSize = new Vector2(input.CustomMinimumSize.X, 36);
        input.AddThemeFontOverride("font", Kit.Serif);
        input.AddThemeFontSizeOverride("font_size", Kit.Px(21));
        field.AddChild(input);
        return field;
    }

    private static Control FamilyChoice(string title, string[] labels, int selected, Action<int> pick)
    {
        var menu = new OptionButton { FitToLongestItem = false };
        menu.AddThemeStyleboxOverride("normal", UiTheme.Box(Palette.PaperLight, Palette.PaperEdge, 1, 0, 10, 4));
        menu.AddThemeConstantOverride("modulate_arrow", 1);
        foreach (var label in labels) menu.AddItem(label);
        menu.Select(selected);
        menu.ItemSelected += i => pick((int)i);
        return FamilyField(title, menu);
    }

    private static TextureRect TownEngraving(string town) => new()
    {
        Texture = Png($"res://assets/ui/towns/{town}.svg"),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        CustomMinimumSize = new Vector2(0, 116),
    };

    // Keep drafts local. In a lobby the enclosing sheet submits once, when a player confirms.
    private Control FamilyPicker(GameData data, StartSpec initial, Action<StartSpec> changed)
    {
        bool compact = CompactHouse;
        var body = Ui.Column(compact ? 7 : 13);
        // Reserve room for the sale note and wrapped know-how so a move never shifts the controls.
        var preview = new PanelContainer { CustomMinimumSize = new Vector2(0, compact ? 236 : 310) };
        preview.AddThemeStyleboxOverride("panel", UiTheme.Box(Palette.PaperLight, Palette.PaperEdge, 1, 0, 20, compact ? 6 : 15));

        void ShowPreset(StartSpec start)
        {
            Ui.Clear(body);
            var cards = new HBoxContainer();
            cards.AddThemeConstantOverride("separation", 16);
            foreach (var opt in data.Scenario.StartOptions)
            {
                bool selected = opt.Id == start.Preset;
                var card = ChoiceCard(selected, () =>
                {
                    if (selected) return;
                    ShowPreset(new StartSpec(opt.Id));
                });
                card.AccessibilityName = opt.Name;
                var box = new StyleBoxFlat { BgColor = selected ? new Color("cbd6d4") : Palette.PaperLight,
                    BorderColor = selected ? Palette.Prussian : Palette.PaperEdge };
                box.SetContentMarginAll(12);
                box.SetBorderWidthAll(selected ? 2 : 1);
                card.AddThemeStyleboxOverride("panel", box);
                card.FocusEntered += () => box.BorderColor = Palette.Prussian;
                card.FocusExited += () => box.BorderColor = selected ? Palette.Prussian : Palette.PaperEdge;
                var text = Ui.Column(4);
                text.Alignment = BoxContainer.AlignmentMode.Center;
                string works = opt.Buildings.Length == 0 ? "NO WORKS" : $"{opt.Buildings.Length} WORKS";
                text.AddChild(Kit.Label($"{Ui.Money(opt.Cash)} · {works}", Kit.Caps, 15, Palette.InkSoft));
                text.AddChild(Kit.Label(opt.Name, Kit.Bold, 25, selected ? Palette.Prussian : Palette.Ink, true));
                string desc = opt.Buildings.Length == 0 ? "Ready money for your first venture."
                    : string.Join(" & ", opt.Buildings.Select(b => data.BuildingTypes[b.Type].Name));
                text.AddChild(Kit.Label(desc, Kit.Serif, 18, Palette.InkSoft, true));
                var art = new TextureRect { Texture = Png($"res://assets/menu/png/2x/start_{opt.Id}.png"),
                    ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
                    TextureFilter = TextureFilterEnum.Linear, CustomMinimumSize = new Vector2(182, compact ? 88 : 108), MouseFilter = MouseFilterEnum.Ignore };
                card.AddChild(Ui.Row(art, text));
                cards.AddChild(card);
            }
            body.AddChild(cards);

            var defaults = StartSpec.PresetDefaults(data, start.Preset);
            var towns = StartSpec.Towns(data).OrderByDescending(t => t.Id == defaults.Town).ToArray();
            var trades = StartSpec.Expertises(data).ToArray();
            var options = new HBoxContainer();
            options.AddThemeConstantOverride("separation", 16);
            void Update(StartSpec next)
            {
                var family = next.Resolve(data);
                start = family.Spec;
                changed(start);
                Ui.Clear(preview);
                preview.AddChild(OpeningPosition(data, family));
            }
            options.AddChild(FamilyChoice("Home town", towns.Select(t => t.Name + (t.Id == defaults.Town ? " (family seat)" : "")).ToArray(),
                Array.FindIndex(towns, t => t.Id == (start.Town ?? defaults.Town)), i => Update(start with { Town = towns[i].Id })));
            if (trades.Length > 0)
                options.AddChild(FamilyChoice("Head’s trade", trades.Select(t => t.Name).ToArray(),
                    Array.FindIndex(trades, t => t.Id == (start.Expertise ?? defaults.Expertise)), i => Update(start with { Expertise = trades[i].Id })));
            body.AddChild(options);
            const string hint = "Changing trade transfers the family’s skill without increasing it.";
            if (compact) options.TooltipText = hint;
            else body.AddChild(Kit.Label(hint, Kit.Serif, 18, Palette.InkSoft));
            Update(start);
        }

        ShowPreset(initial);
        var col = Ui.Column(compact ? 7 : 15);
        col.AddChild(body);
        col.AddChild(preview);
        return col;
    }

    private static Control OpeningPosition(GameData data, ResolvedStart family)
    {
        var home = data.Cities[family.HomeCity];
        var place = Ui.Column(4);
        place.Alignment = BoxContainer.AlignmentMode.Center;
        place.SizeFlagsStretchRatio = .8f;
        place.AddChild(TownEngraving(home.Id));
        var town = Kit.Label(home.Name, Kit.Display, 36, Palette.Ink);
        town.HorizontalAlignment = HorizontalAlignment.Center;
        place.AddChild(town);

        var figures = Ui.Column(6);
        figures.Alignment = BoxContainer.AlignmentMode.Center;
        figures.AddChild(Kit.Label("OPENING POSITION · 1770", Kit.Caps, 16, Palette.Ink));
        figures.AddChild(Ui.Rule());
        var head = family.Family?.Members.FirstOrDefault(m => m.Role == "head");
        string works = family.Buildings.Length == 0 ? "None" : string.Join(" & ", family.Buildings.Select(b => data.BuildingTypes[b.Type].Name));
        var facts = Ui.Row(Kit.Label("Cash", Kit.Serif, 18, Palette.Ink), Kit.Label(Ui.Money(family.Cash), Kit.Sans, 19, Palette.Ink),
            Ui.Spacer(6), Kit.Label("Works", Kit.Serif, 18, Palette.Ink), Kit.Label(works, Kit.Serif, 18, Palette.Ink, true));
        if (head != null) facts.AddChild(Kit.Label($"{head.Name} · {head.Age}", Kit.Sans, 18, Palette.Ink));
        figures.AddChild(facts);
        figures.AddChild(Ui.Rule());

        // Resolve already counted any sale in the opening balance. Match each retained work once.
        var kept = family.Buildings.ToList();
        foreach (var (city, type) in family.Preset.Buildings)
        {
            var dest = city == family.Preset.HomeCity ? family.HomeCity : city;
            if (kept.Remove((dest, type))) continue;
            var building = data.BuildingTypes[type];
            var site = data.Cities[dest];
            int resource = building.RequiresResource;
            string reason = resource >= 0 && !site.HasResource[resource]
                ? $"{site.Name} has no {data.Goods[resource].Name.ToLowerInvariant()} deposit."
                : $"{site.Name} has no suitable plot.";
            string note = $"{reason} Selling the {building.Name.ToLowerInvariant()} adds {Ui.Money(building.BuildCostFarthings)} to your starting cash.";
            var sale = Kit.Label(note, Kit.Serif, 19, Palette.InkSoft, true);
            sale.AddThemeStyleboxOverride("normal", UiTheme.Box(Palette.Paper, Palette.PaperEdge, 0, 0, 10, 6));
            place.AddChild(sale);
        }

        if (head?.KnowHow.Count > 0)
        {
            var tradeId = family.Spec.Expertise ?? StartSpec.PresetDefaults(data, family.Spec.Preset).Expertise;
            var best = StartSpec.Expertises(data).Where(t => head.KnowHow.ContainsKey(t.Id))
                .OrderByDescending(t => head.KnowHow[t.Id]).ThenByDescending(t => t.Id == tradeId).Take(2);
            foreach (var trade in best)
            {
                bool selected = trade.Id == tradeId;
                var name = Kit.Label(trade.Name, selected ? Kit.Bold : Kit.Serif, selected ? 21 : 18,
                    selected ? Palette.Prussian : Palette.InkSoft);
                name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                figures.AddChild(Ui.Row(name, Kit.Label(FormattableString.Invariant($"{head.KnowHow[trade.Id]:0.00}"),
                    Kit.Sans, selected ? 20 : 18, selected ? Palette.Prussian : Palette.InkSoft)));
            }
            if (tradeId != null) AddOpeningWorks(figures, data, family, tradeId);
        }
        var row = Ui.Row(place, new VSeparator(), figures);
        row.AddThemeConstantOverride("separation", 20);
        return row;
    }

    // Use the same opening permissions as the plot card. This throwaway world never advances,
    // sends a lobby command or reads the current campaign. A skill opens a type, not every site.
    private static void AddOpeningWorks(VBoxContainer figures, GameData data, ResolvedStart family, string tradeId)
    {
        var snap = new Simulation(data, 1, family.Spec.ToString(), aiHouses: 0).Snapshot();
        var ability = snap.Experience?.FirstOrDefault(e => e.Firm == Simulation.PlayerFirmId);
        if (ability == null) return;

        bool InUse(IRGuild.Sim.Data.BuildingType type)
        {
            var outputs = data.Recipes[type.Recipe].Outputs;
            if (outputs.All(q => snap.Goods[q.Good].Status == GoodStatus.NotYet)) return false;
            var methods = (snap.Technologies ?? Array.Empty<TechnologySnapshot>()).Where(m => m.BuildingType == type.Id).ToArray();
            return methods.Length > 0 ? methods.Any(m => m.Available && !m.BackgroundOnly && !m.Obsolete)
                : outputs.All(q => data.Goods[q.Good].FromYear <= snap.Year);
        }

        var opened = ability.Build.Where(g => g.Industry == tradeId && g.Ok && g.NeedPermille > 0)
            .OrderBy(g => g.Tier).Select(g => data.BuildingTypes[data.BuildingTypeIndex(g.BuildingType)]).Where(InUse).ToArray();
        figures.AddChild(Ui.Rule());
        figures.AddChild(Kit.Label("OPENED BY THIS TRADE", Kit.Caps, 15, Palette.InkSoft));
        if (opened.Length == 0)
        {
            figures.AddChild(Kit.Label("No extra works in this trade at the start.", Kit.Serif, 18, Palette.InkSoft));
            return;
        }

        var list = new HFlowContainer();
        list.AddThemeConstantOverride("h_separation", 14);
        foreach (var type in opened)
        {
            var icon = new TextureRect { Texture = Kit.BuildingArt(type.Id), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, CustomMinimumSize = new Vector2(30, 28) };
            list.AddChild(Ui.Row(icon, Kit.Label(type.Name, Kit.Serif, 18, Palette.Ink)));
        }
        figures.AddChild(list);
        var industry = ability.Industries.FirstOrDefault(i => i.Id == tradeId);
        int spare = industry == null ? 0 : industry.TopTierSlots - industry.TopTierUsed;
        string note = opened.Any(t => t.Tier == 3) && spare > 0
            ? $"Family capacity · {spare} great works · Plot and cost still apply."
            : "Workshops need no prior experience.";
        figures.AddChild(Kit.Label(note, Kit.Serif, 17, Palette.InkSoft));
    }
}
