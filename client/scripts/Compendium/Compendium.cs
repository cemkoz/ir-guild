using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace IRGuild.Client;

/// <summary>
/// The Compendium (docs/art/ui-compendium-spec.md): a read-only reference book with thumb-index tabs.
/// Entry point for Main: <c>Compendium.Open(this, "arts")</c> from the top bar, the menu or F1.
/// Esc or F1 closes it. Pages: arts, goods, towns, routes, houses, institutions, politics, glossary.
/// </summary>
public static class Compendium
{
    public static readonly string[] Pages = { "arts", "goods", "towns", "routes", "houses", "institutions", "politics", "glossary" };

    /// <summary>Opens the book on <paramref name="page"/> (default: the last page read), or switches page if already open.
    /// A page may carry a target after a colon, e.g. "arts:weaving" or "goods:cotton_yarn".</summary>
    public static void Open(Main host, string? page = null)
    {
        var book = host.GetChildren().OfType<CompendiumBook>().FirstOrDefault();
        if (book == null)
        {
            book = new CompendiumBook(host.Session);
            host.AddChild(book);
        }
        book.Show(page);
    }

    public static void Close(Main host)
    {
        foreach (var b in host.GetChildren().OfType<CompendiumBook>()) b.QueueFree();
    }

    public static bool IsOpen(Main host) => host.GetChildren().OfType<CompendiumBook>().Any();
}

/// <summary>The book itself: a full-screen overlay. Built in code like the rest of the client.</summary>
public partial class CompendiumBook : Control
{
    private static string _lastPage = "arts";
    private readonly GameSession? _game;
    private string _page = "arts";
    private string? _target;
    private Label _kicker = null!, _title = null!;
    private VBoxContainer _body = null!, _tabs = null!;

    internal static FontVariation? ItalicFont, DisplayFont;

    public CompendiumBook(GameSession? game)
    {
        _game = game;
        SetAnchorsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        LoadFonts();
        Build();
    }

    internal static void LoadFonts()
    {
        if (ItalicFont == null && ResourceLoader.Exists("res://assets/fonts/LibreCaslonText-Italic-Variable.ttf"))
        {
            ItalicFont = new FontVariation { BaseFont = GD.Load<FontFile>("res://assets/fonts/LibreCaslonText-Italic-Variable.ttf") };
            // Caslon's historical ligatures (long-s "ſt") read as misprints to modern players.
            ItalicFont.OpentypeFeatures = new Godot.Collections.Dictionary
            {
                { TextServerManager.GetPrimaryInterface().NameToTag("hlig"), 0 },
                { TextServerManager.GetPrimaryInterface().NameToTag("dlig"), 0 },
                { TextServerManager.GetPrimaryInterface().NameToTag("liga"), 0 }, // the italic's "st" ligature is a long-s form
            };
        }
        if (DisplayFont == null && ResourceLoader.Exists("res://assets/fonts/LibreCaslonDisplay-Regular.ttf"))
            DisplayFont = new FontVariation { BaseFont = GD.Load<FontFile>("res://assets/fonts/LibreCaslonDisplay-Regular.ttf") };
    }

    public void Show(string? page)
    {
        page ??= _lastPage;
        var parts = page.Split(':', 2);
        _page = Compendium.Pages.Contains(parts[0]) ? parts[0] : "arts";
        _target = parts.Length > 1 ? parts[1] : null;
        _lastPage = _page;
        Rebuild();
    }

    /// <summary>Cross-links between pages ("Open in Arts ↗").</summary>
    internal void Go(string page) => Show(page);

