using System.Collections.Generic;
using System.Linq;
using Godot;

namespace IRGuild.Client;

/// <summary>Line chart of several monthly series (e.g. one good's price in each city).</summary>
public partial class PriceChart : Control
{
    public int? ClosedMonth { get; set; }
    public bool FromZero { get; set; } = true;
    public List<(string label, Color color, IReadOnlyList<long> values)> Series { get; } = new();
    public string Title { get; set; } = "";
    public System.Func<long, string> Format { get; set; } = v => v.ToString();
    public bool PricePatterns { get; set; }
    public int Window { get; set; } = 120;

    public override void _Draw()
    {
        var font = GetThemeDefaultFont();
        DrawRect(new Rect2(Vector2.Zero, Size), new Color("fbf6e8"));
        DrawRect(new Rect2(Vector2.Zero, Size), UiTheme.Rule, false, 1);
        DrawString(font, new Vector2(10, 20), Title, HorizontalAlignment.Left, -1, Ui.Scale(14), UiTheme.Ink);
        var all = Series.SelectMany(s => s.values.Skip(System.Math.Max(0, s.values.Count - Window))).ToList();
        if (all.Count < 2) { DrawString(font, new Vector2(10, 44), "Not enough history yet: let some months pass.", HorizontalAlignment.Left, -1, Ui.Scale(13), UiTheme.InkSoft); return; }
        long min = all.Min(), max = all.Max();
        // Anchor the axis at zero unless the range is wide: small wiggles shouldn't look like volatility.
        if (FromZero) { min = System.Math.Min(0, min); max = System.Math.Max(0, max); }
        if (max == min) max = min + 1;
        if (ClosedMonth is int month && Series.Count == 1)
        {
            DrawFlows(Series[0].values.TakeLast(Window).ToArray(), month, min, max);
            return;
        }
        var plot = new Rect2(64, 32, Size.X - 190, Size.Y - 52);
        int span = System.Math.Max(2, System.Math.Min(Window, Series.Max(x => x.values.Count)));
        if (PricePatterns) plot.Size -= new Vector2(58, 0);  // Room for the line samples beside the town names.
        for (int i = 0; i <= 4; i++)
        {
            float y = plot.End.Y - plot.Size.Y * i / 4f;
            long v = min + (max - min) * i / 4;
            DrawLine(new Vector2(plot.Position.X, y), new Vector2(plot.End.X, y), new Color(UiTheme.Rule, 0.3f), 1);
            DrawString(font, new Vector2(4, y + 4), Format(v), HorizontalAlignment.Left, 58, 11, UiTheme.InkSoft);
        }
        int legendY = 40, pattern = 0;
        foreach (var (label, color, values) in Series)
        {
            var vs = values.Skip(System.Math.Max(0, values.Count - Window)).ToList();
            if (vs.Count < 2) continue;
            var pts = vs.Select((v, i) => new Vector2(
                plot.Position.X + plot.Size.X * (i + span - vs.Count) / (float)(span - 1),
                plot.End.Y - plot.Size.Y * (v - min) / (float)(max - min))).ToArray();
            var dash = PricePatterns ? Widgets.Kit.Pattern(pattern++) : Widgets.Kit.Dash.Solid;
            Widgets.Kit.Line(this, pts, color, 2f, dash);
            if (PricePatterns) Widgets.Kit.Line(this, new Vector2(plot.End.X + 7, legendY - 5), new Vector2(plot.End.X + 36, legendY - 5), color, 2f, dash);
            else DrawRect(new Rect2(plot.End.X + 10, legendY - 9, 10, 10), color);
            DrawString(font, new Vector2(plot.End.X + (PricePatterns ? 42 : 24), legendY), label, HorizontalAlignment.Left, -1, Ui.Scale(12), UiTheme.Ink);
            legendY += 18;
        }
        DrawString(font, new Vector2(plot.Position.X, Size.Y - 6), span >= 24 ? $"last {span / 12} years" : $"last {span} months", HorizontalAlignment.Left, -1, Ui.Scale(11), UiTheme.InkSoft);
    }

    private void DrawFlows(long[] amounts, int endMonth, long low, long high)
    {
        var font = GetThemeDefaultFont();
        int size = Ui.Scale(12);
        float left = new[] { low, high, 0L }.Max(v => font.GetStringSize(Format(v), HorizontalAlignment.Left, -1, size).X) + 20;
        float width = Size.X - left - 18, bottom = Size.Y - 34;
        if (width < 90) return;
        float Y(long v) => bottom - (float)((v - low) / (double)(high - low)) * (bottom - 41);
        float zero = Y(0);
        foreach (long v in new[] { low, 0L, high }.Distinct())
        {
            float y = Y(v);
            if (v != 0 && (System.Math.Abs(y - zero) < 20 || amounts.All(x => x == 0))) continue;
            DrawLine(new(left, y), new(left + width, y), v == 0 ? UiTheme.InkSoft : UiTheme.Rule);
            DrawString(font, new(4, y + 5), Format(v), HorizontalAlignment.Right, left - 12, size, UiTheme.InkSoft);
        }
        float slot = width / amounts.Length;
        float w = System.Math.Clamp(slot * .75f, 1, 32);
        for (int i = 0; i < amounts.Length; i++)
        {
            long value = amounts[i];
            float x = left + (i + .5f) * slot, y = Y(value);
            if (value != 0)
                DrawRect(new Rect2(x - w / 2, System.Math.Min(y, zero), w, System.Math.Abs(y - zero)), value < 0 ? UiTheme.Bad : UiTheme.Canal);
            int month = endMonth - amounts.Length + i + 1;
            if (i != amounts.Length - 1 && (amounts.Length - 1 - i) * slot < 100) continue;
            if (i > 0 && i < amounts.Length - 1 && i % System.Math.Ceiling(100 / slot) != 0) continue;
            DrawString(font, new(System.Math.Clamp(x - 49, 4, Size.X - 102), bottom + 24),
                $"{Ui.MonthName(month % 12)[..3]} {month / 12}", HorizontalAlignment.Center, 98, size, UiTheme.InkSoft);
        }
    }
}
