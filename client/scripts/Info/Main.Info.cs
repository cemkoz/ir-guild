using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using IRGuild.Sim;

namespace IRGuild.Client;

/// <summary>
/// Intelligence: everything the house can know about the world outside its own books, as a two-page spread in the
/// Ledger style. Left page, the rows of one section (Goods, Houses, Towns, Overseas, Afloat, Dispatches, The Nation);
/// right page, the folio of the selected row. Opened with I, or from links on the card, the Dispatches drawer and rows.
/// Client team 2 owns client/scripts/Info/; Main.cs only calls OpenInfo and RefreshInfo.
/// </summary>
public partial class Main
{
    private string _infoSection = "goods";
    private string? _infoRow;
    private Control? _infoOverlay;
    private MarginContainer? _goodInset;
    private int _infoMonths = -1;

    private static readonly (string id, string label)[] InfoSections =
    {
        ("works", "Your works"), ("goods", "Goods"), ("houses", "Houses"), ("towns", "Towns"), ("overseas", "Overseas"),
        ("afloat", "Afloat"), ("dispatches", "Dispatches"), ("nation", "The Nation"),
    };

    private bool InfoOpen => _infoOverlay != null && _overlay == _infoOverlay;

    /// <summary>Opens Intelligence at a section and (optionally) a row: goods/&lt;good&gt;, houses/&lt;firm&gt;, towns/&lt;city&gt;, ...</summary>
    public void OpenInfo(string section, string? row = null)
    {
        _infoSection = section;
        _infoRow = row;
        ShowInfo();
    }

