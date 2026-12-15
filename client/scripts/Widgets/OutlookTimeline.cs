using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace IRGuild.Client.Widgets;

/// <summary>One dated item on an <see cref="OutlookTimeline"/>. Years are fractional (1771.5 = mid-1771).
/// With <paramref name="End"/> the item draws as a bar (a harvest, a squeeze); without, as a stem (a canal opens).</summary>
public sealed record OutlookItem(double Start, double? End, string Title, string Note, Certainty Certainty);

/// <summary>
/// The commodity page's "Outlook" strip (mock _mock_v3_commodity): a year axis, a red "Today" rule, items laid
/// out in separate lanes (solid = confirmed, dashed = likely, dotted = rumour), and a hatched
/// "Beyond your intelligence" field after <see cref="KnownUntil"/>.
/// </summary>
public partial class OutlookTimeline : MockControl
{
    public double FromYear { get; set; } = 1770;
    public double ToYear { get; set; } = 1780;
    public double Today { get; set; } = 1770;
    /// <summary>Where intelligence runs out; null = no hatched field.</summary>
    public double? KnownUntil { get; set; }
    public string BeyondTitle { get; set; } = "Beyond your intelligence";
    public string BeyondNote { get; set; } = "";
    public List<OutlookItem> Items { get; } = new();

    private const float PadL = 40, PadR = 26, LaneHeight = 48;
    private float Axis => Size.Y - 46;
    public override void _Ready() => MinMock = new Vector2(600, Math.Max(178, 72 + Items.Count * LaneHeight));

    public OutlookTimeline()
    {
        MinMock = new Vector2(600, 178);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public void Refresh() => QueueRedraw();

    private float X(double year) => PadL + (float)((year - FromYear) / Math.Max(0.01, ToYear - FromYear)) * (Size.X - PadL - PadR);

    protected override void Paint()
    {
        Kit.Well(this, new Rect2(Vector2.Zero, Size));
        float top = 24;

        if (KnownUntil is { } ku && ku < ToYear)
        {
            var r = new Rect2(X(ku), top + 6, Size.X - PadR - X(ku), Axis - top - 10);
            DrawRect(r, new Color(Palette.PaperDeep, 0.9f));
            Kit.Hatch(this, r, Palette.PaperEdge, 8, 1.3f);
            Kit.Line(this, new Vector2(r.Position.X, top), new Vector2(r.Position.X, Axis), Palette.InkFaint, 1, Kit.Dash.Solid);
            float cx = r.GetCenter().X;
            string title = Kit.Width(Kit.Italic, BeyondTitle, 20) + 12 <= r.Size.X ? BeyondTitle : "Unknown";
            if (Kit.Width(Kit.Italic, title, 20) + 12 <= r.Size.X)
                Kit.Text(this, Kit.Italic, 20, new Vector2(cx, r.GetCenter().Y - 2), title, Palette.InkSoft, HorizontalAlignment.Center);
            if (BeyondNote != "" && Kit.Width(Kit.Italic, BeyondNote, 15) + 12 <= r.Size.X)
                Kit.Text(this, Kit.Italic, 15, new Vector2(cx, r.GetCenter().Y + 20), BeyondNote, Palette.InkSoft, HorizontalAlignment.Center);
        }

        // Axis and years.
        DrawLine(new Vector2(PadL - 14, Axis), new Vector2(Size.X - PadR + 8, Axis), Palette.Ink, 1.2f);
        int y0 = (int)Math.Ceiling(FromYear), y1 = (int)Math.Floor(ToYear);
        int every = Math.Max(1, (int)Math.Ceiling((y1 - y0 + 1) / ((Size.X - PadL - PadR) / 70.0)));
        for (int y = y0; y <= y1; y++)
        {
            float x = X(y);
            DrawLine(new Vector2(x, Axis - 5), new Vector2(x, Axis + 5), Palette.Ink, 1.2f);
            if ((y - y0) % every == 0) Kit.Text(this, Kit.Sans, 14, new Vector2(x, Axis + 24), y.ToString(), Palette.InkSoft, HorizontalAlignment.Center);
        }

        // Draw the earliest event at the top and the shortest stem last.
        // Keep each caption clear of its neighbours and the hatched area.
        int lane = 0;
        float limit = Math.Min(Size.X - PadR, X(KnownUntil ?? ToYear)) - 10;
        foreach (var it in Items.OrderBy(i => i.Start))
        {
            float x = X(it.Start);
            bool rumour = it.Certainty == Certainty.Rumour;
            var titleFont = rumour ? Kit.BoldItalic : Kit.Bold;
            float textW = Math.Max(Kit.Width(titleFont, it.Title, 17), Kit.Width(Kit.Italic, it.Note, 15));
            float endX = it.End is { } e ? X(e) : x;
            float ly = Axis - 16 - LaneHeight * (Items.Count - 1 - lane++);
            float textX = Math.Max(X(Today) + 12, Math.Min(x + 10, limit - textW));
            var dash = it.Certainty switch { Certainty.Confirmed => Kit.Dash.Solid, Certainty.Likely => Kit.Dash.Dashed, _ => Kit.Dash.Dotted };

            if (it.End.HasValue) Kit.Line(this, new Vector2(x, ly), new Vector2(endX, ly), Palette.Ink, 2.5f, dash);
            else Kit.Line(this, new Vector2(x, ly), new Vector2(x, Axis), Palette.Ink, 1.4f, dash);
            if (it.Certainty == Certainty.Confirmed) DrawCircle(new Vector2(x, ly), 5, Palette.Ink);
            else Kit.Circle(this, new Vector2(x, ly), 4.5f, Palette.Ink, 1.4f, Palette.PaperLight);

            Kit.TextFit(this, titleFont, 17, new Vector2(textX, ly - 25), it.Title, Palette.Ink, limit - textX);
            Kit.TextFit(this, Kit.Italic, 15, new Vector2(textX, ly - 9), it.Note, Palette.InkSoft, limit - textX);
        }

        // Today.
        if (Today >= FromYear && Today <= ToYear)
        {
            float x = X(Today);
            DrawLine(new Vector2(x, top + 12), new Vector2(x, Axis), Palette.Vermilion, 1.5f);
            DrawColoredPolygon(new[] { new Vector2(x - 5, Axis), new Vector2(x + 5, Axis), new Vector2(x, Axis - 7) }, Palette.Vermilion);
            Kit.Text(this, Kit.Sans, 13, new Vector2(x, top + 4), "Today", Palette.Vermilion, HorizontalAlignment.Center);
        }
    }
}
