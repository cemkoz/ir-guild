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
        var close = Ui.Button("Close  ✕", QueueFree, "Esc or F1");
        close.FocusMode = FocusModeEnum.All;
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
        _kicker.Text = "COMPENDIUM";
        _title.Text = Title(_page);

        Ui.Clear(_tabs);
        _tabs.AddChild(Ui.Spacer(0, 120));
        foreach (var p in Compendium.Pages)
        {
            bool sel = p == _page;
            var tab = new Button { Text = Title(p), FocusMode = FocusModeEnum.All, Alignment = HorizontalAlignment.Left, CustomMinimumSize = new Vector2(sel ? 176 : 164, 52) };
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
            _ => ReferencePage(_page),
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

    private static Control ReferencePage(string page)
    {
        var rows = page switch
        {
            "routes" => new[]
            {
                ("Origin", "A route draws from your warehouse. Turn on buying at the origin if local merchants should cover a shortfall."),
                ("Carriage", "Compare freight per ton and time in transit. Bulk goods travel at the lower rate."),
                ("Destination", "Keep the cargo in store for your works, or sell on arrival. Check local demand before committing to a large shipment."),
                ("At sea", "Marine insurance adds a premium to each sailing and covers losses at sea."),
            },
            "houses" => new[]
            {
                ("Your firm", "Works and routes share the family’s attention. Hired managers draw salaries and can reduce the output you receive."),
                ("Net worth", "The Accounts page adds cash, the sale value of stock and the written-down value of works."),
                ("Rivals", "Intelligence lists each house’s works, routes and last monthly result."),
            },
            "institutions" => new[]
            {
                ("Banks", "The Loans page shows credit terms and debts. A panic can reduce how much a house can borrow."),
                ("Civic sites", "The Growth page on a town plan shows sites for new foundations. A public subscription needs no site of its own."),
                ("Newspapers", "The paper reports public events. Intelligence keeps the trade’s reports on individual markets and houses."),
            },
            "politics" => new[]
            {
                ("The Commons", "The benches divide government from opposition. The marks on each bench show the interests represented there."),
                ("Order paper", "Bills are grouped by their chance of passing this session. Open a bill to inspect its effects."),
                ("Your interest", "A seat gives your house a voice in the Commons. The seats and boroughs page lists the available openings."),
                ("Private Acts", "A petition can seek a local change such as enclosing land for more building plots."),
            },
            _ => Array.Empty<(string, string)>(),
        };
        var body = Ui.Column(8);
        foreach (var (name, detail) in rows)
        {
            var row = new PanelContainer();
            row.AddThemeStyleboxOverride("panel", Folio.RowBox(false));
            var label = Ui.Caps(name, 13, Palette.Prussian);
            label.CustomMinimumSize = new Vector2(195, 0);
            label.SizeFlagsVertical = SizeFlags.ShrinkBegin;
            row.AddChild(Ui.Row(label, Ui.Label(detail, 15, UiTheme.Ink, true)));
            body.AddChild(row);
        }
        return Ui.Scroll(body);
    }

    // ───────────── shared helpers for the pages ─────────────

    // Preserve the clicked row's screen position, even when a previous row above it closes.
    internal static void Refill(ScrollContainer scroll, Control rows, int index, Action fill)
    {
        float offset = rows.GetChild<Control>(index).Position.Y - scroll.ScrollVertical;
        fill();
        ScrollToEntry(scroll, rows.GetChild<Control>(index), offset);
    }

    internal static void ScrollToEntry(ScrollContainer scroll, Control entry, float offset)
    {
        entry.Resized += Align;
        void Align()
        {
            entry.Resized -= Align;
            if (!entry.IsInsideTree()) return;
            scroll.SetDeferred(ScrollContainer.PropertyName.ScrollVertical, Mathf.RoundToInt(entry.GlobalPosition.Y - scroll.GlobalPosition.Y + scroll.ScrollVertical - offset));
        }
    }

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

    internal static Texture2D? GoodIcon(string good) => SectorGuide.Active.GoodIcon(good);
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
