using Godot;

namespace IRGuild.Client;

/// <summary>
/// All client styling lives here. Colours come from the art set's palette (client/assets/ui/Palette.cs, docs/art/ui-style-guide.md);
/// fonts are Libre Caslon Text (body) and Libre Franklin (figures). The art set's irguild_theme.tres is not used yet.
/// </summary>
public static class UiTheme
{
    public static readonly Color Ink = Palette.Ink;
    public static readonly Color InkSoft = Palette.InkSoft;
    public static readonly Color Parchment = Palette.Paper;
    public static readonly Color ParchmentDark = Palette.PaperDeep;
    public static readonly Color Rule = Palette.PaperEdge;
    public static readonly Color Sea = Palette.Sea;
    public static readonly Color Land = Palette.Land;
    public static readonly Color LandEdge = new("9c8a64");
    public static readonly Color Gold = Palette.Gilt;
    public static readonly Color Good = Palette.ProfitText;
    public static readonly Color Bad = Palette.LossText;
    public static readonly Color Road = Palette.Ochre;
    public static readonly Color Canal = Palette.Prussian;
    public static readonly Color SeaRoute = Palette.Prussian;
    public static readonly Color Rival = new("6d6d6d");
    public static readonly Color Background = Palette.PaperDeep;

    public static readonly Color[] CityPalette =
    {
        new("8c2d19"), new("1f5f8b"), new("6b8e23"), new("8b4789"), new("c27c0e"), new("2e8b57"), new("5d4037"),
    };

    public static Theme Build()
    {
        var t = new Theme { DefaultFontSize = 18 };
        var body = ResourceLoader.Exists("res://assets/fonts/LibreCaslonText-Variable.ttf")
            ? GD.Load<FontFile>("res://assets/fonts/LibreCaslonText-Variable.ttf") : null;
        if (body != null) t.DefaultFont = body;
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
        // Letterpress controls keep identical content margins in every state.
        foreach (string type in new[] { "Button", "OptionButton" })
        {
            int x = type == "Button" ? 10 : 8;
            var selected = Box(new Color("c8d5d8"), new Color("284a5c"), 1, 1, x, 4);
            selected.BorderWidthBottom = 3;
            t.SetStylebox("normal", type, Box(new Color("f6edda"), new Color("967f57"), 1, 1, x, 4));
            t.SetStylebox("hover", type, Box(new Color("fff8e8"), new Color("6f5230"), 1, 1, x, 4));
            t.SetStylebox("pressed", type, selected);
            t.SetStylebox("hover_pressed", type, selected);
            t.SetStylebox("disabled", type, Box(new Color("ebe4d4"), new Color("cabb9d"), 1, 1, x, 4));
            var focus = Box(Colors.Transparent, new Color("396485"), 2, 1, x, 4);
            focus.DrawCenter = false;
            focus.SetExpandMarginAll(2);
            t.SetStylebox("focus", type, focus);
            t.SetColor("font_color", type, new Color("203c4a"));
            t.SetColor("font_hover_pressed_color", type, new Color("162f3e"));
            t.SetColor("font_disabled_color", type, new Color("786e60"));
        }
        t.SetStylebox("normal", "LineEdit", Box(new Color("fbf6e8"), Rule, 1, 2, 6, 2));
        t.SetStylebox("panel", "PopupMenu", Box(Parchment, Rule, 1, 2, 4, 4));
        t.SetStylebox("normal", "RichTextLabel", new StyleBoxEmpty());
        t.SetColor("font_color", "LineEdit", Ink);
        if (Whistle.On)
        {
            foreach (string type in new[] { "Button", "OptionButton" })
            {
                int x = type == "Button" ? 10 : 8;
                t.SetStylebox("normal", type, Box(Palette.PaperLight, Whistle.Brass, 1, 0, x, 4));
                t.SetStylebox("hover", type, Box(new Color("fff6dc"), Whistle.Black, 1, 0, x, 4));
                var pressed = Box(Whistle.Black, Whistle.Black, 1, 0, x, 4);
                t.SetStylebox("pressed", type, pressed);
                t.SetStylebox("hover_pressed", type, pressed);
                t.SetColor("font_pressed_color", type, Whistle.Cream);
                t.SetColor("font_hover_pressed_color", type, Whistle.Cream);
                t.SetColor("icon_pressed_color", type, Whistle.Gold);
            }
            foreach (string state in new[] { "pressed", "hover_pressed" })
            {
                t.SetStylebox(state, "CheckBox", Box(new Color("e0d6b9"), Whistle.Brass, 1, 0, 9, 4));
                t.SetColor("font_" + state + "_color", "CheckBox", Ink);
                t.SetColor("icon_" + state + "_color", "CheckBox", Ink);
            }
            t.SetStylebox("separator", "HSeparator", new StyleBoxLine { Color = Whistle.Brass, Thickness = 1 });
            t.SetStylebox("separator", "VSeparator", new StyleBoxLine { Color = Whistle.Brass, Thickness = 1, Vertical = true });
        }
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
        sb.SetCornerRadiusAll(Whistle.On ? 0 : radius);
        return sb;
    }
}
