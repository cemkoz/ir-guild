using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using IRGuild.Client.Widgets;
using IRGuild.Sim.Commands;
using IRGuild.Sim.Dynasty;

namespace IRGuild.Client;

/// <summary>
/// Country seats (Cem-approved mocks graphics/estates/): the house screen (a full sheet below the top bar hosting the
/// graphics-owned EstateHouse widget, with this screen's per-person actions) and the Family tab's list of seats.
/// The map layer is MapSeats.cs.
/// </summary>
public partial class Main
{
    // Existing House, H and country-seat shortcuts also use this switch.
    private bool _showSeats;
    private bool _familySeats
    {
        get => _showSeats;
        set { _showSeats = value; ResetKnowHow(); }
    }

    private string? _knowHowIndustry;
    private Action? _knowHowReturn;

    private void ResetKnowHow()
    {
        _knowHowIndustry = null;
        _knowHowReturn = null;
    }

    private void OpenKnowHow(string industry, Action? returnToPlot = null)
    {
        if (_game?.Experience == null) return;
        _familySeats = false;
        _knowHowIndustry = industry;
        _knowHowReturn = returnToPlot;
        SelectPage(5);
        if (_familyBody.GetParent().GetParent() is ScrollContainer scroll) scroll.ScrollVertical = 0;
    }

    private void ShowEstate(string familyId)
    {
        var g = _game;
        if (g?.Snap.Families?.FirstOrDefault(f => f.Id == familyId) is not { } fam || g.Data.Dynasty is not { } dd) return;
        CloseOverlay();
        _inMenu = false;
        bool mine = fam.Firm == g.Me;

        var dim = new ColorRect { Color = new Color("6b4a2e"), MouseFilter = MouseFilterEnum.Stop };
        dim.SetAnchorsPreset(LayoutPreset.FullRect);
        dim.OffsetTop = TopBarHeight;
        var frame = new PanelContainer();
        var sb = new StyleBoxFlat { BgColor = Palette.Paper, BorderColor = Palette.Ink };
        sb.SetBorderWidthAll(2);
        sb.SetContentMarginAll(Kit.Px(20));
        frame.AddThemeStyleboxOverride("panel", sb);
        frame.SetAnchorsPreset(LayoutPreset.FullRect);
        frame.OffsetLeft = 28; frame.OffsetRight = -28; frame.OffsetTop = 22; frame.OffsetBottom = -22;
        dim.AddChild(frame);
        var col = new VBoxContainer();
        col.AddThemeConstantOverride("separation", Kit.Px(10));
        frame.AddChild(col);

        var head = new HBoxContainer();
        head.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        if (!mine) head.AddChild(Kit.Label("You are visiting: what they do is theirs to decide.", Kit.Italic, 15, Palette.InkSoft));
        var back = Ui.Button("← Back to map", CloseOverlay, "Esc");
        head.AddChild(back);
        col.AddChild(head);

        string? WorksName(long id)
        {
            var b = g.Snap.Buildings.FirstOrDefault(x => x.Id == id);
            return b is null ? null : $"{BuildingName(b.Type)}, {g.City(b.City).Name}";
        }
        var model = EstateHouse.FromFamily(fam, g.Snap.Year, dd.Industries.Select(i => i.Name).ToList(), WorksName, fam.Seat?.Name, fam.Seat?.County);
        IReadOnlyList<EstateAction> Actions(long personId)
        {
            var list = new List<EstateAction>();
            if (!mine) return list;
            var p = fam.Members.FirstOrDefault(m => m.Id == personId);
            if (p is null) return list;
            if (p.Eligible)
                list.Add(new EstateAction(p.Held ? "Let them marry" : "Keep at home", () => { g.Do(new SetMarriageHoldCommand(g.Tick, g.Me, p.Id, !p.Held)); ShowEstate(familyId); }));
            list.Add(new EstateAction("In the family council ›", () => { CloseOverlay(); _familySeats = false; _tabs.CurrentTab = 5; Refresh(); }, list.Count == 0));
            return list;
        }
        var body = EstateHouse.Build(model, null, Actions);
        body.SizeFlagsVertical = SizeFlags.ExpandFill;
        col.AddChild(body);

        AddChild(dim);
        _overlay = dim;
    }

