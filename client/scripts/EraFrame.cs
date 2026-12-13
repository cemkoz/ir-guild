using Godot;
using IRGuild.Client.Widgets;

namespace IRGuild.Client;

/// <summary>
/// Wires the graphics era kits (Widgets/EraKit.cs) into the frame. Era I (1770–1814, and always when period
/// editions are off) is the frame exactly as before; from 1815/1848/1880 panels take the era border, the card and
/// Ledger pages get corner ornaments, and the Ledger title gets the era type and rule.
/// </summary>
public partial class Main
{
    private int _era;   // 0 = not applied yet
    private EraCorners? _cardCorners;

    private int CurrentEra => _args.TryGetValue("era", out var e) && int.TryParse(e, out int n) && n is >= 1 and <= 4 ? n   // headless check: --era 3
        : _game is null ? 1 : EraKit.EraOf(_game.Snap.Year);

    private void ApplyEra(bool force = false)
    {
        int era = CurrentEra;
        if (era == _era && !force) return;
        _era = era;
        var kit = EraKit.Get(era);
        Theme.SetStylebox("panel", "PanelContainer", era == 1 ? UiTheme.Box(UiTheme.Parchment, UiTheme.Rule, 1, 4) : EraBox(kit, 8, 6));
        _card?.AddThemeStyleboxOverride("panel", era == 1 ? UiTheme.Box(UiTheme.Parchment, UiTheme.Rule, 1, 2, 10, 8) : EraBox(kit, 10, 8));
        if (_card != null && _cardCorners is null) { _cardCorners = new EraCorners(); _card.AddChild(_cardCorners); }
        if (_cardCorners != null) { _cardCorners.Era = era; _cardCorners.QueueRedraw(); }
        if (_ledgerOpen && _overlay != null) ShowLedger();
    }

    /// <summary>The era border on the frame's own padding, so layouts don't move.</summary>
    private static StyleBoxFlat EraBox(EraKit kit, int padX, int padY, Color? bg = null)
        => UiTheme.Box(bg ?? UiTheme.Parchment, kit.Border, kit.BorderWidth, kit.Radius, padX, padY);

    /// <summary>A screen title in the era's display type, with the era rule beneath (era I: the plain title).</summary>
    private Control EraTitle(string text, int size)
    {
        var kit = EraKit.Get(CurrentEra);
        var label = Ui.Label(kit.N > 1 && kit.TitleCaps ? text.ToUpperInvariant() : text, size, UiTheme.Ink);
        if (kit.N == 1) return label;
        label.AddThemeFontOverride("font", kit.TitleFont);
        var col = Ui.Column(2);
        col.AddChild(label);
        col.AddChild(kit.RuleControl());
        return col;
    }

    private Control EraPageCorners() => new EraCorners { Era = CurrentEra };
}

/// <summary>Corner ornaments over a panel; draws nothing in era I. Ignores the mouse.</summary>
public partial class EraCorners : Control
{
    public int Era = 1;
    public EraCorners() { MouseFilter = MouseFilterEnum.Ignore; SizeFlagsHorizontal = SizeFlags.ExpandFill; SizeFlagsVertical = SizeFlags.ExpandFill; }
    public override void _Draw()
    {
        if (Era <= 1) return;
        // Corners sit at the parent panel's edge (inside its border), not in our content rect, so they never cover text.
        var parentSize = GetParent() is Control c ? c.Size : Size;
        EraKit.Get(Era).DrawCorners(this, new Rect2(-Position + Vector2.One * 5, parentSize - Vector2.One * 10), 24);
    }
}
