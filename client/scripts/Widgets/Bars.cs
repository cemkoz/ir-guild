using System;
using System.Collections.Generic;
using Godot;

namespace IRGuild.Client.Widgets;

/// <summary>Verdict mark + caps word: ● PROFITABLE (verdigris), ◆ MARGINAL (gamboge), ▼ LOSS-MAKING (vermilion).</summary>
public partial class VerdictPill : MockControl
{
    private readonly Verdict _v;

    public VerdictPill(Verdict v)
    {
        _v = v;
        MinMock = new Vector2(Kit.Width(Kit.Caps, Word, 13) + 22, 20);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    private string Word => _v switch { Verdict.Profitable => "PROFITABLE", Verdict.Marginal => "MARGINAL", _ => "LOSS-MAKING" };

    public static Verdict FromProfit(long profit, long scale) =>
        profit < 0 ? Verdict.LossMaking : profit * 10 < scale ? Verdict.Marginal : Verdict.Profitable;

    protected override void Paint()
    {
        var c = new Vector2(6, Size.Y / 2);
        switch (_v)
        {
            case Verdict.Profitable: Kit.Circle(this, c, 5, Palette.Ink, 1, Palette.Verdigris); break;
            case Verdict.Marginal:
                var d = new[] { c + new Vector2(0, -6), c + new Vector2(6, 0), c + new Vector2(0, 6), c + new Vector2(-6, 0) };
                DrawColoredPolygon(d, Palette.Gamboge);
                DrawPolyline(new[] { d[0], d[1], d[2], d[3], d[0] }, Palette.Ink, 1, true);
                break;
            default: DrawColoredPolygon(new[] { c + new Vector2(-6, -5), c + new Vector2(6, -5), c + new Vector2(0, 5) }, Palette.Vermilion); break;
        }
        Kit.Text(this, Kit.Caps, 13, new Vector2(22, Size.Y / 2 + 5), Word, Palette.Ink);
    }
}

/// <summary>Utilisation: "92%" above an 86×7 bar; verdigris ≥ 75%, gamboge ≥ 50%, vermilion below.</summary>
public partial class UtilBar : MockControl
{
    private readonly float _f;

    public UtilBar(float fraction)
    {
        _f = Mathf.Clamp(fraction, 0, 1);
        MinMock = new Vector2(90, 40);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    protected override void Paint()
    {
        float right = Size.X - 2;
        Kit.Text(this, Kit.Sans, 18, new Vector2(right - 43, 20), $"{Mathf.RoundToInt(_f * 100)}%", Palette.Ink, HorizontalAlignment.Center);
        var bar = new Rect2(right - 86, 27, 86, 7);
        DrawRect(bar, Palette.PaperDeep);
        var fill = _f >= 0.75f ? Palette.Verdigris : _f >= 0.5f ? Palette.Gamboge : Palette.Vermilion;
        DrawRect(new Rect2(bar.Position, new Vector2(bar.Size.X * _f, bar.Size.Y)), fill);
        DrawRect(bar, Palette.InkFaint, false, 1);
    }
}

/// <summary>
/// A low–high range on a fixed scale (build list "£38–£61" profit): track, inked segment from
/// <paramref name="lo"/> to <paramref name="hi"/>, and a tick at <paramref name="mark"/> (e.g. zero or today).
/// </summary>
public partial class RangeBar : MockControl
{
    private readonly double _min, _max, _lo, _hi;
    private readonly double? _mark;

    public RangeBar(double min, double max, double lo, double hi, double? mark = null, float width = 100)
    {
        _min = min; _max = Math.Max(max, min + 1e-9); _lo = lo; _hi = hi; _mark = mark;
        MinMock = new Vector2(width, 16);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    private float X(double v) => (float)((Math.Clamp(v, _min, _max) - _min) / (_max - _min)) * (Size.X - 2) + 1;

    protected override void Paint()
    {
        var track = new Rect2(0, 4, Size.X, 8);
        DrawRect(track, Palette.PaperDeep);
        DrawRect(track, Palette.InkFaint, false, 1);
        float a = X(_lo), b = X(_hi);
        var seg = new Rect2(a, 3, Math.Max(2, b - a), 10);
        DrawRect(seg, _hi < 0 ? Palette.Vermilion : Palette.Verdigris);
        DrawRect(seg, Palette.Ink, false, 1);
        if (_mark is { } m) DrawLine(new Vector2(X(m), 0), new Vector2(X(m), 16), Palette.Ink, 1);
    }
}

/// <summary>Input sourcing: own supply (madder) against market (sea), with a legend line under the bar.</summary>
public partial class SourcingBar : MockControl
{
    private readonly float _own;
    private readonly string _ownLabel, _marketLabel;

