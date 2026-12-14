using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using IRGuild.Client.Widgets;
using IRGuild.Sim.Dynasty;

namespace IRGuild.Client;

/// <summary>
/// Country seats on the Britain map (Cem-approved mock graphics/estates/estate-map-mock.png): a layer toggle,
/// each family's seat (EstateHouse.DrawSeat, graphics-owned) with its name, a hover card, and a click to the house.
/// Seats of firm-backed families and yours always show; old landed families only when prominent (σ ≥ 1.5).
/// </summary>
public partial class MapView
{
    public bool ShowSeats { get; set; } = true;
    public event Action<string>? SeatClicked;
    private string? _hoverSeat;
    private PanelContainer? _seatCard;
    private Button? _layerBtn;

    private const long ProminentSigmaPermille = 1500;

    private IEnumerable<FamilySnapshot> ShownSeats()
    {
        if (!ShowSeats || _game?.Snap.Families is not { } fams) return Enumerable.Empty<FamilySnapshot>();
        return fams.Where(f => !f.Extinct && f.Seat != null && (f.Firm != null || f.SigmaPermille >= ProminentSigmaPermille));
    }

    /// <summary>Screen position of a seat, nudged off any home town marker it would sit on.</summary>
    private Vector2 SeatPos(FamilySnapshot f)
    {
        var p = ToScreen(new Vector2(f.Seat!.MapX, f.Seat.MapY));
        if (_game == null) return p;
        const float clear = 78f;
        foreach (var c in _game.Snap.Cities)
        {
            if (c.Abroad) continue;
            var q = CityPos(c.Id);
            float d = p.DistanceTo(q);
            if (d >= clear) continue;
            var dir = d < 1f ? new Vector2(-0.7f, 0.7f).Normalized() : (p - q) / d;
            p = q + dir * clear;
        }
        return p;
    }

    /// <summary>A family's colour for its pennant: stable from the surname.</summary>
    public static Color FamilyColour(string surname)
    {
        Color[] pal = { Palette.Prussian, Palette.Madder, Palette.SapGreen, Palette.Umber, Palette.Verdigris, Palette.Ochre, Palette.Soot, Palette.Vermilion };
        int h = 0;
        foreach (char ch in surname) h = (h * 31 + ch) & 0x7fffffff;
        return pal[h % pal.Length];
    }

    private string? SeatAt(Vector2 pos)
    {
        string? best = null;
        float bestD = float.MaxValue;
        foreach (var f in ShownSeats())
        {
            float d = SeatPos(f).DistanceTo(pos + new Vector2(0, 0));
            if (d < 30 && d < bestD) { best = f.Id; bestD = d; }
        }
        return best;
    }

    private void EnsureLayerToggle()
    {
        if (_layerBtn != null || _game?.Snap.Families is null) return;
        _layerBtn = new Button { ToggleMode = true, ButtonPressed = ShowSeats, FocusMode = FocusModeEnum.None, Position = new Vector2(14, 12) };
        void Label() => _layerBtn!.Text = "Country seats " + (ShowSeats ? "✓" : "○");
        Label();
        _layerBtn.Toggled += on => { ShowSeats = on; Label(); _hoverSeat = null; UpdateSeatCard(); QueueRedraw(); };
        AddChild(_layerBtn);
    }

    private void DrawSeats()
    {
        EnsureLayerToggle();
        if (_game is null) return;
        var font = Kit.Serif;
        var ital = Kit.Italic;
        foreach (var f in ShownSeats())
        {
            bool mine = f.Firm == _game.Me;
            bool big = mine || f.Firm != null;
            var p = SeatPos(f);
            float sc = (big ? 0.62f : 0.48f) * (f.Id == _hoverSeat ? 1.12f : 1f);
            EstateHouse.DrawSeat(this, p, sc, HouseColours.For(_game, f.Firm) ?? FamilyColour(f.Surname), f.House, mine);
            int ns = Ui.Scale(big ? 14 : 12), ss = Ui.Scale(11);
            string name = f.Seat!.Name + (f.House == "building" ? " · building" : "");
            var nsz = font.GetStringSize(name, HorizontalAlignment.Left, -1, ns);
            DrawString(font, p + new Vector2(-nsz.X / 2, 30 * sc + ns), name, HorizontalAlignment.Left, -1, ns, Palette.Ink);
            var ssz = ital.GetStringSize(f.Surname, HorizontalAlignment.Left, -1, ss);
            DrawString(ital, p + new Vector2(-ssz.X / 2, 30 * sc + ns + ss + 2), f.Surname, HorizontalAlignment.Left, -1, ss, Palette.InkSoft);
        }
    }

