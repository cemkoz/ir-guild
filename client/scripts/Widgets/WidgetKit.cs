using System;
using System.Collections.Generic;
using Godot;

namespace IRGuild.Client.Widgets;

/// <summary>
/// Shared fonts and drawing helpers for the mock-faithful widgets (docs/art/ui-style-guide.md, mocks in
/// client/assets/ui/_mock_v3_*.html). Sizes are the mocks' CSS pixels at 1920×1080, which equal the game's
/// scaled text sizes (Ui.Scale(15) = 18 = the mocks' body size), so widgets use mock numbers directly.
/// Graphics thread owns this folder; screens (Info/, Main, Ledger…) only construct widgets and feed them records.
/// </summary>
public static class Kit
{
    /// <summary>Mock pixels → game units. The project's base viewport is 1600×900 (stretched to the window), the mocks
    /// are 1920×1080, so 1 mock px = 1/1.2 unit and widgets come out pixel-identical to the mocks at 1080p.
    /// Raise towards 1 to enlarge every widget together.</summary>
    public const float U = 1f / 1.2f;

    /// <summary>A mock font size (px) in game units, for Labels built around the widgets.</summary>
    public static int Px(float mockPx) => Mathf.RoundToInt(mockPx * U);

    /// <summary>A Label in a widget font at a mock size, so surrounding text matches the mocks.</summary>
    public static Label Label(string text, Font font, float mockPx, Color color, bool wrap = false)
    {
        var l = new Label { Text = text };
        l.AddThemeFontOverride("font", font);
        l.AddThemeFontSizeOverride("font_size", Px(mockPx));
        l.AddThemeColorOverride("font_color", color);
        if (wrap) { l.AutowrapMode = TextServer.AutowrapMode.WordSmart; l.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; }
        return l;
    }

    private static FontVariation? _serif, _bold, _italic, _boldItalic, _sans, _caps, _display;

    public static Font Serif => _serif ??= Var("LibreCaslonText-Variable.ttf", 400);
    public static Font Bold => _bold ??= Var("LibreCaslonText-Variable.ttf", 700);
    public static Font Italic => _italic ??= Var("LibreCaslonText-Italic-Variable.ttf", 400);
    public static Font BoldItalic => _boldItalic ??= Var("LibreCaslonText-Italic-Variable.ttf", 700);
    /// <summary>Libre Franklin 500 with tabular figures: every number.</summary>
    public static Font Sans => _sans ??= Var("LibreFranklin-Variable.ttf", 500, tnum: true);
    /// <summary>Franklin 500, letter-spaced, for UPPERCASE labels (pass text already upper-cased via <see cref="Up"/>).</summary>
    public static Font Caps => _caps ??= Var("LibreFranklin-Variable.ttf", 500, tnum: true, spacing: 1);
    public static Font Display => _display ??= Var("LibreCaslonDisplay-Regular.ttf", 400);

    private static FontVariation Var(string file, int weight, bool tnum = false, int spacing = 0)
    {
        var ts = TextServerManager.GetPrimaryInterface();
        var v = new FontVariation();
        string path = "res://assets/fonts/" + file;
        if (ResourceLoader.Exists(path)) v.BaseFont = GD.Load<FontFile>(path);
        v.VariationOpentype = new Godot.Collections.Dictionary { { ts.NameToTag("wght"), weight } };
        // Caslon's historical ligatures render "st" as a long-s; modern players read it as a misprint.
        var feats = new Godot.Collections.Dictionary
        {
            { ts.NameToTag("liga"), 0 }, { ts.NameToTag("dlig"), 0 }, { ts.NameToTag("hlig"), 0 },
        };
        if (tnum) feats[ts.NameToTag("tnum")] = 1;
        v.OpentypeFeatures = feats;
        if (spacing != 0) v.SetSpacing(TextServer.SpacingType.Glyph, spacing);
        return v;
    }

    public static string Up(string s) => s.ToUpperInvariant();

    public static float Width(Font f, string s, int size) => f.GetStringSize(s, HorizontalAlignment.Left, -1, size).X;

    /// <summary>Draws text with its baseline at <paramref name="at"/>; returns the x just past it.</summary>
    public static float Text(CanvasItem ci, Font f, int size, Vector2 at, string s, Color c, HorizontalAlignment align = HorizontalAlignment.Left)
    {
        float w = Width(f, s, size);
        float x = align switch { HorizontalAlignment.Right => at.X - w, HorizontalAlignment.Center => at.X - w / 2, _ => at.X };
        ci.DrawString(f, new Vector2(x, at.Y), s, HorizontalAlignment.Left, -1, size, c);
        return x + w;
    }

    /// <summary>Text clipped to a width with an ellipsis.</summary>
    public static void TextFit(CanvasItem ci, Font f, int size, Vector2 at, string s, Color c, float maxWidth)
    {
        if (Width(f, s, size) <= maxWidth) { ci.DrawString(f, at, s, HorizontalAlignment.Left, -1, size, c); return; }
        while (s.Length > 1 && Width(f, s + "…", size) > maxWidth) s = s[..^1];
        ci.DrawString(f, at, s.TrimEnd() + "…", HorizontalAlignment.Left, -1, size, c);
    }