    /// <summary>Called from Main.Refresh: the open book follows each month and each command.</summary>
    private void RefreshInfo(bool fromTick)
    {
        if (!InfoOpen || _game is null) return;
        if (fromTick && _game.MyMonths.Count == _infoMonths && !(_infoSection is "dispatches" or "afloat" && _game.NewWeek)) return;
        // A monthly update is not navigation. Keep the viewport (and any scrollbar
        // drag) alive and replace only the contents for the same commodity.
        if (_infoSection == "goods" && _infoRow != null && _goodInset is { } inset)
        {
            var previous = inset.GetChild<Control>(0);
            var updated = GoodFolio(_infoRow);
            updated.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            inset.AddChild(updated);
            inset.RemoveChild(previous);
            previous.QueueFree();
            _infoMonths = _game.MyMonths.Count;
            return;
        }
        ShowInfo();
    }

    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (_game is null || e is not InputEventKey { Pressed: true, Echo: false, Keycode: Key.I }) return;
        if (InfoOpen) CloseOverlay();
        else if (_overlay == null || _ledgerOpen) ShowInfo();
        else return;
        GetViewport().SetInputAsHandled();
    }

    /// <summary>A flat "… ›" link button that opens Intelligence, for rows and cards elsewhere.</summary>
    private Control InfoLink(string section, string? row, string text)
    {
        var b = Ui.Button(text + " ›", () => OpenInfo(section, row), "Opens Intelligence (I)");
        b.Flat = true;
        b.FocusMode = FocusModeEnum.All;
        b.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        return b;
    }

    private void ShowInfo()
    {
        if (_game is null) return;
        CloseOverlay();
        _inMenu = false;
        var g = _game;

        var dim = new ColorRect { Color = new Color("6b4a2e"), MouseFilter = MouseFilterEnum.Stop };
        dim.SetAnchorsPreset(LayoutPreset.FullRect);
        dim.OffsetTop = TopBarHeight;
        var frame = new PanelContainer();
        frame.AddThemeStyleboxOverride("panel", UiTheme.Box(new Color("3b3430"), new Color("2b2420"), 2, 2, 10, 10));
        frame.SetAnchorsPreset(LayoutPreset.FullRect);
        frame.OffsetLeft = 28; frame.OffsetRight = -28; frame.OffsetTop = 22; frame.OffsetBottom = -22;
        dim.AddChild(frame);
        var spread = new HBoxContainer();
        spread.AddThemeConstantOverride("separation", 6);
        frame.AddChild(spread);

        var left = LedgerPage();
        left.page.SizeFlagsStretchRatio = 1.25f;
        spread.AddChild(left.page);
        var head = Ui.Row();
        var titles = Ui.Column(0);
        titles.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        titles.AddChild(Ui.Label("Intelligence", 34, UiTheme.Ink));
        titles.AddChild(Ui.Label($"{g.Player.Name}  ·  {g.Snap.Day} {Ui.MonthName(g.Snap.Month)} {g.Snap.Year}", 15, UiTheme.InkSoft, true));
        head.AddChild(titles);
        var back = Ui.Button("← Back to map", CloseOverlay, "Esc");
        back.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        head.AddChild(back);
        left.body.AddChild(head);

        var tabs = new HFlowContainer();
        tabs.AddThemeConstantOverride("h_separation", 8);
        tabs.AddThemeConstantOverride("v_separation", 6);
        foreach (var (id, label) in InfoSections)
        {
            if (id == "nation" && g.Snap.Politics is null && g.Snap.Credit is null) continue;
            var b = Ui.Button(label, () => OpenInfo(id));
            b.FocusMode = FocusModeEnum.All;
            b.ToggleMode = true;
            b.SetPressedNoSignal(_infoSection == id);
            tabs.AddChild(b);
        }
        left.body.AddChild(tabs);

        var list = Ui.Column(2);
        var right = LedgerPage();
        Control folio = _infoSection switch
        {
            "works" => InfoWorks(list),
            "houses" => InfoHouses(list),
            "towns" => InfoTowns(list),
            "overseas" => InfoOverseas(list),
            "afloat" => InfoAfloat(list),
            "dispatches" => InfoDispatches(list),
            "nation" => InfoNation(list),
            _ => InfoGoods(list),
        };
        var rows = Ui.Scroll(list);
        rows.HorizontalScrollMode = ScrollContainer.ScrollMode.ShowNever;
        rows.VerticalScrollMode = ScrollContainer.ScrollMode.Reserve;
        left.body.AddChild(rows);
        spread.AddChild(right.page);
        // A good's commodity page (_mock_v3_commodity) takes the whole spread; its Back returns to the list.
        if (_infoSection == "goods" && _infoRow != null) left.page.Visible = false;
        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, SizeFlagsHorizontal = SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.ShowNever, VerticalScrollMode = ScrollContainer.ScrollMode.Reserve };
        var inset = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        inset.AddThemeConstantOverride("margin_right", 18); // clear of the scroll bar
        folio.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        inset.AddChild(folio);
        _goodInset = _infoSection == "goods" && _infoRow != null ? inset : null;
        scroll.AddChild(inset);
        right.body.AddChild(scroll);

        AddChild(dim);
        _overlay = dim;
        _infoOverlay = dim;
        _infoMonths = g.MyMonths.Count;
    }

    /// <summary>One clickable row of the left page: icon, name and descriptor, then right-aligned figures.</summary>
    private Control InfoRow(string id, Texture2D? icon, string name, string descriptor, IEnumerable<(string text, Color? color)> figures, float[] widths, string? link = null)
    {
        bool selected = _infoRow == id;
        var row = Ui.Row();
        row.AddThemeConstantOverride("separation", 12);
        row.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        if (icon != null)
            row.AddChild(new TextureRect { Texture = icon, CustomMinimumSize = new Vector2(32, 32), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, SizeFlagsVertical = SizeFlags.ShrinkCenter,
                TooltipText = link != null ? "~" + link : "", MouseFilter = link != null ? MouseFilterEnum.Pass : MouseFilterEnum.Ignore });
        var nm = Ui.Column(0);
        nm.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var nameL = Ui.Label(name, 16, link != null ? Rich.Ink(Rich.KindOf(link)) : UiTheme.Ink, true);
        if (link != null) { nameL.TooltipText = "~" + link; nameL.MouseFilter = MouseFilterEnum.Pass; }   // hover card (RichText/)
        nm.AddChild(nameL);
        if (descriptor != "") nm.AddChild(Rich.Label(Rich.Auto(descriptor), 13, UiTheme.InkSoft));
        row.AddChild(nm);
        int i = 0;
        foreach (var (text, color) in figures)
        {
            var l = Ui.Label(text, 15, color ?? UiTheme.Ink);
            l.HorizontalAlignment = HorizontalAlignment.Right;
            l.CustomMinimumSize = new Vector2(widths[Math.Min(i++, widths.Length - 1)], 0);
            l.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            row.AddChild(l);
        }
        return Cell(row, selected ? new Color("fbf6e8") : new Color("f3ead5"), () => { _infoRow = id; ShowInfo(); }, 0);
    }

    // ───────────── Shared folio pieces.

    /// <summary>Folio head: small caps kind, big title, an optional soft line.</summary>
    private static void InfoTitle(VBoxContainer col, string kind, string title, string? sub = null)
    {
        col.AddChild(Ui.Label(kind, 12, UiTheme.InkSoft));
        col.AddChild(Ui.Label(title, 32, UiTheme.Ink, true));
        if (!string.IsNullOrEmpty(sub)) col.AddChild(Ui.Label(sub, 15, UiTheme.InkSoft, true));
    }

    /// <summary>A section heading inside a folio, with an optional italic gloss.</summary>
    private static void InfoSection(VBoxContainer col, string title, string? gloss = null)
    {
        col.AddChild(Ui.Rule());
        var row = Ui.Row(Ui.Caps(title, 13, UiTheme.Ink));
        if (gloss != null) row.AddChild(Ui.Label(gloss, 13, UiTheme.InkSoft, true));
        col.AddChild(row);
    }

    /// <summary>A row of large figures (label over value), as on the Ledger's folios.</summary>
    private static Control InfoFigures(params (string label, string value, Color? color)[] figs)
    {
        var row = new HFlowContainer();
        row.AddThemeConstantOverride("h_separation", 24);
        row.AddThemeConstantOverride("v_separation", 8);
        foreach (var (label, value, color) in figs) row.AddChild(LedgerFig(label, value, color ?? UiTheme.Ink));
        return row;
    }

    /// <summary>Key/value table in two columns (key, value) that wraps to the page, in the Folio.Numbers style.</summary>
    private static GridContainer InfoNumbers(params (string key, string value, string? tip)[] rows)
    {
        var g = new GridContainer { Columns = 2, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        g.AddThemeConstantOverride("h_separation", 18);
        g.AddThemeConstantOverride("v_separation", 4);
        foreach (var (k, v, tip) in rows)
        {
            var kl = Ui.Caps(k);
            kl.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            kl.SizeFlagsVertical = SizeFlags.ShrinkBegin;
            kl.CustomMinimumSize = new Vector2(190, 0);
            if (tip != null) { kl.MouseFilter = MouseFilterEnum.Pass; kl.TooltipText = tip; }
            g.AddChild(kl);
            var value = Ui.Label(v, 15, null, true);
            value.HorizontalAlignment = HorizontalAlignment.Right;
            g.AddChild(value);
        }
        return g;
    }

    private string InfoDate(long tick)
    {
        var d = _game!.Data;
        int year = d.Economy.StartYear + (int)(tick / GameClock.DaysPerYear);
        return $"{GameClock.DayOfMonth(tick) + 1} {Ui.MonthName(GameClock.MonthOfYear(tick))[..3]} {year}";
    }

    private static string Signed(long farthings) => (farthings >= 0 ? "+" : "−") + Ui.Money(Math.Abs(farthings));

    private static string Permille(long pm) =>
        (pm / 10.0).ToString(Math.Abs(pm) % 10 == 0 ? "0" : "0.0", CultureInfo.InvariantCulture) + "%";

    private string FirmName(string? id) =>
        id is null ? "the trade" : id == _game!.Me ? "You" : _game.Snap.Firms.FirstOrDefault(f => f.Id == id)?.Name ?? id;
}

public partial class Main
{
    /// <summary>Screenshot checks: --info section[:row] opens Intelligence once the game has started.</summary>
    public override void _Notification(int what)
    {
        if (what != NotificationReady) return;
        Callable.From(() =>
        {
            if (_game != null && _args.TryGetValue("info", out var info))
            {
                _followGoodChain = _args.ContainsKey("chain");
                OpenInfo(info.Split(':')[0], info.Contains(':') ? info[(info.IndexOf(':') + 1)..] : null);
            }
        }).CallDeferred();
    }
}