    /// <summary>Hover card: seat, county, house, land, standing, office (mock's lower-left card).</summary>
    private void UpdateSeatCard()
    {
        _seatCard?.QueueFree();
        _seatCard = null;
        if (_hoverSeat is null || _game?.Snap.Families?.FirstOrDefault(x => x.Id == _hoverSeat) is not { Seat: { } seat } f) return;
        bool mine = f.Firm == _game.Me;
        var card = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
        var sb = new StyleBoxFlat { BgColor = Palette.PaperLight, BorderColor = Palette.PaperEdge, ShadowColor = new Color(0, 0, 0, 0.18f), ShadowSize = 4 };
        sb.SetBorderWidthAll(1);
        sb.SetContentMarginAll(Kit.Px(14));
        card.AddThemeStyleboxOverride("panel", sb);
        var col = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        col.AddThemeConstantOverride("separation", Kit.Px(4));
        col.AddChild(Kit.Label(seat.Name, Kit.Bold, 21, Palette.Ink));
        col.AddChild(Kit.Label($"{seat.County} · seat of the {f.Surname}s" + (mine ? " · yours" : ""), Kit.Italic, 15, Palette.InkSoft));
        void Row(string k, string v, Color? c = null)
        {
            var r = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            var kl = Kit.Label(k, Kit.Italic, 15, Palette.InkSoft);
            kl.CustomMinimumSize = new Vector2(Kit.Px(90), 0);
            r.AddChild(kl);
            var vl = Kit.Label(v, Kit.Serif, 16, c ?? Palette.Ink);
            vl.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            vl.HorizontalAlignment = HorizontalAlignment.Right;
            r.AddChild(vl);
            col.AddChild(r);
        }
        Row("House", f.House switch { "built" => "built", "building" => "building", _ => "none yet" });
        Row("Land", Ui.Money(f.LandFarthings) + $" · {f.LandMaturePermille / 10}% settled");
        if (f.LandRentLastYear > 0) Row("Rents", "+" + Ui.Money(f.LandRentLastYear) + " a year", Palette.ProfitText);
        Row("Standing", f.Rank + (f.StatusTrendMilli > 0 ? " · rising" : f.StatusTrendMilli < 0 ? " · falling" : ""));
        string office = string.Join(" · ", new[] { f.Title > 0 ? "titled" : null, f.Seats > 0 ? "in Parliament" : null, f.Magistrate ? "magistrate" : null }.Where(s => s != null));
        if (office.Length > 0) Row("Office", office);
        col.AddChild(Kit.Label("Click to go up to the house", Kit.Italic, 14, Palette.InkSoft));
        card.AddChild(col);
        card.Position = new Vector2(14, Size.Y - Kit.Px(330));
        card.CustomMinimumSize = new Vector2(Kit.Px(360), 0);
        AddChild(card);
        _seatCard = card;
    }

    /// <summary>Hover and click on seats; true when the event was a seat's.</summary>
    private bool SeatInput(InputEvent e, string? cityUnder)
    {
        if (e is InputEventMouseMotion mm)
        {
            var s = cityUnder == null ? SeatAt(mm.Position) : null;
            if (s != _hoverSeat) { _hoverSeat = s; UpdateSeatCard(); QueueRedraw(); }
            if (s != null) MouseDefaultCursorShape = CursorShape.PointingHand;
            return s != null;
        }
        if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false } mb && cityUnder == null && SeatAt(mb.Position) is { } id)
        {
            _hoverSeat = null;
            UpdateSeatCard();
            SeatClicked?.Invoke(id);
            return true;
        }
        return false;
    }
}