    public enum Dash { Solid, Dashed, Dotted, DashDot, Long, Double, LongShort, DoubleDot }
    public static Dash Pattern(int index) => (Dash)(index % 8);

    /// <summary>A polyline with a dash pattern (the engraved-ledger chart line styles).</summary>
    public static void Line(CanvasItem ci, IReadOnlyList<Vector2> pts, Color c, float width, Dash dash)
    {
        if (pts.Count < 2) return;
        if (dash == Dash.Solid) { ci.DrawPolyline(ToArray(pts), c, width, true); return; }
        float[] pattern = dash switch
        {
            Dash.Dashed => new[] { 7f, 5f },
            Dash.Dotted => new[] { 1.5f, 4f },
            Dash.Long => new[] { 16f, 5f },
            Dash.Double => new[] { 4f, 2f, 4f, 6f },
            Dash.LongShort => new[] { 12f, 4f, 4f, 4f },
            Dash.DoubleDot => new[] { 7f, 3f, 1.5f, 3f, 1.5f, 3f },
            _ => new[] { 8f, 4f, 1.5f, 4f },
        };
        int pi = 0;
        float left = pattern[0];
        bool on = true;
        for (int i = 1; i < pts.Count; i++)
        {
            var a = pts[i - 1];
            var b = pts[i];
            float seg = a.DistanceTo(b);
            float t = 0;
            while (t < seg)
            {
                float step = Mathf.Min(left, seg - t);
                if (on)
                {
                    var p0 = a.Lerp(b, t / seg);
                    var p1 = a.Lerp(b, (t + step) / seg);
                    if (dash == Dash.Dotted || (dash == Dash.DashDot && pi == 2)) ci.DrawCircle((p0 + p1) / 2, width * 0.6f, c);
                    else ci.DrawLine(p0, p1, c, width, true);
                }
                t += step;
                left -= step;
                if (left <= 0.001f) { pi = (pi + 1) % pattern.Length; left = pattern[pi]; on = pi % 2 == 0; }
            }
        }
    }

    public static void Line(CanvasItem ci, Vector2 a, Vector2 b, Color c, float width, Dash dash) => Line(ci, new[] { a, b }, c, width, dash);

    public static void RectLine(CanvasItem ci, Rect2 r, Color c, float width, Dash dash)
    {
        var p = new[] { r.Position, new Vector2(r.End.X, r.Position.Y), r.End, new Vector2(r.Position.X, r.End.Y), r.Position };
        Line(ci, p, c, width, dash);
    }

    /// <summary>Engraver's 45° hatching inside a rectangle (CSS .hatch: 1px lines every 6px).</summary>
    public static void Hatch(CanvasItem ci, Rect2 r, Color c, float spacing = 6, float width = 1)
    {
        float h = r.Size.Y;
        for (float s = -h; s < r.Size.X; s += spacing)
        {
            // Line from (s, bottom) to (s + h, top), clipped to the rect.
            float x0 = s, y0 = h, x1 = s + h, y1 = 0;
            if (x0 < 0) { y0 -= -x0; x0 = 0; }
            if (x1 > r.Size.X) { y1 += x1 - r.Size.X; x1 = r.Size.X; }
            if (x1 <= x0) continue;
            ci.DrawLine(r.Position + new Vector2(x0, y0), r.Position + new Vector2(x1, y1), c, width, true);
        }
    }

    /// <summary>The recessed "well" behind charts and diagrams (panel_well: deep paper, edge rule, faint inner line).</summary>
    public static void Well(CanvasItem ci, Rect2 r)
    {
        ci.DrawRect(r, Palette.PaperDeep);
        ci.DrawRect(r, Palette.InkFaint, false, 1);
        ci.DrawRect(r.Grow(-3), new Color(Palette.PaperEdge, 0.9f), false, 1);
    }

    public static Vector2[] ToArray(IReadOnlyList<Vector2> l)
    {
        var a = new Vector2[l.Count];
        for (int i = 0; i < a.Length; i++) a[i] = l[i];
        return a;
    }

    public static void Circle(CanvasItem ci, Vector2 c, float r, Color stroke, float width, Color? fill = null)
    {
        if (fill is { } f) ci.DrawCircle(c, r, f);
        ci.DrawArc(c, r, 0, Mathf.Tau, 40, stroke, width, true);
    }

    private static readonly Dictionary<string, Texture2D?> Textures = new();

    public static Texture2D? Tex(string path)
    {
        if (Textures.TryGetValue(path, out var t)) return t;
        return Textures[path] = ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
    }