    /// <summary>Three views of the same family card. A scenario without tiers keeps the original council.</summary>
    private void BuildFamilyTab(GameSession g)
    {
        Ui.Clear(_familyBody);
        if (g.Snap.Families is null) { FamilyCouncil.Build(_familyBody, g, Refresh); return; }
        var experience = g.Experience;
        var mine = g.Snap.Families.FirstOrDefault(f => f.Firm == g.Me);
        bool canInspect = experience != null && mine != null && g.Data.Dynasty is { Tiers: true };
        bool know = canInspect && _knowHowIndustry != null;
        var sw = Ui.Row();
        void Tab(string label, bool selected, Action choose)
        {
            var button = Ui.Button(label, choose);
            button.ToggleMode = true;
            button.SetPressedNoSignal(selected);
            sw.AddChild(button);
        }
        Tab("Your family", !_familySeats && !know, () => { _familySeats = false; Refresh(); });
        Tab("Country seats", _familySeats, () => { _familySeats = true; Refresh(); });
        if (canInspect) Tab("Know-how", know, () => OpenKnowHow(_knowHowIndustry ?? "", _knowHowReturn));
        _familyBody.AddChild(sw);
        if (_familySeats) { SeatsList(_familyBody, g); return; }
        if (know) { BuildKnowHow(mine!, g.Data.Dynasty!, experience!); return; }
        var inner = Ui.Column(8);
        FamilyCouncil.Build(inner, g, Refresh);
        if (mine != null) _familyBody.AddChild(Ui.Button("Go up to the house ›", () => ShowEstate(mine.Id), "Your family at home: who is where, and what each is doing"));
        _familyBody.AddChild(inner);
    }

    private void BuildKnowHow(FamilySnapshot house, DynastyData data, ExperienceSnapshot experience)
    {
        static string Value(long pm) => (pm / 1000m).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
        static Label Figure(long pm)
        {
            var amount = Ui.Label(Value(pm), 15, Palette.Ink);
            amount.AddThemeFontOverride("font", Kit.Sans);
            amount.CustomMinimumSize = new Vector2(54, 0);
            amount.HorizontalAlignment = HorizontalAlignment.Right;
            return amount;
        }

        // Finance and carrying contribute related knowledge without having their own buildable works.
        var industries = experience.Industries.Where(i => data.Industries.Any(d => d.Id == i.Id && d.BuildingTypes.Count > 0))
            .OrderByDescending(i => i.Works > 0 || i.OwnPermille > 0).ThenByDescending(i => i.OwnPermille).ToList();
        var selected = industries.FirstOrDefault(i => i.Id == _knowHowIndustry) ?? industries.FirstOrDefault();
        if (selected == null) { _familyBody.AddChild(Ui.Label("No industrial trades in this scenario.")); return; }
        _knowHowIndustry = selected.Id;
        long second = Experience.Threshold(data, 2).MulRound(1000);
        long top = Experience.Threshold(data, 3).MulRound(1000);
        _familyBody.AddChild(Ui.Row(Ui.Label($"The {house.Surname} family", 19, Palette.Ink, true), Ui.Caps("Know-how by trade")));
        _familyBody.AddChild(Ui.Rule());
        _familyBody.AddChild(Ui.Label($"I   Workshop and pit       II   Works  {Value(second)}       III   Great works  {Value(top)}", 14, Palette.InkSoft, true));

        Control Meter(IndustryKnowHowSnapshot trade)
        {
            var bar = KnowBar(trade.OwnPermille, trade.SpilloverPermille, 1000, trade.Works > 0 ? trade.PracticeCeilingPermille : 0);
            bar.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            bar.MouseFilter = MouseFilterEnum.Ignore;
            return bar;
        }

        foreach (var trade in industries)
        {
            bool active = selected.Id == trade.Id;
            var name = Ui.Label(trade.Name, 15, active ? Palette.Prussian : Palette.Ink, true);
            name.SizeFlagsStretchRatio = 1.35f;
            var arrow = Ui.Label(active ? "▾" : "›", 15, Palette.InkSoft);
            arrow.CustomMinimumSize = new Vector2(14, 0);
            arrow.HorizontalAlignment = HorizontalAlignment.Center;
            var row = Ui.Row(name, Meter(trade), Figure(trade.OwnPermille), arrow);
            row.MouseFilter = MouseFilterEnum.Ignore;
            var card = new PanelContainer
            {
                FocusMode = FocusModeEnum.All, MouseFilter = MouseFilterEnum.Stop, MouseDefaultCursorShape = CursorShape.PointingHand,
                AccessibilityName = $"{trade.Name}, family know-how {Value(trade.OwnPermille)}"
            };
            void Face(bool highlight) => card.AddThemeStyleboxOverride("panel", Folio.RowBox(active || highlight));
            Face(false);
            card.AddChild(row);
            card.MouseEntered += () => Face(true);
            card.MouseExited += () => Face(card.HasFocus());
            card.FocusEntered += () => Face(true);
            card.FocusExited += () => Face(false);
            card.GuiInput += input =>
            {
                if (input is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } && !input.IsActionPressed("ui_accept")) return;
                card.AcceptEvent();
                if (trade.Id == _knowHowIndustry) return;
                _knowHowIndustry = trade.Id;
                BuildFamilyTab(_game!);
            };
            _familyBody.AddChild(card);
        }

