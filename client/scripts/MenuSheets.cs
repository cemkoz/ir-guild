using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using IRGuild.Client.Widgets;
using IRGuild.Net;
using IRGuild.Sim.Data;

namespace IRGuild.Client;

/// <summary>
/// The menus to graphics' mocks: title (_mock_menu_title), new game (_mock_menu_newgame_house, _mock_menu_before_you_begin)
/// and multiplayer (_mock_menu_multiplayer). Sizes are mock px (Kit.Px); behaviour is unchanged from the earlier menus.
/// </summary>
public partial class Main
{
    private string _houseName = "";
    private CrestSpec _crest = CrestSpec.Default;
    private string _beginChoice = "overview";
    private bool _rememberBegin;

    // ───────────── Shared pieces.

    private static Texture2D? Png(string path) => ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;

    private static StyleBox Nine(string file, int margin, int content)
    {
        var t = Png("res://assets/ui/png/" + file);
        if (t == null) return UiTheme.Box(Palette.PaperLight, Palette.PaperEdge, 1, 0, content, content);
        var sb = new StyleBoxTexture { Texture = t };
        sb.SetTextureMarginAll(margin);
        sb.SetContentMarginAll(content);
        return sb;
    }

    /// <summary>The mock's buttons: parchment with a rule, or dark (primary) with paper text.</summary>
    private static Button MockButton(string text, Action onPress, bool primary = false, string? tooltip = null, bool disabled = false)
    {
        var b = new Button { Text = text, Disabled = disabled, TooltipText = tooltip ?? "", FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(0, Kit.Px(56)) };
        b.Pressed += onPress;
        b.AddThemeFontOverride("font", Kit.Serif);
        b.AddThemeFontSizeOverride("font_size", Kit.Px(22));
        string p = primary ? "button_primary_" : "button_";
        b.AddThemeStyleboxOverride("normal", Nine(p + "normal.png", 6, Kit.Px(18)));
        b.AddThemeStyleboxOverride("hover", Nine(p + "hover.png", 6, Kit.Px(18)));
        b.AddThemeStyleboxOverride("pressed", Nine(p + "pressed.png", 6, Kit.Px(18)));
        b.AddThemeStyleboxOverride("disabled", Nine("button_disabled.png", 6, Kit.Px(18)));
        var ink = primary ? Palette.PaperLight : Palette.Ink;
        foreach (var c in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color" }) b.AddThemeColorOverride(c, ink);
        b.AddThemeColorOverride("font_disabled_color", Palette.InkFaint);
        return b;
    }

    private static Label MockTag(string text, Color ink)
    {
        var l = Kit.Label(text.ToUpperInvariant(), Kit.Caps, 12, ink);
        var sb = new StyleBoxFlat { BgColor = Palette.PaperLight, BorderColor = ink, ContentMarginLeft = 8, ContentMarginRight = 8, ContentMarginTop = 2, ContentMarginBottom = 2 };
        sb.SetBorderWidthAll(1);
        l.AddThemeStyleboxOverride("normal", sb);
        l.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        return l;
    }

    /// <summary>Backdrop (vignette under a paper veil) and the big sheet; returns the sheet's content column.</summary>
    private VBoxContainer MenuSheet(int step, string? crumb, string title, string subtitle)
    {
        CloseOverlay();
        _inMenu = true;
        var root = new Control { MouseFilter = MouseFilterEnum.Stop };
        root.SetAnchorsPreset(LayoutPreset.FullRect);
        root.AddChild(new ColorRect { Color = Palette.Paper, AnchorRight = 1, AnchorBottom = 1 });
        if (Tex("res://assets/menu/png/2x/title_vignette.png") is { } bg)
        {
            var tr = new TextureRect { Texture = bg, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered };
            tr.SetAnchorsPreset(LayoutPreset.FullRect);
            root.AddChild(tr);
            root.AddChild(new ColorRect { Color = new Color(Palette.Paper, 0.62f), AnchorRight = 1, AnchorBottom = 1 });
        }
        var sheet = new PanelContainer { AnchorLeft = 0.05f, AnchorRight = 0.95f, AnchorTop = 0.044f, AnchorBottom = 0.956f };
        sheet.AddThemeStyleboxOverride("panel", Nine("panel_sheet.png", 12, 0));
        root.AddChild(sheet);
        var pad = new MarginContainer();
        pad.AddThemeConstantOverride("margin_left", Kit.Px(60));
        pad.AddThemeConstantOverride("margin_right", Kit.Px(60));
        pad.AddThemeConstantOverride("margin_top", Kit.Px(36));
        pad.AddThemeConstantOverride("margin_bottom", Kit.Px(34));
        sheet.AddChild(pad);
        var col = new VBoxContainer();
        col.AddThemeConstantOverride("separation", 0);
        pad.AddChild(col);

        var head = new HBoxContainer();
        head.AddThemeConstantOverride("separation", Kit.Px(14));
        if (step > 0)
        {
            string[] names = { "Scenario", "Your house", "Before you begin" };
            for (int i = 0; i < names.Length; i++)
            {
                if (i > 0) head.AddChild(new ColorRect { Color = Palette.PaperEdge, CustomMinimumSize = new Vector2(Kit.Px(56), 1), SizeFlagsVertical = SizeFlags.ShrinkCenter });
                bool done = i + 1 < step, on = i + 1 == step;
                head.AddChild(StepDot(done, on, i + 1));
                head.AddChild(Kit.Label(names[i].ToUpperInvariant(), Kit.Caps, 14, done || on ? Palette.Ink : Palette.InkFaint));
            }
        }
        else if (crumb != null) head.AddChild(Kit.Label(crumb.ToUpperInvariant(), Kit.Caps, 14, Palette.InkSoft));
        head.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        if (Png("res://assets/brand/png/logo_emblem@2x.png") is { } em)
            head.AddChild(new TextureRect { Texture = em, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                CustomMinimumSize = new Vector2(Kit.Px(64), Kit.Px(64)) });
        if (Png("res://assets/brand/png/logo_wordmark@2x.png") is { } wm)
            head.AddChild(new TextureRect { Texture = wm, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                CustomMinimumSize = new Vector2(Kit.Px(210), Kit.Px(64)) });
        col.AddChild(head);
        var t = Kit.Label(title, Kit.Display, 52, Palette.Ink);
        col.AddChild(t);
        if (subtitle.Length > 0) col.AddChild(Kit.Label(subtitle, Kit.Italic, 18, Palette.InkSoft, true));
        col.AddChild(new Control { CustomMinimumSize = new Vector2(0, Kit.Px(26)) });
        AddChild(root);
        _overlay = root;
        return col;
    }

    private static Control StepDot(bool done, bool on, int n)
    {
        var p = new PanelContainer { CustomMinimumSize = new Vector2(Kit.Px(26), Kit.Px(26)), SizeFlagsVertical = SizeFlags.ShrinkCenter };
        var sb = new StyleBoxFlat { BgColor = done ? Palette.Ink : on ? Palette.Prussian : Palette.PaperLight, BorderColor = done || on ? Palette.Ink : Palette.InkFaint };
        sb.SetBorderWidthAll(2);
        sb.SetCornerRadiusAll(Kit.Px(13));
        p.AddThemeStyleboxOverride("panel", sb);
        var l = Kit.Label(done ? "✓" : n.ToString(CultureInfo.InvariantCulture), Kit.Sans, 13, done || on ? Palette.PaperLight : Palette.InkFaint);
        l.HorizontalAlignment = HorizontalAlignment.Center;
        l.VerticalAlignment = VerticalAlignment.Center;
        p.AddChild(l);
        return p;
    }

    /// <summary>Back · centre · forward, pinned to the bottom of the sheet.</summary>
    private static void SheetNav(VBoxContainer col, Control left, Control? mid, Control? right)
    {
        col.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill });
        var nav = new HBoxContainer();
        nav.AddChild(left);
        var c = new CenterContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        if (mid != null) c.AddChild(mid);
        nav.AddChild(c);
        nav.AddChild(right ?? new Control { CustomMinimumSize = left.CustomMinimumSize });
        col.AddChild(nav);
    }

    private static Control PageDots(int count, int on)
    {
        var r = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        r.AddThemeConstantOverride("separation", Kit.Px(12));
        for (int i = 0; i < count; i++) r.AddChild(Kit.Label(i == on ? "●" : i < on ? "●" : "○", Kit.Sans, i == on ? 18 : 14, i == on ? Palette.Prussian : Palette.InkSoft));
        return r;
    }

    /// <summary>A selectable card: paper well, Prussian frame when chosen.</summary>
    private static PanelContainer ChoiceCard(bool chosen, Action onPick)
    {
        var card = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Stop, MouseDefaultCursorShape = CursorShape.PointingHand };
        var sb = new StyleBoxFlat { BgColor = Palette.PaperLight, BorderColor = chosen ? Palette.Prussian : Palette.PaperEdge };
        sb.SetBorderWidthAll(chosen ? 3 : 1);
        sb.SetContentMarginAll(Kit.Px(26));
        card.AddThemeStyleboxOverride("panel", sb);
        card.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) onPick(); };
        return card;
    }

    private static Control Radio(bool on)
    {
        var l = Kit.Label(on ? "◉" : "○", Kit.Sans, 24, on ? Palette.Prussian : Palette.InkSoft);
        l.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        return l;
    }

    private static Control Stat(string label, string value)
    {
        var c = new VBoxContainer();
        c.AddThemeConstantOverride("separation", 0);
        c.AddChild(Kit.Label(label.ToUpperInvariant(), Kit.Caps, 14, Palette.InkSoft));
        c.AddChild(Kit.Label(value, Kit.Serif, 26, Palette.Ink));
        return c;
    }

    // ───────────── Title (_mock_menu_title).

    private void ShowStartScreen()
    {
        GetWindow().Title = GameTitle;
        CloseOverlay();
        _inMenu = true;
        var root = new Control { MouseFilter = MouseFilterEnum.Stop };
        root.SetAnchorsPreset(LayoutPreset.FullRect);
        root.AddChild(new ColorRect { Color = Palette.Paper, AnchorRight = 1, AnchorBottom = 1 });
        if (Tex("res://assets/menu/png/2x/title_vignette.png") is { } bg)
        {
            var tr = new TextureRect { Texture = bg, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered };
            tr.SetAnchorsPreset(LayoutPreset.FullRect);
            root.AddChild(tr);
        }
        if (Tex("res://assets/brand/png/logo_full@2x.png") is { } logo)
        {
            var lr = new TextureRect { Texture = logo, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = MouseFilterEnum.Ignore,
                AnchorLeft = 0.3f, AnchorRight = 0.7f, AnchorTop = 0.03f, AnchorBottom = 0.34f };
            root.AddChild(lr);
        }

        var panel = new PanelContainer { AnchorLeft = 0, AnchorRight = 0, AnchorTop = 0.92f, AnchorBottom = 0.92f, GrowVertical = GrowDirection.Begin,
            OffsetLeft = Kit.Px(80), OffsetRight = Kit.Px(80 + 470) };
        var sb = new StyleBoxFlat { BgColor = new Color(Palette.Paper, 0.97f), BorderColor = Palette.PaperEdge, ShadowColor = new Color(0, 0, 0, 0.18f), ShadowSize = 6 };
        sb.SetBorderWidthAll(1);
        sb.SetContentMarginAll(Kit.Px(20));
        sb.ContentMarginTop = Kit.Px(16);
        panel.AddThemeStyleboxOverride("panel", sb);
        var col = new VBoxContainer();
        col.AddThemeConstantOverride("separation", 0);
        panel.AddChild(col);
        var hint = Kit.Label("", Kit.Italic, 18, Palette.InkSoft, true);

        var saves = SaveGame.List();
        var sp = saves.Where(x => !x.meta.IsMultiplayer).ToList(); // Continue = the latest single-player game
        if (sp.Count > 0)
        {
            var (latest, meta, _) = sp[0];
            col.AddChild(TitleItem("menu_continue", "Continue", $"{meta.House}, {Ui.MonthName(meta.Month)} {meta.Year}.", () => LoadSaved(latest), hint));
        }
        col.AddChild(TitleItem("menu_new_game", "New game", "Begin a new house in 1770.", ShowNewGameHouse, hint));
        col.AddChild(TitleItem("menu_load", "Load game", saves.Count == 0 ? "No saved games yet." : $"{saves.Count} saved game{(saves.Count == 1 ? "" : "s")}.", ShowLoadScreen, hint, saves.Count == 0));
        col.AddChild(TitleItem("menu_multiplayer", "Multiplayer", "Up to four houses in the same Britain, online or by address.", ShowMultiplayer, hint));
        col.AddChild(TitleItem("menu_compendium", "Compendium", "The reference book: arts and methods, goods, towns, glossary.", () => Compendium.Open(this), hint));
        col.AddChild(TitleItem("menu_settings", "Settings", "Interface size, full screen, autosave, period towns.", () => ShowSettings(false), hint));
        col.AddChild(TitleItem("menu_quit", "Quit", "Close the game.", () => GetTree().Quit(), hint));
        var rule = new ColorRect { Color = Palette.PaperEdge, CustomMinimumSize = new Vector2(0, 1) };
        col.AddChild(new Control { CustomMinimumSize = new Vector2(0, Kit.Px(10)) });
        col.AddChild(rule);
        col.AddChild(new Control { CustomMinimumSize = new Vector2(0, Kit.Px(10)) });
        hint.Text = sp.Count > 0 ? "Carry on where you left off." : "Begin a new house in 1770.";
        col.AddChild(Ui.Pad(hint, 4));
        root.AddChild(panel);

        var build = Kit.Label($"BUILD {Wire.Build.ToUpperInvariant()}", Kit.Caps, 13, Palette.InkSoft);
        var bsb = new StyleBoxFlat { BgColor = new Color(Palette.Paper, 0.9f), ContentMarginLeft = 8, ContentMarginRight = 8, ContentMarginTop = 2, ContentMarginBottom = 2 };
        build.AddThemeStyleboxOverride("normal", bsb);
        build.SetAnchorsPreset(LayoutPreset.BottomRight);
        build.GrowHorizontal = GrowDirection.Begin;
        build.GrowVertical = GrowDirection.Begin;
        build.OffsetRight = -Kit.Px(30);
        build.OffsetBottom = -Kit.Px(24);
        root.AddChild(build);
        AddChild(root);
        _overlay = root;
    }

    /// <summary>A title-menu row: icon, Caslon 28, a rule below; hover lights it (inset Prussian bar) and shows its hint.</summary>
    private static Control TitleItem(string icon, string text, string hint, Action go, Label hintLabel, bool disabled = false)
    {
        var b = new Button { FocusMode = FocusModeEnum.None, Disabled = disabled, CustomMinimumSize = new Vector2(0, Kit.Px(64)), MouseDefaultCursorShape = CursorShape.PointingHand };
        var normal = new StyleBoxFlat { BgColor = new Color(0, 0, 0, 0), BorderColor = Palette.PaperEdge, BorderWidthBottom = 1 };
        var hover = new StyleBoxFlat { BgColor = Palette.PaperLight, BorderColor = Palette.PaperEdge, BorderWidthBottom = 1 };
        var bar = new StyleBoxFlat { BgColor = Palette.PaperLight, BorderColor = Palette.Prussian, BorderWidthLeft = 4 };
        b.AddThemeStyleboxOverride("normal", normal);
        b.AddThemeStyleboxOverride("disabled", normal);
        b.AddThemeStyleboxOverride("hover", hover);
        b.AddThemeStyleboxOverride("pressed", hover);
        b.Pressed += go;
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", Kit.Px(18));
        row.SetAnchorsPreset(LayoutPreset.FullRect);
        row.OffsetLeft = Kit.Px(20);
        if (Kit.Icon(icon) is { } tex)
            row.AddChild(new TextureRect { Texture = tex, CustomMinimumSize = new Vector2(Kit.Px(26), Kit.Px(26)), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore,
                Modulate = disabled ? new Color(1, 1, 1, 0.45f) : Colors.White });
        var l = Kit.Label(text, Kit.Serif, 28, disabled ? Palette.InkFaint : Palette.Ink);
        l.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        l.MouseFilter = MouseFilterEnum.Ignore;
        row.AddChild(l);
        b.AddChild(row);
        var accent = new Panel { MouseFilter = MouseFilterEnum.Ignore, Visible = false };
        accent.AddThemeStyleboxOverride("panel", bar);
        accent.SetAnchorsPreset(LayoutPreset.LeftWide);
        accent.OffsetRight = 4;
        b.AddChild(accent);
        b.MouseEntered += () => { accent.Visible = !disabled; l.AddThemeColorOverride("font_color", disabled ? Palette.InkFaint : Palette.Ink); hintLabel.Text = hint; };
        b.MouseExited += () => accent.Visible = false;
        return b;
    }

    // ───────────── New game, step 2: your house (_mock_menu_newgame_house).

    private void ShowNewGameHouse()
    {
        var data = GameData.LoadEmbedded();
        if (_houseName.Length == 0) _houseName = CrestArt.Surnames[(int)(Time.GetTicksMsec() % (ulong)CrestArt.Surnames.Length)];
        var col = MenuSheet(2, null, "Your house", "Choose how your family begins in 1770. You can read more about each start in the Compendium.");
        var cards = new HBoxContainer();
        cards.AddThemeConstantOverride("separation", Kit.Px(30));
        foreach (var opt in data.Scenario.StartOptions)
        {
            bool chosen = _startChoice == opt.Id;
            string id = opt.Id;
            var card = ChoiceCard(chosen, () => { _startChoice = id; ShowNewGameHouse(); });
            var c = new VBoxContainer();
            c.AddThemeConstantOverride("separation", Kit.Px(20));
            var top = new HBoxContainer();
            top.AddThemeConstantOverride("separation", Kit.Px(26));
            if (Tex($"res://assets/menu/png/2x/start_{opt.Id}.png") is { } art)
            {
                var frame = new PanelContainer { SizeFlagsVertical = SizeFlags.ShrinkBegin };
                var fs = new StyleBoxFlat { BgColor = Palette.Ink, ContentMarginLeft = 2, ContentMarginRight = 2, ContentMarginTop = 2, ContentMarginBottom = 2 };
                frame.AddThemeStyleboxOverride("panel", fs);
                frame.AddChild(new TextureRect { Texture = art, CustomMinimumSize = new Vector2(Kit.Px(370), Kit.Px(210)), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                    StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered, MouseFilter = MouseFilterEnum.Ignore });
                top.AddChild(frame);
            }
            var txt = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            var nameRow = new HBoxContainer();
            nameRow.AddChild(Kit.Label(opt.Name, Kit.Bold, 34, Palette.Ink, true));
            if (chosen) nameRow.AddChild(MockTag("Chosen", Palette.Verdigris));
            nameRow.AddChild(Radio(chosen));
            txt.AddChild(nameRow);
            txt.AddChild(Kit.Label(opt.Description, Kit.Serif, 21, Palette.Ink, true));
            top.AddChild(txt);
            c.AddChild(top);
            var stats = new HBoxContainer();
            stats.AddThemeConstantOverride("separation", Kit.Px(46));
            string works = opt.Buildings.Length == 0 ? "None yet"
                : string.Join(" and ", opt.Buildings.Select(b => data.BuildingTypes[b.Type].Name.ToLowerInvariant()).Select((n, i) => ("aeiou".Contains(n[0]) ? "an " : "a ") + n).Select((n, i) => i == 0 ? char.ToUpperInvariant(n[0]) + n[1..] : n));
            stats.AddChild(Stat("Cash", Ui.Money(opt.Cash)));
            stats.AddChild(Stat("Starting works", works));
            stats.AddChild(Stat("Home town", data.Cities[opt.HomeCity].Name));
            c.AddChild(stats);
            c.AddChild(new ColorRect { Color = Palette.PaperEdge, CustomMinimumSize = new Vector2(0, 1) });
            c.AddChild(Kit.Label(opt.Id == "merchant" ? "Free to build; every pound at risk." : "Safe footing, slow start; land is your capital.", Kit.Italic, 21, Palette.InkSoft, true));
            card.AddChild(c);
            cards.AddChild(card);
        }
        col.AddChild(cards);
        col.AddChild(new Control { CustomMinimumSize = new Vector2(0, Kit.Px(40)) });

        // House name and arms.
        var low = new HBoxContainer();
        low.AddThemeConstantOverride("separation", Kit.Px(60));
        var nameCol = new VBoxContainer();
        nameCol.AddChild(Kit.Label("HOUSE NAME", Kit.Caps, 14, Palette.InkSoft));
        var nameEdit = new LineEdit { Text = _houseName, CustomMinimumSize = new Vector2(Kit.Px(370), Kit.Px(54)), MaxLength = 24 };
        nameEdit.AddThemeFontOverride("font", Kit.Serif);
        nameEdit.AddThemeFontSizeOverride("font_size", Kit.Px(28));
        nameEdit.TextChanged += t => _houseName = t.Trim();
        var suggest = MockButton("Suggest another", () =>
        {
            int i = Array.IndexOf(CrestArt.Surnames, _houseName);
            _houseName = CrestArt.Surnames[(i + 1 + (int)(Time.GetTicksMsec() % 7)) % CrestArt.Surnames.Length];
            nameEdit.Text = _houseName;
        });
        var nr = new HBoxContainer();
        nr.AddThemeConstantOverride("separation", Kit.Px(14));
        nr.AddChild(nameEdit);
        nr.AddChild(suggest);
        nameCol.AddChild(nr);
        low.AddChild(nameCol);

        var crestCol = new VBoxContainer();
        crestCol.AddChild(Kit.Label("CREST", Kit.Caps, 14, Palette.InkSoft));
        var cr = new HBoxContainer();
        cr.AddThemeConstantOverride("separation", Kit.Px(24));
        cr.AddChild(CrestArt.View(_crest, Kit.Px(110)));
        cr.AddChild(CrestPicker("Shield", CrestArt.Shields, _crest.Shield, v => _crest = _crest with { Shield = v }, v => _crest with { Shield = v }));
        cr.AddChild(CrestPicker("Division", CrestArt.Divisions.Take(4).ToArray(), _crest.Division, v => _crest = _crest with { Division = v }, v => _crest with { Division = v }));
        cr.AddChild(CrestPicker("Charge", CrestArt.Charges.Take(6).ToArray(), _crest.Charge, v => _crest = _crest with { Charge = v }, v => _crest with { Charge = v }));
        var rnd = MockButton("Random", () => { _crest = CrestArt.Random(new System.Random((int)(Time.GetTicksUsec() & 0x7fffffff))); ShowNewGameHouse(); });
        rnd.SizeFlagsVertical = SizeFlags.ShrinkEnd;
        cr.AddChild(rnd);
        crestCol.AddChild(cr);
        low.AddChild(crestCol);
        col.AddChild(low);

        SheetNav(col, MockButton("←  Back", ShowStartScreen, tooltip: "Esc"), PageDots(3, 1),
            MockButton("Next", () => { if (_houseName.Length == 0) _houseName = CrestArt.Surnames[0]; ShowNewGameBegin(); }, primary: true));
    }

    /// <summary>A row of small swatches (each drawn as the whole crest with that option) under a caps label.</summary>
    private Control CrestPicker(string label, string[] options, string current, Action<string> set, Func<string, CrestSpec> preview)
    {
        var c = new VBoxContainer();
        c.AddChild(Kit.Label(label.ToUpperInvariant(), Kit.Caps, 14, Palette.InkSoft));
        var r = new HBoxContainer();
        r.AddThemeConstantOverride("separation", Kit.Px(8));
        foreach (var o in options)
        {
            string v = o;
            var b = new Button { FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(Kit.Px(50), Kit.Px(50)), TooltipText = o.Replace('_', ' '),
                Icon = CrestArt.Shield(preview(o), 64), ExpandIcon = true, IconAlignment = HorizontalAlignment.Center };
            var sb = new StyleBoxFlat { BgColor = Palette.PaperLight, BorderColor = o == current ? Palette.Prussian : Palette.PaperEdge };
            sb.SetBorderWidthAll(o == current ? 2 : 1);
            sb.SetContentMarginAll(Kit.Px(6));
            foreach (var st in new[] { "normal", "hover", "pressed" }) b.AddThemeStyleboxOverride(st, sb);
            b.Pressed += () => { set(v); ShowNewGameHouse(); };
            r.AddChild(b);
        }
        c.AddChild(r);
        return c;
    }

    // ───────────── New game, step 3: before you begin (_mock_menu_before_you_begin).

    private void ShowNewGameBegin()
    {
        var data = GameData.LoadEmbedded();
        var opt = data.Scenario.StartOptions.FirstOrDefault(o => o.Id == _startChoice) ?? data.Scenario.StartOptions[0];
        if (_houseName.Length == 0) _houseName = CrestArt.Surnames[0];
        string town = data.Cities[opt.HomeCity].Name;
        var col = MenuSheet(3, null, "Before you begin", $"House of {_houseName} · {opt.Name} · {town}. How would you like to start?");
        var cards = new HBoxContainer();
        cards.AddThemeConstantOverride("separation", Kit.Px(30));
        void Card(string id, string art, string title, string text, bool recommended)
        {
            bool on = _beginChoice == id;
            var card = ChoiceCard(on, () => { _beginChoice = id; ShowNewGameBegin(); });
            var c = new VBoxContainer();
            c.AddThemeConstantOverride("separation", Kit.Px(18));
            if (Tex($"res://assets/menu/png/2x/{art}.png") is { } t)
            {
                var frame = new PanelContainer();
                var fs = new StyleBoxFlat { BgColor = Palette.Ink, ContentMarginLeft = 3, ContentMarginRight = 3, ContentMarginTop = 3, ContentMarginBottom = 3 };
                frame.AddThemeStyleboxOverride("panel", fs);
                frame.AddChild(new TextureRect { Texture = t, CustomMinimumSize = new Vector2(0, Kit.Px(290)), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                    StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered, MouseFilter = MouseFilterEnum.Ignore, ClipContents = true });
                c.AddChild(frame);
            }
            var head = new HBoxContainer();
            head.AddThemeConstantOverride("separation", Kit.Px(12));
            head.AddChild(Radio(on));
            head.AddChild(Kit.Label(title, Kit.Bold, 32, Palette.Ink));
            if (recommended) { head.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill }); head.AddChild(MockTag("Recommended", Palette.ProfitText)); }
            c.AddChild(head);
            var body = Kit.Label(text, Kit.Serif, 22, Palette.Ink, true);
            c.AddChild(Ui.Pad(body, 0));
            card.AddChild(c);
            cards.AddChild(card);
        }
        Card("overview", "prospectus_house", "Read the overview", "A short illustrated prospectus: six pages on how a house, its works and the market fit together.", true);
        Card("guided", "prospectus_knowing", "Guided first year", $"Letters from a senior clerk, one task at a time: open {town}, build a works, ship goods, read the books. Dismiss them whenever you like.", false);
        Card("straight", "prospectus_time", "Straight in", "Start paused on 1 January 1770 with no hints. The Compendium is always a click away.", false);
        col.AddChild(cards);
        col.AddChild(new Control { CustomMinimumSize = new Vector2(0, Kit.Px(26)) });
        col.AddChild(AiHousesPicker(ShowNewGameBegin)); // rival houses and skill (ADR-015), kept from the earlier page

        var remember = new CheckBox { Text = "Remember my choice", ButtonPressed = _rememberBegin, FocusMode = FocusModeEnum.None, Flat = true };
        remember.AddThemeFontOverride("font", Kit.Serif);
        remember.AddThemeFontSizeOverride("font_size", Kit.Px(21));
        remember.AddThemeColorOverride("font_color", Palette.InkSoft);
        remember.Toggled += on => _rememberBegin = on;
        SheetNav(col, MockButton("←  Back", ShowNewGameHouse), remember, MockButton("Begin", () =>
        {
            SaveBeginChoice();
            if (_beginChoice == "overview") ShowProspectus(0, true);
            else { _tutorialPending = _beginChoice == "guided"; BeginNewGame(); }
        }, primary: true));
    }

    private void LoadBeginChoice()
    {
        var cfg = new ConfigFile();
        if (cfg.Load(SettingsPath) != Error.Ok) return;
        _rememberBegin = (bool)cfg.GetValue("newgame", "remember", false);
        if (_rememberBegin) _beginChoice = (string)cfg.GetValue("newgame", "begin", "overview");
        _houseName = (string)cfg.GetValue("newgame", "house", "");
        if (CrestSpec.Decode((string)cfg.GetValue("newgame", "crest", "")) is { } c) _crest = c;
    }

    private void SaveBeginChoice()
    {
        var cfg = new ConfigFile();
        cfg.Load(SettingsPath);
        cfg.SetValue("newgame", "remember", _rememberBegin);
        cfg.SetValue("newgame", "begin", _beginChoice);
        cfg.SetValue("newgame", "house", _houseName);
        cfg.SetValue("newgame", "crest", _crest.Encode());
        cfg.Save(SettingsPath);
    }

    // ───────────── Multiplayer (_mock_menu_multiplayer).

    private void ShowMultiplayer()
    {
        var data = GameData.LoadEmbedded();
        var col = MenuSheet(0, "Main menu › Multiplayer", "Multiplayer",
            $"Play the same economy with up to four houses. Everyone needs the same build of the game (this is build {Wire.Build}).");
        var name = new LineEdit { Text = _houseName.Length > 0 ? _houseName : System.Environment.UserName is { Length: > 0 } u ? u : "Player", CustomMinimumSize = new Vector2(Kit.Px(300), Kit.Px(50)) };
        name.AddThemeFontOverride("font", Kit.Serif);
        name.AddThemeFontSizeOverride("font_size", Kit.Px(24));
        var nr = new HBoxContainer();
        nr.AddThemeConstantOverride("separation", Kit.Px(14));
        var nl = Kit.Label("YOUR HOUSE NAME", Kit.Caps, 14, Palette.InkSoft);
        nl.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        nr.AddChild(nl);
        nr.AddChild(name);
        col.AddChild(nr);
        col.AddChild(new Control { CustomMinimumSize = new Vector2(0, Kit.Px(20)) });

        bool online = RelayUrl().Length > 0;
        var start = new OptionButton();
        foreach (var o in data.Scenario.StartOptions) start.AddItem(o.Name);
        start.AddThemeFontSizeOverride("font_size", Kit.Px(20));
        var port = new LineEdit { Text = Wire.DefaultPort.ToString(CultureInfo.InvariantCulture), CustomMinimumSize = new Vector2(Kit.Px(100), 0) };
        var addr = new LineEdit { PlaceholderText = "room code (e.g. MILL-4821) or address (e.g. 127.0.0.1)", CustomMinimumSize = new Vector2(Kit.Px(420), Kit.Px(50)), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        addr.AddThemeFontSizeOverride("font_size", Kit.Px(20));

        var cards = new HBoxContainer();
        cards.AddThemeConstantOverride("separation", Kit.Px(30));
        PanelContainer Card(string title, string text, Control controls)
        {
            var card = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            var sb = new StyleBoxFlat { BgColor = Palette.PaperLight, BorderColor = Palette.PaperEdge };
            sb.SetBorderWidthAll(1);
            sb.SetContentMarginAll(Kit.Px(28));
            card.AddThemeStyleboxOverride("panel", sb);
            var c = new VBoxContainer();
            c.AddThemeConstantOverride("separation", Kit.Px(14));
            c.AddChild(Kit.Label(title, Kit.Bold, 34, Palette.Ink));
            c.AddChild(Kit.Label(text, Kit.Serif, 21, Palette.InkSoft, true));
            c.AddChild(controls);
            card.AddChild(c);
            return card;
        }
        var hostCtl = new VBoxContainer();
        hostCtl.AddThemeConstantOverride("separation", Kit.Px(12));
        var everyone = new HBoxContainer();
        everyone.AddThemeConstantOverride("separation", Kit.Px(12));
        var el = Kit.Label("Every house begins as", Kit.Serif, 20, Palette.Ink);
        el.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        everyone.AddChild(el);
        everyone.AddChild(start);
        var pl = Kit.Label("Port", Kit.Serif, 20, Palette.Ink);
        pl.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        everyone.AddChild(pl);
        everyone.AddChild(port);
        hostCtl.AddChild(everyone);
        var hb = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End };
        hb.AddThemeConstantOverride("separation", Kit.Px(12));
        hb.AddChild(MockButton("Host by address", () =>
        {
            int p = int.TryParse(port.Text, out var pp) ? pp : Wire.DefaultPort;
            HostLobby(name.Text, data.Scenario.StartOptions[start.Selected].Id, p, false);
        }, tooltip: "Friends connect to this computer directly: same PC, same network, Tailscale or a forwarded port"));
        hb.AddChild(MockButton("Host online", () => HostLobby(name.Text, data.Scenario.StartOptions[start.Selected].Id, Wire.DefaultPort, true), primary: true,
            tooltip: online ? "Get a room code; friends anywhere type it to join. Nothing to set up." : "This build has no online relay", disabled: !online));
        hostCtl.AddChild(hb);
        cards.AddChild(Card("Host a game", "Choose how every house begins, then invite friends with a room code or your address. The game is lockstep and deterministic: every computer runs the same simulation from the same orders.", hostCtl));

        var joinCtl = new VBoxContainer();
        joinCtl.AddThemeConstantOverride("separation", Kit.Px(12));
        var jr = new HBoxContainer();
        jr.AddThemeConstantOverride("separation", Kit.Px(12));
        jr.AddChild(addr);
        jr.AddChild(MockButton("Join", () => JoinLobby(name.Text, addr.Text), primary: true));
        joinCtl.AddChild(jr);
        joinCtl.AddChild(Kit.Label("Online: the host's room code. Same PC: 127.0.0.1. Same network: the host's LAN address, shown in their lobby.", Kit.Italic, 17, Palette.InkSoft, true));
        cards.AddChild(Card("Join a game", "Enter a room code or a host's address and take a seat. You will see the other houses, their starts and who is ready before the first day begins.", joinCtl));
        col.AddChild(cards);
        if (_lobbyError.Length > 0) col.AddChild(Kit.Label(_lobbyError, Kit.Serif, 20, Palette.LossText, true));

        // Host settings (what the lobby will offer) and resumable matches.
        col.AddChild(new Control { CustomMinimumSize = new Vector2(0, Kit.Px(30)) });
        var lower = new HBoxContainer();
        lower.AddThemeConstantOverride("separation", Kit.Px(50));
        var saved = SaveGame.List().Where(s => s.meta.IsMultiplayer).Take(4).ToList();
        var left = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsStretchRatio = 2.2f };
        left.AddChild(MenuSectionHead("Saved matches", saved.Count == 0 ? "none yet" : "host again; friends rejoin by name"));
        if (saved.Count == 0) left.AddChild(Kit.Label("A match the host saves from the pause menu appears here and under Load game.", Kit.Italic, 19, Palette.InkSoft, true));
        foreach (var (n, meta, _) in saved)
        {
            string sn = n;
            var r = new HBoxContainer { CustomMinimumSize = new Vector2(0, Kit.Px(60)) };
            r.AddThemeConstantOverride("separation", Kit.Px(16));
            var who = Kit.Label(string.Join(", ", meta.Seats!.Select(s => s.Name)), Kit.Serif, 24, Palette.Ink);
            who.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            who.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            r.AddChild(who);
            var when = Kit.Label($"{Ui.MonthName(meta.Month)} {meta.Year}", Kit.Italic, 21, Palette.InkSoft);
            when.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            r.AddChild(when);
            r.AddChild(MockButton("Host online", () => ResumeMultiplayer(sn, true), disabled: !online));
            r.AddChild(MockButton("By address", () => ResumeMultiplayer(sn, false)));
            left.AddChild(r);
            left.AddChild(new ColorRect { Color = Palette.PaperEdge, CustomMinimumSize = new Vector2(0, 1) });
        }
        lower.AddChild(left);
        var right = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        right.AddChild(MenuSectionHead("Host settings", ""));
        void Setting(string k, string v)
        {
            var r = new HBoxContainer { CustomMinimumSize = new Vector2(0, Kit.Px(42)) };
            var kl = Kit.Label(k, Kit.Serif, 22, Palette.InkSoft);
            kl.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            r.AddChild(kl);
            r.AddChild(Kit.Label(v, Kit.Serif, 22, Palette.Ink));
            right.AddChild(r);
        }
        Setting("Scenario", "1770: the age of water");
        Setting("Houses", "2 to 4 players");
        Setting("Rival AI houses", AiHousesChoice.ToString(CultureInfo.InvariantCulture) + " · " + AiDifficultyChoice);
        Setting("Speed", "Set by the host");
        lower.AddChild(right);
        col.AddChild(lower);
        SheetNav(col, MockButton("←  Back to menu", () => { _lobbyError = ""; ShowStartScreen(); }, tooltip: "Esc"), null, null);
    }

    private static Control MenuSectionHead(string title, string note)
    {
        var c = new VBoxContainer();
        var r = new HBoxContainer();
        r.AddThemeConstantOverride("separation", Kit.Px(14));
        r.AddChild(Kit.Label(title.ToUpperInvariant(), Kit.Bold, 22, Palette.Ink));
        if (note.Length > 0)
        {
            var n = Kit.Label(note.ToUpperInvariant(), Kit.Caps, 13, Palette.InkSoft);
            n.SizeFlagsVertical = SizeFlags.ShrinkEnd;
            r.AddChild(n);
        }
        c.AddChild(r);
        c.AddChild(new ColorRect { Color = Palette.PaperEdge, CustomMinimumSize = new Vector2(0, 2) });
        return c;
    }
}