    public override void _Input(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true, Echo: false } k && (k.Keycode == Key.Escape || k.Keycode == Key.F1))
        {
            QueueFree();
            GetViewport().SetInputAsHandled();
        }
    }

    private void Build()
    {
        var desk = new ColorRect { Color = new Color(Palette.Umber.Darkened(0.25f), 0.96f) };
        desk.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(desk);

        var margin = new MarginContainer();
        margin.SetAnchorsPreset(LayoutPreset.FullRect);
        margin.AddThemeConstantOverride("margin_left", 36);
        margin.AddThemeConstantOverride("margin_top", 28);
        margin.AddThemeConstantOverride("margin_bottom", 28);
        margin.AddThemeConstantOverride("margin_right", 28);
        AddChild(margin);

        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 0);
        margin.AddChild(row);

        var page = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var sb = UiTheme.Box(Palette.Paper, Palette.Ink, 2, 2, 34, 22);
        sb.ShadowColor = new Color(0, 0, 0, 0.35f);
        sb.ShadowSize = 6;
        page.AddThemeStyleboxOverride("panel", sb);
        row.AddChild(page);

        var col = Ui.Column(10);
        page.AddChild(col);

        var head = new HBoxContainer();
        var titles = Ui.Column(0);
        _kicker = Ui.Label("", 11, UiTheme.InkSoft);
        _title = Ui.Label("", 30);
        if (DisplayFont != null) _title.AddThemeFontOverride("font", DisplayFont);
        titles.AddChild(_kicker);
        titles.AddChild(_title);
        head.AddChild(titles);
        var hint = Italic("Press F1 anywhere to open this book", 13, UiTheme.InkSoft);
        hint.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        head.AddChild(hint);
        head.AddChild(Ui.Spacer(16));
        var close = Ui.Button("Close  ✕", QueueFree, "Esc");
        close.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        head.AddChild(close);
        col.AddChild(head);
        col.AddChild(Ui.Rule());

        _body = new VBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        col.AddChild(_body);

        _tabs = new VBoxContainer { CustomMinimumSize = new Vector2(176, 0) };
        _tabs.AddThemeConstantOverride("separation", 8);
        row.AddChild(_tabs);
    }

    private void Rebuild()
    {
        _kicker.Text = "COMPENDIUM · " + _page.ToUpperInvariant();
        _title.Text = Title(_page);

        Ui.Clear(_tabs);
        _tabs.AddChild(Ui.Spacer(0, 120));
        foreach (var p in Compendium.Pages)
        {
            bool sel = p == _page;
            var tab = new Button { Text = Title(p), FocusMode = FocusModeEnum.None, Alignment = HorizontalAlignment.Left, CustomMinimumSize = new Vector2(sel ? 176 : 164, 52) };
            var normal = UiTheme.Box(sel ? Palette.Paper : Palette.PaperDeep, Palette.Ink, 1, 3, 16, 6);
            normal.BorderWidthLeft = sel ? 0 : 1;
            normal.ShadowColor = new Color(0, 0, 0, 0.3f);
            normal.ShadowSize = 2;
            tab.AddThemeStyleboxOverride("normal", normal);
            tab.AddThemeStyleboxOverride("hover", UiTheme.Box(Palette.PaperLight, Palette.Ink, 1, 3, 16, 6));
            tab.AddThemeStyleboxOverride("pressed", normal);
            tab.AddThemeFontSizeOverride("font_size", Ui.Scale(15));
            tab.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
            var target = p;
            tab.Pressed += () => Show(target);
            _tabs.AddChild(tab);
        }

        Ui.Clear(_body);
        Control content = _page switch
        {
            "arts" => new ArtsPage(_game, _target, this),
            "goods" => GoodsPage.Build(_game, _target, this),
            "towns" => TownsPage.Build(_game, _target, this),
            "glossary" => GlossaryPage.Build(_target),
            _ => ComingPage(_page),
        };
        content.SizeFlagsVertical = SizeFlags.ExpandFill;
        content.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _body.AddChild(content);
    }

    internal static string Title(string page) => page switch
    {
        "arts" => "Arts",
        "goods" => "Goods",
        "towns" => "Towns",
        "routes" => "Routes",
        "houses" => "Houses",
        "institutions" => "Institutions",
        "politics" => "Politics",
        "glossary" => "Glossary",
        _ => page,
    };

    private static Control ComingPage(string page)
    {
        var (what, when) = page switch
        {
            "routes" => ("The carriage table: every mode of carriage, its cost per ton-mile and how it changes from turnpike to canal to railway.", "with the transport eras"),
            "houses" => ("Rival families and firms: their works, wealth and alliances, as far as your intelligence reaches.", "with the family and status systems"),
            "institutions" => ("Banks, clubs, newspapers and offices: what each gives, what it costs and who may join.", "with credit and information"),
            "politics" => ("Acts, duties and the franchise, in force and under debate, with their effect on trade.", "with Parliament"),
            _ => ("", ""),
        };
        var c = Ui.Column(14);
        c.AddChild(Ui.Spacer(0, 40));
        c.AddChild(Italic("This chapter is in preparation.", 20, UiTheme.InkSoft));
        c.AddChild(Ui.Label(what, 16, UiTheme.Ink, true));
        c.AddChild(Ui.Label($"It arrives {when}.", 14, UiTheme.InkSoft));
        return c;
    }

    // ───────────── shared helpers for the pages ─────────────

    internal static Label Italic(string text, int size, Color? color = null, bool wrap = false)
    {
        var l = Ui.Label(text, size, color, wrap);
        if (ItalicFont != null) l.AddThemeFontOverride("font", ItalicFont);
        return l;
    }

    internal static Control SectionHead(string title, string? note = null)
    {
        var h = new HBoxContainer();
        h.AddThemeConstantOverride("separation", 12);
        h.AddChild(Ui.Label(title, 16));
        if (note != null)
        {
            var n = Ui.Label(note.ToUpperInvariant(), 11, UiTheme.InkSoft);
            n.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            h.AddChild(n);
        }
        return h;
    }

    private static readonly Dictionary<string, Texture2D?> TexCache = new();

    internal static Texture2D? Tex(string path)
    {
        if (TexCache.TryGetValue(path, out var t)) return t;
        return TexCache[path] = ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
    }

    internal static Texture2D? GoodIcon(string good) => Tex($"res://assets/goods/{good}.svg");
    internal static Texture2D? BuildingArt(string art) => Tex($"res://assets/buildings/{art}.svg");

    internal static TextureRect Picture(Texture2D? tex, float w, float h, float alpha = 1f) => new()
    {
        Texture = tex, CustomMinimumSize = new Vector2(w, h), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, Modulate = new Color(1, 1, 1, alpha),
    };

    /// <summary>A small labelled figure: caps label over value, with an optional coloured delta beside the value.</summary>
    internal static Control Figure(string label, string value, string? delta = null, Color? deltaColor = null, string? tip = null)
    {
        var c = Ui.Column(0);
        c.AddChild(Ui.Label(label.ToUpperInvariant(), 11, UiTheme.InkSoft));
        var v = Ui.Label(value, 16);
        c.AddChild(v);
        if (delta != null) c.AddChild(Ui.Label(delta, 12, deltaColor ?? UiTheme.InkSoft));
        if (tip != null) { c.MouseFilter = MouseFilterEnum.Pass; c.TooltipText = tip; v.MouseFilter = MouseFilterEnum.Pass; v.TooltipText = tip; }
        return c;
    }
}
