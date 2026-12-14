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
    private bool _familySeats;   // Family tab: false = your family (council), true = country seats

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

    /// <summary>The Family tab's switch between your family and the country seats list.</summary>
    private void BuildFamilyTab(GameSession g)
    {
        Ui.Clear(_familyBody);
        if (g.Snap.Families is null) { FamilyCouncil.Build(_familyBody, g, Refresh); return; }
        var sw = Ui.Row();
        foreach (var (seats, label) in new[] { (false, "Your family"), (true, "Country seats") })
        {
            var b = Ui.Button(label, () => { _familySeats = seats; Refresh(); });
            b.ToggleMode = true;
            b.SetPressedNoSignal(_familySeats == seats);
            sw.AddChild(b);
        }
        if (!_familySeats)
        {
            var inner = new VBoxContainer();
            inner.AddThemeConstantOverride("separation", 8);
            FamilyCouncil.Build(inner, g, Refresh);
            _familyBody.AddChild(sw);
            var mineFam = g.Snap.Families.FirstOrDefault(f => f.Firm == g.Me);
            if (mineFam != null) _familyBody.AddChild(Ui.Button("Go up to the house ›", () => ShowEstate(mineFam.Id), "Your family at home: who is where, and what each is doing"));
            _familyBody.AddChild(inner);
            return;
        }
        _familyBody.AddChild(sw);
        SeatsList(_familyBody, g);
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
