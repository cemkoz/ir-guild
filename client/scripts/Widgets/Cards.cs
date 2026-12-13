using System;
using System.Collections.Generic;
using Godot;

namespace IRGuild.Client.Widgets;

/// <summary>
/// A secular-trend card (mock "Secular trends"): left rule and glyph by certainty (solid triangle / dashed
/// diamond / dotted circle), bold title, rate on the right ("+18%/dec"), italic note, and CONFIRMED tag.
/// </summary>
public partial class TrendCard : MockControl
{
    private readonly Certainty _c;
    private readonly string _title, _rate, _note;
    private readonly bool _rising;

    /// <param name="rising">Glyph points up for a rise, down for a fall (confirmed only).</param>
    public TrendCard(Certainty certainty, string title, string rate, string note, bool rising = true)
    {
        _c = certainty; _title = title; _rate = rate; _note = note; _rising = rising;
        MinMock = new Vector2(300, 68);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        MouseFilter = MouseFilterEnum.Pass;
        TooltipText = $"{title}: {rate}. {note}";
    }

    protected override void Paint()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), Palette.PaperLight);
        var dash = _c switch { Certainty.Confirmed => Kit.Dash.Solid, Certainty.Likely => Kit.Dash.Dashed, _ => Kit.Dash.Dotted };
        Kit.Line(this, new Vector2(1.5f, 0), new Vector2(1.5f, Size.Y), Palette.Ink, 3, dash);
        var g = new Vector2(28, Size.Y / 2);
        switch (_c)
        {
            case Certainty.Confirmed:
                var tri = _rising
                    ? new[] { g + new Vector2(0, -8), g + new Vector2(8, 4), g + new Vector2(-8, 4) }
                    : new[] { g + new Vector2(0, 8), g + new Vector2(8, -4), g + new Vector2(-8, -4) };
                DrawColoredPolygon(tri, Palette.Verdigris);
                DrawPolyline(new[] { tri[0], tri[1], tri[2], tri[0] }, Palette.Ink, 1.6f, true);
                break;
            case Certainty.Likely:
                var d = new[] { g + new Vector2(0, -8), g + new Vector2(8, 0), g + new Vector2(0, 8), g + new Vector2(-8, 0), g + new Vector2(0, -8) };
                DrawColoredPolygon(d[..4], Palette.PaperLight);
                Kit.Line(this, d, Palette.Ink, 1.6f, Kit.Dash.Dashed);
                break;
            default:
                DrawCircle(g, 8, Palette.PaperLight);
                for (int i = 0; i < 12; i++)
                {
                    float a = i * Mathf.Tau / 12;
                    DrawCircle(g + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 8, 1.1f, Palette.Ink);
                }
                break;
        }
        bool rumour = _c == Certainty.Rumour;
        float x = 52, right = Size.X - 10;
        float rateW = Kit.Width(Kit.Sans, _rate, 18);
        Kit.TextFit(this, rumour ? Kit.BoldItalic : Kit.Bold, 19, new Vector2(x, 27), _title, Palette.Ink, right - x - rateW - 12);
        Kit.Text(this, Kit.Sans, 18, new Vector2(right, 27), _rate, Palette.Ink, HorizontalAlignment.Right);
        string tag = _c == Certainty.Confirmed ? "CONFIRMED" : "";
        float tagW = tag == "" ? 0 : Kit.Width(Kit.Caps, tag, 12) + 8;
        float nx = x;
        Kit.TextFit(this, Kit.Italic, 16, new Vector2(nx, 50), _note + (tag != "" ? " ·" : ""), Palette.InkSoft, right - x - tagW);
        if (tag != "")
        {
            float after = x + Math.Min(Kit.Width(Kit.Italic, _note + " ·", 16), right - x - tagW);
            Kit.Text(this, Kit.Caps, 12, new Vector2(after + 6, 50), tag, Palette.Ink);
        }
    }
}

/// <summary>The hatched "More trends unknown" card with a padlock: what more intelligence would reveal.</summary>
public partial class LockedTrendCard : MockControl
{
    private readonly string _title, _body;

    public LockedTrendCard(string title, string body)
    {
        _title = title; _body = body;
        MinMock = new Vector2(300, 64);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        MouseFilter = MouseFilterEnum.Pass;
        TooltipText = body;
    }

    protected override void Paint()
    {
        var r = new Rect2(Vector2.Zero, Size);
        DrawRect(r, Palette.Paper);
        Kit.Hatch(this, r, Palette.PaperEdge, 6, 1);
        Kit.RectLine(this, r.Grow(-0.5f), Palette.InkFaint, 1, Kit.Dash.Dashed);
        Kit.Picture(this, Kit.Icon("lock"), new Rect2(14, Size.Y / 2 - 13, 26, 26), 0.7f);
        Kit.TextFit(this, Kit.Bold, 18, new Vector2(54, 27), _title, Palette.InkSoft, Size.X - 66);
        Kit.TextFit(this, Kit.Serif, 16, new Vector2(54, 50), _body, Palette.Ink, Size.X - 66);
    }
}