        var paper = new PanelContainer();
        paper.AddThemeStyleboxOverride("panel", UiTheme.Box(Palette.PaperLight, Palette.PaperEdge, 1, 0, 13, 11));
        var details = Ui.Column(7);
        paper.AddChild(details);
        _familyBody.AddChild(paper);
        details.AddChild(Ui.Row(Ui.Label(selected.Name, 18, Palette.Ink, true), Figure(selected.OwnPermille)));
        details.AddChild(Meter(selected));
        if (selected.SpilloverPermille > 0 && selected.SpilloverFrom is { } from)
        {
            string source = experience.Industries.FirstOrDefault(i => i.Id == from)?.Name ?? from;
            details.AddChild(Ui.Label($"Striped band   +{Value(selected.SpilloverPermille)} from {source} · tier II only", 14, Palette.Prussian, true));
        }
        else details.AddChild(Ui.Label("No help from related trades.", 14, Palette.InkSoft, true));

        details.AddChild(Ui.Rule());
        if (selected.Works > 0)
        {
            details.AddChild(Ui.Label($"Your works can teach up to {Value(selected.PracticeCeilingPermille)}.", 15, Palette.Ink, true));
            if (selected.OwnPermille < selected.PracticeCeilingPermille)
                details.AddChild(Ui.Label(FormattableString.Invariant($"{selected.Works} works · learning {selected.LearnRatePermille / 10m:0.#}% of the gap each year."), 14, Palette.InkSoft, true));
            else if (selected.PracticeCeilingPermille < 1000)
                details.AddChild(Ui.Label("Build a higher-tier works to learn more.", 14, Palette.InkSoft, true));
        }
        else
        {
            string hint = selected.OwnPermille < second && selected.OwnPermille + selected.SpilloverPermille >= second
                ? "Related experience opens tier II." : "Build in this trade to start learning.";
            details.AddChild(Ui.Label(hint, 14, Palette.Ink, true));
        }
        if (selected.TopTierSlots > 0 || selected.TopTierUsed > 0)
            details.AddChild(Ui.Label($"Family managers in use   {selected.TopTierUsed} of {selected.TopTierSlots}", 15, Palette.Prussian, true));

