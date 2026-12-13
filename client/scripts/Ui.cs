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

    private static Font? _italic, _sans, _display;

    /// <summary>Libre Caslon Display for folio titles (mock "BUILD ON RIVERSIDE-2").</summary>
    public static void UseDisplayFont(Label l)
    {
        if ((_display ??= LoadFont("LibreCaslonDisplay-Regular.ttf")) is { } f) l.AddThemeFontOverride("font", f);
    }

    private static Font? LoadFont(string file) =>
        ResourceLoader.Exists("res://assets/fonts/" + file) ? new FontVariation { BaseFont = GD.Load<FontFile>("res://assets/fonts/" + file) } : null;

    /// <summary>Libre Caslon italic (mock sublines and descriptors).</summary>
    public static Label Italic(string text, int size = 14, Color? color = null, bool wrap = false)
    {
        var l = Label(text, size, color ?? UiTheme.InkSoft, wrap);
        l.AddThemeFontOverride("font", IRGuild.Client.Widgets.Kit.Italic);   // Kit.Italic turns off the Caslon long-s ligatures
        return l;
    }

    /// <summary>Libre Franklin small capitals for column labels and verdicts (mock "COST", "PROFITABLE").</summary>
    public static Label Caps(string text, int size = 12, Color? color = null)
    {
        var l = Label(text.ToUpperInvariant(), size, color ?? UiTheme.InkSoft);
        if ((_sans ??= LoadFont("LibreFranklin-Variable.ttf")) is { } f) l.AddThemeFontOverride("font", f);
        return l;
    }

    /// <summary>
    /// Text sizes in panel code are written at the original 15pt base; this enlarges them by 25% (Cem: larger text; 20% in
    /// build-30, 30% with the readability pass was "marginally too big") and never below the 12 px floor of the type spec.
    /// </summary>
    public static int Scale(int size) => (Math.Max(size, 12) * 5 + 2) / 4;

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

    /// <summary>
    /// Display lot for a good's price: the smallest power of ten such that a lot is worth at least £0.10 at its
    /// reference price, so cloth reads "£5.00 /100 yard" rather than "£0.050 /yard". Fixed per good, not per moment.
    /// </summary>
    public static long Lot(IRGuild.Sim.Data.Good g)
    {
        long lot = 1;
        while (g.BasePriceFarthings * lot < 96 && lot < 1_000_000) lot *= 10;
        return lot;
    }

    public static string PerUnit(IRGuild.Sim.Data.Good g) => Lot(g) == 1 ? g.Unit : $"{Lot(g):N0} {g.Unit}";

    /// <summary>"£5.00 /100 yard".</summary>
    public static string UnitPrice(long farthingsPerUnit, IRGuild.Sim.Data.Good g) => $"{Money(farthingsPerUnit * Lot(g))} /{PerUnit(g)}";

    public static string Qty(long q) => q.ToString("N0", CultureInfo.InvariantCulture);

    public static string MonthName(int m) => CultureInfo.InvariantCulture.DateTimeFormat.GetMonthName(m + 1);

    public static Color ProfitColor(long v) => v > 0 ? UiTheme.Good : v < 0 ? UiTheme.Bad : UiTheme.InkSoft;

    /// <summary>Price relative to the reference price, as "×1.25".</summary>
    public static Label RelPrice(long price, long reference)
    {
        double r = (double)price / reference;
        return Label("×" + r.ToString("0.00", CultureInfo.InvariantCulture), 13, UiTheme.Ink); // neutral: green/red is for the house's own results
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