/// <summary>One stage of a <see cref="ChainStrip"/>.</summary>
public sealed record ChainStage(string Good, string Name, string Price, string Note, bool Highlight = false);

/// <summary>"Supply chain · your capacity at each stage": stage cards joined by arrows; the current good outlined in Prussian.
/// Each card is clickable when <see cref="StageClicked"/> is set.</summary>
public partial class ChainStrip : HBoxContainer
{
    public event Action<string>? StageClicked;

    public ChainStrip(IReadOnlyList<ChainStage> stages)
    {
        AddThemeConstantOverride("separation", Kit.Px(12));
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        for (int i = 0; i < stages.Count; i++)
        {
            if (i > 0) AddChild(new Arrow());
            var card = new StageCard(stages[i]);
            var good = stages[i].Good;
            card.GuiInput += e =>
            {
                if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) StageClicked?.Invoke(good);
            };
            AddChild(card);
        }
    }

    private partial class Arrow : MockControl
    {
        public Arrow() { MinMock = new Vector2(44, 20); SizeFlagsVertical = SizeFlags.ShrinkCenter; MouseFilter = MouseFilterEnum.Ignore; }
        protected override void Paint()
        {
            DrawLine(new Vector2(2, 10), new Vector2(38, 10), Palette.Ink, 2.2f, true);
            DrawPolyline(new[] { new Vector2(31, 3), new Vector2(39, 10), new Vector2(31, 17) }, Palette.Ink, 2.2f, true);
        }
    }

    private partial class StageCard : MockControl
    {
        private readonly ChainStage _s;
        public StageCard(ChainStage s)
        {
            _s = s;
            MinMock = new Vector2(220, 88);
            SizeFlagsHorizontal = SizeFlags.ExpandFill;
            MouseDefaultCursorShape = CursorShape.PointingHand;
            TooltipText = $"{s.Name}: {s.Note}";
        }
        protected override void Paint()
        {
            var r = new Rect2(Vector2.Zero, Size);
            DrawRect(r, Palette.PaperLight);
            if (_s.Highlight) DrawRect(r.Grow(-1), Palette.Prussian, false, 2);
            else DrawRect(r.Grow(-0.5f), Palette.PaperEdge, false, 1);
            Kit.Picture(this, Kit.GoodIcon(_s.Good), new Rect2(20, Size.Y / 2 - 29, 58, 58));
            float x = 94, w = Size.X - x - 12;
            Kit.TextFit(this, Kit.Bold, 19, new Vector2(x, 30), _s.Name, Palette.Ink, w);
            Kit.TextFit(this, Kit.Sans, 15, new Vector2(x, 50), _s.Price, Palette.Ink, w);
            Kit.TextFit(this, Kit.Italic, 16, new Vector2(x, 71), _s.Note, Palette.InkSoft, w);
        }
    }
}

/// <summary>An intelligence source (merchant house, newspaper, MP): owned chip or a Subscribe button.</summary>
public partial class IntelSourceCard : MockControl
{
    private readonly string _icon, _name, _lead, _cost, _what;
    private readonly bool _owned;

