using System.Collections.Generic;
using Godot;

namespace IRGuild.Client;

/// <summary>A small line of recent values (Price-Current strip). Last point marked.</summary>
public partial class Sparkline : Control
{
    public IReadOnlyList<long> Values { get; set; } = new List<long>();
    /// <summary>Fixed ink (e.g. market prices in tooltips: green/red is kept for the house's own results).</summary>
    public Color? Ink { get; set; }

    public override void _Draw()
    {
        if (Values.Count < 2) { DrawLine(new Vector2(0, Size.Y / 2), new Vector2(Size.X, Size.Y / 2), UiTheme.Rule, 1f); return; }
        long lo = long.MaxValue, hi = long.MinValue;
        foreach (var v in Values) { if (v < lo) lo = v; if (v > hi) hi = v; }
        double span = System.Math.Max(1, hi - lo);
        var pts = new Vector2[Values.Count];
        for (int i = 0; i < Values.Count; i++)
            pts[i] = new Vector2(Size.X * i / (Values.Count - 1), (float)(Size.Y - 2 - (Values[i] - lo) / span * (Size.Y - 4)));
        var col = Ink ?? (Values[^1] >= Values[0] ? UiTheme.Good : UiTheme.Bad);
        DrawPolyline(pts, col, 1.6f, true);
        DrawCircle(pts[^1], 2.6f, col);
    }
}