        if (_knowHowReturn is { } back)
        {
            var returnButton = Ui.Button("‹ Return to plot", () => { ResetKnowHow(); back(); });
            returnButton.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
            _familyBody.AddChild(returnButton);
        }
    }

    private void SeatsList(VBoxContainer body, GameSession g)
    {
        var fams = g.Snap.Families!.Where(f => !f.Extinct).ToList();
        var heading = Kit.Label("Country seats", Kit.Bold, 28, Palette.Ink);
        heading.MouseFilter = MouseFilterEnum.Pass;
        heading.TooltipText = "A seat appears on the map when a family buys its first land. The house rises as construction progresses.";
        body.AddChild(heading);
        void Group(string title, IEnumerable<FamilySnapshot> list)
        {
            body.AddChild(Kit.Label(title.ToUpperInvariant(), Kit.Caps, 13, Palette.InkSoft));
            foreach (var f in list) body.AddChild(SeatRow(g, f));
        }
        var mine = fams.Where(f => f.Firm == g.Me);
        var houses = fams.Where(f => f.Firm != null && f.Firm != g.Me).OrderByDescending(f => f.LandFarthings);
        Group("Manufacturing and merchant houses", mine.Concat(houses));
        Group("Old landed families", fams.Where(f => f.Firm == null && f.Seat != null).OrderByDescending(f => f.LandFarthings).Take(8));
    }

    private Control SeatRow(GameSession g, FamilySnapshot f)
    {
        bool mine = f.Firm == g.Me;
        var card = new PanelContainer { MouseFilter = MouseFilterEnum.Stop, MouseDefaultCursorShape = CursorShape.PointingHand };
        var sb = new StyleBoxFlat { BgColor = mine ? new Color("F5ECD2") : Palette.PaperLight, BorderColor = mine ? Palette.Gilt : Palette.PaperEdge };
        sb.BorderWidthBottom = 1;
        if (mine) sb.BorderWidthLeft = Kit.Px(4);
        sb.SetContentMarginAll(Kit.Px(10));
        card.AddThemeStyleboxOverride("panel", sb);
        string id = f.Id;
        card.FocusMode = FocusModeEnum.All;
        card.AccessibilityName = f.Seat?.Name ?? f.Surname;
        card.TooltipText = $"Visit the {f.Surname} family";
        card.GuiInput += e =>
        {
            if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } || e.IsActionPressed("ui_accept"))
            {
                card.AcceptEvent();
                ShowEstate(id);
            }
        };
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", Kit.Px(12));
        var swatch = new ColorRect { Color = MapView.FamilyColour(f.Surname), CustomMinimumSize = new Vector2(Kit.Px(14), Kit.Px(36)), MouseFilter = MouseFilterEnum.Ignore };
        row.AddChild(swatch);
        var names = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
        names.AddThemeConstantOverride("separation", 0);
        var top = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        top.AddThemeConstantOverride("separation", Kit.Px(8));
        top.AddChild(Kit.Label(f.Seat?.Name ?? "No seat yet", Kit.Bold, 20, f.Seat == null ? Palette.InkSoft : Palette.Ink, true));
        if (f.Seat != null)
        {
            var (t, c) = f.House switch { "built" => ("BUILT", Palette.Prussian), "building" => ("BUILDING", Palette.Umber), _ => ("LAND ONLY", Palette.InkFaint) };
            var tag = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkCenter };
            var ts = new StyleBoxFlat { BgColor = new Color(c, 0.06f), BorderColor = c };
            ts.SetBorderWidthAll(1);
            ts.ContentMarginLeft = ts.ContentMarginRight = Kit.Px(5);
            tag.AddThemeStyleboxOverride("panel", ts);
            tag.AddChild(Kit.Label(t, Kit.Caps, 11, c));
            top.AddChild(tag);
        }
        names.AddChild(top);
        var firm = f.Firm != null ? g.Snap.Firms.FirstOrDefault(x => x.Id == f.Firm)?.Name : null;
        var bits = new List<string> { firm ?? f.Surname };
        if (mine) bits.Add("you");
        if (f.Seat != null) bits.Add(f.Seat.County);
        if (f.Title > 0) bits.Add("titled");
        else if (f.Seats > 0) bits.Add("MP");
        else if (f.Magistrate) bits.Add("magistrate");
        names.AddChild(Kit.Label(string.Join(" · ", bits), Kit.Serif, 15, Palette.InkSoft, true));
        row.AddChild(names);
        var land = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        land.AddThemeConstantOverride("separation", 0);
        var ll = Kit.Label(Ui.Money(f.LandFarthings), Kit.Bold, 18, Palette.Ink);
        ll.HorizontalAlignment = HorizontalAlignment.Right;
        land.AddChild(ll);
        var lw = Kit.Label("land", Kit.Italic, 13, Palette.InkSoft);
        lw.HorizontalAlignment = HorizontalAlignment.Right;
        land.AddChild(lw);
        row.AddChild(land);
        card.AddChild(row);
        return card;
    }
}