    /// <param name="icon">Name in assets/ui/png/icons/48 (bank, newspaper, politics…).</param>
    public IntelSourceCard(string icon, string name, bool owned, string lead, string cost, string what, Action? subscribe = null)
    {
        _icon = icon; _name = name; _owned = owned; _lead = lead; _cost = cost; _what = what;
        MinMock = new Vector2(380, 84);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        if (!owned && subscribe != null)
        {
            var b = Ui.Button("Subscribe", subscribe);
            b.AddThemeFontSizeOverride("font_size", Kit.Px(17));
            b.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterRight);
            b.OffsetLeft = -126 * Kit.U; b.OffsetRight = -20 * Kit.U; b.OffsetTop = -20 * Kit.U; b.OffsetBottom = 20 * Kit.U;
            AddChild(b);
        }
    }

    protected override void Paint()
    {
        var r = new Rect2(Vector2.Zero, Size);
        DrawRect(r, Palette.PaperLight);
        if (_owned) { DrawRect(r.Grow(-0.5f), Palette.Ink, false, 1); DrawRect(r.Grow(-5), Palette.PaperEdge, false, 1); }
        else DrawRect(r.Grow(-0.5f), Palette.PaperEdge, false, 1);
        Kit.Picture(this, Kit.Icon(_icon), new Rect2(20, Size.Y / 2 - 19, 38, 38));
        float x = 74;
        float end = Kit.Text(this, Kit.Bold, 19, new Vector2(x, 34), _name, Palette.Ink);
        // Chip.
        string chip = _owned ? "OWNED" : "NOT OWNED";
        var cr = new Rect2(end + 10, 15, Kit.Width(Kit.Caps, chip, 13) + 34, 26);
        DrawRect(cr, Palette.PaperLight);
        DrawRect(cr, Palette.InkSoft, false, 1);
        var dot = cr.Position + new Vector2(13, 13);
        if (_owned) Kit.Circle(this, dot, 5, Palette.Ink, 1, Palette.Verdigris);
        else Kit.Circle(this, dot, 4.5f, Palette.InkSoft, 2);
        Kit.Text(this, Kit.Caps, 13, cr.Position + new Vector2(25, 18), chip, Palette.Ink);
        float lx = Kit.Text(this, Kit.Sans, 16, new Vector2(x, 62), _lead, Palette.Ink);
        lx = Kit.Text(this, Kit.Sans, 16, new Vector2(lx, 62), " · " + _cost + " · ", Palette.Ink);
        Kit.Text(this, Kit.Italic, 16, new Vector2(lx, 62), _what, Palette.InkSoft);
    }
}

/// <summary>
/// The itemised cost card (mock Works "Own-supply saving"; Cem's "all-inclusive good cost"): title with an italic
/// figure, a wrapped explanation, label/amount rows, and a ruled bold total. Amounts are preformatted strings.
/// </summary>
public partial class CostBreakdownCard : PanelContainer
{
    public CostBreakdownCard(string title, string titleNote, string explanation, IReadOnlyList<(string label, string amount)> rows, string totalLabel, string total)
    {
        var sb = new StyleBoxFlat { BgColor = Palette.PaperLight, BorderColor = Palette.Ink };
        sb.SetBorderWidthAll(1);
        sb.SetContentMarginAll(18 * Kit.U);
        sb.ContentMarginTop = 14 * Kit.U;
        AddThemeStyleboxOverride("panel", sb);
        CustomMinimumSize = new Vector2(350 * Kit.U, 0);
        var col = new VBoxContainer();
        col.AddThemeConstantOverride("separation", 1);
        AddChild(col);

        var head = new RichTextLabel { BbcodeEnabled = true, FitContent = true, ScrollActive = false, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        head.AddThemeFontOverride("normal_font", Kit.Bold);
        head.AddThemeFontOverride("italics_font", Kit.Italic);
        head.AddThemeFontSizeOverride("normal_font_size", Kit.Px(18));
        head.AddThemeFontSizeOverride("italics_font_size", Kit.Px(16));
        head.AddThemeColorOverride("default_color", Palette.Ink);
        head.Text = $"{title} [i][color=#5A4E44]{titleNote}[/color][/i]";
        col.AddChild(head);

        var body = new Label { Text = explanation, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        body.AddThemeFontOverride("font", Kit.Serif);
        body.AddThemeFontSizeOverride("font_size", Kit.Px(16));
        body.AddThemeColorOverride("font_color", Palette.Ink);
        body.CustomMinimumSize = new Vector2(300 * Kit.U, 0);
        col.AddChild(body);
        col.AddChild(new Control { CustomMinimumSize = new Vector2(0, 8 * Kit.U) });

        foreach (var (label, amount) in rows) col.AddChild(new LineRow(label, amount, false));
        col.AddChild(new LineRow(totalLabel, total, true));
    }

    public override void _Draw() => DrawRect(new Rect2(Vector2.Zero, Size).Grow(-5 * Kit.U), Palette.PaperEdge, false, 1);

    private partial class LineRow : MockControl
    {
        private readonly string _l, _a;
        private readonly bool _total;
        public LineRow(string l, string a, bool total) { _l = l; _a = a; _total = total; MinMock = new Vector2(0, total ? 32 : 25); MouseFilter = MouseFilterEnum.Ignore; }
        protected override void Paint()
        {
            float y = _total ? 24 : 19;
            if (_total) DrawLine(new Vector2(0, 3), new Vector2(Size.X, 3), Palette.Ink, 1.6f);
            else DrawLine(new Vector2(0, Size.Y - 0.5f), new Vector2(Size.X, Size.Y - 0.5f), Palette.PaperEdge, 1);
            Kit.Text(this, _total ? Kit.Bold : Kit.Serif, 17, new Vector2(0, y), _l, Palette.Ink);
            Kit.Text(this, Kit.Sans, 16, new Vector2(Size.X, y), _a, Palette.Ink, HorizontalAlignment.Right);
        }
    }
}
