using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace IRGuild.Client.Widgets;

/// <summary>One line on a <see cref="BandChart"/>. Values are per x index; null leaves a gap.</summary>
public sealed record ChartSeries(string Name, IReadOnlyList<double?> Values, Color Color, Kit.Dash Dash = Kit.Dash.Solid, float Width = 2.2f);

/// <summary>A dated note on the chart: a dotted rule at x index <paramref name="Index"/> with an italic label.</summary>
public sealed record ChartEvent(int Index, string Label);

/// <summary>
/// The engraved price chart (mock _mock_v3_commodity "Price, ten years" and _mock_ledger_screen Price-Current).
/// Optional P10–P90 band, any number of series in ledger line styles, event notes, a "today" dot with its value,
/// x ticks where <see cref="XLabels"/> is non-null, and a legend row under the plot when there are 2+ series.
/// Usage: new BandChart { XLabels = years, Series = { new("Manchester", vals, Palette.Madder) }, BandLow = p10, BandHigh = p90 }.
/// </summary>
public partial class BandChart : MockControl
{
    public IReadOnlyList<string?> XLabels { get; set; } = Array.Empty<string?>();
    public List<ChartSeries> Series { get; } = new();
    public IReadOnlyList<double>? BandLow { get; set; }
    public IReadOnlyList<double>? BandHigh { get; set; }
    public List<ChartEvent> Events { get; } = new();
    /// <summary>Value labels on the y axis and the today note, e.g. v => $"£{v:0.00}".</summary>
    public Func<double, string> Format { get; set; } = v => $"£{v:0.00}";
    /// <summary>Marks the last value of the first series with a dot and "£4.21 today".</summary>
    public bool ShowToday { get; set; } = true;
    public string TodaySuffix { get; set; } = " today";
    /// <summary>Draws the series names under the plot; on by default when there are two or more series.</summary>
    public bool? Legend { get; set; }
    public double MinimumSpan { get; set; }

    private const float Left = 66, Right = 24, Top = 18, AxisGap = 34, LegendH = 40;