    public static Texture2D? GoodIcon(string good) => SectorGuide.Active.GoodIcon(good);
    public static Texture2D? Icon(string name) => Tex($"res://assets/ui/png/icons/48/{name}.png");
    /// <summary>Building types whose art file has another name (shared with CityView's town plan).</summary>
    public static readonly Dictionary<string, string> BuildingFile = new()
    {
        ["alkali_works"] = "chemical_works", ["dye_works"] = "chemical_works", ["power_station"] = "gasworks",
        ["motor_works"] = "railway_works", ["magneto_works"] = "foundry", ["telephone_exchange"] = "telegraph_office",
        ["coal_pit"] = "colliery", ["import_house"] = "warehouse", ["cutlery_workshop"] = "cutlers_workshop",
        ["iron_forge"] = "puddling_forge", ["steelworks"] = "bessemer_works", ["engineering_works"] = "railway_works",
    };

    public static Texture2D? BuildingArt(string type) =>
        Tex($"res://assets/buildings/{type}.svg") ?? (BuildingFile.TryGetValue(type, out var f) ? Tex($"res://assets/buildings/{f}.svg") : null);

    public static void Picture(CanvasItem ci, Texture2D? tex, Rect2 box, float alpha = 1)
    {
        if (tex == null) return;
        var ts = tex.GetSize();
        float k = Mathf.Min(box.Size.X / ts.X, box.Size.Y / ts.Y);
        ci.DrawTextureRect(tex, new Rect2(box.GetCenter() - ts * k / 2, ts * k), false, new Color(1, 1, 1, alpha));
    }
}

/// <summary>
/// Base for drawn widgets: <see cref="Paint"/> works in mock pixels. <c>Size</c> is shadowed to mock pixels and
/// <see cref="MinMock"/> sets the minimum size in mock pixels; the canvas is scaled by <see cref="Kit.U"/>.
/// </summary>
public abstract partial class MockControl : Control
{
    protected new Vector2 Size => base.Size / Kit.U;
    /// <summary>Minimum size in mock pixels (use instead of CustomMinimumSize).</summary>
    public Vector2 MinMock { set => CustomMinimumSize = value * Kit.U; }

    public override void _Draw()
    {
        DrawSetTransform(Vector2.Zero, 0, new Vector2(Kit.U, Kit.U));
        Paint();
    }

    protected abstract void Paint();
}

/// <summary>How firmly a piece of intelligence is known. Drawn solid / dashed / dotted everywhere.</summary>
public enum Certainty { Confirmed, Likely, Rumour }

/// <summary>A works' standing, as in the build list and Works rows.</summary>
public enum Verdict { Profitable, Marginal, LossMaking }

/// <summary>Section label with trailing rule (mock .fh): "PRICE, TEN YEARS  MONTHLY · BAND SHOWS P10–P90 ———".</summary>
public partial class FieldHead : MockControl
{
    public string Title { get; set; }
    public string Note { get; set; }

    public FieldHead(string title, string note = "")
    {
        Title = title;
        Note = note;
        MinMock = new Vector2(0, 24);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    protected override void Paint()
    {
        float y = 16;
        float x = Kit.Text(this, Kit.Bold, 13, new Vector2(0, y), Kit.Up(Title), Palette.Ink);
        if (Note != "") x = Kit.Text(this, Kit.Caps, 13, new Vector2(x + 12, y), Kit.Up(Note), Palette.InkSoft);
        if (x + 12 < Size.X) DrawLine(new Vector2(x + 12, y - 5), new Vector2(Size.X, y - 5), Palette.PaperEdge, 1);
    }
}

/// <summary>The red "PRICE-CURRENT POSTED / 1 MARCH 1771" stamp, double-ruled and tilted 3°.</summary>
public partial class PostedStamp : MockControl
{
    private readonly string _line, _date;

    public PostedStamp(string line, string date)
    {
        _line = Kit.Up(line);
        _date = Kit.Up(date);
        float w = Mathf.Max(Kit.Width(Kit.Bold, _line, 14) + 2.0f * _line.Length, Kit.Width(Kit.Caps, _date, 12)) + 30;
        MinMock = new Vector2(w, 46);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    protected override void Paint()
    {
        var red = Palette.Vermilion;
        DrawSetTransform(base.Size / 2, Mathf.DegToRad(-3), new Vector2(Kit.U, Kit.U));
        var r = new Rect2(-Size / 2, Size);
        DrawRect(r, red, false, 1);
        DrawRect(r.Grow(-3), red, false, 1);
        // Hand-spaced caps (.14em) for the stamp line.
        float total = 0;
        foreach (char ch in _line) total += Kit.Width(Kit.Bold, ch.ToString(), 14) + 2;
        float x = -total / 2;
        foreach (char ch in _line)
        {
            DrawString(Kit.Bold, new Vector2(x, -2), ch.ToString(), HorizontalAlignment.Left, -1, 14, red);
            x += Kit.Width(Kit.Bold, ch.ToString(), 14) + 2;
        }
        Kit.Text(this, Kit.Caps, 12, new Vector2(0, 14), _date, red, HorizontalAlignment.Center);
        DrawSetTransform(Vector2.Zero, 0, new Vector2(Kit.U, Kit.U));
    }
}
