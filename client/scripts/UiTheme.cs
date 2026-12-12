using Godot;

namespace IRGuild.Client;

/// <summary>
/// All client styling lives here (placeholder palette: parchment and ink) so the visual-style work can replace it in one place.
/// </summary>
public static class UiTheme
{
    public static readonly Color Ink = new("2b2116");
    public static readonly Color InkSoft = new("5b4a36");
    public static readonly Color Parchment = new("f3ead3");
    public static readonly Color ParchmentDark = new("e4d5b0");
    public static readonly Color Rule = new("a88b5c");
    public static readonly Color Sea = new("a9bfc4");
    public static readonly Color Land = new("e9dfc4");
    public static readonly Color LandEdge = new("9c8a64");
    public static readonly Color Gold = new("b8860b");
    public static readonly Color Good = new("2f6b2f");
    public static readonly Color Bad = new("9b2c2c");
    public static readonly Color Road = new("8b5a2b");
    public static readonly Color Canal = new("2f5f8a");
    public static readonly Color SeaRoute = new("2f7f7a");
    public static readonly Color Rival = new("6d6d6d");
    public static readonly Color Background = new("d8c9a3");

    public static readonly Color[] CityPalette =
    {
        new("8c2d19"), new("1f5f8b"), new("6b8e23"), new("8b4789"), new("c27c0e"), new("2e8b57"), new("5d4037"),
    };

    public static Theme Build()
    {
        var t = new Theme { DefaultFontSize = 15 };
        foreach (var type in new[] { "Label", "Button", "CheckBox", "OptionButton", "LineEdit", "SpinBox", "TabContainer", "RichTextLabel" })
            t.SetColor("font_color", type, Ink);
        t.SetColor("default_color", "RichTextLabel", Ink);
        t.SetColor("font_hover_color", "Button", Ink);
        t.SetColor("font_pressed_color", "Button", Ink);
        t.SetColor("font_focus_color", "Button", Ink);
        t.SetColor("font_disabled_color", "Button", new Color(Ink, 0.4f));
        t.SetColor("font_hover_color", "CheckBox", Ink);
        t.SetColor("font_pressed_color", "CheckBox", Ink);
        t.SetColor("font_hover_color", "OptionButton", Ink);
        t.SetColor("font_selected_color", "TabContainer", Ink);
        t.SetColor("font_unselected_color", "TabContainer", InkSoft);
        t.SetColor("font_hovered_color", "TabContainer", Ink);
        t.SetColor("font_color", "PopupMenu", Ink);
        t.SetColor("font_hover_color", "PopupMenu", Ink);

        t.SetStylebox("panel", "PanelContainer", Box(Parchment, Rule, 1, 4));
        t.SetStylebox("panel", "TabContainer", Box(Parchment, Rule, 1, 2));
        t.SetStylebox("tab_selected", "TabContainer", Box(Parchment, Rule, 1, 2, 10, 4));
        t.SetStylebox("tab_unselected", "TabContainer", Box(ParchmentDark, Rule, 1, 2, 10, 4));
        t.SetStylebox("tab_hovered", "TabContainer", Box(new Color("efe3c4"), Rule, 1, 2, 10, 4));
        t.SetStylebox("normal", "Button", Box(new Color("dccb9f"), Rule, 1, 3, 8, 3));
        t.SetStylebox("hover", "Button", Box(new Color("e9dbb5"), Rule, 1, 3, 8, 3));
        t.SetStylebox("pressed", "Button", Box(new Color("c7b282"), Ink, 1, 3, 8, 3));
        t.SetStylebox("disabled", "Button", Box(new Color("e8dfc8"), new Color(Rule, 0.5f), 1, 3, 8, 3));
        t.SetStylebox("focus", "Button", new StyleBoxEmpty());
        t.SetStylebox("normal", "OptionButton", Box(new Color("dccb9f"), Rule, 1, 3, 8, 3));
        t.SetStylebox("hover", "OptionButton", Box(new Color("e9dbb5"), Rule, 1, 3, 8, 3));
        t.SetStylebox("pressed", "OptionButton", Box(new Color("c7b282"), Ink, 1, 3, 8, 3));
        t.SetStylebox("normal", "LineEdit", Box(new Color("fbf6e8"), Rule, 1, 2, 6, 2));
        t.SetStylebox("panel", "PopupMenu", Box(Parchment, Rule, 1, 2, 4, 4));
        t.SetStylebox("normal", "RichTextLabel", new StyleBoxEmpty());
        t.SetColor("font_color", "LineEdit", Ink);
        return t;
    }

    public static StyleBoxFlat Box(Color bg, Color border, int borderWidth = 1, int radius = 4, int padX = 8, int padY = 6)
    {
        var sb = new StyleBoxFlat
        {
            BgColor = bg, BorderColor = border,
            ContentMarginLeft = padX, ContentMarginRight = padX, ContentMarginTop = padY, ContentMarginBottom = padY,
        };
        sb.SetBorderWidthAll(borderWidth);
        sb.SetCornerRadiusAll(radius);
        return sb;
    }
}
