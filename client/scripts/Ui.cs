using System;
using System.Globalization;
using Godot;
using IRGuild.Sim;

namespace IRGuild.Client;

/// <summary>Small constructors for UI controls, so panel code reads as layout.</summary>
public static class Ui
{
    public static Label Label(string text, int size = 15, Color? color = null, bool wrap = false)
    {
        var l = new Label { Text = text };
        l.AddThemeFontSizeOverride("font_size", Scale(size));
        if (color is { } c) l.AddThemeColorOverride("font_color", c);
        if (wrap) { l.AutowrapMode = TextServer.AutowrapMode.WordSmart; l.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; }
        return l;
    }

    /// <summary>Text sizes in panel code are written at the original 15pt base; this enlarges them by 20% (Cem: larger text).</summary>
    public static int Scale(int size) => (size * 6 + 2) / 5;

    public static Label Heading(string text) => Label(text, 19, UiTheme.Ink);

    public static Button Button(string text, Action onPress, string? tooltip = null, bool disabled = false)
    {
        var b = new Button { Text = text, Disabled = disabled, TooltipText = tooltip ?? "", FocusMode = Control.FocusModeEnum.None };
        b.Pressed += onPress;
        return b;
    }

    public static HBoxContainer Row(params Control[] children)
    {
        var h = new HBoxContainer();
        h.AddThemeConstantOverride("separation", 8);
        foreach (var c in children) h.AddChild(c);
        return h;
    }

    public static VBoxContainer Column(int separation = 6)
    {
        var v = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        v.AddThemeConstantOverride("separation", separation);
        return v;
    }

    public static Control Spacer(float w = 0, float h = 0) => new Control { CustomMinimumSize = new Vector2(w, h) };

    public static HSeparator Rule() => new();

    public static void Clear(Node n)
    {
        foreach (var child in n.GetChildren()) { n.RemoveChild(child); child.QueueFree(); }
    }

    public static string Money(long farthings) => IRGuild.Sim.Money.Format(farthings);
    public static string Days(int d) => d == 1 ? "1 day" : d < 14 ? $"{d} days" : $"{(d + 3) / 7} weeks";

    public static string Qty(long q) => q.ToString("N0", CultureInfo.InvariantCulture);

    public static string MonthName(int m) => CultureInfo.InvariantCulture.DateTimeFormat.GetMonthName(m + 1);

    public static Color ProfitColor(long v) => v > 0 ? UiTheme.Good : v < 0 ? UiTheme.Bad : UiTheme.InkSoft;

    /// <summary>Price relative to the reference price, as a coloured "×1.25".</summary>
    public static Label RelPrice(long price, long reference)
    {
        double r = (double)price / reference;
        var col = r > 1.15 ? UiTheme.Bad : r < 0.87 ? UiTheme.Good : UiTheme.InkSoft;
        return Label("×" + r.ToString("0.00", CultureInfo.InvariantCulture), 13, col);
    }

    public static ScrollContainer Scroll(Control content)
    {
        var s = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            // ShowNever (Auto, not Disabled): the content's width must not propagate up, or the side panel and the
            // map/panel split resize every time a number on screen gets wider.
            HorizontalScrollMode = ScrollContainer.ScrollMode.Auto };
        content.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; // fill the panel; still scrolls if wider
        s.AddChild(content);
        return s;
    }

    public static MarginContainer Pad(Control c, int px = 10)
    {
        var m = new MarginContainer();
        foreach (var side in new[] { "left", "right", "top", "bottom" }) m.AddThemeConstantOverride("margin_" + side, px);
        m.AddChild(c);
        return m;
    }
}