    public BandChart()
    {
        MinMock = new Vector2(320, 252);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    /// <summary>Redraw after changing data.</summary>
    public void Refresh() => QueueRedraw();

    private int Count => Math.Max(XLabels.Count, Series.Count == 0 ? 0 : Series.Max(s => s.Values.Count));

    protected override void Paint()
    {
        bool legend = Legend ?? Series.Count > 1;
        float legendX = 0, legendHeight = legend ? LegendH : 0;
        if (legend)
            foreach (var series in Series)
            {
                float width = 44 + Kit.Width(Kit.Serif, series.Name, 18);
                if (legendX > 0 && legendX + width > Size.X) { legendHeight += 24; legendX = 0; }
                legendX += width + 28;
            }
        var well = new Rect2(Vector2.Zero, new Vector2(Size.X, Size.Y - legendHeight));
        Kit.Well(this, well);
        int n = Count;
        if (n < 2) return;

        var vals = Series.SelectMany(s => s.Values).Where(v => v.HasValue).Select(v => v!.Value).ToList();
        if (BandLow != null) vals.AddRange(BandLow);
        if (BandHigh != null) vals.AddRange(BandHigh);
        if (vals.Count == 0) return;
        double min = vals.Min(), max = vals.Max();
        double pad = Math.Max(0, MinimumSpan - (max - min)) / 2;
        var (lo, hi, step) = NiceRange(min - pad, max + pad);

        var plot = new Rect2(Left, Top, well.Size.X - Left - Right, well.Size.Y - Top - AxisGap);
        float X(double i) => plot.Position.X + (float)(i / (n - 1)) * plot.Size.X;
        float Y(double v) => plot.End.Y - (float)((v - lo) / (hi - lo)) * plot.Size.Y;

        // Grid and y labels.
        for (double v = lo; v <= hi + step / 2; v += step)
        {
            float y = Y(v);
            Kit.Line(this, new Vector2(plot.Position.X, y), new Vector2(plot.End.X, y), Palette.InkFaint, 0.8f, Kit.Dash.Dashed);
            Kit.Text(this, Kit.Sans, 14, new Vector2(Left - 10, y + 5), Format(v), Palette.InkSoft, HorizontalAlignment.Right);
        }
        // X axis and ticks.
        DrawLine(new Vector2(plot.Position.X, plot.End.Y + 6), new Vector2(plot.End.X, plot.End.Y + 6), Palette.InkSoft, 1);
        float lastLabelEnd = float.MinValue;
        for (int i = 0; i < XLabels.Count && i < n; i++)
        {
            if (XLabels[i] is not { } lbl) continue;
            float x = X(i);
            DrawLine(new Vector2(x, plot.End.Y + 6), new Vector2(x, plot.End.Y + 11), Palette.InkSoft, 1);
            float w = Kit.Width(Kit.Sans, lbl, 14);
            if (x - w / 2 < lastLabelEnd + 8) continue;
            Kit.Text(this, Kit.Sans, 14, new Vector2(Mathf.Clamp(x, plot.Position.X + w / 2, well.End.X - 6 - w / 2), plot.End.Y + 28), lbl, Palette.InkSoft, HorizontalAlignment.Center);
            lastLabelEnd = x + w / 2;
        }

        // P10–P90 band.
        if (BandLow != null && BandHigh != null && BandLow.Count == BandHigh.Count && BandLow.Count > 1)
        {
            // Forecast bands start at one price and may stay closed for years.
            // Skip zero-area intervals and use triangles at the open/close points.
            for (int i = 1; i < BandHigh.Count; i++)
            {
                var a = new Vector2(X(i - 1), Y(BandHigh[i - 1]));
                var b = new Vector2(X(i), Y(BandHigh[i]));
                var c = new Vector2(X(i), Y(BandLow[i]));
                var d = new Vector2(X(i - 1), Y(BandLow[i - 1]));
                if (a.IsEqualApprox(d) && b.IsEqualApprox(c)) continue;
                var strip = a.IsEqualApprox(d) ? new[] { a, b, c } :
                    b.IsEqualApprox(c) ? new[] { a, b, d } : new[] { a, b, c, d };
                DrawColoredPolygon(strip, new Color(Palette.Sea, .85f));
            }
        }

        // Events: dotted rule and italic note, right-aligned to the rule when near the right edge.
        foreach (var e in Events)
        {
            if (e.Index < 0 || e.Index >= n) continue;
            float x = X(e.Index);
            Kit.Line(this, new Vector2(x, plot.Position.Y), new Vector2(x, plot.End.Y), Palette.Prussian, 1, Kit.Dash.Dotted);
            float w = Kit.Width(Kit.Italic, e.Label, 15);
            var align = x + w + 8 > plot.End.X ? HorizontalAlignment.Right : HorizontalAlignment.Left;
            Kit.Text(this, Kit.Italic, 15, new Vector2(align == HorizontalAlignment.Right ? x - 6 : x + 6, plot.Position.Y + 14), e.Label, Palette.Prussian, align);
        }

        // Series, first on top.
        for (int si = Series.Count - 1; si >= 0; si--)
        {
            var s = Series[si];
            var run = new List<Vector2>();
            for (int i = 0; i <= s.Values.Count; i++)
            {
                if (i < s.Values.Count && s.Values[i] is { } v) { run.Add(new Vector2(X(i), Y(v))); continue; }
                Kit.Line(this, run, s.Color, s.Width, s.Dash);
                run.Clear();
            }
        }

        // Today.
        if (ShowToday && Series.Count > 0)
        {
            var s = Series[0];
            int last = -1;
            for (int i = s.Values.Count - 1; i >= 0; i--) if (s.Values[i].HasValue) { last = i; break; }
            if (last >= 0)
            {
                var p = new Vector2(X(last), Y(s.Values[last]!.Value));
                Kit.Circle(this, p, 6, Palette.Ink, 1.5f, s.Color);
                string t = Format(s.Values[last]!.Value) + TodaySuffix;
                float ty = p.Y - 34 < plot.Position.Y + 18 ? p.Y + 30 : p.Y - 16;
                float tw = Kit.Width(Kit.Sans, t, 17);
                DrawRect(new Rect2(p.X - 18 - tw, ty - 15, tw + 8, 20), new Color(Palette.PaperDeep, 0.85f));
                Kit.Text(this, Kit.Sans, 17, new Vector2(p.X - 14, ty), t, Palette.Ink, HorizontalAlignment.Right);
            }
        }

        if (legend)
        {
            float x = 0, y = well.End.Y + 28;
            foreach (var s in Series)
            {
                if (x > 0 && x + 44 + Kit.Width(Kit.Serif, s.Name, 18) > Size.X) { x = 0; y += 24; }
                Kit.Line(this, new Vector2(x, y - 6), new Vector2(x + 34, y - 6), s.Color, s.Width, s.Dash);
                x = Kit.Text(this, Kit.Serif, 18, new Vector2(x + 44, y), s.Name, Palette.Ink) + 28;
            }
        }
    }

    /// <summary>Round axis bounds and a 1/2/2.5/5×10ⁿ step giving 3–6 gridlines.</summary>
    public static (double lo, double hi, double step) NiceRange(double min, double max)
    {
        if (max - min < 1e-9) { double pad = Math.Abs(max) * 0.05 + 1e-6; min -= pad; max += pad; }
        double raw = (max - min) / 4;
        double mag = Math.Pow(10, Math.Floor(Math.Log10(raw)));
        double step = new[] { 1, 2, 2.5, 5, 10 }.Select(m => m * mag).First(s => s >= raw);
        double lo = Math.Floor(min / step) * step, hi = Math.Ceiling(max / step) * step;
        return (lo, hi, step);
    }
}
