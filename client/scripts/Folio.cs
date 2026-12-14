using System;
using System.Collections.Generic;
using Godot;

namespace IRGuild.Client;

/// <summary>
/// "Row, then folio" lists (docs/art/ui-disclosure-spec.md): every option is a row with a name, a one-line
/// descriptor, 2–4 labelled figures and a verdict chip; clicking the row expands its folio in place. One folio
/// is open per list; which one survives refreshes (keyed by list name).
/// </summary>
public static class Folio
{
    private static readonly Dictionary<string, string?> OpenRow = new();

    public enum Verdict { Profitable, Marginal, LossMaking, Locked, Unavailable, Neutral }

    public readonly record struct Figure(string Label, string Value, Color? Color = null, string? Tooltip = null);

    public static void Open(string list, string? row) => OpenRow[list] = row;
    public static string? OpenId(string list) => OpenRow.TryGetValue(list, out var o) ? o : null;
    public static StyleBoxFlat RowBox(bool open) => RowStyle(open);

    /// <summary>Width of one figure column when a list has a shared header row.</summary>
    public const float FigureWidth = 100;
    private static readonly HashSet<string> Headed = new();

    /// <summary>
    /// One header row of column labels for a list (design proposal 2026-12-13, "uniform lists"). Rows of a headed
    /// list then show right-aligned figures under these labels instead of repeating the label in every row.
    /// </summary>
    public static void Header(Container parent, string list, string first, params string[] labels)
    {
        Headed.Add(list);
        var pad = new MarginContainer();
        pad.AddThemeConstantOverride("margin_left", 12);
        pad.AddThemeConstantOverride("margin_right", 12 + 10); // row padding + the list's scrollbar
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 12);
        var f = Ui.Label(first.ToUpperInvariant(), 11, UiTheme.InkSoft);
        f.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        row.AddChild(f);
        foreach (var l in labels)
        {
            var c = Ui.Label(l.ToUpperInvariant(), 11, UiTheme.InkSoft);
            c.HorizontalAlignment = HorizontalAlignment.Right;
            c.CustomMinimumSize = new Vector2(FigureWidth, 0);
            row.AddChild(c);
        }
        pad.AddChild(row);
        parent.AddChild(pad);
    }

    /// <summary>Adds one row (and its folio, built lazily, if open) to <paramref name="parent"/>.</summary>
    public static void AddRow(Container parent, string list, string id, Texture2D? icon, string name, string descriptor,
        IReadOnlyList<Figure> figures, Verdict verdict, string? verdictText, Func<Control> folio, Action? onChanged, Control? actions = null,
        Control? lead = null, string? link = null)
    {
        bool open = OpenRow.TryGetValue(list, out var o) && o == id;
        var card = new PanelContainer();
        card.AddThemeStyleboxOverride("panel", RowStyle(open));
        var col = Ui.Column(4);
        card.AddChild(col);

        var head = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Stop, FocusMode = Control.FocusModeEnum.All, AccessibilityName = name };
        head.AddThemeConstantOverride("separation", 12);
        // `lead` (e.g. a portrait) takes the icon's place and is the same width as its indent below.
        if (lead != null) { lead.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin; head.AddChild(lead); }
        else if (icon != null)
            head.AddChild(new TextureRect { Texture = icon, CustomMinimumSize = new Vector2(44, 38), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                TooltipText = link != null ? "~" + link : "", MouseFilter = link != null ? Control.MouseFilterEnum.Pass : Control.MouseFilterEnum.Ignore });
        var titles = Ui.Column(0);
        titles.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        var nameL = Ui.Label(name, 17, verdict == Verdict.Locked ? UiTheme.InkSoft : link != null ? Rich.Ink(Rich.KindOf(link)) : UiTheme.Ink, true);
        // A linked row name shows its card on hover (goods: price, supply, demand); clicking still opens the folio.
        if (link != null) { nameL.TooltipText = "~" + link; nameL.MouseFilter = Control.MouseFilterEnum.Pass; }
        titles.AddChild(nameL);
        if (descriptor != "") titles.AddChild(Rich.Label(Rich.Auto(descriptor), 14, UiTheme.InkSoft));
        head.AddChild(titles);
        head.AddChild(Chip(verdict, verdictText));
        head.AddChild(Ui.Label(open ? "▾" : "▸", 18, UiTheme.InkSoft));
        col.AddChild(head);

        // Headed lists keep one line so the figures stay under their column labels; other rows wrap their
        // actions onto a second line rather than widen the card (no sideways scrolling).
        Container figs = Headed.Contains(list) ? new HBoxContainer() : new HFlowContainer();
        figs.AddThemeConstantOverride("separation", 20);
        figs.AddThemeConstantOverride("h_separation", 20);
        figs.AddThemeConstantOverride("v_separation", 4);
        if (lead != null) figs.AddChild(Ui.Spacer((int)lead.CustomMinimumSize.X));
        else if (icon != null) figs.AddChild(Ui.Spacer(44));
        if (Headed.Contains(list))
        {
            figs.AddThemeConstantOverride("separation", 12);
            if (actions != null) { actions.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter; figs.AddChild(actions); actions = null; }
            figs.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Pass });
            foreach (var f in figures)
            {
                var v = Ui.Label(f.Value, 16, f.Color ?? UiTheme.Ink);
                v.HorizontalAlignment = HorizontalAlignment.Right;
                v.CustomMinimumSize = new Vector2(FigureWidth, 0);
                if (f.Tooltip != null) { v.MouseFilter = Control.MouseFilterEnum.Pass; v.TooltipText = f.Tooltip; }
                figs.AddChild(v);
            }
            figures = Array.Empty<Figure>();
        }
        foreach (var f in figures)
        {
            var fc = Ui.Column(0);
            fc.AddChild(Ui.Label(f.Label.ToUpperInvariant(), 11, UiTheme.InkSoft));
            var v = Ui.Label(f.Value, 16, f.Color ?? UiTheme.Ink);
            if (f.Tooltip != null) { v.MouseFilter = Control.MouseFilterEnum.Pass; v.TooltipText = f.Tooltip; }
            fc.AddChild(v);
            figs.AddChild(fc);
        }
        if (actions != null)
        {
            figs.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Pass });
            actions.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            figs.AddChild(actions);
        }
        col.AddChild(figs);

        void Toggle() { OpenRow[list] = open ? null : id; onChanged?.Invoke(); }
        head.FocusEntered += () => card.AddThemeStyleboxOverride("panel", RowStyle(true));
        head.FocusExited += () => card.AddThemeStyleboxOverride("panel", RowStyle(open));
        head.GuiInput += e =>
        {
            if (e is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }
                && !e.IsActionPressed("ui_accept")) return;
            head.AcceptEvent();
            Toggle();
        };
        figs.MouseFilter = Control.MouseFilterEnum.Stop;
        figs.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) Toggle(); };
        head.MouseDefaultCursorShape = figs.MouseDefaultCursorShape = Control.CursorShape.PointingHand;

        if (open)
        {
            col.AddChild(Ui.Rule());
            col.AddChild(folio());
        }
        parent.AddChild(card);
    }

    /// <summary>A numbered folio section heading ("1  WHAT IT DOES").</summary>
    public static Control Section(int n, string title) =>
        Ui.Label($"{n}   {title.ToUpperInvariant()}", 12, UiTheme.InkSoft);

    /// <summary>Two-column key/value table for folio "Numbers" sections.</summary>
    public static GridContainer Numbers(params (string key, string value, string? tip)[] rows)
    {
        var g = new GridContainer { Columns = 4 };
        g.AddThemeConstantOverride("h_separation", 18);
        g.AddThemeConstantOverride("v_separation", 2);
        foreach (var (k, v, tip) in rows)
        {
            var kl = Ui.Label(k.ToUpperInvariant(), 12, UiTheme.InkSoft);
            if (tip != null) { kl.MouseFilter = Control.MouseFilterEnum.Pass; kl.TooltipText = tip; }
            g.AddChild(kl);
            var value = Ui.Label(v, 15);
            value.HorizontalAlignment = HorizontalAlignment.Right;
            if (tip != null) { value.MouseFilter = Control.MouseFilterEnum.Pass; value.TooltipText = tip; }
            g.AddChild(value);
        }
        return g;
    }

    private static Control Chip(Verdict v, string? text)
    {
        if (v == Verdict.Neutral && text == null) return new Control();
        var (label, color, mark) = v switch
        {
            Verdict.Profitable => ("PROFITABLE", Palette.Verdigris, "●"),
            Verdict.Marginal => ("MARGINAL", Palette.Gamboge, "◆"),
            Verdict.LossMaking => ("LOSS-MAKING", Palette.Vermilion, "▼"),
            Verdict.Locked => ("LOCKED", Palette.InkFaint, "🔒"),
            Verdict.Unavailable => ("NOT HERE", Palette.InkFaint, "▨"),
            _ => ("", Palette.InkSoft, "·"),
        };
        var p = new PanelContainer();
        var sb = new StyleBoxFlat { BgColor = Palette.PaperLight, BorderColor = color, ContentMarginLeft = 8, ContentMarginRight = 8, ContentMarginTop = 2, ContentMarginBottom = 2 };
        sb.SetBorderWidthAll(1);
        p.AddThemeStyleboxOverride("panel", sb);
        p.AddChild(Ui.Label($"{mark} {text ?? label}", 12, color));
        p.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        return p;
    }

    private static StyleBoxFlat RowStyle(bool open)
    {
        var sb = new StyleBoxFlat { BgColor = open ? Palette.PaperLight : new Color(Palette.PaperLight, 0.5f), BorderColor = open ? Palette.Prussian : Palette.PaperEdge };
        sb.BorderWidthBottom = 1;
        sb.BorderWidthLeft = open ? 3 : 0;
        sb.ContentMarginLeft = 12; sb.ContentMarginRight = 12; sb.ContentMarginTop = 8; sb.ContentMarginBottom = 8;
        return sb;
    }
}