    /// <param name="ownLabel">e.g. "35% · 168 lb"</param>
    public SourcingBar(float ownFraction, string ownLabel, string marketLabel)
    {
        _own = Mathf.Clamp(ownFraction, 0, 1); _ownLabel = ownLabel; _marketLabel = marketLabel;
        MinMock = new Vector2(300, 54);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    protected override void Paint()
    {
        var bar = new Rect2(0, 0, Size.X, 22);
        DrawRect(bar, Palette.Sea);
        DrawRect(new Rect2(0, 0, Size.X * _own, 22), Palette.Madder);
        DrawRect(bar, Palette.Ink, false, 1);
        DrawRect(new Rect2(0, 33, 13, 13), Palette.Madder);
        float x = Kit.Text(this, Kit.Bold, 17, new Vector2(18, 46), "Own supply", Palette.Ink);
        Kit.Text(this, Kit.Sans, 15, new Vector2(x + 6, 46), _ownLabel, Palette.Ink);
        float w = Kit.Width(Kit.Sans, _marketLabel, 15);
        float mx = Size.X - w - Kit.Width(Kit.Serif, "Market", 17) - 24;
        DrawRect(new Rect2(mx, 33, 13, 13), Palette.Sea);
        DrawRect(new Rect2(mx, 33, 13, 13), Palette.InkSoft, false, 1);
        float e = Kit.Text(this, Kit.Serif, 17, new Vector2(mx + 18, 46), "Market", Palette.Ink);
        Kit.Text(this, Kit.Sans, 15, new Vector2(e + 6, 46), _marketLabel, Palette.Ink);
    }
}

/// <summary>One token on a <see cref="FlowDiagram"/>: a good icon with its quantity ("120 lb").</summary>
public sealed record FlowToken(string Good, string Quantity);

/// <summary>"What it does": inputs → works → outputs, in a ruled box (build folio mock).</summary>
public partial class FlowDiagram : MockControl
{
    private readonly IReadOnlyList<FlowToken> _in, _out;
    private readonly string _building, _name;

    /// <param name="building">Building type id (art in assets/buildings).</param>
    public FlowDiagram(IReadOnlyList<FlowToken> inputs, string building, string name, IReadOnlyList<FlowToken> outputs)
    {
        _in = inputs; _out = outputs; _building = building; _name = name.ToUpperInvariant();
        MinMock = new Vector2(Math.Max(300, (inputs.Count + outputs.Count) * 90 + 230), 96);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    protected override void Paint()
    {
        var r = new Rect2(Vector2.Zero, Size);
        DrawRect(r, Palette.Paper);
        DrawRect(r.Grow(-0.5f), Palette.PaperEdge, false, 1);
        const float tok = 84, arrow = 44, mill = 104;
        float total = _in.Count * tok + arrow + mill + arrow + _out.Count * tok;
        float x = (Size.X - total) / 2;
        foreach (var t in _in) { Token(x, t); x += tok; }
        Arrow(x); x += arrow;
        Kit.Picture(this, Kit.BuildingArt(_building), new Rect2(x + 22, 12, 60, 44));
        var lines = Wrap(_name, mill);
        for (int i = 0; i < lines.Count; i++)
            Kit.Text(this, Kit.Caps, 12, new Vector2(x + mill / 2, 70 + i * 15), lines[i], Palette.InkSoft, HorizontalAlignment.Center);
        x += mill;
        Arrow(x); x += arrow;
        foreach (var t in _out) { Token(x, t); x += tok; }
    }

    private void Token(float x, FlowToken t)
    {
        Kit.Picture(this, Kit.GoodIcon(t.Good), new Rect2(x + 20, 12, 44, 44));
        Kit.Text(this, Kit.Sans, 15, new Vector2(x + 42, 76), t.Quantity, Palette.Ink, HorizontalAlignment.Center);
    }

    private void Arrow(float x)
    {
        float y = 36;
        DrawLine(new Vector2(x + 4, y), new Vector2(x + 38, y), Palette.Ink, 2.2f, true);
        DrawPolyline(new[] { new Vector2(x + 31, y - 7), new Vector2(x + 39, y), new Vector2(x + 31, y + 7) }, Palette.Ink, 2.2f, true);
    }

    private static List<string> Wrap(string s, float width)
    {
        var lines = new List<string>();
        string cur = "";
        foreach (var w in s.Split(' '))
        {
            string next = cur == "" ? w : cur + " " + w;
            if (cur != "" && Kit.Width(Kit.Caps, next, 12) > width) { lines.Add(cur); cur = w; }
            else cur = next;
        }
        if (cur != "") lines.Add(cur);
        return lines;
    }
}
