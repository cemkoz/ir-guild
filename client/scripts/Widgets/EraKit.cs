using Godot;

namespace IRGuild.Client.Widgets;

/// <summary>
/// Era UI kits (docs/art/art-direction.md §5). The palette is constant; ornament, rule weight and display type move
/// at the same boundaries as the town editions: I 1770–1814 copperplate, II 1815–1847 steel engraving,
/// III 1848–1879 High Victorian lithograph, IV 1880– chromolithograph and poster.
/// Assets: res://assets/ui/era/era{n}_corner.svg (64², top-left) and era{n}_rule.svg (480×18), from tools/art/ui/era_kits.py.
/// Honours CityView.PeriodEditions (off ⇒ always era I).
/// </summary>
public sealed record EraKit(int N, string Name, Color Accent, Color Border, int BorderWidth, int Radius, Font TitleFont, bool TitleCaps,
    Texture2D Corner, Texture2D Rule)
{
    private static readonly EraKit?[] Cache = new EraKit?[5];

    public static int EraOf(int year) => !CityView.PeriodEditions ? 1 : year >= 1880 ? 4 : year >= 1848 ? 3 : year >= 1815 ? 2 : 1;

    public static EraKit For(int year) => Get(EraOf(year));

    public static EraKit Get(int n)
    {
        if (Cache[n] is { } k) return k;
        var corner = GD.Load<Texture2D>($"res://assets/ui/era/era{n}_corner.svg");
        var rule = GD.Load<Texture2D>($"res://assets/ui/era/era{n}_rule.svg");
        return Cache[n] = n switch
        {
            1 => new EraKit(1, "Copperplate", Palette.Gilt, Palette.InkSoft, 1, 2, Kit.Display, false, corner, rule),
            2 => new EraKit(2, "Steel engraving", Palette.Ink, Palette.Ink, 2, 0, Kit.Display, true, corner, rule),
            3 => new EraKit(3, "High Victorian", Palette.Madder, Palette.Ink, 2, 0, Kit.Bold, false, corner, rule),
            _ => new EraKit(4, "Chromolithograph", Palette.Prussian, Palette.Prussian, 3, 0, Kit.Sans, true, corner, rule),
        };
    }

    /// <summary>Panel stylebox for this era (paper fill, era border).</summary>
    public StyleBoxFlat Panel(Color? bg = null)
    {
        var sb = new StyleBoxFlat { BgColor = bg ?? Palette.Paper, BorderColor = Border };
        sb.SetBorderWidthAll(BorderWidth);
        sb.SetCornerRadiusAll(Radius);
        sb.SetContentMarginAll(14);
        return sb;
    }

    /// <summary>Draws the four corner ornaments inside a rect (size in px, default 28).</summary>
    public void DrawCorners(CanvasItem ci, Rect2 r, float size = 40)
    {
        var s = new Vector2(size, size);
        foreach (var (at, flip) in new[] { (r.Position, new Vector2(1, 1)), (new Vector2(r.End.X, r.Position.Y), new Vector2(-1, 1)),
                                           (new Vector2(r.Position.X, r.End.Y), new Vector2(1, -1)), (r.End, new Vector2(-1, -1)) })
        {
            ci.DrawSetTransform(at, 0, flip);
            ci.DrawTextureRect(Corner, new Rect2(Vector2.Zero, s), false);
        }
        ci.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    /// <summary>A section rule control (full width, 15 px tall) for under headings.</summary>
    public Control RuleControl() => new TextureRect
    {
        Texture = Rule, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale,
        CustomMinimumSize = new Vector2(0, 15), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
    };
}

/// <summary>A panel that dresses itself in the era kit: era border plus corner ornaments.</summary>
public partial class EraPanel : PanelContainer
{
    private EraKit _kit = EraKit.Get(1);
    public EraKit Kit_ { get => _kit; set { _kit = value; AddThemeStyleboxOverride("panel", value.Panel()); QueueRedraw(); } }
    public override void _Ready() => AddThemeStyleboxOverride("panel", _kit.Panel());
    public override void _Draw() => _kit.DrawCorners(this, new Rect2(Vector2.One * 3, Size - Vector2.One * 6));
}
