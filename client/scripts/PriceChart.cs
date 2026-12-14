using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using IRGuild.Client.Widgets;
using IRGuild.Sim;

namespace IRGuild.Client;

/// <summary>Monthly histories, in farthings. Bars show signed flows, lines show balances and prices.</summary>
public partial class PriceChart : Control
{
    // Comparison colours are neutral. Only a player's own spending uses loss ink.
    private static readonly Color[] Inks = {
        Palette.Prussian, new("875526"), new("755385"), new("397e99"),
        new("534536"), new("a27920"), new("525686")
    };
    public static Color ComparisonInk(int i) => Inks[i % Inks.Length];

    public bool FromZero { get; set; } = true;
    public bool MonthlyBars { get; set; }
    public bool PricePatterns { get; set; }
    public Func<long, string>? Format { get; set; }
    public int? ClosedMonth { set { MonthlyBars = value.HasValue; if (value.HasValue) LastMonthIndex = value.Value; } }
    public int LastMonthIndex { get; set; }
    public List<(string label, Color color, IReadOnlyList<long> values)> Series { get; } = new();
    public string Title { get; set; } = "";
    public int Window { get; set; } = 120;

    private Rect2 _plot;
    private int _span, _hover = -1;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Pass;
        MouseExited += () => SelectPoint(-1);
    }

    public override void _GuiInput(InputEvent e)
    {
        if (e is not InputEventMouseMotion m || _span == 0) return;
        if (!_plot.HasPoint(m.Position)) { SelectPoint(-1); return; }
        float x = (m.Position.X - _plot.Position.X) / _plot.Size.X;
        SelectPoint(Math.Clamp(MonthlyBars ? (int)(x * _span) : (int)Math.Round(x * (_span - 1)), 0, _span - 1));
    }

    private string DateAt(int i)
    {
        int month = LastMonthIndex - _span + i + 1;
        return $"{Ui.MonthName(month % 12)[..3]} {month / 12}";
    }

    private string Amount(long v) => Format?.Invoke(v) ?? ((MonthlyBars && v > 0 ? "+" : "") + Ui.Money(v).Replace('-', '−'));

    private void SelectPoint(int i)
    {
        if (_hover == i) return;
        _hover = i;
        TooltipText = "";
        if (i >= 0 && Series.Count > 1)
        {
            var rows = new List<string> { DateAt(i) };
            foreach (var s in Series)
            {
                int index = s.values.Count - _span + i;
                if (index >= 0) rows.Add($"{s.label}    {Amount(s.values[index])}");
            }
            TooltipText = string.Join("\n", rows);
        }
        QueueRedraw();
    }

    // Choose round unit intervals, including an exact zero tick for signed series.
    private (double low, double high, double step) AxisScale(double min, double max, int intervals)
    {
        double unit = Format == null ? Money.FarthingsPerPound : 1;
        if (min == max)
        {
            double pad = Math.Max(unit, Math.Abs(min) / 10);
            min -= pad;
            max += pad;
        }
        double rough = Math.Max(Format == null ? .001 : 1, (max - min) / unit / intervals);
        double magnitude = Math.Pow(10, Math.Floor(Math.Log10(rough)));
        double step = new[] { 1, 2, 2.5, 5, 10 }.First(s => s * magnitude >= rough * .99999999) * magnitude * unit;
        return (Math.Floor(min / step) * step, Math.Ceiling(max / step) * step, step);
    }

    public override void _Draw()
    {
        var font = Kit.Sans;
        int fs = Ui.Scale(12);
        float Width(string s) => font.GetStringSize(s, HorizontalAlignment.Left, -1, fs).X;
        void Text(string s, float x, float y, float w, HorizontalAlignment align, Color color)
        {
            if (w > 0) DrawString(font, new Vector2(x, y), s, align, w, fs, color);
        }
        DrawRect(new Rect2(Vector2.Zero, Size), Palette.PaperLight);
        DrawRect(new Rect2(Vector2.Zero, Size), UiTheme.Rule, false);
        _plot = default;
        _span = Math.Min(Window, Series.Count == 0 ? 0 : Series.Max(s => s.values.Count));
        if (_span == 0)
        {
            Text("History begins after the first month.", 12, 24, Size.X - 24, HorizontalAlignment.Left, UiTheme.InkSoft);
            return;
        }

        bool single = Series.Count == 1;
        int chosen = _hover >= 0 && _hover < _span ? _hover : _span - 1;
        string reading = DateAt(chosen);
        if (single || MonthlyBars) reading += "    " + Amount(Series[0].values[Series[0].values.Count - _span + chosen]);
        float available = Size.X - Width(reading) - 36;
        Text(Title, 12, 22, available, HorizontalAlignment.Left, UiTheme.Ink);
        Text(reading, 12, 22, Size.X - 24, HorizontalAlignment.Right, Palette.Prussian);

        var values = Series.SelectMany(s => s.values.TakeLast(_span)).ToArray();
        long min = values.Min(), max = values.Max();
        if (FromZero || MonthlyBars) { min = Math.Min(min, 0); max = Math.Max(max, 0); }
        bool empty = min == 0 && max == 0;
        var (low, high, step) = AxisScale(min, max, Size.Y >= 215 ? 5 : 3);
        string Tick(double n) => Format?.Invoke((long)Math.Round(n)) ?? Ui.Money((long)Math.Round(n)).Replace('-', '−');
        float left = Math.Max(Width(Tick(low)), Width(Tick(high))) + 24;
        float legend = single ? 0 : Math.Min(Size.X * .32f, Series.Max(s => Width(s.label)) + (PricePatterns ? 55 : 32));
        float right = Size.X - 16 - legend, bottom = Size.Y - 36;
        if (right <= left + 30 || bottom < 65) return;
        _plot = new Rect2(left, 40, right - left, bottom - 40);
        float stride = _plot.Size.X / Math.Max(1, MonthlyBars ? _span : _span - 1);
        float X(int i) => _span == 1 ? (left + right) / 2 : left + (i + (MonthlyBars ? .5f : 0)) * stride;
        float Y(double v) => bottom - (float)((v - low) / (high - low)) * _plot.Size.Y;
        int ticks = (int)Math.Round((high - low) / step);
        for (int j = 0; j <= ticks; j++)
        {
            double v = low + j * step;
            bool zero = Math.Abs(v) < .001;
            if (empty && !zero) continue;
            float y = Y(v);
            DrawLine(new Vector2(left, y), new Vector2(right, y), zero ? UiTheme.InkSoft : new Color(UiTheme.Rule, .62f), zero ? 1.5f : 1);
            Text(Tick(v), 6, y + 5, left - 15, HorizontalAlignment.Right, zero ? UiTheme.Ink : UiTheme.InkSoft);
        }
        // Keep the endpoints and put interior dates on calendar boundaries.
        int first = LastMonthIndex - _span + 1;
        int interval = new[] { 1, 2, 3, 6, 12, 24, 36, 60, 120 }
            .FirstOrDefault(n => n * stride >= 88, _span);
        for (int i = 0; i < _span; i++)
        {
            float x = X(i);
            if (i != _span - 1 && X(_span - 1) - x < 88) continue;
            if (i > 0 && i < _span - 1 && ((first + i) % interval != 0 || x - X(0) < 88)) continue;
            DrawLine(new Vector2(x, bottom + 3), new Vector2(x, bottom + 7), UiTheme.Rule);
            Text(DateAt(i), Math.Clamp(x - 45, 3, Size.X - 93), bottom + 24, 90, HorizontalAlignment.Center, UiTheme.InkSoft);
        }
        if (_hover >= 0 && _hover < _span)
            DrawLine(new Vector2(X(chosen), 38), new Vector2(X(chosen), bottom), new Color(Palette.Prussian, .38f), 1);

        if (empty && MonthlyBars)
        {
            Text("No activity", left, Y(0) - 14, _plot.Size.X, HorizontalAlignment.Center, UiTheme.InkSoft);
            return;
        }

        int slots = (int)(_plot.Size.Y / 21) + 1;
        for (int k = 0; k < Series.Count; k++)
        {
            var (label, ink, data) = Series[k];
            var dash = PricePatterns ? Kit.Pattern(k) : Kit.Dash.Solid;
            if (!single && k < slots)
            {
                float y = 45 + k * 21;
                if (k == slots - 1 && Series.Count > slots)
                    Text($"+{Series.Count - k} more", right + 14, y, legend, HorizontalAlignment.Left, UiTheme.InkSoft);
                else
                {
                    if (PricePatterns) Kit.Line(this, new Vector2(right + 9, y - 5), new Vector2(right + 40, y - 5), ink, 2, dash);
                    else DrawRect(new Rect2(right + 14, y - 10, 10, 10), ink);
                    float offset = PricePatterns ? 46 : 30;
                    Text(label, right + offset, y, legend - offset + 14, HorizontalAlignment.Left, UiTheme.Ink);
                }
            }
            Vector2? prior = null;
            var run = dash == Kit.Dash.Solid ? null : new List<Vector2>();
            for (int i = Math.Max(0, _span - data.Count); i < _span; i++)
            {
                long v = data[data.Count - _span + i];
                var point = new Vector2(X(i), Y(v));
                if (MonthlyBars)
                {
                    float w = Math.Min(32, stride * .78f / Series.Count);
                    float x = point.X + (k - Series.Count / 2f) * w;
                    Color bar = single && v < 0 ? UiTheme.Bad : ink;
                    if (v == 0)
                        DrawCircle(new Vector2(x + w / 2, Y(0)), Math.Min(2.3f, w / 3), UiTheme.InkSoft);
                    else
                        DrawRect(new Rect2(x, Math.Min(point.Y, Y(0)), Math.Max(1, w - 1), Math.Abs(point.Y - Y(0))), new Color(bar, i == _hover ? 1 : .86f));
                }
                else
                {
                    // Separate strokes avoid the long mitre spikes on abrupt changes.
                    if (run != null) run.Add(point);
                    else if (prior is Vector2 p) DrawLine(p, point, ink, 2.1f, true);
                    if (i == chosen || (!PricePatterns && _span <= 12)) DrawCircle(point, i == chosen ? 4 : 2.6f, ink, true, -1, true);
                    prior = point;
                }
            }
            if (run != null) Kit.Line(this, run, ink, 2.1f, dash);
        }
    }
}
